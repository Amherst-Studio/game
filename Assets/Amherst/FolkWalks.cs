using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // Where a pedestrian may stand: a half-metre raster per 144 m cell, made of
    // the raised sidewalk triangles, the surveyed public walks and, on the two
    // campuses (which have no sidewalk survey), the narrow campus drives.
    // Building footprints are cut out. The height above the terrain is kept, so
    // forty people never have to scan sidewalk triangles.
    internal sealed partial class FolkWalks
    {
        public const int Side=288;
        static readonly bool Streets=!Valley.Off("streetlife");
        public const byte None=0,Walk=1,Drive=2;
        public sealed class Cell {
            public Vector2Int key;
            public readonly byte[] kind=new byte[Side*Side];
            public readonly byte[] lift=new byte[Side*Side];    // centimetres above the terrain
            public readonly List<Vector2> spots=new List<Vector2>(1024); // spawn candidates, about 2 m apart
            public bool dirty;
            public int furnished;          // done kerbside cells when last cut
        }
        readonly Dictionary<Vector2Int,Cell> cells=new Dictionary<Vector2Int,Cell>(64);
        readonly Stack<Cell> spare=new Stack<Cell>();
        readonly Homecoming game;
        Cell last;
        // The UMass pond walks are a baked landmark model rather than tile
        // sidewalks: keep its flat paving faces, bucketed by cell.
        readonly Dictionary<Vector2Int,List<Vector3>> campus=new Dictionary<Vector2Int,List<Vector3>>();
        public FolkWalks(Homecoming game){this.game=game;ReadPondWalks();}
        void ReadPondWalks(){
            var asset=Resources.Load<TextAsset>("College");
            if(!asset)return;
            var raw=asset.bytes;
            int at=0,bytes=0;
            for(int part=0;part<3;part++){
                if(part>0)at+=bytes;
                if(at+4>raw.Length)return;
                bytes=System.BitConverter.ToInt32(raw,at);at+=4;
                if(bytes<=0||bytes%72!=0||at+bytes>raw.Length)return;
            }
            var f=new float[bytes/4];
            System.Buffer.BlockCopy(raw,at,f,0,bytes);
            int n=bytes/24;
            for(int i=0;i<n;i+=3){
                if(f[(n+i)*3]!=-3f)continue;           // the paving material
                var a=new Vector3(f[i*3],f[i*3+1],-f[i*3+2]);
                var b=new Vector3(f[i*3+3],f[i*3+4],-f[i*3+5]);
                var c=new Vector3(f[i*3+6],f[i*3+7],-f[i*3+8]);
                var normal=Vector3.Cross(b-a,c-a);
                if(Mathf.Abs(normal.y)<.93f*normal.magnitude)continue;
                var lo=WorldData.Cell(new Vector2(Mathf.Min(a.x,Mathf.Min(b.x,c.x)),-Mathf.Max(a.z,Mathf.Max(b.z,c.z))));
                var hi=WorldData.Cell(new Vector2(Mathf.Max(a.x,Mathf.Max(b.x,c.x)),-Mathf.Min(a.z,Mathf.Min(b.z,c.z))));
                for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++){
                    var key=new Vector2Int(x,y);
                    if(!campus.TryGetValue(key,out var list))campus.Add(key,list=new List<Vector3>(256));
                    list.Add(a);list.Add(b);list.Add(c);
                }
            }
        }
        public List<Vector3> PondWalks(Vector2Int key)=>campus.TryGetValue(key,out var list)?list:null;

        public bool Built(Vector2Int key)=>cells.TryGetValue(key,out var c)&&!c.dirty;
        public Cell Get(Vector2Int key)=>cells.TryGetValue(key,out var c)?c:null;
        public bool Busy=>pending!=null;
        public void Retire(Vector2Int key){
            if(pending!=null&&pending.key==key){spare.Push(pending);pending=null;job=null;}
            if(!cells.TryGetValue(key,out var c))return;
            cells.Remove(key);if(spare.Count<12)spare.Push(c);last=null;
        }
        // A newly attached neighbour may own sidewalk that reaches into us.
        public void Attached(Vector2Int key){
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
                if(cells.TryGetValue(key+new Vector2Int(i,j),out var c))c.dirty=true;
        }
        public void Clear(){cells.Clear();spare.Clear();last=null;pending=null;job=null;}

        Cell Lookup(Vector2 p,out int index){
            int x=Mathf.FloorToInt(p.x*2),y=Mathf.FloorToInt(p.y*2);
            var key=new Vector2Int(x>=0?x/Side:(x-Side+1)/Side,y>=0?y/Side:(y-Side+1)/Side);
            index=(y-key.y*Side)*Side+(x-key.x*Side);
            if(last!=null&&last.key==key)return last;
            if(!cells.TryGetValue(key,out var c))return null;
            return last=c;
        }
        internal bool TryLift321(Vector2 p,out float height){
            var c=Lookup(p,out int i);
            height=c==null?0:c.lift[i]*.01f;
            return c!=null&&c.kind[i]!=None;
        }
        public int Kind(Vector2 p){var c=Lookup(p,out int i);return c==null?None:c.kind[i];}
        public float Lift(Vector2 p){var c=Lookup(p,out int i);return c==null?0:c.lift[i]*.01f;}

        // A cell is made by one job that stops as soon as this frame's 1.5 ms are spent (-nofolkslice13: all at once).
        // The survey raster alone is 83,000 squares, and in one frame it took 12 to 24 ms (the tick-folk hitches).
        // The half-made cell is not in use: the old one serves until the new one is finished.
        Cell pending;
        System.Collections.IEnumerator job;
        readonly List<Vector3> campus10Steps=new List<Vector3>(2048);
        public bool Begin(Vector2Int key){
            if(pending!=null||!game.TownView.Resident(key))return false;
            pending=spare.Count>0?spare.Pop():new Cell();
            pending.key=key;pending.dirty=false;pending.furnished=0;job=Build(pending);
            return true;
        }
        public void Step(double deadline=double.PositiveInfinity){
            if(pending==null)return;
            var town=game.TownView;var key=pending.key;
            if(town.Tile(WorldData.Origin(key)+Vector2.one*72)==null||!town.Resident(key)){spare.Push(pending);pending=null;job=null;return;}
            sliceEnd=System.Math.Min(deadline,Time.realtimeSinceStartupAsDouble+.0015);
            if(!job.MoveNext())job=null;
        }
        public void BuildNow(Vector2Int key){
            whole13=true;
            while(pending!=null)Step();
            if(Begin(key))while(pending!=null)Step();
            whole13=false;
        }
        System.Collections.IEnumerator Build(Cell cell){
            var town=game.TownView;var data=game.TownData;
            var key=cell.key;
            Vector2 origin=WorldData.Origin(key);
            var tile=town.Tile(origin+Vector2.one*72);
            if(Burst21.On){                        // on the other cores (Burst21Crowd.cs)
                var quick=Build21(cell,town,data,tile,origin);
                while(quick.MoveNext())yield return null;
            }else{
                System.Array.Clear(cell.kind,0,cell.kind.Length);
                System.Array.Clear(cell.lift,0,cell.lift.Length);
                var surveys=Surveys(cell,origin,tile,data);
                while(surveys.MoveNext())yield return null;
                var pond=PondWalks(key);
                if(pond!=null)for(int k=0;k+2<pond.Count;k+=3){
                    Triangle(cell,origin,data,pond[k],pond[k+1],pond[k+2]);
                    if((k&31)==0&&Spent13)yield return null;
                }
                var steps=Campus10.Walks(data,key,campus10Steps);
                for(int k=0;k+2<steps.Count;k+=3){
                    Triangle(cell,origin,data,steps[k],steps[k+1],steps[k+2]);
                    if((k&31)==0&&Spent13)yield return null;
                }
                for(int n=0;n<9;n++){
                    var near=key+new Vector2Int(n%3-1,n/3-1);
                    var tris=town.WalkTriangles(near);
                    for(int k=0;tris!=null&&k+2<tris.Count;k+=3){
                        Triangle(cell,origin,data,tris[k],tris[k+1],tris[k+2]);
                        // Asked for again after a pause: the neighbour may have gone.
                        if((k&31)==0&&Spent13){yield return null;tris=town.WalkTriangles(near);}
                    }
                    if(Spent13)yield return null;
                }
                // Cutting out buildings and walking the big shop fronts took up to 180 ms at the malls.
                var buildings=Buildings(cell,origin,town);
                while(buildings.MoveNext())yield return null;
            }
            cell.spots.Clear();
            for(int y=1;y<Side;y+=3)for(int x=1;x<Side;x+=3)
                if(cell.kind[y*Side+x]!=None)cell.spots.Add(origin+new Vector2(x+.5f,y+.5f)*.5f);
            if(cells.TryGetValue(key,out var old)&&spare.Count<12)spare.Push(old);
            cells[key]=cell;pending=null;last=null;
        }
        // The land raster paints walking paths as a tan stroke (the same test
        // the ground is cut by (GroundPaving.cs): campus paths, park paths).
        public static bool Footpath(Color32 c){
            // The shader compares in linear light.
            float r=Folk17Linear[c.r],g=Folk17Linear[c.g],b=Folk17Linear[c.b];
            float a=(r-.61f)*(r-.61f)+(g-.462f)*(g-.462f)+(b-.266f)*(b-.266f);
            float d=(r-.395f)*(r-.395f)+(g-.318f)*(g-.318f)+(b-.201f)*(b-.201f);
            return a<.122f*.122f||d<.089f*.089f;
        }
        static readonly float[] Folk17Linear=Folk17Table();
        static float[] Folk17Table(){
            var table=new float[256];
            for(int i=0;i<256;i++)table[i]=Mathf.GammaToLinearSpace(i/255f);
            return table;
        }
        System.Collections.IEnumerator Surveys(Cell cell,Vector2 origin,WorldData.Tile tile,WorldData data){
            var field=tile.walkField;
            bool surveyed=field!=null&&field.Length>=4*290*290;
            var land=tile.pixels;
            bool raster=land!=null&&land.Length>=4*Side*Side;
            for(int y=0;y<Side;y++){
                if(Spent13)yield return null;
                for(int x=0;x<Side;x++){
                    int at=y*Side+x;
                    if(surveyed){
                        int k=4*(290*(y+1)+x+1);
                        if(field[k+3]>=124||field[k+2]>=124){cell.kind[at]=Walk;continue;}
                    }
                    if(!raster)continue;
                    int i=at*4;
                    if(Footpath(new Color32(land[i],land[i+1],land[i+2],255)))cell.kind[at]=Walk;
                }
            }
            var district=game.DistrictOf(origin+Vector2.one*72);
            bool campus=district==Valley.District.Campus||district==Valley.District.College;
            // The plaza has no sidewalk survey either: the service drives between
            // the shops serve, edge and verge only, like the campus ones.
            if(Streets&&district==Valley.District.Commercial)campus=true;
            if(!campus||tile.roadIds==null)yield break;
            bool verge=!Valley.Has("-noFolkVerge");
            foreach(int id in tile.roadIds){
                var road=data.roads[id];
                if(road.type>1)continue;
                for(int s=1;s<road.points.Length;s++){
                    if(Spent13)yield return null;
                    if(!verge){Capsule(cell,origin,road.points[s-1],road.points[s],road.type==0?2.2f:2.6f);continue;}
                    // The road edge and verge only; the core is cleared below.
                    float half=Half(road,s);
                    Capsule(cell,origin,road.points[s-1],road.points[s],half+1.15f);
                }
            }
            if(!verge)yield break;
            // After every band is down, take the lanes of every street out again,
            // so junctions and bends do not leave walkers a way up the middle.
            foreach(int id in tile.roadIds){
                var road=data.roads[id];
                for(int s=1;s<road.points.Length;s++){
                    if(Spent13)yield return null;
                    float half=Half(road,s);
                    Capsule(cell,origin,road.points[s-1],road.points[s],Mathf.Max(half-.35f,half*.7f),true);
                }
            }
            if(!Streets)yield break;
            var walks=KeepToWalks(cell);
            while(walks.MoveNext())yield return null;
        }
        // Where a street has a real walk within 8 m, nobody uses its edge: take that band out again.
        readonly bool[] hitch17Row=new bool[Side*Side];
        System.Collections.IEnumerator KeepToWalks(Cell cell){
            const int reach=16;
            var row=hitch17Row;System.Array.Clear(row,0,row.Length);
            for(int y=0;y<Side;y++){
                if(Spent13)yield return null;
                int last=-reach-1;
                for(int x=0;x<Side;x++){if(cell.kind[y*Side+x]==Walk)last=x;if(x-last<=reach)row[y*Side+x]=true;}
                last=Side+reach+1;
                for(int x=Side-1;x>=0;x--){if(cell.kind[y*Side+x]==Walk)last=x;if(last-x<=reach)row[y*Side+x]=true;}
            }
            for(int x=0;x<Side;x++){
                if(Spent13)yield return null;
                int last=-reach-1;
                for(int y=0;y<Side;y++){if(row[y*Side+x])last=y;if(y-last<=reach&&cell.kind[y*Side+x]==Drive)cell.kind[y*Side+x]=None;}
                last=Side+reach+1;
                for(int y=Side-1;y>=0;y--){if(row[y*Side+x])last=y;if(last-y<=reach&&cell.kind[y*Side+x]==Drive)cell.kind[y*Side+x]=None;}
            }
        }
        static float Half(WorldData.Road road,int s)=>road.widths==null?WorldData.HalfWidths[road.type]:.25f*(road.widths[s-1]+road.widths[s]);
        // Buildings, parked cars and trunks.
        static readonly bool slice13=!Valley.Has("-nofolkslice13");
        double sliceEnd;
        bool whole13;
        bool Spent13=>slice13&&!whole13&&Time.realtimeSinceStartupAsDouble>sliceEnd;
        System.Collections.IEnumerator Buildings(Cell cell,Vector2 origin,Neighborhood town){
            if(Streets&&game.DistrictOf(origin+Vector2.one*72)==Valley.District.Commercial){
                var fronts=Storefronts(cell,origin,town);
                while(fronts.MoveNext())yield return null;
            }
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var houses=town.Houses(cell.key+new Vector2Int(i,j));
                if(houses==null)continue;
                for(int n=0;n<houses.Count;n++){
                    var h=houses[n];
                    float reach=h.half.magnitude+.5f;
                    int x0=Mathf.Max(0,Mathf.FloorToInt((h.center.x-reach-origin.x)*2)),x1=Mathf.Min(Side-1,Mathf.FloorToInt((h.center.x+reach-origin.x)*2));
                    int y0=Mathf.Max(0,Mathf.FloorToInt((h.center.y-reach-origin.y)*2)),y1=Mathf.Min(Side-1,Mathf.FloorToInt((h.center.y+reach-origin.y)*2));
                    for(int y=y0;y<=y1;y++){if(Spent13)yield return null;for(int x=x0;x<=x1;x++){
                        if(cell.kind[y*Side+x]==None)continue;
                        if(h.Contains(origin+new Vector2(x+.5f,y+.5f)*.5f,.4f,true))cell.kind[y*Side+x]=None;
                    }}
                }
            }
        }
        // A walk along the front of the big shops: a band a little out from
        // their walls, on ground that is no carriageway.
        System.Collections.IEnumerator Storefronts(Cell cell,Vector2 origin,Neighborhood town){
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var houses=town.Houses(cell.key+new Vector2Int(i,j));
                if(houses==null)continue;
                for(int n=0;n<houses.Count;n++){
                    var h=houses[n];
                    if(Mathf.Max(h.half.x,h.half.y)<9||Mathf.Min(h.half.x,h.half.y)<3)continue;
                    float reach=h.half.magnitude+4;
                    int x0=Mathf.Max(0,Mathf.FloorToInt((h.center.x-reach-origin.x)*2)),x1=Mathf.Min(Side-1,Mathf.FloorToInt((h.center.x+reach-origin.x)*2));
                    int y0=Mathf.Max(0,Mathf.FloorToInt((h.center.y-reach-origin.y)*2)),y1=Mathf.Min(Side-1,Mathf.FloorToInt((h.center.y+reach-origin.y)*2));
                    for(int y=y0;y<=y1;y++){if(Spent13)yield return null;for(int x=x0;x<=x1;x++){
                        if(cell.kind[y*Side+x]!=None)continue;
                        var p=origin+new Vector2(x+.5f,y+.5f)*.5f;
                        if(h.Contains(p,3.4f,true)&&!h.Contains(p,1.1f,true)&&town.Paving(p)!=1&&!town.Blocked(p,.3f))cell.kind[y*Side+x]=Walk;
                    }}
                }
            }
        }
        static void Triangle(Cell cell,Vector2 origin,WorldData data,Vector3 a,Vector3 b,Vector3 c){
            // World to cell texels (map south is world -z).
            float ax=(a.x-origin.x)*2,ay=(-a.z-origin.y)*2,bx=(b.x-origin.x)*2,by=(-b.z-origin.y)*2,cx=(c.x-origin.x)*2,cy=(-c.z-origin.y)*2;
            float det=(bx-ax)*(cy-ay)-(by-ay)*(cx-ax);
            if(Mathf.Abs(det)<1e-5f)return;
            int x0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(ax,Mathf.Min(bx,cx)))),x1=Mathf.Min(Side-1,Mathf.FloorToInt(Mathf.Max(ax,Mathf.Max(bx,cx))));
            int y0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(ay,Mathf.Min(by,cy)))),y1=Mathf.Min(Side-1,Mathf.FloorToInt(Mathf.Max(ay,Mathf.Max(by,cy))));
            if(x1<x0||y1<y0)return;
            var mid=new Vector2((a.x+b.x+c.x)/3,-(a.z+b.z+c.z)/3);
            float ground=data.Height(mid);
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                float dx=x+.5f-ax,dy=y+.5f-ay;
                float u=(dx*(cy-ay)-dy*(cx-ax))/det,v=(dy*(bx-ax)-dx*(by-ay))/det;
                if(u<-.02f||v<-.02f||u+v>1.02f)continue;
                float lift=a.y+u*(b.y-a.y)+v*(c.y-a.y)-ground;
                // Porches, roofs and high steps are not public walks.
                if(lift>.7f||lift<-.3f)continue;
                int at=y*Side+x;
                cell.kind[at]=Walk;
                byte cm=(byte)Mathf.Clamp(Mathf.RoundToInt(lift*100),0,70);
                if(cm>cell.lift[at])cell.lift[at]=cm;
            }
        }
        static void Capsule(Cell cell,Vector2 origin,Vector2 a,Vector2 b,float radius,bool clear=false){
            var lo=(Vector2.Min(a,b)-Vector2.one*radius-origin)*2;var hi=(Vector2.Max(a,b)+Vector2.one*radius-origin)*2;
            int x0=Mathf.Max(0,Mathf.FloorToInt(lo.x)),x1=Mathf.Min(Side-1,Mathf.FloorToInt(hi.x));
            int y0=Mathf.Max(0,Mathf.FloorToInt(lo.y)),y1=Mathf.Min(Side-1,Mathf.FloorToInt(hi.y));
            var ab=b-a;float len=Mathf.Max(.001f,ab.sqrMagnitude);
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                var p=origin+new Vector2(x+.5f,y+.5f)*.5f;
                float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/len);
                if((p-a-ab*t).sqrMagnitude<radius*radius&&cell.kind[y*Side+x]==(clear?Drive:None))cell.kind[y*Side+x]=clear?None:Drive;
            }
        }
    }
}
