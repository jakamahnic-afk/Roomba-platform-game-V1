// Screen flow: title, name entry, story, playing, pause, level summary, upgrade, final, scores, help.
using System;
using System.Collections.Generic;

namespace RoombaGame
{
    internal enum Screen { Title, Name, Story, Playing, Paused, Summary, Upgrade, Final, Scores, HowTo, Mini }

    internal sealed class App
    {
        public const float Step = 1f / 120f;
        private const string Letters = " ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        public Screen Screen = Screen.Title;
        public Session Session;
        public RunRecord Run;
        public LevelResult Result;
        public MiniGame Mini; // the bonus stage being played or paused
        public readonly ScoreBook Book;
        public bool QuitRequested;
        public float ViewW = 1920;

        private float time, screenTime;
        private int menu;
        private readonly char[] name = new char[8];
        private int cursor;
        private int previousBest;
        private int armed = -1; // pause entry waiting for a second press
        private float repeat;

        public App(string scoreFile)
        {
            Book = new ScoreBook(scoreFile);
            Audio.SetTrack(0);
        }

        public void Go(Screen s)
        {
            Screen = s;
            screenTime = 0;
            menu = 0;
            armed = -1;
        }

        // ------------------------------------------------------------ flow
        private List<string> TitleMenu()
        {
            var items = new List<string>();
            foreach (var r in Book.Resumable(2)) items.Add("Continue " + r.Player + (r.MiniDue ? " - bonus " + r.Cleared : " - level " + (r.Cleared + 1)));
            items.Add("New game");
            items.Add("High scores");
            items.Add("How to play");
            items.Add("Sound effects: " + (Audio.SoundOn ? "on" : "off"));
            items.Add("Music: " + (Audio.MusicOn ? "on" : "off"));
            items.Add("Quit");
            return items;
        }

        public void StartRun(string player)
        {
            Run = RunRecord.New(player);
            StartLevel(1);
        }

        public void StartMini(int index)
        {
            Mini = MiniGame.Create(index);
            Session = null;
            Audio.SetTrack(9 + index);
            Go(Screen.Mini);
        }

        public void StartLevel(int number)
        {
            Mini = null;
            Session = new Session(number, ViewW);
            Audio.SetTrack(Session.Scene == SceneKind.Lonely ? 8 : number);
            Go(Screen.Playing);
        }

        public void FinishLevel()
        {
            Record();
            Audio.SetTrack(Session.Level.Number == 3 ? 8 : 0);
            Go(Screen.Summary);
        }

        private void Record()
        {
            Result = Session.Result();
            int i = Session.Level.Number - 1;
            previousBest = Book.BestLevel(i, Run);
            Run.LevelScores[i] = Result.Total;
            Run.Cleared = Math.Max(Run.Cleared, i + 1);
            Run.Total = Run.Sum();
            Run.Deaths += Result.Deaths;
            Run.Socks += Result.SockCount;
            Run.Puzzles += Result.PuzzleCount;
            Run.PlaySeconds += Result.Time;
            Run.Unfinished = 0;
            Run.Result = Run.Cleared >= Levels.Count ? "completed" : "in progress";
            Book.Save(Run);
        }

        /// <summary>Records points from a level that was left unfinished.</summary>
        public void Abandon()
        {
            // a bonus stage is saved the moment it ends; an unfinished one is simply played again
            if (Run == null || Session == null || Mini != null) return;
            if (Screen != Screen.Playing && Screen != Screen.Paused) return;
            // the trophy is already taken: count the level as won
            if (Session.Complete || Session.Scene == SceneKind.Loss) { Record(); return; }
            if (Run.Cleared == 0 && Session.Score == 0) return;
            Run.Unfinished = Math.Max(Run.Unfinished, Session.Score); // keep the best try
            Run.PlaySeconds += Session.Time;
            Run.Deaths += Session.Deaths;
            Run.Result = "quit";
            Book.Save(Run);
        }

        public void Pause()
        {
            if ((Screen == Screen.Playing && !Session.Complete) || (Screen == Screen.Mini && Mini.Playing)) Go(Screen.Paused);
        }

        // ------------------------------------------------------------ update
        private void MenuMove(Controls c, int count)
        {
            if (c.UpP) { menu = (menu + count - 1) % count; Audio.Play(Sfx.Menu); }
            if (c.DownP) { menu = (menu + 1) % count; Audio.Play(Sfx.Menu); }
        }

        private static bool Confirm(Controls c) { return c.UseP || c.ShootP; }

        public void Update(float dt, Controls c)
        {
            time += dt; screenTime += dt;
            switch (Screen)
            {
                case Screen.Title: UpdateTitle(c); break;
                case Screen.Name: UpdateName(c); break;
                case Screen.Story:
                    if (c.BackP) Go(Screen.Title);
                    else if (screenTime > 0.4f && Confirm(c)) { Audio.Play(Sfx.Select); StartRun(new string(name).Trim().Length == 0 ? "ROOMBA" : new string(name).Trim()); }
                    break;
                case Screen.Playing:
                    if (c.BackP) { Pause(); break; }
                    Session.ViewW = ViewW;
                    Session.Update(dt, c);
                    if (Session.Complete && Session.CompleteTime > 2.2f) FinishLevel();
                    break;
                case Screen.Paused: UpdatePause(c); break;
                case Screen.Mini: UpdateMini(dt, c); break;
                case Screen.Summary:
                    if (Confirm(c) || c.UpP)
                    {
                        if (screenTime < 2.6f) screenTime = 2.6f; // skip the count-up
                        else if (screenTime >= 3.4f) { Audio.Play(Sfx.Select); if (Session.Level.Number < Levels.Count) { if (Session.Level.Number != 3) Audio.Play(Sfx.Fanfare); Go(Screen.Upgrade); } else Go(Screen.Final); }
                    }
                    break;
                case Screen.Upgrade:
                    if (screenTime > 0.8f && Confirm(c)) { Audio.Play(Sfx.Select); StartMini(Session.Level.Number - 1); }
                    break;
                case Screen.Final:
                    if (screenTime > 1.5f && Confirm(c)) { Audio.Play(Sfx.Select); Go(Screen.Title); }
                    break;
                default:
                    if (c.BackP || (screenTime > 0.2f && Confirm(c))) { Audio.Play(Sfx.Select); Go(Screen.Title); }
                    break;
            }
        }

        private void UpdateTitle(Controls c)
        {
            var items = TitleMenu();
            MenuMove(c, items.Count);
            if (!Confirm(c)) return;
            Audio.Play(Sfx.Select);
            string pick = items[Math.Min(menu, items.Count - 1)];
            if (pick.StartsWith("Continue"))
            {
                Run = Book.Resumable(2)[Math.Min(menu, items.Count - 1)];
                Run.Result = "in progress";
                if (Run.MiniDue) StartMini(Run.Cleared - 1);
                else StartLevel(Run.Cleared + 1);
            }
            else if (pick == "New game")
            {
                string last = Book.LastPlayer;
                for (int i = 0; i < name.Length; i++) name[i] = i < last.Length && Letters.IndexOf(last[i]) >= 0 ? last[i] : ' ';
                cursor = 0;
                Go(Screen.Name);
            }
            else if (pick == "High scores") Go(Screen.Scores);
            else if (pick == "How to play") Go(Screen.HowTo);
            else if (pick.StartsWith("Sound")) Audio.SoundOn = !Audio.SoundOn;
            else if (pick.StartsWith("Music")) Audio.MusicOn = !Audio.MusicOn;
            else QuitRequested = true;
        }

        private void UpdateMini(float dt, Controls c)
        {
            if (c.BackP && !Mini.Finished) { Go(Screen.Paused); return; }
            bool done = Mini.Finished;
            Mini.Update(dt, c);
            if (!done && Mini.Finished) SaveMini(Mini.Score, Mini.Time);
            else if (Mini.CanLeave && c.UseP) { Audio.Play(Sfx.Select); StartLevel(Mini.Index + 2); } // ENTER only: Space may still be hammering
        }

        private void SaveMini(int score, float seconds)
        {
            Run.MiniScores[Mini.Index] = score;
            Run.Total = Run.Sum();
            Run.PlaySeconds += seconds;
            Run.Result = "in progress";
            Book.Save(Run);
        }

        private void UpdateName(Controls c)
        {
            int i = Math.Max(0, Letters.IndexOf(name[cursor]));
            bool again = false;
            if (c.UpP || c.DownP) repeat = 0.4f;
            else if (c.Up || c.Down) { repeat -= Step; if (repeat <= 0) { repeat = 0.09f; again = true; } }
            if (c.UpP || (again && c.Up)) { name[cursor] = Letters[(i + 1) % Letters.Length]; Audio.Play(Sfx.Menu); }
            else if (c.DownP || (again && c.Down)) { name[cursor] = Letters[(i + Letters.Length - 1) % Letters.Length]; Audio.Play(Sfx.Menu); }
            if (c.LeftP) { cursor = Math.Max(0, cursor - 1); Audio.Play(Sfx.Menu); }
            if (c.RightP) { cursor = Math.Min(name.Length - 1, cursor + 1); Audio.Play(Sfx.Menu); }
            if (c.BackP) Go(Screen.Title);
            else if (c.UseP) { Audio.Play(Sfx.Select); Go(Screen.Story); }
        }

        private void UpdatePause(Controls c)
        {
            MenuMove(c, 6);
            if (menu != armed) armed = -1;
            var back = Mini != null ? Screen.Mini : Screen.Playing;
            if (c.BackP) { Screen = back; return; }
            if (!Confirm(c)) return;
            Audio.Play(Sfx.Select);
            if ((menu == 2 || menu == 5 || (menu == 1 && Mini != null)) && armed != menu) { armed = menu; return; }
            switch (menu)
            {
                case 0: Screen = back; break;
                case 1:
                    if (Mini == null) { Session.ReturnToDock(); Screen = Screen.Playing; }
                    else { SaveMini(0, Mini.Time); StartLevel(Mini.Index + 2); } // skip the bonus stage
                    break;
                case 2: if (Mini == null) StartLevel(Session.Level.Number); else StartMini(Mini.Index); break;
                case 3: Audio.SoundOn = !Audio.SoundOn; break;
                case 4: Audio.MusicOn = !Audio.MusicOn; break;
                default: Abandon(); Mini = null; Audio.SetTrack(0); Go(Screen.Title); break;
            }
        }

        // ------------------------------------------------------------ drawing
        public void Draw(Renderer r)
        {
            ViewW = r.ViewW;
            switch (Screen)
            {
                case Screen.Title: DrawTitle(r); break;
                case Screen.Name: DrawName(r); break;
                case Screen.Story: DrawStory(r); break;
                case Screen.Playing: Hud.World(r, Session, time); Hud.Overlay(r, Session, TotalBefore(), time); break;
                case Screen.Paused: DrawPause(r); break;
                case Screen.Mini:
                    Mini.SaveError = Book.Error;
                    Mini.Draw(r);
                    break;
                case Screen.Summary: DrawSummary(r); break;
                case Screen.Upgrade: DrawUpgrade(r); break;
                case Screen.Final: DrawFinal(r); break;
                case Screen.Scores: DrawScores(r); break;
                case Screen.HowTo: DrawHowTo(r); break;
            }
        }

        /// <summary>Points from the other levels of this run (the current level shows live).</summary>
        private int TotalBefore()
        {
            if (Run == null) return 0;
            int t = 0;
            for (int i = 0; i < 5; i++) if (i != Session.Level.Number - 1) t += Run.LevelScores[i];
            foreach (var v in Run.MiniScores) t += Math.Max(0, v);
            return t;
        }

        private static float Sin(float v) { return (float)Math.Sin(v); }

        private void Sky(Renderer r)
        {
            r.ResetCamera();
            float w = r.ViewW;
            r.RectV(0, 0, w, 700, C.Hex(0x3B2A86), C.Hex(0xC76FD0));
            r.RectV(0, 700, w, 380, C.Hex(0xC76FD0), C.Hex(0xFFC1A8));
            for (int i = 0; i < 90; i++)
            {
                float x = (i * 223.7f + 37) % w, y = (i * 131.3f + 23) % 760;
                float tw = Math.Abs(Sin(time * 1.3f + i));
                r.Sparkle(x, y, 3 + tw * (i % 9 == 0 ? 18 : 7), C.Hex(0xFFFFFF, 0.35f + 0.55f * tw));
            }
            for (int i = 0; i < 22; i++)
            {
                float x = (i * 419.3f + time * (8 + i % 5 * 5)) % (w + 200) - 100;
                float y = 1080 - (time * (24 + i % 7 * 9) + i * 197) % 1200;
                if (i % 3 == 0) r.Heart(x, y, 10 + i % 4 * 4, C.Hex(0xFFB6D9, 0.55f));
                else r.Glow(x, y, 20 + i % 5 * 12, C.Hex(i % 2 == 0 ? 0xFFE9A0 : 0xA0F0FF, 0.45f));
            }
            // cloud floor
            for (int i = 0; i < 16; i++)
            {
                float x = i * w / 14f - 40 + Sin(time * 0.6f + i) * 14;
                r.Circle(x, 1090, 110 + (i * 37 % 50), C.Hex(0xFFE3F1, 0.95f));
            }
        }

        private void Card(Renderer r, float x, float y, float w, float h)
        {
            r.RoundRect(x - 6, y - 2, w + 12, h + 14, 46, C.Hex(0x2B1B4A, 0.35f));
            r.RoundRect(x - 6, y - 6, w + 12, h + 12, 46, Art.Ink);
            r.RoundRectV(x, y, w, h, 40, C.Hex(0xFFFFFF, 0.97f), C.Hex(0xF3E4FF, 0.97f));
        }

        private void Hint(Renderer r, string text)
        {
            float a = 0.65f + 0.35f * Sin(time * 4);
            r.Shadow(text, r.ViewW / 2, 1024, 32, C.Alpha(C.White, a), 0.5f, false);
        }

        private void Menu(Renderer r, IList<string> items, float x, float y, float step, float width)
        {
            for (int i = 0; i < items.Count; i++)
            {
                bool on = i == menu;
                float grow = on ? 1.04f + Sin(time * 6) * 0.012f : 1;
                float w = width * grow, h = (step - 12) * grow;
                float top = y + i * step - (h - (step - 12)) / 2;
                r.RoundRect(x - w / 2 - 4, top - 4, w + 8, h + 8, h / 2 + 4, Art.Ink);
                r.RoundRectV(x - w / 2, top, w, h, h / 2, on ? C.Hex(0xFFC9E3) : C.Hex(0xFFFFFF), on ? C.Hex(0xFF6FAE) : C.Hex(0xDCCBFA));
                r.RoundRect(x - w / 2 + 24, top + 6, w - 48, 8, 4, C.Hex(0xFFFFFF, 0.55f));
                r.Text(items[i], x, top + h / 2 - 25, 38, on ? C.White : Art.Ink, 0.5f, false);
                if (on) { r.Heart(x - w / 2 - 36, top + h / 2, 17, C.Hex(0xFF8FC0)); r.Heart(x + w / 2 + 36, top + h / 2, 17, C.Hex(0xFF8FC0)); }
            }
        }

        private RoombaLook Pose(int tier, Mood mood)
        {
            var k = new RoombaLook();
            k.Tier = tier; k.Facing = 1; k.Time = time; k.Mood = mood; k.Flames = tier >= 3; k.Hovering = tier >= 5; k.BinFill = 0.5f;
            return k;
        }

        private void DrawTitle(Renderer r)
        {
            Sky(r);
            float w = r.ViewW, cx = w / 2;
            float bounce = Sin(time * 2.2f) * 8;
            r.Glow(cx, 190, 620, C.Hex(0xFFD9F4, 0.45f));
            r.Fancy("ROOMBA", cx, 30 + bounce, 200, C.White, C.Hex(0x8CE8FF), C.Hex(0x5B2E9B), 0.5f);
            r.Fancy("THE GREAT CLEAN-UP", cx, 245 + bounce, 86, C.Hex(0xFFF6A8), C.Hex(0xFF8FC0), C.Hex(0x5B2E9B), 0.5f);
            var entries = TitleMenu();
            Menu(r, entries, cx, entries.Count > 7 ? 400 : 410, entries.Count > 7 ? 74 : 82, 640);

            var mood = ((int)(time / 3) % 3) == 1 ? Mood.Happy : ((int)(time / 3) % 3) == 2 ? Mood.Excited : Mood.Normal;
            float hop = Math.Abs(Sin(time * 3)) * 26;
            r.Ellipse(cx - 610, 935, 170, 24, C.Hex(0x2B1B4A, 0.25f));
            Art.Roomba(r, cx - 610, 925 - hop, 3.1f, Pose(5, mood));
            var bunny = Enemy.Create(EnemyKind.DustBunny, 0, 0);
            bunny.T = time; bunny.HomeX = 100;
            r.SetCamera(-(cx + 610) / 2.6f, -(885 - Math.Abs(Sin(time * 3 + 1.5f)) * 20) / 2.6f, 2.6f);
            bunny.X = 0; bunny.Y = 0;
            Art.Pest(r, bunny, time, -1000);
            r.ResetCamera();
            if (Book.Error != null) r.Shadow(Book.Error, cx, 985, 26, C.Red, 0.5f, false);
            Hint(r, "UP / DOWN choose     ENTER select");
        }

        private void DrawName(Renderer r)
        {
            Sky(r);
            float cx = r.ViewW / 2;
            Card(r, cx - 560, 230, 1120, 560);
            r.Fancy("WHO IS CLEANING?", cx, 270, 82, C.Hex(0xFF9CCB), C.Hex(0x9C5FE0), C.White, 0.5f);
            for (int i = 0; i < name.Length; i++)
            {
                float x = cx - 448 + i * 128;
                bool on = i == cursor;
                float lift = on ? Sin(time * 6) * 4 : 0;
                r.RoundRect(x - 56, 445 + lift, 112, 140, 24, Art.Ink);
                r.RoundRectV(x - 51, 450 + lift, 102, 130, 20, on ? C.Hex(0xFFE0F0) : C.White, on ? C.Hex(0xFF8FC0) : C.Hex(0xD9CCF5));
                r.Text(name[i].ToString(), x, 462 + lift, 90, Art.Ink, 0.5f, true);
                if (on)
                {
                    r.Tri(x - 22, 430, x + 22, 430, x, 402, C.Hex(0xFF5CA8));
                    r.Tri(x - 22, 602, x + 22, 602, x, 630, C.Hex(0xFF5CA8));
                }
            }
            r.Text("UP / DOWN change letter     LEFT / RIGHT move     ENTER done", cx, 690, 34, Art.Ink, 0.5f, false);
            Art.Roomba(r, cx, 960, 2, Pose(1, Mood.Happy));
        }

        private void DrawStory(Renderer r)
        {
            Sky(r);
            float cx = r.ViewW / 2;
            Card(r, cx - 640, 130, 1280, 690);
            r.Fancy("THE HOUSE IS A MESS!", cx, 165, 78, C.Hex(0xFF9CCB), C.Hex(0x9C5FE0), C.White, 0.5f);
            string[] lines =
            {
                "The party is over. Crumbs, dust and stains are everywhere -",
                "and the mess has come ALIVE. Deep in the attic, the Dust Overlord",
                "is building an army of pests.",
                "",
                "One small, round, very brave vacuum cleaner can stop it.",
                "",
                "Clean EVERY speck to open the boss door.",
                "Beat the boss to earn an upgrade.",
                "Solve the number locks by adding the tiles 1 to 5."
            };
            for (int i = 0; i < lines.Length; i++) r.Text(lines[i], cx, 300 + i * 52, 36, Art.Ink, 0.5f, false);
            Art.Roomba(r, cx, 955, 2, Pose(1, Mood.Determined));
            Hint(r, "ENTER  -  start cleaning!");
        }

        private void DrawPause(Renderer r)
        {
            if (Mini != null) Mini.Draw(r); else Hud.World(r, Session, time);
            r.ResetCamera();
            r.Rect(0, 0, r.ViewW, 1080, C.Hex(0x2B1B4A, 0.65f));
            float cx = r.ViewW / 2;
            r.Fancy("PAUSED", cx, 110, 130, C.White, C.Hex(0x8CE8FF), C.Hex(0x5B2E9B), 0.5f);
            Menu(r, new[]
            {
                "Resume", Mini != null ? (armed == 1 ? "Stage points are lost. Sure?" : "Skip bonus stage") : "Go back to last base", armed == 2 ? "Press again to restart" : Mini != null ? "Restart stage" : "Restart level",
                "Sound effects: " + (Audio.SoundOn ? "on" : "off"), "Music: " + (Audio.MusicOn ? "on" : "off"), armed == 5 ? (Mini != null ? "Stage progress is lost. Sure?" : "Level progress is lost. Sure?") : "Quit to title"
            }, cx, 330, 90, 620);
            Hint(r, "ESC  -  resume");
        }

        private void DrawSummary(Renderer r)
        {
            Sky(r);
            float cx = r.ViewW / 2;
            var res = Result;
            Card(r, cx - 570, 40, 1140, 970);
            bool lostPip = Session.Level.Number == 3;
            r.Fancy(lostPip ? "SPOTLESS... BUT PIP IS GONE" : "LEVEL " + Session.Level.Number + " SPOTLESS!", cx, 62, lostPip ? 62 : 84, C.Hex(0xFFF27A), C.Hex(0xFF7FB0), C.Hex(0x5B2E9B), 0.5f);
            int sec = (int)res.Time, par = (int)res.Par;
            var rows = new List<string[]>
            {
                new[] { "Dirt vacuumed", res.Dirt.ToString("N0") },
                new[] { "Pests defeated", res.Enemies.ToString("N0") },
                new[] { "Boss beaten", res.Boss.ToString("N0") },
                new[] { "Number locks solved (" + res.PuzzleCount + "/" + Session.Level.Puzzles.Count + ")", res.Puzzles.ToString("N0") },
                new[] { "Dust bin emptied", res.Bin.ToString("N0") },
                new[] { "Golden socks (" + res.SockCount + "/" + Session.TotalSocks + ")", res.Socks.ToString("N0") },
                new[] { "Spotless bonus", res.Spotless.ToString("N0") },
                new[] { "Time " + (sec / 60) + ":" + (sec % 60).ToString("00") + " (target " + (par / 60) + ":" + (par % 60).ToString("00") + ")", res.TimeBonus.ToString("N0") },
                new[] { "Battery left", res.Battery.ToString("N0") },
                res.Deaths == 0 ? new[] { "Never ran flat!", res.NoDeath.ToString("N0") } : new[] { "Ran flat " + res.Deaths + "x", "-" + res.Penalty.ToString("N0") }
            };
            int shown = (int)(screenTime * 5);
            for (int i = 0; i < rows.Count && i < shown; i++)
            {
                float y = 205 + i * 54;
                if (i % 2 == 0) r.RoundRect(cx - 500, y - 2, 1000, 52, 20, C.Hex(0xE9DAFF, 0.7f));
                r.Text(rows[i][0], cx - 470, y + 4, 34, Art.Ink, 0, false);
                r.Text(rows[i][1], cx + 470, y + 4, 34, C.Hex(0x7A3FD0), 1, false);
            }
            if (screenTime > 2.2f)
            {
                float k = Math.Min(1, (screenTime - 2.2f) * 2);
                r.Fancy("LEVEL SCORE  " + ((int)(res.Total * k)).ToString("N0"), cx, 760, 72, C.White, C.Hex(0x6FE8FF), C.Hex(0x5B2E9B), 0.5f);
                r.Text("Total so far: " + Run.Total.ToString("N0"), cx, 865, 40, Art.Ink, 0.5f, false);
                string best = previousBest == 0 ? "First clear of this level!" : res.Total > previousBest ? "NEW LEVEL RECORD!  (was " + previousBest.ToString("N0") + ")" : "Level record: " + previousBest.ToString("N0");
                r.Text(best, cx, 920, 34, res.Total > previousBest ? C.Hex(0xE8456A) : C.Hex(0x7A68A8), 0.5f, false);
                if (Book.Error != null) r.Text(Book.Error, cx, 964, 26, C.Red, 0.5f, false);
                // three stars: finished, no flat battery, under target time
                bool[] stars = { true, res.Deaths == 0, res.Time <= res.Par };
                for (int i = 0; i < 3; i++)
                {
                    
                    float x = cx + 640, y = 300 + i * 170;
                    r.Star(x, y, 74, 5, 0.52f, Sin(time * 2 + i) * 0.15f, Art.Ink);
                    r.Star(x, y, 62, 5, 0.52f, Sin(time * 2 + i) * 0.15f, stars[i] ? C.Gold : C.Hex(0x8F80BA));
                    r.Shadow(i == 0 ? "CLEAN" : i == 1 ? "SAFE" : "FAST", x, y + 58, 28, C.White, 0.5f, false);
                }
                Art.Roomba(r, cx - 750, 900 - Math.Abs(Sin(time * 4)) * 40, 2.4f, Pose(Session.Level.Number, lostPip ? Mood.Sad : Mood.Excited));
            }
            Hint(r, "ENTER  -  continue");
        }

        private void DrawUpgrade(Renderer r)
        {
            Sky(r);
            float cx = r.ViewW / 2;
            int tier = Session.Level.Number + 1;
            string[] names = { "", "BRUSH KIT", "TURBO JETS", "HYDRO TANK", "HOVER CORE" };
            string[][] text =
            {
                new string[0],
                new[] { "Spinning side brushes pull in dirt from much farther away.", "Faster wheels, bigger dust bin, one extra battery cell." },
                new[] { "Press UP again in mid-air for a DOUBLE JUMP.", "Stronger pellets and a bigger dust bin." },
                new[] { "Water shots wash away STAINS and hit twice as hard.", "Drive over a stain to mop it. One extra battery cell." },
                new[] { "Hold UP while falling to HOVER and glide.", "Triple shot, golden armour, wings and a tiny crown!" }
            };
            for (int i = 0; i < 12; i++)
            {
                float a = time * 0.4f + i * 0.5236f;
                r.Tri(cx, 540, cx + (float)Math.Cos(a - 0.11f) * 800, 540 + (float)Math.Sin(a - 0.11f) * 800, cx + (float)Math.Cos(a + 0.11f) * 800, 540 + (float)Math.Sin(a + 0.11f) * 800, C.Hex(0xFFF3C0, 0.16f));
            }
            r.Fancy("UPGRADE!", cx, 60, 140, C.Hex(0xFFF27A), C.Hex(0xFF7FB0), C.Hex(0x5B2E9B), 0.5f);
            r.Fancy(names[tier - 1], cx, 232, 82, C.White, C.Hex(0x8CE8FF), C.Hex(0x5B2E9B), 0.5f);
            r.Glow(cx, 560, 420, C.Hex(0xFFFFFF, 0.6f));
            float appear = Math.Min(1, screenTime * 1.4f);
            var pose = Pose(tier, screenTime < 2 ? Mood.Excited : Mood.Happy);
            if (screenTime < 0.7f) Art.Roomba(r, cx, 700, 4.6f, Pose(tier - 1, Mood.Excited));
            else Art.Roomba(r, cx, 700 - Math.Abs(Sin(time * 2.5f)) * 24, 4.6f * (0.85f + 0.15f * appear), pose);
            for (int i = 0; i < 14; i++)
            {
                float a = time + i * 0.449f;
                r.Sparkle(cx + (float)Math.Cos(a) * 390, 560 + (float)Math.Sin(a) * 190, 12 + 10 * Math.Abs(Sin(time * 3 + i)), C.Hex(0xFFF7B0));
            }
            Card(r, cx - 620, 790, 1240, 170);
            var lines = text[tier - 1];
            for (int i = 0; i < lines.Length; i++) r.Text(lines[i], cx, 825 + i * 56, 38, Art.Ink, 0.5f, false);
            Hint(r, "ENTER  -  bonus stage: " + MiniGame.Names[tier - 2]);
        }

        private static string Rank(int total) { return total >= 108000 ? "S" : total >= 94000 ? "A" : total >= 80000 ? "B" : "C"; }

        private void DrawFinal(Renderer r)
        {
            Sky(r);
            float cx = r.ViewW / 2;
            uint[] confetti = { C.Hex(0xFF8FC0), C.Hex(0xFFE066), C.Hex(0x8CF0C0), C.Hex(0x8CD8FF), C.Hex(0xC9A0FF) };
            for (int i = 0; i < 110; i++)
            {
                float x = (i * 173.9f) % r.ViewW + Sin(time * 2 + i) * 30, y = (time * (120 + i % 9 * 22) + i * 97) % 1150 - 40;
                r.Ellipse(x, y, 7, 3 + 9 * Math.Abs(Sin(time * 5 + i)), time * 2 + i, confetti[i % 5]);
            }
            r.Fancy("THE HOUSE IS SPOTLESS!", cx, 20, 100, C.Hex(0xFFF27A), C.Hex(0xFF7FB0), C.Hex(0x5B2E9B), 0.5f);

            Card(r, cx - 880, 170, 820, 830);
            r.Text(Run.Player, cx - 470, 190, 56, C.Hex(0x7A3FD0), 0.5f, true);
            for (int i = 0; i < 6; i++)
            {
                float y = 264 + i * 54;
                if (i % 2 == 0) r.RoundRect(cx - 840, y - 2, 740, 50, 20, C.Hex(0xE9DAFF, 0.7f));
                r.Text(i < 5 ? (i + 1) + ".  " + Levels.Names[i] : "Bonus stages", cx - 815, y + 3, 34, Art.Ink, 0, false);
                int bonus = 0;
                foreach (var v in Run.MiniScores) bonus += Math.Max(0, v);
                r.Text((i < 5 ? Run.LevelScores[i] : bonus).ToString("N0"), cx - 125, y + 3, 34, C.Hex(0x7A3FD0), 1, false);
            }
            r.Fancy("TOTAL  " + Run.Total.ToString("N0"), cx - 470, 610, 72, C.White, C.Hex(0x6FE8FF), C.Hex(0x5B2E9B), 0.5f);
            int sec = (int)Run.PlaySeconds;
            r.Text("Time " + (sec / 60) + ":" + (sec % 60).ToString("00") + "    Socks " + Run.Socks + "    Locks " + Run.Puzzles + "    Flat " + Run.Deaths + "x", cx - 470, 710, 32, Art.Ink, 0.5f, false);
            r.Text("RANK", cx - 470, 765, 34, C.Hex(0x7A68A8), 0.5f, false);
            r.Fancy(Rank(Run.Total), cx - 470, 800, 150, C.Hex(0xFFF27A), C.Hex(0xE8A11E), C.Hex(0x5B2E9B), 0.5f);

            Card(r, cx + 60, 170, 820, 620);
            r.Text("HIGH SCORES", cx + 470, 190, 56, C.Hex(0x7A3FD0), 0.5f, true);
            Table(r, cx + 95, 285, 750, 7, 58);
            Art.Trophy(r, cx + 300, 990, 1.5f);
            Art.Pip(r, cx + 750, 870 + Sin(time * 3) * 14, time, false, -1);
            r.Text("PIP:  Best friends.  Cleanest house ever!", cx + 470, 690, 30, C.Hex(0xE8456A), 0.5f, false);
            Art.Roomba(r, cx + 560, 990 - Math.Abs(Sin(time * 4)) * 50, 2.6f, Pose(5, Mood.Excited));
            Hint(r, "ENTER  -  back to title        (all scores are saved in scores.csv)");
        }

        private void Table(Renderer r, float x, float y, float w, int rows, float step)
        {
            var top = Book.Top(rows);
            if (top.Count == 0) { r.Text("No scores yet - go clean something!", x + w / 2, y + 40, 34, Art.Ink, 0.5f, false); return; }
            for (int i = 0; i < top.Count; i++)
            {
                var run = top[i];
                float ry = y + i * step;
                bool mine = run == Run;
                if (mine || i % 2 == 0) r.RoundRect(x, ry - 2, w, step - 6, 18, mine ? C.Hex(0xFFC9E3) : C.Hex(0xE9DAFF, 0.7f));
                r.Text((i + 1) + ".", x + 18, ry + 3, 32, Art.Ink, 0, false);
                r.Text(run.Player, x + 80, ry + 3, 32, Art.Ink, 0, false);
                r.Text(run.Cleared + "/5", x + w * 0.52f, ry + 3, 32, C.Hex(0x7A68A8), 0.5f, false);
                r.Text(run.Started.ToString("dd.MM.yy"), x + w * 0.68f, ry + 3, 30, C.Hex(0x7A68A8), 0.5f, false);
                r.Text((run.Total + run.Unfinished).ToString("N0"), x + w - 18, ry + 3, 32, C.Hex(0x7A3FD0), 1, false);
            }
        }

        private void DrawScores(Renderer r)
        {
            Sky(r);
            float cx = r.ViewW / 2;
            Card(r, cx - 620, 60, 1240, 930);
            r.Fancy("HIGH SCORES", cx, 90, 90, C.Hex(0xFFF27A), C.Hex(0xFF7FB0), C.Hex(0x5B2E9B), 0.5f);
            Table(r, cx - 560, 240, 1120, 10, 62);
            var parts = new List<string>();
            for (int i = 0; i < 5; i++) parts.Add("L" + (i + 1) + " " + Book.BestLevel(i, null).ToString("N0"));
            r.Text("Best per level:   " + string.Join("     ", parts.ToArray()), cx, 900, 32, Art.Ink, 0.5f, false);
            Hint(r, "ENTER  -  back");
        }

        private void DrawHowTo(Renderer r)
        {
            Sky(r);
            float cx = r.ViewW / 2;
            Card(r, cx - 700, 50, 1400, 950);
            r.Fancy("HOW TO PLAY", cx, 75, 86, C.Hex(0xFF9CCB), C.Hex(0x9C5FE0), C.White, 0.5f);
            string[][] rows =
            {
                new[] { "LEFT / RIGHT", "Drive" },
                new[] { "UP", "Jump (hold for higher). Later: double jump and hover" },
                new[] { "DOWN", "Drop through shelves. Hold on floor: TURBO (stuck grime)" },
                new[] { "SPACE", "Shoot. Cobwebs must be shot; stains need water" },
                new[] { "ENTER", "Pick up, use, pull switches, press number tiles" },
                new[] { "ESC", "Pause menu" },
                new[] { "JOYPAD", "D-pad move, A jump, X use, B shoot, START pause" }
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float y = 205 + i * 66;
                r.RoundRectV(cx - 650, y, 300, 60, 22, C.Hex(0xFFC9E3), C.Hex(0xFF6FAE));
                r.Text(rows[i][0], cx - 500, y + 10, 34, C.White, 0.5f, false);
                r.Text(rows[i][1], cx - 320, y + 10, 34, Art.Ink, 0, false);
            }
            string[] tips =
            {
                "Vacuum every speck in a level to open the boss door. The pink arrow finds what is left.",
                "When the dust bin is full, empty it at a home base (ENTER). Home bases are checkpoints.",
                "Number locks: press ENTER on tiles until they add up to the target with the right count."
            };
            for (int i = 0; i < tips.Length; i++) r.Text(tips[i], cx, 690 + i * 56, 32, Art.Ink, 0.5f, false);
            for (int v = 1; v <= 5; v++) Art.NumberTile(r, cx - 200 + (v - 1) * 100, 910, v, false, false, time);
            Hint(r, "ENTER  -  back");
        }
    }
}
