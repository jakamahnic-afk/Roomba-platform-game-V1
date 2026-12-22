// Batched 2D vector renderer. All shapes and text share one texture atlas, so draw calls stay tiny.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace RoombaGame
{
    /// <summary>Packed colour helpers (R in the low byte).</summary>
    internal static class C
    {
        public static uint Rgba(int r, int g, int b, int a)
        {
            return (uint)(Clamp(r) | (Clamp(g) << 8) | (Clamp(b) << 16) | (Clamp(a) << 24));
        }
        public static uint Hex(int rgb) { return Rgba((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255, 255); }
        public static uint Hex(int rgb, float a) { return Rgba((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255, (int)(a * 255)); }
        public static uint Alpha(uint c, float a) { return (c & 0x00FFFFFF) | ((uint)Clamp((int)(((c >> 24) & 255) * a)) << 24); }
        public static uint Mix(uint a, uint b, float t)
        {
            t = t < 0 ? 0 : t > 1 ? 1 : t;
            int r = (int)((a & 255) + (((int)(b & 255)) - (int)(a & 255)) * t);
            int g = (int)(((a >> 8) & 255) + (((int)((b >> 8) & 255)) - (int)((a >> 8) & 255)) * t);
            int bl = (int)(((a >> 16) & 255) + (((int)((b >> 16) & 255)) - (int)((a >> 16) & 255)) * t);
            int al = (int)(((a >> 24) & 255) + (((int)((b >> 24) & 255)) - (int)((a >> 24) & 255)) * t);
            return Rgba(r, g, bl, al);
        }
        /// <summary>f &lt; 1 darkens, f &gt; 1 lightens towards white.</summary>
        public static uint Shade(uint c, float f)
        {
            if (f <= 1) return Rgba((int)((c & 255) * f), (int)(((c >> 8) & 255) * f), (int)(((c >> 16) & 255) * f), (int)((c >> 24) & 255));
            return Mix(c, (c & 0xFF000000) | 0x00FFFFFF, f - 1);
        }
        private static int Clamp(int v) { return v < 0 ? 0 : v > 255 ? 255 : v; }

        public static readonly uint White = Hex(0xFFFFFF);
        public static readonly uint Black = Hex(0x000000);
        public static readonly uint Gold = Hex(0xFFD34D);
        public static readonly uint Red = Hex(0xF0464B);
        public static readonly uint Green = Hex(0x55E07A);
        public static readonly uint Cyan = Hex(0x5CE1FF);
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Vertex
    {
        public float X, Y, U, V;
        public uint Color;
    }

    internal sealed class Renderer
    {
        private const int MaxVerts = 3 * 40000;
        private const int AtlasSize = 2048;
        private const float BodyPx = 56f, TitlePx = 128f;

        private struct Glyph { public float U0, V0, U1, V1, W, H, Advance; }

        private readonly Vertex[] verts = new Vertex[MaxVerts];
        private GCHandle pin;
        private int count;
        private uint texture;
        private readonly Glyph[] body = new Glyph[96];
        private readonly Glyph[] title = new Glyph[96];
        private float whiteU, whiteV, glowU0, glowV0, glowU1, glowV1;

        // Virtual view: height is always 1080 units, width follows the aspect ratio.
        public float ViewW = 1920, ViewH = 1080;
        private float camX, camY, camZoom = 1;

        public void Init()
        {
            pin = GCHandle.Alloc(verts, GCHandleType.Pinned);
            BuildAtlas();
        }

        private void BuildAtlas()
        {
            using (var bmp = new Bitmap(AtlasSize, AtlasSize, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.FromArgb(0, 255, 255, 255));
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    int y = 4;
                    using (var f = MakeFont(new[] { "Segoe UI" }, BodyPx, FontStyle.Bold)) y = BakeFont(g, f, body, y);
                    using (var f = MakeFont(new[] { "Segoe UI Black", "Arial Black", "Segoe UI" }, TitlePx, FontStyle.Regular)) y = BakeFont(g, f, title, y);

                    // solid white block for untextured shapes
                    g.FillRectangle(Brushes.White, 4, y + 4, 16, 16);
                    whiteU = 12f / AtlasSize; whiteV = (y + 12f) / AtlasSize;
                }
                // soft radial glow, written pixel by pixel
                int gx = 40, gy = AtlasSize - 140, gs = 128;
                for (int py = 0; py < gs; py++)
                    for (int px = 0; px < gs; px++)
                    {
                        float dx = (px - gs / 2f + 0.5f) / (gs / 2f), dy = (py - gs / 2f + 0.5f) / (gs / 2f);
                        float d = (float)Math.Sqrt(dx * dx + dy * dy);
                        float a = d >= 1 ? 0 : (1 - d) * (1 - d);
                        bmp.SetPixel(gx + px, gy + py, Color.FromArgb((int)(a * 255), 255, 255, 255));
                    }
                glowU0 = (float)gx / AtlasSize; glowV0 = (float)gy / AtlasSize;
                glowU1 = (float)(gx + gs) / AtlasSize; glowV1 = (float)(gy + gs) / AtlasSize;

                var data = bmp.LockBits(new Rectangle(0, 0, AtlasSize, AtlasSize), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                GL.GenTextures(1, out texture);
                GL.BindTexture(GL.TEXTURE_2D, texture);
                GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_MIN_FILTER, GL.LINEAR);
                GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_MAG_FILTER, GL.LINEAR);
                GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_WRAP_S, GL.CLAMP_TO_EDGE);
                GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_WRAP_T, GL.CLAMP_TO_EDGE);
                GL.TexImage2D(GL.TEXTURE_2D, 0, (int)GL.RGBA8, AtlasSize, AtlasSize, 0, GL.BGRA, GL.UNSIGNED_BYTE, data.Scan0);
                bmp.UnlockBits(data);
            }
        }

        private static Font MakeFont(string[] names, float px, FontStyle style)
        {
            foreach (var n in names)
            {
                var f = new Font(n, px, style, GraphicsUnit.Pixel);
                if (f.Name == n) return f;
                f.Dispose();
            }
            return new Font(FontFamily.GenericSansSerif, px, FontStyle.Bold, GraphicsUnit.Pixel);
        }

        private static int BakeFont(Graphics g, Font font, Glyph[] glyphs, int startY)
        {
            var fmt = (StringFormat)StringFormat.GenericTypographic.Clone();
            fmt.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
            int pad = (int)(font.Size * 0.14f) + 2;
            int lineH = (int)Math.Ceiling(font.GetHeight(g)) + 4;
            int x = 4, y = startY;
            for (int i = 0; i < 96; i++)
            {
                string s = ((char)(32 + i)).ToString();
                float adv = g.MeasureString(s, font, 1000, fmt).Width;
                if (i == 0) adv = font.Size * 0.28f;
                int cell = (int)Math.Ceiling(adv) + pad * 2;
                if (x + cell >= AtlasSize - 4) { x = 4; y += lineH + 4; }
                g.DrawString(s, font, Brushes.White, x + pad, y, fmt);
                var gl = new Glyph();
                gl.U0 = (float)x / AtlasSize; gl.V0 = (float)y / AtlasSize;
                gl.U1 = (float)(x + cell) / AtlasSize; gl.V1 = (float)(y + lineH) / AtlasSize;
                gl.W = cell; gl.H = lineH; gl.Advance = adv;
                glyphs[i] = gl;
                x += cell + 4;
            }
            return y + lineH + 8;
        }

        public void Begin(int pixelW, int pixelH)
        {
            ViewH = 1080;
            ViewW = 1080f * pixelW / pixelH;
            GL.Viewport(0, 0, pixelW, pixelH);
            GL.MatrixMode(GL.PROJECTION);
            GL.LoadIdentity();
            GL.Ortho(0, ViewW, ViewH, 0, -1, 1);
            GL.MatrixMode(GL.MODELVIEW);
            GL.LoadIdentity();
            GL.ClearColor(0, 0, 0, 1);
            GL.Clear(GL.COLOR_BUFFER_BIT);
            GL.Enable(GL.TEXTURE_2D);
            GL.Enable(GL.BLEND);
            GL.BlendFunc(GL.SRC_ALPHA, GL.ONE_MINUS_SRC_ALPHA);
            GL.BindTexture(GL.TEXTURE_2D, texture);
            GL.EnableClientState(GL.VERTEX_ARRAY);
            GL.EnableClientState(GL.COLOR_ARRAY);
            GL.EnableClientState(GL.TEXTURE_COORD_ARRAY);
            count = 0;
            ResetCamera();
        }

        public void End() { Flush(); }

        public void Flush()
        {
            if (count == 0) return;
            IntPtr p = pin.AddrOfPinnedObject();
            GL.VertexPointer(2, GL.FLOAT, 20, p);
            GL.TexCoordPointer(2, GL.FLOAT, 20, new IntPtr(p.ToInt64() + 8));
            GL.ColorPointer(4, GL.UNSIGNED_BYTE, 20, new IntPtr(p.ToInt64() + 16));
            GL.DrawArrays(GL.TRIANGLES, 0, count);
            count = 0;
        }

        public void Additive(bool on)
        {
            Flush();
            GL.BlendFunc(GL.SRC_ALPHA, on ? GL.ONE : GL.ONE_MINUS_SRC_ALPHA);
        }

        public void SetCamera(float x, float y, float zoom) { camX = x; camY = y; camZoom = zoom; }
        public void ResetCamera() { camX = 0; camY = 0; camZoom = 1; }

        private void V(float x, float y, float u, float v, uint col)
        {
            verts[count].X = (x - camX) * camZoom;
            verts[count].Y = (y - camY) * camZoom;
            verts[count].U = u;
            verts[count].V = v;
            verts[count].Color = col;
            count++;
        }

        private void Reserve(int n) { if (count + n >= MaxVerts) Flush(); }

        public void Tri(float x1, float y1, float x2, float y2, float x3, float y3, uint c)
        {
            Reserve(3);
            V(x1, y1, whiteU, whiteV, c); V(x2, y2, whiteU, whiteV, c); V(x3, y3, whiteU, whiteV, c);
        }

        public void Quad(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4, uint c1, uint c2, uint c3, uint c4)
        {
            Reserve(6);
            V(x1, y1, whiteU, whiteV, c1); V(x2, y2, whiteU, whiteV, c2); V(x3, y3, whiteU, whiteV, c3);
            V(x1, y1, whiteU, whiteV, c1); V(x3, y3, whiteU, whiteV, c3); V(x4, y4, whiteU, whiteV, c4);
        }

        public void Quad(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4, uint c)
        {
            Quad(x1, y1, x2, y2, x3, y3, x4, y4, c, c, c, c);
        }

        public void Rect(float x, float y, float w, float h, uint c) { Quad(x, y, x + w, y, x + w, y + h, x, y + h, c); }

        public void RectV(float x, float y, float w, float h, uint top, uint bottom)
        {
            Quad(x, y, x + w, y, x + w, y + h, x, y + h, top, top, bottom, bottom);
        }

        public void RectH(float x, float y, float w, float h, uint left, uint right)
        {
            Quad(x, y, x + w, y, x + w, y + h, x, y + h, left, right, right, left);
        }

        private static int Segments(float r)
        {
            int n = (int)(r * 0.45f) + 10;
            return n > 56 ? 56 : n;
        }

        /// <summary>Elliptic arc fan from angle a0 to a1 (radians, y axis down).</summary>
        public void Fan(float cx, float cy, float rx, float ry, float a0, float a1, uint c)
        {
            int n = Math.Max(3, (int)(Segments(Math.Max(rx, ry)) * Math.Abs(a1 - a0) / 6.2832f) + 1);
            float step = (a1 - a0) / n;
            float px = cx + (float)Math.Cos(a0) * rx, py = cy + (float)Math.Sin(a0) * ry;
            for (int i = 1; i <= n; i++)
            {
                float a = a0 + step * i;
                float nx = cx + (float)Math.Cos(a) * rx, ny = cy + (float)Math.Sin(a) * ry;
                Tri(cx, cy, px, py, nx, ny, c);
                px = nx; py = ny;
            }
        }

        public void Circle(float cx, float cy, float r, uint c) { Fan(cx, cy, r, r, 0, 6.28318531f, c); }
        public void Ellipse(float cx, float cy, float rx, float ry, uint c) { Fan(cx, cy, rx, ry, 0, 6.28318531f, c); }

        public void Ellipse(float cx, float cy, float rx, float ry, float angle, uint c)
        {
            int n = Segments(Math.Max(rx, ry));
            float ca = (float)Math.Cos(angle), sa = (float)Math.Sin(angle);
            float px = cx + rx * ca, py = cy + rx * sa;
            for (int i = 1; i <= n; i++)
            {
                float a = 6.28318531f * i / n;
                float lx = (float)Math.Cos(a) * rx, ly = (float)Math.Sin(a) * ry;
                float nx = cx + lx * ca - ly * sa, ny = cy + lx * sa + ly * ca;
                Tri(cx, cy, px, py, nx, ny, c);
                px = nx; py = ny;
            }
        }

        public void Ring(float cx, float cy, float r, float thickness, uint c)
        {
            int n = Segments(r);
            float r0 = r - thickness / 2, r1 = r + thickness / 2;
            for (int i = 0; i < n; i++)
            {
                float a = 6.28318531f * i / n, b = 6.28318531f * (i + 1) / n;
                float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a), cb = (float)Math.Cos(b), sb = (float)Math.Sin(b);
                Quad(cx + ca * r0, cy + sa * r0, cx + ca * r1, cy + sa * r1, cx + cb * r1, cy + sb * r1, cx + cb * r0, cy + sb * r0, c);
            }
        }

        public void Line(float x1, float y1, float x2, float y2, float width, uint c)
        {
            float dx = x2 - x1, dy = y2 - y1;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f) return;
            float nx = -dy / len * width / 2, ny = dx / len * width / 2;
            Quad(x1 + nx, y1 + ny, x2 + nx, y2 + ny, x2 - nx, y2 - ny, x1 - nx, y1 - ny, c);
        }

        public void RoundRect(float x, float y, float w, float h, float rad, uint c)
        {
            rad = Math.Min(rad, Math.Min(w, h) / 2);
            if (rad <= 0.5f) { Rect(x, y, w, h, c); return; }
            Rect(x + rad, y, w - 2 * rad, h, c);
            Rect(x, y + rad, rad, h - 2 * rad, c);
            Rect(x + w - rad, y + rad, rad, h - 2 * rad, c);
            const float pi = 3.14159265f;
            Fan(x + rad, y + rad, rad, rad, pi, pi * 1.5f, c);
            Fan(x + w - rad, y + rad, rad, rad, pi * 1.5f, pi * 2, c);
            Fan(x + w - rad, y + h - rad, rad, rad, 0, pi * 0.5f, c);
            Fan(x + rad, y + h - rad, rad, rad, pi * 0.5f, pi, c);
        }

        /// <summary>Glossy ball: colour fades from a highlight point (offset hx, hy as a fraction of the radius) to the rim.</summary>
        public void Orb(float cx, float cy, float rx, float ry, uint centre, uint edge, float hx, float hy)
        {
            int n = Segments(Math.Max(rx, ry)) + 6;
            float ox = cx + hx * rx, oy = cy + hy * ry;
            float px = cx + rx, py = cy;
            for (int i = 1; i <= n; i++)
            {
                float a = 6.28318531f * i / n;
                float nx = cx + (float)Math.Cos(a) * rx, ny = cy + (float)Math.Sin(a) * ry;
                Reserve(3);
                V(ox, oy, whiteU, whiteV, centre); V(px, py, whiteU, whiteV, edge); V(nx, ny, whiteU, whiteV, edge);
                px = nx; py = ny;
            }
        }

        public void Orb(float cx, float cy, float r, uint centre, uint edge) { Orb(cx, cy, r, r, centre, edge, -0.3f, -0.35f); }

        /// <summary>Rounded rectangle with a vertical gradient.</summary>
        public void RoundRectV(float x, float y, float w, float h, float rad, uint top, uint bottom)
        {
            rad = Math.Max(0.5f, Math.Min(rad, Math.Min(w, h) / 2));
            float cx = x + w / 2, cy = y + h / 2;
            uint mid = C.Mix(top, bottom, 0.5f);
            const int steps = 6;
            float fx = 0, fy = 0, px = 0, py = 0;
            for (int corner = 0; corner < 4; corner++)
            {
                float ccx = corner == 0 || corner == 3 ? x + rad : x + w - rad;
                float ccy = corner < 2 ? y + rad : y + h - rad;
                float start = 3.14159265f + corner * 1.57079633f;
                for (int i = 0; i <= steps; i++)
                {
                    float a = start + 1.57079633f * i / steps;
                    float nx = ccx + (float)Math.Cos(a) * rad, ny = ccy + (float)Math.Sin(a) * rad;
                    if (corner == 0 && i == 0) { fx = nx; fy = ny; }
                    else GradTri(cx, cy, mid, px, py, nx, ny, y, h, top, bottom);
                    px = nx; py = ny;
                }
            }
            GradTri(cx, cy, mid, px, py, fx, fy, y, h, top, bottom);
        }

        private void GradTri(float cx, float cy, uint centre, float ax, float ay, float bx, float by, float y, float h, uint top, uint bottom)
        {
            Reserve(3);
            V(cx, cy, whiteU, whiteV, centre);
            V(ax, ay, whiteU, whiteV, C.Mix(top, bottom, (ay - y) / h));
            V(bx, by, whiteU, whiteV, C.Mix(top, bottom, (by - y) / h));
        }

        /// <summary>Stroked arc, used for smiles and happy eyes.</summary>
        public void Arc(float cx, float cy, float r, float a0, float a1, float width, uint c)
        {
            const int n = 10;
            float px = cx + (float)Math.Cos(a0) * r, py = cy + (float)Math.Sin(a0) * r;
            for (int i = 1; i <= n; i++)
            {
                float a = a0 + (a1 - a0) * i / n;
                float nx = cx + (float)Math.Cos(a) * r, ny = cy + (float)Math.Sin(a) * r;
                Line(px, py, nx, ny, width, c);
                px = nx; py = ny;
            }
            Circle(cx + (float)Math.Cos(a0) * r, cy + (float)Math.Sin(a0) * r, width / 2, c);
            Circle(px, py, width / 2, c);
        }

        /// <summary>Star polygon; inner is the waist as a fraction of r.</summary>
        public void Star(float cx, float cy, float r, int points, float inner, float rotation, uint c)
        {
            float px = 0, py = 0, fx = 0, fy = 0;
            for (int i = 0; i < points * 2; i++)
            {
                float a = rotation - 1.57079633f + 3.14159265f * i / points;
                float rr = (i & 1) == 0 ? r : r * inner;
                float nx = cx + (float)Math.Cos(a) * rr, ny = cy + (float)Math.Sin(a) * rr;
                if (i == 0) { fx = nx; fy = ny; } else Tri(cx, cy, px, py, nx, ny, c);
                px = nx; py = ny;
            }
            Tri(cx, cy, px, py, fx, fy, c);
        }

        public void Sparkle(float cx, float cy, float r, uint c) { Star(cx, cy, r, 4, 0.22f, 0, c); }

        public void Heart(float cx, float cy, float s, uint c)
        {
            Circle(cx - s * 0.42f, cy - s * 0.2f, s * 0.48f, c);
            Circle(cx + s * 0.42f, cy - s * 0.2f, s * 0.48f, c);
            Tri(cx - s * 0.86f, cy + s * 0.02f, cx + s * 0.86f, cy + s * 0.02f, cx, cy + s * 0.85f, c);
        }

        /// <summary>Candy-style lettering: thick outline and a two-tone fill. Uses the title font.</summary>
        public void Fancy(string s, float x, float y, float size, uint top, uint bottom, uint outline, float align)
        {
            float o = Math.Max(3, size * 0.075f);
            Text(s, x, y + o * 2.2f, size, C.Alpha(C.Black, 0.28f), align, true);
            for (int i = 0; i < 12; i++)
            {
                float a = 6.2831853f * i / 12;
                Text(s, x + (float)Math.Cos(a) * o, y + (float)Math.Sin(a) * o, size, outline, align, true);
            }
            TextGradient(s, x, y, size, top, bottom, align);
        }

        private void TextGradient(string s, float x, float y, float size, uint top, uint bottom, float align)
        {
            float scale = size / TitlePx;
            float pad = (float)((int)(TitlePx * 0.14f) + 2) * scale;
            x -= TextWidth(s, size, true) * align;
            for (int i = 0; i < s.Length; i++)
            {
                var g = title[Index(s[i])];
                if (s[i] != ' ')
                {
                    Reserve(6);
                    float x0 = x - pad, x1 = x0 + g.W * scale, y1 = y + g.H * scale;
                    V(x0, y, g.U0, g.V0, top); V(x1, y, g.U1, g.V0, top); V(x1, y1, g.U1, g.V1, bottom);
                    V(x0, y, g.U0, g.V0, top); V(x1, y1, g.U1, g.V1, bottom); V(x0, y1, g.U0, g.V1, bottom);
                }
                x += g.Advance * scale;
            }
        }

        public void Glow(float cx, float cy, float radius, uint c)
        {
            Reserve(6);
            float x0 = cx - radius, y0 = cy - radius, x1 = cx + radius, y1 = cy + radius;
            V(x0, y0, glowU0, glowV0, c); V(x1, y0, glowU1, glowV0, c); V(x1, y1, glowU1, glowV1, c);
            V(x0, y0, glowU0, glowV0, c); V(x1, y1, glowU1, glowV1, c); V(x0, y1, glowU0, glowV1, c);
        }

        public float TextWidth(string s, float size, bool big)
        {
            var set = big ? title : body;
            float scale = size / (big ? TitlePx : BodyPx);
            float w = 0;
            for (int i = 0; i < s.Length; i++) w += set[Index(s[i])].Advance * scale;
            return w;
        }

        private static int Index(char ch) { int i = ch - 32; return i < 0 || i >= 96 ? '?' - 32 : i; }

        /// <summary>Draws one line. y is the top of the line box, align 0 = left, 0.5 = centre, 1 = right.</summary>
        public void Text(string s, float x, float y, float size, uint c, float align, bool big)
        {
            var set = big ? title : body;
            float basePx = big ? TitlePx : BodyPx;
            float scale = size / basePx;
            float pad = (float)((int)(basePx * 0.14f) + 2) * scale;
            x -= TextWidth(s, size, big) * align;
            for (int i = 0; i < s.Length; i++)
            {
                var g = set[Index(s[i])];
                if (s[i] != ' ')
                {
                    Reserve(6);
                    float x0 = x - pad, x1 = x0 + g.W * scale, y1 = y + g.H * scale;
                    V(x0, y, g.U0, g.V0, c); V(x1, y, g.U1, g.V0, c); V(x1, y1, g.U1, g.V1, c);
                    V(x0, y, g.U0, g.V0, c); V(x1, y1, g.U1, g.V1, c); V(x0, y1, g.U0, g.V1, c);
                }
                x += g.Advance * scale;
            }
        }

        public void Text(string s, float x, float y, float size, uint c) { Text(s, x, y, size, c, 0, false); }

        public void Shadow(string s, float x, float y, float size, uint c, float align, bool big)
        {
            float o = Math.Max(2, size * 0.07f);
            Text(s, x + o, y + o, size, C.Alpha(C.Black, 0.6f * ((c >> 24) / 255f)), align, big);
            Text(s, x, y, size, c, align, big);
        }

        /// <summary>Splits text into lines that fit the given width.</summary>
        public List<string> Wrap(string s, float size, float maxWidth)
        {
            var lines = new List<string>();
            var line = "";
            foreach (var word in s.Split(' '))
            {
                var next = line.Length == 0 ? word : line + " " + word;
                if (TextWidth(next, size, false) > maxWidth && line.Length > 0) { lines.Add(line); line = word; }
                else line = next;
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }
    }
}
