param([string[]]$Names,[switch]$Best,[string]$Work=(Split-Path $PSScriptRoot))
Add-Type -AssemblyName System.Drawing
$b=(Resolve-Path $Work).Path
if(!$Names){$Best=$true;$Names='Chest-quarter Open-quarter Skid-quarter Block-quarter Cord-quarter Cover-quarter Ties-quarter Salvage-quarter Rail-quarter Hearth-quarter Chair-quarter Erratic-quarter Granite-quarter Gravel-quarter Fence-quarter Trestle-quarter Pry-quarter Studs-quarter Lumber-quarter Privy-quarter Nails-quarter Cabinet-quarter Shipping-quarter Cases-quarter Locker-quarter Picnic-quarter Folding-quarter Ballgame-quarter Barn-quarter G01-day Pitchfork-quarter Bale-quarter Ruin-quarter Stand-quarter Wagon-quarter Produce-quarter Lantern-night Blind-quarter Raft-quarter BayArch-front BayArch-quarter Helmet-quarter Tape-quarter Wrapped-quarter Results-front Entrance-front Paddock-quarter StreetGate-night RallySTART-quarter RallyFINISH-night RallyTable-quarter RallyFence-evening RallyTape-quarter RallyBarrier-quarter RallyLeft-front RallyRight-quarter RallyWarning-front RallySPLIT1-front RallySPLIT2-quarter Distance250-quarter Distance500-front Distance750-quarter Distance1000-front Distance1250-quarter Distance1500-night Distance1750-front Distance2000-quarter Lunchbox-quarter Vane-front Decoy-evening Handbell-quarter Spyglass-evening'.Split(' ')}
$views='front','side','quarter','far','evening','night'
if($Best){$w=540;$h=405;$cols=3;$rows=[int][Math]::Ceiling($Names.Count/3);$list=$Names}
else{$w=310;$h=232;$cols=3;$rows=2;$list=$views}
$canvas=New-Object Drawing.Bitmap ($cols*$w),($rows*($h+32))
$g=[Drawing.Graphics]::FromImage($canvas)
$g.Clear([Drawing.Color]::FromArgb(29,32,35))
$g.InterpolationMode='HighQualityBicubic'
$font=New-Object Drawing.Font 'Segoe UI',12
for($i=0;$i -lt $list.Count;$i++){
    $label=$list[$i]
    if($Best){$file=$label}else{$file=$Names[0]+'-'+$label}
    $img=[Drawing.Image]::FromFile("$b/renders/$file.png")
    $x=($i%$cols)*$w;$y=[int][math]::Floor($i/$cols)*($h+32)
    $g.DrawImage($img,($x+4),($y+4),($w-8),($h-6))
    $caption=$file.Replace('-','  /  ')
    if($Best){
        $caption=$file.Split('-')[0]
        $caption=switch($caption){
            'G01' {'G01   /   Barn interior'}
            'Chest' {'Ammunition chest'}
            'Open' {'Ammunition chest   /   Open'}
            'BayArch' {if($file.EndsWith('front')){'Bay Road   /   Red'}else{'Bay Road   /   Green'}}
            'Cover' {'Firewood   /   Gray tarp'}
            'Cord' {'Stacked firewood'}
            'Erratic' {'Fieldstone'}
            'Ballgame' {'Glove and baseball'}
            'Stand' {'Ladder stand'}
            'Vane' {'Copper weathervane'}
            'Pry' {'Loose boards'}
            'Results' {'Results   /   Sample text'}
            'Privy' {'Portable toilet'}
            'Salvage' {'Salvaged ties and plates'}
            'Skid' {'Chest skid'}
            'Shipping' {'Shipping crate'}
            'Produce' {'Wagon crate'}
            'RallySPLIT1' {'Rally   /   Split 1'}
            'RallySPLIT2' {'Rally   /   Split 2'}
            'RallySTART' {'Rally   /   Start'}
            'RallyFINISH' {'Rally   /   Finish'}
            'RallyTable' {'Farm stand'}
            'Wrapped' {'Film-wrapped bale'}
            default {$caption -creplace '([a-z])([A-Z0-9])','$1 $2'}
        }
    }
    $g.DrawString($caption,$font,[Drawing.Brushes]::White,$x+10,$y+$h+4)
    $img.Dispose()
}
$path=if($Best){"$b/sheet.png"}else{"$b/"+$Names[0]+".png"}
$canvas.Save($path,[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$canvas.Dispose();$font.Dispose()