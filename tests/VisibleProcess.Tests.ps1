Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$testFullPath = $PSCommandPath
$testFileName = Split-Path -Path $testFullPath -Leaf
$modulePath = Join-Path -Path (Split-Path -Path $PSScriptRoot -Parent) -ChildPath 'scripts\VisibleProcess.psm1'
Import-Module -Name $modulePath -Force -DisableNameChecking

function assertEquals {
    param(
        [Parameter(Mandatory)][AllowNull()][AllowEmptyString()][object]$Expected,
        [Parameter(Mandatory)][AllowNull()][AllowEmptyString()][object]$Actual,
        [Parameter(Mandatory)][string]$TestFunctionName
    )

    $areEqual = ($null -eq $Expected -and $null -eq $Actual) -or ($null -ne $Expected -and $Expected.Equals($Actual))
    if (-not $areEqual) {
        throw "Assertion failed in $TestFunctionName ($testFileName | $testFullPath): expected <$Expected> but got <$Actual>."
    }
}

function Test-FormatWin32ArgumentQuotesSpacesAndQuotes {
    $fn = $MyInvocation.MyCommand.Name
    assertEquals -Expected 'plain-arg' -Actual (Format-Win32Argument -Value 'plain-arg') -TestFunctionName $fn
    assertEquals -Expected '""' -Actual (Format-Win32Argument -Value '') -TestFunctionName $fn
    assertEquals -Expected '"C:\Program Files\SourceGit\SourceGit.exe"' -Actual (Format-Win32Argument -Value 'C:\Program Files\SourceGit\SourceGit.exe') -TestFunctionName $fn
    assertEquals -Expected '"say \"hello\"\\"' -Actual (Format-Win32Argument -Value 'say "hello"\') -TestFunctionName $fn
}

function Test-FormatWin32CommandLineHandlesExeAndBatchShims {
    $fn = $MyInvocation.MyCommand.Name
    $exeCmd = Format-Win32CommandLine -ExecutablePath 'D:\Program Files\SourceGit\SourceGit.exe' -ArgumentList @('C:\My Repo')
    assertEquals -Expected '"D:\Program Files\SourceGit\SourceGit.exe" "C:\My Repo"' -Actual $exeCmd -TestFunctionName $fn

    $batCmd = Format-Win32CommandLine -ExecutablePath 'D:\progs\Microsoft VS Code\bin\code.cmd' -ArgumentList @('C:\My Repo')
    $expectedPrefix = '/d /s /c ""D:\progs\Microsoft VS Code\bin\code.cmd" "C:\My Repo""'
    assertEquals -Expected $true -Actual $batCmd.EndsWith($expectedPrefix) -TestFunctionName $fn
}

function Test-StartVisibleProcessPassesExpectedParametersToStarter {
    $fn = $MyInvocation.MyCommand.Name
    $captured = @{}
    $mockStarter = {
        param([string]$cmdLine, [string]$cwd, [string]$desktop, [bool]$noConsole, [bool]$wait, [string]$exe, [bool]$minimized)
        $captured['CommandLine'] = $cmdLine
        $captured['WorkingDirectory'] = $cwd
        $captured['Desktop'] = $desktop
        $captured['NoConsole'] = $noConsole
        $captured['Wait'] = $wait
        $captured['Minimized'] = $minimized
        return [PSCustomObject]@{ ProcessId = 4242; Desktop = $desktop }
    }

    $targetDir = $PSScriptRoot
    $result = Start-VisibleProcess `
        -FilePath 'C:\Tools\MyApp.exe' `
        -ArgumentList @('--dir-diff', 'path with spaces') `
        -WorkingDirectory $targetDir `
        -NoConsole `
        -Wait `
        -ProcessStarter $mockStarter

    assertEquals -Expected 4242 -Actual $result.ProcessId -TestFunctionName $fn
    assertEquals -Expected 'WinSta0\Default' -Actual $captured['Desktop'] -TestFunctionName $fn
    assertEquals -Expected $targetDir -Actual $captured['WorkingDirectory'] -TestFunctionName $fn
    assertEquals -Expected $true -Actual $captured['NoConsole'] -TestFunctionName $fn
    assertEquals -Expected $true -Actual $captured['Wait'] -TestFunctionName $fn
    assertEquals -Expected $false -Actual $captured['Minimized'] -TestFunctionName $fn
    assertEquals -Expected 'C:\Tools\MyApp.exe --dir-diff "path with spaces"' -Actual $captured['CommandLine'] -TestFunctionName $fn
}

function Test-StartVisibleProcessPassesMinimizedFlag {
    $fn = $MyInvocation.MyCommand.Name
    $captured = @{}
    $mockStarter = {
        param([string]$cmdLine, [string]$cwd, [string]$desktop, [bool]$noConsole, [bool]$wait, [string]$exe, [bool]$minimized)
        $captured['Minimized'] = $minimized
        return [PSCustomObject]@{ ProcessId = 4243; Desktop = $desktop }
    }

    Start-VisibleProcess `
        -FilePath 'C:\Tools\MyApp.exe' `
        -WorkingDirectory $PSScriptRoot `
        -NoConsole `
        -Wait `
        -Minimized `
        -ProcessStarter $mockStarter | Out-Null

    assertEquals -Expected $true -Actual $captured['Minimized'] -TestFunctionName $fn
}

function Test-AliasOpenVisibleResolvesToStartVisibleProcess {
    $fn = $MyInvocation.MyCommand.Name
    $alias = Get-Alias -Name 'open-visible'
    assertEquals -Expected 'Start-VisibleProcess' -Actual $alias.Definition -TestFunctionName $fn
}

Test-FormatWin32ArgumentQuotesSpacesAndQuotes
Test-FormatWin32CommandLineHandlesExeAndBatchShims
Test-StartVisibleProcessPassesExpectedParametersToStarter
Test-StartVisibleProcessPassesMinimizedFlag
Test-AliasOpenVisibleResolvesToStartVisibleProcess

Write-Output "All 5 unit tests passed ($testFileName)."
