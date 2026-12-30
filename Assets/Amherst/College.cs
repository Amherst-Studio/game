using System;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // Both rooflines remain in place through cell changes. Only small
        // details (joinery, lamp posts, paving) leave the scene at distance.
        readonly GameObject[] collegeLayers=new GameObject[5];
        readonly Mesh[] collegeMeshes=new Mesh[5];
        // The two narrow bridges have no road links. Walkers need a
        // continuous deck across the water mask. Cars stay on shore.
        float[][] pondLinks,pondStations;
        float islandLevel;
        WorldData.Footprint pondIsland;
        void ReadCrossing(Newtonsoft.Json.Linq.JToken data){
            pondLinks=data["links"].ToObject<float[][]>();
            pondStations=data["stations"].ToObject<float[][]>();
            islandLevel=(float)data["level"];
            var plan=data["bank"].ToObject<float[][]>();
            pondIsland=new WorldData.Footprint{center=new Vector2(-946,173),half=new Vector2(12,7),cos=1,
                poly=Array.ConvertAll(plan,t=>new Vector2(t[0],t[1]))};
        }
        public static bool AtFootbridge(Vector2 p)=>p.x> -966&&p.x< -924&&p.y>164&&p.y<181;
        // -1 outside, 0 on walking surface, 1 rail or island edge.
        public int BridgeFloor(Vector2 p,float margin,out float y){
            y=0;
            if(!AtFootbridge(p))return -1;
            bool rail=false;
            foreach(var row in pondLinks){
                var a=new Vector2(row[0],row[1]);
                var d=new Vector2(row[3]-a.x,row[4]-a.y);
                float t=Vector2.Dot(p-a,d)/d.sqrMagnitude;
                if(t<-.032f||t>1.032f)continue;
                float cross=Vector2.Distance(p,a+t*d);
                if(cross>row[6]+.4f)continue;
                if(cross<=row[6]-margin){
                    y=Mathf.Lerp(row[2],row[5],t);
                    return 0;
                }
                rail=true;
            }
            if(pondIsland.Contains(p,0)){
                y=islandLevel-.037f;
                for(int j=1;j<pondStations.Length;j++){
                    var a=new Vector2(pondStations[j-1][0],pondStations[j-1][1]);
                    var b=new Vector2(pondStations[j][0],pondStations[j][1])-a;
                    if((a+Mathf.Clamp01(Vector2.Dot(p-a,b)/b.sqrMagnitude)*b-p).sqrMagnitude<1.16f)y=islandLevel;
                }
                return 0;
            }
            return rail?1:-1;
        }
        float[][] campusTrees;
        void PlantCollege(Block block){
            var cell=block.tile.cell;
            if(cell.x< -8||cell.x> -7||cell.y< -1||cell.y>1)return;
            foreach(var t in campusTrees){
                var p=new Vector2(t[0],t[1]);
                if(WorldData.Cell(p)!=cell)continue;
                int id=(int)t[4];
                block.Add(id+6,Matrix4x4.TRS(new Vector3(t[0],t[6]-.145f,-t[1]),
                    Quaternion.Euler(0,t[5],0),new Vector3(t[3],(t[2]+.145f)/Canopy.Heights[id],t[3])));
            }
        }
        // The survey marks the pond walks as concrete. Keep the joints continuous through forks.
        void View133CollegeWalks(SurfaceBuffers b){
            var concrete=b.groups[6];
            var scored=b.groups[12];
#if AMHERST_TESTS
            var target=Campus124Library+new Vector2(34,0);
#endif
            int keep=0;
            for(int i=0;i<concrete.Count;i+=3){
                bool walk=b.normals[concrete[i]].y>.95f;
#if AMHERST_TESTS
                if(walk){
                    var p=(b.vertices[concrete[i]]+b.vertices[concrete[i+1]]+b.vertices[concrete[i+2]])/3;
                    var at=new Vector2(p.x,-p.z);
                    if((at-target).sqrMagnitude<(view133Walk-target).sqrMagnitude)view133Walk=at;
                    view133Walks++;
                }
#endif
                for(int j=i;j<i+3;j++){
                    int v=concrete[j];
                    if(!walk){concrete[keep++]=v;continue;}
                    var p=b.vertices[v];
                    b.uv[v]=new Vector2(p.x,-p.z)/3.6f;
                    scored.Add(v);
                }
            }
            concrete.RemoveRange(keep,concrete.Count-keep);
            if(scored.Count!=0)b.groupCount=Math.Max(b.groupCount,13);
        }
        void LoadCollege(){
            var garden=Resources.Load<TextAsset>("CollegeTrees");
            var plan=Newtonsoft.Json.Linq.JObject.Parse(garden.text);
            campusTrees=plan["trees"].ToObject<float[][]>();
            ReadCrossing(plan["foot"]);
            Resources.UnloadAsset(garden);
            var asset=Resources.Load<TextAsset>("College");
            Data.groundwork?.ModelledWalks(asset.bytes);
            string[] names={"W. E. B. Du Bois Library","Old Chapel","Pond walks and masonry details","Bromery Center for the Arts"};
            using(var input=new BinaryReader(new MemoryStream(asset.bytes))){
                for(int i=0;i<names.Length;i++){
                    var buffers=DecodeSurface(input.ReadBytes(input.ReadInt32()),-3);
                    if(i==2)View133CollegeWalks(buffers);
                    collegeLayers[i]=MakeLandmark(transform,names[i],buffers,out collegeMeshes[i],out _);
                }
                if(input.BaseStream.Position!=input.BaseStream.Length)throw new InvalidDataException("College model length");
            }
            Resources.UnloadAsset(asset);
            var garage=DecodeSurface(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Amherst","garage.bin")),-3);
            collegeLayers[4]=MakeLandmark(transform,"Campus Center Parking Garage",garage,out collegeMeshes[4],out _);
            LoadCampus10();
        }
        // The roof is a closed exterior set. Submit parked car instances
        // directly so that neither a ground collider nor a second tile is
        // created on the service street below the deck.
        static readonly Vector2 GarageCenter=new Vector2(-1159.7f,-137.6f);
        const float GarageYaw=-.3f;
        readonly Matrix4x4[] deckCars=PlanGarageCars();
        static Matrix4x4[] PlanGarageCars(){
            var rows=new System.Collections.Generic.List<Matrix4x4>();
            var rng=new System.Random(1984);
            float c=Mathf.Cos(GarageYaw),s=Mathf.Sin(GarageYaw);
            for(int side=-1;side<=1;side+=2)for(int i=0;i<23;i++)for(int row=0;row<=1;row++){
                float x=-29.7f+i*2.7f,z=side*(row==0?24.44f:4.1f);
                if(row==0&&side<0&&x>18||row==1&&Mathf.Abs(x)>26||rng.Next(100)>=52)continue;
                float yaw=GarageYaw+(rng.Next(2)==1?Mathf.PI:0)+.032f*((float)rng.NextDouble()-.5f);
                var p=new Vector3(GarageCenter.x+x*c-z*s,-18.195f,-GarageCenter.y-x*s-z*c);
                rows.Add(Matrix4x4.TRS(p,Quaternion.Euler(0,yaw*Mathf.Rad2Deg,0),Vector3.one));
            }
            return rows.ToArray();
        }
        void DrawGarageParking(Vector3 eye){
            if(eye.y< -26||Mathf.Abs(eye.x-GarageCenter.x)>550||Mathf.Abs(eye.z+GarageCenter.y)>550)return;
            for(int i=0;i<deckCars.Length;i++)Parked((i*7+i/4)%12,deckCars[i],eye);
        }
        float GarageWalk(Vector2 p){
            if(p.x< -1280||p.x> -1128||p.y< -194||p.y> -130)return 0;
            var delta=p-GarageCenter;
            float u=delta.x*.9553365f-delta.y*.2955202f;
            if(u< -102||u>23.55f)return 0;
            var approach=p.x< -1173?919:2682;
            var pts=Data.roads[approach].points;
            float best=100;
            for(int i=1;i<pts.Length;i++){
                var f=pts[i]-pts[i-1];
                Vector2 d=p-pts[i-1];
                var sep=d-f*Mathf.Clamp01(Vector2.Dot(d,f)/Mathf.Max(.001f,f.sqrMagnitude));
                if(sep.sqrMagnitude<best*best)best=Mathf.Sign(sep.y)*sep.magnitude;
            }
            if(best>0&&u> -38.9f&&u< -23.5f||best<0&&u> -8)return 0;
            if(Mathf.Abs(best)<4.35f||Mathf.Abs(best)>(best>0&&u> -25?4.53f:6.23f))return 0;
            float flat=Mathf.Min(Mathf.Abs(u+37.2f)-1.84f,Mathf.Abs(u+30.3f)-6.6f);
            return best<0&&u> -34?.117f:.028f+.092f*Mathf.Clamp01(flat/1.42f);
        }
        void CollegeRange(Vector2 player){
            float d=(player-new Vector2(-1050,55)).sqrMagnitude;
            for(int i=0;i<collegeLayers.Length;i++){
                // The record models of the library, the chapel and the arts centre take over from the old set.
                if(i!=2&&i!=4&&fabric!=null&&fabric.Covers(i==0?new Vector2(-1089.15f,20.68f):i==1?new Vector2(-1067.56f,113):new Vector2(-893.8f,184.2f))){
                    if(collegeLayers[i].activeSelf)collegeLayers[i].SetActive(false);
                    continue;
                }
                float range=i==0?5250:(i==1||i==3)?2350:i==4?(collegeLayers[i].activeSelf?1170:1100):collegeLayers[i].activeSelf?590:540;
                if(collegeLayers[i].activeSelf!=(d<range*range))collegeLayers[i].SetActive(d<range*range);
            }
        }
    }
}
