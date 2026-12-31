using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Hailing the coach needs a real stop, even when the bus loop is off duty.
        internal bool Lord127Stop(Events16Host host,Vector2 origin,Vector2 counter,out Vector2 wait){
            if(lifeStops.Count==0)town.LifeStopList(lifeStops);
            wait=default;
            float best=float.PositiveInfinity;
            foreach(var stop in lifeStops){
                float distance=(stop.pole-counter).sqrMagnitude;
                if(distance>=best||(stop.pole-origin).sqrMagnitude>145*145)continue;
                var along=stop.along;
                if(along.sqrMagnitude<.01f&&RoadNear(stop.pole,out var road))along=WorldData.Direction(road.heading);
                for(int i=0;i<3;i++){
                    var p=stop.pole+along*(i==0?1.25f:-1.25f);
                    if(i==2&&!SidewalkNear(stop.pole,out p))continue;
                    if((p-stop.pole).sqrMagnitude>9||(p-origin).sqrMagnitude>145*145||!host.Lord127Foot(this,p))continue;
                    best=distance;wait=p;break;
                }
            }
            return best<float.PositiveInfinity;
        }
        void Lord127Space(Folk f,float dt){
            var host=Events16Host.Live;
            if(host==null||!host.Lord127Clearance(f.map,player,out var push))return;
            var p=f.map+Vector2.ClampMagnitude(push,dt*2.6f);
            if(folkWalks.Kind(p)!=FolkWalks.None&&!FolkBumps(f.map,p))f.map=p;
        }
        internal void Lord124Notice(string text)=>Tell(text,5);
        int lord124Officer=-1;
        internal int Lord124Officer=>lord124Officer<0?lord124Officer=CyclistTown84():lord124Officer;
        internal bool Lord124Nearby(Vector2 at){
            if((player-at).sqrMagnitude<=30*30)return true;
            if(coop16On)foreach(var guest in coop16Guests)
                if(guest.here&&guest.heard&&(guest.map-at).sqrMagnitude<=30*30)return true;
            return false;
        }
    }

    public sealed partial class Events16Host
    {
        internal const int Lord124Kind=52;
        internal bool Lord127Foot(Homecoming g,Vector2 p)=>Foot42(g,p);
        internal bool Lord127Clearance(Vector2 at,Vector2 player,out Vector2 push){
            push=default;
            if(!events16LiveOn||events16Kind!=Lord124Kind||(at-events16At).sqrMagnitude>100)return false;
            // Keep a passage between the speakers, including during the walk back.
            var officer=events16Folk[0].at;
            var line=player-officer;
            float length=line.sqrMagnitude;
            var center=length>.01f&&length<16?officer+line*Mathf.Clamp01(Vector2.Dot(at-officer,line)/length):officer;
            for(int i=-1;i<3;i++){
                var delta=at-(i<0?center:i==0?events16At:events16Folk[i].at);
                float radius=i<0?1.28f:i==0?1.65f:.85f;
                if(delta.sqrMagnitude>=radius*radius)continue;
                if(delta.sqrMagnitude<.0001f)delta=Vector2.right*.01f;
                push+=delta.normalized*radius-delta;
            }
            return push.sqrMagnitude>0;
        }
        static readonly string[] Lord124Ids={"lord.orders","lord.duel","lord.reckoning","lord.flight","lord.watch"};
        internal int Lord124Mask{
            get{
                int mask=0;
                for(int i=0;i<5;i++)if(done84.Contains(Lord124Ids[i]))mask|=1<<i;
                return mask;
            }
        }

        internal sealed class Lord124:Quest84
        {
            internal const int Arrival=0,Talk=1,Shop=2,Meter=3,Bus=4,Report=5,Duel=6,Truth=7,
                Flight=8,Search=9,Return=10,Depart=11,Orders=12,Wind=13,Find=14,Vanish=15,Lord126Closing=16;
            static readonly Vector2[] sites={new(-367,1641),new(-346,1617),new(-484,1563)};
            static readonly Vector2 counter=new(-375,1585);
            static readonly string[] options={"Take his orders","Dispute his title","Tell him what people think","Scare him off","Send him home"};
            static readonly Prize[] prizes={Prize.Complete,Prize.Brawl,Prize.Heckle,Prize.Blame,Prize.Keep};
            static readonly int[] pay={30,16,20,12,25};
            readonly int[] choices=new int[5];
            int phase{get=>host.events16Phase;set=>host.events16Phase=value;}
            ref Events16Folk man=>ref host.events16Folk[0];
            Vector2 origin=>host.events16At;
            int entrance,index,count,page,ending,candidate;
            float elapsed,limit;
            Vector2 meter;
            bool greeted;
            string lord126Failure;
            internal override string Title=>"By Royal Decree";
            internal override string Id=>"lord124";
            internal override bool HasAlt=>false;
            static int Visit(int mask){
                int n=0;
                while(mask!=0){mask&=mask-1;n++;}
                return n%3;
            }
            internal override bool Place(Homecoming g,out Vector2 at,out float face){
                at=sites[Visit(Live.Lord124Mask)];face=WorldData.Heading(Vector2.up);
                // The director validates all three footprints, one candidate at a time.
                int attempt=Live.attempt42;
                if(attempt>0)at+=WorldData.Direction(attempt*2.4f)*(2+attempt*.48f);
                return true;
            }
            internal override int Weight(Homecoming g,int band,float hour,int weather,int rep){
                // The ordinary 20-minute wait outlasts this nine-hour window.
                if(g==null||Live==null||hour<8||hour>=17||Live.Lord124Mask==31)return 0;
                Place(g,out var at,out _);
                float d=(g.Events16Player-at).sqrMagnitude;
                // A flat low score can never beat the downtown regulars.
                return d>=45*45&&d<=225*225&&Valley.HashInt(Valley.Frame+124,8)==0?15:0;
            }
            internal override int Body(Homecoming g,int folk,byte role)=>folk==0?g.Lord124Officer:g.Events16Body(126+folk*8,folk==1);
            internal override void Begin(Homecoming g,Vector2 at,float face){
                entrance=Visit(host.Lord124Mask);
                greeted=false;elapsed=limit=0;ending=-1;index=candidate=count=page=0;
                host.Events16FolkAdd(0,at,face,Color.white);
                man.act84=5;
                host.Events16FolkAdd(1,at+new Vector2(2.1f,.6f),WorldData.Heading(Vector2.left),new Color(.22f,.38f,.43f));
                host.Events16FolkAdd(2,at+new Vector2(-2.1f,.9f),WorldData.Heading(Vector2.right),new Color(.45f,.26f,.18f));
                host.events16GoalLine=entrance==0?"A flash on the Common":entrance==1?"Someone interrupted the town meeting":"A visitor at the library";
                g.Lord124Load();
            }
            void Say(int line){
                var row=Lord124Lines[line];
                host.Events16Say(row.actor==0?"Lord Amherst":row.actor==2?"Resident":entrance==1?"Moderator":entrance==2?"Librarian":"Neighbor",
                    row.text,Mathf.Max(2.25f,row.text.Length*.065f));
                host.Lord124Speak();
                for(int i=1;i<=2;i++){
                    ref var resident=ref host.events16Folk[i];
                    if(!resident.down&&resident.act84!=27)resident.act84=(byte)(row.actor==i?2:0);
                }
                if(phase!=Flight&&phase!=Vanish)man.act84=(byte)(row.actor!=0?0:line==30?3:line==31?6:line is 34 or 36 or 38?4:1);
            }
            void Goal(int next,Vector2 at,string text){
                phase=next;index=0;elapsed=0;
                host.events16Mark=host.events16Goal=at;
                host.events16GoalLine=text;
            }
            internal override void Greet(Homecoming g){
                if(phase!=Arrival||greeted||!g.Lord124Nearby(origin))return;
                // Walking in from the edge can take most of the ignore window.
                host.events16Age=host.idle42=0;
                greeted=true;Say(entrance*4);index=1;
            }
            bool Near(Homecoming g,Vector2 at,float distance)=>(g.Events16Player-at).sqrMagnitude<=distance*distance;
            internal override bool Reach(Homecoming g)=>!host.events20Asking&&(g.Events16Afoot||g.coop29Helper.HasValue)&&
                (phase==Arrival?Near(g,man.at,4):phase is Shop or Meter or Bus or Report or Search or Return&&Near(g,host.events16Mark,phase==Search?2.3f:4));
            internal override string Prompt(Homecoming g)=>!Reach(g)?"":phase switch{
                Arrival=>"{Use} Talk to Lord Amherst",Shop=>"{Use} Ask for tribute",Meter=>"{Use} Read the meter its rights",
                Bus=>"{Use} Hail the prison coach",Report=>"{Use} Report for duty",Search=>"{Use} Pick up the watch",
                Return=>"{Use} Wind the watch",_=>""
            };
            internal const string Lord124More="More replies";
            void Ask(int start){
                page=start;
                int n=count-start;
                host.Ask84("Lord Amherst",options[choices[start]],n>1?options[choices[start+1]]:"Walk away",
                    n>3?Lord124More:n==3?options[choices[start+2]]:start>0?"Back":"");
            }
            internal override void Use(Homecoming g){
                if(!Reach(g))return;
                switch(phase){
                    case Arrival:
                        man.pace=0;
                        host.events16Joined=true;
                        for(int i=0;i<5;i++)if((host.Lord124Mask&(1<<i))==0)choices[count++]=i;
                        if(count==0){host.Events16Clear("finished");return;}
                        Goal(Talk,man.at,"");
                        Ask(0);break;
                    case Shop:
                        if(!g.MeterTown84(Vector2.Lerp(counter,origin,.42f),out meter,out var sidewalk)){
                            Lord126Close("no meter",54);return;
                        }
                        Goal(Meter,sidewalk,"2/3   Arrest the parking meter");Say(19);break;
                    case Meter:
                        if(!g.Lord127Stop(host,origin,counter,out var stop)){Lord126Close("no bus",52);return;}
                        Goal(Bus,stop,"3/3   Flag down the prison coach");Say(g.BrokenTown84(meter)?54:21);break;
                    case Bus:Goal(Report,man.at,"Report back to the general");Say(24);break;
                    case Report:Goal(Orders,man.at,"Orders carried out");Say(25);break;
                    case Search:Goal(Return,man.at,"Take the watch back to the general");Say(44);break;
                    case Return:Goal(Wind,man.at,"Turn the hands backward");Say(45);break;
                }
            }
            internal override void Answer(Homecoming g,int pick){
                if(phase!=Talk)return;
                if(!Near(g,man.at,6)){Ask(page);return;}
                if(pick==2&&count-page!=3){Ask(count-page>3?page+2:0);return;}
                if(page+pick>=count){Lord126Close("walked away",53);return;}
                ending=choices[page+pick];
                switch(ending){
                    case 0:Goal(Shop,counter,"1/3   Collect tribute outside the shop");Say(17);break;
                    case 1:Goal(Duel,man.at,"Stand your ground");Say(28);break;
                    case 2:Goal(Truth,man.at,"The town answers");Say(14);break;
                    case 3:Run(g);break;
                    case 4:Goal(Find,origin,"Listen for the watch");Say(42);break;
                }
            }
            internal void Scare(Homecoming g){
                if(!Near(g,man.at,25))return;
                if(host.coop29Mirror>=0)g.Coop29Assist(host.coop29Mirror,5,255);
                else Run(g);
            }
            internal override void Hit(Homecoming g,int folk,float harm){
                if(folk==0)Run(g);
                else if(phase is not (Vanish or Lord126Closing))Lord126Close("assault",53);
            }
            void Lord126Dismiss(){
                host.events20Asking=false;
                host.events16AskQ=host.events16Ask0=host.events16Ask1=host.events16Ask2="";
            }
            void Lord126Close(string why,int line){
                Lord126Dismiss();
                lord126Failure=why;
                man.pace=0;
                host.events16Age=host.idle42=0;
                Goal(Lord126Closing,man.at,"");
                Say(line);
            }
            void Run(Homecoming g){
                if(phase is Flight or Depart or Vanish or Lord126Closing||man.act84==5)return;
                Lord126Dismiss();
                host.events16Joined=true;
                ending=3;Goal(Flight,origin,"He is running for the circle");
                man.act84=0;man.goal=origin;man.pace=4.6f;Say(39);
            }
            void Finish(){
                Goal(Depart,origin,"");
                man.act84=0;man.goal=origin;man.pace=2.3f;
            }
            void Next(int a,int b=-1,int c=-1,int d=-1,int e=-1,int f=-1){
                int line=index++ switch{0=>a,1=>b,2=>c,3=>d,4=>e,5=>f,_=>-1};
                if(line<0)Finish();else Say(line);
            }
            internal override void Tick(Homecoming g,float dt){
                elapsed+=dt;
                bool quiet=host.events16SayLeft<=0;
                if(phase==Arrival){
                    if(!greeted){Greet(g);return;}
                    if((man.at-origin).sqrMagnitude<.02f&&man.pace==0){
                        var goal=origin+Vector2.up*3.8f;
                        if(host.Foot42(g,goal)){man.goal=goal;man.pace=1.32f;}
                    }
                    if((man.at-man.goal).sqrMagnitude<.16f)man.pace=0;
                    if(quiet&&index<9){Say(index<4?entrance*4+index:8+index);index++;}
                    return;
                }
                // Keep the lease alive while friends receive and play the last line.
                if(phase==Lord126Closing){
                    if(quiet)host.Events16FailKind(g,lord126Failure);
                    return;
                }
                if(phase==Talk&&!g.Lord124Nearby(man.at)){Lord126Close("walked away",53);return;}
                // Once the player has done their part, dialogue and the walk out can finish.
                if(phase is not (Orders or Duel or Depart or Vanish or Wind)&&(limit+=dt)>240){Lord126Close("late",48);return;}
                if(phase==Find){
                    // Test one bearing per frame so a blocked street never stalls driving.
                    var p=origin+WorldData.Direction(candidate++*2.399963f)*100;
                    if(host.Foot42(g,p))Goal(Search,p,"Find the marked pocket watch");
                    else if(candidate>=64)host.Events16FailKind(g,"no landing");
                    return;
                }
                if(phase==Vanish){
                    if(elapsed>.18f)man.act84=5;
                    if(elapsed<.65f)return;
                    if(index==0){index=1;Say(49+entrance);return;}
                    if(!quiet)return;
                    bool repeat=(host.Lord124Mask&(1<<ending))!=0;
                    host.Events16Finish(g,repeat?Prize.None:prizes[ending],0,Title);
                    return;
                }
                if(phase==Flight||phase==Depart){
                    bool back=(man.at-origin).sqrMagnitude<.36f;
                    if(back)man.pace=0;
                    if(!back&&elapsed>7){
                        if(phase==Flight){Lord126Close("blocked",48);return;}
                        // A blocked return path cannot undo an earned ending.
                        man.pace=0;
                        Goal(Vanish,man.at,"");
                        return;
                    }
                    if(phase==Flight&&quiet){if(index++==0&&!back)Say(40);else if(back){Say(41);Finish();}}
                    else if(phase==Depart&&back&&elapsed>1.1f&&quiet){
                        Goal(Vanish,origin,"");
                    }
                    return;
                }
                if(!quiet)return;
                switch(phase){
                    case Shop:if(index==0){index++;Say(18);}break;
                    case Meter:if(index==0){index++;Say(20);}break;
                    case Bus:if(index<2)Say(index++==0?22:23);break;
                    case Orders:Next(26,27);break;
                    case Duel:Next(29,30,31,32,33);break;
                    case Truth:Next(15,34,35,36,37,38);break;
                    case Search:if(index==0){index++;Say(43);}break;
                    case Wind:Next(46,47);break;
                }
            }
            internal override int Reward(Prize prize,int number){
                for(int i=0;i<5;i++)if(prizes[i]==prize)return pay[i];
                return 0;
            }
            internal override void Won(Homecoming g,int dollars,bool leader){
                int i=System.Array.IndexOf(pay,dollars);
                if(i<0||host.forced84||!host.done84.Add(Lord124Ids[i]))return;
                host.events20LastAt[kind]=Valley.Time;
                if(host.Lord124Mask==31)host.done84.Add(Id);
                g.Lord124Award();
                host.Events16Save();
            }
            internal override void Draw(Homecoming g,WorldData data){
                g.Lord124Load();
                if(phase!=Arrival||man.act84!=5)g.Lord124Draw(origin,phase,host.events16Mark,(origin-sites[2]).sqrMagnitude<100);
            }
            internal override void Cleared()=>host.events16Game?.Lord124Clear();
        }
    }
}
