// Joypad input: XInput (Xbox-style pads) with a fallback to the old winmm joystick API for other pads.
using System;
using System.Runtime.InteropServices;

namespace RoombaGame
{
    internal struct PadState
    {
        public bool Left, Right, Up, Down, A, B, X, Start, Connected;
    }

    internal sealed class Gamepad
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct XState { public uint Packet; public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }

        [StructLayout(LayoutKind.Sequential)]
        private struct JoyInfo { public uint Size, Flags, X, Y, Z, R, U, V, Buttons, ButtonNumber, Pov, Reserved1, Reserved2; }

        [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")] private static extern uint XInputGetState(uint index, out XState state);
        [DllImport("winmm.dll")] private static extern uint joyGetPosEx(uint id, ref JoyInfo info);

        private bool xinput = true;
        private int slot = -1, joystick = -1, wait;

        public PadState Read()
        {
            var p = new PadState();
            if (slot < 0 && joystick < 0)
            {
                // probing absent devices is slow, so look for one only now and then
                if (wait-- > 0) return p;
                wait = 240;
                Probe();
            }
            if (slot >= 0)
            {
                XState s;
                if (XInputGetState((uint)slot, out s) != 0) { slot = -1; wait = 0; return p; }
                p.Connected = true;
                p.Up = (s.Buttons & 0x0001) != 0 || s.LY > 18000;
                p.Down = (s.Buttons & 0x0002) != 0 || s.LY < -18000;
                p.Left = (s.Buttons & 0x0004) != 0 || s.LX < -14000;
                p.Right = (s.Buttons & 0x0008) != 0 || s.LX > 14000;
                p.Start = (s.Buttons & 0x0010) != 0;
                p.A = (s.Buttons & 0x1000) != 0;
                p.B = (s.Buttons & 0x2000) != 0;
                p.X = (s.Buttons & 0x4000) != 0;
            }
            else if (joystick >= 0)
            {
                var j = new JoyInfo();
                j.Size = (uint)Marshal.SizeOf(typeof(JoyInfo)); j.Flags = 0xFF;
                if (joyGetPosEx((uint)joystick, ref j) != 0) { joystick = -1; wait = 0; return p; }
                p.Connected = true;
                uint pov = j.Pov;
                bool hat = pov != 0xFFFF && pov <= 36000;
                p.Up = (hat && (pov >= 31500 || pov <= 4500)) || j.Y < 12000;
                p.Right = (hat && pov >= 4500 && pov <= 13500) || j.X > 53000;
                p.Down = (hat && pov >= 13500 && pov <= 22500) || j.Y > 53000;
                p.Left = (hat && pov >= 22500 && pov <= 31500) || j.X < 12000;
                p.A = (j.Buttons & 1) != 0;
                p.B = (j.Buttons & 2) != 0;
                p.X = (j.Buttons & 4) != 0;
                p.Start = (j.Buttons & 0x200) != 0;
            }
            return p;
        }

        private void Probe()
        {
            if (xinput)
            {
                try
                {
                    XState s;
                    for (uint i = 0; i < 4; i++)
                        if (XInputGetState(i, out s) == 0) { slot = (int)i; return; }
                }
                catch (DllNotFoundException) { xinput = false; }
            }
            var j = new JoyInfo();
            j.Size = (uint)Marshal.SizeOf(typeof(JoyInfo)); j.Flags = 0xFF;
            for (uint i = 0; i < 2; i++)
                if (joyGetPosEx(i, ref j) == 0) { joystick = (int)i; return; }
        }
    }
}
