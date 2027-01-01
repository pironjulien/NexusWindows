// A call that fails before its first step still leaves its one line in the shared journal, with a cause that is not cut,
// and a launch held back by the user's activity says what to do next. Isolated homes; no input is sent and nothing is
// launched: every call here is refused, or only waits.
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class UnsentCallJournalTests
{
    static List<JsonNode> Journaled(Action body)
    {
        var root = Directory.CreateTempSubdirectory("nexus-unsent-").FullName;
        var home = Environment.GetEnvironmentVariable("NEXUS_WINDOWS_HOME");
        var journal = Environment.GetEnvironmentVariable("NEXUS_JOURNAL_HOME");
        var agent = GardeFous.CurrentAgent;
        try
        {
            Environment.SetEnvironmentVariable("NEXUS_WINDOWS_HOME", root);
            Environment.SetEnvironmentVariable("NEXUS_JOURNAL_HOME", Path.Combine(root, "journal-home"));
            Program.InputLeft = false;
            body();
            var folder = Path.Combine(root, "journal-home");
            return Directory.Exists(folder)
                ? Directory.GetFiles(folder, "*.jsonl", SearchOption.AllDirectories).SelectMany(File.ReadAllLines).Select(line => JsonNode.Parse(line)!).ToList() : [];
        }
        finally
        {
            Program.InputLeft = false;
            GardeFous.CurrentAgent = agent;
            Environment.SetEnvironmentVariable("NEXUS_WINDOWS_HOME", home);
            Environment.SetEnvironmentVariable("NEXUS_JOURNAL_HOME", journal);
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }

    static JsonNode Call(McpServer.SessionState state, string tool, JsonObject arguments) => McpServer.HandleMessage(state, new JsonObject
    {
        ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = tool, ["arguments"] = arguments },
    }.ToJsonString())!["result"]!;

    static void Line(JsonNode line, string action, string issue, string? app, string cause)
    {
        Assert.Equal(action, line["action"]!.GetValue<string>());
        Assert.Equal(issue, line["issue"]!.GetValue<string>());
        Assert.Equal(app, line["app"]?.GetValue<string>());
        Assert.Equal(cause, line["erreur"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("claude", "act", """{"window":"nexus absent window","steps":[{"kind":"expand","target":"Private label"},{"kind":"click","target":"OK"}]}""", "secondary")]
    [InlineData("claude", "act", """{"window":"nexus absent window","steps":[{"kind":"focus","target":"Private label"}]}""", "focus")]
    [InlineData("codex", "act", """{"window":"nexus absent window","steps":[{"do":"type","text":"Private label"}]}""", "typeText")]
    [InlineData("antigravity", "computer_press_key", """{"window":"nexus absent window","keys":"enter"}""", "key")]
    [InlineData("claude", "act", """{"window":"nexus absent window","routine":"private-label"}""", "routine")]
    [InlineData("claude", "window", """{"window":"nexus absent window","action":"close"}""", "close")]
    [InlineData("claude", "window", """{"window":"nexus absent window","action":"minimize"}""", "window")]
    public void A_call_refused_before_its_first_step_writes_one_line(string agent, string tool, string arguments, string action)
    {
        var lines = Journaled(() => Assert.True(Call(new McpServer.SessionState(agent), tool, JsonNode.Parse(arguments)!.AsObject())["isError"]!.GetValue<bool>()));
        Line(Assert.Single(lines), action, "refus", null, "No window matches");
        Assert.DoesNotContain("rivate", lines[0].ToJsonString());
        Assert.DoesNotContain("absent", lines[0].ToJsonString());
    }

    // The desktop is only read: the first act names an observation that does not exist, the second one waits 10 ms.
    [Fact]
    public void A_stale_observation_writes_its_refusal_and_a_step_writes_its_own_line_only()
    {
        Assert.SkipWhen(McpServer.ShellWindow("desktop") is null, "this desktop has no Explorer shell");
        JsonObject Wait() => new() { ["window"] = "desktop", ["then"] = "none", ["steps"] = new JsonArray(new JsonObject { ["kind"] = "wait", ["seconds"] = 0.01 }) };
        var stale = Wait(); stale["observation"] = "obs-0-gone";
        Line(Assert.Single(Journaled(() => Assert.True(Call(new McpServer.SessionState("claude"), "act", stale)["isError"]!.GetValue<bool>()))),
            "wait", "refus", "explorer.exe", "Observation already consumed or replaced");
        var waited = Assert.Single(Journaled(() => Call(new McpServer.SessionState("claude"), "act", Wait())));
        Assert.Equal("✓", waited["issue"]!.GetValue<string>());
    }

    public static TheoryData<string, bool, string, string> Failures => new()
    {
        { "index", false, "refus", "This index was not displayed in the previous look" },
        { "guard", false, "refus", "Blocked by the shared policy" },
        { "guard", true, "refus", "Blocked by the shared policy" },
        { "active", true, "différé", "The user is typing or moving the mouse" },
        { "active", false, "différé", "The user is typing or moving the mouse" },
        { "token", false, "différé", "Foreground token unavailable; action deferred. Holder" },
        { "stop", false, "arrêt", "Emergency stop" },
        { "stop", true, "arrêt", "Emergency stop" },
        { "index", true, "✗", "This index was not displayed in the previous look" },
        { "dispatched", true, "✗", "Launched window identity changed before its observation; launch was already disp" },
        { "com", true, "✗", "COM error 0x80270254" },
        { "echo", false, "refus", "InvalidOperationException" },
    };

    [Theory]
    [MemberData(nameof(Failures))]
    public void The_outcome_is_a_failure_only_when_something_may_have_left(string kind, bool left, string issue, string cause)
    {
        Exception error = kind switch
        {
            "index" => new ActionRefusedException("This index was not displayed in the previous look"),
            "dispatched" => new ActionRefusedException("Launched window identity changed before its observation; launch was already dispatched once, do not replay"),
            "guard" => new GuardRailException("Blocked by the shared policy: \"Private label\""),
            "active" => new JulienActiveException(NativeMcpGuard.PauseRefusal(presenceKnown: true, launch: false)),
            "token" => new TimeoutException("Foreground token unavailable; action deferred. Holder: {\"owner\":\"other\"}"),
            "com" => new COMException("displayed Private label", unchecked((int)0x80270254)),
            "stop" => new EmergencyStopException("Emergency stop requested by the user (Ctrl+Alt+Shift+Esc): no more actions"),
            _ => new InvalidOperationException("Could not use displayed Private label here"),
        };
        var args = new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["kind"] = "typeText", ["text"] = "displayed Private label previous" }) };
        var lines = Journaled(() =>
        {
            var state = new McpServer.SessionState("claude") { CallApp = @"process:C:\Apps\Notepad.exe" };
            Program.InputStarted = left;
            Program.InputStarted = false; // a later read resets it: the call still remembers
            McpServer.JournalFailure(state, "act", args, 5, error);
            McpServer.JournalFailure(state, "act", args, 5, error); // never two lines for one call
        });
        Line(Assert.Single(lines), "typeText", issue, "notepad.exe", cause);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern nint CreateWindowExW(uint exStyle, string cls, string title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(nint window);

    // A message-only window of the test process (HWND_MESSAGE): never on screen, even once "shown".
    static void WithWindow(Action<McpServer.SessionState, (long Id, string App, string Title, long Pid)> body)
    {
        var window = CreateWindowExW(0, "STATIC", "nexus unsent lab", 0, 0, 0, 300, 300, -3, 0, 0, 0);
        try
        {
            Assert.NotEqual(0, window);
            using var self = System.Diagnostics.Process.GetCurrentProcess();
            var target = ((long)window, Program.AppId(self), "nexus unsent lab", (long)Environment.ProcessId);
            using var delegated = ForegroundToken.Delegate(); // the PC's shared token is not taken
            WithPresence(typing: false, () => body(new McpServer.SessionState("claude") { BoundWindow = target }, target), away: true);
        }
        finally { DestroyWindow(window); }
    }

    static string Issue(McpServer.SessionState state, string tool, Exception error)
    {
        McpServer.JournalFailure(state, tool, new JsonObject { ["action"] = "close", ["steps"] = new JsonArray(new JsonObject { ["kind"] = "key", ["key"] = "ctrl+v" }) }, 5, error);
        var root = Environment.GetEnvironmentVariable("NEXUS_JOURNAL_HOME")!;
        return JsonNode.Parse(Directory.GetFiles(root, "*.jsonl", SearchOption.AllDirectories).SelectMany(File.ReadAllLines).Last())!["issue"]!.GetValue<string>();
    }

    [Theory]
    [InlineData(false, false, "refus")]
    [InlineData(true, false, "refus")]
    [InlineData(true, true, "✗")] // an input that left before the activation is not forgotten
    public void Bringing_the_window_in_front_is_not_an_input_done_or_refused(bool activated, bool left, string issue) => Journaled(() => WithWindow((state, _) =>
    {
        var activation = McpServer.NativeInteraction.Activation;
        var refused = new ActionRefusedException(Physical.ForegroundHeld("Private"));
        var sent = 0;
        try
        {
            McpServer.NativeInteraction.Activation = (_, started) => { started(); sent++; Assert.True(Program.InputStarted); if (!activated) throw refused; };
            Program.InputLeft = left;
            if (activated) McpServer.NativeInteraction.BeginLegacy(state).Dispose();
            else Assert.Same(refused, Assert.Throws<ActionRefusedException>(() => McpServer.NativeInteraction.BeginLegacy(state)));
        }
        finally { McpServer.NativeInteraction.Activation = activation; }
        Assert.Equal(1, sent);
        Assert.Equal(issue, Issue(state, "act", refused));
    }));

    [Fact]
    public void A_hidden_window_brought_back_is_not_an_input() => Journaled(() => WithWindow((state, target) =>
    {
        McpServer.BringBackHidden(state, target);
        Assert.True(Program.InputStarted); // the command was really sent to the window
        Assert.Equal("refus", Issue(state, "act", new ActionRefusedException("Observation expired")));
    }));

    [Fact]
    public void A_close_message_windows_did_not_take_is_a_refusal() => Journaled(() =>
    {
        var started = false;
        var error = Assert.Throws<ActionRefusedException>(() => Program.CloseWindow(0x7FFFFFF0, () => started = Program.InputStarted = true));
        Assert.True(started);
        Assert.Contains("nothing was sent", error.Message);
        Assert.Equal("refus", Issue(new McpServer.SessionState("claude"), "window", error));
    });

    // Asked at each observation of a packaged app (Notepad, Calculator).
    [Fact]
    public void Asking_a_store_app_its_state_is_an_input_only_when_it_was_resumed()
    {
        static System.Text.Json.JsonElement Reply(bool sent) => System.Text.Json.JsonSerializer.SerializeToElement(new { inputSent = sent });
        static bool Left(Func<System.Text.Json.JsonElement> ask)
        {
            Program.InputLeft = false;
            try { Program.AskStore(ask); } catch (InvalidOperationException) { }
            var left = Program.InputLeft; Program.InputLeft = false;
            return left;
        }
        Assert.False(Left(() => Reply(false)));
        Assert.True(Left(() => Reply(true)));
        Assert.True(Left(() => throw new InvalidOperationException("lost")));
        Assert.False(Left(() => throw new InvalidOperationException("refused") { Data = { ["beforeInput"] = true } }));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void A_steam_restart_held_back_after_the_shutdown_says_steam_was_closed(bool closed, bool userActive)
    {
        Exception held = userActive ? new JulienActiveException("The user is using the keyboard or mouse (last input 5 ms ago): input deferred, nothing was sent.")
            : new ActionRefusedException("The interactive Explorer launch broker is unavailable; nothing was launched");
        var lines = Journaled(() =>
        {
            Program.InputStarted = closed; // -shutdown was sent
            Program.InputStarted = false;
            var error = Assert.ThrowsAny<InvalidOperationException>(() => Steam.StartAgain(closed, () => throw held));
            Assert.Equal(held.GetType(), error.GetType());
            if (closed) { Assert.StartsWith("Steam was closed but not started again", error.Message); Assert.Contains("without restart", error.Message); Assert.DoesNotContain("nothing was sent", error.Message); }
            else Assert.Same(held, error);
            McpServer.JournalFailure(new McpServer.SessionState("claude") { CallApp = "steam.exe" }, "launch", new JsonObject { ["app"] = "steam", ["restart"] = true }, 5, error);
        });
        Line(Assert.Single(lines), "launch", closed ? "✗" : "différé", "steam.exe", closed ? "Steam was closed but not started again" : "The user is using the keyboard or mouse");
    }

    static void WithPresence(bool typing, Action body, bool away = false)
    {
        FieldInfo Field(string name) => typeof(NativeMcpGuard).GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!;
        var saved = new[] { "ready", "source", "lastInput" }.Select(name => (Field: Field(name), Value: Field(name).GetValue(null))).ToList();
        try
        {
            Field("ready").SetValue(null, typing || away); Field("source").SetValue(null, typing || away ? "raw-input" : "unknown"); Field("lastInput").SetValue(null, away ? long.MinValue / 2 : long.MaxValue / 2);
            body();
        }
        finally { foreach (var (field, value) in saved) field.SetValue(null, value); }
    }

    // The real 8 s wait: the user never stops, so the launch is given up before anything starts.
    [Fact]
    public void A_launch_the_user_keeps_waiting_says_to_send_it_again_and_is_journaled_as_deferred()
    {
        var lines = Journaled(() => WithPresence(typing: true, () =>
        {
            var answer = Call(new McpServer.SessionState("claude"), "launch", new JsonObject { ["app"] = Path.Combine(Environment.SystemDirectory, "where.exe") });
            Assert.True(answer["isError"]!.GetValue<bool>());
            Assert.Equal("The user is typing or moving the mouse, nothing was launched; send the same launch again in a few seconds", answer["content"]![0]!["text"]!.GetValue<string>());
        }));
        Line(Assert.Single(lines), "launch", "différé", "where.exe", "The user is typing or moving the mouse");
    }

    [Fact]
    public void A_presence_that_cannot_be_read_is_told_apart_from_a_typing_user()
    {
        static string Refusal(bool launch) => Assert.Throws<JulienActiveException>(() => NativeMcpGuard.RequirePause(launch)).Message;
        WithPresence(typing: false, () =>
        {
            Assert.StartsWith("User presence is not known reliably, nothing was launched; ", Refusal(true));
            Assert.DoesNotContain("again in a few seconds", Refusal(true));
            Assert.Equal("User presence is not known reliably, native physical input deferred; observe later", Refusal(false));
        });
        WithPresence(typing: true, () =>
        {
            Assert.Equal("The user is typing or moving the mouse, native physical input deferred", Journal.CleanError(Refusal(false))!.Split(';')[0]);
            Assert.Equal("JulienActiveException: The user is typing or moving the mouse", McpServer.DebugException(new JulienActiveException(Refusal(false)), ["typing the mouse"]));
        });
    }

    [Theory]
    [InlineData("Chrome_WidgetWin_1", "Chrome_WidgetWin_1")]
    [InlineData("#32770", "#32770")]
    [InlineData("HwndWrapper[Private.exe;;1]", "HwndWrapper")]
    [InlineData(null, "no window")]
    public void A_refused_foreground_is_logged_with_the_class_that_holds_it(string? holder, string named)
    {
        var message = Physical.ForegroundHeld(holder);
        Assert.Contains("nothing was sent", message);
        Assert.Equal("Foreground refused by Windows, held by " + named, Journal.CleanError(message));
        Assert.Equal("ActionRefusedException: Foreground refused by Windows, held by " + named, McpServer.DebugException(new ActionRefusedException(message), ["foreground windows refused"]));
    }

    [Fact]
    public void A_region_outside_the_image_is_logged_with_its_numbers()
    {
        var basis = new JsonObject { ["width"] = 1024, ["height"] = 768, ["frame"] = new JsonObject { ["left"] = 0, ["top"] = 0, ["width"] = 1024, ["height"] = 768 } };
        var error = Assert.Throws<InvalidOperationException>(() => McpServer.ImageRegion(basis, new JsonArray(900.0, 0.0, 1200.5, 300.0), false));
        Assert.Equal("Region outside current image, 900,0,1200.5,300 in 1024 x 768", error.Message);
        Assert.Equal(error.Message, Journal.CleanError(error.Message));
        Assert.Equal("InvalidOperationException: " + error.Message, McpServer.DebugException(error, ["the current outside region"]));
    }

    [Theory]
    [InlineData("Expand", unchecked((int)0x80004005), "Expand outcome unknown, COM error 0x80004005")]
    [InlineData("Collapse", unchecked((int)0x80131509), "Collapse outcome unknown, COM error 0x80131509")]
    public void An_expand_with_an_unknown_outcome_is_logged_with_its_direction_and_error_code(string action, int code, string cause)
    {
        // The error as Windows' interop raises it keeps its kind: what follows it does not change.
        var raised = Assert.ThrowsAny<Exception>(() => Marshal.ThrowExceptionForHR(code));
        var coded = Assert.ThrowsAny<Exception>(() => ComWorker.WithErrorCode(() => Marshal.ThrowExceptionForHR(code)));
        Assert.Equal(raised.GetType(), coded.GetType());
        if (raised is COMException) Assert.Equal(code, coded.HResult);

        var step = new JsonObject { ["kind"] = "secondary", ["action"] = action };
        void Logged(JsonObject? outcome, string status, string message)
        {
            var named = McpServer.NameExpandCollapse(step, outcome, McpServer.StepResult(status, "~", null, false, message, outcome))["message"]!.GetValue<string>();
            Assert.StartsWith(cause, Journal.CleanError(named));
            Assert.Equal("InvalidOperationException: " + cause, McpServer.DebugException(new InvalidOperationException(named), [action, "outcome unknown"]));
        }
        // Failed after the call, then refused by the provider with the state read back unchanged.
        Logged(null, "unknown", coded.Message + " (outcome unknown)");
        Logged(new JsonObject { ["mechanism"] = $"{action} refused by the provider ({coded.Message}), state read back; no replay" }, "unmet", "Postcondition not observed; no automatic replay");
        // Without a code, the direction and the cause.
        var timeout = McpServer.NameExpandCollapse(step, null, McpServer.StepResult("unknown", "~", null, false, "COM UI Automation worker timed out; outcome unknown"));
        Assert.StartsWith(action + " outcome unknown, COM UI Automation worker timed out", Journal.CleanError(timeout["message"]!.GetValue<string>()));
        // A verified step and any other gesture keep their message.
        Assert.Equal("read back", McpServer.NameExpandCollapse(step, null, McpServer.StepResult("verified", "✓", true, true, "read back"))["message"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("claude")]
    [InlineData("codex")]
    [InlineData("antigravity")]
    public void The_fixed_wait_and_the_launch_pause_are_announced_to_each_profile(string agent)
    {
        var tools = McpServer.HandleMessage(new McpServer.SessionState(agent), """{"jsonrpc":"2.0","id":1,"method":"tools/list"}""")!["result"]!["tools"]!.AsArray();
        JsonNode Tool(string name) => tools.Single(t => t!["name"]!.GetValue<string>() == name)!;
        var settle = Tool("act")["inputSchema"]!["properties"]!["settle_ms"]!["description"]!.GetValue<string>();
        Assert.Contains("the whole duration is always waited", settle);
        Assert.Contains("wait step with its expect", settle);
        Assert.Contains("nothing is launched and the answer says so: send the same launch again", Tool("launch")["description"]!.GetValue<string>());
        var guide = File.ReadAllText(Path.Combine(TestEnvironment.RepositoryRoot, agent == "antigravity" ? "plugin/antigravity/skills/nexus-windows/SKILL.md" : "plugin/skills/nexus-windows/SKILL.md"));
        Assert.Contains("`settle_ms` is a fixed wait", guide);
        Assert.Contains("send the same launch again in a few seconds", guide);
    }
}
