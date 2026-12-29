using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool ClearPond84(Vector2 at)=>!Move10Blocked(at,.24f)&&!Move10House(at,.2f);
        internal bool RacingPond84=>Events16Afoot&&!Bike29Riding&&!TriumphRiding;
        internal bool FloatingPond84=>Swim21Swimming;
        internal void GrabPond84(Vector2 hold,bool under){
            if(!Swim21Swimming)return;
            player=Vector2.MoveTowards(player,hold,Valley.Dt*3);
            m10Vel=Vector2.zero;
            if(under)swim21Dive=Mathf.Min(.65f,swim21Dive+Valley.Dt*2);
        }
    }

    public sealed partial class Events16Host
    {
        sealed class RematchPond84:SwimPond84
        {
            internal override string Id=>"swim2";
            internal override string After=>"swim";
            internal override string Title=>"Prescription Fins";
        }

        class SwimPond84:StoryPond84
        {
            const string Stake="amherst.pond84.stake";
            bool Again=>kind==21;
            internal override string Id=>"swim";
            internal override string Title=>"Both Books";
            protected override string Speaker=>"Birthday boy";
            protected override int Hello=>Again?6:0;
            protected override int Loss=>Again?10:4;
            protected override Vector2 Center=>new(-179,-2921);
            static readonly int[] cash={50,100,200};
            static readonly string[] again={"{Use} Leader bets $50","{Use} Leader bets $100","{Use} Leader bets $200"};
            static readonly string[] shake={"Tap {Use}  0/3","Tap {Use}  1/3","Tap {Use}  2/3"};
            Vector2 edge,finish,axis,side,hold,trap;
            int stake,grab,taps;
            bool free,wet,cramp;
            float progress,clock,stitch,grace;
            protected override bool Survey(Homecoming g,out Vector2 at,out float face){
                at=Center;face=0;
                var dir=new Vector2(-.43f,-.903f).normalized;
                var across=Right(dir);
                for(int i=0;i<33;i++){
                    var p=Center+across*((i+1)/2*(i%2==0?1:-1));
                    for(int j=-12;j<=22;j++){
                        var a=p+dir*j;
                        if(!g.TownView.OnSand(a)||!host.Foot42(g,a)||!host.Foot42(g,a+across*2)||!host.Foot42(g,a-across*2))continue;
                        if(!g.TownView.Swim21Surface(a+dir*7,out _)||g.TownView.Swim21Surface(a,out _))continue;
                        for(int t=0;t<7;t++){
                            var f=WorldData.Direction(WorldData.Heading(dir)+.13f*((t+1)/2)*(t%2==0?1:-1));
                            int k=1;
                            while(k<17&&!Wet(g,a+f*k)&&Bank(g,a+f*k))k++;
                            if(k>=17||!Wet(g,a+f*k))continue;
                            int last=k;
                            while(last<216&&Wet(g,a+f*last)&&Wet(g,a+f*last+Right(f)*1.5f))last++;
                            if(last-k<80||last>=216)continue;
                            axis=f;side=Right(f);edge=a+f*Mathf.Max(1,k-3);finish=a+f*(last-3);
                            at=a;face=WorldData.Heading(-f);return true;
                        }
                    }
                }
                return false;
            }
            protected override void Set(Homecoming g,Vector2 at,float face){
                Home=edge;Goal=finish;
                stake=Homecoming.U4Save.Get(Stake) switch {"2"=>2,"1"=>1,_=>0};
                progress=clock=stitch=grace=0;grab=taps=0;free=wet=cramp=false;
                trap=Vector2.Lerp(edge,finish,.46f);
                var r=Right(new Vector2(-.43f,-.903f).normalized);
                host.Events16FolkAdd(21,at+r*2,face,Color.green);
                host.Events16FolkAdd(22,at-r*2,face,Color.yellow);
            }
            protected override string ActionText(Homecoming g)=>Phase==0?Again?again[stake]:"{Use} Race for cash (leader bets)":
                Phase is 4 or 5?Timed(shake[taps],clock):Phase==3&&Again&&Reach(g)?"{Use} Knock off snorkel":"";
            internal override bool Reach(Homecoming g)=>base.Reach(g)||Again&&!free&&(Phase is 4 or 5||Phase==3&&grab==0)&&Near(g.Events16Player,Person(3).at,4);
            internal override void Use(Homecoming g){
                if(Phase==0){
                    if(g.coop29Helper.HasValue){host.Events16Say("Swim race","Leader picks the stake",3);return;}
                    if(Again)Bet(g,stake);
                    else host.Ask84("Leader pays. First to the buoy wins double.",bets[0],bets[1],bets[2]);
                }else if(Again&&Phase==3)Escape();
                else if(Phase is 4 or 5)Shake84();
            }
            internal override void Answer(Homecoming g,int pick){
                if(g.coop29Helper.HasValue){
                    host.Ask84("Leader chooses the bet.",bets[0],bets[1],bets[2]);return;
                }
                if(!Again&&Phase==0&&(uint)pick<3)Bet(g,pick);
            }
            void Bet(Homecoming g,int pick){
                if(g.coop29Helper.HasValue||!g.RacingPond84||!Near(g.Events16Player,Start,6)){
                    host.events16Near="Leader must bet here on foot";host.Events16Say("Swim race","Leader must bet here on foot",3);return;
                }
                if(!host.Events16Pay(g,-cash[pick],"Swim bet")){
                    host.Events16Say("Swim race","Not enough cash for that bet",3);return;
                }
                stake=pick;Join(230);
                Person(0).act84=1;
                Mark(Home,"Leader to water's edge");
                if(Again){
                    host.Events16FolkAdd(23,trap,WorldData.Heading(-axis),Color.black);
                    Person(3).act84=6;
                }
            }
            internal override int Reward(Prize p,int number)=>p switch {Prize.Answer1=>100,Prize.Answer2=>200,Prize.Answer3=>400,_=>0};
            internal override void Won(Homecoming g,int dollars,bool leader){
                if(!Again)Homecoming.U4Save.Set(Stake,dollars==400?"2":dollars==200?"1":"0");
            }
            internal override void Hit(Homecoming g,int folk,float harm){
                if(Phase==31)return;
                if(folk==3&&Again&&Phase>=3)Escape();else End(5);
            }
            void Escape(){
                free=true;Phase=3;Person(3).act84=9;
                Mark(Goal,"Leader: beat him to the buoy");
            }
            void Shake84(){
                if(++taps<3)return;
                taps=0;
                if(grab==2){Escape();return;}
                grace=2;Phase=3;Person(3).act84=6;
                Mark(Goal,"Dodge his second grab!");
            }
            void Ambush(Homecoming g,Vector2 p,float dt){
                if(free)return;
                ref var diver=ref Person(3);
                if(Phase==3){
                    if(grab==1){
                        diver.at=Vector2.MoveTowards(diver.at,p,dt*2.6f);
                        if(!Near(diver.at,p,5)){Escape();return;}
                    }
                    grace-=dt;
                    if(grace>0||!Near(p,diver.at,1.75f))return;
                    hold=p;grab++;taps=0;Phase=3+grab;clock=6;
                    diver.act84=(byte)(grab==1?7:8);
                    if(grab==1)Say(8);
                }
                g.GrabPond84(hold,grab==2);
                diver.at=Vector2.MoveTowards(diver.at,p-axis*.55f,dt*3);
                diver.face=WorldData.Heading(p-diver.at);
                if((clock-=dt)<=0){End(Loss);return;}
                Mark(hold,shake[taps]);
            }
            protected override void Run(Homecoming g,float dt){
                var p=g.Events16Player;
                ref var rival=ref Person(0);
                if(!g.RacingPond84){End(5);return;}
                if(Phase<=2){
                    if(Vector2.Dot(p-edge,axis)>3){End(5);return;}
                    rival.goal=edge+side*1.4f;
                    bool ready=Near(rival.at,rival.goal,1.6f)||Near(rival.at,edge,2.7f);
                    rival.pace=ready?0:1.65f;
                    if(!ready){
                        var step=Vector2.MoveTowards(rival.at,rival.goal,1.65f*dt);
                        if(Bank(g,step)){
                            rival.face+=Mathf.Clamp(Events16Angle(rival.face,WorldData.Heading(axis)),-5*dt,5*dt);
                            rival.at=rival.goal=step;
                        }
                    }
                    if(Phase==1&&Near(p,edge,2.6f)&&ready){
                        Phase=2;clock=2.1f;Say(1);Mark(Home,"Three... one...");
                    }
                    if(Phase==2){
                        rival.face+=Mathf.Clamp(Events16Angle(rival.face,WorldData.Heading(axis)),-4*dt,4*dt);
                        rival.goal=rival.at;rival.pace=.1f;
                        clock-=dt;
                        Mark(edge,clock>1?"Three...":"One...");
                    }
                    if(Phase==2&&clock<=0){
                        Phase=3;rival.pace=0;Mark(Goal,"GO! Leader swims to buoy");
                    }
                    return;
                }
                float lead=Vector2.Dot(p-edge,axis),length=Vector2.Distance(edge,finish);
                if(g.FloatingPond84)wet=true;
                if(Mathf.Abs(Vector2.Dot(p-edge,side))>16||lead< -6||lead>10&&!wet||wet&&!g.FloatingPond84&&!Near(p,Goal,4)){
                    End(5);return;
                }
                if(Again)Ambush(g,p,dt);
                if(Phase==31)return;
                // Twelve seconds of sprint, then 1.3 m/s with wind recovering at 60%.
                if(!cramp&&progress>length*.36f){
                    cramp=true;stitch=Again?2:6;Say(Again?7:2);
                }
                stitch-=dt;
                float speed=stitch>0?stitch>3?-.85f:.35f:progress<18?2.12f:Again?1.49f:1.43f;
                progress+=speed*dt;
                var target=edge+axis*progress+side*1.4f;
                rival.goal=rival.at=Vector2.MoveTowards(rival.at,target,dt*2.2f);
                rival.pace=progress<3?1.7f:.1f;
                float yaw=WorldData.Heading(speed<0?-axis:axis);
                rival.face+=Mathf.Clamp(Events16Angle(rival.face,yaw),-dt*3,dt*3);
                rival.act84=(byte)(!g.TownView.Swim21Surface(rival.at,out float water)||water-g.TownData.Height(rival.at)<1?1:speed<0?4:speed>1.8f?3:stitch>0?5:2);
                if(Phase==3&&wet&&Near(p,Goal,2.5f)){
                    if(Again){Person(1).act84=10;Person(2).act84=10;}
                    End(Again?9:3,Prize.Answer1+stake);
                }
                else if(progress>=length-1)End(Loss);
            }
        }
    }
}
