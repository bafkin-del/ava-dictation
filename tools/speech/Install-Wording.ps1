# Install from a local verified package. Never downloads data or replaces an existing package.
param([Parameter(Mandatory=$true)][string]$SourceDirectory)
$ErrorActionPreference='Stop'
$root = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'AvaDictation'
$dest = Join-Path $root 'Wording-b13801'
$src = (Resolve-Path -LiteralPath $SourceDirectory).Path
$table = Join-Path $PSScriptRoot '../../src/WordingPackage.cs'
$records = [regex]::Matches([IO.File]::ReadAllText($table), '(?m)^      \{"([a-zA-Z0-9._-]+)","([a-f0-9]{64})"\},')
if ($records.Count -ne 27) {throw 'Incomplete wording manifest.'}
if (Test-Path -LiteralPath $dest) {throw 'Wording-b13801 already exists. It was left unchanged.'}
if (-not (Test-Path -LiteralPath $root)) { [void][IO.Directory]::CreateDirectory($root) }
if ((Get-Item -LiteralPath $root -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {throw 'Unexpected link at destination.'}
$stage = Join-Path $root ('Wording-partial-' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($stage)
foreach ($item in $records) {
  $name = $item.Groups[1].Value
  if ($name.StartsWith('.')) {throw 'Invalid package filename.'}
  $file = Join-Path $src $name
  if (!(Test-Path -LiteralPath $file -PathType Leaf)) { $file = Join-Path (Join-Path $src 'runtime') $name }
  if ((Get-Item -LiteralPath $file -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {throw 'Unexpected package link.'}
  $output = Join-Path $stage $name
  [IO.File]::Copy($file,$output,$false)
  if ((Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash -ne $item.Groups[2].Value) { throw "Checksum mismatch for $name" }
}
[IO.Directory]::Move($stage,$dest)
Write-Output "Verified and installed $($records.Count) files in $dest"
