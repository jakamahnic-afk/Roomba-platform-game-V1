// Characters. Glossy, big-eyed, pastel - everything is drawn from shapes, no image files.
using System;

namespace RoombaGame
{
    internal enum Mood { Normal, Happy, Hurt, Dead, Determined, Excited, Sad }

    internal struct RoombaLook
    {
        public int Tier, Facing;
        public float Time, Travel, Squash, Stretch, BinFill, Speed;
        public Mood Mood;
        public bool Flames, Hovering;
    }

    internal static partial class Art
    {
        public static readonly uint Ink = C.Hex(0x43305F);
        private static readonly uint Blush = C.Hex(0xFF6F9C, 0.55f);

        private static float Sin(float v) { return (float)Math.Sin(v); }
        private static float Cos(float v) { return (float)Math.Cos(v); }

        // ------------------------------------------------------------ face parts
        public static void Eye(Renderer r, float x, float y, float rad, float look, bool blink)
        {
            if (blink) { r.Arc(x, y - rad * 0.2f, rad * 0.8f, 0.3f, 2.84f, Math.Max(2, rad * 0.28f), Ink); return; }
            r.Circle(x, y, rad * 1.12f, Ink);
            r.Circle(x, y, rad, C.White);
            r.Orb(x + look * rad * 0.22f, y + rad * 0.08f, rad * 0.78f, rad * 0.82f, C.Hex(0x6A4FB0), C.Hex(0x1A1035), 0, 0.5f);
            r.Circle(x + look * rad * 0.22f - rad * 0.24f, y - rad * 0.28f, rad * 0.3f, C.White);
            r.Circle(x + look * rad * 0.22f + rad * 0.3f, y + rad * 0.3f, rad * 0.13f, C.White);
        }

        private static bool Blink(float time, float seed) { return (time + seed * 1.7f) % 3.6f < 0.13f; }

        private static void Cheeks(Renderer r, float x, float y, float spread, float size)
        {
            r.Ellipse(x - spread, y, size, size * 0.62f, Blush);
            r.Ellipse(x + spread, y, size, size * 0.62f, Blush);
        }

        private static void Smile(Renderer r, float x, float y, float rad, float width) { r.Arc(x, y, rad, 0.45f, 2.7f, width, Ink); }

        private static void Ball(Renderer r, float x, float y, float rx, float ry, uint light, uint dark)
        {
            r.Ellipse(x, y, rx + 3, ry + 3, Ink);
            r.Orb(x, y, rx, ry, light, dark, -0.3f, -0.4f);
            r.Ellipse(x - rx * 0.38f, y - ry * 0.48f, rx * 0.26f, ry * 0.16f, -0.5f, C.Hex(0xFFFFFF, 0.65f));
        }

        private static void Fluff(Renderer r, float x, float y, float rad, int puffs, float time, uint light, uint dark)
        {
            for (int i = 0; i < puffs; i++)
            {
                float a = 6.283f * i / puffs + Sin(time * 2) * 0.05f;
                r.Circle(x + Cos(a) * rad * 0.78f, y + Sin(a) * rad * 0.78f, rad * 0.36f + 3, Ink);
            }
            r.Circle(x, y, rad * 0.9f, Ink);
            for (int i = 0; i < puffs; i++)
            {
                float a = 6.283f * i / puffs + Sin(time * 2) * 0.05f;
                r.Orb(x + Cos(a) * rad * 0.78f, y + Sin(a) * rad * 0.78f, rad * 0.36f, light, dark);
            }
            r.Orb(x, y, rad * 0.86f, light, C.Mix(light, dark, 0.55f));
        }

        private static void Crown(Renderer r, float x, float y, float s)
        {
            uint g = C.Hex(0xFFD447), d = C.Hex(0xE79A12);
            r.Tri(x - s, y, x - s * 1.1f, y - s * 1.05f, x - s * 0.35f, y - s * 0.3f, Ink);
            r.Rect(x - s - 3, y - s * 0.45f - 3, s * 2 + 6, s * 0.75f + 6, Ink);
            r.Tri(x - s, y - s * 0.4f, x - s * 0.95f, y - s * 1.1f, x - s * 0.3f, y - s * 0.4f, g);
            r.Tri(x - s * 0.55f, y - s * 0.4f, x, y - s * 1.35f, x + s * 0.55f, y - s * 0.4f, g);
            r.Tri(x + s * 0.3f, y - s * 0.4f, x + s * 0.95f, y - s * 1.1f, x + s, y - s * 0.4f, g);
            r.RectV(x - s, y - s * 0.45f, s * 2, s * 0.75f, g, d);
            r.Circle(x, y - s * 0.08f, s * 0.2f, C.Hex(0xFF5C8A));
            r.Circle(x - s * 0.6f, y - s * 0.08f, s * 0.13f, C.Hex(0x5CD6FF));
            r.Circle(x + s * 0.6f, y - s * 0.08f, s * 0.13f, C.Hex(0x7CF29A));
            r.Circle(x - s * 0.95f, y - s * 1.1f, s * 0.14f, C.White);
            r.Circle(x, y - s * 1.35f, s * 0.16f, C.White);
            r.Circle(x + s * 0.95f, y - s * 1.1f, s * 0.14f, C.White);
        }

        // ------------------------------------------------------------ the hero
        public static void Roomba(Renderer r, float x, float y, float s, RoombaLook k)
        {
            float sx = s * (1 + 0.22f * k.Squash - 0.14f * k.Stretch);
            float sy = s * (1 - 0.24f * k.Squash + 0.2f * k.Stretch);
            int f = k.Facing >= 0 ? 1 : -1;
            float t = k.Time;
            float bob = Math.Abs(k.Speed) > 40 ? Math.Abs(Sin(k.Travel * 0.05f)) * 2 * s : Sin(t * 2.4f) * 1.2f * s;

            uint[] tops = { C.Hex(0xFFFFFF), C.Hex(0xF2FFFA), C.Hex(0xFFF7EC), C.Hex(0xF0FCFF), C.Hex(0xFFFBE0) };
            uint[] bottoms = { C.Hex(0xBEB7EE), C.Hex(0x74DDBB), C.Hex(0xFFA977), C.Hex(0x5FBDEB), C.Hex(0xFFBC2E) };
            uint[] trims = { C.Hex(0x5FC4FF), C.Hex(0xFF7FB0), C.Hex(0xFF6459), C.Hex(0x18B3B0), C.Hex(0xE556C4) };
            int tier = Math.Max(1, Math.Min(5, k.Tier)) - 1;
            uint top = tops[tier], bottom = bottoms[tier], trim = trims[tier];

            if (k.Tier >= 5) // little angel wings
            {
                float flap = k.Hovering ? Sin(t * 22) * 0.45f : Sin(t * 3) * 0.12f;
                for (int i = 0; i < 3; i++)
                {
                    float len = (30 - i * 6) * s;
                    float a = 3.55f + i * 0.34f + flap;
                    float bx = x - f * 34 * sx, by = y - 34 * sy - bob;
                    r.Ellipse(bx + f * -Math.Abs(Cos(a)) * len, by + Sin(a) * len, len * 0.95f + 2, 9 * s + 2, f * (0.55f - i * 0.3f - flap), Ink);
                    r.Ellipse(bx + f * -Math.Abs(Cos(a)) * len, by + Sin(a) * len, len * 0.95f, 9 * s, f * (0.55f - i * 0.3f - flap), C.Hex(0xFFFFFF));
                }
            }

            // thruster flames
            if (k.Tier >= 3)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    float jx = x + i * 27 * sx, jy = y - 9 * sy - bob;
                    r.RoundRect(jx - 9 * s, jy - 4 * s, 18 * s, 13 * s, 4 * s, Ink);
                    r.RoundRectV(jx - 7 * s, jy - 3 * s, 14 * s, 10 * s, 3 * s, C.Hex(0xE7E3FF), C.Hex(0x8F88B8));
                    if (k.Flames)
                    {
                        float len = (22 + Sin(t * 45 + i) * 6) * s;
                        r.Glow(jx, jy + len * 0.7f, len * 1.3f, C.Hex(0xFF9D3C, 0.6f));
                        r.Tri(jx - 8 * s, jy + 7 * s, jx + 8 * s, jy + 7 * s, jx, jy + 7 * s + len, C.Hex(0xFF8A3D));
                        r.Tri(jx - 4 * s, jy + 7 * s, jx + 4 * s, jy + 7 * s, jx, jy + 7 * s + len * 0.6f, C.Hex(0xFFF2A6));
                    }
                }
            }
            if (k.Hovering)
            {
                r.Glow(x, y + 4 * s, 60 * s, C.Hex(0x7FF0FF, 0.55f));
                r.Ellipse(x, y + 6 * sy, 40 * sx, 5 * sy, C.Hex(0xBFFAFF, 0.6f));
            }

            // wheels
            for (int i = -1; i <= 1; i += 2)
            {
                float wx = x + i * 24 * sx, wy = y - 9 * s;
                r.Circle(wx, wy, 11 * s, Ink);
                r.Circle(wx, wy, 8 * s, C.Hex(0x6E5C97));
                r.Circle(wx, wy, 3.6f * s, C.White);
                float a = k.Travel * 0.1f;
                r.Line(wx - Cos(a) * 7 * s, wy - Sin(a) * 7 * s, wx + Cos(a) * 7 * s, wy + Sin(a) * 7 * s, 2 * s, C.Hex(0xD9CFF5));
            }

            // water tank with a tiny rubber duck
            if (k.Tier >= 4)
            {
                float tx = x - f * 23 * sx, ty = y - 54 * sy - bob;
                r.RoundRect(tx - 19 * sx, ty - 17 * sy, 38 * sx, 30 * sy, 11 * s, Ink);
                r.RoundRect(tx - 16 * sx, ty - 14 * sy, 32 * sx, 26 * sy, 9 * s, C.Hex(0xDFF8FF, 0.9f));
                float level = ty - 3 * sy + Sin(t * 5) * 1.5f * s;
                r.RoundRectV(tx - 16 * sx, level, 32 * sx, ty + 12 * sy - level, 7 * s, C.Hex(0x7FDBFF), C.Hex(0x2D9BE8));
                float dx = tx + Sin(t * 1.6f) * 5 * s, dy = level - 2 * s + Sin(t * 5) * 1.2f * s;
                r.Ellipse(dx, dy, 7 * s, 5 * s, C.Hex(0xFFDC3D));
                r.Circle(dx + f * 4 * s, dy - 5 * s, 4.2f * s, C.Hex(0xFFDC3D));
                r.Tri(dx + f * 7 * s, dy - 6 * s, dx + f * 12 * s, dy - 4 * s, dx + f * 7 * s, dy - 3 * s, C.Hex(0xFF8A2B));
                r.Circle(dx + f * 5 * s, dy - 6 * s, 1.2f * s, Ink);
                r.RoundRect(tx - 11 * sx, ty - 11 * sy, 5 * sx, 16 * sy, 2 * s, C.Hex(0xFFFFFF, 0.7f));
            }

            // body
            float bw = 48 * sx, bh = 36 * sy;
            float by0 = y - 45 * sy - bob;
            r.RoundRect(x - bw - 3, by0 - 3, bw * 2 + 6, bh + 6, 19 * s, Ink);
            r.RoundRectV(x - bw, by0, bw * 2, bh, 17 * s, top, bottom);
            r.RoundRectV(x - bw + 3 * s, y - 20 * sy - bob, bw * 2 - 6 * s, 9 * sy, 4.5f * s, C.Shade(trim, 1.15f), C.Shade(trim, 0.85f));
            r.RoundRect(x - bw + 9 * s, by0 + 4 * s, bw * 1.1f, 5 * sy, 2.5f * s, C.Hex(0xFFFFFF, 0.75f));
            // bumper on the front
            float bumpX = f > 0 ? x + bw - 9 * s : x - bw;
            r.RoundRectV(bumpX, by0 + 9 * sy, 9 * s, 20 * sy, 4.5f * s, C.Hex(0x8A76B8), C.Hex(0x55417C));
            // bin indicator
            for (int i = 0; i < 4; i++)
                r.Circle(x - f * (38 - i * 8) * sx, y - 25 * sy - bob, 2.6f * s, k.BinFill > i * 0.25f + 0.01f ? (k.BinFill >= 1 ? C.Red : C.Hex(0x7A5CC7)) : C.Hex(0xFFFFFF, 0.85f));

            // face screen
            float fx = x + f * 11 * sx, fy = y - 33 * sy - bob;
            r.RoundRect(fx - 27 * sx, fy - 14 * sy, 54 * sx, 26 * sy, 12 * s, Ink);
            r.RoundRectV(fx - 24 * sx, fy - 11.5f * sy, 48 * sx, 21 * sy, 10 * s, C.Hex(0x2A2560), C.Hex(0x14102F));
            uint glow = C.Hex(0x8CF6FF);
            float ex = 10.5f * sx, ey = fy - 2 * sy;
            r.Glow(fx, fy, 30 * s, C.Hex(0x6FE8FF, 0.18f));
            for (int i = -1; i <= 1; i += 2)
            {
                float cx = fx + i * ex;
                switch (k.Mood)
                {
                    case Mood.Happy:
                        r.Arc(cx, ey + 2 * s, 5 * s, 3.55f, 5.87f, 2.8f * s, glow); break;
                    case Mood.Hurt:
                        r.Line(cx - i * -4 * s, ey - 4 * s, cx + i * -4 * s, ey, 2.6f * s, glow);
                        r.Line(cx + i * -4 * s, ey, cx - i * -4 * s, ey + 4 * s, 2.6f * s, glow); break;
                    case Mood.Dead:
                        r.Line(cx - 4 * s, ey - 4 * s, cx + 4 * s, ey + 4 * s, 2.6f * s, glow);
                        r.Line(cx + 4 * s, ey - 4 * s, cx - 4 * s, ey + 4 * s, 2.6f * s, glow); break;
                    case Mood.Sad:
                        r.Ellipse(cx, ey + s, 4.8f * s, 5 * s, glow);
                        r.Circle(cx - 1.4f * s, ey - s, 2 * s, C.White);
                        r.Line(cx - 6 * s, ey - (i < 0 ? 4 : 9) * s, cx + 6 * s, ey - (i < 0 ? 9 : 4) * s, 2.4f * s, glow);
                        r.Ellipse(cx + i * 3 * s, ey + (8 + (t * 1.4f % 1) * 26) * s, 3.2f * s, 5 * s, C.Hex(0x7FD8FF));
                        break;
                    case Mood.Excited:
                        r.Star(cx, ey, 7 * s, 5, 0.45f, t * 2, C.Hex(0xFFE66B)); break;
                    default:
                        if (Blink(t, 0)) r.Line(cx - 4 * s, ey, cx + 4 * s, ey, 2.4f * s, glow);
                        else
                        {
                            r.Ellipse(cx, ey, 4.8f * s, 6.2f * s, glow);
                            r.Circle(cx - 1.4f * s, ey - 2.4f * s, 2 * s, C.White);
                        }
                        if (k.Mood == Mood.Determined) r.Line(cx - 6 * s, ey - (i < 0 ? 10 : 7) * s, cx + 6 * s, ey - (i < 0 ? 7 : 10) * s, 2.4f * s, C.Hex(0xFF8FB8));
                        break;
                }
            }
            if (k.Mood == Mood.Hurt || k.Mood == Mood.Dead) r.Circle(fx, fy + 6 * sy, 2.4f * s, glow);
            else if (k.Mood == Mood.Sad) r.Arc(fx, fy + 9 * sy, 3.6f * s, 3.6f, 5.8f, 1.8f * s, glow);
            else r.Arc(fx, fy + 3 * sy, 3.6f * s, 0.4f, 2.74f, 1.8f * s, glow);
            Cheeks(r, fx, fy + 9 * sy, 25 * sx, 6 * s);

            // dome and antenna
            r.Fan(x - f * 6 * sx, by0 + 1, 19 * sx, 11 * sy, 3.14159f, 6.28318f, Ink);
            r.Fan(x - f * 6 * sx, by0 + 1, 16 * sx, 8 * sy, 3.14159f, 6.28318f, trim);
            r.Ellipse(x - f * 11 * sx, by0 - 4 * sy, 5 * sx, 2.4f * sy, C.Hex(0xFFFFFF, 0.8f));
            float sway = Sin(t * 3.3f) * 3 * s - k.Speed * 0.022f * s;
            float ax = x - f * 6 * sx + sway, ay = by0 - 25 * sy;
            r.Line(x - f * 6 * sx, by0 - 8 * sy, ax, ay, 3 * s, Ink);
            if (k.Tier >= 5) Crown(r, ax, ay + 2 * s, 11 * s);
            else
            {
                r.Glow(ax, ay, 18 * s, C.Alpha(trim, 0.6f));
                r.Heart(ax, ay - 1 * s, 9.5f * s, Ink);
                r.Heart(ax, ay - 1 * s, 7 * s, trim);
                r.Circle(ax - 3 * s, ay - 4 * s, 1.8f * s, C.White);
            }

            // nozzle
            if (k.Tier >= 4)
            {
                float nx = x + f * 47 * sx, ny = y - 27 * sy - bob;
                r.RoundRect(f > 0 ? nx - 2 : nx - 14 * s + 2, ny - 7 * s, 14 * s, 13 * s, 4 * s, Ink);
                r.RoundRect(f > 0 ? nx : nx - 12 * s + 2, ny - 5 * s, 11 * s, 9 * s, 3 * s, C.Hex(0x7FDBFF));
            }

            // side brushes
            if (k.Tier >= 2)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    float bx = x + i * 47 * sx, by = y - 8 * s;
                    for (int j = 0; j < 6; j++)
                    {
                        float a = t * 14 * i + j * 1.047f;
                        float ex2 = bx + Cos(a) * 15 * s, ey2 = by + Sin(a) * 6 * s;
                        r.Line(bx, by, ex2, ey2, 3 * s, trim);
                        r.Circle(ex2, ey2, 2.6f * s, C.White);
                    }
                    r.Circle(bx, by, 4 * s, Ink);
                }
            }
        }

        // ------------------------------------------------------------ pests
        public static void Pest(Renderer r, Enemy e, float time, float playerX)
        {
            float x = e.X, y = e.Y, t = e.T;
            float look = playerX > x ? 1 : -1;
            int d = e.Dir >= 0 ? 1 : -1;
            bool blink = Blink(time, e.HomeX * 0.01f);
            bool hit = e.Flash > 0;
            float breathe = Sin(t * 4) * 2;

            r.Ellipse(x, y + e.H / 2 - 1, e.W * 0.42f, 6, C.Hex(0x2B1B4A, IsAirborne(e.Kind) ? 0 : 0.22f));
            switch (e.Kind)
            {
                case EnemyKind.DustBunny:
                    for (int i = -1; i <= 1; i += 2)
                    {
                        float ex = x + i * 14, ey = y - 30 + breathe;
                        r.Ellipse(ex, ey, 11, 23, i * 0.25f, Ink);
                        r.Ellipse(ex, ey, 8, 20, i * 0.25f, C.Hex(0xD8D0F2));
                        r.Ellipse(ex, ey, 3.5f, 13, i * 0.25f, C.Hex(0xFF9EC4));
                    }
                    Fluff(r, x, y + 2, 29, 9, t, C.Hex(0xF5F1FF), C.Hex(0xA99BD1));
                    Eye(r, x - 11, y, 9.5f, look, blink); Eye(r, x + 11, y, 9.5f, look, blink);
                    Cheeks(r, x, y + 13, 20, 7);
                    r.Rect(x - 4, y + 13, 8, 7, C.White);
                    Smile(r, x, y + 10, 5, 2.4f);
                    break;
                case EnemyKind.Moth:
                    {
                        float flap = 0.65f + 0.35f * Sin(t * 16);
                        for (int i = -1; i <= 1; i += 2)
                        {
                            r.Ellipse(x + i * 23, y - 8, 22 * flap + 3, 21, i * -0.4f, Ink);
                            r.Ellipse(x + i * 23, y - 8, 22 * flap, 18, i * -0.4f, C.Hex(0xFFC4E1));
                            r.Ellipse(x + i * 19, y + 9, 14 * flap, 11, i * 0.4f, C.Hex(0xFFE9A8));
                            r.Circle(x + i * 27, y - 10, 6 * flap, C.Hex(0xB48CFF));
                        }
                        Fluff(r, x, y + 2, 18, 7, t, C.Hex(0xFFF8E8), C.Hex(0xE6C9A0));
                        r.Line(x - 5, y - 14, x - 15, y - 30, 2.5f, Ink); r.Circle(x - 15, y - 30, 3.5f, Ink);
                        r.Line(x + 5, y - 14, x + 15, y - 30, 2.5f, Ink); r.Circle(x + 15, y - 30, 3.5f, Ink);
                        Eye(r, x - 7, y, 6.5f, look, blink); Eye(r, x + 7, y, 6.5f, look, blink);
                        Cheeks(r, x, y + 9, 13, 4.5f);
                        break;
                    }
                case EnemyKind.Ant:
                    for (int i = -1; i <= 1; i++)
                        r.Line(x + i * 14, y + 4, x + i * 14 + Sin(t * 14 + i * 2) * 6, y + 15, 4, Ink);
                    Ball(r, x - d * 17, y + 1, 14, 12, C.Hex(0xFF9C8A), C.Hex(0xD94F5C));
                    Ball(r, x, y + 3, 9, 8, C.Hex(0xFF9C8A), C.Hex(0xD94F5C));
                    Ball(r, x + d * 16, y - 4, 16, 14, C.Hex(0xFFB09E), C.Hex(0xE0606A));
                    r.Line(x + d * 16, y - 16, x + d * 26, y - 30, 2.5f, Ink); r.Circle(x + d * 26, y - 30, 4, C.Hex(0xFF9C8A));
                    Eye(r, x + d * 12, y - 7, 6, look, blink); Eye(r, x + d * 24, y - 6, 5, look, blink);
                    Cheeks(r, x + d * 19, y + 1, 9, 3.5f);
                    break;
                case EnemyKind.Roach:
                    for (int i = -1; i <= 1; i++)
                        r.Line(x + i * 18, y + 6, x + i * 22 + Sin(t * 22 + i * 2) * 7, y + 16, 3.5f, Ink);
                    r.Line(x + d * 28, y - 8, x + d * 52, y - 24 + Sin(t * 8) * 4, 2.5f, Ink);
                    r.Line(x + d * 24, y - 10, x + d * 40, y - 32 + Sin(t * 7) * 4, 2.5f, Ink);
                    Ball(r, x - d * 6, y, 32, 15, C.Hex(0xE7A96B), C.Hex(0x8A4B32));
                    r.Line(x - d * 34, y, x + d * 8, y - 1, 2, C.Hex(0x6A3424));
                    Ball(r, x + d * 24, y - 1, 14, 13, C.Hex(0xF4C08A), C.Hex(0xA86040));
                    Eye(r, x + d * 21, y - 5, 6.5f, look, blink); Eye(r, x + d * 32, y - 4, 5.5f, look, blink);
                    break;
                case EnemyKind.Fly:
                    {
                        float flap = Sin(t * 40) * 0.5f;
                        r.Ellipse(x - 16, y - 16, 17, 9, -0.6f + flap, C.Hex(0xE8FBFF, 0.75f));
                        r.Ellipse(x + 16, y - 16, 17, 9, 0.6f - flap, C.Hex(0xE8FBFF, 0.75f));
                        Ball(r, x, y + 2, 19, 17, C.Hex(0x9FE0FF), C.Hex(0x3F7FC4));
                        Eye(r, x - 9, y - 3, 9, look, blink); Eye(r, x + 9, y - 3, 9, look, blink);
                        Cheeks(r, x, y + 9, 13, 4);
                        break;
                    }
                case EnemyKind.Bubble:
                    {
                        float w = 31 + Sin(t * 3) * 2;
                        r.Orb(x, y, w, 62 - w, C.Hex(0xFFFFFF, 0.12f), C.Hex(0x9EDCFF, 0.7f), 0.1f, 0.2f);
                        r.Ring(x, y, w, 3, C.Hex(0xFFFFFF, 0.9f));
                        r.Arc(x, y, w - 8, 3.5f, 4.6f, 5, C.Hex(0xFFFFFF, 0.95f));
                        r.Circle(x + 14, y + 14, 4, C.Hex(0xFFC4F0, 0.9f));
                        r.Arc(x - 10, y - 1, 5, 3.5f, 5.9f, 3, Ink); r.Arc(x + 10, y - 1, 5, 3.5f, 5.9f, 3, Ink);
                        Smile(r, x, y + 5, 6, 3);
                        Cheeks(r, x, y + 9, 17, 5);
                        break;
                    }
                case EnemyKind.Spitter:
                    r.RoundRect(x - 23, y - 4, 46, 32, 14, Ink);
                    r.RoundRectV(x - 20, y - 2, 40, 28, 12, C.Hex(0xFFF7E0), C.Hex(0xE8CFA8));
                    r.Fan(x, y - 1, 39, 34 + breathe, 3.14159f, 6.28318f, Ink);
                    r.Fan(x, y - 3, 35, 29 + breathe, 3.14159f, 6.28318f, C.Hex(0x86E3A9));
                    r.Circle(x - 17, y - 16, 6, C.Hex(0xE4FFE9)); r.Circle(x + 9, y - 24, 7, C.Hex(0xE4FFE9)); r.Circle(x + 22, y - 10, 4, C.Hex(0xE4FFE9));
                    Eye(r, x - 9, y + 8, 6.5f, look, blink); Eye(r, x + 9, y + 8, 6.5f, look, blink);
                    Cheeks(r, x, y + 17, 17, 5);
                    r.Circle(x, y + 18, e.Cool < 0.5f ? 5.5f : 2.5f, Ink);
                    break;
                case EnemyKind.Lint:
                    r.Ellipse(x - 20 + Sin(t * 8) * 6, y + 35, 14, 8, Ink); r.Ellipse(x + 20 - Sin(t * 8) * 6, y + 35, 14, 8, Ink);
                    Fluff(r, x, y - 2, 40, 11, t, C.Hex(0xE7CFFF), C.Hex(0x8C63C9));
                    Eye(r, x - 14, y - 8, 11, look, blink); Eye(r, x + 14, y - 8, 11, look, blink);
                    r.Ellipse(x, y + 14, 13, 8, Ink);
                    r.Tri(x - 9, y + 8, x - 4, y + 8, x - 6.5f, y + 15, C.White);
                    r.Tri(x + 4, y + 8, x + 9, y + 8, x + 6.5f, y + 15, C.White);
                    Cheeks(r, x, y + 7, 27, 8);
                    break;
                case EnemyKind.Spider:
                    r.Line(x, Level.CeilingY, x, y - 20, 2, C.Hex(0xFFFFFF, 0.6f));
                    for (int i = -1; i <= 1; i += 2)
                        for (int j = 0; j < 4; j++)
                        {
                            float kx = x + i * (30 + j * 3), ky = y - 22 + j * 12 + Sin(t * 6 + j) * 3;
                            r.Line(x + i * 14, y - 6 + j * 5, kx, ky, 5, Ink);
                            r.Line(kx, ky, kx + i * 9, ky + 17, 4, Ink);
                        }
                    Ball(r, x, y, 27, 24, C.Hex(0xC79BF2), C.Hex(0x6B3FA8));
                    Eye(r, x - 9, y + 2, 8, look, blink); Eye(r, x + 9, y + 2, 8, look, blink);
                    r.Circle(x - 16, y - 12, 3.5f, C.White); r.Circle(x + 16, y - 12, 3.5f, C.White);
                    Cheeks(r, x, y + 13, 17, 5);
                    Smile(r, x, y + 11, 5, 2.4f);
                    break;
                case EnemyKind.Rat:
                    for (int i = 0; i < 6; i++)
                        r.Line(x - d * (34 + i * 9), y + 8 + Sin(t * 6 + i) * 5, x - d * (43 + i * 9), y + 8 + Sin(t * 6 + i + 1) * 5, 6 - i * 0.7f, C.Hex(0xFFA6BE));
                    r.Ellipse(x - 20, y + 20, 9, 5, C.Hex(0xFFA6BE)); r.Ellipse(x + 20, y + 20, 9, 5, C.Hex(0xFFA6BE));
                    Ball(r, x - d * 6, y + 2, 34, 21, C.Hex(0xD7D3E8), C.Hex(0x8780A8));
                    Ball(r, x + d * 24, y - 4, 20, 18, C.Hex(0xE4E0F2), C.Hex(0x9C95BC));
                    for (int i = 0; i < 2; i++)
                    {
                        float ex = x + d * (12 + i * 24);
                        r.Circle(ex, y - 22, 12, Ink); r.Circle(ex, y - 22, 9.5f, C.Hex(0xC9C4DE)); r.Circle(ex, y - 22, 6, C.Hex(0xFFA6BE));
                    }
                    Eye(r, x + d * 20, y - 7, 6.5f, look, blink); Eye(r, x + d * 34, y - 7, 6, look, blink);
                    r.Circle(x + d * 44, y + 2, 4.5f, C.Hex(0xFF7FA3));
                    r.Line(x + d * 40, y + 5, x + d * 54, y + 2, 1.5f, Ink); r.Line(x + d * 40, y + 8, x + d * 53, y + 12, 1.5f, Ink);
                    break;
                case EnemyKind.Toy:
                    {
                        float kx = x - d * 31, ky = y + 6;
                        r.Line(x - d * 20, ky, kx, ky, 6, Ink);
                        float a = Math.Abs(Cos(t * 7));
                        r.Ellipse(kx - d * 4, ky - 10 * a, 6, 9 * a + 2, C.Hex(0xFFD447));
                        r.Ellipse(kx - d * 4, ky + 10 * a, 6, 9 * a + 2, C.Hex(0xFFD447));
                        r.Ellipse(x - 13, y + 29, 10, 6, Ink); r.Ellipse(x + 13, y + 29 - Math.Abs(Sin(t * 8)) * 4, 10, 6, Ink);
                        r.RoundRect(x - 24, y - 4, 48, 32, 10, Ink);
                        r.RoundRectV(x - 21, y - 2, 42, 28, 8, C.Hex(0x9DF0E0), C.Hex(0x35A9A8));
                        r.Heart(x, y + 11, 8, C.Hex(0xFF6FA8));
                        r.RoundRect(x - 29, y - 34, 58, 34, 13, Ink);
                        r.RoundRectV(x - 26, y - 31, 52, 28, 11, C.Hex(0xFFE6F2), C.Hex(0xF3A9CD));
                        Eye(r, x - 11, y - 17, 8, look, blink); Eye(r, x + 11, y - 17, 8, look, blink);
                        Cheeks(r, x, y - 7, 19, 4.5f);
                        r.Line(x, y - 33, x, y - 42, 3, Ink); r.Circle(x, y - 43, 5, C.Hex(0xFF6F6F));
                        break;
                    }
                case EnemyKind.Ghost:
                    {
                        uint body = C.Hex(0xF3EEFF, 0.93f);
                        r.Glow(x, y, 66, C.Hex(0xC8B8FF, 0.45f));
                        r.Fan(x, y - 4, 36, 34, 3.14159f, 6.28318f, body);
                        r.Rect(x - 36, y - 4, 72, 24, body);
                        for (int i = 0; i < 4; i++) r.Circle(x - 27 + i * 18, y + 20 + Sin(t * 5 + i) * 5, 10, body);
                        Eye(r, x - 12, y - 8, 9.5f, look, blink); Eye(r, x + 12, y - 8, 9.5f, look, blink);
                        r.Ellipse(x, y + 10, 5, 6, Ink);
                        Cheeks(r, x, y + 5, 22, 7);
                        break;
                    }
                case EnemyKind.Bat:
                    {
                        float flap = e.State == 0 ? 0.15f : Sin(t * 18);
                        for (int i = -1; i <= 1; i += 2)
                        {
                            float wx = x + i * 46, wy = y - 8 - flap * 22;
                            r.Tri(x + i * 10, y - 10, wx, wy, x + i * 30, y + 14, C.Hex(0x7A55B8));
                            r.Tri(x + i * 10, y - 10, x + i * 30, y + 14, x + i * 12, y + 10, C.Hex(0x9470D4));
                            r.Line(x + i * 10, y - 10, wx, wy, 4, Ink);
                        }
                        r.Tri(x - 18, y - 10, x - 16, y - 30, x - 4, y - 17, Ink); r.Tri(x + 18, y - 10, x + 16, y - 30, x + 4, y - 17, Ink);
                        Ball(r, x, y, 21, 19, C.Hex(0xC3A0F5), C.Hex(0x5E3C9C));
                        Eye(r, x - 8, y - 3, 7.5f, look, blink); Eye(r, x + 8, y - 3, 7.5f, look, blink);
                        Cheeks(r, x, y + 7, 14, 4);
                        r.Tri(x - 6, y + 8, x - 2, y + 8, x - 4, y + 14, C.White); r.Tri(x + 2, y + 8, x + 6, y + 8, x + 4, y + 14, C.White);
                        break;
                    }
                case EnemyKind.MiniVac:
                    r.Circle(x - 24, y + 24, 10, Ink); r.Circle(x + 24, y + 24, 10, Ink);
                    r.Line(x + d * 34, y - 4, x + d * 54, y + 8 + breathe, 13, Ink);
                    r.Ellipse(x + d * 58, y + 12 + breathe, 10, 13, C.Hex(0x6E5C97));
                    r.RoundRect(x - 42, y - 30, 84, 54, 24, Ink);
                    r.RoundRectV(x - 39, y - 27, 78, 48, 21, C.Hex(0xFFA2A2), C.Hex(0xD13B66));
                    r.RoundRect(x - 28, y - 23, 40, 8, 4, C.Hex(0xFFFFFF, 0.6f));
                    Eye(r, x + d * 4, y - 6, 8.5f, look, blink); Eye(r, x + d * 25, y - 6, 8, look, blink);
                    r.Line(x + d * -6, y - 20, x + d * 11, y - 14, 4, Ink); r.Line(x + d * 33, y - 20, x + d * 19, y - 14, 4, Ink);
                    r.Arc(x + d * 14, y + 14, 6, 3.6f, 5.8f, 3, Ink);
                    break;
            }
            if (hit) { r.Glow(x, y, e.W * 0.9f, C.Hex(0xFFFFFF, 0.8f)); r.Sparkle(x + 14, y - 16, 16, C.White); }
        }

        private static bool IsAirborne(EnemyKind k)
        {
            return k == EnemyKind.Moth || k == EnemyKind.Fly || k == EnemyKind.Bubble || k == EnemyKind.Spider || k == EnemyKind.Ghost || k == EnemyKind.Bat;
        }

        // ------------------------------------------------------------ bosses
        public static void BossArt(Renderer r, Boss b, float playerX, float time)
        {
            // hazards that belong to the boss
            foreach (var p in b.Puddles)
            {
                float a = Math.Min(1, p.Life);
                r.Ellipse(p.X, -3, 100, 12, C.Hex(0x9B6A12, 0.75f * a));
                r.Ellipse(p.X - 12, -6, 70, 7, C.Hex(0xF2B63D, 0.85f * a));
                for (int i = 0; i < 4; i++)
                    r.Circle(p.X - 60 + i * 40, -8 - Math.Abs(Sin(time * 6 + i)) * 10, 5, C.Hex(0xFFE08A, 0.8f * a));
            }
            foreach (var k in b.Spikes)
            {
                if (k.Time < Boss.SpikeWarn)
                {
                    float pulse = 0.4f + 0.5f * Math.Abs(Sin(k.Time * 14));
                    r.Ellipse(k.X, -2, 52, 10, C.Hex(0xFF4F7A, pulse));
                    r.Text("!", k.X, -74, 52, C.Hex(0xFF4F7A, pulse), 0.5f, true);
                }
                else
                {
                    float grow = Math.Min(1, (k.Time - Boss.SpikeWarn) * 8);
                    float h = Boss.SpikeHeight * grow;
                    for (int i = -1; i <= 1; i++)
                    {
                        float bx = k.X + i * 26, top = -h * (i == 0 ? 1 : 0.72f);
                        r.Tri(bx - 25, 0, bx + 25, 0, bx + Sin(time * 9 + i) * 14, top - 6, Ink);
                        r.Tri(bx - 19, 0, bx + 19, 0, bx + Sin(time * 9 + i) * 14, top + 8, C.Hex(0xA5754F));
                    }
                }
            }

            float x = b.X, y = b.Y, t = b.T;
            if (b.Dead) { x += Sin(t * 60) * 9; }
            float look = playerX > x ? 1 : -1;
            bool blink = Blink(time, b.Kind);
            float breathe = Sin(t * 3) * 5;
            r.Ellipse(b.X, -2, b.W * 0.5f * Math.Max(0.3f, 1 + (b.Y + b.H / 2) / 900), 14, C.Hex(0x2B1B4A, 0.3f));
            if (b.Invuln > 0 && !b.Dead) r.Ring(x, y, b.W * 0.62f + Sin(t * 20) * 4, 6, C.Hex(0xBFEFFF, 0.8f));

            switch (b.Kind)
            {
                case 1:
                    for (int i = -1; i <= 1; i += 2)
                    {
                        float ex = x + i * 52, ey = y - 104 + breathe;
                        r.Ellipse(ex, ey, 36, 78, i * 0.3f, Ink);
                        r.Ellipse(ex, ey, 30, 72, i * 0.3f, C.Hex(0xD3C8F4));
                        r.Ellipse(ex, ey, 14, 50, i * 0.3f, C.Hex(0xFF9EC4));
                    }
                    Fluff(r, x, y + 6, 104, 14, t, C.Hex(0xF7F3FF), C.Hex(0x9F8BCF));
                    Eye(r, x - 38, y - 10, 31, look, blink); Eye(r, x + 38, y - 10, 31, look, blink);
                    r.Line(x - 68, y - 50, x - 20, y - 36, 9, Ink); r.Line(x + 68, y - 50, x + 20, y - 36, 9, Ink);
                    Cheeks(r, x, y + 30, 66, 20);
                    r.Ellipse(x, y + 24, 11, 8, C.Hex(0xFF7FA8));
                    r.RoundRect(x - 17, y + 38, 15, 24, 4, C.White); r.RoundRect(x + 2, y + 38, 15, 24, 4, C.White);
                    Smile(r, x, y + 27, 18, 5);
                    Crown(r, x, y - 92 + breathe, 38);
                    break;
                case 2:
                    {
                        float wob = Sin(t * 7) * 6;
                        r.Ellipse(x, y + 24, 128 + wob, 66 - wob, Ink);
                        r.Orb(x, y + 24, 122 + wob, 60 - wob, C.Hex(0xFFE58A), C.Hex(0xE08A1E), -0.3f, -0.6f);
                        Ball(r, x, y - 14, 96 - wob, 76 + wob, C.Hex(0xFFF0A8), C.Hex(0xEE9F27));
                        for (int i = 0; i < 4; i++) r.Circle(x - 90 + i * 60, y + 56 + Sin(t * 4 + i * 2) * 8, 13, C.Hex(0xE89522));
                        Eye(r, x - 32, y - 24, 25, look, blink); Eye(r, x + 32, y - 24, 25, look, blink);
                        Cheeks(r, x, y + 8, 62, 18);
                        if (b.Warning) { r.Ellipse(x, y + 24, 30, 24, Ink); r.Ellipse(x, y + 34, 18, 11, C.Hex(0xFF7FA3)); }
                        else Smile(r, x, y + 4, 24, 6);
                        float hy = y - 88 - wob;
                        r.RoundRect(x - 46, hy - 16, 92, 34, 8, Ink);
                        r.Circle(x - 32, hy - 34, 30, Ink); r.Circle(x + 32, hy - 34, 30, Ink); r.Circle(x, hy - 48, 36, Ink);
                        r.Circle(x - 32, hy - 34, 26, C.White); r.Circle(x + 32, hy - 34, 26, C.White); r.Circle(x, hy - 48, 32, C.White);
                        r.RoundRectV(x - 42, hy - 20, 84, 34, 6, C.White, C.Hex(0xD8D4F0));
                        break;
                    }
                case 3:
                    {
                        float spin = b.State == 1 ? b.X * 0.012f : Sin(t * 2) * 0.1f;
                        Fluff(r, x, y, 98, 15, t, C.Hex(0xD9A97A), C.Hex(0x6E442E));
                        for (int i = 0; i < 9; i++)
                        {
                            float a = spin + i * 0.7f;
                            r.Arc(x + Cos(a) * 24, y + Sin(a) * 24, 42 + (i % 3) * 14, a, a + 2.3f, 6, C.Hex(i % 2 == 0 ? 0x8A5A3B : 0xEBC39A, 0.85f));
                        }
                        Eye(r, x - 34, y - 14, 29, look, blink); Eye(r, x + 34, y - 14, 29, look, blink);
                        r.Line(x - 62, y - 52, x - 18, y - 42, 8, Ink); r.Line(x + 62, y - 52, x + 18, y - 42, 8, Ink);
                        Cheeks(r, x, y + 22, 60, 18);
                        r.Ellipse(x, y + 36, 26, 16, Ink);
                        r.Tri(x - 18, y + 24, x - 8, y + 23, x - 13, y + 38, C.White); r.Tri(x + 8, y + 23, x + 18, y + 24, x + 13, y + 38, C.White);
                        float bx = x + 42, by = y - 88;
                        r.Tri(bx, by, bx - 34, by - 22, bx - 34, by + 18, C.Hex(0xFF6FA8)); r.Tri(bx, by, bx + 34, by - 22, bx + 34, by + 18, C.Hex(0xFF6FA8));
                        r.Circle(bx, by, 11, C.Hex(0xFF9CC4));
                        break;
                    }
                case 4:
                    r.Line(x, Level.CeilingY, x, y - 60, 5, C.Hex(0xFFFFFF, 0.65f));
                    for (int i = -1; i <= 1; i += 2)
                        for (int j = 0; j < 4; j++)
                        {
                            float kx = x + i * (122 + j * 6), ky = y - 74 + j * 36 + Sin(t * 5 + j + i) * 10;
                            r.Line(x + i * 60, y - 20 + j * 16, kx, ky, 16, Ink);
                            r.Line(kx, ky, kx + i * 24, ky + 62, 13, Ink);
                            r.Circle(kx, ky, 10, C.Hex(0xE9A8FF));
                        }
                    Ball(r, x, y - 16, 92, 72, C.Hex(0xD7A8F8), C.Hex(0x5B2E9B));
                    r.Heart(x, y - 62, 18, C.Hex(0xFF7FB8));
                    Ball(r, x, y + 30, 66, 52, C.Hex(0xE5C0FF), C.Hex(0x8046BE));
                    Eye(r, x - 26, y + 24, 22, look, blink); Eye(r, x + 26, y + 24, 22, look, blink);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        r.Line(x + i * 44, y + 10, x + i * 58, y, 4, Ink); r.Line(x + i * 46, y + 18, x + i * 62, y + 13, 4, Ink);
                        r.Circle(x + i * 58, y - 2, 8, C.Hex(0x2B1B4A)); r.Circle(x + i * 56, y - 5, 2.5f, C.White);
                    }
                    Cheeks(r, x, y + 52, 42, 12);
                    Smile(r, x, y + 48, 12, 4);
                    r.Tri(x - 14, y + 58, x - 6, y + 60, x - 11, y + 74, C.White); r.Tri(x + 6, y + 60, x + 14, y + 58, x + 11, y + 74, C.White);
                    Crown(r, x, y - 84, 30);
                    break;
                default:
                    Overlord(r, b, x, y, look, blink, time);
                    break;
            }
            if (b.Flash > 0) r.Glow(x, y, b.W * 0.8f, C.Hex(0xFFFFFF, 0.55f));
            if (b.Warning && b.Kind != 2)
                r.Fancy("!", x, y - b.H / 2 - 150, 90, C.Hex(0xFFF27A), C.Hex(0xFF5C7A), Ink, 0.5f);
        }

        private static void Overlord(Renderer r, Boss b, float x, float y, float look, bool blink, float time)
        {
            float t = b.T;
            int d = b.Dir >= 0 ? 1 : -1;
            if (b.Phase == 2)
                for (int i = -1; i <= 1; i += 2)
                {
                    float fx = x + i * 80, len = 60 + Sin(t * 40 + i) * 14;
                    r.Glow(fx, y + 150, 70, C.Hex(0xFF9D3C, 0.7f));
                    r.Tri(fx - 24, y + 120, fx + 24, y + 120, fx, y + 120 + len, C.Hex(0xFF8A3D));
                    r.Tri(fx - 12, y + 120, fx + 12, y + 120, fx, y + 120 + len * 0.6f, C.Hex(0xFFF2A6));
                }
            for (int i = -1; i <= 1; i += 2)
            {
                float wx = x + i * 88, wy = y + 108;
                r.Circle(wx, wy, 36, Ink); r.Circle(wx, wy, 28, C.Hex(0x6E5C97)); r.Circle(wx, wy, 11, C.Hex(0xFFD447));
            }
            // hose and nozzle
            float px = x + d * 115, py = y - 20;
            for (int i = 0; i < 9; i++)
            {
                float k = i / 8f;
                float hx = px + d * k * 100, hy = py + Sin(k * 3.14f) * -70 + k * 110 + Sin(t * 3 + i) * 5;
                r.Circle(hx, hy, 22, Ink); r.Circle(hx, hy, 17, C.Hex(i % 2 == 0 ? 0x9C7BD8 : 0x7A58B8));
            }
            float nx = px + d * 112, ny = py + 112;
            r.RoundRect(nx - 36, ny - 14, 72, 46, 16, Ink);
            r.RoundRectV(nx - 31, ny - 9, 62, 36, 13, C.Hex(0xFFD0E8), C.Hex(0xD75CA5));
            if (b.Phase == 1 && b.State == 1)
                for (int i = 0; i < 8; i++)
                {
                    float k = 1 - (time * 2 + i * 0.125f) % 1f;
                    r.Line(nx + d * (40 + k * 420), ny + 8 + Sin(i * 2.3f) * 110 * k, nx + d * (40 + k * 340), ny + 8 + Sin(i * 2.3f) * 90 * k, 6, C.Hex(0xFFFFFF, 0.55f * (1 - k)));
                }
            // canister
            r.RoundRect(x - 130, y - 116, 260, 226, 100, Ink);
            r.RoundRectV(x - 122, y - 108, 244, 210, 94, C.Hex(0xC7A2FF), C.Hex(0x4A2A8C));
            r.RoundRect(x - 92, y - 96, 120, 20, 10, C.Hex(0xFFFFFF, 0.45f));
            // dust window
            r.Circle(x, y + 58, 42, Ink); r.Circle(x, y + 58, 35, C.Hex(0x2A1E55));
            for (int i = 0; i < 7; i++)
            {
                float a = t * 2 + i * 0.9f;
                r.Circle(x + Cos(a) * (10 + i * 3), y + 58 + Sin(a) * (10 + i * 3), 6, C.Hex(0xC9C0E8, 0.8f));
            }
            // horns
            r.Tri(x - 100, y - 76, x - 128, y - 160, x - 58, y - 104, C.Hex(0xFF7FB8));
            r.Tri(x + 100, y - 76, x + 128, y - 160, x + 58, y - 104, C.Hex(0xFF7FB8));
            // face
            uint eye = b.Phase == 3 ? C.Hex(0xFF5C7A) : C.Hex(0xFFE66B);
            r.RoundRect(x - 98, y - 70, 196, 92, 42, Ink);
            r.RoundRectV(x - 90, y - 62, 180, 76, 36, C.Hex(0x2A2560), C.Hex(0x100C28));
            for (int i = -1; i <= 1; i += 2)
            {
                float ex = x + i * 40 + look * 8;
                r.Glow(ex, y - 24, 44, C.Alpha(eye, 0.6f));
                if (blink) r.Line(ex - 18, y - 24, ex + 18, y - 24, 7, eye);
                else
                {
                    r.Ellipse(ex, y - 22, 19, 23, eye);
                    r.Circle(ex - 6, y - 32, 7, C.White); r.Circle(ex + 7, y - 14, 3.5f, C.White);
                }
                r.Line(ex + i * 28, y - 62 + (b.Phase - 1) * -4, ex - i * 20, y - 38 + b.Phase * 3, 10, Ink);
            }
            r.Arc(x, y + 24, 22, 3.75f, 5.67f, 6, C.Hex(0xFF9CC4));
            Cheeks(r, x, y + 30, 90, 17);
            Crown(r, x, y - 112, 34);
        }
    }
}
