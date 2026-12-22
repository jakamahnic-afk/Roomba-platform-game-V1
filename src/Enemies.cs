// Ordinary pests. X/Y is the centre of the body.
using System;

namespace RoombaGame
{
    internal sealed class Enemy
    {
        public EnemyKind Kind;
        public float X, Y, VX, VY, W, H, HP, T, Cool, Flash;
        public float HomeX, HomeY;
        public int Dir = -1, State, Points;
        public bool Alive = true, Minion;
        private float stateTime, targetX, targetY;

        public static Enemy Create(EnemyKind kind, float x, float h)
        {
            var e = new Enemy();
            e.Kind = kind;
            bool flying = false;
            switch (kind)
            {
                case EnemyKind.DustBunny: e.Size(62, 54, 2, 100); break;
                case EnemyKind.Moth: e.Size(60, 40, 1, 100); flying = true; break;
                case EnemyKind.Ant: e.Size(58, 30, 1, 80); break;
                case EnemyKind.Roach: e.Size(74, 32, 2, 150); break;
                case EnemyKind.Fly: e.Size(46, 36, 1, 100); flying = true; break;
                case EnemyKind.Bubble: e.Size(62, 62, 1, 80); flying = true; break;
                case EnemyKind.Spitter: e.Size(70, 56, 3, 200); break;
                case EnemyKind.Lint: e.Size(86, 78, 4, 200); break;
                case EnemyKind.Spider: e.Size(66, 50, 2, 150); flying = true; break;
                case EnemyKind.Rat: e.Size(92, 44, 3, 200); break;
                case EnemyKind.Toy: e.Size(58, 66, 3, 150); break;
                case EnemyKind.Ghost: e.Size(66, 70, 3, 200); flying = true; break;
                case EnemyKind.Bat: e.Size(72, 38, 2, 150); flying = true; break;
                case EnemyKind.MiniVac: e.Size(84, 60, 5, 300); break;
            }
            e.X = x;
            e.Y = flying ? -h : -h - e.H / 2;
            e.HomeX = e.X; e.HomeY = e.Y;
            e.T = x % 7;
            e.Cool = 1 + x % 3 * 0.4f;
            e.Dir = (int)(x / 100) % 2 == 0 ? -1 : 1;
            return e;
        }

        private void Size(float w, float h, float hp, int points) { W = w; H = h; HP = hp; Points = points; }

        /// <summary>Applies damage, returns true when this hit kills.</summary>
        public bool Damage(float amount)
        {
            HP -= amount;
            Flash = 0.14f;
            if (HP > 0.01f) return false;
            Alive = false;
            return true;
        }

        private static float Sin(float v) { return (float)Math.Sin(v); }

        private void Walk(Level level, float speed, float dt)
        {
            float nx = X + Dir * speed * dt;
            float front = nx + Dir * W / 2;
            if (front < 0 || front > level.Width || !level.Supported(front, Y + H / 2) || level.Solid(front, Y)) Dir = -Dir;
            else X = nx;
        }

        /// <summary>Walkers turn on the Roomba when it comes close (not when almost touching, to avoid jitter).
        /// Only with room to walk that way, otherwise they would stick at a ledge facing away.</summary>
        private void Hunt(Level level, float dx, float ax, float ay, float range)
        {
            if (ax >= range || ax <= 60 || ay >= 110) return;
            int toward = dx > 0 ? 1 : -1;
            float ahead = X + toward * (W / 2 + 80);
            if (ahead > 0 && ahead < level.Width && level.Supported(ahead, Y + H / 2) && !level.Solid(ahead, Y)) Dir = toward;
        }

        private void MoveTowards(float tx, float ty, float speed, float dt)
        {
            float dx = tx - X, dy = ty - Y;
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < 1) return;
            float step = Math.Min(d, speed * dt);
            X += dx / d * step; Y += dy / d * step;
            if (Math.Abs(dx) > 4) Dir = dx > 0 ? 1 : -1;
        }

        public void Update(Session s, float dt)
        {
            T += dt;
            if (Flash > 0) Flash -= dt;
            if (Cool > 0) Cool -= dt;
            stateTime += dt;
            float px = s.P.X, py = s.P.Y - 22;
            float dx = px - X, dy = py - Y;
            float ax = Math.Abs(dx), ay = Math.Abs(dy);
            if (ax > 1500 && !Minion) return;
            var level = s.Level;

            switch (Kind)
            {
                // everything that does not shoot is 50% more aggressive than a plain patrol
                case EnemyKind.Ant: Hunt(level, dx, ax, ay, 420); Walk(level, 135, dt); break;
                case EnemyKind.Roach: Walk(level, ax < 570 && ay < 90 && Math.Sign(dx) == Dir ? 450 : 210, dt); break;
                case EnemyKind.Lint: Hunt(level, dx, ax, ay, 420); Walk(level, 90, dt); break;
                case EnemyKind.Toy: Hunt(level, dx, ax, ay, 420); Walk(level, 180, dt); break;
                case EnemyKind.Rat:
                    if (ay < 110) Hunt(level, dx, ax, ay, 675);
                    Walk(level, ax < 675 && ay < 110 ? 360 : 180, dt);
                    break;
                case EnemyKind.MiniVac:
                    Walk(level, 80, dt);
                    if (ax < 700 && ay < 260 && Cool <= 0)
                    {
                        Cool = 2.5f; Dir = dx > 0 ? 1 : -1;
                        float d = (float)Math.Sqrt(dx * dx + dy * dy) + 1;
                        s.EnemyShot(ShotKind.Dust, X + Dir * 40, Y - 6, dx / d * 400, dy / d * 400, 0, 15, 3f);
                    }
                    break;
                case EnemyKind.DustBunny: Hop(s, dt, dx, ax, ay); break;
                case EnemyKind.Spitter:
                    Dir = dx > 0 ? 1 : -1;
                    if (ax < 750 && ay < 500 && Cool <= 0)
                    {
                        Cool = 2.8f;
                        const float flight = 0.95f, g = 1300;
                        s.EnemyShot(ShotKind.Glob, X, Y - 20, dx / flight, (dy - 0.5f * g * flight * flight) / flight, g, 15, 2.5f);
                    }
                    break;
                case EnemyKind.Moth:
                    X = HomeX + Sin(T * 1.65f) * 150; Y = HomeY + Sin(T * 3.9f) * 55;
                    Dir = Math.Cos(T * 1.65f) > 0 ? 1 : -1;
                    break;
                case EnemyKind.Fly:
                    if (ax < 645 && ay < 480) MoveTowards(px, py, 158, dt);
                    else MoveTowards(HomeX, HomeY, 195, dt);
                    Y += Sin(T * 9) * 45 * dt;
                    break;
                case EnemyKind.Bubble:
                    X = HomeX + Sin(T * 0.9f) * 90; Y = HomeY + Sin(T * 1.95f) * 100;
                    break;
                case EnemyKind.Spider: Dangle(s, dt, ax, dy); break;
                case EnemyKind.Ghost:
                    if (ax < 1100 && ay < 800) MoveTowards(px, py, 132, dt);
                    else MoveTowards(HomeX, HomeY, 135, dt);
                    break;
                case EnemyKind.Bat:
                    if (State == 0)
                    {
                        Y = HomeY + Sin(T * 2) * 12; X = HomeX;
                        if (ax < 600 && dy > -100 && dy < 750 && Cool <= 0) { State = 1; stateTime = 0; targetX = px; targetY = py; }
                    }
                    else if (State == 1)
                    {
                        MoveTowards(targetX, targetY, 600, dt);
                        if (stateTime > 1.4f || (Math.Abs(X - targetX) < 8 && Math.Abs(Y - targetY) < 8)) { State = 2; stateTime = 0; }
                    }
                    else
                    {
                        MoveTowards(HomeX, HomeY, 315, dt);
                        if (Math.Abs(X - HomeX) < 6 && Math.Abs(Y - HomeY) < 14) { State = 0; Cool = 1.07f; }
                    }
                    break;
            }
        }

        private void Dangle(Session s, float dt, float ax, float dy)
        {
            if (State == 0) // hanging
            {
                Y = HomeY + Sin(T * 1.7f) * 26;
                if (ax < 230 && dy > 40 && Cool <= 0) { State = 1; stateTime = 0; }
            }
            else if (State == 1) // drop
            {
                Y += 810 * dt;
                if (Y >= Math.Min(s.P.Y - 22, -H / 2) || Y - HomeY > 700 || stateTime > 1.3f) { State = 2; stateTime = 0; }
            }
            else if (State == 2) { if (stateTime > 0.4f) State = 3; }
            else
            {
                Y -= 330 * dt;
                if (Y <= HomeY) { Y = HomeY; State = 0; Cool = 0.93f; }
            }
        }

        private void Hop(Session s, float dt, float dx, float ax, float ay)
        {
            var level = s.Level;
            float bottom = Y + H / 2;
            VY += 1900 * dt;
            float ny = bottom + VY * dt;
            bool grounded = false;
            if (VY >= 0)
            {
                var list = level.CellBlocks(level.CellOf(X));
                for (int i = 0; i < list.Count; i++)
                {
                    var b = list[i];
                    if (b.Open || X < b.X || X > b.Right || b.Y < bottom - 1 || b.Y > ny) continue;
                    ny = b.Y; VY = 0; VX = 0; grounded = true;
                }
            }
            Y = ny - H / 2;
            if (Y > 400) { Alive = false; return; }
            float nx = X + VX * dt;
            if (nx < 40 || nx > level.Width - 40 || level.Solid(nx + Math.Sign(VX) * W / 2, Y)) VX = -VX;
            else X = nx;
            if (grounded && Cool <= 0)
            {
                Cool = 0.9f;
                if (ax < 900 && ay < 400) Dir = dx > 0 ? 1 : -1; else Dir = -Dir;
                if (!level.Supported(X + Dir * 200, ny)) Dir = -Dir;
                if (level.Supported(X + Dir * 200, ny)) VX = Dir * 315;
                VY = -640;
            }
        }
    }
}
