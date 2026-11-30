using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

// Shared emergency stop (shared protocol emergency-stop.md). A NEW version of `stop` (write time + content)
// younger than HoldSeconds freezes every desktop action of this process for the remaining time. The stop is latched
// in memory on a monotonic clock: deleting the file or moving the wall clock never lifts it; only time does.
sealed class EmergencyStopException(string message) : InvalidOperationException(message);

static partial class EmergencyStop
{
    public const double HoldSeconds = 120;
    const int HeartbeatMs = 3000, WatchMs = 200;
    static readonly object Gate = new();
    static readonly Stopwatch Clock = Stopwatch.StartNew();
    static double latchedUntil; // Clock seconds; never moves backwards.
    static string? seen;
    static Timer? watcher;

    // NEXUS_SHARED_HOME is for tests only: they must never write the real %USERPROFILE%\.nexus\stop.
    public static bool TestDirectory => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NEXUS_SHARED_HOME"));
    public static string Directory => TestDirectory
        ? Environment.GetEnvironmentVariable("NEXUS_SHARED_HOME")!
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nexus");
    static string StopFile => Path.Combine(Directory, "stop");
    static string OwnerFile => Path.Combine(Directory, "stop.owner");

    static void Latch(double seconds)
    {
        lock (Gate) latchedUntil = Math.Max(latchedUntil, Clock.Elapsed.TotalSeconds + seconds);
    }

    public static double RemainingSeconds()
    {
        try
        {
            var info = new FileInfo(StopFile);
            if (info.Exists)
            {
                var write = info.LastWriteTimeUtc;
                var version = write.Ticks + ":" + Convert.ToBase64String(SHA256.HashData(File.ReadAllBytes(StopFile)));
                bool fresh;
                lock (Gate) { fresh = version != seen; seen = version; }
                if (fresh)
                {
                    var left = Math.Clamp(HoldSeconds - (DateTime.UtcNow - write).TotalSeconds, 0, HoldSeconds);
                    if (left > 0) Latch(left);
                }
            }
        }
        catch (IOException) { } // Missing or unreadable: the latch already set still holds.
        catch (UnauthorizedAccessException) { }
        lock (Gate) return Math.Max(latchedUntil - Clock.Elapsed.TotalSeconds, 0);
    }

    // English by default, French when the Windows display language is French; never a person's name (public product).
    public static string Message(double remaining, System.Globalization.CultureInfo? culture = null)
    {
        var seconds = Math.Ceiling(remaining);
        return (culture ?? System.Globalization.CultureInfo.CurrentUICulture).TwoLetterISOLanguageName == "fr"
            ? $"Arrêt d'urgence demandé par l'utilisateur (Ctrl+Alt+Maj+Échap) : plus aucune action pendant encore {seconds} s ; ne pas contourner. " +
              "Attendre ses instructions dans la conversation ; une action refusée ainsi ne doit jamais être rejouée."
            : $"Emergency stop requested by the user (Ctrl+Alt+Shift+Esc): no more actions for another {seconds} s; do not work around it. " +
              "Wait for their instructions in the conversation; an action refused this way must never be replayed.";
    }

    // Checkpoint before every desktop action (input, foreground, UIA pattern). Observations never call it.
    public static void ThrowIfStopped()
    {
        var left = RemainingSeconds();
        if (left > 0) throw new EmergencyStopException(Message(left));
        RequestCancellation.ThrowIfCancelled();
    }

    // Long-lived processes re-read the file even while idle, so a deletion between two requests cannot lift it.
    public static void Watch()
    {
        RemainingSeconds();
        watcher ??= new Timer(_ => { try { RemainingSeconds(); } catch { } }, null, WatchMs, WatchMs);
    }

    // ---- Hotkey guard (--stop-guard): lives as long as its client keeps stdin open. ----
    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint vk);
    [LibraryImport("user32.dll")] private static partial int GetMessageW(out Msg msg, nint hwnd, uint min, uint max);
    [LibraryImport("user32.dll")] private static partial nuint SetTimer(nint hwnd, nuint id, uint ms, nint callback);
    [StructLayout(LayoutKind.Sequential)] struct Msg { public nint Hwnd; public uint Message; public nuint WParam; public nint LParam; public uint Time; public int X, Y; }
    const uint ModAlt = 0x1, ModControl = 0x2, ModShift = 0x4, ModNoRepeat = 0x4000, VkEscape = 0x1B, WmHotkey = 0x312, WmTimer = 0x113;
    const int HotkeyId = 0x4E58; // "NX"
    static readonly object Output = new();

    internal static void Emit(object value)
    {
        lock (Output) { Console.WriteLine(EngineJson.Serialize(value)); Console.Out.Flush(); }
    }

    public static int Guard(string version)
    {
        Watch();
        // The user's presence (Raw Input, read only): the same long-lived process, independent of the hotkey.
        Presence.Start(Emit);
        var thread = new Thread(() => HotkeyLoop(version)) { IsBackground = true, Name = "nexus-stop-hotkey" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        // EOF (client closed or died) ends the guard. "press" simulates the hotkey for tests in a test directory.
        // "busy <hwnd>" / "idle": "agent at work" logo during the session's actions (BusyIndicator.cs).
        string? line;
        while ((line = Console.ReadLine()) != null)
        {
            var command = line.Trim();
            if (command == "press" && TestDirectory) Pressed();
            else if (command.StartsWith("busy", StringComparison.Ordinal))
                BusyIndicator.Busy(long.TryParse(command.AsSpan(4).Trim(), out var hwnd) ? (nint)hwnd : 0);
            else if (command == "idle") BusyIndicator.Idle();
        }
        return 0;
    }

    static void HotkeyLoop(string version)
    {
        if (TestDirectory)
        {
            // A guard pointed at a test directory must not take the real hotkey from the other agents.
            Emit(new EmergencyStopHotkeyLoopJson(@event: "hotkey", state: "disabled"));
            return;
        }
        var reported = false;
        while (!RegisterHotKey(0, HotkeyId, ModControl | ModAlt | ModShift | ModNoRepeat, VkEscape))
        {
            if (!reported) { Emit(new EmergencyStopHotkeyLoopJson2(@event: "hotkey", state: "retrying", error: Marshal.GetLastWin32Error())); reported = true; }
            Thread.Sleep(HeartbeatMs); // Held by another agent: take over when it stops.
        }
        Emit(new EmergencyStopHotkeyLoopJson(@event: "hotkey", state: "owned"));
        Heartbeat(version);
        SetTimer(0, 0, HeartbeatMs, 0);
        while (GetMessageW(out var msg, 0, 0, 0) > 0)
        {
            if (msg.Message == WmHotkey && msg.WParam == HotkeyId) Pressed();
            else if (msg.Message == WmTimer) Heartbeat(version);
        }
    }

    static void Heartbeat(string version)
    {
        try
        {
            System.IO.Directory.CreateDirectory(Directory);
            File.WriteAllText(OwnerFile, EngineJson.Serialize(new EmergencyStopHeartbeatJson(owner: "NexusWindows", pid: Environment.ProcessId, version: version, ts: Now())));
        }
        catch (IOException) { } // A missed beat makes the others report the stop as unavailable, which stays honest.
        catch (UnauthorizedAccessException) { }
    }

    // Latch locally BEFORE writing the file (which warns the other agents), then tell the client on stdout.
    static void Pressed()
    {
        Latch(HoldSeconds);
        string? failure = null;
        try
        {
            System.IO.Directory.CreateDirectory(Directory);
            File.WriteAllText(StopFile, EngineJson.Serialize(new EmergencyStopPressedJson(
                by: "NexusWindows", pid: Environment.ProcessId, at: Now(), hold_s: HoldSeconds,
                nonce: Convert.ToHexString(RandomNumberGenerator.GetBytes(6)).ToLowerInvariant()
            )));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { failure = error.Message; }
        // The client latches on this line even when the file could not be written.
        Emit(new EmergencyStopPressedJson2(@event: "stop", hold_s: HoldSeconds, written: failure == null, error: failure));
    }

    static double Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
}

// MCP cancellation (notifications/cancelled) of the running request: read by the stdin reader thread while the request
// runs (McpServer.Run), then seen at each STOP guard as a stop, never a replay (unknown outcome if an input already
// left). Contract of NexusClaude's former Python worker.
static class RequestCancellation
{
    static readonly object Gate = new();
    static string? running;
    static bool cancelled;

    // Requests read from stdin and still waiting behind the running one, and those of them the client cancelled: such a
    // request starts cancelled. Its cancellation was dropped and it ran in full, input included. Only a waiting request
    // is remembered: a late cancellation of a finished one never reaches a later request that reuses its id.
    static readonly HashSet<string> queued = [], cancelledWhileQueued = [];

    public static void Queued(string? requestId) { if (requestId != null) lock (Gate) queued.Add(requestId); }
    public static void Begin(string? requestId)
    {
        lock (Gate)
        {
            running = requestId;
            if (requestId != null) queued.Remove(requestId);
            cancelled = requestId != null && cancelledWhileQueued.Remove(requestId);
        }
    }
    public static void End() { lock (Gate) { running = null; cancelled = false; } }

    // True when the notification targeted the running request (JSON-RPC id compared in its JSON form).
    public static bool Cancel(string? requestId)
    {
        lock (Gate)
        {
            if (requestId == null) return false;
            if (requestId != running)
            {
                if (queued.Contains(requestId)) cancelledWhileQueued.Add(requestId);
                return false;
            }
            cancelled = true;
            return true;
        }
    }

    public static void ThrowIfCancelled()
    {
        bool hit;
        lock (Gate) hit = cancelled;
        if (hit) throw new EmergencyStopException("Request cancelled by the MCP client (notifications/cancelled): stopped, nothing replayed");
    }
}
