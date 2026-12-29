"""Regenerate the pavement Lit graphs and artwork from the game root."""
from string import Template
import json
import uuid
from copy import deepcopy
from pathlib import Path

root = Path("Assets/Resources")
out = root / "GroundLayers"


def objects(path):
    data = (root / path).read_text(encoding="utf-8-sig").strip()
    while data:
        obj, end = json.JSONDecoder().raw_decode(data)
        yield obj
        data = data[end:].strip()


def kind(o):
    return o["m_Type"].split(".")[-1]


def ref(o):
    return {"m_Id": o["m_ObjectId"]}


# Keep the project's URP Lit target and serialized port types.
lit = list(objects("Fx/FabricBrick.shadergraph"))
nodes = list(objects("Flora13/PlantLit.shadergraph"))
lookup = {o["m_ObjectId"]: o for o in lit + nodes}


def graph(name, inputs, body, outputs):
    bag = []

    def create(template):
        o = deepcopy(template)
        o["m_ObjectId"] = uuid.uuid5(uuid.NAMESPACE_URL, f"{name}/{len(bag)}").hex
        bag.append(o)
        return o

    def make(t):
        return create(next(o for o in nodes if kind(o) == t))

    g = create(lit[0])
    cat = make("CategoryData")
    g.update(m_Nodes=[], m_Edges=[], m_Properties=[], m_CategoryData=[ref(cat)],
             m_GroupDatas=[], m_StickyNoteDatas=[], m_Path="Amherst/GroundLayers")
    cat["m_ChildObjectList"] = g["m_Properties"]
    target, sub = [create(next(o for o in lit if kind(o) == t))
                   for t in ("UniversalTarget", "UniversalLitSubTarget")]
    g["m_ActiveTargets"] = [ref(target)]
    target.update(m_ActiveSubTarget=ref(sub), m_AlphaClip="Alpha" in outputs,
                  m_CastShadows=False, m_SupportsLODCrossFade=False)

    def add(node, x, y):
        node["m_DrawState"]["m_Position"].update(x=x, y=y)
        node["m_Slots"] = []
        g["m_Nodes"].append(ref(node))
        return node

    def edge(src, port, dst, slot):
        g["m_Edges"].append(dict(m_OutputSlot=dict(m_Node=ref(src), m_SlotId=port),
                                 m_InputSlot=dict(m_Node=ref(dst), m_SlotId=slot)))

    fn = add(make("CustomFunctionNode"), -380, 0)
    fn.update(m_Name=name+" (Custom Function)", m_FunctionName=name,
              m_SourceType=1, m_FunctionBody=body.strip(), m_FunctionSource="")

    def port(node, label, t, output):
        slot = make(t+"MaterialSlot")
        i = len(node["m_Slots"])
        slot.update(m_DisplayName=label, m_ShaderOutputName=label, m_Id=i, m_SlotType=int(output))
        node["m_Slots"].append(ref(slot))
        return i

    for i, (label, t) in enumerate(inputs.items()):
        if t.endswith("Node"):
            src = add(make(t), -900, i*100-300)
            if t == "PositionNode":
                src["m_Space"] = 2  # World
            t = "Vector3" if t == "PositionNode" else "Vector4"
        else:
            prop = make(t+"ShaderProperty")
            prop.update(m_Name=label, m_RefNameGeneratedByDisplayName=label,
                        m_DefaultReferenceName="_"+label, m_OverrideReferenceName="_"+label,
                        m_Guid={"m_GuidSerialized": str(uuid.UUID(prop["m_ObjectId"]))})
            if t == "Texture2D":
                prop["isMainTexture"] = label == "BaseMap"
                prop["m_DefaultType"] = 3 if label == "BumpMap" else 0
            if t == "Color":
                t = "Vector4"
            g["m_Properties"].append(ref(prop))
            src = add(make("PropertyNode"), -900, i*100-300)
            src["m_Property"] = ref(prop)
        port(src, "Out", t, True)
        edge(src, 0, fn, port(fn, label, "Texture2DInput" if t == "Texture2D" else t, False))

    for context in ("m_VertexContext", "m_FragmentContext"):
        g[context]["m_Blocks"] = []
    for template in lit + [o for o in nodes if kind(o) == "BlockNode"
                           and o["m_Name"].split(".")[-1] in outputs.keys() & {"Alpha", "AlphaClipThreshold"}]:
        if kind(template) != "BlockNode":
            continue
        block = create(template)
        g["m_Nodes"].append(ref(block))
        block["m_Slots"] = [ref(create(lookup[x["m_Id"]])) for x in template["m_Slots"]]
        context = "m_VertexContext" if block["m_Name"].startswith("Vertex") else "m_FragmentContext"
        g[context]["m_Blocks"].append(ref(block))
        label = block["m_Name"].split(".")[-1]
        if context == "m_FragmentContext" and label in outputs:
            edge(fn, port(fn, "Out"+label, outputs[label], True), block, 0)
    ids = {o["m_ObjectId"] for o in bag}
    assert len(ids) == len(bag)
    for edge in g["m_Edges"]:
        for end in edge.values():
            node = next(o for o in bag if ref(o) == end["m_Node"])
            assert end["m_SlotId"] < len(node["m_Slots"])
    assert len(fn["m_Slots"]) == len(inputs)+len(outputs)
    (out / (name+".shadergraph")).write_text(
        "\n\n".join(json.dumps(o, indent=4) for o in bag)+"\n", encoding="utf-8")


surface = dict(UV="UVNode", WorldPos="PositionNode", BaseMap="Texture2D",
               BaseColor="Color", Smoothness="Vector1")
pavement = dict(surface, BumpMap="Texture2D", BumpScale="Vector1", DetailAlbedoMap="Texture2D")
lit_ports = dict(BaseColor="Vector3", NormalTS="Vector3", Smoothness="Vector1")

tracks = """
float lane = (Survey.r * 255 - 128) / 32;
float offset = abs(frac(lane + .5) - .5) * (Survey.g * (255.0 / 64));
float tire = 1 - smoothstep(.09, .39, abs(offset - .77));
float oil = 1 - smoothstep(.12, .53, offset);
"""
base = """
float2 st = UV.xy * 29;
float3 grain = SAMPLE_TEXTURE2D(BaseMap.tex, BaseMap.samplerstate, st).rgb;
float3 detail = SAMPLE_TEXTURE2D(DetailAlbedoMap.tex, DetailAlbedoMap.samplerstate, UV.xy * 6).rgb;
OutBaseColor = BaseColor.rgb * grain * (detail * 2);
OutNormalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(BumpMap.tex, BumpMap.samplerstate, st), BumpScale);
OutSmoothness = Smoothness;
"""
wear = """
float amount = Survey.b * LaneWear;
OutBaseColor *= 1 + amount * (.10 * tire - .15 * oil);
OutSmoothness = saturate(Smoothness + .1 * tire * amount);
"""
from math import cos, sin, tau
from random import Random
from PIL import Image, ImageDraw


def artwork():
    rng = Random(39018)
    rand = rng.uniform
    sheet = Image.new("RGBA", (2048, 2048), (255, 255, 255, 0))
    for tile in range(64):
        mask = Image.new("L", (256, 256))
        pen = ImageDraw.Draw(mask)

        def jag(a, b, rough, depth):
            if not depth:
                return [a]
            mid = tuple((x+y)*.5+rand(-rough, rough) for x, y in zip(a, b))
            return jag(a, mid, rough*.58, depth-1)+jag(mid, b, rough*.58, depth-1)

        if tile < 32:
            thick = tile >= 20
            line = jag((128, 30), (128, 226), 13 if thick else 30, 6)
            for j in range(1, len(line)):
                pen.line(line[j-1:j+1], rng.randint(160, 245),
                         rng.randint(5, 8) if thick else rng.randint(1, 3))
            for _ in range(2 if thick else 5):
                x, y = rng.choice(line[10:50])
                tip = (x+rng.choice([-1, 1])*rand(20, 58), y+rand(-40, 40))
                pen.line(jag((x, y), tip, 8, 4), 145, 3 if thick else 1)
        elif tile < 48:
            w, h = rand(35, 66), rand(59, 81)
            corners = [(128+i*w+rand(-9, 9), 128+j*h+rand(-9, 9))
                       for i, j in [(-1,-1), (1,-1), (1,1), (-1,1)]]
            rim = []
            for j in range(4):
                rim += jag(corners[j-1], corners[j], rand(3, 9), 5)
            pen.polygon(rim, rng.randint(48, 95))
            pen.line(rim+[rim[0]], 175, rng.randint(2, 5))
            for _ in range(500):
                x, y = rng.choice(rim)
                pen.point((x+rand(-6, 6), y+rand(-6, 6)), rng.randint(0, 155))
        elif tile < 60:
            r = rand(9, 17) if tile < 54 else rand(42, 72)
            rim = []
            for j in range(55):
                t = j*tau/55
                d = r*(1+.17*cos(3*t+tile)+rand(-.15, .15))
                rim.append((128+d*cos(t), 128+.8*d*sin(t)))
            pen.polygon(rim, 182 if tile < 54 else 53)
            pen.line(rim+[rim[0]], 210 if tile < 54 else 77, 2)
        else:
            for _ in range(rng.randint(2, 5)):
                x, y, a = rand(77,179), rand(77,179), rand(0,tau)
                def leaf(u, v):
                    return (x+u*cos(a)-v*sin(a), y+u*sin(a)+v*cos(a))
                pen.polygon([leaf(u,v) for u,v in [(0,-23),(5,-9),(13,-13),(10,-4),
                            (18,-4),(12,7),(3,11),(-8,10),(-17,0),(-10,-2),(-12,-12),(-4,-8)]],
                            rng.randint(160, 244))
                pen.line([leaf(0,-12),leaf(1,18)], 119, 2)
        sheet.paste((255,255,255,255), ((tile%8)*256, (7-tile//8)*256,
                    (tile%8+1)*256, (8-tile//8)*256), mask)
    sheet.save(out / "Scars39.png")


artwork()

# One jittered sample per 8 m of pavement width by 12 m, or per 3 square meters of walk.
def marks(walk):
    tile = """// Choose once at the mark center so a slab joint never cuts a leaf in half.
            float det = gx.x*gy.y - gx.y*gy.x;
            float2 joint = UV.xy - (ddxUV*(d.x*gy.y-d.y*gy.x) + ddyUV*(gx.x*d.y-gx.y*d.x))
                         * (sign(det) / max(abs(det), 1e-12));
            float2 gap = abs(frac(joint*2+.5)-.5);
            float id = max(gap.x,gap.y)<.21 ? 60+floor(rnd.y*4) : 48+floor(frac(rnd.x*53)*12);""" if walk else "float id = floor(frac(rnd.x*53)*48);"
    shade = """float3 tint = id >= 60 ? float3(.64,.32,.09) : float3(.38,.35,.34);
        OutBaseColor *= lerp(float3(1,1,1),tint,ink);""" if walk else """OutBaseColor *= 1 - ink * .69;
        OutSmoothness = saturate(OutSmoothness + ink * (id < 20 ? -.09 : .085));"""
    return Template("""
float2 ground = WorldPos.xz;
float2 gx = ddx(ground), gy = ddy(ground);
float3 eye = WorldPos - _WorldSpaceCameraPos;
float fade = 1 - smoothstep($NEAR2, $FAR2, dot(eye,eye));
float strength = fade * Scars * Visible * $COVER;
[branch] if (strength > .001) {
    float2 grid = ground * $RATE;
    float3 h = frac(float3(floor(grid).xyx) * float3(.1031,.1030,.0973) + .3918);
    h += dot(h, h.yzx + 33.33);
    float3 rnd = frac((h.xxy + h.yzz) * h.zyx);
    float2 d = (frac(grid) - .5 - (rnd.xy-.5)*$JITTER) / $RATE;
    [branch] if (dot(d,d) < $BOUND) {
        float2 size = $SIZE * (.75 + .5 * frac(rnd.yz * 31));
        float s, c;
        sincos(rnd.z * 6.283185, s, c);
        float2x2 rot = float2x2(c,s,-s,c);
        float2 q = mul(rot,d) / size;
        [branch] if (max(abs(q.x),abs(q.y)) < .5) {
            $TILE
            float2 uv = (float2(fmod(id,8),floor(id/8)) + .5 + q) / 8;
            float a = SAMPLE_TEXTURE2D_GRAD(ScarsMap.tex, ScarsMap.samplerstate, uv,
                      mul(rot,gx)/(8*size), mul(rot,gy)/(8*size)).a;
            float ink = saturate(strength * a * (.73+.27*rnd.x));
            $SHADE
        }
    }
}
""").substitute(NEAR2=400 if walk else 2304, FAR2=625 if walk else 3600,
                COVER="1" if walk else "Survey.a", RATE=".57735027" if walk else ".10206207",
                JITTER=".54" if walk else ".60", SIZE="float2(.61,.63)" if walk else "float2(1.8,2.85)",
                BOUND=".31" if walk else "4.5", TILE=tile, SHADE=shade)


scar = dict(ScarsMap="Texture2D", Scars="Vector1", Visible="Vector1")
graph("Road39",dict(pavement, **scar, Survey="VertexColorNode", LaneWear="Vector1"),
      base+tracks+wear+marks(False),lit_ports)
walk = """
float2 ddxUV = ddx(UV.xy), ddyUV = ddy(UV.xy);
"""
graph("Walk39",dict(surface, **scar),"""
OutBaseColor = BaseColor.rgb * SAMPLE_TEXTURE2D(BaseMap.tex, BaseMap.samplerstate, UV.xy).rgb;
OutSmoothness = Smoothness;
"""+walk+marks(True),dict(BaseColor="Vector3", Smoothness="Vector1"))
graph("Slab39",dict(pavement, **scar),
      base.replace("* 29","* 60").replace("(detail * 2)", "(.4 + detail * 1.2)")+walk+marks(True), lit_ports)

# Two sizes of missing flakes. Fade subpixel holes before they sparkle.
graph("Stripe39", dict(surface, Survey="VertexColorNode", Chips="Vector1"), tracks+"""
float2 p = WorldPos.xz;
float2 cell = floor(p*57);
float3 seed = frac(cell.xyx * float3(.1031,.1030,.0973));
seed += dot(seed, seed.yzx + 33.33);
float fine = frac((seed.x + seed.y) * seed.z);
float2 clump = floor(p*13 + fine*.45);
float3 k = frac(clump.xyx * float3(.1099,.1137,.0913));
k += dot(k, k.yzx + 21.17);
float coarse = frac((k.x+k.y)*k.z);
float footprint = max(length(ddx(p)), length(ddy(p)));
float loss = Chips * (.075*Survey.a + (.085 + .28*tire)*Survey.b);
float holes = saturate(loss) * (1-smoothstep(.014,.065,footprint));
OutAlpha = (.65*fine+.35*coarse < holes) ? 0 : 1;
OutAlphaClipThreshold = .5;
OutBaseColor = BaseColor.rgb * SAMPLE_TEXTURE2D(BaseMap.tex, BaseMap.samplerstate, UV.xy).rgb
             * (1 - saturate(loss)*.42);
OutSmoothness = Smoothness;
""",dict(BaseColor="Vector3", Smoothness="Vector1", Alpha="Vector1", AlphaClipThreshold="Vector1"))
