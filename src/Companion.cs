// Pip, the little flying friend (levels 2-3, lost, back in level 5) and the story scenes.
using System;

namespace RoombaGame
{
    internal enum SceneKind { None, Meet, Loss, Lonely, Return }

    internal sealed partial class Session
    {
        public SceneKind Scene;
        public int SceneLine;
        public float SceneTime, LineTime;
        public bool HasPip, CageOpen;
        public float PipX, PipY;
        public const float CageX = 5000, ToasterX = 760;
        public bool MetPip;
        private float pipZap = 1;

        public bool HasToaster { get { return Level.Number == 2; } }
        public bool HasCage { get { return Level.Number == 5 && !CageOpen; } }

        private static readonly string[][] MeetLines =
        {
            new[] { "???", "Help!  I'm stuck under the toaster!  Is somebody out there?" },
            new[] { "ROOMBA", "VRRRRRRM!!  (Hold tight, I'll suck those crumbs away.)" },
            new[] { "PIP", "POP!  I'm free!  I am Pip.  Three whole weeks under there!" },
            new[] { "PIP", "You saved me! I will help you clean. I can zap pests, watch!" },
            new[] { "ROOMBA", "Beep boop!  (Welcome aboard, little friend.)" }
        };
        private static readonly string[][] LossLines =
        {
            new[] { "PIP", "We did it! Best team in the whole house!" },
            new[] { "???", "SSSSLLLLUUUURP!  A giant hose bursts through the ceiling!" },
            new[] { "PIP", "ROOMBA!  It's pulling me!  I can't hold on!" },
            new[] { "DUST OVERLORD", "Your little friend is MINE now.  Ha ha haaa!" },
            new[] { "ROOMBA", "BEEEEP!!  (PIP!  NOOOOO!)" },
            new[] { "ROOMBA", "...  (I will find you.  I promise.)" }
        };
        private static readonly string[][] LonelyLines =
        {
            new[] { "ROOMBA", "Beep...  (It is so quiet without Pip.)" },
            new[] { "ROOMBA", "Boop.  (Upstairs is the attic. Clean the garage, then climb. Hold on, Pip.)" }
        };
        private static readonly string[][] ReturnLines =
        {
            new[] { "???", "...beep?  Something is rattling inside that dusty cage..." },
            new[] { "PIP", "ROOMBA?!  Is it really you?  You came for me!" },
            new[] { "ROOMBA", "BEEP BOOP!!  (Stand back!)" },
            new[] { "PIP", "FREE!  Now let's show that Overlord what best friends can do!" }
        };

        public string[] CurrentLine
        {
            get
            {
                var set = Scene == SceneKind.Meet ? MeetLines : Scene == SceneKind.Loss ? LossLines : Scene == SceneKind.Lonely ? LonelyLines : ReturnLines;
                return Scene == SceneKind.None ? null : set[Math.Min(SceneLine, set.Length - 1)];
            }
        }

        private int SceneLength
        {
            get { return Scene == SceneKind.Meet ? MeetLines.Length : Scene == SceneKind.Loss ? LossLines.Length : Scene == SceneKind.Lonely ? LonelyLines.Length : ReturnLines.Length; }
        }

        private void SetupStory()
        {
            HasPip = Level.Number == 3;
            PipX = P.X - 90; PipY = P.Y - 110;
            if (Level.Number == 4) StartScene(SceneKind.Lonely);
        }

        public void StartScene(SceneKind kind)
        {
            Scene = kind; SceneLine = 0; SceneTime = LineTime = 0;
            Shots.Clear();
            if (kind == SceneKind.Loss || kind == SceneKind.Lonely) Audio.SetTrack(8);
        }

        public void SkipScene()
        {
            while (Scene != SceneKind.None) NextLine();
        }

        private void NextLine()
        {
            SceneLine++; LineTime = 0;
            Audio.Play(Sfx.Menu);
            if (Scene == SceneKind.Loss && SceneLine == 1) { AddShake(30); Audio.Play(Sfx.Roar); Audio.Play(Sfx.Boom); }
            if (Scene == SceneKind.Loss && SceneLine == 3) { AddShake(16); Audio.Play(Sfx.Roar); }
            if (Scene == SceneKind.Loss && SceneLine == 4) Audio.Play(Sfx.Hurt);
            if (Scene == SceneKind.Meet && SceneLine == 2)
            {
                HasPip = true; PipX = ToasterX; PipY = -100;
                Audio.Play(Sfx.Fanfare); Cheer(ToasterX, -90, 3, 30, 500, 16);
            }
            if (Scene == SceneKind.Return && SceneLine == 3)
            {
                CageOpen = true; HasPip = true;
                PipX = CageX; PipY = -90;
                Audio.Play(Sfx.Fanfare); AddShake(14);
                Cheer(CageX, -90, 3, 40, 600, 18); Cheer(CageX, -90, 2, 16, 350, 22);
            }
            if (SceneLine < SceneLength) return;
            var done = Scene;
            Scene = SceneKind.None;
            if (done == SceneKind.Loss) { HasPip = false; Complete = true; CompleteTime = 1.2f; }
            if (done == SceneKind.Lonely) Audio.SetTrack(Level.Number);
            if (done == SceneKind.Meet) HasPip = true;
        }

        /// <summary>While a scene plays the world is frozen; ENTER moves to the next line.</summary>
        private void UpdateScene(float dt, Controls c)
        {
            SceneTime += dt; LineTime += dt;
            if (Invuln > 0) Invuln -= dt;
            MovePip(dt);
            UpdateCamera(dt);
            if ((LineTime > 0.4f && c.UseP) || LineTime > 7) NextLine(); // not SPACE: a player who is shooting would skip the story
        }

        private void MovePip(float dt)
        {
            if (!HasPip) return;
            float tx = P.X - P.Facing * 85, ty = P.Y - 105 + (float)Math.Sin(Anim * 3) * 12;
            if (Scene == SceneKind.Loss && SceneLine >= 1)
            {
                // dragged up into the hose
                tx = P.X + 260;
                ty = SceneLine == 1 ? P.Y - 200 : SceneLine == 2 ? P.Y - 340 + (float)Math.Sin(Anim * 40) * 10 : P.Y - 1400;
                if (SceneLine <= 2) tx += (float)Math.Sin(Anim * 33) * 14;
            }
            float k = Math.Min(1, dt * (Scene == SceneKind.Loss ? 2.2f : 6));
            PipX += (tx - PipX) * k; PipY += (ty - PipY) * k;
        }

        private void UpdatePip(float dt)
        {
            if (HasToaster && !MetPip && P.Grounded && Math.Abs(P.X - ToasterX) < 300) { MetPip = true; StartScene(SceneKind.Meet); return; }
            if (HasCage && P.X > CageX - 230 && P.Grounded) { StartScene(SceneKind.Return); return; }
            if (!HasPip) return;
            MovePip(dt);
            pipZap -= dt;
            if (pipZap > 0) return;
            float best = 460, dx = 0, dy = 0;
            foreach (var e in Level.Enemies)
            {
                if (!e.Alive) continue;
                float d = Math.Abs(e.X - PipX) + Math.Abs(e.Y - PipY);
                if (d < best) { best = d; dx = e.X - PipX; dy = e.Y - PipY; }
            }
            if (BossActive && Boss != null && !Boss.Dead && Math.Abs(Boss.X - PipX) < 800) { best = 0; dx = Boss.X - PipX; dy = Boss.Y - PipY; }
            if (best >= 460) return;
            pipZap = 1.7f;
            float len = (float)Math.Sqrt(dx * dx + dy * dy) + 1;
            var s = new Shot();
            s.Friendly = true; s.Kind = ShotKind.Pellet; s.X = PipX; s.Y = PipY;
            s.VX = dx / len * 900; s.VY = dy / len * 900; s.R = 10; s.Damage = 1; s.Life = 0.7f;
            Shots.Add(s);
            Audio.Play(Sfx.Shoot, 0.3f);
        }
    }
}
