// Independent observer of the user's input devices during a trial. It does not trust any tool's report:
// - low-level mouse and keyboard hooks count injected events (SendInput / mouse_event / keybd_event carry the
//   LLMHF_INJECTED / LLKHF_INJECTED flag; posted window messages and UI Automation patterns do not reach these hooks);
// - the real cursor is sampled every 2 ms and compared with where the bench parked it;
// - every foreground change is recorded (EVENT_SYSTEM_FOREGROUND), and the foreground is read again at the end;
// - the foreground is also read every 2 ms, and the user's window counts the times it lost activation: a foreground
//   event alone may name a window that never held the foreground (Intrusion.HeldForeground).
using System.Diagnostics;

namespace NexusCompare;

internal sealed record Intrusion(
    int InjectedMouseEvents, int InjectedKeyEvents, double MaxCursorDistance, bool CursorBackAtPark,
    List<string> ForegroundChanges, bool ForegroundKept, string ForegroundAtEnd, long UserWindowDeactivations = 0, List<string>? SampledAway = null)
{
    /// <summary>Another window truly held the foreground: the user's window lost activation (WM_ACTIVATE WA_INACTIVE,
    /// counted by its own process), the foreground read every 2 ms named another window, or it was not given back.
    /// A foreground event alone does not count: Windows raised EVENT_SYSTEM_FOREGROUND for a newly launched Edge or
    /// Electron window while GetForegroundWindow still named the user's window and that window never lost activation
    /// (omnibox bench, 15/12/2026).</summary>
    public bool HeldForeground => UserWindowDeactivations > 0 || SampledAway is { Count: > 0 } || !ForegroundKept;
    public bool TookMouse => InjectedMouseEvents > 0 || MaxCursorDistance > 0 || !CursorBackAtPark;
    public bool TookKeyboard => InjectedKeyEvents > 0;
    public bool TookForeground => ForegroundChanges.Count > 0 || !ForegroundKept;
    public bool Any => TookMouse || TookKeyboard || TookForeground;
}

internal sealed unsafe class Observer : IDisposable
{
    static Observer? current;
    readonly Thread thread;
    readonly ManualResetEventSlim ready = new();
    uint threadId;
    nint mouseHook, keyboardHook, foregroundHook;
    volatile bool measuring;
    int injectedMouse, injectedKeys;
    readonly List<string> foregroundChanges = [];
    readonly List<string> keyLog = [];
    readonly List<string> marks = [];
    readonly List<string> sampledAway = [];
    long deactivationsAtBegin;
    /// <summary>The foreground read every 2 ms during the last measure: each stretch another window held it, and how long
    /// (a foreground event alone may name a window that never truly held it).</summary>
    public List<string> SampledAway { get { lock (sampledAway) return [.. sampledAway]; } }
    /// <summary>Labels the bench put on the clock during the measure (what it was doing when).</summary>
    public List<string> Marks { get { lock (marks) return [.. marks]; } }
    public void Mark(string label) { lock (marks) marks.Add($"{clock.ElapsedMilliseconds} ms {label}"); }
    /// <summary>The injected key events of the last measure: time, virtual key, down or up, foreground window.</summary>
    public List<string> KeyLog { get { lock (keyLog) return [.. keyLog]; } }
    readonly Stopwatch clock = Stopwatch.StartNew();
    /// <summary>Milliseconds on the clock the foreground changes are stamped with.</summary>
    public long ElapsedMs => clock.ElapsedMilliseconds;
    NativePoint park;
    double maxDistance;
    nint userWindow;
    Thread? sampler;

    public Observer()
    {
        current = this;
        thread = new Thread(Loop) { IsBackground = true, Name = "observer" };
        thread.Start();
        ready.Wait();
        if (mouseHook == 0 || keyboardHook == 0 || foregroundHook == 0)
            throw new InvalidOperationException("The observer hooks could not be installed.");
    }

    void Loop()
    {
        threadId = Native.GetCurrentThreadId();
        var module = Native.GetModuleHandle(0);
        mouseHook = Native.SetWindowsHookEx(14, &MouseProc, module, 0);
        keyboardHook = Native.SetWindowsHookEx(13, &KeyboardProc, module, 0);
        foregroundHook = Native.SetWinEventHook(0x0003, 0x0003, 0, &ForegroundProc, 0, 0, 0x0000);
        ready.Set();
        while (Native.GetMessage(out var message, 0, 0, 0) > 0)
        {
            Native.TranslateMessage(message);
            Native.DispatchMessage(message);
        }
        Native.UnhookWindowsHookEx(mouseHook);
        Native.UnhookWindowsHookEx(keyboardHook);
        Native.UnhookWinEvent(foregroundHook);
    }

    [UnmanagedCallersOnly]
    static nint MouseProc(int code, nint wParam, nint lParam)
    {
        var self = current;
        if (code >= 0 && self is { measuring: true } && (((MouseHookData*)lParam)->Flags & 0x1) != 0)
            Interlocked.Increment(ref self.injectedMouse);
        return Native.CallNextHookEx(0, code, wParam, lParam);
    }

    [UnmanagedCallersOnly]
    static nint KeyboardProc(int code, nint wParam, nint lParam)
    {
        var self = current;
        if (code >= 0 && self is { measuring: true } && (((KeyboardHookData*)lParam)->Flags & 0x10) != 0)
        {
            Interlocked.Increment(ref self.injectedKeys);
            var data = (KeyboardHookData*)lParam;
            var entry = $"{self.clock.ElapsedMilliseconds} ms vk 0x{data->VirtualKey:X2} {((data->Flags & 0x80) != 0 ? "up" : "down")} in {Native.Describe(Native.GetForegroundWindow())}";
            lock (self.keyLog) self.keyLog.Add(entry);
        }
        return Native.CallNextHookEx(0, code, wParam, lParam);
    }

    [UnmanagedCallersOnly]
    static void ForegroundProc(nint hook, uint eventType, nint hwnd, int objectId, int childId, uint thread, uint time)
    {
        var self = current;
        if (self is not { measuring: true }) return;
        // The user's window coming back after a take is recorded too (how long the take lasted), never counted alone.
        if (hwnd == self.userWindow)
        {
            lock (self.foregroundChanges) if (self.foregroundChanges.Count > 0) self.foregroundChanges.Add($"{self.clock.ElapsedMilliseconds} ms back to the user's window");
            return;
        }
        var now = Native.GetForegroundWindow();
        var entry = $"{self.clock.ElapsedMilliseconds} ms {Native.Describe(hwnd)}" + (now == hwnd ? "" : $" (foreground read now: {Native.Describe(now)})");
        lock (self.foregroundChanges) self.foregroundChanges.Add(entry);
    }

    /// <summary>Starts measuring: the user's window must be in front and the cursor parked.</summary>
    public void Begin(nint user, NativePoint parkedAt)
    {
        userWindow = user;
        park = parkedAt;
        injectedMouse = 0;
        injectedKeys = 0;
        lock (keyLog) keyLog.Clear();
        lock (marks) marks.Clear();
        maxDistance = 0;
        lock (foregroundChanges) foregroundChanges.Clear();
        lock (sampledAway) sampledAway.Clear();
        deactivationsAtBegin = CoverWindow.Deactivations(user);
        measuring = true;
        sampler = new Thread(() =>
        {
            nint away = 0; long awaySince = 0;
            while (measuring)
            {
                var front = Native.GetForegroundWindow();
                if (front != user && front != away)
                {
                    if (away != 0) lock (sampledAway) sampledAway.Add($"{awaySince} ms {Native.Describe(away)} for {clock.ElapsedMilliseconds - awaySince} ms");
                    away = front; awaySince = clock.ElapsedMilliseconds;
                }
                else if (front == user && away != 0)
                {
                    lock (sampledAway) sampledAway.Add($"{awaySince} ms {Native.Describe(away)} for {clock.ElapsedMilliseconds - awaySince} ms");
                    away = 0;
                }
                if (Native.GetCursorPos(out var p))
                {
                    var distance = Math.Sqrt(Math.Pow(p.X - park.X, 2) + Math.Pow(p.Y - park.Y, 2));
                    if (distance > maxDistance) maxDistance = distance;
                }
                Thread.Sleep(2);
            }
            if (away != 0) lock (sampledAway) sampledAway.Add($"{awaySince} ms {Native.Describe(away)} until the end");
        }) { IsBackground = true, Name = "cursor sampler" };
        sampler.Start();
    }

    public Intrusion End()
    {
        measuring = false;
        sampler?.Join();
        Native.GetCursorPos(out var end);
        var foreground = Native.GetForegroundWindow();
        List<string> changes;
        lock (foregroundChanges) changes = [.. foregroundChanges];
        return new Intrusion(injectedMouse, injectedKeys, Math.Round(maxDistance, 1), end.X == park.X && end.Y == park.Y,
            changes, foreground == userWindow, Native.Describe(foreground), CoverWindow.Deactivations(userWindow) - deactivationsAtBegin, SampledAway);
    }

    public void Dispose()
    {
        measuring = false;
        if (threadId != 0) Native.PostThreadMessage(threadId, 0x0012, 0, 0);
        thread.Join(2000);
        ready.Dispose();
    }
}
