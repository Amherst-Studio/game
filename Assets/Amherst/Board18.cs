using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Amherst.WorldData;

namespace Amherst
{
    // Getting into a car and out of it: the figure steps to the door, the door opens, they sit down and pull it
    // shut. The game itself changes over at once, as before; this is what is seen of it, and for that second
    // the car does not answer the pedals. Doors and steering wheel are pieces of the town's own cars (Cars18.cs).
    public sealed partial class Neighborhood
    {
        // One street car near the eye that stands there in pieces.
        internal sealed class Open18
        {
            public bool on;
            public Mesh source38;
            public bool preparing38;
            public float shown38;
            public int live38;
#if AMHERST_TESTS
            internal List<Mesh> rendered38;      // not public: Unity would serialize it and refuse the build
#endif
            public Vector3 at;
            public float steer;                          // degrees, clockwise for the driver
            public readonly float[] door=new float[8];   // 0 shut, 1 wide open, in the order of Cars18Body.pieces
            public float Wide{get{float w=0;foreach(var d in door)w=Mathf.Max(w,d);return w;}}
        }
        internal static readonly Open18 Player18=new Open18();

        sealed partial class StreetFleet
        {
            readonly List<(int id,int finish,int state,Matrix4x4 pose,Pieces18 parts)> opened18=new List<(int,int,int,Matrix4x4,Pieces18)>();
            readonly List<Pieces18> pieces18=new List<Pieces18>();
            // The near car once more, as objects: the body, and each piece about its own pins.
            sealed class Pieces18
            {
                public int id,finish=-1,state=-1;
                public bool wanted;
                public Mesh source;
                public List<Mesh> temporary;
                public IEnumerator<bool> cut;
                public Mesh Own(Mesh mesh){
                    temporary.Add(mesh);Player18.live38++;return mesh;
                }
                public Transform root;
                public Transform[] parts;                // in the order of Cars18Body.pieces
                public readonly List<MeshRenderer> solid=new List<MeshRenderer>();
                public readonly List<(bool paint,bool trim)> wears=new List<(bool,bool)>();
            }
            Pieces18 cutting38;
            int cutFrame38=-1;
            bool requested38;
            Pieces18 Cut18(int id,Mesh dent){
                var b=Cars18.Body(id);
                var made=new Pieces18{id=id,root=new GameObject("Open "+b.name).transform,parts=new Transform[b.pieces.Length]};
                made.root.SetParent(Home18,false);
                made.root.gameObject.SetActive(false);
                made.source=dent;
                if(dent)made.temporary=new List<Mesh>();
                made.cut=Slice38(made);
                return made;
            }
            IEnumerator<bool> Slice38(Pieces18 made){
                var q=parts[made.id*Levels];var b=Cars18.Body(made.id);
                var shell=new Doors18.Whole(made.source?made.source:q.shell);
                var windows=new Doors18.Whole(q.windows);
                yield return true;
                // The index lists hold the body and then every piece, in the paint, in the trim after it and in the glass.
                int paint=0,trim=b.bodyIndices,pane=0;
                foreach(var p in b.pieces)trim+=p.shell;
                for(int i=-1;i<b.pieces.Length;i++){
                    var p=i<0?null:b.pieces[i];
                    int coat=p==null?b.bodyIndices:p.shell,dress=p==null?b.trimIndices:p.trim,clear=p==null?b.glassIndices:p.glass;
                    var home=made.root;
                    if(p!=null){home=made.parts[i]=new GameObject(p.part).transform;home.SetParent(made.root,false);}
                    var mesh=shell.Take("Open "+b.name+" "+(p==null?"body":p.part),(paint,coat),(trim,dress));
                    if(mesh){made.solid.Add(Doors18.Stand(home,made.temporary==null?Keep(mesh):made.Own(mesh),ShadowCastingMode.On));made.wears.Add((coat>0,dress>0));}
                    mesh=windows.Take("Open "+b.name+" glass "+(p==null?"body":p.part),(pane,clear));
                    if(mesh)Doors18.Stand(home,made.temporary==null?Keep(mesh):made.Own(mesh),ShadowCastingMode.Off,glass);
                    paint+=coat;trim+=dress;pane+=clear;
                    if(i+1<b.pieces.Length)yield return true;
                }
            }
            void Drop38(Pieces18 m){
                m.cut?.Dispose();
                if(m.root){m.root.gameObject.SetActive(false);Object.Destroy(m.root.gameObject);}
                if(m.temporary!=null)foreach(var mesh in m.temporary){Object.Destroy(mesh);Player18.live38--;}
            }
            // Keep the whole car visible until every panel is ready.
            Pieces18 Prepare38(int id,Mesh dent){
                foreach(var m in pieces18)
                    if(m.id==id&&ReferenceEquals(m.source,dent)&&!m.wanted){m.wanted=true;return m;}
                if(cutting38!=null&&(cutting38.id!=id||!ReferenceEquals(cutting38.source,dent)))return null;
                requested38=true;
                if(cutFrame38==Time.frameCount||Homecoming.impactFrame38==Time.frameCount)return null;
                cutFrame38=Time.frameCount;
                long start=System.Diagnostics.Stopwatch.GetTimestamp();
                cutting38??=Cut18(id,dent);
                while(cutting38.cut.MoveNext()){
                    if(dent&&System.Diagnostics.Stopwatch.GetTimestamp()-start>=System.Diagnostics.Stopwatch.Frequency/1000)return null;
                }
                var made=cutting38;cutting38=null;
                made.cut.Dispose();made.cut=null;made.wanted=true;pieces18.Add(made);
                return made;
            }
            void Clear38(){
                if(cutting38!=null)Drop38(cutting38);
                cutting38=null;
                foreach(var m in pieces18)if(m.temporary!=null)Drop38(m);
                pieces18.Clear();
            }
            void Open18Pose(){
                if(!requested38&&cutting38!=null){Drop38(cutting38);cutting38=null;}
                Player18.shown38=0;Player18.source38=null;
#if AMHERST_TESTS
                Player18.rendered38=null;
#endif
                foreach(var car in opened18){
                    var made=car.parts;
#if AMHERST_TESTS
                    Player18.rendered38=made.temporary;
#endif
                    if(made.finish!=car.finish||made.state!=car.state){
                        made.finish=car.finish;made.state=car.state;
                        for(int i=0;i<made.solid.Count;i++){
                            var (paint,trim)=made.wears[i];
                            made.solid[i].sharedMaterials=paint&&trim?new[]{colors[car.finish],trims[car.state]}:new[]{paint?colors[car.finish]:trims[car.state]};
                        }
                    }
                    bool first=!made.root.gameObject.activeSelf;
                    foreach(var v in made.solid)Doors18.Moves(v,!first);
                    made.root.SetPositionAndRotation(car.pose.GetPosition(),car.pose.rotation);
                    var b=Cars18.Body(car.id);
                    for(int i=0;i<made.parts.Length;i++){
                        var p=b.pieces[i];var at=made.parts[i];
                        if(i==made.parts.Length-1)Doors18.Turn(at,p.Pivot,Quaternion.AngleAxis(Player18.steer,-Cars18.V(b.wheelAxis)));
                        else if(p.kind=="slide")at.localPosition=p.Axis*(p.open*Player18.door[i]);
                        // Hinge pins stand upright: a door swings away from the car, whichever side it is on.
                        else Doors18.Turn(at,p.Pivot,Quaternion.AngleAxis((p.Pivot.x<0?p.open:-p.open)*Player18.door[i],Vector3.up));
                    }
                    if(first)made.root.gameObject.SetActive(true);
                    Player18.shown38=Player18.Wide;Player18.source38=made.source;
                }
                for(int i=pieces18.Count-1;i>=0;i--){
                    var made=pieces18[i];if(made.wanted)continue;
                    if(made.temporary!=null){Drop38(made);pieces18.RemoveAt(i);}
                    else if(made.root.gameObject.activeSelf)made.root.gameObject.SetActive(false);
                }
            }
        }
    }

    public sealed partial class Homecoming
    {
        const float Open18Long=.34f,Climb18Long=.72f,Shut18Long=.30f,Pace18=1.9f;
        bool board18Asked,board18In,board18Own,board18Shown;   // shown: a check wants to see it
        float board18Time=-1,board18Walk;                // seconds since the key; seconds of steps to the door
        int board18Door=-1;
        Vector3 board18From,board18Stand,board18Eye;Quaternion board18Turn,board18Look;float board18Fov;
        readonly List<Transform> board18Bones=new List<Transform>();
        readonly List<Quaternion> board18Rest=new List<Quaternion>(),board18Now=new List<Quaternion>();
        CastRig board18Rig;Vector3 board18Size;
        // The car they came out of: 'car' is their own again once they stand beside a street car.
        Vector3 board18At;Quaternion board18Car;
        Vector3 Out18(Vector3 p)=>board18At+board18Car*p;
        Vector3 Into18(Vector3 p)=>Quaternion.Inverse(board18Car)*(p-board18At);
        float board18Climb=Climb18Long;                  // longer where the way is longer: a van's high seat, a low sports car
        float Board18End=>board18Walk+Open18Long+board18Climb+Shut18Long;
        // Out of a street car one stands beside the door, not beside the middle of the car, if there is room.
        void Beside18(Vector2 side){
            if(!street13Other)return;
            var p=player+Direction(heading)*Cars18.Body(street13Type).Stand.z;
            if(!town.Blocked(p,.3f)&&!BridgeBarrier(p,.3f)&&(floor==null||floor.Contains(p)))player=p;
        }
        bool Board18Busy=>board18Time>=0;

        // F was pressed: remember where everything is, before the game changes over.
        void Board18Ask(){
            board18Asked=false;
            if(testing&&!board18Shown||Board18Busy||car==null||activePerson==null||inspecting||aboard14||Move10Limp)return;
            if(walking&&!walker.gameObject.activeSelf||!walking&&hood)return;      // through their own eyes: at once
            board18In=walking;
            board18Rig=activePerson;
            board18Bones.Clear();board18Rest.Clear();
            foreach(var bone in board18Rig.named.Values){board18Bones.Add(bone);board18Rest.Add(bone.localRotation);}
            board18At=car.position;board18Car=car.rotation;board18Size=board18Rig.body.localScale;
            board18From=board18Rig.pelvis.position;board18Turn=board18Rig.body.rotation;
            board18Eye=lens.transform.position;board18Look=lens.transform.rotation;board18Fov=lens.fieldOfView;
            board18Asked=true;
        }
        // Did the key put them in a car, or out of one? The car stands where it will be drawn.
        void Board18Start(){
            if(!board18Asked)return;
            board18Asked=false;
            if(walking==board18In||board18Rig!=activePerson)return;
            if(board18In){board18At=car.position;board18Car=car.rotation;}
            if((board18From-board18At).sqrMagnitude>49)return;
            // The place beside the door: the door of the side they are on, else the driver's.
            var pieces=street13Other||!board18In&&board18Own?Cars18.Body(street13Type).pieces:null;
            var body=pieces!=null?Cars18.Body(street13Type):null;
            Vector3 stand=body!=null?body.Stand:new Vector3(-1.42f,0,.12f);
            var end=board18In?board18From:walker.position;
            if(!board18In&&Into18(end).x>0)stand.x=-stand.x;
            board18Stand=stand;
            board18Door=-1;doors18Side=pieces!=null?-1:stand.x<0?0:1;
            if(pieces!=null)for(int i=0;i<pieces.Length;i++)if(pieces[i].part==(stand.x<0?"door_fl":"door_fr"))board18Door=i;
            var way=Out18(stand)-end;way.y=0;
            board18Walk=board18In?Mathf.Min(1.4f,way.magnitude/Pace18):0;
            board18Climb=Climb18Long;
            if(!board18In){
                var foot=Into18(end);foot.y=.95f;        // where the hips will be when they stand
                board18Climb*=Mathf.Clamp((foot-Into18(board18From)).magnitude/1.25f,1,1.7f);
            }
            // All kept in the car's own space.
            board18From=Into18(board18From);board18Turn=Quaternion.Inverse(board18Car)*board18Turn;
            board18Time=0;board18Into=board18In?0:1;
            if(doors18Side>=0||board18Door>=0)
                townAudio?.CarDoor23(Out18(stand),pieces!=null?TownAudio.Vehicle23(street13Type):touring?"coupe":"roadster",
                    board18Walk,Board18End-.1f);
        }
        void Board18Tick(float dt){
            board18Own=street13Other;                    // was it a street car, for the frame in which they get out
            if(!Board18Busy)return;
            board18Time+=dt;
            if(board18Time>=Board18End||walking==board18In||Move10Limp){board18Time=-1;board18Rig.body.localScale=board18Size;}
            else if(board18In){board18At=car.position;board18Car=car.rotation;}
        }
        // No driving off with the door open, no walking away from the seat.
        void Board18Hold(ref float gas,ref float turn){
            if(!Board18Busy)return;
            if(board18In||board18Time<Open18Long+board18Climb*.8f)gas=turn=0;
        }
        void Board18Doors(){
            var o=Neighborhood.Player18;
            doors18Open=Board18Busy&&doors18Side>=0?Board18Swing:0;
            bool street=street13Other&&!walking;
            o.on=street||Board18Busy&&board18Door>=0;
            if(!o.on)return;
            o.at=street?car.position:board18At;o.steer=street?CabinSteer:0;
            for(int i=0;i<o.door.Length;i++)o.door[i]=0;
            if(!Board18Busy||board18Door<0)return;
            o.door[board18Door]=Board18Swing;
        }
        // How wide the door in use stands open.
        float Board18Swing{get{
            float t=board18Time-board18Walk;
            float shut=Open18Long+board18Climb*(board18In?.94f:.86f);
            return Mathf.SmoothStep(0,1,(t+.12f)/Open18Long)*(1-Mathf.SmoothStep(0,1,(t-shut)/(Shut18Long+.02f)));
        }}
        // How far the figure is on its way in or out.
        float board18Into;                              // 0 on the street, 1 in the seat
        // After the figure has its pose for this frame, standing or seated: on the way between the two.
        void Board18Pose(CastRig rig){
            if(!Board18Busy||rig!=board18Rig)return;
            float t=board18Time-board18Walk;
            float climb=Mathf.Clamp01((t-(board18In?Open18Long*.7f:Open18Long*.8f))/board18Climb);
            board18Into=board18In?climb:1-climb;
            if(climb>=1){rig.body.localScale=board18Size;return;}
            if(board18In){board18At=car.position;board18Car=car.rotation;}
            // Where this frame's own pose has them, in the car's space.
            Vector3 there=Into18(rig.pelvis.position);
            Quaternion thereTurn=Quaternion.Inverse(board18Car)*rig.body.rotation;
            float hip=board18In?board18From.y:there.y;                              // standing height of the hips
            var beside=new Vector3(board18Stand.x,hip,board18Stand.z);
            // Half turned to the seat: that is how one stands at an open door.
            var facing=Quaternion.Euler(0,board18Stand.x<0?38:-38,0);
            Vector3 at;Quaternion turn;
            float into=board18Into;
            var seat=board18In?there:board18From;var seatTurn=board18In?thereTurn:board18Turn;
            if(board18In&&climb<=0){
                float k=board18Walk<=0?1:Mathf.Clamp01(board18Time/board18Walk);
                at=Vector3.Lerp(board18From,beside,Mathf.SmoothStep(0,1,k));
                var way=beside-board18From;way.y=0;
                var ahead=way.sqrMagnitude>.04f?Quaternion.LookRotation(way):facing;
                turn=Quaternion.Slerp(Quaternion.Slerp(board18Turn,ahead,Mathf.Clamp01(k*4)),facing,Mathf.Clamp01(k*3-2));
            }else{
                // Hips go down first and then across, so that the head passes under the roof.
                float across=Mathf.SmoothStep(0,1,Mathf.Clamp01(into*1.25f-.15f)),down=Mathf.SmoothStep(0,1,Mathf.Clamp01(into*1.35f));
                var street=board18In?beside:Vector3.Lerp(beside,there,Mathf.SmoothStep(0,1,Mathf.Clamp01(climb*2-1)));
                at=new Vector3(Mathf.Lerp(street.x,seat.x,across),Mathf.Lerp(street.y,seat.y,down),Mathf.Lerp(street.z,seat.z,across));
                turn=Quaternion.Slerp(board18In?facing:Quaternion.Slerp(facing,thereTurn,Mathf.Clamp01(climb*2-1)),seatTurn,Mathf.SmoothStep(0,1,into*1.2f));
            }
            // The limbs: the leg on the car's side goes in first and comes out last.
            bool rightFirst=board18Stand.x<0;
            float goal=board18In?climb:1-into;
            for(int i=0;i<board18Bones.Count;i++){
                var bone=board18Bones[i];
                bool leg=bone.IsChildOf(rig.left.thigh)||bone.IsChildOf(rig.right.thigh);
                float w=goal;
                if(leg){
                    bool first=bone.IsChildOf(rig.right.thigh)==rightFirst;
                    w=board18In==first?Mathf.Clamp01(goal*1.7f):Mathf.Clamp01(goal*1.7f-.7f);
                }
                bone.localRotation=Quaternion.Slerp(board18Rest[i],bone.localRotation,Mathf.SmoothStep(0,1,w));
            }
            if(board18In&&climb<=0&&board18Walk>.12f&&rig.walk!=null){
                float k=board18Time/board18Walk,weight=Mathf.Clamp01(k*5)*Mathf.Clamp01((1-k)*5+.15f);
                // The clip whole, then mixed here with the standing pose they came from. Left to itself the clip is laid
                // over the last one played, and that is the driver sitting at the wheel.
                board18Now.Clear();
                foreach(var bone in board18Bones)board18Now.Add(bone.localRotation);
                rig.walk.Apply(board18Time*Pace18/rig.walk.stride);
                for(int i=0;i<board18Bones.Count;i++)
                    board18Bones[i].localRotation=Quaternion.Slerp(board18Now[i],board18Bones[i].localRotation,weight);
            }
            // The seated figure is a little smaller than the walking one: grow or shrink on the way.
            rig.body.localScale=board18Size*(board18In?Mathf.Lerp(1/driver.localScale.x,1,into):Mathf.Lerp(1,driver.localScale.x,into));
            rig.body.rotation=board18Car*turn;
            // Bent forward and towards the seat halfway.
            float bend=Mathf.Sin(Mathf.PI*into);
            rig.spine.rotation=Quaternion.AngleAxis(24*bend,board18Car*turn*Vector3.right)*
                Quaternion.AngleAxis((board18Stand.x<0?-15:15)*bend,board18Car*Vector3.forward)*rig.spine.rotation;
            rig.body.position+=Out18(at)-rig.pelvis.position;
        }
        void Board18Camera(){
            if(!Board18Busy)return;
            float k=Mathf.SmoothStep(0,1,board18Time/(board18In?Mathf.Max(.8f,board18Walk+.75f):.75f));
            if(k>=1)return;
            var now=lens.transform;
            // Around the car, not through it: the distance and the direction are blended apart.
            Vector3 centre=board18At+Vector3.up*1.2f,a=board18Eye-centre,b=now.position-centre;
            now.SetPositionAndRotation(centre+Vector3.Slerp(a,b,k),Quaternion.Slerp(board18Look,now.rotation,k));
            lens.fieldOfView=Mathf.Lerp(board18Fov,lens.fieldOfView,k);
        }
    }
}
