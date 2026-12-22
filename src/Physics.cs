// Player movement. Pure function of (state, input, level) so the level-validation bot plays by the same rules.
using System;

namespace RoombaGame
{
    internal struct Abilities
    {
        public int Tier;            // 1..5, also selects the look
        public float Speed, JumpSpeed, Suction, Damage, Cooldown;
        public int MaxJumps, BinCapacity, MaxBattery;
        public bool Hover, Water, Triple;

        public static Abilities ForLevel(int level)
        {
            var a = new Abilities();
            a.Tier = level;
            a.Speed = 430; a.JumpSpeed = 1000; a.Suction = 70; a.Damage = 1; a.Cooldown = 0.28f;
            a.MaxJumps = 1; a.BinCapacity = 100; a.MaxBattery = 5;
            if (level >= 2) { a.Speed = 470; a.Suction = 115; a.Cooldown = 0.23f; a.BinCapacity = 110; a.MaxBattery = 6; }
            if (level >= 3) { a.MaxJumps = 2; a.Damage = 1.25f; a.BinCapacity = 110; }
            if (level >= 4) { a.Water = true; a.Damage = 2; a.Cooldown = 0.25f; a.BinCapacity = 120; a.MaxBattery = 7; }
            if (level >= 5) { a.Speed = 500; a.Hover = true; a.Triple = true; a.Damage = 1.6f; a.Suction = 140; a.BinCapacity = 130; a.MaxBattery = 8; }
            return a;
        }
    }

    internal struct PInput
    {
        public bool Left, Right, Jump, JumpPressed, Down, DownPressed;
    }

    [Flags]
    internal enum PEvent { None = 0, Jumped = 1, AirJumped = 2, Landed = 4, Sprung = 8, Hovering = 16, Dropped = 32, InDraft = 64 }

    internal struct PState
    {
        public float X, Y;          // bottom centre
        public float VX, VY;
        public bool Grounded, OnThin, Boosted;
        public int Jumps, Facing;
        public float Coyote, Buffer, Drop, Fuel;
        public Block Ground;
        public Mover Ride;
        public PEvent Events;

        public const float HalfW = 44, H = 44, MaxFuel = 1.6f;

        public static PState At(float x, float y)
        {
            var p = new PState();
            p.X = x; p.Y = y; p.Facing = 1; p.Grounded = true; p.Fuel = MaxFuel;
            return p;
        }
    }

    internal static class Physics
    {
        public const float Gravity = 2400, MaxFall = 1250;

        private static float Approach(float v, float target, float step)
        {
            if (v < target) return Math.Min(v + step, target);
            return Math.Max(v - step, target);
        }

        public static void Step(ref PState p, PInput input, Level level, ref Abilities ab, float dt)
        {
            p.Events = PEvent.None;
            bool wasGrounded = p.Grounded;

            if (p.Ride != null)
            {
                p.X += p.Ride.Block.X - p.Ride.PrevX;
                p.Y = p.Ride.Block.Y;
            }

            // ---- horizontal
            int dir = (input.Right ? 1 : 0) - (input.Left ? 1 : 0);
            if (dir != 0) p.Facing = dir;
            bool turbo = input.Down && p.Grounded && !p.OnThin;
            float target = dir * ab.Speed * (turbo ? 0.45f : 1f);
            float rate = dir != 0 ? (p.Grounded ? 3400 : 2600) : (p.Grounded ? 3000 : 900);
            if (p.Grounded && p.Ground != null && p.Ground.Slippery) rate *= 0.2f;
            p.VX = Approach(p.VX, target, rate * dt);

            // ---- drop through thin platforms
            if (p.Drop > 0) p.Drop -= dt;
            if (input.DownPressed && p.Grounded && p.OnThin)
            {
                p.Drop = 0.22f; p.Grounded = false; p.OnThin = false; p.Ride = null; p.Ground = null;
                p.Y += 3; p.Coyote = 0; p.Jumps = 1;
                p.Events |= PEvent.Dropped;
            }

            // ---- jumping (buffered press, coyote time, air jumps)
            if (input.JumpPressed) p.Buffer = 0.13f;
            else if (p.Buffer > 0) p.Buffer -= dt;
            if (p.Buffer > 0)
            {
                if (p.Grounded || (p.Coyote > 0 && p.Jumps == 0))
                {
                    p.VY = -ab.JumpSpeed; p.Jumps = 1; p.Buffer = 0; p.Coyote = 0;
                    p.Grounded = false; p.Ride = null; p.Ground = null; p.Boosted = false;
                    p.Events |= PEvent.Jumped;
                }
                else if (ab.MaxJumps > 1 && p.Jumps < ab.MaxJumps)
                {
                    p.VY = -ab.JumpSpeed * 0.92f; p.Jumps = Math.Max(p.Jumps + 1, 2); p.Buffer = 0; p.Boosted = false;
                    p.Events |= PEvent.AirJumped;
                }
            }

            // ---- vertical forces
            float g = Gravity;
            if (p.VY < 0 && !input.Jump && !p.Boosted) g *= 2.4f; // short hop when the key is released
            if (p.VY >= 0) p.Boosted = false;
            if (input.Down && !p.Grounded) g *= 1.6f;
            p.VY = Math.Min(p.VY + g * dt, MaxFall);
            if (ab.Hover && input.Jump && !input.Down && !p.Grounded && p.VY > 90 && p.Fuel > 0)
            {
                p.VY = 90; p.Fuel -= dt;
                p.Events |= PEvent.Hovering;
            }
            for (int i = 0; i < level.Updrafts.Count; i++)
            {
                var u = level.Updrafts[i];
                if (p.X > u.X && p.X < u.X + u.W && p.Y - 22 > u.Y && p.Y - 22 < u.Y + u.H)
                {
                    p.VY = Math.Max(p.VY - 5200 * dt, -640);
                    p.Grounded = false; p.Boosted = true;
                    if (p.Jumps == 0) p.Jumps = 1;
                    p.Fuel = PState.MaxFuel;
                    p.Events |= PEvent.InDraft;
                }
            }

            // ---- move X
            p.X += p.VX * dt;
            if (p.X < PState.HalfW) { p.X = PState.HalfW; p.VX = 0; }
            if (p.X > level.Width - PState.HalfW) { p.X = level.Width - PState.HalfW; p.VX = 0; }
            int first = level.CellOf(p.X - PState.HalfW), last = level.CellOf(p.X + PState.HalfW);
            for (int c = first; c <= last; c++)
            {
                var list = level.CellBlocks(c);
                for (int i = 0; i < list.Count; i++)
                {
                    var b = list[i];
                    if (b.OneWay || b.Open) continue;
                    if (p.X + PState.HalfW <= b.X || p.X - PState.HalfW >= b.Right || p.Y <= b.Y || p.Y - PState.H >= b.Bottom) continue;
                    if (p.X < b.X + b.W / 2) p.X = b.X - PState.HalfW;
                    else p.X = b.Right + PState.HalfW;
                    p.VX = 0;
                }
            }

            // ---- move Y
            float prevBottom = p.Y;
            p.Y += p.VY * dt;
            p.Grounded = false; p.OnThin = false; p.Ground = null; p.Ride = null;
            first = level.CellOf(p.X - PState.HalfW); last = level.CellOf(p.X + PState.HalfW);
            for (int c = first; c <= last; c++)
            {
                var list = level.CellBlocks(c);
                for (int i = 0; i < list.Count; i++)
                {
                    var b = list[i];
                    if (b.Open || p.X + PState.HalfW <= b.X || p.X - PState.HalfW >= b.Right) continue;
                    if (b.OneWay)
                    {
                        if (p.VY >= 0 && p.Drop <= 0 && prevBottom <= b.Y + 1 && p.Y >= b.Y) Land(ref p, b, null, ref ab);
                    }
                    else if (p.Y > b.Y && p.Y - PState.H < b.Bottom)
                    {
                        if (p.VY >= 0) Land(ref p, b, null, ref ab);
                        else { p.Y = b.Bottom + PState.H; p.VY = 0; }
                    }
                }
            }
            for (int i = 0; i < level.Movers.Count; i++)
            {
                var m = level.Movers[i];
                var b = m.Block;
                if (p.X + PState.HalfW <= b.X || p.X - PState.HalfW >= b.Right) continue;
                if (p.VY >= 0 && p.Drop <= 0 && prevBottom <= m.PrevY + 2 && p.Y >= b.Y) Land(ref p, b, m, ref ab);
            }

            if (p.Grounded)
            {
                p.Jumps = 0; p.Coyote = 0.1f; p.Fuel = PState.MaxFuel;
                if (!wasGrounded) p.Events |= PEvent.Landed;
            }
            else if (p.Coyote > 0) p.Coyote -= dt;
        }

        private static void Land(ref PState p, Block b, Mover m, ref Abilities ab)
        {
            p.Y = b.Y;
            if (b.Spring)
            {
                p.VY = -ab.JumpSpeed * 1.45f; p.Jumps = 1; p.Boosted = true; p.Grounded = false;
                p.Events |= PEvent.Sprung;
                return;
            }
            p.VY = 0; p.Grounded = true; p.Ground = b; p.OnThin = b.OneWay && m == null && !b.Crumbles; p.Ride = m; p.Boosted = false;
        }
    }
}
