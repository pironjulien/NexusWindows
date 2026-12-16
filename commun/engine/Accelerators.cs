using System.Runtime.InteropServices;

// A shortcut of a classic Win32 window that its own accelerator table maps to a command of its menu bar (Notepad's
// Ctrl+S: Save). Posted as keys, a shortcut with Ctrl or Shift needs the target thread's keyboard state simulated and
// held for 500 ms (Keys.SimulatedModifiers), the whole of a 1.4 s Notepad save on the bench of 16/12/2026. The command
// itself goes as the application's own accelerator would send it: WM_COMMAND with the accelerator's code (1), after
// WM_INITMENU/WM_INITMENUPOPUP read its enabled state (Program.RequireMenuCommandEnabled), with no keyboard state
// touched and no wait. The table is read from the executable's resources, the module loaded as data only (never run):
// the shortcut maps to exactly one command id in all its tables, that id is a command of the window's menu bar, or the
// shortcut is posted as keys as before.
static partial class Accelerators
{
    const uint LOAD_LIBRARY_AS_DATAFILE = 0x2, LOAD_LIBRARY_AS_IMAGE_RESOURCE = 0x20;
    const ushort FVIRTKEY = 0x01, FSHIFT = 0x04, FCONTROL = 0x08, FALT = 0x10, LastEntry = 0x80;
    const nint RT_ACCELERATOR = 9;

    [LibraryImport("kernel32.dll", EntryPoint = "LoadLibraryExW", StringMarshalling = StringMarshalling.Utf16)] private static partial nint LoadLibraryEx(string path, nint file, uint flags);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool FreeLibrary(nint module);
    [LibraryImport("kernel32.dll", EntryPoint = "EnumResourceNamesW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool EnumResourceNames(nint module, nint type, delegate* unmanaged[Stdcall]<nint, nint, nint, nint, int> callback, nint state);
    [LibraryImport("kernel32.dll", EntryPoint = "FindResourceW")] private static partial nint FindResource(nint module, nint name, nint type);
    [LibraryImport("kernel32.dll")] private static partial nint LoadResource(nint module, nint resource);
    [LibraryImport("kernel32.dll")] private static partial nint LockResource(nint data);
    [LibraryImport("kernel32.dll")] private static partial uint SizeofResource(nint module, nint resource);
    [LibraryImport("kernel32.dll")] private static partial nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint pid);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);
    [LibraryImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool QueryFullProcessImageName(nint process, uint flags, char* name, ref int size);

    internal readonly record struct Entry(ushort Flags, ushort Key, ushort Command);
    static readonly Dictionary<string, Entry[]> Cache = new(StringComparer.OrdinalIgnoreCase);

    // The entries of every accelerator table of the executable of `window`'s process; empty when none can be read.
    internal static Entry[] Of(nint window)
    {
        var path = ImagePath(Win32.ProcessOf(window));
        if (path.Length == 0) return [];
        var key = path + "|" + File.GetLastWriteTimeUtc(path).Ticks;
        lock (Cache)
        {
            if (Cache.TryGetValue(key, out var known)) return known;
            var read = Read(path);
            Cache[key] = read;
            return read;
        }
    }

    // The single command id that the virtual-key shortcut (modifiers Ctrl and Shift only) maps to; null when none, when
    // the tables disagree, or when Alt is part of it (Alt shortcuts keep their own route).
    internal static ushort? CommandFor(IEnumerable<Entry> entries, IReadOnlyCollection<int> mods, int vk)
    {
        if (mods.Any(m => m is not (Keys.VK_CONTROL or Keys.VK_SHIFT))) return null;
        var wanted = (ushort)(FVIRTKEY | (mods.Contains(Keys.VK_CONTROL) ? FCONTROL : 0) | (mods.Contains(Keys.VK_SHIFT) ? FSHIFT : 0));
        var ids = entries.Where(e => (e.Flags & (FVIRTKEY | FSHIFT | FCONTROL | FALT)) == wanted && e.Key == vk).Select(e => e.Command).Distinct().ToList();
        return ids.Count == 1 ? ids[0] : null;
    }

    static unsafe string ImagePath(uint pid)
    {
        var process = OpenProcess(0x1000 /* PROCESS_QUERY_LIMITED_INFORMATION */, false, pid);
        if (process == 0) return "";
        try
        {
            var buffer = stackalloc char[1024];
            var size = 1024;
            return QueryFullProcessImageName(process, 0, buffer, ref size) ? new string(buffer, 0, size) : "";
        }
        finally { CloseHandle(process); }
    }

    // Each table is read during the enumeration, while its name (an integer id or a string) is valid.
    [ThreadStatic] static List<Entry>? collected;
    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvStdcall)])]
    static unsafe int Collect(nint module, nint type, nint name, nint state)
    {
        var resource = FindResource(module, name, RT_ACCELERATOR);
        var data = resource == 0 ? 0 : LockResource(LoadResource(module, resource));
        if (data == 0) return 1;
        var count = SizeofResource(module, resource) / 8;
        // ACCELTABLEENTRY: fFlags, wAnsi, wId, padding (8 bytes); the last one carries 0x80.
        for (var i = 0; i < count; i++)
        {
            var entry = (ushort*)(data + i * 8);
            collected!.Add(new Entry((ushort)(entry[0] & ~LastEntry), entry[1], entry[2]));
            if ((entry[0] & LastEntry) != 0) break;
        }
        return 1;
    }

    internal static unsafe Entry[] Read(string path)
    {
        var module = LoadLibraryEx(path, 0, LOAD_LIBRARY_AS_DATAFILE | LOAD_LIBRARY_AS_IMAGE_RESOURCE);
        if (module == 0) return [];
        try
        {
            collected = [];
            EnumResourceNames(module, RT_ACCELERATOR, &Collect, 0);
            return [.. collected];
        }
        finally { collected = null; FreeLibrary(module); }
    }
}
