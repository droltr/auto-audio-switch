// SPDX-License-Identifier: GPL-3.0-or-later
namespace AutoAudioSwitch.Core;

/// <summary>Web addresses shown in the Help menu. They are only opened in the browser when the user clicks one.</summary>
public static class AppLinks
{
    public const string ProductName = "AutoAudioSwitch";

    /// <summary>SPDX identifier of the license.</summary>
    public const string License = "GPL-3.0-or-later";

    /// <summary>GitHub account of the author.</summary>
    public const string Author = "droltr";

    /// <summary>Profile page of the author.</summary>
    public const string AuthorProfile = "https://github.com/" + Author;

    /// <summary>Public repository: source code and documentation.</summary>
    public const string Repository = AuthorProfile + "/auto-audio-switch";

    /// <summary>Download page of the newest release (installer and portable ZIP).</summary>
    public const string LatestRelease = Repository + "/releases/latest";

    /// <summary>User guide in the public repository.</summary>
    public const string UserGuide = Repository + "/blob/main/docs/usage.md";

    /// <summary>True for the addresses of this class; nothing else is ever handed to the shell.</summary>
    public static bool IsKnown(string? url) =>
        url is AuthorProfile or Repository or LatestRelease or UserGuide;
}
