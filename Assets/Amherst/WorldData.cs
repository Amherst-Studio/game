using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Amherst
{
    // Navigation, collision, and rendering all use one local projection.
    // (x,y) is east and south in meters. Unity's +Z faces north.
    public sealed partial class WorldData
    {
        public const int Size = 144, Pixels = 288;
        public static readonly float[] HalfWidths = {2.85f, 4.3f, 5, 5.9f, 7};
        // Interpolate the same full widths used to bake the Mac road mesh.
        static float HalfWidth(Road road,int i,float t) => road.widths==null?
            HalfWidths[road.type]:.5f*Mathf.Lerp(road.widths[i-1],road.widths[i],t);
        public sealed class Road
        {
            public string name;
            public int type,id;
            public float[] widths;
            public Vector2[] points;
        }
        public sealed class Stop
        {
            public Vector2 position;
            public float heading;
            public string name, area, note;
            public bool approach,laneStop;
            public int a, b;
        }
        public sealed class Footprint
        {
            public Vector2 center, half;
            public float sin, cos;
            public Vector2[] poly;
            // Existing map polygons can include roof overhangs. Apply the
            // player's radius only to footprints aligned to entry walks.
            internal bool radiusAware;
            // A parked car: the walking camera looks over it.
            internal bool low;
            // Height above the ground of a small thing, 0: as tall as a post. rally: stands beside a stage, is no house.
            internal float tall;
            internal bool rally;
            public bool Contains(Vector2 point, float margin,bool camera=false)
            {
                var d=point-center;
                if(Mathf.Abs(d.x*cos+d.y*sin)>half.x+margin || Mathf.Abs(d.y*cos-d.x*sin)>half.y+margin) return false;
                if (poly.Length==0) return true;
                bool inside=false;
                for(int i=0,j=poly.Length-1; i<poly.Length;j=i++)
                {
                    Vector2 a=poly[i],b=poly[j];
                    if((radiusAware||camera)&&margin>0){
                        Vector2 edge=b-a;
                        float len=edge.sqrMagnitude;
                        float t=len>0?Mathf.Clamp01(Vector2.Dot(point-a,edge)/len):0;
                        if((point-a-t*edge).sqrMagnitude<margin*margin)return true;
                    }
                    if((a.y>point.y)!=(b.y>point.y) && point.x<(b.x-a.x)*(point.y-a.y)/(b.y-a.y)+a.x) inside=!inside;
                }
                return inside;
            }
        }
        public sealed class Tile
        {
#if AMHERST_TESTS
            internal int mended90;
#endif
            public Vector2Int cell;
            public byte[] pixels;
            internal Neighborhood.PaintData paint;
            internal Neighborhood.ReadBuffers scratch;
            internal Neighborhood.WaysidePart[] roadside;
            internal System.Collections.Generic.List<Post30> posts30;   // lamp posts cut out of 'surfaces'
            internal Vector2[] bank;
            internal byte[] aprons,walkField,ground,fields,loose;
            internal Gardens.Page garden;
            public Pavement.Section repairs;
            internal Neighborhood.SurfaceBuffers surfaces;
            internal System.Collections.Generic.List<Solid8Seg> solid8;   // upright faces of the landmark mesh
            internal List<Overpasses.Loaded> bridges;
            public int[] roadIds;
            internal Link[][] roadSearch;
            public List<Footprint> houses=new List<Footprint>();
            // houses without the arches, barriers and cars beside a rally stage: what makes a street residential.
            internal int Homes{get{
                int n=houses.Count;
                if(Rally21.In(cell)!=null||Lake27Data.In(cell))foreach(var f in houses)if(f.rally)n--;
                return n;
            }}
            public JArray instances, signs;
            public Color32 At(Vector2 point)
            {
                if(pixels==null) return new Color32(146,155,67,255);
                Vector2 uv=(point-Origin(cell))*2;
                int i=(Mathf.Clamp((int)uv.y,0,287)*Pixels+Mathf.Clamp((int)uv.x,0,287))*4;
                return new Color32(pixels[i],pixels[i+1],pixels[i+2],pixels[i+3]);
            }
        }
        public struct Match
        {
            public Vector2 point;
            public float distance,heading,width;
            public string name;
            public int type,id;
        }
        readonly Dictionary<Vector2Int,int[]> directory=new Dictionary<Vector2Int,int[]>();
        // The small JSON header is part of the upper bound. The decoder
        // checks the exact length after inflation before borrowing storage.
        internal int GeometryBound(Vector2Int key)=>directory.TryGetValue(key,out var spec)
            ?spec[2]-4-Pixels*Pixels*4:0;
        readonly short[] heights;
        readonly short[][] grading=new short[256*163][];
        readonly Vector2[] nodes;
        readonly int[][] links;
        readonly Dictionary<Vector2Int,List<int>> nodeGrid=new Dictionary<Vector2Int,List<int>>();
        readonly string folder;
        readonly Pavement pavement;
        internal readonly SolarShelter shelter;
        internal readonly Aprons aprons;
        internal readonly WalkFields walks;
        internal readonly Groundwork groundwork;
        internal readonly Lake27Data lake27;      // the land north of the old map, null without its files
        internal readonly RuralGround rural;
        // Full width lookup for Groundwork: half width of a road without its own table.
        internal static float HalfRoad(Road road,int i,float t)=>HalfWidth(road,i,t);
        internal readonly Gardens gardens;
        internal readonly Landings landings;
        public readonly Road[] roads;
        public readonly Stop[] stops;
        public readonly Streets controls;
        public readonly Reservoirs lakes;
        public readonly Overpasses spans;
        readonly Dictionary<(int,int),int> edges=new Dictionary<(int,int),int>();
        readonly Dictionary<Vector2Int,List<(int a,int b)>> linksByCell=new Dictionary<Vector2Int,List<(int,int)>>();
        readonly HashSet<(int,int)> banned=new HashSet<(int,int)>();
        public static bool OnMain(int road)=>road==637||road==4878;
        public Vector2 LanePoint(int road,Vector2 p,Vector2 dir,bool turn=false){
            if(OnMain(road)&&Mathf.Abs(dir.x)>.65f)
                return new Vector2(p.x,controls.MainLane(p.x,dir.x>0,turn));
            float offset=RightLane(road,p,dir.x);
            // Beside parked cars both directions move to the free side (Parking17Plan.cs).
            if(parking17!=null)offset+=parking17.Delta(road,p,dir,offset);
            var right=new Vector2(-dir.y,dir.x);
            if(road==2021){
                // Eastman Lane bends past a raised curb on the return side.
                var curb=new Vector2(-914.5f,-611)-p;
                float side=Vector2.Dot(curb,right)-offset;
                float shift=Mathf.SmoothStep(.75f,0,Mathf.InverseLerp(5,19,curb.magnitude));
                offset-=Mathf.Clamp(side/.65f,-1,1)*shift;
            }
            return p+right*offset;
        }
        internal Parking17Plan parking17;
        public float RightLane(int i,Vector2 position,float east=0){
            // The quad road has one clear travel path. Its wider bays
            // are clustered on the library and chapel sides of the loop.
            if(i==2191&&roads[i].name=="Quadrangle")return 0;
            // On the short Jeffrey loop hold the rear wheels clear of the
            // planting. Blend back to the normal offset on the tangent.
            if(i==Aprons.Jeffrey){
                float range=(position-Aprons.Center).magnitude;
                if(range<20)return Mathf.Lerp(1.12f,1.6093f,Mathf.InverseLerp(10,20,range));
            }
            // Southbound Boltwood keeps its mapped lane metadata. Curb
            // parking leaves just the middle clear for through traffic.
            if(roads[i].name=="Boltwood Avenue"&&roads[i].points[0].y<1590&&position.y<1690)return 0;
            // The second northbound lane at Kendrick Place peels off
            // *before* the pedestrian refuge. OSM 718177068 includes both
            // the lead-in and the single continuing lane in the same way.
            // Hold the right side of the northwest exit clear of
            // the splitter and follow the inside curve of the bypass.
            if(i==2807)return .92f*Mathf.InverseLerp(-359,-368,position.x);
            if(i==696)return -.63f*Mathf.Clamp01(Mathf.Min((975.5f-position.y)/6,( -335.8f-position.x)/6));
            if(i==2798)return 1.77f*Mathf.InverseLerp(974.7f,996,position.y);
            if(i==809||i==808)return 1.524f*Mathf.InverseLerp(325,308,position.y);
            if(i==2799)return 1.74f*Mathf.InverseLerp(-335.8f,-318.5f,position.x);
            // At Village Park the cap of surveyed wall 1110 is only 1.014 m
            // from the service-drive axis. Both approaches share a single
            // line southeast of it. Taper to the mapped nodes at either end.
            if(i==3438&&position.x<=139.5f&&Mathf.Abs(east)>.2f){
                float t=Mathf.Min(Mathf.InverseLerp(-479.3f,-470.7f,position.y),
                                  Mathf.InverseLerp(-452.1f,-470.7f,position.y));
                return Mathf.Sign(east)*.65f*t;
            }
            if(controls.direction[i]!=0)return controls.lanes[i]>1?1.56f:0;
            if(roads[i].name=="North Pleasant Street"&&roads[i].points[0].y>1411&&roads[i].points[0].y<1438)return 3.48f;
            var road=roads[i];
            if(road.type==0||controls.lanes[i]<2)return 0;
            float radius=HalfWidths[road.type];
            if(road.widths!=null){
                float best=float.PositiveInfinity;
                for(int j=1;j<road.points.Length;j++){
                    var a=road.points[j-1];var ab=road.points[j]-a;
                    float t=Mathf.Clamp01(Vector2.Dot(position-a,ab)/Mathf.Max(.001f,ab.sqrMagnitude));
                    float d=(a+t*ab-position).sqrMagnitude;
                    if(d>=best)continue;
                    best=d;radius=HalfWidth(road,j,t);
                }
            }
            // On Commonwealth the lane dividers move with the measured
            // edge. Follow the centre of the through lane beside the yellow.
            if(road.name=="Commonwealth Avenue"&&controls.lanes[i]==4)
                return Mathf.Min(radius-.49f,6.96f)*.25f;
            float offset=Mathf.Min(1.77f,radius*.44f);
            // On the eastbound approach to Village Park, the surveyed
            // parking strip stays straight as the mapped centre bends.
            // Ease the guidance line inboard without moving road nodes.
            if(i==574&&east>.8f&&road.name=="497 East Pleasant Street"){
                float blend=Mathf.Min(Mathf.InverseLerp(56,90,position.x),Mathf.InverseLerp(161,130,position.x));
                offset=Mathf.SmoothStep(offset,Mathf.Min(offset,.96f),blend);
            }
            return offset;
        }
        public readonly List<byte[]> models=new List<byte[]>();

        public static Vector2Int Cell(Vector2 p)=>Vector2Int.FloorToInt(p/Size);
        public static Vector2 Origin(Vector2Int p)=>new Vector2(p.x*Size,p.y*Size);
        public static Vector2 Direction(float a)=>new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
        public static float Heading(Vector2 v)=>Mathf.Atan2(v.x,-v.y);
        static Vector2[] Decode(JToken data)
        {
            float[] a=data.ToObject<float[]>();
            var points=new Vector2[a.Length/2];
            for(int i=0;i<points.Length;i++)points[i]=new Vector2(a[i*2],a[i*2+1]);
            return points;
        }
        internal readonly PizzaFront pizzaFront;
        internal readonly BoltwoodGarage boltwood;
        internal readonly ServiceTunnels tunnels;
        public WorldData(string root,string rules)
        {
            Site13.data=this;
            pizzaFront=new PizzaFront(root);
            folder=root;controls=new Streets(root,rules);
            lakes=new Reservoirs(root);
            pavement=new Pavement(root);
            shelter=new SolarShelter(root);
            aprons=new Aprons(root);
            walks=new WalkFields(root);Campus10.Load(root);
            groundwork=Groundwork.Load(root);
            lake27=Lake27Data.Load(root);
            if(lake27!=null)groundwork?.Lake27Add(root);
            gardens=new Gardens(root);
            landings=new Landings(root);
            var dirs=JsonConvert.DeserializeObject<Dictionary<string,int[]>>(File.ReadAllText(Path.Combine(root,"index.bin")));
            foreach(var kv in dirs)
            {
                string[] key=kv.Key.Split(',');
                directory.Add(new Vector2Int(int.Parse(key[0]),int.Parse(key[1])),kv.Value);
            }
            var bytes=File.ReadAllBytes(Path.Combine(root,"survey.bin"));
            if(bytes.Length!=5500*3900*2)throw new InvalidDataException("Incomplete 3DEP grid");
            heights=new short[bytes.Length/2];
            Buffer.BlockCopy(bytes,0,heights,0,bytes.Length);
            using(var input=new BinaryReader(File.OpenRead(Path.Combine(root,"grading.bin")))){
                byte[] page=new byte[48*48*2];
                while(input.BaseStream.Position<input.BaseStream.Length){
                    var id=input.ReadInt32();
                    if(id<0||id>=grading.Length||grading[id]!=null||input.Read(page,0,page.Length)!=page.Length)
                        throw new InvalidDataException("Corrupt road-grade grid");
                    var patch=grading[id]=new short[48*48];
                    Buffer.BlockCopy(page,0,patch,0,page.Length);
                }
            }
            var map=JObject.Parse(File.ReadAllText(Path.Combine(root,"routes.bin")));
            lake27?.AddRoads(map,controls);
            var roadData=(JArray)map["roads"];
            roads=new Road[roadData.Count];
            for(int i=0;i<roads.Length;i++){
                var r=roadData[i];
                roads[i]=new Road{id=i,name=(string)r[0],type=(int)r[1],points=Decode(r[2]),widths=controls.pavement[i]};
                if(roads[i].widths!=null&&roads[i].widths.Length!=roads[i].points.Length)
                    throw new InvalidDataException("Pavement profile mismatch at road "+i);
            }
            rural=new RuralGround(root,roads.Length,grading);
            if(lake27!=null)for(int i=lake27.FirstRoad;i<roads.Length;i++)if(lake27.Loose(i))rural.Lake27Loose(i);
            spans=new Overpasses(root,this,grading);
            var ns=(JArray)map["nodes"];
            Winsor.Register(roads[Winsor.Road],ns);
            Aprons.Register(roads[Aprons.Jeffrey],ns);
            PostsOffRoads();
            nodes=new Vector2[ns.Count]; links=new int[ns.Count][];
            for(int i=0;i<nodes.Length;i++)
            {
                var row=(JArray)ns[i];
                nodes[i]=new Vector2((float)row[0],(float)row[1]);
                links[i]=new int[row.Count-2];
                for(int j=2;j<row.Count;j++)links[i][j-2]=(int)row[j];
                var key=Cell(nodes[i]);
                if(!nodeGrid.TryGetValue(key,out var bucket))nodeGrid[key]=bucket=new List<int>();
                bucket.Add(i);
            }
            var lookup=new Dictionary<Vector2,int>();
            for(int i=0;i<nodes.Length;i++)lookup[nodes[i]]=i;
            // Buried service spurs have no surface exit at the far end.
            // Keep the source IDs stable for the rest of the network.
            foreach(int id in spans.buried){
                var p=roads[id].points;
                if(p.Length!=2||roads[id].type!=0||!lookup.TryGetValue(p[0],out int start)||
                   !lookup.TryGetValue(p[1],out int tip)||links[tip].Length!=1||links[tip][0]!=start)
                    throw new InvalidDataException("Review underground link "+id);
                links[start]=Array.FindAll(links[start],v=>v!=tip);
                links[tip]=Array.Empty<int>();
                nodeGrid[Cell(nodes[tip])].Remove(tip);
            }
            foreach(var r in roads){
                if(Array.IndexOf(spans.buried,r.id)>=0)continue;
                for(int i=1;i<r.points.Length;i++){
                    if(!lookup.TryGetValue(r.points[i-1],out int a)||!lookup.TryGetValue(r.points[i],out int b))continue;
                    if(controls.direction[r.id]==1)banned.Add((b,a));
                    if(controls.direction[r.id]==-1)banned.Add((a,b));
                    edges[(a,b)]=edges[(b,a)]=r.id;
                }
            }
            for(int a=0;a<nodes.Length;a++)foreach(int b in links[a]){
                if(a>=b)continue;
                var lo=Cell(Vector2.Min(nodes[a],nodes[b]));
                var hi=Cell(Vector2.Max(nodes[a],nodes[b]));
                for(int i=lo.x;i<=hi.x;i++)for(int j=lo.y;j<=hi.y;j++){
                    var cell=new Vector2Int(i,j);
                    if(!linksByCell.TryGetValue(cell,out var list))linksByCell[cell]=list=new List<(int,int)>();
                    list.Add((a,b));
                }
            }
            Build21();
            var destinations=(JArray)map["stops"];
            stops=new Stop[destinations.Count];
            for(int i=0;i<stops.Length;i++){
                var s=destinations[i];
                stops[i]=new Stop{position=new Vector2((float)s[0],(float)s[1]),heading=(float)s[2],
                    name=(string)s[3],area=(string)s[4],note=(string)s[5],a=(int)s[6],b=(int)s[7]};
            }
            boltwood=BoltwoodGarage.Load(root,this);
            if(spans.buried.Length>0)tunnels=new ServiceTunnels(this);
            parking17=new Parking17Plan(this);
            using(var br=new BinaryReader(File.OpenRead(Path.Combine(root,"kit.bin"))))
                while(br.BaseStream.Position<br.BaseStream.Length)models.Add(br.ReadBytes(br.ReadInt32()));
        }
        public float Survey(Vector2 p)
        {
            // Survey origin is the center of the top-left pixel. Units are
            // 5 centimeters. Subtracting the local datum preserves full relief.
            float x=Mathf.Clamp((p.x+10800f)/6f,0,5498.99f), z=Mathf.Clamp((p.y+9300f)/6f,0,3898.99f);
            int k=(int)x+(int)z*5500;
            float a=Mathf.Lerp(heights[k],heights[k+1],x%1), b=Mathf.Lerp(heights[k+5500],heights[k+5501],x%1);
            return Mathf.Lerp(a,b,z%1)*.05f-95f;
        }
        float Surveyed(int i,int j){
            int k=(i>>1)+(j>>1)*5500;
            int a=heights[k],b=heights[k+5500];
            if((i&1)==1){a+=heights[k+1];b+=heights[k+5501];}else{a*=2;b*=2;}
            int sum=(j&1)==1?a+b:a*2;
            var patch=grading[(i/48)+(j/48)*256];
            float y=sum*.0125f-95f+(patch==null?0:patch[i%48+(j%48)*48]*.001f);
            int x=i*3-10800,z=j*3-9300;
            return controls.Bank(x,z,Winsor.Grade(x,z,lakes.Shape(i,j,y)));
        }
        float Vertex(int i,int j){
            if(j<=300&&lake27!=null){
                if(lake27.Ground(i,j,out float y))return y;
                // Beside the lake's ground and north of the old one: the old edge carried on, bent to meet the new.
                if(j<0){
                    int side=Mathf.Clamp(i,Lake27Data.I0,Lake27Data.I0+Lake27Data.Wide-1);
                    lake27.Ground(side,Mathf.Max(j,Lake27Data.J0),out y);
                    return y+Lake27Old(i,0)-Lake27Old(side,0);
                }
            }
            return Lake27Old(i,Mathf.Max(0,j));
        }
        // The old map's own ground.
        float Lake27Old(int i,int j)=>Site13.Cut(i,j,Surveyed(i,j))+Campus10.Delta(i,j)+Height21(i,j);
        // Height() as it was before Site13 cut the corner block, for the paving baked on it.
        internal float Uncut(Vector2 p){
            float x=Mathf.Clamp((p.x+10800)/3f,0,10997.99f),z=Mathf.Clamp((p.y+9300)/3f,0,7797.99f);
            int i=(int)x,j=(int)z;float u=x-i,v=z-j;
            float a=Surveyed(i+1,j)+Campus10.Delta(i+1,j),b=Surveyed(i,j+1)+Campus10.Delta(i,j+1);
            return u+v<=1?a*u+b*v+(Surveyed(i,j)+Campus10.Delta(i,j))*(1-u-v)
                :a*(1-v)+b*(1-u)+(Surveyed(i+1,j+1)+Campus10.Delta(i+1,j+1))*(u+v-1);
        }
        // Use the same diagonal as Neighborhood.Attach and road paint. This is
        // also the plane the car tires touch. Grid nodes are the hot path.
        public float Height(Vector2 p){
            float x=Mathf.Clamp((p.x+10800)/3f,0,10997.99f),z=Mathf.Clamp((p.y+9300)/3f,lake27==null?0:Lake27Data.J0,7797.99f);
            int i=(int)x,j=Mathf.FloorToInt(z);float u=x-i,v=z-j;
            if(u==0&&v==0)return Vertex(i,j);
            float a=Vertex(i+1,j),b=Vertex(i,j+1);
            return u+v<=1?a*u+b*v+Vertex(i,j)*(1-u-v):a*(1-v)+b*(1-u)+Vertex(i+1,j+1)*(u+v-1);
        }
        public Vector3 World(Vector2 p,float lift=0)=>new Vector3(p.x,Height(p)+lift,-p.y);
        public Quaternion Orientation(Vector2 p,float yaw)
        {
            Vector2 forward=Direction(yaw),right=new Vector2(-forward.y,forward.x);
            Vector3 f=World(p+forward)-World(p-forward),r=World(p+right)-World(p-right);
            return Quaternion.LookRotation(f,Vector3.Cross(f,r));
        }
        public Tile Read(Vector2Int cell,byte[] reuse=null)=>Read(cell,reuse,null);
        internal Tile Read(Vector2Int cell,byte[] reuse,Neighborhood.MeshStaging staging,
            byte[] apronPage=null,byte[] walkPage=null,Neighborhood.ReadBuffers packet=null,bool groundSurvey=false,byte[] groundPage=null,bool flight41=false)
        {
            var tile=new Tile{cell=cell,roadIds=Array.Empty<int>(),instances=new JArray(),signs=new JArray()};
            if(!directory.TryGetValue(cell,out var spec)){lake27?.Fill(tile,this,reuse,groundPage,flight41);return tile;}
            using(var file=new FileStream(Path.Combine(folder,"world.bin"),FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                file.Seek(spec[0]+2,SeekOrigin.Begin); // Skip RFC 1950 CMF/FLG for the raw DeflateStream.
                using(var deflate=new DeflateStream(file,CompressionMode.Decompress))
                using(var br=new BinaryReader(deflate))
                {
                    int len=br.ReadInt32();
                    var meta=JArray.Parse(Encoding.UTF8.GetString(br.ReadBytes(len)));
                    // Flight pages need just the land cover, footprints and paving.
                    if(!flight41){
                        tile.repairs=pavement.Load(cell,this);
                        tile.aprons=aprons.Read(cell,apronPage);
                    }
                    tile.walkField=walks.Read(cell,walkPage);
                    tile.ground=groundwork?.Read(cell,groundPage);
                    if(!flight41){
                        tile.garden=gardens.Read(cell);
                        tile.paint=Neighborhood.DecodePaint(controls.Paint(cell,packet?.stripes.raw),cell,this,
                            packet?.stripes,packet?.terrain);
                    }
                    tile.instances=(JArray)meta[0];tile.signs=(JArray)meta[2];tile.roadIds=meta[3].ToObject<int[]>();Campus10.Seat(tile.instances);
                    foreach(var item in meta[1]){
                        var center=new Vector2((float)item[0],(float)item[1]);
                        var outline=Decode(item[5]);
                        // Only the fitted Village Park walls have surveyed approach
                        // geometry. The older 3515 shop also had 24 corners at this
                        // anchor, so distinguish the registered northern corner.
                        bool court=cell.y==-4&&outline.Length==26&&(
                            cell.x==0&&center.x==124.9f&&center.y==-474.8f||
                            cell.x==1&&center.x==152.4f&&center.y==-461.4f);
                        bool grove=cell.x==0&&cell.y==-3&&center.x==141.8f&&center.y==-406.5f&&
                            outline.Length==24&&Mathf.Abs(outline[0].x-137.63026f)<.001f&&
                            Mathf.Abs(outline[0].y+421.51578f)<.001f;
                        // Harvard Avenue has surveyed wall rings and separate, walkable entry stairs.
                        bool whitney=cell.x==4&&cell.y==7&&(
                            center.x==625.4f&&center.y==1069.3f&&outline.Length==24||
                            center.x==627f&&center.y==1037f&&outline.Length==18);
                        // Main Street wall rings stop at the surveyed porch edges.
                        bool junction=cell.x==3&&cell.y==11&&(
                            center.x==549.89f&&center.y==1612.64f&&outline.Length==10||
                            center.x==505.8f&&center.y==1607.35f&&outline.Length==18);
                        // Recess under the Cherry Lane wing, accessible from PWALK 2047.
                        bool ridge=cell.x==3&&cell.y==-10&&outline.Length==30&&
                            Mathf.Abs(center.x-486.00638f)<.002f&&Mathf.Abs(center.y+1344.31718f)<.002f;
                        // 4571 has nine surveyed changes of wall direction.
                        bool east=cell.x==4&&cell.y==-8&&outline.Length==9&&
                            Mathf.Abs(center.x-706.54404f)<.002f&&Mathf.Abs(center.y+1015.92849f)<.002f;
                        // 4591 has a recessed service stair at the back. Preserve
                        // its walkable recess and apply the player radius to the wall.
                        bool bend=cell.x==5&&cell.y==-8&&outline.Length==22&&
                            Mathf.Abs(center.x-725.79048f)<.002f&&Mathf.Abs(center.y+1126.45399f)<.002f;
                        tile.houses.Add(new Footprint{center=center,radiusAware=court||grove||whitney||junction||ridge||east||bend,
                            half=new Vector2((float)item[2],(float)item[3])*.5f,cos=Mathf.Cos((float)item[4]),
                            sin=Mathf.Sin((float)item[4]),poly=outline});
                    }
                    const int pitch=Pixels*Pixels*4;
                    tile.pixels=reuse??new byte[pitch];
                    if(tile.pixels.Length!=pitch)throw new InvalidDataException("Invalid tile page size");
                    for(int pos=0;pos<pitch;){
                        int n=br.Read(tile.pixels,pos,pitch-pos);
                        if(n==0)throw new EndOfStreamException("Truncated tile page");
                        pos+=n;
                    }
                    BackLane.MatchCourtPaving(tile);
                    OuterRoads.MatchPaving(tile);
                    if(flight41){
                        lake27?.Fill(tile,this,reuse,groundPage);
                        return tile;
                    }
                    if(groundSurvey)return tile;
                    int size=spec[2]-len-4-tile.pixels.Length;
                    if(size>0){
                        if(staging!=null&&!staging.Accepts(size))staging=null;
                        var mesh=staging?.Reserve(size)??new byte[size];
                        for(int pos=0;pos<size;){
                            int n=br.Read(mesh,pos,size-pos);
                            if(n==0)throw new EndOfStreamException("Truncated tile geometry");
                            pos+=n;
                        }
                        if(cell==PizzaFront.Cell){
                            var fitted=pizzaFront.Fit(mesh,size,false);
                            if(fitted!=mesh){
                                mesh=fitted;
                                size=mesh.Length;
                                if(staging!=null&&!staging.Accepts(size))staging=null;
                            }
                        }
                        tile.surfaces=Neighborhood.DecodeSurface(mesh,-3,size,staging,(v,n)=>Kerb17.Raise(v,n,this,cell));
                    }
                }
            }
            if(boltwood!=null&&cell==BoltwoodGarage.Cell){
                tile.paint=boltwood.CutPaint(tile.paint);
                if(tile.surfaces!=null)boltwood.CutOverlay(tile.surfaces);
                for(int j=tile.instances.Count-1;j>=0;j--){
                    var it=tile.instances[j];int model=(int)it[0];
                    if(model>=44&&model<50&&boltwood.Opening(new Vector2((float)it[1],(float)it[3]),2.6f))
                        tile.instances.RemoveAt(j);
                }
            }
            if(cell.x==-9&&cell.y==-1){
                // The dedicated garage occupies the existing mapped footprint.
                for(int j=tile.instances.Count-1;j>=0;j--){
                    var it=tile.instances[j];
                    if(Mathf.Abs((float)it[1]+1159.7f)<.05f&&Mathf.Abs((float)it[3]+137.6f)<.05f)
                        tile.instances.RemoveAt(j);
                }
            }
            foreach(int id in spans.buried){
                if(Array.IndexOf(tile.roadIds,id)<0)continue;
                tile.roadIds=Array.FindAll(tile.roadIds,v=>v!=id);
                var a=roads[id].points[0];var d=roads[id].points[1]-a;
                var dir=d.normalized;var origin=Origin(cell);
                // Restore the hillside beyond the end of the surface approach.
                for(int j=0;j<Pixels;j++)for(int i=0;i<Pixels;i++){
                    Vector2 p=origin+new Vector2(.25f+i*.5f,.25f+j*.5f);
                    float t=Vector2.Dot(p-a,dir);
                    if(t<=2.86f||t>d.magnitude+3.35f)continue;
                    var off=p-a-dir*t;
                    if(off.sqrMagnitude>11.3f)continue;
                    int k=(i+j*Pixels)*4;
                    tile.pixels[k]=128;tile.pixels[k+1]=142;tile.pixels[k+2]=76;
                }
            }
            lake27?.Fill(tile,this,reuse,groundPage);
            tile.bridges=spans.Prepare(tile);
            return tile;
        }
        // Candidate lists live with their own 144 m tile and are made by
        // the read job. A tree seed needs the closest few segments, even
        // when one of its roads runs for several kilometres.
        const int Divisions=6,Step=Size/Divisions;
        internal readonly struct Link {
            public readonly int road,end;
            public Link(int id,int i){road=id;end=i;}
        }
        static float Project(Vector2 p,Vector2 a,Vector2 ab)=>
            Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(ab.sqrMagnitude,.001f));
        internal void IndexRoads(Tile tile){
            int count=0;
            foreach(int id in tile.roadIds)count+=Math.Max(0,roads[id].points.Length-1);
            if(count<12)return;
            var indices=new Link[Divisions*Divisions][];
            var seed=Origin(tile.cell);
            var scratch=new float[count];
            var all=new Link[count];
            int k=0;
            foreach(int id in tile.roadIds)
                for(int i=1;i<roads[id].points.Length;i++)all[k++]=new Link(id,i);
            // Distance to a segment can change by at most the distance
            // moved. A segment more than TWO box radii behind at the centre
            // cannot win even in a corner. Round outward for float input
            // and the short-segment denominator in Project. Keep source
            // order so a tie at an intersection resolves exactly as before.
            const float margin=Step*1.415f+.25f;
            for(int j=0;j<Divisions;j++)for(int i=0;i<Divisions;i++){
                Vector2 p=seed+new Vector2(Step*(i+.5f),Step*(j+.5f));
                float best=float.PositiveInfinity;
                for(k=0;k<count;k++){
                    var link=all[k];var line=roads[link.road].points;
                    Vector2 a=line[link.end-1],ab=line[link.end]-a;
                    float d=(a+ab*Project(p,a,ab)-p).sqrMagnitude;
                    scratch[k]=d;if(d<best)best=d;
                }
                float cut=Mathf.Sqrt(best)+margin;cut*=cut;
                int n=0;
                for(k=0;k<count;k++)if(scratch[k]<=cut)n++;
                var kept=indices[j*Divisions+i]=new Link[n];
                n=0;
                for(k=0;k<count;k++)if(scratch[k]<=cut)kept[n++]=all[k];
            }
            tile.roadSearch=indices;
        }
        public Match Nearest(Tile tile,Vector2 p,Overpasses.Deck upper=null,bool layers=false){
            if(tile?.roadSearch!=null&&(!layers||spans.At(p)==null)){
                var local=p-Origin(tile.cell);
                if(local.x>=0&&local.y>=0&&local.x<Size&&local.y<Size){
                    int slot=(int)local.x/Step+Divisions*((int)local.y/Step);
                    float best=float.PositiveInfinity;
                    Link hit=default;Vector2 point=p;float t=0;
                    foreach(var link in tile.roadSearch[slot]){
                        var line=roads[link.road].points;
                        Vector2 a=line[link.end-1],ab=line[link.end]-a;
                        float along=Project(p,a,ab);
                        Vector2 q=a+ab*along;float d=(q-p).sqrMagnitude;
                        if(d>=best)continue;
                        best=d;hit=link;point=q;t=along;
                    }
                    var road=roads[hit.road];
                    return new Match{id=hit.road,point=point,distance=Mathf.Sqrt(best),type=road.type,name=road.name,
                        width=HalfWidth(road,hit.end,t),heading=Heading(road.points[hit.end]-road.points[hit.end-1])};
                }
            }
            return ScanRoads(tile,p,upper,layers);
        }
        // Keep the full scan for overpasses with deck filters, sparse
        // cells and tree seeds that straddle a tile boundary.
        internal Match ScanRoads(Tile tile, Vector2 p, Overpasses.Deck upper=null,bool layers=false)
        {
            var result=new Match{distance=float.PositiveInfinity,point=p,name=""};
            if(tile==null)return result;
            var crossing=layers?spans.At(p):null;
            foreach(int id in tile.roadIds){
                if(crossing!=null&&crossing.Lower(id)==(crossing==upper))continue;
                var r=roads[id];
                for(int i=1;i<r.points.Length;i++){
                    Vector2 a=r.points[i-1],ab=r.points[i]-a;
                    float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(ab.sqrMagnitude,.001f));
                    Vector2 q=a+ab*t;
                    float d=(q-p).sqrMagnitude;
                    if(d>=result.distance)continue;
                    result.distance=d;result.id=id;result.point=q;result.name=r.name;result.type=r.type;
                    result.width=HalfWidth(r,i,t);result.heading=Heading(ab);
                }
            }
            result.distance=Mathf.Sqrt(result.distance);
            return result;
        }
        public Vector2 Snap(Vector2 p)=>nodes[NearestNode(p)];
        int NearestNode(Vector2 p)
        {
            Vector2Int k=Cell(p);
            int best=-1; float score=float.PositiveInfinity;
            for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++){
                if(!nodeGrid.TryGetValue(k+new Vector2Int(i,j),out var ids))continue;
                foreach(int id in ids){
                    float d=(p-nodes[id]).sqrMagnitude;
                    if(d<score){score=d;best=id;}
                }
            }
            if(best<0)for(int i=0;i<nodes.Length;i++){
                float d=(p-nodes[i]).sqrMagnitude;
                if(d<score){score=d;best=i;}
            }
            return best;
        }
        public static float Length(IList<Vector2> path, Vector2 from, int start=0){
            float distance=0;
            for(int i=start;i<path.Count;i++){distance+=Vector2.Distance(from,path[i]);from=path[i];}
            return distance;
        }
        public Stop Pin(Vector2 point,string name)=>Pin(point,name,new Stop());
        internal Stop Pin(Vector2 point,string name,Stop pin){
            int a=NearestNode(point),b=a;
            Vector2 result=nodes[a];
            float best=float.PositiveInfinity;
            foreach(int n in links[a]){
                Vector2 span=nodes[n]-nodes[a];
                var q=nodes[a]+span*Mathf.Clamp01(Vector2.Dot(point-nodes[a],span)/Mathf.Max(.001f,span.sqrMagnitude));
                if((point-q).sqrMagnitude>=best)continue;
                best=(point-q).sqrMagnitude;result=q;b=n;
            }
            // A ramp may have a vertex much closer than either endpoint of
            // the through street. Compare the distance to the whole link.
            // Preserve the selected leg at a shared endpoint on exact ties.
            var cell=Cell(point);
            int radius=float.IsInfinity(best)?2:1+Mathf.FloorToInt(Mathf.Sqrt(best)/Size);
            radius=Mathf.Clamp(radius,1,8);
            for(int i=-radius;i<=radius;i++)for(int j=-radius;j<=radius;j++){
                if(!linksByCell.TryGetValue(cell+new Vector2Int(i,j),out var list))continue;
                foreach(var segment in list){
                    var m=nodes[segment.a];var d=nodes[segment.b]-m;
                    var q=m+d*Mathf.Clamp01(Vector2.Dot(point-m,d)/Mathf.Max(.001f,d.sqrMagnitude));
                    float distance=(point-q).sqrMagnitude;
                    if(distance+.00001f>=best)continue;
                    best=distance;result=q;a=segment.a;b=segment.b;
                }
            }
            if(banned.Contains((a,b)))(a,b)=(b,a);
            pin.position=result;pin.name=name;pin.area="Map pin";pin.heading=Heading(nodes[b]-nodes[a]);pin.a=a;pin.b=b;
            pin.note="This stop follows the nearest connected road. "+Pad16Hints.Either("{Secondary} on the map moves the pin.","On the map, {Click} sets or clears the pin.");
            return pin;
        }
        // Start on the nearest segment so long blocks never send the driver to the wrong end.
        public List<Vector2> Route(Vector2 p,int dest)=>Route(p,stops[dest]);
        public List<Vector2> Route(Vector2 p,Stop goal,Overpasses.Deck upper=null)=>Route(p,goal,upper,null);
        // A short, repeatedly replanned pursuit can reuse its search and path storage.
        internal sealed class RouteWork {
            internal const int Limit=256;
            internal readonly Stop pin=new Stop();
            internal readonly Dictionary<int,float> cost=new(Limit);
            internal readonly Dictionary<int,int> parent=new(Limit);
            internal readonly List<(float f,int n)> queue=new(Limit);
            internal readonly List<Vector2> path=new(Limit),bends=new(Limit);
        }
        internal List<Vector2> Route(Vector2 p,Stop goal,Overpasses.Deck upper,RouteWork work)
        {
            // A shop pin stays on the street centerline. End the trip in
            // the right-hand travel lane of the edge actually used by A*.
            // The nearest valid route can approach from either end.
            // The shared vehicle line around wall 1110 is also needed for
            // an arbitrary destination on the bend. Preserve the map pin.
            bool courtPin=edges.TryGetValue((goal.a,goal.b),out int goalRoad)&&goalRoad==3438;
            Vector2 EndPoint(int from,int to){
                if(!(goal.laneStop||courtPin)||!edges.TryGetValue((from,to),out int road))return goal.position;
                Vector2 dir=(nodes[to]-nodes[from]).normalized;
                return LanePoint(road,goal.position,dir);
            }
            var cost=work?.cost??new Dictionary<int,float>();
            var parent=work?.parent??new Dictionary<int,int>();
            var pending=work==null?new SortedSet<(float f,int n)>():null;
            var queue=work?.queue;
            var path=work?.path??new List<Vector2>();
            cost.Clear();parent.Clear();queue?.Clear();path.Clear();
            void Push(int n,float g,int via){
                if(cost.TryGetValue(n,out var old)&&old<=g)return;
                if(work!=null&&(cost.Count>=RouteWork.Limit||queue.Count>=RouteWork.Limit))return;
                cost[n]=g;parent[n]=via;
                var key=(g+Vector2.Distance(nodes[n],goal.position),n);
                if(queue==null)pending.Add(key);
                else{
                    int at=queue.BinarySearch(key);
                    if(at<0)queue.Insert(~at,key);
                }
            }
            int start=NearestNode(p),u=start,v=start;
            float best=float.PositiveInfinity;
            var point=nodes[start];
            var baseCell=Cell(p);
            var level=spans.At(p);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                if(!linksByCell.TryGetValue(baseCell+new Vector2Int(i,j),out var nearby))continue;
                foreach(var (a,b) in nearby){
                    if(level!=null&&edges.TryGetValue((a,b),out int at)&&level.Lower(at)==(level==upper))continue;
                    var span=nodes[b]-nodes[a];
                    Vector2 q=nodes[a]+span*Mathf.Clamp01(Vector2.Dot(p-nodes[a],span)/Mathf.Max(.001f,span.sqrMagnitude));
                    if((q-p).sqrMagnitude>=best)continue;
                    best=(q-p).sqrMagnitude;u=a;v=b;point=q;
                }
            }
            if((u==goal.a&&v==goal.b)||(v==goal.a&&u==goal.b)){
                bool along=Vector2.Dot(goal.position-point,nodes[v]-nodes[u])>=0;
                if(!banned.Contains(along?(u,v):(v,u))){
                    var last=along?EndPoint(u,v):EndPoint(v,u);
                    if(!goal.laneStop&&!courtPin)path.Add(point);
                    path.Add(last);return path;
                }
            }
            if(!banned.Contains((v,u))||Vector2.Distance(point,nodes[u])<.1f)Push(u,Vector2.Distance(point,nodes[u]),-1);
            if(!banned.Contains((u,v))||Vector2.Distance(point,nodes[v])<.1f)Push(v,Vector2.Distance(point,nodes[v]),-1);
            while((queue?.Count??pending.Count)>0){
                var head=queue==null?pending.Min:queue[0];
                if(queue==null)pending.Remove(head);else queue.RemoveAt(0);
                int id=head.n;
                if(id==goal.a&&!banned.Contains((goal.a,goal.b))||id==goal.b&&!banned.Contains((goal.b,goal.a))){
                    var last=EndPoint(id,id==goal.a?goal.b:goal.a);
                    path.Add(last);
                    // Offset the guided path into the travel lane. The road
                    // database and the selected destination stay on centerlines.
                    int end=id==goal.a?goal.b:goal.a;
                    bool leftAtPleasant=false;
                    while(id!=-1){
                        int from=parent[id];
                        var delta=(nodes[end]-nodes[id]).normalized;
                        var approach=from==-1?delta:(nodes[id]-nodes[from]).normalized;
                        float width=edges.TryGetValue((id,end),out int road)?RightLane(road,nodes[id],delta.x):0;
                        int prev=-1;
                        if(from!=-1&&edges.TryGetValue((from,id),out prev))width=(width+RightLane(prev,nodes[id],approach.x))*.5f;
                        if(prev==637&&road==600)leftAtPleasant=true;
                        var axis=(delta+approach).normalized;
                        var q=nodes[id]+new Vector2(-axis.y,axis.x)*width;
                        if(OnMain(road)&&(OnMain(prev)||from==-1)){
                            q=LanePoint(road,nodes[id],delta,leftAtPleasant);
                        }
                        if((q-last).sqrMagnitude>2.1f&&(q-point).sqrMagnitude>2.1f)path.Add(q);
                        end=id;id=from;
                    }
                    if((p-point).sqrMagnitude>12)path.Add(point);
                    path.Reverse();parking17?.Bend(path,work?.bends);return path;
                }
                foreach(int next in links[id]){
                    if(banned.Contains((id,next)))continue;
                    // The service drive by Triangle crosses the red median
                    // to reach the lot. Avoid using this as a U-turn instead
                    // of circulating. Keep the edge available to lot pins.
                    bool median=edges.TryGetValue((id,next),out int segment)&&segment==805&&
                        nodes[id].x<=-342.88f&&nodes[next].x<=-342.88f;
                    float penalty=median&&goal.a!=id&&goal.b!=id?115f:0;
                    Push(next,cost[id]+Vector2.Distance(nodes[id],nodes[next])+penalty,id);
                }
            }
            return path;
        }
    }
}
