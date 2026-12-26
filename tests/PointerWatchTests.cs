// The user's real mouse pointer around a background step (26/12/2026: Paint moved it, no answer said so). A move is
// reported only when no input at all can explain it, and never blamed on the application while the user may be moving his
// mouse. The readings are given: these tests neither read nor move the real pointer. The act itself is tried on a desktop
// of its own (OtherDesktop), on the WPF window of the speed test.
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class PointerWatchTests
{
    const string ChildVariable = "NEXUS_TEST_POINTER";
    static readonly PointerWatch.Reading Before = new(Known: true, X: 500, Y: 400, LastInput: 1000, IdleMs: 5000, Physical: 70);
    static readonly PointerWatch.Reading Moved = Before with { X = 869, IdleMs = 5300 };

    static JsonObject Report(PointerWatch.Reading before, PointerWatch.Reading after, PointerWatch.Reading? confirmed = null, string mark = "~", string kind = "key", string? message = "Input sent.")
    {
        var result = new JsonObject { ["mark"] = mark, ["message"] = message };
        var readings = new Queue<PointerWatch.Reading>([after, confirmed ?? after]);
        PointerWatch.Report(new JsonObject { ["kind"] = kind }, result, before, readings.Dequeue, _ => { });
        return result;
    }
    static bool Said(JsonObject result) => result["cursorMoved"] is not null || result["message"]?.ToString().Contains("pointer", StringComparison.Ordinal) == true;

    [Fact]
    public void A_pointer_moved_without_any_input_is_reported_and_the_mark_stays()
    {
        var sent = Report(Before, Moved);
        Assert.True(sent["cursorMoved"]!.GetValue<bool>());
        Assert.Equal("Input sent. " + PointerWatch.Moved, sent["message"]!.GetValue<string>());
        Assert.Equal("~", sent["mark"]!.GetValue<string>());
        Assert.Equal(PointerWatch.Moved, Report(Before, Moved, mark: "✓", message: null)["message"]!.GetValue<string>());
        // Without the presence guard's stamp, Windows' own last input is enough.
        Assert.True(Said(Report(Before with { Physical = null }, Moved with { Physical = null })));
    }

    [Fact]
    public void Any_input_the_user_may_have_given_keeps_the_report_silent()
    {
        Assert.False(Said(Report(Before, Moved with { LastInput = 6200 }))); // his mouse, touchpad or keyboard, or another agent's input
        Assert.False(Said(Report(Before, Moved with { Physical = 6200 })));
        Assert.False(Said(Report(Before with { IdleMs = PointerWatch.QuietBeforeMs - 1 }, Moved))); // he was moving it just before the step
        Assert.False(Said(Report(Before, Moved, confirmed: Moved with { LastInput = 6200 }))); // his input recorded a moment later
    }

    [Fact]
    public void Nothing_is_said_without_a_move_a_readable_pointer_or_a_gesture()
    {
        Assert.False(Said(Report(Before, Before)));
        Assert.False(Said(Report(Before with { Known = false }, Moved)));
        Assert.False(Said(Report(Before, Moved with { Known = false }))); // the screen was locked meanwhile
        Assert.False(Said(Report(Before, Moved, mark: "✗"))); // refused: nothing was sent
        Assert.False(Said(Report(Before, Moved, mark: "=")));
        Assert.False(Said(Report(Before, Moved, kind: "wait")));
    }

    // The pointer is read before the gesture and again after it, and the answer of act says that it moved.
    [Fact]
    public void An_act_answers_that_the_pointer_moved_during_its_step()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        var answer = OtherDesktop.Run(typeof(PointerWatchTests), nameof(Child_on_the_other_desktop), ChildVariable);
        var all = answer.ToJsonString();
        var moved = answer["moved"]!["structuredContent"]!["steps"]![0]!.AsObject();
        Assert.True(moved["mark"]!.GetValue<string>() == "✓", all);
        Assert.True(moved["cursorMoved"]?.GetValue<bool>() == true, all);
        Assert.Contains(PointerWatch.Moved, string.Concat(answer["moved"]!["content"]!.AsArray().Select(block => block!["text"]?.ToString())));
        var still = answer["still"]!["structuredContent"]!["steps"]![0]!.AsObject();
        Assert.True(still["mark"]!.GetValue<string>() == "✓" && !Said(still), all);
    }

    // Does nothing in a normal run: only the test above starts it, on its own desktop. The engine runs in this process, so
    // that the readings can be given: the pointer is elsewhere once the box has been ticked.
    [Fact]
    public void Child_on_the_other_desktop()
    {
        if (Environment.GetEnvironmentVariable(ChildVariable) is not { Length: > 0 } report) return;
        Program.HelperExecutable = SelfTest.Engine;
        using var lab = new ActSpeedTests.SpeedLab();
        var state = new McpServer.SessionState("claude");
        JsonNode Act(string action, Func<PointerWatch.Reading> reader)
        {
            var look = McpServer.CallTool(state, "look", new JsonObject { ["window"] = lab.Window }, false)["structuredContent"]!;
            PointerWatch.Reader = reader;
            return McpServer.CallTool(state, "act", new JsonObject
            {
                ["window"] = lab.Window, ["observation"] = look["observation"]!.GetValue<string>(), ["fallback"] = false,
                ["steps"] = new JsonArray(new JsonObject { ["kind"] = action, ["target"] = "checkbox:Option" }),
            }, false).DeepClone();
        }
        // Every reading but the first waits for the tick, for as long as a step may need: one made before the gesture finds none.
        var readings = 0;
        PointerWatch.Reading AfterTheTick()
        {
            if (readings++ > 0) SpinWait.SpinUntil(() => lab.Count("check") > 0, 2000);
            return lab.Count("check") > 0 ? Moved : Before;
        }
        OtherDesktop.WriteReport(report, new JsonObject
        {
            ["moved"] = Act("check", AfterTheTick),
            ["still"] = Act("uncheck", () => Before),
        });
    }

    [Fact]
    public void The_logs_keep_it() => Assert.Contains("cursorMoved", McpServer.DebugStepFields);
}
