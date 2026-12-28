#!/usr/bin/env bash
# Fetch the files that may not be public from the private repository Amherst-Studio/clothes. Run it again to update them.
#   PrivateClothes/  the hero's hoodie, jeans and sneakers, from Fab            -> Assets/PrivateClothes
#   Private/         Asset Store textures, phone names and the intro film       -> the same place under Assets/
# Without access nothing breaks: the hero then wears Epic's shirt and shorts, and the rest is left out.
set -euo pipefail
root=$(git -C "$(dirname "$0")" rev-parse --show-toplevel)
cache=$(cd "$(git -C "$root" rev-parse --git-common-dir)" && pwd)/amherst-clothes
if [ -d "$cache/.git" ]; then git -C "$cache" pull --quiet --ff-only
elif ! git clone --quiet https://github.com/Amherst-Studio/clothes.git "$cache"; then
  echo "No access to Amherst-Studio/clothes. The game still works without its files." >&2; exit 0
fi
[ -d "$cache/PrivateClothes" ] || { echo "Amherst-Studio/clothes holds no clothes yet." >&2; exit 0; }
mkdir -p "$root/Assets/PrivateClothes"
cp -R "$cache/PrivateClothes/." "$root/Assets/PrivateClothes/"
cp "$cache/PrivateClothes.meta" "$root/Assets/PrivateClothes.meta"
if [ -d "$cache/Private" ]; then
  # Only files that Git ignores here, so a private file can never end up in a commit by accident.
  (cd "$cache/Private" && find . -type f ! -name .DS_Store) | sed 's|^\./||' | while IFS= read -r file; do
    git -C "$root" check-ignore -q "Assets/$file" || { echo "Skipped, because Git does not ignore it: Assets/$file" >&2; continue; }
    mkdir -p "$(dirname "$root/Assets/$file")"
    cp "$cache/Private/$file" "$root/Assets/$file"
  done
fi
echo "The private files are in place. Git ignores them; never add them by force."
