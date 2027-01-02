using System;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // Solid traffic. The nearest moving cars carry kinematic boxes that follow
    // their lane poses, so the player's chassis collides with them and they are
    // never pushed. A struck car brakes, sounds its horn and waits; a car the
    // player is standing in the way of waits and taps the horn.
    public sealed partial class Homecoming
    {
        partial class Neighbor {
            public float holdFor,blockedFor,hornIn,touchFor;
            public TrafficHorn horn23;
            public bool playerAhead;
            public int strikes;
            public void SolidFresh(){horn23=default;holdFor=blockedFor=hornIn=touchFor=0;playerAhead=false;strikes=0;Crash8Fresh();}
        }
        const int SolidCount=12;
        const float SolidReach=40;
        // The player's body box: the two cars differ, so read it off the chassis.
        float shellLength=4.09f,shellWidth=1.98f,shellShift=.075f;
        BoxCollider shellBox;
        sealed class SolidBox { public GameObject go; public Rigidbody body; public BoxCollider box; public Neighbor car; public int uid; public bool near; }
        readonly SolidBox[] solids=new SolidBox[SolidCount];
        PhysicsMaterial solidSkin;
        bool solidLive,solidDeepContact;
        Vector2 parkedMap,shellMap,shellForward=Vector2.up;
#if AMHERST_TESTS
        float solidClosest=float.PositiveInfinity;
#endif
        // Read by the probe.
        float solidHitSpeed;
        int solidStrikes,solidHorns,solidStuckBlocks;
        Neighbor solidStruck;

        void SolidStart(){
            if(solidLive)return;
            solidSkin=new PhysicsMaterial("Traffic panel"){bounciness=0,dynamicFriction=.25f,staticFriction=.25f,
                bounceCombine=PhysicsMaterialCombine.Minimum,frictionCombine=PhysicsMaterialCombine.Average};
            for(int i=0;i<SolidCount;i++){
                var go=new GameObject("Traffic solid "+i);
                var body=go.AddComponent<Rigidbody>();
                body.isKinematic=true;body.useGravity=false;
                var box=go.AddComponent<BoxCollider>();
                box.sharedMaterial=solidSkin;
                go.SetActive(false);
                solids[i]=new SolidBox{go=go,body=body,box=box};
            }
            solidLive=true;
        }
        void SolidClear(bool travelling=false){
            if(!travelling){Crash8CarsClear();Collide16Reset();}
            else for(int i=0;i<Crash8Slots;i++){
                var s=crash8Cars[i];
                if(s!=null&&s.active&&!Coop29Keeps(SolidMap(s.body.position)))Crash8Release(i);
            }
            for(int i=0;i<SolidCount;i++){
                var s=solids[i];
                if(s==null||s.go==null)continue;
                s.car=null;
                if(s.go.activeSelf)s.go.SetActive(false);
            }
        }
        void SolidDispose(){
            ReleaseManners22();
            if(!solidLive)return;
            solidLive=false;
            Crash8CarsDispose();
            for(int i=0;i<SolidCount;i++)if(solids[i]?.go!=null)Destroy(solids[i].go);
            if(solidSkin!=null)Destroy(solidSkin);
        }
        // Where the player's car body is, driven or parked.
        void SolidShell(){
            if(car==null)return;
            if(shellBox==null&&chassis!=null)shellBox=chassis.GetComponent<BoxCollider>();
            if(shellBox!=null){shellLength=shellBox.size.z;shellWidth=shellBox.size.x;shellShift=shellBox.center.z;}
            if(cruise&&!walking){
                shellForward=Direction(heading);parkedMap=player;shellMap=player+shellForward*shellShift;return;
            }
            // The drawn car is a frame behind: on slow frames a traffic car was met before it could be made loose.
            bool live=motoring&&chassis!=null;
            var f=live?chassis.rotation*Vector3.forward:car.forward;
            var flat=new Vector2(f.x,-f.z);
            if(flat.sqrMagnitude<.01f)return;
            shellForward=flat.normalized;
            var p=live?chassis.position:car.position;
            parkedMap=new Vector2(p.x,-p.z);
            shellMap=parkedMap+shellForward*shellShift;
        }
        static Vector2 SolidMap(Vector3 world)=>new Vector2(world.x,-world.z);
        // Hand the boxes to the nearest cars, keeping each box with its car.
        void SolidPlace(){
            if(!solidLive)return;
            SolidShell();
            for(int i=0;i<SolidCount;i++){
                var s=solids[i];
                if(s.car!=null&&(s.car.uid!=s.uid||!traffic.Contains(s.car)||(s.car.lane-shellMap).sqrMagnitude>(SolidReach+4)*(SolidReach+4))){
                    s.car=null;s.go.SetActive(false);
                }
            }
            bool moved=false;
            for(int n=0;n<traffic.Count;n++){
                var c=traffic[n];
                float d=(c.lane-shellMap).sqrMagnitude;
                if(d>SolidReach*SolidReach||c.crash8!=0)continue;
                SolidBox free=null,far=null;float farthest=d;bool held=false;
                for(int i=0;i<SolidCount&&!held;i++){
                    var s=solids[i];
                    if(s.car==c){held=true;break;}
                    if(s.car==null){free??=s;continue;}
                    float other=(s.car.lane-shellMap).sqrMagnitude;
                    if(other>farthest){farthest=other;far=s;}
                }
                if(held)continue;
                var box=free??far;
                if(box==null)continue;
                box.car=c;box.uid=c.uid;
                float length=BodyLength(c),width=BodyWidth(c);
                box.box.size=new Vector3(width,1.17f,length);box.box.center=new Vector3(0,.87f,0);
                box.go.transform.SetPositionAndRotation(data.spans.Position(c.lane,c.deck,0),data.spans.Rotation(c.lane,Heading(c.Facing),c.deck));
                box.go.SetActive(true);moved=true;
            }
            for(int i=0;i<SolidCount;i++){
                var s=solids[i];
                if(s.car==null)continue;
                var at=data.spans.Position(s.car.lane,s.car.deck,0);
                var turn=data.spans.Rotation(s.car.lane,Heading(s.car.Facing),s.car.deck);
                s.go.transform.SetPositionAndRotation(at,turn);
                s.body.position=at;s.body.rotation=turn;
                s.near=(s.car.lane-shellMap).sqrMagnitude<9*9;
                moved=true;
            }
            if(moved)Physics.SyncTransforms();
        }
        // Signed clearance of two boxes seen from above (separating axes);
        // normal points from the first toward the second.
        static float BoxGap(Vector2 a,Vector2 af,float al,float aw,Vector2 b,Vector2 bf,float bl,float bw,out Vector2 normal){
            var d=b-a;
            var ar=new Vector2(-af.y,af.x);var br=new Vector2(-bf.y,bf.x);
            al*=.5f;aw*=.5f;bl*=.5f;bw*=.5f;
            float best=float.NegativeInfinity;normal=af;
            for(int i=0;i<4;i++){
                var axis=i==0?af:i==1?ar:i==2?bf:br;
                float along=Vector2.Dot(d,axis);
                float gap=Mathf.Abs(along)-al*Mathf.Abs(Vector2.Dot(af,axis))-aw*Mathf.Abs(Vector2.Dot(ar,axis))
                    -bl*Mathf.Abs(Vector2.Dot(bf,axis))-bw*Mathf.Abs(Vector2.Dot(br,axis));
                if(gap>best){best=gap;normal=along<0?-axis:axis;}
            }
            return best;
        }
        // A traffic car will not roll into the player's car.
        bool SolidBlocks(Neighbor c,Vector2 next,Vector2 dir,Overpasses.Deck level){
            if(Summon124Moving||BoltwoodCarBelow||!solidLive||level!=(walking?parkFloor:floor))return false;
            if((next-shellMap).sqrMagnitude>8*8)return false;
            // Only a step that closes the gap: a car touching along its flank may slide past.
            float then=BoxGap(next,dir,BodyLength(c),BodyWidth(c),shellMap,shellForward,shellLength,shellWidth,out _);
            return then<.25f&&then<BoxGap(c.lane,dir,BodyLength(c),BodyWidth(c),shellMap,shellForward,shellLength,shellWidth,out _)-.0002f;
        }
        // Use the chassis contact patch for a lane car that stayed kinematic.
        void SolidContact(BoxCollider collider,Vector3 normal,float separation){
            if(!solidLive||!Living||!motoring||drive10OnPad||BoltwoodBelow||Mathf.Abs(normal.y)>.8f)return;
            for(int i=0;i<SolidCount;i++){
                var s=solids[i];
                if(s.box!=collider)continue;
                var c=s.car;
                if(c==null||c.uid!=s.uid||c.deck!=floor)return;
#if AMHERST_TESTS
                solidClosest=Mathf.Min(solidClosest,separation);
#endif
                if(separation>.09f)return;
                var toward=-SolidMap(normal).normalized;
                // The lane controls this kinematic collider's pose and speed.
                float into=Vector2.Dot(SolidMap(crash8PreVelocity),toward);
                float closing=into-Vector2.Dot(c.forward*c.speed,toward);
                if((!coop16Client||c.ride14)&&c.touchFor<=0&&(closing>.35f||into>.35f)){
                    Rage27Hit(c,closing,into);
                    Strike(c,Mathf.Max(closing,into));
                }
                c.touchFor=.6f;
                // Wait while still being pushed. Merely touching must not pin a car for good.
                if(closing>.3f&&c.holdFor<.6f)c.holdFor=.6f;
                // Keep the map recovery for deep overlaps the solver could not clear.
                if(!solidDeepContact&&separation<-.45f&&Vector2.Dot(SolidMap(chassis.linearVelocity),toward)>.2f){
                    solidDeepContact=true;
                    solidStuckBlocks++;
                }
                return;
            }
        }
        void Strike(Neighbor c,float closing){
            c.strikes++;solidStrikes++;solidStruck=c;solidHitSpeed=closing;
            c.holdFor=Mathf.Max(c.holdFor,1.6f+1.4f*Valley.Hash01(c.uid,c.strikes));
            c.braking=true;
            if(c.hornIn<=0)Sound(c,1,1);
            c.hornIn=3;
        }
        void Sound(Neighbor c,int taps,float volume){
            solidHorns++;
            if(Life21On)Life21Noise(c.lane,Life21Sound.Horn);
            c.horn23.Request23(Valley.Time,taps);
        }
        // Held up by the player with nothing else to wait for: two taps.
        void SolidWaiting(Neighbor c,float signal,float dt){
            if(c.hornIn>0)c.hornIn-=dt;
            if(c.touchFor>0)c.touchFor-=dt;
            if(!c.playerAhead||c.speed>.4f||signal<1){c.blockedFor=0;return;}
            c.blockedFor+=dt;
            if(c.blockedFor>3.5f&&c.hornIn<=0&&!walking){Sound(c,2,.8f);c.hornIn=7+6*Valley.Hash01(c.uid,29);}
        }
        // Only the two drivers waiting for each other may relax their queue spacing.
        // Keep their decision through the turn, even when their headings change.
        struct TrafficWait {
            public int blocker,previous,first,yieldTo;
            public float seconds,left,back;
            internal bool tried86;
            internal int turns88;      // how often the two have swapped who goes first
            internal float shoulder92;
            internal bool Hazards92=>turns88>=4&&yieldTo>0;
            public void Tick(float dt,bool stopped){
                if(left>0){
                    if((left-=dt)<=0)this=default;
                    return;
                }
                seconds=stopped&&blocker!=0&&blocker==previous?seconds+dt:0;
                previous=blocker;
            }
            public void Meet(int uid,bool go){
                first=go?uid:0;yieldTo=go?0:uid;seconds=0;tried86=false;turns88++;
                shoulder92=0;
                left=uid>0&&turns88>=4?8:10;
                back=uid>0&&turns88>=4?9:5;
            }
        }
        TrafficWait guideWait;
        Vector2 guideStart;
        // Who goes first between a town car and the guided one. The one that gives way backs right out of the other's line.
        void MeetGuide(Neighbor c,bool carGoes){
            c.meeting.Meet(OwnUid16,carGoes);
            if(!cruise)return;
            guideWait.Meet(c.uid,!carGoes);
            if(carGoes||!c.curving)return;
            float back=1,most=Mathf.Min(c.along,12);
            for(;back<most;back++){
                var at=OnCurve(c,c.along-back,out var dir);
                if(!GuideCrosses(at,dir,BodyLength(c),BodyWidth(c)))break;
            }
            c.meeting.back=back+.5f;c.meeting.left=guideWait.left=10+back/1.2f;
        }
        // Whether a body there stands in the way of the guided car's next metres.
        bool GuideCrosses(Vector2 p,Vector2 dir,float length,float width){
            var from=player;float reach=0;
            for(int i=next;i<route.Count&&reach<16;i++){
                var leg=route[i]-from;float size=leg.magnitude;
                if(size>.01f){
                    var way=leg/size;
                    for(float s=0;s<=size&&reach+s<16;s++)
                        if(BoxGap(from+way*(s+shellShift),way,shellLength,shellWidth,p,dir,length,width,out _)<.3f)return true;
                }
                reach+=size;from=route[i];
            }
            return false;
        }
        bool TrafficInside(Neighbor c)=>c.curving||c.holding>=0&&
            (roadNodes[c.holding].point-c.lane).sqrMagnitude<5.5f*5.5f;
        static bool TrafficCanYield(Neighbor c)=>!c.gone&&!c.ride14&&c.crash8==0&&c.life21==0&&
            c.duty22==Duty22.None&&c.manners22.move==Move22.Lane&&c.crash8Past==0&&
            c.crash8Swerve==0&&c.crash8Blend==default&&c.walk12Hit<=0&&c.holdFor<=0&&c.stops128Wait<=0;
        bool RearBlocked99(Neighbor c){
            var f=c.forward;
            float reach=c.holding>=0&&c.holding==c.returnNode99?12:5;
            for(int i=0;i<traffic.Count;i++){
                var o=traffic[i];
                if(o==c||o.deck!=c.deck)continue;
                var d=c.lane-o.lane;
                float behind=Vector2.Dot(d,f);
                if(behind>0&&behind<reach+(BodyLength(c)+BodyLength(o))*.5f&&
                   Mathf.Abs(d.x*f.y-d.y*f.x)<(BodyWidth(c)+BodyWidth(o))*.5f+.2f)return true;
            }
            return false;
        }
        float Shoulder92(Neighbor c,float travel){
            if(c.curving||c.deck!=null||Coop16Nearest2(c.lane)>175*175)return 0;
            var right=Life21Right(c.forward);
            var at=c.lane+c.forward*travel+right*1.2f;
            if(town.Blocked(at,BodyWidth(c)*.5f)||ParkedHitsCar(at,c.forward,BodyLength(c),BodyWidth(c)))return 0;
            return 1.2f;
        }
        void MeetPair92(Neighbor go,Neighbor back){
            bool pinned=RearBlocked99(back);
            if(pinned&&!RearBlocked99(go)){
                (go,back)=(back,go);
                pinned=false;
            }
            go.meeting.Meet(back.uid,true);
            back.meeting.Meet(go.uid,false);
            if(pinned)back.meeting.back=0;
            else if(back.holding>=0&&back.holding==back.returnNode99){
                // Leave enough time to reverse past the middle of the turn.
                back.meeting.back=12;
                go.meeting.left=back.meeting.left=15;
            }
            // Backing straight down a shared line gives neither driver room to pass.
            if(Vector2.Dot(go.forward,back.forward)<-.8f){
                go.meeting.shoulder92=Shoulder92(go,5);
                back.meeting.shoulder92=Shoulder92(back,-5);
            }else if(back.meeting.Hazards92)back.meeting.shoulder92=Shoulder92(back,-5);
        }
        readonly Neighbor[] ring95=new Neighbor[PoolCars];
        partial class Neighbor { internal int rings99; }
        // Read one completed step. Never let a queue feeding a ring claim priority.
        void ResolveRing95(Neighbor start){
            Neighbor c=start,go=null,back=null;
            int best=-1;
            for(int link=1;link<=ring95.Length;link++){
                ring95[link-1]=c;
                int id=c.waitUid62!=0?c.waitUid62:c.meeting.blocker;
                var next=id>0?ById22(id):null;
                if(next==null||next.speed>=.2f||next.deck!=start.deck||next.meeting.left>0||
                   !TrafficCanYield(next)||next.playerAhead)return;
                c=next;
                if(c!=start){
                    // A tail can feed a cycle that never comes back to this driver.
                    for(int i=1;i<link;i++)if(ring95[i]==c)return;
                    continue;
                }
                if(link<2)return;
                // Prefer room to roll, then a driver stopped only by a reservation.
                for(int i=0;i<link;i++){
                    c=ring95[i];next=ring95[(i+1)%link];
                    int score=c.waitReason62=="reserved"||c.waitReason62=="priority"?2:0;
                    for(int m=1;m<=3;m++){
                        var way=c.Facing;
                        var p=c.curving?OnCurve(c,c.along+m,out way):c.lane+way*m;
                        if(Obstacle22(c,p,way)||ParkedHitsCar(p,way,BodyLength(c),BodyWidth(c)))break;
                        score+=4;
                    }
                    // The one that went last time and did not get out lets another try.
                    score=Mathf.Max(0,score-5*c.rings99);
                    if(score>best||score==best&&(c.rings99<go.rings99||c.rings99==go.rings99&&c.uid<go.uid)){best=score;go=c;back=next;}
                }
                go.rings99++;
                MeetPair92(go,back);
                if(Vector2.Dot(go.forward,back.forward)>.7f){
                    go.meeting.back=back.meeting.back=0;
                }
                return;
            }
        }
        void SolidStep(float dt){
            if(!solidLive)return;
            SolidPlace();
            if(!cruise||guideWait.first!=0&&ById22(guideWait.first)?.meeting.yieldTo!=OwnUid16)guideWait=default;
            guideWait.Tick(dt,speed<.2f);
            // Once the one that gave way is well behind, the crawl is over.
            var passed=guideWait.first!=0?ById22(guideWait.first):null;
            if(passed!=null&&Vector2.Dot(passed.lane-player,Direction(heading))<-4&&(passed.lane-player).sqrMagnitude>36)guideWait=default;
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                ref var m=ref c.meeting;
                if(!TrafficCanYield(c)||m.first>0&&ById22(m.first)?.meeting.yieldTo!=c.uid||
                   m.first==OwnUid16&&(walking||floor!=c.deck||cruise&&guideWait.yieldTo!=c.uid)){
                    m=default;continue;
                }
                m.Tick(dt,c.speed<.2f&&(m.blocker!=OwnUid16||Mathf.Abs(speed)<.2f));
                if(c.speed>3)c.rings99=0;
                // Given the way and still unable to take it: this one backs instead.
                if(m.first!=0&&(m.first==OwnUid16||m.turns88<4)&&c.speed<.2f&&(m.left<5||
                   // At the start of its way the guided car has nowhere to back to.
                   cruise&&m.first==OwnUid16&&next==0&&(player-guideStart).sqrMagnitude<.01f)){
                    var waiter=m.first==OwnUid16?null:ById22(m.first);
                    if(m.first==OwnUid16)MeetGuide(c,false);
                    else if(waiter!=null)MeetPair92(waiter,c);
                    continue;
                }
                if(m.left<=0&&c.stuck>=1&&(c.holding>=0||c.planNode>=0)&&c.stuck%1<dt&&
                   (c.waitUid62>0||m.blocker>0))ResolveRing95(c);
                if(m.left>0||m.seconds<3.5f)continue;
                if(m.blocker==OwnUid16){
                    if(walking||Mathf.Abs(speed)>.2f||floor!=c.deck)continue;
                    if(cruise&&(guideWait.blocker!=c.uid||guideWait.seconds<3.5f||guideWait.left>0))continue;
                    if(Vector2.Dot(c.forward,shellForward)>.7f)continue;
                    int node=c.holding>=0?c.holding:c.planNode;
                    bool inside=node>=0&&(player-roadNodes[node].point).sqrMagnitude<5.5f*5.5f;
                    bool go=TrafficFirst(TrafficInside(c),c.forward,i,inside,shellForward,PoolCars);
                    // A human keeps control. Only drive on if the turn takes us past their body.
                    if(!cruise)go=go&&c.curving&&CurveClears18(c,shellMap,shellForward,shellLength,shellWidth);
                    // Hardly out of its start, it has too little road behind it to give way: the car backs.
                    if(cruise&&c.curving&&c.along>2&&(player-guideStart).sqrMagnitude<144)go=false;
                    MeetGuide(c,go);
                    continue;
                }
                var other=ById22(m.blocker);
                // Nose to nose with one that is going round something: it cannot back, so this one does.
                if(other!=null&&other.crash8Past!=0&&other.speed<.2f&&other.deck==c.deck&&Vector2.Dot(c.forward,other.forward)<-.7f){
                    m.Meet(other.uid,false);continue;
                }
                if(c.holding>=0||c.planNode>=0||other==null||other.speed>=.2f||other.meeting.blocker!=c.uid||other.meeting.seconds<3.5f||
                   !TrafficCanYield(other)||other.deck!=c.deck||Vector2.Dot(c.forward,other.forward)>.7f)continue;
                bool first=TrafficFirst(TrafficInside(c),c.forward,i,TrafficInside(other),other.forward,traffic.IndexOf(other));
                if(first)MeetPair92(c,other);else MeetPair92(other,c);
            }
        }
        // Back on the existing curve or along the incoming way, never across a way end.
        void TrafficBack(Neighbor c,float dt){
            ref var m=ref c.meeting;
            c.braking=true;c.speed=0;
            var other=ById22(m.yieldTo);
            if(m.yieldTo==OwnUid16?walking||floor!=c.deck:other==null||other.deck!=c.deck||other.crash8Past==0&&other.meeting.first!=c.uid){m=default;return;}
            var at=other==null?shellMap:other.lane;
            var facing=other==null?shellForward:other.forward;
            if(Vector2.Dot(c.lane-at,facing)<-4||(c.lane-at).sqrMagnitude>16*16){m=default;return;}
            // Keep both wheels on their lines while the other car rolls alongside.
            if(other!=null&&m.shoulder92>0&&other.speed>.2f&&(c.lane-at).sqrMagnitude<8*8){
                m.left=Mathf.Max(m.left,1);
                other.meeting.left=Mathf.Max(other.meeting.left,1);
            }
            if(m.back<=0||c.deck!=null||other!=null&&other.curving&&CurveClears18(other,c.lane,c.Facing,BodyLength(c),BodyWidth(c)))return;
            if(!m.tried86){
                m.tried86=true;
                if(!c.steer79.Try86(c.lane)){m.back=0;return;}
                if(c.hornIn<=0){Sound(c,1,.75f);c.hornIn=8;}
            }
            // Resume the completed turn at its exit while we still own the node.
            if(!c.curving&&c.holding>=0&&c.holding==c.returnNode99&&c.to==c.returnTo99&&
               Vector2.Dot(c.position-c.exitPosition,c.forward)<=dt*1.2f){
                for(int i=0;i<traffic.Count;i++)
                    if(traffic[i]!=c&&traffic[i].deck==c.deck&&traffic[i].holding==c.holding){m.back=0;return;}
                c.exit=c.road;c.exitTo=c.to;c.exitStep=c.step;
                c.nodePoint=roadNodes[c.holding].point;
                c.planNode=c.holding;c.want=-1;c.planned=c.curving=true;c.along=c.arc[CurveSteps];
            }
            if(!Reverse86(c,ref m.back,dt,m.shoulder92,1.2f))m.back=0;
        }

        // Test the wheel path before committing either the route or the body.
        bool Reverse86(Neighbor c,ref float left,float dt,float offset,float rate){
#if AMHERST_TESTS
            c.stops129Reverse="route";c.stops129Rear=0;
#endif
            float step=Mathf.Min(left,dt*rate);
            var p=c.position;int to=c.to;
            Vector2 point,dir;
            if(c.curving){
                step=Mathf.Min(step,c.along);
                point=OnCurve(c,c.along-step,out dir);
            }else{
                var line=c.road.points;
                int from=to-c.step;
                if((uint)from>=line.Length)return false;
                if((line[from]-p).sqrMagnitude<.000001f){
                    to=from;from-=c.step;
                    if((uint)from>=line.Length)return false;
                }
                step=Mathf.Min(step,Vector2.Distance(p,line[from]));
                p=Vector2.MoveTowards(p,line[from],step);
                point=TrafficLane(c,p,to,out dir);
            }
            if(step<=0||dir==default||c.facing18==default)return false;
            var next=c.at18;var body=c.Facing;var steer=c.steer79;
            point+=new Vector2(-dir.y,dir.x)*offset;
            steer.Lane79(ref next,ref body,point,dir,-step,c.type,dt,this,c.duty22==Duty22.Bus,c.Service79);
            float length=BodyLength(c),width=BodyWidth(c);
            string blocked=Obstacle22(c,next,body,backing88:true)?"occupied":
                ParkedHitsCar(next,body,length,width)?"parked":
                !Collide16NotInto(c,c.at18,next)?"vehicle":town.Blocked(next-body*(length*.5f),width*.5f)?"ground":null;
#if AMHERST_TESTS
            c.stops129Reverse=blocked??"clear";
#endif
            if(blocked!=null)return false;
            if(c.curving)c.along-=step;
            else{c.position=p;c.to=to;}
            c.traveled+=steer.travel79-c.steer79.travel79;
            c.steer79=steer;c.at18=c.lane=next;c.facing18=body;c.forward=dir;
            c.speed=0;c.braking=true;left-=step;
            return true;
        }
        float TrafficGuideLimit(float limit){
            guideWait.blocker=0;
            if(!solidLive||!Living)return limit;
            if(guideWait.yieldTo!=0)return 0;
            if(guideWait.first!=0)limit=Mathf.Min(limit,1.25f);
            var dir=Direction(heading);
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                if(c.deck!=floor||guideWait.first==c.uid)continue;
                var rel=c.lane-player;
                float ahead=Vector2.Dot(rel,dir);
                if(ahead<=0||ahead>36||Mathf.Abs(rel.x*dir.y-rel.y*dir.x)>1.9f)continue;
                float queue=QueueSpeed(ahead,Mathf.Max(0,c.speed*Vector2.Dot(c.forward,dir)));
                if(queue<limit){limit=queue;guideWait.blocker=c.uid;}
            }
            return limit;
        }
        bool TrafficGuideClear(Vector2 before,float yawBefore){
            if(!Living||!solidLive||before==player&&yawBefore==heading)return true;
            var dir=Direction(heading);var at=player+dir*shellShift;
            var was=Direction(yawBefore);
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                if(c.deck!=floor||(at-c.lane).sqrMagnitude>144)continue;
                float gap=BoxGap(at,dir,shellLength,shellWidth,c.lane,c.Facing,BodyLength(c),BodyWidth(c),out _);
                if(gap>=.25f||gap>=BoxGap(before+was*shellShift,was,shellLength,shellWidth,c.lane,c.Facing,BodyLength(c),BodyWidth(c),out _))continue;
                guideWait.blocker=c.uid;return false;
            }
            if(guideWait.left<=0)return true;
            if(guideWait.yieldTo!=0&&town.Blocked(at-dir*(shellLength*.5f),shellWidth*.5f))return false;
            return !Obstacle22(null,at,dir)&&!ParkedHitsCar(at,dir,shellLength,shellWidth);
        }
        partial void TrafficLate(float dt){
            if(mannersLive22)try{LateManners22(dt);}catch(Exception e){MannersFault22(e);}
        }
    }
}
