# Windows PowerShell or pwsh on Windows. The same paths drive WPF, SVG and the Windows ICO.
[CmdletBinding()]
param([string]$OutputDirectory = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore
$null = New-Item -ItemType Directory -Force -Path $OutputDirectory
$dest = (Resolve-Path -LiteralPath $OutputDirectory).Path
$utf8 = [Text.UTF8Encoding]::new($false)
$navy = '#0A2042'
$blue = '#0065F4'
$ice = '#75DFFF'
$white = '#FFFFFF'
# Optical alignment on a 100 × 100 grid. The small mark keeps a clear gap at tray sizes.
$tile = 'M31 0 H69 C89.8 0 100 10.2 100 31 V69 C100 89.8 89.8 100 69 100 H31 C10.2 100 0 89.8 0 69 V31 C0 10.2 10.2 0 31 0Z'
$wave = 'M16.5 37.5 C20.6 27.1 30.6 17.8 41.7 17.8 C53 17.8 59.4 27.7 70.7 27.7 C75 27.7 79.9 26 83.3 23 C83.9 22.5 84.4 22.9 84.1 23.7 C81.3 31.7 73 38.3 63.4 38.3 C53.6 38.3 46 28.9 34.8 28.9 C28.7 28.9 22.3 31.6 17.2 38.1 C16.6 38.8 16.2 38.3 16.5 37.5Z'
$stem = 'M40.5 48.4 C40.5 42.8 44.6 39 50 39 C55.4 39 59.5 42.8 59.5 48.4 V73 C59.5 78.5 55.4 82.7 50 82.7 C44.6 82.7 40.5 78.5 40.5 73Z'
$mark = "$wave $stem"
$small = 'M14 37 C19 23 30 15 42 15 C54 15 61 24 72 24 Q80 24 86 19 C82 32 72 38 63 38 C54 38 45 29 34 29 Q24 29 14 37Z M39.5 54 A10.5 10.5 0 0 1 60.5 54 L60.5 74 A10.5 10.5 0 0 1 39.5 74Z'

# Drawn letterforms keep both scripts independent of locally installed fonts.
$latin = 'M0 81 L29 10 Q30 8 32 8 H49 Q51 8 52 10 L81 81 H62 L56 66 H24 L18 81Z M30 51 H50 L40 25Z M72 29 H91 L104 64 L117 29 H135 L113 81 H94Z M137 45 C139 33 149 27 164 27 C181 27 190 35 190 50 V81 H174 V75 C170 80 164 83 156 83 C143 83 135 77 135 66 C135 54 145 49 159 48 L173 47 C173 42 170 39 163 39 Q155 39 154 45Z M173 57 L162 58 C155 59 152 61 152 65 C152 69 155 71 160 71 C168 71 173 66 173 60Z'
$divider = 'M224 16 Q224 14 226 14 Q228 14 228 16 V80 Q228 82 226 82 Q224 82 224 80Z'
$persian = 'M262 19 Q262 16 265 16 H275 Q278 16 278 19 V77 Q278 81 274 81 H266 Q262 81 262 77Z M291 81 C305 83 313 80 315 74 H309 C296 74 288 66 288 55 C288 42 297 33 309 33 C324 33 332 44 332 60 V66 C332 87 319 99 296 96 L291 95Z M315 60 V56 C315 49 312 46 308 46 C304 46 302 49 302 53 C302 58 305 60 310 60Z M345 22 Q345 19 348 19 H358 Q361 19 361 22 V77 Q361 81 357 81 H349 Q345 81 345 77Z M330 15 C334 4 342 0 349 2 C357 4 366 10 377 2 C375 11 368 17 360 16 C350 15 343 7 330 15Z'
function New-AvaBrush([string]$color) {
    return [Windows.Media.SolidColorBrush]::new([Windows.Media.ColorConverter]::ConvertFromString($color))
}
function New-AvaTileBrush {
    $brush = [Windows.Media.LinearGradientBrush]::new()
    $brush.StartPoint = [Windows.Point]::new(.32,0)
    $brush.EndPoint = [Windows.Point]::new(.68,1)
    foreach ($pair in @(@('#2896FF',0),@('#006BFF',.5),@('#004AD9',1))) {
        $brush.GradientStops.Add([Windows.Media.GradientStop]::new([Windows.Media.ColorConverter]::ConvertFromString($pair[0]),$pair[1]))
    }
    return $brush
}
function Write-AvaSvg($file,$box,$title,$art) {
    $xml = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 '+$box+'" role="img"><title>'+$title+'</title>'+$art+'</svg>'
    [IO.File]::WriteAllText((Join-Path $dest $file),$xml,$utf8)
}
$gradient = '<defs><linearGradient id="ava" x1="32%" x2="68%" y1="0%" y2="100%"><stop stop-color="#2896FF"/><stop offset=".5" stop-color="#006BFF"/><stop offset="1" stop-color="#004AD9"/></linearGradient></defs>'
Write-AvaSvg 'app-icon.svg' '100 100' 'Ava · آوا' ($gradient+'<path fill="url(#ava)" d="'+$tile+'"/><path fill="white" d="'+$mark+'"/>')
foreach($v in @(@('logo',$blue),@('logo-navy',$navy),@('logo-white',$white))) {
    Write-AvaSvg ($v[0]+'.svg') '100 100' 'آ' ('<path fill="'+$v[1]+'" d="'+$mark+'"/>')
}
foreach($v in @(@('light',$blue,$navy),@('dark',$ice,$white),@('navy',$navy,$navy),@('blue',$blue,$blue))) {
    $art = '<path transform="translate(-10 -8) scale(1.2)" fill="'+$v[1]+'" d="'+$mark+'"/>'
    $art += '<g transform="translate(114 2)" fill="'+$v[2]+'" fill-rule="evenodd"><path d="'+$latin+'"/><path fill-opacity=".4" d="'+$divider+'"/><path d="'+$persian+'"/></g>'
    Write-AvaSvg ('logo-horizontal-'+$v[0]+'.svg') '498 106' 'Ava · آوا' $art
}
function Save-AvaVisual($visual,[int]$width,[int]$height,$name) {
    $bmp = [Windows.Media.Imaging.RenderTargetBitmap]::new($width,$height,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bmp.Render($visual)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
    $stream = [IO.File]::Create((Join-Path $dest $name))
    try { $encoder.Save($stream) } finally { $stream.Dispose() }
}
function Paint-AvaIcon($dc,$x,$y,$size) {
    $dc.PushTransform([Windows.Media.TranslateTransform]::new($x,$y))
    $dc.PushTransform([Windows.Media.ScaleTransform]::new($size/100,$size/100))
    $dc.DrawGeometry((New-AvaTileBrush),$null,[Windows.Media.Geometry]::Parse($tile))
    $shape = if($size -le 24){$small}else{$mark}
    $dc.DrawGeometry((New-AvaBrush $white),$null,[Windows.Media.Geometry]::Parse($shape))
    $dc.Pop()
    $dc.Pop()
}
$icoSizes = @(256,128,96,64,48,40,32,24,20,16)
foreach($n in @(@(1024,512)+$icoSizes)) {
    $visual = [Windows.Media.DrawingVisual]::new()
    $dc = $visual.RenderOpen()
    Paint-AvaIcon $dc 0 0 $n
    $dc.Close()
    Save-AvaVisual $visual $n $n "app-icon-$n.png"
}
$writer = [IO.BinaryWriter]::new([IO.File]::Create((Join-Path $dest 'Ava.ico')))
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$icoSizes.Count)
    $offset = 6+16*$icoSizes.Count
    foreach($n in $icoSizes) {
        $size = (Get-Item -LiteralPath (Join-Path $dest "app-icon-$n.png")).Length
        $writer.Write([byte]($n%256))
        $writer.Write([byte]($n%256))
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([uint32]$size)
        $writer.Write([uint32]$offset)
        $offset += $size
    }
    foreach($n in $icoSizes) {
        $writer.Write([IO.File]::ReadAllBytes((Join-Path $dest "app-icon-$n.png")))
    }
} finally { $writer.Dispose() }

function Paint-AvaWordmark($dc,$x,$y,$scale,$accent,$ink) {
    $dc.PushTransform([Windows.Media.TranslateTransform]::new($x,$y))
    $dc.PushTransform([Windows.Media.ScaleTransform]::new($scale,$scale))
    $dc.PushTransform([Windows.Media.TranslateTransform]::new(-10,-8))
    $dc.PushTransform([Windows.Media.ScaleTransform]::new(1.2,1.2))
    $dc.DrawGeometry((New-AvaBrush $accent),$null,[Windows.Media.Geometry]::Parse($mark))
    $dc.Pop()
    $dc.Pop()
    $dc.PushTransform([Windows.Media.TranslateTransform]::new(114,2))
    $dc.DrawGeometry((New-AvaBrush $ink),$null,[Windows.Media.Geometry]::Parse("$latin $persian"))
    $dc.PushOpacity(.4)
    $dc.DrawGeometry((New-AvaBrush $ink),$null,[Windows.Media.Geometry]::Parse($divider))
    $dc.Pop()
    $dc.Pop()
    $dc.Pop()
    $dc.Pop()
}
function Paint-AvaCaption($dc,$text,$x,$y,$size,$color) {
    $face = [Windows.Media.Typeface]::new('Segoe UI Semibold')
    $run = [Windows.Media.FormattedText]::new($text,[Globalization.CultureInfo]::InvariantCulture,[Windows.FlowDirection]::LeftToRight,$face,$size,(New-AvaBrush $color),1.0)
    $dc.DrawText($run,[Windows.Point]::new($x,$y))
}
$visual = [Windows.Media.DrawingVisual]::new()
$dc = $visual.RenderOpen()
$dc.DrawRectangle((New-AvaBrush $white),$null,[Windows.Rect]::new(0,0,1200,750))
$dc.DrawRectangle((New-AvaBrush '#F1F6FE'),$null,[Windows.Rect]::new(0,0,410,460))
Paint-AvaIcon $dc 80 105 250
Paint-AvaWordmark $dc 495 50 1.24 $blue $navy
$dc.DrawRectangle((New-AvaBrush $navy),$null,[Windows.Rect]::new(410,230,790,230))
Paint-AvaWordmark $dc 495 280 1.24 $ice $white
Paint-AvaCaption $dc 'Windows icon sizes' 62 505 23 $navy
$x = 62
foreach($n in @(96,64,48,40,32,24,20,16)){
    Paint-AvaIcon $dc $x (648-$n) $n
    Paint-AvaCaption $dc ([string]$n) ($x+$n/2-9) 667 16 '#506280'
    $x += $n+33
}
$x = 710
Paint-AvaCaption $dc 'Ava colors' $x 505 23 $navy
foreach($c in @($navy,$blue,$ice)){
    $dc.DrawRoundedRectangle((New-AvaBrush $c),$null,[Windows.Rect]::new($x,552,126,96),15,15)
    Paint-AvaCaption $dc $c $x 667 17 $navy
    $x += 150
}
$dc.Close()
Save-AvaVisual $visual 1200 750 'brand-guide-preview.png'
Write-Output "Generated Ava artwork in $dest"
