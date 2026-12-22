// Borderless full-screen window, keyboard input and the fixed-step main loop.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace RoombaGame
{
    internal sealed class GameWindow : Form
    {
        private readonly Controls controls = new Controls();
        private readonly GlContext gl = new GlContext();
        private readonly Renderer renderer = new Renderer();
        private RenderTarget msaa;
        private App app;
        private readonly Gamepad gamepad = new Gamepad();
        private readonly Controls merged = new Controls();
        private PadState pad, padBefore;
        private bool aIsUse; // this press of A started in a menu or a story scene
        private bool closing;

        public GameWindow()
        {
            Text = "Roomba - The Great Clean-Up";
            // taskbar and Alt+Tab show the window's icon, so take the one build.bat put into the exe
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (ArgumentException) { } // network paths are not supported; the default icon stays
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            BackColor = Color.Black;
            SetStyle(ControlStyles.Opaque | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        }

        protected override CreateParams CreateParams
        {
            get { var p = base.CreateParams; p.ClassStyle |= 0x20; return p; } // CS_OWNDC
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            controls.Release();
            if (app != null) app.Pause();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            closing = true;
            if (app != null) { app.Abandon(); app.Book.Flush(); }
            base.OnFormClosing(e);
        }

        protected override void WndProc(ref Message m)
        {
            const int KeyDownMsg = 0x100, KeyUpMsg = 0x101, SysKeyDown = 0x104, SysKeyUp = 0x105;
            // SysKeyUp: a key let go while ALT is held must not stay stuck
            if (m.Msg == KeyDownMsg || m.Msg == KeyUpMsg || m.Msg == SysKeyUp)
            {
                bool down = m.Msg == KeyDownMsg;
                bool repeat = down && (m.LParam.ToInt64() & (1L << 30)) != 0;
                bool press = down && !repeat;
                switch ((Keys)(int)m.WParam.ToInt64())
                {
                    case Keys.Left: controls.Left = down; controls.LeftP |= press; return;
                    case Keys.Right: controls.Right = down; controls.RightP |= press; return;
                    case Keys.Up: controls.Up = down; controls.UpP |= press; return;
                    case Keys.Down: controls.Down = down; controls.DownP |= press; return;
                    case Keys.Space: controls.Shoot = down; controls.ShootP |= press; return;
                    case Keys.Enter: controls.Use = down; controls.UseP |= press; return;
                    case Keys.Escape: controls.BackP |= press; return;
                }
            }
            if (m.Msg == SysKeyDown && (Keys)(int)m.WParam.ToInt64() == Keys.F4) { Close(); return; }
            base.WndProc(ref m);
        }

        /// <summary>Keyboard and joypad together. While playing, A only jumps and X is ENTER; in menus and
        /// story scenes A confirms. B shoots (backs out of menus); START pauses.</summary>
        private void Merge()
        {
            bool playing = (app.Screen == Screen.Playing && app.Session.Scene == SceneKind.None)
                || (app.Screen == Screen.Mini && app.Mini.Playing);
            bool aPress = pad.A && !padBefore.A, bPress = pad.B && !padBefore.B;
            if (aPress) aIsUse = !playing;
            bool aJump = pad.A && !aIsUse;
            merged.Left = controls.Left || pad.Left;
            merged.Right = controls.Right || pad.Right;
            merged.Up = controls.Up || pad.Up || aJump;
            merged.Down = controls.Down || pad.Down;
            merged.Shoot = controls.Shoot || (playing && pad.B);
            merged.Use = controls.Use || pad.X || (pad.A && aIsUse);
            merged.LeftP = controls.LeftP || (pad.Left && !padBefore.Left);
            merged.RightP = controls.RightP || (pad.Right && !padBefore.Right);
            merged.UpP = controls.UpP || (pad.Up && !padBefore.Up) || (aPress && !aIsUse);
            merged.DownP = controls.DownP || (pad.Down && !padBefore.Down);
            merged.ShootP = controls.ShootP || (playing && bPress);
            merged.UseP = controls.UseP || (pad.X && !padBefore.X) || (aPress && aIsUse);
            merged.BackP = controls.BackP || (pad.Start && !padBefore.Start) || (!playing && bPress);
        }

        /// <param name="smokeSeconds">&gt; 0 runs a short unattended self-test, then writes a report.</param>
        public void Run(string baseDir, float smokeSeconds, string smokeReport)
        {
            bool smoke = smokeSeconds > 0;
            Show();
            gl.Create(Handle);
            renderer.Init();
            int w = ClientSize.Width, h = ClientSize.Height;
            msaa = RenderTarget.Create(w, h, 4);
            if (GL.SwapInterval != null) GL.SwapInterval(1);
            if (!smoke) Audio.Init();
            app = new App(smoke ? Path.Combine(Path.GetTempPath(), "roomba_smoke_scores.csv") : Path.Combine(baseDir, "scores.csv"));
            app.ViewW = 1080f * w / h;
            if (smoke) app.StartRun("SMOKE");
            Cursor.Hide();
            Activate();
            Native.SetForegroundWindow(Handle);

            var clock = Stopwatch.StartNew();
            double last = 0, accumulator = 0;
            int frames = 0;
            while (!closing)
            {
                Application.DoEvents();
                if (closing) break;
                double now = clock.Elapsed.TotalSeconds;
                double elapsed = Math.Min(0.1, now - last);
                last = now;
                accumulator += elapsed;
                bool hadPad = pad.Connected;
                if (ContainsFocus) pad = gamepad.Read(); else pad = new PadState();
                Hud.PadConnected = pad.Connected;
                if (hadPad && !pad.Connected) app.Pause();
                while (accumulator >= App.Step)
                {
                    if (smoke)
                    {
                        controls.Right = true;
                        controls.UpP = frames % 90 == 0;
                        controls.Up = frames % 90 < 40;
                        controls.Shoot = true;
                    }
                    Merge();
                    app.Update(App.Step, merged);
                    controls.ClearPressed();
                    padBefore = pad;
                    accumulator -= App.Step;
                }
                if (app.QuitRequested) break;
                if (WindowState == FormWindowState.Minimized) { Thread.Sleep(50); continue; }

                if (msaa != null) GL.BindFramebuffer(GL.FRAMEBUFFER, msaa.Fbo);
                renderer.Begin(w, h);
                app.Draw(renderer);
                renderer.End();
                if (msaa != null) msaa.BlitTo(0);
                gl.Present();
                frames++;
                if (smoke && now >= smokeSeconds)
                {
                    var screen = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
                    File.WriteAllText(smokeReport, string.Format("window={0}x{1} screen={2}x{3} fps={4:0.0} msaa={5} playerX={6:0} screenState={7}",
                        w, h, screen.Width, screen.Height, frames / now, msaa == null ? 0 : msaa.Samples, app.Session.P.X, app.Screen));
                    break;
                }
                Thread.Sleep(1);
            }
            app.Book.Flush(); // Quit from the title menu does not raise FormClosing
            Cursor.Show();
            Audio.Shutdown();
            gl.Destroy();
            closing = true;
        }
    }
}
