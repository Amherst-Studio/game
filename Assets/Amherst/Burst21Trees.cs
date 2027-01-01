using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

// The two tree loops of Neighborhood.Draw as Burst jobs on the other cores. The switch and the frame are in Burst21.cs.
//   near trees   GatherGrove: which records of the blocks in view are seen, and how small they are where the valley forest
//                takes over. What then happens to a tree (GroveOne) stays on the main thread: it makes and looks up objects.
//   far forest   DrawForest: pages and crowns in view, and their matrices, in the order the old loop gives them.
namespace Amherst {
    struct Trunk21{public float x,y,z,brush;public int bare,shrub;}          // what the job reads of a Tree
    struct Stretch21{public int first,count;}
    struct Hit21{public int tree;public float range,d,taper;}
    struct Crown21{public float x,y,z,cos,sin,height;}                       // a Matrix4x4 of the forest without its zeros
    struct Page21{public int slot;public bool whole;}

    // One index is one block in view.
    [BurstCompile] struct GroveJob21:IJobFor{
        [ReadOnly] public NativeArray<Trunk21> trunks;
        [ReadOnly] public NativeArray<Stretch21> blocks;
        [ReadOnly] public NativeArray<Plane> clip;
        [NativeDisableParallelForRestriction] public NativeArray<Hit21> hits;     // a block writes within its own stretch
        public NativeArray<int> found;
        public float3 eye;
        public float leaf,first,full;                        // gfx15Leaf, FirstWood, FullWood
        bool Inside(int at,Vector3 point){
            for(int i=0;i<6;i++)if(clip[at+i].GetDistanceToPoint(point)<0)return false;
            return true;
        }
        public void Execute(int b){
            var block=blocks[b];int n=block.first;
            for(int i=0;i<block.count;i++){
                var t=trunks[block.first+i];
                float dx=t.x-eye.x,dy=t.y-eye.y,dz=t.z-eye.z;
                float range=dx*dx+dz*dz,d=range+dy*dy;
                if(range>=full*full||t.brush>0&&d>=t.brush*t.brush)continue;
                if(!Inside(d>105f*105f?0:6,new Vector3(t.x,t.y,t.z)))continue;
                float taper=1;
                if(range>first*first&&t.brush==0){
                    float fade=Mathf.InverseLerp(first,full,math.sqrt(range));
                    taper=1-Mathf.SmoothStep(0,1,fade*fade);
                    if(taper<.025f)continue;
                }
                // Shrubs that have shrunk to nothing. Flora13Add asks again; the small margin leaves the edge to it.
                if(t.shrub!=0&&t.brush>0){
                    float to=math.sqrt(d*leaf);
                    if((t.bare!=0?95-to:t.brush-to)<-.001f)continue;
                }
                hits[n++]=new Hit21{tree=i,range=range,d=d,taper=taper};
            }
            found[b]=n-block.first;
        }
    }

    public sealed partial class Neighborhood{
        // ---- near trees
        // Beside a block's grove: what the job reads, and each tree's finished pose once it has been needed. After a block is
        // attached its grove only ever loses trees (a sapling driven over), so the count says whether this still fits. The
        // same rule stands at Block.grove; the probe checks it (Stale21).
        sealed class Grove21{
            internal Neighborhood owner;
            internal Trunk21[] trunk=new Trunk21[512];
            internal Matrix4x4[] pose=new Matrix4x4[512];
            internal float[] widest=new float[512];
            internal sbyte[] which=new sbyte[512];           // -1: the pose is not made yet
            internal int count=-1,first;
            internal void Read(List<Tree> grove){
                count=grove.Count;
                if(trunk.Length<count){
                    int n=(count+511)/512*512;
                    trunk=new Trunk21[n];pose=new Matrix4x4[n];widest=new float[n];which=new sbyte[n];
                }
                for(int i=0;i<count;i++){
                    which[i]=-1;trunk[i]=Of(grove[i]);
                }
            }
            internal static Trunk21 Of(in Tree t)=>new Trunk21{x=t.pose.m03,y=t.pose.m13,z=t.pose.m23,brush=t.brushRange,bare=t.model13==Bare13?1:0,shrub=t.model13>Trees13?1:0};
            internal bool Has(int n)=>which[n]>=0;
            internal void Keep(int n,int kind,in Matrix4x4 m,float wide){which[n]=(sbyte)kind;pose[n]=m;widest[n]=wide;}
            internal void Drop(){count=-1;owner.grove21Spare.Push(this);}
        }
        readonly Stack<Grove21> grove21Spare=new Stack<Grove21>(64);
        readonly List<Block> grove21Seen=new List<Block>(64);
        NativeArray<Trunk21> grove21Trunks;NativeArray<Hit21> grove21Hits;
        NativeArray<Stretch21> grove21Blocks;NativeArray<int> grove21Found;
        JobHandle grove21Job;bool grove21Out;                // out: scheduled and not taken in yet
        bool grove21Stale=true;                              // a grove was read that the native copy has not got yet

        void Grove21Begin(Vector3 eye){
            int all=0;
            grove21Seen.Clear();
            foreach(var entry in active){
                var block=entry.Value;var kept=block.grove21;
                if(kept==null){kept=block.grove21=grove21Spare.Count>0?grove21Spare.Pop():new Grove21{owner=this};}
                if(kept.count!=block.grove.Count){kept.Read(block.grove);grove21Stale=true;}
                all+=kept.count;
                if(GeometryUtility.TestPlanesAABB(planes,block.bounds))grove21Seen.Add(block);
            }
            if(grove21Seen.Count==0)return;                  // what was read waits, in grove21Stale, for a frame that shows a block
            if(grove21Stale||!grove21Trunks.IsCreated){
                if(!grove21Trunks.IsCreated||grove21Trunks.Length<all){
                    int n=Mathf.Max(4096,all+all/4);
                    Burst21.Renew(ref grove21Trunks,n);Burst21.Renew(ref grove21Hits,n);
                }
                int at=0;
                foreach(var block in active.Values){
                    var kept=block.grove21;kept.first=at;
                    NativeArray<Trunk21>.Copy(kept.trunk,0,grove21Trunks,at,kept.count);at+=kept.count;
                }
                grove21Stale=false;
            }
            if(!grove21Blocks.IsCreated||grove21Blocks.Length<grove21Seen.Count){
                int n=Mathf.Max(64,grove21Seen.Count*2);
                Burst21.Renew(ref grove21Blocks,n);Burst21.Renew(ref grove21Found,n);
            }
            for(int b=0;b<grove21Seen.Count;b++){
                var kept=grove21Seen[b].grove21;grove21Blocks[b]=new Stretch21{first=kept.first,count=kept.count};
            }
            grove21Job=new GroveJob21{trunks=grove21Trunks,blocks=grove21Blocks,clip=burst21Clip,hits=grove21Hits,found=grove21Found,
                eye=eye,leaf=gfx15Leaf,first=FirstWood,full=FullWood}.ScheduleParallel(grove21Seen.Count,2,default);
            grove21Out=true;
        }
        void Grove21Take(Vector3 eye){
            if(!grove21Out)return;
            grove21Out=false;grove21Job.Complete();
            Trees18Sweep(eye);
            for(int b=0;b<grove21Seen.Count;b++){
                var grove=grove21Seen[b].grove;var kept=grove21Seen[b].grove21;
                if(kept==null||kept.count!=grove.Count){GatherGrove(grove,eye);continue;}    // not seen to happen: a tree fell in between
                for(int h=kept.first,to=h+grove21Found[b];h<to;h++){
                    var hit=grove21Hits[h];var tree=grove[hit.tree];
                    var m=tree.pose;float taper=hit.taper;
                    if(taper!=1){m.m00*=taper;m.m02*=taper;m.m20*=taper;m.m22*=taper;m.m11*=taper;}
                    GroveOne(tree,m,hit.d,m.m03-eye.x,m.m23-eye.z,hit.range,kept,hit.tree);
                }
            }
        }

        // ---- far forest
        Forest forest21;
        readonly Stack<int> forest21Free=new Stack<int>();
        NativeArray<Crown21> forest21Crowns;
        NativeArray<int> forest21Kinds,forest21Starts;
        NativeArray<Page21> forest21Pages;
        NativeArray<Matrix4x4> forest21Poses;
        int forest21Count;
        JobHandle forest21Job;bool forest21Out;
        const int Page21Size=144;

        // Each immutable stand keeps its crowns and nine profile offsets across ridge swaps.
        void Forest21Read(){
            int n=Mathf.Max(1,forest.pages.Count);
            if(!forest21Pages.IsCreated||forest21Pages.Length<n){
                Burst21.Renew(ref forest21Pages,n);Burst21.Renew(ref forest21Kinds,n*9);
                Burst21.Renew(ref forest21Crowns,n*Page21Size,NativeArrayOptions.UninitializedMemory);
                forest21Free.Clear();for(int i=n-1;i>=0;i--)forest21Free.Push(i);
                foreach(var page in forest.pages.Values)if(page!=null)page.slot21=-1;
            }else foreach(var pair in forest21.pages){
                var old=pair.Value;
                if(old==null||old.slot21<0||forest.pages.TryGetValue(pair.Key,out var same)&&same==old)continue;
                forest21Free.Push(old.slot21);old.slot21=-1;
            }
            if(!forest21Starts.IsCreated)Burst21.Renew(ref forest21Starts,9);
            forest21=forest;
        }

        // Only upload a new stand when it first enters the view.
        void Forest21Upload(Stand page){
            int slot=forest21Free.Pop(),at=slot*Page21Size;
            for(int k=0;k<8;k++){
                forest21Kinds[slot*9+k]=at;
                var group=page.groups[k];
                if(group==null)continue;
                for(int i=0;i<group.Length;i++){
                    ref readonly var m=ref group[i];
                    forest21Crowns[at++]=new Crown21{x=m.m03,y=m.m13,z=m.m23,cos=m.m00,sin=m.m02,height=m.m11};
                }
            }
            forest21Kinds[slot*9+8]=at;
            page.slot21=slot;
        }

        void Forest21Begin(Vector3 eye){
            if(overhead41)return;
            if(forest21!=forest)Forest21Read();
            // Cull expanded branch boxes against the current frustum. The atlas handoff uses the
            // horizontal 144 m planting square, even when the camera is high above it.
            var footprint=new Bounds(Vector3.zero,new Vector3(144,0,144));
            int capacity=0;
            forest21Count=0;
            foreach(var page in forest.pages.Values){
                if(page==null||!GeometryUtility.TestPlanesAABB(planes,page.box))continue;
                var c=page.box.center;
                var delta=new Vector3(Mathf.Abs(c.x-eye.x),0,Mathf.Abs(c.z-eye.z));
                float near=footprint.SqrDistance(delta),far=(delta+footprint.extents).sqrMagnitude;
                if(near>=LastWood*LastWood*gfx15Far||far<FirstWood*FirstWood)continue;
                if(page.slot21<0)Forest21Upload(page);
                forest21Pages[forest21Count++]=new Page21{slot=page.slot21,whole=near>=FullWood*FullWood&&far<=ThinWood*ThinWood};
                capacity+=page.count;
            }
            if(forest21Count==0)return;
            // Only the populated prefix reaches SubmitTrees41. Keep headroom for turns.
            if(!forest21Poses.IsCreated||forest21Poses.Length<capacity)
                Burst21.Renew(ref forest21Poses,Mathf.Max(1024,capacity+capacity/8),NativeArrayOptions.UninitializedMemory);
            forest21Job=new ForestJob21{pages=forest21Pages,count=forest21Count,kinds=forest21Kinds,crowns=forest21Crowns,
                starts=forest21Starts,poses=forest21Poses,eye=new float2(eye.x,eye.z)}.Schedule();
            forest21Out=true;
        }

        // Emit in profile and page order. Each edge crown is faded once, directly into the draw buffer.
        [BurstCompile] struct ForestJob21:IJob{
            [ReadOnly] public NativeArray<Page21> pages;
            [ReadOnly] public NativeArray<int> kinds;
            [ReadOnly] public NativeArray<Crown21> crowns;
            [WriteOnly] public NativeArray<int> starts;
            [WriteOnly] public NativeArray<Matrix4x4> poses;
            public int count;
            public float2 eye;
            public void Execute(){
                int n=0;
                for(int k=0;k<8;k++){
                    starts[k]=n;
                    for(int p=0;p<count;p++){
                        var page=pages[p];
                        int at=page.slot*9+k;
                        for(int i=kinds[at],to=kinds[at+1];i<to;i++){
                            var c=crowns[i];
                            float s=1;
                            if(!page.whole){
                                float d=math.distance(eye,new float2(c.x,c.z));
                                float fade=d<FullWood?Mathf.InverseLerp(FirstWood,FullWood,d):Mathf.InverseLerp(LastWood,ThinWood,d);
                                s=Mathf.SmoothStep(0,1,fade);
                                if(s<.025f)continue;
                            }
                            poses[n++]=new Matrix4x4{m00=c.cos*s,m02=c.sin*s,m20=-c.sin*s,m22=c.cos*s,m11=c.height*s,
                                m03=c.x,m13=c.y,m23=c.z,m33=1};
                        }
                    }
                }
                starts[8]=n;
            }
        }
        // How many crowns were drawn last, by either way (AuditForest).
        int Forest21Drawn(){
            if(Burst21.On)return forest21Count>0&&forest21Starts.IsCreated?forest21Starts[8]:0;
            int n=0;foreach(var list in canopyDraw)n+=list.Count;return n;
        }

        void Trees21Release(){
            grove21Job.Complete();forest21Job.Complete();grove21Out=forest21Out=false;grove21Stale=true;
            Burst21.Free(ref grove21Trunks);Burst21.Free(ref grove21Hits);Burst21.Free(ref grove21Blocks);Burst21.Free(ref grove21Found);
            Burst21.Free(ref forest21Crowns);Burst21.Free(ref forest21Pages);Burst21.Free(ref forest21Kinds);
            Burst21.Free(ref forest21Starts);Burst21.Free(ref forest21Poses);
            forest21=null;forest21Count=0;
        }
    }
}
