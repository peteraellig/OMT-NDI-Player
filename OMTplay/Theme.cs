using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace OMTplay;

/// <summary>Colours of the fast video player (ui/index.html there). States always carry a sign or word
/// as well, never colour alone.</summary>
public static class Theme
{
    public static readonly Color Background = Color.FromArgb(0x0b, 0x25, 0x47);
    public static readonly Color Panel = Color.FromArgb(0x1b, 0x44, 0x78);
    public static readonly Color Field = Color.FromArgb(0x2a, 0x5a, 0x98);
    public static readonly Color Hover = Color.FromArgb(0x35, 0x67, 0xaa);
    public static readonly Color Line = Color.FromArgb(0x8c, 0xc4, 0xff);
    public static readonly Color Text = Color.White;
    public static readonly Color Dim = Color.FromArgb(0xd2, 0xe4, 0xfa);
    public static readonly Color Warning = Color.FromArgb(0xff, 0xd8, 0x4a);
    public static readonly Color Orange = Color.FromArgb(0xff, 0x95, 0x00);
    public static readonly Color Go = Color.FromArgb(0x3c, 0xcf, 0x5e);
    public static readonly Color GoLine = Color.FromArgb(0xd4, 0xf7, 0xdc);
    public static readonly Color Stop = Color.FromArgb(0xb3, 0x26, 0x1e);
    public static readonly Color StopLine = Color.FromArgb(0xff, 0x9b, 0x94);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    /// <summary>Title bar in the panel colour (Windows 11; Windows 10 ignores it).</summary>
    public static void StyleTitleBar(Form form)
    {
        int caption = ColorTranslator.ToWin32(Panel), text = ColorTranslator.ToWin32(Text);
        _ = DwmSetWindowAttribute(form.Handle, 35, ref caption, 4);   // DWMWA_CAPTION_COLOR
        _ = DwmSetWindowAttribute(form.Handle, 36, ref text, 4);      // DWMWA_TEXT_COLOR
    }

    internal static GraphicsPath Round(RectangleF r, float radius)
    {
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    internal static void RoundBox(Graphics g, Rectangle bounds, float scale, float radius, Color fill, Color line, float lineWidth = 1)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float w = lineWidth * scale;
        using var path = Round(new RectangleF(bounds.X + w / 2, bounds.Y + w / 2, bounds.Width - w - 1, bounds.Height - w - 1), radius * scale);
        using var brush = new SolidBrush(fill);
        using var pen = new Pen(line, w);
        g.FillPath(brush, path);
        g.DrawPath(pen, path);
        g.SmoothingMode = SmoothingMode.Default;
    }

    internal static Color Mix(Color a, Color b, float part) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * part), (int)(a.G + (b.G - a.G) * part), (int)(a.B + (b.B - a.B) * part));
}

/// <summary>Container with border, round corners and a small title in capitals.</summary>
public sealed class Card : Panel
{
    private string _title = "";

    [Category("Appearance"), DefaultValue("")]
    public string Title { get => _title; set { _title = value ?? ""; Invalidate(); } }

    public Card()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Panel;
        ForeColor = Theme.Dim;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Theme.Background);
        float scale = DeviceDpi / 96f;
        Theme.RoundBox(e.Graphics, ClientRectangle, scale, 8, BackColor, Theme.Line);
        if (_title.Length == 0) return;
        using var font = new Font(Font, FontStyle.Bold);
        TextRenderer.DrawText(e.Graphics, _title.ToUpperInvariant(), font,
            new Point((int)(12 * scale), (int)(9 * scale)), ForeColor, TextFormatFlags.NoPadding);
    }
}

/// <summary>Button with round corners; look and hover colour follow BackColor and LineColor.</summary>
public sealed class FlatButton : Button
{
    private bool _hover, _down;
    private Color _line = Theme.Line;

    [Category("Appearance"), DefaultValue(typeof(Color), "140, 196, 255")]
    public Color LineColor { get => _line; set { _line = value; Invalidate(); } }

    public FlatButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = Theme.Field;
        ForeColor = Theme.Text;
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = _down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Color behind = Parent?.BackColor ?? Theme.Background;
        e.Graphics.Clear(behind);
        float scale = DeviceDpi / 96f;
        Color fill = _hover && Enabled ? Theme.Mix(BackColor, Color.White, 0.16f) : BackColor;
        Color line = _hover && Enabled || Focused && ShowFocusCues ? Color.White : _line;
        Color text = ForeColor;
        if (!Enabled) { fill = Theme.Mix(fill, behind, 0.55f); line = Theme.Mix(line, behind, 0.55f); text = Theme.Mix(text, behind, 0.55f); }
        Theme.RoundBox(e.Graphics, ClientRectangle, scale, 6, fill, line, Focused && ShowFocusCues ? 2 : 1);
        var area = ClientRectangle;
        if (_down) area.Offset(0, 1);
        TextRenderer.DrawText(e.Graphics, Text, Font, area, text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }
}

/// <summary>Drop-down in the field colour. WinForms draws the arrow and border in system colours, so both are painted over.</summary>
public sealed class FlatComboBox : ComboBox
{
    public FlatComboBox()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        FlatStyle = FlatStyle.Flat;
        BackColor = Theme.Field;
        ForeColor = Theme.Text;
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); SetItemHeight(); }
    protected override void OnDpiChangedAfterParent(EventArgs e) { base.OnDpiChangedAfterParent(e); SetItemHeight(); }
    protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); if (IsHandleCreated) SetItemHeight(); }
    protected override void OnResize(EventArgs e) { base.OnResize(e); if (IsHandleCreated) CentreEdit(); }
    private void SetItemHeight()
    {
        ItemHeight = Math.Max(Font.Height + 2, 22 * DeviceDpi / 96);
        CentreEdit();
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr window, uint command);
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

    // The text field of an editable box sits at the top of the higher field.
    private void CentreEdit()
    {
        if (DropDownStyle != ComboBoxStyle.DropDown) return;
        IntPtr edit = GetWindow(Handle, 5);   // GW_CHILD
        if (edit == IntPtr.Zero) return;
        int arrow = SystemInformation.GetHorizontalScrollBarArrowWidthForDpi(DeviceDpi) + 2, left = 6 * DeviceDpi / 96;
        SetWindowPos(edit, IntPtr.Zero, left, (Height - Font.Height) / 2, Width - arrow - left - 4, Font.Height, 0x14);   // NOZORDER | NOACTIVATE
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        bool list = (e.State & DrawItemState.ComboBoxEdit) == 0;
        using var brush = new SolidBrush(list && (e.State & DrawItemState.Selected) != 0 ? Theme.Mix(Theme.Hover, Color.White, 0.2f) : BackColor);
        e.Graphics.FillRectangle(brush, e.Bounds);
        if (e.Index < 0) return;
        var area = e.Bounds;
        area.Inflate(-4 * DeviceDpi / 96, 0);
        TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, area, ForeColor,
            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg != 0x000F || !IsHandleCreated) return;   // WM_PAINT
        using var g = Graphics.FromHwnd(Handle);
        float scale = DeviceDpi / 96f;
        int arrow = SystemInformation.GetHorizontalScrollBarArrowWidthForDpi(DeviceDpi) + 2;
        using var fill = new SolidBrush(BackColor);
        g.FillRectangle(fill, Width - arrow, 0, arrow, Height);
        if (DropDownStyle == ComboBoxStyle.DropDown)
        {
            // Windows draws a light frame around the text field: cover everything outside the field.
            int left = 6 * DeviceDpi / 96, top = (Height - Font.Height) / 2;
            g.FillRectangle(fill, 0, 0, Width, top);
            g.FillRectangle(fill, 0, top + Font.Height, Width, Height);
            g.FillRectangle(fill, 0, 0, left, Height);
            g.FillRectangle(fill, Width - arrow - 4, 0, 4, Height);
        }
        using var line = new Pen(Theme.Line, Math.Max(1, (int)scale));
        g.DrawRectangle(line, 0, 0, Width - 1, Height - 1);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(ForeColor, 1.8f * scale);
        float x = Width - arrow / 2f - 2 * scale, y = Height / 2f + 2 * scale, d = 4 * scale;
        g.DrawLines(pen, [new PointF(x - d, y - d), new PointF(x, y), new PointF(x + d, y - d)]);
    }
}

/// <summary>"Format 1080p50": dim caption, bold value.</summary>
public sealed class Chip : Control
{
    private string _caption = "";

    [Category("Appearance"), DefaultValue("")]
    public string Caption { get => _caption; set { _caption = value ?? ""; Invalidate(); } }

    public Chip()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        ForeColor = Theme.Dim;
    }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        int width = TextRenderer.MeasureText(e.Graphics, _caption + " ", Font, Size, flags).Width;
        TextRenderer.DrawText(e.Graphics, _caption, Font, new Rectangle(0, 0, Width, Height), ForeColor, flags);
        using var bold = new Font("Segoe UI Semibold", Font.Size);
        TextRenderer.DrawText(e.Graphics, Text, bold, new Rectangle(width, 0, Math.Max(0, Width - width), Height), Theme.Text, flags | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Text logo of the FastVideo programs (logo_text.png), centred, 34 px high like in the media player.</summary>
public sealed class Wordmark : Control
{
    private readonly Image? _logo;

    public Wordmark()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        using var stream = typeof(Wordmark).Assembly.GetManifestResourceStream("logo_text.png");
        if (stream == null) return;
        using var source = new Bitmap(stream);
        _logo = new Bitmap(source);      // a copy does not need the stream any more
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (_logo == null) return;
        float height = Math.Min(Height, 34 * DeviceDpi / 96f), width = height * _logo.Width / _logo.Height;
        if (width > Width) { height *= Width / width; width = Width; }
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        e.Graphics.DrawImage(_logo, (Width - width) / 2, (Height - height) / 2, width, height);
    }

    protected override void Dispose(bool disposing) { if (disposing) _logo?.Dispose(); base.Dispose(disposing); }
}
