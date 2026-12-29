"""Read-only pavement audit (NumPy, Pillow, .NET SDK).
python scripts/road32.py ../game-feed ../_builds/look32/road-a --map
The map count isolates the land-cover contribution, before site-specific overrides.
"""
import argparse
import csv
import json
import subprocess
import tempfile
import re
from contextlib import contextmanager
from pathlib import Path
import struct
import zlib

import numpy as np
from PIL import Image, ImageDraw, ImageFont

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("project", type=Path)
parser.add_argument("out", type=Path)
parser.add_argument("--map", action="store_true")
args = parser.parse_args()
root = args.project / "Assets/StreamingAssets/Amherst"
resources = args.project / "Assets/Resources"
out = args.out
out.mkdir(exist_ok=True, parents=True)
rules = json.loads((resources / "RoadRules.json").read_bytes())
with (root/"groundedge.bin").open("rb") as f:
    f.seek(-16,2)
    assert struct.unpack("<qq",f.read(16)) == tuple((root/name).stat().st_size for name in ("fabric.bin","ground.bin"))
routes = json.loads((root / "routes.bin").read_bytes())["roads"]
roads = []
dirt = set(json.loads((root/"rural.json").read_bytes())["dirt"])
for rid,(name,kind,line,*_) in enumerate(routes):
    pts = np.asarray(line).reshape(-1,2)
    widths = rules["profile"][rid][3]
    roads.append(np.column_stack((pts,widths or np.full(len(pts),[5.7,8.6,10,11.8,14][kind]))))
for name,width,loose,line,*_ in json.loads((root/"lake/places.json").read_bytes())["roads"]:
    if loose:
        dirt.add(len(roads))
    roads.append(np.column_stack((np.asarray(line).reshape(-1,2),np.full(len(line)//2,width))))
index = json.loads((root / "index.bin").read_bytes())
# Cell centers avoid ownership ties at tile edges.
z, x = np.mgrid[-1009.875:-975:.25, 655.125:700:.25]
ground = np.zeros_like(x)
top = np.zeros_like(x)
mesh = np.full(x.shape, "Ground", dtype="U24")


def pages(name):
    with (root / (name + ".bin")).open("rb") as f:
        f.read(4)
        if name in ("ground", "groundedge", "walks"):
            n, = struct.unpack("<i", f.read(4))
            yield from struct.iter_unpack("<hhii", f.read(n*12))
            return
        if name == "gardens":
            for _ in range(3):
                f.read(struct.unpack("<i", f.read(4))[0])
        while f.peek(1):
            i, j, length = struct.unpack("<hhi", f.read(8))
            extra = f.read(dict(gardens=4, aprons=0, surface=8)[name])
            yield i, j, f.tell(), length, extra
            f.seek(length, 1)


def page(name, key):
    for i, j, pos, length, *extra in pages(name):
        if (i, j) == key:
            with (root / (name + ".bin")).open("rb") as f:
                f.seek(pos)
                return zlib.decompress(f.read(length), -15), extra
    return None, None


def interp(a, u, v):
    # StreetGrid and GroundCut use the same northeast to southwest diagonal.
    i, j = u.astype(int), v.astype(int)
    u, v = u-i, v-j
    return (a[j,i]*np.maximum(0,1-u-v) + a[j,i+1]*np.minimum(u,1-v) +
            a[j+1,i]*np.minimum(v,1-u) + a[j+1,i+1]*np.maximum(0,u+v-1))


def overlay(tri, name):
    lo, hi = tri.min(axis=1), tri.max(axis=1)
    for a,b,c in tri[(hi[:,0]>655)&(lo[:,0]<700)&(hi[:,2]>-1010)&(lo[:,2]<-975)]:
        b,c = b-a,c-a
        d = b[0]*c[2]-b[2]*c[0]
        if abs(d)<1e-7:
            continue
        u = ((x-a[0])*c[2]-(z-a[2])*c[0])/d
        v = ((z-a[2])*b[0]-(x-a[0])*b[2])/d
        h = a[1]+u*b[1]+v*c[1]
        hit = (u>=0)&(v>=0)&(u+v<=1)&(h>top)
        top[hit],mesh[hit] = h[hit],name


def heights():
    h = np.fromfile(root/"survey.bin","<i2").reshape(3900,5500)
    patches = np.fromfile(root/"grading.bin",dtype="<i4,(48,48)<i2")
    grade = {i:g for i,g in patches}
    j,i = np.mgrid[2763:2777,3818:3836]
    # The 6 m survey is bilinear at 3 m nodes. Apply grade before triangulating.
    base = sum(h[(j+v)//2,(i+u)//2].astype(float) for v in (0,1) for u in (0,1))*.0125-95
    for k in np.ndindex(i.shape):
        p = grade.get(i[k]//48+j[k]//48*256)
        if p is not None:
            base[k] += p[j[k]%48,i[k]%48]*.001
    return interp(base,(x+10800)/3-i.min(),(z+9300)/3-j.min())


ground[:] = top[:] = heights()
# Check the paving overlays before attributing a hole to the ground.
assert not any((i,j) in ((4,-7),(4,-8)) for i,j,*_ in rules["index"]), "Recheck paint"
for row in (-8,-7):
    key = 4,row
    off,n,_ = index[f"4,{row}"]
    with (root/"world.bin").open("rb") as file:
        file.seek(off)
        raw = zlib.decompress(file.read(n))
    start = 4+struct.unpack_from("<i",raw)[0]
    overlay(np.frombuffer(raw,"<f4",offset=start+288*288*4).reshape(2,-1,3,3)[0],"World")
    data,extra = page("surface", key)
    if data:
        size, yard = struct.unpack("<ii",extra[0])
        xy = np.frombuffer(data,"<u2",offset=146*146*4+yard).reshape(-1,3,4)[:,:,:2]/450+[576,row*144]
        assert not np.any((xy[:,:,0].max(1)>655)&(xy[:,:,0].min(1)<700)&
                          (xy[:,:,1].max(1)>-1010)&(xy[:,:,1].min(1)<-975)), "Recheck repair mesh"
raw = (resources/"Cherry.bytes").read_bytes()
overlay(np.frombuffer(raw,"<f4",offset=4+8*struct.unpack_from("<i",raw)[0]).reshape(2,-1,3,3)[0],"Cherry house")

# Nominal road outline from the route polyline and its width profile.
gap = np.full_like(x,np.inf)
for road in roads:
    pts = road[:,:2]
    if (pts.min(0)>[728,-947]).any() or (pts.max(0)<[627,-1038]).any():
        continue
    w = road[:,2]/2
    for k,(a,b) in enumerate(zip(pts,pts[1:])):
        dx,dz = b-a
        t = np.clip(((x-a[0])*dx+(z-a[1])*dz)/max(.001,dx*dx+dz*dz),0,1)
        gap = np.minimum(gap,np.hypot(x-a[0]-t*dx,z-a[1]-t*dz)-w[k]-t*(w[k+1]-w[k]))

def field(name):
    result = np.zeros_like(x)
    for row in (-8,-7):
        mask = z//144==row
        data,_ = page(name,(4,row))
        if data:
            a = np.frombuffer(data,"u1").reshape(290,290,4).astype(float)
            avg = (a[:-1,:-1]+a[1:,:-1]+a[:-1,1:]+a[1:,1:])*.25
            result[mask] = interp(avg[:,:,0]-128,(x[mask]-576)*2,(z[mask]-144*row)*2)/60
    return result

survey,edge = field("ground"),field("groundedge")

def classifier(source):
    # Omit texture weights and special shoreline, rally and dam overrides.
    def section(a,b):
        start = source.index(a)
        return source[start:source.index(b,start)]
    text = (section("internal const int Side","internal readonly Color32") +
            section("static float[] Curve","static float Noise") +
            section("static float Mean","internal void Build") +
            section("void Classify","bool rally=") +
            section("for(int z=0;z<Side;z++)for(int x=0;x<Side;x++){","if(origin.x>13744") +
            "}\n" + section("if(!own&&s.walks","if(field&&s.fields") +
            "if(s.loose!=null&&s.loose[k]>=128&&!water&&concrete<=0)asphalt=gravel=-1;\n" +
            section("a[k]=asphalt;","// Keep the grass tint") + "} }\n" +
            section("void LotRows32","// The road along"))
    text = text.replace("a[k]=asphalt;", "bare[k]=prior[k]=a[k]=asphalt;")
    text = text.replace("underLot32[k]=", "bare[k]=underLot32[k]=")
    text = re.sub(r'\b(origin|colour|v|p|q|a|b)\.([xyz])\b',lambda m:m[0][:-1]+m[2].upper(),text)
    text = text.replace(".sqrMagnitude",".LengthSquared()").replace(".magnitude",".Length()")
    return text.replace("beach=false;","").replace("Vector3.zero","Vector3.Zero")


@contextmanager
def compile_cut():
    source = Path("Assets/Amherst/GroundPaving.cs").read_text(encoding="utf-8-sig")
    code = Path(__file__).with_name("Road32.cs").read_text(encoding="utf-8-sig")
    kerb = Path("Assets/Amherst/Kerb17.cs").read_text()
    kerb = kerb[kerb.index("static class Kerb17"):kerb.index("static float Edge")]+"}"
    kerb = re.sub(r'\b(a|b)\.([xy])\b',lambda m:m[0][:-1]+m[2].upper(),kerb)
    kerb = kerb.replace(".sqrMagnitude",".LengthSquared()").replace(".magnitude",".Length()")
    code = code.replace("// KERB",kerb)
    sdk,base = subprocess.check_output(["dotnet","--list-sdks"],text=True).splitlines()[-1].split(" [")
    ver = sdk.split(".")[0]+".0"
    sdk = Path(base.rstrip("]"))/sdk
    libs = sdk.parent.parent/"shared/Microsoft.NETCore.App"
    lib = max(libs.glob(ver+".*"),key=lambda p:int(p.name.split(".")[-1]))
    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp)
        cs = tmp/"Probe.cs"
        cs.write_text(code.replace("// CLASSIFIER",classifier(source)),encoding="utf-8")
        (tmp/"Probe.runtimeconfig.json").write_text(json.dumps({"runtimeOptions":{
            "tfm":"net"+ver,"framework":{"name":"Microsoft.NETCore.App","version":lib.name}}}))
        refs = [f"-r:{p}" for p in lib.glob("*.dll") if p.name.startswith("System.") and not p.name.endswith("Native.dll")]
        subprocess.run(["dotnet",sdk/"Roslyn/bincore/csc.dll","-nologo","-optimize+","-warn:0","-langversion:9",
                        "-define:AMHERST_TESTS","-out:Probe.dll",*refs,cs],cwd=tmp,check=True)
        with subprocess.Popen(["dotnet",tmp/"Probe.dll"],stdin=subprocess.PIPE,stdout=subprocess.PIPE) as proc:
            try:
                proc.stdin.write(struct.pack("<i",len(roads)))
                for rid,road in enumerate(roads):
                    proc.stdin.write(struct.pack("<i?",len(road),rid in dirt)+road.astype("<f4").tobytes())
                yield proc
            finally:
                proc.stdin.write(b"\0")
                proc.stdin.close()
                assert proc.wait()==0


def submit(proc, key, pages, stations=()):
    proc.stdin.write(struct.pack("<?ii",True,key[0]*144,key[1]*144))
    for p in pages:
        proc.stdin.write(struct.pack("<i",len(p) if p is not None else 0))
        if p is not None:
            proc.stdin.write(p)
    proc.stdin.write(struct.pack("<i",len(stations)))
    proc.stdin.write(np.asarray(stations,"<f4").tobytes())
    proc.stdin.flush()
    if len(stations):
        return struct.unpack("<dd",proc.stdout.read(16))
    return np.frombuffer(proc.stdout.read(5*289**2*4),"<f4").reshape(5,289,289)


def local(proc):
    masks = np.zeros((5,*x.shape))
    own = np.zeros_like(x)
    lot = np.zeros_like(x)
    aprons = np.zeros_like(x)
    shoulder = (resources/"Shoulders.bytes").read_bytes()
    for row in (-8,-7):
        key = 4,row
        mask = z//144==row
        u,v = (x[mask]-576)*2,(z[mask]-144*row)*2
        off,n,_ = index[f"4,{row}"]
        with (root/"world.bin").open("rb") as file:
            file.seek(off)
            raw = zlib.decompress(file.read(n))
        start = 4+struct.unpack_from("<i",raw)[0]
        pix = np.frombuffer(raw,"u1",288*288*4,start).copy().reshape(-1,4)
        if row==-8:
            at,donor = np.fromfile(resources/"BendEdge.bytes","<u2",offset=4).reshape(-1,2).T
            pix[at,:3] = pix[donor,:3]
        lot[mask] = pix.reshape(288,288,4)[v.astype(int),u.astype(int),3]==2
        pages = [page(name,key)[0] for name in ("groundedge","aprons","walks","gardens")]
        if pages[0]:
            own[mask] = np.frombuffer(pages[0],"u1").reshape(290,290,4)[1+v.astype(int),1+u.astype(int),3]>=128
        if pages[1]:
            island,drive,loose,slab = np.frombuffer(pages[1],"u1").reshape(290,290,4)[1+v.astype(int),1+u.astype(int)].T
            aprons[mask] = ((island>=80)&(island<208))|(drive>=128)|(loose>=128)|(slab>=128)
        band = 4+290*290*2
        sh = next((shoulder[i+4:i+band] for i in range(0,len(shoulder),band)
                   if struct.unpack_from("<hh",shoulder,i)==key),None)
        fields = submit(proc,key,[pix.tobytes(),*pages,sh])
        for a,f in zip(masks,fields):
            a[mask] = interp(f,u,v)
    before,after,c,g,base = masks
    shapes = np.argmax([np.zeros_like(x),base,c,g],axis=0)
    for label,a in (("before",before),("after",after)):
        material = np.argmax([np.zeros_like(x),a,c,g],axis=0)
        draw(label,lot,own,aprons,shapes,material)
        area = ((gap>0)&(shapes==0)&(material==1)).sum()/16
        print(label,"lot-only asphalt outside road (m2)",area)
        assert area>0 if label=="before" else area==0


def draw(label,lot,own,aprons,shapes,material):
    kinds = np.array(["Turf","Asphalt","Concrete","Gravel"])
    with (out/(label+".csv")).open("w",newline="") as file:
        w = csv.writer(file)
        w.writerow(["x","south","road_gap_m","survey_asphalt_m","edge_asphalt_m","edge_owned",
                    "apron","lot_pixel","without_lot","material","ground_y","top_mesh","top_y"])
        for k in np.ndindex(x.shape):
            w.writerow([x[k],z[k],round(gap[k],3),round(survey[k],3),round(edge[k],3),
                        int(own[k]),int(aprons[k]),int(lot[k]),kinds[shapes[k]],kinds[material[k]],
                        round(ground[k],4),mesh[k],round(top[k],4)])
    img = Image.new("RGB",(1510,1290),"#111b28")
    d = ImageDraw.Draw(img)
    font = ImageFont.truetype("arial.ttf",21)
    d.text((24,14),"Tillson Farm Road    /    "+label+"     •     45 × 35 m     •     0.25 m samples     •     north up",font=font,fill="white")
    for i,(caption,values) in enumerate([
        ("Mapped road   /   developed pixels in gold",np.where(gap<=0,1,lot*4)),
        ("Survey asphalt   /   dim where the survey defers",np.where(edge>0,1+4*(1-own),0)),
        ("Ground material   /   asphalt in gray",material),
        ("Top mesh   /   house in white, road outline in cyan",np.where(mesh=="Ground",material,6))]):
        colors = np.array([[113,139,87],[72,78,87],[189,183,175],[169,143,100],[225,172,74],[97,111,123],[237,240,245]],"u1")
        rgb = colors[values.astype(int)]
        if i==3:
            rgb[np.abs(gap)<.125] = (95,225,255)
        px,py = 24+744*(i%2),90+610*(i//2)
        d.text((px,py-30),caption,font=font,fill="#e0e7eb")
        img.paste(Image.fromarray(rgb).resize((720,560),Image.Resampling.NEAREST),(px,py))
        cx,cy = px+16*2.7,py+16*23.4
        d.ellipse((cx-6,cy-6,cx+6,cy+6),outline="#ff6554",width=3)
    img.save(out/(label+".png"))


def stations():
    # Project both shoulders onto the tile grid, retaining the length represented
    # by each midpoint. A 75 cm setback clears even a diagonal half-meter cell.
    cells = {}
    for road in roads:
        d = np.diff(road,axis=0)
        lengths = np.linalg.norm(d[:,:2],axis=1)
        n = np.ceil(lengths*4).astype(int)
        idx = np.repeat(np.arange(len(n)),n)
        t = (np.arange(len(idx))+.5-(n.cumsum()-n)[idx])/n[idx]
        p = road[idx]+d[idx]*t[:,None]
        normal = d[idx,1::-1]*[-1,1]/lengths[idx,None]
        for sign in (-1,1):
            q = p[:,:2]+normal*(sign*(p[:,2:]/2+.75))
            tile = np.floor(q/144).astype(int)
            token = tile[:,0]*10000+tile[:,1]
            order = token.argsort()
            for group in np.split(order,np.where(np.diff(token[order]))[0]+1):
                if not len(group):
                    continue
                key = tuple(tile[group[0]])
                local = np.minimum(287.9999,(q[group]-tile[group]*144)*2)
                packed = np.column_stack((local,(lengths[idx[group]]/n[idx[group]]))).astype("<f4")
                cells.setdefault(key,[]).append(packed)
    return cells


def audit(proc):
    sources = {}
    for name in ("groundedge","aprons","walks","gardens"):
        data = (root/(name+".bin")).read_bytes()
        sources[name] = {(i,j):memoryview(data)[p:p+n] for i,j,p,n,*_ in pages(name)}
    shoulder = (resources/"Shoulders.bytes").read_bytes()
    band = 4+290*290*2
    shoulders = {struct.unpack_from("<hh",shoulder,i):shoulder[i+4:i+band]
                 for i in range(0,len(shoulder),band)}
    cells = stations()
    total = before = after = 0
    print(len(cells),"road tiles",flush=True)
    with (root/"world.bin").open("rb") as f:
        for step,(key,parts) in enumerate(cells.items()):
            if step%1000==999:
                print(step+1,"tiles",round(before),round(after),flush=True)
            i,j = key
            points = np.concatenate(parts)
            total += points[:,2].sum(dtype=float)
            # The lake terrain has no developed (2) land-cover code.
            if f"{i},{j}" not in index or j*144+144<=-8400:
                continue
            pos,size,_ = index[f"{i},{j}"]
            f.seek(pos)
            raw = zlib.decompress(f.read(size))
            start = 4+struct.unpack_from("<i",raw)[0]
            pixels = raw[start:start+288*288*4]
            if j*144 < -8400:
                pixels = bytes((-8400-j*144)*576*4)+pixels[(-8400-j*144)*576*4:]
            if 2 not in pixels[3::4]:
                continue
            payload = [zlib.decompress(src[key],-15) if key in src else None for src in sources.values()]
            b,a = submit(proc,key,[pixels,*payload,shoulders.get(key)],points)
            before += b
            after += a
    report = f"Both sides {total:.2f} m. Lot-only asphalt 0.75 m outside profile, before {before:.2f} m, after {after:.2f} m."
    print(report)
    (out/"meters.txt").write_text(report+"\n")


with compile_cut() as proc:
    local(proc)
    if args.map:
        audit(proc)
