using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

// The two tree loops of Neighborhood.Draw as Burst jobs on the other cores. The switch and the frame are in Burst21.cs.
//   near trees   GatherGrove: which records of the blocks in view are seen, and how small they are where the valley forest
//                takes over. What then happens to a tree (GroveOne) stays on the main thread: it makes and looks up objects.
//   far forest   DrawForest: pages and crowns in view, and their matrices, in the order the old loop gives them.
namespace Amherst {
    struct Trunk21{public float x,y,z,brush;public int bare,shrub;}          // what the job reads of a Tree
    struct Stretch21{public int first,count;}
    struct Hit21{public int tree;public float range,d,taper;}
    struct Crown21{public float x,y,z,cos,sin,height;}                       // a Matrix4x4 of the forest without its zeros
    struct Page21{public float3 centre,extents;public int first;}

    static class Cull21{
        // Mathf.SmoothStep(0,1,t)
        internal static float Smooth(float t){t=math.clamp(t,0f,1f);return -2f*t*t*t+3f*t*t;}
        // Neighborhood.Inside, for six planes from 'at' on.
        internal static bool Inside(NativeArray<float4> clip,int at,float x,float y,float z){
            for(int i=0;i<6;i++){
                float4 p=clip[at+i];
                if(p.x*x+p.y*y+p.z*z+p.w<0)return false;
            }
            return true;
        }
        // GeometryUtility.TestPlanesAABB
        internal static bool Box(NativeArray<float4> clip,int at,float3 centre,float3 extents){
            for(int i=0;i<6;i++){
                float4 p=clip[at+i];
                if(math.dot(p.xyz,centre)+p.w+math.dot(math.abs(p.xyz),extents)<0)return false;
            }
            return true;
        }
    }

    // One index is one block in view.
    [BurstCompile] struct GroveJob21:IJobFor{
        [ReadOnly] public NativeArray<Trunk21> trunks;
        [ReadOnly] public NativeArray<Stretch21> blocks;
        [ReadOnly] public NativeArray<float4> clip;          // from 0 the planes for crowns in view, from 6 those for shadow casters, from 12 the camera's own
        [NativeDisableParallelForRestriction] public NativeArray<Hit21> hits;     // a block writes within its own stretch
        public NativeArray<int> found;
        public float3 eye;
        public float leaf,first,full;                        // gfx15Leaf, FirstWood, FullWood
        public void Execute(int b){
            var block=blocks[b];int n=block.first;
            for(int i=0;i<block.count;i++){
                var t=trunks[block.first+i];
                float dx=t.x-eye.x,dy=t.y-eye.y,dz=t.z-eye.z;
                float range=dx*dx+dz*dz,d=range+dy*dy;
                if(range>=full*full||t.brush>0&&d>=t.brush*t.brush)continue;
                if(!Cull21.Inside(clip,d>105f*105f?0:6,t.x,t.y,t.z))continue;
                float taper=1;
                if(range>first*first&&t.brush==0){
                    float fade=(math.sqrt(range)-first)/(full-first);
                    taper=1-Cull21.Smooth(fade*fade);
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

    // One index is one page of 144 m.
    [BurstCompile] struct ForestSeen21:IJobFor{
        [ReadOnly] public NativeArray<Page21> pages;
        [ReadOnly] public NativeArray<int> kinds;            // nine a page: where each kind starts, and the end
        [ReadOnly] public NativeArray<Crown21> crowns;
        [ReadOnly] public NativeArray<float4> clip;
        [NativeDisableParallelForRestriction] public NativeArray<int> counts;     // eight a page
        public NativeArray<byte> way;                        // 0 not seen, 1 whole, 2 tree by tree
        public ForestReach21 reach;
        public void Execute(int p){
            var page=pages[p];int at=p*8;byte how=0;
            if(Cull21.Box(clip,12,page.centre,page.extents)){
                float x=math.abs(page.centre.x-reach.eye.x),z=math.abs(page.centre.z-reach.eye.z);
                float tx=math.max(0,x-72),tz=math.max(0,z-72);
                float near=tx*tx+tz*tz,far=(x+72)*(x+72)+(z+72)*(z+72);
                if(!(near>=reach.last*reach.last*reach.share||far<reach.first*reach.first))
                    how=near>=reach.full*reach.full&&far<=reach.thin*reach.thin?(byte)1:(byte)2;
            }
            way[p]=how;
            for(int k=0;k<8;k++){
                int from=page.first+kinds[p*9+k],to=page.first+kinds[p*9+k+1],n=0;
                if(how==1)n=to-from;
                else if(how==2)for(int i=from;i<to;i++)if(reach.Taper(crowns[i])>=.025f)n++;
                counts[at+k]=n;
            }
        }
    }
    struct ForestReach21{
        public float3 eye;
        public float first,full,thin,last,share;
        // How large a crown is drawn: 1 full, below .025 not at all.
        public float Taper(in Crown21 c){
            float dx=c.x-eye.x,dz=c.z-eye.z,d=dx*dx+dz*dz;
            if(d<first*first||d>=last*last)return 0;
            if(d>=full*full&&d<=thin*thin)return 1;
            float fade=d<full*full?(math.sqrt(d)-first)/(full-first):(last-math.sqrt(d))/(last-thin);
            return Cull21.Smooth(fade);
        }
    }
    // Gives each page its place in the one long list, kind after kind.
    [BurstCompile] struct ForestPlace21:IJob{
        [ReadOnly] public NativeArray<int> counts;
        [WriteOnly] public NativeArray<int> places;
        public NativeArray<int> starts;                      // nine: where each kind starts, and the end
        public int pages;
        public void Execute(){
            int n=0;
            for(int k=0;k<8;k++){
                starts[k]=n;
                for(int p=0;p<pages;p++){places[p*8+k]=n;n+=counts[p*8+k];}
            }
            starts[8]=n;
        }
    }
    [BurstCompile] struct ForestFill21:IJobFor{
        [ReadOnly] public NativeArray<Page21> pages;
        [ReadOnly] public NativeArray<int> kinds,places;
        [ReadOnly] public NativeArray<Crown21> crowns;
        [ReadOnly] public NativeArray<byte> way;
        [NativeDisableParallelForRestriction,WriteOnly] public NativeArray<Matrix4x4> poses;
        public ForestReach21 reach;
        public void Execute(int p){
            if(way[p]==0)return;
            bool whole=way[p]==1;int first=pages[p].first;
            for(int k=0;k<8;k++){
                int n=places[p*8+k];
                for(int i=first+kinds[p*9+k],to=first+kinds[p*9+k+1];i<to;i++){
                    var c=crowns[i];
                    float s=whole?1:reach.Taper(c);
                    if(s<.025f)continue;
                    var m=default(Matrix4x4);
                    m.m00=c.cos*s;m.m02=c.sin*s;m.m20=-c.sin*s;m.m22=c.cos*s;m.m11=c.height*s;
                    m.m03=c.x;m.m13=c.y;m.m23=c.z;m.m33=1;
                    poses[n++]=m;
                }
            }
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
        Forest forest21;                                     // the one the arrays below were filled from
        readonly Stack<int> forest21Free=new Stack<int>();
        NativeArray<Crown21> forest21Crowns;                 // 144 places a page: a page keeps its places while it lives
        NativeArray<Page21> forest21Pages;NativeArray<int> forest21Kinds,forest21Counts,forest21Places,forest21Starts;
        NativeArray<byte> forest21Way;NativeArray<Matrix4x4> forest21Poses;
        int forest21Count;
        JobHandle forest21Job;bool forest21Out;
        const int Page21Size=144;

        // The ridge worker has put a new forest in place: about 30 of its 709 pages are new.
        void Forest21Read(){
            var next=forest;
            if(forest21!=null)foreach(var pair in forest21.pages){
                var old=pair.Value;
                if(old==null||old.slot21<0||next.pages.TryGetValue(pair.Key,out var same)&&same==old)continue;
                forest21Free.Push(old.slot21);old.slot21=-1;
            }
            forest21=next;forest21Count=0;
            int n=Mathf.Max(1,next.pages.Count);
            if(!forest21Pages.IsCreated||forest21Pages.Length<n){
                Burst21.Renew(ref forest21Pages,n);Burst21.Renew(ref forest21Kinds,n*9);Burst21.Renew(ref forest21Counts,n*8);
                Burst21.Renew(ref forest21Places,n*8);Burst21.Renew(ref forest21Way,n);
            }
            if(!forest21Starts.IsCreated)Burst21.Renew(ref forest21Starts,9);
            // Every page there is may need a place: when there are too few all are given out again.
            if(!forest21Crowns.IsCreated||forest21Crowns.Length<n*Page21Size){
                Burst21.Renew(ref forest21Crowns,n*Page21Size);
                forest21Free.Clear();for(int i=n-1;i>=0;i--)forest21Free.Push(i);
                foreach(var page in next.pages.Values)if(page!=null)page.slot21=-1;
            }
            if(!forest21Poses.IsCreated||forest21Poses.Length<next.count)Burst21.Renew(ref forest21Poses,Mathf.Max(1024,next.count+next.count/8));
            foreach(var page in next.pages.Values){
                if(page==null)continue;
                int p=forest21Count++,at=0;bool fresh=page.slot21<0;
                if(fresh)page.slot21=forest21Free.Pop();
                int first=page.slot21*Page21Size;
                for(int k=0;k<8;k++){
                    forest21Kinds[p*9+k]=at;
                    var group=page.groups[k];
                    if(group==null)continue;
                    if(fresh)for(int i=0;i<group.Length;i++){
                        ref readonly var m=ref group[i];
                        forest21Crowns[first+at+i]=new Crown21{x=m.m03,y=m.m13,z=m.m23,cos=m.m00,sin=m.m02,height=m.m11};
                    }
                    at+=group.Length;
                }
                forest21Kinds[p*9+8]=at;
                forest21Pages[p]=new Page21{centre=page.box.center,extents=page.box.extents,first=first};
            }
        }
        void Forest21Begin(Vector3 eye){
            if(forest21!=forest)Forest21Read();
            if(forest21Count==0)return;
            var reach=new ForestReach21{eye=eye,first=FirstWood,full=FullWood,thin=ThinWood,last=LastWood,share=gfx15Far};
            var seen=new ForestSeen21{pages=forest21Pages,kinds=forest21Kinds,crowns=forest21Crowns,clip=burst21Clip,counts=forest21Counts,way=forest21Way,reach=reach}
                .ScheduleParallel(forest21Count,32,default);
            var place=new ForestPlace21{counts=forest21Counts,places=forest21Places,starts=forest21Starts,pages=forest21Count}.Schedule(seen);
            forest21Job=new ForestFill21{pages=forest21Pages,kinds=forest21Kinds,places=forest21Places,crowns=forest21Crowns,way=forest21Way,poses=forest21Poses,reach=reach}
                .ScheduleParallel(forest21Count,16,place);
            forest21Out=true;
        }
        void Forest21Take(){
            if(!forest21Out)return;
            forest21Out=false;forest21Job.Complete();
            var draw=new RenderParams(ridgeLeaves){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false};
            for(int i=0;i<8;i++)
                for(int k=forest21Starts[i],to=forest21Starts[i+1];k<to;k+=buffer.Length)
                    Graphics.RenderMeshInstanced(draw,profiles[i],0,forest21Poses,Mathf.Min(buffer.Length,to-k),k);
        }
        // How many crowns were drawn last, by either way (AuditForest).
        int Forest21Drawn(){
            if(Burst21.On)return forest21Count>0&&forest21Starts.IsCreated?forest21Starts[8]:0;
            int n=0;foreach(var list in canopyDraw)n+=list.Count;return n;
        }

        void Trees21Release(){
            grove21Job.Complete();forest21Job.Complete();grove21Out=forest21Out=false;grove21Stale=true;
            Burst21.Free(ref grove21Trunks);Burst21.Free(ref grove21Hits);Burst21.Free(ref grove21Blocks);Burst21.Free(ref grove21Found);
            Burst21.Free(ref forest21Crowns);Burst21.Free(ref forest21Pages);Burst21.Free(ref forest21Kinds);Burst21.Free(ref forest21Counts);
            Burst21.Free(ref forest21Places);Burst21.Free(ref forest21Starts);Burst21.Free(ref forest21Way);Burst21.Free(ref forest21Poses);
            forest21=null;forest21Count=0;
        }
    }
}
