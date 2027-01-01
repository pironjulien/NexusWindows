using System.Text.Json.Nodes;

// The end of a clipboard loan (Clipboard.cs): once every Ctrl+V of a batch is read back in its field, the task's text has
// served and the user's content returns at the end of the act. Anything less (a field that publishes no text, a paste made
// another way or by another tool, a later step that may have pasted again) leaves the loan to restore and to its 61.8 s:
// given back before the application has read the clipboard, the user's own content would be pasted instead.
static partial class McpServer
{
    const string PasteChord = "ctrl+v";
    // Every chord and command that pastes, copies or cuts, for a clipboard lent to another conversation
    // (Clipboard.RequireNotLentElsewhere). Commands by their label: the shell's own Paste, in the display language, and the
    // English and French words, alone or first (« Paste special », « Copier le lien »).
    static bool UsesClipboard(string key) => NormalizeKeyChord(key) is PasteChord or "ctrl+shift+v" or "shift+ctrl+v" or "shift+insert" or "win+v"
        or "ctrl+c" or "ctrl+shift+c" or "shift+ctrl+c" or "ctrl+insert" or "ctrl+x" or "shift+delete";
    static readonly string[] ClipboardWords = ["paste", "coller", "copy", "copier", "cut", "couper"];
    static bool UsesClipboard(JsonObject pressed)
    {
        if (GestureLabels.KindOf(pressed) is not (GestureLabels.Kind.Command or GestureLabels.Kind.Line or GestureLabels.Kind.Drawn)) return false;
        var label = GardeFous.Plain(Str(pressed, "name"));
        return ClipboardWords.Append(GardeFous.Plain(Explorer.PasteLabel())).Any(word => word.Length > 0 && (label == word || label.StartsWith(word + " ", StringComparison.Ordinal)));
    }
    internal const string LoanEndedNote = "The pasted text was read back in its field: the clipboard holds the user's own content again. Write again before another paste.";

    /// <summary>A Ctrl+V sent while the clipboard was lent: the field it went to and how often that field already held the text.</summary>
    public sealed class LentPaste(string text, JsonNode aimed, int before)
    {
        public string Text => text;
        public JsonNode Field => aimed;
        public int Before => before;
        public bool Proven { get; set; }
        public bool Awaited { get; set; }
    }

    /// <summary>How many Ctrl+V the batch asks for; 0 when it may also paste in a way never read back: another paste shortcut
    /// (Shift+Insert, Ctrl+Shift+V, Win+V), or any click, menu or key but Tab after the last Ctrl+V (a « Paste » button).</summary>
    internal static int PastesIn(JsonArray steps)
    {
        var pastes = 0; var mayPasteAfter = false;
        foreach (var step in steps.OfType<JsonObject>())
        {
            if (Str(step, "kind") != "key") { mayPasteAfter |= Str(step, "kind") is not ("typeText" or "setValue" or "focus" or "scroll" or "hover" or "wait"); continue; }
            foreach (var key in Str(step, "key").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(NormalizeKeyChord))
            {
                if (key == PasteChord) { pastes++; mayPasteAfter = false; }
                else if (key.EndsWith("+v", StringComparison.Ordinal) || key.EndsWith("+insert", StringComparison.Ordinal)) return 0;
                else mayPasteAfter |= key is not ("tab" or "shift+tab");
            }
        }
        return mayPasteAfter ? 0 : pastes;
    }

    // How often the field holds the text, null when its whole content cannot be read. Fields write line breaks their own way.
    static int? TimesIn(JsonObject field, string text) => field["value"] == null || Bool(field, "valueTruncated") || Bool(field, "password") ? null
        : Str(field, "value").ReplaceLineEndings("\n").Split(text.ReplaceLineEndings("\n")).Length - 1;

    // Read by the key's entry guard, just before the input.
    internal static LentPaste? LentPasteInto(JsonObject snapshot, JsonObject focus, string? lent) =>
        lent is { Length: > 0 } && FocusedField(snapshot, focus) is { } field && TimesIn(field, lent) is { } before ? new(lent, field["runtimeId"]!.DeepClone(), before) : null;

    // The field must hold the text once more per paste: a text already there proves nothing. Called after each step, it
    // waits only after the one that pasted: a paste that cannot be proven does not slow the rest of the batch.
    internal static void ProveLentPastes(List<LentPaste> pastes, Func<JsonObject> inspect, int waitMs = 500)
    {
        if (waitMs > 0 && pastes.All(p => p.Awaited)) return;
        foreach (var paste in pastes) paste.Awaited = true;
        try
        {
            for (var clock = System.Diagnostics.Stopwatch.StartNew(); pastes.Any(p => !p.Proven); Thread.Sleep(50))
            {
                var elements = Elements(inspect()).OfType<JsonObject>().ToList();
                foreach (var same in pastes.Where(p => !p.Proven).GroupBy(p => p.Field.ToJsonString()).Select(g => g.ToList()).ToList())
                    if (elements.Find(e => JsonNode.DeepEquals(e["runtimeId"], same[0].Field)) is { } field && TimesIn(field, same[0].Text) >= same[0].Before + same.Count)
                        foreach (var paste in same) paste.Proven = true;
                if (clock.ElapsedMilliseconds >= waitMs) return;
            }
        }
        catch (Exception) { /* Unreadable (window closed, emergency stop): not proven, the loan keeps its own end. */ }
    }

    internal static void GiveBackPastedLoan(SessionState state, JsonObject result)
    {
        var pastes = state.LentPastes;
        // A Ctrl+V of the batch not sent yet, or sent without proof, still needs the task's text.
        if (pastes.Count == 0 || pastes.Count != state.PastesAsked || result["structuredContent"] is not JsonObject data || data["operation"] != null) return;
        ProveLentPastes(pastes, () => InspectNative(state), waitMs: 0); // one last reading for a field slower than its step
        if (pastes.Any(p => !p.Proven)) return;
        var text = pastes[0].Text; pastes.Clear();
        string status;
        try { if (Clipboard.RestorePasted(text, state) is not { } returned) return; status = Str(returned, "status"); }
        catch (Exception error) when (error is not EmergencyStopException) { status = "giving-back"; } // held by another application: Restore tries again by itself
        data["clipboard"] = new JsonObject { ["status"] = status, ["note"] = LoanEndedNote };
        result["content"]!.AsArray().Add(EngineJson.Node(TextBlock(LoanEndedNote)));
    }
}
