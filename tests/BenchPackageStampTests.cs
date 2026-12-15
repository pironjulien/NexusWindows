using System.Diagnostics;
using System.IO.Compression;

namespace NexusWindows.Tests;

// 15/12/2026: a package build that failed beside a test run left the previous package in place, and a whole
// WindowsAgentArena verification measured it. commun/package.ps1 stamps each package with the hash of the engine's
// sources (commun/source-stamp.ps1); bench/run.ps1 measures a -NexusZip only if that stamp is the working tree's
// (bench/Test-NexusPackage.ps1). These tests run both scripts on a small tree of their own.
public class BenchPackageStampTests
{
    static readonly string Repository = TestEnvironment.RepositoryRoot;

    static (int Code, string Output) Run(string script, params string[] args)
    {
        var start = new ProcessStartInfo("powershell.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        // Windows PowerShell, as bench/run.ps1 runs: started from a PowerShell 7 (the push barrier), it would inherit a
        // module path where its own Utility module (ConvertTo-Json, Get-FileHash) does not load.
        start.Environment.Remove("PSModulePath");
        foreach (var a in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(Repository, script) }.Concat(args)) start.ArgumentList.Add(a);
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        process.WaitForExit(60000);
        return (process.ExitCode, output.Trim());
    }

    static string Tree()
    {
        var root = Directory.CreateTempSubdirectory("nexus stamp ").FullName;
        Directory.CreateDirectory(Path.Combine(root, @"commun\engine"));
        Directory.CreateDirectory(Path.Combine(root, @"commun\launcher"));
        File.WriteAllText(Path.Combine(root, @"commun\engine\A.cs"), "class A {}\r\n");
        File.WriteAllText(Path.Combine(root, @"commun\launcher\B.cs"), "class B {}\n");
        File.WriteAllText(Path.Combine(root, @"commun\garde-fous.json"), "{}");
        return root;
    }
    static string Hash(string root)
    {
        var (code, output) = Run(@"commun\source-stamp.ps1", "-Root", root);
        Assert.True(code == 0, output);
        return System.Text.Json.JsonElement.Parse(output).GetProperty("sourceHash").GetString()!;
    }
    static string Zip(string root, string? stamp)
    {
        var zip = Path.Combine(root, "package.zip");
        using var archive = ZipFile.Open(zip, ZipArchiveMode.Create);
        archive.CreateEntry("engine/NexusWindows.exe");
        if (stamp != null) using (var writer = new StreamWriter(archive.CreateEntry("source.json").Open())) writer.Write(stamp);
        return zip;
    }

    [Fact]
    public void The_source_stamp_follows_the_engines_sources_and_nothing_else()
    {
        var root = Tree();
        try
        {
            var first = Hash(root);
            // The same sources with other line endings, and build output, hash the same.
            File.WriteAllText(Path.Combine(root, @"commun\engine\A.cs"), "class A {}\n");
            Directory.CreateDirectory(Path.Combine(root, @"commun\engine\bin"));
            File.WriteAllText(Path.Combine(root, @"commun\engine\bin\out.dll"), "binary");
            File.WriteAllText(Path.Combine(root, "README.md"), "not a source of the engine");
            Assert.Equal(first, Hash(root));
            // A change to a source does not.
            File.WriteAllText(Path.Combine(root, @"commun\launcher\B.cs"), "class B { int x; }\n");
            Assert.NotEqual(first, Hash(root));
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public void The_bench_measures_only_a_package_built_from_the_working_tree()
    {
        var root = Tree();
        try
        {
            var (_, stamp) = Run(@"commun\source-stamp.ps1", "-Root", root);
            var zip = Zip(root, stamp);
            var (code, output) = Run(@"bench\Test-NexusPackage.ps1", "-Zip", zip, "-Root", root);
            Assert.True(code == 0, output);
            Assert.Contains("\"otherSource\":false", output, StringComparison.Ordinal);
            // The engine's sources changed since the package was built: refused.
            File.WriteAllText(Path.Combine(root, @"commun\engine\A.cs"), "class A { int changed; }\n");
            (code, output) = Run(@"bench\Test-NexusPackage.ps1", "-Zip", zip, "-Root", root);
            Assert.NotEqual(0, code);
            Assert.Contains("other engine sources", output, StringComparison.Ordinal);
            // A package without a stamp (an older release): refused, unless measured on purpose.
            File.Delete(zip);
            zip = Zip(root, null);
            (code, output) = Run(@"bench\Test-NexusPackage.ps1", "-Zip", zip, "-Root", root);
            Assert.NotEqual(0, code);
            Assert.Contains("no source stamp", output, StringComparison.Ordinal);
            (code, output) = Run(@"bench\Test-NexusPackage.ps1", "-Zip", zip, "-Root", root, "-AllowOtherSource");
            Assert.True(code == 0, output);
            Assert.Contains("\"otherSource\":true", output, StringComparison.Ordinal);
        }
        finally { Directory.Delete(root, true); }
    }
}
