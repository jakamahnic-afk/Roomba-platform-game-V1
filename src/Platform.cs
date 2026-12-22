// Win32 / OpenGL interop. Only OpenGL 1.1 entry points plus framebuffer objects (for MSAA).
using System;
using System.Runtime.InteropServices;

namespace RoombaGame
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct PIXELFORMATDESCRIPTOR
    {
        public ushort nSize, nVersion;
        public uint dwFlags;
        public byte iPixelType, cColorBits, cRedBits, cRedShift, cGreenBits, cGreenShift, cBlueBits, cBlueShift;
        public byte cAlphaBits, cAlphaShift, cAccumBits, cAccumRedBits, cAccumGreenBits, cAccumBlueBits, cAccumAlphaBits;
        public byte cDepthBits, cStencilBits, cAuxBuffers, iLayerType, bReserved;
        public uint dwLayerMask, dwVisibleMask, dwDamageMask;
    }

    internal static class Native
    {
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("gdi32.dll")] public static extern int ChoosePixelFormat(IntPtr hdc, ref PIXELFORMATDESCRIPTOR pfd);
        [DllImport("gdi32.dll")] public static extern bool SetPixelFormat(IntPtr hdc, int format, ref PIXELFORMATDESCRIPTOR pfd);
        [DllImport("gdi32.dll")] public static extern bool SwapBuffers(IntPtr hdc);
        [DllImport("opengl32.dll")] public static extern IntPtr wglCreateContext(IntPtr hdc);
        [DllImport("opengl32.dll")] public static extern bool wglMakeCurrent(IntPtr hdc, IntPtr hglrc);
        [DllImport("opengl32.dll")] public static extern bool wglDeleteContext(IntPtr hglrc);
        [DllImport("opengl32.dll", CharSet = CharSet.Ansi)] public static extern IntPtr wglGetProcAddress(string name);
    }

    internal static class GL
    {
        public const uint TRIANGLES = 4, COLOR_BUFFER_BIT = 0x4000, BLEND = 0x0BE2;
        public const uint SRC_ALPHA = 0x0302, ONE_MINUS_SRC_ALPHA = 0x0303, ONE = 1;
        public const uint MODELVIEW = 0x1700, PROJECTION = 0x1701;
        public const uint VERTEX_ARRAY = 0x8074, COLOR_ARRAY = 0x8076, TEXTURE_COORD_ARRAY = 0x8078;
        public const uint FLOAT = 0x1406, UNSIGNED_BYTE = 0x1401;
        public const uint TEXTURE_2D = 0x0DE1, RGBA = 0x1908, BGRA = 0x80E1, RGBA8 = 0x8058;
        public const uint TEXTURE_MAG_FILTER = 0x2800, TEXTURE_MIN_FILTER = 0x2801;
        public const uint TEXTURE_WRAP_S = 0x2802, TEXTURE_WRAP_T = 0x2803;
        public const int LINEAR = 0x2601, NEAREST = 0x2600, CLAMP_TO_EDGE = 0x812F;
        public const uint FRAMEBUFFER = 0x8D40, READ_FRAMEBUFFER = 0x8CA8, DRAW_FRAMEBUFFER = 0x8CA9;
        public const uint RENDERBUFFER = 0x8D41, COLOR_ATTACHMENT0 = 0x8CE0, FRAMEBUFFER_COMPLETE = 0x8CD5;
        public const uint MAX_SAMPLES = 0x8D57;

        [DllImport("opengl32.dll", EntryPoint = "glViewport")] public static extern void Viewport(int x, int y, int w, int h);
        [DllImport("opengl32.dll", EntryPoint = "glClearColor")] public static extern void ClearColor(float r, float g, float b, float a);
        [DllImport("opengl32.dll", EntryPoint = "glClear")] public static extern void Clear(uint mask);
        [DllImport("opengl32.dll", EntryPoint = "glEnable")] public static extern void Enable(uint cap);
        [DllImport("opengl32.dll", EntryPoint = "glBlendFunc")] public static extern void BlendFunc(uint s, uint d);
        [DllImport("opengl32.dll", EntryPoint = "glMatrixMode")] public static extern void MatrixMode(uint mode);
        [DllImport("opengl32.dll", EntryPoint = "glLoadIdentity")] public static extern void LoadIdentity();
        [DllImport("opengl32.dll", EntryPoint = "glOrtho")] public static extern void Ortho(double l, double r, double b, double t, double n, double f);
        [DllImport("opengl32.dll", EntryPoint = "glEnableClientState")] public static extern void EnableClientState(uint array);
        [DllImport("opengl32.dll", EntryPoint = "glVertexPointer")] public static extern void VertexPointer(int size, uint type, int stride, IntPtr ptr);
        [DllImport("opengl32.dll", EntryPoint = "glColorPointer")] public static extern void ColorPointer(int size, uint type, int stride, IntPtr ptr);
        [DllImport("opengl32.dll", EntryPoint = "glTexCoordPointer")] public static extern void TexCoordPointer(int size, uint type, int stride, IntPtr ptr);
        [DllImport("opengl32.dll", EntryPoint = "glDrawArrays")] public static extern void DrawArrays(uint mode, int first, int count);
        [DllImport("opengl32.dll", EntryPoint = "glGenTextures")] public static extern void GenTextures(int n, out uint id);
        [DllImport("opengl32.dll", EntryPoint = "glBindTexture")] public static extern void BindTexture(uint target, uint id);
        [DllImport("opengl32.dll", EntryPoint = "glTexParameteri")] public static extern void TexParameteri(uint target, uint pname, int param);
        [DllImport("opengl32.dll", EntryPoint = "glTexImage2D")] public static extern void TexImage2D(uint target, int level, int internalFormat, int w, int h, int border, uint format, uint type, IntPtr pixels);
        [DllImport("opengl32.dll", EntryPoint = "glReadPixels")] public static extern void ReadPixels(int x, int y, int w, int h, uint format, uint type, IntPtr pixels);
        [DllImport("opengl32.dll", EntryPoint = "glGetIntegerv")] public static extern void GetIntegerv(uint pname, out int value);

        [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate void GenDelegate(int n, out uint id);
        [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate void BindDelegate(uint target, uint id);
        [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate void DeleteDelegate(int n, ref uint id);
        [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate void StorageMsDelegate(uint target, int samples, uint format, int w, int h);
        [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate void FbRbDelegate(uint target, uint attachment, uint rbTarget, uint rb);
        [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate uint FbStatusDelegate(uint target);
        [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate void BlitDelegate(int sx0, int sy0, int sx1, int sy1, int dx0, int dy0, int dx1, int dy1, uint mask, uint filter);
        [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate int SwapIntervalDelegate(int interval);

        public static GenDelegate GenFramebuffers, GenRenderbuffers;
        public static BindDelegate BindFramebuffer, BindRenderbuffer;
        public static StorageMsDelegate RenderbufferStorageMultisample;
        public static FbRbDelegate FramebufferRenderbuffer;
        public static FbStatusDelegate CheckFramebufferStatus;
        public static BlitDelegate BlitFramebuffer;
        public static SwapIntervalDelegate SwapInterval;

        private static Delegate Load(string name, Type type)
        {
            IntPtr p = Native.wglGetProcAddress(name);
            return p == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer(p, type);
        }

        public static void LoadExtensions()
        {
            GenFramebuffers = (GenDelegate)Load("glGenFramebuffers", typeof(GenDelegate));
            GenRenderbuffers = (GenDelegate)Load("glGenRenderbuffers", typeof(GenDelegate));
            BindFramebuffer = (BindDelegate)Load("glBindFramebuffer", typeof(BindDelegate));
            BindRenderbuffer = (BindDelegate)Load("glBindRenderbuffer", typeof(BindDelegate));
            RenderbufferStorageMultisample = (StorageMsDelegate)Load("glRenderbufferStorageMultisample", typeof(StorageMsDelegate));
            FramebufferRenderbuffer = (FbRbDelegate)Load("glFramebufferRenderbuffer", typeof(FbRbDelegate));
            CheckFramebufferStatus = (FbStatusDelegate)Load("glCheckFramebufferStatus", typeof(FbStatusDelegate));
            BlitFramebuffer = (BlitDelegate)Load("glBlitFramebuffer", typeof(BlitDelegate));
            SwapInterval = (SwapIntervalDelegate)Load("wglSwapIntervalEXT", typeof(SwapIntervalDelegate));
        }

        public static bool HasFramebuffers
        {
            get
            {
                return GenFramebuffers != null && GenRenderbuffers != null && BindFramebuffer != null && BindRenderbuffer != null
                    && RenderbufferStorageMultisample != null && FramebufferRenderbuffer != null && BlitFramebuffer != null
                    && CheckFramebufferStatus != null;
            }
        }
    }

    internal sealed class GlContext
    {
        private IntPtr hwnd, hdc, hrc;

        public void Create(IntPtr window)
        {
            hwnd = window;
            hdc = Native.GetDC(hwnd);
            var pfd = new PIXELFORMATDESCRIPTOR();
            pfd.nSize = (ushort)Marshal.SizeOf(typeof(PIXELFORMATDESCRIPTOR));
            pfd.nVersion = 1;
            pfd.dwFlags = 0x04 | 0x20 | 0x01; // draw to window, OpenGL, double buffer
            pfd.cColorBits = 32;
            int format = Native.ChoosePixelFormat(hdc, ref pfd);
            if (format == 0 || !Native.SetPixelFormat(hdc, format, ref pfd))
                throw new InvalidOperationException("No suitable OpenGL pixel format.");
            hrc = Native.wglCreateContext(hdc);
            if (hrc == IntPtr.Zero || !Native.wglMakeCurrent(hdc, hrc))
                throw new InvalidOperationException("Could not create an OpenGL context.");
            GL.LoadExtensions();
        }

        public void Present() { Native.SwapBuffers(hdc); }

        public void Destroy()
        {
            if (hrc != IntPtr.Zero) { Native.wglMakeCurrent(IntPtr.Zero, IntPtr.Zero); Native.wglDeleteContext(hrc); hrc = IntPtr.Zero; }
            if (hdc != IntPtr.Zero) { Native.ReleaseDC(hwnd, hdc); hdc = IntPtr.Zero; }
        }
    }

    /// <summary>Off-screen colour buffer, optionally multisampled.</summary>
    internal sealed class RenderTarget
    {
        public uint Fbo;
        public int Width, Height, Samples;

        public static RenderTarget Create(int w, int h, int samples)
        {
            if (!GL.HasFramebuffers) return null;
            var t = new RenderTarget();
            t.Width = w; t.Height = h;
            int max = 0;
            GL.GetIntegerv(GL.MAX_SAMPLES, out max);
            t.Samples = Math.Min(samples, max);
            uint rb;
            GL.GenFramebuffers(1, out t.Fbo);
            GL.GenRenderbuffers(1, out rb);
            GL.BindRenderbuffer(GL.RENDERBUFFER, rb);
            GL.RenderbufferStorageMultisample(GL.RENDERBUFFER, t.Samples, GL.RGBA8, w, h);
            GL.BindFramebuffer(GL.FRAMEBUFFER, t.Fbo);
            GL.FramebufferRenderbuffer(GL.FRAMEBUFFER, GL.COLOR_ATTACHMENT0, GL.RENDERBUFFER, rb);
            bool ok = GL.CheckFramebufferStatus(GL.FRAMEBUFFER) == GL.FRAMEBUFFER_COMPLETE;
            GL.BindFramebuffer(GL.FRAMEBUFFER, 0);
            return ok ? t : null;
        }

        public void BlitTo(uint drawFbo)
        {
            GL.BindFramebuffer(GL.READ_FRAMEBUFFER, Fbo);
            GL.BindFramebuffer(GL.DRAW_FRAMEBUFFER, drawFbo);
            GL.BlitFramebuffer(0, 0, Width, Height, 0, 0, Width, Height, GL.COLOR_BUFFER_BIT, (uint)GL.NEAREST);
            GL.BindFramebuffer(GL.FRAMEBUFFER, 0);
        }
    }
}
