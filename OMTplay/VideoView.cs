using System.Diagnostics;
using System.Runtime.InteropServices;
using Vortice.Direct2D1;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using Vortice.Mathematics;
using D2DFactoryType = Vortice.Direct2D1.FactoryType;
using DCommonAlphaMode = Vortice.DCommon.AlphaMode;
using DCommonPixelFormat = Vortice.DCommon.PixelFormat;
using FeatureLevel = Vortice.Direct3D.FeatureLevel;

namespace OMTplay;

/// <summary>
/// Video display paced by the monitor (replaces PictureBox + WinForms timer).
///
/// Why: the old display showed "the newest picture" whenever a ~15.6 ms
/// WinForms timer fired and GDI+ got round to painting. That clock runs
/// against the 20 ms of a 50p source, so pictures were shown twice or skipped
/// at random: smooth motion (e.g. a scrolling teleprompter) stuttered badly,
/// while vMix showed the same source cleanly.
///
/// Now: received pictures are copied into a small queue (jitter buffer). A
/// render thread waits on a flip-model swapchain (frame latency 2: one picture in reserve), i.e.
/// once per monitor refresh, and advances the queue by source rate / refresh rate
/// pictures per refresh (exactly 1 when both are equal within 2 %, e.g. 50p on
/// 50 Hz: every picture shown exactly once). The buffer starts at 2 pictures
/// and grows by one (up to 6) whenever it runs empty, since an OMT stream over
/// the network can arrive in bursts (measured from the NUC: gaps of 1-54 ms).
/// A picture is dropped only when the queue stayed above the buffer target for
/// a whole 2 s window (clock drift), never because of a single burst.
/// Statistics every 5 s in %LocalAppData%\OMTplay\video-stats.log. Scaling (letterboxed) on the GPU
/// with Direct2D.
/// </summary>
public sealed class VideoView : Control
{
    private const int Prebuffer = 2;     // pictures held before showing at first (≈ 40 ms at 50p)
    private const int MaxTarget = 6;     // buffer grows up to this after underruns (≈ 120 ms)
    private const int MaxQueue = MaxTarget + 4;
    // One picture in reserve (frame latency 2, 3 buffers): a render thread that
    // wakes up a refresh late no longer leaves the old picture on screen. Same
    // fix as Prompter3's output (2026-12-06); seen here as maxRefreshGapMs 40/58.
    private const uint Buffers = 3;
    private const uint FrameLatency = 2;

    private sealed class Frame
    {
        public byte[] Data = Array.Empty<byte>();
        public int Width, Height, Stride;
        public double Fps;
        public long Seq;
    }

    // ---- queue (receive thread → render thread) ----
    private readonly object _lock = new();
    private readonly Queue<Frame> _queue = new();
    private readonly Stack<Frame> _pool = new();
    private bool _clearRequested;
    private long _seq;

    // ---- render thread ----
    private Thread? _thread;
    private volatile bool _stop;
    private IntPtr _hwnd;
    private volatile int _pendingW, _pendingH;
    private volatile bool _resizePending;

    private ID3D11Device? _device;
    private ID3D11DeviceContext? _context;
    private IDXGISwapChain1? _swap;
    private IntPtr _waitable;
    private ID2D1Factory1? _d2dFactory;
    private ID2D1Device? _d2dDevice;
    private ID2D1DeviceContext? _dc;
    private ID2D1Bitmap1? _target;
    private ID2D1Bitmap1? _picture;
    private int _picW, _picH;
    private Frame? _shown;

    // ---- statistics (any thread) ----
    private long _repeated, _dropped, _presented;
    public long Presented => Interlocked.Read(ref _presented);
    /// <summary>Refreshes where a due picture was missing (queue empty).</summary>
    public long Repeated => Interlocked.Read(ref _repeated);
    /// <summary>Pictures dropped to keep the queue short (clock drift, bursts).</summary>
    public long Dropped => Interlocked.Read(ref _dropped);
    public double DisplayHz { get; private set; }

    public VideoView()
    {
        SetStyle(ControlStyles.Opaque | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        SetStyle(ControlStyles.OptimizedDoubleBuffer, false);
        BackColor = System.Drawing.Color.Black;
    }

    /// <summary>Copies one BGRA/BGRX picture into the queue. Any thread; the
    /// caller's buffer may be reused as soon as this returns.</summary>
    public void Submit(IntPtr data, int width, int height, int stride, int rateN, int rateD)
    {
        if (data == IntPtr.Zero || width <= 0 || height <= 0) return;
        int rowBytes = width * 4;
        if (Math.Abs(stride) < rowBytes) return;
        int size = rowBytes * height;

        Frame f;
        lock (_lock) f = _pool.Count > 0 ? _pool.Pop() : new Frame();
        if (f.Data.Length < size) f.Data = GC.AllocateUninitializedArray<byte>(size, pinned: true);
        CopyPicture(data, width, height, stride, f.Data);
        f.Width = width; f.Height = height; f.Stride = rowBytes;
        f.Fps = rateN > 0 && rateD > 0 ? (double)rateN / rateD : 0;

        lock (_lock)
        {
            f.Seq = ++_seq;
            _queue.Enqueue(f);
            // Hard limit (render thread stalled, window hidden): drop the oldest.
            while (_queue.Count > MaxQueue)
            {
                _pool.Push(_queue.Dequeue());
                Interlocked.Increment(ref _dropped);
            }
        }
    }

    /// <summary>Rows top to bottom into a packed BGRA array (stride may be
    /// negative: <paramref name="data"/> is the first row either way).</summary>
    internal static void CopyPicture(IntPtr data, int width, int height, int stride, byte[] dst)
    {
        int rowBytes = width * 4;
        if (stride == rowBytes)
            Marshal.Copy(data, dst, 0, rowBytes * height);
        else
            for (int y = 0; y < height; y++)
                Marshal.Copy(IntPtr.Add(data, y * stride), dst, y * rowBytes, rowBytes);
    }

    /// <summary>Black picture, queue emptied (disconnect).</summary>
    public void ClearPicture()
    {
        lock (_lock)
        {
            while (_queue.Count > 0) _pool.Push(_queue.Dequeue());
            _clearRequested = true;
        }
    }

    protected override void OnPaint(PaintEventArgs e) { /* the swapchain draws */ }
    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (DesignMode || System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime) return;
        _hwnd = Handle;
        _pendingW = Math.Max(1, ClientSize.Width);
        _pendingH = Math.Max(1, ClientSize.Height);
        _stop = false;
        _thread = new Thread(Run) { IsBackground = true, Name = "Video display", Priority = ThreadPriority.AboveNormal };
        _thread.Start();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        StopThread();
        base.OnHandleDestroyed(e);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _pendingW = Math.Max(1, ClientSize.Width);
        _pendingH = Math.Max(1, ClientSize.Height);
        _resizePending = true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) StopThread();
        base.Dispose(disposing);
    }

    private void StopThread()
    {
        _stop = true;
        _thread?.Join(2000);
        _thread = null;
    }

    // ------------------------------------------------------------------ render thread

    private void Run()
    {
        ProcessTuning.ApplyToRenderThread();
        while (!_stop)
        {
            try
            {
                Init();
                Loop();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("VideoView: " + ex);
                Thread.Sleep(500);
            }
            finally
            {
                Release();
            }
        }
    }

    private void Init()
    {
        var levels = new[] { FeatureLevel.Level_11_1, FeatureLevel.Level_11_0, FeatureLevel.Level_10_1, FeatureLevel.Level_10_0 };
        D3D11.D3D11CreateDevice(null, DriverType.Hardware, DeviceCreationFlags.BgraSupport, levels,
            out _device, out _, out _context).CheckError();

        using var factory = DXGI.CreateDXGIFactory2<IDXGIFactory2>(false);
        var desc = new SwapChainDescription1
        {
            Width = (uint)_pendingW,
            Height = (uint)_pendingH,
            Format = Format.B8G8R8A8_UNorm,
            BufferCount = Buffers,
            BufferUsage = Usage.RenderTargetOutput,
            SampleDescription = new SampleDescription(1, 0),
            Scaling = Scaling.Stretch,
            SwapEffect = SwapEffect.FlipDiscard,
            AlphaMode = Vortice.DXGI.AlphaMode.Ignore,
            Flags = SwapChainFlags.FrameLatencyWaitableObject,
        };
        _swap = factory.CreateSwapChainForHwnd(_device!, _hwnd, desc, null, null);
        factory.MakeWindowAssociation(_hwnd, WindowAssociationFlags.IgnoreAltEnter);
        using (var sc2 = _swap.QueryInterface<IDXGISwapChain2>())
        {
            sc2.MaximumFrameLatency = FrameLatency;
            _waitable = sc2.FrameLatencyWaitableObject;
        }
        _resizePending = false;

        _d2dFactory = D2D1.D2D1CreateFactory<ID2D1Factory1>(D2DFactoryType.SingleThreaded);
        using (var dxgiDevice = _device!.QueryInterface<IDXGIDevice>())
            _d2dDevice = _d2dFactory.CreateDevice(dxgiDevice);
        _dc = _d2dDevice.CreateDeviceContext(DeviceContextOptions.None);
        CreateTarget();
    }

    private void CreateTarget()
    {
        using var surface = _swap!.GetBuffer<IDXGISurface>(0);
        var props = new BitmapProperties1(new DCommonPixelFormat(Format.B8G8R8A8_UNorm, DCommonAlphaMode.Ignore),
            96, 96, BitmapOptions.Target | BitmapOptions.CannotDraw);
        _target = _dc!.CreateBitmapFromDxgiSurface(surface, props);
    }

    private void Release()
    {
        if (_dc != null) _dc.Target = null;
        _picture?.Dispose(); _picture = null; _picW = _picH = 0; _uploadedSeq = 0;
        _target?.Dispose(); _target = null;
        _dc?.Dispose(); _dc = null;
        _d2dDevice?.Dispose(); _d2dDevice = null;
        _d2dFactory?.Dispose(); _d2dFactory = null;
        if (_waitable != IntPtr.Zero) { CloseHandle(_waitable); _waitable = IntPtr.Zero; }
        _swap?.Dispose(); _swap = null;
        _context?.ClearState(); _context?.Dispose(); _context = null;
        _device?.Dispose(); _device = null;
        lock (_lock) { if (_shown != null) { _pool.Push(_shown); _shown = null; } }
    }

    private readonly double[] _gaps = new double[31], _sorted = new double[31];
    private int _gapPos, _gapCount;

    private void Loop()
    {
        _gapPos = _gapCount = 0;
        var freq = (double)Stopwatch.Frequency;
        long last = 0;
        double interval = 0;      // smoothed refresh interval, seconds
        double acc = 0;           // pictures due, fractional
        bool started = false;     // buffer filled to the target
        int target = Prebuffer;   // grows by one with every underrun (jittery network)
        int windowMin = int.MaxValue, windowLen = 0;

        // statistics for the log (every 5 s)
        long statStart = Stopwatch.GetTimestamp();
        int stPresented = 0, stRepeats = 0, stDrops = 0, stLate = 0, stQMin = int.MaxValue, stQMax = 0;
        double stMaxDt = 0, stMaxWork = 0;

        while (!_stop)
        {
            WaitForSingleObjectEx(_waitable, 100, true);
            var now = Stopwatch.GetTimestamp();
            if (last != 0)
            {
                var dt = (now - last) / freq;
                stMaxDt = Math.Max(stMaxDt, dt);
                if (interval > 0 && dt > 1.5 * interval) stLate++;
                // Refresh interval = median of the last 31 wake-up gaps. (Was a
                // running average seeded with the first gap: right after start the
                // empty swapchain signals twice in quick succession, the seed was
                // ~9 ms, every normal 20 ms gap was then rejected as an outlier and
                // the player ran a 50 Hz screen as 112 Hz - showing ~22 of 50
                // pictures per second. Peter 2026-12-07, NUC source.)
                if (dt > 0.003 && dt < 0.1)
                {
                    _gaps[_gapPos] = dt;
                    _gapPos = (_gapPos + 1) % _gaps.Length;
                    if (_gapCount < _gaps.Length) _gapCount++;
                }
                if (_gapCount >= 8)
                {
                    Array.Copy(_gaps, _sorted, _gapCount);
                    Array.Sort(_sorted, 0, _gapCount);
                    interval = _sorted[_gapCount / 2];
                }
            }
            last = now;
            if (interval > 0) DisplayHz = 1 / interval;

            if (_resizePending) DoResize();

            // Pick the picture for this refresh.
            int queued;
            lock (_lock)
            {
                if (_clearRequested)
                {
                    _clearRequested = false;
                    if (_shown != null) { _pool.Push(_shown); _shown = null; }
                    started = false;
                    acc = 0;
                    target = Prebuffer;
                }
                if (!started && _queue.Count >= target)
                {
                    started = true; acc = 1; windowMin = int.MaxValue; windowLen = 0;
                    // Pictures piled up while (re)starting: cut back to the target
                    // at once instead of dropping them one by one while playing.
                    while (_queue.Count > target) _pool.Push(_queue.Dequeue());
                }
                else if (started)
                {
                    var fps = _queue.Count > 0 ? _queue.Peek().Fps : _shown?.Fps ?? 0;
                    var ratio = fps > 0 && interval > 0 ? fps * interval : 1;
                    if (Math.Abs(ratio - 1) < 0.02) ratio = 1;   // same rate: exactly one per refresh
                    acc += ratio;
                }

                if (started)
                {
                    var due = (int)acc;
                    acc -= due;
                    if (due > _queue.Count)
                    {
                        // Ran empty (network gap / sender slower): repeat the
                        // last picture, refill to a bigger buffer.
                        Interlocked.Increment(ref _repeated); stRepeats++;
                        due = _queue.Count;
                        started = false;
                        acc = 0;
                        if (target < MaxTarget) target++;
                    }
                    for (var i = 0; i < due; i++)
                    {
                        if (_shown != null) _pool.Push(_shown);
                        _shown = _queue.Dequeue();
                    }

                    // Clock drift / excess latency: drop one picture only if the
                    // queue stayed above the target for a whole window (2 s at
                    // 50 Hz) - never because of a single burst.
                    windowMin = Math.Min(windowMin, _queue.Count);
                    if (++windowLen >= 100)
                    {
                        if (windowMin > target && _queue.Count > 0)
                        {
                            _pool.Push(_queue.Dequeue());
                            Interlocked.Increment(ref _dropped); stDrops++;
                        }
                        windowMin = int.MaxValue; windowLen = 0;
                    }
                }
                queued = _queue.Count;
            }
            stQMin = Math.Min(stQMin, queued); stQMax = Math.Max(stQMax, queued);

            var w0 = Stopwatch.GetTimestamp();
            Draw();
            stMaxWork = Math.Max(stMaxWork, (Stopwatch.GetTimestamp() - w0) * 1000 / freq);
            var hr = _swap!.Present(1, PresentFlags.None);
            if (hr.Failure) throw new InvalidOperationException($"Present failed: 0x{hr.Code:X8}");
            if (hr.Code == 0x087A0001) Thread.Sleep(10); // DXGI_STATUS_OCCLUDED (minimised)
            Interlocked.Increment(ref _presented); stPresented++;

            var tNow = Stopwatch.GetTimestamp();
            if (tNow - statStart >= 5 * freq)
            {
                if (_shown != null)
                    StatsLog($"video presented={stPresented} displayHz={DisplayHz:F2} srcFps={_shown.Fps:F2} {_shown.Width}x{_shown.Height} " +
                             $"repeats={stRepeats} drops={stDrops} lateWakes={stLate} buffer={target} queueMin/Max={stQMin}/{stQMax} " +
                             $"maxRefreshGapMs={stMaxDt * 1000:F1} maxDrawMs={stMaxWork:F1}");
                statStart = tNow;
                stPresented = stRepeats = stDrops = stLate = stQMax = 0; stQMin = int.MaxValue;
                stMaxDt = stMaxWork = 0;
            }
        }
    }

    private static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OMTplay", "video-stats.log");

    /// <summary>One line into %LocalAppData%\OMTplay\video-stats.log (kept below ~1 MB).</summary>
    private static void StatsLog(string line)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            var fi = new FileInfo(LogPath);
            if (fi.Exists && fi.Length > 1_000_000) File.Move(LogPath, LogPath + ".old", true);
            File.AppendAllText(LogPath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}{Environment.NewLine}");
        }
        catch { }
    }

    private void DoResize()
    {
        _resizePending = false;
        _dc!.Target = null;
        _target?.Dispose(); _target = null;
        _swap!.ResizeBuffers(Buffers, (uint)_pendingW, (uint)_pendingH, Format.Unknown, SwapChainFlags.FrameLatencyWaitableObject).CheckError();
        CreateTarget();
    }

    private void Draw()
    {
        var dc = _dc!;
        var f = _shown;
        if (f != null && (_picture == null || _picW != f.Width || _picH != f.Height))
        {
            _picture?.Dispose();
            _picture = dc.CreateBitmap(new SizeI(f.Width, f.Height), IntPtr.Zero, 0,
                new BitmapProperties1(new DCommonPixelFormat(Format.B8G8R8A8_UNorm, DCommonAlphaMode.Ignore), 96, 96, BitmapOptions.None));
            _picW = f.Width; _picH = f.Height;
            _uploadedSeq = 0;
        }
        if (f != null) UploadIfNew(f);

        dc.Target = _target;
        dc.BeginDraw();
        dc.Clear(new Color4(0f, 0f, 0f, 1f));
        if (f != null && _picture != null)
        {
            var size = _target!.PixelSize;
            float tw = size.Width, th = size.Height;
            var scale = Math.Min(tw / f.Width, th / f.Height);
            float w = f.Width * scale, h = f.Height * scale;
            float x = (tw - w) / 2f, y = (th - h) / 2f;
            // 1:1 when the picture fits exactly, otherwise cubic (sharper than
            // linear when 720p is shown on a 1080 screen).
            var mode = scale == 1f ? Vortice.Direct2D1.InterpolationMode.NearestNeighbor
                                   : Vortice.Direct2D1.InterpolationMode.HighQualityCubic;
            dc.DrawBitmap(_picture, new Rect(x, y, w, h), 1f, mode, null, null);
        }
        dc.EndDraw().CheckError();
    }

    private long _uploadedSeq;

    // Frames are pooled, so "new picture" is recognised by its sequence number.
    // Data arrays are allocated pinned (Submit), so the address is stable.
    private void UploadIfNew(Frame f)
    {
        if (_uploadedSeq == f.Seq) return;
        _picture!.CopyFromMemory(Marshal.UnsafeAddrOfPinnedArrayElement(f.Data, 0), (uint)f.Stride);
        _uploadedSeq = f.Seq;
    }

    [DllImport("kernel32.dll")]
    private static extern uint WaitForSingleObjectEx(IntPtr handle, uint ms, bool alertable);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);
}
