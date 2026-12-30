// Chrome's extension toolbar button and the menu it opens (19/12/2026: uBlock Origin Lite in the user's Chrome, with
// 3.20.22). A click on the button by element failed with « Unexpected HRESULT » (Chrome's views answer E_FAIL to UI
// Automation's Expand and give the button no Invoke), and the menu, a pop-up window the browser window owns, was listed
// by no tool, so its controls could not be reached by element. Here a Chromium for testing (Playwright's, never the
// user's Chrome) runs a fresh profile with a lab extension pinned to its toolbar; the window is never activated.
// NEXUS_TEST_CHROMIUM names another Chromium build; without one the tests are skipped.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public partial class ChromeExtensionMenuTests
{
    static readonly string Extension = Path.Combine(TestEnvironment.RepositoryRoot, "tests", "fixtures", "chromium_extension");
    // An unpacked extension's id as Chromium derives it from its folder: SHA-256 of the absolute path (UTF-16, drive
    // letter in upper case), its first 16 bytes written with the letters a to p.
    static string ExtensionId()
    {
        var path = Path.GetFullPath(Extension);
        if (path.Length > 1 && path[1] == ':') path = char.ToUpperInvariant(path[0]) + path[1..];
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.Unicode.GetBytes(path));
        return string.Concat(hash.Take(16).Select(b => $"{(char)('a' + (b >> 4))}{(char)('a' + (b & 15))}"));
    }
    const string Button = "Nexus Lab Menu";

    [LibraryImport("user32.dll")] private static partial nint GetForegroundWindow();

    static string? Chromium()
    {
        if (Environment.GetEnvironmentVariable("NEXUS_TEST_CHROMIUM") is { Length: > 0 } named && File.Exists(named)) return named;
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ms-playwright");
        if (!Directory.Exists(root)) return null;
        return Directory.GetDirectories(root, "chromium-*").Select(d => Path.Combine(d, "chrome-win64", "chrome.exe")).Where(File.Exists)
            .OrderBy(p => p, StringComparer.Ordinal).LastOrDefault();
    }

    sealed class ChromiumLab : IDisposable
    {
        readonly Process process;
        public readonly long Window;
        public ChromiumLab(string chrome, string page = "about:blank")
        {
            var profile = Path.Combine(TestEnvironment.SharedHome, "chromium-lab-" + Guid.NewGuid().ToString("N")[..8]);
            Directory.CreateDirectory(Path.Combine(profile, "Default"));
            // The lab extension pinned to the toolbar, as uBlock Origin Lite is in the user's Chrome.
            File.WriteAllText(Path.Combine(profile, "Default", "Preferences"), new JsonObject { ["extensions"] = new JsonObject { ["pinned_extensions"] = new JsonArray(ExtensionId()) } }.ToJsonString());
            var start = new ProcessStartInfo(chrome) { UseShellExecute = false, CreateNoWindow = true };
            foreach (var argument in new[] { "--user-data-dir=" + profile, "--load-extension=" + Extension,
                "--no-first-run", "--no-default-browser-check", "--disable-sync", "--disable-features=CalculateNativeWinOcclusion", "--force-renderer-accessibility",
                "--window-position=-32000,-32000", "--window-size=900,600", page })
                start.ArgumentList.Add(argument);
            start.RedirectStandardError = true; // Chromium's own log lines, kept out of the test output
            process = Process.Start(start)!;
            process.ErrorDataReceived += (_, _) => { };
            process.BeginErrorReadLine();
            try
            {
                long found = 0;
                for (var clock = Stopwatch.StartNew(); found == 0 && clock.ElapsedMilliseconds < 30000; Thread.Sleep(100))
                    Win32.EnumWindows((w, _) =>
                    {
                        if (Win32.ProcessOf(w) != process.Id || !Win32.IsWindowVisible(w) || Win32.GetWindow(w, Win32.GW_OWNER) != 0 || Win32.Title(w).Length == 0) return true;
                        found = (long)w;
                        return false;
                    }, 0);
                Window = found;
                Assert.True(Window != 0, "Chromium lab window did not show");
            }
            catch { Dispose(); throw; }
        }
        // The visible pop-up windows the browser window owns (its extension menu, once open).
        public List<long> OwnedPopups()
        {
            var found = new List<long>();
            Win32.EnumWindows((w, _) =>
            {
                if (Win32.ProcessOf(w) == process.Id && Win32.IsWindowVisible(w) && Win32.GetWindow(w, Win32.GW_OWNER) == (nint)Window &&
                    ((uint)Win32.GetWindowLongW(w, -16) & 0x80000000) != 0 && Win32.GetWindowRect(w, out var box) && box.Width >= 60) found.Add((long)w);
                return true;
            }, 0);
            return found;
        }
        // Started while the PC is idle, Windows lets the lab browser come in front by itself (its foreground lock timeout
        // has run out): the foreground assertions then say nothing of the engine and are left out.
        public bool InFront => Win32.ProcessOf(GetForegroundWindow()) == process.Id;
        public void Dispose() { try { process.Kill(true); } catch (InvalidOperationException) { } process.Dispose(); }
    }

    // The failure names the window in front: the lab browser (taken by the engine, or come by itself) or another one.
    static void AssertSameForeground(nint before, ChromiumLab lab)
    {
        var now = GetForegroundWindow();
        if (now == before) return;
        var owner = "none";
        try { if (now != 0) owner = Process.GetProcessById((int)Win32.ProcessOf(now)).ProcessName; } catch (ArgumentException) { owner = "ended"; }
        Assert.Fail($"Foreground changed from {before} to {now} ({owner}, \"{Win32.Title(now)}\"; lab window {lab.Window}, lab in front: {lab.InFront})");
    }
    static JsonObject Structured(JsonNode reply) => SelfTest.Data(reply);

    static JsonObject Look(McpStdioTests.Server server, long window, string? query = null)
    {
        for (var clock = Stopwatch.StartNew(); ; Thread.Sleep(250))
        {
            var look = Structured(server.Rpc("tools/call", new { name = "look", arguments = query is null ? (object)new { window, format = "json" } : new { window, query, format = "json" } }));
            if (query is null || look["elements"]!.AsArray().Any(e => e!["name"]?.GetValue<string>() == query) || clock.ElapsedMilliseconds > 20000) return look;
        }
    }
    static int IndexOf(JsonObject look, string name, string role) =>
        look["elements"]!.AsArray().First(e => e!["name"]?.GetValue<string>() == name && e["role"]!.GetValue<string>() == role)!["index"]!.GetValue<int>();

    static (McpStdioTests.Server Server, ChromiumLab Lab) Start(string page = "about:blank")
    {
        var chrome = Chromium();
        Assert.SkipWhen(chrome is null, "No Chromium for testing (Playwright's) on this PC.");
        var lab = new ChromiumLab(chrome!, page);
        try
        {
            var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
            server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "chrome-extension-menu-test", version = "1" } });
            return (server, lab);
        }
        catch { lab.Dispose(); throw; } // never leave the lab browser behind
    }

    // Opens the lab extension's menu with a click on its toolbar button by element; returns the step and the menu window.
    static (JsonObject Step, long Menu) OpenMenu(McpStdioTests.Server server, ChromiumLab lab, string kind = "click")
    {
        JsonObject reply;
        var attempt = 0;
        do
        {
            // A menu still loading changes the window's tree: the act then refuses before any input (the observed context
            // changed since look), and the window is looked at again, as an agent would.
            var look = Look(server, lab.Window, Button);
            var button = IndexOf(look, Button, "button");
            reply = Structured(server.Rpc("tools/call", new { name = "act", arguments = new
            {
                window = lab.Window, observation = look["observation"]!.GetValue<string>(), then = "none",
                steps = new object[] { new { kind, target = $"[{button}]", fallback = false } },
            } }));
        }
        while (reply["status"]?.GetValue<string>() == "refused" && reply["message"]!.GetValue<string>().Contains("no input sent", StringComparison.Ordinal) && ++attempt < 3);
        var step = (reply["steps"] as JsonArray)?[0] as JsonObject ?? throw new Xunit.Sdk.XunitException($"{kind}: no step in the answer: " + reply.ToJsonString());
        long menu = 0;
        for (var clock = Stopwatch.StartNew(); menu == 0 && clock.ElapsedMilliseconds < 5000; Thread.Sleep(50)) menu = lab.OwnedPopups().FirstOrDefault();
        return (step, menu);
    }

    [Fact]
    public void A_click_by_element_on_an_extension_button_opens_its_menu_in_the_background()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        var (server, lab) = Start();
        using var _s = server; using var _l = lab;
        var foreground = GetForegroundWindow();
        var watched = !lab.InFront;
        var (step, menu) = OpenMenu(server, lab);
        Assert.True(step["status"]!.GetValue<string>() == "verified", step.ToJsonString());
        Assert.StartsWith("background", step["technique"]!.GetValue<string>());
        if (watched) Assert.False(step["foregroundTaken"]!.GetValue<bool>());
        Assert.True(menu != 0, "The extension's menu window did not appear");
        // The button says its menu is open.
        var after = Look(server, lab.Window, Button);
        Assert.True(after["elements"]!.AsArray().First(e => e!["name"]?.GetValue<string>() == Button)!["expanded"]?.GetValue<bool>() == true, after.ToJsonString());
        // An expand step on the open menu's button sends nothing: the menu stays open (a press would toggle it shut).
        var (again, still) = OpenMenu(server, lab, "expand");
        Assert.True(again["status"]!.GetValue<string>() is "verified" or "already-satisfied", again.ToJsonString());
        Assert.Equal(menu, still);
        if (watched) AssertSameForeground(foreground, lab);
    }

    // 30/12/2026: a page button that carries its own expanded state came back « ~ » although that state had changed, and a
    // click on it once open failed (Expand refused, 0x80131509).
    [Fact]
    public void A_page_button_that_says_it_opened_proves_its_click_and_one_that_does_not_stays_unproven()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        const string page = "data:text/html,<title>Lab</title><button aria-expanded=false onclick=\"this.ariaExpanded=this.ariaExpanded!='true'\">Opens</button>" +
            "<button aria-expanded=false onclick=\"document.querySelector('p').textContent='changed'\">Mute</button><p>text</p>";
        var (server, lab) = Start(page);
        using var _s = server; using var _l = lab;
        JsonObject Click(string name)
        {
            var look = Look(server, lab.Window, name);
            var reply = Structured(server.Rpc("tools/call", new { name = "act", arguments = new
            {
                window = lab.Window, observation = look["observation"]!.GetValue<string>(), then = "none",
                steps = new object[] { new { kind = "click", target = $"[{IndexOf(look, name, "button")}]", fallback = false } },
            } }));
            return (reply["steps"] as JsonArray)?[0] as JsonObject ?? throw new Xunit.Sdk.XunitException(reply.ToJsonString());
        }
        var opened = Click("Opens");
        Assert.True(opened["status"]!.GetValue<string>() == "verified", opened.ToJsonString());
        var closed = Click("Opens");
        Assert.True(closed["status"]!.GetValue<string>() == "verified", closed.ToJsonString());
        var mute = Click("Mute"); // the page changed, the button did not
        Assert.True(mute["status"]!.GetValue<string>() == "sent-unconfirmed", mute.ToJsonString());
    }

    [Fact]
    public void The_extension_menu_is_listed_looked_at_and_clicked_by_element_in_the_background()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        var (server, lab) = Start();
        using var _s = server; using var _l = lab;
        var foreground = GetForegroundWindow();
        var watched = !lab.InFront;
        // Opened this time by an expand step, which Chrome's views refuse through the pattern (E_FAIL) as for a click.
        var (opened, menu) = OpenMenu(server, lab, "expand");
        Assert.True(opened["status"]!.GetValue<string>() == "verified", opened.ToJsonString());
        Assert.True(menu != 0, "The extension's menu window did not appear");

        // Listed, with the browser window as its owner.
        var windows = Structured(server.Rpc("tools/call", new { name = "windows", arguments = new { } }))["windows"]!.AsArray();
        var row = windows.FirstOrDefault(w => w!["id"]!.GetValue<long>() == menu);
        Assert.True(row is not null, "The menu is not listed: " + windows.ToJsonString());
        Assert.Equal(lab.Window, row!["dialogOf"]!["id"]!.GetValue<long>());

        // Looked at by its id: its controls are there.
        var look = Look(server, menu, "No filtering");
        var choice = IndexOf(look, "No filtering", "button");
        var reply = Structured(server.Rpc("tools/call", new { name = "act", arguments = new
        {
            window = menu, observation = look["observation"]!.GetValue<string>(), then = "none",
            steps = new object[] { new { kind = "click", target = $"[{choice}]", fallback = false } },
        } }));
        var step = reply["steps"]!.AsArray()[0]!.AsObject();
        Assert.True(step["status"]!.GetValue<string>() is "verified" or "sent-unconfirmed", step.ToJsonString());
        if (watched) Assert.False(step["foregroundTaken"]!.GetValue<bool>());
        // The page in the menu took the click.
        Assert.Contains(Look(server, menu, "Mode: no filtering")["elements"]!.AsArray(), e => e!["name"]?.GetValue<string>() == "Mode: no filtering");
        if (watched) AssertSameForeground(foreground, lab);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WndClass
    {
        public uint Style; public nint WndProc; public int ClsExtra, WndExtra; public nint Instance, Icon, Cursor, Background;
        public string? MenuName; public string ClassName;
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClassW(ref WndClass wc);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool UnregisterClassW(string cls, nint instance);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern nint CreateWindowExW(int exStyle, string cls, string? title, uint style, int x, int y, int w, int h, nint parent, nint menu, nint instance, nint param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(nint hwnd);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern nint GetModuleHandleW(string? name);
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, BestFitMapping = false)] static extern nint GetProcAddress(nint module, [MarshalAs(UnmanagedType.LPStr)] string name);

    // Which of Chromium's pop-up windows are listed: one its browser window owns and that can take the keyboard (an
    // extension's menu, a bubble), never a hover card or the omnibox drop-down (not activatable), the status bubble
    // (click-through) nor an unowned one.
    [Fact]
    public void Only_an_owned_activatable_chromium_popup_is_a_popup_of_the_browser()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        const string cls = "Chrome_WidgetWin_NexusLab";
        var instance = GetModuleHandleW(null);
        var wc = new WndClass { WndProc = GetProcAddress(GetModuleHandleW("user32.dll"), "DefWindowProcW"), Instance = instance, ClassName = cls };
        RegisterClassW(ref wc);
        const uint WS_POPUP = 0x80000000, WS_VISIBLE = 0x10000000, WS_OVERLAPPEDWINDOW = 0x00CF0000;
        const int WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TRANSPARENT = 0x20;
        var browser = CreateWindowExW(WS_EX_NOACTIVATE, cls, "Lab browser", WS_OVERLAPPEDWINDOW | WS_VISIBLE, -32000, -32000, 600, 400, 0, 0, instance, 0);
        var windows = new List<nint> { browser };
        bool Listed(int ex, bool owned)
        {
            var popup = CreateWindowExW(ex, cls, "", WS_POPUP | WS_VISIBLE, -31900, -31900, 290, 210, owned ? browser : 0, 0, instance, 0);
            windows.Add(popup);
            nint owner = Win32.GetWindow(popup, Win32.GW_OWNER);
            return Program.PopupOfApplication(popup, ex, cls, ref owner) && owner == browser;
        }
        try
        {
            Assert.NotEqual(0, browser);
            Assert.True(Listed(WS_EX_TOOLWINDOW, owned: true)); // an extension's menu (Chrome 151: ex 0x00200080)
            Assert.False(Listed(WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE, owned: true)); // a hover card, the omnibox drop-down
            Assert.False(Listed(WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT, owned: true)); // the status bubble
            Assert.False(Listed(WS_EX_TOOLWINDOW | WS_EX_TRANSPARENT, owned: true));
            Assert.False(Listed(WS_EX_TOOLWINDOW, owned: false));
        }
        finally
        {
            foreach (var w in Enumerable.Reverse(windows)) DestroyWindow(w);
            UnregisterClassW(cls, instance);
        }
    }

    // The click order of a button of a Chromium browser's own interface: its MSAA default action before Expand, never
    // for a page's button nor for other toolkits.
    [Fact]
    public void A_browser_toolbar_button_is_pressed_through_msaa_before_expand()
    {
        Assert.Equal(["invoke", "toggle", "select", "browserDefault", "expand"], Program.ClickOrder("button", true, true, false, browserView: true));
        Assert.Equal(["invoke", "toggle", "select", "expand"], Program.ClickOrder("button", true, true, false));
        Assert.DoesNotContain("browserDefault", Program.ClickOrder("checkbox", true, true, false, browserView: true));
        Node Of(string role, string framework, int[] ancestors) => new() { Role = role, Name = "x", AutomationId = "", Description = "", RuntimeId = [1], Ancestors = ancestors, Bounds = [], FrameworkId = framework };
        var nodes = new List<Node> { Of("window", "Chrome", []), Of("document", "Chrome", [0]), Of("button", "Chrome", [0, 1]), Of("button", "Chrome", [0]), Of("button", "WPF", []) };
        Assert.False(Program.BrowserView(nodes[2], nodes)); // a page's button
        Assert.True(Program.BrowserView(nodes[3], nodes)); // the toolbar's
        Assert.False(Program.BrowserView(nodes[4], nodes));
    }
}
