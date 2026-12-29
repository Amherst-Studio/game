# powershell -File signs.ps1 <barlow800.ttf> <working directory>
param([string]$FontFile,[string]$Work)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
$face=New-Object Windows.Media.GlyphTypeface ([Uri](Resolve-Path $FontFile).Path)
$canvas=New-Object Windows.Media.DrawingVisual
$g=$canvas.RenderOpen()
$brush=[Windows.Media.Brushes]::White
$index=0
foreach($line in 'LOCAL','VALLEY BUS','07','AMHERST FIRE','ENGINE 1'){
    [UInt16[]]$ids=$line.ToCharArray() | ForEach-Object {$face.CharacterToGlyphMap[[int]$_]}
    [double[]]$widths=$ids | ForEach-Object {$face.AdvanceWidths[$_]*96}
    $point=New-Object Windows.Point 8,($index*128+100)
    $glyph=New-Object Windows.Media.GlyphRun $face,0,$false,96,$ids,$point,$widths,$null,$null,$null,$null,$null,$null
    $g.DrawGlyphRun($brush,$glyph)
    $index++
}
$g.Close()
$bmp=New-Object Windows.Media.Imaging.RenderTargetBitmap 1024,640,96,96,([Windows.Media.PixelFormats]::Pbgra32)
$bmp.Render($canvas)
$encoder=New-Object Windows.Media.Imaging.PngBitmapEncoder
$encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
$stream=[IO.File]::Create((Join-Path (Resolve-Path $Work).Path 'src/signs.png'))
$encoder.Save($stream)
$stream.Close()
