using System.Reflection;
using System.Runtime.InteropServices;
using libomtnet;
using OMTplay;

/// <summary>Tests with own senders on this PC: source off and on again, sound clock, window pictures.</summary>
internal static class SignalTests
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static object? Call(object f, string name, params object[] args) => typeof(Form1).GetMethod(name, Private, args.Select(a => a.GetType()).ToArray())!.Invoke(f, args);
    static T Field<T>(object f, string name) => (T)typeof(Form1).GetField(name, Private)!.GetValue(f)!;
    static void Check(bool value, string message) { if (!value) throw new Exception(message); Console.WriteLine("PASS " + message); }

    // ---------------------------------------------------------------- senders
    const string Ndi = "Processing.NDI.Lib.x64.dll";
    [StructLayout(LayoutKind.Sequential)] struct SendSettings { public IntPtr Name, Groups; [MarshalAs(UnmanagedType.I1)] public bool ClockVideo; [MarshalAs(UnmanagedType.I1)] public bool ClockAudio; }
    [StructLayout(LayoutKind.Sequential)] struct NdiVideo { public int W, H, FourCC, N, D; public float Aspect; public int Format; public long Timecode; public IntPtr Data; public int Stride; public IntPtr Metadata; public long Timestamp; }
    [DllImport(Ndi)] static extern IntPtr NDIlib_send_create(ref SendSettings s);
    [DllImport(Ndi)] static extern void NDIlib_send_destroy(IntPtr p);
    [DllImport(Ndi)] static extern void NDIlib_send_send_video_v2(IntPtr p, ref NdiVideo v);

    const int W = 960, H = 540;
    static readonly IntPtr Picture = MakePicture();
    static IntPtr MakePicture()
    {
        var data = new byte[W * H * 4];
        for (int y = 0, i = 0; y < H; y++)
            for (int x = 0; x < W; x++, i += 4) { data[i] = (byte)(x / 4); data[i + 1] = (byte)(y / 3); data[i + 2] = 60; data[i + 3] = 255; }
        var p = Marshal.AllocHGlobal(data.Length);
        Marshal.Copy(data, 0, p, data.Length);
        return p;
    }

    static void SendNdi(string name, Func<bool> run)
    {
        var text = Marshal.StringToCoTaskMemUTF8(name);
        var s = new SendSettings { Name = text, ClockVideo = true };
        var sender = NDIlib_send_create(ref s);
        while (run())
        {
            var v = new NdiVideo { W = W, H = H, FourCC = 0x41524742, N = 50, D = 1, Format = 1, Timecode = long.MaxValue, Data = Picture, Stride = W * 4 };
            NDIlib_send_send_video_v2(sender, ref v);
        }
        NDIlib_send_destroy(sender);
    }

    static void SendOmt(string name, int channels, Func<bool> run)
    {
        using var sender = new OMTSend(name, OMTQuality.Default);
        var sound = Marshal.AllocHGlobal(960 * channels * 4);
        long sample = 0;
        while (run())
        {
            var video = new OMTMediaFrame { Type = OMTFrameType.Video, Width = W, Height = H, Stride = W * 4, Codec = (int)OMTCodec.BGRA, Data = Picture, DataLength = W * H * 4, FrameRateN = 50, FrameRateD = 1, Timestamp = -1, AspectRatio = 16f / 9 };
            sender.Send(video);     // paced by the timestamp -1
            var data = new float[960 * channels];
            for (int c = 0; c < channels; c++)
                for (int i = 0; i < 960; i++) data[c * 960 + i] = 0.0005f * MathF.Pow(2.2f, c) * MathF.Sin((sample + i) * 0.05f);
            sample += 960;
            Marshal.Copy(data, 0, sound, data.Length);
            sender.Send(new OMTMediaFrame { Type = OMTFrameType.Audio, Codec = (int)OMTCodec.FPA1, SampleRate = 48000, Channels = channels, SamplesPerChannel = 960, Data = sound, DataLength = data.Length * 4, Timestamp = -1 });
        }
        Marshal.FreeHGlobal(sound);
    }

    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr w);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr w, IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr to, int x, int y, int w, int h, IntPtr from, int fx, int fy, int op);

    static void Pump(int ms) { var end = Environment.TickCount64 + ms; while (Environment.TickCount64 < end) { Application.DoEvents(); Thread.Sleep(5); } }
    static bool PumpUntil(Func<bool> done, int ms)
    {
        var end = Environment.TickCount64 + ms;
        while (!done()) { if (Environment.TickCount64 > end) return false; Application.DoEvents(); Thread.Sleep(5); }
        return true;
    }

    // ---------------------------------------------------------------- source off and on again
    public static void SourceRestart(bool ndi)
    {
        string kind = ndi ? "NDI" : "OMT", name = $"omtplayer restart {kind} {Environment.ProcessId}";
        bool on = true;
        Thread Start() { var t = new Thread(() => { if (ndi) SendNdi(name, () => on); else SendOmt(name, 2, () => on); }) { IsBackground = true }; t.Start(); return t; }
        var sender = Start();
        using var form = new Form1();
        form.Show();
        try
        {
            var list = Field<ComboBox>(form, "_cbSources");
            var state = Field<Label>(form, "_lblConnected");
            string? Find() => list.Items.Cast<string>().FirstOrDefault(x => x.Contains(name));
            Check(PumpUntil(() => Find() != null, 15000), kind + " source found");
            string source = Find()!;
            list.SelectedItem = source;
            Call(form, "ConnectSelected");
            Check(PumpUntil(() => state.Text.Contains("CONNECTED") && Field<Chip>(form, "_lblResolution").Text == "540p50", 8000), kind + " connected, format 540p50");
            Call(form, "ToggleFullscreen");
            string time = Field<Chip>(form, "_lblTimestamp").Text;
            Check(time.Length == 11 && int.Parse(time[..2]) < 24, kind + " time of day is valid: " + time);

            on = false; sender.Join();
            Check(PumpUntil(() => state.Text.Contains("NO SIGNAL"), 8000), kind + " source off: NO SIGNAL");
            Pump(3000);
            Check(list.SelectedItem as string == source && Field<bool>(form, "_isFullscreen"), kind + " source off: still selected, still fullscreen");
            on = true; sender = Start();
            Check(PumpUntil(() => state.Text.Contains("CONNECTED"), 20000), kind + " source on again: picture comes back by itself");
            var video = Field<VideoView>(form, "_videoBox");
            Check(video.Presented > 0, "Display running");
        }
        finally { on = false; form.Close(); sender.Join(3000); }
    }

    // ---------------------------------------------------------------- sound clock, simulated time
    public static void AudioClock()
    {
        var exact = new AudioRing(48000);
        var ramp = Enumerable.Range(0, 48000).Select(i => (i / 2) / 48000f).ToArray();
        for (int i = 0; i < 9; i++) exact.Write(ramp.AsSpan(i * 1920, 1920));
        var bytes = new byte[4800 * 8];
        exact.Read(bytes, 0, bytes.Length);
        var got2 = MemoryMarshal.Cast<byte, float>(bytes).ToArray();
        Check(Enumerable.Range(500, 4000).All(i => got2[i * 2] == ramp[i * 2]), "Equal clocks: samples pass unchanged");

        // Packets of 20 ms with up to 15 ms of network delay, device reads 10 ms at a time, 20 minutes.
        foreach (double ppm in new[] { 0.0, 200, -200 })
        {
            var ring = new AudioRing(48000);
            var random = new Random(1);
            const int packet = 960, block = 480;
            double sendTime = 0, readTime = 0.05, sent = 0;
            double phase = 2 * Math.PI * 1000 / 48000, maxLevel = 0, worst = 0;
            var data = new float[packet * 2];
            var output = new byte[block * 8];
            float a = 0, b = 0;
            int underrunsStart = 0;
            var arrivals = new Queue<double>();
            double nextArrival = 0;
            while (readTime < 1200)
            {
                while (nextArrival <= readTime)
                {
                    for (int i = 0; i < packet; i++, sent++) data[i * 2] = data[i * 2 + 1] = 0.5f * (float)Math.Sin(sent * phase);
                    ring.Write(data);
                    sendTime += packet / (48000 * (1 + ppm / 1e6));
                    nextArrival = sendTime + random.NextDouble() * 0.015;
                }
                ring.Read(output, 0, output.Length);
                foreach (var pair in MemoryMarshal.Cast<byte, (float L, float R)>(output))
                {
                    // for a clean sine x[n+1] - 2cos(w) x[n] + x[n-1] is 0: every click shows up here
                    if (readTime > 60) worst = Math.Max(worst, Math.Abs(pair.L - 2 * Math.Cos(phase) * a + b));
                    b = a; a = pair.L;
                }
                if (readTime < 60) underrunsStart = ring.Underruns;
                else maxLevel = Math.Max(maxLevel, ring.LevelMs);
                readTime += block / 48000.0;
            }
            Check(ring.Underruns == underrunsStart && ring.Skips == 0 && maxLevel < 90 && worst < 0.001,
                $"Sender clock {ppm:+0;-0;0} ppm, 20 min: no gap, delay up to {maxLevel:F0} ms, largest click {worst:F5}");
        }

        // The old buffer under the same conditions, for comparison.
        var old = new NAudio.Wave.BufferedWaveProvider(NAudio.Wave.WaveFormat.CreateIeeeFloatWaveFormat(48000, 2)) { BufferDuration = TimeSpan.FromMilliseconds(250), DiscardOnBufferOverflow = true, ReadFully = true };
        double s = 0, r = 0.05, max = 0; int lost = 0; var p = new byte[960 * 8]; var o = new byte[480 * 8];
        while (r < 1200)
        {
            while (s <= r) { if (old.BufferedBytes + p.Length > old.BufferLength) lost++; old.AddSamples(p, 0, p.Length); s += 960 / (48000 * (1 + 200 / 1e6)); }
            old.Read(o, 0, o.Length); max = Math.Max(max, old.BufferedDuration.TotalMilliseconds); r += 0.01;
        }
        Console.WriteLine($"INFO buffer until 1.1.0.9 at +200 ppm: delay up to {max:F0} ms, {lost} packets cut off");
    }

    /// <summary>Reads the newest settings of OMTplay.exe on this PC into memory (nothing is saved, no password printed).</summary>
    public static void ImportSettings()
    {
        var assembly = typeof(Form1).Assembly;
        var type = assembly.GetType("OMTplay.Properties.Settings")!;
        var settings = (System.Configuration.ApplicationSettingsBase)type.GetProperty("Default")!.GetValue(null)!;
        settings["ApiPort"] = 1;
        assembly.GetType("OMTplay.SettingsStore")!.GetMethod("ImportFromOmtplay", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [settings]);
        Check((int)settings["ApiPort"] != 1, "Settings of OMTplay.exe taken over: port " + settings["ApiPort"] + ", API " + settings["ApiEnabled"] +
            ", automatic start " + settings["StartFullscreen"] + ", source " + settings["SelectedSource"]);
    }

    public static void AudioDevice()
    {
        using var audio = new AudioOutput();
        var silence = new float[960 * 2];
        audio.Write(silence, 48000);
        Check(audio.IsOpen, "Audio output opens: " + audio.State);
        var first = audio.Ring;
        for (int i = 0; i < 20; i++) { audio.Write(silence, 48000); Thread.Sleep(20); }
        Check(ReferenceEquals(first, audio.Ring) && audio.Ring!.LevelMs < 150, "Same device is kept while playing");
        audio.Write(silence, 44100);
        Check(audio.IsOpen && !ReferenceEquals(first, audio.Ring) && audio.Ring!.WaveFormat.SampleRate == 44100, "New sample rate opens the output again");
        first = audio.Ring;
        typeof(AudioOutput).GetMethod("RequestReopen", Private)!.Invoke(audio, [100]);   // what a device change does
        Thread.Sleep(150);
        audio.Write(silence, 44100);
        Check(audio.IsOpen && !ReferenceEquals(first, audio.Ring), "Device change opens the output again");
        audio.Close();
        audio.Write(silence, 48000);
        Check(audio.IsOpen, "Plays again after Close");
    }

    // ---------------------------------------------------------------- pictures of the windows
    public static void Shots(string folder)
    {
        Directory.CreateDirectory(folder);
        void Save(Form f, string name)
        {
            f.Refresh(); Application.DoEvents();
            using var b = new Bitmap(f.Width, f.Height);
            f.DrawToBitmap(b, new Rectangle(Point.Empty, f.Size));
            b.Save(Path.Combine(folder, name + ".png"));
            // The same from the screen surface of the window: shows what WM_PRINT leaves out (drop-down arrows).
            using var surface = new Bitmap(f.ClientSize.Width, f.ClientSize.Height);
            using (var to = Graphics.FromImage(surface))
            {
                IntPtr source = GetDC(f.Handle), target = to.GetHdc();
                BitBlt(target, 0, 0, surface.Width, surface.Height, source, 0, 0, 0x00CC0020);
                to.ReleaseHdc(target); ReleaseDC(f.Handle, source);
            }
            surface.Save(Path.Combine(folder, name + "-screen.png"));
        }
        string source = "omtplayer picture " + Environment.ProcessId;
        bool on = true;
        var sender = new Thread(() => SendOmt(source, 8, () => on)) { IsBackground = true };
        sender.Start();
        using var form = new Form1();
        form.Show();
        Pump(1500);
        Save(form, "main-idle");
        var list = Field<ComboBox>(form, "_cbSources");
        Check(PumpUntil(() => list.Items.Cast<string>().Any(x => x.Contains(source)), 15000), "Picture source found");
        list.SelectedItem = list.Items.Cast<string>().First(x => x.Contains(source));
        Call(form, "ConnectSelected");
        Pump(3000);
        Save(form, "main-connected");
        using (var settings = new Setting()) { settings.Show(form); Pump(300); Save(settings, "settings"); }
        using (var help = new ApiHelpForm(25901)) { help.Show(form); Pump(300); Save(help, "help"); }
        on = false; sender.Join();
        Pump(3500);
        Save(form, "main-nosignal");
        form.Close();
    }
}
