using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

static partial class McpServer
{
    internal static readonly string[] DebugStepFields = ["n", "index", "do", "action", "method", "technique", "status", "success", "verified", "ok", "already", "preuve", "error_type", "ms", "foregroundTaken", "foregroundReturned", "cursorMoved", "error", "message", "attempts"];
    internal const string DiagnosticOmitted = "Diagnostic detail omitted; inspect status and technique";
    // Legacy: a record written before 3.18.6 (fixed categories only, its text was never cleaned). Fresh: a message of
    // this call, cleaned now against the call's own arguments. Stored: a cause already cleaned when it was written.
    internal enum DiagnosticMode { Legacy, Fresh, Stored }
    // Each record is cleaned when written; a record of this version says so with v 2 and is read back as written.
    const int RecordVersion = 2;
    // Call records are short-lived evidence: day files older than this are removed at server start (PruneDebugLogs).
    internal static readonly TimeSpan DebugLogMaxAge = TimeSpan.FromDays(30);
    internal static string? DebugDiagnostic(string? message, DiagnosticMode mode = DiagnosticMode.Legacy, IReadOnlyCollection<string>? caller = null)
    {
        if (string.IsNullOrWhiteSpace(message)) return null;
        if (mode == DiagnosticMode.Stored) return Bounded(message);
        message = Journal.Cause(message);
        if (DebugCategorical("status", message) is { } status) return status;
        // The outward-action refusal (GardeFous.Request): its reason is one of the registry's fixed phrases.
        const string outward = "Nothing was done. Outward action";
        if (mode == DiagnosticMode.Fresh && message.StartsWith("Refused: ", StringComparison.Ordinal))
        {
            var reason = message["Refused: ".Length..];
            var end = reason.IndexOf(". ", StringComparison.Ordinal);
            var cleaned = Journal.CleanError(end >= 0 ? reason[..end] : reason);
            var why = cleaned == null || Echoes(cleaned, caller) ? "Refused" : "Refused: " + cleaned;
            return message.Contains(outward, StringComparison.Ordinal) ? why + "; outward action awaits the user's accord, nothing was done" : why;
        }
        if (message.StartsWith(outward, StringComparison.Ordinal)) return "Outward action awaits the user's accord; nothing was done";
        // A target named in quotes: its words are the caller's or the screen's, so they go, and what happened stays (usage
        // logs of 16/12/2026: six failed typeText on Notepad recorded as « Target » alone, the cause cut at the quote).
        if (System.Text.RegularExpressions.Regex.Match(message, "^(Target|Ambiguous target|Ambiguous field target) \"[^\"]*\"(:| )?\\s*(absent from current observation)?") is { Success: true } named)
            return named.Groups[3].Success ? "Target absent from current observation: look again (nothing was sent)" : named.Groups[1].Value + " (several elements match)";
        // Causes made of fixed words, class names and numbers only: kept whole, even when the call holds one of their words.
        if (Regex.Match(message, @"^(Foreground refused by Windows, held by [A-Za-z0-9_.# -]+|Region outside current image, [0-9.,-]+ in [0-9.]+ x [0-9.]+|\d+ windows match|COM error 0x[0-9A-F]{8})") is { Success: true } exact)
            return exact.Value.TrimEnd();
        if (Regex.Match(message, "^(Expand|Collapse) outcome unknown, (COM error 0x[0-9A-F]{8})?") is { Success: true } transition)
        {
            var known = transition.Value.TrimEnd(',', ' ');
            var rest = DebugDiagnostic(message[transition.Length..].TrimStart(':', ';', ' '), mode, caller);
            return transition.Groups[2].Success || rest == null || rest == DiagnosticOmitted ? known : known + ", " + rest;
        }
        // Errors can echo a caller's key, target or typed text without quotes or punctuation: these fixed categories are
        // kept alone, never with their suffix.
        foreach (var category in new[] { "Target not found", "Target missing", "Irreversible action", "Application identity changed", "Window identity changed", "Emergency stop", "Unknown modifier", "Unknown key", "Incomplete key combination", "User resumed", "Interaction budget expired",
            "Observation expired", "Observation already consumed or replaced", "Look at a named window first", "Look at the named window before acting", "Interface structure changed", "Semantic target count", "Ambiguous postcondition target", "The postcondition is already true before input", "An explicit postcondition is required", "Unknown postcondition field", "Unsupported postcondition field", "Empty postcondition", "Needs the foreground", "Window is disabled", "Window busy",
            "Input sent; no exact postcondition was supplied", "Postcondition not observed", "Current key delivery is uncertain", "Window command may have been sent", "Window application identity changed",
            "Target or its window is disabled", "Control identity changed", "Control ancestry changed", "Target is no longer present", "Target is no longer inside the window", "Target is off-screen",
            "Target still out of view", "Target exposes no checked state", "The named window differs from the last look", "Window moved or resized since the native capture",
            "A previous simulated press in this application is not finished", "Password controls require the dedicated supported workflow", "Password controls are refused", "Text input requires an editable field",
            "The field is read-only", "The field became disabled", "The command is not in the required open menu", "The Explorer view changed", "Routine target/context changed",
            "Unknown tool", "Unknown selector field", "Unsupported native action", "No window matches",
            "Target absent from the current window", "The target window is not at the point aimed at", "This index was not displayed in the previous look",
            "User presence is not known reliably", "The user is typing or moving the mouse", "Steam was closed but not started again",
            "An interaction needs semantic steps with an explicit postcondition for every step", "An interaction requires permission for foreground input",
            // Launch refusals share words with the arguments they refuse (--profile-directory and « profile »): cleaned as
            // ordinary messages they passed for an echo of the call, and only the exception's type was left (22/12/2026).
            "A browser profile is never supplied by the model", "Launch switch opens a control channel", "Neither an executable nor a Start menu application",
            "Opaque Start menu arguments may not neutralize the control/profile guards", "Opaque Start menu arguments may not select a browser profile or control channel",
            "single-argument would neutralize the tool's own profile/control switches", "-- would neutralize the tool's own profile/control switches",
            "DevTools needs the browser's main executable", "devtools=true requires a verified Chromium or Electron executable", "devtools=true needs the full Chromium/Electron executable path",
            "Start menu unreadable", "Several Start menu applications have this exact name", "Ambiguous Start menu name", "Nothing to launch",
            "Opening an address takes no args, devtools or restart", "Opening a document or folder takes no args, devtools or restart",
            "restart=true is supported only for the genuine Steam client", "Not a Windows program",
            "--single-argument would neutralize Steam's startup switches", "-- would neutralize Steam's startup switches",
            "Steam switch opens a control channel or selects a profile", "Steam closing URIs bypass explicit restart and its running-game check" })
            if (message.StartsWith(category, StringComparison.OrdinalIgnoreCase)) return category;
        foreach (var kind in new[] { "ActionRefusedException", "AfterInputException", "BackgroundNotApplicableException", "EmergencyStopException", "InvalidOperationException", "ArgumentException", "IOException", "JsonException", "TimeoutException", "Win32Exception" })
            if (message == kind || message.StartsWith(kind + ":", StringComparison.Ordinal)) return kind;
        if (mode == DiagnosticMode.Legacy) return DiagnosticOmitted;
        // Last resort: the shared journal's cleaning (cut at the first quote, colon, parenthesis or bracket, where screen
        // text starts in the engine's messages; 80 characters), refused when it still holds a value of the call itself.
        var head = Journal.CleanError(message);
        return head == null || Echoes(head, caller) ? DiagnosticOmitted : head;
    }
    static string? Bounded(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var collapsed = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return collapsed.Length > 200 ? collapsed[..200] : collapsed;
    }
    static HashSet<string> Words(string text) => Regex.Split(text.ToLowerInvariant(), @"[^\p{L}\p{N}]+").Where(w => w.Length > 0).ToHashSet(StringComparer.Ordinal);
    // True when a diagnostic repeats one of the caller's values (typed text, key, target, window name): the whole value,
    // or one of its longer words (7 letters or more: a cut echo of a long text, never the engine's short words like window).
    internal static bool Echoes(string text, IReadOnlyCollection<string>? caller)
    {
        if (caller == null || caller.Count == 0) return false;
        var words = Words(text);
        foreach (var value in caller)
        {
            var trimmed = value.Trim();
            if (trimmed.Length >= 3 && text.Contains(trimmed, StringComparison.OrdinalIgnoreCase)) return true;
            if (Words(trimmed).Any(w => w.Length >= 7 && words.Contains(w))) return true;
        }
        return false;
    }
    // Every text value of a call's arguments, at any depth (steps, targets, expect), except the fixed vocabulary of the
    // schema (click, auto, down...), which says nothing private.
    internal static IReadOnlyCollection<string> CallerValues(JsonNode? args)
    {
        var values = new List<string>();
        void Walk(JsonNode? node, int depth)
        {
            if (node == null || depth > 8 || values.Count >= 256) return;
            switch (node)
            {
                case JsonObject o: foreach (var (_, child) in o) Walk(child, depth + 1); break;
                case JsonArray a: foreach (var child in a) Walk(child, depth + 1); break;
                case JsonValue v when v.TryGetValue<string>(out var text):
                    if (text.Trim().Length == 0) break;
                    if (new[] { "action", "show", "direction", "status" }.Any(field => DebugCategorical(field, text) != null)) break;
                    values.Add(text.Length > 4096 ? text[..4096] : text);
                    break;
            }
        }
        Walk(args, 0);
        return values;
    }
    internal static string? DebugAttempt(string? text, DiagnosticMode mode = DiagnosticMode.Legacy, IReadOnlyCollection<string>? caller = null)
    {
        if (text == null) return null;
        var verdict = Regex.Match(text, @"^(?<method>.+?) (?<verdict>[✓✗~=])(?:\s|$)");
        if (verdict.Success && KnownTechniques.Contains(verdict.Groups["method"].Value))
            return verdict.Groups["method"].Value + " " + verdict.Groups["verdict"].Value;
        return DebugDiagnostic(text, mode, caller);
    }
    // Closed list of historical technique names (some contain spaces), shared by attempts and method/technique fields.
    static readonly string[] KnownTechniques = ["BN_CLICKED", "CB_SETCURSEL", "LB_SETCURSEL", "CB_SHOWDROPDOWN", "TCM_SETCURFOCUS", "EM_REPLACESEL", "DevTools", "DevTools insertText", "DevTools wheel", "DevTools wheel (proven page)", "UIA Invoke", "UIA Invoke (open)", "UIA Toggle", "UIA Select", "UIA focus", "UIA Legacy", "UIA Value", "UIA ExpandCollapse", "UIA Scroll", "UIA ScrollItem", "UIA ScrollIntoView", "click by messages", "messages with simulated focus", "focus without activation", "keystrokes", "scroll bar lines", "simulated activation", "UIA Expand", "UIA Expand/Collapse", "UIA Legacy Value", "UIA context menu", "UIA default action", "WM_COMMAND menu", "double-click by messages", "keystrokes without activation", "messages", "messages without activation", "right-click by messages", "wheel by messages", "wheel off screen"];
    internal static string? DebugCategorical(string field, string text)
    {
        string[] allowed = field switch
        {
            "action" or "do" => ["click", "set", "clear", "type", "setValue", "typeText", "key", "secondary", "select", "scroll", "hover", "drag", "wait", "focus", "menu", "contextMenu", "check", "uncheck", "double_click", "right_click", "expand", "collapse", "restore", "minimize", "maximize", "close", "bottom", "front", "move", "resize", "launch", "openSettings", "openFolder", "activate", "window"],
            "show" or "mode" => ["auto", "both", "image", "elements", "text", "changes", "none", "background", "foreground", "physical", "native"],
            "direction" => ["up", "down", "left", "right", "into_view"],
            "status" => ["success", "verified", "already", "already-satisfied", "waited", "unknown", "unverified", "unmet", "failed", "refused", "interrupted", "stopped", "deferred", "confirmation-required", "sent", "sent-unconfirmed", "paused", "before-input", "not-applicable", "acknowledged", "refused-before-input", "returned", "input-uncertain"],
            "foregroundReturned" => ["restored", "none", "kept-by-user", "unchanged", "failed", "target-gone", "not-taken", "refused", "held-for-interaction", "kept-requested", "token-busy"],
            _ => [],
        };
        return allowed.Contains(text) ? text : null;
    }
    internal static JsonObject DebugFields(JsonObject source, IEnumerable<string> fields, DiagnosticMode mode = DiagnosticMode.Legacy, IReadOnlyCollection<string>? caller = null)
    {
        var result = new JsonObject();
        foreach (var field in fields)
        {
            if (source[field] is JsonValue value)
            {
                if (value.TryGetValue<string>(out var text)) result[field] = field is "action" or "do" or "show" or "mode" or "direction" or "status" or "foregroundReturned" ? DebugCategorical(field, text) :
                    field == "preuve" && new[] { "auto", "invoque", "absente", "impossible" }.Contains(text) ? text :
                    field is "error" or "message" or "preuve" or "error_type" ? DebugDiagnostic(text, mode, caller) :
                    field is "method" or "technique" && (KnownTechniques.Contains(text) || Regex.IsMatch(text, @"^[A-Za-z][A-Za-z0-9_.:+/-]{0,159}$")) ? text : null;
                else if (value.GetValueKind() is JsonValueKind.True or JsonValueKind.False or JsonValueKind.Number) result[field] = value.DeepClone();
            }
            else if (field == "attempts" && source[field] is JsonArray attempts)
                result[field] = new JsonArray(attempts.Take(50).Select(attempt => attempt is JsonObject entry ? (JsonNode)DebugFields(entry, DebugStepFields.Where(k => k != "attempts"), mode, caller) :
                    attempt is JsonValue v && v.TryGetValue<string>(out var text) ? JsonValue.Create(DebugAttempt(text, mode, caller)) : null).ToArray());
        }
        return result;
    }
    static string? Matching(string? text, string pattern) => text != null && Regex.IsMatch(text, pattern) ? text : null;
    const string VersionPattern = @"^\d{1,4}\.\d{1,4}\.\d{1,6}(?:-[0-9A-Za-z.]{1,40})?$";
    const string IdPattern = @"^[A-Za-z0-9_-]{1,40}$";
    const string NamePattern = @"^[A-Za-z][A-Za-z0-9_./-]{0,63}$";
    // The MCP tool a journal gesture belongs to (the row itself keeps the gesture as its tool, as before 3.18.6).
    static string JournalTool(string action) => action switch { "launch" => "launch", "window" or "close" => "window", _ => "act" };
    static JsonObject DebugRecord(JsonObject raw, bool journal = false, IReadOnlyCollection<string>? caller = null, bool fresh = false)
    {
        var mode = fresh ? DiagnosticMode.Fresh : journal || Number(raw, "v") == RecordVersion ? DiagnosticMode.Stored : DiagnosticMode.Legacy;
        var ok = journal ? Str(raw, "issue") is "✓" or "=" : Bool(raw, "ok");
        var steps = journal ? new JsonArray(new JsonObject { ["method"] = Str(raw, "technique"), ["status"] = Str(raw, "statut") }) :
            new JsonArray((raw["steps"] as JsonArray ?? new JsonArray()).OfType<JsonObject>().Select(step => (JsonNode)DebugFields(step, DebugStepFields, mode, caller)).ToArray());
        var number = Number(raw, "ms", double.NaN);
        var duration = double.IsFinite(number) ? JsonValue.Create(number) : null;
        // A fresh record's cause was cleaned by its writer (WriteDebugRecord); the journal's at its own writing.
        var cause = journal ? Str(raw, "erreur", Str(raw, "statut")) : Str(raw, "error");
        var record = new JsonObject { ["ts"] = Str(raw, "ts"), ["tool"] = journal ? Str(raw, "action") : Str(raw, "tool"), ["ms"] = duration, ["ok"] = ok,
            ["error"] = ok ? null : JsonValue.Create(mode == DiagnosticMode.Legacy ? DebugDiagnostic(cause) : Bounded(cause)),
            ["args"] = DebugFields(raw["args"] as JsonObject ?? new JsonObject(), ["foreground", "interaction", "count", "wait_s", "settle_ms", "show", "mode", "direction", "action"]), ["steps"] = steps,
            ["source"] = journal ? "journal" : "call",
            ["app"] = Journal.AppName(Str(raw, "app", null!)),
            ["version"] = Matching(journal ? Str(raw, "outil", null!) : Str(raw, "version", null!), VersionPattern),
            ["session"] = Matching(journal ? Str(raw, "appel", null!) : Str(raw, "session", null!), IdPattern) };
        if (!journal && Matching(Str(raw, "requested", null!), NamePattern) is { } requested) record["requested"] = requested;
        if (mode != DiagnosticMode.Legacy && !journal) record["v"] = RecordVersion;
        return record;
    }
    internal static IEnumerable<string> DebugRoots(SessionState state)
    {
        yield return Path.Combine(NativeStateRoot(state.Agent), "logs");
        // A custom home is an isolation boundary: never read the user's history through it.
        if (state.Agent == "claude" && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("NEXUS_WINDOWS_HOME")))
            yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "nexus-claude", "logs");
    }
    internal static string DebugJournalRoot(SessionState state)
    {
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("NEXUS_WINDOWS_HOME")) && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("NEXUS_JOURNAL_HOME")))
            return Path.Combine(NativeStateRoot(state.Agent), "journal", "windows", state.Agent);
        return Journal.JournalRoot(state.Agent);
    }
    // A day file (yyyy-MM-dd) or month file (yyyy-MM) that ends before `since` holds nothing to read.
    static bool EndsBefore(string file, DateTimeOffset since)
    {
        var name = Path.GetFileNameWithoutExtension(file);
        if (DateTime.TryParseExact(name, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)) return day.AddDays(2) < since.UtcDateTime;
        if (DateTime.TryParseExact(name, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month)) return month.AddMonths(1).AddDays(1) < since.UtcDateTime;
        return false;
    }
    // Call records (one per MCP call: app, version, session, cause) and the shared journal (one row per gesture) are
    // always read together unless `source` picks one; each source contributes at most `count` rows, newest first.
    internal static JsonArray ReadDebugRecords(IEnumerable<string> roots, string journalRoot, int count, bool errorsOnly, string source = "all", string? tool = null, DateTimeOffset? since = null)
    {
        var candidates = new List<(DateTimeOffset Time, int Sequence, JsonObject Record)>();
        var sequence = 0;
        IEnumerable<(string Path, bool Journal)> calls = source != "journal" ? roots.Distinct(StringComparer.OrdinalIgnoreCase).Select(path => (path, false)) : [];
        var directories = source != "calls" ? calls.Append((journalRoot, true)) : calls;
        foreach (var (directory, journal) in directories)
        {
            if (!Directory.Exists(directory)) continue;
            var found = 0;
            foreach (var file in Directory.EnumerateFiles(directory, "*.jsonl").OrderByDescending(p => p, StringComparer.Ordinal))
            {
                if (since is { } from && EndsBefore(file, from)) break;
                using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var reader = new StreamReader(stream, Encoding.UTF8, true);
                var lines = new List<string>(); string? line;
                while ((line = reader.ReadLine()) != null) lines.Add(line);
                for (var i = lines.Count - 1; i >= 0; i--)
                {
                    JsonObject? raw; try { raw = JsonNode.Parse(lines[i]) as JsonObject; } catch (JsonException) { continue; }
                    if (raw == null) continue;
                    var record = DebugRecord(raw, journal);
                    if (errorsOnly && Bool(record, "ok")) continue;
                    var name = Str(record, "tool");
                    if (tool != null && name != tool && !(journal && JournalTool(name) == tool)) continue;
                    var time = DateTimeOffset.TryParse(Str(record, "ts"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var stamp) ? stamp : DateTimeOffset.MinValue;
                    if (since is { } after && time < after) continue;
                    candidates.Add((time, sequence++, record));
                    if (++found >= count) break;
                }
                if (found >= count) break;
            }
        }
        return new JsonArray(candidates.OrderByDescending(item => item.Time).ThenBy(item => item.Sequence).Take(count).Reverse().Select(item => (JsonNode)item.Record).ToArray());
    }
    internal static JsonObject LogsNative(SessionState state, JsonObject args)
    {
        var source = Str(args, "source", "all");
        if (source is not ("all" or "calls" or "journal")) throw new ArgumentException("logs: source is all (default), calls or journal");
        var tool = Str(args, "tool", null!);
        if (tool != null && !Regex.IsMatch(tool, NamePattern)) throw new ArgumentException("logs: tool is a tool name (look, act...) or a gesture (click...)");
        DateTimeOffset? since = null;
        if (Str(args, "since", null!) is { } from)
        {
            if (!DateTimeOffset.TryParse(from, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var parsed)) throw new ArgumentException("logs: since is an ISO date or date-time (2026-12-01 or 2026-12-01T08:00)");
            since = parsed;
        }
        var records = ReadDebugRecords(DebugRoots(state), DebugJournalRoot(state), (int)Math.Clamp(Number(args, "count", Number(args, "limit", 15)), 1, 100), Bool(args, "errors_only"), source, tool, since);
        var status = new JsonArray($"Server nexus-windows {Version}, pid {Environment.ProcessId}, session {state.SessionId}: native common engine", $"Emergency stop: {Math.Ceiling(EmergencyStop.RemainingSeconds())} s remaining",
            "Records: source call = one MCP call (app, version, session, cause of a failure), kept 30 days; source journal = one gesture of the shared journal. Typed text, screen text and authorization values are omitted.");
        return NativeResponse(new JsonObject { ["version"] = Version, ["pid"] = Environment.ProcessId, ["status"] = status, ["records"] = records });
    }
    // Removes the engine's own day files (yyyy-MM-dd.jsonl) older than DebugLogMaxAge; anything else in the folder stays.
    // Never throws: a file in use is left for the next start.
    internal static int PruneDebugLogs(string directory, DateTime? nowUtc = null)
    {
        try
        {
            if (!Path.IsPathFullyQualified(directory) || !Directory.Exists(directory)) return 0;
            var limit = (nowUtc ?? DateTime.UtcNow).Date - DebugLogMaxAge;
            var removed = 0;
            foreach (var file in Directory.EnumerateFiles(directory, "*.jsonl"))
            {
                if (!DateTime.TryParseExact(Path.GetFileNameWithoutExtension(file), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) || day >= limit) continue;
                try { File.Delete(file); removed++; }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            return removed;
        }
        catch (IOException) { return 0; }
        catch (UnauthorizedAccessException) { return 0; }
    }
    // Why a call that returned failed: its status, then its own message, cleaned against the call's arguments.
    static string FailureCause(JsonObject? data, IReadOnlyCollection<string> caller)
    {
        var status = DebugCategorical("status", Str(data, "status"));
        var message = new[] { "error", "message", "reason" }.Select(key => Str(data, key)).FirstOrDefault(text => text.Length > 0);
        var detail = DebugDiagnostic(message, DiagnosticMode.Fresh, caller);
        if (detail == DiagnosticOmitted) detail = null;
        return status != null && detail != null && !detail.StartsWith(status, StringComparison.OrdinalIgnoreCase) ? $"{status}: {detail}" : detail ?? status ?? "Unverified result";
    }
    internal static void WriteDebugRecord(SessionState state, string name, JsonObject args, JsonObject? response, long milliseconds, Exception? error = null, string? requested = null)
    {
        try
        {
            var data = response?["structuredContent"] as JsonObject;
            var status = Str(data, "status");
            var paused = status == "paused" && Bool(data, "paused") && !string.IsNullOrWhiteSpace(Str(data, "continuation"));
            var explicitFailure = data?["success"] is JsonValue success && success.TryGetValue<bool>(out var succeeded) && !succeeded ||
                data?["verified"] is JsonValue verified && verified.TryGetValue<bool>(out var proved) && !proved ||
                data?["opened"] is JsonValue opened && opened.TryGetValue<bool>(out var wasOpened) && !wasOpened;
            var unresolved = status is "unknown" or "unverified" or "unmet" or "failed" or "refused" or "interrupted" or "stopped" or "deferred" or "confirmation-required" or "sent-unconfirmed";
            var tool = CanonicalNormalizeToolName(name);
            var ok = error == null && !Bool(response, "isError") && (paused || !explicitFailure && !unresolved || tool == "act" && SentWithoutExpectOnly(data));
            if (!new[] { "windows", "look", "act", "launch", "window", "notifications", "clipboard", "logs", "rpc" }.Contains(tool)) tool = "invalid";
            var caller = CallerValues(args);
            var app = CallApplication(state, args);
            var raw = new JsonObject { ["ts"] = DateTimeOffset.UtcNow.ToString("O"), ["tool"] = tool, ["ms"] = milliseconds, ["ok"] = ok,
                ["error"] = error != null ? DebugException(error, caller) : ok ? null : FailureCause(data, caller), ["args"] = args.DeepClone(), ["steps"] = data?["steps"]?.DeepClone() ?? new JsonArray(),
                ["app"] = app, ["version"] = Version, ["session"] = state.SessionId, ["requested"] = requested };
            var record = DebugRecord(raw, caller: caller, fresh: true);
            var directory = Path.Combine(NativeStateRoot(state.Agent), "logs"); Directory.CreateDirectory(directory);
            File.AppendAllText(Path.Combine(directory, $"{DateTime.Now:yyyy-MM-dd}.jsonl"), record.ToJsonString(JsonOut) + "\n", new UTF8Encoding(false));
        }
        catch { /* Diagnostic persistence never changes or repeats the operation. */ }
    }
    // The window the call resolved; before any resolution, a window named by its executable (never a title).
    static string? CallApplication(SessionState state, JsonObject args) =>
        state.CallApp ?? (Str(args, "window") is { } named && Regex.IsMatch(named.Trim(), @"^[A-Za-z0-9_.-]{1,64}\.exe$", RegexOptions.IgnoreCase) ? named.Trim() : null);
    // A gesture's line of the shared journal, noted on the call.
    static void JournalAction(SessionState state, string? app, string? kind, string? status, string? technique, long milliseconds, bool foreground, string? error)
    {
        state.CallJournaled = true;
        Journal.WriteEntry(state.Agent, Version, state.SessionId, app, kind, status, technique, milliseconds, foreground, error);
    }
    // The one line of an act, a launch or a window gesture that failed before writing any (shared FORMAT.md: one line per
    // refusal): `refus` or `différé` when nothing left, `✗` only when something may have.
    internal static void JournalFailure(SessionState state, string name, JsonObject args, long milliseconds, Exception error)
    {
        try
        {
            var tool = state.Agent == "antigravity" ? CanonicalNormalizeToolName(name) : name;
            if (state.CallJournaled || tool is not ("act" or "launch" or "window")) return;
            var status = error switch
            {
                EmergencyStopException => "stopped",
                GuardRailException => "refused", // thrown before the gesture it judges, whatever prepared it
                // A launch already under way (Steam closed for its restart) is a failure, not a launch put off.
                JulienActiveException when tool != "launch" || !Program.InputLeft => "deferred",
                UserApplicationUnavailableException => "refused", // nothing was launched, by its very meaning
                _ when Program.InputLeft => "failed",
                TimeoutException when error.Message.StartsWith("Foreground token unavailable", StringComparison.Ordinal) => "deferred",
                _ => "refused",
            };
            var cause = DebugDiagnostic(ComWorker.ErrorText(error), DiagnosticMode.Fresh, CallerValues(args));
            JournalAction(state, CallApplication(state, args), RequestedAction(state.Agent, name, tool, args), status, null, milliseconds, false,
                cause == null || cause == DiagnosticOmitted ? error.GetType().Name : cause);
        }
        catch { /* The journal never changes an answer. */ }
    }
    // The first action a call asked for, as the journal names it: "routine" for a replay or its management, "invalid" when
    // the call names none.
    internal static string RequestedAction(string agent, string name, string tool, JsonObject args)
    {
        if (tool == "launch") return "launch";
        if (tool == "window") return name == "computer_close_window" || Str(args, "action") == "close" ? "close" : "window";
        if (agent == "antigravity")
        {
            args = args.DeepClone().AsObject(); args.Remove("submit"); // refused by the translation, which names the gesture
            args = TranslateNativeAlias(name, args);
        }
        if ((args["steps"] as JsonArray)?.FirstOrDefault() is not JsonObject step)
            return new[] { "routine", "remember", "continuation", "operation" }.Any(key => args[key] != null) ? "routine" : "invalid";
        try { return StepKind(Str(step, "kind", Str(step, "do", Str(step, "action", "")))); }
        catch (InvalidOperationException) { return "invalid"; }
    }
    // An exception's type and its message's safe head (a fixed category, else the journal's cleaning), never a value of
    // the call itself.
    internal static string DebugException(Exception error, IReadOnlyCollection<string>? caller = null)
    {
        var type = error.GetType().Name;
        var detail = DebugDiagnostic(ComWorker.ErrorText(error), DiagnosticMode.Fresh, caller);
        return detail == null || detail == DiagnosticOmitted || detail == type ? type : type + ": " + detail;
    }
    // A batch that ran every gesture and whose last one was sent without an expect is the normal outcome of that
    // request, not a failure: kept out of errors_only. Anything else stays a failure: a batch stopped early (its later
    // gestures never ran), an earlier step that failed, a paused routine, or a send whose outcome is truly unknown
    // (error_type, "Window command may have been sent"). The response itself still says unverified: look again.
    internal static bool SentWithoutExpectOnly(JsonObject? data)
    {
        if (data == null || Str(data, "status") != "unverified" || data["steps"] is not JsonArray steps || steps.Count == 0) return false;
        var total = Number(data["progress"] as JsonObject, "total", -1);
        if (total != steps.Count || Number(data["progress"] as JsonObject, "nextStep", -1) != steps.Count - 1) return false;
        var results = steps.OfType<JsonObject>().ToList();
        if (results.Count != steps.Count) return false;
        var last = results[^1];
        return Str(last, "status") == "sent-unconfirmed" && last["error_type"] == null &&
            Str(last, "message").StartsWith("Input sent; no exact postcondition was supplied", StringComparison.Ordinal) &&
            results.Take(results.Count - 1).All(step => Bool(step, "success"));
    }
    static JsonObject CallToolLogged(SessionState state, string name, JsonObject args, bool modern)
    {
        if (name == "logs") return CallTool(state, name, args, modern);
        state.CallApp = null; state.CallJournaled = false; Program.InputLeft = false; state.ReadAfterInput = null; // a read is reused only within the call that made it
        var timer = Stopwatch.StartNew();
        try
        {
            var result = CallTool(state, name, args, modern); WriteDebugRecord(state, name, args, result, timer.ElapsedMilliseconds);
            // A refusal answered with the window as it is now (a stale observation) is a refusal like the others.
            if (Bool(result, "isError")) JournalFailure(state, name, args, timer.ElapsedMilliseconds, new ActionRefusedException(Str(result["structuredContent"], "message")));
            return result;
        }
        catch (Exception error)
        {
            WriteDebugRecord(state, name, args, null, timer.ElapsedMilliseconds, error);
            JournalFailure(state, name, args, timer.ElapsedMilliseconds, error);
            if (Environment.GetEnvironmentVariable("NEXUS_WINDOWS_DEBUG_STACK") == "1") Console.Error.WriteLine(error.StackTrace);
            throw;
        }
        // A watch a gesture left to its step is never left behind the call, whatever happened (its token released).
        finally { Program.FinishPostedWatch(); }
    }
}
