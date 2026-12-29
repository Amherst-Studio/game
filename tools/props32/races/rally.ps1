# Rasterize Barlow in path space. No installed fonts are required.
param([string]$Work)
Add-Type -AssemblyName System.Drawing
$fonts=New-Object Drawing.Text.PrivateFontCollection
$fonts.AddFontFile((Resolve-Path "$Work/input/barlow800.ttf"))
function New-CircuitBrush([string]$hex){
    return [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($hex))
}
function Paint-CircuitText([string]$word,$color,[float]$x,[float]$y,[float]$w,[float]$h,[bool]$rough=$false){
    $p=[Drawing.Drawing2D.GraphicsPath]::new()
    $p.AddString($word,$fonts.Families[0],0,200,[Drawing.PointF]::new(0,0),[Drawing.StringFormat]::GenericTypographic)
    $r=$p.GetBounds()
    $g.TranslateTransform($x,$y)
    $g.ScaleTransform($w/$r.Width,$h/$r.Height)
    $g.TranslateTransform(-$r.X,-$r.Y)
    if($rough){
        $p.Flatten($null,.25)
        $points=$p.PathPoints
        for($i=0;$i -lt $points.Count;$i++){
            $q=$points[$i]
            $points[$i]=[Drawing.PointF]::new($q.X+1.3*($rand.NextDouble()-.5),$q.Y+3.4*[Math]::Sin(.037*$q.X)+2*($rand.NextDouble()-.5))
        }
        $p=[Drawing.Drawing2D.GraphicsPath]::new($points,$p.PathTypes)
    }
    $g.FillPath($color,$p)
    $g.ResetTransform()
    $p.Dispose()
}
$rand=[Random]::new(327)
$white=New-CircuitBrush '#dddcd1'
$black=New-CircuitBrush '#25252a'
$blue=New-CircuitBrush '#244471'
$navy=New-CircuitBrush '#1f3049'
$gold=New-CircuitBrush '#e3ae46'
$red=New-CircuitBrush '#ad4235'
$green=New-CircuitBrush '#36584a'
$image=[Drawing.Bitmap]::new(2048,1152)
$g=[Drawing.Graphics]::FromImage($image)
$g.SmoothingMode='AntiAlias'
$g.FillRectangle($green,0,0,2048,256)
Paint-CircuitText "QUABBIN RALLY CLUB" $white 92 49 1864 158
$g.FillRectangle($gold,0,10,2048,9)
$g.FillRectangle($gold,0,237,2048,9)
$g.FillRectangle($black,0,256,2048,256)
$i=0
foreach($text in 'START','FINISH','SPLIT 1','SPLIT 2'){
    Paint-CircuitText $text $gold (512*$i+34) 311 444 146
    $i++
}
$g.FillRectangle($gold,0,512,1024,320)
$g.FillRectangle($white,1024,512,1024,320)
for($i=0;$i -lt 3;$i++){
    $x=36+150*$i
    $points=[Drawing.PointF[]]@([Drawing.PointF]::new($x,550),[Drawing.PointF]::new(($x+76),550),[Drawing.PointF]::new(($x+142),672),[Drawing.PointF]::new(($x+76),794),[Drawing.PointF]::new($x,794),[Drawing.PointF]::new(($x+66),672))
    $g.FillPolygon($black,$points)
}
Paint-CircuitText 'ROAD' $black 565 536 406 113
Paint-CircuitText 'SLOW' $red 565 680 406 113
for($i=0;$i -lt 8;$i++){
    Paint-CircuitText ([string](250*($i+1))) $black (1024+($i%4)*256+30) (541+[Math]::Floor($i/4)*160) 196 102
}
$g.FillRectangle($white,0,832,2048,320)
Paint-CircuitText "APPLES" $green 66 886 892 202 $true
for($x=1024;$x -lt 2048;$x+=256){
    $g.FillRectangle($red,$x,832,128,320)
}
$image.Save((Join-Path (Resolve-Path $Work) 'input/rally.png'),[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$image.Dispose();$fonts.Dispose()