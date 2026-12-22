// Level data. Coordinates: x grows right, y grows DOWN, floor surface is y = 0 (so "up" is negative).
using System;
using System.Collections.Generic;

namespace RoombaGame
{
    internal enum Style { Floor, Wood, Sofa, Shelf, Table, Counter, Drawer, Fridge, Tile, Tub, Soap, Pipe, Washer, Metal, Tire, Car, Book, Beam, Cushion, Bubble, Gate, BossGate, Goo }
    internal enum Theme { Living, Kitchen, Bathroom, Garage, Attic }
    internal enum HazardKind { Water, Fire, Oil, Void, Cola }
    internal enum DirtKind { Dust, Crumb, Pile, Web, Stain, Grime }
    internal enum ItemKind { Dock, Switch, Key, Lock, Sock, Battery, Upgrade, Sign, Number, Chest }

    internal enum EnemyKind { DustBunny, Moth, Ant, Roach, Fly, Bubble, Spitter, Lint, Spider, Rat, Toy, Ghost, Bat, MiniVac }

    internal sealed class Block
    {
        public float X, Y, W, H;
        public bool OneWay, Spring, Slippery, Crumbles;
        public Style Style;
        public int GateId;      // 0 = not a gate
        public bool Open;       // open gates and fallen planks do not collide
        public float OpenAnim;  // 0..1 gate animation
        public float Crumble = -1; // >= 0 while a plank is breaking
        public float Right { get { return X + W; } }
        public float Bottom { get { return Y + H; } }
    }

    internal sealed class Mover
    {
        public Block Block;
        public float BaseX, BaseY, DX, DY, Period, Phase;
        public float PrevX, PrevY;

        public void Update(float time)
        {
            PrevX = Block.X; PrevY = Block.Y;
            float k = 0.5f - 0.5f * (float)Math.Cos((time / Period + Phase) * Math.PI * 2);
            Block.X = BaseX + DX * k;
            Block.Y = BaseY - DY * k;
        }
    }

    internal sealed class Hazard
    {
        public float X, Y, W, H;
        public HazardKind Kind;
        public float On, Off, Phase; // Off == 0 means always active
        public bool Timed { get { return Off > 0; } }
        public bool Active(float time) { return Off <= 0 || (time + Phase) % (On + Off) < On; }
        /// <summary>True during the last moments before a timed hazard switches on.</summary>
        public bool Warning(float time) { return Off > 0 && !Active(time) && (time + Phase) % (On + Off) > On + Off - 0.5f; }
    }

    internal sealed class Updraft { public float X, Y, W, H; }

    internal sealed class Dirt
    {
        public float X, Y;
        public DirtKind Kind;
        public bool Cleaned;
        public int Units, Points;
        public float Width, Scrub;
        public int Seed;
        public int GateId;      // grime: the goo wall it holds up
        public bool Vacuumable { get { return Kind == DirtKind.Dust || Kind == DirtKind.Crumb || Kind == DirtKind.Pile; } }
        public float Radius { get { return Kind == DirtKind.Pile ? 22 : 9; } }
    }

    internal sealed class Item
    {
        public ItemKind Kind;
        public float X, Y; // bottom centre
        public int Id;
        public int Value;  // number tiles: 1..5
        public bool Used;  // number tiles: currently part of the sum
        public string Text;
    }

    /// <summary>Addition lock: pick number tiles until they add up to Target.</summary>
    internal sealed class Puzzle
    {
        public int Id, Target, Count;
        public int GateId;        // 0 = bonus chest instead of a door
        public float DisplayX, DisplayY; // where the sum is shown
        public bool Solved;
        public float Flash;       // > 0 just after a wrong answer
        public readonly List<Item> Tiles = new List<Item>();
        public readonly List<Item> Picked = new List<Item>();

        public int Sum
        {
            get { int s = 0; foreach (var t in Picked) s += t.Value; return s; }
        }

        /// <summary>"2 + 3 + _ = 9"</summary>
        public string Equation()
        {
            var parts = new List<string>();
            foreach (var t in Picked) parts.Add(t.Value.ToString());
            while (parts.Count < Count) parts.Add("_");
            return string.Join(" + ", parts.ToArray()) + " = " + Target;
        }

        public Item Tile(int value)
        {
            foreach (var t in Tiles) if (t.Value == value) return t;
            return null;
        }

        /// <summary>One valid set of tile values (used by the level checker).</summary>
        public List<int> Solution()
        {
            for (int mask = 1; mask < 32; mask++)
            {
                var pick = new List<int>();
                int sum = 0;
                for (int v = 1; v <= 5; v++) if ((mask & (1 << (v - 1))) != 0) { pick.Add(v); sum += v; }
                if (sum == Target && pick.Count == Count) return pick;
            }
            return null;
        }
    }

    internal sealed class Level
    {
        public const float CeilingY = -1300;
        public const float FloorDepth = 150;
        public const int BossGate = 99;

        public int Number;              // 1..5
        public string Name, Tagline;
        public Theme Theme;
        public float Width, StartX = 200, ArenaX, ArenaW = 1920, ParTime;
        public readonly List<Block> Blocks = new List<Block>();
        public readonly List<Mover> Movers = new List<Mover>();
        public readonly List<Hazard> Hazards = new List<Hazard>();
        public readonly List<Updraft> Updrafts = new List<Updraft>();
        public readonly List<Dirt> Dirt = new List<Dirt>();
        public readonly List<Item> Items = new List<Item>();
        public readonly List<Enemy> Enemies = new List<Enemy>();
        public readonly List<Puzzle> Puzzles = new List<Puzzle>();

        private const float Cell = 512;
        private List<Block>[] cells;

        public void BuildIndex()
        {
            cells = new List<Block>[(int)(Width / Cell) + 2];
            for (int i = 0; i < cells.Length; i++) cells[i] = new List<Block>();
            foreach (var b in Blocks)
                for (int i = CellOf(b.X); i <= CellOf(b.Right); i++) cells[i].Add(b);
        }

        public int CellOf(float x)
        {
            int i = (int)(x / Cell);
            return i < 0 ? 0 : i >= cells.Length ? cells.Length - 1 : i;
        }

        public List<Block> CellBlocks(int i) { return cells[i]; }

        /// <summary>Is there a surface whose top is at height y under x?</summary>
        public bool Supported(float x, float y)
        {
            foreach (var b in cells[CellOf(x)])
                if (!b.Open && x >= b.X && x <= b.Right && Math.Abs(b.Y - y) < 3) return true;
            return false;
        }

        public bool Solid(float x, float y)
        {
            foreach (var b in cells[CellOf(x)])
                if (!b.Open && !b.OneWay && x > b.X && x < b.Right && y > b.Y && y < b.Bottom) return true;
            return false;
        }

        public void OpenGate(int id)
        {
            foreach (var b in Blocks) if (b.GateId == id) b.Open = true;
        }

        public void CloseGate(int id)
        {
            foreach (var b in Blocks) if (b.GateId == id) { b.Open = false; b.OpenAnim = 0; }
        }
    }
}
