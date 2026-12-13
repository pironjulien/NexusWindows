// The standard hand-off (HandOff.cs): one fixed sentence, in the Windows display language, only when a step was refused
// before any input for want of a background route; never on a success, a failure of another kind, or an uncertain step.
using System.Globalization;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class HandOffTests
{
    static JsonObject Data(JsonObject response) => response["structuredContent"]!.AsObject();
    static JsonArray Steps(params JsonObject[] steps) => new([.. steps]);

    [Fact]
    public void The_sentence_follows_the_windows_display_language()
    {
        Assert.Equal("Je n'y arrive pas sans la souris : tu me laisses le PC 10 secondes ? Réponds oui, puis ne touche plus à rien jusqu'à ce que je te le rende.", HandOff.Ask(new CultureInfo("fr-FR")));
        Assert.StartsWith("I can't do this without the mouse: can you leave me the PC for 10 seconds?", HandOff.Ask(new CultureInfo("en-US")));
        Assert.StartsWith("I can't", HandOff.Ask(new CultureInfo("de-DE")));
        Assert.Contains("foreground:true", HandOff.Then);
    }

    [Fact]
    public void Only_a_step_refused_for_the_foreground_carries_the_hand_off()
    {
        var state = new McpServer.SessionState("claude");
        var refused = new JsonObject { ["status"] = "refused", ["mark"] = "✗", ["success"] = false, ["needsForeground"] = true };
        var withHandOff = Data(McpServer.BatchResponse(state, Steps(refused), 1, 0, "failed", null));
        Assert.Equal(HandOff.Ask(), withHandOff["handOff"]!["ask"]!.GetValue<string>());
        Assert.Contains(HandOff.Ask(), withHandOff["next"]!.GetValue<string>());

        // Sent but unconfirmed, a guard rail, or a success: no hand-off, the usual next step.
        var unsure = new JsonObject { ["status"] = "sent-unconfirmed", ["mark"] = "~", ["needsForeground"] = true };
        Assert.Null(Data(McpServer.BatchResponse(state, Steps(unsure), 1, 0, "failed", null))["handOff"]);
        var guard = new JsonObject { ["status"] = "refused", ["mark"] = "✗" };
        Assert.Null(Data(McpServer.BatchResponse(state, Steps(guard), 1, 0, "failed", null))["handOff"]);
        var done = new JsonObject { ["status"] = "verified", ["mark"] = "✓", ["success"] = true };
        Assert.Null(Data(McpServer.BatchResponse(state, Steps(done), 1, 1, "success", null))["handOff"]);
    }
}
