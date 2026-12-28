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
            public bool on,sent,wood;
            public Vector2 map,forward,goal;
            public float speed,travel,repath,stuck,rammed;
            public List<Vector2> route;
            public int next;
            public GameObject go;public Rigidbody body;
            public Vector3 at;public Quaternion turn;
            public Motion18 motion;
        }
        sealed partial class Street13Officer {
            public bool on;
            public CastRig rig;public Rag10Body rag;
            public Vector2 map;
            public float heading,phase,clock,arrest,cool,down;
            public int cop,hits;
        }
        readonly Street13Cop[] street13Cops=new Street13Cop[Street13CopCount];
        readonly Street13Officer[] street13Officers=new Street13Officer[Street13OfficerCount];
        Transform street13Root;
        Material street13Red,street13Blue;
        AudioSource street13Siren;AudioClip street13Wail;
        bool street13Seen,street13Searching,street13Changed;
        float street13Hidden,street13Look_,street13Spawn,street13Alert;
        Vector2 street13LastSeen,police30Going;
        float police30Earned,police30Unseen,police30Glimpse;
        int police30For,police30Key;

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
            Street13SirenStart();
        }
        static Material Street13Glow(Color color,float nits){
            var m=Valley.NewMaterial("LitEmissive");
            if(m!=null){m.SetColor("_BaseColor",color*.3f);LitGlow.Set(m,color*nits);}
            return m;
        }
        // Two tones rising and falling, two seconds that join end to end.
        void Street13SirenStart(){
            const int rate=22050;
            var samples=new float[rate*2];
            double phase=0;
            for(int i=0;i<samples.Length;i++){
                double t=(double)i/rate;
                phase+=(770+150*System.Math.Sin(t*System.Math.PI*2))/rate;
                samples[i]=(float)(System.Math.Sin(phase*System.Math.PI*2)*.7+System.Math.Sin(phase*System.Math.PI*6)*.15)*.5f;
            }
            street13Wail=AudioClip.Create("Street13 siren",samples.Length,1,rate,false);
            street13Wail.SetData(samples,0);
            var go=new GameObject("Street13 siren");go.transform.SetParent(street13Root,false);
            street13Siren=go.AddComponent<AudioSource>();
            street13Siren.clip=street13Wail;street13Siren.loop=true;street13Siren.playOnAwake=false;street13Siren.spatialBlend=0;street13Siren.volume=0;
        }
        void Street13PoliceClear(){
            for(int i=0;i<street13Officers.Length;i++)if(street13Officers[i]!=null)Street13Dismiss(street13Officers[i]);
            for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                if(c==null)continue;
                c.on=c.sent=false;c.route=null;
                if(c.go!=null)c.go.SetActive(false);
            }
            if(street13Siren!=null)street13Siren.Stop();
            street13Seen=false;street13Spawn=0;Police30Fresh();
        }
        // Nobody has had a look yet.
        void Police30Fresh(){
            street13Alert=Police30.Dispatch;street13Hidden=police30Earned=police30Unseen=police30Glimpse=0;police30Going=default;street13Searching=false;
        }
        void Street13PoliceDispose(){
            Street13PoliceClear();
            if(street13Root)Destroy(street13Root.gameObject);
            if(street13Worn)Destroy(street13Worn.gameObject);
            Material[] mine={street13Red,street13Blue};
            foreach(var m in mine)if(m)Destroy(m);
            if(street13Wail)Destroy(street13Wail);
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
            foreach(var o in street13Officers)if(o!=null&&o.on&&!o.guns27Dead&&o.rag==null&&(o.map-at).sqrMagnitude<r)return true;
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
            return Street13Line(from,to);
        }
        // No lamps on foot. How a friend's car is lit is not known here: it counts as lit, for him as well.
        float Police30Range=>Police30.Range(Valley.Night,!Feet13&&(coop16On||lampHeadOn));
        // The officer has got out: nobody looks out of the car.
        bool Police30Empty(int car){
            if(street13Cops[car].sent)return true;
            foreach(var o in street13Officers)if(o!=null&&o.on&&!o.guns27Dead&&o.cop==car)return true;
            return false;
        }
        // Whether any officer has a clear view of the player now, and from close by.
        bool Police30Watched(out bool near){
            float range=Police30Range;
            bool seen=near=false;
            for(int i=0;i<street13Cops.Length&&!near;i++){
                var c=street13Cops[i];
                if(c==null||!c.on||Collide16Wrecked(i)||Police30Empty(i))continue;
                Police30Eye(c.map,c.forward,range,ref seen,ref near);
            }
            for(int i=0;i<street13Officers.Length&&!near;i++){
                var o=street13Officers[i];
                if(o==null||!o.on||o.guns27Dead||o.rag!=null)continue;
                Police30Eye(o.map,Direction(o.heading),range,ref seen,ref near);
            }
            return seen;
        }
        void Police30Eye(Vector2 eye,Vector2 forward,float range,ref bool seen,ref bool near){
            if(!Police30.Looks(eye,forward,player,range))return;
            bool close=(eye-player).sqrMagnitude<Police30.Near*Police30.Near;
            if(seen&&!close||!Police30Line(eye,player))return;
            seen=true;near=close;
        }

        void Street13PoliceTick(float dt){
            if(coop16On&&coop16Client)Police30Mirror(dt);
            if(coop16On&&Coop16Police(dt))return;
            if(rooms19Room!=null&&coop16PoliceFor<0){if(coop16On)Street13PoliceClear();return;}     // the police wait while the player is indoors (Rooms19); a guest's own chase goes on
            if(street13Stars==0){street13Alert=Police30.Dispatch;return;}
            Police30Quarry();
            int out_=0;
            for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                if(!c.on)continue;
                if(!Collide16Wrecked(i))out_++;       // a wreck is out of the chase
                if((c.map-player).sqrMagnitude>Police30.Leave*Police30.Leave&&!Valley.Visible(c.at,3)){c.on=c.sent=false;c.go.SetActive(false);}
            }
            street13Spawn-=dt;
            if(street13Spawn<=0&&out_<Police30.Cars[street13Stars]){street13Spawn=Street13SpawnCop()?Police30.Every[street13Stars]:.25f;}
            Street13Evasion(dt);
            if(street13Stars==0)return;
            bool moved=false,planned=false;
            for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                if(!c.on)continue;
                Street13Drive(c,i,dt,ref planned);
                moved|=c.go.activeSelf;
            }
            Street13PoliceSubmit();
            if(moved)Physics.SyncTransforms();
            for(int i=0;i<street13Officers.Length;i++)if(street13Officers[i].on)Street13Walk(street13Officers[i],dt);
        }
        // The fleet draws the car; its flashing lights come on in PlayLate.
        void Street13PoliceSubmit(){
            var axles=town.Axles18(Street13PoliceType);
            foreach(var c in street13Cops)if(c.on){
                var pose=Matrix4x4.TRS(c.at,c.turn,Vector3.one);
                c.motion.Step(in pose,axles.z-axles.w,Valley.Dt);Neighborhood.Motion18Give(in pose,in c.motion);
                town.passing.Add(new Neighborhood.PassingCar{type=Street13PoliceType,paint=0,travel=c.travel,pose=pose});
            }
        }
        // One force, one quarry (Coop16Police): somebody else now is a new chase. A friend who changes car unseen counts too.
        void Police30Quarry(){
            int who=Mathf.Max(0,coop16PoliceFor),key=0;
            if(who>0){var g=coop16Guests[who];key=(g.flags&F16Walking)!=0?police30Key:1+(g.flags&(F16Other|F16Triumph|F16Coupe))*4096+g.type*16+g.paint;}
            if(who!=police30For){
                police30For=who;police30Key=key;
                street13Seen=street13Searching=street13Changed=false;street13LastSeen=player;
                Police30Fresh();
            }else if(key!=police30Key){
                if(police30Key!=0&&!street13Seen)street13Changed=true;
                police30Key=key;
            }
        }
        // The clock of Police30.cs on the state of the game.
        Police30.Turn Police30Step(float step){
            // Everybody else may only start it again (a new crime) or run it out, not hold it.
            if(street13Hidden<=0)police30Earned=police30Unseen=0;
            else police30Earned=Mathf.Max(police30Earned,street13Hidden);
            bool view=Heat21Seen(Police30Watched(out bool near)),arrived=false;
            if(street13Alert>0)for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                arrived|=c.on&&(c.map-street13LastSeen).sqrMagnitude<Police30.Arrive*Police30.Arrive;
            }
            var chase=new Police30.Chase{Earned=police30Earned,Unseen=police30Unseen,Glimpse=police30Glimpse,
                Wait=Mathf.Max(0,street13Alert),Seen=street13Seen,Searching=street13Searching};
            var turn=chase.Step(step,street13Stars,view,near,Feet13,street13Changed,arrived);
            police30Earned=street13Hidden=chase.Earned;police30Unseen=chase.Unseen;police30Glimpse=chase.Glimpse;
            street13Alert=chase.Wait;street13Seen=chase.Seen;street13Searching=chase.Searching;
            if(view){
                street13LastSeen=player;
                police30Going=!Feet13&&Mathf.Abs(Pace13)>3?Direction(heading)*Mathf.Sign(Pace13):default;
            }
            return turn;
        }
        const float Police30Every=.125f;
        void Street13Evasion(float dt){
            if((street13Look_-=dt)>0)return;
            street13Look_=Police30Every;
            var turn=Police30Step(Police30Every);
            if(turn==Police30.Turn.Sighted)Heat21Met();
            if(turn!=Police30.Turn.Free)return;
            // All of them together.
            street13Stars=0;street13Heat=0;street13Hidden=0;street13Searching=street13Changed=false;
            Street13PoliceClear();Tell("They lost you",3);Heat21Lost();
        }
        // A guest: the host moves the police and keeps the stars. Whether they see him, for the blinking and the radar.
        void Police30Mirror(float dt){
            if(street13Stars==0){street13Searching=street13Seen=false;street13LastSeen=player;Police30Fresh();return;}
            if((street13Look_-=dt)>0)return;
            street13Look_=Police30Every;
            Police30Step(Police30Every);
        }
        // Anywhere on a road, not only at its corners: a long rural road has no node for hundreds of metres.
        // Police need no streamed cell (roads and heights are always loaded), so residency is not asked.
        int street13Dry,street13FarOff,street13Indoors,street13InView,street13Crowded;
        float street13LogAt;
        bool Street13SpawnCop(){
            Street13Cop free=null;
            foreach(var c in street13Cops)if(!c.on){free=c;break;}
            if(free==null){Street13SpawnNote("no free car");return false;}
            // By road and out of sight: about the player while he is in view, else about the place last seen or reported
            // and never ahead of somebody they lost (Police30.Joins). After three seconds without such a place, one
            // in plain view if it is far enough to pass.
            bool patrol=street13Stars==0,looked=street13Alert<=0,wide=street13Dry>=12,about=!patrol&&(street13Seen||!looked);
            var centre=street13Seen&&!patrol?player:street13LastSeen;
            float least=about?120:0,most=patrol?Heat21CircleRadius:about?250:Police30.Area[street13Stars];
            var going=!Feet13?Mathf.Abs(Pace13)>2?Direction(heading)*Mathf.Sign(Pace13):default:
                (player-street13LastSeen).sqrMagnitude>25?(player-street13LastSeen).normalized:default;
            int ways=0;
            for(int attempt=0;attempt<6;attempt++){
                int serial=++street13Serial;
                var p=centre+Direction(Valley.Hash01(serial,613)*Mathf.PI*2)*Mathf.Lerp(least,most,Valley.Hash01(serial,617));
                var q=data.Pin(p,"Street13").position;
                float d=(q-player).magnitude;
                if(patrol?d<80||d>Police30.Leave-30:!Police30.Joins(q,player,going,street13LastSeen,street13Seen,looked,street13Stars)){street13FarOff++;continue;}
                if(town.InBuilding(q)){street13Indoors++;continue;}
                if((!wide||d<180)&&Valley.Visible(data.World(q,1),3)&&Street13Line(player,q)){street13InView++;continue;}
                bool taken=false;
                foreach(var c in street13Cops)if(c.on&&(c.map-q).sqrMagnitude<100)taken=true;
                // Nor on top of anything that drives here.
                foreach(var c in traffic)if((c.lane-q).sqrMagnitude<12*12){taken=true;break;}
                if(taken){street13Crowded++;continue;}
                free.map=q;free.goal=street13LastSeen;
                Street13Plan(free);
                // The first ones have to be there soon, or whoever just stands there is never found.
                if(!looked&&!patrol&&free.route!=null&&WorldData.Length(free.route,q)>Police30.FirstRoad){
                    street13FarOff++;
                    if(++ways==2)break;
                    continue;
                }
                street13Dry=0;
                free.on=true;free.sent=free.wood=false;free.speed=.6f*Police30.Pace[street13Stars];free.travel=free.stuck=free.rammed=0;
                Collide16Drop(System.Array.IndexOf(street13Cops,free));
                free.forward=(player-q).normalized;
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
            c.route=c==rage27Pilot?data.Route(c.map,data.Pin(c.goal,"Street13",rage27Route.pin),null,rage27Route):
                data.Route(c.map,data.Pin(c.goal,"Street13"));
            c.next=0;
        }
        void Street13Place(Street13Cop c){
            float facing=Heading(c.forward);
            c.at=data.spans.Position(c.map,null,.012f);
            c.turn=data.spans.Rotation(c.map,facing,null);
            bool close=(c.map-player).sqrMagnitude<45*45;
            c.go.transform.SetPositionAndRotation(c.at,c.turn);
            if(c.go.activeSelf!=close)c.go.SetActive(close);
            if(close){c.body.position=c.at;c.body.rotation=c.turn;}
        }
        void Street13Drive(Street13Cop c,int index,float dt,ref bool planned,Neighbor pursuer=null){
            bool civilian=pursuer!=null;
            c.rammed-=dt;
            // Knocked loose: the body has it until it is back on its wheels (Collide16.cs).
            if(!civilian&&Collide16Down(index))return;
            float d=((civilian?Rage27Target:player)-c.map).magnitude;
            if(civilian)c.goal=rage27SeenAt;
            else if(street13Searching){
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
            if(c.repath<=0&&!planned){planned=true;Street13Plan(c);}
            while(c.route!=null&&c.next<c.route.Count&&(c.route[c.next]-c.map).sqrMagnitude<5*5)c.next++;
            bool ended=c.route==null||c.next>=c.route.Count,small=false;
            if(!civilian){
                bool known=RoadNear(c.map,out var road);
                small=known&&road.type<2;c.wood=known&&road.distance>6&&Police30Wood(c.map);
            }
            bool direct=civilian?rage27Sight&&d<Rage27Open:street13Seen&&d<(ended?60:28)&&Street13Line(c.map,player);
            bool ram=!civilian&&direct&&!Feet13&&street13Stars>=Police30.RamFrom;
            var target=direct?(civilian?Rage27Target:player):c.route!=null&&c.next<c.route.Count?c.route[c.next]:c.goal;
            var ahead=Direction(heading);
            if(ram&&d>7){
                // Each takes a side, so that together they close the way.
                var side=new Vector2(-ahead.y,ahead.x);
                target+=(index%4==0?-ahead*4:index%4==1?ahead*8:index%4==2?side*4:-side*4)+ahead*Mathf.Clamp(Pace13*.6f,-4,12);
            }
            float want=small?Police30.Town[street13Stars]:Police30.Pace[street13Stars];
            if(street13Searching)want*=.6f;
            // Behind a car they keep its pace, beside somebody on foot they stop.
            else if(direct&&!ram)want=Mathf.Min(want,Mathf.Max(0,(d-(Feet13?11:9))*.9f)+(Feet13?0:Mathf.Abs(Pace13)*.9f));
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
            if(civilian)want=Rage27Speed(pursuer,d,direct,ref target);
            else if(c.sent)want=0;
            else if(Heist29Holds(c.map))want=0;
            else if(Collide16Live&&want>0)Collide16Steer(index,c.map,c.forward,c.speed,Collide16CopLength,Collide16CopWidth,false,20,ref want,ref target);
            var to=target-c.map;
            float facing=Heading(c.forward),turn=to.sqrMagnitude>.04f?Angle(facing,Heading(to)):0;
            if(Mathf.Abs(turn)>.8f)want=Mathf.Min(want,6);
            c.speed=Mathf.MoveTowards(c.speed,want,(want<c.speed?civilian?24:12:civilian?9:Police30.Gain(c.speed,street13Stars))*dt);
            if(c.speed>.3f){float rate=(civilian?Mathf.Lerp(3.6f,1.8f,c.speed/28):Police30.Swing(c.speed,street13Stars))*dt;facing+=Mathf.Clamp(turn,-rate,rate);}
            c.forward=Direction(facing);
            if(civilian){
                Rage27Advance(pursuer,dt);
                return;
            }
            // Not through each other.
            foreach(var o in street13Cops){
                if(Collide16Live||o==c||!o.on)continue;
                var rel=o.map-c.map;
                if(rel.sqrMagnitude<30&&Vector2.Dot(rel,c.forward)>0&&Mathf.Abs(rel.x*c.forward.y-rel.y*c.forward.x)<1.9f)
                    c.speed=Mathf.Min(c.speed,o.speed*.7f);
            }
            if(!Feet13){
                var box=chassis.GetComponent<BoxCollider>();
                float gap=BoxGap(c.map,c.forward,Street13CopLength,Street13CopWidth,player,ahead,box.size.z,box.size.x,out var normal);
                if(gap<.2f){
                    // Driving into them is a crime; their driving into us is not.
                    if(Vector2.Dot(ahead*Pace13,-normal)>6&&c.rammed<=0){c.rammed=3;Street13Crime(Street13HeatRam,1);}
                    if(gap<-.05f)c.speed=Mathf.Min(c.speed,1);
                }
            }else if(d<3.2f&&Vector2.Dot(player-c.map,c.forward)>0)c.speed=0;
            var next=c.map+c.forward*(c.speed*dt);
            if(c.speed>.1f&&(town.InBuilding(next+c.forward*2.4f)||Swim21Holds(next+c.forward*2.4f))){c.speed=0;next=c.map-c.forward*(2*dt);c.repath=Mathf.Min(c.repath,.3f);}
            if(Collide16Live&&!Collide16Move(index,c.map,ref next,c.forward,ref c.speed,Collide16CopLength,Collide16CopWidth))return;
            c.travel+=(next-c.map).magnitude;
            c.map=next;
            c.stuck=c.speed<.5f&&d>30&&!c.sent?c.stuck+dt:0;
            if(c.stuck>5&&!Valley.Visible(c.at,3)){c.on=false;c.go.SetActive(false);return;}
            Street13Place(c);
            // At the end of the road, or stopped by trees, they go on on foot.
            if(!c.sent&&Feet13&&street13Seen&&c.speed<(c.wood?6.5f:2)&&d<(c.wood||ended?Street13ExitFar:Street13ExitReach))Street13Deploy(c,index);
        }
        void Street13Deploy(Street13Cop c,int index){
            for(int slot=0;slot<street13Officers.Length;slot++){
                var o=street13Officers[(index+slot)%street13Officers.Length];
                if(o.on)continue;
                var side=new Vector2(-c.forward.y,c.forward.x);
                var at=c.map-side*1.7f;
                if(town.InBuilding(at))at=c.map+side*1.7f;
                o.on=true;o.cop=index;o.map=at;o.heading=Heading(player-at);o.phase=o.clock=o.arrest=o.cool=o.down=0;o.hits=0;
                o.rig.body.gameObject.SetActive(true);
                c.sent=true;
                Street13Stand(o,0);
                return;
            }
        }
        void Street13Dismiss(Street13Officer o){
            if(!o.on||o.guns27Dead&&!guns27Bury)return;      // a body stays (Guns27.cs)
            o.guns27Hurt=o.guns27Cool=0;o.guns27Dead=o.guns27Drawn=o.guns27Warned=false;
            if(memory22!=null)TalkForget22(FolkCapacity+System.Array.IndexOf(street13Officers,o));
            if(o.rag!=null){Rag10End(o.rag);o.rag=null;}
            o.on=false;
            if(o.rig!=null&&o.rig.body!=null)o.rig.body.gameObject.SetActive(false);
            var c=street13Cops[o.cop];
            if(c!=null)c.sent=false;
        }
        void Street13Stand(Street13Officer o,float moved){
            var rig=o.rig;
            rig.body.localScale=Vector3.one;
            rig.body.SetPositionAndRotation(data.spans.Position(o.map,null,town.WalkLift(o.map)+.009f),Quaternion.Euler(0,o.heading*Mathf.Rad2Deg,0));
            if(moved>0){o.phase=Mathf.Repeat(o.phase+moved/(rig.run.stride*rig.stature),1);rig.run.Apply(o.phase);}
            else rig.idle.Apply(o.clock/rig.idle.duration);
        }
        void Street13Walk(Street13Officer o,float dt){
            if(o.guns27Dead)return;
            o.clock+=dt;o.cool-=dt;
            if(o.rag!=null){
                o.down+=dt;o.arrest=0;
                if(!o.rag.used){o.rag=null;return;}
                var hips=o.rag.rising?o.rag.doll.hips.position:o.rag.doll.now[0];
                o.map=new Vector2(hips.x,-hips.z);
                if(!o.rag.rising&&o.down>5)Rag10Rise(o.rag);
                else if(o.rag.rising&&Rag10Risen(o.rag)){o.heading=o.rag.yaw*Mathf.Deg2Rad;Rag10End(o.rag);o.rag=null;o.hits=0;}
                return;
            }
            var to=player-o.map;
            float d=to.magnitude,moved=0;
            if(!Feet13&&d<2.4f&&Mathf.Abs(Pace13)>4){
                if(Guns27HarmOfficer(o,Guns27CarHarm(Pace13),true,Valley.PlayerForward*Pace13))return;
                Street13Floor(o,Valley.PlayerForward*Pace13);
                TalkDeed22(TalkWord22.ranover);
                Street13Crime(Street13HeatOfficer,2);
                return;
            }
            if(Heat21Walk(o,dt))return;
            if(d>Street13OfficerFar||!Feet13&&d>20){Street13Dismiss(o);return;}
            if(Guns27Officer(o,dt,to,d))return;
            if(!street13Seen){
                // To where they were last seen, and back to the car from there.
                to=street13LastSeen-o.map;d=to.magnitude;
                if(d<2&&street13Searching){Street13Dismiss(o);return;}
            }
            if(d>.01f)o.heading=FolkTurn(o.heading,Heading(to),8*dt);
            if(d>1.1f){
                float step=Mathf.Min(d-1.05f,Police30.Run[street13Stars]*(Police30Wood(o.map)?.92f:1)*dt);
                var dir=to/d;
                var next=o.map+dir*step;
                // Round a corner of whatever is in the way.
                for(int k=1;k<4&&(town.InBuilding(next)||Neighborhood.AtFootbridge(o.map)&&Swim21Holds(next));k++)next=o.map+Direction(Heading(dir)+(k==1?1.1f:k==2?-1.1f:1.9f))*step;
                if(!town.InBuilding(next)&&!Swim21Holds(next)){moved=(next-o.map).magnitude;o.map=next;}
            }
            Street13Stand(o,moved);
            if(Feet13&&!Swim21Refuge&&(player-o.map).sqrMagnitude<=Street13ArrestReach*Street13ArrestReach){
                o.arrest+=dt;
                if(street13Stars>=3&&o.cool<=0&&!Move10Limp){o.cool=1.5f;Street13Hurt(Street13OfficerPunch);}
                if(o.arrest>=Street13ArrestTime)Street13Begin(2);
            }else o.arrest=0;
        }
        bool Street13PunchOfficer(Vector2 dir,bool finisher){
            float reach=Street13PunchReach+(street13Bat?.4f:0);
            foreach(var o in street13Officers){
                if(o==null||!o.on||o.rag!=null)continue;
                var rel=o.map-player;
                if(rel.sqrMagnitude>reach*reach||Vector2.Dot(rel.normalized,dir)<.2f)continue;
                o.hits++;o.arrest=0;
                TalkDeed22(TalkWord22.punched);
                Street13Thump(o.map);
                if(Guns27HarmOfficer(o,street13Bat?Guns27Bat:street13Combo==3?Guns27ThirdFist:Guns27Fist,true,new Vector3(dir.x,0,-dir.y)*3))return true;
                if(finisher||o.hits>=3)Street13Floor(o,new Vector3(dir.x,0,-dir.y)*3);
                Street13Crime(Street13HeatOfficer,2);
                return true;
            }
            return false;
        }
        void Street13Floor(Street13Officer o,Vector3 push){
            if(!Rag10On)return;
            int female=o.rig.person.female?1:0;
            o.rag=Rag10Start(o.rig,female,push+Vector3.up,default,default);
            o.down=0;
        }

        void Street13PoliceLate(float dt){
            float nearest=1e9f;
            bool flash=Mathf.Repeat(Valley.Time*3.2f,1)<.5f;
            foreach(var c in street13Cops){
                if(c==null||!c.on)continue;
                if(!Collide16Wrecked(System.Array.IndexOf(street13Cops,c)))nearest=Mathf.Min(nearest,(c.map-player).magnitude);
                if(street13Stars==0&&!coop16On||!Valley.Visible(c.at+Vector3.up,3.5f))continue;
                var pose=c.motion.Body(Matrix4x4.TRS(c.at,c.turn,Vector3.one));
                // Over the lenses of the model's own light bar: one side, then the other.
                foreach(var lens in Cars18.Body(Street13PoliceType).flash){
                    bool red=lens.kind=="red";
                    if(lens.kind!="white"&&red==flash)Street13Put(street13BoxMesh,red?street13Red:street13Blue,
                        pose*Matrix4x4.TRS(Cars18.V(lens.at),Quaternion.identity,new Vector3(.20f,.07f,.265f)));
                }
            }
            if(street13Siren==null)return;
            float loud=Valley.Muted||nearest>250||street13Outcome!=0||street13Stars==0&&!coop16On?0:.32f/(1+nearest/35);
            street13Siren.volume=loud*MixBus.AmbienceVolume;
            if(loud>0&&!street13Siren.isPlaying)street13Siren.Play();
            else if(loud<=0&&street13Siren.isPlaying)street13Siren.Stop();
        }
        void Street13Put(Mesh mesh,Material material,Matrix4x4 pose){
            if(mesh==null||material==null)return;
            if(!street13Worn)street13Worn=Shown18.New("Police things",transform);
            street13Worn.Put(mesh,material,pose);
        }
    }
}
