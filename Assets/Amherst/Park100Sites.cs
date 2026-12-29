using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // Gather the same plaza, campus and floor triangles as a grass patch.
        internal void Park100Gather(Vector2 p,float reach){
            var pad=Vector2.one*reach;
            GatherSolid(WorldData.Cell(p),p-pad,p+pad);
            GatherTrunks(p);
        }

        internal bool Park100Surface(Vector2 p){
            var tile=Tile(p);
            return tile!=null&&Paving(p)<=0&&!HandPaved(p,0)&&!FolkWalks.Footpath(tile.At(p))&&
                !Groundwork.Paved(tile.ground,p-WorldData.Origin(tile.cell),.15f);
        }

        internal bool Park100Lawn(Vector2 p){
            var key=WorldData.Cell(p);
            return active.TryGetValue(key,out var block)&&Park100Surface(p)&&Grass9Clear(block,key,p,true,.15f);
        }

        internal int Park100Trees(Vector2Int key,Vector2[] roots,int count,Vector2 center,Vector2 half){
            if(!active.TryGetValue(key,out var block)||block.grove==null)return count;
            foreach(var tree in block.grove){
                if(tree.brushRange>0||(uint)tree.species>=18||Canopy.Heights[tree.species]*tree.pose.m11<5)continue;
                var p=new Vector2(tree.pose.m03,-tree.pose.m23);
                var d=p-center;
                if(Mathf.Abs(d.x)>half.x||Mathf.Abs(d.y)>half.y)continue;
                roots[count++]=p;
                if(count==roots.Length)break;
            }
            return count;
        }

        // A long throw reaches beyond the grass patch's trunk search at either end.
        internal bool Park100Corridor(Vector2 a,Vector2 b){
            var line=b-a;
            var first=WorldData.Cell(Vector2.Min(a,b)-Vector2.one*10);
            var last=WorldData.Cell(Vector2.Max(a,b)+Vector2.one*10);
            for(int x=first.x;x<=last.x;x++)for(int y=first.y;y<=last.y;y++){
                if(!active.TryGetValue(new Vector2Int(x,y),out var block)||block.grove==null)return false;
                foreach(var t in block.grove){
                    if(t.brushRange>0||(uint)t.species>=18)continue;
                    var m=t.pose;
                    var off=new Vector2(m.m03,-m.m23)-a;
                    float width=new Vector2(m.m00,m.m20).magnitude;
                    // The disc stays below 2 m, under the crowns of street trees. Conifers branch from the ground.
                    float r=1.5f+(t.species>=15?Mathf.Min(8.5f,width*3.9f):0);
                    if((off-line*Mathf.Clamp01(Vector2.Dot(off,line)/line.sqrMagnitude)).sqrMagnitude<r*r)return false;
                }
            }
            return true;
        }

        // Hold a candidate's gathered triangles across frames without borrowing another patch's lists.
        readonly Scratch21[] park100Scratch={new(),new(),new()};
        internal void Park100Swap(int site){
            var saved=Near21;
            scratch21=park100Scratch[site];
            park100Scratch[site]=saved;
        }
    }

    public sealed partial class Homecoming
    {
        static Vector2 Park100Center(int site)=>site==0?new Vector2(-365,1656):
            site==1?new Vector2(-998,164):new Vector2(-213,2112);

        // Reserve the two protest loops, their officers, chess and wrestling.
        static bool Park100Reserved(Vector2 p,float r)=>
            (p-new Vector2(-355,1648)).sqrMagnitude<(13+r)*(13+r)||
            (p-new Vector2(-362,1712)).sqrMagnitude<(13+r)*(13+r)||
            (p-new Vector2(-365,1668)).sqrMagnitude<(7+r)*(7+r);

        // Try long lanes first, before a single reader can divide the lawn.
        static readonly int[] park100Order={0,2,5,7,10,13,3,4};
        sealed class Park100Survey {
            internal readonly Vector2[] roots=new Vector2[256];
            internal readonly Vector2[] points;
            internal readonly Vector2 center,half;
            internal readonly int[] cursor=new int[8];
            internal int trees,group,done,stage,places;
            internal bool ready;
            internal Park100Survey(int site){
                center=Park100Center(site);
                half=site==0?new Vector2(21,39):new Vector2(44,44);
                int nx=site==0?15:21,ny=site==0?27:21;
                points=new Vector2[nx*ny];
                // A coprime stride visits every grid point once, starting on the open green.
                for(int i=0;i<points.Length;i++){
                    int k=(i*137+points.Length/2)%points.Length;
                    points[i]=center+new Vector2((2f*(k%nx)/(nx-1)-1)*half.x,(2f*(k/nx)/(ny-1)-1)*half.y);
                }
            }
        }
        readonly Park100Survey[] park100Survey={new(0),new(1),new(2)};
        // Places found by "-park100Probe -park100Places" on this map: x, y and heading of every seat.
        // Run it again and paste the result when the lawns, paths or trees change. The search itself only runs there.
        static readonly float[][] park100Table={
            // Guitar and students (seats 3, 5, 6) are set by hand on the open west side.
            new[]{
                -374f,1670f,0f, -374f,1660f,3.141f, -380f,1665f,0f, -380f,1645f,0.6f,
                -368f,1635f,2.203f, -383f,1637.9f,0f, -383f,1636.1f,3.142f, -379.19f,1670.35f,-2.247f,
                -379.84f,1672.03f,-0.153f, -380.97f,1670.62f,1.942f, -343.27f,1629.74f,-0.783f, -345.01f,1629.27f,1.312f,
                -343.73f,1628f,-2.877f, -347.36f,1671.98f,0.35f, -347.67f,1670.2f,2.444f, -345.98f,1670.82f,-1.745f
            },
            new[]{
                -993.6f,133.8f,0f, -993.6f,123.8f,3.141f, -980.4f,123f,0f, -993.6f,208f,2.318f,
                -984.8f,146.4f,0.185f, -1012.35f,123.59f,0.393f, -1011.66f,121.92f,-2.749f, -1012.23f,128.63f,1.739f,
                -1010.54f,128f,-2.45f, -1010.84f,129.77f,-0.355f, -1029.51f,208.76f,0.751f, -1029.1f,207.01f,2.846f,
                -1027.79f,208.23f,-1.343f
            },
            new[]{
                -182.2f,2147.8f,0f, -182.2f,2137.8f,3.141f, -191f,2128.2f,0f, -182.2f,2125.2f,-0.566f,
                -182.2f,2094.4f,0.669f, -176.58f,2073.1f,-0.785f, -177.85f,2071.83f,2.356f, -178.5f,2120.03f,2.4f,
                -176.78f,2120.58f,-1.789f, -178.11f,2121.79f,0.306f, -169f,2148.24f,0f, -169.9f,2146.68f,2.094f,
                -168.1f,2146.68f,-2.094f
            }};
        bool park100Searching;

        void Park100Layout(int site,Vector2[] spots,float[] headings,long until){
            var survey=park100Survey[site];
            if(survey.done==8)return;
            if(!park100Searching&&park100Table[site] is float[] table){
                for(int i=0;i<spots.Length;i++){
                    spots[i]=new Vector2(table[3*i],table[3*i+1]);headings[i]=table[3*i+2];
                    if(spots[i]!=default)survey.places++;
                }
                survey.done=8;return;
            }
            if(!survey.ready){
                var first=Cell(survey.center-survey.half-Vector2.one*10);
                var last=Cell(survey.center+survey.half+Vector2.one*10);
                for(int x=first.x;x<=last.x;x++)for(int y=first.y;y<=last.y;y++)
                    if(!town.Resident(new Vector2Int(x,y)))return;
                for(int x=first.x;x<=last.x;x++)for(int y=first.y;y<=last.y;y++)
                    if(survey.trees<survey.roots.Length)
                        survey.trees=town.Park100Trees(new Vector2Int(x,y),survey.roots,survey.trees,survey.center,survey.half);
                survey.ready=true;
            }
            town.Park100Swap(site);
            try{Park100Candidates(site,spots,headings,survey,until);}
            finally{town.Park100Swap(site);}
        }

        void Park100Candidates(int site,Vector2[] spots,float[] headings,Park100Survey survey,long until){
            while(survey.done<8&&System.Diagnostics.Stopwatch.GetTimestamp()<until){
                int group=survey.group;
                survey.group=(group+1)%8;
                int slot=park100Order[group];
                if(survey.cursor[group]<0)continue;
                int n=survey.cursor[group]++;
                int limit=slot==5?survey.trees*16:survey.points.Length*(slot<=2?6:1);
                if(slot<spots.Length&&n<limit){
                    float yaw=(n/survey.points.Length)*Mathf.PI/6;
                    Vector2 p;
                    if(slot==5){
                        var radial=Direction((n/survey.trees)*Mathf.PI/8);
                        p=survey.roots[n%survey.trees]+radial*3.25f;
                        yaw=Heading(new Vector2(-radial.y,radial.x));
                    }else{
                        p=survey.points[(n+group*47)%survey.points.Length];
                        if(slot>2)yaw=n*2.399963f;
                    }
                    bool? found=Park100Place(site,spots,headings,group,p,yaw,ref survey.stage,until);
                    if(!found.HasValue){
                        survey.cursor[group]--;survey.group=group;
                        return;
                    }
                    survey.stage=0;
                    if(!found.Value)continue;
                    survey.places+=slot>=7?3:slot==0||slot==5?2:1;
                }
                survey.cursor[group]=-1;survey.done++;
            }
        }

        static float Park100Gap(Vector2 p,Vector2 a,Vector2 b)
        {
            var span=b-a;
            return (p-a-span*Mathf.Clamp01(Vector2.Dot(p-a,span)/Mathf.Max(.0001f,span.sqrMagnitude))).sqrMagnitude;
        }

        bool? Park100Place(int site,Vector2[] spots,float[] headings,int group,Vector2 p,float yaw,ref int stage,long until)
        {
            int slot=park100Order[group];
            bool game=slot==0||slot==2;
            float span=slot==0?6.7f:slot==2?3:0;
            float radius=game?.86f:slot>=7?1.94f:slot==5?1.7f:slot==4?1.55f:1.23f;
            var dir=Direction(yaw);
            int steps=slot==0?20:slot==2?10:0;
            if(stage==0){
                if(site==0&&Park100Reserved(p,radius)||!town.Park100Surface(p)||town.KerbsideDriveway(p))return false;
                var a=p-dir*span;var b=p+dir*span;
                if(site==0&&game&&(
                    Park100Gap(new(-355,1648),a,b)<196||Park100Gap(new(-362,1712),a,b)<196||
                    Park100Gap(new(-365,1668),a,b)<64))return false;
                for(int j=0;j<park100Order.Length;j++){
                    int other=park100Order[j];
                    if(j==group||other>=spots.Length||spots[other]==default)continue;
                    var start=spots[other];var end=start;
                    if(other==0){
                        var extra=Direction(headings[0])*1.7f;
                        start-=extra;end=spots[1]+extra;
                    }else if(other==2)end+=Direction(headings[2])*6;
                    else if(other>=7)start=end=start+Direction(headings[other])*1.04f;
                    else if(other==5)start=end=(start+spots[6])*.5f;
                    float gap=other<=2||game?16:20.25f;
                    if(Park100Gap(start,a,b)<gap||Park100Gap(end,a,b)<gap||
                       Park100Gap(a,start,end)<gap||Park100Gap(b,start,end)<gap)return false;
                    if(game&&other<=2)for(int k=1;k<5;k++)
                        if(Park100Gap(Vector2.Lerp(a,b,k*.2f),start,end)<gap)return false;
                }
                if(game&&(!town.Park100Surface(a)||!town.Park100Surface(b)))return false;
                if(slot==0&&!town.Park100Corridor(a,b))return false;
                stage=1;
            }
            if(stage==1){
                if(System.Diagnostics.Stopwatch.GetTimestamp()>=until)return null;
                town.Park100Gather(p,span+radius);
                stage=2;
            }
            if(stage==2){
                if(System.Diagnostics.Stopwatch.GetTimestamp()>=until)return null;
                if(!Park100Footprint(slot,p,dir))return false;
                stage=3;
            }
            for(int i=stage-3;i<=steps;i++){
                if(System.Diagnostics.Stopwatch.GetTimestamp()>=until)return null;
                var q=game?p+dir*Mathf.Lerp(-span,span,(float)i/steps):p;
                if(!Park100Grass(q,radius,game))return false;
                if(slot==0&&(WildWall22(q,1.55f)||WildObstruction22(q,1.55f,data.Height(q)+.95f,2.25f)))return false;
                stage++;
            }
            if(slot>=7){
                for(int j=0;j<3;j++){
                    headings[slot+j]=yaw+j*2.0943951f;
                    spots[slot+j]=p-Direction(headings[slot+j])*1.04f;
                }
            }else if(slot==0||slot==5){
                var arm=dir*(slot==0?5:.9f);
                spots[slot]=p-arm;spots[slot+1]=p+arm;
                headings[slot]=yaw;headings[slot+1]=Heading(-dir);
            }else{
                spots[slot]=p-dir*span;headings[slot]=yaw;
            }
            return true;
        }

        bool Park100Footprint(int slot,Vector2 p,Vector2 dir){
            var side=new Vector2(-dir.y,dir.x);
            if(slot==4){
                for(int i=-6;i<=6;i++)for(int j=-2;j<=2;j++)
                    if(!town.Park100Lawn(p+dir*(i*.25f)+side*(j*.36f)))return false;
            }else if(slot>=7){
                for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
                    if(!town.Park100Lawn(p+(dir*i+side*j)*1.29f))return false;
                for(int i=0;i<3;i++)if(!town.Park100Lawn(p-Direction(Heading(dir)+i*2.0943951f)*1.04f))return false;
            }else if(slot==5){
                if(!town.Park100Lawn(p-dir*.9f)||!town.Park100Lawn(p+dir*.9f))return false;
            }else if(slot<3){
                float span=slot==0?6.7f:3;
                int steps=slot==0?54:24;
                for(int i=0;i<=steps;i++)if(!town.Park100Lawn(p+dir*Mathf.Lerp(-span,span,(float)i/steps)))return false;
                if(slot==0&&(!town.Park100Lawn(p-dir*5)||!town.Park100Lawn(p+dir*5)))return false;
            }
            return town.Park100Lawn(p);
        }

        bool Park100Grass(Vector2 p,float radius,bool game)
        {
            if(!town.Park100Lawn(p)||kerbside!=null&&kerbside.RoutineSolid22(p)||
               town.KerbsideDriveway(p)||town.KerbsideTrunk(p,radius+.4f)||
               town.Blocked(p,radius)||town.Crash8Water(p,radius)||
               RoadNear(p,out var road)&&road.distance<road.width+radius+.4f)return false;
            propScratch.Clear();
            KerbsideProps.Near(p,radius,propScratch);
            if(propScratch.Count!=0)return false;
            // Sample across the blanket, including the corners where a path can cut in.
            int n=game?1:3;
            float y=data.Height(p);
            var slope=Vector2.zero;
            if(radius>1.9f){
                slope=new Vector2(data.Height(p+Vector2.right)-y,data.Height(p+Vector2.up)-y);
                if(slope.sqrMagnitude>.08f*.08f)return false;
            }
            for(int i=-n;i<=n;i++)for(int j=-n;j<=n;j++){
                if(i*i+j*j>n*n+1||i==0&&j==0)continue;
                var q=p+new Vector2(i,j)*(radius/n);
                if(!town.Park100Lawn(q)||kerbside!=null&&kerbside.RoutineSolid22(q)||
                   Mathf.Abs(data.Height(q)-y-Vector2.Dot(slope,q-p))>(game?.11f:radius>1.9f?.028f:.07f))return false;
            }
            return true;
        }
    }
}
