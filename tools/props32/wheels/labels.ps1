# powershell -File labels.ps1 <barlow800.ttf> <working directory>
param([string]$FontFile,[string]$Work)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
$face=New-Object Windows.Media.GlyphTypeface ([Uri](Resolve-Path $FontFile).Path)
$canvas=New-Object Windows.Media.DrawingVisual
$g=$canvas.RenderOpen()
$brush=[Windows.Media.Brushes]::White
$index=0
$colors="84402C","344B5B","46583E","6D3329","705428"
foreach($line in '12 GAUGE','9 MM','.38','.308','.45'){
    [UInt16[]]$ids=$line.ToCharArray() | ForEach-Object {$face.CharacterToGlyphMap[[int]$_]}
    [double[]]$widths=$ids | ForEach-Object {$face.AdvanceWidths[$_]*96}
    $point=New-Object Windows.Point 8,($index*128+100)
    $glyph=New-Object Windows.Media.GlyphRun $face,0,$false,96,$ids,$point,$widths,$null,$null,$null,$null,$null,$null
    $color=[Windows.Media.ColorConverter]::ConvertFromString("#"+$colors[$index])
    $ink=New-Object Windows.Media.SolidColorBrush $color
    $g.DrawRectangle($ink,$null,(New-Object Windows.Rect 0,($index*128),512,128))
    $g.DrawRectangle([Windows.Media.Brushes]::Wheat,$null,(New-Object Windows.Rect 7,($index*128+6),498,116))
    $g.DrawRectangle($ink,$null,(New-Object Windows.Rect 11,($index*128+10),490,108))
    $g.PushTransform((New-Object Windows.Media.TranslateTransform ((512-($widths | Measure-Object -Sum).Sum)/2-8),0))
    $g.DrawGlyphRun([Windows.Media.Brushes]::Ivory,$glyph)
    $g.Pop()
    $index++
}
$raw=[IO.File]::ReadAllBytes((Join-Path (Resolve-Path $Work).Path "src/panels.bgra"))
$panels=[Windows.Media.Imaging.BitmapSource]::Create(512,1360,96,96,[Windows.Media.PixelFormats]::Bgra32,$null,$raw,2048)
$g.DrawImage($panels,(New-Object Windows.Rect 0,640,512,1360))
$g.Close()
$bmp=New-Object Windows.Media.Imaging.RenderTargetBitmap 512,2048,96,96,([Windows.Media.PixelFormats]::Pbgra32)
$bmp.Render($canvas)
$encoder=New-Object Windows.Media.Imaging.PngBitmapEncoder
$encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
$stream=[IO.File]::Create((Join-Path (Resolve-Path $Work).Path 'later/sign_dicks.png'))
$encoder.Save($stream)
$stream.Close()
