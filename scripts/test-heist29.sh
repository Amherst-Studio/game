#!/usr/bin/env bash
# Run with .NET 10, without importing the Unity project. Optional argument: another worktree's story folder.
set -euo pipefail
cd "$(dirname "$0")/.."
data=${1:-Assets/StreamingAssets/Activities}
out=$(mktemp -d)
trap 'rm -rf -- "$out"' EXIT
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
before=011252ed7df1ff5deb48626a7d875703a467c061
for name in Book Engine Json Save; do
    cp "Assets/Amherst/Activities/$name.cs" "$out/"
    git show "$before:Assets/Amherst/Activities/$name.cs" |
        sed -e 's/namespace Amherst/namespace Before/g' \
            -e '/public static float Reading(string t)/s/=>.*/=>global::Heist29Tests.ReadingBB5520C(t);/' > "$out/Before$name.cs"
done
cp Assets/Amherst/{Net16Wire,Coop16Engine}.cs scripts/Heist29Tests.cs "$out/"
# Compile the very same driver against both engines, with separate types and save readers.
sed -n '/^namespace Amherst.Activities/,$p' scripts/Heist29Tests.cs | sed 's/namespace Amherst/namespace Before/' > "$out/BeforeDriver.cs"
# Use the SDK's own offline compiler and references. No package restore or user profile.
sdk=$(dotnet --list-sdks | tr -d '\r' | sed -n 's/^\(10\.[^ ]*\) \[\(.*\)\]$/\2\/\1/p' | tail -1)
[[ -n "$sdk" ]] || { echo "Install the .NET 10 SDK to run Heist29 tests" >&2; exit 1; }
if command -v cygpath >/dev/null; then sdk=$(cygpath -m "$sdk"); fi
ref=$(ls -d "$sdk"/../../packs/Microsoft.NETCore.App.Ref/10.*/ref/net10.0 | sort -V | tail -1)
cp "$sdk/Newtonsoft.Json.dll" "$out/"
(
    cd "$out"
    printf '%s\n' "-nologo" "-langversion:9" "-optimize+" "-define:AMHERST_TESTS" "-out:Test.dll" "-r:Newtonsoft.Json.dll" > test.rsp
    printf '%s\n' *.cs >> test.rsp
    printf -- '-r:"%s"\n' "$ref"/*.dll >> test.rsp
    dotnet "$sdk/Roslyn/bincore/csc.dll" @test.rsp
    echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' > Test.runtimeconfig.json
)
dotnet "$out/Test.dll" "$data"
