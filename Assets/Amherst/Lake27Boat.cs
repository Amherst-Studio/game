using System;
using System.Collections.Generic;
using UnityEngine;
using T=Amherst.Lake27Table;
using static Amherst.WorldData;

namespace Amherst
{
    // The aluminium boat in the world: a Rigidbody that Unity moves, box colliders against shore and docks, spring joints
    // as mooring ropes. Lake27Hull.cs says what water and motor push; Lake27Ride.cs puts the player in it.
    // Runs around Homecoming.Update like the motorcycle's driver.
    [DefaultExecutionOrder(-490)]
    sealed class Lake27Boat:MonoBehaviour,ILake27Push
    {
        const float Reach=420,Homeward=520;           // metres: how far it stays in the world, and when it goes home
        internal static Lake27Boat Live;
        internal readonly Lake27Hull hull=new Lake27Hull();
        internal Lake27Order order;
        internal Rigidbody body;
        internal Vector3 centre;                      // of mass, in the boat
        internal bool Manned{get;private set;}
        internal float Level{get;private set;}=float.NegativeInfinity;   // of the water it lies in
        internal bool Afloat{get;private set;}
        internal float Over{get;private set;}         // seconds on its side or back
        internal int Bumps;internal float LastBump;
        Vector3 inertia;
        Homecoming game;
        Lake27Model model;
        Transform motor,kick,screw,grip;
        Quaternion gripRest;
        readonly List<SpringJoint> ropes=new List<SpringJoint>();
        readonly List<LineRenderer> lines=new List<LineRenderer>();
        Material cord;
        float turned,wake,lonely;
        bool failed,placed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(Live)return;
            var go=new GameObject("Lake boat driver");
            DontDestroyOnLoad(go);
            Live=go.AddComponent<Lake27Boat>();
        }
        void Update()=>Run(true);
        void LateUpdate()=>Run(false);
        void Run(bool early){
            if(failed)return;
            if(game!=Homecoming.Game){Drop();game=Homecoming.Game;}
            if(game==null||!game.TriumphReady)return;
            try{
                if(early){
                    if(!Stand())return;
                    game.Lake27Early(this);
                }else if(placed){game.Lake27Late(this);Show(Time.deltaTime);}
            }catch(Exception e){
                failed=true;Debug.LogException(e);Valley.Disable("lake27 boat",e.Message);
                game.Lake27End();Drop();
            }
        }
        void OnDestroy(){Drop();if(Live==this)Live=null;}
        void Drop(){
            Untie();
            if(body)Destroy(body.gameObject);
            if(cord)Destroy(cord);
            model?.Release();
            model=null;body=null;cord=null;placed=false;Manned=coop29Replica=false;
        }

        // True while the boat is in the world. It lies at its berth until somebody takes it, stays where it is left, and
        // is back at the berth once the player has gone far away.
        bool coop29Replica;
        internal void Coop29Local(){
            if(!coop29Replica)return;
            coop29Replica=false;body.isKinematic=false;body.collisionDetectionMode=CollisionDetectionMode.Continuous;
        }
        internal void Coop29Park(Vector2 at,float yaw){
            if(!placed||!body)return;
            Coop29Local();Untie();Set(at,yaw);Leave();
        }
        bool Stand(){
            var town=game.TownView;
            var berth=game.TownData.lake27?.Berth;
            if(town==null||berth==null)return false;
            var map=placed?Map(body.position):berth.at;
            bool shared=game.Coop29Moored(out var moored,out float yaw);
            bool other=game.Coop29BoatPlace(out var p,out var q,out float height);
            if(other)map=p;else if(!placed&&shared)map=moored;
            float away=Vector2.Distance(Valley.PlayerMap,map);
            if(!placed){
                if(away>Reach||town.Tile(map)==null)return false;
                Build();placed=true;
                if(shared)Coop29Park(moored,yaw);else Moor(berth);
                Debug.Log(FormattableString.Invariant($"AMHERST lake boat ready at {berth.at.x:F1},{berth.at.y:F1}"));
            }
            if(other){
                if(!coop29Replica){
                    Untie();body.collisionDetectionMode=CollisionDetectionMode.Discrete;
                    body.isKinematic=true;coop29Replica=true;
                }
                body.position=new Vector3(p.x,height,-p.y);body.rotation=q;
                Afloat=Water(p,q,ref height);Level=height;
            }else if(coop29Replica)Coop29Park(moored,yaw);
            if(Manned)return true;
            bool near=away<Reach&&town.Tile(map)!=null;
            if(near!=body.gameObject.activeSelf)body.gameObject.SetActive(near);
            if(!shared&&away>Homeward&&(map-berth.at).sqrMagnitude>9)Moor(berth);
            return near;
        }
        static Vector2 Map(Vector3 w)=>new Vector2(w.x,-w.z);
        void Build(){
            var go=new GameObject("Lake boat");go.AddComponent<Lake27Bump>().boat=this;
            body=go.AddComponent<Rigidbody>();
            body.useGravity=false;                    // Lake27Hull counts the weight, together with the water carried along
            body.linearDamping=0;body.angularDamping=.05f;
            body.interpolation=RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode=CollisionDetectionMode.Continuous;
            var skin=new PhysicsMaterial("Aluminium"){dynamicFriction=.42f,staticFriction=.5f,bounciness=.05f,frictionCombine=PhysicsMaterialCombine.Average};
            void Box(float x,float y,float z,float wide,float high,float deep){
                var b=go.AddComponent<BoxCollider>();b.center=new Vector3(x,y,z);b.size=new Vector3(wide,high,deep);b.sharedMaterial=skin;
            }
            Box(0,.3f,-.35f,1.34f,.52f,1.9f);Box(0,.29f,-1.72f,1.24f,.54f,.85f);Box(0,.34f,1.02f,1.06f,.56f,.86f);Box(0,.45f,1.78f,.5f,.6f,.62f);
            model=Lake27Model.Load("boat");
            if(model!=null){
                var found=new Dictionary<string,Transform>();
                model.Make(go.transform,null,found);
                found.TryGetValue("motor",out motor);found.TryGetValue("motor_tilt",out kick);
                found.TryGetValue("propeller",out screw);found.TryGetValue("tiller_grip",out grip);
            }
            cord=Valley.NewMaterial("Lit");cord.name="Mooring rope";cord.SetColor("_BaseColor",new Color(.78f,.76f,.68f));cord.SetFloat("_Smoothness",.1f);
            Weigh(0);
        }
        void Weigh(float person){
            Lake27Hull.Load(person,out float mass,out centre,out inertia);
            body.mass=mass;body.centerOfMass=centre;
            body.inertiaTensorRotation=Quaternion.identity;body.inertiaTensor=hull.Spin(inertia);
        }
        // Set down on the water, still and level.
        internal void Set(Vector2 map,float bearing){
            float level=0;
            if(!Water(map,Quaternion.Euler(0,bearing*Mathf.Rad2Deg,0),ref level))level=game.GroundHeight(map)+.05f;
            var at=new Vector3(map.x,level-.07f,-map.y);var turn=Quaternion.Euler(0,bearing*Mathf.Rad2Deg,0);
            body.transform.SetPositionAndRotation(at,turn);body.position=at;body.rotation=turn;
            body.linearVelocity=body.angularVelocity=Vector3.zero;
            hull.Rpm=0;Over=0;
        }
        void Moor(Lake27Berth berth){
            Untie();
            body.gameObject.SetActive(true);
            Set(berth.at,berth.heading);
            foreach(var tie in berth.ties)Tie(tie);
            if(berth.ties.Length==0)Anchor();
        }

        // ---------------------------------------------------------------- ropes
        // A rope holds only when it is stretched: a spring joint without a shortest length.
        void Tie(Vector3 to){
            var from=T.BowEye;float best=float.PositiveInfinity;
            foreach(var p in new[]{T.BowEye,T.Cleats[0],T.Cleats[1]}){
                float d=(body.position+body.rotation*p-to).sqrMagnitude;
                if(d<best){best=d;from=p;}
            }
            Rope(from,to,Mathf.Max(.45f,Mathf.Sqrt(best)*1.12f));
        }
        void Rope(Vector3 from,Vector3 to,float length,bool shown=true){
            var j=body.gameObject.AddComponent<SpringJoint>();
            j.autoConfigureConnectedAnchor=false;j.anchor=from;j.connectedAnchor=to;
            j.minDistance=0;j.maxDistance=length;j.spring=1400;j.damper=260;j.tolerance=.01f;
            ropes.Add(j);
            if(!shown||Valley.Headless)return;
            var line=new GameObject("Mooring rope").AddComponent<LineRenderer>();
            line.sharedMaterial=cord;line.widthMultiplier=.014f;line.positionCount=7;line.numCapVertices=0;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            lines.Add(line);
        }
        void Untie(){
            // Destroy waits for the end of the frame. Until then a physics step would pull a moved boat back to the old dock,
            // and a rope stretched over kilometres throws it off the map.
            foreach(var j in ropes)if(j){j.spring=j.damper=0;j.maxDistance=float.MaxValue;Destroy(j);}
            foreach(var l in lines)if(l)Destroy(l.gameObject);
            ropes.Clear();lines.Clear();
        }
        // On the open water: a small anchor off the bow.
        void Anchor()=>Rope(T.BowEye,body.position+body.rotation*T.BowEye+Vector3.down*.4f,3.2f,false);

        // ---------------------------------------------------------------- people
        internal void Board(){Untie();Weigh(80);Manned=true;order=new Lake27Order{running=true};body.WakeUp();}
        // Left alone: made fast to a dock beside it, else at anchor.
        internal void Leave(){
            Manned=false;order=default;Weigh(0);Untie();
            var here=Map(body.position);
            var dock=game.TownData.lake27?.DockAt(here,2.6f);
            if(dock!=null){
                foreach(float along in new[]{1.7f,-1.7f}){
                    var p=here+Direction(body.rotation.eulerAngles.y*Mathf.Deg2Rad)*along;
                    var q=dock.Nearest(p);
                    Tie(new Vector3(q.x,dock.top,-q.y));
                }
            }else Anchor();
        }
        internal void Righted(){Set(Map(body.position),body.rotation.eulerAngles.y*Mathf.Deg2Rad);}

        // ---------------------------------------------------------------- the physics step
        bool Water(Vector2 map,Quaternion turn,ref float level){
            var fore=Map(turn*Vector3.forward);
            for(int i=0;i<3;i++)if(game.TownView.Swim21Surface(map+fore*(i==0?0:i==1?-1.9f:1.9f),out float l)){level=l;return true;}
            return false;
        }
        void FixedUpdate(){
            if(coop29Replica||failed||!placed||!body||!body.gameObject.activeInHierarchy||game==null||game.TownView==null)return;
            var at=body.position;var turn=body.rotation;
            float sane=at.sqrMagnitude+body.linearVelocity.sqrMagnitude+turn.x+turn.w;
            if(!(sane<1e12f)||at.y<-900){                 // not a number, or lost: back to the dock
                var home=game.TownData.lake27?.Berth;
                Debug.LogWarning("AMHERST lake boat was lost at "+at+", back to its dock");
                if(home!=null)Moor(home);
                return;
            }
            float level=float.NegativeInfinity;
            Afloat=Water(Map(at),turn,ref level);Level=Afloat?level:-1e4f;
            var tip=at+turn*new Vector3(0,-.27f,-2.45f);
            float clear=tip.y-game.GroundHeight(Map(tip));
            // Unity's wind blackboard is in world axes; the lake lies in the woods and gets half of it.
            order.wind=new Vector3(Valley.Wind.x,0,Valley.Wind.z)*.5f;
            var place=new Lake27Place{at=at,turn=turn,centre=body.worldCenterOfMass,velocity=body.linearVelocity,spin=body.angularVelocity,mass=body.mass,level=Level};
            hull.Step(place,order,clear,Time.fixedDeltaTime,this);
            body.inertiaTensor=hull.Spin(inertia);
            Over=(turn*Vector3.up).y<.25f?Over+Time.fixedDeltaTime:0;
        }
        void ILake27Push.At(Vector3 force,Vector3 point)=>body.AddForceAtPosition(force,point);
        void ILake27Push.Turn(Vector3 torque)=>body.AddTorque(torque);
        internal void Hit(float speed){Bumps++;LastBump=speed;if(Manned&&speed>.6f)game.Lake27Thud(speed);}

        // ---------------------------------------------------------------- what one sees
        void Show(float dt){
            if(!placed||!body||!body.gameObject.activeSelf)return;
            if(kick)kick.localRotation=Quaternion.AngleAxis(Manned?hull.Tilt:0,Vector3.right);
            if(motor)motor.localRotation=Quaternion.AngleAxis(-order.steer,Vector3.up);
            if(grip)grip.localRotation=Quaternion.AngleAxis(-70*order.throttle,new Vector3(0,.1443f,.9895f));
            turned=(turned+hull.Rpm/T.Gear*6*dt*(order.gear<0?-1:order.gear))%360;
            if(screw)screw.localRotation=Quaternion.AngleAxis(turned,Vector3.forward);
            var pose=body.transform;
            for(int i=0;i<lines.Count&&i<ropes.Count;i++){
                if(!ropes[i]||!lines[i])continue;
                Vector3 a=pose.TransformPoint(ropes[i].anchor),b=ropes[i].connectedAnchor;
                float slack=Mathf.Clamp(ropes[i].maxDistance-Vector3.Distance(a,b),0,.6f)*.55f+.02f;
                for(int k=0;k<7;k++){float t=k/6f;lines[i].SetPosition(k,Vector3.Lerp(a,b,t)+Vector3.down*(4*t*(1-t)*slack));}
            }
            // Broken water behind the motor, and off the bow when it slides.
            float speed=Mathf.Abs(hull.Speed);
            if(!Afloat||speed<.8f||dt<=0)return;
            wake+=dt*Mathf.Min(24,4+speed*3);
            while(wake>1){
                wake-=1;
                game.Lake27Foam(pose.TransformPoint(0,0,-2.55f),Level,3,.16f+.03f*speed,.3f+.05f*speed);
                if(speed>3.2f)for(int s=-1;s<2;s+=2)game.Lake27Foam(pose.TransformPoint(s*.72f,0,.35f),Level,1,.12f+.02f*speed,.18f);
            }
        }
    }
    sealed class Lake27Bump:MonoBehaviour{internal Lake27Boat boat;void OnCollisionEnter(Collision c)=>boat.Hit(c.relativeVelocity.magnitude);}
    // Where the boat belongs: map point, compass way of the bow in radians, and the ends of its ropes in the world.
    sealed class Lake27Berth{internal Vector2 at;internal float heading;internal Vector3[] ties;}
}
