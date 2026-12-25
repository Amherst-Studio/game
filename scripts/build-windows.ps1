# Builds the Windows game from a command line on a Windows PC. Close the Unity Editor for this folder first.
#   scripts\build-windows.ps1            Builds\Windows\Amherst.exe
#   scripts\build-windows.ps1 -Run       the same, then starts the game
#   scripts\build-windows.ps1 -Unity <path to Unity.exe>
param([string]$Unity = $env:UNITY_EXE, [switch]$Run)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$version = (Get-Content "$root\ProjectSettings\ProjectVersion.txt" | Select-String '^m_EditorVersion: (.+)$').Matches[0].Groups[1].Value.Trim()

if (-not $Unity) {
  $places = @("$env:ProgramFiles\Unity\Hub\Editor")
  $moved = "$env:APPDATA\UnityHub\secondaryInstallPath.json"   # the folder chosen in Unity Hub's settings
  if (Test-Path $moved) { $other = Get-Content $moved -Raw | ConvertFrom-Json; if ($other) { $places += $other } }
  $Unity = $places | ForEach-Object { "$_\$version\Editor\Unity.exe" } | Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $Unity -or -not (Test-Path $Unity)) { Write-Host "Unity $version was not found. Install it in Unity Hub, or pass -Unity <path to Unity.exe>."; exit 1 }

$missing = @('fabric.bin', 'ground.bin', 'groundedge.bin', 'world.bin') | Where-Object { -not (Test-Path "$root\Assets\StreamingAssets\Amherst\$_") }
if ($missing) { Write-Host "Map files are missing: $($missing -join ', '). Run 'python assets.py' in workspace first."; exit 1 }

New-Item -ItemType Directory -Force "$root\Logs" | Out-Null
$log = "$root\Logs\build-windows.log"
$exe = "$root\Builds\Windows\Amherst.exe"
Write-Host "Building with Unity $version. The first build compiles every shader and can take a long time. Log: $log"
if (Test-Path $log) { Remove-Item $log }
$job = Start-Process $Unity -PassThru -ArgumentList @('-batchmode', '-quit', '-projectPath', "`"$root`"",
  '-buildTarget', 'Win64', '-executeMethod', 'BuildAmherst.Windows', '-logFile', "`"$log`"")
$null = $job.Handle      # without this Windows PowerShell loses the exit code
$job.WaitForExit()       # not Start-Process -Wait, which also waits for the compiler Unity leaves running

if (Test-Path $log) {
  Select-String -Path $log -Pattern 'AMHERST build', 'error CS\d+', 'Shader error', 'BuildFailedException', 'another Unity instance' |
    ForEach-Object { $_.Line } | Select-Object -Unique -First 30 | ForEach-Object { Write-Host $_ }
}
if ($job.ExitCode -ne 0 -or -not (Test-Path $exe)) { Write-Host "BUILD FAILED (Unity exit code $($job.ExitCode)). Read $log"; exit 1 }
Write-Host "Built $exe"
if ($Run) { Start-Process $exe }
