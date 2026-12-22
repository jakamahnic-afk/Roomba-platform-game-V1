// Entry point. Extra switches exist only for automated testing.
using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace RoombaGame
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Native.SetProcessDPIAware(); // render at the monitor's real resolution
            string baseDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string mode = args.Length > 0 ? args[0] : "";
            try
            {
                if (mode == "--validate") return Tools.Validate(args.Length > 1 ? int.Parse(args[1]) : 0);
                if (mode == "--bosstest") return Tools.BossTest();
                if (mode == "--minitest") return Tools.MiniTest();
                if (mode == "--screenshots") return Tools.Screenshots(args[1]);
                Application.EnableVisualStyles();
                bool first;
                using (var once = new System.Threading.Mutex(true, "RoombaCleanUp.SingleInstance", out first))
                using (var window = new GameWindow())
                {
                    // two copies would overwrite each other's scores
                    if (!first && mode != "--smoke") { MessageBox.Show("The game is already running.", "Roomba"); return 0; }
                    if (mode == "--smoke") window.Run(baseDir, 6, args[1]);
                    else window.Run(baseDir, 0, null);
                }
                return 0;
            }
            catch (Exception ex)
            {
                if (mode.Length > 0) { Console.WriteLine(ex); File.WriteAllText(Path.Combine(baseDir, "error.log"), ex.ToString()); return 2; }
                File.AppendAllText(Path.Combine(baseDir, "error.log"), DateTime.Now + "  " + ex + Environment.NewLine);
                Cursor.Show();
                MessageBox.Show("The game hit a problem. Details are in error.log.\n\n" + ex.Message, "Roomba");
                return 1;
            }
        }
    }
}
