// Independent observer of the user's input devices during a trial. It does not trust any tool's report:
// - low-level mouse and keyboard hooks count injected events (SendInput / mouse_event / keybd_event carry the
//   LLMHF_INJECTED / LLKHF_INJECTED flag; posted window messages and UI Automation patterns do not reach these hooks);
// - the real cursor is sampled every 2 ms and compared with where the bench parked it;
// - every foreground change is recorded (EVENT_SYSTEM_FOREGROUND), and the foreground is read again at the end.
using System.Diagnostics;

namespace NexusCompare;

internal sealed record Intrusion(
    int InjectedMouseEvents, int InjectedKeyEvents, double MaxCursorDistance, bool CursorBackAtPark,
    List<string> ForegroundChanges, bool ForegroundKept, string ForegroundAtEnd)
{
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
        if (self is not { measuring: true } || hwnd == self.userWindow) return;
        var entry = $"{self.clock.ElapsedMilliseconds} ms {Native.Describe(hwnd)}";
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
        measuring = true;
        sampler = new Thread(() =>
        {
            while (measuring)
            {
                if (Native.GetCursorPos(out var p))
                {
                    var distance = Math.Sqrt(Math.Pow(p.X - park.X, 2) + Math.Pow(p.Y - park.Y, 2));
                    if (distance > maxDistance) maxDistance = distance;
                }
                Thread.Sleep(2);
            }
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
            changes, foreground == userWindow, Native.Describe(foreground));
    }

    public void Dispose()
    {
        measuring = false;
        if (threadId != 0) Native.PostThreadMessage(threadId, 0x0012, 0, 0);
        thread.Join(2000);
        ready.Dispose();
    }
}
