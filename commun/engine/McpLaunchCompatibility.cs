using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

// The launch surface of the three profiles (Claude's historical one), backed only by the native engine. Each profile
// keeps its own block list, journal and DevTools profiles. User applications are dispatched by the interactive shell, never inherited from the MCP job.
static partial class McpServer
{
    internal sealed record ClaudeStartApp(string Name, string Id, string? Target = null, string Arguments = "");
    internal sealed record ClaudeLaunchPlan(string Kind, string Target, string Arguments, string? Executable,
        string? AppId, string Name, bool Devtools, bool Restart, string[] Notes);
    static readonly string[] ClaudeBrowserNames = ["msedge.exe", "chrome.exe", "brave.exe", "vivaldi.exe", "opera.exe", "chromium.exe"];
    static readonly HashSet<string> ClaudeControlSwitches = new(StringComparer.OrdinalIgnoreCase)
    { "load-extension", "remote-debugging-port", "remote-debugging-pipe", "remote-debugging-address", "remote-allow-origins", "disable-web-security", "inspect", "inspect-brk", "inspect-port", "cef-enable-debugging", "devtools-port" };
    static readonly object ClaudeAppsLock = new();
    internal static List<ClaudeStartApp>? claudeApps;
    static DateTimeOffset claudeAppsAt;
    internal static readonly ConditionalWeakTable<SessionState, ClaudeLaunchLeases> ClaudeOwnedLaunches = new();
    internal sealed class ClaudeLaunchLeases { public readonly object Sync = new(); public readonly List<ClaudeDevtoolsLease> Items = []; }

    [LibraryImport("shlwapi.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial int AssocQueryStringW(uint flags, uint kind, string association, string? extra, [Out] char[]? output, ref uint length);
    [LibraryImport("shell32.dll")] private static partial int SHGetKnownFolderPath(in Guid folder, uint flags, nint token, out nint path);
    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial int SHCreateItemFromParsingName(string path, nint context, in Guid iid, out nint item);
    [LibraryImport("shell32.dll")] private static partial int SHCreateShellItemArrayFromShellItem(nint item, in Guid iid, out nint array);
    [LibraryImport("ntdll.dll")] private static partial int NtQueryInformationProcess(nint process, int infoClass, nint buffer, int length, out int returned);

    // IApplicationActivationManager, source-generated COM interop (no runtime callable wrapper, trimming and AOT safe).
    [GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16), Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D")]
    internal partial interface IClaudeActivationManager
    {
        [PreserveSig] int ActivateApplication(string id, string? args, uint options, out uint pid);
        [PreserveSig] int ActivateForFile(string id, nint items, string verb, out uint pid);
        [PreserveSig] int ActivateForProtocol(string id, nint items, out uint pid);
    }
    [LibraryImport("ole32.dll")] private static partial int CoCreateInstance(in Guid clsid, nint outer, uint context, in Guid iid, out nint instance);
    static string ClaudeExpandPath(string text)
    {
        text = Environment.ExpandEnvironmentVariables(text.Trim());
        if (text == "~") return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (text.StartsWith("~\\", StringComparison.Ordinal) || text.StartsWith("~/", StringComparison.Ordinal)) return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), text[2..]);
        return text;
    }
    static string ClaudeKnownFolderPath(string id)
    {
        var match = Regex.Match(id, @"^\{([0-9a-fA-F-]{36})\}[\\/](.+)$");
        if (!match.Success || !Guid.TryParse(match.Groups[1].Value, out var folder)) return id;
        if (SHGetKnownFolderPath(in folder, 0, 0, out var value) < 0) return id;
        try { return Path.Combine(Marshal.PtrToStringUni(value)!, match.Groups[2].Value); }
        finally { Marshal.FreeCoTaskMem(value); }
    }
    static string? ClaudeAssociation(string target, uint kind, bool protocol = false)
    {
        uint length = 0;
        var flags = protocol ? 0x1000u /* ASSOCF_IS_PROTOCOL */ : 0u;
        AssocQueryStringW(flags, kind, target, "open", null, ref length);
        if (length == 0 || length > 32768) return null;
        var buffer = new char[length];
        return AssocQueryStringW(flags, kind, target, "open", buffer, ref length) >= 0 ? Win32.Terminated(buffer) : null;
    }
    // A file type Windows can open: a command, a packaged application or a COM handler for its default verb.
    // ASSOCF_INIT_IGNOREUNKNOWN: an unknown type fails instead of answering with the "choose an application" window.
    internal static bool ClaudeHasHandler(string extension)
    {
        foreach (var kind in new uint[] { 1 /* COMMAND */, 21 /* APPID */, 18 /* DELEGATEEXECUTE */ })
        {
            uint length = 0;
            if (AssocQueryStringW(0x400, kind, extension, null, null, ref length) is 0 or 1 && length > 1) return true;
        }
        return false;
    }
    internal static List<ClaudeStartApp> ClaudeStartApps() => ClaudeStartApps(out _);
    // cached: the list was read by an earlier call; an application installed since is missing from it.
    static List<ClaudeStartApp> ClaudeStartApps(out bool cached, bool reread = false)
    {
        lock (ClaudeAppsLock)
        {
            cached = !reread && claudeApps != null && DateTimeOffset.UtcNow - claudeAppsAt < TimeSpan.FromMinutes(10);
            if (!cached) { claudeApps = ReadStartMenu(); claudeAppsAt = DateTimeOffset.UtcNow; }
            return claudeApps!;
        }
    }
    internal static Func<List<ClaudeStartApp>> ReadStartMenu = ReadAppsFolder; // replaced in the tests
    static List<ClaudeStartApp> ReadAppsFolder()
    {
        ShellDispatch? shell = null, folder = null, items = null;
        var rows = new List<ClaudeStartApp>();
        try
        {
            shell = ShellDispatch.CreateShellApplication();
            folder = shell.CallObject("NameSpace", "shell:AppsFolder");
            if (folder == null) throw new InvalidOperationException("Windows AppsFolder unavailable");
            items = folder.CallObject("Items") ?? throw new InvalidOperationException("Windows AppsFolder has no items");
            var count = Convert.ToInt32(items.Get("Count"), System.Globalization.CultureInfo.InvariantCulture);
            for (var i = 0; i < count; i++)
            {
                ShellDispatch? item = null;
                try
                {
                    item = items.CallObject("Item", i);
                    if (item == null) continue;
                    var name = (string?)item.Get("Name");
                    var id = (string?)item.Get("Path");
                    try { var explicitId = item.Call("ExtendedProperty", "System.AppUserModel.ID") as string; if (!string.IsNullOrEmpty(explicitId)) id = explicitId; } catch (COMException) { }
                    string? target = null; var args = "";
                    try { target = item.Call("ExtendedProperty", "System.Link.TargetParsingPath") as string; args = item.Call("ExtendedProperty", "System.Link.Arguments") as string ?? ""; } catch (COMException) { }
                    if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(id)) rows.Add(new(name, id, target, args));
                }
                catch (Exception error) when (error is COMException or InvalidCastException) { }
                finally { item?.Dispose(); }
            }
            return rows;
        }
        catch (Exception error) when (error is COMException or InvalidCastException)
        { throw new ActionRefusedException("Start menu unreadable; give the executable's absolute path. Nothing was launched: " + error.GetType().Name); }
        finally { items?.Dispose(); folder?.Dispose(); shell?.Dispose(); }
    }
    static bool ClaudeNamed(ClaudeStartApp app, string wanted) => app.Name.Equals(wanted, StringComparison.OrdinalIgnoreCase) || app.Id.Equals(wanted, StringComparison.OrdinalIgnoreCase);
    static ClaudeStartApp? ClaudePickApp(string wanted, IEnumerable<ClaudeStartApp> apps)
    {
        var rows = apps.ToList();
        var exact = rows.Where(a => ClaudeNamed(a, wanted)).ToList();
        if (exact.Count > 1) throw new ActionRefusedException("Several Start menu applications have this exact name; give their AppID or executable path");
        if (exact.Count == 1) return exact[0];
        var matches = rows.Where(a => a.Name.Contains(wanted, StringComparison.OrdinalIgnoreCase)).OrderBy(a => a.Name.Length).ToList();
        if (matches.Count == 0) return null;
        // The former server picked the shortest matching display name. Equal candidates remain ambiguous.
        if (matches.Count > 1 && matches[0].Name.Length == matches[1].Name.Length) throw new ActionRefusedException("Ambiguous Start menu name; give its exact name or AppID");
        return matches[0];
    }
    internal static bool ClaudeBrowser(string exe)
    {
        if (ClaudeBrowserNames.Contains(Path.GetFileName(exe), StringComparer.OrdinalIgnoreCase)) return true;
        var folder = Path.GetDirectoryName(exe);
        for (var i = 0; i < 3 && folder != null; i++, folder = Path.GetDirectoryName(folder))
            if (ClaudeBrowserNames.Concat(new[] { "msedge.dll", "chrome.dll" }).Any(name => File.Exists(Path.Combine(folder, name)))) return true;
        return false;
    }
    static bool ClaudeChromium(string exe) => ClaudeBrowser(exe) || Path.GetFileName(exe).Equals("electron.exe", StringComparison.OrdinalIgnoreCase) || Program.IsChromiumFamily(exe);
    static string? ClaudeSwitchKey(string token)
    {
        var prefix = token.StartsWith("--", StringComparison.Ordinal) ? 2 : token.StartsWith('-') || token.StartsWith('/') ? 1 : 0;
        return prefix > 0 && token.Length > prefix ? token[prefix..].Split('=')[0].ToLowerInvariant() : null;
    }
    static void ClaudeCheckExecutable(string exe, string arguments, bool devtools)
    {
        if (GardeFous.BlockReason(Path.GetFileName(exe), "", GardeFous.CurrentAgent) is { } blocked) throw new GuardRailException(blocked);
        var browser = ClaudeBrowser(exe); var chromium = ClaudeChromium(exe);
        if (devtools && browser && !ClaudeBrowserNames.Contains(Path.GetFileName(exe), StringComparer.OrdinalIgnoreCase))
            throw new ActionRefusedException("DevTools needs the browser's main executable; a browser proxy would open the user's profile");
        if (devtools && !chromium) throw new ActionRefusedException("devtools=true requires a verified Chromium or Electron executable");
        if ((chromium || devtools) && arguments.Contains("single-argument", StringComparison.OrdinalIgnoreCase)) throw new ActionRefusedException("single-argument would neutralize the tool's own profile/control switches");
        foreach (var token in Program.SplitArgs(arguments).Select(t => t.Trim()))
        {
            if ((chromium || devtools) && token == "--") throw new ActionRefusedException("-- would neutralize the tool's own profile/control switches");
            var key = ClaudeSwitchKey(token);
            if (key != null && ClaudeControlSwitches.Contains(key)) throw new ActionRefusedException("Launch switch opens a control channel; use devtools=true explicitly");
            if (key is "user-data-dir" or "profile-directory" && (browser || devtools)) throw new ActionRefusedException("A browser profile is never supplied by the model; devtools=true creates a new profile");
        }
    }
    static void ClaudeCheckAppId(string id, string name, string args, bool devtools)
    {
        if (devtools) throw new ActionRefusedException("devtools=true needs the full Chromium/Electron executable path, not an opaque Start menu shortcut");
        foreach (var label in new[] { name, id.Split('!')[0].Split('_')[0], id.Split('!')[0].Split('_')[0].Split('.').Last() })
            if (GardeFous.BlockReason(label, "", GardeFous.CurrentAgent) is { } blocked) throw new GuardRailException(blocked);
        if (args.Contains("single-argument", StringComparison.OrdinalIgnoreCase) || Program.SplitArgs(args).Any(t => t.Trim() == "--")) throw new ActionRefusedException("Opaque Start menu arguments may not neutralize the control/profile guards");
        foreach (var token in Program.SplitArgs(args).Select(t => t.Trim()))
            if (ClaudeSwitchKey(token) is { } key && (ClaudeControlSwitches.Contains(key) || key is "user-data-dir" or "profile-directory")) throw new ActionRefusedException("Opaque Start menu arguments may not select a browser profile or control channel");
    }
    static bool ClaudePe(string path)
    {
        try
        {
            using var file = File.OpenRead(path); var header = new byte[4096]; var count = file.Read(header);
            if (count < 0x40 || header[0] != 'M' || header[1] != 'Z') return false;
            var offset = BitConverter.ToInt32(header, 0x3c);
            return offset >= 0 && offset <= count - 0x5e && header[offset] == 'P' && header[offset + 1] == 'E' && header[offset + 2] == 0 && header[offset + 3] == 0;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
    const string AppsFolder = @"shell:AppsFolder\";
    internal static ClaudeLaunchPlan PlanClaudeLaunch(string raw, string args, bool devtools, bool restart, IReadOnlyList<ClaudeStartApp>? catalogue = null)
    {
        raw = ClaudeExpandPath(raw); args = args.Trim();
        if (raw.Length == 0) throw new ActionRefusedException("Nothing to launch");
        if (raw.StartsWith('"') && raw.EndsWith('"') && (File.Exists(raw[1..^1]) || Directory.Exists(raw[1..^1]))) raw = raw[1..^1];
        // Explorer's address of a Start menu application is that application, with its checks, not a link.
        if (raw.Length > AppsFolder.Length && raw.StartsWith(AppsFolder, StringComparison.OrdinalIgnoreCase)) raw = raw[AppsFolder.Length..];
        var scheme = Regex.Match(raw, @"^([a-z][a-z0-9+.-]+):", RegexOptions.IgnoreCase);
        if (scheme.Success && !File.Exists(raw) && !Directory.Exists(raw))
        {
            if (args.Length > 0 || devtools || restart) throw new ActionRefusedException("Opening an address takes no args, devtools or restart");
            if (scheme.Groups[1].Value.Equals("steam", StringComparison.OrdinalIgnoreCase) && Steam.ArgsProblem(raw) is { } closing) throw new ActionRefusedException(closing);
            return new("uri", raw, "", null, null, scheme.Groups[1].Value.ToLowerInvariant(), false, false, []);
        }
        if ((Directory.Exists(raw) || File.Exists(raw)) && !raw.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && !ClaudePe(raw))
        {
            if (args.Length > 0 || devtools || restart) throw new ActionRefusedException("Opening a document or folder takes no args, devtools or restart");
            return new(Directory.Exists(raw) ? "folder" : "document", Path.GetFullPath(raw), "", null, null, Path.GetFileName(raw), false, false, []);
        }
        var exe = File.Exists(raw) ? Path.GetFullPath(raw) : Program.ResolveApp(raw);
        if (exe == null && (raw.Equals("steam", StringComparison.OrdinalIgnoreCase) || raw.Equals("steam.exe", StringComparison.OrdinalIgnoreCase))) exe = Steam.FindExecutable();
        ClaudeStartApp? start = null;
        if (exe == null)
        {
            var cached = false;
            var apps = catalogue ?? ClaudeStartApps(out cached);
            // A name missing from a list read by an earlier call may be an application installed since: read again, once, before
            // a longer name that contains it is taken (« Visual Studio » opened « Visual Studio Code ») and before the line is
            // split (« Microsoft Foo » became « Microsoft », another application of the old list).
            if (cached && !ClaudePackagedId(raw) && !apps.Any(a => ClaudeNamed(a, raw))) apps = ClaudeStartApps(out _, reread: true);
            start = ClaudePickApp(raw, apps);
            if (start == null)
            {
                var split = Program.SplitLaunch(raw, args); raw = ClaudeExpandPath(split.Target); args = split.Args;
                exe = File.Exists(raw) ? Path.GetFullPath(raw) : Program.ResolveApp(raw);
                start = exe == null ? ClaudePickApp(raw, apps) : null;
            }
        }
        if (start != null)
        {
            var target = ClaudeExpandPath(start.Target ?? ClaudeKnownFolderPath(start.Id));
            if (File.Exists(target) && target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && start.Arguments.Trim().Length == 0) exe = Path.GetFullPath(target);
            else
            {
                if (restart) throw new ActionRefusedException("restart=true is supported only for the genuine Steam client");
                ClaudeCheckAppId(start.Id, start.Name, args, devtools);
                if (start.Id.Contains('!')) return new("packaged", start.Id, args, null, start.Id, start.Name, false, false, []);
                if (File.Exists(target)) ClaudeCheckExecutable(target, "", false);
                return new("shortcut", AppsFolder + start.Id, "", File.Exists(target) && target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? Path.GetFullPath(target) : null, start.Id, start.Name, false, false,
                    args.Length > 0 ? ["Arguments ignored: an existing Start menu shortcut is launched with its own arguments."] : []);
            }
        }
        // Executable named or given by its path, without arguments: when the user's own Start menu shortcut is the one
        // way they launch it, with its own arguments (Antigravity's carried --remote-debugging-port=9227 for the keypad
        // until NexusRelay 1.19.1, which goes through Antigravity's sidecar), that shortcut is launched, as a click on it would. A plain shortcut, or several different ones (browser
        // profiles), keeps the bare executable (05/11: Antigravity relaunched without its port, the keypad went blind).
        if (start == null && exe != null && args.Length == 0 && !devtools && !restart && Steam.Resolve(raw, exe) == null
            && ClaudeOwnShortcut(exe, catalogue) is { } own)
        {
            ClaudeCheckAppId(own.Id, own.Name, "", false);
            ClaudeCheckExecutable(exe, "", false);
            return new("shortcut", AppsFolder + own.Id, "", exe, own.Id, own.Name, false, false, []);
        }
        if (exe == null && ClaudePackagedId(raw))
        {
            if (restart) throw new ActionRefusedException("restart=true is supported only for the genuine Steam client");
            ClaudeCheckAppId(raw, raw, args, devtools); return new("packaged", raw, args, null, raw, raw, false, false, []);
        }
        if (exe == null) throw new ActionRefusedException("Neither an executable nor a Start menu application; give the existing absolute path");
        if (Steam.Resolve(raw, exe) is { } steam)
        {
            if (Steam.ArgsProblem(args) is { } problem) throw new ActionRefusedException(problem);
            return new("steam", steam, args, steam, null, "Steam", devtools, restart, []);
        }
        if (restart) throw new ActionRefusedException("restart=true is supported only for the genuine Steam client");
        ClaudeCheckExecutable(exe, args, devtools);
        return new("executable", exe, args, exe, null, start?.Name ?? Path.GetFileName(exe), devtools, false, []);
    }
    static bool ClaudePackagedId(string raw) => raw.Contains('!') && !raw.Contains('\\') && !raw.Contains('/');
    static ClaudeStartApp? ClaudeOwnShortcut(string exe, IReadOnlyList<ClaudeStartApp>? catalogue)
    {
        IReadOnlyList<ClaudeStartApp> apps;
        try { apps = catalogue ?? ClaudeStartApps(); }
        catch (ActionRefusedException) { return null; } // Start menu unreadable: the executable alone, as before
        var same = apps.Where(a => !a.Id.Contains('!') && a.Target is { Length: > 0 } t
            && string.Equals(ClaudeExpandPath(t), exe, StringComparison.OrdinalIgnoreCase)).ToList();
        if (same.Count == 0 || same.Any(a => a.Arguments.Trim().Length == 0)) return null;
        return same.Select(a => a.Arguments.Trim()).Distinct(StringComparer.Ordinal).Count() == 1 ? same[0] : null;
    }
    static string ClaudeQuote(string argument)
    {
        if (argument.Length > 0 && !argument.Any(c => char.IsWhiteSpace(c) || c == '"')) return argument;
        return QuoteClaudeArgument(argument);
    }
    static string QuoteClaudeArgument(string argument)
    {
        var result = new StringBuilder("\""); var slash = 0;
        foreach (var c in argument)
        {
            if (c == '\\') { slash++; continue; }
            result.Append('\\', c == '"' ? slash * 2 + 1 : slash); result.Append(c); slash = 0;
        }
        result.Append('\\', slash * 2); return result.Append('"').ToString();
    }
    internal static string ClaudeChromiumArguments(string exe, string arguments, int? port = null, string? profile = null)
    {
        if (!ClaudeChromium(exe)) return arguments;
        var features = new List<string>(); var rest = new List<string>();
        foreach (var token in Program.SplitArgs(arguments).Select(t => t.Trim()))
            if (ClaudeSwitchKey(token) == "disable-features") features.AddRange(token[(token.IndexOf('=') + 1)..].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            else rest.Add(token);
        features.Add("CalculateNativeWinOcclusion");
        if (profile != null) features.Add("msImplicitSignin");
        var own = new List<string> { "--disable-features=" + string.Join(',', features.Distinct(StringComparer.Ordinal)), "--force-renderer-accessibility" };
        if (port != null) { own.Add("--remote-debugging-port=" + port); own.Add("--remote-allow-origins=http://127.0.0.1:" + port); }
        if (profile != null) own.AddRange(["--user-data-dir=" + profile, "--no-first-run", "--no-default-browser-check", "--disable-sync"]);
        return string.Join(' ', rest.Concat(own).Select(ClaudeQuote));
    }
    static string ClaudeProcessCommandLine(Process process)
    {
        var buffer = Marshal.AllocHGlobal(65536);
        try
        {
            if (NtQueryInformationProcess(process.Handle, 60, buffer, 65536, out _) < 0) return "";
            var length = (ushort)Marshal.ReadInt16(buffer); var text = Marshal.ReadIntPtr(buffer, 8);
            return text == 0 ? "" : Marshal.PtrToStringUni(text, length / 2) ?? "";
        }
        catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception) { return ""; }
        finally { Marshal.FreeHGlobal(buffer); }
    }
    static bool ClaudeSameExecutable(long pid, string executable)
    {
        // Final paths: Explorer starts a virtualized AppData executable from its package's backing folder.
        try { using var process = Process.GetProcessById(checked((int)pid)); return process.MainModule?.FileName is { } file && string.Equals(UserApplication.RealPath(file), UserApplication.RealPath(executable), StringComparison.OrdinalIgnoreCase); }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { return false; }
    }
    static HashSet<uint> ClaudeContentPids(long window)
    {
        var result = new HashSet<uint> { Win32.ProcessOf((nint)window) };
        Win32.EnumChildWindows((nint)window, (child, _) => { result.Add(Win32.ProcessOf(child)); return true; }, 0); result.Remove(0); return result;
    }
    internal static uint ClaudeActivate(string id, string arguments, string? document = null)
    {
        // The system's text for an unknown code is the same for all of them: the message starts with the code.
        static void Check(int code) => ComWorker.WithErrorCode(() => Marshal.ThrowExceptionForHR(code));
        object? instance = null; nint unknown = 0, item = 0, items = 0;
        try
        {
            // ApplicationActivationManager, CLSCTX_SERVER (in-process, local or remote server), as Activator did.
            var clsid = new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C"); var iid = typeof(IClaudeActivationManager).GUID;
            Check(CoCreateInstance(in clsid, 0, 0x17, in iid, out unknown));
            instance = new StrategyBasedComWrappers().GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.UniqueInstance);
            var manager = (IClaudeActivationManager)instance;
            int hr; uint pid;
            if (document == null) { Program.InputStarted = true; hr = manager.ActivateApplication(id, arguments.Length > 0 ? arguments : null, 2, out pid); }
            else
            {
                var itemId = new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"); var arrayId = new Guid("B63EA76D-1F85-456F-A19C-48159EFA858B");
                Check(SHCreateItemFromParsingName(document, 0, in itemId, out item));
                Check(SHCreateShellItemArrayFromShellItem(item, in arrayId, out items));
                Program.InputStarted = true; hr = manager.ActivateForFile(id, items, "open", out pid);
            }
            Check(hr);
            return pid;
        }
        finally { if (items != 0) Marshal.Release(items); if (item != 0) Marshal.Release(item); (instance as ComObject)?.FinalRelease(); if (unknown != 0) Marshal.Release(unknown); }
    }
    // E_APPLICATION_NOT_REGISTERED: the activation broker rejected the unsupported file contract, before an app
    // could receive that contract. Unlike an arbitrary COM/transport failure, this explicit rejection permits the
    // ordinary file association path (notably packaged desktop apps). An uncertain dispatch is never replayed.
    internal static bool ClaudeFileContractRejected(int hr) => hr == unchecked((int)0x80270254);
    static bool ClaudeDocumentShown((long Id, string App, string Title, long Pid, long Owner, string OwnerTitle) window, string document)
    {
        var name = Path.GetFileName(document);
        if (window.Title.Contains(name, StringComparison.OrdinalIgnoreCase)) return true;
        try
        {
            var snapshot = ObjectOf(ExecuteInternal(new McpServerClaudeDocumentShownJson(operation: "inspect", windowId: window.Id, app: window.App, expectedPid: window.Pid)));
            return Elements(snapshot).OfType<JsonObject>().Any(e => !Bool(e, "password") && Str(e, "name").Contains(name, StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { return false; }
    }
    static string ClaudeNewProfile()
    {
        var root = Path.Combine(NativeStateRoot(GardeFous.CurrentAgent), "devtools-profiles"); Directory.CreateDirectory(root);
        if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0) throw new ActionRefusedException("DevTools profile root may not be a reparse point");
        var path = Path.Combine(root, DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-", System.Globalization.CultureInfo.InvariantCulture) + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(path);
        File.WriteAllText(Path.Combine(path, ".nexus-profile"), EngineJson.Serialize(new McpServerClaudeNewProfileJson(created: DateTimeOffset.UtcNow, owner: "nexus-windows-" + GardeFous.CurrentAgent, id: Path.GetFileName(path))));
        return path;
    }
    static JsonObject LaunchClaudeNative(SessionState state, JsonObject args, bool modern)
    {
        if (state.Agent != GardeFous.CurrentAgent) throw new ActionRefusedException("Launch cannot change the process profile");
        var show = Str(args, "then", "auto");
        if (show is not ("auto" or "elements" or "text" or "image" or "both" or "changes" or "none")) throw new ActionRefusedException("Unknown launch then mode");
        var wait = Number(args, "wait_s", 15);
        if (!double.IsFinite(wait) || wait < 0) throw new ActionRefusedException("wait_s must be finite and nonnegative");
        var plan = PlanClaudeLaunch(Str(args, "app"), Str(args, "args"), Bool(args, "devtools"), Bool(args, "restart"));
        // Windows fails such a file silently (event log only): the launch would wait for a window that never comes.
        if (plan.Kind == "executable" && !ClaudePe(plan.Executable!)) throw new ActionRefusedException("Not a Windows program (no executable header): " + Path.GetFileName(plan.Executable) + "; nothing was launched");
        state.CurrentObservation = null; state.CurrentObservationId = null;
        state.CallApp = plan.Kind is "document" or "folder" ? null : plan.Name;
        NativeMcpGuard.WaitForPause(launch: true);
        using var token = ForegroundToken.Acquire("launch application"); NativeMcpGuard.RequirePause(launch: true); EmergencyStop.ThrowIfStopped();
        var probe = Win32.Probe();
        var watch = new LaunchForegroundWatch(probe.Foreground, probe.LastInput);
        void ReturnForeground() => watch.Tick();
        if (plan.Kind == "steam" || plan.Kind == "uri" && plan.Name == "ms-settings")
        {
            var timer = Stopwatch.StartNew();
            try
            {
                var request = new JsonObject { ["operation"] = "launch", ["target"] = plan.Target, ["args"] = plan.Arguments, ["devtools"] = plan.Devtools, ["restart"] = plan.Restart, ["quietMs"] = 1618 };
                var result = ObjectOf(ExecuteInternal(request));
                if (plan.Kind == "steam" && plan.Devtools) RegisterClaudeSteamLease(state, result, plan.Executable!);
                var response = ClaudeFinishLaunchGuarded(state, result, show, modern, watch);
                JournalAction(state, plan.Name, "launch", Bool(result, "opened") ? "verified" : "unknown", "native:" + plan.Kind, timer.ElapsedMilliseconds, watch.LastTakenMs >= 0, null);
                return response;
            }
            finally { ReturnForeground(); }
        }
        var before = new HashSet<long>(); Win32.EnumWindows((hwnd, _) => { before.Add((long)hwnd); return true; }, 0);
        var started = DateTime.UtcNow; var clock = Stopwatch.StartNew(); var notes = plan.Notes.ToList();
        var profile = plan.Devtools && ClaudeBrowser(plan.Executable!) ? ClaudeNewProfile() : null;
        int? port = null; uint activatedPid = 0; ClaudeDevtoolsLease? lease = null;
        var withoutRight = LaunchRight.ExplorerGivesNone(probe.Foreground); // read before the dispatch
        string? route = null; // explorer, direct or wmi: how UserApplication started it (none for a packaged app's activation)
        if (plan.Devtools) { var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start(); port = ((IPEndPoint)listener.LocalEndpoint).Port; listener.Stop(); }
        // A shortcut keeps its own arguments: its executable only identifies its windows.
        var launchArgs = plan.Executable != null && plan.Kind != "shortcut" ? ClaudeChromiumArguments(plan.Executable, plan.Arguments, port, profile) : plan.Arguments;
        string? associatedExecutable = plan.Kind switch
        {
            "uri" => ClaudeAssociation(plan.Name, 2, true),
            "document" => ClaudeAssociation(Path.GetExtension(plan.Target), 2),
            _ => null,
        };
        // A link handled by a Store app (feedback-hub:, ms-photos:) has no executable, only the app's id (03/12: the Feedback
        // Hub window came in 3 s and was not attributed).
        var associatedAppId = plan.Kind switch
        {
            "document" => ClaudeAssociation(Path.GetExtension(plan.Target), 21),
            "uri" => ClaudeAssociation(plan.Name, 21, true),
            _ => null,
        };
        if (associatedAppId?.Contains('!') != true) associatedAppId = null;
        if (plan.Kind == "document" && !ClaudeHasHandler(Path.GetExtension(plan.Target)))
            throw new ActionRefusedException("No application is associated with " + (Path.GetExtension(plan.Target) is { Length: > 0 } extension ? extension + " files" : "files without an extension") + "; Windows would only ask the user to choose one. Nothing was launched: launch the application that should open it, with the file as argument.");
        if (associatedExecutable != null) ClaudeCheckExecutable(associatedExecutable, "", false);
        if (associatedAppId != null) ClaudeCheckAppId(associatedAppId, associatedAppId, "", false);
        var folderIdentity = plan.Kind == "folder" ? Explorer.Identity(plan.Target) : null;
        var selected = new List<(long Id, string App, string Title, long Pid, long Owner, string OwnerTitle)>(); var verified = false;
        var selectedBirths = new Dictionary<long, string?>();
        void Select(List<(long Id, string App, string Title, long Pid, long Owner, string OwnerTitle)> candidates, bool proof)
        {
            selected = candidates; verified = proof; selectedBirths.Clear();
            foreach (var candidate in candidates) selectedBirths[candidate.Id] = Program.ProcessStartedUtc(checked((uint)candidate.Pid));
        }
        try
        {
            if (plan.Kind == "packaged") activatedPid = ClaudeActivate(plan.AppId!, plan.Arguments);
            else if (plan.Kind == "document" && associatedAppId is { } appId)
            {
                ClaudeCheckAppId(appId, appId, "", false);
                try { activatedPid = ClaudeActivate(appId, "", plan.Target); }
                catch (COMException error) when (ClaudeFileContractRejected(error.HResult))
                {
                    notes.Add("The packaged desktop app rejected the file contract; using its ordinary Windows file association.");
                    route = UserApplication.Start(new ProcessStartInfo(plan.Target), () => Program.InputStarted = true, 4);
                }
            }
            else route = UserApplication.Start(new ProcessStartInfo(plan.Target) { Arguments = launchArgs, UseShellExecute = false, WorkingDirectory = plan.Executable == null || plan.Kind == "shortcut" ? "" : Path.GetDirectoryName(plan.Executable)! }, () => Program.InputStarted = true, 4);
            var timeout = Math.Max(1, wait);
            var dispatchedAt = started.ToLocalTime();
            while (true)
            {
                var deadline = clock.Elapsed.TotalSeconds >= timeout;
                EmergencyStop.ThrowIfStopped(); ReturnForeground();
                // An unknown link (or a file type Windows did not resolve) may open the "choose an application" window
                // after Explorer returned: the same refusal as during the dispatch, never left on the user's desktop.
                if (plan.Kind is "uri" or "document") UserApplication.ThrowIfChooser(dispatchedAt);
                // A pop-up the launched program shows (a Chrome bubble, an extension's menu: « (popup) ») is never the
                // launched window (independent review of 20/12/2026).
                var windows = ListDesktopWindows(false).Where(w => w.Title != Program.Popup).ToList();
                if (plan.Devtools && lease == null)
                {
                    lease = ClaudeFindDevtools(plan.Executable!, port!.Value, profile, started);
                    if (lease != null)
                    {
                        var bag = ClaudeOwnedLaunches.GetValue(state, _ => new ClaudeLaunchLeases()); lock (bag.Sync) bag.Items.Add(lease);
                        lease.Watch();
                    }
                }
                var matches = windows.Where(w => plan.Kind switch
                {
                    "folder" => folderIdentity is { } identity && Explorer.Shows((nint)w.Id, identity),
                    // Reading UIA to prove a document is limited to an attributed handler or a title carrying its
                    // complete filename. Other application windows are never inspected as part of a file launch.
                    "document" => (activatedPid != 0 ? ClaudeContentPids(w.Id).Contains(activatedPid)
                        : associatedAppId != null && w.App.Equals(associatedAppId, StringComparison.OrdinalIgnoreCase)
                        || associatedExecutable != null && ClaudeContentPids(w.Id).Any(pid => ClaudeSameExecutable(pid, associatedExecutable))
                        || w.Title.Contains(Path.GetFileName(plan.Target), StringComparison.OrdinalIgnoreCase)) && ClaudeDocumentShown(w, plan.Target),
                    "packaged" => w.App.Equals(plan.AppId, StringComparison.OrdinalIgnoreCase) || activatedPid != 0 && ClaudeContentPids(w.Id).Contains(activatedPid),
                    "executable" => lease != null ? ClaudeContentPids(w.Id).Contains((uint)lease.Process.Id) : ClaudeSameExecutable(w.Pid, plan.Executable!),
                    // A shortcut to an executable shows that executable's windows (05/11: Antigravity by its own shortcut,
                    // "no window could be attributed", and its window left maximized across both screens).
                    "shortcut" => w.App.Equals(plan.AppId, StringComparison.OrdinalIgnoreCase) || plan.Executable != null && ClaudeSameExecutable(w.Pid, plan.Executable),
                    "uri" => LinkWindowMatches(!before.Contains(w.Id), w.App, associatedExecutable, associatedAppId, () => ClaudeSameExecutable(w.Pid, associatedExecutable!)),
                    _ => false,
                }).ToList();
                var pick = LaunchAttribution(matches, w => !before.Contains(w.Id), w => LaunchPresenceOf((nint)w.Id), clock.Elapsed.TotalSeconds >= 1.5,
                    deadline || clock.Elapsed.TotalSeconds >= Math.Min(timeout, HiddenStorePatience));
                if (pick is { } chosen && (!plan.Devtools || lease != null && ClaudePortOwner(lease.Process.Id, port!.Value)))
                {
                    Select(chosen.Windows, chosen.Fresh ? plan.Kind != "uri" || associatedExecutable != null || associatedAppId != null : plan.Kind is "folder" or "document" or "packaged");
                    break;
                }
                if (plan.Kind == "executable" && !plan.Devtools && LaunchHandOff(matches.Count, clock.Elapsed.TotalSeconds >= 1.5,
                        windows.Where(w => !before.Contains(w.Id) && w.Owner == 0 && LaunchPresenceOf((nint)w.Id) == LaunchPresence.Shown
                            && ((w.App.Contains('!') || WindowsHostApp(w.App)) && ClaudeContentPids(w.Id).Any(pid => ClaudeBornAfter(pid, started))
                                // control.exe shows most of the Control Panel in a new window of the running Explorer.
                                || ControlPanelHandOff(plan.Executable, w.App))).ToList()) is { } handed)
                {
                    Select([handed], false);
                    notes.Add($"{Path.GetFileName(plan.Executable)} showed no window of its own and handed over to another application: its new window, the only one opened since the launch, is returned as a candidate.");
                    break;
                }
                // The same hand-over to an app Windows starts without showing it (21/12/2026, Calculator's first start by
                // calc.exe: its window stayed cloaked for more than 10 s, and the launch returned none after 15 s): that
                // app's own hidden window, once nothing shown came in time, as for a packaged app (LaunchAttribution).
                if (plan.Kind == "executable" && !plan.Devtools && LaunchHandOff(matches.Count, deadline || clock.Elapsed.TotalSeconds >= Math.Min(timeout, HiddenStorePatience),
                        windows.Where(w => !before.Contains(w.Id) && w.App.Contains('!') && LaunchPresenceOf((nint)w.Id) == LaunchPresence.HiddenStore
                            && ClaudeBornAfter(checked((uint)w.Pid), started)).ToList()) is { } hiddenHanded && !ClaudeStillRunning(plan.Executable!, started))
                {
                    Select([hiddenHanded], false);
                    notes.Add($"{Path.GetFileName(plan.Executable)} handed over to another application, which Windows started without showing its window: that hidden window is returned as a candidate; it can be looked at and driven in the background.");
                    break;
                }
                if (deadline) break;
                Thread.Sleep(50);
            }
            if (plan.Devtools)
            {
                if (lease == null || selected.Count != 1) throw new InvalidOperationException("DevTools launch effect unknown: no unambiguous window/process/port was established; any identified new instance remains guarded. Inspect before another launch");
                lease.Check(); notes.Add(profile == null ? "DevTools on the newly launched application's own session." : "DevTools browser: a new isolated profile, implicit sign-in disabled, no sync; account guard active.");
            }
            if (withoutRight && route == "explorer") foreach (var w in selected.Where(w => ClaudeBornAfter(checked((uint)w.Pid), started))) LaunchRight.StartedWithout(checked((uint)w.Pid));
            if (selected.Any(w => before.Contains(w.Id))) notes.Add("Existing window reused: it may contain the user's other tabs/documents; do not close the whole window.");
            // An app's own second instance may bring its hidden window back maximized over every screen (05/11: Antigravity
            // 5138 px wide): it goes back to its own place, without activation.
            foreach (var w in selected.Where(w => MaximizedAcrossMonitors((nint)w.Id)).ToList())
            {
                try { BringBackHidden(state, (w.Id, w.App, w.Title, w.Pid)); notes.Add("The window came back maximized across several screens: put back at its own place."); }
                catch (Exception error) when (error is not EmergencyStopException) { notes.Add("The window came back maximized across several screens and could not be put back (" + error.GetType().Name + ")."); }
            }
            if (selected.Count == 0) notes.Add("Launch dispatched once; no window could be attributed. The application may reuse an existing window; run windows before deciding anything else.");
        }
        finally { ReturnForeground(); }
        var rows = new JsonArray(selected.Select(w => (JsonNode)new JsonObject { ["id"] = w.Id, ["app"] = w.App, ["title"] = w.Title, ["pid"] = w.Pid,
            ["processStartedUtc"] = selectedBirths[w.Id], ["shared"] = before.Contains(w.Id) }).ToArray());
        var data = new JsonObject { ["ok"] = true, ["opened"] = verified ? JsonValue.Create(true) : null, ["via"] = plan.Kind, ["route"] = route, ["windows"] = rows,
            ["foregroundReturned"] = watch.Returned, ["notes"] = new JsonArray(notes.Select(n => (JsonNode)JsonValue.Create(n)!).ToArray()) };
        if (port != null) data["devtoolsPort"] = port.Value;
        try
        {
            var response = ClaudeFinishLaunchGuarded(state, data, show, modern, watch);
            JournalAction(state, plan.Kind is "document" or "folder" ? null : plan.Name, "launch", verified ? "verified" : "unknown", "native:" + plan.Kind, clock.ElapsedMilliseconds, watch.LastTakenMs >= 0, null);
            return response;
        }
        finally { ReturnForeground(); }
    }
    // A window opened by a link: new since the launch, and shown by the link's handler, a classic executable or a Store app
    // named by its app id (the window's app for ApplicationFrameHost and packaged desktop apps alike).
    internal static bool LinkWindowMatches(bool fresh, string windowApp, string? associatedExecutable, string? associatedAppId, Func<bool> sameExecutable) =>
        fresh && (associatedAppId != null && windowApp.Equals(associatedAppId, StringComparison.OrdinalIgnoreCase)
            || associatedExecutable != null && sameExecutable());
    internal enum LaunchPresence { Shown, HiddenStore, Invisible }
    static LaunchPresence LaunchPresenceOf(nint window) =>
        Win32.IsWindowVisible(window) && !Win32.IsCloaked(window) ? LaunchPresence.Shown
        : StorePackages.IsHiddenStoreWindow(window) ? LaunchPresence.HiddenStore : LaunchPresence.Invisible;
    // Which of the launched application's windows the launch names (bench of 01/12/2026, WinUI 3 / UWP apps). These apps
    // create top-level windows that never show before their own: Notepad's "GDI+ Window (Notepad.exe)", Terminal's hidden
    // "Windows Terminal", Clock's CoreWindow before ApplicationFrameHost frames it. Naming the first new one gave a window
    // that cannot be observed or that vanished. A shown window (visible, not cloaked) is named as soon as it is new, or
    // after 1.5 s when it already existed; a suspended Store app's hidden window only when patient (HiddenStorePatience,
    // or the deadline if sooner) and nothing shown came; an invisible window never. Fresh: every named window is new (the
    // stronger proof). Pure, tested offline.
    const double HiddenStorePatience = 5;
    internal static (List<T> Windows, bool Fresh)? LaunchAttribution<T>(IReadOnlyList<T> matches, Func<T, bool> isNew, Func<T, LaunchPresence> presence, bool settled, bool patient)
    {
        (List<T>, bool)? Among(List<T> candidates, bool allowExisting)
        {
            var fresh = candidates.Where(isNew).ToList();
            if (fresh.Count > 0) return (fresh, true);
            return allowExisting && candidates.Count > 0 ? (candidates, false) : null;
        }
        var shown = matches.Where(w => presence(w) == LaunchPresence.Shown).ToList();
        if (Among(shown, settled) is { } pick) return pick;
        return patient ? Among(matches.Where(w => presence(w) == LaunchPresence.HiddenStore).ToList(), true) : null;
    }
    // A program that only hands over to a packaged app and exits (01/12/2026: System32\calc.exe runs
    // ShellExecute("ms-calculator:"), the Calculator starts in its own process): none of its windows ever shows, and
    // the launch waited 15 s to return no window. Once its own windows stay absent past the settling delay, the single
    // new shown packaged-app window whose process was born after the launch is that app: returned as a candidate (the
    // outcome stays unknown, the timing is no proof); none or several: nothing. Pure, tested offline.
    // Windows' own hosts of a Control Panel applet or console that control.exe, a .cpl or SystemProperties*.exe hands over
    // to (pages campaign, 13/12/2026: "Mouse", "Environment Variables" left unattributed after 16.7 s).
    internal static bool WindowsHostApp(string app)
    {
        if (!app.StartsWith("process:", StringComparison.Ordinal)) return false;
        var path = app[8..];
        var folder = Path.GetDirectoryName(path) ?? "";
        return Path.GetFileName(path).ToLowerInvariant() is "rundll32.exe" or "mmc.exe" or "dllhost.exe"
            && (folder.Equals(Environment.SystemDirectory, StringComparison.OrdinalIgnoreCase)
                || folder.Equals(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "SysWOW64"), StringComparison.OrdinalIgnoreCase));
    }
    internal static bool ControlPanelHandOff(string? executable, string windowApp) =>
        executable != null && Path.GetFileName(executable).Equals("control.exe", StringComparison.OrdinalIgnoreCase)
        && windowApp.Equals("process:" + Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), StringComparison.OrdinalIgnoreCase);
    internal static T? LaunchHandOff<T>(int ownWindows, bool settled, IReadOnlyList<T> bornAfter) where T : struct =>
        ownWindows == 0 && settled && bornAfter.Count == 1 ? bornAfter[0] : null;
    // The launched program itself, still there: slow to show its own window, it handed over to nobody.
    static bool ClaudeStillRunning(string executable, DateTime launchedUtc)
    {
        var found = false;
        foreach (var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(executable)))
            using (process) found |= ClaudeBornAfter((uint)process.Id, launchedUtc);
        return found;
    }
    static bool ClaudeBornAfter(uint pid, DateTime launchedUtc)
    {
        try { using var process = Process.GetProcessById(checked((int)pid)); return process.StartTime.ToUniversalTime() >= launchedUtc; }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { return false; }
    }
    static JsonObject ClaudeFinishLaunchGuarded(SessionState state, JsonObject data, string show, bool modern, LaunchForegroundWatch watch)
    {
        var response = ClaudeFinishLaunch(state, data, show, modern);
        // A launched application may still come in front late (Edge, 0.8 s after its window showed): the shared
        // foreground token is kept while the launch watches until the foreground has been quiet, rather than restoring
        // asynchronously after another AI acquired it.
        watch.Tail();
        data["foregroundReturned"] = watch.Returned; data["foreground"] = watch.Report();
        response["content"]!.AsArray()[0] = TextBlock(data);
        return response;
    }
    static JsonObject ClaudeFinishLaunch(SessionState state, JsonObject data, string show, bool modern)
    {
        var windows = data["windows"] as JsonArray; var rows = windows?.OfType<JsonObject>().ToList() ?? [];
        if (rows.Count == 0 && data["window"] is JsonValue windowValue && windowValue.TryGetValue<long>(out var id) && id != 0)
            rows.Add(new JsonObject { ["id"] = id, ["app"] = data["app"]?.DeepClone(), ["pid"] = data["pid"]?.DeepClone(), ["title"] = data["title"]?.DeepClone(), ["processStartedUtc"] = data["processStartedUtc"]?.DeepClone() });
        var content = new JsonArray(TextBlock(data));
        if (rows.Count == 1)
        {
            var row = rows[0]; var expected = ((long)Number(row, "id"), Str(row, "app"), Str(row, "title"), (long)Number(row, "pid"));
            var current = ListDesktopWindows(false).Where(w => w.Id == expected.Item1 && w.Pid == expected.Item4 && w.App.Equals(expected.Item2, StringComparison.OrdinalIgnoreCase)).ToList();
            if (current.Count != 1) throw new ActionRefusedException("Launched window identity changed before its observation; launch was already dispatched once, do not replay");
            var birth = Str(row, "processStartedUtc");
            birth = birth.Length == 0 ? Program.ProcessStartedUtc(checked((uint)expected.Item4)) ?? "" : birth;
            if (birth.Length == 0 || Program.ProcessStartedUtc(checked((uint)expected.Item4)) != birth) throw new ActionRefusedException("Launched process identity unavailable or changed before observation; launch was already dispatched once, do not replay");
            state.BoundWindow = expected;
            if (show != "none")
            {
                try
                {
                    var observed = ObserveBoundNative(state, new JsonObject { ["window"] = row["id"]!.DeepClone(), ["show"] = show }, modern, expected, birth);
                    foreach (var block in observed["content"]!.AsArray()) content.Add(block!.DeepClone());
                    data["observation"] = observed["structuredContent"]?.DeepClone();
                }
                // The launch was dispatched and its window attributed: an observation that fails afterwards (a window still
                // animating has no attested frame for its image, Microsoft Store 01/12/2026) is reported with the launch,
                // never as a launch error that would invite a second launch.
                catch (Exception error) when (error is not EmergencyStopException && error is (InvalidOperationException or System.ComponentModel.Win32Exception or ActionRefusedException or COMException or ArgumentException or IOException or UnauthorizedAccessException))
                {
                    content.Add(EngineJson.Node(TextBlock("Application launched, observation unavailable (look again): " + error.Message)));
                    data["observationError"] = error.Message;
                }
            }
        }
        data["status"] = Bool(data, "opened") ? "opened" : "unknown";
        return new JsonObject { ["content"] = content, ["structuredContent"] = data };
    }
    static ClaudeDevtoolsLease? ClaudeFindDevtools(string executable, int port, string? profile, DateTime started)
    {
        var matches = new List<Process>();
        foreach (var process in Process.GetProcesses())
        {
            var keep = false;
            try
            {
                if (process.StartTime.ToUniversalTime() < started.AddMilliseconds(-50) || !string.Equals(process.MainModule?.FileName, executable, StringComparison.OrdinalIgnoreCase)) continue;
                var tokens = Program.SplitArgs(ClaudeProcessCommandLine(process));
                if (tokens.Any(t => t.StartsWith("--type=", StringComparison.OrdinalIgnoreCase)) || !tokens.Contains("--remote-debugging-port=" + port, StringComparer.Ordinal)) continue;
                if (profile != null && !tokens.Contains("--user-data-dir=" + profile, StringComparer.OrdinalIgnoreCase)) continue;
                keep = true; matches.Add(process);
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { }
            finally { if (!keep) process.Dispose(); }
        }
        if (matches.Count != 1) { foreach (var process in matches) process.Dispose(); return null; }
        return new ClaudeDevtoolsLease(matches[0], executable, port, profile);
    }
    static bool ClaudePortOwner(int pid, int port)
    {
        var listeners = Steam.Listeners().Where(l => l.Port == port).ToList();
        return listeners.Count > 0 && listeners.All(l => l.Pid == pid && l.Address is "127.0.0.1" or "::1");
    }
    internal sealed class ClaudeSteamIdentity(string executable, List<(Process Process, long Birth)> roots)
    {
        public string Executable { get; } = executable;
        public List<(Process Process, long Birth)> Roots { get; } = roots;
        public HashSet<uint> Helpers()
        {
            var table = Steam.Table(); var live = Steam.Roots(Executable, table);
            var held = new HashSet<uint>();
            foreach (var root in Roots)
            {
                if (root.Process.HasExited || root.Process.StartTime.ToUniversalTime().Ticks != root.Birth
                    || !live.Contains((uint)root.Process.Id)) throw new ActionRefusedException("The registered Steam client identity changed; no further input sent");
                held.Add((uint)root.Process.Id);
            }
            return Steam.Helpers(Executable, table, held);
        }
    }
    internal static uint ClaudeSteamPortOwner(IEnumerable<(string Address, uint Pid)> listeners, HashSet<uint> helpers)
    {
        var rows = listeners.ToList();
        if (!Steam.OwnsLoopback(rows, helpers)) throw new ActionRefusedException("Steam DevTools listener is not owned exclusively by its registered local helpers");
        var owners = rows.Select(l => l.Pid).Distinct().ToList();
        if (owners.Count != 1) throw new ActionRefusedException("Steam DevTools has multiple process owners; no unique native input lease can be registered");
        return owners[0];
    }
    static void RegisterClaudeSteamLease(SessionState state, JsonObject result, string executable)
    {
        if (state.Agent != GardeFous.CurrentAgent || !Steam.IsExecutable(executable)) throw new ActionRefusedException("Steam session registration needs the genuine client and a fixed profile");
        var port = (int)Number(result["steam"], "devtoolsPort");
        if (port <= 0 || port >= 65536 || !Bool(result["steam"], "devtoolsRequested")) return; // Launch already reports that CDP is unavailable.
        var table = Steam.Table(); var roots = Steam.Roots(executable, table); var held = new List<(Process Process, long Birth)>(); Process? owner = null;
        try
        {
            if (roots.Count == 0) throw new ActionRefusedException("Steam launch returned, but its client identity is unavailable; no DevTools lease registered");
            foreach (var pid in roots)
            {
                var process = Process.GetProcessById(checked((int)pid)); var birth = process.StartTime.ToUniversalTime().Ticks;
                held.Add((process, birth));
                if (!string.Equals(Steam.Canonical(process.MainModule?.FileName), executable, StringComparison.OrdinalIgnoreCase)) throw new ActionRefusedException("Steam client path changed during registration");
            }
            var identity = new ClaudeSteamIdentity(executable, held); var helpers = identity.Helpers();
            var listeners = Steam.Listeners().Where(l => l.Port == port).ToList();
            var ownerPid = ClaudeSteamPortOwner(listeners.Select(l => (l.Address, l.Pid)), helpers);
            owner = Process.GetProcessById(checked((int)ownerPid)); var ownerPath = Steam.Canonical(owner.MainModule?.FileName);
            if (ownerPath == null || !helpers.Contains((uint)owner.Id)) throw new ActionRefusedException("Steam helper identity changed during registration");
            var lease = new ClaudeDevtoolsLease(owner, ownerPath, port, null, identity); lease.Check();
            var bag = ClaudeOwnedLaunches.GetValue(state, _ => new ClaudeLaunchLeases());
            lock (bag.Sync)
            {
                // There is one genuine Steam session: registering it again, restarted or not, replaces its registration.
                foreach (var previous in bag.Items.Where(l => l.OwnSession).ToList())
                { bag.Items.Remove(previous); previous.ReleaseHandles(); }
                bag.Items.Add(lease);
            }
            result["steam"]!["devtoolsLease"] = "registered-genuine-steam-session";
            held = []; owner = null; // The lease now owns these identity handles.
        }
        finally { owner?.Dispose(); foreach (var root in held) root.Process.Dispose(); }
    }
    internal sealed class ClaudeDevtoolsLease(Process process, string executable, int port, string? profile, ClaudeSteamIdentity? steam = null)
    {
        public Process Process { get; } = process;
        public int Port { get; } = port;
        public bool OwnSession => steam != null;
        // Steam quit or restarted: this registration covers no window any more, and must not refuse the others.
        public bool Ended => steam != null && steam.Roots.Any(root => root.Process.HasExited);
        readonly long birth = process.StartTime.ToUniversalTime().Ticks;
        readonly object sync = new();
        string? failure;
        public bool Includes(long window)
        {
            var pids = ClaudeContentPids(window);
            if (steam == null) return pids.Contains((uint)Process.Id);
            return steam.Helpers().Overlaps(pids);
        }
        public void ReleaseHandles() { Process.Dispose(); if (steam != null) foreach (var root in steam.Roots) root.Process.Dispose(); }
        public void Check()
        {
            lock (sync)
            {
                if (failure != null) throw new ActionRefusedException(failure);
                if (Process.HasExited || Process.StartTime.ToUniversalTime().Ticks != birth || !string.Equals(Process.MainModule?.FileName, executable, StringComparison.OrdinalIgnoreCase)) throw new ActionRefusedException("The DevTools process identity changed; nothing sent");
                if (steam != null)
                {
                    if (!steam.Helpers().Contains((uint)Process.Id) || !ClaudePortOwner(Process.Id, Port)) throw new ActionRefusedException("The registered Steam helper/port ownership changed; nothing sent");
                    return; // Steam's existing signed-in session is the explicitly requested session, never a disposable browser.
                }
                var reason = ClaudeProfileAccount(profile);
                if (reason == null && ClaudePortOwner(Process.Id, Port)) reason = ClaudeDevtoolsAccountPage(Port);
                if (reason == null) return;
                failure = "Account detected in the tool's DevTools instance; closure is not yet confirmed. No further action is permitted. " + reason;
                Process.Kill(entireProcessTree: true); Process.WaitForExit(5000);
                if (Process.HasExited) failure = "Account detected in the tool's DevTools instance; it was closed. No user profile was selected. " + reason;
                if (profile != null && Process.HasExited) ClaudeRemoveOwnedProfile(profile);
                throw new ActionRefusedException(failure);
            }
        }
        public void Watch() => _ = Task.Run(async () =>
        {
            var clock = Stopwatch.StartNew();
            while (clock.Elapsed.TotalSeconds < 15)
            {
                await Task.Delay(500);
                try { if (Process.HasExited) return; Check(); }
                catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception) { return; }
            }
        });
    }
    static bool ClaudeHasValue(JsonNode? value) => value switch
    {
        null => false, JsonArray a => a.Count > 0, JsonObject o => o.Count > 0,
        JsonValue v when v.TryGetValue<string>(out var s) => s.Length > 0,
        JsonValue v when v.TryGetValue<bool>(out var b) => b,
        JsonValue v when v.TryGetValue<double>(out var n) => n != 0,
        _ => true,
    };
    internal static string? ClaudeProfileAccount(string? profile)
    {
        if (profile == null) return null;
        JsonObject Read(string path)
        {
            if (!File.Exists(path)) return new();
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0 || (File.GetAttributes(Path.GetDirectoryName(path)!) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Fresh-profile metadata may not traverse a reparse point");
            for (var attempt = 0; attempt < 3; attempt++)
            {
                try { return JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? throw new InvalidDataException("Invalid fresh-profile metadata"); }
                catch (JsonException) when (attempt < 2) { Thread.Sleep(50); }
            }
            throw new InvalidDataException("Fresh-profile metadata cannot be verified");
        }
        var names = new HashSet<string>(StringComparer.Ordinal) { "Default" };
        if (Read(Path.Combine(profile, "Local State"))["profile"]?["info_cache"] is JsonObject cache)
            foreach (var pair in cache)
            {
                if (pair.Value is JsonObject metadata && metadata.Any(k => (k.Key is "user_name" or "gaia_id" || k.Key.StartsWith("edge_account_", StringComparison.Ordinal)) && ClaudeHasValue(k.Value))) return "Account marker in fresh profile Local State";
                if (pair.Key is not ("." or "..") && pair.Key.IndexOfAny(['/', '\\', ':']) < 0) names.Add(pair.Key);
            }
        foreach (var name in names)
        {
            var preferences = Read(Path.Combine(profile, name, "Preferences"));
            if (ClaudeHasValue(preferences["account_info"])) return "Account marker in fresh profile Preferences";
            if (preferences["google"]?["services"] is JsonObject services && new[] { "last_gaia_id", "last_username", "last_signed_in_username", "last_account_id" }.Any(k => ClaudeHasValue(services[k]))) return "Account services marker in fresh profile Preferences";
        }
        return null;
    }
    static string? ClaudeDevtoolsAccountPage(int port)
    {
        try
        {
            using var handler = new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false };
            using var http = new HttpClient(handler) { Timeout = TimeSpan.FromMilliseconds(500) };
            using var reply = http.GetAsync($"http://127.0.0.1:{port}/json/list").GetAwaiter().GetResult();
            if (!reply.IsSuccessStatusCode) return null;
            var bytes = reply.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult(); if (bytes.Length > 2 * 1024 * 1024) throw new InvalidDataException("DevTools target response too large");
            using var targets = JsonDocument.Parse(bytes);
            return targets.RootElement.EnumerateArray().Any(t => t.TryGetProperty("url", out var u) && new[] { "edge://sync", "edge://signin", "chrome://sync", "chrome://signin" }.Any(prefix => (u.GetString() ?? "").StartsWith(prefix, StringComparison.OrdinalIgnoreCase))) ? "Browser sign-in/sync page appeared" : null;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException) { return null; }
    }
    static void ClaudeRemoveOwnedProfile(string path)
    {
        var root = Path.GetFullPath(Path.Combine(NativeStateRoot(GardeFous.CurrentAgent), "devtools-profiles")); path = Path.GetFullPath(path);
        if (!string.Equals(Path.GetDirectoryName(path), root, StringComparison.OrdinalIgnoreCase) || !File.Exists(Path.Combine(path, ".nexus-profile"))) return;
        try
        {
            var marker = JsonNode.Parse(File.ReadAllText(Path.Combine(path, ".nexus-profile")))!;
            if (Str(marker, "owner") != "nexus-windows-" + GardeFous.CurrentAgent || Str(marker, "id") != Path.GetFileName(path)) return;
            if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0 || (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return;
            var pending = new Stack<string>(); pending.Push(path);
            while (pending.TryPop(out var directory))
                foreach (var child in Directory.EnumerateFileSystemEntries(directory))
                { var attrs = File.GetAttributes(child); if ((attrs & FileAttributes.ReparsePoint) != 0) return; if ((attrs & FileAttributes.Directory) != 0) pending.Push(child); }
            Directory.Delete(path, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { }
    }
    internal static void GuardClaudeDevtools(SessionState state)
    {
        if (state.BoundWindow == null || !ClaudeOwnedLaunches.TryGetValue(state, out var bag)) return;
        lock (bag.Sync) foreach (var lease in bag.Items) if (!lease.Ended && lease.Includes(state.BoundWindow.Value.Id)) lease.Check();
    }
}
