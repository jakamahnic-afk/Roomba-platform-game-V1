// Backgrounds, furniture, hazards, pickups, dirt, shots and particles.
using System;

namespace RoombaGame
{
    internal static partial class Art
    {
        private static float Hash(int n)
        {
            double v = Math.Sin(n * 12.9898) * 43758.5453;
            return (float)(v - Math.Floor(v));
        }

        private static uint H(int rgb) { return C.Hex(rgb); }
        private static uint H(int rgb, float a) { return C.Hex(rgb, a); }

        private static void Cloud(Renderer r, float x, float y, float s, uint c)
        {
            r.Circle(x, y, 26 * s, c); r.Circle(x + 30 * s, y - 14 * s, 34 * s, c); r.Circle(x + 66 * s, y, 26 * s, c);
            r.RoundRect(x - 36 * s, y - 2 * s, 138 * s, 28 * s, 14 * s, c);
        }

        private static void Window(Renderer r, float x, float y, float w, float h, bool night, float time)
        {
            r.RoundRect(x - 16, y - 16, w + 32, h + 32, 30, night ? H(0x6B54A8) : H(0xFFFFFF, 0.95f));
            r.RoundRectV(x, y, w, h, 18, night ? H(0x1B1650) : H(0x8FD6FF), night ? H(0x4B3A8E) : H(0xD9F4FF));
            if (night)
            {
                float mx = x + w * 0.66f, my = y + h * 0.34f;
                r.Glow(mx, my, 150, H(0xFFF3B0, 0.45f));
                r.Orb(mx, my, 56, H(0xFFFCE0), H(0xFFE08A));
                r.Circle(mx - 18, my - 8, 9, H(0xF2D070, 0.7f)); r.Circle(mx + 16, my + 18, 13, H(0xF2D070, 0.7f));
                for (int i = 0; i < 14; i++)
                    r.Sparkle(x + 20 + Hash(i) * (w - 40), y + 20 + Hash(i + 40) * (h - 40), 4 + 6 * Math.Abs(Sin(time * 1.5f + i)), H(0xFFFFFF, 0.85f));
            }
            else
            {
                r.Glow(x + w * 0.76f, y + h * 0.24f, 90, H(0xFFF08A, 0.9f));
                r.Circle(x + w * 0.76f, y + h * 0.24f, 32, H(0xFFE34D));
                float drift = (time * 12) % (w - 130);
                Cloud(r, x + 40 + drift, y + h * 0.45f, 0.8f, H(0xFFFFFF, 0.92f));
                r.Fan(x + w * 0.3f, y + h, w * 0.36f, h * 0.3f, 3.14159f, 6.28318f, H(0x9BE38E));
                r.Fan(x + w * 0.74f, y + h, w * 0.3f, h * 0.22f, 3.14159f, 6.28318f, H(0x7FD682));
            }
            r.Rect(x + w / 2 - 6, y, 12, h, night ? H(0x6B54A8) : H(0xFFFFFF, 0.95f));
            r.Rect(x, y + h / 2 - 6, w, 12, night ? H(0x6B54A8) : H(0xFFFFFF, 0.95f));
        }

        private static void Plant(Renderer r, float x, float y, float time)
        {
            for (int i = 0; i < 7; i++)
            {
                float a = -1.3f + i * 0.43f + Sin(time + i) * 0.03f;
                r.Ellipse(x + Sin(a) * 60, y - 90 - Cos(a) * 55, 24, 62, a, H(i % 2 == 0 ? 0x86D9A0 : 0x6BC98C));
            }
            r.Quad(x - 48, y - 70, x + 48, y - 70, x + 34, y, x - 34, y, H(0xFFA58A));
            r.RoundRect(x - 56, y - 84, 112, 24, 10, H(0xFFBDA6));
            r.Arc(x - 14, y - 40, 7, 3.6f, 5.9f, 4, H(0x8A4A55)); r.Arc(x + 14, y - 40, 7, 3.6f, 5.9f, 4, H(0x8A4A55));
            r.Arc(x, y - 34, 8, 0.5f, 2.6f, 4, H(0x8A4A55));
        }

        private static void CatPicture(Renderer r, float x, float y, int variant)
        {
            uint[] mats = { H(0xFFE9A8), H(0xBFE8FF), H(0xD9F7C8) };
            r.RoundRect(x - 82, y - 72, 164, 144, 18, H(0xC98A5E));
            r.RoundRect(x - 68, y - 58, 136, 116, 10, mats[variant % 3]);
            uint fur = variant % 2 == 0 ? H(0xF4A460) : H(0xB9B4D8);
            r.Tri(x - 44, y - 8, x - 36, y - 46, x - 12, y - 24, fur); r.Tri(x + 44, y - 8, x + 36, y - 46, x + 12, y - 24, fur);
            r.Ellipse(x, y + 8, 46, 38, fur);
            r.Arc(x - 17, y + 4, 8, 3.5f, 5.9f, 4, Ink); r.Arc(x + 17, y + 4, 8, 3.5f, 5.9f, 4, Ink);
            r.Circle(x, y + 16, 5, H(0xFF7FA3));
            r.Arc(x - 7, y + 20, 7, 0.4f, 2.7f, 3, Ink); r.Arc(x + 7, y + 20, 7, 0.4f, 2.7f, 3, Ink);
        }

        private static void Jar(Renderer r, float x, float y, uint filling)
        {
            r.RoundRect(x - 30, y - 74, 60, 74, 18, H(0xFFFFFF, 0.75f));
            r.RoundRect(x - 24, y - 52, 48, 46, 14, filling);
            r.RoundRect(x - 26, y - 88, 52, 18, 7, H(0xFF8FA8));
            r.RoundRect(x - 20, y - 66, 8, 48, 4, H(0xFFFFFF, 0.7f));
        }

        private static void FairyLights(Renderer r, float offset, float y, float time, float viewW)
        {
            const float span = 420;
            float start = -(offset % span) - span;
            uint[] colours = { H(0xFF8FC0), H(0xFFE066), H(0x8CF0C0), H(0x8CD8FF), H(0xC9A0FF) };
            for (float sx = start; sx < viewW + span; sx += span)
                for (int i = 0; i < 8; i++)
                {
                    float k = i / 8f, k2 = (i + 1) / 8f;
                    float x0 = sx + k * span, y0 = y + Sin(k * 3.14159f) * 46;
                    r.Line(x0, y0, sx + k2 * span, y + Sin(k2 * 3.14159f) * 46, 3, H(0x6B5B8E, 0.7f));
                    if (i % 2 == 1)
                    {
                        uint c = colours[(i / 2 + (int)((sx + offset) / span + 1000)) % 5];
                        float glow = 0.35f + 0.25f * Sin(time * 3 + i + sx * 0.01f);
                        r.Glow(x0, y0 + 16, 34, C.Alpha(c, glow));
                        r.Ellipse(x0, y0 + 14, 8, 12, c);
                        r.Circle(x0 - 2, y0 + 10, 2.5f, C.White);
                    }
                }
        }

        public static void Background(Renderer r, Theme theme, float camX, float camY, float time)
        {
            r.ResetCamera();
            float w = r.ViewW;
            uint top, bottom;
            switch (theme)
            {
                case Theme.Living: top = H(0xFFE3F1); bottom = H(0xFFC2AE); break;
                case Theme.Kitchen: top = H(0xE4FFF4); bottom = H(0xAEE9DA); break;
                case Theme.Bathroom: top = H(0xE3F7FF); bottom = H(0xA9D2FF); break;
                case Theme.Garage: top = H(0xD6C8FF); bottom = H(0x9D90D6); break;
                default: top = H(0x2A2066); bottom = H(0x6C4AA8); break;
            }
            r.RectV(0, 0, w, 1080, top, bottom);
            float drop = -(camY + 930) * 0.35f; // vertical parallax

            // wallpaper pattern
            const float cell = 150;
            float ox = -((camX * 0.2f) % (cell * 2)), oy = (drop * 0.6f) % cell;
            for (int ix = -1; ix < w / cell + 3; ix++)
                for (int iy = -2; iy < 1080 / cell + 1; iy++)
                {
                    float px = ox + ix * cell, py = oy + iy * cell + (ix % 2 == 0 ? 0 : cell / 2);
                    switch (theme)
                    {
                        case Theme.Living: r.Heart(px, py, 14, H(0xFFFFFF, 0.33f)); break;
                        case Theme.Kitchen: r.RoundRect(px - 70, py - 70, 140, 140, 18, H(0xFFFFFF, 0.2f)); break;
                        case Theme.Bathroom: r.RoundRect(px - 72, py - 72, 144, 144, 12, H(0xFFFFFF, 0.24f)); break;
                        case Theme.Garage:
                            r.RoundRect(px - 72, py - 34, 144, 66, 10, H(0xFFFFFF, 0.09f)); r.RoundRect(px - 2, py + 40, 144, 66, 10, H(0x3D2E70, 0.09f)); break;
                        default: r.Sparkle(px, py, 6 + 5 * Math.Abs(Sin(time + ix * 2 + iy * 3)), H(0xFFFFFF, 0.3f)); break;
                    }
                }

            // large scenery, parallax 0.4
            const float spacing = 640;
            float scroll = camX * 0.4f;
            int first = (int)Math.Floor(scroll / spacing) - 1;
            for (int i = first; i < first + (int)(w / spacing) + 3; i++)
            {
                float x = i * spacing - scroll + 160;
                float floor = 940 + drop;
                int pick = ((i % 4) + 4) % 4;
                switch (theme)
                {
                    case Theme.Living:
                        if (pick == 0) Window(r, x, 280 + drop, 320, 360, false, time);
                        else if (pick == 1) { CatPicture(r, x + 90, 380 + drop, i); CatPicture(r, x + 290, 470 + drop, i + 1); Plant(r, x + 190, floor, time); }
                        else if (pick == 2)
                        {
                            r.Line(x + 150, floor, x + 150, 460 + drop, 14, H(0xB98A72));
                            r.Glow(x + 150, 460 + drop, 250, H(0xFFF2A8, 0.55f));
                            r.Quad(x + 100, 390 + drop, x + 200, 390 + drop, x + 240, 490 + drop, x + 60, 490 + drop, H(0xFFD98A), H(0xFFD98A), H(0xFFB46A), H(0xFFB46A));
                        }
                        else
                        {
                            r.RoundRect(x, 420 + drop, 340, 520, 24, H(0xDB9C7C, 0.75f));
                            for (int s = 0; s < 3; s++)
                            {
                                float sy = 560 + s * 150 + drop;
                                for (int k = 0; k < 9; k++)
                                {
                                    uint[] books = { H(0xFF9AAE), H(0x9AD4FF), H(0xFFE08A), H(0xB6F0B0), H(0xD3B0FF) };
                                    float bh = 70 + Hash(i * 31 + s * 7 + k) * 40;
                                    r.RoundRect(x + 24 + k * 33, sy - bh, 28, bh, 6, books[(k + s) % 5]);
                                }
                                r.Rect(x + 14, sy, 312, 16, H(0xB9775C));
                            }
                        }
                        break;
                    case Theme.Kitchen:
                        if (pick == 0) Window(r, x, 260 + drop, 300, 300, false, time);
                        else if (pick == 1)
                        {
                            r.RoundRect(x, 470 + drop, 360, 22, 9, H(0xD99A6C));
                            Jar(r, x + 60, 470 + drop, H(0xFFB067)); Jar(r, x + 160, 470 + drop, H(0xFF7F9E)); Jar(r, x + 270, 470 + drop, H(0xA5E06A));
                            r.RoundRect(x + 40, 260 + drop, 280, 22, 9, H(0xD99A6C));
                            Jar(r, x + 110, 260 + drop, H(0xC9A0FF)); Jar(r, x + 230, 260 + drop, H(0xFFE066));
                        }
                        else if (pick == 2)
                        {
                            r.RoundRect(x, 330 + drop, 380, 14, 6, H(0x8FB8B0));
                            for (int k = 0; k < 3; k++)
                            {
                                float px = x + 70 + k * 120, sw = Sin(time * 1.2f + k) * 4;
                                r.Line(px, 344 + drop, px + sw, 420 + drop, 8, H(0x7A6A9A));
                                r.Circle(px + sw, 465 + drop, 46 - k * 6, H(0xFF9FB6)); r.Circle(px + sw, 465 + drop, 32 - k * 5, H(0xE9728F));
                            }
                        }
                        else
                        {
                            r.RoundRect(x, 620 + drop, 360, 320, 20, H(0xFFFFFF, 0.55f));
                            r.RoundRect(x + 20, 645 + drop, 150, 270, 14, H(0x9ADBC9, 0.7f)); r.RoundRect(x + 190, 645 + drop, 150, 270, 14, H(0x9ADBC9, 0.7f));
                        }
                        break;
                    case Theme.Bathroom:
                        if (pick == 0) Window(r, x + 30, 250 + drop, 250, 260, false, time);
                        else if (pick == 1)
                        {
                            r.Ellipse(x + 170, 420 + drop, 150, 190, H(0xFFB6D5)); r.Ellipse(x + 170, 420 + drop, 128, 168, H(0xD8F6FF));
                            r.Line(x + 100, 350 + drop, x + 170, 280 + drop, 16, H(0xFFFFFF, 0.8f)); r.Line(x + 110, 410 + drop, x + 220, 300 + drop, 8, H(0xFFFFFF, 0.7f));
                        }
                        else if (pick == 2)
                        {
                            r.RoundRect(x + 40, 450 + drop, 260, 12, 6, H(0x9FB8E0));
                            r.RoundRect(x + 70, 455 + drop, 90, 230, 16, H(0xFFB0C8)); r.RoundRect(x + 180, 455 + drop, 90, 190, 16, H(0xFFE08A));
                        }
                        break;
                    case Theme.Garage:
                        if (pick == 0) Window(r, x + 30, 240 + drop, 280, 220, true, time);
                        else if (pick == 1)
                        {
                            r.RoundRect(x, 340 + drop, 380, 300, 22, H(0xE8C39A, 0.8f));
                            r.Line(x + 70, 390 + drop, x + 70, 560 + drop, 22, H(0xFF8FA8)); r.RoundRect(x + 30, 380 + drop, 80, 46, 12, H(0x8C86B8));
                            r.Line(x + 180, 400 + drop, x + 180, 570 + drop, 18, H(0x8C86B8)); r.Ring(x + 180, 390 + drop, 26, 16, H(0x8C86B8));
                            r.Line(x + 270, 390 + drop, x + 270, 470 + drop, 24, H(0x7FD6C0)); r.Line(x + 270, 470 + drop, x + 270, 580 + drop, 10, H(0x8C86B8));
                        }
                        else if (pick == 2)
                        {
                            for (int s = 0; s < 3; s++)
                            {
                                float sy = 520 + s * 170 + drop;
                                r.Rect(x, sy, 380, 18, H(0x6E5C97, 0.7f));
                                r.RoundRect(x + 30, sy - 100, 110, 100, 12, H(0xFFB86B, 0.8f)); r.RoundRect(x + 170, sy - 75, 160, 75, 12, H(0x86C9F0, 0.8f));
                            }
                        }
                        break;
                    default:
                        if (pick == 0) Window(r, x + 20, 180 + drop, 320, 330, true, time);
                        else if (pick == 1)
                        {
                            r.RoundRect(x, floor - 200, 220, 200, 18, H(0x8A62B8, 0.7f)); r.RoundRect(x + 40, floor - 340, 170, 140, 18, H(0xA274C8, 0.7f));
                            r.Rect(x + 96, floor - 200, 26, 200, H(0xFFD98A, 0.6f));
                        }
                        else if (pick == 2)
                        {
                            for (int k = 0; k < 4; k++)
                            {
                                float px = x + k * 110, len = 130 + Hash(i * 7 + k) * 190;
                                float sw = Sin(time + k + i) * 10;
                                r.Line(px, 0, px + sw, len + drop, 2, H(0xD9C8FF, 0.6f));
                                r.Glow(px + sw, len + drop, 50, H(0xFFE88A, 0.5f));
                                r.Star(px + sw, len + drop, 24, 5, 0.5f, Sin(time + k) * 0.2f, H(0xFFE88A));
                            }
                        }
                        r.Line(x + 420, 0, x + 420, 1080, 40, H(0x3B2A6E, 0.55f));
                        r.Line(x + 420, 160 + drop, x + 640, 0, 28, H(0x3B2A6E, 0.55f));
                        break;
                }
            }
            if (theme == Theme.Living || theme == Theme.Garage || theme == Theme.Attic) FairyLights(r, camX * 0.55f, 115 + drop * 0.5f, time, w);

            // soft floating bokeh
            for (int i = 0; i < 26; i++)
            {
                float px = ((Hash(i) * 2400 - camX * (0.15f + Hash(i + 9) * 0.3f) + time * 8 * Hash(i + 5)) % (w + 200) + w + 200) % (w + 200) - 100;
                float py = (Hash(i + 3) * 1000 + Sin(time * 0.5f + i) * 30);
                if (theme == Theme.Bathroom)
                {
                    py = 1100 - ((time * (30 + Hash(i) * 40) + Hash(i + 3) * 1200) % 1200);
                    float rad = 10 + Hash(i + 7) * 26;
                    r.Ring(px, py, rad, 3, H(0xFFFFFF, 0.55f));
                    r.Circle(px - rad * 0.35f, py - rad * 0.35f, rad * 0.18f, H(0xFFFFFF, 0.8f));
                }
                else r.Glow(px, py, 14 + Hash(i + 7) * 40, H(theme == Theme.Attic ? 0xC9B0FF : 0xFFFFFF, 0.3f));
            }
        }

        // ------------------------------------------------------------ level geometry
        private static void Slab(Renderer r, float x, float y, float w, float h, float rad, uint top, uint bottom)
        {
            r.RoundRect(x - 3, y - 3, w + 6, h + 6, rad + 3, Ink);
            r.RoundRectV(x, y, w, h, rad, top, bottom);
            if (w > 30) r.RoundRect(x + rad * 0.6f, y + 3, Math.Min(w - rad * 1.2f, w * 0.7f), Math.Min(6, h * 0.2f), 3, H(0xFFFFFF, 0.6f));
        }

        private static void FloorBlock(Renderer r, Block b, Theme theme, float left, float right)
        {
            float x0 = Math.Max(b.X, left), x1 = Math.Min(b.Right, right);
            if (x1 <= x0) return;
            uint a, c, lip;
            float tile;
            switch (theme)
            {
                case Theme.Living: a = H(0xE8A673); c = H(0xDB9260); lip = H(0xFFC894); tile = 190; break;
                case Theme.Kitchen: a = H(0xFFF3E6); c = H(0xFFB7C5); lip = H(0xFFFFFF); tile = 90; break;
                case Theme.Bathroom: a = H(0x8FC3F2); c = H(0x79B0E6); lip = H(0xD5EEFF); tile = 110; break;
                case Theme.Garage: a = H(0xA9A2C9); c = H(0x9A92BC); lip = H(0xD3CDEB); tile = 260; break;
                default: a = H(0x8C5E96); c = H(0x7B4E87); lip = H(0xB885BE); tile = 170; break;
            }
            for (int i = (int)(x0 / tile); i * tile < x1; i++)
            {
                float tx0 = Math.Max(x0, i * tile), tx1 = Math.Min(x1, (i + 1) * tile);
                if (theme == Theme.Kitchen)
                {
                    r.Rect(tx0, 0, tx1 - tx0, 60, i % 2 == 0 ? a : c);
                    r.Rect(tx0, 60, tx1 - tx0, 90, i % 2 == 0 ? C.Shade(c, 0.88f) : C.Shade(a, 0.88f));
                }
                else
                {
                    uint col = i % 2 == 0 ? a : c;
                    r.RectV(tx0, 0, tx1 - tx0, b.H, col, C.Shade(col, 0.68f));
                    r.Rect(tx0, 0, 3, b.H, H(0x43305F, 0.3f));
                    if (theme == Theme.Living || theme == Theme.Attic) { r.Rect(tx0, 60 + (i % 3) * 22, tx1 - tx0, 3, H(0x43305F, 0.22f)); r.Circle((tx0 + tx1) / 2, 34, 4, H(0x43305F, 0.22f)); }
                }
            }
            r.Rect(x0, -2, x1 - x0, 12, lip);
            r.Rect(x0, -4, x1 - x0, 3, Ink);
            if (b.Slippery)
            {
                r.RectV(x0, -2, x1 - x0, 22, H(0x3A2E55, 0.9f), H(0x3A2E55, 0.4f));
                for (float sx = x0 + 30; sx < x1 - 40; sx += 120) r.Ellipse(sx, 5, 30, 4, H(0x8CE8FF, 0.6f));
            }
        }

        public static void BlockArt(Renderer r, Block b, Theme theme, float time, float left, float right)
        {
            if (b.Style == Style.Floor) { FloorBlock(r, b, theme, left, right); return; }
            if (b.Right < left - 60 || b.X > right + 60) return;
            float x = b.X, y = b.Y, w = b.W, h = b.H;
            if (b.Crumbles)
            {
                if (b.Open) { r.RoundRect(x, y, w, h, 10, H(0xFFFFFF, 0.14f)); return; }
                if (b.Crumble >= 0) { x += Sin(time * 70) * 5; y += b.Crumble * 8; }
            }
            switch (b.Style)
            {
                case Style.Sofa:
                    Slab(r, x - 14, y + 22, w + 28, h - 22, 34, H(0xFF9EC0), H(0xE0628F));
                    for (int i = 0; i < 3; i++) Slab(r, x + 6 + i * (w - 12) / 3, y, (w - 12) / 3 - 4, 46, 20, H(0xFFC2D8), H(0xFF85AD));
                    for (int i = 0; i < 3; i++) r.Circle(x + (i + 0.5f) * w / 3, y + h * 0.66f, 7, H(0xB8447A));
                    break;
                case Style.Wood:
                    Slab(r, x, y, w, h, 16, H(0xF6C08A), H(0xC9835A));
                    Slab(r, x + 16, y + 26, w - 32, h - 52, 12, H(0xE8A96F), H(0xD19260));
                    r.Line(x + w / 2, y + 30, x + w / 2, y + h - 30, 4, Ink);
                    r.Circle(x + w / 2 - 18, y + h / 2, 9, H(0xFFE066)); r.Circle(x + w / 2 + 18, y + h / 2, 9, H(0xFFE066));
                    break;
                case Style.Counter:
                    Slab(r, x + 8, y + 16, w - 16, h - 16, 10, H(0xB4F0E0), H(0x6CC5B8));
                    for (float cx = x + 26; cx + 90 < x + w - 16; cx += 120)
                    {
                        r.RoundRect(cx, y + 44, 96, h - 62, 10, H(0xFFFFFF, 0.5f));
                        r.Circle(cx + 80, y + 44 + (h - 62) / 2, 7, H(0xFF85AD));
                    }
                    Slab(r, x - 6, y, w + 12, 26, 10, H(0xFFF9F0), H(0xE8D8C8));
                    break;
                case Style.Fridge:
                    Slab(r, x, y, w, h, 40, H(0xC6FFF0), H(0x62CDBE));
                    r.Line(x + 6, y + h * 0.36f, x + w - 6, y + h * 0.36f, 5, Ink);
                    r.RoundRect(x + w - 46, y + 40, 16, 120, 8, H(0xFFFFFF)); r.RoundRect(x + w - 46, y + h * 0.36f + 30, 16, 150, 8, H(0xFFFFFF));
                    r.Heart(x + 70, y + 80, 22, H(0xFF6FA8)); r.Star(x + 140, y + 130, 24, 5, 0.5f, 0.3f, H(0xFFE066)); r.Circle(x + 80, y + h * 0.6f, 18, H(0xC9A0FF));
                    break;
                case Style.Washer:
                    Slab(r, x, y, w, h, 26, H(0xFFFFFF), H(0xC6D4F2));
                    r.Circle(x + 36, y + 30, 11, H(0xFF85AD)); r.Circle(x + 70, y + 30, 11, H(0x7FD8FF)); r.RoundRect(x + w - 110, y + 20, 84, 22, 8, H(0x8CF6C0));
                    {
                        float cx = x + w / 2, cy = y + h * 0.6f, rad = Math.Min(w, h) * 0.3f;
                        r.Circle(cx, cy, rad + 12, Ink); r.Circle(cx, cy, rad + 8, H(0xAEBDE8));
                        r.Orb(cx, cy, rad, H(0xD8F6FF), H(0x5AA8E8));
                        for (int i = 0; i < 5; i++)
                        {
                            float a = time * 2.5f + i * 1.256f;
                            uint[] socks = { H(0xFF9AAE), H(0xFFE08A), H(0xB6F0B0), H(0xD3B0FF), H(0xFFFFFF) };
                            r.Ellipse(cx + Cos(a) * rad * 0.55f, cy + Sin(a) * rad * 0.55f, 18, 10, a, socks[i]);
                        }
                        r.Arc(cx, cy, rad * 0.75f, 3.6f, 4.6f, 7, H(0xFFFFFF, 0.8f));
                    }
                    break;
                case Style.Tire:
                    for (float ty = y; ty < y + h - 6; ty += 57)
                    {
                        float th = Math.Min(57, y + h - ty);
                        Slab(r, x, ty, w, th, 26, H(0x8A7BB0), H(0x4A3D6E));
                        r.RoundRect(x + 22, ty + th * 0.32f, w - 44, th * 0.3f, 8, H(0xC9BDEB, 0.55f));
                    }
                    break;
                case Style.Car:
                    if (y + h >= -2)
                    {
                        Slab(r, x, y, w, h - 36, 44, H(0x9CE0FF), H(0x3F94E0));
                        r.Circle(x + w - 34, y + 46, 20, H(0xFFF2A0)); r.Glow(x + w - 34, y + 46, 70, H(0xFFF2A0, 0.6f));
                        r.Circle(x + 34, y + 46, 16, H(0xFF7F8F));
                        for (int i = 0; i < 2; i++)
                        {
                            float cx = x + (i == 0 ? 140 : w - 140);
                            r.Circle(cx, y + h - 48, 50, Ink); r.Circle(cx, y + h - 48, 40, H(0x5A4A7E)); r.Circle(cx, y + h - 48, 18, H(0xFFFFFF)); r.Heart(cx, y + h - 50, 10, H(0xFF85AD));
                        }
                    }
                    else
                    {
                        Slab(r, x, y, w, h + 6, 50, H(0x9CE0FF), H(0x5AAAEC));
                        r.RoundRectV(x + 36, y + 28, w / 2 - 48, h - 44, 24, H(0xE8FBFF), H(0x9FD6F6));
                        r.RoundRectV(x + w / 2 + 12, y + 28, w / 2 - 48, h - 44, 24, H(0xE8FBFF), H(0x9FD6F6));
                        r.Line(x + 70, y + h - 40, x + 130, y + 44, 10, H(0xFFFFFF, 0.7f));
                    }
                    break;
                case Style.Tub:
                    Slab(r, x, y, w, h, 24, H(0xFFFFFF), H(0xC9DCF5));
                    Slab(r, x - 14, y - 2, w + 28, 26, 13, H(0xFFFFFF), H(0xE0EAFB));
                    break;
                case Style.Shelf:
                    r.Tri(x + 26, y + 20, x + 46, y + 20, x + 26, y + 46, H(0xB97C68));
                    r.Tri(x + w - 26, y + 20, x + w - 46, y + 20, x + w - 26, y + 46, H(0xB97C68));
                    Slab(r, x, y, w, h, 11, H(0xFFD3A6), H(0xDB9A72));
                    break;
                case Style.Table:
                    r.Rect(x + 22, y + 20, 14, -y - 20, H(0xB97C68, 0.85f)); r.Rect(x + w - 36, y + 20, 14, -y - 20, H(0xB97C68, 0.85f));
                    Slab(r, x, y, w, h, 11, H(0xFFE1B8), H(0xE0A474));
                    break;
                case Style.Drawer:
                    Slab(r, x, y, w, h + 8, 12, H(0xFFD9E6), H(0xF094BA));
                    r.RoundRect(x + w / 2 - 28, y + 13, 56, 9, 4.5f, H(0xFFFFFF));
                    break;
                case Style.Tile:
                    Slab(r, x, y, w, h, 8, H(0xD8F8FF), H(0x86CBE8));
                    for (float tx = x + 46; tx < x + w - 10; tx += 46) r.Rect(tx, y + 2, 3, h - 4, H(0xFFFFFF, 0.7f));
                    break;
                case Style.Soap:
                    Slab(r, x, y, w, h, 12, H(0xFFD6F0), H(0xF28AC8));
                    for (int i = 0; i < 4; i++) r.Ring(x + 20 + i * (w - 40) / 3, y + 2 + Sin(time * 3 + i) * 4 - 8, 6 + i % 2 * 4, 2.5f, H(0xFFFFFF, 0.9f));
                    break;
                case Style.Pipe:
                    Slab(r, x, y, w, h, 12, H(0xF4F8FF), H(0x8FA8D8));
                    Slab(r, x - 6, y - 4, 22, h + 8, 6, H(0xC9D8F8), H(0x7C90C4)); Slab(r, x + w - 16, y - 4, 22, h + 8, 6, H(0xC9D8F8), H(0x7C90C4));
                    break;
                case Style.Metal:
                    Slab(r, x, y, w, h, 7, H(0xE6E0FF), H(0x8E84BA));
                    for (float tx = x + 18; tx < x + w - 8; tx += 56) r.Circle(tx, y + 13, 4.5f, H(0x55447F));
                    break;
                case Style.Book:
                    Slab(r, x, y, w, h, 7, H(0xB8E4FF), H(0x6AA8E8));
                    r.Rect(x + 10, y + h - 8, w - 20, 5, H(0xFFF7E0));
                    r.Rect(x + 30, y + 2, 12, h - 4, H(0xFFE066)); r.Rect(x + w - 44, y + 2, 12, h - 4, H(0xFFE066));
                    break;
                case Style.Beam:
                    Slab(r, x, y, w, h, 9, H(0xD9A0C8), H(0x8A5590));
                    r.Line(x + 14, y + 14, x + w - 30, y + 15, 2.5f, H(0x43305F, 0.45f));
                    if (b.Crumbles) { r.Line(x + w * 0.4f, y, x + w * 0.46f, y + h, 3, Ink); r.Line(x + w * 0.72f, y, x + w * 0.67f, y + h, 3, Ink); }
                    break;
                case Style.Cushion:
                    {
                        float bounce = Sin(time * 5) * 2;
                        Slab(r, x, y + bounce, w, h, 17, H(0xFFF0A0), H(0xFFB02E));
                        r.Arc(x + w / 2 - 24, y + 14 + bounce, 7, 3.5f, 5.9f, 3.5f, Ink); r.Arc(x + w / 2 + 24, y + 14 + bounce, 7, 3.5f, 5.9f, 3.5f, Ink);
                        r.Arc(x + w / 2, y + 16 + bounce, 8, 0.4f, 2.7f, 3.5f, Ink);
                        r.Ellipse(x + 26, y + 21 + bounce, 9, 5, H(0xFF6F9C, 0.55f)); r.Ellipse(x + w - 26, y + 21 + bounce, 9, 5, H(0xFF6F9C, 0.55f));
                    }
                    break;
                case Style.Bubble:
                    {
                        float bounce = Sin(time * 4 + x) * 3;
                        r.Ellipse(x + w / 2, y + 22 + bounce, w / 2 + 4, 27, H(0x6FB8F0));
                        r.Orb(x + w / 2, y + 22 + bounce, w / 2, 24, H(0xFFFFFF, 0.9f), H(0x9EDCFF, 0.95f), -0.3f, -0.4f);
                        r.Circle(x + w * 0.28f, y + 14 + bounce, 6, H(0xFFFFFF));
                    }
                    break;
                case Style.Gate:
                case Style.BossGate:
                    Door(r, b, time);
                    break;
                default:
                    Slab(r, x, y, w, h, 10, H(0xE0D0FF), H(0x9C86D0));
                    break;
            }
        }

        private static void Door(Renderer r, Block b, float time)
        {
            float open = b.OpenAnim;
            if (open >= 1) return;
            bool boss = b.Style == Style.BossGate;
            float x = b.X, y = b.Y - open * b.H, w = b.W, h = b.H;
            float a = 1 - open * 0.6f;
            r.Rect(x - 4, y, w + 8, h, C.Alpha(Ink, a));
            r.RectH(x, y, w, h, C.Alpha(boss ? H(0xD9A0FF) : H(0xFFB0CC), a), C.Alpha(boss ? H(0x6B3FA8) : H(0xE0628F), a));
            for (float s = y + 20; s < y + h - 30; s += 80)
                r.Quad(x, s, x + w, s + 34, x + w, s + 58, x, s + 24, C.Alpha(H(0xFFFFFF), 0.45f * a));
            float cy = y + h - 150;
            r.Circle(x + w / 2, cy, 46, C.Alpha(Ink, a)); r.Circle(x + w / 2, cy, 40, C.Alpha(H(0xFFE066), a));
            if (boss) Crown(r, x + w / 2, cy + 14, 22);
            else
            {
                r.Arc(x + w / 2, cy - 8, 13, 3.14159f, 6.28318f, 7, C.Alpha(Ink, a));
                r.RoundRect(x + w / 2 - 18, cy - 8, 36, 30, 7, C.Alpha(Ink, a));
            }
        }

        public static void HazardArt(Renderer r, Hazard h, float gameTime, float time)
        {
            if (h.Kind == HazardKind.Fire)
            {
                float baseY = h.Y + h.H;
                r.RoundRect(h.X, baseY - 8, h.W, 10, 5, H(0x5A4A7E));
                bool on = h.Active(gameTime);
                if (on)
                {
                    r.Glow(h.X + h.W / 2, baseY - 30, h.W * 0.8f, H(0xFF8A2B, 0.55f));
                    for (float fx = h.X + 24; fx < h.X + h.W - 10; fx += 40)
                    {
                        float len = 58 + Sin(time * 22 + fx) * 14;
                        r.Ellipse(fx, baseY - 20, 20, 18, H(0xFF7A45));
                        r.Tri(fx - 20, baseY - 20, fx + 20, baseY - 20, fx + Sin(time * 14 + fx) * 8, baseY - len - 14, H(0xFF7A45));
                        r.Ellipse(fx, baseY - 17, 11, 12, H(0xFFE27A));
                        r.Tri(fx - 11, baseY - 18, fx + 11, baseY - 18, fx, baseY - len + 8, H(0xFFE27A));
                        r.Arc(fx - 6, baseY - 18, 3, 3.6f, 5.9f, 2, Ink); r.Arc(fx + 6, baseY - 18, 3, 3.6f, 5.9f, 2, Ink);
                    }
                }
                else if (h.Warning(gameTime))
                    for (float fx = h.X + 24; fx < h.X + h.W - 10; fx += 40) r.Sparkle(fx, baseY - 18, 8 + Sin(time * 40 + fx) * 6, H(0xFFD447));
                return;
            }
            if (h.Kind == HazardKind.Cola) { ColaPuddle(r, h, time); return; }
            uint top = h.Kind == HazardKind.Water ? H(0x8FE0FF) : h.Kind == HazardKind.Oil ? H(0x6B5A9A) : H(0x3B2470);
            uint deep = h.Kind == HazardKind.Water ? H(0x2E86E0) : h.Kind == HazardKind.Oil ? H(0x241A40) : H(0x0D0626);
            if (h.Kind == HazardKind.Void)
            {
                r.RectV(h.X, 0, h.W, Level.FloorDepth, top, deep);
                for (int i = 0; i < h.W / 60; i++)
                    r.Sparkle(h.X + 30 + i * 60 + Sin(time + i) * 14, 40 + Hash(i) * 90, 4 + 7 * Math.Abs(Sin(time * 2 + i)), H(0xC9A0FF));
                r.Tri(h.X, 0, h.X + 34, 0, h.X, 34, H(0x43305F)); r.Tri(h.X + h.W, 0, h.X + h.W - 34, 0, h.X + h.W, 34, H(0x43305F));
                return;
            }
            r.RectV(h.X, 34, h.W, Level.FloorDepth - 34, top, deep);
            for (float wx = h.X; wx < h.X + h.W; wx += 40)
            {
                float ww = Math.Min(40, h.X + h.W - wx);
                r.Fan(wx + ww / 2, 36 + Sin(time * 4 + wx * 0.05f) * 5, ww / 2 + 1, 12, 3.14159f, 6.28318f, top);
            }
            for (int i = 0; i < h.W / 90; i++)
            {
                float bx = h.X + 45 + i * 90, k = (time * 0.6f + Hash(i)) % 1f;
                if (h.Kind == HazardKind.Water) r.Ring(bx + Sin(time * 2 + i) * 10, 130 - k * 80, 6, 2.5f, H(0xFFFFFF, 0.7f * (1 - k)));
                else r.Ellipse(bx, 58 + Sin(time + i) * 8, 24, 5, H(i % 2 == 0 ? 0x7FE8FF : 0xFF8AD0, 0.45f));
            }
        }

        /// <summary>A flat, sticky, fizzing brown spill on the floorboards, with the can that caused it.</summary>
        private static void ColaPuddle(Renderer r, Hazard h, float time)
        {
            float x0 = h.X, w = h.W;
            // the floor carries on underneath: this is a spill, not a pool
            var boards = new Block(); boards.X = x0; boards.W = w; boards.H = Level.FloorDepth;
            FloorBlock(r, boards, Theme.Living, x0, x0 + w);
            // irregular outline: one dark rim pass, then the liquid, then the gloss
            for (int pass = 0; pass < 3; pass++)
            {
                uint c = pass == 0 ? H(0x2A1208) : pass == 1 ? H(0x5C2A10) : H(0x8A431A);
                float grow = pass == 0 ? 5 : pass == 1 ? 0 : -9;
                int n = (int)(w / 46) + 1;
                for (int i = 0; i <= n; i++)
                {
                    float px = x0 + w * i / n, lobe = 14 + Hash(i * 13 + (int)x0) * 16;
                    r.Ellipse(px, 12 + Hash(i + 7) * 8, 38 + grow, lobe + grow, c);
                }
                r.RoundRect(x0 - grow, -5 - grow * 0.4f, w + grow * 2, 30 + grow, 12, c);
            }
            // splashes thrown clear of the main puddle
            r.Ellipse(x0 - 52, -2, 16, 6, H(0x5C2A10)); r.Ellipse(x0 - 82, -1, 7, 3, H(0x5C2A10));
            r.Ellipse(x0 + w + 46, -2, 13, 5, H(0x5C2A10));
            // caramel shine and fizz
            for (float sx = x0 + 34; sx < x0 + w - 50; sx += 130) r.Ellipse(sx + 20, 3, 38, 4, H(0xE8A060, 0.65f));
            for (int i = 0; i < w / 26; i++)
            {
                float bx = x0 + 14 + Hash(i + 3) * (w - 28), k = (time * (0.5f + Hash(i) * 0.6f) + Hash(i + 11)) % 1f;
                float rad = 3 + Hash(i + 5) * 5;
                r.Circle(bx, 4 + Hash(i + 2) * 14, rad * (0.5f + k * 0.5f), H(0xF6D3A8, 0.85f * (1 - k)));
                if (i % 4 == 0) r.Circle(bx + 3, -6 - k * 22, 2.5f, H(0xF6D3A8, 0.8f * (1 - k)));
            }
            // the tipped can, lying at the edge of the spill
            float cx = x0 - 40, cy = -24;
            r.RoundRect(cx - 40, cy - 24, 80, 46, 14, Ink);
            r.RoundRectV(cx - 36, cy - 20, 72, 38, 11, H(0xFF6A6A), H(0xB81E36));
            r.Line(cx - 20, cy + 6, cx + 22, cy - 10, 8, H(0xFFFFFF, 0.9f));
            r.Ellipse(cx + 36, cy - 1, 9, 21, Ink); r.Ellipse(cx + 36, cy - 1, 6, 18, H(0xD8DCEC));
            r.Ellipse(cx + 37, cy + 3, 3, 7, H(0x2A1208));
            r.Line(cx + 40, cy + 8, x0 + 6, 0, 9, H(0x5C2A10));
        }

        public static void VentArt(Renderer r, Updraft u, float time)
        {
            for (int i = 0; i < 16; i++)
            {
                float k = (time * 0.7f + Hash(i)) % 1f;
                float x = u.X + 20 + Hash(i + 50) * (u.W - 40) + Sin(time * 3 + i) * 10;
                float y = u.Y + u.H - k * u.H;
                r.Line(x, y, x, y + 46, 5, H(0xFFFFFF, 0.42f * (1 - k)));
                if (i % 4 == 0) r.Sparkle(x, y - 12, 9, H(0xFFE6A0, 0.8f * (1 - k)));
            }
            r.RectV(u.X, u.Y, u.W, u.H, H(0xFFD9A0, 0), H(0xFFD9A0, 0.24f));
            r.RoundRect(u.X - 8, -12, u.W + 16, 16, 7, Ink);
            for (float x = u.X + 8; x < u.X + u.W - 8; x += 28) r.RoundRect(x, -9, 14, 9, 3, H(0xFFB36B));
        }

        // ------------------------------------------------------------ dirt
        public static void DirtArt(Renderer r, Dirt d, float time)
        {
            float t = time + d.Seed;
            float x = d.X, y = d.Y;
            switch (d.Kind)
            {
                case DirtKind.Dust:
                    {
                        float bob = Sin(t * 3) * 1.5f;
                        r.Circle(x - 7, y + 1 + bob, 9, H(0x6E5C97)); r.Circle(x + 7, y + 1 + bob, 9, H(0x6E5C97)); r.Circle(x, y - 4 + bob, 11, H(0x6E5C97));
                        r.Circle(x - 7, y + 1 + bob, 7, H(0xC9C0DD)); r.Circle(x + 7, y + 1 + bob, 7, H(0xC9C0DD)); r.Circle(x, y - 4 + bob, 9, H(0xDAD3EA));
                        r.Circle(x - 3.5f, y - 3 + bob, 2, Ink); r.Circle(x + 3.5f, y - 3 + bob, 2, Ink);
                        break;
                    }
                case DirtKind.Crumb:
                    r.Star(x, y, 13, 6, 0.75f, d.Seed * 0.7f, H(0x8A4E2C));
                    r.Star(x, y, 10, 6, 0.75f, d.Seed * 0.7f, H(0xFFC56B));
                    r.Circle(x - 3, y - 2, 2.2f, H(0x8A4E2C)); r.Circle(x + 3, y + 3, 1.8f, H(0x8A4E2C));
                    break;
                case DirtKind.Pile:
                    {
                        float b = Sin(t * 2) * 1.5f;
                        r.Ellipse(x, y + 8, 36, 11, H(0x6E5C97));
                        r.Circle(x - 16, y + 1, 17, H(0x6E5C97)); r.Circle(x + 16, y + 1, 17, H(0x6E5C97)); r.Circle(x, y - 10 + b, 22, H(0x6E5C97));
                        r.Orb(x - 16, y + 1, 14, H(0xE4DEF2), H(0xAFA3CC)); r.Orb(x + 16, y + 1, 14, H(0xE4DEF2), H(0xAFA3CC)); r.Orb(x, y - 10 + b, 19, H(0xEEE9F8), H(0xB9ADD6));
                        r.Arc(x - 8, y - 11 + b, 4, 0.3f, 2.8f, 2.5f, Ink); r.Arc(x + 8, y - 11 + b, 4, 0.3f, 2.8f, 2.5f, Ink);
                        r.Ellipse(x - 13, y - 3 + b, 5, 3, Blush); r.Ellipse(x + 13, y - 3 + b, 5, 3, Blush);
                        break;
                    }
                case DirtKind.Web:
                    {
                        const float rad = 44;
                        r.Glow(x, y, 60, H(0xFFFFFF, 0.35f));
                        for (int i = 0; i < 8; i++)
                        {
                            float a = i * 0.785f;
                            r.Line(x, y, x + Cos(a) * rad, y + Sin(a) * rad, 6, H(0x43305F));
                            r.Line(x, y, x + Cos(a) * rad, y + Sin(a) * rad, 2.5f, C.White);
                            for (int k = 1; k <= 3; k++)
                            {
                                float rr = rad * k / 3.3f;
                                r.Line(x + Cos(a) * rr, y + Sin(a) * rr, x + Cos(a + 0.785f) * rr, y + Sin(a + 0.785f) * rr, 1.8f, H(0xFFFFFF, 0.9f));
                            }
                        }
                        r.Sparkle(x + 18, y - 20, 7 + Sin(t * 5) * 4, H(0xFFF7B0));
                        break;
                    }
                case DirtKind.Grime:
                    Grime(r, d, t);
                    return; // has its own glints
                case DirtKind.Stain:
                    {
                        float w = d.Width / 2 * (1 - d.Scrub * 0.4f);
                        float a = 1 - d.Scrub * 0.5f;
                        r.Ellipse(x, y - 3, w + 4, 13, H(0x43305F, a));
                        r.Ellipse(x, y - 3, w, 10, H(0x8A4FA8, a));
                        r.Ellipse(x - w * 0.55f, y - 7, w * 0.28f, 9, H(0x8A4FA8, a)); r.Ellipse(x + w * 0.45f, y - 6, w * 0.34f, 8, H(0x8A4FA8, a));
                        r.Ellipse(x - w * 0.3f, y - 7, w * 0.22f, 3, H(0xE6B8FF, 0.85f * a));
                        r.Circle(x - 11, y - 9, 3, C.Alpha(C.White, a)); r.Circle(x + 11, y - 9, 3, C.Alpha(C.White, a));
                        r.Circle(x - 11, y - 8.5f, 1.8f, C.Alpha(Ink, a)); r.Circle(x + 11, y - 8.5f, 1.8f, C.Alpha(Ink, a));
                        break;
                    }
            }
            float tw = Sin(t * 2.2f);
            if (tw > 0.8f && d.Kind != DirtKind.Web) r.Sparkle(x + 12, y - 18, (tw - 0.8f) * 55, H(0xFFFFFF));
        }

        /// <summary>A glossy, sulky blob of goo glued to the floor. It stretches upwards while it is being sucked off.</summary>
        private static void Grime(Renderer r, Dirt d, float t)
        {
            float x = d.X, y = d.Y; // the floor line
            float pull = Math.Min(1, d.Scrub);
            bool tug = pull > 0;
            float wob = tug ? Sin(t * 42) * 3 * (1 - pull) : 0;
            float breathe = Sin(t * 2.6f) * 2.5f;
            float w = 50 * (1 - pull * 0.45f), h = (38 + breathe) * (1 + pull * 0.55f) * (1 - pull * 0.25f);
            uint rim = H(0x241036), dark = H(0x4A1E78), mid = H(0x8A45C8), lime = H(0xB8FF5A);

            r.Glow(x, y - 20, 90, H(0xB060FF, 0.35f + 0.1f * Sin(t * 3)));
            // sticky feet gripping the floor: they thin out as the goo gives way
            for (int i = -2; i <= 2; i++)
            {
                if (i == 0) continue;
                float fx = x + i * 27, thick = (11 - Math.Abs(i) * 2) * (1 - pull * 0.7f);
                r.Line(x + i * 8 + wob, y - 12, fx, y - 3, thick + 5, rim);
                r.Line(x + i * 8 + wob, y - 12, fx, y - 3, thick, dark);
                r.Ellipse(fx, y - 3, thick + 2, thick * 0.5f + 1, dark);
            }
            // body: rim, glossy dome, curl on top
            float cy = y - h * 0.62f;
            float tipX = x + wob + Sin(t * 1.7f) * 6 + pull * 8, tipY = cy - h * 0.62f - 14 - pull * 22;
            r.Ellipse(x + wob, y - 6, w + 9, 12, rim);
            r.Ellipse(x + wob, cy, w + 4, h * 0.72f + 4, rim);
            r.Tri(x - 17 + wob, cy - h * 0.55f, x + 17 + wob, cy - h * 0.55f, tipX, tipY - 6, rim);
            r.Circle(tipX, tipY - 2, 8, rim);
            r.Orb(x + wob, y - 7, w + 5, 9, mid, dark, 0, -0.3f);
            r.Orb(x + wob, cy, w, h * 0.72f, mid, dark, -0.35f, -0.45f);
            r.Tri(x - 13 + wob, cy - h * 0.58f, x + 13 + wob, cy - h * 0.58f, tipX, tipY, mid);
            r.Circle(tipX, tipY - 1, 5, H(0xB57CEB));
            // wet highlights and a few bubbles inside
            r.Ellipse(x - w * 0.46f + wob, cy - h * 0.34f, 11, 6, -0.6f, H(0xFFFFFF, 0.85f));
            r.Circle(x - w * 0.62f + wob, cy - h * 0.1f, 3, H(0xFFFFFF, 0.7f));
            r.Circle(x + w * 0.55f + wob, cy + h * 0.2f, 5, H(0xD9A8FF, 0.75f));
            r.Circle(x + w * 0.66f + wob, cy - h * 0.04f, 2.5f, H(0xD9A8FF, 0.75f));
            r.Circle(x - w * 0.5f + wob, cy + h * 0.34f, 3.5f, H(0xD9A8FF, 0.6f));

            // face
            float ey = cy - 2, ex = 16;
            bool blink = !tug && (t % 3.4f) < 0.12f;
            for (int side = -1; side <= 1; side += 2)
            {
                float px = x + side * ex + wob;
                if (blink) { r.Line(px - 9, ey, px + 9, ey, 4, rim); continue; }
                r.Ellipse(px, ey, tug ? 12 : 11, tug ? 14 : 11, rim);
                r.Ellipse(px, ey, tug ? 10 : 9, tug ? 12 : 9, C.White);
                r.Circle(px - side * 2, ey + (tug ? -2 : 2), tug ? 3.5f : 6, Ink);
                r.Circle(px - side * 2 - 2, ey - 1, 2, C.White);
                // cross eyebrows, or raised in alarm
                if (tug) r.Line(px - 9, ey - 18, px + 9, ey - 18, 4, rim);
                else r.Line(px + side * 11, ey - 17, px - side * 7, ey - 9, 5.5f, rim);
                r.Ellipse(x + side * 31 + wob, ey + 13, 7, 4, H(0xFF6FC0, 0.6f));
            }
            if (tug) { r.Ellipse(x + wob, ey + 18, 7, 9, rim); r.Ellipse(x + wob, ey + 21, 4, 3, H(0xFF6FC0)); }
            else
            {
                r.Arc(x + wob, ey + 22, 9, 3.7f, 5.7f, 4.5f, rim);
                r.Tri(x + 2 + wob, ey + 14, x + 9 + wob, ey + 15, x + 6 + wob, ey + 21, C.White); // one little fang
            }

            // stink wisps with a green tinge
            for (int i = -1; i <= 1; i += 2)
            {
                float k = (t * 0.55f + (i + 1) * 0.25f) % 1f;
                float sx = x + i * 40, sy = y - 58 - k * 34;
                for (int s = 0; s < 4; s++)
                    r.Circle(sx + Sin(t * 4 + s * 1.4f) * 5, sy - s * 6, 3 - s * 0.4f, C.Alpha(lime, 0.75f * (1 - k)));
            }

            if (tug)
            {
                // specks torn off, and how far it has come
                for (int i = 0; i < 5; i++)
                {
                    float k = (t * 2.4f + i * 0.2f) % 1f;
                    r.Circle(x + Sin(i * 2.3f) * w * (1 - k), cy - k * 70, 5 * (1 - k) + 1, mid);
                }
                r.RoundRect(x - 40, y - 112, 80, 16, 8, Ink);
                r.RoundRectV(x - 36, y - 108, Math.Max(8, 72 * pull), 8, 4, H(0xD9FFB0), H(0x55E07A));
            }
            else
            {
                float a = y - 100 + Sin(t * 6) * 5;
                r.Tri(x - 16, a - 3, x + 16, a - 3, x, a + 18, Ink);
                r.Tri(x - 10, a, x + 10, a, x, a + 13, H(0xFFE066));
                r.Sparkle(x + w - 4, cy - h * 0.6f, Math.Max(0, Sin(t * 2.2f) - 0.6f) * 30, C.White);
            }
        }

        // ------------------------------------------------------------ items
        public static void ItemArt(Renderer r, Item it, Session s, float time)
        {
            float x = it.X, y = it.Y;
            float bob = Sin(time * 3 + x) * 6;
            switch (it.Kind)
            {
                case ItemKind.Dock: // a self-emptying base station: graphite tower, lid, contact ramp
                    {
                        // ramp the robot drives onto, with its two metal charging contacts
                        r.Quad(x - 74, y, x - 46, y - 16, x + 46, y - 16, x + 74, y, Ink);
                        r.Quad(x - 66, y - 2, x - 43, y - 13, x + 43, y - 13, x + 66, y - 2, H(0x3A3D4A));
                        r.RoundRect(x - 34, y - 12, 22, 7, 3, H(0xD9DEEA)); r.RoundRect(x + 12, y - 12, 22, 7, 3, H(0xD9DEEA));
                        // tower
                        r.RoundRect(x - 47, y - 150, 94, 137, 24, Ink);
                        r.RoundRectV(x - 43, y - 146, 86, 131, 21, H(0x565B6C), H(0x262935));
                        // lid with its finger notch
                        r.RoundRect(x - 43, y - 146, 86, 30, 18, H(0x6E7488));
                        r.Rect(x - 43, y - 118, 86, 3, H(0x14151C));
                        r.RoundRect(x - 13, y - 122, 26, 7, 3, H(0x14151C));
                        r.Line(x - 30, y - 108, x - 30, y - 58, 6, H(0xFFFFFF, 0.14f));
                        // intake port
                        r.RoundRect(x - 26, y - 46, 52, 30, 8, H(0x101117));
                        r.RoundRect(x - 18, y - 38, 36, 6, 3, H(0x3A3D4A));
                        // status light: blinks while you are close by
                        bool near = s.Near == it;
                        float pulse = near ? 0.5f + 0.5f * Sin(time * 8) : 1;
                        r.Glow(x, y - 90, 30, H(0x7CF2A8, 0.75f * pulse));
                        r.Circle(x, y - 90, 8, H(0x14151C)); r.Circle(x, y - 90, 5, H(0x7CF2A8));
                        // home symbol
                        r.Tri(x - 13, y - 70, x + 13, y - 70, x, y - 82 + 2, H(0xD9DEEA));
                        r.Rect(x - 9, y - 70, 18, 12, H(0xD9DEEA)); r.Rect(x - 3, y - 66, 6, 8, H(0x3A3D4A));
                        break;
                    }
                case ItemKind.Switch:
                    r.RoundRect(x - 34, y - 24, 68, 24, 9, Ink); r.RoundRectV(x - 31, y - 21, 62, 20, 8, H(0xE7E0FF), H(0x9C8FD0));
                    {
                        float tx = x + (it.Used ? 24 : -24);
                        r.Line(x, y - 16, tx, y - 58, 9, Ink);
                        r.Glow(tx, y - 62, 44, H(it.Used ? 0x6CF29A : 0xFF6F8F, 0.6f));
                        r.Circle(tx, y - 62, 18, Ink);
                        r.Orb(tx, y - 62, 15, it.Used ? H(0xD6FFE4) : H(0xFFD6DE), it.Used ? H(0x2FC46E) : H(0xE8456A));
                    }
                    break;
                case ItemKind.Key:
                    if (it.Used) break;
                    r.Glow(x, y - 46 + bob, 70, H(0xFFE066, 0.6f));
                    r.Ring(x - 14, y - 46 + bob, 17, 13, Ink); r.Ring(x - 14, y - 46 + bob, 17, 8, H(0xFFD447));
                    r.Line(x + 2, y - 46 + bob, x + 38, y - 46 + bob, 13, Ink); r.Line(x + 3, y - 46 + bob, x + 36, y - 46 + bob, 8, H(0xFFD447));
                    r.Line(x + 24, y - 44 + bob, x + 24, y - 30 + bob, 8, H(0xFFD447)); r.Line(x + 34, y - 44 + bob, x + 34, y - 33 + bob, 8, H(0xFFD447));
                    r.Sparkle(x + 24, y - 68 + bob, 10 + Sin(time * 6) * 5, C.White);
                    break;
                case ItemKind.Lock:
                    r.Rect(x - 5, y - 50, 10, 50, Ink);
                    r.Arc(x, y - 66 - (it.Used ? 12 : 0), 15, 3.14159f, 6.28318f, 9, Ink);
                    r.RoundRect(x - 24, y - 66, 48, 40, 10, Ink);
                    r.RoundRectV(x - 21, y - 63, 42, 34, 8, it.Used ? H(0xC8FFD8) : H(0xFFE58A), it.Used ? H(0x45C478) : H(0xE8A11E));
                    r.Circle(x, y - 49, 6, Ink); r.Rect(x - 3, y - 47, 6, 12, Ink);
                    break;
                case ItemKind.Sock:
                    if (it.Used) break;
                    r.Glow(x, y - 44 + bob, 62, H(0xFFE066, 0.65f));
                    r.Line(x - 4, y - 70 + bob, x - 4, y - 36 + bob, 30, Ink); r.Line(x - 4, y - 36 + bob, x + 20, y - 26 + bob, 30, Ink);
                    r.Circle(x - 4, y - 36 + bob, 15, Ink); r.Circle(x + 20, y - 26 + bob, 15, Ink);
                    r.Line(x - 4, y - 70 + bob, x - 4, y - 36 + bob, 22, H(0xFFD447)); r.Line(x - 4, y - 36 + bob, x + 20, y - 26 + bob, 22, H(0xFFD447));
                    r.Circle(x - 4, y - 36 + bob, 11, H(0xFFD447)); r.Circle(x + 20, y - 26 + bob, 11, H(0xFFD447));
                    r.Rect(x - 15, y - 65 + bob, 22, 7, C.White); r.Rect(x - 15, y - 52 + bob, 22, 7, H(0xFF85AD));
                    r.Sparkle(x + 20, y - 66 + bob, 10 + Sin(time * 5) * 5, C.White);
                    break;
                case ItemKind.Battery:
                    if (it.Used) break;
                    r.Glow(x, y - 36 + bob, 50, H(0x7CF29A, 0.55f));
                    r.RoundRect(x - 8, y - 68 + bob, 16, 10, 3, Ink);
                    r.RoundRect(x - 22, y - 62 + bob, 44, 50, 13, Ink);
                    r.RoundRectV(x - 19, y - 59 + bob, 38, 44, 11, H(0xC8FFD8), H(0x2FC46E));
                    r.Circle(x - 8, y - 40 + bob, 4, Ink); r.Circle(x + 8, y - 40 + bob, 4, Ink); r.Arc(x, y - 34 + bob, 6, 0.4f, 2.7f, 2.5f, Ink);
                    break;
                case ItemKind.Upgrade:
                    if (it.Used) break;
                    for (int i = 0; i < 10; i++)
                    {
                        float a = time * 0.8f + i * 0.628f;
                        r.Tri(x, y - 60, x + Cos(a - 0.12f) * 190, y - 60 + Sin(a - 0.12f) * 190, x + Cos(a + 0.12f) * 190, y - 60 + Sin(a + 0.12f) * 190, H(0xFFF3A0, 0.2f));
                    }
                    r.Glow(x, y - 60, 140, H(0xFFE066, 0.7f));
                    if (s.Level.Number >= Levels.Count) Trophy(r, x, y - 10 + bob * 0.5f, 1);
                    else
                    {
                        float by = y - 82 + bob * 0.5f;
                        r.RoundRect(x - 44, by, 88, 76, 12, Ink); r.RoundRectV(x - 40, by + 4, 80, 68, 10, H(0xFF9CC4), H(0xD6478A));
                        r.Rect(x - 9, by + 4, 18, 68, H(0xFFE066)); r.RoundRect(x - 50, by - 8, 100, 24, 8, Ink); r.RoundRect(x - 46, by - 5, 92, 18, 6, H(0xFFB6D5));
                        r.Ellipse(x - 17, by - 16, 17, 10, 0.4f, H(0xFFE066)); r.Ellipse(x + 17, by - 16, 17, 10, -0.4f, H(0xFFE066)); r.Circle(x, by - 11, 9, H(0xFFD447));
                    }
                    break;
                case ItemKind.Sign:
                    r.Rect(x - 6, y - 56, 12, 56, H(0xA9714F));
                    r.RoundRect(x - 34, y - 100, 68, 52, 13, Ink); r.RoundRectV(x - 31, y - 97, 62, 46, 11, H(0xFFF2CC), H(0xF0C27A));
                    r.Text("?", x, y - 98, 40, Ink, 0.5f, true);
                    break;
                case ItemKind.Number:
                    {
                        var pz = s.Level.Puzzles[it.Id];
                        NumberTile(r, x, y - 36 + (it.Used ? -8 : bob * 0.4f), it.Value, it.Used, pz.Solved, time);
                        break;
                    }
                case ItemKind.Chest:
                    r.Glow(x, y - 40, 100, H(0xFFE066, it.Used ? 0.6f : 0.25f));
                    r.RoundRect(x - 54, y - 58, 108, 58, 10, Ink); r.RoundRectV(x - 50, y - 54, 100, 52, 8, H(0xF6B36B), H(0xB5702F));
                    if (it.Used)
                    {
                        r.RoundRect(x - 54, y - 108, 108, 30, 14, Ink); r.RoundRect(x - 50, y - 104, 100, 22, 10, H(0xE8994A));
                        for (int i = 0; i < 7; i++) r.Orb(x - 36 + i * 12, y - 60 - (i % 3) * 7, 11, H(0xFFF3A0), H(0xE8A11E));
                    }
                    else
                    {
                        r.Fan(x, y - 54, 56, 38, 3.14159f, 6.28318f, Ink); r.Fan(x, y - 56, 50, 32, 3.14159f, 6.28318f, H(0xFFC57A));
                        r.RoundRect(x - 15, y - 60, 30, 28, 7, Ink); r.RoundRect(x - 12, y - 57, 24, 22, 5, H(0xFFD447));
                        r.Text("?", x, y - 62, 27, Ink, 0.5f, true);
                    }
                    r.Rect(x - 38, y - 54, 9, 52, H(0xFFD447)); r.Rect(x + 29, y - 54, 9, 52, H(0xFFD447));
                    break;
            }
        }

        public static uint NumberColor(int v)
        {
            uint[] c = { H(0xFF5C8A), H(0xFF9A3D), H(0xF2C21C), H(0x35C77A), H(0x4AA3FF) };
            return c[Math.Max(0, Math.Min(4, v - 1))];
        }

        public static void NumberTile(Renderer r, float x, float y, int value, bool picked, bool solved, float time)
        {
            uint c = solved ? H(0xB9B2D6) : NumberColor(value);
            if (picked || solved) r.Glow(x, y, 68, solved ? H(0x8CF6C0, 0.35f) : H(0xFFFFFF, 0.8f));
            r.RoundRect(x - 34, y - 34, 68, 68, 20, picked ? C.White : Ink);
            r.RoundRectV(x - 29, y - 29, 58, 58, 16, C.Shade(c, 1.35f), C.Shade(c, 0.85f));
            r.RoundRect(x - 21, y - 25, 30, 7, 3.5f, H(0xFFFFFF, 0.6f));
            r.Fancy(value.ToString(), x, y - 29, 44, C.White, H(0xFFF2D6), Ink, 0.5f);
            if (picked && !solved) r.Sparkle(x + 30, y - 32, 12 + Sin(time * 8) * 5, H(0xFFF7B0));
        }

        /// <summary>The running sum shown above a number door or chest.</summary>
        public static void PuzzleBoard(Renderer r, Puzzle p, float time)
        {
            if (p.Solved) return;
            float y = p.GateId == 0 ? -250 : -330;
            string eq = p.Equation();
            float w = r.TextWidth(eq, 56, true) + 70;
            float x = p.DisplayX + (p.Flash > 0 ? Sin(time * 60) * 10 : 0);
            r.RoundRect(x - w / 2 - 5, y - 55, w + 10, 136, 30, Ink);
            r.RoundRectV(x - w / 2, y - 50, w, 126, 26, H(0xFFFDF5), p.Flash > 0 ? H(0xFFB0B8) : H(0xFFE3B8));
            r.Text("MAKE " + p.Target + " WITH " + p.Count, x, y - 42, 30, H(0x7A55B8), 0.5f, false);
            r.Text(eq, x, y - 6, 56, Ink, 0.5f, true);
        }

        public static void Trophy(Renderer r, float x, float y, float s)
        {
            uint light = H(0xFFF3A0), dark = H(0xE8A11E);
            r.RoundRect(x - 34 * s, y - 18 * s, 68 * s, 18 * s, 5 * s, Ink); r.RoundRect(x - 30 * s, y - 15 * s, 60 * s, 12 * s, 4 * s, H(0x9C6FD0));
            r.Rect(x - 7 * s, y - 40 * s, 14 * s, 24 * s, dark);
            r.Ring(x - 40 * s, y - 78 * s, 16 * s, 8 * s, dark); r.Ring(x + 40 * s, y - 78 * s, 16 * s, 8 * s, dark);
            r.Fan(x, y - 88 * s, 46 * s, 54 * s, 0, 3.14159f, Ink);
            r.Fan(x, y - 88 * s, 41 * s, 49 * s, 0, 3.14159f, dark);
            r.RoundRectV(x - 46 * s, y - 100 * s, 92 * s, 17 * s, 7 * s, light, dark);
            r.Star(x, y - 66 * s, 15 * s, 5, 0.5f, 0, light);
        }

        // ------------------------------------------------------------ projectiles and particles
        public static void ShotArt(Renderer r, Shot s, float time)
        {
            float x = s.X, y = s.Y;
            float len = (float)Math.Sqrt(s.VX * s.VX + s.VY * s.VY) + 0.01f;
            switch (s.Kind)
            {
                case ShotKind.Pellet:
                    r.Line(x, y, x - s.VX / len * 36, y - s.VY / len * 36, 8, H(0xFFD9F0, 0.6f));
                    r.Glow(x, y, 24, H(0xFF9CD6, 0.8f)); r.Star(x, y, 13, 5, 0.55f, time * 12, H(0xFFF0FA));
                    break;
                case ShotKind.Water:
                    r.Line(x, y, x - s.VX / len * 46, y - s.VY / len * 46, 11, H(0x8FE4FF, 0.55f));
                    r.Glow(x, y, 28, H(0x6FD8FF, 0.7f)); r.Orb(x, y, 13, H(0xFFFFFF), H(0x35A8F0));
                    break;
                case ShotKind.Glob:
                    r.Circle(x, y, s.R + 3, Ink); r.Orb(x, y, s.R, H(0xFFE58A), H(0xE8861E));
                    break;
                case ShotKind.Web:
                    r.Circle(x, y, s.R + 3, H(0x7A68A8)); r.Circle(x, y, s.R, C.White);
                    for (int i = 0; i < 6; i++) r.Line(x, y, x + Cos(time * 6 + i) * 30, y + Sin(time * 6 + i) * 30, 2.5f, C.White);
                    break;
                case ShotKind.Bubble:
                    r.Orb(x, y, s.R, H(0xFFFFFF, 0.25f), H(0xB6A0FF, 0.85f)); r.Ring(x, y, s.R, 3, C.White);
                    r.Arc(x - 9, y - 2, 4, 3.6f, 5.9f, 2.5f, Ink); r.Arc(x + 9, y - 2, 4, 3.6f, 5.9f, 2.5f, Ink); r.Circle(x, y + 9, 3, Ink);
                    break;
                case ShotKind.Debris:
                    {
                        float a = s.T * 9;
                        uint[] c = { H(0xFF9AAE), H(0x9AD4FF), H(0xFFE08A), H(0xB6F0B0) };
                        uint col = c[(int)(Math.Abs(s.Gravity + s.R)) % 4];
                        r.Star(x, y, s.R + 5, 4, 0.7f, a, Ink); r.Star(x, y, s.R, 4, 0.7f, a, col);
                        break;
                    }
                case ShotKind.Shockwave:
                    {
                        int d = s.VX > 0 ? 1 : -1;
                        for (int i = 0; i < 3; i++)
                        {
                            float k = 1 - i * 0.28f;
                            r.Circle(x - d * i * 24, y + 6 + i * 4, s.R * k + 3, H(0x6E5C97, k));
                            r.Circle(x - d * i * 24, y + 6 + i * 4, s.R * k, H(0xF1ECFF, k));
                        }
                        r.Circle(x + d * 6, y, 3, Ink); r.Circle(x + d * 16, y, 3, Ink);
                        break;
                    }
                case ShotKind.Bomb:
                    r.Circle(x, y, s.R + 4, Ink); r.Orb(x, y, s.R, H(0xC7A2FF), H(0x3A2070));
                    r.Line(x, y - s.R, x + 8, y - s.R - 14, 5, Ink); r.Sparkle(x + 9, y - s.R - 16, 12 + Sin(time * 40) * 5, H(0xFFD447));
                    r.Circle(x - 8, y, 4, C.White); r.Circle(x + 8, y, 4, C.White);
                    break;
                case ShotKind.Clump:
                    Fluff(r, x, y, s.R + 4, 7, s.T * 3, H(0xE4DEF2), H(0x8F80BA));
                    break;
                case ShotKind.Dust:
                    r.Circle(x, y, s.R + 3, H(0x6E5C97)); r.Orb(x, y, s.R, H(0xF1ECFF), H(0xA99BD1));
                    break;
            }
        }

        public static void ParticleArt(Renderer r, Particle p)
        {
            float k = p.Life / p.Max;
            float a = Math.Min(1, k * 1.8f);
            uint c = C.Alpha(p.Color, a);
            switch (p.Shape)
            {
                case 1: r.Sparkle(p.X, p.Y, p.Size * (0.6f + k), c); break;
                case 2: r.Heart(p.X, p.Y, p.Size, c); break;
                case 3: r.Star(p.X, p.Y, p.Size, 5, 0.5f, p.Life * 6, c); break;
                case 4: r.Ellipse(p.X, p.Y, p.Size * 0.5f, p.Size * Math.Abs(Sin(p.Life * 12)) + 2, p.Life * 5, c); break;
                default: r.Circle(p.X, p.Y, p.Size * (0.4f + 0.6f * k), c); break;
            }
        }
    }
}
