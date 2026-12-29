// Everyday controls driven by the built engine and judged on what the application itself was told (hunt of 26/12/2026): gestures
// that answered ✓ or « = » while the application had received nothing or something else, and gestures that failed or
// stayed « ~ » although they could be done and read back. The windows and the engine run on a desktop of their own.
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class EverydayControlsTests
{
    const string ChildVariable = "NEXUS_TEST_EVERYDAY_CONTROLS", NetChildVariable = "NEXUS_TEST_EVERYDAY_CONTROLS_NET";
    static readonly string PowerShell7 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PowerShell", "7", "pwsh.exe");
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern nint GetDesktopWindow();
    // One step: its window, the step, the mark expected, the line the application must have written (null: none asked for), and a
    // line it must not have written.
    sealed record Case(string Window, object Step, string Mark, string? Told = null, string? Never = null);
    static readonly string Date = new DateTime(2026, 6, 5).ToShortDateString();
    static readonly string Unpadded = System.Text.RegularExpressions.Regex.Replace(new DateTime(2026, 8, 7).ToShortDateString(), @"\b0", "");
    static readonly Case[] Cases =
    [
        // A combo box whose list is always shown (a Font dialog) « did not close », so nothing was ever chosen in it.
        new("win32", new { kind = "select", target = "combobox:Style", option = "Italic" }, "✓", "chosen Style"),
        // A combo box with pictures: its labels were cut at four characters, « Green » was absent from the list.
        new("win32", new { kind = "select", target = "combobox:Color", option = "Turquoise" }, "✓", "chosen Color"),
        new("win32", new { kind = "click", target = "listitem:Green" }, "✓", "chosen Color"),
        // A box with three states: uncheck stopped at the mixed state.
        new("win32", new Dictionary<string, object> { ["do"] = "check", ["target"] = "Shared" }, "✓"),
        new("win32", new Dictionary<string, object> { ["do"] = "uncheck", ["target"] = "Shared" }, "✓"),
        new("win32", new { kind = "setValue", target = "edit:Code", value = "abc" }, "✓"),
        // A text that differs by its spaces or line breaks only was « already there ».
        new("win32", new { kind = "setValue", target = "document:Notes", value = "a b" }, "✓"),
        new("win32", new { kind = "setValue", target = "document:Notes", value = "a\nb" }, "✓"),
        new("win32", new { kind = "typeText", target = "document:Notes", text = "\n" }, "✓"),
        new("win32", new { kind = "setValue", target = "document:Notes", value = "a\nb\n" }, "="),
        // A rich text field publishes a line break it does not hold: text added after it was never read back.
        new("win32", new { kind = "setValue", target = "document:Letter", value = "Dear" }, "✓"),
        new("win32", new { kind = "typeText", target = "document:Letter", text = "est" }, "✓"),
        new("win32", new { kind = "click", target = "tab:Week" }, "✓", "tab changed"),
        // A click on a tree item with a box toggled that box, or did nothing; check and uncheck change it.
        new("win32", new { kind = "click", target = "treeitem:Extras", expect = new { all = new object[] { new { selector = new { role = "treeitem", name = "Extras" }, field = "selected", equals = true }, new { selector = new { role = "treeitem", name = "Extras" }, field = "checked", equals = false } } } }, "✓", "part selected"),
        new("win32", new Dictionary<string, object> { ["do"] = "check", ["target"] = "treeitem:Core" }, "✓"),
        new("win32", new Dictionary<string, object> { ["do"] = "uncheck", ["target"] = "treeitem:Core" }, "✓"),
        // A line out of view: the list was scrolled to it, then the click refused because its scroll bar had changed.
        new("win32", new { kind = "click", target = "listitem:City 35" }, "✓", "chosen Cities"),
        new("win32", new { kind = "menu", path = "File > Open" }, "~", "menu 900"),
        // No person opens a greyed submenu: its command must not run.
        new("win32", new { kind = "menu", path = "File > Export > As text" }, "✗"),
        // The application read an empty field while the step was ✓.
        new("winforms", new { kind = "setValue", target = "edit:Phone", value = "123456" }, "✓", "phone 12 34 56"),
        new("winforms", new { kind = "setValue", target = "edit:Phone", value = "77" }, "✓", "phone 77"),
        new("winforms", new { kind = "setValue", target = "edit:Phone", value = "abc" }, "~"),
        new("winforms", new { kind = "setValue", target = "edit:Phone", value = "" }, "✓"),
        new("winforms", new { kind = "typeText", target = "edit:Phone", text = "654321" }, "✓", "phone 65 43 21"),
        // After a mask filled in part: the new characters go to its first free place, the field is never emptied.
        new("winforms", new { kind = "setValue", target = "edit:Phone", value = "1234" }, "✓", "phone 12 34"),
        new("winforms", new { kind = "typeText", target = "edit:Phone", text = "56" }, "✓", "phone 12 34 56", Never: "phone "),
        // Digits in another place, or without the sign or the decimal mark asked for, are another value.
        new("winforms", new { kind = "setValue", target = "edit:Day", value = "06/05/2026" }, "✓", "day 06/05/2026"),
        new("winforms", new { kind = "setValue", target = "edit:Day", value = "6/5/2026" }, "~"),
        new("winforms", new { kind = "setValue", target = "edit:Day", value = "0605" }, "✓"),
        new("winforms", new { kind = "typeText", target = "edit:Day", text = "2027" }, "✓", "day 06/05/2027"),
        new("winforms", new { kind = "setValue", target = "edit:Amount", value = "1250" }, "✓", "amount 1250"),
        new("winforms", new { kind = "setValue", target = "edit:Amount", value = "12.5" }, "~"),
        new("winforms", new { kind = "setValue", target = "edit:Amount", value = "-7" }, "~"),
        // An ordinary field its application rewrites receives the text once, whatever becomes of it.
        new("winforms", new { kind = "setValue", target = "edit:Scan", value = "12345" }, "~", "added 12345"),
        new("winforms", new { kind = "setValue", target = "edit:Upper", value = "hello" }, "~", "upper HELLO", Never: "upper OLLEH"),
        new("winforms", new { kind = "setValue", target = "edit:Digits", value = "-12.5" }, "~", "digits 125"),
        new("winforms", new Dictionary<string, object> { ["do"] = "check", ["target"] = "checkbox:Everything" }, "✓", "everything Checked"),
        new("winforms", new Dictionary<string, object> { ["do"] = "uncheck", ["target"] = "checkbox:Everything" }, "✓", "everything Unchecked"),
        new("winforms", new { kind = "click", target = "listitem:Large" }, "✓", "size Large"),
        new("winforms", new { kind = "click", target = "listitem:Town 35" }, "✓", "town 35"),
        new("winforms", new { kind = "typeText", target = "document:Letter", text = "hello" }, "✓"),
        new("winforms", new { kind = "typeText", target = "document:Letter", text = "you" }, "✓"),
        new("winforms", new { kind = "menu", path = "File > Open" }, "~", "open"),
        new("winforms", new { kind = "menu", path = "File > Save" }, "~", "save"), // its own name, not « Save as... »
        new("winforms", new { kind = "menu", path = "File > Print" }, "✗"),
        // The box of a date picker showed the date while the application still had none.
        new("wpf", new { kind = "setValue", selector = new { role = "edit", automationId = "PART_TextBox" }, value = Date }, "✓", "due 2026-06-05"),
        // The picker writes the date in its own form: the same day, month and year in the same places.
        new("wpf", new { kind = "setValue", selector = new { role = "edit", automationId = "PART_TextBox" }, value = Unpadded }, "✓", "due 2026-08-07"),
        new("wpf", new Dictionary<string, object> { ["do"] = "check", ["target"] = "checkbox:Everything" }, "✓"),
        new("wpf", new Dictionary<string, object> { ["do"] = "uncheck", ["target"] = "checkbox:Everything" }, "✓"),
        new("wpf", new { kind = "setValue", target = "edit:Notes", value = "a b" }, "✓"),
        new("wpf", new { kind = "setValue", target = "edit:Notes", value = "a\nb" }, "✓"),
        new("wpf", new { kind = "click", target = "button:" + new DateTime(2026, 12, 7).ToLongDateString() }, "✓", "day 2026-12-07"),
    ];
    // The same promises on the WinForms of the .NET runtime, whose tree items can be aimed at by name.
    static readonly Case[] NetCases =
    [
        new("net", new { kind = "click", target = "treeitem:Extras" }, "✓", "part Extras", Never: "box Extras True"),
        new("net", new Dictionary<string, object> { ["do"] = "check", ["target"] = "treeitem:Core" }, "✓", "box Core True"),
        new("net", new Dictionary<string, object> { ["do"] = "uncheck", ["target"] = "treeitem:Core" }, "✓", "box Core False"),
        new("net", new { kind = "setValue", target = "edit:Phone", value = "1234" }, "✓", "phone 12 34"),
        new("net", new { kind = "typeText", target = "edit:Phone", text = "56" }, "✓", "phone 12 34 56", Never: "phone "),
        new("net", new { kind = "setValue", target = "edit:Scan", value = "12345" }, "~", "added 12345"),
    ];

    sealed class Lab : IDisposable
    {
        readonly Process process;
        readonly List<string> told = [];
        public readonly JsonNode Windows;
        public Lab(string shell, string script)
        {
            var start = new ProcessStartInfo(shell) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = new System.Text.UTF8Encoding(false) };
            foreach (var argument in new[] { "-NoProfile", "-STA", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(TestEnvironment.RepositoryRoot, "tests", "fixtures", script) }) start.ArgumentList.Add(argument);
            process = Process.Start(start)!;
            try
            {
                var ready = process.StandardOutput.ReadLineAsync();
                if (!ready.Wait(TimeSpan.FromSeconds(60)) || ready.Result is null) throw new InvalidOperationException("The everyday controls lab did not start");
                Windows = JsonNode.Parse(ready.Result)!;
            }
            catch { Dispose(); throw; } // never leave the lab process behind, whatever its first line
            new Thread(() => { while (process.StandardOutput.ReadLine() is { } line) lock (told) told.Add(line); }) { IsBackground = true }.Start();
        }
        public void Clear() { lock (told) told.Clear(); }
        public List<string> Told() { lock (told) return [.. told]; }
        public void Dispose() { try { process.Kill(true); process.WaitForExit(5000); } catch (InvalidOperationException) { } process.Dispose(); }
    }

    [Fact]
    public void A_lab_that_starts_badly_leaves_no_process_behind()
    {
        var script = Path.Combine(TestEnvironment.SharedHome, "bad-lab-" + Guid.NewGuid().ToString("N") + ".ps1");
        File.WriteAllText(script, "[IO.File]::WriteAllText($PSCommandPath + '.pid', $PID); 'not JSON'; Start-Sleep 60");
        try
        {
            Assert.ThrowsAny<System.Text.Json.JsonException>(() => new Lab("powershell.exe", script)); // an absolute path is taken as it is
            Assert.DoesNotContain(Process.GetProcesses(), p => p.Id == int.Parse(File.ReadAllText(script + ".pid"), System.Globalization.CultureInfo.InvariantCulture) && p.ProcessName == "powershell");
        }
        finally { File.Delete(script); File.Delete(script + ".pid"); }
    }

    [Fact]
    public void Everyday_controls_do_what_the_answer_says_and_the_answer_says_what_they_did()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        Judge(nameof(Child_on_the_other_desktop), ChildVariable, Cases);
    }

    [Fact]
    public void Everyday_controls_of_the_dotnet_runtime_do_what_the_answer_says()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        Assert.SkipUnless(File.Exists(PowerShell7), "PowerShell 7 is not installed.");
        Judge(nameof(Net_child_on_the_other_desktop), NetChildVariable, NetCases);
    }

    static void Judge(string child, string variable, Case[] cases)
    {
        var report = OtherDesktop.Run(typeof(EverydayControlsTests), child, variable);
        var wrong = report["wrong"]!.AsArray().Select(w => w!.GetValue<string>()).ToList();
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
        Assert.Equal(cases.Length, report["done"]!.GetValue<int>());
    }

    // They do nothing in a normal run: only the tests above start them, on their own desktop.
    [Fact]
    public void Child_on_the_other_desktop() => Drive(ChildVariable, "powershell.exe", "everyday_controls_lab.ps1", Cases);
    [Fact]
    public void Net_child_on_the_other_desktop() => Drive(NetChildVariable, PowerShell7, "everyday_controls_net_lab.ps1", NetCases);

    static void Drive(string variable, string shell, string script, Case[] cases)
    {
        if (Environment.GetEnvironmentVariable(variable) is not { Length: > 0 } report) return;
        try { DriveLab(report, shell, script, cases); }
        catch (Exception e) { OtherDesktop.WriteReport(report, new JsonObject { ["wrong"] = new JsonArray(e.ToString()), ["done"] = 0 }); throw; }
    }

    static void DriveLab(string report, string shell, string script, Case[] cases)
    {
        using var lab = new Lab(shell, script);
        using var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
        server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "everyday-controls-test", version = "1" } });
        var wrong = new JsonArray(); var done = 0;
        foreach (var (name, step, mark, expected, never) in cases)
        {
            var window = lab.Windows[name]!.GetValue<long>();
            server.Rpc("tools/call", new { name = "look", arguments = new { window } });
            lab.Clear();
            var reply = SelfTest.Data(server.Rpc("tools/call", new { name = "act", arguments = new { window, steps = new[] { step }, fallback = false } }));
            var answered = (reply["steps"] as JsonArray)?[0] ?? reply;
            bool Heard() => expected == null || lab.Told().Contains(expected);
            for (var clock = Stopwatch.StartNew(); !Heard() && clock.ElapsedMilliseconds < 2000; Thread.Sleep(20)) { }
            var heard = string.Join(" | ", lab.Told());
            // A greyed submenu's command never runs, and no text is ever sent twice.
            var harm = heard.Contains("menu 901", StringComparison.Ordinal) || never != null && lab.Told().Contains(never) || lab.Told().Count(l => l.StartsWith("added ", StringComparison.Ordinal)) > 1;
            var got = answered["mark"]?.GetValue<string>() ?? "✗";
            if (got != mark || !Heard() || harm) wrong.Add($"{name} {System.Text.Json.JsonSerializer.Serialize(step)}: expected {mark}, got {answered.ToJsonString()}; the application was told: {heard}");
            done++;
        }
        OtherDesktop.WriteReport(report, new JsonObject { ["wrong"] = wrong, ["done"] = done });
    }

    const string BatchVariable = "NEXUS_TEST_EVERYDAY_BATCHES";
    [Fact]
    public void Each_text_of_a_batch_is_judged_on_the_field_as_it_is_then_and_follows_a_tab()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        var report = OtherDesktop.Run(typeof(EverydayControlsTests), nameof(Batches_on_the_other_desktop), BatchVariable);
        Assert.True(report["failed"] is null, report.ToJsonString());
        Assert.True(report["cleared"].S() == "✓✓✓", report.ToJsonString());
        Assert.True(report["twice"].S() == "✓✓✓", report.ToJsonString());
        Assert.True(report["tabbed"].S() == "✓~✓", report.ToJsonString());
        Assert.True(report["next act"].S() == "✓", report.ToJsonString());
        // The field a step names is the one in use, whether that step had to write in it or not; a batch refused as a whole changes nothing.
        Assert.True(report["same batch"].S() == "✓=✓", report.ToJsonString());
        Assert.True(report["other field"].S() == "✓" && report["already so"].S() == "=" && report["after already so"].S() == "✓", report.ToJsonString());
        Assert.True(report["refused batch"].S().StartsWith(" {", StringComparison.Ordinal) && report["after refused batch"].S() == "✓", report.ToJsonString());
        Assert.True(report["learned"].S() == "✓✓✓" && report["replayed"].S() == "✓✓✓", report.ToJsonString());
    }

    // Does nothing in a normal run: only the test above starts it, on its own desktop.
    [Fact]
    public void Batches_on_the_other_desktop()
    {
        if (Environment.GetEnvironmentVariable(BatchVariable) is not { Length: > 0 } report) return;
        var result = new JsonObject();
        try
        {
            using var lab = new Lab("powershell.exe", "tab_fields_lab.ps1");
            using var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
            server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "everyday-batches-test", version = "1" } });
            var window = lab.Windows["form"]!.GetValue<long>();
            void Act(string name, string? told, params object[] steps) => Send(name, told, new { window, steps, fallback = false });
            void Send(string name, string? told, object arguments)
            {
                server.Rpc("tools/call", new { name = "look", arguments = new { window } });
                lab.Clear();
                var reply = SelfTest.Data(server.Rpc("tools/call", new { name = "act", arguments }));
                for (var clock = Stopwatch.StartNew(); (told == null || !lab.Told().Contains(told)) && clock.ElapsedMilliseconds < (told == null ? 300 : 2000); Thread.Sleep(20)) { }
                var marks = string.Concat((reply["steps"] as JsonArray ?? []).Select(s => s!["mark"].S()));
                result[name] = lab.Told().LastOrDefault() == told ? marks : $"{marks} {reply.ToJsonString()} told: {string.Join(" | ", lab.Told())}";
            }
            var clear = new Dictionary<string, object> { ["do"] = "clear", ["target"] = "edit:Last" };
            var zero = new { kind = "typeText", target = "edit:Last", text = "0" };
            Act("cleared", "Last=7", new { kind = "setValue", target = "edit:Last", value = "12" }, clear, new { kind = "typeText", target = "edit:Last", text = "7" });
            Act("twice", "Last=00", clear, zero, zero);
            Act("tabbed", "Last=0034", new { kind = "typeText", target = "edit:First", text = "Anna" }, new { kind = "key", key = "tab" }, new { kind = "typeText", text = "34" });
            // The field reached by the Tab is now the one in use.
            Act("next act", "Last=00345", new { kind = "typeText", text = "5" });
            object First(string text) => new { kind = "typeText", target = "edit:First", text };
            object Same(string value) => new { kind = "setValue", target = "edit:Last", value };
            Act("same batch", "Last=003456", First("a"), Same("00345"), new { kind = "typeText", text = "6" });
            Act("other field", "First=Annaab", First("b"));
            Act("already so", null, Same("003456"));
            Act("after already so", "Last=0034567", new { kind = "typeText", text = "7" });
            Act("refused batch", "refused", First("c"), new { kind = "setValue", value = "no field" });
            Act("after refused batch", "Last=00345678", new { kind = "typeText", text = "8" });
            // A routine that adds two texts to one field: learned, then replayed.
            var added = new { kind = "typeText", target = "edit:Last", text = "{{a}}" };
            Send("learned", "Last=AB", new { window, steps = new object[] { clear, added, new { kind = "typeText", target = "edit:Last", text = "{{b}}" } }, remember = "two", @params = new { a = "A", b = "B" }, fallback = false });
            Send("replayed", "Last=CD", new { window, routine = "two", @params = new { a = "C", b = "D" }, fallback = false });
        }
        catch (Exception e) { result["failed"] = e.ToString(); }
        OtherDesktop.WriteReport(report, result);
    }

    [Fact]
    public void A_box_with_three_states_is_toggled_until_it_is_right_and_never_on_a_state_not_read_back()
    {
        (int State, int Toggles) Run(int state, bool? check, bool late = false)
        {
            var toggles = 0;
            ComWorker.ToggleTo(check, () => state, () => { toggles++; if (!late) state = state switch { 0 => 1, 1 => 2, _ => 0 }; });
            return (state, toggles);
        }
        Assert.Equal((0, 2), Run(1, false));
        Assert.Equal((1, 2), Run(2, true));
        Assert.Equal((1, 1), Run(0, true));
        Assert.Equal((2, 1), Run(1, null)); // a mere click
        Assert.Equal((2, 1), Run(2, true, late: true)); // the new state is not published yet: never a second toggle
        var on = 1; var flips = 0;
        ComWorker.ToggleTo(true, () => on, () => { flips++; on = 0; }); // two states only
        Assert.Equal(1, flips);
    }

    [Fact]
    public void A_masked_field_holds_each_character_asked_for_in_its_place_and_only_separators_beside()
    {
        static bool Set(string blank, string shown, string text) => Program.MaskHolds(blank, 0, shown, text);
        static bool Added(string before, string shown, string text) => Program.MaskHolds(before, Program.MaskFreePlace(before), shown, text);
        Assert.True(Set("__ __ __", "12 34 __", "1234"));
        Assert.True(Set("__ __ __", "12 34 56", "12 34 56"));
        Assert.True(Set("__ __ __", "__ __ __", "")); // cleared
        Assert.False(Set("__ __ __", "__ __ __", "abc"));
        Assert.False(Set("__ __ __", "__ __ __", "--")); // nothing of it was taken
        Assert.False(Set("__ __ __", "12 34 56", "1234567"));
        Assert.True(Set("__/__/____", "06/05/2026", "06/05/2026"));
        Assert.True(Set("__/__/____", "06/05/2026", "06052026"));
        Assert.False(Set("__/__/____", "65/20/26__", "6/5/2026")); // digits in another place
        Assert.False(Set("____", "125_", "12.5"));
        Assert.False(Set("____", "7___", "-7"));
        Assert.False(Set("__.__", "12.50", "1250")); // a decimal mark nobody asked for
        Assert.False(Set("-__", "-7_", "7"));
        Assert.False(Set("+33 _ __", "+33 6 12", "612")); // digits of the mask itself
        Assert.False(Set("____", "1_2_", "12"));
        Assert.True(Added("12 34 __", "12 34 56", "56"));
        Assert.True(Added("06/05/____", "06/05/2027", "2027"));
        Assert.True(Added("12.__", "12.5_", "5"));
        Assert.False(Added("12 34 __", "12 34 __", "56"));
        Assert.False(Added("12 34 __", "15 63 4_", "56")); // what it held has moved
        Assert.False(Added("12 34 56", "12 34 56", "7")); // full
    }

    [Fact]
    public void A_date_picker_may_add_zeros_in_front_and_nothing_else()
    {
        Assert.True(Program.SameDate("07/08/2026", "7/8/2026"));
        Assert.True(Program.SameDate("07/08/2026", "07/08/2026"));
        Assert.False(Program.SameDate("08/07/2026", "7/8/2026"));
        Assert.False(Program.SameDate("07/08/2020", "7/8/202"));
        Assert.False(Program.SameDate("07/08/2026", "7-8-2026"));
        Assert.False(Program.SameDate("", ""));
    }

    // The scroll bars around a target do not count; the one the gesture aims at does.
    [Fact]
    public void A_scroll_bar_the_gesture_aims_at_still_belongs_to_its_context()
    {
        static JsonObject Snapshot(string bar, string button) => new()
        {
            ["elements"] = new JsonArray(
                new JsonObject { ["index"] = 0, ["role"] = "list", ["name"] = "Cities", ["ancestors"] = new JsonArray() },
                new JsonObject { ["index"] = 1, ["role"] = "listitem", ["name"] = "City 1", ["ancestors"] = new JsonArray(0) },
                new JsonObject { ["index"] = 2, ["role"] = "scrollbar", ["name"] = bar, ["ancestors"] = new JsonArray(0) },
                new JsonObject { ["index"] = 3, ["role"] = "button", ["name"] = button, ["ancestors"] = new JsonArray(0, 2) }),
        };
        static string Digest(JsonObject snapshot, int context, int? target) => McpServer.NativeContextDigest(snapshot, snapshot["elements"]![context]!.AsObject(), target is { } t ? snapshot["elements"]![t]!.AsObject() : null);
        JsonObject before = Snapshot("Vertical", "Page down"), after = Snapshot("Vertical", "Page up");
        Assert.Equal(Digest(before, 0, 1), Digest(after, 0, 1));
        Assert.NotEqual(Digest(before, 0, 3), Digest(after, 0, 3));
        Assert.NotEqual(Digest(before, 3, null), Digest(after, 3, null));
        Assert.NotEqual(Digest(before, 2, null), Digest(Snapshot("Horizontal", "Page down"), 2, null));
    }

    [Fact]
    public void Lock_files_of_closed_windows_are_removed_and_those_in_use_kept()
    {
        var folder = Path.Combine(TestEnvironment.SharedHome, "locks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string Lock(string name) { var path = Path.Combine(folder, name + ".lock"); File.WriteAllText(path, ""); return path; }
        var closed = Lock("2117533699"); var open = Lock(GetDesktopWindow().ToString(System.Globalization.CultureInfo.InvariantCulture)); var other = Lock("notes"); var used = Lock("2117533701");
        using (new FileStream(used, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete)) // as an agent opens it
        {
            Assert.Equal(0, WindowLock.Prune(folder, DateTimeOffset.UtcNow)); // used today
            Assert.Equal(1, WindowLock.Prune(folder, DateTimeOffset.UtcNow.AddDays(2)));
        }
        Assert.False(File.Exists(closed));
        foreach (var path in new[] { open, other, used }) Assert.True(File.Exists(path), path);
        Assert.Equal(0, WindowLock.Prune(Path.Combine(folder, "none"), DateTimeOffset.UtcNow));
    }
}
