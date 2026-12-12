[CmdletBinding()]
param(
    [Parameter(Mandatory, Position = 0)][string]$FilePath,
    [Parameter(Position = 1, ValueFromRemainingArguments)][string[]]$ArgumentList = @(),
    [Parameter()][string]$WorkingDirectory = (Get-Location).Path,
    [Parameter()][AllowEmptyString()][string]$Desktop = 'WinSta0\Default',
    [Parameter()][switch]$NoConsole,
    [Parameter()][switch]$Wait,
    [Parameter()][switch]$Minimized
)

Set-StrictMode -Version Latest
$modulePath = Join-Path -Path $PSScriptRoot -ChildPath 'VisibleProcess.psm1'
Import-Module -Name $modulePath -Force -DisableNameChecking

Start-VisibleProcess `
    -FilePath $FilePath `
    -ArgumentList $ArgumentList `
    -WorkingDirectory $WorkingDirectory `
    -Desktop $Desktop `
    -NoConsole:$NoConsole `
    -Wait:$Wait `
    -Minimized:$Minimized
