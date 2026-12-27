using UnityEngine;
using Clock22 = System.Diagnostics.Stopwatch;

namespace Amherst
{
    // One state per pooled road user. Only the host makes decisions. Positions, brake
    // lamps and the six spare bits of the traffic snapshot carry them to guests.
    public sealed partial class Homecoming
    {
        static readonly bool manners22 = !Valley.Off("manners22");
        static bool mannersLive22=manners22;
        void MannersFault22(System.Exception error){
            mannersLive22=false;
            FeatureFault22("manners22",error);
            if(wail22!=null)wail22.Stop();
            MannersEmpty22();
        }
        enum Driver22 { Local, Hurried, Careful, Student, Visitor }
        enum Job22 { Car, Delivery, Bus, Police, Ambulance, Fire, Tractor }
        enum Move22 { Lane, Approach, Dwell, Merge, GiveWay, Pass, Return }
        struct Intent22 {
            public Driver22 driver;
            public Job22 job;
            public Move22 move;
            public int blink, passing, seed;
            public float cap, contour, sample, signalAge, brake, flash, cool, blocked, arm;
            public float shift, target, rate, left, dwell, next, delay, door, retry, offer, offerCap, relief, blockedStep;
            public Vector2 stop, pole, offset, obstacle;
            public bool driveway, asked, seeking;
            public bool Priority => job>=Job22.Police && job<=Job22.Fire;
            public bool Special => job==Job22.Bus || job==Job22.Fire || job==Job22.Tractor;
        }
        partial class Neighbor { public Intent22 manners22; }

        // The probe accumulates just our work, including submissions. No clock
        // reads or allocation counters in a normal game.
        bool measuring22;
        long ticks22, bytes22, beforeBytes22;
        long StartCost22(){
            if(!measuring22)return 0;
            beforeBytes22=System.GC.GetAllocatedBytesForCurrentThread();
            return Clock22.GetTimestamp();
        }
        void EndCost22(long start){
            if(start==0)return;
            ticks22+=Clock22.GetTimestamp()-start;
            bytes22+=System.GC.GetAllocatedBytesForCurrentThread()-beforeBytes22;
        }

        partial void ClearManners22();
        partial void Roadside22(Neighbor c,int slot,float dt,bool sample,float junction);
        partial void Shift22(Neighbor c,ref float metres);
        partial void ReleaseManners22();

        void ResetManners22(){
            if(!mannersLive22)return;
            if(lifeStops.Count==0)town.LifeStopList(lifeStops);
            ClearManners22();
        }
        static Vector2 Right22(Vector2 f)=>new Vector2(-f.y,f.x);
        static float Gap22(Neighbor c,float lead){
            if(!mannersLive22 || c.duty22!=Duty22.None)return 0;
            switch(c.manners22.driver){
                case Driver22.Careful:return 1.1f+.34f*lead;
                case Driver22.Student:return .42f+.14f*lead;
                case Driver22.Visitor:return .8f+.23f*lead;
                case Driver22.Hurried:return .04f*lead;
                default:return .12f*lead;
            }
        }
        bool Farm22(Neighbor c){
            if(c.road.type>3 || c.road.type<1 || Valley.Hour<6 || Valley.Hour>19)return false;
            var name=c.road.name;
            if(name!=null && name.IndexOf("Farm",System.StringComparison.OrdinalIgnoreCase)>=0)return true;
            return town.Tile(c.lane)!=null && DistrictOf(c.lane)==Valley.District.Rural &&
                (c.lane.y>4200 || c.lane.y< -2200 || c.lane.x>2100 || c.lane.x< -3300);
        }
        bool Route22(Neighbor c){
            if(c.road.type<2 || Valley.Hour<6 || Valley.Hour>23)return false;
            for(int i=0;i<lifeStops.Count;i++){
                var delta=lifeStops[i].pole-c.lane;
                if(delta.sqrMagnitude>220*220 || Vector2.Dot(delta,c.forward)<12)continue;
                float side=Vector2.Dot(delta,Right22(c.forward));
                if(side>1 && side<16)return true;
            }
            return false;
        }
        bool formingLine22;
        // Spend up to two ordinary spawn slots on the same farm road. Never
        // manufacture a queue on camera, across a junction, or over the budget.
        void FarmLine22(Neighbor c){
            if(formingLine22 || c.manners22.job!=Job22.Tractor || traffic.Count>=trafficTarget)return;
            formingLine22=true;
            try{
                var line=c.road.points;
                int to=c.to;
                var p=c.position;
                float left=31;
                for(int k=0,n=0;k<20 && n<2 && traffic.Count<trafficTarget;k++){
                    int from=to-c.step;
                    if((uint)from>=(uint)line.Length)return;
                    var back=line[from]-p;
                    float length=back.magnitude;
                    if(length<left){
                        int node=NodeAt(line[from]);
                        if(node<0 || roadNodes[node].legs>=3)return;
                        p=line[from];left-=length;to=from;continue;
                    }
                    p+=back*(left/length);
                    if(SpawnAt(c.road,c.step,to,p,false,false)==null)return;
                    n++;left=31;
                }
            }finally{formingLine22=false;}
        }
        void SpawnManners22(Neighbor c){
            if(!mannersLive22)return;
            long mark=StartCost22();
            ref var m=ref c.manners22;
            m=default;
            m.seed=unchecked(Mathf.RoundToInt(c.position.x*4)*73856093 ^ Mathf.RoundToInt(c.position.y*4)*19349663 ^
                c.road.id*997 ^ c.step*67 ^ Mathf.FloorToInt(Valley.Hour*4));
            float pick=Valley.Hash01(m.seed,22);
            m.driver=pick<.18f?Driver22.Hurried:pick<.42f?Driver22.Careful:
                pick<.56f?Driver22.Student:pick<.67f?Driver22.Visitor:Driver22.Local;
            m.contour=m.cap=float.PositiveInfinity;
            m.sample=Valley.Hash01(m.seed,82)*.2f;
            m.next=Valley.Hash01(m.seed,36)*20;
            m.seeking=!formingLine22 && Valley.Hash01(m.seed,17)<.28f;
            int buses=0,vans=0;bool call=false,tractor=false;
            for(int i=0;i<traffic.Count;i++){
                var other=traffic[i];
                if((other.lane-c.lane).sqrMagnitude>460*460)continue;
                ref var o=ref other.manners22;
                if(o.job==Job22.Bus)buses++;
                if(o.job==Job22.Delivery)vans++;
                call|=o.Priority;tractor|=o.job==Job22.Tractor;
            }
            float job=Valley.Hash01(m.seed,975);
            // A fleet census requests an exact body from the picker.
            if(!formingLine22 && !Cars18.Every && c.deck==null){
                if(!tractor && job<.22f && Farm22(c)){
                    m.job=Job22.Tractor;c.type=Cars18.Pickup;
                }else if(!call && c.road.type>=2 && (job<.016f || c.type==Cars18.Ambulance)){
                    m.job=c.type==Cars18.Ambulance?Job22.Ambulance:
                        Valley.Hash01(m.seed,95)<.5f?Job22.Police:Job22.Fire;
                    c.type=m.job==Job22.Police?Cars18.Police:m.job==Job22.Fire?Cars18.BoxTruck:Cars18.Ambulance;
                }else if(buses<2 && job<.21f && Route22(c)){
                    m.job=Job22.Bus;c.type=Cars18.BoxTruck;m.next=0;
                }else if(vans<2 && Valley.Hour>=7 && Valley.Hour<20 && (c.type==Cars18.Van || job>.966f)){
                    m.job=Job22.Delivery;c.type=Cars18.Van;
                }else if(m.driver==Driver22.Student && c.type!=Cars18.Taxi && c.type!=Cars18.Ambulance){
                    c.type=pick<.49f?Cars18.Wagon:Cars18.Hatchback;c.color=pick<.49f?7:9;
                }
            }
            if(m.job!=Job22.Car)m.driver=m.Priority?Driver22.Hurried:Driver22.Careful;
            c.factor*=m.driver==Driver22.Hurried?1.075f:m.driver==Driver22.Careful?.91f:
                m.driver==Driver22.Visitor?.88f:m.driver==Driver22.Student?.95f:1;
            EndCost22(mark);
        }

        // A series of chords on the already traced lane, including its exit.
        // Cap the approach to the bend, and lift before sight disappears over a rise.
        float Contour22(Neighbor c,int at){
            float limit=float.PositiveInfinity;
            var previous=pathDir[at];
            float h0=data.Height(pathPoint[at]),grade=0;
            for(int k=3;k<PathSteps;k+=3){
                Vector2 f=pathDir[at+k];
                float bend=(f-previous).magnitude;
                float approach=(k-3)*PathStep;
                if(bend>.11f){
                    float lateral=(c.manners22.driver==Driver22.Careful?2.45f:3.1f)-.55f*Valley.Wet;
                    limit=Mathf.Min(limit,Mathf.Sqrt(lateral*9/bend+4*approach));
                }
                if(c.deck==null){
                    float h=data.Height(pathPoint[at+k]),next=(h-h0)/9;
                    if(k>3 && grade>.021f && grade-next>.048f)
                        limit=Mathf.Min(limit,Mathf.Sqrt(Mathf.Lerp(85,38,Mathf.InverseLerp(.048f,.16f,grade-next))+3*(approach-9)));
                    h0=h;grade=next;
                }
                previous=f;
            }
            return limit;
        }
        static int Signal22(Neighbor c){
            ref var m=ref c.manners22;
            if(m.move==Move22.Dwell && m.job==Job22.Delivery)return 3;
            if(m.move==Move22.Merge || m.move==Move22.Pass && Mathf.Abs(m.target-m.shift)>.035f)return 1;
            if(m.move==Move22.Approach || m.move==Move22.GiveWay && Mathf.Abs(m.target-m.shift)>.035f)return 2;
            if(m.move==Move22.Return)return m.shift>0?1:2;
            if(Mathf.Abs(c.crash8Want-c.crash8Swerve)>.04f)return c.crash8Want<c.crash8Swerve?1:2;
            return 0;
        }
        int LaneSignal22(Neighbor c,int at){
            if(c.ride14){
                if(stand14 || track14==null)return 0;
                float change=Side14(s14+10,out _)-sideNow14;
                if(Mathf.Abs(change)>.18f)return change>0?2:1;
                float cross=Vector2.Dot(pathDir[at+5],Right22(c.forward));
                return Mathf.Abs(cross)>.5f?cross>0?2:1:0;
            }
            if(c.curving || c.road==null || c.deck!=null)return 0;
            // Crash8Round chooses its escape when it starts rolling. Telegraph
            // the intent while waiting behind the obstruction, and the return
            // while its rear bumper is drawing clear.
            if(Crash8On && (c.stuck>2.6f || c.crash8Past!=0)){
                if(walking && parkFloor==c.deck && !coop16ServerOn && c.crash8Past<=0 && ownRound16){
                    int avoid=AvoidSignal22(c,shellMap,c.crash8Past==OwnUid16);
                    if(avoid!=0)return avoid;
                }
                for(int i=0;i<traffic.Count;i++){
                    var other=traffic[i];
                    if(other==c || other.deck!=c.deck || c.crash8Past!=0 && other.uid!=c.crash8Past || !Standing14(other))continue;
                    int avoid=AvoidSignal22(c,other.lane,c.crash8Past==other.uid);
                    if(avoid!=0)return avoid;
                }
            }
            // The existing parked-car plan shifts both lanes for a run of spaces.
            var street=data.parking17?.Of(c.road.id);
            if(street==null)return 0;
            float s=street.Project(c.position,out _,out _,out _);
            float shift=-street.side*c.step*(street.Weight(s+12*c.step)-street.Weight(s));
            return Mathf.Abs(shift)>.035f?shift>0?2:1:0;
        }
        static int AvoidSignal22(Neighbor c,Vector2 point,bool passing){
            var d=point-c.lane;
            float along=Vector2.Dot(d,c.forward);
            if(passing)return along< -2 && along> -7?2:0;
            return along>0 && along<11 && Mathf.Abs(Vector2.Dot(d,Right22(c.forward)))<2.4f?1:0;
        }
        static void Indicate22(ref Intent22 m,int side,float dt){
            m.signalAge=m.blink==side?m.signalAge+dt:0;
            m.blink=side;
        }
        void PlanManners22(float dt){
            if(!mannersLive22)return;
            long mark=StartCost22();
            surveys22=0;
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                ref var m=ref c.manners22;
                if(c.duty22!=Duty22.None)continue;
                if(c.crash8!=0 || c.gone || c.life21!=0){
                    m.move=Move22.Lane;m.shift=m.rate=m.door=m.blink=0;m.offset=default;
                    m.passing=0;m.flash=m.arm=0;continue;
                }
                int at=i*PathSteps;
                if(c.ride14){m.job=Job22.Car;Indicate22(ref m,LaneSignal22(c,at),dt);continue;}
                m.flash=Mathf.Max(0,m.flash-dt);m.cool=Mathf.Max(0,m.cool-dt);m.arm=Mathf.Max(0,m.arm-dt);
                bool sample=(m.sample-=dt)<=0;
                if(sample){m.sample=.22f;m.contour=Contour22(c,at);}
                m.cap=m.job==Job22.Tractor?Mathf.Min(3.55f,m.contour):m.contour;
                if((m.offer-=dt)>0)m.cap=Mathf.Min(m.cap,m.offerCap);
                float junction=c.curving?0:c.planned?ToNode(c):float.PositiveInfinity;
                if(m.driver==Driver22.Visitor && junction<34)m.cap=Mathf.Min(m.cap,6.3f+junction*.095f);
                Roadside22(c,i,dt,sample,junction);
                int side=Signal22(c);
                float lead=m.driver==Driver22.Hurried?1.3f:m.driver==Driver22.Visitor?1.65f:m.driver==Driver22.Careful?3.5f:2.5f;
                if((side==0 || c.curving) && c.planned && c.exit!=null && c.turnKind!=0 && (c.curving || junction<=TurnEntry(c)+Mathf.Max(9,c.speed*lead) ||
                    m.blink==c.turnKind))side=c.turnKind;
                if(side==0)side=LaneSignal22(c,at);
                Indicate22(ref m,side,dt);
            }
            EndCost22(mark);
        }
        static void Flash22(Neighbor c){
            ref var m=ref c.manners22;
            if(c.duty22!=Duty22.None || c.ride14 || m.cool>0 || m.Priority)return;
            m.flash=.64f;m.cool=8;
        }
        void LimitManners22(Neighbor c,float dt,ref float desired){
            if(!mannersLive22 || c.duty22!=Duty22.None)return;
            long mark=StartCost22();
            ref var m=ref c.manners22;
            // Ease into the new cap. Nothing here raises a signal, junction, crash,
            // walker or queue limit, or overrides a pre-existing hard stop.
            float rate=m.move==Move22.Lane?2.4f:m.move==Move22.Pass?4:3.6f;
            desired=Mathf.Min(desired,Mathf.Max(m.cap,c.speed-dt*rate));
            if(c.blockedFor>0 && c.hornIn<=0 && !m.asked &&
                c.blockedFor+dt>=(m.driver==Driver22.Hurried?1.25f:m.driver==Driver22.Student?2.1f:3.1f))
                Complain22(c);
            EndCost22(mark);
        }
        void Complain22(Neighbor c){
            ref var m=ref c.manners22;
            if(coop16ServerOn || Valley.Headless || m.asked || c.hornIn>0)return;
            m.asked=true;m.arm=1.45f;
            bool hurry=m.driver==Driver22.Hurried;
            if(!walking || hurry)Sound(c,hurry || m.driver==Driver22.Student?2:1,hurry?.9f:.55f);
            c.hornIn=hurry?6:12;
            if(!Talk16ToastUp && !Talk16PhoneSpeaking && !Talk16MissionBlocking && !Talk16BannerUp && !cleanFrame)
                Tell(hurry?"Driver  “Come on, I’m late!”":m.driver==Driver22.Careful?"Driver  “Are you all right?”":
                    m.driver==Driver22.Student?"Driver  “I’ve got class!”":m.driver==Driver22.Visitor?
                    "Driver  “Is this the way to campus?”":"Driver  “Can I get by?”",2.3f);
        }
        void AdvanceManners22(Neighbor c,ref float metres){
            if(!mannersLive22 || c.manners22.move==Move22.Lane)return;
            long mark=StartCost22();
            Shift22(c,ref metres);
            EndCost22(mark);
        }
        void FinishManners22(Neighbor c,float dt){
            if(!mannersLive22 || c.duty22!=Duty22.None)return;
            long mark=StartCost22();
            ref var m=ref c.manners22;
            if(m.shift!=0){
                m.offset=Right22(c.forward)*m.shift;
                c.lane+=m.offset;
            }else m.offset=default;
            // A purely lateral obstruction is discovered after the stock
            // stuck clock. Keep those seconds even on a slow (large dt) frame.
            m.blockedStep=c.speed==0 && m.move!=Move22.Lane?m.blockedStep+dt:0;
            c.stuck=Mathf.Max(c.stuck,m.blockedStep);
            if(c.speed<.1f || c.startSpeed-c.speed>dt*.65f)m.brake=.16f;
            else m.brake=Mathf.Max(0,m.brake-dt);
            c.braking=c.braking || m.brake>0;
            if(c.curving && c.turnKind!=0 && m.blink!=c.turnKind)Indicate22(ref m,c.turnKind,dt);
            EndCost22(mark);
        }
        bool PoseManners22(Neighbor c,Matrix4x4 pose){
            if(!mannersLive22 || Valley.Headless)return false;
            long mark=StartCost22();
            c.pose22=pose;
            EndCost22(mark);
            return !c.ride14 && c.manners22.Special && vehicles22!=null;
        }

        // Snapshot bits 0,1 already mean brakes and loose body. Seven denotes
        // a bus with doors opening. No packet size or version change.
        static int Flags22(Neighbor c){
            if(!mannersLive22)return 0;
            if(c.crash8!=0)return c.manners22.Special?(int)c.manners22.job<<4:0;
            ref var m=ref c.manners22;
            int role=m.job==Job22.Bus && m.move==Move22.Dwell && m.dwell<11.2f?7:(int)m.job;
            return (m.blink<<2) | (role<<4) | (m.flash>0?128:0);
        }
        static void Mirror22(Neighbor c,int flags,float dt){
            if(!mannersLive22)return;
            ref var m=ref c.manners22;
            m.arm=0;
            int role=(flags>>4)&7;
            m.job=role==7?Job22.Bus:(Job22)role;
            m.door=Mathf.MoveTowards(m.door,role==7?1:0,dt*1.25f);
            Indicate22(ref m,(flags>>2)&3,dt);
            m.flash=(flags&128)!=0?.2f:0;
        }
    }
}
