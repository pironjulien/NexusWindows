// The logs tool must let an AI find a failure of the tool by itself: what failed, on which app, why, in which version
// and session (audit of 01/12/2026). Isolated homes only; no window is shown or touched.
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class McpLogsDiagnosticsTests
{
    static void InHome(Action<string> body)
    {
        var root = Directory.CreateTempSubdirectory("nexus-logs-diag-").FullName;
        var home = Environment.GetEnvironmentVariable("NEXUS_WINDOWS_HOME");
        var journal = Environment.GetEnvironmentVariable("NEXUS_JOURNAL_HOME");
        try
        {
            Environment.SetEnvironmentVariable("NEXUS_WINDOWS_HOME", root);
            Environment.SetEnvironmentVariable("NEXUS_JOURNAL_HOME", Path.Combine(root, "journal-home"));
            body(root);
        }
        finally
        {
            Environment.SetEnvironmentVariable("NEXUS_WINDOWS_HOME", home);
            Environment.SetEnvironmentVariable("NEXUS_JOURNAL_HOME", journal);
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }

    static JsonArray Logs(McpServer.SessionState state, JsonObject args) => McpServer.LogsNative(state, args)["structuredContent"]!["records"]!.AsArray();

    static void JournalRow(string root, string row)
    {
        var dir = Path.Combine(root, "journal-home", "windows", "claude");
        Directory.CreateDirectory(dir);
        File.AppendAllText(Path.Combine(dir, "2026-11.jsonl"), row + "\n");
    }

    [Fact]
    public void Logs_merge_the_shared_journal_with_call_records()
    {
        InHome(root =>
        {
            var state = new McpServer.SessionState("claude");
            JournalRow(root, """{"v":1,"ts":"2026-11-30T10:00:00.000Z","agent":"claude","outil":"3.18.5","appel":"abc123def456","app":"notepad.exe","action":"click","technique":"UIA Invoke","issue":"✗","statut":"failed","ms":12,"erreur":"Target is disabled"}""");
            McpServer.WriteDebugRecord(state, "look", new JsonObject(), null, 5, new InvalidOperationException("Name a window (look window=...)"));
            var records = Logs(state, new JsonObject { ["count"] = 10, ["errors_only"] = true });
            Assert.Equal(2, records.Count);
            var row = records.Single(r => r!["source"]?.GetValue<string>() == "journal")!;
            Assert.Equal("click", row["tool"]!.GetValue<string>());
            Assert.Equal("notepad.exe", row["app"]!.GetValue<string>());
            Assert.Equal("3.18.5", row["version"]!.GetValue<string>());
            Assert.Equal("Target is disabled", row["error"]!.GetValue<string>());
            Assert.Single(records, r => r!["source"]?.GetValue<string>() == "call");
            Assert.Single(Logs(state, new JsonObject { ["source"] = "journal" }));
            Assert.Single(Logs(state, new JsonObject { ["source"] = "calls" }));
        });
    }

    [Fact]
    public void A_failed_call_says_what_on_which_app_why_and_in_which_version_without_private_text()
    {
        InHome(root =>
        {
            var state = new McpServer.SessionState("claude");
            state.BoundWindow = (42, @"process:C:\Apps\Notepad.exe", "Private window title", 7);
            var typed = new JsonObject { ["window"] = "Private window title", ["steps"] = new JsonArray(new JsonObject { ["do"] = "type", ["text"] = "hunter2 swordfish" }) };
            McpServer.WriteDebugRecord(state, "act", typed, null, 3, new InvalidOperationException("Name a window (look window=...)"));
            McpServer.WriteDebugRecord(state, "act", typed, null, 3, new InvalidOperationException("Could not type hunter2 swordfish here"));
            McpServer.WriteDebugRecord(state, "act", typed, new JsonObject { ["structuredContent"] = new JsonObject
            {
                ["status"] = "refused", ["success"] = false,
                ["message"] = "Refused: accord expired. Nothing was done. Outward action (sending, calling, paying, publishing, sharing): the user's accord is bound to this EXACT action:\nsend hunter2",
                ["steps"] = new JsonArray(new JsonObject { ["status"] = "failed", ["technique"] = "UIA Invoke", ["message"] = "The field showed no change for 5 s; no replay" }),
            } }, 4);
            var records = Logs(state, new JsonObject { ["count"] = 10, ["source"] = "calls" });
            Assert.Equal(3, records.Count);
            foreach (var record in records)
            {
                Assert.Equal("notepad.exe", record!["app"]!.GetValue<string>());
                Assert.Equal(McpServer.Version, record["version"]!.GetValue<string>());
                Assert.Equal(state.SessionId, record["session"]!.GetValue<string>());
            }
            Assert.Equal("InvalidOperationException: Name a window", records[0]!["error"]!.GetValue<string>());
            Assert.Equal("InvalidOperationException", records[1]!["error"]!.GetValue<string>());
            Assert.Equal("Refused: accord expired; outward action awaits the user's accord, nothing was done", records[2]!["error"]!.GetValue<string>());
            Assert.Equal("The field showed no change for 5 s; no replay", records[2]!["steps"]![0]!["message"]!.GetValue<string>());
            var all = string.Join("\n", Directory.GetFiles(Path.Combine(root, "logs")).Select(File.ReadAllText)) + Logs(state, new JsonObject()).ToJsonString();
            Assert.DoesNotContain("hunter2", all);
            Assert.DoesNotContain("swordfish", all);
            Assert.DoesNotContain("Private", all);
        });
    }

    [Fact]
    public void Unknown_tools_are_kept_in_the_call_records()
    {
        InHome(_ =>
        {
            var state = new McpServer.SessionState("claude");
            var answer = McpServer.HandleMessage(state, """{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"screenshot_now","arguments":{}}}""")!;
            Assert.NotNull(answer["error"]);
            var record = Assert.Single(Logs(state, new JsonObject { ["errors_only"] = true }))!;
            Assert.Equal("invalid", record["tool"]!.GetValue<string>());
            Assert.Equal("screenshot_now", record["requested"]!.GetValue<string>());
            Assert.Equal("ArgumentException: Unknown tool", record["error"]!.GetValue<string>());
        });
    }

    [Fact]
    public void Logs_filter_by_tool_and_date()
    {
        InHome(root =>
        {
            var state = new McpServer.SessionState("claude");
            JournalRow(root, """{"v":1,"ts":"2026-11-02T10:00:00.000Z","agent":"claude","outil":"3.18.5","appel":null,"app":"notepad.exe","action":"launch","technique":"native:app","issue":"✓","statut":"verified","ms":12,"erreur":null}""");
            JournalRow(root, """{"v":1,"ts":"2026-11-20T10:00:00.000Z","agent":"claude","outil":"3.18.5","appel":null,"app":"notepad.exe","action":"click","technique":"UIA Invoke","issue":"✓","statut":"verified","ms":12,"erreur":null}""");
            McpServer.WriteDebugRecord(state, "look", new JsonObject(), new JsonObject { ["structuredContent"] = new JsonObject() }, 5);
            McpServer.WriteDebugRecord(state, "windows", new JsonObject(), new JsonObject { ["structuredContent"] = new JsonObject() }, 5);
            Assert.Equal(["look"], Logs(state, new JsonObject { ["tool"] = "look" }).Select(r => r!["tool"]!.GetValue<string>()));
            Assert.Equal(["launch"], Logs(state, new JsonObject { ["tool"] = "launch" }).Select(r => r!["tool"]!.GetValue<string>()));
            Assert.Equal(["click", "look", "windows"], Logs(state, new JsonObject { ["since"] = "2026-11-10" }).Select(r => r!["tool"]!.GetValue<string>()));
        });
    }

    [Fact]
    public void Server_start_removes_call_records_older_than_thirty_days_only()
    {
        var root = Directory.CreateTempSubdirectory("nexus-logs-prune-").FullName;
        try
        {
            var logs = Path.Combine(root, "logs");
            Directory.CreateDirectory(logs);
            var old = Path.Combine(logs, DateTime.Now.AddDays(-45).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) + ".jsonl");
            var recent = Path.Combine(logs, DateTime.Now.AddDays(-3).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) + ".jsonl");
            var other = Path.Combine(logs, "notes.jsonl");
            foreach (var file in new[] { old, recent, other }) File.WriteAllText(file, "{}\n");
            using (var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"], new Dictionary<string, string>
            {
                ["NEXUS_WINDOWS_HOME"] = root, ["NEXUS_JOURNAL_HOME"] = Path.Combine(root, "journal"), ["NEXUS_SHARED_HOME"] = root,
            }))
                Assert.NotNull(server.Rpc("tools/list")["result"]);
            Assert.False(File.Exists(old));
            Assert.True(File.Exists(recent));
            Assert.True(File.Exists(other));
        }
        finally { try { Directory.Delete(root, true); } catch (IOException) { } }
    }
}
