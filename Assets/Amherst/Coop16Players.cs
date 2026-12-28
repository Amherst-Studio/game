using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Amherst.Net16;
using static Amherst.WorldData;
using Object=UnityEngine.Object;

// The other players: what is sent about oneself, the bodies, cars and names drawn for the
// others, their marks on the maps, and riding along.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Rage27Occupied=2048;
        const int F16Walking=1,F16Triumph=2,F16Other=4,F16Horn=8,F16Braking=16,F16Coupe=32,F16Down=64,F16Riding=128,F16Parked=256,F16Indoors=512,F16Knife=1024,F16Slash=4096,F16Smoke=8192,F16SmokeFront=16384;
        static readonly Color[] coop16Colors={new Color(.93f,.33f,.28f),new Color(.3f,.6f,.95f),new Color(.38f,.82f,.42f),new Color(.93f,.76f,.22f),new Color(.75f,.48f,.93f)};

        // Where something was, a moment ago and now, on the sender's clock.
        sealed class Coop16Track {
            const int Keep=10;
            readonly double[] when=new double[Keep];readonly Vector3[] at=new Vector3[Keep];readonly float[] turn=new float[Keep];
            int count,head;double offset;public double Shown;
            public void Clear(){count=head=0;}
            public void Add(int stamp,double now,Vector3 p,float yaw){
                double t=stamp*.001;
                if(count>0&&t<=when[head]){if(when[head]-t<5)return;Clear();}     // older than what we have
                double sample=now-t;
                if(count==0||Math.Abs(sample-offset)>.5)offset=sample;else offset+=(sample-offset)*.08;
                head=count==0?0:(head+1)%Keep;when[head]=t;at[head]=p;turn[head]=yaw;if(count<Keep)count++;
            }
            // What was heard of a moment on the sender's clock (for the probe).
            public bool At(double t,out Vector3 p){
                p=default;
                for(int k=0;k<count-1;k++){
                    int b=(head-k+Keep)%Keep,a=(b-1+Keep)%Keep;
                    if(t<=when[b]&&t>=when[a]){p=Vector3.Lerp(at[a],at[b],(float)((t-when[a])/Math.Max(.001,when[b]-when[a])));return true;}
                }
                return false;
            }
            // About 100 ms behind what was last heard.
            public bool Sample(double now,out Vector3 p,out float yaw){
                p=default;yaw=0;if(count==0)return false;
                double t=now-offset-.1;
                int newer=head;
                if(t>=when[head]){Shown=when[head];p=at[head];yaw=turn[head];return true;}
                for(int k=1;k<count;k++){
                    int older=(head-k+Keep)%Keep;
                    if(when[older]<=t){
                        float f=(float)((t-when[older])/Math.Max(.001,when[newer]-when[older]));
                        Shown=t;
                        // a jump of this size is a teleport, not a movement
                        if((at[newer]-at[older]).sqrMagnitude>30*30){p=at[newer];yaw=turn[newer];return true;}
                        p=Vector3.LerpUnclamped(at[older],at[newer],f);
                        yaw=turn[older]+Mathf.DeltaAngle(turn[older]*Mathf.Rad2Deg,turn[newer]*Mathf.Rad2Deg)*Mathf.Deg2Rad*f;
                        return true;
                    }
                    newer=older;
                }
                Shown=when[newer];p=at[newer];yaw=turn[newer];return true;
            }
        }
        sealed class Coop16Guest {
            public bool here,heard;
            public string name="";
            public int flags,person,finish,type,paint,loan=-1,seat=-1,race,gate,stars,raceDone;
            public float lift;public int spray,shellSpray;public Motion18 motion;      // shop: ride height, respray
            public Vector2 map,parkedMap;public float heading,parkedHeading,pitch,roll,speed,steer,pace,run,stride,lean,hit,ping;
            public double last;public int stamp,gen=-1;
            public double passedAt;public float moves,news;    // host: how much of theirs may still be passed on
            public readonly Coop16Track track=new Coop16Track();
            public Vector3 at;public float yaw;          // what is drawn
            public Switch30Departure Switch30Leaving;
            public CastRig rig;public int rigPerson=-1;
            public Bike29Model Bike29Cycle;
            public float Bike29Spin;
            public int Bike29PoseFailures;
            public bool Bike29Rang;
            public Transform shell,bike;public bool shellCoupe;public int shellFinish=-1;public Material coat;
            public Transform[] hubs;public Vector3[] hubHome;public float travel,idle,seatClock,hornClock,slashClock;
            public GUIContent label;
        }
        readonly Coop16Guest[] coop16Guests=new Coop16Guest[Net16Session.MaxPeers];
        Transform coop16Root;
        readonly Dictionary<Vector2Int,Vector2> coop16MapCars=new Dictionary<Vector2Int,Vector2>(64);
        int coop16Seat=-1;float coop16RosterClock;
        readonly byte[] coop16Gen=new byte[Net16Session.MaxPeers];    // host: who sits in a slot, counted per join
        // Sender's clocks are 31-bit milliseconds.
        static bool Coop16Newer(int stamp,int than)=>unchecked((stamp-than)<<1)>0;

        internal bool Coop16Riding=>coop16Seat>=0;

        readonly Street20Props coop16KnifeProps=new();
        void Coop16PlayersBegin(){
            coop16Root=new GameObject("Coop16").transform;
            for(int i=0;i<coop16Guests.Length;i++)coop16Guests[i]=new Coop16Guest();
            coop16Seat=-1;coop16RosterClock=0;coop16MapCars.Clear();
        }
        void Coop16PlayersEnd(){
            coop16KnifeProps.Dispose();
            Coop16GetOut(false);
            for(int i=0;i<coop16Guests.Length;i++)if(coop16Guests[i]!=null)Coop16Forget(i);
            town.passing.RemoveAll(c=>c.paint>=11004&&c.paint<12000);
            if(coop16Root)Destroy(coop16Root.gameObject);
            coop16Root=null;
        }
        void Coop16Forget(int id){
            var g=coop16Guests[id];if(g==null)return;
            if(coop16Seat==id)Coop16GetOut(false);
            if(g.rig!=null&&g.rig.body)Destroy(g.rig.body.gameObject);
            g.Switch30Leaving?.Dispose();
            if(g.shell)Destroy(g.shell.gameObject);
            if(g.bike)Destroy(g.bike.gameObject);
            if(g.Bike29Cycle?.Bike29Root)Destroy(g.Bike29Cycle.Bike29Root.gameObject);
            if(g.coat)Destroy(g.coat);
            coop16Guests[id]=new Coop16Guest();
        }

        // ------------------------------------------------------------ sending
        float coop16MyStride;
        void Coop16SendPlayers(){
            if(Coop16Me<0)return;
            var w=Coop16Begin16(C16Player);
            w.Byte(Coop16Me);w.I32(Coop16Stamp);
            bool triumph=TriumphRiding||Bike29Riding,riding=Coop16Riding,foot=walking&&!triumph;
            int flags=(foot?F16Walking:0)|(triumph?F16Triumph:0)|(touring?F16Coupe:0)|(riding||aboard14?F16Riding:0);
            var map=player;
            Vector3 at=foot?walker.position:car.position;
            float yaw=foot?bodyAngle:heading,pitchNow=0,rollNow=0;
            if(!foot){
                var e=car.eulerAngles;yaw=e.y*Mathf.Deg2Rad;pitchNow=Mathf.DeltaAngle(0,e.x);rollNow=Mathf.DeltaAngle(0,e.z);
            }
            int type=0,paint=0;
            if(Bike29Riding){
                type=Bike29Type;at=Bike29Body.position;yaw=Bike29Bearing;
                pitchNow=-Bike29Core.Pitch*Mathf.Rad2Deg;rollNow=-Bike29Core.Lean*Mathf.Rad2Deg;
                if(Bike29Core.Braking>0||Bike29RearBrake)flags|=F16Braking;
                if(Bike29Bell>.25f)flags|=F16Horn;
            }else if(triumph&&triumphModel){at=triumphModel.position;var e=triumphModel.eulerAngles;yaw=e.y*Mathf.Deg2Rad;pitchNow=Mathf.DeltaAngle(0,e.x);rollNow=Mathf.DeltaAngle(0,e.z);}
            if(!walking&&!triumph){
                if(street13Other){flags|=F16Other;type=street13Type;paint=street13Paint;}
                else if(missions13LoanActor>=0){flags|=F16Other;type=missions13LoanShape;paint=3;}
                if(braking)flags|=F16Braking;
                if(Burnout20Smoking)flags|=Burnout20SmokingFront?F16Smoke|F16SmokeFront:F16Smoke;
                if(Held(Key.E))flags|=F16Horn;
            }
            if(Move10Limp||street13Outcome!=0)flags|=F16Down;
            if(Events16MissionBusy||RaceBusy23||Side15Host.Events16SideBusy)flags|=Rage27Occupied;
            if(Knife20Drawn)flags|=F16Knife;
            if(Knife20Slashing)flags|=F16Slash;
            if(rooms19Room!=null)flags|=F16Indoors;
            // The own car stands where it was left.
            bool left=walking&&!missions13Lent&&!riding;
            if(left)flags|=F16Parked;
            if(!Bike29Riding)type=Mathf.Clamp(type,0,Cars18.Loaded-1);
            paint=(paint%12+12)%12;     // what the reader allows
            w.U16(flags);w.Byte(traveler);w.Byte(enamel);w.Byte(type);w.Byte(paint);
            w.Byte((Bike29Riding?Bike29Loan:missions13LoanActor)+1);w.Byte(coop16Seat+1);
            w.Fixed32(at.x,200);w.Fixed32(at.y,200);w.Fixed32(at.z,200);
            w.Fixed32(map.x,200);w.Fixed32(map.y,200);
            w.Fixed16(Mathf.Repeat(yaw+Mathf.PI,Mathf.PI*2)-Mathf.PI,10000);
            w.Fixed16(pitchNow,100);w.Fixed16(rollNow,100);
            w.Fixed16(foot?pace*FootSpeed(runWeight>.5f):Bike29Riding?Bike29Core.U:triumph?TriumphSpeed:speed,200);
            w.Fixed16(Bike29Riding?Bike29Core.Steer*Mathf.Rad2Deg:steering,100);
            w.Byte((int)(Mathf.Clamp01(Bike29Riding?Bike29Core.Throttle:pace)*255));
            w.Byte((int)(Mathf.Clamp01(Bike29Riding?Bike29Effort:runWeight)*255));
            w.Byte((int)(Mathf.Repeat((Bike29Riding?Bike29Core.Crank:stride)/(Mathf.PI*2),1)*255));
            w.Fixed32(parked.x,200);w.Fixed32(parked.y,200);w.Fixed16(Mathf.Repeat(parkedHeading+Mathf.PI,Mathf.PI*2)-Mathf.PI,10000);
            w.Byte((int)(Mathf.Clamp01(missions13Lean/2)*255));
            int race=Coop16RaceNow(out int gate);w.Byte(race+1);w.Byte(gate);
            // The tuning shop: how high the car they see stands (cm), and the garage's respray of one's own.
            w.Byte(128+Mathf.RoundToInt(Upgrades20Lift*100));
            w.Byte((flags&F16Other)!=0?0:Shops15Host.Shops15PaintCode);
            Coop16Send(w,false);
        }
        void Coop16HearPlayer(int from,Net16Reader r){
            int start=r.At-1,id=r.Byte(),stamp=r.I32();
            // A guest speaks only for themselves.
            if(!coop16Client)id=from;
            if(id<0||id>=Net16Session.MaxPeers||id==Coop16Me){r.Ok=false;return;}
            int flags=r.U16(),person=r.Byte(),finishNow=r.Byte(),type=r.Byte(),paint=r.Byte(),loan=r.Byte()-1,seat=r.Byte()-1;
            const float far=Coop16Edge;
            var at=new Vector3(r.Fixed32(200,far),r.Fixed32(200,far),r.Fixed32(200,far));
            var map=new Vector2(r.Fixed32(200,far),r.Fixed32(200,far));
            float yaw=r.Fixed16(10000),pitchNow=r.Fixed16(100),rollNow=r.Fixed16(100),speedNow=r.Fixed16(200),steer=r.Fixed16(100);
            float paceNow=r.Byte()/255f,runNow=r.Byte()/255f,strideNow=r.Byte()/255f;
            var parkAt=new Vector2(r.Fixed32(200,far),r.Fixed32(200,far));float parkYaw=r.Fixed16(10000);
            float lean=r.Byte()/255f*2;int race=r.Byte()-1,gate=r.Byte();
            float lift=(r.Byte()-128)*.01f;int spray=r.Byte();
            if(!r.Ok||person>=travelers.Length||finishNow>=finishes.Length||(type>=Cars18.Loaded&&((flags&F16Triumph)==0||type!=Bike29Type))||paint>=12||
               loan>=Activities.Book.MaxActors||seat>=Net16Session.MaxPeers||race>=6||
               Mathf.Abs(lift)>.1f||spray>Shops15Places.Paints*3){r.Ok=false;return;}
            var g=coop16Guests[id];
            // Overtaken on the way: nothing of it counts. (Far older means a new clock in the slot.)
            if(g.heard&&!Coop16Newer(stamp,g.stamp)&&((g.stamp-stamp)&0x7fffffff)<5000)return;
            // Only an accepted driver-to-foot transition beside the car can sound its door.
            if(g.heard&&(g.flags&(F16Walking|F16Triumph|F16Riding))==0&&(flags&(F16Walking|F16Riding))==F16Walking
                &&(map-g.map).sqrMagnitude<25)townAudio?.CarDoor23(g.at,PeerVehicle23(g),0,1.2f);
            if(g.heard&&g.person!=person){
                // A change of body also marks a teleport for the interpolation buffer, even across a street.
                g.track.Clear();
                if(g.rig!=null&&g.rig.body.gameObject.activeInHierarchy){
                    g.Switch30Leaving?.Dispose();
                    g.Switch30Leaving=new Switch30Departure(g.rig,g.at,g.yaw);
                    g.rig=null;
                }
            }
            // Several packets may arrive between updates. Keep the final riding sample
            // even if the next packet already shows the rider on foot.
            if(g.heard&&Bike29Peer(g)&&!Bike29Riding&&Bike29Actor<0&&(flags&F16Triumph)==0)
                Bike29Park(g.map,g.heading);
            g.stamp=stamp;
            if(!g.here){g.here=true;if(!coop16Client)g.name=coop16.Peers[id].Name;}
            g.heard=true;g.flags=flags;g.person=person;g.finish=finishNow;g.type=type;g.paint=paint;g.loan=loan;g.seat=seat;
            g.map=map;g.heading=yaw;g.pitch=pitchNow;g.roll=rollNow;g.speed=speedNow;g.steer=steer;
            g.pace=paceNow;g.run=runNow;g.stride=strideNow;g.parkedMap=parkAt;g.parkedHeading=parkYaw;g.lean=lean;g.race=race;g.gate=gate;g.lift=lift;g.spray=spray;
            g.last=Coop16Now;g.track.Add(stamp,Coop16Now,at,yaw);
            // The host passes it on to the other guests as it came, under the right number.
            if(!coop16Client&&Coop16MayPassOn(id,true)){
                r.Data[start+1]=(byte)id;
                var relay=coop16Out.Reset();relay.Bytes(r.Data,start,r.End-start);
                coop16.SendAll(relay.Data,relay.Length,false,id);
            }
        }

        void Coop16SendRoster(){
            coop16RosterClock-=.05f;if(coop16RosterClock>0)return;coop16RosterClock=1;
            var w=Coop16Begin16(C16Roster);
            w.Byte(coop16.Count-(coop16ServerOn?1:0));      // a server is nobody in the list
            foreach(var p in coop16.Peers)if(p.Live&&!(coop16ServerOn&&p.Id==0)){w.Byte(p.Id);w.Byte(coop16Gen[p.Id]);w.Text(p.Name,16);w.U16((int)Mathf.Clamp(p.Ping,0,60000));}
            Coop16Send(w);
        }
        void Coop16HearRoster(Net16Reader r){
            int n=r.Byte(),seen=0;
            for(int i=0;i<n&&r.Ok;i++){
                int id=r.Byte(),gen=r.Byte();string name=r.Text(16);int ping=r.U16();
                if(!r.Ok||id>=Net16Session.MaxPeers){r.Ok=false;return;}
                seen|=1<<id;
                var g=coop16Guests[id];
                if(id!=Coop16Me&&g.gen>=0&&g.gen!=gen){Coop16Say(g.name+" left");Coop16Forget(id);g=coop16Guests[id];}
                g.gen=gen;g.ping=ping;
                if(id==Coop16Me)continue;
                if(g.name.Length==0){g.name=Net16Session.CleanName(name);g.label=null;if(id!=0)Coop16Say(g.name+" is here");}
                g.here=true;
            }
            for(int id=0;id<coop16Guests.Length;id++)if((seen>>id&1)==0&&coop16Guests[id].here){
                Coop16Say(coop16Guests[id].name+" left");Coop16Forget(id);
            }
        }

        // ------------------------------------------------------------ drawing the others
        void Coop16PlayersFrame(float dt){
            town.passing.RemoveAll(coop16Mine);
            double now=Coop16Now;
            for(int id=0;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(!g.here||!g.heard||id==Coop16Me)continue;
                bool late=now-g.last>1.5;
                if(late&&Time.unscaledTime>coop16LineUntil)Coop16Say(g.name+" is lagging");
                g.track.Sample(now,out g.at,out g.yaw);
                if(g.Switch30Leaving!=null&&g.Switch30Leaving.Tick(dt))g.Switch30Leaving=null;
                Coop16ShowPlayer(g,dt);
            }
            coop16KnifeProps.Finish();
            if(Coop16Riding)Coop16RideAlong();
        }
        static readonly Predicate<Neighborhood.PassingCar> coop16Mine=c=>c.paint>=11004&&c.paint<12000;

        void Coop16ShowPlayer(Coop16Guest g,float dt){
            bool foot=(g.flags&F16Walking)!=0,triumph=(g.flags&F16Triumph)!=0,riding=(g.flags&F16Riding)!=0;
            var turn=foot?Quaternion.Euler(0,g.yaw*Mathf.Rad2Deg,0):Quaternion.Euler(g.pitch,g.yaw*Mathf.Rad2Deg,g.roll);
            bool near=(g.map-player).sqrMagnitude<300*300;
            // Their own car, left standing.
            // A changed one is drawn as the model itself, so that its height and colour are seen.
            bool changed=g.lift!=0||g.spray!=0;
            bool standing=(g.flags&F16Parked)!=0&&(g.parkedMap-player).sqrMagnitude<400*400;
            if(standing&&!changed)
                town.passing.Add(new Neighborhood.PassingCar{type=(g.flags&F16Coupe)!=0?0:1,paint=11004+g.finish,parked=true,
                    pose=Matrix4x4.TRS(data.World(g.parkedMap,-.012f),Quaternion.Euler(0,g.parkedHeading*Mathf.Rad2Deg,0),Vector3.one)});
            bool own=!foot&&!triumph&&!riding&&(g.flags&F16Other)==0;
            if(near&&!foot&&!riding&&(g.flags&F16Smoke)!=0)
                try{Burnout20Partner(Matrix4x4.TRS(g.at,turn,Vector3.one),(g.flags&F16SmokeFront)!=0,dt);}
                catch(Exception e){Cars20Fail(e);}
            if(!foot&&!triumph&&!riding&&!own){
                g.travel+=g.speed*dt;
                var pose=Matrix4x4.TRS(g.at,turn,Vector3.one);
                // Their place already counts the height: the wheels go back down to the road.
                if(g.lift!=0){
                    g.motion.lean=Lean20Shape(g.type);
                    g.motion.Step(in pose,2.8f,dt);
                    g.motion.lift=Vector4.one*-g.lift;
                    Neighborhood.Motion18Give(in pose,in g.motion);
                }
                town.passing.Add(new Neighborhood.PassingCar{type=g.type,paint=11004+g.paint,travel=g.travel,braking=(g.flags&F16Braking)!=0,pose=pose});
            }
            bool left=standing&&changed&&!own;
            if(own&&near||left){
                Coop16Shell(g);
                if(left)g.shell.SetPositionAndRotation(data.World(g.parkedMap,-.012f)+Vector3.up*g.lift,Quaternion.Euler(0,g.parkedHeading*Mathf.Rad2Deg,0));
                else{g.shell.SetPositionAndRotation(g.at,turn);g.travel+=g.speed*dt;}
                for(int i=0;i<4;i++)if(g.hubs[i]){
                    g.hubs[i].localPosition=g.hubHome[i]-Vector3.up*g.lift;
                    g.hubs[i].localRotation=left?Quaternion.identity:Quaternion.Euler(0,i<2?g.steer*22:0,0)*Quaternion.Euler(g.travel/.359f*Mathf.Rad2Deg,0,0);
                }
            }
            bool shown=own&&near||left;
            if(g.shell&&g.shell.gameObject.activeSelf!=shown)g.shell.gameObject.SetActive(shown);
            bool motorcycle=triumph&&!Bike29Peer(g);
            if(motorcycle&&near&&triumphModel){
                if(!g.bike){g.bike=Instantiate(triumphModel.gameObject,coop16Root).transform;Coop16Strip(g.bike);}
                g.bike.SetPositionAndRotation(g.at,turn);
            }
            if(g.bike&&g.bike.gameObject.activeSelf!=(motorcycle&&near))g.bike.gameObject.SetActive(motorcycle&&near);
            Coop16Body(g,foot,triumph,riding,turn,near,dt);
            Bike29ShowPeer(g,near,turn,dt);
        }
        static void Coop16Strip(Transform root){
            foreach(var c in root.GetComponentsInChildren<Collider>(true))Destroy(c);
            foreach(var c in root.GetComponentsInChildren<Light>(true))c.enabled=false;
        }
        // A copy of the garage's own coupe or GT, in their paint, solid to our car.
        void Coop16Shell(Coop16Guest g){
            bool coupeNow=(g.flags&F16Coupe)!=0;
            if(g.shell&&g.shellCoupe==coupeNow&&g.shellFinish==g.finish&&g.shellSpray==g.spray)return;
            if(g.shell)Destroy(g.shell.gameObject);
            if(g.coat)Destroy(g.coat);
            var root=new GameObject("Coop16 car").transform;root.SetParent(coop16Root,false);
            var model=Instantiate((coupeNow?coupe:concept).gameObject,root).transform;
            model.localPosition=Vector3.zero;model.localRotation=Quaternion.identity;model.gameObject.SetActive(true);
            Coop16Strip(model);
            var mine=coupeNow?coachwork[14]:finish[11];
            g.coat=new Material(mine);
            ColorUtility.TryParseHtmlString("#"+finishes[g.finish],out var colour);g.coat.SetColor("_BaseColor",colour);Flaked18(g.coat,g.finish);
            Shops15Host.Shops15PaintOn(g.coat,g.spray);
            foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
                r.forceRenderingOff=false;
                var set=r.sharedMaterials;bool changed=false;
                for(int i=0;i<set.Length;i++)if(set[i]==mine){set[i]=g.coat;changed=true;}
                if(changed)r.sharedMaterials=set;
            }
            g.hubs=new Transform[4];
            foreach(var t in model.GetComponentsInChildren<Transform>(true))
                for(int i=0;i<4;i++)if(t.name=="Hub "+i)g.hubs[i]=t;
            g.hubHome=new Vector3[4];
            for(int i=0;i<4;i++)if(g.hubs[i])g.hubHome[i]=g.hubs[i].localPosition;
            var body=root.gameObject.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            var box=root.gameObject.AddComponent<BoxCollider>();box.size=new Vector3(1.93f,.76f,4.3f);box.center=new Vector3(0,.64f,.12f);
            g.shell=root;g.shellCoupe=coupeNow;g.shellFinish=g.finish;g.shellSpray=g.spray;
        }
        void Coop16Body(Coop16Guest g,bool foot,bool triumph,bool riding,Quaternion turn,bool near,float dt){
            if(g.rig==null||g.rigPerson!=g.person){
                if(g.rig!=null&&g.rig.body)Destroy(g.rig.body.gameObject);
                g.rig=new CastRig(g.person,coop16Root);g.rigPerson=g.person;
            }
            var rig=g.rig;
            // Whose seat are they in?
            Vector3 at=g.at;Quaternion facing=turn;bool seated=!foot;
            if(riding){
                seated=true;
                if(g.seat>=0&&g.seat<Net16Session.MaxPeers){
                    if(g.seat==Coop16Me){at=car.position;facing=car.rotation;}
                    else{var d=coop16Guests[g.seat];at=d.at;facing=Quaternion.Euler(d.pitch,d.yaw*Mathf.Rad2Deg,d.roll);}
                    at+=facing*new Vector3(.36f,0,0);
                }else near=false;      // in a friend's car from the phone: not shown
            }
            bool show=near&&(g.map-player).sqrMagnitude<170*170;
            if(rig.body.gameObject.activeSelf!=show)rig.body.gameObject.SetActive(show);
            if(!show)return;
            rig.body.localScale=Vector3.one;
            if(seated){
                g.seatClock=Mathf.Repeat(g.seatClock+dt,rig.seat.duration);
                bool gt=!riding&&(g.flags&(F16Coupe|F16Other))==0;
                var seat=triumph?new Vector3(0,.8f,-.25f):riding?new Vector3(0,.39f,.11f):gt?new Vector3(0,.266f,.499f):new Vector3(-.355f,.386f,.111f);
                if(!triumph)rig.body.localScale=Vector3.one*(gt?.85f:.9f);
                rig.body.SetPositionAndRotation(at,facing);
                rig.seat.Apply(g.seatClock/rig.seat.duration,1,.32f);
                rig.body.position+=at+facing*seat-rig.pelvis.position;
                return;
            }
            rig.body.SetPositionAndRotation(at,facing);
            g.idle=Mathf.Repeat(g.idle+dt,rig.idle.duration);
            float drive=Mathf.SmoothStep(0,1,g.pace),sprint=Mathf.SmoothStep(0,1,g.run);
            // between two snapshots the step carries on at its own pace
            g.stride=Mathf.Repeat(g.stride+Mathf.Abs(g.speed)*dt/Mathf.Lerp(rig.walk.stride,rig.run.stride,sprint),1);
            if(drive<1)rig.idle.Apply(g.idle/rig.idle.duration);
            if(drive>0){
                float running=drive*sprint;
                if(running<1)rig.walk.Apply(g.stride,(drive-running)/(1-running));
                rig.run.Apply(g.stride,running);
            }
            if((g.flags&F16Knife)!=0&&(g.flags&F16Down)==0){
                bool slash=(g.flags&F16Slash)!=0;
                if(slash){g.slashClock=Mathf.Min(Knife20SlashTime,g.slashClock+dt);Knife20PoseSlash(rig,g.slashClock/Knife20SlashTime);}
                else g.slashClock=0;
                Knife20DrawInRig(coop16KnifeProps,rig,slash,g.slashClock/Knife20SlashTime,false);
            }
            if((g.flags&F16Down)!=0){rig.body.rotation=facing*Quaternion.Euler(-88,0,0);rig.body.position+=Vector3.up*.15f;}
        }
        // ------------------------------------------------------------ riding along
        // F on foot beside another player's car. True when the key was about that.
        bool Coop16Door(){
            if(!coop16On)return false;
            if(Coop16Riding){
                var d=coop16Guests[coop16Seat];
                if(Mathf.Abs(d.speed)>3){Tell("Wait until the car stops");return true;}
                Coop16GetOut(true);return true;
            }
            if(!walking||aboard14||Move10Busy||Move10Limp)return false;
            float best=4;int found=-1;
            for(int id=0;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(!g.here||!g.heard||id==Coop16Me||(g.flags&(F16Walking|F16Triumph|F16Riding))!=0||Mathf.Abs(g.speed)>2)continue;
                float d=Vector2.Distance(player,g.map);
                if(d<best){best=d;found=id;}
            }
            if(found<0||(parked-player).magnitude<best)return false;
            coop16Seat=found;speed=pace=runWeight=0;cruise=false;move10Live=false;
            Tell("Riding with "+coop16Guests[found].name+"    /    F to get out");
            return true;
        }
        void Coop16GetOut(bool told){
            if(coop16Seat<0)return;
            var d=coop16Guests[coop16Seat];coop16Seat=-1;
            var side=Direction(d.heading+Mathf.PI*.5f)*1.9f;
            var at=d.map+side;
            if(town.Blocked(at,.3f))at=d.map-side;
            player=lastPose=at;
            ReleaseCamera();
        }
        void Coop16RideAlong(){
            var d=coop16Guests[coop16Seat];
            if(!d.here||(d.flags&(F16Walking|F16Triumph))!=0){Coop16GetOut(true);return;}
            var map=new Vector2(d.at.x,-d.at.z);
            player=lastPose=map;walking=true;
            heading+=Angle(heading,d.yaw)*Mathf.Min(1,Time.unscaledDeltaTime*3);bodyAngle=heading;
            walker.gameObject.SetActive(false);
            var turn=Quaternion.Euler(0,d.yaw*Mathf.Rad2Deg,0);
            HoldCamera(d.at+turn*new Vector3(0,2.4f,-6.4f),d.at+turn*new Vector3(0,.9f,5),58);
        }

        // ------------------------------------------------------------ maps and names
        internal bool Coop16Player(int id,out Vector2 map,out Color colour){
            map=default;colour=default;
            if(!coop16On||id==Coop16Me)return false;
            var g=coop16Guests[id];if(!g.here||!g.heard)return false;
            map=g.map;colour=coop16Colors[id];return true;
        }
        void Coop16Names(){
            if(!coop16On||lens==null)return;
            for(int id=0;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(!g.here||!g.heard||id==Coop16Me||(g.map-player).sqrMagnitude>40*40)continue;
                var head=g.at+Vector3.up*((g.flags&F16Walking)!=0?2.1f:1.9f);
                var p=lens.WorldToScreenPoint(head);
                if(p.z<=0)continue;
                float x=p.x/scale,y=H-p.y/scale;
                Fill(x-66,y-22,132,20,new Color(.018f,.03f,.044f,.8f));Fill(x-66,y-2,132,2,coop16Colors[id]);
                Center(g.name,x-66,y-22,132,20,13,Milk,bold);
            }
        }
    }
}
