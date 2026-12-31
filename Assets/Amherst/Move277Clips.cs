using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Same order as the Blender actions. Each row has torso, two limbs and contacts.
        enum Clip277 { Idle,Start,Walk,Stop,Jog,Build,Sprint,Brake,Stand90,Stand180,Walk90,Walk180,
            Run90,Run180,Back,Side,Up,Down,Rise,Descend,Jump,Leap,Fall,Soft,Hard,Vault,Climb,Low,Squat,Count }
        const int width277=26,rows277=65;
        ResourceRequest request277;
        float[] tracks277;
        int loaded277;
        bool Ready277(){
            if(tracks277!=null)return true;
            if(Valley.Headless)return false;
            if(request277==null){request277=Resources.LoadAsync<TextAsset>("Anim277");return false;}
            if(!request277.isDone)return false;
            if(loaded277==0){loaded277=Time.frameCount;return false;}
            if(loaded277==Time.frameCount)return false;
            var asset=request277.asset as TextAsset;
            if(!asset||asset.dataSize!=width277*rows277*(int)Clip277.Count*4){
                if(loaded277!=-1)Debug.LogError("AMHERST Anim277 clip table is missing or incomplete");
                loaded277=-1;
                return false;
            }
            tracks277=new float[width277*rows277*(int)Clip277.Count];
            asset.GetData<float>().CopyTo(tracks277);
            request277=null;
            return true;
        }

        readonly struct Sample277 {
            readonly float[] data;
            readonly int at;
            readonly float blend,weight277;
            readonly int other277;
            internal Sample277(float[] data,Clip277 clip,float phase,Clip277 other=Clip277.Idle,float weight=0){
                this.data=data;
                float frame=Mathf.Clamp01(phase)*(rows277-1);
                int i=Mathf.Min(rows277-2,(int)frame);
                at=((int)clip*rows277+i)*width277;
                blend=frame-i;
                weight277=weight;
                other277=((int)other*rows277+i)*width277;
            }
            internal float At(int column){
                float a=Mathf.LerpUnclamped(data[at+column],data[at+width277+column],blend);
                if(weight277<=0)return a;
                float b=Mathf.LerpUnclamped(data[other277+column],data[other277+width277+column],blend);
                return Mathf.LerpUnclamped(a,b,weight277);
            }
            internal byte Feet=>(byte)data[(weight277>.5f?other277:at)+25+(blend>=.5f?width277:0)];
        }

        // Retarget endpoints in meters. Retain the recorded twist and finger curls.
        static void Limb277(BodySide side,Transform root,in Sample277 sample,float size,float legs,float arms,bool mirror,float pump){
            int k=(side.sign<0)^mirror?9:17;
            var right=root.right;
            if(legs>0){
                var goal=root.position+root.forward*(size*sample.At(k+2))+right*(size*side.sign*sample.At(k))+
                    Vector3.up*(side.heelHeight+size*sample.At(k+1));
                var foot=Quaternion.AngleAxis(sample.At(k+3),right)*root.rotation*side.restFoot;
                var q=Quaternion.Slerp(side.ankle.rotation,foot,legs);
                Reach(side.thigh,side.knee,side.ankle,Vector3.Lerp(side.ankle.position,goal,legs),root.forward+right*(side.sign*.085f),6);
                side.ankle.rotation=q;
            }
            if(arms<=0)return;
            float swing=sample.At(k+4);
            var upper=Quaternion.AngleAxis(-swing,right)*Quaternion.AngleAxis(side.sign*sample.At(k+6),root.forward)*Vector3.down;
            var lower=Quaternion.AngleAxis(-swing-sample.At(k+5),right)*Quaternion.AngleAxis(side.sign*3,root.forward)*Vector3.down;
            var shoulder=side.upper;
            var elbow=side.lower;
            var hand=side.wrist;
            shoulder.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(elbow.position-shoulder.position,upper),arms)*shoulder.rotation;
            elbow.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(hand.position-elbow.position,lower),arms)*elbow.rotation;
            if(pump>0){
                var line=side.digits[2,0].position-hand.position;
                var target=Quaternion.AngleAxis(sample.At(k+7),right)*lower;
                hand.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(line,target),pump)*hand.rotation;
            }else hand.rotation=Quaternion.AngleAxis(sample.At(k+7)*arms,right)*hand.rotation;
        }

        static void Shape277(CastRig rig,Transform root,in Sample277 sample,float legs,float arms,float spine,bool mirror,bool airborne=false,float pump=0){
            float size=rig.WorldSize;
            float sign=mirror?-1:1;
            var up=Vector3.up;
            var right=root.right;
            var delta=root.position-rig.pelvis.position;
            // Danny's positive lateral axis points left in the authoring rig.
            var load=right*(Vector3.Dot(delta,right)-size*sample.At(0)*sign);
            if(!airborne)load+=up*(delta.y+size*sample.At(1));
            rig.pelvis.position+=load*spine;
            float twist=sample.At(4)*sign*spine;
            rig.pelvis.rotation=Quaternion.AngleAxis(-.46f*twist,up)*rig.pelvis.rotation;
            var bend=Quaternion.AngleAxis((sample.At(2)-2)*spine,right)*
                Quaternion.AngleAxis(-sample.At(3)*sign*spine,root.forward)*Quaternion.AngleAxis(twist,up);
            rig.spine.rotation=bend*rig.spine.rotation;
            rig.head.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.Inverse(bend),.82f)*rig.head.rotation;
            if(pump>0){
                // The base run already leans. Match the chest angle instead of adding to it.
                var chest=(rig.left.upper.position+rig.right.upper.position)*.5f-rig.pelvis.position;
                float pitch=Mathf.Atan2(Vector3.Dot(chest,root.forward),chest.y)*Mathf.Rad2Deg;
                float correction=(sample.At(2)-pitch)*pump;
                rig.spine.rotation=Quaternion.AngleAxis(correction,right)*rig.spine.rotation;
                rig.head.rotation=Quaternion.AngleAxis(-correction*.82f,right)*rig.head.rotation;
            }
            Limb277(rig.left,root,sample,size,legs,arms,mirror,pump);
            Limb277(rig.right,root,sample,size,legs,arms,mirror,pump);
        }

        struct Motion277 {
            internal int key;
            internal Clip277 prior300;
            internal float Fade300(float seconds){
                if(clip==Clip277.Stand90)return Mathf.Max(seconds,.38f);
                if(prior300==Clip277.Stand90)return Mathf.Max(seconds,.2f);
                if(clip==Clip277.Squat||prior300==Clip277.Squat)return Mathf.Max(seconds,.4f);
                if(clip==Clip277.Up||prior300==Clip277.Up)return Mathf.Max(seconds,.29f);
                return seconds;
            }
            internal float time,grade;
            internal Clip277 clip;
            internal bool mirror;
            float previous,angle,turn,turnTime,turnSpeed,side;
            internal float low;
            internal bool known;
            float tread277;
            internal float Cycle277(Homecoming game,Transform root,float speed,float size,Vector3 travel,float crouch){
                tread277=0;
                if(speed<.02f)return 0;
                if(game.town!=null){
                    float run=game.town.Move277Run(Move10Map(root.position),Move10Map(travel).normalized,out tread277);
                    if(run>.12f)return run*2;
                }
                if(crouch>.5f)return size*1.254f;
                float z=Vector3.Dot(travel,root.forward);
                if(Mathf.Abs(Vector3.Dot(travel,root.right))>Mathf.Abs(z))return size*.83f;
                if(z<0)return size*1.32f;
                return Move277Stride(speed,size);
            }
            internal void Ground(Homecoming game,CastRig rig,Transform root,ref Folk9Gait gait,Step20 step,
                float speed,float dt,float clock,float crouch,bool free,float rise,Vector3 travel,bool fast){
                if(!game.Ready277())return;
                float bearing=root.eulerAngles.y;
                float rate=known&&dt>0?Mathf.DeltaAngle(angle,bearing)/dt:0;
                angle=bearing;
                float slope=dt>0?Mathf.Clamp(rise/Mathf.Max(.006f,dt*speed),-.6f,.6f):0;
                grade=Mathf.Lerp(grade,slope,1-Mathf.Exp(-dt*8));
                turn=Mathf.Lerp(turn,rate,1-Mathf.Exp(-dt*21));
                float phase=Mathf.Repeat(gait.phase,1);
                float dx=Vector3.Dot(travel,root.right),dz=Vector3.Dot(travel,root.forward);
                side=Mathf.Lerp(side,Mathf.Abs(dx)>Mathf.Abs(dz)?Mathf.Sign(dx):0,1-Mathf.Exp(-dt*16));
                low=Mathf.MoveTowards(low,crouch,dt*4);
                bool hero=root==game.walker;
                if(hero&&game.move277Turning){
                    turnTime=game.move277TurnLength-game.move277TurnTime;
                    turnSpeed=game.move277Angle;
                }else if(!hero&&Mathf.Abs(turn)>135&&turnTime<=0){
                    turnTime=.38f;turnSpeed=Mathf.Sign(turn)*(Mathf.Abs(turn)>330?180:90);
                }else turnTime=hero?0:turnTime-dt;
                Clip277 next;
                bool flip=false;
                if(turnTime>0){
                    bool reverse=Mathf.Abs(turnSpeed)>125;
                    next=speed<.1f&&step==Step20.Rest?Clip277.Stand90:fast||speed>2.4f?Clip277.Run90:Clip277.Walk90;
                    if(reverse)next++;
                    flip=turnSpeed<0;
                }else if(step==Step20.Rest)next=low>.1f?Clip277.Squat:Clip277.Idle;
                else if(low>.1f)next=Clip277.Low;
                else if(Mathf.Abs(side)>.5f){next=Clip277.Side;flip=side>0;}
                else if(dz<-.0001f&&Mathf.Abs(dx)<-dz)next=Clip277.Back;
                else if(tread277!=0)next=tread277>0?Clip277.Up:Clip277.Down;
                else if(Mathf.Abs(grade)>.22f)next=grade>0?Clip277.Up:Clip277.Down;
                else if(Mathf.Abs(grade)>.062f)next=grade>0?Clip277.Rise:Clip277.Descend;
                else if(step==Step20.Start||step==Step20.Move&&clip==Clip277.Build&&
                    (hero?game.m10InRun:speed>3.8f)&&time<.89f)next=fast?Clip277.Build:Clip277.Start;
                else if(step==Step20.Stop)next=clip==Clip277.Brake||previous>2.4f?Clip277.Brake:Clip277.Stop;
                else next=speed<2.5f?Clip277.Walk:speed<5.1f?Clip277.Jog:Clip277.Sprint;
                bool loop=next is Clip277.Walk or Clip277.Jog or Clip277.Sprint;
                bool change=!known||next!=clip||mirror!=flip;
                if(change){
                    // Walking owns a straight-leg stance that must fade out into the jog.
                    if(!loop||next==Clip277.Walk||!(clip is Clip277.Jog or Clip277.Sprint))key++;
                    prior300=clip;time=0;clip=next;mirror=flip;
                }
                known=true;previous=speed;time+=dt;
                bool idle=next is Clip277.Idle or Clip277.Squat;
                if(idle)phase=Mathf.Repeat(clock/(next==Clip277.Idle?4:3.6f),1);
                else if(turnTime>0)phase=1-turnTime/(hero?game.move277TurnLength:.38f);
                else if(next is Clip277.Start or Clip277.Build or Clip277.Stop or Clip277.Brake)
                    phase=time/(next switch{Clip277.Start=>.4f,Clip277.Build=>.9f,Clip277.Stop=>.32f,_=>.5f});
                GroundShape277(game,rig,root,ref gait,next,phase,speed,free,flip);
            }

            internal void GroundShape277(Homecoming game,CastRig rig,Transform root,ref Folk9Gait gait,
                Clip277 next,float phase,float speed,bool free,bool flip){
                bool idle=next is Clip277.Idle or Clip277.Squat;
                bool loop=next is Clip277.Walk or Clip277.Jog or Clip277.Sprint;
                var sample=new Sample277(game.tracks277,next,phase);
                // Let distance drive the limbs even while the launch is still adding lean.
                bool build=next==Clip277.Build;
                float drive=build?Move10Ease(.24f,.69f,time):0;
                if(loop||build){
                    float normalized=speed/Mathf.Max(.5f,rig.WorldSize);
                    bool jog=normalized>M10JogSpeed;
                    float w=jog?Mathf.InverseLerp(M10JogSpeed,M10SprintSpeed,normalized):
                        Mathf.InverseLerp(M10WalkSpeed,M10JogSpeed,normalized);
                    sample=new Sample277(game.tracks277,jog?Clip277.Jog:Clip277.Walk,Mathf.Repeat(gait.phase,1),jog?Clip277.Sprint:Clip277.Jog,w);
                }
                bool direction=next is Clip277.Side or Clip277.Back or Clip277.Low or Clip277.Up or Clip277.Down or Clip277.Rise or Clip277.Descend;
                bool custom=direction||next is >=Clip277.Stand90 and <=Clip277.Run180;
                if(custom||loop||drive>.5f)gait.contact=flip?(byte)((sample.Feet>>1)|((sample.Feet&1)<<1)):sample.Feet;
                float weight=custom?.87f:idle?.43f:loop?1:Mathf.Lerp(.38f,1,drive);
                float legs=custom?.94f:idle?0:loop?1:Mathf.Lerp(.26f,1,drive);
                float pump=free&&(loop||build)?Move10Ease(3.6f,5.6f,speed/rig.WorldSize):0;
                if(next is Clip277.Low or Clip277.Squat){weight*=low;legs*=low;}
                Shape277(rig,root,sample,legs,free?Mathf.Lerp(weight*.73f,1,pump):0,weight,flip,false,pump);
                if(build){
                    var launch=new Sample277(game.tracks277,Clip277.Build,phase);
                    float pitch=(launch.At(2)-sample.At(2))*.58f;
                    rig.spine.rotation=Quaternion.AngleAxis(pitch,root.right)*rig.spine.rotation;
                    rig.head.rotation=Quaternion.AngleAxis(-pitch*.8f,root.right)*rig.head.rotation;
                }
            }
        }
        Motion277 motion277;
        bool Move277Air(CastRig rig,Transform root,M10 state,float t,float elapsed,bool jump,float speed,bool left){
            if(!Ready277())return false;
            Clip277 clip;
            bool flip=false;
            switch(state){
                case M10.Air:
                    bool run=speed>2;
                    // Stretch the authored push and reach to the actual ballistic arc.
                    float duration=Mathf.Lerp(.7f,.818f,Mathf.InverseLerp(M10WalkSpeed,.93f*M10SprintSpeed,speed));
                    if(jump&&elapsed<duration){clip=run?Clip277.Leap:Clip277.Jump;t=elapsed/duration;flip=run&&left;}
                    else{clip=Clip277.Fall;t=Mathf.Repeat(elapsed/1.1f,1);}
                    break;
                case M10.Land:clip=m10LastLandFall>1.15f?Clip277.Hard:Clip277.Soft;break;
                case M10.Vault:clip=Clip277.Vault;break;
                case M10.Mantle:clip=Clip277.Climb;break;
                default:return false;
            }
            bool edge=state is M10.Vault or M10.Mantle;
            var sample=new Sample277(tracks277,clip,t);
            Shape277(rig,root,sample,edge?0:.46f,edge?.26f:.42f,edge?.18f:.32f,flip,true);
            return clip==Clip277.Fall;
        }
    }
}
