// The activity engine without Unity types: C# 9, .NET Standard 2.1, no memory per step. Where the data goes in and out: ../INTEGRATE.md.
//
//   fill In; engine.Step(dt); carry out Cast and the events (Take); draw Markers, GoalText, TimeLeft, Cargo.
//
// Start, Retry, Quit, Save and Load may use memory; they run on a key press, not in a frame loop.
// Angles are degrees, 0 = north, clockwise. Places are map metres, x east, y south. Speeds are metres a second.
using System;
using System.Collections.Generic;
namespace Amherst.Activities {
    /// <summary>Idle: nothing runs. Running. Stopped: failed, or just loaded; Retry goes on from the last checkpoint, Quit ends it.</summary>
    public enum State:byte{Idle,Running,Stopped}
    public enum EventKind:byte{Message,Say,Goal,Clock,PutPlayer,PutActor,Checkpoint,Found,Wrong,Failed,Done,Cash,Star,Unlock,Release,Quit}
    public enum Mark:byte{Go,Stop,Person,Vehicle,Photo,Search,Next}
    public struct Event{public EventKind Kind;public int A,B,C;public float X,Y,Heading,Seconds;public double Clock;public string Text,Who;}
    public struct Marker{public Mark Kind;public float X,Y,Radius;public int Place,Actor;}
    /// <summary>What the game reports about one actor.</summary>
    public struct Seen{public bool Here,Aboard,Arrived,Down;public float X,Y,Heading;}
    /// <summary>What the engine wants of one actor. Serial changes with every new order.</summary>
    public struct Told{public Order Order;public int Place,Way,Serial;public float Pace,X,Y,Heading;}
    /// <summary>One player, as the game reports them. Map metres.</summary>
    public struct Mate{public bool Here,Foot;public float X,Y;}
    /// <summary>What the game reports each step. Talk, Answer, Shot and Hit are used once and cleared by Step.</summary>
    public sealed class World {
        public float X,Y,Heading,Speed,Lean,Hit;public double Clock;public int Weather,Vehicle=-1,Car=-1;public bool Driving,HoldCalls36;
        internal int Travel126Driver,Travel126OtherCarriers;
        public int Request46=-1; public bool QuietCalls46;
        public readonly Seen[] Actors=new Seen[Book.MaxActors];
        public int Talk=-1,Answer=-1,Wanted;public float Air;public bool Busted,Fell;public bool Shot;public float ShotHeading,ShotWidth=50;
        public readonly Mate[] Mates=new Mate[8];      // index = player number, 0 the host
        public int Paid;                               // dollars accepted since the last step
        internal void Used(){Talk=Answer=-1;Shot=Busted=Fell=false;Hit=Air=0;Paid=Travel126Driver=Travel126OtherCarriers=0;}
    }
    public struct Result{public int Activity,Stars,Cash,Fails,Hits;public float Seconds,Cargo;}
    public sealed partial class Engine {
        public const int Queue=128,TalkQueue=24;public readonly Book Book;public readonly World In=new World();
        // what to draw
        public State State{get;private set;}public Activity Now{get;private set;}public int StepIndex{get;private set;}=-1;
        public string GoalText{get;private set;}="";public string Why{get;private set;}="";public bool Resumed{get;private set;}
        /// <summary>How fast the game's day should go now, 1 = as always. A day lasts 48 minutes, so without this a night bus would come home at noon.</summary>
        public float DayPace=>State==State.Idle?1:State==State.Stopped?0:Now.DayPace;
        public float TimeLeft{get;private set;}=-1;public float Cargo{get;private set;}=-1;public string CargoName=>State!=State.Idle&&Now.Cargo!=null?texts[Now.Cargo.Name]:"";
        public int Count{get;private set;}public int Of{get;private set;}public float Holding{get;private set;}public float Warn{get;private set;}public string WarnText{get;private set;}="";
        /// <summary>The first thing that is not as the step needs it: In, Drive or Foot as a number of Is, or -1.</summary>
        public int Missing{get;private set;}=-1;
        public int Sky{get;private set;}=-1;public int Hits{get;private set;}public int Fails{get;private set;}public float Seconds{get;private set;}   // the clock starts when the first step, the way there, is done
        public readonly Marker[] Markers=new Marker[Book.MaxPlaces+Book.MaxConditions];public int MarkerCount{get;private set;}
        public readonly Told[] Cast=new Told[Book.MaxActors];public int CastCount{get;private set;}
        public Condition Question{get;private set;}public string Option(int i)=>texts[Question.Options[i]];
        public Result Last{get;private set;}
        // what the player has done
        public int Cash{get;private set;}public readonly int[] Times,Stars;public readonly float[] Best;public readonly double[] When;public readonly bool[] Offered,Open,Here;readonly List<string> unlocked=new List<string>();
        /// <summary>Pay on top of the activity's own, so that the total counts what was paid out.</summary>
        public void Extra(int dollars){if(dollars>0)Cash+=dollars;}
        public IReadOnlyList<string> Unlocked=>unlocked;public readonly HashSet<string> Can=new HashSet<string>();
        /// <summary>The activity whose giver stands within reach, or -1.</summary>
        public int Reach{get;private set;}=-1;
        public int EventsLost{get;private set;}public int LinesDropped{get;private set;}

        readonly Event[] events=new Event[Queue];int eventAt,eventCount;
        readonly string[] talkText=new string[TalkQueue],talkWho=new string[TalkQueue];int talkAt,talkCount;float talkLeft;
        string[] texts=new string[0];readonly int[] picked=new int[Book.MaxPicks];
        readonly float[] needHold=new float[Book.MaxConditions],failHold=new float[Book.MaxConditions],alwaysHold=new float[Book.MaxConditions];readonly bool[] met=new bool[Book.MaxConditions],fresh=new bool[Book.MaxActors];
        readonly int[] barkAt=new int[Book.BarkCount];readonly float[] barkRest=new float[Book.BarkCount];
        float dtNow,stepTime,timer=-1,cargo=1,placeHold,hitRest,quiet=40,second;bool loaded,late;uint got;int gotCount,lineAt,placeNow=-1,serial;uint seed;

        sealed class Snap{
            public int Step,Hits,Sky,Vehicle,Car,GotCount;public float StepTime,Seconds,Timer,Cargo,X,Y,Heading;public bool Loaded,Driving;public uint Got;public double Clock;
            public readonly Told[] Cast=new Told[Book.MaxActors];public readonly bool[] Aboard=new bool[Book.MaxActors];
        }
        readonly Snap snap=new Snap();

        public Engine(Book book,uint seed=1){
            Book=book;this.seed=seed==0?1:seed;int n=book.Activities.Length;Times=new int[n];Stars=new int[n];Best=new float[n];When=new double[n];Offered=new bool[n];Open=new bool[n];Here=new bool[n];
            foreach(var a in book.Activities)foreach(var s in a.Needs)Can.Add(s);          // a game that cannot do something yet takes it out of Can
        }
        public static bool HourIn(float hour,float from,float to)=>from<=to?hour>=from&&hour<=to:hour>=from||hour<=to;
        float Hour=>(float)(In.Clock-Math.Floor(In.Clock/24)*24);

        // ---- commands ----
        /// <summary>Is it open now, whatever the hour? Start moves the clock if the hour does not suit.</summary>
        public bool CanStart(int i){
            if(i<0||i>=Book.Activities.Length||State!=State.Idle)return false;var a=Book.Activities[i];
            for(int k=0;k<a.Needs.Length;k++)if(!Can.Contains(a.Needs[k]))return false;
            for(int k=0;k<a.After.Length;k++)if(!Ready(a.After[k]))return false;
            if(a.AfterCount>0){int n=0;for(int k=0;k<Times.Length;k++)if(Times[k]>0&&k!=i)n++;if(n<a.AfterCount)return false;}
            if(!Ready(i))return true;
            if(a.Again<0)return false;
            if(In.Clock>=When[i])return In.Clock-When[i]>=a.Again;
            // Preserve the old clock-reset rule for ordinary repeats. A heist with
            // preparations still needs its full cooldown after a rewind.
            foreach(var prep in Book.Activities)if(prep.Plan==i)return false;
            return true;
        }
        public bool Start(int i){
            if(!CanStart(i))return false;Mend();var a=Book.Activities[i];Now=a;State=State.Running;Resumed=false;Why="";Fails=Hits=0;Seconds=0;timer=TimeLeft=-1;cargo=1;loaded=false;Cargo=-1;Sky=a.StartWeather;late=false;hitRest=0;
            Offered[i]=true;Reach=-1;talkCount=0;talkLeft=0;Array.Clear(barkRest,0,Book.BarkCount);Array.Clear(barkAt,0,Book.BarkCount);Array.Clear(alwaysHold,0,alwaysHold.Length);
            uint r=seed^(uint)(i+1)*2654435761u^(uint)Times[i]*40503u;if(r==0)r=1;seed=Next(ref r);
            foreach(var p in a.Picks){                                                      // draw without putting back
                for(int n=0;n<p.Count;n++){int at;bool again;do{at=p.From[(int)(Next(ref r)%(uint)p.From.Length)];again=false;for(int k=0;k<n;k++)again|=picked[p.First+k]==at;}while(again);picked[p.First+n]=at;}
            }
            Heist29Begin(r);
            Words(a);
            for(int k=0;k<CastCount;k++)Cast[k]=default;CastCount=a.Actors.Length;
            double clock=In.Clock;if(a.From>=0&&!HourIn(Hour,a.From,a.To)){clock+=((a.StartHour-Hour)%24+24)%24;Put(new Event{Kind=EventKind.Clock,Clock=clock});In.Clock=clock;}
            for(int k=0;k<CastCount;k++){
                var d=a.Actors[k];In.Actors[k]=default;Cast[k]=new Told{Order=Order.Gone,Place=-1,Way=-1,Pace=1};
                if(d.First!=Order.Gone&&(d.OnlyAfter<0||Ready(d.OnlyAfter)))Tell(k,new Command{Actor=k,Order=d.First,Place=d.Place,Way=-1,Pace=1});
            }
            Enter(0);In.Used();Draw();return true;
        }
        /// <summary>From the last checkpoint, with everything as it was there.</summary>
        public bool Retry(){
            if(State!=State.Stopped)return false;State=State.Running;Why="";
            StepIndex=snap.Step;stepTime=snap.StepTime;Seconds=snap.Seconds;timer=snap.Timer;loaded=snap.Loaded;cargo=loaded?MathF.Max(snap.Cargo,.5f):snap.Cargo;got=snap.Got;gotCount=snap.GotCount;Hits=snap.Hits;Sky=snap.Sky;late=timer>=0&&timer<30;
            ClearHolds();talkCount=0;talkLeft=0;hitRest=0;lineAt=0;var lines=Now.Steps[StepIndex].Lines;while(lineAt<lines.Length&&(lines[lineAt].After<0||lines[lineAt].After<stepTime))lineAt++;
            if(Resumed)Heist29Begin(seed);
            Heist29Enter(Now.Steps[StepIndex],true);
            Put(new Event{Kind=EventKind.Clock,Clock=snap.Clock});In.Clock=snap.Clock;
            for(int k=0;k<CastCount;k++){
                if(Cast[k].Order!=Order.Gone&&snap.Cast[k].Order==Order.Gone)Put(new Event{Kind=EventKind.Release,A=k,X=In.Actors[k].X,Y=In.Actors[k].Y});
                Cast[k]=snap.Cast[k];Cast[k].Serial=++serial;var t=Cast[k];In.Actors[k]=new Seen{Here=false,Aboard=snap.Aboard[k],X=t.X,Y=t.Y,Heading=t.Heading};fresh[k]=true;
                if(t.Order!=Order.Gone)Put(new Event{Kind=EventKind.PutActor,A=k,B=snap.Aboard[k]?1:0,X=t.X,Y=t.Y,Heading=t.Heading});
            }
            Put(new Event{Kind=EventKind.PutPlayer,A=snap.Vehicle,B=snap.Car,C=snap.Driving?1:0,X=snap.X,Y=snap.Y,Heading=snap.Heading});
            In.X=snap.X;In.Y=snap.Y;In.Heading=snap.Heading;In.Vehicle=snap.Vehicle;In.Car=snap.Car;In.Driving=snap.Driving;In.Speed=In.Lean=0;
            GoalText=texts[Now.Steps[StepIndex].Goal];Put(new Event{Kind=EventKind.Goal,A=StepIndex,Text=GoalText});if(!Resumed)Speak(Bark.Again);Resumed=false;In.Used();Draw();return true;
        }
        /// <summary>Ends it from any state, without reward.</summary>
        public bool Quit(){if(State==State.Idle)return false;int i=Now.Index;Clean();Put(new Event{Kind=EventKind.Quit,A=i,Text=Book.Activities[i].Texts[Book.Activities[i].Title]});return true;}
        /// <summary>The game let time pass at once, for example by skipping a ride. Timers and food go on.</summary>
        public void Skip(float seconds){if(State!=State.Running||!(seconds>0))return;seconds=MathF.Min(seconds,3600);if(StepIndex>0)Seconds+=seconds;stepTime+=seconds;if(timer>0)timer=MathF.Max(0,timer-seconds);if(loaded)cargo=MathF.Max(0,cargo-Now.Cargo.Cooling*seconds/60);}
        public bool Take(out Event e){if(eventCount==0){e=default;return false;}e=events[eventAt];events[eventAt]=default;eventAt=(eventAt+1)%Queue;eventCount--;return true;}
        public int PlaceOf(int slot)=>picked[slot];
        public static bool Perched(Order o)=>o==Order.Roof||o==Order.Hood||o==Order.Bed;
        // The police have been set on the player by this step or one before it.
        bool Hot(){for(int i=StepIndex;i>=0;i--)if(Now.Steps[i].Wanted>=0)return WantedNow(Now.Steps[i])>0;return false;}

        // ---- the heists ----
        byte look;int posted,shouts,catches;float hush=-1;
        uint heist29Seed;
        readonly float[] heist29Times=new float[8];
        int heist29Next,heist29Strikes;
        bool heist29Distractible,heist29Caught;
#if AMHERST_TESTS
        bool testSet;byte testLook;int testPosted,testShouts;float testHush;
        /// <summary>Go to this step of the running activity.</summary>
        public void TestEnter(int step){
            if(State!=State.Running||step<0||step>=Now.Steps.Length)return;
            testSet=false;Enter(step,true);Draw();
        }
        /// <summary>Overrides Look, Posted, Shouts and Hush until the next TestEnter.</summary>
        public void TestSet(byte look,int posted,int shouts,float hush){testSet=true;testLook=look;testPosted=posted;testShouts=shouts;testHush=hush;}
#endif
        /// <summary>A job with a plan, done and not yet used up.</summary>
        public bool Ready(int activity)=>activity>=0&&activity<Times.Length&&Times[activity]>0&&(Book.Activities[activity].Plan<0||When[activity]>=0);
        /// <summary>Is the step passed over in this run?</summary>
        public bool Skips(int step){
            if(Now==null||step<0||step>=Now.Steps.Length)return false;
            var s=Now.Steps[step];
            return s.Only>=0&&!Ready(s.Only)||s.Unless>=0&&Ready(s.Unless);
        }
        /// <summary>0 nobody looks, 1 somebody is turning, 2 looking.</summary>
        public byte Look{get{
#if AMHERST_TESTS
            if(testSet)return testLook;
#endif
            return look;}}
        /// <summary>The actor who turns in this step, or -1.</summary>
        public int LookBy=>State!=State.Idle&&Now.Steps[StepIndex].Looks!=null?Now.Steps[StepIndex].Looks.By:-1;
        /// <summary>Bit 0 the left side, bit 1 the right: held by a player.</summary>
        public int Posted{get{
#if AMHERST_TESTS
            if(testSet)return testPosted;
#endif
            return posted;}}
        /// <summary>Goes up by one with every shout of this run.</summary>
        public int Shouts{get{
#if AMHERST_TESTS
            if(testSet)return testShouts;
#endif
            return shouts;}}
        /// <summary>The same for being caught.</summary>
        public int Catches=>catches;
        /// <summary>Seconds to the next shout, -1 when the step has none.</summary>
        public float Hush{get{
#if AMHERST_TESTS
            if(testSet)return testHush;
#endif
            return hush;}}
        public int WantedNow(Step s)=>Ready(s.WantedIf)?s.WantedThen:s.Wanted;
        /// <summary>Where a player stands to hold a side of a thing: side 0 left, 1 right, seen along its heading.</summary>
        public void Side(int actor,int side,out float x,out float y){
            var v=In.Actors[actor];var t=Cast[actor];float a=(v.Here?v.Heading:t.Heading)*(MathF.PI/180),d=side==0?-Condition.PostSide:Condition.PostSide;
            x=(v.Here?v.X:t.X)+d*MathF.Cos(a);y=(v.Here?v.Y:t.Y)+d*MathF.Sin(a);
        }
        /// <summary>The game asks for a bark: Through, Round, Shortcut.</summary>
        public void Remark(Bark b){
            if(State!=State.Running||b<Bark.Look||b>Bark.Shortcut)return;
            int i=(int)b;var lines=Now.Barks[i];
            for(int n=0;n<lines.Length;n++){
                var l=lines[barkAt[i]];barkAt[i]=(barkAt[i]+1)%lines.Length;
                if(!Heist29Audible(l))continue;
                string t=texts[l.Text];talkLeft=Reading(t);
                Put(new Event{Kind=EventKind.Say,Text=t,Who=Book.People[l.Who].Name,Seconds=talkLeft});
                return;
            }
        }
        void Heist29Begin(uint random){
            heist29Seed=random;shouts=catches=0;
            for(int i=(int)Bark.Look;i<Book.BarkCount;i++){
                int n=Now.Barks[i].Length;
                if(n>0)barkAt[i]=(int)(Next(ref heist29Seed)%(uint)n);
            }
        }
        void Heist29Enter(Step s,bool retry=false){
            look=0;posted=heist29Next=heist29Strikes=0;heist29Distractible=heist29Caught=false;
            if(s.Shout==null)hush=-1;
            else if(retry||hush<0)hush=s.Shout.Every;
            var d=s.Looks;
            if(d!=null)for(int i=0;i<d.Times.Length;i++)
                heist29Times[i]=d.Times[i]+d.Vary*(Next(ref heist29Seed)*(2f/uint.MaxValue)-1);
        }
        bool Heist29Near(int actor,float radius){
            if(Cast[actor].Order==Order.Gone)return false;
            var v=In.Actors[actor];float x=v.Here?v.X:Cast[actor].X,y=v.Here?v.Y:Cast[actor].Y;
            foreach(var m in In.Mates)if(m.Here&&m.Foot){
                float dx=x-m.X,dy=y-m.Y;
                if(dx*dx+dy*dy<=radius*radius)return true;
            }
            return false;
        }
        void Heist29Look(LookDef d,Condition[] needs){
            while(heist29Next<d.Times.Length){
                float elapsed=stepTime-heist29Times[heist29Next];
                if(elapsed<0)return;
                if(look==0){
                    if(heist29Distractible&&Heist29Near(d.By,LookDef.Friend)){
                        heist29Distractible=false;heist29Next++;continue;
                    }
                    heist29Distractible=true;heist29Caught=false;look=1;Remark(Bark.Look);
                }
                if(elapsed>=LookDef.Turning+LookDef.Looking){look=0;heist29Next++;continue;}
                if(elapsed<LookDef.Turning)return;
                look=2;
                if(!heist29Caught&&Heist29Near(d.At,LookDef.Reach)){
                    heist29Caught=true;catches++;Remark(Bark.Caught);
                    for(int i=0;i<needs.Length;i++)if(needs[i].Is==Is.Posts&&!met[i])
                        needHold[i]=MathF.Max(0,needHold[i]-LookDef.Drop);
                    if(++heist29Strikes>=LookDef.Most)Fail(texts[d.Text]);
                }
                return;
            }
        }
        bool Heist29Posts(Condition c,int i,float dt){
            posted=0;int people=0,overlap=0;
            Side(c.Actor,0,out float lx,out float ly);Side(c.Actor,1,out float rx,out float ry);
            const float radius2=Condition.PostRadius*Condition.PostRadius;
            if(Cast[c.Actor].Order!=Order.Gone)foreach(var m in In.Mates)if(m.Here&&m.Foot){
                float left=(m.X-lx)*(m.X-lx)+(m.Y-ly)*(m.Y-ly),right=(m.X-rx)*(m.X-rx)+(m.Y-ry)*(m.Y-ry);
                if(!(left<=radius2||right<=radius2))continue;
                people++;
                if(left<=radius2&&right<=radius2)overlap=left<=right?1:2;
                else posted|=left<=radius2?1:2;
            }
            // Assign ambiguous players last so host and guest order makes no difference.
            if(overlap!=0)posted=people>1?3:overlap;
            if(!met[i]&&people>0&&look!=2)needHold[i]+=dt*(people>1?c.Together:1);
            Holding=MathF.Max(Holding,MathF.Min(1,needHold[i]/c.Hold));
            return met[i]=needHold[i]>=c.Hold;
        }
        void Heist29Shout(ShoutDef d,float dt){
            if(In.Paid>0){hush+=In.Paid*ShoutDef.Quiet;Remark(Bark.Paid);}
            hush-=dt;
            if(hush<=0){hush+=d.Every;shouts++;Remark(Bark.Shout);}
        }

        // ---- each step ----
        public void Step(float dt){
            if(!(dt>0))dt=0;if(dt>.25f)dt=.25f;
            Mend();Talk(dt);
            if(In.QuietCalls46&&(In.HoldCalls36||State!=State.Idle))quiet=240;
            if(State==State.Running)Run(dt);else if(State==State.Idle)Wait(dt);
            In.Used();
        }
        /// <summary>Whatever the game reports, nothing that is not a number gets any further.</summary>
        void Mend(){
            if(Bad(In.X)||Bad(In.Y)){In.X=snap.X;In.Y=snap.Y;}if(Bad(In.Heading))In.Heading=0;if(Bad(In.Speed))In.Speed=0;if(Bad(In.Lean))In.Lean=0;if(Bad(In.Hit))In.Hit=0;In.Speed=MathF.Abs(In.Speed);if(double.IsNaN(In.Clock)||double.IsInfinity(In.Clock))In.Clock=snap.Clock;
            if(In.Vehicle<0||In.Vehicle>=Book.Vehicles.Length)In.Vehicle=-1;if(In.Vehicle<0||In.Car<0||In.Car>=CastCount)In.Car=-1;if(In.Weather<0||In.Weather>=Book.Skies.Length)In.Weather=0;
            for(int k=0;k<CastCount;k++){ref var v=ref In.Actors[k];if(Bad(v.X)||Bad(v.Y)){v.X=Cast[k].X;v.Y=Cast[k].Y;}if(Bad(v.Heading))v.Heading=0;}
        }
        static bool Bad(float v)=>float.IsNaN(v)||float.IsInfinity(v);
        void Wait(float dt){
            if(!In.QuietCalls46||!In.HoldCalls36)quiet-=dt;
            second-=dt;
            // The first phone offer follows the seat change on this step.
            if(second>0&&(In.Request46<0||In.HoldCalls36||Offered[In.Request46]))return;
            second=1;Reach=-1;float near=float.MaxValue;int ask=-1;
            for(int i=0;i<Open.Length;i++){
                var a=Book.Activities[i];Open[i]=CanStart(i);Here[i]=Open[i]&&(a.From<0||HourIn(Hour,a.From,a.To))&&(a.OfferWeather>>In.Weather&1)!=0;
                if(Open[i]&&!Here[i]&&quiet<=(In.QuietCalls46?0:-240)&&a.OfferPlace<0&&!Offered[i]&&ask<0)ask=i;                 // four quiet minutes: ask even if it is not the hour; Start moves the clock
                if(!Here[i])continue;
                if(a.OfferPlace>=0){float d=Far(Book.Places[a.OfferPlace].X,Book.Places[a.OfferPlace].Y);if(d<(In.Vehicle<0?4:10)&&In.Speed<1.5f&&d<near){near=d;Reach=i;}}
                else if(!Offered[i]&&ask<0)ask=i;
            }
            if(In.Request46>=0){
                int i=In.Request46;
                ask=Open[i]&&!Offered[i]&&Book.Activities[i].OfferPlace<0?i:-1;
            }
            if(ask>=0&&(In.Request46>=0||quiet<=0)&&!In.HoldCalls36){var a=Book.Activities[ask];Offered[ask]=true;quiet=In.QuietCalls46?240:150;Put(new Event{Kind=EventKind.Message,A=ask,Text=a.Texts[a.Message],Who=Book.People[a.Giver].Name});}
        }
        void Run(float dt){
            var a=Now;var s=a.Steps[StepIndex];dtNow=dt;stepTime+=dt;if(StepIndex>0)Seconds+=dt;for(int i=0;i<Book.BarkCount;i++)barkRest[i]=MathF.Max(0,barkRest[i]-dt);
            // the ride so far
            hitRest=MathF.Max(0,hitRest-dt);if(In.Hit>1.5f&&hitRest<=0){Hits++;hitRest=1;Speak(Bark.Hit);}
            if(loaded){
                var c=a.Cargo;float loss=c.Cooling*dt/60;if(In.Hit>c.BumpFrom)loss+=(In.Hit-c.BumpFrom)*c.BumpCost;
                if(In.Lean>c.LeanFrom){loss+=(In.Lean-c.LeanFrom)*c.LeanCost*dt;Speak(Bark.Lean);}cargo=MathF.Max(0,cargo-loss);
            }
            if(In.Fell)Speak(Bark.Fell);
            if(In.Busted&&Hot()){Fail("Busted. The mission went to the station with you.");return;}
            if(timer>0){timer=MathF.Max(0,timer-dt);if(timer<30&&!late){late=true;Speak(Bark.Late);}}
            while(lineAt<s.Lines.Length&&s.Lines[lineAt].After<=stepTime)Enqueue(s.Lines[lineAt++]);
            if(s.Looks!=null){Heist29Look(s.Looks,s.Need);if(State!=State.Running)return;}
            if(s.Shout!=null)Heist29Shout(s.Shout,dt);
            // is the step done?
            bool all=true;Missing=-1;Question=null;Holding=0;Count=Of=0;
            for(int i=0;i<s.Need.Length;i++){
                var c=s.Need[i];bool ok;
                if(c.Is==Is.Posts)ok=Heist29Posts(c,i,dt);
                else if(c.OneShot)ok=met[i]=met[i]||Once(c);
                else if(!(True(c)^c.Not)){needHold[i]=0;ok=false;if(Missing<0&&(c.Is==Is.In||c.Is==Is.Drive||c.Is==Is.Foot))Missing=(int)c.Is;}
                else{if(needHold[i]<c.Hold)needHold[i]+=dt;ok=needHold[i]>=c.Hold;if(c.Hold>0)Holding=MathF.Max(Holding,MathF.Min(1,needHold[i]/c.Hold));}
                all&=ok;
            }
            for(int k=0;k<CastCount;k++)if(In.Actors[k].Here)fresh[k]=false;
            if(all){if(StepIndex+1<a.Steps.Length)Enter(StepIndex+1);else{Finish();return;}Draw();return;}
            // or lost?
            Warn=0;WarnText="";
            for(int k=0;k<CastCount;k++)if(In.Actors[k].Here&&In.Actors[k].Down&&Cast[k].Order!=Order.Gone&&a.Actors[k].Is!=Stuff.Thing){Fail(texts[a.Actors[k].Is==Stuff.Person?a.HurtText:a.WreckText]);return;}
            if(timer==0){Fail(texts[s.Looks?.Text??a.TimerText]);return;}
            if(Lost(a.Always,alwaysHold,dt)||Lost(s.Fail,failHold,dt))return;
            if(look!=0){
                float elapsed=stepTime-heist29Times[heist29Next];
                Warn=look==1?elapsed/LookDef.Turning:1-(elapsed-LookDef.Turning)/LookDef.Looking;
                Warn=MathF.Max(.001f,Warn);WarnText=texts[look==1?s.Looks.Warn:s.Looks.Watch];
            }else if(hush>=0&&hush<=ShoutDef.Soon){
                Warn=MathF.Max(.001f,1-hush/ShoutDef.Soon);WarnText=texts[s.Shout.Warn];
            }
            Draw();
        }
        bool Lost(Condition[] ways,float[] hold,float dt){
            for(int i=0;i<ways.Length;i++){
                var c=ways[i];if(StepIndex<c.Since)continue;if(!(True(c)^c.Not)){hold[i]=MathF.Max(0,hold[i]-2*dt);continue;}
                hold[i]+=dt;if(hold[i]>=c.Hold){Fail(texts[c.Text]);return true;}
                if(c.Hold>0&&hold[i]/c.Hold>Warn){Warn=hold[i]/c.Hold;WarnText=c.Warn>=0?texts[c.Warn]:"";}
            }
            return false;
        }
        float Far(float x,float y){float dx=In.X-x,dy=In.Y-y;return MathF.Sqrt(dx*dx+dy*dy);}
        int Spot(int place)=>place>=0?place:place==int.MinValue?-1:picked[-1-place];
        float ToActor(int k){if(Cast[k].Order==Order.Gone)return float.MaxValue;var v=In.Actors[k];if(!v.Here)return Far(Cast[k].X,Cast[k].Y);return v.Aboard&&In.Vehicle>=0?0:Far(v.X,v.Y);}
        bool True(Condition c){
            switch(c.Is){
                case Is.At:{var p=Book.Places[Spot(c.Place)];return Far(p.StandX,p.StandY)<=c.Radius&&(!c.Stop||In.Speed<.6f);}
                case Is.Away:{var p=Book.Places[Spot(c.Place)];return Far(p.StandX,p.StandY)>c.Radius;}
                case Is.Time:return (c.Total?Seconds:stepTime)>=c.Min;
                case Is.Speed:return In.Speed>=c.Min&&In.Speed<=c.Max;
                case Is.Lean:return In.Lean>=c.Min&&In.Lean<=c.Max;
                case Is.In:return In.Vehicle>=0&&In.Car==c.Actor;
                case Is.Drive:return In.Vehicle>=0&&In.Driving&&(c.Types>>In.Vehicle&1)!=0;
                case Is.Foot:return In.Vehicle<0;
                case Is.Near:{float d=ToActor(c.Actor);return d>=c.Min&&d<=c.Max;}
                case Is.Arrived:return In.Actors[c.Actor].Here&&In.Actors[c.Actor].Arrived;
                case Is.Aboard:return In.Actors[c.Actor].Here&&In.Actors[c.Actor].Aboard&&In.Vehicle>=0;
                case Is.Cargo:return cargo<c.Max&&cargo>=c.Min;
                case Is.Hits:return Hits>=c.Count;
                case Is.Wanted:return In.Wanted>=c.Min&&In.Wanted<=c.Max;
                case Is.Weather:return (c.Weather>>In.Weather&1)!=0;
                case Is.Hour:return HourIn(Hour,c.Min,c.Max);
                case Is.Heard:return lineAt>=Now.Steps[StepIndex].Lines.Length&&talkCount==0&&talkLeft<=0;
            }
            return false;
        }
        bool InPicture(float x,float y){float a=MathF.Atan2(x-In.X,In.Y-y)*(180/MathF.PI)-In.ShotHeading;a-=360*MathF.Floor((a+180)/360);return MathF.Abs(a)<=In.ShotWidth*.4f;}
        int travel126Driver;
        // A stop or landing counts only while this player meets every travel requirement.
        bool Travel126Ready(){
            foreach(var need in Now.Steps[StepIndex].Need){
                if(need.Is is not (Is.In or Is.Drive or Is.Foot or Is.Aboard))continue;
                bool ok=True(need);
                if(need.Is==Is.In&&!In.Driving)ok=false;
                if(need.Is==Is.Aboard&&(In.Travel126OtherCarriers&(1<<need.Actor))!=0)ok=false;
                if(ok==need.Not)return false;
            }
            return true;
        }
        internal bool Landing126Fits(Condition c,float time,float x,float y){
            if(time<c.Min)return false;
            if(c.Place==int.MinValue)return true;
            var p=Book.Places[Spot(c.Place)];
            float dx=x-p.StandX,dy=y-p.StandY;
            return dx*dx+dy*dy<=c.Radius*c.Radius;
        }
        bool Once(Condition c){
            switch(c.Is){
                case Is.Air:return Landing126Fits(c,In.Air,In.X,In.Y)&&Travel126Ready();
                case Is.Talk:return In.Talk==c.Actor&&ToActor(c.Actor)<=4;
                case Is.Photo:
                    if(!In.Shot)return false;
                    if(c.Actor>=0){float d=ToActor(c.Actor);return d<=c.Radius&&(In.Actors[c.Actor].Here?InPicture(In.Actors[c.Actor].X,In.Actors[c.Actor].Y):InPicture(Cast[c.Actor].X,Cast[c.Actor].Y));}
                    return Sees(Spot(c.Place));
                case Is.Answer:
                    Question=c;if(In.Answer<0||In.Answer>=c.Options.Length)return false;
                    if(c.Right>=0&&In.Answer!=c.Right){Put(new Event{Kind=EventKind.Wrong,A=In.Answer});barkRest[(int)Bark.Wrong]=0;Speak(Bark.Wrong);return false;}
                    Question=null;return true;
                case Is.Collect:case Is.Search:{
                    int at=-1;
                    if(c.Is==Is.Collect&&!Travel126Ready()){
                        placeNow=-1;placeHold=0;Count=gotCount;Of=c.Count;return false;
                    }
                    if(c.Ordered){if(gotCount<c.Places.Length&&Reached(c,gotCount))at=gotCount;}
                    else for(int i=0;i<c.Places.Length&&at<0;i++)if((got>>i&1)==0&&Reached(c,i))at=i;
                    if(at!=placeNow||travel126Driver!=In.Travel126Driver){
                        placeNow=at;placeHold=0;travel126Driver=In.Travel126Driver;
                    }
                    if(at>=0){
                        if(c.Hold>0)Holding=MathF.Max(Holding,MathF.Min(1,placeHold/c.Hold));
                        if(placeHold>=c.Hold){
                            got|=1u<<at;gotCount++;placeNow=-1;placeHold=0;int place=Spot(c.Places[at]);
                            if(c.Is==Is.Search){if(place==Spot(c.Place))return true;Put(new Event{Kind=EventKind.Wrong,A=place});barkRest[(int)Bark.Wrong]=0;Speak(Bark.Wrong);if(gotCount>=c.Places.Length)got=0;}
                            else{Put(new Event{Kind=EventKind.Found,A=place,B=gotCount,C=c.Count});if(gotCount<c.Count)Speak(Bark.Found);if(c.Keep&&gotCount<c.Count)Remember(true);}
                        }else placeHold+=dtNow;
                    }
                    if(c.Is==Is.Collect){Count=gotCount;Of=c.Count;return gotCount>=c.Count;}
                    return false;
                }
            }
            return false;
        }
        bool Sees(int place){var p=Book.Places[place];return Far(p.StandX,p.StandY)<=p.Room&&InPicture(p.X,p.Y);}
        bool Reached(Condition c,int i){int k=Spot(c.Places[i]);if(c.Photo)return In.Shot&&Sees(k);var p=Book.Places[k];return Far(p.StandX,p.StandY)<=c.Radius&&(!c.Stop||In.Speed<.6f);}

        // ---- changes ----
        static uint Next(ref uint r){r^=r<<13;r^=r>>17;r^=r<<5;return r;}
        void Words(Activity a){
            texts=(string[])a.Texts.Clone();if(a.PickCount==0)return;
            for(int i=0;i<texts.Length;i++)foreach(var p in a.Picks)for(int n=0;n<p.Count;n++){string label=Book.Places[picked[p.First+n]].Label;texts[i]=texts[i].Replace("{"+p.Id+"."+(n+1)+"}",label);if(n==0)texts[i]=texts[i].Replace("{"+p.Id+"}",label);}
        }
        void ClearHolds(bool all=true){if(all)Array.Clear(alwaysHold,0,alwaysHold.Length);Array.Clear(needHold,0,needHold.Length);Array.Clear(failHold,0,failHold.Length);Array.Clear(met,0,met.Length);placeHold=0;placeNow=-1;Warn=0;WarnText="";Holding=0;Question=null;Missing=-1;}
        void Enter(int i,bool force=false){
            if(!force)while(Skips(i))i++; // the last step is never conditional
            StepIndex=i;stepTime=0;got=0;gotCount=0;lineAt=0;Count=Of=0;ClearHolds(false);var s=Now.Steps[i];
            Heist29Enter(s);
            if(s.Cargo!=0)loaded=s.Cargo>0;if(s.Timer>=0){timer=s.Timer>0?s.Timer:-1;late=timer>=0&&timer<30;}if(s.Weather>=0)Sky=s.Weather;
            for(int k=0;k<s.Commands.Length;k++){var c=s.Commands[k];int only=Now.Actors[c.Actor].OnlyAfter;if(only<0||Ready(only))Tell(c.Actor,c);}
            GoalText=texts[s.Goal];Put(new Event{Kind=EventKind.Goal,A=i,Text=GoalText});
            while(lineAt<s.Lines.Length&&s.Lines[lineAt].After<0)Enqueue(s.Lines[lineAt++]);
            if(s.Checkpoint){Remember(false);if(i>0)Put(new Event{Kind=EventKind.Checkpoint,A=i});}
        }
        /// <summary>Vehicles stand on the place itself, people and things of a street on the kerb beside it; several at one place stand in a row.</summary>
        void Settle(int k,int place,ref Told t){
            var p=Book.Places[place];float a=p.Heading*(MathF.PI/180),x=p.X,y=p.Y;if(p.Kind=="road"&&Now.Actors[k].Is!=Stuff.Vehicle){x+=Kerb*MathF.Cos(a);y+=Kerb*MathF.Sin(a);}
            for(int n=0;n<Book.MaxActors;n++){
                float along=(n%2==0?-1:1)*((n+1)/2)*1.4f;t.X=x+along*MathF.Sin(a);t.Y=y-along*MathF.Cos(a);t.Heading=p.Heading;bool free=true;
                for(int j=0;j<CastCount&&free;j++)if(j!=k&&(Cast[j].Order==Order.Stand)){float dx=Cast[j].X-t.X,dy=Cast[j].Y-t.Y;free=dx*dx+dy*dy>1;}
                if(free)return;
            }
        }
        public const float Kerb=3.2f;
        void Tell(int k,Command c){
            ref var t=ref Cast[k];bool born=t.Order==Order.Gone;int spot=Spot(c.Place);var v=In.Actors[k];
            if(c.Order==Order.Gone){if(!born)Put(new Event{Kind=EventKind.Release,A=k,X=v.Here?v.X:t.X,Y=v.Here?v.Y:t.Y});t=new Told{Order=Order.Gone,Place=-1,Way=-1,Pace=1,Serial=++serial};fresh[k]=false;return;}
            if(!born&&v.Here){t.X=v.X;t.Y=v.Y;t.Heading=v.Heading;}
            if(born){                                                                      // appears at the place of the order, the start of its way, or its own place
                int at=c.Order==Order.Stand&&spot>=0?spot:Spot(Now.Actors[k].Place);
                if(c.Order==Order.Walk&&c.Way>=0){t.X=Book.Ways[c.Way].Points[0];t.Y=Book.Ways[c.Way].Points[1];}else if(at>=0)Settle(k,at,ref t);else{t.X=In.X;t.Y=In.Y;}
                fresh[k]=true;In.Actors[k]=default;
            }else if(c.Order==Order.Stand&&spot>=0)Settle(k,spot,ref t);
            In.Actors[k].Arrived=false;t.Order=c.Order;t.Place=spot;t.Way=c.Way;t.Pace=c.Pace;t.Serial=++serial;
        }
        void Remember(bool midway){
            snap.Step=StepIndex;snap.StepTime=midway?stepTime:0;snap.Seconds=Seconds;snap.Timer=timer;snap.Cargo=cargo;snap.Loaded=loaded;snap.Got=got;snap.GotCount=gotCount;snap.Hits=Hits;snap.Sky=Sky;snap.Clock=In.Clock;
            snap.X=In.X;snap.Y=In.Y;snap.Heading=In.Heading;snap.Vehicle=In.Vehicle;snap.Car=In.Car;snap.Driving=In.Driving;
            for(int k=0;k<CastCount;k++){
                var t=Cast[k];var v=In.Actors[k];snap.Aboard[k]=v.Here&&v.Aboard&&(t.Order==Order.Ride||Perched(t.Order));
                if(!fresh[k]&&v.Here&&(t.Order!=Order.Stand||t.Place<0||Now.Actors[k].Is==Stuff.Vehicle)){t.X=v.X;t.Y=v.Y;t.Heading=v.Heading;}snap.Cast[k]=t;
            }
            if(midway)Put(new Event{Kind=EventKind.Checkpoint,A=StepIndex});
        }
        void Fail(string why){
            look=0;posted=0;hush=-1;
            State=State.Stopped;Why=why;Fails++;MarkerCount=0;Question=null;Warn=0;WarnText="";Holding=0;Missing=-1;talkCount=0;talkLeft=0;
            Put(new Event{Kind=EventKind.Failed,A=Now.Index,B=StepIndex,Text=why});
        }
        void Finish(){
            var a=Now;int i=a.Index,stars=1;for(int k=0;k<2;k++){var b=a.Bonus[k];if((b.Seconds<0||Seconds<=b.Seconds)&&(b.Cargo<0||cargo>=b.Cargo)&&(b.Hits<0||Hits<=b.Hits)&&(b.Fails<0||Fails<=b.Fails)){stars++;Put(new Event{Kind=EventKind.Star,A=k,Text=texts[b.Text]});}}
            int cash=a.Cash+(int)MathF.Round(a.Tip*cargo)+(Times[i]==0?a.FirstPay:0);Cash+=cash;Last=new Result{Activity=i,Stars=stars,Cash=cash,Fails=Fails,Hits=Hits,Seconds=Seconds,Cargo=a.Cargo!=null?cargo:-1};
            Times[i]++;Stars[i]=Math.Max(Stars[i],stars);Best[i]=Best[i]<=0?Seconds:MathF.Min(Best[i],Seconds);When[i]=In.Clock;var ending=a.Ending;
            Put(new Event{Kind=EventKind.Done,A=i,B=stars,C=Times[i],Seconds=Seconds,Text=texts[a.Title]});if(cash>0)Put(new Event{Kind=EventKind.Cash,A=cash});
            for(int k=0;k<a.Unlock.Length;k++)if(!unlocked.Contains(a.Unlock[k])){unlocked.Add(a.Unlock[k]);Put(new Event{Kind=EventKind.Unlock,Text=a.Unlock[k]});}
            for(int k=0;k<ending.Length;k++)Enqueue(ending[k]);
            for(int k=0;k<Times.Length;k++)if(Book.Activities[k].Plan==i&&Ready(k))When[k]=-1;
            Clean(true);
        }
        static readonly string[] none=new string[0];
        internal bool Speaking46=>talkCount>0||talkLeft>0;
        // For test pictures: nobody rings for so long.
        public void Still(float seconds){quiet=MathF.Max(quiet,seconds);}
        void Clean(bool talkOn=false){
            Heist29Clear();
            for(int k=0;k<CastCount;k++){var t=Cast[k];if(t.Order!=Order.Gone){var v=In.Actors[k];Put(new Event{Kind=EventKind.Release,A=k,X=v.Here?v.X:t.X,Y=v.Here?v.Y:t.Y});}Cast[k]=default;In.Actors[k]=default;fresh[k]=false;}
            CastCount=0;State=State.Idle;Now=null;StepIndex=-1;GoalText=Why="";Resumed=false;TimeLeft=timer=-1;Cargo=-1;cargo=1;loaded=false;Sky=-1;Hits=Fails=0;Seconds=stepTime=0;Count=Of=0;MarkerCount=0;got=0;gotCount=0;lineAt=0;late=false;ClearHolds();
            if(!talkOn){talkCount=0;talkLeft=0;}texts=none;quiet=MathF.Max(quiet,60);second=0;
        }
        // ---- words ----
        void Put(Event e){if(eventCount==Queue){EventsLost++;eventAt=(eventAt+1)%Queue;eventCount--;}events[(eventAt+eventCount)%Queue]=e;eventCount++;}
        void Heist29Clear(){
            look=0;posted=shouts=catches=0;hush=-1;
#if AMHERST_TESTS
            testSet=false;
#endif
        }
        bool Heist29Audible(Line l)=>(l.OnlyAfter<0||Ready(l.OnlyAfter))&&!Ready(l.OnlyBefore);
        void Enqueue(Line l){
            if(!Heist29Audible(l))return;if(talkCount==TalkQueue){LinesDropped++;return;}
            int k=(talkAt+talkCount)%TalkQueue;talkText[k]=texts[l.Text];talkWho[k]=Book.People[l.Who].Name;talkCount++;
        }
        void Speak(Bark b){int i=(int)b;var l=Now.Barks[i];if(l.Length==0||barkRest[i]>0||talkCount>2)return;barkRest[i]=9;Enqueue(l[barkAt[i]++%l.Length]);}
        void Talk(float dt){
            if(State==State.Stopped)return;if(talkLeft>0)talkLeft-=dt;if(talkLeft>0||talkCount==0)return;
            string t=talkText[talkAt];talkLeft=Reading(t);Put(new Event{Kind=EventKind.Say,Text=t,Who=talkWho[talkAt],Seconds=talkLeft});talkText[talkAt]=talkWho[talkAt]=null;talkAt=(talkAt+1)%TalkQueue;talkCount--;
        }
        public static float Reading(string t){
            // Give short replies a beat and leave time to read long names.
            int words=0,pauses=0;
            bool space=true;
            foreach(char c in t){
                bool gap=char.IsWhiteSpace(c);
                if(space&&!gap)words++;
                space=gap;
                if(c is ',' or '.' or '?' or '!' or ';' or ':')pauses++;
            }
            return MathF.Min(11.5f,MathF.Max(1.65f,.85f+MathF.Max(words*.31f,t.Length/16f)+MathF.Min(5,pauses)*.12f));
        }
        // ---- markers ----
        void Add(Mark kind,float x,float y,float r,int place,int actor){if(MarkerCount<Markers.Length)Markers[MarkerCount++]=new Marker{Kind=kind,X=x,Y=y,Radius=r,Place=place,Actor=actor};}
        void Mind(int k,Mark kind){var v=In.Actors[k];if(Cast[k].Order!=Order.Gone&&!(v.Here&&v.Aboard))Add(kind,v.Here?v.X:Cast[k].X,v.Here?v.Y:Cast[k].Y,3,-1,k);}
        void Spots(Condition c,int i,Mark kind){int k=Spot(c.Places[i]);var p=Book.Places[k];Add(kind,p.StandX,p.StandY,c.Photo?p.Room:c.Radius,k,-1);}
        void Draw(){
            MarkerCount=0;TimeLeft=timer>=0?timer:-1;Cargo=loaded?cargo:-1;var need=Now.Steps[StepIndex].Need;
            for(int i=0;i<need.Length;i++){
                var c=need[i];if(met[i]||c.Not||c.Hint>=0&&stepTime<c.Hint)continue;
                switch(c.Is){
                    case Is.Posts:
                        for(int side=0;side<2;side++)if((Posted&(1<<side))==0){
                            Side(c.Actor,side,out float x,out float y);Add(Mark.Go,x,y,Condition.PostRadius,-1,c.Actor);
                        }
                        break;
                    case Is.At:{int k=Spot(c.Place);var p=Book.Places[k];Add(c.Stop?Mark.Stop:Mark.Go,p.StandX,p.StandY,c.Radius,k,-1);break;}
                    case Is.Air:if(c.Place!=int.MinValue){int k=Spot(c.Place);var p=Book.Places[k];Add(Mark.Go,p.StandX,p.StandY,6,k,-1);}break;
                    case Is.In:if(In.Car!=c.Actor)Mind(c.Actor,Mark.Vehicle);break;
                    case Is.Near:case Is.Talk:case Is.Aboard:case Is.Arrived:Mind(c.Actor,Now.Actors[c.Actor].Is==Stuff.Vehicle?Mark.Vehicle:Mark.Person);break;
                    case Is.Photo:if(c.Actor>=0)Mind(c.Actor,Mark.Photo);else{int k=Spot(c.Place);var p=Book.Places[k];Add(Mark.Photo,p.StandX,p.StandY,p.Room,k,-1);}break;
                    case Is.Collect:
                        if(c.Ordered){if(gotCount<c.Places.Length)Spots(c,gotCount,c.Photo?Mark.Photo:Mark.Go);if(gotCount+1<c.Places.Length)Spots(c,gotCount+1,Mark.Next);}
                        else for(int k=0;k<c.Places.Length;k++)if((got>>k&1)==0)Spots(c,k,c.Photo?Mark.Photo:c.Stop?Mark.Stop:Mark.Go);break;
                    case Is.Search:for(int k=0;k<c.Places.Length;k++)if((got>>k&1)==0)Spots(c,k,Mark.Search);break;
                }
            }
        }
    }
}
