param([string]$Work)
Add-Type -AssemblyName System.Drawing
$root=(Resolve-Path $Work).Path
$names='axe','crowbar','hammer','sledgehammer','bat','shotgun','revolver','rifle','smg'
$labels='Ax','Crowbar','Claw hammer','Sledgehammer','Baseball bat','Double-barreled shotgun','Revolver','Hunting rifle','Old submachine gun'
function Draw-Panel($canvas,$key,$x,$y,$width,$height) {
    $pic=[Drawing.Image]::FromFile("$root/renders/$key.png")
    $scale=[Math]::Min($width/$pic.Width,$height/$pic.Height)
    $dw=[int]($pic.Width*$scale)
    $dh=[int]($pic.Height*$scale)
    $canvas.DrawImage($pic,[int]($x+($width-$dw)/2),[int]($y+($height-$dh)/2),$dw,$dh)
    $pic.Dispose()
}

$keys=@($names | ForEach-Object {"$_-quarter"})
$keys+='bus-quarter','bus-seat','police-night1','pumper-quarter','tractor-quarter','club-row'
$labels+='Valley Bus 07','Shuttle cabin','Police roof lenses','Amherst Fire   /   Engine 1','Farm tractor','Club motorcycles'
$keys+='room-floor','room-counter','room-case','room-labels','room-rack','room-shoes','room-bike','room-weights','room-tent','room-basketball','room-balls','room-football'
$labels+='Sporting goods','Gun counter','Felt display case','Cartons','Shirts and hangers','Shoe wall','Bicycles','Bench and plates','Dome tent','Basketballs','Soccer balls and volleyballs','Footballs and tennis balls'
$sheet=New-Object Drawing.Bitmap 2148,3894
$g=[Drawing.Graphics]::FromImage($sheet)
$g.Clear([Drawing.Color]::FromArgb(20,27,33))
$g.InterpolationMode='HighQualityBicubic'
$g.TextRenderingHint='AntiAliasGridFit'
$font=New-Object Drawing.Font 'Segoe UI',19
$format=New-Object Drawing.StringFormat
$format.Alignment=[Drawing.StringAlignment]::Center
for($i=0;$i -lt $keys.Count;$i++){
    $x=24+($i%3)*708
    $y=22+[Math]::Floor($i/3)*430
    Draw-Panel $g $keys[$i] $x $y 684 365
    $g.DrawString($labels[$i],$font,[Drawing.Brushes]::White,([Drawing.PointF]::new(($x+342),($y+369))),$format)
}
$sheet.Save("$root/sheet.png",[Drawing.Imaging.ImageFormat]::Png)
$small=New-Object Drawing.Bitmap 1074,1947
$view=[Drawing.Graphics]::FromImage($small)
$view.InterpolationMode='HighQualityBicubic'
$view.DrawImage($sheet,0,0,1074,1947)
$small.Save("$root/src/check-sheet.png",[Drawing.Imaging.ImageFormat]::Png)
$view.Dispose()
$small.Dispose()
$g.Dispose()
$font.Dispose()
$format.Dispose()
$sheet.Dispose()
