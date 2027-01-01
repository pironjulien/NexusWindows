using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

// Elevated windows (13/12/2026). Windows' User Interface Privilege Isolation (UIPI) keeps a process from sending
// messages, input or UI Automation patterns to a window of a higher integrity level: a NexusWindows at medium integrity
// (the normal case) cannot drive regedit, an elevated Task Manager or an administrator MMC console. The engine then
// routes the requests of THAT window, and only of that window, to an elevated copy of itself:
//
//   engine (medium) ── named pipe (this account only) ── NexusWindows.exe --elevated-worker (high, same account)
//         │                                                          ▲
//         └── NexusFree.exe --exec ──► SYSTEM: NexusWindows.exe --elevated-launch ──┘ CreateProcessAsUser(the account's
//                                                                                     own elevated token, its session)
//
// - Started on demand, the first time an elevated window is driven, through NexusFree (the user's elevation without a
//   UAC prompt, installed by the user): no NexusFree, no elevated route, and the step says so. Nothing is installed or
//   changed in Windows: no UIAccess signing, no service, no policy.
// - The worker runs with the account's own elevated token (the linked token of its split admin token, or the token
//   itself when it is already elevated), never SYSTEM, in the user's session and desktop.
// - Trust is checked both ways before the first request: the worker connects only to the pipe of the process id it was
//   started for (GetNamedPipeServerProcessId) whose executable is its own; the engine accepts only the client whose
//   process id the launcher reported, elevated, running its own executable. The pipe's access list is this account.
// - It lives as long as the engine (the pipe's end is its end) and ends after 10 minutes without a request.
// - It runs the same requests as the engine (Program.Execute): the same techniques, guard rails, emergency stop and
//   shared foreground token; the engine keeps the session, the proofs and the presence watch.
static partial class Elevated
{
    internal const int Medium = 0x2000, High = 0x3000, System = 0x4000;
    const int RequestTimeoutMs = 120_000, ConnectTimeoutMs = 20_000, IdleExitMs = 600_000;

    // ---- Integrity levels ----
    [LibraryImport("kernel32.dll", SetLastError = true)] private static partial nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint pid);
    [LibraryImport("kernel32.dll")] private static partial nint GetCurrentProcess();
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);
    [LibraryImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool OpenProcessToken(nint process, uint access, out nint token);
    [LibraryImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool GetTokenInformation(nint token, int infoClass, void* buffer, int length, out int returned);
    [LibraryImport("advapi32.dll")] private static partial nint GetSidSubAuthority(nint sid, uint index);
    [LibraryImport("advapi32.dll")] private static partial nint GetSidSubAuthorityCount(nint sid);
    [LibraryImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ConvertSidToStringSidW(nint sid, out nint text);
    [LibraryImport("kernel32.dll")] private static partial nint LocalFree(nint memory);

    const uint QueryLimited = 0x1000, Synchronize = 0x00100000, TokenQuery = 0x0008;
    const int TokenUser = 1, TokenElevationType = 18, TokenLinkedToken = 19, TokenElevation = 20, TokenIntegrityLevel = 25;

    static unsafe int? TokenIntegrity(nint token)
    {
        var buffer = stackalloc byte[256];
        if (!GetTokenInformation(token, TokenIntegrityLevel, buffer, 256, out _)) return null;
        var sid = *(nint*)buffer;
        var count = Marshal.ReadByte(GetSidSubAuthorityCount(sid));
        return count == 0 ? null : Marshal.ReadInt32(GetSidSubAuthority(sid, (uint)(count - 1)));
    }
    static unsafe string? TokenSid(nint token)
    {
        var buffer = stackalloc byte[512];
        if (!GetTokenInformation(token, TokenUser, buffer, 512, out _)) return null;
        if (!ConvertSidToStringSidW(*(nint*)buffer, out var text)) return null;
        try { return Marshal.PtrToStringUni(text); } finally { LocalFree(text); }
    }
    static T? WithProcessToken<T>(nint process, Func<nint, T?> read)
    {
        if (!OpenProcessToken(process, TokenQuery, out var token)) return default;
        try { return read(token); } finally { CloseHandle(token); }
    }
    // Integrity level of a process (0x2000 medium, 0x3000 high, 0x4000 system), null when it cannot be read (protected).
    internal static int? OfProcess(uint pid)
    {
        if (pid == 0) return null;
        if (pid == (uint)Environment.ProcessId) return Self;
        var process = OpenProcess(QueryLimited, false, pid);
        if (process == 0) return null;
        try { return WithProcessToken(process, TokenIntegrity); } finally { CloseHandle(process); }
    }
    static int? self;
    internal static int Self => self ??= WithProcessToken(GetCurrentProcess(), TokenIntegrity) ?? Medium;
    static string? SidOf(uint pid)
    {
        var process = OpenProcess(QueryLimited, false, pid);
        if (process == 0) return null;
        try { return WithProcessToken(process, TokenSid); } finally { CloseHandle(process); }
    }

    // ---- Routing (engine side) ----
    // Test seam: the integrity of a window's process, and whether the route may start a worker.
    internal static Func<uint, int?> IntegrityOf { get; set; } = OfProcess;
    internal static Func<int> SelfIntegrity { get; set; } = () => Self;

    // The window a request is aimed at runs above this engine: its requests go to the elevated worker. A SYSTEM window
    // (the secure desktop's or a service's) is never driven. Requests without a window (the list of windows) stay here.
    internal static bool Applies(JsonElement request)
    {
        if (!request.TryGetProperty("windowId", out var w) || w.ValueKind != JsonValueKind.Number) return false;
        var window = (nint)w.GetInt64();
        if (window == 0) return false;
        var mine = SelfIntegrity();
        if (mine >= High) return false;
        var level = IntegrityOf(Win32.ProcessOf(window));
        if (level is not { } target || target <= mine) return false;
        if (target >= System) throw new ActionRefusedException("This window belongs to a SYSTEM process: Windows keeps it out of reach of the user's applications (UIPI) and NexusWindows never drives it; nothing was sent");
        return true;
    }

    static readonly object Gate = new();
    static Connection? connection;
    // Test seam: where NexusFree is looked for.
    internal static Func<string> NexusFreePath { get; set; } = () => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nexus", "nexus-free", "NexusFree.exe");

    internal static string NotAvailable(string why) =>
        "This window runs as administrator (elevated): Windows keeps a non-elevated NexusWindows from driving it (UIPI), and the elevated route is not available: " + why +
        ". Nothing was sent. The user can install NexusFree (elevation without a UAC prompt) to let NexusWindows drive elevated windows, or do this step themselves";

    internal static JsonElement Execute(JsonElement request)
    {
        lock (Gate)
        {
            if (connection is { Alive: false }) { connection.Dispose(); connection = null; } // ended by itself after its idle time: nothing was sent to it
            var live = connection ??= Connection.Open();
            try { return live.Call(request); }
            catch (Exception error) when (error is IOException or ObjectDisposedException or TimeoutException)
            {
                live.Dispose(); connection = null;
                Program.InputStarted = true; // the request may have been read and acted on: never a fallback, never a replay
                throw new InvalidOperationException("The elevated NexusWindows helper stopped answering; outcome unknown: " + error.Message);
            }
        }
    }

    // IsConnected alone stays true after the client's exit, until a read or a write fails.
    internal static bool ClientAlive(NamedPipeServerStream pipe) =>
        pipe.IsConnected && PeekNamedPipe(pipe.SafePipeHandle, 0, 0, 0, 0, 0);

    sealed class Connection : IDisposable
    {
        readonly NamedPipeServerStream pipe;
        readonly StreamReader reader;
        readonly StreamWriter writer;
        public uint WorkerPid { get; }
        Connection(NamedPipeServerStream pipe, uint worker)
        {
            this.pipe = pipe; WorkerPid = worker;
            reader = new StreamReader(pipe, new UTF8Encoding(false), false, 65536, leaveOpen: true);
            writer = new StreamWriter(pipe, new UTF8Encoding(false), 65536, leaveOpen: true) { AutoFlush = true, NewLine = "\n" };
        }
        public bool Alive => ClientAlive(pipe);

        public static Connection Open()
        {
            var free = NexusFreePath();
            if (!File.Exists(free)) throw new ActionRefusedException(NotAvailable("NexusFree is not installed (" + free + ")"));
            var engine = Environment.ProcessPath ?? throw new ActionRefusedException(NotAvailable("this engine's path is unknown"));
            var name = "NexusWindows.Elevated." + Guid.NewGuid().ToString("N");
            // This account only (CurrentUserOnly also checks the client's account); one instance, created before the launch.
            var pipe = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly | PipeOptions.FirstPipeInstance);
            try
            {
                if (!ProcessIdToSessionId((uint)Environment.ProcessId, out var session)) throw new ActionRefusedException(NotAvailable("this session cannot be read"));
                var agent = GardeFous.CurrentAgent;
                var command = $"& '{engine.Replace("'", "''")}' --elevated-launch {session} {Environment.ProcessId} {agent} {name}; exit $LASTEXITCODE";
                var waiting = pipe.WaitForConnectionAsync();
                var start = new ProcessStartInfo(free) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = new UTF8Encoding(false) };
                start.ArgumentList.Add("--exec"); start.ArgumentList.Add(command);
                using var launcher = Process.Start(start) ?? throw new ActionRefusedException(NotAvailable("NexusFree did not start"));
                var output = launcher.StandardOutput.ReadToEndAsync(); var errors = launcher.StandardError.ReadToEndAsync();
                if (!launcher.WaitForExit(60_000)) { try { launcher.Kill(); } catch (InvalidOperationException) { } throw new ActionRefusedException(NotAvailable("NexusFree did not answer within 60 s")); }
                var text = output.Result + errors.Result;
                var line = text.Split('\n').Select(l => l.Trim()).LastOrDefault(l => l.StartsWith("{\"elevatedWorker\"", StringComparison.Ordinal));
                if (launcher.ExitCode != 0 || line == null) throw new ActionRefusedException(NotAvailable("the elevated launch failed (exit " + launcher.ExitCode + "): " + Clip(text)));
                var worker = JsonNode.Parse(line)!["elevatedWorker"]!.GetValue<uint>();
                if (!waiting.Wait(ConnectTimeoutMs)) throw new ActionRefusedException(NotAvailable("the elevated helper did not connect"));
                // The client must be the very process the launcher started: elevated, this executable, this account.
                if (!GetNamedPipeClientProcessId(pipe.SafePipeHandle.DangerousGetHandle(), out var client) || client != worker)
                    throw new ActionRefusedException(NotAvailable("an unexpected process connected to the helper's pipe"));
                if (OfProcess(client) is not >= High || !SamePath(Program.ImagePath((int)client), engine) || SidOf(client) != SidOf((uint)Environment.ProcessId))
                    throw new ActionRefusedException(NotAvailable("the helper is not this account's elevated NexusWindows"));
                return new Connection(pipe, client);
            }
            catch { pipe.Dispose(); throw; }
        }

        public JsonElement Call(JsonElement request)
        {
            var id = Guid.NewGuid().ToString("N");
            var envelope = JsonNode.Parse(request.GetRawText())!.AsObject();
            envelope["requestId"] = id;
            // The engine's thread already holds the shared foreground token for this request (physical fallback, an
            // interaction): the helper acts under it instead of waiting for it.
            if (ForegroundToken.HeldByThisThread) envelope["underCallerToken"] = true;
            writer.WriteLine(envelope.ToJsonString());
            var read = reader.ReadLineAsync();
            if (!read.Wait(RequestTimeoutMs)) throw new TimeoutException("no answer within " + RequestTimeoutMs / 1000 + " s");
            var line = read.Result ?? throw new IOException("the helper closed its pipe");
            using var reply = JsonDocument.Parse(line);
            var root = reply.RootElement;
            if (root.GetProperty("requestId").GetString() != id) throw new IOException("answer to another request");
            Program.InputStarted = root.TryGetProperty("inputStarted", out var started) && started.ValueKind == JsonValueKind.True;
            if (root.GetProperty("ok").GetBoolean()) return root.GetProperty("result").Clone();
            throw Rebuild(root.GetProperty("error").GetString() ?? "", root.GetProperty("message").GetString() ?? "");
        }
        public void Dispose() { try { reader.Dispose(); writer.Dispose(); } catch (IOException) { } pipe.Dispose(); }
    }

    // The worker's failure, as the same kind of exception the engine would have raised itself (the session decides
    // fallbacks and marks from the kind and from Program.InputStarted).
    internal static Exception Rebuild(string error, string message) => error switch
    {
        nameof(BackgroundNotApplicableException) => new BackgroundNotApplicableException(message),
        nameof(GuardRailException) => new GuardRailException(message),
        nameof(ActionRefusedException) or nameof(WindowBusyException) => new ActionRefusedException(message),
        nameof(EmergencyStopException) => new EmergencyStopException(message),
        nameof(JulienActiveException) => new JulienActiveException(message),
        nameof(AfterInputException) => new AfterInputException(message, new InvalidOperationException(message)),
        nameof(CaptureUnavailableException) => new CaptureUnavailableException(message),
        nameof(TimeoutException) => new TimeoutException(message),
        _ => new InvalidOperationException(message),
    };

    static string Clip(string text) { text = text.Trim(); return text.Length <= 400 ? text : text[..400] + "…"; }
    static bool SamePath(string? a, string? b) => a != null && b != null && string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ProcessIdToSessionId(uint pid, out uint session);
    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PeekNamedPipe(Microsoft.Win32.SafeHandles.SafePipeHandle pipe, nint buffer, uint size, nint read, nint available, nint left);
    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetNamedPipeClientProcessId(nint pipe, out uint pid);
    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetNamedPipeServerProcessId(nint pipe, out uint pid);

    // ---- Launcher (SYSTEM, through NexusFree): --elevated-launch <session> <engine pid> <agent> <pipe> ----
    [LibraryImport("wtsapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool WTSQueryUserToken(uint session, out nint token);
    [LibraryImport("userenv.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CreateEnvironmentBlock(out nint environment, nint token, [MarshalAs(UnmanagedType.Bool)] bool inherit);
    [LibraryImport("userenv.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyEnvironmentBlock(nint environment);
    [LibraryImport("advapi32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool CreateProcessAsUserW(nint token, string? application, char* commandLine, nint processAttributes, nint threadAttributes,
        [MarshalAs(UnmanagedType.Bool)] bool inherit, uint flags, nint environment, string? directory, StartupInfo* startup, ProcessInformation* information);
    [LibraryImport("advapi32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool LookupPrivilegeValueW(string? system, string name, out long luid);
    [LibraryImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool AdjustTokenPrivileges(nint token, [MarshalAs(UnmanagedType.Bool)] bool disableAll, TokenPrivilege* state, int length, nint previous, nint returned);
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct TokenPrivilege { public int Count; public long Luid; public uint Attributes; }
    [StructLayout(LayoutKind.Sequential)]
    unsafe struct StartupInfo
    {
        public int Size; public char* Reserved, Desktop, Title;
        public uint X, Y, Width, Height, CharsX, CharsY, Fill, Flags; public ushort Show, Reserved2Size; public nint Reserved2, Input, Output, Error;
    }
    [StructLayout(LayoutKind.Sequential)] struct ProcessInformation { public nint Process, Thread; public uint ProcessId, ThreadId; }

    internal static int Launch(string[] args)
    {
        try
        {
            if (!global::System.Security.Principal.WindowsIdentity.GetCurrent().IsSystem) return Fail("--elevated-launch runs only under SYSTEM (through NexusFree)");
            if (!uint.TryParse(args[1], out var session) || !uint.TryParse(args[2], out var parent) || !GardeFous.ValidAgents.Contains(args[3], StringComparer.Ordinal) || !PipeName(args[4]))
                return Fail("invalid arguments");
            var engine = Environment.ProcessPath ?? "";
            // The engine that asked: alive in that session, running this very executable.
            if (!ProcessIdToSessionId(parent, out var parentSession) || parentSession != session) return Fail("the requesting engine is not in session " + session);
            if (!SamePath(Program.ImagePath((int)parent), engine)) return Fail("the requesting process is not this NexusWindows executable");
            if (!WTSQueryUserToken(session, out var user)) return Fail("no user signed in to session " + session + " (error " + Marshal.GetLastWin32Error() + ")");
            nint elevated = 0;
            try
            {
                if (SidOf(parent) is not { } requester || TokenSid(user) != requester) return Fail("the requesting engine does not belong to the session's user");
                elevated = ElevatedTokenOf(user, out var why);
                if (elevated == 0) return Fail(why);
                EnablePrivilege("SeAssignPrimaryTokenPrivilege"); EnablePrivilege("SeIncreaseQuotaPrivilege");
                var pid = Start(elevated, engine, $"\"{engine}\" --elevated-worker {parent} {args[3]} {args[4]}", parent);
                Console.WriteLine(new JsonObject { ["elevatedWorker"] = pid }.ToJsonString());
                return 0;
            }
            finally { if (elevated != 0 && elevated != user) CloseHandle(elevated); CloseHandle(user); }
        }
        catch (Exception error) { return Fail(error.GetType().Name + ": " + error.Message); }

        static int Fail(string why) { Console.WriteLine(new JsonObject { ["elevatedLaunchError"] = why }.ToJsonString()); return 1; }
    }
    static bool PipeName(string name) => name.StartsWith("NexusWindows.Elevated.", StringComparison.Ordinal) && name.Length == 22 + 32 && name[22..].All(Uri.IsHexDigit);

    // The account's own elevated token: the linked full token of a split (UAC) admin token, or the token itself when it
    // is already elevated (UAC off). A standard user, or Administrator Protection's separate admin account, has none.
    static unsafe nint ElevatedTokenOf(nint user, out string why)
    {
        why = "";
        int type;
        if (!GetTokenInformation(user, TokenElevationType, &type, 4, out _)) { why = "the user's token cannot be read"; return 0; }
        if (type == 3)
        {
            nint linked;
            if (!GetTokenInformation(user, TokenLinkedToken, &linked, sizeof(nint), out _) || linked == 0) { why = "the account has no elevated token"; return 0; }
            return linked;
        }
        uint elevation;
        if (GetTokenInformation(user, TokenElevation, &elevation, 4, out _) && elevation != 0) return user;
        why = "the signed-in account is not an administrator (no elevated token to use; Administrator Protection's separate admin account is not used)";
        return 0;
    }
    static unsafe void EnablePrivilege(string name)
    {
        if (!OpenProcessToken(GetCurrentProcess(), 0x0020 | TokenQuery, out var token)) return;
        try
        {
            if (!LookupPrivilegeValueW(null, name, out var luid)) return;
            var state = new TokenPrivilege { Count = 1, Luid = luid, Attributes = 2 };
            AdjustTokenPrivileges(token, false, &state, sizeof(TokenPrivilege), 0, 0);
        }
        finally { CloseHandle(token); }
    }
    // The helper is created as a child of the requesting engine (PROC_THREAD_ATTRIBUTE_PARENT_PROCESS): in its session
    // and its job, so it ends with the AI app that runs the engine. Created from NexusFree's own job (session 0), it was
    // refused: a job holds the processes of one session only (CreateProcessAsUser error 5, measured 13/12/2026).
    static unsafe uint Start(nint token, string engine, string commandLine, uint parentPid)
    {
        if (!CreateEnvironmentBlock(out var environment, token, false)) environment = 0;
        var parent = OpenProcess(0x0080 /* PROCESS_CREATE_PROCESS */ | QueryLimited, false, parentPid);
        if (parent == 0) throw new InvalidOperationException("the requesting engine cannot be opened (error " + Marshal.GetLastWin32Error() + ")");
        nint size = 0;
        InitializeProcThreadAttributeList(0, 1, 0, ref size);
        var list = Marshal.AllocHGlobal(size);
        try
        {
            if (!InitializeProcThreadAttributeList(list, 1, 0, ref size)) throw new InvalidOperationException("attribute list (error " + Marshal.GetLastWin32Error() + ")");
            try
            {
                var parentHandle = parent;
                if (!UpdateProcThreadAttribute(list, 0, 0x00020000 /* PARENT_PROCESS */, &parentHandle, sizeof(nint), 0, 0))
                    throw new InvalidOperationException("parent attribute (error " + Marshal.GetLastWin32Error() + ")");
                fixed (char* desktop = "winsta0\\default")
                {
                    var startup = new StartupInfoEx { Startup = new StartupInfo { Size = sizeof(StartupInfoEx), Desktop = desktop }, Attributes = list };
                    var line = (commandLine + "\0").ToCharArray();
                    ProcessInformation info;
                    const uint UnicodeEnvironment = 0x400, NoWindow = 0x08000000, ExtendedStartup = 0x00080000;
                    fixed (char* text = line)
                    {
                        if (!CreateProcessAsUserW(token, engine, text, 0, 0, false, UnicodeEnvironment | NoWindow | ExtendedStartup, environment, Path.GetDirectoryName(engine), &startup.Startup, &info))
                            throw new InvalidOperationException("CreateProcessAsUser failed (error " + Marshal.GetLastWin32Error() + ")");
                    }
                    CloseHandle(info.Thread); CloseHandle(info.Process);
                    return info.ProcessId;
                }
            }
            finally { DeleteProcThreadAttributeList(list); }
        }
        finally
        {
            Marshal.FreeHGlobal(list);
            CloseHandle(parent);
            if (environment != 0) DestroyEnvironmentBlock(environment);
        }
    }
    [StructLayout(LayoutKind.Sequential)] struct StartupInfoEx { public StartupInfo Startup; public nint Attributes; }
    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool InitializeProcThreadAttributeList(nint list, int count, int flags, ref nint size);
    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool UpdateProcThreadAttribute(nint list, uint flags, nint attribute, void* value, nint size, nint previous, nint returned);
    [LibraryImport("kernel32.dll")] private static partial void DeleteProcThreadAttributeList(nint list);

    // ---- Worker (the account's elevated token): --elevated-worker <engine pid> <agent> <pipe> ----
    internal static int Worker(string[] args)
    {
        if (Self < High) return 3;
        if (!uint.TryParse(args[1], out var parent) || !GardeFous.ValidAgents.Contains(args[2], StringComparer.Ordinal) || !PipeName(args[3])) return 2;
        var engine = Environment.ProcessPath ?? "";
        var process = OpenProcess(Synchronize | QueryLimited, false, parent);
        if (process == 0 || !SamePath(Program.ImagePath((int)parent), engine)) return 4;
        using var pipe = new NamedPipeClientStream(".", args[3], PipeDirection.InOut, PipeOptions.Asynchronous);
        try { pipe.Connect(ConnectTimeoutMs); } catch (TimeoutException) { return 5; }
        // Only the engine it was started for: a pipe of the same name served by anyone else is left at once.
        if (!GetNamedPipeServerProcessId(pipe.SafePipeHandle.DangerousGetHandle(), out var server) || server != parent) return 6;
        GardeFous.CurrentAgent = args[2];
        Environment.SetEnvironmentVariable("NEXUS_AGENT", args[2]);
        GardeFous.EnsureDefaultPolicy();
        EmergencyStop.Watch();
        // The engine's end is this helper's end, whatever the pipe does.
        new Thread(() => { if (WaitForSingleObject(process, uint.MaxValue) != uint.MaxValue) Environment.Exit(0); }) { IsBackground = true }.Start();
        using var reader = new StreamReader(pipe, new UTF8Encoding(false), false, 65536, leaveOpen: true);
        using var writer = new StreamWriter(pipe, new UTF8Encoding(false), 65536, leaveOpen: true) { AutoFlush = true, NewLine = "\n" };
        while (true)
        {
            var next = reader.ReadLineAsync();
            if (!next.Wait(IdleExitMs)) return 0; // 10 minutes without a request
            var line = next.Result;
            if (line == null) return 0;
            writer.WriteLine(Serve(line));
        }
    }
    [LibraryImport("kernel32.dll")] private static partial uint WaitForSingleObject(nint handle, uint ms);

    internal static string Serve(string line)
    {
        string? id = null;
        Program.InputStarted = false;
        try
        {
            if (line.Length > 262144) throw new InvalidOperationException("Request is too large");
            using var json = JsonDocument.Parse(line);
            var request = json.RootElement;
            id = request.TryGetProperty("requestId", out var r) ? r.GetString() : null;
            if (!Guid.TryParse(id, out _)) throw new InvalidOperationException("Request identity is required");
            using var delegated = request.TryGetProperty("underCallerToken", out var held) && held.ValueKind == JsonValueKind.True ? ForegroundToken.Delegate() : null;
            var result = Program.Execute(request);
            return new JsonObject { ["requestId"] = id, ["ok"] = true, ["inputStarted"] = Program.InputStarted, ["result"] = JsonNode.Parse(EngineJson.Serialize(result)) }.ToJsonString();
        }
        catch (Exception error)
        {
            return new JsonObject { ["requestId"] = id, ["ok"] = false, ["inputStarted"] = Program.InputStarted, ["error"] = error.GetType().Name, ["message"] = ComWorker.ErrorText(error) }.ToJsonString();
        }
    }
}
