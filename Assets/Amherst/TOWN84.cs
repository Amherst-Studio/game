using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        static partial void Town84(Quest84[] q){
            q[5]=new SpecialTown84();q[6]=new OrderTown84();q[7]=new MeterTown84();
            q[8]=new ChessTown84();q[9]=new DoubleTown84();
        }
        internal void TownAir84(Homecoming g){
            if(events16LiveOn&&Now84 is Lord124 lord){lord.Scare(g);return;}
            if(!events16LiveOn||events16Kind!=25||(events16Mark-g.Events16Player).sqrMagnitude>900)return;
            if(coop29Mirror>=0)g.Coop29Assist(coop29Mirror,5,255);
            else if(Now84 is SpecialTown84 s)s.Rescue(g);
        }
        void TownHorn84(Homecoming game){
            if(Now84 is SpecialTown84 s&&(game.Events16Player-events16Mark).sqrMagnitude<16)s.Rescue(game);
        }
        abstract class StreetTown84:Quest84
        {
            protected abstract Vector2 Site{get;}
            protected int Phase{get=>host.events16Phase;set=>host.events16Phase=value;}
            protected ref Events16Folk Person(int i)=>ref host.events16Folk[i];
            protected float clock,limit;
            protected Prize result;
            protected Vector2 start,way;
            protected string who;
            string spoken;
            static readonly string[] seconds=Seconds();
            static string[] Seconds(){
                var s=new string[121];for(int i=0;i<s.Length;i++)s[i]=i+"s";return s;
            }
            internal override bool HasAlt=>false;
            internal override int Weight(Homecoming g,int band,float hour,int weather,int rep)=>
                hour>=8&&hour<19&&(g.Events16Player-Site).sqrMagnitude<230*230?14:0;
            internal override bool Place(Homecoming g,out Vector2 at,out float face){
                at=Site;face=kind==28?Mathf.PI:Mathf.PI*.5f;
                if(kind!=28&&g.SidewalkNear(at,out var walk)){
                    at=walk;
                    if(g.RoadNear(at,out var road)){
                        var axis=WorldData.Direction(road.heading);
                        face=WorldData.Heading(axis.x<0?-axis:axis);
                    }
                }
                return true;
            }
            internal override int Body(Homecoming g,int folk,byte role)=>g.Events16Body(kind*19+folk*31,kind==27&&folk==1);
            internal override void Begin(Homecoming g,Vector2 at,float face){
                start=at;way=WorldData.Direction(face);clock=limit=0;result=Prize.None;spoken=null;
                Add(at,face);Setup(g,face);
            }
            protected virtual void Setup(Homecoming g,float face){}
            protected void Add(Vector2 at,float face)=>host.Events16FolkAdd(0,at,face,new Color(.35f,.39f,.48f));
            protected void Goal(string text,Vector2 at){
                host.events16Mark=at;host.events16GoalLine=text;
            }
            protected void Say(string text,float duration=4,string speaker=null)=>host.Events16Say(speaker??who,text,duration);
            protected void Next(int stage){clock=0;Phase=stage;}
            protected void End(string line,Prize prize,float duration=4){
                if(Phase==30)return;
                host.events20Asking=false;
                host.events16Joined=true;result=prize;Next(30);limit=duration;
                Say(line,duration);Goal(prize==Prize.None?"Failed   /   Try again in 20 minutes":"Done",Person(0).at);
            }
            internal override bool Reach(Homecoming g)=>Phase==0&&(g.Events16Player-Person(0).at).sqrMagnitude<16;
            internal override void Tick(Homecoming g,float dt){
                if(Phase==0&&!host.events16Joined&&(g.Events16Player-start).sqrMagnitude>24*24)return;
                clock+=dt;
                if(Phase==30){
                    if(kind==25&&result==Prize.Complete)Person(0).act84=(byte)(clock<1.6f?3:clock<5.6f?14:15);
                    if(clock>=limit)host.Events16Finish(g,result,result==Prize.None?0:2,Title);
                    return;
                }
                if(limit>0){
                    limit-=dt;
                    if(limit<=0){
                        End(kind switch{27=>"Fine. I'll pay again. You happy?",28=>"Time's up. I charge by the minute.",
                            29=>"You couldn't catch yourself.",_=>"Hell of a crowd. Should've sold tickets."},Prize.None);return;
                    }
                    if(kind==29)Person(0).role=(byte)(20+(Person(0).role-20)%4+4*Mathf.Min(57,Mathf.CeilToInt(limit/2)));
                    else Person(1).role=(byte)(32+Mathf.CeilToInt(limit));
                }
                Run(g,dt);
            }
            internal string Remaining{
                get{
                    if(Phase==30)return "";
                    int left=kind==29?(Person(0).role-20)/4*2:Person(1).role-32;
                    return left<=0?"":seconds[Mathf.Min(120,left)];
                }
            }
            internal void Hint(Homecoming g){
                if(Phase==30||!Reach(g)&&!host.events20Asking)host.events16Near="";
            }
            protected abstract void Run(Homecoming g,float dt);
            protected void Flee(int i){
                host.Stop84(i);
                ref var f=ref Person(i);
                if(f.down)return;
                f.goal=f.at+way*(i==1?30:-30);f.act84=28;host.boutsTown84[i].clock=.7f;
            }
            internal override void Draw(Homecoming g,WorldData data){
                if(host.events16SayLeft>0&&spoken!=host.events16Say){
                    spoken=host.events16Say;
                    var line=Voice76.Find76(spoken);
                    if(line!=null)Voice76.Play76(line,84350+line.voice,3,data.World(Person(line.voice==351?1:0).at,1.5f));
                }
                g.DrawTown84(kind,Phase,Person(0).role,host.events16Home,host.events16Goal);
            }
            internal override void Cleared(){spoken=null;host.events16Game?.ClearTown84();}
        }

        sealed class SpecialTown84:StreetTown84
        {
            internal override string Id=>"special";
            internal override int Body(Homecoming g,int folk,byte role)=>folk==0?g.CyclistTown84():base.Body(g,folk,role);
            internal override string Title=>"Special delivery";
            protected override Vector2 Site=>new(-376,1586);
            internal override int Reward(Prize p,int number)=>5;
            internal override void Won(Homecoming g,int dollars,bool leader)=>g.TownNotice84("Special order   /   $5 in coins   /   Slip saved in Quests");
            protected override void Setup(Homecoming g,float face){
                who="Cyclist";Person(0).act84=1;
                Add(start+way*16,face+Mathf.PI);Add(start+way*19,face+Mathf.PI);
                Goal("Follow the cyclist",start);
            }
            internal override string Prompt(Homecoming g)=>Phase==2?"{Use} $40 (leader)   /   Fight, shoot up or {Horn}":
                Phase==3?"{Use} Take the slip":"{Use} Follow the cyclist";
            internal override bool Reach(Homecoming g)=>Phase<=3&&(g.Events16Player-Person(0).at).sqrMagnitude<25;
            internal override void Use(Homecoming g){
                if(Phase==2){
                    if(host.Events16Pay(g,-40,"Break up the fight"))Rescue(g);
                    return;
                }
                if(Phase==3){
                    Person(0).act84=3;
                    End(host.health84[1]<=0||host.health84[2]<=0?"You killed him? Thanks. Jesus. Five bucks and this slip. Gun counter.":"Five bucks in change. And here, out of my sock. Special order. Take it to the gun counter.",Prize.Complete,7);
                }else if(Phase<2)host.events16Joined=true;
            }
            internal override void Hit(Homecoming g,int i,float harm){
                if(i==0){
                    host.Stop84(1);host.Stop84(2);
                    End("Hell of a crowd. Should've sold tickets.",Prize.None);return;}
                if(Phase!=2)return;
                if(host.health84[i]<=70||Person(i).down)Flee(i);
                else host.Fight84(i,-1);
                if(!host.Fights84(1)&&!host.Fights84(2))Rescue(g);
            }
            internal void Rescue(Homecoming g){
                if(Phase!=2||Person(0).down)return;
                host.events16Joined=true;Next(3);limit=55;
                Flee(1);Flee(2);Person(0).act84=2;
                Goal("Take the slip from the cyclist",Person(0).at);
            }
            protected override void Run(Homecoming g,float dt){
                ref var rider=ref Person(0);
                if(Phase==0){Next(1);Say("Bring a coat! Forty percent chance the sky spits on you!",4.4f);rider.goal=start+way*14;rider.pace=.69f;}
                if(Phase==1){
                    host.events16Mark=rider.at;
                    if(clock>=4.5f&&host.events16Got==0){Say("You feed those pigeons and they still walk home. That's on you.",5);host.events16Got++;}
                    if(clock>=10&&host.events16Got==1){Say("Keep pedaling, loudmouth.",2,"Pedestrian");host.events16Got++;}
                    if(clock>=12&&host.events16Got==2){Say("Look at that meter. Got a better hourly rate than you!",4.8f);host.events16Got++;}
                    if(clock>=17&&host.events16Got==3){Say("Hey, nice haircut! Did you lose a bet with a lawn mower?",4.1f);host.events16Got++;}
                    if(clock>=21.3f&&host.events16Got==4){
                        Say("Get off that bike!",1.6f,"Pedestrian");host.events16Got++;
                        for(int i=1;i<=2;i++){Person(i).goal=rider.at;Person(i).pace=3.5f;}
                    }
                    if(clock<23)return;
                    if((Person(1).at-rider.at).sqrMagnitude>4&&clock<28)return;
                    Next(2);host.events16Joined=true;limit=18;host.events16Home=rider.at;rider.act84=0;rider.pace=0;
                    host.Fight84(1,0);host.Fight84(2,0);Say("Hey! Bad haircut! Help me out here!");
                    Goal("Fight, pay $40, honk close or shoot up",rider.at);
                }
                if(Phase!=2)return;
                if(rider.down){Flee(1);Flee(2);End("Hell of a crowd. Should've sold tickets.",Prize.None);return;}
                if(!g.Events16Walking&&g.Events16Held(Cmd.Horn)&&(g.Events16Player-rider.at).sqrMagnitude<16)Rescue(g);
            }
        }

        sealed class MeterTown84:StreetTown84
        {
            internal override string Id=>"meter";
            internal override string Title=>"Early withdrawal";
            protected override Vector2 Site=>new(-399,1590);
            internal override int Reward(Prize p,int n)=>p==Prize.Keep?5:75;
            Vector2 meter;
            internal override bool Place(Homecoming g,out Vector2 at,out float face){
                face=0;
                if(!g.MeterTown84(Site,out meter,out at))at=Site;
                return true;
            }
            internal override int Weight(Homecoming g,int band,float hour,int weather,int rep)=>
                base.Weight(g,band,hour,weather,rep)>0&&g.MeterTown84(Site,out _,out _)?14:0;
            protected override void Setup(Homecoming g,float face){
                who="Driver";host.events16Goal=meter;
                Vector2 other=start+Vector2.up*8;
                if(g.SidewalkNear(other,out var walk))other=walk;
                Add(other,WorldData.Heading(start-other));Person(0).act84=4;
                Person(0).face=WorldData.Heading(meter-start);
                Goal("Talk to the angry driver",start);
            }
            internal override string Prompt(Homecoming g)=>Phase==0?"{Use} Hear him out":"{Use} Give the coins back";
            internal override bool Reach(Homecoming g)=>Phase==2?(g.Events16Player-Person(1).at).sqrMagnitude<36:base.Reach(g);
            internal override void Use(Homecoming g){
                if(Phase==2){End("Fine. I'll pay again. You happy?",Prize.Keep);return;}
                host.events16Joined=true;Next(1);limit=70;
                Goal("Hit the marked meter above 20 km/h",meter);
            }
            protected override void Run(Homecoming g,float dt){
                if(Phase==0&&host.events16Got++==0)Say("That meter ate my money! Run it over before she gets back!",5);
                if(Phase==1){
                    Person(1).goal=start;Person(1).pace=limit<10?1.1f:0;
                }
                if(Phase==1&&g.BrokenTown84(meter)){
                    Next(2);Person(0).act84=0;limit=45;Say("That's my quarter! The other six hundred are yours!");Goal("Lose her by 45 m or give it back",Person(1).at);
                }
                if(Phase!=2)return;
                ref var officer=ref Person(1);
                officer.goal=g.Events16Player;officer.pace=4.6f;host.events16Mark=officer.at;
                Person(0).role=(byte)(32+Mathf.Min(40,Mathf.RoundToInt(clock*30)));
                if(clock>4&&host.events16Got!= -1){Say("Pull over! You're leaking city money!",4,"Parking officer");host.events16Got=-1;}
                if(clock>6&&(officer.at-g.Events16Player).sqrMagnitude>45*45)End("You just made the first withdrawal in the history of parking!",Prize.Complete);
            }
        }
        sealed class ChessTown84:StreetTown84
        {
            internal override string Id=>"chess";
            internal override string Title=>"Checkmate";
            protected override Vector2 Site=>new(-355,1648);
            internal override int Reward(Prize p,int n)=>p==Prize.Brawl?10:60;
            int round;
            protected override void Setup(Homecoming g,float face){
                who="Hustler";round=0;Add(start+Vector2.right*3,face);
                Goal("Watch the red ball",start);
            }
            internal override string Prompt(Homecoming g)=>Phase==0?"{Use} Bet $10 (leader)":"{Use} Catch his wrist";
            internal override bool Reach(Homecoming g)=>(Phase==0||Phase==1&&host.events16Got==3)&&(g.Events16Player-start).sqrMagnitude<12;
            internal override void Use(Homecoming g){
                if(Phase==0){
                    if(!host.Events16Pay(g,-10,"Three cups")){Goal("Leader needs $10",start);return;}
                    host.events16Joined=true;limit=105;Shuffle();return;
                }
                if(Phase==1&&round==3){
                    if(Person(0).act84==12)End("Let go of my wrist! Fine. Take the whole pot.",Prize.Complete);
                    else Fight();
                }
            }
            void Shuffle(){
                Next(1);round++;host.events16Got=round;Person(0).act84=5;
                Say(round==1?"Ten bucks. Three cups. Follow the red ball.":round==2?"Little faster now. Watch the cups.":"Last one. Keep your eyes off my sleeves.");
                Goal(round==3?"{Use} Catch him lifting the ball":"Follow the red ball",start);
            }
            void Fight(){
                Next(3);Person(0).act84=0;host.Fight84(1,-1);Say("Tuition's due. My cousin collects.");
                Goal("Fight off his cousin",Person(1).at);
            }
            internal override void Hit(Homecoming g,int i,float harm){
                if(Phase==30)return;
                if(Phase==0||i==0){host.Stop84(1);End("Table's closed.",Prize.None);return;}
                if(i==1&&Phase==3&&host.health84[1]<65){Flee(1);End("All right! You win by a technical knockout.",Prize.Brawl);}
                else if(Phase!=3)Fight();
            }
            internal override void Answer(Homecoming g,int pick){
                if(Phase!=2)return;
                if(pick!=(round==1?2:0)||round==3)Fight();else Shuffle();
            }
            protected override void Run(Homecoming g,float dt){
                if(Phase==0&&host.events16Stake++==0)Say("Ten bucks. Three cups. Follow the red ball.");
                if(Phase==3)host.events16Mark=Person(1).at;
                if(Phase!=1)return;
                float beat=round==1?2.4f:round==2?1.65f:1;
                int step=Mathf.FloorToInt(Mathf.Max(0,clock-3)/beat);
                Person(0).act84=(byte)(clock<3?5:step<6?6+step:round==3?12:13);
                Person(0).role=(byte)((round==2?128:0)+32+Mathf.RoundToInt(80*Mathf.Clamp01((clock-3)/beat-step)));
                if(clock>=3+6*beat+(round==3?1.25f:.4f)){
                    Next(2);Person(0).act84=13;host.Ask84("Where's the ball?","Left","Middle","Right");
                }
            }
        }

        sealed class DoubleTown84:StreetTown84
        {
            internal override string Id=>"double";
            internal override string Title=>"Identity tips";
            protected override Vector2 Site=>new(-360,1585);
            internal override int Reward(Prize p,int n)=>p==Prize.Keep?20:p==Prize.Heckle?15:45;
            protected override void Setup(Homecoming g,float face){
                who="Your double";Goal("Ask about the free coffee",start);
                Person(0).role=g.LikenessTown84;
                Person(0).act84=1;
            }
            internal override int Body(Homecoming g,int folk,byte role)=>host.events16Phase>=2?g.Events16Body(79,false):g.BodyTown84(20+(role-20)%4);
            internal override string Prompt(Homecoming g)=>Phase==0?"{Use} Confront your double":"{Use} Pull off the wig";
            internal override bool Reach(Homecoming g)=>Phase<=1&&(Person(0).at-g.Events16Player).sqrMagnitude<9;
            internal override void Use(Homecoming g){
                if(Phase==0){
                    host.events16Joined=true;Next(1);limit=80;Say("Oh, and you parked in a loading zone. Better run!");
                    Goal("Catch your double   /   {Use} Unmask",start);
                    return;
                }
                if(Phase==1){
                    Next(2);Person(0).act84=0;Person(0).pace=0;Say("Okay, okay! It's a wig! What do you want?");host.Ask84("What now?","Hire","Scare","Split the tips");
                }
            }
            internal override void Hit(Homecoming g,int i,float harm){
                if(Phase==1&&!Person(0).down)Use(g);
                else if(Person(0).down)End("You just beat yourself up.",Prize.None);
            }
            internal override void Answer(Homecoming g,int pick){
                if(Phase!=2)return;
                if(pick==1)Flee(0);
                End(pick==0?"I start Monday. Which one of us is late?":pick==1?"You'll never see your face again. I mean mine.":"Half the tips, half the tickets. Deal.",pick==0?Prize.Keep:pick==1?Prize.Heckle:Prize.Complete);
            }
            protected override void Run(Homecoming g,float dt){
                if(Phase==0&&host.events16Got++==0)Say("Thanks for the free coffee! They think I'm you!");
                if(Phase!=1)return;
                ref var copy=ref Person(0);
                if(clock<.7f)return;
                copy.pace=clock<16?4.8f:2.7f;
                copy.goal=start+way*(Mathf.PingPong(clock*5,36)+1);
                host.events16Mark=copy.at;
            }
        }

        sealed class OrderTown84:Quest84
        {
            internal override string Id=>"order";
            internal override string After=>"special";
            internal override string Title=>"Special order";
            internal override int Weight(Homecoming g,int band,float hour,int weather,int rep)=>0;
            internal override int Reward(Prize p,int n)=>1;
            float elapsed;
            internal override void Begin(Homecoming g,Vector2 at,float face){
                elapsed=0;host.events16MarkOn=false;
                host.events16GoalLine="Stay by the gun counter";
                host.Events16Say("Clerk","Where'd you get this? Give me a minute.",4);
            }
            internal override string Prompt(Homecoming g)=>"Hand over the slip";
            internal override void Use(Homecoming g){}
            internal override bool Reach(Homecoming g)=>false;
            internal override bool HasAlt=>false;
            internal override void Tick(Homecoming g,float dt){
                if(!Homecoming.Rooms19Inside){host.Events16Clear("left");return;}
                elapsed+=dt;
                int step=Mathf.Min(29,(int)(elapsed*2));
                if(step>=10&&host.events16Phase<10)host.Events16Say("Clerk","He paid it off in quarters. Took him eleven years.",5);
                if(step>=20&&host.events16Phase<20)host.Events16Say("Clerk","Thirty rounds. Keep the paper. That's his receipt.",5);
                host.events16Phase=step;
                if(elapsed>=15)host.Events16Finish(g,Prize.Complete,0,"Special order");
            }
            string spoken;
            internal override void Draw(Homecoming g,WorldData data){
                var room=Rooms19Host.Live?.RoomTown84;
                g.CounterTown84(room,host.events16Phase);
                if(room==null||host.events16SayLeft<=0||spoken==host.events16Say)return;
                spoken=host.events16Say;
                var line=Voice76.Find76(spoken);
                if(line==null)return;
                foreach(var action in room.room.actions)if(action.service=="guns"){
                    Voice76.Play76(line,84350+line.voice,3,room.World(action.x,16.3f,1.6f));
                    break;
                }
            }
            internal override void Cleared(){spoken=null;host.events16Game?.ClearTown84();}
            internal override void Won(Homecoming g,int dollars,bool leader)=>g.ReceiveTown84();
        }
        internal bool SlipTown84=>Done84("special")&&!Done84("order");
        internal bool RedeemTown84(Homecoming g){
            if(!SlipTown84||!Homecoming.Rooms19Inside||Wait84(26)>0)return false;
            if(events16LiveOn){
                if(events16Kind!=26||coop29Mirror<0)return false;
                g.Coop29Assist(coop29Mirror,0,0);return true;
            }
            return Events16Begin(g,26,g.Events16Player,0,true);
        }
    }

    public sealed partial class Homecoming
    {
        internal void TownNotice84(string text)=>Tell(text,6);
        internal bool BrokenTown84(Vector2 p){
            foreach(var item in gone30)if(item.give==Give30Meter&&(item.map-p).sqrMagnitude<.1f)return true;
            return false;
        }
        internal bool MeterTown84(Vector2 center,out Vector2 meter,out Vector2 at){
            meter=at=default;
            if(solid8==null)return false;
            int count=solid8.Query(center,70,solid8Found);
            for(int i=0;i<count;i++){
                var s=solid8Found[i];
                if(s.give!=Give30Meter||s.dead||!SidewalkNear(s.c,out var walk))continue;
                Vector2 side=(walk-s.c).normalized;
                at=s.c+side*1.6f;
                if(side==default||!Events16Clear(at)||town.Crash8Water(at,.4f))continue;
                meter=s.c;return true;
            }
            return false;
        }
    }
}
