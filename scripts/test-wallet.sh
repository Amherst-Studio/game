#!/usr/bin/env bash
# No Unity project import or player profile needed. Override UNITY_MONO for other editor installs.
set -euo pipefail
cd "$(dirname "$0")/.."
mono=${UNITY_MONO:-/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/Resources/Scripting/MonoBleedingEdge}
out=$(mktemp -d)
trap 'rm -f "$out/WalletTests.exe"; rmdir "$out"' EXIT
"$mono/bin/mono" "$mono/lib/mono/4.5/mcs.exe" -checked+ -out:"$out/WalletTests.exe" Assets/Amherst/Wallet.cs scripts/WalletTests.cs
"$mono/bin/mono" "$out/WalletTests.exe"
