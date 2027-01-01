using System.Diagnostics;
using System.Runtime.InteropServices;
using libomtnet;

namespace OMTplay
{
    public partial class Form1 : Form
    {
        // --- OMT SDK objects (connection) ---
        private OMTDiscovery? _discovery;
        private OMTReceive? _receiver;
        private NdiDiscovery? _ndiDiscovery;
        private NdiReceiver? _ndiReceiver;
        private Dictionary<string, NdiSource> _ndiSources = new();
        private bool IsConnected => _receiver != null || _ndiReceiver != null;
        private readonly ToolTip _sourceTip = new();
        private Thread? _rxThread;
        private CancellationTokenSource? _cts;

        // --- Audio: buffer with clock compensation, follows the Windows default device ---
        private readonly AudioOutput _audio = new();

        // --- Fullscreen state ---
        private bool _isFullscreen = false; // Aktueller Vollbildzustand (NICHT in Settings!)
        private FormBorderStyle _oldBorderStyle;
        private Rectangle _oldBounds;

        // 0..3: stereo pairs; 4..11: individual input channels duplicated to L/R.
        private volatile int _audioSelection;
        private readonly object _meterLock = new();
        private readonly float[] _inputPeaks = new float[8];
        private int _meterChannels;


        private readonly System.Windows.Forms.Timer _discoveryTimer = new() { Interval = 1000 };
        private readonly System.Windows.Forms.Timer _displayTimer = new() { Interval = 33 };
        private readonly object _frameLock = new();
        private bool _pendingLabels;
        private string _pendingResolution = "-", _pendingTimestamp = "-";
        private volatile int _receivedChannels;
        private bool _autoConnectPending;
        private long _sourcesChangedAt;
        private string _notice = "";            // startup problem, shown beside the source count

        // Signal watch: both libraries connect again by themselves when a source comes back;
        // meanwhile the last picture stays and the state line says so.
        private const int SignalTimeoutMs = 2000;
        private long _lastFrameTick;            // receive thread -> window
        private long _connectedAt;
        private bool _hadSignal, _signalLost;
        private bool _cursorHidden;
        private Rectangle _videoBounds;
        private AnchorStyles _videoAnchor;
        private int _videoDpi;
        private string? _connectedAddress;

        public void ShowAutoStart() => label2.Text = AutoStartText();

        public const string AppTitle = "FastVideo OMT Player";

        private static string AutoStartText() =>
            "Automatic start: " + (Properties.Settings.Default.StartFullscreen ? "on" : "off");

        public Form1()
        {
            InitializeComponent();
            ResetBandwidth();
            _cbAudio.SelectedIndex = Math.Clamp(Properties.Settings.Default.AudioSelection, 0, _cbAudio.Items.Count - 1);
            _cbSources.DropDown += (_, _) => SizeSourceDropdown();
            _cbSources.SelectedIndexChanged += (_, _) => _sourceTip.SetToolTip(_cbSources, _cbSources.Text);

            // The keys N, P and F work again as soon as something is chosen (the source field takes text).
            _cbSources.SelectionChangeCommitted += (_, _) => BeginInvoke(() => _videoBox.Focus());
            _cbAudio.SelectionChangeCommitted += (_, _) =>
            {
                Properties.Settings.Default.AudioSelection = _cbAudio.SelectedIndex;
                SettingsStore.Save();
                BeginInvoke(() => _videoBox.Focus());
            };
            _videoBox.DoubleClick += (_, _) => ToggleFullscreen();
            _videoBox.MouseDown += (_, _) => _videoBox.Focus();

            _displayTimer.Tick += (_, _) => DisplayLatestFrame();
            _displayTimer.Start();
            _discoveryTimer.Tick += (_, _) => RefreshSources();
            // --- UI event assignments ---
            _btnRefresh.Click += (s, e) => RefreshSources();
            _btnConnect.Click += (s, e) => ConnectSelected();
            _btnDisconnect.Click += (s, e) => Disconnect();
            _btnFullscreen.Click += (s, e) => ToggleFullscreen();
            _btnExit.Click += (s, e) => ExitWithConfirmation();

            KeyPreview = true;

            FormClosing += Form1_FormClosing;
            Shown += (_, _) => StartUpdateCheck();
            _lblVersion.Click += ShowUpdate;

        }

        // --- UI: Window has one fixed size (designed layout), no maximise ---
        // Was FixedSingle with maximise allowed and a smaller MinimumSize:
        // maximising / Win+Up / double-click on the title bar stretched the
        // window while the controls kept their designed positions.
        private Size _windowSize;

        private void LockWindowSize()
        {
            // A small or strongly scaled screen: the picture gets smaller, all controls stay reachable.
            var area = Screen.FromControl(this).WorkingArea;
            Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
            MaximizeBox = false;
            _windowSize = Size;
            MinimumSize = MaximumSize = _windowSize;
        }

        // Fullscreen needs the whole screen: lift the limits, set them again on exit.
        private void UnlockWindowSize()
        {
            MaximumSize = Size.Empty;
            MinimumSize = Size.Empty;
        }

        // Maximised from outside (Win+Up, taskbar, another program): back to normal, centred.
        // (WM_SIZE with SIZE_MAXIMIZED: comes even when the fixed size does not change.)
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x0005 && m.WParam == 2 && !_isFullscreen && _windowSize != Size.Empty && IsHandleCreated)
                BeginInvoke(() =>
                {
                    if (_isFullscreen || WindowState != FormWindowState.Maximized) return;
                    WindowState = FormWindowState.Normal;
                    CenterToScreen();
                });
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            if (_isFullscreen) { base.OnDpiChanged(e); return; }
            UnlockWindowSize();
            base.OnDpiChanged(e);
            LockWindowSize();
        }

        // --- UI: Fullscreen toggle ---
        private void ToggleFullscreen()
        {
            // Überprüfe, ob eine Quelle verbunden ist
            if (!IsConnected && !_isFullscreen)
            {
                return; // Methode abbrechen, wenn keine Verbindung besteht
            }

            // Vollbildmodus umschalten
            if (!_isFullscreen) // Verwende _isFullscreen statt Properties.Settings.Default.StartFullscreen
            {
                _isFullscreen = true; // Setze den lokalen Zustand auf true
                StopUpdateCheck();
                _oldBorderStyle = this.FormBorderStyle;
                _oldBounds = this.Bounds;
                _videoBounds = _videoBox.Bounds;
                _videoAnchor = _videoBox.Anchor;
                _videoDpi = DeviceDpi;
                UnlockWindowSize();
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
                ShowControls(false);
                _videoBox.Dock = DockStyle.Fill;
                _videoBox.Focus();
                Cursor.Hide();
                _cursorHidden = true;
            }
            else
            {
                _isFullscreen = false; // Setze den lokalen Zustand auf false
                FormBorderStyle = _oldBorderStyle;
                WindowState = FormWindowState.Normal;
                this.Location = _oldBounds.Location;
                this.Size = _oldBounds.Size;
                ShowControls(true);
                _videoBox.Dock = DockStyle.None;
                _videoBox.Anchor = _videoAnchor;
                float zoom = (float)DeviceDpi / _videoDpi;   // scaling changed meanwhile
                _videoBox.Bounds = new Rectangle((int)(_videoBounds.X * zoom), (int)(_videoBounds.Y * zoom),
                    (int)(_videoBounds.Width * zoom), (int)(_videoBounds.Height * zoom));
                WindowState = FormWindowState.Normal;
                if (_windowSize != Size.Empty) { Size = _windowSize; MinimumSize = MaximumSize = _windowSize; }
                if (_cursorHidden) { Cursor.Show(); _cursorHidden = false; }
                this.PerformLayout();
                StartUpdateCheck();
            }
        }

        private void ShowControls(bool visible)
        {
            foreach (Control control in Controls)
                if (control != _videoBox) control.Visible = visible;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // Text entry and open dropdowns keep their normal keyboard behaviour.
            bool editing = ActiveControl is TextBoxBase ||
                ActiveControl is ComboBox combo && (combo.DroppedDown || combo.DropDownStyle != ComboBoxStyle.DropDownList);
            if (keyData == Keys.Escape && _isFullscreen)
            {
                ToggleFullscreen();
                return true;
            }
            if (keyData == Keys.Enter && ActiveControl == _cbSources && !_cbSources.DroppedDown)
            {
                ConnectSelected();
                _videoBox.Focus();
                return true;
            }
            if (!editing)
            {
                switch (keyData)
                {
                    case Keys.N: ChangeSource(1); return true;
                    case Keys.P: ChangeSource(-1); return true;
                    case Keys.F: ToggleFullscreen(); return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void ChangeSource(int direction)
        {
            _autoConnectPending = false;
            int count = _cbSources.Items.Count;
            if (count == 0) return;
            int current = _connectedAddress == null ? _cbSources.SelectedIndex : _cbSources.Items.IndexOf(_connectedAddress);
            int next = current < 0 ? (direction > 0 ? 0 : count - 1) : (current + direction + count) % count;
            string? address = _cbSources.Items[next] as string;
            _cbSources.SelectedIndex = next;
            if (IsConnected && address == _connectedAddress) return;
            ConnectSelected();
        }

        // --- Connection: Form load, OMT discovery initialization ---
        private async void Form1_Load(object? sender, EventArgs e)
        {
            string version = Application.ProductVersion.Split('+')[0];
            Text = AppTitle;
            _lblVersion.Text = _normalVersionText = $"version {version} | Peter Aellig";
            Theme.StyleTitleBar(this);
            LockWindowSize();
            CenterToScreen();
            ActiveControl = _videoBox;
            label2.Text = AutoStartText();
            _autoConnectPending = Properties.Settings.Default.StartFullscreen;
            // Problems at the start are written into the window: a message box would keep an
            // unattended player waiting for a click.
            try { _discovery = OMTDiscovery.GetInstance(); }
            catch (Exception ex) { AddNotice("OMT not available", ex); }
            try { _ndiDiscovery = new NdiDiscovery(); }
            catch (Exception ex) { AddNotice("NDI not available", ex); }
            RefreshSources();
            _discoveryTimer.Start();
            await ConfigureApiAsync(Properties.Settings.Default.ApiEnabled, Properties.Settings.Default.ApiPort, Properties.Settings.Default.ApiPassword, quiet: true);
        }

        private void AddNotice(string text, Exception ex)
        {
            AppLog.Error(text, ex);
            _notice += "   \u26A0 " + text;
        }

        // OMT first, then NDI, each by name. A source that is connected stays in the list while it is
        // off: before, the selection jumped to another source and "connect" switched over to it.
        private static string[] SortSources(IEnumerable<string> names) => names.Distinct()
            .OrderBy(x => x.StartsWith(NdiPrefix) ? 1 : 0).ThenBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();

        private const string OmtPrefix = "[OMT] ", NdiPrefix = "[NDI] ";

        public string[] KnownSources() => _cbSources.Items.Cast<string>().ToArray();

        private void RefreshSources()
        {
            try
            {
                if (_cbSources.DroppedDown) return;
                var ndi = _ndiDiscovery?.GetSources() ?? Array.Empty<NdiSource>();
                _ndiSources = ndi.GroupBy(x => NdiPrefix + x.Name).ToDictionary(g => g.Key, g => g.First());
                var found = SortSources((_discovery?.GetAddresses() ?? Array.Empty<string>())
                    .Select(x => OmtPrefix + x).Concat(_ndiSources.Keys));
                ShowSources(found);
                _lblStatus.Text = (found.Length == 1 ? "1 source found" : $"{found.Length} sources found") + _notice;
                TryAutoConnect(found);
            }
            catch (Exception ex)
            {
                AppLog.Error("Discovery", ex);
                _lblStatus.Text = "\u26A0 Discovery error: " + ex.Message;
            }
        }

        private void ShowSources(string[] found)
        {
            var addresses = _connectedAddress == null ? found : SortSources(found.Append(_connectedAddress));
            if (_cbSources.Items.Cast<string>().SequenceEqual(addresses)) return;
            _sourcesChangedAt = Environment.TickCount64;
            var selected = _cbSources.SelectedItem as string;
            string typed = _cbSources.Text;
            bool typing = selected == null && typed.StartsWith("omt:", StringComparison.OrdinalIgnoreCase);
            _cbSources.BeginUpdate();
            try
            {
                _cbSources.Items.Clear();
                _cbSources.Items.AddRange(addresses);
                int index = Array.IndexOf(addresses, selected ?? typed);
                if (index < 0 && !typing && addresses.Length > 0) index = 0;
                _cbSources.SelectedIndex = index;
                if (index < 0) _cbSources.Text = typing ? typed : "";
            }
            finally { _cbSources.EndUpdate(); }
        }

        // Automatic start: by name as soon as this source appears. By number only after the list
        // has been quiet for 3 s - sources are found one after the other, and the first one found
        // was taken for "number 1" although it moved down later.
        private void TryAutoConnect(string[] found)
        {
            if (!_autoConnectPending) return;
            string name = Properties.Settings.Default.StartSourceName;
            int index = Math.Max(1, Properties.Settings.Default.SelectedSource) - 1;
            if (name.Length > 0)
            {
                index = Array.IndexOf(found, name);
                if (index < 0) { _lblStatus.Text += "   \u00B7   waiting for " + name; return; }
            }
            else if (index >= found.Length || Environment.TickCount64 - _sourcesChangedAt < 3000)
            {
                _lblStatus.Text += $"   \u00B7   automatic start with number {index + 1}";
                return;
            }
            _autoConnectPending = false;
            _cbSources.SelectedItem = found[index];
            ConnectSelected(quiet: true);
            if (IsConnected && !_isFullscreen) ToggleFullscreen();
        }

        // --- Connection: Connect to selected source ---
        private void ConnectSelected() => ConnectSelected(quiet: _executingApi || _isFullscreen);

        /// <param name="quiet">No message box (automatic start, API, fullscreen).</param>
        private void ConnectSelected(bool quiet)
        {
            string address = _cbSources.SelectedItem as string ?? _cbSources.Text.Trim();
            if (string.IsNullOrWhiteSpace(address) ||
                (_cbSources.SelectedItem == null && !address.StartsWith("omt://", StringComparison.OrdinalIgnoreCase)))
            {
                if (!quiet) MessageBox.Show(this, "Please select a source.", AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                DisconnectCore(preserveFullscreen: true);

                // An NDI source that is off right now: its name is enough, NDI finds it when it is back.
                if (address.StartsWith(NdiPrefix))
                    _ndiReceiver = new NdiReceiver(_ndiSources.GetValueOrDefault(address) ?? new NdiSource(address[NdiPrefix.Length..], ""),
                        Properties.Settings.Default.NdiLowBandwidth);
                else _receiver = new OMTReceive(
                    address.StartsWith(OmtPrefix) ? address[OmtPrefix.Length..] : address,
                    OMTFrameType.Video | OMTFrameType.Audio,
                    OMTPreferredVideoFormat.BGRA, OMTReceiveFlags.None);
                if (_receiver != null)
                    _receiver.SetSuggestedQuality(Properties.Settings.Default.OmtQualityPreference switch
                    {
                        1 => OMTQuality.Low,
                        50 => OMTQuality.Medium,
                        100 => OMTQuality.High,
                        _ => OMTQuality.Default
                    });

                _cts = new CancellationTokenSource();
                var token = _cts.Token;
                var receiver = _receiver;
                _hadSignal = _signalLost = false;
                _connectedAt = Environment.TickCount64;
                Interlocked.Exchange(ref _lastFrameTick, 0);
                var ndiReceiver = _ndiReceiver;
                _rxThread = new Thread(() => { if (ndiReceiver != null) ReceiveNdiLoop(ndiReceiver, token); else ReceiveLoop(receiver!, token); })
                {
                    IsBackground = true,
                    Name = "OMT Receive Thread"
                };
                _rxThread.Start();
                _connectedAddress = address;
                UpdateBandwidth();

                // UI: Update button states after connect
                _btnConnect.Visible = false;
                _btnDisconnect.Visible = true;
                _lblResolution.Text = _lblTimestamp.Text = "-";
                ShowState("\u25CF CONNECTING   " + address);
                KeepDisplayOn(true);
                AppLog.Write("connect " + address);
            }
            catch (Exception ex)
            {
                AppLog.Error("Connect " + address, ex);
                Disconnect();
                ShowState("\u26A0 CONNECT ERROR   " + ex.Message, warning: true);
                if (!quiet) MessageBox.Show(this, "Connect error: " + ex.Message, AppTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // --- Connection: Disconnect from source and cleanup ---
        private void Disconnect() => DisconnectCore(preserveFullscreen: false);

        private void DisconnectCore(bool preserveFullscreen)
        {
            _autoConnectPending = false;
            if (IsConnected) AppLog.Write("disconnect " + _connectedAddress);
            if (_isFullscreen && !preserveFullscreen) ToggleFullscreen();
            try
            {
                _cts?.Cancel();
                // Receive uses a bounded timeout and never waits for the UI thread.
                if (_rxThread is { IsAlive: true }) _rxThread.Join();
            }
            catch (Exception ex) { Debug.WriteLine("Thread stop error: " + ex); }
            finally
            {
                _rxThread = null;
                _cts?.Dispose();
                _cts = null;
            }

            // WICHTIG: Receiver ZUERST stoppen!
            try { _receiver?.Dispose(); }
            catch { }
            finally { _receiver = null; _connectedAddress = null; }
            try { _ndiReceiver?.Dispose(); }
            finally { _ndiReceiver = null; }

            _audio.Close();

            lock (_frameLock) { _pendingLabels = false; }
            _receivedChannels = 0;
            lock (_meterLock) { Array.Clear(_inputPeaks); _meterChannels = 0; }
            _audioMeter.ResetLevels();
            // Video-Image zurücksetzen
            _videoBox.ClearPicture();

            // UI zurücksetzen
            _btnConnect.Visible = true;
            _btnDisconnect.Visible = false;
            ShowState("\u25A0 DISCONNECTED");
            _lblResolution.Text = _lblTimestamp.Text = "-";
            _lblAudiochannels.Text = "";
            ResetBandwidth();
            KeepDisplayOn(false);
        }

        private void ShowState(string text, bool warning = false)
        {
            _lblConnected.Text = text;
            _lblConnected.ForeColor = warning ? Theme.Warning : Theme.Text;
        }

        [DllImport("kernel32.dll")]
        private static extern uint SetThreadExecutionState(uint flags);

        // While a source is connected neither the screen nor the PC goes to sleep.
        private static void KeepDisplayOn(bool on) => SetThreadExecutionState(on ? 0x80000003u : 0x80000000u);

        private void ProcessAudio(OMTMediaFrame frame)
        {
            if (frame.Data == IntPtr.Zero || frame.Channels < 1 || frame.Channels > 32 ||
                frame.SampleRate < 8000 || frame.SampleRate > 192000 || frame.SamplesPerChannel <= 0) return;
            int count = checked(frame.Channels * frame.SamplesPerChannel);
            if (frame.DataLength < checked(count * sizeof(float))) return;
            float[] planar = new float[count];
            Marshal.Copy(frame.Data, planar, 0, count);
            ProcessPlanarAudio(planar, frame.SampleRate, frame.Channels, frame.SamplesPerChannel);
        }

        private void ProcessPlanarAudio(float[] planar, int sampleRate, int channels, int samples)
        {
            _receivedChannels = channels;
            // Meter the original input channels, independent of the listening selection/device.
            lock (_meterLock)
            {
                int count = Math.Min(8, channels);
                if (_meterChannels != count) Array.Clear(_inputPeaks);
                _meterChannels = count;
                for (int channel = 0; channel < count; channel++)
                    for (int sample = 0; sample < samples; sample++)
                    {
                        float value = planar[channel * samples + sample];
                        if (float.IsFinite(value))
                            _inputPeaks[channel] = Math.Max(_inputPeaks[channel], Math.Abs(value));
                    }
            }
            // The selection is taken once per packet, so L and R change together.
            _audio.Write(RouteAudio(planar, channels, samples, _audioSelection), sampleRate);
            Interlocked.Exchange(ref _lastFrameTick, Environment.TickCount64);
        }

        private void AudioSelectionChanged(object? sender, EventArgs e)
        {
            if (_cbAudio.SelectedIndex < 0) return;
            _audioSelection = _cbAudio.SelectedIndex;
        }

        private static float[] RouteAudio(float[] planar, int channels, int samplesPerChannel, int selection)
        {
            if (selection < 0 || selection > 11) throw new ArgumentOutOfRangeException(nameof(selection));
            bool mono = selection >= 4;
            int left = mono ? selection - 4 : selection * 2;
            int right = mono ? left : left + 1;
            var result = new float[checked(samplesPerChannel * 2)];
            for (int i = 0; i < samplesPerChannel; i++)
            {
                // Missing channels are silent. Mono is copied without summing or boosting gain.
                float l = left < channels ? planar[left * samplesPerChannel + i] : 0;
                float r = right < channels ? planar[right * samplesPerChannel + i] : 0;
                result[i * 2] = float.IsFinite(l) ? l : 0;
                result[i * 2 + 1] = float.IsFinite(r) ? r : 0;
            }
            return result;
        }

        // --- Main receive loop: handles audio and video frames ---
        private void ReceiveLoop(OMTReceive receiver, CancellationToken ct)
        {
            var frame = new OMTMediaFrame();
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    // Keep draining audio even if the machine has no audio output device.
                    for (int i = 0; i < 32 && !ct.IsCancellationRequested &&
                        receiver.Receive(OMTFrameType.Audio, 0, ref frame); i++)
                    {
                        try { ProcessAudio(frame); }
                        catch (Exception ex) { AppLog.Error("Audio", ex); }
                    }
                    if (ct.IsCancellationRequested) break;
                    if (receiver.Receive(OMTFrameType.Video, 20, ref frame))
                    {
                        QueueVideoFrame(frame);
                    }
                }
                catch (Exception ex)
                {
                    // Keep trying: the state line shows NO SIGNAL, playback goes on when it works again.
                    AppLog.Error("OMT receive", ex);
                    ct.WaitHandle.WaitOne(500);
                }
            }
        }

        // Pictures go straight into the monitor-paced VideoView (copied there);
        // only the labels are updated by the display timer.
        private void QueueVideoFrame(OMTMediaFrame frame)
        {
            if (frame.Data == IntPtr.Zero || frame.Width <= 0 || frame.Height <= 0) return;
            if (frame.DataLength < (long)Math.Abs(frame.Stride) * frame.Height) return;
            _videoBox.Submit(frame.Data, frame.Width, frame.Height, frame.Stride, frame.FrameRateN, frame.FrameRateD,
                IsInterlaced(frame));
            Interlocked.Exchange(ref _lastFrameTick, Environment.TickCount64);
            lock (_frameLock)
            {
                _pendingLabels = true;
                _pendingResolution = FormatResolution(frame);
                _pendingTimestamp = FormatTimestamp(frame.Timestamp, frame.FrameRateN, frame.FrameRateD);
            }
        }

        private void ReceiveNdiLoop(NdiReceiver receiver, CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    receiver.Capture(QueueVideoFrame, (data, rate, channels, samples) =>
                    {
                        try { ProcessPlanarAudio(data, rate, channels, samples); }
                        catch (Exception ex) { AppLog.Error("Audio", ex); }
                    });
                }
                catch (Exception ex)
                {
                    AppLog.Error("NDI receive", ex);
                    ct.WaitHandle.WaitOne(500);
                }
            }
        }

        // Signal there or not. NDI reports its connections (a source with a still picture may send
        // nothing for a while); OMT: neither picture nor sound for 2 s.
        private void UpdateSignal()
        {
            if (!IsConnected) return;
            long now = Environment.TickCount64, last = Interlocked.Read(ref _lastFrameTick);
            bool recent = last != 0 && now - last < SignalTimeoutMs;
            bool signal = recent || last != 0 && _ndiReceiver?.HasConnection == true;
            if (signal)
            {
                if (_hadSignal && !_signalLost) return;
                AppLog.Write((_signalLost ? "signal back " : "signal ") + _connectedAddress);
                _hadSignal = true;
                _signalLost = false;
                ShowState("\u25CF CONNECTED   " + _connectedAddress);
            }
            else if (!_signalLost && now - Math.Max(last, _connectedAt) >= SignalTimeoutMs)
            {
                AppLog.Write("no signal " + _connectedAddress);
                _signalLost = true;
                _receivedChannels = 0;
                _lblAudiochannels.Text = "";
                ShowState("\u26A0 NO SIGNAL   " + _connectedAddress, warning: true);
            }
        }

        private void DisplayLatestFrame()
        {
            _lblClock.Text = DateTime.Now.ToString("ddd, d MMM yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
            UpdateSignal();
            UpdateBandwidth();
            Span<float> peaks = stackalloc float[8];
            int channels;
            lock (_meterLock)
            {
                _inputPeaks.AsSpan().CopyTo(peaks);
                channels = _meterChannels;
                Array.Clear(_inputPeaks);
            }
            _audioMeter.UpdatePeaks(peaks, channels);
            lock (_frameLock)
            {
                if (_pendingLabels)
                {
                    _pendingLabels = false;
                    _lblResolution.Text = _pendingResolution;
                    _lblTimestamp.Text = _pendingTimestamp;
                }
            }
            if (_receivedChannels > 0)
                _lblAudiochannels.Text = _receivedChannels == 1 ? "1 channel received" : $"{_receivedChannels} channels received";
            string output = _audio.State;
            _lblAudioState.Text = _audio.Failed ? "\u26A0 " + output : "Output: " + (output.Length > 0 ? output : "Windows default");
        }


        // --- Connection: Cleanup on form closing ---
        private async void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            _closingPlayer = true;
            StopUpdateCheck();
            var api = _api;
            _api = null;
            _discoveryTimer.Stop();
            _displayTimer.Stop();
            Disconnect();
            _audio.Dispose();
            _ndiDiscovery?.Dispose();
            _sourceTip.Dispose();
            _discoveryTimer.Dispose();
            _displayTimer.Dispose();
            if (api != null) await StopApiServerAsync(api);
        }

        // --- UI: Exit confirmation dialog ---
        private void ExitWithConfirmation()
        {
            var result = MessageBox.Show(this, "Are you sure you want to exit?", "Confirm Exit",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes) Close();
        }

        // --- Video: Format timestamp for display ---
        private static string FormatTimestamp(long timestamp, int frameRateN, int frameRateD)
        {
            // 1 second = 10,000,000 ticks
            long totalSeconds = timestamp / 10_000_000;
            long remainder = timestamp % 10_000_000;

            // NDI counts from 1970 when the sender sets no timecode: show the time of day.
            int hours = (int)(totalSeconds / 3600 % 24);
            int minutes = (int)((totalSeconds % 3600) / 60);
            int seconds = (int)(totalSeconds % 60);

            double frameRate = frameRateD != 0 ? (double)frameRateN / frameRateD : 25.0; // fallback 25fps
            int frame = (int)(remainder * frameRate / 10_000_000);

            return $"{hours:D2}:{minutes:D2}:{seconds:D2}:{frame:D2}";
        }

        // --- Video: Format resolution and framerate for display ---
        public static bool IsInterlaced(OMTMediaFrame frame) =>
            (frame.Flags & OMTVideoFlags.Interlaced) != 0;

        private static string FormatResolution(OMTMediaFrame frame)
        {
            double fps = frame.FrameRateD != 0 ? (double)frame.FrameRateN / frame.FrameRateD : 0;
            // Interlaced is named by its field rate: 25 frames/s → 1080i50.
            bool interlaced = IsInterlaced(frame);
            if (interlaced) fps *= 2;
            string res = $"{frame.Height}{(interlaced ? "i" : "p")}";
            string fpsStr = fps > 0 ? $"{Math.Round(fps)}" : "?";
            return $"{res}{fpsStr}";
        }

        private void button1_Click(object sender, EventArgs e)
        {
            using Setting settingForm = new Setting();
            settingForm.ShowDialog(this);
        }

        private void HelpClick(object? sender, EventArgs e)
        {
            using var help = new ApiHelpForm(Properties.Settings.Default.ApiPort);
            help.ShowDialog(this);
        }

        private void HeaderPaint(object? sender, PaintEventArgs e)
        {
            using var line = new Pen(Theme.Line);
            e.Graphics.DrawLine(line, 0, _header.Height - 1, _header.Width, _header.Height - 1);
        }

    }
}
