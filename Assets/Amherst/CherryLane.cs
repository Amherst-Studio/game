using System;
using UnityEngine;
using Newtonsoft.Json.Linq;
namespace Amherst {
    public sealed partial class Neighborhood {
        // The tree heights describe crowns in the 2015 point cloud. Species,
        // branch structure and understory are original, seeded artwork.
        static readonly Vector2 LoopCenter=new Vector2(681.45f,-1073.5f);
        static bool InsideIsland(Vector2 p)=>(p-LoopCenter).sqrMagnitude<30.5f*30.5f;
        float[][] loopTrees,driveCars,gardens,orchard;
        Texture2D yardSurface;
        byte[] yardBeds;
        float[][] yardTrees;
        WorldData.Footprint[] yardRails,platforms;
        float[] elevations;
        Vector2[] terrace,cover;
        float courtGrade;
        static Vector2[] Ring(JToken json){
            var rows=json.ToObject<float[][]>();
            return Array.ConvertAll(rows,row=>new Vector2(row[0],row[1]));
        }
        static bool InsideRing(Vector2[] ring,Vector2 point){
            bool hit=false;
            for(int i=0,j=ring.Length-1;i<ring.Length;j=i++){
                var a=ring[i];var b=ring[j];
                if((a.y>point.y)!=(b.y>point.y)&&point.x<(b.x-a.x)*(point.y-a.y)/(b.y-a.y)+a.x)hit=!hit;
            }
            return hit;
        }
        void ReadOutdoorLots(JToken lots){
            WorldData.Footprint Box(float[] a)=>new WorldData.Footprint{
                center=new Vector2(a[0],a[1]),half=new Vector2(a[2],a[3]),
                cos=Mathf.Cos(a[4]),sin=Mathf.Sin(a[4]),poly=Array.Empty<Vector2>()};
            var steps=lots["floors"].ToObject<float[][]>();
            platforms=Array.ConvertAll(steps,Box);
            elevations=Array.ConvertAll(steps,a=>a[5]);
            yardRails=Array.ConvertAll(lots["rails"].ToObject<float[][]>(),Box);
            yardTrees=lots["trees"].ToObject<float[][]>();
            terrace=Ring(lots["court"]["outer"]);
            cover=Ring(lots["court"]["cover"]);
            courtGrade=(float)lots["court"]["y"];
        }
        static bool InCourt(Vector2 p)=>p.x>643&&p.x<670&&p.y> -1162&&p.y< -1136;
        static bool InYards(Vector2 p)=>p.x>566&&p.x<766&&p.y> -1173&&p.y< -990;
        float YardFloor(Vector2 p,float top){
            if(!InYards(p)||platforms==null)return top;
            if(InCourt(p)&&InsideRing(terrace,p))top=Mathf.Max(top,courtGrade);
            for(int i=0;i<platforms.Length;i++)
                if(platforms[i].Contains(p,.007f))top=Mathf.Max(top,elevations[i]);
            return top;
        }
        bool YardBarrier(Vector2 p,float margin){
            if(!InYards(p)||yardRails==null)return false;
            if(InCourt(p)){
                if(InsideRing(cover,p))return true;
                for(int i=0,j=cover.Length-1;i<cover.Length;j=i++){
                    var v=cover[i]-cover[j];var d=p-cover[j];
                    var edge=d-v*Mathf.Clamp01(Vector2.Dot(v,d)/v.sqrMagnitude);
                    if(edge.sqrMagnitude<margin*margin)return true;
                }
            }
            foreach(var rail in yardRails)if(rail.Contains(p,margin))return true;
            if(margin>.6f)foreach(var slab in platforms)if(slab.Contains(p,margin))return true;
            return false;
        }
        static bool FittedLots(Vector2 p)=>p.x>570&&p.x<758&&p.y> -1162&&p.y< -995;
        void OuterTrees(Block b){
            var cell=b.tile.cell;
            if(cell.x<3||cell.x>5||cell.y< -9||cell.y> -7)return;
            // Positions follow crown maxima. Vary species and branch azimuth,
            // keeping the same poses independently of loading order.
            for(int j=0;j<orchard.Length;j++){
                var v=orchard[j];
                var p=new Vector2(v[0],v[1]);
                if(WorldData.Cell(p)!=cell)continue;
                bool pine=(p.x>678&&p.x<690&&p.y> -1030)||j%11==4;
                int id=pine?15+j%3:(j*13+7)%15;
                float width=Mathf.Clamp(.21f+v[2]*(pine?.038f:.05f),.47f,1.67f);
                var scale=new Vector3(width,(v[2]+.19f)/Canopy.Heights[id],width);
                b.Add(6+id,Matrix4x4.TRS(Data.World(p,-.19f),Quaternion.Euler(0,(j*137.50776f)%360,0),scale));
                if(v[2]>6)b.tile.houses.Add(new WorldData.Footprint{center=p,half=Vector2.one*(width*.221f),
                    cos=1,poly=Array.Empty<Vector2>()});
            }
        }
        void ReadGreen(){
            var file=Resources.Load<TextAsset>("LoopPlants");
            var data=JObject.Parse(file.text);
            ReadOutdoorLots(data["lots"]);
            orchard=data["orchard"].ToObject<float[][]>();
            loopTrees=data["crowns"].ToObject<float[][]>();
            gardens=data["plantings"].ToObject<float[][]>();
            driveCars=data["cars"].ToObject<float[][]>();
            Resources.UnloadAsset(file);
            file=Resources.Load<TextAsset>("YardSurface");
            yardSurface=new Texture2D(864,768,TextureFormat.RGBA32,false,true){
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
            };
            yardBeds=HearthYard(file.bytes);yardSurface.LoadRawTextureData(yardBeds);yardSurface.Apply(false,true);
            groundMix.SetTexture("_Yard",yardSurface);
            Resources.UnloadAsset(file);
        }
        internal bool HasYardTrunk(Vector2 p){
            if(!active.TryGetValue(WorldData.Cell(p),out var b))return false;
            foreach(var tree in b.grove){
                var m=tree.pose;
                if(!tree.yardRoot||tree.brushRange>0||Mathf.Abs(m.m03-p.x)>=.01f||Mathf.Abs(m.m23+p.y)>=.01f)continue;
                Debug.Log($"AMHERST trunk {p} species {tree.species} scale {m.m11:F3} top {m.m11*Canopy.Heights[tree.species]-.095f:F2}");
                return true;
            }
            return false;
        }
        void PlantGreen(Block b){
            var cell=b.tile.cell;
            if(cell.x>=3&&cell.x<=5&&cell.y>=-9&&cell.y<=-7)foreach(var row in gardens){
                var p=new Vector2(row[1],row[3]);
                if(WorldData.Cell(p)!=cell)continue;
                b.Add((int)row[0],Matrix4x4.TRS(new Vector3(p.x,row[2],-p.y),
                    Quaternion.Euler(0,row[4]*Mathf.Rad2Deg,0),new Vector3(row[5],row[6],row[7])));
            }
            if(cell.y==-8&&cell.x>=4&&cell.x<=5)foreach(var tree in yardTrees){
                var p=new Vector2(tree[1],tree[2]);
                if(WorldData.Cell(p)!=cell)continue;
                int kind=(int)tree[4];float w=.15f+tree[3]*.052f;
                var scale=new Vector3(w,(tree[3]+.095f)/Canopy.Heights[kind],w);
                var pose=Matrix4x4.TRS(Data.World(p,-.095f),Quaternion.Euler(0,tree[0]%137*2,0),scale);
                b.grove.Add(new Tree(6+kind,pose,yardRoot:true));
                b.tile.houses.Add(new WorldData.Footprint{center=p,half=Vector2.one*(w*.235f),cos=1,poly=Array.Empty<Vector2>()});
            }
            if(cell.y!=-8||cell.x<4||cell.x>5)return;
            foreach(var row in driveCars){
                var p=new Vector2(row[1],row[2]);
                if(WorldData.Cell(p)!=cell)continue;
                int id=(int)row[0];float yaw=row[3];
                b.Add(id,Matrix4x4.TRS(Data.World(p,.012f),Data.Orientation(p,yaw),Vector3.one));
                b.tile.houses.Add(new WorldData.Footprint{center=p,half=new Vector2(1,id==47?2.53f:2.43f),
                    sin=Mathf.Sin(yaw),cos=Mathf.Cos(yaw),poly=Array.Empty<Vector2>()});
            }
            if(cell!=WorldData.Cell(LoopCenter))return;
            var rng=new System.Random(53891);
            float R()=>(float)rng.NextDouble();
            foreach(var tree in loopTrees){
                var p=new Vector2(tree[0],tree[1]);
                bool pine=p.x>679&&p.y> -1078&&R()<.69f;
                int kind=pine?15+rng.Next(3):rng.Next(15);
                float breadth=Mathf.Clamp(.19f+tree[2]*.045f,.47f,1.28f);
                var scale=new Vector3(breadth,(tree[2]+.18f)/Canopy.Heights[kind],breadth);
                b.Add(kind+6,Matrix4x4.TRS(Data.World(p,-.18f),Quaternion.Euler(0,R()*360,0),scale));
                if(tree[2]>7)b.tile.houses.Add(new WorldData.Footprint{center=p,half=Vector2.one*(breadth*.23f),
                        cos=1,poly=Array.Empty<Vector2>()});
            }
            for(int i=0;i<104;i++){
                float angle=R()*Mathf.PI*2,r=9+R()*16.9f;
                var p=LoopCenter+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*r;
                float spread=.14f+.25f*R();
                var scale=new Vector3(spread,.081f+.154f*R(),spread);
                b.Add(6+rng.Next(3),Matrix4x4.TRS(Data.World(p,-.14f),Quaternion.Euler(0,360*R(),0),scale));
            }
        }
    }
}
