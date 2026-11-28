[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$candidates = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)

$csc = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $csc) {
    throw 'Could not locate .NET Framework 4.x csc.exe compiler.'
}

$checkOut = Join-Path $PSScriptRoot 'check-exebox-windows.exe'
$checkSrc = Join-Path $PSScriptRoot 'CheckExeboxWindows.cs'
& $csc /nologo /optimize+ /out:"$checkOut" "$checkSrc"
if ($LASTEXITCODE -ne 0) {
    throw "Failed to compile CheckExeboxWindows.cs (exit code $LASTEXITCODE)."
}

$switchOut = Join-Path $PSScriptRoot 'switch-exebox-desktop.exe'
$switchSrc = Join-Path $PSScriptRoot 'SwitchExeboxDesktop.cs'
$nativeSrc = Join-Path $PSScriptRoot 'DesktopSwitchNative.cs'
& $csc /nologo /optimize+ /r:System.Drawing.dll /r:System.Windows.Forms.dll /out:"$switchOut" "$switchSrc" "$nativeSrc"
if ($LASTEXITCODE -ne 0) {
    throw "Failed to compile SwitchExeboxDesktop.cs (exit code $LASTEXITCODE)."
}

Write-Output "Built:"
Write-Output "  $checkOut"
Write-Output "  $switchOut"
