using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool Civic124View(Vector2 road,Vector2 stage)=>
            Guns27Sight(Guns27Chest(road,1.3f),Guns27Chest(stage,1.2f));

        // Meter samples miss thin rails, poles and trunks between the performers.
        internal bool Events128Room(Vector2 center,Vector2 forward,float depth,float width){
            if(ParkedHitsCar(center,forward,2*depth,2*width))return false;
            float floor=data.Height(center)+town.WalkLift(center);
            int count=solid8?.Query(center,depth+width,solid8Found,floor+.16f)??0;
            if(count==solid8Found.Length)return false;
            for(int i=0;i<count;i++){
                var s=solid8Found[i];
                if(s.y0<floor+2.8f&&Solid8RectHit(s,center,forward,depth,width))return false;
            }
            // A distant offer can precede the collision ring. The grove streams with the block.
            var side=new Vector2(-forward.y,forward.x);
            if(width>depth){(depth,width)=(width,depth);(forward,side)=(side,forward);}
            var end=forward*depth;
            int rows=Mathf.CeilToInt(width);
            for(int i=0;i<rows;i++){
                var p=center+side*((2*i+1-rows)*width/rows);
                var a=WorldData.Cell(p-end);
                var b=WorldData.Cell(p+end);
                if(town.WildTrunks22(a,p-end,p+end,width/rows)||
                    a!=b&&town.WildTrunks22(b,p-end,p+end,width/rows))return false;
            }
            return true;
        }
    }

    public sealed partial class Events16Host
    {
        // The operator watches the moving part even when a helper steps behind the display.
        Vector2 Events128Focus(int folk,Vector2 player){
            if(!events16Joined)return player;
            switch(events16Kind){
                case 42 when folk==0:return events16Mark;
                case 44:return events16Prop[0].at;
                case 50 or 51 or 54 or 55 or 56 or 59 or 60 or 63:return events16At;
                case 46 or 47 or 48: // The act already sets each performer's heading.
                case 57 when folk==1:
                case 61 when folk==1:return events16Folk[folk].at;
                case 62 when events16Phase<20:return events16Mark;
                default:return player;
            }
        }

        static partial void Civic124(Quest84[] q){
            q[40-Quest84First]=new Civic124Wool();
            q[41-Quest84First]=new Civic124Cake();
            q[42-Quest84First]=new Civic124Quorum();
        }

        // Recording order is shared by captions and the voice bank.
        readonly struct Civic124Line
        {
            internal readonly int folk,age;
            internal readonly string speaker,sex,mood,text;
            internal Civic124Line(int folk,string speaker,string sex,int age,string mood,string text){
                this.folk=folk;this.speaker=speaker;this.sex=sex;this.age=age;this.mood=mood;this.text=text;
            }
        }

        abstract class Civic124Story:Quest84
        {
            protected abstract Civic124Line[] Lines{get;}
            internal Civic124Line[] Face127Lines=>Lines;
            internal abstract Vector2 Seed{get;}
            protected abstract string Offer{get;}
            protected abstract string Choice{get;}
            protected abstract string Outcome(bool second);
            protected abstract void Cast();
            protected abstract void StartTask();
            protected abstract void Advance(Homecoming g);
            protected abstract string TaskHint(Homecoming g);
            protected abstract void Tap(Homecoming g);
            protected const int Choose=8,First=9,Second=10,ReplyA=11,ReplyB=12,Listening=13;
            protected int Phase=>host.events16Phase;
            protected Vector2 At=>host.events16At;
            protected Vector2 Inward=>(host.events16Home-At).normalized;
            protected float Elapsed=>host.events16Play-began;
            protected Vector2 Station(float x,float z=0){
                var d=Inward;
                return At+new Vector2(-d.y,d.x)*x+d*z;
            }
            protected bool Close(Homecoming g,Vector2 point,float radius=2.35f)=>
                (g.Events16Player-point).sqrMagnitude<=radius*radius;
            protected bool AtMark(Homecoming g)=>Close(g,host.events16Mark);
            protected void Actor(float x,float z,float look,Color color){
                var p=Station(x,z);
                host.Events16FolkAdd((byte)(20+host.events16FolkN),p,WorldData.Heading(Station(look,-.4f)-p),color);
            }

            // Face the open side toward the road. Keep the rear walk around the press clear too.
            Vector2 origin;
            float bearing,began;
            bool called,found;
            protected virtual void Finale(Homecoming g,bool second){}
            int cursor;
            string heard;
            Civic124Stage stage;

            bool Suitable(Homecoming g,Vector2 at,Vector2 d){
                if(kind==41&&host.Events16PlaceBand(g,at)!=2)return false;
                if(kind==42&&((at-Seed).sqrMagnitude>22*22||at.y<1696))return false;
                var side=new Vector2(-d.y,d.x);
                float y=g.TownData.Height(at)+g.TownView.WalkLift(at);
                int width=kind==41?2:3;
                for(int x=-width;x<=width;x++){
                    for(int z=-2;z<=(kind==40?3:kind==41?2:1);z++){
                        var p=at+side*x+d*z;
                        if(!host.Foot42(g,p)||g.TownView.Swim21Surface(p,out _))return false;
                        if(z>=0&&g.TownView.Paving(p) is 1 or 2)return false;
                        if(Mathf.Abs(g.TownData.Height(p)+g.TownView.WalkLift(p)-y)>.24f)return false;
                    }
                }
                return g.Events128Room(at,d,kind==40?3:2,width+.32f);
            }

            internal bool Survey(Homecoming g,int budget,bool spawning){
                host=Live;
                if(found&&g.Events16Resident(origin)&&host.Foot42(g,origin))return true;
                found=false;
                for(int i=0;i<budget;i++){
                    int j=cursor++%56;
                    var hint=Seed+WorldData.Direction(j*2.4f)*(Mathf.Sqrt(j)*(kind==42?2.4f:6.5f));
                    if(!g.RoadNear(hint,out var road)||(kind==41&&road.type>2))continue;
                    var along=WorldData.Direction(road.heading);
                    var d=new Vector2(-along.y,along.x);
                    if(Vector2.Dot(Seed-road.point,d)<0)d=-d;
                    for(int k=0;k<2;k++){
                        var axis=k==0?d:-d;
                        var p=road.point+axis*(road.width+(kind==42?8:5.1f)+(j%3)*1.6f);
                        if(!g.Events16Resident(p)||!host.Foot42(g,p))continue;
                        if(spawning&&!Eligible(g,p))continue;
                        if(!g.Civic124View(road.point,p)||!Suitable(g,p,axis))continue;
                        origin=p;bearing=WorldData.Heading(axis);found=true;return true;
                    }
                }
                return false;
            }
            bool Eligible(Homecoming g,Vector2 p){
                float r=(g.Events16Player-p).sqrMagnitude;
                return r>=45*45&&r<=240*240&&host.Unseen42(g,p);
            }
            internal override int Weight(Homecoming g,int band,float hour,int weather,int rep){
                if(hour<8||hour>=19.5f||weather is 2 or 3||(g.Events16Player-Seed).sqrMagnitude>310*310||
                    g.OccupiedOdd84()||!Survey(g,4,true)||!Eligible(g,origin))return 0;
                return 16;
            }
            internal override bool Place(Homecoming g,out Vector2 at,out float face){
                at=origin;face=bearing;
                return true;
            }

            internal override void Begin(Homecoming g,Vector2 at,float face){
                began=0;called=false;heard=null;
                host.events16Limit=0;
                host.events16Home=at+WorldData.Direction(face)*4;
                Cast();
            }
            internal override int Body(Homecoming g,int folk,byte role){
                var line=Lines[folk==2?6:folk];
                return g.Events16Body(kind*22+folk*10,line.sex=="F");
            }
            protected void Say(int index){
                var row=Lines[index];
                host.Events16Say(row.speaker,row.text,4);
            }
            internal override void Greet(Homecoming g){
                if(!called&&Close(g,At,23)){called=true;Say(0);}
            }
            protected void Step(int phase,Vector2 mark,string task){
                host.events16Phase=phase;began=host.events16Play;
                host.events16Mark=mark;host.events16GoalLine=task;
                host.events16Folk[0].act84=0;
            }
            protected void Decide(Vector2 p,string label)=>Step(Choose,p,label);
            internal override bool HasAlt=>Phase==Choose;
            internal override string Prompt(Homecoming g){
                if(!g.Events16Afoot&&!g.coop29Helper.HasValue)return "";
                if(Phase==0)return Close(g,At)?Offer:"";
                if(Phase==Choose){
                    if(kind==41&&Vector2.Dot(g.Events16Player-At,Inward)>-.35f)return "";
                    return AtMark(g)?Choice:"";
                }
                return Phase<Choose?TaskHint(g):"";
            }
            internal override bool Reach(Homecoming g)=>Prompt(g).Length!=0;
            internal override void Use(Homecoming g){
                if(!Reach(g))return;
                if(Phase==0){
                    if(!called){called=true;Say(0);}
                    host.events16Joined=true;host.events16Play=0;host.events16Limit=120;
                    StartTask();
                }else if(Phase==Choose)FinishChoice(false);
                else Tap(g);
            }
            internal override void Alt(Homecoming g){
                if(HasAlt&&Reach(g))FinishChoice(true);
            }
            void FinishChoice(bool second){
                Step(second?Second:First,host.events16Mark,Outcome(second));
                host.events16MarkOn=false;
                Say(second?6:4);
            }
            internal override void Tick(Homecoming g,float dt){
                if(g.LeavesOdd84()||host.events16Joined&&(!Close(g,At,32)||host.events16Play>=120)){
                    host.Events16Finish(g,Prize.None,0,"interrupted");return;
                }
                if(!host.events16Joined){Greet(g);return;}
                // A small progress sample lets a new observer enter mid-fold.
                host.events16Folk[0].act84=(byte)Mathf.Min(19,(int)(Elapsed*5));
                if(Phase<Choose||Phase==Listening){Advance(g);return;}
                if(Phase==Choose)return;
                bool second=Phase is Second or ReplyB;
                Finale(g,second);
                if(Elapsed<4.6f)return;
                if(Phase is First or Second){
                    Step(second?ReplyB:ReplyA,host.events16Mark,Outcome(second));
                    Say(second?7:5);
                }else host.Events16Finish(g,second?Prize.Answer2:Prize.Answer1,0,Id);
            }
            internal override void Hit(Homecoming g,int folk,float harm){
                if(harm>0)host.Events16Finish(g,Prize.None,0,"hit");
            }
            internal override void Cleared(){
                stage?.Hide();heard=null;called=false;
                Voice76.Hush76(124040);
            }
            internal override void Draw(Homecoming g,WorldData data){
                if(Valley.Headless||g.Events16Server)return;
                if(host.coop29Mirror>=0)host.events16Near=host.Events16KeyTaken(g)?"":Prompt(g);
                if(host.events16SayLeft>0&&heard!=host.events16Say){
                    heard=host.events16Say;
                    var voice=Voice76.Find76(heard);
                    if(voice!=null)foreach(var row in Lines)if(row.text==heard){
                        Voice76.Hush76(124040);
                        Voice76.Play76(voice,124040,3,data.World(host.events16Folk[row.folk].at,1.55f));
                        break;
                    }
                }
                stage??=new Civic124Stage(kind);
                stage.Show(g,data,At,Inward,Phase,host.events16Folk[0].act84);
            }
#if AMHERST_TESTS
            internal bool Visible=>stage!=null&&stage.Visible;
            internal bool Ending(bool second)=>Visible&&stage.Ending(second);
            internal Vector2 Point(float x,float z)=>Station(x,z);
#endif
        }

        sealed class Civic124Wool:Civic124Story
        {
            internal override string Id=>"civic124wool";
            internal override string Title=>"The Wool Section";
            internal override Vector2 Seed=>new(-470,-174);
            internal override int Reward(Prize prize,int number)=>prize is Prize.Answer1 or Prize.Answer2?23:0;
            protected override Civic124Line[] Lines{get;}=new Civic124Line[]{
                new(0,"Director","M",54,"imperious","Quiet, please. We're auditioning altos."),
                new(1,"Farmhand","F",32,"dry","That one's chewing her program."),
                new(0,"Director","M",54,"certain","She's memorizing it."),
                new(1,"Farmhand","F",32,"coaching","Cards up when the ears go up. Speakers are in the stand."),
                new(0,"Director","M",54,"moved","Such a small voice. Such a long note."),
                new(1,"Farmhand","F",32,"dry","That scarf used to be the rest of the choir."),
                new(1,"Farmhand","F",32,"curious","How's the bass?"),
                new(0,"Director","M",54,"shaken","I can feel it in a tooth I don't have.")
            };
            protected override string Offer=>"{Use} Rehearse at the music stand";
            protected override string Choice=>"{Use} Fleece solo   Hold {Use} Bass solo";
            protected override string Outcome(bool second)=>second?"[Low moo] Bass solo":"[Tiny bleat] Fleece solo";
            protected override void Cast(){
                Actor(-.88f,.32f,-1.28f,new Color(.1f,.16f,.23f));
                Actor(.93f,.26f,.55f,new Color(.28f,.58f,.43f));
            }
            int nextLine;
            protected override void StartTask(){
                nextLine=1;Step(1,At,"Listen to the farmhand at the stand");
            }
            protected override string TaskHint(Homecoming g)=>Phase is 3 or 6&&AtMark(g)?
                Phase==3?"{Use} Raise fleece":"{Use} Raise spots":"";
            protected override void Tap(Homecoming g){
                if(Phase==3)Step(4,Station(2.7f),"[Bleat] Cross to the spotted card");
                else if(Phase==6)Step(7,At,"[Moo] Return to the music stand");
            }
            protected override void Advance(Homecoming g){
                switch(Phase){
                    case 1 when Elapsed>=4:
                        Say(nextLine++);
                        if(nextLine==4)Step(2,Station(-2.7f),"Watch the fleece ears on the left");
                        else Step(1,At,"Listen at the music stand");
                        break;
                    case 2 when Elapsed>=2.4f:Step(3,Station(-2.7f),"Ears up! Raise the fleece card");break;
                    case 3 when Elapsed>=4:Step(2,Station(-2.7f),"Wait for the fleece ears to rise again");break;
                    case 4 when Elapsed>=2.6f:Step(5,Station(2.7f),"Watch the spotted ears");break;
                    case 5 when Elapsed>=2:Step(6,Station(2.7f),"Ears up! Raise the spotted card");break;
                    case 6 when Elapsed>=4:Step(5,Station(2.7f),"Wait for the spotted ears to rise again");break;
                    case 7 when Elapsed>=3.2f:Decide(Station(0,-.48f),"Pick a solo at the stand");break;
                }
            }
        }

        sealed class Civic124Cake:Civic124Story
        {
            internal override string Id=>"civic124cake";
            internal override string Title=>"Butter Side Down";
            internal override Vector2 Seed=>new(662,-1016);
            internal override int Reward(Prize prize,int number)=>prize==Prize.Answer1?18:prize==Prize.Answer2?22:0;
            protected override Civic124Line[] Lines{get;}=new Civic124Line[]{
                new(0,"Editor","M",47,"exasperated","Stop fanning. I'm halfway down the good side."),
                new(1,"Baker","F",39,"firm","The good side tells you when to add the butter."),
                new(0,"Editor","M",47,"wistful","The other side just made me miss my old apartment."),
                new(1,"Baker","F",39,"decisive","Recipe gets my name. Poem goes out alone."),
                new(0,"Editor","M",47,"proud","Our first review is in."),
                new(1,"Baker","F",39,"amused","One thumb, mostly vanilla. I'll take it."),
                new(2,"Buyer","F",27,"hopeful","Can I get another wrapper?"),
                new(1,"Baker","F",39,"skeptical","For the cake this time?")
            };
            protected override string Offer=>"{Use} Help at the bake table";
            protected override string Choice=>"{Use} Recipe box   Hold {Use} Anonymous verse";
            protected override string Outcome(bool second)=>second?"[Press clacks] Anonymous wrapper":"[Press clacks] Signed recipe box";
            protected override void Cast(){
                Actor(-1.94f,.1f,-.65f,new Color(.22f,.33f,.48f));
                Actor(-1.29f,.86f,-.64f,new Color(.76f,.32f,.25f));
                Actor(1.91f,.08f,1,new Color(.42f,.66f,.63f));
            }
            protected override void StartTask()=>Step(1,Station(-.63f,-.88f),"Meet the baker by the cake");
            protected override string TaskHint(Homecoming g){
                if(!AtMark(g))return "";
                float side=Vector2.Dot(g.Events16Player-At,Inward);
                return Phase==2&&side<-.38f?"{Use} Clip the page":
                    Phase==4&&side>.38f?"{Use} Spin the page":"";
            }
            protected override void Tap(Homecoming g){
                if(Phase==2){
                    Step(3,Station(-.63f,1),"[Click] Walk behind the page");Say(2);
                }else if(Phase==4)Step(5,Station(-.63f,1),"Read the other side");
            }
            protected override void Advance(Homecoming g){
                switch(Phase){
                    case 1 when Elapsed>=4:Say(1);Step(Listening,Station(-.63f,-.88f),"Watch the page over the cake");break;
                    case Listening when Elapsed>=4:Step(2,Station(-.63f,-.88f),"Clip the sheet from the street side");break;
                    case 3 when Elapsed>=4.6f:Step(4,Station(-.63f,1),"Spin the sheet from behind the table");break;
                    case 5 when Elapsed>=4:Say(3);Step(6,Station(.87f,-.8f),"Return to the little red press");break;
                    case 6 when Elapsed>=4.6f:Decide(Station(.87f,-.8f),"Choose an edition at the press");break;
                }
            }
            protected override void Finale(Homecoming g,bool second){
                if(!second||Phase!=ReplyB)return;
                ref var buyer=ref host.events16Folk[2];
                buyer.goal=Station(1.94f,-1.87f);
                buyer.pace=(buyer.at-buyer.goal).sqrMagnitude>.16f?.85f:0;
            }
        }

        sealed class Civic124Quorum:Civic124Story
        {
            internal override string Id=>"civic124quorum";
            internal override string Title=>"The Chair Recognizes a Frog";
            internal override Vector2 Seed=>new(-362,1712);
            internal override int Reward(Prize prize,int number)=>prize==Prize.Answer1?21:prize==Prize.Answer2?19:0;
            protected override Civic124Line[] Lines{get;}=new Civic124Line[]{
                new(0,"Moderator","F",64,"stern","Whoever just said ribbit, please stand."),
                new(1,"Recorder","M",57,"certain","That came from the old pond section."),
                new(0,"Moderator","F",64,"puzzled","We haven't had a pond here in ages."),
                new(1,"Recorder","M",57,"dry","We haven't had Town Meeting lately either. Here you are."),
                new(0,"Moderator","F",64,"formal","The chair recognizes the smaller chair."),
                new(1,"Recorder","M",57,"solemn","Motion to move six inches closer to home. Carried."),
                new(0,"Moderator","F",64,"brisk","We stand adjourned."),
                new(1,"Recorder","M",57,"resigned","They've broken into subcommittees.")
            };
            protected override string Offer=>"{Use} Start roll call";
            protected override string Choice=>"{Use} Recognize frog   Hold {Use} Recess";
            protected override string Outcome(bool second)=>second?"[Three croaks] Recess":"[Long squeak] Motion carried";
            protected override void Cast(){
                Actor(-1.26f,.38f,0,new Color(.66f,.25f,.21f));
                Actor(1.26f,.38f,0,new Color(.16f,.48f,.49f));
            }
            protected override void StartTask()=>Step(1,At,"Listen for two voices on the lawn");
            protected override string TaskHint(Homecoming g){
                if(Phase is 2 or 6&&Close(g,Station(-2.7f),1.95f))return "{Use} Answer the left chair";
                if(Phase is 2 or 5&&Close(g,Station(2.7f),1.95f))return "{Use} Answer the right chair";
                return "";
            }
            protected override void Tap(Homecoming g){
                if(Phase==2){
                    bool left=Close(g,Station(-2.7f),1.95f);
                    Say(2);Step(left?3:4,Station(left?2.7f:-2.7f),"[Croak] Find the other shaking chair");
                }else if(Phase is 5 or 6){
                    Say(3);Step(7,At,"[Croak] Inspect the middle chair");
                }
            }
            protected override void Advance(Homecoming g){
                switch(Phase){
                    case 1 when Elapsed>=4:Say(1);Step(Listening,At,"[Croaking] Watch the chair backs");break;
                    case Listening when Elapsed>=4:Step(2,At,"[Croaking] Answer either shaking chair");break;
                    case 3 when Elapsed>=5.6f:Step(5,Station(2.7f),"Answer the right chair");break;
                    case 4 when Elapsed>=5.6f:Step(6,Station(-2.7f),"Answer the left chair");break;
                    // Two players can answer in place. Give the frog its own beat before the vote.
                    case 7 when Elapsed>=7.6f:Decide(At,"Give the floor to the middle chair");break;
                }
            }
        }
    }
}
