using System.Collections.Generic;
using UnityEngine;

// The rally stages in the ground itself: the half-metre page, trunks and undergrowth, the bed of the Power stage, and
// the lane kept free of traffic and walkers during a run. All of it depends on data only, so co-op players see the same.
// What stands beside the track is in Rally21Dress.cs.
namespace Amherst
{
    // The ground page. Red, green, blue and alpha of a sample on a track:
    //   R  0..60  wheel lines (darker)          G  0..60  loose stones at the edges and between the lines
    //   B  signed distance into the gravel      A  232 gravel, 196 mud (both "owned")
    // R and G stay far below 128, so no reader takes them for asphalt or a walk. GroundPaving.cs cuts the lane out as
    // gravel paving and lays mud as bare earth; wheel lines and loose stones are felt, not drawn.
    internal static class Rally21Page
    {
        // A cell without a page gets an empty one, with only the stage stamped into it later.
        internal static byte[] Blank(Vector2Int cell,byte[] reuse){
            if(Rally21.In(cell)==null)return null;
            var page=reuse??new byte[Aprons.Bytes];
            System.Array.Clear(page,0,page.Length);
            return page;
        }
        [System.ThreadStatic] static float[] nearest;
        [System.ThreadStatic] static int[] owner;
        [System.ThreadStatic] static float[] carriage;
        // Signed distance of every sample into a carriageway, above zero on it.
        static float[] Carriage(WorldData.Road[] roads,int[] ids,Vector2 origin){
            const int side=Aprons.Side;
            var into=carriage??=new float[side*side];
            for(int k=0;k<into.Length;k++)into[k]=-9;
            foreach(int id in ids){
                var road=roads[id];
                for(int s=1;s<road.points.Length;s++){
                    Vector2 a=road.points[s-1]-origin,b=road.points[s]-origin,ab=b-a;
                    float h0=road.widths==null?WorldData.HalfRoad(road,s,0):.5f*road.widths[s-1];
                    float h1=road.widths==null?h0:.5f*road.widths[s];
                    float reach=Mathf.Max(h0,h1)+1;
                    int x0=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(a.x,b.x)-reach)*2)),x1=Mathf.Min(side-1,Mathf.CeilToInt((Mathf.Max(a.x,b.x)+reach)*2)+1);
                    int z0=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(a.y,b.y)-reach)*2)),z1=Mathf.Min(side-1,Mathf.CeilToInt((Mathf.Max(a.y,b.y)+reach)*2)+1);
                    float len=Mathf.Max(1e-6f,ab.sqrMagnitude);
                    for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){
                        var p=new Vector2((x-.5f)*.5f,(z-.5f)*.5f);
                        float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/len);
                        int k=z*side+x;
                        into[k]=Mathf.Max(into[k],Mathf.Lerp(h0,h1,t)-(p-(a+ab*t)).magnitude);
                    }
                }
            }
            return into;
        }
        // Tile worker, once the page and the streets of the square are read.
        internal static void Stamp(Vector2Int cell,byte[] page,WorldData.Road[] roads,int[] ids,Vector2 origin){
            var runs=Rally21.In(cell);
            if(runs==null)return;
            var road=Carriage(roads,ids,origin);
            const int side=Aprons.Side;
            var near=nearest??=new float[side*side];
            var at=owner??=new int[side*side];       // 1 + (stage<<16 | segment)
            for(int k=0;k<near.Length;k++){near[k]=1e9f;at[k]=0;}
            foreach(var run in runs){
                var stage=Rally21.Courses[run.stage];
                float reach=Mathf.Max(6,stage.half)+1;
                for(int i=run.first;i<run.last;i++){
                    Vector2 a=stage.line[i]-origin,b=stage.line[i+1]-origin,ab=b-a;
                    int x0=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(a.x,b.x)-reach)*2)),x1=Mathf.Min(side-1,Mathf.CeilToInt((Mathf.Max(a.x,b.x)+reach)*2)+1);
                    int z0=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(a.y,b.y)-reach)*2)),z1=Mathf.Min(side-1,Mathf.CeilToInt((Mathf.Max(a.y,b.y)+reach)*2)+1);
                    float len=Mathf.Max(1e-6f,ab.sqrMagnitude);
                    for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){
                        float px=(x-.5f)*.5f-a.x,pz=(z-.5f)*.5f-a.y;
                        float t=Mathf.Clamp01((px*ab.x+pz*ab.y)/len);
                        px-=ab.x*t;pz-=ab.y*t;
                        float d=px*px+pz*pz;
                        int k=z*side+x;
                        if(d<near[k]){near[k]=d;at[k]=1+(run.stage<<16|i);}
                    }
                }
            }
            for(int k=0;k<near.Length;k++){
                if(at[k]==0)continue;
                var stage=Rally21.Courses[(at[k]-1)>>16];
                float d=Mathf.Sqrt(near[k]),along=((at[k]-1)&65535)*Rally21.Step+1;
                ref readonly var section=ref stage.Section(along);
                if(section.soil==Rally21Soil.None)continue;
                float wide=section.drive?Mathf.Max(6,stage.half):stage.half;
                if(d>wide+1)continue;
                // Existing roads stay as they are; only an unpaved drive loses the asphalt drawn on it.
                if(!section.drive&&road[k]>-.15f)continue;
                int p=4*k;
                bool owned=page[p+3]>=128;
                byte gravel=(byte)Mathf.Clamp(128+(wide-d)*60,0,255);
                if(!owned){page[p]=page[p+1]=0;page[p+2]=gravel;}
                else page[p+2]=(byte)Mathf.Max(page[p+2],gravel);
                if(d<=wide){
                    // Two wheel lines 1.5 m apart; loose stones outside them and a low ridge between.
                    float rut=Mathf.Clamp01((.5f-Mathf.Abs(d-.78f))*3);
                    float loose=Mathf.Max(Mathf.SmoothStep(0,1,Mathf.InverseLerp(stage.half-1.1f,stage.half-.2f,d)),
                        .45f*Mathf.Clamp01(1-d*3));
                    page[p]=(byte)(60*rut);page[p+1]=(byte)(60*loose);
                }
                float mud=0;
                for(int n=-1;n<=1;n++)if(stage.Section(along+n*3).soil==Rally21Soil.Mud)mud+=1f/3;
                page[p+3]=(byte)Mathf.RoundToInt(232-36*mud);
            }
        }
    }

    public sealed partial class WorldData
    {
        Dictionary<int,float> rally21Lift;           // by grid vertex: metres added to the bed of a stage
        float Height21(int i,int j)=>rally21Lift!=null&&rally21Lift.TryGetValue(j*16384+i,out float d)?d:0;

        // Once, after survey and grading are loaded: the beds are cut and filled until they can be driven.
        void Build21(){
            var made=new Dictionary<int,float>();
            foreach(var stage in Rally21.Courses)Bed21(stage,made);
            rally21Lift=made.Count>0?made:null;
        }
        void Bed21(Rally21Stage stage,Dictionary<int,float> made){
            var line=stage.line;int n=line.Length;
            var h=new float[n];
            float Ground(Vector2 q){
                float x=(q.x+10800)/3f,z=(q.y+9300)/3f;
                int a=(int)x,b=(int)z;float u=x-a,v=z-b;
                return u+v<=1?Surveyed(a+1,b)*u+Surveyed(a,b+1)*v+Surveyed(a,b)*(1-u-v)
                    :Surveyed(a,b+1)*(1-u)+Surveyed(a+1,b)*(1-v)+Surveyed(a+1,b+1)*(u+v-1);
            }
            for(int i=0;i<n;i++)h[i]=Ground(line[i]);
            float[] smooth=h;
            const int r=8;                           // 16 m each way, twice
            for(int pass=0;pass<2;pass++){
                var next=new float[n];
                for(int i=0;i<n;i++){
                    float sum=0;
                    for(int k=-r;k<=r;k++)sum+=smooth[Mathf.Clamp(i+k,0,n-1)];
                    next[i]=sum/(2*r+1);
                }
                smooth=next;
            }
            // Only where the ground is steeper than 23 % over 10 m, and 50 m round it: the crests elsewhere stay.
            var weight=new float[n];
            for(int i=0;i+5<n;i++){
                float steep=Mathf.Clamp01((Mathf.Abs(h[i+5]-h[i])/(5*Rally21.Step)-.23f)/.05f);
                if(steep<=0)continue;
                for(int k=-25;k<=25;k++){
                    int j=i+k;
                    if(j>=0&&j<n)weight[j]=Mathf.Max(weight[j],steep*Mathf.Clamp01((25-Mathf.Abs(k))/12f));
                }
            }
            // Along a hillside the bed is cut level: more than 10 % across tips a tall car into the ravine, and throws
            // every car off a corner into the same tree. Not where another lane runs 3 m beside South.
            var bank=new float[n];
            for(int i=0;i<n;i++){
                float along=i*Rally21.Step,across=Mathf.Abs(Ground(stage.Beside(along,stage.half))-Ground(stage.Beside(along,-stage.half)))/(2*stage.half);
                float level=Mathf.Clamp01((across-.1f)/.08f);
                if(level<=0||stage.key=="south"&&along>680&&along<740)continue;
                for(int k=-10;k<=10;k++){
                    int j=i+k;
                    if(j>=0&&j<n)bank[j]=Mathf.Max(bank[j],level*Mathf.Clamp01((11-Mathf.Abs(k))/8f));
                }
            }
            var best=new Dictionary<int,Vector2>();  // vertex: distance, lift
            float full=stage.half+2,edge=stage.half+9;
            for(int p=0;p<n;p++){
                float lift=Mathf.Clamp((smooth[p]-h[p])*weight[p],-1.7f,1.7f);
                Vector2 q=line[p];
                int i0=Mathf.FloorToInt((q.x-edge+10800)/3),i1=Mathf.CeilToInt((q.x+edge+10800)/3);
                int j0=Mathf.FloorToInt((q.y-edge+9300)/3),j1=Mathf.CeilToInt((q.y+edge+9300)/3);
                for(int i=i0;i<=i1;i++)for(int j=j0;j<=j1;j++){
                    float d=Vector2.Distance(q,new Vector2(i*3-10800,j*3-9300));
                    int key=j*16384+i;
                    if(d>=edge||best.TryGetValue(key,out var old)&&d>=old.x)continue;
                    best[key]=new Vector2(d,Mathf.Lerp(lift,Mathf.Clamp(h[p]+lift-Surveyed(i,j),-3,3),bank[p]*.9f));
                }
            }
            foreach(var entry in best){
                float d=entry.Value.y*Mathf.SmoothStep(1,0,Mathf.InverseLerp(full,edge,entry.Value.x));
                if(Mathf.Abs(d)>.02f)made[entry.Key]=d;
            }
        }
    }

    public sealed partial class Neighborhood
    {
        // The track as it is drawn: At(), but not where the stage crosses a road that keeps its asphalt. Wheels and feet
        // ask this one, so that a tyre never finds gravel on tarmac. Two array reads more than At().
        internal bool Rally21Drawn(Vector2 map,out Rally21Ground g){
            if(!Rally21.At(map,out g))return false;
            if(Rally21.Courses[g.stage].Section(g.along).drive||!active.TryGetValue(WorldData.Cell(map),out var block))return true;
            var page=block.tile?.ground;
            return page==null||Groundwork.Owns(page,map-WorldData.Origin(block.tile.cell),out int k)&&page[k+2]>=128;
        }
        // No trunk, shrub or footprint stays on a track, or where something of the club stands.
        bool Rally21Root(Vector2 p){
            if(!Rally21.On)return false;
            if(Rally21.Near(p,Rally21.Margin,out var g)&&g.soil!=Rally21Soil.None&&Mathf.Abs(g.across)<=Rally21.Wide(in g)+Rally21.Clear)return true;
            foreach(var c in Circuit23.Clear)
                if((p.x-c.x)*(p.x-c.x)+(p.y-c.y)*(p.y-c.y)<c.z*c.z)return true;
            foreach(var c in Rally21Props.For(Data).clear)
                if((p.x-c.x)*(p.x-c.x)+(p.y-c.y)*(p.y-c.y)<c.z*c.z)return true;
            return false;
        }
        // Main thread, as a block is attached, before its collision bounds are taken.
        void Rally21Attach(Block block,Vector2 origin){
            if(!Rally21.On)return;
            var cell=block.tile.cell;
            // The two cars of people who came to watch the circuit, at its entrance.
            for(int k=0;k<Circuit23.Parked.Length;k++){
                var p=Circuit23.Parked[k];
                if(WorldData.Cell(p)!=cell||Street13Gone(p))continue;
                float a=WorldData.Heading(Circuit23.GateIn);
                block.tile.houses.Add(new WorldData.Footprint{low=true,rally=true,center=p,half=new Vector2(1,2.43f),cos=Mathf.Cos(a),sin=Mathf.Sin(a),poly=System.Array.Empty<Vector2>()});
                block.fixedCars??=new List<(int,Matrix4x4,int)>(4);
                block.fixedCars.Add((k==0?Cars18.Wagon:Cars18.Sedan,Matrix4x4.TRS(Data.World(p,.012f),Data.Orientation(p,a),Vector3.one),k==0?3:8));
            }
            if(Rally21.In(cell)==null)return;
            // Saplings and shrubs go like the trunks; trees beside the lane are not moved.
            for(int i=block.grove.Count-1;i>=0;i--){
                var m=block.grove[i].pose;
                if(Rally21Root(new Vector2(m.m03,-m.m23)))block.grove.RemoveAt(i);
            }
            var props=Rally21Props.For(Data);
            foreach(var solid in props.solids)if(WorldData.Cell(solid.center)==cell&&!Street13Gone(solid.center))block.tile.houses.Add(solid);
            foreach(var car in props.cars){
                if(WorldData.Cell(car.map)!=cell||Street13Gone(car.map))continue;
                block.fixedCars??=new List<(int,Matrix4x4,int)>(4);
                block.fixedCars.Add((car.type,car.pose,car.paint));
            }
        }
    }

    public sealed partial class Homecoming
    {
        // True on the lane of the stage being driven, or within margin metres of it.
        bool Rally21Closed(Vector2 map,float margin)=>Rally21.Running>=0&&Rally21.Near(map,margin,out var g)&&g.stage==Rally21.Running;
        // A walker may leave a closed lane but not step on to it.
        bool Rally21Bars(Vector2 from,Vector2 to)=>Rally21Closed(to,1.5f)&&!Rally21Closed(from,1.5f);
        // Traffic waits before the lane, as it does for people on a crossing. A car already on it drives off.
        void Rally21Yield(Vector2 lane,int at,ref float following,ref bool wait){
            if(Rally21.Running<0||Rally21Closed(lane,3))return;
            for(int k=1;k<PathSteps;k++){
                if(!Rally21Closed(pathPoint[at+k],3))continue;
                float gap=k*PathStep;
                following=Mathf.Min(following,Mathf.Sqrt(6*Mathf.Max(0,gap-4.6f)));
                if(gap<8)wait=true;
                return;
            }
        }
        // At the start of a run: walkers who already stand on the lane and are far or out of sight are taken off it.
        void Rally21Sweep(){
            if(folks==null)return;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(f==null||!f.alive||!Rally21Closed(f.map,1.5f))continue;
                if((f.map-player).sqrMagnitude>40*40||!Valley.Visible(data.World(f.map,1),1.5f))FolkRemove(i);
            }
        }
    }
}
