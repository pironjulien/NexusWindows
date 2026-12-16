using System.Text.Json.Nodes;

// typeText without a field (WindowsAgentArena, 16/12/2026): LibreOffice, VLC and other windows their own toolkit draws
// (VCL, Qt) expose no UI Automation text field, so a type step was refused (« Text input needs a named field ») while
// key steps of single characters reached them in the background. The text now goes the same way the keys go: its
// characters are posted as WM_CHAR to the window that holds the keyboard focus in the named window's thread, after the
// same focus and password checks as a key, in the background. Nothing reads the result back: the step is « ~ sent »,
// or judged by its expect.
static partial class McpServer
{
    internal const string FocusedTextMechanism = "WM_CHAR posted to the window holding the keyboard focus";
    const uint WM_CHAR_FOCUSED = 0x0102;

    // The characters to post: a line break is one Enter (\r), as a keyboard sends it; nothing else is translated.
    internal static IEnumerable<char> FocusedTextUnits(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\r') { if (i + 1 < text.Length && text[i + 1] == '\n') i++; yield return '\r'; }
            else if (text[i] == '\n') yield return '\r';
            else yield return text[i];
        }
    }

    static JsonObject PerformFocusedText(SessionState state, JsonObject step, JsonObject snapshot)
    {
        var focus = ReadKeyFocus(state, snapshot, new JsonObject { ["kind"] = "key" }, requireReady: true, devtools: false);
        if (focus["nativeWindow"] is not JsonValue native) throw new ActionRefusedException("The keyboard focus cannot be verified in the named window; no text sent");
        CheckGesture(state, step, snapshot, null);
        var hwnd = (nint)native.GetValue<long>();
        var sent = 0;
        Program.InputStarted = true;
        foreach (var unit in FocusedTextUnits(Str(step, "text")))
        {
            EmergencyStop.ThrowIfStopped();
            Win32.Post(hwnd, WM_CHAR_FOCUSED, unit, 1);
            sent++;
        }
        var outcome = new JsonObject
        {
            ["ok"] = true, ["effect"] = "sent", ["technique"] = "background:messages",
            ["mechanism"] = FocusedTextMechanism, ["units"] = sent,
        };
        return ProveNative(state, step, snapshot, outcome);
    }
}
