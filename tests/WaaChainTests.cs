using System.Diagnostics;
using System.Text.Json;

namespace NexusWindows.Tests;

// The WindowsAgentArena chain of 7 January (bench/waa-agent/waa-chain.ps1), driven with a stand-in for waa.ps1 in a
// temporary folder (no VM, no Docker, no API call), and the agent side of its guards (Python unit tests). Audit of
// 18/12/2026: « docker stop » ended a run and the chain started the next paid one at once; nothing checked the rehearsal
// before the 65 $ strict run; a refused key would have let the runs go on for hours.
public class WaaChainTests
{
    static readonly string Bench = Path.Combine(RepositoryRoot(), "bench", "waa-agent");

    static string RepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "test.ps1")) && Directory.Exists(Path.Combine(dir.FullName, "bench"))) return dir.FullName;
        // Build outputs live outside the source tree (%USERPROFILE%\.nexus\build): the source folder of this file.
        return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(SourceFile())!, ".."));
    }
    static string SourceFile([System.Runtime.CompilerServices.CallerFilePath] string path = "") => path;

    // waa.ps1's stand-in: plays each run as runs.json says (exit code, summary), records its cap, and can touch the stop
    // file as the user would during that run.
    const string StandIn = """
        param([string]$Run, [double]$BudgetUsd, [string]$StopFile, [string]$KeyFile, [Parameter(ValueFromRemainingArguments)]$Rest)
        $plan = (Get-Content -Raw (Join-Path $PSScriptRoot 'runs.json') | ConvertFrom-Json).$Run
        Add-Content -LiteralPath (Join-Path $PSScriptRoot 'calls.log') -Value "$Run $BudgetUsd"
        Add-Content -LiteralPath (Join-Path $PSScriptRoot 'keys.log') -Value "$Run|$KeyFile"
        $dest = Join-Path $PSScriptRoot "results\$Run"; New-Item -ItemType Directory -Force $dest | Out-Null
        @{ tasks_planned = $plan.planned; tasks_evaluated = $plan.evaluated; score = $plan.score; cost_total_usd = $plan.cost;
           axes = @{ false_successes_after_check = $plan.after }; tasks = @() } | ConvertTo-Json -Depth 4 | Set-Content (Join-Path $dest 'summary.json')
        if ($plan.touchStop) { Set-Content -LiteralPath $StopFile -Value 'stop' }
        exit $plan.exit
        """;

    sealed class Chain : IDisposable
    {
        public readonly string Folder = Path.Combine(Path.GetTempPath(), "nexus-waa-chain-test-" + Guid.NewGuid().ToString("N"));
        public string State => Path.Combine(Folder, "state");
        public Chain(object runs)
        {
            Directory.CreateDirectory(Folder);
            File.Copy(Path.Combine(Bench, "waa-chain.ps1"), Path.Combine(Folder, "waa-chain.ps1"));
            File.WriteAllText(Path.Combine(Folder, "waa.ps1"), StandIn);
            File.WriteAllText(Path.Combine(Folder, "runs.json"), JsonSerializer.Serialize(runs));
        }
        public (int Exit, string Output, string[] Calls) Run(params string[] arguments)
        {
            var info = new ProcessStartInfo("pwsh") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            // -Command: a parameter followed by several values is an array ('a','b'), as a person types it.
            var command = new System.Text.StringBuilder($"& {Quote(Path.Combine(Folder, "waa-chain.ps1"))}");
            for (var i = 0; i < arguments.Length; i++)
            {
                if (arguments[i].StartsWith('-')) { command.Append(' ').Append(arguments[i]); continue; }
                var values = new List<string>();
                while (i < arguments.Length && !arguments[i].StartsWith('-')) values.Add(Quote(arguments[i++]));
                i--;
                command.Append(' ').Append(string.Join(',', values));
            }
            command.Append(" -StateDir ").Append(Quote(State)).Append("; exit $LASTEXITCODE");
            foreach (var a in new[] { "-NoProfile", "-NonInteractive", "-Command", command.ToString() }) info.ArgumentList.Add(a);
            using var p = Process.Start(info)!;
            var output = p.StandardOutput.ReadToEndAsync(); var error = p.StandardError.ReadToEndAsync();
            Assert.True(p.WaitForExit(120_000), "the chain did not end");
            var calls = Path.Combine(Folder, "calls.log");
            return (p.ExitCode, output.Result + error.Result, File.Exists(calls) ? File.ReadAllLines(calls) : []);
        }
        static string Quote(string text) => "'" + text.Replace("'", "''") + "'";
        // The test's own made-up folder: deleted, never left in the user's Recycle Bin.
        public void Dispose() { try { Directory.Delete(Folder, recursive: true); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } }
    }

    static (int Code, string Output) Execute(ProcessStartInfo info)
    {
        using var p = Process.Start(info)!;
        var output = p.StandardOutput.ReadToEndAsync(); var error = p.StandardError.ReadToEndAsync();
        if (!p.WaitForExit(120_000)) { p.Kill(true); return (-1, "timed out"); }
        return (p.ExitCode, output.Result + error.Result);
    }

    static object Ok(double score = 12, double cost = 3, int exit = 0, int evaluated = 12, int after = 0, bool touchStop = false) =>
        new { exit, planned = 12, evaluated, score, cost, after, touchStop };

    [Fact]
    public void A_run_that_ends_in_error_stops_the_chain()
    {
        using var chain = new Chain(new { a = Ok(exit: 1), b = Ok() });
        var (exit, output, calls) = chain.Run("-Runs", "a|-Mode full -BudgetUsd 5", "b|-Mode full -BudgetUsd 65");
        Assert.Equal(1, exit);
        Assert.Equal(["a 5"], calls);
        Assert.Contains("ended in error", output);
    }

    [Theory]
    [InlineData(3, "stopped on request")]
    [InlineData(4, "refused the key or the account")]
    public void A_run_stopped_on_request_or_refused_by_the_api_stops_the_chain(int code, string said)
    {
        using var chain = new Chain(new { a = Ok(exit: code, evaluated: 4), b = Ok() });
        var (exit, output, calls) = chain.Run("-Runs", "a|-Mode full -BudgetUsd 5", "b|-Mode full -BudgetUsd 65");
        Assert.Equal(code, exit);
        Assert.Equal(["a 5"], calls);
        Assert.Contains(said, output);
    }

    // A run stopped at its cap is a normal end: the next one starts, with what the runs before it left unspent.
    [Fact]
    public void A_run_at_its_cap_goes_on_and_what_runs_leave_unspent_carries_over()
    {
        using var chain = new Chain(new { a = Ok(cost: 3.5), b = Ok(exit: 2, cost: 66, evaluated: 140), c = Ok(cost: 50) });
        var (exit, _, calls) = chain.Run("-CarryOver", "-Runs", "a|-Mode rehearsal -BudgetUsd 6", "b|-Mode full -Strict -BudgetUsd 65", "c|-Mode full -BudgetUsd 60");
        Assert.Equal(0, exit);
        Assert.Equal(["a 6", "b 67.5", "c 61.5"], calls);
    }

    [Theory]
    [InlineData(8.06, 0, 12, false)]   // under the bar
    [InlineData(9.06, 1, 12, false)]   // a false success right after a NexusWindows ✓
    [InlineData(9.06, 0, 11, false)]   // a task not evaluated
    [InlineData(9.06, 0, 12, true)]
    public void The_paid_runs_start_only_after_a_rehearsal_that_meets_its_bar(double score, int after, int evaluated, bool goesOn)
    {
        using var chain = new Chain(new { r = Ok(score: score, after: after, evaluated: evaluated), strict = Ok() });
        var (exit, output, calls) = chain.Run("-Gate", "r=9", "-Runs", "r|-Mode rehearsal -BudgetUsd 6", "strict|-Mode full -Strict -BudgetUsd 65");
        Assert.Equal(goesOn ? 0 : 5, exit);
        Assert.Equal(goesOn ? ["r 6", "strict 65"] : ["r 6"], calls);
        Assert.Contains(goesOn ? "gate after r met" : "gate after r not met", output);
    }

    // -Stop during a run: that run ends (the agent checks between tasks) and no other run starts. A stop file from before
    // the chain started is a former stop: the next chain is not stopped by it.
    [Fact]
    public void A_stop_during_the_chain_stops_it_and_a_former_stop_does_not()
    {
        using var chain = new Chain(new { a = Ok(touchStop: true), b = Ok() });
        var (exit, output, calls) = chain.Run("-Runs", "a|-Mode full -BudgetUsd 5", "b|-Mode full -BudgetUsd 65");
        Assert.Equal(3, exit);
        Assert.Equal(["a 5"], calls);
        Assert.Contains("stop requested", output);

        using var again = new Chain(new { a = Ok(), b = Ok() });
        Directory.CreateDirectory(again.State);
        var stop = Path.Combine(again.State, "chain.stop");
        File.WriteAllText(stop, "old"); File.SetLastWriteTime(stop, DateTime.Now.AddHours(-1));
        var (exit2, _, calls2) = again.Run("-Runs", "a|-Mode full -BudgetUsd 5", "b|-Mode full -BudgetUsd 65");
        Assert.Equal(0, exit2);
        Assert.Equal(["a 5", "b 65"], calls2);
        // The documented command writes it now; with no chain running it says so.
        Assert.Contains("no chain is running", again.Run("-Stop").Output);
        Assert.True(File.GetLastWriteTime(stop) > DateTime.Now.AddMinutes(-1));
    }

    // A power cut or a reboot leaves the lock behind, and its process number may belong to any later program: the chain
    // resumes. A lock written by a process still running keeps a second chain out.
    [Fact]
    public void A_lock_left_by_a_cut_does_not_block_the_resume()
    {
        using var chain = new Chain(new { a = Ok() });
        Directory.CreateDirectory(chain.State);
        var held = Path.Combine(chain.State, "chain.lock");
        File.WriteAllText(held, $"{Environment.ProcessId}");
        var (exit, output, calls) = chain.Run("-Runs", "a|-Mode full -BudgetUsd 5");
        Assert.NotEqual(0, exit);
        Assert.Contains("already running", output);
        Assert.Empty(calls);
        File.SetLastWriteTime(held, Process.GetCurrentProcess().StartTime.AddHours(-1));   // written before that program started
        (exit, output, calls) = chain.Run("-Runs", "a|-Mode full -BudgetUsd 5");
        Assert.True(exit == 0, output);
        Assert.Equal(["a 5"], calls);
    }

    // The API key's file is private to the PC: the caller names it, the chain hands it to every run (a path with a space
    // stays one argument), and no public script holds a default path.
    [Fact]
    public void The_chain_hands_the_callers_key_file_to_every_run()
    {
        using var chain = new Chain(new { a = Ok(), b = Ok() });
        var key = Path.Combine(chain.Folder, "the key.txt");
        File.WriteAllText(key, "not a key");
        var (exit, output, _) = chain.Run("-KeyFile", key, "-Runs", "a|-Mode full -BudgetUsd 5", "b|-Mode full -BudgetUsd 65");
        Assert.True(exit == 0, output);
        Assert.Equal([$"a|{key}", $"b|{key}"], File.ReadAllLines(Path.Combine(chain.Folder, "keys.log")));
    }

    [Fact]
    public void No_script_of_the_harness_names_a_key_file()
    {
        // Read, never run: without this rule waa.ps1 would start a real run.
        foreach (var script in Directory.GetFiles(Bench, "*.ps1"))
            Assert.DoesNotContain("api-keys", File.ReadAllText(script), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[string]$KeyFile = '',", File.ReadAllText(Path.Combine(Bench, "waa.ps1")));
        Assert.Contains("[Parameter(Mandatory)][string]$KeyFile", File.ReadAllText(Path.Combine(Bench, "run-2027-01-07.ps1")));
    }

    // The agent's side (nexus_claude/run_stop.py) and the summary's (summarize.py): standard library only.
    [Fact]
    public void The_agent_side_of_the_guards_passes_its_unit_tests()
    {
        var info = new ProcessStartInfo(OperatingSystem.IsWindows() ? "python" : "python3") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = Bench };
        foreach (var a in new[] { "-B", "-m", "unittest", "test_run_stop", "test_patch_run" }) info.ArgumentList.Add(a);
        var (code, text) = Execute(info);
        Assert.True(code == 0, text);
    }
}
