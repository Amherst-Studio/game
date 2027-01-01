using System;
using System.Collections.Generic;
using UnityEngine;
using Amherst.Net16;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // ------------------------------------------------------------ traffic, host
        // Streets round a guest who is far from the host get their own share of cars.
        readonly int[] coop29Targets=new int[Net16Session.MaxPeers];
        void Coop16CountCars(){
            Array.Clear(coop29Targets,0,coop29Targets.Length);
            int demand=trafficTarget;
            coop16FarWant=coop16FarCars=0;
            var mine=player;
            for(int id=1;id<coop16Guests.Length;id++){
                if(!Coop16Away(id,out var map))continue;
                bool shared=false;
                for(int j=1;j<id;j++)if(Coop16Away(j,out var other)&&(other-map).sqrMagnitude<200*200)shared=true;
                if(shared)continue;
                player=map;
                try{demand+=coop29Targets[id]=DensityTarget();}
                finally{player=mine;}
            }
            float share=Mathf.Min(1,(PoolCars-4f)/Mathf.Max(1,demand));
            for(int id=1;id<coop29Targets.Length;id++)
                coop16FarWant+=coop29Targets[id]=Mathf.RoundToInt(coop29Targets[id]*share);
            trafficTarget=Mathf.Min(PoolCars-4-coop16FarWant,Mathf.RoundToInt(trafficTarget*share));
            foreach(var car in traffic)if((car.lane-player).sqrMagnitude>320*320)coop16FarCars++;
        }
        void Coop16SpawnAround(){
            var mine=player;
            for(int k=1;k<Net16Session.MaxPeers;k++){      // a server's players are 1 to 4
                int id=1+(coop16Turn++%(Net16Session.MaxPeers-1));
                if(!Coop16Away(id,out var map))continue;
                int near=0;
                foreach(var car in traffic)if((car.lane-map).sqrMagnitude<285*285)near++;
                player=map;
                try{
                    if(near<coop29Targets[id]&&traffic.Count<PoolCars-2){
                        int count=GatherSites(near<4?30:75,285);
                        for(int i=0;i<12;i++)if(TrySpawn(count,near<4))break;
                    }
                }finally{player=mine;}
                return;
            }
        }
        // The other players, to the host's cars.
        void Coop16Obstacles(Neighbor car,Vector2 lane,Vector2 dir,Overpasses.Deck level,ref float following,ref bool wait){
            for(int id=coop16Client?0:1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(id==Coop16Me||!g.here||!g.heard||(g.flags&(F16Walking|F16Riding))!=F16Walking||Coop29Phone(g))continue;
                var rel=g.map-lane;
                float ahead=Vector2.Dot(rel,dir);
                if(ahead>0&&ahead<30&&Mathf.Abs(rel.x*dir.y-rel.y*dir.x)<1.85f){
                    following=Mathf.Min(following,QueueSpeed(ahead+1.5f,0));
                    if(ahead<9)wait=true;
                }
            }
            for(int i=0;i<coop29SolidCount;i++){
                ref var box=ref coop29Solids[i];
                var rel=box.map-lane;
                float ahead=Vector2.Dot(rel,dir);
                if(ahead<=0||ahead>=30||Mathf.Abs(rel.x*dir.y-rel.y*dir.x)>box.size.x*.5f+.88f)continue;
                if(Mathf.Abs(box.at.y-data.spans.Position(lane,level,0).y)>2.5f)continue;
                following=Mathf.Min(following,QueueSpeed(ahead-(box.size.x<1?.9f:0),Mathf.Max(0,box.speed*Vector2.Dot(dir,box.forward))));
                if(ahead<9)wait=true;
            }
        }

        // All vehicle collision consumers use these same poses and dimensions.
        struct Coop29Solid {
            public Vector2 map,forward;public Vector3 at,size;
            public Quaternion turn;public int seat;public float speed;
            public BoxCollider collider;
        }
        readonly Coop29Solid[] coop29Solids=new Coop29Solid[256+Coop16CarsMost+20];
        int coop29SolidCount;
        partial void Coop29ReadCar(int index,ref Coop29ShotCar car,ref bool found){
            if(index>=coop29SolidCount)return;
            ref var b=ref coop29Solids[index];
            car=new Coop29ShotCar{map=b.map,forward=b.forward,at=b.at,size=b.size,speed=b.speed,seat=b.seat};
            found=true;
        }
        void Coop29Box(Vector3 at,Quaternion turn,int type,int seat,float velocity=0,bool bike=false,bool parked78=false){
            ref var box=ref coop29Solids[coop29SolidCount++];
            box.at=at;box.turn=turn;box.seat=seat;box.speed=velocity;
            box.map=new Vector2(at.x,-at.z);var f=turn*Vector3.forward;box.forward=new Vector2(f.x,-f.z).normalized;
            box.size=bike?new Vector3(.62f,1.08f,2.06f):type<0?new Vector3(1.93f,.76f,4.3f):
                new Vector3(Valley.CarWidth[type],parked78?.76f:1.18f,Valley.CarLength[type]);
            bool near=(coop16ServerOn?Coop16Nearest2(box.map):(box.map-player).sqrMagnitude)<85*85;
            if(near){
                if(!box.collider){
                    var go=new GameObject("Co-op vehicle");
                    go.transform.SetParent(coop16Root,false);
                    var rb=go.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
                    box.collider=go.AddComponent<BoxCollider>();
                }
                box.collider.size=box.size;
                box.collider.center=new Vector3(0,bike?.56f:type<0||parked78?.64f:.79f,0);
                box.collider.transform.SetPositionAndRotation(at,turn);
            }
            if(box.collider&&box.collider.enabled!=near)box.collider.enabled=near;
        }
        void Coop29RefreshBoxes(){
            // The dedicated server runs this tick without drawing a wardrobe.
            if(!coop16Client)Lord128Flush();
            int was=coop29SolidCount;coop29SolidCount=0;
            for(int id=0;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];if(id==Coop16Me||!g.here||!g.heard)continue;
                if((g.flags&F16Parked)!=0)
                    Coop29Box(data.World(g.parkedMap,g.lift-.012f),data.Orientation(g.parkedMap,g.parkedHeading),g.shape78,id,g.bailKind70==16?g.bailSpeed70:0,parked78:true);
                if(g.bailKind70==32)
                    Coop29Box(data.World(g.bailMap70),data.Orientation(g.bailMap70,g.bailYaw70),g.type,id,g.bailSpeed70);
                if((g.flags&(F16Walking|F16Riding))!=0&&!Coop29Phone(g)||g.pose.pose==Lake27BoatPose)continue;
                if(!g.track.Sample(Coop16Now,out var at,out float yaw))continue;
                Coop29Box(at,Quaternion.Euler(g.pitch,yaw*Mathf.Rad2Deg,g.roll),
                    (g.flags&F16Other)!=0||Coop29Phone(g)?g.type:g.shape78,id,g.speed,(g.flags&F16Triumph)!=0);
            }
            foreach(var slot in street13Left)Coop29Box(slot.pose.GetPosition()+Vector3.up*Upgrades20Parked(in slot),slot.pose.rotation,slot.type,-1);
            if(coop16Client)for(int i=0;i<coop16CarCount;i++){
                var c=coop16Cars[i];if((c.flags&2)!=0)Coop29Box(c.at,c.turn,c.type,-1);
            }
            for(int i=0;i<2;i++)if(coop29Mounts[i].number!=0&&Coop29Pilot(i)<0){
                if(i==Coop29Cycle&&Bike29Actor>=0)continue;
                var m=coop29Mounts[i];var p=Coop29At(m);
                Coop29Box(data.World(p,0),data.Orientation(p,m.yaw),-1,-1,0,true);
            }
            Summon124Boxes();
            for(int i=coop29SolidCount;i<was;i++)if(coop29Solids[i].collider)coop29Solids[i].collider.enabled=false;
        }
        readonly double[] coop29Bumped=new double[PoolCars];
        readonly Coop29Rate[] coop29BumpRates=new Coop29Rate[Net16Session.MaxPeers];
        const float BumpShare440=.56f;
        void Coop29Push(Neighbor c,float closing,float into){
            // PhysX has already slowed the chassis by the time it reports contact.
            var v=Vector3.ClampMagnitude(crash8PreVelocity,30)*BumpShare440;
            int i=(c.uid&65535)%PoolCars;
            string refused=!motoring||c.ride14?"not driving":into<=0?"moving away":
                Coop16Now<coop29Bumped[i]?"repeat":v.sqrMagnitude<.25f?"slow":null;
#if AMHERST_TESTS
            if(checkingPair440)Contact440(c,closing,into,refused);
#endif
            if(refused!=null)return;
            var hit=new Coop29Bump{uid=c.uid&65535,stamp=Coop16Stamp,x=v.x,z=v.z,whereX=128,whereZ=128};
            var w=Coop16Begin16(C29Bump);hit.Write(w);
            bool sent=coop16On&&w.Ok&&coop16.Send(0,w.Data,w.Length,true);
            if(sent)coop29Bumped[i]=Coop16Now+.21;
#if AMHERST_TESTS
            if(checkingPair440)Sent440(hit,sent);
#endif
        }
        static Vector3 BumpPush440(in Coop29Bump bump,float speed)=>
            Vector3.ClampMagnitude(new Vector3(bump.x,0,bump.z),Mathf.Min(18,Mathf.Abs(speed)*.7f+2));

        static float BumpClosing440(Neighbor c,in Coop29Bump bump,Vector2 map,float yaw,float speed,out float into){
            BoxGap(map,Direction(yaw),Rage27GuestLength,Rage27GuestWidth,
                c.lane,c.Facing,BodyLength(c),BodyWidth(c),out var normal);
            into=Vector2.Dot(SolidMap(BumpPush440(bump,speed)),normal)/BumpShare440;
            return into-c.speed*Vector2.Dot(c.Facing,normal);
        }
        partial void Coop29HearBump(int from,in Coop29Bump bump){
            var g=coop16Guests[from];
            // Both stamps are on the guest's 31-bit clock. Either packet can arrive first.
            int delta=unchecked((bump.stamp-g.stamp)<<1)>>1;
            double now=Coop16Now;
            string refused=!g.here||!g.heard?"missing pose":(g.flags&(F16Walking|F16Riding|F16Down))!=0?"not driving":
                now-g.last>Coop29RewindSeconds||Math.Abs(delta)>Coop29RewindSeconds*1000?"stale pose":
                !coop29BumpRates[from].Take(now)?"rate":null;
            Neighbor c=null;
            Vector2 map=default;float yaw=0,speed=0;
            if(refused==null&&!g.track.BeforeBump440(bump.stamp,out map,out yaw,out speed))refused="missing approach";
            if(refused==null){
                foreach(var car in traffic)if((car.uid&65535)==bump.uid){c=car;break;}
                refused=c==null?"unknown car":c.ride14?"ride":(c.lane-map).sqrMagnitude>144?"distance":
                    c.crash8!=0?"already loose":null;
            }
            var v=BumpPush440(bump,g.speed);
            if(refused==null)refused=v.sqrMagnitude<.15f?"slow":!Crash8Wake(c)?"no loose body":null;
#if AMHERST_TESTS
            if(checkingPair440)Received440(bump,g,c,delta,refused);
#endif
            if(refused!=null)return;
            float closing=BumpClosing440(c,bump,map,yaw,speed,out float into);
            Rage27Hit(c,closing,into,from);
            if(closing>1&&into>0)Strike(c,closing);
            PatrolImpact76(from,false);
            var rb=crash8Cars[c.crash8-1].body;
            rb.AddForceAtPosition(v,rb.ClosestPointOnBounds(data.World(map,.6f)),ForceMode.VelocityChange);
        }

        // A player target uses a negative seat code so every 16-bit traffic ID is available.
        int pursuer440=-1,quarry440;
        void Coop16SendCars(int id,Vector2 map){
            if(!trafficLive)return;
            var w=CarSnapshot440(map);
            coop16.Send(id,w.Data,w.Length,false);
        }
        Net16Writer CarSnapshot440(Vector2 map){
            var w=Coop16Begin16(C16Cars);
            w.I32(Coop16Stamp);
            bool chase=rage27Stage==Rage27Stage.Chase&&!following440;
            w.Byte(!chase?0:target440==null?rage27Peer+1:255);
            if(chase){
                w.U16(rage27Uid);
                if(target440!=null)w.U16(targetId440);
            }
            int countAt=w.Length,n=0;w.Byte(0);
            // The duty tail also carries the empty seat and door, even without rounds.
            bool roles=RoutineOn22;
            // Reserve the duty tail and the largest record (27 bytes loose, 19 responding).
            // 1059 + 27 + 1 fits the 1100-byte unreliable payload.
            for(int pass=0;pass<2;pass++)
            for(int i=0;i<traffic.Count&&n<Coop16CarsMost&&w.Length+n<1060;i++){
                var car=traffic[i];
                bool priority=car.bus30Leg>=0||car.manners22.Priority||RescueRole505(car.manners22.job)||
                    car.manners22.move==Move22.GiveWay||car.manners22.relief>0||chase&&(car==rage27Car||car==target440);
                if(priority!=(pass==0))continue;
                if(car.ride14&&(aboard14||summon124Active))continue;
                if((car.lane-map).sqrMagnitude>Coop16CarReach*Coop16CarReach)continue;
                bool thrown=car.crash8!=0&&!Life21Rests(car);
                int paint=car.color<0?3:car.color%12;      // a friend's car has a paint of its own, which the wire cannot say
                int look=Cars124Code(car.type,paint);
                int flags=(car.braking?1:0)|(thrown?2:0)|Flags22(car);
                w.U16(car.uid&0xffff);w.Byte((look>>4)|((look&15)<<4));w.Byte(flags);
                // After the records: the round (bits 0-3), the horn, an empty seat and the moving door.
                float swing=Swing38(car);
                carRoles22[n]=(byte)((roles?(int)car.duty22|(car.flash22?8:0):0)|(car.horn23.Active23(Valley.Time)?16:0)|(DriverOut23(car)?32:0)|(swing<0?64:swing>0?128:0));
                w.U16(car.road.id&0xffff);w.Byte(car.road.id>>16);
                if(thrown){
                    var pose=Crash8Pose(car);var at=pose.GetColumn(3);var turn=pose.rotation;
                    w.Fixed32(at.x,100);w.Fixed32(at.y,100);w.Fixed32(at.z,100);
                    w.Fixed16(turn.x,32000);w.Fixed16(turn.y,32000);w.Fixed16(turn.z,32000);w.Fixed16(turn.w,32000);
                }else{
                    w.Fixed32(car.lane.x,100);w.Fixed32(car.lane.y,100);
                    w.Fixed16(Coop16Wrap(Heading(car.Facing)),10000);
                    w.Byte(Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(car.speed)*10),0,255));
                }
                if(!thrown&&RescueRole505((Job22)((flags>>4)&7)))
                    w.Byte((int)car.manners22.service505|(car.manners22.Siren505&&SirenYelp505(car)?4:0));
                n++;
            }
            w.Data[countAt]=(byte)n;
            w.Bytes(carRoles22,0,n);
            return w;
        }

        // A cut batch must leave the last picture and all its tracks intact.
        readonly Coop16Car[] traffic128Scratch=new Coop16Car[Coop16CarsMost];
        void Coop16HearCars(Net16Reader r){
            int stamp=r.I32(),target=r.Byte();
            int pursuer=target==0?-1:r.U16(),quarry=target==255?r.U16():-target;
            int n=r.Byte();
            if(!r.Ok||stamp<0||n>Coop16CarsMost||target!=255&&target>Net16Session.MaxPeers){r.Ok=false;return;}
            if(coop16CarsNewest>=0&&!Coop16Newer(stamp,coop16CarsNewest))return;
            int needed=0;
            for(int i=0;i<n;i++){
                var c=new Coop16Car();
                c.uid=r.U16();int look=r.Byte();
                int pair=Cars124Appearance((look>>4)|((look&15)<<4));
                c.type=pair&255;c.color=pair>>8;c.flags=r.Byte();
                c.road=r.U16();c.road|=r.Byte()<<16;
                if((c.flags&2)!=0){
                    c.at=new Vector3(r.Fixed32(100,Coop16Edge),r.Fixed32(100,Coop16Edge),r.Fixed32(100,Coop16Edge));
                    c.turn=new Quaternion(r.Fixed16(32000),r.Fixed16(32000),r.Fixed16(32000),r.Fixed16(32000));
                    if(c.turn.x*c.turn.x+c.turn.y*c.turn.y+c.turn.z*c.turn.z+c.turn.w*c.turn.w<.5f)r.Ok=false;else c.turn.Normalize();
                }else{
                    float x=r.Fixed32(100,Coop16Edge),y=r.Fixed32(100,Coop16Edge);
                    c.at=new Vector3(x,0,y);c.yaw=r.Fixed16(10000);c.speed=r.Byte()*.1f;
                    if(RescueRole505((Job22)((c.flags>>4)&7))){
                        int service=r.Byte();
                        c.yelp505=(service&4)!=0;
                        c.service505=(Service505)r.Index(service&~4,(int)Service505.Quiet+1);
                        if(c.yelp505&&c.service505!=Service505.Responding)r.Ok=false;
                    }
                }
                if(!r.Ok||c.type>=Cars18.Loaded||c.color>=12||c.road>=data.roads.Length||data.roads[c.road].points.Length<2){r.Ok=false;return;}
                if((c.flags&2)==0&&!coop16CarTracks.ContainsKey(c.uid))needed++;
                traffic128Scratch[i]=c;
            }
            if(needed>coop16Spare.Count||r.Left!=n){r.Ok=false;return;}
            for(int i=0;i<n;i++)traffic128Scratch[i].duty=r.Byte();

            double now=Coop16Now;
            for(int i=0;i<n;i++){
                var c=traffic128Scratch[i];
                if((c.flags&2)==0){
                    if(!coop16CarTracks.TryGetValue(c.uid,out var track)){
                        coop16CarTracks[c.uid]=track=coop16Spare.Pop();
                    }
                    track.Add(stamp,now,c.at,c.yaw,arc79:1);
                }else if(coop16CarTracks.TryGetValue(c.uid,out var loose79))loose79.Clear();
                coop16Cars[i]=c;
            }
            pursuer440=pursuer;quarry440=quarry;
            coop16CarCount=n;coop16CarsNewest=coop16CarStamp=stamp;coop16CarsHeard=true;
            if(coop16CarTracks.Count>n+24){
                coop16Gone.Clear();
                foreach(var pair in coop16CarTracks){
                    bool kept=false;
                    for(int i=0;i<n&&!kept;i++)kept=coop16Cars[i].uid==pair.Key;
                    if(!kept)coop16Gone.Add(pair.Key);
                }
                foreach(int uid in coop16Gone){var t=coop16CarTracks[uid];t.Clear();coop16Spare.Push(t);coop16CarTracks.Remove(uid);}
            }
        }
        float guestDoor38;
        int guestType38,guestUid38;
        Vector3 guestAt38;
        // In place of the guest's own traffic tick.
        void Coop16MirrorCars(float dt){
            double now=Coop16Now;
            Array.Clear(coop16Used,0,coop16Used.Length);
            traffic.Clear();
            float previous=guestDoor38;guestDoor38=0;
            for(int i=0;i<coop16CarCount;i++){
                var s=coop16Cars[i];
                if((s.flags&2)!=0)continue;
                int slot=-1;
                for(int k=0;k<PoolCars&&slot<0;k++)if(!coop16Used[k]&&carPool[k].uid==s.uid)slot=k;
                bool fresh=slot<0;
                for(int k=0;k<PoolCars&&slot<0;k++){
                    if(coop16Used[k])continue;
                    bool wanted=false;
                    for(int j=0;j<coop16CarCount&&!wanted;j++)wanted=coop16Cars[j].uid==carPool[k].uid;
                    if(!wanted)slot=k;
                }
                if(slot<0)continue;
                coop16Used[slot]=true;
                var car=carPool[slot];
                if(fresh){car.Fresh();car.uid=s.uid;}
                if(!coop16CarTracks.TryGetValue(s.uid,out var track)||!track.Sample(now,out var p,out float yaw))continue;
                if((s.duty&16)!=0)car.horn23.Request23(Valley.Time,1);else car.horn23=default;
                car.away23=(s.duty&32)!=0?car.uid:0;
                car.type=s.type;car.color=s.color;car.road=data.roads[s.road];car.step=1;car.to=1;
                var map=new Vector2(p.x,p.z);var forward=Direction(yaw);
                float roll=Roll79(map-car.lane,fresh||track.Shown==0?default:car.Facing,forward,s.type,dt,ref car.steer79);
                car.lane=car.position=car.at18=map;car.forward=car.facing18=forward;
                if(fresh||roll!=0||s.speed==0)car.backing79=roll<0;
                car.deck=data.spans.ForRoad(car.lane,car.road.id);
                car.speed=car.startSpeed=car.backing79?-s.speed:s.speed;car.traveled+=roll;car.braking=(s.flags&1)!=0;
                if(RoutineOn22)MirrorCar22(car,s.duty,fresh);
                car.manners22.service505=s.service505;car.manners22.yelp505=s.yelp505;
                Mirror22(car,s.flags,dt);
                if(car.crash8!=0)Crash8Release(car.crash8-1);      // a blow to it is not ours to play out
                if(((s.duty&192)!=0||s.uid==guestUid38&&previous!=0&&guestDoor38==0)&&!Wreck31Dead(Wreck31Traffic(car))){
                    float target=(s.duty&64)!=0?-1:(s.duty&128)!=0?1:0;
                    guestDoor38=Mathf.MoveTowards(s.uid==guestUid38?previous:0,target,dt/.12f);
                    guestUid38=s.uid;
                    guestType38=car.type;guestAt38=data.spans.Position(car.lane,car.deck,.012f);
                }
                traffic.Add(car);
            }
            // The car a friend fetches us in is ours alone: it is not in what the host sends.
            if(rideCar14!=null){
                if(traffic.Count>=PoolCars)traffic.RemoveAt(traffic.Count-1);
                int slot=traffic.Count;traffic.Add(rideCar14);
                rideCar14.startSpeed=rideCar14.speed;Trace14(rideCar14,slot);
                rideCar14.exitBlock99=ExitBlocker99(rideCar14);
                if(!Crash8Drive(rideCar14,dt)&&!Wreck31Dead(Wreck31Traffic(rideCar14)))Drive14(rideCar14,slot,dt);
                Facing18(rideCar14,dt);
            }
            PublishCars();
            // Loose cars have no lane mover, but their horns still reach the guest.
            for(int i=0;i<coop16CarCount&&Valley.CarCount<Valley.Cars.Length;i++){
                var s=coop16Cars[i];
                if((s.flags&2)==0||(s.duty&16)==0)continue;
                var f=s.turn*Vector3.forward;
                Valley.Cars[Valley.CarCount++]=new Valley.Car{
                    id=s.uid,type=s.type,map=SolidMap(s.at),pos=s.at,forward=f,heading=Heading(SolidMap(f)),
                    braking=true,horn23=true,length=Valley.CarLength[s.type],width=Valley.CarWidth[s.type]
                };
            }
            SubmitCars(dt);
            for(int i=0;i<coop16CarCount;i++){
                var s=coop16Cars[i];
                if(LooseService22(s.flags)||LooseCoach22(s))continue;
                if((s.flags&2)!=0)town.passing.Add(new Neighborhood.PassingCar{type=s.type,paint=s.color,cars128Id=Cars128Traffic(s.uid),pose=Matrix4x4.TRS(s.at,s.turn,Vector3.one)});
            }
            SolidStep(dt);
        }

        // A guest takes a car out of the traffic only once the host says it may.
        int coop16Asked=-1;Vector2 coop16AskedAt;float coop16AskedFacing;Overpasses.Deck coop16AskedDeck;int coop16AskedType,coop16AskedPaint;
        // True: the host has been asked. False: take it here and now.
        bool Coop16AskCar(Neighbor c){
            if(!coop16Client)return false;
            if(!coop16CarsHeard||coop29Pending[Coop29TakeCar].open)return true;
            if(coop16Asked>=0)return true;
            bus30GuestTaken=c.manners22.job==Job22.Bus;
            coop16Asked=c.uid&0xffff;coop16AskedAt=c.lane;coop16AskedFacing=Heading(c.forward);
            coop16AskedDeck=c.deck;coop16AskedType=c.type;coop16AskedPaint=c.color<0?3:c.color;
            var w=Coop16Begin16(C16TookCar);w.U16(coop16Asked);Coop16Send(w);
            return true;
        }
        void Coop16HearTaken(Net16Reader r){
            int uid=r.U16();bool yes=r.Bool();
            if(!r.Ok||uid!=coop16Asked)return;
            coop16Asked=-1;
            if(!yes){Tell("It got away",2);return;}
            for(int i=traffic.Count-1;i>=0;i--)if((traffic[i].uid&0xffff)==uid)Coop16RemoveCar(i);
            for(int i=0;i<coop16CarCount;i++)if(coop16Cars[i].uid==uid){coop16Cars[i]=coop16Cars[--coop16CarCount];break;}
            if(!Feet13||Move10Limp||Move10Busy||street13Outcome!=0||Coop16Riding||aboard14||rooms19Room!=null||
               Lake27Mounted||Bike29Riding||TriumphRiding||bus30Seat!=null||Board18Busy||bailRoll70||
               (player-coop16AskedAt).sqrMagnitude>64){
                Coop29ReturnCar(coop16AskedAt,coop16AskedFacing,Coop29Paint(coop16AskedType,coop16AskedPaint,bus30GuestTaken));return;
            }
            var at=coop16AskedAt;var side=Direction(coop16AskedFacing+Mathf.PI*.5f);
            Street13Enter(at,coop16AskedFacing,coop16AskedDeck,coop16AskedType,coop16AskedPaint,Cars128Traffic(uid));
            bus30Taken=bus30GuestTaken;
            if(Life21Mirroring)street13LastDriver=-1;else{Street13Driver(at-side*1.9f,at,coop16AskedType==Cars18.Muscle);Drivers23Match(uid);}
            Street13Crime(Street13HeatTake,1,street13LastDriver);
            Tell("You took the car",2.5f);
            Physics.SyncTransforms();
        }
        void Coop16RemoveCar(int i){
            var c=traffic[i];
            if(c.crash8!=0)Crash8Release(c.crash8-1);
            for(int k=0;k<SolidCount;k++)if(solids[k]!=null&&solids[k].car==c){solids[k].car=null;solids[k].go.SetActive(false);}
            traffic.RemoveAt(i);
        }
        void Coop16HearTook(int from,Net16Reader r){
            int uid=r.U16();var g=coop16Guests[from];
            if(!r.Ok)return;
            bool yes=false;
            for(int i=0;g.heard&&!yes&&i<traffic.Count;i++){
                var car=traffic[i];
                if((car.uid&0xffff)!=uid||car.ride14||(car.lane-g.map).sqrMagnitude>12*12)continue;     // the host's friend is not for taking
                var side=Direction(Heading(car.forward)+Mathf.PI*.5f)*1.9f;
                if(car.speed>Street13TakeSpeed+3||coop29HeldCar[from]!=0||Bus30Occupied(car)||Wreck31Dead(Wreck31Traffic(car)))break;
                Wreck31Move(Wreck31Traffic(car),Wreck31Taken(from));
                coop29Loans[from].cars128Id=Cars128Traffic(uid);
                coop29HeldCar[from]=Coop29Paint(car.type,car.color<0?3:car.color,car.manners22.job==Job22.Bus)+1;
                bool own21=Life21Owner(car,true);
                Coop16RemoveCar(i);
                if(!own21&&!DriverOut23(car)){
                    var kept=Coop29As(from);
                    try{if(kept.active){Street13Driver(car.lane-side,car.lane,car.type==Cars18.Muscle);Drivers23Match(car.uid);}}
                    finally{Coop29Back(kept);}
                }
                yes=true;
            }
            var w=Coop16Begin16(C16TookCar);w.U16(uid);w.Bool(yes);coop16.Send(from,w.Data,w.Length,true);
        }
        // A parked car from the map is gone for everybody.
        void Coop16TookMap(Vector3 where){
            if(!coop16On||coop16Client)return;
            var p=new Vector2(where.x,-where.z);Coop16DropMapCar(p);
            var key=Coop16CarKey(p);
            if(!coop16MapCars.Add(key))return;
            var w=Coop16Begin16(C16MapCar);w.U16(1);w.I32(key.x);w.I32(key.y);Coop16Send(w);
        }
        // Same centimetre grid as Fixed32(...,100) for immediate and late-join messages.
        static Vector2Int Coop16CarKey(Vector2 p)=>Neighborhood.Street13Key(p);
        const int Coop16Chunk=128;
        // All of them, for somebody joining.
        void Coop16SendMapCars(int to){
            int left=coop16MapCars.Count,room=0;Net16Writer w=null;
            foreach(var key in coop16MapCars){
                if(room==0){room=Mathf.Min(left,Coop16Chunk);left-=room;w=Coop16Begin16(C16MapCar);w.U16(room);}
                w.I32(key.x);w.I32(key.y);
                if(--room==0)coop16.Send(to,w.Data,w.Length,true);
            }
        }
        void Coop16HearMapCar(int from,Net16Reader r){
            int n=r.U16();
            if(!r.Ok||n<1||!coop16Client||n>Coop16Chunk){r.Ok=false;return;}
            for(int i=0;i<n;i++){
                var p=new Vector2(r.Fixed32(100,Coop16Edge),r.Fixed32(100,Coop16Edge));
                if(!r.Ok)return;

                coop16MapCars.Add(Coop16CarKey(p));
                Coop16DropMapCar(p);
            }
        }
        void Coop16DropMapCar(Vector2 p){
            town.Coop16Gone(p);             // for a block that is not loaded yet
            float gap=.1f;
            if(town.Street13MapCar(p,Valley.CarLength,Valley.CarWidth,ref gap,out _,out _,out var pose)&&
                Coop16CarKey(new Vector2(pose.m03,-pose.m23))==Coop16CarKey(p))town.Street13RemoveMapCar(pose);
            Street13Unsolid(p);
        }
    }
}
