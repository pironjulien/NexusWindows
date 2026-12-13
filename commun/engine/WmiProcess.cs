using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

// Windows' process service: Win32_Process.Create through WMI's own COM interfaces (IWbemLocator, IWbemServices,
// IWbemClassObject), called by their vtables so that the engine stays trimmable and Native AOT compatible
// (System.Management is neither). The program is born under the WMI provider host, with the caller's token, in the
// caller's session, on the interactive desktop: out of the jobs and of the package container of the AI app that
// started the engine (Claude Desktop and Codex are packaged apps that keep their whole process tree, even through
// CREATE_BREAKAWAY_FROM_JOB). It is created suspended and checked before it runs: the expected program, in no job,
// in the user's session, under the user's own account and not elevated; otherwise it is ended unstarted.
static unsafe partial class WmiProcess
{
    internal sealed class NotStartedException(string message) : Exception(message);

    internal static SafeProcessHandle Start(string program, string commandLine, string? directory, int show, Action started)
    {
        // COM on a thread of its own, in the multithreaded apartment: the caller's apartment and COM state stay untouched.
        SafeProcessHandle? created = null; ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try { created = Create(program, commandLine, directory, show, started); }
            catch (Exception error) { failure = ExceptionDispatchInfo.Capture(error); }
        }) { IsBackground = true, Name = "WMI process creation" };
        thread.SetApartmentState(ApartmentState.MTA);
        thread.Start();
        thread.Join();
        failure?.Throw();
        return created!;
    }

    static readonly Guid LocatorClass = new("4590F811-1D3A-11D0-891F-00AA004B2E24");
    static readonly Guid LocatorInterface = new("DC12A687-737F-11CF-884D-00AA004B2E24");
    const ushort VtI4 = 3, VtBstr = 8, VtUnknown = 13, VtUi4 = 19;

    static SafeProcessHandle Create(string program, string commandLine, string? directory, int show, Action started)
    {
        var apartment = CoInitializeEx(0, 0 /* COINIT_MULTITHREADED */);
        if (apartment < 0) throw new NotStartedException($"COM is unavailable on this thread (0x{apartment:X8}).");
        nint locator = 0, services = 0, processClass = 0, signature = 0, results = 0, parameters = 0, startupClass = 0, startup = 0, output = 0;
        try
        {
            Hr(CoCreateInstance(in LocatorClass, 0, 1 /* CLSCTX_INPROC_SERVER */, in LocatorInterface, out locator), "its locator could not be created");
            using (var space = new Bstr(@"ROOT\CIMV2"))
                // IWbemLocator::ConnectServer, bounded by WBEM_FLAG_CONNECT_USE_MAX_WAIT.
                Hr(((delegate* unmanaged[Stdcall]<nint, nint, nint, nint, nint, int, nint, nint, nint*, int>)Table(locator)[3])(locator, space.Value, 0, 0, 0, 0x80, 0, 0, &services), "the service is unreachable");
            // Win32_Process.Create impersonates its caller: the program gets the caller's own token.
            Hr(CoSetProxyBlanket(services, 10 /* RPC_C_AUTHN_WINNT */, 0 /* RPC_C_AUTHZ_NONE */, 0, 3 /* RPC_C_AUTHN_LEVEL_CALL */, 3 /* RPC_C_IMP_LEVEL_IMPERSONATE */, 0, 0 /* EOAC_NONE */), "its security could not be set");
            processClass = Class(services, "Win32_Process");
            fixed (char* name = "Create")
                Hr(((delegate* unmanaged[Stdcall]<nint, char*, int, nint*, nint*, int>)Table(processClass)[19])(processClass, name, 0, &signature, &results), "Win32_Process.Create is unavailable");
            parameters = Spawn(signature);
            startupClass = Class(services, "Win32_ProcessStartup");
            startup = Spawn(startupClass);
            // As the direct route: suspended (checked before it runs), its own console for a console program, Windows'
            // default error mode. ShowWindow as an application the user starts: no window is added or hidden.
            PutInteger(startup, "ShowWindow", show);
            PutInteger(startup, "CreateFlags", 0x4 /* CREATE_SUSPENDED */ | 0x10 /* CREATE_NEW_CONSOLE */ | 0x04000000 /* CREATE_DEFAULT_ERROR_MODE */);
            PutText(parameters, "CommandLine", commandLine);
            if (directory is { Length: > 0 }) PutText(parameters, "CurrentDirectory", directory);
            var value = new ShellDispatch.Variant { Type = VtUnknown, Value = startup };
            fixed (char* name = "ProcessStartupInformation")
                Hr(((delegate* unmanaged[Stdcall]<nint, char*, int, ShellDispatch.Variant*, int, int>)Table(parameters)[5])(parameters, name, 0, &value, 0), "its startup information was refused");
            using (var path = new Bstr("Win32_Process")) using (var method = new Bstr("Create"))
                // IWbemServices::ExecMethod
                Hr(((delegate* unmanaged[Stdcall]<nint, nint, nint, int, nint, nint, nint*, nint, int>)Table(services)[24])(services, path.Value, method.Value, 0, 0, parameters, &output, 0), "the creation failed");
            var code = Integer(output, "ReturnValue");
            if (code != 0)
                throw new NotStartedException(code switch
                {
                    2 => "access denied (2).",
                    3 => "insufficient privilege (3).",
                    9 => "path not found (9).",
                    21 => "invalid parameter (21).",
                    _ => $"failure {code}.",
                });
            var pid = (uint)Integer(output, "ProcessId");
            return Checked(services, pid, program, started);
        }
        finally
        {
            Release(output); Release(startup); Release(startupClass); Release(parameters); Release(results); Release(signature);
            Release(processClass); Release(services); Release(locator);
            CoUninitialize();
        }
    }

    // The created process, still suspended, is checked before it runs a single instruction, then resumed.
    static SafeProcessHandle Checked(nint services, uint pid, string program, Action started)
    {
        var handle = new SafeProcessHandle(OpenProcess(0x1000 /* QUERY_LIMITED_INFORMATION */ | 0x0800 /* SUSPEND_RESUME */ | 0x0001 /* TERMINATE */ | 0x00100000 /* SYNCHRONIZE */, false, pid), true);
        if (handle.IsInvalid)
        {
            var error = Marshal.GetLastPInvokeError();
            handle.Dispose();
            Terminate(services, pid);
            throw new NotStartedException($"its process could not be opened to check it (error {error}) and was ended before it ran.");
        }
        try
        {
            if (Refusal(handle, pid, program) is { } reason)
            {
                TerminateProcess(handle, 1);
                throw new NotStartedException(reason + "; it was ended before it ran.");
            }
            started();
            var status = NtResumeProcess(handle);
            if (status < 0)
            {
                TerminateProcess(handle, 1);
                throw new System.ComponentModel.Win32Exception((int)RtlNtStatusToDosError(status));
            }
            return handle;
        }
        catch { handle.Dispose(); throw; }
    }

    // Why the created process is not the program the user asked for, as the user would have started it; null when it is.
    internal static string? Refusal(SafeProcessHandle process, uint pid, string program)
    {
        var image = stackalloc char[32768]; var size = 32768u;
        if (!QueryFullProcessImageNameW(process, 0, image, ref size)) return "its program could not be read";
        var path = new string(image, 0, (int)size);
        if (!string.Equals(UserApplication.RealPath(path), UserApplication.RealPath(program), StringComparison.OrdinalIgnoreCase)) return "it runs " + path + ", not " + program;
        if (!IsProcessInJob(process, 0, out var inJob) || inJob) return "it is still held by a job";
        if (!ProcessIdToSessionId(pid, out var session) || !ProcessIdToSessionId((uint)Environment.ProcessId, out var mine) || session != mine) return "it was created in another Windows session";
        if (!OpenProcessToken(process.DangerousGetHandle(), 0x0008 /* TOKEN_QUERY */, out var token)) return "its account could not be read";
        try
        {
            if (!OpenProcessToken(-1 /* the current process */, 0x0008, out var own)) return "the engine's account could not be read";
            try
            {
                if (!SameUser(token, own)) return "it runs under another account than the user's";
                uint elevated = 0;
                if (!GetTokenInformation(token, 20 /* TokenElevation */, &elevated, sizeof(uint), out _) || elevated != 0) return "it would run as administrator";
            }
            finally { CloseHandle(own); }
        }
        finally { CloseHandle(token); }
        return null;
    }

    static bool SameUser(nint first, nint second)
    {
        var a = stackalloc byte[256]; var b = stackalloc byte[256];
        // TOKEN_USER starts with the SID's address.
        return GetTokenInformation(first, 1 /* TokenUser */, a, 256, out _) && GetTokenInformation(second, 1, b, 256, out _) && EqualSid(*(nint*)a, *(nint*)b);
    }

    // A process created but not opened is ended through the same service, by its id.
    static void Terminate(nint services, uint pid)
    {
        nint output = 0;
        using var path = new Bstr($"Win32_Process.Handle=\"{pid}\"");
        using var method = new Bstr("Terminate");
        ((delegate* unmanaged[Stdcall]<nint, nint, nint, int, nint, nint, nint*, nint, int>)Table(services)[24])(services, path.Value, method.Value, 0, 0, 0, &output, 0);
        Release(output);
    }

    static nint Class(nint services, string name)
    {
        nint found = 0;
        using var path = new Bstr(name);
        // IWbemServices::GetObject
        Hr(((delegate* unmanaged[Stdcall]<nint, nint, int, nint, nint*, nint, int>)Table(services)[6])(services, path.Value, 0, 0, &found, 0), name + " is unavailable");
        return found;
    }
    static nint Spawn(nint type)
    {
        nint instance = 0;
        // IWbemClassObject::SpawnInstance
        Hr(((delegate* unmanaged[Stdcall]<nint, int, nint*, int>)Table(type)[15])(type, 0, &instance), "an instance could not be made");
        return instance;
    }
    static void PutInteger(nint instance, string name, int number)
    {
        var value = new ShellDispatch.Variant { Type = VtI4, Value = number };
        fixed (char* text = name)
            Hr(((delegate* unmanaged[Stdcall]<nint, char*, int, ShellDispatch.Variant*, int, int>)Table(instance)[5])(instance, text, 0, &value, 0), name + " was refused");
    }
    static void PutText(nint instance, string name, string content)
    {
        using var text = new Bstr(content);
        var value = new ShellDispatch.Variant { Type = VtBstr, Value = text.Value };
        fixed (char* label = name)
            Hr(((delegate* unmanaged[Stdcall]<nint, char*, int, ShellDispatch.Variant*, int, int>)Table(instance)[5])(instance, label, 0, &value, 0), name + " was refused");
    }
    static int Integer(nint instance, string name)
    {
        var value = default(ShellDispatch.Variant);
        fixed (char* text = name)
            Hr(((delegate* unmanaged[Stdcall]<nint, char*, int, ShellDispatch.Variant*, int*, int*, int>)Table(instance)[4])(instance, text, 0, &value, null, null), name + " could not be read");
        try { return value.Type is VtI4 or VtUi4 ? unchecked((int)(long)value.Value) : throw new NotStartedException(name + " has an unexpected type."); }
        finally { _ = VariantClear(&value); }
    }

    static void Hr(int result, string what) { if (result < 0) throw new NotStartedException($"{what} (0x{result:X8})."); }
    static nint* Table(nint value) => *(nint**)value;
    static void Release(nint value) { if (value != 0) Marshal.Release(value); }

    readonly struct Bstr(string text) : IDisposable
    {
        public readonly nint Value = SysAllocString(text);
        public void Dispose() => SysFreeString(Value);
    }

    [LibraryImport("ole32.dll")] private static partial int CoInitializeEx(nint reserved, uint model);
    [LibraryImport("ole32.dll")] private static partial void CoUninitialize();
    [LibraryImport("ole32.dll")] private static partial int CoCreateInstance(in Guid clsid, nint outer, uint context, in Guid iid, out nint instance);
    [LibraryImport("ole32.dll")] private static partial int CoSetProxyBlanket(nint proxy, uint authentication, uint authorization, nint principal, uint level, uint impersonation, nint identity, uint capabilities);
    [LibraryImport("oleaut32.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial nint SysAllocString(string text);
    [LibraryImport("oleaut32.dll")] private static partial void SysFreeString(nint text);
    [LibraryImport("oleaut32.dll")] private static partial int VariantClear(ShellDispatch.Variant* value);
    [LibraryImport("kernel32.dll", SetLastError = true)] private static partial nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint pid);
    [LibraryImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool QueryFullProcessImageNameW(SafeProcessHandle process, uint flags, char* name, ref uint size);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsProcessInJob(SafeProcessHandle process, nint job, [MarshalAs(UnmanagedType.Bool)] out bool result);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ProcessIdToSessionId(uint pid, out uint session);
    [LibraryImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool OpenProcessToken(nint process, uint access, out nint token);
    [LibraryImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetTokenInformation(nint token, int kind, void* information, uint length, out uint needed);
    [LibraryImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EqualSid(nint first, nint second);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool TerminateProcess(SafeProcessHandle process, uint exitCode);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);
    [LibraryImport("ntdll.dll")] private static partial int NtResumeProcess(SafeProcessHandle process);
    [LibraryImport("ntdll.dll")] private static partial uint RtlNtStatusToDosError(int status);
}
