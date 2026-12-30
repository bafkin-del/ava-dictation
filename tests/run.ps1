param([string]$OutputDirectory = '', [switch]$Beta, [switch]$Core, [switch]$Wording, [switch]$Speech, [switch]$Isolated, [switch]$Interaction, [switch]$Offline, [switch]$Performance, [switch]$Warm, [string]$SamplesDirectory = '')
$ErrorActionPreference = 'Stop'
if ((@($Core,$Wording,$Speech,$Offline,$Performance,$Warm,$Interaction) | Where-Object { $_ } | Measure-Object).Count -gt 1) { throw 'Choose one test suite at a time.' }
if ($Beta -and !$Warm) { throw 'Use -Beta only with -Warm.' }
$root = Split-Path -Parent $PSScriptRoot
if (-not $OutputDirectory) {
  $OutputDirectory = Join-Path $env:LOCALAPPDATA ('Temp\opencode\ava-release-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
}
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$output = if ($Speech) {Join-Path $root 'Ava.Speech.Tests.exe'} elseif ($Interaction) { Join-Path $root 'Ava.Interaction.Tests.exe' } elseif ($Warm) { Join-Path $root 'Ava.WarmOffline.Tests.exe' } elseif ($Offline) { Join-Path $root 'Ava.OfflineSmoke.Tests.exe' } else { Join-Path $OutputDirectory 'Ava.RegressionTests.exe' }
if (Test-Path -LiteralPath $output) { throw "Test executable already exists: $output" }
$entry = if ($Wording) { 'Ava.WordingTests' } elseif ($Speech) {'Ava.SpeechTests'} elseif ($Interaction) { 'Ava.InteractionBenchmark' } elseif ($Core) { 'Ava.ReleaseChecks' } elseif ($Warm) { 'Ava.WarmOfflineTests' } elseif ($Offline) { 'Ava.OfflineSmoke' } elseif ($Performance) { 'Ava.PerformanceTests' } else { 'Ava.RegressionTests' }
$sources = @((Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.cs').FullName)
$sources += @((Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs').FullName)
$references = @('/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Net.Http.dll', '/r:System.Web.Extensions.dll', '/r:System.Security.dll', ('/r:' + $env:WINDIR + '\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationClient.dll'), ('/r:' + $env:WINDIR + '\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationTypes.dll'))
if ($Warm -and $Isolated) { $references += '/define:AVA_WARM_FIXTURE' }
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /platform:x64 /optimize+ /warnaserror+ ('/main:' + $entry) ('/out:' + $output) $references $sources
if ($LASTEXITCODE -ne 0) { throw 'Regression test compilation failed.' }
$oldTemp = $env:TEMP
$oldTmp = $env:TMP
try {
  if ($Offline) {
    $scratch = Join-Path (Resolve-Path -LiteralPath $OutputDirectory).Path ('tmp-' + [IO.Path]::GetRandomFileName())
    [void][IO.Directory]::CreateDirectory($scratch)
    $env:TEMP = $scratch
    $env:TMP = $scratch
  }
  if ($Wording) {
    & $output --worker | Tee-Object -FilePath (Join-Path $OutputDirectory "wording-report.txt")
  } elseif ($Speech) {
    $wav = Join-Path $OutputDirectory 'fixture.wav'
    $m4a = Join-Path $OutputDirectory 'fixture.m4a'
    $decoder = Join-Path $root 'runtime/ava-audio.exe'
    if ((Get-FileHash $decoder).Hash -ne '3256173F3F8BFFD7DF12227C68ADF68025EDB1832273A9530688A7BB1ED8EDEC') {throw 'Unexpected audio decoder'}
    foreach ($path in @($wav,$m4a)) {
      & $decoder -nostdin -loglevel error -n -f lavfi -i anullsrc=r=16000:cl=mono -t 35 $path
      if ($LASTEXITCODE) {throw 'Audio fixture failed'}
    }
    $spoken = Join-Path $OutputDirectory 'speech.m4a'
    & $decoder -nostdin -loglevel error -n -i (Join-Path $SamplesDirectory 'jfk.wav') -vn -ac 1 -ar 16000 $spoken
    if ($LASTEXITCODE) {throw 'Spoken M4A fixture failed'}
    & $output $OutputDirectory (Join-Path $SamplesDirectory 'persian-mixed.wav') (Join-Path $SamplesDirectory 'jfk.wav') $wav $m4a $spoken
  } elseif ($Core) {
    & $output (Join-Path $OutputDirectory ('c-' + [IO.Path]::GetRandomFileName()))
  } elseif ($Offline -or $Warm -or $Interaction) {
    $samples = if ($SamplesDirectory) { $SamplesDirectory } else { Join-Path (Split-Path -Parent (Split-Path -Parent $root)) 'work\offline-downloads' }
    $report = if ($Warm) { 'warm-report.txt' } else { 'offline-report.txt' }
    if ($Interaction) {
      & $output $samples $OutputDirectory | Tee-Object -FilePath (Join-Path $OutputDirectory 'interaction.csv')
    } elseif ($Beta) {
      $mode = if ($Isolated) { '--isolated' } else { '--desktop' }
      & $output (Join-Path $OutputDirectory $report) $samples $mode '--beta'
    } elseif ($Isolated) {
      & $output (Join-Path $OutputDirectory $report) $samples '--isolated'
    } else {
      & $output (Join-Path $OutputDirectory $report) $samples '--desktop'
    }
  } elseif ($Performance) {
    & $output (Join-Path $OutputDirectory 'performance-report.txt')
  } else {
    & $output (Join-Path $OutputDirectory 'regression-report.txt')
  }
  $result = $LASTEXITCODE
} finally {
  $env:TEMP = $oldTemp
  $env:TMP = $oldTmp
  Remove-Item -LiteralPath $output -ErrorAction Stop
}
Write-Output "Test evidence: $OutputDirectory"
exit $result
