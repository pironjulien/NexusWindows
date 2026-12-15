// Win32 calls added for the suites beyond the comparison (13/12/2026): a medium-integrity child process with redirected
// standard streams (the elevated suite: an engine below the apps' integrity level, as on a PC with UAC), the synthetic
// pen of the pen probe, the cursor's visibility, and the integrity level of a process.
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace NexusCompare;

[StructLayout(LayoutKind.Explicit, Size = 96)]
internal struct PointerInfo
{
    [FieldOffset(0)] public int Type;
    [FieldOffset(4)] public uint Id;
    [FieldOffset(8)] public uint Frame;
    [FieldOffset(12)] public uint Flags;
    [FieldOffset(16)] public nint Device;
    [FieldOffset(24)] public nint Target;
    [FieldOffset(32)] public NativePoint Pixel;
    [FieldOffset(40)] public NativePoint Himetric;
    [FieldOffset(48)] public NativePoint PixelRaw;
    [FieldOffset(56)] public NativePoint HimetricRaw;
    [FieldOffset(64)] public uint Time;
    [FieldOffset(68)] public uint History;
    [FieldOffset(72)] public int InputData;
    [FieldOffset(76)] public uint KeyStates;
    [FieldOffset(80)] public ulong Performance;
    [FieldOffset(88)] public int ButtonChange;
}

[StructLayout(LayoutKind.Explicit, Size = 152)]
internal struct PointerTypeInfo
{
    [FieldOffset(0)] public int Type;
    [FieldOffset(8)] public PointerInfo Pointer;
    [FieldOffset(104)] public uint PenFlags;
    [FieldOffset(108)] public uint PenMask;
    [FieldOffset(112)] public uint Pressure;
    [FieldOffset(116)] public uint Rotation;
    [FieldOffset(120)] public int TiltX;
    [FieldOffset(124)] public int TiltY;
}

[StructLayout(LayoutKind.Sequential)]
internal struct CursorInfo { public int Size; public uint Flags; public nint Cursor; public NativePoint Point; }

internal static unsafe partial class Native
{
    [LibraryImport("user32.dll")] public static partial nint CreateSyntheticPointerDevice(int type, uint count, int feedback);
    [LibraryImport("user32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] public static partial bool InjectSyntheticPointerInput(nint device, PointerTypeInfo* info, uint count);
    [LibraryImport("user32.dll")] public static partial void DestroySyntheticPointerDevice(nint device);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] public static partial bool GetCursorInfo(ref CursorInfo info);
    [LibraryImport("user32.dll")] public static partial nint WindowFromPoint(NativePoint point);
    [LibraryImport("user32.dll")] public static partial nint GetAncestor(nint hwnd, uint flags);
    [LibraryImport("dwmapi.dll")] private static partial int DwmGetWindowAttribute(nint hwnd, int attribute, out int value, int size);
    public static bool IsCloaked(nint hwnd) => DwmGetWindowAttribute(hwnd, 14 /* DWMWA_CLOAKED */, out var cloaked, 4) == 0 && cloaked != 0;

    [LibraryImport("advapi32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static partial bool OpenProcessToken(nint process, uint access, out nint token);
    [LibraryImport("advapi32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static partial bool DuplicateTokenEx(nint token, uint access, nint attributes, int level, int type, out nint duplicate);
    [LibraryImport("advapi32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static partial bool SetTokenInformation(nint token, int infoClass, void* info, int length);
    [LibraryImport("advapi32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static partial bool GetTokenInformation(nint token, int infoClass, void* info, int length, out int returned);
    [LibraryImport("advapi32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)][return: MarshalAs(UnmanagedType.Bool)] private static partial bool ConvertStringSidToSidW(string sid, out nint result);
    [LibraryImport("advapi32.dll")] private static partial nint GetSidSubAuthority(nint sid, uint index);
    [LibraryImport("advapi32.dll")] private static partial nint GetSidSubAuthorityCount(nint sid);
    [LibraryImport("advapi32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)][return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CreateProcessAsUserW(nint token, string? application, char* commandLine, nint pa, nint ta, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint flags, nint environment, string? directory, StartupInfoW* startup, ProcessInformation* information);
    [LibraryImport("kernel32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static partial bool CreatePipe(out nint read, out nint write, SecurityAttributes* attributes, uint size);
    [LibraryImport("kernel32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static partial bool SetHandleInformation(nint handle, uint mask, uint flags);
    [LibraryImport("kernel32.dll")][return: MarshalAs(UnmanagedType.Bool)] private static partial bool CloseHandle(nint handle);
    [LibraryImport("kernel32.dll", SetLastError = true)] private static partial nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint pid);

    [StructLayout(LayoutKind.Sequential)] struct SecurityAttributes { public int Length; public nint Descriptor; public int Inherit; }
    [StructLayout(LayoutKind.Sequential)]
    struct StartupInfoW
    {
        public int Size; public nint Reserved, Desktop, Title;
        public uint X, Y, Width, Height, CharsX, CharsY, Fill, Flags; public ushort Show, Reserved2Size; public nint Reserved2, Input, Output, Error;
    }
    [StructLayout(LayoutKind.Sequential)] struct ProcessInformation { public nint Process, Thread; public uint ProcessId, ThreadId; }
    [StructLayout(LayoutKind.Sequential)] struct MandatoryLabel { public nint Sid; public uint Attributes; }

    /// <summary>Integrity level of a process (0x2000 medium, 0x3000 high), or -1 when it cannot be read.</summary>
    public static int IntegrityOf(uint pid)
    {
        var process = pid == 0 ? GetCurrentProcess() : OpenProcess(0x1000, false, pid);
        if (process == 0) return -1;
        try
        {
            if (!OpenProcessToken(process, 0x8, out var token)) return -1;
            try
            {
                var buffer = stackalloc byte[256];
                if (!GetTokenInformation(token, 25, buffer, 256, out _)) return -1;
                var sid = *(nint*)buffer;
                var count = Marshal.ReadByte(GetSidSubAuthorityCount(sid));
                return Marshal.ReadInt32(GetSidSubAuthority(sid, (uint)(count - 1)));
            }
            finally { CloseHandle(token); }
        }
        finally { if (pid != 0) CloseHandle(process); }
    }

    /// <summary>Starts a program at MEDIUM integrity (this account's token, its integrity lowered), with its standard
    /// streams redirected: what a non-elevated AI app runs on a PC with UAC, here inside a sandbox where everything else
    /// runs elevated. Lowering one's own token needs no privilege.</summary>
    [LibraryImport("advapi32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static partial bool SaferCreateLevel(uint scope, uint level, uint openFlags, out nint handle, nint reserved);
    [LibraryImport("advapi32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static partial bool SaferComputeTokenFromLevel(nint level, nint inToken, out nint outToken, uint flags, nint reserved);
    [LibraryImport("advapi32.dll")][return: MarshalAs(UnmanagedType.Bool)] private static partial bool SaferCloseLevel(nint level);

    /// <summary>normalUser: a token without the Administrators group (Windows' "normal user" safer level), as a
    /// non-elevated AI app runs on a PC with UAC: Environment.IsPrivilegedProcess is false in it.</summary>
    public static (uint Pid, Stream Input, Stream Output, Stream Error) StartMedium(string commandLine, string? directory = null, bool normalUser = false)
    {
        if (!OpenProcessToken(GetCurrentProcess(), 0x0002 | 0x0008 | 0x0001 | 0x0080 | 0x0100, out var own)) throw new InvalidOperationException("OpenProcessToken " + Marshal.GetLastWin32Error());
        nint token = 0, sid = 0;
        try
        {
            if (normalUser)
            {
                if (!SaferCreateLevel(2 /* SAFER_SCOPEID_USER */, 0x20000 /* SAFER_LEVELID_NORMALUSER */, 1, out var level, 0)) throw new InvalidOperationException("SaferCreateLevel " + Marshal.GetLastWin32Error());
                try { if (!SaferComputeTokenFromLevel(level, 0, out token, 0, 0)) throw new InvalidOperationException("SaferComputeTokenFromLevel " + Marshal.GetLastWin32Error()); }
                finally { SaferCloseLevel(level); }
            }
            else if (!DuplicateTokenEx(own, 0x02000000, 0, 2, 1, out token)) throw new InvalidOperationException("DuplicateTokenEx " + Marshal.GetLastWin32Error());
            if (!ConvertStringSidToSidW("S-1-16-8192", out sid)) throw new InvalidOperationException("medium SID");
            var label = new MandatoryLabel { Sid = sid, Attributes = 0x20 };
            if (!SetTokenInformation(token, 25, &label, sizeof(MandatoryLabel) + Marshal.ReadByte(sid + 1) * 4 + 8)) throw new InvalidOperationException("SetTokenInformation " + Marshal.GetLastWin32Error());
            static nint Pipe(bool parentWrites, out nint childEnd)
            {
                var attributes = new SecurityAttributes { Length = sizeof(SecurityAttributes), Inherit = 1 };
                if (!CreatePipe(out var read, out var write, &attributes, 0)) throw new InvalidOperationException("CreatePipe " + Marshal.GetLastWin32Error());
                var parentEnd = parentWrites ? write : read;
                childEnd = parentWrites ? read : write;
                SetHandleInformation(parentEnd, 1, 0);
                return parentEnd;
            }
            var input = Pipe(true, out var childInput);
            var output = Pipe(false, out var childOutput);
            var error = Pipe(false, out var childError);
            var startup = new StartupInfoW { Size = sizeof(StartupInfoW), Flags = 0x100, Input = childInput, Output = childOutput, Error = childError };
            ProcessInformation info;
            var line = (commandLine + "\0").ToCharArray();
            fixed (char* text = line)
            {
                if (!CreateProcessAsUserW(token, null, text, 0, 0, true, 0x08000000, 0, directory, &startup, &info))
                    throw new InvalidOperationException("CreateProcessAsUser " + Marshal.GetLastWin32Error());
            }
            CloseHandle(childInput); CloseHandle(childOutput); CloseHandle(childError);
            CloseHandle(info.Thread); CloseHandle(info.Process);
            return (info.ProcessId,
                new FileStream(new SafeFileHandle(input, true), FileAccess.Write, 1),
                new FileStream(new SafeFileHandle(output, true), FileAccess.Read, 1),
                new FileStream(new SafeFileHandle(error, true), FileAccess.Read, 1));
        }
        finally
        {
            CloseHandle(own);
            if (token != 0) CloseHandle(token);
        }
    }
}
