// SPDX-License-Identifier: GPL-3.0-or-later
using System.Drawing.Drawing2D;

namespace AutoAudioSwitch.App.Ui;

/// <summary>Kind of mark a menu item shows at its right edge while it is checked.</summary>
internal enum MarkKind
{
    None,
    Check,
    Radio,
}

/// <summary>Segoe Fluent Icons code points used by the menu.</summary>
internal static class Glyphs
{
    public const string Headphones = "";
    public const string Speaker = "";
    public const string Pause = "";
    public const string Game = "";
    public const string Settings = "";
    public const string Help = "\uE897";
    public const string Power = "";
    public const string Check = "";
    public const string Chevron = "";
    public const string Add = "";
}

/// <summary>Menu item with an optional icon and a check or radio mark; painted by <see cref="FluentRenderer"/>.</summary>
internal sealed class FluentItem : ToolStripMenuItem
{
    public FluentItem(string text, Theme theme, int dpi, string? glyph = null, MarkKind mark = MarkKind.None)
        : base(text)
    {
        Glyph = glyph;
        Mark = mark;
        Font = theme.MenuFont; // shared and owned by the theme
        AutoSize = true;
        _dpi = dpi;
    }

    private readonly int _dpi;

    public override Size GetPreferredSize(Size constrainingSize)
    {
        int textWidth = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;
        return new Size(
            FluentRenderer.TextX(HasIcon, _dpi) + textWidth + Theme.Scale(44, _dpi),
            Theme.Scale(36, _dpi));
    }

    public string? Glyph { get; }

    /// <summary>Small picture shown in place of the glyph (the icon style preview); owned and disposed by the item.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Image? PreviewImage { get; init; }

    public bool HasIcon => Glyph is not null || PreviewImage is not null;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            PreviewImage?.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>Paints the hover highlight without the mouse; only offscreen rendering sets it.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool PreviewHover { get; set; }

    public MarkKind Mark { get; }
}

/// <summary>Non-clickable top entry: current device in semibold and a status line below it.</summary>
internal sealed class HeaderItem : ToolStripMenuItem
{
    private readonly string _title;
    private readonly string _subtitle;
    private readonly int _dpi;

    public HeaderItem(string title, string subtitle, int dpi)
        : base(title)
    {
        _title = title;
        _subtitle = subtitle;
        _dpi = dpi;
        AutoSize = true;
        Enabled = false; // never highlighted and never clickable
    }

    public override Size GetPreferredSize(Size constrainingSize)
    {
        Theme theme = ThemeOf();
        using Font titleFont = theme.UiFont(10.5f, FontStyle.Bold);
        using Font subFont = theme.UiFont(9f);
        int width = Math.Max(
            TextRenderer.MeasureText(_title, titleFont).Width,
            TextRenderer.MeasureText(_subtitle, subFont).Width);
        return new Size(width + Theme.Scale(40, _dpi), Theme.Scale(62, _dpi));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Theme theme = ThemeOf();
        Graphics g = e.Graphics;
        int left = Theme.Scale(16, _dpi);
        int width = Width - left - Theme.Scale(16, _dpi);
        const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
                                      TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;

        using Font titleFont = theme.UiFont(10.5f, FontStyle.Bold);
        using Font subFont = theme.UiFont(9f);
        TextRenderer.DrawText(g, _title, titleFont,
            new Rectangle(left, Theme.Scale(10, _dpi), width, Theme.Scale(24, _dpi)), theme.Text, flags);
        TextRenderer.DrawText(g, _subtitle, subFont,
            new Rectangle(left, Theme.Scale(34, _dpi), width, Theme.Scale(20, _dpi)), theme.TextSecondary, flags);
    }

    private Theme ThemeOf() => (Owner?.Renderer as FluentRenderer)?.Theme ?? Theme.Current();
}

/// <summary>Windows 11 style renderer: flat surface, rounded border, inset rounded hover, accent marks.</summary>
internal sealed class FluentRenderer : ToolStripProfessionalRenderer
{
    public FluentRenderer(Theme theme)
    {
        Theme = theme;
        RoundedEdges = false;
    }

    public Theme Theme { get; }

    /// <summary>Left edge of the item text; leaves room for an icon when there is one.</summary>
    public static int TextX(bool hasGlyph, int dpi) => Theme.Scale(hasGlyph ? 46 : 16, dpi);

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using var brush = new SolidBrush(Theme.Background);
        e.Graphics.FillRectangle(brush, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int dpi = e.ToolStrip.DeviceDpi;
        var rect = new RectangleF(0.5f, 0.5f, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        using GraphicsPath path = RoundedRect(rect, Theme.Scale(8, dpi));
        using var pen = new Pen(Theme.Border, 1f);
        g.DrawPath(pen, path);
    }

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
    {
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        int dpi = e.ToolStrip?.DeviceDpi ?? 96;
        int inset = Theme.Scale(12, dpi);
        int y = e.Item.Height / 2;
        using var pen = new Pen(Theme.Separator, 1f);
        e.Graphics.DrawLine(pen, inset, y, e.Item.Width - inset, y);
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (e.Item is not FluentItem item)
        {
            return;
        }

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int dpi = item.Owner?.DeviceDpi ?? 96;
        var bounds = new Rectangle(Point.Empty, item.Size);

        if (item.Enabled && (item.Selected || item.Pressed || item.PreviewHover))
        {
            var hover = new RectangleF(
                Theme.Scale(4, dpi), Theme.Scale(1, dpi),
                bounds.Width - 2 * Theme.Scale(4, dpi), bounds.Height - 2 * Theme.Scale(1, dpi));
            using GraphicsPath path = RoundedRect(hover, Theme.Scale(4, dpi));
            using var brush = new SolidBrush(Theme.Hover);
            g.FillPath(brush, path);
        }

        Color glyphColor = !item.Enabled ? Theme.TextDisabled : Theme.Text;
        using Font icons = Theme.IconFont(11f);

        if (item.Glyph is not null)
        {
            DrawGlyph(g, item.Glyph, icons, glyphColor, new Rectangle(Theme.Scale(14, dpi), 0, Theme.Scale(24, dpi), bounds.Height));
        }

        if (item.PreviewImage is not null)
        {
            int side = Theme.Scale(20, dpi);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(item.PreviewImage, Theme.Scale(14, dpi) + (Theme.Scale(24, dpi) - side) / 2, (bounds.Height - side) / 2, side, side);
        }

        int rightBox = Theme.Scale(30, dpi);
        var markRect = new Rectangle(bounds.Width - rightBox - Theme.Scale(8, dpi), 0, rightBox, bounds.Height);

        if (item.HasDropDownItems)
        {
            using Font small = Theme.IconFont(8f);
            DrawGlyph(g, Glyphs.Chevron, small, Theme.TextSecondary, markRect);
        }
        else if (item.Checked && item.Mark == MarkKind.Check)
        {
            DrawGlyph(g, Glyphs.Check, icons, Theme.Accent, markRect);
        }
        else if (item.Checked && item.Mark == MarkKind.Radio)
        {
            int d = Theme.Scale(8, dpi);
            using var brush = new SolidBrush(Theme.Accent);
            g.FillEllipse(brush,
                markRect.Left + (markRect.Width - d) / 2f,
                (bounds.Height - d) / 2f,
                d, d);
        }
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        if (e.Item is not FluentItem item)
        {
            return;
        }

        int dpi = item.Owner?.DeviceDpi ?? 96;
        int x = TextX(item.HasIcon, dpi);
        var rect = new Rectangle(x, 0, item.Width - x - Theme.Scale(40, dpi), item.Height);
        Color color = item.Enabled ? Theme.Text : Theme.TextDisabled;
        TextRenderer.DrawText(
            e.Graphics, item.Text, e.TextFont, rect, color,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }

    private static void DrawGlyph(Graphics g, string glyph, Font font, Color color, Rectangle box) =>
        TextRenderer.DrawText(
            g, glyph, font, box, color,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
            TextFormatFlags.NoPrefix);

    internal static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        float d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
