using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        static bool Behind505(Vector2 lane,Vector2 f,Vector2 source,Vector2 direction){
            var delta=lane-source;
            float along=Vector2.Dot(delta,f);
            return along>4&&along<68&&Vector2.Dot(direction,f)>.85f&&
                Mathf.Abs(Vector2.Dot(delta,Right22(f)))<4.4f;
        }

        // Positive IDs are traffic. Negative IDs are the six pursuit slots.
        bool SirenSource505(int id,out Vector2 p,out Vector2 f){
            p=f=default;
            if(id<0){
                int i=-1-id;
                if((uint)i>=street13Cops.Length)return false;
                var cop=street13Cops[i];
                if(cop==null||!cop.on||cop.sent||cop.speed<0||Collide16Wrecked(i)||
                    Wreck31Dead(Wreck31Police(i))||!coop16On&&street13Stars==0)return false;
                p=cop.map;f=cop.forward;return true;
            }
            var c=ById22(id);
            if(c==null||c.gone||c.crash8!=0||!c.manners22.Siren505||Wreck31Dead(Wreck31Traffic(c)))return false;
            p=c.lane;f=c.forward;return true;
        }

        int Hear505(Neighbor c){
            for(int i=0;i<requestCount22;i++){
                var other=requests22[i];
                if(other!=c&&other.deck==c.deck&&other.manners22.Siren505&&
                    Behind505(c.lane,c.forward,other.lane,other.forward)&&!Wreck31Dead(Wreck31Traffic(other)))return other.uid;
            }
            for(int i=0;i<street13Cops.Length;i++)
                if(SirenSource505(-1-i,out var p,out var f)&&Behind505(c.lane,c.forward,p,f))return -1-i;
            return 0;
        }

        static float Notice505(int uid)=>Valley.Hash01(uid,505)<.15f?1.65f:.28f;
        void Listen505(Neighbor c,int at,float junction,float dt,bool sample){
            ref var m=ref c.manners22;
            if(m.Priority||m.relief>0||m.retry>0||c.bus30Leg>=0)return;
            m.notice505-=dt;
            if(!sample)return;
            int id=Hear505(c);
            if(id!=m.heard505){m.heard505=id;m.notice505=Notice505(c.uid);return;}
            if(id==0||m.notice505>0)return;
            if(c.shift71>.5f){
                if(ClearLane71(c,0,false))c.target71=0;
                return;
            }
            if(surveys22>=2)return;
            bool near=junction<26||c.driver.held440;
            if(near&&!c.driver.held440&&junction<15)return;
            if(!near&&!Straight22(c,at,pathPoint,pathDir,7))return;
            surveys22++;
            var bay=c.lane+c.forward*(near?Mathf.Clamp(c.driver.gap440-.4f,0,4):12);
            if(!RoadNear(bay,out var road)||road.id!=c.road.id)return;
            var r=Right22(c.forward);
            float right=Mathf.Min(1.26f,CurbRoom22(road,bay,r,BodyWidth(c)*.5f));
            // A front bumper may use only the pavement on this side of the stripe.
            for(int k=0;k<2;k++,right*=.6f){
                if(right<.22f)break;
                if(near){
                    var p=bay+r*right;
                    if(!Surface22(c,p,c.forward,false)||Obstacle22(c,p,c.forward))continue;
                }else if(!Pocket22(c,bay,right,false))continue;
                m.move=Move22.GiveWay;m.target=right;m.passing=id;m.delay=.32f;m.dwell=0;
                return;
            }
        }

        // Stay out until the next yielding bumper clears, if the opposite lane is still free.
        bool SirenContinue505(Neighbor c,float junction){
            ref var m=ref c.manners22;
            if(!m.Siren505||m.shift>-.8f||surveys22>=2)return false;
            Neighbor next=null;
            float best=15;
            foreach(var o in traffic){
                if(o==c||o.deck!=c.deck||o.manners22.move!=Move22.GiveWay||o.manners22.passing!=c.uid)continue;
                var d=o.lane-c.lane;
                float along=Vector2.Dot(d,c.forward);
                if(along<0||along>=best||Vector2.Dot(c.forward,o.forward)<.94f||
                    Vector2.Dot(d,Right22(c.forward))<(BodyWidth(c)+BodyWidth(o))*.5f+.25f)continue;
                next=o;best=along;
            }
            if(next==null||junction<best+20)return false;
            surveys22++;
            if(!FreeLeft22(c,next.uid,m.target-m.shift,best+9))return false;
            m.passing=next.uid;m.obstacle=next.lane;m.dwell=0;
            return true;
        }

        bool MergeFirst505(Neighbor car){
            foreach(var other in traffic){
                if(other==car||other.deck!=car.deck||Vector2.Dot(other.forward,car.forward)<.85f)continue;
                ref var b=ref other.manners22;
                if(b.move!=Move22.GiveWay&&b.move!=Move22.Return&&b.move!=Move22.Merge)continue;
                var gap=other.lane-car.lane;
                float along=Vector2.Dot(gap,car.forward);
                if(along>0&&along<30&&Mathf.Abs(Vector2.Dot(gap,Right22(car.forward)))<2.7f)return false;
            }
            return true;
        }

        void Yield505(Neighbor c,float dt){
            ref var m=ref c.manners22;
            m.dwell+=dt;
            bool waiting=SirenSource505(m.passing,out var p,out var f)&&
                Vector2.Dot(p-c.lane,c.forward)<8&&Vector2.Dot(f,c.forward)>.55f&&(p-c.lane).sqrMagnitude<78*78;
            if(!waiting){
                int next=Hear505(c);
                if(next!=0){m.passing=next;m.dwell=0;waiting=true;}
            }
            // A blocked siren needs the queue to start moving again on green.
            bool release=!waiting||m.dwell>12;
            if(release&&MergeFirst505(c)){
                m.move=Move22.Merge;m.delay=.45f;m.relief=6;m.heard505=m.passing=0;
            }
            float creep=c.driver.held440?1.4f:4.7f;
            m.cap=Mathf.Min(m.cap,!release&&m.target-m.shift>.08f?creep:0);
        }

        enum Service505 : byte { Responding, Scene, Quiet }
        bool SirenYelp505(Neighbor c){
            // A mirrored ambulance has no local route to the next intersection.
            if(coop16Client&&RescueRole505(c.manners22.job))return c.manners22.yelp505;
            return c.curving||c.planned&&ToNode(c)<16;
        }
        static bool RescueRole505(Job22 job)=>job==Job22.Ambulance||job==Job22.Fire;
        sealed class Call505 {
            internal Vector2 scene;
            internal float expires,retry;
            internal int attempt,uid,count;
            internal readonly RoadLink[] route=new RoadLink[48];
            internal readonly int[] step=new int[48];
        }
        readonly Call505[] sirenCalls505={new(),new()};

        // A guest's crash needs the same response without effects on the host's windshield.
        void SirenImpact505(Folk f,float speedIn,Vector3 velocity,bool localCar,bool high=false){
            if(!Guns27Kept(f)&&Guns27CarHarm(speedIn)>0)SirenCall505(f.map,false);
            FolkHit80(f,speedIn,velocity,localCar,high);
        }

        void SirenCall505(Vector2 scene,bool fire){
            if(coop16Client||!trafficLive||trafficNone||!mannersLive22||Coop16Nearest2(scene)>160*160)return;
            var call=sirenCalls505[fire?1:0];
            if(call.uid!=0||call.expires>Valley.Time)return;
            call.scene=scene;call.expires=Valley.Time+24;call.attempt=0;call.retry=0;
        }

        void SirenDispatch505(float dt){
            if(dt<=0||!mannersLive22)return;
            for(int i=0;i<sirenCalls505.Length;i++){
                var call=sirenCalls505[i];
                if(call.uid!=0){
                    var c=ById22(call.uid);
                    if(c==null||c.gone||c.crash8!=0||c.life21!=0||Wreck31Dead(Wreck31Traffic(c))||
                        c.manners22.service505==Service505.Scene&&c.manners22.move!=Move22.Dwell||
                        Valley.Time>call.expires&&c.manners22.service505!=Service505.Scene)
                        SirenEnd505(call,c);
                    continue;
                }
                if(call.expires<=Valley.Time||call.retry>Valley.Time||trafficNone)continue;
                call.retry=Valley.Time+.65f;
                if(Coop16Nearest2(call.scene)>210*210||!SirenRoad505(call.scene,out var road,out int at,out var point))continue;
                int attempt=call.attempt++;
                int step=data.controls.direction[road.id];
                if(step==0)step=((attempt+i)&1)==0?1:-1;
                float distance=85+attempt*17%165;
                int budget=96;
                call.count=0;
                SirenTrace505(call,i==0?Job22.Ambulance:Job22.Fire,road,step,step>0?at:at-1,
                    point,distance,distance,0,ref budget);
            }
        }

        // The nearest line can be a driveway that traffic never uses.
        bool SirenRoad505(Vector2 scene,out Road road,out int at,out Vector2 point){
            road=null;at=0;point=default;
            var tile=town.Tile(scene);
            if(tile==null)return false;
            float best=24*24;
            foreach(int id in tile.roadIds){
                var r=data.roads[id];
                if(r.type<1)continue;
                for(int k=1;k<r.points.Length;k++){
                    var a=r.points[k-1];var d=r.points[k]-a;
                    if(d.sqrMagnitude<.001f)continue;
                    var p=a+d*Mathf.Clamp01(Vector2.Dot(scene-a,d)/d.sqrMagnitude);
                    float gap=(p-scene).sqrMagnitude;
                    if(gap>=best)continue;
                    best=gap;road=r;at=k;point=p;
                }
            }
            return road!=null;
        }

        // Try the straightest approach first. A dead end or visible spawn leaves other turns open.
        bool SirenTrace505(Call505 call,Job22 job,Road road,int step,int to,Vector2 p,
            float left,float distance,int junctions,ref int budget){
            if(--budget<0)return false;
            int from=to-step;
            var back=road.points[from]-p;
            float length=back.magnitude;
            if(length>=left)
                return SirenStart505(call,job,road,step,to,p+back*(left/length),distance,junctions);
            p=road.points[from];
            int id=NodeAt(p);
            if(id<0||call.count==call.route.Length)return false;
            for(int i=0;i<call.count;i++){
                var used=call.route[i];
                if(data.roads[used.road].points[used.index]==p)return false;
            }
            var n=roadNodes[id];
            if(n.legs>=3)junctions++;
            call.route[call.count]=new RoadLink{road=road.id,index=from};
            call.step[call.count++]=step;
            var onward=(road.points[to]-p).normalized;
            float previous=2;
            int last=-1;
            while(budget>0){
                float best=-.54f;
                int pick=-1;
                for(int j=n.first;j<n.first+n.count;j++){
                    var link=roadLinks[j];var line=data.roads[link.road].points;
                    for(int s=-1;s<=1;s+=2){
                        int prev=link.index-s;
                        if((uint)prev>=line.Length||data.controls.direction[link.road]==-s)continue;
                        var dir=(p-line[prev]).normalized;
                        float score=Vector2.Dot(dir,onward);
                        int key=2*j+(s>0?1:0);
                        if(dir==default||score<=best||score>previous||score==previous&&key<=last)continue;
                        best=score;pick=key;
                    }
                }
                if(pick<0)break;
                previous=best;last=pick;
                var entry=roadLinks[pick/2];
                if(SirenTrace505(call,job,data.roads[entry.road],(pick&1)==0?-1:1,entry.index,p,
                    left-length,distance,junctions,ref budget))return true;
            }
            call.count--;
            return false;
        }

        bool SirenStart505(Call505 call,Job22 job,Road road,int step,int to,Vector2 p,float distance,int junctions){
            if(Coop16Nearest2(p)<70*70||data.spans.At(p)!=null)return false;
            if(traffic.Count>=PoolCars){
                int spare=Spare22();
                if(spare<0||GuestSees90(traffic[spare].lane,520))return false;
                traffic.RemoveAt(spare);retiredCars++;
            }
            var c=SpawnAt(road,step,to,p,false,false,scheduled:true,
                rescueType505:job==Job22.Fire?Cars18.BoxTruck:Cars18.Ambulance);
            if(c==null)return false;
            c.manners22=new Intent22{job=job,driver=Driver22.Hurried,call505=call,
                cap=float.PositiveInfinity,contour=float.PositiveInfinity,headway71=1.2f,throttle71=3,brake71=7};
            c.factor=1.14f;
            // Budget for slow streets and red lights along the actual route.
            call.uid=c.uid;
            call.expires=Valley.Time+Mathf.Clamp(20+distance/5+junctions*20,65,180);
            return true;
        }

        bool SirenExit505(Neighbor c,int node,int at){
            var call=c.manners22.call505;
            if(call==null)return false;
            for(int i=call.count-1;i>=0;i--){
                var link=call.route[i];var road=data.roads[link.road];
                if(road.points[link.index]!=roadNodes[node].point)continue;
                var p=c.road.points[at];
                var incoming=(p-c.road.points[at-c.step]).normalized;
                var dir=(road.points[link.index+call.step[i]]-p).normalized;
                c.exit=road;c.exitTo=link.index;c.exitStep=call.step[i];
                c.turnKind=Vector2.Dot(incoming,dir)>.79f?0:Vector2.Dot(Right22(incoming),dir)>0?2:1;
                return true;
            }
            return false;
        }

        bool OnCrossing505(Vector2 bay,Vector2 f){
            var bar=data.controls.Ahead440(bay-f*12,f,0,1);
            if(bar==null)return false;
            float ahead=Vector2.Dot(bar.point-bay,f);
            return ahead<5&&ahead> -11||bar.Occupied(bay);
        }

        void SirenStop505(Neighbor c,int at,float junction,bool sample){
            ref var m=ref c.manners22;
            var delta=m.call505.scene-c.lane;
            if(delta.sqrMagnitude>45*45)return;
            float along=Vector2.Dot(delta,c.forward);
            if(along< -4||Mathf.Abs(Vector2.Dot(delta,Right22(c.forward)))>24)return;
            m.cap=Mathf.Min(m.cap,Mathf.Sqrt(9+5*Mathf.Max(0,along-12)));
            if(!sample||surveys22>=2||junction<16||along>34)return;
            float stand=m.job==Job22.Fire?15:9;
            float left=Mathf.Clamp(along-stand,0,Mathf.Min(22,junction-15));
            if(left<c.speed*c.speed/11||along-left>19||!Straight22(c,at,pathPoint,pathDir,Mathf.CeilToInt(left/PathStep)))return;
            var bay=c.lane+c.forward*left;
            if(!RoadNear(bay,out var hit)||hit.id!=c.road.id||OnCrossing505(bay,c.forward))return;
            surveys22++;
            float shift=Mathf.Min(1.15f,CurbRoom22(hit,bay,Right22(c.forward),BodyWidth(c)*.5f));
            if(!Pocket22(c,bay,shift,false)){
                shift=0;
                if(!Pocket22(c,bay,0,false))return;
            }
            m.move=Move22.Approach;m.stop=bay;m.left=left;m.target=shift;m.delay=.35f;m.dwell=0;
        }

        void SirenEnd505(Call505 call,Neighbor c){
            ref var v=ref SirenVisit505(call==sirenCalls505[0]?Job22.Ambulance:Job22.Fire);
            if(v.uid!=0&&v.uid==call.uid){
                if(folkReady&&(uint)v.slot<folks.Length&&folks[v.slot].alive&&folks[v.slot].id==v.person)
                    SirenRelease505(folks[v.slot]);
                v=default;
            }
            if(c!=null&&c.manners22.call505==call){
                c.manners22.call505=null;c.manners22.service505=Service505.Quiet;
                if(c.life21==0)c.away23=0;
            }
            call.uid=0;call.expires=0;
        }

        static void SirenRelease505(Folk f){
            f.life21Pose=Life21Pose.None;f.wear&=~Worker22;
            if(f.act!=Doing.Bus)return;
            f.act=Doing.None;f.state=FolkState.Walking;f.walkCorner=null;f.think=0;
        }

        ref BusVisit22 SirenVisit505(Job22 job)=>ref mannersVisits22[mannersVisits22.Length-(job==Job22.Fire?1:2)];

        BusVisit22 SirenDoor505(Neighbor c){
            var f=c.Facing;var r=Right22(f);
            var door=c.lane+f*1.15f+r*(BodyWidth(c)*.5f);
            return new BusVisit22{uid=c.uid,rescue505=true,scene505=c.manners22.call505.scene,door=door,
                right=r,inside=door-r*.52f,step=door+r*.46f,slot=-1};
        }

        bool SirenLanding505(ref BusVisit22 v,Vector2 facing){
            for(int k=0;k<3;k++){
                var walk=v.step+facing*(4.4f-k*1.5f)+v.right*.3f;
                if(folkWalks.Near(walk,1.5f,out var curb)&&Vector2.Dot(curb-v.step,v.right)>=0)walk=curb;
                if(Vector2.Dot(walk-v.step,facing)<1||!SirenAisle505(in v,walk))continue;
                v.walk=walk;return true;
            }
            return false;
        }

        bool SirenAisle505(in BusVisit22 v,Vector2 walk){
            // The door and a fallen patient can both be off the sidewalk.
            if(!town.Resident(Cell(walk))||FolkCarAcross(v.step,walk)||!MannersAisle22(in v,walk,-1))return false;
            if(folkWalks.Kind(walk)==FolkWalks.None)return town.Paving(walk)!=2;
            return folkWalks.Near(v.step,Vector2.Distance(v.step,walk)+.5f,out var curb)&&folkWalks.WalkLine(curb,walk);
        }

        bool SirenCanTreat505(int slot,Folk p)=>p.alive&&p.hurt&&p.rag==null&&p.coop29Down<=0&&
            p.shop71==null&&p.park100==null&&!Coop29Held(slot)&&!p.pinned&&p.flee<=0&&p.bump<=0&&!p.backing&&p.faction28==0&&!Protected22(slot,p);

        // Leave room to kneel beside the nearest injured survivor.
        bool SirenPatient505(ref BusVisit22 v){
            float best=10*10;
            for(int i=0;i<folks.Length;i++){
                var p=folks[i];
                if(!SirenCanTreat505(i,p))continue;
                float d=(p.map-v.scene505).sqrMagnitude;
                if(d>=best)continue;
                var walk=Vector2.MoveTowards(p.map,v.step,.95f);
                if(!SirenAisle505(in v,walk))continue;
                best=d;v.patientSlot505=i;v.patientId505=p.id;v.walk=walk;
            }
            if(v.patientId505==0)return false;
            v.scene505=folks[v.patientSlot505].map;
            return true;
        }

        bool SirenActor505(int slot,Folk f){
            for(int i=mannersVisits22.Length-2;i<mannersVisits22.Length;i++){
                ref var v=ref mannersVisits22[i];
                if(v.uid!=0&&(v.slot==slot&&v.person==f.id||v.patientSlot505==slot&&v.patientId505==f.id))return true;
            }
            return false;
        }

        void SirenAid505(in BusVisit22 v,Folk worker){
            var p=folks[v.patientSlot505];
            if(coop16Client||p.id!=v.patientId505||!SirenCanTreat505(v.patientSlot505,p)||
                (p.map-worker.map).sqrMagnitude>1.5f*1.5f)return;
            p.hurt=false;p.treated505=true;p.speed=1.3f;
            // Resume on the current mesh after being knocked off the old path.
            p.walkCorner=null;p.think=0;
            if(p.guns27HurtId==p.id)p.guns27Hurt*=.5f;
        }

        // Use the shuttle's door, aisle checks and crowd slots for the round trip.
        bool SirenCrew505(Neighbor c){
            ref var m=ref c.manners22;
            m.service505=Service505.Scene;
            bool fire=m.job==Job22.Fire;
            ref var v=ref SirenVisit505(m.job);
            if(v.uid!=c.uid){
                if(m.dwell<.5f)return false;
                if(m.dwell<7&&folkReady&&StreetLife&&On(Valley.Sys.Folk)&&m.retry<=0){
                    m.retry=.5f;
                    var visit=SirenDoor505(c);
                    if((fire||!SirenPatient505(ref visit))&&!SirenLanding505(ref visit,c.Facing))return false;
                    // A crew can use the last two slots that StreetNewAt leaves free.
                    int slot=FolkSlot();
                    if(slot>=0){
                        var worker=FolkMake(slot,visit.inside,Heading(visit.right));
                        worker.jogger=false;
                        worker.wear=Worker22|(fire?0:Bag22);worker.grow22=1;
                        worker.lift=.26f;
                        MannersStartStep22(ref visit,slot);
                        v=visit;c.away23=c.uid;
                    }
                }
                if(v.uid!=c.uid&&m.dwell<10)return false;
            }
            if(v.uid==c.uid){
                v.heard=Valley.Time;v.elapsed=m.dwell;
                var worker=folkReady&&(uint)v.slot<folks.Length?folks[v.slot]:null;
                if(worker!=null&&worker.alive&&worker.id==v.person){
                    if(v.insideCabin)FolkRemove(v.slot);
                    else if(m.dwell>26||Interrupted22(worker)||worker.act!=Doing.Bus){
                        SirenRelease505(worker);
                    }else{
                        // Let the patient face the medic until the visit ends or something interrupts it.
                        if(v.patientId505!=0&&!v.boarding){
                            var p=folks[v.patientSlot505];
                            if(p.id==v.patientId505&&SirenCanTreat505(v.patientSlot505,p)){
                                p.gawkAt=worker.map;p.gawkWait=0;p.gawk=Mathf.Max(p.gawk,.3f);
                            }
                        }
                        if(fire&&v.tending505&&v.tended505>1){
                            foreach(var wreck in wreck31Live){
                                var d=wreck.damage;
                                if(!d.exploded||d.ash<=9||(wreck.car.Map-v.scene505).sqrMagnitude>100)continue;
                                d.ash=9;Wreck31Send(wreck);
                            }
                        }
                        return false;
                    }
                }
                v=default;
            }
            SirenEnd505(m.call505,c);
            return true;
        }
    }
}
