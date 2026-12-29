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
$image=[Drawing.Bitmap]::new(4096,384)
$g=[Drawing.Graphics]::FromImage($image)
$g.SmoothingMode='AntiAlias'
$g.FillRectangle($blue,0,0,4096,384)
$g.FillRectangle($navy,0,226,4096,158)
$g.FillRectangle($gold,0,12,4096,8)
$g.FillRectangle($gold,0,362,4096,8)
foreach($x in 60,3524){
    for($j=0;$j -lt 5;$j++){
        for($i=0;$i -lt 8;$i++){
            $col=if(($j+$i)%2){$navy}else{$white}
            $g.FillRectangle($col,$x+64*$i,32+64*$j,64,64)
        }
    }
}
Paint-CircuitText 'BAY ROAD CIRCUIT' $white 736 47 2624 156
Paint-CircuitText 'START / FINISH' $gold 1416 249 1264 91
foreach($x in 735,2776){
    for($i=0;$i -lt 8;$i++){
        $g.TranslateTransform(($x+$i*75),255)
        $g.RotateTransform(19)
        $g.FillRectangle($red,0,0,39,80)
        $g.ResetTransform()
    }
}
$image.Save((Join-Path (Resolve-Path $Work) 'input/banner.png'),[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$image.Dispose()
$image=[Drawing.Bitmap]::new(1024,768)
$g=[Drawing.Graphics]::FromImage($image)
$g.SmoothingMode='AntiAlias'
$g.FillRectangle($white,0,0,1024,768)
$g.FillRectangle($green,0,0,1024,192)
Paint-CircuitText 'PADDOCK' $white 98 32 828 128
Paint-CircuitText 'BAY ROAD' $red 109 225 806 120 $true
Paint-CircuitText 'RACES TODAY' $black 105 416 814 124 $true
Paint-CircuitText '9:30 - 19:30' $blue 121 614 782 112 $true
$image.Save((Join-Path (Resolve-Path $Work) 'input/signs.png'),[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$image.Dispose()
$image=[Drawing.Bitmap]::new(1024,512)
$g=[Drawing.Graphics]::FromImage($image)
$g.SmoothingMode='AntiAlias'
$g.Clear([Drawing.Color]::Black)
$letters=Get-Content (Join-Path $Work 'input/glyphs.csv') | ConvertFrom-Csv
$sizes=foreach($letter in $letters){
    $p=[Drawing.Drawing2D.GraphicsPath]::new()
    $p.AddString($letter.glyph,$fonts.Families[0],0,100,[Drawing.PointF]::new(0,0),[Drawing.StringFormat]::GenericTypographic)
    $bounds=$p.GetBounds()
    $p.Dispose()
    $width=[int][Math]::Min(79,[Math]::Ceiling($bounds.Width))
    $height=[Math]::Min(76,$bounds.Height)
    $up=if($letter.glyph -eq "'"){72}elseif($letter.glyph -in @(':','-')){37+$height/2}else{$height}
    Paint-CircuitText $letter.glyph ([Drawing.Brushes]::White) ([int]$letter.x+5) ([int]$letter.y+86-$up) $width $height
    $width
}
[IO.File]::WriteAllText((Join-Path (Resolve-Path $Work) 'widths.txt'),($sizes -join ','))
$image.Save((Join-Path (Resolve-Path $Work) 'input/letters.png'),[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$image.Dispose();$fonts.Dispose()