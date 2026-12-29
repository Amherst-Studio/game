param([Parameter(Mandatory=$true)][string]$Work)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$work=(Resolve-Path $Work).Path
$rows=@(
'Acorn|evening|Common acorn lamp',
'LitterBin|three|Steel litter bin',
'Bench|three|Park bench',
'Firewood|three|Split firewood',
'HoseReel|three|Hose reel',
'Squirrel|three|Gray squirrel',
'Pigeon|flight|Pigeon in flight',
'Crow|three|Crow',
'Chicken|three|Hen',
'Dog|three|Saddleback dog',
'CornStalks|three|Bound corn',
'HaySquare|three|Twine-tied bale',
'Wreath|front|Maple wreath',
'Wheelbarrow|three|Garden wheelbarrow',
'YardSign|three|Painted yard sign',
'MumGold|three|Gold mum',
'MumRust|evening|Rust mum',
'MumPurple|three|Purple mum',
'FarmStand|three|Roadside stand',
'FarmStand|counter|Stand counter',
'MarketApples|three|Apples and pears',
'MarketBread|counter|Bread and honey',
'MarketFlowers|three|Market flowers',
'Parcel|three|Taped parcel',
'Garage|front|Garage workbench',
'ShopOpen|evening|Open and hours',
'ShopClosed|three|Closed and hours',
'ForSale|three|Home for sale',
'Business|front|Business for sale',
'Sold|evening|Sold and coir mat')
$w=2000;$h=2694
$sheet=New-Object Drawing.Bitmap $w,$h
$g=[Drawing.Graphics]::FromImage($sheet)
$g.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$g.Clear([Drawing.Color]::FromArgb(24,34,36))
$f=New-Object Drawing.Font 'Segoe UI',20,([Drawing.FontStyle]::Bold),([Drawing.GraphicsUnit]::Pixel)
$heading=New-Object Drawing.Font 'Segoe UI',34,([Drawing.FontStyle]::Bold),([Drawing.GraphicsUnit]::Pixel)
$cream=New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(240,236,219))
$gold=New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(220,176,111))
$g.DrawString('AMHERST    /    Town, season and animals',$heading,$cream,29,19)
$g.DrawString('PROPS 32     /     EEVEE     /     METRIC',$f,$gold,1575,32)
for($i=0;$i -lt $rows.Count;$i++){
    $k,$view,$label=$rows[$i].Split('|')
    $im=[Drawing.Image]::FromFile("$work/renders/$k-$view.png")
    $x=[int](34+390*($i%5));$y=[int](87+430*[math]::Floor($i/5))
    $width=372;$height=372
    $scale=[Math]::Max($width/$im.Width,$height/$im.Height)
    if($k -eq 'Acorn'){$scale=$height/$im.Height}
    $sw=[int]($width/$scale);$sh=[int]($height/$scale)
    if($k -eq 'Acorn'){
        $g.FillRectangle([Drawing.Brushes]::DarkSlateGray,$x,$y,$width,$height)
        $sw=$im.Width;$width=[int]($sw*$scale);$x+=[int]((372-$width)/2)
    }
    $dest=New-Object Drawing.Rectangle $x,$y,$width,$height
    $source=New-Object Drawing.Rectangle ([int](($im.Width-$sw)/2)),([int](($im.Height-$sh)/2)),$sw,$sh
    $g.DrawImage($im,$dest,$source,[Drawing.GraphicsUnit]::Pixel)
    $im.Dispose()
    $x=[int](34+390*($i%5))
    $g.DrawString(('{0:00}' -f ($i+1)),$f,$gold,$x,($y+8+$height))
    $g.DrawString($label,$f,$cream,($x+42),($y+8+$height))
}
$sheet.Save("$work/sheet.png",[Drawing.Imaging.ImageFormat]::Png)
$small=New-Object Drawing.Bitmap $sheet,900,1212
$small.Save("$work/preview.png",[Drawing.Imaging.ImageFormat]::Png)
$small.Dispose();$g.Dispose();$sheet.Dispose()
