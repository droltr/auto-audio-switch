// SPDX-License-Identifier: GPL-3.0-or-later
using System.Drawing;

namespace AutoAudioSwitch.Core;

/// <summary>The screen positions a user can choose for the game-closed prompt.</summary>
public static class PromptPositions
{
    public const string TopRight = "top-right";
    public const string TopLeft = "top-left";
    public const string TopCenter = "top-center";
    public const string BottomRight = "bottom-right";
    public const string BottomLeft = "bottom-left";
    public const string BottomCenter = "bottom-center";

    /// <summary>All positions in menu order.</summary>
    public static readonly IReadOnlyList<string> All = new[]
    {
        TopRight, TopLeft, TopCenter, BottomRight, BottomLeft, BottomCenter,
    };

    /// <summary>The lower-case position name, or "top-right" for null, empty and unknown values.</summary>
    public static string Normalize(string? position)
    {
        string value = position?.Trim().ToLowerInvariant() ?? "";
        return All.Contains(value) ? value : TopRight;
    }

    /// <summary>
    /// The top-left corner of a window of <paramref name="size"/> placed in <paramref name="area"/> (a working area, which
    /// need not start at 0,0) at <paramref name="position"/>, keeping <paramref name="margin"/> pixels to the edges.
    /// </summary>
    public static Point Place(Rectangle area, Size size, int margin, string? position)
    {
        string value = Normalize(position);
        int x = value switch
        {
            TopLeft or BottomLeft => area.Left + margin,
            TopCenter or BottomCenter => area.Left + (area.Width - size.Width) / 2,
            _ => area.Right - size.Width - margin,
        };
        int y = value.StartsWith("bottom", StringComparison.Ordinal)
            ? area.Bottom - size.Height - margin
            : area.Top + margin;
        return new Point(x, y);
    }
}
