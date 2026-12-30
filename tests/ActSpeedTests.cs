// Bench of 16/12/2026: Cua Driver 0.76.3 ticked a WPF check box, picked a WPF list item and ran a WPF menu command
// faster than NexusWindows 3.20.9 (372, 467 and 302 ms against 429, 488 and 442 ms), without reading anything back.
// The time went to waits and reads that proved nothing more: the window read again a moment after it was read, the
// act's final observation reading the window once more after its settle had just read it, a blind 30 ms after every
// gesture while the step read the window back anyway, Thread.Sleep rounding 4 or 5 ms up to 15.6 ms, a 50 ms step to
// see a WPF menu open, and the menu searched one cross-process call per element. Each check below fails if one returns.
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class ActSpeedTests
{
    [Fact]
    public void The_settle_starts_from_the_proof_read_and_reads_the_window_once_more()
    {
        var reads = 0;
        var proof = "same";
        var clock = Stopwatch.StartNew();
        Assert.True(McpServer.WaitWindowSettled<string>(() => { reads++; return "same"; }, s => s, McpServer.SettleCapMs, proof, Stopwatch.GetTimestamp(), out var last));
        Assert.Equal(1, reads);
        Assert.Equal("same", last);
        // The 50 ms between the two readings are kept: that is what "settled" means.
        Assert.InRange(clock.ElapsedMilliseconds, McpServer.SettleGapMs - 2, McpServer.SettleGapMs + 60);
    }

    [Fact]
    public void A_proof_read_older_than_the_cap_is_read_again()
    {
        var reads = 0;
        var old = Stopwatch.GetTimestamp() - Stopwatch.Frequency; // a second ago
        Assert.True(McpServer.WaitWindowSettled<string>(() => { reads++; return "same"; }, s => s, McpServer.SettleCapMs, "same", old, out _));
        Assert.Equal(2, reads);
    }

    [Fact]
    public void The_settle_returns_the_window_as_it_settled()
    {
        var readings = new Queue<string>(["changed", "final", "final"]);
        Assert.True(McpServer.WaitWindowSettled<string>(() => readings.Dequeue(), s => s, McpServer.SettleCapMs, "proof", Stopwatch.GetTimestamp(), out var last));
        Assert.Equal("final", last);
        Assert.Empty(readings);
    }

    [Fact]
    public void A_wait_of_a_few_milliseconds_lasts_what_it_says()
    {
        // Thread.Sleep(3) lasts 15.6 ms with the default system timer: ten of them, 156 ms.
        var clock = Stopwatch.StartNew();
        for (var i = 0; i < 10; i++) Win32.Wait(TimeSpan.FromMilliseconds(3));
        Assert.InRange(clock.ElapsedMilliseconds, 29, 120);
    }

    [Fact]
    public void The_foreground_watch_waits_only_what_is_left_of_it_after_the_read_back()
    {
        var state = new McpServer.SessionState("claude");
        var front = Win32.GetForegroundWindow();
        state.BoundWindow = ((long)front, "", "", 0);
        static JsonObject Outcome(long before, long from) => new()
        {
            ["foregroundTaken"] = false, ["foreground"] = new JsonObject { ["before"] = before, ["after"] = before, ["watchFrom"] = from },
        };
        // The read back already took longer than the watch: no wait at all.
        var outcome = Outcome((long)front, Stopwatch.GetTimestamp() - Stopwatch.Frequency / 10);
        var clock = Stopwatch.StartNew();
        var result = McpServer.FinishForegroundWatch(state, outcome, new JsonObject { ["foregroundTaken"] = false });
        Assert.True(clock.ElapsedMilliseconds < 15, $"{clock.ElapsedMilliseconds} ms");
        Assert.False(result["foregroundTaken"]!.GetValue<bool>());
        Assert.Null(outcome["foreground"]!["watchFrom"]); // finished once
        // Right after the gesture: the whole 30 ms are still watched.
        outcome = Outcome((long)front, Stopwatch.GetTimestamp());
        clock.Restart();
        McpServer.FinishForegroundWatch(state, outcome, new JsonObject { ["foregroundTaken"] = false });
        Assert.InRange(clock.ElapsedMilliseconds, Program.ActivationWatchMs - 2, Program.ActivationWatchMs + 40);
        // A window of the target's process in front that was not there before the gesture: taken.
        if (front != 0)
        {
            outcome = Outcome(1, Stopwatch.GetTimestamp() - Stopwatch.Frequency);
            Assert.True(McpServer.FinishForegroundWatch(state, outcome, new JsonObject { ["foregroundTaken"] = false })["foregroundTaken"]!.GetValue<bool>());
        }
    }

    internal sealed class SpeedLab : IDisposable
    {
        readonly Process process;
        public readonly long Window;
        readonly List<string> events = [];
        public SpeedLab(string script = "wpf_speed_lab.ps1")
        {
            var start = new ProcessStartInfo("powershell.exe") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = new System.Text.UTF8Encoding(false) };
            foreach (var argument in new[] { "-NoProfile", "-STA", "-ExecutionPolicy", "Bypass", "-File",
                Path.Combine(TestEnvironment.RepositoryRoot, "tests", "fixtures", script) })
                start.ArgumentList.Add(argument);
            process = Process.Start(start)!;
            var ready = process.StandardOutput.ReadLineAsync();
            Assert.True(ready.Wait(TimeSpan.FromSeconds(60)) && ready.Result is not null, script + " did not start");
            Window = JsonNode.Parse(ready.Result!)!["top"]!.GetValue<long>();
            new Thread(() => { while (process.StandardOutput.ReadLine() is { } line) lock (events) events.Add(line); }) { IsBackground = true }.Start();
        }
        public int Count(string evt) { lock (events) return events.Count(e => e.Contains($"\"{evt}\"", StringComparison.Ordinal)); }
        public void Dispose() { try { process.Kill(true); } catch (InvalidOperationException) { } process.Dispose(); }
    }

    static JsonObject Structured(JsonNode reply) => SelfTest.Data(reply);

    [Fact]
    public void A_wpf_submenu_that_closed_again_is_opened_once_more()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        Assert.SkipWhen(DisplayState.IsNotShown(), DisplayState.NotShown);
        using var lab = new SpeedLab();
        using var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
        server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "submenu-test", version = "1" } });
        var look = Structured(server.Rpc("tools/call", new { name = "look", arguments = new { window = lab.Window } }));
        var reply = Structured(server.Rpc("tools/call", new { name = "act", arguments = new { window = lab.Window, observation = look["observation"]!.GetValue<string>(), steps = new[] { new { kind = "menu", path = "Shy > Once" } }, fallback = false } }));
        for (var wait = Stopwatch.StartNew(); lab.Count("once") == 0 && wait.ElapsedMilliseconds < 2000;) Thread.Sleep(10);
        Assert.Equal(1, lab.Count("closed itself"));
        Assert.True(lab.Count("once") == 1, reply.ToJsonString());
    }

    // An act of one background step reads the window three times (before the gesture, its proof, the settle), waits the
    // settle's 50 ms, and the gesture itself: at most three looks' worth of reads + 50 ms + 60 ms for the gesture and
    // the answer. The best of seven runs on both sides keeps the load of the machine out of the comparison, and a task
    // over the bound is measured again, three times at most, for the moments another program loads the PC (16/12/2026: a
    // Windows Sandbox starting beside the suite, menu 242 ms against 209 ms, 145 ms against 185 ms alone). Measured on
    // 16/12/2026 with the release engines: 3.20.9 (6 to 7 reads, 80 to 130 ms of fixed waits) 213 to 216 ms for the
    // check box against a bound of 182 to 188 ms (24 to 26 ms looks), refused; 3.20.10 137 ms against 179 ms.
    [Fact]
    public void A_wpf_check_box_list_item_and_menu_command_take_three_reads_and_the_settle()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        // With the screens asleep WPF does not render, and its menu's popup settles late: measured on 17/12/2026, the
        // suite's menu act took 256 to 363 ms against a 176 ms bound on every run from 01:00 to 07:39 (screens asleep),
        // then 4 runs out of 4 passed on the same sources once the screens were on; the 3.20.11 and 3.20.12 release
        // engines alone did the menu in 139 to 141 ms. A time measured without rendering says nothing of the user's.
        Assert.SkipWhen(DisplayState.IsOff(), "Screens asleep: WPF does not render and its menu settles late; measure while the screens are on.");
        Assert.SkipWhen(DisplayState.IsNotShown(), DisplayState.NotShown);
        using var lab = new SpeedLab();
        using var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
        server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "speed-test", version = "1" } });
        var window = lab.Window;
        var tasks = new (string Name, Func<int, object> Step, Func<int, string> Event)[]
        {
            ("check", i => new { kind = i % 2 == 0 ? "check" : "uncheck", target = "Option" }, i => i % 2 == 0 ? "check" : "uncheck"),
            ("list", i => new { kind = "click", target = i % 2 == 0 ? "Bravo" : "Alpha" }, i => i % 2 == 0 ? "select Bravo" : "select Alpha"),
            ("menu", _ => new { kind = "menu", path = "File > Action" }, _ => "menu"),
        };
        var slow = new List<string>();
        foreach (var (name, step, evt) in tasks)
        for (int attempt = 1, i = 0; attempt <= 3; attempt++)
        {
            var looks = new List<long>(); var acts = new List<long>();
            // i goes on from one measure to the next: seven gestures end on the state of the first, and a second measure
            // that started at 0 again asked for a state already there (« = », no input), a failure on every loaded PC.
            for (var run = 0; run < 7; run++, i++)
            {
                var seen = lab.Count(evt(i));
                var clock = Stopwatch.StartNew();
                var look = Structured(server.Rpc("tools/call", new { name = "look", arguments = new { window } }));
                looks.Add(clock.ElapsedMilliseconds);
                clock.Restart();
                var reply = Structured(server.Rpc("tools/call", new { name = "act", arguments = new { window, observation = look["observation"]!.GetValue<string>(), steps = new[] { step(i) }, fallback = false } }));
                acts.Add(clock.ElapsedMilliseconds);
                var first = reply["steps"]!.AsArray()[0]!.AsObject();
                // A menu command is acknowledged by its Invoked event, its effect not read back: « ~ » since 16/12/2026.
                Assert.True(first["status"]!.GetValue<string>() == "verified" || name == "menu" && first["status"]!.GetValue<string>() == "sent-unconfirmed" &&
                    first["message"]!.GetValue<string>().Contains("not read back", StringComparison.Ordinal), $"{name}: {first.ToJsonString()}");
                Assert.Equal("background:uia", first["technique"]!.GetValue<string>());
                Assert.False(first["foregroundTaken"]!.GetValue<bool>());
                Assert.NotNull(reply["observation"]); // the act still returns the settled window
                for (var wait = Stopwatch.StartNew(); lab.Count(evt(i)) == seen && wait.ElapsedMilliseconds < 2000;) Thread.Sleep(10);
                Assert.True(lab.Count(evt(i)) == seen + 1, $"{name}: the application did not see « {evt(i)} » exactly once");
            }
            var bound = 3 * looks.Min() + McpServer.SettleGapMs + 60;
            if (acts.Min() <= bound && Environment.GetEnvironmentVariable("NEXUS_TEST_SPEED_REPORT") != "1") break;
            if (attempt == 3 || acts.Min() <= bound)
            {
                slow.Add($"{name}: best act {acts.Min()} ms, bound {bound} ms (best look {looks.Min()} ms; acts {string.Join(", ", acts)})");
                break;
            }
        }
        Assert.True(slow.Count == 0, string.Join("\n", slow));
    }
}
