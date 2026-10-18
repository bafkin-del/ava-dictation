param([string]$OutputDirectory = '', [switch]$Offline, [switch]$Performance, [switch]$Warm, [string]$SamplesDirectory = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $OutputDirectory) {
  $OutputDirectory = Join-Path $env:LOCALAPPDATA ('Temp\opencode\ava-release-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
}
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$output = if ($Warm) { Join-Path $root 'Ava.WarmOffline.Tests.exe' } elseif ($Offline) { Join-Path $root 'Ava.OfflineSmoke.Tests.exe' } else { Join-Path $OutputDirectory 'Ava.RegressionTests.exe' }
if (Test-Path -LiteralPath $output) { throw "Test executable already exists: $output" }
$entry = if ($Warm) { 'Ava.WarmOfflineTests' } elseif ($Offline) { 'Ava.OfflineSmoke' } elseif ($Performance) { 'Ava.PerformanceTests' } else { 'Ava.RegressionTests' }
$sources = @((Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.cs').FullName)
$sources += @((Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs').FullName)
$references = @('/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Net.Http.dll', '/r:System.Web.Extensions.dll', '/r:System.Security.dll', ('/r:' + $env:WINDIR + '\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationClient.dll'), ('/r:' + $env:WINDIR + '\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationTypes.dll'))
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /platform:x64 /optimize+ /warnaserror+ ('/main:' + $entry) ('/out:' + $output) $references $sources
if ($LASTEXITCODE -ne 0) { throw 'Regression test compilation failed.' }
try {
  if ($Offline -or $Warm) {
    $samples = if ($SamplesDirectory) { $SamplesDirectory } else { Join-Path (Split-Path -Parent (Split-Path -Parent $root)) 'work\offline-downloads' }
    $report = if ($Warm) { 'warm-report.txt' } else { 'offline-report.txt' }
    & $output (Join-Path $OutputDirectory $report) $samples
  } elseif ($Performance) {
    & $output (Join-Path $OutputDirectory 'performance-report.txt')
  } else {
    & $output (Join-Path $OutputDirectory 'regression-report.txt')
  }
  $result = $LASTEXITCODE
} finally {
  Remove-Item -LiteralPath $output -ErrorAction Stop
}
Write-Output "Test evidence: $OutputDirectory"
exit $result
