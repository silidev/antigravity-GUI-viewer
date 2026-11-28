Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:TestFile = $MyInvocation.MyCommand.Path
$script:ExePath = Join-Path (Split-Path -Parent (Split-Path -Parent $script:TestFile)) 'scripts\check-exebox-windows.exe'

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

function Invoke-ExeWithStdin {
    param(
        [string[]]$ExeArgs = @(),
        [string]$StdinText = ''
    )
    $prev = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $out = $StdinText | & $script:ExePath @ExeArgs 2>&1
        return @{ ExitCode = $LASTEXITCODE; Output = ($out -join "`n").Trim() }
    } finally {
        $ErrorActionPreference = $prev
    }
}

function Test-DefaultModeOutputsValidJson {
    $res = Invoke-ExeWithStdin -StdinText '{}'
    Assert-Equals -Expected 0 -Actual $res.ExitCode -TestName 'Test-DefaultModeOutputsValidJson:ExitCode'
    $parsed = $res.Output | ConvertFrom-Json
    Assert-Equals -Expected $true -Actual ($null -ne $parsed) -TestName 'Test-DefaultModeOutputsValidJson:Parsed'
}

function Test-StopModeSkipsWhenContinuationActive {
    $json = '{"terminationReason":"NO_TOOL_CALL","continuationActive":true}'
    $res = Invoke-ExeWithStdin -ExeArgs @('--stop') -StdinText $json
    Assert-Equals -Expected 0 -Actual $res.ExitCode -TestName 'Test-StopModeSkipsWhenContinuationActive:ExitCode'
    Assert-Equals -Expected '{}' -Actual $res.Output -TestName 'Test-StopModeSkipsWhenContinuationActive:Output'
}

function Test-StopModeSkipsWhenUserCanceled {
    $json = '{"terminationReason":"USER_CANCELED","continuationActive":false}'
    $res = Invoke-ExeWithStdin -ExeArgs @('--stop') -StdinText $json
    Assert-Equals -Expected 0 -Actual $res.ExitCode -TestName 'Test-StopModeSkipsWhenUserCanceled:ExitCode'
    Assert-Equals -Expected '{}' -Actual $res.Output -TestName 'Test-StopModeSkipsWhenUserCanceled:Output'
}

function Test-StopModeSkipsWhenError {
    $json = '{"terminationReason":"ERROR","continuationActive":false}'
    $res = Invoke-ExeWithStdin -ExeArgs @('--stop') -StdinText $json
    Assert-Equals -Expected 0 -Actual $res.ExitCode -TestName 'Test-StopModeSkipsWhenError:ExitCode'
    Assert-Equals -Expected '{}' -Actual $res.Output -TestName 'Test-StopModeSkipsWhenError:Output'
}

function Test-StopModeOutputsValidJsonWhenNoToolCall {
    $json = '{"terminationReason":"NO_TOOL_CALL","continuationActive":false}'
    $res = Invoke-ExeWithStdin -ExeArgs @('--stop') -StdinText $json
    Assert-Equals -Expected 0 -Actual $res.ExitCode -TestName 'Test-StopModeOutputsValidJsonWhenNoToolCall:ExitCode'
    $parsed = $res.Output | ConvertFrom-Json
    Assert-Equals -Expected $true -Actual ($null -ne $parsed) -TestName 'Test-StopModeOutputsValidJsonWhenNoToolCall:Parsed'
}

Test-DefaultModeOutputsValidJson
Test-StopModeSkipsWhenContinuationActive
Test-StopModeSkipsWhenUserCanceled
Test-StopModeSkipsWhenError
Test-StopModeOutputsValidJsonWhenNoToolCall
Write-Output 'All CheckExeboxWindows tests passed (5/5).'
