# pwsh -NoProfile -File scripts/check-move33.ps1
# Compile the player motor and its independent brake study in memory.
$ErrorActionPreference = 'Stop'
$game = Join-Path $PSScriptRoot '../Assets/Amherst'
Add-Type -CompilerOptions '/define:AMHERST_TESTS' -Path @(
    "$game/Move33.cs"
    "$game/Weight134Action.cs"
    "$game/Weight134Footing.cs"
    "$game/Weight134Body.cs"
    "$PSScriptRoot/Move33Tests.cs"
)
exit [Amherst.CheckMove33]::Main()
