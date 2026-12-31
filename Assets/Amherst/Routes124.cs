using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool Routes124Stop(out Vector2 wait,out Vector2 toward){
            var stop=bus30Calls[1];
            wait=stop.wait;toward=(stop.point-wait).normalized;
            return bus30Ready&&toward.sqrMagnitude>.9f;
        }
        internal bool Routes124Woods(Vector2 p)=>Police30Wood(p);
    }

    public sealed partial class Events16Host
    {
        static partial void Routes124(Quest84[] q){
            q[43-Quest84First]=new Routes124Tails();
            q[44-Quest84First]=new Routes124Local();
            q[45-Quest84First]=new Routes124Zero();
        }

        // Recording sheet. The first two roles of each scene are the speaking parts.
        readonly struct Routes124Line
        {
            internal readonly string speaker,sex,mood,text;
            internal readonly int age,folk;
            internal Routes124Line(int actor,string who,string sex,int age,string mood,string text){
                folk=actor;speaker=who;this.sex=sex;this.age=age;this.mood=mood;this.text=text;
            }
        }
        static readonly Routes124Line[] Routes124Lines={
            new(1,"Umpire","M",68,"indignant","Three! I saw three little rear ends!"),
            new(0,"Volunteer","F",39,"patient","I'm counting animals. You're counting exits."),
            new(1,"Umpire","M",68,"solemn","I have never seen a more individual rear end."),
            new(0,"Volunteer","F",39,"intent","There. That little fork in the spots. Watch it come back."),
            new(1,"Umpire","M",68,"chastened","I owe that fellow an apology."),
            new(0,"Volunteer","F",39,"dry","Write it small. He travels light."),
            new(0,"Volunteer","F",39,"resigned","Three trips. Two animals. Fine."),
            new(1,"Umpire","M",68,"pleased","Next spring we validate parking."),
            new(0,"Conductor","M",52,"projecting","Last call! Eleven miles of very little train!"),
            new(1,"Tailor","F",56,"dry","He wanted a sleeper. I had drapes."),
            new(0,"Conductor","M",52,"urgent","Get those two posts tight. We're losing a window."),
            new(1,"Tailor","F",56,"strained","Local or express? My elbow's getting tired."),
            new(0,"Conductor","M",52,"proud","Hadley! All change!"),
            new(1,"Tailor","F",56,"fond","That's my third jacket getting off here."),
            new(1,"Tailor","F",56,"flat","You stood too close to the roller."),
            new(0,"Conductor","M",52,"puzzled","Is that a table for two on my knee?"),
            new(0,"Trainee","F",24,"tired","He's been making change for zero since lunch."),
            new(1,"Magician","M",66,"suave","Pick an ear. Any ear."),
            new(0,"Trainee","F",24,"brisk","Turn the tray around. He hasn't seen the fare."),
            new(1,"Magician","M",66,"wounded","You mean I've been doing this for free?"),
            new(0,"Trainee","F",24,"deadpan","Sir, your shoes are jingling."),
            new(1,"Magician","M",66,"cheerful","I've got enough in the left one for a sandwich."),
            new(0,"Trainee","F",24,"startled","Did he just go through the fare?"),
            new(1,"Magician","M",66,"muffled","I've been trying to get out of this act for years.")
        };

        abstract partial class Routes124Story:Quest84
        {
            Vector2 origin;
            float bearing;
            bool greeted;
            int line;
            protected const int Choice=24,A=25,B=26;
            protected int Phase=>host.events16Phase;
            protected float Clock=>host.events16Prop[0].speed;
            protected Vector2 Start=>host.events16At;
            protected Vector2 Along=>(host.events16Goal-Start).normalized;
            protected static Vector2 Side(Vector2 d)=>new(-d.y,d.x);
            protected Vector2 At(float x,float front=0)=>Start+Along*x+Side(Along)*front;
            protected ref Events16Folk Actor(int i)=>ref host.events16Folk[i];
            protected abstract float Length{get;}
            protected abstract string Offer{get;}
            protected abstract string Options{get;}
            protected abstract string Action{get;}
            protected abstract void Cast();
            protected abstract void Advance();
            protected abstract void Play();
            protected abstract void Finale(bool second);
            protected abstract bool Survey(Homecoming g,bool offer,out Vector2 at,out float yaw);

            // Keep the whole strip on one bank, including the moving performers.
            protected bool Strip(Homecoming g,Vector2 at,Vector2 dir,bool offer,Vector2? trail128Approach=null){
                float d=(at-g.Events16Player).sqrMagnitude;
                if(offer&&(d<45*45||d>240*240))return false;
                var end=at+dir*Length;
                if(!g.Events16Resident(end)||!g.Events16Resident(at)||
                    offer&&(!host.Unseen42(g,at)||!host.Unseen42(g,end)))return false;
                // The bike trail isn't in the car road table.
                Vector2 approach;
                if(trail128Approach.HasValue)approach=trail128Approach.Value;
                else if(g.RoadNear(at,out var road)&&road.distance<=35)approach=road.point;
                else return false;
                var side=Side(dir);
                var view=g.TownData.World(at,1.65f);
                var sight=g.TownData.World(approach,1.5f)-view;
                if(g.TownView.Guns27Built(view,sight.normalized,0,sight.magnitude)<sight.magnitude)return false;
                int min=kind==45?-3:-2,max=(int)Length+(kind==43?2:4);
                float last=g.TownData.Height(at+dir*min);
                for(int i=min;i<=max;i++){
                    Vector2 p=at+dir*i;
                    float h=g.TownData.Height(p);
                    if(Mathf.Abs(h-last)>.29f)return false;
                    last=h;
                    for(int j=-1;j<=1;j++){
                        Vector2 sample=p+side*(j*1.12f);
                        if(!host.Foot42(g,sample)||g.TownView.Swim21Surface(sample,out _)||
                            !g.ClearPond84(sample)||Mathf.Abs(g.TownData.Height(sample)-h)>.31f)return false;
                    }
                }
                return g.Events128Room(at+dir*((min+max)*.5f),dir,(max-min)*.5f,1.45f);
            }
            internal sealed override int Weight(Homecoming g,int band,float hour,int weather,int rep){
                if(g==null||!Live||g.OccupiedOdd84())return 0;
                if(kind==43?(weather is not (2 or 3)||hour<17||hour>=23):hour<7||hour>=20.5f)return 0;
                host=Live;
                return Survey(g,true,out origin,out bearing)?17:0;
            }
            internal sealed override bool Place(Homecoming g,out Vector2 at,out float face){
                at=origin;face=bearing;
                return true;
            }
            protected void Person(byte role,float x,float depth,float yaw,Color coat){
                host.Events16FolkAdd(role,At(x,depth),WorldData.Heading(Along)+yaw,coat);
            }
            internal override int Body(Homecoming g,int folk,byte role)=>
                g.Events16Body(2*(kind-43)+folk*6,kind==44?folk==1:folk==0||folk==3);
            internal sealed override void Begin(Homecoming g,Vector2 at,float face){
                greeted=false;line=-1;host.events16Limit=0;
                host.events16Goal=at+WorldData.Direction(face)*Length;
                host.events16Home=at;
                // One permanent picture carries the carriage position and the current beat in tenths.
                host.Events16PropAdd(43,at,face);
                Cast();
            }
            protected void Say(int n){
                line=(kind-43)*8+n;
                var row=Routes124Lines[line];
                host.Events16Say(row.speaker,row.text,4.1f);
            }
            internal override void Greet(Homecoming g){
                if(!greeted&&(g.Events16Player-Start).sqrMagnitude<26*26){greeted=true;Say(0);}
            }
            protected void Step(int phase,float x,string goal){
                host.events16Phase=phase;host.events16Prop[0].speed=0;
                host.events16GoalLine=goal;host.events16Mark=At(x);
                host.events16Near="";
            }
            protected void Roll(float x)=>host.events16Prop[0].at=At(x);
            internal sealed override bool Reach(Homecoming g)=>
                (g.Events16Afoot||g.coop29Helper.HasValue)&&Phase<=Choice&&
                (g.Events16Player-host.events16Mark).sqrMagnitude<=6.25f&&
                (Phase==0||Phase==Choice||Action!=null);
            internal override string Prompt(Homecoming g)=>!Reach(g)?"":Phase==0?Offer:Phase==Choice?Options:Action;
            internal override bool HasAlt=>Phase==Choice;
            internal sealed override void Use(Homecoming g){
                if(!Reach(g))return;
                if(Phase==0){
                    host.events16Joined=true;host.events16Play=0;host.events16Limit=120;
                    if(!greeted){greeted=true;Say(0);}
                }
                if(Phase==Choice)Choose(false);
                else Advance();
            }
            internal sealed override void Alt(Homecoming g){
                if(Phase==Choice&&Reach(g))Choose(true);
            }
            void Choose(bool second){
                Step(second?B:A,Length,"");
                host.events16MarkOn=false;
                host.events16Mark=kind==43?At(2.28f):At(Length);
                Say(second?6:4);
                Finale(second);
            }
            internal override void Hit(Homecoming g,int folk,float harm){
                if(harm>0)host.Events16FailKind(g,"hurt");
            }
            internal override void Tick(Homecoming g,float dt){
                ref var travel=ref host.events16Prop[0];
                travel.speed=Phase==0?Mathf.Repeat(travel.speed+dt,12):Mathf.Min(25,travel.speed+dt);
                if(Phase==0){Greet(g);return;}
                if(host.events16Play>=host.events16Limit||g.LeavesOdd84()){
                    host.Events16FailKind(g,"interrupted");return;
                }
                if(Phase>=A){
                    Finale(Phase==B);
                    if(Clock>=4.6f&&(line%8==4||line%8==6))Say(Phase==A?5:7);
                    if(Clock>=10)host.Events16Finish(g,Phase==A?Prize.Answer1:Prize.Answer2,0,Id);
                    return;
                }
                if(line%8==0&&host.events16Play>=4.2f)Say(1);
                Play();
            }
#if AMHERST_TESTS
            internal bool ProbeSite(Homecoming g,out Vector2 at,out float yaw){
                host=Live;
                return Survey(g,false,out at,out yaw);
            }
#endif
        }

        sealed class Routes124Tails:Routes124Story
        {
            internal override string Id=>"routes124tails";
            internal override string Title=>"Two Tunnels, Three Tails";
            internal override int Reward(Prize prize,int number)=>prize switch{Prize.Answer1=>22,Prize.Answer2=>18,_=>0};
            protected override float Length=>12;
            protected override string Offer=>"{Use} Count salamanders";
            protected override string Options=>"{Use} Animals   Hold {Use} Trips";
            protected override string Action=>Phase is 2 or 5 or 8?"{Use} Log the crossing":null;
            protected override bool Survey(Homecoming g,bool offer,out Vector2 at,out float yaw){
                at=default;yaw=0;
                var ahead=WorldData.Direction(g.SceneHeading42);
                for(int i=0;i<6;i++){
                    var seed=g.Events16Player+ahead*(offer?184+(i/2)*18:(i/2)*12);
                    if(!g.RoadNear(seed,out var road)||road.width>6||road.distance>34)continue;
                    var dir=WorldData.Direction(road.heading)*(i%2==0?1:-1);
                    var p=road.point-Side(dir)*(road.width+3.4f);
                    if(host.Events16PlaceBand(g,p)!=2&&road.name!="Henry Street")continue;
                    if(!g.Routes124Woods(p-Side(dir)*5)&&!g.Routes124Woods(p+dir*10-Side(dir)*9))continue;
                    if(!Strip(g,p,dir,offer))continue;
                    at=p;yaw=WorldData.Heading(dir);return true;
                }
                return false;
            }
            protected override void Cast(){
                Person(10,-1.56f,.3f,.85f,new Color(.55f,.4f,.16f));
                Person(11,3.32f,-.2f,2.2f,new Color(.16f,.29f,.55f));
                Actor(1).act84=1;
            }
            protected override void Advance(){
                switch(Phase){
                    case 0:Step(1,0,"Watch the first yellow paddle");break;
                    case 2:Actor(0).act84=0;Step(4,12,"Crossing 1 of 3   Go to the far board");Say(2);break;
                    case 5:Actor(0).act84=0;Step(7,0,"Crossing 2 of 3   Back to the first board");Say(3);break;
                    case 8:Actor(0).act84=0;Step(10,2.28f,"Three crossings   Check the counter");break;
                }
            }
            protected override void Play(){
                int p=Phase;
                if(p==10&&Clock>=4){
                    Step(Choice,2.28f,"Set the counter   {Use} Animals   Hold {Use} Trips");
                    return;
                }
                if(p>=10)return;
                int pass=(p-1)/3;
                float x=pass==1?12:0;
                if((p-1)%3==0&&Clock>=(pass==0?9:11)||p%3==0&&Clock>=3){
                    Step(2+pass*3,x,pass==1?"Far paddle up   {Use} Log spots":"First paddle up   {Use} Log spots");
                    Actor(0).act84=2;
                }else if(p%3==2&&Clock>=6){
                    Actor(0).act84=0;
                    Step(p+1,x,"Missed it   Watch the flipbook replay");
                }
            }
            protected override void Finale(bool second){
                Actor(1).act84=(byte)(second?4:Clock<1.8f?1:3);
                Actor(0).act84=0;
            }
        }

        sealed class Routes124Local:Routes124Story
        {
            internal override string Id=>"routes124local";
            internal override string Title=>"The 4:10 to Yesterday";
            internal override int Reward(Prize prize,int number)=>prize switch{Prize.Answer1=>27,Prize.Answer2=>24,_=>0};
            protected override float Length=>16;
            protected override string Offer=>"{Use} Punch a ticket";
            protected override string Options=>"{Use} Local   Hold {Use} Express";
            protected override string Action=>Phase is 2 or 4 or 6 or 8?"{Use} Hook the window":null;
            // Straight stretches only. Neither roller reaches the riding line or a crossing.
            internal static readonly Vector2[] trail={new(-1138.1f,2670.3f),new(-1239.4f,2924.1f),
                new(-1315.4f,3069),new(-1462.1f,3274.4f),new(-1630.5f,3505.1f),new(-1694.8f,3590.7f),
                new(-1953.9f,3766.9f),new(-2544.6f,3947),new(-2989.3f,4083.5f)};
            int events128Pass;
            protected override bool Survey(Homecoming g,bool offer,out Vector2 at,out float yaw){
                at=default;yaw=0;
                int pass=events128Pass++%24;
                for(int k=0;k<trail.Length-1;k++){
                    if(k is 1 or 5)continue;
                    var axis=(trail[k+1]-trail[k]).normalized;
                    float span=Vector2.Distance(trail[k],trail[k+1]);
                    float near=Vector2.Dot(g.Events16Player-trail[k],axis);
                    // Sweep both verges over successive calls instead of retesting the same clamped point.
                    float offset=offer?52+((pass+6)%8)*23:(pass%8)*13;
                    float gap=5+2*(pass/8);
                    for(int j=0;j<4;j++){
                        float mid=near+(j<2?offset:-offset);
                        if(mid<26||mid>span-26||j>=2&&offset==0)continue;
                        var dir=j%2==0?axis:-axis;
                        var path=trail[k]+axis*mid-dir*8;
                        var p=path-Side(dir)*gap;
                        if((p-g.Events16Player).sqrMagnitude>240*240||!Strip(g,p,dir,offer,path))continue;
                        at=p;yaw=WorldData.Heading(dir);return true;
                    }
                }
                return false;
            }
            protected override void Cast(){
                Person(10,0,1,0,new Color(.2f,.27f,.49f));
                Person(11,-1.35f,-.19f,1,new Color(.55f,.19f,.2f));
                Actor(0).act84=5;Actor(1).act84=2;
            }
            protected override void Advance(){
                host.events16Home=host.events16Prop[0].at;
                if(Phase==0)Step(1,5,"Follow the conductor to the first post");
                else if(Phase is 2 or 4)Step(5,11,"One hooked   Follow him to the second post");
                else if(Phase is 6 or 8)Step(9,16,"Both hooked   Meet at the signal");
            }
            protected override void Play(){
                if(Phase==Choice)return;
                if(Phase==10){
                    if(Clock>=4.3f)Step(Choice,16,"Signal   {Use} Local   Hold {Use} Express");
                    return;
                }
                int phase=Phase;
                float x=phase<=4?5:phase<=8?11:16;
                bool returning=phase is 3 or 4 or 7 or 8;
                if(phase==1&&Clock>=8.5f&&Actor(0).act84==5){Say(2);Actor(0).act84=6;}
                if(phase==9&&Clock>=8){
                    Roll(15);Step(10,16,"Pick a signal at the far post");Say(3);
                    Actor(0).pace=Actor(1).pace=0;Actor(0).act84=2;return;
                }
                bool open=phase%2==0;
                float dest=phase==9?15:open?x+(returning?-.74f:.74f):x+(returning?.74f:-.74f);
                float duration=phase==1?12:phase==5?10:phase==9?8:returning&&!open?5:6;
                if(phase is 3 or 7)dest=x+1.36f;
                float from=Vector2.Dot(host.events16Home-Start,Along);
                float pos=Mathf.Lerp(from,dest,Mathf.Clamp01(Clock/duration));
                Roll(pos);
                // The conductor and the tailor flank the moving cloth on the surveyed grass.
                for(int i=0;i<2;i++){
                    ref var actor=ref Actor(i);
                    actor.goal=At(i==0?pos:Mathf.Max(-1.35f,pos-4.25f),i==0?1:-1);
                    actor.pace=(actor.at-actor.goal).sqrMagnitude>.16f?Mathf.Abs(dest-from)/duration+.12f:0;
                }

                if(Clock<duration||phase==9)return;
                host.events16Home=At(pos);
                if(open)Step(returning?phase-1:phase+1,x,"Window loose   Catch it on his return");
                else Step(phase+1,x,returning?"Return pass   {Use} Hook the window":
                    phase==1?"First post   {Use} Hook the window":"Second post   {Use} Hook the window");
            }
            protected override void Finale(bool second){
                Actor(0).act84=(byte)(second?7:2);
                Actor(1).act84=4;
            }
        }

        sealed class Routes124Zero:Routes124Story
        {
            internal override string Id=>"routes124zero";
            internal override string Title=>"Exact Change for Nothing";
            internal override int Reward(Prize prize,int number)=>prize switch{Prize.Answer1=>16,Prize.Answer2=>20,_=>0};
            protected override float Length=>7;
            protected override string Offer=>"{Use} Board the pretend bus";
            protected override string Options=>"{Use} Tip coins into hat   Hold {Use} Drop fare sign";
            protected override string Action=>Phase==3?"{Use} Show him the $0 fare":null;
            protected override bool Survey(Homecoming g,bool offer,out Vector2 at,out float yaw){
                at=default;yaw=0;
                if(!g.Routes124Stop(out var pole,out var front)||(pole-g.Events16Player).sqrMagnitude>260*260)return false;
                for(int i=0;i<9;i++){
                    var dir=-Side(front);
                    var p=pole-front*(6+i/3*2)+dir*(i%3*8-12);
                    if(!Strip(g,p,dir,offer))continue;
                    at=p;yaw=WorldData.Heading(dir);return true;
                }
                return false;
            }
            protected override void Cast(){
                Person(10,6.48f,-.85f,1,new Color(.15f,.46f,.55f));
                Person(11,7.43f,-.85f,2.5f,new Color(.4f,.18f,.55f));
                Person(12,-1.4f,0,0,new Color(.55f,.33f,.19f));
                Person(13,-2.62f,0,0,new Color(.18f,.48f,.32f));
                Actor(1).act84=8;
            }
            protected override void Advance(){
                if(Phase==0)Step(1,7,"Walk through the poles to the magician's coins");
                else if(Phase==3){
                    Step(4,7,"[Clink] Watch the coins spell out his fare");
                    Actor(1).act84=4;
                }
            }
            protected override void Play(){
                if(Phase==1&&Clock>=8.5f){
                    Say(2);Step(2,7,"Stand by the tray while he finishes the trick");
                    Actor(2).goal=At(-.56f);Actor(2).pace=.7f;
                    Actor(3).goal=At(-1.64f);Actor(3).pace=.7f;
                }else if(Phase==2&&Clock>=3.6f){
                    Actor(2).pace=Actor(3).pace=0;
                    Step(3,7,"At the tray   {Use} Show him the $0 fare");
                }else if(Phase==4&&Clock>=4){
                    Step(5,7,"Fare $0   Watch his face");Say(3);
                }else if(Phase==5&&Clock>=5){
                    Step(Choice,7,"At the tray, tip the coins or drop the fare sign");
                }
            }
            protected override void Finale(bool second){
                for(int i=2;i<=3;i++){
                    ref var commuter=ref Actor(i);
                    commuter.goal=At(i==2?5:3.55f);
                    commuter.pace=Clock>(i-2)*.84f&&(commuter.at-commuter.goal).sqrMagnitude>.2f?1.57f:0;
                }
                Actor(0).act84=2;
                if(!second){Actor(1).act84=7;return;}
                float u=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.5f,3.1f,Clock));
                ref var magician=ref Actor(1);
                magician.at=At(Mathf.Lerp(7.43f,10.08f,u),-.85f*(1-u));
                magician.face=WorldData.Heading(Along);
                magician.act84=(byte)(9+Mathf.RoundToInt(u*10));
            }
        }
    }
}
