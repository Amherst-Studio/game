# Run from the game root before farm.py. Pass the same WORK directory.
param([Parameter(Mandatory=$true)][string]$Work)
Add-Type -AssemblyName System.Drawing
$Work=(Resolve-Path $Work).Path
$font=New-Object Drawing.Text.PrivateFontCollection
$font.AddFontFile("$Work/barlow800.ttf")
$family=$font.Families[0]
$style=if($family.IsStyleAvailable([Drawing.FontStyle]::Regular)){[Drawing.FontStyle]::Regular}else{[Drawing.FontStyle]::Bold}
$page=New-Object Drawing.Bitmap 2048,2048
$g=[Drawing.Graphics]::FromImage($page)
$g.Clear([Drawing.Color]::Black)
$g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
$rng=New-Object System.Random 321
function Write-BrushLine([string]$Line,[double]$X,[double]$Y,[double]$Width,[double]$Height){
    $row=New-Object Drawing.Drawing2D.GraphicsPath
    $at=0
    foreach($ch in $Line.ToCharArray()){
        if($ch -eq ' '){$at+=32;continue}
        $p=New-Object Drawing.Drawing2D.GraphicsPath
        $p.AddString([string]$ch,$family,[int]$style,100,[Drawing.PointF]::Empty,[Drawing.StringFormat]::GenericTypographic)
        $b=$p.GetBounds()
        $m=New-Object Drawing.Drawing2D.Matrix
        $m.Translate($at-$b.Left,$rng.Next(-2,3))
        $m.Rotate([single]($rng.NextDouble()*3-1.5))
        $m.Scale(1,[single](.977+$rng.NextDouble()*.046))
        $p.Transform($m);$row.AddPath($p,$false)
        $at+=$b.Width+9
        $p.Dispose();$m.Dispose()
    }
    $b=$row.GetBounds()
    $sx=[math]::Min($Width/$b.Width,1.30*$Height/$b.Height)
    $sy=[math]::Min($Height/$b.Height,1.58*$sx)
    $m=New-Object Drawing.Drawing2D.Matrix
    $m.Translate([single]($X-($b.Left+$b.Width/2)*$sx),[single](2048-$Y-($b.Top+$b.Height/2)*$sy))
    $m.Scale([single]$sx,[single]$sy)
    $row.Transform($m);$g.FillPath([Drawing.Brushes]::White,$row)
    $row.Dispose();$m.Dispose()
}
$source=Get-Content Assets/Amherst/Autumn21Mesh.cs -Raw
$block=[regex]::Match($source,'(?s)string\[\] SignTexts = \{(.*?)\};').Groups[1].Value
$labels=[regex]::Matches($block,'"([^"]+)"')
if($labels.Count -ne 14){throw "Unexpected number of yard signs"}
for($i=0;$i -lt 14;$i++){
    $x=if($i -lt 12){256+512*($i%4)}else{1280}
    $y=if($i -lt 12){1192+336*[math]::Floor($i/4)}else{168+336*($i-12)}
    $lines=$labels[$i].Groups[1].Value.Split([string[]]@('\n'),[System.StringSplitOptions]::None)
    for($j=0;$j -lt $lines.Count;$j++){
        Write-BrushLine $lines[$j] $x ($y+($lines.Count-1-2*$j)*62) 458 (190/$lines.Count)
    }
}
Write-BrushLine 'FRESH CIDER  $5 / JUG' 1536 746 976 98
Write-BrushLine 'PAY HERE' 1792 613 468 82
Write-BrushLine 'CIDER' 1792 464 424 104
$page.Save("$Work/letters.png",[Drawing.Imaging.ImageFormat]::Png)
$g.Clear([Drawing.Color]::Black)
Write-BrushLine 'APPLES $3' 128 447 219 70
Write-BrushLine 'BREAD $6' 384 447 219 70
Write-BrushLine 'HONEY $8' 640 447 219 70
$page.Save("$Work/chalk.png",[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$page.Dispose();$font.Dispose()
