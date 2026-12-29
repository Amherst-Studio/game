param([string]$Root)
Add-Type -AssemblyName System.Drawing
$pictures=@("F-pose","F-back","M-pose","B-pose","D-pose","R-pose","C-pose","S-pose","T-pose","T-back","K-pose","J-pose","G-pose","V-pose","W-pose","P-pose","N-pose","L-pose","A-back","E-pose","Straw-pose","Captain-pose","Driver-pose","Beret-pose","Toque-pose","Bucket-pose","Hardhat-pose","Wig-pose","LanternHead-pose","Gourd-pose","StemCap-pose","Cello-back","Pack-back","Folder-pose","Phones-pose","Whistle-pose","Yarn-pose","Slipper-pose","Pizza-pose","Placard-pose","Goose-pose","GiantPumpkin-pose","GiantPumpkin-sunset","Desk-pose","Desk-lamp")
$labels=@("Hattie / Oilskin","Folded hood","White canvas apron","Brown canvas apron","Denim overalls","Terry robe","Choir robe","Star coat","Tweed jacket","Elbow patches","Knit cardigan","Suit jacket","Judge's sash","Safety vest","Marge / Vest","Printed shirt","Short scarf","Long scarf","Draped cape","Cheek stripes","Straw hat","Captain's cap","Driver's cap","Beret","Chef's hat","Bucket hat","Hard hat","Wig and brows","Pumpkin head","Pumpkin suit","Stem cap","Cello case","Hiking pack","Folder and forms","Headphones","Whistle","Knitting","Slipper / Fit study","Pizza box","Placard","Standing goose","Giant pumpkin","Pumpkin at dusk","Sign-in desk","Architect's lamp")
$w=352;$h=418;$cols=5;$footer=56
$sheet=New-Object Drawing.Bitmap ($w*$cols),([int](($h+$footer)*[math]::Ceiling($pictures.Count/$cols)))
$g=[Drawing.Graphics]::FromImage($sheet)
$g.Clear([Drawing.Color]::FromArgb(24,32,37))
$g.InterpolationMode='HighQualityBicubic'
$g.TextRenderingHint='AntiAliasGridFit'
$font=New-Object Drawing.Font 'Segoe UI Semibold',16
for($i=0;$i -lt $pictures.Count;$i++){
    $im=[Drawing.Image]::FromFile((Join-Path $Root ("renders/"+$pictures[$i]+".png")))
    $x=($i%$cols)*$w;$y=[int]([Math]::Floor($i/$cols)*($h+$footer))
    $scale=[Math]::Min(($w-4)/$im.Width,$h/$im.Height)
    $width=[int]($scale*$im.Width);$height=[int]($scale*$im.Height)
    $g.DrawImage($im,[int]($x+($w-$width)/2),[int]($y+$h-$height),$width,$height)
    $im.Dispose()
    $g.DrawString($labels[$i],$font,[Drawing.Brushes]::White,$x+18,$y+$h+10)
}
$sheet.Save((Join-Path $Root 'sheet.png'),[Drawing.Imaging.ImageFormat]::Png)
$font.Dispose();$g.Dispose();$sheet.Dispose()