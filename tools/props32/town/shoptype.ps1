param([Parameter(Mandatory=$true)][string]$Work)
Add-Type -AssemblyName System.Drawing
$Work=(Resolve-Path $Work).Path
$font=New-Object Drawing.Text.PrivateFontCollection
$font.AddFontFile("$Work/barlow600.ttf")
$family=$font.Families[0]
$style=if($family.IsStyleAvailable([Drawing.FontStyle]::Regular)){[Drawing.FontStyle]::Regular}else{[Drawing.FontStyle]::Bold}
$page=New-Object Drawing.Bitmap 1024,512
$g=[Drawing.Graphics]::FromImage($page)
$g.Clear([Drawing.Color]::Black)
$g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
function Write-ShopType([string]$Line,[double]$X,[double]$Y,[double]$Width,[double]$Height){
    $p=New-Object Drawing.Drawing2D.GraphicsPath
    $p.AddString($Line,$family,[int]$style,100,[Drawing.PointF]::Empty,[Drawing.StringFormat]::GenericTypographic)
    $b=$p.GetBounds()
    $m=New-Object Drawing.Drawing2D.Matrix
    $m.Translate([single]($X-$Width/2),[single](512-$Y-$Height/2))
    $m.Scale([single]($Width/$b.Width),[single]($Height/$b.Height))
    $m.Translate(-$b.Left,-$b.Top)
    $p.Transform($m);$g.FillPath([Drawing.Brushes]::White,$p)
    $p.Dispose();$m.Dispose()
}
Write-ShopType 'CLOSED' 256 100 396 105
Write-ShopType 'HOURS' 160 285 218 45
Write-ShopType '07:00' 160 399 272 81
Write-ShopType '-' 355 398 41 8
Write-ShopType ':' 420 398 11 51
for($i=0;$i -lt 10;$i++){Write-ShopType "$i" (544+64*($i%5)) (306+122*[math]::Floor($i/5)) $(if($i -eq 1){28}else{49}) 91}
$page.Save("$Work/shoptype.png",[Drawing.Imaging.ImageFormat]::Png)
$g.Clear([Drawing.Color]::Black)
Write-ShopType 'FOR SALE' 256 398 431 105
Write-ShopType 'ASK INSIDE' 256 304 292 37
Write-ShopType 'BUSINESS' 768 458 330 46
Write-ShopType 'FOR SALE' 768 375 426 85
Write-ShopType 'ASK INSIDE' 768 301 250 29
Write-ShopType 'SOLD' 256 128 377 123
$page.Save("$Work/sale.png",[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$page.Dispose();$font.Dispose()
