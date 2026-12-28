using System.IO;
using System.Text.Json.Nodes;

// Disk effect of a Save, Export or Download step (14/12/2026): a dialog that closes proves nothing, the file on disk
// does. `expect:{file:"C:\\...\\report.pdf"}` holds once that file was written after the gesture began and is
// complete: its size and write time unchanged over 300 ms and the writer gone (it opens with no writer sharing).
// `expect:{newFileIn:"C:\\...\\Downloads"}` holds once a file whose name was not there appeared after the gesture began and
// is complete (a file already there and rewritten is `file`'s: another application refreshing one proves no download),
// browsers' and tools' partial files set aside (.crdownload, .part, .partial, .tmp, .download, ~$…). Only file
// metadata is read, never the content. The step waits up to 10 s by default (timeoutMs to change it).
static class FileExpectation
{
    internal const int DefaultTimeoutMs = 10000, StableMs = 300;
    static readonly string[] Partial = [".crdownload", ".part", ".partial", ".tmp", ".download", ".opdownload"];

    internal static bool Applies(JsonObject expect) => expect["file"] != null || expect["newFileIn"] != null
        || expect["all"] is JsonArray all && all.OfType<JsonObject>().Any(Applies);

    // File times move in steps of the system clock tick (about 15 ms), so a time alone cannot tell a write just after the
    // stamp from one just before: the state seen at the stamp is kept and any change from it counts (14/12/2026).
    internal static void Stamp(JsonObject expect)
    {
        if (expect["all"] is JsonArray all) { foreach (var e in all.OfType<JsonObject>()) Stamp(e); return; }
        if (expect["file"] == null && expect["newFileIn"] == null) return;
        var now = DateTime.UtcNow;
        expect["sinceTicks"] = now.Ticks;
        if (expect["file"] is JsonValue file) expect["before"] = State(new FileInfo(file.ToString()));
        // No folder yet: whatever it holds once it is there is new.
        else if (!Directory.Exists(expect["newFileIn"]!.ToString())) expect["before"] = new JsonArray();
        else expect["before"] = new JsonArray([.. new DirectoryInfo(expect["newFileIn"]!.ToString()).EnumerateFiles().Select(f => (JsonNode)(Unfinished(f, now) is { } state ? f.Name + "|" + state : f.Name))]);
    }

    // Already on its way when the step begins: the empty file a browser puts there under the final name (Firefox) and a file
    // being written now, whose download an earlier call or step started. The empty one
    // counts once it changes, the other once its writer is gone. Null: a file simply there.
    static string? Unfinished(FileInfo f, DateTime now)
    {
        if (!f.Exists) return null;
        if (f.Length == 0) return State(f);
        if (f.LastWriteTimeUtc < now - TimeSpan.FromHours(1)) return null;
        try { using var _ = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.Read); return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (IOException) { return "being written"; }
    }

    /// <summary>Takes the stamp off: a saved routine describes what a gesture must do, never the disk on the day it was learned
    /// (28/12/2026: the save made while learning answered for the next one, whose click was then refused).</summary>
    internal static void Unstamp(JsonObject expect)
    {
        if (expect["all"] is JsonArray all) { foreach (var e in all.OfType<JsonObject>()) Unstamp(e); return; }
        if (expect["file"] != null || expect["newFileIn"] != null) { expect.Remove("sinceTicks"); expect.Remove("before"); }
    }

    /// <summary>Stamps a step as it begins: a file written by an earlier step of the batch proves nothing of this one. A wait
    /// keeps the stamp of the batch's start: what it waits for is the effect of the steps before it.</summary>
    internal static void StampStep(JsonObject step)
    {
        if (step["expect"] is JsonObject expect && (step["kind"]?.ToString() != "wait" || !Stamped(expect))) Stamp(expect);
    }
    static bool Stamped(JsonObject expect) => expect["all"] is JsonArray all ? all.OfType<JsonObject>().Where(Applies).All(Stamped) : !Applies(expect) || expect["sinceTicks"] != null;
    static readonly TimeSpan Window = TimeSpan.FromSeconds(2);
    static string State(FileInfo f) => f.Exists ? f.Length + ":" + f.LastWriteTimeUtc.Ticks : "absent";

    internal static void Validate(JsonObject expect)
    {
        var path = (expect["file"] ?? expect["newFileIn"])?.ToString() ?? "";
        if (expect["file"] != null && expect["newFileIn"] != null) throw new InvalidOperationException("Choose file or newFileIn");
        if (!Path.IsPathFullyQualified(path)) throw new InvalidOperationException("A file postcondition needs an absolute path");
        foreach (var kv in expect)
            if (kv.Key is not ("file" or "newFileIn" or "sinceTicks" or "before")) throw new InvalidOperationException("Unknown postcondition field");
    }

    internal static bool Holds(JsonObject expect, Func<string, FileInfo>? info = null, Action<int>? wait = null)
    {
        info ??= p => new FileInfo(p);
        wait ??= Thread.Sleep;
        var since = new DateTime(expect["sinceTicks"] is JsonValue t && t.TryGetValue<long>(out var ticks) ? ticks : DateTime.UtcNow.Ticks, DateTimeKind.Utc);
        if (expect["file"] is JsonValue file)
        {
            var path = file.ToString();
            var before = expect["before"]?.ToString();
            var now = info(path);
            // Changed since the stamp (created, rewritten or resized), whatever the clock says.
            if (!now.Exists || before != null && State(now) == before) return false;
            if (before == null && now.LastWriteTimeUtc < since - Window) return false;
            return Complete(path, info, wait);
        }
        var folder = expect["newFileIn"]!.ToString();
        if (!Directory.Exists(folder)) return false;
        // Known by its name alone: a file moved or extracted there keeps older dates.
        var seen = (expect["before"] as JsonArray)?.Select(n => n!.ToString()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var fresh = new DirectoryInfo(folder).EnumerateFiles()
            .Where(f => !IsPartial(f.Name) && (seen != null ? !seen.Contains(f.Name) && !seen.Contains(f.Name + "|" + State(f)) : f.CreationTimeUtc >= since - Window || f.LastWriteTimeUtc >= since - Window))
            .OrderByDescending(f => f.LastWriteTimeUtc).ToList();
        return fresh.Any(f => Complete(f.FullName, info, wait));
    }

    internal static bool IsPartial(string name) => name.StartsWith("~$", StringComparison.Ordinal) || name.StartsWith(".~", StringComparison.Ordinal)
        || Partial.Any(p => name.EndsWith(p, StringComparison.OrdinalIgnoreCase));

    static bool Complete(string path, Func<string, FileInfo> info, Action<int> wait)
    {
        var first = info(path);
        if (!first.Exists) return false;
        var (size, written) = (first.Length, first.LastWriteTimeUtc);
        wait(StableMs);
        var second = info(path);
        if (!second.Exists || second.Length != size || second.LastWriteTimeUtc != written) return false;
        try { using var _ = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read); return true; } // no writer left
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return true; } // complete but not readable by this account: metadata proved it
    }
}
