using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    internal enum WildKind22 { Squirrel, Crow, Pigeon, Goose, Deer, Cat, Dog, Chicken }

    // +Z is the nose, +Y is away from the ground (or bark). Each moving part is a
    // single mesh, batched across all animals of that species. No rig GameObjects.
    internal sealed class WildModels22
    {
        sealed class Part
        {
            internal Mesh mesh;
            readonly Matrix4x4[] poses = new Matrix4x4[96]; // 9 cells x 5 birds x 2 feet, or 8 dogs x 4 lead sections
            internal int count;
            internal void Put(in Matrix4x4 m) => poses[count++] = m;
            internal void Draw(in RenderParams draw)
            {
                if (count == 0) return;
                int n = count;
                count = 0;
                Graphics.RenderMeshInstanced(draw, mesh, 0, poses, n);
            }
        }

        sealed class Rig
        {
            internal Part coat, neck, head, fore, hind, tail, left, right, lead;
            internal Vector3 shoulder, hip, root, dock;
            internal float size = 1, neckLength, graze;
        }

        readonly Rig[] rigs = new Rig[(int)WildKind22.Chicken + 1];
        readonly List<Part> parts = new List<Part>(48);
        Material material;
        Texture2D atlas;
        internal bool Ready => material != null;
        internal int Calls { get; private set; }

        internal WildModels22()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !SystemInfo.supportsInstancing) return;
            material = Valley.NewMaterial("Lit");
            if (!material) return;
            try
            {
                atlas = FeatherAtlas();
                material.SetTexture("_BaseMap", atlas);
                material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_Smoothness", .17f);
                var b = new Builder(parts);
                for (int i = 0; i < rigs.Length; ++i)
                {
                    var r = rigs[i] = new Rig();
                    switch ((WildKind22)i)
                    {
                        case WildKind22.Deer: Deer(b, r); break;
                        case WildKind22.Dog: Dog(b, r); break;
                        case WildKind22.Cat: Cat(b, r); break;
                        case WildKind22.Squirrel: Squirrel(b, r); break;
                        default: Bird(b, r, (WildKind22)i); break;
                    }
                }
            }
            catch { Dispose(); throw; }
        }

        internal void Dispose()
        {
            foreach (var part in parts) Object.Destroy(part.mesh);
            parts.Clear();
            if (material) Object.Destroy(material);
            if (atlas) Object.Destroy(atlas);
            material = null;
            atlas = null;
        }

        internal void Flush(Camera camera)
        {
            Calls = 0;
            if (!material) return;
            var draw = new RenderParams(material) { camera = camera, receiveShadows = true,
                shadowCastingMode = ShadowCastingMode.On, lightProbeUsage = LightProbeUsage.Off };
            foreach (var part in parts)
                if (part.count > 0) { part.Draw(draw); ++Calls; }
        }

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Quaternion Pitch(float angle) => Quaternion.AngleAxis(angle, Vector3.right);

        // phase advances by one turn per stride or wing beat. Feed, alert,
        // folded wings, glide and flapping all blend without swapping meshes.
        internal void Add(WildKind22 kind, Vector3 feet, Quaternion facing, float scale, float phase,
            float speed, float alert, float flight = 0, float flap = 0, Vector3? hand = null, float impact = 0)
        {
            if (!material || scale <= .001f) return;
            var r = rigs[(int)kind];
            var ground = Matrix4x4.TRS(feet, facing, Vector3.one * (r.size * scale));
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float look = Mathf.Sin(phase + .64f);
            if (r.neckLength > 0 && kind != WildKind22.Deer)
            {
                float step = Mathf.Clamp01(speed / r.size * 1.7f) * (1 - flight);
                bool hopping = kind == WildKind22.Crow;
                float hop = hopping ? .052f * step * Mathf.Max(0, s) : 0;
                float bob = .014f * step * s * s + .009f * flap * flight * c;
                var body = ground * Matrix4x4.Translate(P(0, bob + hop, .014f * step * s));
                r.coat.Put(body);
                float tilt = Mathf.Lerp(Mathf.Lerp(r.graze, 25, alert), 86, flight);
                var baseNeck = body * Matrix4x4.TRS(r.root, Pitch(tilt), Vector3.one);
                r.neck.Put(baseNeck);
                var head = baseNeck.MultiplyPoint3x4(Vector3.up * r.neckLength);
                var nod = Quaternion.Euler(Mathf.Lerp(57, 4, Mathf.Max(alert, flight)), 18 * look * alert * (1 - flight), 0);
                r.head.Put(Matrix4x4.TRS(head, facing * nod, Vector3.one * (scale * r.size)));
                for (int side = -1; side <= 1; side += 2)
                {
                    int foot = hopping ? -1 : side;
                    Step(r.fore, body, r.shoulder, side, .066f * foot * c * step, .045f * Mathf.Max(0, -foot * s) * step, bob, flight);
                    if (r.left == null) continue; // hens keep the wings folded
                    float fold = 1 - flight;
                    var wing = Quaternion.Euler(-76 * fold, side * 98 * fold, side * flight * (9 + 59 * flap * s));
                    var pose = Matrix4x4.TRS(P(.067f * side, .19f, .047f), wing, P(1 - .44f * fold, 1, 1 - .2f * fold));
                    (side < 0 ? r.left : r.right).Put(body * pose);
                }
                return;
            }

            bool deer = kind == WildKind22.Deer, squirrel = kind == WildKind22.Squirrel;
            float move = Mathf.Clamp01(speed / (deer ? 1.9f : squirrel ? .95f : 1.45f));
            float bound = squirrel ? move : deer ? Mathf.InverseLerp(2.4f, 5.2f, speed) : 0;
            float air = bound * Mathf.Max(0, s);
            float rise = (squirrel ? .042f : .27f) * air;
            float sway = (deer ? .045f : squirrel ? .008f : .026f) * move * c * c - .32f * impact;
            var trunk = ground * Matrix4x4.Translate(P(0, rise + sway, 0));
            var pivot = Vector3.up * r.shoulder.y;
            var roll = Quaternion.Euler(-6 * c * bound + 15 * impact, 0, 2 * move * s - 13 * impact);
            r.coat.Put(trunk * Matrix4x4.TRS(pivot - roll * pivot, roll, Vector3.one));
            if (deer)
            {
                alert = Mathf.Max(alert, Mathf.Max(bound, impact));
                var neck = trunk * Matrix4x4.TRS(r.root, Pitch(Mathf.Lerp(r.graze, 28, alert) + 15 * bound + 32 * impact), Vector3.one);
                r.neck.Put(neck);
                var skull = neck.MultiplyPoint3x4(Vector3.up * r.neckLength);
                r.head.Put(Matrix4x4.TRS(skull, facing * Quaternion.Euler(Mathf.Lerp(52, 0, alert) + 20 * impact,
                    17 * look * alert * (1 - move), 0), Vector3.one * scale));
            }
            else
            {
                var tilt = Quaternion.Euler((1 - alert) * (squirrel ? 38 : 13) - 6 * alert, 22 * look * (1 - move), 0);
                r.head.Put(trunk * Matrix4x4.TRS(r.root, tilt, Vector3.one));
            }
            float wag = (kind == WildKind22.Dog ? 25 : 10) * (s - .35f * c);
            float flag = deer ? 80 * move : squirrel ? -49 * move + 7 * c : 0;
            r.tail.Put(trunk * Matrix4x4.TRS(r.dock, Quaternion.Euler(flag, wag, 0), Vector3.one));
            if (r.fore == null) return; // seated cat
            float trot = Mathf.InverseLerp(.63f, deer ? 2.1f : 1.38f, speed);
            float reach = move * (deer ? .32f : squirrel ? .049f : .14f);
            float lift = move * (deer ? .14f : squirrel ? .026f : .065f);
            for (int side = -1; side <= 1; side += 2)
            {
                // A quarter-cycle lag at a walk, diagonal pairs at a trot.
                // In a bound the forefeet land first and the rear pair push off.
                float front = Mathf.Lerp(side * c, .707f * (s - c), bound);
                float rear = Mathf.Lerp(side * Mathf.Lerp(s, -c, trot), -.707f * (s + c), bound);
                float frontLift = Mathf.Lerp(-side * s, .707f * (s + c), bound);
                float rearLift = Mathf.Lerp(side * Mathf.Lerp(c, s, trot), .707f * (s - c), bound);
                Step(r.fore, trunk, r.shoulder, side, reach * front, lift * Mathf.Max(0, frontLift), sway, 0);
                Step(r.hind, trunk, r.hip, side, reach * rear, lift * Mathf.Max(0, rearLift), sway, 0);
            }
            if (hand.HasValue && r.lead != null)
            {
                var collar = trunk.MultiplyPoint3x4(P(0, .51f, .222f));
                var last = collar;
                for (int i = 1; i <= 4; ++i)
                {
                    float t = i * .25f;
                    var next = Vector3.Lerp(collar, hand.Value, t) - Vector3.up * (.52f * t * (1 - t) * scale);
                    var d = next - last;
                    r.lead.Put(Matrix4x4.TRS(last, Quaternion.FromToRotation(Vector3.up, d), P(scale, d.magnitude, scale)));
                    last = next;
                }
            }
        }

        // Shear the joint-to-toe axis. This keeps the sole level throughout the
        // contact half of each stride, even as the chest bobs above it.
        static void Step(Part part, in Matrix4x4 body, Vector3 socket, int side, float reach, float lift, float bob, float flight)
        {
            socket.x *= side;
            var pose = Matrix4x4.Translate(socket);
            pose.m11 += (bob - lift) / socket.y;
            pose.m21 = -reach / socket.y;
            if (flight > 0) pose *= Matrix4x4.Rotate(Pitch(80 * flight));
            part.Put(body * pose);
        }

        // Each six-digit coat colour gets a patch of directional fleck with
        // a darker underside. Padding around every patch survives minification.
        const int Ink=0, Slate=1, Jet=2, Snow=3, Cream=4, Stone=5, Silver=6, Ginger=7,
            Fawn=8, Umber=9, Rust=10, Gold=11, Red=12, Rose=13, Green=14, Dove=15,
            Blue=16, Taupe=17, Chocolate=18, Teal=19, Chestnut=20, Buff=21, Ash=22, Sand=23;
        static Texture2D FeatherAtlas()
        {
            int[] rgb = {
                0x111319,0x363946,0x22262e,0xf3efe1,0xead6ad,0x756e67,0xaea79e,0xd6863e,
                0xa97348,0x543927,0xa3451d,0xedac42,0xbb2d23,0xc87564,0x327368,0x98a2b0,
                0x576780,0x816653,0x423328,0x263e43,0x803e23,0xce9962,0x887e73,0xc6af94 };
            const int n=32, width=8*n;
            var pixels=new Color32[width*3*n];
            for (int k=0; k<rgb.Length; ++k)
            for (int y=0; y<n; ++y)
            for (int x=0; x<n; ++x)
            {
                int c=rgb[k];
                float fleck=.12f * Valley.Hash01(x + k*n, y / 4) + .06f * Valley.Hash01(x,y) - .09f;
                float gain=Mathf.Lerp(.79f,1.03f,Mathf.Min(1, y / 22f)) + fleck;
                pixels[(k/8*n+y)*width+k%8*n+x] = new Color((c>>16)*gain/255, (c>>8&255)*gain/255, (c&255)*gain/255, 1);
            }
            var result=new Texture2D(width,3*n,TextureFormat.RGBA32,4,false) {
                name="Wild22 coats", filterMode=FilterMode.Trilinear, wrapMode=TextureWrapMode.Clamp };
            result.SetPixels32(pixels);
            result.Apply(true,true);
            return result;
        }

        // Sculpt with successive elliptical sections, +Y along the spine of
        // each piece. Shared ring vertices smooth the contours between stations.
        sealed class Builder
        {
            readonly List<Part> parts;
            readonly List<Vector3> v = new List<Vector3>(1536);
            readonly List<Vector2> uv = new List<Vector2>(1536);
            readonly List<int> index = new List<int>(6144);
            int prev, previousCount;
            internal Builder(List<Part> parts) { this.parts=parts; }

            internal Part Seal(string label)
            {
                var p = new Part { mesh = new Mesh { name = "Wild22 " + label } };
                parts.Add(p);
                p.mesh.SetVertices(v);
                p.mesh.SetUVs(0,uv);
                p.mesh.SetTriangles(index,0);
                p.mesh.RecalculateNormals();
                p.mesh.UploadMeshData(true);
                v.Clear(); uv.Clear(); index.Clear();
                return p;
            }

            void Row(int paint, Vector3 centre, Vector3 across, Vector3 depth, float t, int sides)
            {
                int start=v.Count;
                for (int i=0; i<sides; ++i)
                {
                    float a = i * (2 * Mathf.PI / sides), u=Mathf.Cos(a);
                    v.Add(centre+across*u+depth*Mathf.Sin(a));
                    uv.Add(new Vector2((paint%8+.5f+.32f*u)/8, (paint/8+.17f+.66f*t)/3));
                }
                if (t > 0)
                {
                    int n=Mathf.Max(sides,previousCount);
                    for (int i=0; i<n; ++i)
                    {
                        int j=(i+1)%n;
                        int a=prev+i%previousCount, b=start+i%sides, c=start+j%sides, d=prev+j%previousCount;
                        if (b!=c) { index.Add(a); index.Add(b); index.Add(c); }
                        if (a!=d) { index.Add(a); index.Add(c); index.Add(d); }
                    }
                }
                prev=start;
                previousCount=sides;
            }

            internal void Oval(int paint, Vector3 centre, float x, float y, float z, float pitch=0, float tilt=0, int n=8)
            {
                var q=Quaternion.Euler(pitch,0,tilt);
                var h=q*P(0,y,0);
                var w=q*P(x,0,0);
                var d=q*P(0,0,z);
                Row(paint, centre-h, default, default, 0, 1);
                for (int i=1; i<6; ++i)
                {
                    float a=Mathf.PI*i/6, r=Mathf.Sin(a);
                    Row(paint, centre-h*Mathf.Cos(a), w*r, d*r, i/6f, n);
                }
                Row(paint,centre+h,default,default,1,1);
            }

            internal void Taper(int paint, Vector3 from, Vector3 to, float start, float end, float thickness=1)
            {
                var axis=(to-from).normalized;
                var right=Vector3.Cross(axis, Mathf.Abs(axis.z)>.93f ? Vector3.up : Vector3.forward).normalized;
                var depth=Vector3.Cross(right,axis)*thickness;
                Row(paint,from,default,default,0,1);
                Row(paint,Vector3.Lerp(from,to,.03f),right*start,depth*start,.25f,7);
                Row(paint,Vector3.Lerp(from,to,.91f),right*end,depth*end,.9f,7);
                Row(paint,to,default,default,1,1);
            }

            internal void Eyes(float x, float y, float z, float radius, int rim)
            {
                for (int side=-1;side<=1;side+=2)
                {
                    var p=P(side*x,y,z);
                    Oval(rim,p,radius*.66f,radius*1.27f,radius*1.48f);
                    Oval(Ink,p+P(side*.3f,0,.25f)*radius,radius*.7f,radius,radius*1.08f);
                    Oval(Snow,p+P(side*.87f,.4f,.5f)*radius,radius*.19f,radius*.21f,radius*.21f,n:5);
                }
            }
        }

        static void Bird(Builder b, Rig r, WildKind22 kind)
        {
            bool goose=kind==WildKind22.Goose, hen=kind==WildKind22.Chicken, pigeon=kind==WildKind22.Pigeon;
            int back=goose ? Taupe : hen ? Rust : pigeon ? Dove : Jet;
            int belly=goose ? Sand : hen ? Ginger : pigeon ? Dove : Slate;
            int hood=hen ? Ginger : pigeon ? Blue : Jet;
            int shank=hen ? Gold : pigeon ? Rose : Ink;
            r.size=goose ? 2.21f : hen ? 1.26f : pigeon ? .82f : 1;
            r.shoulder=P(.033f,.136f,0);
            r.root=P(0,.19f,.066f);
            r.neckLength=goose ? .21f : .123f;
            r.graze=goose ? 113 : pigeon || hen ? 156 : 136;

            b.Oval(goose ? Snow : back,P(0,.144f,-.09f),.052f,.052f,.089f,-17);
            b.Oval(back,P(0,.173f,0),.077f,.082f,.153f,-15,n:12);
            b.Oval(belly,P(0,.143f,.035f),.07f,.066f,.11f,-21,n:10);
            for (int i=-2;i<=2;++i)
            {
                float tail=hen ? .232f + .011f*i : .119f;
                b.Oval(hen ? Teal : Ink,P(i*.014f,tail,hen ? -.136f : -.162f),
                    .021f,.011f,.081f-Mathf.Abs(i)*.007f,hen ? 47 : -16);
            }
            if (hen)
                for (int side=-1;side<=1;side+=2)
                    b.Oval(Chestnut,P(side*.056f,.169f,-.024f),.029f,.059f,.111f,-21);
            r.coat=b.Seal("plumage");

            var tip=P(0,r.neckLength,0);
            b.Taper(pigeon ? Green : hood,P(0,-.028f,0),tip,goose ? .035f : .058f,goose ? .022f : .036f);
            if (goose) b.Oval(Sand,P(0,0,0),.052f,.051f,.052f);
            r.neck=b.Seal("neck");

            b.Oval(hood,P(0,0,.011f),.042f,.047f,.054f,n:10);
            if (goose)
            {
                b.Oval(Snow,P(0,-.024f,.014f),.046f,.022f,.037f,18);
                b.Oval(Ink,P(0,-.006f,.077f),.024f,.014f,.044f,7);
            }
            else
            {
                b.Taper(hen ? Gold : Ink,P(0,-.007f,.04f),P(0,-.014f,pigeon || hen ? .077f : .11f),.022f,.004f,.77f);
                if (pigeon) b.Oval(Cream,P(0,.004f,.06f),.012f,.008f,.01f);
                if (hen)
                {
                    b.Oval(Red,P(0,-.047f,.043f),.012f,.024f,.012f);
                    for (int j=-1;j<=1;++j) b.Oval(Red,P(0,.045f,.012f+.017f*j),.008f,.024f-.004f*j,.014f,-16);
                }
            }
            b.Eyes(.036f,.007f,.031f,.007f,pigeon ? Gold : Slate);
            r.head=b.Seal("bill and head");

            b.Taper(shank,default,P(0,-.072f,-.02f),.009f,.006f);
            b.Taper(shank,P(0,-.069f,-.02f),P(0,-.132f,0),.0065f,.005f);
            for (int i=-1;i<=1;++i)
                b.Taper(shank,P(0,-.131f,0),P(.022f*i,-.133f,.038f),.004f,.002f);
            if (goose) b.Oval(Ink,P(0,-.131f,.023f),.02f,.004f,.026f);
            r.fore=b.Seal("feet");
            if (hen) return;
            for (int side=-1;side<=1;side+=2)
            {
                // A swept leading edge, stepped secondaries and separated primary tips.
                for (int i=0;i<7;++i)
                {
                    float reach=.28f + .013f * Mathf.Min(i,4) - .003f * Mathf.Abs(i-4);
                    b.Taper(i%2==0 ? Jet : Ink, P(.144f*side,0,.064f-.015f*i),
                        P(reach*side,.012f,.068f-.027f*i),.006f,.0026f,4);
                }
                b.Oval(hood,P(.103f*side,.001f,-.04f),.012f,.13f,.07f,0,side*-86);
                b.Oval(back,P(.108f*side,.013f,.009f),.018f,.132f,.071f,0,side*-87);
                if (pigeon)
                    for (int i=0;i<2;++i)
                        b.Oval(Slate,P((.128f+.038f*i)*side,.032f,0),.011f,.005f,.062f,-2);
                if (side<0) r.left=b.Seal("left wing");
                else r.right=b.Seal("right wing");
            }
        }

        static void Deer(Builder b, Rig r)
        {
            r.shoulder=P(.117f,.795f,.341f);
            r.hip=P(.123f,.805f,-.344f);
            r.dock=P(0,.885f,-.485f);
            r.root=P(0,.83f,.345f);
            r.neckLength=.63f;
            r.graze=148;
            b.Oval(Fawn,P(0,.803f,0),.20f,.219f,.522f,-3,n:12);
            b.Oval(Fawn,P(0,.81f,-.338f),.213f,.234f,.224f,n:12);
            b.Oval(Fawn,P(0,.779f,.302f),.184f,.247f,.204f,-12,n:12);
            b.Oval(Sand,P(0,.654f,.046f),.153f,.089f,.384f,6);
            b.Oval(Cream,P(0,.78f,-.494f),.135f,.155f,.081f);
            r.coat=b.Seal("doe");
            b.Taper(Fawn,P(0,-.1f,0),P(0,.639f,0),.161f,.076f,1.09f);
            b.Oval(Cream,P(0,.535f,.071f),.069f,.102f,.035f,-7);
            r.neck=b.Seal("doe neck");
            b.Oval(Fawn,P(0,0,.039f),.103f,.112f,.143f,12,n:10);
            b.Taper(Fawn,P(0,.001f,.074f),P(0,-.044f,.277f),.096f,.047f,.93f);
            b.Oval(Cream,P(0,-.088f,.171f),.062f,.033f,.109f,4);
            b.Oval(Ink,P(0,-.039f,.272f),.05f,.035f,.031f);
            for (int side=-1;side<=1;side+=2)
            {
                b.Oval(Umber,P(.119f*side,.123f,-.031f),.053f,.136f,.03f,-19,-39*side);
                b.Oval(Sand,P(.124f*side,.124f,-.008f),.036f,.11f,.02f,-19,-39*side);
            }
            b.Eyes(.088f,.021f,.107f,.022f,Cream);
            r.head=b.Seal("doe ears and muzzle");
            b.Oval(Fawn,P(0,-.069f,-.073f),.067f,.125f,.047f,40);
            b.Oval(Snow,P(0,-.105f,-.044f),.065f,.128f,.043f,40);
            r.tail=b.Seal("white flag");
            for (int i=0;i<2;++i)
            {
                bool front=i==0;
                float h=front ? r.shoulder.y : r.hip.y;
                var knee=P(0,-.235f,front ? -.04f : .087f);
                var hock=P(0,-.456f,front ? .018f : -.093f);
                var hoof=P(0,-h+.065f,-.012f);
                b.Oval(Fawn,P(0,-.082f,0),.092f,.196f,front ? .097f : .136f,front ? 7 : -18);
                b.Taper(Fawn,default,knee,.086f,.063f);
                b.Taper(Fawn,knee,hock,.068f,.034f);
                b.Oval(Taupe,hock,.034f,.046f,.04f);
                b.Taper(Buff,hock,hoof,.028f,.021f);
                b.Taper(Chocolate,hoof+P(0,.02f,0),P(0,-h+.023f,.018f),.025f,.034f,1.17f);
                b.Oval(Chocolate,P(0,-h+.022f,.012f),.035f,.022f,.051f);
                if (front) r.fore=b.Seal("doe forelegs");
                else r.hind=b.Seal("doe hocks");
            }
        }

        static void Squirrel(Builder b, Rig r)
        {
            r.shoulder=P(.024f,.072f,.068f);
            r.hip=P(.036f,.078f,-.071f);
            r.root=P(0,.109f,.092f);
            r.dock=P(0,.086f,-.101f);
            b.Oval(Stone,P(0,.095f,-.009f),.05f,.051f,.119f,-5);
            b.Oval(Silver,P(0,.075f,.012f),.048f,.042f,.104f,-5);
            b.Oval(Cream,P(0,.061f,.051f),.033f,.028f,.062f);
            r.coat=b.Seal("grey squirrel");
            b.Oval(Ash,P(0,.012f,.018f),.039f,.04f,.052f);
            b.Oval(Cream,P(0,-.004f,.057f),.026f,.017f,.026f);
            b.Oval(Umber,P(0,.004f,.079f),.009f,.006f,.007f);
            for (int side=-1;side<=1;side+=2)
                b.Oval(Stone,P(.026f*side,.048f,-.003f),.014f,.025f,.011f,-14,-8*side);
            b.Eyes(.033f,.022f,.038f,.009f,Cream);
            r.head=b.Seal("squirrel head");

            // The silver guard hairs trace the outside of the S-shaped brush.
            b.Oval(Stone,P(0,.031f,-.049f),.032f,.038f,.08f,39);
            b.Oval(Silver,P(0,.115f,-.097f),.053f,.104f,.055f,4);
            b.Oval(Ash,P(0,.118f,-.082f),.055f,.098f,.056f,5);
            b.Oval(Silver,P(0,.195f,-.044f),.05f,.053f,.11f,-22);
            b.Oval(Stone,P(0,.186f,-.037f),.049f,.042f,.105f,-22);
            b.Oval(Silver,P(0,.204f,.047f),.034f,.034f,.053f,32);
            r.tail=b.Seal("brush");
            for (int i=0;i<2;++i)
            {
                float h=i==0 ? r.shoulder.y : r.hip.y;
                if (i==1) b.Oval(Stone,P(0,.004f,.001f),.03f,.056f,.049f,-20);
                b.Taper(Ash,default,P(0,-h+.01f,0),.019f,.008f);
                b.Oval(Sand,P(0,-h+.008f,.011f),.011f,.008f,i==0 ? .018f : .027f);
                if (i==0) r.fore=b.Seal("paws");
                else r.hind=b.Seal("haunches");
            }
        }

        static void Dog(Builder b, Rig r)
        {
            r.shoulder=P(.081f,.366f,.15f);
            r.hip=P(.081f,.366f,-.169f);
            r.root=P(0,.507f,.262f);
            r.dock=P(0,.445f,-.259f);
            b.Oval(Buff,P(0,.388f,-.006f),.125f,.142f,.312f,-4,n:10);
            b.Oval(Chocolate,P(0,.445f,-.072f),.122f,.104f,.227f);
            b.Oval(Snow,P(0,.384f,.141f),.109f,.164f,.129f,16);
            b.Taper(Buff,P(0,.355f,.15f),r.root,.118f,.084f);
            b.Taper(Red,P(0,.441f,.211f),P(0,.469f,.231f),.108f,.103f);
            b.Oval(Gold,P(0,.392f,.306f),.017f,.021f,.009f);
            r.coat=b.Seal("dog");
            b.Oval(Buff,P(0,.025f,.028f),.098f,.103f,.121f,5,n:10);
            b.Oval(Snow,P(0,.051f,.108f),.027f,.076f,.034f,-18);
            b.Oval(Snow,P(0,-.007f,.133f),.071f,.054f,.087f,5);
            b.Oval(Ink,P(0,.011f,.207f),.036f,.024f,.023f);
            for (int side=-1;side<=1;side+=2)
                b.Oval(Chocolate,P(.09f*side,.008f,-.016f),.033f,.101f,.058f,14,side*10);
            b.Eyes(.061f,.055f,.114f,.014f,Umber);
            r.head=b.Seal("dog head");
            b.Taper(Buff,default,P(0,.098f,-.211f),.049f,.029f);
            b.Taper(Snow,P(0,.09f,-.199f),P(0,.182f,-.263f),.032f,.012f);
            r.tail=b.Seal("dog tail");
            for (int i=0;i<2;++i)
            {
                float z=i==0 ? -.018f : .039f;
                b.Oval(Buff,P(0,-.047f,z*.5f),.061f,.122f,.068f);
                b.Taper(Buff,P(0,-.063f,z),P(0,-.244f,-z),.045f,.024f);
                b.Taper(Snow,P(0,-.24f,-z),P(0,-.355f,0),.026f,.017f);
                b.Oval(Snow,P(0,.025f-r.shoulder.y,.016f),.03f,.025f,.044f);
                if (i==0) r.fore=b.Seal("dog forelegs");
                else r.hind=b.Seal("dog hind legs");
            }
            b.Taper(Red,default,Vector3.up,.007f,.007f);
            r.lead=b.Seal("lead");
        }

        static void Cat(Builder b, Rig r)
        {
            r.root=P(0,.299f,.098f);
            r.dock=P(0,.045f,-.096f);
            b.Oval(Ginger,P(0,.165f,.014f),.082f,.164f,.109f,23);
            b.Oval(Cream,P(0,.196f,.093f),.059f,.11f,.058f,12);
            for (int side=-1;side<=1;side+=2)
            {
                float x=.039f*side;
                b.Oval(Ginger,P(x*1.45f,.079f,-.019f),.048f,.075f,.113f);
                b.Taper(Ginger,P(x,.199f,.094f),P(x,.019f,.124f),.031f,.018f);
                b.Oval(Cream,P(x,.018f,.134f),.023f,.018f,.033f);
            }
            r.coat=b.Seal("porch tabby");
            b.Oval(Ginger,P(0,.013f,.016f),.081f,.073f,.072f);
            for (int side=-1;side<=1;side+=2)
            {
                var top=P(.066f*side,.119f,.008f);
                b.Taper(Rust,P(.043f*side,.048f,.009f),top,.035f,.004f,.55f);
                b.Taper(Rose,P(.044f*side,.059f,.024f),top+P(0,-.012f,.007f),.022f,.002f,.45f);
                b.Oval(Cream,P(.018f*side,-.011f,.074f),.023f,.021f,.022f);
            }
            b.Eyes(.04f,.027f,.072f,.012f,Gold);
            b.Oval(Umber,P(0,.002f,.094f),.011f,.007f,.008f);
            r.head=b.Seal("tabby head");
            var last=Vector3.zero;
            for (int i=1;i<=8;++i)
            {
                float a=.34f*i;
                var next=P(.095f*(1-Mathf.Cos(a)),.019f*Mathf.Sin(a),-.115f*Mathf.Sin(a));
                b.Taper(i%2==0 ? Rust : Ginger,last,next,.021f,.024f);
                last=next;
            }
            r.tail=b.Seal("ringed tail");
        }
    }
}
