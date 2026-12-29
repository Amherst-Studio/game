using System;
using UnityEngine;
using UnityEngine.InputSystem;
using T=Amherst.Lake27Table;
using static Amherst.WorldData;

namespace Amherst
{
    // The player in the boat. Like the motorcycle: the game goes on thinking the traveler is on foot, with the mover on
    // foot held off, while the boat owns the place, the pose and the camera.
    public sealed partial class Homecoming
    {
        // Kind 2 is a relocated vehicle. The high byte F0..F2 identifies the
        // unique motorcycle, bicycle or boat. Low byte zero means moored/parked.
        const int Coop29Motor=0,Coop29Cycle=1,Coop29Boat=2;
        readonly Coop29Item[] coop29Mounts=new Coop29Item[3];
        Vector2 coop29OldCycle,coop29OldMotor,coop29OldBoat;
        float coop29OldCycleYaw,coop29OldMotorYaw,coop29OldBoatYaw;
        bool coop29HadMotor,coop29HadBoat;
        int Coop29Pilot(int k)=>(coop29Mounts[k].data&255)-1;
        bool Coop29Remote(int k)=>coop16On&&Coop29Pilot(k)>=0&&Coop29Pilot(k)!=Coop16Me;
        void Coop29StartMounts(bool client){
            coop29OldCycle=Bike29At;coop29OldCycleYaw=Bike29Bearing;
            coop29HadMotor=triumphPlaced;
            if(triumphPlaced){coop29OldMotor=TriumphBikeMap;coop29OldMotorYaw=triumphBike.Heading;}
            var boat=Lake27Boat.Live;
            coop29HadBoat=boat!=null&&boat.body;
            if(coop29HadBoat){coop29OldBoat=TriumphMap(boat.body.position);coop29OldBoatYaw=boat.body.rotation.eulerAngles.y*Mathf.Deg2Rad;}
            if(client||coop16ServerOn)return;
            if(triumphPlaced)Coop29SetMount(0,TriumphRiding?0:-1,coop29OldMotor,coop29OldMotorYaw);
            if(Bike29Body)Coop29SetMount(1,Bike29Riding?0:-1,Bike29At,Bike29Bearing);
            if(coop29HadBoat)Coop29SetMount(2,lake27Riding?0:-1,coop29OldBoat,coop29OldBoatYaw);
        }
        void Coop29StopMounts(bool guest){
            Array.Clear(coop29Mounts,0,3);
            var boat=Lake27Boat.Live;
            if(boat!=null&&boat.body)boat.Coop29Local();
            if(!guest)return;
            if(!Bike29Riding)Bike29Park(coop29OldCycle,coop29OldCycleYaw);
            if(!TriumphRiding){
                if(coop29HadMotor)TriumphParkAt(coop29OldMotor,coop29OldMotorYaw);
                else triumphPlaced=false;
            }
            if(boat!=null&&boat.body&&!lake27Riding){
                var berth=data.lake27?.Berth;
                if(coop29HadBoat)boat.Coop29Park(coop29OldBoat,coop29OldBoatYaw);
                else if(berth!=null)boat.Coop29Park(berth.at,berth.heading);
            }
        }
        void Coop29ApplyMount(in Coop29Item t,bool add){
            int k=(t.data>>8)-240;
            if((uint)k>=3||(t.data&255)>coop16Guests.Length)return;
            coop29Mounts[k]=add?t:default;
            if(!add||coop16ServerOn||Coop29Pilot(k)>=0)return;
            if(k==0&&triumphModel)TriumphParkAt(Coop29At(t),t.yaw);
            if(k==1&&Bike29Actor<0&&!Bike29Riding)Bike29Park(Coop29At(t),t.yaw);
            if(k==2&&Lake27Boat.Live!=null)Lake27Boat.Live.Coop29Park(Coop29At(t),t.yaw);
        }
        bool Coop29SetMount(int k,int pilot,Vector2 at,float yaw){
            int code=((240+k)<<8)+pilot+1;
            var t=coop29Mounts[k];
            if(t.number==0)return Coop29ThingAdd(2,at,0,yaw,code)!=0;
            t.data=code;t.x=at.x;t.y=at.y;t.yaw=Coop29Yaw(yaw);Coop29Put(t);return true;
        }
        void Coop29MountAsk(in Coop29Request q,Vector2 at,float distance,ref bool yes,ref int value){
            int k=q.kind-10;if((uint)k>=3)return;
            int driver=Coop29Pilot(k);var t=coop29Mounts[k];
            if(q.sub==Coop29LeaveCar){
                if(driver==q.seat)yes=Coop29SetMount(k,-1,at,(short)q.index*.0001f);
                return;
            }
            if(q.sub!=Coop29TakeCar||driver>=0||distance>36)return;
            if(t.number!=0&&(Coop29At(t)-at).sqrMagnitude>16)return;
            yes=Coop29SetMount(k,q.seat,at,(short)q.index*.0001f);value=k;
        }
        void Coop29RequestMount(int k,Vector2 at,float yaw){
            if(coop16Asked>=0||coop29Pending[Coop29TakeCar].open||Coop16Riding||aboard14)return;
            Coop29Ask(Coop29TakeCar,10+k,Mathf.RoundToInt(Coop29Yaw(yaw)*10000)&65535,at,0,(ok,kind)=>{
                if(!ok)return;
                if(k==2&&QuestOn84||(player-at).sqrMagnitude>36||Coop16Riding||aboard14||Lake27Mounted||Move10Busy&&k!=2){
                    Coop29ParkMount(k,at,yaw);return;
                }
                if(k==0&&triumphModel)TriumphMount();
                else if(k==1&&Bike29Body)Bike29Mount();
                else if(k==2&&Lake27Boat.Live!=null&&Lake27Boat.Live.body)Lake27In(Lake27Boat.Live);
                else Coop29ParkMount(k,at,yaw);
            });
        }
        void Coop29ParkMount(int k,Vector2 at,float yaw){
            if(coop16On&&Coop29Pilot(k)==Coop16Me)
                Coop29QueueReturn(10+k,Mathf.RoundToInt(Coop29Yaw(yaw)*10000)&65535,at,0);
        }
        void Coop29ReturnMount(in Coop29Request q){
            int k=q.kind-10;if((uint)k>=3||Coop29Pilot(k)!=q.seat)return;
            if(Coop29Host)Coop29SetMount(k,-1,new Vector2(q.x,q.y),(short)q.index*.0001f);
            else Coop29ParkMount(k,new Vector2(q.x,q.y),(short)q.index*.0001f);
        }
        void Coop29ReleaseMounts(int seat,Coop16Guest g){
            for(int k=0;k<3;k++)if(Coop29Pilot(k)==seat){
                var t=coop29Mounts[k];bool riding=g.heard&&(k==2?g.pose.pose==Lake27BoatPose:(g.flags&F16Triumph)!=0);
                Coop29SetMount(k,-1,riding?g.map:Coop29At(t),riding?g.heading:t.yaw);
            }
        }
        internal bool Coop29BoatPlace(out Vector2 at,out Quaternion turn,out float height){
            var t=coop29Mounts[2];at=Coop29At(t);turn=Quaternion.Euler(0,t.yaw*Mathf.Rad2Deg,0);height=0;
            if(!Coop29Remote(2))return false;
            var g=coop16Guests[Coop29Pilot(2)];
            if(g.heard&&g.pose.pose==Lake27BoatPose&&g.track.Sample(Coop16Now,out var pos,out var yaw)){
                at=TriumphMap(pos);turn=Quaternion.Euler(g.pitch,yaw*Mathf.Rad2Deg,g.roll);height=pos.y;
                return true;
            }
            return false;
        }
        internal bool Coop29Moored(out Vector2 at,out float yaw){
            var t=coop29Mounts[2];at=Coop29At(t);yaw=t.yaw;return coop16On&&t.number!=0;
        }

        const float Lake27Grasp=1.35f;            // how far from the gunwale one can still climb in
        bool lake27Riding,lake27Claim,lake27Tap,lake27ViewWas,lake27KnownWas,lake27MoverWas,lake27Held;
        float lake27Yaw,lake27Steer,lake27Hint;
        Vector2 lake27Seat;
        int lake27Pace=-1;string lake27PaceText;
        // Read and written by the probe.
        internal bool lake27Scripted;internal float lake27Gas,lake27Way;
        internal bool Lake27Riding=>lake27Riding;
        internal bool Lake27Mounted=>TriumphRiding||Bike29Riding||lake27Riding;     // on the motorcycle, the bicycle or in the boat: not on their own feet
        internal bool Lake27Door()=>lake27Claim;
        internal float Lake27Rpm=>Lake27Boat.Live!=null?Lake27Boat.Live.hull.Rpm:0;
        internal float Lake27Speed=>Lake27Boat.Live!=null?Lake27Boat.Live.hull.Speed:0;
        internal float Lake27Load=>Lake27Boat.Live!=null?Lake27Boat.Live.order.throttle:0;

        void Lake27Hold(bool on){
            if(on==lake27Held)return;
            lake27Held=on;
            if(on){
                lake27KnownWas=move10Known;lake27MoverWas=move10On;
                Move10LimpDrop();Swim21Reset();
                move10Known=true;move10On=false;move10Live=false;
            }else{move10Known=lake27KnownWas;move10On=lake27MoverWas;move10Live=false;}
        }
        // On foot or swimming, beside the boat, and nearer to it than to the car.
        bool Lake27Beside(Lake27Boat boat){
            if(!walking||Lake27Mounted||rooms19Room!=null||aboard14||Coop16Riding||Move10Limp||BoltwoodBelow)return false;
            var at=TriumphMap(boat.body.position);var f=TriumphMap(boat.body.rotation*Vector3.forward).normalized;
            float gap=TriumphGap(player,at,f,1.45f,4.2f);
            if(gap>Lake27Grasp||boat.Over>0)return false;
            if(Move10Active&&Mathf.Abs(m10Y-boat.body.position.y)>2.2f)return false;
            var nose=Direction(parkedHeading);
            return TriumphGap(player,parked+nose*.1f,nose,2,4.4f)>=gap;
        }

        // Before Homecoming.Update.
        internal void Lake27Early(Lake27Boat boat){
            lake27Claim=lake27Tap=false;
            bool stopped=page!=0&&!Coop16Runs||World16Frozen,away=Coop16Runs&&(page!=0||typing||window16);
            if(stopped)return;
            if(lake27Riding&&(!walking||aboard14||(player-lake27Seat).sqrMagnitude>9)){Lake27Abandon(boat);return;}
            lake27Tap=!away&&Tap(Key.F);
            bool beside=!Coop29Remote(2)&&!lake27Riding&&!TriumphDoor()&&Lake27Beside(boat);
            if(beside&&QuestOn84){
                if(lake27Tap)RefuseOdd84(LaneOdd84.Boat);
                lake27Tap=false;return;
            }
            lake27Claim=lake27Tap&&(lake27Riding||beside);
            if(beside)lake27Hint=Time.unscaledTime+.25f;     // a time, not a countdown: a boat that unloads stops calling this
            if(!lake27Riding)return;
            pace=0;move10Live=false;
            float speed=boat.hull.Speed,gas=0,way=0;
            if(up14&&Mathf.Abs(speed)>=8)Lower14();
            if(lake27Scripted){gas=lake27Gas;way=lake27Way;}
            else if(!away){
                gas=Pad16.Gas((Held(Key.W)||Held(Key.UpArrow)?1:0)-(Held(Key.S)||Held(Key.DownArrow)?1:0));
                way=Pad16.Turn((Held(Key.D)||Held(Key.RightArrow)?1:0)-(Held(Key.A)||Held(Key.LeftArrow)?1:0));
            }
            float dt=Time.deltaTime;
            // The lever goes through neutral; the tiller has less room the faster the boat slides.
            int gear=gas>.05f?1:gas<-.05f?-1:0;
            ref var order=ref boat.order;
            if(gear!=order.gear)order.throttle=Mathf.MoveTowards(order.throttle,0,dt*4);
            if(gear!=order.gear&&order.throttle<=.02f)order.gear=gear;
            if(gear==order.gear)order.throttle=Mathf.MoveTowards(order.throttle,Mathf.Abs(gas),dt*1.4f);
            float room=Mathf.Lerp(40,17,Mathf.InverseLerp(1.5f,6.5f,Mathf.Abs(speed)));
            lake27Steer=Mathf.MoveTowards(lake27Steer,way*room,dt*(way==0?70:80));
            order.steer=lake27Steer;order.running=true;
            Lake27Sit(boat);Lake27Camera(boat);
        }
        void Lake27Sit(Lake27Boat boat){
            var t=boat.body.transform;
            player=lake27Seat=TriumphMap(t.TransformPoint(T.Seat));
            heading=Heading(TriumphMap(t.forward));
        }
        // After Homecoming.Update.
        internal void Lake27Late(Lake27Boat boat){
            if(!boat.body.gameObject.activeSelf)return;
            bool going=(page==0||Coop16Runs)&&!World16Frozen;
            if(going){
                if(lake27Riding){
                    if(!walking||aboard14){Lake27Abandon(boat);return;}
                    Lake27Sit(boat);lastPose=player;bodyAngle=heading;
                    if(boat.Over>.6f){
                        Lake27Out(boat,true);
                        Tell("\"The boat stays. I go.\"",3);
                    }else if(lake27Claim){
                        toast="";
                        Lake27Out(boat,Mathf.Abs(boat.hull.Speed)>BailSpeed70);
                    }
                }else if(lake27Claim&&walking){toast="";if(coop16On)Coop29RequestMount(2,TriumphMap(boat.body.position),boat.body.rotation.eulerAngles.y*Mathf.Deg2Rad);else Lake27In(boat);}
                if(!lake27Riding&&boat.Over>6)boat.Righted();
            }
            if(lake27Riding)Lake27Pose(boat);
        }
        internal void Lake27In(Lake27Boat boat){
            Lake27Hold(true);
            lake27Riding=true;lake27Steer=0;lake27ViewWas=onFootView;onFootView=false;
            boat.Board();Lake27Sit(boat);lastPose=player;lake27Yaw=heading;
            cruise=false;gaze=pitch=0;floor=null;
            Tell(Pad16Hints.Either("{Forward} Throttle  /  {ReverseDrop} Astern  /  {Left} {Right} Steer  /  {Camera} View  /  {EnterExit} Get out","{Gas} Throttle  /  {Brake} Astern  /  {Move} Steer  /  {View} View  /  {Board} Get out"),6);
        }
        // The boat suspends Move10, so Swim21Depth reports zero until we dismount.
        float Lake27Depth66(Vector2 p)=>town.Swim21Surface(p,out float level)?level-data.Height(p):0;
        Vector2 Lake27SwimExit61(Lake27Boat boat){
            var side=TriumphMap(boat.body.transform.right).normalized;
            var to=player+side*1.25f;
            var other=player-side*1.8f;
            float depth=Lake27Depth66(to),opposite=Lake27Depth66(other);
            // A small difference can put only one side in swimming water.
            return opposite>depth+.3f||depth<Swim21Float&&opposite>=Swim21Float?other:to;
        }
        // Out onto the nearest dry thing (dock, bank, shallows), else over the side.
        internal void Lake27Out(Lake27Boat boat,bool thrown){
            var at=TriumphMap(boat.body.position);
            float level=boat.Afloat?boat.Level:data.Height(at),best=float.PositiveInfinity;
            var to=at;
            lake27Riding=false;lake27Claim=false;
            if(!thrown)for(int ring=0;ring<4;ring++)for(int k=0;k<24;k++){
                var p=player+Direction(k*Mathf.PI/12)*(.75f+ring*.45f);
                if(town.Tile(p)==null||TriumphGap(p,at,TriumphMap(boat.body.transform.forward).normalized,1.45f,4.2f)<.12f)continue;
                float ground=data.Height(p)+town.WalkLift(p);
                if(ground<level-.55f||ground>level+1.15f)continue;
                Move10Gather(p,4);
                town.swim21Pass=true;bool shut=town.Blocked(p,.2f);town.swim21Pass=false;
                if(shut||!Move10Room(p,ground))continue;
                float score=(p-player).magnitude+(ground<level+.02f?1.6f:0);
                if(score<best){best=score;to=p;}
            }
            Coop29ParkMount(2,at,boat.body.rotation.eulerAngles.y*Mathf.Deg2Rad);
            boat.Leave();
            Lake27Hold(false);
            onFootView=lake27ViewWas;pace=runWeight=speed=0;
            bool swim=float.IsInfinity(best);
            if(swim)to=Lake27SwimExit61(boat);
            player=lastPose=to;bodyAngle=yaw=heading;
            if(Move10On){
                Move10Begin();
                if(swim&&Swim21Level(to,out float surface))Coop29EnterWater(to,surface);
            }
            ReleaseCamera();
        }
        void Coop29EnterWater(Vector2 to,float level){
            if(Swim21On&&level-data.Height(to)>=Swim21Float){
                swim21Surf=level;Swim21Enter(.2f);swim21Rising=true;
                m10Y=m10ViewY=m10CamY=level-Swim21Body;
                Swim21Splash(to,level,18,.4f);
            }
        }
        // A jump on the map, R or a load took the player away.
        void Lake27Abandon(Lake27Boat boat){
            Coop29ParkMount(2,TriumphMap(boat.body.position),boat.body.rotation.eulerAngles.y*Mathf.Deg2Rad);
            lake27Riding=false;boat.Leave();Lake27Hold(false);onFootView=false;ReleaseCamera();
        }
        internal void Lake27End(){
            if(lake27Riding){lake27Riding=false;onFootView=false;ReleaseCamera();}
            Lake27Hold(false);lake27Claim=false;
        }
        // On the stern bench, left hand on the tiller, right hand on the gunwale.
        void Lake27Pose(Lake27Boat boat){
            var rig=activePerson;
            if(rig==null)return;
            var t=boat.body.transform;
            walker.SetPositionAndRotation(t.position,t.rotation);
            walker.gameObject.SetActive(!onFootView);
            if(onFootView)return;
            if(rig.body.parent!=walker)rig.body.SetParent(walker,false);
            rig.body.localPosition=Vector3.zero;rig.body.localRotation=Quaternion.identity;
            rig.seat.Apply(0);
            rig.pelvis.position=walker.TransformPoint(T.Seat+new Vector3(0,.1f,.02f));
            Coop29BoatPose(rig,t,boat.order.steer,t.position);
        }
        static void Coop29BoatPose(CastRig rig,Transform t,float steer,Vector3 origin){
            // Upright against the lean of the boat, as people sit.
            var chest=rig.head.position-rig.pelvis.position;
            var want=(Vector3.up*1.6f+t.up+t.forward*.25f).normalized*chest.magnitude;
            rig.spine.rotation=Quaternion.FromToRotation(chest,want)*rig.spine.rotation;
            Vector3 up=t.up,right=t.right,ahead=t.forward;
            var handle=T.Pivot+Quaternion.AngleAxis(-steer,Vector3.up)*(new Vector3(.035f,.725f,-1.84f)-T.Pivot);
            TriumphLimb(rig.left.upper,rig.left.lower,rig.left.wrist,origin+t.rotation*(handle+new Vector3(0,.03f,-.03f)),-up-right*.5f+ahead*.2f);
            TriumphLimb(rig.right.upper,rig.right.lower,rig.right.wrist,origin+t.rotation*(new Vector3(.64f,.62f,-1.32f)),-up+right*.4f-ahead*.4f);
            for(int i=0;i<2;i++){
                var side=i==0?rig.left:rig.right;
                TriumphLimb(side.thigh,side.knee,side.ankle,origin+t.rotation*(new Vector3(T.Seat.x+side.sign*.12f,.13f,-.98f)),ahead*.5f+up);
                side.ankle.rotation=t.rotation*side.restFoot;
            }
        }
        void Lake27Camera(Lake27Boat boat){
            var t=boat.body.transform;float speed=Mathf.Abs(boat.hull.Speed);
            if(onFootView){
                var eye=t.TransformPoint(T.Seat+new Vector3(0,.78f,.12f)*PlayerSize);
                HoldCamera(eye,eye+Quaternion.Euler(5,heading*Mathf.Rad2Deg,0)*Vector3.forward*10,72);
                return;
            }
            lake27Yaw=Mathf.LerpAngle(lake27Yaw*Mathf.Rad2Deg,heading*Mathf.Rad2Deg,1-Mathf.Exp(-Time.unscaledDeltaTime*3.2f))*Mathf.Deg2Rad;
            var back=Direction(lake27Yaw);var at=TriumphMap(t.position);
            float range=6.4f+Mathf.Min(1.6f,speed*.2f),base_=boat.Afloat?boat.Level:t.position.y;
            for(float d=1.6f;d<range;d+=.4f)if(town.InBuilding(at-back*d)){range=d-.4f;break;}
            var from=at-back*range;
            float high=Mathf.Max(base_+2.35f,data.Height(from)+town.WalkLift(from)+.9f);
            HoldCamera(new Vector3(from.x,high,-from.y),new Vector3(at.x+back.x*1.8f,base_+.75f,-(at.y+back.y*1.8f)),58+Mathf.Min(8,speed*.9f));
        }
        internal void Lake27Foam(Vector3 at,float level,int count,float size,float reach){
            if(OnSpray18)kitSpray18.Swim21Splash(new Vector3(at.x,level,at.z),count,size,reach);
        }
        void Lake27Hud(){
            if(page!=0||cleanFrame)return;
            if(Time.unscaledTime<lake27Hint&&!lake27Riding&&walking){
                string prompt=Pad16.Text(Pad16Hints.Either("{EnterExit}   Get into the boat","{Board}   Get into the boat"));
                Fill(W*.5f-150,H-180,300,36,Ink);Fill(W*.5f-150,H-180,3,36,Gold);
                Center(prompt,W*.5f-150,H-180,300,36,15,Milk,bold);
            }
            var boat=Lake27Boat.Live;
            if(!lake27Riding||boat==null)return;
            int now=Mathf.RoundToInt(Mathf.Abs(boat.hull.Speed)*2.23694f);
            if(now!=lake27Pace){lake27Pace=now;lake27PaceText=now+" mph";}
            Fill(W-190,H-120,170,34,Glass);Center(lake27PaceText,W-190,H-120,170,34,16,Milk,bold);
        }
    }
}
