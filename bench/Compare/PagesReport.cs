// The Windows pages map (docs/windows-pages.md and .json) from a pages campaign's raw results (pages.json) and the
// catalog (bench/pages.json): what NexusWindows does on each page, measured, and the equivalent command an agent can
// use instead (documentation only: NexusWindows has no shell, registry or file tool).
//   NexusCompare pages-report <results pages.json> <catalog pages.json> <docs folder> [<medium pages.json>]
using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace NexusCompare;

internal static class PagesReport
{
    static readonly (string Id, string Title)[] Categories =
    [
        ("settings", "Settings (ms-settings:)"), ("control", "Control Panel"), ("mmc", "MMC consoles"),
        ("system", "System tools"), ("explorer", "Explorer and properties dialogs"), ("dialog", "Common dialogs"),
    ];
    static readonly string[] Verdicts = ["background", "flash", "needs-real-input", "intrusive", "too-slow", "fails", "not-available", "bench-error"];

    public static int Run(string resultsPath, string catalogPath, string docs, string? mediumPath)
    {
        var results = (JsonNode.Parse(File.ReadAllText(resultsPath))!["pages"] as JsonArray ?? []).OfType<JsonObject>().ToDictionary(r => r["id"]!.ToString());
        var medium = mediumPath is { Length: > 0 } && File.Exists(mediumPath)
            ? (JsonNode.Parse(File.ReadAllText(mediumPath))!["pages"] as JsonArray ?? []).OfType<JsonObject>().ToDictionary(r => r["id"]!.ToString())
            : [];
        var catalog = (JsonNode.Parse(File.ReadAllText(catalogPath))!["pages"] as JsonArray ?? []).OfType<JsonObject>().ToList();
        var environment = JsonNode.Parse(File.ReadAllText(resultsPath))!["environment"];
        var map = new JsonArray();
        foreach (var page in catalog)
        {
            var id = page["id"]!.ToString();
            results.TryGetValue(id, out var r);
            medium.TryGetValue(id, out var m);
            var change = r?["change"] as JsonObject;
            // A Settings address Windows does not know here opens Settings' Home page instead (no hardware, no network,
            // Windows edition): the page is not available, whatever the read.
            var dump = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(resultsPath))!, "pages", Regex.Replace(id, @"[^A-Za-z0-9._-]+", "_") + ".txt");
            var verdict = r?["verdict"]?.ToString() ?? "not-measured";
            // A call that did not answer within the bench's 300 s (the Services console's 1,658 elements).
            if (verdict == "bench-error" && r?["detail"]?.ToString()?.Contains("OperationCanceled", StringComparison.Ordinal) == true) verdict = "too-slow";
            // The read worked but the representative setting was not changed: the page fails its change.
            if (verdict == "background" && page["change"] != null && change?["effect"]?.GetValue<bool>() != true)
                verdict = change?["claim"]?.ToString() == "timeout" ? "too-slow" : "fails";
            if (page["category"]?.ToString() == "settings" && verdict == "background" && File.Exists(dump)
                && Regex.IsMatch(File.ReadAllText(dump), "listitem \"(Accueil|Home)\" selected=true"))
                verdict = "not-available";
            var row = new JsonObject
            {
                ["id"] = id,
                ["category"] = page["category"]?.ToString(),
                ["open"] = page["open"]?.DeepClone(),
                ["verdict"] = verdict,
                ["needsElevation"] = NeedsElevation(r?["elevation"]?.ToString()),
                ["manifest"] = r?["elevation"]?.ToString(),
                ["host"] = r?["host"] is JsonValue h ? Path.GetFileName(h.ToString()) : null,
                ["readMs"] = r?["readMs"]?.DeepClone(),
                ["lines"] = r?["lines"]?.DeepClone(),
                ["setting"] = page["change"]?["setting"]?.ToString(),
                ["changed"] = change?["effect"]?.DeepClone(),
                ["claim"] = change?["claim"]?.DeepClone(),
                ["changeMs"] = change?["ms"]?.DeepClone(),
                ["restoredByTool"] = change?["restoredByTool"]?.DeepClone(),
                ["elevatedRoute"] = m?["verdict"]?.ToString() == "bench-error" && m?["detail"]?.ToString()?.Contains("OperationCanceled", StringComparison.Ordinal) == true ? "too-slow" : m?["verdict"]?.ToString(),
                ["detail"] = page["note"]?.ToString() ?? r?["detail"]?.ToString(),
                ["fallback"] = page["fallback"]?.ToString(),
            };
            map.Add(row);
        }
        Directory.CreateDirectory(docs);
        File.WriteAllText(Path.Combine(docs, "windows-pages.json"), new JsonObject
        {
            ["generated"] = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["engine"] = environment?["tools"]?.DeepClone(),
            ["windows"] = environment?["windowsBuild"]?.ToString(),
            ["pages"] = map,
        }.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        File.WriteAllText(Path.Combine(docs, "windows-pages.md"), Markdown(map, environment, medium.Count > 0));
        return 0;
    }

    static bool? NeedsElevation(string? manifest) => manifest is null or "unknown" ? null
        : manifest.Contains("requireAdministrator", StringComparison.Ordinal) || manifest.Contains("highestAvailable", StringComparison.Ordinal) || manifest.Contains("autoElevate", StringComparison.Ordinal);

    static string Markdown(JsonArray map, JsonNode? environment, bool withMedium)
    {
        var rows = map.OfType<JsonObject>().ToList();
        var text = new StringBuilder();
        text.AppendLine("# Windows pages map");
        text.AppendLine();
        text.AppendLine("What NexusWindows does on every useful Windows surface, measured in a disposable Windows Sandbox by the bench's");
        text.AppendLine("pages campaign (`bench/README.md`, suite `pages`; catalog `bench/pages.json`, raw results in");
        text.AppendLine("`bench/results/`). Per page: opened with `launch` (or by the bench when only a gesture opens it), read with `look`,");
        text.AppendLine("and for the pages with a representative setting, changed with `act`, checked by its real effect (the registry value or");
        text.AppendLine("file attribute it writes), then put back with `act`. The person's mouse, keyboard and foreground are watched during");
        text.AppendLine("the read and the change.");
        text.AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"Engine: {Engine(environment)}; Windows {environment?["windowsBuild"]}, display language of the host (French).");
        text.AppendLine();
        text.AppendLine("Verdicts: **background** read (and changed, when tried) with no mouse, keyboard or foreground taken; **brief flash** done");
        text.AppendLine("in the background, but the page's own window came in front for a moment while handling it and the engine gave the user's");
        text.AppendLine("window back at once; **needs real");
        text.AppendLine("input** a step has no background route, so the engine returns the standard hand-off sentence; **intrusive** the");
        text.AppendLine("user's input or foreground was touched; **too slow** a call took more than the bench's 300 s; **fails** not read or not");
        text.AppendLine("changed; **not available** the page does not exist");
        text.AppendLine("in the sandbox (no hardware, no network, Windows edition). **Elevation**: the page's program runs as administrator on a");
        text.AppendLine("PC with UAC (its manifest asks for it), so NexusWindows drives it through its elevated helper (NexusFree installed);");
        text.AppendLine(withMedium ? "the elevated route column is the same page driven by an engine below the page's integrity level." : "");
        text.AppendLine();
        text.AppendLine("The **equivalent command** is documentation for the agent, used with its own shell tools when it has them: NexusWindows");
        text.AppendLine("itself has no shell, registry or file tool (a rejected idea).");
        text.AppendLine();
        text.AppendLine("## Summary");
        text.AppendLine();
        text.Append("| Category | Pages |");
        foreach (var v in Verdicts) text.Append(CultureInfo.InvariantCulture, $" {Label(v)} |");
        text.AppendLine(" Elevation | Setting changed and restored |");
        text.Append("|---|---:|");
        foreach (var _ in Verdicts) text.Append("---:|");
        text.AppendLine("---:|---:|");
        foreach (var (id, title) in Categories)
        {
            var of = rows.Where(r => r["category"]?.ToString() == id).ToList();
            text.Append(CultureInfo.InvariantCulture, $"| {title} | {of.Count} |");
            foreach (var v in Verdicts) text.Append(CultureInfo.InvariantCulture, $" {of.Count(r => r["verdict"]?.ToString() == v)} |");
            var tried = of.Where(r => r["setting"] != null).ToList();
            text.AppendLine(CultureInfo.InvariantCulture, $" {of.Count(r => r["needsElevation"]?.GetValue<bool>() == true)} | {tried.Count(r => r["changed"]?.GetValue<bool>() == true)}/{tried.Count} |");
        }
        var all = rows;
        text.Append(CultureInfo.InvariantCulture, $"| **All** | **{all.Count}** |");
        foreach (var v in Verdicts) text.Append(CultureInfo.InvariantCulture, $" **{all.Count(r => r["verdict"]?.ToString() == v)}** |");
        var triedAll = all.Where(r => r["setting"] != null).ToList();
        text.AppendLine(CultureInfo.InvariantCulture, $" **{all.Count(r => r["needsElevation"]?.GetValue<bool>() == true)}** | **{triedAll.Count(r => r["changed"]?.GetValue<bool>() == true)}/{triedAll.Count}** |");
        foreach (var (id, title) in Categories)
        {
            text.AppendLine();
            text.AppendLine("## " + title);
            text.AppendLine();
            text.AppendLine(withMedium ? "| Page | Verdict | Elevation | Setting tried | Elevated route | Equivalent command |" : "| Page | Verdict | Elevation | Setting tried | Equivalent command |");
            text.AppendLine(withMedium ? "|---|---|---|---|---|---|" : "|---|---|---|---|---|");
            foreach (var r in rows.Where(r => r["category"]?.ToString() == id))
            {
                var setting = r["setting"] is { } s ? $"{s}: {(r["changed"]?.GetValue<bool>() == true ? "changed" : "not changed")}{(r["restoredByTool"]?.GetValue<bool>() == true ? ", restored" : "")}" : "";
                var verdict = Label(r["verdict"]!.ToString()) + (r["verdict"]?.ToString() is "fails" or "intrusive" or "bench-error" or "too-slow" or "flash" && r["detail"] is { } d ? $" ({Escape(d.ToString())})" : "");
                var elevation = r["needsElevation"]?.GetValue<bool>() switch { true => "yes", false => "no", _ => "?" };
                var command = r["fallback"]?.ToString() is { Length: > 0 } f ? "`" + Escape(f).Replace("`", "'") + "`" : "none";
                text.AppendLine(withMedium
                    ? $"| `{r["id"]}` | {verdict} | {elevation} | {setting} | {(r["elevatedRoute"] is { } e ? Label(e.ToString()) : "")} | {command} |"
                    : $"| `{r["id"]}` | {verdict} | {elevation} | {setting} | {command} |");
            }
        }
        return text.ToString();
    }

    static string Engine(JsonNode? environment)
    {
        if (environment?["tools"] is not JsonObject tools) return "NexusWindows";
        return string.Join(", ", tools.Select(t => $"{t.Key} {t.Value?["version"]}"));
    }
    static string Label(string verdict) => verdict switch
    {
        "background" => "background", "flash" => "brief flash", "needs-real-input" => "needs real input", "intrusive" => "intrusive", "fails" => "fails",
        "not-available" => "not available", "too-slow" => "too slow", "bench-error" => "bench error", "not-measured" => "not measured", _ => verdict,
    };
    static string Escape(string text) => text.Replace("|", "\\|").Replace("\n", " ");
}
