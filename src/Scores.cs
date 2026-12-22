// Score log: one row per run in scores.csv. The same rows drive "Continue" and the high score table.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace RoombaGame
{
    internal sealed class RunRecord
    {
        public string Id, Player = "ROOMBA", Result = "in progress";
        public DateTime Started, Updated;
        public int Cleared, Total, Deaths, Socks, Puzzles, Unfinished;
        public float PlaySeconds;
        public readonly int[] LevelScores = new int[5];
        public readonly int[] MiniScores = { -1, -1, -1, -1 }; // bonus stages, -1 = not played yet

        /// <summary>The bonus stage after the last cleared level is still to be played.</summary>
        public bool MiniDue { get { return Cleared >= 1 && Cleared <= MiniScores.Length && MiniScores[Cleared - 1] < 0; } }

        public int Sum()
        {
            int t = 0;
            foreach (var v in LevelScores) t += v;
            foreach (var v in MiniScores) t += Math.Max(0, v);
            return t;
        }

        public static RunRecord New(string player)
        {
            var r = new RunRecord();
            r.Started = r.Updated = DateTime.Now;
            r.Id = r.Started.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
            r.Player = player;
            return r;
        }
    }

    internal sealed class ScoreBook
    {
        private const string Header = "run_id,started,updated,player,result,levels_cleared,total_score,play_seconds,deaths,golden_socks,puzzles_solved,level1,level2,level3,level4,level5,unfinished_level_points,bonus1,bonus2,bonus3,bonus4";
        private const string TimeFormat = "yyyy-MM-dd HH:mm:ss";

        public readonly string Path;
        public readonly List<RunRecord> Runs = new List<RunRecord>();
        public string Error;

        public ScoreBook(string path)
        {
            Path = path;
            Load();
            Recover();
        }

        private readonly List<string> unreadable = new List<string>(); // rows kept exactly as found
        private bool unsaved, recovered;

        private bool Load()
        {
            try
            {
                if (!File.Exists(Path)) return true;
                var lines = File.ReadAllLines(Path);
                unreadable.Clear();
                foreach (var line in lines)
                {
                    if (line.Length == 0 || line.StartsWith("run_id")) continue;
                    var r = Parse(line);
                    if (r == null) { unreadable.Add(line); continue; }
                    if (!Runs.Exists(delegate(RunRecord o) { return o.Id == r.Id; })) Runs.Add(r);
                }
                return true;
            }
            catch (IOException ex) { Error = "Could not read scores.csv: " + ex.Message; }
            catch (UnauthorizedAccessException ex) { Error = "Could not read scores.csv: " + ex.Message; }
            return false;
        }

        private void Recover()
        {
            try
            {
                if (!File.Exists(Path + ".unsaved.csv")) return;
                foreach (var line in File.ReadAllLines(Path + ".unsaved.csv"))
                {
                    var r = Parse(line);
                    if (r == null) continue;
                    var old = Runs.Find(delegate(RunRecord o) { return o.Id == r.Id; });
                    if (old != null && old.Updated >= r.Updated) continue;
                    Runs.Remove(old);
                    Runs.Add(r);
                    unsaved = recovered = true;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static DateTime ParseTime(string text)
        {
            DateTime t;
            if (DateTime.TryParseExact(text, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) return t;
            return DateTime.Parse(text, CultureInfo.CurrentCulture); // the file was re-saved by a spreadsheet
        }

        private static RunRecord Parse(string line)
        {
            var f = line.Split(',');
            if (f.Length < 17) return null;
            var inv = CultureInfo.InvariantCulture;
            try
            {
                var r = new RunRecord();
                r.Id = f[0];
                r.Started = ParseTime(f[1]);
                r.Updated = ParseTime(f[2]);
                r.Player = f[3]; r.Result = f[4];
                r.Cleared = int.Parse(f[5], inv); r.Total = int.Parse(f[6], inv);
                r.PlaySeconds = float.Parse(f[7], inv);
                r.Deaths = int.Parse(f[8], inv); r.Socks = int.Parse(f[9], inv); r.Puzzles = int.Parse(f[10], inv);
                for (int i = 0; i < 5; i++) r.LevelScores[i] = int.Parse(f[11 + i], inv);
                r.Unfinished = int.Parse(f[16], inv);
                for (int i = 0; i < r.MiniScores.Length && 17 + i < f.Length; i++)
                    if (f[17 + i].Length > 0) r.MiniScores[i] = int.Parse(f[17 + i], inv);
                return r;
            }
            catch (FormatException) { return null; }
            catch (OverflowException) { return null; }
        }

        /// <summary>Adds or updates the run and rewrites the file.</summary>
        public void Save(RunRecord run)
        {
            run.Updated = DateTime.Now;
            if (!Runs.Contains(run)) Runs.Add(run);
            unsaved = true;
            Write();
        }

        /// <summary>Last chance on exit for a score that could not be written earlier.</summary>
        public void Flush()
        {
            if (!unsaved) return;
            Write();
            if (!unsaved) return;
            try { File.WriteAllText(Path + ".unsaved.csv", Text()); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private void Write()
        {
            // never rewrite a file that could not be read: that would wipe the history
            if (!Load()) return;
            try
            {
                var temp = Path + ".tmp";
                File.WriteAllText(temp, Text());
                if (File.Exists(Path)) File.Replace(temp, Path, Path + ".bak");
                else File.Move(temp, Path);
                Error = null;
                unsaved = false;
                if (recovered) { File.Delete(Path + ".unsaved.csv"); recovered = false; }
            }
            // e.g. the file is open in Excel: keep playing, say so, and write again later
            catch (IOException ex) { Error = "Score not saved (is scores.csv open?): " + ex.Message; }
            catch (UnauthorizedAccessException ex) { Error = "Score not saved: " + ex.Message; }
        }

        private string Text()
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine(Header);
            foreach (var r in Runs)
            {
                sb.Append(r.Id).Append(',').Append(r.Started.ToString(TimeFormat, inv)).Append(',').Append(r.Updated.ToString(TimeFormat, inv)).Append(',');
                sb.Append(r.Player).Append(',').Append(r.Result).Append(',').Append(r.Cleared).Append(',').Append(r.Total).Append(',');
                sb.Append(((int)r.PlaySeconds).ToString(inv)).Append(',').Append(r.Deaths).Append(',').Append(r.Socks).Append(',').Append(r.Puzzles);
                for (int i = 0; i < 5; i++) sb.Append(',').Append(r.LevelScores[i]);
                sb.Append(',').Append(r.Unfinished);
                foreach (var v in r.MiniScores) sb.Append(',').Append(v < 0 ? "" : v.ToString(inv));
                sb.AppendLine();
            }
            foreach (var line in unreadable) sb.AppendLine(line);
            return sb.ToString();
        }

        public List<RunRecord> Top(int n)
        {
            var list = new List<RunRecord>();
            foreach (var r in Runs) if (r.Total + r.Unfinished > 0 || r.Cleared > 0) list.Add(r);
            list.Sort(delegate(RunRecord a, RunRecord b) { return (b.Total + b.Unfinished).CompareTo(a.Total + a.Unfinished); });
            if (list.Count > n) list.RemoveRange(n, list.Count - n);
            return list;
        }

        /// <summary>The newest unfinished run of each player, most recent first.</summary>
        public List<RunRecord> Resumable(int max)
        {
            var all = new List<RunRecord>();
            foreach (var r in Runs) if (r.Cleared > 0 && r.Cleared < 5) all.Add(r);
            all.Sort(delegate(RunRecord a, RunRecord b) { return b.Updated.CompareTo(a.Updated); });
            var list = new List<RunRecord>();
            foreach (var r in all)
                if (list.Count < max && !list.Exists(delegate(RunRecord o) { return o.Player == r.Player; })) list.Add(r);
            return list;
        }

        public int BestLevel(int index, RunRecord except)
        {
            int best = 0;
            foreach (var r in Runs) if (r != except) best = Math.Max(best, r.LevelScores[index]);
            return best;
        }

        public string LastPlayer
        {
            get
            {
                RunRecord last = null;
                foreach (var r in Runs) if (last == null || r.Updated > last.Updated) last = r;
                return last == null ? "ROOMBA" : last.Player;
            }
        }
    }
}
