// SPDX-License-Identifier: GPL-3.0-or-later
using System.Diagnostics;
using System.Drawing.Drawing2D;
using AutoAudioSwitch.App.Audio;
using AutoAudioSwitch.Core;

namespace AutoAudioSwitch.App.Ui;

/// <summary>
/// The prompt shown on the primary screen (top-right by default) when a game closes. It never takes focus: keyboard
/// input stays with the active window and the buttons are clicked with the mouse.
/// </summary>
internal sealed class PromptForm : Form
{
    private const int WsExTopmost = 0x00000008;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExNoActivate = 0x08000000;
    private const int WmMouseActivate = 0x0021;
    private const int MaNoActivate = 3;

    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 100 };
    private readonly Theme _theme;
    private readonly Action<string?> _answered;
    private readonly Font _titleFont;
    private readonly Font _subtitleFont;
    private readonly Font _smallFont;
    private readonly Font _iconFont;
    private readonly Stopwatch _clock = new();
    private readonly double _totalSeconds;
    private readonly float _scale;
    private readonly Rectangle _headerRect;
    private readonly Rectangle _barRect;
    private readonly Rectangle _countdownRect;
    private double _remainingSeconds;
    private bool _done;
    private string _position;

    /// <param name="theme">Colours and fonts.</param>
    /// <param name="choices">Devices to offer; the first is the one that was active before the game.</param>
    /// <param name="timeoutSeconds">How long to wait before the device is left unchanged.</param>
    /// <param name="position">Screen position, see <see cref="PromptPositions"/>.</param>
    /// <param name="answered">Id of the chosen device; null for "stay on headphones" or timeout.</param>
    public PromptForm(Theme theme, IReadOnlyList<AudioDevice> choices, int timeoutSeconds, string? position, Action<string?> answered)
    {
        _theme = theme;
        _answered = answered;
        _position = PromptPositions.Normalize(position);
        _totalSeconds = Math.Max(5, timeoutSeconds);
        _remainingSeconds = _totalSeconds;

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        BackColor = theme.Background;
        ForeColor = theme.Text;
        _subtitleFont = theme.UiFont(9f);
        Font = _subtitleFont; // owned by this form, disposed in Dispose
        _titleFont = theme.UiFont(10f, FontStyle.Bold);
        _smallFont = theme.UiFont(8f);
        _iconFont = theme.IconFont(13f);

        _scale = DeviceDpi / 96f;
        int width = S(300);
        int padding = S(12);
        int inner = width - 2 * padding;
        int y = padding;

        _headerRect = new Rectangle(padding, y, inner, S(36));
        y += S(36) + S(10);

        bool first = true;
        foreach (AudioDevice device in choices)
        {
            string id = device.Id;
            var button = new FluentButton(theme, device.Name, GlyphFor(device.Name), first ? ButtonStyle.Primary : ButtonStyle.Secondary)
            {
                Bounds = new Rectangle(padding, y, inner, S(32)),
            };
            button.Click += (_, _) => Finish(id);
            Controls.Add(button);
            y += S(32) + S(6);
            first = false;
        }

        var stay = new FluentButton(theme, Strings.PromptStay, null, ButtonStyle.Subtle)
        {
            Bounds = new Rectangle(padding, y, inner, S(32)),
        };
        stay.Click += (_, _) => Finish(null);
        Controls.Add(stay);
        y += S(32) + S(10);

        _barRect = new Rectangle(padding, y, inner, S(4));
        y += S(4) + S(6);
        // The countdown sentence can be longer than one line in some languages: give it two lines then.
        int textWidth = TextRenderer.MeasureText(Strings.PromptCountdown(999), _smallFont, new Size(int.MaxValue, 0),
            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
        int countdownHeight = textWidth > inner ? S(28) : S(15);
        _countdownRect = new Rectangle(padding, y, inner, countdownHeight);
        y += countdownHeight + padding;

        ClientSize = new Size(width, y);

        ApplyPosition();

        _timer.Tick += (_, _) => Tick();
    }

    /// <summary>Moves the prompt to another screen position at once (the setting changed while it is open).</summary>
    public void SetPosition(string? position)
    {
        string normalized = PromptPositions.Normalize(position);
        if (normalized == _position)
        {
            return;
        }

        _position = normalized;
        ApplyPosition();
    }

    private void ApplyPosition()
    {
        // Without any screen (disconnected session) fall back to the system working area.
        Screen? screen = Screen.PrimaryScreen ?? Screen.AllScreens.FirstOrDefault();
        Rectangle area = screen?.WorkingArea ?? SystemInformation.WorkingArea;
        Location = PromptPositions.Place(area, Size, S(16), _position);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= WsExTopmost | WsExToolWindow | WsExNoActivate;
            return cp;
        }
    }

    /// <summary>Closes the prompt without reporting an answer.</summary>
    public void Dismiss()
    {
        _done = true;
        _timer.Stop();
        Close();
    }

    /// <summary>Freezes the countdown at a fraction of the timeout; used for offscreen rendering.</summary>
    public void SetRemainingFraction(double fraction)
    {
        _remainingSeconds = Math.Clamp(fraction, 0, 1) * _totalSeconds;
        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.RoundCorners(Handle);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);

        // Closed by something other than Finish or Dismiss (for example WM_CLOSE): report "no answer".
        if (!_done)
        {
            _done = true;
            _timer.Stop();
            _answered(null);
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _clock.Restart();
        _timer.Start();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmMouseActivate)
        {
            m.Result = (IntPtr)MaNoActivate;
            return;
        }

        base.WndProc(ref m);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Border that follows the rounded window corners.
        using (GraphicsPath outline = FluentRenderer.RoundedRect(new RectangleF(0.5f, 0.5f, ClientSize.Width - 1, ClientSize.Height - 1), S(8)))
        using (var pen = new Pen(_theme.Border, 1f))
        {
            g.DrawPath(pen, outline);
        }

        // Header: icon, title, subtitle.
        var iconBox = new Rectangle(_headerRect.Left, _headerRect.Top, S(32), _headerRect.Height);
        TextRenderer.DrawText(g, Glyphs.Headphones, _iconFont, iconBox, _theme.Accent,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

        const TextFormatFlags left = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
                                     TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
        int textX = iconBox.Right + S(4);
        int textWidth = _headerRect.Right - textX;
        TextRenderer.DrawText(g, Strings.PromptTitle, _titleFont,
            new Rectangle(textX, _headerRect.Top, textWidth, S(20)), _theme.Text, left);
        TextRenderer.DrawText(g, Strings.PromptSubtitle, _subtitleFont,
            new Rectangle(textX, _headerRect.Top + S(20), textWidth, S(16)), _theme.TextSecondary, left);

        // Countdown bar and text.
        using (GraphicsPath track = FluentRenderer.RoundedRect(_barRect, _barRect.Height / 2f))
        using (var trackBrush = new SolidBrush(_theme.Track))
        {
            g.FillPath(trackBrush, track);
        }

        float fraction = (float)(_remainingSeconds / _totalSeconds);
        int fill = (int)Math.Round(_barRect.Width * fraction);
        if (fill > 0)
        {
            var fillRect = new RectangleF(_barRect.X, _barRect.Y, Math.Max(fill, _barRect.Height), _barRect.Height);
            using GraphicsPath bar = FluentRenderer.RoundedRect(fillRect, _barRect.Height / 2f);
            using var barBrush = new SolidBrush(_theme.Accent);
            g.FillPath(barBrush, bar);
        }

        int seconds = (int)Math.Ceiling(_remainingSeconds);
        TextRenderer.DrawText(g, Strings.PromptCountdown(seconds), _smallFont, _countdownRect, _theme.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            _titleFont.Dispose();
            _subtitleFont.Dispose();
            _smallFont.Dispose();
            _iconFont.Dispose();
        }

        base.Dispose(disposing);
    }

    private int S(int value) => (int)Math.Round(value * _scale);

    private static string GlyphFor(string name) =>
        new[] { "kulakl", "headphone", "headset", "earphone" }.Any(h => name.Contains(h, StringComparison.OrdinalIgnoreCase))
            ? Glyphs.Headphones
            : Glyphs.Speaker;

    private void Tick()
    {
        _remainingSeconds = _totalSeconds - _clock.Elapsed.TotalSeconds;
        if (_remainingSeconds <= 0)
        {
            Finish(null);
            return;
        }

        Invalidate(new Rectangle(0, _barRect.Top - S(2), ClientSize.Width, ClientSize.Height - _barRect.Top + S(2)));
    }

    private void Finish(string? deviceId)
    {
        if (_done)
        {
            return;
        }

        _done = true;
        _timer.Stop();
        Close();
        _answered(deviceId);
    }
}

internal enum ButtonStyle
{
    Primary,
    Secondary,
    Subtle,
}

/// <summary>Rounded flat button that never takes focus.</summary>
internal sealed class FluentButton : Control
{
    private readonly Theme _theme;
    private readonly string? _glyph;
    private readonly ButtonStyle _style;
    private readonly Font _font;
    private bool _hover;
    private bool _pressed;

    public FluentButton(Theme theme, string text, string? glyph, ButtonStyle style)
    {
        _theme = theme;
        _glyph = glyph;
        _style = style;
        Text = text;
        _font = theme.UiFont(9f); // owned by this button, disposed in Dispose
        Font = _font;
        Cursor = Cursors.Hand;
        TabStop = false;
        SetStyle(ControlStyles.Selectable, false);
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = theme.Background;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _font.Dispose();
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        _pressed = true;
        Invalidate();
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(_theme.Background);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float scale = DeviceDpi / 96f;

        Color fill;
        Color text;
        switch (_style)
        {
            case ButtonStyle.Primary:
                fill = _pressed ? Shade(_theme.Accent, 0.85) : _hover ? Shade(_theme.Accent, 0.92) : _theme.Accent;
                text = _theme.AccentText;
                break;
            case ButtonStyle.Secondary:
                fill = _hover ? _theme.ControlHover : _theme.Control;
                text = _theme.Text;
                break;
            default:
                fill = _hover ? _theme.Control : _theme.Background;
                text = _theme.TextSecondary;
                break;
        }

        using (GraphicsPath path = FluentRenderer.RoundedRect(new RectangleF(0, 0, Width, Height), 6 * scale))
        using (var brush = new SolidBrush(fill))
        {
            g.FillPath(brush, path);
        }

        if (_glyph is not null)
        {
            using Font icons = _theme.IconFont(10f);
            TextRenderer.DrawText(g, _glyph, icons, new Rectangle((int)(8 * scale), 0, (int)(24 * scale), Height), text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, Text, Font, new Rectangle((int)(36 * scale), 0, Width - (int)(46 * scale), Height), text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
        else
        {
            TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }

    private static Color Shade(Color c, double factor) =>
        Color.FromArgb(c.A, (int)(c.R * factor), (int)(c.G * factor), (int)(c.B * factor));
}
