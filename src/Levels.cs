// The five hand-built levels. Heights ("h") are measured upwards from the floor.
using System;
using System.Collections.Generic;

namespace RoombaGame
{
    internal sealed class Builder
    {
        public readonly Level L = new Level();
        private readonly List<float[]> pits = new List<float[]>();
        private readonly List<float[]> slicks = new List<float[]>();
        private int seed = 1;

        public Builder(int number, string name, string tagline, Theme theme, float parTime)
        {
            L.Number = number; L.Name = name; L.Tagline = tagline; L.Theme = theme; L.ParTime = parTime;
        }

        private Block Add(float x, float y, float w, float h, Style s, bool oneWay)
        {
            var b = new Block();
            b.X = x; b.Y = y; b.W = w; b.H = h; b.Style = s; b.OneWay = oneWay;
            L.Blocks.Add(b);
            return b;
        }

        /// <summary>Furniture standing on the floor.</summary>
        public Block Solid(float x, float h, float w, Style s) { return Add(x, -h, w, h, s, false); }
        public Block Box(float x, float top, float w, float height, Style s) { return Add(x, -top, w, height, s, false); }
        public Block Ledge(float x, float h, float w, Style s) { return Add(x, -h, w, 24, s, true); }

        public void Spring(float x, float h, float w)
        {
            var b = Add(x, -h, w, 34, L.Theme == Theme.Bathroom ? Style.Bubble : Style.Cushion, true);
            b.Spring = true;
        }

        public Block Crumble(float x, float h, float w)
        {
            var b = Add(x, -h, w, 24, L.Theme == Theme.Bathroom ? Style.Soap : Style.Beam, true);
            b.Crumbles = true;
            return b;
        }

        public void Move(float x, float h, float w, float dx, float dh, float period, float phase, Style s)
        {
            var m = new Mover();
            m.Block = new Block();
            m.Block.X = x; m.Block.Y = -h; m.Block.W = w; m.Block.H = 24; m.Block.Style = s; m.Block.OneWay = true;
            m.BaseX = x; m.BaseY = -h; m.DX = dx; m.DY = dh; m.Period = period; m.Phase = phase;
            m.PrevX = x; m.PrevY = -h;
            L.Movers.Add(m);
        }

        public void Pit(float x, float w, HazardKind kind)
        {
            pits.Add(new[] { x, x + w });
            var h = new Hazard();
            h.X = x; h.Y = 46; h.W = w; h.H = Level.FloorDepth + 60; h.Kind = kind;
            L.Hazards.Add(h);
        }

        public void Slick(float x, float w) { slicks.Add(new[] { x, x + w }); }

        public void Burner(float x, float h, float w, float on, float off, float phase)
        {
            var z = new Hazard();
            z.X = x; z.Y = -h - 70; z.W = w; z.H = 70; z.Kind = HazardKind.Fire; z.On = on; z.Off = off; z.Phase = phase;
            L.Hazards.Add(z);
        }

        public void Vent(float x, float h, float w, float height)
        {
            var u = new Updraft();
            u.X = x; u.Y = -height; u.W = w; u.H = height - h + 10;
            L.Updrafts.Add(u);
        }

        public void Gate(float x, int id)
        {
            var b = Add(x, Level.CeilingY, 60, -Level.CeilingY, id == Level.BossGate ? Style.BossGate : Style.Gate, false);
            b.GateId = id;
        }

        private void AddDirt(DirtKind kind, float x, float y, float width)
        {
            var d = new Dirt();
            d.Kind = kind; d.X = x; d.Y = y; d.Width = width; d.Seed = seed++;
            switch (kind)
            {
                case DirtKind.Pile: d.Units = 4; d.Points = 40; break;
                case DirtKind.Web: d.Units = 0; d.Points = 60; break;
                case DirtKind.Stain: d.Units = 0; d.Points = 60; break;
                case DirtKind.Grime: d.Units = 20; d.Points = 80; break;
                default: d.Units = 1; d.Points = 10; break;
            }
            L.Dirt.Add(d);
        }

        private void Row(DirtKind kind, float x0, float x1, float h, int n)
        {
            for (int i = 0; i < n; i++)
                AddDirt(kind, n == 1 ? x0 : x0 + (x1 - x0) * i / (n - 1), -h - 8, 0);
        }

        public void Dust(float x0, float x1, float h, int n) { Row(DirtKind.Dust, x0, x1, h, n); }
        public void Crumbs(float x0, float x1, float h, int n) { Row(DirtKind.Crumb, x0, x1, h, n); }
        public void On(Block b, DirtKind kind, int n)
        {
            for (int i = 0; i < n; i++) AddDirt(kind, b.X + b.W * (i + 0.5f) / n, b.Y - 8, 0);
        }
        public void Pile(float x, float h) { AddDirt(DirtKind.Pile, x, -h - 14, 0); }
        public void Web(float x, float h) { AddDirt(DirtKind.Web, x, -h, 0); }
        public void Stain(float x, float h, float w) { AddDirt(DirtKind.Stain, x, -h, w); }

        /// <summary>Stuck floor dirt that only turbo suction removes. It holds up a goo wall, floor to ceiling,
        /// that closes the way until it is gone. Nothing may reach into the wall's strip, x + 40 to x + 100.</summary>
        public void Grime(float x)
        {
            AddDirt(DirtKind.Grime, x, 0, 100);
            var wall = Add(x + 40, Level.CeilingY, 60, -Level.CeilingY, Style.Goo, false);
            wall.GateId = L.Dirt[L.Dirt.Count - 1].GateId = 200 + L.Dirt.Count;
        }

        /// <summary>Raises a lock's sum banner until it hides no shelf, dirt or item.</summary>
        private void PlaceBanner(Puzzle p)
        {
            float half = 90 + 50 * p.Count;
            p.DisplayY = p.GateId == 0 ? -250 : -330;
            while (p.DisplayY > -600 && Hides(p.DisplayX - half, p.DisplayY - 55, p.DisplayX + half, p.DisplayY + 81)) p.DisplayY -= 10;
        }

        private bool Hides(float x0, float y0, float x1, float y1)
        {
            foreach (var b in L.Blocks)
                if (b.Style != Style.Floor && b.GateId == 0 && b.X < x1 && b.Right > x0 && b.Y < y1 && b.Bottom > y0) return true;
            foreach (var d in L.Dirt)
                if (d.X + 30 > x0 && d.X - 30 < x1 && d.Y + 30 > y0 && d.Y - 30 < y1) return true;
            foreach (var it in L.Items)
                if (it.X + 45 > x0 && it.X - 45 < x1 && it.Y > y0 && it.Y - 110 < y1) return true;
            return false;
        }

        private Item AddItem(ItemKind kind, float x, float h, int id)
        {
            var it = new Item();
            it.Kind = kind; it.X = x; it.Y = -h; it.Id = id;
            L.Items.Add(it);
            return it;
        }

        public void Dock(float x) { AddItem(ItemKind.Dock, x, 0, 0); }
        public void Switch(float x, float h, int id) { AddItem(ItemKind.Switch, x, h, id); }
        public void Key(float x, float h, int id) { AddItem(ItemKind.Key, x, h, id); }
        public void Lock(float x, int id) { AddItem(ItemKind.Lock, x, 0, id); }
        public void Sock(float x, float h) { AddItem(ItemKind.Sock, x, h, 0); }
        public void Battery(float x, float h) { AddItem(ItemKind.Battery, x, h, 0); }
        public void Sign(float x, string text) { AddItem(ItemKind.Sign, x, 0, 0).Text = text; }

        public void Foe(EnemyKind kind, float x, float h) { L.Enemies.Add(Enemy.Create(kind, x, h)); }

        /// <summary>Door that opens when `count` of the tiles 1..5 add up to `target`.
        /// spots = five (x, height) pairs, for tiles 1, 2, 3, 4, 5 in that order.</summary>
        public void NumberDoor(float gateX, int target, int count, params float[] spots)
        {
            var p = NumberPuzzle(target, count, spots);
            p.GateId = 20 + p.Id;
            p.DisplayX = gateX - 170;
            Gate(gateX, p.GateId);
        }

        /// <summary>Optional bonus chest with its own number lock.</summary>
        public void NumberChest(float chestX, int target, int count, params float[] spots)
        {
            var p = NumberPuzzle(target, count, spots);
            p.DisplayX = chestX;
            AddItem(ItemKind.Chest, chestX, 0, p.Id);
        }

        private Puzzle NumberPuzzle(int target, int count, float[] spots)
        {
            var p = new Puzzle();
            p.Id = L.Puzzles.Count; p.Target = target; p.Count = count;
            for (int v = 1; v <= 5; v++)
            {
                var tile = AddItem(ItemKind.Number, spots[(v - 1) * 2], spots[(v - 1) * 2 + 1], p.Id);
                tile.Value = v;
                p.Tiles.Add(tile);
            }
            L.Puzzles.Add(p);
            return p;
        }

        /// <summary>Locked boss door followed by a one-screen arena. Call last.</summary>
        public Level BossDoor(float x)
        {
            Gate(x, Level.BossGate);
            L.ArenaX = x + 60;
            L.Width = L.ArenaX + L.ArenaW;
            Ledge(L.ArenaX + 200, 170, 300, Style.Shelf);
            Ledge(L.ArenaX + 1420, 170, 300, Style.Shelf);
            if (L.Number >= 3) Ledge(L.ArenaX + 800, 380, 320, Style.Shelf);
            BuildFloor();
            foreach (var p in L.Puzzles) PlaceBanner(p);
            L.BuildIndex();
            return L;
        }

        private static bool Inside(List<float[]> ranges, float x)
        {
            foreach (var r in ranges) if (x > r[0] && x < r[1]) return true;
            return false;
        }

        private void BuildFloor()
        {
            var cuts = new List<float> { 0, L.Width };
            foreach (var p in pits) { cuts.Add(p[0]); cuts.Add(p[1]); }
            foreach (var p in slicks) { cuts.Add(p[0]); cuts.Add(p[1]); }
            cuts.Sort();
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                float a = cuts[i], b = cuts[i + 1], mid = (a + b) / 2;
                if (b - a < 1 || Inside(pits, mid)) continue;
                var f = Add(a, 0, b - a, Level.FloorDepth, Style.Floor, false);
                f.Slippery = Inside(slicks, mid);
            }
        }
    }

    internal static class Levels
    {
        public const int Count = 5;

        public static readonly string[] Names = { "The Living Room", "The Kitchen", "Bathroom & Laundry", "The Garage", "The Attic" };
        public static readonly string[] BossNames = { "KING DUST BUNNY", "CHEF GLOOP", "THE HAIRBALL", "QUEEN WEBSTER", "THE DUST OVERLORD" };

        public static Level Build(int number)
        {
            switch (number)
            {
                case 1: return Living();
                case 2: return Kitchen();
                case 3: return Bathroom();
                case 4: return Garage();
                default: return Attic();
            }
        }

        // ------------------------------------------------------------------ 1
        private static Level Living()
        {
            var b = new Builder(1, Names[0], "Popcorn everywhere, and something fluffy is growing...", Theme.Living, 300);
            // first steps
            b.Sign(280, "LEFT / RIGHT drive the Roomba.  UP jumps (hold it to jump higher).");
            b.Dust(440, 900, 0, 6);
            b.Sign(820, "Drive over dirt to vacuum it up. Every last speck must go!");
            b.On(b.Ledge(1050, 130, 320, Style.Table), DirtKind.Crumb, 5);
            b.Pile(1550, 0);
            b.Sign(1190, "Purple GRIME seals the way! Stand on it and HOLD DOWN for turbo suction.");
            b.Grime(1340); b.Grime(8480); b.Grime(14000);
            // sofa and cushions
            b.On(b.Solid(1850, 120, 520, Style.Sofa), DirtKind.Dust, 7);
            b.On(b.Ledge(1720, 280, 220, Style.Shelf), DirtKind.Crumb, 3);
            b.Spring(2480, 40, 150);
            b.On(b.Ledge(2520, 440, 320, Style.Shelf), DirtKind.Dust, 4);
            b.Sock(2800, 440);
            b.Sign(2900, "SPACE shoots lint pellets. Land on a cushion to bounce very high.");
            b.Dust(2750, 3600, 0, 8);
            b.Foe(EnemyKind.DustBunny, 3250, 0); b.Foe(EnemyKind.DustBunny, 3680, 0);
            b.Pile(3450, 0);
            // first dock
            b.Sign(3830, "Home base: press ENTER to empty your dust bin, recharge and save. They are rare, so watch the bin!");
            b.Dock(3960);
            // bookshelf climb
            b.On(b.Ledge(4450, 150, 260, Style.Book), DirtKind.Crumb, 3);
            b.On(b.Ledge(4800, 300, 260, Style.Book), DirtKind.Crumb, 3);
            b.On(b.Ledge(4450, 450, 260, Style.Book), DirtKind.Dust, 3);
            b.On(b.Ledge(4820, 600, 320, Style.Book), DirtKind.Dust, 4);
            b.On(b.Ledge(5250, 600, 620, Style.Shelf), DirtKind.Dust, 8);
            b.Sock(5835, 600);
            b.On(b.Ledge(5560, 770, 220, Style.Shelf), DirtKind.Crumb, 3);
            b.Battery(5620, 770);
            b.Sign(5450, "COBWEBS cannot be vacuumed. Jump and SHOOT them!");
            b.Web(6000, 830);
            b.On(b.Ledge(6050, 430, 260, Style.Book), DirtKind.Crumb, 3);
            b.On(b.Ledge(6450, 260, 260, Style.Book), DirtKind.Dust, 3);
            b.Sign(5000, "DOWN on a thin shelf drops through it. Hold DOWN on the floor for TURBO suction.");
            b.Dust(4300, 6600, 0, 14);
            b.Foe(EnemyKind.DustBunny, 5200, 0); b.Foe(EnemyKind.DustBunny, 6300, 0);
            b.Foe(EnemyKind.Moth, 5400, 330);
            b.Pile(6750, 0);
            // switch and gate
            b.Sign(7350, "That door is shut. Find the switch and press ENTER.");
            b.On(b.Ledge(7500, 160, 220, Style.Table), DirtKind.Crumb, 2);
            b.On(b.Ledge(7760, 320, 170, Style.Shelf), DirtKind.Crumb, 2);
            b.On(b.Solid(7980, 330, 280, Style.Wood), DirtKind.Dust, 4);
            b.Switch(8180, 330, 2);
            b.On(b.Ledge(8310, 170, 200, Style.Table), DirtKind.Crumb, 2);
            b.Dust(7180, 7880, 0, 7); b.Dust(8550, 8800, 0, 3);
            b.Pile(8680, 0);
            b.Foe(EnemyKind.Moth, 7600, 430);
            b.Foe(EnemyKind.DustBunny, 8600, 0);
            b.Gate(8900, 2);
            // spilled cola
            b.Sign(9420, "Careful: Roombas and spilled cola do not mix.");
            b.Pit(9600, 240, HazardKind.Cola);
            b.Dust(9920, 10150, 0, 3);
            b.Pit(10250, 700, HazardKind.Cola);
            b.Move(10250, 0, 220, 480, 0, 5.5f, 0, Style.Table);
            b.On(b.Ledge(10450, 170, 260, Style.Shelf), DirtKind.Crumb, 5);
            b.Dust(11020, 11500, 0, 6);
            b.Web(11180, 330);
            b.Foe(EnemyKind.Moth, 10600, 390);
            b.Foe(EnemyKind.DustBunny, 11350, 0);
            // the locked door
            b.Dock(11720);
            b.Sign(11900, "The next door is locked. Something shiny glitters up high...");
            b.On(b.Ledge(12100, 160, 240, Style.Wood), DirtKind.Crumb, 3);
            b.On(b.Ledge(12420, 320, 220, Style.Wood), DirtKind.Crumb, 3);
            b.On(b.Ledge(12100, 480, 240, Style.Shelf), DirtKind.Dust, 3);
            b.On(b.Ledge(12500, 620, 380, Style.Shelf), DirtKind.Dust, 4);
            b.Key(12800, 620, 3);
            b.Dust(12000, 13250, 0, 13);
            b.Foe(EnemyKind.DustBunny, 12300, 0); b.Foe(EnemyKind.DustBunny, 13000, 0);
            b.Foe(EnemyKind.Moth, 12750, 330);
            b.Pile(12200, 0); b.Pile(13150, 0);
            b.Lock(13390, 3);
            b.Gate(13480, 3);
            // movie night mess
            b.On(b.Solid(14250, 120, 420, Style.Sofa), DirtKind.Crumb, 8);
            b.On(b.Ledge(14750, 250, 220, Style.Table), DirtKind.Crumb, 3);
            b.On(b.Ledge(15050, 400, 220, Style.Shelf), DirtKind.Dust, 3);
            b.On(b.Ledge(15380, 550, 320, Style.Shelf), DirtKind.Dust, 4);
            b.Sock(15650, 550);
            b.Web(14900, 640);
            b.Spring(15900, 40, 150);
            b.On(b.Ledge(15980, 450, 300, Style.Shelf), DirtKind.Crumb, 5);
            b.Dust(13950, 14180, 0, 3); b.Dust(14750, 16500, 0, 16);
            b.Foe(EnemyKind.DustBunny, 15000, 0); b.Foe(EnemyKind.DustBunny, 15700, 0); b.Foe(EnemyKind.DustBunny, 16300, 0);
            b.Foe(EnemyKind.Moth, 15200, 250); b.Foe(EnemyKind.Moth, 16100, 320);
            b.Pile(15420, 0); b.Pile(16180, 0);
            // number locks: a bonus chest by the bookshelf and a door before the boss
            b.Sign(4560, "BONUS CHEST: press ENTER on TWO number tiles that add up to 8.");
            b.NumberChest(6600, 8, 2, 5650, 0, 4600, 0, 6000, 0, 4950, 0, 5300, 0);
            b.Sign(15060, "NUMBER LOCK ahead: press ENTER on TWO tiles that add up to 5.");
            b.NumberDoor(16560, 5, 2, 15500, 0, 16130, 0, 15800, 0, 15220, 0, 16420, 0);
            // the last dock
            b.Dock(16720);
            b.Sign(16920, "The boss door opens when the room is 100% clean. Follow the arrow to missed dirt.");
            return b.BossDoor(17150);
        }

        // ------------------------------------------------------------------ 2
        private static Level Kitchen()
        {
            var b = new Builder(2, Names[1], "Grease, crumbs and very confident ants.", Theme.Kitchen, 330);
            b.Sign(280, "NEW: Side Brushes! Much wider suction, more speed and battery.");
            b.Crumbs(450, 1700, 0, 14);
            b.On(b.Ledge(850, 160, 320, Style.Counter), DirtKind.Crumb, 5);
            b.Foe(EnemyKind.Ant, 1300, 0); b.Foe(EnemyKind.Ant, 1650, 0);
            b.Grime(1150); b.Grime(8310); b.Grime(11600); b.Grime(12350);
            // stove tops
            b.Sign(1780, "Watch the stove flames! They sputter just before they flare.");
            b.On(b.Solid(1950, 150, 620, Style.Counter), DirtKind.Crumb, 8);
            b.Burner(2180, 150, 150, 1.1f, 1.9f, 0);
            b.On(b.Ledge(2650, 300, 260, Style.Shelf), DirtKind.Crumb, 4);
            b.On(b.Ledge(3000, 440, 300, Style.Shelf), DirtKind.Dust, 4);
            b.Sock(3260, 440);
            b.On(b.Solid(3400, 150, 500, Style.Counter), DirtKind.Crumb, 6);
            b.Burner(3580, 150, 140, 1.2f, 1.8f, 1.5f);
            b.Dust(2650, 3300, 0, 7);
            b.Foe(EnemyKind.Roach, 2900, 0); b.Foe(EnemyKind.Fly, 3150, 300); b.Foe(EnemyKind.Ant, 4050, 0);
            b.Pile(3100, 0);
            // the overflowing sink
            b.Sign(4440, "The sink overflowed. Stay dry!");
            b.Pit(4650, 260, HazardKind.Water);
            b.Dust(5000, 5150, 0, 2);
            b.Pit(5250, 800, HazardKind.Water);
            b.Move(5250, 0, 220, 580, 0, 5.5f, 0, Style.Drawer);
            b.On(b.Ledge(5500, 170, 240, Style.Drawer), DirtKind.Crumb, 4);
            b.On(b.Ledge(5820, 330, 240, Style.Drawer), DirtKind.Crumb, 4);
            b.Web(6250, 370);
            b.Foe(EnemyKind.Fly, 5700, 440);
            b.Dock(6300);
            // fridge mountain
            b.Sign(6450, "The pantry is locked. The key is on top of the fridge, naturally.");
            b.On(b.Ledge(6550, 160, 220, Style.Drawer), DirtKind.Crumb, 3);
            b.On(b.Ledge(6820, 320, 220, Style.Drawer), DirtKind.Crumb, 3);
            b.On(b.Ledge(6500, 470, 220, Style.Drawer), DirtKind.Crumb, 3);
            b.On(b.Ledge(6830, 560, 220, Style.Shelf), DirtKind.Dust, 3);
            b.On(b.Solid(7150, 570, 320, Style.Fridge), DirtKind.Crumb, 5);
            b.Key(7380, 570, 1);
            b.On(b.Ledge(7560, 420, 200, Style.Drawer), DirtKind.Crumb, 2);
            b.On(b.Ledge(7760, 280, 200, Style.Drawer), DirtKind.Crumb, 2);
            b.On(b.Ledge(7540, 140, 200, Style.Drawer), DirtKind.Crumb, 2);
            b.Dust(6500, 7050, 0, 6); b.Foe(EnemyKind.Roach, 6900, 0);
            b.Dust(8220, 9300, 0, 11);
            b.Foe(EnemyKind.Roach, 8400, 0); b.Foe(EnemyKind.Ant, 8800, 0); b.Foe(EnemyKind.Ant, 9100, 0); b.Foe(EnemyKind.Fly, 8600, 350);
            b.Pile(8260, 0); b.Pile(9180, 0);
            b.Lock(9500, 1);
            b.Gate(9600, 1);
            // pantry shelves and a switch
            b.On(b.Ledge(10300, 150, 420, Style.Table), DirtKind.Crumb, 6);
            b.On(b.Ledge(10850, 300, 300, Style.Table), DirtKind.Crumb, 4);
            b.On(b.Ledge(10400, 450, 300, Style.Shelf), DirtKind.Dust, 4);
            b.On(b.Ledge(10900, 590, 440, Style.Shelf), DirtKind.Crumb, 5);
            b.Switch(11260, 590, 4);
            b.Dust(10150, 11800, 0, 14);
            b.Foe(EnemyKind.Roach, 10700, 0); b.Foe(EnemyKind.Roach, 11400, 0); b.Foe(EnemyKind.Fly, 11100, 420); b.Foe(EnemyKind.Ant, 11650, 0);
            b.Pile(10950, 0); b.Web(10150, 520);
            b.Sign(11600, "Shut tight. There is a switch somewhere up in the shelves.");
            b.Gate(11950, 4);
            // cooking gauntlet
            b.Dock(12200);
            b.On(b.Solid(12500, 140, 360, Style.Counter), DirtKind.Crumb, 5);
            b.Burner(12600, 140, 150, 1.0f, 1.6f, 0.4f);
            b.Pit(13050, 900, HazardKind.Water);
            b.Move(13050, 0, 200, 250, 0, 4.2f, 0, Style.Drawer);
            b.Move(13560, 0, 200, 190, 0, 3.6f, 0.5f, Style.Drawer);
            b.On(b.Ledge(13360, 170, 200, Style.Drawer), DirtKind.Crumb, 3);
            b.Move(14150, 0, 220, 0, 420, 7f, 0, Style.Drawer); // dumbwaiter
            b.On(b.Ledge(14450, 420, 420, Style.Shelf), DirtKind.Crumb, 6);
            b.Sock(14820, 420);
            b.Dust(14100, 14900, 0, 7);
            b.Foe(EnemyKind.Ant, 14650, 0); b.Foe(EnemyKind.Fly, 14300, 300);
            // the great crumb plain
            b.Crumbs(15300, 17300, 0, 26);
            b.On(b.Ledge(15500, 160, 260, Style.Counter), DirtKind.Crumb, 4);
            b.On(b.Ledge(15850, 300, 260, Style.Counter), DirtKind.Crumb, 4);
            b.On(b.Ledge(16200, 440, 300, Style.Shelf), DirtKind.Dust, 4);
            b.Sock(16460, 440);
            b.Web(16750, 520);
            b.Pile(15700, 0); b.Pile(16400, 0); b.Pile(17000, 0);
            b.Foe(EnemyKind.Roach, 15900, 0); b.Foe(EnemyKind.Roach, 16700, 0); b.Foe(EnemyKind.Ant, 17100, 0);
            b.Foe(EnemyKind.Fly, 16000, 390); b.Foe(EnemyKind.Fly, 17000, 300);
            // number locks
            b.NumberChest(9300, 10, 3, 8650, 0, 8250, 0, 9050, 0, 8450, 0, 8850, 0);
            b.Sign(15250, "NUMBER LOCK: THREE tiles that add up to 9 open the door.");
            b.NumberDoor(17360, 9, 3, 15450, 0, 15990, 300, 16900, 0, 15640, 160, 16300, 440);
            b.Dock(17500);
            b.Sign(17660, "Spotless kitchen = open door. The chef is waiting...");
            return b.BossDoor(17900);
        }

        // ------------------------------------------------------------------ 3
        private static Level Bathroom()
        {
            var b = new Builder(3, Names[2], "Bubbles, drips and a drain that growls.", Theme.Bathroom, 370);
            b.Sign(280, "NEW: Turbo Jets! Press UP again in mid-air to double jump.");
            b.Dust(450, 1900, 0, 14);
            b.On(b.Ledge(800, 310, 300, Style.Tile), DirtKind.Crumb, 5);
            b.On(b.Ledge(1300, 560, 320, Style.Shelf), DirtKind.Dust, 5);
            b.Foe(EnemyKind.Bubble, 1200, 250); b.Foe(EnemyKind.Lint, 1750, 0);
            b.Grime(1590); b.Grime(4100); b.Grime(8050); b.Grime(11550);
            // bathtub
            b.Sign(2000, "Cross the bath: bounce on the bubbles or ride the raft.");
            b.Solid(2200, 130, 100, Style.Tub);
            b.Pit(2300, 1300, HazardKind.Water);
            b.Solid(3600, 130, 100, Style.Tub);
            b.Spring(2440, 90, 150); b.Spring(2860, 90, 150); b.Spring(3280, 90, 150);
            b.Move(2320, 40, 200, 1050, 0, 9f, 0, Style.Soap);
            b.On(b.Ledge(2650, 420, 260, Style.Soap), DirtKind.Dust, 4);
            b.On(b.Ledge(3100, 540, 220, Style.Soap), DirtKind.Crumb, 3);
            b.Sock(3290, 540);
            b.Web(2950, 720);
            b.Foe(EnemyKind.Bubble, 2700, 300); b.Foe(EnemyKind.Bubble, 3420, 320);
            // laundry
            b.On(b.Solid(4500, 260, 300, Style.Washer), DirtKind.Crumb, 4);
            b.On(b.Solid(5150, 260, 300, Style.Washer), DirtKind.Crumb, 4);
            b.On(b.Ledge(4850, 450, 240, Style.Shelf), DirtKind.Dust, 4);
            b.On(b.Solid(5800, 260, 300, Style.Washer), DirtKind.Crumb, 4);
            b.Dust(4200, 4430, 0, 3); b.Dust(4860, 5090, 0, 3); b.Dust(5510, 5740, 0, 3); b.Dust(6160, 6500, 0, 4);
            b.Foe(EnemyKind.Lint, 4980, 0); b.Foe(EnemyKind.Lint, 5620, 0); b.Foe(EnemyKind.Spitter, 5340, 260);
            b.Pile(6280, 0);
            b.Dock(6600);
            // shower tower
            b.Sign(6750, "The drain gate is stuck. Its switch is at the top of the shower.");
            b.On(b.Ledge(6900, 300, 280, Style.Pipe), DirtKind.Dust, 4);
            b.On(b.Ledge(7300, 560, 280, Style.Pipe), DirtKind.Dust, 4);
            b.On(b.Ledge(6900, 820, 280, Style.Pipe), DirtKind.Dust, 4);
            b.On(b.Ledge(7300, 1040, 460, Style.Tile), DirtKind.Crumb, 6);
            b.Switch(7690, 1040, 5);
            b.Web(6650, 960);
            b.Sock(7000, 820);
            b.Dust(6850, 8500, 0, 14);
            b.Foe(EnemyKind.Bubble, 7150, 450); b.Foe(EnemyKind.Bubble, 7500, 800); b.Foe(EnemyKind.Spitter, 8120, 0);
            b.Pile(7900, 0); b.Pile(8380, 0);
            b.Gate(8700, 5);
            // dripping pipes
            b.Pit(9250, 380, HazardKind.Water);
            b.On(b.Ledge(9750, 290, 220, Style.Pipe), DirtKind.Dust, 3);
            b.Dust(9750, 10100, 0, 4);
            b.Pit(10250, 420, HazardKind.Water);
            b.On(b.Ledge(10340, 220, 260, Style.Pipe), DirtKind.Crumb, 3);
            b.Dust(10850, 11400, 0, 7);
            b.On(b.Ledge(10900, 330, 300, Style.Shelf), DirtKind.Dust, 4);
            b.On(b.Ledge(11250, 600, 300, Style.Shelf), DirtKind.Crumb, 4);
            b.Foe(EnemyKind.Spitter, 11180, 0); b.Foe(EnemyKind.Bubble, 9450, 250); b.Foe(EnemyKind.Bubble, 10450, 420); b.Foe(EnemyKind.Lint, 10950, 0);
            // soap bar crossing
            b.Dock(11700);
            b.Sign(11900, "Old soap bars crumble. Keep moving!");
            b.Pit(12100, 1560, HazardKind.Water);
            b.On(b.Crumble(12200, 0, 180), DirtKind.Dust, 2);
            b.On(b.Crumble(12540, 0, 180), DirtKind.Dust, 2);
            b.On(b.Crumble(12880, 0, 180), DirtKind.Dust, 2);
            b.On(b.Crumble(13220, 0, 180), DirtKind.Dust, 2);
            b.On(b.Ledge(12500, 300, 200, Style.Soap), DirtKind.Dust, 3);
            b.On(b.Ledge(12900, 560, 300, Style.Soap), DirtKind.Dust, 3);
            b.Key(13120, 560, 6);
            b.Web(13500, 620);
            b.Dust(13800, 14100, 0, 4);
            b.Lock(14250, 6);
            b.Gate(14350, 6);
            // spin cycle
            b.On(b.Solid(14900, 250, 280, Style.Washer), DirtKind.Crumb, 4);
            b.On(b.Ledge(15300, 500, 300, Style.Shelf), DirtKind.Dust, 5);
            b.On(b.Solid(15750, 250, 280, Style.Washer), DirtKind.Crumb, 4);
            b.On(b.Ledge(16150, 480, 260, Style.Shelf), DirtKind.Dust, 4);
            b.On(b.Ledge(16550, 720, 320, Style.Shelf), DirtKind.Dust, 5);
            b.Sock(16830, 720);
            b.Dust(15230, 15700, 0, 6); b.Dust(16080, 17300, 0, 13);
            b.Foe(EnemyKind.Lint, 15500, 0); b.Foe(EnemyKind.Lint, 16550, 0); b.Foe(EnemyKind.Spitter, 15900, 250);
            b.Foe(EnemyKind.Bubble, 16100, 380); b.Foe(EnemyKind.Bubble, 17100, 300);
            b.Pile(15620, 0); b.Pile(16850, 0); b.Pile(17250, 0);
            b.Web(17150, 560);
            // number locks
            b.NumberChest(8500, 6, 3, 7600, 0, 8200, 0, 7000, 0, 7300, 0, 7900, 0);
            b.Sign(14800, "NUMBER LOCK: THREE tiles that add up to 12. Look high!");
            b.NumberDoor(17420, 12, 3, 15040, 250, 15420, 500, 15880, 250, 16280, 480, 16700, 720);
            b.Dock(17550);
            b.Sign(17720, "Something is gurgling behind that door.");
            return b.BossDoor(17950);
        }

        // ------------------------------------------------------------------ 4
        private static Level Garage()
        {
            var b = new Builder(4, Names[3], "Oil stains, cobwebs and eight very long legs.", Theme.Garage, 410);
            b.Sign(280, "NEW: Hydro Tank! Water shots wash stains. Driving over a stain mops it too.");
            b.Stain(700, 0, 130); b.Stain(1150, 0, 150);
            b.Dust(420, 1800, 0, 10);
            b.On(b.Ledge(1300, 300, 300, Style.Metal), DirtKind.Dust, 4);
            b.Sign(1550, "Cobwebs can only be cleaned by shooting them.");
            b.Web(1820, 420);
            b.Foe(EnemyKind.Toy, 1650, 0); b.Foe(EnemyKind.Rat, 2050, 0);
            b.Grime(1950); b.Grime(6300); b.Grime(8790); b.Grime(12830); b.Grime(17150);
            // the car
            b.Solid(2300, 150, 760, Style.Car);
            b.Box(2470, 300, 400, 150, Style.Car);
            b.Stain(2385, 150, 120);
            b.Stain(2670, 300, 180);
            b.Dust(2920, 3030, 150, 3);
            b.Dust(2500, 2840, 300, 4);
            b.On(b.Ledge(3200, 450, 300, Style.Metal), DirtKind.Crumb, 4);
            b.Sock(3470, 450);
            b.Web(3150, 660);
            b.Dust(3150, 3800, 0, 6);
            b.Foe(EnemyKind.Rat, 3500, 0); b.Foe(EnemyKind.Spider, 3380, 720);
            b.Stain(3700, 0, 140);
            // workbench and lift
            b.Move(4500, 0, 240, 0, 480, 7f, 0, Style.Metal);
            b.Ledge(4850, 480, 700, Style.Metal);
            b.Stain(5000, 480, 140); b.Stain(5390, 480, 140); b.Dust(5140, 5250, 480, 3);
            b.Web(5750, 600);
            b.On(b.Ledge(5700, 240, 260, Style.Metal), DirtKind.Crumb, 3);
            b.Dust(4900, 6450, 0, 14);
            b.Foe(EnemyKind.Toy, 5200, 0); b.Foe(EnemyKind.Toy, 5450, 480); b.Foe(EnemyKind.Spider, 6150, 560); b.Foe(EnemyKind.Rat, 6100, 0);
            b.Pile(6000, 0); b.Stain(6620, 0, 150);
            b.Dock(6900);
            // tyre towers
            b.Sign(7060, "The roll-up door is down. Its button is on the top rack.");
            b.On(b.Solid(7300, 170, 150, Style.Tire), DirtKind.Crumb, 2);
            b.On(b.Solid(7700, 340, 150, Style.Tire), DirtKind.Crumb, 2);
            b.On(b.Solid(8100, 510, 150, Style.Tire), DirtKind.Crumb, 2);
            b.Ledge(8400, 640, 420, Style.Metal);
            b.Stain(8530, 640, 130);
            b.Switch(8750, 640, 7);
            b.On(b.Ledge(8450, 330, 300, Style.Metal), DirtKind.Dust, 4);
            b.Web(7900, 780);
            b.Dust(7490, 7660, 0, 3); b.Dust(7890, 8060, 0, 3); b.Dust(8300, 8950, 0, 8);
            b.Foe(EnemyKind.Spider, 7570, 720); b.Foe(EnemyKind.Rat, 8600, 0); b.Foe(EnemyKind.Toy, 8550, 330);
            b.Gate(9100, 7);
            // oil alley
            b.Sign(9520, "Oil! Very slippery.");
            b.Slick(9600, 1100);
            b.Dust(9700, 10600, 0, 9);
            b.Stain(9900, 0, 160); b.Stain(10420, 0, 160);
            b.Pit(10950, 400, HazardKind.Oil);
            b.On(b.Ledge(11050, 220, 200, Style.Metal), DirtKind.Dust, 3);
            b.Dust(11500, 11900, 0, 5);
            b.On(b.Ledge(11400, 420, 300, Style.Metal), DirtKind.Crumb, 4);
            b.Web(11950, 500);
            b.Foe(EnemyKind.Rat, 10100, 0); b.Foe(EnemyKind.Rat, 10600, 0); b.Foe(EnemyKind.Toy, 11700, 0); b.Foe(EnemyKind.Spider, 10200, 560);
            b.Pile(11880, 0);
            b.Dock(12150);
            // rafters
            b.Sign(12350, "Locked tool cage. The key is way up in the rafters.");
            b.On(b.Ledge(12600, 300, 260, Style.Metal), DirtKind.Crumb, 3);
            b.On(b.Ledge(13000, 580, 260, Style.Metal), DirtKind.Crumb, 3);
            b.On(b.Ledge(12600, 850, 260, Style.Metal), DirtKind.Dust, 3);
            b.On(b.Ledge(13050, 1060, 420, Style.Beam), DirtKind.Dust, 4);
            b.Key(13400, 1060, 8);
            b.Web(12350, 980);
            b.Sock(12630, 850);
            b.Dust(12450, 14400, 0, 18);
            b.Stain(13300, 0, 150); b.Stain(14100, 0, 150);
            b.Foe(EnemyKind.Spider, 12900, 780); b.Foe(EnemyKind.Spider, 13700, 650); b.Foe(EnemyKind.Rat, 13500, 0); b.Foe(EnemyKind.Toy, 14000, 0);
            b.Pile(13620, 0); b.Pile(14320, 0);
            b.Lock(14580, 8);
            b.Gate(14700, 8);
            // workshop
            b.Solid(15300, 150, 700, Style.Car);
            b.Box(15450, 300, 380, 150, Style.Car);
            b.Stain(15640, 300, 170);
            b.Dust(15860, 15970, 150, 3); b.Dust(15330, 15420, 150, 2);
            b.On(b.Ledge(16150, 450, 300, Style.Metal), DirtKind.Dust, 4);
            b.Sock(16180, 450);
            b.Pit(16600, 420, HazardKind.Oil);
            b.Move(16600, 0, 200, 220, 0, 4.5f, 0, Style.Metal);
            b.Web(16820, 420);
            b.Dust(16100, 16500, 0, 5); b.Dust(17100, 18000, 0, 11);
            b.Stain(17300, 0, 160); b.Stain(17780, 0, 160);
            b.On(b.Ledge(17400, 280, 300, Style.Metal), DirtKind.Crumb, 4);
            b.On(b.Ledge(17800, 520, 300, Style.Metal), DirtKind.Dust, 4);
            b.Web(18040, 640);
            b.Foe(EnemyKind.Rat, 16300, 0); b.Foe(EnemyKind.Toy, 17250, 0); b.Foe(EnemyKind.Rat, 17650, 0);
            b.Foe(EnemyKind.Spider, 17100, 560); b.Foe(EnemyKind.Spider, 17950, 780);
            b.Pile(17500, 0); b.Pile(17860, 0);
            // number locks
            b.NumberChest(14350, 13, 4, 13000, 0, 14050, 0, 12650, 0, 13700, 0, 13350, 0);
            b.Sign(16050, "NUMBER LOCK: FOUR tiles that add up to 11.");
            b.NumberDoor(18130, 11, 4, 17550, 280, 18010, 0, 16330, 450, 17950, 520, 16480, 0);
            b.Dock(18300);
            b.Sign(18450, "...did something just skitter behind that door?");
            return b.BossDoor(18650);
        }

        // ------------------------------------------------------------------ 5
        private static Level Attic()
        {
            var b = new Builder(5, Names[4], "Where all the dust of the house gathers to plot revenge.", Theme.Attic, 450);
            b.Sign(280, "NEW: Hover Core! Hold UP while falling to glide. Triple water shot!");
            b.Dust(450, 1900, 0, 12); b.Stain(800, 0, 140);
            b.On(b.Ledge(900, 300, 300, Style.Beam), DirtKind.Dust, 4);
            b.On(b.Ledge(1400, 580, 300, Style.Beam), DirtKind.Crumb, 4);
            b.Web(2100, 700);
            b.Foe(EnemyKind.Ghost, 1500, 350); b.Foe(EnemyKind.Bat, 1900, 650);
            b.Grime(1700); b.Grime(4650); b.Grime(8150); b.Grime(14120); b.Grime(17990);
            // holes in the floor
            b.Sign(2060, "Rotten floorboards. Jump, jump again, then hold UP to glide.");
            b.Pit(2350, 650, HazardKind.Void);
            b.On(b.Ledge(2580, 200, 200, Style.Beam), DirtKind.Dust, 3);
            b.Sock(2760, 200);
            b.Dust(3100, 3450, 0, 4);
            b.Pit(3600, 700, HazardKind.Void);
            b.On(b.Ledge(3850, 320, 220, Style.Beam), DirtKind.Crumb, 3);
            b.Dust(4400, 4600, 0, 3);
            b.Foe(EnemyKind.MiniVac, 3300, 0); b.Foe(EnemyKind.Bat, 3950, 680);
            // heating vents
            b.Sign(5200, "Warm air from the vents lifts you up. The switch hides in the beams.");
            b.Vent(5350, 0, 200, 760);
            b.On(b.Ledge(5600, 720, 520, Style.Beam), DirtKind.Dust, 6);
            b.Web(6300, 820);
            b.Vent(6400, 0, 200, 920);
            b.On(b.Ledge(6700, 900, 460, Style.Beam), DirtKind.Crumb, 5);
            b.Switch(7090, 900, 9);
            b.Dust(5120, 5300, 0, 3); b.Dust(5700, 6300, 0, 7); b.Dust(6700, 7300, 0, 7);
            b.Foe(EnemyKind.Ghost, 5900, 500); b.Foe(EnemyKind.Bat, 6500, 820); b.Foe(EnemyKind.MiniVac, 6100, 0);
            b.Pile(7380, 0);
            b.Gate(7600, 9);
            b.Dock(4800);
            // crumbling rafters
            b.Sign(8060, "These planks will not hold. Do not stop to admire the view.");
            b.Pit(8300, 2300, HazardKind.Void);
            b.On(b.Crumble(8450, 0, 220), DirtKind.Dust, 2);
            b.On(b.Crumble(8950, 0, 220), DirtKind.Dust, 2);
            b.On(b.Crumble(9450, 0, 220), DirtKind.Dust, 2);
            b.On(b.Crumble(9950, 0, 220), DirtKind.Dust, 2);
            b.On(b.Ledge(8750, 340, 220, Style.Beam), DirtKind.Dust, 3);
            b.On(b.Ledge(9300, 520, 260, Style.Beam), DirtKind.Crumb, 4);
            b.On(b.Ledge(9850, 340, 220, Style.Beam), DirtKind.Dust, 3);
            b.Web(9700, 720);
            b.Foe(EnemyKind.Bat, 9000, 700); b.Foe(EnemyKind.Ghost, 10100, 520);
            // the bat tower
            b.Sign(11060, "A locked hatch. Somewhere up high, a key.");
            b.Vent(11300, 0, 180, 560);
            b.On(b.Ledge(11550, 520, 300, Style.Beam), DirtKind.Crumb, 4);
            b.On(b.Ledge(12000, 800, 260, Style.Beam), DirtKind.Dust, 3);
            b.On(b.Ledge(12450, 1060, 300, Style.Beam), DirtKind.Dust, 3);
            b.Key(12690, 1060, 10);
            b.Sock(11590, 520);
            b.Web(11800, 960);
            b.On(b.Ledge(12900, 620, 300, Style.Beam), DirtKind.Crumb, 4);
            b.Dust(11100, 13600, 0, 22);
            b.Stain(12000, 0, 150); b.Stain(13000, 0, 150);
            b.Foe(EnemyKind.Bat, 11900, 950); b.Foe(EnemyKind.Bat, 12800, 880); b.Foe(EnemyKind.Ghost, 12300, 500);
            b.Foe(EnemyKind.MiniVac, 13200, 0); b.Foe(EnemyKind.Lint, 11950, 0);
            b.Pile(12500, 0); b.Pile(13450, 0);
            b.Lock(13860, 10);
            b.Gate(13980, 10);
            // memory boxes
            b.Dock(10850);
            b.On(b.Solid(14500, 200, 200, Style.Wood), DirtKind.Dust, 2);
            b.On(b.Solid(14850, 380, 200, Style.Wood), DirtKind.Crumb, 2);
            b.On(b.Ledge(15200, 580, 300, Style.Beam), DirtKind.Dust, 4);
            b.Stain(15300, 0, 150);
            b.Pit(15600, 500, HazardKind.Void);
            b.On(b.Ledge(15750, 250, 200, Style.Beam), DirtKind.Crumb, 3);
            b.Web(15850, 640);
            b.Vent(16400, 0, 200, 800);
            b.Ledge(16700, 760, 400, Style.Beam);
            b.Dust(16720, 16900, 760, 4); b.Stain(17000, 760, 160);
            b.Dust(15100, 15500, 0, 5); b.Dust(16150, 17200, 0, 12);
            b.Stain(16800, 0, 160);
            b.Foe(EnemyKind.Ghost, 15000, 450); b.Foe(EnemyKind.Bat, 15800, 750); b.Foe(EnemyKind.MiniVac, 16300, 0);
            b.Foe(EnemyKind.MiniVac, 17000, 0); b.Foe(EnemyKind.Ghost, 16600, 500);
            b.Pile(15450, 0); b.Pile(17120, 0);
            // number locks
            b.NumberChest(7420, 10, 4, 6150, 0, 7150, 0, 5750, 0, 6650, 0, 5950, 0);
            b.Sign(14900, "NUMBER LOCK: FOUR tiles that add up to 14.");
            b.NumberDoor(17300, 14, 4, 16500, 0, 16850, 760, 15850, 250, 15350, 580, 17050, 0);
            // last stand
            b.On(b.Ledge(17700, 300, 300, Style.Beam), DirtKind.Dust, 4);
            b.On(b.Ledge(18100, 600, 340, Style.Beam), DirtKind.Crumb, 4);
            b.Switch(18390, 600, 11);
            b.Sock(17740, 300);
            b.Web(18500, 760);
            b.Dust(17600, 18500, 0, 10); b.Stain(18000, 0, 150);
            b.Foe(EnemyKind.Ghost, 18000, 420); b.Foe(EnemyKind.MiniVac, 18300, 0); b.Foe(EnemyKind.Bat, 17900, 780);
            b.Gate(18700, 11);
            b.Dock(18920);
            b.Sign(19080, "It is in there. The thing that started all the mess.");
            return b.BossDoor(19300);
        }
    }
}
