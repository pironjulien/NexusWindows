// ListBox selection and scrolling proven at the first gesture (#14: in a reporter's scripted bench, a ListBox selection
// passed only at the sixth gesture of its fallback ladder and a ListBox scroll at the second). The select was applied
// and notified, but its postcondition read a value a list does not carry ("Postcondition not observed"); the wheel of a
// classic list scrolled it without reading the position back ("sent", unproved); an option of a virtualized WPF list
// out of view was "absent from the list".
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class ListBoxTests
{
    static JsonObject Snapshot(params (int Index, string Name, bool Selected)[] items)
    {
        var elements = new JsonArray(
            new JsonObject { ["index"] = 0, ["role"] = "window", ["name"] = "Lab", ["runtimeId"] = new JsonArray(1), ["ancestors"] = new JsonArray() },
            new JsonObject { ["index"] = 1, ["role"] = "list", ["name"] = "", ["automationId"] = "101", ["runtimeId"] = new JsonArray(2), ["ancestors"] = new JsonArray(0) });
        foreach (var (index, name, selected) in items)
            elements.Add(new JsonObject { ["index"] = index, ["role"] = "listitem", ["name"] = name, ["runtimeId"] = new JsonArray(index + 10), ["ancestors"] = new JsonArray(0, 1), ["selected"] = selected });
        return new JsonObject { ["elements"] = elements };
    }

    static bool ListValueIs(JsonObject snapshot, string option)
    {
        var state = new McpServer.SessionState("claude") { BoundWindow = (0, "", "", 0) };
        return McpServer.ExpectationHolds(state, snapshot, new JsonObject
        {
            ["selector"] = new JsonObject { ["role"] = "list", ["automationId"] = "101" }, ["field"] = "value", ["equals"] = option,
        });
    }

    [Fact]
    public void A_list_value_is_its_one_selected_item_as_a_select_step_matched_it()
    {
        Assert.True(ListValueIs(Snapshot((2, "Item 29", false), (3, "Item 30", true)), "Item 30"));
        // The option is matched spaces normalized and case-insensitively, like the select step chose it.
        Assert.True(ListValueIs(Snapshot((2, "Item 29", false), (3, "Item  30", true)), "item 30"));
        Assert.False(ListValueIs(Snapshot((2, "Item 29", true), (3, "Item 30", false)), "Item 30"));
        // Nothing selected, or several items: the list has no single value.
        Assert.False(ListValueIs(Snapshot((2, "Item 29", false), (3, "Item 30", false)), "Item 30"));
        Assert.False(ListValueIs(Snapshot((2, "Item 30", true), (3, "Item 30", true)), "Item 30"));
    }

    [Fact]
    public void A_wheel_whose_scroll_position_was_read_back_proves_itself()
    {
        var step = new JsonObject { ["kind"] = "scroll" };
        Assert.Null(McpServer.NativeResultWithoutProofRead(step, new JsonObject
        {
            ["effect"] = "applied", ["mechanism"] = $"WM_MOUSEWHEEL (screen point), {Pointer.WheelReadBack} 22 -> 31",
        }, null));
        // A wheel posted without a position to read stays unproved: look before the next gesture.
        Assert.Equal("sent-unconfirmed", McpServer.NativeResultWithoutProofRead(step, new JsonObject
        {
            ["effect"] = "sent", ["mechanism"] = "WM_MOUSEWHEEL (screen point)",
        }, null)!["status"]!.GetValue<string>());
    }

    internal sealed class ListBoxLab : IDisposable
    {
        readonly Process process;
        public readonly JsonObject Windows;
        readonly List<string> events = [];
        public ListBoxLab()
        {
            var start = new ProcessStartInfo("powershell.exe") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = new System.Text.UTF8Encoding(false) };
            foreach (var argument in new[] { "-NoProfile", "-STA", "-ExecutionPolicy", "Bypass", "-File",
                Path.Combine(TestEnvironment.RepositoryRoot, "tests", "fixtures", "listbox_lab.ps1") })
                start.ArgumentList.Add(argument);
            process = Process.Start(start)!;
            var ready = process.StandardOutput.ReadLineAsync();
            Assert.True(ready.Wait(TimeSpan.FromSeconds(60)) && ready.Result is not null, "ListBox lab did not start");
            Windows = JsonNode.Parse(ready.Result!)!.AsObject();
            new Thread(() => { while (process.StandardOutput.ReadLine() is { } line) lock (events) events.Add(line); }) { IsBackground = true }.Start();
        }
        // The application was told of that selection (its own notification, raised in its process).
        public bool Notified(string kind, int index)
        {
            var wanted = $"{{\"event\":\"{kind}-select\",\"selected\":{index}}}";
            var clock = Stopwatch.StartNew();
            do { lock (events) if (events.Remove(wanted)) return true; Thread.Sleep(50); } while (clock.ElapsedMilliseconds < 3000);
            return false;
        }
        public void Dispose() { try { process.Kill(true); } catch (InvalidOperationException) { } process.Dispose(); }
    }

    static JsonObject Structured(JsonNode reply) => SelfTest.Data(reply);

    [Fact]
    public void Select_and_scroll_in_win32_winforms_and_wpf_lists_are_verified_at_the_first_gesture_for_the_three_profiles()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        using var lab = new ListBoxLab();
        foreach (var agent in new[] { "claude", "codex", "antigravity" })
        {
            using var server = new McpStdioTests.Server(["--mcp", "--agent", agent]);
            server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "listbox-test", version = "1" } });
            foreach (var (kind, technique) in new[] { ("win32", "background:messages"), ("winforms", "background:messages"), ("wpf", "background:uia") })
            {
                var window = lab.Windows[kind]!.GetValue<long>();
                var look = Structured(server.Rpc("tools/call", new { name = "look", arguments = new { window, detail = "full", format = "json" } }));
                var list = $"[{look["elements"]!.AsArray().OfType<JsonObject>().Single(e => e["role"]?.GetValue<string>() == "list")["index"]}]";
                // Item 30 is out of view at first (WPF: not even realized), Item 2 out of view again after the scroll.
                var reply = Structured(server.Rpc("tools/call", new { name = "act", arguments = new { window, steps = new object[]
                {
                    new { kind = "select", target = list, option = "Item 30", fallback = false },
                    new { kind = "scroll", target = list, scrollY = 3, fallback = false },
                    new { kind = "select", target = list, option = "item 2", fallback = false },
                    new { kind = "scroll", target = list, scrollY = -50, fallback = false },
                    // From the very top, a wheel turned the wrong way moves nothing (300 notches overflowed one message).
                    new { kind = "scroll", target = list, scrollY = 300, fallback = false },
                    new { kind = "scroll", target = list, scrollY = -50, fallback = false }, // back to the top for the next agent
                } } }));
                var steps = reply["steps"]!.AsArray().OfType<JsonObject>().ToList();
                Assert.True(steps.Count == 6, $"{agent} {kind}: {reply.ToJsonString()}");
                Assert.All(steps, step =>
                {
                    Assert.True(step["status"]!.GetValue<string>() == "verified", $"{agent} {kind}: {step.ToJsonString()}");
                    Assert.Equal(technique, step["technique"]!.GetValue<string>());
                    Assert.False(step["foregroundTaken"]!.GetValue<bool>());
                });
                Assert.True(lab.Notified(kind, 30), $"{agent} {kind}: the application was not told of the selection of Item 30");
                Assert.True(lab.Notified(kind, 2), $"{agent} {kind}: the application was not told of the selection of Item 2");
            }
        }
    }
}
