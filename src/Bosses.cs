// One boss per level. X/Y is the centre; the floor is y = 0.
using System;
using System.Collections.Generic;

namespace RoombaGame
{
    internal sealed class Puddle { public float X, Life; }
    internal sealed class Spike { public float X, Time; }

    internal sealed class Boss
    {
        public int Kind;            // 1..5
        public float X, Y, W, H, HP, MaxHP, VX, VY, T, Timer, Flash, Invuln, DeathTime;
        public int State, Phase = 1, Dir = -1, Counter;
        public bool Dead;
        public readonly List<Puddle> Puddles = new List<Puddle>();
        public readonly List<Spike> Spikes = new List<Spike>();
        private float left, right, spawn = 4, shotTimer, targetX;
        private readonly Random rng = new Random(12345);

        public const float SpikeWarn = 0.9f, SpikeLive = 0.6f, SpikeHeight = 230;

        public string Name { get { return Levels.BossNames[Kind - 1]; } }
        public float Floor { get { return -H / 2; } }
        /// <summary>Phase 1 telegraph/windup flag used for drawing.</summary>
        public bool Warning
        {
            get
            {
                return (Kind == 1 && State == 2) || (Kind == 2 && (State == 1 || State == 2)) || (Kind == 4 && State == 1) || (Kind == 5 && Phase == 3 && State == 0);
            }
        }

        public static Boss Create(Level level)
        {
            var b = new Boss();
            b.Kind = level.Number;
            float[] hp = { 38, 70, 100, 135, 460 };
            float[] w = { 220, 240, 200, 220, 270 };
            float[] h = { 190, 170, 200, 170, 280 };
            int i = b.Kind - 1;
            b.HP = b.MaxHP = hp[i]; b.W = w[i]; b.H = h[i];
            b.left = level.ArenaX + 30; b.right = level.ArenaX + level.ArenaW - 30;
            b.X = level.ArenaX + level.ArenaW - 400;
            b.Y = b.Kind == 4 ? -450 : b.Floor;
            b.Timer = 1.6f;
            b.Invuln = 1f;
            return b;
        }

        public bool Hit(float x, float y, float r)
        {
            return !Dead && Math.Abs(x - X) < W * 0.45f + r && Math.Abs(y - Y) < H * 0.48f + r;
        }

        /// <summary>Does the body overlap the player's box (feet at px, py)?</summary>
        public bool Touches(float px, float py)
        {
            if (Dead) return false;
            return Math.Abs(px - X) < W * 0.38f + 36 && py > Y - H * 0.40f && py - 40 < Y + H * 0.45f;
        }

        public bool Damage(float amount)
        {
            if (Invuln > 0 || Dead) return false;
            HP -= amount;
            Flash = 0.1f;
            if (HP <= 0) { HP = 0; Dead = true; DeathTime = 0; }
            return true;
        }

        private float Clamp(float x) { return Math.Max(left + W / 2, Math.Min(right - W / 2, x)); }
        private float Rand(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
        private void Set(int state, float time) { State = state; Timer = time; }

        public void Update(Session s, float dt)
        {
            T += dt; Timer -= dt;
            if (Flash > 0) Flash -= dt;
            if (Invuln > 0) Invuln -= dt;

            for (int i = Puddles.Count - 1; i >= 0; i--)
            {
                Puddles[i].Life -= dt;
                if (Puddles[i].Life <= 0) { Puddles.RemoveAt(i); continue; }
                if (!Dead && Puddles[i].Life < 4.2f && s.P.Grounded && s.P.Y > -10 && Math.Abs(s.P.X - Puddles[i].X) < 100) s.Hurt(Puddles[i].X);
            }
            for (int i = Spikes.Count - 1; i >= 0; i--)
            {
                var k = Spikes[i];
                k.Time += dt;
                if (k.Time > SpikeWarn + SpikeLive) { Spikes.RemoveAt(i); continue; }
                if (!Dead && k.Time > SpikeWarn && Math.Abs(s.P.X - k.X) < 66 && s.P.Y > -SpikeHeight) s.Hurt(k.X);
            }
            if (Dead) { DeathTime += dt; return; }

            int phase = Kind == 5 ? (HP > MaxHP * 0.66f ? 1 : HP > MaxHP * 0.33f ? 2 : 3) : (HP > MaxHP * 0.5f ? 1 : 2);
            bool leaping = (Kind == 1 || Kind == 2) && Y < Floor - 1; // let a leap land first
            if (phase != Phase && !leaping)
            {
                Phase = phase; Invuln = 1.4f; State = 0; Timer = 1.4f;
                s.AddShake(16); Audio.Play(Sfx.Roar);
                s.ShowToast(Name + (Kind == 5 ? " changes tactics!" : " is getting angry!"));
            }

            float px = s.P.X;
            if (Kind != 5 || Phase != 2) Dir = px > X ? 1 : -1;
            switch (Kind)
            {
                case 1: Bunny(s, dt, px); break;
                case 2: Gloop(s, dt, px); break;
                case 3: Hairball(s, dt, px); break;
                case 4: Spider(s, dt, px); break;
                default: Overlord(s, dt, px); break;
            }
        }

        private void Shockwaves(Session s, float x, float speed)
        {
            s.EnemyShot(ShotKind.Shockwave, x, -22, -speed, 0, 0, 24, 3f);
            s.EnemyShot(ShotKind.Shockwave, x, -22, speed, 0, 0, 24, 3f);
            s.AddShake(14); Audio.Play(Sfx.Boom, 0.7f);
        }

        /// <summary>Ballistic motion; returns true on touching the floor.</summary>
        private bool Fly(float dt, float gravity)
        {
            VY += gravity * dt;
            X = Clamp(X + VX * dt); Y += VY * dt;
            if (VY > 0 && Y >= Floor) { Y = Floor; VY = 0; VX = 0; return true; }
            return false;
        }

        private void Leap(float px, float up, float gravity, float maxVx)
        {
            VY = -up;
            float air = 2 * up / gravity;
            VX = Math.Max(-maxVx, Math.Min(maxVx, (px - X) / air));
        }

        private void Summon(Session s, EnemyKind kind, float x, float h, int max)
        {
            if (s.MinionCount >= max) return;
            var e = Enemy.Create(kind, Clamp(x), h);
            e.Minion = true;
            s.Level.Enemies.Add(e);
        }

        // ---- 1: hops, ground shockwaves, dust clumps, little helpers
        private void Bunny(Session s, float dt, float px)
        {
            if (Phase == 2) { spawn -= dt; if (spawn <= 0) { spawn = 6; Summon(s, EnemyKind.DustBunny, X, 60, 2); } }
            if (State == 0 && Timer <= 0)
            {
                Counter++;
                if (Counter % 3 == 0) Set(2, 0.6f);
                else { Leap(px, 1150, 2000, 520); Set(1, 9); Audio.Play(Sfx.Spring, 0.6f); }
            }
            else if (State == 1)
            {
                if (Fly(dt, 2000)) { Shockwaves(s, X, 470); Set(0, Phase == 2 ? 0.8f : 1.3f); }
            }
            else if (State == 2 && Timer <= 0)
            {
                int n = Phase == 2 ? 6 : 4;
                for (int i = 0; i < n; i++)
                    s.EnemyShot(ShotKind.Clump, X, Y - 70, Dir * (140 + i * 120), -760, 1600, 22, 3f);
                Set(0, 1.2f);
            }
        }

        // ---- 2: slides, spits grease fans, belly flops that leave puddles
        private void Gloop(Session s, float dt, float px)
        {
            if (State == 0)
            {
                float speed = Phase == 2 ? 300 : 200;
                if (Math.Abs(px - X) > 40) X = Clamp(X + Dir * speed * dt);
                if (Timer <= 0) Set(1, 0.7f);
            }
            else if (State == 1 && Timer <= 0)
            {
                int n = Phase == 2 ? 7 : 5;
                for (int i = 0; i < n; i++)
                    s.EnemyShot(ShotKind.Glob, X + Dir * 60, Y - 40, Dir * (150 + i * 105), -820 + i * 40, 1500, 18, 3f);
                Audio.Play(Sfx.Water);
                Set(2, 0.9f);
            }
            else if (State == 2 && Timer <= 0) { Leap(px, 1350, 2300, 600); Set(3, 9); Audio.Play(Sfx.Spring, 0.6f); }
            else if (State == 3)
            {
                if (Fly(dt, 2300))
                {
                    var p = new Puddle(); p.X = X; p.Life = 4.8f; Puddles.Add(p);
                    Shockwaves(s, X, 430);
                    Set(0, Phase == 2 ? 1.6f : 2.3f);
                }
            }
        }

        // ---- 3: rolls across the floor, sends hair spikes up, blows bubbles
        private void Hairball(Session s, float dt, float px)
        {
            if (State == 0 && Timer <= 0) { VX = Dir * (Phase == 2 ? 620 : 500); Counter = 0; Set(1, 9); Audio.Play(Sfx.Roar, 0.6f); }
            else if (State == 1)
            {
                X += VX * dt;
                if (X <= left + W / 2 || X >= right - W / 2) { X = Clamp(X); VX = -VX; Counter++; s.AddShake(10); Audio.Play(Sfx.Boom, 0.5f); }
                if (Counter >= (Phase == 2 ? 3 : 2) || Timer <= 0) { VX = 0; Set(2, 0.5f); Counter = 0; }
            }
            else if (State == 2 && Timer <= 0)
            {
                int waves = Phase == 2 ? 3 : 2;
                if (Counter < waves)
                {
                    var k = new Spike(); k.X = px; Spikes.Add(k);
                    for (int i = 0; i < (Phase == 2 ? 4 : 2); i++)
                    {
                        var r = new Spike(); r.X = Rand(left + 80, right - 80); Spikes.Add(r);
                    }
                    Counter++;
                    Timer = 1.1f;
                }
                else Set(3, 0.6f);
            }
            else if (State == 3 && Timer <= 0)
            {
                int n = Phase == 2 ? 5 : 3;
                for (int i = 0; i < n; i++)
                    s.EnemyShot(ShotKind.Bubble, X + (i - n / 2) * 60, Y - 110 - (i % 2) * 50, (i - n / 2) * 90, -60, 0, 26, 5.5f);
                Audio.Play(Sfx.Water);
                Set(0, 2.0f);
            }
        }

        // ---- 4: hangs and shoots web, pounces, calls spiderlings
        private void Spider(Session s, float dt, float px)
        {
            const float hang = -430;
            if (State == 0)
            {
                float speed = Phase == 2 ? 340 : 240;
                if (Y > hang) Y = Math.Max(hang, Y - 500 * dt);
                if (Math.Abs(px - X) > 30) X = Clamp(X + Math.Sign(px - X) * speed * dt);
                shotTimer -= dt;
                if (shotTimer <= 0 && Math.Abs(Y - hang) < 5)
                {
                    shotTimer = Phase == 2 ? 0.8f : 1.15f;
                    float dx = px - X, dy = s.P.Y - 22 - Y;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy) + 1;
                    s.EnemyShot(ShotKind.Web, X, Y + 50, dx / d * 540, dy / d * 540, 0, 20, 3f);
                }
                if (Timer <= 0) { targetX = Clamp(px); Set(1, 0.75f); }
            }
            else if (State == 1)
            {
                X += (targetX - X) * Math.Min(1, 10 * dt);
                if (Timer <= 0) Set(2, 9);
            }
            else if (State == 2)
            {
                Y += 1500 * dt;
                if (Y >= Floor) { Y = Floor; Shockwaves(s, X, 480); Set(3, Phase == 2 ? 1.6f : 2.3f); }
            }
            else if (State == 3) { if (Timer <= 0) Set(4, 9); }
            else
            {
                Y -= 420 * dt;
                if (Y <= hang)
                {
                    Y = hang; Set(0, Phase == 2 ? 3.4f : 4.2f);
                    if (Phase == 2) { Summon(s, EnemyKind.Spider, X - 350, 620, 2); Summon(s, EnemyKind.Spider, X + 350, 620, 2); }
                }
            }
        }

        // ---- 5: the rogue mega vacuum
        private void Overlord(Session s, float dt, float px)
        {
            float mid = (left + right) / 2;
            if (Phase == 1)
            {
                if (State == 0)
                {
                    if (Math.Abs(px - X) > 260) X = Clamp(X + Dir * 150 * dt);
                    if (Y < Floor) Y = Math.Min(Floor, Y + 600 * dt);
                    if (Timer <= 0) { Set(1, 2.6f); Audio.Play(Sfx.Roar, 0.7f); }
                }
                else if (State == 1) // inhale
                {
                    s.Pull(X, 230 * dt);
                    shotTimer -= dt;
                    if (shotTimer <= 0)
                    {
                        shotTimer = 0.4f;
                        float from = X + Dir * Rand(500, 900);
                        s.EnemyShot(ShotKind.Debris, from, -90 - Rand(0, 120), -Dir * 420, 0, 0, 20, 2.4f);
                    }
                    if (Timer <= 0) Set(2, 0.6f);
                }
                else if (State == 2 && Timer <= 0)
                {
                    for (int i = 0; i < 8; i++)
                        s.EnemyShot(ShotKind.Debris, X, Y - 130, Dir * (100 + i * 110), -900 + (i % 2) * 180, 1500, 22, 3f);
                    Set(0, 2.2f);
                }
            }
            else if (Phase == 2) // airborne bomber with dives
            {
                if (State == 0)
                {
                    float tx = mid + (float)Math.Sin(T * 0.9f) * 620;
                    Dir = tx > X ? 1 : -1;
                    X += (tx - X) * Math.Min(1, 3 * dt);
                    Y += (-470 - Y) * Math.Min(1, 3 * dt);
                    shotTimer -= dt;
                    if (shotTimer <= 0) { shotTimer = 0.85f; s.EnemyShot(ShotKind.Bomb, X, Y + 140, 0, 60, 1100, 24, 4f); }
                    if (Timer <= 0) { targetX = Clamp(px); Set(1, 0.8f); }
                }
                else if (State == 1)
                {
                    X += (targetX - X) * Math.Min(1, 7 * dt);
                    if (Timer <= 0) Set(2, 9);
                }
                else if (State == 2)
                {
                    Y += 1100 * dt;
                    if (Y >= Floor) { Y = Floor; Shockwaves(s, X, 500); Set(3, 2.0f); }
                }
                else if (Timer <= 0) Set(0, 4.5f);
            }
            else // charging frenzy
            {
                if (State == 0)
                {
                    if (Y < Floor) Y = Math.Min(Floor, Y + 700 * dt);
                    if (Timer <= 0) { VX = Dir * 800; Set(1, 9); Audio.Play(Sfx.Roar); }
                }
                else if (State == 1)
                {
                    X += VX * dt;
                    if (X <= left + W / 2 || X >= right - W / 2) { X = Clamp(X); VX = 0; s.AddShake(18); Audio.Play(Sfx.Boom); Set(2, 0.35f); }
                }
                else if (State == 2 && Timer <= 0)
                {
                    for (int i = 0; i <= 9; i++)
                    {
                        double a = Math.PI + Math.PI * i / 9.0;
                        s.EnemyShot(ShotKind.Debris, X, Y - 60, (float)Math.Cos(a) * 380, (float)Math.Sin(a) * 380, 0, 20, 4f);
                    }
                    Counter++;
                    if (Counter % 2 == 0) Summon(s, EnemyKind.Ghost, mid, 500, 2);
                    Set(3, 1.5f);
                }
                else if (State == 3 && Timer <= 0) Set(0, 0.9f);
            }
        }
    }
}
