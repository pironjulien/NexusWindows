// Minimal MCP client over stdio (JSON-RPC, one message per line), the transport all three tools serve. The bench is a
// deterministic client: no model chooses the calls, so the comparison is between the tools, not between models.
using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;

namespace NexusCompare;

internal sealed record ToolResult(string Text, JsonNode? Structured, bool IsError, bool HasImage);

internal sealed class McpClient : IAsyncDisposable
{
    readonly Process process;
    readonly StreamWriter input;
    readonly StreamReader output;
    readonly StringBuilder errors = new();
    int nextId;

    public string ServerName { get; private set; } = "";
    public string ServerVersion { get; private set; } = "";
    public JsonArray Tools { get; private set; } = [];
    public int Calls { get; set; }
    public int ProcessId => process.Id;

    McpClient(Process process, StreamWriter input, StreamReader output) { this.process = process; this.input = input; this.output = output; }

    public static async Task<McpClient> StartAsync(string executable, IEnumerable<string> arguments, IDictionary<string, string>? environment = null)
    {
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = new UTF8Encoding(false), StandardInputEncoding = new UTF8Encoding(false), StandardErrorEncoding = new UTF8Encoding(false),
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        foreach (var (key, value) in environment ?? new Dictionary<string, string>()) start.Environment[key] = value;
        var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start " + executable);
        var client = new McpClient(process, process.StandardInput, process.StandardOutput);
        process.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (client.errors) { if (client.errors.Length < 20000) client.errors.AppendLine(e.Data); } };
        process.BeginErrorReadLine();
        return await client.InitializeAsync();
    }

    /// <summary>The same server started at medium integrity (Native.StartMedium): the elevated suite.</summary>
    public static async Task<McpClient> StartMediumAsync(string executable, IEnumerable<string> arguments, bool normalUser = false)
    {
        var line = "\"" + executable + "\" " + string.Join(' ', arguments.Select(a => a.Contains(' ') ? "\"" + a + "\"" : a));
        var (pid, stdin, stdout, stderr) = Native.StartMedium(line, Path.GetDirectoryName(executable), normalUser);
        var process = Process.GetProcessById((int)pid);
        var client = new McpClient(process, new StreamWriter(stdin, new UTF8Encoding(false)) { AutoFlush = true }, new StreamReader(stdout, new UTF8Encoding(false)));
        _ = Task.Run(async () =>
        {
            using var errorReader = new StreamReader(stderr, new UTF8Encoding(false));
            string? e;
            while ((e = await errorReader.ReadLineAsync()) is not null) lock (client.errors) { if (client.errors.Length < 20000) client.errors.AppendLine(e); }
        });
        return await client.InitializeAsync();
    }

    async Task<McpClient> InitializeAsync()
    {
        var client = this;
        var init = await client.RequestAsync("initialize", new JsonObject
        {
            ["protocolVersion"] = "2025-06-18",
            ["capabilities"] = new JsonObject(),
            ["clientInfo"] = new JsonObject { ["name"] = "nexus-compare-bench", ["version"] = "1" },
        }, 180);
        client.ServerName = init?["serverInfo"]?["name"]?.ToString() ?? "";
        client.ServerVersion = init?["serverInfo"]?["version"]?.ToString() ?? "";
        await client.SendAsync(new JsonObject { ["jsonrpc"] = "2.0", ["method"] = "notifications/initialized" });
        client.Tools = (await client.RequestAsync("tools/list", [], 60))?["tools"]?.DeepClone() as JsonArray ?? [];
        return client;
    }

    public string StandardError { get { lock (errors) return errors.ToString(); } }

    async Task SendAsync(JsonObject message)
    {
        await input.WriteLineAsync(message.ToJsonString());
        await input.FlushAsync();
    }

    async Task<JsonNode?> RequestAsync(string method, JsonObject parameters, double timeoutSeconds)
    {
        var id = Interlocked.Increment(ref nextId);
        await SendAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["method"] = method, ["params"] = parameters });
        using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
        while (true)
        {
            var line = await output.ReadLineAsync(cancel.Token) ?? throw new IOException("The MCP server stopped. " + StandardError);
            JsonNode? reply;
            try { reply = JsonNode.Parse(line); }
            catch (System.Text.Json.JsonException) { continue; }
            if (reply?["method"] is not null && reply["id"] is { } requestId)
            {
                // A request from the server (roots, sampling, elicitation): answer that this client offers none.
                await SendAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = requestId.DeepClone(), ["error"] = new JsonObject { ["code"] = -32601, ["message"] = "not supported" } });
                continue;
            }
            if (reply?["id"] is JsonValue value && value.TryGetValue<int>(out var got) && got == id)
                return reply["error"] is { } error ? throw new InvalidOperationException(error.ToJsonString()) : reply["result"];
        }
    }

    public async Task<ToolResult> CallAsync(string tool, JsonObject arguments, double timeoutSeconds = 90)
    {
        Calls++;
        JsonNode? result;
        try { result = await RequestAsync("tools/call", new JsonObject { ["name"] = tool, ["arguments"] = arguments }, timeoutSeconds); }
        catch (InvalidOperationException error) { return new ToolResult("JSON-RPC error: " + error.Message, null, true, false); }
        var text = new StringBuilder();
        var image = false;
        foreach (var item in result?["content"] as JsonArray ?? [])
        {
            if (item?["type"]?.ToString() == "text") text.Append(item["text"]).Append('\n');
            else if (item?["type"]?.ToString() == "image") image = true;
        }
        var isError = result?["isError"] is JsonValue e && e.TryGetValue<bool>(out var b) && b;
        return new ToolResult(text.ToString().TrimEnd('\n'), result?["structuredContent"] ?? Report(text.ToString()), isError, image);
    }

    /// <summary>The JSON report an answer's text starts with (NexusWindows' act and launch, look with format json, since
    /// 3.21.0, which no longer sends it a second time as structured content).</summary>
    static JsonNode? Report(string text)
    {
        if (!text.StartsWith('{')) return null;
        try { return JsonNode.Parse(text.Split('\n')[0]); }
        catch (System.Text.Json.JsonException) { return null; }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            input.Close();
            if (!process.WaitForExit(5000)) process.Kill(true);
        }
        catch (InvalidOperationException) { }
        process.Dispose();
        await Task.CompletedTask;
    }
}
