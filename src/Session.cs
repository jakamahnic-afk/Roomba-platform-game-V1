// One attempt at one level: all gameplay rules live here. No drawing.
using System;
using System.Collections.Generic;

namespace RoombaGame
{
    internal sealed class Controls
    {
        public bool Left, Right, Up, Down, Shoot, Use;
        public bool LeftP, RightP, UpP, DownP, ShootP, UseP, BackP; // pressed since the last update

        public void ClearPressed() { LeftP = RightP = UpP = DownP = ShootP = UseP = BackP = false; }
        public void Release() { Left = Right = Up = Down = Shoot = Use = false; ClearPressed(); }
    }

    internal enum ShotKind { Pellet, Water, Glob, Web, Bubble, Debris, Shockwave, Bomb, Clump, Dust }

    internal sealed class Shot
    {
        public float X, Y, VX, VY, Gravity, R, Life, Damage, T;
        public bool Friendly;
        public ShotKind Kind;
    }

    internal struct Particle
    {
        public float X, Y, VX, VY, Life, Max, Size, Gravity;
        public uint Color;
        public bool Home; // flies into the vacuum
        public byte Shape; // 0 dot, 1 sparkle, 2 heart, 3 star, 4 confetti
    }

    internal sealed class FloatText { public float X, Y, Life, Size; public string Text; public uint Color; }

    internal sealed class LevelResult
    {
        public int Dirt, Enemies, Boss, Bin, Socks, Spotless, TimeBonus, Battery, NoDeath, Penalty, Total, Deaths, SockCount, Puzzles, PuzzleCount;
        public float Time, Par;
    }

    internal sealed partial class Session
    {
        public readonly Level Level;
        public readonly Abilities Ab;
        public PState P;
        public float Time, Invuln, DeadTimer, WebTimer, Shake, ToastTime, BannerTime, Travel, CompleteTime, TurboGlow;
        public float Squash, Stretch, Happy, Shooting, Anim; // animation timers only
        public float CamX, CamY, ViewW = 1920;
        public int Battery, Bin, Deaths, Socks, Remaining;
        public int DirtPoints, EnemyPoints, BossPoints, BinPoints, SpotlessPoints, PuzzlePoints, PuzzlesSolved;
        public float TotalWeight, CleanWeight;
        public bool Complete, BossActive, BossDefeated, DoorOpened, Turbo, Invincible;
        public string Toast;
        public Boss Boss;
        public Item Near, NearSign;
        public readonly List<Shot> Shots = new List<Shot>();
        public readonly List<Particle> Particles = new List<Particle>();
        public readonly List<FloatText> Texts = new List<FloatText>();
        public readonly HashSet<int> Keys = new HashSet<int>();

        private float cool, warnCool, suckCool, grimeCool, checkX, checkY, safeX, safeY;
        private bool cameraSet;
        private readonly Random rng = new Random(99);

        public Session(int number) : this(number, 1920) { }

        public Session(int number, float viewWidth)
        {
            Level = Levels.Build(number);
            Ab = Abilities.ForLevel(number);
            ViewW = viewWidth;
            P = PState.At(Level.StartX, 0);
            Battery = Ab.MaxBattery;
            checkX = safeX = Level.StartX;
            Remaining = Level.Dirt.Count;
            foreach (var d in Level.Dirt) TotalWeight += Weight(d);
            BannerTime = 3.5f;
            SetupStory();
            UpdateCamera(0);
        }

        private static float Weight(Dirt d) { return d.Kind == DirtKind.Pile ? 4 : d.Kind == DirtKind.Web || d.Kind == DirtKind.Stain || d.Kind == DirtKind.Grime ? 2 : 1; }

        public int CleanPercent
        {
            get { return Remaining == 0 ? 100 : Math.Min(99, (int)(CleanWeight / TotalWeight * 100)); }
        }

        public int Score { get { return Math.Max(0, DirtPoints + EnemyPoints + BossPoints + BinPoints + PuzzlePoints + Socks * 500 + SpotlessPoints - Deaths * 500); } }

        public int TotalSocks
        {
            get { int n = 0; foreach (var i in Level.Items) if (i.Kind == ItemKind.Sock) n++; return n; }
        }

        public int MinionCount
        {
            get { int n = 0; foreach (var e in Level.Enemies) if (e.Minion && e.Alive) n++; return n; }
        }

        public LevelResult Result()
        {
            var r = new LevelResult();
            r.Dirt = DirtPoints; r.Enemies = EnemyPoints; r.Boss = BossPoints; r.Bin = BinPoints;
            r.SockCount = Socks; r.Socks = Socks * 500; r.Spotless = SpotlessPoints;
            r.Time = Time; r.Par = Level.ParTime;
            r.TimeBonus = (int)Math.Max(0, Level.ParTime - Time) * 10;
            r.Battery = Battery * 200;
            r.Deaths = Deaths;
            r.NoDeath = Deaths == 0 ? 1000 : 0;
            r.Penalty = Deaths * 500;
            r.Puzzles = PuzzlePoints; r.PuzzleCount = PuzzlesSolved;
            r.Total = Math.Max(0, r.Dirt + r.Enemies + r.Boss + r.Bin + r.Puzzles + r.Socks + r.Spotless + r.TimeBonus + r.Battery + r.NoDeath - r.Penalty);
            return r;
        }

        public void ShowToast(string text) { Toast = text; ToastTime = 3.2f; }
        public void AddShake(float amount) { Shake = Math.Max(Shake, amount); }

        private float Rand(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

        public void Burst(float x, float y, uint color, int n, float speed, float size)
        {
            for (int i = 0; i < n && Particles.Count < 700; i++)
            {
                var p = new Particle();
                float a = Rand(0, 6.283f), v = Rand(speed * 0.3f, speed);
                p.X = x; p.Y = y; p.VX = (float)Math.Cos(a) * v; p.VY = (float)Math.Sin(a) * v - speed * 0.3f;
                p.Max = p.Life = Rand(0.3f, 0.7f); p.Size = Rand(size * 0.5f, size); p.Color = color; p.Gravity = 900;
                Particles.Add(p);
            }
        }

        /// <summary>Floating sparkles, hearts, stars or confetti.</summary>
        public void Cheer(float x, float y, byte shape, int n, float spread, float size)
        {
            uint[] candy = { 0xFF8AD8FF, 0xFF6FE0FF, 0xFFA8F5B0, 0xFFFFE08A, 0xFFFFA6C9 };
            for (int i = 0; i < n && Particles.Count < 700; i++)
            {
                var p = new Particle();
                p.X = x + Rand(-20, 20); p.Y = y + Rand(-14, 14);
                p.VX = Rand(-spread, spread); p.VY = Rand(-spread * 1.3f, -spread * 0.2f);
                p.Max = p.Life = Rand(0.5f, 1.1f); p.Size = Rand(size * 0.6f, size); p.Shape = shape;
                p.Gravity = shape == 4 ? 700 : 220;
                p.Color = shape == 2 ? C.Hex(0xFF6FA8) : candy[rng.Next(candy.Length)];
                Particles.Add(p);
            }
        }

        private void Puff(float x, float y, float vx, float vy, uint color, float size, float life)
        {
            if (Particles.Count >= 700) return;
            var p = new Particle();
            p.X = x; p.Y = y; p.VX = vx; p.VY = vy; p.Max = p.Life = life; p.Size = size; p.Color = color;
            Particles.Add(p);
        }

        private void Pop(float x, float y, string text, uint color, float size)
        {
            var t = new FloatText();
            t.X = x; t.Y = y; t.Text = text; t.Color = color; t.Life = 1.1f; t.Size = size;
            Texts.Add(t);
        }

        public void EnemyShot(ShotKind kind, float x, float y, float vx, float vy, float gravity, float radius, float life)
        {
            var s = new Shot();
            s.Kind = kind; s.X = x; s.Y = y; s.VX = vx; s.VY = vy; s.Gravity = gravity; s.R = radius; s.Life = life;
            Shots.Add(s);
        }

        /// <summary>Drags the player towards x (final boss inhale).</summary>
        public void Pull(float x, float amount)
        {
            if (DeadTimer > 0 || Math.Abs(P.X - x) < 60) return;
            float nx = P.X + Math.Sign(x - P.X) * amount;
            if (!Level.Solid(nx + Math.Sign(x - P.X) * PState.HalfW, P.Y - 22)) P.X = nx;
            if (rng.Next(3) == 0) Puff(P.X - Math.Sign(x - P.X) * 80, P.Y - Rand(0, 90), Math.Sign(x - P.X) * 700, 0, C.Hex(0xC9C4D8, 0.7f), 5, 0.3f);
        }

        // ------------------------------------------------------------ damage
        public void Hurt(float fromX)
        {
            // a boss that is already exploding cannot take the win back
            if (Invuln > 0 || DeadTimer > 0 || Complete || BossDefeated || (Boss != null && Boss.Dead)) return;
            if (!Invincible) Battery--;
            Invuln = 1.4f;
            float dir = P.X >= fromX ? 1 : -1;
            P.VX = dir * 430; P.VY = -500; P.Grounded = false; P.Ride = null; P.Ground = null; P.Jumps = 1;
            AddShake(12);
            Audio.Play(Sfx.Hurt);
            Burst(P.X, P.Y - 22, C.Gold, 12, 420, 9);
            if (Battery <= 0) Die();
        }

        private void Die()
        {
            Deaths++;
            DeadTimer = 1.6f;
            Audio.Play(Sfx.Boom);
            Burst(P.X, P.Y - 22, C.Hex(0x9AA3B5), 40, 700, 14);
            Burst(P.X, P.Y - 22, C.Hex(0xFF9540), 30, 500, 12);
            Pop(P.X, P.Y - 90, "-500", C.Red, 40);
        }

        private void HitPit(Hazard h)
        {
            if (!Invincible) Battery--;
            AddShake(10);
            Audio.Play(Sfx.Water);
            uint col = h.Kind == HazardKind.Water ? C.Hex(0x6FC3FF) : h.Kind == HazardKind.Cola ? C.Hex(0x7A3A18) : h.Kind == HazardKind.Oil ? C.Hex(0x3A3022) : C.Hex(0x6B5A80);
            Burst(P.X, 40, col, 30, 600, 12);
            if (Battery <= 0) { Die(); return; }
            P = PState.At(safeX, safeY);
            Invuln = 1.4f;
        }

        private void Respawn()
        {
            if (Boss != null && !BossDefeated)
            {
                Boss = null; BossActive = false;
                Level.Enemies.RemoveAll(delegate(Enemy e) { return e.Minion; });
                Level.OpenGate(Level.BossGate);
                Audio.SetTrack(Level.Number);
            }
            Shots.Clear();
            P = PState.At(checkX, checkY);
            safeX = checkX; safeY = checkY;
            Battery = Ab.MaxBattery;
            Invuln = 3;
            WebTimer = 0;
            cameraSet = false;
        }

        /// <summary>Menu escape hatch in case the player gets stuck.</summary>
        public void ReturnToDock()
        {
            if (DeadTimer > 0 || Complete || (Boss != null && Boss.Dead)) return;
            int battery = Battery;
            Respawn();
            Battery = battery; // not a free recharge
        }

        /// <summary>Would ENTER do something useful with this item right now?</summary>
        public bool CanUse(Item it)
        {
            if (it.Kind == ItemKind.Chest) return Level.Puzzles[it.Id].Solved;
            return it.Kind != ItemKind.Lock || Keys.Contains(it.Id);
        }

        /// <summary>Is there a closed door between the player and x?</summary>
        private bool BehindDoor(float x)
        {
            float a = Math.Min(P.X, x), b = Math.Max(P.X, x);
            foreach (var block in Level.Blocks)
                if (block.GateId != 0 && !block.Open && block.X > a && block.Right < b) return true;
            return false;
        }

        // ------------------------------------------------------------ update
        public void Update(float dt, Controls c)
        {
            if (ToastTime > 0) ToastTime -= dt;
            if (BannerTime > 0 && Scene == SceneKind.None) BannerTime -= dt;
            Anim += dt;
            if (Squash > 0) Squash = Math.Max(0, Squash - dt * 5);
            if (Stretch > 0) Stretch = Math.Max(0, Stretch - dt * 4);
            if (Happy > 0) Happy -= dt;
            if (Shooting > 0) Shooting -= dt;
            if (Shake > 0) Shake = Math.Max(0, Shake - dt * 45);
            UpdateParticles(dt);
            if (Complete) { CompleteTime += dt; return; }
            if (Scene != SceneKind.None) { UpdateScene(dt, c); return; }
            Time += dt;
            UpdateWorld(dt);

            if (DeadTimer > 0)
            {
                DeadTimer -= dt;
                if (DeadTimer <= 0) Respawn();
                UpdateCamera(dt);
                return;
            }

            if (Invuln > 0) Invuln -= dt;
            if (WebTimer > 0) WebTimer -= dt;
            if (warnCool > 0) warnCool -= dt;
            if (suckCool > 0) suckCool -= dt;
            if (grimeCool > 0) grimeCool -= dt;

            MovePlayer(dt, c);
            CheckHazards();
            if (DeadTimer > 0) return;
            Vacuum(dt, c);
            if (cool > 0) cool -= dt;
            if (c.Shoot && cool <= 0) Fire();
            UpdatePip(dt);
            if (Scene != SceneKind.None) return;
            UpdateShots(dt);
            UpdateEnemies(dt);
            UpdateBoss(dt);
            UpdateItems(c);
            UpdateDoor();
            UpdateCamera(dt);
        }

        private void UpdateWorld(float dt)
        {
            foreach (var m in Level.Movers) m.Update(Time);
            foreach (var pz in Level.Puzzles) if (pz.Flash > 0) pz.Flash -= dt;
            foreach (var b in Level.Blocks)
            {
                if (b.GateId != 0 && b.Open && b.OpenAnim < 1) b.OpenAnim = Math.Min(1, b.OpenAnim + dt * 1.4f);
                if (b.Crumbles && b.Crumble >= 0)
                {
                    b.Crumble += dt;
                    if (b.Crumble > 0.65f && !b.Open) { b.Open = true; Burst(b.X + b.W / 2, b.Y, C.Hex(0xB08A60), 12, 250, 10); }
                    if (b.Crumble > 3.4f) { b.Open = false; b.Crumble = -1; }
                }
            }
        }

        private void MovePlayer(float dt, Controls c)
        {
            var input = new PInput();
            input.Left = c.Left; input.Right = c.Right; input.Jump = c.Up; input.JumpPressed = c.UpP;
            input.Down = c.Down; input.DownPressed = c.DownP;
            var ab = Ab;
            if (WebTimer > 0) ab.Speed *= 0.45f;
            Physics.Step(ref P, input, Level, ref ab, dt);
            Travel += P.VX * dt;

            if ((P.Events & PEvent.Landed) != 0) Squash = 1;
            if ((P.Events & PEvent.Jumped) != 0) { Stretch = 1; Audio.Play(Sfx.Jump, 0.8f); Burst(P.X, P.Y, C.Hex(0xFFFFFF, 0.5f), 5, 150, 7); }
            if ((P.Events & PEvent.AirJumped) != 0) { Stretch = 1; Audio.Play(Sfx.DoubleJump); Burst(P.X, P.Y + 8, C.Hex(0xFF9540), 14, 260, 10); Cheer(P.X, P.Y, 1, 6, 180, 12); }
            if ((P.Events & PEvent.Sprung) != 0) { Stretch = 1; Audio.Play(Sfx.Spring); Burst(P.X, P.Y, C.Hex(0xFFE08A), 10, 250, 8); Cheer(P.X, P.Y, 3, 6, 220, 11); }
            if ((P.Events & PEvent.Hovering) != 0 && rng.Next(3) == 0) Puff(P.X + Rand(-30, 30), P.Y + 6, 0, 220, C.Hex(0x7FE8FF, 0.8f), 8, 0.3f);
            if ((P.Events & PEvent.InDraft) != 0 && rng.Next(5) == 0) Puff(P.X + Rand(-50, 50), P.Y + 20, 0, -500, C.Hex(0xFFFFFF, 0.35f), 5, 0.4f);

            if (P.Grounded && P.Ground != null)
            {
                if (P.Ground.Crumbles && P.Ground.Crumble < 0) P.Ground.Crumble = 0;
                else if (!P.Ground.Crumbles && P.Ride == null && !NearHazard(P.X)) { safeX = P.X; safeY = P.Y; }
            }
        }

        private bool NearHazard(float x)
        {
            foreach (var h in Level.Hazards) if (x > h.X - 70 && x < h.X + h.W + 70) return true;
            return false;
        }

        private void CheckHazards()
        {
            foreach (var h in Level.Hazards)
            {
                if (!h.Active(Time)) continue;
                if (P.X + 34 <= h.X || P.X - 34 >= h.X + h.W || P.Y <= h.Y || P.Y - PState.H >= h.Y + h.H) continue;
                if (h.Kind == HazardKind.Fire) Hurt(h.X + h.W / 2);
                else HitPit(h);
                return;
            }
            if (P.Y > 400) { var fall = new Hazard(); fall.Kind = HazardKind.Void; HitPit(fall); }
        }

        /// <summary>True when a surface lies between the player and a speck, so it cannot be sucked through it.</summary>
        public static bool Shielded(Level level, float cx, float cy, float x, float y)
        {
            float top = Math.Min(cy, y) + 1, bottom = Math.Max(cy, y) - 1;
            var list = level.CellBlocks(level.CellOf(x));
            for (int i = 0; i < list.Count; i++)
            {
                var b = list[i];
                if (!b.Open && x >= b.X - 2 && x <= b.Right + 2 && b.Y > top && b.Y < bottom) return true;
            }
            return false;
        }

        private void Vacuum(float dt, Controls c)
        {
            Turbo = c.Down && P.Grounded && !P.OnThin;
            TurboGlow = Turbo ? Math.Min(1, TurboGlow + dt * 5) : Math.Max(0, TurboGlow - dt * 5);
            float reach = Ab.Suction * (Turbo ? 2.2f : 1f);
            float cx = P.X, cy = P.Y - 22;
            if (Turbo && rng.Next(2) == 0)
            {
                float a = Rand(3.14f, 6.28f);
                Puff(cx + (float)Math.Cos(a) * reach, cy + (float)Math.Sin(a) * reach, -(float)Math.Cos(a) * reach * 3, -(float)Math.Sin(a) * reach * 3, C.Hex(0xBFEFFF, 0.6f), 5, 0.3f);
            }
            for (int i = 0; i < Level.Dirt.Count; i++)
            {
                var d = Level.Dirt[i];
                if (d.Cleaned) continue;
                float dx = d.X - cx, dy = d.Y - cy;
                if (d.Vacuumable)
                {
                    float r = reach + d.Radius;
                    if (dx * dx + dy * dy > r * r || Shielded(Level, cx, cy, d.X, d.Y)) continue;
                    if (Bin >= Ab.BinCapacity) BinFull();
                    else CleanDirt(d);
                }
                else if (d.Kind == DirtKind.Grime)
                {
                    if (!P.Grounded || Math.Abs(P.Y - d.Y) >= 8 || Math.Abs(dx) >= d.Width / 2 + 40) continue;
                    if (Bin >= Ab.BinCapacity) BinFull();
                    else if (Turbo)
                    {
                        d.Scrub += dt * 0.9f;
                        if (rng.Next(3) == 0) Puff(d.X + Rand(-40, 40), d.Y - 6, (P.X - d.X) * 3, -Rand(60, 180), C.Hex(0x5A3F5E), 7, 0.3f);
                        if (d.Scrub >= 1) CleanDirt(d);
                    }
                    else if (grimeCool <= 0)
                    {
                        grimeCool = 6;
                        ShowToast("Grime seals the way!  HOLD DOWN to turbo-suck it off.");
                    }
                }
                else if (d.Kind == DirtKind.Stain && Ab.Water && P.Grounded && Math.Abs(P.Y - d.Y) < 8 && Math.Abs(dx) < d.Width / 2 + 30)
                {
                    d.Scrub += dt * 1.8f;
                    if (rng.Next(4) == 0) Puff(P.X + Rand(-40, 40), P.Y - 4, Rand(-60, 60), -Rand(40, 140), C.Hex(0x9FE4FF, 0.8f), 7, 0.4f);
                    if (d.Scrub >= 1) CleanDirt(d);
                }
            }
        }

        private void BinFull()
        {
            if (warnCool > 0) return;
            warnCool = 3;
            ShowToast("DUST BIN FULL!  Press ENTER at a home base to empty it.");
            Audio.Play(Sfx.Denied);
        }

        private void CleanDirt(Dirt d)
        {
            d.Cleaned = true;
            Remaining--;
            CleanWeight += Weight(d);
            DirtPoints += d.Points;
            Bin = Math.Min(Ab.BinCapacity, Bin + d.Units);
            uint col = d.Kind == DirtKind.Crumb ? C.Hex(0xD89A4E) : d.Kind == DirtKind.Web ? C.Hex(0xEDF2FF) : d.Kind == DirtKind.Stain ? C.Hex(0x8FDFFF) : d.Kind == DirtKind.Grime ? C.Hex(0x6B4A70) : C.Hex(0xB9B4AA);
            int n = d.Kind == DirtKind.Pile || d.Kind == DirtKind.Grime ? 14 : 4;
            for (int i = 0; i < n && Particles.Count < 700; i++)
            {
                var p = new Particle();
                p.X = d.X + Rand(-14, 14); p.Y = d.Y + Rand(-10, 6); p.Max = p.Life = Rand(0.18f, 0.34f);
                p.Size = Rand(4, 9); p.Color = col; p.Home = d.Vacuumable || d.Kind == DirtKind.Grime;
                p.VX = Rand(-120, 120); p.VY = Rand(-200, -20);
                Particles.Add(p);
            }
            Cheer(d.X, d.Y - 10, 1, d.Points > 10 ? 8 : 2, 130, 13);
            Happy = Math.Max(Happy, d.Points > 10 ? 0.8f : 0.3f);
            if (d.Points > 10) Pop(d.X, d.Y - 30, "+" + d.Points, C.White, 30);
            if (suckCool <= 0) { Audio.Play(d.Units > 0 ? Sfx.Suck : Sfx.Pickup, 0.6f); suckCool = 0.06f; }
            if (d.GateId != 0)
            {
                Level.OpenGate(d.GateId);
                Audio.Play(Sfx.Door);
                AddShake(7);
                for (int i = 0; i < 12; i++) Burst(d.X + 70, -40 - i * 75, C.Hex(0xA06AD8), 3, 260, 13);
                ShowToast("The goo wall melts away!");
            }
            if (Remaining == 8) ShowToast("Only 8 dirty spots left - follow the arrow!");
        }

        private float AimSlope(float sx, float sy, int dir)
        {
            float best = 700, slope = 0;
            Action<float, float> consider = delegate(float tx, float ty)
            {
                float dx = (tx - sx) * dir, dy = ty - sy;
                if (dx < 20 || dx > 700 || Math.Abs(dy) > 40 + dx * 0.45f) return;
                float d = dx + Math.Abs(dy);
                if (d < best) { best = d; slope = dy / dx; }
            };
            foreach (var e in Level.Enemies) if (e.Alive) consider(e.X, e.Y);
            if (BossActive && Boss != null && !Boss.Dead) consider(Boss.X, Boss.Y);
            foreach (var o in Shots) if (!o.Friendly && o.Kind == ShotKind.Bubble) consider(o.X, o.Y);
            foreach (var d in Level.Dirt)
                if (!d.Cleaned && (d.Kind == DirtKind.Web || (d.Kind == DirtKind.Stain && Ab.Water))) consider(d.X, d.Kind == DirtKind.Stain ? d.Y - 12 : d.Y);
            return Math.Max(-0.6f, Math.Min(0.6f, slope));
        }

        private void Fire()
        {
            cool = Ab.Cooldown;
            int dir = P.Facing;
            float sx = P.X + dir * 46, sy = P.Y - 28;
            const float speed = 1150;
            float slope = AimSlope(sx, sy, dir);
            int shots = Ab.Triple ? 3 : 1;
            for (int i = 0; i < shots; i++)
            {
                var s = new Shot();
                s.Friendly = true;
                s.Kind = Ab.Water ? ShotKind.Water : ShotKind.Pellet;
                s.X = sx; s.Y = sy;
                s.VX = dir * speed;
                s.VY = slope * speed + (i == 1 ? -230 : i == 2 ? 230 : 0);
                s.R = Ab.Water ? 13 : 9;
                s.Damage = Ab.Damage;
                s.Life = 0.62f;
                Shots.Add(s);
            }
            Shooting = 0.25f;
            Audio.Play(Ab.Water ? Sfx.Water : Sfx.Shoot, 0.6f);
        }

        private void DamageEnemy(Enemy e, float amount)
        {
            if (!e.Damage(amount)) { Audio.Play(Sfx.Hit, 0.7f); return; }
            int pts = e.Minion ? 25 : e.Points;
            EnemyPoints += pts;
            Pop(e.X, e.Y - 40, "+" + pts, C.Gold, 32);
            Burst(e.X, e.Y, C.Hex(0xCFC8BC), 16, 420, 11);
            Cheer(e.X, e.Y, 2, 3, 140, 14);
            Cheer(e.X, e.Y, 1, 6, 260, 15);
            Audio.Play(Sfx.Kill);
        }

        private void UpdateShots(float dt)
        {
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                var s = Shots[i];
                s.T += dt; s.Life -= dt;
                if (s.Kind == ShotKind.Bubble && !s.Friendly)
                {
                    float hx = P.X - s.X, hy = P.Y - 22 - s.Y;
                    float d = (float)Math.Sqrt(hx * hx + hy * hy) + 1;
                    s.VX += hx / d * 260 * dt; s.VY += hy / d * 260 * dt;
                    s.VX *= 1 - 0.6f * dt; s.VY *= 1 - 0.6f * dt;
                }
                s.VY += s.Gravity * dt;
                s.X += s.VX * dt; s.Y += s.VY * dt;
                bool remove = s.Life <= 0;
                if (s.Friendly) remove |= HitWithShot(s);
                else if (s.Kind == ShotKind.Shockwave)
                {
                    if (BossActive && (s.X < Level.ArenaX || s.X > Level.ArenaX + Level.ArenaW)) remove = true;
                }
                else if (s.Kind != ShotKind.Bubble && s.Kind != ShotKind.Web && (s.Y > -4 || Level.Solid(s.X, s.Y)))
                {
                    remove = true;
                    if (s.Kind == ShotKind.Bomb)
                    {
                        EnemyShot(ShotKind.Shockwave, s.X, -22, -360, 0, 0, 22, 0.8f);
                        EnemyShot(ShotKind.Shockwave, s.X, -22, 360, 0, 0, 22, 0.8f);
                        Burst(s.X, -20, C.Hex(0xFF9540), 14, 420, 12);
                        Audio.Play(Sfx.Boom, 0.45f);
                    }
                    else Burst(s.X, Math.Min(s.Y, -4), C.Hex(0x9C8F7A), 4, 160, 8);
                }

                if (!s.Friendly && !remove && DeadTimer <= 0)
                {
                    float nx = Math.Max(P.X - 36, Math.Min(P.X + 36, s.X));
                    float ny = Math.Max(P.Y - 40, Math.Min(P.Y - 4, s.Y));
                    float ex = s.X - nx, ey = s.Y - ny;
                    float rr = s.R * 0.85f;
                    if (ex * ex + ey * ey < rr * rr)
                    {
                        if (s.Kind == ShotKind.Web)
                        {
                            WebTimer = 1.8f; remove = true; Audio.Play(Sfx.Denied);
                            ShowToast("Webbed! You are slowed down.");
                        }
                        else { Hurt(s.X - Math.Sign(s.VX) * 20); remove = s.Kind != ShotKind.Shockwave; }
                    }
                }
                // Die() may have happened during this loop; the list is cleared later by Respawn.
                if (remove && i < Shots.Count) Shots.RemoveAt(i);
            }
        }

        private bool HitWithShot(Shot s)
        {
            if (Level.Solid(s.X, s.Y)) { Burst(s.X, s.Y, ShotColor(s), 3, 160, 7); return true; }
            foreach (var e in Level.Enemies)
            {
                if (!e.Alive || Math.Abs(s.X - e.X) > e.W / 2 + s.R || Math.Abs(s.Y - e.Y) > e.H / 2 + s.R) continue;
                DamageEnemy(e, s.Damage);
                return true;
            }
            if (BossActive && Boss != null && Boss.Hit(s.X, s.Y, s.R))
            {
                Audio.Play(Sfx.Hit, 0.5f);
                Boss.Damage(s.Damage);
                Burst(s.X, s.Y, ShotColor(s), 4, 220, 8);
                return true;
            }
            for (int i = 0; i < Shots.Count; i++)
            {
                var o = Shots[i];
                if (o.Friendly || o.Kind != ShotKind.Bubble || o.Life <= 0) continue;
                if (Math.Abs(s.X - o.X) < o.R + s.R && Math.Abs(s.Y - o.Y) < o.R + s.R)
                {
                    o.Life = 0; Burst(o.X, o.Y, C.Hex(0xBFEFFF), 8, 250, 8); return true;
                }
            }
            foreach (var d in Level.Dirt)
            {
                if (d.Cleaned) continue;
                if (d.Kind == DirtKind.Web)
                {
                    if (Math.Abs(s.X - d.X) < 30 + s.R && Math.Abs(s.Y - d.Y) < 30 + s.R) CleanDirt(d); // webs do not stop shots
                }
                else if (d.Kind == DirtKind.Stain && s.Kind == ShotKind.Water)
                {
                    if (Math.Abs(s.X - d.X) < d.Width / 2 + 6 && s.Y > d.Y - 62 && s.Y < d.Y + 16)
                    {
                        d.Scrub += 0.5f;
                        Burst(s.X, d.Y - 8, C.Hex(0x9FE4FF), 8, 220, 9);
                        if (d.Scrub >= 1) CleanDirt(d);
                        return true;
                    }
                }
            }
            return false;
        }

        private static uint ShotColor(Shot s) { return s.Kind == ShotKind.Water ? C.Hex(0x7FD8FF) : C.Hex(0xE8E2D4); }

        private bool Overlaps(float x, float y, float w, float h)
        {
            return Math.Abs(P.X - x) < PState.HalfW + w / 2 - 10 && P.Y > y - h / 2 + 4 && P.Y - PState.H < y + h / 2 - 6;
        }

        private void UpdateEnemies(float dt)
        {
            for (int i = 0; i < Level.Enemies.Count; i++)
            {
                var e = Level.Enemies[i];
                if (!e.Alive) continue;
                e.Update(this, dt);
                if (!e.Alive || DeadTimer > 0 || !Overlaps(e.X, e.Y, e.W, e.H)) continue;
                if (P.VY > 120 && P.Y < e.Y + 4)
                {
                    DamageEnemy(e, 2);
                    P.VY = -Ab.JumpSpeed * 0.7f; P.Boosted = true; P.Jumps = 1;
                }
                else Hurt(e.X);
            }
        }

        private void UpdateBoss(float dt)
        {
            if (!BossActive || Boss == null) return;
            Boss.Update(this, dt);
            if (Boss.Dead)
            {
                Shots.RemoveAll(delegate(Shot s) { return !s.Friendly; });
                Level.Enemies.RemoveAll(delegate(Enemy e) { return e.Minion; });
                if (rng.Next(5) == 0)
                {
                    Burst(Boss.X + Rand(-Boss.W / 2, Boss.W / 2), Boss.Y + Rand(-Boss.H / 2, Boss.H / 2), rng.Next(2) == 0 ? C.Gold : C.Hex(0xCFC8BC), 14, 500, 14);
                    Audio.Play(Sfx.Kill, 0.7f);
                    AddShake(8);
                }
                if (Boss.DeathTime > 2.2f) DefeatBoss();
                return;
            }
            if (DeadTimer <= 0 && Boss.Touches(P.X, P.Y))
            {
                if (P.VY > 150 && P.Y < Boss.Y - Boss.H * 0.15f)
                {
                    Boss.Damage(2);
                    P.VY = -Ab.JumpSpeed * 0.85f; P.Boosted = true; P.Jumps = 1;
                    Audio.Play(Sfx.Hit);
                }
                else Hurt(Boss.X);
            }
        }

        private void DefeatBoss()
        {
            BossActive = false;
            BossDefeated = true;
            Level.OpenGate(Level.BossGate); // the way back to missed socks and the chest
            BossPoints = 2000 * Level.Number;
            Pop(Boss.X, Boss.Y - 80, "+" + BossPoints, C.Gold, 64);
            Level.Enemies.RemoveAll(delegate(Enemy e) { return e.Minion; });
            Boss.Puddles.Clear(); Boss.Spikes.Clear();
            Shots.Clear();
            var it = new Item();
            it.Kind = ItemKind.Upgrade;
            it.X = Math.Max(Level.ArenaX + 500, Math.Min(Level.ArenaX + Level.ArenaW - 500, Boss.X));
            it.Y = 0;
            Level.Items.Add(it);
            Boss = null;
            Audio.SetTrack(Level.Number);
            Audio.Play(Sfx.Fanfare);
            Cheer(it.X, -250, 4, 120, 800, 12);
            Cheer(it.X, -200, 2, 20, 400, 22);
            Happy = 3;
            ShowToast(Level.Number < Levels.Count ? "Boss cleaned up!  Grab the upgrade crate with ENTER." : "The Overlord is gone!  Claim the Golden Trophy with ENTER.");
        }

        private void UpdateItems(Controls c)
        {
            Near = null; NearSign = null;
            int bestRank = 99;
            foreach (var it in Level.Items)
            {
                float dx = Math.Abs(it.X - P.X), dy = Math.Abs(it.Y - P.Y);
                if (it.Kind == ItemKind.Sign) { if (dx < 190 && dy < 120) NearSign = it; continue; }
                if (it.Kind == ItemKind.Number) { if (Level.Puzzles[it.Id].Solved) continue; }
                else if (it.Used) continue;
                float reach = it.Kind == ItemKind.Upgrade ? 120 : it.Kind == ItemKind.Lock ? 110 : 80;
                if (dx > reach || dy > 70) continue;
                if (it.Kind == ItemKind.Dock && (checkX != it.X || checkY != it.Y))
                {
                    checkX = it.X; checkY = it.Y;
                    ShowToast("Checkpoint!  ENTER empties your bin and recharges.");
                }
                int rank = it.Kind == ItemKind.Upgrade ? 0 : it.Kind == ItemKind.Dock ? 9 : 5;
                if (rank < bestRank) { bestRank = rank; Near = it; }
            }
            if (Near != null && c.UseP) Use(Near);
        }

        public void Use(Item it)
        {
            switch (it.Kind)
            {
                case ItemKind.Dock:
                    int bonus = Bin * 2;
                    BinPoints += bonus;
                    if (bonus > 0) Pop(P.X, P.Y - 100, "+" + bonus, C.Green, 36);
                    Bin = 0; Battery = Ab.MaxBattery;
                    checkX = it.X; checkY = it.Y;
                    Audio.Play(Sfx.Dock);
                    Cheer(P.X, P.Y - 50, 2, 8, 200, 16);
                    Happy = 1.2f;
                    ShowToast("Bin emptied  -  battery charged  -  checkpoint set");
                    break;
                case ItemKind.Switch:
                    it.Used = true; Level.OpenGate(it.Id);
                    Audio.Play(Sfx.Switch); Audio.Play(Sfx.Door);
                    ShowToast("Click!  A door rumbles open.");
                    AddShake(8);
                    break;
                case ItemKind.Key:
                    it.Used = true; Keys.Add(it.Id);
                    Audio.Play(Sfx.Pickup);
                    ShowToast("You picked up a key!  Now find the lock.");
                    break;
                case ItemKind.Lock:
                    if (Keys.Contains(it.Id))
                    {
                        it.Used = true; Level.OpenGate(it.Id);
                        Audio.Play(Sfx.Switch); Audio.Play(Sfx.Door);
                        ShowToast("Unlocked!");
                    }
                    else { Audio.Play(Sfx.Denied); ShowToast("Locked.  You need the key."); }
                    break;
                case ItemKind.Sock:
                    it.Used = true; Socks++;
                    Audio.Play(Sfx.Clean);
                    Pop(it.X, it.Y - 80, "+500", C.Gold, 40);
                    ShowToast("Golden sock found!  (" + Socks + "/" + TotalSocks + ")");
                    break;
                case ItemKind.Battery:
                    it.Used = true; Battery = Math.Min(Ab.MaxBattery, Battery + 2);
                    Audio.Play(Sfx.Pickup);
                    break;
                case ItemKind.Upgrade:
                    it.Used = true;
                    if (Level.Number == 3 && HasPip) StartScene(SceneKind.Loss);
                    else { Complete = true; CompleteTime = 0; }
                    Audio.Play(Sfx.Fanfare);
                    Burst(it.X, it.Y - 40, C.Gold, 60, 700, 14);
                    break;
                case ItemKind.Number:
                    PickNumber(Level.Puzzles[it.Id], it);
                    break;
                case ItemKind.Chest:
                    if (!Level.Puzzles[it.Id].Solved)
                    {
                        ShowToast("The chest has a number lock:  " + Level.Puzzles[it.Id].Equation());
                        Audio.Play(Sfx.Denied);
                        break;
                    }
                    it.Used = true; // picked up
                    PuzzlePoints += 1000;
                    Battery = Ab.MaxBattery;
                    Happy = 1.5f;
                    Audio.Play(Sfx.Clean);
                    Burst(it.X, it.Y - 50, C.Gold, 50, 600, 13);
                    Cheer(it.X, it.Y - 60, 3, 16, 320, 16);
                    Pop(it.X, it.Y - 130, "+1000", C.Gold, 52);
                    ShowToast("Treasure!  +1000 points and a full battery.");
                    break;
            }
        }

        /// <summary>Adds (or takes back) a tile and checks the sum.</summary>
        private void PickNumber(Puzzle pz, Item tile)
        {
            if (tile.Used)
            {
                tile.Used = false; pz.Picked.Remove(tile);
                Audio.Play(Sfx.Menu);
                return;
            }
            tile.Used = true; pz.Picked.Add(tile);
            Pop(tile.X, tile.Y - 90, "+" + tile.Value, C.Cyan, 44);
            Audio.Play(Sfx.Select);
            int sum = pz.Sum;
            if (pz.Picked.Count == pz.Count && sum == pz.Target) { SolvePuzzle(pz); return; }
            if (sum >= pz.Target || pz.Picked.Count >= pz.Count)
            {
                string why = sum > pz.Target ? sum + " is too much - we need " + pz.Target + "."
                    : sum == pz.Target ? "That makes " + sum + " already, but this lock needs " + pz.Count + " tiles. Use smaller numbers."
                    : "Only " + sum + " - too little, we need " + pz.Target + ".";
                ShowToast(why + "  Try again!");
                foreach (var t in pz.Picked) t.Used = false;
                pz.Picked.Clear();
                pz.Flash = 1;
                Audio.Play(Sfx.Denied);
            }
        }

        private void SolvePuzzle(Puzzle pz)
        {
            pz.Solved = true;
            PuzzlesSolved++;
            Happy = 1.5f;
            Cheer(P.X, P.Y - 60, 3, 24, 420, 18);
            Audio.Play(Sfx.Clean);
            if (pz.GateId != 0)
            {
                PuzzlePoints += 750;
                Level.OpenGate(pz.GateId);
                Audio.Play(Sfx.Door);
                Pop(P.X, P.Y - 120, "+750", C.Gold, 48);
                ShowToast("Correct!  " + pz.Equation() + "  -  the door opens.");
            }
            else
            {
                Audio.Play(Sfx.Switch);
                ShowToast("Correct!  " + pz.Equation() + "  -  the chest is open. Go and pick it up!");
            }
        }

        /// <summary>The unsolved number puzzle the player is working on or standing near.</summary>
        public Puzzle ActivePuzzle()
        {
            Puzzle best = null;
            float bestDist = 420;
            foreach (var pz in Level.Puzzles)
            {
                if (pz.Solved) continue;
                float d = Math.Abs(pz.DisplayX - P.X);
                foreach (var t in pz.Tiles) d = Math.Min(d, Math.Abs(t.X - P.X) + Math.Abs(t.Y - P.Y) * 0.3f);
                if (d < bestDist) { bestDist = d; best = pz; }
            }
            return best;
        }

        private void UpdateDoor()
        {
            if (!DoorOpened && Remaining == 0)
            {
                DoorOpened = true;
                SpotlessPoints = 1500;
                Level.OpenGate(Level.BossGate);
                Audio.Play(Sfx.Clean); Audio.Play(Sfx.Door);
                Pop(P.X, P.Y - 130, "SPOTLESS! +1500", C.Cyan, 48);
                ShowToast("SPOTLESS!  The boss door is open!");
            }
            if (DoorOpened && !BossActive && !BossDefeated && P.X > Level.ArenaX + 110) StartBoss();
        }

        private void StartBoss()
        {
            Level.CloseGate(Level.BossGate);
            Boss = Boss.Create(Level);
            BossActive = true;
            // dying in the arena sends you to the dock in front of the door
            foreach (var it in Level.Items)
                if (it.Kind == ItemKind.Dock && it.X < Level.ArenaX) { checkX = it.X; checkY = it.Y; }
            Audio.SetTrack(Level.Number == Levels.Count ? 7 : 6);
            Audio.Play(Sfx.Roar);
            AddShake(14);
            ShowToast("BOSS:  " + Boss.Name);
        }

        private void UpdateParticles(float dt)
        {
            for (int i = Particles.Count - 1; i >= 0; i--)
            {
                var p = Particles[i];
                p.Life -= dt;
                if (p.Life <= 0) { Particles[i] = Particles[Particles.Count - 1]; Particles.RemoveAt(Particles.Count - 1); continue; }
                p.VY += p.Gravity * dt;
                p.X += p.VX * dt; p.Y += p.VY * dt;
                if (p.Home)
                {
                    float k = Math.Min(1, dt * 15);
                    p.X += (P.X - p.X) * k; p.Y += (P.Y - 22 - p.Y) * k;
                }
                Particles[i] = p;
            }
            for (int i = Texts.Count - 1; i >= 0; i--)
            {
                var t = Texts[i];
                t.Life -= dt; t.Y -= 60 * dt;
                if (t.Life <= 0) Texts.RemoveAt(i);
            }
        }

        private void UpdateCamera(float dt)
        {
            float tx = P.X - ViewW / 2 + P.Facing * 130;
            if (BossActive || (BossDefeated && P.X > Level.ArenaX))
            {
                if (ViewW >= Level.ArenaW) tx = Level.ArenaX - (ViewW - Level.ArenaW) / 2;
                else tx = Math.Max(Level.ArenaX, Math.Min(Level.ArenaX + Level.ArenaW - ViewW, tx));
            }
            else tx = Math.Max(0, Math.Min(Level.Width - ViewW, tx));
            float ty = Math.Max(Level.CeilingY, Math.Min(Level.FloorDepth - 1080, P.Y - 690));
            if (!cameraSet || dt <= 0) { CamX = tx; CamY = ty; cameraSet = true; return; }
            float k = 1 - (float)Math.Exp(-7 * dt);
            CamX += (tx - CamX) * k; CamY += (ty - CamY) * k;
        }

        /// <summary>Nearest thing the radar arrow should point at, or false if nothing.</summary>
        public bool RadarTarget(out float x, out float y, out bool dock)
        {
            x = 0; y = 0; dock = false;
            float best = float.MaxValue;
            bool full = Bin >= Ab.BinCapacity;
            if (full)
            {
                foreach (var it in Level.Items)
                {
                    if (it.Kind != ItemKind.Dock) continue;
                    float d = Math.Abs(it.X - P.X) + (BehindDoor(it.X) ? 100000 : 0);
                    if (d < best) { best = d; x = it.X; y = it.Y - 40; dock = true; }
                }
                return dock;
            }
            if (Remaining == 0)
            {
                if (BossDefeated || BossActive) return false;
                x = Level.ArenaX - 30; y = -80;
                return true;
            }
            bool found = false;
            foreach (var d in Level.Dirt)
            {
                if (d.Cleaned) continue;
                float dx = d.X - P.X, dy = d.Y - P.Y;
                float dist = dx * dx + dy * dy + (BehindDoor(d.X) ? 1e10f : 0);
                if (dist < best) { best = dist; x = d.X; y = d.Y; found = true; }
            }
            return found;
        }
    }
}
