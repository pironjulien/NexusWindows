// Agent sandboxes (Containment.cs): measured on 14/12/2026 with `codex sandbox`, Codex's Windows sandbox runs a command
// on a private desktop (and, "elevated", under a CodexSandboxOffline account) where none of the user's windows are.
// Every tool but the logs refuses there, before anything is sent, and says how to start NexusWindows instead.
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public sealed class ContainmentTests : IDisposable
{
    readonly Func<string?> probe = Containment.Probe;
    public void Dispose() { Containment.Probe = probe; Containment.Reset(); }

    [Fact]
    public void The_test_host_itself_is_not_contained()
    {
        Containment.Reset();
        Assert.Null(Containment.Reason());
    }

    [Fact]
    public void A_contained_engine_refuses_every_tool_but_the_logs_and_says_how_to_start_it()
    {
        Containment.Probe = () => Containment.Message("the private desktop CodexSandboxDesktop-1, where none of the user's windows are");
        Containment.Reset();
        var state = new McpServer.SessionState("codex");
        var error = Assert.Throws<ActionRefusedException>(() => McpServer.CallTool(state, "windows", new JsonObject(), true));
        Assert.Contains("agent sandbox", error.Message);
        Assert.Contains("[mcp_servers]", error.Message);
        Assert.Contains("Nothing was sent", error.Message);
    }
}
