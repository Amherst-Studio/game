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
            internal bool entering;
            internal int side,door;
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
            Quaternion startTurn,seatTurn;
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
            Vector3 nearFrom,farFrom;
            Anchor53 nearAnchor53,farAnchor53;
            struct Anchor53 {
                bool loaded53,tip53;
                Vector3 point53;
                internal Vector3 Goal53(BodySide leg,bool down,bool toe,Vector3 mark){
                    var support=toe?leg.toe.position:leg.ankle.position;
                    if(!loaded53||toe!=tip53)point53=mark;
                    loaded53=down;tip53=toe;
                    return leg.ankle.position+(point53-support);
                }
            }
            const float Close=Open18Long+Climb18Long,End=Close+Shut18Long;
            static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            internal Vector3 Local(Vector3 p)=>Quaternion.Inverse(frame)*(p-origin);
            Vector3 World(Vector3 p)=>origin+frame*p;
            internal void Capture(CastRig actor){
                rig=actor;settling=false;
                bones.Clear();source.Clear();last.Clear();destination.Clear();
                foreach(var b in rig.named.Values){
                    if(!b||bones.Contains(b))continue;
                    bones.Add(b);source.Add(b.localRotation);last.Add(b.localRotation);destination.Add(b.localRotation);
                }
                start=rig.pelvis.position;startRoot=rig.body.position;startTurn=rig.body.rotation;startSize=rig.body.lossyScale.y;
                leftFoot=rig.left.ankle.position;rightFoot=rig.right.ankle.position;
            }
            internal void Begin(bool into,Cars18Body body,bool touring,Transform shell,Vector3 at,Quaternion turn,Vector3 outside){
                entering=into;origin=at;frame=turn;planted=farSet=false;drawnRoot=null;
                nearAnchor53=farAnchor53=default;
                side=Local(outside).x<0?-1:1;
                outer=side<0?rig.left:rig.right;inner=side<0?rig.right:rig.left;
                model=body==null?shell:null;door=-1;piece=null;
                if(body!=null)for(int i=0;i<body.pieces.Length;i++){
                    if(body.pieces[i].part!=(side<0?"door_fl":"door_fr"))continue;
                    door=i;piece=body.pieces[i];break;
                }
                hinge=touring?doors18Coupe:doors18GT;hinge.x*=side;angle=touring?62:56;
                panel=piece!=null?piece.panel52:model?Doors18.PanelFor52(model,side<0?0:1):default;
                width=body?.width??Mathf.Abs(hinge.x);
                roof=body?.roofInside??(touring?1.28f:1.14f);
                sill=body?.floor??(touring?.19f:.15f);
                stand=body?.Stand??new Vector3(-1.42f,0,.12f);
                stand.x=side*Mathf.Abs(stand.x);
                var delta=World(stand)-outside;delta.y=0;
                // Preserve the control lock time even when the grip sits farther aft.
                if(panel.box.size.z>.1f)stand.z=panel.grip.z+.14f;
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
            static float Sweep53(float k){
                // Short ramps leave more time for the long doors to travel at steady speed.
                const float r=.18f;
                k=Mathf.Clamp01(k);
                if(k<r)return k*k/(2*r*(1-r));
                if(k>1-r)return 1-(1-k)*(1-k)/(2*r*(1-r));
                return (k-r*.5f)/(1-r);
            }
            internal float Swing(float t)=>Sweep53((t-.12f)/(Open18Long-.12f))*
                (1-Sweep53((t-Close)/(Shut18Long-.10f)));
            internal void ReadPanel(Neighborhood.Open18 open){
                if(open.shown52==null||door<0||door>=open.shown52.Length||!open.shown52[door])return;
                var root=open.shown52[door].parent;
                if((root.position-origin).sqrMagnitude>.25f)return;
                panel=open.panels52[door];drawnRoot=root;
            }
            internal void ReadPanel(Doors18.Swing swing){
                if(swing.On)panel=swing.panel52[side<0?0:1];
            }
            internal Vector3 GripPoint(bool outside){
                var p=panel.grip;
                if(panel.box.size.z<.1f)p=new Vector3(side*width,sill+.58f,stand.z+.09f);
                var pivot=piece!=null?piece.Pivot:hinge;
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
                var facing=frame*Quaternion.Euler(0,-side*31,0);
                float size=entering?startSize:endSize;
                if(!planted){
                    ground=World(stand);
                    ground.y=entering?startRoot.y:rig.body.position.y;
                    if(rig==game.activePerson){
                        float surface=game.FootSurface(ground);
                        if(Mathf.Abs(surface-ground.y)<.35f)ground.y=surface+.009f;
                    }
                    nearPlant=ground+frame*new Vector3(-side*.115f,inner.heelHeight*size,.10f);
                    farPlant=ground+frame*new Vector3(side*.115f,outer.heelHeight*size,-.075f);
                    planted=true;
                }
                var street=ground;
                float leave=entering?0:Ease(1.12f,End,t);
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
                    hip=Vector3.Lerp(standing,end,Ease(1.19f,End,t));
                    rotation=Quaternion.Slerp(facing,endTurn,leave);
                }
                float sit=Ease(.12f,.94f,inside);
                for(int i=0;i<bones.Count;i++){
                    var b=bones[i];
                    var upright=entering?b.localRotation:Quaternion.Slerp(b.localRotation,destination[i],leave);
                    b.localRotation=Quaternion.Slerp(upright,entering?destination[i]:source[i],sit);
                }
                Scale(Mathf.Lerp(size,seatSize,sit));
                rig.body.rotation=Quaternion.Slerp(rotation,frame*seatTurn,sit);
                // Load the outside shoe, then lower the hips before crossing the jamb.
                float load=Ease(.16f,.34f,t)*(1-Ease(.04f,.34f,inside))*(1-Ease(.94f,1.12f,t));
                hip+=frame*Vector3.right*(side*.085f*load);
                // Slide along the bench if boarding through the far door.
                float open=Ease(entering?Mathf.Max(-walk,-.25f):0,.12f,t)*(1-Ease(.36f,.61f,t));
                float close=Ease(.76f,Close,t)*(1-Ease(End-.083f,End,t));
                float within=entering?close:open,outside=entering?open:close;
                float swing53=Swing(t);
                var pull53=Local(Handle(false,swing53));
                var bench=seat;
                // Move across the bench before the inside hand takes the pull.
                float slide=entering?Ease(.48f,.99f,t)*(1-Ease(1.18f,End,t)):
                    Ease(0,.12f,t)*(1-Ease(.42f,.88f,t));
                bench.x=Mathf.Lerp(seat.x,side*Mathf.Min(width-.12f,side*pull53.x-.34f),slide);
                bench.z+=slide*Mathf.Clamp(pull53.z-seat.z-.27f,0,.24f);
                var cushion=World(bench);
                Vector3 down=Vector3.Lerp(hip,cushion,Ease(.075f,.435f,inside));
                hip=Vector3.Lerp(hip,cushion,Ease(.25f,.91f,inside));
                hip.y=down.y;
                float tuck=Mathf.Sin(Mathf.PI*inside);
                rig.spine.rotation=Quaternion.AngleAxis(29*tuck,rig.body.right)*
                    Quaternion.AngleAxis(side*13*tuck,frame*Vector3.forward)*rig.spine.rotation;
                rig.body.position+=hip-rig.pelvis.position;
                // Let the shoulders follow the latch instead of stretching a straight elbow.
                if(outside>.001f)Lean(inner,Handle(true,Swing(t)),outside);
                if(within>0)Lean(outer,Handle(false,Swing(t)),within);
                float crown=(rig==game.activePerson?game.TravelerCrown/game.driver.localScale.y:.239f*rig.stature)*rig.body.lossyScale.y;
                float edge=Mathf.Abs(Local(rig.head.position).x*side-width);
                float drop=Mathf.Max(0,Local(rig.head.position).y+crown-roof+.035f);
                rig.body.position-=frame*Vector3.up*(drop*(1-Ease(.16f,.32f,edge))*Ease(0,.21f,inside)*(1-Ease(.90f,1,inside)));
                outerDown=innerDown=false;
                if(settle>0||entering&&farSet){
                    float lead=Mathf.InverseLerp(.035f,.70f,inside),trail=Mathf.InverseLerp(.37f,.99f,inside);
#if AMHERST_TESTS
                    crossingNear53=lead>0&&lead<1;
                    crossingFar53=trail>0&&trail<1;
#endif
                    var near=Foot(Local(nearPlant),first,lead,inner,size);
                    var far=Foot(Local(farPlant),second,trail,outer,size);
                    float plant=entering?Ease(Mathf.Max(-walk,-.18f),.034f,t):1-Ease(1.18f,End,t);
                    float weight=entering?Ease(Mathf.Max(-walk,-.095f),.115f,t):1-Ease(1.10f,1.31f,t);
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
                    float sink=Mathf.Max(Folk9Drop(inner,near)*plant*(1-lead),Folk9Drop(outer,far)*weight*(1-trail));
                    rig.body.position-=Vector3.up*sink;
                    float land53=Ease(-.18f,-.05f,t);
                    Leg(inner,near,entering?land53:plant,lead,facing);
                    Leg(outer,far,entering?land53:weight,trail,facing);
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
                if(approaching&&innerDown)Plant53(inner,nearGoal53,nearTurn53);
                if(approaching&&outerDown)Plant53(outer,farGoal53,farTurn53);
                Hands(t,outside,within);
#if AMHERST_TESTS
                var hand53=outside>within?inner:outer;
                palmBefore53=Arms29Palm(hand53);
                nearBefore53=Support53(inner);farBefore53=Support53(outer);
#endif
                Limit(dt);
#if AMHERST_TESTS
                limited53=settling;
                palmAfter53=Arms29Palm(hand53);
                nearAfter53=Support53(inner);farAfter53=Support53(outer);
#endif
                // Keep the limited bend plane and correct only the remaining contact error.
                if(innerDown)Plant53(inner,nearGoal53,nearTurn53);
                if(outerDown)Plant53(outer,farGoal53,farTurn53);
                if(outside>.7f)Hold53(inner,Handle(true,swing53),outside);
                if(within>.7f)Hold53(outer,Handle(false,swing53),within);
                for(int i=0;i<bones.Count;i++)last[i]=bones[i].localRotation;
            }
            static void Plant53(BodySide leg,Vector3 goal,Quaternion rotation){
                Reach(leg.thigh,leg.knee,leg.ankle,goal,leg.knee.position-leg.thigh.position);
                leg.ankle.rotation=rotation;
            }
            static void Hold53(BodySide arm,Vector3 goal,float weight){
                goal=Vector3.Lerp(Arms29Palm(arm),goal,Ease(.7f,1,weight));
                var pole=arm.lower.position-arm.upper.position;
                Arms29Grab(arm,goal,pole);
            }
            // Keep the rate bound across the first unassisted walking or wheel pose too.
            internal void Limit(float dt){
                settling=false;
                for(int i=0;i<bones.Count;i++){
                    var b=bones[i];
                    float rate=b==inner.knee||b==outer.knee?1190:890;
                    var wanted=b.localRotation;
                    var limited=Quaternion.RotateTowards(last[i],wanted,rate*dt);
                    if(Quaternion.Angle(limited,wanted)>.1f)settling=true;
                    b.localRotation=last[i]=limited;
                }
            }
            void Lean(BodySide arm,Vector3 point,float weight){
                var shoulder=arm.upper.position;
                float reach=Vector3.Distance(shoulder,arm.lower.position)+
                    Vector3.Distance(arm.lower.position,arm.wrist.position)+Vector3.Distance(arm.wrist.position,Arms29Palm(arm))-.025f;
                var line=point-shoulder;
                float over=line.magnitude-reach;
                if(over<=0)return;
                var axis=Vector3.Cross(shoulder-rig.spine.position,line);
                float arc=Vector3.Angle(shoulder-rig.spine.position,point-rig.spine.position);
                float lean=Mathf.Min(arc,Mathf.Min(44,over*230));
                rig.spine.rotation=Quaternion.AngleAxis(lean*weight,axis)*rig.spine.rotation;
                Arms29Collar(rig,arm,point-arm.upper.position,weight*Mathf.Min(22,over*110));
                // Follow the long arc with the hips before solving the legs.
                line=point-arm.upper.position;
                rig.body.position+=line.normalized*(weight*Mathf.Clamp(line.magnitude-reach,0,.23f));
            }
            Vector3 Outside53(Vector3 point){
                var p=Local(point);
                p.x=side*Mathf.Max(width+.24f,p.x*side);
                return World(p);
            }
            Vector3 Foot(Vector3 outside,Vector3 pedal,float k,BodySide leg,float size){
                // Keep the shoe forward of the hip while the knee folds over the sill.
                var crossing=new Vector3(side*width,sill+.105f+leg.heelHeight*size,stand.z+.34f);
                var p=Vector3.Lerp(outside,crossing,Ease(.19f,.55f,k));
                p=Vector3.Lerp(p,pedal,Ease(.55f,.98f,k));
                p.y=Mathf.Lerp(outside.y,crossing.y,Ease(0,.36f,k));
                p.y=Mathf.Lerp(p.y,pedal.y,Ease(.69f,1,k));
                return World(p);
            }
            void Leg(BodySide leg,Vector3 target,float weight,float swing,Quaternion facing){
                var ankle=leg.ankle;
                var flat53=Quaternion.Slerp(facing,frame,Ease(0,.43f,swing))*leg.restFoot;
                var rotation=Quaternion.Slerp(ankle.rotation,flat53,weight*(1-Ease(.58f,1,swing)));
                var bend=Vector3.Slerp(rig.body.forward,rig.body.up,Ease(0,.56f,swing))+rig.body.right*(leg.sign*.18f);
                if(weight<1) bend=Vector3.Slerp(leg.knee.position-leg.thigh.position,bend,weight);
                float pedal53=Ease(.84f,1,swing);
                bend=Vector3.Slerp(bend,leg.knee.position-leg.thigh.position,pedal53);
                if(swing<1)Reach(leg.thigh,leg.knee,ankle,Vector3.Lerp(ankle.position,target,weight*(1-pedal53)),bend);
                ankle.rotation=rotation;
            }
            void Hands(float t,float outside,float within){
                // Support the turn on the seat bolster only while the elbow can stay bent.
                var bolster=World(new Vector3(side*(width-.24f),seat.y+.09f,seat.z+.19f));
                float span=Vector3.Distance(inner.upper.position,inner.lower.position)+
                    Vector3.Distance(inner.lower.position,inner.wrist.position);
                float brace=Ease(.36f,.62f,t)*(1-Ease(.76f,1.04f,t))*
                    (1-Ease(span-.025f,span+.045f,Vector3.Distance(inner.upper.position,bolster)));
                Grip(inner,Vector3.Lerp(Handle(true,Swing(t)),bolster,brace),Mathf.Max(outside,brace));
                Grip(outer,Handle(false,Swing(t)),within);
            }
            void Grip(BodySide arm,Vector3 point,float weight){
                if(weight<=0)return;
                var a=arm.upper.localRotation;var b=arm.lower.localRotation;
                var pole=frame*new Vector3(arm.sign*.68f,-1,-.62f);
                // Keep the wrist in the clip's roll as the hand passes below the shoulder.
                var goal=Vector3.Lerp(Arms29Palm(arm),point,weight);
                Arms29Grab(arm,goal,pole);
                float bend53=Ease(0,.65f,weight);
                arm.upper.localRotation=Quaternion.Slerp(a,arm.upper.localRotation,bend53);
                arm.lower.localRotation=Quaternion.Slerp(b,arm.lower.localRotation,bend53);
                Arms29Curl(arm,1,32*weight);
            }
        }
    }
}
