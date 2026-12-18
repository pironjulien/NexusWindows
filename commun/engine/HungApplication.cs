using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

// A tool call that fails on a window whose application no longer answers its messages says so: which application, its
// pid, and that nothing was read or sent. Full run of 17/12/2026: a frozen LibreOffice made every look and act fail with
// « Unexpected HRESULT has been returned from a call to a COM component » (the same text in the lab VM on a suspended
// soffice.bin), and the agent spent its steps retrying calls that could not succeed.
static partial class HungApplication
{
    // The title Windows keeps for the window, read without sending it a message (GetWindowText sends WM_GETTEXT to a
    // window of this process, which a frozen thread never answers).
    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int InternalGetWindowText(nint hwnd, [Out] char[] text, int max);
    static string StoredTitle(nint hwnd)
    {
        var text = new char[512];
        var length = InternalGetWindowText(hwnd, text, text.Length);
        return length > 0 ? new string(text, 0, length) : "";
    }

    // An error a read or a gesture gets from a window whose thread does not answer: COM (UI Automation, capture) or a
    // bounded wait that ran out.
    internal static bool MayComeFromHang(Exception error) => error is ExternalException or TimeoutException;

    // The window's thread answers no message within the bounded wait (Win32.Send: 2 s, aborted at once when Windows
    // already marks it hung).
    internal static bool NotResponding(nint hwnd) => hwnd != 0 && Win32.IsWindow(hwnd) && Win32.Send(hwnd, 0 /* WM_NULL */) is null;

    internal static string Message(nint hwnd)
    {
        var pid = Win32.ProcessOf(hwnd);
        var name = "?";
        try { using var p = Process.GetProcessById((int)pid); name = p.ProcessName; }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException) { }
        return $"✗ The application is not responding: {name} (pid {pid}), window \"{StoredTitle(hwnd)}\". Nothing was read " +
               "or sent. It may recover in a moment (look again later); if it stays frozen, it has to be ended and opened again.";
    }

    // The window a failed call was about: its numeric id or hwnd, a title it names, or the session's bound window.
    internal static string? Explain(Exception error, JsonObject? args, nint bound)
    {
        if (!MayComeFromHang(error)) return null;
        foreach (var hwnd in Candidates(args, bound))
            if (NotResponding(hwnd)) return Message(hwnd);
        return null;
    }

    static IEnumerable<nint> Candidates(JsonObject? args, nint bound)
    {
        foreach (var key in new[] { "window", "hwnd" })
        {
            if (args?[key] is not JsonValue value) continue;
            if (value.TryGetValue<long>(out var id)) { yield return (nint)id; continue; }
            if (!value.TryGetValue<string>(out var text) || text.Length == 0) continue;
            if (long.TryParse(text, out id)) { yield return (nint)id; continue; }
            var named = new List<nint>();
            Win32.EnumWindows((w, _) =>
            {
                if (Win32.IsWindowVisible(w) && StoredTitle(w).Contains(text, StringComparison.OrdinalIgnoreCase)) named.Add(w);
                return true;
            }, 0);
            foreach (var w in named) yield return w;
        }
        if (bound != 0) yield return bound;
    }
}
