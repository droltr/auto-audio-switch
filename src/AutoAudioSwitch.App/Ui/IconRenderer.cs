// SPDX-License-Identifier: GPL-3.0-or-later
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Microsoft.Win32;
using AutoAudioSwitch.App.Games;
using AutoAudioSwitch.Core;

namespace AutoAudioSwitch.App.Ui;

internal enum TrayIconKind
{
    Unknown,
    Headphones,
    Speaker,
}

/// <summary>Draws the tray icon at run time, matching the light or dark taskbar.</summary>
internal static class IconRenderer
{
    public static bool TaskbarIsLight()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("SystemUsesLightTheme") is int value && value != 0;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// The tray icon. <paramref name="style"/> is "simple" (plain glyph, follows the taskbar colour) or a logo
    /// style ("a", "b", "c"); logo styles draw at <paramref name="size"/> pixels and show a paused state.
    /// </summary>
    public static Icon Render(TrayIconKind kind, bool lightTaskbar, string style = IconStyles.Simple, bool paused = false, int size = 32)
    {
        using Bitmap bitmap = RenderBitmap(kind, lightTaskbar, style, paused, size);
        IntPtr handle = bitmap.GetHicon();
        try
        {
            using Icon temp = Icon.FromHandle(handle);
            return (Icon)temp.Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(handle);
        }
    }

    /// <summary>The icon as an image; the simple style is drawn at 32 pixels exactly as before and resampled for other sizes.</summary>
    public static Bitmap RenderBitmap(TrayIconKind kind, bool lightTaskbar, string style, bool paused, int size)
    {
        style = IconStyles.Normalize(style);
        if (style != IconStyles.Simple)
        {
            return LogoIcon.Render(style, kind, paused, size);
        }

        Bitmap simple = RenderSimple(kind, lightTaskbar);
        if (size == simple.Width)
        {
            return simple;
        }

        var scaled = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(scaled))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(simple, 0, 0, size, size);
        }

        simple.Dispose();
        return scaled;
    }

    private static Bitmap RenderSimple(TrayIconKind kind, bool lightTaskbar)
    {
        Color color = lightTaskbar ? Color.FromArgb(32, 32, 32) : Color.White;
        var bitmap = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var pen = new Pen(color, 3f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            using var thin = new Pen(color, 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            using var brush = new SolidBrush(color);

            switch (kind)
            {
                case TrayIconKind.Headphones:
                    g.DrawArc(pen, 5, 4, 22, 24, 180, 180);
                    FillRounded(g, brush, new RectangleF(2.5f, 15, 7.5f, 13), 2.5f);
                    FillRounded(g, brush, new RectangleF(22, 15, 7.5f, 13), 2.5f);
                    break;
                case TrayIconKind.Speaker:
                    DrawSpeakerBody(g, brush);
                    g.DrawArc(thin, 13, 10, 10, 12, -55, 110);
                    g.DrawArc(thin, 11, 5, 18, 22, -55, 110);
                    break;
                default:
                    DrawSpeakerBody(g, brush);
                    g.DrawLine(thin, 21, 12, 28, 20);
                    g.DrawLine(thin, 28, 12, 21, 20);
                    break;
            }
        }

        return bitmap;
    }

    private static void DrawSpeakerBody(Graphics g, Brush brush)
    {
        g.FillPolygon(brush, new[]
        {
            new PointF(3, 12), new PointF(9, 12), new PointF(16, 5),
            new PointF(16, 27), new PointF(9, 20), new PointF(3, 20),
        });
    }

    private static void FillRounded(Graphics g, Brush brush, RectangleF rect, float radius)
    {
        float d = radius * 2;
        using var path = new GraphicsPath();
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        g.FillPath(brush, path);
    }
}
