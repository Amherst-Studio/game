param([string]$Work)
Add-Type -AssemblyName System.Drawing
$fonts=New-Object Drawing.Text.PrivateFontCollection
$fonts.AddFontFile((Resolve-Path "$Work/input/barlow800.ttf"))
$image=New-Object Drawing.Bitmap 512,128
$g=[Drawing.Graphics]::FromImage($image)
$g.SmoothingMode='AntiAlias'
$g.Clear([Drawing.Color]::Black)
$path=New-Object Drawing.Drawing2D.GraphicsPath
$path.AddString("AMMO",$fonts.Families[0],0,112,[Drawing.PointF]::new(0,0),[Drawing.StringFormat]::GenericTypographic)
$rect=$path.GetBounds()
$g.TranslateTransform((512-$rect.Width)/2-$rect.X,(128-$rect.Height)/2-$rect.Y)
$g.FillPath([Drawing.Brushes]::White,$path)
$g.ResetTransform()
foreach($x in 141,219,300,376){$g.FillRectangle([Drawing.Brushes]::Black,$x,0,4,128)}
$image.Save((Join-Path (Resolve-Path $Work) 'input/stencil.png'),[Drawing.Imaging.ImageFormat]::Png)
$path.Dispose();$g.Dispose();$image.Dispose();$fonts.Dispose()