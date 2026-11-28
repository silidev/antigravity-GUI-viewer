using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

public static class SwitchExeboxDesktop
{
    public static int Main(string[] args)
    {
        int timeoutSeconds = 0;
        bool listOnly = false;
        bool overlayMode = false;
        bool pickFirst = false;
        bool waitOverlay = false;
        string targetDesktop = null;

        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i];
            if (a == "--help" || a == "-h") { PrintHelp(); return 0; }
            if (a == "--list" || a == "-l") { listOnly = true; continue; }
            if (a == "--first" || a == "-f") { pickFirst = true; continue; }
            if (a == "--wait" || a == "-w") { waitOverlay = true; continue; }
            if (a == "--overlay") { overlayMode = true; continue; }
            if (a == "--timeout" && i + 1 < args.Length)
            {
                if (!int.TryParse(args[++i], out timeoutSeconds) || timeoutSeconds < 5)
                {
                    Console.Error.WriteLine("Invalid --timeout value (must be integer >= 5).");
                    return 2;
                }
                continue;
            }
            if (!a.StartsWith("-") && targetDesktop == null)
            {
                targetDesktop = a;
                continue;
            }
            Console.Error.WriteLine("Unknown argument: " + a);
            return 2;
        }

        if (overlayMode)
        {
            Application.EnableVisualStyles();
            Application.Run(new OverlayForm(targetDesktop ?? "exebox", timeoutSeconds));
            return 0;
        }

        List<string> desktops = DesktopSwitchNative.ListExeboxDesktops();
        if (listOnly)
        {
            foreach (string d in desktops) Console.WriteLine(d);
            return 0;
        }

        if (pickFirst)
        {
            if (desktops.Count == 0)
            {
                Console.Error.WriteLine("No exebox-* desktops found.");
                return 1;
            }
            targetDesktop = desktops[0];
        }

        if (string.IsNullOrEmpty(targetDesktop))
        {
            Console.Error.WriteLine("Usage: switch-exebox-desktop.exe <exebox-desktop-name> [--timeout <sec>] [--wait] | --first | --list");
            return 2;
        }

        if (!desktops.Exists(d => string.Equals(d, targetDesktop, StringComparison.OrdinalIgnoreCase)))
        {
            Console.Error.WriteLine("Desktop not found: " + targetDesktop);
            return 1;
        }

        string exePath = Assembly.GetExecutingAssembly().Location;
        string overlayArgs = timeoutSeconds > 0
            ? string.Format("--overlay \"{0}\" --timeout {1}", targetDesktop, timeoutSeconds)
            : string.Format("--overlay \"{0}\"", targetDesktop);
        int err;
        if (!DesktopSwitchNative.SpawnOnDesktop(exePath, overlayArgs, targetDesktop, false, out err))
        {
            Console.Error.WriteLine("Failed to spawn return overlay on " + targetDesktop + " (err=" + err + ").");
            return 1;
        }

        Thread.Sleep(250);
        if (!DesktopSwitchNative.SwitchToDesktop(targetDesktop, out err))
        {
            Console.Error.WriteLine("SwitchDesktop failed (err=" + err + ").");
            return 1;
        }
        if (waitOverlay)
        {
            // Keep parent alive when invoked inside a job-object sandbox (e.g. exebox).
            while (true)
            {
                var procs = System.Diagnostics.Process.GetProcessesByName("switch-exebox-desktop");
                if (procs.Length <= 1) break;
                Thread.Sleep(500);
            }
        }
        return 0;
    }

    private static void PrintHelp()
    {
        Console.WriteLine("Usage: switch-exebox-desktop.exe <exebox-desktop-name> [--timeout <sec>] [--wait]");
        Console.WriteLine("       switch-exebox-desktop.exe --first [--timeout <sec>] [--wait]");
        Console.WriteLine("       switch-exebox-desktop.exe --list");
    }

    private sealed class OverlayForm : Form
    {
        private const int HotkeyId = 1;
        private int remaining;
        private readonly Label statusLabel;
        private readonly System.Windows.Forms.Timer timer;
        private readonly string deskName;

        public OverlayForm(string desktopName, int timeoutSeconds)
        {
            deskName = desktopName;
            remaining = timeoutSeconds;
            Text = "Exebox Desktop Switcher";
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            TopMost = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(580, 50);
            Location = new Point((Screen.PrimaryScreen.WorkingArea.Width - Width) / 2, 8);
            BackColor = Color.FromArgb(30, 30, 34);
            ForeColor = Color.White;

            statusLabel = new Label
            {
                AutoSize = false,
                Size = new Size(380, 32),
                Location = new Point(12, 9),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular)
            };
            var backBtn = new Button
            {
                Text = "Return to Default",
                Size = new Size(170, 32),
                Location = new Point(398, 9),
                BackColor = Color.FromArgb(0, 120, 212),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            backBtn.Click += delegate { ReturnToDefault(); };
            Controls.Add(statusLabel);
            Controls.Add(backBtn);

            timer = new System.Windows.Forms.Timer { Interval = 1000 };
            timer.Tick += delegate
            {
                remaining--;
                UpdateText();
                if (remaining <= 0) ReturnToDefault();
            };
            UpdateText();
            if (remaining > 0) timer.Start();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DesktopSwitchNative.RegisterHotKey(Handle, HotkeyId,
                DesktopSwitchNative.MOD_CONTROL | DesktopSwitchNative.MOD_ALT | DesktopSwitchNative.MOD_SHIFT,
                DesktopSwitchNative.VK_D);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            DesktopSwitchNative.UnregisterHotKey(Handle, HotkeyId);
            timer.Stop();
            base.OnFormClosing(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == DesktopSwitchNative.WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
            {
                ReturnToDefault();
                return;
            }
            base.WndProc(ref m);
        }

        private void UpdateText()
        {
            statusLabel.Text = remaining > 0
                ? string.Format("{0} | Auto-return: {1}s | Ctrl+Alt+Shift+D", deskName, remaining)
                : string.Format("{0} | Hotkey: Ctrl+Alt+Shift+D", deskName);
        }

        private void ReturnToDefault()
        {
            int err;
            DesktopSwitchNative.SwitchToDesktop("Default", out err);
            Close();
        }
    }
}
