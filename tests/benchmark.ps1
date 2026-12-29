param(
  [string]$Manifest = '',
  [string]$OutputDirectory = '',
  [ValidateSet('tiny','tiny-pair','tiny-lombalo','offline-bilingual','offline-conversation','offline-combined','offline-adapted','offline-persian','offline-small', 'offline-large-v3-turbo')][string[]]$Models = @('offline-small', 'offline-large-v3-turbo'),
  [ValidateSet('tiny-file','tiny-stream','cli-greedy', 'cli-greedy-prompt', 'cli-beam5', 'cli-beam5-prompt', 'cli-beam5-neutral', 'cli-beam5-bilingual', 'warm-beam5','warm-neutral','warm-none','warm-bilingual','warm-example','warm-review')][string[]]$Configurations = @('cli-greedy', 'cli-greedy-prompt', 'cli-beam5', 'cli-beam5-prompt', 'warm-beam5'),
  [ValidateRange(1, 100)][int]$Repeats = 2,
  [ValidateRange(1, 3600)][int]$TimeoutSeconds = 180,
  [switch]$SelfTest,
  [switch]$ValidateOnly,
  [switch]$MeasureDraft,
  [ValidateSet(100,200,500)][int]$StreamBufferMs = 100
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $OutputDirectory) {
  $OutputDirectory = Join-Path ([System.IO.Path]::GetTempPath()) ('Ava-benchmark-' + [Guid]::NewGuid().ToString('N'))
}
$OutputDirectory = [System.IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath (Join-Path $OutputDirectory 'accuracy.csv')) { throw 'Choose a new output directory; accuracy.csv already exists.' }
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$items = @()
if (-not $SelfTest) {
  if (-not $Manifest) { throw 'Provide a UTF-8 CSV manifest with Audio,Reference,Language,Critical columns.' }
  $manifestPath = (Resolve-Path -LiteralPath $Manifest).Path
  $manifestRoot = Split-Path -Parent $manifestPath
  $rows = @(Import-Csv -LiteralPath $manifestPath -Encoding UTF8)
  if (-not $rows.Count) { throw 'Manifest is empty.' }
  foreach ($row in $rows) {
    if (-not $row.Audio -or -not $row.Reference -or $row.Language -notin @('fa', 'en')) {
      throw 'Each manifest row needs Audio,Reference and explicit Language fa or en.'
    }
    $audio = if ([System.IO.Path]::IsPathRooted($row.Audio)) { $row.Audio } else { Join-Path $manifestRoot $row.Audio }
    $reference = if ([System.IO.Path]::IsPathRooted($row.Reference)) { $row.Reference } else { Join-Path $manifestRoot $row.Reference }
    if (-not (Test-Path -LiteralPath $audio -PathType Leaf) -or -not (Test-Path -LiteralPath $reference -PathType Leaf)) { throw 'Manifest audio or reference is missing.' }
    $items += [ordered]@{ Audio = (Resolve-Path -LiteralPath $audio).Path; Reference = (Resolve-Path -LiteralPath $reference).Path; Language = $row.Language; Critical = [string]$row.Critical }
  }
}
$executable = Join-Path $root ('Ava.AccuracyBenchmark-' + [Guid]::NewGuid().ToString('N') + '.exe')
$privateManifest = Join-Path $OutputDirectory ('manifest-' + [Guid]::NewGuid().ToString('N') + '.tmp')
$sources = @((Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.cs').FullName)
$sources += Join-Path $PSScriptRoot 'AccuracyBenchmark.cs'
$references = @('/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Net.Http.dll', '/r:System.Web.Extensions.dll', '/r:System.Security.dll', ('/r:' + $env:WINDIR + '\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationClient.dll'), ('/r:' + $env:WINDIR + '\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationTypes.dll'))
$result = 1
try {
  & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /define:ACCURACY_BENCHMARK /target:exe /platform:x64 /optimize+ /warnaserror+ /main:Ava.AccuracyBenchmark ('/out:' + $executable) $references $sources
  if ($LASTEXITCODE -ne 0) { throw 'Benchmark compilation failed.' }
  if ($SelfTest) { & $executable --self-test }
  else {
    $json = ConvertTo-Json -InputObject @($items) -Depth 4
    [System.IO.File]::WriteAllText($privateManifest, $json, (New-Object System.Text.UTF8Encoding($false)))
    $mode = if ($ValidateOnly) { 'validate' } else { 'run' }
    $draftMode = if ($MeasureDraft) { 'both' } else { 'final' }
    & $executable $privateManifest $OutputDirectory ($Models -join ',') ($Configurations -join ',') $Repeats $TimeoutSeconds $mode $StreamBufferMs $draftMode
  }
  $result = $LASTEXITCODE
} finally {
  if (Test-Path -LiteralPath $privateManifest) { Remove-Item -LiteralPath $privateManifest }
  if (Test-Path -LiteralPath $executable) { Remove-Item -LiteralPath $executable }
}
Write-Output "Benchmark evidence: $OutputDirectory"
exit $result
