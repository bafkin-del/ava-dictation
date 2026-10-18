Add-Type -AssemblyName System.Drawing

$assetsDir = $PSScriptRoot
$masterPng = Join-Path $assetsDir "app-icon-1024.png"
$sourceImg = [System.Drawing.Image]::FromFile($masterPng)

$sizes = @(512, 256, 128, 64, 48, 32, 16)

foreach ($sz in $sizes) {
    $destBmp = New-Object System.Drawing.Bitmap($sz, $sz, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($destBmp)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.DrawImage($sourceImg, 0, 0, $sz, $sz)
    $g.Dispose()

    $outPng = Join-Path $assetsDir ("app-icon-" + $sz + ".png")
    $destBmp.Save($outPng, [System.Drawing.Imaging.ImageFormat]::Png)
    $destBmp.Dispose()
    Write-Output ("Saved " + $outPng)
}

$sourceImg.Dispose()

# Now create Windows Multi-Resolution ICO file
# Sizes in ICO: 256, 128, 64, 48, 32, 16
$icoSizes = @(256, 128, 64, 48, 32, 16)
$icoBytesList = @()

foreach ($sz in $icoSizes) {
    $pngFile = Join-Path $assetsDir ("app-icon-" + $sz + ".png")
    $bytes = [System.IO.File]::ReadAllBytes($pngFile)
    $icoBytesList += ,@($sz, $bytes)
}

function Build-IcoFile($entries, $outputPath) {
    $stream = New-Object System.IO.MemoryStream
    $writer = New-Object System.IO.BinaryWriter($stream)

    # ICONDIR
    $writer.Write([UInt16]0) # Reserved
    $writer.Write([UInt16]1) # Type (1 = ICO)
    $writer.Write([UInt16]$entries.Count) # Count

    # Calculate offset where image data starts
    # Header is 6 bytes. Each entry is 16 bytes.
    $offset = 6 + ($entries.Count * 16)

    # Write ICONDIRENTRY for each
    foreach ($entry in $entries) {
        $sz = $entry[0]
        $data = $entry[1]

        $widthByte = if ($sz -ge 256) { 0 } else { [byte]$sz }
        $heightByte = if ($sz -ge 256) { 0 } else { [byte]$sz }

        $writer.Write([byte]$widthByte)       # Width
        $writer.Write([byte]$heightByte)      # Height
        $writer.Write([byte]0)                # ColorCount
        $writer.Write([byte]0)                # Reserved
        $writer.Write([UInt16]1)              # Color Planes
        $writer.Write([UInt16]32)             # Bits Per Pixel
        $writer.Write([UInt32]$data.Length)   # BytesInRes
        $writer.Write([UInt32]$offset)        # ImageOffset

        $offset += $data.Length
    }

    # Write actual image data (PNG streams)
    foreach ($entry in $entries) {
        $data = $entry[1]
        $writer.Write($data)
    }

    $writer.Flush()
    [System.IO.File]::WriteAllBytes($outputPath, $stream.ToArray())
    $writer.Close()
    $stream.Close()
    Write-Output ("Saved ICO: " + $outputPath)
}

$icoDest1 = Join-Path $assetsDir "Ava.ico"
$icoDest2 = Join-Path (Split-Path -Parent $assetsDir) "Ava.ico"

Build-IcoFile $icoBytesList $icoDest1
Build-IcoFile $icoBytesList $icoDest2
