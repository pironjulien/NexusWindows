using System.Text.RegularExpressions;

namespace NexusWindows.Tests;

// « Invisible » regression guard (watch of 18/12/2026, phantom-win's banned APIs): the calls that take the user's mouse,
// keyboard or foreground live only in the modules that hand them over with the user's agreement or give them back. A new
// call elsewhere fails here before it can ship, whatever the profile.
public class TakeoverApiTests
{
    static readonly Regex Call = new(@"\b(SendInput|SetForegroundWindow|SetCursorPos|mouse_event|keybd_event)\b", RegexOptions.Compiled);
    // Physical.cs: the hand-off (real mouse and keyboard under the token, after the user's yes); McpShell.cs: the shell
    // panel's keys, same hand-off; ChromiumReveal.cs: the agreed read in front; ForegroundToken.cs: the foreground given
    // back; WindowManagement.cs: the explicit « front » window action; Win32.cs: the declaration. AttachThreadInput is not
    // one of them: it only sets the target thread's simulated keyboard state (Keys.cs, TkInput.cs), the accepted route.
    static readonly HashSet<string> Allowed = ["Physical.cs", "McpShell.cs", "ChromiumReveal.cs", "ForegroundToken.cs", "WindowManagement.cs", "Win32.cs"];

    [Fact]
    public void Calls_that_take_the_users_input_stay_in_the_hand_off_modules()
    {
        var engine = Path.Combine(TestEnvironment.RepositoryRoot, "commun", "engine");
        var offenders = Directory.EnumerateFiles(engine, "*.cs", SearchOption.AllDirectories)
            .Where(f => !Allowed.Contains(Path.GetFileName(f)) && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .SelectMany(f => File.ReadLines(f).Select((line, i) => (File: Path.GetFileName(f), Line: i + 1, Code: Code(line))))
            .Where(x => Call.IsMatch(x.Code))
            .Select(x => $"{x.File}:{x.Line}: {x.Code.Trim()}").ToList();
        Assert.True(offenders.Count == 0, "Input-taking calls outside the hand-off modules:\n" + string.Join("\n", offenders));
    }

    // The code of a line without its comment and string literals (a comment may name the API it avoids).
    static string Code(string line)
    {
        var noStrings = Regex.Replace(line, "\"(?:[^\"\\\\]|\\\\.)*\"", "\"\"");
        var comment = noStrings.IndexOf("//", StringComparison.Ordinal);
        return comment >= 0 ? noStrings[..comment] : noStrings;
    }
}
