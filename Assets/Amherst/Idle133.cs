using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        enum Idle133Action {
            Free, Ride, Cycle, Boat, Bus, Seat, Rise, Smoke, Carry, Axe, Chop, Ball, Stone,
            HandsUp, Phone, Call, Camera, Door, Pay, Pickup, Talk, Lean, Pocket, Gesture, Weapon=50
        }

        sealed partial class Anim128Motion {
            // Keep the final sample in the same history used for the next interrupted blend.
            internal void Idle133Record(){
                var joints=source.joints;
                for(int i=0;i<joints.Length;i++)
                    joints[i].GetLocalPositionAndRotation(out history[i].shown277,out history[i].shown);
            }
        }

        // The gait has its own pre-contact history. Record the rendered pose separately
        // so a new reach starts at the wrist the player saw, even halfway through a swap.
        sealed class Idle133Motion {
            readonly Anim128Motion motion=new();
            internal Anim128Motion Move277Visible=>frame==Time.frameCount-1?motion:null;
            internal readonly Move277Transfer Move277Shown;
            bool Move277Direct,Move277Exit;
            readonly Homecoming Move277Game;
            Vector2 Move277MapAt;
            internal bool Move277Mounted=>Move277Direct||(whole||Move277Exit)&&elapsed<duration||Move277Shown.Returning;
            readonly Folk9Body body;
            internal int frame=-2;
            internal int Axe146TreeFrame=-1;
            internal bool Door149Contact;
            internal float gunCheck,draw=1,lean;
            float weight;
            internal Idle133Action last;
            internal bool Free=>last==Idle133Action.Free&&elapsed>=duration;
            float elapsed,duration;
            bool whole;
            Vector3 rootAt,fromAt,entryLeft,entryRight,left,right;
            Quaternion rootTurn,fromTurn;
            Vector3 lastLeft,lastRight;
            internal Idle133Motion(Homecoming game,CastRig rig){
                Move277Game=game;
                Move277Shown=new Move277Transfer(rig);
                body=rig.steps48.body??=new Folk9Body(game.folk9Library,rig.person.female?1:0,rig.body,rig.named);
            }

            static bool Seated(Idle133Action a)=>a is Idle133Action.Ride or Idle133Action.Cycle or
                Idle133Action.Boat or Idle133Action.Bus or Idle133Action.Seat or Idle133Action.Smoke;
            static bool Move277Whole(Idle133Action a)=>Seated(a)||a is Idle133Action.Lean or Idle133Action.Rise;

            // Hand transfers never borrow a knee from the previous step.
            readonly struct Leg {
                readonly Quaternion thigh,knee,ankle,toe;
                internal Leg(BodySide s){
                    thigh=s.thigh.localRotation;knee=s.knee.localRotation;
                    ankle=s.ankle.localRotation;toe=s.toe.localRotation;
                }
                internal void Restore(BodySide s){
                    s.thigh.localRotation=thigh;s.knee.localRotation=knee;
                    s.ankle.localRotation=ankle;s.toe.localRotation=toe;
                }
            }
            internal void Cut(){frame=-2;motion.Reset();duration=weight=lean=0;Move277Direct=Move277Exit=whole=false;}

            internal bool Apply(CastRig rig,Idle133Action action,float dt,bool sampleOnly=false){
                if(dt<=0||frame==Time.frameCount)return false;
                var root=rig.body;
                var at=root.position;
                var turn=root.rotation;
                // Record the solved vault for landing. A toe speed limit would pull the palm off the wall.
                bool tree=action==Idle133Action.Chop&&Axe146TreeFrame==Time.frameCount;
                bool reach=action is Idle133Action.Door or Idle133Action.Pickup;
                bool wall=sampleOnly&&rig==Move277Game.activePerson&&
                    Move277Game.m10State is M10.Vault or M10.Mantle;
                bool cut=frame!=Time.frameCount-1||dt>.25f||(at-rootAt).sqrMagnitude>16||wall;
                // Leaving a direct sample can keep the Free action key, including the last swimming stroke.
                bool returning=!sampleOnly&&Move277Direct;
                bool placed=sampleOnly||Move277Direct;
                bool mount=action==last&&Seated(action)&&elapsed>=duration;
                Move277Direct=sampleOnly;
                frame=Time.frameCount;
                if(cut){motion.Reset();duration=weight=0;whole=Move277Exit=false;}
                else if(action!=last||returning){
                    // A landing keeps its moving frame. Only a change of mount needs world-space transport.
                    Move277Exit=returning&&action==last&&action==Idle133Action.Free;
                    whole=placed&&!Move277Exit||(Move277Whole(last)||Move277Whole(action))&&
                        !(Seated(last)&&Seated(action)&&(last==Idle133Action.Smoke||action==Idle133Action.Smoke));
                    elapsed=0;
                    fromAt=rootAt;fromTurn=rootTurn;
                    entryLeft=left;entryRight=right;
                    duration=reach?.08f:action==Idle133Action.Chop?.1f:whole?Mathf.Clamp(.48f+Vector3.Distance(at,rootAt)*.32f,.5f,1.25f):
                        last==Idle133Action.Gesture?.27f:
                        action==Idle133Action.Stone?.13f:
                        action==Idle133Action.Ball?.24f:.32f;
                    if(!whole&&!reach&&action!=Idle133Action.Chop){
                        float span=Mathf.Max(Vector3.Distance(lastLeft,rig.left.wrist.position),
                            Vector3.Distance(lastRight,rig.right.wrist.position));
                        duration=Mathf.Max(duration,Mathf.Min(.62f,span*.54f));
                    }
                }
                elapsed+=dt;
                bool blend=elapsed<duration;
                var hip=rig.pelvis;
                // Release the load over the first few steps of the blend without holding up input.
                if(action!=Idle133Action.Gesture)lean=0;
                weight=(action is Idle133Action.Gesture or Idle133Action.Free)&&!sampleOnly&&!(whole&&blend)
                    ?Mathf.MoveTowards(weight,lean,.28f*dt):0;
                if(weight!=0){
                    var lPin=rig.left.ankle.position;var rPin=rig.right.ankle.position;
                    hip.position+=root.right*(weight*rig.WorldSize);
                    Plant(rig.left,lPin,0,1);Plant(rig.right,rPin,0,1);
                }
                var position=hip.localPosition;
                var rotation=hip.localRotation;
                var l=blend&&!whole?new Leg(rig.left):default;
                var r=blend&&!whole?new Leg(rig.right):default;
                // Keys in the momentum range use the same decaying velocity as a stride change.
                motion.Apply(body,100+(int)action,duration,dt);
                if(blend&&!whole){
                    hip.SetLocalPositionAndRotation(position,rotation);
                    l.Restore(rig.left);r.Restore(rig.right);
                }else if(blend){
                    // Mounts change parents in one tick. Transport the old frame with the pelvis.
                    float t=elapsed/duration;
                    float w=t*t*t*(10+t*(6*t-15));
                    var pivot=Vector3.Lerp(fromAt,at,w);
                    var facing=Quaternion.Slerp(fromTurn,turn,w);
                    var offset=facing*Quaternion.Inverse(turn);
                    hip.SetPositionAndRotation(pivot+offset*(hip.position-at),offset*hip.rotation);
                    // Hold the loaded shoe, then let the other leg lead over the sill.
                    if(Seated(action)){
                        // Load the near shoe before the far knee lifts.
                        float shift=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.36f));
                        hip.position-=facing*Vector3.right*(.034f*shift);
                        rig.spine.rotation=Quaternion.AngleAxis(6*shift,facing*Vector3.right)*rig.spine.rotation;
                        Plant(rig.left,entryLeft,t,.38f);
                        Plant(rig.right,entryRight,t,.19f);
                    }
                    at=pivot;turn=facing;
                }
                if(action==Idle133Action.Lean&&(at-rootAt).sqrMagnitude<.0001f&&!cut){
                    Plant(rig.left,entryLeft,0,1);
                    Plant(rig.right,entryRight,0,1);
                }
                bool bounded=placed||blend||action!=Idle133Action.Free;
                // The motor already blended the landing and pinned the feet in world space.
                bool ground=action==Idle133Action.Free&&Move277Game.Move10Active&&
                    (Move277Game.m10State==M10.Ground||Move277Game.Move10Running)&&!whole;
                bool full=!ground&&(placed||(whole||Move277Exit)&&blend||Move277Whole(action));
                var delta=Move277Game.player-Move277MapAt;
                Move277MapAt=Move277Game.player;
                // A step off a ledge can run straight on. A change of reference pose is not a step.
                bool forward=Move277Exit&&Move277Game.walking&&Move277Game.activePerson==rig&&
                    delta.sqrMagnitude<=dt*dt*81;
                var stride=forward?new Vector3(delta.x,0,-delta.y):default;
                // Bound wrist travel on approach, then leave the solved contact alone.
                bool vault=wall&&Move277Game.Vault144Plant;
                float phase=vault?Move277Game.m10Time/Move277Game.m10Length:0;
                bool loaded=vault&&phase>=.22f&&phase<=.60f;
                bool settle=ground&&rig==Move277Game.activePerson&&Move277Game.step20==Step20.Rest;
                bool limited=Move277Shown.Apply(cut||tree||reach&&Door149Contact,bounded,full,mount,dt,stride,
                    ground,vault,loaded,settle);
                if(blend||limited)motion.Idle133Record();
                rootAt=at;rootTurn=turn;last=action;
                left=rig.left.ankle.position;right=rig.right.ankle.position;
                lastLeft=rig.left.wrist.position;lastRight=rig.right.wrist.position;
                return blend||limited;
            }

            static void Plant(BodySide side,Vector3 pin,float t,float until){
                if(t>=until||Vector3.Distance(pin,side.ankle.position)>.32f)return;
                float release=Mathf.SmoothStep(0,1,Mathf.InverseLerp(until*.4f,until,t));
                var shoe=side.ankle.rotation;
                Reach(side.thigh,side.knee,side.ankle,Vector3.Lerp(pin,side.ankle.position,release),
                    side.knee.position-side.thigh.position);
                side.ankle.rotation=shoe;
            }
        }

        Idle133Motion Idle133Track(CastRig rig)=>rig.idle133??=new Idle133Motion(this,rig);

        Idle133Action Idle133Current(){
            if(Move10Limp)return Idle133Action.Rise;
            if(bus30Seat!=null)return Idle133Action.Bus;
            if(Bike29Riding)return Idle133Action.Cycle;
            if(TriumphRiding)return Idle133Action.Ride;
            if(lake27Riding||coop29OnBoat)return Idle133Action.Boat;
            if(arrestShot32&&!street13Moved||heat21Gave)return Idle133Action.HandsUp;
            if(shelter28View!=null&&shelter28Near){
                if(shelter28Doing==Shelter28Job.Sit)return Break61Smoking?Idle133Action.Smoke:Idle133Action.Seat;
                if(shelter28Carry>=0&&shelter28Doing==Shelter28Job.None)return Idle133Action.Carry;
                if(Shelter28AxeUp)return shelter28Chopped<1.6f?Idle133Action.Chop:Idle133Action.Axe;
            }
            if(hold14>0)return Idle133PhoneMode switch{1=>Idle133Action.Call,2=>Idle133Action.Camera,_=>Idle133Action.Phone};
            if(PondAiming||PondThrowTime>=0&&PondThrowTime<.8f)return Idle133Action.Stone;
            var court=Hoops21Host.hoops21Live;
            if(court!=null&&(court.hoops21State==Hoops21Host.Hoops21Ball.Held||court.hoops21Follow>0))return Idle133Action.Ball;
            if(Switch30Weight>0)return Idle133Action.Lean;
            if(idle133ReachTime>0)return idle133Reach;
            if(anim125Talking)return Idle133Action.Talk;
            return idle133Gesture!=Idle133Gesture.None?Idle133Action.Gesture:Idle133Action.Free;
        }

        // Face127 runs after the basketball, boat and motorcycle have placed their riders.
        void Idle133Finish(){
            var rig=activePerson;
            if(!ready||rig==null||!rig.body.gameObject.activeInHierarchy||Valley.Paused||Valley.Dt<=0||
                rig.idle133?.frame==Time.frameCount||!folk9On)return;
            if(Board18Busy||!walking&&rig.idle133!=null&&rig.idle133.Move277Mounted){
                Idle133Shown(rig,Idle133Action.Free,Valley.Dt,null,Board18Busy);
                return;
            }
            if(!walking||Playing55||Coop16Riding&&!coop29OnBoat||onFootView||active72||
                Move10Limp&&(m10Doll==null||!m10Doll.rising)||
                street13Swing>=0||fight30Stomp>=0||hit132Mine!=null&&!Move10Limp||
                shelter28Doing is Shelter28Job.Saw or Shelter28Job.Hammer){
                rig.idle133?.Cut();return;
            }
            float dt=Valley.Dt;
#if AMHERST_TESTS
            long began134=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            var action=Idle133Current();
            if(action==Idle133Action.Free&&Move10Busy){
                Idle133Track(rig).Apply(rig,action,dt,true);return;
            }
            if(action==Idle133Action.HandsUp&&!arrestShot32)Idle133Surrender(rig);
            if(action==Idle133Action.Gesture)Idle133Act(rig,idle133Gesture,idle133Phase);
            if(action==Idle133Action.Talk)Idle133Speak(rig,Valley.Time);
            if(action is Idle133Action.Pay or Idle133Action.Pickup or Idle133Action.Door or Idle133Action.Pocket)
                Idle133Reach(rig,action,idle133Goal,idle133Progress);
            Transform prop=action switch{
                Idle133Action.Phone or Idle133Action.Call or Idle133Action.Camera=>slab14,
                Idle133Action.Axe or Idle133Action.Chop=>shelter28AxeHeld?.transform,
                Idle133Action.Carry when shelter28LogViews.TryGetValue(shelter28Carry,out var log)=>log.transform,
                _=>null
            };
            Idle133Shown(rig,action,dt,prop,Move10Limp);
#if AMHERST_TESTS
            Move277ActionCost+=System.Diagnostics.Stopwatch.GetTimestamp()-began134;
            Move277ActionSamples++;
#endif
        }

        void Idle133Shown(CastRig rig,Idle133Action action,float dt,Transform prop,bool sampleOnly=false,int smoker=-1){
            var wrist=rig.right.wrist;
            var position=wrist.position;var turn=wrist.rotation;
            if(!Idle133Track(rig).Apply(rig,action,dt,sampleOnly))return;
            if(action==Idle133Action.Smoke){
                // Fingers can finish their turn after the wrist stops.
                var s=break61Sets[smoker<0?break61Sets.Length-1:smoker];
                if(s!=null&&s.frame==Time.frameCount&&s.paper&&s.paper.gameObject.activeSelf)
                    Axe146Cigarette(s,rig.right,rig.WorldSize);
                return;
            }
            if(!prop||!prop.gameObject.activeSelf)return;
            var delta=wrist.rotation*Quaternion.Inverse(turn);
            if(action==Idle133Action.Chop){
                // The shaft runs through both fists even while the leading wrist catches up.
                ref readonly var grip=ref grips77[12];
                var right=Center77(rig.right,grip.radius77);
                var line=Center77(rig.left,grip.leftRadius77)-right;
                var axis=delta*prop.rotation;
                if(line.sqrMagnitude>.001f)
                    axis=Quaternion.FromToRotation(axis*(grip.left77-grip.right77),line)*axis;
                prop.SetPositionAndRotation(right-axis*grip.right77,axis);
            }else prop.SetPositionAndRotation(wrist.position+delta*(prop.position-position),delta*prop.rotation);
        }

        static void Idle133Surrender(CastRig rig){
            Life21Gesture(rig,rig.left,Life21Pose.HandsUp,rig.stature,0);
            Life21Gesture(rig,rig.right,Life21Pose.HandsUp,rig.stature,0);
        }
    }
}
