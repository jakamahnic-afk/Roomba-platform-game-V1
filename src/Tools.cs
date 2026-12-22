// Test tools: a bot that plays every level with the real physics, a boss fight test and screenshots.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RoombaGame
{
    internal static class Tools
    {
        // ------------------------------------------------------------ level checker
        private struct Node { public PState P; public int Parent; public bool JumpHeld; }

        private sealed class Target
        {
            public Dirt Dirt;
            public Item Item;
            public bool Done;
            public override string ToString()
            {
                return Dirt != null ? Dirt.Kind + " @ x=" + (int)Dirt.X + " h=" + (int)-Dirt.Y : Item.Kind + (Item.Value > 0 ? " " + Item.Value : "") + " @ x=" + (int)Item.X + " h=" + (int)-Item.Y;
            }
        }

        private static long Key(PState p, bool held)
        {
            long x = (long)(p.X / 16), y = (long)((p.Y + 2000) / 16);
            long vx = (long)((p.VX + 800) / 160), vy = (long)((p.VY + 1600) / 200);
            long k = x;
            k = k * 512 + y; k = k * 16 + vx; k = k * 32 + vy;
            k = k * 2 + (p.Grounded ? 1 : 0); k = k * 4 + Math.Min(3, p.Jumps); k = k * 2 + (held ? 1 : 0);
            k = k * 8 + (long)(p.Fuel / 0.55f);
            return k;
        }

        /// <summary>Static copy of the moving platforms: everywhere they can be counts as a thin shelf.</summary>
        private static void Freeze(Level level)
        {
            foreach (var m in level.Movers)
            {
                if (m.DY == 0)
                {
                    var b = new Block(); b.X = m.BaseX; b.Y = m.BaseY; b.W = m.Block.W + m.DX; b.H = 24; b.OneWay = true; b.Style = Style.Metal;
                    level.Blocks.Add(b);
                }
                else
                {
                    for (float h = 0; h <= m.DY + 0.1f; h += 60)
                    {
                        var b = new Block(); b.X = m.BaseX; b.Y = m.BaseY - h; b.W = m.Block.W + m.DX; b.H = 24; b.OneWay = true; b.Style = Style.Metal;
                        level.Blocks.Add(b);
                    }
                }
            }
            level.Movers.Clear();
            level.BuildIndex();
        }

        private static bool Fatal(Level level, PState p)
        {
            foreach (var h in level.Hazards)
                if (!h.Timed && p.X + 34 > h.X && p.X - 34 < h.X + h.W && p.Y > h.Y) return true;
            return p.Y > 400;
        }

        private static bool Reaches(Level level, Abilities ab, PState p, Target t, int bin, HashSet<int> keys, int step)
        {
            float cx = p.X, cy = p.Y - 22;
            if (t.Dirt != null)
            {
                var d = t.Dirt;
                if (d.Vacuumable)
                {
                    if (bin >= ab.BinCapacity) return false;
                    float r = ab.Suction + d.Radius, dx = d.X - cx, dy = d.Y - cy;
                    return dx * dx + dy * dy <= r * r && !Session.Shielded(level, cx, cy, d.X, d.Y);
                }
                if (d.Kind == DirtKind.Grime)
                    return bin < ab.BinCapacity && p.Grounded && !p.OnThin && Math.Abs(p.Y - d.Y) < 8 && Math.Abs(d.X - cx) < d.Width / 2 + 40;
                if (d.Kind == DirtKind.Stain && p.Grounded && Math.Abs(p.Y - d.Y) < 8 && Math.Abs(d.X - cx) < d.Width / 2 + 30) return true;
                // shot range (webs; stains with water): horizontal distance plus the game's auto aim, nothing solid between
                float sy = p.Y - 28, dist = Math.Abs(d.X - cx) - 46, rise = (d.Kind == DirtKind.Stain ? d.Y - 12 : d.Y) - sy;
                if (dist < 30 || dist > 600 || Math.Abs(rise) > 30) return false;
                for (float k = 40; k < dist + 46; k += 24)
                    if (level.Solid(cx + Math.Sign(d.X - cx) * k, sy)) return false;
                return true;
            }
            var it = t.Item;
            if (it.Kind == ItemKind.Lock && !keys.Contains(it.Id)) return false;
            return Math.Abs(it.X - p.X) < 70 && Math.Abs(it.Y - p.Y) < 60;
        }

        private static bool CanLand(Level level, Abilities ab, PState start, bool held)
        {
            var open = new Stack<Node>();
            var seen = new HashSet<long>();
            var first = new Node(); first.P = start; first.JumpHeld = held;
            open.Push(first);
            int budget = 4000;
            while (open.Count > 0 && budget-- > 0)
            {
                var n = open.Pop();
                for (int dir = -1; dir <= 1; dir++)
                    for (int action = 0; action < 3; action++)
                    {
                        if (action == 2 && !n.JumpHeld) continue;
                        var p = n.P;
                        bool alive = true;
                        for (int i = 0; i < 12 && alive && !(i > 0 && p.Grounded); i++)
                        {
                            var input = new PInput();
                            input.Left = dir < 0; input.Right = dir > 0;
                            input.Jump = action != 0; input.JumpPressed = action == 1 && i == 0;
                            Physics.Step(ref p, input, level, ref ab, App.Step);
                            if (Fatal(level, p)) alive = false;
                        }
                        if (!alive) continue;
                        if (p.Grounded) return true;
                        if (!seen.Add(Key(p, action != 0))) continue;
                        var child = new Node(); child.P = p; child.JumpHeld = action != 0;
                        open.Push(child);
                    }
            }
            return false;
        }

        /// <summary>Shortest input sequence from start until any wanted target is touched.</summary>
        private static List<PState> Search(Level level, Abilities ab, PState start, List<Target> wanted, int bin, HashSet<int> keys, out List<Target> hit)
        {
            hit = new List<Target>();
            var nodes = new List<Node>();
            var seen = new HashSet<long>();
            var first = new Node(); first.P = start; first.Parent = -1;
            nodes.Add(first);
            seen.Add(Key(start, false));
            // best-first: steps taken so far plus (weighted) distance still to travel
            var open = new List<Queue<int>>();
            var depth = new List<int>();
            depth.Add(0);
            Action<int, int> push = delegate(int f, int index)
            {
                while (open.Count <= f) open.Add(new Queue<int>());
                open[f].Enqueue(index);
            };
            push(0, 0);
            float perStep = ab.Speed * 0.1f;
            int cursor = 0;
            while (nodes.Count < 4000000)
            {
                while (cursor < open.Count && open[cursor].Count == 0) cursor++;
                if (cursor >= open.Count) break;
                int head = open[cursor].Dequeue();
                var n = nodes[head];
                for (int dir = -1; dir <= 1; dir++)
                    for (int action = 0; action < 4; action++)
                    {
                        // 0 = keys up, 1 = press jump, 2 = keep holding jump, 3 = tap down (drop through)
                        if (action == 2 && !n.JumpHeld) continue;
                        if (action == 3 && (!n.P.Grounded || !n.P.OnThin)) continue;
                        var p = n.P;
                        bool alive = true;
                        for (int i = 0; i < 12 && alive; i++)
                        {
                            var input = new PInput();
                            input.Left = dir < 0; input.Right = dir > 0;
                            input.Jump = action == 1 || action == 2;
                            input.JumpPressed = action == 1 && i == 0;
                            input.Down = action == 3 && i == 0; input.DownPressed = action == 3 && i == 0;
                            Physics.Step(ref p, input, level, ref ab, App.Step);
                            if (Fatal(level, p)) alive = false;
                        }
                        if (!alive) continue;
                        bool held = action == 1 || action == 2;
                        if (!seen.Add(Key(p, held))) continue;
                        var child = new Node(); child.P = p; child.Parent = head; child.JumpHeld = held;
                        nodes.Add(child);
                        depth.Add(depth[head] + 1);
                        float near = float.MaxValue;
                        foreach (var t in wanted) near = Math.Min(near, Math.Abs((t.Dirt != null ? t.Dirt.X : t.Item.X) - p.X));
                        int score = depth[head] + 1 + (int)(Math.Max(0, near - 100) / perStep * 1.6f);
                        push(Math.Max(score, cursor), nodes.Count - 1);
                        foreach (var t in wanted) if (Reaches(level, ab, p, t, bin, keys, 0)) hit.Add(t);
                        // no suicide grabs: it must still be possible to get back onto solid footing
                        if (hit.Count > 0 && !p.Grounded && !CanLand(level, ab, p, held)) hit.Clear();
                        if (hit.Count > 0)
                        {
                            var path = new List<PState>();
                            for (int i = nodes.Count - 1; i >= 0; i = nodes[i].Parent) path.Add(nodes[i].P);
                            path.Reverse();
                            return path;
                        }
                    }
            }
            return null;
        }

        private static bool CheckLevel(int number)
        {
            var watch = Stopwatch.StartNew();
            var level = Levels.Build(number);
            var ab = Abilities.ForLevel(number);
            float length = level.ArenaX;
            int units = 0;
            foreach (var d in level.Dirt) units += d.Units;
            Console.WriteLine("Level {0} '{1}': length {2}, {3} dirty spots, {4} bin units, {5} pests", number, level.Name, (int)length, level.Dirt.Count, units, level.Enemies.Count);
            foreach (var pz in level.Puzzles)
                if (pz.Solution() == null) { Console.WriteLine("  FAIL: number lock {0} ({1} with {2}) has no solution", pz.Id, pz.Target, pz.Count); return false; }
            foreach (var wall in level.Dirt)
            {
                if (wall.GateId == 0) continue;
                float dock = 0;
                foreach (var it in level.Items) if (it.Kind == ItemKind.Dock && it.X < wall.X && it.X > dock) dock = it.X;
                int load = 0;
                foreach (var d in level.Dirt) if (d != wall && d.X > dock && d.X < wall.X + 40) load += d.Units;
                if (load >= ab.BinCapacity) { Console.WriteLine("  FAIL: the bin ({0}) is already full ({1}) at the goo wall x={2}, dock before it at {3}", ab.BinCapacity, load, (int)wall.X, (int)dock); return false; }
            }
            Freeze(level);
            var targets = new List<Target>();
            foreach (var d in level.Dirt) { var t = new Target(); t.Dirt = d; targets.Add(t); }
            foreach (var it in level.Items)
            {
                if (it.Kind == ItemKind.Sign || it.Kind == ItemKind.Dock) continue;
                var t = new Target(); t.Item = it; targets.Add(t);
            }

            var p = PState.At(level.StartX, 0);
            var keys = new HashSet<int>();
            var pressed = new HashSet<Item>();
            int bin = 0, docks = 0;
            float seconds = 0;
            while (true)
            {
                var wanted = new List<Target>();
                bool binBlocked = false;
                float wallAt = float.MaxValue;
                foreach (var d in level.Dirt) if (d.GateId != 0 && !d.Cleaned) wallAt = Math.Min(wallAt, d.X + 100);                foreach (var t in targets)
                {
                    if (t.Done) continue;
                    if ((t.Dirt != null ? t.Dirt.X : t.Item.X) > wallAt) continue;
                    if (t.Dirt != null && t.Dirt.Units > 0 && bin >= ab.BinCapacity) { binBlocked = true; continue; }
                    wanted.Add(t);
                }
                if (binBlocked)
                {
                    // a player empties a full bin at the nearest dock before collecting more
                    wanted.Clear();
                    foreach (var it in level.Items) if (it.Kind == ItemKind.Dock) { var t = new Target(); t.Item = it; wanted.Add(t); }
                }
                if (wanted.Count == 0) break;

                List<Target> hit;
                var path = Search(level, ab, p, wanted, bin, keys, out hit);
                if (path == null)
                {
                    float goal = wanted[0].Dirt != null ? wanted[0].Dirt.X : wanted[0].Item.X;
                    float way = Math.Sign(goal - p.X);
                    while (Math.Abs(goal - p.X) > 1500)
                    {
                        var spots = new List<Target>();
                        for (float off = 0; off <= 600; off += 150)
                        {
                            var spot = new Item(); spot.Kind = ItemKind.Upgrade; spot.X = p.X + way * (900 + off); spot.Y = 0;
                            var t = new Target(); t.Item = spot; spots.Add(t);
                        }
                        List<Target> reached;
                        var leg = Search(level, ab, p, spots, bin, keys, out reached);
                        if (leg == null) break;
                        seconds += (leg.Count - 1) * 0.1f;
                        p = leg[leg.Count - 1];
                    }
                    path = Search(level, ab, p, wanted, bin, keys, out hit);
                }
                if (path == null)
                {
                    Console.WriteLine("  FAIL: nothing more can be reached from x={0} h={1}. Unreached ({2}):", (int)p.X, (int)-p.Y, wanted.Count);
                    for (int i = 0; i < wanted.Count && i < 20; i++) Console.WriteLine("    " + wanted[i]);
                    return false;
                }
                seconds += (path.Count - 1) * 0.1f;
                // everything passed on the way counts too
                foreach (var state in path)
                {
                    p = state;
                    foreach (var t in targets)
                    {
                        if (t.Done || !Reaches(level, ab, state, t, bin, keys, 0)) continue;
                        t.Done = true;
                        if (t.Dirt != null)
                        {
                            bin = Math.Min(ab.BinCapacity, bin + t.Dirt.Units); t.Dirt.Cleaned = true;
                            if (t.Dirt.GateId != 0) level.OpenGate(t.Dirt.GateId);
                            continue;
                        }
                        var it = t.Item;
                        if (it.Kind == ItemKind.Key) keys.Add(it.Id);
                        else if (it.Kind == ItemKind.Switch || it.Kind == ItemKind.Lock) { level.OpenGate(it.Id); seconds += 1; }
                        else if (it.Kind == ItemKind.Number)
                        {
                            var pz = level.Puzzles[it.Id];
                            pressed.Add(it);
                            bool all = true;
                            foreach (var v in pz.Solution()) if (!pressed.Contains(pz.Tile(v))) all = false;
                            if (all && !pz.Solved) { pz.Solved = true; if (pz.GateId != 0) level.OpenGate(pz.GateId); seconds += 3; }
                        }
                    }
                }
                if (binBlocked && hit[0].Item != null && hit[0].Item.Kind == ItemKind.Dock) { bin = 0; docks++; seconds += 1; }
            }

            foreach (var pz in level.Puzzles)
                if (!pz.Solved) { Console.WriteLine("  FAIL: number lock {0} was not solved", pz.Id); return false; }

            // finally: through the boss door, in stages (the last speck may be far from it)
            level.OpenGate(Level.BossGate);
            var stops = new List<float>();
            for (float sx = p.X + 1500; sx < level.ArenaX; sx += 1500) stops.Add(sx);
            stops.Add(level.ArenaX + 300);
            foreach (var stop in stops)
            {
                // any floor spot near the stage point will do (some are occupied by furniture or pits)
                var wanted = new List<Target>();
                for (float off = 0; off <= 600; off += 150)
                {
                    var spot = new Item(); spot.Kind = ItemKind.Upgrade; spot.X = Math.Min(level.ArenaX + 300, stop + off); spot.Y = 0;
                    var t = new Target(); t.Item = spot; wanted.Add(t);
                }
                if (p.X >= wanted[0].Item.X) continue;
                List<Target> found;
                var leg = Search(level, ab, p, wanted, bin, keys, out found);
                if (leg == null) { Console.WriteLine("  FAIL: the boss arena cannot be reached: stuck at x={0} h={1}, next stop {2}", (int)p.X, (int)-p.Y, (int)stop); return false; }
                seconds += (leg.Count - 1) * 0.1f;
                p = leg[leg.Count - 1];
            }
            Console.WriteLine("  OK: every speck, key, switch, sock and number tile reached. Dock visits {0}. Bot route {1:0} s (checked in {2:0} s)", docks, seconds, watch.Elapsed.TotalSeconds);
            return true;
        }

        public static int Validate(int only)
        {
            bool ok = true;
            for (int i = 1; i <= Levels.Count; i++)
                if (only == 0 || only == i) ok &= CheckLevel(i);
            Console.WriteLine(ok ? "ALL LEVELS PASSED" : "SOME LEVELS FAILED");
            return ok ? 0 : 1;
        }

        // ------------------------------------------------------------ boss fights
        /// <summary>An invincible player holds fire and jumps; proves each boss can be hurt and killed.</summary>
        public static int BossTest()
        {
            bool ok = true;
            for (int n = 1; n <= Levels.Count; n++)
            {
                var s = new Session(n);
                s.Invincible = true;
                foreach (var d in s.Level.Dirt) d.Cleaned = true;
                s.Remaining = 0;
                s.Level.Enemies.Clear();
                s.SkipScene(); s.CageOpen = true;
                s.P = PState.At(s.Level.ArenaX + 300, 0);
                var c = new Controls();
                float t = 0;
                bool cornered = false;
                var rng = new Random(n);
                while (t < 400 && !s.BossDefeated)
                {
                    c.ClearPressed();
                    var b = s.Boss;
                    if (b != null)
                    {
                        float dx = b.X - s.P.X;
                        float want = 380;
                        c.Left = dx < -want - 60 || (Math.Abs(dx) < want - 200 && dx > 0);
                        c.Right = dx > want + 60 || (Math.Abs(dx) < want - 200 && dx <= 0);
                        if (s.P.X < s.Level.ArenaX + 200) cornered = true;
                        if (s.P.X > s.Level.ArenaX + 800) cornered = false;
                        if (cornered) { c.Left = false; c.Right = true; if (s.P.Grounded) c.UpP = true; }
                        // tap towards the boss so shots face it
                        if (!c.Left && !c.Right) { if (dx > 0 && s.P.Facing < 0) c.Right = true; if (dx < 0 && s.P.Facing > 0) c.Left = true; }
                        if (s.P.Grounded && rng.Next(30) == 0) c.UpP = true;
                        if (!s.P.Grounded && s.P.VY > -100 && s.P.Jumps == 1 && s.Ab.MaxJumps > 1 && b.Y < -250) c.UpP = true;
                        c.Up = !s.P.Grounded || c.UpP;
                        c.Shoot = true;
                    }
                    s.Update(App.Step, c);
                    t += App.Step;
                }
                Item up = s.Level.Items.Find(delegate(Item i) { return i.Kind == ItemKind.Upgrade; });
                if (s.BossDefeated && up != null)
                {
                    s.P = PState.At(up.X, up.Y);
                    c.Release(); c.UseP = true;
                    s.Update(App.Step, c);
                    s.SkipScene();
                }
                bool passed = s.BossDefeated && s.Complete;
                ok &= passed;
                Console.WriteLine("Boss {0} {1}: {2} after {3:0} s of constant fire; level complete = {4}; level score {5}",
                    n, Levels.BossNames[n - 1], s.BossDefeated ? "defeated" : "NOT defeated (hp " + (s.Boss == null ? -1 : s.Boss.HP) + ")", t, s.Complete, s.Result().Total);
            }
            Console.WriteLine(ok ? "ALL BOSSES PASSED" : "BOSS TEST FAILED");
            return ok ? 0 : 1;
        }

        // ------------------------------------------------------------ bonus stages
        /// <summary>Plays each bonus stage with simple inputs: they must finish, and the maze must be solvable.</summary>
        public static int MiniTest()
        {
            bool ok = true;
            for (int i = 0; i < MiniGame.Count; i++)
            {
                var m = MiniGame.Create(i);
                var c = new Controls();
                var rng = new Random(5);
                float t = 0;
                c.UseP = true;
                for (int k = 0; k < 100; k++) m.Update(App.Step, c);
                while (!m.Finished && t < 200)
                {
                    if (((int)(t / App.Step)) % 90 == 0) { c.Left = rng.Next(2) == 0; c.Right = !c.Left; c.Up = rng.Next(3) == 0; c.Down = !c.Up && rng.Next(3) == 0; }
                    c.ClearPressed();
                    c.UpP = rng.Next(60) == 0; c.Shoot = true;
                    m.Update(App.Step, c);
                    t += App.Step;
                }
                ok &= m.Finished;
                Console.WriteLine("Bonus {0} {1}: finished = {2} after {3:0} s, random-input score {4}", i + 1, m.Name, m.Finished, t, m.Score);
            }
            // maze: every fuse, crumb and the hatch must be connected to the start
            var maze = new WallMaze();
            var seen = new bool[WallMaze.Cols, WallMaze.Rows];
            var queue = new Queue<int[]>();
            queue.Enqueue(new[] { 1, 1 }); seen[1, 1] = true;
            while (queue.Count > 0)
            {
                var at = queue.Dequeue();
                foreach (var d in new[] { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } })
                {
                    int x = at[0] + d[0], y = at[1] + d[1];
                    if (maze.Wall[x, y] || seen[x, y]) continue;
                    seen[x, y] = true; queue.Enqueue(new[] { x, y });
                }
            }
            bool connected = seen[WallMaze.Cols - 2, WallMaze.Rows - 2];
            foreach (var f in maze.Fuses) connected &= seen[f[0], f[1]];
            ok &= connected;
            Console.WriteLine("Maze: fuses and hatch reachable = " + connected);
            Console.WriteLine(ok ? "ALL BONUS STAGES PASSED" : "BONUS TEST FAILED");
            return ok ? 0 : 1;
        }

        // ------------------------------------------------------------ screenshots
        public static int Screenshots(string dir)
        {
            Directory.CreateDirectory(dir);
            var form = new Form();
            form.ShowInTaskbar = false;
            var gl = new GlContext();
            gl.Create(form.Handle); // never shown: everything is drawn off screen
            var r = new Renderer();
            r.Init();
            const int w = 1920, h = 1080;
            var msaa = RenderTarget.Create(w, h, 4);
            var flat = RenderTarget.Create(w, h, 0);
            if (msaa == null || flat == null) throw new InvalidOperationException("Framebuffer objects are not available.");

            var app = new App(Path.Combine(dir, "test_scores.csv"));
            app.ViewW = w;
            Action<string> shot = delegate(string name)
            {
                GL.BindFramebuffer(GL.FRAMEBUFFER, msaa.Fbo);
                r.Begin(w, h);
                app.Draw(r);
                r.End();
                msaa.BlitTo(flat.Fbo);
                GL.BindFramebuffer(GL.FRAMEBUFFER, flat.Fbo);
                using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppRgb))
                {
                    var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
                    GL.ReadPixels(0, 0, w, h, GL.BGRA, GL.UNSIGNED_BYTE, data.Scan0);
                    bmp.UnlockBits(data);
                    bmp.RotateFlip(RotateFlipType.RotateNoneFlipY);
                    bmp.Save(Path.Combine(dir, name + ".png"), System.Drawing.Imaging.ImageFormat.Png);
                }
                GL.BindFramebuffer(GL.FRAMEBUFFER, 0);
            };
            var idle = new Controls();
            Action<float> wait = delegate(float seconds) { for (float t = 0; t < seconds; t += App.Step) app.Update(App.Step, idle); };

            wait(1.3f);
            shot("01_title");
            app.Go(Screen.HowTo); wait(0.5f); shot("02_howto");

            float[][] views =
            {
                new float[] { 1150, 2350, 5400, 16000 },
                new float[] { 2200, 7300, 11000, 17000 },
                new float[] { 2800, 7300, 12700, 16500 },
                new float[] { 2600, 8300, 13100, 17700 },
                new float[] { 5700, 9100, 12000, 16900 }
            };
            app.StartRun("TESTER");
            for (int n = 1; n <= Levels.Count; n++)
            {
                for (int v = 0; v < views[n - 1].Length; v++)
                {
                    app.StartLevel(n);
                    var s = app.Session;
                    s.Invincible = true;
                    s.SkipScene(); s.CageOpen = true;
                    s.BannerTime = v == 0 ? 2.5f : 0;
                    s.P = PState.At(views[n - 1][v], 0);
                    wait(0.9f);
                    s.BannerTime = 0;
                    shot("L" + n + "_view" + (v + 1));
                }
                // boss fight
                app.StartLevel(n);
                var b = app.Session;
                b.Invincible = true; b.BannerTime = 0; b.SkipScene(); b.CageOpen = true; b.HasPip = n == 2 || n == 3 || n == 5;
                foreach (var d in b.Level.Dirt) d.Cleaned = true;
                b.Remaining = 0;
                b.P = PState.At(b.Level.ArenaX + 350, 0);
                idle.Shoot = true;
                wait(n == 3 ? 5.2f : 3.4f);
                b.ToastTime = 0;
                shot("L" + n + "_boss");
                idle.Shoot = false;
            }

            app.StartLevel(2); app.Session.BannerTime = 0; app.Session.P = PState.At(560, 0); wait(1.5f); shot("80_meet");
            app.StartLevel(3); app.Session.SkipScene(); app.Session.BannerTime = 0; app.Session.P = PState.At(2800, 0); wait(0.5f);
            app.Session.StartScene(SceneKind.Loss);
            idle.UseP = true; wait(0.5f); app.Update(App.Step, idle); idle.UseP = false; wait(0.4f); idle.UseP = true; app.Update(App.Step, idle); idle.UseP = false; wait(1.2f); shot("81_loss");
            app.StartLevel(5); app.Session.P = PState.At(4780, 0); app.Session.BannerTime = 0; wait(1.5f); shot("82_return");

            app.StartLevel(1); app.Session.BannerTime = 0; app.Session.P = PState.At(1340, 0); wait(0.9f); shot("83_grime");
            for (int i = 0; i < MiniGame.Count; i++)
            {
                app.StartRun("TESTER");
                app.StartMini(i); wait(1.0f); shot("85_mini" + (i + 1) + "_intro");
                idle.UseP = true; app.Update(App.Step, idle); idle.UseP = false;
                if (i == 2) idle.Shoot = true;
                if (i == 3) idle.Right = true;
                wait(i == 1 ? 1.9f : 3.5f);
                shot("85_mini" + (i + 1) + "_play");
                idle.Shoot = idle.Right = false;
                if (i == 0 || i == 3) { wait(105); shot("85_mini" + (i + 1) + "_end"); } // the clock runs out
            }
            app.StartLevel(1); app.Session.BannerTime = 0; app.Session.Keys.Add(3); app.Session.P = PState.At(3960, 0); wait(0.9f); shot("86_base_key");
            app.StartLevel(1); app.Session.BannerTime = 0; app.Session.P = PState.At(4200, 0); wait(0.9f); shot("86b_base");
            app.StartLevel(1); app.Session.BannerTime = 0; app.Session.P = PState.At(9480, 0); wait(0.9f); shot("87_cola");
            app.StartLevel(1); app.Session.BannerTime = 0; app.Session.P = PState.At(8478, 0); idle.Down = true; wait(0.55f); shot("88_grime_tug"); wait(0.85f); shot("88b_wall_melting"); idle.Down = false;
            app.StartLevel(1); app.Session.BannerTime = 0; app.Session.P = PState.At(6350, 0); wait(0.9f); shot("89_chest_banner");
            app.StartLevel(1); app.Session.BannerTime = 0; app.Session.Level.Puzzles[0].Solved = true; app.Session.P = PState.At(6560, 0); wait(0.9f); shot("89b_chest_open");
            for (int n = 1; n <= 2; n++)
            {
                app.StartLevel(n); app.Session.BannerTime = 0; app.Session.SkipScene();
                foreach (var d in app.Session.Level.Dirt) d.Cleaned = true; app.Session.Remaining = 0;
                app.Session.P = PState.At(n == 1 ? 700 : 500, 0); wait(2.4f); shot("93_spotless" + n);
            }
            app.StartRun("TESTER");
            app.Session.DirtPoints = 2100; app.Session.Time = 260;
            app.FinishLevel(); wait(3.2f); shot("90_summary");
            for (int tier = 1; tier <= 4; tier++)
            {
                app.StartLevel(tier); app.Go(Screen.Upgrade); wait(2.2f); shot("91_upgrade" + (tier + 1));
            }
            for (int n = 2; n <= 5; n++) { app.StartLevel(n); app.Session.DirtPoints = 2000 * n; app.FinishLevel(); }
            app.Go(Screen.Final); wait(2); shot("92_final");
            gl.Destroy();
            Console.WriteLine("Screenshots written to " + dir);
            return 0;
        }
    }
}
