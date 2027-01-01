"""Run in Bash from the game root with the Unity .NET 10 SDK,
Python 3.11+ and NumPy. Set DOTNET_ROOT, W (workspace 09bb935e), D (flat
locked survey/grading/reservoirs/overpasses/index/world/campus10 .bin,
rural.json at c64059be and #416 boltwood.json), T (existing scratch output).

# The terrain reference is pinned to the original WorldData, not the current map.
git cat-file blob b0fd2495beeaa05b91d8724231a1046d3f0a910c > "$T/WorldData.cs"
python3 -B scripts/boltwood_fixture.py "$D" "$T" "$W" "$T"
sdk="$DOTNET_ROOT/sdk/$("$DOTNET_ROOT/dotnet" --version)"
refs=()
for f in "$DOTNET_ROOT"/packs/Microsoft.NETCore.App.Ref/10.*/ref/net10.0/*.dll; do refs+=("-r:$f"); done
"$DOTNET_ROOT/dotnet" "$sdk/Roslyn/bincore/csc.dll" -langversion:latest -warnaserror -deterministic -out:"$T/contact.dll" "${refs[@]}" Assets/Amherst/{BoltwoodSupport.cs,BoltwoodContact.cs,Rally21Rows.cs,Vehicles13/*.cs} scripts/{VehicleSim,BoltwoodContactTests}.cs
"$DOTNET_ROOT/dotnet" exec --runtimeconfig "$sdk/dotnet.runtimeconfig.json" "$T/contact.dll" "$D/boltwood.json" "$T/grid.bin" "$T/overlays.bin"
"""
import gzip, zlib
import hashlib
import json
import math
import struct
import sys
from functools import lru_cache
from pathlib import Path

import numpy as np
data, source, ws, dest = map(Path, sys.argv[1:])
output=dest/"grid.bin"

def require(test, message):
    if not test:
        print('STALE', message)
        sys.exit(2)


def blob(file, expected):
    b = file.read_bytes()
    digest = hashlib.sha1(f'blob {len(b)}\0'.encode() + b).hexdigest()
    require(digest == expected, file.name)
    return b


blob(source/'WorldData.cs','b0fd2495beeaa05b91d8724231a1046d3f0a910c')
lock = json.loads(blob(ws / 'asset-lock.json', 'bd12d8b1d2511d073c9211aeaf3eb253a82abc62'))
hashes = {Path(k).name: v for group in lock.values() for k, v in group['files'].items()
          if k.startswith('Unity/Assets/')}
for name in 'survey.bin grading.bin reservoirs.bin overpasses.bin index.bin world.bin'.split():
    with (data / name).open('rb') as stream:
        require(hashlib.file_digest(stream, 'sha256').hexdigest() == hashes[name], name)
plan = json.loads(blob(data / 'boltwood.json', '3983faf0d3ec9dc33a84038ea87a0cd04f21cf07'))
rural = json.loads(blob(data / 'rural.json', 'c4343a4bbfb1c44ce98a45fe332e3d2e53cb969c'))
campus = blob(data / 'campus10.bin', '07b3e9c6b4429c14b7ed3a1f92e5ef12270ddcf8')
ramp = plan['ramp']
(cx, mouth, top), (_, toe, bottom) = ramp['profile']
lower = plan['lower_height']
target = plan['design_headroom']['metres']
require(target == 2.1336 and bottom == lower and ramp['clear_height'] is None, 'vertical contract')
west, north, east, south = plan['bounds']
require(not any(-360 < x < -270 and 1460 < y < 1540 for x, y, _ in rural['adjustments']), 'rural')
_, _, i0, j0, ni, nj = struct.unpack_from('<6i', campus)
require(j0 + nj < 3580, 'campus')
with gzip.open(data / 'reservoirs.bin') as water:
    _, count, pages, _ = struct.unpack('<4i', water.read(16))
    water.read(4 * count)
    for _ in range(pages):
        x, y, body = struct.unpack('<hhB', water.read(5))
        require((x, y) not in [(-3, 10), (-2, 10)], 'reservoir')
        if not body:
            water.read(48 * 48 * 3)

# WorldData.Surveyed / Vertex / Height, local cells only.
spans = json.loads((data / 'overpasses.bin').read_bytes())
for bridge in spans['bridges']:
    reach = bridge['end'] + bridge['half'] + 12
    require(math.dist((cx, 1500), (bridge['x'], bridge['z'])) > reach + 60, 'bridge')
overrides = dict(zip(spans['vertices'][::2], spans['vertices'][1::2]))
survey = np.fromfile(data / 'survey.bin', '<i2').reshape(3900, 5500)
patch = dict(np.fromfile(data / 'grading.bin', [('k', '<i4'), ('d', '<i2', (48, 48))]))


@lru_cache(None)
def vertex(x, y):
    i, j = (x + 10800) // 3, (y + 9300) // 3
    base = sum(int(survey[v // 2, u // 2]) for u in (i, i+1) for v in (j, j+1)) * .0125 - 95
    page = patch.get(i // 48 + j // 48 * 256)
    mm = 0 if page is None else page[j % 48, i % 48]
    override = overrides.get(i + 11000*j)
    if override is not None:
        mm = round(override - base * 1000)
    return base + .001 * mm


np.array([[vertex(x,y) for x in range(-354,-269,3)] for y in range(1464,1540,3)],'<f').tofile(output)
require(hashlib.sha256(output.read_bytes()).hexdigest() ==
        '08bcd8682908b8e4766a8d7043b0de46d2846c1e942de1c18ea5716c928959ba', 'fixture')

o,n,_=json.loads((data/'index.bin').read_bytes())['-3,10'][:3]
with (data/'world.bin').open('rb') as f:
    f.seek(o)
    b=zlib.decompress(f.read(n))
m=int.from_bytes(b[:4],'little')
t,c=np.split(np.frombuffer(b[4+m+288*288*4:],'<f').reshape(-1,3,3),2)
q=(t[:,:,0].min(1)<-305.2852)&(t[:,:,0].max(1)>-313.5148)&(t[:,:,2].min(1)<1494)&(t[:,:,2].max(1)>1467)
if np.unique(c[q,0,0],return_counts=True)[1].tolist()!=[24,12]:raise ValueError('unexpected overlays')
t[q].tofile(dest/'overlays.bin')
