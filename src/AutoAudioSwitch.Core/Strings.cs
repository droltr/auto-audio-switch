// SPDX-License-Identifier: GPL-3.0-or-later
using System.Globalization;

namespace AutoAudioSwitch.Core;

/// <summary>
/// All user-visible text. One dictionary per language; to add a language, add a table to
/// <see cref="Tables"/> and its name to <see cref="Languages"/> (the key set is checked by the tests).
/// Log lines are not translated.
/// </summary>
public static class Strings
{
    public const string DefaultLanguage = "en";

    /// <summary>Supported two-letter language codes.</summary>
    public static readonly IReadOnlyList<string> Languages = new[] { "en", "tr" };

    private static readonly Dictionary<string, Dictionary<string, string>> Tables = new()
    {
        ["en"] = new()
        {
            ["no_device"] = "No audio device",
            ["pause"] = "Pause automatic switching",
            ["exit"] = "Exit",
            ["games"] = "Games",
            ["add_running"] = "Add a running app as a game",
            ["loading"] = "Loading…",
            ["counted_processes"] = "Processes counted as games (click to ignore)",
            ["settings"] = "Settings",
            ["headphone_device"] = "Headphone device",
            ["speaker_device"] = "Speaker device",
            ["prompt_delay"] = "Prompt delay",
            ["delay_now"] = "Immediately (1 s)",
            ["delay_seconds"] = "{0} s",
            ["switch_comms"] = "Also switch the communications device",
            ["autostart"] = "Start with Windows",
            ["language"] = "Language / Dil",
            ["language_windows"] = "Windows default",
            ["language_en"] = "English",
            ["language_tr"] = "Türkçe",
            ["icon_style"] = "Icon style",
            ["icon_simple"] = "Simple (active device)",
            ["icon_a"] = "Logo A",
            ["icon_b"] = "Logo B",
            ["icon_c"] = "Logo C",
            ["prompt_position"] = "Prompt position",
            ["pos_top-right"] = "Top right",
            ["pos_top-left"] = "Top left",
            ["pos_top-center"] = "Top centre",
            ["pos_bottom-right"] = "Bottom right",
            ["pos_bottom-left"] = "Bottom left",
            ["pos_bottom-center"] = "Bottom centre",
            ["open_log"] = "Open log",
            ["no_output_device"] = "No active output device",
            ["no_apps"] = "No app to add found",
            ["status_paused"] = "Automatic switching paused",
            ["status_game"] = "Game running: {0}",
            ["status_none"] = "No game running",
            ["tip_paused"] = "(automatic switching paused)",
            ["tip_game"] = "Game: {0}",
            ["not_selected"] = "not selected",
            ["setup_text"] = "Headphones: {0}. Speakers: {1}. Right-click this icon to change.",
            ["setup_autostart"] = " The app will start with Windows.",
            ["toggle_pick_first"] = "First pick your headphones and speakers from the tray menu.",
            ["device_not_connected"] = "The device is not connected right now.",
            ["switch_failed"] = "Could not change the audio device.",
            ["headphone_not_set"] = "No headphone device selected. Pick your headphones from the tray menu.",
            ["headphone_missing"] = "Headphones not found. Sound will move to them when they connect.",
            ["headphone_switch_failed"] = "Could not move the sound to the headphones.",
            ["prompt_failed"] = "Could not show the question window.",
            ["prompt_title"] = "Game closed",
            ["prompt_subtitle"] = "Where should the sound play?",
            ["prompt_stay"] = "Stay on headphones",
            ["prompt_countdown"] = "Sound stays on the headphones unless you answer within {0} seconds.",
        },
        ["tr"] = new()
        {
            ["no_device"] = "Ses aygıtı yok",
            ["pause"] = "Otomatik geçişi duraklat",
            ["exit"] = "Çıkış",
            ["games"] = "Oyunlar",
            ["add_running"] = "Çalışan uygulamayı oyun olarak ekle",
            ["loading"] = "Yükleniyor…",
            ["counted_processes"] = "Oyun sayılan süreçler (yok saymak için tıklayın)",
            ["settings"] = "Ayarlar",
            ["headphone_device"] = "Kulaklık aygıtı",
            ["speaker_device"] = "Hoparlör aygıtı",
            ["prompt_delay"] = "Soru gecikmesi",
            ["delay_now"] = "Hemen (1 sn)",
            ["delay_seconds"] = "{0} sn",
            ["switch_comms"] = "İletişim aygıtını da değiştir",
            ["autostart"] = "Windows ile başlat",
            ["language"] = "Language / Dil",
            ["language_windows"] = "Windows varsayılanı",
            ["language_en"] = "English",
            ["language_tr"] = "Türkçe",
            ["icon_style"] = "Simge stili",
            ["icon_simple"] = "Sade (etkin aygıt)",
            ["icon_a"] = "Logo A",
            ["icon_b"] = "Logo B",
            ["icon_c"] = "Logo C",
            ["prompt_position"] = "Soru penceresinin yeri",
            ["pos_top-right"] = "Sağ üst",
            ["pos_top-left"] = "Sol üst",
            ["pos_top-center"] = "Üst orta",
            ["pos_bottom-right"] = "Sağ alt",
            ["pos_bottom-left"] = "Sol alt",
            ["pos_bottom-center"] = "Alt orta",
            ["open_log"] = "Günlüğü aç",
            ["no_output_device"] = "Etkin çıkış aygıtı yok",
            ["no_apps"] = "Eklenecek uygulama bulunamadı",
            ["status_paused"] = "Otomatik geçiş duraklatıldı",
            ["status_game"] = "Oyun açık: {0}",
            ["status_none"] = "Oyun yok",
            ["tip_paused"] = "(otomatik geçiş duraklatıldı)",
            ["tip_game"] = "Oyun: {0}",
            ["not_selected"] = "seçilmedi",
            ["setup_text"] = "Kulaklık: {0}. Hoparlör: {1}. Değiştirmek için bu simgeye sağ tıklayın.",
            ["setup_autostart"] = " Uygulama Windows ile birlikte başlayacak.",
            ["toggle_pick_first"] = "Önce tepsi menüsünden kulaklık ve hoparlör aygıtını seçin.",
            ["device_not_connected"] = "Aygıt şu an bağlı değil.",
            ["switch_failed"] = "Ses aygıtı değiştirilemedi.",
            ["headphone_not_set"] = "Kulaklık aygıtı seçilmedi. Tepsi menüsünden kulaklığı seçin.",
            ["headphone_missing"] = "Kulaklık bulunamadı. Bağlanınca ses kulaklığa alınacak.",
            ["headphone_switch_failed"] = "Ses kulaklığa alınamadı.",
            ["prompt_failed"] = "Soru penceresi gösterilemedi.",
            ["prompt_title"] = "Oyun kapandı",
            ["prompt_subtitle"] = "Ses hangi aygıttan çıksın?",
            ["prompt_stay"] = "Kulaklıkta kal",
            ["prompt_countdown"] = "{0} saniye içinde yanıt gelmezse ses kulaklıkta kalır.",
        },
    };

    private static Dictionary<string, string> _current = Tables[DefaultLanguage];

    /// <summary>Two-letter code of the table in use.</summary>
    public static string CurrentLanguage { get; private set; } = DefaultLanguage;

    /// <summary>Picks the table by the two-letter language of a culture name ("tr-TR" gives Turkish); English otherwise.</summary>
    public static void Use(string? cultureName)
    {
        string lang = Resolve(cultureName);
        CurrentLanguage = lang;
        _current = Tables[lang];
    }

    /// <summary>The supported language code for a culture name or code, or English.</summary>
    public static string Resolve(string? cultureName)
    {
        string lang = TwoLetter(cultureName);
        return Tables.ContainsKey(lang) ? lang : DefaultLanguage;
    }

    /// <summary>True when the code is exactly a supported two-letter language code.</summary>
    public static bool IsSupported(string? code) =>
        code is not null && Tables.ContainsKey(code.Trim().ToLowerInvariant());

    /// <summary>Read-only view of one language table, for tests and tools.</summary>
    public static IReadOnlyDictionary<string, string> Table(string language) => Tables[Resolve(language)];

    // ---- Typed accessors ----

    public static string NoDevice => T("no_device");
    public static string Pause => T("pause");
    public static string Exit => T("exit");
    public static string Games => T("games");
    public static string AddRunning => T("add_running");
    public static string Loading => T("loading");
    public static string CountedProcesses => T("counted_processes");
    public static string Settings => T("settings");
    public static string HeadphoneDevice => T("headphone_device");
    public static string SpeakerDevice => T("speaker_device");
    public static string PromptDelay => T("prompt_delay");
    public static string DelayNow => T("delay_now");
    public static string SwitchComms => T("switch_comms");
    public static string Autostart => T("autostart");
    public static string Language => T("language");
    public static string LanguageWindows => T("language_windows");
    public static string LanguageEnglish => T("language_en");
    public static string LanguageTurkish => T("language_tr");
    public static string IconStyle => T("icon_style");
    public static string IconStyleName(string style) => T("icon_" + IconStyles.Normalize(style));
    public static string PromptPosition => T("prompt_position");
    public static string PromptPositionName(string position) => T("pos_" + PromptPositions.Normalize(position));
    public static string OpenLog => T("open_log");
    public static string NoOutputDevice => T("no_output_device");
    public static string NoApps => T("no_apps");
    public static string StatusPaused => T("status_paused");
    public static string StatusNone => T("status_none");
    public static string TipPaused => T("tip_paused");
    public static string NotSelected => T("not_selected");
    public static string SetupAutostart => T("setup_autostart");
    public static string TogglePickFirst => T("toggle_pick_first");
    public static string DeviceNotConnected => T("device_not_connected");
    public static string SwitchFailed => T("switch_failed");
    public static string HeadphoneNotSet => T("headphone_not_set");
    public static string HeadphoneMissing => T("headphone_missing");
    public static string HeadphoneSwitchFailed => T("headphone_switch_failed");
    public static string PromptFailed => T("prompt_failed");
    public static string PromptTitle => T("prompt_title");
    public static string PromptSubtitle => T("prompt_subtitle");
    public static string PromptStay => T("prompt_stay");

    public static string DelaySeconds(int seconds) => F("delay_seconds", seconds);

    public static string StatusGame(string names) => F("status_game", names);

    public static string TipGame(string name) => F("tip_game", name);

    public static string SetupText(string headphone, string speaker) => F("setup_text", headphone, speaker);

    public static string PromptCountdown(int seconds) => F("prompt_countdown", seconds);

    private static string T(string key) => _current[key];

    private static string F(string key, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, _current[key], args);

    private static string TwoLetter(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "";
        }

        string trimmed = name.Trim();
        int cut = trimmed.IndexOfAny(new[] { '-', '_' });
        return (cut < 0 ? trimmed : trimmed[..cut]).ToLowerInvariant();
    }
}
