using System.Collections.Generic;
using UnityEngine;

namespace Amherst {
    internal sealed partial class KerbsideProps {
        internal bool FrontSolid22(Vector2 p)=>Solid(p);
        internal bool FrontReady22(Vector2Int key)=>cells.TryGetValue(key,out var c)&&c.done&&c.floors;
    }

    public sealed partial class Neighborhood {
        const byte FrontPlaced22=255,FrontRejected22=254;
        // For the furniture test, reuse the kerbside raster and the actual placed
        // list (including the town's permanent cafe sets and sandwich boards).
        List<KerbsideProps.Hit> frontHits22;
        static Vector2 FrontMap22(Vector3 p)=>new Vector2(p.x,-p.z);
        static Vector2 FrontHalf22(in FrontSite22 s){
            switch(s.kind){
                case FrontKind22.Laundry:return new Vector2(1.51f,.26f);
                case FrontKind22.Rake:return new Vector2(.84f,.58f);
                case FrontKind22.Table:return new Vector2(.75f,.36f);
                case FrontKind22.Board:return new Vector2(.39f,.39f);
                case FrontKind22.Workshop:return new Vector2(.94f,.38f);
                case FrontKind22.Drive:
                    var car=Cars18.Body(FrontCar22(s));
                    return new Vector2(car.width+.14f,car.length+.08f);
                default:return new Vector2(.28f,.37f);
            }
        }
        static int FrontCar22(in FrontSite22 s)=>s.roll<.46f?Cars18.Hatchback:s.roll<.82f?Cars18.Sedan:Cars18.Wagon;

        // One candidate per draw. All retries are fixed offsets from the original
        // anchor, so stream order and frame rate never consume a random sequence.
        bool FrontPlace22(ref FrontSite22 s,List<FrontSite22> page){
            var f=FrontMap22(s.face);
            var r=new Vector2(-f.y,f.x);
            float hand=(s.roll<.5f?-1:1)*(s.attempt%2==0?1:-1);
            float outwards,side;
            switch(s.kind){
                case FrontKind22.Drive:
                    outwards=3.35f+(s.attempt/2)*1.4f;
                    side=s.width>4?hand*1.09f:s.attempt%2==0?0:hand*.23f;break;
                case FrontKind22.Workshop:outwards=.6f;side=0;break;
                case FrontKind22.Table:outwards=.92f;side=s.attempt<2?hand*.8f:hand*1.9f;break;
                case FrontKind22.Board:outwards=.91f;side=s.attempt<2?hand*.63f:hand*1.53f;break;
                default:
                    outwards=(s.kind==FrontKind22.Hose?1.55f:3.2f)+(s.attempt/2)*1.6f;
                    side=hand*(2.7f+1.65f*s.roll);break;
            }
            var p=s.Map+f*outwards+r*side;
            var key=WorldData.Cell(p);
            var kerb=host.kerbside;
            if(!Resident(key)||!FabricFloorsReady(key)||kerb!=null&&!kerb.FrontReady22(key))return false;
            var half=FrontHalf22(s);
            float radius=half.magnitude;
            bool workshop=s.kind==FrontKind22.Workshop,car=s.kind==FrontKind22.Drive;
            bool walk=s.kind==FrontKind22.Table||s.kind==FrontKind22.Board;
            bool ok=FrontClear22(p,f,r,half,walk,car,workshop,out var at,out var normal);
            if(workshop&&Mathf.Abs(at.y-s.at.y)>.26f)ok=false;
            if(ok){
                for(int i=0;i<page.Count;i++){
                    var other=page[i];
                    if(other.attempt!=FrontPlaced22)continue;
                    float gap=radius+FrontHalf22(other).magnitude+.12f;
                    if((other.Map-p).sqrMagnitude<gap*gap){ok=false;break;}
                }
            }
            if(ok){
                if(workshop){
                    // Keep the top of the shutter on the lintel, feet on the slab.
                    s.height+=s.at.y-at.y;s.at.y=at.y;
                }else s.at=at;
                s.normal=normal;s.attempt=FrontPlaced22;
            }else if(workshop||++s.attempt>=4)s.attempt=FrontRejected22;
            return true;
        }
        bool FrontClear22(Vector2 p,Vector2 f,Vector2 r,Vector2 half,bool walk,bool car,bool workshop,out Vector3 at,out Vector3 normal){
            at=YardPoint(p,out normal);
            if(normal.y<(walk||workshop?.999f:.995f))return false;
            if(walk){
                float lift=WalkLift(p);
                if(lift>.45f)return false;
                if(lift>.025f)at=Data.World(p,lift);
            }
            float radius=half.magnitude;
            frontHits22.Clear();
            KerbsideProps.Near(p,radius+.14f,frontHits22);
            if(frontHits22.Count!=0||KerbsideTrunk(p,radius+.18f))return false;
            int rows=car?3:1,cols=half.x>1.35f?2:1;
            for(int i=-cols;i<=cols;i++)for(int j=-rows;j<=rows;j++){
                var q=p+r*(half.x*i/cols)+f*(half.y*j/rows);
                if(!FrontSample22(q,walk,car,workshop,out float top))return false;
                var delta=q-p;
                float plane=at.y+(normal.z*delta.y-normal.x*delta.x)/normal.y;
                if(Mathf.Abs(top-plane)>(car?.064f:.033f))return false;
            }
            if(car)at.y+=.012f;
            return true;
        }
        bool FrontSample22(Vector2 p,bool walk,bool car,bool workshop,out float top){
            top=0;
            var tile=Tile(p);
            if(tile==null||Data.spans.At(p)!=null||KerbsideBarrier(p,.13f))return false;
            var road=Data.Nearest(tile,p);
            if(road.distance<=road.width+(walk?.65f:.38f))return false;
            var local=p-WorldData.Origin(tile.cell);
            bool owned=Groundwork.Owns(tile.ground,local,out int k);
            int paving=Paving(p);
            float lift=walk?WalkLift(p):0;
            if(car){
                // Asphalt or gravel on a surveyed private drive. The apron
                // fallback alone includes the path from a porch, so never use it.
                if(!owned||tile.ground[k+1]>=128||tile.ground[k]<128&&tile.ground[k+2]<128)return false;
            }else if(walk){
                if(paving==1||paving!=2&&lift<.04f||lift>.45f)return false;
            }else if(!workshop&&(paving>0||Groundwork.Paved(tile.ground,local,.12f)||KerbsideDriveway(p)))return false;
            if(FabricOccupies(tile.cell,p,.12f)||FabricFloor(p,float.MinValue)>float.MinValue||
               host.kerbside!=null&&host.kerbside.FrontSolid22(p))return false;
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                if(!active.TryGetValue(tile.cell+new Vector2Int(x,y),out var block))continue;
                if(p.x<block.lower.x-.15f||p.x>block.upper.x+.15f||p.y<block.lower.y-.15f||p.y>block.upper.y+.15f)continue;
                foreach(var h in block.tile.houses)if(h.Contains(p,.15f,true))return false;
            }
            top=lift>.025f?Data.Height(p)+lift:YardPoint(p,out _).y;
            return true;
        }
    }
}
