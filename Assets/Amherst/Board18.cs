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
            internal Transform[] shown52;
            internal Doors18.Panel52[] panels52;
            public float steer;                          // degrees, clockwise for the driver
            public readonly float[] door=new float[8];   // 0 shut, 1 wide open, in the order of Cars18Body.pieces
            public float Wide{get{float w=0;foreach(var d in door)w=Mathf.Max(w,d);return w;}}
        }
        internal static readonly Open18 Player18=new Open18();

        internal static readonly List<Open18> peers52=new List<Open18>();
        internal static Open18 OpenAt52(Vector3 pos){
            bool mine=Player18.on&&(pos-Player18.at).sqrMagnitude<.09f;
            if(mine&&Player18.Wide>0)return Player18;
            foreach(var o in peers52)if(o.on&&(pos-o.at).sqrMagnitude<.09f)return o;
            return mine?Player18:null;
        }
        sealed partial class StreetFleet
        {
            readonly List<(int id,int finish,int state,Matrix4x4 pose,Pieces18 parts,Open18 open,int fabric128,Vector4 film133,Matrix4x4 dent152Cabin)> opened18=new();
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
                internal MeshRenderer[] lining64;
                internal int fabric64=-1;
                internal float dent152Scale,dent152Offset;
                internal bool shadow64,apart64;
                internal Open18 blur129Owner;
                internal readonly Doors18.Panel52[] panels52=new Doors18.Panel52[8];
                public Transform[] parts;                // in the order of Cars18Body.pieces
                internal readonly List<MeshRenderer> paint133Panes=new();
                public readonly List<MeshRenderer> solid=new List<MeshRenderer>();
                public readonly List<(bool paint,bool trim)> wears=new List<(bool,bool)>();
            }
            Pieces18 cutting38;
            int cutFrame38=-1;
            bool requested38;
            Pieces18 Cut18(int id,Mesh dent,Mesh deform124Pane){
                var b=Cars18.Body(id);
                var made=new Pieces18{id=id,root=new GameObject("Open "+b.name).transform,parts=new Transform[b.pieces.Length]};
                made.root.SetParent(Home18,false);
                made.root.gameObject.SetActive(false);
                made.source=dent;
                if(dent)made.temporary=new List<Mesh>();
                made.cut=Slice38(made,deform124Pane);
                return made;
            }
            IEnumerator<bool> Slice38(Pieces18 made,Mesh deform124Pane){
                var q=parts[made.id*Levels];var b=Cars18.Body(made.id);
                var shell=new Doors18.Whole(made.source?made.source:q.shell);
                var windows=new Doors18.Whole(deform124Pane?deform124Pane:q.windows);
                yield return true;
                // The index lists hold the body and then every piece, in the paint, in the trim after it and in the glass.
                int paint=0,trim=b.bodyIndices,pane=0;
                made.lining64=new MeshRenderer[b.pieces.Length];
                foreach(var p in b.pieces)trim+=p.shell;
                var lengths64=shell.Cards64(made.id,b,trim);
                var paint64=shell.Cards64(made.id,b,0,true);
                int original64=trim,metal64=0;
                for(int i=-1;i<b.pieces.Length;i++){
                    var p=i<0?null:b.pieces[i];
                    int coat=p==null?b.bodyIndices:p.shell,dress=p==null?b.trimIndices:p.trim,clear=p==null?b.glassIndices:p.glass;
                    if(i>=0&&i<made.panels52.Length&&coat>0)
                        made.panels52[i]=made.source?shell.Panel(metal64,coat,original64,dress):p.panel52;
                    original64+=dress;metal64+=coat;
                    if(paint64!=null)coat=paint64[i+1];
                    if(lengths64!=null)dress=lengths64[i+1];
                    var home=made.root;
                    if(p!=null){home=made.parts[i]=new GameObject(p.part).transform;home.SetParent(made.root,false);}
                    if(i+1<made.lining64.Length)
                        made.lining64[i+1]=Doors18.Stand(home,split64[made.id][i+1],ShadowCastingMode.Off,upholstery64[0]);
                    var mesh=shell.Take("Open "+b.name+" "+(p==null?"body":p.part),(paint,coat),(trim,dress));
                    if(mesh){made.solid.Add(Doors18.Stand(home,made.temporary==null?Keep(mesh):made.Own(mesh),ShadowCastingMode.On));made.wears.Add((coat>0,dress>0));}
                    mesh=windows.Take("Open "+b.name+" glass "+(p==null?"body":p.part),(pane,clear));
                    if(mesh)made.paint133Panes.Add(Doors18.Stand(home,made.temporary==null?Keep(mesh):made.Own(mesh),ShadowCastingMode.Off,glass));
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
            Pieces18 Prepare38(int id,Mesh dent,Mesh deform124Pane){
                foreach(var m in pieces18)
                    if(m.id==id&&ReferenceEquals(m.source,dent)&&!m.wanted){m.wanted=true;return m;}
                if(cutting38!=null&&(cutting38.id!=id||!ReferenceEquals(cutting38.source,dent)))return null;
                requested38=true;
                if(cutFrame38==Time.frameCount||Homecoming.impactFrame38==Time.frameCount)return null;
                cutFrame38=Time.frameCount;
                long start=System.Diagnostics.Stopwatch.GetTimestamp();
                cutting38??=Cut18(id,dent,deform124Pane);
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
                Player18.shown52=null;
                foreach(var peer in peers52)peer.shown52=null;
                Player18.shown38=0;Player18.source38=null;
#if AMHERST_TESTS
                Player18.rendered38=null;
#endif
                foreach(var car in opened18){
                    var made=car.parts;
                    var open=car.open;
                    open.shown52=made.parts;open.panels52=made.panels52;
#if AMHERST_TESTS
                    if(open==Player18)Player18.rendered38=made.temporary;
#endif
                    foreach(var panel in made.solid)Paint133View(panel,car.id,car.film133);
                    foreach(var pane in made.paint133Panes)Paint133View(pane,car.id,car.film133);
                    if(made.finish!=car.finish||made.state!=car.state){
                        made.finish=car.finish;made.state=car.state;
                        for(int i=0;i<made.solid.Count;i++){
                            var (paint,trim)=made.wears[i];
                            made.solid[i].sharedMaterials=paint&&trim?new[]{colors[car.finish],trims[car.state]}:new[]{paint?colors[car.finish]:trims[car.state]};
                        }
                    }
#if AMHERST_TESTS
                    long begin64=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
                    int fabric=car.fabric128;
                    bool shadow=open==Player18;
                    bool apart=open.Wide>0;
                    if(apart&&(made.dent152Scale!=car.dent152Cabin.m00||made.dent152Offset!=car.dent152Cabin.m03)){
                        made.dent152Scale=car.dent152Cabin.m00;made.dent152Offset=car.dent152Cabin.m03;
                        foreach(var view in made.lining64){
                            view.transform.localScale=new Vector3(made.dent152Scale,1,1);
                            view.transform.localPosition=new Vector3(made.dent152Offset,0,0);
                        }
                    }
                    if(made.fabric64!=fabric||made.shadow64!=shadow||made.apart64!=apart){
                        made.apart64=apart;
                        made.fabric64=fabric;made.shadow64=shadow;
                        foreach(var view in made.lining64){
                            view.enabled=apart;
                            view.sharedMaterial=upholstery64[fabric];
                            view.shadowCastingMode=shadow?ShadowCastingMode.On:ShadowCastingMode.Off;
                        }
                    }
                    bool first=!made.root.gameObject.activeSelf;
#if AMHERST_TESTS
                    ticks64+=System.Diagnostics.Stopwatch.GetTimestamp()-begin64;
#endif
                    bool same129=!first&&made.blur129Owner==open&&(made.root.position-car.pose.GetPosition()).sqrMagnitude<16;
                    made.blur129Owner=open;
                    foreach(var v in made.solid)Doors18.Moves(v,same129);
                    if(apart)foreach(var v in made.lining64)Doors18.Moves(v,same129);
                    made.root.SetPositionAndRotation(car.pose.GetPosition(),car.pose.rotation);
                    var b=Cars18.Body(car.id);
                    for(int i=0;i<made.parts.Length;i++){
                        var p=b.pieces[i];var at=made.parts[i];
                        if(i==made.parts.Length-1)Doors18.Turn(at,p.Pivot,Quaternion.AngleAxis(open.steer,-Cars18.V(b.wheelAxis)));
                        else if(p.kind=="slide")at.localPosition=p.Axis*(p.open*open.door[i]);
                        // Hinge pins stand upright: a door swings away from the car, whichever side it is on.
                        else Doors18.Turn(at,p.Pivot,Quaternion.AngleAxis((p.Pivot.x<0?p.open:-p.open)*open.door[i],Vector3.up));
                    }
                    if(first)made.root.gameObject.SetActive(true);
                    open.shown38=open.Wide;open.source38=made.source;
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
        const float Open18Long=.49f,Climb18Long=.72f,Shut18Long=.45f,Pace18=1.9f;
        bool board18Asked,board18In,board18Own,board18Shown;   // shown: a check wants to see it
        float board18Time=-1,board18Walk;                // seconds since the key; seconds of steps to the door
        int board18Door=-1;
        Vector3 board18From,board18Stand,board18Eye;Quaternion board18Look;float board18Fov;
        readonly Boarding52 motion52=new Boarding52();
        CastRig board18Rig;Vector3 board18Size;
        // The car they came out of: 'car' is their own again once they stand beside a street car.
        Vector3 board18At;Quaternion board18Car;
        Vector3 Out18(Vector3 p)=>board18At+board18Car*p;
        float Board18End=>board18Walk+Open18Long+Climb18Long+Shut18Long;
        // Out of a street car one stands beside the door, not beside the middle of the car, if there is room.
        void Beside18(Vector2 side){
            if(!street13Other&&!FleetOwn78)return;
            var body=Cars18.Body(DrivenShape56);
            var p=player+Direction(heading)*body.Stand.z;
            if(board18Asked&&forceSide94==0){
                var right=Direction(heading+Mathf.PI*.5f);
                int sign=Vector2.Dot(side,right)>0?-1:1;
                foreach(var part in body.pieces){
                    if(part.part!=(sign<0?"door_fl":"door_fr")||part.kind=="slide"||part.panel52.box.size.z<=.1f)continue;
                    var mark=Boarding52.Door127Stand(sign,part.panel52.box,part.Pivot,part.open,out _);
                    var spot=player+side+right*mark.x+Direction(heading)*mark.z;
                    if(!BoltwoodDoorBlocked(spot)&&!town.Blocked(spot,.3f)&&!BridgeBarrier(spot,.3f)&&
                       (floor==null||floor.Contains(spot)&&!floor.Contact(spot,.3f,true)))p=spot;
                    break;
                }
            }
            if(!town.Blocked(p,.3f)&&!BridgeBarrier(p,.3f)&&(floor==null||floor.Contains(p)))player=p;
        }
        // The last part of the animation can be interrupted by the next key press.
        bool Playing55=>board18Time>=0;
        bool Board18Busy=>door127Local.elapsed52>=0||Playing55&&board18Time<board18Walk+.34f+Climb18Long+.30f;

        // F was pressed: remember where everything is, before the game changes over.
        void Board18Ask(){
            board18Asked=false;
            if(testing&&!board18Shown&&forceSide94==0||Board18Busy||car==null||activePerson==null||inspecting||aboard14||Move10Limp)return;
            if(walking&&!walker.gameObject.activeSelf||!walking&&hood)return;      // through their own eyes: at once
            board18In=walking;
            board18Rig=activePerson;
            motion52.Capture(board18Rig,m10Vel.sqrMagnitude<.01f);
            board18Own=street13Other;
            board18At=car.position;board18Car=car.rotation;board18Size=board18Rig.body.localScale;
            board18From=board18Rig.pelvis.position;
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
            var body=street13Other||!board18In&&board18Own?Cars18.Body(street13Type):FleetOwn78&&!missions13Lent?Body18:null;
            var end=board18In?board18From:walker.position;
            motion52.Begin(board18In,body,touring,touring?coupe:concept,board18At,board18Car,end);
            board18Stand=motion52.stand;
            board18Door=motion52.door;
            doors18Side=body!=null?-1:motion52.side<0?0:1;
            board18Walk=motion52.walk;
            board18Time=exit94>0?Open18Long:0;
            if(exit94>0)motion52.Forced94(false);
            if(doors18Side>=0||board18Door>=0)
                townAudio?.CarDoor23(Out18(board18Stand),body!=null?TownAudio.Vehicle23(street13Other||!board18In&&board18Own?street13Type:OwnShape78):touring?"coupe":"roadster",
                    board18Walk,Board18End-Boarding52.Release55);
        }
        void Board18Tick(float dt){
            if(door127Local.elapsed52>=0&&(Move10Limp||!walking||door127Local.rig!=activePerson||
               door127Local.boarding52.entering!=Coop16Riding||!coop16On))door127Local.Stop52();
            if(!Playing55)return;
            board18Time=Door127Advance(motion52,board18Time,dt);
            if(!Board18Busy)board18Rig.body.localScale=board18Size;
            if(board18Time>=Board18End||walking==board18In||Move10Limp){
                if(board18Time<Board18End)motion52.settling=false;
                board18Time=-1;board18Rig.body.localScale=board18Size;
            }
            else if(board18In){board18At=car.position;board18Car=car.rotation;}
        }
        void Board18Hold(ref float gas,ref float turn){
            if(!Board18Busy)return;
            // Starting the walk while the hand is still on the latch builds up a jump.
            if(door127Local.elapsed52>=0||board18In||!motion52.forced94||board18Time<.34f+Climb18Long*.8f)gas=turn=0;
        }
        void Board18Doors(){
            var o=Neighborhood.Player18;
            doors18Open=bailSwing70>0&&doors18Side>=0?bailSwing70:Playing55&&doors18Side>=0?Board18Swing:0;
            float preview=Preview94(Coop16Me,out int side);
            if(preview>0&&!street13Other&&!FleetOwn78){doors18Side=side<0?0:1;doors18Open=preview;}
            bool street=(street13Other||FleetOwn78&&!missions13Lent)&&(!walking||bailRoll70)||bailSwing70>0&&missions13LoanActor>=0;
            o.on=street||Playing55&&board18Door>=0;
            if(!o.on)return;
            o.at=street?car.position:board18At;o.steer=street?CabinSteer:0;
            for(int i=0;i<o.door.Length;i++)o.door[i]=0;
#if AMHERST_TESTS
            if(probeDoor64>=0){o.door[probeDoor64]=1;return;}
#endif
            if(bailSwing70>0&&board18Door>=0){o.door[board18Door]=bailSwing70;return;}
            if(preview>0&&street){Door94(o,Body94(),side,preview);return;}
            if(!Playing55||board18Door<0)return;
            o.door[board18Door]=Board18Swing;
            // Parking was submitted before Street13Leave added the slot this frame.
            if(!board18In&&(board18Time==0||motion52.forced94&&board18Time==Open18Long)&&!bus30Taken){
                foreach(var shown in town.passing)
                    if(shown.type==street13Type&&(shown.pose.GetPosition()-board18At).sqrMagnitude<.09f)return;
                foreach(var slot in street13Left){
                    if(slot.bus30||slot.type!=street13Type||(slot.pose.GetPosition()-board18At).sqrMagnitude>=.09f)continue;
                    town.passing.Add(new Neighborhood.PassingCar{type=slot.type,paint=slot.paint,pose=slot.pose,cars128Id=slot.cars128Id,
                        parked=true,flat=Knife20Flats(slot.map,slot.pose),lift=Upgrades20Parked(in slot)});
                    break;
                }
            }
        }
        float Board18Swing=>motion52.Swing(board18Time-board18Walk);
        void Board18Pose(CastRig rig,float dt){
            if(bailOpen70&&!walking){BailSeat70(rig);return;}
            if(door127Local.elapsed52>=0){
                Door127LocalPose(rig,dt);
                return;
            }
            if(rig!=board18Rig)return;
            if(!Playing55){
                if(motion52.settling&&board18Time<0&&walking!=board18In)motion52.Limit(dt);
                return;
            }
            if(board18In){board18At=car.position;board18Car=car.rotation;}
            if(board18Door>=0)motion52.ReadPanel(Neighborhood.Player18);
            else motion52.ReadPanel(doors18);
#if AMHERST_TESTS
            long before52=System.GC.GetAllocatedBytesForCurrentThread();
#endif
            motion52.Pose(this,board18At,board18Car,board18Time,dt);
#if AMHERST_TESTS
            bytes52=System.GC.GetAllocatedBytesForCurrentThread()-before52;
#endif
        }
        void Board18Camera(){
            if(!Playing55||!Board18Busy)return;
            float k=Mathf.SmoothStep(0,1,(board18Time-(motion52.forced94?Open18Long:0))/(board18In?Mathf.Max(.8f,board18Walk+.75f):.75f));
            if(k>=1)return;
            var now=lens.transform;
            // Around the car, not through it: the distance and the direction are blended apart.
            Vector3 centre=board18At+Vector3.up*1.2f,a=board18Eye-centre,b=now.position-centre;
            now.SetPositionAndRotation(centre+Vector3.Slerp(a,b,k),Quaternion.Slerp(board18Look,now.rotation,k));
            lens.fieldOfView=Mathf.Lerp(board18Fov,lens.fieldOfView,k);
        }
    }
}
