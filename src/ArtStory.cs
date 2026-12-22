// Art for Pip, the cage, the stealing hose and the dialogue box.
using System;

namespace RoombaGame
{
    internal static partial class Art
    {
        public static void Pip(Renderer r, float x, float y, float time, bool scared, float look)
        {
            r.Glow(x, y, 62, C.Hex(0xFFB6E6, 0.5f));
            float spin = Math.Abs(Sin(time * 30));
            r.Line(x, y - 22, x, y - 36, 4, Ink);
            r.Ellipse(x - 13 * spin, y - 37, 14 * spin + 2, 5, C.Hex(0x8CE8FF));
            r.Ellipse(x + 13 * spin, y - 37, 14 * spin + 2, 5, C.Hex(0x8CE8FF));
            float flap = Sin(time * 14) * 0.4f;
            r.Ellipse(x - 27, y + 2, 13, 7, -0.5f + flap, C.White);
            r.Ellipse(x + 27, y + 2, 13, 7, 0.5f - flap, C.White);
            Ball(r, x, y, 25, 23, C.Hex(0xFFF0FA), C.Hex(0xFF8FC8));
            Eye(r, x - 9, y - 2, 8, look, !scared && (time % 2.9f) < 0.12f); Eye(r, x + 9, y - 2, 8, look, !scared && (time % 2.9f) < 0.12f);
            r.Ellipse(x - 17, y + 9, 5, 3, C.Hex(0xFF6F9C, 0.6f)); r.Ellipse(x + 17, y + 9, 5, 3, C.Hex(0xFF6F9C, 0.6f));
            if (scared) r.Ellipse(x, y + 12, 4, 5, Ink);
            else r.Arc(x, y + 8, 4.5f, 0.45f, 2.7f, 2.4f, Ink);
            // bow
            r.Tri(x + 13, y - 20, x + 2, y - 28, x + 3, y - 14, C.Hex(0xFF5CA8));
            r.Tri(x + 13, y - 20, x + 25, y - 27, x + 23, y - 12, C.Hex(0xFF5CA8));
            r.Circle(x + 13, y - 20, 4.5f, C.Hex(0xFFB6D9));
        }

        public static void Cage(Renderer r, float x, float time, bool rattling)
        {
            float sx = x + (rattling ? Sin(time * 50) * 5 : Sin(time * 9) * 1.5f);
            Pip(r, sx, -66, time, true, -1);
            r.RoundRect(sx - 56, -12, 112, 14, 6, Ink);
            r.Fan(sx, -108, 56, 44, 3.14159f, 6.28318f, C.Hex(0x43305F, 0.35f));
            for (int i = 0; i <= 5; i++) r.Line(sx - 50 + i * 20, -110, sx - 50 + i * 20, -8, 6, C.Hex(0x6E5C97));
            r.Arc(sx, -108, 50, 3.14159f, 6.28318f, 8, C.Hex(0x6E5C97));
            r.Ring(sx, -162, 10, 6, C.Hex(0x6E5C97));
        }

        public static void Toaster(Renderer r, float x, float time, bool empty)
        {
            float shake = empty ? 0 : Sin(time * 40) * 3 * Math.Max(0, Sin(time * 2.5f));
            if (!empty) Pip(r, x + shake, -108, time, true, -1);
            r.RoundRect(x - 72 + shake, -98, 144, 98, 30, Ink);
            r.RoundRectV(x - 66 + shake, -92, 132, 86, 26, C.Hex(0xFFE3F1), C.Hex(0xFF8FC0));
            r.RoundRect(x - 44 + shake, -90, 36, 9, 4, Ink); r.RoundRect(x + 8 + shake, -90, 36, 9, 4, Ink);
            r.RoundRect(x + 46 + shake, -62, 12, 28, 6, Ink);
            r.Arc(x - 22 + shake, -46, 7, 3.5f, 5.9f, 3, Ink); r.Arc(x + 16 + shake, -46, 7, 3.5f, 5.9f, 3, Ink);
            r.Ellipse(x - 36 + shake, -30, 9, 5, C.Hex(0xFF6F9C, 0.6f)); r.Ellipse(x + 30 + shake, -30, 9, 5, C.Hex(0xFF6F9C, 0.6f));
        }

        /// <summary>The Overlord's hose reaching down from the ceiling.</summary>
        public static void StealingHose(Renderer r, float x, float y, float time, float reach)
        {
            float top = y - 900, tip = top + (y - top) * reach;
            int n = 18;
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n;
                float hx = x + Sin(time * 5 + k * 6) * 24 * (1 - k), hy = top + (tip - 60 - top) * k;
                r.Circle(hx, hy, 38, Ink); r.Circle(hx, hy, 31, C.Hex(i % 2 == 0 ? 0x9C7BD8 : 0x6B4AA8));
            }
            r.RoundRect(x - 66, tip - 66, 132, 74, 24, Ink);
            r.RoundRectV(x - 59, tip - 59, 118, 60, 20, C.Hex(0xFFD0E8), C.Hex(0xD75CA5));
            r.Ellipse(x, tip + 4, 52, 13, C.Hex(0x2A1E55));
            for (int i = 0; i < 10; i++)
            {
                float k = 1 - (time * 2.4f + i * 0.1f) % 1f;
                float ox = Sin(i * 2.4f) * 190 * k;
                r.Line(x + ox, tip + k * 320, x + ox * 0.8f, tip + k * 260, 6, C.Hex(0xFFFFFF, 0.7f * (1 - k)));
            }
        }

        public static void Dialogue(Renderer r, string speaker, string text, float time, float lineTime)
        {
            float w = r.ViewW, cx = w / 2;
            r.Rect(0, 0, w, 262, C.Hex(0x1A1030, 0.92f));
            r.Rect(0, 1010, w, 70, C.Hex(0x1A1030, 0.92f));
            bool villain = speaker == "DUST OVERLORD";
            r.RoundRect(cx - 708, 56, 1416, 182, 44, Ink);
            r.RoundRectV(cx - 700, 64, 1400, 166, 38, villain ? C.Hex(0xE8D0FF) : C.White, villain ? C.Hex(0xB48CF0) : C.Hex(0xFFE3F1));
            float nw = r.TextWidth(speaker, 34, true) + 56;
            r.RoundRect(cx - 660, 30, nw, 60, 30, Ink);
            r.RoundRectV(cx - 655, 35, nw - 10, 50, 25, C.Hex(villain ? 0x8C4FD0 : 0xFF8FC0), C.Hex(villain ? 0x4A1E80 : 0xE8456A));
            r.Text(speaker, cx - 660 + nw / 2, 37, 34, C.White, 0.5f, true);
            int shown = Math.Min(text.Length, (int)(lineTime * 55));
            var lines = r.Wrap(text, 40, 1280);
            for (int i = 0; i < lines.Count && shown > 0; i++)
            {
                r.Text(lines[i].Substring(0, Math.Min(lines[i].Length, shown)), cx - 640, 110 + i * 54, 40, Ink, 0, false);
                shown -= lines[i].Length + 1;
            }
            r.Text("ENTER / A  >", cx + 670, 188, 26, C.Hex(0x7A68A8, 0.6f + 0.4f * Sin(time * 6)), 1, false);
        }
    }
}
