// SPDX-License-Identifier: GPL-3.0-or-later
namespace AutoAudioSwitch.Core;

public interface IAudioController
{
    /// <summary>Id of the default output device, or null.</summary>
    string? GetDefaultOutputId();

    /// <summary>Whether the device is connected and active.</summary>
    bool IsAvailable(string deviceId);

    /// <summary>Changes the default output; false on failure.</summary>
    bool SetDefaultOutput(string deviceId);
}

public interface IUserPrompt
{
    /// <summary>Shows the game-closed prompt. The answer comes back through <see cref="SwitchController.OnPromptAnswered"/>.</summary>
    void Show(string? previousDeviceId, string headphoneId);

    void Dismiss();
}

public interface INotifier
{
    void Info(string message);
}

public enum SwitchState
{
    /// <summary>No game is running.</summary>
    Idle,

    /// <summary>At least one game process is running (or the close debounce is still counting).</summary>
    InGame,

    /// <summary>The game closed; the user is being asked which device to switch to.</summary>
    Prompting,
}

/// <summary>
/// Decision logic. Changes the device only when a game starts and when the user answers the prompt;
/// never looks at window focus. Called from a single thread (the UI thread).
/// </summary>
public sealed class SwitchController
{
    private readonly AppSettings _settings;
    private readonly IAudioController _audio;
    private readonly IUserPrompt _prompt;
    private readonly INotifier _notifier;
    private readonly Action _saveSettings;

    private DateTime _lastGameSeenUtc;
    private bool _pendingHeadphones;
    private bool _warnedThisSession;

    public SwitchController(
        AppSettings settings,
        IAudioController audio,
        IUserPrompt prompt,
        INotifier notifier,
        Action saveSettings)
    {
        _settings = settings;
        _audio = audio;
        _prompt = prompt;
        _notifier = notifier;
        _saveSettings = saveSettings;
    }

    public SwitchState State { get; private set; } = SwitchState.Idle;

    /// <summary>Called after every scan with the keys of the games running right now.</summary>
    public void Update(IReadOnlyCollection<string> runningGames, DateTime nowUtc)
    {
        if (_settings.Paused)
        {
            if (State == SwitchState.Prompting)
            {
                _prompt.Dismiss();
            }

            State = SwitchState.Idle;
            _pendingHeadphones = false;
            return;
        }

        if (runningGames.Count > 0)
        {
            _lastGameSeenUtc = nowUtc;
            switch (State)
            {
                case SwitchState.Prompting:
                    // A game started while the prompt was open: dismiss it and stay on headphones.
                    _prompt.Dismiss();
                    State = SwitchState.InGame;
                    break;
                case SwitchState.Idle:
                    State = SwitchState.InGame;
                    EnterGame();
                    break;
                case SwitchState.InGame:
                    if (_pendingHeadphones)
                    {
                        TrySwitchToHeadphones();
                    }

                    break;
            }

            return;
        }

        if (State == SwitchState.InGame &&
            nowUtc - _lastGameSeenUtc >= TimeSpan.FromSeconds(_settings.CloseDebounceSeconds))
        {
            ExitGame();
        }
    }

    /// <summary>Called when the device list or the default device changes.</summary>
    public void OnDevicesChanged()
    {
        if (State == SwitchState.InGame && _pendingHeadphones && !_settings.Paused)
        {
            TrySwitchToHeadphones();
        }
        else if (State == SwitchState.Prompting &&
                 !SameDevice(_audio.GetDefaultOutputId(), _settings.HeadphoneId))
        {
            // The user changed the device some other way: the prompt is moot.
            _prompt.Dismiss();
            State = SwitchState.Idle;
        }
    }

    /// <summary>The prompt's answer. null: leave the device alone (stay on headphones, or timeout).</summary>
    public void OnPromptAnswered(string? deviceId)
    {
        if (State != SwitchState.Prompting)
        {
            return;
        }

        State = SwitchState.Idle;
        if (deviceId is not null && !SameDevice(deviceId, _settings.HeadphoneId))
        {
            if (!_audio.SetDefaultOutput(deviceId))
            {
                _notifier.Info(Strings.SwitchFailed);
            }
        }
    }

    private void EnterGame()
    {
        _pendingHeadphones = false;
        string? headphone = _settings.HeadphoneId;
        if (string.IsNullOrEmpty(headphone))
        {
            WarnOnce(Strings.HeadphoneNotSet);
            return;
        }

        string? current = _audio.GetDefaultOutputId();
        if (!SameDevice(current, headphone) && current is not null)
        {
            // Remember the pre-game device. If sound is already on headphones the old record is kept.
            _settings.DeviceBeforeGameId = current;
            _saveSettings();
        }

        if (!SameDevice(current, headphone))
        {
            TrySwitchToHeadphones();
        }
    }

    private void TrySwitchToHeadphones()
    {
        string? headphone = _settings.HeadphoneId;
        if (string.IsNullOrEmpty(headphone))
        {
            _pendingHeadphones = false;
            return;
        }

        if (!_audio.IsAvailable(headphone))
        {
            if (!_pendingHeadphones)
            {
                _notifier.Info(Strings.HeadphoneMissing);
            }

            _pendingHeadphones = true;
            return;
        }

        _pendingHeadphones = false;
        if (!_audio.SetDefaultOutput(headphone))
        {
            _notifier.Info(Strings.HeadphoneSwitchFailed);
        }
    }

    private void ExitGame()
    {
        _pendingHeadphones = false;
        string? headphone = _settings.HeadphoneId;
        if (string.IsNullOrEmpty(headphone) || !SameDevice(_audio.GetDefaultOutputId(), headphone))
        {
            // Sound is not on headphones any more: nothing to ask.
            State = SwitchState.Idle;
            return;
        }

        string? previous = _settings.DeviceBeforeGameId;
        if (string.IsNullOrEmpty(previous) || SameDevice(previous, headphone))
        {
            previous = _settings.SpeakerId;
        }

        if (SameDevice(previous, headphone))
        {
            previous = null;
        }

        State = SwitchState.Prompting;
        try
        {
            _prompt.Show(previous, headphone);
        }
        catch (Exception)
        {
            // No prompt is open, so nobody will answer: do not stay in Prompting.
            State = SwitchState.Idle;
            _notifier.Info(Strings.PromptFailed);
        }
    }

    private void WarnOnce(string message)
    {
        if (!_warnedThisSession)
        {
            _warnedThisSession = true;
            _notifier.Info(message);
        }
    }

    private static bool SameDevice(string? a, string? b) =>
        a is not null && b is not null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
