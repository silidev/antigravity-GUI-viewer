using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace AntigravityGuiViewer {
    public static class NativeDesktopLauncher {
        private const int STARTF_USESHOWWINDOW = 0x00000001;
        private const short SW_SHOWNORMAL = 1;
        private const short SW_SHOWMINNOACTIVE = 7;
        private const uint CREATE_NEW_CONSOLE = 0x00000010;
        private const uint CREATE_NEW_PROCESS_GROUP = 0x00000200;
        private const uint CREATE_NO_WINDOW = 0x08000000;
        private const uint CREATE_BREAKAWAY_FROM_JOB = 0x01000000;
        private const uint INFINITE = 0xFFFFFFFF;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct STARTUPINFO {
            public int cb;
            public string lpReserved;
            public string lpDesktop;
            public string lpTitle;
            public int dwX;
            public int dwY;
            public int dwXSize;
            public int dwYSize;
            public int dwXCountChars;
            public int dwYCountChars;
            public int dwFillAttribute;
            public int dwFlags;
            public short wShowWindow;
            public short cbReserved2;
            public IntPtr lpReserved2;
            public IntPtr hStdInput;
            public IntPtr hStdOutput;
            public IntPtr hStdError;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROCESS_INFORMATION {
            public IntPtr hProcess;
            public IntPtr hThread;
            public int dwProcessId;
            public int dwThreadId;
        }

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CreateProcessW(
            string lpApplicationName,
            string lpCommandLine,
            IntPtr lpProcessAttributes,
            IntPtr lpThreadAttributes,
            bool bInheritHandles,
            uint dwCreationFlags,
            IntPtr lpEnvironment,
            string lpCurrentDirectory,
            ref STARTUPINFO lpStartupInfo,
            out PROCESS_INFORMATION lpProcessInformation);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetExitCodeProcess(IntPtr hProcess, out uint lpExitCode);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        public static int StartOnDesktop(
            string commandLine,
            string workingDirectory,
            string desktop,
            bool noConsole,
            bool wait,
            out int exitCode) {
            return StartOnDesktop(commandLine, workingDirectory, desktop, noConsole, wait, false, out exitCode);
        }

        public static int StartOnDesktop(
            string commandLine,
            string workingDirectory,
            string desktop,
            bool noConsole,
            bool wait,
            bool minimized,
            out int exitCode) {
            exitCode = 0;
            var si = new STARTUPINFO();
            si.cb = Marshal.SizeOf(typeof(STARTUPINFO));
            si.lpDesktop = string.IsNullOrEmpty(desktop) ? null : desktop;
            si.dwFlags = STARTF_USESHOWWINDOW;
            si.wShowWindow = minimized ? SW_SHOWMINNOACTIVE : SW_SHOWNORMAL;

            uint flags = noConsole ? CREATE_NO_WINDOW : CREATE_NEW_CONSOLE;
            uint detachFlags = wait ? flags : (flags | CREATE_BREAKAWAY_FROM_JOB | CREATE_NEW_PROCESS_GROUP);
            PROCESS_INFORMATION pi;
            bool created = CreateProcessW(
                null,
                commandLine,
                IntPtr.Zero,
                IntPtr.Zero,
                false,
                detachFlags,
                IntPtr.Zero,
                workingDirectory,
                ref si,
                out pi);

            if (!created && !wait) {
                created = CreateProcessW(
                    null,
                    commandLine,
                    IntPtr.Zero,
                    IntPtr.Zero,
                    false,
                    flags,
                    IntPtr.Zero,
                    workingDirectory,
                    ref si,
                    out pi);
            }

            if (!created) {
                int err = Marshal.GetLastWin32Error();
                throw new Win32Exception(err, string.Format("CreateProcessW failed (Win32 error {0}) for command: {1}", err, commandLine));
            }

            try {
                if (wait) {
                    WaitForSingleObject(pi.hProcess, INFINITE);
                    uint rawExit;
                    if (GetExitCodeProcess(pi.hProcess, out rawExit)) {
                        exitCode = unchecked((int)rawExit);
                    }
                }
                return pi.dwProcessId;
            } finally {
                if (pi.hThread != IntPtr.Zero) CloseHandle(pi.hThread);
                if (pi.hProcess != IntPtr.Zero) CloseHandle(pi.hProcess);
            }
        }
    }
}
