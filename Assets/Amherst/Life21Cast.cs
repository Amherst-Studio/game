using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        struct Life21Actor {
            public int slot,id,stalls;
            public byte scene;
            public Vector2 goal,face;
            public bool moving,backwards,facing,road,chasing;
            public int slide;               // 1 out of the car, -1 back into it
            public float slid;              // 0 on the seat, 1 beside the door
            public Vector2 seat,door;
            public float pace,best,blocked,age,roadTime,wait;
        }
        readonly Life21Actor[] life21Cast=new Life21Actor[14];

        bool Life21Claimed(int slot,int id){
            foreach(var p in street13People)if(p.mode!=0&&p.slot==slot&&p.id==id)return true;
            return false;
        }
        bool Life21Has(int actor,out Folk f){
            f=null;
            if((uint)actor>=life21Cast.Length||folks==null)return false;
            ref var a=ref life21Cast[actor];
            if(a.scene==0||(uint)a.slot>=folks.Length)return false;
            var person=folks[a.slot];
            if(person==null||!person.alive||person.id!=a.id||person.life21!=a.scene||Life21Claimed(a.slot,a.id))return false;
            f=person;
            return true;
        }
        int Life21Take(int slot,byte scene,float first){
            if(!Life21On||!folkReady||(uint)slot>=folks.Length||scene==0||scene>4)return -1;
            var f=folks[slot];
            if(!f.alive||f.pinned||f.hurt||f.rag!=null||f.life21!=0||f.lead>=0||f.partner>=0||f.act!=Doing.None||
               f.jogger||f.flee>0||f.bump>0||f.state==FolkState.Crossing||f.state==FolkState.Waiting||
               f.state==FolkState.Sitting||Has(f,StreetKit.Item.Umbrella)||Life21Claimed(slot,f.id))return -1;
            foreach(var g in folks)if(g.alive&&g.lead==slot&&g.leadId==f.id)return -1;
            int count=0,free=-1;
            for(int i=0;i<life21Cast.Length;i++){
                if(life21Cast[i].scene==scene)count++;
                if(life21Cast[i].scene==0&&free<0)free=i;
            }
            if(free<0||count>=(scene==1?2:scene==4?6:3))return -1;
            life21Cast[free]=new Life21Actor{scene=scene,id=f.id,slot=slot,goal=f.map};
            f.life21=scene;f.life21First=first;f.speed=Mathf.Max(1,f.speed);
            f.gawk=f.gawkWait=0;f.state=FolkState.Walking;
            return free;
        }
        int Life21Make(Vector2 at,float heading,byte scene,float first,float lift=0){
            if(!folkReady||town.InBuilding(at)||ParkedAt(at,.24f)||!FolkFree(at,.5f))return -1;
            int slot=FolkSlot();
            if(slot<0)return -1;
            var f=FolkMake(slot,at,heading);
            f.jogger=false;f.speed=1.42f;f.wear=0;f.lift=lift;f.pace=0;
            int actor=Life21Take(slot,scene,first);
            if(actor<0)FolkRemove(slot);
            return actor;
        }
        bool Life21Hidden(Vector2 at)=>!Valley.Visible(data.World(at,1),1.2f)||!Street13Line(FolkEye,at);
        void Life21Go(int actor,Vector2 goal,float pace,bool road=false,bool backwards=false){
            if(!Life21Has(actor,out var f))return;
            ref var a=ref life21Cast[actor];
            if((a.goal-goal).sqrMagnitude>.01f||!a.moving){
                a.best=(goal-f.map).magnitude;a.blocked=0;
            }
            a.goal=goal;a.pace=pace;a.moving=(goal-f.map).sqrMagnitude>((a.scene==5||a.scene==1) ? .0001f:.0225f);
            a.backwards=backwards;a.facing=false;a.road=road;
            if(!road)a.roadTime=0;
        }
        bool Life21There(int actor)=>!Life21Has(actor,out _)||!life21Cast[actor].moving;
        void Life21Face(int actor,Vector2 at){
            if(!Life21Has(actor,out _))return;
            life21Cast[actor].face=at;life21Cast[actor].facing=true;
        }
        void Life21Pose_(int actor,Life21Pose pose){
            if(!Life21Has(actor,out var f))return;
            if(f.life21Pose!=pose){f.life21PoseIn=0;f.life21Pose=pose;}
            f.act=pose==Life21Pose.Speak?Doing.Talk:pose==Life21Pose.Film?Doing.Phone:Doing.None;
        }
        void Life21Phone(int actor){
            Life21Pose_(actor,Life21Pose.Listen);
            if(Life21Has(actor,out var f))f.act=Doing.Phone;
        }
        bool Life21ClearStep(Folk f,Vector2 next)=>Life21ClearStep(f,f.map,next,false);
        bool Life21ClearStep(Folk f,Vector2 from,Vector2 next,bool returning,bool planning=false){
            if(FolkCarStep(from,next,planning?.34f:.25f)||FolkBumps(from,next,returning)||
               ParkedAt(next,planning?.33f:.24f)||town.InBuilding(next))return false;
            if(returning){
                if(Shove129Player(from,next,planning))return false;
                foreach(int slot in NearPeople22(next,1)){
                    var person=folks[slot];
                    if(person==f||!person.alive)continue;
                    float gap=(next-person.map).sqrMagnitude;
                    if(gap<(planning?.36f:.25f)&&gap<(from-person.map).sqrMagnitude)return false;
                }
                return true;
            }
            foreach(var other in folks){
                if(other==f||!other.alive)continue;
                float d=(next-other.map).sqrMagnitude;
                if(d<.25f&&d<(f.map-other.map).sqrMagnitude)return false;
            }
            return true;
        }
        bool Wreck124WalkClear(Folk f,Vector2 target)=>Wreck124WalkClear(f,f.map,target,false);
        bool Wreck124WalkClear(Folk f,Vector2 from,Vector2 target,bool returning){
            var delta=target-from;
            int steps=Mathf.CeilToInt(delta.magnitude/.2f);
            // Leave room for a corner between samples, even when starting against a bumper.
            if(returning&&steps>0&&!Life21ClearStep(f,from,from+delta.normalized*.01f,true,planning:true))return false;
            var previous=from;
            for(int i=1;i<=steps;i++){
                var next=from+delta*((float)i/steps);
                if(!Life21ClearStep(f,previous,next,returning,planning:returning))return false;
                if(returning)previous=next;
            }
            return true;
        }
        void Wreck124Landing(Folk f){
            // A follower can stop half a step short when the leader arrives.
            for(int k=-1;k<12;k++){
                var p=k<0?f.goal:f.map+Direction(k*Mathf.PI/6)*.8f;
                var d=p-f.map;
                if(d.sqrMagnitude>4||d.sqrMagnitude<.0001f||folkWalks.Kind(p)!=FolkWalks.Walk||
                   FolkOnRoad(p)||!Wreck124WalkClear(f,p))continue;
                f.lead=-1;f.want=Heading(d);f.think=.6f;
                f.curb100=d.normalized;
                return;
            }
        }
        bool Life21Step(Folk f,float dt){
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            try{return Life21Move(f,dt);}
            catch(System.Exception e){Life21Fault(e);return false;}
            finally{life21Costs[0]+=System.Diagnostics.Stopwatch.GetTimestamp()-start;}
        }
        bool Life21Move(Folk f,float dt){
            if(!Coop29OwnCrowd||dt<=0)return false;
            if(f.flee>0||f.bump>0){
                f.life21Road=folkWalks.Kind(f.map)!=FolkWalks.Walk;
                Life21SlideDrop(f);
                return false;
            }
            for(int i=0;i<life21Cast.Length;i++){
                ref var a=ref life21Cast[i];
                if(a.id!=f.id||a.scene!=f.life21||!Life21Has(i,out var person)||person!=f)continue;
                f.gawk=f.gawkWait=0;
                if(a.slide!=0){Life21Slide(ref a,f,dt);return true;}
                var delta=a.goal-f.map;
                float distance=delta.magnitude;
                // A return trip must get across the raster boundary, even if
                // the nearest point on the pavement is less than a step away.
                if(distance<((a.scene==5||a.scene==1) ? .01f:.15f)){a.moving=false;a.stalls=0;}
                Vector2 look=a.facing?a.face-f.map:a.moving?(a.backwards?-delta:delta):default;
                if(look.sqrMagnitude>.001f)f.heading=FolkTurn(f.heading,Heading(look),dt*4.5f);
                Vector2 move=default;
                if(a.moving){
                    float pace=Mathf.Min(a.pace,distance/dt);
                    var dir=delta.normalized;
                    if(!a.facing&&Vector2.Dot(Direction(f.heading),a.backwards?-dir:dir)<.45f)pace=0;
                    move=dir*pace;
                    bool returning=a.scene==1&&life21Stage==Life21Stage.Back;
                    if(!Life21ClearStep(f,f.map,f.map+move*dt,returning)){
                        move=default;
                        // A new obstacle invalidates the leg. Sidestepping can trap us at the bumper.
                        if(returning){a.moving=false;a.stalls++;}
                        else if(a.scene==5){
                            var side=new Vector2(-dir.y,dir.x)*pace;
                            if(Life21ClearStep(f,f.map+side*dt))move=side;
                            else if(Life21ClearStep(f,f.map-side*dt))move=-side;
                        }
                    }
                    if(distance<a.best-.08f){a.best=distance;a.blocked=0;}
                    else if((a.blocked+=dt)>=2){
                        a.moving=false;a.blocked=0;
                        if(++a.stalls>=2&&a.scene!=5){Life21Give(i,Life21Exit.Walk,f.map);return true;}
                    }
                }
                Rag10Walk(f,move,dt,a.backwards);
                if(a.road)a.roadTime+=dt;
                f.life21Road=a.road&&(a.scene==5||a.roadTime<12)&&folkWalks.Kind(f.map)!=FolkWalks.Walk;
                return true;
            }
            return false;
        }
        // The hips stay low until they clear the sill. Entry retraces the same path.
        const float Life21SeatLift=-.62f;
        const float life21Open36=.18f,life21Clear36=.60f,life21Stand36=.88f;
        // Struck or frightened halfway out: from there on the person moves freely, never back onto the seat's line.
        void Life21SlideDrop(Folk f){
            for(int i=0;i<life21Cast.Length;i++)if(life21Cast[i].scene!=0&&life21Cast[i].id==f.id)life21Cast[i].slide=0;
        }
        void Life21Slide(ref Life21Actor a,Folk f,float dt){
            // Board18 can show one moving door. Let the other driver finish first.
            if(a.slide>0&&a.slid==0||a.slide<0&&a.slid==1){
                if(Board18Busy){f.vel=default;f.pace=0;return;}
                for(int i=0;i<life21Cast.Length;i++){
                    ref var other=ref life21Cast[i];
                    if(other.slide!=0&&other.slid>0&&other.slid<1&&other.id!=f.id){
                        f.vel=default;f.pace=0;
                        return;
                    }
                }
            }
            var panel=Neighborhood.Player18;
            if(panel.preparing38&&!Life21Dedicated&&a.slid>0&&a.slid<1){f.vel=default;return;}
            a.slid=Mathf.MoveTowards(a.slid,a.slide>0?1:0,dt/1.15f);
            var before=f.map;
            float cross=Mathf.SmoothStep(0,1,Mathf.InverseLerp(life21Open36,life21Clear36,a.slid));
            f.map=Vector2.Lerp(a.seat,a.door,cross);
            f.vel=(f.map-before)/dt;f.pace=0;
            float ground=folkWalks.Kind(a.door)!=FolkWalks.None?folkWalks.Lift(a.door):0;
            f.lift=ground+Life21SeatLift*Mathf.SmoothStep(1,0,Mathf.InverseLerp(life21Clear36,life21Stand36,a.slid));
            f.heading=FolkTurn(f.heading,Heading(a.door-a.seat),dt*5);
            if(a.slide>0&&a.slid>=1)a.slide=0;
        }
        // The crowd has already posed the legs relative to the lowered seat.
        void Life21SlideLate32(){
            if(coop16Client&&guestDoor38!=0&&!Board18Busy)
                Panel38(guestType38,guestAt38,guestDoor38<0,Mathf.Abs(guestDoor38));
            if(!Life21On||life21Stage==Life21Stage.Idle)return;
            Life21DoorLate32();
            for(int i=0;i<life21Cast.Length;i++){
                ref var a=ref life21Cast[i];
                if(a.slide==0||!Life21Has(i,out var f)||!Life21Rig(f,out var rig))continue;
                // A short driver's hips sit on the same seat as a tall driver's.
                float seated=Mathf.SmoothStep(1,0,Mathf.InverseLerp(life21Clear36,life21Stand36,a.slid));
                var hips=rig.pelvis.position;
                rig.pelvis.position=Vector3.Lerp(hips,data.World(f.map,.41f),seated);
                var left=Life21Ankle36(in a,f,rig,rig.left);
                var right=Life21Ankle36(in a,f,rig,rig.right);
                rig.pelvis.position-=Vector3.up*Mathf.Max(Folk9Drop(rig.left,left),Folk9Drop(rig.right,right));
                Life21Foot32(rig,rig.left,left);
                Life21Foot32(rig,rig.right,right);
                // The hands rest on the knees after the legs have bent.
                if(f.life21Pose==Life21Pose.Crouch){
                    Life21Gesture(rig,rig.left,Life21Pose.Crouch,f.scale,0);
                    Life21Gesture(rig,rig.right,Life21Pose.Crouch,f.scale,0);
                }
            }
        }
        Vector3 Life21Ankle36(in Life21Actor a,Folk f,CastRig rig,BodySide leg){
            // Lead with one leg, then put weight on both feet before standing.
            float lead=leg.sign<0?.17f:.09f;
            float step=Mathf.SmoothStep(0,1,Mathf.InverseLerp(life21Open36,life21Clear36-lead,a.slid));
            var p=Vector2.Lerp(a.seat,a.door,step);
            var target=new Vector3(p.x,0,-p.y)+rig.body.right*(leg.sign*.115f*f.scale);
            target+=rig.body.forward*(.24f*f.scale*(1-step));
            // Limit the reach on wide cars without lifting a shoe off the road.
            var hip=leg.thigh.position;
            var offset=Vector3.ProjectOnPlane(target-hip,Vector3.up);
            target=hip+Vector3.ClampMagnitude(offset,.58f*f.scale);
            p=Move10Map(target);
            float lift=folkWalks.Kind(p)!=FolkWalks.None?folkWalks.Lift(p):0;
            target.y=data.Height(p)+lift+.004f+leg.heelHeight*f.scale;
            return target;
        }
        // A dedicated host sends the same side even though it never draws the car.
        float Swing38(Neighbor car){
            if(car==null||life21Stage!=Life21Stage.Out&&life21Stage!=Life21Stage.Back)return 0;
            foreach(var d in life21Pair){
                if(d.car!=car||d.uid!=car.uid||!Life21Has(d.actor,out _))continue;
                ref var a=ref life21Cast[d.actor];
                if(a.slide==0||a.slid<=0||a.slid>=1||Life21Loose(car)==null||
                   Wreck31Dead(Wreck31Traffic(car))||Crash8Pose(car).m11<=0)return 0;
                return d.side*Mathf.SmoothStep(0,1,Mathf.Min(a.slid/life21Open36,(1-a.slid)/(1-life21Stand36)));
            }
            return 0;
        }
        void Life21DoorLate32(){
            if(Board18Busy)return;
            foreach(var d in life21Pair){
                float swing=Swing38(d.car);
                if(swing==0)continue;
                Panel38(d.car.type,Crash8Pose(d.car).GetPosition(),swing<0,Mathf.Abs(swing));
                return;
            }
        }
        static void Panel38(int type,Vector3 at,bool left,float swing){
            var open=Neighborhood.Player18;
            var parts=Cars18.Body(Cars18.Have21(type)).pieces;
            for(int j=0;j<parts.Length&&j<open.door.Length;j++){
                if(parts[j].part!=(left?"door_fl":"door_fr"))continue;
                open.on=true;open.at=at;open.steer=0;
                System.Array.Clear(open.door,0,open.door.Length);
                open.door[j]=swing;
                return;
            }
        }
        static void Life21Foot32(CastRig rig,BodySide leg,Vector3 goal){
            var side=rig.body.right*leg.sign;
            Reach(leg.thigh,leg.knee,leg.ankle,goal,rig.body.forward+Vector3.up+side*.15f);
            leg.ankle.rotation=rig.body.rotation*leg.restFoot;
        }
        void Life21Release(int i,Folk f,bool remove){
            int slot=life21Cast[i].slot;
            life21Cast[i]=default;
            // Preserve the last rendered pose only for this person's fade back to walking.
            var motion=f.life21Motion;
            float yaw=f.life21Yaw,pitch=f.life21Pitch;
            f.Life21Fresh();
            if(!remove){f.life21Motion=motion;f.life21Yaw=yaw;f.life21Pitch=pitch;}
            f.act=Doing.None;f.want=f.heading;f.think=f.clock=0;
            if(remove)FolkRemove(slot);
        }
        // Eight clear metres, as near to this bearing as the pavement allows. A walk two metres wide
        // leaves only a few degrees to either side of its own line.
        bool Life21Runway(Vector2 p,float bearing,out Vector2 dir){
            for(int k=0;k<48;k++){
                dir=Direction(bearing+((k+1)/2)*(k%2==0?1:-1)*Mathf.PI/24);
                if(FolkRun(p,dir,8.4f)>=8)return true;
            }
            dir=default;return false;
        }
        void Life21Give(int actor,Life21Exit how,Vector2 from){
            if(!Life21Has(actor,out var f))return;
            ref var a=ref life21Cast[actor];
            Life21Pose_(actor,Life21Pose.None);
            Life21ClearBlow(f);
            a.moving=a.facing=false;
            if(a.slide<0)a.slide=1;
            if(how==Life21Exit.Flee){
                if(Life21Runway(f.map,Heading(f.map-from),out var way)){f.fleeWay=way;f.fleeWait=0;f.flee=1.8f;}
                if(f.flee<=0)how=Life21Exit.Hurry;
            }
            if(how==Life21Exit.Hurry)f.speed=Mathf.Max(f.speed,1.8f);
            if(how!=Life21Exit.Phone&&a.slide==0&&f.rag==null&&f.flee<=0&&f.bump<=0&&folkWalks.Kind(f.map)==FolkWalks.Walk){
                Life21Release(actor,f,false);return;
            }
            a.scene=f.life21=5;a.age=a.wait=0;a.road=true;f.life21Road=folkWalks.Kind(f.map)!=FolkWalks.Walk;
            if(how==Life21Exit.Phone){a.wait=4;Life21Phone(actor);}
        }
        void Life21CastTick(float dt,bool sweep){
            if(folks==null)return;
            for(int i=0;i<life21Cast.Length;i++){
                ref var a=ref life21Cast[i];
                if(a.scene==0)continue;
                if(!Life21Has(i,out var f)){a=default;continue;}
                if((f.map-player).sqrMagnitude>138*138||!town.Resident(Cell(f.map))&&Life21Hidden(f.map)){
                    Life21Release(i,f,true);continue;
                }
                a.age+=dt;
                if(f.rag!=null)a.slide=0;
                if(a.scene!=5){
                    if(a.age>(a.scene==1?96:a.scene==4?36:46)||a.scene!=1&&
                       (life21Stop==Life21Stop.EndNow||Life21Event(f.map)))Life21Give(i,Life21Exit.Walk,f.map);
                    continue;
                }
                if(f.rag!=null||f.flee>0||f.bump>0||a.slide!=0)continue;
                if(a.chasing){
                    if(a.moving&&a.age<3)continue;
                    a.moving=a.chasing=false;
                    a.wait=folkWalks.Kind(f.map)==FolkWalks.Walk?4:0;
                    Life21Face(i,player);
                }
                if((a.wait-=dt)>0)continue;
                if(folkWalks.Kind(f.map)==FolkWalks.Walk){Life21Release(i,f,false);continue;}
                // A visible driver can be stuck retrying the same walk across the wreck.
                // Hand the trip home to the ordinary crossing code, which goes round bumpers.
                if(a.age>10&&a.moving&&folkWalks.Kind(a.goal)==FolkWalks.Walk){
                    f.from=f.map;f.goal=a.goal;f.state=FolkState.Crossing;
                    Life21Release(i,f,false);continue;
                }
                if(a.age>30&&Life21Hidden(f.map)){Life21Release(i,f,true);continue;}
                if(a.moving)continue;
                a.wait=.5f;
                if(a.stalls==0&&SidewalkNear(f.map,out var walk)&&folkWalks.Kind(walk)==FolkWalks.Walk&&
                   (walk-f.map).sqrMagnitude>.0001f){
                    Life21Go(i,walk,1.65f,true);continue;
                }
                // A mapped pavement can end short of the walk raster.
                for(int ring=1;ring<=(a.age>10?20:10)&&!a.moving;ring++)for(int k=0;k<12;k++){
                    var p=f.map+Direction((k+a.stalls)*Mathf.PI/6)*ring;
                    if(folkWalks.Kind(p)!=FolkWalks.Walk||!StreetRoom(p))continue;
                    Life21Go(i,p,1.65f,true);break;
                }
            }
            if(!sweep)return;
            for(int slot=0;slot<folks.Length;slot++){
                var f=folks[slot];
                if(!f.alive||Factions28Member(f))continue;
                if(f.life21==0){
                    if(f.state==FolkState.Walking&&f.act==Doing.None&&f.vel.sqrMagnitude<.04f&&
                       !f.pinned&&f.rag==null&&f.flee<=0&&f.bump<=0&&f.park100==null&&
                       folkWalks.Kind(f.map)==FolkWalks.None&&!Life21Claimed(slot,f.id))Wreck124Landing(f);
                    continue;
                }
                bool owned=false;
                foreach(var a in life21Cast)if(a.scene==f.life21&&a.slot==slot&&a.id==f.id){owned=true;break;}
                if(!owned&&!Life21Claimed(slot,f.id)){f.Life21Fresh();f.act=Doing.None;}
            }
        }
        void Life21CastReset(){
            if(folks!=null)foreach(var f in folks)if(f!=null){
                if(f.life21Attention.watching&&f.gawkAt==f.life21Attention.watchAt)f.gawk=f.gawkWait=0;
                if(f.life21!=0)f.act=Doing.None;
                f.Life21Fresh();
            }
            System.Array.Clear(life21Cast,0,life21Cast.Length);
        }
    }
}
