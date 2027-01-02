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
            float gradeRate,rest,landing,landingEnd,distance,stopDistance,previousSpeed;
            float settle450,remaining450,advance450,lastTurn478;
            float pivotLead536;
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

            internal void Land(Folk9Library.Set set,float fall){
                land=set.clips[fall>1.15f?"own_land_hard":"own_land"];
                landing=rest=0;idleB=false;landingEnd=land.length;
            }

            static Folk9Clip Turn489(Folk9Library.Set set,int kind,bool right)=>set.clips[kind switch{
                6=>right?"own_turn_90_l_other":"own_turn_90_l",
                7=>right?"own_turn_180_l_other":"own_turn_180_l",
                _=>right?"own_pivot_180_other":"own_pivot_180"
            }];

            // Fit the moving pivot to the middle half of the motor's smooth turn.
            // Inverting the last degree of yaw skips the swing through to touchdown.
            float Pivot478(Folk9Clip clip,float t,float duration){
                float first=clip.TurnPhase(Mathf.SmoothStep(0,1,.25f));
                float last=clip.TurnPhase(Mathf.SmoothStep(0,1,.75f));
                float rate=2*(last-first);
                // Meet the incoming stride, then unload the inside leg before the hips turn past it.
                float entry=pivotLead536*(1-Move10Ease(0,.5f,t));
                // Give the knee time to fold without delaying the last toe-off.
                float fold=.045f*(Move10Ease(.24f,.58f,t)-Move10Ease(.56f,.82f,t));
                // Ease into the fast extension as the sprint takes over.
                float tail=Mathf.Max(0,t-.75f);
                float exit=duration/clip.length*(1-.75f*tail);
                return first+rate*(t-.25f)+entry+fold+2*tail*tail*(exit-rate);
            }

            // Keep the choice made before the motor slows down or changes its support foot.
            int edge489,turn489;
            internal int Motion489;
            internal float age489,entry489,first489;
            internal float Progress489=>turn!=null?lastTurn478:edge!=null?phase:0;

            static Folk9Clip Edge489(Folk9Library.Set set,int kind,bool other)=>set.clips[kind switch{
                2=>other?"own_walk_start_other":"own_walk_start",
                3=>other?"own_run_start_other":"own_run_start",
                4=>other?"own_walk_stop_other":"own_walk_stop",
                _=>other?"own_run_stop_other":"own_run_stop"
            }];

            float Turning(Homecoming game,Folk9Library.Set set,in Folk9Gait gait,float heading,Move277Peer peer,bool local){
                if(!local){
                    int kind=peer==null?0:peer.motion489;
                    turn=kind is >=6 and <=8?Turn489(set,kind,peer.other489):null;
                    return turn==null?0:peer.progress489;
                }
                if(!game.move277Turning){turn=null;return 0;}
                int code=Mathf.Abs(game.move277Angle)<125?6:game.move277Pivot?7:8;
                bool right=game.move277Angle>0;
                turn489=code|(right?32:0);
                var next=Turn489(set,code,right);
                if(code==8&&turn!=next){
                    // If the opening shoe is already in flight, blend into the next plant.
                    float stride=Mathf.Repeat(gait.phase+(right?.5f:0),1);
                    float swing=Move10Ease(.25f,.4f,stride)*(1-Move10Ease(.5f,.75f,stride));
                    pivotLead536=.09f*swing*Move10Ease(M10WalkSpeed,M10JogSpeed,gait.speed);
                }
                turn=next;
                if(code==8)
                    return Pivot478(turn,game.move277TurnTime/game.move277TurnLength,game.move277TurnLength);
                return turn.TurnPhase(Mathf.Abs(Mathf.DeltaAngle(game.move277From,heading)/game.move277Angle));
            }

            void Transition(Folk9Library.Set set,Folk9Fade fade,ref Folk9Gait gait,float speed,float metres,float size,
                float dt,bool wants,bool fast){
                if(wants&&speed>.01f&&step is Step20.Rest or Step20.Stop){
                    bool other=gait.contact==1;
                    edge489=(fast?3:2)|(other?32:0);
                    edge=Edge489(set,edge489&15,other);
                    step=Step20.Start;distance=phase=0;
                }else if(!wants&&step is Step20.Start or Step20.Move){
                    // The run stop starts at touchdown. Finish the loaded stride as the motor brakes.
                    if(step==Step20.Move&&speed>M10JogSpeed&&gait.contact!=0)return;
                    bool other=gait.contact==2||gait.contact!=1&&Mathf.Repeat(gait.phase+.25f,1)>=.5f;
                    edge489=(previousSpeed>2.4f?5:4)|(other?32:0);
                    edge=Edge489(set,edge489&15,other);
                    // The stop clip includes the half sample already taken by the motor.
                    stopDistance=BrakeDistance308(previousSpeed)+previousSpeed*HalfSample536;
                    step=Step20.Stop;distance=phase=settle450=remaining450=advance450=0;
                }
                if(edge==null)return;
                distance+=metres;
                bool start=step==Step20.Start;
                float travel=edge.Travelled(1);
                float goal=start?distance/size:travel*distance/stopDistance;
                // The last part of a stop shifts weight without traveling.
                float target=edge.PhaseAt(Mathf.Min(goal,travel-.00001f));
                if(start)phase=goal>=travel?1:target;
                else if(speed<.06f||remaining450>0){
                    // Match the last moving sample's speed and still finish on the same tick.
                    if(remaining450==0)remaining450=1-phase;
                    settle450+=dt*Walk23Rush/edge.length;
                    float left=Mathf.Max(0,remaining450-settle450);
                    float tail=left/Mathf.Max(.00001f,remaining450);
                    phase=1-left-settle450*tail*tail*tail*(1-advance450);
                }else{
                    float next=Mathf.Max(phase,target);
                    if(dt>0)advance450=Mathf.Clamp01((next-phase)*edge.length/(dt*Walk23Rush));
                    phase=next;
                }
                if(start)gait.phase=edge.StrideAt(phase);
                if(phase<1)return;
                if(start){
                    gait.phase=edge.exitPhase;
                    fade.Continue(edge,set.clips[(edge489&15)==3?"own_jog":"own_walk"],gait.phase);
                }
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
                float turnPhase=Turning(game,set,gait,root.eulerAngles.y,peer,local);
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
                gait.stairRun450=gait.stairRise450=0;
                if(low>0){
                    direction=set.clips[speed<=.08f?"own_crouch_idle":"own_crouch_walk"];
                    turn=null;
                }else if(peer!=null&&peer.motion489>=0){
                    // A packet can span a curb or the first backward step. Use the sender's choice.
                    direction=peer.motion489 switch{
                        9=>set.clips["own_back"],
                        10=>set.clips["own_side_l"],
                        11=>set.clips["own_side_l_other"],
                        12=>set.clips["own_stairs_up"],
                        13=>set.clips["own_stairs_down"],
                        _=>null
                    };
                }else if(turn==null&&speed>.05f){
                    if(Mathf.Abs(x)>Mathf.Abs(z))direction=set.clips[x>0?"own_side_l_other":"own_side_l"];
                    else if(z<0)direction=set.clips["own_back"];
                    else if(tread!=0||Mathf.Abs(grade)>.22f)
                        direction=set.clips[(tread!=0?tread:grade)>0?"own_stairs_up":"own_stairs_down"];
                }
                if(direction!=null&&direction.name is "own_stairs_up" or "own_stairs_down"){
                    gait.stairRun450=runLength;
                    gait.stairRise450=tread;
                }

                // The sender already smoothed the clip mix. Filtering again delays the faster stride.
                gait.speed=peer!=null&&peer.blend489>=0?peer.blend489:Mathf.MoveTowards(gait.speed,speed,dt*12);
                gait.move=Mathf.Clamp01(gait.speed/M10WalkSpeed);
                float cycle=direction!=null&&direction.cycle>0?direction.cycle:Folk9Gait.Cycle(set,gait.speed)*Mathf.Max(.25f,gait.move);
                if(runLength>.12f&&direction!=null&&tread!=0)cycle=2*runLength/size;
                // Enter backward walk from rest at mid-stance so the standing foot matches idle under the hip.
                if(direction!=null&&mode!=direction&&direction==set.clips["own_back"]&&
                    (step is Step20.Rest or Step20.Stop||step==Step20.Start&&distance<.01f))
                    gait.phase=.22f;
                gait.phase=Mathf.Repeat(gait.phase+metres/Mathf.Max(.3f,cycle*size),60);
                if(peer!=null&&peer.motion489>=0){
                    int kind=peer.motion489;
                    if(edge!=null&&step==Step20.Start&&kind==1&&direction==null)
                        fade.Continue(edge,set.clips[(edge489&15)==3?"own_jog":"own_walk"],peer.phase);
                    edge489=kind;
                    step=kind switch{0=>Step20.Rest,2 or 3=>Step20.Start,4 or 5=>Step20.Stop,_=>Step20.Move};
                    edge=kind is >=2 and <=5?Edge489(set,kind,peer.other489):null;
                    // Add wraps 1 to frame zero, even for a one-shot clip.
                    phase=Mathf.Min(.99999f,peer.progress489);
                    if(edge!=null){
                        direction=null;
                        // Weapon overlays can take back the phase byte halfway through a stop.
                        distance=edge.Travelled(phase)*size;
                        stopDistance=Mathf.Max(.01f,edge.Travelled(1)*size);
                        settle450=remaining450=advance450=0;
                    }
                    if(kind!=0)idleB=false;
                }else if(turn!=null||direction!=null){
                    step=speed>.08f||wants?Step20.Move:Step20.Rest;
                    edge=null;
                }else if(priorTurn!=null){
                    gait.phase=priorTurn.exitPhase;
                    // The pivot still has a few airborne samples left when yaw stops.
                    if(wants&&(priorTurn==set.clips["own_pivot_180"]||priorTurn==set.clips["own_pivot_180_other"])){
                        float left=(1-lastTurn478)*priorTurn.length;
                        gait.phase=Mathf.Repeat(gait.phase-left*speed/(cycle*size),1);
                    }
                    step=wants?Step20.Move:Step20.Rest;
                }else Transition(set,fade,ref gait,speed,metres,size,dt,wants,fast);
                lastTurn478=turnPhase;
                gait.turn478=turn!=null;
                gait.pivot496=turn!=null&&(turn==set.clips["own_pivot_180"]||turn==set.clips["own_pivot_180_other"]);
                previousSpeed=speed;
                if(peer!=null)gait.phase=peer.phase;

                if(local){
                    int motion=turn!=null?turn489:edge!=null?edge489:step==Step20.Rest?0:1;
                    if(direction!=null&&low<=0)motion=direction.name switch{
                        "own_back"=>9,"own_side_l"=>10,"own_side_l_other"=>11,
                        "own_stairs_up"=>12,"own_stairs_down"=>13,_=>motion
                    };
                    if(returning||motion!=Motion489||mode!=direction&&direction!=null){
                        age489=0;entry489=Mathf.Repeat(gait.phase,1);first489=Progress489;
                    }else age489+=dt;
                    Motion489=motion;
                }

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
                byte down=Support(pose);
                if(turn!=null&&turnPhase<.5f&&down==0){
                    // Keep an incoming stride on its mark across a short gap before the pivot.
                    down=(byte)(gait.contact&turn.Contact(Mathf.Min(.999f,turnPhase+.05f)));
                }
                gait.contact=down;
            }
        }
    }
}
