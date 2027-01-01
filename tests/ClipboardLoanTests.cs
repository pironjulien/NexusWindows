// The clipboard loan (commun/engine/Clipboard.cs) on a simulated clipboard: the user's real clipboard is never opened.
using System.Text;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public sealed class ClipboardLoanTests
{
    const uint UnicodeText = 13;
    static byte[] Bytes(string text) => Encoding.Unicode.GetBytes(text + "\u0000");

    sealed class Fake
    {
        public List<(uint Format, byte[] Bytes)> Content = [(UnicodeText, Bytes("user"))];
        public uint Sequence = 1;
        public int OpenFailures, PutFailures;
        public bool Unkeepable;
        public Action? WhileOpening, AfterClosing; // the user copying at that very moment, once
        static void Once(ref Action? action) { var now = action; action = null; now?.Invoke(); }
        public Clipboard.Os Os => new(
            Open: () => { if (OpenFailures > 0) { OpenFailures--; throw new InvalidOperationException("held"); } Once(ref WhileOpening); },
            Close: () => { Sequence++; Once(ref AfterClosing); },
            Empty: () => { Content = []; Sequence++; return true; },
            Put: (format, bytes) => { if (PutFailures > 0) { PutFailures--; throw new InvalidOperationException("refused"); } Content.Add((format, bytes)); Sequence++; },
            Sequence: () => Sequence,
            Keep: () => Unkeepable ? null : Content.ToList(),
            Text: () => Content.Where(c => c.Format == UnicodeText).Select(c => Encoding.Unicode.GetString(c.Bytes).TrimEnd('\u0000')).FirstOrDefault(),
            Private: () => false);
        public string? Text => Os.Text();
    }

    static string Status(JsonObject result) => result["status"]!.GetValue<string>();

    [Fact]
    public void A_give_back_that_fails_keeps_the_loan_and_the_next_try_returns_the_users_content()
    {
        var clipboard = new Fake();
        Assert.Equal("verified", Status(Clipboard.Write("task", clipboard.Os)));
        Assert.Equal("task", clipboard.Text);
        // Another application holds the clipboard: the loan was dropped here and the user's content lost for good.
        clipboard.OpenFailures = 1;
        Assert.Throws<InvalidOperationException>(() => Clipboard.Restore(clipboard.Os));
        Assert.True(Clipboard.Lending);
        Assert.Equal("given-back", Status(Clipboard.Restore(clipboard.Os)));
        Assert.Equal("user", clipboard.Text);
        Assert.False(Clipboard.Lending);
        Assert.Equal("nothing-lent", Status(Clipboard.Restore(clipboard.Os)));
    }

    [Fact]
    public void A_give_back_refused_halfway_is_not_taken_for_a_newer_copy_of_the_user()
    {
        var clipboard = new Fake();
        Clipboard.Write("task", clipboard.Os);
        clipboard.PutFailures = 1;
        Assert.Throws<InvalidOperationException>(() => Clipboard.Restore(clipboard.Os));
        Assert.Equal("given-back", Status(Clipboard.Restore(clipboard.Os)));
        Assert.Equal("user", clipboard.Text);
    }

    [Fact]
    public void A_write_that_fails_after_emptying_gives_the_users_content_back()
    {
        var clipboard = new Fake { PutFailures = 1 };
        Assert.Throws<InvalidOperationException>(() => Clipboard.Write("task", clipboard.Os));
        Assert.Null(clipboard.Text); // emptied, the task's text refused
        Assert.Equal("given-back", Status(Clipboard.Restore(clipboard.Os)));
        Assert.Equal("user", clipboard.Text);
    }

    [Fact]
    public void Content_that_cannot_be_set_aside_is_left_in_the_clipboard()
    {
        var clipboard = new Fake { Unkeepable = true };
        var read = 0;
        Assert.Throws<GuardRailException>(() => Clipboard.Write("task", clipboard.Os with { Text = () => { read++; return "secret"; } }));
        Assert.Equal(0, read); // refused: the content is not even read
        Assert.Equal("user", clipboard.Text);
        Assert.False(Clipboard.Lending);
    }

    [Fact]
    public void A_newer_copy_of_the_user_always_wins()
    {
        var clipboard = new Fake();
        Clipboard.Write("task", clipboard.Os);
        clipboard.Content = [(UnicodeText, Bytes("newer"))]; clipboard.Sequence++;
        Assert.Equal("kept-newer-copy", Status(Clipboard.Restore(clipboard.Os)));
        Assert.Equal("newer", clipboard.Text);
        Assert.False(Clipboard.Lending);
    }

    [Fact]
    public void A_copy_made_while_the_give_back_waits_for_the_clipboard_wins()
    {
        var clipboard = new Fake();
        Clipboard.Write("task", clipboard.Os);
        clipboard.WhileOpening = () => { clipboard.Content = [(UnicodeText, Bytes("newer"))]; clipboard.Sequence++; };
        Assert.Equal("kept-newer-copy", Status(Clipboard.Restore(clipboard.Os)));
        Assert.Equal("newer", clipboard.Text);
        Assert.False(Clipboard.Lending);
    }

    [Fact]
    public void A_copy_made_while_a_second_write_waits_for_the_clipboard_is_the_one_given_back()
    {
        var clipboard = new Fake();
        Clipboard.Write("task", clipboard.Os);
        clipboard.WhileOpening = () => { clipboard.Content = [(UnicodeText, Bytes("newer"))]; clipboard.Sequence++; };
        Assert.Equal("verified", Status(Clipboard.Write("task again", clipboard.Os)));
        Assert.Equal("given-back", Status(Clipboard.Restore(clipboard.Os)));
        Assert.Equal("newer", clipboard.Text);
    }

    [Fact]
    public void A_copy_made_right_after_the_task_closed_the_clipboard_is_not_taken_for_the_tasks_own()
    {
        var clipboard = new Fake();
        clipboard.AfterClosing = () => { clipboard.Content = [(UnicodeText, Bytes("newer"))]; clipboard.Sequence++; };
        Clipboard.Write("task", clipboard.Os);
        Assert.Equal("kept-newer-copy", Status(Clipboard.Restore(clipboard.Os)));
        Assert.Equal("newer", clipboard.Text);
    }

    static JsonObject Window(params (string Name, string? Value)[] fields) => new()
    {
        ["elements"] = new JsonArray([.. fields.Select((field, i) => new JsonObject { ["index"] = i, ["role"] = "edit", ["name"] = field.Name, ["value"] = field.Value, ["runtimeId"] = new JsonArray(7, i), ["ancestors"] = new JsonArray() })]),
    };
    static JsonObject FocusOn(int field) => new() { ["nativeWindow"] = 1, ["element"] = new JsonObject { ["runtimeId"] = new JsonArray(7, field) } };
    static McpServer.LentPaste Paste(JsonObject window, int field = 0, string lent = "task") => McpServer.LentPasteInto(window, FocusOn(field), lent)!;
    static bool Proven(JsonObject after, params McpServer.LentPaste[] pastes)
    {
        McpServer.ProveLentPastes([.. pastes], () => after, waitMs: 0);
        return pastes.All(p => p.Proven);
    }

    [Fact]
    public void A_paste_is_proven_only_by_the_lent_text_added_to_the_field_it_went_to()
    {
        var before = Window(("Name", "a task"), ("Other", ""));
        Assert.True(Proven(Window(("Name", "a tasktask"), ("Other", "")), Paste(before)));
        Assert.False(Proven(Window(("Name", "a task"), ("Other", "")), Paste(before)));        // already there before the paste
        Assert.False(Proven(Window(("Name", "a task, changed"), ("Other", "")), Paste(before))); // the window changed, nothing more
        Assert.False(Proven(Window(("Name", "a task"), ("Other", "task")), Paste(before)));    // another field
        // Two pastes into one field need the text twice more: the second one may still be on its way.
        Assert.False(Proven(Window(("Name", "a tasktask"), ("Other", "")), Paste(before), Paste(before)));
        Assert.True(Proven(Window(("Name", "a tasktasktask"), ("Other", "")), Paste(before), Paste(before)));
        // Line breaks are written each field's own way.
        Assert.True(Proven(Window(("Name", "one\rtwo")), Paste(Window(("Name", "")), lent: "one\r\ntwo")));
        // A field that publishes no text, a focus on no field, nothing lent: no proof to look for.
        Assert.Null(McpServer.LentPasteInto(Window(("Name", null)), FocusOn(0), "task"));
        Assert.Null(McpServer.LentPasteInto(before, FocusOn(9), "task"));
        Assert.Null(McpServer.LentPasteInto(before, FocusOn(0), null));
        // A window that closed meanwhile is no error.
        var closed = Paste(before);
        McpServer.ProveLentPastes([closed], () => throw new InvalidOperationException("closed"));
        Assert.False(closed.Proven);
    }

    // A field that never shows the text (reformatted, emptied by the next step) costs its wait once, not at every later step.
    [Fact]
    public void Only_the_step_that_pasted_waits_for_its_proof()
    {
        var before = Window(("Name", ""));
        var first = Paste(before); List<McpServer.LentPaste> pastes = [first]; var reads = 0;
        JsonObject Inspect() { reads++; return before; }
        McpServer.ProveLentPastes(pastes, Inspect, waitMs: 1);
        Assert.Equal((true, false), (reads > 0, first.Proven));
        reads = 0;
        for (var step = 0; step < 10; step++) McpServer.ProveLentPastes(pastes, Inspect, waitMs: 1);
        Assert.Equal(0, reads);
        // Another paste is waited for, and the batch's last reading still proves a field slower than its step.
        pastes.Add(Paste(before));
        McpServer.ProveLentPastes(pastes, Inspect, waitMs: 1);
        Assert.True(reads > 0);
        McpServer.ProveLentPastes(pastes, () => Window(("Name", "tasktask")), waitMs: 0);
        Assert.All(pastes, paste => Assert.True(paste.Proven));
    }

    [Theory]
    [InlineData(1, "click", "key:ctrl+v")]
    [InlineData(2, "click", "key:ctrl+v tab ctrl+v", "typeText", "wait", "key:shift+tab")]
    [InlineData(2, "key:ctrl+v", "click", "key:ctrl+v")]
    [InlineData(0, "key:ctrl+v", "click")] // perhaps « Paste »
    [InlineData(0, "key:ctrl+v", "menu")]
    [InlineData(0, "key:ctrl+v", "key:apps p")]
    [InlineData(0, "key:ctrl+v", "click", "key:ctrl+shift+v")]
    [InlineData(0, "key:ctrl+v shift+insert")]
    [InlineData(0, "key:shift+insert ctrl+v")] // in the same field, its late text would pass for the Ctrl+V's
    [InlineData(0, "key:win+v", "key:ctrl+v")]
    [InlineData(0, "click", "typeText")]
    public void A_batch_that_may_paste_another_way_keeps_the_loan(int asked, params string[] steps)
    {
        var batch = new JsonArray([.. steps.Select(step => step.Split(':')).Select(part => new JsonObject { ["kind"] = part[0], ["key"] = part.ElementAtOrDefault(1) })]);
        Assert.Equal(asked, McpServer.PastesIn(batch));
        if (asked > 0) return;
        var clipboard = new Fake();
        Clipboard.Write("task", clipboard.Os);
        Assert.Null(Finish(McpServer.PastesIn(batch), Done())["structuredContent"]!["clipboard"]);
        Assert.Equal("task", clipboard.Text);
        Clipboard.Restore(clipboard.Os);
    }

    static JsonObject Finish(int asked, params McpServer.LentPaste[] pastes)
    {
        var state = new McpServer.SessionState("claude") { PastesAsked = asked };
        state.LentPastes.AddRange(pastes);
        var result = new JsonObject { ["content"] = new JsonArray(), ["structuredContent"] = new JsonObject { ["status"] = "unverified" } };
        McpServer.GiveBackPastedLoan(state, result);
        return result;
    }
    static McpServer.LentPaste Done(bool proven = true) => new("task", new JsonArray(7, 0), 0) { Proven = proven };

    [Fact]
    public void The_loan_ends_with_the_batch_whose_pastes_are_all_proven_and_the_answer_says_it()
    {
        var clipboard = new Fake();
        Clipboard.Write("task", clipboard.Os);
        // Not proven, or a paste of the batch still to send (a pause, a step that failed before it): the loan stays.
        foreach (var early in new[] { Finish(1, Done(proven: false)), Finish(2, Done(), Done(proven: false)), Finish(2, Done()), Finish(0) })
        {
            Assert.Null(early["structuredContent"]!["clipboard"]);
            Assert.True(Clipboard.Lending);
            Assert.Equal("task", clipboard.Text);
        }
        var result = Finish(1, Done());
        Assert.Equal("user", clipboard.Text);
        Assert.False(Clipboard.Lending);
        Assert.Equal("given-back", Status(result["structuredContent"]!["clipboard"]!.AsObject()));
        Assert.Contains("Write again before another paste", result["content"]![0]!["text"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_copy_of_the_user_made_after_the_paste_stays_when_the_batch_ends()
    {
        var clipboard = new Fake();
        Clipboard.Write("task", clipboard.Os);
        clipboard.Content = [(UnicodeText, Bytes("newer"))]; clipboard.Sequence++;
        Assert.Equal("kept-newer-copy", Status(Finish(1, Done())["structuredContent"]!["clipboard"]!.AsObject()));
        Assert.Equal("newer", clipboard.Text);
        Assert.False(Clipboard.Lending);
    }

    [Fact]
    public void Another_text_lent_since_the_paste_is_not_given_back_with_it()
    {
        var clipboard = new Fake();
        Clipboard.Write("next", clipboard.Os);
        Assert.Null(Finish(1, Done())["structuredContent"]!["clipboard"]);
        Assert.Equal("next", clipboard.Text);
        Clipboard.Restore(clipboard.Os);
    }

    // Codex and Antigravity share one server between their conversations (McpConversations.cs).
    [Fact]
    public void A_conversation_neither_reads_replaces_nor_ends_the_loan_of_another_one()
    {
        var clipboard = new Fake();
        object mine = new McpServer.SessionState("codex"), theirs = new McpServer.SessionState("codex");
        Clipboard.Write("mine", clipboard.Os, mine);
        Assert.Throws<ActionRefusedException>(() => Clipboard.RequireNotLentElsewhere(theirs));
        Assert.Throws<ActionRefusedException>(() => Clipboard.Write("theirs", clipboard.Os, theirs));
        Assert.Equal("nothing-lent", Status(Clipboard.RestoreFor(theirs)));
        Assert.Null(Clipboard.RestorePasted("mine", theirs));
        Assert.Equal((null, "mine"), (Clipboard.LentText(theirs), Clipboard.LentText(mine)));
        Assert.Equal("mine", clipboard.Text);
        // Its own conversation goes on as before: written again, given back; then the clipboard is free for the other one.
        Clipboard.RequireNotLentElsewhere(mine);
        Assert.Equal("verified", Status(Clipboard.Write("mine again", clipboard.Os, mine)));
        Assert.Equal("given-back", Status(Clipboard.RestoreFor(mine)));
        Assert.Equal("user", clipboard.Text);
        Clipboard.Write("theirs", clipboard.Os, theirs);
        // A copy the user made since ends the loan: nobody waits for it.
        clipboard.Content = [(UnicodeText, Bytes("newer"))]; clipboard.Sequence++;
        Clipboard.RequireNotLentElsewhere(mine);
        Assert.Equal("verified", Status(Clipboard.Write("mine", clipboard.Os, mine)));
        Assert.Equal("given-back", Status(Clipboard.RestoreFor(mine)));
        Assert.Equal("newer", clipboard.Text);
    }

    // A give-back that failed until no further try was armed left the other conversations refused for as long as it lasted.
    [Fact]
    public void Past_its_time_a_loan_that_could_not_be_given_back_is_ended_by_any_conversation()
    {
        object mine = new McpServer.SessionState("codex"), theirs = new McpServer.SessionState("codex");
        var (clock, now) = (Clipboard.Clock, 0L);
        Clipboard.Clock = () => now;
        try
        {
            foreach (var ending in new[] { "write", "restore", "read or paste" })
            {
                var clipboard = new Fake();
                Clipboard.Write("mine", clipboard.Os, mine);
                now += Clipboard.LendMs;
                clipboard.OpenFailures = int.MaxValue; // another application holds the clipboard for longer than every retry
                for (var attempt = 0; attempt < 12; attempt++) Assert.Throws<InvalidOperationException>(() => Clipboard.Restore(clipboard.Os));
                // Still impossible to give back: the text of the other conversation is still there.
                Assert.Throws<ActionRefusedException>(() => Clipboard.Write("theirs", clipboard.Os, theirs));
                Assert.Equal("mine", clipboard.Text);
                clipboard.OpenFailures = 0;
                if (ending == "write")
                {
                    Assert.Equal("verified", Status(Clipboard.Write("theirs", clipboard.Os, theirs)));
                    Assert.Equal("theirs", Clipboard.LentText(theirs));
                    Assert.Throws<ActionRefusedException>(() => Clipboard.RequireNotLentElsewhere(mine)); // a loan of its own, with its own minute
                }
                if (ending == "read or paste") Clipboard.RequireNotLentElsewhere(theirs); else Assert.Equal("given-back", Status(Clipboard.RestoreFor(theirs)));
                Assert.Equal("user", clipboard.Text);
                Assert.False(Clipboard.Lending);
            }
        }
        finally { Clipboard.Clock = clock; }
    }

    [Fact]
    public void A_give_back_refused_once_the_text_is_gone_holds_no_other_conversation()
    {
        var clipboard = new Fake();
        object mine = new McpServer.SessionState("codex"), theirs = new McpServer.SessionState("codex");
        Clipboard.Write("mine", clipboard.Os, mine);
        clipboard.PutFailures = 1; // emptied, then a format of the user's refused
        Assert.Throws<InvalidOperationException>(() => Clipboard.RestoreFor(mine));
        Clipboard.RequireNotLentElsewhere(theirs);
        Assert.Equal("verified", Status(Clipboard.Write("theirs", clipboard.Os, theirs)));
        Assert.Throws<ActionRefusedException>(() => Clipboard.RequireNotLentElsewhere(mine));
        Assert.Equal("given-back", Status(Clipboard.RestoreFor(theirs)));
        Assert.Equal("user", clipboard.Text);
    }

    [Fact]
    public void A_copy_or_paste_command_waits_for_the_loan_of_another_conversation()
    {
        var clipboard = new Fake();
        McpServer.SessionState New() => new("codex") { BoundWindow = (0, "", "", 0) };
        McpServer.SessionState mine = New(), theirs = New();
        static JsonObject Element(int index, string role, string name) => new() { ["index"] = index, ["role"] = role, ["name"] = name, ["visible"] = true, ["ancestors"] = new JsonArray() };
        static void Click(McpServer.SessionState state, string role, string name, string kind = "click")
        {
            var target = Element(1, role, name);
            McpServer.CheckGestureForTest(state, new JsonObject { ["kind"] = kind }, new JsonObject { ["elements"] = new JsonArray(Element(0, "window", "App"), target) }, target, "App");
        }
        static void Menu(McpServer.SessionState state, string path) =>
            McpServer.CheckGestureForTest(state, new JsonObject { ["kind"] = "menu", ["path"] = path }, new JsonObject { ["elements"] = new JsonArray(Element(0, "window", "App")) }, "App");
        (string Role, string Name)[] commands = [("button", "Paste"), ("splitbutton", "Coller"), ("menuitem", "Paste Ctrl+V"), ("menuitem", "Coller sans mise en forme"), ("button", "Copy"), ("menuitem", "Couper\tCtrl+X"), ("button", Explorer.PasteLabel())];
        Clipboard.Write("mine", clipboard.Os, mine);
        try
        {
            foreach (var (role, name) in commands)
            {
                Assert.True(Record.Exception(() => Click(theirs, role, name)) is ActionRefusedException, name);
                Click(mine, role, name);
            }
            foreach (var path in new[] { "Edit > Paste", "Édition > Copier" })
            {
                Assert.Throws<ActionRefusedException>(() => Menu(theirs, path));
                Menu(mine, path);
            }
            // Neither another command, nor a name that only holds the word, nor a gesture that runs no command.
            Click(theirs, "button", "Cutlery"); Click(theirs, "listitem", "Copy of the plan"); Click(theirs, "edit", "Paste"); Menu(theirs, "Edit > Find");
            Click(theirs, "button", "Paste", "hover");
        }
        finally { Clipboard.RestoreFor(mine); }
        foreach (var (role, name) in commands) Click(theirs, role, name); // nothing lent any more
    }

    const string ChildVariable = "NEXUS_TEST_PASTED_LOAN";
    [Fact]
    public void An_act_gives_the_clipboard_back_once_its_paste_is_read_in_the_field()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        var report = OtherDesktop.Run(typeof(ClipboardLoanTests), nameof(Child_on_the_other_desktop), ChildVariable);
        var all = report.ToJsonString();
        Assert.True(report["failed"] is null, all);
        foreach (var (name, sent) in new[] { ("taken", 1), ("one of two", 3), ("ignored", 1) }) Assert.True(report[name]!["answer"]![0]!["keySequence"]!["delivered"].I() == sent, all);
        Assert.True(report["taken"]!["clipboard"].S() == "user" && report["taken"]!["said"].S() == "given-back", all);
        // Sent, but nothing of it in the field: the text may still be needed.
        Assert.True(report["ignored"]!["clipboard"].S() == "lent text" && report["ignored"]!["said"] is null, all);
        Assert.True(report["one of two"]!["clipboard"].S() == "lent text" && report["one of two"]!["said"] is null, all);
        // The text of another conversation is never pasted for this one: nothing was sent, and its loan goes on.
        // Nor copied over: its own Ctrl+V would then paste that copy.
        foreach (var keys in Elsewhere)
        {
            var refused = report[keys]!;
            Assert.True(refused["answer"]![0]!["mark"].S() == "✗" && refused["answer"]![0]!["keySequence"]?["delivered"]?.I() is null or 0, all);
            Assert.EndsWith("The clipboard holds the text of another conversation for a minute at most; nothing was read, written, copied or pasted. Try again then", refused["answer"]![0]!["message"].S(), StringComparison.Ordinal);
            Assert.Equal("lent text", refused["clipboard"].S());
        }
    }

    static readonly string[] Elsewhere = ["maj+insert ctrl+v", "ctrl+c", "ctrl+x", "ctrl+insert", "maj+suppr"];

    // Does nothing in a normal run: only the test above starts it, on its own desktop. The engine runs in this process, on
    // the simulated clipboard; the window's fields never read the real one.
    [Fact]
    public void Child_on_the_other_desktop()
    {
        if (Environment.GetEnvironmentVariable(ChildVariable) is not { Length: > 0 } path) return;
        var report = new JsonObject();
        try
        {
            Program.HelperExecutable = SelfTest.Engine;
            using var lab = new ActSpeedTests.SpeedLab("pasted_text_lab.ps1");
            var state = new McpServer.SessionState("claude");
            // "Takes" holds the focus at first; the Tab of the second act leaves it on "Ignores".
            foreach (var (name, keys) in new[] { ("taken", "Ctrl+V"), ("one of two", "ctrl+v tab ctrl+v"), ("ignored", "ctrl+v") }.Concat(Elsewhere.Select(keys => (keys, keys))))
            {
                var clipboard = new Fake();
                Clipboard.Write("lent text", clipboard.Os, Elsewhere.Contains(name) ? new McpServer.SessionState("claude") : state);
                var steps = new JsonArray(new JsonObject { ["kind"] = "key", ["key"] = keys });
                var answer = McpServer.CallTool(state, "act", new JsonObject { ["window"] = lab.Window, ["fallback"] = false, ["steps"] = steps }, false);
                report[name] = new JsonObject { ["clipboard"] = clipboard.Text, ["said"] = answer["structuredContent"]!["clipboard"]?["status"]?.DeepClone(), ["answer"] = answer["structuredContent"]!["steps"]?.DeepClone() };
                Clipboard.Restore(clipboard.Os);
            }
        }
        catch (Exception error) { report["failed"] = error.ToString(); }
        OtherDesktop.WriteReport(path, report);
    }
}
