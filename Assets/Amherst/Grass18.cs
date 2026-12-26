using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The grass drawn Unity's way for many small things (workspace issue 109, switch "grass18"):
//   the tufts of an 8 m patch are written into a GraphicsBuffer once, when the patch is made;
//   Graphics.RenderMeshPrimitives draws them, one call for each kind in the patch, and the shader looks up its tuft;
//   each patch has its own tight bounds and is left out when the camera does not see it;
//   the tufts lie in random order, so drawing fewer of them thins the patch evenly.
// Where grass may stand, and which kind, is decided by Grass9Make as before. Resources/Grass9/Grass18.hlsl is the shader part.
// Same test flags as Grass9.cs: -grass9d <factor>, -grass9full (no simpler far blades), -grass9bare (no blades).
namespace Amherst {
    public sealed partial class Neighborhood {
        // As struct Tuft18 in Patch18.hlsl: 32 bytes.
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct Tuft18 {
            internal Vector3 at;internal float turn;
            internal float slopeX,slopeZ,high,own;
        }
        const int Grass18Kinds=5,Grass18Weed=4;           // the four kinds of Grass9.cs, then broad-leaved weeds
        const float Grass18Size=8;                        // metres along a patch: 2 x 2 squares of Grass9Make
        const float Grass18Disc=.141f;                    // a tuft covers a disc with the area of a quarter-metre square
        const float Grass18FarMesh=22;                    // beyond this, blades of three points instead of five
        const int Grass18Most=4*16*16+4*16*3,Grass18Keepers=260;
        static readonly int[] grass18Roots={13,7,6,3};    // plants of three blades in a tuft
        // How far each kind is drawn. Lawns are too short to see further; tall grass is not.
        static readonly float[] grass18Reach={35,60,60,35,20};
        const float Grass18Far=60;

        sealed class Grass18Patch {
            internal Vector2Int key,cell;
            internal WorldData.Tile tile;
            internal GraphicsBuffer tufts;                // none where nothing grows
            internal Bounds bounds;
            internal readonly int[] first=new int[Grass18Kinds],count=new int[Grass18Kinds];
            internal readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
            internal float born;
            internal int squares;                         // of the four, how many are placed so far
        }
        bool grass18Ready,grass18Failed;
        Material grass18Material;
        readonly Mesh[] grass18Meshes=new Mesh[Grass18Kinds*2];   // near and far
        readonly int[] grass18Blades=new int[Grass18Kinds*2];
        Vector2[][] grass18Feet;                          // the roots of each kind's tuft, for the probe
        Vector2Int[] grass18Order;                        // patches around the camera, nearest first
        readonly Dictionary<Vector2Int,Grass18Patch> grass18Patches=new Dictionary<Vector2Int,Grass18Patch>(Grass18Keepers+32);
        readonly Stack<Grass18Patch> grass18Spare=new Stack<Grass18Patch>(64);
        // Oldest first, so a buffer is not written while the graphics card may still be drawing it.
        readonly Queue<GraphicsBuffer> grass18Buffers=new Queue<GraphicsBuffer>(64);
        readonly List<Vector2Int> grass18Wanted=new List<Vector2Int>(256),grass18Gone=new List<Vector2Int>(64);
        readonly Grass9Patch grass18Square=new Grass9Patch();
        readonly Tuft18[][] grass18Made=new Tuft18[Grass18Kinds][];
        readonly int[] grass18Count=new int[Grass18Kinds];
        readonly Tuft18[] grass18Upload=new Tuft18[Grass18Most];
        Grass18Patch grass18Now;                          // the one being made
        Vector2 grass18Eye=new Vector2(1e9f,0);
        int grass18Hurry,grass18Frames,grass18Built,grass18Calls;
        long grass18Sent,grass18BladeSum;
        double grass18Ms,grass18Worst,grass18BuildWorst;
        static readonly int grass18TuftsId=Shader.PropertyToID("_Tufts18"),grass18RangeId=Shader.PropertyToID("_Range18"),
            grass18PlantsId=Shader.PropertyToID("_Plants18"),grass18PageId=Shader.PropertyToID("_YardPage"),
            grass18CellId=Shader.PropertyToID("_YardCell"),grass18WetId=Shader.PropertyToID("_YardWet"),
            grass18BaseId=Shader.PropertyToID("_BaseColor");

        bool Grass18Init(){
            grass18Ready=true;
            var template=Resources.Load<Material>("Grass9/Grass18");
            if(template==null||!template.shader.isSupported||!SystemInfo.supportsComputeShaders){
                grass18Failed=true;Debug.LogWarning("AMHERST grass18 not available, the old grass stays");return false;
            }
            grass18Material=new Material(template);
            float density=1;
            var args=Environment.GetCommandLineArgs();
            int flag=Array.IndexOf(args,"-grass9d");
            if(flag>=0&&flag+1<args.Length)float.TryParse(args[flag+1],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out density);
            grass18Feet=new Vector2[Grass18Kinds][];
            for(int kind=0;kind<Grass18Kinds;kind++){
                grass18Made[kind]=new Tuft18[kind==Grass18Weed?4*16*3:4*16*16];
                Grass18Mesh(kind,false,density);Grass18Mesh(kind,true,density);
            }
            // A patch counts by its nearest edge, which is at most half a diagonal nearer than its middle.
            int rings=Mathf.CeilToInt(Grass18Far/Grass18Size)+1;
            var order=new List<Vector2Int>();
            for(int j=-rings;j<=rings;j++)for(int i=-rings;i<=rings;i++)order.Add(new Vector2Int(i,j));
            order.Sort((a,b)=>a.sqrMagnitude.CompareTo(b.sqrMagnitude));
            grass18Order=order.ToArray();
            Debug.Log(FormattableString.Invariant($"AMHERST grass18 ready: density {density:F2}, blades in a tuft {grass18Blades[0]} {grass18Blades[2]} {grass18Blades[4]} {grass18Blades[6]}"));
            return true;
        }
        void Grass18Release(){
            foreach(var m in grass18Meshes)if(m)Destroy(m);
            if(grass18Material)Destroy(grass18Material);
            foreach(var p in grass18Patches.Values)p.tufts?.Dispose();
            grass18Patches.Clear();
            while(grass18Buffers.Count>0)grass18Buffers.Dequeue().Dispose();
            grass18Now=null;grass18Failed=true;
        }

        // ------------------------------------------------------------ meshes
        // One tuft of a kind. The blades are those of Grass9Mesh; every tuft is turned and shaded by its own numbers.
        void Grass18Mesh(int kind,bool far,float density){
            var random=new System.Random(18109+kind*271);
            float R()=>(float)random.NextDouble();
            var m=new Grass9Builder();
            int id=kind*2+(far?1:0),blades=0;
            var feet=new List<Vector2>();
            if(kind==Grass18Weed){
                // A plantain or dandelion rosette pressed into the lawn.
                feet.Add(Vector2.zero);
                for(int leaf=0;leaf<7;leaf++){
                    float a=leaf*.9f+R()*.4f,length=.05f+.05f*R(),lift=.014f+.03f*R();
                    var toward=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var flat=new Vector2(-toward.z,toward.x)*(.009f+.007f*R());
                    var color=new Color(R(),0,0,0);
                    int q=m.v.Count;
                    m.Add(Vector3.zero,Vector3.up,kind,.3f,Vector2.zero,Vector2.zero,color);
                    m.Add(toward*(length*.62f)+Vector3.up*lift,Vector3.up,kind,.7f,Vector2.zero,flat,color);
                    m.Add(toward*(length*.62f)+Vector3.up*lift,Vector3.up,kind,.7f,Vector2.zero,-flat,color);
                    m.Add(toward*length+Vector3.up*(lift*.75f),Vector3.up,kind,1,Vector2.zero,Vector2.zero,color);
                    foreach(var k in new[]{0,1,2,2,1,3})m.tri.Add(q+k);
                    blades++;
                }
            }else{
                int count=Mathf.Max(1,Mathf.RoundToInt(grass18Roots[kind]*density));
                var tuft=Vector2.zero;
                for(int i=0;i<count;i++){
                    // Evenly over the disc, a little disturbed.
                    float ring=Grass18Disc*Mathf.Sqrt((i+.2f+.6f*R())/count),round=i*2.39996f+R()*.7f;
                    var at=new Vector2(Mathf.Cos(round),Mathf.Sin(round))*ring;
                    float r1=R(),r2=R(),r3=R(),r4=R(),r5=R();
                    // Meadow: tall stems close together over a short mat.
                    bool tall=kind==Grass9Field&&i%3<2;
                    if(kind==Grass9Field&&i==0)tuft=at*.5f;
                    if(tall)at=tuft+new Vector2(r4-.5f,r5-.5f)*.11f;
                    feet.Add(at);
                    for(int fan=0;fan<3;fan++){
                        float f1=R(),f2=R(),f3=R(),f4=R();
                        float high,half,lean;
                        if(kind==Grass9Mown){high=(.046f+.032f*r1*r1+(r2>.94f?.028f:0))*(.7f+.55f*f1);half=.0046f+.0028f*f2;lean=.25f+.9f*f3;}
                        else if(kind==Grass9Verge){high=(.13f+.17f*r1*r1+(r2>.9f?.12f:0))*(.6f+.65f*f1);half=.004f+.003f*f2;lean=.2f+.9f*f3;}
                        else if(kind==Grass9Woods){high=(.05f+.09f*r1*r1)*(.6f+.6f*f1);half=.0035f+.0025f*f2;lean=.4f+.8f*f3;}
                        else if(tall){high=(.26f+.3f*r1)*(.7f+.45f*f1);half=.0034f+.0026f*f2;lean=.12f+.7f*f3;}
                        else{high=(.07f+.1f*r1)*(.6f+.7f*f1);half=.0036f+.0024f*f2;lean=.4f+.7f*f3;}
                        blades++;
                        float turn=r2*44+fan*2.094f+f4*1.3f;
                        var toward=new Vector3(Mathf.Cos(turn),0,Mathf.Sin(turn));
                        var sideways=new Vector3(-toward.z,0,toward.x);
                        var face=Vector3.Cross(sideways,new Vector3(toward.x*lean,1,toward.z*lean)).normalized;
                        if(face.y<0)face=-face;
                        var normal=Vector3.Lerp(Vector3.up,face,.65f).normalized;
                        float own=Mathf.Repeat(r3+fan*.29f+f4*.2f,1);
                        var color=new Color(own,0,kind==Grass9Mown?.07f:kind==Grass9Verge?.3f:kind==Grass9Field?.18f:.65f,0);
                        var root=at+new Vector2(toward.x,toward.z)*.006f;
                        var foot=new Vector3(root.x,-.006f,root.y);
                        var flat=new Vector2(sideways.x,sideways.z)*half;
                        Vector3 Spine(float t)=>foot+toward*(high*lean*.75f*t*t)+Vector3.up*(high*t*(1-.18f*lean*t*t));
                        int q=m.v.Count;
                        m.Add(Spine(0),normal,kind,0,root,flat,color);m.Add(Spine(0),normal,kind,0,root,-flat,color);
                        if(kind==Grass9Mown||far){
                            m.Add(Spine(1),normal,kind,1,root,Vector2.zero,color);
                            m.tri.Add(q);m.tri.Add(q+1);m.tri.Add(q+2);
                            continue;
                        }
                        m.Add(Spine(.55f),normal,kind,.55f,root,flat*.72f,color);m.Add(Spine(.55f),normal,kind,.55f,root,-flat*.72f,color);
                        m.Add(Spine(1),normal,kind,1,root,Vector2.zero,color);
                        foreach(var k in new[]{0,1,2,2,1,3,2,3,4})m.tri.Add(q+k);
                        if(tall&&fan==0&&i%3==0){
                            // A dry seed head.
                            var seed=color;seed.b=1;
                            var top=Spine(1);var up=(Spine(1)-Spine(.8f)).normalized;
                            int k0=m.v.Count;
                            m.Add(top,normal,kind,.8f,root,Vector2.zero,seed);
                            m.Add(top+up*.022f,normal,kind,.9f,root,flat*2,seed);m.Add(top+up*.022f,normal,kind,.9f,root,-flat*2,seed);
                            m.Add(top+up*.06f,normal,kind,1,root,Vector2.zero,seed);
                            foreach(var k in new[]{0,1,2,2,1,3})m.tri.Add(k0+k);
                        }
                    }
                }
            }
            var mesh=new Mesh{name="Grass tuft "+kind+(far?" far":"")};
            mesh.indexFormat=m.v.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16;
            mesh.SetVertices(m.v);mesh.SetNormals(m.n);mesh.SetUVs(0,m.uv);mesh.SetUVs(1,m.root);mesh.SetUVs(2,m.side);
            mesh.SetColors(m.data);mesh.SetTriangles(m.tri,0);
            var tangents=new Vector4[m.v.Count];
            for(int i=0;i<tangents.Length;i++)tangents[i]=new Vector4(1,0,0,1);
            mesh.tangents=tangents;
            mesh.bounds=new Bounds(new Vector3(0,.3f,0),new Vector3(1,1.2f,1));
            mesh.UploadMeshData(true);
            grass18Meshes[id]=mesh;grass18Blades[id]=blades;grass18Feet[kind]=feet.ToArray();
        }

        // ------------------------------------------------------------ patches
        void Grass18Start(Vector2Int key,Vector2Int cell){
            var patch=grass18Spare.Count>0?grass18Spare.Pop():new Grass18Patch();
            patch.key=key;patch.cell=cell;patch.tile=active[cell].tile;patch.squares=0;patch.tufts=null;
            Array.Clear(grass18Count,0,Grass18Kinds);
            grass18Now=patch;
        }
        void Grass18Add(int kind,in Matrix4x4 m,Vector3 local,float slopeX,float slopeZ,float high){
            var list=grass18Made[kind];
            if(grass18Count[kind]>=list.Length)return;
            var at=m.MultiplyPoint3x4(local);
            float own=Valley.Hash01(at.x,at.z,181);
            // Meadow stands in tufts of unequal height.
            high*=kind==Grass9Field?.6f+.8f*Valley.Hash01(at.x,at.z,182):.88f+.24f*Valley.Hash01(at.x,at.z,182);
            list[grass18Count[kind]++]=new Tuft18{at=at,turn=6.28318f*Valley.Hash01(at.x,at.z,183),slopeX=slopeX,slopeZ=slopeZ,high=high,own=own};
        }
        // One of the four 4 m squares: placed by the old rules, then cut into tufts a quarter of a metre wide.
        void Grass18Place(Grass18Patch patch){
            var square=grass18Square;
            Grass9Make(square,patch.key*2+new Vector2Int(patch.squares&1,patch.squares>>1),patch.cell);
            patch.squares++;
            for(int n=0;n<square.count;n++){
                ref var clump=ref square.clumps[n];
                var m=clump.m;
                int kind=clump.mesh/Grass9Shapes,shape=clump.mesh%Grass9Shapes;
                // The shear of Grass9Put, back in world axes.
                float slopeX=m.m10*m.m00+m.m12*m.m02,slopeZ=m.m10*m.m20+m.m12*m.m22,high=m.m11;
                int across=shape<3?4:shape<5?2:1;
                float wander=across<4?0:kind==Grass9Field?.06f:.03f;
                for(int b=0;b<across;b++)for(int a=0;a<across;a++){
                    var local=new Vector3((a+.5f-across*.5f)*.25f,0,(b+.5f-across*.5f)*.25f);
                    float x=m.m03+local.x*3,z=m.m23+local.z*3;
                    local.x+=(Valley.Hash01(x,z,184)-.5f)*2*wander;local.z+=(Valley.Hash01(x,z,185)-.5f)*2*wander;
                    Grass18Add(kind,m,local,slopeX,slopeZ,high);
                }
                if(kind==Grass9Mown&&shape==2)for(int w=0;w<3;w++)
                    Grass18Add(Grass18Weed,m,new Vector3(Valley.Hash01(m.m03+w,m.m23,186)-.5f,0,Valley.Hash01(m.m03,m.m23+w,187)-.5f)*.8f,slopeX,slopeZ,1);
            }
        }
        // All four squares are placed: into random order and onto the graphics card, once.
        void Grass18Finish(Grass18Patch patch){
            int total=0;
            uint roll=(uint)(patch.key.x*73856093^patch.key.y*19349663)|1u;
            Vector3 low=Vector3.one*1e9f,high=Vector3.one*-1e9f;
            for(int kind=0;kind<Grass18Kinds;kind++){
                var list=grass18Made[kind];int count=grass18Count[kind];
                patch.first[kind]=total;patch.count[kind]=count;
                for(int i=count-1;i>0;i--){
                    roll^=roll<<13;roll^=roll>>17;roll^=roll<<5;
                    int other=(int)(roll%(uint)(i+1));
                    (list[i],list[other])=(list[other],list[i]);
                }
                for(int i=0;i<count;i++){low=Vector3.Min(low,list[i].at);high=Vector3.Max(high,list[i].at);}
                Array.Copy(list,0,grass18Upload,total,count);
                total+=count;
            }
            if(total>0){
                // Room for a blade blown sideways, and for the tallest meadow.
                patch.bounds.SetMinMax(low-new Vector3(.6f,.3f,.6f),high+new Vector3(.6f,1.6f,.6f));
                patch.tufts=grass18Buffers.Count>0?grass18Buffers.Dequeue():new GraphicsBuffer(GraphicsBuffer.Target.Structured,Grass18Most,32);
                patch.tufts.SetData(grass18Upload,0,0,total);
                var origin=WorldData.Origin(patch.cell);
                patch.props.SetBuffer(grass18TuftsId,patch.tufts);
                patch.props.SetVector(grass18CellId,new Vector4(origin.x,origin.y,0,0));
            }
            patch.born=grass18Hurry>0?-10:Time.time;
            grass18Patches[patch.key]=patch;
            grass18Built++;
        }
        void Grass18Drop(Grass18Patch patch){
            if(patch.tufts!=null)grass18Buffers.Enqueue(patch.tufts);
            patch.tufts=null;patch.tile=null;
            grass18Spare.Push(patch);
        }
        // The same curve as Keep18 in Patch18.hlsl: the share of the tufts still standing at distance / reach.
        static float Grass18Keep(float x)=>x<.2f?1:x<.43f?Mathf.Lerp(1,.5f,(x-.2f)/.23f):x<.714f?Mathf.Lerp(.5f,.2f,(x-.43f)/.284f):Mathf.Lerp(.2f,0,(x-.714f)/.286f);
        static float Grass18Gap(Vector2Int key,Vector2 eye){
            var lo=(Vector2)key*Grass18Size;
            float x=Mathf.Max(0,Mathf.Max(lo.x-eye.x,eye.x-lo.x-Grass18Size)),y=Mathf.Max(0,Mathf.Max(lo.y-eye.y,eye.y-lo.y-Grass18Size));
            return Mathf.Sqrt(x*x+y*y);
        }

        // ------------------------------------------------------------ drawing
        // False when this machine cannot draw it: then the old grass does.
        bool Grass18Draw(Camera cam){
            if(!grass18Ready)Grass18Init();
            if(grass18Failed)return false;
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
            var eye=cam.transform.position;
            var look=cam.transform.forward;
            var eyeMap=new Vector2(eye.x,-eye.z);
            if((eyeMap-grass18Eye).sqrMagnitude>8*8)grass18Hurry=40;
            grass18Eye=eyeMap;
            Grass9Globals();
            float kept=gfx15Thin/4f;
            Shader.SetGlobalVector(grass18PlantsId,new Vector4(kept,0,0,0));
            // From high up a blade is nothing to see.
            if(eye.y-Data.Height(eyeMap)>14){grass9Waiting=0;grass9Late=1e9f;return true;}
            var flat=new Vector2(look.x,-look.z);
            if(flat.sqrMagnitude>.01f)flat.Normalize();
            var home=Vector2Int.FloorToInt(eyeMap/Grass18Size);
            float most=Grass18Far*gfx15Reach;
            grass18Wanted.Clear();grass9Late=1e9f;
            foreach(var step in grass18Order){
                var key=home+step;
                float gap=Grass18Gap(key,eyeMap);
                if(gap>most)continue;
                var middle=((Vector2)key+Vector2.one*.5f)*Grass18Size;
                var cell=WorldData.Cell(middle);
                grass18Patches.TryGetValue(key,out var patch);
                if(patch!=null&&(!active.TryGetValue(cell,out var now)||now.tile!=patch.tile)){grass18Patches.Remove(key);Grass18Drop(patch);patch=null;}
                if(patch==null){
                    // Nothing to make behind the camera.
                    if(gap>11&&Vector2.Dot(middle-eyeMap,flat)<-6)continue;
                    grass18Wanted.Add(key);grass9Late=Mathf.Min(grass9Late,gap);
                    continue;
                }
                if(patch.tufts!=null)Grass18Show(patch,gap,cam);
            }
            double build=Grass18Build(eye);
            if(grass18Patches.Count>Grass18Keepers){
                grass18Gone.Clear();
                foreach(var p in grass18Patches)if(Grass18Gap(p.Key,eyeMap)>Grass18Far+12)grass18Gone.Add(p.Key);
                foreach(var key in grass18Gone){Grass18Drop(grass18Patches[key]);grass18Patches.Remove(key);}
            }
            double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000.0/System.Diagnostics.Stopwatch.Frequency;
            grass18Ms+=ms;
            // The first frames after a jump build in a hurry behind a settling picture; report the rest.
            if(grass18Hurry>0)grass18Hurry--;
            else{grass18Worst=Math.Max(grass18Worst,ms);grass18BuildWorst=Math.Max(grass18BuildWorst,build);}
            if(Valley.Testing&&++grass18Frames==240){
                Debug.Log(FormattableString.Invariant($"AMHERST grass18 cpu mean {grass18Ms/grass18Frames:F3} ms worst {grass18Worst:F2} ms (build {grass18BuildWorst:F2}) patches {grass18Patches.Count} made {grass18Built} waiting {grass9Waiting} tufts {grass18Sent/grass18Frames} blades {grass18BladeSum/grass18Frames} calls {grass18Calls/grass18Frames}"));
                grass18Frames=grass18Built=grass18Calls=0;grass18Sent=grass18BladeSum=0;grass18Ms=grass18Worst=grass18BuildWorst=0;
            }
            return true;
        }
        // A few squares a frame, nearest patch first: at least one, then more while there is time.
        double Grass18Build(Vector3 eye){
            grass9Clock.Restart();
            double budget=grass18Hurry>0?6:.35;
            int next=0;bool made=false;
            while(!made||grass9Clock.Elapsed.TotalMilliseconds<budget){
                var patch=grass18Now;
                if(patch!=null&&(!YardCellReady(patch.cell,eye)||active[patch.cell].tile!=patch.tile||
                    Grass18Gap(patch.key,grass18Eye)>Grass18Far+12)){Grass18Drop(patch);grass18Now=patch=null;}
                if(patch==null){
                    if(next>=grass18Wanted.Count)break;
                    var key=grass18Wanted[next++];
                    if(grass18Patches.ContainsKey(key))continue;
                    var cell=WorldData.Cell(((Vector2)key+Vector2.one*.5f)*Grass18Size);
                    if(!YardCellReady(cell,eye))continue;
                    Grass18Start(key,cell);patch=grass18Now;
                }
                Grass18Place(patch);made=true;
                if(patch.squares==4){Grass18Finish(patch);grass18Now=null;}
            }
            int waiting=0;
            foreach(var key in grass18Wanted)if(!grass18Patches.ContainsKey(key))waiting++;
            grass9Waiting=waiting;
            return grass9Clock.Elapsed.TotalMilliseconds;
        }
        void Grass18Show(Grass18Patch patch,float gap,Camera cam){
            if(!Valley.Visible(patch.bounds))return;
            if(!active.TryGetValue(patch.cell,out var block)||block.baked==null)return;
            patch.props.SetTexture(grass18PageId,block.baked);
            patch.props.SetColor(grass18WetId,block.mat.GetColor(grass18BaseId));
            var args=new RenderParams(grass18Material){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true,
                worldBounds=patch.bounds,matProps=patch.props,camera=cam};
            float grown=Mathf.Clamp01((Time.time-patch.born)/.7f);
            for(int kind=0;kind<Grass18Kinds;kind++){
                int all=patch.count[kind];
                float reach=grass18Reach[kind]*gfx15Reach;
                if(all==0||gap>=reach)continue;
                // Enough for the patch's nearest tuft; the shader sinks the last ones by each tuft's own distance.
                int count=Mathf.Min(all,Mathf.CeilToInt(Grass18Keep(gap/reach)*gfx15Thin/4f*1.12f*all));
                if(count<=0)continue;
                int id=kind*2+(gap>Grass18FarMesh&&!grass9Full?1:0);
                patch.props.SetVector(grass18RangeId,new Vector4(patch.first[kind],all,grown,reach));
                if(!grass9Bare)Graphics.RenderMeshPrimitives(args,grass18Meshes[id],0,count);
                grass18Calls++;grass18Sent+=count;grass18BladeSum+=(long)count*grass18Blades[id];
            }
        }

        // ------------------------------------------------------------ for the probe (Grass9Probe.cs)
        void Grass18Sample(List<Vector2> into,List<int> kinds,int every){
            foreach(var patch in grass18Patches.Values){
                if(patch.tufts==null)continue;
                int total=0;
                foreach(int count in patch.count)total+=count;
                patch.tufts.GetData(grass18Upload,0,0,total);
                for(int kind=0;kind<Grass18Kinds;kind++)for(int n=0;n<patch.count[kind];n++){
                    ref var tuft=ref grass18Upload[patch.first[kind]+n];
                    float s=Mathf.Sin(tuft.turn),c=Mathf.Cos(tuft.turn);
                    var feet=grass18Feet[kind];
                    for(int i=n%every;i<feet.Length;i+=every){
                        // As Turn18 in Patch18.hlsl.
                        into.Add(new Vector2(tuft.at.x+c*feet[i].x+s*feet[i].y,-(tuft.at.z+c*feet[i].y-s*feet[i].x)));
                        kinds.Add(kind==Grass18Weed?Grass9Mown:kind);
                    }
                }
            }
        }
        void Grass18Clear(){
            foreach(var p in grass18Patches.Values)Grass18Drop(p);
            grass18Patches.Clear();
            if(grass18Now!=null){Grass18Drop(grass18Now);grass18Now=null;}
        }
    }
}
