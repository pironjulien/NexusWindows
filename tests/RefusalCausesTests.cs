// Causes lost or misleading in the usage logs of December 2026: a missing target announced as a « virtualized list »,
// refusals recorded without their cause, and a foreground taking recorded when only the user had moved.
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class RefusalCausesTests
{
    [DllImport("user32.dll")] static extern nint GetDesktopWindow();

    static string Logged(Exception error, params string[] caller) => McpServer.DebugException(error, caller);

    [Fact]
    public void An_unnamed_target_that_is_gone_is_refused_as_absent_not_as_a_virtualized_list()
    {
        var step = new JsonObject { ["kind"] = "click", ["selector"] = new JsonObject { ["role"] = "button", ["automationId"] = "current-gone" } };
        var sent = false;
        var error = Assert.Throws<ActionRefusedException>(() => McpServer.PrepareNativeTarget(new McpServer.SessionState("claude"), step,
            new JsonObject { ["elements"] = new JsonArray() }, () => sent = true));
        Assert.False(sent);
        Assert.StartsWith("Target absent from the current window; nothing was sent", error.Message);
        Assert.DoesNotContain("virtualized", error.Message);
        Assert.Equal("ActionRefusedException: Target absent from the current window", Logged(error, "current-gone"));
    }

    // A launch logged on 30/12/2026 as « Unexpected HRESULT has been returned », without the code that tells its cause.
    [Fact]
    public void A_com_error_is_logged_with_its_code_wherever_it_was_raised()
    {
        var error = Assert.Throws<COMException>(() => Marshal.ThrowExceptionForHR(unchecked((int)0x80270254)));
        Assert.Equal("COMException: COM error 0x80270254", Logged(error));
        Assert.Equal("COMException: COM error 0x80270254", Logged(error, "com error", "unexpected hresult")); // no echo of the call
        foreach (var sent in new[] { false, true })
            Assert.StartsWith("COM error 0x80270254: ", McpServer.RoutineFailure(error, sent)["message"]!.GetValue<string>());
        Assert.Equal("COM error 0x80270254: " + error.Message, ComWorker.ErrorText(new COMException(ComWorker.ErrorText(error), error.HResult))); // said once
    }

    // Access denied, invalid argument, no such interface...: .NET raises them under another type than COMException, which the
    // callers catch. The type and the message stay, the code is recorded.
    [Theory]
    [InlineData(unchecked((int)0x80070005), typeof(UnauthorizedAccessException))]
    [InlineData(unchecked((int)0x80070057), typeof(ArgumentException))]
    [InlineData(unchecked((int)0x80004002), typeof(InvalidCastException))]
    [InlineData(unchecked((int)0x80131509), typeof(InvalidOperationException))]
    [InlineData(unchecked((int)0x80270254), typeof(COMException))]
    public void A_com_error_keeps_its_type_and_is_logged_with_its_code(int code, Type type)
    {
        var text = "COM error 0x" + code.ToString("X8", System.Globalization.CultureInfo.InvariantCulture);
        var interop = Assert.ThrowsAny<Exception>(() => Marshal.ThrowExceptionForHR(code));
        var error = Assert.ThrowsAny<Exception>(() => ComUia.Check(code));
        Assert.Equal(type, error.GetType()); Assert.Equal(interop.GetType(), error.GetType());
        Assert.Equal(interop.Message, error.Message); Assert.Equal(interop.HResult, error.HResult);
        Assert.Equal(type.Name + ": " + text, Logged(error));
        Assert.StartsWith(text + ": ", McpServer.RoutineFailure(error, false)["message"]!.GetValue<string>());
        // Out of the UI Automation process, only the text comes back.
        Assert.StartsWith(text + ": ", ComWorker.Failure(error).message);
        Assert.StartsWith(text + ": ", Assert.ThrowsAny<Exception>(() => ComBridge.BeforeRequest<int>(() => throw error)).Message);
        ComUia.Check(0); ComUia.Check(1); // S_OK, S_FALSE
        Assert.Equal("denied", ComWorker.ErrorText(new UnauthorizedAccessException("denied"))); // a file's refusal is no COM error
    }

    [Theory]
    [InlineData("--profile-directory=Default", "A browser profile is never supplied by the model")]
    [InlineData("--remote-debugging-port=9222 --app-id=control-channel", "Launch switch opens a control channel")]
    [InlineData("--single-argument=x", "single-argument would neutralize the tool's own profile/control switches")]
    public void A_launch_refused_for_its_arguments_is_logged_with_its_cause(string args, string cause)
    {
        var root = Directory.CreateTempSubdirectory("nexus-refusal-").FullName;
        try
        {
            var chrome = Path.Combine(root, "chrome.exe"); File.WriteAllText(chrome, "");
            var error = Assert.Throws<ActionRefusedException>(() => McpServer.PlanClaudeLaunch(chrome, args, false, false, []));
            Assert.Equal("ActionRefusedException: " + cause, Logged(error, chrome, args));
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public void An_unknown_application_and_a_refused_steam_switch_are_logged_with_their_cause()
    {
        const string app = "nexus-absent-application";
        var unknown = Assert.Throws<ActionRefusedException>(() => McpServer.PlanClaudeLaunch(app, "", false, false, []));
        Assert.Equal("ActionRefusedException: Neither an executable nor a Start menu application", Logged(unknown, app));
        const string args = "--profile-directory=Default";
        Assert.Equal("ActionRefusedException: Steam switch opens a control channel or selects a profile", Logged(new ActionRefusedException(Steam.ArgsProblem(args)!), args));
    }

    [Fact]
    public void A_click_whose_point_is_covered_is_logged_with_its_cause()
    {
        var message = Physical.PointMissed(120, 340);
        Assert.Contains("(120, 340)", message);
        Assert.Equal("The target window is not at the point aimed at, covered or moved", Journal.CleanError(message));
        Assert.Equal("InvalidOperationException: The target window is not at the point aimed at", Logged(new InvalidOperationException(message), "covered"));
    }

    [Fact]
    public void An_interaction_without_postcondition_is_logged_with_its_cause()
    {
        var error = Assert.Throws<ActionRefusedException>(() => McpServer.NativeInteraction.ValidateSteps("claude", new JsonArray(new JsonObject { ["kind"] = "click" }), false));
        Assert.Equal("ActionRefusedException: An interaction needs semantic steps with an explicit postcondition for every step", Logged(error, "explicit"));
    }

    [Theory]
    [InlineData(0, true, "not-taken")]
    [InlineData(10, true, "not-taken")]
    [InlineData(20, false, "not-taken")]
    [InlineData(20, true, "kept-by-user")]
    public void The_user_keeps_a_window_only_when_the_gesture_had_put_one_in_front(int front, bool opened, string result) =>
        Assert.Equal(result, Program.WatchEndedByUser(front, 10, () => opened));

    // The watch itself, on the desktop window (it opens nothing): an input that differs from the noted one ends it at once.
    // Nothing is sent and the foreground is only read.
    [Fact]
    public async Task A_watch_ended_by_the_user_records_no_taking_when_nothing_came_in_front()
    {
        Program.LastDialogWatch = null;
        Program.WatchOpenedDialog(GetDesktopWindow(), 1, unchecked(Win32.Probe().LastInput + 0x40000000));
        var watch = Assert.IsAssignableFrom<Task<string>>(Program.LastDialogWatch);
        Program.LastDialogWatch = null;
        Assert.Equal("not-taken", await watch.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
    }
}
