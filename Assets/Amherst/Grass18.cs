using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The grass drawn Unity's way for many small things:
//   the tufts of an 8 m patch are written into a GraphicsBuffer once, when the patch is made;
//   Graphics.RenderMeshPrimitives draws them, one call for each kind in the patch, and the shader looks up its tuft;
//   each patch has its own tight bounds and is left out when the camera does not see it;
//   the tufts lie in random order, so drawing fewer of them thins the patch evenly.
// Where grass may stand, and which kind, is decided by Grass9Make as before. Resources/Grass9/Grass18.hlsl is the shader part.
namespace Amherst {
    public sealed partial class Homecoming {
        internal static bool Plants145Server=>Coop16ServerArgs();
        // Medium also sets plants to full reach. Keep its original placement.
        internal bool FullWoods40=>gfx15.preset==2||gfx15.preset==3;
    }
    public sealed partial class Neighborhood {
        internal float woodsGrass43=1;
        // As struct Tuft18 in Patch18.hlsl: 32 bytes.
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct Tuft18 {
            internal Vector3 at;internal float turn;
            internal float slopeX,slopeZ,high,own;
        }
        // Patches of small plants around the camera: made a few at a time, kept in one buffer each, drawn by kind.
        // The grass uses it, and so does the undergrowth (Under18.cs): one drawing method for both.
        sealed partial class Plants18 {
            internal const float Size=8;                  // metres along a patch, placed as 2 x 2 squares of 4 m
            sealed class Patch {
                internal Vector2Int key,cell;
                internal WorldData.Tile tile;
                internal GraphicsBuffer tufts;            // none where nothing grows
                internal Bounds bounds;
                internal int[] first,count;
                internal readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
                internal float born;
                internal int squares;                     // of the four, how many are placed so far
            }
            static readonly int tuftsId=Shader.PropertyToID("_Tufts18"),rangeId=Shader.PropertyToID("_Range18"),
                plantsId=Shader.PropertyToID("_Plants18"),pageId=Shader.PropertyToID("_YardPage"),
                cellId=Shader.PropertyToID("_YardCell"),wetId=Shader.PropertyToID("_YardWet");

            readonly Neighborhood town;
            readonly string name;
            readonly Material material;
            readonly float[] reach;                       // how far each kind is drawn
            readonly float far,farMesh,above;             // the longest reach; simpler meshes beyond; nothing from higher up
            readonly float hold;                          // share of the reach where all of them stand, before any thinning
            readonly double budget;                       // milliseconds a frame for making patches
            readonly int kinds,keepers;
            int grass127Peak;
            static int Capacity(float range)=>(int)(Mathf.PI*(range+Size)*(range+Size)/(Size*Size)*1.15f)+8;
            readonly Action<Vector2Int,Vector2Int> place; // puts the plants of one 4 m square (its key, its cell) with Add
            internal readonly Mesh[] meshes;              // near and far of each kind
            internal readonly int[] weight;               // blades or triangles in each mesh, for the log
            internal int waiting;                         // patches still to make
            internal bool lush;
            internal float late=1e9f;                     // the nearest of them, metres

            readonly Vector2Int[] order;                  // patches around the camera, nearest first
            readonly Dictionary<Vector2Int,Patch> patches=new Dictionary<Vector2Int,Patch>(256);
            readonly Stack<Patch> spare=new Stack<Patch>(288);
            // Oldest first, so a buffer is not written while the graphics card may still be drawing it.
            readonly Queue<GraphicsBuffer> buffers=new Queue<GraphicsBuffer>(288);
            readonly List<Vector2Int> wanted,gone;
            readonly Tuft18[][] made;
            readonly int[] count;
            readonly Tuft18[] upload;
            readonly int[] firsts,counts;
            readonly System.Diagnostics.Stopwatch clock=new System.Diagnostics.Stopwatch();
            Patch now;                                    // the one being made
            Vector2 eyeMap=new Vector2(1e9f,0);
            int hurry,frames,built,calls;
            long sent,weightSum;
            double msSum,worst,buildWorst;
#if AMHERST_TESTS
            internal int plants145Frames,plants145Calls,plants147Lawn;
            internal long plants145Instances,plants145Parts;
            internal long woods156Ferns,woods156Saplings,woods156Branches,woods156Triangles;
            internal long view171Scanned,view171Asked;
            internal float view171Outer;
            internal string View171Pool=>$"view={View171:F1} m pool={Capacity(View171)+4} patches={patches.Count}";
            internal double plants145Ms;
#endif

            // Only independent kinds can reach all their caps together.
            internal Plants18(Neighborhood town,string name,Material material,float[] reach,int[] caps,float farMesh,float above,float hold,double budget,Action<Vector2Int,Vector2Int> place,int packedLimit=0){
                this.town=town;this.name=name;this.material=material;this.reach=reach;this.farMesh=farMesh;this.above=above;this.hold=hold;this.budget=budget;this.place=place;
                kinds=reach.Length;far=Mathf.Max(reach);
                made=new Tuft18[kinds][];count=new int[kinds];
                for(int kind=0;kind<kinds;kind++)made[kind]=new Tuft18[caps[kind]];
                if(packedLimit==0)foreach(int cap in caps)packedLimit+=cap;
                upload=new Tuft18[packedLimit];firsts=new int[kinds];counts=new int[kinds];
                if(patches21)for(int i=0;i<4;i++)packets.Push(new Packet{tufts=new Tuft18[packedLimit],first=new int[kinds],count=new int[kinds]});
                meshes=new Mesh[kinds*2];weight=new int[kinds*2];
                int rings=Mathf.CeilToInt(far/Size)+1;
                var steps=new List<Vector2Int>();
                for(int j=-rings;j<=rings;j++)for(int i=-rings;i<=rings;i++)steps.Add(new Vector2Int(i,j));
                steps.Sort((a,b)=>a.sqrMagnitude.CompareTo(b.sqrMagnitude));
                order=steps.ToArray();
                // All that can be in reach, and some that were just passed.
                keepers=Capacity(far);
                patches.EnsureCapacity(keepers+32);
                wanted=new List<Vector2Int>(keepers);
                gone=new List<Vector2Int>(keepers+32);
            }
            Patch Hitch130Patch()=>new Patch{first=new int[kinds],count=new int[kinds]};
#if AMHERST_TESTS
            int hitch132Made;
#endif
            GraphicsBuffer Hitch130Buffer(){
                Load13.Hitch130Count(Load13.Hitch130NewBuffer);
#if AMHERST_TESTS
                // -hitch132FailGrass, -hitch132FailUnder: the second buffer of that pool cannot be made.
                if(Valley.Has(this==town.grass18?"-hitch132FailGrass":"-hitch132FailUnder")&&++hitch132Made==2)
                    throw new InvalidOperationException("forced buffer failure in "+name);
#endif
                return new GraphicsBuffer(GraphicsBuffer.Target.Structured,upload.Length,32);
            }
            bool Full171=>gfx15Reach>=1&&town.host!=null&&town.host.FullWoods40;
            // One reach for the search, the drawing, the clearing and the pool. The deep woods belong to High.
            float View171=>this!=town.under18?far*gfx15Reach:Full171?far:gfx15Reach>=1?56:30*gfx15Reach;
            // Reserve the ordinary footprint. A larger view can still grow.
            internal System.Collections.IEnumerator Hitch130Warm(){
                int target=Mathf.Min(keepers,Capacity(View171))+4;
                int live=0;
                foreach(var patch in patches.Values)if(patch.tufts!=null)live++;
                double start=Time.realtimeSinceStartupAsDouble;
                while(buffers.Count+live<target||spare.Count+patches.Count<target){
                    if(buffers.Count+live<target)buffers.Enqueue(Hitch130Buffer());
                    if(spare.Count+patches.Count<target)spare.Push(Hitch130Patch());
                    if(Time.realtimeSinceStartupAsDouble-start<.002)continue;
                    yield return null;
                    start=Time.realtimeSinceStartupAsDouble;
                }
            }
            internal void Release(){
                Clear();
                while(buffers.Count>0)buffers.Dequeue().Dispose();
            }
            internal void Clear(){
                town.Patches21Stop();held=false;
                foreach(var packet in ready)packets.Push(packet);
                ready.Clear();
                foreach(var p in patches.Values)Drop(p);
                patches.Clear();
                if(now!=null){Drop(now);now=null;}
            }
            void Drop(Patch patch){
                if(patch.tufts!=null)buffers.Enqueue(patch.tufts);
                patch.tufts=null;patch.tile=null;
                spare.Push(patch);
            }
            internal bool Full(int kind)=>count[kind]>=made[kind].Length;
            internal int Count(int kind)=>count[kind];
            internal void Add(int kind,in Tuft18 tuft){
                if(!Full(kind))made[kind][count[kind]++]=tuft;
            }
            // The same curve as Keep18 in Patch18.hlsl: the share of the plants still standing at distance / reach.
            static float Keep(float x)=>x<.2f?1:x<.43f?Mathf.Lerp(1,.5f,(x-.2f)/.23f):x<.714f?Mathf.Lerp(.5f,.2f,(x-.43f)/.284f):Mathf.Lerp(.2f,0,(x-.714f)/.286f);
            static float Gap(Vector2Int key,Vector2 eye){
                var lo=(Vector2)key*Size;
                float x=Mathf.Max(0,Mathf.Max(lo.x-eye.x,eye.x-lo.x-Size)),y=Mathf.Max(0,Mathf.Max(lo.y-eye.y,eye.y-lo.y-Size));
                return Mathf.Sqrt(x*x+y*y);
            }

            internal void Draw(Camera cam){
                long began=System.Diagnostics.Stopwatch.GetTimestamp();
                // Placement changes with plant quality. Never reuse the other tier's buffers.
                bool full=Full171;
                if(lush!=full){Clear();lush=full;}
                int take130=this==town.grass18?Load13.Hitch130GrassTake:Load13.Hitch130UnderTake;
                Load13.Hitch130Begin(take130);
                Take21();planned=false;
                Load13.Hitch130End(take130);
                var eye=cam.transform.position;
                var look=cam.transform.forward;
                var map=new Vector2(eye.x,-eye.z);
                bool landing=town.host!=null&&town.host.Roots161Descending;
                if(landing)hurry=0;
                else if((map-eyeMap).sqrMagnitude>8*8)hurry=40;
                eyeMap=map;
                // From high up there is nothing to see of it.
                float headroom=above-(eye.y-town.Data.Height(eyeMap));
                // Fill the existing worker queue before the fans become visible.
                if(headroom<0&&!landing){waiting=0;late=1e9f;return;}
                // Sink the short fans before the whole pass stops on a flyover.
                float woodsScale=this==town.grass18&&lush?1-town.woodsGrass43*Mathf.SmoothStep(1,0,headroom/6):1;
                var flat=new Vector2(look.x,-look.z);
                if(flat.sqrMagnitude>.01f)flat.Normalize();
                var home=Vector2Int.FloorToInt(eyeMap/Size);
                float limit=View171;
                float radius=limit/Size+1.415f;
                wanted.Clear();late=1e9f;
                foreach(var step in order){
                    if(step.sqrMagnitude>radius*radius)break;
                    var key=home+step;
                    float gap=Gap(key,eyeMap);
                    if(gap>limit)continue;
#if AMHERST_TESTS
                    view171Scanned++;
#endif
                    var middle=((Vector2)key+Vector2.one*.5f)*Size;
                    var cell=WorldData.Cell(middle);
                    patches.TryGetValue(key,out var patch);
                    if(patch!=null&&(!town.active.TryGetValue(cell,out var live)||live.tile!=patch.tile)){patches.Remove(key);Drop(patch);patch=null;}
                    if(patch==null){
                        // Nothing to make behind the camera.
                        if(gap>11&&Vector2.Dot(middle-eyeMap,flat)<-6)continue;
                        wanted.Add(key);late=Mathf.Min(late,gap);
#if AMHERST_TESTS
                        view171Asked++;
#endif
                        continue;
                    }
                    if(headroom>=0&&patch.tufts!=null)Show(patch,gap,cam,woodsScale);
                }
                double build;
                var crew=this==town.grass18?town.grassCrew21:town.underCrew21;
                if(patches21&&(lush||hurry==0&&(crew==null||crew.missed<3))){
                    if(now!=null){Drop(now);now=null;}
                    planned=true;build=0;waiting=wanted.Count;
                }else{held=false;build=Build(eye);}
                if(patches.Count>Mathf.Min(keepers,Capacity(limit))){
                    gone.Clear();
                    foreach(var p in patches)if(Gap(p.Key,eyeMap)>limit+12)gone.Add(p.Key);
                    foreach(var key in gone){Drop(patches[key]);patches.Remove(key);}
                }
                double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000.0/System.Diagnostics.Stopwatch.Frequency;
#if AMHERST_TESTS
                plants145Frames++;
                plants145Ms+=ms;
#endif
                msSum+=ms;
                // The first frames after a jump build in a hurry behind a settling picture; report the rest.
                if(hurry>0)hurry--;
                else{worst=Math.Max(worst,ms);buildWorst=Math.Max(buildWorst,build);}
                if(Valley.Testing&&++frames==240){
                    if(!Load13.Hitch130Active)Debug.Log(FormattableString.Invariant($"AMHERST {name} cpu mean {msSum/frames:F3} ms worst {worst:F2} ms (build {buildWorst:F2}) patches {patches.Count} made {built} waiting {waiting} plants {sent/frames} parts {weightSum/frames} calls {calls/frames}"));
                    frames=built=calls=0;sent=weightSum=0;msSum=worst=buildWorst=0;
                }
            }
            // A few squares a frame, nearest patch first: at least one, then more while there is time.
            double Build(Vector3 eye){
                clock.Restart();
                double time=lush?(this==town.under18?.08:budget):hurry>0?6:budget;
                int next=0;bool any=false;
                while(!any||clock.Elapsed.TotalMilliseconds<time){
                    if(now!=null&&(!town.YardCellReady(now.cell,eye)||town.active[now.cell].tile!=now.tile||Gap(now.key,eyeMap)>View171+12)){Drop(now);now=null;}
                    if(now==null){
                        if(next>=wanted.Count)break;
                        var key=wanted[next++];
                        var cell=WorldData.Cell(((Vector2)key+Vector2.one*.5f)*Size);
                        if(patches.ContainsKey(key)||!town.YardCellReady(cell,eye))continue;
                        now=spare.Count>0?spare.Pop():Hitch130Patch();
                        now.key=key;now.cell=cell;now.tile=town.active[cell].tile;now.squares=0;
                        Array.Clear(count,0,kinds);
                    }
                    place(now.key*2+new Vector2Int(now.squares&1,now.squares>>1),now.cell);
                    any=true;
                    if(++now.squares==4){Finish(now);now=null;}
                }
                waiting=0;
                foreach(var key in wanted)if(!patches.ContainsKey(key))waiting++;
                return clock.Elapsed.TotalMilliseconds;
            }
            // ------------------------------------------------ by a worker (Patches21.cs)
            sealed class Packet {
                internal Vector2Int key,cell;
                internal WorldData.Tile tile;
                internal Tuft18[] tufts;
                internal int[] first,count;
                internal int total;
                internal Vector3 low,high;
            }
            readonly Stack<Packet> packets=new Stack<Packet>(4);
            readonly List<Packet> ready=new List<Packet>(4);
            readonly List<(Vector2Int key,Vector2Int cell,WorldData.Tile tile)> asks=new List<(Vector2Int,Vector2Int,WorldData.Tile)>(8);
            (Vector2Int key,Vector2Int cell,WorldData.Tile tile) inHand;
            bool held,planned;int placed;             // the patch begun and not finished, and how many of its squares are placed
            // The main thread says what is wanted, nearest first. False when there is nothing to do.
            internal bool Plan21(Vector3 eye){
                asks.Clear();
                if(!planned)return false;
                if(packets.Count==0)return false;
                if(held&&(!town.YardCellReady(inHand.cell,eye)||town.active[inHand.cell].tile!=inHand.tile||Gap(inHand.key,eyeMap)>View171+12))held=false;
                foreach(var key in wanted){
                    if(asks.Count>=8)break;
                    if(held&&key==inHand.key||patches.ContainsKey(key))continue;
                    bool queued=false;
                    foreach(var packet in ready)if(packet.key==key){queued=true;break;}
                    if(queued)continue;
                    var cell=WorldData.Cell(((Vector2)key+Vector2.one*.5f)*Size);
                    if(town.YardCellReady(cell,eye))asks.Add((key,cell,town.active[cell].tile));
                }
                return held||asks.Count>0;
            }
            internal void Work21(Crew21 crew){
                int next=0;
                do{
                    if(!held){
                        if(next>=asks.Count||packets.Count==0)return;
                        inHand=asks[next++];held=true;placed=0;Array.Clear(count,0,kinds);
                    }
                    place(inHand.key*2+new Vector2Int(placed&1,placed>>1),inHand.cell);
                    if(++placed<4)continue;
                    var p=packets.Pop();held=false;
                    p.key=inHand.key;p.cell=inHand.cell;p.tile=inHand.tile;
                    p.total=Order(p.key,p.tufts,p.first,p.count,out p.low,out p.high);
                    ready.Add(p);
                }while(crew.Goes);
            }
            void Take21(){
                // Leave completed packets in order until their upload slice.
                int take=lush&&this==town.under18?Math.Min(2,ready.Count):ready.Count;
                for(int i=0;i<take;i++){
                    var p=ready[i];
                    packets.Push(p);
                    if(patches.ContainsKey(p.key)||!town.active.TryGetValue(p.cell,out var block)||block.tile!=p.tile)continue;
                    var patch=spare.Count>0?spare.Pop():Hitch130Patch();
                    patch.key=p.key;patch.cell=p.cell;patch.tile=p.tile;
                    Publish(patch,p.tufts,p.first,p.count,p.total,p.low,p.high);
                }
                ready.RemoveRange(0,take);
            }
            // Every patch that stands, laid out again here and compared with what the graphics card has.
            internal string Check21(){
                held=false;now=null;int looked=0,wrong=0,live=0;
                var card=new Tuft18[upload.Length];
                foreach(var patch in patches.Values){
                    if(patch.tufts!=null)live++;
                    if(!town.active.TryGetValue(patch.cell,out var block)||block.tile!=patch.tile)continue;
                    Array.Clear(count,0,kinds);
                    for(int k=0;k<4;k++)place(patch.key*2+new Vector2Int(k&1,k>>1),patch.cell);
                    int total=Order(patch.key,upload,firsts,counts,out var low,out var high);looked++;
                    bool same=(patch.tufts!=null)==(total>0);
                    for(int k=0;k<kinds;k++)same&=counts[k]==patch.count[k]&&firsts[k]==patch.first[k];
                    if(same&&total>0)same=patch.tufts.count==upload.Length&&patch.tufts.stride==32&&patch.bounds.Equals(Grass127Bounds(low,high));
                    if(same&&total>0){
                        patch.tufts.GetData(card,0,0,total);
                        same=System.Runtime.InteropServices.MemoryMarshal.AsBytes(new ReadOnlySpan<Tuft18>(card,0,total)).SequenceEqual(
                            System.Runtime.InteropServices.MemoryMarshal.AsBytes(new ReadOnlySpan<Tuft18>(upload,0,total)));
                    }
                    if(!same)wrong++;
                }
                return $"{looked} checked, {wrong} different, buffers {live} live {buffers.Count} spare {(live+buffers.Count)*upload.Length*32} bytes, peak {grass127Peak}/{upload.Length}";
            }
            // All four squares are placed: into random order and onto the graphics card, once.
            void Finish(Patch patch){
                int total=Order(patch.key,upload,firsts,counts,out var low,out var high);
                Publish(patch,upload,firsts,counts,total,low,high);
            }
            int Order(Vector2Int key,Tuft18[] upload,int[] first,int[] counts,out Vector3 low,out Vector3 high){
                int total=0;
                uint roll=unchecked((uint)(key.x*73856093^key.y*19349663))|1u;
                low=Vector3.one*1e9f;high=Vector3.one*-1e9f;
                for(int kind=0;kind<kinds;kind++){
                    var list=made[kind];int n=count[kind];
                    first[kind]=total;counts[kind]=n;
                    for(int i=n-1;i>0;i--){
                        roll^=roll<<13;roll^=roll>>17;roll^=roll<<5;
                        int other=(int)(roll%(uint)(i+1));
                        (list[i],list[other])=(list[other],list[i]);
                    }
                    for(int i=0;i<n;i++){low=Vector3.Min(low,list[i].at);high=Vector3.Max(high,list[i].at);}
                    if(total+n>upload.Length)throw new InvalidOperationException("Plant patch exceeds packed capacity.");
                    Array.Copy(list,0,upload,total,n);
                    total+=n;
                }
                grass127Peak=Math.Max(grass127Peak,total);
                return total;
            }
            Bounds Grass127Bounds(Vector3 low,Vector3 high){
                // Leave room for sideways wind and the tallest plants.
                Bounds bounds=default;
                if(this==town.under18)bounds.SetMinMax(low-new Vector3(1.6f,1,1.6f),high+new Vector3(1.6f,2.6f,1.6f));
                else bounds.SetMinMax(low-new Vector3(.8f,.3f,.8f),high+new Vector3(.8f,1.6f,.8f));
                return bounds;
            }
            void Publish(Patch patch,Tuft18[] upload,int[] first,int[] counts,int total,Vector3 low,Vector3 high){
                Array.Copy(first,patch.first,kinds);Array.Copy(counts,patch.count,kinds);
                if(total>0){
                    patch.bounds=Grass127Bounds(low,high);
                    patch.tufts=buffers.Count>0?buffers.Dequeue():Hitch130Buffer();
                    patch.tufts.SetData(upload,0,0,total);
                    var origin=WorldData.Origin(patch.cell);
                    patch.props.SetBuffer(tuftsId,patch.tufts);
                    patch.props.SetVector(cellId,new Vector4(origin.x,origin.y,0,0));
                }
                patch.born=hurry>0&&!lush?-10:Time.time;
                patches[patch.key]=patch;
                built++;
            }
            void Show(Patch patch,float gap,Camera cam,float woodsScale){
                if(this==town.under18&&gap>=52&&patch.count[Woods156Fern]+patch.count[Woods156Sapling]+patch.count[Woods156Branch]==0)return;
                if(!Valley.Visible(patch.bounds))return;
                if(!town.active.TryGetValue(patch.cell,out var block)||block.tint==null)return;
                patch.props.SetTexture(pageId,block.tint);
                var settings=new Vector4(gfx15Thin/4f,hold,lush?1:0,town.woodsGrass43);
                patch.props.SetVector(plantsId,settings);
                patch.props.SetColor(wetId,town.groundWet);
                var args=new RenderParams(material){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true,
                    worldBounds=patch.bounds,matProps=patch.props,camera=cam};
                float grown=Mathf.Clamp01((Time.time-patch.born)/.7f);
                if(town.low73!=0){
                    var center=patch.bounds.center;
                    grown*=1-.78f*Mathf.Clamp01(town.Gust73(new Vector2(center.x,center.z)).magnitude);
                }
                int start=this==town.under18&&gap>=52?Woods156Fern:0;
                float view=View171;
                for(int kind=start;kind<kinds;kind++){
                    int all=patch.count[kind];
                    bool fern=this==town.under18&&kind==Under18Fern;
                    bool forest=this==town.under18&&kind>=Woods156Fern;
                    float limit=forest?reach[kind]:(fern&&!lush?30:reach[kind])*gfx15Reach;
                    bool lawn=this==town.grass18&&kind==Grass9Mown;
                    if(lush&&lawn)limit=23;
                    // The shader thins toward this, so nothing is cut off at the edge of the search.
                    limit=Mathf.Min(limit,view);
                    if(all==0||gap>=limit)continue;
                    // Enough for the patch's nearest plant; the shader sinks the last ones by each plant's own distance.
                    // Sparse wood still needs a low first rank to grow near its outer limit.
                    bool wood=this==town.under18&&kind>=Sapling40;
                    int ranks=wood&&!forest?8:all;
                    float fullRange=forest&&lush?.78f:lawn&&lush?.18f:hold;
                    int n=Mathf.Min(all,Mathf.CeilToInt(Keep(Mathf.Max(0,gap/limit-fullRange)/(1-fullRange))*gfx15Thin/4f*1.12f*ranks));
                    if(n<=0)continue;
                    float blend=wood?(Valley.Hash01(patch.key.x,patch.key.y,410+kind)<.5f?0:1):gap>farMesh?1:0;
                    if(lawn)blend=lush&&gap<12?0:1;
                    // Match the shader's thinning curve to the number submitted.
                    if(settings.y!=fullRange){
                        settings.y=fullRange;
                        patch.props.SetVector(plantsId,settings);
                    }
                    if(fern&&lush){
                        // Grow the replacement before shrinking the old fronds. Keep one full silhouette.
                        var center=((Vector2)patch.key+Vector2.one*.5f)*Size;
                        blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(5,farMesh,Vector2.Distance(center,eyeMap)));
                    }
                    for(int lod=blend>=1?1:0;lod<=(blend>0?1:0);lod++){
                        int id=kind*2+lod;
                        float scale=Mathf.Min(1,2*(lod==0?1-blend:blend));
                        if(kind==Grass9Woods)scale*=woodsScale;
                        patch.props.SetVector(rangeId,new Vector4(patch.first[kind],ranks,grown*scale,limit));
                        Graphics.RenderMeshPrimitives(args,meshes[id],0,n);
#if AMHERST_TESTS
                        if(lawn&&gap<12)plants147Lawn+=n;
                        if(forest){
                            if(gap>limit*.95f)view171Outer=Mathf.Max(view171Outer,n/(float)all);
                            if(kind==Woods156Fern)woods156Ferns+=n;
                            else if(kind==Woods156Sapling)woods156Saplings+=n;
                            else woods156Branches+=n;
                            woods156Triangles+=(long)n*weight[id];
                        }
                        plants145Calls++;
                        plants145Instances+=n;
                        plants145Parts+=(long)n*weight[id];
#endif
                        calls++;sent+=n;weightSum+=(long)n*weight[id];
                    }
                }
            }
        }

        const int Grass18Kinds=5,Grass18Weed=4;           // the four kinds of Grass9.cs, then broad-leaved weeds
        const float Grass18Disc=.141f;                    // a tuft covers a disc with the area of a quarter-metre square
        static readonly int[] grass18Roots={13,7,6,3};    // plants of three blades in a tuft
        // Lawns are too short to see further; tall grass is not.
        static readonly float[] grass18Reach={35,60,60,35,20};
        bool grass18Ready,grass18Failed;
        Material grass18Material;
        Plants18 grass18;
        Vector2[][] grass18Feet;                          // the roots of each kind's tuft, for the probe
        readonly Grass9Patch grass18Square=new Grass9Patch();

        bool Grass18Init(){
            grass18Ready=true;
            var template=Resources.Load<Material>("Grass9/Grass18");
            if(template==null||!template.shader||!template.shader.isSupported||!SystemInfo.supportsComputeShaders){
                grass18Failed=true;Shader.SetGlobalFloat("_Grass9",0);Debug.LogError("AMHERST grass18 requires Grass9/Grass18, a supported shader and compute support");return false;
            }
            Shader.SetGlobalFloat("_Grass9",1);
            grass18Material=new Material(template);
            // Subdividing a square meter still gives at most 16 tufts. Only whole lawns add weeds.
            const int packed=4*16*(16+3);
            grass18=new Plants18(this,"grass18",grass18Material,grass18Reach,new[]{1024,1024,1024,1024,192},22,14,0,.35,Grass18Place,packed);
            grass18Feet=new Vector2[Grass18Kinds][];
            for(int kind=0;kind<Grass18Kinds;kind++){Grass18Mesh(kind,false);Grass18Mesh(kind,true);}
            Debug.Log(FormattableString.Invariant($"AMHERST grass18 ready: blades in a tuft {grass18.weight[0]} {grass18.weight[2]} {grass18.weight[4]} {grass18.weight[6]}"));
            return true;
        }
        void Grass18Release(){
            if(grass18!=null){grass18.Release();foreach(var m in grass18.meshes)if(m)Destroy(m);}
            if(grass18Material)Destroy(grass18Material);
            grass18=null;grass18Failed=true;
        }

        // ------------------------------------------------------------ meshes
        // One tuft of a kind. As in placement, every tuft is turned and shaded by its own numbers.
        void Grass18Mesh(int kind,bool far){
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
                int count=grass18Roots[kind];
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
                    // Leave the original three in the same places across the mesh boundary.
                    int fans=kind==Grass9Mown&&!far?4+((i&1)==0?1:0):3;
                    for(int fan=0;fan<fans;fan++){
                        float f1=fan<3?R():fan==3?r4:r5,f2=fan<3?R():fan==3?r5:r1;
                        float f3=fan<3?R():fan==3?r2:r4,f4=fan<3?R():fan==3?r3:r2;
                        float high,half,lean;
                        if(kind==Grass9Mown){high=(.046f+.032f*r1*r1+(r2>.94f?.028f:0))*(.7f+.55f*f1);half=.00276f+.00168f*f2;lean=.25f+.9f*f3;}
                        else if(kind==Grass9Verge){high=(.13f+.17f*r1*r1+(r2>.9f?.12f:0))*(.6f+.65f*f1);half=.004f+.003f*f2;lean=.2f+.9f*f3;}
                        else if(kind==Grass9Woods){high=(.05f+.09f*r1*r1)*(.6f+.6f*f1);half=.0035f+.0025f*f2;lean=.4f+.8f*f3;}
                        else if(tall){high=(.26f+.3f*r1)*(.7f+.45f*f1);half=.0034f+.0026f*f2;lean=.12f+.7f*f3;}
                        else{high=(.07f+.1f*r1)*(.6f+.7f*f1);half=.0036f+.0024f*f2;lean=.4f+.7f*f3;}
                        blades++;
                        float turn=r2*44+(fan==4?3.14f:fan==3?1.04f:fan*2.094f)+f4*1.3f;
                        var toward=new Vector3(Mathf.Cos(turn),0,Mathf.Sin(turn));
                        var sideways=new Vector3(-toward.z,0,toward.x);
                        var face=Vector3.Cross(sideways,new Vector3(toward.x*lean,1,toward.z*lean)).normalized;
                        if(face.y<0)face=-face;
                        var normal=Vector3.Lerp(Vector3.up,face,.65f).normalized;
                        float own=Mathf.Repeat(r3+fan*.29f+f4*.2f,1);
                        var color=new Color(own,fan>=3?1:0,kind==Grass9Mown?.07f:kind==Grass9Verge?.3f:kind==Grass9Field?.18f:.65f,0);
                        var root=at+new Vector2(toward.x,toward.z)*.006f;
                        var foot=new Vector3(root.x,-.006f,root.y);
                        var flat=new Vector2(sideways.x,sideways.z)*half;
                        Vector3 Spine(float t)=>foot+toward*(high*lean*.75f*t*t)+Vector3.up*(high*t*(1-.18f*lean*t*t));
                        int q=m.v.Count;
                        m.Add(Spine(0),normal,kind,0,root,flat,color);m.Add(Spine(0),normal,kind,0,root,-flat,color);
                        if(kind==Grass9Mown&&fan==4){
                            // One offset shoulder bends the silhouette for one extra triangle.
                            m.Add(Spine(.54f),normal,kind,.54f,root,flat*.74f,color);
                            m.Add(Spine(1),normal,kind,1,root,Vector2.zero,color);
                            m.tri.Add(q);m.tri.Add(q+1);m.tri.Add(q+2);
                            m.tri.Add(q+2);m.tri.Add(q+1);m.tri.Add(q+3);
                            continue;
                        }
                        if(far||kind==Grass9Mown){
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
            grass18.meshes[id]=mesh;grass18.weight[id]=blades;grass18Feet[kind]=feet.ToArray();
        }

        // ------------------------------------------------------------ placing
        void Grass18Add(int kind,in Matrix4x4 m,Vector3 local,float slopeX,float slopeZ,float high){
            var at=m.MultiplyPoint3x4(local);
            // Meadow stands in tufts of unequal height.
            if(kind==Grass9Field){
                // Taller stands with a sheltered understory. Keep the tips
                // inside the existing patch bounds even with seed heads.
                high=Mathf.Min(2.15f,high*(1.05f+.57f*Valley.Hash01(at.x,at.z,182)));
            }else high*=.88f+.24f*Valley.Hash01(at.x,at.z,182);
            grass18.Add(kind,new Tuft18{at=at,turn=6.28318f*Valley.Hash01(at.x,at.z,183),slopeX=slopeX,slopeZ=slopeZ,high=high,own=Valley.Hash01(at.x,at.z,181)});
        }
        // A 4 m square: placed by the old rules, then cut into tufts a quarter of a metre wide.
        void Grass18Place(Vector2Int key,Vector2Int cell){
            var square=grass18Square;
            Grass9Make(square,key,cell);
            var road147=square.plants147Road;
            var center147=(Vector2)key*4+Vector2.one*2;
            var outward147=(center147-road147.point).normalized;
            for(int n=0;n<square.count;n++){
                ref var clump=ref square.clumps[n];
                var m=clump.m;
                int kind=clump.mesh/Grass9Shapes,shape=clump.mesh%Grass9Shapes;
                // The shear of Grass9Put, back in world axes.
                float slopeX=m.m10*m.m00+m.m12*m.m02,slopeZ=m.m10*m.m20+m.m12*m.m22,high=m.m11;
                float density=1;
                if(grass18.lush&&kind!=Grass9Mown){
                    float depth=road147.distance-road147.width+(m.m03-center147.x)*outward147.x+(-m.m23-center147.y)*outward147.y;
                    var p=new Vector2(m.m03,-m.m23);
                    if(depth>.7f&&depth<11&&Plants150Shoulder(square.tile,p,outward147,kind==Grass9Woods)){
                        // Keep the open side of the stand on the same mask as its ferns.
                        kind=Grass9Woods;
                        high*=1+3.6f*Plants147Edge(p,depth);
                    }
                }
                if(grass18.lush&&(kind==Grass9Verge||kind==Grass9Field)){
                    var p=new Vector2(m.m03,-m.m23);
                    var tile=square.tile;
                    var near=Data.Nearest(tile,p);
                    float gap=near.distance-near.width;
                    if(gap<6&&!RuralGround.Cultivated(tile.At(p))){
                        // Follow the road through bends. A little cross-slope drift separates the two banks.
                        var q=Vector2.Lerp(near.point,p,.28f);
                        float stand=Mathf.PerlinNoise(q.x*.092f+61,q.y*.092f+197);
                        float tufts=Mathf.PerlinNoise(p.x*.41f+39,p.y*.41f+71);
                        float cover=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,.65f,stand+.35f*(tufts-.5f)));
                        float wear=0;
                        var local=p-WorldData.Origin(cell);
                        int x=1+Mathf.FloorToInt(local.x*2),y=1+Mathf.FloorToInt(local.y*2);
                        if(tile.walkField!=null&&(uint)x<290&&(uint)y<290){
                            int k=4*(290*y+x);
                            wear=Mathf.InverseLerp(12,119,Mathf.Max(tile.walkField[k+2],tile.walkField[k+3]));
                        }
                        if(YardWalk(p,.78f))wear=1;
                        float road=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3,6,gap));
                        density=Mathf.Lerp(1,Mathf.Min(1,cover*1.45f)*(1-.82f*wear),road);
                        high*=Mathf.Lerp(1,(.28f+.82f*cover)*(1-.74f*wear),road);
                    }
                }
                int across=shape<3?4:shape<5?2:1;
                float wander=across<4?0:kind==Grass9Field?.06f:.03f;
                for(int b=0;b<across;b++)for(int a=0;a<across;a++){
                    var local=new Vector3((a+.5f-across*.5f)*.25f,0,(b+.5f-across*.5f)*.25f);
                    float x=m.m03+local.x*3,z=m.m23+local.z*3;
                    local.x+=(Valley.Hash01(x,z,184)-.5f)*2*wander;local.z+=(Valley.Hash01(x,z,185)-.5f)*2*wander;
                    if(density<1&&Valley.Hash01(x,z,409)>=density)continue;
                    float height=high;
                    if(kind==Grass9Field&&square.tile.fields!=null){
                        var root=m.MultiplyPoint3x4(local);
                        var p=new Vector2(root.x,-root.z);
                        if(RuralGround.Cultivated(square.tile.At(p))){
                            float row=RuralGround.Row(square.tile.fields,p-WorldData.Origin(cell),p);
                            if(row>=0){
                                if(row<.32f)continue;
                                // Dense raised centres with lower side shoots. Keep the
                                // same phase as the tilled soil and leave the furrow bare.
                                height*=Mathf.Lerp(.68f,1.62f,Mathf.InverseLerp(.32f,.94f,row));
                            }
                        }
                    }
                    Grass18Add(kind,m,local,slopeX,slopeZ,height);
                }
                if(kind==Grass9Mown&&shape==2&&(!grass18.lush||Valley.Hash01(m.m03,m.m23,145)<.34f))for(int w=0;w<3;w++)
                    Grass18Add(Grass18Weed,m,new Vector3(Valley.Hash01(m.m03+w,m.m23,186)-.5f,0,Valley.Hash01(m.m03,m.m23+w,187)-.5f)*.8f,slopeX,slopeZ,1);
            }
        }

        // ------------------------------------------------------------ drawing
        void Grass18Draw(Camera cam){
            if(!grass18Ready)Grass18Init();
            if(grass18Failed)return;
            Grass9Globals();
            grass18.Draw(cam);
            grass9Waiting=grass18.waiting;grass9Late=grass18.late;
        }

    }
}
