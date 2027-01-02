using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        readonly float[] sirenNextBlock505=new float[Net16.Net16Session.MaxPeers];

        static float SirenJunction505(float metres)=>Police30.Before(8,metres-12);

        // Include unsignaled side streets even when the chase cuts off its route.
        float SirenPace505(Street13Cop c,float dt){
            c.scan505-=dt;
            if(c.scan505<=0){
                c.scan505=.16f;
                c.cross505=float.PositiveInfinity;
                var cell=Cell(c.map+c.forward*75);
                for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                    if(!roadCells.TryGetValue(cell+new Vector2Int(x,y),out var list))continue;
                    foreach(var link in list){
                        var line=data.roads[link.road].points;
                        for(int k=link.index-1;k<=link.index;k++){
                            var delta=line[k]-c.map;
                            float along=Vector2.Dot(delta,c.forward);
                            if(along< -6||along>=c.cross505||along>170||
                                Mathf.Abs(Vector2.Dot(delta,Right22(c.forward)))>7)continue;
                            int node=NodeAt(line[k]);
                            if(node>=0&&roadNodes[node].legs>=3)c.cross505=along;
                        }
                    }
                }
                var bar=data.controls.Ahead440(c.map,c.forward,Street13CopLength*.5f,Street13CopWidth*.5f);
                if(bar!=null)c.cross505=Mathf.Min(c.cross505,Vector2.Distance(c.map,bar.point));
            }
            c.cross505-=Mathf.Max(0,c.speed)*dt;
            return SirenJunction505(c.cross505);
        }

        static Vector2 SirenHeading505(Vector2 before,Vector2 proposed,float distance){
            // A clipped step earns only the steering arc that fits the actual roll.
            if(distance<.0001f)return before;
            float angle=Vector2.SignedAngle(before,proposed)*Mathf.Deg2Rad;
            float limit=distance/3.75f;
            if(Mathf.Abs(angle)<=limit)return proposed;
            float turn=Mathf.Sign(angle)*limit;
            return before*Mathf.Cos(turn)+Right22(before)*Mathf.Sin(turn);
        }

        static bool SirenGap505(float halfWidth,float offset,float width)=>
            offset+Street13CopWidth*.5f+.2f<=halfWidth&&
            halfWidth+offset-Street13CopWidth*.5f>=Mathf.Max(3.4f,width+1);

        bool SirenOpen505(Vector2 at,Vector2 f,Street13Cop unit){
            if(!RoadNear(at,out var road)||road.type<2||data.spans.At(at)!=null||
                Mathf.Abs(Vector2.Dot(Direction(road.heading),f))<.98f)return false;
            var right=Right22(f);
            float side=Vector2.Dot(at-road.point,right);
            float body=Coop29Size().x;
            float width=Mathf.Max(3.4f,body+1);
            if(!SirenGap505(road.width,side,body))return false;
            var gap=at-right*(Street13CopWidth*.5f+width*.5f+.15f);
            if(ParkedHitsCar(gap,f,14,width)||ParkedHitsCar(at,f,6,2.2f))return false;
            for(int k=-1;k<=1;k++){
                var p=gap+f*(k*6);
                if(!RoadNear(p,out var r)||r.id!=road.id||r.distance+width*.5f>r.width||
                    town.Paving(p)!=1||town.InBuilding(p))return false;
            }
            for(int i=0;i<coop29SolidCount;i++){
                ref var box=ref coop29Solids[i];
                if(box.seat!=Coop29Quarry&&Overlap(gap,f,18,width,box.map,box.forward,box.size.z,box.size.x))return false;
            }
            if(coop29Away&&!coop16ServerOn&&Overlap(gap,f,18,width,shellMap,shellForward,shellLength,shellWidth))return false;
            for(int i=0;i<Valley.WalkerCount;i++)
                if((gap-Valley.Walkers[i].map).sqrMagnitude<8*8)return false;
            foreach(var c in street13Cops)
                if(c!=null&&c!=unit&&c.on&&(c.map-gap).sqrMagnitude<15*15)return false;
            foreach(var c in traffic)
                if((c.lane-gap).sqrMagnitude<15*15&&Overlap(gap,f,18,width,c.lane,c.Facing,BodyLength(c),BodyWidth(c)))return false;
            return true;
        }

        // Spend a regular dispatch slot. A lost sighting cancels the block.
        bool SirenBlock505(Vector2 going,out Vector2 at,out Vector2 f){
            at=f=default;
            if(street13Stars<3||!street13Seen||street13Searching||PoliceFoot86||Pace13<8||
                Valley.Time<sirenNextBlock505[Coop29Quarry]||Valley.Hash01(street13Serial,505)>.32f)return false;
            var ahead=player+going*145;
            if(!RoadNear(ahead,out var road)||road.distance>14)return false;
            f=Direction(road.heading);
            if(Vector2.Dot(f,going)<0)f=-f;
            if(Vector2.Dot(f,going)<.94f||data.controls.direction[road.id]*Vector2.Dot(f,Direction(road.heading))<0)return false;
            at=data.LanePoint(road.id,road.point,f);
            if(Coop16Nearest2(at)<Police30.Join*Police30.Join||PoliceVisible90(at,false)||
                data.controls.Ahead440(at-f*12,f,0,1)!=null||!SirenOpen505(at,f,null))return false;
            var line=data.roads[road.id].points;
            for(int i=0;i<line.Length;i++){
                if((line[i]-at).sqrMagnitude>18*18)continue;
                int node=NodeAt(line[i]);
                if(node>=0&&roadNodes[node].legs>=3)return false;
            }
            return true;
        }

        bool SirenHold505(Street13Cop c,float dt){
            if(c.block505<=0)return false;
            if((c.block505-=dt)>0&&c.who==Coop29Quarry&&street13Stars>=3&&street13Seen&&!street13Searching&&!PoliceFoot86&&
                Vector2.Dot(c.map-player,c.forward)>-6&&SirenOpen505(c.map,c.forward,c)){
                c.speed=0;
                Street13Place(c);
                return true;
            }
            c.block505=0;c.repath=0;
            return false;
        }
    }
}
