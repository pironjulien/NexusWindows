// Summary of the raw trials: per tool, then per task and tool. Times are medians with their spread (25th-75th
// percentile and min-max) over the valid trials; intrusions count trials, not events.
using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace NexusCompare;

internal static class Report
{
    static string F(double value) => value.ToString("0", CultureInfo.InvariantCulture);

    public static double Percentile(IReadOnlyList<double> sorted, double p)
    {
        if (sorted.Count == 0) return double.NaN;
        var rank = p * (sorted.Count - 1);
        int low = (int)Math.Floor(rank), high = (int)Math.Ceiling(rank);
        return sorted[low] + (sorted[high] - sorted[low]) * (rank - low);
    }

    sealed record Group(List<JsonObject> Trials)
    {
        public List<JsonObject> Valid => [.. Trials.Where(t => t["status"]?.ToString() == "valid")];
        public int Count(string field) => Valid.Count(t => t[field]?.GetValue<bool>() == true);
        public int Claims(string claim) => Valid.Count(t => t["claim"]?.ToString() == claim);
        public List<double> Sorted(string field) => [.. Valid.Select(t => double.Parse(t[field]!.ToJsonString(), CultureInfo.InvariantCulture)).Order()];

        public string Time()
        {
            var ms = Sorted("ms");
            return ms.Count == 0 ? "–" : $"{F(Percentile(ms, 0.5))} ({F(Percentile(ms, 0.25))}–{F(Percentile(ms, 0.75))})";
        }

        public string Calls()
        {
            var calls = Sorted("calls");
            return calls.Count == 0 ? "–" : Percentile(calls, 0.5).ToString("0.#", CultureInfo.InvariantCulture);
        }
    }

    public static string Markdown(JsonObject results)
    {
        var trials = (results["trials"] as JsonArray)?.OfType<JsonObject>().ToList() ?? [];
        var tools = trials.Select(t => t["tool"]!.ToString()).Distinct().ToList();
        var tasks = trials.Select(t => t["task"]!.ToString()).Distinct().ToList();
        var environment = results["environment"] as JsonObject;
        var text = new StringBuilder();
        text.AppendLine("# NexusCompare summary").AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"Run {environment?["date"]}, Windows {environment?["windowsBuild"]}, {environment?["processors"]} processors capped at {environment?["cpuCapPercent"]} %, {environment?["rounds"]} rounds, in Windows Sandbox: {environment?["inSandbox"]}.");
        foreach (var (name, info) in environment?["tools"] as JsonObject ?? [])
            text.AppendLine(CultureInfo.InvariantCulture, $"- {name}: {info?["server"]} {info?["version"]}{info?["error"]}");
        text.AppendLine();
        text.AppendLine("## By tool").AppendLine();
        text.AppendLine("| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |");
        text.AppendLine("|---|---|---|---|---|---|---|---|---|---|");
        foreach (var tool in tools)
        {
            var g = new Group([.. trials.Where(t => t["tool"]!.ToString() == tool)]);
            var n = g.Valid.Count;
            text.AppendLine(CultureInfo.InvariantCulture, $"| {tool} | {g.Count("effect")}/{n} | {g.Count("falseSuccess")} | {g.Claims(NexusCompare.Claims.Uncertain)} | {g.Time()} | {g.Calls()} | {g.Count("tookMouse")}/{n} | {g.Count("tookKeyboard")}/{n} | {g.Count("tookForeground")}/{n} | {g.Valid.Count(t => t["foregroundKept"]?.GetValue<bool>() == false)}/{n} |");
        }
        text.AppendLine();
        // Since 15/12/2026 a trial also says whether another window truly held the foreground (the user's window lost
        // activation, or the 2 ms foreground reads named another window): a foreground event alone may be Windows'
        // notice for a new window that never held it.
        if (trials.Any(t => t["heldForeground"] != null))
        {
            text.AppendLine("Foreground truly held (the user's window lost activation, or the foreground read every 2 ms named another window), against foreground events:").AppendLine();
            text.AppendLine("| Tool | Foreground events | Foreground truly held |").AppendLine("|---|---|---|");
            foreach (var tool in tools)
            {
                var g = new Group([.. trials.Where(t => t["tool"]!.ToString() == tool)]);
                text.AppendLine(CultureInfo.InvariantCulture, $"| {tool} | {g.Count("tookForeground")}/{g.Valid.Count} | {g.Count("heldForeground")}/{g.Valid.Count} |");
            }
            text.AppendLine();
        }
        text.AppendLine("## By task").AppendLine();
        text.AppendLine("| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |");
        text.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var task in tasks)
            foreach (var tool in tools)
            {
                var g = new Group([.. trials.Where(t => t["task"]!.ToString() == task && t["tool"]!.ToString() == tool)]);
                var n = g.Valid.Count;
                var ms = g.Sorted("ms");
                var range = ms.Count == 0 ? "–" : $"{F(ms[0])}–{F(ms[^1])}";
                var skipped = g.Trials.Count - n;
                text.AppendLine(CultureInfo.InvariantCulture, $"| {task} | {tool} | {g.Count("effect")}/{n} | {g.Count("falseSuccess")} | {g.Time()} | {range} | {g.Calls()} | {g.Count("tookMouse")} | {g.Count("tookKeyboard")} | {g.Count("tookForeground")} | {(skipped == 0 ? "" : skipped.ToString(CultureInfo.InvariantCulture))} |");
            }
        text.AppendLine();
        text.AppendLine("Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.");
        return text.ToString();
    }
}
