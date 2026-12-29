[CmdletBinding()]
param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot 'bin'),
    [switch]$Tests
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$null = New-Item -ItemType Directory -Force -Path $OutputDirectory
$name = if ($Tests) { 'AvaSetup.Tests.exe' } else { 'AvaSetup.exe' }
$target = Join-Path (Resolve-Path -LiteralPath $OutputDirectory).Path $name
$inputs = @(
    'Ava.exe', 'LICENSE', 'THIRD-PARTY.md',
    'docs\HAZM-LICENSE.txt', 'docs\WHISPER-CPP-LICENSE.txt', 'docs\WHISPER-LICENSE.txt'
)
$options = @(
    '/nologo', '/platform:x64', '/optimize+', '/warnaserror+', '/codepage:65001',
    '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:Microsoft.CSharp.dll',
    '/r:System.IO.Compression.dll',
    "/win32icon:$root\assets\Ava.ico", "/out:$target",
    "$PSScriptRoot\Payload.cs", "$PSScriptRoot\Installer.cs", "$PSScriptRoot\Setup.cs", "$PSScriptRoot\SetupStyle.cs"
)
foreach ($relative in $inputs) {
    $file = Join-Path $root $relative
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Required file missing $file. Build Ava with build.cmd first." }
    $options += "/resource:$file,$([IO.Path]::GetFileName($file))"
}
if ($Tests) {
    $options = @('/target:exe', '/main:AvaSetup.SetupTests') + $options + @("$PSScriptRoot\SetupTests.cs")
} else {
    $options = @('/target:winexe') + $options
}
& $compiler @options
if ($LASTEXITCODE -ne 0) { throw 'Ava setup compilation failed.' }
Write-Output $target
