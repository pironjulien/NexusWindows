// Elevated windows (Elevated.cs): which requests go to the elevated helper, how its answers come back, and what the agent
// is told when the route is not available. No helper is started and no window is touched here; the live route is
// measured by the bench (bench/README.md, suite elevated) in a disposable Windows Sandbox.
using System.IO.Pipes;
using System.Text.Json;

namespace NexusWindows.Tests;

[Collection("Engine")]
public sealed class ElevatedRouteTests : IDisposable
{
    readonly Func<uint, int?> integrity = Elevated.IntegrityOf;
    readonly Func<int> self = Elevated.SelfIntegrity;
    readonly Func<string> free = Elevated.NexusFreePath;
    public void Dispose() { Elevated.IntegrityOf = integrity; Elevated.SelfIntegrity = self; Elevated.NexusFreePath = free; }

    static JsonElement Request(object value) => JsonElement.Parse(JsonSerializer.Serialize(value));
    const long Desktop = 0x10010; // any id: the integrity seams answer for it

    [Fact]
    public void Only_a_window_above_the_engine_goes_to_the_helper()
    {
        Elevated.SelfIntegrity = () => Elevated.Medium;
        Elevated.IntegrityOf = _ => Elevated.High;
        Assert.True(Elevated.Applies(Request(new { operation = "inspect", windowId = Desktop })));
        // No window (the list of windows), or a window at the engine's own level or below: here.
        Assert.False(Elevated.Applies(Request(new { operation = "windows" })));
        Elevated.IntegrityOf = _ => Elevated.Medium;
        Assert.False(Elevated.Applies(Request(new { operation = "inspect", windowId = Desktop })));
        Elevated.IntegrityOf = _ => null; // unreadable (protected process): never guessed
        Assert.False(Elevated.Applies(Request(new { operation = "inspect", windowId = Desktop })));
        // An elevated engine needs no helper.
        Elevated.SelfIntegrity = () => Elevated.High; Elevated.IntegrityOf = _ => Elevated.High;
        Assert.False(Elevated.Applies(Request(new { operation = "inspect", windowId = Desktop })));
    }

    [Fact]
    public void A_system_window_is_refused_before_anything_is_sent()
    {
        Elevated.SelfIntegrity = () => Elevated.Medium;
        Elevated.IntegrityOf = _ => Elevated.System;
        var error = Assert.Throws<ActionRefusedException>(() => Elevated.Applies(Request(new { operation = "click", windowId = Desktop })));
        Assert.Contains("SYSTEM", error.Message);
    }

    [Fact]
    public void Without_nexusfree_the_step_is_refused_and_says_why()
    {
        Elevated.NexusFreePath = () => Path.Combine(Path.GetTempPath(), "no-nexus-free-" + Guid.NewGuid().ToString("N"), "NexusFree.exe");
        var error = Assert.Throws<ActionRefusedException>(() => Elevated.Execute(Request(new { operation = "inspect", windowId = Desktop })));
        Assert.Contains("runs as administrator", error.Message);
        Assert.Contains("NexusFree is not installed", error.Message);
        Assert.Contains("Nothing was sent", error.Message);
    }

    // The helper ends by itself after its idle time: the next request opens another one, instead of an « outcome unknown ».
    [Fact]
    public void A_helper_that_has_ended_is_seen_before_anything_is_sent_to_it()
    {
        var name = "NexusWindows.Test." + Guid.NewGuid().ToString("N");
        using var pipe = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        using (var client = new NamedPipeClientStream(".", name, PipeDirection.InOut))
        {
            client.Connect(5000); pipe.WaitForConnection();
            Assert.True(Elevated.ClientAlive(pipe));
        }
        Assert.True(pipe.IsConnected); // what the engine trusted
        Assert.False(Elevated.ClientAlive(pipe));
    }

    [Fact]
    public void The_helper_answers_with_the_same_kinds_of_failure()
    {
        Assert.IsType<BackgroundNotApplicableException>(Elevated.Rebuild(nameof(BackgroundNotApplicableException), "x"));
        Assert.IsType<GuardRailException>(Elevated.Rebuild(nameof(GuardRailException), "x"));
        Assert.IsType<ActionRefusedException>(Elevated.Rebuild(nameof(WindowBusyException), "x"));
        Assert.IsType<EmergencyStopException>(Elevated.Rebuild(nameof(EmergencyStopException), "x"));
        Assert.IsType<JulienActiveException>(Elevated.Rebuild(nameof(JulienActiveException), "x"));
        Assert.IsType<AfterInputException>(Elevated.Rebuild(nameof(AfterInputException), "x"));
        Assert.IsType<InvalidOperationException>(Elevated.Rebuild("NullReferenceException", "x"));
        // A request without its identity is refused by the helper, before anything runs.
        using var reply = JsonDocument.Parse(Elevated.Serve("""{"operation":"inspect","windowId":1}"""));
        Assert.False(reply.RootElement.GetProperty("ok").GetBoolean());
        Assert.False(reply.RootElement.GetProperty("inputStarted").GetBoolean());
        Assert.Contains("identity", reply.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public void The_helper_entry_points_refuse_anything_but_their_exact_use()
    {
        // Not SYSTEM: the launcher refuses (the tests never run as SYSTEM).
        Assert.Equal(1, Elevated.Launch(["--elevated-launch", "1", "1", "claude", "NexusWindows.Elevated." + Guid.NewGuid().ToString("N")]));
        // A non-elevated worker, or a bad agent or pipe name, ends at once.
        Assert.NotEqual(0, Elevated.Worker(["--elevated-worker", "1", "claude", "NexusWindows.Elevated." + Guid.NewGuid().ToString("N")]));
        Assert.NotEqual(0, Elevated.Worker(["--elevated-worker", "1", "nobody", "pipe"]));
    }
}
