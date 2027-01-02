using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial class Neighbor {
            internal float signal440,limit440,annoyed440,blocked440;
        }

        // Include the front overhang of the shuttle and pumper on the box truck chassis.
        static float Nose440(Neighbor c)=>c.Service79==1?Mathf.Max(3.6f,BodyLength(c)*.5f):BodyLength(c)*.5f;

        bool SpawnClear440(Vector2 p,Vector2 f,float half){
            var b=data.controls.Ahead440(p-f*6,f,0,1);
            return b==null||Vector2.Dot(b.point-p,b.forward)>half+.6f;
        }

        static int Key440(Streets.Approach b)=>b.kind==3?b.group:unchecked((int)(b.source^(b.source>>32)));
        static bool Break440(Neighbor c,Streets.Approach b){
            if(c.ride14||c.duty22!=Duty22.None||c.manners22.job!=Job22.Car||
               c.type==Cars18.Police||c.type==Cars18.Ambulance||c.bus30Leg>=0)return false;
            // About one driver in five is hurried, including the reckless 2.5%.
            float odds=c.manners22.reckless71?.36f:c.manners22.driver==Driver22.Hurried?.13f:.01f;
            if(b.kind==1)odds*=1.25f;
#if AMHERST_TESTS
            if(boost440)odds=.35f;
#endif
            return Valley.Hash01(c.uid,Key440(b)^44017)<odds;
        }

        // Rolls and skips share the same pool of stop sign violations.
        static bool Roll440(Neighbor c,Streets.Approach bar)=>Valley.Hash01(c.uid,Key440(bar)^718)<.6f;

        static bool InCrossing440(Streets.Approach b,Vector2 p){
            if(b.Occupied(p))return true;
            var d=p-b.point;
            float forward=Vector2.Dot(d,b.forward);
            return forward>=-.5f&&forward<7&&Mathf.Abs(Vector2.Dot(d,Right22(b.forward)))<b.width+.4f;
        }
        bool Crossing440(Streets.Approach b,Neighbor c){
            if(!coop16ServerOn&&walking&&!aboard14&&c.deck==floor&&InCrossing440(b,player))return true;
            if(coop16On)foreach(var g in coop16Guests)
                if(g.here&&g.heard&&(g.flags&F16Walking)!=0&&InCrossing440(b,g.map))return true;
            for(int i=0;i<Valley.WalkerCount;i++){
                ref var w=ref Valley.Walkers[i];
                if(b.Occupied(w.map))return true;
                if(!w.crossing)continue;
                var d=w.map-b.point;
                if(d.sqrMagnitude<16*16&&Mathf.Abs(Vector2.Dot(d,b.forward))<10&&
                   Mathf.Abs(Vector2.Dot(d,Right22(b.forward)))<b.width+2)return true;
            }
            return false;
        }

        static bool Approaching440(Vector2 node,Vector2 at,Vector2 f,float speed,float seconds){
            if(speed<.2f)return false;
            var d=node-at;
            float along=Vector2.Dot(d,f);
            return along>=-3&&along<5+speed*seconds&&Mathf.Abs(Vector2.Dot(d,Right22(f)))<6;
        }

        // A permissive turn has no claim on a gap in the through stream.
        bool ClearTurn440(Neighbor c,bool right){
            var node=c.nodePoint;
            foreach(var o in traffic){
                if(o==c||o.deck!=c.deck||(o.lane-node).sqrMagnitude>60*60)continue;
                float facing=Vector2.Dot(c.forward,o.forward);
                if(facing>.7f||!right&&(facing>-.55f||o.planned&&o.turnKind==1))continue;
                if(Approaching440(node,o.lane,o.forward,o.speed,right?3:2.6f))return false;
            }
            if(!coop16ServerOn&&!walking&&c.deck==floor&&!aboard14&&!Coop16Riding&&
               (right||Vector2.Dot(Direction(heading),c.forward)<-.55f)&&Approaching440(node,player,Direction(heading),speed,3))return false;
            for(int i=0;i<coop29SolidCount;i++){
                ref var b=ref coop29Solids[i];
                if((right||Vector2.Dot(b.forward,c.forward)<-.55f)&&Approaching440(node,b.map,b.forward,b.speed,3))return false;
            }
            return true;
        }

        // A late driver must yield even if the other car never reserved the junction.
        bool RedClear440(Neighbor c){
            if(c.planNode<0||!Collide16Live)return false;
            Collide16Build();
            int count=Collide16Near(c.nodePoint,24);
            for(int i=0;i<count;i++){
                ref var o=ref collide16List[collide16Found[i]];
                if(o.car==c||o.deck!=c.deck||o.velocity.sqrMagnitude<.0001f||
                   Mathf.Abs(Vector2.Dot(c.forward,o.forward))>=.8f)continue;
                float length=o.car==null?o.length:2*Nose440(o.car);
                if(Overlap(c.nodePoint,c.forward,24,24,o.map,o.forward,length,o.width))return false;
            }
            return true;
        }

        float Signal440(Neighbor c,int slot,float dt){
            float half=Nose440(c),width=BodyWidth(c)*.5f;
            var bar=data.controls.Ahead440(c.lane,c.Facing,half,width,c.road.id,pathPoint,slot*PathSteps,PathSteps,c.driver.waiting);
#if AMHERST_TESTS
            if(stadium440?.car==c)stadium440.selected=bar;
#endif
            return Signal440(c,bar,dt,half,width);
        }
        float Signal440(Neighbor c,Streets.Approach bar,float dt,float half,float width){
            var d=c.driver;
            bool yielding505=c.manners22.move==Move22.GiveWay||c.manners22.heard505!=0;
            bool risk=!yielding505&&bar!=null&&Break440(c,bar);
            // Check the exit once before committing to a roll or skip. A distant queue
            // rules out the shortcut but doesn't block a normal turn after stopping.
            if(risk&&bar.kind==1)
                risk=d.waiting==bar?d.run440||d.rolls71:
                    c.planned&&!c.curving&&c.planNode>=0&&c.exit!=null&&c.road.id==bar.road&&
                    (c.nodePoint-bar.point).sqrMagnitude<22*22&&Vector2.Dot(c.nodePoint-bar.point,bar.forward)>0&&
#if AMHERST_TESTS
                    (stadium440?.car==c&&stadium440.skipExit||
                        ExitBlocker99(c,52)==0);
#else
                    ExitBlocker99(c,52)==0;
#endif
            d.rolls71=risk&&bar.kind==1&&Roll440(c,bar);
            if(risk&&bar.kind==3&&bar.Aspect(town.RoadTime)==0)
                risk=c.speed>1&&bar.RedAge440(town.RoadTime)<1.65f&&RedClear440(c);
            bool near=bar!=null&&(bar.point-c.lane).sqrMagnitude<24*24;
            bool right=!yielding505&&near&&bar.kind==3&&c.planned&&c.planNode>=0&&c.turnKind==2&&(c.exit!=null||c.ride14)&&
                c.shift71<.45f&&c.exitBlock99==0&&d.stopped440&&
                (c.nodePoint-bar.point).sqrMagnitude<22*22&&ClearTurn440(c,true);
            bool occupied=near&&Crossing440(bar,c);
            float cap=d.Limit440(bar,c.lane,c.Facing,half,width,c.speed,town.RoadTime,dt,
                occupied,right,risk&&!d.rolls71);
            // Use only the last foot of the normal buffer. The bumper clamp still applies.
            if(c.manners22.move==Move22.GiveWay&&d.held440&&!occupied&&bar?.kind==3&&
               bar.Aspect(town.RoadTime)==0&&d.gap440>.29f&&c.manners22.target>c.manners22.shift+.08f)
                cap=Mathf.Max(cap,Mathf.Min(.55f,(d.gap440-.28f)*2));
            c.limit440=d.held440?Mathf.Max(0,d.gap440-.25f):float.PositiveInfinity;
            c.held=d.held440&&c.planned&&!c.curving&&d.gap440<ToNode(c)+1;
            if(c.holding>=0&&c.holding==c.planNode&&(c.held||c.exitBlock99!=0&&d.waiting!=null))
                c.holding=-1;
            return cap;
        }

        static bool Closer440(Vector2 p,Vector2 from,Vector2 to,Vector2 f,float half,float width){
            var d=p-to;
            return d.sqrMagnitude<(p-from).sqrMagnitude&&Mathf.Abs(Vector2.Dot(d,f))<half+.45f&&
                Mathf.Abs(Vector2.Dot(d,Right22(f)))<width+.4f;
        }
        bool PedestrianClear440(Vector2 from,Vector2 to,Vector2 f,float half,float width){
            if(from==to)return true;
            if(!coop16ServerOn&&walking&&!aboard14&&Closer440(player,from,to,f,half,width))return false;
            if(coop16On)foreach(var g in coop16Guests)
                if(g.here&&g.heard&&(g.flags&F16Walking)!=0&&Closer440(g.map,from,to,f,half,width))return false;
            for(int i=0;i<Valley.WalkerCount;i++)
                if(Closer440(Valley.Walkers[i].map,from,to,f,half,width))return false;
            return true;
        }
        static float ClampStep440(Neighbor c,float meters){
            // Even a late spawn or long tick must leave the bumper on this side.
            // Leave room for axle correction on a bend.
            if(c.driver.held440)c.limit440=Mathf.Min(c.limit440,Mathf.Max(0,c.driver.gap440*.55f));
            if(meters<=c.limit440)return meters;
            c.braking=true;c.speed=0;
            return c.limit440;
        }

        int ExitBody440(Neighbor c,Vector2 p,Vector2 f,float length,float width){
            foreach(var o in traffic){
                if(o==c||o.deck!=c.deck||o.speed>=1.5f||(o.lane-p).sqrMagnitude>144)continue;
                // A wreck or a delivery stays. Go and pass it instead of waiting for good.
                if(c.stuck>(o.gone||o.crash8!=0||Unloading22(o)?6:40))continue;
                if(Overlap(p,f,length,width,o.lane,o.Facing,2*Nose440(o),BodyWidth(o)))return o.uid;
            }
            if(c.stuck>15)return 0;
            if(!coop16ServerOn&&!aboard14&&!Coop16Riding&&(walking?parkFloor:floor)==c.deck&&
               (walking||Mathf.Abs(speed)<1.5f)&&Overlap(p,f,length,width,walking?parkedMap:player,
               Direction(walking?parkedHeading:heading),shellLength,shellWidth))return OwnUid16;
            for(int i=0;i<coop29SolidCount;i++){
                ref var b=ref coop29Solids[i];
                if(Mathf.Abs(b.speed)<1.5f&&Overlap(p,f,length,width,b.map,b.forward,b.size.z,b.size.x))return OwnUid16;
            }
            return 0;
        }

        static bool Priority440(Neighbor other,int j,Neighbor c,int slot){
            var a=other.driver;var b=c.driver;
            if(a.right440!=b.right440)return b.right440;
            if(a.run440!=b.run440)return a.run440;
            bool stopA=a.waiting?.kind==1,stopB=b.waiting?.kind==1;
            if(stopA&&stopB&&a.waiting.allWay&&b.waiting.allWay&&a.stopped440&&b.stopped440){
                float diff=a.arrival440-b.arrival440;
                // Once a tie lasts this long, every turn uses the same order.
                if(other.waited>4||c.waited>4)return diff!=0?diff<0:other.uid<c.uid;
                if(Mathf.Abs(diff)>.08f)return diff<0;
                if(Vector2.Dot(other.forward,c.forward)<-.55f&&(other.turnKind==1)!=(c.turnKind==1))
                    return c.turnKind==1;
                return TrafficFirst(false,other.forward,other.uid,false,c.forward,c.uid);
            }
            if(stopA!=stopB)return stopB;
            if(Vector2.Dot(other.forward,c.forward)<-.55f&&(other.turnKind==1)!=(c.turnKind==1))
                return c.turnKind==1;
            return TrafficEarlier(other,j,c,slot);
        }
    }
}
