#!/usr/bin/env bash
# Fetch the hero's hoodie, jeans and sneakers into Assets/PrivateClothes. Run it again to update them.
# They are from Fab, whose licence forbids a public repository, so they live in the private Amherst-Studio/clothes.
# Without access nothing breaks: the hero then wears Epic's shirt and shorts.
set -euo pipefail
root=$(git -C "$(dirname "$0")" rev-parse --show-toplevel)
cache=$(cd "$(git -C "$root" rev-parse --git-common-dir)" && pwd)/amherst-clothes
if [ -d "$cache/.git" ]; then git -C "$cache" pull --quiet --ff-only
elif ! git clone --quiet https://github.com/Amherst-Studio/clothes.git "$cache"; then
  echo "No access to Amherst-Studio/clothes. The game still works; the hero wears a shirt and shorts." >&2; exit 0
fi
[ -d "$cache/PrivateClothes" ] || { echo "Amherst-Studio/clothes holds no clothes yet." >&2; exit 0; }
mkdir -p "$root/Assets/PrivateClothes"
cp -R "$cache/PrivateClothes/." "$root/Assets/PrivateClothes/"
cp "$cache/PrivateClothes.meta" "$root/Assets/PrivateClothes.meta"
echo "The hero's clothes are in Assets/PrivateClothes. Git ignores them; never add them by force."
