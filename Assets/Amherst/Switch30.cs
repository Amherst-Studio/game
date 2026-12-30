using System;
using UnityEngine;
using UnityEngine.UIElements;
using static Amherst.WorldData;

namespace Amherst {
    public sealed partial class Homecoming {
        [Serializable] sealed class Switch30Life {
            public Vector2 map,car;
            public float yaw,bearing;
            public int layer,deck,paint,scene=-1,last=-1;
            public bool onFoot,first;
            public int selection78;
            [NonSerialized] public float away;
        }
        Switch30Life[] Switch30Lives;
        int Switch30Previous;
        // Use the library's actual roster, including private outfit replacements.
        string Switch30Name(int id)=>id==3?"Candido":id==0?people20.source.hero.name:
            people20.source.people[People20Body(id*7+1,id==1)].name;

        Switch30Life Switch30Home(int i){
            // Public approaches from Downtown.cs. Resolve the last few metres against
            // the streamed walk and building data, never synchronously open a tile.
            Front site=i switch {0=>fronts[0],1=>waterside[0],2=>libraries[1],_=>fronts[7]};
            var inward=(site.door-site.lane).normalized;
            var curb=site.lane+inward*3;
            return new Switch30Life{car=curb,bearing=Heading(site.direction),map=curb+inward*5,
                yaw=Heading(-inward),layer=-1,deck=-1,paint=(i+1)%finishes.Length,
                onFoot=true,first=true};
        }
        bool Switch30Valid(Switch30Life s)=>s!=null&&float.IsFinite(s.map.sqrMagnitude+s.car.sqrMagnitude+s.bearing+s.yaw)
            &&(uint)s.paint<finishes.Length;
        System.Collections.IEnumerator Switch30PlaceSave(Progress save){
            var current=save.lives!=null&&traveler<save.lives.Length?save.lives[traveler]:null;
            // Place streams the initial cell before StartHooks. Load the walker's cell,
            // even when the garage car is parked on the other side of town.
            bool foot=Switch30Valid(current)&&current.onFoot;
            yield return PreparePlace31(foot?current.map:new Vector2(save.x,save.z),"save");
            if(foot){
                Place(current.map,current.yaw,current.layer);
                Switch30RestoreFoot(current);
            }else Place(new Vector2(save.x,save.z),save.heading,save.layer);
            RestorePin31(save);
        }
        void Switch30RestoreFoot(Switch30Life s){
            parked=s.car;parkedHeading=s.bearing;
            parkFloor=s.deck>0?data.spans.At(parked):null;
            Switch30Stand(s);
            RestoreParked(s.deck);
            Pose(1);
        }
        void Switch30Load(Progress save){
            Switch30Lives=new Switch30Life[travelers.Length];
            for(int i=0;i<Switch30Lives.Length;i++){
                var s=save?.lives!=null&&i<save.lives.Length?save.lives[i]:null;
                if(!Switch30Valid(s)){
                    s=Switch30Home(i);
                    if(i==traveler)Switch30Remember(s);
                }
                Switch30Lives[i]=s;
            }
            Switch30Previous=save!=null&&save.previous>=0&&save.previous<CandidoRoster&&save.previous!=traveler
                ?save.previous:(traveler+1)%CandidoRoster;
            var current=Switch30Lives[traveler];
            if(current.onFoot&&!Events16MissionBusy&&!street13Other&&(!walking||player!=current.map))Switch30RestoreFoot(current);
        }
        void Switch30Stand(Switch30Life s){
            walking=true;inspecting=cruise=hood=onFootView=move10Live=false;
            lastPose=player=s.map;bodyAngle=heading=yaw=s.yaw;
            floor=s.layer>0?data.spans.At(player):null;
            BoltwoodPlace(player,s.layer);
            speed=steering=gaze=pitch=pace=runWeight=0;
            street=town.Street(player,floor);
        }
        void Switch30Remember(Switch30Life s){
            s.first=false;s.selection78=SavedModel78+1;s.paint=Paint124(SavedModel78);
            s.car=street13Other?street13OwnMap:walking?parked:player;
            s.bearing=street13Other?street13OwnHeading:walking?parkedHeading:heading;
            s.deck=BoltwoodCarBelow?CarInterior:(street13Other?street13OwnDeck:walking?parkFloor:floor)==null?-1:1;
            s.onFoot=walking&&!aboard14&&!Coop16Riding&&!Lake27Mounted&&rooms19Room==null&&!Swim21Swimming&&!Move10Busy&&!Move10Limp;
            s.map=s.onFoot?player:s.car;s.yaw=s.onFoot?heading:s.bearing;
            s.layer=s.onFoot?(BoltwoodBelow?InteriorLayer(boltwoodPose.Surface):floor==null?-1:1):s.deck;
        }
        void Switch30Save(Progress save){
            if(Switch30Lives==null)return;
            Switch30Remember(Switch30Lives[traveler]);
            save.lives=Switch30Lives;save.previous=Switch30Previous;
        }

        enum Switch30Block { Free, Mission, Race, Wanted, Chased, Fight, Holdup, Falling, Swimming, Limp,
            Passenger, Room, Car, Motorcycle, Bicycle, Boat, Carry, Menu, Boarding, Locked, Hurt, Current }
        static readonly string[] Switch30Reasons={null,"Mission in progress","Race in progress","Wanted","In pursuit",
            "In a fight","Hold-up","In the air","Swimming","Recovering","Riding with someone","Inside a room",
            "Stop the car","Stop the motorcycle","Stop the bicycle","Stop the boat","Hands full","Close the menu",
            "Getting in or out","Locked","Recovering","Playing now"};
        // Capture only the facts. The strip and the release check use the same priority.
        struct Switch30Conditions {
            internal bool menu,passenger,room,limp,swimming,falling,boarding,race,wanted,chased,holdup,fight,carry,mission,allowed;
            internal float motorcycle,bicycle,boat,car;
            internal Switch30Block Reason(){
                if(menu)return Switch30Block.Menu;
                if(passenger)return Switch30Block.Passenger;
                if(room)return Switch30Block.Room;
                if(limp)return Switch30Block.Limp;
                if(swimming)return Switch30Block.Swimming;
                if(falling)return Switch30Block.Falling;
                if(boarding)return Switch30Block.Boarding;
                if(race)return Switch30Block.Race;
                if(wanted)return Switch30Block.Wanted;
                if(chased)return Switch30Block.Chased;
                if(holdup)return Switch30Block.Holdup;
                if(fight)return Switch30Block.Fight;
                if(carry)return Switch30Block.Carry;
                if(mission&&!allowed)return Switch30Block.Mission;
                if(Mathf.Abs(motorcycle)>.2f)return Switch30Block.Motorcycle;
                if(Mathf.Abs(bicycle)>.2f)return Switch30Block.Bicycle;
                if(Mathf.Abs(boat)>.2f)return Switch30Block.Boat;
                if(Mathf.Abs(car)>.2f)return Switch30Block.Car;
                return Switch30Block.Free;
            }
        }
        double switch30SafeUntil;
        bool Switch30Danger(out bool pursued,out bool fighting){
            var events=Events16Host.Live;
            pursued=rage27Guest==null&&(rage27Stage==Rage27Stage.Chase||rage27Stage==Rage27Stage.Door);
            fighting=(guns27Shooter.state>=1&&guns27Shooter.state<=3)||rage27Guest==null&&rage27Stage==Rage27Stage.Fight||street13Swing>=0||street13SinceSwing<1||events!=null&&events.Switch30Fight;
            foreach(var person in street13People)if(person.mode==3)fighting=true;
            fighting|=fight30Stomp>=0||!Factions28FightOff&&(Factions28FightHot(0,Factions28Me)||Factions28FightHot(1,Factions28Me));
            return fighting||pursued||StreetStars>0||street13Searching||chase14||street13Calm<1||events!=null&&events.Switch30Holdup;
        }
        void Switch30BeginSafety(){
            // One real-time budget for the cards, flight and arrival, including quick swaps.
            switch30SafeUntil=Switch30Danger(out _,out _)?0:Coop16Now+10;
        }
        bool Switch30Protected{
            get{
                if(active72&&!coop29Away)return true;
                if(!(Switch30Open||Switch30Locked)||Coop16Now>=switch30SafeUntil)return false;
                if(!Switch30Danger(out _,out _))return true;
                switch30SafeUntil=0;
                return false;
            }
        }
        Switch30Block Switch30Busy(){
            var events=Events16Host.Live;
            Switch30Danger(out bool pursued,out bool fighting);
            return new Switch30Conditions{
                menu=loaned78||window16||page!=0||typing||Pad16.OverMenu||cleanFrame,
                passenger=aboard14||Coop16Riding,room=rooms19Room!=null||BoltwoodBelow,
                limp=Move10Limp||street13Outcome!=0,swimming=Swim21Swimming,
                falling=Move10Busy&&!Lake27Mounted,boarding=Board18Busy,
                race=RaceBusy23||Side15Host.Score17Racing||Coop16RaceJoining||missions13?.Now?.Kind=="race",
                wanted=StreetStars>0,chased=chase14||pursued||street13Searching,
                holdup=events!=null&&events.Switch30Holdup,fight=fighting,
                carry=Guns27HandsFull||Side15Host.Switch30Carrying||missions13!=null&&missions13.Cargo>=0,
                mission=QuestOn84||Events16MissionBusy||Side15Host.Events16SideBusy,
                allowed=!QuestOn84&&missions13?.Now?.Switch30Allowed==true&&!Side15Host.Events16SideBusy,
                motorcycle=TriumphRiding?TriumphSpeed:0,bicycle=Bike29Riding?Bike29Core.Speed:0,
                boat=lake27Riding?Lake27Speed:0,car=walking||Lake27Mounted?0:cruise?1:speed
            }.Reason();
        }
        Switch30Block Switch30Gate(int id,Switch30Block busy){
            if(id>=CandidoRoster)return Switch30Block.Locked;
            if(id==traveler)return Switch30Block.Current;
            return Switch30Lives[id].away>Valley.Time?Switch30Block.Hurt:busy;
        }
        const float Switch30Hold=.28f;
        float Switch30Down;
        int Switch30Pick,Switch30Axis,Switch30Opened;
        bool Switch30Pressed,Switch30Wheel,Switch30Phone;
        int Switch30Consumed=-1;
        readonly I3Menu Switch30Menu=new I3Menu();
        readonly Button[] Switch30Cards=new Button[4];
        readonly Label[] Switch30Labels=new Label[4];
        readonly Switch30Block[] Switch30Status=new Switch30Block[4];
        internal bool Switch30Transition=>Switch30Flying||Switch30Locked;
        internal bool Switch30Strip=>Switch30Open;
        // Calls wait from the start of a flight, or a load, until the character's own little scene is over.
        bool Switch30Scene=>Switch30Flying||Switch30Pending||Switch30ResumeLeft>0;
        bool Switch30Open=>Switch30Menu.Root!=null;
        bool Switch30Locked=>active72||Switch30Flying&&!Switch30Near||Switch30ResumeLeft>0;
        bool Switch30Mask=>Switch30Locked||Switch30Open||Switch30Consumed==Time.frameCount;
        // The phone probe drives a real input action through a virtual pad.
        bool Switch30Tap(Cmd cmd)=>testing
            ?castTaps.Contains(Actions.Legacy(cmd))||Switch30Phone&&Pad16.Testing&&(cmd==Cmd.Return||cmd==Cmd.Accept)&&Actions.Tap(cmd)
            :Actions.Tap(cmd);
        bool Switch30Held(Cmd cmd)=>testing?castHeld.Contains(Actions.Legacy(cmd)):Actions.Held(cmd);
        void Switch30Show(bool phone){
            Switch30Phone=phone;Switch30Opened=Time.frameCount;Switch30Axis=0;
            Switch30Pick=Switch30Previous;
            Switch30NameStamp=-1;
            string hint=phone?Pad16Hints.Either("{Select}   SWITCH     {Pause}   BACK","{Accept}   SWITCH     {Return}   BACK"):
                Switch30Wheel?"{Move}    /    RELEASE {Wheel} TO SWITCH":
                "{Previous} {Next}    OR    {Answer1} {Answer2} {Answer3} {Answer4}      /      RELEASE {Traveler} TO SWITCH";
            if(!Switch30Menu.Open(transform,"Switch30",hint))return;
            Switch30BeginSafety();
            var root=Switch30Menu.Root;
            root.Q<Label>("local").style.display=Coop16Runs?DisplayStyle.Flex:DisplayStyle.None;
            for(int i=0;i<travelers.Length;i++){
                int id=i;
                var card=Switch30Cards[i]=root.Q<Button>("slot"+i);
                card.Q<Label>("range").text=i>=CandidoRoster?"":i==traveler?"Here":DistanceText((Switch30Lives[i].map-player).magnitude);
                Switch30Labels[i]=card.Q<Label>("scene");
                Switch30Status[i]=(Switch30Block)255;
                card.clicked+=()=>{if(Switch30Open)Switch30Finish(id);};
            }
            if(travelers.Length<4)root.Q<Button>("slot3").style.display=DisplayStyle.None;
            Switch30Refresh();
        }
        int Switch30NameStamp;
        void Switch30Refresh(){
            Switch30Menu.Sync();
            if(Switch30NameStamp!=Pad16Hints.Stamp){
                Switch30NameStamp=Pad16Hints.Stamp;
                for(int i=0;i<travelers.Length;i++){
                    string key=Pad16.UsingPad?"":Actions.Label(Cmd.Answer1+i)+"    ";
                    Switch30Cards[i].Q<Label>("name").text=key+Switch30Name(i);
                }
            }
            var busy=Switch30Busy();
            for(int i=0;i<travelers.Length;i++){
                var card=Switch30Cards[i];
                card.EnableInClassList("picked",Switch30Pick==i);
                var gate=Switch30Gate(i,busy);
                if(gate==Switch30Status[i])continue;
                Switch30Status[i]=gate;
                card.EnableInClassList("unavailable",gate!=Switch30Block.Free);
                Switch30Labels[i].text=Switch30Reasons[(int)gate]??Switch30Doing(i);
            }
        }
        internal void Switch30PadLost(){
            if(Switch30Wheel)Switch30Finish(-1);
        }
        void Switch30Finish(int id){
            bool fromStrip=Switch30Open;
            if(Switch30Wheel&&Switch30Open&&Pad16.On)Pad16.Host.Pad16ConsumeWheel();
            if(Switch30Open){Switch30Menu.Close();Switch30Consumed=Time.frameCount;}
            Switch30Wheel=Switch30Phone=Switch30Pressed=false;
            if(id<0||id==traveler)return;
            string reason=Switch30Reasons[(int)Switch30Gate(id,Switch30Busy())];
            if(reason!=null){Tell(reason);return;}
            if(!fromStrip)Switch30BeginSafety();
            Switch30Start(id);
            if(Switch30Near&&Switch30Flying)Switch30Consumed=-1;
        }
        Vector2 Switch30Stick=>Pad16.On?Pad16.Host.Switch30Stick:Actions.Vector(Cmd.Move);
        void Switch30Input(){
            if(!Switch30Phone&&(page!=0||typing||I5aKeyboardOpen||window16||Pad16.OverMenu||up14||Actions.Blocked)){
                if(Switch30Wheel&&!Switch30Open&&Pad16.On)Pad16.Host.Pad16ConsumeWheel();
                if(Switch30Pressed||Switch30Open)Switch30Finish(-1);
                return;
            }
            if(active72||Switch30Flying||Switch30ResumeLeft>0||Switch30Intro||typing)return;
            if(Switch30Wheel&&!Pad16.On){Switch30Finish(-1);return;}
            bool wheel=Pad16.On&&Pad16.Host.Pad16WheelAim()==Cmd.Traveler;
            bool down=Switch30Held(Cmd.Traveler);
            if(!Switch30Pressed&&!Switch30Open){
                if(!wheel&&!Switch30Tap(Cmd.Traveler)&&!Pad16.Tap(Actions.Legacy(Cmd.Traveler)))return;
                Switch30Wheel=wheel;Switch30Pressed=true;Switch30Down=Time.unscaledTime;
            }
            if(Switch30Wheel&&!wheel&&ActionHeld70&&!Switch30Open){Switch30Finish(-1);return;}
            bool release=!Switch30Phone&&!(Switch30Wheel?ActionHeld70:down);
            if(!Switch30Open&&Time.unscaledTime-Switch30Down>=Switch30Hold)Switch30Show(false);
            if(Switch30Open){
                if(Switch30Tap(Cmd.Pause)||Switch30Tap(Cmd.Cancel)||Switch30Tap(Cmd.Return)||Switch30Tap(Cmd.Back)||
                    Pad16.On&&Pad16.Host.PadTap(Cmd.Pause)){
                    bool phone=Switch30Phone&&!Actions.Tap(Cmd.Menu);
                    Switch30Finish(-1);
                    if(phone&&CanHold14){returnFrame74=Time.frameCount;up14=true;Go14(Screen14.Home,true);focus14[0]=7;}
                    return;
                }
                float x=Switch30Stick.x;
                int axis=x>.55f?1:x<-.55f?-1:0;
                int step=Switch30Tap(Cmd.Left)||Switch30Tap(Cmd.Previous)?-1:Switch30Tap(Cmd.Right)||Switch30Tap(Cmd.Next)?1:axis!=Switch30Axis?axis:0;
                Switch30Axis=axis;
                Switch30Pick=(Switch30Pick+step+travelers.Length)%travelers.Length;
                for(int i=0;i<travelers.Length;i++)if(Switch30Tap(Cmd.Answer1+i))Switch30Pick=i;
                Switch30Refresh();
                if(Switch30Phone&&Time.frameCount!=Switch30Opened&&(Switch30Tap(Cmd.Select)||Switch30Tap(Cmd.Accept)||Switch30Tap(Cmd.Jump)))release=true;
            }
            if(release)Switch30Finish(Switch30Open?Switch30Pick:Switch30Previous);
        }
    }

    public sealed partial class Events16Host {
        internal bool Switch30Holdup=>Mugger20IsAsking();
        internal bool Switch30Fight=>events16LiveOn&&events16Kind==Events20Mugger&&mugger20State==Mugger20Fight;
    }
    public sealed partial class Side15Host {
        internal static bool Switch30Carrying=>side15Live!=null&&side15Live.side15JobOn&&side15Live.side15JobCarry;
    }
}
