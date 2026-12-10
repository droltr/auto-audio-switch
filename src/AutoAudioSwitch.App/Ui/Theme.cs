// SPDX-License-Identifier: GPL-3.0-or-later
using System.Drawing.Text;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace AutoAudioSwitch.App.Ui;

/// <summary>Colours and fonts of the tray menu and the prompt, following the Windows app theme.</summary>
internal sealed class Theme : IDisposable
{
    private Font? _menuFont;

    private static readonly Lazy<string> TextFontName = new(() => FirstInstalled("Segoe UI Variable Text", "Segoe UI"));
    private static readonly Lazy<string> IconFontName = new(() => FirstInstalled("Segoe Fluent Icons", "Segoe MDL2 Assets"));

    private Theme(bool dark, Color accent)
    {
        IsDark = dark;
        Accent = accent;
        AccentText = Luminance(accent) > 0.5 ? Color.FromArgb(24, 24, 24) : Color.White;

        if (dark)
        {
            Background = Color.FromArgb(44, 44, 44);
            Border = Color.FromArgb(70, 70, 70);
            Text = Color.FromArgb(255, 255, 255);
            TextSecondary = Color.FromArgb(180, 180, 180);
            TextDisabled = Color.FromArgb(120, 120, 120);
            Hover = Color.FromArgb(60, 60, 60);
            Separator = Color.FromArgb(68, 68, 68);
            Control = Color.FromArgb(62, 62, 62);
            ControlHover = Color.FromArgb(74, 74, 74);
            Track = Color.FromArgb(70, 70, 70);
        }
        else
        {
            Background = Color.FromArgb(249, 249, 249);
            Border = Color.FromArgb(205, 205, 205);
            Text = Color.FromArgb(26, 26, 26);
            TextSecondary = Color.FromArgb(96, 96, 96);
            TextDisabled = Color.FromArgb(160, 160, 160);
            Hover = Color.FromArgb(234, 234, 234);
            Separator = Color.FromArgb(225, 225, 225);
            Control = Color.FromArgb(236, 236, 236);
            ControlHover = Color.FromArgb(226, 226, 226);
            Track = Color.FromArgb(220, 220, 220);
        }
    }

    public bool IsDark { get; }

    public Color Background { get; }

    public Color Border { get; }

    public Color Text { get; }

    public Color TextSecondary { get; }

    public Color TextDisabled { get; }

    public Color Hover { get; }

    public Color Separator { get; }

    public Color Accent { get; }

    /// <summary>Text colour that is readable on top of <see cref="Accent"/>.</summary>
    public Color AccentText { get; }

    /// <summary>Fill of a secondary button.</summary>
    public Color Control { get; }

    public Color ControlHover { get; }

    /// <summary>Background of the countdown bar.</summary>
    public Color Track { get; }

    /// <summary>Set from code (for example offscreen rendering) to ignore the Windows theme; null follows Windows.</summary>
    public static bool? ForcedDark { get; set; }

    public static Theme Current()
    {
        if (ForcedDark is bool forced)
        {
            // Forced from code: touch neither the registry nor the Windows accent.
            return new Theme(forced, forced ? Color.FromArgb(0x4C, 0xC2, 0xFF) : Color.FromArgb(0x00, 0x67, 0xC0));
        }

        bool dark = !AppsUseLightTheme();
        Color accent = WindowsAccent(dark) ?? (dark ? Color.FromArgb(0x4C, 0xC2, 0xFF) : Color.FromArgb(0x00, 0x67, 0xC0));
        return new Theme(dark, accent);
    }

    /// <summary>
    /// Shared 9.5 pt menu font, created once per theme. The theme owns it: dispose the theme only after
    /// every control that uses the font has been removed or disposed.
    /// </summary>
    public Font MenuFont => _menuFont ??= UiFont(9.5f);

    public void Dispose()
    {
        _menuFont?.Dispose();
        _menuFont = null;
    }

    public Font UiFont(float points, FontStyle style = FontStyle.Regular) => new(TextFontName.Value, points, style);

    public Font IconFont(float points) => new(IconFontName.Value, points, FontStyle.Regular);

    public static int Scale(int pixels, int dpi) => (int)Math.Round(pixels * dpi / 96.0);

    /// <summary>Applies rounded window corners to a top-level window (Windows 11; ignored elsewhere).</summary>
    public static void RoundCorners(IntPtr handle)
    {
        try
        {
            int preference = 2; // DWMWCP_ROUND
            _ = DwmSetWindowAttribute(handle, 33, ref preference, sizeof(int));
        }
        catch (Exception)
        {
            // Older Windows: square corners are fine.
        }
    }

    private static bool AppsUseLightTheme()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is not int value || value != 0;
        }
        catch (Exception)
        {
            return true;
        }
    }

    /// <summary>The Windows accent colour, adjusted to stay readable on the menu background.</summary>
    private static Color? WindowsAccent(bool dark)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM");
            if (key?.GetValue("ColorizationColor") is not int argb)
            {
                return null;
            }

            Color color = Color.FromArgb(255, Color.FromArgb(argb));
            double luminance = Luminance(color);
            if (dark && luminance < 0.25)
            {
                return Blend(color, Color.White, 0.45);
            }

            if (!dark && luminance > 0.45)
            {
                return Blend(color, Color.Black, 0.35);
            }

            return color;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static Color Blend(Color from, Color to, double amount) => Color.FromArgb(
        255,
        (int)(from.R + (to.R - from.R) * amount),
        (int)(from.G + (to.G - from.G) * amount),
        (int)(from.B + (to.B - from.B) * amount));

    private static double Luminance(Color c) => (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255.0;

    private static string FirstInstalled(params string[] names)
    {
        using var fonts = new InstalledFontCollection();
        foreach (string name in names)
        {
            if (fonts.Families.Any(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                return name;
            }
        }

        return names[^1];
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
