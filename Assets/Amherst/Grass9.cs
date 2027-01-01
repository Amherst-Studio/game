using System;
#if UNITY_EDITOR
using System.Collections.Generic;
#endif
using UnityEngine;

// Placement for Grass18 and Under18 on lawns, verges, meadows and woodland floors.
namespace Amherst {
    public sealed partial class Neighborhood {
        const int Grass9Mown=0,Grass9Verge=1,Grass9Field=2,Grass9Woods=3;
        internal float grass9Late=1e9f;              // nearest patch still unbuilt, metres
        int grass9Waiting;

#if UNITY_EDITOR
        sealed class Grass9Builder {
            internal readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();
            internal readonly List<Vector2> uv=new List<Vector2>(),root=new List<Vector2>(),side=new List<Vector2>();
            internal readonly List<Color> data=new List<Color>();
            internal readonly List<int> tri=new List<int>();
            internal int Add(Vector3 p,Vector3 normal,float kind,float t,Vector2 at,Vector2 half,Color c){
                v.Add(p);n.Add(normal);uv.Add(new Vector2(kind,t));root.Add(at);side.Add(half);data.Add(c);return v.Count-1;
            }
        }
#endif

        // ------------------------------------------------------------ patches
        // May a blade be rooted here?
        bool Grass9Clear(Block block,Vector2Int cell,Vector2 p,bool road,float margin){
            var tile=block.tile;
            var local=p-WorldData.Origin(cell);
            Color32 c=tile.At(p);
            if(c.b>c.r*1.65f||RiverOpening(p)||Data.lakes.Nearby(cell)&&Data.lakes.Distance(p)>-.6f||Data.lake27!=null&&Data.lake27.Bare(p))return false;
            if(YardPaved(tile,p,local,margin,road)||YardHouse(p,margin+.02f))return false;
            if(host!=null&&host.Shelter28Covers(p,margin+.45f))return false;     // no grass or ferns up through its floor
            if(Homecoming.DealerLot330(p,margin)==2)return false;               // nothing grows under display cars, bays or counter
            foreach(var t in nearTrunks)if((t.p-p).sqrMagnitude<t.girth*t.girth)return false;
            // Never within a road's width, whatever the page paints there.
            if(road){var near=Data.Nearest(tile,p);if(near.distance<near.width+Mathf.Max(margin,.14f)+.08f)return false;}
            var at=YardPoint(p,out _);
            return !YardFloored(p,at.y)&&!YardBed(block,p,local)&&!Swim21Surface(p,out _);
        }
        bool Grass9Corner(Block block,Vector2Int cell,Vector2 lo,int i,int j,bool road){
            int k=j*9+i;
            if(grass9Grid[k]==0)grass9Grid[k]=Grass9Clear(block,cell,lo+new Vector2(i,j)*.5f,road,.08f)?(byte)1:(byte)2;
            return grass9Grid[k]==1;
        }
        float Verge17(WorldData.Tile tile,Vector2 p){var near=Data.Nearest(tile,p);return near.distance-near.width;}
        // Which of the four looks belongs at a point.
        int Grass9Kind(WorldData.Tile tile,Vector2 p,bool road,bool homely,bool open){
            // Keep dealer lots mown even where the land cover reads meadow, woods or scrub.
            if(Homecoming.DealerLot330(p)!=0)return Grass9Mown;
            Color32 c=tile.At(p);
            if(c.a==9||c.a==10||c.a==13)return homely?Grass9Mown:Grass9Woods;
            if(c.a==12||c.a==14)return Grass9Verge;
            if(Campus10.Lawn(Data,p))return Grass9Mown;
            float wander=Mathf.PerlinNoise(p.x*.31f+11,p.y*.31f+5);
            if(road){
                // In town somebody mows up to the kerb; the wide rough strip belongs to country roads.
                float gap=Verge17(tile,p);bool kept=homely||!open;
                if(gap<(kept?.12f:2.2f)+wander*(kept?.3f:2.2f))return Grass9Verge;
            }
            // The field can straddle a district boundary. Follow the original
            // half-metre farm fill and C-CAP cover, keeping the verge, lawns,
            // near-house buffer and maintained playing fields clear.
            if(!homely&&tile.fields!=null&&(RuralGround.Cultivated(c)||RuralGround.Pasture(c))&&!MownField(p))
                return Grass9Field;
            // Open country is meadow, in broad stands with rough grass between.
            if(open&&!MownField(p))return Mathf.PerlinNoise(p.x*.045f+61,p.y*.045f+23)>.22f?Grass9Field:Grass9Verge;
            // A rough strip where nobody lives near.
            return !homely&&wander>.66f?Grass9Verge:Grass9Mown;
        }
        // Gathers the houses about a square for Grass9Look, and says whether this is open country.
        bool Grass9Around(Vector2Int cell,Vector2 centre){
            // Houses about: lawns are mown near them, open country is not.
            grass9Houses.Clear();
            for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){
                if(!active.TryGetValue(cell+new Vector2Int(i,j),out var other))continue;
                var list=other.tile.houses;
                for(int k=0;k<list.Count;k++)if((list[k].center-centre).sqrMagnitude<52*52)grass9Houses.Add(list[k].center);
            }
            var district=Homecoming.Game!=null?Homecoming.Game.DistrictOf(centre):Valley.District.Residential;
            return district==Valley.District.Rural||district==Valley.District.Woods||district==Valley.District.Waterside;
        }
        (Block block,Vector2 lo,Vector2 centre,float gap,Vector2 outward,bool wild) PlantSquare18(Vector2Int key,Vector2Int cell){
            var block=active[cell];
            var tile=block.tile;
            var lo=(Vector2)key*4;var hi=lo+Vector2.one*4;var centre=lo+Vector2.one*2;
            GatherSolid(cell,lo,hi);
            GatherTrunks(centre);
            var nearest=Data.Nearest(tile,centre);
            return (block,lo,centre,nearest.distance-nearest.width,(centre-nearest.point).normalized,Grass9Around(cell,centre));
        }
        // The kind at a point, once Grass9Around has gathered the houses. The undergrowth asks the same (Under18.cs).
        int Grass9Look(WorldData.Tile tile,Vector2 p,bool road,bool wild){
            float house=1e9f;
            var grass9Houses=Near21.homes;
            for(int i=0;i<grass9Houses.Count;i++)house=Mathf.Min(house,(grass9Houses[i]-p).sqrMagnitude);
            // Ragged boundaries: a meadow does not stop on a ruled line.
            float ragged=(Mathf.PerlinNoise(p.x*.17f+3,p.y*.17f+9)-.5f)*16+(Valley.Hash01(p.x,p.y,73)-.5f)*5;
            float far=Mathf.Sqrt(house)+ragged;
            return Grass9Kind(tile,p,road,far<22,wild&&far>24);
        }
        Matrix4x4 Grass9Frame(WorldData.Tile tile,Vector2 p,float size,bool road,bool wild,out int kind,out int hash){
            kind=Grass9Look(tile,p,road,wild);
            hash=(int)(Valley.Hash01(p.x,p.y,71)*95.999f);
            // Short right against walls and trunks.
            bool edge=YardHouse(p,size*.5f+.3f);
            if(!edge)foreach(var t in nearTrunks)if((t.p-p).sqrMagnitude<(t.girth+size*.5f+.2f)*(t.girth+size*.5f+.2f)){edge=true;break;}
            var at=YardPoint(p,out var normal);
            float high=edge?(kind==Grass9Field?.3f:.55f):1;
            // Tallest right behind the curb, where no mower gets: the street ends at a soft wall.
            if(road&&kind==Grass9Verge)high*=1+.55f*Mathf.Clamp01(1.4f-Verge17(tile,p));
            if(kind==Grass9Field){
                high*=.55f+.9f*Mathf.PerlinNoise(p.x*.13f+27,p.y*.13f+1);
                // Long, irregular stands in grassland, away from clipped verges.
                // Sample in map metres so the pattern continues across cells.
                if(!edge&&RuralGround.Pasture(tile.At(p)))
                    high*=1.08f+.46f*Mathf.SmoothStep(0,1,Mathf.PerlinNoise(p.x*.046f+72,p.y*.037f+11));
            }
            var m=Matrix4x4.TRS(at,Quaternion.Euler(0,90*(hash/24),0),new Vector3(1,high,1));
            // Sheared to the slope, so blades stay upright with their roots on the ground.
            float gx=-normal.x/normal.y,gz=-normal.z/normal.y;
            m.m10=gx*m.m00+gz*m.m20;m.m12=gx*m.m02+gz*m.m22;
            return m;
        }

        void Grass9Globals(){
            var feet=Valley.PlayerPos;
            Shader.SetGlobalVector("_Grass9Feet",new Vector4(feet.x,feet.y,feet.z,Valley.OnFoot?.6f:0));
            var forward=Valley.CarRot*Vector3.forward;
            var f=new Vector2(forward.x,forward.z).normalized;
            var car=Valley.CarPos;
            Shader.SetGlobalVector("_Grass9Car",new Vector4(car.x,car.z,f.x,f.y));
            Shader.SetGlobalVector("_Grass9CarSize",new Vector4(2.25f,.98f,car.y,1));
        }
    }
}
