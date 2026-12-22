// Draws the running level: world, then the heads-up display.
using System;

namespace RoombaGame
{
    internal static class Hud
    {
        private static float Sin(float v) { return (float)Math.Sin(v); }
        public static bool PadConnected;

        public static RoombaLook Look(Session s, float time)
        {
            var k = new RoombaLook();
            k.Tier = s.Ab.Tier; k.Facing = s.P.Facing; k.Time = time; k.Travel = s.Travel;
            k.Squash = s.Squash; k.Stretch = s.Stretch; k.Speed = s.P.VX;
            k.BinFill = s.Bin / (float)s.Ab.BinCapacity;
            k.Flames = !s.P.Grounded && s.P.Jumps >= 2 && s.P.VY < 100;
            k.Hovering = s.Ab.Hover && !s.P.Grounded && s.P.VY > 60 && s.P.VY < 100;
            k.Mood = (s.Scene == SceneKind.Loss && s.SceneLine >= 1) || s.Scene == SceneKind.Lonely ? Mood.Sad : s.DeadTimer > 0 ? Mood.Dead : s.Invuln > 0.9f ? Mood.Hurt : s.Complete ? Mood.Excited
                : s.Happy > 0.6f ? Mood.Excited : s.Happy > 0 ? Mood.Happy : s.Shooting > 0 || s.Turbo ? Mood.Determined : Mood.Normal;
            return k;
        }

        public static void World(Renderer r, Session s, float time)
        {
            var level = s.Level;
            float shakeX = s.Shake > 0 ? Sin(time * 90) * s.Shake : 0, shakeY = s.Shake > 0 ? Sin(time * 71) * s.Shake * 0.6f : 0;
            Art.Background(r, level.Theme, s.CamX, s.CamY, time, s.CleanPercent / 100f);
            r.SetCamera(s.CamX + shakeX, s.CamY + shakeY, 1);
            float left = s.CamX - 40, right = s.CamX + r.ViewW + 40;

            foreach (var h in level.Hazards)
                if (h.Kind != HazardKind.Fire && h.Kind != HazardKind.Cola && h.X < right && h.X + h.W > left) Art.HazardArt(r, h, s.Time, time);
            foreach (var u in level.Updrafts) if (u.X < right && u.X + u.W > left) Art.VentArt(r, u, time);
            foreach (var b in level.Blocks) Art.Shadow(r, b, left, right); // furniture stands out from the wall
            foreach (var m in level.Movers) Art.Shadow(r, m.Block, left, right);
            foreach (var b in level.Blocks) Art.BlockArt(r, b, level.Theme, time, left, right);
            foreach (var h in level.Hazards) // a spill lies on top of the floorboards, under the raft
                if (h.Kind == HazardKind.Cola && h.X - 120 < right && h.X + h.W + 80 > left) Art.HazardArt(r, h, s.Time, time);
            foreach (var m in level.Movers) Art.BlockArt(r, m.Block, level.Theme, time, left, right);
            foreach (var h in level.Hazards)
                if (h.Kind == HazardKind.Fire && h.X < right && h.X + h.W > left) Art.HazardArt(r, h, s.Time, time);

            foreach (var it in level.Items)
                if (it.X > left - 200 && it.X < right + 200) Art.ItemArt(r, it, s, time);
            foreach (var pz in level.Puzzles)
                if (pz.DisplayX > left - 400 && pz.DisplayX < right + 400) Art.PuzzleBoard(r, pz, time);
            foreach (var d in level.Dirt)
                if (!d.Cleaned && d.X > left - 100 && d.X < right + 100) Art.DirtArt(r, d, time);
            if (s.Remaining <= 8) // point out the last few, even when they are on screen
                foreach (var d in level.Dirt)
                {
                    if (d.Cleaned || d.X < left || d.X > right) continue;
                    float top = d.Y - 80 + Sin(time * 6 + d.Seed) * 8;
                    r.Tri(d.X - 17, top - 3, d.X + 17, top - 3, d.X, top + 25, Art.Ink);
                    r.Tri(d.X - 11, top, d.X + 11, top, d.X, top + 19, C.Hex(0xFF5CA8));
                }
            foreach (var e in level.Enemies)
                if (e.Alive && e.X > left - 100 && e.X < right + 100) Art.Pest(r, e, time, s.P.X);
            if (s.Boss != null) Art.BossArt(r, s.Boss, s.P.X, time);

            if (s.HasCage) Art.Cage(r, Session.CageX, time, s.Scene == SceneKind.Return);
            if (s.HasToaster) Art.Toaster(r, Session.ToasterX, time, s.MetPip && s.HasPip);
            // the hero
            if (s.DeadTimer <= 0)
            {
                bool flicker = s.Invuln > 0 && ((int)(time * 16) & 1) == 0;
                r.Ellipse(s.P.X, s.P.Grounded ? s.P.Y : Math.Max(s.P.Y, 0), s.P.Grounded ? 52 : 34, 7, C.Hex(0x2B1B4A, 0.25f));
                if (s.TurboGlow > 0)
                {
                    float reach = s.Ab.Suction * 2.2f;
                    for (int i = 0; i < 3; i++)
                    {
                        float k = 1 - (time * 1.8f + i / 3f) % 1f;
                        r.Ring(s.P.X, s.P.Y - 22, 30 + k * reach, 4, C.Hex(0x9FEFFF, 0.55f * s.TurboGlow * (1 - k)));
                    }
                }
                if (!flicker) Art.Roomba(r, s.P.X, s.P.Y, 1, Look(s, time));
                if (s.WebTimer > 0)
                    for (int i = 0; i < 5; i++) r.Line(s.P.X - 50 + i * 22, s.P.Y - 50, s.P.X - 30 + i * 18, s.P.Y, 3, C.Hex(0xFFFFFF, 0.85f));
            }

            if (s.HasPip) Art.Pip(r, s.PipX, s.PipY, time, s.Scene == SceneKind.Loss && s.SceneLine >= 1, s.P.Facing);
            if (s.Scene == SceneKind.Loss && s.SceneLine >= 1 && s.SceneLine <= 3)
                Art.StealingHose(r, s.P.X + 260, s.P.Y - 330, time, s.SceneLine == 1 ? Math.Min(1, s.LineTime * 2) : s.SceneLine == 2 ? 1 : Math.Max(0, 1 - s.LineTime));
            foreach (var shot in s.Shots) Art.ShotArt(r, shot, time);
            foreach (var p in s.Particles) Art.ParticleArt(r, p);
            foreach (var t in s.Texts)
                r.Fancy(t.Text, t.X, t.Y, t.Size, C.Alpha(C.White, Math.Min(1, t.Life * 2)), C.Alpha(t.Color, Math.Min(1, t.Life * 2)), C.Alpha(Art.Ink, Math.Min(1, t.Life * 2)), 0.5f);

            r.ResetCamera();
            Art.Vignette(r, level.Theme);
            r.SetCamera(s.CamX + shakeX, s.CamY + shakeY, 1);
            if (s.Near != null && s.DeadTimer <= 0 && s.Scene == SceneKind.None) Prompt(r, s, time);
            r.ResetCamera();
        }

        private static string PromptText(Session s, Item it)
        {
            switch (it.Kind)
            {
                case ItemKind.Dock: return "Empty bin & recharge";
                case ItemKind.Switch: return "Pull switch";
                case ItemKind.Key: return "Pick up key";
                case ItemKind.Lock: return s.Keys.Contains(it.Id) ? "Unlock" : "Locked";
                case ItemKind.Sock: return "Pick up sock";
                case ItemKind.Battery: return "Pick up battery";
                case ItemKind.Chest: return s.Level.Puzzles[it.Id].Solved ? "Pick up treasure" : "Look";
                case ItemKind.Upgrade: return s.Level.Number >= Levels.Count ? "Claim trophy" : "Take upgrade";
                case ItemKind.Number: return it.Used ? "Take back " + it.Value : "Add " + it.Value;
                default: return "Look";
            }
        }

        private static void Prompt(Renderer r, Session s, float time)
        {
            string text = PromptText(s, s.Near);
            float w = r.TextWidth(text, 30, false) + 190;
            float x = s.P.X, y = s.P.Y - 165 + Sin(time * 5) * 4;
            r.RoundRect(x - w / 2 - 4, y - 4, w + 8, 58, 29, Art.Ink);
            r.RoundRectV(x - w / 2, y, w, 50, 25, C.White, C.Hex(0xFFE9F4));
            r.RoundRectV(x - w / 2 + 7, y + 7, 112, 36, 18, C.Hex(0xFFB6D9), C.Hex(0xFF6FAE));
            r.Text(PadConnected ? "X" : "ENTER", x - w / 2 + 63, y + 8, 27, C.White, 0.5f, false);
            r.Text(text, x - w / 2 + 134, y + 6, 30, Art.Ink, 0, false);
        }

        private static void Panel(Renderer r, float x, float y, float w, float h)
        {
            r.RoundRect(x - 4, y - 4, w + 8, h + 8, 26, C.Hex(0x43305F, 0.9f));
            r.RoundRectV(x, y, w, h, 22, C.Hex(0xFFFFFF, 0.94f), C.Hex(0xF1E6FF, 0.94f));
        }

        public static void Overlay(Renderer r, Session s, int runTotal, float time)
        {
            r.ResetCamera();
            float w = r.ViewW;
            var ink = Art.Ink;
            if (s.Scene != SceneKind.None)
            {
                if (s.Scene == SceneKind.Loss && s.SceneLine >= 1 && s.SceneLine <= 3) r.Rect(0, 0, w, 1080, C.Hex(0x6B0F4A, 0.18f + 0.12f * Sin(time * 8)));
                if ((s.Scene == SceneKind.Loss && s.SceneLine >= 4) || s.Scene == SceneKind.Lonely) r.Rect(0, 0, w, 1080, C.Hex(0x14204A, 0.4f));
                Art.Dialogue(r, s.CurrentLine[0], s.CurrentLine[1], time, s.LineTime);
                return;
            }

            // battery and dust bin
            Panel(r, 24, 22, 430, 138);
            r.Text("BATTERY", 46, 36, 24, ink);
            float cw = 250f / s.Ab.MaxBattery;
            for (int i = 0; i < s.Ab.MaxBattery; i++)
            {
                bool full = i < s.Battery;
                uint top = !full ? C.Hex(0xD9D0EC) : s.Battery <= 2 ? C.Hex(0xFF9AA8) : C.Hex(0xB6FFCB);
                uint bottom = !full ? C.Hex(0xC2B8DA) : s.Battery <= 2 ? C.Hex(0xE8456A) : C.Hex(0x2FC46E);
                r.RoundRectV(176 + i * cw, 38, cw - 5, 30, 8, top, bottom);
            }
            r.Text("DUST BIN", 46, 96, 24, ink);
            float fill = Math.Min(1, s.Bin / (float)s.Ab.BinCapacity);
            r.RoundRect(176, 96, 250, 32, 16, C.Hex(0xD9D0EC));
            if (fill > 0.01f)
                r.RoundRectV(176, 96, Math.Max(32, 250 * fill), 32, 16, fill >= 1 ? C.Hex(0xFFB0B8) : C.Hex(0xE3C8FF), fill >= 1 ? C.Hex(0xE8456A) : C.Hex(0x8C5FE0));
            string binText = fill >= 1 ? "FULL!" : s.Bin + " / " + s.Ab.BinCapacity;
            r.Shadow(binText, 301, 96, 26, C.White, 0.5f, false);

            // cleanliness
            float cx = w / 2;
            Panel(r, cx - 330, 22, 660, 112);
            // near a number puzzle the sum takes the title's place, so it never covers a shelf in the room
            var pz = s.ActivePuzzle();
            if (pz == null) r.Text("LEVEL " + s.Level.Number + "  -  " + s.Level.Name, cx, 30, 30, ink, 0.5f, false);
            else r.Text((pz.GateId == 0 ? "BONUS CHEST:  " : "NUMBER LOCK:  ") + pz.Equation(), cx, 29, 32, pz.Flash > 0 ? C.Red : C.Hex(0x7A3FD0), 0.5f, false);
            float pct = s.CleanPercent / 100f;
            r.RoundRect(cx - 300, 76, 600, 40, 20, C.Hex(0xD9D0EC));
            r.RoundRectV(cx - 300, 76, Math.Max(40, 600 * pct), 40, 20, C.Hex(0xBFF6FF), pct >= 1 ? C.Hex(0x2FC46E) : C.Hex(0x35A8F0));
            r.Shadow(s.Remaining == 0 ? "SPOTLESS!" : "CLEAN " + s.CleanPercent + "%   (" + s.Remaining + " left)", cx, 78, 30, C.White, 0.5f, false);
            if (pct >= 1) for (int i = 0; i < 4; i++) r.Sparkle(cx - 270 + i * 180, 96, 14 + Sin(time * 6 + i) * 6, C.Hex(0xFFF7B0));

            // score
            Panel(r, w - 404, 22, 380, 138);
            r.Text("SCORE", w - 382, 34, 24, ink);
            r.Text((runTotal + s.Score).ToString("N0"), w - 46, 28, 46, C.Hex(0x7A3FD0), 1, true);
            int sec = (int)s.Time;
            r.Text("TIME  " + (sec / 60) + ":" + (sec % 60).ToString("00"), w - 382, 100, 28, ink);
            // socks found
            for (int i = 0; i < s.TotalSocks; i++)
            {
                uint c = i < s.Socks ? C.Gold : C.Hex(0xCFC4E6);
                float sx = w - 140 + i * 40;
                r.Line(sx, 100, sx, 120, 17, c); r.Line(sx, 120, sx + 12, 125, 17, c); r.Circle(sx, 120, 8.5f, c); r.Circle(sx + 12, 125, 8.5f, c);
                r.Rect(sx - 8.5f, 104, 17, 4, C.White);
            }

            KeyPanel(r, s, time);
            Radar(r, s, time);

            // boss health
            if (s.Boss != null && s.BossActive)
            {
                float bw = 900, bx = cx - bw / 2, by = 150;
                r.RoundRect(bx - 5, by - 5, bw + 10, 52, 26, ink);
                r.RoundRect(bx, by, bw, 42, 21, C.Hex(0x3B2A6E));
                float k = s.Boss.HP / s.Boss.MaxHP;
                if (k > 0) r.RoundRectV(bx, by, Math.Max(42, bw * k), 42, 21, C.Hex(0xFFB6D9), C.Hex(0xE8456A));
                r.Shadow(s.Boss.Name, cx, by + 1, 32, C.White, 0.5f, false);
            }

            if (s.NearSign != null && s.DeadTimer <= 0 && !s.Complete) SignBubble(r, s.NearSign.Text, w);

            if (s.ToastTime > 0 && s.Toast != null)
            {
                float a = Math.Min(1, s.ToastTime * 2);
                float tw = r.TextWidth(s.Toast, 36, false) + 70;
                r.RoundRect(cx - tw / 2, 232, tw, 66, 33, C.Hex(0x43305F, 0.9f * a));
                r.Text(s.Toast, cx, 242, 36, C.Alpha(C.White, a), 0.5f, false);
            }

            if (s.BannerTime > 0)
            {
                float a = Math.Min(1, s.BannerTime);
                r.RectV(0, 330, w, 260, C.Hex(0x43305F, 0.75f * a), C.Hex(0x2B1B4A, 0.75f * a));
                r.Fancy(s.Level.Name.ToUpperInvariant(), cx, 350, 110, C.Alpha(C.White, a), C.Alpha(C.Hex(0xFFB6E0), a), C.Alpha(C.Hex(0x7A3FD0), a), 0.5f);
                r.Text(s.Level.Tagline, cx, 500, 38, C.Alpha(C.White, a), 0.5f, false);
            }

            if (s.DeadTimer > 0)
                r.Fancy("OH NO!  Recharging...", cx, 440, 90, C.White, C.Hex(0xFF9AB8), C.Hex(0x43305F), 0.5f);
        }

        /// <summary>Shown from picking up a key until its lock has been opened.</summary>
        private static void KeyPanel(Renderer r, Session s, float time)
        {
            int keys = 0;
            foreach (var it in s.Level.Items) if (it.Kind == ItemKind.Lock && !it.Used && s.Keys.Contains(it.Id)) keys++;
            if (keys == 0) return;
            Panel(r, 24, 176, 270, 66);
            r.Glow(70, 209, 44 + Sin(time * 5) * 8, C.Hex(0xFFE066, 0.8f));
            for (int i = 0; i < keys; i++)
            {
                float x = 58 + i * 58, y = 209;
                r.Ring(x, y, 13, 11, Art.Ink); r.Ring(x, y, 13, 6, C.Hex(0xFFD447));
                r.Line(x + 12, y, x + 40, y, 11, Art.Ink); r.Line(x + 13, y, x + 38, y, 6, C.Hex(0xFFD447));
                r.Line(x + 28, y + 2, x + 28, y + 14, 6, C.Hex(0xFFD447)); r.Line(x + 36, y + 2, x + 36, y + 11, 6, C.Hex(0xFFD447));
            }
            r.Text("KEY", 58 + keys * 58, 190, 30, Art.Ink, 0, false);
        }

        private static void SignBubble(Renderer r, string text, float viewW)
        {
            var lines = r.Wrap(text, 32, 1100);
            float h = lines.Count * 44 + 36, w = 0;
            foreach (var l in lines) w = Math.Max(w, r.TextWidth(l, 32, false));
            w += 80;
            float x = viewW / 2 - w / 2, y = 1056 - h;
            Panel(r, x, y, w, h);
            for (int i = 0; i < lines.Count; i++) r.Text(lines[i], viewW / 2, y + 16 + i * 44, 32, Art.Ink, 0.5f, false);
        }

        private static string RadarWord(Session s, float x, float y)
        {
            foreach (var d in s.Level.Dirt)
                if (!d.Cleaned && d.X == x && d.Y == y)
                    return d.Kind == DirtKind.Web ? "SHOOT" : d.Kind == DirtKind.Stain ? "WASH" : d.Kind == DirtKind.Grime ? "TURBO" : "DIRT";
            return "DIRT";
        }

        /// <summary>Arrow at the screen edge pointing to the nearest dirt (or a dock when the bin is full).</summary>
        private static void Radar(Renderer r, Session s, float time)
        {
            float x, y; bool dock;
            if (s.DeadTimer > 0 || s.Complete || !s.RadarTarget(out x, out y, out dock)) return;
            float sx = x - s.CamX, sy = y - s.CamY;
            if (sx > 20 && sx < r.ViewW - 20 && sy > 175 && sy < 1060) return; // already visible
            float px = s.P.X - s.CamX, py = s.P.Y - s.CamY - 22;
            float ax = Math.Max(90, Math.Min(r.ViewW - 90, sx)), ay = Math.Max(230, Math.Min(960, sy));
            if (ax < 380 && ay < 320 && s.Keys.Count > 0) ay = 320; // below the key panel
            float a = (float)Math.Atan2(sy - py, sx - px);
            float pulse = 1 + Sin(time * 7) * 0.12f;
            uint c = dock ? C.Hex(0x2FC46E) : C.Hex(0xFF5CA8);
            r.Glow(ax, ay, 80, C.Alpha(c, 0.6f));
            r.Circle(ax, ay, 36 * pulse, Art.Ink); r.Circle(ax, ay, 31 * pulse, c);
            float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
            r.Tri(ax + ca * 24, ay + sa * 24, ax - ca * 12 - sa * 17, ay - sa * 12 + ca * 17, ax - ca * 12 + sa * 17, ay - sa * 12 - ca * 17, C.White);
            r.Shadow(dock ? "BASE" : s.Remaining == 0 ? "DOOR" : RadarWord(s, x, y), ax, ay + 40, 24, C.White, 0.5f, false);
        }
    }
}
