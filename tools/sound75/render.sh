set -eu
out=../_builds/sound75
sdk="/c/Program Files/dotnet"
printf '%s\n' '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' > "$out/ride.runtimeconfig.json"
refs=()
for f in "$sdk"/packs/Microsoft.NETCore.App.Ref/10.0.*/ref/net10.0/*.dll; do refs+=("-r:C:${f:2}"); done
src=Assets/Amherst/TownSound
flag=-define:AFTER75
if [ "$1" = before ]; then
  mkdir -p "$out/base"
  for f in "$src"/*.cs; do git show "HEAD:$f" > "$out/base/${f##*/}"; done
  src="$out/base"
  flag=-define:BEFORE75
fi
dotnet "$sdk"/sdk/10.0.302/Roslyn/bincore/csc.dll -nologo -optimize+ -out:"$out/ride.dll" "${refs[@]}" $flag "$src"/*.cs tools/sound75/Ride.cs
dotnet "$out/ride.dll" "$@"
