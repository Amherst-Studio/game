using System.Collections;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Neighbor bus30Seat,bus30Door;
        // Message 1 has no spare flag bits. In the passenger pose the unused
        // stride and phase bytes carry the traffic uid, high byte first.
        const int Bus30DriverPose=35,Bus30PassengerPose=36;
        static bool Bus30Driver(Coop16Guest g)=>g.pose.pose==Bus30DriverPose&&
            (g.flags&(F16Other|F16Riding|F16Walking))==F16Other&&g.type==Cars18.BoxTruck;
        static Vector3 Bus30Place(int id)=>new Vector3((id&1)==0?.59f:-.59f,1.04f,-.43f-.81f*(id/2));
        Neighbor Bus30Find(int uid){
            foreach(var c in traffic)if((c.uid&65535)==uid&&c.manners22.job==Job22.Bus)return c;
            return null;
        }
        bool Bus30Occupied(Neighbor c){
            if(c.manners22.job!=Job22.Bus)return false;
            if(c==bus30Seat)return true;
            if(coop16On)foreach(var g in coop16Guests)
                if(g.here&&g.heard&&g.bus30Ride==(c.uid&65535))return true;
            return false;
        }
        int bus30ExitFrame=-1;
        int bus30Uid,bus30Here,bus30Destination;
        bool bus30Requested,bus30Taken,bus30GuestTaken;
        float bus30Hold;
        string bus30Hint,bus30Eta,bus30Title;
        int bus30Display=-1,bus30Range=-1,bus30Compass=-1;
        static readonly string[] Bus30Directions={"N","NE","E","SE","S","SW","W","NW"};
        bool Bus30Open(Neighbor c)=>c!=null&&c.manners22.job==Job22.Bus&&
            !Wreck31Dead(Wreck31Traffic(c))&&c.crash8==0&&c.speed<.3f&&c.manners22.door>.72f;
        bool Bus30AtDoor(Neighbor c,Vector2 at,int n){
            if(!Bus30Open(c))return false;
            var stop=bus30Calls[n];
            var delta=at-c.lane;
            return (stop.wait-at).sqrMagnitude<81&&(c.lane-stop.point).sqrMagnitude<=121&&
                Vector2.Dot(c.forward,stop.forward)>=.7f&&Vector2.Dot(delta,Right22(c.forward))>1&&
                Mathf.Abs(Vector2.Dot(delta,c.forward)-1.3f)<6;
        }

        int Bus30Nearest(Vector2 at){
            int best=0;float distance=float.PositiveInfinity;
            for(int i=0;i<bus30Calls.Length;i++){
                float d=(at-bus30Calls[i].wait).sqrMagnitude;
                if(d<distance){distance=d;best=i;}
            }
            return best;
        }
        void Bus30Tick(float dt){
            if(!bus30Ready||dt<=0)return;
            bus30Door=null;
            bus30Here=Bus30Nearest(player);
            foreach(var c in traffic){
                if(!Bus30Open(c)||(c.lane-player).sqrMagnitude>24*24)continue;
                if(Bus30AtDoor(c,player,bus30Here))bus30Door=c;
            }
            if(bus30Seat==null){
                if(bus30Door!=null&&!up14&&I1Tap(Cmd.Interact)&&!RefuseOdd84(LaneOdd84.Bus))Bus30Board();
                return;
            }
            var bus=bus30Seat;
            if(!aboard14||!walking||bus.uid!=bus30Uid||bus.manners22.job!=Job22.Bus||
               (!skipping14&&(bus.lane-player).sqrMagnitude>30*30)){
                Bus30Leave(false);return;
            }
            var damage=Wreck31At(Wreck31Traffic(bus));
            if(bus.crash8!=0||damage?.Dead==true||!traffic.Contains(bus)){
                Bus30Evacuate(damage?.Burning==true);return;
            }
            look14+=Angle(headingWas14,heading);
            Bus30Follow();
            if(Bus30Open(bus)){
                bus30Destination=Bus30Next(bus30Here);
                if(bus30Requested){Bus30Leave(true);return;}
            }else if(Coop29Host&&bus.manners22.move==Move22.Lane)bus30Destination=bus.bus30Next;
            bool hold=!up14&&!skipping14&&!Bus30Open(bus)&&RawHeld14(Actions.Legacy(Cmd.JumpBrake));
            bus30Hold=hold?bus30Hold+dt:0;
            if(bus30Hold>.75f){
                bus30Hold=0;
                if((bus30Calls[bus30Destination].point-player).sqrMagnitude>95*95)
                    StartCoroutine(Bus30Skip());
            }
        }
        bool Bus30CanBoard=>!QuestOn84&&walking&&!aboard14&&!Coop16Riding&&!Move10Busy&&!Move10Limp&&
            !Bike29Riding&&!TriumphRiding&&!Lake27Mounted&&rooms19Room==null&&!inspecting&&
            !ride14.Wanted&&!ride14.OnCall&&rideCar14==null&&street13Outcome==0;
        bool Bus30Approve(in Coop29Request q){
            if(!Coop29Host||!bus30Ready||!Coop29PlayerSeat(q.seat)||(uint)q.kind>=bus30Calls.Length)return false;
            var c=Bus30Find(q.index);
            if(c==null||c.bus30Next!=q.kind)return false;
            if(q.seat==Coop16Me)return Bus30CanBoard&&Bus30AtDoor(c,player,q.kind);
            var g=coop16Guests[q.seat];
            return g.here&&g.heard&&(g.flags&(F16Walking|F16Down|F16Riding|F16Indoors|F16Triumph))==F16Walking&&
                Bus30AtDoor(c,g.map,q.kind);
        }
        bool Bus30Board(){
            if(!Bus30CanBoard||!Bus30AtDoor(bus30Door,player,bus30Here))return false;
            if(!coop16On)return Bus30Sit(bus30Door,bus30Here);
            if(StreetCash<1){Tell("Copper Loop   •   $1 cash needed");return false;}
            if(!Coop29Host&&!coop16CarsHeard)return false;
            if(coop29Pending[Coop29BoardBus].open){
                Coop29Ask(Coop29BoardBus,0,0,default,0,null);return false;
            }
            int uid=bus30Door.uid&65535,n=bus30Here;
            return Coop29Ask(Coop29BoardBus,n,uid,player,0,(ok,_)=>{
                if(ok)Bus30Sit(Bus30Find(uid),n);
                else Tell("Can't board here. Try the next bus");
            });
        }
        bool Bus30Sit(Neighbor bus,int n){
            // A late grant must never charge someone who moved or missed the bus.
            if(!Bus30CanBoard||!Bus30AtDoor(bus,player,n)||!traffic.Contains(bus))return false;
            if(!StreetWallet.TrySpend(1,"Copper Loop")){Tell("Copper Loop   •   $1 cash needed");return false;}
            bus30Seat=bus;bus30Uid=bus.uid;
            bus30Destination=Bus30Next(n);bus30Requested=false;
            aboard14=true;move10Live=onFootView=false;
            speed=pace=runWeight=gaze=pitch=look14=bus30Hold=0;
            Idle133BoardView();Bus30Follow();CutHistory();
            return true;
        }
        void Bus30Follow(){
            player=lastPose=bus30Seat.lane;floor=bus30Seat.deck;
            heading=headingWas14=bodyAngle=Heading(bus30Seat.forward)+look14;
            voice14?.Hum(.45f,bus30Seat.speed);
        }
        void Bus30Request(){
            if(skipping14)return;
            if(Bus30Open(bus30Seat)){Bus30Leave(true);return;}
            if(!bus30Requested){bus30Requested=true;LifeFx82("fx.request82",Valley.PlayerPos+Vector3.up,.35f);}
        }
        void Bus30Evacuate(bool fire){
            Bus30Leave(true,true);
            Lower14();
            Tell(fire?"Bus on fire! Get clear now!":"Bus out of service. Move away.",fire?Wreck31Damage.Fuse:5);
        }
        void Bus126ExitPose(Neighbor bus,out Vector2 at,out Vector2 forward){
            at=bus.lane;forward=bus.forward;
            if(bus.crash8!=0){
                var body=crash8Cars[bus.crash8-1].body;
                at=Move10Map(body.position);
                var dir=Move10Map(body.rotation*Vector3.forward);
                if(dir.sqrMagnitude>.05f)forward=dir.normalized;
            }else if(coop16Client){
                // Loose buses leave the guest's lane list but keep their traffic ID.
                for(int i=0;i<coop16CarCount;i++){
                    var c=coop16Cars[i];
                    if(c.uid!=(bus30Uid&65535)||(c.flags&2)==0)continue;
                    at=Move10Map(c.at);
                    var dir=Move10Map(c.turn*Vector3.forward);
                    if(dir.sqrMagnitude>.05f)forward=dir.normalized;
                    break;
                }
            }
        }
        void Bus30Leave(bool normal,bool emergency=false){
            var bus=bus30Seat;
            if(normal){
                Bus126ExitPose(bus,out var at,out var forward);
                var curb=Right22(forward);
                var origin=at+forward*1.3f;
                bool found=false;
                for(int i=0;i<(emergency?72:36);i++){
                    var p=origin+curb*(i<36?1:-1)*(2.05f+(i%36/3)*.4f)+forward*(i%3-1)*1.18f;
                    if(town.Blocked(p,.32f)||BridgeBarrier(p,.32f)||InParkedCar(p)||ParkedAt(p,.4f)||
                       town.KerbsideBarrier(p,.32f)||town.InBuilding(p)||FolkOnRoad(p))continue;
                    bool blocked=false;
                    foreach(var c in traffic)if(c!=bus&&Overlap(p,forward,.7f,.7f,c.lane,c.Facing,BodyLength(c),BodyWidth(c))){blocked=true;break;}
                    if(blocked)continue;
                    player=lastPose=p;found=true;break;
                }
                if(!found&&!emergency){bus30Requested=false;Tell("Curb blocked. Try the next stop");return;}
                if(!found)player=lastPose=origin+curb*2.3f;
                floor=bus.deck;heading=bodyAngle=Heading(curb);pitch=gaze=0;
            }
            if(normal&&!emergency)Idle133BoardView();else blend14=1;
            bus30ExitFrame=Time.frameCount;
            bus30Seat=null;aboard14=bus30Requested=false;bus30Hold=0;
            voice14?.Hum(0,0);footDistance=3.12f;ResetSlide();CutHistory();
        }

        // Jump to the approach, never straight into an occupied bay. Multiplayer
        // keeps the host's clock and the same physical bus for every passenger.
        IEnumerator Bus30Skip(){
            int n=bus30Destination;
            skipping14=true;fadeWant14=1;
            try{
                while(fade14<1&&bus30Seat!=null){fade14=Mathf.MoveTowards(fade14,1,Valley.Dt/.4f);yield return null;}
                var c=bus30Seat;
                if(c==null||c.uid!=bus30Uid||Wreck31Dead(Wreck31Traffic(c))||c.crash8!=0)yield break;
                if(coop16On){
                    stop85=-2;
                    if(!Coop29Ask(Coop29Skip85,0,c.uid&65535,player,0,SkipReply85))yield break;
                    float end=Time.realtimeSinceStartup+3;
                    while(stop85==-2&&coop16On&&bus30Seat==c&&Time.realtimeSinceStartup<end)yield return null;
                    if(!coop16On||bus30Seat!=c||stop85<0||c.uid!=bus30Uid||c.crash8!=0||Wreck31Dead(Wreck31Traffic(c)))yield break;
                    var stop=bus30Calls[stop85];
                    Bus30Leave(false);
                    player=lastPose=stop.wait;floor=null;heading=bodyAngle=WorldData.Heading(stop.forward);
                    pitch=gaze=0;
                }else for(int d=48;d<=80;d+=4){
                    if(!Bus30Approach(n,d,out int leg,out int to,out var p))yield break;
                    var way=data.roads[Bus30Ways[leg].road];
                    int a=NodeAt(way.points[to]),b=NodeAt(way.points[to-Bus30Step(leg)]);
                    if(a<0||b<0||roadNodes[a].legs>=3&&(p-roadNodes[a].point).sqrMagnitude<196||
                       roadNodes[b].legs>=3&&(p-roadNodes[b].point).sqrMagnitude<196)continue;
                    bool clear=true;
                    foreach(var other in traffic)if(other!=c&&(other.lane-p).sqrMagnitude<16*16)clear=false;
                    if(!clear||ParkedAt(p,3))continue;
                    float metres=Vector2.Distance(p,player);
                    c.Fresh();c.uid=bus30Uid;c.road=data.roads[Bus30Ways[leg].road];
                    c.step=Bus30Step(leg);c.position=p;c.to=to;c.offset=SideOffset(c.road);
                    c.speed=c.startSpeed=7;Bus30Assign(c,leg,n);PoseCar(c);
                    Bus30Follow();Valley.RequestHour(Valley.Hour+metres/1260,true);
                    break;
                }
                town.Stream(player,true);street=town.Street(player,floor);
                Pose(1);CutHistory();
                float until=Time.realtimeSinceStartup+6;
                while(town.Queued>0&&Time.realtimeSinceStartup<until)yield return null;
            }finally{skipping14=false;fadeWant14=fade14=0;}
        }

        void Bus30Display(){
            bool riding=bus30Seat!=null;
            int n=riding?bus30Destination:bus30Here;
            var stop=bus30Calls[n];
            float seconds=float.PositiveInfinity;
            if(riding)seconds=Vector2.Distance(player,stop.point)/10;
            else foreach(var c in traffic){
                if(c.manners22.job!=Job22.Bus||Vector2.Dot(c.forward,stop.forward)<.5f)continue;
                var delta=stop.point-c.lane;
                if(Vector2.Dot(delta,stop.forward)<0||delta.sqrMagnitude>170*170)continue;
                seconds=Mathf.Min(seconds,Bus30Open(c)?0:delta.magnitude/Mathf.Max(4,c.speed));
            }
            int minutes=float.IsInfinity(seconds)?-1:Mathf.CeilToInt(seconds*.5f);
            int state=riding?bus30Requested?3:2:bus30Door!=null?1:0;
            int key=((minutes+2)*32+n)*8+state+(Pad16.UsingPad?4:0);
            var offset=stop.wait-player;
            int range=riding?0:Mathf.RoundToInt(offset.magnitude/10)*10;
            int compass=range<=10?0:Mathf.RoundToInt(Heading(offset)*4/Mathf.PI)&7;
            if(key==bus30Display&&range==bus30Range&&compass==bus30Compass)return;
            bus30Display=key;bus30Range=range;bus30Compass=compass;
            bus30Title="Copper Loop   •   $1";
            if(range>10)bus30Title="Copper Loop   "+range+" m "+Bus30Directions[compass];
            bus30Eta=stop.name+"   "+(minutes<0?"every 6 min":minutes==0?"now":"~"+minutes+" min");
            string use=Pad16Hints.Either("{Interact}","{Talk}");
            string request=Pad16Hints.Either("{EnterExit}","{Board}");
            string skip=Pad16Hints.Either("{JumpBrake}","{Handbrake}");
            bus30Hint=riding?"Next   "+stop.name+"    "+(bus30Requested?"Stop requested":request+"   Request stop")+
                "     Hold "+skip+(coop16On?"   Get off at next stop":"   Skip ahead"):
                state==1?use+"   Board Copper Loop   $1":"Copper Loop   •   "+bus30Eta;
        }
        bool Bus30Hud(){
            if(QuestOn84||!bus30Ready)return false;
            if(bus30Seat==null&&(!walking||aboard14||Coop16Riding||Bike29Riding||rooms19Room!=null||
                (player-bus30Calls[bus30Here].wait).sqrMagnitude>81))return false;
            Bus30Display();
            if(!up14)Pill14(Pad16.Text(bus30Hint),H-130,true);
            if(fade14>0)I4Black(fade14);
            return bus30Seat!=null;
        }
        void Bus30Card(){
            if(!bus30Ready)return;
            Bus30Display();
            Block14(14,140,SheetWide14-28,54,14,new Color(.04f,.14f,.15f,.91f));
            Word14(bus30Title,26,146,186,20,13,White14,true);
            Word14(bus30Eta,26,166,186,18,11.5f,White14);
        }
    }
}
