// Win32 calls of the bench: windows, cursor, foreground, low-level hooks, job object. Nothing here acts on a window
// during a measured trial; the tools do that through their own MCP servers.
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace NexusCompare;

[StructLayout(LayoutKind.Sequential)]
internal struct NativePoint { public int X, Y; }

[StructLayout(LayoutKind.Sequential)]
internal struct NativeRect
{
    public int Left, Top, Right, Bottom;
    public readonly int Width => Right - Left;
    public readonly int Height => Bottom - Top;
    public override readonly string ToString() => $"{Left},{Top},{Width}x{Height}";
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeMessage { public nint Hwnd; public uint Message; public nint WParam, LParam; public uint Time; public NativePoint Point; }

[StructLayout(LayoutKind.Sequential)]
internal struct MouseHookData { public NativePoint Point; public uint MouseData, Flags, Time; public nint Extra; }

[StructLayout(LayoutKind.Sequential)]
internal struct KeyboardHookData { public uint VirtualKey, ScanCode, Flags, Time; public nint Extra; }

[StructLayout(LayoutKind.Explicit, Size = 40)]
internal struct MouseInput
{
    [FieldOffset(0)] public uint Type;
    [FieldOffset(8)] public int Dx;
    [FieldOffset(12)] public int Dy;
    [FieldOffset(16)] public uint MouseData;
    [FieldOffset(20)] public uint Flags;
    [FieldOffset(24)] public uint Time;
    [FieldOffset(32)] public nint Extra;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct WindowClass
{
    public uint Style;
    public delegate* unmanaged<nint, uint, nint, nint, nint> Procedure;
    public int ClassExtra, WindowExtra;
    public nint Instance, Icon, Cursor, Background;
    public char* MenuName, ClassName;
}

internal static unsafe partial class Native
{
    public const int SwHide = 0, SwShowNormal = 1, SwMinimize = 6, SwShowMinNoActive = 7, SwShowNoActivate = 4, SwRestore = 9, SwMaximize = 3;
    public const uint WmClose = 0x0010, WmCommand = 0x0111, WmApp = 0x8000, WmGetText = 0x000D, WmGetTextLength = 0x000E;

    [StructLayout(LayoutKind.Sequential)]
    public struct LaunchStartupInfo
    {
        public int cb; public nint lpReserved, lpDesktop, lpTitle;
        public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
        public short wShowWindow, cbReserved2; public nint lpReserved2, hStdInput, hStdOutput, hStdError;
    }
    [StructLayout(LayoutKind.Sequential)] public struct LaunchProcessInformation { public nint hProcess, hThread; public int dwProcessId, dwThreadId; }
    [LibraryImport("kernel32.dll", EntryPoint = "CreateProcessW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool CreateLaunchProcess(string? application, char[] commandLine, nint processAttributes, nint threadAttributes,
        [MarshalAs(UnmanagedType.Bool)] bool inherit, uint flags, nint environment, string? directory, ref LaunchStartupInfo startup, out LaunchProcessInformation information);
    [LibraryImport("kernel32.dll", EntryPoint = "CloseHandle")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool CloseLaunchHandle(nint handle);
    [LibraryImport("user32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] public static partial bool AttachThreadInput(uint attach, uint to, [MarshalAs(UnmanagedType.Bool)] bool doAttach);
    [LibraryImport("user32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] public static partial bool LockSetForegroundWindow(uint code);
    [LibraryImport("user32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] public static partial bool AllowSetForegroundWindow(uint process);
    [LibraryImport("user32.dll")] public static partial nint GetForegroundWindow();
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool SetForegroundWindow(nint hwnd);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool GetCursorPos(out NativePoint point);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool SetCursorPos(int x, int y);
    [LibraryImport("user32.dll")] public static partial uint GetWindowThreadProcessId(nint hwnd, out uint processId);
    [LibraryImport("user32.dll", EntryPoint = "GetWindowTextW")] private static partial int GetWindowTextRaw(nint hwnd, char* text, int count);
    [LibraryImport("user32.dll", EntryPoint = "GetClassNameW")] private static partial int GetClassNameRaw(nint hwnd, char* text, int count);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool IsWindowVisible(nint hwnd);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool IsWindow(nint hwnd);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool IsIconic(nint hwnd);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool ShowWindow(nint hwnd, int command);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool GetWindowRect(nint hwnd, out NativeRect rect);
    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool PostMessage(nint hwnd, uint message, nint wParam, nint lParam);
    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")] public static partial nint SendMessage(nint hwnd, uint message, nint wParam, nint lParam);
    [LibraryImport("user32.dll", EntryPoint = "SendMessageTimeoutW")] public static partial nint SendMessageTimeout(nint hwnd, uint message, nint wParam, nint lParam, uint flags, uint timeout, out nint result);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] private static partial bool EnumWindows(delegate* unmanaged<nint, nint, int> callback, nint parameter);
    [LibraryImport("user32.dll")] public static partial nint GetDlgItem(nint parent, int id);
    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] public static partial nint GetWindowLongPtr(nint hwnd, int index);
    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] public static partial nint SetWindowLongPtr(nint hwnd, int index, nint value);
    [LibraryImport("user32.dll")] public static partial nint GetWindow(nint hwnd, uint command);
    [LibraryImport("user32.dll")] public static partial uint SendInput(uint count, MouseInput* inputs, int size);
    [LibraryImport("user32.dll")] public static partial void mouse_event(uint flags, int x, int y, uint data, nint extra);
    [LibraryImport("user32.dll")] public static partial void keybd_event(byte key, byte scan, uint flags, nint extra);
    [LibraryImport("user32.dll", EntryPoint = "SetWindowsHookExW")] public static partial nint SetWindowsHookEx(int id, delegate* unmanaged<int, nint, nint, nint> procedure, nint module, uint thread);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool UnhookWindowsHookEx(nint hook);
    [LibraryImport("user32.dll")] public static partial nint CallNextHookEx(nint hook, int code, nint wParam, nint lParam);
    [LibraryImport("user32.dll")] public static partial nint SetWinEventHook(uint min, uint max, nint module, delegate* unmanaged<nint, uint, nint, int, int, uint, uint, void> procedure, uint process, uint thread, uint flags);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool UnhookWinEvent(nint hook);
    [LibraryImport("user32.dll", EntryPoint = "GetMessageW")] public static partial int GetMessage(out NativeMessage message, nint hwnd, uint min, uint max);
    [LibraryImport("user32.dll", EntryPoint = "PeekMessageW")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool PeekMessage(out NativeMessage message, nint hwnd, uint min, uint max, uint remove);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool TranslateMessage(in NativeMessage message);
    [LibraryImport("user32.dll", EntryPoint = "DispatchMessageW")] public static partial nint DispatchMessage(in NativeMessage message);
    [LibraryImport("user32.dll", EntryPoint = "PostThreadMessageW")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool PostThreadMessage(uint thread, uint message, nint wParam, nint lParam);
    [LibraryImport("user32.dll")] public static partial void PostQuitMessage(int code);
    [LibraryImport("user32.dll", EntryPoint = "RegisterClassW")] public static partial ushort RegisterClass(in WindowClass windowClass);
    [LibraryImport("user32.dll", EntryPoint = "CreateWindowExW", StringMarshalling = StringMarshalling.Utf16)] public static partial nint CreateWindowEx(uint exStyle, string className, string? text, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint parameter);
    [LibraryImport("user32.dll", EntryPoint = "DefWindowProcW")] public static partial nint DefWindowProc(nint hwnd, uint message, nint wParam, nint lParam);
    [LibraryImport("user32.dll", EntryPoint = "SetWindowTextW", StringMarshalling = StringMarshalling.Utf16)][return: MarshalAs(UnmanagedType.Bool)] public static partial bool SetWindowText(nint hwnd, string text);
    [LibraryImport("user32.dll")] public static partial nint CreateMenu();
    [LibraryImport("user32.dll")] public static partial nint CreatePopupMenu();
    [LibraryImport("user32.dll", EntryPoint = "AppendMenuW", StringMarshalling = StringMarshalling.Utf16)][return: MarshalAs(UnmanagedType.Bool)] public static partial bool AppendMenu(nint menu, uint flags, nint id, string text);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool SetMenu(nint hwnd, nint menu);
    [LibraryImport("user32.dll", EntryPoint = "LoadCursorW")] public static partial nint LoadCursor(nint instance, nint name);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool SetProcessDpiAwarenessContext(nint context);
    [LibraryImport("gdi32.dll")] public static partial nint GetStockObject(int id);
    [LibraryImport("kernel32.dll", EntryPoint = "GetModuleHandleW")] public static partial nint GetModuleHandle(nint name);
    [LibraryImport("kernel32.dll")] public static partial uint GetCurrentThreadId();
    [LibraryImport("kernel32.dll", EntryPoint = "CreateJobObjectW")] public static partial nint CreateJobObject(nint attributes, nint name);
    [LibraryImport("kernel32.dll")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool SetInformationJobObject(nint job, int infoClass, void* info, uint length);
    [LibraryImport("kernel32.dll")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool AssignProcessToJobObject(nint job, nint process);
    [LibraryImport("kernel32.dll")] public static partial nint GetCurrentProcess();

    public static string WindowText(nint hwnd)
    {
        var buffer = stackalloc char[512];
        var length = GetWindowTextRaw(hwnd, buffer, 512);
        return new string(buffer, 0, Math.Max(0, length));
    }

    public static string ClassName(nint hwnd)
    {
        var buffer = stackalloc char[256];
        var length = GetClassNameRaw(hwnd, buffer, 256);
        return new string(buffer, 0, Math.Max(0, length));
    }

    /// <summary>Text of a control in another process (WM_GETTEXT is marshalled by Windows for standard controls).</summary>
    public static string ControlText(nint hwnd)
    {
        if (SendMessageTimeout(hwnd, WmGetTextLength, 0, 0, 0x2, 2000, out var length) == 0) return "";
        var buffer = new char[(int)length + 2];
        fixed (char* pointer = buffer)
        {
            if (SendMessageTimeout(hwnd, WmGetText, buffer.Length, (nint)pointer, 0x2, 2000, out var copied) == 0) return "";
            return new string(pointer, 0, (int)copied);
        }
    }

    public static uint ProcessOf(nint hwnd)
    {
        _ = GetWindowThreadProcessId(hwnd, out var process);
        return process;
    }

    static List<nint>? enumerated;

    [UnmanagedCallersOnly]
    static int EnumCallback(nint hwnd, nint parameter)
    {
        enumerated?.Add(hwnd);
        return 1;
    }

    /// <summary>Top-level windows in z-order (topmost first).</summary>
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] private static partial bool EnumChildWindows(nint parent, delegate* unmanaged<nint, nint, int> callback, nint state);
    /// <summary>The child windows of a window, all levels.</summary>
    public static List<nint> ChildWindows(nint parent)
    {
        lock (typeof(Native))
        {
            enumerated = [];
            EnumChildWindows(parent, &EnumCallback, 0);
            var result = enumerated;
            enumerated = null;
            return result;
        }
    }

    public static List<nint> TopLevelWindows()
    {
        lock (typeof(Native))
        {
            enumerated = [];
            EnumWindows(&EnumCallback, 0);
            var result = enumerated;
            enumerated = null;
            return result;
        }
    }

    /// <summary>Gives the foreground to a window of this bench outside any measured trial: an ALT press lets Windows
    /// accept SetForegroundWindow from a process that is not in front (the documented foreground lock rule).</summary>
    public static bool BringOwnWindowToFront(nint hwnd)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            if (GetForegroundWindow() == hwnd) return true;
            keybd_event(0x12, 0, 0, 0);
            keybd_event(0x12, 0, 2, 0);
            SetForegroundWindow(hwnd);
            Thread.Sleep(100);
        }
        return GetForegroundWindow() == hwnd;
    }

    /// <summary>Bounds the bench and every process it starts (MCP servers, apps) to half of the machine's processors.</summary>
    public static bool LimitToHalfTheProcessors()
    {
        var job = CreateJobObject(0, 0);
        if (job == 0) return false;
        // JOBOBJECT_CPU_RATE_CONTROL_INFORMATION: enable (1) + hard cap (4), rate in 1/100 of a percent.
        var info = stackalloc uint[2];
        info[0] = 0x1 | 0x4;
        info[1] = 5000;
        return SetInformationJobObject(job, 15, info, 8) && AssignProcessToJobObject(job, GetCurrentProcess());
    }

    /// <summary>Preflight of the sandbox session: does real input reach a window? (A left click by SendInput at the
    /// current cursor position.) Without it, the tools that use the real mouse could not be measured fairly.</summary>
    public static uint ClickHere()
    {
        var inputs = stackalloc MouseInput[2];
        inputs[0] = new MouseInput { Type = 0, Flags = 0x0002 };
        inputs[1] = new MouseInput { Type = 0, Flags = 0x0004 };
        return SendInput(2, inputs, sizeof(MouseInput));
    }

    public static string Describe(nint hwnd)
    {
        if (hwnd == 0) return "(none)";
        var process = ProcessOf(hwnd);
        string name;
        try { using var p = System.Diagnostics.Process.GetProcessById((int)process); name = p.ProcessName; }
        catch (ArgumentException) { name = "?"; }
        return $"{name}: {WindowText(hwnd)} [{ClassName(hwnd)}]";
    }

}
