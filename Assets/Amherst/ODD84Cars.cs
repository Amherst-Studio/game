using UnityEngine;
using Form = Amherst.KerbsideKit.Builder;
using Paint = Amherst.KerbsideKit.Paint;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // Use the streamed crowns, including planted trees that aren't in the survey.
        internal bool ClearSkyOdd84(Vector2 at){
            var first=WorldData.Cell(at-new Vector2(86,106));
            var last=WorldData.Cell(at+new Vector2(86,46));
            float ground=Data.Height(at);
            for(int y=first.y;y<=last.y;y++)for(int x=first.x;x<=last.x;x++){
                if(!active.TryGetValue(new Vector2Int(x,y),out var block))return false;
                if(block.grove==null)continue;
                foreach(var tree in block.grove){
                    if(tree.species>=18||tree.model13>Trees13)continue;
                    var m=tree.pose;
                    float east=Mathf.Abs(m.m03-at.x),north=m.m23+at.y;
                    if(north< -46||north>106||east>86||east>46&&east>north*1.15f+22)continue;
                    int model=Which18(tree.model13);
                    var pose=Pose18(model,tree.species,tree.treeWell,m,out float height);
                    float radius=.5f*kinds18[model].width*Mathf.Sqrt(pose.m00*pose.m00+pose.m20*pose.m20);
                    // Include the walker's six-meter freedom around the mark.
                    float distance=Mathf.Sqrt(east*east+north*north)-radius-6;
                    if(distance<25)return false;
                    if(north>0&&east<north*1.15f+radius+6&&m.m13+height-ground>1.5f+distance*.38f)return false;
                }
            }
            return true;
        }
    }

    public sealed partial class Homecoming
    {
        float watchIdleOdd84;
        internal void WatchOdd84(Vector3 center,Vector2 mark){
            if(!Events16Afoot||Valley.Paused||page!=0||up14||!GameOwnsInput||inspecting||guns27Aiming||wheelOpen70||
               (player-mark).sqrMagnitude>36||pace>.02f||Actions.Vector(Cmd.Motion).sqrMagnitude>.01f||
               Pad16.On&&Mathf.Max(Actions.Vector(Cmd.Look).sqrMagnitude,Actions.Vector(Cmd.Move).sqrMagnitude)>
                   Pad16.Host.pad16Dead*Pad16.Host.pad16Dead||
               I1Tap(Cmd.Camera)||lookingBack||Actions.Held(Cmd.Primary)||Actions.Held(Cmd.Secondary)){
                watchIdleOdd84=0;return;
            }
            float dt=Valley.Dt;
            watchIdleOdd84+=dt;
            if(watchIdleOdd84<3)return;
            var delta=center-data.World(player,1.6f);
            float bearing=Mathf.Atan2(delta.x,delta.z);
            float slope=delta.y/Mathf.Max(1,new Vector2(delta.x,delta.z).magnitude);
            // In chase view raising the aim starts after the camera reaches the ground.
            float tilt=onFootView?(3+Mathf.Atan(slope)*Mathf.Rad2Deg)/12:
                -.9f-((footDistance+2.34f)*slope+(1.53f-StrollAim33)*PlayerSize)/1.64f;
            float blend=1-Mathf.Exp(-3*dt);
            heading+=Mathf.Clamp(Angle(heading+gaze,bearing)*blend,-dt*1.25f,dt*1.25f);
            pitch+=Mathf.Clamp((Mathf.Clamp(tilt,-4,4)-pitch)*blend,-dt*1.8f,dt*1.8f);
        }
        internal void ExitForWatchOdd84()=>Tell("Step out to take the bet.",3);
        internal void FailedOdd84()=>Tell("Failed. Try again in 20 minutes.",4);
        internal Vector2 CarOdd84=>parked;
        internal float HeadingOdd84=>parkedHeading;
        internal byte ShapeOdd84=>(byte)(FleetOwn78?OwnShape78==Cars18.Muscle?11:10:touring?12:13);
        internal bool AvailableOdd84=>Events16Afoot&&!street13Other&&!missions13Lent&&!loaned78&&!Board18Busy&&
            !boltwoodParked&&parkFloor==null&&!Wreck31Dead(Wreck31Active);
        internal int NightOdd84=>live23?.Day??0;
        internal void WinCarOdd84(){
            if(Owned78(2))return;
            if(Dealer126Full){
                StreetPay(Prices78[2],"Car prize");
                Street13StageCash();
                return;
            }
            Grant124(2,1,0);
            Save();
            Tell("Muscle car added to your garage",4);
        }

        // The parked slot already travels with a player on foot. Moving that slot keeps
        // the paint, damage and keys and never leaves a second car behind on disconnect.
        internal bool DriveOdd84(ref Steer79 steer,ref float pace,float dt,bool brake){
            var forward=Direction(parkedHeading);
            var ahead=parked+forward*6;
            if(!RoadNear(ahead,out var road)||road.distance>road.width+2||
                !LaneNear(ahead,forward,out var lane,out float angle)||Vector2.Dot(Direction(angle),forward)<.7f)return false;
            var point=parked+forward*3.3f;
            if(!Events16Resident(point)||town.Blocked(point,1.05f)||town.Crash8Water(point,.65f)||
               (point-player).sqrMagnitude<3)return false;
            foreach(var other in town.passing){
                var p=other.pose.GetPosition();
                var map=new Vector2(p.x,-p.z);
                if((map-parked).sqrMagnitude>1&&(map-point).sqrMagnitude<6.25f)return false;
            }
            var tangent=Direction(angle);
            // He rides the brake and keeps correcting toward the curb.
            float wobble=Mathf.Sin(steer.travel79*.23f);
            float target=brake?0:4.7f+2.3f*wobble;
            pace=Mathf.MoveTowards(pace,target,dt*(brake?5:2.8f));
            if(pace<.025f)return !brake;
            var look=lane+new Vector2(-tangent.y,tangent.x)*(.76f*wobble);
            steer.Lane79(ref parked,ref forward,look-tangent*6,tangent,pace*dt,OwnShape78,dt,this);
            parkedHeading=Heading(forward);
            travel78+=pace*dt;
            return true;
        }

        readonly Boarding52 valetEntryOdd84=new Boarding52();
        readonly Neighborhood.Open18 valetDoorOdd84=new Neighborhood.Open18();
        internal void CloseOdd84(){
            if(valetDoorOdd84.on){
                valetDoorOdd84.on=false;
                Neighborhood.peers52.Remove(valetDoorOdd84);
            }
            if(valetEntryOdd84.rig?.body)valetEntryOdd84.rig.body.localScale=Vector3.one*valetEntryOdd84.rig.stature;
            valetEntryOdd84.rig=null;
        }
        void PoseCarsOdd84(CastRig rig,int kind,int folk,byte role,byte act,float dt){
            if(kind==39){
                if(act!=0){
                    var sky=Quaternion.LookRotation(new Vector3(0,.62f,1));
                    rig.head.rotation=Quaternion.RotateTowards(rig.body.parent.rotation,sky,53)*
                        Quaternion.Inverse(rig.body.parent.rotation)*rig.head.rotation;
                }
                return;
            }
            if(kind!=35||act==0)return;
            var motion=valetEntryOdd84;
            var root=rig.body.parent;
            var turn=root.rotation;
            var pos=root.position;
            var shape=role==10?Cars18.Hatchback:Cars18.Muscle;
            var b=role<=11?Cars18.Body(shape):null;
            bool entering=act<=16;
            bool start=act!=16&&(motion.rig!=rig||motion.entering!=entering);
            if(start&&entering){
                CloseOdd84();
                rig.body.position=pos-root.right*1.62f;
                motion.Capture(rig,true);
            }
            Vector3 seat=b?.Seat+new Vector3(0,.09f,0)??new Vector3(-.39f,.48f,-.07f);
            rig.seat.Apply(0,1,.32f);
            rig.body.position+=pos+turn*seat-rig.pelvis.position;
            var wheel=pos+turn*(b?.Wheel??new Vector3(-.39f,.79f,.32f));
            var frame=turn*Quaternion.Euler(20,0,0);
            var offset=root.right*(b?.wheelSize??.16f);
            PlaceArm(rig.left,wheel-offset,frame,turn);
            PlaceArm(rig.right,wheel+offset,frame,turn);
            if(act==16){CloseOdd84();return;}
            if(start){
                // Capture the seated skeleton before posing the first step out.
                if(!entering){CloseOdd84();motion.Capture(rig,true);}
                motion.Begin(entering,b,role==12,null,pos,turn,pos-root.right*1.62f);
                townAudio?.CarDoor23(pos,b!=null?TownAudio.Vehicle23(shape):role==12?"coupe":"roadster",motion.walk,motion.walk+1.4f);
                if(motion.door>=0){
                    valetDoorOdd84.on=true;
                    valetDoorOdd84.at=pos;
                    System.Array.Clear(valetDoorOdd84.door,0,valetDoorOdd84.door.Length);
                    Neighborhood.peers52.Add(valetDoorOdd84);
                }
            }
            float t=(entering?act-1:act-17)/14f*2.25f;
            if(motion.door>=0){
                valetDoorOdd84.door[motion.door]=motion.Swing(t-motion.walk);
                motion.ReadPanel(valetDoorOdd84);
            }
            if(!entering){
                rig.idle.Apply(0);
                rig.body.position=pos-root.right*1.62f;
            }
            motion.Pose(this,pos,turn,t,dt);
        }
        HeliView73 patrolOdd84;
        internal void PatrolOdd84(Vector3 point,Vector3 target){
            patrolOdd84??=new HeliView73(this);
            patrolOdd84.Show73(point,Quaternion.Euler(4,90,-5),target,true,false,false,Valley.Paused?0:Valley.Dt);
        }
        internal void EndPatrolOdd84(){
            watchIdleOdd84=0;
            patrolOdd84?.Dispose73();
            patrolOdd84=null;
        }
        internal bool OutfitOdd84(out Vector3 head,out Vector3 chest,out Quaternion facing,out Vector3 left,out Vector3 right){
            head=chest=left=right=default;facing=Quaternion.identity;
            if(events16Cast!=null)foreach(var person in events16Cast){
                if(!person.seen||person.folk!=0||person.held is not CastRig rig)continue;
                head=rig.head.position;
                chest=Vector3.Lerp(rig.pelvis.position,rig.head.position,.52f);
                facing=rig.body.parent.rotation;
                left=rig.left.ankle.position;
                right=rig.right.ankle.position;
                return true;
            }
            return false;
        }
    }

    public sealed partial class Events16Host
    {
        internal sealed class ValetOdd84 : Quest84
        {
            static readonly string[] chase=ClockOdd84("Catch your car on foot",95);
            static readonly Vector2 curb=new Vector2(-409.25f,1708);
            internal override string Id=>"valet";
            internal override string Title=>"Complimentary Parking";
            internal override int Weight(Homecoming g,int band,float hour,int weather,int rep)=>
                g!=null&&(hour>=22||hour<6)&&(g.Events16Player-curb).sqrMagnitude<230*230?16:0;
            internal override bool Place(Homecoming g,out Vector2 at,out float face){
                face=Mathf.PI*.5f;
                at=curb;
                return true;
            }
            internal override int Body(Homecoming g,int folk,byte role)=>g.Events16Body(24,false);
            Homecoming.Steer79 steering;
            Vector2 lastCar,corner,across;
            int around;
            float pace,clock;
            Prize prize;
            Mesh vest,shoe,lapels;
            internal override void Begin(Homecoming g,Vector2 at,float face){
                steering=default;pace=clock=0;prize=Prize.None;around=0;
                host.Events16FolkAdd(10,at,face,new Color(.34f,.1f,.13f));
            }
            // The spawn is out of earshot. Let the driver actually hear the offer.
            internal override void Greet(Homecoming g){
                if(clock!=0||(g.Events16Player-host.events16Home).sqrMagnitude>20*20)return;
                clock=-1;host.SayOdd84(370,0);
            }
            bool Ready(Homecoming g)=>g.AvailableOdd84&&(g.CarOdd84-host.events16Home).sqrMagnitude<18*18&&
                g.RoadNear(g.CarOdd84,out var road)&&road.distance<road.width+2;
            internal override bool HasAlt=>host.events16Phase<=1;
            internal override bool Reach(Homecoming g){
                if(host.events20Asking)return false;
                return host.events16Phase switch{
                    0=>(g.Events16Player-host.events16Home).sqrMagnitude<16*16,
                    1=>(g.Events16Player-host.events16Folk[0].at).sqrMagnitude<8*8,
                    2 or 3=>(g.Events16Player-host.events16Mark).sqrMagnitude<3.7f*3.7f,
                    _=>false
                };
            }
            internal override string Prompt(Homecoming g)=>!Reach(g)?"":host.events16Phase switch{
                0=>!Ready(g)?(!g.Events16Afoot?"Leader: park at the curb and step out":
                    !g.AvailableOdd84?"Leader: bring your own working car":"Park by the curb within 18 m"):"{Use} Hand over keys   hold {Use} Check his slippers",
                1=>"Kitchen closed   hold {Use} Call his bluff",
                2=>"{Use} Pound on the window",
                _=>"{Use} Demand your keys"
            };
            internal override void Use(Homecoming g){
                if(!Reach(g))return;
                if(host.events16Phase==0){
                    if(!Ready(g))return;
                    clock=0;
                    host.events16Joined=true;
                    host.events16Phase=1;
                    host.events16GoalLine="Follow him. The restaurant is closed.";
                    host.events16Folk[0].role=g.ShapeOdd84;
                    lastCar=g.CarOdd84;
                    // From the passenger curb, go around the nearer bumper.
                    var right=Direction(g.HeadingOdd84+Mathf.PI*.5f);
                    var forward=Direction(g.HeadingOdd84);
                    var delta=host.events16Folk[0].at-lastCar;
                    if(Vector2.Dot(delta,right)>0){
                        var end=lastCar+forward*(Vector2.Dot(delta,forward)>0?3.1f:-3.1f);
                        corner=end+right*1.65f;
                        across=end-right*1.65f;
                        if(g.Events16Clear(corner)&&g.Events16Clear(across))around=2;
                    }
                    host.SayOdd84(370,1);
                }else if(host.events16Phase==2&&clock>=2.35f)clock=35;
                else if(host.events16Phase==3)host.Ask84("He's got a fistful of tips.","Let him go","Take the tips");
            }
            internal override void Alt(Homecoming g){
                if(!Reach(g)||!HasAlt||!Ready(g))return;
                host.events16Joined=true;
                End(Prize.Keep,5);
            }
            internal override void Answer(Homecoming g,int pick){
                if(host.events16Phase==3&&pick<2)End(pick==0?Prize.Complete:Prize.Keep,pick==0?6:5);
            }
            void End(Prize p,int line){
                prize=p;clock=0;
                host.events16Phase=4;
                host.events16GoalLine=p==Prize.Keep?"Keys returned   +$95 in tips":"Keys returned   +$35";
                host.SayOdd84(370,line);
            }
            internal override int Reward(Prize p,int n)=>p==Prize.Keep?95:p==Prize.Complete?35:0;
            internal override void Failed(Homecoming g,string why)=>g.FailedOdd84();
            internal override void Hit(Homecoming g,int folk,float harm)=>host.Events16FailKind(g,"valet hurt");
            internal override void Tick(Homecoming g,float dt){
                if(!host.events16Joined){Greet(g);return;}
                ref var f=ref host.events16Folk[0];
                clock+=dt;
                if(host.events16Phase==4){
                    if(!g.AvailableOdd84){
                        host.Events16Finish(g,prize,prize==Prize.Keep?-1:2,"valet");
                        return;
                    }
                    if(f.act84!=0){
                        if(clock<2.3f)f.act84=(byte)(17+Mathf.Min(14,(int)(clock*6.5f)));
                        else{
                            f.at=f.goal=host.events16Mark;f.act84=0;f.pace=0;
                            g.CloseOdd84();
                        }
                    }else f.pace=0;
                    if(clock>=4.5f)host.Events16Finish(g,prize,prize==Prize.Keep?-1:2,"valet");
                    return;
                }
                // Recovery, switching vehicles or taking the wheel revokes the handoff.
                if(!g.AvailableOdd84||g.ShapeOdd84!=f.role||(g.CarOdd84-lastCar).sqrMagnitude>.25f||host.events16Play>=95){
                    host.Events16FailKind(g,"lost valet");return;
                }
                var door=g.CarOdd84+Direction(g.HeadingOdd84-Mathf.PI*.5f)*1.62f;
                if(host.events16Phase==1){
                    host.events16Mark=host.events16Goal=door;
                    var step=around==2?corner:around==1?across:door;
                    if(!host.Events20WalkFoot(g,ref f.at,ref f.face,step,1.55f,dt,true)){
                        f.goal=f.at;f.pace=1.55f;return;
                    }
                    if(around>0){around--;return;}
                    f.pace=0;
                    if(clock<5)return;
                    host.events16Phase=2;clock=0;
                    host.SayOdd84(370,2);
                }
                if(host.events16Phase==2){
                    host.events16GoalLine=chase[Mathf.Clamp(Mathf.CeilToInt(95-host.events16Play),0,95)];
                    if(clock>=2.35f&&!g.DriveOdd84(ref steering,ref pace,dt,clock>=30||steering.travel79>=124)){
                        host.events16Phase=3;clock=0;
                        host.SayOdd84(370,3);
                    }
                }else if(host.events16Phase==3){
                    if(!host.events20Asking&&clock>4&&f.wait==0){host.SayOdd84(370,4);f.wait=1;}
                    host.events16GoalLine=chase[Mathf.Clamp(Mathf.CeilToInt(95-host.events16Play),0,95)];
                }
                f.act84=host.events16Phase==2&&clock<2.35f?(byte)(1+Mathf.Min(14,(int)(clock*6.4f))):(byte)16;
                f.at=f.goal=host.events16At=g.CarOdd84;
                lastCar=g.CarOdd84;
                f.face=g.HeadingOdd84;f.pace=.06f;
                host.events16Mark=host.events16Goal=door;
            }
            internal override void Draw(Homecoming g,WorldData data){
                if(!g.OutfitOdd84(out _,out var chest,out var turn,out var left,out var right))return;
                if(!vest){
                    var form=new Form();
                    form.Tube(Vector3.down*.258f,Vector3.down*.09f,.196f,.181f,Paint.White,16,true,false);
                    form.Tube(Vector3.down*.09f,Vector3.up*.115f,.181f,.227f,Paint.White,16,false,false);
                    form.Tube(Vector3.up*.115f,Vector3.up*.216f,.227f,.177f,Paint.White,16);
                    vest=form.Make("Wine waistcoat");
                    form=new Form();
                    for(int i=-1;i<=1;i+=2){
                        form.Tube(new Vector3(0,.015f,.151f),new Vector3(i*.072f,.11f,.161f),.008f,.017f,Paint.White,7);
                        form.Tube(new Vector3(i*.072f,.11f,.161f),new Vector3(i*.114f,.216f,.101f),.017f,.012f,Paint.White,7);
                    }
                    for(int i=0;i<4;i++)form.Ball(new Vector3(0,-.018f-i*.058f,i==0?.151f:.141f),.011f,.011f,Paint.White,7,4);
                    lapels=form.Make("Ivory braid and studs");
                    form=new Form();
                    form.Ball(Vector3.zero,.065f,.05f,Paint.White,12,6);
                    shoe=form.Make("Bedroom slipper");
                }
                var props=host.events20Props;
                props.Put(vest,host.events20VelvetMat,Matrix4x4.TRS(chest,turn,new Vector3(1,1,.73f)));
                props.Put(lapels,host.events16Lit,Matrix4x4.TRS(chest,turn,Vector3.one));
                if(host.events16Folk[0].act84!=0)return;
                var toe=turn*new Vector3(0,-.04f,.085f);
                var size=new Vector3(1.24f,1.25f,2.46f);
                props.Put(shoe,host.events20TurkeyMat,Matrix4x4.TRS(left+toe,turn,size));
                props.Put(shoe,host.events20TurkeyMat,Matrix4x4.TRS(right+toe,turn,size));
            }
            internal override void Cleared(){
                host.events16Game?.CloseOdd84();
                if(vest)Object.Destroy(vest);
                if(shoe)Object.Destroy(shoe);
                if(lapels)Object.Destroy(lapels);
            }
        }

        internal sealed class UfoOdd84 : Quest84
        {
            // The public pull-off and field edge on Russellville Road, field_car and field_walk.
            static readonly Vector2 field=new Vector2(-2326.5f,-2110.2f);
            static readonly Vector2 car=new Vector2(-2322,-2112);
            static readonly string[] watch=ClockOdd84("Stand still and watch the northern sky",50);
            static readonly string[] walk=ClockOdd84("Join him in the field",150);
            static readonly string[] decide=ClockOdd84("Settle the bet",150);
            int sky;
            float clock;
            Prize prize;
            Mesh foil,bulb;
            Material aluminum;
            internal override string Id=>"ufo";
            internal override string Title=>"No Parking in Orbit";
            internal override int Weight(Homecoming g,int band,float hour,int weather,int rep)=>
                g!=null&&(hour>=21||hour<4.5f)&&weather!=3&&(g.Events16Player-field).sqrMagnitude<238*238?16:0;
            internal override bool Place(Homecoming g,out Vector2 at,out float face){
                at=field;face=2.45f;return true;
            }
            internal override int Body(Homecoming g,int folk,byte role)=>g.Events16Body(14,false);
            internal override void Begin(Homecoming g,Vector2 at,float face){
                clock=0;prize=Prize.None;
                int night=(g.NightOdd84+(Valley.Hour<5?9:0))%10;
                sky=night==7?5:night%2==0?3:4;
                host.Events16FolkAdd(1,at,face,new Color(.6f,.62f,.7f));
                host.Events20CarAdd(Cars18.Muscle,7,car,2.15f,true);
            }
            internal override void Greet(Homecoming g){
                if(clock!=0||(g.Events16Player-field).sqrMagnitude>20*20)return;
                clock=-1;host.SayOdd84(376,0);
            }
            internal override bool HasAlt=>false;
            internal override string Prompt(Homecoming g)=>!Reach(g)?"":host.events16Phase switch{
                0=>"{Use} Take the bet on foot",
                1=>"{Use} Start sky watch",
                _=>"{Use} Settle the bet"
            };
            internal override bool Reach(Homecoming g)=>
                !host.events20Asking&&(host.events16Phase<=1||host.events16Phase==4)&&
                (g.Events16Player-host.events16Mark).sqrMagnitude<25;
            bool FieldEdge(Homecoming g,out Vector2 spot){
                // Stay on the field side of the public pull-off. Only the leader picks the mark.
                for(int distance=42;distance<=98;distance+=8)for(int i=0;i<7;i++){
                    var d=Direction(.15f+((i+1)/2)*((i&1)==1?.16f:-.16f));
                    spot=field+d*distance;
                    if(!g.TownView.ClearSkyOdd84(spot)||!host.Foot42(g,spot))continue;
                    bool clear=true;
                    for(int step=1;step<distance;step++){
                        if(!host.Foot42(g,field+d*step)){clear=false;break;}
                    }
                    if(clear)return true;
                }
                spot=default;return false;
            }
            internal override void Use(Homecoming g){
                if(!Reach(g))return;
                if(host.events16Phase==0){
                    if(!g.Events16Afoot){g.ExitForWatchOdd84();return;}
                    if(!FieldEdge(g,out var spot)){host.Events16Clear("field blocked");return;}
                    host.events16Joined=true;
                    host.events16Phase=1;
                    host.SayOdd84(376,1);
                    ref var actor=ref host.events16Folk[0];
                    actor.goal=spot;
                    actor.pace=1.9f;
                    host.MarkOdd84(actor.goal,walk[150]);
                }else if(host.events16Phase==1){
                    host.events16Phase=2;
                    host.events16At=host.events16Goal+new Vector2(-43,-76);
                    clock=0;
                }else if(host.events16Phase==4){
                    host.Ask84("He bet the car.","Take the car","Let him keep it");
                }
            }
            internal override void Answer(Homecoming g,int pick){
                if(host.events16Phase!=4||pick>1)return;
                prize=pick==0?Prize.Keep:Prize.Complete;
                host.events16Phase=5;
                clock=0;
                if(pick==0)host.SayOdd84(376,6);
                host.events16GoalLine=pick==0?"Muscle car for the garage   +$45":"He keeps the car   +$120";
            }
            internal override int Reward(Prize p,int number)=>p==Prize.Keep?45:p==Prize.Complete?120:0;
            internal override void Won(Homecoming g,int dollars,bool leader){
                if(dollars==45)g.WinCarOdd84();
            }
            internal override void Failed(Homecoming g,string why)=>g.FailedOdd84();
            internal override void Hit(Homecoming g,int folk,float harm)=>host.Events16FailKind(g,"sky watcher hurt");
            internal override void Tick(Homecoming g,float dt){
                if(!host.events16Joined){Greet(g);return;}
                ref var f=ref host.events16Folk[0];
                if((f.at-f.goal).sqrMagnitude<.25f)f.pace=0;
                if(host.events16Phase==5){
                    clock+=dt;
                    if(clock>=4.5f)host.Events16Finish(g,prize,prize==Prize.Keep?-1:2,"sky watch");
                    return;
                }
                int left=Mathf.CeilToInt(150-host.events16Play);
                if(left<=0){host.Events16FailKind(g,"missed sighting");return;}
                if(host.events16Phase==1){
                    host.events16GoalLine=walk[left];return;
                }
                if(host.events16Phase==2){
                    if(!g.Events16Afoot||(g.Events16Player-host.events16Goal).sqrMagnitude>36){
                        host.events16GoalLine=walk[left];
                        return;
                    }
                    clock+=dt;
                    host.events16GoalLine=watch[Mathf.Clamp(Mathf.CeilToInt(50-clock),0,50)];
                    if(clock<50){
                        // Pinpricks on the horizon converge before there is enough light to identify them.
                        f.act84=1;
                        host.events16At=host.events16Goal+new Vector2(-43,-56-(50-clock)*.4f);
                        return;
                    }
                    host.events16Phase=3;
                    host.SayOdd84(376,2);
                    f.act84=(byte)sky;
                    clock=0;
                }
                // The existing scene point carries the aircraft's ground track to every viewer.
                clock+=dt;
                host.events16At=host.events16Goal+new Vector2(Mathf.Min(clock,20)*6-43,-56);
                if(host.events16Phase==3){
                    host.events16GoalLine="Look up to the north";
                    if(clock<7)return;
                    host.SayOdd84(376,sky);
                    host.events16Phase=4;
                }
                host.events16GoalLine=decide[left];
            }
            internal override void Draw(Homecoming g,WorldData data){
                if(!foil){
                    var shape=new Form();
                    shape.Tube(new Vector3(0,.058f,0),new Vector3(.03f,.36f,0),.157f,.016f,Paint.Silver,9,true);
                    shape.Tube(new Vector3(0,.044f,0),new Vector3(0,.086f,0),.17f,.163f,Paint.Silver,12,true);
                    foil=shape.Make("Folded foil");
                    aluminum=Valley.NewMaterial("Lit");
                    if(aluminum){
                        aluminum.SetFloat("_Metallic",.78f);
                        aluminum.SetFloat("_Smoothness",.54f);
                    }
                    shape=new Form();
                    shape.Ball(Vector3.zero,.56f,.46f,Paint.White,10,6);
                    bulb=shape.Make("Running light");
                }
                if(g.OutfitOdd84(out var head,out _,out var turn,out _,out _))
                    host.events20Props.Put(foil,aluminum,Matrix4x4.TRS(head,turn,Vector3.one),cast:true);
                int act=host.events16Folk[0].act84;
                if(act==0)return;
                var target=data.World(host.events16Goal,0);
                var path=host.events16At-host.events16Goal;
                var center=target+new Vector3(path.x,39,-path.y);
                if(host.events16Phase is 2 or 3)g.WatchOdd84(center,host.events16Goal);
                if(act==1){
                    float spread=(-path.y-56)*.36f;
                    for(int i=-1;i<=1;i++){
                        var p=center+new Vector3(i*spread,0,0);
                        host.events20Props.Put(bulb,host.events20GoldMat,Matrix4x4.TRS(p,Quaternion.identity,Vector3.one*.38f));
                    }
                    return;
                }
                if(act==3){
                    g.PatrolOdd84(center,target);return;
                }
                for(int i=0;i<6;i++){
                    float a=i*Mathf.PI/3+path.x*.038f;
                    Vector3 offset=act==4?new Vector3(Mathf.Cos(a)*11,Mathf.Sin(a)*10,0):
                        new Vector3(Mathf.Cos(a)*7,Mathf.Sin(path.x*.07f)*5,Mathf.Sin(a)*7);
                    host.events20Props.Put(bulb,host.events20GoldMat,Matrix4x4.TRS(center+offset,Quaternion.identity,Vector3.one));
                }
            }
            internal override void Cleared(){
                host.events16Game?.EndPatrolOdd84();
                if(foil)Object.Destroy(foil);
                if(aluminum)Object.Destroy(aluminum);
                if(bulb)Object.Destroy(bulb);
            }
        }
    }
}
