using System;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using Object=UnityEngine.Object;

// Live races on the closed circuit beside Bay Road. The race itself is Race23.cs, the places Circuit23.cs, the cars
// Live23Cars.cs, what stands around and who Live23Dress.cs, the screen Live23Hud.cs, the check Live23Probe.cs.
//
// The town clock says what happens (Meet23.At). Within 420 m the race is made from its seed and run up to now, so it
// is simply where it would be by now; beyond 520 m everything goes away. Whoever drives to the grid before the start
// takes part: then the race is its own and runs on its own clock. In a session every game runs the same watched race
// (day 0, the host's clock); only the one who is not a guest may take part, and guests do not see that car in it.
//
// Hooks in older files, one line each: Collide16.cs (Live23Rival, Live23RivalPlace, Live23RivalShove, Live23Loose),
// Phone14.cs (Mask23), I5aMap.cs (Map23), Radar15.cs (Live23Mark), PlayCheck.cs (the probe's name).
namespace Amherst
{
    [DefaultExecutionOrder(82)]
    public sealed class Live23Host:MonoBehaviour
    {
        Homecoming live;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(!Rally21.On)return;
            var go=new GameObject("Live races");DontDestroyOnLoad(go);go.AddComponent<Live23Host>();
        }
        void Update(){
            var game=Homecoming.Game;
            if(game==null||!game.Side15Alive){End();return;}
            if(live!=game){End();live=game;live.Begin23();}
            live.Tick23(Valley.Paused?0:Valley.Dt);
        }
        void LateUpdate(){if(live!=null)live.Late23(Valley.Paused?0:Valley.Dt);}
        void OnDestroy()=>End();
        void End(){if(live is null)return;var old=live;live=null;old.End23();}
    }

    public sealed partial class Homecoming
    {
        Live23 live23;
        // From the start card until the result is closed, stage or circuit: nobody phones meanwhile.
        bool RaceBusy23=>Rally21.Running>=0||event21!=null&&(event21.Now==Rally21Event.State.Card||event21.Now==Rally21Event.State.Results)||
            live23!=null&&live23.Now!=Live23.State.Idle;
        bool down23;

        internal void Begin23(){
            down23=false;
            try{
                live23=new Live23(this);
#if AMHERST_TESTS
                if(Valley.Has("-organizer30Probe"))StartCoroutine(Organizer30Probe(live23));
                if(Valley.Has("-live23Probe"))StartCoroutine(Probe23(live23));
                if(Valley.Has("-dirt29Probe"))StartCoroutine(Probe29(live23));
#endif
            }catch(Exception e){Fault23(e);}
        }
        internal void Tick23(float dt){if(live23!=null&&!down23)try{live23.Tick(dt);}catch(Exception e){Fault23(e);}}
        internal void Late23(float dt){if(live23!=null&&!down23)try{live23.Late(dt);}catch(Exception e){Fault23(e);}}
        internal void End23(){if(live23!=null)try{live23.Dispose();}catch(Exception e){Debug.LogException(e);}live23=null;}
        void Fault23(Exception e){
            down23=true;Rally21.Held=false;
            Debug.LogWarning("AMHERST live races disabled: "+e.Message);Debug.LogException(e);
            End23();
        }

        // ---- hooks in older files
        bool Mask23(Key k)=>live23!=null&&live23.Masks(k);
        internal bool Live23Mark=>live23!=null;
        internal bool Live23Racing=>live23!=null&&(live23.Now==Live23.State.Count||live23.Now==Live23.State.Run);
        // A race car as Collide16.cs sees it: the six cars are movers 9 to 14.
        bool Live23Rival(int i,out Vector2 map,out Vector2 forward,out float pace,out int shape){
            map=default;forward=Vector2.up;pace=0;shape=0;
            return live23!=null&&live23.Rival(i,out map,out forward,out pace,out shape);
        }
        int Live23Loose(int i)=>live23.Loose(i);
        void Live23RivalPlace(int i,Vector2 map,Vector2 forward,float pace,bool wreck){if(live23!=null)live23.RivalPlace(i,map,forward,pace,wreck);}
        void Live23RivalShove(int i,Vector2 by){if(live23!=null)live23.RivalShove(i,by);}

        sealed partial class Live23
        {
            public enum State { Idle, Card, Count, Run, Results }
            public const float Near=420,Far=520,GridReach=16,OffFor=15,StopFor=30,StuckFor=5;
            public const string SaveKey="amherst.live23.v1";
            public static readonly Color Blue=new Color(.25f,.62f,1);
            public const int Cars=Race23.Most,Me=Race23.Most-1;       // the player's place in Race23.Cars and in points
            const float Tick_=Race23.Tick;

            readonly Homecoming g;
            public readonly float L=Circuit23.Length;
            public readonly Vector2[] line=Circuit23.Line(true);
            public readonly RaceTrack23 track;
            readonly Vector2 middle;readonly float reach;
            public Race23 race;
            readonly RaceCar23[] was=new RaceCar23[Cars];
            public float alpha;
            public Meet23.Phase phase;public int meet=-1;public float into;
            int raceFor=int.MinValue;bool raceOwn;                     // raceOwn: the player is in it
            bool alone;                                                   // they were, and have left: it goes on by its own clock
            public bool Built {get;private set;}
#if AMHERST_TESTS
            // For the probe's frame time: everything of the race out of the picture.
            public void Shown(bool carsOn,bool dressOn){if(carRoot)carRoot.SetActive(carsOn);if(dress)dress.SetActive(dressOn);}
#endif
            public State Now {get;private set;}
            public bool Timed;
            public int Choice;                                         // 0 own car, 1..3 on loan
            public int CardStamp,ResultStamp,SubStamp;
            float look,fade,black,resultsAge,lastTarget;
            bool fadingOut,loaned;int act;                             // 1 take part, 2 put back, 3 give back
            public float Fade=>fade;
            public float Along,Across,OffTime,StopTime;
            int joinedMeet=-1,startWeather=-1;
            Task<Race23> made23;int madeFor;bool placeDue;
            public float Clock;                                        // of the player's race or timed run
            float stuckTime;
            // timed run
            public int LapNow;public float LapStart,BestLap,LastLap;public bool TimedDone;
            public int Place,Paid;public bool BeatDanny;
            public string Ended="";
            // words on screen
            public string Who="",Said="";public float SaidLeft,NamesLeft;
            float talkWait;int lineStep;
            // kept
            public int Day,DannyLost;public float Record;
            public readonly int[] Points=new int[Cars+1];              // six drivers, then the player
            float lastHour=-1;
            public readonly System.Diagnostics.Stopwatch Cost=new System.Diagnostics.Stopwatch();
            public double CostSum,CostMost,Longest;public int CostFrames;double frameCost;    // Longest: in sight, since the probe cleared it
            public Live23Hud Hud;

            public Live23(Homecoming game){
                g=game;
                int n=line.Length-1;
                track=new RaceTrack23{step=2,length=L,half=Circuit23.Half,pace=Circuit23.Pace(),bend=Circuit23.Bend()};
                Vector2 low=line[0],high=line[0];
                for(int i=1;i<n;i++){low=Vector2.Min(low,line[i]);high=Vector2.Max(high,line[i]);}
                middle=(low+high)*.5f;
                for(int i=0;i<n;i++)reach=Mathf.Max(reach,Vector2.Distance(middle,line[i]));
                Hud=new Live23Hud(g,this);
                Load();
            }

            public void Dispose(){
                if(Now!=State.Idle)Stop("");
                Save();
                Unbuild();
                Hud.Drop();
                DropShapes();
            }

            // ---- the line
            public float Wrap(float a){a%=L;return a<0?a+L:a;}
            public float Apart(float d){d=Wrap(d);return d>L*.5f?d-L:d;}
            public Vector2 Point(float along){
                float f=Wrap(along)/2;int i=Mathf.Min((int)f,line.Length-2);
                return Vector2.LerpUnclamped(line[i],line[i+1],f-i);
            }
            public Vector2 Way(float along){
                int n=line.Length-1;float f=Wrap(along)/2;int i=Mathf.Min((int)f,n-1);
                return Vector2.LerpUnclamped(line[(i+1)%n]-line[(i+n-1)%n],line[(i+2)%n]-line[i],f-i).normalized;
            }
            public Vector2 Beside(float along,float across){var w=Way(along);return Point(along)+new Vector2(-w.y,w.x)*across;}
            // Where on the line a map point is, looking only near 'last' (unwrapped, and so is the answer).
            public float Project(Vector2 map,float last,float window,out float across){
                float best=1e18f,found=last;across=0;
                for(float d=-window;d<=window;d+=2){
                    float a=last+d;Vector2 p=Point(a),q=Point(a+2),ab=q-p;
                    float t=Mathf.Clamp01(Vector2.Dot(map-p,ab)/Mathf.Max(1e-6f,ab.sqrMagnitude));
                    float far=(map-p-ab*t).sqrMagnitude;
                    if(far<best){best=far;found=a+t*2;var off=map-p;across=Mathf.Sqrt(far)*Mathf.Sign(ab.x*off.y-ab.y*off.x);}
                }
                return found;
            }
            public float Nearest(Vector2 map){
                float best=1e18f,at=0;
                for(int i=0;i<line.Length-1;i++){float d=(line[i]-map).sqrMagnitude;if(d<best){best=d;at=i*2;}}
                return at;
            }

            // ---- each frame
            public void Tick(float dt){
                Cost.Restart();
                frameCost=0;
                if(dt>0){
                    DayCount();
                    if((look-=dt)<=0){
                        look=.5f;
                        float d=(g.player-middle).magnitude-reach;
                        if(step==0&&d<Near)step=1;
                        else if(step>0&&d>Far&&Now==State.Idle&&act==0&&coop29Number==0)Unbuild();
                    }
                }
                if(!Built){
                    if(step>0&&dt>0)Building();
                    Cost.Stop();frameCost=Cost.Elapsed.TotalMilliseconds;
                    if(dt>0){CostSum+=frameCost;CostFrames++;if(frameCost>CostMost)CostMost=frameCost;}
                    return;
                }
                if(dt>0){
                    phase=Meet23.At(g.coop16On?0:Day,Valley.Hour,out int number,out into);
                    if(phase!=Meet23.Phase.Closed)meet=number;
                    Fading(dt);
                    if(SaidLeft>0)SaidLeft-=dt;
                    if(NamesLeft>0)NamesLeft-=dt;
                    if(talkWait>0)talkWait-=dt;
                    switch(Now){
                        case State.Idle:Watching(dt);Look();break;
                        case State.Card:if(!swapped)Watching(dt);Card();break;
                        case State.Count:Counting(dt);break;
                        case State.Run:Running(dt);break;
                        case State.Results:Results(dt);break;
                    }
                    CarsTick(dt);
                    // Out of sight until the first race is worked out, so that none is seen to jump. Once seen, they stay.
                    if(!carRoot.activeSelf&&(race!=null||made23==null)){
                        carRoot.SetActive(true);
                        foreach(var c in cars)foreach(var t in c.trails)t.Clear();
                    }
                }
                Cost.Stop();frameCost=Cost.Elapsed.TotalMilliseconds;
            }

            public void Late(float dt){
                if(!Built){Hud.Hide();return;}
                Cost.Restart();
                CarsDraw(dt);
                DressTick(dt);
                Hud.Sync();
                Cost.Stop();
                double all=frameCost+Cost.Elapsed.TotalMilliseconds;
#if AMHERST_TESTS
                if(all>5)Debug.Log("PROBE live slow frame "+all.ToString("0.0")+" ms: tick "+frameCost.ToString("0.0")+", made "+made+", race at "+(race!=null?race.Time:0).ToString("0.0")+", state "+Now);
#endif
                if(dt>0){CostSum+=all;CostFrames++;if(all>CostMost)CostMost=all;if(all>Longest&&black<=0)Longest=all;}   // nobody sees a long frame on a black screen
            }

            int sleep124Circuit;
            internal void Days124ForgetCircuit()=>lastHour=-1;
            void DayCount(){
                if(Rally21.SkyHeld)return;
                float hour=Valley.Hour;
                if(g.Sleep124Passed(ref sleep124Circuit)||Homes16Host.Homes16CrossedMidnight(lastHour,hour)){Day++;Save();}
                lastHour=hour;
            }

            // One part a frame: what stands there, the engine sound, each car, then everything to its place.
            int step;
            void Building(){
                if(step==1)DressBuild();
                else if(step==2)CarsStart();
                else if(step<3+Cars)cars[step-3]=MakeCar(step-3);
                else{Built=true;CarsPlace();raceFor=int.MinValue;return;}
                step++;
            }
            void Unbuild(){
                if(step==0)return;
                CarsDrop();DressDrop();
                Settle();
                race=null;raceOwn=false;made23=null;entry=null;swapped=false;raceFor=int.MinValue;Built=false;step=0;Hud.Hide();
            }
            // The race the player is in takes as long to work out as a watched one: it is made while the card is up.
            Task<Race23> entry;int entryFor;
            Task<Race23> Entry(){
                if(entry==null||entryFor!=meet){
                    var course=track;int seed=Meet23.Seed(meet);
                    entryFor=meet;entry=Task.Run(()=>new Race23(course,seed,true));
                }
                return entry;
            }

            // ---- the race everybody can watch
            void Watching(float dt){
                if(Coop29Remote)return;
                if(alone){
                    Clock+=dt;Advance(Clock,true);
                    if(race.Over)Settle();
                    return;
                }
                if(phase==Meet23.Phase.Closed){
                    if(race!=null&&raceFor!=meet){race=null;}
                    return;
                }
                float target=phase==Meet23.Phase.Gather?-5:phase==Meet23.Phase.Grid?Mathf.Max(-5,into-15):
                    phase==Meet23.Phase.Race?into:225+into;
                // The race the player was in is over for this meet.
                if(meet==joinedMeet&&(raceOwn||race==null))return;
                bool fresh=race==null||raceFor!=meet||raceOwn||race.Time>target+2;
                // Someone who comes near, or a clock that was put on: the cars are where they belong at once. Else they drive there.
                placeDue|=race==null||Mathf.Abs(target-lastTarget)>20&&!(meet==raceFor+1&&into<5);
                lastTarget=target;
                if(fresh){
                    // Working out a race takes some 60 ms, so another thread does it; the cars stay as they are till then.
                    if(made23==null||madeFor!=meet||made23.IsCompleted&&made23.Result.Time>target+2){
                        var course=track;int seed=Meet23.Seed(meet);float until=target;
                        madeFor=meet;
                        made23=Task.Run(()=>{var r=new Race23(course,seed,false);r.Run(until);return r;});
                    }
                    if(!made23.IsCompleted)return;
                    race=made23.Result;made23=null;raceFor=meet;raceOwn=false;
                    Array.Copy(race.Cars,was,Cars);
                    CarsNewRace();
                }
                Advance(target,!fresh&&target-race.Time<1);
                if(placeDue){placeDue=false;CarsPlace();}
            }

            void Advance(float target,bool heard){
                if(Coop29Remote)return;
                while(!race.Over&&race.Time<target-1e-4f){
                    Array.Copy(race.Cars,was,Cars);
                    if(alone){
                        var left=g.walking?g.parked:g.player;
                        Along=Project(left,Along,30,out Across);
                        race.Obstacle(Mathf.Abs(Across)<Circuit23.Half+2&&(left-Point(Along)).sqrMagnitude<30*30,Along,Across,g.walking?0:Pace());
                    }else if(raceOwn){
                        // Race23 takes the player's place only within 40 m of where it has them.
                        race.Player(Along,Across,Pace());
                    }
                    Coop29Drivers();
                    race.Step();
                    HoldLoose();
                    if(heard)Yield();
                    if(heard)Hear();
                }
                alpha=race.Over?1:Mathf.Clamp01(1-(race.Time-target)/Tick_);
            }
            // The player's speed along the course: rolling back, or the wrong way round, is not driving on.
            float Pace()=>g.speed*(Vector2.Dot(WorldData.Direction(g.heading),Way(Along))<0?-1:1);
            // The car of a race index, between two ticks.
            public void Between(int i,out float along,out float across,out float speed,out float slew,out bool braking){
                ref var a=ref was[i];ref var b=ref race.Cars[i];
                along=Mathf.LerpUnclamped(a.along,b.along,alpha);across=Mathf.LerpUnclamped(a.across,b.across,alpha);
                speed=Mathf.LerpUnclamped(a.speed,b.speed,alpha);
                slew=a.slew+Mathf.DeltaAngle(a.slew*Mathf.Rad2Deg,b.slew*Mathf.Rad2Deg)*Mathf.Deg2Rad*alpha;
                braking=b.braking;
            }

            void Hear(){
                for(int k=0;k<race.NewsCount;k++){
                    var news=race.News[k];
                    if(news.kind==RaceEvent23.Pass){
                        Cheer(news.who);
                        if(raceOwn&&!alone&&(news.who==Me||news.other==Me)){
                            NamesLeft=3;
                            int rival=news.who==Me?news.other:news.who,id=race.Cars[rival].driver;
                            if(id>=0)Say(id,news.who==Me?Race23.Drivers[id].passed:Race23.Drivers[id].passing,false);
                        }
                    }else if(news.kind==RaceEvent23.Spin){
                        Cheer(news.who,spin:true);
                        if(!raceOwn||alone)continue;
                        int id=news.who<Cars?race.Cars[news.who].driver:-1;
                        if(id>=0)Say(id,Race23.Drivers[id].spun,false);
                    }else if(news.kind==RaceEvent23.Go){Wave();if(raceOwn&&!alone)Play(go);}
                    else if(news.kind==RaceEvent23.Finish){Wave();Cheer(news.who,finish:true);}
                }
            }

            public void Say(int id,string[] lines,bool big){
                if(!big&&talkWait>0)return;
                lineStep++;
                Say(Race23.Drivers[id].name,lines[(lineStep*7+(int)(Time.unscaledTime*3))%lines.Length]);
            }
            public void Say(string who,string text){
                Who=who;Said=text;talkWait=8;SubStamp++;
                Transform face127Head=null;
                for(int i=0;i<Cars;i++)if(Race23.Drivers[i].name==who){
                    face127Head=people[FirstDriver+i]?.rig?.head;break;
                }
                SaidLeft=Named76(Racer76(who),text,4.5f,Valley.CamPos,true,face127Head:face127Head);
            }

            // ---- taking part
            public Vector2 StartSpot=>Point(L-34);               // behind the last grid place, where no race car stands
            void Look(){
                if(coop29Number!=0||Organizer30Look())return;
                if(act!=0)return;
                if(!InReach()||g.walking||Mathf.Abs(g.speed)>2||g.Busy21()!=null||joinedMeet==meet){
                    if((g.player-StartSpot).sqrMagnitude<GridReach*GridReach&&g.Card21(Cmd.Interact))
                        g.Hint132Notice(g.Busy21()??(!InReach()||joinedMeet==meet||g.walking?
                            "Talk to Marge at the paddock   {Use}":Hint132Stop));
                    return;
                }
                Organizer=false;StagePick=-1;Now=State.Card;CardStamp++;Entry();
                Choice=Rally21.Is(g.Body21)?0:Rally21.Vetta-Rally21.Pippin+1;
                Timed=false;
            }
            bool InReach()=>(phase==Meet23.Phase.Gather||phase==Meet23.Phase.Grid)&&(g.player-StartSpot).sqrMagnitude<GridReach*GridReach;
            void Card(){
                if(coop29Asking)return;
                if(act!=0||swapped)return;                              // the screen is going black, or the car is moved already
                if(Organizer){Organizer30Card();return;}
                if(g.walking||!InReach()||Mathf.Abs(g.speed)>3||g.Busy21()!=null){Now=State.Idle;return;}
                if(g.Card21(Key.Comma)){Choice=(Choice+1)%4;CardStamp++;}
                if(g.Card21(Key.Period)){Timed=!Timed;CardStamp++;}
                if(g.Card21(Key.E))Act(1);
            }
            public bool Masks(Key k)=>k==Key.E?Now==State.Card||Now==State.Results||Offer30:
                k==Key.R?Now==State.Count||Now==State.Run:
                Now==State.Card&&(k==Key.Comma||k==Key.Period);

            void Act(int what){
                if(what==1&&g.coop16On&&!Timed){Coop29Enter();return;}
                act=what;fadingOut=true;
            }
            void Fading(float dt){
                if(black>0){black-=Mathf.Min(dt,.05f);return;}
                if(act==0){fade=Mathf.MoveTowards(fade,0,dt*4);return;}
                fade=Mathf.MoveTowards(fade,fadingOut?1:0,dt*4);
                if(!fadingOut||fade<1)return;
                // The screen stays black until the race is there.
                if(act==1&&!swapped&&!Timed&&!Entry().IsCompleted)return;
                // Two dark frames for a start: the car first, the race cars in the next.
#if AMHERST_TESTS
                var part=System.Diagnostics.Stopwatch.StartNew();
                if(act==1)Debug.Log("PROBE live start frame: "+(swapped?"race cars":"player car"));
#endif
                if(act==1&&!swapped){swapped=Swap();
#if AMHERST_TESTS
                    Debug.Log("PROBE live start player car "+part.Elapsed.TotalMilliseconds.ToString("0.0")+" ms");
#endif
                    if(!swapped){Coop29Exit();act=0;fadingOut=false;black=.3f;}return;}
                int what=act;act=0;fadingOut=false;black=.3f;
                if(what==1){
                    Ready();
#if AMHERST_TESTS
                    Debug.Log("PROBE live start race cars "+part.Elapsed.TotalMilliseconds.ToString("0.0")+" ms");
#endif
                }else if(what==2)PutBack();
                else GiveBack();
            }

            bool swapped;
            // The player into the grid place, in their own car or one on loan.
            bool Swap(){
                if(Now!=State.Card||g.walking&&(!Organizer||Choice==0)||Organizer&&!Organizer30Allowed()){Now=State.Idle;return false;}
                float along=Timed?-8:-6-Me*3.5f,across=Timed?0:(Me%2==0?-1.6f:1.6f);
                if(!Timed&&coop29Grid>=0){
                    along=SlotAlong(coop29Grid)-L;
                    across=SlotAcross(coop29Grid);
                }
                Vector2 at=Beside(along,across);float bearing=WorldData.Heading(Way(along));
                loaned=Choice>0;
                if(loaned){
                    bool lent=false;int body=Rally21.Pippin+Choice-1;
                    KeepRoute(()=>lent=g.Lend21(body,at,bearing));
                    if(!lent){g.Tell("No car on loan right now",3);Now=State.Idle;loaned=false;return false;}
                }else g.SetPlace21(at,bearing);
                Rally21.Held=true;
                Along=along;Across=across;OffTime=StopTime=stuckTime=0;Place=Paid=0;BeatDanny=false;Ended="";
                Clock=-5;TimedDone=false;LapNow=1;LapStart=0;BestLap=LastLap=0;
                Settle();joinedMeet=meet;made23=null;placeDue=false;
                return true;
            }
            // The car changes hands without a new route to the destination: plotting one across town takes several frames.
            void KeepRoute(System.Action swap){
                var kept=g.route;int to=g.target,at=g.next;float left=g.remaining;
                g.route=new System.Collections.Generic.List<Vector2>();g.target=-1;
                try{swap();}finally{g.route=kept;g.target=to;g.next=at;g.remaining=left;}
            }
            void Ready(){
                swapped=false;
                Now=State.Count;CardStamp++;
                Array.Clear(coop29Seats,0,Cars);
                coop29Copy=null;
                if(Timed){race=null;raceOwn=false;}
                else{
                    race=entry.Result;entry=null;raceFor=joinedMeet;raceOwn=true;
                    Array.Copy(race.Cars,was,Cars);
                }
                CarsNewRace();CarsPlace();
                Horn();
            }

            public int Lamps=>Mathf.Clamp(Mathf.FloorToInt(Clock+5),0,5);
            void Counting(float dt){
                if(Left())return;
                if(act!=0)return;
                int before=Lamps;
                if(!Coop29Remote)Clock+=dt;
                if(Lamps>before&&Clock<0)Play(beep);
                if(race!=null)Advance(Mathf.Min(Clock,0),false);
                if(Clock<0)return;
                Rally21.Held=false;Now=State.Run;Wave();
                Play(go);
            }

            bool Left(){
                if(g.walking||loaned&&g.Lent21<0){Stop("You left the car");return true;}
                if(g.Card21(Cmd.LeaveRace)){Stop("Race left");return true;}
                var busy=g.Busy21();
                if(busy!=null){Stop(busy);return true;}
                return false;
            }

            void Running(float dt){
                if(Left())return;
                Clock+=dt;
                float last=Along;
                Along=Project(g.player,Along,30,out Across);
                float speed=Mathf.Abs(g.speed);
                OffTime=Mathf.Abs(Across)>Circuit23.Half+3?OffTime+dt:0;
                // Standing with a foot on the pedal is being stuck (against a wreck, a post): set back on the course.
                // Only a car that is left standing has stopped.
                bool still=speed<1&&Clock>4,pushing=Mathf.Abs(g.throttle)>.2f;
                StopTime=still&&!pushing?StopTime+dt:0;
                stuckTime=still&&pushing&&act==0?stuckTime+dt:0;
                if(stuckTime>=StuckFor){
#if AMHERST_TESTS
                    int by=0;for(int i=1;i<Cars;i++)if((cars[i].map-g.player).sqrMagnitude<(cars[by].map-g.player).sqrMagnitude)by=i;
                    Debug.Log("PROBE live stuck at "+g.player+" race "+Clock.ToString("0.0")+" s, "+Across.ToString("0.0")+" m off the line, nearest car "+by+" "+(cars[by].map-g.player).magnitude.ToString("0.0")+" m mode "+cars[by].mode+(cars[by].retired?" wreck":""));
#endif
                    stuckTime=0;g.Tell("Back on the course",3);Act(2);
                }
                if(OffTime>=OffFor){Stop("You left the course");return;}
                if(StopTime>=StopFor){Stop("You stopped");return;}
                if(act==0&&g.Card21(Key.R))Act(2);
                if(Timed){
                    if(Along>=L*LapNow&&last<L*LapNow){
                        LastLap=Clock-LapStart;LapStart=Clock;Play(beep);
                        if(BestLap<=0||LastLap<BestLap)BestLap=LastLap;
                        if(++LapNow>Race23.Laps){LapNow=Race23.Laps;FinishTimed();}
                    }
                    return;
                }
                Advance(Clock,true);
                Place=race.Cars[Coop29Me].place;
                if(race.Cars[Coop29Me].finish>0||race.Over)Finish();
            }
            void PutBack(){
                if(Now!=State.Count&&Now!=State.Run)return;
                g.SetPlace21(Point(Along),WorldData.Heading(Way(Along)));
                Across=0;OffTime=StopTime=stuckTime=0;
            }

            // The car ahead in seconds, for the screen.
            public float GapAhead(){
                if(race==null||Place<=1)return 0;
                ref var front=ref race.Cars[race.Order[Place-2]];
                return (front.along-race.Cars[Coop29Me].along)/Mathf.Max(10,Mathf.Abs(g.speed));
            }

            void Finish(){
                ref var me=ref race.Cars[Coop29Me];
                Place=me.place;
                bool finished=me.finish>0;
                BeatDanny=false;
                int danny=-1;
                for(int i=0;i<Me;i++)if(race.Cars[i].driver==0)danny=i;
                if(finished&&danny>=0&&race.Cars[danny].place>Place)BeatDanny=true;
                Paid=finished?Race23.Pay(Place,BeatDanny):0;
                if(Paid>0)g.StreetPay(Paid,"circuit race");
                if(BeatDanny)DannyLost++;
                standingsDue=true;
                Save();
                Speak();
                Results_();
                if(race.Over)Standings();
            }
            // The others may still be on the road when the player is in: points go by the order at the end.
            bool standingsDue;
            internal bool Settled=>!standingsDue;
            void Standings(){
                standingsDue=false;
                for(int i=0;i<Cars;i++){
                    int who=i==Coop29Me?Cars:race.Cars[i].driver;
                    if(who<0)continue;
                    if(i==Coop29Me&&race.Retired&&race.Cars[Coop29Me].finish<=0)continue;      // left it: no points for them
                    Points[who]+=Race23.Points(race.Cars[i].place);
                }
                Save();ResultStamp++;BoardWrite();
            }
            void Speak(){
                // Danny has the word most often, then Bah.
                bool danny=Has(0),bah=Has(1);
                int id=danny&&(!bah||(meet&3)!=0)?0:bah?1:race.Cars[race.Order[0]].driver;
                if(id<0)id=race.Cars[race.Order[1]].driver;
                int slot=-1;for(int i=0;i<Me;i++)if(race.Cars[i].driver==id)slot=i;
                if(slot<0||id<0)return;
                Say(id,race.Cars[slot].place<race.Cars[Coop29Me].place?Race23.Drivers[id].won:Race23.Drivers[id].lost,true);
                if(SaidLeft==4.5f)SaidLeft=8;
            }
            bool Has(int driver){for(int i=0;i<Me;i++)if(race.Cars[i].driver==driver)return true;return false;}
            void FinishTimed(){
                TimedDone=true;
                bool record=Record<=0||BestLap<Record;
                Paid=record?60:20;Place=0;
                if(record)Record=BestLap;
                g.StreetPay(Paid,"circuit lap");
                Save();
                Results_();
            }
            void Results_(){
                Rally21.Held=false;Now=State.Results;resultsAge=0;ResultStamp++;Play(go);
                BoardWrite();
            }
            void Results(float dt){
                resultsAge+=dt;
                if(race!=null){Clock+=dt;Along=Project(g.player,Along,30,out Across);Advance(Clock,true);if(standingsDue&&race.Over)Standings();}
                if(act!=0)return;
                if(resultsAge>1&&(g.Card21(Key.E)||resultsAge>(loaned?60:25))||g.walking||!loaned&&Mathf.Abs(g.speed)>12&&resultsAge>4){
                    if(loaned)Act(3);else Close();
                }
            }
            void GiveBack(){
                if(loaned&&g.Lent21>=0&&!g.walking)KeepRoute(()=>g.GiveBack21(Beside(L-28,-7),WorldData.Heading(Way(L-28))));
                loaned=false;Close();
            }
            void Close(){
                if(Coop29Remote&&coop29Number!=0&&Now==State.Results&&standingsDue&&!race.Over&&race.Cars[Coop29Me].finish>0){
                    Now=State.Idle;loaned=false;CardStamp++;return;     // hidden: seat and points wait for the last board (Coop29Field)
                }
                if(coop29Number!=0&&(Coop29Remote||race==null||!raceOwn||race.Cars[Coop29Me].finish<=0||race.Over)){
                    if(Coop29Remote){raceOwn=false;standingsDue=alone=false;}
                    Coop29Exit();
                }
                if(coop29Number==0&&Now==State.Results)coop29Grid=-1;
                // Whoever leaves early leaves only their own race: the others drive theirs to the end.
                if(race!=null&&raceOwn&&!race.Over&&!Coop29Remote){alone=standingsDue=true;race.Retire();}
                Now=State.Idle;loaned=false;CardStamp++;
            }
            // The race that went on alone is over, or nobody is there to see its end: then it is worked out.
            void Settle(){
                if(standingsDue&&race!=null){if(!race.Over)race.Run(race.Time+300);Standings();}
                standingsDue=alone=false;
            }

            public void Stop(string why){
                Ended=why;Rally21.Held=false;swapped=false;
                if(why.Length>0)g.Tell(why,4);
                act=0;fadingOut=false;
                if(loaned&&g.street13Stars==0&&g.Lent21>=0&&!g.walking)KeepRoute(()=>g.GiveBack21(Beside(L-28,-7),WorldData.Heading(Way(L-28))));
                Close();
            }

            // ---- map and words
            public string Status(){
                var at=Meet23.At(g.coop16On?0:Day,Valley.Hour,out _,out _);
                if(at==Meet23.Phase.Grid||at==Meet23.Phase.Race)return "race on now";
                float hour=Valley.Hour;
                // A meet every two and a half hours from 9; the lights go out half an hour (60 s) into it.
                for(int i=0;i<5;i++){float start=9.5f+i*2.5f;if(hour<start)return "next race "+Time_(start);}
                return "next race "+Time_(9.5f);
            }
            static string Time_(float hour){int m=Mathf.RoundToInt(hour*60);return (m/60)+":"+(m%60).ToString("00");}

            // ---- saving
            public string Pack(){
                var inv=CultureInfo.InvariantCulture;
                var t=new StringBuilder("1|").Append(Day).Append('|').Append(DannyLost).Append('|').Append(Record.ToString("0.###",inv));
                foreach(int p in Points)t.Append('|').Append(p);
                return t.ToString();
            }
            public bool Unpack(string text){
                var p=(text??"").Split('|');
                if(p.Length<4+Points.Length||p[0]!="1")return false;
                int.TryParse(p[1],out Day);int.TryParse(p[2],out DannyLost);
                float.TryParse(p[3],NumberStyles.Float,CultureInfo.InvariantCulture,out Record);
                for(int i=0;i<Points.Length;i++)int.TryParse(p[4+i],out Points[i]);
                return true;
            }
            // A test writes only when it is this part's own test.
            bool Keeps=>!g.Testing21||Valley.Has("-live23Probe");
            void Save(){
                if(!Keeps)return;
                g.Street13StageCash();
                U4Save.Set(SaveKey,Pack());U4Save.Flush();
            }
            void Load(){if(Keeps&&U4Save.Get(SaveKey)!=null)Unpack(U4Save.Get(SaveKey));}
        }
    }
}
