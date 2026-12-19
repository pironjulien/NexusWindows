// A point click over a pop-up the window owns reaches that pop-up (19/12/2026: in Chrome, the click on « Pas de
// filtrage » in uBlock Origin Lite's menu was posted to the main window under it, which closed the menu instead).
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class OwnedPopupClickTests
{
    sealed class OwnedPopupLab : IDisposable
    {
        readonly Process process;
        public readonly nint Main, Popup;
        readonly List<string> events = [];
        public OwnedPopupLab()
        {
            var start = new ProcessStartInfo("powershell.exe") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = new System.Text.UTF8Encoding(false) };
            foreach (var argument in new[] { "-NoProfile", "-STA", "-ExecutionPolicy", "Bypass", "-File",
                Path.Combine(TestEnvironment.RepositoryRoot, "tests", "fixtures", "owned_popup_lab.ps1") })
                start.ArgumentList.Add(argument);
            process = Process.Start(start)!;
            try
            {
                var ready = process.StandardOutput.ReadLineAsync();
                Assert.True(ready.Wait(TimeSpan.FromSeconds(60)) && ready.Result is not null, "Owned pop-up lab did not start");
                var windows = JsonNode.Parse(ready.Result!)!.AsObject();
                (Main, Popup) = ((nint)windows["main"]!.GetValue<long>(), (nint)windows["popup"]!.GetValue<long>());
            }
            catch { Dispose(); throw; } // never leave the lab process behind (it would keep the test run waiting)
            new Thread(() => { while (process.StandardOutput.ReadLine() is { } line) lock (events) events.Add(line); }) { IsBackground = true }.Start();
        }
        public List<string> Released()
        {
            Thread.Sleep(500);
            lock (events) return events.Select(e => JsonNode.Parse(e)!["window"]!.GetValue<string>()).ToList();
        }
        public void Dispose() { try { process.Kill(true); } catch (InvalidOperationException) { } process.Dispose(); }
    }

    static (int[] Frame, Win32.Rect Popup, Win32.Rect Main) Geometry(nint main, nint popup)
    {
        // The engine's pixel space (Pointer.Act): per-monitor aware v2.
        var previous = Win32.SetThreadDpiAwarenessContext(-4);
        try
        {
            Assert.Equal(0, Win32.DwmGetWindowAttribute(main, 9 /* DWMWA_EXTENDED_FRAME_BOUNDS */, out var frame, 16));
            Assert.True(Win32.GetWindowRect(popup, out var p));
            Assert.True(Win32.GetWindowRect(main, out var m));
            return ([frame.Left, frame.Top, frame.Right - frame.Left, frame.Bottom - frame.Top], p, m);
        }
        finally { if (previous != 0) Win32.SetThreadDpiAwarenessContext(previous); }
    }

    [Fact]
    public void A_point_click_over_an_owned_popup_goes_to_the_popup_and_one_beside_it_to_the_window()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        using var lab = new OwnedPopupLab();
        var (frame, popup, main) = Geometry(lab.Main, lab.Popup);
        var (x, y) = ((popup.Left + popup.Right) / 2, (popup.Top + popup.Bottom) / 2);
        var previous = Win32.SetThreadDpiAwarenessContext(-4);
        try { Assert.Equal(lab.Popup, Pointer.OwnedPopupAt(lab.Main, x, y)); }
        finally { if (previous != 0) Win32.SetThreadDpiAwarenessContext(previous); }

        var onPopup = Pointer.Act(lab.Main, "click", x, y, frame, "left", 1, 0, 0, () => { });
        Assert.Equal("background:messages", onPopup.Technique);
        Assert.Contains("owned pop-up", onPopup.Mechanism);
        Assert.Equal(["popup"], lab.Released());

        // Beside the pop-up, under a click-through pop-up the window also owns (a tooltip, Chrome's status bubble): the
        // window itself, as before.
        var beside = Pointer.Act(lab.Main, "click", main.Left + 40, main.Bottom - 40, frame, "left", 1, 0, 0, () => { });
        Assert.DoesNotContain("owned pop-up", beside.Mechanism);
        Assert.Equal(["popup", "main"], lab.Released());
    }
}
