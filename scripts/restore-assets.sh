#!/usr/bin/env bash
# Copy the art and map files that are not in Git into this worktree.
# Run it before opening Unity here: Unity deletes the .meta file of any asset it
# cannot find, and those hold the GUIDs that scenes and prefabs point to.
#
#   restore-assets.sh           copy from ../workspace/Unity
#   restore-assets.sh <path>    copy from another complete checkout of the game
set -euo pipefail

cd "$(dirname "$0")"
root=$(git rev-parse --show-toplevel)
main=$(git worktree list --porcelain | sed -n '1s/^worktree //p')
from=${1:-$(dirname "$main")/workspace/Unity}
if [ ! -d "$from/Assets" ]; then
  echo "No game checkout at $from. In workspace, run: git submodule update --init && python assets.py" >&2
  exit 1
fi
from=$(cd "$from" && pwd)
cd "$root"

# Bring back .meta files that an earlier Unity run deleted, but not ones you removed with their asset.
while IFS= read -r -d '' meta; do
  [ -n "$(git ls-files -- "${meta%.meta}")" ] || git checkout --quiet -- "$meta"
done < <(git ls-files -z --deleted -- 'Assets/*.meta')

# The town bank is outside the Unity submodule, including its manifest.
# A complete game checkout can also supply the bank and its Unity metadata.
bank=Assets/StreamingAssets/Sound/bank
sourceBank="$from/$bank"
if [ -f "$from/../town/sound/bank/bank.json" ]; then
  sourceBank="$from/../town/sound/bank"
fi
if [ ! -s "$sourceBank/bank.json" ]; then
  echo "Missing town sound bank at $sourceBank. Restore workspace/town/sound/bank or supply a complete game checkout." >&2
  exit 1
fi
python=python3
command -v python3 >/dev/null || python=python
"$python" - "$sourceBank" "$bank" <<'PY'
import json, pathlib, shutil, sys
source, bank = map(pathlib.Path, sys.argv[1:])
manifest = source / "bank.json"
sounds = json.loads(manifest.read_text())["sounds"]
files = {source / sound["file"] for sound in sounds.values()}
missing = [p.name for p in files if not p.is_file() or p.stat().st_size <= 44]
if len(files) != 166 or len(sounds) != 166 or missing:
    sys.exit(f"Incomplete town sound bank ({len(files)-len(missing)}/166): {', '.join(sorted(missing))}")
bank.mkdir(parents=True, exist_ok=True)
if not source.samefile(bank):
    for path in [manifest, *files]:
        shutil.copyfile(path, bank / path.name)
    for path in [source, manifest, *files]:
        meta = path.with_name(path.name + ".meta")
        dest = bank.with_suffix(".meta") if path == source else bank / meta.name
        if meta.is_file() and not dest.exists():
            shutil.copyfile(meta, dest)
print("Town sound bank: 166 WAVs and bank.json.")
PY

copied=0 missing=()
while IFS= read -r -d '' meta; do
  asset=${meta%.meta}
  [ -e "$asset" ] && continue
  [ -n "$(git ls-files -- "$asset")" ] && continue    # in Git, so you removed it yourself
  if [ -f "$from/$asset" ]; then
    mkdir -p "$(dirname "$asset")"
    cp "$from/$asset" "$asset"
    copied=$((copied + 1))
  else
    missing+=("$asset")
  fi
done < <(git ls-files -z -- 'Assets/*.meta')

echo "Copied $copied files."
if [ ${#missing[@]} -gt 0 ]; then
  echo "Do not open Unity yet. ${#missing[@]} files are missing from $from:" >&2
  printf '  %s\n' "${missing[@]}" >&2
  echo "See TOWN-FILES.md for the large map files; the rest come from python assets.py in workspace." >&2
  exit 1
fi
echo "This worktree is ready for Unity."
