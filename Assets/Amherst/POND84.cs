using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        static partial void Pond84(Quest84[] q){
            q[0]=new SwimPond84();
            q[1]=new RematchPond84();
            q[2]=new CouchPond84();
            q[3]=new GoosePond84();
            q[4]=new RingPond84();
        }

        abstract class StoryPond84:Quest84
        {
            protected abstract string Speaker{get;}
            protected abstract Vector2 Center{get;}
            protected abstract int Hello{get;}
            protected abstract int Loss{get;}
#if AMHERST_TESTS
            internal Vector2 ProbeCenter=>Center;
            internal bool ProbePlace(Homecoming g,out Vector2 at,out float face){
                host=Live;found=Survey(g,out origin,out bearing);at=origin;face=bearing;return found;
            }
#endif
            protected abstract bool Survey(Homecoming g,out Vector2 at,out float face);
            protected int Phase{get=>host.events16Phase;set=>host.events16Phase=value;}
            protected Vector2 Start=>host.events16At;
            protected Vector2 Goal{get=>host.events16Goal;set=>host.events16Goal=value;}
            protected Vector2 Home{get=>host.events16Home;set=>host.events16Home=value;}
            protected ref Events16Folk Person(int i)=>ref host.events16Folk[i];
            protected bool Joined=>host.events16Joined;
            protected float TimeLeft=>host.events16Limit-host.events16Play;
            protected static bool Near(Vector2 a,Vector2 b,float d)=>(a-b).sqrMagnitude<=d*d;
            protected static bool Dry(Homecoming g,Vector2 p)=>g.Events16Resident(p)&&g.Events16Clear(p)
                &&!g.TownView.Swim21Surface(p,out _)&&g.TownView.WalkLift(p)<1;
            protected static bool Bank(Homecoming g,Vector2 p)=>!g.Events16Indoors(p)&&g.ClearPond84(p);
            protected static bool Wet(Homecoming g,Vector2 p)=>g.TownView.Swim21Surface(p,out float h)
                &&h-g.TownData.Height(p)>=1.2f&&g.TownData.spans.At(p)==null&&Bank(g,p);
            protected static Vector2 Right(Vector2 f)=>new(-f.y,f.x);
            static readonly string[] words={
                "I'm twenty-one today! Bet you cash I can beat you to that buoy.",
                "Three... one... GO!",
                "Ow! My side! Who moved the beach?",
                "Man, that was my book money. Both books.",
                "You just got smoked by a guy who can't count!",
                "That's not swimming! Pay up!",
                "Double or nothing. Same buoy. Just us. Obviously.",
                "That snorkel? Probably a bird.",
                "Grab the ankles! Both of 'em!",
                "Oh crap. Our clothes are on the other side!",
                "Those fins are prescription.",
                "Race our couch downhill! We need a fourth idiot to push.",
                "Push! Then run like hell!",
                "Brakes came off! Beat it to the hay!",
                "You saved the security deposit!",
                "Great. Now it's a sectional.",
                "Real nice. You gonna tell my roommate?",
                "Zip's stuck! Get me to halftime before that dog gets my ass!",
                "Keep moving! I can't see out of this thing!",
                "He's back! I think my tail squeaks!",
                "Made it! I'm never taking a gig that pays in hot dogs again.",
                "You left me for dead in a damn oven!",
                "Cute. Now you wear it.",
                "My wedding ring! See that little box out there? Grab it!",
                "Don't open it! The latch is... expensive.",
                "Fine. It's a microphone. My husband's out there with his girlfriend.",
                "Thanks. I'm gonna play this at dinner.",
                "You drowned the evidence! I had him in stereo!",
                "Forget it. I'll just check his phone.",
            };
            static readonly string[] results={"Failed - try again in 20 min","Done +$100","Done +$200","Done +$400",
                "Done +$75","Done +$25","Done +$90","Done +$35","Done +$80","Done +$15"};
            protected static readonly string[] bets={"$50","$100","$200"};
            static readonly System.Collections.Generic.Dictionary<string,string[]> timers=new();
            static readonly string[] clocks=Clocks();
            protected static string Timed(string label,float seconds){
                if(label.Length==0)return label;
                if(!timers.TryGetValue(label,out var rows)){
                    timers[label]=rows=new string[241];
                    for(int i=0;i<rows.Length;i++)rows[i]=label+clocks[i];
                }
                return rows[Mathf.Clamp(Mathf.CeilToInt(seconds),0,240)];
            }
            string objective;
            static string[] Clocks(){
                var lines=new string[241];
                for(int i=0;i<lines.Length;i++)lines[i]="  /  "+i+"s";
                return lines;
            }
            Vector2 origin;
            float bearing,ending;
            bool found;
            Prize prize;
            string heard;
            float retry;
            internal override int Weight(Homecoming g,int band,float hour,int weather,int rep){
                if(hour<8||hour>=20.5f||weather is 2 or 3||!Near(g.Events16Player,Center,315))return 0;
                host=Live;
                if(!found&&Valley.Time>=retry){
                    retry=Valley.Time+3;
                    found=Survey(g,out origin,out bearing);
                }
                return found&&Near(g.Events16Player,origin,240)&&!Near(g.Events16Player,origin,45)?16:0;
            }
            internal override bool Place(Homecoming g,out Vector2 at,out float face){
                host=Live;
                if(!found)found=Survey(g,out origin,out bearing);
                at=found?origin:Center;face=bearing;
                return true;
            }
            internal sealed override void Begin(Homecoming g,Vector2 at,float face){
                called=false;objective="";ending=0;prize=Prize.None;heard=null;
                host.events16Limit=0;
                host.Events16FolkAdd(20,at,face,new Color(.15f,.44f,.65f));
                Set(g,at,face);
            }
            protected abstract void Set(Homecoming g,Vector2 at,float face);
            protected void Join(float seconds){
                host.events16Joined=true;host.events16Play=0;host.events16Limit=seconds;
                Phase=1;
            }
            protected void Say(int n)=>host.Events16Say(Speaker,words[n],4.5f);
            internal override void Greet(Homecoming g){
                // The director publishes while still out of earshot.
                if(Near(g.Events16Player,Start,20)){Say(Hello);called=true;}
            }
            bool called;
            internal override void Cleared(){
                heard=null;called=false;
                host.DropPond84();
            }
            protected void Mark(Vector2 p,string line){
                host.events16Mark=p;objective=line;host.events16GoalLine=Timed(line,TimeLeft);
            }
            protected void End(int n,Prize p=Prize.None){
                if(Phase==31)return;
                Phase=31;prize=p;ending=4.6f;
                host.events20Asking=false;host.events16MarkOn=false;
                for(int i=0;i<host.events16FolkN;i++)Person(i).pace=0;
                int dollars=Reward(p,0);
                string label=results[dollars switch {100=>1,200=>2,400=>3,75=>4,25=>5,90=>6,35=>7,80=>8,15=>9,_=>0}];
                host.events16GoalLine=label;host.Events16Say(label,words[n],ending);
            }
            internal override void Failed(Homecoming g,string why)=>host.Events16Say(results[0],words[Loss],4);
            internal override void Hit(Homecoming g,int folk,float harm)=>End(Loss);
            internal override bool HasAlt=>false;
            protected abstract string ActionText(Homecoming g);
            internal sealed override string Prompt(Homecoming g){
                if(Phase==31||!Reach(g))return "";
                var text=ActionText(g);
                return !Joined||kind==21&&Phase is 4 or 5?text:Timed(text,TimeLeft);
            }
            internal override bool Reach(Homecoming g)=>Phase==0&&Near(g.Events16Player,Start,4);
            internal sealed override void Tick(Homecoming g,float dt){
                if(Phase==31){
                    if((ending-=dt)<=0)host.Events16Finish(g,prize,prize==Prize.None?-1:1,Id);
                    return;
                }
                if(!Joined){
                    if(host.events20Asking&&!Near(g.Events16Player,Start,8)){
                        host.events20Asking=false;host.events16AskQ="";
                    }
                    if(!called&&Near(g.Events16Player,Start,18)){
                        called=true;if(!host.events20Asking)Say(Hello);
                    }
                    return;
                }
                if(TimeLeft<=0){End(Loss);return;}
                Run(g,dt);
                if(Phase!=31)host.events16GoalLine=Timed(objective,TimeLeft);
            }
            protected abstract void Run(Homecoming g,float dt);
            internal override int Body(Homecoming g,int folk,byte role)=>g.Events16Body(32+folk*18+(kind<=21?0:kind*4),kind==24);
            internal override void Draw(Homecoming g,WorldData data){
                // A helper can stand at the goal while the leader is still on the way.
                if(host.coop29Mirror>=0&&!host.events20Asking&&kind>=22){
                    host.events16Near=Reach(g)&&!host.Events16KeyTaken(g)?ActionText(g):"";
                }
                if(host.events16SayLeft>0&&heard!=host.events16Say){
                    var line=Voice76.Find76(host.events16Say);
                    if(line!=null&&line.voice>=340&&line.voice<=349&&Voice76.Play76(line,200000+line.voice,3,data.World(Person(0).at,1.55f),50))
                        heard=host.events16Say;
                }
                host.DrawPond84(g,data);
            }
        }
    }
}
