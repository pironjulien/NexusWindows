using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

// An observation of this process, not of installation.json. One file per process birth and session prevents an
// older or terminating connection from overwriting another AI's live version. NexusSystem validates the PID, birth,
// executable and host ancestry against the OS; a saved receipt on its own never proves a live AI connection.
internal sealed class RuntimeReceipt : IDisposable
{
    internal const string MetadataKey = "io.github.pironjulien/runtime";
    static readonly Lazy<JsonObject> ProcessIdentity = new(() =>
    {
        using var process = Process.GetCurrentProcess();
        // The file holding the engine's code: its assembly next to the executable, or the executable itself once
        // compiled ahead of time (Native AOT has no assembly file; Assembly.Location would be empty).
        var dll = Path.Combine(AppContext.BaseDirectory, typeof(McpServer).Assembly.GetName().Name + ".dll");
        var assembly = File.Exists(dll) ? dll : Environment.ProcessPath!;
        using var stream = new FileStream(assembly, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        return new JsonObject
        {
            ["schema"] = 1,
            ["product"] = "windows",
            ["pid"] = Environment.ProcessId,
            ["processStartUtc"] = process.StartTime.ToUniversalTime().ToString("O"),
            // Ticks exceed JavaScript's integer precision: keep the exact value as a decimal string.
            ["processStartTicks"] = process.StartTime.ToUniversalTime().Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["executable"] = Environment.ProcessPath,
            ["assembly"] = assembly,
            ["assemblySha256"] = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(),
            ["version"] = McpServer.Version,
        };
    });

    readonly JsonObject identity;
    readonly string path;
    bool warned;
    bool disposed;

    internal static JsonObject Identity(string agent, string sessionId)
    {
        var result = (JsonObject)ProcessIdentity.Value.DeepClone();
        result["agent"] = agent;
        result["sessionId"] = sessionId;
        return result;
    }

    internal RuntimeReceipt(string agent, string sessionId, string? sharedHome = null)
    {
        identity = Identity(agent, sessionId);
        path = Path.Combine(Folder(sharedHome), $"windows-{agent}-{Environment.ProcessId}-{identity["processStartTicks"]}-{sessionId}.json");
        Write("idle");
    }

    internal string PathName => path;

    internal static string Folder(string? sharedHome = null)
    {
        var home = sharedHome ?? Environment.GetEnvironmentVariable("NEXUS_SHARED_HOME");
        if (string.IsNullOrWhiteSpace(home)) home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nexus");
        return Path.Combine(home, "status", "runtime");
    }

    // One file per session and nothing removed them (audit of 23/12/2026: 2,982 files, two live servers). The receipts of
    // this product whose process, identified by its PID and its birth, no longer exists go once an hour old, with the
    // hourly pass (InstalledVersions.StartupPass). A process whose birth cannot be read keeps its own. Never throws.
    internal static readonly TimeSpan PruneGrace = TimeSpan.FromHours(1);
    static readonly System.Text.RegularExpressions.Regex Named = new(@"^windows-[a-z]+-(\d+)-(\d+)-.+\.json(\.[0-9a-f]{32}\.tmp)?$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    internal static int Prune(string folder, DateTimeOffset now)
    {
        var removed = 0;
        try
        {
            if (!Directory.Exists(folder)) return 0;
            var births = new Dictionary<int, string?>(); // running processes; null: birth unreadable
            foreach (var process in Process.GetProcesses())
                using (process) births[process.Id] = null;
            var read = new HashSet<int>();
            foreach (var file in new DirectoryInfo(folder).EnumerateFiles("windows-*"))
            {
                if (Named.Match(file.Name) is not { Success: true } name || now - file.LastWriteTimeUtc < PruneGrace || !int.TryParse(name.Groups[1].Value, out var pid)) continue;
                if (births.ContainsKey(pid) && read.Add(pid)) births[pid] = Birth(pid);
                if (births.TryGetValue(pid, out var birth) && (birth == null || birth == name.Groups[2].Value)) continue;
                try { file.Delete(); removed++; }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { } // left for the next pass
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        return removed;
    }
    static string? Birth(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return process.StartTime.ToUniversalTime().Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { return null; }
    }

    internal void Write(string state)
    {
        if (disposed) return;
        if (state is not ("idle" or "busy" or "stopped")) throw new ArgumentOutOfRangeException(nameof(state));
        var payload = (JsonObject)identity.DeepClone();
        payload["state"] = state;
        payload["observedAt"] = DateTimeOffset.UtcNow.ToString("O");
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(temporary, payload.ToJsonString() + "\n", new UTF8Encoding(false));
            File.Move(temporary, path, true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Optional telemetry cannot break MCP or falsely announce success. Report it once outside MCP stdout.
            if (!warned) { Console.Error.WriteLine("NexusWindows: runtime receipt unavailable: " + error.Message); warned = true; }
        }
        finally
        {
            try { if (File.Exists(temporary)) File.Delete(temporary); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
    }

    public void Dispose()
    {
        if (disposed) return;
        Write("stopped");
        disposed = true;
    }
}
