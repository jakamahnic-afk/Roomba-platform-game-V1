// The four bonus stages between the levels. Each one has its own rules and its own look.
// All of them work in a fixed 1920x1080 space; the app centres it on wider screens.
using System;
using System.Collections.Generic;

namespace RoombaGame
{
    internal abstract class MiniGame
    {
        public const int Count = 4;
        public static readonly string[] Names = { "Popcorn Catch", "Hallway Dash", "Bubble Sums", "Inside the Walls" };

        public int Index, Score;
        public float Time;          // seconds played
        public bool Started, Finished;
        public int Bonus;           // part of Score awarded at the end
        public string SaveError;    // shown on the result card

        protected float Anim, IntroTime, EndTime;
        protected readonly Random Rng;
        private readonly List<FloatText> texts = new List<FloatText>();
        private string note;
        private float noteTime;

        protected MiniGame(int index) { Index = index; Rng = new Random(100 + index); }

        public static MiniGame Create(int index)
        {
            switch (index)
            {
                case 0: return new PopcornCatch();
                case 1: return new HallwayDash();
                case 2: return new BubbleSums();
                default: return new WallMaze();
            }
        }

        public string Name { get { return Names[Index]; } }
        public bool Playing { get { return Started && !Finished; } }
        /// <summary>The result card has been up long enough to be read.</summary>
        public bool CanLeave { get { return Finished && EndTime > 1.2f; } }

        protected abstract string[] Rules { get; }
        protected abstract void Step(float dt, Controls c);
        protected abstract void Paint(Renderer r);
        protected abstract string Status { get; }

        /// <summary>The name of a button on whatever the player is holding.</summary>
        protected static string Btn(string key, string pad) { return Hud.PadConnected ? pad : key; }

        public void Update(float dt, Controls c)
        {
            Anim += dt;
            for (int i = texts.Count - 1; i >= 0; i--)
            {
                texts[i].Life -= dt; texts[i].Y -= 60 * dt;
                if (texts[i].Life <= 0) texts.RemoveAt(i);
            }
            if (noteTime > 0) noteTime -= dt;
            if (!Started)
            {
                IntroTime += dt;
                if (IntroTime > 0.6f && c.UseP) { Started = true; Audio.Play(Sfx.Select); }
                return;
            }
            if (Finished) { EndTime += dt; return; }
            Time += dt;
            Step(dt, c);
        }

        protected void Finish(int bonus)
        {
            if (Finished) return;
            Finished = true;
            Bonus = bonus;
            Score = Math.Max(0, Score + bonus);
            Audio.Play(Sfx.Fanfare);
        }

        protected void Add(int points, float x, float y)
        {
            Score = Math.Max(0, Score + points);
            var t = new FloatText();
            t.X = x; t.Y = y; t.Life = 0.9f; t.Size = 40;
            t.Text = (points > 0 ? "+" : "") + points;
            t.Color = points > 0 ? C.Gold : C.Red;
            texts.Add(t);
        }

        protected void Note(string text) { note = text; noteTime = 2.2f; }

        protected static float Sin(float v) { return (float)Math.Sin(v); }
        protected static float Cos(float v) { return (float)Math.Cos(v); }
        protected float Range(float a, float b) { return a + (float)Rng.NextDouble() * (b - a); }

        protected RoombaLook Look(Mood mood, int facing, float travel)
        {
            var k = new RoombaLook();
            k.Tier = Index + 2; k.Facing = facing; k.Time = Anim; k.Mood = mood; k.Travel = travel; k.BinFill = Math.Min(1, Score / 5000f);
            return k;
        }

        public void Draw(Renderer r)
        {
            float side = (r.ViewW - 1920) / 2;
            r.ResetCamera();
            r.Rect(0, 0, r.ViewW, 1080, C.Hex(0x1B1230));
            r.SetCamera(-side, 0, 1);
            Paint(r);
            foreach (var t in texts)
                r.Fancy(t.Text, t.X, t.Y, t.Size, C.Alpha(C.White, Math.Min(1, t.Life * 2)), C.Alpha(t.Color, Math.Min(1, t.Life * 2)), C.Alpha(Art.Ink, Math.Min(1, t.Life * 2)), 0.5f);

            // top bar
            r.RoundRect(24, 18, 1872, 92, 40, C.Hex(0x2B1B4A, 0.85f));
            r.Text("BONUS:  " + Name.ToUpperInvariant(), 60, 38, 40, C.White, 0, false);
            r.Text(Status, 960, 38, 40, C.Hex(0xBFF6FF), 0.5f, false);
            r.Text("SCORE  " + Score.ToString("N0"), 1860, 38, 40, C.Gold, 1, false);
            if (noteTime > 0)
            {
                float a = Math.Min(1, noteTime * 2), w = r.TextWidth(note, 36, false) + 70;
                r.RoundRect(960 - w / 2, 128, w, 62, 31, C.Hex(0x43305F, 0.9f * a));
                r.Text(note, 960, 136, 36, C.Alpha(C.White, a), 0.5f, false);
            }

            if (!Started)
            {
                Card(r, 260);
                r.Fancy("BONUS STAGE " + (Index + 1), 960, 290, 56, C.Hex(0xBFF6FF), C.Hex(0x35A8F0), C.Hex(0x5B2E9B), 0.5f);
                r.Fancy(Name.ToUpperInvariant(), 960, 370, 96, C.Hex(0xFFF27A), C.Hex(0xFF7FB0), C.Hex(0x5B2E9B), 0.5f);
                var lines = new List<string>();
                foreach (var rule in Rules) lines.AddRange(r.Wrap(rule, 38, 1100));
                for (int i = 0; i < lines.Count; i++) r.Text(lines[i], 960, 505 + i * 52, 38, Art.Ink, 0.5f, false);
                r.Text(Btn("ENTER", "A") + "  -  go!", 960, 770, 44, C.Alpha(C.Hex(0x7A3FD0), 0.65f + 0.35f * Sin(Anim * 4)), 0.5f, false);
            }
            else if (Finished)
            {
                Card(r, 260);
                r.Fancy(Bonus > 0 ? "WELL DONE!" : "TIME'S UP!", 960, 290, 110, C.Hex(0xFFF27A), C.Hex(0xFF7FB0), C.Hex(0x5B2E9B), 0.5f);
                r.Text("Finishing bonus:  " + Bonus.ToString("N0"), 960, 435, 40, Art.Ink, 0.5f, false);
                r.Fancy("STAGE SCORE  " + Score.ToString("N0"), 960, 505, 76, C.White, C.Hex(0x6FE8FF), C.Hex(0x5B2E9B), 0.5f);
                Art.Roomba(r, 960, 770 - Math.Abs(Sin(Anim * 4)) * 24, 1.2f, Look(Mood.Excited, 1, 0));
                if (SaveError != null) r.Text(SaveError, 960, 822, 24, C.Red, 0.5f, false);
                if (CanLeave) r.Text(Btn("ENTER", "A") + "  -  continue", 960, 784, 34, Art.Ink, 0.5f, false);
            }
            r.ResetCamera();
        }

        private static void Card(Renderer r, float y)
        {
            r.RoundRect(354, y - 6, 1212, 602, 46, Art.Ink);
            r.RoundRectV(360, y, 1200, 590, 40, C.Hex(0xFFFFFF, 0.97f), C.Hex(0xF3E4FF, 0.97f));
        }
    }

    // ---------------------------------------------------------------- 1: catcher, movie night
    internal sealed class PopcornCatch : MiniGame
    {
        private sealed class Drop { public float X, Y, VY, Spin; public int Kind; } // 0 popcorn, 1 golden, 2 gum

        private const float Length = 45, Floor = 960;
        private readonly List<Drop> drops = new List<Drop>();
        private float x = 960, y = Floor, vy, spawn, stun, travel;
        private int streak, facing = 1;

        public PopcornCatch() : base(0) { }

        protected override string[] Rules
        {
            get { return new[] { "Movie night! Popcorn is raining from the sofa.", "LEFT / RIGHT drive, " + Btn("UP", "A") + " jumps to catch it early.", "Golden kernels are worth a lot. Dodge the pink chewing gum!", "Every 10 catches without gum: +200." }; }
        }

        protected override string Status { get { return "TIME " + Math.Max(0, (int)Math.Ceiling(Length - Time)) + "    STREAK " + streak; } }

        protected override void Step(float dt, Controls c)
        {
            if (stun > 0) stun -= dt;
            int dir = stun > 0 ? 0 : (c.Right ? 1 : 0) - (c.Left ? 1 : 0);
            if (dir != 0) facing = dir;
            x = Math.Max(90, Math.Min(1830, x + dir * 880 * dt));
            travel += dir * 880 * dt;
            if (c.UpP && y >= Floor && stun <= 0) { vy = -1150; Audio.Play(Sfx.Jump, 0.7f); }
            vy += 2600 * dt;
            y = Math.Min(Floor, y + vy * dt);
            if (y >= Floor) vy = 0;

            spawn -= dt;
            if (spawn <= 0 && Time < Length - 1.5f)
            {
                spawn = Math.Max(0.2f, 0.55f - Time * 0.008f);
                var d = new Drop();
                double roll = Rng.NextDouble();
                d.Kind = roll < 0.08 ? 1 : roll < 0.26 ? 2 : 0;
                d.X = Range(120, 1800); d.Y = 130; d.VY = Range(240, 380) + Time * 4 + (d.Kind == 1 ? 140 : 0); d.Spin = Range(0, 6);
                drops.Add(d);
            }
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                d.Y += d.VY * dt; d.Spin += dt * 3;
                if (Math.Abs(d.X - x) < 68 && d.Y > y - 80 && d.Y < y + 6)
                {
                    drops.RemoveAt(i);
                    if (d.Kind == 2) { streak = 0; stun = 0.8f; Add(-150, x, y - 110); Audio.Play(Sfx.Hurt); Note("Yuck, gum!"); continue; }
                    Add(d.Kind == 1 ? 250 : 50, d.X, y - 110);
                    Audio.Play(d.Kind == 1 ? Sfx.Clean : Sfx.Suck, 0.7f);
                    if (++streak % 10 == 0) { Add(200, x, y - 170); Note("Streak of " + streak + "!  +200"); }
                }
                else if (d.Y > 990) drops.RemoveAt(i);
            }
            if (Time >= Length) Finish(500);
        }

        protected override void Paint(Renderer r)
        {
            r.RectV(0, 0, 1920, 1080, C.Hex(0x1A0F33), C.Hex(0x4A1E4E));
            // the film
            float flick = 0.9f + 0.1f * Sin(Anim * 23);
            r.Glow(960, 420, 900, C.Hex(0x9FC8FF, 0.3f * flick));
            r.RoundRect(420, 180, 1080, 500, 24, C.Hex(0x0B0718));
            r.RectV(440, 200, 1040, 460, C.Hex(0x8FD6FF, 0.55f * flick), C.Hex(0xFFC2E0, 0.55f * flick));
            r.Circle(1260, 310, 58, C.Hex(0xFFF3B0, 0.8f));
            r.Fan(780, 660, 330, 190, 3.14159f, 6.28318f, C.Hex(0x7FD682, 0.8f));
            r.Fan(1160, 660, 310, 140, 3.14159f, 6.28318f, C.Hex(0x5FBF78, 0.8f));
            // curtains
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < 5; i++)
                {
                    float cx = side == 0 ? 36 + i * 74 : 1884 - i * 74;
                    float sway = Sin(Anim * 1.3f + i) * 8;
                    r.Quad(cx - 40, 110, cx + 40, 110, cx + 44 + sway, 930, cx - 44 + sway, 930, C.Hex(i % 2 == 0 ? 0xC2305C : 0x9B2149));
                }
            // seats and floor
            r.RectV(0, Floor + 4, 1920, 120, C.Hex(0x5A2A55), C.Hex(0x2A1232));
            for (int i = 0; i < 12; i++) r.RoundRect(20 + i * 162, 1010, 140, 90, 40, C.Hex(0x7A2B57, 0.9f));

            foreach (var d in drops)
            {
                if (d.Kind == 2)
                {
                    r.Circle(d.X, d.Y, 30, Art.Ink); r.Orb(d.X, d.Y, 26, C.Hex(0xFFC2DE), C.Hex(0xE8457A));
                    r.Circle(d.X - 14, d.Y + 24, 9, C.Hex(0xE8457A)); r.Circle(d.X + 10, d.Y + 30, 6, C.Hex(0xE8457A));
                    r.Line(d.X - 13, d.Y - 9, d.X - 3, d.Y - 4, 4, Art.Ink); r.Line(d.X + 13, d.Y - 9, d.X + 3, d.Y - 4, 4, Art.Ink);
                    r.Arc(d.X, d.Y + 14, 8, 3.7f, 5.7f, 3.5f, Art.Ink);
                }
                else Kernel(r, d.X, d.Y, d.Spin, d.Kind == 1);
            }
            r.Ellipse(x, Floor + 6, 66, 10, C.Hex(0x000000, 0.35f));
            Art.Roomba(r, x, y, 1.35f, Look(stun > 0 ? Mood.Hurt : streak >= 5 ? Mood.Excited : Mood.Happy, facing, travel));
        }

        private static void Kernel(Renderer r, float x, float y, float spin, bool gold)
        {
            uint light = C.Hex(gold ? 0xFFF7A8 : 0xFFFDF0), dark = C.Hex(gold ? 0xE8A11E : 0xF0CF86);
            if (gold) r.Glow(x, y, 70, C.Hex(0xFFE066, 0.8f));
            for (int i = 0; i < 4; i++) r.Circle(x + Cos(spin + i * 1.57f) * 13, y + Sin(spin + i * 1.57f) * 13, 18, C.Hex(0x7A4E2C));
            for (int i = 0; i < 4; i++) r.Orb(x + Cos(spin + i * 1.57f) * 13, y + Sin(spin + i * 1.57f) * 13, 15, light, dark);
            r.Orb(x, y, 14, C.White, light);
            r.Circle(x - 6, y - 2, 3, Art.Ink); r.Circle(x + 6, y - 2, 3, Art.Ink); r.Arc(x, y + 3, 5, 0.4f, 2.7f, 2.5f, Art.Ink);
            if (gold) r.Sparkle(x + 22, y - 24, 14, C.White);
        }
    }

    // ---------------------------------------------------------------- 2: auto-runner, neon hallway
    internal sealed class HallwayDash : MiniGame
    {
        private sealed class Thing { public float X, W, H; public int Kind; public bool Gone; } // obstacles (world x)
        private sealed class Orb { public float X, H; public bool Gone; }

        public const float Goal = 28000;
        private const float Floor = 900;
        private readonly List<Thing> things = new List<Thing>();
        private readonly List<Orb> orbs = new List<Orb>();
        private float dist, height, vy, screenX = 420, slow;
        private int jumps, hits;

        public HallwayDash() : base(1)
        {
            float x = 1700;
            while (x < Goal - 900)
            {
                var t = new Thing();
                t.Kind = Rng.Next(3);
                t.X = x; t.W = t.Kind == 0 ? 120 : t.Kind == 1 ? 70 : 90; t.H = t.Kind == 0 ? 68 : t.Kind == 1 ? 130 : 84;
                things.Add(t);
                for (int i = -2; i <= 2; i++) { var o = new Orb(); o.X = x + i * 85; o.H = t.H + 120 - i * i * 24; orbs.Add(o); }
                float gap = Range(900, 1300);
                for (int i = 0; i < 3; i++) { var o = new Orb(); o.X = x + gap * 0.5f - 90 + i * 90; o.H = 40; orbs.Add(o); }
                x += gap;
            }
        }

        protected override string[] Rules
        {
            get { return new[] { "The hallway lights are on and the Roomba cannot stop!", Btn("UP", "A") + " jumps - press again in the air for your new DOUBLE JUMP.", "LEFT / RIGHT shift a little. Grab the orbs, hop over the clutter." }; }
        }

        protected override string Status { get { return "DISTANCE " + Math.Min(100, (int)(dist / Goal * 100)) + "%    BUMPS " + hits; } }

        protected override void Step(float dt, Controls c)
        {
            if (slow > 0) slow -= dt;
            float speed = (620 + Math.Min(1, dist / Goal) * 300) * (slow > 0 ? 0.55f : 1);
            dist += speed * dt;
            screenX = Math.Max(240, Math.Min(900, screenX + ((c.Right ? 1 : 0) - (c.Left ? 1 : 0)) * 360 * dt));
            if (c.UpP && jumps < 2)
            {
                vy = jumps == 0 ? 1050 : 950; jumps++;
                Audio.Play(jumps == 1 ? Sfx.Jump : Sfx.DoubleJump, 0.7f);
            }
            vy -= (c.Down ? 6000 : c.Up || vy < 0 ? 2400 : 3600) * dt;
            height += vy * dt;
            if (height <= 0) { height = 0; vy = 0; jumps = 0; }

            float wx = dist + screenX;
            foreach (var t in things)
            {
                if (t.Gone || Math.Abs(t.X - wx) > t.W / 2 + 36 || height > t.H - 12) continue;
                t.Gone = true; hits++; slow = 0.9f;
                Add(-100, screenX, Floor - 160);
                Audio.Play(Sfx.Hurt);
            }
            foreach (var o in orbs)
            {
                if (o.Gone || Math.Abs(o.X - wx) > 60 || Math.Abs(o.H - (height + 25)) > 60) continue;
                o.Gone = true;
                Add(40, screenX, Floor - o.H - 40);
                Audio.Play(Sfx.Suck, 0.5f);
            }
            if (dist + screenX >= Goal) Finish(1000 + (hits == 0 ? 1000 : 0));
        }

        protected override void Paint(Renderer r)
        {
            r.RectV(0, 0, 1920, Floor, C.Hex(0x120A3A), C.Hex(0xB93A8C));
            r.Glow(1350, 560, 620, C.Hex(0xFF8A5C, 0.55f));
            r.Orb(1350, 600, 230, 230, C.Hex(0xFFF27A), C.Hex(0xFF4F8B), 0, -0.7f);
            for (int i = 0; i < 6; i++) r.Rect(1100, 640 + i * 40, 500, 6 + i * 3, C.Hex(0x7A2A7E));
            for (int i = 0; i < 50; i++)
                r.Sparkle((i * 263.7f - dist * 0.03f % 1920 + 3840) % 1920, 130 + (i * 97.3f) % 400, 4 + 5 * Math.Abs(Sin(Anim + i)), C.Hex(0xFFFFFF, 0.8f));
            // doorways sliding past
            for (int i = 0; i < 5; i++)
            {
                float dx = (i * 480 - dist * 0.45f % 480 + 2400) % 2400 - 240;
                r.RoundRect(dx - 6, 526, 232, 380, 40, C.Hex(0x3BE8FF, 0.9f));
                r.RoundRect(dx, 532, 220, 374, 34, C.Hex(0x22104A));
                r.Circle(dx + 180, 730, 11, C.Hex(0xFFE066));
            }
            // grid floor
            r.RectV(0, Floor, 1920, 180, C.Hex(0x2A0E52), C.Hex(0x0C0420));
            r.Rect(0, Floor - 4, 1920, 7, C.Hex(0x3BE8FF));
            for (int i = -2; i < 16; i++)
            {
                float gx = i * 160 - dist % 160;
                r.Line(gx, Floor, (gx - 960) * 1.8f + 960, 1080, 3, C.Hex(0xFF4FC8, 0.7f));
            }
            for (int i = 1; i < 4; i++) r.Line(0, Floor + i * i * 18, 1920, Floor + i * i * 18, 3, C.Hex(0xFF4FC8, 0.6f));

            foreach (var o in orbs)
            {
                float sx = o.X - dist;
                if (o.Gone || sx < -40 || sx > 1960) continue;
                float sy = Floor - o.H + Sin(Anim * 4 + o.X) * 4;
                r.Glow(sx, sy, 34, C.Hex(0x3BE8FF, 0.8f));
                r.Orb(sx, sy, 14, C.White, C.Hex(0x3BE8FF));
            }
            foreach (var t in things)
            {
                float sx = t.X - dist;
                if (sx < -200 || sx > 2100) continue;
                float a = t.Gone ? 0.4f : 1;
                if (t.Kind == 0) // a sneaker
                {
                    r.RoundRect(sx - 66, Floor - 52, 132, 52, 24, C.Alpha(Art.Ink, a));
                    r.RoundRect(sx - 62, Floor - 48, 124, 44, 21, C.Hex(0xFF5CA8, a));
                    r.RoundRect(sx - 58, Floor - 74, 62, 46, 20, C.Hex(0xFF7FC0, a));
                    r.Rect(sx - 62, Floor - 16, 124, 9, C.Hex(0xFFFFFF, a));
                    for (int i = 0; i < 3; i++) r.Line(sx - 10 + i * 18, Floor - 46, sx + 2 + i * 18, Floor - 32, 5, C.Hex(0xFFFFFF, a));
                }
                else if (t.Kind == 1) // stacked toy blocks: needs a high jump
                {
                    uint[] cols = { C.Hex(0x3BE8FF, a), C.Hex(0xFFE066, a) };
                    for (int i = 0; i < 2; i++)
                    {
                        r.RoundRect(sx - 36, Floor - 66 * (i + 1), 72, 66, 12, C.Alpha(Art.Ink, a));
                        r.RoundRect(sx - 31, Floor - 66 * (i + 1) + 5, 62, 56, 9, cols[i]);
                        r.Text(i == 0 ? "A" : "B", sx, Floor - 66 * (i + 1) + 8, 40, C.Alpha(Art.Ink, a), 0.5f, true);
                    }
                }
                else // a potted cactus
                {
                    r.RoundRect(sx - 14, Floor - 92, 28, 66, 14, C.Hex(0x43E08A, a));
                    r.RoundRect(sx - 40, Floor - 70, 30, 18, 9, C.Hex(0x43E08A, a)); r.RoundRect(sx + 12, Floor - 58, 30, 18, 9, C.Hex(0x43E08A, a));
                    r.Quad(sx - 44, Floor - 40, sx + 44, Floor - 40, sx + 30, Floor, sx - 30, Floor, C.Hex(0xFF9A5C, a));
                    r.Circle(sx - 7, Floor - 74, 3, C.Alpha(Art.Ink, a)); r.Circle(sx + 7, Floor - 74, 3, C.Alpha(Art.Ink, a));
                }
            }
            float end = Goal - dist;
            if (end < 2100)
                for (int i = 0; i < 12; i++) { r.Rect(end, Floor - 40 * (i + 1), 30, 40, i % 2 == 0 ? C.White : Art.Ink); r.Rect(end + 30, Floor - 40 * (i + 1), 30, 40, i % 2 == 0 ? Art.Ink : C.White); }
            for (int i = 0; i < 5; i++) r.Line(screenX - 80 - i * 20, Floor - height - 14 - i % 3 * 14, screenX - 160 - i * 34, Floor - height - 14 - i % 3 * 14, 4, C.Hex(0xBFF6FF, 0.5f));
            r.Ellipse(screenX, Floor, 52 - Math.Min(30, height * 0.12f), 7, C.Hex(0x000000, 0.4f));
            var look = Look(slow > 0 ? Mood.Hurt : height > 0 ? Mood.Excited : Mood.Determined, 1, dist);
            look.Flames = jumps >= 2 && vy > 0;
            if (slow <= 0 || ((int)(Anim * 16) & 1) == 0) Art.Roomba(r, screenX, Floor - height, 1.15f, look);
        }
    }

    // ---------------------------------------------------------------- 3: shooting gallery, under water
    internal sealed class BubbleSums : MiniGame
    {
        private sealed class Bubble { public float X, Y, VY, Phase; public int Value; }
        private struct Pellet { public float X, Y; }

        private const float Length = 60;
        private readonly List<Bubble> bubbles = new List<Bubble>();
        private readonly List<Pellet> pellets = new List<Pellet>();
        private float x = 960, spawn, cool, travel;
        private int target, sum, solved, facing = 1;

        public BubbleSums() : base(2)
        {
            NewTarget();
            for (int i = 0; i < 7; i++) Spawn(Range(330, 900));
        }

        protected override string[] Rules
        {
            get { return new[] { "Numbers are trapped in bath bubbles!", "LEFT / RIGHT drive, " + Btn("SPACE", "B") + " shoots straight up.", "Pop bubbles that add up EXACTLY to the target.", "Too much costs points and starts the sum again." }; }
        }

        protected override string Status { get { return "TIME " + Math.Max(0, (int)Math.Ceiling(Length - Time)) + "    SOLVED " + solved; } }

        private void NewTarget() { int old = target; do { target = Rng.Next(5, 13); } while (target == old); sum = 0; }

        private void Spawn(float y)
        {
            var b = new Bubble();
            b.X = Range(140, 1780); b.Y = y; b.VY = Range(70, 130); b.Phase = Range(0, 6); b.Value = 1 + Rng.Next(5);
            bubbles.Add(b);
        }

        protected override void Step(float dt, Controls c)
        {
            int dir = (c.Right ? 1 : 0) - (c.Left ? 1 : 0);
            if (dir != 0) facing = dir;
            x = Math.Max(90, Math.Min(1830, x + dir * 700 * dt));
            travel += dir * 700 * dt;
            if (cool > 0) cool -= dt;
            if (c.Shoot && cool <= 0) { var p = new Pellet(); p.X = x; p.Y = 890; pellets.Add(p); cool = 0.34f; Audio.Play(Sfx.Shoot, 0.5f); }
            spawn -= dt;
            if (spawn <= 0) { spawn = 0.55f; if (bubbles.Count < 13) Spawn(1120); }
            for (int i = bubbles.Count - 1; i >= 0; i--)
            {
                var b = bubbles[i];
                b.Y -= b.VY * dt; b.X += Sin(Anim * 1.6f + b.Phase) * 40 * dt;
                if (b.Y < 150) bubbles.RemoveAt(i);
            }
            for (int i = pellets.Count - 1; i >= 0; i--)
            {
                var p = pellets[i];
                p.Y -= 1300 * dt; pellets[i] = p;
                bool gone = p.Y < 130;
                for (int k = 0; k < bubbles.Count; k++)
                {
                    var b = bubbles[k];
                    float dx = b.X - p.X, dy = b.Y - p.Y;
                    if (dx * dx + dy * dy > 62 * 62) continue;
                    bubbles.RemoveAt(k); gone = true;
                    Pop(b);
                    break;
                }
                if (gone) pellets.RemoveAt(i);
            }
            if (Time >= Length) Finish(solved >= 5 ? 1000 : solved * 100);
        }

        private void Pop(Bubble b)
        {
            sum += b.Value;
            Audio.Play(Sfx.Water, 0.5f);
            if (sum == target)
            {
                solved++;
                Add(500, b.X, b.Y);
                Audio.Play(Sfx.Clean);
                Note("Correct!  " + target + "!");
                NewTarget();
            }
            else if (sum > target) { Note(sum + " is too much - start again"); Add(-250, b.X, b.Y); Audio.Play(Sfx.Denied); sum = 0; }
            else Add(20, b.X, b.Y);
        }

        protected override void Paint(Renderer r)
        {
            r.RectV(0, 0, 1920, 1080, C.Hex(0x7FE8F0), C.Hex(0x123A7A));
            for (int i = 0; i < 7; i++)
            {
                float lx = 100 + i * 300 + Sin(Anim * 0.5f + i) * 60;
                r.Quad(lx, 0, lx + 90, 0, lx + 330, 1080, lx + 120, 1080, C.Hex(0xFFFFFF, 0.14f), C.Hex(0xFFFFFF, 0.14f), C.Hex(0xFFFFFF, 0), C.Hex(0xFFFFFF, 0));
            }
            // fish and weed
            for (int i = 0; i < 6; i++)
            {
                float d = i % 2 == 0 ? 1 : -1;
                float fx = ((i * 397 + Anim * (50 + i * 9) * d) % 2200 + 2200) % 2200 - 140, fy = 260 + i * 105;
                uint col = C.Hex(i % 3 == 0 ? 0xFFB347 : i % 3 == 1 ? 0xFF8FC0 : 0xB6F0B0, 0.55f);
                r.Ellipse(fx, fy, 40, 22, col);
                r.Tri(fx - d * 30, fy, fx - d * 68, fy - 22, fx - d * 68, fy + 22, col);
                r.Circle(fx + d * 20, fy - 5, 5, C.Hex(0x123A7A, 0.8f));
            }
            for (int i = 0; i < 24; i++)
            {
                float wx = 40 + i * 81, h = 80 + (i * 53 % 110);
                for (int k = 0; k < 6; k++) r.Circle(wx + Sin(Anim + i + k * 0.6f) * k * 3, 1000 - k * h / 6, 14 - k, C.Hex(i % 2 == 0 ? 0x2FA86E : 0x48C98A));
            }
            r.RectV(0, 990, 1920, 90, C.Hex(0xFFE9B0), C.Hex(0xD9B070));

            foreach (var p in pellets) { r.Glow(p.X, p.Y, 30, C.Hex(0xFFD9F0, 0.8f)); r.Star(p.X, p.Y, 16, 5, 0.55f, Anim * 12, C.White); }
            foreach (var b in bubbles)
            {
                r.Orb(b.X, b.Y, 56, C.Hex(0xFFFFFF, 0.15f), C.Hex(0xFFFFFF, 0.6f));
                r.Ring(b.X, b.Y, 56, 4, C.White);
                r.Circle(b.X - 22, b.Y - 24, 10, C.Hex(0xFFFFFF, 0.9f));
                Art.NumberTile(r, b.X, b.Y + 2, b.Value, false, false, Anim);
            }
            r.RoundRect(774, 998, 372, 80, 34, Art.Ink);
            r.RoundRectV(779, 1003, 362, 70, 30, C.White, C.Hex(0xFFE3B8));
            r.Text(sum + "  of  " + target, 960, 1008, 48, Art.Ink, 0.5f, true);
            Art.Roomba(r, x, 990, 1.3f, Look(Mood.Determined, facing, travel));
        }
    }

    // ---------------------------------------------------------------- 4: top-down maze in the dark
    internal sealed class WallMaze : MiniGame
    {
        private sealed class Walker { public int X, Y, NX, NY; public float K; } // grid cell, next cell, progress

        public const int Cols = 31, Rows = 15;
        private const float Tile = 60, Left = 30, Top = 140, Length = 100;
        public readonly bool[,] Wall = new bool[Cols, Rows];
        public readonly bool[,] Crumb = new bool[Cols, Rows];
        public readonly List<int[]> Fuses = new List<int[]>();
        private readonly Walker me = new Walker();
        private readonly List<Walker> spiders = new List<Walker>();
        private float safe, lookX = 1, lookY;
        private int fuses;

        private static readonly int[][] Dirs = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };

        public WallMaze() : base(3)
        {
            for (int x = 0; x < Cols; x++) for (int y = 0; y < Rows; y++) Wall[x, y] = true;
            var stack = new Stack<int[]>();
            stack.Push(new[] { 1, 1 }); Wall[1, 1] = false;
            while (stack.Count > 0)
            {
                var at = stack.Peek();
                var free = new List<int[]>();
                foreach (var d in Dirs)
                {
                    int nx = at[0] + d[0] * 2, ny = at[1] + d[1] * 2;
                    if (nx > 0 && ny > 0 && nx < Cols - 1 && ny < Rows - 1 && Wall[nx, ny]) free.Add(d);
                }
                if (free.Count == 0) { stack.Pop(); continue; }
                var go = free[Rng.Next(free.Count)];
                Wall[at[0] + go[0], at[1] + go[1]] = false;
                Wall[at[0] + go[0] * 2, at[1] + go[1] * 2] = false;
                stack.Push(new[] { at[0] + go[0] * 2, at[1] + go[1] * 2 });
            }
            // knock a few extra holes so there is more than one way round a spider
            for (int made = 0, tries = 0; made < 24 && tries < 1000; tries++)
            {
                int x = Rng.Next(1, Cols - 1), y = Rng.Next(1, Rows - 1);
                if (!Wall[x, y] || (x + y) % 2 == 0) continue;
                Wall[x, y] = false; made++;
            }
            int[][] spots = { new[] { 29, 1 }, new[] { 1, 13 }, new[] { 15, 7 }, new[] { 9, 3 }, new[] { 21, 11 } };
            Fuses.AddRange(spots);
            for (int x = 1; x < Cols - 1; x++)
                for (int y = 1; y < Rows - 1; y++)
                    if (!Wall[x, y] && (x + y) % 2 == 0 && x + y > 4 && !(x == 29 && y == 13) && !Fuses.Exists(delegate(int[] f) { return f[0] == x && f[1] == y; })) Crumb[x, y] = true;
            me.X = me.NX = 1; me.Y = me.NY = 1;
            foreach (var s in new[] { new[] { 15, 1 }, new[] { 15, 13 }, new[] { 27, 7 } })
            {
                var w = new Walker();
                w.X = w.NX = s[0]; w.Y = w.NY = s[1];
                spiders.Add(w);
            }
        }

        protected override string[] Rules
        {
            get { return new[] { "Squeeze through a mouse hole: it is dark inside the walls.", Btn("Arrows", "D-pad") + " to drive. Find all 5 fuses, then reach the green hatch.", "Mind the spiders - they send you back to the start." }; }
        }

        protected override string Status { get { return "TIME " + Math.Max(0, (int)Math.Ceiling(Length - Time)) + "    FUSES " + fuses + " / 5"; } }

        private bool Open(int x, int y) { return x >= 0 && y >= 0 && x < Cols && y < Rows && !Wall[x, y]; }

        private static float Px(Walker w) { return Left + (w.X + (w.NX - w.X) * w.K + 0.5f) * Tile; }
        private static float Py(Walker w) { return Top + (w.Y + (w.NY - w.Y) * w.K + 0.5f) * Tile; }

        protected override void Step(float dt, Controls c)
        {
            if (safe > 0) safe -= dt;
            int wx = c.Right ? 1 : c.Left ? -1 : 0, wy = c.Down ? 1 : c.Up ? -1 : 0;
            // turning back half way is allowed at once
            if (me.K > 0 && (wx != 0 && wx == me.X - me.NX || wy != 0 && wy == me.Y - me.NY))
            {
                int tx = me.X, ty = me.Y;
                me.X = me.NX; me.Y = me.NY; me.NX = tx; me.NY = ty; me.K = 1 - me.K;
            }
            float move = 330 / Tile * dt;
            while (move > 0)
            {
                if (me.NX == me.X && me.NY == me.Y)
                {
                    // prefer the direction that changes course, so a held key takes the next opening
                    bool across = wx != 0 && Open(me.X + wx, me.Y), along = wy != 0 && Open(me.X, me.Y + wy);
                    if (across && along) { if (lookX != 0) across = false; else along = false; }
                    if (across) { me.NX = me.X + wx; lookX = wx; lookY = 0; }
                    else if (along) { me.NY = me.Y + wy; lookX = 0; lookY = wy; }
                    else break;
                    me.K = 0;
                }
                float step = Math.Min(move, 1 - me.K);
                me.K += step; move -= step;
                if (me.K >= 1) { me.X = me.NX; me.Y = me.NY; me.K = 0; Arrive(); if (Finished) return; }
            }

            foreach (var s in spiders)
            {
                if (s.NX == s.X && s.NY == s.Y)
                {
                    var ways = new List<int[]>();
                    foreach (var d in Dirs) if (Open(s.X + d[0], s.Y + d[1])) ways.Add(d);
                    var go = ways[Rng.Next(ways.Count)];
                    s.NX = s.X + go[0]; s.NY = s.Y + go[1]; s.K = 0;
                }
                s.K += 150 / Tile * dt;
                if (s.K >= 1) { s.X = s.NX; s.Y = s.NY; s.K = 0; }
                if (safe <= 0 && Math.Abs(Px(s) - Px(me)) < 40 && Math.Abs(Py(s) - Py(me)) < 40)
                {
                    Add(-100, Px(me), Py(me) - 50);
                    Audio.Play(Sfx.Hurt);
                    Note("A spider! Back to the mouse hole.");
                    me.X = me.NX = 1; me.Y = me.NY = 1; me.K = 0; safe = 2;
                }
            }
            if (Time >= Length) Finish(0);
        }

        private void Arrive()
        {
            if (Crumb[me.X, me.Y]) { Crumb[me.X, me.Y] = false; Add(30, Px(me), Py(me) - 40); Audio.Play(Sfx.Suck, 0.4f); }
            for (int i = Fuses.Count - 1; i >= 0; i--)
                if (Fuses[i][0] == me.X && Fuses[i][1] == me.Y)
                {
                    Fuses.RemoveAt(i); fuses++;
                    Add(300, Px(me), Py(me) - 40); Audio.Play(Sfx.Clean);
                    Note(fuses == 5 ? "All fuses!  Now find the green hatch." : "Fuse " + fuses + " of 5");
                }
            if (me.X == Cols - 2 && me.Y == Rows - 2 && fuses == 5) Finish(1000 + (int)Math.Max(0, Length - Time) * 20);
        }

        protected override void Paint(Renderer r)
        {
            r.Rect(0, 0, 1920, 1080, C.Hex(0x1A1030));
            float mx = Px(me), my = Py(me);
            for (int x = 0; x < Cols; x++)
                for (int y = 0; y < Rows; y++)
                {
                    float tx = Left + x * Tile, ty = Top + y * Tile;
                    if (Wall[x, y])
                    {
                        r.RoundRect(tx + 1, ty + 1, 58, 58, 10, C.Hex(0x8A5A44));
                        r.Rect(tx + 6, ty + 18, 48, 3, C.Hex(0x5A3628)); r.Rect(tx + 6, ty + 39, 48, 3, C.Hex(0x5A3628));
                        r.Circle(tx + 12, ty + 10, 3, C.Hex(0xC9A080));
                    }
                    else r.Rect(tx, ty, Tile, Tile, C.Hex((x + y) % 2 == 0 ? 0x4A3A5E : 0x52406A));
                    if (Crumb[x, y]) r.Star(tx + 30, ty + 30, 10, 6, 0.75f, x, C.Hex(0xFFC56B));
                }
            float ex = Left + (Cols - 2) * Tile + 30, ey = Top + (Rows - 2) * Tile + 30;
            uint hatch = C.Hex(fuses == 5 ? 0x55E07A : 0x6E6A80);
            r.RoundRect(ex - 26, ey - 26, 52, 52, 10, Art.Ink); r.RoundRect(ex - 21, ey - 21, 42, 42, 8, hatch);
            r.Line(ex - 12, ey, ex + 12, ey, 5, Art.Ink); r.Line(ex, ey - 12, ex, ey + 12, 5, Art.Ink);

            foreach (var s in spiders)
            {
                float sx = Px(s), sy = Py(s);
                for (int i = 0; i < 4; i++)
                {
                    float a = -0.9f + i * 0.6f, wig = Sin(Anim * 14 + i) * 4;
                    r.Line(sx, sy, sx + Cos(a) * 30, sy + Sin(a) * 30 + wig, 5, C.Hex(0x120A20));
                    r.Line(sx, sy, sx - Cos(a) * 30, sy + Sin(a) * 30 - wig, 5, C.Hex(0x120A20));
                }
                r.Circle(sx, sy, 20, C.Hex(0x120A20)); r.Orb(sx, sy, 17, C.Hex(0x9C6FD0), C.Hex(0x3A2070));
                r.Circle(sx - 6, sy - 3, 5, C.White); r.Circle(sx + 6, sy - 3, 5, C.White);
                r.Circle(sx - 6, sy - 2, 2.5f, C.Black); r.Circle(sx + 6, sy - 2, 2.5f, C.Black);
            }
            if (safe <= 0 || ((int)(Anim * 12) & 1) == 0) TopDown(r, mx, my);

            // lantern light: everything far from the Roomba fades into the dark
            for (int x = 0; x < Cols * 2; x++)
                for (int y = 0; y < Rows * 2; y++)
                {
                    float tx = Left + x * 30, ty = Top + y * 30;
                    float a = Shade(tx, ty, mx, my), b = Shade(tx + 30, ty, mx, my), cc = Shade(tx + 30, ty + 30, mx, my), d = Shade(tx, ty + 30, mx, my);
                    if (a + b + cc + d <= 0) continue;
                    r.Quad(tx, ty, tx + 30, ty, tx + 30, ty + 30, tx, ty + 30, C.Hex(0x0B0618, a), C.Hex(0x0B0618, b), C.Hex(0x0B0618, cc), C.Hex(0x0B0618, d));
                }
            r.Glow(mx, my, 190, C.Hex(0xFFE9A0, 0.22f));
            // eyes, fuses and the hatch glint through the dark
            foreach (var s in spiders)
            {
                float sx = Px(s), sy = Py(s);
                r.Glow(sx, sy, 34, C.Hex(0xFF5C8A, 0.45f));
                r.Circle(sx - 6, sy - 3, 3.5f, C.Hex(0xFF9AB8)); r.Circle(sx + 6, sy - 3, 3.5f, C.Hex(0xFF9AB8));
            }
            foreach (var f in Fuses)
            {
                float fx = Left + f[0] * Tile + 30, fy = Top + f[1] * Tile + 30 + Sin(Anim * 4 + f[0]) * 3;
                r.Glow(fx, fy, 44, C.Hex(0x5CE1FF, 0.7f));
                r.RoundRect(fx - 11, fy - 19, 22, 38, 7, Art.Ink); r.RoundRect(fx - 8, fy - 14, 16, 28, 5, C.Hex(0x9FF0FF));
                r.Line(fx, fy - 8, fx - 4, fy + 2, 3, Art.Ink); r.Line(fx - 4, fy + 2, fx + 4, fy - 1, 3, Art.Ink); r.Line(fx + 4, fy - 1, fx, fy + 9, 3, Art.Ink);
            }
            if (fuses == 5) r.Glow(ex, ey, 70, C.Hex(0x55E07A, 0.8f));
        }

        private float Shade(float x, float y, float mx, float my)
        {
            float d = (float)Math.Sqrt((x - mx) * (x - mx) + (y - my) * (y - my));
            return Math.Max(0, Math.Min(0.74f, (d - 210) / 300));
        }

        private void TopDown(Renderer r, float x, float y)
        {
            r.Circle(x, y + 3, 27, C.Hex(0x000000, 0.35f));
            r.Circle(x, y, 27, Art.Ink);
            r.Orb(x, y, 23, C.Hex(0xEAF6FF), C.Hex(0x5A9AE0));
            float a = (float)Math.Atan2(lookY, lookX);
            r.Arc(x, y, 24, a - 0.9f, a + 0.9f, 7, C.Hex(0xFF5CA8));
            for (int i = -1; i <= 1; i += 2)
            {
                float ex = x + Cos(a + i * 0.45f) * 11, ey = y + Sin(a + i * 0.45f) * 11;
                r.Circle(ex, ey, 6, C.White); r.Circle(ex + lookX * 2, ey + lookY * 2, 3.5f, Art.Ink);
            }
        }
    }
}
