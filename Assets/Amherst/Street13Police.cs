using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Amherst.WorldData;

// The wanted level made visible: black and white sedans that come by road, chase,
// ram and box in, officers on foot who arrest, and the way out of it all.
// The numbers and the clock of a chase are in Police30.cs. Out of everybody's sight the search begins, wherever the cars
// are; the stars go out together. With friends the host decides; a guest works out the same view for his own screen.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Street13CopCount=6,Street13OfficerCount=4,Street13PoliceType=Cars18.Police;
        const float Street13CopLength=4.6f,Street13CopWidth=1.86f;
        sealed class Street13Cop {
            public Steer79 steer79;
            public bool on,sent,wood;
            internal bool report101,walking117;
            internal int detour117;
            internal readonly WorldData.RouteWork route117=new();
#if AMHERST_TESTS
            internal string wait101;
            internal int blocker101;
#endif
            public Vector2 map,forward,goal;
            public Vector2 dispatchAt61;
            public float dispatchStill61,waiting65;
            public float speed,travel,repath,stuck,rammed;
            public List<Vector2> route;
            public int next,who;
            public GameObject go;public Rigidbody body;
            public Vector3 at;public Quaternion turn;
            public Motion18 motion;
            internal readonly Neighborhood.Open18 cover81=new();
        }
        sealed partial class Street13Officer {
            internal bool approach117;
            public bool on;
            internal int door127Side;
            public CastRig rig;public Rag10Body rag;
            public Vector2 map;
            public float heading,phase,clock,arrest,cool,down,coop29Down;
            public int cop,hits;
#if AMHERST_TESTS
            internal Vector2 refused101;
            internal string reason101;
#endif
            public float best65,stalled65,detour65,side65;
        }
        readonly Street13Cop[] street13Cops=new Street13Cop[Street13CopCount];
        readonly Street13Officer[] street13Officers=new Street13Officer[Street13OfficerCount];
        Transform street13Root;
        Material street13Red,street13Blue;
        bool street13Seen,street13Searching,street13Changed;
        float street13Hidden,street13Look_,street13Spawn,street13Alert;
        Vector2 street13LastSeen,police30Going;
        float police30Earned,police30Unseen,police30Glimpse;
        int police30Key;

        void Street13PoliceStart(){
            street13Root=new GameObject("Street13 police").transform;
            for(int i=0;i<Street13CopCount;i++){
                var c=street13Cops[i]=new Street13Cop();
                c.go=new GameObject("Street13 police car "+i);
                c.go.transform.SetParent(street13Root,false);
                c.body=c.go.AddComponent<Rigidbody>();c.body.isKinematic=true;c.body.useGravity=false;
                var box=c.go.AddComponent<BoxCollider>();
                box.size=new Vector3(Street13CopWidth,1.17f,Street13CopLength);box.center=new Vector3(0,.87f,0);
                c.go.SetActive(false);
            }
            street13Red=Street13Glow(new Color(1,.04f,.02f),9000);
            street13Blue=Street13Glow(new Color(.03f,.12f,1),9000);
            Street13Uniforms();
            PoliceStart76();
            StartViews81();
            if(!Valley.Headless)fleet73[0].view73=new HeliView73(this);
        }
        static Material Street13Glow(Color color,float nits){
            var m=Valley.NewMaterial("LitEmissive");
            if(m!=null){m.SetColor("_BaseColor",color*.3f);LitGlow.Set(m,color*nits);}
            return m;
        }
        int Coop29Quarry=>coop16PoliceFor>=0?coop16PoliceFor:Coop16Me;
        void Street13PoliceClear(){
            if(!coop16Client)Street13PoliceClear(coop16On?Coop29Quarry:-1);
            street13Seen=false;street13Spawn=street13Look_=0;Police30Fresh();
        }
        void Street13PoliceClear(int seat){
            if(seat<0)System.Array.Clear(stops94,0,stops94.Length);
            else stops94[seat]=default;
            for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                if(c!=null&&(seat<0||c.who==seat))Coop29Retire(i);
            }
        }
        void Coop29Retire(int i){
            Release81(i);
            foreach(var o in street13Officers)if(o!=null&&o.on&&o.cop==i)Street13Dismiss(o);
            var c=street13Cops[i];
            if(c.on)Collide16Drop(i);
            CloseCover81(c);
            c.on=c.sent=c.report101=c.walking117=false;c.detour117=0;c.route=null;
            if(c.go!=null)c.go.SetActive(false);
        }
        // Nobody has had a look yet.
        void Police30Fresh(){
#if AMHERST_TESTS
            if(coop16Probing||street13Probing)arrest101Ticks[Coop29Quarry]=0;
#endif
            street13Alert=Police30.Dispatch;street13Hidden=police30Earned=police30Unseen=police30Glimpse=0;police30Going=default;street13Searching=false;
        }
        void Street13PoliceDispose(){
            ResetHeli73(true);
            Street13PoliceClear();
            foreach(var c in street13Cops)if(c!=null)CloseCover81(c);
            Wheels32BarDispose();
            if(street13Root)Destroy(street13Root.gameObject);
            if(street13Worn)Destroy(street13Worn.gameObject);
            Material[] mine={street13Red,street13Blue};
            foreach(var m in mine)if(m)Destroy(m);
        }

        // Traffic stops short of a police car ahead of it (called from DriveCar, TrafficLife.cs).
        float Street13Limit(Neighbor car,float meters){
            foreach(var c in street13Cops){
                if(c==null||!c.on)continue;
                var rel=c.map-car.lane;
                float ahead=Vector2.Dot(rel,car.forward);
                if(ahead<=0||ahead>25||Mathf.Abs(rel.x*car.forward.y-rel.y*car.forward.x)>2.1f)continue;
                float room=Mathf.Max(0,ahead-.5f*(Street13CopLength+BodyLength(car))-1.2f);
                if(room>=meters+car.speed*car.speed/12)continue;
                meters=Mathf.Min(meters,room);car.speed=Mathf.Min(car.speed,Mathf.Sqrt(12*room));car.braking=true;
            }
            return meters;
        }

        bool Street13PoliceWithin(Vector2 at,float metres){
            float r=metres*metres;
            foreach(var c in street13Cops)if(c!=null&&c.on&&(c.map-at).sqrMagnitude<r)return true;
            foreach(var o in street13Officers)if(o!=null&&o.on&&!o.guns27Dead&&o.rag==null&&o.coop29Down<=0&&(o.map-at).sqrMagnitude<r)return true;
            return false;
        }
        // Nothing but air between, sampled every five metres.
        bool Street13Line(Vector2 from,Vector2 to){
            var d=to-from;
            float length=d.magnitude;
            for(float s=4;s<length-3;s+=5)if(town.InBuilding(from+d*(s/length)))return false;
            return true;
        }
        // Round the place last seen, on the maps too (I5aMap.cs, Radar15.cs).
        float Street13Sight=>Police30.Area[street13Stars];
        // Trees between, away from the road.
        bool Police30Wood(Vector2 p){
            var tile=town.Tile(p);
            if(tile==null)return false;
            byte a=tile.At(p).a;
            return (a==9||a==10||a==13)&&(!RoadNear(p,out var road)||road.distance>6);
        }
        // A clear line between two people on the ground: no house, no rise in the road, no thick wood.
        bool Police30Line(Vector2 from,Vector2 to){
            var d=to-from;
            float length=d.magnitude,wood=0;
            bool land=data.spans.At(from)==null&&data.spans.At(to)==null;
            float low=land?data.Height(from)+1.3f:0,high=land?data.Height(to)+1.2f:0;
            for(float s=4;s<length-3;s+=5){
                var p=from+d*(s/length);
                if(land&&data.Height(p)>Mathf.Lerp(low,high,s/length)+.3f)return false;
                if(Police30Wood(p)&&(wood+=5)>=Police30.Cover)return false;
            }
            // Sampling alone skips corners and walls at arm's length.
            if(length<.1f)return true;
            var start=data.World(from,1.3f);
            var ray=data.World(to,1.2f)-start;
            return town.Guns27Built(start,ray.normalized,.03f,ray.magnitude)>=ray.magnitude;
        }
        // A seated rider must leave the vehicle before a foot arrest.
        bool Passenger86=>coop29Away?(Coop29Guest.flags&F16Riding)!=0:Coop16Riding;
        bool PoliceFoot86=>Feet13&&!Passenger86&&!TriumphRiding;
        float Police30Range=>Police30.Range(Valley.Night,!PoliceFoot86&&(coop29Away?(Coop29Guest.pose.lamps&1)!=0:lampHeadOn));
        // The officer has got out: nobody looks out of the car.
        bool Police30Empty(int car){
            return Wreck31Dead(Wreck31Police(car))||street13Cops[car].sent||Coop29Deployed(car);
        }
#if AMHERST_TESTS
        int police30Cars33,police30Men33;
#endif
        // Whether any officer has a clear view of the player now, and from close by.
        bool Police30Watched(out bool near){
#if AMHERST_TESTS
            police30Cars33=police30Men33=0;
#endif
            float range=Police30Range;
            bool seen=near=false;
            for(int i=0;i<street13Cops.Length&&!near;i++){
                var c=street13Cops[i];
                if(c==null||!c.on||c.who!=Coop29Quarry||Collide16Wrecked(i)||Police30Empty(i))continue;
                Police30Eye(3,i,c.map,c.forward,range,ref seen,ref near);
            }
            for(int i=0;i<street13Officers.Length&&!near;i++){
                var o=street13Officers[i];
                if(o==null||!o.on||street13Cops[o.cop].who!=Coop29Quarry||o.guns27Dead||o.rag!=null||o.coop29Down>0)continue;
                Police30Eye(2,i,o.map,Direction(o.heading),range,ref seen,ref near);
            }
            return seen;
        }
        void Police30Eye(int kind,int index,Vector2 eye,Vector2 forward,float range,ref bool seen,ref bool near){
            if(!Police30.Looks(eye,forward,player,range))return;
#if AMHERST_TESTS
            if(kind==2)police30Men33|=1<<index;else police30Cars33|=1<<index;
#endif
            bool close=(eye-player).sqrMagnitude<Police30.Near*Police30.Near;
            if(seen&&!close||!Coop29PoliceLine(kind,index,eye))return;
            seen=true;near=close;
        }

        void Street13PoliceTick(float dt){
#if AMHERST_TESTS
            if(freeze81)return;
#endif
            TickHeli73(dt);
            DogsTick81(dt);
            Tick94(dt);
            if(Inside73()){
                if(street13Stars>0)Street13Evasion(dt);
                PatrolTick76();FootTick76();return;
            }
            if(street13Stars==0){PatrolTick76();street13Alert=Police30.Dispatch;return;}
            Police30Quarry();
            int out_=0;
            for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                if(!c.on||c.who!=Coop29Quarry)continue;
                if((c.map-player).sqrMagnitude>Police30.Leave*Police30.Leave&&(coop29Away||!Valley.Visible(c.at,3))){Coop29Retire(i);continue;}
                if(Collide16Wrecked(i)||Wreck31Dead(Wreck31Police(i)))continue;
                // Backing and nudging can reset the speed timer without clearing the block.
                if((!c.report101&&street13Alert<=0)||c.sent||(c.map-c.dispatchAt61).sqrMagnitude>Street13CopLength*Street13CopLength){
                    c.dispatchAt61=c.map;c.dispatchStill61=0;
                }else if((c.dispatchStill61+=dt)>5&&!c.report101&&Coop16Nearest2(c.map)>45*45&&
                    (!Valley.Visible(c.at,3)||!coop16On&&!Police30Line(c.map,player))){
                    Coop29Retire(i);continue;
                }
                out_++;
            }
            street13Spawn-=dt;
            // Search with the units already dispatched. Only the first car may still be missing.
            int quota=coop16On?coop29Quota[Coop29Quarry]:Police30.Cars[street13Stars];
            if(street13Spawn<=0&&out_<quota&&(!street13Searching||out_==0&&street13Alert>0))
                street13Spawn=Street13SpawnCop()?Police30.Every[street13Stars]:.25f;
            Street13Evasion(dt);
            PatrolTick76();
            FootTick76();
            if(street13Stars==0)return;
            bool moved=false,planned=false;
            int relief65=ReliefCar65();
            for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                if(!c.on||c.who!=Coop29Quarry)continue;
                if(Wreck31Dead(Wreck31Police(i))){c.speed=0;continue;}
                Street13Drive(c,i,dt,ref planned,relief65:i==relief65);
                moved|=c.go.activeSelf;
            }
            if(!coop16On)Street13PoliceSubmit();
            if(moved)Physics.SyncTransforms();
            for(int i=0;i<street13Officers.Length;i++){
                var o=street13Officers[i];
                if(o.on&&street13Cops[o.cop].who==Coop29Quarry){
                    if(street13Stars>=4&&!sent81[o.cop]&&street13Cops[o.cop].sent&&o.clock<2)Deploy81(o,street13Cops[o.cop]);
                    Street13Walk(o,dt);
                }
                if(street13Stars==0||street13Outcome!=0)break;
            }
        }
        // The fleet draws the car; its flashing lights come on in PlayLate.
        void Street13PoliceSubmit(){
            var axles=town.Axles18(Street13PoliceType);
            for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                if(!c.on){if(c.cover81.on)CloseCover81(c);continue;}
                if(!Valley.Headless&&(c.cover81.on||live81!=0||c.sent||coop16Client))Cover81(c,i);
                var pose=Matrix4x4.TRS(c.at,c.turn,Vector3.one);
                c.motion.lean=Homecoming.Lean20Shape(Street13PoliceType);c.motion.Step(in pose,axles.z-axles.w,Valley.Dt);
                c.motion.steer=c.steer79.wheel79*Mathf.Rad2Deg;
                Neighborhood.Motion18Give(in pose,in c.motion);
                town.passing.Add(new Neighborhood.PassingCar{type=Street13PoliceType,paint=0,cars128Id=20000+i,travel=c.travel,pose=pose,reverse79=c.speed<0});
            }
        }
        // Changing seats on the authority never starts a new chase.
        void Police30Quarry(){
            int who=Mathf.Max(0,coop16PoliceFor),key=0;
            if(who>0){var g=coop16Guests[who];key=g.pose.pose==Lake27BoatPose?-1:(g.flags&F16Walking)!=0?police30Key:1+(g.flags&(F16Other|F16Triumph|F16Coupe))*4096+g.type*16+g.paint;}
            if(key!=police30Key){
                if(police30Key!=0&&!street13Seen)street13Changed=true;
                police30Key=key;
            }
        }
        // The clock of Police30.cs on the state of the game.
        Police30.Turn Police30Step(float step){
            // Everybody else may only start it again (a new crime) or run it out, not hold it.
            if(street13Hidden<=0)police30Earned=police30Unseen=0;
            else police30Earned=Mathf.Max(police30Earned,street13Hidden);
            bool near=false;
            bool watched=!Inside73()&&Police30Watched(out near);
            if(Inside73())street13Alert=0;
            bool view=Heat21Seen(watched),arrived=false;
            if(street13Alert>0)for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                arrived|=c.on&&c.who==Coop29Quarry&&(c.map-street13LastSeen).sqrMagnitude<Police30.Arrive*Police30.Arrive;
            }
            var chase=new Police30.Chase{Earned=police30Earned,Unseen=police30Unseen,Glimpse=police30Glimpse,
                Wait=Mathf.Max(0,street13Alert),Seen=street13Seen,Searching=street13Searching};
            var turn=chase.Step(step,street13Stars,view,near,PoliceFoot86,street13Changed,arrived);
#if AMHERST_TESTS
            if(coop16Probing||street13Probing)Arrest101Note();
            if(turn==Police30.Turn.Free&&coop29Away&&coop16Probing){
                var g=Coop29Guest;
                Debug.Log($"PROBE NOTE coop16 free seat={Coop29Quarry} stars={street13Stars} foot={PoliceFoot86} at={player} ageMs={(Coop16Now-g.last)*1000:F0} "+
                    $"keeper={Coop29Keeper(Coop29Quarry)} coneCars={police30Cars33} clearCars={g.pose.carsClear} coneMen={police30Men33} clearMen={g.pose.menClear} "+
                    $"watched={watched} near={near} view={view} unknown={Heat21Unknown} earned={chase.Earned:F2}");
            }
#endif
            police30Earned=street13Hidden=chase.Earned;police30Unseen=chase.Unseen;police30Glimpse=chase.Glimpse;
            street13Alert=chase.Wait;street13Seen=chase.Seen;street13Searching=chase.Searching;
            if(turn==Police30.Turn.Sighted){
                street13LastSeen=player;
                police30Going=!PoliceFoot86&&Mathf.Abs(Pace13)>3?Direction(heading)*Mathf.Sign(Pace13):default;
            }
            return turn;
        }
        const float Police30Every=.125f;
        void Street13Evasion(float dt){
            if((street13Look_-=dt)>0)return;
            street13Look_+=Police30Every;
            var turn=Police30Step(Police30Every);
            if(turn==Police30.Turn.Sighted)Heat21Met();
            if(turn!=Police30.Turn.Free)return;
            // All of them together.
            street13Stars=0;street13Heat=0;street13Hidden=0;street13Searching=street13Changed=false;
            Street13PoliceClear();Tell("They lost you",3);Heat21Lost();
        }
        // Anywhere on a road, not only at its corners: a long rural road has no node for hundreds of metres.
        // Police need no streamed cell (roads and heights are always loaded), so residency is not asked.
        int street13Dry,street13FarOff,street13Indoors,street13InView,street13Crowded;
        float street13LogAt;
        // A place in plain view of the camera, or of a friend. After a dozen failed tries only near places count:
        // two friends who look opposite ways would else keep every police car away.
        bool PoliceVisible90(Vector2 at,bool wide){
            float reach=wide?180:600;
            float d=(at-Coop29Home).magnitude;
            if(!coop16ServerOn&&d<reach&&Valley.Visible(data.spans.Position(at,null,1),4)&&(d<60||Street13Line(Coop29Home,at)))return true;
            return GuestSees90(at,Mathf.Min(reach,300));
        }
        bool GuestSees90(Vector2 at,float reach){
            if(!coop16On)return false;
            for(int i=coop16ServerOn?1:0;i<coop16Guests.Length;i++){
                var guest=coop16Guests[i];
                if(i==Coop16Me||!guest.here||!guest.heard)continue;
                var delta=at-guest.map;
                // Allow for the chase camera and its quantized heading.
                var forward=Direction((guest.pose.menClear>>4)*Mathf.PI/8);
                if(delta.sqrMagnitude<20*20||delta.sqrMagnitude<reach*reach&&Vector2.Dot(delta,forward)>-.25f*delta.magnitude&&
                    (delta.sqrMagnitude<60*60||Street13Line(guest.map,at)))return true;
            }
            return false;
        }
        bool Street13SpawnCop(){
            Street13Cop free=null;
            foreach(var c in street13Cops)if(!c.on){free=c;break;}
            if(free==null){Street13SpawnNote("no free car");return false;}
            bool patrol=street13Stars==0,looked=street13Alert<=0,about=!patrol&&(street13Seen||!looked);
            var centre=street13Seen&&!patrol?player:street13LastSeen;
            // A nearby patrol can reach a compliant pedestrian quickly.
            bool report=!patrol&&!looked&&street13Stars<=3&&Quiet65&&!Heat21Unknown&&(player-centre).sqrMagnitude<9;
            float least=about?Police30.Join:0,most=patrol?Heat21CircleRadius:about?250:Police30.Area[street13Stars];
            var going=!PoliceFoot86?Mathf.Abs(Pace13)>2?Direction(heading)*Mathf.Sign(Pace13):default:
                (player-street13LastSeen).sqrMagnitude>25?(player-street13LastSeen).normalized:default;
            int ways=0;
            for(int attempt=0;attempt<6;attempt++){
                int serial=++street13Serial;
                // Try hidden side streets before the longer routes.
                bool local=report&&(attempt<5||street13Dry<2);
                // Beyond 60 m a building can hide the car from opposing cameras.
                float inner=attempt<3?Police30.FirstFoot:Police30.FirstFootMax;
                float outer=attempt<3?Police30.FirstFootMax:Police30.Day;
                float radius=Mathf.Lerp(local?inner:least,local?outer:most,Valley.Hash01(serial,617));
                var p=centre+Direction(Valley.Hash01(serial,613)*Mathf.PI*2)*radius;
                if(local&&attempt<2&&RoadNear(centre,out var lane))
                    p=centre+Direction(lane.heading)*(attempt==0?1:-1)*45;
                var q=data.Pin(p,"Street13",free.route117.pin).position;
                float d=(q-player).magnitude;
                bool allowed=patrol?d>=80&&d<=Police30.Leave-30:
                    local?d>=Police30.FirstFoot&&(q-centre).sqrMagnitude<=outer*outer:
                    Police30.Joins(q,player,going,street13LastSeen,street13Seen,looked,street13Stars);
                if(!allowed){street13FarOff++;continue;}
                if(town.InBuilding(q)){street13Indoors++;continue;}
                if(PoliceVisible90(q,!report&&street13Dry>=12)){street13InView++;continue;}
                bool taken=false;
                foreach(var c in street13Cops)if(c.on&&(c.map-q).sqrMagnitude<100)taken=true;
                // Nor on top of anything that drives here.
                foreach(var c in traffic)if((c.lane-q).sqrMagnitude<12*12){taken=true;break;}
                if(taken){street13Crowded++;continue;}
                free.map=free.dispatchAt61=q;free.dispatchStill61=0;free.goal=street13LastSeen;
                Street13Plan(free);
                // The first ones have to be there soon, or whoever just stands there is never found.
                if(!looked&&!patrol&&(free.route.Count==0||WorldData.Length(free.route,q)>(local?outer+10:Police30.FirstRoad))){
                    street13FarOff++;
                    if(++ways==2)break;
                    continue;
                }
                street13Dry=0;
                Wreck31Reuse(Wreck31Police(System.Array.IndexOf(street13Cops,free)));
                Release81(System.Array.IndexOf(street13Cops,free));
                free.report101=report;free.detour117=0;free.walking117=false;
                free.who=Coop29Quarry;free.on=true;free.sent=free.wood=false;free.speed=local?10:.6f*Police30.Pace[street13Stars];free.travel=free.stuck=free.rammed=free.waiting65=0;
                Collide16Drop(System.Array.IndexOf(street13Cops,free));
                free.steer79=default;free.motion=default;
                free.forward=(free.goal-q).normalized;
                if(free.route!=null&&free.route.Count>1&&(free.route[1]-q).sqrMagnitude>.01f)free.forward=(free.route[1]-q).normalized;
                Street13Place(free);
                return true;
            }
            street13Dry++;
            Street13SpawnNote("no place");
            return false;
        }
        // Probe runs only, at most one line in five seconds: why nothing was spawned.
        void Street13SpawnNote(string why){
            if(!street13Probing||Time.unscaledTime<street13LogAt)return;
            street13LogAt=Time.unscaledTime+5;
            Debug.Log($"AMHERST street13 spawn failed: {why}; distance {street13FarOff}, building {street13Indoors}, in view {street13InView}, taken {street13Crowded}; player ({player.x:F0},{player.y:F0})");
            street13FarOff=street13Indoors=street13InView=street13Crowded=0;
        }
        void Street13Plan(Street13Cop c){
            c.repath=2.5f+Valley.Hash01(++street13Serial,619);
            var work=c==rage27Pilot?rage27Route:c.route117;
            c.route=data.Route(c.map,data.Pin(c.goal,"Street13",work.pin),null,work);
            c.next=0;
        }
        readonly WorldData.RouteWork police117Out=new(),police117Back=new();

        // Try one side street per planning turn. Neither leg may cross the obstruction.
        bool Police117Around(Street13Cop c,Vector2 blocked){
            var side=new Vector2(-blocked.y,blocked.x);
            var via=data.Pin(c.map+side*(c.detour117==1?38:-38),"Street13",police117Out.pin);
            if(Mathf.Abs(Vector2.Dot(via.position-c.map,side))<15)return false;
            var first=data.Route(c.map,via,null,police117Out);
            if(first.Count==0)return false;
            var last=data.Route(via.position,data.Pin(c.goal,"Street13",police117Back.pin),null,police117Back);
            if(last.Count==0||first.Count+last.Count>WorldData.RouteWork.Limit||
                WorldData.Length(first,c.map)+WorldData.Length(last,via.position)>Police30.FirstRoad)return false;
            var from=c.map;
            var obstruction=from+blocked*7;
            for(int i=0;i<first.Count+last.Count;i++){
                var to=i<first.Count?first[i]:last[i-first.Count];
                var span=to-from;
                var closest=from+span*Mathf.Clamp01(Vector2.Dot(obstruction-from,span)/Mathf.Max(.001f,span.sqrMagnitude));
                if((closest-obstruction).sqrMagnitude<16)return false;
                from=to;
            }
            c.route=c.route117.path;c.route.Clear();c.route.AddRange(first);c.route.AddRange(last);
            c.next=0;
            return true;
        }
        void Street13Place(Street13Cop c){
            float facing=Heading(c.forward);
            c.at=data.spans.Position(c.map,null,.012f);
            c.turn=data.spans.Rotation(c.map,facing,null);
            // Solid next to any player, not only next to the one it is after.
            bool close=Coop16Nearest2(c.map)<45*45;
            c.go.transform.SetPositionAndRotation(c.at,c.turn);
            if(c.go.activeSelf!=close)c.go.SetActive(close);
            if(close){c.body.position=c.at;c.body.rotation=c.turn;}
        }
        void Street13Drive(Street13Cop c,int index,float dt,ref bool planned,Neighbor pursuer=null,bool relief65=false){
            bool civilian=pursuer!=null;
            c.rammed-=dt;
#if AMHERST_TESTS
            c.blocker101=-1;c.wait101="moving";
#endif
            // The body takes over until the car lands on its wheels.
            if(!civilian&&Collide16Down(index))return;
            float d=((civilian?Rage27Target:player)-c.map).magnitude;
            // Finish checking the report even if the search starts on the way.
            if(c.report101&&(street13Seen||Heat21Unknown)){
                c.report101=c.walking117=false;c.detour117=0;c.repath=0;
            }
            if(civilian)c.goal=rage27SeenAt;
            else if(c.report101)c.goal=street13LastSeen;
            else if(street13Searching&&street13Alert<=0){
                // Looking: to where they were last seen, then round about it, the more stars the further on.
                float area=Police30.Area[street13Stars];
                if((c.goal-c.map).sqrMagnitude<20*20||(c.goal-street13LastSeen).sqrMagnitude>area*area*3.24f){
                    int serial=++street13Serial;
                    c.goal=street13LastSeen+police30Going*(Police30.Lead[street13Stars]*area)+
                        Direction(Valley.Hash01(serial,631)*Mathf.PI*2)*(area*(.2f+.75f*Valley.Hash01(serial,641)));
                    c.repath=0;
                }
            }else c.goal=street13Seen?player:street13LastSeen+police30Going*(15*Mathf.Min(3,police30Unseen));
            c.repath-=dt;
            if(c.repath<=0&&!planned&&c.detour117==0){planned=true;Street13Plan(c);}
            while(c.route!=null&&c.next<c.route.Count&&(c.route[c.next]-c.map).sqrMagnitude<5*5)c.next++;
            if(c.report101&&!c.walking117&&c.dispatchStill61>2){
                // Nearby, walking beats turning around and driving the block.
                if((c.goal-c.map).sqrMagnitude<Street13OfficerFar*Street13OfficerFar||c.detour117>=2)
                    c.walking117=true;
                else if(!planned){
                    planned=true;
                    var hit=c.route!=null&&c.next<c.route.Count?c.route[c.next]:c.goal;
                    c.detour117++;
                    if(Police117Around(c,(hit-c.map).normalized)){
                        c.dispatchAt61=c.map;c.dispatchStill61=0;
                        while(c.next<c.route.Count&&(c.route[c.next]-c.map).sqrMagnitude<25)c.next++;
                    }
                }
            }
            bool ended=c.route==null||c.next>=c.route.Count,small=false;
            if(!civilian){
                bool known=RoadNear(c.map,out var road);
                small=known&&road.type<2;c.wood=known&&road.distance>6&&Police30Wood(c.map);
            }
            bool direct=civilian?rage27Sight&&d<Rage27Open:street13Seen&&d<(ended?60:28)&&Coop29PoliceLine(3,index,c.map);
            bool ram=!civilian&&direct&&!PoliceFoot86&&street13Stars>=Police30.RamFrom;
            var target=direct?(civilian?Rage27Target:player):c.route!=null&&c.next<c.route.Count?c.route[c.next]:c.goal;
            var ahead=Direction(heading);
            if(ram&&d>7){
                // Each takes a side, so that together they close the way.
                var side=new Vector2(-ahead.y,ahead.x);
                target+=(index%4==0?-ahead*4:index%4==1?ahead*8:index%4==2?side*4:-side*4)+ahead*Mathf.Clamp(Pace13*.6f,-4,12);
            }
            float want=small?Police30.Town[street13Stars]:Police30.Pace[street13Stars];
            if(street13Searching&&street13Alert<=0)want*=.6f;
            // Behind a car they keep its pace, beside somebody on foot they stop.
            else if(direct&&!ram){
                // Leave a stopped driver room to pull away.
                float space=PoliceFoot86?(street13Stars==1&&Quiet65?6:11):15;
                want=Mathf.Min(want,Mathf.Max(0,(d-space)*.9f)+(PoliceFoot86?0:Mathf.Abs(Pace13)*.9f));
            }
            if(c.wood)want=Mathf.Min(want,6);
            if(!civilian&&!direct&&!ended){
                // Slow enough for the corners to come.
                var a=c.map;float far=0;
                for(int k=c.next;k+1<c.route.Count&&k<c.next+8;k++){
                    far+=(c.route[k]-a).magnitude;
                    if(far>c.speed*c.speed/16+10)break;
                    want=Mathf.Min(want,Police30.Before(Police30.Bend(a,c.route[k],c.route[k+1],Police30.Hold[street13Stars]),far));
                    a=c.route[k];
                }
            }
            float reportDistance2=(street13LastSeen-c.map).sqrMagnitude;
            // A car that sees the player drives up. It searches from a distance only on a report, or where it cannot go on.
            bool inspect=!civilian&&!c.sent&&(c.report101||street13Seen&&street13Stars<=3&&Quiet65)&&
                (c.report101&&(c.walking117||ended||reportDistance2<Street13ExitFar*Street13ExitFar)||reportDistance2<Police30.FirstFootMax*Police30.FirstFootMax&&c.stuck>1);
#if AMHERST_TESTS
            if(!civilian)c.wait101=c.sent?"deployed":relief65?"relief":inspect?"report":Heist29Holds(c.map)?"heist":want<.5f?"spacing":"moving";
#endif
            if(civilian)want=Rage27Speed(pursuer,d,direct,ref target);
            else if(c.sent||relief65||inspect)want=0;
            else if(Heist29Holds(c.map)||Cine132Brake(c.map,c.forward,9+c.speed*c.speed*.07f))want=0;
            else if(Collide16Live&&want>0)Collide16Steer(index,c.map,c.forward,c.speed,Collide16CopLength,Collide16CopWidth,false,20,ref want,ref target);
            if(civilian){
                Rage27Advance(pursuer,dt,target,want);
                return;
            }
            // Not through each other.
            foreach(var o in street13Cops){
                if(Collide16Live||o==c||!o.on)continue;
                var rel=o.map-c.map;
                if(rel.sqrMagnitude<30&&Vector2.Dot(rel,c.forward)>0&&Mathf.Abs(rel.x*c.forward.y-rel.y*c.forward.x)<1.9f){
                    want=Mathf.Min(want,Mathf.Max(0,o.speed*.7f));
#if AMHERST_TESTS
                    c.wait101="patrol";c.blocker101=System.Array.IndexOf(street13Cops,o);
#endif
                }
            }
            if(!PoliceFoot86){
                var size=Coop29Size();
                float gap=BoxGap(c.map,c.forward,Street13CopLength,Street13CopWidth,player,ahead,size.z,size.x,out var normal);
                if(gap<.2f){
                    // Driving into them is a crime; their driving into us is not.
                    if(!Passenger86&&Vector2.Dot(ahead*Pace13,-normal)>6&&c.rammed<=0){c.rammed=3;Street13Crime(Street13HeatRam,1);}
                    if(gap<-.05f)want=Mathf.Min(want,1);
                }
            }else if(d<3.2f&&Vector2.Dot(player-c.map,c.forward)>0){
                want=c.speed=0;
#if AMHERST_TESTS
                c.wait101="pedestrian";c.blocker101=Coop29Quarry;
#endif
            }
            if(!Pursue79(c,index,target,want,dt,null))return;
            c.stuck=Mathf.Abs(c.speed)<.5f&&(c.report101?reportDistance2>30*30:d>30)&&!c.sent?c.stuck+dt:0;
            // Dispatch ends on sight, even when traffic holds the car short of the exit radius.
            c.waiting65=!c.sent&&Mathf.Abs(c.speed)<.5f&&d<Street13ExitFar&&Quiet65&&street13Seen?c.waiting65+dt:0;
            if(!c.report101&&c.stuck>5&&!Valley.Visible(c.at,3)){c.on=false;c.go.SetActive(false);return;}
            Street13Place(c);
            // At the end of the road, stopped by trees, or held up for two seconds, they go on on foot.
            bool exit=street13Seen&&(PoliceFoot86||street13Stars>=4&&Mathf.Abs(Pace13)<1)&&
                d<(relief65||c.wood||ended||c.stuck>2?Street13ExitFar:Street13ExitReach);
            if(!c.sent&&(inspect||exit)&&Mathf.Abs(c.speed)<(c.wood?6.5f:2))Street13Deploy(c,index);
        }
        bool Pursue79(Street13Cop c,int index,Vector2 target,float want,float dt,Neighbor driver){
#if AMHERST_TESTS
            long start79=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            bool police=driver==null;
            float length=police?Collide16CopLength:BodyLength(driver),width=police?Collide16CopWidth:BodyWidth(driver);
            if(police&&Collide16Live&&Blocked79(index)&&!c.sent)c.steer79.Block79(c.map);
            if(!police){
                c.stuck=stopped79[index]==Time.frameCount&&Mathf.Abs(c.speed)<.2f?c.stuck+dt:0;
                if(c.stuck>2){c.steer79.Block79(c.map,collide16PassSide[index]);c.stuck=0;}
            }
            var next=c.map;var f=c.forward;
            // Use the same stopping distance as the road planner before reaching a wall.
            if(c.speed>1&&want>0){
                var ahead=c.map+f*(length*.5f+Mathf.Min(15,c.speed*c.speed/16));
                if(town.InBuilding(ahead)||Swim21Holds(ahead))want=1;
            }
            var old=c.steer79;
            var damage=Wreck31At(police?Wreck31Police(index):Wreck31Traffic(driver));
            c.steer79.Drive79(ref next,ref f,ref c.speed,target,want,police?Street13PoliceType:driver.type,
                dt,this,damage,police?Police30.Gain(Mathf.Abs(c.speed),street13Stars):9);
            float meters=c.steer79.travel79-old.travel79;
            var nose=next+f*(Mathf.Sign(meters)*length*.5f);
            var edge=new Vector2(-f.y,f.x)*(width*.45f);
            if(meters!=0&&(town.InBuilding(nose)||town.InBuilding(nose-edge)||town.InBuilding(nose+edge)||
                Swim21Holds(nose)||!police&&(ParkedHitsCar(next,f,length,width)||meters<0&&Obstacle22(driver,next,f)))){
#if AMHERST_TESTS
                if(police){c.wait101=Swim21Holds(nose)?"water":"building";c.blocker101=-1;}
#endif
                c.steer79=old;
                if(meters>0)c.steer79.Block79(c.map);
                else {c.steer79.Forward86();}
                c.speed=0;next=c.map;f=c.forward;c.repath=Mathf.Min(c.repath,.3f);
            }
            var proposed=next;
            bool whole=!police||!Collide16Live||Collide16Move(index,c.map,ref next,f,ref c.speed,length,width);
            if(whole){
                float fraction=next==proposed?1:Mathf.Clamp01((next-c.map).magnitude/Mathf.Max(.00001f,(proposed-c.map).magnitude));
                if(fraction<1){
                    c.steer79.CancelRoll79();
                    if(meters<0)c.steer79.Forward86();
                }
                c.forward=Vector2.Lerp(c.forward,f,fraction).normalized;
                c.travel+=Mathf.Sign(meters)*(next-c.map).magnitude;c.map=next;
            }
#if AMHERST_TESTS
            chaseTicks79+=System.Diagnostics.Stopwatch.GetTimestamp()-start79;
#endif
            return whole;
        }
        void Street13Deploy(Street13Cop c,int index,bool escaping=false){
            for(int slot=0;slot<street13Officers.Length;slot++){
                var o=street13Officers[(index+slot)%street13Officers.Length];
                if(o.on)continue;
                var side=new Vector2(-c.forward.y,c.forward.x);
                var at=c.map-side*1.7f;
                if(town.InBuilding(at))at=c.map+side*1.7f;
                o.door127Side=escaping?0:Vector2.Dot(at-c.map,side)<0?-1:1;
                o.approach117=c.report101;
                o.rig.steps48.Clear48();
                o.best65=o.stalled65=o.detour65=0;o.side65=index%2==0?1:-1;
#if AMHERST_TESTS
                o.reason101=null;o.refused101=default;
#endif
                o.back94=0;o.impact80=0;o.on=true;o.cop=index;o.map=at;o.heading=Heading((street13Seen?player:street13LastSeen)-at);o.phase=o.clock=o.arrest=o.cool=o.down=o.coop29Down=0;o.hits=0;
                o.Equip81(street13Stars);
                o.rig.body.gameObject.SetActive(true);
                c.sent=true;c.report101=c.walking117=false;c.detour117=0;c.repath=0;
                Street13Stand(o,0);
                o.ResetFoot76(escaping);
                if(!escaping)Deploy81(o,c);
                return;
            }
        }
        void Street13Dismiss(Street13Officer o){
            if(!o.on||o.guns27Dead&&!guns27Bury)return;      // a body stays (Guns27.cs)
            o.hit132?.Clear();o.hit132Packet=o.hit132Fall=0;
            FootHush76(o);
            if(o.carbine81){o.carbine81=false;CloseCover81(street13Cops[o.cop]);}
            o.draw77=o.guns27Hurt=o.guns27Cool=0;o.guns27Dead=o.guns27Drawn=o.guns27Warned=false;
            if(memory22!=null)TalkForget22(FolkCapacity+System.Array.IndexOf(street13Officers,o));
            if(o.rag!=null){Rag10End(o.rag);o.rag=null;}
            o.rig?.steps48.Clear48();
            o.on=false;o.door127Side=0;
            if(o.rig!=null&&o.rig.body!=null)o.rig.body.gameObject.SetActive(false);
            var c=street13Cops[o.cop];
            if(c!=null&&!Coop29Deployed(o.cop))c.sent=false;
        }
        bool Coop29Deployed(int car){
            foreach(var other in street13Officers)if(other!=null&&other.on&&other.cop==car&&!other.guns27Dead)return true;
            return false;
        }
        void Street13Stand(Street13Officer o,float moved,float dt=0,bool brake=false){
            var rig=o.rig;
            if(o.rag!=null){rig.steps48.Clear48();return;}
            rig.body.localScale=Vector3.one;
            rig.body.SetPositionAndRotation(data.spans.Position(o.map,null,town.WalkLift(o.map)+.009f),Quaternion.Euler(0,o.heading*Mathf.Rad2Deg,0));
            OfficerSteps48(o,moved,dt,brake);
        }
        void OfficerSteps48(Street13Officer o,float moved,float dt,bool brake){
            var rig=o.rig;
            if(o.guns27Dead||o.coop29Down>0){rig.steps48.Clear48();return;}
            if(dt<=0)dt=Time.deltaTime;
            FolkSteps48(rig,o.clock,dt,dt>0?moved/dt:0,brake:brake);
            o.phase=rig.steps48.gait.phase;
        }
        bool Quiet65=>PoliceFoot86&&!Swim21Refuge&&street13Outcome==0&&
            (Coop29Guest!=null?Mathf.Abs(Pace13):m10Speed)<.1f&&Valley.Time-guns27FiredAt>1.5f;

        // A stopped car outside the normal exit radius can send help without another dispatch.
        int ReliefCar65(){
            if(!street13Seen||!Quiet65)return -1;
            Street13Officer stuck=null,other=null;
            bool free=false;
            foreach(var o in street13Officers){
                if(!o.on){free=true;continue;}
                if(street13Cops[o.cop].who!=Coop29Quarry||o.guns27Dead||o.rag!=null||o.coop29Down>0)continue;
                if(o.stalled65>=(street13Stars==1?2:8)&&stuck==null)stuck=o;
                else if(other==null||o.stalled65<other.stalled65)other=o;
                if(o.arrest>0)return -1;
            }
            if(stuck==null&&other!=null)return -1;
            float best=Street13ExitFar*Street13ExitFar;
            int pick=-1;
            for(int i=0;free&&i<street13Cops.Length;i++){
                var c=street13Cops[i];
                if(!c.on||c.sent||c.who!=Coop29Quarry||(stuck==null&&c.waiting65<(street13Stars==1?1:8))||
                    Collide16Down(i)||Collide16Wrecked(i)||Wreck31Dead(Wreck31Police(i)))continue;
                float gap=(player-c.map).sqrMagnitude;
                if(gap<best){pick=i;best=gap;}
            }
            // Keep the request until the car has slowed enough for the officer to get out.
            if(stuck!=null&&(pick<0||street13Cops[pick].speed<2)){
                stuck.stalled65=stuck.best65=0;
                stuck.side65=-stuck.side65;stuck.detour65=1;
                if(pick<0&&other!=null){
                    other.side65=-stuck.side65;
                    other.detour65=0;
                }
            }
            return pick;
        }

        bool OpenStep65(Vector2 at,Street13Officer officer=null){
            bool wall=town.InBuilding(at);
            if(!wall&&!Swim21Holds(at))return true;
#if AMHERST_TESTS
            if(officer!=null){officer.refused101=at;officer.reason101=wall?"building":"water";}
#endif
            return false;
        }
        Vector2 Approach65(Street13Officer o,Vector2 dir,float step,float dt){
            // Keep following the same edge instead of bouncing between two blocked steps.
            o.detour65-=dt;
            var straight=o.map+dir*step;
            if(o.detour65<=0&&OpenStep65(straight,o))return straight;
            if(o.detour65<=0)o.detour65=.65f;
            float yaw=Heading(dir);
            for(int k=0;k<6;k++){
                float side=k<3?o.side65:-o.side65;
                var next=o.map+Direction(yaw+side*(1.2f+.55f*(k%3)))*step;
                if(OpenStep65(next,o)){o.side65=side;return next;}
            }
            return OpenStep65(straight,o)?straight:o.map;
        }

        void Street13Walk(Street13Officer o,float dt){
            if(o.guns27Dead||o.coop29Down>0||o.rag!=null){
                o.door127Side=0;o.rig.steps48.Clear48();
            }
            if(o.guns27Dead)return;
            o.clock+=dt;o.cool-=dt;
            // Up again: the police look before the officer can be called off (Police30 sees nobody who lies).
            if(o.coop29Down>0){o.coop29Down-=dt;o.arrest=0;if(o.coop29Down<=0){o.hits=0;street13Look_=0;}return;}
            if(o.rag!=null){
                o.down+=dt;o.arrest=0;
                if(!o.rag.used){o.rag=null;return;}
                var hips=o.rag.rising?o.rag.doll.hips.position:o.rag.doll.now[0];
                o.map=new Vector2(hips.x,-hips.z);
                if(coop16ServerOn&&o.rag.rising)Rag10Rising(o.rag,dt);
                if(!o.rag.rising&&o.down>5)Rag10Rise(o.rag);
                else if(o.rag.rising&&Rag10Risen(o.rag)){o.heading=o.rag.yaw*Mathf.Deg2Rad;Rag10End(o.rag);o.rag=null;o.impact80=0;o.hits=0;street13Look_=0;}
                return;
            }
            if(o.hit132!=null&&o.hit132.Balancing){o.arrest=0;Street13Stand(o,0,dt);return;}
            if(Wreck31Escape(o,dt)){o.door127Side=0;return;}
            if(o.door127Side!=0){
                if(o.clock<Door127Duration){Street13Stand(o,0,dt);return;}
                o.door127Side=0;
            }
            var to=player-o.map;
            float d=to.magnitude,moved=0;
            if(o.back94<=0&&!Feet13&&!Passenger86&&d<2.4f&&Mathf.Abs(Pace13)>4){
                PatrolImpact76(Coop29Quarry,true);
                int code80=o.impact80=Code80(Mathf.Abs(Pace13),Valley.PlayerForward*Pace13,o.rig.body.right);
                if(Guns27HarmOfficer(o,Guns27CarHarm(Pace13),true,Valley.PlayerForward*Pace13)){
                    Hit80(o.rag,o.cop,code80,true);return;
                }
                Street13Crime(Street13HeatOfficer,2);
                TalkDeed22(TalkWord22.ranover);
                Street13Floor(o,Valley.PlayerForward*Pace13);
                Hit80(o.rag,o.cop,code80,true);
                return;
            }
            o.guns27Drawn=false;
            if(Cine132Safe||coop16On&&Coop29Safe(Coop29Quarry)){o.arrest=0;return;}
            if(Walk94(o,dt))return;
            if(OfficerFight81(o,dt)||Heat21Walk(o,dt))return;
            // An officer sent from a blocked road may start outside the usual recall radius.
            if(street13Seen&&(d<=Street13OfficerFar||!PoliceFoot86))o.approach117=false;
            if(!o.approach117&&(d>Street13OfficerFar||!PoliceFoot86&&d>20)){Street13Dismiss(o);return;}
            bool still65=Quiet65,quiet=still65&&street13Seen;
            bool clear=street13Seen&&Coop29PoliceLine(2,System.Array.IndexOf(street13Officers,o),o.map);
            if(!quiet){
                o.best65=o.stalled65=0;
                if(street13Seen)o.detour65=0;
                if((PoliceFoot86||street13Stars>=4)&&!still65&&clear&&Guns27Officer(o,dt,to,d))return;
                if(!clear)o.guns27Warned=false;
                if(!PoliceFoot86&&street13Seen){
                    // Keep clear of the car between attempts and when covering it.
                    o.heading=FolkTurn(o.heading,Heading(to),8*dt);
                    Street13Stand(o,0,dt,true);
                    return;
                }
            }else{
                // The firing stance holds every clear shot from 5 to 25 m.
                o.guns27Drawn=clear&&!o.carbine81&&Guns27Live&&heat21Give!=2&&Police30.Draw(street13Stars,Weapon86(d),Heat21Attacked);
                o.guns27Warned=false;
                if(o.best65==0||d<o.best65-.4f||o.arrest>0){
                    o.best65=d;o.stalled65=0;
                }else o.stalled65+=dt;
            }
            if(!street13Seen){
                // To where they were last seen, and back to the car from there.
                to=street13LastSeen-o.map;d=to.magnitude;
                // A returning officer can get up between sight checks.
                if(d<2&&street13Searching&&((player-o.map).sqrMagnitude>=Police30.Near*Police30.Near||
                    !Coop29PoliceLine(2,System.Array.IndexOf(street13Officers,o),o.map))){Street13Dismiss(o);return;}
            }
            if(d>.01f)o.heading=FolkTurn(o.heading,Heading(to),8*dt);
            if(d>1.1f){
                float step=Mathf.Min(d-1.05f,Police30.Run[street13Stars]*(Police30Wood(o.map)?.92f:1)*dt);
                var dir=to/d;
                var next=quiet||!street13Seen?Approach65(o,dir,step,dt):o.map+dir*step;
                if(!quiet&&street13Seen)for(int k=1;k<4&&(town.InBuilding(next)||Neighborhood.AtFootbridge(o.map)&&Swim21Holds(next));k++)
                    next=o.map+Direction(Heading(dir)+(k==1?1.1f:k==2?-1.1f:1.9f))*step;
                if(OpenStep65(next,o)){moved=(next-o.map).magnitude;o.map=next;}
            }
            Street13Stand(o,moved,dt,street13Seen&&PoliceFoot86&&d<1.1f+Police30.Run[street13Stars]*.2f);
            if(!Bitten81(Coop29Quarry)&&PoliceFoot86&&!Swim21Refuge&&clear&&(player-o.map).sqrMagnitude<=Street13ArrestReach*Street13ArrestReach){
                o.arrest+=dt;
                if(!still65&&street13Stars>=3&&o.cool<=0&&!Move10Limp){o.cool=1.5f;FootTackle76(o);Street13Blow32(Street13OfficerPunch,Heading(player-o.map));}
                if(o.arrest>=Street13ArrestTime)Street13Begin(2);
            }else o.arrest=0;
        }

        // The lens pods follow a shallow V. The nominal flash points sit above their bases.
        readonly Mesh[] wheels32Bar=new Mesh[2];
        readonly Light[] wheels32Spill=new Light[2];
        Material wheels32RedEdge,wheels32BlueEdge;
        bool wheels32BarChecked;

        void Wheels32BarStart(){
            if(wheels32BarChecked||Valley.Headless||town==null)return;
            wheels32BarChecked=true;
            var shell=town.Street13Shell(Street13PoliceType);
            if(!shell||!shell.isReadable){
                Debug.LogError("Missing readable Cars18 police shell");
                return;
            }
            var points=shell.vertices;
            var normals=shell.normals;
            var ids=shell.triangles;
            var lamps=Cars18.Body(Street13PoliceType).flash;
            if(normals.Length!=points.Length||lamps==null){
                Debug.LogError("Police shell is missing normals or flash points");
                return;
            }
            for(int side=0;side<2;side++){
                var vertices=new List<Vector3>();
                var edge=new List<int>();
                var core=new List<int>();
                for(int i=0;i<ids.Length;i+=3){
                    var a=points[ids[i]];
                    var b=points[ids[i+1]];
                    var c=points[ids[i+2]];
                    var center=(a+b+c)/3;
                    // The colored covers start at the shoulder above the chrome bases.
                    if(Mathf.Min(a.y,Mathf.Min(b.y,c.y))<1.422f||Mathf.Abs(center.x)<.155f)continue;
                    bool inside=false;
                    foreach(var lamp in lamps){
                        if(lamp.kind!=(side==0?"red":"blue"))continue;
                        if((center-Cars18.V(lamp.at)).sqrMagnitude<.0225f){inside=true;break;}
                    }
                    if(!inside)continue;
                    var indices=center.y<1.465f&&center.y>1.428f?core:edge;
                    for(int k=0;k<3;k++){
                        int j=ids[i+k];
                        indices.Add(vertices.Count);
                        vertices.Add(points[j]+normals[j]*.002f);
                    }
                }
                if(edge.Count==0||core.Count==0){
                    Debug.LogError("Police light bar has no matching lens faces");
                    return;
                }
                var mesh=new Mesh{name="Police lens "+side,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                mesh.SetVertices(vertices);
                mesh.subMeshCount=2;
                mesh.SetTriangles(edge,0);
                mesh.SetTriangles(core,1);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                wheels32Bar[side]=mesh;
            }
            wheels32RedEdge=Street13Glow(new Color(1,.014f,.009f),780);
            wheels32BlueEdge=Street13Glow(new Color(.012f,.07f,1),940);
            for(int i=0;i<2;i++){
                var go=new GameObject("Police roof spill");
                go.transform.SetParent(street13Root,false);
                var light=wheels32Spill[i]=go.AddComponent<Light>();
                light.type=LightType.Point;
                light.range=9;
                light.shadows=LightShadows.None;
                light.enabled=false;
            }
        }

        void Wheels32BarDispose(){
            for(int i=0;i<2;i++){
                if(wheels32Bar[i])Destroy(wheels32Bar[i]);
                wheels32Bar[i]=null;
                wheels32Spill[i]=null; // destroyed with street13Root
            }
            if(wheels32RedEdge)Destroy(wheels32RedEdge);
            if(wheels32BlueEdge)Destroy(wheels32BlueEdge);
            wheels32BarChecked=false;
        }

        void Street13PoliceLate(float dt){
            if(!wheels32BarChecked)Wheels32BarStart();
            float duck83=PatrolDuck76(dt);
            bool flash=Mathf.Repeat(Valley.Time*3.2f,1)<.5f;
            int side=flash?0:1;
            Vector3 eye=lens.transform.position,first=default,second=default;
            float d0=float.PositiveInfinity,d1=float.PositiveInfinity;
            for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                if(c==null||!c.on||Wreck31Dead(Wreck31Police(i))||Collide16Wrecked(i))continue;
                if(street13Outcome==0&&(street13Stars>0||coop16On)&&(c.map-player).sqrMagnitude<62500){
                    bool junction83=c.route!=null&&(uint)c.next<c.route.Count&&(c.route[c.next]-c.map).sqrMagnitude<225;
                    townAudio?.Director23?.SignalAt83(i,c.map.x,c.map.y,3,junction83,duck83);
                }
                if(street13Stars==0&&!coop16On||!Valley.Visible(c.at+Vector3.up,3.5f))continue;
                var mesh=wheels32Bar[side];
                var edge=flash?wheels32RedEdge:wheels32BlueEdge;
                var core=flash?street13Red:street13Blue;
                if(!mesh||!edge||!core)continue;
                var pose=c.motion.Body(Matrix4x4.TRS(c.at,c.turn,Vector3.one));
                var tint=flash?new Color(1,.025f,.012f):new Color(.015f,.085f,1);
                LitGlow.Set(core,tint*Mathf.Lerp(2650,4300,Valley.Night));
                if(!street13Worn)street13Worn=Shown18.New("Police things",transform);
                street13Worn.Put(mesh,edge,pose,shadows:ShadowCastingMode.Off);
                street13Worn.Put(mesh,core,pose,1);
                var pos=pose.MultiplyPoint3x4(mesh.bounds.center+Vector3.up*.24f);
                float d=(pos-eye).sqrMagnitude;
                if(d<d0){d1=d0;second=first;d0=d;first=pos;}
                else if(d<d1){d1=d;second=pos;}
            }
            for(int i=0;i<2;i++){
                var spill=wheels32Spill[i];
                if(!spill)continue;
                spill.enabled=Valley.Night>.01f&&!float.IsInfinity(i==0?d0:d1);
                if(!spill.enabled)continue;
                spill.transform.position=i==0?first:second;
                spill.color=flash?new Color(1,.025f,.01f):new Color(.025f,.09f,1);
                spill.intensity=1.35f*Valley.Night;
            }
        }
    }
}
