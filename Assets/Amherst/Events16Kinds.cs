using UnityEngine;

// The ten street encounters: spawn, play, pay or cost, and the short lines.
namespace Amherst
{
    public sealed partial class Events16Host
    {
        static readonly Color Events16Skin=new Color(.55f,.38f,.28f);
        static readonly Vector2[] Events16Yards={
            new Vector2(-402.82f,1475.02f),new Vector2(-913f,104f),new Vector2(-2689f,3491f)
        };

        void Events16Greet(Homecoming game,int kind){
            string hi=events16Rep>=30?"Good to see a familiar face. ":events16Rep<=-30?"You. Of all people. ":"";
            switch(kind){
                case Events16Bag:Events16Say("Passer-by",hi+"They took my bag!",3.2f);break;
                case Events16Stranded:Events16Say("Driver",hi+"The engine died. Can you get me to a yard?",3.4f);break;
                case Events16Visitor:Events16Say("Visitor",hi+"I am turned around. Three things, if you know them.",3.4f);break;
                case Events16Dog:Events16Say("Owner",hi+"The dog slipped the lead. Whistle if you see it.",3.4f);break;
                case Events16Wallet:Events16Say("Note",hi+"A wallet on the stones. An address is inside.",3.2f);break;
                case Events16Music:Events16Say("Player",hi+"A few coins, if the tune sits well.",3.2f);break;
                case Events16Sprint:Events16Say("Runner",hi+"Ten dollars says I reach that corner first.",3.2f);break;
                case Events16Crates:Events16Say("Farmer",hi+"The crates came off. Six of them, before the cars.",3.4f);break;
                case Events16Student:Events16Say("Student",hi+"Exam in a few minutes. I need a fast ride.",3.4f);break;
                default:Events16Say("Fare",hi+"Town side, please. I have the fare.",3.2f);break;
            }
        }

        string Events16NearText(){
            switch(events16Kind){
                case Events16Bag:return events16Phase>=2?"E Give it back   hold E Keep it":events16Joined?"Chase them down":"E Help    a bag was taken";
                case Events16Stranded:return events16Joined?"Drive them to a repair yard":"E Offer a ride to the yard";
                case Events16Visitor:return events16Joined?"1  2  3  answer":"E Hear the visitor out";
                case Events16Dog:return events16Joined?"E Whistle when close":"E Help find the dog";
                case Events16Wallet:return events16Phase>=2?"E Give it back   hold E Keep it":"E Pick up the wallet";
                case Events16Music:return events16Joined?"A crowd is gathering":"E Leave a tip   hold E Walk on";
                case Events16Sprint:return events16Joined?"Run to the marked corner":"E Take the bet   hold E Decline";
                case Events16Crates:return events16Joined?"Walk over the crates":"E Help with the crates";
                case Events16Student:return events16Joined?"Get them to the exam hall":"E Offer a fast ride";
                default:return events16Joined?"They asked for a ride":"E Take the fare";
            }
        }

        void Events16SpawnKind(Homecoming game,int kind,Vector2 at,float face){
            var side=WorldData.Direction(face+Mathf.PI*.5f);
            switch(kind){
                case Events16Bag:
                    Events16FolkAdd(0,at,face,new Color(.3f,.45f,.6f));
                    Events16FolkAdd(1,at+side*2.2f+WorldData.Direction(face)*3f,face,new Color(.55f,.2f,.18f));
                    events16Folk[Events16FindFolk(1)].pace=3.6f;
                    events16Folk[Events16FindFolk(1)].goal=at+WorldData.Direction(face)*40f;
                    Events16PropAdd(5,at+side*2.2f+WorldData.Direction(face)*3f,face);
                    break;
                case Events16Stranded:
                    Events16FolkAdd(0,at,face,new Color(.25f,.4f,.55f));
                    Events16PropAdd(4,at+side*2.4f,face);
                    events16Goal=Events16NearestYard(at);
                    break;
                case Events16Visitor:
                    Events16FolkAdd(0,at,face,new Color(.45f,.38f,.55f));
                    Events16PickStops(game,at);
                    break;
                case Events16Dog:
                    Events16FolkAdd(0,at,face,new Color(.35f,.5f,.32f));
                    Events16FolkAdd(4,at+WorldData.Direction(face)*16f+side*3f,face,new Color(.42f,.28f,.16f));
                    events16Folk[Events16FindFolk(4)].pace=2.8f;
                    events16Folk[Events16FindFolk(4)].goal=at+WorldData.Direction(face)*36f;
                    break;
                case Events16Wallet:
                    Events16PropAdd(2,at,face);
                    events16Goal=Events16FindAddress(game,at);
                    break;
                case Events16Music:
                    Events16FolkAdd(5,at,face,new Color(.5f,.32f,.2f));
                    break;
                case Events16Sprint:
                    Events16FolkAdd(0,at,face,new Color(.2f,.48f,.4f));
                    events16Corner=Events16NextCorner(game,at);
                    events16Goal=events16Corner;
                    break;
                case Events16Crates:
                    Events16FolkAdd(0,at+side*2f,face,new Color(.5f,.4f,.22f));
                    Events16LayCrates(game,at,face);
                    break;
                case Events16Student:
                    Events16FolkAdd(0,at,face,new Color(.28f,.36f,.62f));
                    events16Goal=Events16CampusGate(at);
                    break;
                default:
                    Events16FolkAdd(0,at,face,new Color(.4f,.4f,.42f));
                    events16Goal=at+WorldData.Direction(face)*90f;
                    Events16Plant(game,events16Goal,out events16Goal);
                    break;
            }
            events16Mark=at;
        }

        Vector2 Events16NearestYard(Vector2 from){
            int best=0;float d=1e9f;
            for(int i=0;i<Events16Yards.Length;i++){
                float n=(Events16Yards[i]-from).sqrMagnitude;
                if(n<d){d=n;best=i;}
            }
            return Events16Yards[best];
        }

        // Seconds for a ride: the short ones keep their old clock, the long ones get about 10 m/s and a start.
        static float Events16RideLimit(Vector2 from,Vector2 to,float least)=>Mathf.Max(least,Vector2.Distance(from,to)/10f+20f);

        Vector2 Events16CampusGate(Vector2 from){
            var a=new Vector2(-1065f,67f);var b=new Vector2(-213f,2112f);
            return (a-from).sqrMagnitude<(b-from).sqrMagnitude?a:b;
        }

        Vector2 Events16NextCorner(Homecoming game,Vector2 from){
            if(game.RoadNear(from,out var road)&&game.TownData!=null){
                var r=game.TownData.roads[road.id];
                if(r!=null&&r.points!=null&&r.points.Length>1){
                    int best=0;float bd=1e9f;
                    for(int i=0;i<r.points.Length;i++){
                        float d=(r.points[i]-from).sqrMagnitude;
                        if(d<bd){bd=d;best=i;}
                    }
                    int step=best+1<r.points.Length?best+1:Mathf.Max(0,best-1);
                    var p=r.points[step];
                    if((p-from).sqrMagnitude>18f*18f)return p;
                }
            }
            return from+WorldData.Direction(game.Events16Heading)*48f;
        }

        Vector2 Events16FindAddress(Homecoming game,Vector2 from){
            var town=game.TownView;
            if(town!=null){
                var cell=WorldData.Cell(from);
                for(int ox=-1;ox<=1;ox++)for(int oy=-1;oy<=1;oy++){
                    var houses=town.Houses(cell+new Vector2Int(ox,oy));
                    if(houses==null)continue;
                    for(int i=0;i<houses.Count;i++){
                        float d=(houses[i].center-from).sqrMagnitude;
                        if(d>40f*40f&&d<220f*220f)return houses[i].center;
                    }
                }
            }
            var data=game.TownData;
            if(data!=null&&data.stops!=null){
                for(int i=0;i<data.stops.Length;i++){
                    float d=(data.stops[i].position-from).sqrMagnitude;
                    if(d>50f*50f&&d<400f*400f)return data.stops[i].position;
                }
            }
            return from+new Vector2(80f,-40f);
        }

        void Events16PickStops(Homecoming game,Vector2 from){
            var data=game.TownData;
            events16Stop[0]=events16Stop[1]=events16Stop[2]=-1;
            if(data==null||data.stops==null||data.stops.Length<3)return;
            int n=data.stops.Length,got=0;
            for(int k=0;k<n&&got<3;k++){
                int id=(Valley.HashInt(k+17+Valley.Frame,n)+k)%n;
                if(string.IsNullOrEmpty(data.stops[id].name))continue;
                bool used=false;
                for(int j=0;j<got;j++)if(events16Stop[j]==id)used=true;
                if(used)continue;
                events16Stop[got++]=id;
            }
        }

        void Events16LayCrates(Homecoming game,Vector2 at,float face){
            var dir=WorldData.Direction(face);
            var side=new Vector2(-dir.y,dir.x);
            for(int i=0;i<6;i++){
                var p=at+dir*((i%3)-1)*1.3f+side*((i/3)-.5f)*1.4f;
                Events16PropAdd(1,p,face);
            }
            float heading=face;
            Vector2 back=at-dir*28f;
            if(game.RoadNear(at,out var road)){
                heading=road.heading;
                back=road.point-WorldData.Direction(road.heading)*28f;
            }
            int car=Events16PropAdd(3,back,heading);
            if(car>=0){events16Prop[car].speed=0;events16Prop[car].face=heading;}
        }

        internal void Events16Help(Homecoming game){
            if(!events16LiveOn)return;
            if(!events16Joined){
                events16Joined=true;events16Play=0;events16Near=Events16NearText();
                Events16JoinKind(game);
                return;
            }
            Events16HelpKind(game);
        }

        internal void Events16Alt(Homecoming game){
            if(!events16LiveOn)return;
            Events16AltKind(game);
        }

        void Events16JoinKind(Homecoming game){
            switch(events16Kind){
                case Events16Bag:
                    Events16Say("Passer-by","Catch them. The bag is brown, with a brass clasp.",3f);
                    events16GoalLine="Catch the thief";
                    events16Phase=1;
                    break;
                case Events16Stranded:
                    if(game.Events16Walking){Events16Say("Driver","I need a car, not a walk.",2.6f);events16Joined=false;return;}
                    Events16Say("Driver","Yard on the far side. I will sit quiet.",2.8f);
                    Events16BoardFolk(0);
                    events16Goal=Events16NearestYard(game.Events16Player);
                    events16Mark=events16Goal;events16GoalLine="Repair yard";
                    events16Limit=Events16RideLimit(game.Events16Player,events16Goal,110f);
                    events16Phase=1;
                    break;
                case Events16Visitor:
                    events16Phase=2;events16Ask=0;
                    Events16AskNext(game);
                    break;
                case Events16Dog:
                    Events16Say("Owner","It answers a whistle. Stay close.",2.8f);
                    events16GoalLine="Follow the dog";
                    events16Phase=1;
                    break;
                case Events16Wallet:
                    Events16TakeWallet(game);
                    break;
                case Events16Music:
                    Events16TipMusic(game);
                    break;
                case Events16Sprint:
                    Events16StartSprint(game);
                    break;
                case Events16Crates:
                    Events16Say("Farmer","Six crates. Cars will not wait.",2.6f);
                    events16GoalLine="Crates  0 / 6";
                    events16Phase=1;events16Beat=16f;
                    break;
                case Events16Student:
                    if(game.Events16Walking){Events16Say("Student","I cannot run it. A car.",2.4f);events16Joined=false;return;}
                    Events16BoardFolk(0);
                    events16Hits=game.Events16Impacts;
                    events16Limit=Events16RideLimit(game.Events16Player,events16Goal,48f);events16Play=0;
                    events16Mark=events16Goal;events16GoalLine="Exam hall";
                    Events16Say("Student","No scrapes. Just get me there.",2.6f);
                    events16Phase=1;
                    break;
                default:
                    if(game.Events16Walking){Events16Say("Fare","I asked for a car.",2.4f);events16Joined=false;return;}
                    Events16BoardFolk(0);
                    events16Phase=1;events16Beat=0;
                    Events16Say("Fare","Straight on, then the next corner.",2.6f);
                    events16GoalLine="Fare aboard";
                    break;
            }
        }

        void Events16HelpKind(Homecoming game){
            switch(events16Kind){
                case Events16Bag:
                    if(events16Phase==2)Events16ReturnBag(game);
                    break;
                case Events16Dog:
                    Events16Whistle(game);
                    break;
                case Events16Wallet:
                    if(events16Phase==2)Events16ReturnWallet(game);
                    break;
                case Events16Crates:
                    Events16PickCrate(game);
                    break;
            }
        }

        void Events16AltKind(Homecoming game){
            switch(events16Kind){
                case Events16Bag:
                    if(events16Phase==2)Events16KeepBag(game);
                    break;
                case Events16Wallet:
                    if(events16Phase==2)Events16KeepWallet(game);
                    break;
                case Events16Music:
                    Events16Say("Player","Fair enough.",2f);
                    Events16Finish(game,0,0,"walked on");
                    break;
                case Events16Sprint:
                    Events16Say("Runner","Another time.",2f);
                    Events16Finish(game,0,0,"declined");
                    break;
            }
        }

        void Events16KindTick(Homecoming game,float dt){
            switch(events16Kind){
                case Events16Bag:Events16TickBag(game,dt);break;
                case Events16Stranded:Events16TickRide(game,dt,Events16NearestYard(game.Events16Player),Events16Tip(28),"yard");break;
                case Events16Visitor:break;
                case Events16Dog:Events16TickDog(game,dt);break;
                case Events16Wallet:Events16TickWallet(game);break;
                case Events16Music:Events16TickMusic(game,dt);break;
                case Events16Sprint:Events16TickSprint(game,dt);break;
                case Events16Crates:Events16TickCrates(game,dt);break;
                case Events16Student:Events16TickStudent(game,dt);break;
                case Events16Taxi:Events16TickTaxi(game,dt);break;
            }
        }

        void Events16FailKind(Homecoming game,string why){
            switch(events16Kind){
                case Events16Bag:Events16Say("Passer-by",events16Phase<2?"They got clean away.":"I cannot wait any longer.",2.8f);break;
                case Events16Stranded:Events16Say("Driver","Too long. I will call a truck.",2.8f);break;
                case Events16Visitor:Events16Say("Visitor","Never mind. I will ask someone else.",2.8f);break;
                case Events16Dog:Events16Say("Owner","It is gone. I will keep looking.",2.8f);break;
                case Events16Wallet:Events16Say("Note","The address is far behind you now.",2.8f);break;
                case Events16Music:Events16Say("Player","Another day, then.",2.4f);break;
                case Events16Sprint:Events16Say("Runner","You wandered off. The stake is mine.",2.8f);break;
                case Events16Crates:Events16Say("Farmer","Too late for this load.",2.8f);break;
                case Events16Student:Events16Say("Student","Too late. I will walk the rest.",2.4f);break;
                default:Events16Say("Fare","I will walk from here.",2.4f);break;
            }
            Events16AddRep(events16Joined?-2:0);
            Events16Clear(why);
        }

        void Events16Finish(Homecoming game,int pay,int rep,string why){
            if(pay!=0)Events16Pay(game,pay,why);
            if(rep!=0)Events16AddRep(rep);
            Events16Clear(why);
        }

        void Events16BoardFolk(byte role){
            int i=Events16FindFolk(role);
            if(i<0)return;
            events16Folk[i].aboard=true;events16Folk[i].pace=0;
        }

        void Events16TickBag(Homecoming game,float dt){
            int thief=Events16FindFolk(1);
            int victim=Events16FindFolk(0);
            if(thief<0)return;
            if(events16Phase>=2){      // caught: they stay down, and the arrow keeps to the owner
                events16Mark=events16Goal;
                if(events16Play>70f)Events16FailKind(game,"thief gone");
                return;
            }
            var away=events16Folk[thief].at-game.Events16Player;
            if(away.sqrMagnitude<1f)away=WorldData.Direction(events16Folk[thief].face);
            events16Folk[thief].goal=events16Folk[thief].at+away.normalized*18f;
            events16Folk[thief].pace=events16Joined?4.1f:3.4f;
            events16At=events16Folk[thief].at;
            events16Mark=events16Folk[thief].at;
            if(!events16Joined)return;
            float reach=game.Events16Walking?3.1f:4.6f;
            float pace=Mathf.Abs(game.Events16Speed);
            if((game.Events16Player-events16Folk[thief].at).sqrMagnitude<reach*reach&&(game.Events16Walking||pace<6f)){
                events16Folk[thief].pace=0;events16Folk[thief].down=true;
                events16Phase=2;
                events16Goal=victim>=0?events16Folk[victim].at:events16Home;
                events16Mark=events16Goal;
                events16GoalLine="Take the bag back";
                Events16Say("Thief","Take it. I am done.",2.4f);
                Events16Say("Passer-by","That is mine. Please.",2.8f);
            }
            if(events16Play>70f)Events16FailKind(game,"thief gone");
        }

        void Events16ReturnBag(Homecoming game){
            int victim=Events16FindFolk(0);
            var at=victim>=0?events16Folk[victim].at:events16Home;
            if((game.Events16Player-at).sqrMagnitude>5.5f*5.5f){Events16Say("Passer-by","Over here.",2f);return;}
            int pay=Events16Tip(24);
            Events16Say("Passer-by",events16Rep>=20?"You did not have to. Thank you.":"Thank you. I mean that.",2.8f);
            Events16Finish(game,pay,8,"bag");
        }

        void Events16KeepBag(Homecoming game){
            int cash=Events16Tip(36);
            Events16Say("Passer-by","I saw that.",2.4f);
            Events16Finish(game,cash,-12,"kept bag");
        }

        void Events16TickRide(Homecoming game,float dt,Vector2 yard,int pay,string why){
            if(!events16Joined||events16Phase<1)return;
            events16Goal=yard;events16Mark=yard;
            if(!game.Events16Walking&&(game.Events16Player-yard).sqrMagnitude<12f*12f&&Mathf.Abs(game.Events16Speed)<3.2f){
                Events16Say("Driver",events16Rep>=15?"You drive like you mean it.":"That is the yard. Thank you.",2.8f);
                Events16Finish(game,pay,7,why);
                return;
            }
            if(events16Play>events16Limit)Events16FailKind(game,"ride late");
        }

        void Events16AskNext(Homecoming game){
            var data=game.TownData;
            if(data==null||data.stops==null||events16Ask>=3){
                int pay=Events16Tip(10+events16AskRight*8);
                Events16Say("Visitor",events16AskRight>=2?"You know this town.":"I will find the rest.",2.8f);
                Events16Finish(game,pay,events16AskRight>=2?7:2,"visitor");
                return;
            }
            int want=events16Stop[events16Ask];
            if(want<0||want>=data.stops.Length){events16Ask++;Events16AskNext(game);return;}
            var here=game.Events16Player;
            var target=data.stops[want].position;
            events16AskQ="Where is "+data.stops[want].name+"?";
            int right=Valley.HashInt(want+events16Ask,3);
            string[] line=new string[3];
            line[right]=Events16Where(here,target);
            int roll=Valley.HashInt(want*7+events16Ask+Valley.Frame,8);
            for(int i=0;i<3;i++){
                if(i==right)continue;
                while(line[i]==null){
                    string word=Events16Words[roll%8];
                    roll+=3;
                    if(word!=line[0]&&word!=line[1]&&word!=line[2])line[i]=word;
                }
            }
            events16Ask0=line[0];events16Ask1=line[1];events16Ask2=line[2];
            events16Got=right;
            Events16Say("Visitor",events16AskQ,4f);
            events16GoalLine="Question  "+(events16Ask+1)+" / 3";
        }

        static readonly string[] Events16Words={"north","north east","east","south east","south","south west","west","north west"};

        static string Events16Where(Vector2 from,Vector2 to){
            var d=to-from;
            string ns=d.y<-18f?"north":d.y>18f?"south":"";
            string ew=d.x>18f?"east":d.x<-18f?"west":"";
            if(ns.Length==0&&ew.Length==0)return "close by";
            if(ns.Length==0)return ew;
            if(ew.Length==0)return ns;
            return ns+" "+ew;
        }

        internal void Events16Answer(Homecoming game,int pick){
            if(events16Kind!=Events16Visitor||events16Phase!=2)return;
            if(pick==events16Got){events16AskRight++;Events16Say("Visitor","That matches the sign I missed.",2.2f);}
            else Events16Say("Visitor","I will look again.",2.2f);
            events16Ask++;
            Events16AskNext(game);
        }

        void Events16TickDog(Homecoming game,float dt){
            int dog=Events16FindFolk(4);
            int owner=Events16FindFolk(0);
            if(dog<0)return;
            if(events16Phase<2){
                var away=events16Folk[dog].at-game.Events16Player;
                if(away.sqrMagnitude<1f)away=WorldData.Direction(events16Folk[dog].face);
                events16Folk[dog].goal=events16Folk[dog].at+away.normalized*12f;
                events16Folk[dog].pace=events16Joined?3.1f:2.4f;
                events16At=events16Folk[dog].at;events16Mark=events16Folk[dog].at;
            }else if(events16Phase==2){
                events16Folk[dog].goal=game.Events16Player;
                events16Folk[dog].pace=2.6f;
                events16Mark=owner>=0?events16Folk[owner].at:events16Home;
                events16Goal=events16Mark;
                if(owner>=0&&(events16Folk[dog].at-events16Folk[owner].at).sqrMagnitude<4.5f*4.5f
                    &&(game.Events16Player-events16Folk[owner].at).sqrMagnitude<8f*8f){
                    Events16Say("Owner",events16Rep>=10?"It likes you already.":"There you are. Thank you.",2.8f);
                    Events16Finish(game,Events16Tip(18),7,"dog");
                }
            }
            if(events16Joined&&events16Play>80f)Events16FailKind(game,"dog gone");
        }

        void Events16Whistle(Homecoming game){
            int dog=Events16FindFolk(4);
            if(dog<0||events16Phase>=2)return;
            if((game.Events16Player-events16Folk[dog].at).sqrMagnitude>18f*18f){
                Events16Say("Owner","Closer. Then whistle.",2.2f);return;
            }
            events16Phase=2;
            events16Folk[dog].pace=2.6f;
            events16GoalLine="Bring the dog back";
            Events16Say("Owner","It heard you.",2.2f);
        }

        void Events16TakeWallet(Homecoming game){
            for(int i=0;i<Events16PropMax;i++)if(events16Prop[i].on&&events16Prop[i].kind==2)Events16PropDrop(i);
            events16Phase=2;
            events16Stake=12+Valley.HashInt(Valley.Frame,19);
            events16Mark=events16Goal;
            events16GoalLine="The address on the card";
            Events16Say("Note","The card names a door not far from here. Cash: $"+events16Stake+".",3.2f);
        }

        void Events16TickWallet(Homecoming game){
            if(events16Phase<2||!events16Joined)return;
            if((game.Events16Player-events16Goal).sqrMagnitude<7f*7f)
                events16Near="E Give it back   hold E Keep it";
        }

        void Events16ReturnWallet(Homecoming game){
            if((game.Events16Player-events16Goal).sqrMagnitude>8f*8f){
                Events16Say("Note","The address is still ahead.",2.2f);return;
            }
            Events16Say("Resident",events16Rep>=20?"People still do this.":"You brought it back. Thank you.",2.8f);
            Events16Finish(game,Events16Tip(12),8,"wallet");
        }

        void Events16KeepWallet(Homecoming game){
            Events16Say("Note","The cash is yours. The name is not.",2.4f);
            Events16Finish(game,events16Stake,-10,"kept wallet");
        }

        void Events16TipMusic(Homecoming game){
            int tip=events16Rep>=25?3:events16Rep<=-25?6:4;
            if(game.StreetCash<tip){Events16Say("Player","Keep your last coins.",2.2f);events16Joined=false;return;}
            if(!Events16Pay(game,-tip,"tip"))return;
            Events16AddRep(4);
            events16Phase=1;events16Beat=0;
            Events16Say("Player",events16Rep>=20?"You always stop. Thank you.":"Stay a moment.",2.6f);
            var side=WorldData.Direction(events16Game.Events16Heading+1.2f);
            for(int i=0;i<3;i++){
                var p=events16At+side*(2.2f+i*.7f)+WorldData.Direction(i*1.4f)*2.4f;
                int id=Events16FolkAdd(3,p+WorldData.Direction(i)*6f,0,new Color(.35f+i*.05f,.4f,.38f));
                if(id>=0){events16Folk[id].goal=events16At+side*(1.6f+i*.4f);events16Folk[id].pace=1.5f;}
            }
            events16GoalLine="A crowd is gathering";
        }

        void Events16TickMusic(Homecoming game,float dt){
            if(events16Phase<1)return;
            events16Beat+=dt;
            if(events16Beat>6.5f){
                Events16Say("Player","That is the set.",2.2f);
                Events16Finish(game,0,2,"music");
            }
        }

        void Events16StartSprint(Homecoming game){
            events16Stake=10;
            if(game.StreetCash<events16Stake){Events16Say("Runner","The bet is ten dollars.",2.2f);events16Joined=false;return;}
            if(!game.Events16Afoot){Events16Say("Runner","On foot. That is the point.",2.2f);events16Joined=false;return;}
            if(!Events16Pay(game,-events16Stake,"bet")){events16Joined=false;return;}
            events16Phase=1;events16Play=0;
            events16Mark=events16Corner;events16Goal=events16Corner;
            events16GoalLine="Corner ahead";
            int me=Events16FindFolk(0);
            if(me>=0){events16Folk[me].goal=events16Corner;events16Folk[me].pace=3.7f;}
            Events16Say("Runner","Go.",1.6f);
        }

        void Events16TickSprint(Homecoming game,float dt){
            if(events16Phase<1)return;
            if(!game.Events16Afoot){
                Events16Say("Runner","Wheels? The stake is mine.",2.4f);
                Events16Finish(game,0,-1,"sprint drove");
                return;
            }
            int me=Events16FindFolk(0);
            bool playerThere=(game.Events16Player-events16Corner).sqrMagnitude<5.5f*5.5f;
            bool theyThere=me>=0&&(events16Folk[me].at-events16Corner).sqrMagnitude<4.5f*4.5f;
            if(playerThere&&!theyThere){
                Events16Say("Runner","You had the legs. Here.",2.4f);
                Events16Finish(game,events16Stake*2,5,"sprint");
                return;
            }
            if(theyThere){
                Events16Say("Runner","Corner is mine.",2.2f);
                Events16Finish(game,0,-1,"sprint lost");
                return;
            }
            if(events16Play>28f){
                Events16Say("Runner","Too slow.",2f);
                Events16Finish(game,0,-1,"sprint late");
            }
        }

        void Events16PickCrate(Homecoming game){
            if(!game.Events16Walking)return;
            for(int i=0;i<Events16PropMax;i++){
                if(!events16Prop[i].on||events16Prop[i].kind!=1)continue;
                if((game.Events16Player-events16Prop[i].at).sqrMagnitude>2.1f*2.1f)continue;
                Events16PropDrop(i);
                events16Got++;
                events16GoalLine="Crates  "+events16Got+" / 6";
                break;
            }
        }

        void Events16TickCrates(Homecoming game,float dt){
            if(!events16Joined)return;
            Events16PickCrate(game);
            events16Beat-=dt;
            if(events16Beat<=0){
                for(int i=0;i<Events16PropMax;i++){
                    if(!events16Prop[i].on||events16Prop[i].kind!=3)continue;
                    events16Prop[i].speed=9.5f;
                }
            }
            for(int i=0;i<Events16PropMax;i++){
                if(!events16Prop[i].on||events16Prop[i].kind!=3)continue;
                for(int c=0;c<Events16PropMax;c++){
                    if(!events16Prop[c].on||events16Prop[c].kind!=1)continue;
                    if((events16Prop[i].at-events16Prop[c].at).sqrMagnitude<4.6f*4.6f)Events16PropDrop(c);
                }
            }
            int left=0;
            for(int i=0;i<Events16PropMax;i++)if(events16Prop[i].on&&events16Prop[i].kind==1)left++;
            if(events16Got>=6){
                Events16Say("Farmer",events16Rep>=10?"You work like you have done this.":"All six. You saved the load.",2.8f);
                Events16Finish(game,Events16Tip(22),7,"crates");
                return;
            }
            if(left==0&&events16Got<6){
                Events16Say("Farmer","The cars took the rest.",2.4f);
                Events16Finish(game,events16Got*2,-2,"crates lost");
                return;
            }
            if(events16Play>55f)Events16FailKind(game,"crates late");
        }

        void Events16TickStudent(Homecoming game,float dt){
            if(!events16Joined||events16Phase<1)return;
            events16Mark=events16Goal;
            int left=Mathf.CeilToInt(Mathf.Max(0,events16Limit-events16Play));
            if(left!=events16AskRight){events16AskRight=left;events16GoalLine="Exam  "+left+" s";}
            if(game.Events16Impacts!=events16Hits&&game.Events16LastDv>4.5f){
                Events16Say("Student","That scrape cost the minute I had.",2.6f);
                Events16Finish(game,0,-3,"crash");
                return;
            }
            if(!game.Events16Walking&&(game.Events16Player-events16Goal).sqrMagnitude<12f*12f&&Mathf.Abs(game.Events16Speed)<3.4f){
                if(events16Play<=events16Limit){
                    Events16Say("Student","On time. I owe you.",2.6f);
                    Events16Finish(game,Events16Tip(26),6,"exam");
                }else{
                    Events16Say("Student","The door is already shut.",2.4f);
                    Events16Finish(game,0,-2,"late");
                }
                return;
            }
            if(events16Play>events16Limit)Events16FailKind(game,"late");
        }

        void Events16TickTaxi(Homecoming game,float dt){
            if(!events16Joined)return;
            int fare=Events16FindFolk(0);
            if(events16Phase==1){
                events16Beat+=dt;
                if(events16Beat>7.5f||(game.Events16Player-events16Home).sqrMagnitude>55f*55f){
                    if(fare>=0){events16Folk[fare].aboard=false;events16Folk[fare].at=Events16Bolt(game);}
                    events16Phase=2;events16Beat=0;
                    events16GoalLine="They ran without paying";
                    Events16Say("Fare","Keep the change. There is none.",2.4f);
                    if(fare>=0){events16Folk[fare].pace=4.3f;}
                }
            }else if(events16Phase==2&&fare>=0){
                events16Beat+=dt;      // their head start
                var away=events16Folk[fare].at-game.Events16Player;
                if(away.sqrMagnitude<1f)away=WorldData.Direction(events16Folk[fare].face);
                events16Folk[fare].goal=events16Folk[fare].at+away.normalized*16f;
                events16Folk[fare].pace=4.2f;
                events16At=events16Folk[fare].at;events16Mark=events16Folk[fare].at;
                float reach=game.Events16Walking?2.4f:4.4f;
                if(events16Beat>1.5f&&(game.Events16Walking||Mathf.Abs(game.Events16Speed)<2f)&&(game.Events16Player-events16Folk[fare].at).sqrMagnitude<reach*reach){
                    events16Folk[fare].pace=0;events16Folk[fare].down=true;
                    Events16Say("Fare","Fine. Take the fare.",2.2f);
                    Events16Finish(game,Events16Tip(16),4,"fare");
                    return;
                }
                if(events16Play>55f){
                    Events16Say("Fare","Gone. No fare this time.",2.4f);
                    Events16Finish(game,0,-2,"fare gone");
                }
            }
        }

        // Where the fare gets out: well beyond arm's length, on open ground if there is any.
        Vector2 Events16Bolt(Homecoming game){
            for(int i=0;i<8;i++){
                var at=game.Events16Player+WorldData.Direction(game.Events16Heading+1.4f+i*Mathf.PI*.25f)*12f;
                if(game.Events16Clear(at))return at;
            }
            return game.Events16Player+WorldData.Direction(game.Events16Heading+1.4f)*12f;
        }

        internal void Events16ProbeWin(Homecoming game){
            if(!events16LiveOn)return;
            if(!events16Joined)Events16Help(game);
            switch(events16Kind){
                case Events16Bag:
                    events16Phase=2;Events16ReturnBagNear(game);break;
                case Events16Wallet:
                    if(events16Phase<2)Events16TakeWallet(game);
                    game.Teleport(events16Goal,0);game.Events16OnFoot();
                    Events16ReturnWallet(game);break;
                case Events16Crates:
                    events16Got=6;
                    for(int i=0;i<Events16PropMax;i++)if(events16Prop[i].on&&events16Prop[i].kind==1)Events16PropDrop(i);
                    Events16Say("Farmer","All six.",2f);
                    Events16Finish(game,Events16Tip(22),7,"crates");
                    break;
                case Events16Student:
                    if(game.Events16Walking)game.Events16Board();
                    game.Teleport(events16Goal,0);
                    events16Hits=game.Events16Impacts;
                    Events16TickStudent(game,.05f);
                    break;
            }
        }

        void Events16ReturnBagNear(Homecoming game){
            int victim=Events16FindFolk(0);
            var at=victim>=0?events16Folk[victim].at:events16Home;
            game.Teleport(at,0);game.Events16OnFoot();
            Events16ReturnBag(game);
        }
    }
}
