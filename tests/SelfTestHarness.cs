// In-process runner for the engine's offline self-checks (formerly the --*-selftest command-line options), which live in
// tests/EngineSelfTests and never ship in the engine: the JSON input goes in as standard input, the printed result
// comes back as text or JSON. Console and environment are process state, so every class using this harness belongs to
// the non-parallel "Engine" collection.
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[CollectionDefinition("Engine", DisableParallelization = true)]
public sealed class EngineGroup;

static class SelfTest
{
    static readonly JsonSerializerOptions Options = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    static readonly Lock Gate = new();

    /// <summary>Built engine executable next to the tests (ProjectReference), used for its helper children and the
    /// black-box process tests; NEXUS_TEST_ENGINE (test.ps1 -Engine) names another one instead, such as an installed
    /// Native AOT engine, so those tests run against the very binary a release ships.</summary>
    public static readonly string Engine = Environment.GetEnvironmentVariable("NEXUS_TEST_ENGINE") is { Length: > 0 } engine
        ? Path.GetFullPath(engine) : Path.Combine(AppContext.BaseDirectory, "NexusWindows.Engine.exe");

    static SelfTest() => Program.HelperExecutable = Engine;

    public static (int Code, string Output) Text(Func<int> run, string input = "", IDictionary<string, string?>? environment = null)
    {
        lock (Gate)
        {
            var saved = environment?.ToDictionary(e => e.Key, e => Environment.GetEnvironmentVariable(e.Key));
            var (inReader, outWriter) = (Console.In, Console.Out);
            var output = new StringWriter();
            try
            {
                if (environment is not null) foreach (var (key, value) in environment) Environment.SetEnvironmentVariable(key, value);
                Console.SetIn(new StringReader(input));
                Console.SetOut(output);
                var code = run();
                Console.Out.Flush();
                return (code, output.ToString());
            }
            finally
            {
                Console.SetIn(inReader);
                Console.SetOut(outWriter);
                if (saved is not null) foreach (var (key, value) in saved) Environment.SetEnvironmentVariable(key, value);
            }
        }
    }

    /// <summary>Runs a self-check fed with <paramref name="input"/> (serialized as JSON unless already a string) and
    /// parses its JSON output; a non-zero exit code fails the test with the output.</summary>
    public static JsonNode Json(Func<int> run, object? input = null, IDictionary<string, string?>? environment = null)
    {
        var text = input switch { null => "", string s => s, _ => JsonSerializer.Serialize(input, Options) };
        var (code, output) = Text(run, text, environment);
        Assert.True(code == 0, $"exit {code}: {output}");
        return JsonNode.Parse(output) ?? throw new InvalidDataException("empty self-check output");
    }

    /// <summary>Lines printed by a self-check that reports "ok ..." lines.</summary>
    public static string[] Lines(Func<int> run, string input = "")
    {
        var (code, output) = Text(run, input);
        Assert.True(code == 0, $"exit {code}: {output}");
        return output.Trim().Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>Serializes a result object returned directly by an internal test seam.</summary>
    public static JsonNode Node(object value) => JsonNode.Parse(JsonSerializer.Serialize(value, Options))!;

    /// <summary>Structural JSON equality (object key order ignored), like node:assert deepEqual.</summary>
    public static void Same(string expected, JsonNode? actual) =>
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), actual), $"expected {expected}, got {actual?.ToJsonString()}");

    /// <summary>The data of a tools/call answer: its structured content (a tool with an outputSchema), else the JSON
    /// report its first text block holds (act, launch, look with format json); any other text comes back as "message",
    /// with status "refused" for an error. "observation" is set to the id of the window's elements sent as text.</summary>
    public static JsonObject Data(JsonNode reply)
    {
        var result = reply["result"] as JsonObject ?? throw new Xunit.Sdk.XunitException("No answer: " + reply.ToJsonString());
        if (result["structuredContent"] is JsonObject structured) return structured;
        var texts = result["content"]!.AsArray().Where(c => c?["type"]?.GetValue<string>() == "text").Select(c => c!["text"].S()).ToList();
        var data = texts[0].StartsWith('{') ? JsonNode.Parse(texts[0])!.AsObject()
            : new JsonObject { ["message"] = texts[0], ["status"] = result["isError"]?.GetValue<bool>() == true ? "refused" : null };
        if (data["observation"] == null && texts.Where(t => !t.StartsWith('{')).Select(t => System.Text.RegularExpressions.Regex.Match(t, @"· observation (\S+)")).FirstOrDefault(m => m.Success) is { } shown)
            data["observation"] = shown.Groups[1].Value;
        return data;
    }

    public static string S(this JsonNode? node) => node!.GetValue<string>();
    public static bool B(this JsonNode? node) => node!.GetValue<bool>();
    public static long L(this JsonNode? node) => node!.GetValue<long>();
    public static int I(this JsonNode? node) => node!.GetValue<int>();
    public static string[] Strings(this JsonNode? node) => node!.AsArray().Select(n => n!.GetValue<string>()).ToArray();
    public static bool IsNull(this JsonNode? node) => node is null;
}
