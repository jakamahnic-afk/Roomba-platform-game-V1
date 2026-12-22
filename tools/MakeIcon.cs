// Draws roomba.ico: the starter Roomba (level 1 look), with the shapes and colours of Art.Roomba in src\ArtActors.cs.
// Not part of the game; build.bat only uses the finished roomba.ico. To redraw it, from the project folder:
//   "%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /out:MakeIcon.exe /r:System.Drawing.dll tools\MakeIcon.cs
//   .\MakeIcon.exe roomba.ico
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

internal static class MakeIcon
{
    private static readonly int[] Sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
    private static Graphics g;

    private static readonly Color Ink = Hex(0x43305F);
    private static readonly Color Trim = Hex(0x5FC4FF);
    private static readonly Color Lavender = Hex(0xBEB7EE);
    private static readonly Color Glowing = Hex(0x8CF6FF);

    private static Color Hex(int rgb) { return Color.FromArgb(255, Color.FromArgb(rgb)); }
    private static Color Hex(int rgb, float a) { return Color.FromArgb((int)(a * 255), Color.FromArgb(rgb)); }

    // ------------------------------------------------------------ shapes
    private static void Ellipse(float x, float y, float rx, float ry, Color c)
    {
        using (var b = new SolidBrush(c)) g.FillEllipse(b, x - rx, y - ry, rx * 2, ry * 2);
    }

    private static void Circle(float x, float y, float r, Color c) { Ellipse(x, y, r, r, c); }

    private static GraphicsPath RoundPath(float x, float y, float w, float h, float r)
    {
        float d = Math.Min(r * 2, Math.Min(w, h));
        var p = new GraphicsPath();
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private static void Round(float x, float y, float w, float h, float r, Color c)
    {
        using (var p = RoundPath(x, y, w, h, r))
        using (var b = new SolidBrush(c)) g.FillPath(b, p);
    }

    private static void RoundV(float x, float y, float w, float h, float r, Color top, Color bottom)
    {
        using (var p = RoundPath(x, y, w, h, r))
        using (var b = new LinearGradientBrush(new RectangleF(x - 1, y, w + 2, h), top, bottom, LinearGradientMode.Vertical))
        {
            b.WrapMode = WrapMode.TileFlipXY;
            g.FillPath(b, p);
        }
    }

    private static void HalfDome(float x, float y, float rx, float ry, Color c)
    {
        using (var b = new SolidBrush(c)) g.FillPie(b, x - rx, y - ry, rx * 2, ry * 2, 180, 180);
    }

    private static void Line(float x1, float y1, float x2, float y2, float width, Color c)
    {
        using (var pen = new Pen(c, width))
        {
            pen.StartCap = pen.EndCap = LineCap.Round;
            g.DrawLine(pen, x1, y1, x2, y2);
        }
    }

    private static void Heart(float x, float y, float s, Color c)
    {
        Circle(x - s * 0.42f, y - s * 0.2f, s * 0.48f, c);
        Circle(x + s * 0.42f, y - s * 0.2f, s * 0.48f, c);
        using (var b = new SolidBrush(c))
            g.FillPolygon(b, new[] { new PointF(x - s * 0.86f, y + s * 0.02f), new PointF(x + s * 0.86f, y + s * 0.02f), new PointF(x, y + s * 0.85f) });
    }

    private static void Glow(float x, float y, float r, Color c)
    {
        using (var p = new GraphicsPath())
        {
            p.AddEllipse(x - r, y - r, r * 2, r * 2);
            using (var b = new PathGradientBrush(p))
            {
                b.CenterColor = c;
                b.SurroundColors = new[] { Color.FromArgb(0, c) };
                g.FillPath(b, p);
            }
        }
    }

    // ------------------------------------------------------------ 32 px and up: the in-game Roomba, facing right
    private static void Full(int n)
    {
        float scale = n / 106f;
        g.TranslateTransform(n / 2f, n / 2f + 38.5f * scale);
        g.ScaleTransform(scale, scale);
        bool fine = n >= 64;
        float ink = Math.Max(3, 1.2f / scale); // outline never thinner than about a pixel

        if (n >= 48) Ellipse(0, 2, 47, 5, Hex(0x2B1B4A, 0.22f));
        if (fine) Glow(-6, -70, 18, Color.FromArgb(150, Trim));

        for (int i = -1; i <= 1; i += 2)
        {
            float x = i * 24;
            Circle(x, -9, 11, Ink);
            Circle(x, -9, 8, Hex(0x6E5C97));
            Circle(x, -9, 3.6f, Color.White);
            if (fine) Line(x - 7, -9, x + 7, -9, 2, Hex(0xD9CFF5));
        }

        Round(-48 - ink, -45 - ink, 96 + ink * 2, 36 + ink * 2, 17 + ink, Ink);
        RoundV(-48, -45, 96, 36, 17, Color.White, Lavender);
        RoundV(-45, -20, 90, 9, 4.5f, Hex(0x77CCFF), Hex(0x50A6D8));
        Round(-39, -41, 52.8f, 5, 2.5f, Hex(0xFFFFFF, 0.75f));
        RoundV(39, -36, 9, 20, 4.5f, Hex(0x8A76B8), Hex(0x55417C));
        if (fine)
            for (int i = 0; i < 4; i++) Circle(-(38 - i * 8), -25, 2.6f, Hex(0xFFFFFF, 0.85f));

        // face screen
        Round(-16, -47, 54, 26, 12, Ink);
        RoundV(-13, -44.5f, 48, 21, 10, Hex(0x2A2560), Hex(0x14102F));
        if (fine) Glow(11, -33, 30, Hex(0x6FE8FF, 0.18f));
        float eye = fine ? 1 : 1.3f;
        for (int i = -1; i <= 1; i += 2)
        {
            float x = 11 + i * 10.5f;
            Ellipse(x, -35, 4.8f * eye, 6.2f * eye, Glowing);
            Circle(x - 1.4f * eye, -35 - 2.4f * eye, 2 * eye, Color.White);
        }
        if (n >= 48)
            using (var pen = new Pen(Glowing, 1.8f))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                g.DrawArc(pen, 11 - 3.6f, -30 - 3.6f, 7.2f, 7.2f, 22.9f, 134);
            }
        for (int i = -1; i <= 1; i += 2) Ellipse(11 + i * 25, -24, 6, 3.7f, Hex(0xFF6F9C, 0.55f));

        // dome and heart antenna
        HalfDome(-6, -44, 19, 11, Ink);
        HalfDome(-6, -44, 16, 8, Trim);
        Ellipse(-11, -49, 5, 2.4f, Hex(0xFFFFFF, 0.8f));
        Line(-6, -53, -6, -70, Math.Max(3, 1 / scale), Ink);
        float big = fine ? 1 : 1.35f; // or the heart gets lost
        Heart(-6, -71, 9.5f * big, Ink);
        Heart(-6, -71, 7 * big, Trim);
        Circle(-6 - 3 * big, -71 - 3 * big, 1.8f * big, Color.White);
    }

    // ------------------------------------------------------------ 16 to 24 px: fewer, bigger shapes on a 16 x 16 grid
    private static void Tiny(int n)
    {
        g.ScaleTransform(n / 16f, n / 16f);
        for (int i = -1; i <= 1; i += 2)
        {
            Circle(8 + i * 3.9f, 13.6f, 2.2f, Ink);
            Circle(8 + i * 3.9f, 13.9f, 0.9f, Hex(0x8A76B8));
        }
        Round(0.2f, 4.6f, 15.6f, 9.4f, 3.8f, Ink);
        RoundV(1.2f, 5.6f, 13.6f, 7.4f, 2.8f, Color.White, Lavender);
        using (var b = new SolidBrush(Trim)) g.FillRectangle(b, 1.6f, 11.2f, 12.8f, 1.4f);
        Round(3.6f, 6, 10.6f, 5.2f, 2, Hex(0x1D1845));
        Ellipse(6.7f, 8.6f, 1.2f, 1.7f, Glowing);
        Ellipse(11.1f, 8.6f, 1.2f, 1.7f, Glowing);

        HalfDome(6.5f, 5.6f, 3.2f, 2.2f, Ink);
        HalfDome(6.5f, 5.6f, 2.2f, 1.3f, Trim);
        using (var b = new SolidBrush(Ink)) g.FillRectangle(b, 5.9f, 2.6f, 1.2f, 1.8f);
        Heart(6.5f, 2.4f, 2.8f, Ink);
        Heart(6.5f, 2.4f, 1.9f, Trim);
    }

    private static Bitmap Draw(int n)
    {
        var bmp = new Bitmap(n, n, PixelFormat.Format32bppArgb);
        using (g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            if (n < 32) Tiny(n); else Full(n);
        }
        return bmp;
    }

    // ------------------------------------------------------------ .ico file: 32-bit bitmaps, PNG for the 256 px one
    private static byte[] Entry(Bitmap bmp)
    {
        int n = bmp.Width;
        var ms = new MemoryStream();
        if (n >= 256) { bmp.Save(ms, ImageFormat.Png); return ms.ToArray(); }
        var w = new BinaryWriter(ms);
        int maskRow = (n + 31) / 32 * 4;
        w.Write(40); w.Write(n); w.Write(n * 2); w.Write((short)1); w.Write((short)32);
        w.Write(0); w.Write(n * n * 4 + maskRow * n); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
        for (int y = n - 1; y >= 0; y--)
            for (int x = 0; x < n; x++) w.Write(bmp.GetPixel(x, y).ToArgb());
        for (int y = n - 1; y >= 0; y--)
        {
            var row = new byte[maskRow];
            for (int x = 0; x < n; x++)
                if (bmp.GetPixel(x, y).A == 0) row[x / 8] |= (byte)(0x80 >> (x % 8));
            w.Write(row);
        }
        w.Flush();
        return ms.ToArray();
    }

    private static void SaveIco(string path, List<Bitmap> images)
    {
        var data = new List<byte[]>();
        foreach (var bmp in images) data.Add(Entry(bmp));
        using (var w = new BinaryWriter(File.Create(path)))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)images.Count);
            int offset = 6 + 16 * images.Count;
            for (int i = 0; i < images.Count; i++)
            {
                byte side = (byte)(images[i].Width >= 256 ? 0 : images[i].Width);
                w.Write(side); w.Write(side); w.Write((byte)0); w.Write((byte)0);
                w.Write((short)1); w.Write((short)32);
                w.Write(data[i].Length); w.Write(offset);
                offset += data[i].Length;
            }
            foreach (var d in data) w.Write(d);
        }
    }

    // a sheet to check the design by eye: every size on a light and a dark background, the small ones also magnified
    private static void SavePreview(string path, List<Bitmap> images)
    {
        using (var sheet = new Bitmap(900, 860, PixelFormat.Format32bppArgb))
        using (var s = Graphics.FromImage(sheet))
        {
            s.Clear(Hex(0xF3F3F3));
            using (var dark = new SolidBrush(Hex(0x202020))) s.FillRectangle(dark, 0, 280, 900, 280);
            for (int row = 0; row < 2; row++)
            {
                int x = 12;
                foreach (var bmp in images)
                {
                    if (bmp.Width >= 256) continue;
                    s.DrawImage(bmp, x, row * 280 + 190 - bmp.Height / 2, bmp.Width, bmp.Height);
                    x += bmp.Width + 14;
                }
                s.DrawImage(images[images.Count - 1], 630, row * 280 + 12, 256, 256);
            }
            s.InterpolationMode = InterpolationMode.NearestNeighbor;
            s.PixelOffsetMode = PixelOffsetMode.Half;
            int left = 12;
            foreach (var bmp in images)
            {
                if (bmp.Width > 32) continue;
                int zoom = bmp.Width <= 20 ? 8 : 6;
                s.DrawImage(bmp, left, 600, bmp.Width * zoom, bmp.Height * zoom);
                left += bmp.Width * zoom + 24;
            }
            sheet.Save(path, ImageFormat.Png);
        }
    }

    private static int Main(string[] args)
    {
        if (args.Length < 1) { Console.WriteLine("usage: MakeIcon <icon.ico> [preview.png]"); return 1; }
        var images = new List<Bitmap>();
        foreach (var n in Sizes) images.Add(Draw(n));
        SaveIco(args[0], images);
        if (args.Length > 1) SavePreview(args[1], images);
        Console.WriteLine("Wrote " + args[0] + " (" + Sizes.Length + " sizes)");
        return 0;
    }
}
