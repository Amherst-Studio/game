using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        struct Player308 {
            internal Step20 step;
            internal Folk9Clip edge,air,land;
            internal float phase,grade;
            internal bool onStairs;
            Folk9Clip mode,turn;
            float gradeRate,yaw,turnAngle,turned,turnTime,rest,landing,landingEnd,distance,stopDistance,previousSpeed;
            int key;
            bool seen,idleB;
            Folk9Clip leftPlant,rightPlant;
            internal void LeaveGround(){leftPlant=rightPlant=null;onStairs=false;}

            // A weak incoming layer cannot lift a shoe that the outgoing stride still supports.
            static int Contact308(Folk9Pose pose,int bit,int down,ref Folk9Clip owner){
                Folk9Clip next=null;
                float weight=0;
                for(int i=0;i<pose.count;i++){
                    ref var layer=ref pose.layers[i];
                    if((layer.clip.Contact(layer.phase)&bit)==0)continue;
                    // Hold only while the owning clip still dominates the pose and has not finished.
                    if(layer.clip==owner&&layer.weight>=.5f&&(layer.clip.cycle>0||!layer.clip.Loops&&layer.phase<.999f))return bit;
                    if(layer.weight>weight){weight=layer.weight;next=layer.clip;}
                }
                owner=(down&bit)!=0?next:null;
                return down&bit;
            }
            internal byte Support(Folk9Pose pose){
                int down=pose.Support();
                return (byte)(Contact308(pose,1,down,ref leftPlant)|Contact308(pose,2,down,ref rightPlant));
            }

            struct Lead321 {
                Quaternion upper,lower,thigh,knee,ankle;
                bool ready,catching;
                static bool Ease(Transform bone,ref Quaternion last,float limit){
                    var sample=bone.localRotation;
                    if(limit>=180||Quaternion.Angle(last,sample)<=limit){last=sample;return false;}
                    bone.localRotation=last=Quaternion.RotateTowards(last,sample,limit);
                    return true;
                }
                internal void Sample(BodySide leg,bool blend,float rate,float dt){
                    float limit=ready&&(blend||catching)&&dt>0?rate*dt:180;
                    // Sample every joint even when the first one still has ground to cover.
                    catching=Ease(leg.upper,ref upper,limit)|Ease(leg.lower,ref lower,limit)|
                        Ease(leg.thigh,ref thigh,limit)|Ease(leg.knee,ref knee,limit)|Ease(leg.ankle,ref ankle,limit);
                    ready=true;
                }
            }
            Lead321 leftLead,rightLead;
            internal void Lead(CastRig rig,Folk9Fade fade,float dt){
                // Only bound the lead-in. Give a running stride room to swing at speed.
                float rate=Mathf.Lerp(290,1020,Mathf.InverseLerp(0,M10SprintSpeed,previousSpeed));
                leftLead.Sample(rig.left,fade.Blending48,rate,dt);
                rightLead.Sample(rig.right,fade.Blending48,rate,dt);
            }

            internal void Land(Folk9Library.Set set,float fall){
                land=set.clips[fall>1.15f?"own_land_hard":"own_land"];
                landing=rest=0;idleB=false;landingEnd=land.length;
            }

            static Folk9Clip Turn(Folk9Library.Set set,float angle,bool moving){
                bool right=angle>0;
                return set.clips[Mathf.Abs(angle)<125?(right?"own_turn_90_l_other":"own_turn_90_l"):
                    moving?(right?"own_pivot_180_other":"own_pivot_180"):(right?"own_turn_180_l_other":"own_turn_180_l")];
            }

            // Follow the capsule's yaw. A reversal must stay a pivot as speed drops through zero.
            float Turning(Homecoming game,Folk9Library.Set set,float heading,float dt,bool local){
                float delta=seen?Mathf.DeltaAngle(yaw,heading):0;
                yaw=heading;
                if(local){
                    turn=game.move277Turning?Turn(set,game.move277Angle,!game.move277Pivot):null;
                    if(turn==null)return 0;
                    return turn.TurnPhase(Mathf.Abs(Mathf.DeltaAngle(game.move277From,heading)/game.move277Angle));
                }
                // Peers already send interpolated facing and speed, with no turn command.
                float rate=dt>0?Mathf.Abs(delta)/dt:0;
                if(turn!=null&&(rate<30||delta*turnAngle<0||turnTime>.6f))turn=null;
                if(turn==null&&rate>145){
                    turnAngle=Mathf.Sign(delta)*(previousSpeed>2.4f?180:90);
                    turn=Turn(set,turnAngle,previousSpeed>2.4f);
                    turned=turnTime=0;
                }
                if(turn==null)return 0;
                turned+=delta;turnTime+=dt;
                if(Mathf.Abs(turnAngle)<125&&(rate>430||Mathf.Abs(turned)>100)){
                    turnAngle*=2;turn=Turn(set,turnAngle,false);
                }
                return turn.TurnPhase(turned/turnAngle);
            }

            void Transition(Folk9Library.Set set,ref Folk9Gait gait,float speed,float metres,float size,
                float dt,bool wants,bool fast){
                if(wants&&speed>.01f&&step is Step20.Rest or Step20.Stop){
                    bool other=gait.contact==1;
                    edge=set.clips[fast?(other?"own_run_start_other":"own_run_start"):(other?"own_walk_start_other":"own_walk_start")];
                    step=Step20.Start;distance=phase=0;
                }else if(!wants&&step is Step20.Start or Step20.Move){
                    bool other=gait.contact==2||gait.contact!=1&&Mathf.Repeat(gait.phase+.25f,1)>=.5f;
                    edge=set.clips[previousSpeed>2.4f?(other?"own_run_stop_other":"own_run_stop"):(other?"own_walk_stop_other":"own_walk_stop")];
                    stopDistance=BrakeDistance308(previousSpeed);
                    step=Step20.Stop;distance=phase=0;
                }
                if(edge==null)return;
                distance+=metres;
                bool start=step==Step20.Start;
                float travel=edge.Travelled(1);
                float goal=start?distance/size:travel*distance/stopDistance;
                // The last part of a stop shifts weight without traveling.
                float target=edge.PhaseAt(Mathf.Min(goal,travel-.00001f));
                if(start)phase=goal>=travel?1:target;
                else if(speed<.06f)phase=Mathf.MoveTowards(phase,1,dt*Walk23Rush/edge.length);
                else phase=Mathf.Max(phase,target);
                if(start)gait.phase=edge.StrideAt(phase);
                if(phase<1)return;
                if(start)gait.phase=edge.exitPhase;
                else{idleB=false;rest=0;}
                step=start?Step20.Move:Step20.Rest;
                edge=null;
            }

            internal void Ground(Homecoming game,CastRig rig,Transform root,Folk9Library.Set set,
                Folk9Pose pose,Folk9Fade fade,ref Folk9Gait gait,float speed,float metres,float size,float clock,
                float dt,Vector3 delta,bool wants,bool fast,float low,Move277Peer peer,bool local){
                float rise=delta.y;delta.y=0;
                bool returning=air!=null;
                air=null;
                var priorTurn=turn;
                if(returning){turn=null;seen=false;}
                float turnPhase=Turning(game,set,root.eulerAngles.y,dt,local);
                if(!seen){
                    step=speed>.12f?Step20.Move:Step20.Rest;
                    edge=null;seen=true;gait.speed=speed;
                    rest=0;idleB=false;
                    if(returning)gait.phase=Vector3.Dot(rig.left.ankle.position-rig.right.ankle.position,root.forward)>=0?0:.5f;
                }
                var travel=delta.normalized;
                float x=Vector3.Dot(travel,root.right),z=Vector3.Dot(travel,root.forward);
                float tread=0;
                float runLength=speed>.05f&&game.town!=null?game.town.Move277Run(Move10Map(root.position),Move10Map(travel),out tread):0;
                onStairs=tread!=0;
                float slope=Mathf.Clamp(rise/Mathf.Max(.006f,Mathf.Max(metres,dt*.85f)),-.55f,.55f)*Move10Ease(.05f,.55f,speed);
                // Clear stair grade quickly once back on level ground so stair clips do not linger.
                if(dt>0)grade=Mathf.SmoothDamp(grade,slope,ref gradeRate,tread==0&&Mathf.Abs(slope)<.02f?.06f:.19f,4,dt);
                Folk9Clip direction=null;
                if(low>0){
                    direction=set.clips[speed<=.08f?"own_crouch_idle":"own_crouch_walk"];
                    turn=null;
                }else if(turn==null&&speed>.05f){
                    if(Mathf.Abs(x)>Mathf.Abs(z))direction=set.clips[x>0?"own_side_l_other":"own_side_l"];
                    else if(z<0)direction=set.clips["own_back"];
                    else if(tread!=0||Mathf.Abs(grade)>.22f)direction=set.clips[(tread!=0?tread:grade)>0?"own_stairs_up":"own_stairs_down"];
                }

                gait.speed=Mathf.MoveTowards(gait.speed,speed,dt*12);
                gait.move=Mathf.Clamp01(gait.speed/M10WalkSpeed);
                float cycle=direction!=null&&direction.cycle>0?direction.cycle:Folk9Gait.Cycle(set,gait.speed)*Mathf.Max(.25f,gait.move);
                if(runLength>.12f&&direction!=null&&tread!=0)cycle=2*runLength/size;
                // Enter backward walk from rest at mid-stance so the standing foot matches idle under the hip.
                if(direction!=null&&mode!=direction&&step is Step20.Rest or Step20.Stop&&direction==set.clips["own_back"])
                    gait.phase=.22f;
                gait.phase=Mathf.Repeat(gait.phase+metres/Mathf.Max(.3f,cycle*size),60);
                if(turn!=null||direction!=null){
                    step=speed>.08f||wants?Step20.Move:Step20.Rest;
                    edge=null;
                }else if(priorTurn!=null){
                    gait.phase=priorTurn.exitPhase;
                    step=wants?Step20.Move:Step20.Rest;
                }else Transition(set,ref gait,speed,metres,size,dt,wants,fast);
                previousSpeed=speed;
                if(peer!=null)gait.phase=peer.phase;

                var use=turn??direction??edge;
                bool idle=use==null&&step==Step20.Rest;
                var still=set.clips[idleB?"own_idle_b":"own_idle"];
                rest=idle&&land==null?rest+dt:0;
                // Both takes meet at frame zero. Do not crossfade back into the outgoing loop.
                if(rest>=still.length){
                    rest-=still.length;idleB=!idleB;
                    still=set.clips[idleB?"own_idle_b":"own_idle"];
                    mode=still;
                }
                pose.Begin(true,true);
                if(turn!=null)pose.Add(turn,Mathf.Min(.99999f,turnPhase),1);
                else if(direction!=null){
                    if(direction.cycle>0)pose.Stride(direction,gait.phase,1);
                    else pose.Add(direction,clock/direction.length,1);
                }else if(edge!=null)pose.Add(edge,phase,1);
                else{
                    if(idle)use=still;
                    float moving=idle?0:gait.move;
                    pose.Add(still,rest/still.length,1-moving);
                    Folk9Gait.Steady(set,pose,gait.speed,gait.phase,moving);
                }
                if(land!=null){
                    landing+=dt;
                    bool runOn=speed>2&&wants&&land==set.clips["own_land"];
                    if(speed>2)landingEnd=Mathf.Min(landingEnd,Mathf.Max(.37f,landing+.25f));
                    float w=1-Move10Ease(landingEnd-.25f,landingEnd,landing);
                    // Keep the stride in charge of support through a running landing.
                    if(runOn)w*=.25f;
                    pose.Over(land,Mathf.Min(.99999f,landing/land.length),w);
                    if(w<=0)land=null;
                }
                if(local&&game.Switch30Weight>0)game.Switch30Layer(pose,game.traveler,game.Switch30Weight);
                if(mode!=use||returning){mode=use;key++;}
                fade.Blend(pose,100+key,land!=null||turn!=null?.18f:step==Step20.Start?.15f:.23f,dt,
                    step==Step20.Move&&!returning&&turn==null&&priorTurn==null?gait.phase:-1);
                gait.contact=Support(pose);
            }
        }
    }
}
