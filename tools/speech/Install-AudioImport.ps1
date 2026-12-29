# Optional install. Ava does not distribute the decoder or its archive.
[CmdletBinding()]
param([string]$AvaDirectory,[string]$OfflineWheel)
$ErrorActionPreference='Stop'
$source='https://files.pythonhosted.org/packages/d9/07/73b19acba7237928a8199c5526d9370b842bf51db457c4cbe835d7d2b9cd/imageio_ffmpeg-0.8.2-py3-none-win_amd64.whl'
$archiveHash='C5D528E1DAA9C17C71D7A600C31E1A0983CA739A20DD014159B2B7431B0B1EA7'
$programHash='3256173F3F8BFFD7DF12227C68ADF68025EDB1832273A9530688A7BB1ED8EDEC'
$entry='imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
function Confirm-AvaAudioFile([string]$Path,[string]$Hash) {
    $file=Get-Item -LiteralPath $Path -Force
    if ($file.PSIsContainer -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
        (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $Hash) {throw 'Verification failed. No decoder has been installed.'}
}
if ($AvaDirectory) {
    $root=Get-Item -LiteralPath $AvaDirectory -Force
    if (!$root.PSIsContainer -or ($root.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
        !(Test-Path -LiteralPath (Join-Path $root.FullName 'Ava.exe') -PathType Leaf)) {throw 'Select the folder containing Ava.exe.'}
    $dir=Join-Path $root.FullName 'runtime'
} else {
    $base=Join-Path $env:LOCALAPPDATA 'AvaDictation'
    if ((Test-Path -LiteralPath $base) -and ((Get-Item -LiteralPath $base -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw 'A linked data directory cannot host the decoder.'
    }
    $dir=Join-Path $base 'optional'
}
if (!(Test-Path -LiteralPath $dir)) { [void][IO.Directory]::CreateDirectory($dir) }
if ((Get-Item -LiteralPath $dir -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {throw 'No linked runtime folders.'}
$target=Join-Path $dir 'ava-audio.exe'
if (Test-Path -LiteralPath $target) {
    Confirm-AvaAudioFile $target $programHash
    Write-Output 'Ava audio import is already installed.'
    return
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$stage=Join-Path $dir ([guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $stage)
$temp=Join-Path $stage 'decoder.tmp'
$download=Join-Path $stage 'source.whl'
try {
    if ($OfflineWheel) {
        $wheel=(Get-Item -LiteralPath $OfflineWheel).FullName
    } else {
        Write-Output 'Downloading imageio-ffmpeg 0.8.2 from PyPI. The FFmpeg binary is GPLv3 or later.'
        Invoke-WebRequest -UseBasicParsing -Uri $source -OutFile $download -TimeoutSec 300
        $wheel=$download
    }
    Confirm-AvaAudioFile $wheel $archiveHash
    $archive=[IO.Compression.ZipFile]::OpenRead($wheel)
    try {
        $file=$archive.GetEntry($entry)
        if (!$file -or $file.Length -ne 105423872) {throw 'Unexpected decoder entry.'}
        [IO.Compression.ZipFileExtensions]::ExtractToFile($file,$temp,$false)
    } finally { $archive.Dispose() }
    Confirm-AvaAudioFile $temp $programHash
    [IO.File]::Move($temp,$target)
    Write-Output 'Verified and installed local WAV and M4A import.'
} finally {
    foreach ($path in @($temp,$download)) {
        if ([IO.File]::Exists($path)) { [IO.File]::Delete($path) }
    }
    [IO.Directory]::Delete($stage,$false)
}
