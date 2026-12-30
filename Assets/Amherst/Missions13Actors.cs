using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using A13=Amherst.Activities;
using Object=UnityEngine.Object;

// The people, vehicles and things of the activities, and the vehicle the player borrows.
// People use Folk9 bodies with fitted mission clothing and bone-mounted accessories.
// Vehicles use the closest traffic fleet shape.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed class Missions13Body {
            public GameObject root;
            public CastRig rig;
            public Props32Dress.Outfit outfit;
            public Props32Things thing;

            public float clock,wave,yaw45,tilt48;
            public bool candido,stunt;public int female;public Rag10Body doll;
            public readonly List<Material> own=new List<Material>();
        }
        sealed class Missions13Actor {
            public bool here,aboard,arrived,down,snap,settled;
            public A13.Stuff kind;
            public string model="",name="";
            public A13.Order order;
            public Missions13Body body;
            public Vector2 at,target;
            public float facing,endFacing,pace=1,speed,wait,stuck,lift,liftIn,travel,wobble,fallen;
            public Vector3 flung;public string wear;
            public List<Vector2> path;
            public int pathAt,trailAt,shape,paint,id;
            public float driveBest104;
            public Steer79 steer79;
        }
        readonly Missions13Actor[] missions13Actors=new Missions13Actor[A13.Book.MaxActors];
        readonly List<Missions13Actor> missions13Leaving=new List<Missions13Actor>(32);
        Missions13Actor[] missions13Givers;
        readonly Vector2[] missions13Trail=new Vector2[256];
        int missions13TrailCount;
        Transform missions13Root;
        readonly Dictionary<int,Material> missions13Inks=new Dictionary<int,Material>();
        Mesh missions13Cube,missions13Ball,missions13Can;
        float missions13Haste=1,missions13GiverClock;

        // The borrowed vehicle: which actor, its Book kind and the fleet shape drawn over the coupe.
        int missions13LoanActor=-1,missions13LoanKind,missions13LoanShape;
        bool missions13Lent,missions13LoanDone;
        Vector2 missions13Own;
        float missions13OwnHeading;
        readonly List<Renderer> missions13Hidden=new List<Renderer>(64);

        void Missions13ActorsStart(){
            missions13Root=new GameObject("Activity cast").transform;
            for(int k=0;k<missions13Actors.Length;k++)missions13Actors[k]=new Missions13Actor{id=k};
            missions13Givers=new Missions13Actor[missions13Book.Activities.Length];
            missions13Cube=Missions13Shape(PrimitiveType.Cube);
            missions13Ball=Missions13Shape(PrimitiveType.Sphere);
            missions13Can=Missions13Shape(PrimitiveType.Cylinder);
            if(!Valley.Headless)StartCoroutine(Props32WarmCast());
        }
        bool props32Reserving,props32Covered;
        // The joined loading routine can await this while the screen is still dark.
        System.Collections.IEnumerator Props32FinishCast(){
            if(Valley.Headless||!folk9On||folk9Library==null)yield break;
            props32Covered=true;
            try{
                while(missions13Root&&(props32Reserving||props32Dress.Pending)){
                    props32Dress.Step(true);
                    yield return null;
                }
            }finally{props32Covered=false;}
        }
        System.Collections.IEnumerator Props32WarmCast(){
            props32Reserving=true;
            try{
                foreach(int step in Props32ReserveCast())yield return null;
            }finally{props32Reserving=false;}
            while(missions13Root&&props32Dress.Pending){
                props32Dress.Step(props32Covered);
                yield return null;
            }
        }
        IEnumerable<int> Props32ReserveCast(){
            while(missions13Root&&(!folk9On||folk9Library==null))yield return 0;
            if(!missions13Root)yield break;
            // Prepare the disguises before the player meets the cast.
            var travelerPrefab=People20Traveler(3);
            if(travelerPrefab&&travelerPrefab.TryGetComponent(out People20Rig travelerRig)){
                props32Dress.Measure(travelerRig.skin);
                props32Dress.Reserve(travelerRig.skin,Props32Dress.Fabric("vest"));
                props32Dress.Reserve(travelerRig.skin,Props32Dress.Fabric("judge_sash"));
                props32Dress.Reserve(travelerRig.skin,Props32Dress.Fabric("man_cardigan"));
            }
            int standIn=Missions13Hash("candido");
            int doubleIndex=People20Body(standIn/2,Missions13Woman("man_cardigan",standIn));
            var stunt=folk9Prefabs[doubleIndex];
            if(stunt&&stunt.TryGetComponent(out People20Rig stuntRig)){
                props32Dress.Reserve(stuntRig.skin,Props32Dress.Fabric("judge_sash"));
                props32Dress.Measure(stuntRig.skin);
            }
            foreach(var person in missions13Book.People){
                int fabric=Props32Dress.Fabric(person.Look);
                if(fabric<0&&Props32Dress.Hat(person.Look)==null)continue;
                int hash=Missions13Hash(person.Id);
                int index=People20Body(hash/2,Missions13Woman(person.Look,hash));
                var prefab=folk9Prefabs[index];
                if(!prefab||!prefab.TryGetComponent(out People20Rig rig))continue;
                var skin=rig.skin;
                if(fabric>=0)props32Dress.Reserve(skin,fabric);
                if(Props32Dress.Hat(person.Look)!=null)props32Dress.Measure(skin);
                props32Dress.Step(props32Covered);
                yield return 0;
                if(!missions13Root)yield break;
            }
            // Marge can use any civilian body. These are shared with mission vests.
            foreach(var prefab in folk9Prefabs){
                if(!missions13Root)yield break;
                if(!prefab)continue;
                var person=prefab.GetComponent<People20Rig>();
                if(!person)continue;
                props32Dress.Reserve(person.skin,Props32Dress.Fabric("vest"));
                props32Dress.Measure(person.skin);
                props32Dress.Step(props32Covered);
                yield return 0;
            }
        }
        static int Missions13Hash(string who){
            int hash=0;foreach(char c in who)hash=hash*31+c;return hash&int.MaxValue;
        }
        static bool Missions13Woman(string look,int hash)=>
            look.StartsWith("old_woman",StringComparison.Ordinal)||look=="teacher_whistle"||look=="professor_tweed"||look=="farmer_hat"||
            !look.StartsWith("old_man",StringComparison.Ordinal)&&!look.StartsWith("man_",StringComparison.Ordinal)&&!look.StartsWith("cook",StringComparison.Ordinal)&&
            look!="driver_cap"&&look!="pumpkin_suit"&&(hash&1)==0;
        static Mesh Missions13Shape(PrimitiveType type){
            var made=GameObject.CreatePrimitive(type);
            var mesh=made.GetComponent<MeshFilter>().sharedMesh;
            made.GetComponent<Collider>().enabled=false;
            Object.Destroy(made);
            return mesh;
        }
        Material Missions13Ink(Color c,bool glow=false){
            var c32=(Color32)c;
            int key=c32.r|c32.g<<8|c32.b<<16|(glow?1:0)<<24;
            if(missions13Inks.TryGetValue(key,out var m))return m;
            m=Valley.NewMaterial(glow?"LitEmissive":"Lit");
            m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",.2f);
            if(glow)LitGlow.Set(m,c*900);
            missions13Inks[key]=m;return m;
        }
        // One block of a thing or a piece of clothing, in its parent's own metres.
        Transform Missions13Part(Transform parent,Mesh mesh,Vector3 at,Vector3 size,Color c,bool glow=false,Vector3 turn=default){
            var part=new GameObject("part");
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.AddComponent<MeshRenderer>().Unbounced().sharedMaterial=Missions13Ink(c,glow);
            var t=part.transform;
            t.SetParent(parent,false);t.localPosition=at;t.localScale=size;t.localRotation=Quaternion.Euler(turn);
            return t;
        }

        static readonly Color missions13Straw=new Color(.72f,.56f,.22f),missions13White=new Color(.82f,.82f,.78f),
            missions13Dark=new Color(.05f,.05f,.07f),missions13Orange=new Color(.85f,.3f,.03f),missions13Wood=new Color(.3f,.17f,.07f),
            missions13Red=new Color(.45f,.04f,.04f),missions13GoldLeaf=new Color(.95f,.68f,.15f);

        Missions13Body Missions13Person(string look,string who,string wear=null){
            var body=new Missions13Body{root=new GameObject("Activity "+look)};
            body.root.transform.SetParent(missions13Root,false);
            var t=body.root.transform;
            if(look=="goose"){
                body.outfit=props32Dress.Goose(t);
                return body;
            }
            if(who=="candido"&&travelers.Length>3){
                if(!Missions13PlayerIsCandido()){
                    // The same man the player can be.
                    body.candido=true;
                    body.rig=new CastRig(3,t);body.rig.body.gameObject.SetActive(true);
                    body.rig.idle.Apply(0);
                    if(string.IsNullOrEmpty(wear))body.outfit=props32Dress.Put(body.rig,look);
                    Missions13Wear13(body,wear);
                    return body;
                }
                body.stunt=true;wear="wig";
            }
            int hash=Missions13Hash(who);
            bool woman=Missions13Woman(look,hash);
            if(folk9On&&folk9Library!=null){
                int rig=People20Body(hash/2,woman);
                body.rig=new CastRig(folk9Prefabs[rig],t,rig);body.female=folk9Female[rig];
                body.rig.body.gameObject.SetActive(true);
                body.rig.person.Wear(Mathf.Abs(hash/3)%People20Rig.Outfits);
                Missions13Pose(body,0,false,0,false);
                if(string.IsNullOrEmpty(wear))
                    Missions13Dress(body,look);
                Missions13Wear13(body,wear);
            }else{
                Missions13Part(t,missions13Can,new Vector3(0,.75f,0),new Vector3(.42f,.75f,.3f),Color.HSVToRGB(hash%100/100f,.6f,.45f));
                Missions13Part(t,missions13Ball,new Vector3(0,1.65f,0),new Vector3(.25f,.28f,.25f),new Color(.5f,.3f,.2f));
            }
            return body;
        }
        void Missions13Dress(Missions13Body body,string look){
            body.outfit=props32Dress.Put(body.rig,look);
        }
        Missions13Body Missions13Thing(string model){
            var ours=Heist29Thing(model);if(ours!=null)return ours;
            var body=new Missions13Body{root=new GameObject("Activity "+model)};
            var t=body.root.transform;t.SetParent(missions13Root,false);
            void Box(float x,float y,float z,float w,float h,float d,Color c,bool glow=false)=>Missions13Part(t,missions13Cube,new Vector3(x,y,z),new Vector3(w,h,d),c,glow);
            switch(model){
                case "couch":
                    Box(0,.3f,0,2.1f,.34f,.9f,missions13Red);Box(0,.72f,-.34f,2.1f,.55f,.22f,missions13Red);
                    Box(-.96f,.56f,0,.2f,.3f,.9f,missions13Wood);Box(.96f,.56f,0,.2f,.3f,.9f,missions13Wood);break;
                case "giant_pumpkin":Props32Pumpkin(body);break;
                case "tin_box":Box(0,.11f,0,.4f,.22f,.28f,new Color(.3f,.34f,.38f));break;
                case "golden_spoon":
                    Missions13Part(t,missions13Cube,new Vector3(0,.6f,0),new Vector3(.05f,.6f,.03f),missions13GoldLeaf,true);
                    Missions13Part(t,missions13Ball,new Vector3(0,1,0),new Vector3(.18f,.26f,.08f),missions13GoldLeaf,true);break;
                case "long_table":
                    Box(0,.75f,0,1.1f,.07f,7,missions13White);
                    for(int i=-1;i<=1;i++){Box(-.45f,.37f,i*3.2f,.09f,.74f,.09f,missions13Wood);Box(.45f,.37f,i*3.2f,.09f,.74f,.09f,missions13Wood);}
                    break;
                case "lantern_lit":
                    Box(0,.6f,0,.07f,1.2f,.07f,missions13Dark);Box(0,1.35f,0,.24f,.3f,.24f,missions13Straw,true);Box(0,1.53f,0,.3f,.06f,.3f,missions13Dark);break;
                case "paper_stack":for(int i=0;i<5;i++)Box(i%2*.02f,.02f+i*.04f,0,.3f,.035f,.42f,missions13White);break;
                case "board_stack":for(int i=0;i<4;i++)Box(i%2*.05f,.05f+i*.09f,0,.7f,.07f,2.4f,missions13Wood);break;
                case "cart":
                    var chrome=new Color(.45f,.48f,.52f);
                    Box(0,.72f,0,.56f,.05f,.86f,chrome);Box(-.27f,.9f,0,.03f,.34f,.86f,chrome);Box(.27f,.9f,0,.03f,.34f,.86f,chrome);
                    Box(0,.9f,.42f,.56f,.34f,.03f,chrome);Box(0,1.1f,-.48f,.58f,.05f,.05f,missions13Red);
                    for(int i=0;i<4;i++){Box((i%2)*.5f-.25f,.38f,(i/2)*.72f-.36f,.03f,.68f,.03f,chrome);Box((i%2)*.5f-.25f,.06f,(i/2)*.72f-.36f,.07f,.11f,.11f,missions13Dark);}break;
                case "garment_bag":Box(0,1,0,.55f,1.15f,.1f,missions13Dark);Box(0,1.64f,0,.04f,.14f,.04f,missions13White);break;
                case "lawn_chair":
                    Box(0,.42f,0,.6f,.05f,.55f,new Color(.05f,.4f,.3f));Box(0,.75f,-.28f,.6f,.6f,.05f,new Color(.05f,.4f,.3f));
                    for(int i=0;i<4;i++)Box((i%2)*.54f-.27f,.21f,(i/2)*.5f-.25f,.04f,.42f,.04f,missions13White);break;
                case "boombox":Box(0,.16f,0,.62f,.3f,.2f,missions13Dark);Box(-.18f,.16f,.11f,.18f,.18f,.02f,missions13White);Box(.18f,.16f,.11f,.18f,.18f,.02f,missions13White);break;
                case "billboard":
                    Box(-1.1f,.8f,0,.12f,1.6f,.12f,missions13Wood);Box(1.1f,.8f,0,.12f,1.6f,.12f,missions13Wood);
                    Box(0,2.1f,0,2.9f,1.4f,.1f,missions13White);Box(0,2.35f,.06f,2.3f,.22f,.02f,missions13Red);Box(0,1.9f,.06f,1.7f,.14f,.02f,missions13Dark);break;
                case "snack_table":
                    Box(0,.74f,0,2.4f,.07f,1,missions13White);
                    for(int i=0;i<4;i++)Box((i%2)*2.2f-1.1f,.37f,(i/2)*.8f-.4f,.08f,.74f,.08f,missions13Wood);
                    for(int i=0;i<10;i++)Box(i*.21f-.95f,.82f,(i%3)*.2f-.2f,.12f,.08f,.12f,missions13Straw);break;
                case "cracker_box":Box(0,.2f,0,.3f,.4f,.12f,missions13Red);break;
                case "fireworks":for(int i=0;i<9;i++)Box((i%3)*.14f-.14f,.3f,(i/3)*.14f-.14f,.09f,.6f,.09f,i%2==0?missions13Red:missions13GoldLeaf);break;
                case "boards_laid":Box(-.7f,.03f,0,.4f,.05f,2.4f,missions13Wood);Box(.7f,.03f,0,.4f,.05f,2.4f,missions13Wood);break;
                default:Box(0,.3f,0,.6f,.6f,.6f,missions13Wood);break;
            }
            return body;
        }
        void Missions13Destroy(Missions13Body body){
            if(body==null)return;
            Missions13Forget(body);
            foreach(var m in body.own)Object.Destroy(m);
            if(body.root)Object.Destroy(body.root);
        }
        // Rest, walk, or talk with the hands.
        void Missions13Pose(Missions13Body body,float speed,bool talking,float dt,bool stands=true){
            var rig=body.rig;
            if(rig==null)return;
            if(!stands||body.doll!=null){
                rig.steps48.Clear48();
                if(dt==0&&body.doll==null)rig.idle.Apply(0);
                return;
            }
            body.clock+=dt;
            var set=folk9Library.sets[rig.person.female?1:0];
            FolkSteps48(rig,body.clock,dt,speed,set[talking?"gestic_talk_neutral_01":"idle_neutral_01"]);
            body.outfit?.Hold(rig);
            // Candido talks with his whole head.
            if(body.candido&&talking)rig.head.localRotation*=Quaternion.Euler(Mathf.Sin(body.clock*7)*6,Mathf.Sin(body.clock*3.1f)*9,0);
        }

        // ---------------------------------------------------------------- orders
        static int Missions13ShapeOf(string model)=>model=="bus"?Cars18.BoxTruck:model=="pickup"||model=="van"?3:model=="suv"?5:model=="hatchback"?2:model=="roadster"?1:0;
        bool Missions13Free(Vector2 p)=>!town.Blocked(p,.3f)&&!town.InBuilding(p);
        Vector2 Missions13Spot(Vector2 p){
            if(Missions13Free(p))return p;
            for(float r=.7f;r<=2.1f;r+=.7f)for(int i=0;i<8;i++){
                var q=p+WorldData.Direction(i*Mathf.PI/4)*r;
                if(Missions13Free(q))return q;
            }
            return p;
        }
        void Missions13Create(Missions13Actor a,A13.ActorDef def,Vector2 at,float facing){
            Missions13Destroy(a.body);a.body=null;a.wobble=a.fallen=0;a.flung=default;a.wear=def.Wear;
            // A checkpoint replaces the actor in place. Retaining a burning copy here would destroy the replacement.
            if(def.Is==A13.Stuff.Vehicle&&!coop16Client)Wreck31Forget(Wreck31Job(a.id));
            a.kind=def.Is;a.model=def.Model;a.here=true;a.aboard=a.arrived=a.down=false;a.path=null;a.liftIn=0;a.travel=0;a.speed=0;a.order=A13.Order.Stand;
            a.steer79=default;a.wait=0;
            a.name=def.Who>=0?missions13Book.People[def.Who].Name:"";
            a.facing=a.endFacing=facing;
            a.at=a.target=def.Is==A13.Stuff.Vehicle?at:Missions13Spot(at);
            a.settled=town.Tile(at)!=null;
            if(def.Is==A13.Stuff.Person)a.body=Missions13Person(def.Model,missions13Book.People[def.Who].Id,def.Wear);
            else if(def.Is==A13.Stuff.Thing)a.body=Missions13Thing(def.Model);
            else if(a.model=="bicycle")Bike29Spawn(a);
            else{a.shape=Missions13ShapeOf(def.Model);a.paint=(a.id*5+a.shape*3+1)%12;}
        }
        void Missions13Order(int k,A13.ActorDef def,A13.Told told){
            var a=missions13Actors[k];
            if(told.Order==A13.Order.Gone)return;
            var goal=new Vector2(told.X,told.Y);
            float facing=told.Heading*Mathf.Deg2Rad;
            if(!a.here)Missions13Create(a,def,goal,facing);
            var was=a.order;a.order=told.Order;a.pace=told.Pace;a.arrived=false;a.path=null;a.stuck=0;a.wait=0;a.wobble=a.fallen=0;a.flung=default;
            switch(told.Order){
                case A13.Order.Stand:
                    a.endFacing=facing;
                    if((was==A13.Order.Ride||A13.Engine.Perched(was))&&a.aboard){a.aboard=false;a.at=Coop16Out(a);}
                    if(told.Place>=0){
                        a.target=a.kind==A13.Stuff.Vehicle?goal:Missions13Spot(goal);
                        a.settled=town.Tile(goal)!=null;
                        // Rufus is already waiting in Hadley when the rider passes the last gate.
                        if(a.kind!=A13.Stuff.Person || missions13.Now.Id=="railtrail" && missions13Book.Places[told.Place].Id=="trail_end"){
                            a.at=a.target;a.facing=facing;a.liftIn=0;
                        }
                    }else a.target=a.at;
                    break;
                case A13.Order.Walk:{
                    var path=new List<Vector2>();
                    if(told.Way>=0){var points=missions13Book.Ways[told.Way].Points;for(int i=0;i+1<points.Length;i+=2)path.Add(new Vector2(points[i],points[i+1]));}
                    else if(told.Place>=0){var p=missions13Book.Places[told.Place];path.Add(Missions13Kerb(p));}
                    a.path=path;a.pathAt=0;
                }break;
                case A13.Order.Drive:{
                    var p=missions13Book.Places[told.Place];var end=new Vector2(p.StandX,p.StandY);
                    var path=RouteBetween(a.at,end);path.Add(end);
                    a.path=path;a.pathAt=0;
                    a.driveBest104=float.PositiveInfinity;
                }break;
                case A13.Order.Follow:
                    a.trailAt=Mathf.Max(0,missions13TrailCount-1);break;
                case A13.Order.Push:{
                    var p=missions13Book.Places[told.Place];var end=new Vector2(p.StandX,p.StandY);
                    var path=RouteBetween(a.at,end);path.Add(end);
                    a.path=path;a.pathAt=0;
                }break;
            }
        }
        void Missions13PutActor(in A13.Event e){
            var a=missions13Actors[e.A];
            Missions13Create(a,missions13.Now.Actors[e.A],new Vector2(e.X,e.Y),e.Heading*Mathf.Deg2Rad);
            a.at=a.target=new Vector2(e.X,e.Y);
            a.aboard=e.B==1;
            a.order=a.aboard?missions13.Cast[e.A].Order:A13.Order.Stand;
        }
        void Missions13Release(int k){
            var a=missions13Actors[k];
            if(!a.here)return;
            if(k==missions13LoanActor){missions13LoanDone=true;return;}
            a.here=false;
            if(a.model=="bicycle"){
                // Hand the mission's last pose and any continuing rider back to free roam.
                int rider=coop16On&&Coop29Host?Coop16LoanHolder(k):-1;
                Bike29Actor=-1;
                if(coop16On&&Coop29Host)Coop29SetMount(Coop29Cycle,rider,a.at,a.facing);
                return;
            }
            if(a.kind==A13.Stuff.Thing||a.aboard&&a.kind!=A13.Stuff.Person||a.kind==A13.Stuff.Vehicle&&Wreck31Dead(Wreck31Job(k))){Missions13Destroy(a.body);a.body=null;return;}
            // People walk off; they and vehicles go once nobody is looking.
            if(a.aboard){a.at=Coop16Out(a);a.aboard=false;}
            var left=new Missions13Actor{id=a.id+16,kind=a.kind,model=a.model,name=a.name,at=a.at,facing=a.facing,body=a.body,shape=a.shape,paint=a.paint,travel=a.travel,wait=0};
            a.body=null;
            missions13Leaving.Add(left);
        }
        Vector2 Missions13Door(){
            var at=walking?parked:player;
            if(MissionBus56)at+=WorldData.Direction(walking?parkedHeading:heading)*1.30f;
            var side=WorldData.Direction((walking?parkedHeading:heading)+Mathf.PI*.5f)*1.5f;
            return town.Blocked(at+side,.3f)?at-side:at+side;
        }

        // ---------------------------------------------------------------- what the engine hears
        void Missions13Report(){
            var w=missions13.In;
            for(int k=0;k<missions13.CastCount;k++){
                var a=missions13Actors[k];
                if(!a.here){w.Actors[k]=default;continue;}
                var at=a.at;float facing=a.facing;
                // From a friend's seat nothing is left behind, and nothing is delivered either.
                if(k==Bike29Loan){at=player;facing=heading;}
                else if(k==missions13LoanActor&&street13Other){at=street13OwnMap;facing=street13OwnHeading;}
                else if(k==missions13LoanActor){at=aboard14?player:walking?parked:player;facing=walking?parkedHeading:heading;}
                else if(a.aboard){at=walking&&!aboard14?parked:player;}
                Coop16ActorAt(k,a,ref at,ref facing);
                w.Actors[k]=new A13.Seen{Here=true,Aboard=a.aboard&&!aboard14,Arrived=a.arrived,Down=a.down||a.kind==A13.Stuff.Vehicle&&Wreck31Dead(Wreck31Job(k)),X=at.x,Y=at.y,Heading=facing*Mathf.Rad2Deg};
            }
        }
        // The person close enough to speak to.
        int Missions13Listener(){
            if(missions13.State!=A13.State.Running||aboard14)return -1;
            // Whoever the step wants spoken to comes before whoever merely stands nearer.
            foreach(var c in missions13.Now.Steps[missions13.StepIndex].Need){
                if(c.Is!=A13.Is.Talk)continue;
                var a=missions13Actors[c.Actor];
                if(a.here&&!a.aboard&&Vector2.Distance(player,a.at)<=4)return c.Actor;
            }
            int best=-1;float near=4;
            for(int k=0;k<missions13.CastCount;k++){
                var a=missions13Actors[k];
                if(!a.here||a.aboard||a.kind!=A13.Stuff.Person)continue;
                float d=Vector2.Distance(player,a.at);
                if(d<=near){near=d;best=k;}
            }
            return best;
        }

        // ---------------------------------------------------------------- movement
        void Missions13ActorsTick(float dt){
            props32Dress.Step(props32Covered);
            // Where the player has driven, for those who follow.
            var lead=Coop16Lead(out bool drives);
            if(drives&&(missions13TrailCount==0||(lead-missions13Trail[(missions13TrailCount-1)&255]).sqrMagnitude>4)){
                missions13Trail[missions13TrailCount&255]=lead;missions13TrailCount++;
            }
            for(int k=0;k<missions13.CastCount;k++){
                var a=missions13Actors[k];
                if(!a.here)continue;
                Missions13Act(a,k,dt);
                Missions13Show(a,dt);
            }
            for(int i=missions13Leaving.Count-1;i>=0;i--){
                var a=missions13Leaving[i];a.wait+=dt;
                if(Cine132Active&&a.body==cine132Body)continue;
                float far=Vector2.Distance(a.at,player);
                if(a.kind==A13.Stuff.Person&&a.wait<14){
                    var away=a.at-player;a.speed=1.4f;
                    var step=a.at+(away.sqrMagnitude<.1f?Vector2.right:away.normalized)*a.speed*dt;
                    if(Missions13Free(step)){a.at=step;a.facing=WorldData.Heading(away);}else a.speed=0;
                }else a.speed=0;
                bool seen=far<90&&Valley.Visible(data.World(a.at,1),2.5f);
                if(!seen&&(far>12||a.wait>2)||far>150||a.wait>40){Missions13Destroy(a.body);missions13Leaving.RemoveAt(i);continue;}
                Missions13Show(a,dt);
            }
            Missions13GiversTick(dt);
        }
        void Missions13Act(Missions13Actor a,int k,float dt){
            if(k==missions13LoanActor){
                a.at=street13Other?street13OwnMap:walking?parked:player;
                a.facing=street13Other?street13OwnHeading:walking?parkedHeading:heading;
                return;
            }
            if(Coop16Act(a,k,dt))return;
            if(a.model=="bicycle"){
                if(!coop16ServerOn){a.at=Bike29At;a.facing=Bike29Bearing;a.speed=Bike29Riding?Bike29Core.Speed:0;}
                return;
            }
            a.speed=0;
            if(A13.Engine.Perched(a.order)){Missions13Mounted(a,k,dt);return;}
            // Struck by a player's car. A thing falls over, and that counts.
            if(a.kind!=A13.Stuff.Vehicle&&!a.aboard&&!a.down&&!Heist29Passes(a))Missions13Struck(a);
            if(a.down)return;
            if(Heist29Turns(a,k,dt))return;
            // Placed where nothing was loaded yet: nothing could say whether that was inside a wall. Ask again.
            if(!a.settled&&a.order==A13.Order.Stand&&a.kind!=A13.Stuff.Vehicle&&town.Tile(a.target)!=null){
                bool there=a.at==a.target;
                a.target=Missions13Spot(a.target);if(there)a.at=a.target;
                a.settled=true;a.liftIn=0;
            }
            switch(a.order){
                case A13.Order.Stand:
                    if(a.kind==A13.Stuff.Person&&(a.target-a.at).sqrMagnitude>.3f){
                        if(Missions13Walk(a,a.target,1.5f,dt))a.facing=a.endFacing;
                    }else if(a.kind==A13.Stuff.Person){
                        // Turn to whoever is close.
                        var v=player-a.at;
                        float want=v.sqrMagnitude<36&&v.sqrMagnitude>.2f?WorldData.Heading(v):a.endFacing;
                        a.facing+=Mathf.Clamp(Angle(a.facing,want),-3*dt,3*dt);
                    }
                    break;
                case A13.Order.Ride:{
                    if(a.aboard){a.at=walking&&!aboard14?parked:player;break;}
                    if(aboard14)break;
                    var car2=walking?parked:player;
                    if((walking||Mathf.Abs(speed)<1)&&(car2-a.at).sqrMagnitude<60*60){
                        a.wait+=dt;
                        var door=Missions13Door();
                        bool there=Missions13Walk(a,door,1.7f,dt);
                        if(there||(a.at-car2).sqrMagnitude<6||a.wait>20/missions13Haste){a.aboard=true;a.at=car2;}
                    }
                }break;
                case A13.Order.Walk:
                    if(a.arrived||a.path==null)break;
                    if(a.pathAt>=a.path.Count){a.arrived=true;break;}
                    if(Missions13Walk(a,a.path[a.pathAt],1.5f*a.pace,dt))a.pathAt++;
                    break;
                case A13.Order.Drive:
                    if(a.arrived||a.path==null)break;
                    Missions13DriveAlong(a,dt);
                    break;
                case A13.Order.Push:Missions13Pushed(a,dt);break;
                case A13.Order.Follow:{
                    float behind=Vector2.Distance(a.at,player);
                    if(a.kind==A13.Stuff.Person){if(behind>2.5f)Missions13Walk(a,player,behind>12?3.5f:1.6f,dt);break;}
                    a.trailAt=Mathf.Clamp(a.trailAt,Mathf.Max(0,missions13TrailCount-255),Mathf.Max(0,missions13TrailCount-1));
                    var next=missions13TrailCount>0?missions13Trail[a.trailAt&255]:player;
                    float lead=Mathf.Clamp(4+a.wait*.5f,4,12);
                    while((next-a.at).sqrMagnitude<lead*lead&&a.trailAt<missions13TrailCount-1){a.trailAt++;next=missions13Trail[a.trailAt&255];}
                    Missions13Roll(a,next,Mathf.Clamp((behind-10)*.8f,0,15.2f),dt);
                }break;
            }
        }
        // By anybody at a wheel. The arm is not solid: it is struck at any speed, or a truck would pass through it.
        void Missions13Struck(Missions13Actor a){
            if(a.kind==A13.Stuff.Person&&Cine132ProtectedCast(a))return;
            bool arm=a.model=="arm";
            float fast=arm?.3f:4,side=arm?2.2f:1.3f;
            for(int id=0;id<(coop16On?coop16Guests.Length:1);id++){
                // A bicycle knocks nobody down: a racer may cross the finish at full speed.
                if(!Coop16Read(id,out var who)||who.vehicle==Bike29Type||!who.driving||who.speed<=fast)continue;
                var v=a.at-who.map;var f=WorldData.Direction(who.heading);
                if(Mathf.Abs(Vector2.Dot(v,f))>=2.6f||Mathf.Abs(v.x*f.y-v.y*f.x)>=side)continue;
                a.down=true;
#if AMHERST_TESTS
                if(missions13ProbeId.Length!=0)Missions13Note($"down {a.id} {a.name} {a.model} at {a.at}, driver {id} vehicle {who.vehicle} at {who.map} speed {who.speed:F2} m/s");
#endif
                if(a.kind==A13.Stuff.Thing){a.arrived=true;if(!Heist29Quiet(a.model))Missions13Bang(data.World(a.at,a.lift),false);}
                return;
            }
        }
        // One stretch on foot; true when there. Steps round what is in the way.
        bool Missions13Walk(Missions13Actor a,Vector2 to,float pace,float dt){
            var v=to-a.at;float left=v.magnitude;
            if(left<.35f)return true;
            pace*=missions13Haste;
            float step=Mathf.Min(left,pace*dt),want=WorldData.Heading(v);
            for(int i=0;i<5;i++){
                float turn=want+(i==0?0:(i+1)/2*((i&1)==1?.8f:-.8f));
                var next=a.at+WorldData.Direction(turn)*step;
                // Authored ways are trusted; so is anyone long stuck.
                if(a.order==A13.Order.Walk||a.stuck>4||Missions13Free(next)){
                    a.at=next;a.facing+=Mathf.Clamp(Angle(a.facing,turn),-8*dt,8*dt);a.speed=pace;
                    a.stuck=i==0?Mathf.Max(0,a.stuck-dt):a.stuck+dt;
                    return false;
                }
            }
            a.stuck+=dt;return false;
        }
        // Keep the wheels and body together if the bumper meets a building.
        internal void DriveRoad79(ref Steer79 steer,ref Vector2 at,ref Vector2 forward,ref float pace,
            Vector2 target,float want,int shape,float dt,Wreck31Damage damage=null){
            var next=at;
            var way=forward;
            var was=steer;
            steer.Drive79(ref next,ref way,ref pace,target,want,shape,dt,this,damage);
            if(next==at)return;
            var body=Cars18.Body(shape);
            float sign=Mathf.Sign(Vector2.Dot(next-at,forward));
            var bumper=next+way*(sign*body.length);
            var side=new Vector2(-way.y,way.x)*(body.width*.9f);
            if(town.InBuilding(bumper)||town.InBuilding(bumper+side)||town.InBuilding(bumper-side)){
                steer=was;pace=0;
                if(sign>0)steer.Block79(at);
                else {steer.Forward86();}
                return;
            }
            at=next;forward=way;
        }
        void Missions13Roll(Missions13Actor a,Vector2 to,float want,float dt){
            var forward=WorldData.Direction(a.facing);
            if(want<=0&&a.steer79.phase79!=0)a.steer79=new Steer79{wheel79=a.steer79.wheel79};
            float before=a.steer79.travel79;
            DriveRoad79(ref a.steer79,ref a.at,ref forward,ref a.wait,to,want,a.shape,dt,Wreck31At(Wreck31Job(a.id)));
            a.facing=WorldData.Heading(forward);
            a.travel+=a.steer79.travel79-before;
            a.speed=a.wait;
        }
        bool Missions13InLane104(Vector2 at,Vector2 forward){
            int seats=coop16On?coop16Guests.Length:1;
            for(int i=0;i<seats;i++){
                if(!Coop16Read(i,out var who))continue;
                var ahead=who.map-at;
                if(ahead.sqrMagnitude<100&&Vector2.Dot(ahead,forward)>0&&Mathf.Abs(ahead.x*forward.y-ahead.y*forward.x)<2)return true;
            }
            return false;
        }
        // A rival's arrival loses the race. Only a required stop can finish early.
        bool Missions13NeedsStop104(int actor){
            if(missions13.State!=A13.State.Running)return false;
            foreach(var c in missions13.Now.Steps[missions13.StepIndex].Need)
                if(c.Is==A13.Is.Arrived&&!c.Not&&c.Actor==actor)return true;
            return false;
        }
        // Along the road route at about the limit, slower for corners, never through the player.
        void Missions13DriveAlong(Missions13Actor a,float dt){
            float lead=Mathf.Clamp(4+a.wait*.55f,4,12);
            int previous=a.pathAt;
            while(a.pathAt<a.path.Count&&(a.path[a.pathAt]-a.at).sqrMagnitude<(a.pathAt+1==a.path.Count?4:lead*lead))a.pathAt++;
            if(a.pathAt>=a.path.Count){a.arrived=true;a.wait=0;return;}
            var next=a.path[a.pathAt];
            float distance=Vector2.Distance(next,a.at);
            bool yields=Missions13InLane104(a.at,WorldData.Direction(a.facing));
            // Close to its place a held-up car counts as there. Farther out it waits for whoever stands
            // in front of it, and only something it cannot get past ends the drive.
            bool close=(a.path[a.path.Count-1]-a.at).sqrMagnitude<45*45;
            // Backing up and trying the same turn again doesn't count as progress.
            if(previous!=a.pathAt||distance<=a.driveBest104-1){
                a.driveBest104=distance;a.stuck=0;
            }else if(yields&&!close)a.stuck=0;
            else if((a.stuck+=dt)>=(close?5:30)&&Missions13NeedsStop104(a.id)){
                a.arrived=true;a.wait=0;return;
            }
            float bend=Mathf.Abs(Angle(a.facing,WorldData.Heading(next-a.at)));
            float want=13.4f*a.pace*(bend>.5f?.45f:1)*missions13Haste;
            if(a.pathAt+1==a.path.Count)want=Mathf.Min(want,Mathf.Sqrt(10*Mathf.Max(0,distance-1.5f)));
            if(yields)want=0;
            Missions13Roll(a,next,want,dt);
        }
        void Missions13Show(Missions13Actor a,float dt){
            if(Cine132Active&&a.body==cine132Body)return;
            a.liftIn-=dt;
            if(a.liftIn<=0&&(a.at-player).sqrMagnitude<220*220){
                a.lift=StandingPoint(a.at).y-data.Height(a.at);
                a.liftIn=a.speed>0?.4f:4;
            }
            if(a.body==null)return;
            // The player became Candido, or stopped being him.
            if((a.body.candido||a.body.stunt)&&a.body.candido==Missions13PlayerIsCandido()){
                Missions13Destroy(a.body);a.body=Missions13Person("man_cardigan","candido",a.wear);
            }
            if(a.down||a.fallen>0||a.body.doll!=null)a.body.rig?.steps48.Clear48();
            if(Missions13ShowRider(a,dt)){
                float riderDistance=(a.body.root.transform.position-Valley.CamPos).sqrMagnitude;
                a.body.outfit?.Show(riderDistance);
                a.body.thing?.Show(riderDistance);
                return;
            }
            var root=a.body.root;
            bool near=!a.aboard&&(a.at-player).sqrMagnitude<170*170;
            if(root.activeSelf!=near)root.SetActive(near);
            if(!near){a.body.rig?.steps48.Clear48();return;}
            var at=data.World(a.at,a.lift);
            var turn=Quaternion.Euler(0,a.facing*Mathf.Rad2Deg,0);
            if(a.kind==A13.Stuff.Person){
                float tilt=a.down||a.fallen>2?-88:0;
                a.body.tilt48=InView48(at)?Mathf.MoveTowards(a.body.tilt48,tilt,360*dt):tilt;
                turn*=Quaternion.Euler(a.body.tilt48,0,0);
            }
            root.transform.SetPositionAndRotation(at,turn);
            float distance=(at-Valley.CamPos).sqrMagnitude;
            a.body.outfit?.Show(distance);
            a.body.thing?.Show(distance);

            if(a.kind==A13.Stuff.Person&&distance<90*90)
                Missions13Pose(a.body,a.down?0:a.speed,a.name.Length>0&&Missions13Speaking(a.name),dt,!a.down&&a.fallen<=0&&a.body.tilt48==0);
        }

        // The givers wait at their start points between activities.
        void Missions13GiversTick(float dt){
            missions13GiverClock-=dt;
            if(missions13GiverClock<=0){
                missions13GiverClock=.5f;
                for(int i=0;i<missions13Givers.Length;i++){
                    var a=missions13Givers[i];
                    bool want=missions13HasStart[i]&&Missions13Waiting(i)&&(missions13Starts[i]-player).sqrMagnitude<150*150;
                    // Two activities of one giver at one spot share the body.
                    for(int j=0;j<i&&want;j++)if(missions13Givers[j]!=null&&(missions13Starts[j]-missions13Starts[i]).sqrMagnitude<4)want=false;
                    if(want&&a==null){
                        var def=missions13Book.Activities[i];var person=missions13Book.People[def.Giver];
                        var at=Missions13Spot(missions13Starts[i]);
                        missions13Givers[i]=new Missions13Actor{kind=A13.Stuff.Person,here=true,at=at,target=at,name=person.Name,body=Missions13Person(person.Look,person.Id),id=16+i,order=A13.Order.Stand};
                    }else if(!want&&a!=null){Missions13Destroy(a.body);missions13Givers[i]=null;}
                }
            }
            for(int i=0;i<missions13Givers.Length;i++){
                var a=missions13Givers[i];
                if(a==null)continue;
                var v=player-a.at;
                if(v.sqrMagnitude<18*18&&v.sqrMagnitude>.2f)a.facing+=Mathf.Clamp(Angle(a.facing,WorldData.Heading(v)),-3*dt,3*dt);
                Missions13Show(a,dt);
                if(a.body==null)continue;
                Greet45(a,v,dt);
            }
        }
        void Missions13ClearGivers(){
            for(int i=0;i<missions13Givers.Length;i++)if(missions13Givers[i]!=null){Missions13Destroy(missions13Givers[i].body);missions13Givers[i]=null;}
            missions13GiverClock=0;
        }

        // ---------------------------------------------------------------- vehicles on the road
        bool MissionBus56=>missions13LoanActor>=0&&missions13LoanShape==Cars18.BoxTruck;
        float missionDoor56;
        // The shuttle shares a truck chassis but belongs to the service fleet.
        void MissionBuses56(float dt){
            if(missions13==null)return;
            if(MissionBus56&&car){
                var bus=missions13Actors[missions13LoanActor];
                bool away=walking||street13Other;
                if(!away)bus.travel+=speed*dt;
                missionDoor56=Mathf.MoveTowards(missionDoor56,away||Mathf.Abs(speed)<.6f?1:0,1.25f*dt);
                vehicles22.Add(-56,(int)Job22.Bus,LoanPose58(),bus.travel,missionDoor56,away?0:steering*22*Mathf.Deg2Rad);
            }
            for(int k=0;k<missions13.CastCount;k++){
                var a=missions13Actors[k];
                if(a.here&&a.model=="bus"&&k!=missions13LoanActor&&!Coop16Loaned(k))MissionParkedBus56(a,-56);
            }
            for(int i=0;i<missions13Leaving.Count;i++){
                var a=missions13Leaving[i];
                if(a.model=="bus")MissionParkedBus56(a,-57-i);
            }
        }
        void MissionParkedBus56(Missions13Actor a,int uid){
            if((a.at-player).sqrMagnitude>500*500)return;
            var pose=Matrix4x4.TRS(data.World(a.at,-.012f),Quaternion.Euler(0,a.facing*Mathf.Rad2Deg,0),Vector3.one);
            vehicles22.Add(uid,(int)Job22.Bus,pose,a.travel,1,a.steer79.wheel79);
        }
        // Ours carry a paint number above 12000 so that they can be taken out again.
        void Missions13Cars(){
            var list=town.passing;
            for(int i=list.Count-1;i>=0;i--)if(list[i].paint>=12000)list.RemoveAt(i);
            for(int k=0;k<missions13.CastCount;k++){
                var a=missions13Actors[k];
                if(a.here&&!a.aboard&&a.kind==A13.Stuff.Vehicle&&a.model!="bicycle"&&k!=missions13LoanActor&&!Coop16Loaned(k))Missions13Car(a);
            }
            foreach(var a in missions13Leaving)if(a.kind==A13.Stuff.Vehicle)Missions13Car(a);
            if(missions13LoanActor>=0&&!MissionBus56&&car!=null)
                list.Add(new Neighborhood.PassingCar{type=missions13LoanShape,cars128Id=21000+missions13LoanActor,paint=12000+3,parked=true,
                    pose=LoanPose58()});
        }
        // The lent vehicle is where the own car would be: under the player, or waiting while they drive a street car.
        Matrix4x4 LoanPose58()=>street13Other
            ?Matrix4x4.TRS(data.World(street13OwnMap,-.012f),Quaternion.Euler(0,street13OwnHeading*Mathf.Rad2Deg,0),Vector3.one)
            :Matrix4x4.TRS(car.position,car.rotation,Vector3.one);
        void Missions13Car(Missions13Actor a){
            if(a.model=="bus"||(a.at-player).sqrMagnitude>500*500)return;
            town.passing.Add(new Neighborhood.PassingCar{type=a.shape,cars128Id=21000+a.id,paint=12000+a.paint,parked=Mathf.Abs(a.speed)<.01f,travel=a.travel,
                reverse79=a.speed<0,rack79=a.steer79.wheel79,
                pose=Matrix4x4.TRS(data.World(a.at,-.012f),Quaternion.Euler(0,a.facing*Mathf.Rad2Deg,0),Vector3.one)});
        }
        partial void MissionsWalkBlocked(Vector2 from,Vector2 to,ref bool blocked){
            if(missions13==null)return;
            for(int k=0;k<missions13.CastCount;k++){
                var a=missions13Actors[k];
                if(!a.here||a.kind==A13.Stuff.Person||a.model=="bicycle"||k==missions13LoanActor)continue;
                float r=a.kind==A13.Stuff.Vehicle?1.5f:a.model=="paybox"?.45f:a.model=="couch"||a.model=="giant_pumpkin"?.9f:0;
                float d=(to-a.at).sqrMagnitude;
                if(d<r*r&&d<(from-a.at).sqrMagnitude)blocked=true;
            }
        }

        // ---------------------------------------------------------------- the borrowed vehicle
        // A vehicle some step asks the player to be in is theirs to take. A rival or a stuck car is not.
        bool Missions13Borrowable(int k){
            if(Wreck31Dead(Wreck31Job(k)))return false;
            if(!missions13Actors[k].here||missions13Actors[k].model=="bicycle"||missions13.Now.Actors[k].Is!=A13.Stuff.Vehicle)return false;
            foreach(var step in missions13.Now.Steps)foreach(var c in step.Need)if(c.Is==A13.Is.In&&c.Actor==k)return true;
            return false;
        }
        double loan128Until;
        void Loan128Answer(int owner){
            if(owner==Coop16Me){loan128Until=0;return;}
            // An older snapshot can cross the first few boarding poses.
            if(owner<0&&Coop16Now<loan128Until)return;
            if(!walking&&!street13Other&&!aboard14&&!Coop16Riding)Missions13StepOut();
            Missions13DropLoan();
            Tell("That vehicle is unavailable.");
        }
        // The player's car becomes the borrowed one, where that one stands. Only on foot.
        void Missions13LendAt(int k){
            if(!coop16Client&&Loan128Reserved(k)&&missions13LoanActor!=k)return;
            if(coop16Client)loan128Until=Coop16Now+1;
            var a=missions13Actors[k];
            if(!missions13Lent){missions13Own=parked;missions13OwnHeading=parkedHeading;}
            missions13Lent=true;missions13LoanDone=false;
            missions13LoanActor=k;missions13LoanKind=A13.Book.Vehicle(a.model);missions13LoanShape=a.shape;
            if(MissionBus56){missionDoor56=1;Street13BoxFit();}
            parked=a.at;parkedHeading=a.facing;parkFloor=null;
            car.GetComponentsInChildren(true,missions13Hidden);
            foreach(var r in missions13Hidden)if(!MissionBus56||!r.transform.IsChildOf(driver))r.forceRenderingOff=true;
        }
        // Put the player behind its wheel after a retry.
        void Missions13TakeWheel(int k){
            if(!Missions13Borrowable(k)||!coop16Client&&Loan128Reserved(k)&&missions13LoanActor!=k)return;
            var a=missions13Actors[k];
            a.at=player;a.facing=heading;
            Missions13LendAt(k);
            parked=player;parkedHeading=heading;
        }
        // The coupe is the coupe again, parked where it was left.
        void Missions13DropLoan(){
            if(!missions13Lent)return;
            if(MissionBus56)Street13BoxRestore();
            foreach(var r in missions13Hidden)if(r)r.forceRenderingOff=false;
            missions13Hidden.Clear();
            missions13Lent=missions13LoanDone=false;missions13LoanActor=-1;
            parked=missions13Own;parkedHeading=missions13OwnHeading;parkFloor=null;
        }
        // Where the player last stood: the coupe may move them in the same frame as F.
        Vector2 missions13Stood;
        // A vehicle to borrow is in reach of F: no kerbside car is taken instead (Street13Cars.cs).
        bool Missions13Claims(){
            if(missions13==null||missions13.State!=A13.State.Running||missions13LoanActor>=0||aboard14)return false;
            for(int k=0;k<missions13.CastCount;k++)
                if(Missions13Borrowable(k)&&!Loan128Reserved(k)&&Vector2.Distance(player,missions13Actors[k].at)<=5)return true;
            return false;
        }
        void Missions13Loaning(float dt){
            if(aboard14){missions13WasWalking=walking;return;}
            // F beside a borrowable vehicle gets into it.
            if(!Bike29Claim&&!Bike29Riding&&missions13.State==A13.State.Running&&missions13LoanActor<0&&Tap(missions13CarKey)){
                for(int k=0;k<missions13.CastCount;k++){
                    if(!Missions13Borrowable(k)||Loan128Reserved(k))continue;
                    var at=missions13Actors[k].at;
                    // Measured from where F was pressed, not from the seat the coupe may have put them in.
                    var from=!walking&&missions13WasWalking?missions13Stood:player;
                    if(Vector2.Distance(from,at)>5)continue;
                    // F at the wheel of the coupe steps out; it does not carry them on into the other one.
                    if(!missions13WasWalking)break;
                    // The coupe may have answered the same key. Right beside the wanted vehicle it wins;
                    // from further off, whichever body is nearer.
                    if(!walking){
                        int shape=missions13Actors[k].shape;
                        float theirs=Street13BoxGap(from,at,WorldData.Direction(missions13Actors[k].facing),Valley.CarLength[shape],Valley.CarWidth[shape]);
                        if(theirs>1.5f&&theirs>Street13BoxGap(from,parked,WorldData.Direction(parkedHeading),4.22f,2.03f))break;
                        Missions13StepOut();
                        player=lastPose=from;
                    }
                    Missions13LendAt(k);
                    if(walking)ToggleCar();
                    Tell("You have the borrowed "+missions13Actors[k].model);
                    break;
                }
            }
            missions13WasWalking=walking;
            if(walking)missions13Stood=player;
            // Given back: out first, then it drives itself away once unseen.
            if(!bailRoll70&&missions13LoanActor>=0&&missions13LoanDone&&(walking||Mathf.Abs(speed)<1))Missions13GiveBack();
            if(missions13Wrapping&&missions13LoanActor<0){
                missions13Wrapping=false;
                // Nobody is left to walk two miles to their own car.
                if(walking&&Vector2.Distance(player,parked)>200)Missions13FetchCar();
            }
        }
        void Missions13GiveBack(){
            if(missions13LoanActor<0)return;
            Missions13StepOut();
            var a=missions13Actors[missions13LoanActor];
            var left=new Missions13Actor{id=a.id,kind=A13.Stuff.Vehicle,model=a.model,at=parked,facing=parkedHeading,shape=a.shape,paint=a.paint,travel=a.travel};
            a.here=false;
            if(!Wreck31Dead(Wreck31Job(missions13LoanActor)))missions13Leaving.Add(left);
            Missions13DropLoan();
        }
        const UnityEngine.InputSystem.Key missions13CarKey=UnityEngine.InputSystem.Key.F;
        void Missions13FetchCar(){
            if(!LaneNear(player,player+WorldData.Direction(heading)*10,out var lane,out float bearing)){lane=data.Snap(player);bearing=heading;}
            parked=lane;parkedHeading=bearing;parkFloor=null;
            Tell("Your car has been brought round");
        }

        void Missions13ActorsDispose(){
            props32Reserving=props32Covered=false;
            props32Dress.Clear();
            if(missions13Lent){
                if(MissionBus56)Street13BoxRestore();
                foreach(var r in missions13Hidden)if(r)r.forceRenderingOff=false;
                missions13Hidden.Clear();missions13Lent=false;missions13LoanActor=-1;
            }
            foreach(var a in missions13Actors)if(a!=null)Missions13Destroy(a.body);
            foreach(var a in missions13Leaving)Missions13Destroy(a.body);
            if(missions13Givers!=null)foreach(var a in missions13Givers)if(a!=null)Missions13Destroy(a.body);
            missions13Leaving.Clear();
            foreach(var m in missions13Inks.Values)Object.Destroy(m);
            missions13Inks.Clear();
            if(missions13Root)Object.Destroy(missions13Root.gameObject);
        }
    }
}
