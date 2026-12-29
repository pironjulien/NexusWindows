// What the engine keeps between two calls when one of them goes wrong: a target closed by its own gesture, a look that
// fails, a routine learned again, a Steam client that quit, a check made before the foreground. No window is shown to the user.
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class ClosedTargetAndRoutineMemoryTests
{
    const string ChildVariable = "NEXUS_TEST_ROUTINE_MEMORY";

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern nint CreateWindowExW(uint exStyle, string cls, string title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool DestroyWindow(nint window);

    // Escape or OK closes the dialog, Windows activates its owner: the user's window is given back from that one.
    [Fact]
    public void A_dialog_closed_by_its_own_gesture_is_given_back_from_the_window_that_took_its_place()
    {
        var owner = CreateWindowExW(0, "STATIC", "owner", 0, 0, 0, 10, 10, 0, 0, 0, 0);
        var dialog = CreateWindowExW(0, "STATIC", "dialog", 0, 0, 0, 10, 10, owner, 0, 0, 0);
        try
        {
            var pid = (uint)Environment.ProcessId; var birth = Program.ProcessStartedUtc(pid);
            Assert.Equal(dialog, ForegroundReturn.AfterClosing(dialog, pid, birth, owner)); // still there
            DestroyWindow(dialog);
            Assert.Equal(owner, ForegroundReturn.AfterClosing(dialog, pid, birth, owner));
            // Another application in front, or a process that only reused the number: nothing is taken from it.
            Assert.Equal(dialog, ForegroundReturn.AfterClosing(dialog, pid + 4, birth, owner));
            Assert.Equal(dialog, ForegroundReturn.AfterClosing(dialog, pid, "2026-01-01T00:00:00.0000000Z", owner));
            Assert.Equal(dialog, ForegroundReturn.AfterClosing(dialog, pid, null, owner));
            Assert.Equal(dialog, ForegroundReturn.AfterClosing(dialog, pid, birth, 0));
        }
        finally { DestroyWindow(dialog); DestroyWindow(owner); }
    }

    static McpServer.SessionState State() => new(GardeFous.CurrentAgent) { BoundWindow = (100, "process:nexus-memory-fixture.exe", "Fixture", 1) };

    static JsonObject Window(string value)
    {
        var elements = new JsonArray(JsonNode.Parse("""{"index":0,"depth":0,"role":"window","name":"Fixture","runtimeId":[1],"ancestors":[],"visible":true}"""));
        for (var i = 1; i < 8; i++)
            elements.Add(new JsonObject { ["index"] = i, ["depth"] = 1, ["role"] = "edit", ["name"] = "Field " + i, ["value"] = i == 3 ? value : "same", ["runtimeId"] = new JsonArray(1, i), ["ancestors"] = new JsonArray(0), ["visible"] = true });
        return new JsonObject { ["ok"] = true, ["processStartedUtc"] = "start", ["revision"] = "1", ["elements"] = elements, ["frame"] = new JsonObject { ["left"] = 0, ["top"] = 0, ["width"] = 400, ["height"] = 300 } };
    }

    [Fact]
    public void A_look_that_failed_leaves_its_changes_to_be_told_by_the_next_one()
    {
        var state = State();
        string Look(string value, string? routine = null)
        {
            var args = new JsonObject { ["show"] = value == "before" ? "elements" : "changes" };
            if (routine != null) args["routine_info"] = routine;
            return McpServer.ObserveCompatibleNative(state, args, false, fresh: Window(value))["content"]![0]!["text"]!.GetValue<string>();
        }
        Look("before");
        Assert.Contains("Routine not found", Assert.Throws<InvalidOperationException>(() => Look("after", routine: "absent")).Message);
        Assert.Contains("\"after\"", Look("after"));
        Assert.Contains("No visible element change", Look("after"));
    }

    // act(foreground:true) checks its steps before the lease: a text without a target went to the field of a later step.
    [Fact]
    public void The_check_before_the_foreground_keeps_the_field_typed_into()
    {
        var state = State();
        state.CurrentObservation = EngineJson.SerializeToElement(Window("text"));
        var field = new JsonObject { ["role"] = "edit", ["name"] = "Field 1" };
        state.RetainedFocus = field.DeepClone().AsObject();
        var act = JsonNode.Parse("""{"foreground":true,"steps":[{"do":"type","text":"hello"},{"do":"click","target":"Field 5"}]}""")!.AsObject();
        Assert.ThrowsAny<InvalidOperationException>(() => McpServer.CheckStructureSinceLook(state, act)); // the fixture's window does not exist
        Assert.Equal(field.ToJsonString(), state.RetainedFocus?.ToJsonString());
    }

    [Fact]
    public void A_steam_client_that_quit_no_longer_refuses_every_window()
    {
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/d /q /k") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true };
        using var steam = Process.Start(start)!;
        try
        {
            var birth = steam.StartTime.ToUniversalTime().Ticks;
            var identity = new McpServer.ClaudeSteamIdentity(start.FileName, [(steam, birth)]);
            var lease = new McpServer.ClaudeDevtoolsLease(steam, start.FileName, 1, null, identity);
            var state = State();
            McpServer.ClaudeOwnedLaunches.GetValue(state, _ => new McpServer.ClaudeLaunchLeases()).Items.Add(lease);
            // Still running under an identity that no longer matches: refused.
            Assert.False(lease.Ended);
            Assert.Throws<ActionRefusedException>(() => McpServer.GuardClaudeDevtools(state));
            steam.Kill(); Assert.True(steam.WaitForExit(10_000));
            McpServer.GuardClaudeDevtools(state);
            Assert.Null(McpServer.ClaudeLease(state));
            Assert.Throws<ActionRefusedException>(lease.Check);
        }
        finally { if (!steam.HasExited) steam.Kill(); }
    }

    [Fact]
    public void Routines_held_a_moment_by_another_session_are_waited_for()
    {
        const string app = "process:nexus-lock-fixture.exe";
        var memory = new McpServer.NativeRoutineMemory("claude", app);
        Assert.Empty(memory.List());
        var path = Path.Combine(Environment.GetEnvironmentVariable("NEXUS_WINDOWS_HOME")!, "routines", Routines.Digest(Routines.ApplicationKey(app)) + ".json.lock");
        Assert.True(File.Exists(path));
        var other = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        using (new Timer(_ => other.Dispose(), null, 150, Timeout.Infinite)) Assert.Empty(memory.List());
        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) Assert.Throws<IOException>(() => memory.List()); // never without end
    }

    [Fact]
    public void A_forgotten_routine_leaves_no_failure_behind()
    {
        var state = State(); var key = McpServer.ReviewKey(state.BoundWindow!.Value.App, "save");
        state.FailedRoutines.Add(key); state.ReviewedRoutines[key] = "stamp";
        McpServer.ActNative(state, new JsonObject { ["operation"] = "forget", ["routine"] = "save" }, false);
        Assert.Empty(state.FailedRoutines); Assert.Empty(state.ReviewedRoutines);
    }

    [Fact]
    public void A_routine_is_reviewed_only_when_shown_and_runs_once_learned_again()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        var answer = OtherDesktop.Run(typeof(ClosedTargetAndRoutineMemoryTests), nameof(Child_on_the_other_desktop), ChildVariable);
        var all = answer.ToJsonString();
        Assert.True(answer["learned"].S() == "success", all);
        Assert.True(answer["other"].S() == "success" && answer["failed"].S() is "failed" or "unverified", all);
        Assert.True(answer["saved"]!.GetValue<bool>() && !answer["unsaved"]!.GetValue<bool>(), all); // the image could be read: only its destination failed
        Assert.True(answer["imageKept"].B() && answer["regionKept"].B(), all); // points still land in the image the AI saw
        Assert.True(answer["unreviewed"].S().Contains("needs review", StringComparison.Ordinal), all);
        Assert.True(answer["again"].S() == "success", all);
        Assert.True(answer["replayed"].S() == "success", all);
    }

    // Does nothing in a normal run: only the test above starts it, on its own desktop.
    [Fact]
    public void Child_on_the_other_desktop()
    {
        if (Environment.GetEnvironmentVariable(ChildVariable) is not { Length: > 0 } report) return;
        using var lab = new ActSpeedTests.SpeedLab("wpf_combo_lab.ps1");
        using var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
        server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "routine-test", version = "1" } });
        JsonNode Look(string? output = null, string? routine = null)
        {
            var arguments = new Dictionary<string, object> { ["window"] = lab.Window };
            if (output != null) arguments["output_path"] = output;
            if (routine != null) arguments["routine_info"] = routine;
            return server.Rpc("tools/call", new { name = "look", arguments });
        }
        // The routine chooses Zone 5 or, learned again, Zone 7; its parameter is the value expected afterwards.
        string Act(string? learn, string? expected)
        {
            Look();
            var selector = new { role = "combobox", name = "Zones" };
            var arguments = new Dictionary<string, object> { ["window"] = lab.Window, ["fallback"] = false };
            if (expected != null) arguments["params"] = new { expected };
            if (learn != null) arguments["steps"] = new[] { new { kind = "select", selector, option = learn, expect = new { selector, field = "value", equals = expected == null ? learn : "{{expected}}" } } };
            if (expected != null) arguments[learn != null ? "remember" : "routine"] = "zone";
            var reply = server.Rpc("tools/call", new { name = "act", arguments });
            return reply["result"]?["isError"]?.GetValue<bool>() == true ? reply["result"]!["content"]![0]!["text"]!.GetValue<string>() : SelfTest.Data(reply)["status"]!.GetValue<string>();
        }
        var folder = Directory.CreateDirectory(Path.Combine(TestEnvironment.SharedHome, "routine-review")).FullName;
        var file = Path.Combine(folder, "file"); File.WriteAllText(file, "not a folder");
        var result = new JsonObject { ["learned"] = Act("Zone 5", "Zone 5"), ["other"] = Act("Zone 9", null), ["failed"] = Act(null, "Nowhere") };
        Look(Path.Combine(folder, "image.png")); result["saved"] = Directory.GetFiles(folder, "image.*").Length == 1;
        result["unsaved"] = Look(Path.Combine(file, "image.png"), routine: "zone")["result"]?["isError"]?.GetValue<bool>() != true;
        // A zoom that could not be given back never becomes the image that points are read in.
        var state = new McpServer.SessionState("claude");
        void See(string json) { var look = JsonNode.Parse(json)!.AsObject(); look["window"] = lab.Window; if (look.Remove("fails")) look["output_path"] = Path.Combine(file, "image.png"); McpServer.ObserveCompatibleNative(state, look, false); }
        See("""{"show":"image"}"""); See("""{"region":[0,0,100,100]}""");
        var (image, region, basis) = (state.Image, state.RegionImage, McpServer.LookMemory(state, lab.Window).Image);
        var zoomFailed = Record.Exception(() => See("""{"zoom":[0,0,500,500],"fails":true}""")) is IOException;
        result["imageKept"] = zoomFailed && image != null && ReferenceEquals(image, state.Image) && ReferenceEquals(basis, McpServer.LookMemory(state, lab.Window).Image);
        var regionFailed = Record.Exception(() => See("""{"region":[0,0,50,50],"routine_info":"absent"}""")) is InvalidOperationException;
        result["regionKept"] = regionFailed && region != null && ReferenceEquals(region, state.RegionImage);
        result["unreviewed"] = Act(null, "Zone 5");
        result["again"] = Act("Zone 7", "Zone 7");
        Act("Zone 9", null);
        result["replayed"] = Act(null, "Zone 7");
        OtherDesktop.WriteReport(report, result);
    }
}
