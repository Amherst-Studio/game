# Run after render.py. References stay outside the worktree.
Add-Type -AssemblyName System.Drawing
$root=(Resolve-Path ../_builds/grip77/round2).Path
function Draw-GripImage($file,$x,$y,$w,$h){
    $img=[Drawing.Image]::FromFile($file)
    $graphics.DrawImage($img,[int]$x,[int]$y,[int]$w,[int]$h)
    $img.Dispose()
}
function Start-GripSheet($width,$height){
    $script:sheet=[Drawing.Bitmap]::new($width,$height)
    $script:graphics=[Drawing.Graphics]::FromImage($sheet)
    $graphics.Clear([Drawing.Color]::FromArgb(25,31,38))
    $graphics.InterpolationMode='HighQualityBicubic'
}
function Save-GripSheet($name){
    $sheet.Save("$root/$name.png",[Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $sheet.Dispose()
}
foreach($i in 1..4){
    $image=[Drawing.Image]::FromFile("$root/match$i.png")
    $w=$image.Width
    $h=$image.Height
    $image.Dispose()
    Start-GripSheet (2*$w+4) $h
    Draw-GripImage (Get-Item "$root/../owner/$i-*.png").FullName 0 0 $w $h
    Draw-GripImage "$root/match$i.png" ($w+4) 0 $w $h
    Save-GripSheet "compare-$i"
}
$font=[Drawing.Font]::new('Segoe UI',10)
Start-GripSheet 1730 (22*153)
$x=0
foreach($who in 'Cameron','Grace'){
    $y=0
    foreach($item in 'pistol','revolver','shotgun','rifle','smg','bat','axe','sledgehammer'){
        $poses=if($item -in 'bat','axe','sledgehammer'){'carry','wind','hit','follow'}else{'carry','aim'}
        foreach($pose in $poses){
            $graphics.DrawString("$who    /    $item    /    $pose",$font,[Drawing.Brushes]::White,$x,$y)
            $dx=$x
            foreach($view in 'front','right','eyes'){
                Draw-GripImage "$root/$who-$item-$pose-$view.png" $dx ($y+18) 240 135
                $dx+=242
            }
            if($poses.Count -eq 2){
                $id=if($item -in 'pistol','revolver'){if($pose -eq 'aim'){2}else{3}}elseif($pose -eq 'aim'){1}else{4}
                Draw-GripImage (Get-Item "$root/../owner/$id-*.png").FullName $dx ($y+18) 134 75
            }
            $y+=153
        }
    }
    $x+=865
}
Save-GripSheet 'overview'
$font.Dispose()
