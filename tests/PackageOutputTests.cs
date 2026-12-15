using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace NexusWindows.Tests;

// 15/12/2026: commun/package.ps1 started from Windows PowerShell 5.1 failed (it needs PowerShell 7), and a reused -Out
// failed at SHA256SUMS.txt (the previous run's checksum file was read while being written over, and the previous run's
// packages would have been listed). The script now runs again under PowerShell 7 by itself, clears its own earlier
// outputs first and lists exactly the files it wrote (commun/package-output.ps1).
public class PackageOutputTests
{
    static readonly string Repository = TestEnvironment.RepositoryRoot;

    static (int Code, string Output) WindowsPowerShell(string workingDirectory, params string[] args)
    {
        var start = new ProcessStartInfo("powershell.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = workingDirectory };
        // Started from a PowerShell 7 (the push barrier), Windows PowerShell would inherit a module path where its own
        // modules do not load.
        start.Environment.Remove("PSModulePath");
        foreach (var a in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass" }.Concat(args)) start.ArgumentList.Add(a);
        using var process = Process.Start(start)!;
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        Assert.True(process.WaitForExit(300000), "Windows PowerShell did not finish");
        return (process.ExitCode, (output + error.Result).Trim());
    }

    static string Sha256(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));

    [Fact]
    public void Started_from_Windows_PowerShell_the_package_build_runs_again_under_PowerShell_7_with_the_same_parameters()
    {
        var parent = Directory.CreateTempSubdirectory("nexus package ").FullName;
        try
        {
            // A reused output folder, named relative to the caller's folder.
            var dist = Directory.CreateDirectory(Path.Combine(parent, "dist")).FullName;
            File.WriteAllText(Path.Combine(dist, "SHA256SUMS.txt"), "stale");
            File.WriteAllText(Path.Combine(dist, "NexusWindows-win-arm64.zip"), "an older package");
            File.WriteAllText(Path.Combine(dist, "nexus-windows-claude.mcpb"), "an older extension");
            File.WriteAllText(Path.Combine(dist, "notes.txt"), "not a package file");
            // An unknown runtime stops the build at its first step, in PowerShell 7: the parameters reached it.
            var (code, output) = WindowsPowerShell(parent, "-File", Path.Combine(Repository, @"commun\package.ps1"),
                "-Version", "0.0.0", "-Out", "dist", "-Runtimes", "win-nexus-none", "-NoMcpb");
            Assert.NotEqual(0, code);
            Assert.Contains("runs again under PowerShell 7", output);
            Assert.Contains("Engine build failed (win-nexus-none)", output);
            Assert.DoesNotContain("utf8NoBOM", output);
            // The previous run's outputs are gone before the build: a failed build never leaves an older package behind.
            Assert.Equal(["notes.txt"], Directory.GetFiles(dist).Select(Path.GetFileName).Order().ToArray());
        }
        finally { Directory.Delete(parent, true); }
    }

    [Fact]
    public void A_reused_output_folder_gets_the_checksums_of_exactly_the_files_written()
    {
        var dist = Directory.CreateTempSubdirectory("nexus package ").FullName;
        try
        {
            File.WriteAllText(Path.Combine(dist, "notes.txt"), "not a package file");
            for (var run = 1; run <= 2; run++)
            {
                File.WriteAllText(Path.Combine(dist, "NexusWindows-win-x64.zip"), $"package of run {run}");
                File.WriteAllText(Path.Combine(dist, "get.ps1"), $"installer of run {run}");
                var script = Path.Combine(Repository, @"commun\package-output.ps1").Replace("'", "''");
                var folder = dist.Replace("'", "''");
                var (code, output) = WindowsPowerShell(dist, "-Command",
                    $"$ErrorActionPreference = 'Stop'; . '{script}'; Write-PackageChecksums -Out '{folder}' -Files @('{folder}\\NexusWindows-win-x64.zip', '{folder}\\get.ps1')");
                Assert.True(code == 0, output);
                var expected = $"{Sha256(Path.Combine(dist, "get.ps1"))}  get.ps1\r\n{Sha256(Path.Combine(dist, "NexusWindows-win-x64.zip"))}  NexusWindows-win-x64.zip\r\n";
                var bytes = File.ReadAllBytes(Path.Combine(dist, "SHA256SUMS.txt"));
                Assert.Equal(expected, Encoding.UTF8.GetString(bytes));
                Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF, "SHA256SUMS.txt has no byte order mark");
            }
            // The script clears its own outputs only.
            var (cleared, log) = WindowsPowerShell(dist, "-Command",
                $"$ErrorActionPreference = 'Stop'; . '{Path.Combine(Repository, @"commun\package-output.ps1").Replace("'", "''")}'; Clear-PackageOutput -Out '{dist.Replace("'", "''")}'");
            Assert.True(cleared == 0, log);
            Assert.Equal(["notes.txt"], Directory.GetFiles(dist).Select(Path.GetFileName).ToArray());
        }
        finally { Directory.Delete(dist, true); }
    }
}
