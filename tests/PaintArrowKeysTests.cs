// Arrow keys posted to Paint's canvas make Paint move the user's real mouse pointer (WindowsAgentArena rehearsal of
// 26/12/2026: 125 mouse events, the pointer moved by up to 869 pixels, nothing in the answers). They are refused before any
// input, in the whole main window but its classic text fields: the canvas cannot be told apart. Reproduced without Paint: this test host runs itself under the name mspaint.exe, on a desktop of its own
// (OtherDesktop), with a window that has a drawing surface and a text field.
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public partial class PaintArrowKeysTests
{
    const string ChildVariable = "NEXUS_TEST_PAINT_ARROWS";

    [Fact]
    public void Arrow_keys_are_refused_on_paints_canvas_and_nothing_is_posted()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        var answer = OtherDesktop.Run(typeof(PaintArrowKeysTests), nameof(Child_on_the_other_desktop), ChildVariable, processName: "mspaint");
        var all = answer.ToJsonString();
        foreach (var key in new[] { "Left", "Up", "Right", "Down", "shift+Right" })
            Assert.True(answer["canvas"]![key]!.GetValue<string>().Contains("real mouse pointer", StringComparison.Ordinal), key + ": " + all);
        Assert.True(answer["posted"]!.GetValue<int>() == 0, all);
        // Paint's other keys, and the arrows in its text field, are not concerned.
        Assert.DoesNotContain("real mouse pointer", answer["canvas"]!["space"]!.GetValue<string>());
        Assert.DoesNotContain("real mouse pointer", answer["field"]!["Right"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("mspaint", "MSPaintApp", "Afx:00007FF783B20000:8", 0x27, true)]
    [InlineData("mspaint", "MSPaintApp", "MSPaintApp", 0x25, true)] // nothing focused: the keys go to the window itself
    [InlineData("mspaint", "MSPaintApp", "Microsoft.UI.Content.DesktopChildSiteBridge", 0x27, true)] // its modern controls
    [InlineData("mspaint", "MSPaintApp", "Afx:00007FF783B20000:8", 0x20, false)] // space
    [InlineData("mspaint", "MSPaintApp", "RICHEDIT50W", 0x27, false)] // the Text tool
    [InlineData("mspaint", "#32770", "SysListView32", 0x28, false)] // Open, Save as
    [InlineData("notepad", "Notepad", "Afx:00007FF783B20000:8", 0x27, false)]
    public void Only_the_arrow_keys_of_paints_main_window_are_refused(string process, string window, string focus, int key, bool refused) =>
        Assert.Equal(refused, Keys.MovesRealPointer(process, window, focus, key));

    // The automatic brief foreground lease would send the same arrows by the real keyboard, and Paint would move the
    // pointer again: only the user's agreement (foreground:true) allows them.
    [Fact]
    public void The_refused_arrow_keys_never_take_the_brief_foreground_lease()
    {
        Assert.False(Keys.NeedsForeground(new BackgroundNotApplicableException(Keys.PaintArrows)).BriefLease);
        // Said of the place where it is refused, not of the canvas alone: the focus may be on another part of the window.
        Assert.StartsWith("In Paint's main window", Keys.PaintArrows);
        Assert.True(Keys.NeedsForeground(new BackgroundNotApplicableException("This interface ignores posted keys")).BriefLease);
    }

    // Does nothing in a normal run: only the test above starts it, under Paint's name and on its own desktop.
    [Fact]
    public void Child_on_the_other_desktop()
    {
        if (Environment.GetEnvironmentVariable(ChildVariable) is not { Length: > 0 } report) return;
        nint root = 0, canvas = 0, field = 0;
        uint thread = 0; var arrows = 0;
        using var ready = new ManualResetEventSlim();
        var owner = new Thread(() =>
        {
            thread = GetCurrentThreadId();
            root = CreateWindowExW(0, "STATIC", "Untitled - Paint", 0, 0, 0, 300, 200, 0, 0, 0, 0);
            canvas = CreateWindowExW(0, "STATIC", "", 0x40000000u, 0, 0, 200, 100, root, 1, 0, 0);
            field = CreateWindowExW(0, "EDIT", "text", 0x40000000u, 0, 100, 200, 30, root, 2, 0, 0);
            SetFocus(canvas);
            ready.Set();
            while (GetMessageW(out var message, 0, 0, 0) > 0)
            {
                if (message.Message == FocusField) { SetFocus(field); continue; }
                if (message.Hwnd == canvas && message.Message == 0x0100 /* WM_KEYDOWN */ && message.WParam is >= 0x25 and <= 0x28) arrows++;
                DispatchMessageW(ref message);
            }
            DestroyWindow(root);
        });
        owner.Start();
        ready.Wait(TestContext.Current.CancellationToken);
        string Send(string key)
        {
            try { return Keys.Send(root, key, () => { }).Mechanism; }
            catch (Exception error) when (error is BackgroundNotApplicableException or ActionRefusedException) { return error.Message; }
        }
        JsonObject Sent(params string[] keys)
        {
            var result = new JsonObject();
            foreach (var key in keys) result[key] = Send(key);
            return result;
        }
        var answer = new JsonObject { ["canvas"] = Sent("Left", "Up", "Right", "Down", "shift+Right", "space") };
        Thread.Sleep(200);
        answer["posted"] = arrows;
        _ = PostThreadMessageW(thread, FocusField, 0, 0);
        Thread.Sleep(200);
        answer["field"] = Sent("Right");
        _ = PostThreadMessageW(thread, 0x0012 /* WM_QUIT */, 0, 0);
        owner.Join();
        OtherDesktop.WriteReport(report, answer);
    }
    const uint FocusField = 0x8001; // WM_APP + 1

    [StructLayout(LayoutKind.Sequential)] struct Msg { public nint Hwnd; public uint Message; public nint WParam; public nint LParam; public uint Time; public int X, Y; }
    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateWindowExW(uint exStyle, string cls, string title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyWindow(nint window);
    [LibraryImport("user32.dll")] private static partial nint SetFocus(nint window);
    [LibraryImport("user32.dll")] private static partial int GetMessageW(out Msg message, nint window, uint min, uint max);
    [LibraryImport("user32.dll")] private static partial nint DispatchMessageW(ref Msg message);
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostThreadMessageW(uint thread, uint message, nint wParam, nint lParam);
    [LibraryImport("kernel32.dll")] private static partial uint GetCurrentThreadId();
}
