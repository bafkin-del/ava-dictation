[CmdletBinding(DefaultParameterSetName='Offline')]
param(
    [Parameter(Mandatory, ParameterSetName='Offline')][string]$CacheDirectory,
    [Parameter(Mandatory, ParameterSetName='Online')][switch]$Online,
    [string]$OutputDirectory = (Join-Path $env:TEMP 'ava-setup-checks'),
    [switch]$AllModels
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$session = Join-Path $OutputDirectory ([guid]::NewGuid().ToString('N'))
$source = if ($Online) { '--online' } else { (Resolve-Path -LiteralPath $CacheDirectory).Path }
$choice = if ($AllModels) { 'all' } else { 'small' }
& "$PSScriptRoot\build.ps1" -OutputDirectory $session -Tests
& (Join-Path $session 'AvaSetup.Tests.exe') (Join-Path $session 'check') $source $choice (Join-Path $root 'Ava.exe')
if ($LASTEXITCODE -ne 0) { throw 'Installer tests failed.' }
