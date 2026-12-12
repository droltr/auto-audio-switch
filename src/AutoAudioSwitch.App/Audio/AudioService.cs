// SPDX-License-Identifier: GPL-3.0-or-later
using System.Runtime.InteropServices;
using AutoAudioSwitch.Core;

namespace AutoAudioSwitch.App.Audio;

internal sealed record AudioDevice(string Id, string Name);

/// <summary>Lists output devices, changes the default one and reports changes.</summary>
internal sealed class AudioService : IAudioController, IDisposable
{
    private readonly IMMDeviceEnumerator _enumerator;
    private readonly NotificationClient _client;
    private readonly Func<bool> _includeCommunications;

    /// <param name="postToUi">Marshals notifications to the UI thread.</param>
    public AudioService(Action<Action> postToUi, Func<bool> includeCommunications)
    {
        _includeCommunications = includeCommunications;
        _enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
        _client = new NotificationClient(() => postToUi(() => Changed?.Invoke()));
        int hr = _enumerator.RegisterEndpointNotificationCallback(_client);
        if (hr < 0)
        {
            Log.Write($"RegisterEndpointNotificationCallback failed: 0x{hr:X8}");
        }
    }

    /// <summary>The device list or the default device changed (raised on the UI thread).</summary>
    public event Action? Changed;

    public List<AudioDevice> ListOutputs()
    {
        var result = new List<AudioDevice>();
        if (_enumerator.EnumAudioEndpoints(EDataFlow.Render, DeviceState.Active, out IMMDeviceCollection collection) < 0)
        {
            return result;
        }

        try
        {
            if (collection.GetCount(out uint count) < 0)
            {
                return result;
            }

            for (uint i = 0; i < count; i++)
            {
                if (collection.Item(i, out IMMDevice device) < 0)
                {
                    continue;
                }

                try
                {
                    if (device.GetId(out string id) >= 0 && !string.IsNullOrEmpty(id))
                    {
                        result.Add(new AudioDevice(id, ReadFriendlyName(device) ?? id));
                    }
                }
                finally
                {
                    Marshal.ReleaseComObject(device);
                }
            }
        }
        finally
        {
            Marshal.ReleaseComObject(collection);
        }

        return result;
    }

    public string? GetDefaultOutputId()
    {
        if (_enumerator.GetDefaultAudioEndpoint(EDataFlow.Render, ERole.Multimedia, out IMMDevice device) < 0 || device is null)
        {
            return null;
        }

        try
        {
            return device.GetId(out string id) >= 0 ? id : null;
        }
        finally
        {
            Marshal.ReleaseComObject(device);
        }
    }

    public bool IsAvailable(string deviceId)
    {
        if (_enumerator.GetDevice(deviceId, out IMMDevice device) < 0 || device is null)
        {
            return false;
        }

        try
        {
            return device.GetState(out uint state) >= 0 && state == DeviceState.Active;
        }
        finally
        {
            Marshal.ReleaseComObject(device);
        }
    }

    /// <summary>
    /// Whether Windows still knows this endpoint id, even when the device is unplugged or disabled right now.
    /// False once the endpoint is gone (for example after a driver reinstall gave the device a new id).
    /// </summary>
    public bool Exists(string deviceId)
    {
        if (_enumerator.GetDevice(deviceId, out IMMDevice device) < 0 || device is null)
        {
            return false;
        }

        try
        {
            return device.GetState(out uint state) >= 0 && state != DeviceState.NotPresent;
        }
        finally
        {
            Marshal.ReleaseComObject(device);
        }
    }

    public bool SetDefaultOutput(string deviceId)
    {
        try
        {
            var policy = (IPolicyConfig)new PolicyConfigClientComObject();
            try
            {
                int hr = policy.SetDefaultEndpoint(deviceId, ERole.Console);
                if (hr >= 0)
                {
                    hr = policy.SetDefaultEndpoint(deviceId, ERole.Multimedia);
                }

                if (hr >= 0 && _includeCommunications())
                {
                    hr = policy.SetDefaultEndpoint(deviceId, ERole.Communications);
                }

                if (hr < 0)
                {
                    Log.Write($"SetDefaultEndpoint failed: 0x{hr:X8} ({deviceId})");
                }

                return hr >= 0;
            }
            finally
            {
                Marshal.ReleaseComObject(policy);
            }
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or UnauthorizedAccessException)
        {
            Log.Write("IPolicyConfig is unavailable: " + ex.Message);
            return false;
        }
    }

    public void Dispose()
    {
        try
        {
            _enumerator.UnregisterEndpointNotificationCallback(_client);
        }
        catch (COMException)
        {
        }
        finally
        {
            Marshal.ReleaseComObject(_enumerator);
        }
    }

    private static string? ReadFriendlyName(IMMDevice device)
    {
        const uint StgmRead = 0;
        if (device.OpenPropertyStore(StgmRead, out IPropertyStore store) < 0 || store is null)
        {
            return null;
        }

        try
        {
            PropertyKey key = PropertyKey.DeviceFriendlyName;
            if (store.GetValue(ref key, out PropVariant value) < 0)
            {
                return null;
            }

            try
            {
                return value.Vt == PropVariant.VtLpwstr && value.Pointer != IntPtr.Zero
                    ? Marshal.PtrToStringUni(value.Pointer)
                    : null;
            }
            finally
            {
                Ole32.PropVariantClear(ref value);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(store);
        }
    }

    /// <summary>Windows calls these from its own threads; they only signal the UI thread.</summary>
    private sealed class NotificationClient : IMMNotificationClient
    {
        private readonly Action _notify;

        public NotificationClient(Action notify)
        {
            _notify = notify;
        }

        public int OnDeviceStateChanged(string deviceId, uint newState) => Raise();

        public int OnDeviceAdded(string deviceId) => Raise();

        public int OnDeviceRemoved(string deviceId) => Raise();

        public int OnDefaultDeviceChanged(EDataFlow flow, ERole role, string? defaultDeviceId) =>
            flow == EDataFlow.Capture ? 0 : Raise();

        public int OnPropertyValueChanged(string deviceId, PropertyKey key) => 0;

        private int Raise()
        {
            try
            {
                _notify();
            }
            catch (Exception)
            {
                // The UI may be shutting down.
            }

            return 0;
        }
    }
}
