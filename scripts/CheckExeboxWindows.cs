using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

public static class CheckExeboxWindows
{
    private delegate bool EnumDesktopsDelegate(string lpszDesktop, IntPtr lParam);
    private delegate bool EnumWindowsDelegate(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetProcessWindowStation();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumDesktops(IntPtr hwinsta, EnumDesktopsDelegate lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern IntPtr OpenDesktop(string lpszDesktop, uint dwFlags, bool fInherit, uint dwDesiredAccess);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool CloseDesktop(IntPtr hDesktop);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumDesktopWindows(IntPtr hDesktop, EnumWindowsDelegate lpfn, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    private const uint DESKTOP_READOBJECTS = 0x0001;
    private const uint DESKTOP_ENUMERATE = 0x0040;

    private sealed class WindowGroup
    {
        public string Desktop;
        public uint Pid;
        public string ProcessName;
        public List<string> Titles = new List<string>();
    }

    public static int Main(string[] args)
    {
        try
        {
            bool isStopMode = Array.IndexOf(args, "--stop") >= 0;
            if (isStopMode && !ShouldRunStopHook(ReadStdinIfRedirected()))
            {
                Console.Write("{}");
                return 0;
            }

            List<WindowGroup> groups = FindVisibleExeboxWindows();
            if (groups.Count == 0)
            {
                Console.Write("{}");
                return 0;
            }

            string warning = BuildWarningMessage(groups);
            if (isStopMode)
            {
                Console.Write("{\"decision\":\"continue\",\"reason\":\"");
                Console.Write(EscapeJson(warning));
                Console.Write("\"}");
            }
            else
            {
                Console.Write("{\"injectSteps\":[{\"ephemeralMessage\":\"");
                Console.Write(EscapeJson(warning));
                Console.Write("\"}]}");
            }
            return 0;
        }
        catch
        {
            Console.Write("{}");
            return 0;
        }
    }

    private static string ReadStdinIfRedirected()
    {
        if (!Console.IsInputRedirected) return string.Empty;
        return Console.In.ReadToEnd() ?? string.Empty;
    }

    private static bool ShouldRunStopHook(string stdinJson)
    {
        if (string.IsNullOrEmpty(stdinJson)) return true;
        if (stdinJson.IndexOf("\"continuationActive\":true", StringComparison.OrdinalIgnoreCase) >= 0 ||
            stdinJson.IndexOf("\"continuationActive\": true", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return false;
        }
        int idx = stdinJson.IndexOf("\"terminationReason\"", StringComparison.OrdinalIgnoreCase);
        if (idx >= 0)
        {
            int colon = stdinJson.IndexOf(':', idx);
            int q1 = colon >= 0 ? stdinJson.IndexOf('"', colon + 1) : -1;
            int q2 = q1 >= 0 ? stdinJson.IndexOf('"', q1 + 1) : -1;
            if (q1 >= 0 && q2 > q1)
            {
                string reason = stdinJson.Substring(q1 + 1, q2 - q1 - 1);
                if (!string.Equals(reason, "NO_TOOL_CALL", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
        }
        return true;
    }

    private static string BuildWarningMessage(List<WindowGroup> groups)
    {
        var msg = new StringBuilder();
        msg.Append("WARNING: Hidden GUI window(s) detected on WinSta0\\exebox-* desktop(s) (invisible to the user and consuming resources): ");
        for (int i = 0; i < groups.Count; i++)
        {
            WindowGroup g = groups[i];
            if (i > 0) msg.Append("; ");
            string titles = g.Titles.Count > 0 ? string.Join(" | ", g.Titles.ToArray()) : "<untitled>";
            msg.AppendFormat("[{0}] pid={1} ({2}): {3}", g.Desktop, g.Pid, g.ProcessName, titles);
        }
        msg.Append(". Aggressively warn the user about these hidden windows and offer to switch to that hidden desktop (switch-exebox-desktop.exe <desktop> --wait, no automatic timeout), kill them, or relaunch them visibly with Start-VisibleProcess.");
        return msg.ToString();
    }

    private static List<WindowGroup> FindVisibleExeboxWindows()
    {
        var results = new List<WindowGroup>();
        IntPtr hwinsta = GetProcessWindowStation();
        if (hwinsta == IntPtr.Zero) return results;

        var desktops = new List<string>();
        EnumDesktops(hwinsta, delegate(string name, IntPtr lParam)
        {
            if (name != null && name.StartsWith("exebox", StringComparison.OrdinalIgnoreCase))
            {
                desktops.Add(name);
            }
            return true;
        }, IntPtr.Zero);

        foreach (string desk in desktops)
        {
            IntPtr hDesk = OpenDesktop(desk, 0, false, DESKTOP_READOBJECTS | DESKTOP_ENUMERATE);
            if (hDesk == IntPtr.Zero) continue;

            var byPid = new Dictionary<uint, WindowGroup>();
            try
            {
                EnumDesktopWindows(hDesk, delegate(IntPtr hWnd, IntPtr lParam)
                {
                    if (!IsWindowVisible(hWnd)) return true;

                    uint pid;
                    GetWindowThreadProcessId(hWnd, out pid);
                    if (pid == 0) return true;

                    WindowGroup group;
                    if (!byPid.TryGetValue(pid, out group))
                    {
                        string procName = "?";
                        try { procName = Process.GetProcessById((int)pid).ProcessName; } catch { }
                        group = new WindowGroup { Desktop = desk, Pid = pid, ProcessName = procName };
                        byPid[pid] = group;
                        results.Add(group);
                    }

                    var sb = new StringBuilder(256);
                    GetWindowText(hWnd, sb, sb.Capacity);
                    string title = sb.ToString().Trim();
                    if (title.Length > 0 && !group.Titles.Contains(title))
                    {
                        group.Titles.Add(title);
                    }
                    return true;
                }, IntPtr.Zero);
            }
            finally
            {
                CloseDesktop(hDesk);
            }
        }
        return results;
    }

    private static string EscapeJson(string s)
    {
        var sb = new StringBuilder(s.Length + 16);
        foreach (char c in s)
        {
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case '"': sb.Append("\\\""); break;
                case '\r': sb.Append("\\r"); break;
                case '\n': sb.Append("\\n"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < ' ') sb.AppendFormat("\\u{0:x4}", (int)c);
                    else sb.Append(c);
                    break;
            }
        }
        return sb.ToString();
    }
}
