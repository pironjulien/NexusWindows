using System.Runtime.InteropServices;

// Windows' launch right: a process started by the application the user works in may put itself in front once, without
// any input of its own. In the background, that right is what let a Chromium or Electron application come in front at its
// first simulated activation. Measured in Windows Sandbox on 26/12/2026 (bench/run.ps1 -Suite firstinput) on Edge, Chrome
// and an Electron app, the foreground read every 2 ms and the user window's lost activations counted:
// - an application never in front and started without any key or click since: it came in front every time (9 of 9) and
//   stayed there;
// - one key or one mouse button pressed anywhere since its start, even while it was still starting: never, also after
//   205 s without any input; a mouse move alone does not take the right back;
// - LockSetForegroundWindow held by the caller during the activation: never, and that activation uses the right up;
//   AllowSetForegroundWindow given to the user's application instead: every time. Windows grants the lock only to a
//   process that could take the foreground itself, so an engine whose own right the user's keys took back has no lock;
// - started by NexusWindows' launch through Explorer while the user worked in another application: never (15 launches).
// Windows raises EVENT_SYSTEM_FOREGROUND in all these cases, also when the foreground never moves: the refusal of
// 3.20.5 rested on that event alone.
static partial class LaunchRight
{
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool LockSetForegroundWindow(uint code);
    const uint LSFW_LOCK = 1, LSFW_UNLOCK = 2;

    // Taken back: a key or a button was pressed after the process started, seen by this engine's presence helper. The
    // margin covers the helper's delay (its pipe, one signal per 100 ms).
    internal static readonly TimeSpan Margin = TimeSpan.FromMilliseconds(500);
    internal static bool Revoked(DateTime? startedUtc, DateTime? lastPressUtc) =>
        startedUtc is { } started && lastPressUtc is { } press && press - started > Margin;
    static bool Revoked(uint pid) => Revoked(
        DateTime.TryParse(Program.ProcessStartedUtc(pid), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var started) ? started : null,
        NativeMcpGuard.LastPressUtc);

    // Never given: a process gets the right from the process that starts it, when that one is in front or still holds the
    // right itself. The launch starts applications through Explorer: checked before it starts one, then its new processes
    // are remembered with their start time (a process id is reused).
    static readonly HashSet<(uint Pid, string Started)> Without = [];
    internal static bool GivesNone(bool explorerInFront, bool explorerRevoked) => !explorerInFront && explorerRevoked;
    internal static bool ExplorerGivesNone(nint foreground)
    {
        var explorer = Win32.ProcessOf(UserApplication.GetShellWindow());
        return explorer != 0 && GivesNone(foreground == 0 || Win32.ProcessOf(foreground) == explorer, Revoked(explorer));
    }
    internal static void StartedWithout(uint pid) { if (Program.ProcessStartedUtc(pid) is { } started) lock (Without) Without.Add((pid, started)); }

    /// <summary>Whether this process is known to have no launch right left: its simulated activation cannot bring it in front.</summary>
    internal static bool None(uint pid)
    {
        if (Revoked(pid)) return true;
        if (Program.ProcessStartedUtc(pid) is not { } started) return false;
        lock (Without) return Without.Contains((pid, started));
    }

    // Windows' own lock: no application puts itself in front while it is held. Null when Windows refuses it to this
    // process. Windows lifts it when the user presses Alt or clicks a window, and when this process ends; held for one
    // short activation only (it uses the right up), since the user's Win+R would open behind while it is.
    internal static IDisposable? Hold() => LockSetForegroundWindow(LSFW_LOCK) ? new Held() : null;
    sealed class Held : IDisposable
    {
        bool released;
        public void Dispose() { if (released) return; released = true; LockSetForegroundWindow(LSFW_UNLOCK); }
    }
}
