Set-StrictMode -Version Latest

if (-not ('AntigravityGuiViewer.NativeDesktopLauncher' -as [type])) {
    $csPath = Join-Path -Path $PSScriptRoot -ChildPath 'NativeDesktopLauncher.cs'
    Add-Type -LiteralPath $csPath
}

function Format-Win32Argument {
    [OutputType([string])]
    param([Parameter(Mandatory)][AllowEmptyString()][string]$Value)

    if ($Value.Length -eq 0) { return '""' }
    if ($Value -notmatch '[\s"]') { return $Value }

    $escaped = [regex]::Replace($Value, '(\\*)"', '$1$1\"')
    $escaped = [regex]::Replace($escaped, '(\\+)$', '$1$1')
    return '"' + $escaped + '"'
}

function Resolve-ExecutableTarget {
    [OutputType([string])]
    param([Parameter(Mandatory)][string]$FilePath)

    if ([System.IO.Path]::IsPathRooted($FilePath) -or $FilePath.Contains('\') -or $FilePath.Contains('/')) {
        if (Test-Path -LiteralPath $FilePath) {
            return (Resolve-Path -LiteralPath $FilePath).Path
        }
        return $FilePath
    }

    $cmd = Get-Command -Name $FilePath -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($null -ne $cmd -and -not [string]::IsNullOrWhiteSpace($cmd.Source)) {
        return $cmd.Source
    }
    return $FilePath
}

function Format-Win32CommandLine {
    [OutputType([string])]
    param(
        [Parameter(Mandatory)][string]$ExecutablePath,
        [Parameter()][string[]]$ArgumentList = @()
    )

    $quotedExe = Format-Win32Argument -Value $ExecutablePath
    $quotedArgs = @($ArgumentList | ForEach-Object { Format-Win32Argument -Value $_ })
    $inner = (@($quotedExe) + $quotedArgs) -join ' '

    $ext = [System.IO.Path]::GetExtension($ExecutablePath)
    if ($ext -ieq '.cmd' -or $ext -ieq '.bat') {
        $comSpec = if ($env:ComSpec) { $env:ComSpec } else { 'C:\Windows\System32\cmd.exe' }
        return "$(Format-Win32Argument -Value $comSpec) /d /s /c `"$inner`""
    }
    return $inner
}

function Start-VisibleProcess {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory, Position = 0)][string]$FilePath,
        [Parameter(Position = 1, ValueFromRemainingArguments)][string[]]$ArgumentList = @(),
        [Parameter()][string]$WorkingDirectory = (Get-Location).Path,
        [Parameter()][AllowEmptyString()][string]$Desktop = 'WinSta0\Default',
        [Parameter()][switch]$NoConsole,
        [Parameter()][switch]$Wait,
        [Parameter()][switch]$Minimized,
        [Parameter(DontShow)][scriptblock]$ProcessStarter
    )

    $resolvedDir = (Resolve-Path -LiteralPath $WorkingDirectory -ErrorAction Stop).Path
    $resolvedExe = Resolve-ExecutableTarget -FilePath $FilePath
    $commandLine = Format-Win32CommandLine -ExecutablePath $resolvedExe -ArgumentList $ArgumentList

    if ($null -ne $ProcessStarter) {
        return & $ProcessStarter $commandLine $resolvedDir $Desktop ([bool]$NoConsole) ([bool]$Wait) $resolvedExe ([bool]$Minimized)
    }

    [int]$exitCode = 0
    [int]$procId = [AntigravityGuiViewer.NativeDesktopLauncher]::StartOnDesktop(
        $commandLine,
        $resolvedDir,
        $Desktop,
        [bool]$NoConsole,
        [bool]$Wait,
        [bool]$Minimized,
        [ref]$exitCode
    )

    if (-not $Wait) {
        Write-Warning "Launched PID $procId without -Wait. Inside an Antigravity exebox Job Object, this process will be terminated when the shell exits. Use -NoConsole -Wait with IsDaemon: true to keep GUI windows open."
    }

    return [PSCustomObject]@{
        ProcessId   = $procId
        FilePath    = $resolvedExe
        CommandLine = $commandLine
        Desktop     = $Desktop
        Waited      = [bool]$Wait
        ExitCode    = if ($Wait) { $exitCode } else { $null }
    }
}

Set-Alias -Name open-visible -Value Start-VisibleProcess
Export-ModuleMember -Function Start-VisibleProcess, Format-Win32Argument, Format-Win32CommandLine, Resolve-ExecutableTarget -Alias open-visible
