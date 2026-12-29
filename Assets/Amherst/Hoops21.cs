using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Amherst.WorldData;

// Basketball. Starts itself at scene load.
// E / D-pad right takes the ball and opens the games; hold left click / pad X to shoot.
// Local to each player: in co-op the ball, shots, opponents and records are not shared.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool Hoops21Alive=>ready&&data!=null&&town!=null&&walker!=null&&activePerson!=null;
        internal float Hoops21Terrain(Vector2 map)=>data.Height(map);
        internal Vector2 Hoops21Parked=>parked;
        internal float Hoops21Ground(Vector2 map)=>data.Height(map)+(town!=null&&town.Tile(map)!=null?town.WalkLift(map):0);
        internal bool Hoops21Solid(Vector2 map,float margin)=>town.Blocked(map,margin)||town.InBuilding(map);
        internal bool Hoops21InMenu=>Coop16Runs&&(page!=0||typing||window16);
        internal static bool Hoops21Server=>Coop16ServerArgs();
        // A jump, a landing or a stumble is still basketball. A climb is leaving; a rag doll is nobody's choice.
        internal bool Hoops21Climbing=>Move10Active&&(m10State==M10.Vault||m10State==M10.Mantle||m10State==M10.Hang||m10State==M10.Lower);
        internal bool Hoops21Limp=>Move10Limp;
        internal bool Hoops21Airborne=>Move10Active&&m10State==M10.Air;
        internal bool Hoops21Down=>street13Outcome!=0;             // knocked out or arrested
        internal bool Hoops21Inspecting=>inspecting;
        internal float Hoops21Feet=>walker.position.y;
        // The jump of a shot. PosePerson puts the body back at zero every frame, so this cannot build up.
        internal void Hoops21Lift(float up,float ahead){
            if(!walking||Move10Limp||activePerson==null||activePerson.body==null)return;
            activePerson.body.localPosition+=new Vector3(0,up,ahead);
        }
        // A made hoop's pole goes into the walls when its cell is gathered again.
        internal void Hoops21PoleAdded(Vector2 at)=>solid8?.Drop(WorldData.Cell(at));
        internal float Hoops21Stride=>stride;
        internal void Hoops21Face(Vector2 toward,float turnView){
            var way=toward-player;
            if(way.sqrMagnitude<.01f)return;
            float to=Heading(way);
            bodyAngle=to;
            if(!inspecting)heading+=Angle(heading,to)*turnView;
        }
        // Additive arm poses on top of the walk clips, so only call after a freshly posed frame.
        internal void Hoops21Arms(Vector3 rightAt,float rightWeight,Vector3 leftAt,float leftWeight){
            if(!walking||!walker.gameObject.activeSelf||Move10Limp)return;
            Hoops21Arm(activePerson,rightAt,rightWeight,leftAt,leftWeight);
        }
        // Turns a hand on its wrist: 'fingers' is where they point, 'index' the side the index finger is on. The palm follows.
        internal void Hoops21Palm(bool right,Vector3 fingers,Vector3 index,float weight){
            if(!walking||!walker.gameObject.activeSelf||Move10Limp||activePerson==null)return;
            var side=right?activePerson.right:activePerson.left;
            var hand=side.wrist;var digits=side.digits;
            var palm=Quaternion.LookRotation(digits[2,0].position-hand.position,digits[1,0].position-digits[4,0].position);
            hand.rotation=Quaternion.Slerp(hand.rotation,Quaternion.LookRotation(fingers,index)*Quaternion.Inverse(palm)*hand.rotation,weight);
        }
        static void Hoops21Arm(CastRig rig,Vector3 rightAt,float rightWeight,Vector3 leftAt,float leftWeight){
            if(rig==null||rig.body==null)return;
            var body=rig.body;
            for(int s=0;s<2;s++){
                var side=s==0?rig.right:rig.left;
                float weight=s==0?rightWeight:leftWeight;
                if(side==null||weight<=0)continue;
                var target=s==0?rightAt:leftAt;
                var shoulder=side.upper.position;
                float a=Vector3.Distance(shoulder,side.lower.position),b=Vector3.Distance(side.lower.position,side.wrist.position);
                var to=target-shoulder;
                float d=Mathf.Clamp(to.magnitude,.08f,a+b-.01f);
                var along=to.normalized;
                var pole=-body.forward*.6f+body.right*(s==0?.6f:-.6f)-Vector3.up*.3f;
                pole=Vector3.ProjectOnPlane(pole,along).normalized;
                float cos=Mathf.Clamp((a*a+d*d-b*b)/(2*a*d),-1,1);
                Street13Bend(side.upper,side.lower,along*cos+pole*Mathf.Sqrt(1-cos*cos),weight);
                Street13Bend(side.lower,side.wrist,shoulder+along*d-side.lower.position,weight);
            }
        }
    }

    public sealed partial class Neighborhood
    {
        // Our own poles stop the walker and the car (called at the end of Solid8Gather).
        internal void Hoops21Poles(Solid8World w,Vector2Int key,Solid8World.CellShapes into){
            var host=Hoops21Host.hoops21Live;
            if(host==null||host.hoops21Fault||host.hoops21Places==null)return;
            foreach(var p in host.hoops21Places){
                if(!p.made||p.state!=1)continue;
                var r=p.rims[0];
                var at=r.map-r.dir*r.pole;
                if(WorldData.Cell(at)==key)Solid8Circle(w,into,Solid8Source.Pole,at,.09f,r.y-3.45f,r.y+.45f,.24f);
            }
        }
    }

    public sealed partial class Homes16Host
    {
        internal static bool Hoops21HomeWantsE=>homes16Live!=null&&(homes16Live.homes16Near>=0||homes16Live.homes16Open);
    }

    internal sealed class Hoops21Rim
    {
        public Vector2 map,dir;          // ring centre; unit way from the pole to the ring, map space
        public float y;                  // world height of the ring
        public float board,boardW,boardH,boardY,pole;   // face behind the ring, size, centre above the ring, pole behind the ring
        public Vector2 basis;            // where the ground is measured for a hoop baked into the town
    }

    internal sealed class Hoops21Place
    {
        public string name;
        public bool made;                // our own hoop: we pick the spot, draw it and string its net
        public Vector2 anchor,home;
        public Hoops21Rim[] rims;
        public GameObject ball,hoop,net;
        public bool visible;
        public int state,search;         // 0 not placed yet, 1 ready, -1 no room
    }

    [DefaultExecutionOrder(88)]
    public sealed partial class Hoops21Host:MonoBehaviour
    {
        internal const float Hoops21Radius=.119f,Hoops21Ring=.232f,Hoops21Top=.62f,Hoops21Window=.07f,Hoops21Step=1f/240;
        internal const float Hoops21Line=4.2f,Hoops21Arc=6.75f,Hoops21Range=12f,Hoops21Return=60f;
        internal const float Hoops21Jump=.35f,Hoops21Layup=1.8f;
        internal enum Hoops21Ball{Home,Held,Shot,Loose,Theirs}

        internal static Hoops21Host hoops21Live;
        static bool hoops21Holding,hoops21Charging;
        internal float Coop29Bounce=>Mathf.Repeat(hoops21Phase/(2*Mathf.PI),1);
        // Remote balls share the court's rim, board and ground response but have no score state.
        readonly Rigidbody[] coop29Balls=new Rigidbody[Net16.Net16Session.MaxPeers];
        bool coop29Stepped;
        internal GameObject Coop29BallArt()=>hoops21BallMesh?Hoops21View(hoops21BallMesh,hoops21Hide,hoops21Seam):null;
        internal Rigidbody Coop29Shoot(int seat,Vector3 at,Vector3 velocity){
            if(!hoops21Body||hoops21At<0)return null;
            var body=coop29Balls[seat];
            if(!body){
                body=coop29Balls[seat]=Instantiate(hoops21Body,hoops21Root.transform);
                Physics.IgnoreCollision(body.GetComponent<Collider>(),hoops21Body.GetComponent<Collider>());
                for(int i=0;i<coop29Balls.Length;i++)if(i!=seat&&coop29Balls[i])
                    Physics.IgnoreCollision(body.GetComponent<Collider>(),coop29Balls[i].GetComponent<Collider>());
            }
            body.gameObject.SetActive(true);body.isKinematic=false;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            body.position=at;body.linearVelocity=velocity;
            body.angularVelocity=Vector3.Cross(new Vector3(velocity.x,0,velocity.z).normalized,Vector3.up)*12;
            return body;
        }
        void Coop29CourtStep(){
            coop29Stepped=true;
            hoops21CourtScene.Simulate(Hoops21Step);
            foreach(var ball in coop29Balls){
                if(!ball||!ball.gameObject.activeInHierarchy)continue;
                var p=ball.position;float ground=hoops21Game.Hoops21Ground(new Vector2(p.x,-p.z));
                if(p.y>=ground+Hoops21Radius)continue;
                var v=ball.linearVelocity;p.y=ground+Hoops21Radius;
                if(v.y<-.7f){v.y=-v.y*.74f;v.x*=.94f;v.z*=.94f;}
                else{v.y=0;v.x*=1-.7f*Hoops21Step;v.z*=1-.7f*Hoops21Step;}
                ball.position=p;ball.linearVelocity=v;
                ball.angularVelocity=Vector3.Lerp(ball.angularVelocity,Vector3.Cross(Vector3.up,v)/Hoops21Radius,.2f);
            }
        }
        // The one-line hooks: no punching with a ball in your hands; a ball slows a sprint; a shot stands still.
        // The attack button is the ball's in the hands, through a game, and until a free shot has come down.
        internal static bool Hoops21Owns=>hoops21Live!=null&&(hoops21Holding||hoops21Live.hoops21GameOn||hoops21Live.hoops21Guard>0);
        internal static float Hoops21Speed(float want)=>hoops21Charging?0:hoops21Holding&&want>2.4f?want*.85f:want;

        internal Homecoming hoops21Game;
        internal bool hoops21Fault;
        internal Hoops21Place[] hoops21Places;
        internal int hoops21At=-1;               // the place with the live ball and colliders
        internal Hoops21Ball hoops21State;
        internal Rigidbody hoops21Body;
        internal float hoops21Charge,hoops21Away,hoops21ShotAge,hoops21Follow,hoops21Guard;
        float hoops21Hop0;                        // how high the shooter was on letting go
        internal bool hoops21Resolved,hoops21Made,hoops21Rest;
        internal int hoops21Shots,hoops21Hits;       // every shot that left a player's hands
        Scene hoops21Scene;
        PhysicsScene hoops21CourtScene;
        bool hoops21HasScene,hoops21AttackWas,hoops21RimHit,hoops21PlayerShot,hoops21Live3;
        GameObject hoops21Root,hoops21BallObject;
        readonly Transform[] hoops21EndsOfCourt=new Transform[2];
        readonly BoxCollider[] hoops21Boards=new BoxCollider[2],hoops21Poles=new BoxCollider[2];
        PhysicsMaterial hoops21Leather,hoops21Glass,hoops21Iron;
        float hoops21Phase,hoops21Stride0,hoops21GroundY,hoops21BallLow=9,hoops21SimLeft;
        Vector2 hoops21LastPlayer=new Vector2(1e9f,1e9f);
        Vector3 hoops21ShotFrom;
        System.Random hoops21Random=new System.Random(21);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hoops21Boot(){
            if(hoops21Live!=null||Homecoming.Hoops21Server)return;
            var go=new GameObject("Hoops");
            DontDestroyOnLoad(go);
            hoops21Live=go.AddComponent<Hoops21Host>();
#if AMHERST_TESTS
            if(Valley.Probe("-hoops21Probe"))go.AddComponent<Hoops21Probe>();
#endif
        }

        // ------------------------------------------------------------ the table
        static Hoops21Rim Hoops21Baked(float x,float y,float bx,float by,float dx,float dy,float board,float boardW,float boardH,float boardY,float pole)=>
            new Hoops21Rim{map=new Vector2(x,y),basis=new Vector2(bx,by),dir=new Vector2(dx,dy).normalized,board=board,boardW=boardW,boardH=boardH,boardY=boardY,pole=pole};
        // The court's end of the school yard: ring, the baseline it was measured from, and the pole behind that.
        static Hoops21Rim Hoops21School(float x,float y,float bx,float by)=>Hoops21Baked(x,y,bx,by,x-bx,y-by,.41f,1.72f,1.067f,.48f,2.675f);

        static Hoops21Place[] Hoops21Table(){
            Hoops21Place Own(string name,float x,float y)=>new Hoops21Place{name=name,made=true,anchor=new Vector2(x,y),
                rims=new[]{new Hoops21Rim{board=.38f,boardW=1.8f,boardH=1.05f,boardY=.38f,pole=1.25f}}};
            return new[]{
                // Already standing in the town.
                new Hoops21Place{name="Cherry Lane drive",anchor=new Vector2(676.2f,-1022.7f),rims=new[]{
                    Hoops21Baked(676.205f,-1022.714f,676.205f,-1022.714f,-.934f,-.358f,.44f,1.66f,.96f,.39f,1.25f)}},
                new Hoops21Place{name="Wildwood School, near court",anchor=new Vector2(184.39f,244.07f),rims=new[]{
                    Hoops21School(190.078f,251.174f,191.125f,252.482f),Hoops21School(178.699f,236.958f,177.652f,235.650f)}},
                new Hoops21Place{name="Wildwood School, far court",anchor=new Vector2(216.28f,283.91f),rims=new[]{
                    Hoops21School(221.966f,291.014f,223.013f,292.322f),Hoops21School(210.587f,276.797f,209.540f,275.489f)}},
                // Our own, set down on the nearest clear, level ground to each of these.
                Own("Regional High School",12,1080),
                Own("Middle school",228,528),
                Own("Southwest, UMass",-1380,330),
                Own("Amherst College",-250,2150),
                Own("Mill River courts",-420,-2700),
                Own("Downtown",-340,1500)
            };
        }

        void Awake(){
            hoops21Places=Hoops21Table();
            Hoops21ArtStart();
            Hoops21GamesStart();
            Hoops21Pool();
        }

        void OnDestroy(){
            Hoops21Unbuild();
            Hoops21ArtDispose();
            Hoops21OpponentDrop();
            hoops21Holding=hoops21Charging=false;
            if(hoops21HasScene&&hoops21Scene.IsValid())SceneManager.UnloadSceneAsync(hoops21Scene);
            if(hoops21Leather)Destroy(hoops21Leather);
            if(hoops21Glass)Destroy(hoops21Glass);
            if(hoops21Iron)Destroy(hoops21Iron);
            if(hoops21Live==this)hoops21Live=null;
        }

        void Update(){
            if(hoops21Fault)return;
            try{Hoops21Tick();}
            catch(Exception e){Hoops21Fail(e);}
        }
        // Only the ball lives in this local physics scene. Keep the town on its own clock.
        void FixedUpdate(){
            if(hoops21At<0||hoops21Fault||!hoops21Live3||Valley.Paused||Valley.Page!=0||hoops21Game==null)return;
            try{
                coop29Stepped=false;Hoops21Physics3(Time.fixedDeltaTime);
                if(!coop29Stepped)foreach(var ball in coop29Balls)if(ball&&ball.gameObject.activeInHierarchy){
                    hoops21SimLeft=Mathf.Min(hoops21SimLeft+Time.fixedDeltaTime,.1f);
                    while(hoops21SimLeft>=Hoops21Step){hoops21SimLeft-=Hoops21Step;Coop29CourtStep();}
                    break;
                }
            }
            catch(Exception e){Hoops21Fail(e);}
        }
        void LateUpdate(){
            if(hoops21Fault||!hoops21Live3)return;
            try{Hoops21Late();}
            catch(Exception e){Hoops21Fail(e);}
        }
        void Hoops21Fail(Exception e){
            hoops21Fault=true;hoops21Holding=hoops21Charging=false;
            Valley.Disable("hoops21",e.GetType().Name+": "+e.Message);
            Debug.LogException(e);
            Hoops21Unbuild();Hoops21OpponentDrop();
            Hoops21HideArt();
#if AMHERST_TESTS
            if(Valley.Probe("-hoops21Probe")){Debug.Log("PROBE FAIL hoops21 fault "+e.GetType().Name);Application.Quit();}
#endif
        }

        // ------------------------------------------------------------ one frame
        void Hoops21Tick(){
            var game=Homecoming.Game;
            if(game==null||!game.Hoops21Alive){
                if(hoops21Live3){hoops21Live3=false;Hoops21HideArt();Hoops21Cancel();Hoops21Unbuild();Hoops21OpponentDrop();}
                return;
            }
            if(hoops21Game!=game){
                Hoops21Cancel();Hoops21Unbuild();Hoops21OpponentDrop();
                hoops21Game=game;hoops21LastPlayer=new Vector2(1e9f,1e9f);
                Debug.Log("AMHERST hoops21 ready: "+hoops21Places.Length+" places");
            }
            hoops21Live3=true;
            var me=game.Events16Player;
            bool teleported=hoops21LastPlayer.x<1e8f&&(me-hoops21LastPlayer).sqrMagnitude>8*8;
#if AMHERST_TESTS
            if(hoops21Jumping)teleported=false;
#endif
            if(teleported){
                // Teleported: knocked out, arrested, a map jump. Nothing comes along.
                Hoops21Cancel();
                if(hoops21State==Hoops21Ball.Held)Hoops21GoHome();
            }
            hoops21LastPlayer=me;
            float dt=Valley.Paused||Valley.Page!=0?0:Valley.Dt;
            Hoops21Settle(me);
            Hoops21Choose(me);
            if(dt<=0){hoops21AttackWas=Hoops21Attack();return;}
            if(hoops21At<0){hoops21AttackWas=false;return;}
            var place=hoops21Places[hoops21At];
            if(hoops21State==Hoops21Ball.Held&&(!game.Events16Afoot||game.Hoops21Climbing||game.Hoops21Limp))Hoops21Drop();
            if(hoops21State==Hoops21Ball.Held&&(me-place.home).sqrMagnitude>60*60){Hoops21GoHome();Valley.Toast("The ball stays at the court");}
            Hoops21GamesTick(dt);
            Hoops21ShootInput(dt);
            Hoops21NetTick(dt);
            if(hoops21State==Hoops21Ball.Shot&&hoops21ShotAge<5)hoops21Guard=.5f;
            else if(hoops21Guard>0)hoops21Guard-=dt;
            hoops21Holding=hoops21State==Hoops21Ball.Held;
            hoops21Charging=hoops21Holding&&hoops21Charge>0;
        }

        // Find room for our own hoops, a little at a time, and set the heights of the ones already there.
        void Hoops21Settle(Vector2 me){
            for(int i=0;i<hoops21Places.Length;i++){
                var p=hoops21Places[i];
                if(p.state!=0||(p.anchor-me).sqrMagnitude>170*170||!hoops21Game.Events16Resident(p.anchor))continue;
                if(p.made){Hoops21Search(p);return;}
                bool resident=true;
                foreach(var r in p.rims)resident&=hoops21Game.Events16Resident(r.basis)&&hoops21Game.Events16Resident(r.map);
                if(!resident)continue;
                foreach(var r in p.rims)r.y=hoops21Game.Hoops21Ground(r.basis)+3.05f;
                p.home=Hoops21HomeFor(p.rims[0]);
                p.state=1;
                return;
            }
        }
        internal static Vector2 Hoops21Turn(Vector2 v,float degrees){
            float a=degrees*Mathf.Deg2Rad,c=Mathf.Cos(a),s=Mathf.Sin(a);
            return new Vector2(v.x*c-v.y*s,v.x*s+v.y*c);
        }
        Vector2 Hoops21HomeFor(Hoops21Rim r){
            for(int i=0;i<8;i++){
                var at=r.map+Hoops21Turn(r.dir,(i%2==0?1:-1)*(35+i*8))*(2.6f-.2f*i);
                if(!hoops21Game.Hoops21Solid(at,.3f))return at;
            }
            return r.map+r.dir*.8f;
        }
        bool Hoops21Open(Vector2 at,float margin){
            if(!hoops21Game.Events16Resident(at)||hoops21Game.Hoops21Solid(at,margin))return false;
            return !hoops21Game.RoadNear(at,out var road)||road.distance>road.width+2.5f;
        }
        // The terrain alone is enough to throw a spot out; the walk surface is only asked about the winner.
        bool Hoops21Fits(Vector2 pole,Vector2 dir,bool paved){
            if(paved){
                var kind=hoops21Game.GroundKind(pole+dir*4,false);
                if(kind!=Valley.Ground.Concrete&&kind!=Valley.Ground.Asphalt)return false;
            }
            if(!Hoops21Open(pole,.5f))return false;
            var side=new Vector2(-dir.y,dir.x);
            float basis=hoops21Game.Hoops21Terrain(pole+dir*1.25f);
            for(float along=1.25f;along<=8.3f;along+=1.75f)for(int k=-1;k<=1;k++){
                var at=pole+dir*along+side*(3.2f*k);
                if(!Hoops21Open(at,.45f)||Mathf.Abs(hoops21Game.Hoops21Terrain(at)-basis)>.35f)return false;
            }
            return hoops21Game.GroundKind(pole+dir*4)!=Valley.Ground.Water;
        }
        bool Hoops21Level(Vector2 pole,Vector2 dir){
            var side=new Vector2(-dir.y,dir.x);
            float basis=hoops21Game.Hoops21Ground(pole+dir*1.25f);
            for(float along=1.25f;along<=8.3f;along+=1.75f)for(int k=-1;k<=1;k++)
                if(Mathf.Abs(hoops21Game.Hoops21Ground(pole+dir*along+side*(3.2f*k))-basis)>.35f)return false;
            return true;
        }
        // Rings of 4 m steps round the anchor, paved ground first, reserve most of the frame budget for the ball and display.
        void Hoops21Search(Hoops21Place p){
            const int rings=14,around=12,dirs=8,total=(1+(rings-1)*around)*dirs;
            long until=System.Diagnostics.Stopwatch.GetTimestamp()+System.Diagnostics.Stopwatch.Frequency/10000;
            do{
                if(p.search>=total*2){p.state=-1;Debug.Log("AMHERST hoops21 no room near "+p.name);return;}
                bool paved=p.search<total;
                int k=p.search%total/dirs,d=p.search%dirs;
                var pole=p.anchor;
                if(k>0){int ring=1+(k-1)/around;pole+=Direction((k-1)%around*Mathf.PI*2/around+ring*.26f)*(ring*4);}
                // A spot that is shut is shut every way round. Never plant a pole in the player or the parked car.
                if(d==0&&(!Hoops21Open(pole,.5f)||(pole-hoops21Game.Events16Player).sqrMagnitude<4||(pole-hoops21Game.Hoops21Parked).sqrMagnitude<12)){p.search+=dirs;continue;}
                p.search++;
                var dir=Direction(d*Mathf.PI/4);
                if(!Hoops21Fits(pole,dir,paved)||!Hoops21Level(pole,dir))continue;
                var rim=p.rims[0];rim.map=pole+dir*rim.pole;rim.basis=pole;rim.dir=dir;
                rim.y=hoops21Game.Hoops21Ground(rim.map)+3.05f;
                p.home=Hoops21HomeFor(rim);p.state=1;
                hoops21Game.Hoops21PoleAdded(pole);
                return;
            }while(System.Diagnostics.Stopwatch.GetTimestamp()<until);
        }

        void Hoops21Choose(Vector2 me){
            if(hoops21At>=0&&hoops21State==Hoops21Ball.Held)return;
            if(hoops21At>=0&&hoops21GameOn)return;
            int best=-1;float near=60*60;
            for(int i=0;i<hoops21Places.Length;i++){
                var p=hoops21Places[i];
                if(p.state!=1)continue;
                float d=(p.home-me).sqrMagnitude;
                if(d<near&&hoops21Game.Events16Resident(p.home)){near=d;best=i;}
            }
            if(best==hoops21At)return;
            // A ball still in the air is left to land before another one is made.
            if(hoops21At>=0&&best>=0&&(hoops21State==Hoops21Ball.Shot||(hoops21Places[hoops21At].home-me).sqrMagnitude<near+100))return;
            Hoops21Unbuild();
            if(best>=0)Hoops21Build(best);
        }

        // ------------------------------------------------------------ colliders and the ball
        static Vector3 Hoops21World(Vector2 map,float y)=>new Vector3(map.x,y,-map.y);
        static PhysicsMaterial Hoops21Surface(string name,float bounce,float friction,PhysicsMaterialCombine grip)=>
            new PhysicsMaterial(name){bounciness=bounce,dynamicFriction=friction,staticFriction=friction,bounceCombine=PhysicsMaterialCombine.Maximum,frictionCombine=grip};
        static Transform Hoops21Part(string name,Transform parent){
            var part=new GameObject(name).transform;
            part.SetParent(parent,false);
            return part;
        }
        // A court has at most two ends. Move the same two sets of colliders between sites.
        void Hoops21Pool(){
            hoops21Scene=SceneManager.CreateScene("hoops21 "+GetEntityId(),new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            hoops21CourtScene=hoops21Scene.GetPhysicsScene();hoops21HasScene=true;
            if(hoops21Leather==null)hoops21Leather=Hoops21Surface("hoops21 leather",.72f,.6f,PhysicsMaterialCombine.Average);
            if(hoops21Glass==null)hoops21Glass=Hoops21Surface("hoops21 glass",.72f,0,PhysicsMaterialCombine.Minimum);
            if(hoops21Iron==null)hoops21Iron=Hoops21Surface("hoops21 iron",.55f,.35f,PhysicsMaterialCombine.Average);
            hoops21Root=new GameObject("hoops21 colliders");
            hoops21Root.SetActive(false);
            SceneManager.MoveGameObjectToScene(hoops21Root,hoops21Scene);
            for(int k=0;k<hoops21EndsOfCourt.Length;k++){
                var end=hoops21EndsOfCourt[k]=Hoops21Part("basket",hoops21Root.transform);
                var board=hoops21Boards[k]=Hoops21Part("board",end).gameObject.AddComponent<BoxCollider>();
                board.sharedMaterial=hoops21Glass;
                var pole=hoops21Poles[k]=Hoops21Part("pole",end).gameObject.AddComponent<BoxCollider>();
                pole.size=new Vector3(.13f,3.5f,.13f);pole.sharedMaterial=hoops21Iron;
                const int pieces=20;
                for(int i=0;i<pieces;i++){
                    float a=(i+.5f)*Mathf.PI*2/pieces;
                    var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var part=Hoops21Part("rim",end);
                    part.SetLocalPositionAndRotation(radial*(Hoops21Ring+.009f),Quaternion.LookRotation(new Vector3(-radial.z,0,radial.x)));
                    var rim=part.gameObject.AddComponent<CapsuleCollider>();
                    rim.direction=2;rim.radius=.009f;rim.height=2*Mathf.PI*Hoops21Ring/pieces+.018f;rim.sharedMaterial=hoops21Iron;
                }
            }
            hoops21BallObject=Hoops21Part("hoops21 ball",hoops21Root.transform).gameObject;
            var sphere=hoops21BallObject.AddComponent<SphereCollider>();
            sphere.radius=Hoops21Radius;sphere.sharedMaterial=hoops21Leather;
            hoops21Body=hoops21BallObject.AddComponent<Rigidbody>();
            hoops21Body.mass=.62f;hoops21Body.linearDamping=0;hoops21Body.angularDamping=.05f;hoops21Body.maxAngularVelocity=40;
            hoops21Body.isKinematic=true;
        }
        void Hoops21Build(int index){
            if(!hoops21Root)Hoops21Pool();
            hoops21At=index;
            var rims=hoops21Places[index].rims;
            for(int i=0;i<hoops21EndsOfCourt.Length;i++){
                var end=hoops21EndsOfCourt[i];
                end.gameObject.SetActive(i<rims.Length);
                if(i>=rims.Length)continue;
                var r=rims[i];
                end.SetPositionAndRotation(Hoops21World(r.map,r.y),Quaternion.LookRotation(new Vector3(r.dir.x,0,-r.dir.y)));
                hoops21Boards[i].size=new Vector3(r.boardW,r.boardH,.06f);
                hoops21Boards[i].center=new Vector3(0,r.boardY,-r.board-.03f);
                hoops21Poles[i].center=new Vector3(0,-1.3f,-r.pole);
            }
            hoops21Root.SetActive(true);
            hoops21Body.rotation=Quaternion.identity;
            Hoops21GoHome();
        }
        void Hoops21Unbuild(){
            if(hoops21At>=0)Hoops21Cancel();
            hoops21OppHere=false;hoops21Guard=0;hoops21Follow=0;      // the next court places its own townsperson
            if(hoops21Root!=null)hoops21Root.SetActive(false);
            hoops21At=-1;
            hoops21Swing=0;hoops21NetDirty=true;
            hoops21LineLeft=0;hoops21Prompt="";
            hoops21State=Hoops21Ball.Home;hoops21Charge=0;hoops21Holding=hoops21Charging=false;
        }
        void Hoops21Still(Vector3 at){
            if(hoops21Body==null)return;
            if(!hoops21Body.isKinematic){
                hoops21Body.linearVelocity=Vector3.zero;hoops21Body.angularVelocity=Vector3.zero;
                hoops21Body.collisionDetectionMode=CollisionDetectionMode.Discrete;
                hoops21Body.isKinematic=true;
            }
            hoops21Body.position=at;hoops21BallObject.transform.position=at;
        }
        void Hoops21Fly(Vector3 at,Vector3 velocity,Vector3 spin){
            hoops21Body.isKinematic=false;
            hoops21Body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            hoops21Body.position=at;hoops21BallObject.transform.position=at;
            hoops21Body.linearVelocity=velocity;hoops21Body.angularVelocity=spin;
            hoops21Rest=false;hoops21SimLeft=0;
        }
        internal void Hoops21GoHome(){
            if(hoops21At<0||hoops21Body==null||hoops21Game==null)return;
            // A ball lost in flight is still a miss: nobody waits for it.
            if(hoops21State==Hoops21Ball.Shot&&!hoops21Resolved)Hoops21Resolve(false);
            var home=hoops21Places[hoops21At].home;
            Hoops21Still(Hoops21World(home,hoops21Game.Hoops21Ground(home)+Hoops21Radius));
            hoops21State=Hoops21Ball.Home;hoops21Rest=true;hoops21Away=0;hoops21Charge=0;
            hoops21Holding=hoops21Charging=false;
        }
        internal void Hoops21Take(){
            if(hoops21At<0||hoops21Body==null)return;
            Hoops21Still(hoops21Body.position);
            hoops21State=Hoops21Ball.Held;hoops21Away=0;hoops21Charge=0;hoops21Rest=false;hoops21Holding=true;hoops21Way=0;
            hoops21AttackWas=true;          // a button already down does not start a shot
        }
        internal void Hoops21Drop(){
            if(hoops21State!=Hoops21Ball.Held)return;
            var way=WorldData.Direction(hoops21Game.Events16Heading);
            var at=hoops21Body.position;
            var map=new Vector2(at.x,-at.z);
            if(hoops21Game.Hoops21Solid(map,.15f))at=Hoops21World(hoops21Game.Events16Player,at.y);
            hoops21State=Hoops21Ball.Loose;hoops21Charge=0;hoops21Holding=hoops21Charging=false;hoops21Away=0;
            Hoops21Fly(at,new Vector3(way.x,0,-way.y)*.8f,Vector3.zero);
        }

        // ------------------------------------------------------------ shooting
        bool Hoops21Attack(){
#if AMHERST_TESTS
            if(Valley.Testing)return hoops21Game.Hoops21TestShot||Actions.Held(Cmd.Punch);
#endif
            return Actions.Held(Cmd.Primary)||Actions.Held(Cmd.Punch);
        }
        internal int Hoops21NearRim(Vector2 from,out float distance){
            distance=1e9f;int best=-1;
            if(hoops21At<0)return best;
            var rims=hoops21Places[hoops21At].rims;
            for(int i=0;i<rims.Length;i++){
                float d=Vector2.Distance(from,rims[i].map);
                if(d<distance){distance=d;best=i;}
            }
            return best;
        }
        void Hoops21ShootInput(float dt){
            var game=hoops21Game;
            bool down=Hoops21Attack(),was=hoops21AttackWas;
            hoops21AttackWas=down;
            if(hoops21Follow>0)hoops21Follow-=dt;
            if(hoops21State!=Hoops21Ball.Held){hoops21Charge=0;return;}
            int i=Hoops21NearRim(game.Events16Player,out float distance);
            bool blocked=i<0||distance>Hoops21Range||game.Events16Clean||game.Hoops21Inspecting||game.Hoops21Airborne||game.Events16PhoneUp||game.Events16PhoneOver||game.Hoops21InMenu||Pad16.Lost||!Hoops21MayShoot(i);
            if(blocked){hoops21Charge=0;return;}
            var rim=hoops21Places[hoops21At].rims[i];
            if(hoops21Charge<=0){
                if(down&&!was)hoops21Charge=dt;
                return;
            }
            game.Hoops21Face(rim.map,Mathf.Min(1,dt*5));
            if(down&&hoops21Charge<Hoops21Top*1.7f){hoops21Charge+=dt;return;}
            float error=hoops21Charge-Hoops21Top;
            hoops21Hop0=Hoops21Hop(hoops21Charge);
            hoops21Charge=0;
            Hoops21Shoot(rim,game.Events16Player,error,true,1);
        }

        // How far off the ground the shooter is after holding for 'charge' seconds: highest at the release point.
        internal static float Hoops21Hop(float charge){
            float t=Mathf.Clamp(charge/Hoops21Top,0,2);
            return Hoops21Jump*Mathf.Max(0,1-(1-t)*(1-t));
        }
        // Where the ball leaves the hands, for a shooter standing at 'from'; 'high' is above the floor.
        internal Vector3 Hoops21Release(Hoops21Rim rim,Vector2 from,float high=0){
            if(high<=0)high=2.05f*hoops21Game.PlayerSize+Hoops21Jump;
            var way=rim.map-from;
            float d=way.magnitude;
            way=d>.05f?way/d:-rim.dir;
            var at=from+way*.2f;
            // Right under the ring a layup goes up from just outside it.
            if(Vector2.Distance(at,rim.map)<.65f){
                var side=at-rim.map;
                side=side.sqrMagnitude>.01f&&Vector2.Dot(side,rim.dir)>0?side.normalized:rim.dir;
                at=rim.map+side*.65f;
            }
            return Hoops21World(at,hoops21Game.Hoops21Ground(from)+high);
        }
        // The arc that carries a ball from 'from' to 'to' with its top at 'top'. Gravity only; the half step is the solver's.
        static Vector3 Hoops21Lob(Vector3 from,Vector3 to,float top){
            float g=-Physics.gravity.y;
            top=Mathf.Max(top,Mathf.Max(from.y,to.y)+.25f);
            float up=Mathf.Sqrt(2*g*(top-from.y)),time=up/g+Mathf.Sqrt(2*(top-to.y)/g);
            return new Vector3((to.x-from.x)/time,up+g*Hoops21Step*.5f,(to.z-from.z)/time);
        }
        // From the wing at close range the shot goes off the glass: aim at the ring's mirror image in the board.
        internal bool Hoops21Bank(Hoops21Rim rim,Vector3 from,out Vector3 velocity){
            velocity=default;
            var n=new Vector2(rim.dir.x,-rim.dir.y);                        // world xz, out of the board
            var side=new Vector2(-n.y,n.x);
            var rel=new Vector2(from.x-rim.map.x,from.z+rim.map.y);
            float along=Vector2.Dot(rel,n),across=Vector2.Dot(rel,side);
            float d=rel.magnitude,angle=Mathf.Atan2(Mathf.Abs(across),along)*Mathf.Rad2Deg;
            if(d<1.6f||d>3.4f||angle<32||angle>62)return false;
            const float e=.72f;
            float face=rim.board-Hoops21Radius;                             // the ball's centre when it touches the glass
            float a=along+face,b=face,g=-Physics.gravity.y,dy=rim.y-from.y;
            float time=Mathf.Min(.85f,(a+b/e)/2.4f);
            if(g*time*time*.5f<dy+.3f)return false;
            float vn=(a+b/e)/time,hit=a/vn,up=(dy+g*time*time*.5f)/time;
            float x=across-across/time*hit,y=from.y+up*hit-g*hit*hit*.5f;
            if(Mathf.Abs(x)>rim.boardW*.5f-.1f||y<rim.y+.15f||y>rim.y+rim.boardY+rim.boardH*.5f-.1f)return false;
            var h=-n*vn-side*(across/time);
            velocity=new Vector3(h.x,up+g*Hoops21Step*.5f,h.y);
            return true;
        }
        // Timing and distance decide how far off the ring the ball is sent. Nothing touches it after it leaves.
        internal Vector3 Hoops21Aim(Hoops21Rim rim,Vector2 from,float error,float skill,float high,out Vector3 release){
            release=Hoops21Release(rim,from,high);
            float d=Vector2.Distance(from,rim.map);
            var to=Hoops21World(rim.map,rim.y);
            var toward=to-release;toward.y=0;
            toward=toward.sqrMagnitude>1e-4f?toward.normalized:Vector3.forward;
            var right=Vector3.Cross(Vector3.up,toward);
            float late=Mathf.Sign(error)*Mathf.Max(0,Mathf.Abs(error)-Hoops21Window);
            // skill 1 is the player: certain inside the line, about .85 from the arc.
            float miss=skill>=1?Mathf.Clamp((d-4.5f)/(Hoops21Arc-4.5f)*.15f,0,.6f):1-skill;
            var off=Vector3.zero;
            if(miss>0){
                bool astray=hoops21Random.NextDouble()<miss;
                float radius=astray?.34f+.14f*(float)hoops21Random.NextDouble():.035f*(float)hoops21Random.NextDouble();
                float turn=(float)hoops21Random.NextDouble()*Mathf.PI*2;
                off=(toward*Mathf.Cos(turn)+right*Mathf.Sin(turn))*radius;
            }
            if(late!=0)off+=toward*(late*(1.4f+.22f*d))+right*(late*((float)hoops21Random.NextDouble()-.5f));
            else if(off==Vector3.zero&&Hoops21Bank(rim,release,out var glass))return glass;
            float top=d<1.8f?rim.y+.45f:rim.y+.8f+.09f*d;
            return Hoops21Lob(release,to+off,top);
        }
        internal void Hoops21Shoot(Hoops21Rim rim,Vector2 from,float error,bool player,float skill,float high=0){
            if(high<=0)high=2.05f*hoops21Game.PlayerSize+Hoops21Hop(Hoops21Top+error);
            var velocity=Hoops21Aim(rim,from,error,skill,high,out var release);
            var flat=new Vector3(velocity.x,0,velocity.z).normalized;
            Hoops21Fly(release,velocity,Vector3.Cross(flat,Vector3.up)*12);        // backspin
            hoops21State=Hoops21Ball.Shot;hoops21ShotAge=0;hoops21Resolved=false;hoops21Made=false;hoops21RimHit=false;
            hoops21ShotFrom=release;hoops21PlayerShot=player;hoops21ShotRim=rim;hoops21Away=0;
            hoops21Holding=hoops21Charging=false;
            hoops21Guard=.5f;
            if(player){hoops21Follow=.4f;hoops21Shots++;hoops21Game.Coop29Launch(1,release,velocity,0);}
        }
        Hoops21Rim hoops21ShotRim;

        // ------------------------------------------------------------ the ball in the world
        // One solver step, shared by play and probe.
        void Hoops21Solve(float ground){
            var before=hoops21Body.position;
            var velocity=hoops21Body.linearVelocity;
            Coop29CourtStep();
            var at=hoops21Body.position;
            var v=hoops21Body.linearVelocity;
            if(!hoops21Resolved&&hoops21State==Hoops21Ball.Shot){
                var rim=hoops21ShotRim;
                if(before.y>=rim.y&&at.y<rim.y){
                    var cross=Vector3.Lerp(before,at,(before.y-rim.y)/(before.y-at.y));
                    if((new Vector2(cross.x,-cross.z)-rim.map).sqrMagnitude<.16f*.16f)Hoops21Resolve(true);
                }
                // A sharp change of course up at the ring: the net hears about it.
                if(Mathf.Abs(at.y-rim.y)<.25f&&(v-velocity).sqrMagnitude>.6f&&!hoops21RimHit){hoops21RimHit=true;Hoops21NetKick(.5f);Homecoming.Fx76("rim",at,Mathf.Clamp01((v-velocity).magnitude/5));}
            }
            if(at.y<ground+Hoops21Radius){
                at.y=ground+Hoops21Radius;
                if(v.y<-.7f){
                    Hoops21Thud(at,-v.y);
                    v.y=-v.y*.74f;v.x*=.94f;v.z*=.94f;
                }else{
                    v.y=0;
                    float slow=1-.7f*Hoops21Step;v.x*=slow;v.z*=slow;
                }
                hoops21Body.position=at;hoops21Body.linearVelocity=v;
                // Grip turns the slide into roll.
                hoops21Body.angularVelocity=Vector3.Lerp(hoops21Body.angularVelocity,Vector3.Cross(Vector3.up,v)/Hoops21Radius,.2f);
                if(!hoops21Resolved&&hoops21State==Hoops21Ball.Shot)Hoops21Resolve(false);
            }
        }
        void Hoops21Resolve(bool made){
            hoops21Resolved=true;hoops21Made=made;
            if(made){Homecoming.Fx76("net",hoops21Body.position);Hoops21NetKick(1);if(hoops21PlayerShot)hoops21Hits++;}
            Hoops21ShotDone(made,hoops21PlayerShot,new Vector2(hoops21ShotFrom.x,-hoops21ShotFrom.z),hoops21ShotRim);
        }
        void Hoops21Physics3(float dt){
            if(hoops21Body==null||hoops21State==Hoops21Ball.Held||hoops21State==Hoops21Ball.Theirs)return;
            var game=hoops21Game;
            var at=hoops21Body.position;
            var map=new Vector2(at.x,-at.z);
            if(hoops21State!=Hoops21Ball.Home){
                hoops21Away+=dt;
                if(hoops21Away>=Hoops21Return&&!hoops21GameOn){Hoops21GoHome();return;}
            }
            Hoops21Traffic();
            if(hoops21Rest){
                if(hoops21State!=Hoops21Ball.Home&&game.Events16Afoot)Hoops21Nudge(at,map);
                return;
            }
            if(!game.Events16Resident(map)){Hoops21GoHome();return;}
            hoops21GroundY=game.Hoops21Ground(map);
            if(at.y<hoops21GroundY-4||(map-hoops21Places[hoops21At].home).sqrMagnitude>70*70){Hoops21GoHome();return;}
            if(hoops21State==Hoops21Ball.Shot){
                hoops21ShotAge+=dt;
                if(!hoops21Resolved&&hoops21ShotAge>4)Hoops21Resolve(false);
                if(hoops21ShotAge>1.2f&&hoops21Resolved&&at.y<hoops21GroundY+.6f)hoops21State=Hoops21Ball.Loose;
            }
            hoops21SimLeft=Mathf.Min(hoops21SimLeft+dt,.1f);
            while(hoops21SimLeft>=Hoops21Step&&!hoops21Body.isKinematic){
                hoops21SimLeft-=Hoops21Step;
                var before=hoops21Body.position;
                Hoops21Solve(hoops21GroundY);
                if(hoops21Body.isKinematic)return;          // a game took the ball back
                var now=hoops21Body.position;
                if(now.y<hoops21GroundY+2.5f){
                    var next=new Vector2(now.x,-now.z);
                    if(game.Hoops21Solid(next,.1f)){
                        var was=new Vector2(before.x,-before.z);
                        if(!game.Hoops21Solid(was,.1f)){
                            var v=hoops21Body.linearVelocity;
                            hoops21Body.position=before;hoops21Body.linearVelocity=new Vector3(-v.x*.5f,v.y,-v.z*.5f);
                        }
                    }
                }
            }
            at=hoops21Body.position;
            var speed=hoops21Body.linearVelocity;
            if(hoops21State==Hoops21Ball.Loose&&at.y<hoops21GroundY+Hoops21Radius+.02f&&speed.sqrMagnitude<.01f){Hoops21Still(at);hoops21Rest=true;}
        }
        void Hoops21Nudge(Vector3 at,Vector2 map){
            var rel=map-hoops21Game.Events16Player;
            if(rel.sqrMagnitude>.35f*.35f||Mathf.Abs(Valley.Speed)<.5f)return;
            var way=rel.sqrMagnitude>1e-4f?rel.normalized:Vector2.right;
            Hoops21Fly(at,new Vector3(way.x,.15f,-way.y)*1.8f,Vector3.zero);
        }
        void Hoops21Traffic(){
            for(int i=0;i<Valley.CarCount;i++){
                var c=Valley.Cars[i];
                if(Hoops21Hit(c.map,new Vector2(c.forward.x,-c.forward.z),c.speed,c.length,c.width,c.pos.y))return;
            }
            if(Valley.CarBody==null||!hoops21Game.Events16Resident(new Vector2(Valley.CarPos.x,-Valley.CarPos.z)))return;
            var f=Valley.CarRot*Vector3.forward;
            bool driving=!Valley.OnFoot;
            Hoops21Hit(new Vector2(Valley.CarPos.x,-Valley.CarPos.z),new Vector2(f.x,-f.z).normalized,driving?Valley.Speed:0,4.4f,1.9f,Valley.CarPos.y);
        }
        // A car over the ball sends it off; a parked one only stops it.
        internal bool Hoops21Hit(Vector2 car,Vector2 forward,float speed,float length,float width,float height){
            if(hoops21At<0||hoops21Body==null||hoops21State==Hoops21Ball.Held||hoops21State==Hoops21Ball.Theirs)return false;
            var at=hoops21Body.position;
            var rel=new Vector2(at.x,-at.z)-car;
            if(rel.sqrMagnitude>36||Mathf.Abs(at.y-height)>1.7f)return false;
            float along=Vector2.Dot(rel,forward);
            var side=new Vector2(-forward.y,forward.x);
            float across=Vector2.Dot(rel,side);
            if(Mathf.Abs(along)>length*.5f+Hoops21Radius||Mathf.Abs(across)>width*.5f+Hoops21Radius)return false;
            float sign=across<0?-1:1;
            var out_=car+forward*along+side*(sign*(width*.5f+Hoops21Radius+.03f));
            float pace=Mathf.Abs(speed);
            var go=forward*(speed*1.15f)+side*(sign*(.8f+pace*.15f));
            if(hoops21State==Hoops21Ball.Shot&&!hoops21Resolved)Hoops21Resolve(false);
            if(hoops21State!=Hoops21Ball.Loose){if(hoops21State==Hoops21Ball.Home)hoops21Away=0;hoops21State=Hoops21Ball.Loose;}
            Hoops21Fly(new Vector3(out_.x,at.y,-out_.y),new Vector3(go.x,Mathf.Min(4,pace*.25f),-go.y),Vector3.zero);
            return true;
        }

        // ------------------------------------------------------------ hands, ball and drawing
        void Hoops21Late(){
            var game=hoops21Game;
            if(game==null||!game.Hoops21Alive)return;
            bool posed=!Valley.Paused&&Valley.Page==0&&Valley.Dt>0&&!game.Events16Clean;
            if(hoops21State==Hoops21Ball.Held&&hoops21Body!=null)Hoops21Carry(posed);
            else if(posed&&hoops21Follow>0&&hoops21ShotRim!=null){
                var me=game.Events16Player;
                var way=(hoops21ShotRim.map-me).normalized;
                float u=1-hoops21Follow/.4f,lift=hoops21Hop0*(1-u*u);     // coming down
                game.Hoops21Lift(lift,0);
                var up=Hoops21World(me+way*.35f,game.Hoops21Ground(me)+2.1f*game.PlayerSize+lift);
                float still=Mathf.Clamp01(hoops21Follow*4);
                game.Hoops21Arms(up,still,up,0);
                // The wrist snaps over after the ball.
                var ahead=new Vector3(way.x,0,-way.y);
                game.Hoops21Palm(true,ahead-Vector3.up*.6f,new Vector3(way.y,0,way.x),still);
            }
            Hoops21OpponentLate(posed);
            Hoops21Draw();
        }
        // Dribbled 1, going up 2, held 3: from one to the next the ball travels, it does not jump.
        int hoops21Way;float hoops21EaseLeft;Vector3 hoops21Ease;
        Vector3 Hoops21Eased(int way,Vector3 to){
            if(way!=hoops21Way){hoops21Way=way;hoops21Ease=hoops21Body.position-to;hoops21EaseLeft=1;}
            if(hoops21EaseLeft<=0)return to;
            hoops21EaseLeft-=Valley.Dt/.2f;
            return to+hoops21Ease*Mathf.SmoothStep(0,1,hoops21EaseLeft);
        }
        void Hoops21Carry(bool posed){
            var game=hoops21Game;
            var me=game.Events16Player;
            var way=WorldData.Direction(game.Events16Heading);
            if(hoops21Charge>0&&hoops21At>=0){
                int i=Hoops21NearRim(me,out _);
                way=(hoops21Places[hoops21At].rims[i].map-me).normalized;
            }
            var walk=new Vector2(Valley.PlayerVel.x,-Valley.PlayerVel.z);
            float pace=walk.magnitude;
            if(pace>.5f&&hoops21Charge<=0)way=walk/pace;
            var side=new Vector2(-way.y,way.x);        // map y runs south, so this is the right hand
            float ground=game.Hoops21Ground(me),size=game.PlayerSize;
            var across=new Vector3(side.x,0,-side.y);
            if(hoops21Charge>0){
                float t=Mathf.Clamp01(hoops21Charge/Hoops21Top),lift=Hoops21Hop(hoops21Charge);
                Hoops21NearRim(me,out float far);
                bool layup=far<Hoops21Layup;
                float stepIn=layup?.25f*t:0;                 // a layup: one hand, and a step at the ring
                var at=me+way*(Mathf.Lerp(.34f,.22f,t)*size+stepIn);
                var ball=Hoops21World(at,ground+Mathf.Lerp(1.15f,2.05f,t)*size+lift);
                if(layup)ball+=across*.16f*t;
                ball=Hoops21Eased(2,ball);
                hoops21Body.position=ball;hoops21BallObject.transform.position=ball;
                if(posed){
                    game.Hoops21Lift(lift,stepIn);
                    var ahead=new Vector3(way.x,0,-way.y);
                    // The shooting hand behind and under the ball, bent back; the other against its side.
                    if(layup){
                        game.Hoops21Arms(ball-Vector3.up*(Hoops21Radius+.02f)-ahead*.07f,1,ball,0);
                        game.Hoops21Palm(true,ahead+Vector3.up*.2f,across,1);          // palm up
                    }else{
                        game.Hoops21Arms(ball-ahead*(Hoops21Radius+.015f)-Vector3.up*.09f+across*.03f,1,ball-across*(Hoops21Radius+.02f)-ahead*.06f-Vector3.up*.05f,1);
                        game.Hoops21Palm(true,Vector3.up+ahead*.25f,-across,1);
                        game.Hoops21Palm(false,Vector3.up*.8f+ahead*.6f,Vector3.up*.6f-ahead*.8f,1);
                    }
                }
                hoops21BallLow=9;
                return;
            }
            // In the air, or with the phone out, the ball is simply held.
            bool phone=game.Events16PhoneUp;
            if(phone||game.Hoops21Airborne){
                var held=phone?Hoops21World(me+way*.08f-side*.27f,game.Hoops21Feet+.98f*size):Hoops21World(me+way*.3f,game.Hoops21Feet+1.15f*size);
                held=Hoops21Eased(3,held);
                hoops21Body.position=held;hoops21BallObject.transform.position=held;
                if(posed){
                    // The right hand has the phone: the left arm keeps the ball on the hip.
                    var ahead=new Vector3(way.x,0,-way.y);
                    if(phone)game.Hoops21Arms(held,0,held-across*.1f,1);
                    else{
                        var back=held-ahead*.07f;
                        game.Hoops21Arms(back+across*(Hoops21Radius+.02f),1,back-across*(Hoops21Radius+.02f),1);
                        game.Hoops21Palm(true,ahead,Vector3.up,1);game.Hoops21Palm(false,ahead,Vector3.up,1);
                    }
                }
                hoops21BallLow=9;
                return;
            }
            // Dribble: one bounce a step when moving, a slow count when standing.
            float stride=game.Hoops21Stride;
            if(posed){
                if(pace>.5f)hoops21Phase+=Mathf.Abs(Mathf.DeltaAngle(hoops21Stride0*Mathf.Rad2Deg,stride*Mathf.Rad2Deg))*Mathf.Deg2Rad;
                else hoops21Phase+=Valley.Dt*Mathf.PI*1.7f;
                hoops21Phase=Mathf.Repeat(hoops21Phase,Mathf.PI*2);
            }
            hoops21Stride0=stride;
            float rise=Mathf.Pow(Mathf.Abs(Mathf.Sin(hoops21Phase)),.75f);
            var spot=Hoops21World(me+way*.36f+side*.27f,ground+Hoops21Radius+rise*size*(pace>2.4f?.78f:.66f));
            spot=Hoops21Eased(1,spot);
            hoops21Body.position=spot;hoops21BallObject.transform.position=spot;
            if(rise<.2f&&hoops21BallLow>=.2f&&posed)Hoops21Thud(spot,2.2f);
            hoops21BallLow=rise;
            if(posed){
                // The hand meets the ball near the top and waits there while it is down.
                var ahead=new Vector3(way.x,0,-way.y);
                var hand=spot+Vector3.up*(Hoops21Radius+.035f)-ahead*.08f;
                hand.y=Mathf.Max(hand.y,ground+.82f*size);
                game.Hoops21Arms(hand,.9f,hand,0);
                game.Hoops21Palm(true,ahead-Vector3.up*.25f,-across,.85f);
            }
        }
    }
}
