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
            bool planted,nearSet,farSet;
            Vector3 nearFrom,farFrom;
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
                entering=into;origin=at;frame=turn;planted=nearSet=farSet=false;drawnRoot=null;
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
                if(panel.box.size.z>.1f)stand.z=panel.grip.z-.09f;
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
            internal float Swing(float t)=>Ease(.12f,Open18Long,t)*(1-Ease(Close,End-.115f,t));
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
                float leave=entering?0:Ease(1.08f,End,t);
                approaching=entering&&t<-.14f;
                if(entering&&t<.105f){
                    float k=walk>.001f?Mathf.Clamp01(time/walk):1;
                    k+=.18f*k*(1-k);
                    var way=street-startRoot;way.y=0;
                    var ahead=way.sqrMagnitude>.03f?Quaternion.LookRotation(way):facing;
                    var direction=Quaternion.Slerp(Quaternion.Slerp(startTurn,ahead,Ease(0,.19f,time)),facing,Ease(Mathf.Max(-walk,-.27f),.08f,t));
                    Scale(size);
                    rig.body.SetPositionAndRotation(Vector3.Lerp(startRoot,street,k),direction);
                    game.FolkSteps48(rig,time,dt,walk>.001f?way.magnitude/walk:0,
                        stride:phase,brake:t>-.18f,boarding52:true);
                    float blend=Ease(0,.12f,time);
                    for(int i=0;i<bones.Count;i++)bones[i].localRotation=Quaternion.Slerp(source[i],bones[i].localRotation,blend);
                    rig.body.position+=Vector3.Lerp(start,rig.pelvis.position,blend)-rig.pelvis.position;
                    var steps=rig.steps48;
                    game.Folk9Stand(rig,ref steps.soles,steps.gait,Mathf.Lerp(startRoot.y,street.y,k),size,dt);
                }else{
                    Scale(size);
                    rig.body.SetPositionAndRotation(street,facing);
                    rig.idle.Apply(0);
                }
                float settle=entering?Ease(Mathf.Max(-walk,-.14f),.10f,t):1-leave;
                if(entering&&!farSet&&t>=-.14f){
                    nearFrom=inner.ankle.position;farFrom=outer.ankle.position;
                    if(walk<dt){
                        nearFrom=side<0?rightFoot:leftFoot;
                        farFrom=side<0?leftFoot:rightFoot;
                    }
                    var soles=rig.steps48.soles;
                    // Keep the last supporting heel where the shared walk put it.
                    nearSet=(side<0?soles.right:soles.left).Planted&&(nearFrom-nearPlant).sqrMagnitude<.10f;
                    if(nearSet)nearPlant=nearFrom;
                    farSet=true;
                }
                var standing=street+Vector3.up*(.92f*size*rig.stature);
                var hip=Vector3.Lerp(rig.pelvis.position,standing,settle);
                var rotation=Quaternion.Slerp(rig.body.rotation,facing,settle);
                if(!entering){
                    hip=Vector3.Lerp(standing,end,leave);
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
                float open=Ease(0,.115f,time)*Ease(-.1f,.115f,t)*(1-Ease(.34f,.55f,t));
                float close=Ease(.85f,Close,t)*(1-Ease(End-.115f,End,t));
                float within=entering?close:open,outside=entering?open:close;
                var bench=seat;
                float lateral=Mathf.Max(0,width-.40f-side*seat.x);
                float slide=entering?Ease(.52f,.93f,t)*(1-Ease(1.16f,End,t)):
                    Ease(0,.19f,t)*(1-Ease(.43f,.85f,t));
                bench.x+=side*lateral*slide;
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
                float edge=Local(rig.head.position).x*side-width;
                float drop=Mathf.Max(0,Local(rig.head.position).y+crown-roof+.035f);
                rig.body.position-=frame*Vector3.up*(drop*(1-Ease(.16f,.43f,edge))*Mathf.Max(settle,inside)*(1-Ease(.90f,1,inside)));
                outerDown=innerDown=false;
                if(settle>0||entering&&farSet){
                    float lead=Ease(.055f,.67f,inside),trail=Ease(.44f,.985f,inside);
                    var near=Foot(Local(nearPlant),first,lead,inner,size);
                    var far=Foot(Local(farPlant),second,trail,outer,size);
                    float plant=entering?nearSet?1:Ease(Mathf.Max(-walk,-.14f),.012f,t):1-Ease(1.14f,End,t);
                    float weight=entering?Ease(Mathf.Max(-walk,-.065f),.115f,t):1-Ease(1.06f,1.285f,t);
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
                    Leg(inner,near,entering?1:plant,lead,facing);
                    Leg(outer,far,entering?1:weight,trail,facing);
                }
                if(entering&&farSet&&t<-.065f)outerDown=true;
                if(approaching){
                    var soles=rig.steps48.soles;
                    innerDown=(side<0?soles.right:soles.left).Planted;
                    outerDown=(side<0?soles.left:soles.right).Planted;
                }
                Hands(t,outside,within);
                Limit(dt);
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
                rig.spine.rotation=Quaternion.AngleAxis(Mathf.Min(40,over*170)*weight,axis)*rig.spine.rotation;
                Arms29Collar(rig,arm,point-arm.upper.position,weight*Mathf.Min(22,over*110));
            }
            Vector3 Foot(Vector3 outside,Vector3 pedal,float k,BodySide leg,float size){
                var crossing=new Vector3(side*width,sill+.14f+leg.heelHeight*size,stand.z+.16f);
                // Lift before crossing, then extend toward the pedal.
                var p=Vector3.Lerp(outside,crossing,Ease(0,.5f,k));
                p=Vector3.Lerp(p,pedal,Ease(.5f,1,k));
                p.y=Mathf.Lerp(outside.y,crossing.y,Ease(0,.39f,k));
                p.y=Mathf.Lerp(p.y,pedal.y,Ease(.62f,1,k));
                return World(p);
            }
            void Leg(BodySide leg,Vector3 target,float weight,float swing,Quaternion facing){
                var ankle=leg.ankle;
                var rotation=Quaternion.Slerp(ankle.rotation,facing*leg.restFoot,weight*(1-swing));
                var bend=rig.body.forward+rig.body.right*(leg.sign*.18f);
                if(weight<1) bend=Vector3.Slerp(leg.knee.position-leg.thigh.position,bend,weight);
                if(swing<1)Reach(leg.thigh,leg.knee,ankle,Vector3.Lerp(ankle.position,target,weight),bend);
                ankle.rotation=rotation;
            }
            void Hands(float t,float outside,float within){
                float brace=Ease(.34f,.55f,t)*(1-Ease(.85f,Close,t));
                var edge=World(new Vector3(side*width,roof-.035f,stand.z+.20f));
                Grip(inner,Vector3.Lerp(Handle(true,Swing(t)),edge,brace),Mathf.Min(1,outside+brace));
                Grip(outer,Handle(false,Swing(t)),within);
            }
            void Grip(BodySide arm,Vector3 point,float weight){
                if(weight<=0)return;
                var a=arm.upper.localRotation;var b=arm.lower.localRotation;var c=arm.wrist.localRotation;
                Vector3 line=point-arm.upper.position;
                var pole=frame*new Vector3(arm.sign*.48f,-1,-.42f);
                // Keep the palm roll stable as the handle passes below the shoulder.
                var up=frame*Vector3.up;
                var along=Vector3.ProjectOnPlane(line,up)+frame*Vector3.forward*.14f;
                var direction=Vector3.Slerp(line.normalized,along.normalized,.36f);
                Arms29Grip(arm,point,pole,direction,up);
                var hold=arm.wrist.rotation;
                Reach(arm.upper,arm.lower,arm.wrist,point-(Arms29Palm(arm)-arm.wrist.position),pole);
                arm.wrist.rotation=hold;
                arm.upper.localRotation=Quaternion.Slerp(a,arm.upper.localRotation,weight);
                arm.lower.localRotation=Quaternion.Slerp(b,arm.lower.localRotation,weight);
                arm.wrist.localRotation=Quaternion.Slerp(c,arm.wrist.localRotation,weight);
                Arms29Curl(arm,1,32*weight);
            }
        }
    }
}
