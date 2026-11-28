Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:TestFile = $MyInvocation.MyCommand.Path
$script:ExePath = Join-Path (Split-Path -Parent (Split-Path -Parent $script:TestFile)) 'scripts\switch-exebox-desktop.exe'

function Assert-Equals {
    param(
        [Parameter(Mandatory)]$Expected,
        [Parameter(Mandatory)]$Actual,
        [Parameter(Mandatory)][string]$TestName
    )
    if ($Expected -ne $Actual) {
        $fileName = Split-Path -Leaf $script:TestFile
        throw "FAIL [$TestName] in $fileName ($script:TestFile): expected '$Expected', got '$Actual'"
    }
}

function Invoke-Exe {
    param([string[]]$ExeArgs = @())
    $prev = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $out = & $script:ExePath @ExeArgs 2>&1
        return @{ ExitCode = $LASTEXITCODE; Output = ($out -join "`n") }
    } finally {
        $ErrorActionPreference = $prev
    }
}

function Test-HelpExitsZero {
    $res = Invoke-Exe @('--help')
    Assert-Equals -Expected 0 -Actual $res.ExitCode -TestName 'Test-HelpExitsZero'
    Assert-Equals -Expected $true -Actual ($res.Output -match 'Usage:') -TestName 'Test-HelpExitsZero:Output'
    Assert-Equals -Expected $true -Actual ($res.Output -match '--first') -TestName 'Test-HelpExitsZero:FirstFlag'
    Assert-Equals -Expected $true -Actual ($res.Output -match '--wait') -TestName 'Test-HelpExitsZero:WaitFlag'
}

function Test-ListExitsZero {
    $res = Invoke-Exe @('--list')
    Assert-Equals -Expected 0 -Actual $res.ExitCode -TestName 'Test-ListExitsZero'
}

function Test-MissingTargetExitsTwo {
    $res = Invoke-Exe
    Assert-Equals -Expected 2 -Actual $res.ExitCode -TestName 'Test-MissingTargetExitsTwo'
}

function Test-NonExistentDesktopExitsOne {
    $res = Invoke-Exe @('exebox-DOES_NOT_EXIST_12345')
    Assert-Equals -Expected 1 -Actual $res.ExitCode -TestName 'Test-NonExistentDesktopExitsOne'
}

function Test-InvalidTimeoutExitsTwo {
    $res = Invoke-Exe @('--timeout', '2', 'exebox-ANY')
    Assert-Equals -Expected 2 -Actual $res.ExitCode -TestName 'Test-InvalidTimeoutExitsTwo'
}

Test-HelpExitsZero
Test-ListExitsZero
Test-MissingTargetExitsTwo
Test-NonExistentDesktopExitsOne
Test-InvalidTimeoutExitsTwo
$global:LASTEXITCODE = 0
Write-Output 'All SwitchExeboxDesktop tests passed (5/5).'
