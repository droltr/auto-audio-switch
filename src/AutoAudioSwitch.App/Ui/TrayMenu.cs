// SPDX-License-Identifier: GPL-3.0-or-later
using AutoAudioSwitch.App.Audio;
using AutoAudioSwitch.Core;

namespace AutoAudioSwitch.App.Ui;

/// <summary>Everything the tray menu shows; offscreen rendering fills it with fake data.</summary>
internal sealed class MenuModel
{
    public List<AudioDevice> Devices { get; init; } = new();

    public string? CurrentId { get; init; }

    public string? HeadphoneId { get; init; }

    public string? SpeakerId { get; init; }

    /// <summary>Second header line: "Game running: …", "No game running" or the paused text, already in the UI language.</summary>
    public string Status { get; init; } = "";

    public bool Paused { get; init; }

    /// <summary>Processes counted as games: label to show and full path.</summary>
    public List<(string Label, string Path)> GameProcesses { get; init; } = new();

    /// <summary>The AutoDetectGames setting: installed games are found automatically.</summary>
    public bool AutoDetectGames { get; init; } = true;

    /// <summary>The user's own games: ExtraGameExes and ExtraGameFolders entries as stored.</summary>
    public List<string> AddedGames { get; init; } = new();

    public int DelaySeconds { get; init; }

    public bool SwitchCommunicationsRole { get; init; }

    public bool Autostart { get; init; }

    /// <summary>The Language setting: null follows Windows, otherwise a language code.</summary>
    public string? Language { get; init; }

    /// <summary>The IconStyle setting: "simple", "a", "b" or "c".</summary>
    public string IconStyle { get; init; } = IconStyles.Simple;

    /// <summary>The PromptPosition setting, for example "top-right".</summary>
    public string PromptPosition { get; init; } = PromptPositions.TopRight;

    /// <summary>Program version shown in the Help menu, for example "0.4.0".</summary>
    public string Version { get; init; } = "";
}

/// <summary>What the menu items do. Every member defaults to doing nothing.</summary>
internal sealed class MenuActions
{
    public Action<AudioDevice> PickDevice { get; init; } = _ => { };

    public Action<AudioDevice> AssignHeadphone { get; init; } = _ => { };

    public Action<AudioDevice> AssignSpeaker { get; init; } = _ => { };

    public Action<bool> SetPaused { get; init; } = _ => { };

    /// <summary>Running apps that can be added as games: label to show and full path.</summary>
    public Func<List<(string Label, string Path)>> ListRunningApps { get; init; } = () => new();

    public Action<string> AddGame { get; init; } = _ => { };

    public Action<string> IgnoreProcess { get; init; } = _ => { };

    public Action<bool> SetAutoDetectGames { get; init; } = _ => { };

    /// <summary>Lets the user pick a program file and adds it as a game.</summary>
    public Action AddGameFromFile { get; init; } = () => { };

    /// <summary>Removes an entry the user added (an ExtraGameExes or ExtraGameFolders value).</summary>
    public Action<string> RemoveAddedGame { get; init; } = _ => { };

    public Action<int> SetDelay { get; init; } = _ => { };

    public Action<bool> SetCommunications { get; init; } = _ => { };

    public Action<bool> SetAutostart { get; init; } = _ => { };

    /// <summary>Null follows the Windows display language.</summary>
    public Action<string?> SetLanguage { get; init; } = _ => { };

    public Action<string> SetIconStyle { get; init; } = _ => { };

    public Action<string> SetPromptPosition { get; init; } = _ => { };

    public Action OpenLog { get; init; } = () => { };

    /// <summary>Shows the About box: version, what the program does, author, license and project page.</summary>
    public Action ShowAbout { get; init; } = () => { };

    /// <summary>Opens one of the <see cref="AppLinks"/> addresses in the default browser.</summary>
    public Action<string> OpenLink { get; init; } = _ => { };

    public Action Exit { get; init; } = () => { };
}

/// <summary>Builds the Windows 11 style tray menu.</summary>
internal static class TrayMenu
{
    /// <summary>Delay choices of the prompt delay submenu, in seconds.</summary>
    private static readonly int[] DelayChoices = { 1, 3, 5, 10 };

    public static void Build(ContextMenuStrip menu, MenuModel model, MenuActions actions, Theme theme)
    {
        int dpi = menu.DeviceDpi;
        ClearAndDispose(menu.Items);
        Style(menu, theme, 300);

        string current = model.Devices.FirstOrDefault(d => Same(d.Id, model.CurrentId))?.Name ?? Strings.NoDevice;
        menu.Items.Add(new HeaderItem(current, model.Status, dpi));
        menu.Items.Add(new ToolStripSeparator());

        foreach (AudioDevice device in model.Devices)
        {
            AudioDevice captured = device;
            var item = new FluentItem(Escape(device.Name), theme, dpi, DeviceGlyph(device, model), MarkKind.Radio)
            {
                Checked = Same(device.Id, model.CurrentId),
            };
            item.Click += (_, _) => actions.PickDevice(captured);
            menu.Items.Add(item);
        }

        menu.Items.Add(new ToolStripSeparator());

        var pause = new FluentItem(Strings.Pause, theme, dpi, Glyphs.Pause, MarkKind.Check)
        {
            Checked = model.Paused,
        };
        pause.Click += (_, _) => actions.SetPaused(!model.Paused);
        menu.Items.Add(pause);

        menu.Items.Add(GamesMenu(model, actions, theme, dpi));
        menu.Items.Add(SettingsMenu(model, actions, theme, dpi));
        menu.Items.Add(HelpMenu(model, actions, theme, dpi));
        menu.Items.Add(new ToolStripSeparator());

        var exit = new FluentItem(Strings.Exit, theme, dpi, Glyphs.Power);
        exit.Click += (_, _) => actions.Exit();
        menu.Items.Add(exit);
        Equalize(menu, 300);
    }

    /// <summary>
    /// Removes the items and disposes them. A <see cref="ToolStripDropDownItem"/> disposes its own dropdown,
    /// which in turn disposes the items of that submenu.
    /// </summary>
    internal static void ClearAndDispose(ToolStripItemCollection items)
    {
        var old = new ToolStripItem[items.Count];
        items.CopyTo(old, 0);
        items.Clear();
        foreach (ToolStripItem item in old)
        {
            item.Dispose();
        }
    }

    /// <summary>Applies the Fluent look to a menu or a dropdown.</summary>
    private static void Style(ToolStripDropDown dropDown, Theme theme, int minWidth)
    {
        int dpi = dropDown.DeviceDpi;
        dropDown.Renderer = new FluentRenderer(theme);
        dropDown.Font = theme.MenuFont;
        dropDown.BackColor = theme.Background;
        dropDown.ForeColor = theme.Text;
        dropDown.Padding = new Padding(0, Theme.Scale(4, dpi), 0, Theme.Scale(4, dpi));
        dropDown.MinimumSize = new Size(Theme.Scale(minWidth, dpi), 0);
        dropDown.DropShadowEnabled = true;
        dropDown.HandleCreated -= RoundOnCreate;
        dropDown.HandleCreated += RoundOnCreate;

        if (dropDown is ToolStripDropDownMenu menu)
        {
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = false;
        }
    }

    /// <summary>Gives every item of a dropdown the same width (the widest, at least minWidth) so highlights span the menu.</summary>
    private static void Equalize(ToolStripDropDown dropDown, int minWidth)
    {
        int dpi = dropDown.DeviceDpi;
        int width = Theme.Scale(minWidth, dpi);
        foreach (ToolStripItem item in dropDown.Items)
        {
            if (item is FluentItem or HeaderItem)
            {
                width = Math.Max(width, item.GetPreferredSize(Size.Empty).Width);
            }
        }

        foreach (ToolStripItem item in dropDown.Items)
        {
            if (item is FluentItem or HeaderItem)
            {
                Size preferred = item.GetPreferredSize(Size.Empty);
                item.AutoSize = false;
                item.Size = new Size(width, preferred.Height);
            }
        }

        // Size the dropdown from its laid-out items so no empty strip is left at the right edge.
        dropDown.PerformLayout();
        int right = dropDown.Items.Cast<ToolStripItem>().Max(i => i.Bounds.Right);
        int bottom = dropDown.Items.Cast<ToolStripItem>().Max(i => i.Bounds.Bottom);
        dropDown.AutoSize = false;
        dropDown.Size = new Size(right + 1, bottom + dropDown.Padding.Bottom + 1);
    }

    private static void RoundOnCreate(object? sender, EventArgs e) => Theme.RoundCorners(((Control)sender!).Handle);

    private static FluentItem GamesMenu(MenuModel model, MenuActions actions, Theme theme, int dpi)
    {
        var games = new FluentItem(Strings.Games, theme, dpi, Glyphs.Game);
        Style(games.DropDown, theme, 280);

        var add = new FluentItem(Strings.AddRunning, theme, dpi, Glyphs.Add);
        Style(add.DropDown, theme, 280);
        add.DropDownItems.Add(new FluentItem(Strings.Loading, theme, dpi) { Enabled = false });
        add.DropDownOpening += (_, _) => FillRunningApps(add, actions, theme, dpi);
        games.DropDownItems.Add(add);
        games.DropDownItems.Add(Command(Strings.AddFromFile, actions.AddGameFromFile, theme, dpi));

        var detect = new FluentItem(Strings.AutoDetect, theme, dpi, mark: MarkKind.Check)
        {
            Checked = model.AutoDetectGames,
        };
        detect.Click += (_, _) => actions.SetAutoDetectGames(!model.AutoDetectGames);
        games.DropDownItems.Add(detect);

        if (model.AddedGames.Count > 0)
        {
            games.DropDownItems.Add(new ToolStripSeparator());
            games.DropDownItems.Add(new FluentItem(Strings.AddedGames, theme, dpi) { Enabled = false });
            foreach (string entry in model.AddedGames)
            {
                string captured = entry;
                var item = new FluentItem(Escape(PathText.FileName(entry)), theme, dpi) { ToolTipText = entry };
                item.Click += (_, _) => actions.RemoveAddedGame(captured);
                games.DropDownItems.Add(item);
            }
        }

        if (model.GameProcesses.Count > 0)
        {
            games.DropDownItems.Add(new ToolStripSeparator());
            games.DropDownItems.Add(new FluentItem(Strings.CountedProcesses, theme, dpi) { Enabled = false });
            foreach ((string label, string path) in model.GameProcesses)
            {
                string capturedPath = path;
                var item = new FluentItem(Escape(label), theme, dpi) { ToolTipText = path };
                item.Click += (_, _) => actions.IgnoreProcess(capturedPath);
                games.DropDownItems.Add(item);
            }
        }

        Equalize(games.DropDown, 280);
        return games;
    }

    private static FluentItem SettingsMenu(MenuModel model, MenuActions actions, Theme theme, int dpi)
    {
        var settings = new FluentItem(Strings.Settings, theme, dpi, Glyphs.Settings);
        Style(settings.DropDown, theme, 280);

        settings.DropDownItems.Add(DeviceChooser(Strings.HeadphoneDevice, model.Devices, model.HeadphoneId, actions.AssignHeadphone, theme, dpi));
        settings.DropDownItems.Add(DeviceChooser(Strings.SpeakerDevice, model.Devices, model.SpeakerId, actions.AssignSpeaker, theme, dpi));

        var delay = new FluentItem(Strings.PromptDelay, theme, dpi);
        Style(delay.DropDown, theme, 160);
        foreach (int seconds in DelayChoices)
        {
            int captured = seconds;
            string label = seconds == 1 ? Strings.DelayNow : Strings.DelaySeconds(seconds);
            var item = new FluentItem(label, theme, dpi, mark: MarkKind.Radio) { Checked = model.DelaySeconds == seconds };
            item.Click += (_, _) => actions.SetDelay(captured);
            delay.DropDownItems.Add(item);
        }

        Equalize(delay.DropDown, 160);

        settings.DropDownItems.Add(delay);
        settings.DropDownItems.Add(new ToolStripSeparator());

        var comms = new FluentItem(Strings.SwitchComms, theme, dpi, mark: MarkKind.Check)
        {
            Checked = model.SwitchCommunicationsRole,
        };
        comms.Click += (_, _) => actions.SetCommunications(!model.SwitchCommunicationsRole);
        settings.DropDownItems.Add(comms);

        var autostart = new FluentItem(Strings.Autostart, theme, dpi, mark: MarkKind.Check) { Checked = model.Autostart };
        autostart.Click += (_, _) => actions.SetAutostart(!model.Autostart);
        settings.DropDownItems.Add(autostart);

        settings.DropDownItems.Add(LanguageMenu(model, actions, theme, dpi));
        settings.DropDownItems.Add(IconStyleMenu(model, actions, theme, dpi));
        settings.DropDownItems.Add(PromptPositionMenu(model, actions, theme, dpi));

        settings.DropDownItems.Add(new ToolStripSeparator());
        settings.DropDownItems.Add(Command(Strings.OpenLog, actions.OpenLog, theme, dpi));
        Equalize(settings.DropDown, 280);
        return settings;
    }

    private static FluentItem HelpMenu(MenuModel model, MenuActions actions, Theme theme, int dpi)
    {
        var help = new FluentItem(Strings.Help, theme, dpi, Glyphs.Help);
        Style(help.DropDown, theme, 260);

        string title = model.Version.Length > 0 ? AppLinks.ProductName + " " + model.Version : AppLinks.ProductName;
        help.DropDownItems.Add(new FluentItem(title, theme, dpi) { Enabled = false });
        help.DropDownItems.Add(new ToolStripSeparator());
        help.DropDownItems.Add(Command(Strings.HelpAbout, actions.ShowAbout, theme, dpi));
        help.DropDownItems.Add(Link(Strings.HelpGuide, AppLinks.UserGuide, actions, theme, dpi));
        help.DropDownItems.Add(Link(Strings.HelpProject, AppLinks.Repository, actions, theme, dpi));
        help.DropDownItems.Add(Link(Strings.HelpDownload, AppLinks.LatestRelease, actions, theme, dpi));
        help.DropDownItems.Add(Link(Strings.HelpAuthor(AppLinks.Author), AppLinks.AuthorProfile, actions, theme, dpi));
        Equalize(help.DropDown, 260);
        return help;
    }

    private static FluentItem Link(string title, string url, MenuActions actions, Theme theme, int dpi)
    {
        var item = new FluentItem(title, theme, dpi) { ToolTipText = url };
        item.Click += (_, _) => actions.OpenLink(url);
        return item;
    }

    private static FluentItem LanguageMenu(MenuModel model, MenuActions actions, Theme theme, int dpi)
    {
        var language = new FluentItem(Strings.Language, theme, dpi);
        Style(language.DropDown, theme, 160);
        var choices = new (string Label, string? Code)[]
        {
            (Strings.LanguageWindows, null),
            (Strings.LanguageEnglish, "en"),
            (Strings.LanguageTurkish, "tr"),
        };
        foreach ((string label, string? code) in choices)
        {
            string? captured = code;
            var item = new FluentItem(label, theme, dpi, mark: MarkKind.Radio) { Checked = model.Language == code };
            item.Click += (_, _) => actions.SetLanguage(captured);
            language.DropDownItems.Add(item);
        }

        Equalize(language.DropDown, 160);
        return language;
    }

    private static FluentItem IconStyleMenu(MenuModel model, MenuActions actions, Theme theme, int dpi)
    {
        var iconStyle = new FluentItem(Strings.IconStyle, theme, dpi);
        Style(iconStyle.DropDown, theme, 200);
        string current = IconStyles.Normalize(model.IconStyle);
        foreach (string style in IconStyles.All)
        {
            string captured = style;
            var item = new FluentItem(Strings.IconStyleName(style), theme, dpi, mark: MarkKind.Radio)
            {
                Checked = style == current,
                PreviewImage = IconRenderer.RenderBitmap(
                    TrayIconKind.Headphones, !theme.IsDark, style, paused: false, Theme.Scale(20, dpi)),
            };
            item.Click += (_, _) => actions.SetIconStyle(captured);
            iconStyle.DropDownItems.Add(item);
        }

        Equalize(iconStyle.DropDown, 200);
        return iconStyle;
    }

    private static FluentItem PromptPositionMenu(MenuModel model, MenuActions actions, Theme theme, int dpi)
    {
        var parent = new FluentItem(Strings.PromptPosition, theme, dpi);
        Style(parent.DropDown, theme, 180);
        string current = PromptPositions.Normalize(model.PromptPosition);
        foreach (string position in PromptPositions.All)
        {
            string captured = position;
            var item = new FluentItem(Strings.PromptPositionName(position), theme, dpi, mark: MarkKind.Radio)
            {
                Checked = position == current,
            };
            item.Click += (_, _) => actions.SetPromptPosition(captured);
            parent.DropDownItems.Add(item);
        }

        Equalize(parent.DropDown, 180);
        return parent;
    }

    private static FluentItem DeviceChooser(
        string title, List<AudioDevice> devices, string? selectedId, Action<AudioDevice> select, Theme theme, int dpi)
    {
        var parent = new FluentItem(title, theme, dpi);
        Style(parent.DropDown, theme, 280);
        foreach (AudioDevice device in devices)
        {
            AudioDevice captured = device;
            var item = new FluentItem(Escape(device.Name), theme, dpi, mark: MarkKind.Radio)
            {
                Checked = Same(device.Id, selectedId),
            };
            item.Click += (_, _) => select(captured);
            parent.DropDownItems.Add(item);
        }

        if (parent.DropDownItems.Count == 0)
        {
            parent.DropDownItems.Add(new FluentItem(Strings.NoOutputDevice, theme, dpi) { Enabled = false });
        }

        Equalize(parent.DropDown, 280);
        return parent;
    }

    private static FluentItem Command(string title, Action action, Theme theme, int dpi)
    {
        var item = new FluentItem(title, theme, dpi);
        item.Click += (_, _) => action();
        return item;
    }

    private static void FillRunningApps(FluentItem parent, MenuActions actions, Theme theme, int dpi)
    {
        ClearAndDispose(parent.DropDownItems);
        foreach ((string label, string path) in actions.ListRunningApps())
        {
            string capturedPath = path;
            var item = new FluentItem(Escape(label), theme, dpi) { ToolTipText = path };
            item.Click += (_, _) => actions.AddGame(capturedPath);
            parent.DropDownItems.Add(item);
        }

        if (parent.DropDownItems.Count == 0)
        {
            parent.DropDownItems.Add(new FluentItem(Strings.NoApps, theme, dpi) { Enabled = false });
        }

        Equalize(parent.DropDown, 280);
    }

    /// <summary>The assigned headphones and speakers get their own glyph; other devices are judged by their name.</summary>
    private static string DeviceGlyph(AudioDevice device, MenuModel model) =>
        Same(device.Id, model.HeadphoneId) ? Glyphs.Headphones :
        Same(device.Id, model.SpeakerId) ? Glyphs.Speaker :
        DeviceHints.LooksLikeHeadphones(device.Name) ? Glyphs.Headphones : Glyphs.Speaker;

    private static bool Same(string? a, string? b) =>
        a is not null && b is not null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static string Escape(string text) => text.Replace("&", "&&");
}
