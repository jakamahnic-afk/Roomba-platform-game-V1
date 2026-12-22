// Software mixer on top of winmm waveOut. All sounds and music are synthesised in code.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace RoombaGame
{
    internal enum Sfx { Jump, DoubleJump, Shoot, Water, Suck, Hit, Kill, Hurt, Pickup, Switch, Dock, Door, Roar, Boom, Fanfare, Menu, Select, Spring, Denied, Clean }

    internal static class Audio
    {
        private const int Rate = 44100;
        private const int BufferSamples = 882; // 20 ms
        private const int Buffers = 4;

        [StructLayout(LayoutKind.Sequential)]
        private struct WaveFormat
        {
            public ushort Tag, Channels;
            public uint SamplesPerSec, BytesPerSec;
            public ushort BlockAlign, Bits, Size;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WaveHdr
        {
            public IntPtr Data;
            public uint Length, Recorded;
            public IntPtr User;
            public uint Flags, Loops;
            public IntPtr Next, Reserved;
        }

        [DllImport("winmm.dll")] private static extern int waveOutOpen(out IntPtr h, int dev, ref WaveFormat f, IntPtr callback, IntPtr inst, int flags);
        [DllImport("winmm.dll")] private static extern int waveOutPrepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] private static extern int waveOutUnprepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] private static extern int waveOutWrite(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] private static extern int waveOutReset(IntPtr h);
        [DllImport("winmm.dll")] private static extern int waveOutClose(IntPtr h);

        private sealed class Voice { public float[] Data; public int Pos; public float Volume; }

        private static IntPtr device;
        private static Thread thread;
        private static volatile bool running;
        private static readonly object sync = new object();
        private static readonly List<Voice> voices = new List<Voice>();
        private static readonly Dictionary<Sfx, float[]> bank = new Dictionary<Sfx, float[]>();
        private static readonly AutoResetEvent bufferDone = new AutoResetEvent(false);
        private static readonly Music music = new Music(Rate);

        public static bool SoundOn = true;
        public static bool MusicOn = true;

        public static void Init()
        {
            BuildBank();
            var f = new WaveFormat();
            f.Tag = 1; f.Channels = 1; f.SamplesPerSec = Rate; f.Bits = 16; f.BlockAlign = 2; f.BytesPerSec = Rate * 2;
            // CALLBACK_EVENT
            if (waveOutOpen(out device, -1, ref f, bufferDone.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, 0x50000) != 0)
            {
                device = IntPtr.Zero; // no audio device: the game simply stays silent
                return;
            }
            running = true;
            thread = new Thread(Pump);
            thread.IsBackground = true;
            thread.Priority = ThreadPriority.AboveNormal;
            thread.Start();
        }

        public static void Shutdown()
        {
            if (!running) return;
            running = false;
            thread.Join(500);
        }

        public static void Play(Sfx s) { Play(s, 1f); }

        public static void Play(Sfx s, float volume)
        {
            if (!running || !SoundOn) return;
            float[] data;
            if (!bank.TryGetValue(s, out data)) return;
            lock (sync)
            {
                int same = 0;
                foreach (var v in voices) if (v.Data == data && v.Pos < Rate / 30) same++;
                if (same >= 2 || voices.Count > 24) return;
                var voice = new Voice(); voice.Data = data; voice.Volume = volume;
                voices.Add(voice);
            }
        }

        /// <summary>0 = title, 1..5 = level themes, 6 = boss, 7 = final boss, 8 = sad, -1 = silence.</summary>
        public static void SetTrack(int track) { lock (sync) music.SetTrack(track); }

        private static void Pump()
        {
            int hdrSize = Marshal.SizeOf(typeof(WaveHdr));
            var headers = new IntPtr[Buffers];
            var datas = new IntPtr[Buffers];
            var pcm = new short[BufferSamples];
            var mix = new float[BufferSamples];
            var queued = new bool[Buffers];
            for (int i = 0; i < Buffers; i++)
            {
                datas[i] = Marshal.AllocHGlobal(BufferSamples * 2);
                headers[i] = Marshal.AllocHGlobal(hdrSize);
                var h = new WaveHdr(); h.Data = datas[i]; h.Length = BufferSamples * 2;
                Marshal.StructureToPtr(h, headers[i], false);
                waveOutPrepareHeader(device, headers[i], hdrSize);
            }
            while (running)
            {
                for (int i = 0; i < Buffers; i++)
                {
                    if (queued[i])
                    {
                        var h = (WaveHdr)Marshal.PtrToStructure(headers[i], typeof(WaveHdr));
                        if ((h.Flags & 1) == 0) continue; // WHDR_DONE not set yet
                    }
                    Array.Clear(mix, 0, mix.Length);
                    lock (sync)
                    {
                        if (MusicOn) music.Render(mix);
                        for (int v = voices.Count - 1; v >= 0; v--)
                        {
                            var voice = voices[v];
                            int n = Math.Min(mix.Length, voice.Data.Length - voice.Pos);
                            for (int s = 0; s < n; s++) mix[s] += voice.Data[voice.Pos + s] * voice.Volume;
                            voice.Pos += n;
                            if (voice.Pos >= voice.Data.Length) voices.RemoveAt(v);
                        }
                    }
                    for (int s = 0; s < mix.Length; s++)
                    {
                        float x = mix[s];
                        x = x / (1f + Math.Abs(x) * 0.35f); // gentle limiter
                        if (x > 1) x = 1; if (x < -1) x = -1;
                        pcm[s] = (short)(x * 30000);
                    }
                    Marshal.Copy(pcm, 0, datas[i], pcm.Length);
                    waveOutWrite(device, headers[i], hdrSize);
                    queued[i] = true;
                }
                bufferDone.WaitOne(15);
            }
            waveOutReset(device);
            for (int i = 0; i < Buffers; i++)
            {
                waveOutUnprepareHeader(device, headers[i], hdrSize);
                Marshal.FreeHGlobal(headers[i]);
                Marshal.FreeHGlobal(datas[i]);
            }
            waveOutClose(device);
        }

        // ---------------------------------------------------------------- sound effects
        private static readonly Random rng = new Random(7);

        private static float[] Tone(float seconds, float f0, float f1, int wave, float vol, float attack, float decayPow)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            double phase = 0;
            float noise = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float f = f0 + (f1 - f0) * t;
                double before = phase;
                phase += f / Rate;
                double p = phase - Math.Floor(phase);
                float s;
                if (wave == 0) s = (float)Math.Sin(p * Math.PI * 2);
                else if (wave == 1) s = p < 0.5 ? 0.6f : -0.6f;
                else if (wave == 2) s = (float)(Math.Abs(p * 4 - 2) - 1);
                else if (wave == 3) s = (float)(p * 2 - 1) * 0.7f;
                else
                {
                    // sample-and-hold noise whose colour follows the frequency
                    if (Math.Floor(phase) != Math.Floor(before)) noise = (float)(rng.NextDouble() * 2 - 1);
                    s = noise;
                }
                float env = Math.Min(1, i / (attack * Rate + 1)) * (float)Math.Pow(1 - t, decayPow);
                d[i] = s * env * vol;
            }
            return d;
        }

        private static float[] Seq(params float[][] parts)
        {
            int n = 0;
            foreach (var p in parts) n += p.Length;
            var d = new float[n];
            int o = 0;
            foreach (var p in parts) { Array.Copy(p, 0, d, o, p.Length); o += p.Length; }
            return d;
        }

        private static float[] Mix(float[] a, float[] b)
        {
            var d = new float[Math.Max(a.Length, b.Length)];
            for (int i = 0; i < d.Length; i++) d[i] = (i < a.Length ? a[i] : 0) + (i < b.Length ? b[i] : 0);
            return d;
        }

        private static float[] Note(float freq, float sec, float vol) { return Tone(sec, freq, freq, 1, vol, 0.004f, 0.8f); }

        private static void BuildBank()
        {
            bank[Sfx.Jump] = Tone(0.16f, 260, 620, 1, 0.22f, 0.005f, 0.8f);
            bank[Sfx.DoubleJump] = Mix(Tone(0.2f, 420, 900, 1, 0.18f, 0.005f, 0.9f), Tone(0.2f, 3000, 900, 4, 0.2f, 0.01f, 1.2f));
            bank[Sfx.Shoot] = Mix(Tone(0.09f, 900, 250, 1, 0.14f, 0.002f, 1.2f), Tone(0.07f, 6000, 3000, 4, 0.12f, 0.002f, 1.5f));
            bank[Sfx.Water] = Mix(Tone(0.14f, 3500, 900, 4, 0.2f, 0.004f, 1.1f), Tone(0.12f, 500, 200, 0, 0.2f, 0.004f, 1f));
            bank[Sfx.Suck] = Tone(0.07f, 500, 1100, 2, 0.22f, 0.004f, 0.8f);
            bank[Sfx.Hit] = Tone(0.1f, 1800, 400, 4, 0.35f, 0.001f, 1.6f);
            bank[Sfx.Kill] = Mix(Tone(0.25f, 700, 90, 1, 0.2f, 0.002f, 1f), Tone(0.2f, 2500, 500, 4, 0.25f, 0.002f, 1.4f));
            bank[Sfx.Hurt] = Mix(Tone(0.35f, 300, 80, 3, 0.35f, 0.002f, 0.9f), Tone(0.2f, 900, 200, 4, 0.25f, 0.002f, 1.2f));
            bank[Sfx.Pickup] = Seq(Note(660, 0.07f, 0.2f), Note(880, 0.07f, 0.2f), Note(1320, 0.14f, 0.2f));
            bank[Sfx.Switch] = Seq(Tone(0.05f, 2000, 1000, 4, 0.3f, 0.001f, 1f), Note(330, 0.08f, 0.2f), Note(495, 0.14f, 0.2f));
            bank[Sfx.Dock] = Seq(Note(523, 0.1f, 0.18f), Note(659, 0.1f, 0.18f), Note(784, 0.1f, 0.18f), Note(1047, 0.25f, 0.18f));
            bank[Sfx.Door] = Mix(Tone(0.7f, 90, 55, 3, 0.35f, 0.05f, 0.8f), Tone(0.6f, 500, 200, 4, 0.18f, 0.05f, 1f));
            bank[Sfx.Roar] = Mix(Tone(1.0f, 150, 55, 3, 0.4f, 0.08f, 0.9f), Tone(0.9f, 700, 200, 4, 0.25f, 0.1f, 1f));
            bank[Sfx.Boom] = Mix(Tone(0.7f, 1200, 80, 4, 0.55f, 0.002f, 1.5f), Tone(0.5f, 140, 35, 0, 0.5f, 0.002f, 1.2f));
            bank[Sfx.Fanfare] = Seq(Note(523, 0.14f, 0.22f), Note(523, 0.07f, 0.22f), Note(523, 0.07f, 0.22f), Note(698, 0.14f, 0.22f), Note(880, 0.14f, 0.22f), Note(1047, 0.5f, 0.22f));
            bank[Sfx.Menu] = Note(520, 0.05f, 0.15f);
            bank[Sfx.Select] = Seq(Note(520, 0.05f, 0.18f), Note(1040, 0.1f, 0.18f));
            bank[Sfx.Spring] = Tone(0.3f, 180, 900, 2, 0.35f, 0.004f, 0.7f);
            bank[Sfx.Denied] = Seq(Note(220, 0.09f, 0.2f), Note(175, 0.16f, 0.2f));
            bank[Sfx.Clean] = Seq(Note(1047, 0.08f, 0.14f), Note(1319, 0.08f, 0.14f), Note(1568, 0.08f, 0.14f), Note(2093, 0.3f, 0.14f));
        }
    }

    /// <summary>Tiny step sequencer: bass, chords arpeggio, melody and drums.</summary>
    internal sealed class Music
    {
        private sealed class Song
        {
            public float Bpm;
            public int Root;
            public int[] Scale;
            public int[] Chords;   // scale degree per bar
            public int Seed;
            public bool Drive;     // busier drums and bass
            public float Swing;
        }

        private struct Osc { public float Freq, Env, Decay; public double Phase; }

        private readonly int rate;
        private readonly Random noise = new Random(3);
        private Song song;
        private int track = -1;
        private int step, samplesLeft;
        private Osc bass, arp, lead, kick, snare, hat;
        private int[] melody;

        private static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };
        private static readonly int[] Minor = { 0, 2, 3, 5, 7, 8, 10 };
        private static readonly int[] Dorian = { 0, 2, 3, 5, 7, 9, 10 };
        private static readonly int[] Harmonic = { 0, 2, 3, 5, 7, 8, 11 };

        public Music(int sampleRate) { rate = sampleRate; }

        private static Song Make(float bpm, int root, int[] scale, int[] chords, int seed, bool drive, float swing)
        {
            var s = new Song();
            s.Bpm = bpm; s.Root = root; s.Scale = scale; s.Chords = chords; s.Seed = seed; s.Drive = drive; s.Swing = swing;
            return s;
        }

        public void SetTrack(int t)
        {
            if (t == track) return;
            track = t;
            switch (t)
            {
                case 0: song = Make(104, 48, Major, new[] { 0, 5, 3, 4 }, 11, false, 0.1f); break;
                case 1: song = Make(112, 45, Major, new[] { 0, 3, 5, 4, 0, 3, 1, 4 }, 21, false, 0.15f); break;
                case 2: song = Make(124, 43, Dorian, new[] { 0, 0, 3, 3, 6, 6, 4, 4 }, 33, false, 0.05f); break;
                case 3: song = Make(100, 50, Major, new[] { 0, 2, 3, 4, 5, 2, 3, 4 }, 47, false, 0.2f); break;
                case 4: song = Make(118, 40, Minor, new[] { 0, 0, 5, 6, 0, 3, 4, 4 }, 52, true, 0f); break;
                case 5: song = Make(108, 41, Harmonic, new[] { 0, 5, 3, 4, 0, 5, 1, 4 }, 68, false, 0f); break;
                case 6: song = Make(148, 40, Minor, new[] { 0, 0, 5, 4 }, 77, true, 0f); break;
                case 7: song = Make(162, 38, Harmonic, new[] { 0, 5, 3, 4, 0, 1, 5, 4 }, 91, true, 0f); break;
                case 8: song = Make(66, 45, Minor, new[] { 0, 5, 2, 6 }, 29, false, 0f); break;
                case 9: song = Make(136, 48, Major, new[] { 0, 3, 4, 3 }, 101, false, 0.25f); break;
                case 10: song = Make(156, 45, Minor, new[] { 0, 5, 2, 6 }, 113, true, 0f); break;
                case 11: song = Make(92, 52, Major, new[] { 0, 4, 5, 3 }, 127, false, 0.2f); break;
                case 12: song = Make(96, 38, Dorian, new[] { 0, 0, 3, 0, 4, 3, 0, 0 }, 139, false, 0.1f); break;
                default: song = null; break;
            }
            step = 0; samplesLeft = 0;
            if (song == null) return;
            // one fixed melody per song: two-bar phrases built from chord tones and passing notes
            var r = new Random(song.Seed);
            melody = new int[song.Chords.Length * 16];
            var phrase = new int[32];
            for (int i = 0; i < 32; i++)
            {
                bool strong = i % 4 == 0;
                if (i % 2 != 0 || (!strong && r.NextDouble() < 0.5) || (strong && r.NextDouble() < 0.2)) phrase[i] = int.MinValue;
                else phrase[i] = strong ? new[] { 0, 2, 4, 7 }[r.Next(4)] : r.Next(0, 7);
            }
            for (int i = 0; i < melody.Length; i++)
            {
                int bar = i / 16;
                int v = phrase[i % 32];
                if (bar % 4 == 3 && i % 16 >= 8) v = i % 16 == 8 ? 0 : int.MinValue; // cadence
                melody[i] = v;
            }
        }

        private float Freq(int degree, int octave)
        {
            int n = song.Scale.Length;
            int o = (int)Math.Floor(degree / (double)n);
            int idx = degree - o * n;
            int midi = song.Root + song.Scale[idx] + 12 * (o + octave);
            return (float)(440 * Math.Pow(2, (midi - 69) / 12.0));
        }

        private void Trigger(ref Osc o, float freq, float seconds)
        {
            o.Freq = freq; o.Env = 1; o.Decay = 1f / (seconds * rate);
        }

        private void Tick()
        {
            int total = song.Chords.Length * 16;
            int s = step % total;
            int bar = s / 16, b = s % 16;
            int chord = song.Chords[bar];
            if (song.Drive ? b % 2 == 0 : (b == 0 || b == 6 || b == 8 || b == 14))
                Trigger(ref bass, Freq(chord + ((b % 8 >= 6) ? 4 : 0), 0), song.Drive ? 0.16f : 0.34f);
            if (b % 2 == 0)
            {
                int[] shape = { 0, 2, 4, 2, 7, 4, 2, 4 };
                Trigger(ref arp, Freq(chord + shape[(b / 2) % 8], 2), 0.13f);
            }
            if (melody[s] != int.MinValue) Trigger(ref lead, Freq(chord + melody[s], 3), 0.26f);
            if (b == 0 || b == 8 || (song.Drive && (b == 4 || b == 12 || b == 10))) Trigger(ref kick, 120, 0.14f);
            if (b == 4 || b == 12) Trigger(ref snare, 0, 0.1f);
            if (b % 2 == 0 || song.Drive) Trigger(ref hat, 0, b % 4 == 2 ? 0.07f : 0.03f);
            step++;
        }

        public void Render(float[] mix)
        {
            if (song == null) return;
            for (int i = 0; i < mix.Length; i++)
            {
                if (samplesLeft <= 0)
                {
                    float sixteenth = 60f / song.Bpm / 4f;
                    float swing = (step % 2 == 0) ? 1 + song.Swing : 1 - song.Swing;
                    samplesLeft = (int)(sixteenth * swing * rate);
                    Tick();
                }
                samplesLeft--;
                float v = 0;
                if (bass.Env > 0)
                {
                    bass.Phase += bass.Freq / rate; double p = bass.Phase - (long)bass.Phase;
                    v += (float)(Math.Abs(p * 4 - 2) - 1) * bass.Env * 0.2f; bass.Env -= bass.Decay;
                }
                if (arp.Env > 0)
                {
                    arp.Phase += arp.Freq / rate; double p = arp.Phase - (long)arp.Phase;
                    v += (p < 0.25 ? 1f : -0.33f) * arp.Env * arp.Env * 0.045f; arp.Env -= arp.Decay;
                }
                if (lead.Env > 0)
                {
                    lead.Phase += lead.Freq / rate; double p = lead.Phase - (long)lead.Phase;
                    v += ((float)Math.Sin(p * Math.PI * 2) * 0.7f + (p < 0.5 ? 0.3f : -0.3f) * 0.5f) * Math.Min(1, lead.Env * 1.5f) * 0.15f;
                    lead.Env -= lead.Decay;
                }
                if (kick.Env > 0)
                {
                    kick.Phase += (40 + kick.Freq * kick.Env * kick.Env) / rate;
                    v += (float)Math.Sin(kick.Phase * Math.PI * 2) * kick.Env * 0.3f; kick.Env -= kick.Decay;
                }
                if (snare.Env > 0) { v += (float)(noise.NextDouble() * 2 - 1) * snare.Env * snare.Env * 0.12f; snare.Env -= snare.Decay; }
                if (hat.Env > 0) { v += (float)(noise.NextDouble() * 2 - 1) * hat.Env * hat.Env * 0.04f; hat.Env -= hat.Decay; }
                mix[i] += v;
            }
        }
    }
}
