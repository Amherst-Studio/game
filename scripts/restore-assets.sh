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
