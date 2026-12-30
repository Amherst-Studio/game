using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Weight134Action Weight134Order;
        bool Weight134Crouched;
        float Weight134Click,Weight134Eye,Weight134Take,Weight134Reach,Weight134VaultWait;
        double Weight134Pickup;
        Vector2 Weight134Previous;
        int Weight134Item=-1,Weight134ReadFrame=-1;
        readonly Weight134Effort[] Weight134Reserves=new Weight134Effort[4];
        readonly float[] Weight134LastEffort=new float[4];

        void Weight134ClearOrder(){
            Weight134Order=default;
            Weight134Click=Weight134Eye=Weight134Take=Weight134Reach=Weight134VaultWait=0;
            Weight134Previous=default;
            Weight134Crouched=Weight134Touch=false;
            Weight134Item=-1;
        }

        void Weight134Breathe(ref Weight134Body b){
            b.Effort=Weight134Reserves[traveler];
            b.Effort.Rest(Valley.Time-Weight134LastEffort[traveler]);
        }

        void Weight134EffortNow(ref Weight134Body b){
            b.Effort.Training=Mathf.Clamp01((Skills16.SprintBoost-1)/.15f);
            b.Effort.Carry=arms29Held>8||Shelter28Hands?1:Arms29Tool?.66f:0;
        }

        void Weight134Control(float dt,ref Vector2 input){
            ref var action=ref Weight134Order;
            Weight134VaultWait=Mathf.Max(0,Weight134VaultWait-dt);
            if(!action.Committed&&!Weight134Motion.Recovering&&!Weight134Taking)action.Elapse(dt);
            var dir=Weight134Map(input);
            bool pressed=input.sqrMagnitude>.01f;
            if(!move10Scripted&&Weight134ReadFrame!=Time.frameCount&&GameOwnsInput&&!inspecting&&!up14&&!Swim21Swimming){
                // Control on land. Two clicks with the stick centered leave the normal sprint click free.
                Weight134ReadFrame=Time.frameCount;
                bool down=I1Tap(Cmd.Dive);
                Weight134Click-=dt;
                if(Pad16.On&&!pressed&&Actions.Tap(Cmd.Sprint)){
                    down|=Weight134Click>0;
                    Weight134Click=down?0:.34f;
                }
                if(down){
                    if(action.Taking&&!action.Committed)action.Cancel();
                    Weight134Crouched=!Weight134Crouched;
                }
            }
            if(m10Buffer>0||pressed&&m10InRun||Weight134Motion.Recovering)Weight134Crouched=false;
            action.Crouch(Weight134Crouched,dt);
            if(m10Buffer>0&&!action.Taking&&!Weight134Motion.Recovering&&!Weight134Taking&&action.Low<.46f){
                action.Plan(pressed?dir:Weight134Body.Forward(bodyAngle),false);
                m10Buffer=0;
            }
            if(action.Taking&&(Weight134Motion.Recovering||Weight134Motion.Falling))action.Cancel();
            if(action.Committed||Weight134Motion.Recovering||Weight134Taking){
                Weight134KeepInput();
                if(action.Committed)input=Weight134World(action.Bearing)*Mathf.Clamp01(input.magnitude);
            }else if(action.Queued){
                float speed=0;
                action.Consume(ref dir,ref speed);
                if(!pressed&&dir!=default){
                    input=Weight134World(dir);
                    m10InRun=speed>1;m10InJog=speed==1;
                }
            }
            Weight134Previous=m10InDir;
            Weight134Take=Mathf.MoveTowards(Weight134Take,action.Taking?1:0,dt*(action.Taking?9:6));
        }

        void Weight134KeepInput(){
            // Store changes, not the key that launched a climb. A tap survives the entire committed part.
            if(m10InDir.sqrMagnitude>.01f&&(m10InDir-Weight134Previous).sqrMagnitude>.015f)
                Weight134Order.Buffer(Weight134Map(m10InDir),m10InRun?2:m10InJog?1:0,.19f);
            Weight134Previous=m10InDir;
        }

        bool Weight134Leave(float dt,Vector2 input){
            ref var action=ref Weight134Order;
            if(!action.Push(Weight134Map(input),m10InRun&&input.sqrMagnitude>.01f,dt))return false;
            var face=Weight134World(action.Bearing);
            bool automatic=action.Vault;
            action.Cancel();
            if(Move10Plan(face,!automatic))return true;
            if(automatic){Weight134VaultWait=.32f;return false;}
            Move10Takeoff();
            return true;
        }

        // Load while approaching a low obstacle. The climb planner still owns the landing and headroom.
        void Weight134Hurdle(Solid8Shape shape,Vector2 wish,float speed){
            if(!m10InRun||m10InDir==default||speed<2.4f||Weight134VaultWait>0||Weight134Order.Taking||
                Weight134Motion.Recovering||Weight134Motion.Falling||BoltwoodBelow||floor!=null||
                shape.dead||shape.walk<=0||shape.y1<m10Y+M10Step||shape.y0>m10Y+Vault144Height||
                !Move10Climbable(shape)||!Move10Near56(shape,player,1.28f))return;
            float lead=Mathf.Min(1.22f,.29f+.116f*speed);
            var ahead=player+wish*lead;
            float gap=shape.Distance(player,out var normal);
            if(gap<0||gap>lead||Vector2.Dot(normal,wish)>-.66f||shape.Distance(ahead,out _)>.045f)return;
            float top=Move10Height(shape,player+wish*(gap+.03f));
            if(top>m10Y+M10Step&&top<=m10Y+Vault144Height)Weight134Order.Plan(Weight134Map(wish),true);
        }

        float Weight134Lower=>Weight134Order.Low;
        float Weight134Load=>Mathf.Max(Weight134Take,Weight134Reach);
        bool Weight134Taking=>idle133ReachTime>0&&idle133Reach==Idle133Action.Pickup&&idle133Progress<.57f;
        void Weight134ReachLoad(float dt){
            float w=0;
            if(idle133ReachTime>0&&idle133Reach==Idle133Action.Pickup){
                float t=idle133Progress;
                w=Move10Ease(0,.36f,t)*Move10Ease(.82f,.42f,t);
            }
            Weight134Reach=Mathf.MoveTowards(Weight134Reach,w,dt*7);
        }

        void Weight134Eyes(float dt,bool eyes){
            float height=Weight134OnFoot?Weight134Lower*.295f:0;
            Weight134Eye=Mathf.MoveTowards(Weight134Eye,height,dt*1.35f);
            if(eyes&&walking&&Weight134Eye>0)lens.transform.position-=Vector3.up*Weight134Eye;
        }
    }
}
