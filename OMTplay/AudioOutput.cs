using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using NAudio.Wave;

namespace OMTplay;

/// <summary>
/// Stereo buffer between the network (sender's clock) and the sound card (its own clock).
///
/// The old BufferedWaveProvider had no such compensation: with a sender running slightly fast the
/// buffer grew to its limit (sound up to 250 ms late) and then lost packets for good, with a slow
/// one it ran empty at every late packet. Here the lowest level of each second is held at a small
/// target by reading minimally faster or slower (0.3 % at most, not audible). After running empty
/// the target grows by 10 ms, up to 100 ms, for networks that deliver in bursts.
/// </summary>
public sealed class AudioRing : IWaveProvider
{
    private const double MaxAdjust = 0.003;
    private const int Channels = 2;
    private readonly object _lock = new();
    private readonly float[] _data;
    private readonly int _capacity, _rate;      // frames
    private readonly bool _pcm16;
    private long _write;
    private double _read;
    private double _step = 1;
    private bool _filling = true;
    private int _target, _packet;
    private float _gain;                         // short fade in after a gap: no click
    private float _lastL, _lastR;
    private double _windowMin = double.MaxValue;
    private int _windowFrames;

    public WaveFormat WaveFormat { get; }
    /// <summary>Times the buffer ran empty while playing.</summary>
    public int Underruns { get; private set; }
    /// <summary>Times a surplus was skipped at once (after a burst).</summary>
    public int Skips { get; private set; }
    public double LevelMs { get { lock (_lock) return (_write - _read) * 1000 / _rate; } }

    public AudioRing(int sampleRate, bool pcm16 = false)
    {
        _rate = sampleRate;
        _pcm16 = pcm16;
        _capacity = sampleRate;                  // one second
        _data = new float[_capacity * Channels];
        _target = sampleRate / 50;               // 20 ms at the lowest point
        WaveFormat = pcm16 ? new WaveFormat(sampleRate, 16, Channels)
                           : WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, Channels);
    }

    /// <summary>Interleaved stereo samples.</summary>
    public void Write(ReadOnlySpan<float> stereo)
    {
        int frames = Math.Min(stereo.Length / Channels, _capacity / 2);
        lock (_lock)
        {
            _packet = Math.Max(frames, _packet - _packet / 64);
            for (int i = 0; i < frames; i++)
            {
                int at = (int)((_write + i) % _capacity) * Channels;
                _data[at] = stereo[i * 2];
                _data[at + 1] = stereo[i * 2 + 1];
            }
            _write += frames;
            // A burst after a network gap: go straight back to the normal delay.
            if (_write - _read > _target + _packet + _rate / 5)
            {
                _read = _write - _target - _packet;
                _gain = 0;
                _windowMin = double.MaxValue;
                _windowFrames = 0;
                if (!_filling) Skips++;
            }
        }
    }

    public int Read(byte[] buffer, int offset, int count)
    {
        int frames = count / WaveFormat.BlockAlign;
        var target = buffer.AsSpan(offset, count);
        target.Clear();
        var floats = _pcm16 ? default : MemoryMarshal.Cast<byte, float>(target);
        var shorts = _pcm16 ? MemoryMarshal.Cast<byte, short>(target) : default;
        lock (_lock)
        {
            if (_filling && _write - _read >= _target + _packet && _write > 0)
            {
                _filling = false;
                _gain = 0;
                _windowMin = double.MaxValue;
                _windowFrames = 0;
            }
            float fade = 1f / (_rate * 0.005f);
            for (int i = 0; i < frames; i++)
            {
                if (!_filling && _read + 3 > _write)
                {
                    _filling = true;
                    Underruns++;
                    _target = Math.Min(_rate / 10, _target + _rate / 100);
                }
                if (_filling)
                {
                    _lastL *= 0.98f; _lastR *= 0.98f;   // fade out instead of a hard edge
                }
                else
                {
                    _gain = Math.Min(1, _gain + fade);
                    Sample(out _lastL, out _lastR);
                    _lastL *= _gain; _lastR *= _gain;
                    _read += _step;
                }
                if (_pcm16)
                {
                    shorts[i * 2] = (short)(Math.Clamp(_lastL, -1f, 1f) * 32767f);
                    shorts[i * 2 + 1] = (short)(Math.Clamp(_lastR, -1f, 1f) * 32767f);
                }
                else
                {
                    floats[i * 2] = _lastL;
                    floats[i * 2 + 1] = _lastR;
                }
            }
            if (!_filling) Regulate(frames);
        }
        return count;
    }

    // Lowest level of a second against the target; the difference is made up within ~10 s.
    private void Regulate(int frames)
    {
        _windowMin = Math.Min(_windowMin, _write - _read);
        _windowFrames += frames;
        if (_windowFrames < _rate) return;
        double adjust = Math.Clamp((_windowMin - _target) / _rate / 10, -MaxAdjust, MaxAdjust);
        _step += 0.4 * (1 + adjust - _step);
        _windowMin = double.MaxValue;
        _windowFrames = 0;
    }

    // Cubic interpolation between the samples; on a whole position this is the sample itself.
    private void Sample(out float left, out float right)
    {
        long i = (long)_read;
        float t = (float)(_read - i);
        int b = (int)(i % _capacity) * Channels;
        if (t == 0) { left = _data[b]; right = _data[b + 1]; return; }
        int a = (int)(Math.Max(0, i - 1) % _capacity) * Channels;
        int c = (int)((i + 1) % _capacity) * Channels;
        int d = (int)((i + 2) % _capacity) * Channels;
        left = Cubic(_data[a], _data[b], _data[c], _data[d], t);
        right = Cubic(_data[a + 1], _data[b + 1], _data[c + 1], _data[d + 1], t);
    }

    private static float Cubic(float a, float b, float c, float d, float t) =>
        b + 0.5f * t * (c - a + t * (2 * a - 5 * b + 4 * c - d + t * (3 * (b - c) + d - a)));
}

/// <summary>
/// Plays on the Windows default device and stays on it: when the device disappears, another one
/// becomes the default or none existed at first, it is opened again (every 2 s until it works).
/// Before, the sound stayed off until the next connect. Write comes from the receive thread;
/// Dispose only after that thread has ended.
/// </summary>
public sealed class AudioOutput : IDisposable
{
    private IWavePlayer? _player;
    private AudioRing? _ring;
    private int _rate;
    private long _retryAt;
    private long _reopenAt = long.MaxValue;
    private string _problem = "";
    private readonly MMDeviceEnumerator? _devices;
    private readonly DefaultDeviceWatcher? _watcher;

    public AudioRing? Ring => _ring;
    public bool IsOpen => _player != null;
    /// <summary>Name of the device, or what is wrong; empty before the first sound.</summary>
    public volatile string State = "";
    public volatile bool Failed;

    public AudioOutput()
    {
        try
        {
            _devices = new MMDeviceEnumerator();
            _watcher = new DefaultDeviceWatcher(() => RequestReopen(300));
            _devices.RegisterEndpointNotificationCallback(_watcher);
        }
        catch (Exception ex) { AppLog.Error("Audio device watch", ex); }
    }

    private void RequestReopen(int delayMs) => Interlocked.Exchange(ref _reopenAt, Environment.TickCount64 + delayMs);

    public void Write(ReadOnlySpan<float> stereo, int sampleRate)
    {
        long now = Environment.TickCount64;
        bool reopen = now >= Interlocked.Read(ref _reopenAt);
        if (reopen || sampleRate != _rate || (_player == null && now >= _retryAt)) Open(sampleRate);
        _ring?.Write(stereo);
    }

    private void Open(int sampleRate)
    {
        Close();
        Interlocked.Exchange(ref _reopenAt, long.MaxValue);
        _rate = sampleRate;
        string problem = "";
        // Shared mode with float, then 16 bit, then the old Windows interface.
        for (int attempt = 0; attempt < 3; attempt++)
        {
            IWavePlayer? player = null;
            try
            {
                var ring = new AudioRing(sampleRate, pcm16: attempt > 0);
                string name = "Windows default";
                if (attempt < 2)
                {
                    using var devices = new MMDeviceEnumerator();
                    var device = devices.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console);
                    name = device.FriendlyName;
                    player = new WasapiOut(device, AudioClientShareMode.Shared, true, 60);
                }
                else player = new WaveOutEvent { DesiredLatency = 150 };
                player.PlaybackStopped += (sender, e) =>
                {
                    if (!ReferenceEquals(sender, _player)) return;   // closed by us
                    if (e.Exception != null) AppLog.Error("Audio device", e.Exception);
                    RequestReopen(500);
                };
                player.Init(ring);
                _player = player;
                _ring = ring;
                player.Play();
                if (_problem.Length > 0 || State != name) AppLog.Write($"audio output: {name}, {sampleRate} Hz");
                _problem = "";
                State = name;
                Failed = false;
                return;
            }
            catch (Exception ex)
            {
                _player = null;
                _ring = null;
                problem = ex.Message;
                try { player?.Dispose(); } catch { }
            }
        }
        _retryAt = Environment.TickCount64 + 2000;
        if (_problem != problem) AppLog.Write("audio output not available, trying again every 2 s: " + problem);
        _problem = problem;
        State = "no audio device";
        Failed = true;
    }

    /// <summary>Stops playing; the next Write opens the device again.</summary>
    public void Close()
    {
        var player = _player;
        _player = null;
        _ring = null;
        _retryAt = 0;
        if (player == null) return;
        try { player.Stop(); } catch (Exception ex) { AppLog.Error("Audio stop", ex); }
        try { player.Dispose(); } catch (Exception ex) { AppLog.Error("Audio stop", ex); }
    }

    public void Dispose()
    {
        Close();
        try { if (_watcher != null) _devices?.UnregisterEndpointNotificationCallback(_watcher); } catch { }
        _devices?.Dispose();
    }

    private sealed class DefaultDeviceWatcher(Action changed) : IMMNotificationClient
    {
        public void OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId)
        {
            if (flow == DataFlow.Render && role == Role.Console) changed();
        }
        public void OnDeviceStateChanged(string deviceId, DeviceState newState) { }
        public void OnDeviceAdded(string pwstrDeviceId) { }
        public void OnDeviceRemoved(string deviceId) { }
        public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key) { }
    }
}
