// SPDX-License-Identifier: GPL-3.0-or-later
using System.Runtime.InteropServices;
using AutoAudioSwitch.Core;

namespace AutoAudioSwitch.App.Games;

internal sealed record DetectedGameProcess(uint ProcessId, string Path, GameMatch Game);

/// <summary>
/// Scans running processes for games. Needs no administrator rights; processes are opened with
/// PROCESS_QUERY_LIMITED_INFORMATION only and their memory is never touched.
/// </summary>
internal sealed class ProcessWatcher
{
    private readonly Dictionary<uint, string?> _paths = new();
    private readonly HashSet<uint> _lastGamePids = new();
    private uint[] _buffer = new uint[2048];
    private int _scanCount;

    /// <summary>Every this many scans the cached path of every live process is read again (PID reuse).</summary>
    private const int FullRefreshScans = 30;

    public List<DetectedGameProcess> Scan(GameMatcher matcher)
    {
        var result = new List<DetectedGameProcess>();
        uint[] ids = EnumerateProcessIds();
        var alive = new HashSet<uint>(ids);
        bool refreshAll = ++_scanCount % FullRefreshScans == 0;

        foreach (uint stale in _paths.Keys.Where(pid => !alive.Contains(pid)).ToList())
        {
            _paths.Remove(stale);
        }

        foreach (uint pid in ids)
        {
            if (pid == 0 || pid == 4)
            {
                continue; // Idle and System
            }

            // Paths are read for newly seen processes. Game processes are re-checked on every scan, and every
            // path is re-read now and then, because Windows may hand a closed process's id to another process.
            if (!_paths.TryGetValue(pid, out string? path) || refreshAll || _lastGamePids.Contains(pid))
            {
                path = ProcessPath.TryGet(pid);
                _paths[pid] = path;
            }

            if (path is null)
            {
                continue;
            }

            GameMatch? match = matcher.Match(path);
            if (match is not null)
            {
                result.Add(new DetectedGameProcess(pid, path, match.Value));
            }
        }

        _lastGamePids.Clear();
        foreach (DetectedGameProcess p in result)
        {
            _lastGamePids.Add(p.ProcessId);
        }

        return result;
    }

    private uint[] EnumerateProcessIds()
    {
        while (true)
        {
            uint bytes = (uint)(_buffer.Length * sizeof(uint));
            if (!NativeMethods.EnumProcesses(_buffer, bytes, out uint needed))
            {
                return Array.Empty<uint>();
            }

            if (needed < bytes)
            {
                int count = (int)(needed / sizeof(uint));
                var ids = new uint[count];
                Array.Copy(_buffer, ids, count);
                return ids;
            }

            if (_buffer.Length >= 65536)
            {
                return (uint[])_buffer.Clone();
            }

            _buffer = new uint[_buffer.Length * 2];
        }
    }
}

internal static class ProcessPath
{
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const int ErrorInsufficientBuffer = 122;

    /// <summary>Returns the full executable path of the process, or null when it cannot be read.</summary>
    public static string? TryGet(uint processId)
    {
        IntPtr handle = NativeMethods.OpenProcess(ProcessQueryLimitedInformation, false, processId);
        if (handle == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            // Most paths fit the small buffer; a long path (up to the 32,767 character limit) gets a second try.
            foreach (int capacity in new[] { 1024, 32768 })
            {
                var buffer = new char[capacity];
                uint size = (uint)buffer.Length;
                if (NativeMethods.QueryFullProcessImageNameW(handle, 0, buffer, ref size))
                {
                    return size == 0 ? null : new string(buffer, 0, (int)size);
                }

                if (Marshal.GetLastWin32Error() != ErrorInsufficientBuffer)
                {
                    return null;
                }
            }

            return null;
        }
        finally
        {
            NativeMethods.CloseHandle(handle);
        }
    }
}

internal static class NativeMethods
{
    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern IntPtr OpenProcess(uint desiredAccess, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint processId);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool QueryFullProcessImageNameW(IntPtr process, uint flags, [Out] char[] exeName, ref uint size);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool CloseHandle(IntPtr handle);

    [DllImport("psapi.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool EnumProcesses([Out] uint[] processIds, uint sizeInBytes, out uint bytesReturned);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool DestroyIcon(IntPtr icon);
}
