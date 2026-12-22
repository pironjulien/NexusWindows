// A WPF menu when the session's screen is not shown (22/12/2026: in a remote session that had stopped drawing, two tests of the
// menu route failed every time with « not found at this level of the menu », which sent the agent looking for a wrong name).
// The state is reproduced away from the user: this test host runs itself on a desktop made with CreateDesktop, which is
// never the input desktop, so Windows refuses the mouse position there too, and nothing shows on the user's screen.
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public unsafe partial class UnshownScreenMenuTests
{
    const string ChildVariable = "NEXUS_TEST_UNSHOWN_MENU";

    [Fact]
    public void A_wpf_menu_that_cannot_stay_open_says_that_the_screen_is_not_shown()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        var host = Path.ChangeExtension(typeof(UnshownScreenMenuTests).Assembly.Location, ".exe");
        Assert.SkipUnless(File.Exists(host), "No test host executable to run on the other desktop.");
        var report = Path.Combine(TestEnvironment.SharedHome, "unshown-menu-" + Guid.NewGuid().ToString("N") + ".json");
        var name = "NexusWindowsTest-" + Guid.NewGuid().ToString("N")[..8];
        var desktop = CreateDesktopW(name, 0, 0, 0, 0x10000000 /* GENERIC_ALL */, 0);
        Assert.True(desktop != 0, "CreateDesktop failed: " + Marshal.GetLastPInvokeError());
        try
        {
            var command = ("\"" + host + "\" -method \"" + typeof(UnshownScreenMenuTests).FullName + "." + nameof(Child_on_the_other_desktop) + "\"\0").ToCharArray();
            Environment.SetEnvironmentVariable(ChildVariable, report); // inherited by the child
            ChildProcess child;
            bool created;
            try
            {
                fixed (char* text = command) fixed (char* station = "WinSta0\\" + name)
                {
                    var startup = new ChildStartup { Size = (uint)sizeof(ChildStartup), Desktop = (nint)station };
                    created = CreateProcessW(host, text, 0, 0, false, 0x08000000 /* NO_WINDOW */, null, Path.GetDirectoryName(host), &startup, &child);
                }
            }
            finally { Environment.SetEnvironmentVariable(ChildVariable, null); }
            Assert.True(created, "The test host could not start on the other desktop: " + Marshal.GetLastPInvokeError());
            using var process = System.Diagnostics.Process.GetProcessById((int)child.ProcessId);
            CloseHandle(child.Thread);
            try { Assert.True(process.WaitForExit(90_000), "The child on the other desktop did not end."); }
            finally { if (!process.HasExited) process.Kill(true); CloseHandle(child.Process); }
            Assert.True(File.Exists(report), "The child wrote no report.");
            var answer = JsonNode.Parse(File.ReadAllText(report))!;
            Assert.False(answer["shown"]!.GetValue<bool>(), "The other desktop reads as shown.");
            var step = answer["step"]!.AsObject();
            // No success is claimed, the command did not run, and the cause is the screen, not the item's name.
            Assert.False(step["success"]!.GetValue<bool>(), step.ToJsonString());
            Assert.Equal(0, answer["ran"]!.GetValue<int>());
            Assert.Contains(ComWorker.MenuNeedsScreen("Action"), step["message"]!.GetValue<string>());
            Assert.DoesNotContain("not found", step["message"]!.GetValue<string>());
        }
        finally { CloseDesktop(desktop); }
    }

    // Does nothing in a normal run: only the test above starts it, on its own desktop.
    [Fact]
    public void Child_on_the_other_desktop()
    {
        if (Environment.GetEnvironmentVariable(ChildVariable) is not { Length: > 0 } report) return;
        using var lab = new ActSpeedTests.SpeedLab();
        using var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
        server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "unshown-menu-test", version = "1" } });
        var look = SelfTest.Data(server.Rpc("tools/call", new { name = "look", arguments = new { window = lab.Window } }));
        var reply = SelfTest.Data(server.Rpc("tools/call", new { name = "act", arguments = new { window = lab.Window, observation = look["observation"]!.GetValue<string>(), steps = new[] { new { kind = "menu", path = "File > Action" } }, fallback = false } }));
        Thread.Sleep(300);
        var step = (reply["steps"] as JsonArray)?[0]?.DeepClone() ?? reply.DeepClone();
        File.WriteAllText(report + ".tmp", new JsonObject { ["shown"] = !Capture.ScreenNotShown(), ["ran"] = lab.Count("menu"), ["step"] = step }.ToJsonString());
        File.Move(report + ".tmp", report);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct ChildStartup
    {
        public uint Size; public nint Reserved, Desktop, Title;
        public uint X, Y, XSize, YSize, XCountChars, YCountChars, FillAttribute, Flags;
        public ushort ShowWindow, Reserved2Size; public nint Reserved2, StdInput, StdOutput, StdError;
    }
    [StructLayout(LayoutKind.Sequential)] struct ChildProcess { public nint Process, Thread; public uint ProcessId, ThreadId; }
    [LibraryImport("kernel32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CreateProcessW(string application, char* commandLine, nint processAttributes, nint threadAttributes,
        [MarshalAs(UnmanagedType.Bool)] bool inheritHandles, uint flags, char* environment, string? directory, ChildStartup* startup, ChildProcess* information);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);
    [LibraryImport("user32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateDesktopW(string name, nint device, nint mode, uint flags, uint access, nint attributes);
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseDesktop(nint desktop);
}
