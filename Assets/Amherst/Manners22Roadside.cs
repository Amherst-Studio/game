using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The lane and its junction reservations still belong to TrafficLife.
        // These are short excursions on clear, resident straight stretches.
        const int PlayerPass22=-22;
        readonly Solid8Shape[] nearby22=new Solid8Shape[96];
        int surveys22;
        // Gather during the existing path pass. Only these vehicles can
        // request room or be passed. A school stop never qualifies.
        readonly Neighbor[] requests22=new Neighbor[PoolCars];
        int requestCount22;
        static bool Courier22(Neighbor c)=>c.duty22==Duty22.Mail || c.duty22==Duty22.Delivery;
        void RequestRoom22(Neighbor c){
            ref var m=ref c.manners22;
            if(c.ride14 || c.crash8!=0 || c.gone || c.life21!=0)return;
            if(m.Priority || m.job==Job22.Delivery && m.move==Move22.Approach || m.move==Move22.Merge || m.move==Move22.GiveWay)
                requests22[requestCount22++]=c;
        }
        bool Unloading22(Neighbor c){
            if(c.duty22==Duty22.None)return c.manners22.move==Move22.Dwell &&
                (c.manners22.job==Job22.Delivery || c.manners22.job==Job22.Bus);
            if(c.duty22==Duty22.Bus)return false; // The school stop protects crossing children.
            var r=rounds22[(int)c.duty22-1];
            return r.car==c && r.HasCar && r.parked;
        }
        bool Passing22(Neighbor c,int id)=>mannersLive22 && (id!=PlayerPass22 || !walking) && c.manners22.move==Move22.Pass &&
            c.manners22.passing==id && c.manners22.delay<=0;

        // Only an existing flank contact may slide, and only without closing the gap.
        bool Stops126Parked(Neighbor c,Vector2 p,Vector2 f,float length,float width){
            foreach(var s in parkedNear){
                if(!Overlap(p,f,length+.35f,width+.18f,s.map,s.forward,s.length,s.width))continue;
                float before=BoxGap(c.lane,f,length,width,s.map,s.forward,s.length,s.width,out var normal);
                float after=BoxGap(p,f,length,width,s.map,s.forward,s.length,s.width,out _);
                if(before>0 || after<-.2f || after<before-.0001f || Mathf.Abs(Vector2.Dot(f,normal))>.05f ||
                   Mathf.Abs(Vector2.Dot(f,s.forward))<.99f)return true;
            }
            return false;
        }
        // Reject stale blocks, drop-offs, unpaved edges, buildings and parked bodies.
        bool Surface22(Neighbor c,Vector2 p,Vector2 f,bool apron,bool squeeze=false){
            float length=BodyLength(c),width=BodyWidth(c);
            if(squeeze?Stops126Parked(c,p,f,length,width):ParkedHitsCar(p,f,length+.35f,width+.18f))return false;
#if AMHERST_TESTS
            if(c==stops126Car)return Stops126Surface(p,f,length,width);
#endif
            var r=Right22(f);
            float w=width*.5f,l=length*.5f,h=data.Height(p);
            if(data.spans.At(p)!=null)return false;
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                var corner=p+f*(l*i*.92f)+r*(w*j*.92f);
                if(town.Paving(corner)!=1 && !(apron && town.KerbsideDriveway(corner)))return false;
                if(Mathf.Abs(data.Height(corner)-h)>.59f)return false;
            }
            var key=Cell(p);
            if(town.Tile(p)==null || data.lakes.Nearby(key) && data.lakes.Distance(p)>-l)return false;
            if(solid8==null || !solid8.cells.TryGetValue(key,out var cell) || cell.block!=town.Solid8Block(key))
                return false;
            int n=solid8.Query(p,l+w,nearby22);
            if(n>=nearby22.Length)return false;
            for(int i=0;i<n;i++){
                var s=nearby22[i];
                if(s.y1>h+.22f && s.y0<h+(c.manners22.Special?2.9f:2.1f) &&
                    Solid8RectHit(s,p,f,l+.12f,w+.11f))return false;
            }
            return true;
        }
        bool Obstacle22(Neighbor c,Vector2 p,Vector2 dir,bool rolling62=false,bool close=false,bool backing88=false){
            // A null driver is the guided player checking its own next step.
            var level=c==null?floor:c.deck;
            float length=(c==null?shellLength:BodyLength(c))+(close?.1f:.32f),width=(c==null?shellWidth:BodyWidth(c))+(close?.1f:.28f);
            float person=close?.6f:.95f;
            if(c!=null && !coop16ServerOn && level==(walking?parkFloor:floor) && (shellMap-p).sqrMagnitude<144 &&
                Overlap(p,dir,length,width,shellMap,shellForward,shellLength,shellWidth))return true;
            if(!coop16ServerOn && walking && floor==level && !aboard14 &&
                Overlap(p,dir,length,width,player,dir,.85f,.85f))return true;
            if(coop16On)for(int k=1;k<coop16Guests.Length;k++){
                var g=coop16Guests[k];
                if(g==null)continue;
                if(g.here && g.heard && (g.flags&F16Parked)!=0 && (g.parkedMap-p).sqrMagnitude<16)return true;
                if(g.here && g.heard && (g.flags&F16Riding)==0 && (g.map-p).sqrMagnitude<64 &&
                    Overlap(p,dir,length,width,g.map,dir,(g.flags&F16Walking)!=0?.85f:5.2f,(g.flags&F16Walking)!=0?.85f:2.4f))return true;
            }
            for(int i=0;i<traffic.Count;i++){
                var o=traffic[i];
                if(o!=c && o.deck==level && (o.lane-p).sqrMagnitude<144 &&
                    Overlap(p,dir,length,width,o.lane,o.Facing,BodyLength(o),BodyWidth(o))){
                    // Bumper to bumper after a crash: backing off from the car in front is the way out.
                    // The step starts at the body. A crash can leave that ahead of its place on the lane.
                    if(backing88&&Vector2.Dot(o.lane-c.at18,c.forward)>0&&(o.lane-p).sqrMagnitude>(o.lane-c.at18).sqrMagnitude)continue;
                    // A follower can enter the safety margin while we pass.
                    // Let the lead car open the gap without cutting back into it.
                    if(rolling62&&Vector2.Dot(c.lane-o.lane,c.forward)>0&&Vector2.Dot(c.forward,o.forward)>.9f){
                        float gap=BoxGap(c.lane,dir,BodyLength(c),BodyWidth(c),o.lane,o.Facing,BodyLength(o),BodyWidth(o),out _);
                        float next=BoxGap(p,dir,BodyLength(c),BodyWidth(c),o.lane,o.Facing,BodyLength(o),BodyWidth(o),out _);
                        if(next>=.05f&&next>=gap)continue;
                    }
                    if(rolling62){c.waitUid62=o.uid;c.waitReason62="merge clearance";}
#if AMHERST_TESTS
                    if(backing88)c.stops129Rear=o.uid;
#endif
                    return true;
                }
            }
            // The stock limit tests the straight step, before our lateral shift.
            if(level==null)for(int i=0;i<Collide16Movers;i++)
                if(Collide16State(i,out var map,out var forward,out _,out float l,out float w) &&
                    Overlap(p,dir,length,width,map,forward,l,w))return true;
            for(int i=0;i<Valley.WalkerCount && i<Valley.Walkers.Length;i++){
                var q=Valley.Walkers[i].map;
                if((q-p).sqrMagnitude>=25 || !Overlap(p,dir,length,width,q,dir,person,person))continue;
#if AMHERST_TESTS
                if(backing88)c.stops129Rear=-1-i;
#endif
                // The rear and corners are outside the forward crossing check.
                if(backing88&&c.stuck>=3&&Valley.Walkers[i].crossing){
                    var walker=published100[i];
                    if(walker!=null&&walker.alive&&walker.rag==null&&walker.life21!=1&&walker.vel.sqrMagnitude<.0625f){
                        var right=Right22(dir);
                        walker.curb100=right*Mathf.Sign(Vector2.Dot(q-p,right));
                    }
                }
                return true;
            }
            return false;
        }

        // Check the turn-in AND the way out. Resample dynamically as it rolls.
        bool Pocket22(Neighbor c,Vector2 at,float side,bool apron){
            var f=c.forward;var r=Right22(f);
            if(!Surface22(c,at+r*side,f,apron) || Obstacle22(c,at+r*side,f))return false;
            if(side<.3f)return true;
            for(int i=-4;i<=4;i++){
                if(i==0)continue;
                float t=1-Mathf.Abs(i)*.2f;
                var p=at+f*(i*2.45f)+r*(side*t*t*(3-2*t));
                var d=(f-r*(Mathf.Sign(i)*side*6*t*(1-t)/12.25f)).normalized;
                if(!Surface22(c,p,d,apron))return false;
            }
            return true;
        }
        static bool Straight22(Neighbor c,int at,Vector2[] points,Vector2[] dirs,int end){
            for(int k=1;k<=end;k++){
                if(Vector2.Dot(c.forward,dirs[at+k])<.987f ||
                    Mathf.Abs(Vector2.Dot(points[at+k]-c.lane,Right22(c.forward)))>.55f)return false;
            }
            return true;
        }
        static bool ShopPickup71(Vector2 goal,Vector2 right){
            if(Valley.Hour<7||Valley.Hour>=22)return false;
            foreach(var place in Shops15Places.All){
                if(place.kind!=Shops15Places.Food&&place.kind!=Shops15Places.Look)continue;
                var door=place.door-goal;
                if(door.sqrMagnitude<20*20&&Vector2.Dot(door,right)>2)return true;
            }
            return false;
        }
        bool FindStop22(Neighbor c,int at,float junction){
            ref var m=ref c.manners22;
            bool bus=m.job==Job22.Bus,van=m.job==Job22.Delivery;
            if(!bus && !van && (m.job!=Job22.Car || !m.seeking))return false;
            var f=c.forward;var r=Right22(f);
            float distance=24,side=0;
            if(bus){
                float best=35;
                for(int i=0;i<lifeStops.Count;i++){
                    var delta=lifeStops[i].pole-c.lane;
                    if(delta.sqrMagnitude>38*38)continue;
                    float along=Vector2.Dot(delta,f),across=Vector2.Dot(delta,r);
                    // Door immediately before the pole, on the right sidewalk.
                    if(along<16 || along>best || across<1.8f || across>8.2f)continue;
                    best=along;m.pole=lifeStops[i].pole;side=across;
                }
                if(side==0)return false;
                distance=best-2.45f;
            }
            if(junction<distance+16 || distance<.145f*c.speed*c.speed+3 ||
                !Straight22(c,at,pathPoint,pathDir,Mathf.Min(PathSteps-1,Mathf.CeilToInt((distance+6)/PathStep))))return false;
            var goal=c.lane+f*distance;
            if(!RoadNear(goal,out var road) || road.id!=c.road.id || road.distance>road.width)return false;
            float curb=CurbRoom22(road,goal,r,BodyWidth(c)*.5f);
            if(!bus){
                for(int i=0;i<lifeStops.Count;i++)if((goal-lifeStops[i].pole).sqrMagnitude<12*12)return false;
            }
            if(surveys22>=2)return false;
            surveys22++;
            bool driveway=false;
            bool pickup=!bus&&!van&&c.speed<10&&Valley.Hash01(c.uid,719)<.35f&&ShopPickup71(goal,r);
            if(bus){
                side=Mathf.Clamp(Mathf.Min(curb,side-2),0,1.45f);
                if(!Pocket22(c,goal,side,false)){
                    side=0;
                    if(!Pocket22(c,goal,side,false))return false;
                }
            }else if(van||pickup){
                // Leave half a wheel's width at the right, the van still
                // occupying the travel lane. A follower must actually go round.
                side=Mathf.Min(curb,.52f);
                if(!Pocket22(c,goal,side,false))return false;
            }else{
                // A broad paved driveway mouth must fit both axles; a single
                // sample on a private footpath does not qualify.
                float apron=Mathf.Clamp(curb+1.85f,2.55f,3.75f);
                var bay=goal+r*apron;
                if(town.KerbsideDriveway(bay) && town.KerbsideDriveway(bay-f*1.4f) &&
                    town.KerbsideDriveway(bay+f*1.4f) && Pocket22(c,goal,apron,true)){
                    side=apron;driveway=true;
                }else{
                    side=Mathf.Min(curb,3.1f);
                    if(side<2.24f || !Pocket22(c,goal,side,false))return false;
                }
            }
            m.pickup71=pickup;
            m.move=Move22.Approach;m.target=side;m.stop=goal;m.left=distance;
            m.driveway=driveway;m.dwell=0;m.delay=.62f;
            return true;
        }

        bool MergeRoom22(Neighbor c){
            var at=c.lane-c.manners22.offset;
            var f=c.forward;var r=Right22(f);
            for(int i=0;i<traffic.Count;i++){
                var o=traffic[i];
                if(o==c || o.deck!=c.deck)continue;
                // Finish the pass before the bus or van pulls away from its stop.
                if(o.crash8Past==c.uid)return false;
                var v=o.lane-at;
                if(v.sqrMagnitude>48*48)continue;
                float a=Vector2.Dot(v,f);
                if(Mathf.Abs(Vector2.Dot(v,r))>2.15f || a>7 || a< -Mathf.Max(7,o.speed*2.6f+6))continue;
                // A stationary queue cannot back up to grant a larger gap.
                if(a<0 && o.speed<.45f && Vector2.Dot(f,o.forward)>.9f){
                    // The car rolls forward while merging. Check where it can
                    // reach the lane, not a sideways jump at its current nose.
                    var join=at+f*Mathf.Min(3,Mathf.Abs(c.manners22.shift)/.34f);
                    if(!Overlap(join,f,BodyLength(c)+.4f,BodyWidth(c),o.lane,o.Facing,BodyLength(o),BodyWidth(o)))continue;
                }
                c.waitUid62=o.uid;c.waitReason62="merge gap";
                return false;
            }
            return !Obstacle22(c,at+f*3,f);
        }
        // A yielding follower leaves a starting gap. It never releases a
        // red light or substitutes for the intersection reservation.
        void Admit22(Neighbor c,float ahead){
            if(ahead<7 || ahead>34 || c.manners22.Priority || c.manners22.move!=Move22.Lane)return;
            ref var m=ref c.manners22;
            m.offer=.32f;m.offerCap=Mathf.Sqrt(5.6f*Mathf.Max(0,ahead-10.8f));
            m.cap=Mathf.Min(m.cap,m.offerCap);
            if(c.speed<2 && ahead<17)Flash22(c);
        }
        bool FreeLeft22(Neighbor c,int id,float side,float length){
            var f=c.forward;var r=Right22(f);
            for(int i=0;i<traffic.Count;i++){
                var o=traffic[i];
                if(o==c || o.uid==id || o.deck!=c.deck)continue;
                var d=o.lane-c.lane;
                float a=Vector2.Dot(d,f);
                if(a< -9 || a>length+Mathf.Max(24,o.speed*5))continue;
                float across=Vector2.Dot(d,r);
                if(Mathf.Abs(across-side)<2.35f || a>0 && a<length && Mathf.Abs(across)<2.05f)return false;
            }
            // Test the whole passing corridor, including its far end.
            for(int k=0;k<=6;k++){
                var p=c.lane+f*(length*k/6)+r*side;
                if(!Surface22(c,p,f,false) || Obstacle22(c,p,f))return false;
            }
            return true;
        }
        void Pass22(Neighbor c,int at,int id,Vector2 obstacle,float ahead,float side,float junction){
            ref var m=ref c.manners22;
            if(m.move!=Move22.Lane || m.retry>0 || ahead<10.4f+c.speed*.58f || ahead>23 || junction<ahead+20 ||
                side< -3.8f || side>-.45f || c.held || c.holding>=0 || surveys22>=2)return;
            if(!Straight22(c,at,pathPoint,pathDir,Mathf.Min(PathSteps-1,Mathf.CeilToInt((ahead+15)/PathStep))))return;
            surveys22++;m.retry=.55f;
            if(!FreeLeft22(c,id,side,ahead+9))return;
            m.move=Move22.Pass;m.passing=id;m.obstacle=obstacle;
            m.target=side;m.delay=.65f;m.dwell=0;
        }
        bool StoppedCar22(Neighbor c,int at,float junction,float dt,int id,Vector2 point,Vector2 forward,float length,float width){
            ref var m=ref c.manners22;
            var f=c.forward;var r=Right22(f);
            var v=point-c.lane;
            float ahead=Vector2.Dot(v,f),side=Vector2.Dot(v,r);
            if(ahead<=0 || ahead>=29 || Mathf.Abs(side)>=1.9f || junction<=ahead+18 || Vector2.Dot(forward,f)<.8f)return false;
            // Clear the guest's 9 m queue threshold after a full steering arc.
            float stop=Mathf.Max(18,RunUp89(BodyLength(c),length));
            m.offer=dt;m.offerCap=Mathf.Sqrt(6*Mathf.Max(0,ahead-stop));
            m.cap=Mathf.Min(m.cap,m.offerCap);
            if(c.speed<.45f && ahead<stop+1 && !c.held){
                m.blocked+=dt;
                if(m.blocked>(m.driver==Driver22.Hurried?1.25f:m.driver==Driver22.Careful?3.4f:2.35f))Complain22(c,id!=PlayerPass22);
                if(m.blocked>(m.driver==Driver22.Hurried?4.1f:6.2f)){
                    float half=.5f*(width*Mathf.Abs(Vector2.Dot(forward,f))+length*Mathf.Abs(Vector2.Dot(forward,r)));
                    Pass22(c,at,id,point,ahead,Offset89(side,BodyWidth(c),half),junction);
                }
            }
            return true;
        }
        void Respond22(Neighbor c,int at,float junction,float dt,bool sample){
            ref var m=ref c.manners22;
            var f=c.forward;var r=Right22(f);
            bool stopped=!coop16ServerOn && !aboard14 && !Coop16Riding && floor==c.deck && !walking &&
                Mathf.Abs(speed)<.35f && StoppedCar22(c,at,junction,dt,PlayerPass22,shellMap,shellForward,shellLength,shellWidth);
            // Track a guest by seat. The collision boxes can change order every tick.
            if(coop16On&&!stopped)for(int i=0;i<coop29SolidCount;i++){
                ref var box=ref coop29Solids[i];
                if(box.seat<0 || box.size.x<1 || Mathf.Abs(box.speed)>=.35f || (box.map-c.lane).sqrMagnitude>30*30 ||
                    Mathf.Abs(box.at.y-data.Height(box.map))>2.5f)continue;
                var guest=coop16Guests[box.seat];
                if((guest.flags&(F16Walking|F16Riding))!=0 || (guest.map-box.map).sqrMagnitude>4)continue;
                if(StoppedCar22(c,at,junction,dt,PlayerPass22-1-box.seat,box.map,box.forward,box.size.z,box.size.x)){stopped=true;break;}
            }
            if(!stopped){m.blocked=0;if(!c.playerAhead)m.asked=false;}
            if(!sample || m.move!=Move22.Lane)return;
            for(int i=0;i<requestCount22;i++){
                var o=requests22[i];
                if(o==c || o.deck!=c.deck || o.crash8!=0 || o.ride14 || o.life21!=0)continue;
                ref var b=ref o.manners22;
                bool unloading=b.job==Job22.Delivery && b.move==Move22.Approach;
                if(!b.Priority && b.move!=Move22.Merge && b.move!=Move22.GiveWay && !unloading)continue;
                var v=o.lane-c.lane;
                if(v.sqrMagnitude>62*62)continue;
                float ahead=Vector2.Dot(v,f),side=Vector2.Dot(v,r);
                float alignment=Vector2.Dot(f,o.forward);
                if(b.Priority && !m.Priority && m.relief<=0 && Mathf.Abs(side)<4.4f && Mathf.Abs(alignment)>.92f &&
                    ahead*alignment< -7 && junction>26 && c.speed>2 && !c.held && surveys22<2 &&
                    Straight22(c,at,pathPoint,pathDir,7)){
                    surveys22++;
                    var bay=c.lane+f*12;
                    if(!RoadNear(bay,out var road) || road.id!=c.road.id)continue;
                    float right=Mathf.Min(1.26f,CurbRoom22(road,bay,r,BodyWidth(c)*.5f));
                    if(right<.45f)continue;
                    if(!Pocket22(c,bay,right,false)){
                        right*=.6f;
                        if(right<.45f || !Pocket22(c,bay,right,false))continue;
                    }
                    m.move=Move22.GiveWay;m.target=right;m.passing=o.uid;m.delay=.55f;m.dwell=0;
                    return;
                }
                if(alignment<.92f || ahead<1 || side< -1.3f || side>4.3f)continue;
                if(b.move==Move22.Merge)Admit22(c,ahead);
                if((unloading || m.Priority && b.move==Move22.GiveWay) && side<2 && ahead<36){
                    // Hold enough space for the signalling interval and steering
                    // arc, even if oncoming traffic makes us wait for a gap.
                    float room=ahead+(b.move==Move22.Approach?Mathf.Max(0,b.left):0);
                    m.offer=.32f;m.offerCap=Mathf.Sqrt(5.4f*Mathf.Max(0,room-(unloading?RunUp89(BodyLength(c),BodyLength(o)):13.5f)));
                    m.cap=Mathf.Min(m.cap,m.offerCap);
                }
                if(m.Priority && b.move==Move22.GiveWay &&
                    ahead<24 && side<2){
                    float want=Mathf.Min(-1.35f,side-(BodyWidth(c)+BodyWidth(o))*.5f-.61f);
                    Pass22(c,at,o.uid,o.lane,ahead,want,junction);
                    if(m.move==Move22.Pass)return;
                }
            }
        }
        Neighbor ById22(int uid){
            for(int i=0;i<traffic.Count;i++)if(traffic[i].uid==uid)return traffic[i];
            return null;
        }
        void Back22(ref Intent22 m){
            m.move=Move22.Return;m.target=0;m.delay=.55f;m.passing=0;
        }
        partial void Roadside22(Neighbor c,int slot,float dt,bool sample,float junction){
            ref var m=ref c.manners22;
            m.retry-=dt;m.relief-=dt;
            int at=slot*PathSteps;
            bool available=!c.curving && c.deck==null && (c.holding<0 || c.holding==c.planNode && junction>15) && c.crash8Past==0 &&
                c.crash8Swerve==0 && c.crash8Blend==default && c.holdFor<=0 && c.stops128Wait<=0 && c.walk12Hit<=0;
            if(m.move==Move22.Lane){
                if(!available || Mathf.Abs(c.shift71)>.5f || (c.lane-player).sqrMagnitude>145*145 && !coop16On)return;
                if(c.bus30Leg>=0 && m.job==Job22.Bus){
                    if(sample)Bus30Stop(c,junction);
                    return;
                }
                Respond22(c,at,junction,dt,sample);
                if(sample && m.move==Move22.Lane && c.speed>3 && junction>32 && c.traveled>=m.next)
                    FindStop22(c,at,junction);
            }
            if(m.move==Move22.Lane)return;
            m.delay=Mathf.Max(0,m.delay-dt);
            if((!available || junction<15 || town.Tile(c.lane)==null && c.bus30Leg<0) && m.move!=Move22.Return){
                Back22(ref m);m.door=0;
            }
            switch(m.move){
                case Move22.Approach:
                    m.left=Vector2.Dot(m.stop-c.lane,c.forward);
                    if(m.left<=.15f && c.speed<.35f){
                        m.move=Move22.Dwell;m.dwell=0;m.cap=0;
                    }else m.cap=Mathf.Min(m.cap,Mathf.Sqrt(5.4f*Mathf.Max(0,m.left-.1f)));
                    break;
                case Move22.Dwell:
                    m.cap=0;
                    if(m.dwell==0&&c.speed>.04f)break;       // the doors wait until the wheels stand still
                    m.dwell+=dt;
                    if(m.job==Job22.Bus&&!Wreck31Dead(Wreck31Traffic(c))){
                        m.door=Mathf.Clamp01(Mathf.Min(m.dwell,12-m.dwell)*1.25f);
                        MannersBus22(c.uid,c.lane,c.Facing,m.pole,m.dwell);
                    }
                    if(m.dwell>=(m.job==Job22.Bus?12:m.job==Job22.Delivery?14:m.pickup71?3:7)){
                        if(c.bus30Leg>=0 && m.job==Job22.Bus)c.bus30Next=Bus30Next(c.bus30Next);
                        m.move=Move22.Merge;m.door=0;m.delay=1.15f;
                    }
                    break;
                case Move22.Merge:
                    if(m.delay>0 || (m.shift!=0 || m.job==Job22.Bus || m.job==Job22.Delivery) && !MergeRoom22(c)){m.cap=0;break;}
                    m.next=c.traveled+(m.job==Job22.Bus?65:170);m.seeking=false;
                    Back22(ref m);m.delay=0;
                    break;
                case Move22.Pass:{
                    m.dwell+=dt;
                    var other=m.passing>0?ById22(m.passing):null;
                    var guest=m.passing<PlayerPass22?coop16Guests[PlayerPass22-1-m.passing]:null;
                    if(other!=null)m.obstacle=other.lane;
                    else if(m.passing==PlayerPass22)m.obstacle=shellMap;
                    else if(guest!=null)m.obstacle=guest.map;
                    float ahead=Vector2.Dot(m.obstacle-c.lane,c.forward);
                    m.cap=Mathf.Min(m.cap,m.delay>0 && c.speed<.5f?0:m.Priority?8.2f:4.8f);
                    bool gone=m.passing<PlayerPass22?guest==null||!guest.here||!guest.heard:
                        m.passing>0 && (other==null || other.gone || other.crash8!=0 || other.ride14);
                    bool moving=m.passing==PlayerPass22?walking || Mathf.Abs(speed)>1:
                        guest!=null?(guest.flags&(F16Walking|F16Riding))!=0 || Mathf.Abs(guest.speed)>1:
                        other!=null && !m.Priority && other.speed>1;
                    // Abandon an uncommitted pass if the obstruction moves.
                    // Alongside it, wait for room instead of cutting across it.
                    if(ahead< -7 || ahead>30 || gone || (m.obstacle-c.lane).sqrMagnitude>36*36 ||
                        (moving || m.dwell>10) && (ahead>7 || MergeRoom22(c)))Back22(ref m);
                    // Alongside a stationary van, keep creeping until the rear clears.
                    else if(m.dwell>10)m.cap=Mathf.Min(m.cap,1.5f);
                    break;
                }
                case Move22.GiveWay:{
                    m.dwell+=dt;
                    var call=ById22(m.passing);
                    m.cap=Mathf.Min(m.cap,Mathf.Abs(m.target-m.shift)>.08f?4.7f:0);
                    if(call==null || call.crash8!=0 || Vector2.Dot(call.lane-c.lane,call.forward)>7 ||
                        m.dwell>10 || junction<23){Back22(ref m);m.relief=8;}
                    break;
                }
                case Move22.Return:
                    m.cap=Mathf.Min(m.cap,5.8f);
                    if(m.shift==0){m.move=Move22.Lane;m.rate=0;m.driveway=false;m.asked=false;}
                    break;
            }
            // Parking strips use a surveyed guide instead of the car's signed offset.
            if(m.shift!=0&&data.parking17?.On(c.road.id)==true){
                for(int k=1;k<PathSteps;k++)pathPoint[at+k]+=Right22(pathDir[at+k])*m.shift;
            }
        }
        partial void Shift22(Neighbor c,ref float metres,float dt){
            ref var m=ref c.manners22;
            if(metres<=0)return;
            float aim=m.target;
            // A shuttle turns in along the path Pocket22 looked at, not sooner: what stands by the kerb before the bay stays clear of it.
            if(m.job==Job22.Bus && m.move==Move22.Approach){
                float t=Mathf.Clamp01(1-m.left/12.25f);
                aim*=t*t*(3-2*t);
            }
            float error=aim-m.shift;
            float slope=m.move==Move22.Pass?.55f:m.move==Move22.Return?.34f:.39f;
            float wanted=Mathf.Clamp(error*.65f,-slope,slope);
            if(m.delay>0 || m.move==Move22.Dwell || m.move==Move22.Merge ||
                m.move==Move22.Approach && m.left>13)wanted=0;
            m.rate=Mathf.MoveTowards(m.rate,wanted,metres*.17f);
            // Leave room to straighten. Limit change in slope by distance,
            // not time, so a stopped car can never slide sideways.
            float straighten=Mathf.Sqrt(.31f*Mathf.Abs(error));
            m.rate=Mathf.Clamp(m.rate,-straighten,straighten);
            float change=Mathf.Clamp(m.rate*metres,Mathf.Min(0,error),Mathf.Max(0,error));
            if(Mathf.Abs(error-change)<.007f && Mathf.Abs(error)<metres*.5f)change=error;
            float along=Mathf.Sqrt(Mathf.Max(0,metres*metres-change*change));
            var next=c.lane+c.forward*along+Right22(c.forward)*change;
            if((change!=0 || m.shift!=0) && (Obstacle22(c,next,c.Facing,true) || ParkedHitsCar(next,c.Facing,BodyLength(c),BodyWidth(c)) ||
                m.move!=Move22.Return && m.sample==.22f && !Surface22(c,next,c.Facing,m.driveway))){
                if(c.waitUid62==0)c.waitReason62="roadside obstacle";
                // Finish passing straight before steering back across a bumper.
                if(m.move==Move22.Return && change!=0){
                    var straight=c.lane+c.forward*metres;
                    if(!Obstacle22(c,straight,c.Facing,true)&&Surface22(c,straight,c.Facing,m.driveway)){
                        m.rate=0;c.lane-=m.offset;return;
                    }
                }
                // A shuttle all but in its bay stops where it is instead of giving the stop up.
                if(m.job==Job22.Bus && m.move==Move22.Approach && m.left<5 && !Obstacle22(c,next,c.Facing)){
                    m.stop=c.lane;metres=c.speed=0;c.braking=true;m.rate=0;return;
                }
                if(m.move==Move22.Approach || m.move==Move22.GiveWay || m.move==Move22.Pass && Mathf.Abs(m.shift)<.6f){
                    Back22(ref m);m.retry=2;m.next=c.traveled+24;
                }
                // The speed limit must also shorten this tick's clearance test.
                if(m.job!=Job22.Bus && m.shift!=0 && c.waitUid62==0){
                    c.speed=Mathf.Min(c.speed,1.4f);
                    metres=Mathf.Min(metres,c.speed*dt);
                    var by=c.lane+c.forward*metres;
                    if(Obstacle22(c,by,c.Facing,close:true))c.waitReason62="roadside person or car";
                    else if(!Surface22(c,by,c.Facing,m.driveway,true))c.waitReason62="roadside surface";
                    else{
                        c.waitReason62="roadside squeeze";m.rate=0;c.lane-=m.offset;return;
                    }
                }
                metres=c.speed=0;c.braking=true;m.rate=0;return;
            }
            // LaneProgress must compare two *unshifted* road samples. Split a
            // wheel step into its longitudinal and lateral components only once.
            c.lane-=m.offset;
            c.traveled+=metres-along;
            metres=along;m.shift+=change;
        }
    }
}
