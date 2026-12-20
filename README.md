# Antigravity GUI Viewer

An Antigravity plugin and Windows CLI toolkit for handling GUI applications spawned inside Antigravity's hidden `WinSta0\exebox-*` command sandbox desktops.

## Why This Exists

On Windows, Antigravity executes sandboxed commands (`exebox`) on isolated hidden desktops (`WinSta0\exebox-*`) inside Session `1`. When a command launches a GUI window, confirmation dialog, or interactive tool (such as `git difftool` / WinMerge), it opens off-screen on that hidden desktop—invisible to the user while continuing to consume resources or wait for input.

**Antigravity GUI Viewer** solves this in two ways:
1. **Detect & Switch (`check-exebox-windows.exe` + `switch-exebox-desktop.exe`)**: Automatically detects hidden GUI windows via Antigravity `PreInvocation` and `Stop` hooks, warns the agent/user, and lets you switch into the hidden `exebox-*` desktop with a floating **"Return to Default"** overlay (or `Ctrl+Alt+Shift+D` hotkey).
2. **Launch Visibly (`Start-VisibleProcess` / `start-visible.ps1`)**: Launches GUI apps and console wrappers directly on `WinSta0\Default` so they appear on your normal desktop immediately.

## Installation

1. Clone or copy this repository into your Antigravity plugins directory (for example `%USERPROFILE%\.gemini\config\plugins\antigravity-GUI-viewer`).
2. Build the executables using the built-in Windows .NET Framework compiler (no extra SDK required):
   ```powershell
   .\scripts\build.ps1
   ```
   *(Alternatively, download `check-exebox-windows.exe` and `switch-exebox-desktop.exe` from GitHub Releases and place them in `scripts\`.)*

## Usage

### Switch to a Hidden `exebox-*` Desktop
```powershell
# List active exebox-* desktops
.\scripts\switch-exebox-desktop.exe --list

# Switch to the first exebox-* desktop and keep the overlay open until you return
.\scripts\switch-exebox-desktop.exe --first --wait

# Switch to a specific desktop with an auto-return countdown (in seconds, >= 5)
.\scripts\switch-exebox-desktop.exe exebox-1234 --timeout 30 --wait
```
While viewing the hidden desktop, click **Return to Default** in the top overlay bar or press `Ctrl+Alt+Shift+D` to switch back to `WinSta0\Default`.

### Launch a GUI App Visibly on `WinSta0\Default`
```powershell
# Direct GUI application (use -Wait when running inside an exebox Job Object so it isn't killed on command exit)
.\scripts\start-visible.ps1 -NoConsole -Wait notepad.exe

# Console wrapper spawning a GUI child (suppresses empty console, waits for GUI close)
.\scripts\start-visible.ps1 -NoConsole -Wait git difftool --dir-diff
```
Or import the PowerShell module directly:
```powershell
Import-Module .\scripts\VisibleProcess.psm1
Start-VisibleProcess notepad.exe
```

## Running Tests

```powershell
.\scripts\build.ps1
.\tests\CheckExeboxWindows.Tests.ps1
.\tests\SwitchExeboxDesktop.Tests.ps1
.\tests\VisibleProcess.Tests.ps1
```

## License

MIT — see [LICENSE](LICENSE).

## More Antigravity Tools

This project is part of [agyTools](https://github.com/silidev/agyTools) — a collection of tools and plugins for Google Antigravity. Check out the full list there for more utilities.
- Searchable web catalog: [silidev.github.io](https://silidev.github.io/#antigravity)
