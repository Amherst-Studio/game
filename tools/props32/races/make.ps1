# Regenerate only into a working folder. Requires Blender 5.2 and the project's own source images.
# From the Unity project root, supply -Work and -Resources (the complete Assets/Resources folder).
param(
    [Parameter(Mandatory=$true)][string]$Work,
    [Parameter(Mandatory=$true)][string]$Resources,
    [string]$Blender='C:/Program Files/Blender Foundation/Blender 5.2/blender.exe',
    [switch]$Pictures
)
$ErrorActionPreference='Stop'
$python=Join-Path (Split-Path $Blender) '5.2/python/bin/python.exe'
foreach($folder in 'input','out','renders'){
    New-Item -ItemType Directory -Force -Path (Join-Path $Work $folder) | Out-Null
}
$Work=(Resolve-Path $Work).Path
foreach($file in 'Bark.png','barlow800.ttf','Rooms19/grain.png','Rooms19/weave.png','Rooms19/concrete.png'){
    Copy-Item -LiteralPath (Join-Path $Resources $file) -Destination "$Work/input"
}
& "$PSScriptRoot/stencil.ps1" $Work
& $python "$PSScriptRoot/letters.py" $Work
if($LASTEXITCODE){throw "Could not draw the circuit alphabet"}
& "$PSScriptRoot/rally.ps1" $Work
function Invoke-RacesBlender([string]$Script,[string[]]$Subjects=@()){
    & $Blender -b --factory-startup -t 3 --python-exit-code 1 -P "$PSScriptRoot/$Script.py" -- @Subjects $Work
    if($LASTEXITCODE){throw "$Script failed in Blender"}
}
foreach($name in 'atlas','model','circuit','rally','gate','finds'){
    Invoke-RacesBlender $name
}
if($Pictures){
    $circuit='StreetGate','Paddock','BayArch','Results','Entrance','Helmet','Tape','Wrapped'
    $finds='Handbell','Spyglass','Lunchbox','Vane','Decoy'
    $models=(Get-ChildItem "$Work/out" -Filter '*.fbx').BaseName
    $rally=$models | Where-Object {$_ -match '^(Rally|Distance)'}
    $woods=$models | Where-Object {$_ -notin ($circuit+$finds+$rally)}
    Invoke-RacesBlender render ($woods+'Open')
    Invoke-RacesBlender render $circuit
    Invoke-RacesBlender render $rally
    Invoke-RacesBlender render $finds
    Invoke-RacesBlender sites
    & "$PSScriptRoot/sheet.ps1" -Best -Work $Work
}
