// Everyday controls driven by the built engine and judged on what the application itself was told (hunt of 26/12/2026): gestures
// that answered ✓ or « = » while the application had received nothing or something else, and gestures that failed or
// stayed « ~ » although they could be done and read back. The windows and the engine run on a desktop of their own.
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class EverydayControlsTests
{
    const string ChildVariable = "NEXUS_TEST_EVERYDAY_CONTROLS";
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern nint GetDesktopWindow();
    // One step: its window, the step, the mark expected, the line the application must have written (null: none asked for).
    sealed record Case(string Window, object Step, string Mark, string? Told = null);
    static readonly string Date = new DateTime(2026, 6, 5).ToShortDateString();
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
        new("winforms", new { kind = "typeText", target = "edit:Phone", text = "654321" }, "✓", "phone 65 43 21"),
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
        new("wpf", new Dictionary<string, object> { ["do"] = "check", ["target"] = "checkbox:Everything" }, "✓"),
        new("wpf", new Dictionary<string, object> { ["do"] = "uncheck", ["target"] = "checkbox:Everything" }, "✓"),
        new("wpf", new { kind = "setValue", target = "edit:Notes", value = "a b" }, "✓"),
        new("wpf", new { kind = "setValue", target = "edit:Notes", value = "a\nb" }, "✓"),
        new("wpf", new { kind = "click", target = "button:" + new DateTime(2026, 12, 7).ToLongDateString() }, "✓", "day 2026-12-07"),
    ];

    sealed class Lab : IDisposable
    {
        readonly Process process;
        readonly List<string> told = [];
        public readonly JsonNode Windows;
        public Lab()
        {
            var start = new ProcessStartInfo("powershell.exe") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = new System.Text.UTF8Encoding(false) };
            foreach (var argument in new[] { "-NoProfile", "-STA", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(TestEnvironment.RepositoryRoot, "tests", "fixtures", "everyday_controls_lab.ps1") }) start.ArgumentList.Add(argument);
            process = Process.Start(start)!;
            var ready = process.StandardOutput.ReadLineAsync();
            if (!ready.Wait(TimeSpan.FromSeconds(60)) || ready.Result is null) { Dispose(); throw new InvalidOperationException("The everyday controls lab did not start"); }
            Windows = JsonNode.Parse(ready.Result)!;
            new Thread(() => { while (process.StandardOutput.ReadLine() is { } line) lock (told) told.Add(line); }) { IsBackground = true }.Start();
        }
        public void Clear() { lock (told) told.Clear(); }
        public List<string> Told() { lock (told) return [.. told]; }
        public void Dispose() { try { process.Kill(true); } catch (InvalidOperationException) { } process.Dispose(); }
    }

    [Fact]
    public void Everyday_controls_do_what_the_answer_says_and_the_answer_says_what_they_did()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        var report = OtherDesktop.Run(typeof(EverydayControlsTests), nameof(Child_on_the_other_desktop), ChildVariable);
        var wrong = report["wrong"]!.AsArray().Select(w => w!.GetValue<string>()).ToList();
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
        Assert.Equal(Cases.Length, report["done"]!.GetValue<int>());
    }

    // Does nothing in a normal run: only the test above starts it, on its own desktop.
    [Fact]
    public void Child_on_the_other_desktop()
    {
        if (Environment.GetEnvironmentVariable(ChildVariable) is not { Length: > 0 } report) return;
        using var lab = new Lab();
        using var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
        server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "everyday-controls-test", version = "1" } });
        var wrong = new JsonArray(); var done = 0;
        foreach (var (name, step, mark, expected) in Cases)
        {
            var window = lab.Windows[name]!.GetValue<long>();
            server.Rpc("tools/call", new { name = "look", arguments = new { window } });
            lab.Clear();
            var reply = SelfTest.Data(server.Rpc("tools/call", new { name = "act", arguments = new { window, steps = new[] { step }, fallback = false } }));
            var answered = (reply["steps"] as JsonArray)?[0] ?? reply;
            bool Heard() => expected == null || lab.Told().Contains(expected);
            for (var clock = Stopwatch.StartNew(); !Heard() && clock.ElapsedMilliseconds < 2000; Thread.Sleep(20)) { }
            var heard = string.Join(" | ", lab.Told());
            var harm = heard.Contains("menu 901", StringComparison.Ordinal); // a greyed submenu's command never runs
            var got = answered["mark"]?.GetValue<string>() ?? "✗";
            if (got != mark || !Heard() || harm) wrong.Add($"{name} {System.Text.Json.JsonSerializer.Serialize(step)}: expected {mark}, got {answered.ToJsonString()}; the application was told: {heard}");
            done++;
        }
        OtherDesktop.WriteReport(report, new JsonObject { ["wrong"] = wrong, ["done"] = done });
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
    public void A_masked_field_holds_the_letters_and_digits_asked_for_whatever_its_mask_adds()
    {
        Assert.True(Program.MaskHolds("12 34 __", "1234"));
        Assert.True(Program.MaskHolds("__ __ __", "")); // cleared
        Assert.False(Program.MaskHolds("__ __ __", "abc"));
        Assert.False(Program.MaskHolds("__ __ __", "--")); // nothing of it was taken
        Assert.False(Program.MaskHolds("12 34 56", "1234567"));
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
