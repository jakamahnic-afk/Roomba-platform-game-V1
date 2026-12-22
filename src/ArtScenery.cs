// Scenery behind the levels, the rugs, the goo walls and the treasure chest.
// Background things are opaque but hazed, have no outlines and never look like a shelf or a table,
// so they cannot be mistaken for something to stand on or collect. The rooms brighten as they get cleaner.
using System;

namespace RoombaGame
{
    internal static partial class Art
    {
        private const float PropSpacing = 720, PropParallax = 0.4f;
        private static readonly int[] PropOrder = { 0, 3, 1, 4, 2, 5 }; // things on the floor and on the wall take turns
        private static float shine; // how clean the room is, 0..1; 1 = spotless

        // ------------------------------------------------------------ the room behind the level
        /// <summary>Everything between the wallpaper and the level itself, in screen coordinates.</summary>
        private static void Room(Renderer r, Theme theme, float camX, float drop, float time)
        {
            float w = r.ViewW, floor = 940 + drop, scroll = camX * PropParallax;
            LowerWall(r, theme, camX, floor, w, time);
            int first = (int)Math.Floor(scroll / PropSpacing) - 1, last = first + (int)(w / PropSpacing) + 3;
            if (theme == Theme.Attic)
                for (int i = first; i <= last; i++) RoofFrame(r, i * PropSpacing - scroll + 160, drop);
            for (int i = first; i < last; i++)
                Prop(r, theme, PropOrder[((i % 6) + 6) % 6], i, i * PropSpacing - scroll + 160, drop, floor, time);
            // a haze pushes the room back, so platforms, dirt and pests stand out; a dirty room is also a little dull
            uint haze = theme == Theme.Living ? H(0xFFE4EC, 0.28f) : theme == Theme.Kitchen ? H(0xD6F8EC, 0.28f)
                : theme == Theme.Bathroom ? H(0xD8EFFF, 0.28f) : theme == Theme.Garage ? H(0xBDB0E8, 0.28f) : H(0x33287A, 0.28f);
            r.Rect(0, 0, w, 1080, haze);
            r.Rect(0, 0, w, 1080, C.Alpha(theme == Theme.Attic ? H(0x1A1440) : H(0x8E86A8), 0.11f * (1 - shine)));
            r.Additive(true);
            for (int i = first; i < last; i++)
                Lights(r, theme, PropOrder[((i % 6) + 6) % 6], i * PropSpacing - scroll + 160, drop, floor, time);
            r.Additive(false);
            Drifting(r, theme, camX, floor, w, time);
        }

        private static void LowerWall(Renderer r, Theme theme, float camX, float floor, float w, float time)
        {
            float top = floor - 200, scroll = camX * PropParallax;
            uint skirting;
            switch (theme)
            {
                case Theme.Living: // white panelling
                    r.Rect(0, top, w, 1080 - top, H(0xFFF3EA, 0.65f));
                    for (float x = -(scroll % 180) - 180; x < w; x += 180)
                    {
                        r.RoundRect(x + 18, top + 34, 144, 126, 10, H(0xE9B7A6, 0.4f));
                        r.RoundRect(x + 26, top + 42, 128, 110, 8, H(0xFFF6EF, 0.9f));
                    }
                    r.Rect(0, top - 10, w, 18, H(0xFFFFFF)); r.Rect(0, top + 8, w, 5, H(0xD99A8A, 0.45f));
                    skirting = H(0xFFFFFF);
                    break;
                case Theme.Kitchen: // little backsplash tiles, a few of them decorated
                    {
                        r.Rect(0, top, w, 1080 - top, H(0xC8EFE4, 0.6f));
                        int first = (int)Math.Floor(scroll / 56) - 1;
                        for (int i = first; i < first + (int)(w / 56) + 3; i++)
                            for (int j = 0; j < 4; j++)
                            {
                                float x = i * 56 - scroll, y = top + 12 + j * 56;
                                int k = ((i * 3 + j * 5) % 11 + 11) % 11;
                                r.RoundRect(x + 3, y + 3, 50, 50, 9, k == 0 ? H(0xFFC3CF, 0.6f) : k == 4 ? H(0xA8E2D4, 0.7f) : H(0xFFFFFF, 0.55f));
                                if (k != 0) continue;
                                if (((i + j) & 1) == 0) r.Heart(x + 28, y + 28, 11, H(0xFFFFFF, 0.85f));
                                else
                                {
                                    for (int p = 0; p < 5; p++) r.Circle(x + 28 + Cos(p * 1.2566f) * 9, y + 28 + Sin(p * 1.2566f) * 9, 6, H(0xFFFFFF, 0.75f));
                                    r.Circle(x + 28, y + 28, 5, H(0xFFE066, 0.8f));
                                }
                            }
                        r.Rect(0, top - 6, w, 16, H(0x8FCFC0));
                        skirting = H(0x8FCFC0);
                        break;
                    }
                case Theme.Bathroom: // mosaic with a wave
                    r.Rect(0, top, w, 1080 - top, H(0x8FC8F4, 0.45f));
                    for (float x = -(scroll % 64) - 64; x < w; x += 64)
                        for (int j = 0; j < 3; j++) r.RoundRect(x + 3, top + 44 + j * 64, 58, 58, 8, H(0xFFFFFF, 0.3f));
                    for (float x = -(scroll % 90) - 90; x < w + 90; x += 90)
                    {
                        r.Fan(x, top + 22, 46, 20, 3.14159f, 6.28318f, H(0xFFFFFF, 0.85f));
                        r.Fan(x + 45, top + 21, 46, 15, 0, 3.14159f, H(0x7FB6EC, 0.7f));
                    }
                    skirting = H(0xFFFFFF, 0.9f);
                    break;
                case Theme.Garage: // painted bricks
                    r.Rect(0, top, w, 1080 - top, H(0x8477BC, 0.5f));
                    for (int j = 0; j < 4; j++)
                        for (float x = -((scroll + j % 2 * 70) % 140) - 140; x < w; x += 140)
                            r.RoundRect(x + 4, top + 22 + j * 46, 132, 38, 7, H(0xA99BDA, 0.5f));
                    r.Rect(0, top - 10, w, 22, H(0x6E5C97, 0.8f)); r.Rect(0, top + 12, w, 4, H(0xFFD447, 0.45f));
                    skirting = H(0x6E5C97);
                    break;
                default: // attic boards
                    r.Rect(0, top, w, 1080 - top, H(0x3A2468, 0.6f));
                    for (float x = -(scroll % 90) - 90; x < w; x += 90)
                    {
                        r.RectV(x + 3, top + 18, 84, 1080 - top, H(0x7A4A8E, 0.65f), H(0x4A2A64, 0.65f));
                        r.Circle(x + 45, top + 36 + Hash((int)((x + scroll) / 90)) * 90, 3.5f, H(0x2A1650, 0.4f));
                    }
                    r.Rect(0, top, w, 16, H(0x9A63A0, 0.95f));
                    skirting = H(0x5A3A80);
                    break;
            }
            r.RectV(0, floor - 72, w, 42, H(0x2B1B4A, 0), H(0x2B1B4A, 0.1f));
            r.Rect(0, floor - 30, w, 30, skirting);
            r.Rect(0, floor - 30, w, 4, H(0xFFFFFF, 0.5f));
            float k2 = time % 4 / 1.3f;
            if (shine >= 1 && k2 < 1) // so clean that it gleams
            {
                float sx = -200 + k2 * (w + 400);
                r.Quad(sx, top, sx + 120, top, sx + 40, floor, sx - 80, floor, H(0xFFFFFF, 0.2f));
            }
        }

        /// <summary>Six things per room; they repeat in turn as the Roomba drives along.</summary>
        private static void Prop(Renderer r, Theme theme, int pick, int i, float x, float drop, float floor, float time)
        {
            switch (theme)
            {
                case Theme.Living:
                    if (pick == 0)
                    {
                        Window(r, x, 280 + drop, 320, 360, 0, time);
                        Curtains(r, x, 280 + drop, 320, 360, H(0xFF9DBB), H(0xE4759B), time);
                    }
                    else if (pick == 1) { CatPicture(r, x + 90, 370 + drop, i); CatPicture(r, x + 290, 460 + drop, i + 1); }
                    else if (pick == 2)
                    {
                        r.Line(x + 150, floor, x + 150, floor - 360, 14, H(0xB98A72));
                        r.Glow(x + 150, floor - 370, 220, H(0xFFF2A8, 0.55f));
                        r.Quad(x + 104, floor - 424, x + 196, floor - 424, x + 232, floor - 336, x + 68, floor - 336, H(0xFFD98A), H(0xFFD98A), H(0xFFB46A), H(0xFFB46A));
                        Bunting(r, x + 260, 230 + drop, 360, time);
                    }
                    else if (pick == 3) { Bookshelf(r, x, i, floor); SleepingCat(r, x + 180, floor - 420, time); Plant(r, x + 440, floor, time); }
                    else if (pick == 4) Fireplace(r, x + 20, floor, time);
                    else FishTank(r, x + 20, floor, time);
                    break;
                case Theme.Kitchen:
                    if (pick == 0)
                    {
                        Window(r, x, 260 + drop, 300, 300, 1, time);
                        Curtains(r, x, 260 + drop, 300, 180, H(0xFFD36E), H(0xF0A63C), time);
                        HerbPots(r, x + 40, 576 + drop, time);
                    }
                    else if (pick == 1) WallCabinet(r, x, 220 + drop);
                    else if (pick == 2)
                    {
                        r.RoundRect(x, 330 + drop, 380, 14, 6, H(0x8FB8B0));
                        for (int k = 0; k < 3; k++)
                        {
                            float px = x + 70 + k * 120, sw = Sin(time * 1.2f + k) * 4;
                            r.Line(px, 344 + drop, px + sw, 420 + drop, 8, H(0x7A6A9A));
                            r.Circle(px + sw, 465 + drop, 46 - k * 6, H(0xFF9FB6)); r.Circle(px + sw, 465 + drop, 32 - k * 5, H(0xE9728F));
                            r.Ellipse(px + sw - 12, 450 + drop, 10, 6, -0.6f, H(0xFFFFFF, 0.6f));
                        }
                    }
                    else if (pick == 3)
                    {
                        r.RoundRect(x, floor - 300, 360, 300, 20, H(0xE6F8F2));
                        r.RoundRect(x + 20, floor - 270, 150, 250, 14, H(0xAFE2D4)); r.RoundRect(x + 190, floor - 270, 150, 250, 14, H(0xAFE2D4));
                        r.Circle(x + 150, floor - 150, 9, H(0xFF9FB6)); r.Circle(x + 210, floor - 150, 9, H(0xFF9FB6));
                        FruitBowl(r, x + 180, floor - 300);
                    }
                    else if (pick == 4) CatClock(r, x + 190, 330 + drop, time);
                    else KettleCupboard(r, x + 20, floor, time);
                    break;
                case Theme.Bathroom:
                    if (pick == 0)
                    {
                        Window(r, x + 30, 250 + drop, 250, 260, 2, time);
                        HangingPlant(r, x + 370, 230 + drop, time);
                    }
                    else if (pick == 1)
                    {
                        r.Ellipse(x + 170, 420 + drop, 150, 190, H(0xFFB6D5)); r.Ellipse(x + 170, 420 + drop, 128, 168, H(0xD8F6FF));
                        r.Line(x + 100, 350 + drop, x + 170, 280 + drop, 16, H(0xFFFFFF, 0.8f)); r.Line(x + 110, 410 + drop, x + 220, 300 + drop, 8, H(0xFFFFFF, 0.7f));
                        for (int k = 0; k < 9; k++) r.Circle(x + 170 + Cos(k * 0.7f) * 150, 420 + drop - Math.Abs(Sin(k * 0.7f)) * 190, 9, H(0xFFFFFF, 0.9f));
                        Bottles(r, x + 380, 520 + drop);
                    }
                    else if (pick == 2)
                    {
                        r.RoundRect(x + 40, 450 + drop, 260, 6, 3, H(0xB9CDEB));
                        r.RoundRect(x + 70, 452 + drop, 90, 230, 16, H(0xFFB0C8)); r.RoundRect(x + 180, 452 + drop, 90, 190, 16, H(0xFFE08A));
                        for (int k = 0; k < 3; k++) { r.Rect(x + 70, 640 + drop + k * 12, 90, 6, H(0xFFFFFF, 0.7f)); r.Rect(x + 180, 600 + drop + k * 12, 90, 6, H(0xFFFFFF, 0.7f)); }
                        r.Heart(x + 115, 540 + drop, 20, H(0xFFFFFF, 0.8f)); r.Star(x + 225, 530 + drop, 20, 5, 0.5f, 0, H(0xFFFFFF, 0.8f));
                    }
                    else if (pick == 3) ShowerCurtain(r, x + 40, 250 + drop, floor, time);
                    else if (pick == 4) Bathtub(r, x + 30, floor, time);
                    else PortholeWindow(r, x + 190, 380 + drop, time);
                    break;
                case Theme.Garage:
                    if (pick == 0) Window(r, x + 30, 240 + drop, 280, 220, 3, time);
                    else if (pick == 1)
                    {
                        r.RoundRect(x, 300 + drop, 380, 300, 22, H(0xE8C39A));
                        for (int k = 0; k < 6; k++) for (int j = 0; j < 4; j++) r.Circle(x + 45 + k * 60, 340 + drop + j * 70, 4, H(0xA8805E, 0.6f));
                        r.Line(x + 70, 350 + drop, x + 70, 520 + drop, 22, H(0xFF8FA8)); r.RoundRect(x + 30, 340 + drop, 80, 46, 12, H(0x8C86B8));
                        r.Line(x + 180, 360 + drop, x + 180, 530 + drop, 18, H(0x8C86B8)); r.Ring(x + 180, 350 + drop, 26, 16, H(0x8C86B8));
                        r.Line(x + 270, 350 + drop, x + 270, 430 + drop, 24, H(0x7FD6C0)); r.Line(x + 270, 430 + drop, x + 270, 540 + drop, 10, H(0x8C86B8));
                    }
                    else if (pick == 2) { MetalRack(r, x, drop, floor); PaintCans(r, x + 420, floor); }
                    else if (pick == 3) Bicycle(r, x + 190, 420 + drop, time);
                    else if (pick == 4) HangingLamp(r, x + 190, 330 + drop, time + i);
                    else NeonSign(r, x + 40, 300 + drop, time);
                    break;
                default:
                    if (pick == 0) Window(r, x + 20, 190 + drop, 320, 320, 4, time);
                    else if (pick == 1)
                    {
                        r.RoundRect(x, floor - 200, 220, 200, 18, H(0x8A62B8)); r.RoundRect(x + 40, floor - 340, 170, 140, 18, H(0xA274C8));
                        r.Rect(x + 96, floor - 200, 26, 200, H(0xD9B08A)); r.Rect(x + 112, floor - 340, 22, 140, H(0xD9B08A));
                        r.Heart(x + 165, floor - 272, 22, H(0xFF9CC4));
                        Candle(r, x + 188, floor - 340, time + i);
                    }
                    else if (pick == 2)
                    {
                        for (int k = 0; k < 4; k++)
                        {
                            float px = x + k * 110, len = 260 + Hash(i * 7 + k) * 170;
                            float sw = Sin(time + k + i) * 10;
                            r.Line(px, 150 + drop, px + sw, len + drop, 2, H(0xD9C8FF, 0.7f));
                            r.Glow(px + sw, len + drop, 50, H(0xFFE88A, 0.5f));
                            r.Star(px + sw, len + drop, 24, 5, 0.5f, Sin(time + k) * 0.2f, H(0xFFE88A));
                        }
                    }
                    else if (pick == 3) RockingHorse(r, x + 190, floor, time);
                    else if (pick == 4) Lanterns(r, x + 40, drop, time + i);
                    else GrandfatherClock(r, x + 130, floor, time);
                    break;
            }
        }

        /// <summary>Sunbeams, lamp light and warm pools, drawn additively over the hazed room.</summary>
        private static void Lights(Renderer r, Theme theme, int pick, float x, float drop, float floor, float time)
        {
            float power = 0.55f + 0.45f * shine;
            if (theme == Theme.Living && pick == 0) Sunbeam(r, x, 640 + drop, 320, floor, 0xFFE9C0, power, time);
            else if (theme == Theme.Kitchen && pick == 0) Sunbeam(r, x, 560 + drop, 300, floor, 0xFFE9A0, power, time);
            else if (theme == Theme.Bathroom && pick == 0) Sunbeam(r, x + 30, 510 + drop, 250, floor, 0xDFF3FF, power, time);
            else if (theme == Theme.Garage && pick == 0) Sunbeam(r, x + 30, 460 + drop, 280, floor, 0xFFB48A, power * 1.4f, time);
            else if (theme == Theme.Garage && pick == 4)
            {
                float lx = x + 190 + Sin(time * 1.1f) * 46, lean = (lx - x - 190) * 0.8f;
                uint light = H(0xFFF2B0, 0.2f * power), fade = H(0xFFF2B0, 0);
                r.Quad(lx - 34, 374 + drop, lx + 34, 374 + drop, lx + 190 + lean, floor, lx - 190 + lean, floor, light, light, fade, fade);
                r.Ellipse(lx + lean, floor - 2, 190, 15, H(0xFFF2B0, 0.3f * power));
            }
            else if (theme == Theme.Living && pick == 4) r.Glow(x + 185, floor - 80, 260, H(0xFFB055, 0.16f + 0.04f * Sin(time * 3)));
            else if (theme == Theme.Attic)
            {
                if (pick == 0) Sunbeam(r, x + 20, 510 + drop, 320, floor, 0xBFD0FF, power, time);
                else if (pick == 1) r.Glow(x + 188, floor - 390, 220, H(0xFFB86B, 0.16f));
                else if (pick == 4) for (int i = 0; i < 3; i++) r.Glow(x + 40 + i * 120, 300 + drop + (i % 2) * 130, 220, H(0xFFB86B, 0.13f));
            }
        }

        /// <summary>Petals, sparkles and fireflies.</summary>
        private static void Drifting(Renderer r, Theme theme, float camX, float floor, float w, float time)
        {
            if (theme == Theme.Living)
                for (int i = 0; i < 16; i++)
                {
                    float px = ((Hash(i + 20) * 2600 - camX * 0.3f - time * (14 + Hash(i) * 20)) % (w + 100) + w + 100) % (w + 100) - 50;
                    float py = (Hash(i + 31) * 900 + time * (22 + Hash(i + 2) * 26)) % 960 + Sin(time * 1.3f + i) * 14;
                    r.Ellipse(px, py, 11, 6, time * (0.6f + Hash(i)) + i, H(i % 2 == 0 ? 0xFF9CC4 : 0xFFFFFF, 0.6f));
                }
            if (theme != Theme.Attic)
            {
                int n = (int)(4 + 14 * shine); // the cleaner, the more it twinkles
                for (int i = 0; i < n; i++)
                {
                    float px = ((Hash(i + 60) * 2400 - camX * 0.3f + Sin(time * 0.4f + i) * 60) % (w + 100) + w + 100) % (w + 100) - 50;
                    float py = 200 + Hash(i + 71) * 640 + Sin(time * 0.7f + i * 2) * 30;
                    r.Sparkle(px, py, 4 + 8 * Math.Abs(Sin(time * 1.4f + i)), H(0xFFFFFF, 0.65f));
                }
                return;
            }
            for (int i = 0; i < 20; i++)
            {
                float px = ((Hash(i + 80) * 2400 - camX * 0.45f + Sin(time * 0.6f + i) * 90) % (w + 100) + w + 100) % (w + 100) - 50;
                float py = floor - 60 - Hash(i + 90) * 520 + Sin(time * 0.9f + i * 3) * 40;
                float lit = 0.45f + 0.55f * Math.Abs(Sin(time * 1.7f + i));
                r.Glow(px, py, 24, H(0xE8FF8A, 0.55f * lit));
                r.Circle(px, py, 3.5f, H(0xF6FFC0, lit));
            }
        }

        /// <summary>Soft darkening towards the edges of the screen.</summary>
        public static void Vignette(Renderer r, Theme theme)
        {
            int rgb = theme == Theme.Attic ? 0x0D0626 : 0x2B1B4A;
            float w = r.ViewW;
            r.RectH(0, 0, 260, 1080, H(rgb, 0.16f), H(rgb, 0));
            r.RectH(w - 260, 0, 260, 1080, H(rgb, 0), H(rgb, 0.16f));
            r.RectV(0, 940, w, 140, H(rgb, 0), H(rgb, 0.14f));
            r.RectV(0, 0, w, 200, H(rgb, 0.1f), H(rgb, 0));
        }

        // ------------------------------------------------------------ pieces
        /// <summary>sky: 0 morning, 1 noon, 2 golden afternoon, 3 sunset, 4 night - the rooms go through a day.</summary>
        private static void Window(Renderer r, float x, float y, float w, float h, int sky, float time)
        {
            bool night = sky == 4;
            uint frame = night ? H(0x6B54A8) : H(0xFFFFFF, 0.95f);
            uint[] tops = { H(0xFFD9C2), H(0x8FD6FF), H(0x9FD8FF), H(0x7A5CC8), H(0x1B1650) };
            uint[] bottoms = { H(0xBFE6FF), H(0xD9F4FF), H(0xFFE6B8), H(0xFF9E7A), H(0x4B3A8E) };
            r.RoundRect(x - 16, y - 16, w + 32, h + 32, 30, frame);
            r.RoundRectV(x, y, w, h, 18, tops[sky], bottoms[sky]);
            if (night)
            {
                float mx = x + w * 0.66f, my = y + h * 0.34f;
                r.Glow(mx, my, 150, H(0xFFF3B0, 0.45f));
                r.Orb(mx, my, 56, H(0xFFFCE0), H(0xFFE08A));
                r.Circle(mx - 18, my - 8, 9, H(0xF2D070, 0.7f)); r.Circle(mx + 16, my + 18, 13, H(0xF2D070, 0.7f));
                for (int i = 0; i < 14; i++)
                    r.Sparkle(x + 20 + Hash(i) * (w - 40), y + 20 + Hash(i + 40) * (h - 40), 4 + 6 * Math.Abs(Sin(time * 1.5f + i)), H(0xFFFFFF, 0.85f));
                r.RoundRect(x + 14 + time * 9 % (w - 150), y + h * 0.4f, 124, 15, 7.5f, H(0xFFFFFF, 0.25f));
                float k = time % 7 / 0.9f;
                if (k < 1) // shooting star
                {
                    float sx = x + 70 + k * (w - 110), sy = y + h * 0.55f + k * 70;
                    r.Line(sx - 55, sy - 24, sx, sy, 3, H(0xFFF7D0, 0.8f * (1 - k)));
                    r.Sparkle(sx, sy, 12 * (1 - k) + 4, H(0xFFFFFF, 1 - k * 0.5f));
                }
            }
            else
            {
                if (sky == 3)
                {
                    r.Glow(x + w * 0.62f, y + h * 0.72f, 120, H(0xFFD36E, 0.8f));
                    r.Fan(x + w * 0.62f, y + h * 0.76f, 46, 46, 3.14159f, 6.28318f, H(0xFFE08A));
                }
                else
                {
                    float sunX = x + w * (sky == 0 ? 0.24f : sky == 2 ? 0.8f : 0.76f), sunY = y + h * (sky == 0 ? 0.64f : sky == 2 ? 0.55f : 0.24f);
                    uint sun = sky == 0 ? H(0xFFE9A0) : sky == 2 ? H(0xFFC94D) : H(0xFFE34D);
                    r.Glow(sunX, sunY, 90, C.Alpha(sun, 0.9f));
                    r.Circle(sunX, sunY, 32, sun);
                }
                uint cloud = sky == 3 ? H(0xFFC2B0, 0.9f) : H(0xFFFFFF, 0.92f);
                Cloud(r, x + 40 + time * 12 % (w - 130), y + h * 0.45f, 0.8f, cloud);
                Cloud(r, x + 24 + (time * 6 + 90) % (w - 90), y + h * 0.17f, 0.45f, cloud);
                r.Fan(x + w * 0.3f, y + h, w * 0.3f, h * 0.3f, 3.14159f, 6.28318f, sky == 3 ? H(0x6B4FA8) : H(0x9BE38E));
                r.Fan(x + w * 0.72f, y + h, w * 0.27f, h * 0.22f, 3.14159f, 6.28318f, sky == 3 ? H(0x5A3F90) : H(0x7FD682));
                if (sky != 3)
                    for (int i = 0; i < 3; i++)
                    {
                        float fx = x + w * (0.16f + i * 0.13f) + Sin(time * 2 + i) * 3, fy = y + h - 26 - (i % 2) * 14;
                        r.Circle(fx, fy, 7, H(i == 1 ? 0xFFE066 : 0xFF9CC4)); r.Circle(fx, fy, 2.5f, C.White);
                    }
                float fly = time * 0.11f % 1f, fade = Math.Min(1, Math.Min(fly, 1 - fly) * 8);
                float bx = x + 20 + fly * (w - 40), by = y + h * 0.3f + Sin(fly * 9) * 18;
                r.Arc(bx - 7, by, 7, 3.6f, 5.9f, 3, H(0x6B5B8E, fade)); r.Arc(bx + 7, by, 7, 3.6f, 5.9f, 3, H(0x6B5B8E, fade));
                if (shine >= 1) // the reward for a spotless room
                {
                    r.Arc(x + w * 0.5f, y + h, w * 0.36f, 3.3f, 6.12f, 10, H(0xFF9CC4, 0.8f));
                    r.Arc(x + w * 0.5f, y + h, w * 0.36f - 10, 3.3f, 6.12f, 10, H(0xFFE08A, 0.8f));
                    r.Arc(x + w * 0.5f, y + h, w * 0.36f - 20, 3.3f, 6.12f, 10, H(0x9AD4FF, 0.8f));
                }
            }
            r.Rect(x, y, w, 9, H(0x2B1B4A, 0.12f)); r.Rect(x, y, 9, h, H(0x2B1B4A, 0.12f));
            r.Rect(x + w / 2 - 6, y, 12, h, frame);
            r.Rect(x, y + h / 2 - 6, w, 12, frame);
            r.RoundRect(x - 24, y + h + 10, w + 48, 16, 8, frame);
        }

        private static void Sunbeam(Renderer r, float x, float y, float w, float floor, int rgb, float power, float time)
        {
            uint wide = H(rgb, 0.1f * power), wideEnd = H(rgb, 0.03f * power), core = H(rgb, 0.11f * power), coreEnd = H(rgb, 0.02f * power);
            r.Quad(x, y, x + w, y, x + w + 250, floor, x + 120, floor, wide, wide, wideEnd, wideEnd);
            r.Quad(x + w * 0.2f, y, x + w * 0.8f, y, x + w * 0.8f + 220, floor, x + w * 0.2f + 150, floor, core, core, coreEnd, coreEnd);
            for (int i = 0; i < 6; i++)
            {
                float k = (time * 0.025f + Hash(i + 2)) % 1f;
                r.Circle(x + 30 + Hash(i + 9) * w + (1 - k) * 150, floor - k * (floor - y), 2.5f, H(0xFFFFFF, 0.5f));
            }
            r.Ellipse(x + 185 + w / 2, floor - 3, w / 2 + 60, 15, H(rgb, 0.3f * power));
        }

        private static void Curtains(Renderer r, float x, float y, float w, float h, uint cloth, uint fold, float time)
        {
            r.Line(x - 52, y - 30, x + w + 52, y - 30, 10, H(0xB98A72));
            r.Circle(x - 54, y - 30, 11, H(0xB98A72)); r.Circle(x + w + 54, y - 30, 11, H(0xB98A72));
            for (int side = 0; side < 2; side++)
            {
                float outer = side == 0 ? x - 42 : x + w + 42, dir = side == 0 ? 1 : -1;
                float sway = Sin(time * 1.1f + side * 2) * 8, tie = y + h * 0.62f;
                r.Quad(outer, y - 28, outer + dir * 118, y - 28, outer + dir * 34, tie, outer, tie, cloth);
                r.Quad(outer, tie, outer + dir * 34, tie, outer + dir * 94 + sway, y + h + 40, outer, y + h + 40, cloth);
                for (int i = 1; i < 4; i++) r.Line(outer + dir * i * 28, y - 24, outer + dir * i * 8, tie, 4, fold);
                for (int i = 1; i < 3; i++) r.Line(outer + dir * i * 10, tie, outer + dir * i * 30 + sway * 0.6f, y + h + 34, 4, fold);
                r.RoundRect(side == 0 ? outer - 4 : outer - 44, tie - 10, 48, 20, 8, H(0xFFE066));
            }
        }

        private static void Bunting(Renderer r, float x, float y, float w, float time)
        {
            uint[] flags = { H(0xFF9AAE), H(0x9AD4FF), H(0xFFE08A), H(0xB6F0B0), H(0xD3B0FF) };
            for (int i = 0; i < 7; i++)
            {
                float k = (i + 0.5f) / 7f, px = x + k * w, py = y + Sin(k * 3.14159f) * 40, sway = Sin(time * 2 + i) * 4;
                r.Tri(px - 20, py, px + 20, py + 2, px + sway, py + 42, flags[i % 5]);
            }
            for (int i = 0; i < 14; i++)
                r.Line(x + i / 14f * w, y + Sin(i / 14f * 3.14159f) * 40, x + (i + 1) / 14f * w, y + Sin((i + 1) / 14f * 3.14159f) * 40, 3, H(0x8A6A7A, 0.7f));
        }

        private static void Bookshelf(Renderer r, float x, int seed, float floor)
        {
            r.RoundRect(x, floor - 420, 340, 420, 24, H(0xDB9C7C));
            uint[] books = { H(0xFF9AAE), H(0x9AD4FF), H(0xFFE08A), H(0xB6F0B0), H(0xD3B0FF) };
            for (int s = 0; s < 2; s++)
            {
                float sy = floor - 232 + s * 180;
                r.RoundRect(x + 14, sy - 138, 312, 154, 10, H(0xC2866A));
                for (int k = 0; k < 9; k++)
                {
                    float bh = 76 + Hash(seed * 31 + s * 7 + k) * 48;
                    r.RoundRect(x + 24 + k * 33, sy - bh, 28, bh, 6, books[(k + s) % 5]);
                    r.Rect(x + 24 + k * 33, sy - bh + 14, 28, 7, H(0xFFFFFF, 0.55f));
                }
            }
        }

        /// <summary>A cat curled up asleep on top of whatever surface is at y.</summary>
        private static void SleepingCat(Renderer r, float x, float y, float time)
        {
            float breathe = Sin(time * 1.8f) * 3;
            uint fur = H(0xF6AE6C), dark = H(0xD9823E);
            float px = x + 56, py = y - 16;
            for (int i = 1; i <= 8; i++)
            {
                float k = i / 8f, nx = x + 56 + k * 40 - k * k * 14 + Sin(time * 2) * 14 * k * k, ny = y - 16 + k * 76;
                r.Line(px, py, nx, ny, 19 - i, i % 3 == 0 ? dark : fur); r.Circle(nx, ny, (19 - i) / 2f, i % 3 == 0 ? dark : fur);
                px = nx; py = ny;
            }
            r.Ellipse(x + 10, y - 29 - breathe / 2, 62, 30 + breathe / 2, fur);
            for (int i = 0; i < 3; i++) r.Line(x + 4 + i * 22, y - 57 - breathe, x + 12 + i * 22, y - 34, 7, dark);
            r.Circle(x - 42, y - 32, 31, fur);
            r.Tri(x - 70, y - 42, x - 66, y - 76, x - 44, y - 58, fur); r.Tri(x - 14, y - 42, x - 18, y - 76, x - 40, y - 58, fur);
            r.Tri(x - 64, y - 50, x - 62, y - 66, x - 50, y - 57, H(0xFF9EC4)); r.Tri(x - 20, y - 50, x - 22, y - 66, x - 34, y - 57, H(0xFF9EC4));
            r.Arc(x - 55, y - 36, 7, 0.4f, 2.7f, 3, Ink); r.Arc(x - 29, y - 36, 7, 0.4f, 2.7f, 3, Ink);
            r.Circle(x - 42, y - 25, 3.5f, H(0xFF7FA3));
            r.Ellipse(x - 62, y - 25, 8, 4, Blush); r.Ellipse(x - 22, y - 25, 8, 4, Blush);
            for (int i = 0; i < 3; i++)
            {
                float k = (time * 0.32f + i / 3f) % 1f;
                r.Text("z", x - 76 - k * 34 + Sin(k * 6) * 8, y - 100 - k * 80, 24 + k * 24, H(0x7A55B8, 0.85f * (1 - k)), 0.5f, true);
            }
        }

        private static void Candle(Renderer r, float x, float y, float time)
        {
            r.RoundRect(x - 8, y - 34, 16, 34, 5, H(0xFFF3DC));
            r.Glow(x, y - 44, 40 + Sin(time * 11) * 5, H(0xFFC66B, 0.6f));
            r.Ellipse(x + Sin(time * 9) * 1.2f, y - 43, 4, 7 + Sin(time * 13), H(0xFFE08A));
        }

        /// <summary>A cosy hearth with glowing embers: no flames, those mean "do not touch" in this game.</summary>
        private static void Fireplace(Renderer r, float x, float floor, float time)
        {
            r.RoundRect(x, floor - 300, 330, 300, 16, H(0xE0A08C));
            for (int j = 0; j < 7; j++)
                for (int k = 0; k < 4; k++)
                    r.RoundRect(x + 8 + k * 82 + (j % 2) * 20, floor - 292 + j * 40, 62, 32, 6, H(0xC9826F, 0.55f));
            r.Fan(x + 165, floor - 120, 108, 96, 3.14159f, 6.28318f, H(0x5A3454));
            r.Rect(x + 57, floor - 121, 216, 121, H(0x5A3454));
            r.Glow(x + 165, floor - 46, 140, H(0xFFB055, 0.48f + 0.08f * Sin(time * 2)));
            r.RoundRect(x + 82, floor - 52, 110, 20, 10, H(0x8A5A44)); r.RoundRect(x + 140, floor - 40, 112, 20, 10, H(0x9C6A50));
            for (int i = 0; i < 6; i++)
                r.Circle(x + 98 + i * 27, floor - 30, 7 + i % 3 * 2, H(i % 2 == 0 ? 0xFF9A5A : 0xFFC46B, 0.6f + 0.4f * Sin(time * 2 + i)));
            for (int i = 0; i < 4; i++)
            {
                float k = (time * 0.4f + i * 0.25f) % 1f;
                r.Circle(x + 120 + i * 30 + Sin(k * 9 + i) * 8, floor - 56 - k * 100, 2.5f, H(0xFFE7A0, 1 - k));
            }
            r.RoundRect(x - 20, floor - 322, 370, 34, 10, H(0xFFF1E6));
            uint[] hearts = { H(0xFF9CC4), H(0xFFFFFF), H(0xFFD98A) };
            for (int i = 0; i < 7; i++)
            {
                float hx = x + 40 + i * 42, hy = floor - 268 + Sin(i / 6f * 3.14159f) * 22 + Sin(time * 1.8f + i) * 2;
                r.Line(hx, hy, hx + 42 * (i < 6 ? 1 : 0), floor - 268 + Sin((i + 1) / 6f * 3.14159f) * 22, 2, H(0x8A5A44, 0.7f));
                r.Heart(hx, hy + 8, 12, hearts[i % 3]);
            }
            Candle(r, x + 30, floor - 322, time); Candle(r, x + 62, floor - 322, time + 2.1f);
            r.RoundRect(x + 220, floor - 400, 84, 78, 10, H(0xC98A5E)); r.RoundRect(x + 228, floor - 392, 68, 62, 7, H(0xBFE8FF));
            r.Heart(x + 262, floor - 362, 20, H(0xFF85AD));
        }

        private static void FishTank(Renderer r, float x, float floor, float time)
        {
            r.RoundRect(x, floor - 176, 340, 176, 18, H(0xE9B79C));
            r.RoundRect(x + 16, floor - 156, 146, 136, 12, H(0xF3CDB6)); r.RoundRect(x + 178, floor - 156, 146, 136, 12, H(0xF3CDB6));
            r.Circle(x + 146, floor - 88, 8, H(0xC98A6A)); r.Circle(x + 194, floor - 88, 8, H(0xC98A6A));
            r.RoundRectV(x + 10, floor - 396, 320, 224, 20, H(0xC9F4FF), H(0x74C4F2));
            r.RoundRect(x + 14, floor - 202, 312, 26, 10, H(0xF6DDA2));
            for (int i = 0; i < 6; i++)
            {
                float px = x + 36 + i * 54 + (i % 2) * 10, len = 50 + Hash(i + 4) * 80;
                for (int k = 0; k < 6; k++)
                {
                    float a = k / 6f, b = (k + 1) / 6f;
                    r.Line(px + Sin(time * 1.5f + i + a * 4) * 9 * a, floor - 196 - a * len, px + Sin(time * 1.5f + i + b * 4) * 9 * b, floor - 196 - b * len, 9 - k, H(i % 2 == 0 ? 0x5FCB8A : 0x86D9A0));
                }
            }
            uint[] scales = { H(0xFF9A3D), H(0xFF6FA8), H(0xFFD447), H(0xB48CFF) };
            for (int i = 0; i < 4; i++)
            {
                float a = time * (0.45f + i * 0.09f) + i * 1.9f;
                float fx = x + 170 + Sin(a) * 118, fy = floor - 350 + i * 36 + Sin(a * 2.3f) * 9, d = Cos(a) >= 0 ? 1 : -1;
                r.Tri(fx - d * 14, fy, fx - d * 36, fy - 13 + Sin(time * 9 + i) * 3, fx - d * 36, fy + 13, scales[i]);
                r.Ellipse(fx, fy, 22, 14, scales[i]);
                r.Circle(fx + d * 10, fy - 3, 5, C.White); r.Circle(fx + d * 11, fy - 3, 2.6f, Ink);
            }
            for (int i = 0; i < 5; i++)
            {
                float k = (time * 0.4f + i * 0.21f) % 1f;
                r.Ring(x + 300 - Sin(time * 3 + i) * 6, floor - 200 - k * 180, 4 + i % 3 * 2, 2, H(0xFFFFFF, 0.85f));
            }
            r.RoundRect(x + 28, floor - 378, 10, 150, 5, H(0xFFFFFF, 0.55f));
            r.RoundRect(x + 2, floor - 412, 336, 22, 9, H(0x9C94C8));
        }

        private static void HerbPots(Renderer r, float x, float y, float time)
        {
            for (int i = 0; i < 3; i++)
            {
                float px = x + i * 100 + 10;
                for (int k = 0; k < 5; k++)
                {
                    float a = -1 + k * 0.5f + Sin(time * 1.3f + i + k) * 0.06f;
                    r.Ellipse(px + Sin(a) * 26, y - 48 - Cos(a) * 16, 9, 22, a, H(k % 2 == 0 ? 0x6BC98C : 0x8ADBA4));
                }
                r.Quad(px - 26, y - 40, px + 26, y - 40, px + 19, y, px - 19, y, H(i == 1 ? 0x9AD4FF : 0xFFA58A));
                r.RoundRect(px - 30, y - 46, 60, 12, 6, H(i == 1 ? 0xB8E0FF : 0xFFBDA6));
            }
        }

        private static void WallCabinet(Renderer r, float x, float y)
        {
            r.RoundRect(x, y, 360, 320, 22, H(0xBFE9DD));
            r.RoundRect(x + 14, y + 14, 332, 292, 14, H(0xE9FBF5));
            r.Rect(x + 14, y + 154, 332, 6, H(0xA5D9CB)); r.Rect(x + 14, y + 296, 332, 6, H(0xA5D9CB));
            Jar(r, x + 66, y + 154, H(0xFFB067)); Jar(r, x + 134, y + 154, H(0xC9A0FF)); Jar(r, x + 262, y + 154, H(0xFFE066));
            Jar(r, x + 96, y + 296, H(0xFF7F9E)); Jar(r, x + 244, y + 296, H(0xA5E06A)); Jar(r, x + 310, y + 296, H(0x9AD4FF));
            r.Rect(x + 176, y + 14, 8, 292, H(0xBFE9DD));
            r.Line(x + 30, y + 110, x + 100, y + 34, 6, H(0xFFFFFF, 0.55f)); r.Line(x + 200, y + 100, x + 262, y + 32, 6, H(0xFFFFFF, 0.55f));
            r.Circle(x + 164, y + 162, 8, H(0x8FCFC0)); r.Circle(x + 196, y + 162, 8, H(0x8FCFC0));
        }

        private static void FruitBowl(Renderer r, float x, float y)
        {
            r.Circle(x - 42, y - 50, 30, H(0xFF8A5C)); r.Circle(x + 6, y - 66, 32, H(0xFF6F7F)); r.Circle(x + 50, y - 48, 28, H(0xA5E06A));
            r.Ellipse(x + 8, y - 96, 16, 8, -0.5f, H(0x6BC98C));
            r.Arc(x - 4, y - 66, 44, 3.7f, 4.6f, 13, H(0xFFD447));
            r.Fan(x, y - 44, 96, 44, 0, 3.14159f, H(0x9AD4FF));
            r.RoundRect(x - 100, y - 50, 200, 12, 6, H(0xC4E6FF));
        }

        private static void CatClock(Renderer r, float x, float y, float time)
        {
            float swing = Sin(time * 2.6f);
            uint coat = H(0x6B5C97);
            r.Line(x, y + 90, x + swing * 46, y + 200, 17, coat); r.Circle(x + swing * 46, y + 200, 11, coat);
            r.Ellipse(x, y + 40, 60, 80, coat);
            r.Circle(x, y - 56, 56, coat);
            r.Tri(x - 54, y - 70, x - 46, y - 132, x - 12, y - 106, coat); r.Tri(x + 54, y - 70, x + 46, y - 132, x + 12, y - 106, coat);
            for (int side = -1; side <= 1; side += 2)
            {
                r.Ellipse(x + side * 23, y - 62, 18, 14, C.White);
                r.Ellipse(x + side * 23 + swing * 9, y - 62, 6, 12, Ink);
                for (int k = 0; k < 2; k++) r.Line(x + side * 24, y - 36 + k * 10, x + side * 66, y - 42 + k * 18, 2.5f, H(0xFFFFFF, 0.8f));
            }
            r.Circle(x, y - 38, 6, H(0xFF9EC4));
            r.Arc(x - 8, y - 33, 8, 0.4f, 2.7f, 3, C.White); r.Arc(x + 8, y - 33, 8, 0.4f, 2.7f, 3, C.White);
            r.Tri(x, y - 4, x - 30, y - 18, x - 30, y + 10, H(0xFF85AD)); r.Tri(x, y - 4, x + 30, y - 18, x + 30, y + 10, H(0xFF85AD));
            r.Circle(x, y + 44, 40, H(0xFFF7E8));
            for (int k = 0; k < 12; k++) r.Circle(x + Cos(k * 0.5236f) * 32, y + 44 + Sin(k * 0.5236f) * 32, 2.5f, Ink);
            float minute = time * 0.3f - 1.57f, hour = time * 0.025f + 0.6f;
            r.Line(x, y + 44, x + Cos(minute) * 30, y + 44 + Sin(minute) * 30, 4, Ink);
            r.Line(x, y + 44, x + Cos(hour) * 20, y + 44 + Sin(hour) * 20, 6, Ink);
            r.Circle(x, y + 44, 5, H(0xFF6FA8));
        }

        private static void KettleCupboard(Renderer r, float x, float floor, float time)
        {
            r.RoundRect(x + 30, floor - 178, 310, 178, 18, H(0xA9E0D2));
            r.RoundRect(x + 46, floor - 158, 132, 138, 12, H(0xC9F0E6)); r.RoundRect(x + 192, floor - 158, 132, 138, 12, H(0xC9F0E6));
            r.Circle(x + 162, floor - 89, 8, H(0x6FBFAE)); r.Circle(x + 208, floor - 89, 8, H(0x6FBFAE));
            uint body = H(0x7FD6C0);
            r.Line(x + 204, floor - 238, x + 266, floor - 290, 24, body);
            r.Ellipse(x + 150, floor - 240, 80, 66, body);
            r.Rect(x + 90, floor - 202, 120, 24, body);
            r.Arc(x + 150, floor - 292, 56, 3.5f, 5.9f, 15, H(0x8A76B8));
            r.Ellipse(x + 150, floor - 302, 40, 10, H(0x8FE4D0)); r.Circle(x + 150, floor - 316, 11, H(0xFF85AD));
            r.Arc(x + 128, floor - 240, 9, 3.6f, 5.9f, 4, Ink); r.Arc(x + 172, floor - 240, 9, 3.6f, 5.9f, 4, Ink);
            r.Arc(x + 150, floor - 228, 10, 0.4f, 2.7f, 4, Ink);
            r.Ellipse(x + 108, floor - 222, 12, 7, Blush); r.Ellipse(x + 192, floor - 222, 12, 7, Blush);
            r.RoundRect(x + 262, floor - 232, 56, 54, 10, H(0xFFB0C8)); r.Ring(x + 320, floor - 206, 15, 7, H(0xFFB0C8));
            for (int i = 0; i < 7; i++)
            {
                float k = (time * 0.35f + i / 7f) % 1f;
                r.Circle(x + 272 + Sin(k * 7 + i) * 16 + k * 28, floor - 296 - k * 200, 9 + k * 30, H(0xFFFFFF, 0.6f * (1 - k)));
            }
        }

        private static void HangingPlant(Renderer r, float x, float y, float time)
        {
            r.Line(x - 36, y + 90, x, 0, 3, H(0x8A76B8, 0.8f)); r.Line(x + 36, y + 90, x, 0, 3, H(0x8A76B8, 0.8f));
            for (int v = -2; v <= 2; v++)
            {
                float len = 90 + Hash(v + 9) * 120;
                for (int k = 1; k <= 7; k++)
                {
                    float t = k / 7f, px = x + v * 18 + v * 14 * t + Sin(time * 1.2f + v + t * 3) * 9 * t, py = y + 96 + len * t;
                    r.Ellipse(px + (k % 2 == 0 ? 9 : -9), py, 11, 7, k % 2 == 0 ? 0.6f : -0.6f, H(k % 2 == 0 ? 0x6BC98C : 0x86D9A0));
                }
            }
            r.Fan(x, y + 90, 46, 46, 0, 3.14159f, H(0xFFA58A));
            r.RoundRect(x - 50, y + 82, 100, 16, 7, H(0xFFBDA6));
        }

        /// <summary>Bottles in a little wire basket hanging from a nail.</summary>
        private static void Bottles(Renderer r, float x, float y)
        {
            r.Line(x + 10, y, x + 135, y - 170, 3, H(0x8FA8D8)); r.Line(x + 260, y, x + 135, y - 170, 3, H(0x8FA8D8));
            r.Circle(x + 135, y - 170, 8, H(0x8FA8D8));
            uint[] c = { H(0xFF9CC4), H(0xFFE08A), H(0xA5E6C4), H(0xC9A0FF) };
            for (int i = 0; i < 4; i++)
            {
                float px = x + 30 + i * 56, h = 58 + (i % 3) * 18;
                r.RoundRect(px, y - h, 40, h, 13, c[i]);
                r.Rect(px + 12, y - h - 13, 16, 15, H(0xFFFFFF)); r.RoundRect(px + 6, y - h - 20, 28, 9, 4, c[(i + 2) % 4]);
                r.RoundRect(px + 7, y - h + 12, 8, h - 26, 4, H(0xFFFFFF, 0.6f));
                r.Circle(px + 20, y - h * 0.4f, 9, H(0xFFFFFF, 0.85f));
            }
            r.Fan(x + 135, y - 8, 130, 30, 0, 3.14159f, H(0xB9CDEB, 0.75f));
            r.RoundRect(x, y - 12, 270, 6, 3, H(0x8FA8D8));
        }

        private static void Duck(Renderer r, float x, float y, float s)
        {
            uint body = H(0xFFF0B0); // paler than anything you can collect
            r.Ellipse(x, y, 17 * s, 12 * s, body);
            r.Circle(x + 10 * s, y - 13 * s, 10 * s, body);
            r.Tri(x + 18 * s, y - 16 * s, x + 30 * s, y - 11 * s, x + 18 * s, y - 8 * s, H(0xFFB36B));
            r.Circle(x + 13 * s, y - 15 * s, 2.4f * s, Ink);
        }

        private static void ShowerCurtain(Renderer r, float x, float y, float floor, float time)
        {
            r.Line(x - 20, y, x + 340, y, 9, H(0x9FB8E0));
            float bottom = floor - 70;
            for (int i = 0; i < 10; i++)
            {
                float px = x + i * 30, sway = Sin(time * 0.9f + i * 0.7f) * 7;
                uint c = H(i % 2 == 0 ? 0xFFD3E6 : 0xFFE4F0);
                r.Quad(px, y + 12, px + 31, y + 12, px + 31 + sway, bottom, px + sway, bottom, c);
                r.Fan(px + 15.5f + sway, bottom, 16, 13, 0, 3.14159f, c);
                r.Ring(px + 15, y + 6, 9, 3, H(0x8FA8D8));
            }
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 3 + row % 2; col++)
                    Duck(r, x + 42 + col * 90 - (row % 2) * 16 + Sin(time * 0.9f + col) * 4, y + 90 + row * 130, 1.15f);
        }

        private static void Bathtub(Renderer r, float x, float floor, float time)
        {
            r.Ellipse(x + 62, floor - 14, 20, 16, H(0xFFD98A)); r.Ellipse(x + 298, floor - 14, 20, 16, H(0xFFD98A));
            for (int i = 0; i < 11; i++)
                r.Circle(x + 40 + i * 28, floor - 172 - Hash(i) * 26 + Sin(time * 1.6f + i) * 4, 24 + Hash(i + 3) * 16, H(0xFFFFFF, 0.95f));
            Duck(r, x + 240 + Sin(time * 0.8f) * 22, floor - 204 + Sin(time * 2) * 4, 1.6f);
            r.RoundRect(x, floor - 164, 360, 26, 13, H(0xF4F8FF));
            r.RoundRectV(x + 14, floor - 148, 332, 130, 62, H(0xFFFFFF), H(0xC9D8F4));
            r.Line(x + 40, floor - 118, x + 70, floor - 60, 8, H(0xFFFFFF, 0.9f));
        }

        private static void PortholeWindow(Renderer r, float x, float y, float time)
        {
            r.Circle(x, y, 132, H(0x8FA8D8)); r.Circle(x, y, 112, H(0x74C4F2));
            r.Glow(x - 30, y - 40, 100, H(0xFFFFFF, 0.55f));
            for (int i = 0; i < 3; i++)
            {
                float a = time * (0.5f + i * 0.12f) + i * 2.4f, fx = x + Sin(a) * 66, fy = y - 46 + i * 44, d = Cos(a) >= 0 ? 1 : -1;
                uint c = H(i == 0 ? 0xFF9A3D : i == 1 ? 0xFF6FA8 : 0xFFD447);
                r.Tri(fx - d * 10, fy, fx - d * 28, fy - 11, fx - d * 28, fy + 11, c);
                r.Ellipse(fx, fy, 17, 11, c);
                r.Circle(fx + d * 8, fy - 2, 3.5f, C.White); r.Circle(fx + d * 9, fy - 2, 2, Ink);
            }
            for (int i = 0; i < 8; i++) r.Circle(x + Cos(i * 0.785f) * 122, y + Sin(i * 0.785f) * 122, 6, H(0xE8F0FF));
        }

        private static void MetalRack(Renderer r, float x, float drop, float floor)
        {
            uint steel = H(0x7566A8);
            r.Rect(x, 400 + drop, 14, floor - 400 - drop, steel); r.Rect(x + 366, 400 + drop, 14, floor - 400 - drop, steel);
            for (int s = 0; s < 3; s++)
            {
                float sy = 520 + s * 140 + drop;
                r.Rect(x + 14, sy, 352, 8, steel);
                r.RoundRect(x + 40, sy - 90, 110, 90, 12, H(0xFFB86B)); r.RoundRect(x + 184, sy - 68, 150, 68, 12, H(0x86C9F0));
                r.Rect(x + 85, sy - 90, 20, 28, H(0xFFF2CC)); r.Rect(x + 244, sy - 68, 30, 18, H(0xFFF2CC));
            }
        }

        private static void Bicycle(Renderer r, float x, float y, float time)
        {
            uint tyre = H(0x5A4A7E), frame = H(0xFF7FA8);
            r.Rect(x - 90, y - 140, 14, 44, H(0x6E5C97)); r.Rect(x + 90, y - 140, 14, 44, H(0x6E5C97));
            for (int side = -1; side <= 1; side += 2)
            {
                float wx = x + side * 120;
                r.Ring(wx, y + 40, 84, 14, tyre);
                for (int k = 0; k < 8; k++)
                {
                    float a = k * 0.785f + Sin(time * 0.5f) * 0.2f;
                    r.Line(wx, y + 40, wx + Cos(a) * 68, y + 40 + Sin(a) * 68, 2.5f, H(0xFFFFFF, 0.7f));
                }
                r.Circle(wx, y + 40, 11, frame);
            }
            r.Line(x - 120, y + 40, x - 20, y + 50, 12, frame); r.Line(x - 20, y + 50, x - 52, y - 40, 12, frame);
            r.Line(x - 120, y + 40, x - 52, y - 40, 12, frame); r.Line(x - 52, y - 40, x + 78, y - 34, 12, frame);
            r.Line(x - 20, y + 50, x + 78, y - 34, 12, frame); r.Line(x + 120, y + 40, x + 66, y - 74, 12, frame);
            r.Line(x + 66, y - 74, x + 108, y - 84, 10, H(0x5A4A7E));
            r.RoundRect(x - 80, y - 58, 56, 18, 9, H(0x5A4A7E));
            r.Quad(x + 72, y - 70, x + 150, y - 70, x + 138, y - 22, x + 86, y - 22, H(0xE8C39A));
            r.Circle(x + 100, y - 78, 13, H(0xFFE066)); r.Circle(x + 120, y - 82, 14, H(0xFF9AAE)); r.Circle(x + 137, y - 76, 11, H(0xC9A0FF));
        }

        private static void HangingLamp(Renderer r, float x, float y, float time)
        {
            float lx = x + Sin(time * 1.1f) * 46;
            r.Line(x, 0, lx, y, 4, H(0x5A4A7E));
            r.Glow(lx, y + 48, 120, H(0xFFF2B0, 0.6f));
            r.Quad(lx - 26, y - 6, lx + 26, y - 6, lx + 58, y + 46, lx - 58, y + 46, H(0x7FD6C0));
            r.RoundRect(lx - 16, y - 18, 32, 18, 7, H(0x5A4A7E));
            r.Ellipse(lx, y + 46, 24, 12, H(0xFFF7C8));
        }

        private static void PaintCans(Renderer r, float x, float floor)
        {
            uint[] c = { H(0xFF9AAE), H(0x9AD4FF), H(0xFFE08A) };
            for (int i = 0; i < 3; i++)
            {
                float px = x + (i == 2 ? 46 : i * 92), py = i == 2 ? floor - 96 : floor;
                r.RoundRect(px, py - 94, 82, 94, 9, H(0xC9C2E4));
                r.Rect(px, py - 66, 82, 40, c[i]);
                r.RoundRect(px - 3, py - 100, 88, 14, 6, H(0xE6E0FF));
                r.Ellipse(px + 20, py - 84, 9, 16, c[i]);
            }
        }

        private static void NeonSign(Renderer r, float x, float y, float time)
        {
            float on = Sin(time * 2.1f) > -0.93f ? 1 : 0.35f; // a tired tube that blinks now and then
            r.RoundRect(x, y, 330, 170, 30, H(0x3B2A6E));
            r.Glow(x + 165, y + 80, 230, H(0xFF6FD0, 0.4f * on));
            r.Text("TURBO", x + 180, y + 16, 76, H(0xFFB6EC, on), 0.5f, true);
            r.Text("CAR  WASH", x + 180, y + 102, 36, H(0x9FF4FF, on), 0.5f, true);
            r.Tri(x + 26, y + 92, x + 62, y + 24, x + 52, y + 84, H(0xFFE066, on)); r.Tri(x + 46, y + 72, x + 74, y + 70, x + 34, y + 144, H(0xFFE066, on));
        }

        /// <summary>Post, tie beam and braces: what makes the attic look like it has a roof.</summary>
        private static void RoofFrame(Renderer r, float x, float drop)
        {
            uint beam = H(0x4A3180), lit = H(0x6B4FA8);
            float post = x + 420, tie = 150 + drop;
            r.Line(post, tie + 200, post - 200, tie, 26, beam); r.Line(post, tie + 200, post + 200, tie, 26, beam);
            r.Rect(post - 22, 0, 44, 1080, beam); r.Rect(post - 22, 0, 6, 1080, lit);
            r.Rect(post - PropSpacing, tie - 17, PropSpacing, 34, beam); r.Rect(post - PropSpacing, tie - 17, PropSpacing, 6, lit);
        }

        private static void RockingHorse(Renderer r, float x, float floor, float time)
        {
            float a = Sin(time * 1.6f) * 0.11f, c = Cos(a), s = Sin(a);
            Func<float, float, float> px = delegate(float u, float v) { return x + u * c - (v + 40) * s; };
            Func<float, float, float> py = delegate(float u, float v) { return floor - 40 + u * s + (v + 40) * c; };
            uint wood = H(0xD99A6C), coat = H(0xF2E4FF), mane = H(0xFF9CC4);
            for (int i = 0; i < 10; i++)
            {
                float u0 = -150 + i * 30, u1 = u0 + 30;
                r.Line(px(u0, 26 - u0 * u0 / 520), py(u0, 26 - u0 * u0 / 520), px(u1, 26 - u1 * u1 / 520), py(u1, 26 - u1 * u1 / 520), 15, wood);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                r.Line(px(i * 56, -76), py(i * 56, -76), px(i * 86, 8), py(i * 86, 8), 18, coat);
                r.Line(px(i * 30, -76), py(i * 30, -76), px(i * 34, 22), py(i * 34, 22), 18, coat);
            }
            r.Ellipse(px(0, -96), py(0, -96), 86, 42, a, coat);
            r.Line(px(58, -106), py(58, -106), px(96, -186), py(96, -186), 40, coat);
            r.Ellipse(px(112, -196), py(112, -196), 42, 27, a + 0.45f, coat);
            r.Tri(px(84, -214), py(84, -214), px(92, -248), py(92, -248), px(108, -216), py(108, -216), coat);
            for (int i = 0; i < 5; i++) r.Circle(px(52 + i * 9, -126 - i * 19), py(52 + i * 9, -126 - i * 19), 15, mane);
            r.Line(px(-80, -106), py(-80, -106), px(-126, -54), py(-126, -54), 24, mane);
            r.RoundRect(px(-20, -140), py(-20, -140), 56, 24, 10, H(0x9AD4FF));
            r.Circle(px(118, -200), py(118, -200), 5, Ink);
        }

        private static void Lanterns(Renderer r, float x, float drop, float time)
        {
            uint[] c = { H(0xFF8FB8), H(0xFFD36E), H(0x8CD8FF) };
            for (int i = 0; i < 3; i++)
            {
                float px = x + i * 120 + Sin(time * 0.9f + i * 2) * 12, py = 300 + drop + (i % 2) * 130;
                r.Line(x + i * 120, 150 + drop, px, py - 52, 2, H(0xD9C8FF, 0.7f));
                r.Glow(px, py, 130, C.Alpha(c[i], 0.45f));
                r.Ellipse(px, py, 46, 54, c[i]);
                for (int k = -1; k <= 1; k++) r.Ellipse(px + k * 20, py, 3, 50 - Math.Abs(k) * 6, H(0xFFFFFF, 0.45f));
                r.RoundRect(px - 24, py - 62, 48, 14, 5, H(0x6B4A8E)); r.RoundRect(px - 24, py + 48, 48, 14, 5, H(0x6B4A8E));
                r.Line(px, py + 62, px + Sin(time * 2 + i) * 6, py + 96, 4, c[i]);
            }
        }

        private static void GrandfatherClock(Renderer r, float x, float floor, float time)
        {
            uint wood = H(0x9A5C78), trim = H(0xC07C90);
            r.RoundRect(x - 70, floor - 390, 140, 390, 20, wood);
            r.Fan(x, floor - 388, 80, 46, 3.14159f, 6.28318f, trim);
            r.Circle(x, floor - 314, 52, H(0xFFF3DC));
            for (int k = 0; k < 12; k++) r.Circle(x + Cos(k * 0.5236f) * 42, floor - 314 + Sin(k * 0.5236f) * 42, 3, Ink);
            r.Line(x, floor - 314, x + Cos(time * 0.2f) * 36, floor - 314 + Sin(time * 0.2f) * 36, 4, Ink);
            r.Line(x, floor - 314, x - 18, floor - 330, 6, Ink);
            r.RoundRect(x - 44, floor - 240, 88, 184, 34, H(0x3B2250));
            float swing = Sin(time * 2.2f) * 0.3f, bx = x + Sin(swing) * 136, by = floor - 240 + Cos(swing) * 136;
            r.Line(x, floor - 236, bx, by, 5, H(0xE8B64A));
            r.Glow(bx, by, 36, H(0xFFD447, 0.45f));
            r.Circle(bx, by, 19, H(0xFFD447)); r.Circle(bx - 6, by - 6, 5, H(0xFFF3B0));
            r.RoundRect(x - 82, floor - 34, 164, 34, 9, trim);
        }

        // ------------------------------------------------------------ on top of the level
        /// <summary>The soft shadow a piece of furniture casts on the wall behind it.</summary>
        public static void Shadow(Renderer r, Block b, float left, float right)
        {
            if (b.Style == Style.Floor || b.GateId != 0 || b.Open || b.Right < left - 40 || b.X > right) return;
            r.RoundRect(b.X + 16, b.Y + 20, b.W, b.H, 18, H(0x2B1B4A, 0.13f));
        }

        /// <summary>Rugs and mats folded over the edge of the floor, only where it is one unbroken stretch.</summary>
        private static void Rugs(Renderer r, Block b, Theme theme, float left, float right)
        {
            const float gap = 1450, width = 440;
            for (int k = (int)Math.Floor((left - width - 500) / gap); k * gap + 500 < right; k++)
            {
                float x = k * gap + 500;
                if (x < b.X + 30 || x + width > b.Right - 30 || b.Slippery || x + width < left) continue;
                uint main, edge, mark;
                switch (theme)
                {
                    case Theme.Living: main = H(0xFF8FAE); edge = H(0xFFE3EC); mark = H(0xFFD447); break;
                    case Theme.Kitchen: main = H(0x8EDCC8); edge = H(0xFFFFFF); mark = H(0xFF9FB6); break;
                    case Theme.Bathroom: main = H(0xFFB6D5); edge = H(0xFFE9F4); mark = H(0xFFFFFF); break;
                    case Theme.Garage: main = H(0x6E5C97); edge = H(0xFFD447); mark = H(0xC9BDEB); break;
                    default: main = H(0x6B3FA8); edge = H(0xFFD98A); mark = H(0xFF9CC4); break;
                }
                for (float fy = 24; fy < 92; fy += 11)
                {
                    r.Line(x - 18, fy, x, fy, 4, edge); r.Line(x + width, fy, x + width + 18, fy, 4, edge);
                }
                r.Rect(x + 4, -2, width - 8, 20, main);
                r.RoundRect(x, 14, width, 86, 12, edge);
                r.RoundRect(x + 10, 23, width - 20, 68, 9, main);
                r.Rect(x + 4, 6, width - 8, 4, H(0xFFFFFF, 0.55f));
                for (int i = 0; i < 6; i++)
                {
                    float px = x + 50 + i * 68;
                    if (theme == Theme.Living || theme == Theme.Attic)
                    {
                        r.Quad(px - 20, 57, px, 35, px + 20, 57, px, 79, mark); r.Circle(px, 57, 7, main);
                    }
                    else if (theme == Theme.Kitchen) r.Heart(px, 56, 16, mark);
                    else if (theme == Theme.Bathroom) Duck(r, px - 4, 65, 0.85f);
                    else r.Quad(px - 26, 32, px, 32, px + 26, 82, px, 82, mark);
                }
            }
        }

        /// <summary>The wall of goo a grime blob holds up. It sags into the floor once the blob is gone.</summary>
        private static void GooWall(Renderer r, Block b, float time)
        {
            float open = b.OpenAnim;
            if (open >= 1) return;
            float x = b.X + b.W / 2, top = b.Y + open * b.H;
            uint rim = H(0x3D1A66), body = H(0x9B5CD8), light = H(0xC794F5);
            for (int pass = 0; pass < 2; pass++)
                for (float y = top; y < 0; y += 30)
                {
                    float w = b.W * 0.48f + Sin(y * 0.031f + time * 2.2f) * 5 + Sin(y * 0.071f - time * 3) * 3 + open * 22;
                    float cx = x + Sin(y * 0.018f + time * 1.4f) * 6;
                    if (pass == 0) r.Circle(cx, y, w + 6, rim); else r.Circle(cx, y, w, body);
                }
            // gloss down one side, bubbles rising inside
            for (float y = top + 20; y < -40; y += 46)
                r.Line(x - 17 + Sin(y * 0.018f + time * 1.4f) * 6, y, x - 17 + Sin((y + 26) * 0.018f + time * 1.4f) * 6, y + 26, 7, C.Alpha(C.White, 0.4f));
            for (int i = 0; i < 9; i++)
            {
                float k = (time * (0.09f + Hash(i) * 0.08f) + Hash(i + 17)) % 1f;
                float y = -k * 1100;
                if (y < top) continue;
                r.Ring(x + Sin(time * 2 + i * 3) * 14, y, 5 + Hash(i + 3) * 8, 2.5f, H(0xE8CCFF, 0.85f));
            }
            // drips sliding down its edges
            for (int i = 0; i < 8; i++)
            {
                float k = (time * (0.16f + Hash(i + 40) * 0.12f) + Hash(i + 50)) % 1f;
                float y = -960 + k * 930, side = i % 2 == 0 ? -1 : 1;
                if (y < top) continue;
                float dx = x + side * (b.W * 0.55f);
                r.Line(dx - side * 4, y - 34, dx, y, 9, rim); r.Circle(dx, y, 10, rim);
                r.Line(dx - side * 4, y - 34, dx, y, 5, body); r.Circle(dx, y, 7, body); r.Circle(dx - 2, y - 2, 2.5f, C.White);
            }
            // sleepy eyes that blink in the slime
            for (int i = 0; i < 3; i++)
            {
                float y = -250 - i * 260 + Sin(time * 1.3f + i * 2) * 12;
                if (y < top + 20) continue;
                float cx = x + Sin(y * 0.018f + time * 1.4f) * 6;
                bool blink = (time + i * 1.3f) % 3.1f < 0.14f;
                for (int side = -1; side <= 1; side += 2)
                {
                    if (blink) { r.Line(cx + side * 11 - 7, y, cx + side * 11 + 7, y, 3, rim); continue; }
                    r.Circle(cx + side * 11, y, 9, rim); r.Circle(cx + side * 11, y, 7, C.White); r.Circle(cx + side * 10, y + 1, 3.5f, Ink);
                }
                r.Arc(cx, y + 14, 6, 0.5f, 2.6f, 3, rim);
            }
            r.Ellipse(x, -5, 58 + open * 50, 11, rim);
            r.Ellipse(x, -6, 52 + open * 48, 7, body);
            r.Ellipse(x - 20, -8, 14, 3, light);
        }

        /// <summary>The bonus chest: shut behind its number lock, then open with the treasure waiting to be picked up.</summary>
        private static void Chest(Renderer r, float x, float y, bool open, float time)
        {
            if (open)
            {
                for (int i = 0; i < 9; i++)
                {
                    float a = 3.35f + i * 0.34f + Sin(time * 1.5f) * 0.08f;
                    r.Tri(x, y - 56, x + Cos(a - 0.08f) * 190, y - 56 + Sin(a - 0.08f) * 190, x + Cos(a + 0.08f) * 190, y - 56 + Sin(a + 0.08f) * 190, H(0xFFF3A0, 0.32f));
                }
                r.RoundRect(x - 54, y - 112, 108, 36, 15, Ink); r.RoundRectV(x - 50, y - 108, 100, 28, 12, H(0xFFC57A), H(0xC9793A));
                r.Rect(x - 38, y - 108, 9, 28, H(0xFFD447)); r.Rect(x + 29, y - 108, 9, 28, H(0xFFD447));
            }
            r.Glow(x, y - 50, open ? 140 : 100, H(0xFFE066, open ? 0.75f : 0.25f));
            r.RoundRect(x - 54, y - 58, 108, 58, 10, Ink); r.RoundRectV(x - 50, y - 54, 100, 52, 8, H(0xF6B36B), H(0xB5702F));
            if (open)
            {
                for (int i = 0; i < 9; i++)
                {
                    float cx = x - 40 + i * 10, cy = y - 58 - (i % 3) * 7 - (4 - Math.Abs(i - 4)) * 3;
                    r.Circle(cx, cy, 13, H(0xC98A12)); r.Orb(cx, cy, 11, H(0xFFF7B0), H(0xF2B21E));
                }
                r.Quad(x - 24, y - 76, x - 12, y - 92, x, y - 76, x - 12, y - 64, H(0xFF5C8A));
                r.Quad(x + 12, y - 78, x + 22, y - 90, x + 34, y - 78, x + 22, y - 66, H(0x5CD6FF));
                for (int i = 0; i < 4; i++)
                    r.Sparkle(x - 48 + i * 32, y - 96 - (i % 2) * 22, 5 + 9 * Math.Abs(Sin(time * 3 + i * 1.7f)), C.White);
                float ay = y - 176 + Sin(time * 6) * 7; // take me
                r.Tri(x - 20, ay - 4, x + 20, ay - 4, x, ay + 28, Ink);
                r.Tri(x - 13, ay, x + 13, ay, x, ay + 21, H(0xFFE066));
            }
            else
            {
                r.Fan(x, y - 54, 56, 38, 3.14159f, 6.28318f, Ink); r.Fan(x, y - 56, 50, 32, 3.14159f, 6.28318f, H(0xFFC57A));
                r.RoundRect(x - 15, y - 60, 30, 28, 7, Ink); r.RoundRect(x - 12, y - 57, 24, 22, 5, H(0xFFD447));
                r.Text("?", x, y - 62, 27, Ink, 0.5f, true);
            }
            r.Rect(x - 38, y - 54, 9, 52, H(0xFFD447)); r.Rect(x + 29, y - 54, 9, 52, H(0xFFD447));
        }
    }
}
