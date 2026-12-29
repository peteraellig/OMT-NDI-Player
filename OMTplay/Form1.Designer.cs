namespace OMTplay
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            _header = new Panel();
            _lblResolution = new Chip();
            lblbwidth = new Chip();
            _lblTimestamp = new Chip();
            label3 = new Wordmark();
            _btnHelp = new FlatButton();
            button1 = new FlatButton();
            _btnExit = new FlatButton();
            _lblVersion = new Label();
            _lblClock = new Label();
            _cardSource = new Card();
            _lblStatus = new Label();
            _cbSources = new FlatComboBox();
            _btnRefresh = new FlatButton();
            _lblConnected = new Label();
            _btnConnect = new FlatButton();
            _btnDisconnect = new FlatButton();
            _cardAudio = new Card();
            _lblAudiochannels = new Label();
            _cbAudio = new FlatComboBox();
            _lblAudioState = new Label();
            _cardOutput = new Card();
            _btnFullscreen = new FlatButton();
            label2 = new Label();
            _audioMeter = new AudioLevelMeter();
            _videoBox = new VideoView();
            linkLabel1 = new LinkLabel();
            help = new Label();
            linklabel2 = new LinkLabel();
            _header.SuspendLayout();
            _cardSource.SuspendLayout();
            _cardAudio.SuspendLayout();
            _cardOutput.SuspendLayout();
            SuspendLayout();
            // 
            // _header
            // 
            _header.Controls.Add(_lblResolution);
            _header.Controls.Add(lblbwidth);
            _header.Controls.Add(_lblTimestamp);
            _header.Controls.Add(label3);
            _header.Controls.Add(_btnHelp);
            _header.Controls.Add(button1);
            _header.Controls.Add(_btnExit);
            _header.Controls.Add(_lblVersion);
            _header.Controls.Add(_lblClock);
            _header.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _header.BackColor = Color.FromArgb(27, 68, 120);
            _header.Location = new Point(0, 0);
            _header.Name = "_header";
            _header.Size = new Size(1196, 58);
            _header.Paint += HeaderPaint;
            // 
            // _lblResolution
            // 
            _lblResolution.Caption = "Format";
            _lblResolution.Text = "-";
            _lblResolution.Font = new Font("Segoe UI", 9.75F);
            _lblResolution.Location = new Point(14, 17);
            _lblResolution.Name = "_lblResolution";
            _lblResolution.Size = new Size(122, 24);
            // 
            // lblbwidth
            // 
            lblbwidth.Caption = "Rate";
            lblbwidth.Text = "-";
            lblbwidth.Font = new Font("Segoe UI", 9.75F);
            lblbwidth.Location = new Point(142, 17);
            lblbwidth.Name = "lblbwidth";
            lblbwidth.Size = new Size(134, 24);
            // 
            // _lblTimestamp
            // 
            _lblTimestamp.Caption = "Time";
            _lblTimestamp.Text = "-";
            _lblTimestamp.Font = new Font("Segoe UI", 9.75F);
            _lblTimestamp.Location = new Point(282, 17);
            _lblTimestamp.Name = "_lblTimestamp";
            _lblTimestamp.Size = new Size(140, 24);
            // 
            // label3
            // 
            label3.Anchor = AnchorStyles.Top;
            label3.Text = "FastVideo OMT Player";
            label3.Location = new Point(458, 6);
            label3.Name = "label3";
            label3.Size = new Size(280, 46);
            // 
            // _btnHelp
            // 
            _btnHelp.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnHelp.Text = "? Help";
            _btnHelp.TabIndex = 6;
            _btnHelp.Font = new Font("Segoe UI Semibold", 9.75F);
            _btnHelp.Location = new Point(776, 14);
            _btnHelp.Name = "_btnHelp";
            _btnHelp.Size = new Size(70, 30);
            _btnHelp.Click += HelpClick;
            // 
            // button1
            // 
            button1.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            button1.Text = "Settings";
            button1.TabIndex = 7;
            button1.Font = new Font("Segoe UI Semibold", 9.75F);
            button1.Location = new Point(854, 14);
            button1.Name = "button1";
            button1.Size = new Size(84, 30);
            button1.Click += button1_Click;
            // 
            // _btnExit
            // 
            _btnExit.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnExit.Text = "Exit";
            _btnExit.TabIndex = 8;
            _btnExit.Font = new Font("Segoe UI Semibold", 9.75F);
            _btnExit.Location = new Point(946, 14);
            _btnExit.Name = "_btnExit";
            _btnExit.Size = new Size(60, 30);
            // 
            // _lblVersion
            // 
            _lblVersion.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _lblVersion.ForeColor = Color.FromArgb(210, 228, 250);
            _lblVersion.Font = new Font("Segoe UI", 9F);
            _lblVersion.Text = "version";
            _lblVersion.TextAlign = ContentAlignment.MiddleRight;
            _lblVersion.Location = new Point(1012, 9);
            _lblVersion.Name = "_lblVersion";
            _lblVersion.Size = new Size(174, 18);
            // 
            // _lblClock
            // 
            _lblClock.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _lblClock.ForeColor = Color.White;
            _lblClock.Font = new Font("Segoe UI", 9.75F);
            _lblClock.Text = "clock";
            _lblClock.TextAlign = ContentAlignment.MiddleRight;
            _lblClock.Location = new Point(1012, 27);
            _lblClock.Name = "_lblClock";
            _lblClock.Size = new Size(174, 22);
            // 
            // _cardSource
            // 
            _cardSource.Controls.Add(_lblStatus);
            _cardSource.Controls.Add(_cbSources);
            _cardSource.Controls.Add(_btnRefresh);
            _cardSource.Controls.Add(_lblConnected);
            _cardSource.Controls.Add(_btnConnect);
            _cardSource.Controls.Add(_btnDisconnect);
            _cardSource.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _cardSource.Title = "Source";
            _cardSource.Location = new Point(8, 66);
            _cardSource.Name = "_cardSource";
            _cardSource.Size = new Size(640, 104);
            // 
            // _lblStatus
            // 
            _lblStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _lblStatus.ForeColor = Color.White;
            _lblStatus.AutoEllipsis = true;
            _lblStatus.Text = "searching sources...";
            _lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            _lblStatus.Location = new Point(84, 6);
            _lblStatus.Name = "_lblStatus";
            _lblStatus.Size = new Size(544, 22);
            // 
            // _cbSources
            // 
            _cbSources.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _cbSources.AccessibleName = "Source";
            _cbSources.Font = new Font("Segoe UI", 9.75F);
            _cbSources.DropDownWidth = 600;
            _cbSources.FormattingEnabled = true;
            _cbSources.Text = "select source";
            _cbSources.TabIndex = 0;
            _cbSources.Location = new Point(12, 33);
            _cbSources.Name = "_cbSources";
            _cbSources.Size = new Size(386, 28);
            // 
            // _btnRefresh
            // 
            _btnRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnRefresh.Text = "Refresh";
            _btnRefresh.TabIndex = 1;
            _btnRefresh.Font = new Font("Segoe UI", 9.75F);
            _btnRefresh.Location = new Point(406, 32);
            _btnRefresh.Name = "_btnRefresh";
            _btnRefresh.Size = new Size(84, 30);
            // 
            // _lblConnected
            // 
            _lblConnected.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _lblConnected.ForeColor = Color.White;
            _lblConnected.AutoEllipsis = true;
            _lblConnected.Font = new Font("Segoe UI Semibold", 9.75F);
            _lblConnected.Text = "\u25A0 DISCONNECTED";
            _lblConnected.TextAlign = ContentAlignment.MiddleLeft;
            _lblConnected.Location = new Point(12, 70);
            _lblConnected.Name = "_lblConnected";
            _lblConnected.Size = new Size(478, 24);
            // 
            // _btnConnect
            // 
            _btnConnect.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnConnect.BackColor = Color.FromArgb(60, 207, 94);
            _btnConnect.LineColor = Color.FromArgb(212, 247, 220);
            _btnConnect.ForeColor = Color.FromArgb(11, 37, 71);
            _btnConnect.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            _btnConnect.Text = "\u25B6 Connect";
            _btnConnect.TabIndex = 2;
            _btnConnect.Location = new Point(500, 32);
            _btnConnect.Name = "_btnConnect";
            _btnConnect.Size = new Size(128, 62);
            // 
            // _btnDisconnect
            // 
            _btnDisconnect.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnDisconnect.BackColor = Color.FromArgb(179, 38, 30);
            _btnDisconnect.LineColor = Color.FromArgb(255, 155, 148);
            _btnDisconnect.ForeColor = Color.White;
            _btnDisconnect.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            _btnDisconnect.Text = "\u25A0 Disconnect";
            _btnDisconnect.TabIndex = 3;
            _btnDisconnect.Visible = false;
            _btnDisconnect.Location = new Point(500, 32);
            _btnDisconnect.Name = "_btnDisconnect";
            _btnDisconnect.Size = new Size(128, 62);
            // 
            // _cardAudio
            // 
            _cardAudio.Controls.Add(_lblAudiochannels);
            _cardAudio.Controls.Add(_cbAudio);
            _cardAudio.Controls.Add(_lblAudioState);
            _cardAudio.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _cardAudio.Title = "Audio";
            _cardAudio.Location = new Point(656, 66);
            _cardAudio.Name = "_cardAudio";
            _cardAudio.Size = new Size(300, 104);
            // 
            // _lblAudiochannels
            // 
            _lblAudiochannels.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _lblAudiochannels.ForeColor = Color.White;
            _lblAudiochannels.Text = "";
            _lblAudiochannels.TextAlign = ContentAlignment.MiddleRight;
            _lblAudiochannels.Location = new Point(84, 6);
            _lblAudiochannels.Name = "_lblAudiochannels";
            _lblAudiochannels.Size = new Size(204, 22);
            // 
            // _cbAudio
            // 
            _cbAudio.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _cbAudio.AccessibleName = "Audio channel selection";
            _cbAudio.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbAudio.Font = new Font("Segoe UI", 9.75F);
            _cbAudio.TabIndex = 4;
            _cbAudio.Items.AddRange(new object[] { "Stereo 1/2", "Stereo 3/4", "Stereo 5/6", "Stereo 7/8", "Mono 1 → L+R", "Mono 2 → L+R", "Mono 3 → L+R", "Mono 4 → L+R", "Mono 5 → L+R", "Mono 6 → L+R", "Mono 7 → L+R", "Mono 8 → L+R" });
            _cbAudio.SelectedIndexChanged += AudioSelectionChanged;
            _cbAudio.Location = new Point(12, 33);
            _cbAudio.Name = "_cbAudio";
            _cbAudio.Size = new Size(276, 28);
            // 
            // _lblAudioState
            // 
            _lblAudioState.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _lblAudioState.ForeColor = Color.FromArgb(210, 228, 250);
            _lblAudioState.AutoEllipsis = true;
            _lblAudioState.Text = "Output: Windows default";
            _lblAudioState.TextAlign = ContentAlignment.MiddleLeft;
            _lblAudioState.Location = new Point(12, 70);
            _lblAudioState.Name = "_lblAudioState";
            _lblAudioState.Size = new Size(276, 24);
            // 
            // _cardOutput
            // 
            _cardOutput.Controls.Add(_btnFullscreen);
            _cardOutput.Controls.Add(label2);
            _cardOutput.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _cardOutput.Location = new Point(964, 66);
            _cardOutput.Name = "_cardOutput";
            _cardOutput.Size = new Size(224, 104);
            // 
            // _btnFullscreen
            // 
            _btnFullscreen.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnFullscreen.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            _btnFullscreen.Text = "Fullscreen";
            _btnFullscreen.TabIndex = 5;
            _btnFullscreen.Location = new Point(12, 12);
            _btnFullscreen.Name = "_btnFullscreen";
            _btnFullscreen.Size = new Size(200, 50);
            // 
            // label2
            // 
            label2.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            label2.ForeColor = Color.FromArgb(210, 228, 250);
            label2.Text = "Automatic start: off";
            label2.TextAlign = ContentAlignment.MiddleCenter;
            label2.Location = new Point(12, 70);
            label2.Name = "label2";
            label2.Size = new Size(200, 24);
            // 
            // _audioMeter
            // 
            _audioMeter.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            _audioMeter.AccessibleName = "Input audio channels 1 to 8, dBFS";
            _audioMeter.BackColor = Color.FromArgb(42, 90, 152);
            _audioMeter.ForeColor = Color.FromArgb(210, 228, 250);
            _audioMeter.LowLevelColor = Color.FromArgb(50, 205, 50);
            _audioMeter.WarningColor = Color.FromArgb(255, 216, 74);
            _audioMeter.HighLevelColor = Color.FromArgb(255, 59, 48);
            _audioMeter.PeakHoldMilliseconds = 1500;
            _audioMeter.Location = new Point(8, 178);
            _audioMeter.Name = "_audioMeter";
            _audioMeter.Size = new Size(152, 574);
            // 
            // _videoBox
            // 
            _videoBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _videoBox.TabStop = false;
            _videoBox.Location = new Point(168, 178);
            _videoBox.Name = "_videoBox";
            _videoBox.Size = new Size(1020, 574);
            // 
            // linkLabel1
            // 
            linkLabel1.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            linkLabel1.BackColor = Color.FromArgb(11, 37, 71);
            linkLabel1.ForeColor = Color.FromArgb(210, 228, 250);
            linkLabel1.LinkColor = Color.White;
            linkLabel1.ActiveLinkColor = Color.White;
            linkLabel1.VisitedLinkColor = Color.White;
            linkLabel1.Font = new Font("Segoe UI", 8.25F);
            linkLabel1.UseCompatibleTextRendering = true;
            linkLabel1.LinkArea = new LinkArea(29, 11);
            linkLabel1.Text = "Open Media Transport (OMT) · MIT License";
            linkLabel1.TextAlign = ContentAlignment.MiddleLeft;
            linkLabel1.TabIndex = 9;
            linkLabel1.Location = new Point(8, 757);
            linkLabel1.Name = "linkLabel1";
            linkLabel1.Size = new Size(300, 22);
            linkLabel1.LinkClicked += linkLabel1_LinkClicked;
            // 
            // help
            // 
            help.Anchor = AnchorStyles.Bottom;
            help.ForeColor = Color.FromArgb(210, 228, 250);
            help.Font = new Font("Segoe UI", 8.25F);
            help.Text = "N next source   ·   P previous source   ·   F or double-click fullscreen   ·   Esc window";
            help.TextAlign = ContentAlignment.MiddleCenter;
            help.Location = new Point(312, 757);
            help.Name = "help";
            help.Size = new Size(500, 22);
            // 
            // linklabel2
            // 
            linklabel2.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            linklabel2.BackColor = Color.FromArgb(11, 37, 71);
            linklabel2.ForeColor = Color.FromArgb(210, 228, 250);
            linklabel2.LinkColor = Color.White;
            linklabel2.ActiveLinkColor = Color.White;
            linklabel2.VisitedLinkColor = Color.White;
            linklabel2.Font = new Font("Segoe UI", 8.25F);
            linklabel2.UseCompatibleTextRendering = true;
            linklabel2.LinkArea = new LinkArea(48, 18);
            linklabel2.Text = "NDI® is a registered trademark of Vizrt NDI AB · https://ndi.video/";
            linklabel2.TextAlign = ContentAlignment.MiddleRight;
            linklabel2.TabIndex = 10;
            linklabel2.Location = new Point(816, 757);
            linklabel2.Name = "linklabel2";
            linklabel2.Size = new Size(372, 22);
            linklabel2.LinkClicked += linklabel2_LinkClicked;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(11, 37, 71);
            ClientSize = new Size(1196, 784);
            Controls.Add(_header);
            Controls.Add(_cardSource);
            Controls.Add(_cardAudio);
            Controls.Add(_cardOutput);
            Controls.Add(_audioMeter);
            Controls.Add(_videoBox);
            Controls.Add(linkLabel1);
            Controls.Add(help);
            Controls.Add(linklabel2);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            Icon = (Icon)resources.GetObject("$this.Icon");
            MaximizeBox = false;
            Name = "Form1";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "FastVideo OMT Player";
            Load += Form1_Load;
            _header.ResumeLayout(false);
            _cardSource.ResumeLayout(false);
            _cardAudio.ResumeLayout(false);
            _cardOutput.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private Panel _header;
        private Chip _lblResolution;
        private Chip lblbwidth;
        private Chip _lblTimestamp;
        private Wordmark label3;
        private FlatButton _btnHelp;
        private FlatButton button1;
        private FlatButton _btnExit;
        private Label _lblVersion;
        private Label _lblClock;
        private Card _cardSource;
        private Label _lblStatus;
        private FlatComboBox _cbSources;
        private FlatButton _btnRefresh;
        private Label _lblConnected;
        private FlatButton _btnConnect;
        private FlatButton _btnDisconnect;
        private Card _cardAudio;
        private Label _lblAudiochannels;
        private FlatComboBox _cbAudio;
        private Label _lblAudioState;
        private Card _cardOutput;
        private FlatButton _btnFullscreen;
        private Label label2;
        private AudioLevelMeter _audioMeter;
        private VideoView _videoBox;
        private LinkLabel linkLabel1;
        private Label help;
        private LinkLabel linklabel2;
    }
}
