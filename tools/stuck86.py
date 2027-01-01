"""Check map geometry for overlaps between opposite one-way roads."""

import argparse
import json
import math
from pathlib import Path
import subprocess


# Count distinct road pairs, including approaches whose closest points are between vertices.
def pairs99(roads, profiles):
    cells, pairs = {}, set()
    for rid, (_, kind, coords, *_) in enumerate(roads):
        direction, _, _, widths = profiles[rid][:4]
        if kind < 1 or not direction:
            continue
        points = list(zip(coords[::2], coords[1::2]))
        half = [w/2 for w in widths] if widths else [[2.85,4.3,5,5.9,7][kind]]*len(points)
        for i, (a,b) in enumerate(zip(points,points[1:])):
            size = math.dist(a,b)
            if not size:
                continue
            f = tuple(direction*(y-x)/size for x,y in zip(a,b))
            radius = max(half[i:i+2])
            rows = [range(math.floor((min(x,y)-radius)/144),math.floor((max(x,y)+radius)/144)+1)
                    for x,y in zip(a,b)]
            for u in rows[0]:
                for v in rows[1]:
                    bucket = cells.setdefault((u,v), [])
                    for oid, x, y, g, h, k in bucket:
                        if oid==rid or (oid,rid) in pairs or f[0]*g[0]+f[1]*g[1]>-.8:
                            continue
                        dx,dy = y[0]-x[0],y[1]-x[1]
                        def gap(t):
                            px = a[0]+(b[0]-a[0])*t-x[0]
                            py = a[1]+(b[1]-a[1])*t-x[1]
                            q = max(0,min(1,(px*dx+py*dy)/(dx*dx+dy*dy)))
                            return math.hypot(px-q*dx,py-q*dy)-half[i]*(1-t)-half[i+1]*t-h*(1-q)-k*q
                        # On each projection interval the gap is convex.
                        cuts = [0,1]
                        slope = (b[0]-a[0])*dx+(b[1]-a[1])*dy
                        for end in (x,y):
                            t = ((end[0]-a[0])*dx+(end[1]-a[1])*dy)/slope
                            if 0<t<1:
                                cuts.append(t)
                        cuts.sort()
                        for lo,hi in zip(cuts,cuts[1:]):
                            for _ in range(32):
                                l,r = (2*lo+hi)/3,(lo+2*hi)/3
                                if gap(l)<gap(r): hi=r
                                else: lo=l
                            if gap((lo+hi)/2)<0:
                                pairs.add((oid,rid))
                                break
                    bucket.append((rid,a,b,f,half[i],half[i+1]))
    return pairs


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--map99", action="store_true", required=True,
                        help="check the restored route data against the committed road rules")
    parser.parse_args()

    routes = Path("Assets/StreamingAssets/Amherst/routes.bin")
    if not routes.is_file():
        parser.error(f"Missing {routes}. Run from a restored Unity checkout.")
    rules = json.loads(subprocess.check_output(["git", "show", "HEAD:Assets/Resources/RoadRules.json"]))
    pairs = pairs99(json.loads(routes.read_bytes())["roads"], rules["profile"])
    print(f"KING99 overlapping opposite one-way pairs: {len(pairs)}")
    if (5079, 5082) not in pairs:
        raise SystemExit("KING99 expected King Street pair 5079/5082 is missing")


if __name__ == "__main__":
    main()
