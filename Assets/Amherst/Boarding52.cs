using System;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // All landmarks stay in the car frame. Only loaded shoes stay in world space.
        sealed class Boarding52
        {
            internal CastRig rig;
#if ENABLE_MONO
            delegate Vector3 Perf132Stand(int side,Bounds box,Vector3 pivot,float degrees,out Vector3 tangent);
            delegate Quaternion Perf132Ground(Homecoming game,ref Vector3 mark,BodySide leg,float size,Vector3 forward);
            delegate void Perf132Grip(BodySide arm,Vector3 point,float weight,float progress,float dt,ref Arm55 state);

            // Pose returns at time zero. The next frame first needs the grip and footwell solves.
            internal void Perf132Door(){
                Move10Compile56((Func<Transform,int,Doors18.Panel52>)Doors18.PanelFor52);
                Move10Compile56((Perf132Stand)Door127Stand);
                Move10Compile56((Func<Folk9Library.Set,float,float>)Folk9Gait.Cycle);
                Move10Compile56((Action<Doors18.Swing>)ReadPanel);
                Move10Compile56((Action<Neighborhood.Open18>)ReadPanel);
                Move10Compile56((Func<bool,float,Vector3>)Handle);
                Move10Compile56((Func<bool,Vector3>)GripPoint);
                Move10Compile56((Perf132Ground)Door127Ground);
                Move10Compile56((Func<Vector3,Vector3,float,BodySide,float,Vector3>)Foot);
                Move10Compile56((Func<Vector3,Vector3,float,float,float,float,float>)Plant124Drop);
                Move10Compile56((Action<BodySide,Vector3,float,float,float>)Leg);
                Move10Compile56((Action<CastRig,BodySide,Vector3,float,bool>)Lean94);
                Move10Compile56((Perf132Grip)Grip55);
            }
#endif
            internal bool entering,forced94,bike94;
            internal void Forced94(bool bike){
                forced94=true;bike94=bike;
                if(!bike){
                    // Leave elbow room behind the rear corner as the door swings shut.
                    stand.z-=.14f;
                    return;
                }
                width=.36f;roof=2.4f;sill=0;
                stand=new Vector3(side*.95f,0,0);
            }
            internal int side,door,door127Type;
            internal bool door127Coupe;
            internal bool door127Taken;
            internal float door127Held,door127SeatZ;
            internal float walk,roof,sill,width;
            internal Vector3 stand,origin;
            internal Quaternion frame;
            internal Cars18Piece piece;
            internal Doors18.Panel52 panel;
            internal Transform model;
            internal BodySide outer,inner;
            internal bool outerDown,innerDown,approaching;
            internal readonly List<Transform> bones=new List<Transform>();
            readonly List<Quaternion> source=new List<Quaternion>(),last=new List<Quaternion>(),destination=new List<Quaternion>();
            Vector3 start,startRoot,leftFoot,rightFoot,seat,first,second,hinge,ground,nearPlant,farPlant;
            Transform drawnRoot;
            Quaternion startTurn,seatTurn,door127Near,door127Far;
            float angle,startSize,seatSize,phase;
            internal bool settling;
#if AMHERST_TESTS
            internal bool limited53;
            internal Vector3 palmBefore53,palmAfter53,nearBefore53,farBefore53,nearAfter53,farAfter53;
            internal bool crossingNear53,crossingFar53;
            Vector3 Support53(BodySide leg){
                var soles=rig.steps48.soles;
                return approaching&&(leg.sign<0?soles.left:soles.right).OnToe?leg.toe.position:leg.ankle.position;
            }
#endif
            bool planted,farSet;
            float stance57;
            bool still59,shortStep59;
            Vector3 nearFrom,farFrom;
            Anchor53 nearAnchor53,farAnchor53;
            struct Anchor53 {
                bool loaded53,tip53;
                Vector3 point53,board131Other;
                internal Vector3 Goal53(BodySide leg,bool down,bool toe,Vector3 mark){
                    if(!loaded53)point53=mark;
                    else if(down&&toe!=tip53)point53=new Vector3(board131Other.x,mark.y,board131Other.z);
                    loaded53=down;tip53=toe;
                    return toe?leg.ankle.position+(point53-leg.toe.position):point53;
                }
                // Limiting the ankle can turn the toe even when the heel stays put.
                internal Vector3 Board131Error(BodySide leg)=>point53-(tip53?leg.toe.position:leg.ankle.position);
                internal void Board131Roll(BodySide leg)=>board131Other=tip53?leg.ankle.position:leg.toe.position;
            }
            internal const float Take55=.19f,Release55=.15f;
            Vector3 tangent55,leftPalm55,rightPalm55;
            Arm55 inside55,outside55;
            const float Close=Open18Long+Climb18Long,End=Close+Shut18Long;
            static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            internal Vector3 Local(Vector3 p)=>Quaternion.Inverse(frame)*(p-origin);
            Vector3 World(Vector3 p)=>origin+frame*p;
            internal void Capture(CastRig actor,bool still59){
                this.still59=still59;
                rig=actor;settling=false;
                rig.person.PrepareContact();
                bones.Clear();source.Clear();last.Clear();destination.Clear();
                foreach(var b in rig.named.Values){
                    if(!b||bones.Contains(b))continue;
                    bones.Add(b);source.Add(b.localRotation);last.Add(b.localRotation);destination.Add(b.localRotation);
                }
                start=rig.pelvis.position;startRoot=rig.body.position;startTurn=rig.body.rotation;startSize=rig.body.lossyScale.y;
                leftPalm55=Arms29Palm(rig.left);rightPalm55=Arms29Palm(rig.right);
                leftFoot=rig.left.ankle.position;rightFoot=rig.right.ankle.position;
            }
            // Walk to the same point the hips use while the rear corner sweeps past.
            internal static Vector3 Door127Stand(int side,Bounds box,Vector3 pivot,float degrees,out Vector3 tangent){
                var corner=box.min;
                if(side>0)corner.x=box.max.x;
                var radius=corner-pivot;radius.y=0;
                var radial=Quaternion.Euler(0,-side*degrees*.485f,0)*Vector3.back;
                tangent=new Vector3(-side*radial.z,0,side*radial.x);
                var point=pivot+radial*(radius.magnitude+.25f);
                point.y=0;
                return point;
            }
            internal void Begin(bool into,Cars18Body body,bool touring,Transform shell,Vector3 at,Quaternion turn,Vector3 outside,int rider127=-1){
                door127Coupe=touring;forced94=bike94=false;entering=into;origin=at;frame=turn;planted=farSet=false;drawnRoot=null;
                nearAnchor53=farAnchor53=default;
                door127Taken=false;door127Held=0;door127Type=-1;
                if(body!=null){
                    door127SeatZ=body.Seat.z;
                    for(int i=0;i<Cars18.Count;i++)if(Cars18.Body(i)==body){door127Type=i;break;}
                }
                side=Local(outside).x<0?-1:1;
                // Enter from the curb the rider is on, even when the seat is across the bench.
                if(into&&rider127>=0&&Mathf.Abs(Local(outside).x)<.2f)side=rider127==1?-1:1;
                // Back the shoes off the long door arc without moving the reaching shoulder.
                stance57=into&&side<0&&body!=null&&body==Cars18.Body(Cars18.Muscle) ? .025f:0;
                shortStep59=into&&body==null&&touring&&side<0&&still59;
                outer=side<0?rig.left:rig.right;inner=side<0?rig.right:rig.left;
                model=body==null?shell:null;door=-1;piece=null;
                // A rear passenger uses the front opening only in a two-door car.
                bool rear=rider127>0;
                if(rear&&body!=null){
                    rear=false;
                    foreach(var part in body.pieces)if(part.part==(side<0?"door_rl":"door_rr")){rear=true;break;}
                }
                if(body!=null)for(int i=0;i<body.pieces.Length;i++){
                    if(body.pieces[i].part!=(rear?side<0?"door_rl":"door_rr":side<0?"door_fl":"door_fr"))continue;
                    door=i;piece=body.pieces[i];break;
                }
                hinge=touring?doors18Coupe:doors18GT;hinge.x*=side;angle=touring?62:56;
                panel=piece!=null?piece.panel52:model?Doors18.PanelFor52(model,side<0?0:1):default;
                width=body?.width??Mathf.Abs(hinge.x);
                roof=body?.roofInside??(touring?1.28f:1.14f);
                sill=body?.floor??(touring?.19f:.15f);
                stand=body?.Stand??new Vector3(-1.42f,0,.12f);
                stand.x=side*Mathf.Abs(stand.x);
                inside55=outside55=default;
                inside55.start55=Local(side<0?leftPalm55:rightPalm55);
                outside55.start55=Local(side<0?rightPalm55:leftPalm55);
                tangent55=Vector3.zero;
                if(panel.box.size.z>.1f&&piece?.kind!="slide"){
                    stand=Door127Stand(side,panel.box,piece!=null?piece.Pivot:hinge,piece?.open??angle,out tangent55);
                }
                var delta=World(stand)-outside;delta.y=0;
                walk=into?Mathf.Min(1.4f,delta.magnitude/Pace18):0;
                if(!into){
                    // Leaving a borrowed car reparents the driver before the first pose.
                    seat=Local(start);seatTurn=Quaternion.Inverse(frame)*startTurn;seatSize=startSize;
                    first=Local(side<0?rightFoot:leftFoot);second=Local(side<0?leftFoot:rightFoot);
                }
                // Clip stride zero is left heel strike. Count back from the outside heel.
                var set=people20.sets[rig.person.female?1:0];
                float strideSize=rig.stepSize48*startSize;
                float cycle=Folk9Gait.Cycle(set,Pace18/strideSize)*strideSize;
                delta=World(stand)-startRoot;delta.y=0;
                phase=Mathf.Repeat((side<0?0:.5f)-delta.magnitude/Mathf.Max(.3f,cycle),1);
                rig.steps48.Clear48();
            }
            void SaveSeat(){
                seat=Local(rig.pelvis.position);seatTurn=Quaternion.Inverse(frame)*rig.body.rotation;
                seatSize=rig.body.lossyScale.y;
                first=Local(inner.ankle.position);second=Local(outer.ankle.position);
            }
            // Reserve the first and last frames for taking and releasing the grip.
            internal static float Sweep53(float k){
                // Short ramps leave more time for the long doors to travel at steady speed.
                const float r=.18f;
                k=Mathf.Clamp01(k);
                if(k<r)return k*k/(2*r*(1-r));
                if(k>1-r)return 1-(1-k)*(1-k)/(2*r*(1-r));
                return (k-r*.5f)/(1-r);
            }
            internal float Swing(float t)=>Sweep53((t-Take55)/(Open18Long-Take55))*
                (1-Sweep53((t-Close)/(Shut18Long-Release55)));
            internal void ReadPanel(Neighborhood.Open18 open){
                if(open.shown52==null||door<0||door>=open.shown52.Length||!open.shown52[door])return;
                var root=open.shown52[door].parent;
                if((root.position-origin).sqrMagnitude>.25f)return;
                panel=open.panels52[door];drawnRoot=root;
            }
            internal void ReadPanel(Doors18.Swing swing){
                if(swing.On)panel=swing.panel52[side<0?0:1];
            }
            bool Door128RaisedGrip=>piece!=null&&door127Type>=Cars18.Juniper124;
            internal Vector3 GripPoint(bool outside){
                var p=panel.grip;
                if(panel.box.size.z<.1f)p=new Vector3(side*width,sill+.58f,stand.z+.09f);
                var pivot=piece!=null?piece.Pivot:hinge;
                // The mirror sets the bounds. Aim at the center of the raised bar instead.
                if(outside&&Door128RaisedGrip){
                    bool rear=piece.part=="door_rl"||piece.part=="door_rr";
                    p=door127Type switch{
                        Cars18.Juniper124=>rear?new Vector3(.949f,1.072f,-.982f):new Vector3(.918f,1.006f,.038f),
                        Cars18.Granite124=>rear?new Vector3(1.017f,1.170f,-.620f):new Vector3(1.016f,1.149f,.453f),
                        _=>rear?new Vector3(.930f,.795f,-.933f):new Vector3(.920f,.777f,.102f)
                    };
                    p.x*=side;
                }
                if(!outside){
                    p.x-=side*.105f;
                    p.z=Mathf.Lerp(p.z,pivot.z,.48f);
                    p.y-=.055f;
                }
                return p;
            }
            internal Vector3 Handle(bool outside,float swing){
                var p=GripPoint(outside);
                var pivot=piece!=null?piece.Pivot:hinge;
                if(piece!=null&&piece.kind=="slide")p+=piece.Axis*(piece.open*swing);
                else p=pivot+Quaternion.AngleAxis(-side*(piece?.open??angle)*swing,Vector3.up)*(p-pivot);
                if(model)return model.TransformPoint(p);
                if(drawnRoot&&drawnRoot.gameObject.activeSelf&&(drawnRoot.position-origin).sqrMagnitude<.25f)
                    return drawnRoot.TransformPoint(p);
                return World(p);
            }
            void Scale(float size)=>rig.body.localScale=Vector3.one*(size/(rig.body.parent?rig.body.parent.lossyScale.y:1));
            internal void Pose(Homecoming game,Vector3 at,Quaternion turn,float time,float dt){
                origin=at;frame=turn;
#if AMHERST_TESTS
                limited53=crossingNear53=crossingFar53=false;
#endif
                float t=time-walk;
                float u=Mathf.Clamp01((t-Open18Long)/Climb18Long);
                float inside=entering?u:1-u;
                var end=rig.pelvis.position;var endTurn=rig.body.rotation;
                float endSize=rig.body.lossyScale.y;
                if(entering)SaveSeat();
                if(time<=0){
                    outerDown=innerDown=approaching=false;
                    Scale(startSize);rig.body.rotation=startTurn;
                    for(int i=0;i<bones.Count;i++)bones[i].localRotation=source[i];
                    rig.body.position+=start-rig.pelvis.position;
                    return;
                }
                for(int i=0;i<bones.Count;i++)destination[i]=bones[i].localRotation;
                var facing=frame*Quaternion.Euler(0,side*12,0);
                float size=entering?startSize:endSize;
                if(!planted){
                    ground=World(stand);
                    ground.y=entering?startRoot.y:rig.body.position.y;
                    if(rig==game.activePerson){
                        float surface=game.FootSurface(ground);
                        if(Mathf.Abs(surface-ground.y)<.35f)ground.y=surface+.009f;
                    }
                    nearPlant=ground+frame*new Vector3(-side*.125f,inner.heelHeight*size,-.10f-stance57);
                    farPlant=ground+frame*new Vector3(side*.125f,outer.heelHeight*size,.10f-stance57);
                    var forward=Vector3.ProjectOnPlane(facing*Vector3.forward,Vector3.up).normalized;
                    door127Near=Door127Ground(game,ref nearPlant,inner,size,forward);
                    door127Far=Door127Ground(game,ref farPlant,outer,size,forward);
                    planted=true;
                }
                var street=ground;
                float leave=entering?0:Ease(End-Release55-.035f,End,t);
                approaching=entering&&t<-.18f;
                if(entering&&t<.10f){
                    float k=walk>.001f?Mathf.Clamp01(time/walk):1;
                    k+=.18f*k*(1-k);
                    var way=street-startRoot;way.y=0;
                    var ahead=way.sqrMagnitude>.03f?Quaternion.LookRotation(way):facing;
                    var direction=Quaternion.Slerp(Quaternion.Slerp(startTurn,ahead,Ease(0,.19f,time)),facing,Ease(Mathf.Max(-walk,-.27f),.08f,t));
                    Scale(size);
                    rig.body.SetPositionAndRotation(Vector3.Lerp(startRoot,street,k),direction);
                    game.FolkSteps48(rig,time,dt,walk>.001f?way.magnitude/walk:0,
                        stride:phase,brake:t>-.18f,boarding52:true);
                    // Fade out the stop clip before the fixed stance takes over.
                    if(t>-.18f)rig.idle.Apply(0,Ease(-.18f,.10f,t));
                    float blend=Ease(0,.19f,time);
                    for(int i=0;i<bones.Count;i++)bones[i].localRotation=Quaternion.Slerp(source[i],bones[i].localRotation,blend);
                    rig.body.position+=Vector3.Lerp(start,rig.pelvis.position,blend)-rig.pelvis.position;
                    var steps=rig.steps48;
                    if(approaching)game.Folk9Stand(rig,ref steps.soles,steps.gait,Mathf.Lerp(startRoot.y,street.y,k),size,dt);
                }else{
                    Scale(size);
                    rig.body.SetPositionAndRotation(street,facing);
                    rig.idle.Apply(0);
                }
                float settle=entering?Ease(Mathf.Max(-walk,-.18f),.10f,t):1-leave;
                if(entering&&!farSet&&t>=-.18f){
                    if(time<=dt||walk<=.18f){
                        nearFrom=inner.ankle.position;farFrom=outer.ankle.position;
                    }
                    if(walk<dt){
                        nearFrom=side<0?rightFoot:leftFoot;
                        farFrom=side<0?leftFoot:rightFoot;
                    }
                    // Finish the stride before transferring weight to the two door marks.
                    nearFrom=Outside53(nearFrom);
                    farFrom=Outside53(farFrom);
                    farSet=true;
                }
                var standing=street+Vector3.up*(.98f*size*rig.stature);
                var uprightHip53=rig.pelvis.position;
                if(entering&&farSet){
                    var center53=Vector3.Lerp(startRoot,street,walk>0?time/walk:1);
                    uprightHip53.y=Mathf.Lerp(uprightHip53.y,center53.y+standing.y-street.y,Ease(-.18f,-.04f,t));
                }
                var hip=Vector3.Lerp(uprightHip53,standing,settle);
                var rotation=Quaternion.Slerp(rig.body.rotation,facing,settle);
                if(!entering){
                    // The walker may already be running. Keep the shoulder by the latch until release.
                    hip=Vector3.Lerp(standing,end,Ease(End-Release55,End,t));
                    rotation=Quaternion.Slerp(facing,endTurn,leave);
                }
                float sit=Ease(.12f,.94f,inside);
                for(int i=0;i<bones.Count;i++){
                    var b=bones[i];
                    var upright=entering?b.localRotation:Quaternion.Slerp(b.localRotation,destination[i],leave);
                    b.localRotation=Quaternion.Slerp(upright,entering?destination[i]:source[i],sit);
                }
                // Restore walking size before the first sole takes weight.
                Scale(Mathf.Lerp(size,seatSize,entering?sit:Ease(Plant124First,.94f,inside)));
                rig.body.rotation=Quaternion.Slerp(rotation,frame*seatTurn,sit);
                float begin55=entering?Mathf.Max(-walk,-.22f):0;
                float open=Ease(begin55,Take55,t)*(1-Ease(Open18Long,Open18Long+.28f,t));
                float close=Ease(Close-.32f,Close,t)*(1-Ease(End-Release55,End,t));
                float within=entering?close:open,outside=entering?open:close;
                if(forced94)within=outside=0;
                float swing53=Swing(t);
                // Shift weight along the door, leaving the planted soles behind its edge.
                hip+=frame*tangent55*(outside*.46f*(swing53-.5f));
                var pull53=Local(Handle(false,swing53));
                var bench=seat;
                // A passenger-side reach needs the whole swing to cross the bench.
                bool across127=side*seat.x<-.12f&&!forced94;
                float slide=0;
                if(across127){
                    // Keep the hips near the opening until the trailing leg clears the sill.
                    float cross=Door128RaisedGrip?Ease(0,2f/3f,inside):
                        entering?Ease(Open18Long,1.05f,t):1-Ease(.61f,Close,t);
                    slide=cross*(entering?1-Sweep53((t-(End-.44f))/.44f):Sweep53(t/.44f));
                    bench.x=Mathf.Lerp(seat.x,side*(width-.18f),slide);
                    bench.z+=.06f*slide;
                }else if(!forced94){
                    slide=entering?Ease(Open18Long+.14f,Close-.06f,t)*(1-Ease(End-Release55,End,t)):
                        Ease(0,Take55,t)*(1-Ease(Open18Long+.08f,Open18Long+.54f,t));
                    bench.x=Mathf.Lerp(seat.x,side*Mathf.Min(width-.12f,side*pull53.x-.34f),slide);
                    bench.z+=slide*Mathf.Clamp(pull53.z-seat.z-.27f,0,.24f);
                }
                var cushion=World(bench);
                float descent=Ease(.075f,.435f,inside);
                Vector3 down=Vector3.Lerp(hip,cushion,descent);
                // Spread the crossing over the climb so long doors need no midstride lunge.
                hip=Vector3.Lerp(hip,cushion,Sweep53((inside-.21f)/.74f));
                hip.y=down.y;
                if(forced94){
                    // Catch the weight on the outside foot, then bring the trailing foot through.
                    float catch97=Mathf.Sin(Mathf.PI*Ease(.44f,1,u));
                    hip+=frame*new Vector3(side*.10f,-.075f,-.045f)*catch97;
                }
                float tuck=Mathf.Sin(Mathf.PI*inside);
                rig.spine.rotation=Quaternion.AngleAxis(29*tuck,rig.body.right)*
                    Quaternion.AngleAxis(side*13*tuck,frame*Vector3.forward)*rig.spine.rotation;
                rig.body.position+=hip-rig.pelvis.position;
                // Let the shoulders follow the latch instead of stretching a straight elbow.
                if(outside>0)Lean(inner,Handle(true,swing53),outside);
                if(within>0)Lean(outer,Handle(false,swing53),within);
                float reach128=Door128RaisedGrip?(swing53>0?Ease(0,.5f,outside):outside):0;
                var door127=new Exit125Door{origin=origin,frame=frame,side=side,panel=piece,swing=swing53};
                float size128=rig.WorldSize;
                if(piece!=null&&(swing53>0||reach128>0)){
                    if(swing53>0)rig.body.position+=door127.Clear(rig.pelvis.position,.135f*size128);
                    if(reach128>0)Door128Reach(in door127,.14f*size128,reach128);
                }
                float crown=(rig==game.activePerson?game.TravelerCrown/game.driver.localScale.y:.239f*rig.stature)*rig.body.lossyScale.y;
                float sit131=1-Ease(.90f,1,inside);
                rig.body.position+=door127.Board131Head(rig.head.position,crown,width,roof,
                    Ease(0,.21f,inside)*sit131,Door128RaisedGrip?descent*sit131:0,
                    swing53>0&&reach128<1?.14f*size128:0);
                outerDown=innerDown=false;
                if(settle>0||entering&&farSet){
                    float lead=Mathf.InverseLerp(.035f,.70f,inside),trail=Mathf.InverseLerp(Plant124First,.99f,inside);
#if AMHERST_TESTS
                    crossingNear53=lead>0&&lead<1;
                    crossingFar53=trail>0&&trail<1;
#endif
                    // Carry the heels through the footwell before lifting them over the sill.
                    var shift127=across127?bench-seat:Vector3.zero;
                    var near=Foot(nearPlant,first+shift127,lead,inner,size);
                    var far=Foot(farPlant,second+shift127,trail,outer,size);
                    if(forced94){
                        float step=Ease(.55f,.96f,u);
                        near+=frame*new Vector3(-side*.13f*(1-step)*Ease(.30f,.55f,u),.095f*Mathf.Sin(Mathf.PI*step),0);
                    }
                    float plant=entering?Ease(Mathf.Max(-walk,-.18f),.034f,t):1-Ease(End-Release55,End,t);
                    float weight=entering?Ease(Mathf.Max(-walk,-.095f),.115f,t):1-Ease(End-Release55-.04f,End-.02f,t);
                    innerDown=plant>=1&&lead==0;outerDown=weight>=1&&trail==0;
                    // The last shoe clears the pavement on its way to the loaded stance.
                    if(entering){
                        near=Vector3.Lerp(nearFrom,near,plant);
                        far=Vector3.Lerp(farFrom,far,weight);
                        near.y+=.055f*Mathf.Sin(Mathf.PI*plant);
                        far.y+=.085f*Mathf.Sin(Mathf.PI*weight);
                    }else{
                        near.y+=.06f*Mathf.Sin(Mathf.PI*plant);
                        far.y+=.09f*Mathf.Sin(Mathf.PI*weight);
                    }
                    float sink=entering?Mathf.Max(Folk9Drop(inner,near)*plant*(1-lead),Folk9Drop(outer,far)*weight*(1-trail)):
                        Plant124Drop(near,far,plant,weight,lead,trail);
                    rig.body.position-=Vector3.up*sink;
                    float land53=Ease(-.18f,-.05f,t);
                    // The seated clip moves with the hips. Keep the pedals fixed until the slide ends.
                    float hold57=Ease(0,.3f,slide);
                    Leg(inner,near,entering?land53:plant,lead,hold57);
                    Leg(outer,far,entering?land53:weight,trail,hold57);
                }

                var nearGoal53=nearPlant;var farGoal53=farPlant;
                bool nearTip53=false,farTip53=false;
                if(approaching){
                    nearFrom=inner.ankle.position;farFrom=outer.ankle.position;
                    var soles=rig.steps48.soles;
                    nearTip53=(side<0?soles.right:soles.left).OnToe;
                    farTip53=(side<0?soles.left:soles.right).OnToe;
                    nearGoal53=nearTip53?inner.toe.position:nearFrom;
                    farGoal53=farTip53?outer.toe.position:farFrom;
                    innerDown=(side<0?soles.right:soles.left).Planted;
                    outerDown=(side<0?soles.left:soles.right).Planted;
                }
                nearGoal53=nearAnchor53.Goal53(inner,innerDown,nearTip53,nearGoal53);
                farGoal53=farAnchor53.Goal53(outer,outerDown,farTip53,farGoal53);
                var nearTurn53=inner.ankle.rotation;var farTurn53=outer.ankle.rotation;
                // Only the walk cycle needs a second solve as the support moves to the toe.
                if(approaching&&innerDown)Plant53(inner,nearGoal53,nearTurn53);
                if(approaching&&outerDown)Plant53(outer,farGoal53,farTurn53);
                float first55=Mathf.InverseLerp(begin55,Take55,t);
                float last55=Mathf.InverseLerp(Close-.32f,Close,t);
                Grip55(inner,Handle(true,swing53),outside,entering?first55:last55,dt,ref outside55);
                Grip55(outer,Handle(false,swing53),within,entering?last55:first55,dt,ref inside55);
#if AMHERST_TESTS
                var hand53=outside>within?inner:outer;
                palmBefore53=Arms29Palm(hand53);
                nearBefore53=Support53(inner);farBefore53=Support53(outer);
#endif
                Limit(dt);
                // Transfer the support error to the root instead of snapping the knee back.
                if(innerDown!=outerDown){
                    var error=innerDown?nearAnchor53.Board131Error(inner):farAnchor53.Board131Error(outer);
                    // On exit the first heel bears the weight until the other one lands.
                    if(entering)error.y=0;
                    rig.body.position+=error;
                }
                if(approaching){
                    if(innerDown)nearAnchor53.Board131Roll(inner);
                    if(outerDown)farAnchor53.Board131Roll(outer);
                }
                if(forced94)game.Plant97(rig,side<0?outerDown:innerDown,side<0?innerDown:outerDown,false);
                if(outside<=0)Trace55(inner,dt,ref outside55);
                if(within<=0)Trace55(outer,dt,ref inside55);
#if AMHERST_TESTS
                limited53=settling;
                palmAfter53=Arms29Palm(hand53);
                nearAfter53=Support53(inner);farAfter53=Support53(outer);
#endif
            }
            void Door128Reach(in Exit125Door door128,float radius,float weight){
                // The head can cross the rear corner as the shoulder follows the raised grip.
                // Use the hips to choose one side of the panel for the whole torso.
                var box=piece.panel52.box;
                if(box.size.z<=.1f)return;
                var hips=door128.PanelPoint(rig.pelvis.position);
                var edge=box.ClosestPoint(hips);
                var normal=hips-edge;
                normal.y=0;
                normal.Normalize();
                var head=rig.head.position;
                float gap=Vector3.Dot(door128.PanelPoint(head)-edge,normal);
                if(gap>=radius)return;
                var away=frame*(Quaternion.AngleAxis(-side*piece.open*door128.swing,Vector3.up)*normal);
                // Turn above the shoulders first so the planted foot and hand stay in reach.
                var chest=rig.named["Bip01 Spine2"];
                var neck=head-chest.position;
                float shift=radius-gap;
                var turn=Quaternion.FromToRotation(neck,neck+away*shift);
                turn=Quaternion.RotateTowards(Quaternion.identity,turn,28);
                chest.rotation=Quaternion.Slerp(Quaternion.identity,turn,weight)*chest.rotation;
                rig.body.position+=away*Mathf.Max(0,shift*weight-Vector3.Dot(rig.head.position-head,away));
            }
            internal static void Plant53(BodySide leg,Vector3 goal,Quaternion rotation){
                Reach(leg.thigh,leg.knee,leg.ankle,goal,leg.knee.position-leg.thigh.position);
                leg.ankle.rotation=rotation;
            }
            // Keep the rate bound across the first unassisted walking or wheel pose too.
            internal void Limit(float dt){
                settling=false;
                const float rate=890;
                for(int i=0;i<bones.Count;i++){
                    var b=bones[i];
                    var wanted=b.localRotation;
                    var limited=Quaternion.RotateTowards(last[i],wanted,rate*dt);
                    if(Quaternion.Angle(limited,wanted)>.1f)settling=true;
                    b.localRotation=last[i]=limited;
                }
            }
            void Lean(BodySide arm,Vector3 point,float weight)=>Lean94(rig,arm,point,weight,true);
            internal static void Lean94(CastRig rig,BodySide arm,Vector3 point,float weight,bool shift){
                var shoulder=arm.upper.position;
                float reach=Vector3.Distance(shoulder,arm.lower.position)+
                    Vector3.Distance(arm.lower.position,arm.wrist.position)+Vector3.Distance(arm.wrist.position,Arms29Palm(arm))-.065f;
                var line=point-shoulder;
                float over=line.magnitude-reach;
                if(over<=0)return;
                var axis=Vector3.Cross(shoulder-rig.pelvis.position,line);
                float arc=Vector3.Angle(shoulder-rig.pelvis.position,point-rig.pelvis.position);
                float lean=Mathf.Min(arc,Mathf.Min(44,over*125));
                // Share the bend down to the waist so the legs can stay planted.
                var waist=rig.spine.parent;
                waist.rotation=Quaternion.AngleAxis(lean*weight*.55f,axis)*waist.rotation;
                rig.spine.rotation=Quaternion.AngleAxis(lean*weight*.45f,axis)*rig.spine.rotation;
                Arms29Collar(rig,arm,point-arm.upper.position,weight*Mathf.Min(22,over*110));
                if(!shift)return;
                // Follow the long arc with the hips before solving the legs.
                line=point-arm.upper.position;
                rig.body.position+=line.normalized*(weight*Mathf.Clamp(line.magnitude-reach,0,.23f));
            }
            Vector3 Outside53(Vector3 point){
                var p=Local(point);
                p.x=side*Mathf.Max(width+.24f,p.x*side);
                return World(p);
            }
            // Start down as the heel clears the sill. The knee needs time to unfold before contact.
            const float Plant124First=.37f,Plant124Descent=.5f;
            float Plant124Drop(Vector3 near,Vector3 far,float plant,float weight,float lead,float trail){
                float support=Folk9Drop(outer,far)*weight*(1-Ease(0,Plant124Descent,trail));
                float transfer=1-Ease(0,Plant124Descent,lead);
                if(transfer<=0)return support;
                // Ease into the two-foot stance before touchdown so the supporting knee can keep up.
                float drop=Folk9Drop(inner,outerDown?nearPlant:near)*plant;
                return outerDown?Mathf.Lerp(support,Mathf.Max(support,drop),transfer):Mathf.Max(support,drop*transfer);
            }
            Vector3 Foot(Vector3 mark,Vector3 pedal,float k,BodySide leg,float size){
                if(k==0)return mark;
                var outside=Local(mark);
                // Keep the shoe forward of the hip while the knee folds over the sill.
                var crossing=new Vector3(side*width,sill+.165f+leg.heelHeight*size,Mathf.Max(stand.z+.34f,seat.z+.16f));
                var p=Vector3.Lerp(outside,crossing,Ease(.19f,.55f,k));
                p=Vector3.Lerp(p,pedal,Ease(.55f,.98f,k));
                float liftEnd=!entering?Plant124Descent:Door128RaisedGrip&&leg==outer?.36f:.31f;
                p.y=Mathf.Lerp(outside.y,crossing.y,Ease(0,liftEnd,k));
                p.y=Mathf.Lerp(p.y,pedal.y,Ease(.74f,1,k));
                // Keep the heel up until the whole shoe has crossed the lip.
                float edge57=Mathf.Abs(p.x*side-width);
                float lift57=sill+.065f+leg.heelHeight*size;
                float over131=1-Ease(.10f,.22f,edge57);
                float clear57=Ease(0,.12f,k)*(1-Ease(.88f,1,k))*over131;
                p.y=Mathf.Lerp(p.y,Mathf.Max(p.y,lift57),clear57);
                // The bench can carry a low pedal target back over the lip after the step ends.
                if(k>.74f&&over131>0){
                    float sole=sill+leg.heelHeight*rig.body.lossyScale.y+.015f;
                    p.y=Mathf.Lerp(p.y,Mathf.Max(p.y,sole),over131);
                }
                // The toe can still straddle the lip as the ankle turns down toward the pedal.
                if(shortStep59)p.y+=.045f*Ease(.12f,.34f,k)*(1-Ease(.93f,1,k));
                return World(p);
            }
            Quaternion Door127Ground(Homecoming game,ref Vector3 mark,BodySide leg,float size,Vector3 forward){
                var flat=game.Door127Sole(mark,forward,out float y);
                // A bridge deck can be well above the street below it.
                if(Mathf.Abs(y-ground.y)>.32f)return frame*Quaternion.Euler(0,side*12,0);
                mark.y=y+leg.heelHeight*size;
                return flat;
            }
            void Leg(BodySide leg,Vector3 target,float weight,float swing,float hold57){
                var ankle=leg.ankle;
                var flat53=Quaternion.Slerp(leg==inner?door127Near:door127Far,frame,Ease(0,.43f,swing))*leg.restFoot;
                if(swing==0&&weight>=1){
                    Exit125Leg(rig,leg,target,flat53,0);
                    return;
                }
                var rotation=Quaternion.Slerp(ankle.rotation,flat53,weight*(1-Ease(.58f,1,swing)));
                var bend=Vector3.Slerp(Door127Pole(rig,leg),rig.body.up+rig.body.right*(leg.sign*.18f),Ease(0,.56f,swing));
                if(weight<1) bend=Vector3.Slerp(leg.knee.position-leg.thigh.position,bend,weight);
                float pedal53=Ease(.84f,1,swing);
                bend=Vector3.Slerp(bend,leg.knee.position-leg.thigh.position,pedal53);
                float reach57=weight*Mathf.Lerp(1-pedal53,1,hold57);
                if(reach57>0)Reach(leg.thigh,leg.knee,ankle,Vector3.Lerp(ankle.position,target,reach57),bend);
                ankle.rotation=rotation;
            }
            struct Arm55 {
                internal Vector3 pole55,line55,start55,speed55;
                internal float span55;
                internal Quaternion roll55;
            }
            void Trace55(BodySide arm,float dt,ref Arm55 state){
                var p=Local(Arms29Palm(arm));
                state.speed55=dt>0?(p-state.start55)/dt:Vector3.zero;
                state.start55=p;
            }
            // Turning the chest away from the panel can pull the shoulder off a low handle.
            void Board131Shoulder(BodySide arm,Vector3 point,float weight){
                float reach=Reach64(arm,0)+Vector3.Distance(arm.wrist.position,Arms29Palm(arm))-.001f;
                var shoulder=arm.upper.position;
                if((point-shoulder).sqrMagnitude<=reach*reach||
                   !rig.named.TryGetValue(arm.sign<0?"Bip01 L Clavicle":"Bip01 R Clavicle",out var collar))return;
                var bone=shoulder-collar.position;
                var target=point-collar.position;
                float span=2*bone.magnitude*target.magnitude;
                if(span<.0001f)return;
                float cosine=(bone.sqrMagnitude+target.sqrMagnitude-reach*reach)/span;
                float turn=Vector3.Angle(bone,target)-Mathf.Acos(Mathf.Clamp(cosine,-1,1))*Mathf.Rad2Deg;
                Arms29Collar(rig,arm,target,weight*Mathf.Clamp(turn,0,22));
            }
            void Grip55(BodySide arm,Vector3 point,float weight,float progress,float dt,ref Arm55 state){
                if(weight<=0)return;
                if(arm==inner&&Door128RaisedGrip)Board131Shoulder(arm,point,weight);
                var upper=arm.upper;var lower=arm.lower;var wrist=arm.wrist;
                var shoulder=upper.position;
                var palm=Arms29Palm(arm);
                // Start with the measured palm velocity. The tangent fades to zero at pickup.
                var goal=Vector3.Lerp(palm,point,weight);
                if(progress<1){
                    state.span55+=dt;
                    float left=1-progress;
                    goal=Vector3.Lerp(World(state.start55),point,weight)
                        +frame*state.speed55*(state.span55*left*left);
                }
                // Keep the original arm solve for rigs without a humanoid pass or a running graph.
                if(rig.person.HandTarget(arm.sign>0,goal,Vector3.zero,Ease(0,.45f,weight))){
                    Arms29Curl(arm,1,32*weight);
                    return;
                }
                var line=(goal-shoulder).normalized;
                if(line.sqrMagnitude<.5f)return;
                var clipPole=lower.position-shoulder;
                var pole=clipPole;
                bool first=state.line55.sqrMagnitude<.5f;
                if(!first){
                    // Transport the bend plane through vertical reaches without flipping the elbow.
                    pole=Quaternion.FromToRotation(frame*state.line55,line)*(frame*state.pole55);
                }
                pole=Vector3.ProjectOnPlane(pole,line);
                var rest=frame*new Vector3(arm.sign*.68f,-1,-.62f);
                var aim=Vector3.ProjectOnPlane(Vector3.Lerp(clipPole.normalized,rest,weight),line);
                if(pole.sqrMagnitude<1e-8f)pole=aim;
                if(pole.sqrMagnitude<1e-8f)pole=Vector3.Cross(line,frame*Vector3.right);
                if(aim.sqrMagnitude>1e-6f){
                    float turn=Vector3.SignedAngle(pole,aim,line);
                    pole=Quaternion.AngleAxis(Mathf.Clamp(turn,-140*dt,140*dt),line)*pole;
                }
                state.line55=Quaternion.Inverse(frame)*line;
                state.pole55=Quaternion.Inverse(frame)*pole.normalized;

                // Use the palm as the end of the forearm. A wrist offset from the previous
                // pose misses the latch when the forearm rotates through a large angle.
                var a=upper.localRotation;var b=lower.localRotation;
                var hand=palm-wrist.position;
                wrist.rotation=Quaternion.Slerp(Quaternion.identity,
                    Quaternion.FromToRotation(hand,wrist.position-lower.position),weight)*wrist.rotation;
                var fore=Arms29Palm(arm)-lower.position;
                float u=clipPole.magnitude,v=fore.magnitude;
                float d=Mathf.Clamp(Vector3.Distance(shoulder,goal),Mathf.Abs(u-v)+.001f,u+v-.001f);
                float x=(u*u-v*v+d*d)/(2*d);
                var elbow=line*x+pole.normalized*Mathf.Sqrt(Mathf.Max(0,u*u-x*x));
                // Carry the upper arm's roll with the bend plane instead of re-aiming from idle.
                var basis=Quaternion.LookRotation(elbow,Vector3.Cross(line,pole));
                if(first)state.roll55=Quaternion.Inverse(basis)*Quaternion.FromToRotation(clipPole,elbow)*upper.rotation;
                upper.rotation=basis*state.roll55;
                lower.rotation=Quaternion.FromToRotation(Arms29Palm(arm)-lower.position,line*d-elbow)*lower.rotation;
                // Return the remaining roll to the clip as the hand lets go.
                float roll=Ease(0,.45f,weight);
                upper.localRotation=Quaternion.Slerp(a,upper.localRotation,roll);
                lower.localRotation=Quaternion.Slerp(b,lower.localRotation,roll);
                Arms29Curl(arm,1,32*weight);
            }
        }
    }
}
