using System.Collections.Generic;
using UnityEngine;
using A13=Amherst.Activities;

namespace Amherst
{
    internal enum Kind31 { Mission, Setup, Job, Race, Rally, Event, Game, Shop, Goal, Transit }

    // One snapshot per frame. Only the offer engine knows whether a story is available.
    // Never enumerate future steps, search contents, weapon spawns or the heist lot.
    internal struct Mark31
    {
        internal Kind31 kind;
        internal Vector2 at;
        internal string name,description,reward,giver,id,category;
        internal float range,d2,radius,best74;
        internal int stars74;
        internal int count;
        internal bool tracked74;
        internal bool grouped,faint,objective,yard;
        internal float Alpha=>faint?.36f:1;
        internal string Category=>category??Names[(int)kind];
        internal bool open,done,active,person;
        internal bool Story=>id!=null;
        internal bool Rim=>tracked74||Story||!faint&&(active||kind==Kind31.Event);
        internal Color Color=>Palette[(int)kind];
        internal static readonly Color[] Palette={
            new Color(1,.745f,.234f),new Color(1,.57f,.32f),new Color(.48f,.84f,1),
            new Color(.37f,.72f,1),Rally21Event.Orange,new Color(.34f,.906f,.814f),
            new Color(.76f,.72f,1),new Color(1,.956f,.838f),new Color(.34f,.906f,.814f),new Color(.6f,.85f,.95f)
        };
        internal static readonly string[] Names={"Mission","Set-up","Job","Race","Rally","Event","Game","Shop","Goal","Bus"};
    }

    public sealed partial class Homecoming
    {
        internal readonly List<Mark31> marks31=new List<Mark31>(128);
        readonly List<Vector2> events31=new List<Vector2>(4);
        readonly HashSet<string> seen31=new HashSet<string>();
        readonly Dictionary<int,string> cash31=new Dictionary<int,string>();
        const string Seen31="amherst.markers31.seen", Mode31="amherst.markers31.mode";
        static readonly string[] modes31={"Full","Reduced","Off"};
        static readonly string[] directions31={"north","northeast","east","southeast","south","southwest","west","northwest"};
        internal static readonly string[] shops31={"Meals and snacks","Clothes and hair","Repair or tune a car","Property and rest","Cash machine"};
        int frame31=-1,mode31,nearest31=-1,eventKind31=-1;
        bool loaded31,eventHeard31;
        float pulse31,nextNotice31;
        bool seedSeen31;
        int newest31=-1,chosen31=-1,eventRim31=-1;
        readonly HashSet<string> unlocked31=new HashSet<string>();
        string latest31;
        Vector2 eventHome31;
        internal string Pay31(int amount){
            if(amount<=0)return "No cash";
            if(!cash31.TryGetValue(amount,out string s))cash31[amount]=s="$"+amount;
            return s;
        }
        internal void Add31(Kind31 kind,Vector2 at,string name,string description,string reward,float range,
            bool open=true,bool done=false,bool active=false,string id=null,string giver=null,bool person=false,
            string category=null,float radius=0,bool faint=false,float best74=0,int stars74=-1){
            bool objective=kind==Kind31.Goal||active&&!faint&&id==null;
            // Pin() snaps a destination to the street. Preserve the selected door or giver
            // as the visual end of the route rather than adding another dot on the street.
            if(open&&target==PinId&&pin!=null&&pin==pad30Placed&&pin.name==name&&(pad30PinAim-at).sqrMagnitude<100)active=true;
            marks31.Add(new Mark31{kind=kind,at=at,name=name,description=description,reward=reward,range=range,
                best74=best74,stars74=stars74,open=open,done=done,active=active,id=id,category=category,radius=radius,faint=faint,objective=objective,count=1,giver=giver,person=person,d2=(at-player).sqrMagnitude});
        }
        static string Story31(A13.Activity a)=>a.Kind=="race"?"Race":a.Kind=="job"?"Job":
            a.Kind=="favour"?"Favour":a.Plan>=0||a.Kind=="setup"?"Set-up":"Mission";
        internal string MaxPay31(int amount){
            if(amount<=0)return "No cash";
            if(!cash31.TryGetValue(-amount,out string s))cash31[-amount]=s="Up to $"+amount;
            return s;
        }
        string Reward31(A13.Activity a){
            int pay=a.Cash+(missions13.Times[a.Index]==0?a.FirstPay:0);
            return a.Tip>0?MaxPay31(pay+a.Tip):Pay31(pay);
        }
        void Stories31(){
            if(missions13==null||missions13Starts==null||!On(Valley.Sys.Missions))return;
            var e=missions13;
            if(e.State==A13.State.Idle&&CandidoHere&&CandidoMapVisible&&candidoBeat==CandidoBeat.Waiting)
                Add31(Kind31.Mission,CandidoSpot,"A man yelling at the CVS","Talk on foot between 7 AM and 8 PM.","Story",150,id:"cvs",person:true);
            if(candidoMan!=null&&candidoBeat!=CandidoBeat.Waiting&&CandidoOn){
                if(candidoBeat==CandidoBeat.Carts){
                    foreach(var c in candidoCarts)if(c!=null)Add31(Kind31.Goal,c.at,"Shopping cart","Move it away from the car.","Story",90,active:true);
                }else if(candidoBeat==CandidoBeat.Bag&&candidoBag!=null)
                    Add31(Kind31.Goal,candidoBag.at,"Garment bag","Catch the bag.","Story",90,active:true);
                else if(candidoBeat==CandidoBeat.Return)
                    Add31(Kind31.Goal,candidoMan.at,"Candido","Return the bag.","Story",90,active:true,person:true);
                else if(candidoRide!=null&&candidoBeat!=CandidoBeat.Burning)
                    Add31(Kind31.Goal,candidoRide.at,"The Vintage","Help Candido with his car.","Story",150,active:true);
            }
            for(int i=0;i<missions13Starts.Length;i++){
                var a=missions13Book.Activities[i];
                bool open=missions13HasStart[i]&&Missions13Waiting(i)&&(!coop16Client||coop16MissionHeard);
                // A closed row has no coordinates or text to leak to search, pad or journal.
                if(!open){Add31(Kind31.Mission,default,null,null,null,150,false,e.Times[i]>0,id:a.Id);continue;}
                var actor=missions13Givers?[i];
                Add31(Kind31.Mission,actor!=null?actor.at:missions13Starts[i],a.Texts[a.Title],a.Texts[a.Blurb],
                    Reward31(a),150,true,e.Times[i]>0,
                    i==Guide46,a.Id,a.Giver>=0?missions13Book.People[a.Giver].Name:null,true,Story31(a));
            }
            if(e.State!=A13.State.Running||e.Now==null)return;
            for(int i=0;i<e.MarkerCount;i++){
                var m=e.Markers[i];
                var at=new Vector2(m.X,m.Y);
                bool repeat=false;
                for(int j=0;j<i;j++)if((at-new Vector2(e.Markers[j].X,e.Markers[j].Y)).sqrMagnitude<.25f){repeat=true;break;}
                if(!repeat)Add31(Kind31.Goal,at,e.Now.Texts[e.Now.Title],m.Kind==A13.Mark.Next?"Next gate. Pass the solid marker first.":Hint132Goal(),Reward31(e.Now),150,
                    active:true,person:m.Kind==A13.Mark.Person,radius:m.Radius,
                    faint:m.Kind==A13.Mark.Next||m.Kind==A13.Mark.Search);
            }
        }
        internal void Collect31(){
            if(frame31==Time.frameCount)return;
            frame31=Time.frameCount;
            if(!loaded31&&U4Save!=null){
                loaded31=true;
                int.TryParse(U4Save.Get("gore80"),out gore80);
                gore80=Mathf.Clamp(gore80,0,2);
                int.TryParse(U4Save.Get(Mode31),out mode31);
                mode31=Mathf.Clamp(mode31,0,2);
                var known=U4Save.Get(Seen31);
                seedSeen31=known==null&&stage46==Start46.Legacy&&U4Save.Get(SaveKey)!=null;
                if(!string.IsNullOrEmpty(known))foreach(string id in known.Split('|'))seen31.Add(id);
            }
            marks31.Clear();
            newest31=chosen31=nearest31=eventRim31=-1;
            if(!valleyOn||data==null||coop16ServerOn)return;
            RestoreQuest74();
            if(!QuestOn84){
                Stories31();
                Side15Host.Markers31(this);
            }
            Events16Host.Events16Marks(events31);
            var ev=Events16Host.Live;
            if(events31.Count==0){if(ev==null||!ev.Events16Active)eventKind31=-1;}
            else if(ev!=null){
                if(eventKind31!=ev.Kind31Index||(eventHome31-ev.Events16HomeNow).sqrMagnitude>1){
                    eventKind31=ev.Kind31Index;eventHome31=ev.Events16HomeNow;eventHeard31=false;pulse31=0;
                }
                for(int i=0;i<events31.Count;i++)
                    Add31(Kind31.Event,events31[i],ev.Name31,i==0?ev.Description31:"Secondary location. Follow the current task first.","Varies",125,active:ev.Joined31);
            }
            if(QuestOn84){
                if(marks31.Count>0)eventRim31=0;
                MatchQuest74();
                return;
            }
            if(ev?.SlipTown84==true)Add31(Kind31.Job,Store30.Approach,"Special order",
                "Hand over the slip at the gun counter, 9 AM to 9 PM.","Special order rifle",160);
            bool racing=RaceBusy23;
            for(int i=0,n=Icons21;i<n;i++){
                bool finish=n==1&&event21.Stage>=0;
                int stage=finish?event21.Stage:i;
                Add31(finish?Kind31.Goal:Kind31.Rally,Icon21(i),event21.IconName(i),
                    finish?"Cross the finish line.":Busy21()??"Stop a car at the arch to choose a rally car.",MaxPay31(Rally21Event.Worth(stage,3,1,event21.Records[stage].paid)),125,
                    finish||!racing,!finish&&event21.Records[i].best>0,finish,best74:event21.Records[stage].best,stars74:event21.Records[stage].stars);
            }
            if(Live23Mark&&!racing){
                Add31(Kind31.Rally,Organizer30At,"Marge",Busy21()??"Talk to the organizer for a race, lap or stage.","Race purse",150,person:true);
                Add31(Kind31.Race,Circuit23.Arch,live23.MapTitle30(),Busy21()??"Stop behind the grid before the start, or see Marge anytime.",MaxPay31(Race23.Pay(1,true)),135,done:live23.Record>0,best74:live23.Record);
            }
            var hoops=Hoops21Host.hoops21Live;
            if(hoops!=null&&!hoops.hoops21Fault&&hoops.hoops21Places!=null)
                foreach(var p in hoops.hoops21Places)if(p!=null)
                    Add31(Kind31.Game,p.state==1?p.home:p.anchor,p.name,"Walk up to the ball. Take it near a hoop for games.","Score",80,p.state>=0);
            ReadSkips();
            Add31(Kind31.Game,new Vector2(-179,-2922),"South Beach","Stand on the sand and line up a stone.","Record",80,done:RecordAt(skipRecords,0)>=5);
            Add31(Kind31.Game,new Vector2(-370,-3014),"North Beach","Stand on the sand and line up a stone.","Record",80,done:RecordAt(skipRecords,1)>=5);
            Rooms19Host.Live?.Markers31(this);
            Shops15Host.Markers31(this);
            foreach(var shop in dealers124)
                Add31(Kind31.Shop,shop.Pin,shop.name,shop.Sport?"398 Northampton Rd   /   9 AM to 6 PM":"Car sales   /   9 AM to 6 PM",DealerOpen78?"Open":"Closed",110);
            JoinedPlaces31();
            MatchQuest74();
            // Preserve every choice in the Journal, but draw one numbered symbol per giver location.
            bool seed=seedSeen31&&missions13!=null&&missions13.State==A13.State.Idle&&missions13Starts!=null;
            // Open is filled by the next activity tick, which may be later than the first map draw.
            if(seed)for(int i=0;i<missions13Starts.Length;i++)
                if(missions13HasStart[i]&&missions13.CanStart(i))seen31.Add(missions13Book.Activities[i].Id);
            for(int i=0;i<marks31.Count;i++){
                var m=marks31[i];
                if(!m.open||m.yard)continue;
                if(m.kind==Kind31.Event&&(eventRim31<0||m.d2<marks31[eventRim31].d2))eventRim31=i;
                if(!m.Story)continue;
                if(seed)seen31.Add(m.id);
                if(unlocked31.Add(m.id)&&!m.done)latest31=m.id;
                int leader=i;
                for(int j=0;j<i;j++){
                    var a=marks31[j];
                    if(!a.open||!a.Story||a.grouped||(a.at-m.at).sqrMagnitude>=4)continue;
                    a.count++;a.active|=m.active;a.tracked74|=m.tracked74;marks31[j]=a;
                    m.grouped=true;marks31[i]=m;leader=j;break;
                }
                if(m.tracked74||m.active&&chosen31<0)chosen31=leader;
                if(latest31==m.id)newest31=leader;
                if(nearest31<0||marks31[leader].d2<marks31[nearest31].d2)nearest31=leader;
            }
            if(seed){seedSeen31=false;U4Save.Set(Seen31,string.Join("|",seen31));}
        }

        void JoinedPlaces31(){
            if(bus30Ready)foreach(var stop in bus30Calls)
                Add31(Kind31.Transit,stop.wait,stop.name,"Board the Copper Loop.","$1 fare",60);
            // Yards have their own map and radar dots. Include discovered destinations in the Journal.
            for(int y=0;y<2;y++)if(Factions28Known(y)&&Factions28Marker(y,out var at,out var name,out var state)){
                Add31(Kind31.Event,at,name,state,"Yard",0);
                var yard=marks31[^1];yard.yard=true;marks31[^1]=yard;
            }
            if(shelter28View!=null)
                Add31(Kind31.Job,shelter28Site.centre,"Gazebo in the woods",Shelter28Built?"Repaired, allegedly.":"Find the axe in the stump. Bring logs to the sawhorse.","$60",110,!shelter28State.paid,shelter28State.paid);
        }

        internal bool Visible31(in Mark31 m)=>m.open&&!m.yard&&!m.grouped&&(m.objective||mode31==0||mode31==1&&(m.Rim||m.d2<40*40));
        internal bool Pin31(Vector2 at){
            bool route=target==PinId&&pin!=null&&pin==pad30Placed&&at==pin.position;
            foreach(var m in marks31)if((Visible31(m)||m.yard||m.grouped&&mode31!=2)&&((m.at-at).sqrMagnitude<4||
                route&&m.name==pin.name&&(pad30PinAim-m.at).sqrMagnitude<100))return true;
            return false;
        }
        void Notices31(){
            if(page!=0||cleanFrame||openingOn||Intro30Covers||up14||Hud.Fade<.9f||window16||HoldNotices36)return;
            bool calm=Calm31;
            int announce=-1,tip=-1;
            float best=float.MaxValue,near=float.MaxValue;
            for(int i=0;i<marks31.Count;i++){
                var m=marks31[i];
                if(!m.open||m.yard)continue;
                if(m.kind==Kind31.Event&&!eventHeard31&&m.d2<110*110){
                    eventHeard31=true;pulse31=Time.unscaledTime+4;
                }
                if(calm&&Stage46!=Start46.Scene&&mode31==0&&!SceneLive46&&m.Story&&!m.done&&!seen31.Contains(m.id)&&m.d2<best){
                    announce=i;best=Stage46==Start46.Dob&&m.id=="slice"?-1:m.d2;
                }
                if((visible46&(1<<(int)m.kind))!=0&&(calm||m.objective&&!m.faint)&&
                    (!SceneLive46||m.kind==Kind31.Event)&&(m.objective||m.active||m.d2<120*120)&&m.d2<near&&!seen31.Contains(Mark31.Names[(int)m.kind])){
                    tip=i;near=m.d2;
                }
            }
            if(toastUntil>Time.unscaledTime||missions13Offer>=0||missions13SaidLeft>0||missions13DoneUp||Events16First)return;
            // A new town is full of new symbols: one at a time, with a pause to look around.
            if(tip>=0&&!marks31[tip].objective&&Time.unscaledTime<nextTip46)tip=-1;
            if(tip>=0)announce=-1;
            int row=announce>=0?announce:tip;
            if(row<0)return;
            var mark=marks31[row];
            int k=(int)mark.kind;
            string kind=Mark31.Names[k];
            if(announce>=0){
                if(Time.unscaledTime<nextNotice31)return;
                nextNotice31=Time.unscaledTime+60;
                int dir=Mathf.RoundToInt(WorldData.Heading(mark.at-player)*4/Mathf.PI)&7;
#if AMHERST_TESTS
                newCount46++;
#endif
                Tell("New: "+mark.Category+"  /  "+mark.name+"  /  "+directions31[dir],4);
                notice46=true;
                seen31.Add(mark.id);
            }else{
                Tell(kind+"  /  "+Tip46(k),4);
#if AMHERST_TESTS
                tips46[k]++;
#endif
                notice46=!mark.objective;nextTip46=Time.unscaledTime+25;
                seen31.Add(kind);
            }
            U4Save.Set(Seen31,string.Join("|",seen31));
        }
    }

    public sealed partial class Side15Host
    {
        internal static void Quit74(){
            var s=side15Live;
            if(s==null)return;
            if(s.side15JobOn)s.Side15JobsClear("gave up");
            else if(s.side15RaceOn)s.Side15RaceClear(true);
        }
        internal static Mark31 Active74(out int done,out int total,out string time){
            var s=side15Live;
            done=0;total=1;time=null;
            if(s==null)return default;
            if(s.side15JobOn){
                done=s.side15JobCarry?1:0;total=2;time=s.side15JobSub;
                return new Mark31{open=true,at=s.side15JobMark,kind=Kind31.Job,giver=s.side15JobWho,
                    name=s.side15JobFood?"Supper delivery":"Taxi fare",description=s.side15JobLine,reward=s.side15JobFood?"$18 + tip":"$22 + tip"};
            }
            if(s.side15RaceOn&&s.side15Race>=0&&Radar15RaceGate(out var gate)){
                done=Mathf.Max(0,s.side15RaceGate-1);total=s.side15GateCount-1;
                return new Mark31{open=true,at=gate,kind=Kind31.Goal,name=Side15RaceName[s.side15Race],
                    description="Pass through the next gate.",reward=s.side15Game.MaxPay31(Side15RacePrize[s.side15Race])};
            }
            return default;
        }
        internal static void Markers31(Homecoming g){
            var s=side15Live;
            if(s==null||!s.side15Ready||!s.side15On||s.side15Fault)return;
            // Never reveal the next hiding place.
            if(s.side15FindsReady)for(int i=0;i<Side15FindCount;i++)if(s.side15FindBit[i]!=0){
                int set=s.side15FindSet[i];
                g.Add31(Kind31.Game,s.side15FindAt[i],Side15SetName[set],"Found here.","Set bonus",65,done:true,category:"Find");
            }
            if(!s.side15JobOn&&!s.side15RaceOn&&g.Side15Walking&&Rally21.Running<0)
                g.Add31(Kind31.Job,g.Radar15OwnCar,"Taxi and supper shifts",Pad16.UsingPad?
                    "Get in and hold Taxi or Supper on the wheel.":"Get in and hold the taxi or supper key.","Fare + tip",80);
            if(s.side15JobOn)g.Add31(Kind31.Job,s.side15JobMark,s.side15JobFood?"Supper delivery":"Taxi fare",
                s.side15JobCarry?"Stop at the destination.":"Stop for the pickup.",s.side15JobFood?"$18 + tip":"$22 + tip",150,active:true);
            if(Radar15RaceGate(out var gate))g.Add31(Kind31.Goal,gate,"Race gate","Pass through the next gate.","Race purse",150,active:true);
            if(!s.side15RaceBuilt)return;
            for(int i=0;i<Side15RaceCount;i++)
                g.Add31(Kind31.Race,s.side15RaceStart[i],Side15RaceName[i],s.side15RaceNight[i]?"Night race. Stop a car at the grid.":"Stop a car at the grid to race.",
                    g.MaxPay31(Mathf.Max(Side15RacePrize[i]-s.side15RacePaid[i],Side15RacePrize[i]/4)),125,Rally21.Running<0&&!s.side15RaceOn&&!s.side15JobOn&&s.side15RacePath[i].Count>1,s.side15RaceWon[i]!=0,best74:s.side15Best[i]);
        }
    }

    sealed partial class Rooms19Host
    {
        internal bool Replaced31(int i)=>!failed&&book!=null&&RoomOver(i)>=0;
        internal void Markers31(Homecoming game){
            if(failed||book==null)return;
            for(int i=0;i<Count;i++){
                var room=Room(i);
                if(room.kind=="library")continue;
                var entries=Doors(i);
                if(entries.Length==0)continue;
                if(room.name==Store30.Room)
                    game.Add31(Kind31.Shop,entries[0],room.title,"Gun counter in back   /   9 AM to 9 PM",room.Open(Valley.Hour)?"Open":"Closed",70);
                else game.Add31(Kind31.Shop,entries[0],room.title,room.kind,"Service",70,room.Open(Valley.Hour));
            }
        }
    }

    public sealed partial class Shops15Host
    {
        internal static void Markers31(Homecoming g){
            var s=shops15Live;
            if(s==null||!s.shops15Ready||!s.shops15On)return;
            for(int i=0;i<Shops15Places.All.Length;i++){
                var p=Shops15Places.All[i];
                bool owned=p.kind==Shops15Places.Home&&(s.shops15Owned&(1<<i))!=0;
                g.Add31(Kind31.Shop,p.door,p.name,Homecoming.shops31[p.kind],owned?"Owned":p.price>0?g.Pay31(p.price):"Service",70,
                    Rooms19Host.Live==null||!Rooms19Host.Live.Replaced31(i),owned);
            }
        }
    }

    public sealed partial class Events16Host
    {
        static readonly string[] names31={"Lost bag","Breakdown","Visitor","Loose dog","Lost wallet","Street music","Footrace",
            "Crates","Student","Taxi","Protest","Fender bender","Camera crew","Wild turkey","Tow truck","Lost student",
            "Cousin","Proposal","Street preacher","Mugging"};
        internal int Kind31Index=>events16Kind;
        internal bool Joined31=>events16Joined;
        internal string Name31=>(uint)events16Kind<names31.Length?names31[events16Kind]:Quest84Of(events16Kind)?.Title??"Encounter";
        internal string Description31=>events16Joined&&!string.IsNullOrEmpty(events16GoalLine)?
            events16GoalLine==Events16AnswerPrompt?"Choose a reply.":events16GoalLine:
            Scene124OnFoot?"Approach on foot.":events16Kind switch{
            Events16Stranded or Events16Student or Events16Taxi or Events20LostStudent=>"Bring a car and offer a ride.",
            Events16Dog=>"Follow Biscuit and whistle up close.",
            Events16Bag or Events20Turkey=>"Catch the thief on foot or slow down alongside.",
            Events20Influencer=>"Bring a car for the jump.",
            Events20Prophet=>"Bring $20 to bet or $10 to tip.",
            20 or 21=>"Meet on foot. The leader places the bet.",
            28=>"Bring $10 to play.",
            30 or 31 or 34=>"The leader needs to stop a car here.",
            35=>"Park your own car by the curb and walk over.",
            36 or 38 or 39=>"Step out and walk up to the marker.",
            37=>"Tail him and photograph him three times.",
            Events16Crates=>"Walk up to each crate before traffic gets there.",
            Events16Sprint=>"Bring $10 and race on foot.",
            _=>"Approach the marker to hear the offer."};
    }
}
