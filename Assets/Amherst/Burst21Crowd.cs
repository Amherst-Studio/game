using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

// The walk raster of a cell (FolkWalks.Build: 288 x 288 squares of half a metre) as Burst jobs. The main thread hands over
// copies of the two maps, the road bands, the pavement triangles and the building outlines; the rows are filled on the
// other cores while the game goes on, over as many frames as it takes. Nothing waits for it, except where a cell is wanted at
// once (after a jump). The squares come out as in the old loops, which -noburst21 brings back.
namespace Amherst {
    struct Band21{public float2 a,b;public float radius;public int clear;}
    struct Slab21{public float ax,ay,bx,by,cx,cy,det,y0,y1,y2,ground;public int left,right,top,bottom;}
    struct Plot21{public float2 centre,half;public float cos,sin;public int first,count,left,right,top,bottom;}

    // One index is eight rows: the surveys, the road bands, and which squares have a real walk near them in their row.
    [BurstCompile] struct SurveyJob21:IJobFor{
        internal const int Side=FolkWalks.Side,Rows=8,Reach=16;
        [ReadOnly] public NativeArray<byte> field,land;
        [ReadOnly] public NativeArray<float> linear;
        [ReadOnly] public NativeArray<Band21> bands;
        [NativeDisableParallelForRestriction] public NativeArray<byte> kind,lift,close;
        public int surveyed,raster,bandCount,keep;
        public float2 origin;
        public void Execute(int part){
            int from=part*Rows,to=from+Rows;
            for(int y=from;y<to;y++)for(int x=0;x<Side;x++){
                int at=y*Side+x;byte k=FolkWalks.None;
                if(surveyed!=0){
                    int f=4*(290*(y+1)+x+1);
                    if(field[f+3]>=124||field[f+2]>=124)k=FolkWalks.Walk;
                }
                if(k==FolkWalks.None&&raster!=0&&Footpath(at*4))k=FolkWalks.Walk;
                kind[at]=k;lift[at]=0;close[at]=0;
            }
            for(int n=0;n<bandCount;n++){
                var c=bands[n];
                float2 lo=(math.min(c.a,c.b)-c.radius-origin)*2,hi=(math.max(c.a,c.b)+c.radius-origin)*2;
                int x0=math.max(0,(int)math.floor(lo.x)),x1=math.min(Side-1,(int)math.floor(hi.x));
                int y0=math.max(from,(int)math.floor(lo.y)),y1=math.min(to-1,(int)math.floor(hi.y));
                float2 ab=c.b-c.a;float len=math.max(.001f,math.lengthsq(ab));
                byte was=c.clear!=0?FolkWalks.Drive:FolkWalks.None,now=c.clear!=0?FolkWalks.None:FolkWalks.Drive;
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                    if(kind[y*Side+x]!=was)continue;
                    float2 p=origin+new float2(x+.5f,y+.5f)*.5f;
                    float t=math.clamp(math.dot(p-c.a,ab)/len,0f,1f);
                    if(math.lengthsq(p-c.a-ab*t)<c.radius*c.radius)kind[y*Side+x]=now;
                }
            }
            if(keep==0)return;
            for(int y=from;y<to;y++){
                int last=-Reach-1;
                for(int x=0;x<Side;x++){if(kind[y*Side+x]==FolkWalks.Walk)last=x;if(x-last<=Reach)close[y*Side+x]=1;}
                last=Side+Reach+1;
                for(int x=Side-1;x>=0;x--){if(kind[y*Side+x]==FolkWalks.Walk)last=x;if(last-x<=Reach)close[y*Side+x]=1;}
            }
        }
        // FolkWalks.Footpath
        bool Footpath(int i){
            float r=linear[land[i]],g=linear[land[i+1]],b=linear[land[i+2]];
            float a=(r-.61f)*(r-.61f)+(g-.462f)*(g-.462f)+(b-.266f)*(b-.266f);
            float d=(r-.395f)*(r-.395f)+(g-.318f)*(g-.318f)+(b-.201f)*(b-.201f);
            return a<.122f*.122f||d<.089f*.089f;
        }
    }
    // One index is eight columns: FolkWalks.KeepToWalks, second half. Handed out 72 columns at a time, so that two cores
    // seldom write into the same cache line.
    [BurstCompile] struct KeepJob21:IJobFor{
        [ReadOnly] public NativeArray<byte> close;
        [NativeDisableParallelForRestriction] public NativeArray<byte> kind;
        public void Execute(int part){
            const int Side=FolkWalks.Side,Reach=SurveyJob21.Reach;
            for(int x=part*SurveyJob21.Rows;x<(part+1)*SurveyJob21.Rows;x++){
                int last=-Reach-1;
                for(int y=0;y<Side;y++){int at=y*Side+x;if(close[at]!=0)last=y;if(y-last<=Reach&&kind[at]==FolkWalks.Drive)kind[at]=FolkWalks.None;}
                last=Side+Reach+1;
                for(int y=Side-1;y>=0;y--){int at=y*Side+x;if(close[at]!=0)last=y;if(last-y<=Reach&&kind[at]==FolkWalks.Drive)kind[at]=FolkWalks.None;}
            }
        }
    }
    // One index is eight rows: the raised pavement goes in, the buildings come out.
    [BurstCompile] struct SlabJob21:IJobFor{
        [ReadOnly] public NativeArray<Slab21> slabs;
        [ReadOnly] public NativeArray<Plot21> plots;
        [ReadOnly] public NativeArray<float2> rings;
        [NativeDisableParallelForRestriction] public NativeArray<byte> kind,lift;
        public int slabCount,plotCount;
        public float2 origin;
        public void Execute(int part){
            const int Side=FolkWalks.Side;
            int from=part*SurveyJob21.Rows,to=from+SurveyJob21.Rows-1;
            for(int n=0;n<slabCount;n++){
                var s=slabs[n];
                if(s.top>to||s.bottom<from)continue;
                for(int y=math.max(from,s.top),end=math.min(to,s.bottom);y<=end;y++)for(int x=s.left;x<=s.right;x++){
                    float dx=x+.5f-s.ax,dy=y+.5f-s.ay;
                    float u=(dx*(s.cy-s.ay)-dy*(s.cx-s.ax))/s.det,v=(dy*(s.bx-s.ax)-dx*(s.by-s.ay))/s.det;
                    if(u<-.02f||v<-.02f||u+v>1.02f)continue;
                    float up=s.y0+u*(s.y1-s.y0)+v*(s.y2-s.y0)-s.ground;
                    if(up>.7f||up<-.3f)continue;
                    int at=y*Side+x;
                    kind[at]=FolkWalks.Walk;
                    byte cm=(byte)math.clamp((int)math.round(up*100),0,70);
                    if(cm>lift[at])lift[at]=cm;
                }
            }
            for(int n=0;n<plotCount;n++){
                var h=plots[n];
                if(h.top>to||h.bottom<from)continue;
                for(int y=math.max(from,h.top),end=math.min(to,h.bottom);y<=end;y++)for(int x=h.left;x<=h.right;x++){
                    int at=y*Side+x;
                    if(kind[at]!=FolkWalks.None&&Holds(h,origin+new float2(x+.5f,y+.5f)*.5f))kind[at]=FolkWalks.None;
                }
            }
        }
        // WorldData.Footprint.Contains(p,.4f,true)
        bool Holds(in Plot21 h,float2 p){
            const float margin=.4f;
            float2 d=p-h.centre;
            if(math.abs(d.x*h.cos+d.y*h.sin)>h.half.x+margin||math.abs(d.y*h.cos-d.x*h.sin)>h.half.y+margin)return false;
            if(h.count==0)return true;
            bool inside=false;
            for(int i=0,j=h.count-1;i<h.count;j=i++){
                float2 a=rings[h.first+i],b=rings[h.first+j],edge=b-a;
                float len=math.lengthsq(edge),t=len>0?math.clamp(math.dot(p-a,edge)/len,0f,1f):0;
                if(math.lengthsq(p-a-t*edge)<margin*margin)return true;
                if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
            }
            return inside;
        }
    }

    internal sealed partial class FolkWalks{
        // One cell is made at a time, so one set of arrays serves them all.
        NativeArray<byte> field21,land21,kind21,lift21,close21;
        NativeArray<float> linear21;NativeArray<Band21> bands21;NativeArray<Slab21> slabs21;NativeArray<Plot21> plots21;NativeArray<float2> rings21;
        int bandCount21,slabCount21,plotCount21,ringCount21,slabsMade21;
        JobHandle walks21;
        const int Parts21=Side/SurveyJob21.Rows;

        static void Push21<T>(ref NativeArray<T> array,ref int count,T item) where T:unmanaged{
            if(count==array.Length){
                var more=new NativeArray<T>(count*2,Allocator.Persistent);
                NativeArray<T>.Copy(array,0,more,0,count);array.Dispose();array=more;
            }
            array[count++]=item;
        }
        void Ready21(){
            if(kind21.IsCreated)return;
            Burst21.Renew(ref field21,4*290*290);Burst21.Renew(ref land21,4*Side*Side);
            Burst21.Renew(ref kind21,Side*Side);Burst21.Renew(ref lift21,Side*Side);Burst21.Renew(ref close21,Side*Side);
            Burst21.Renew(ref linear21,256);linear21.CopyFrom(Folk17Linear);
            Burst21.Renew(ref bands21,256);Burst21.Renew(ref slabs21,2048);Burst21.Renew(ref plots21,256);Burst21.Renew(ref rings21,2048);
        }
        internal void Release21(){
            walks21.Complete();pending=null;job=null;
            Burst21.Free(ref field21);Burst21.Free(ref land21);Burst21.Free(ref kind21);Burst21.Free(ref lift21);Burst21.Free(ref close21);
            Burst21.Free(ref linear21);Burst21.Free(ref bands21);Burst21.Free(ref slabs21);Burst21.Free(ref plots21);Burst21.Free(ref rings21);
        }

        // In place of Surveys, Triangle and Buildings. The rules and their order are those of the old loops.
        System.Collections.IEnumerator Build21(Cell cell,Neighborhood town,WorldData data,WorldData.Tile tile,Vector2 origin){
            // A cell that was given up half way (its block went) may still be in work.
            while(!whole13&&!walks21.IsCompleted)yield return null;
            walks21.Complete();
            Ready21();
            bandCount21=slabCount21=plotCount21=ringCount21=slabsMade21=0;
            var field=tile.walkField;var land=tile.pixels;
            bool surveyed=field!=null&&field.Length>=4*290*290,raster=land!=null&&land.Length>=4*Side*Side;
            // Copies: the block may go, and its pages be lent to another, while the job runs.
            if(surveyed)NativeArray<byte>.Copy(field,0,field21,0,4*290*290);
            if(raster)NativeArray<byte>.Copy(land,0,land21,0,4*Side*Side);
            var district=game.DistrictOf(origin+Vector2.one*72);
            bool streets=!Valley.Off("streetlife"),shops=streets&&district==Valley.District.Commercial,keep=false;
            if((district==Valley.District.Campus||district==Valley.District.College||shops)&&tile.roadIds!=null){
                bool verge=!Valley.Has("-noFolkVerge");
                for(int pass=0;pass<(verge?2:1);pass++)foreach(int id in tile.roadIds){
                    var road=data.roads[id];
                    if(pass==0&&road.type>1)continue;
                    for(int s=1;s<road.points.Length;s++){
                        float half=verge?Half(road,s):0;
                        float radius=pass==1?Mathf.Max(half-.35f,half*.7f):verge?half+1.15f:road.type==0?2.2f:2.6f;
                        Push21(ref bands21,ref bandCount21,new Band21{a=road.points[s-1],b=road.points[s],radius=radius,clear=pass});
                    }
                }
                keep=verge&&streets;
            }
            walks21=new SurveyJob21{field=field21,land=land21,linear=linear21,bands=bands21,kind=kind21,lift=lift21,close=close21,
                surveyed=surveyed?1:0,raster=raster?1:0,bandCount=bandCount21,keep=keep?1:0,origin=origin}.ScheduleParallel(Parts21,1,default);
            if(keep)walks21=new KeepJob21{close=close21,kind=kind21}.ScheduleParallel(Parts21,Parts21/4,walks21);
            JobHandle.ScheduleBatchedJobs();
            // Meanwhile: which pavement triangles touch this cell, and how high the ground is there.
            var pond=PondWalks(cell.key);
            if(pond!=null)for(int k=0;k+2<pond.Count;k+=3){
                Slab21Add(origin,data,pond[k],pond[k+1],pond[k+2]);
                if((k&31)==0&&Spent13)yield return null;
            }
            var steps=Campus10.Walks(data,cell.key,campus10Steps);
            for(int k=0;k+2<steps.Count;k+=3){
                Slab21Add(origin,data,steps[k],steps[k+1],steps[k+2]);
                if((k&31)==0&&Spent13)yield return null;
            }
            for(int n=0;n<9;n++){
                var near=cell.key+new Vector2Int(n%3-1,n/3-1);
                var tris=town.WalkTriangles(near);
                for(int k=0;tris!=null&&k+2<tris.Count;k+=3){
                    Slab21Add(origin,data,tris[k],tris[k+1],tris[k+2]);
                    if((k&31)==0&&Spent13){yield return null;tris=town.WalkTriangles(near);}
                }
            }
            if(!shops)Plots21(cell,origin,town);
            Slabs21(origin);
            while(!whole13&&!walks21.IsCompleted)yield return null;
            walks21.Complete();
            if(shops){
                // The walk along the big shop fronts asks the town square by square: that stays here.
                kind21.CopyTo(cell.kind);
                var fronts=Storefronts(cell,origin,town);
                while(fronts.MoveNext())yield return null;
                kind21.CopyFrom(cell.kind);
                slabCount21=0;Plots21(cell,origin,town);
                Slabs21(origin);
                while(!whole13&&!walks21.IsCompleted)yield return null;
                walks21.Complete();
            }
            kind21.CopyTo(cell.kind);lift21.CopyTo(cell.lift);
        }
        // The arrays may have grown, so the job takes them as they are now. It follows the survey, which reads others.
        void Slabs21(Vector2 origin){
            slabsMade21=Mathf.Max(slabsMade21,slabCount21);
            walks21=new SlabJob21{slabs=slabs21,plots=plots21,rings=rings21,kind=kind21,lift=lift21,slabCount=slabCount21,plotCount=plotCount21,origin=origin}
                .ScheduleParallel(Parts21,1,walks21);
            JobHandle.ScheduleBatchedJobs();
        }
        void Slab21Add(Vector2 origin,WorldData data,Vector3 a,Vector3 b,Vector3 c){
            float ax=(a.x-origin.x)*2,ay=(-a.z-origin.y)*2,bx=(b.x-origin.x)*2,by=(-b.z-origin.y)*2,cx=(c.x-origin.x)*2,cy=(-c.z-origin.y)*2;
            float det=(bx-ax)*(cy-ay)-(by-ay)*(cx-ax);
            if(Mathf.Abs(det)<1e-5f)return;
            int x0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(ax,Mathf.Min(bx,cx)))),x1=Mathf.Min(Side-1,Mathf.FloorToInt(Mathf.Max(ax,Mathf.Max(bx,cx))));
            int y0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(ay,Mathf.Min(by,cy)))),y1=Mathf.Min(Side-1,Mathf.FloorToInt(Mathf.Max(ay,Mathf.Max(by,cy))));
            if(x1<x0||y1<y0)return;
            Push21(ref slabs21,ref slabCount21,new Slab21{ax=ax,ay=ay,bx=bx,by=by,cx=cx,cy=cy,det=det,y0=a.y,y1=b.y,y2=c.y,
                ground=data.Height(new Vector2((a.x+b.x+c.x)/3,-(a.z+b.z+c.z)/3)),left=x0,right=x1,top=y0,bottom=y1});
        }
        void Plots21(Cell cell,Vector2 origin,Neighborhood town){
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var houses=town.Houses(cell.key+new Vector2Int(i,j));
                if(houses==null)continue;
                for(int n=0;n<houses.Count;n++){
                    var h=houses[n];float reach=h.half.magnitude+.5f;
                    int x0=Mathf.Max(0,Mathf.FloorToInt((h.center.x-reach-origin.x)*2)),x1=Mathf.Min(Side-1,Mathf.FloorToInt((h.center.x+reach-origin.x)*2));
                    int y0=Mathf.Max(0,Mathf.FloorToInt((h.center.y-reach-origin.y)*2)),y1=Mathf.Min(Side-1,Mathf.FloorToInt((h.center.y+reach-origin.y)*2));
                    if(x1<x0||y1<y0)continue;
                    Push21(ref plots21,ref plotCount21,new Plot21{centre=h.center,half=h.half,cos=h.cos,sin=h.sin,first=ringCount21,count=h.poly.Length,left=x0,right=x1,top=y0,bottom=y1});
                    for(int k=0;k<h.poly.Length;k++)Push21(ref rings21,ref ringCount21,h.poly[k]);
                }
            }
        }
        // How near a square lies to any of the limits in SlabJob21, worked out in double precision: the rim of a pavement
        // triangle, the highest and lowest step, half a centimetre of its height, and .4 m from a building.
        double Limit21(int x,int y,Vector2 origin){
            double best=9;
            void Near(double off){best=System.Math.Min(best,System.Math.Abs(off));}
            for(int n=0;n<slabsMade21;n++){
                var s=slabs21[n];
                if(x<s.left||x>s.right||y<s.top||y>s.bottom)continue;
                double dx=x+.5-s.ax,dy=y+.5-s.ay,det=((double)s.bx-s.ax)*((double)s.cy-s.ay)-((double)s.by-s.ay)*((double)s.cx-s.ax);
                double u=(dx*((double)s.cy-s.ay)-dy*((double)s.cx-s.ax))/det,v=(dy*((double)s.bx-s.ax)-dx*((double)s.by-s.ay))/det;
                if(u< -.021||v< -.021||u+v>1.021)continue;
                double up=s.y0+u*((double)s.y1-s.y0)+v*((double)s.y2-s.y0)-s.ground,cm=up*100-.5;
                Near(u+.02);Near(v+.02);Near(u+v-1.02);Near(up-.7);Near(up+.3);
                if(up>0&&up<.7)Near((cm-System.Math.Round(cm))*.01);
            }
            double px=origin.x+(x+.5)*.5,py=origin.y+(y+.5)*.5;
            for(int n=0;n<plotCount21;n++){
                var h=plots21[n];
                if(x<h.left||x>h.right||y<h.top||y>h.bottom)continue;
                double ox=px-h.centre.x,oy=py-h.centre.y;
                Near(System.Math.Abs(ox*h.cos+oy*h.sin)-h.half.x-.4);Near(System.Math.Abs(oy*h.cos-ox*h.sin)-h.half.y-.4);
                for(int i=0,j=h.count-1;i<h.count;j=i++){
                    double ax=rings21[h.first+i].x,ay=rings21[h.first+i].y,ex=rings21[h.first+j].x-ax,ey=rings21[h.first+j].y-ay,len=ex*ex+ey*ey;
                    double t=len>0?System.Math.Min(1,System.Math.Max(0,((px-ax)*ex+(py-ay)*ey)/len)):0;
                    double qx=px-ax-t*ex,qy=py-ay-t*ey;Near(System.Math.Sqrt(qx*qx+qy*qy)-.4);
                }
            }
            return best;
        }
        // For the probe: the same cell by both ways. How many squares differ, and how many are walkable. -1: no such cell now.
        // 'edges' are squares that lie on a limit, where the last bit of a sum decides (Limit21); all others are wrong.
        internal int Compare21(Vector2Int key,out int walkable,out int edges,out double before,out double after){
            bool was=Burst21.On;walkable=edges=0;before=after=0;
            if(!game.TownView.Resident(key))return -1;
            var clock=new System.Diagnostics.Stopwatch();
            BuildNow(key);                                   // finishes what is in work
            Burst21.On=false;clock.Restart();BuildNow(key);before=clock.Elapsed.TotalMilliseconds;
            var old=Get(key);var kind=(byte[])old.kind.Clone();var lift=(byte[])old.lift.Clone();int spots=old.spots.Count;
            Burst21.On=true;clock.Restart();BuildNow(key);after=clock.Elapsed.TotalMilliseconds;
            Burst21.On=was;
            var made=Get(key);int wrong=Mathf.Abs(made.spots.Count-spots);
            int told=0;
            for(int i=0;i<kind.Length;i++){
                if(kind[i]!=None)walkable++;
                if(kind[i]==made.kind[i]&&lift[i]==made.lift[i])continue;
                double margin=Limit21(i%Side,i/Side,WorldData.Origin(key));
                bool edge=margin<2e-5;
                if(edge)edges++;else wrong++;
                if(told++<12)Debug.Log(System.FormattableString.Invariant($"AMHERST burst21 walk square {i%Side},{i/Side} of {key.x},{key.y}: kind {kind[i]} before, {made.kind[i]} now; lift {lift[i]} cm before, {made.lift[i]} now; {margin:E1} from a limit"));
            }
            return wrong;
        }
    }
}
