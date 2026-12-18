---
name: gui-viewer
description: >-
  Rules for launching visible GUI processes on WinSta0\Default (start-visible.ps1)
  and handling hidden GUI windows detected on WinSta0\exebox-* desktops.
---

# Antigravity GUI Viewer

## 1. Visible Desktop Launch (`WinSta0\Default`)
- Antigravity's Windows command sandbox (`exebox`) runs in Session `1` (`WinSta0`) on an isolated hidden desktop (`WinSta0\exebox-*`), so standard launches (`Start-Process`, `& app.exe`, plain `git difftool`) open invisibly off-screen.
- Whenever launching an external GUI or interactive console window that the user needs to see, target `WinSta0\Default` using `scripts\start-visible.ps1` (or `Start-VisibleProcess` / `open-visible` from `scripts\VisibleProcess.psm1`).
- **Important (`exebox` Job Object):** Antigravity's `exebox` Job Object terminates child processes when a non-daemon `run_command` exits. For GUI apps that should stay open, always pass `-Wait` and run `run_command` with `IsDaemon: true` (or `WaitMsBeforeAsync` if waiting synchronously); add `-Minimized` for any window where the user does not need to interact:
  - Direct GUI app: `.\scripts\start-visible.ps1 -NoConsole -Wait "C:\Path\To\App.exe" "<args>"` (with `IsDaemon: true`)
  - Console wrapper spawning a GUI child (e.g., `git difftool`): `.\scripts\start-visible.ps1 -NoConsole -Wait git difftool --dir-diff` (`-NoConsole` suppresses an empty console box while GUI children inherit `WinSta0\Default`; `-Wait` keeps temporary directories alive until the GUI closes).

## 2. Hidden GUI Windows on `exebox-*` Desktops
- Whenever hidden GUI windows are detected on `WinSta0\exebox-*` desktops (e.g., via the `detect-hidden-exebox-windows` `PreInvocation` or `Stop` hook), **always warn the user clearly** — even if they are old/lingering windows from earlier runs — because they consume system resources and may be waiting for user input.
- Always include a standalone fenced code block containing the ready-to-run full-path switch command (`<plugin_dir>\scripts\switch-exebox-desktop.exe <desktop-name> --wait`) so the user can copy it with one click from the chat UI and run it directly (PowerShell, `cmd`, or `Win+R`) without waiting for the AI.
- **Exception (Switcher-only desktop):** If an `exebox-*` desktop only contains a `switch-exebox-desktop` (`Exebox Desktop Switcher`) window and no other hidden GUI windows, **never** ask the user what to do with it — terminate it immediately (`Stop-Process` or kill its background task).
- Present the resolution options to the user as a clickable multiple-choice selection prompt via `ask_question`:
  1. **(Recommended — Default) Switch to that hidden desktop** using `<plugin_dir>\scripts\switch-exebox-desktop.exe <desktop-name> --wait` (as a daemon `run_command`, with **no** automatic timeout unless the user explicitly requests `--timeout`).
  2. **Terminate the hidden processes** (`Stop-Process`).
  3. **Relaunch them visibly** on `WinSta0\Default` using `scripts\start-visible.ps1` / `Start-VisibleProcess`.
  4. **Leave them as-is** (ignore for now).
