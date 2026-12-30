using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

// The rideable Triumph.
// It takes no shared partial hook: TriumphDriver runs TriumphEarly before Homecoming.Update and
// TriumphLate after it. While riding the game still thinks the traveler is on foot (walking), with
// Move10 switched off; the bike owns player, heading, the walker's pose and the camera.
// The model is found by the name "Triumph"; physics is Vehicles13/Bike.cs.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        enum TriumphState{Parked,Riding,Down}
        const float TriumphReach=2f,TriumphStandLean=5.46f*Mathf.Deg2Rad,TriumphCrash=4f;

        // The ground the bike's two wheels ask for, out of the game's own heights and surfaces.
        sealed class TriumphGround:IGround{
            public Homecoming game;
            public void At(float x,float z,out float height,out Vec normal,out Ground surface){
                var p=new Vector2(x,-z);
                height=game.Move10Base(p);
                normal=new Vec(0,1,0);
                if(game.data.spans.At(p)==null){
                    const float d=.6f;
                    float east=game.data.Height(p+new Vector2(d,0))-game.data.Height(p-new Vector2(d,0));
                    float north=game.data.Height(p-new Vector2(0,d))-game.data.Height(p+new Vector2(0,d));   // world +z
                    var n=new Vector3(-east/(2*d),1,-north/(2*d)).normalized;
                    normal=new Vec(n.x,n.y,n.z);
                }
                var kind=game.GroundKind(p,false);
                surface=kind==Valley.Ground.Grass||kind==Valley.Ground.Forest?Ground.Grass:
                    kind==Valley.Ground.Dirt?Ground.Gravel:kind==Valley.Ground.Sand?Ground.Sand:Ground.Asphalt;
            }
        }
        struct TriumphPose{public Vector3 at;public float heading,lean,pitch,steer;}

        TriumphState triumphState;
        Bike triumphBike;
        Transform triumphModel,triumphBare,triumphFork,triumphFront,triumphRear,triumphStand,triumphThrottle,triumphSpeedo,triumphTach;
        TriumphPose triumphWas,triumphNow,triumphShown;
        float triumphBank,triumphSpinFront,triumphSpinRear,triumphSearch,triumphMissing,triumphCamYaw,triumphLie;
        bool triumphPlaced,triumphEnter,triumphClaim,triumphOnFootBefore,triumphDoll,triumphOldKnown,triumphOldMove10,triumphMove10Held,triumphViewBefore;
        // What the frame began with, to take the car's F back.
        Vector2 triumphFrom,triumphSeat;float triumphFacing;Overpasses.Deck triumphDeck;bool triumphView;
        // For the other systems: the rider counts as driving, and the F of this frame is the bike's.
        internal bool TriumphRiding=>Coop29Guest!=null?((Coop29Guest.flags&F16Triumph)!=0):triumphState==TriumphState.Riding;
        internal float TriumphSpeed=>Coop29Guest!=null?(TriumphRiding?Coop29Guest.speed:0):TriumphRiding?triumphBike.Speed:0;    // m/s
        internal bool TriumphDoor()=>triumphClaim||Bike29Claim||Bike29Riding;
        // Read and written by the probe.
        bool triumphScripted;float triumphLastHit;int triumphHits;

        internal bool TriumphReady=>ready&&data!=null&&town!=null&&walker!=null;

        // ---------------------------------------------------------------- the model
        static Transform TriumphChild(Transform root,string name){
            foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t.name==name)return t;
            return null;
        }
        void TriumphFind(){
            if(triumphModel!=null)return;
            triumphSearch-=Time.unscaledDeltaTime;triumphMissing+=Time.unscaledDeltaTime;
            if(triumphSearch>0)return;
            triumphSearch=.5f;
            var found=GameObject.Find("Triumph");
            if(found==null){
                if(!triumphScripted||triumphMissing<10)return;
                // The probe runs without the model: the same names at the same pivots, nothing drawn.
                found=new GameObject("Triumph");triumphBare=found.transform;
                Transform Part(string name,Transform parent,float x,float y,float z){
                    var t=new GameObject(name).transform;t.SetParent(parent,false);t.position=new Vector3(x,y,z);return t;
                }
                var body=Part("body",triumphBare,0,0,0);
                var fork=Part("fork",body,0,.86f,.3992f);
                Part("wheel_front",fork,0,.331f,.7465f);
                var arm=Part("swingarm",body,0,.318f,-.3f);
                Part("wheel_rear",arm,0,.32f,-.7465f);
                Part("sidestand",body,-.112f,.186f,.01f);Part("crashbar",body,0,0,0);
                Part("throttle",fork,.215f,1.08f,.278f);
                Part("needle_speed",fork,-.053f,1.0762f,.4425f);Part("needle_rev",fork,.053f,1.0762f,.4425f);
                Debug.Log("AMHERST triumph: no model, using a bare hierarchy");
            }
            triumphModel=found.transform;
            triumphFork=TriumphChild(triumphModel,"fork");triumphFront=TriumphChild(triumphModel,"wheel_front");
            triumphRear=TriumphChild(triumphModel,"wheel_rear");triumphStand=TriumphChild(triumphModel,"sidestand");
            triumphThrottle=TriumphChild(triumphModel,"throttle");
            triumphSpeedo=TriumphChild(triumphModel,"needle_speed");triumphTach=TriumphChild(triumphModel,"needle_rev");
            triumphPlaced=false;
        }

        // ---------------------------------------------------------------- what stops it
        // The same things the walker and the car meet: the solid shapes, houses, water and rails,
        // the player's car, cars at the kerb, traffic and loose crashed cars.
        static readonly float[] TriumphAlong={.9f,.45f,0,-.45f,-.9f};
        static readonly float[] TriumphWide={.16f,.3f,.3f,.3f,.18f};
        readonly Solid8Shape[] triumphCars=new Solid8Shape[64];
        int triumphCarCount;
        void TriumphCar(Vector2 c,Vector2 forward,float width,float length){
            if(triumphCarCount>=triumphCars.Length)return;
            var s=triumphCars[triumphCarCount]??=new Solid8Shape{source=Solid8Source.Car};
            triumphCarCount++;
            s.c=c;s.axis=new Vector2(-forward.y,forward.x);s.hx=width*.5f;s.hz=length*.5f;
            float g=data.Height(c);s.y0=g-.2f;s.y1=g+1.5f;
        }
        void TriumphGather(Vector2 p){
            Move10Gather(p,6);                     // fills m10Near: town shapes, own car, traffic, probe wall
            if(triumphScripted){                   // the probe: no passing car may decide a result
                int kept=0;
                for(int i=0;i<m10Count;i++){
                    var s=m10Near[i];
                    if(Array.IndexOf(m10Mobile,s,0,m10MobileCount)<0||(s.c-parked).sqrMagnitude<1)m10Near[kept++]=s;
                }
                m10Count=kept;
            }
            triumphCarCount=0;
            for(int i=0;i<parkedNear.Count;i++){var s=parkedNear[i];if((s.map-p).sqrMagnitude<144)TriumphCar(s.map,new Vector2(s.forward.x,s.forward.y),s.width,s.length);}
            for(int i=0;!triumphScripted&&i<traffic.Count;i++){var c=traffic[i];if(c.deck==floor&&c.crash8==0&&(c.lane-p).sqrMagnitude<144)TriumphCar(c.lane,c.forward.normalized,BodyWidth(c),BodyLength(c));}
            for(int i=0;i<Crash8Slots;i++){
                var s=crash8Cars[i];
                if(s==null||!s.active)continue;
                var centre=s.body.position+s.body.rotation*s.box.center;var c=Move10Map(centre);
                if((c-p).sqrMagnitude>144)continue;
                var f=Move10Map(s.body.rotation*Vector3.forward);
                if(f.sqrMagnitude>.1f)TriumphCar(c,f.normalized,s.box.size.x,s.box.size.z);
            }
        }
        // The nearest surface to a point at this height: distance and the way out (map space).
        float TriumphClearance(Vector2 p,float ground,out Vector2 away){
            float best=1e9f;away=default;
            for(int i=0;i<m10Count+triumphCarCount;i++){
                var s=i<m10Count?m10Near[i]:triumphCars[i-m10Count];
                if(s.dead||s.y1<ground+.25f||s.y0>ground+1.6f)continue;
                float d=s.Distance(p,out var n);
                if(d<best){best=d;away=n;}
            }
            return best;
        }
        bool TriumphRule(Vector2 p,float r)=>town.Blocked(p,r)||BridgeBarrier(p,r);
        // True when moving the bike from one pose to another would put part of it into something.
        // Something it already touches only stops it going further in.
        bool TriumphHits(Vector2 from,float fromHeading,Vector2 to,float toHeading,out Vector2 away){
            away=default;
            Vector2 a=Direction(fromHeading),b=Direction(toHeading);
            float ground=data.Height(to)+town.WalkLift(to);
            float travel=(to-from).magnitude+Mathf.Abs(Mathf.DeltaAngle(fromHeading*Mathf.Rad2Deg,toHeading*Mathf.Rad2Deg))*Mathf.Deg2Rad;
            int cuts=Mathf.Max(1,Mathf.CeilToInt(travel/.1f));
            for(int c=1;c<=cuts;c++){
                float t=(float)c/cuts,before=(float)(c-1)/cuts;
                for(int i=0;i<TriumphAlong.Length;i++){
                    float k=TriumphAlong[i],r=TriumphWide[i];
                    var p=Vector2.Lerp(from+a*k,to+b*k,t);
                    var was=Vector2.Lerp(from+a*k,to+b*k,before);
                    float d=TriumphClearance(p,ground,out var n);
                    if(d<r&&d<TriumphClearance(was,ground,out _)-1e-4f){away=n;return true;}
                    if(c==cuts&&TriumphRule(p,r*.8f)&&!TriumphRule(from+a*k,r*.8f)){away=(from-to).normalized;return true;}
                }
            }
            return false;
        }

        // ---------------------------------------------------------------- where it stands
        static Vector2 TriumphMap(Vector3 w)=>new Vector2(w.x,-w.z);
        Vector2 TriumphBikeMap=>new Vector2(triumphBike.Place.X,-triumphBike.Place.Z);
        TriumphPose TriumphTake(){
            var p=triumphBike.Place;
            return new TriumphPose{at=new Vector3(p.X,p.Y,p.Z),heading=triumphBike.Heading,lean=triumphBike.Lean,pitch=triumphBike.Pitch,steer=triumphBike.Steer};
        }
        void TriumphParkAt(Vector2 at,float bearing){
            if(triumphBike==null)triumphBike=new Bike(VehicleTables.Motorcycle,new TriumphGround{game=this},at.x,-at.y,bearing);
            triumphBike.X=at.x;triumphBike.Z=-at.y;triumphBike.Heading=bearing;triumphBike.Wet=rain;
            triumphBike.Reset();
            triumphState=TriumphState.Parked;triumphPlaced=true;triumphBank=0;triumphParkAfterSlide=false;
            triumphWas=triumphNow=TriumphTake();
        }
        bool TriumphStandable(Vector2 p,float r){
            TriumphGather(p);
            float ground=data.Height(p)+town.WalkLift(p);
            return !TriumphRule(p,r)&&TriumphClearance(p,ground,out _)>=r&&(floor==null||floor.Contains(p));
        }
        // The model is parked at Cherry Lane by TriumphModel: the bike starts where it stands.
        // The probe's bare stand-in goes behind the car instead.
        void TriumphHome(){
            if(triumphModel!=triumphBare){
                TriumphParkAt(TriumphMap(triumphModel.position),triumphModel.eulerAngles.y*Mathf.Deg2Rad);
                return;
            }
            Vector2 f=Direction(parkedHeading),r=Direction(parkedHeading+Mathf.PI*.5f);
            for(int i=0;i<60;i++){
                float back=7+(i/5)*.8f,side=((i%5)-2)*1.1f;
                var p=parked-f*back+r*side;
                if(town.Tile(p)==null)continue;
                if(TriumphStandable(p,.5f)&&TriumphStandable(p+f*.8f,.35f)&&TriumphStandable(p-f*.8f,.35f)){TriumphParkAt(p,parkedHeading);return;}
            }
        }

        // ---------------------------------------------------------------- whose F it is
        // How far a point is from the body of a car.
        static float TriumphGap(Vector2 p,Vector2 centre,Vector2 forward,float width,float length){
            var v=p-centre;
            float x=Mathf.Max(0,Mathf.Abs(v.x*forward.y-v.y*forward.x)-width*.5f),z=Mathf.Max(0,Mathf.Abs(Vector2.Dot(v,forward))-length*.5f);
            return Mathf.Sqrt(x*x+z*z);
        }
        // On foot, within reach, and nearer the bike than the own car, a friend's waiting car or any stopped car.
        bool TriumphNearest(){
            var at=TriumphBikeMap;
            if(Bike29Riding||!walking||rooms19Room!=null||aboard14||Move10Limp||Move10Busy||triumphLie>0||Vector2.Distance(player,at)>TriumphReach)return false;
            var f=Direction(triumphBike.Heading);
            float gap=Mathf.Max(0,Vector2.Distance(player,at+f*Mathf.Clamp(Vector2.Dot(player-at,f),-.85f,.85f))-.25f);
            var nose=Direction(parkedHeading);
            if(TriumphGap(player,parked+nose*OwnOffset78,nose,OwnWidth78,OwnLength78)<gap)return false;
            if(Near14(out _)&&TriumphGap(player,rideCar14.lane,rideCar14.forward,body14.width,body14.length)<gap)return false;
            for(int i=0;i<parkedNear.Count;i++){
                var s=parkedNear[i];
                if((s.map-player).sqrMagnitude<36&&TriumphGap(player,s.map,s.forward,s.width,s.length)<gap)return false;
            }
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                if(c.speed<2&&c.deck==floor&&(c.lane-player).sqrMagnitude<36&&TriumphGap(player,c.lane,c.forward.normalized,BodyWidth(c),BodyLength(c))<gap)return false;
            }
            return true;
        }

        // ---------------------------------------------------------------- the 10 ms step
        void TriumphStep(float gas,float way,bool rear,bool push){
            var b=triumphBike;
            float x=b.X,z=b.Z,h=b.Heading;
            var from=TriumphBikeMap;
            bool wasDown=b.Down!=Fall.None;
            b.Wet=rain;
            TriumphGather(from);
            b.Step(gas,way,rear,push,Bike.Dt);
            if(!TriumphHits(from,h,TriumphBikeMap,b.Heading,out var away))return;
            // World x,z: ahead (sin,cos), right (cos,-sin).
            float s=Mathf.Sin(b.Heading),c=Mathf.Cos(b.Heading),vx=b.U*s+b.V*c,vz=b.U*c-b.V*s;
            var n=new Vector2(away.x,-away.y).normalized;
            float into=-(vx*n.x+vz*n.y);
            b.X=x;b.Z=z;b.Heading=h;b.TurnRate=0;
            if(into>0){vx+=n.x*into;vz+=n.y*into;}
            s=Mathf.Sin(h);c=Mathf.Cos(h);
            b.U=vx*s+vz*c;b.V=vx*c-vz*s;
            if(into>.5f){triumphLastHit=into;triumphHits++;}
            if(into>TriumphCrash&&!wasDown){b.Drop(Fall.Kerb);b.U*=.3f;b.V*=.3f;}
        }

        // ---------------------------------------------------------------- on, off, fall
        void TriumphHoldMove10(){
            if(triumphMove10Held)return;
            triumphOldKnown=move10Known;triumphOldMove10=move10On;triumphMove10Held=true;
        }
        void TriumphGiveMove10(){
            if(!triumphMove10Held)return;
            if(move10On!=triumphOldMove10)move10Live=false;
            move10Known=triumphOldKnown;move10On=triumphOldMove10;triumphMove10Held=false;
        }
        void TriumphMount(){
            TriumphHoldMove10();
            Move10LimpDrop();
            move10Known=true;move10On=false;move10Live=false;
            triumphState=TriumphState.Riding;triumphBank=0;
            triumphBike.Reset();triumphWas=triumphNow=TriumphTake();
            triumphCamYaw=triumphBike.Heading;triumphViewBefore=onFootView;onFootView=false;
            player=lastPose=triumphSeat=TriumphBikeMap;
            cruise=false;gaze=pitch=0;
            Tell(Pad16Hints.Either("{Forward} Throttle  /  {ReverseDrop} Brake  /  {Left} {Right} Lean  /  {JumpBrake} Rear brake  /  {Run} Edge  /  {Camera} View  /  {EnterExit} Get off","{Gas} Throttle / {Brake} Brake / {Move} Lean / {RearBrake} Rear brake / {Wheel} Push / {BikeView} View / {Dismount} Get off"),6);
        }
        // Back on foot beside the bike, on the first clear side.
        bool TriumphDismount(){
            var at=TriumphBikeMap;
            float h=triumphBike.Heading;
            Vector2 f=Direction(h),r=Direction(h+Mathf.PI*.5f);
            if(forceSide94>0)r=-r;
            Span<Vector2> tries=stackalloc Vector2[]{-r*.95f,r*.95f,-r*1.5f,r*1.5f,-f*1.8f,f*1.8f,-r*.95f-f,r*.95f-f};
            float ground=data.Height(at)+town.WalkLift(at);
            foreach(var offset in tries){
                var p=at+offset;
                if(!TriumphStandable(p,.3f)||Mathf.Abs(data.Height(p)+town.WalkLift(p)-ground)>.6f)continue;
                Coop29ParkMount(0,at,h);
                triumphState=TriumphState.Parked;
                triumphBike.Reset();triumphWas=triumphNow=TriumphTake();
                TriumphGiveMove10();
                walking=true;player=lastPose=p;heading=bodyAngle=yaw=h;pace=runWeight=speed=0;onFootView=triumphViewBefore;
                ReleaseCamera();
                return true;
            }
            Tell("No room to get off here");
            return false;
        }
        bool triumphParkAfterSlide;
        void TriumphThrow(bool jump70=false){
            // A host park is synchronous and resets the bike's velocity and lean.
            triumphParkAfterSlide=coop16On&&Coop29Pilot(0)==Coop16Me;
            var b=triumphBike;
            float s=Mathf.Sin(b.Heading),c=Mathf.Cos(b.Heading);
            var speedNow=new Vector3(b.U*s+b.V*c,0,b.U*c-b.V*s);
            var at=TriumphBikeMap;
            var spot=at+Direction(b.Heading+Mathf.PI*.5f)*(b.Lean>=0?.6f:-.6f);
            if(!TriumphStandable(spot,.28f))spot=at;
            triumphState=TriumphState.Down;
            walking=true;player=lastPose=spot;heading=bodyAngle=yaw=b.Heading;pace=runWeight=speed=0;onFootView=false;
            walker.SetPositionAndRotation(data.spans.Position(player,floor,0),Quaternion.Euler(0,b.Heading*Mathf.Rad2Deg,0));
            ReleaseCamera();
            // The game's own rag doll, even where a test run has Move10 off.
            move10Known=true;move10On=true;
            triumphDoll=false;
            if(move10On){
                if(!jump70)Move10Begin();
                triumphDoll=jump70?BailKnock70(speedNow,b.Lean>=0?1:-1):Move10Knock(speedNow*.8f+Vector3.up*1.5f,default,default,"bike");
            }
            if(!triumphDoll){TriumphGiveMove10();triumphLie=3;}
            Tell("Down  /  walk up to the bike and press "+Pad16Hints.Either("{EnterExit}","{Board}")+" to pick it up",5);
        }

        // ---------------------------------------------------------------- the frame
        // Before Homecoming.Update: the bike moves, and the game is told where the traveler is.
        internal void TriumphEarly(){
            triumphEnter=triumphClaim=false;
            if(!TriumphReady)return;
            TriumphFind();
            if(triumphModel==null)return;
            if(Coop29Remote(0)){triumphModel.gameObject.SetActive(false);return;}
            if(!triumphPlaced&&coop29Mounts[0].number!=0)TriumphParkAt(Coop29At(coop29Mounts[0]),coop29Mounts[0].yaw);
            if(!triumphPlaced){TriumphHome();if(!triumphPlaced)return;}
            triumphOnFootBefore=walking;
            triumphFrom=player;triumphFacing=heading;triumphDeck=floor;triumphView=onFootView;
            triumphEnter=Tap(Key.F);
            // In a session menus and windows do not stop the world: the bike rolls on, with the input held.
            bool stopped=page!=0&&!Coop16Runs||World16Frozen,away=Coop16Runs&&(page!=0||typing||window16);
            if(stopped)return;
            if(away)triumphEnter=false;
            // A jump, a load or a friend's car took the rider away.
            if(triumphState==TriumphState.Riding&&(!walking||aboard14||(player-triumphSeat).sqrMagnitude>4)){TriumphAbandon();return;}
            var at=TriumphBikeMap;
            bool loaded=town.Tile(at)!=null;
            if(triumphParkAfterSlide&&(!loaded||triumphBike.Speed<.5f)){
                triumphParkAfterSlide=false;
                Coop29ParkMount(0,at,triumphBike.Heading);
            }
            triumphModel.gameObject.SetActive(loaded);
            if(!loaded)return;
            triumphClaim=triumphEnter&&(triumphState==TriumphState.Riding||TriumphNearest());
            // As in a car: no phone above 8 m/s.
            if(triumphState==TriumphState.Riding&&up14&&triumphBike.Speed>=8)Lower14();
            float gas=0,way=0;bool rear=false,push=false;
            if(triumphState==TriumphState.Riding&&away){pace=0;move10Live=false;}
            else if(triumphState==TriumphState.Riding){
                gas=Pad16.Gas((Held(Key.W)||Held(Key.UpArrow)?1:0)-(Held(Key.S)||Held(Key.DownArrow)?1:0));
                way=Pad16.Turn((Held(Key.D)||Held(Key.RightArrow)?1:0)-(Held(Key.A)||Held(Key.LeftArrow)?1:0));
                rear=Held(Key.Space);push=Held(Key.LeftShift)||Held(Key.RightShift);
                pace=0;move10Live=false;
            }
            bool moving=triumphState==TriumphState.Riding||triumphState==TriumphState.Down&&triumphBike.Speed>.05f;
            if(moving){
                var keep=player;
                triumphBank+=Mathf.Min(.066f,Time.captureDeltaTime>0?Time.deltaTime:Time.unscaledDeltaTime*Time.timeScale);
                while(triumphBank>=Bike.Dt){
                    triumphBank-=Bike.Dt;
                    triumphWas=triumphNow;
                    player=TriumphBikeMap;                  // the gather looks around the player
                    TriumphStep(gas,way,rear,push);
                    triumphNow=TriumphTake();
                    triumphSpinFront+=triumphBike.Wheels[0].Omega*Bike.Dt*Mathf.Rad2Deg;
                    triumphSpinRear+=triumphBike.Wheels[1].Omega*Bike.Dt*Mathf.Rad2Deg;
                    if(triumphState==TriumphState.Riding&&triumphBike.Down!=Fall.None)break;
                }
                player=keep;
            }else{triumphBank=0;triumphWas=triumphNow;}
            float mix=moving?Mathf.Clamp01(triumphBank/Bike.Dt):1;
            triumphShown=new TriumphPose{
                at=Vector3.Lerp(triumphWas.at,triumphNow.at,mix),
                heading=Mathf.LerpAngle(triumphWas.heading*Mathf.Rad2Deg,triumphNow.heading*Mathf.Rad2Deg,mix)*Mathf.Deg2Rad,
                lean=Mathf.Lerp(triumphWas.lean,triumphNow.lean,mix),
                pitch=Mathf.Lerp(triumphWas.pitch,triumphNow.pitch,mix),
                steer=Mathf.Lerp(triumphWas.steer,triumphNow.steer,mix)};
            if(triumphState==TriumphState.Riding){
                if(triumphBike.Down!=Fall.None){TriumphThrow();return;}
                player=triumphSeat=TriumphMap(triumphShown.at);heading=triumphShown.heading;
                TriumphCamera();
            }
        }
        // R, a map jump or a load took the player away: leave the bike standing where it was.
        void TriumphAbandon(){
            Coop29ParkMount(0,TriumphBikeMap,triumphBike.Heading);
            triumphState=TriumphState.Parked;
            triumphBike.Reset();triumphWas=triumphNow=TriumphTake();
            TriumphGiveMove10();onFootView=false;ReleaseCamera();
        }
        // After Homecoming.Update: the enter key (the car has had it first), then the pose.
        internal void TriumphLate(){
            if(!TriumphReady||triumphModel==null||!triumphPlaced||!triumphModel.gameObject.activeSelf)return;
            bool going=(page==0||Coop16Runs)&&!World16Frozen;
            if(going){
                if(triumphClaim&&!walking){
                    // The car had the same F (without the TriumphDoor line in ToggleCar): take it back.
                    walking=true;onFootView=triumphView;player=lastPose=triumphFrom;heading=triumphFacing;floor=triumphDeck;toast="";
                }
                if(aboard14)triumphClaim=false;
                if(triumphState==TriumphState.Riding){
                    if(!walking||aboard14){TriumphAbandon();return;}
                    player=triumphSeat=TriumphMap(triumphShown.at);heading=bodyAngle=triumphShown.heading;
                    if(triumphClaim){
                        toast="";
                        if(triumphBike.Speed>BailSpeed70){triumphBike.Drop(Fall.Slide);TriumphThrow(true);}
                        else TriumphDismount();
                    }
                }else if(triumphClaim&&walking&&triumphOnFootBefore&&!Bike29Riding&&!Bike29Claim){
                    toast="";
                    if(triumphState==TriumphState.Down){
                        if(triumphBike.Speed<.5f){
                            triumphBike.Reset();triumphState=TriumphState.Parked;triumphWas=triumphNow=TriumphTake();
                            Tell("Bike picked up  /  "+Pad16Hints.Either("{EnterExit}","{Board}")+" to get on",3);
                        }
                    }else if(coop16On)Coop29RequestMount(0,TriumphBikeMap,triumphBike.Heading);
                    else TriumphMount();
                }
            }
            // The doll has got up again.
            if(triumphDoll&&!Move10Limp){triumphDoll=false;TriumphGiveMove10();}
            TriumphDraw(going?Time.deltaTime:0);
        }
        void TriumphDraw(float dt){
            var p=triumphState==TriumphState.Parked?triumphNow:triumphShown;
            float lean=triumphState==TriumphState.Parked?-TriumphStandLean:p.lean;
            var turn=Quaternion.Euler(-p.pitch*Mathf.Rad2Deg,p.heading*Mathf.Rad2Deg,-lean*Mathf.Rad2Deg);
            triumphModel.SetPositionAndRotation(p.at,turn);
            // Angles are Unity's: the model's figures with y and z swapped and the sign turned.
            if(triumphFork)triumphFork.localRotation=Quaternion.AngleAxis(triumphState==TriumphState.Parked?-20:p.steer*Mathf.Rad2Deg,new Vector3(0,.8829f,-.4695f));
            if(triumphFront)triumphFront.localRotation=Quaternion.AngleAxis(triumphSpinFront%360,Vector3.right);
            if(triumphRear)triumphRear.localRotation=Quaternion.AngleAxis(triumphSpinRear%360,Vector3.right);
            if(triumphStand)triumphStand.localRotation=Quaternion.AngleAxis(triumphState==TriumphState.Parked?-93.38f:0,new Vector3(.5715f,-.8149f,-.0963f));
            bool on=triumphState==TriumphState.Riding;
            if(triumphThrottle)triumphThrottle.localRotation=Quaternion.AngleAxis(on?-75*triumphBike.Throttle:0,new Vector3(.7972f,-.101f,-.5952f));
            var dial=new Vector3(0,-.65f,.76f);
            if(triumphSpeedo)triumphSpeedo.localRotation=Quaternion.AngleAxis(on?-1.9285714f*Mathf.Min(140,triumphBike.Speed*2.23694f):0,dial);
            if(triumphTach)triumphTach.localRotation=Quaternion.AngleAxis(on?-27*Mathf.Min(10,triumphBike.Box.Rpm*.001f):0,dial);
            if(on)TriumphSit(turn,p);
            else if(triumphLie>0){
                // Without a rag doll: flat on the ground for a moment, then up.
                triumphLie-=dt;
                if(activePerson!=null)activePerson.body.localRotation=triumphLie>0?Quaternion.Euler(-88*Mathf.Clamp01(triumphLie/.6f),0,0):Quaternion.identity;
                if(activePerson!=null)activePerson.body.localPosition=triumphLie>0?Vector3.up*.15f*Mathf.Clamp01(triumphLie/.6f):Vector3.zero;
            }
        }
        // Two-bone reach: swing the joint toward 'pole' so the end lands on 'target'.
        static void TriumphLimb(Transform upper,Transform lower,Transform end,Vector3 target,Vector3 pole){
            TriumphReach94(upper,lower,end.position,target,pole);
        }
        // A palm can sit beyond the wrist. Rotate its offset with the forearm.
        static void TriumphReach94(Transform upper,Transform lower,Vector3 point,Vector3 target,Vector3 pole){
            var end=lower.InverseTransformPoint(point);
            float a=Vector3.Distance(upper.position,lower.position),b=Vector3.Distance(lower.position,point);
            var reach=target-upper.position;
            float d=Mathf.Clamp(reach.magnitude,Mathf.Abs(a-b)+.001f,a+b-.001f);
            var dir=reach.normalized;
            var side=Vector3.ProjectOnPlane(pole,dir).normalized;
            float along=(a*a+d*d-b*b)/(2*d),out_=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            var joint=upper.position+dir*along+side*out_;
            upper.rotation=Quaternion.FromToRotation(lower.position-upper.position,joint-upper.position)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(lower.TransformPoint(end)-lower.position,upper.position+dir*d-lower.position)*lower.rotation;
        }
        // The sitting clip of the car seat, moved to the saddle, hands on the grips and feet on the pegs.
        void TriumphSit(Quaternion turn,TriumphPose p){
            var rig=activePerson;
            if(rig==null)return;
            walker.SetPositionAndRotation(p.at,turn);
            walker.gameObject.SetActive(!onFootView);
            if(onFootView)return;
            if(rig.body.parent!=walker)rig.body.SetParent(walker,false);
            rig.body.localPosition=Vector3.zero;rig.body.localRotation=Quaternion.identity;
            Idle133Saddle(rig,walker,turn,p.steer);
        }
        static void Idle133Saddle(CastRig rig,Transform mount,Quaternion turn,float steer){
            rig.seat.Apply(0);
            Vector3 up=turn*Vector3.up,right=turn*Vector3.right,ahead=turn*Vector3.forward;
            rig.pelvis.position=mount.TransformPoint(new Vector3(0,.87f,-.38f));
            var chest=rig.head.position-rig.pelvis.position;
            var want=(up+ahead*.3f).normalized*chest.magnitude;
            rig.spine.rotation=Quaternion.FromToRotation(chest,want)*rig.spine.rotation;
            var fork=Quaternion.AngleAxis(steer*Mathf.Rad2Deg,new Vector3(0,.8829f,-.4695f));
            var head=new Vector3(0,.86f,.3992f);
            for(int i=0;i<2;i++){
                var side=i==0?rig.left:rig.right;
                float s=side.sign;
                var grip=head+fork*(new Vector3(s*.3027f,1.0689f,.2125f)-head);
                TriumphLimb(side.upper,side.lower,side.wrist,mount.TransformPoint(grip+new Vector3(0,.03f,-.06f)),-up+right*s*.6f-ahead*.3f);
                TriumphLimb(side.thigh,side.knee,side.ankle,mount.TransformPoint(new Vector3(s*.205f,.37f,-.27f)),ahead+up*.4f+right*s*.15f);
                side.ankle.rotation=turn*side.restFoot;
            }
        }
        void TriumphCamera(){
            var p=triumphShown;
            float dt=Time.unscaledDeltaTime;
            triumphCamYaw=Mathf.LerpAngle(triumphCamYaw*Mathf.Rad2Deg,(p.heading+gaze)*Mathf.Rad2Deg,1-Mathf.Exp(-dt*6))*Mathf.Deg2Rad;
            var turn=Quaternion.Euler(-p.pitch*Mathf.Rad2Deg,p.heading*Mathf.Rad2Deg,-p.lean*Mathf.Rad2Deg);
            if(onFootView){
                var eye=p.at+turn*new Vector3(0,.87f+.63f*PlayerSize,-.18f);
                HoldCamera(eye,eye+Quaternion.Euler(4-p.pitch*Mathf.Rad2Deg-pitch*9,(p.heading+gaze)*Mathf.Rad2Deg,0)*Vector3.forward*10,72);
                return;
            }
            var back=Direction(triumphCamYaw);
            var at=TriumphMap(p.at);
            float range=4.3f+Mathf.Min(1.5f,triumphBike.Speed*.04f);
            for(float d=.8f;d<range;d+=.4f)if(town.InBuilding(at-back*d)){range=d-.4f;break;}
            var cam=p.at+new Vector3(-back.x*range,1.75f+pitch,back.y*range);
            cam.y=Mathf.Max(cam.y,data.Height(at-back*range)+.8f);
            HoldCamera(cam,p.at+new Vector3(back.x*1.6f,.95f,-back.y*1.6f),58+Mathf.Min(14,triumphBike.Speed*.3f));
        }
        int i4BikePace=-1,i4BikeGear=-99;
        string i4BikeText;
        void TriumphHud(){
            if(triumphState!=TriumphState.Riding||page!=0||cleanFrame||testing)return;
            int pace=Mathf.RoundToInt(triumphBike.Speed*2.23694f),box=triumphBike.Box.Gear;
            if(i4BikePace!=pace||i4BikeGear!=box){i4BikePace=pace;i4BikeGear=box;i4BikeText=$"{pace} mph   gear {box}";}
            Fill(W-190,H-120,170,34,Glass);
            Center(i4BikeText,W-190,H-120,170,34,16,Milk,bold);
        }
        // Give everything back (the driver is destroyed, or a step threw).
        internal void TriumphEnd(bool alive){
            if(alive&&data!=null){
                if(triumphState==TriumphState.Riding){walking=true;onFootView=false;}
                TriumphGiveMove10();ReleaseCamera();
                if(activePerson!=null&&triumphLie>0){activePerson.body.localRotation=Quaternion.identity;activePerson.body.localPosition=Vector3.zero;}
            }
            triumphState=TriumphState.Parked;triumphLie=0;triumphPlaced=false;triumphBike=null;
            if(triumphBare!=null)Destroy(triumphBare.gameObject);
            triumphBare=triumphModel=null;
        }
    }

    // Runs the bike around Homecoming.Update without taking any of the shared hooks.
    [DefaultExecutionOrder(-500)]
    sealed class TriumphDriver:MonoBehaviour{
        bool failed;
        Homecoming game;
        [RuntimeInitializeOnLoadMethod]
        static void Boot(){
            var go=new GameObject("Triumph driver");
            DontDestroyOnLoad(go);
            go.AddComponent<TriumphDriver>();
#if AMHERST_TESTS
            if(TriumphProbeDriver.Wanted)go.AddComponent<TriumphProbeDriver>();
#endif
        }
        void Update()=>Run(true);
        void LateUpdate()=>Run(false);
        void Run(bool early){
            if(failed)return;
            game=Homecoming.Game;
            if(game==null)return;
            try{if(early)game.TriumphEarly();else game.TriumphLate();}
            catch(Exception e){failed=true;Debug.LogException(e);Valley.Disable("triumph",e.Message);game.TriumphEnd(true);}
        }
        void OnDestroy(){if(game!=null)game.TriumphEnd(false);}
    }
}
