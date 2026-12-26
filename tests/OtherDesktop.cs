// Runs one test method of this test host in a child process on a desktop made with CreateDesktop: never the input desktop,
// so its windows show nowhere, and neither the user's mouse and keyboard nor his foreground can be touched from there.
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

static unsafe partial class OtherDesktop
{
    /// <summary>The report the method wrote. <paramref name="variable"/> gives it the path to write to (WriteReport), and
    /// tells it that it runs here; <paramref name="processName"/> runs the test host under another executable name.</summary>
    public static JsonNode Run(Type test, string method, string variable, string? processName = null)
    {
        var host = Path.ChangeExtension(test.Assembly.Location, ".exe");
        Assert.SkipUnless(File.Exists(host), "No test host executable to run on the other desktop.");
        var executable = host;
        if (processName is not null)
        {
            executable = Path.Combine(Path.GetDirectoryName(host)!, processName + ".exe"); // beside the assembly it starts
            File.Copy(host, executable, true);
        }
        var report = Path.Combine(TestEnvironment.SharedHome, "other-desktop-" + Guid.NewGuid().ToString("N") + ".json");
        var name = "NexusWindowsTest-" + Guid.NewGuid().ToString("N")[..8];
        var desktop = CreateDesktopW(name, 0, 0, 0, 0x10000000 /* GENERIC_ALL */, 0);
        Assert.True(desktop != 0, "CreateDesktop failed: " + Marshal.GetLastPInvokeError());
        try
        {
            var command = ("\"" + executable + "\" -method \"" + test.FullName + "." + method + "\"\0").ToCharArray();
            Environment.SetEnvironmentVariable(variable, report); // inherited by the child
            ChildProcess child;
            bool created;
            try
            {
                fixed (char* text = command) fixed (char* station = "WinSta0\\" + name)
                {
                    var startup = new ChildStartup { Size = (uint)sizeof(ChildStartup), Desktop = (nint)station };
                    created = CreateProcessW(executable, text, 0, 0, false, 0x08000000 /* NO_WINDOW */, null, Path.GetDirectoryName(host), &startup, &child);
                }
            }
            finally { Environment.SetEnvironmentVariable(variable, null); }
            Assert.True(created, "The test host could not start on the other desktop: " + Marshal.GetLastPInvokeError());
            using var process = System.Diagnostics.Process.GetProcessById((int)child.ProcessId);
            CloseHandle(child.Thread);
            try { Assert.True(process.WaitForExit(90_000), "The child on the other desktop did not end."); }
            finally { if (!process.HasExited) { process.Kill(true); process.WaitForExit(5000); } CloseHandle(child.Process); }
            Assert.True(File.Exists(report), "The child wrote no report.");
            return JsonNode.Parse(File.ReadAllText(report))!;
        }
        finally
        {
            CloseDesktop(desktop);
            if (processName is not null) try { File.Delete(executable); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    public static void WriteReport(string report, JsonNode content)
    {
        File.WriteAllText(report + ".tmp", content.ToJsonString());
        File.Move(report + ".tmp", report);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct ChildStartup
    {
        public uint Size; public nint Reserved, Desktop, Title;
        public uint X, Y, XSize, YSize, XCountChars, YCountChars, FillAttribute, Flags;
        public ushort ShowWindow, Reserved2Size; public nint Reserved2, StdInput, StdOutput, StdError;
    }
    [StructLayout(LayoutKind.Sequential)] struct ChildProcess { public nint Process, Thread; public uint ProcessId, ThreadId; }
    [LibraryImport("kernel32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CreateProcessW(string application, char* commandLine, nint processAttributes, nint threadAttributes,
        [MarshalAs(UnmanagedType.Bool)] bool inheritHandles, uint flags, char* environment, string? directory, ChildStartup* startup, ChildProcess* information);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);
    [LibraryImport("user32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateDesktopW(string name, nint device, nint mode, uint flags, uint access, nint attributes);
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseDesktop(nint desktop);
}
