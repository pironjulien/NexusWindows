using System.Diagnostics;
using System.Text.Json.Nodes;

// The foreground during a launch and after it. A new process may come in front on its own, late: Edge's first window
// came in front about 0.8 s after it showed, with the launch already returned (14/12/2026). The launch watches the
// foreground from its dispatch until its windows have been quiet for a while, gives it back to the window the user had
// each time it was taken (unless the user acted meanwhile: their choice wins), and says what it saw.
sealed class LaunchForegroundWatch(nint noted, uint input)
{
    readonly nint user = noted;
    // After the launched window is attributed, the launch keeps watching this long after the last time the foreground
    // was taken (Edge's late activation came 0.8 s after its window showed), within a hard bound.
    public const int QuietMs = 2000, MaxTailMs = 6000;
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly JsonArray events = [];
    string state = "not-taken";
    long lastTakenMs = -1;
    bool userActed;
    nint lastSeen;
    string? lastGiveBack; // of the current take

    public string Returned => state;
    public long LastTakenMs => lastTakenMs;

    // One look at the foreground: a window other than the user's is given back, once per take.
    public void Tick()
    {
        if (userActed) return;
        var probe = Win32.Probe();
        if (probe.LastInput != input)
        {
            userActed = true;
            if (state is "taken") state = "kept-by-user";
            events.Add((JsonNode)new JsonObject { ["ms"] = clock.ElapsedMilliseconds, ["event"] = "user input: nothing more is given back" });
            return;
        }
        var front = probe.Foreground;
        if (front == 0 || front == user) { lastSeen = front; return; }
        Taken(front);
        GaveBack(ForegroundReturn.GiveBack(user, front, input, sameProcess: true));
    }

    internal void Taken(nint front)
    {
        if (front != lastSeen)
        {
            lastTakenMs = clock.ElapsedMilliseconds; lastGiveBack = null;
            events.Add((JsonNode)new JsonObject { ["ms"] = lastTakenMs, ["event"] = "taken", ["by"] = Describe(front) });
        }
        lastSeen = front;
    }

    // The state is that of the last take; a give-back still impossible is tried again at each look, but said once.
    internal void GaveBack(string result)
    {
        if (result is "restored") { state = "restored"; lastSeen = user; }
        else if (result is "kept-by-user") { userActed = true; state = "kept-by-user"; }
        else if (result is not "not-taken") state = result;
        else if (state is not "restored") state = "taken"; // the user's window came back by itself
        if (result == lastGiveBack) return;
        lastGiveBack = result;
        events.Add((JsonNode)new JsonObject { ["ms"] = clock.ElapsedMilliseconds, ["event"] = "give back: " + result });
    }

    // Watches until the foreground has been quiet for QuietMs since the window was attributed or since it was last taken.
    public void Tail()
    {
        var tail = Stopwatch.StartNew();
        while (tail.ElapsedMilliseconds < MaxTailMs && !userActed)
        {
            var since = lastTakenMs < 0 ? tail.ElapsedMilliseconds : Math.Min(tail.ElapsedMilliseconds, clock.ElapsedMilliseconds - lastTakenMs);
            if (since >= QuietMs) break;
            Tick();
            Thread.Sleep(25);
        }
        Tick();
    }

    // What the launch saw, for its answer: never taken, taken and given back, kept by the user, or not given back.
    public JsonObject Report()
    {
        var front = Win32.GetForegroundWindow();
        var summary = events.Count == 0 ? "never taken: the user's window stayed in front"
            : userActed ? "the user acted during the launch: their foreground was left as they chose"
            : front == user ? "taken by the launched application and given back to the user's window"
            : "taken by the launched application and NOT given back (" + state + ")";
        return new JsonObject { ["summary"] = summary, ["userWindowInFront"] = front == user, ["events"] = events.DeepClone() };
    }

    static string Describe(nint hwnd)
    {
        var pid = Win32.ProcessOf(hwnd);
        string name;
        try { using var process = Process.GetProcessById((int)pid); name = process.ProcessName; }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException) { name = "?"; }
        return name + " [" + Win32.ClassName(hwnd) + "]";
    }
}
