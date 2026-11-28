using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

internal static class DesktopSwitchNative
{
    public const uint DESKTOP_READOBJECTS = 0x0001;
    public const uint DESKTOP_ENUMERATE = 0x0040;
    public const uint DESKTOP_SWITCHDESKTOP = 0x0100;
    public const int WM_HOTKEY = 0x0312;
    public const uint MOD_ALT = 0x0001;
    public const uint MOD_CONTROL = 0x0002;
    public const uint MOD_SHIFT = 0x0004;
    public const uint VK_D = 0x44;

    private delegate bool EnumDesktopsDelegate(string lpszDesktop, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct STARTUPINFO
    {
        public int cb;
        public string lpReserved;
        public string lpDesktop;
        public string lpTitle;
        public int dwX, dwY, dwXSize, dwYSize;
        public int dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
        public short wShowWindow, cbReserved2;
        public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PROCESS_INFORMATION
    {
        public IntPtr hProcess, hThread;
        public int dwProcessId, dwThreadId;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetProcessWindowStation();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumDesktops(IntPtr hwinsta, EnumDesktopsDelegate lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern IntPtr OpenDesktop(string lpszDesktop, uint dwFlags, bool fInherit, uint dwDesiredAccess);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool CloseDesktop(IntPtr hDesktop);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SwitchDesktop(IntPtr hDesktop);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CreateProcess(
        string lpApplicationName, string lpCommandLine, IntPtr lpProcessAttributes,
        IntPtr lpThreadAttributes, bool bInheritHandles, uint dwCreationFlags,
        IntPtr lpEnvironment, string lpCurrentDirectory,
        ref STARTUPINFO lpStartupInfo, out PROCESS_INFORMATION lpProcessInformation);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr hObject);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public static List<string> ListExeboxDesktops()
    {
        var list = new List<string>();
        IntPtr hwinsta = GetProcessWindowStation();
        if (hwinsta == IntPtr.Zero) return list;
        EnumDesktops(hwinsta, delegate(string name, IntPtr lParam)
        {
            if (name != null && name.StartsWith("exebox", StringComparison.OrdinalIgnoreCase))
            {
                list.Add(name);
            }
            return true;
        }, IntPtr.Zero);
        return list;
    }

    public static bool SwitchToDesktop(string desktopName, out int errorCode)
    {
        IntPtr hDesk = OpenDesktop(desktopName, 0, false, DESKTOP_SWITCHDESKTOP);
        if (hDesk == IntPtr.Zero)
        {
            errorCode = Marshal.GetLastWin32Error();
            return false;
        }
        try
        {
            bool ok = SwitchDesktop(hDesk);
            errorCode = ok ? 0 : Marshal.GetLastWin32Error();
            return ok;
        }
        finally
        {
            CloseDesktop(hDesk);
        }
    }

    public static bool SpawnOnDesktop(string exePath, string args, string desktopName, bool waitForExit, out int errorCode)
    {
        var si = new STARTUPINFO();
        si.cb = Marshal.SizeOf(typeof(STARTUPINFO));
        si.lpDesktop = "WinSta0\\" + desktopName;
        PROCESS_INFORMATION pi;
        string cmd = string.Format("\"{0}\" {1}", exePath, args);
        const uint CREATE_NEW_PROCESS_GROUP = 0x00000200;
        const uint CREATE_BREAKAWAY_FROM_JOB = 0x01000000;
        bool ok = CreateProcess(null, cmd, IntPtr.Zero, IntPtr.Zero, false,
            CREATE_BREAKAWAY_FROM_JOB | CREATE_NEW_PROCESS_GROUP,
            IntPtr.Zero, null, ref si, out pi);
        if (!ok)
        {
            ok = CreateProcess(null, cmd, IntPtr.Zero, IntPtr.Zero, false,
                CREATE_NEW_PROCESS_GROUP,
                IntPtr.Zero, null, ref si, out pi);
        }
        if (!ok)
        {
            errorCode = Marshal.GetLastWin32Error();
            return false;
        }
        CloseHandle(pi.hThread);
        if (waitForExit)
        {
            WaitForSingleObject(pi.hProcess, 0xFFFFFFFF);
        }
        CloseHandle(pi.hProcess);
        errorCode = 0;
        return true;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);
}
