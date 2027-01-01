# Run the same planar step as Move10 with the editor's bundled Roslyn and managed math.
$ErrorActionPreference = 'Stop'
$editor = $env:UNITY_EDITOR
if (!$editor) { $editor = "$env:ProgramFiles/Unity/Hub/Editor/6000.7.0f1/Editor/Unity.exe" }
$data = Join-Path (Split-Path $editor) 'Data'
$sdk = Join-Path $data 'DotNetSdk'
$compiler = (Get-Item "$sdk/sdk/*/Roslyn/bincore/csc.dll" | Select-Object -Last 1).DirectoryName
$refs = (Get-Item "$sdk/packs/Microsoft.NETCore.App.Ref/*/ref/net*" | Select-Object -Last 1).FullName
$out = New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString()))
try {
    $core = Join-Path $out 'UnityEngine.CoreModule.dll'
    Copy-Item -LiteralPath "$data/Managed/UnityEngine/UnityEngine.CoreModule.dll" -Destination $core
    $rsp = Join-Path $out 'refs.rsp'
    Get-ChildItem -Path "$refs/*.dll" | ForEach-Object { '-r:"' + $_.FullName + '"' } | Set-Content -Encoding UTF8 -LiteralPath $rsp
    $test = Join-Path $out 'Move277Tests.dll'
    & "$sdk/dotnet.exe" "$compiler/csc.dll" -nologo -langversion:9 "-out:$test" "-r:$core" "@$rsp" `
        "$PSScriptRoot/../Assets/Amherst/Move277Motor.cs" "$PSScriptRoot/Move277Tests.cs"
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    & "$sdk/dotnet.exe" exec --runtimeconfig "$compiler/csc.runtimeconfig.json" $test
    exit $LASTEXITCODE
} finally {
    Get-ChildItem -LiteralPath $out.FullName -File | Remove-Item
    Remove-Item -LiteralPath $out.FullName
}
