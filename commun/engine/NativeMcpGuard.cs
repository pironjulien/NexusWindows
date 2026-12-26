using System.Diagnostics;
using System.Text.Json;

// Independent lifecycle for the native MCP process: the existing stop/presence
// helper is a child, its event stream never appears on MCP stdout.
static class NativeMcpGuard
{
    static readonly Stopwatch Clock = Stopwatch.StartNew();
    static long lastPressUtc;
    static long lastInput; static bool ready; static string source = "unknown";
    [ThreadStatic] static bool active;
    [ThreadStatic] static long inputAtStart;
    public static IDisposable Start(string version)
    {
        var process = Process.Start(new ProcessStartInfo(Program.HelperExecutable, "--stop-guard " + version)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
        }) ?? throw new InvalidOperationException("Cannot start the native emergency-stop/presence guard");
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data == null) { ready = false; return; }
            try
            {
                using var data = JsonDocument.Parse(e.Data); var value = data.RootElement;
                var kind = value.TryGetProperty("event", out var k) ? k.GetString() : "";
                if (kind == "presence") { source = value.GetProperty("source").GetString() ?? "unknown"; Interlocked.Exchange(ref lastInput, Clock.ElapsedMilliseconds); ready = true; }
                else if (kind == "input") Interlocked.Exchange(ref lastInput, Clock.ElapsedMilliseconds);
                else if (kind == "press") Interlocked.Exchange(ref lastPressUtc, DateTime.UtcNow.Ticks);
            }
            catch (JsonException) { ready = false; }
        };
        process.BeginOutputReadLine(); process.BeginErrorReadLine();
        return new OwnedGuard(process);
    }
    // launch: the caller is a launch, whose message says that nothing was launched and what to do next.
    public static void WaitForPause(bool launch = false)
    {
        var timer = Stopwatch.StartNew();
        while (timer.ElapsedMilliseconds < 8000)
        {
            EmergencyStop.ThrowIfStopped();
            if (ready && source == "raw-input" && Clock.ElapsedMilliseconds - Interlocked.Read(ref lastInput) >= 1618) return;
            Thread.Sleep(50);
        }
        RequirePause(launch);
    }
    public static void RequirePause(bool launch = false)
    {
        if (!ready || source != "raw-input") throw new JulienActiveException(PauseRefusal(presenceKnown: false, launch));
        if (Clock.ElapsedMilliseconds - Interlocked.Read(ref lastInput) < 1618) throw new JulienActiveException(PauseRefusal(presenceKnown: true, launch));
    }
    // The cause comes first: the journal cuts a message at its first colon (« Native physical input deferred » alone).
    internal static string PauseRefusal(bool presenceKnown, bool launch) => (presenceKnown, launch) switch
    {
        (true, true) => "The user is typing or moving the mouse, nothing was launched; send the same launch again in a few seconds",
        (false, true) => "User presence is not known reliably, nothing was launched; this session does not read the keyboard and mouse: tell the user if it lasts, do not resend in a loop",
        (true, false) => "The user is typing or moving the mouse, native physical input deferred; observe later",
        (false, false) => "User presence is not known reliably, native physical input deferred; observe later",
    };
    public static IDisposable PhysicalScope()
    {
        RequirePause(); inputAtStart = Interlocked.Read(ref lastInput); active = true; return new Scope();
    }
    public static void CheckInterruption()
    {
        if (active && (!ready || Interlocked.Read(ref lastInput) != inputAtStart)) throw new JulienActiveException("The user took the mouse or keyboard back; input stopped, inspect before deciding anything else");
    }
    // Milliseconds since the user's last PHYSICAL input (Raw Input with a source device), or null when that is not known
    // reliably (guard not ready, or only GetLastInputInfo, which also counts other agents' injected input).
    public static long? PhysicalIdleMs => ready && source == "raw-input" ? Clock.ElapsedMilliseconds - Interlocked.Read(ref lastInput) : null;
    // Moment of the user's last PHYSICAL input, compared before and after a step; null when not known reliably.
    public static long? PhysicalInputStamp => ready && source == "raw-input" ? Interlocked.Read(ref lastInput) : null;
    // Last key or mouse button pressed since this engine started, injected input included; null when none was seen.
    public static DateTime? LastPressUtc => Interlocked.Read(ref lastPressUtc) is > 0 and var ticks ? new DateTime(ticks, DateTimeKind.Utc) : null;
    public static bool UserResumed => active && (!ready || Interlocked.Read(ref lastInput) != inputAtStart);
    sealed class Scope : IDisposable { public void Dispose() => active = false; }
    sealed class OwnedGuard(Process process) : IDisposable
    {
        public void Dispose()
        {
            try { process.StandardInput.Close(); if (!process.WaitForExit(1000)) process.Kill(); } catch (InvalidOperationException) { }
            process.Dispose(); ready = false;
        }
    }
}
