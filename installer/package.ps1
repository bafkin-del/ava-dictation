[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$OutputDirectory,
    [Parameter(Mandatory)][string]$Demo
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$media=Get-Item -LiteralPath $Demo
if ($media.Extension -ne '.mp4' -or $media.Length -lt 1000 -or $media.Length -ge 2GB) { throw 'Supply the reviewed Ava MP4 demo.' }
if (!(Test-Path -LiteralPath $OutputDirectory)) { [void][IO.Directory]::CreateDirectory($OutputDirectory) }
$out=(Get-Item -LiteralPath $OutputDirectory -Force).FullName
if ($out.StartsWith($root + '\',[StringComparison]::OrdinalIgnoreCase) -or $out -eq $root) { throw 'Use an output directory outside the checkout.' }
if (Get-ChildItem -LiteralPath $out -Force) { throw 'Choose an empty release directory.' }
$exe=Join-Path $root 'Ava.exe'
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Build Ava first with build.cmd.' }
if ((Get-Item -LiteralPath $exe).VersionInfo.ProductVersion -ne '0.9.0-beta.2') { throw 'Unexpected app version.' }
& "$PSScriptRoot\build.ps1" -OutputDirectory $out
$setup=Join-Path $out 'AvaSetup.exe'
$version=(Get-Item -LiteralPath $setup).VersionInfo
if ($version.ProductVersion -ne '0.9.0-beta.2' -or $version.FileVersion -ne '0.9.0.2') { throw 'Unexpected installer version.' }
$installer=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes($setup))
$inputs=@('Ava.exe','LICENSE','THIRD-PARTY.md','docs\HAZM-LICENSE.txt','docs\WHISPER-CPP-LICENSE.txt','docs\WHISPER-LICENSE.txt')
if ($installer.GetManifestResourceNames().Length -ne $inputs.Length) { throw 'Unexpected embedded files.' }
foreach ($relative in $inputs) {
    $stream=$installer.GetManifestResourceStream([IO.Path]::GetFileName($relative))
    if (!$stream) {throw "Missing installer resource $relative"}
    try {
        $value=(Get-FileHash -InputStream $stream -Algorithm SHA256).Hash
        if ($value -ne (Get-FileHash -LiteralPath (Join-Path $root $relative) -Algorithm SHA256).Hash) {
            throw "Embedded file does not match $relative"
        }
    } finally { $stream.Dispose() }
}
[IO.File]::Copy($media.FullName,(Join-Path $out 'Ava-demo.mp4'),$false)
$lines=foreach($name in 'AvaSetup.exe','Ava-demo.mp4') {
    $item=Get-Item -LiteralPath (Join-Path $out $name)
    if ($item.Length -ge 2GB) { throw 'Oversized release asset.' }
    (Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash.ToLowerInvariant()+'  '+$name
}
[IO.File]::WriteAllLines((Join-Path $out 'SHA256SUMS.txt'),[string[]]$lines,[Text.Encoding]::ASCII)
Write-Output 'Verified application and notices. Release files are local.'
Write-Output $lines