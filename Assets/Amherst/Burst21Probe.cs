#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;
using Debug=UnityEngine.Debug;

// -amherstTest -detail -burst21Probe     the loops on the other cores (Burst21*.cs) against the old ones, thing by thing
//   At 12 places over the town, four ways round each, and on a drive of 700 m: the trees and crowns either way would draw,
//   in the same order. At the places also the walk raster of the cell. Once: the solid raster of the kerbside props.
//   Then the time Neighborhood.Draw takes on the main thread with the switch on and off, in turns.
//   Then blocks that are read while none is in view, and quick jumps.
// The first line fails when Burst did not compile the jobs: the others would then compare ordinary code with itself.
namespace Amherst {
    public sealed partial class Neighborhood{
        // near: trees and shrubs by GatherGrove. far: crowns of the far forest. All looks are counted, repeats too.
        // An edge is a thing that only one way draws and that really lies on a limit (NearLimit21, FarLimit21); any other is wrong.
        internal sealed class Score21{
            internal int looks,near,far,wrongNear,wrongFar,edgesNear,edgesFar,stale;internal float worst;
            internal bool Good=>near>0&&far>0&&wrongNear+wrongFar+stale==0&&edgesNear<=1+near/2000&&edgesFar<=1+far/2000;
            internal string Says=>FormattableString.Invariant($"{near} near and {far} far compared in {looks} looks; wrong {wrongNear} near, {wrongFar} far; on a limit {edgesNear} near, {edgesFar} far; stale copies {stale}; largest difference {worst:E1}");
            internal readonly List<double> nearOld=new List<double>(),nearNew=new List<double>(),nearJob=new List<double>(),
                farOld=new List<double>(),farNew=new List<double>(),farJob=new List<double>(),begin=new List<double>();
            internal static double Middle(List<double> v){if(v.Count==0)return 0;v.Sort();return v[v.Count/2];}
        }
        // The loop the jobs replace, kept here to compare with.
        void DrawForest(Vector3 eye){
            for(int i=0;i<8;i++)canopyDraw[i].Clear();
            foreach(var pair in forest.pages){
                var g=pair.Value;
                if(g==null||!GeometryUtility.TestPlanesAABB(planes,g.box))continue;
                // A 144 m square, not the expanded box used to cull branches.
                // Both bounds are conservative even on the diagonal.
                var delta=g.box.center-eye;
                float x=Mathf.Abs(delta.x),z=Mathf.Abs(delta.z);
                float tx=Mathf.Max(0,x-72),tz=Mathf.Max(0,z-72);
                float near=tx*tx+tz*tz,far=(x+72)*(x+72)+(z+72)*(z+72);
                if(near>=LastWood*LastWood*gfx15Far||far<FirstWood*FirstWood)continue;
                bool full=near>=FullWood*FullWood&&far<=ThinWood*ThinWood;
                for(int i=0;i<8;i++){
                    var source=g.groups[i];
                    if(source==null)continue;
                    var output=canopyDraw[i];
                    if(full){output.AddRange(source);continue;}
                    for(int j=0;j<source.Length;j++){
                        ref readonly var tree=ref source[j];
                        float dx=tree.m03-eye.x,dz=tree.m23-eye.z,d=dx*dx+dz*dz;
                        if(d<FirstWood*FirstWood||d>=LastWood*LastWood)continue;
                        if(d>=FullWood*FullWood&&d<=ThinWood*ThinWood){output.Add(tree);continue;}
                        float fade=d<FullWood*FullWood?(Mathf.Sqrt(d)-FirstWood)/(FullWood-FirstWood):
                            (LastWood-Mathf.Sqrt(d))/(LastWood-ThinWood);
                        float taper=Mathf.SmoothStep(0,1,fade);
                        if(taper<.025f)continue;
                        var m=tree;
                        m.m00*=taper;m.m02*=taper;m.m20*=taper;m.m22*=taper;m.m11*=taper;
                        output.Add(m);
                    }
                }
            }
            var draw=new RenderParams(ridgeLeaves){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false};
            for(int i=0;i<8;i++){
                var list=canopyDraw[i];
                for(int k=0;k<list.Count;k+=buffer.Length){
                    int n=Mathf.Min(buffer.Length,list.Count-k);
                    Graphics.RenderMeshInstanced(draw,profiles[i],0,list,n,k);
                }
            }
        }
        // Everything the near trees come to: the far lists of each kind, the batches of the old meshes, the shadow casters.
        List<Matrix4x4[]> Trees21Now(){
            var all=new List<Matrix4x4[]>();
            if(kinds18!=null)foreach(var k in kinds18)all.Add(k.far.ToArray());
            // Keep the same slot even if a model appeared in just one pass, exactly on a limit.
            for(int i=0;i<models.Count;i++)all.Add(visible.TryGetValue(i,out var poses)?poses.ToArray():Array.Empty<Matrix4x4>());
            foreach(var list in casters)all.Add(list.ToArray());
            return all;
        }
        void Same21(Matrix4x4[] a,Matrix4x4[] b,Score21 s,bool near,Vector3 eye){
            int wrong=0,edges=0;
            for(int i=0,j=0;i<a.Length||j<b.Length;){
                if(i<a.Length&&j<b.Length&&At21(a[i],b[j])){
                    bool same=true;
                    for(int k=0;k<16;k++){
                        float off=Mathf.Abs(a[i][k]-b[j][k])/Mathf.Max(1,Mathf.Abs(a[i][k]));
                        s.worst=Mathf.Max(s.worst,off);if(!(off<=1e-4f))same=false;
                    }
                    if(!same)wrong++;
                    i++;j++;continue;
                }
                // One side has a thing the other has not. Allowed only exactly on a limit, where the last bit of a sum decides.
                bool left=i<a.Length;
                if(left&&j<b.Length){
                    int inB=Ahead21(b,j,a[i]),inA=Ahead21(a,i,b[j]);
                    left=inB<0||inA>=0&&inA<=inB;
                }
                var odd=left?a[i++]:b[j++];
                if(near?NearLimit21(odd,eye):FarLimit21(odd,eye))edges++;else wrong++;
            }
            if(near){s.near+=a.Length;s.wrongNear+=wrong;s.edgesNear+=edges;}
            else{s.far+=a.Length;s.wrongFar+=wrong;s.edgesFar+=edges;}
        }
        // How many places further on. A whole page of the forest, up to 144 crowns, may be on one side only.
        static int Ahead21(Matrix4x4[] list,int from,in Matrix4x4 m){
            for(int k=from,to=Mathf.Min(list.Length,from+300);k<to;k++)if(At21(list[k],m))return k-from;
            return -1;
        }
        // In metres. A float steps by .25 to .5 mm at 2 to 8 km from the origin, and a sum over a plane rounds several times.
        const double Limit21=.004;
        static bool On21(double v,double limit)=>Math.Abs(v-limit)<Limit21;
        static double Smooth21(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
        // Does a size cross .025, below which nothing is drawn, within the limit's width?
        static bool Gone21(Func<double,double> size,double at)=>size(at-Limit21)<.025!=size(at+Limit21)<.025;
        static double NearSize21(double flat){double fade=Math.Max(0,(flat-FirstWood)/(FullWood-FirstWood));return 1-Smooth21(fade*fade);}
        static double FarSize21(double flat)=>flat<FirstWood||flat>=LastWood?0:
            Smooth21(flat<FullWood?(flat-FirstWood)/(FullWood-FirstWood):flat<=ThinWood?1:(LastWood-flat)/(LastWood-ThinWood));
        static bool Plane21(Vector4[] clip,double x,double y,double z){
            foreach(var p in clip)if(On21(p.x*x+p.y*y+p.z*z+p.w,0))return true;
            return false;
        }
        // Every limit GatherGrove, GroveOne, Flora13Add and AddCaster know, for the record this pose was made from.
        bool NearLimit21(in Matrix4x4 m,Vector3 eye){
            foreach(var block in active.Values)foreach(var tree in block.grove){
                var t=tree.pose;
                if(!At21(t,m))continue;
                double dx=(double)t.m03-eye.x,dy=(double)t.m13-eye.y,dz=(double)t.m23-eye.z;
                double flat=Math.Sqrt(dx*dx+dz*dz),d=Math.Sqrt(dx*dx+dy*dy+dz*dz),level=d*Math.Sqrt(gfx15Leaf);
                if(On21(flat,FullWood)||On21(d,105)||Plane21(canopyPlanes,t.m03,t.m13,t.m23)||Plane21(shadePlanes,t.m03,t.m13,t.m23))return true;
                if(tree.brushRange>0){
                    if(On21(d,tree.brushRange)||On21(level,tree.brushRange)||On21(level,95))return true;
                    continue;
                }
                if(Gone21(NearSize21,flat)||On21(level,Math.Sqrt(tree.close2))||On21(level,Math.Sqrt(tree.middle2)))return true;
                double f=Math.Max(0,Math.Min(1,-(dx*castSweep.x+dz*castSweep.y)*inverseSweep)),x=dx+f*castSweep.x,z=dz+f*castSweep.y;
                if(On21(flat,128)||On21(Math.Sqrt(x*x+z*z),128)||On21(flat,50+Mathf.Repeat(t.m03*.53f+t.m23*1.3f,15)))return true;
            }
            return false;
        }
        // The crown's own distance, or its whole page on a plane of the camera or on the outer distance.
        bool FarLimit21(in Matrix4x4 m,Vector3 eye){
            double dx=(double)m.m03-eye.x,dz=(double)m.m23-eye.z;
            if(Gone21(FarSize21,Math.Sqrt(dx*dx+dz*dz)))return true;
            if(!forest.pages.TryGetValue(WorldData.Cell(new Vector2(m.m03,-m.m23)),out var page)||page==null)return false;
            Vector3 c=page.box.center,e=page.box.extents;
            foreach(var p in planes){
                var n=p.normal;
                if(On21((double)n.x*c.x+(double)n.y*c.y+(double)n.z*c.z+p.distance+(double)Math.Abs(n.x)*e.x+(double)Math.Abs(n.y)*e.y+(double)Math.Abs(n.z)*e.z,0))return true;
            }
            double tx=Math.Max(0,Math.Abs((double)c.x-eye.x)-72),tz=Math.Max(0,Math.Abs((double)c.z-eye.z)-72);
            return On21(Math.Sqrt(tx*tx+tz*tz),LastWood*Math.Sqrt(gfx15Far));
        }
        // Do the copies the job reads still say what the groves say? The count alone decides whether they are made anew.
        int Stale21(){
            int n=0;
            foreach(var block in active.Values){
                var kept=block.grove21;
                if(kept==null||kept.count!=block.grove.Count){n++;continue;}
                for(int i=0;i<kept.count;i++){
                    var now=Grove21.Of(block.grove[i]);
                    if(!Like21(now,kept.trunk[i])||grove21Seen.Count>0&&!Like21(now,grove21Trunks[kept.first+i]))n++;
                }
            }
            return n;
        }
        static bool Like21(in Trunk21 a,in Trunk21 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z&&a.brush==b.brush&&a.bare==b.bare&&a.shrub==b.shrub;
        internal int Seen21=>grove21Seen.Count;
        // As if all blocks (or every second one) had just been attached. With all of them the arrays go as well, as before the first frame.
        internal void Forget21(bool all){
            int n=0;
            foreach(var block in active.Values)if(all||(n++&1)==0){block.grove21?.Drop();block.grove21=null;}
            if(all)Trees21Release();
        }
        static bool At21(in Matrix4x4 a,in Matrix4x4 b)=>Mathf.Abs(a.m03-b.m03)<.001f&&Mathf.Abs(a.m23-b.m23)<.001f;
        static double Ms21(long from)=>(Stopwatch.GetTimestamp()-from)*1000.0/Stopwatch.Frequency;
        bool recordGrove21;
        void Fresh21(){PrepareGrove();foreach(var list in visible.Values)list.Clear();}
        // Capture both passes without making a second set of renderers in this frame.
        internal void Compare21(Camera cam,Score21 s){
            bool was=Burst21.On;var eye=cam.transform.position;
            GeometryUtility.CalculateFrustumPlanes(cam,planes);
            recordGrove21=true;
            Burst21.On=false;Fresh21();
            long t=Stopwatch.GetTimestamp();
            foreach(var block in active.Values)if(GeometryUtility.TestPlanesAABB(planes,block.bounds))GatherGrove(block.grove,eye);
            s.nearOld.Add(Ms21(t));
            var trees=Trees21Now();
            t=Stopwatch.GetTimestamp();DrawForest(eye);s.farOld.Add(Ms21(t));

            Burst21.On=true;Fresh21();
            t=Stopwatch.GetTimestamp();Burst21Begin(eye);s.begin.Add(Ms21(t));
            // In the game the main thread does other work meanwhile. Here it watches when they are done.
            double near=-1,far=-1;
            while(near<0||far<0){
                if(near<0&&grove21Job.IsCompleted)near=Ms21(t);
                if(far<0&&forest21Job.IsCompleted)far=Ms21(t);
            }
            s.nearJob.Add(near);s.farJob.Add(far);
            t=Stopwatch.GetTimestamp();Grove21Take(eye);s.nearNew.Add(Ms21(t));
            t=Stopwatch.GetTimestamp();Forest21Take();s.farNew.Add(Ms21(t));
            Burst21.On=was;recordGrove21=false;

            s.looks++;s.stale+=Stale21();
            var now=Trees21Now();
            if(now.Count!=trees.Count)s.wrongNear++;
            for(int i=0;i<Mathf.Min(now.Count,trees.Count);i++)Same21(trees[i],now[i],s,true,eye);
            for(int k=0;k<8;k++){
                var old=canopyDraw[k].ToArray();
                int from=forest21Count>0?forest21Starts[k]:0,to=forest21Count>0?forest21Starts[k+1]:0;
                var made=new Matrix4x4[to-from];
                if(made.Length>0)Unity.Collections.NativeArray<Matrix4x4>.Copy(forest21Poses,from,made,0,made.Length);
                Same21(old,made,s,false,eye);
            }
        }
    }

    public sealed partial class Homecoming{
        IEnumerator Burst21Probe(){
            testing=true;page=0;crash8Scripted=true;mute=true;
            Gfx15Uncap();Time.captureDeltaTime=0;
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);Navigate(-1);
            int failed=0;
            void Line(bool ok,string what){if(!ok)failed++;Debug.Log((ok?"PROBE PASS burst21 ":"PROBE FAIL burst21 ")+what);}
            var places=new (string name,Vector2 at)[]{("home",new Vector2(662,-1016)),("downtown",new Vector2(-385,1660)),("north pleasant",new Vector2(-380,1200)),
                ("college",new Vector2(-213,2112)),("campus",new Vector2(-1155,83)),("campus north",new Vector2(-1000,-500)),("mall",new Vector2(-2689,3491)),
                ("pond",new Vector2(-390,-2847)),("woods",new Vector2(-390,-1900)),("loop",new Vector2(674,-1290)),("east",new Vector2(598,300)),("south",new Vector2(-400,2700))};
            // In these the maps give walks or lanes for certain. Elsewhere a cell may have none, and then its raster proves nothing.
            var walked=new HashSet<string>{"downtown","north pleasant","college","campus","mall"};
            bool on=Burst21.On;Burst21.On=true;
            Burst21.Tell();
            Line(Burst21.Compiled,Burst21.Compiled?"the jobs are compiled by Burst":"not compiled by Burst: everything below compares ordinary code with ordinary code");
            if(folkWalks==null)Line(false,"no walk raster to compare: there are no townsfolk");
            if(kerbside==null)Line(false,"no solid raster to compare: there are no kerbside props");
            foreach(var place in places){
                var at=data.Snap(place.at);
                Place(at,0);
                yield return Stream13Settle(400);          // new trees come three a frame
                var s=new Neighborhood.Score21();
                var eye=lens.transform.position+Vector3.up;
                for(int way=0;way<4;way++){
                    var ahead=Quaternion.Euler(0,way*90+20,0)*Vector3.forward;
                    HoldCamera(eye,eye+ahead*20,60);
                    yield return null;yield return null;
                    for(int again=0;again<8;again++){
                        town.Compare21(lens,s);
                        if(way==0&&again==0){s.nearNew.Clear();s.nearOld.Clear();}      // the first makes the poses that are kept
                    }
                }
                ReleaseCamera();
                Line(s.Good,$"trees {place.name}, 4 views: {s.Says}");
                double M(List<double> v)=>Neighborhood.Score21.Middle(v);
                Debug.Log(FormattableString.Invariant($"AMHERST burst21 time {place.name}, main thread ms: near trees {M(s.nearOld):F3} before, {M(s.nearNew):F3} now; far forest {M(s.farOld):F3} before, {M(s.farNew):F3} now; handing over {M(s.begin):F3}; jobs done after {M(s.nearJob):F3} and {M(s.farJob):F3}; {s.near/s.looks} near and {s.far/s.looks} far a view"));
                if(folkWalks!=null){
                    int wrong=folkWalks.Compare21(WorldData.Cell(at),out int walkable,out int edges,out double before,out double after);
                    // The cells around it too, counted together.
                    int allWrong=0,allEdges=0,allWalks=0,looked=0;
                    for(int k=0;k<9;k++){
                        if(k==4)continue;
                        int w=folkWalks.Compare21(WorldData.Cell(at)+new Vector2Int(k%3-1,k/3-1),out int n,out int e,out _,out _);
                        if(w<0)continue;
                        looked++;allWrong+=w;allEdges+=e;allWalks+=n;
                    }
                    Line(allWrong==0&&allEdges<=1+allWalks/2000,$"walk rasters around {place.name}: {looked} cells, {allWalks} squares to walk on, {allWrong} wrong, {allEdges} on a limit");
                    if(wrong==0&&walkable==0&&!walked.Contains(place.name))Debug.Log($"AMHERST burst21 walk raster {place.name}: nothing to walk on in this cell, not judged");
                    else if(wrong<0)Line(false,$"walk raster {place.name}: the cell is not there");
                    else Line(wrong==0&&edges<=1+walkable/2000&&walkable>0,FormattableString.Invariant($"walk raster {place.name}: {walkable} squares to walk on, {wrong} wrong, {edges} on a limit; {before:F1} ms before, {after:F1} ms when waited for"));
                }
                yield return Burst21Turns(place.name,240);
            }

            // The solid raster of the kerbside props, for the cell with the largest landmark near downtown, made by both ways.
            Place(data.Snap(new Vector2(-385,1660)),0);
            yield return Stream13Settle(400);
            if(kerbside!=null){
                for(int i=0;i<3600&&!kerbside.Idle(player);i++)yield return null;
                Vector2Int key=default;int most=0;
                foreach(var pair in kerbside.cells){
                    int n=0;if(pair.Value.done&&pair.Value.solid!=null)foreach(byte v in pair.Value.solid)n+=v;
                    if(n>most){most=n;key=pair.Key;}
                }
                var made=new byte[2][];
                for(int way=0;way<2&&most>0;way++){
                    Burst21.On=way==1;kerbside.Retire(key);kerbside.Attach(key);
                    for(int i=0;i<3600&&!(kerbside.cells.TryGetValue(key,out var c)&&c.done);i++)yield return null;
                    if(kerbside.cells.TryGetValue(key,out var again))made[way]=again.solid;
                }
                Burst21.On=true;
                int set=0,wrong=0;
                if(made[0]!=null&&made[1]!=null)for(int i=0;i<made[0].Length;i++){if(made[0][i]!=0)set++;if(made[0][i]!=made[1][i])wrong++;}
                Line(wrong==0&&set>0,$"solid raster of cell {key.x},{key.y}: {set} squares set, {wrong} differ");
            }

            // Driving, with blocks and trees coming and going.
            var road=RouteBetween(data.Snap(new Vector2(662,-1016)),new Vector2(-380,1560));
            Require(road!=null&&road.Count>1,"no road for burst21");
            Place(road[0],0);
            yield return Stream13Settle(240);
            var drive=new Neighborhood.Score21();int frame=0;
            float gone=0;
            for(int i=1;i<road.Count&&gone<700;i++){
                Vector2 a=road[i-1],b=road[i];float length=Vector2.Distance(a,b);
                for(float s=0;s<length&&gone<700;){
                    float step=22*Mathf.Min(Time.unscaledDeltaTime,.05f);s+=step;gone+=step;
                    player=Vector2.Lerp(a,b,s/length);if(length>.5f)heading=bodyAngle=WorldData.Heading(b-a);speed=22;gaze=pitch=0;
                    yield return null;
                    if(++frame%10==0){town.Compare21(lens,drive);}
                }
            }
            speed=0;
            Line(drive.Good&&drive.looks>20,FormattableString.Invariant($"trees on a drive of {gone:F0} m: {drive.Says}"));

            // Blocks that are read while none is in view, as after a jump with the camera in the air or in a tumbling crash: the
            // camera looks up from 600 m above them. First all blocks and no arrays yet, then every second block.
            Place(data.Snap(places[0].at),0);
            yield return Stream13Settle(300);
            foreach(bool all in new[]{true,false,false}){
                var eye=lens.transform.position+Vector3.up;var high=eye+Vector3.up*600;
                HoldCamera(high,high+new Vector3(1,20,1),60);
                yield return null;yield return null;
                town.Forget21(all);
                yield return null;yield return null;
                int seen=town.Seen21;
                HoldCamera(eye,eye+new Vector3(1,0,2),60);
                yield return null;yield return null;
                var after=new Neighborhood.Score21();town.Compare21(lens,after);
                ReleaseCamera();yield return null;yield return null;
                Line(seen==0&&after.Good,$"{(all?"all blocks":"every second block")} read while {seen} were in view, then looked at: {after.Says}");
            }

            // Jumps while cells are being made: nothing may break or be left over.
            Burst21.On=true;
            for(int i=0;i<18;i++){Place(data.Snap(places[i%places.Length].at),i);for(int k=0;k<1+i%4;k++)yield return null;}
            yield return Stream13Settle(300);
            var last=new Neighborhood.Score21();town.Compare21(lens,last);
            Line(last.Good,$"after 18 quick jumps: {last.Says}");
            Burst21.On=on;
            Debug.Log("AMHERST burst21 probe done, failed "+failed);
        }
        // The whole of Neighborhood.Draw on the main thread, 20 frames each way in turns, so that other programs disturb both alike.
        IEnumerator Burst21Turns(string name,int frames){
            var before=new List<double>();var now=new List<double>();
            bool was=Burst21.On;Load13.On=true;
            for(int i=0;i<frames*2;i++){
                bool on=i/20%2==1;Burst21.On=on;
                Load13.Clear();
                yield return null;
                if(i%20>1)(on?now:before).Add(Load13.Ms[Load13.Draw]);
            }
            Load13.On=false;Burst21.On=was;
            Debug.Log(FormattableString.Invariant($"AMHERST burst21 draw {name}: Neighborhood.Draw {Neighborhood.Score21.Middle(before):F3} ms before, {Neighborhood.Score21.Middle(now):F3} ms now (medians of {now.Count} frames each)"));
        }
    }
}
#endif
