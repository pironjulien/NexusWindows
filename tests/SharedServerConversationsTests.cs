// Codex and Antigravity share one server between all their conversations and sub-agents: each call carries its
// conversation in _meta, and each conversation keeps its own window, observation, agreements and clipboard loan. The
// desktop is only read here, and a wait of 10 ms is the only step sent.
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public sealed class SharedServerConversationsTests
{
    static JsonObject Call(McpStdioTests.Server server, bool modern, JsonObject? conversation, string tool, object arguments)
    {
        var meta = conversation?.DeepClone().AsObject() ?? [];
        if (modern) { meta["io.modelcontextprotocol/protocolVersion"] = "2026-07-28"; meta["io.modelcontextprotocol/clientCapabilities"] = new JsonObject(); }
        return server.Rpc("tools/call", new { name = tool, arguments, _meta = meta })["result"]!.AsObject();
    }
    static string Text(JsonObject result) => string.Join("\n", result["content"]!.AsArray().Select(c => c!["text"]?.S()));
    static string Head(JsonObject result) => Text(result) is { Length: > 300 } text ? text[..300] : Text(result);
    static string Observation(JsonObject look) => System.Text.RegularExpressions.Regex.Match(Text(look), "obs-[0-9]+-[0-9a-f]+").Value;

    [Theory]
    [InlineData("codex", "threadId", true)]
    [InlineData("codex", "threadId", false)]
    [InlineData("antigravity", "antigravity.google/root_conversation_id", false)]
    public void One_server_keeps_the_window_and_observation_of_each_conversation(string agent, string key, bool modern)
    {
        Assert.SkipWhen(McpServer.ShellWindow("desktop") is null, "this desktop has no Explorer shell");
        using var server = new McpStdioTests.Server(["--mcp", "--agent", agent]);
        JsonObject first = new() { [key] = "first" }, second = new() { [key] = "second" };
        var look = new { window = "desktop", show = "elements" };
        object Wait(string observation, double seconds) => new { window = "desktop", observation, then = "none", steps = new[] { new { kind = "wait", seconds } } };
        var mine = Observation(Call(server, modern, first, "look", look));
        Assert.NotEmpty(mine);
        // Without an observation nor a window, nothing of the first conversation is carried over to the second one.
        var unnamed = Call(server, modern, second, "act", new { then = "none", steps = new[] { new { kind = "wait", seconds = 0.01 } } });
        Assert.True(unnamed["isError"]?.B() == true && Text(unnamed).StartsWith("Name ", StringComparison.Ordinal), Head(unnamed));
        var theirs = Observation(Call(server, modern, second, "look", look));
        Assert.NotEqual(mine, theirs);
        // The second look neither replaced the observation of the first conversation...
        var acted = Call(server, modern, first, "act", Wait(mine, 0.01));
        Assert.True(acted["isError"]?.B() != true, Head(acted));
        // ...nor can an observation of one conversation serve the other.
        var borrowed = Call(server, modern, first, "act", Wait(theirs, 0.02));
        Assert.True(borrowed["isError"]?.B() == true && Text(borrowed).Contains("Observation already consumed or replaced", StringComparison.Ordinal), Head(borrowed));
    }

    // Claude starts one server per conversation and names none: everything stays as it was.
    [Fact]
    public void A_server_that_is_given_no_conversation_keeps_one_state()
    {
        Assert.SkipWhen(McpServer.ShellWindow("desktop") is null, "this desktop has no Explorer shell");
        using var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
        var mine = Observation(Call(server, false, null, "look", new { window = "desktop", show = "elements" }));
        var acted = Call(server, false, new JsonObject { ["claudecode/toolUseId"] = "toolu_1" }, "act", new { observation = mine, then = "none", steps = new[] { new { kind = "wait", seconds = 0.01 } } });
        Assert.True(acted["isError"]?.B() != true, Head(acted));
    }

    static string Request(string? conversation, string key = "threadId", string method = "tools/call") => new JsonObject
    {
        ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = method,
        ["params"] = new JsonObject { ["name"] = "windows", ["_meta"] = new JsonObject { [key] = conversation } },
    }.ToJsonString();

    [Fact]
    public void A_call_goes_to_the_state_of_the_conversation_it_names()
    {
        var unnamed = new McpServer.SessionState("codex");
        var conversations = new McpServer.Conversations(unnamed);
        var first = conversations.For(Request("a"));
        Assert.NotSame(unnamed, first);
        Assert.Equal("codex", first.Agent);
        Assert.Same(first, conversations.For(Request("a")));
        Assert.NotSame(first, conversations.For(Request("b")));
        // Nothing that names a conversation: the server's own state, as for Claude. The runtime receipt is the server's too.
        foreach (var line in new[] { Request(null), Request(""), Request("a", "claudecode/toolUseId"), Request("a", method: "server/discover"), """{"jsonrpc":"2.0","id":1,"method":"tools/call"}""",
            """{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"_meta":{"threadId":7}}}""", """{"jsonrpc":"2.0","id":1,"method":"tools/call","params":[]}""", "not json", "[]" })
            Assert.Same(unnamed, conversations.For(line));
    }

    [Fact]
    public void An_agreement_of_one_conversation_is_none_in_another()
    {
        var conversations = new McpServer.Conversations(new McpServer.SessionState("codex"));
        McpServer.SessionState first = conversations.For(Request("a")), second = conversations.For(Request("b"));
        // The accord of an outward action.
        var action = GardeFous.BuildAction("windows", "click", "Send", ["someone"], "hello");
        var token = first.Accords.Propose(action);
        Assert.Contains("accord unknown", second.Accords.Check(action, true, token), StringComparison.Ordinal);
        Assert.Equal("", first.Accords.Check(action, true, token));
        // The yes to an application coming in front: each call judges on its own conversation's.
        const uint process = 0x7FFF0003; // no such process: only its number counts
        var (agent, agreed) = (GardeFous.CurrentAgent, ChromiumInput.Agreed);
        void Judge(McpServer.SessionState state) { McpServer.CallTool(state, "logs", [], false); ChromiumInput.RequireFirstActivationAgreement(process); }
        try
        {
            McpServer.CallTool(first, "logs", [], false);
            ChromiumInput.Agreed.Add(process); // as PrimeAgreed does after foreground:true
            Judge(first);
            Assert.Throws<ForegroundNeededException>(() => Judge(second));
            Judge(first);
        }
        finally { (GardeFous.CurrentAgent, ChromiumInput.Agreed) = (agent, agreed); }
    }

    [Fact]
    public void An_idle_conversation_is_forgotten_and_their_number_is_bounded()
    {
        var now = 0L;
        var conversations = new McpServer.Conversations(new McpServer.SessionState("codex"), () => now);
        var first = conversations.For(Request("first"));
        now = McpServer.Conversations.IdleMs - 1;
        Assert.Same(first, conversations.For(Request("first"))); // used again: another hour
        now += McpServer.Conversations.IdleMs - 1;
        conversations.For(Request("other"));
        Assert.Same(first, conversations.For(Request("first")));
        now += McpServer.Conversations.IdleMs;
        conversations.For(Request("other"));
        Assert.NotSame(first, conversations.For(Request("first")));

        // Beyond the bound, the one unused for the longest time goes.
        conversations = new McpServer.Conversations(new McpServer.SessionState("codex"), () => now);
        var states = new List<McpServer.SessionState>();
        for (var i = 0; i < McpServer.Conversations.MaxKept; i++) { now++; states.Add(conversations.For(Request("c" + i))); }
        now++; Assert.Same(states[0], conversations.For(Request("c0")));
        now++; conversations.For(Request("one more"));
        Assert.Same(states[0], conversations.For(Request("c0")));
        Assert.Same(states[2], conversations.For(Request("c2")));
        Assert.NotSame(states[1], conversations.For(Request("c1")));
    }

    [Fact]
    public void A_conversation_is_kept_while_its_text_is_in_the_clipboard()
    {
        var now = 0L;
        var conversations = new McpServer.Conversations(new McpServer.SessionState("codex"), () => now);
        var lender = conversations.For(Request("lender"));
        List<(uint Format, byte[] Bytes)> content = [(13, System.Text.Encoding.Unicode.GetBytes("user\u0000"))];
        // A simulated clipboard: the user's own is never opened.
        var os = new Clipboard.Os(() => { }, () => { }, () => { content = []; return true; }, (format, bytes) => content.Add((format, bytes)), () => 1,
            () => content, () => System.Text.Encoding.Unicode.GetString(content[0].Bytes).TrimEnd('\u0000'), () => false);
        Clipboard.Write("task", os, lender);
        try
        {
            now = 2 * McpServer.Conversations.IdleMs;
            for (var i = 0; i < 2 * McpServer.Conversations.MaxKept; i++) { now++; conversations.For(Request("c" + i)); }
            Assert.Same(lender, conversations.For(Request("lender")));
        }
        finally { Assert.Equal("given-back", Clipboard.RestoreFor(lender)["status"].S()); }
        Assert.Equal("user", os.Text());
        now += 2 * McpServer.Conversations.IdleMs;
        conversations.For(Request("other"));
        Assert.NotSame(lender, conversations.For(Request("lender")));
    }
}
