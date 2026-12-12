# AGENTS.md

- **Plugin Registration**: Loaded via `C:\Users\helge\.gemini\config\plugins.json` (`entries` -> `path: "L:/Dropbox/Prog/antigravity"`, `include_only: ["antigravity-GUI-viewer"]`). Do not create a directory junction in `C:\Users\helge\.gemini\config\plugins\`.
- **GMD Relationship**: `C:\Users\helge\.gemini\config\plugins\GMD - Global Agents-md` delegates Rules 17, 18, and 22 to this plugin; hooks (`PreInvocation`, `Stop`) live only in `hooks.json` here.
- **`exebox` Job Object Quirk**: Antigravity's Windows `exebox` Job Object disallows `CREATE_BREAKAWAY_FROM_JOB` and terminates all child processes when a non-daemon `run_command` exits. Always invoke `scripts\start-visible.ps1` with `-NoConsole -Wait` and `IsDaemon: true` to keep GUI windows alive.
- **PowerShell 5.1 `Add-Type` (C# 5)**: `scripts\VisibleProcess.psm1` compiles `scripts\NativeDesktopLauncher.cs` at runtime via PowerShell 5.1 `Add-Type` (C# 5). Avoid C# 6+ syntax (`$"..."`, `Marshal.SizeOf<T>()`).
- **Build & Git**: `scripts\check-exebox-windows.exe` and `scripts\switch-exebox-desktop.exe` are gitignored; run `scripts\build.ps1` (`.NET Framework 4.x` `csc.exe`) after cloning or editing `.cs` files.
- **Dropbox Path**: Repo resides on `L:\Dropbox\Prog\antigravity\antigravity-GUI-viewer`; rebuilding `.exe` files while Dropbox syncs or `PreInvocation` hooks run can trigger transient file locks.
- **Minimized Launch**: `-Minimized` uses `SW_SHOWMINNOACTIVE` (`7`) so it does not steal focus; keep the 6-arg `StartOnDesktop` overload for backward compatibility.
