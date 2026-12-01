// A JSON-RPC internal error (the session's last line of defence, McpServer.ResponseLine) is kept in the call records,
// not only on stderr: an AI reading logs sees it. Isolated home; no window is shown or touched.
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class McpLogsRpcTests
{
    [Fact]
    public void Internal_request_errors_are_kept_in_the_call_records()
    {
        var root = Directory.CreateTempSubdirectory("nexus-logs-rpc-").FullName;
        var home = Environment.GetEnvironmentVariable("NEXUS_WINDOWS_HOME");
        var journal = Environment.GetEnvironmentVariable("NEXUS_JOURNAL_HOME");
        try
        {
            Environment.SetEnvironmentVariable("NEXUS_WINDOWS_HOME", root);
            Environment.SetEnvironmentVariable("NEXUS_JOURNAL_HOME", Path.Combine(root, "journal-home"));
            var state = new McpServer.SessionState("claude");
            var answer = JsonNode.Parse(McpServer.ResponseLine("""{"jsonrpc":"2.0","id":4,"method":"tools/list"}""", _ => throw new InvalidOperationException("Decoder failed (fixture)"), state)!)!;
            Assert.Equal(-32603, answer["error"]!["code"]!.GetValue<int>());
            var record = Assert.Single(McpServer.LogsNative(state, new JsonObject { ["errors_only"] = true })["structuredContent"]!["records"]!.AsArray())!;
            Assert.Equal("rpc", record["tool"]!.GetValue<string>());
            Assert.Equal("tools/list", record["requested"]!.GetValue<string>());
            Assert.Equal("InvalidOperationException: Decoder failed", record["error"]!.GetValue<string>());
            Assert.Equal(McpServer.Version, record["version"]!.GetValue<string>());
        }
        finally
        {
            Environment.SetEnvironmentVariable("NEXUS_WINDOWS_HOME", home);
            Environment.SetEnvironmentVariable("NEXUS_JOURNAL_HOME", journal);
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }
}
