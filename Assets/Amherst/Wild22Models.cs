using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    internal enum WildKind22 { Squirrel, Crow, Pigeon, Goose, Deer, Cat, Dog, Chicken }

    // +Z is the nose, +Y is away from the ground (or bark). Each moving part is a
    // shared mesh. Only feet need a second transform for their joint shear.
    internal sealed class WildModels22
    {
        readonly Props22 bodies,feetPool;
        // Each of nine cells can have 2 squirrels, 10 birds, 1 cat. Deer: Wild22Doe.cs.
        // The single farm adds 3 hens. Eight dogs have four lead segments each.
        const int Bodies = 9*(2*3+10*5+3)+3*3+11*7;
        const int Feet = 9*(2*4+10*2)+3*2+11*4;

        sealed class Rig
        {
            internal Rig far;
            internal Mesh coat, neck, head, fore, hind, tail, left, right, lead;
            internal Vector3 shoulder, hip, root, dock;
            internal float size = 1, neckLength, graze;
        }

        readonly Rig[] rigs = new Rig[(int)WildKind22.Chicken + 1];
        readonly List<Mesh> parts = new List<Mesh>(48);
        Material material, fur, brush, activeInk;
        Mesh activeBrush;
        Texture2D atlas;
#if AMHERST_TESTS
        internal bool HasRig32(WildKind22 kind) => rigs[(int)kind]?.far != null;
#endif
        internal bool Ready => material != null;
        internal bool Exhausted=>bodies?.Exhausted==true||feetPool?.Exhausted==true;
        internal int VisibleParts { get; private set; }

        internal WildModels22()
        {
            if (Valley.Headless) return;
            material = Valley.NewMaterial("Lit");
            if (!material) return;
            try
            {
                bodies = new Props22("Wild22 bodies", Bodies, true);
                feetPool = new Props22("Wild22 feet", Feet, true, joint:true);
                atlas = FeatherAtlas();
                material.SetTexture("_BaseMap", atlas);
                material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_Smoothness", .17f);
                fur = Resources.Load<Material>("Props32Town/Wild");
                brush = Resources.Load<Material>("Props32Town/WildFringe");
                var b = new Builder(parts);
                for (int i = 0; i < rigs.Length; ++i)
                {
                    var r = rigs[i] = new Rig();
                    switch ((WildKind22)i)
                    {
                        case WildKind22.Deer: break;      // Wild22Doe.cs
                        case WildKind22.Cat: Cat(b, r); break;
                        case WildKind22.Goose: Goose(b, r); break;
                        default: LoadAnimal((WildKind22)i, r); break;
                    }
                }
            }
            catch { Dispose(); throw; }
        }

        internal void Dispose()
        {
            bodies?.Dispose(); feetPool?.Dispose();
            foreach (var part in parts) Object.Destroy(part);
            parts.Clear();
            if (material) Object.Destroy(material);
            if (atlas) Object.Destroy(atlas);
            material = null;
            atlas = null;
        }

        internal void Flush()
        {
            if (!material) return;
            VisibleParts = bodies.Count + feetPool.Count;
            bodies.End();
            feetPool.End();
        }
        object blur129Animal;
        int blur129Part;
        void Put(Mesh part, in Matrix4x4 pose) => bodies.Next(part, part == activeBrush ? brush : activeInk, pose,
            owner129:blur129Animal,part129:blur129Part++);

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Quaternion Pitch(float angle) => Quaternion.AngleAxis(angle, Vector3.right);

        // phase advances by one turn per stride or wing beat. Feed, alert,
        // folded wings, glide and flapping all blend without swapping meshes.
        internal void Add(WildKind22 kind, Vector3 feet, Quaternion facing, float scale, float phase,
            float speed, float alert, float flight = 0, float flap = 0, Vector3? hand = null, float impact = 0, object owner129 = null, int index129 = 0)
        {
            if (!material || scale <= .001f) return;
            var r = rigs[(int)kind];
            if (!r.coat) return;
            blur129Animal=owner129;blur129Part=index129*32;
            activeInk = r.far == null ? material : fur;
            if (r.far != null && Valley.CamDistance2(feet) > 15 * 15) r = r.far;
            activeBrush = kind == WildKind22.Squirrel ? r.tail : null;
            var ground = Matrix4x4.TRS(feet, facing, Vector3.one * (r.size * scale));
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float look = Mathf.Sin(phase + .64f);
            if (r.neckLength > 0)
            {
                float step = Mathf.Clamp01(speed / r.size * 1.7f) * (1 - flight);
                bool hopping = kind == WildKind22.Crow;
                float hop = hopping ? .052f * step * Mathf.Max(0, s) : 0;
                float bob = .014f * step * s * s + .009f * flap * flight * c;
                var body = ground * Matrix4x4.Translate(P(0, bob + hop, .014f * step * s));
                Put(r.coat, body);
                float tilt = Mathf.Lerp(Mathf.Lerp(r.graze, 25, alert), 86, flight);
                var baseNeck = body * Matrix4x4.TRS(r.root, Pitch(tilt), Vector3.one);
                Put(r.neck, baseNeck);
                var head = baseNeck.MultiplyPoint3x4(Vector3.up * r.neckLength);
                var nod = Quaternion.Euler(Mathf.Lerp(57, 4, Mathf.Max(alert, flight)), 18 * look * alert * (1 - flight), 0);
                Put(r.head, Matrix4x4.TRS(head, facing * nod, Vector3.one * (scale * r.size)));
                for (int side = -1; side <= 1; side += 2)
                {
                    int foot = hopping ? -1 : side;
                    Step(r.fore, body, r.shoulder, side, .066f * foot * c * step, .045f * Mathf.Max(0, -foot * s) * step, bob, flight);
                    if (r.left == null) continue; // hens keep the wings folded
                    float fold = 1 - flight;
                    var wing = Quaternion.Euler(-76 * fold, side * 98 * fold, side * flight * (9 + 59 * flap * s));
                    var pose = Matrix4x4.TRS(P(.067f * side, .19f, .047f), wing, P(1 - .44f * fold, 1, 1 - .2f * fold));
                    Put((side < 0 ? r.left : r.right), body * pose);
                }
                return;
            }

            bool squirrel = kind == WildKind22.Squirrel;
            float move = Mathf.Clamp01(speed / (squirrel ? .95f : 1.45f));
            float bound = squirrel ? move : 0;
            float air = bound * Mathf.Max(0, s);
            float rise = (squirrel ? .042f : 0) * air;
            float sway = (squirrel ? .008f : .026f) * move * c * c - .32f * impact;
            var trunk = ground * Matrix4x4.Translate(P(0, rise + sway, 0));
            var pivot = Vector3.up * r.shoulder.y;
            var roll = Quaternion.Euler(-6 * c * bound + 15 * impact, 0, 2 * move * s - 13 * impact);
            Put(r.coat, trunk * Matrix4x4.TRS(pivot - roll * pivot, roll, Vector3.one));
            var nodding = Quaternion.Euler((1 - alert) * (squirrel ? 38 : 13) - 6 * alert, 22 * look * (1 - move), 0);
            Put(r.head, trunk * Matrix4x4.TRS(r.root, nodding, Vector3.one));
            float wag = (kind == WildKind22.Dog ? 25 : 10) * (s - .35f * c);
            float flag = squirrel ? -49 * move + 7 * c : 0;
            Put(r.tail, trunk * Matrix4x4.TRS(r.dock, Quaternion.Euler(flag, wag, 0), Vector3.one));
            if (r.fore == null) return; // seated cat
            float trot = Mathf.InverseLerp(.63f, 1.38f, speed);
            float reach = move * (squirrel ? .049f : .14f);
            float lift = move * (squirrel ? .026f : .065f);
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
                    Put(r.lead, Matrix4x4.TRS(last, Quaternion.FromToRotation(Vector3.up, d), P(scale, d.magnitude, scale)));
                    last = next;
                }
            }
        }

        // Shear the joint-to-toe axis. This keeps the sole level throughout the
        // contact half of each stride, even as the chest bobs above it.
        void Step(Mesh part, in Matrix4x4 body, Vector3 socket, int side, float reach, float lift, float bob, float flight)
        {
            socket.x *= side;
            var pose = Matrix4x4.Translate(socket);
            pose.m11 += (bob - lift) / socket.y;
            pose.m21 = -reach / socket.y;
            if (flight > 0) pose *= Matrix4x4.Rotate(Pitch(80 * flight));
            feetPool.Next(part, activeInk, body * pose,owner129:blur129Animal,part129:blur129Part++);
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
            readonly List<Mesh> parts;
            readonly List<Vector3> v = new List<Vector3>(1536);
            readonly List<Vector2> uv = new List<Vector2>(1536);
            readonly List<int> index = new List<int>(6144);
            int prev, previousCount;
            internal Builder(List<Mesh> parts) { this.parts=parts; }

            internal Mesh Seal(string label)
            {
                var p = new Mesh { name = "Wild22 " + label, vertexBufferTarget=LitMesh.Vertices, indexBufferTarget=LitMesh.Indices };
                parts.Add(p);
                p.SetVertices(v);
                p.SetUVs(0,uv);
                p.SetTriangles(index,0);
                p.RecalculateNormals();
                p.UploadMeshData(true);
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
                // Round caps past both ends: two parts that meet at a joint overlap instead of pinching to a gap.
                Row(paint,from-axis*(start*.62f),default,default,0,1);
                Row(paint,from-axis*(start*.36f),right*(start*.74f),depth*(start*.74f),.12f,7);
                Row(paint,from,right*start,depth*start,.25f,7);
                Row(paint,to,right*end,depth*end,.86f,7);
                Row(paint,to+axis*(end*.36f),right*(end*.74f),depth*(end*.74f),.94f,7);
                Row(paint,to+axis*(end*.62f),default,default,1,1);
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

        // Only shared meshes are read from the FBX. Add supplies the original
        // joint transforms, including the shear that keeps each paw planted.
        void LoadAnimal(WildKind22 kind, Rig near)
        {
            var model = Resources.Load<GameObject>("Props32Town/" + kind);
            var far = new Rig();
            if (model && fur && (kind != WildKind22.Squirrel || brush))
            {
                foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
                {
                    var labels = filter.name.Split('_');
                    if (labels.Length != 3) continue;
                    var level = labels[2] == "LOD0" ? near : far;
                    var mesh = filter.sharedMesh;
                    switch (labels[1])
                    {
                        case "Coat": level.coat = mesh; break;
                        case "Fore": level.fore = mesh; break;
                        case "Hind": level.hind = mesh; break;
                        case "Head": level.head = mesh; break;
                        case "Tail": level.tail = mesh; break;
                        case "Left": level.left = mesh; break;
                        case "Right": level.right = mesh; break;
                        case "Neck": level.neck = mesh; break;
                        case "Lead": level.lead = mesh; break;
                    }
                }
            }
            bool Bind(Rig r)
            {
                if (!r.coat || !r.head || !r.fore) return false;
                if (kind == WildKind22.Squirrel)
                {
                    r.shoulder=P(.024f,.072f,.068f); r.hip=P(.036f,.078f,-.071f);
                    r.root=P(0,.109f,.092f); r.dock=P(0,.086f,-.101f);
                    return r.hind && r.tail;
                }
                if (kind == WildKind22.Dog)
                {
                    r.shoulder=P(.081f,.366f,.15f); r.hip=P(.081f,.366f,-.169f);
                    r.root=P(0,.507f,.262f); r.dock=P(0,.445f,-.259f);
                    return r.hind && r.tail && r.lead;
                }
                bool hen=kind==WildKind22.Chicken, pigeon=kind==WildKind22.Pigeon;
                r.shoulder=P(.033f,.136f,0); r.root=P(0,.19f,.066f);
                r.size=hen ? 1.26f : pigeon ? .82f : 1;
                r.neckLength=.123f; r.graze=pigeon || hen ? 156 : 136;
                return r.neck && (hen || r.left && r.right);
            }
            if (Bind(near) && Bind(far)) near.far=far;
            else
            {
                near.coat=null;
                Debug.LogError("Missing town animal parts or atlas for " + kind);
            }
        }

        static void Goose(Builder b, Rig r)
        {
            const int back=Taupe, belly=Sand, hood=Jet, shank=Ink;
            r.size=2.21f;
            r.shoulder=P(.033f,.136f,0);
            r.root=P(0,.19f,.066f);
            r.neckLength=.21f;
            r.graze=113;

            b.Oval(Snow,P(0,.144f,-.09f),.052f,.052f,.089f,-17);
            b.Oval(back,P(0,.173f,0),.077f,.082f,.153f,-15,n:12);
            b.Oval(belly,P(0,.143f,.035f),.07f,.066f,.11f,-21,n:10);
            for (int i=-2;i<=2;++i)
            {
                b.Oval(Ink,P(i*.014f,.119f,-.162f),.021f,.011f,.081f-Mathf.Abs(i)*.007f,-16);
            }
            r.coat=b.Seal("plumage");

            var tip=P(0,r.neckLength,0);
            b.Taper(hood,P(0,-.028f,0),tip,.035f,.022f);
            b.Oval(Sand,P(0,0,0),.052f,.051f,.052f);
            r.neck=b.Seal("neck");

            b.Oval(hood,P(0,0,.011f),.042f,.047f,.054f,n:10);
            b.Oval(Snow,P(0,-.024f,.014f),.046f,.022f,.037f,18);
            b.Oval(Ink,P(0,-.006f,.077f),.024f,.014f,.044f,7);
            b.Eyes(.036f,.007f,.031f,.007f,Slate);
            r.head=b.Seal("bill and head");

            b.Taper(shank,default,P(0,-.072f,-.02f),.009f,.006f);
            b.Taper(shank,P(0,-.069f,-.02f),P(0,-.132f,0),.0065f,.005f);
            for (int i=-1;i<=1;++i)
                b.Taper(shank,P(0,-.131f,0),P(.022f*i,-.133f,.038f),.004f,.002f);
            b.Oval(Ink,P(0,-.131f,.023f),.02f,.004f,.026f);
            r.fore=b.Seal("feet");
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
                if (side<0) r.left=b.Seal("left wing");
                else r.right=b.Seal("right wing");
            }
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
