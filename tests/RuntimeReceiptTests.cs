using System.Globalization;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

public sealed class RuntimeReceiptTests
{
    [Theory]
    [InlineData("codex")]
    [InlineData("claude")]
    [InlineData("antigravity")]
    public void Receipt_records_the_loaded_process_identity_and_owns_its_lifecycle(string agent)
    {
        var root = Path.Combine(TestEnvironment.SharedHome, "receipt-" + Guid.NewGuid().ToString("N"));
        using var process = Process.GetCurrentProcess();
        using var first = new RuntimeReceipt(agent, "first", root);
        using var second = new RuntimeReceipt(agent, "second", root);
        JsonNode Read(string path) => JsonNode.Parse(File.ReadAllText(path))!;
        var identity = Read(first.PathName);
        Assert.Equal(Environment.ProcessId, identity["pid"].I());
        Assert.Equal(process.StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture), identity["processStartTicks"].S());
        Assert.Equal(Environment.ProcessPath, identity["executable"].S());
        Assert.Equal(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(typeof(McpServer).Assembly.Location))).ToLowerInvariant(), identity["assemblySha256"].S());
        Assert.Equal(McpServer.Version, identity["version"].S());
        Assert.Equal(agent, identity["agent"].S());
        Assert.Equal("idle", identity["state"].S());
        Assert.NotEqual(first.PathName, second.PathName);
        first.Write("busy");
        Assert.Equal("busy", Read(first.PathName)["state"].S());
        Assert.Equal("idle", Read(second.PathName)["state"].S());
        first.Dispose();
        Assert.Equal("stopped", Read(first.PathName)["state"].S());
        first.Write("idle");
        Assert.Equal("stopped", Read(first.PathName)["state"].S());
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(first.PathName)!, "*.tmp"));
    }

    [Fact]
    public void Receipts_of_ended_processes_are_removed_and_those_of_running_ones_kept()
    {
        var root = Path.Combine(TestEnvironment.SharedHome, "receipt-prune-" + Guid.NewGuid().ToString("N"));
        using var mine = new RuntimeReceipt("claude", "mine", root);
        var folder = Path.GetDirectoryName(mine.PathName)!;
        string Receipt(string name) { var path = Path.Combine(folder, name); File.WriteAllText(path, "{}"); return path; }
        var ended = Receipt("windows-codex-2147483646-638000000000000000-s.json");
        var reused = Receipt($"windows-claude-{Environment.ProcessId}-638000000000000000-s.json"); // same PID, another birth
        var temporary = Receipt($"windows-claude-2147483646-638000000000000000-s.json.{Guid.NewGuid():N}.tmp");
        var kept = new[] { mine.PathName, Receipt("windows-notes.json"), Receipt("browser-claude-2147483646-638000000000000000-s.json") };
        Assert.Equal(0, RuntimeReceipt.Prune(folder, DateTimeOffset.UtcNow)); // within the grace period
        Assert.Equal(3, RuntimeReceipt.Prune(folder, DateTimeOffset.UtcNow.AddHours(2)));
        foreach (var path in new[] { ended, reused, temporary }) Assert.False(File.Exists(path), path);
        foreach (var path in kept) Assert.True(File.Exists(path), path);
        Assert.Equal(0, RuntimeReceipt.Prune(Path.Combine(root, "none"), DateTimeOffset.UtcNow));
    }
}
