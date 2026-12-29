#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")/.."
out=$(mktemp -d)
sdk=$(dotnet --version)
root=$(cygpath -u "$(dotnet --list-sdks | sed -n "s/^$sdk .*\\[\\(.*\\)\\].*/\\1/p" | tr -d '\r')")
ver=$(dotnet --list-runtimes | awk '$1=="Microsoft.NETCore.App"{v=$2}END{print v}')
runtime="$root/../shared/Microsoft.NETCore.App/$ver"
for lib in System.Private.CoreLib System.Console System.Runtime System.Collections netstandard; do
  printf '%s\n' "-r:\"$(cygpath -m "$runtime/$lib.dll")\""
done > "$out/ref.rsp"
dotnet "$root/$sdk/Roslyn/bincore/csc.dll" -nologo "@$(cygpath -m "$out/ref.rsp")" "-out:$(cygpath -m "$out/test.dll")" scripts/Wreck31Tests.cs Assets/Amherst/Wreck31Damage.cs
printf '{"runtimeOptions":{"framework":{"name":"Microsoft.NETCore.App","version":"%s"}}}' "$ver" > "$out/test.runtimeconfig.json"
dotnet "$out/test.dll"
