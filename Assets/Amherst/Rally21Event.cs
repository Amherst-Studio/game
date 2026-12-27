using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// The rally events: a start arch in the open world, one card, lights, clock, gates, put-back, finish, stars, money,
// prizes, rivals' times and saving. Notes, ghost, HUD and probe are in their own files. Off with -norally21.
//
// Hooks in older files, one line each: Homecoming.cs (Pedals21), Phone14.cs (Mask21), Radar15.cs (Icons21),
// Hooks.cs (Map21), Side15.cs (Running), Events16.cs (Running), PlayCheck.cs (the probe's name).
namespace Amherst
{
    public sealed partial class Homecoming
    {
        Rally21Event event21;
        partial void EventStart21(){
            event21=new Rally21Event(this);
            if(Valley.Has("-rally21Probe"))StartCoroutine(Rally21Probe.Run(this,event21));
        }
        partial void EventTick21(float dt){if(event21!=null)event21.Tick(dt);}
        partial void EventLate21(float dt){if(event21!=null)event21.Late(dt);}
        partial void EventReset21(){if(event21!=null)event21.Jumped();}
        partial void EventDispose21(){if(event21!=null){event21.Dispose();event21=null;}}
        // The stage ahead of the car, for the radar.
        readonly List<Vector2> line21=new List<Vector2>(48);int line21At=-1;
        internal List<Vector2> Line21(){
            int from=event21==null?0:(int)(event21.Along/5);
            if(from!=line21At||line21.Count==0){
                line21At=from;line21.Clear();
                var s=Rally21.Stages[Rally21.Running];
                for(int k=1;k<40&&(from+k)*5<s.finish+5;k++)line21.Add(s.Point((from+k)*5));
            }
            return line21;
        }
        internal bool Showing21=>event21!=null&&!down21[3]&&(event21.Now!=Rally21Event.State.Idle||event21.Fade>0);
        // A crash or a hole during a run ends beside the track, not on the nearest road.
        bool Recover21()=>event21!=null&&!down21[3]&&event21.Rescue();
        partial void EventHud21(){if(event21!=null)event21.Hud.Draw();}

        // ---- hooks in older files
        void Pedals21(ref float gas,ref float turn){if(event21!=null)event21.Pedals(ref gas,ref turn);}
        bool Mask21(Key k)=>event21!=null&&event21.Masks(k);
        internal int Icons21=>event21!=null?event21.Icons():0;
        internal Vector2 Icon21(int i)=>event21.Icon(i);
        void Map21(in Valley.MapView view){
            if(event21==null)return;
            for(int i=0,n=event21.Icons();i<n;i++){
                var p=view.Project(event21.Icon(i));
                if(!view.Inside(p,-6))continue;
                float r=view.small?4:8;
                Circle(p,r+2,Ink,dot);Circle(p,r,Rally21Event.Orange,dot);Circle(p,r*.4f,Milk,dot);
                if(!view.small)Text(event21.IconName(i),p.x+12,p.y-10,160,20,14,Milk,bold);
            }
        }

        // ---- what the event reads of the game
        internal bool Walking21=>walking;
        internal bool Clean21=>cleanFrame;
        internal bool Testing21=>testing||Valley.Testing;
        internal float Speed21=>speed;
        internal Vector2 Player21=>player;
        internal float Heading21=>heading;
        internal float Steer21=>steerDegrees;
        internal int Impacts21=>crash8Impacts;
        internal float Dv21=>crash8LastDv;
        internal Neighborhood Town21=>town;
        internal void Tell21(string message,float seconds=3)=>Tell(message,seconds);
        internal string Ride21=>Rally21.Is(Body21)?Rally21.Name(Body21):Radar15RideName();
        internal bool Tap21(Key key)=>Tap(key);
        // Keys that belong to the event for the moment (Masks): the rest of the game does not hear them.
        internal bool Hold21(Key key)=>RawHeld14(key);
        internal bool Card21(Key key)=>(testing?castTaps.Contains(key):Keys!=null&&Keys[key].wasPressedThisFrame)||ExtraTap(key);
        // Why an event cannot be run now, or null.
        internal string Busy21(){
            if(coop16Client)return "The host runs the events";
            if(aboard14||Coop16Riding)return "Not from the passenger seat";
            if(TriumphRiding)return "Not on the motorcycle";
            if(street13Stars>0)return "Lose the police first";
            if(missions13!=null&&missions13.State!=Activities.State.Idle)return "Finish the mission first";
            if(Side15Host.Events16SideBusy)return "Finish the side job first";
            return null;
        }
        // cars20's garage takes a prize over by implementing this: a record of type body at this place
        // (Upgrades20Cars.Add(new Car20{type=body,x=at.x,y=at.y,heading=bearing}), Upgrades20Stand, Upgrades20Save).
        partial void Prize21Garage(int body,Vector2 at,float bearing,ref bool done);
        internal bool Garage21(int body,Vector2 at,float bearing){bool done=false;Prize21Garage(body,at,bearing,ref done);return done;}
        // Without the garage: a car parked by home, as a taken car that was left. Only into a cell the town has
        // already filled, or normal kerb parking would stop there. False: try again later.
        internal bool Park21(int body,Vector2 at,float bearing){
            if(body>=Cars18.Count||!parkedCells.TryGetValue(WorldData.Cell(at),out var list))return false;
            var deck=data.spans.Enter(at,WorldData.Direction(bearing));
            var slot=new ParkedSlot{map=at,forward=WorldData.Direction(bearing),type=body,paint=body%3,roll=0,
                length=Valley.CarLength[body],width=Valley.CarWidth[body],
                pose=Matrix4x4.TRS(data.spans.Position(at,deck,.012f),data.spans.Rotation(at,bearing,deck),Vector3.one)};
            street13Left.Add(slot);list.Add(slot);
            return true;
        }
        internal bool Open21(Vector2 at)=>town!=null&&!town.Blocked(at,1.6f)&&!town.InBuilding(at)&&data.Nearest(town.Tile(at),at,null,true).distance>5;
    }

    public sealed class Rally21Event
    {
        public enum State { Idle, Card, Count, Run, Results }
        public const float ArchReach=12,SeeReach=150,Countdown=3.5f,Penalty=10,OffBy=25,OffFor=5,HoldFor=.8f,Back=30;
        public static readonly Color Orange=new Color(1,.46f,.14f);
        static readonly Vector2 Home=new Vector2(662,-1016);
        // finish pay and what one, two and three stars add to it
        static readonly int[] Pay={35,35,55,50};
        static readonly int[] StarPay={0,20,45,80};
        public static readonly string[] Rivals={"Dot Kowalski","Ray Pelletier","June Abernathy"};
        static readonly float[] RivalShare={1.03f,1.11f,1.22f};
        public static readonly string[] Skies={"Stage day","Rain","Night"};

        public sealed class Record
        {
            public bool seen;public float best,split1,split2;public int stars,paid;
        }

        readonly Homecoming g;
        public readonly Rally21Hud Hud;
        public readonly Rally21Ghost[] Ghosts=new Rally21Ghost[4];
        public readonly Rally21Note[][] Notes=new Rally21Note[4][];
        public readonly Record[] Records=new Record[4];
        public int Owned;                            // prizes won, bit 0..2: bodies 13..15
        int parked;                                  // prizes standing by home this visit
        float day=-1,parkWait,parkBearing;Vector2 parkAt;

        public State Now {get;private set;}
        public int Stage=-1;                         // the card's or the run's
        public int Choice;                           // 0 own car, 1..3 the cars on loan
        public bool Versus;                          // against three rivals, else against the clock
        public int Sky;                              // Skies
        public bool First=>Stage>=0&&Records[Stage].best<=0;
        public bool OwnAllowed=>!First||Rally21.Is(g.Body21);
        public int CardStamp;                        // the HUD rebuilds its words when this moves

        // ---- the run
        public float Count,Along,Across,Penalties,Damage,FinishTime,OffTime,StuckTime,HoldTime,ShownSince;
        public int Gate;                             // splits passed: 0..2
        public bool Missed,Offer,Loaned,NewBest;
        public readonly float[] Split=new float[2];
        public float Gap;public bool HasGap;public float SplitShown;
        public int Place,Stars,Money;
        public readonly float[] RivalTime=new float[3];
        public readonly float[,] RivalSplit=new float[3,2];
        public int OffTrack,PutBacks,MissedGates,GatesPassed;
        public string Ended="";                      // why the last run ended without a time
        public int Body {get;private set;}
        float lastAlong,goodAlong,spin,resultsAge,runStamp,splitAge,wasSpeed;
        int seenImpacts,lamps,runs;
        bool blocked,toldBusy;Vector2 blockedAt;

        // ---- remarks and notes
        public int Called,Shown;                     // notes spoken for; the group on screen
        public readonly float[] CallAt=new float[512];   // Clock when each was called, for the probe
        public float LeadLow=99,LeadSum;public int LeadCount,LeadNote;
        public string Remark="";public float RemarkLeft;
        float remarkWait;int remarkStep;

        // ---- fades
        enum Act { None, Start, PutBack, Close }
        Act act;float fade,black;bool fadingOut;
        public float Fade=>fade;
        float savedHour;int savedWeather,skyBack;bool weatherHeld;

        // ---- drawing and sound
        Mesh cube;Material orange,white,blue,red,green;
        AudioSource voice;AudioClip beep,go,chime;
        public readonly System.Diagnostics.Stopwatch Cost=new System.Diagnostics.Stopwatch();
        public double CostSum,CostMost;public int CostFrames;
        double frameCost;
        readonly Vector2[] icons=new Vector2[5];readonly string[] iconNames=new string[5];int iconCount;

        public Rally21Event(Homecoming game){
            g=game;
            for(int i=0;i<4;i++){Records[i]=new Record();Ghosts[i]=new Rally21Ghost();}
            foreach(var s in Rally21.Stages)Notes[s.index]=Rally21Notes.Make(s,g.GroundHeight);
            Hud=new Rally21Hud(g,this);
            Load();
            Rally21.Landed+=OnLanded;
            seenImpacts=g.Impacts21;
        }

        public void Dispose(){
            Rally21.Landed-=OnLanded;
            if(Now!=State.Idle)Stop("",false);
            RestoreSky();
            Save();
            Hud.Drop();
            foreach(var ghost in Ghosts)ghost.Drop();
            Drop(orange);Drop(white);Drop(blue);Drop(red);Drop(green);
            if(cube)Object.Destroy(cube);
            if(voice)Object.Destroy(voice);
            Drop(beep);Drop(go);Drop(chime);
        }
        static void Drop(Object o){if(o)Object.Destroy(o);}

        // A jump the rally did not order: map, garage, load.
        public void Jumped(){
            if(Now==State.Idle)return;
            act=Act.None;fade=black=0;fadingOut=false;
            Stop("You left the stage",false);
        }

        // ------------------------------------------------------------ each frame
        public void Tick(float dt){
            Cost.Restart();
            if(Rally21.SkyHeld&&!weatherHeld&&Time.frameCount>skyBack)Rally21.SkyHeld=false;
            if(dt>0&&Rally21.Stages.Length>0){
                NewDay();
                Prizes(dt);
                Fading(dt);
                if(RemarkLeft>0)RemarkLeft-=dt;
                if(remarkWait>0)remarkWait-=dt;
                switch(Now){
                    case State.Idle:Look();break;
                    case State.Card:Card();break;
                    case State.Count:Counting(dt);break;
                    case State.Run:Running(dt);break;
                    case State.Results:Results(dt);break;
                }
            }
            Cost.Stop();frameCost=Cost.Elapsed.TotalMilliseconds;
        }

        public void Late(float dt){
            Cost.Restart();
            if(!g.Clean21){
                Arches();
                if(Now==State.Run&&Stage>=0){
                    Ghosts[Stage].Draw(g,Rally21.Clock);
                }
            }
            Cost.Stop();
            double all=frameCost+Cost.Elapsed.TotalMilliseconds;
            if(dt>0){CostSum+=all;CostFrames++;if(Now==State.Run&&all>CostMost)CostMost=all;}
        }

        void NewDay(){
            float hour=Valley.Hour;
            // The stage's own hour is not a new day.
            if(!Rally21.SkyHeld&&day>=0&&Homes16Host.Homes16CrossedMidnight(day,hour))foreach(var r in Records)r.paid=0;
            if(!Rally21.SkyHeld)day=hour;
        }

        // ------------------------------------------------------------ before the start
        void Look(){
            var p=g.Player21;bool here=false;
            foreach(var s in Rally21.Stages){
                var arch=s.Point(s.start);
                float far=(p-arch).sqrMagnitude;
                if(far<SeeReach*SeeReach&&!Records[s.index].seen){
                    Records[s.index].seen=true;Save();
                    g.Tell21("Rally stage found: "+s.name,4);
                }
                if(far<ArchReach*ArchReach){
                    here=true;
                    if(!g.Walking21&&Mathf.Abs(g.Speed21)<1.5f&&act==Act.None&&!blocked)Open(s.index);
                }
            }
            if(blocked&&(p-blockedAt).sqrMagnitude>20*20)blocked=false;
            if(!here)toldBusy=false;
        }

        void Open(int stage){
            var busy=g.Busy21();
            if(busy!=null){if(!toldBusy){toldBusy=true;g.Tell21(busy,3);}return;}
            Stage=stage;Now=State.Card;
            var s=Rally21.Stages[stage];
            Choice=Rally21.Is(g.Body21)?0:s.body-Rally21.Pippin+1;
            Sky=0;CardStamp++;
        }

        void Card(){
            var s=Rally21.Stages[Stage];
            if(g.Walking21||Mathf.Abs(g.Speed21)>3||(g.Player21-s.Point(s.start)).sqrMagnitude>(ArchReach+4)*(ArchReach+4)||g.Busy21()!=null){
                Now=State.Idle;Stage=-1;return;
            }
            if(act!=Act.None)return;
            if(g.Card21(Key.Comma)){Choice=(Choice+1)%4;if(Choice==0&&!OwnAllowed)Choice=1;CardStamp++;}
            if(g.Card21(Key.Period)){Versus=!Versus;CardStamp++;}
            if(!First&&g.Card21(Key.L)){Sky=(Sky+1)%Skies.Length;CardStamp++;}
            if(g.Card21(Key.E))Begin(Act.Start);
        }

        // The card's keys; the button that starts, continues and puts back does not sound the horn as well; R, which would
        // take the car to the nearest road, puts it back on the stage.
        public bool Masks(Key k)=>k==Key.E?Now==State.Card||Now==State.Results||Offer:
            k==Key.R?Now==State.Count||Now==State.Run:
            Now==State.Card&&(k==Key.Comma||k==Key.Period||k==Key.L);

        public bool Rescue(){
            if(Now!=State.Count&&Now!=State.Run)return false;
            if(Now==State.Run&&act==Act.None){HoldTime=0;Begin(Act.PutBack);}
            return true;
        }
        void Begin(Act next){act=next;fadingOut=true;}

        void Fading(float dt){
            // Black a moment longer: the ground is loaded and the camera has settled before anything is seen.
            if(black>0){black-=Mathf.Min(dt,.05f);return;}
            if(act==Act.None){fade=Mathf.MoveTowards(fade,0,dt*4);return;}
            fade=Mathf.MoveTowards(fade,fadingOut?1:0,dt*4);
            if(!fadingOut||fade<1)return;
            var what=act;act=Act.None;fadingOut=false;black=.3f;
            if(what==Act.Start)Ready();
            else if(what==Act.PutBack)PutBack();
            else Close();
        }

        void Ready(){
            var s=Rally21.Stages[Stage];
            if(Now!=State.Card||g.Walking21){Now=State.Idle;Stage=-1;return;}
            int weather=Sky==1?2:s.weather;float hour=Sky==2?23:s.hour;
            savedWeather=Valley.Weather;savedHour=Valley.Hour;weatherHeld=Rally21.SkyHeld=true;
            Valley.RequestWeather(weather,true);Valley.RequestHour(hour,true);
            Loaned=Choice>0;
            if(Loaned&&!g.Lend21(Rally21.Pippin+Choice-1,s.Point(s.start),s.Bearing(s.start))){
                g.Tell21("No car on loan right now");Now=State.Idle;Stage=-1;RestoreSky();Loaned=false;return;
            }
            g.PutBack21(Stage,s.start-2,0);
            Body=g.Body21;
            Along=lastAlong=goodAlong=s.start-2;Across=0;
            Gate=0;Missed=Offer=NewBest=HasGap=false;
            Penalties=Damage=OffTime=StuckTime=HoldTime=SplitShown=0;
            OffTrack=PutBacks=MissedGates=GatesPassed=0;
            Split[0]=Split[1]=0;Called=0;Shown=-1;LeadLow=99;LeadSum=0;LeadCount=LeadNote=0;
            Array.Clear(CallAt,0,CallAt.Length);
            Rally21.Clock=0;Rally21.Running=Stage;Rally21.Held=true;Rally21.Swept=Versus?.7f:.3f;
            Ghosts[Stage].Begin(Body);spin=0;
            Count=Countdown;lamps=0;runs++;
            seenImpacts=g.Impacts21;
            if(Versus)Draws();
            Ended="";Remark="";RemarkLeft=remarkWait=0;
            Say(Lines.Start);
            Now=State.Count;CardStamp++;
        }

        // Three believable times: a little different every run, the same order of drivers most days.
        void Draws(){
            var s=Rally21.Stages[Stage];
            var roll=new System.Random(Stage*977+runs*131+Mathf.RoundToInt(Records[Stage].best*10));
            float all=Ideal(s,s.finish);
            for(int r=0;r<3;r++){
                RivalTime[r]=s.gold*RivalShare[r]*(1+((float)roll.NextDouble()-.5f)*.05f);
                for(int k=0;k<2;k++)RivalSplit[r,k]=RivalTime[r]*Ideal(s,s.splits[k])/all*(1+((float)roll.NextDouble()-.5f)*.03f);
            }
        }
        static float Ideal(Rally21Stage s,float to){
            float time=0;
            for(int i=Mathf.RoundToInt(s.start/Rally21.Step)+1,end=Mathf.RoundToInt(to/Rally21.Step);i<=end;i++)
                time+=2*Rally21.Step/Mathf.Max(1,s.pace[i]+s.pace[i-1]);
            return time;
        }

        void Counting(float dt){
            if(Left())return;
            Count-=dt;
            int lit=Mathf.Clamp(Mathf.FloorToInt(Countdown-Count),0,3);
            if(lit>lamps){lamps=lit;Play(beep);}
            Calls(Rally21.Stages[Stage].start,0);
            if(Count>0)return;
            Rally21.Held=false;Now=State.Run;Play(go);runStamp=0;
        }
        public int Lamps=>lamps;

        // ------------------------------------------------------------ the run
        // Leaving the car, or a chase, ends the event. Crashing does not.
        bool Left(){
            if(g.Walking21||Loaned&&g.Lent21<0){Stop(Loaned?"You left the car. Yours waits at the start":"You left the car",true);return true;}
            if(g.Tap21(Key.Digit9)){Stop("Event left",true);return true;}
            var busy=g.Busy21();
            if(busy!=null){Stop(busy,true);return true;}
            return false;
        }

        void Running(float dt){
            if(Left())return;
            var s=Rally21.Stages[Stage];
            Rally21.Clock+=dt;
            var p=g.Player21;float speed=g.Speed21;
            lastAlong=Along;
            Along=Rally21.Along(Stage,p,Along,40,out Across);
            float off=Mathf.Abs(Across);
            if(off<s.half+1&&!Missed)goodAlong=Along;

            // crashes cost power, they do not end the run
            if(g.Impacts21!=seenImpacts){
                seenImpacts=g.Impacts21;
                float dv=g.Dv21;
                if(dv>2.5f){Damage=Mathf.Min(.35f,Damage+(dv-2.5f)*.025f);Say(Lines.Crash);}
            }

            // gates
            float wide=Mathf.Max(s.half,3)+3;
            if(!Missed&&Gate<2&&Along>=s.splits[Gate]&&lastAlong<s.splits[Gate]){
                if(off<=wide)PassGate();
                else Miss();
            }
            if(!Missed&&Along>=s.finish&&lastAlong<s.finish){
                if(Gate==2&&off<=wide+2){
                    float part=(Along-s.finish)/Mathf.Max(.01f,Along-lastAlong);
                    Finish(Rally21.Clock-dt*Mathf.Clamp01(part));
                    return;
                }
                Miss();
            }

            // off the track, or stuck
            if(off>OffBy){
                if(OffTime<OffFor&&OffTime+dt>=OffFor){OffTrack++;Say(Lines.Off);}
                OffTime+=dt;
            }else OffTime=0;
            StuckTime=Mathf.Abs(speed)<1.2f&&Rally21.Clock>3?StuckTime+dt:0;
            Offer=Missed||OffTime>=OffFor||StuckTime>2.5f;
            if(act==Act.None&&g.Card21(Key.R)){HoldTime=0;Begin(Act.PutBack);}
            else if(Offer&&act==Act.None&&g.Hold21(Key.E)){
                HoldTime+=dt;
                if(HoldTime>=HoldFor){HoldTime=0;Begin(Act.PutBack);}
            }else HoldTime=0;

            Calls(Along,speed);
            Measure();
            spin=Mathf.Repeat(spin+speed*dt/.32f*Mathf.Rad2Deg,360);
            Ghosts[Stage].Record(Rally21.Clock,Valley.CarPos,Valley.CarRot,g.Steer21,spin);
            if(SplitShown>0)SplitShown-=dt;
            Chatter(speed);
            wasSpeed=speed;
        }

        void PassGate(){
            float time=Rally21.Clock+Penalties;
            Split[Gate]=time;
            var r=Records[Stage];
            float best=Gate==0?r.split1:r.split2;
            HasGap=best>0;Gap=time-best;
            if(Versus){
                Place=1;float leader=1e9f;
                for(int i=0;i<3;i++){if(RivalSplit[i,Gate]<time)Place++;leader=Mathf.Min(leader,RivalSplit[i,Gate]);}
                HasGap=true;Gap=time-leader;
            }
            Gate++;GatesPassed++;SplitShown=4;Play(chime);
            if(HasGap)Say(Gap<=0?Lines.Ahead:Lines.Behind);
        }

        void Miss(){Missed=true;MissedGates++;Say(Lines.Missed);}

        // Put back 30 m before the missed gate, or before where the car left or stuck.
        void PutBack(){
            if(Now!=State.Run)return;
            var s=Rally21.Stages[Stage];
            float at=Missed?(Gate<2?s.splits[Gate]:s.finish):Mathf.Min(goodAlong,Along);
            at=Mathf.Max(s.start,at-Back);
            g.PutBack21(Stage,at,0);
            Along=lastAlong=goodAlong=at;Across=0;
            Penalties+=Penalty;PutBacks++;
            Missed=Offer=false;OffTime=StuckTime=0;
            // The corners from here on are called again.
            var notes=Notes[Stage];int first=0;
            while(first<notes.Length&&notes[Mathf.Min(notes.Length-1,first+Mathf.Max(1,notes[first].covers)-1)].end<=at)first+=Mathf.Max(1,notes[first].covers);
            Called=Mathf.Min(Called,first);Shown=-1;Calls(at,0);
            Say(Lines.Back);
        }

        // ------------------------------------------------------------ pace notes
        void Calls(float along,float speed){
            var notes=Notes[Stage];var s=Rally21.Stages[Stage];
            float v=Mathf.Max(speed,0);
            // 3.5 s ahead at the speed the car will have, never less than 30 m
            float lead=Mathf.Max(Now==State.Count?70:30,3.6f*Mathf.Max(v,(v+Mathf.Min(s.Pace(along),v+10))*.5f));
            while(Called<notes.Length&&notes[Called].at-along<=lead){
                int n=notes[Called].covers;
                for(int k=0;k<n&&Called<CallAt.Length;k++)CallAt[Called++]=Rally21.Clock-(Now==State.Count?Count:0);
                if(n==0)Called++;
            }
            // the group on screen is the first one called that is not yet behind
            int show=Shown<0?0:Shown;
            while(show<Called&&notes[Mathf.Min(notes.Length-1,show+notes[show].covers-1)].end<along)show+=Mathf.Max(1,notes[show].covers);
            Shown=show<Called?show:-1;
        }

        void Measure(){
            var notes=Notes[Stage];
            while(LeadNote<notes.Length&&notes[LeadNote].at<=Along){
                if(LeadNote<Called&&PutBacks==0){
                    float lead=Rally21.Clock-CallAt[LeadNote];
                    LeadLow=Mathf.Min(LeadLow,lead);LeadSum+=lead;LeadCount++;
                }
                LeadNote++;
            }
        }

        // ------------------------------------------------------------ the finish
        void Finish(float clock){
            var s=Rally21.Stages[Stage];var r=Records[Stage];
            FinishTime=clock+Penalties;Rally21.Clock=clock;
            Rally21.Running=-1;Rally21.Held=false;
            Stars=FinishTime<=s.gold?3:FinishTime<=s.silver?2:FinishTime<=s.bronze?1:0;
            // A missed gate: the run counts as finished, but it is no record and earns no more than bronze.
            if(MissedGates>0)Stars=Mathf.Min(Stars,1);
            Place=1;
            if(Versus)for(int i=0;i<3;i++)if(RivalTime[i]<FinishTime)Place++;
            NewBest=MissedGates==0&&(r.best<=0||FinishTime<r.best);
            if(NewBest){r.best=FinishTime;r.split1=Split[0];r.split2=Split[1];Ghosts[Stage].Keep();}
            r.stars=Mathf.Max(r.stars,Stars);
            Money=Worth(Stage,Stars,Versus?Place:0,r.paid);
            r.paid=Mathf.Max(r.paid,Full(Stage,Stars,Versus?Place:0));
            g.StreetPay(Money,"rally");
            Award();
            Save();
            Play(chime);Say(Stars>=2?Lines.Good:Lines.Done);
            Now=State.Results;resultsAge=0;CardStamp++;
        }
        public static int Full(int stage,int stars,int place)=>Pay[stage]+StarPay[stars]+(place==1?40:place==2?20:0);
        // As the street races: a day is worth the full prize once, a repeat pays a quarter.
        public static int Worth(int stage,int stars,int place,int paid){int full=Full(stage,stars,place);return Mathf.Max(full-paid,full/4);}

        // All stars on two stages: the small car; on three: the pickup; on all four: the boxy one.
        public static int Prizes(int goldStages)=>(goldStages>=2?1:0)|(goldStages>=3?4:0)|(goldStages>=4?2:0);
        void Award(){
            int gold=0;foreach(var r in Records)if(r.stars>=3)gold++;
            int now=Prizes(gold)&~Owned;
            if(now==0)return;
            Owned|=now;
            for(int i=0;i<3;i++)if((now&1<<i)!=0)g.Tell21("Yours now: the "+Rally21.Cars[i].name+", parked by home",6);
        }

        // A won car stands by home: in the garage where there is one.
        void Prizes(float dt){
            if((Owned&~parked)==0||!Rally21.CarsReady)return;
            parkWait-=dt;if(parkWait>0)return;
            parkWait=2;
            for(int i=0;i<3;i++){
                if((Owned&~parked&1<<i)==0)continue;
                if(!Spot(i))continue;
                if(g.Garage21(Rally21.Pippin+i,parkAt,parkBearing)||g.Park21(Rally21.Pippin+i,parkAt,parkBearing))parked|=1<<i;
            }
        }
        bool Spot(int i){
            parkBearing=0;
            for(int ring=1;ring<6;ring++)for(int k=0;k<8;k++){
                parkAt=Home+WorldData.Direction(k*Mathf.PI/4)*(ring*7+i*2);
                if(g.Open21(parkAt))return true;
            }
            return false;
        }

        void Results(float dt){
            resultsAge+=dt;
            if(act!=Act.None)return;
            // A loaned car is only taken back on the button, or after a long wait; with their own the player may just drive on.
            if(resultsAge>1&&(g.Card21(Key.E)||resultsAge>(Loaned?60:25))||g.Walking21||!Loaned&&Mathf.Abs(g.Speed21)>12&&resultsAge>4){
                if(Loaned||weatherHeld)Begin(Act.Close);else Close();
            }
        }

        // Behind the fade: the loaned car goes back and the player sits in their own by the start arch.
        void Close(){
            var s=Rally21.Stages[Stage];
            if(Loaned&&g.Lent21>=0&&!g.Walking21)g.GiveBack21(s.Beside(s.start-9,0),s.Bearing(s.start));
            RestoreSky();
            Loaned=false;Now=State.Idle;Stage=-1;CardStamp++;
            blocked=true;blockedAt=g.Player21;
        }

        // fadeBack: end behind the short fade, for the sky and the car on loan both change.
        void Stop(string why,bool fadeBack){
            Ended=why;
            Rally21.Running=-1;Rally21.Held=false;Rally21.Swept=.5f;
            if(why.Length>0)g.Tell21(why,4);
            Offer=false;HoldTime=0;
            blocked=true;blockedAt=g.Player21;
            if(Loaned&&g.StreetStars>0)Loaned=false;                 // no way out of a chase: they keep the car
            if(Stage>=0&&fadeBack&&weatherHeld){Now=State.Results;Begin(Act.Close);return;}
            act=Act.None;fadingOut=false;
            RestoreSky();
            Loaned=false;Now=State.Idle;Stage=-1;CardStamp++;
        }

        void RestoreSky(){
            if(!weatherHeld)return;
            weatherHeld=false;skyBack=Time.frameCount+2;Rally21.Swept=.5f;
            Valley.RequestWeather(savedWeather,true);Valley.RequestHour(savedHour,true);
        }

        // ------------------------------------------------------------ input
        public void Pedals(ref float gas,ref float turn){
            if(Now==State.Count&&!Rally21.WheelsOwned)gas=0;       // without the drive part nothing else holds the car
            if(act!=Act.None&&fadingOut&&act!=Act.Close)gas=0;
            if(Now==State.Run&&gas>0)gas*=1-Damage;
        }

        // ------------------------------------------------------------ map and radar
        public int Icons(){
            iconCount=0;
            if(Now==State.Count||Now==State.Run){
                var s=Rally21.Stages[Stage];
                icons[0]=s.Point(s.finish);iconNames[0]="Finish";iconCount=1;
            }else foreach(var s in Rally21.Stages)if(Records[s.index].seen){
                icons[iconCount]=s.Point(s.start);iconNames[iconCount++]=s.name;
            }
            return iconCount;
        }
        public Vector2 Icon(int i)=>icons[i];
        public string IconName(int i)=>iconNames[i];

        // ------------------------------------------------------------ gates on the ground
        void Arches(){
            // The arches at start and finish are the track's (Rally21Dress.cs); these stand in if that part is down.
            var p=g.Player21;
            bool live=Now==State.Count||Now==State.Run,bare=!g.Up21(2);
            if(!live&&!bare)return;
            foreach(var s in Rally21.Stages){
                if(live&&s.index!=Stage)continue;
                if(bare)Arch(s,s.start,p,0);
                if(!live)continue;
                if(bare){for(int k=0;k<2;k++)Arch(s,s.splits[k],p,Gate>k?2:1);Arch(s,s.finish,p,3);}
                Lights(s);
            }
        }
        // kind: 0 start, 1 split to come, 2 split passed, 3 finish
        void Arch(Rally21Stage s,float along,Vector2 player,int kind){
            var map=s.Point(along);
            float size=Mathf.Clamp01((260-(map-player).magnitude)/60);      // grows in, does not appear
            if(size<=0)return;
            var at=g.GroundPoint(map);
            if(!Valley.Visible(at+Vector3.up*2,8))return;
            Looks();
            var turn=Quaternion.Euler(0,s.Bearing(along)*Mathf.Rad2Deg,0);
            var glow=kind==0?orange:kind==1?blue:kind==2?green:white;
            float half=Mathf.Max(s.half,3)+.6f;
            Box(glow,at+turn*new Vector3(-half,1.9f*size,0),turn,new Vector3(.18f,3.8f,.18f)*size);
            Box(glow,at+turn*new Vector3(half,1.9f*size,0),turn,new Vector3(.18f,3.8f,.18f)*size);
            Box(glow,at+turn*new Vector3(0,3.75f*size,0),turn,new Vector3((half*2+.18f)*size,(kind==0||kind==3?.6f:.22f)*size,.14f*size));
        }
        // Three lamps under the beam of the start arch: red one by one, green for the first seconds.
        void Lights(Rally21Stage s){
            if(Now==State.Run&&Rally21.Clock>3)return;
            Looks();
            var at=g.GroundPoint(s.Point(s.start));var turn=Quaternion.Euler(0,s.Bearing(s.start)*Mathf.Rad2Deg,0);
            for(int i=0;i<3;i++)Box(Now==State.Run?green:i<lamps?red:white,at+turn*new Vector3(i*.7f-.7f,3.3f,0),turn,new Vector3(.42f,.42f,.12f));
        }
        void Box(Material m,Vector3 at,Quaternion turn,Vector3 size){
            if(!m||!cube)return;
            Graphics.RenderMesh(new RenderParams(m){receiveShadows=true,shadowCastingMode=ShadowCastingMode.On},cube,0,Matrix4x4.TRS(at,turn,size));
        }
        void Looks(){
            if(cube)return;
            cube=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name="rally21 box"};
            var v=new Vector3[24];var t=new int[36];
            for(int f=0;f<6;f++){
                var n=Vector3.zero;n[f/2]=f%2==0?1:-1;
                var a=new Vector3(n.y,n.z,n.x);var b=Vector3.Cross(n,a);
                v[f*4]=(n-a-b)*.5f;v[f*4+1]=(n+a-b)*.5f;v[f*4+2]=(n+a+b)*.5f;v[f*4+3]=(n-a+b)*.5f;
                int i=f*4,o=f*6;
                t[o]=i;t[o+1]=i+1;t[o+2]=i+2;t[o+3]=i;t[o+4]=i+2;t[o+5]=i+3;
            }
            cube.vertices=v;cube.triangles=t;cube.RecalculateNormals();cube.RecalculateBounds();
            orange=Glow(Orange,30);white=Glow(new Color(.9f,.9f,.85f),12);blue=Glow(new Color(.2f,.5f,1),30);
            red=Glow(new Color(1,.1f,.05f),90);green=Glow(new Color(.15f,.9f,.3f),60);
        }
        static Material Glow(Color c,float nits){
            var m=Valley.NewMaterial("LitEmissive");
            if(!m)return null;
            m.SetColor("_BaseColor",c*.6f);LitGlow.Set(m,c*nits);
            return m;
        }

        // ------------------------------------------------------------ sound
        void Play(AudioClip clip){
            if(!voice){
                voice=g.gameObject.AddComponent<AudioSource>();voice.playOnAwake=false;voice.spatialBlend=0;
                beep=Tone(520,.14f);go=Tone(1040,.4f);chime=Tone(780,.22f);
                if(!clip)clip=beep;
            }
            if(!Valley.Muted)voice.PlayOneShot(clip?clip:beep,.3f);
        }
        static AudioClip Tone(float hz,float seconds){
            const int rate=22050;int n=(int)(seconds*rate);
            var x=new float[n];
            for(int i=0;i<n;i++)x[i]=Mathf.Sin(i*hz*Mathf.PI*2/rate)*Mathf.Sin(Mathf.PI*i/(n-1))*.4f;
            var clip=AudioClip.Create("rally21 tone",n,1,rate,false);clip.SetData(x,0);
            return clip;
        }

        // ------------------------------------------------------------ Marge
        enum Lines { Start, Crash, Off, Missed, Back, Jump, Mud, Ahead, Behind, Good, Done, Idle }
        static readonly string[][] Marge={
            new[]{"Seatbelt. I don't care how old you are.","Thirty-one years on a school bus. Nobody ever threw up twice.","Go when the light's green. Not before. I'm looking at you.",
                "I brought a thermos. Don't make me wear it.","All aboard. Last stop's the finish.","Remember, the trees have been here longer than you."},
            new[]{"Left four. That's a mailbox. That was a mailbox.","That one's coming out of your allowance.","I've seen gentler stops from a garbage truck.",
                "Well. The tree's fine.","Was that in my notes? That was not in my notes.","Somebody's dad built that wall.","The car says ow. So do I.","Little love tap. Big repair bill."},
            new[]{"The road is over there. I'll wait.","Lovely field. Wrong field.","We're sightseeing now, are we?","I didn't call 'into the pumpkins'.",
                "This is how Kevin Duda missed the bus in 1998.","If you see a moose, you've gone too far."},
            new[]{"That was a gate. You're meant to go through them.","You skipped a stop. I never skipped a stop.","Back we go. Hold the button.","The gate felt that. Emotionally."},
            new[]{"Ten seconds. Use them to think about what you did.","There we are. Fresh start, same driver.","Again, and this time on the road.","No harm done. Some harm done."},
            new[]{"And we have left the ground.","Wheels are for touching things with.","My lunch just floated by.","Nice. Don't do it again.",
                "Flying is extra.","My hip felt that landing."},
            new[]{"Mud. Wipe your feet.","Soup. We're driving on soup.","Easy. It's slicker than a cafeteria floor.","That's going to need a hose."},
            new[]{"Look at you. Ahead of yourself.","That's quick. I'm almost impressed.","Keep that up and I'll call your mother with good news.","Green numbers. My favorite kind."},
            new[]{"A little behind. The bus ran late too.","Red numbers. Not angry, just disappointed.","There's time. Not much.","You were faster when you were scared."},
            new[]{"Well, look who can drive.","That goes on the refrigerator.","I'd ride with you again. Once.","Doors open. Mind the step."},
            new[]{"Done. Everybody count your limbs.","You finished. That's the main thing. Mostly.","Home before dark. Just.","We got there. Eventually."},
            new[]{"You know I can see the speedometer.","Nice straight. Don't get comfortable.","My sister drives like this. She walks now.",
                "There's a farm stand up here with excellent cider. Not now.","Quiet out here. Too quiet. Drive.","I used to confiscate gum. I miss it.",
                "Left is the other hand, just so we're clear.","If I close my eyes it's just like the number nine route.","Your blinker isn't on. I'm kidding.","Is that smell us?"}};
        public static int RemarkCount{get{int n=0;foreach(var list in Marge)n+=list.Length;return n;}}

        void Say(Lines kind){
            // rare enough not to annoy: the start and the big events always, the rest keeps its distance
            bool big=kind==Lines.Start||kind==Lines.Missed||kind==Lines.Done||kind==Lines.Good||kind==Lines.Off||kind==Lines.Back;
            if(!big&&remarkWait>0)return;
            var list=Marge[(int)kind];
            remarkStep++;
            Remark=list[(remarkStep*7+(int)(Time.unscaledTime*3))%list.Length];
            RemarkLeft=4.5f;remarkWait=25;
        }
        void OnLanded(float air,float fall){if(Now==State.Run&&air>.35f)Say(Lines.Jump);}
        void Chatter(float speed){
            var s=Rally21.Stages[Stage];
            if(s.Section(Along).soil==Rally21Soil.Mud&&s.Section(lastAlong).soil!=Rally21Soil.Mud)Say(Lines.Mud);
            runStamp+=Time.deltaTime;
            // a long quiet straight
            if(runStamp>55&&Shown<0&&speed>8&&remarkWait<=0){runStamp=0;Say(Lines.Idle);}
        }

        // ------------------------------------------------------------ saving
        // A test writes only when it asks for it (-rally21Keep), and then into its own folder.
        bool Keeps=>!g.Testing21&&!Valley.Has("-rally21Probe")||Valley.Has("-rally21Keep");
        public string Pack(){
            var inv=CultureInfo.InvariantCulture;
            var t=new StringBuilder("1|").Append(Owned);
            foreach(var r in Records)
                t.Append('|').Append(r.seen?1:0).Append(',').Append(r.best.ToString("0.###",inv)).Append(',').Append(r.split1.ToString("0.###",inv))
                    .Append(',').Append(r.split2.ToString("0.###",inv)).Append(',').Append(r.stars).Append(',').Append(r.paid);
            return t.ToString();
        }
        public bool Unpack(string text){
            var p=(text??"").Split('|');
            if(p.Length<6||p[0]!="1")return false;
            int.TryParse(p[1],out Owned);
            var inv=CultureInfo.InvariantCulture;
            for(int i=0;i<4;i++){
                var f=p[i+2].Split(',');
                if(f.Length<6)continue;
                var r=Records[i];
                r.seen=f[0]=="1";
                float.TryParse(f[1],NumberStyles.Float,inv,out r.best);
                float.TryParse(f[2],NumberStyles.Float,inv,out r.split1);
                float.TryParse(f[3],NumberStyles.Float,inv,out r.split2);
                int.TryParse(f[4],out r.stars);r.stars=Mathf.Clamp(r.stars,0,3);
                int.TryParse(f[5],out r.paid);
            }
            return true;
        }
        void Save(){
            if(!Keeps||Rally21.Stages.Length<4)return;
            Homecoming.U4Save.Set(Rally21.SaveKey,Pack());
            foreach(var s in Rally21.Stages)if(Ghosts[s.index].BestCount>0)Homecoming.U4Save.Set(Rally21.SaveKey+".ghost."+s.key,Ghosts[s.index].Pack());
            Homecoming.U4Save.Flush();
        }
        void Load(){
            if(!Keeps||Homecoming.U4Save.Get(Rally21.SaveKey)==null)return;
            Unpack(Homecoming.U4Save.Get(Rally21.SaveKey));
            foreach(var s in Rally21.Stages)Ghosts[s.index].Unpack(Homecoming.U4Save.Get(Rally21.SaveKey+".ghost."+s.key)??"");
        }
    }
}
