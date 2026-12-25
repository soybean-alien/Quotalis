using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Quotalis.Core.Diagnostics;
using Quotalis.Core.Providers.Claude;
using static Quotalis.Platform.Native.NativeMethods;

namespace Quotalis.Platform.Windowing;

/// <summary>
/// Tells which session is open in the Claude desktop app, from its window title, the moment it changes. Event-driven: one
/// WinEvent hook for foreground changes and, once Claude was in front, one for title changes of that process only.
/// Our own windows don't count, so opening the island over Claude changes nothing. Callbacks arrive on the UI thread.
/// </summary>
internal sealed class ClaudeWindowWatcher : IDisposable
{
    private const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
    private const uint EVENT_OBJECT_NAMECHANGE = 0x800C;
    private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
    private const uint WINEVENT_SKIPOWNPROCESS = 0x0002;

    /// <summary>The session's name when Claude is in front and shows one; null when another app came to the front.</summary>
    private readonly Action<string?> _changed;
    private readonly WinEventProc _proc;
    private readonly IntPtr _foregroundHook;
    private IntPtr _titleHook;
    private uint _claudePid;
    private IntPtr _window;

    public ClaudeWindowWatcher(Action<string?> changed)
    {
        _changed = changed;
        _proc = OnWinEvent;
        _foregroundHook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, IntPtr.Zero, _proc, 0, 0, WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);
        OnForeground();
    }

    public void Dispose()
    {
        Unhook(_foregroundHook);
        Unhook(_titleHook);
    }

    private void OnWinEvent(IntPtr hook, uint evt, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
    {
        try
        {
            if (evt == EVENT_SYSTEM_FOREGROUND)
            {
                OnForeground();
            }
            else if (hwnd == _window && idObject == 0 && idChild == 0)
            {
                Report();
            }
        }
        catch (Exception ex)
        {
            Log.Warn("window", "Claude window check failed", new { error = ex.GetType().Name });
        }
    }

    private void OnForeground()
    {
        var window = GetForegroundWindow(); // events arrive queued: judge what is in front now
        _ = GetWindowThreadProcessId(window, out var pid);
        if (pid == (uint)Environment.ProcessId)
        {
            return;
        }

        if (window == IntPtr.Zero || (pid != _claudePid && !IsClaude(pid)))
        {
            _window = IntPtr.Zero;
            _changed(null);
            return;
        }

        if (pid != _claudePid)
        {
            Unhook(_titleHook);
            _claudePid = pid;
            _titleHook = SetWinEventHook(EVENT_OBJECT_NAMECHANGE, EVENT_OBJECT_NAMECHANGE, IntPtr.Zero, _proc, pid, 0, WINEVENT_OUTOFCONTEXT);
        }

        _window = window;
        Report();
    }

    private void Report()
    {
        var title = new StringBuilder(512);
        _ = GetWindowText(_window, title, title.Capacity);
        if (ClaudeDesktopSessions.SessionName(title.ToString()) is { } session)
        {
            _changed(session);
        }
    }

    private static bool IsClaude(uint pid)
    {
        try
        {
            using var process = Process.GetProcessById((int)pid);
            return string.Equals(process.ProcessName, "claude", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return false;
        }
    }

    private static void Unhook(IntPtr hook)
    {
        if (hook != IntPtr.Zero)
        {
            UnhookWinEvent(hook);
        }
    }

    private delegate void WinEventProc(IntPtr hook, uint evt, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);

    [DllImport("user32.dll")]
    private static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmod, WinEventProc proc, uint idProcess, uint idThread, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWinEvent(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetWindowTextW")]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);
}
