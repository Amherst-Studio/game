using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

// Six street races on real roads. Digit 8 starts one at its gate, 9 leaves it.
namespace Amherst
{
    public sealed partial class Side15Host
    {
        const int Side15RaceCount=6,Side15RivalCount=3,Side15GateMax=16,Side15LookAhead=8;
        static readonly string[] Side15RaceName={
            "Mill River sprint","South East loop","Night lantern run","Russell Street dash","Campus ring","Pleasant Street sprint"
        };
        static readonly int[] Side15RacePrize={180,220,260,300,240,200};

        bool side15RaceOn,side15RaceBuilt;
        int side15Race=-1,side15RaceGate,side15RacePlace,side15NearRace=-1;
        float side15RaceClock,side15RaceCount,side15RaceBestShown;
        readonly List<Vector2>[] side15RacePath=new List<Vector2>[Side15RaceCount];
        readonly Vector2[] side15RaceStart=new Vector2[Side15RaceCount];
        readonly float[] side15RaceHead=new float[Side15RaceCount];
        readonly bool[] side15RaceNight=new bool[Side15RaceCount];
        readonly bool[] side15RaceLoop=new bool[Side15RaceCount];
        readonly Vector2[] side15Gate=new Vector2[Side15GateMax];
        readonly float[] side15GateHead=new float[Side15GateMax];
        readonly float[] side15GateAlong=new float[Side15GateMax];
        int side15GateCount;
        readonly Side15Rival[] side15Rival=new Side15Rival[Side15RivalCount];
        float[] side15PathCum=new float[256];
        float side15PathTotal;
        float side15PlayerAlong,side15Hold;
        string side15RaceLine="",side15RaceSub="";
        int side15RaceStamp=-1;
        Material side15ArchMat;
        Material side15FleetGlass,side15FleetAlloy;
        readonly Material[] side15FleetPaint=new Material[6];
        readonly Mesh[] side15FleetPane=new Mesh[6],side15FleetTire=new Mesh[6];
        readonly float[] side15FleetRadius=new float[6],side15FleetTrack=new float[6],side15FleetFront=new float[6],side15FleetBack=new float[6];
        bool side15FleetReady,side15PlayProbe;

        sealed class Side15Rival
        {
            public Vector2 map,forward;
            public float speed,travel,along,wasSpeed,finishClock;
            public int gate,shape,paint,pathIndex,rank,tries;
            public float best,stall,nextTry;
            public float mark,net,nextGive;          // net progress along the course, see Side15RivalNet
            public bool done,finished;
            public Motion18 motion;
        }

        void Side15RacesStart(Homecoming game){
            for(int i=0;i<Side15RivalCount;i++)side15Rival[i]=new Side15Rival();
            for(int i=0;i<Side15RaceCount;i++)side15RacePath[i]=new List<Vector2>(160);
            Side15MakeArchMat();
            Side15MakeFleetLook();
            Side15BuildRaces(game);
            if(side15Probe)side15Probed=true;
        }

        void Side15BuildRaces(Homecoming game){
            var data=game.TownData;
            if(data==null||data.roads==null)return;
            Vector2 russell=Side15RoadPoint(data,"Russell",new Vector2(-3307,3814));
            Vector2 campus=Side15RoadPoint(data,"Massachusetts",new Vector2(-1155,83));
            Vector2 pleasant=Side15RoadPoint(data,"Pleasant",new Vector2(-400,1500));
            Vector2 mill=Side15RoadPoint(data,"Mill",new Vector2(-250,-400));
            Vector2 south=Side15RoadPoint(data,"South East",new Vector2(200,-200));
            Vector2 east=Side15RoadPoint(data,"East Pleasant",new Vector2(80,-900));
            Side15FillSprint(game,0,mill,mill+new Vector2(420,-180),false,false);
            Side15FillLoop(game,1,south,south+new Vector2(260,40),south+new Vector2(80,-240));
            Side15FillSprint(game,2,pleasant,pleasant+new Vector2(40,-520),true,false);
            Side15FillSprint(game,3,russell,russell+new Vector2(780,220),false,false);
            Side15FillLoop(game,4,campus,campus+new Vector2(220,80),campus+new Vector2(-40,240));
            Side15FillSprint(game,5,east,east+new Vector2(-80,-460),false,false);
            side15RaceBuilt=true;
        }

        static Vector2 Side15RoadPoint(WorldData data,string token,Vector2 fallback){
            float best=float.PositiveInfinity;Vector2 found=fallback;bool hit=false;
            for(int i=0;i<data.roads.Length;i++){
                var road=data.roads[i];
                if(road==null||road.name==null||road.points==null||road.points.Length<2)continue;
                if(road.name.IndexOf(token,System.StringComparison.OrdinalIgnoreCase)<0)continue;
                var p=road.points[road.points.Length/2];
                float d=(p-fallback).sqrMagnitude;
                if(d<best){best=d;found=p;hit=true;}
            }
            if(hit)return found;
            // Longest road of a useful class, nearest the fallback.
            for(int i=0;i<data.roads.Length;i++){
                var road=data.roads[i];
                if(road==null||road.points==null||road.points.Length<4||road.type<2)continue;
                var p=road.points[road.points.Length/2];
                float d=(p-fallback).sqrMagnitude;
                if(d<best){best=d;found=p;}
            }
            return found;
        }

        void Side15FillSprint(Homecoming game,int race,Vector2 a,Vector2 b,bool night,bool loop){
            var path=side15RacePath[race];path.Clear();
            Side15AppendRoute(game,path,a,b);
            if(path.Count<2){path.Add(a);path.Add(b);}
            side15RaceStart[race]=path[0];
            side15RaceHead[race]=path.Count>1?WorldData.Heading(path[1]-path[0]):0;
            side15RaceNight[race]=night;side15RaceLoop[race]=loop;
        }

        void Side15FillLoop(Homecoming game,int race,Vector2 a,Vector2 b,Vector2 c){
            var path=side15RacePath[race];path.Clear();
            Side15AppendRoute(game,path,a,b);
            Side15AppendRoute(game,path,b,c);
            Side15AppendRoute(game,path,c,a);
            if(path.Count<2){path.Add(a);path.Add(b);path.Add(c);path.Add(a);}
            side15RaceStart[race]=path[0];
            side15RaceHead[race]=path.Count>1?WorldData.Heading(path[1]-path[0]):0;
            side15RaceNight[race]=false;side15RaceLoop[race]=true;
        }

        static void Side15AppendRoute(Homecoming game,List<Vector2> path,Vector2 from,Vector2 to){
            var leg=game.RouteBetween(from,to);
            if(leg==null||leg.Count==0){if(path.Count==0)path.Add(from);path.Add(to);return;}
            int start=path.Count>0?1:0;
            for(int i=start;i<leg.Count&&path.Count<1000;i++)path.Add(leg[i]);
        }

        void Side15RaceTryStart(Homecoming game){
            if(side15RaceOn||side15JobOn)return;
            if(game.Side15Walking){return;}
            int near=Side15NearestRace(game.Side15Player,22);
            if(near<0)return;
            if(Mathf.Abs(game.Side15Speed)>3.5f){game.Side15Tell("Stop at the gate to start");return;}
            Side15RaceBegin(game,near);
        }

        int Side15NearestRace(Vector2 map,float reach){
            int best=-1;float score=reach*reach;
            for(int i=0;i<Side15RaceCount;i++){
                if(side15RacePath[i]==null||side15RacePath[i].Count<2)continue;
                float d=(map-side15RaceStart[i]).sqrMagnitude;
                if(d<score){score=d;best=i;}
            }
            return best;
        }

        void Side15RaceBegin(Homecoming game,int race){
            game.Side15ClearRivals();
            side15Race=race;side15RaceOn=true;side15RaceGate=1;side15RaceClock=0;side15RaceCount=3.2f;side15RacePlace=1;
            if(side15RaceNight[race])Valley.RequestHour(21.4f,true);
            var path=side15RacePath[race];
            Side15BuildPathCum(path);
            Side15LayGates(race);
            var stand=game.Side15Player;
            side15PlayerAlong=Side15GateAlong(path,side15PathCum,side15GateAlong,side15GateCount,side15RaceGate,stand);
            // Single file ahead of the player, along the course and in its own lane.
            float slot=side15PlayerAlong+7.4f;
            for(int i=0;i<Side15RivalCount;i++){
                var r=side15Rival[i];
                r.shape=(race+i)%6;r.paint=i;
                r.speed=0;r.wasSpeed=0;r.travel=0;r.gate=1;r.done=false;r.finished=false;r.finishClock=float.PositiveInfinity;
                slot=Side15GridSlot(game,path,slot,r.shape,out r.map,out r.forward);
                r.along=r.best=r.mark=slot;r.net=0;r.nextGive=18;r.stall=0;r.nextTry=3;r.tries=0;r.rank=0;
                r.pathIndex=0;
                while(r.pathIndex<path.Count-2&&side15PathCum[r.pathIndex+1]<=slot)r.pathIndex++;
                game.Collide16RivalStall(i,0);
                slot+=6.1f;
            }
            Side15ChimePlay(side15RaceClip,.5f);
            game.Side15Tell(Side15RaceName[race]);game.Coop16RaceStarted(race);
            side15RaceStamp=-1;
        }

        float Side15GridSlot(Homecoming game,List<Vector2> path,float from,int shape,out Vector2 map,out Vector2 forward){
            for(int pass=0;pass<2;pass++){
                for(float s=from;s<from+(pass==0?30:90)&&s<side15PathTotal;s+=2){
                    Side15SamplePath(path,side15PathCum,s,out map,out float head);
                    forward=WorldData.Direction(head);
                    map=game.Side15OwnLane(map,forward);
                    if(game.Side15ClearFor(map,forward,shape))return s;
                }
                // Only what nobody can see is moved out of the way.
                Side15SamplePath(path,side15PathCum,from,out map,out float at);
                game.Side15ClearUnseenTraffic(map,60);
            }
            Side15SamplePath(path,side15PathCum,from,out map,out float last);
            forward=WorldData.Direction(last);map=game.Side15OwnLane(map,forward);
            Debug.LogWarning("AMHERST race grid: no free place");
            return from;
        }

        void Side15LayGates(int race){
            side15GateCount=0;
            var path=side15RacePath[race];
            if(path==null||path.Count<2)return;
            int last=path.Count-1;
            float spacing=Mathf.Max(90f,side15PathTotal/(Side15GateMax-1));
            side15Gate[0]=path[0];
            side15GateHead[0]=WorldData.Heading(path[1]-path[0]);
            side15GateAlong[0]=0f;
            side15GateCount=1;
            float next=0f;
            for(int i=1;i<last&&side15GateCount<Side15GateMax-1;i++){
                float walked=side15PathCum[i];
                if(walked>=next+spacing){
                    side15Gate[side15GateCount]=path[i];
                    side15GateHead[side15GateCount]=WorldData.Heading(path[i]-path[i-1]);
                    side15GateAlong[side15GateCount]=walked;
                    side15GateCount++;
                    next=walked;
                }
            }
            side15Gate[side15GateCount]=path[last];
            side15GateHead[side15GateCount]=WorldData.Heading(path[last]-path[last-1]);
            side15GateAlong[side15GateCount]=side15PathTotal;
            side15GateCount++;
        }

        void Side15RaceClear(bool told){
            if(told&&side15RaceOn&&side15Game!=null)side15Game.Side15Tell("Race left");
            side15RaceOn=false;side15Race=-1;side15RaceCount=0;side15GateCount=0;side15Hold=0;
            side15RaceLine="";side15RaceStamp=-1;
            side15Game?.Side15ClearRivals();
        }

        void Side15NoteDay(){
            float hour=Valley.Hour;
            if(side15DayHour>=0f&&Homes16Host.Homes16CrossedMidnight(side15DayHour,hour))System.Array.Clear(side15RacePaid,0,side15RacePaid.Length);
            side15DayHour=hour;
        }

        int Side15RaceRacers(Homecoming game,int race){
            if(game.Coop16Racing(race))return 1+game.Coop16RaceOthers(race);
            return 1+Side15RivalCount;
        }

        internal static bool Radar15RaceGate(out Vector2 gate){
            var s=side15Live;
            if(s==null||!s.side15RaceOn||s.side15GateCount<=0){gate=default;return false;}
            gate=s.side15Gate[Mathf.Clamp(s.side15RaceGate,0,s.side15GateCount-1)];
            return true;
        }

        internal static void Radar15ProbeRace(bool on,Vector2 gate){
            var s=side15Live;
            if(s==null)return;
            if(on){s.side15RaceOn=true;s.side15RaceGate=0;s.side15GateCount=1;s.side15Gate[0]=gate;}
            else s.Side15RaceClear(false);
        }

        static bool Side15RivalAhead(Side15Rival r,float mine,bool playerDone,float playerClock){
            if(r==null)return false;
            if(r.finished)return !playerDone||r.finishClock<playerClock;
            if(playerDone||r.done)return false;
            return r.along>mine+2;
        }

        void Side15RacesTick(Homecoming game,float dt){
            Side15NoteDay();
            side15NearRace=game.Side15Walking?-1:Side15NearestRace(game.Side15Player,28);
            if(!side15RaceOn||side15Race<0||dt<=0){Side15RaceText();return;}
            if(game.Side15Walking){Side15RaceClear(true);return;}
            // Co-op: the clock stops at the line and the result waits for the others' finish times.
            if(side15Hold>0){
                side15Hold-=dt;
                if(side15Hold<=0){
                    side15RacePlace=1;
                    game.Coop16RacePlace(side15Race,side15RaceGate,side15PlayerAlong,side15RaceClock,ref side15RacePlace);
                    Side15RaceFinish(game);
                }
                Side15RaceText();
                return;
            }
            // Trading paint with an opponent is racing, not a wreck.
            if(Side15HitHard(game)&&!game.Collide16RivalStruck){Side15RaceClear(false);game.Side15Tell("The race ends with the wreck");return;}
            if(side15RaceCount>0){
                side15RaceCount-=dt;
                Side15RaceText();
                return;
            }
            side15RaceClock+=dt;
            Side15DriveRivals(game,dt);
            var here=game.Side15Player;
            if(side15RaceGate<side15GateCount&&(here-side15Gate[side15RaceGate]).sqrMagnitude<14*14){
                side15RaceGate++;
                Side15ChimePlay(side15Chime,.3f);
            }
            bool playerDone=side15RaceGate>=side15GateCount;
            side15RacePlace=1;
            side15PlayerAlong=Side15GateAlong(side15RacePath[side15Race],side15PathCum,side15GateAlong,side15GateCount,side15RaceGate,here);
            float mine=side15PlayerAlong;
            if(!game.Coop16Racing(side15Race))
                for(int i=0;i<Side15RivalCount;i++)
                    if(Side15RivalAhead(side15Rival[i],mine,playerDone,side15RaceClock))side15RacePlace++;
            game.Coop16RacePlace(side15Race,side15RaceGate,mine,playerDone?side15RaceClock:float.PositiveInfinity,ref side15RacePlace);
            if(playerDone){
                game.Coop16RaceFinished(side15Race,side15RaceClock);
                if(game.Coop16Racing(side15Race))side15Hold=.5f;
                else Side15RaceFinish(game);
            }
            Side15RaceText();
        }

        float Side15RivalTopSpeed(int race,int n){
            float want=16f+n*1.1f;
            if(race==3)want+=4f;
            if(race>=0&&race<Side15RaceCount&&side15RaceNight[race])want-=1.5f;
            return want;
        }

        void Side15DriveRivals(Homecoming game,float dt){
            var path=side15RacePath[side15Race];
            if(path==null||path.Count<2||game.Coop16Racing(side15Race))return;
            var data=game.TownData;
            var line=side15Gate[side15GateCount-1];
            int finishedCount=0;
            for(int n=0;n<Side15RivalCount;n++)if(side15Rival[n].finished)finishedCount++;
            for(int n=0;n<Side15RivalCount;n++){
                var r=side15Rival[n];
                // Knocked loose: the body has it (Collide16.cs).
                if(game.Collide16RivalDown(n)){
                    Side15RivalGates(r,line,ref finishedCount);
                    if(r.gate>0&&r.gate<=side15GateCount&&r.along<side15GateAlong[r.gate-1])r.along=side15GateAlong[r.gate-1];
                    r.best=r.along;r.stall=0;r.nextTry=3;r.tries=0;game.Collide16RivalStall(n,0);
                    r.net+=dt;
                    continue;
                }
                if(r.done)continue;
                Side15RivalProgress(game,path,n,r,dt,ref finishedCount);
                int aim=Mathf.Min(path.Count-1,r.pathIndex+1);
                if(aim+1<path.Count&&(path[aim]-r.map).sqrMagnitude<14f*14f)aim++;
                var target=path[aim];
                float want=Side15RivalTopSpeed(side15Race,n);
                if(data!=null&&data.controls!=null&&game.RoadNear(r.map,out var road)){
                    int mph=data.controls.Speed(road.id,r.map,r.forward);
                    if(mph>0)want=Mathf.Min(want,mph*.44704f*1.05f);
                }
                if(aim+1<path.Count){
                    float bend=Mathf.Abs(Mathf.DeltaAngle(WorldData.Heading(path[aim]-r.map)*Mathf.Rad2Deg,WorldData.Heading(path[aim+1]-path[aim])*Mathf.Rad2Deg))*Mathf.Deg2Rad;
                    if(bend>.28f)want=Mathf.Min(want,7.5f+Vector2.Distance(r.map,path[aim])*.35f);
                }
                // Pushed out of its lane by a pass: aim just ahead on the course, not at a far corner of it.
                Side15SamplePath(path,side15PathCum,r.along,out var own,out float ownHead);
                if(r.finished)game.Collide16RivalCourse(n,default,default,default,default);          // the kerb is off the course
                else{
                    Side15SamplePath(path,side15PathCum,r.along+9f,out var further,out float aimHead);
                    game.Collide16RivalCourse(n,own,WorldData.Direction(ownHead),further,WorldData.Direction(aimHead));
                }
                if(!r.finished&&(r.map-own).sqrMagnitude>2*2)Side15SamplePath(path,side15PathCum,r.along+12f,out target,out _);
                // Over the line: on past the end of the course and into the kerb, clear of whoever comes after.
                if(r.finished){
                    want=Mathf.Min(want,6f);
                    Side15CourseEnd(path,r.map,out float past,out _,out var end,out var way);
                    target=end+way*(past+7f)+new Vector2(-way.y,way.x)*3.2f;
                }
                var kerbAim=target;
                game.Collide16RivalSteer(n,r.map,r.forward,r.speed,r.shape,ref want,ref target);
                if(r.finished)target=kerbAim;          // home: brake for what is there, but do not swing back out
                var to=target-r.map;
                r.wasSpeed=r.speed;
                r.speed=Mathf.MoveTowards(r.speed,want,(want<r.speed?14:7)*dt);
                if(game.Collide16RivalBacking(n)){to=WorldData.Direction(ownHead);}
                if(to.sqrMagnitude>.04f){
                    float facing=WorldData.Heading(r.forward);
                    float turn=Mathf.DeltaAngle(facing*Mathf.Rad2Deg,WorldData.Heading(to)*Mathf.Rad2Deg)*Mathf.Deg2Rad;
                    float rate=Mathf.Lerp(3.2f,1.5f,Mathf.Clamp01(r.speed/28))*dt;
                    facing+=Mathf.Clamp(turn,-rate,rate);
                    r.forward=WorldData.Direction(facing);
                }
                var next=r.map+r.forward*(r.speed*dt);
                if(!game.Collide16RivalMove(n,r.map,ref next,r.forward,ref r.speed,r.shape))continue;
                float stepDist=Vector2.Distance(r.map,next);
                r.travel+=stepDist;
                r.map=next;
                float maxStep=Mathf.Max(35f,stepDist*2.5f+15f);
                Side15AdvanceAlong(path,side15PathCum,r.map,maxStep,ref r.pathIndex,ref r.along);
                Side15RivalGates(r,line,ref finishedCount);
                if(r.finished){
                    // The first home goes furthest.
                    Side15CourseEnd(path,r.map,out float past,out float aside,out _,out _);
                    float park=18f-7f*r.rank;
                    if(past>=park&&aside>=2.3f||past>=park+4f){r.done=true;r.speed=r.wasSpeed=0;}
                }
            }
        }

        // Where a point stands against the end of the course: how far past it, and how far to the kerb side.
        void Side15CourseEnd(List<Vector2> path,Vector2 at,out float past,out float aside,out Vector2 end,out Vector2 way){
            end=path[path.Count-1];
            Side15SamplePath(path,side15PathCum,side15PathTotal-12f,out var back,out _);
            way=(end-back).normalized;
            past=Vector2.Dot(at-end,way);aside=Vector2.Dot(at-end,new Vector2(-way.y,way.x));
        }

        // The gates a rival has reached. The finish is the player's: every gate, the last within 14 m.
        void Side15RivalGates(Side15Rival r,Vector2 line,ref int finishedCount){
            if(r.finished)return;
            while(r.gate<side15GateCount-1&&(r.map-side15Gate[r.gate]).sqrMagnitude<16*16)r.gate++;
            if(r.gate<side15GateCount-1||(r.map-line).sqrMagnitude>=14*14)return;
            r.finished=true;r.finishClock=side15RaceClock;r.gate=side15GateCount;r.rank=finishedCount++;
            r.best=r.along;r.stall=0;r.nextTry=3;r.tries=0;
        }

        // Short of 25 m beyond its best place so far within 12 s, a rival is stuck, whatever it did in between.
        internal static bool Side15RivalNet(ref float mark,ref float net,float got,float dt){
            if(got>=mark+25f){mark=got;net=0;return false;}
            net+=dt;
            return net>=12f;
        }
        int side15Skips;

        // A rival must always get on. No 3 m gained along the course in 3 s: back off and take the other side.
        // Stuck (Side15RivalNet): the cars by it pull to the kerb; 6 s later the nearest backs up; at 25 s it is
        // moved on, where the player is not near enough to see it go.
        void Side15RivalProgress(Homecoming game,List<Vector2> path,int n,Side15Rival r,float dt,ref int finishedCount){
            float got=r.along;
            if(r.finished){Side15CourseEnd(path,r.map,out float past,out _,out _,out _);got=side15PathTotal+past;}
            if(got>r.best+3f){r.best=got;r.stall=0;r.nextTry=3;r.tries=0;}
            else r.stall+=dt;
            game.Collide16RivalStall(n,r.stall);
            // One that is home and cannot reach the kerb stays where it is.
            if(r.finished&&r.stall>6f){r.done=true;r.speed=r.wasSpeed=0;return;}
            if(!r.finished){
                float was=r.net;
                if(!Side15RivalNet(ref r.mark,ref r.net,got,dt))r.nextGive=18;
                else if((int)(r.net*2)!=(int)(was*2)){          // twice a second is often enough
                    if(was<12f)Debug.Log($"AMHERST race rival {n} stuck at {r.map.x:F1},{r.map.y:F1}: cars by it make way");
                    game.Collide16RivalMakeWay(n);
                    if(r.net>=r.nextGive&&game.Collide16RivalGiveUp(n)){r.nextGive=r.net+9;Debug.Log($"AMHERST race rival {n}: the car in its way backs up");}
                    if(r.net>=25f&&Side15RivalSkip(game,path,r,ref finishedCount,true)){
                        Debug.Log($"AMHERST race rival {n} moved past out of sight after {r.net:F1} s without net progress");
                        Side15RivalMoved(game,n,r);
                        return;
                    }
                }
            }
            if(r.stall<r.nextTry)return;
            r.tries++;
            if(r.stall>=8f&&Side15RivalSkip(game,path,r,ref finishedCount,false)){
                Debug.Log($"AMHERST race rival {n} moved past out of sight after {r.stall:F1} s");
                Side15RivalMoved(game,n,r);
                return;
            }
            if(r.stall>=8f&&game.Collide16RivalRetire(n))Debug.Log($"AMHERST race rival {n}: unseen car taken out of its way");
            game.Collide16RivalEscape(n,r.tries);
            r.nextTry=r.stall+6f;
            Debug.Log($"AMHERST race rival {n} backs off and tries the other side, try {r.tries} at {r.map.x:F1},{r.map.y:F1}");
        }
        void Side15RivalMoved(Homecoming game,int n,Side15Rival r){
            side15Skips++;
            r.best=r.mark=r.along;r.net=0;r.nextGive=18;r.stall=0;r.nextTry=3;r.tries=0;game.Collide16RivalStall(n,0);
        }

        // The first free place on its course further on, if the player sees neither it nor the rival go. 'far': it
        // has been stuck so long that being seen from over 60 m will do.
        bool Side15RivalSkip(Homecoming game,List<Vector2> path,Side15Rival r,ref int finishedCount,bool far){
            if(!game.Side15Hidden(r.map)&&!(far&&game.Side15FarOff(r.map)))return false;
            for(float s=r.along+9f;s<r.along+45f&&s<side15PathTotal;s+=3f){
                Side15SamplePath(path,side15PathCum,s,out var map,out float head);
                var forward=WorldData.Direction(head);
                map=game.Side15OwnLane(map,forward);
                if(!game.Side15Hidden(map)&&!(far&&game.Side15FarOff(map))||!game.Side15ClearFor(map,forward,r.shape))continue;
                r.travel+=(map-r.map).magnitude;
                r.map=map;r.forward=forward;r.speed=r.wasSpeed=0;r.along=s;
                while(r.pathIndex<path.Count-2&&side15PathCum[r.pathIndex+1]<=s)r.pathIndex++;
                while(!r.finished&&r.gate<side15GateCount-1&&side15GateAlong[r.gate]<=s)r.gate++;
                Side15RivalGates(r,side15Gate[side15GateCount-1],ref finishedCount);
                return true;
            }
            return false;
        }

        void Side15RaceFinish(Homecoming game){
            int place=side15RacePlace;
            int race=side15Race;
            float time=side15RaceClock;
            if(side15Best[race]<=0||time<side15Best[race])side15Best[race]=time;
            int racers=Side15RaceRacers(game,race);
            // Everyone else left a co-op race before the line: paid as a run alone, and no win.
            bool alone=game.Coop16Uncontested(race);
            if(alone){racers=1;place=0;}
            int last=racers>1?0:20;
            int pay=place==1?Side15RacePrize[race]:place==2?Side15RacePrize[race]/2:place==3?Side15RacePrize[race]/4:last;
            // A day is worth the full prize once: a better place later that day is topped up, a repeat pays a quarter.
            int full=pay;pay=Mathf.Max(full-side15RacePaid[race],full/4);
            side15RacePaid[race]=Mathf.Max(side15RacePaid[race],full);
            Side15Pay(game,pay,"race");
            if(place==1&&side15RaceWon[race]==0){side15RaceWon[race]=1;side15RaceWins++;}
            Side15ChimePlay(side15RaceClip,.6f);
            game.Side15Tell((place==1?"Won  $":"Finished  $")+pay+"   "+Side15Clock(time));
            Side15RaceClear(false);
        }

        void Side15BuildPathCum(List<Vector2> path){
            if(path==null||path.Count==0){side15PathTotal=0f;return;}
            if(side15PathCum.Length<path.Count)side15PathCum=new float[path.Count];
            side15PathCum[0]=0f;
            for(int i=1;i<path.Count;i++)
                side15PathCum[i]=side15PathCum[i-1]+Vector2.Distance(path[i-1],path[i]);
            side15PathTotal=side15PathCum[path.Count-1];
        }

        // Searches only from the last segment index a few segments ahead and caps arc-length advance,
        // so a loop or parallel leg never snaps progress to the finish line early.
        static void Side15AdvanceAlong(List<Vector2> path,float[] cum,Vector2 map,float maxStep,ref int segIndex,ref float along){
            if(path==null||path.Count<2)return;
            int lastSeg=path.Count-2;
            int from=Mathf.Clamp(segIndex,0,lastSeg);
            int to=Mathf.Min(lastSeg,from+Side15LookAhead);
            float baseAlong=Mathf.Min(along,cum[from+1]);
            float limit=baseAlong+maxStep;
            float best=float.PositiveInfinity;
            int bestSeg=from;
            float bestAlong=baseAlong;
            for(int i=from;i<=to;i++){
                if(i>from&&cum[i]>limit)break;
                var a=path[i];var ab=path[i+1]-a;
                float len=ab.magnitude;
                float t=len>1e-4f?Mathf.Clamp01(Vector2.Dot(map-a,ab)/(len*len)):0f;
                float cand=cum[i]+len*t;
                if(i>from&&cand>limit)continue;
                var q=a+ab*t;
                float d=(q-map).sqrMagnitude;
                if(d<best-1e-4f||(d<=best+1e-4f&&i>bestSeg)){best=d;bestSeg=i;bestAlong=cand;}
            }
            segIndex=bestSeg;
            along=bestAlong;
        }

        // Searches the nearest point on path only between the arc lengths of the last gate taken (gate-1)
        // and the next gate (gate). Returns at least gateAlong[gate-1] and at most gateAlong[gate].
        internal static float Side15GateAlong(List<Vector2> path,float[] cum,float[] gateAlong,int gateCount,int gate,Vector2 map,out int segIndex){
            segIndex=0;
            if(path==null||path.Count<2||cum==null||gateAlong==null||gateCount<2)return 0f;
            if(gate<=0)return 0f;
            int lastSeg=path.Count-2;
            if(gate>=gateCount){segIndex=lastSeg;return gateAlong[gateCount-1];}
            float minAlong=gateAlong[gate-1];
            float maxAlong=gateAlong[gate];
            float best=float.PositiveInfinity;
            float bestAlong=minAlong;
            int bestSeg=0;
            bool found=false;
            for(int i=0;i<=lastSeg;i++){
                float s0=cum[i],s1=cum[i+1];
                if(s1<minAlong-1e-4f||s1<=minAlong&&i<lastSeg)continue;
                if(s0>maxAlong+1e-4f||s0>=maxAlong&&found)break;
                var a=path[i];var ab=path[i+1]-a;
                float len=ab.magnitude;
                float t;
                if(len>1e-4f){
                    float tMin=s0<minAlong?Mathf.Clamp01((minAlong-s0)/len):0f;
                    float tMax=s1>maxAlong?Mathf.Clamp01((maxAlong-s0)/len):1f;
                    t=Mathf.Clamp(Vector2.Dot(map-a,ab)/(len*len),tMin,tMax);
                }else t=0f;
                float cand=Mathf.Clamp(s0+len*t,minAlong,maxAlong);
                var q=a+ab*t;
                float d=(q-map).sqrMagnitude;
                if(!found||d<best-1e-4f||(d<=best+1e-4f&&cand>bestAlong)){
                    found=true;best=d;bestAlong=cand;bestSeg=i;
                }
            }
            segIndex=bestSeg;
            return bestAlong;
        }
        internal static float Side15GateAlong(List<Vector2> path,float[] cum,float[] gateAlong,int gateCount,int gate,Vector2 map)
            =>Side15GateAlong(path,cum,gateAlong,gateCount,gate,map,out _);

        static float Side15Along(List<Vector2> path,Vector2 map){
            if(path==null||path.Count<2)return 0;
            float walked=0,best=float.PositiveInfinity,along=0;
            for(int i=1;i<path.Count;i++){
                var a=path[i-1];var ab=path[i]-a;
                float len=ab.magnitude;
                float t=len>1e-4f?Mathf.Clamp01(Vector2.Dot(map-a,ab)/(len*len)):0;
                var q=a+ab*t;
                float d=(q-map).sqrMagnitude;
                if(d<best){best=d;along=walked+len*t;}
                walked+=len;
            }
            return along;
        }

        static float Side15PathLength(List<Vector2> path){
            float n=0;if(path==null)return 0;
            for(int i=1;i<path.Count;i++)n+=Vector2.Distance(path[i-1],path[i]);
            return n;
        }

        static int Side15NearestIndex(List<Vector2> path,Vector2 map){
            int best=0;float score=float.PositiveInfinity;
            for(int i=0;i<path.Count;i++){
                float d=(path[i]-map).sqrMagnitude;
                if(d<score){score=d;best=i;}
            }
            return best;
        }

        static string Side15Clock(float seconds){
            int s=Mathf.Max(0,Mathf.FloorToInt(seconds));
            int cs=Mathf.FloorToInt((seconds-s)*100);
            return (s/60)+":"+(s%60).ToString("00")+"."+cs.ToString("00");
        }

        void Side15RaceText(){
            int stamp=side15RaceOn?(Mathf.FloorToInt(side15RaceClock*10)+side15RaceGate*1000+side15RacePlace*100000+(int)(side15RaceCount*10)*1000000):side15NearRace+7;
            if(stamp==side15RaceStamp)return;
            side15RaceStamp=stamp;
            if(side15RaceOn){
                if(side15RaceCount>0){
                    int n=Mathf.CeilToInt(side15RaceCount);
                    side15RaceLine=n>3?"READY":n.ToString();
                    side15RaceSub=Side15RaceName[side15Race];
                }else{
                    side15RaceLine=side15RacePlace+(side15RacePlace==1?"st":side15RacePlace==2?"nd":side15RacePlace==3?"rd":"th")+"   "+Side15Clock(side15RaceClock);
                    side15RaceSub="Gate "+Mathf.Min(side15RaceGate,side15GateCount)+" / "+side15GateCount+"    9 leaves";
                }
            }else if(side15NearRace>=0){
                side15RaceLine=Side15RaceName[side15NearRace];
                float best=side15Best[side15NearRace];
                side15RaceSub=best>0?("8 starts    best "+Side15Clock(best)):"8 starts the race";
            }else{side15RaceLine="";side15RaceSub="";}
        }

        void Side15DrawRivals(){
            if(!side15RaceOn||side15Game==null||side15Game.TownData==null||side15Game.Coop16Racing(side15Race))return;
            var data=side15Game.TownData;
            Side15MakeFleetLook();
            for(int i=0;i<Side15RivalCount;i++){
                var r=side15Rival[i];
                var pos=data.World(r.map,.02f);
                if(!Valley.Visible(pos,8))continue;
                var rot=data.Orientation(r.map,WorldData.Heading(r.forward));
                side15Game.Collide16RivalPose(i,ref pos,ref rot);
                var pose=Matrix4x4.TRS(pos,rot,Vector3.one);
                int shape=r.shape%6,paint=r.paint%3;
                var shell=side15Game.Side15Shell(shape);
                bool braking=r.speed+0.35f<r.wasSpeed||r.speed<1.2f;
                var body=side15FleetPaint[paint+(braking?3:0)];
                if(body==null)body=side15Paint[paint];
                r.motion.Step(in pose,side15FleetBack[shape]-side15FleetFront[shape],Valley.Dt);
                var leaning=r.motion.Body(in pose);
                if(shell!=null)Side15Put(shell,body,leaning);
                else Side15Put(side15Cube,side15Paint[paint],Matrix4x4.TRS(pos+Vector3.up*.6f,rot,new Vector3(1.8f,1.1f,4.4f)));
                if(side15FleetGlass!=null&&side15FleetPane[shape]!=null)Side15Put(side15FleetPane[shape],side15FleetGlass,leaning);
                Side15FleetWheels(shape,pose,rot,r.travel,in r.motion);
            }
        }

        void Side15FleetWheels(int shape,Matrix4x4 pose,Quaternion rot,float travel,in Motion18 motion){
            var tire=side15FleetTire[shape];
            var alloy=side15FleetAlloy!=null?side15FleetAlloy:side15WheelMat;
            if(tire==null||alloy==null){
                var pos=pose.GetColumn(3);
                Side15WheelAt(pos,rot,new Vector3(.78f,.34f,1.35f),travel);
                Side15WheelAt(pos,rot,new Vector3(-.78f,.34f,1.35f),travel);
                Side15WheelAt(pos,rot,new Vector3(.78f,.34f,-1.35f),travel);
                Side15WheelAt(pos,rot,new Vector3(-.78f,.34f,-1.35f),travel);
                return;
            }
            float radius=Mathf.Max(.12f,side15FleetRadius[shape]);
            var spin=Quaternion.AngleAxis(travel/radius*Mathf.Rad2Deg,Vector3.right);
            for(int wheel=0;wheel<4;wheel++){
                bool right=wheel%2==0;
                var center=new Vector3(right?side15FleetTrack[shape]:-side15FleetTrack[shape],radius,wheel<2?-side15FleetFront[shape]:-side15FleetBack[shape]);
                var turn=right?spin:spin*Quaternion.Euler(0,180,0);
                Side15Put(tire,alloy,pose*Matrix4x4.TRS(center,motion.Lead(wheel)*turn,Vector3.one));
            }
        }

        void Side15WheelAt(Vector3 pos,Quaternion rot,Vector3 local,float travel){
            var spin=rot*Quaternion.Euler(travel/.34f*Mathf.Rad2Deg,0,0);
            Side15Put(side15Wheel,side15WheelMat,Matrix4x4.TRS(pos+rot*local,spin,Vector3.one));
        }

        void Side15DrawGates(){
            if(side15Game==null||side15Game.TownData==null)return;
            var data=side15Game.TownData;
            if(side15RaceOn){
                int g=Mathf.Clamp(side15RaceGate,0,Mathf.Max(0,side15GateCount-1));
                if(side15GateCount>0)Side15ArchAt(data,side15Gate[g],side15GateHead[g]);
                if(side15RaceGate>0)Side15ArchAt(data,side15Gate[0],side15GateHead[0]);
            }else{
                for(int i=0;i<Side15RaceCount;i++){
                    if(side15RacePath[i]==null||side15RacePath[i].Count<2)continue;
                    if((Valley.PlayerMap-side15RaceStart[i]).sqrMagnitude>180*180)continue;
                    Side15ArchAt(data,side15RaceStart[i],side15RaceHead[i]);
                }
            }
        }

        void Side15MakeArchMat(){
            if(side15ArchMat!=null)return;
            side15ArchMat=Valley.NewMaterial("LitEmissive");
            if(side15ArchMat==null)return;
            side15ArchMat.SetColor("_BaseColor",new Color(.16f,.38f,.36f));
            LitGlow.Set(side15ArchMat,new Color(.18f,.52f,.48f)*36f);
            side15ArchMat.SetFloat("_Smoothness",.28f);
        }

        void Side15ArchAt(WorldData data,Vector2 map,float heading){
            var pos=data.World(map,0);
            if(!Valley.Visible(pos+Vector3.up*2,8))return;
            Side15MakeArchMat();
            var rot=data.Orientation(map,heading);
            var glow=side15ArchMat!=null?side15ArchMat:side15Glow;
            var mesh=side15Cube!=null?side15Cube:side15Arch;
            if(mesh==side15Arch){
                Side15Put(mesh,glow,Matrix4x4.TRS(pos,rot,new Vector3(.32f,.82f,.32f)));
                return;
            }
            // Thin posts and a slim lintel, drawn as unit cubes.
            Side15Put(mesh,glow,Matrix4x4.TRS(pos+rot*new Vector3(-3.25f,1.72f,0),rot,new Vector3(.11f,3.44f,.11f)));
            Side15Put(mesh,glow,Matrix4x4.TRS(pos+rot*new Vector3(3.25f,1.72f,0),rot,new Vector3(.11f,3.44f,.11f)));
            Side15Put(mesh,glow,Matrix4x4.TRS(pos+rot*new Vector3(0,3.38f,0),rot,new Vector3(6.62f,.10f,.11f)));
        }

        void Side15MakeFleetLook(){
            if(side15FleetReady)return;
            side15FleetReady=true;
            var glassSrc=Resources.Load<Material>("AutoGlass");
            if(glassSrc!=null)side15FleetGlass=new Material(glassSrc){name="side15 race glass"};
            side15FleetAlloy=Valley.NewMaterial("Lit");
            if(side15FleetAlloy!=null){side15FleetAlloy.SetColor("_BaseColor",new Color(.07f,.07f,.075f));side15FleetAlloy.SetFloat("_Smoothness",.35f);}
            var src=Resources.Load<TextAsset>("Afterhours/Cars/Traffic");
            var finish=Resources.Load<Material>("AutoFinish");
            if(src==null||finish==null)return;
            try{
                using(var input=new BinaryReader(new MemoryStream(src.bytes))){
                    if(input.ReadUInt32()!=0x32524143)return;
                    int entries=input.ReadInt32(),stock=input.ReadInt32();
                    if(entries<4||stock<1)return;
                    var baseColors=new Color32[entries];
                    var mask=new Color32[entries];
                    for(int i=0;i<entries;i++){
                        baseColors[i]=new Color32(input.ReadByte(),input.ReadByte(),input.ReadByte(),255);
                        mask[i]=new Color32(input.ReadByte(),input.ReadByte(),0,input.ReadByte());
                    }
                    var lights=new Color32[entries];var brakes=new Color32[entries];
                    for(int i=0;i<entries;i++)lights[i]=brakes[i]=new Color32(0,0,0,255);
                    lights[entries-2]=brakes[entries-2]=new Color32(168,160,146,255);
                    lights[entries-1]=new Color32(19,0,0,255);brakes[entries-1]=new Color32(255,3,1,255);
                    for(int j=0;j<stock;j++){input.ReadByte();input.ReadByte();input.ReadByte();}
                    Color[] rival={new Color(.72f,.18f,.14f),new Color(.16f,.28f,.62f),new Color(.82f,.74f,.28f)};
                    var maskTex=Side15FleetTable(mask,true);
                    var lampTex=Side15FleetTable(lights,true);
                    var brakeTex=Side15FleetTable(brakes,true);
                    for(int p=0;p<3;p++){
                        var cells=(Color32[])baseColors.Clone();
                        cells[0]=rival[p];
                        var palette=Side15FleetTable(cells,false);
                        side15FleetPaint[p]=Side15FleetPaintMat(finish,palette,maskTex,lampTex);
                        side15FleetPaint[p+3]=Side15FleetPaintMat(finish,palette,maskTex,brakeTex);
                    }
                    for(int i=0;i<6;i++){
                        input.ReadSingle();input.ReadSingle();
                        side15FleetRadius[i]=input.ReadSingle();
                        side15FleetTrack[i]=input.ReadSingle();
                        side15FleetFront[i]=input.ReadSingle();
                        side15FleetBack[i]=input.ReadSingle();
                        for(int k=0;k<3;k++){
                            Side15FleetSkip(input);
                            var pane=Side15FleetMesh(input,entries,true,"side15 pane "+i+"/"+k,k==0);
                            var tire=Side15FleetMesh(input,entries,false,"side15 tire "+i+"/"+k,k==0);
                            if(k==0){side15FleetPane[i]=pane;side15FleetTire[i]=tire;}
                        }
                    }
                }
            }catch(System.Exception){}
        }

        static Texture2D Side15FleetTable(Color32[] cells,bool linear){
            var tex=new Texture2D(cells.Length,1,TextureFormat.RGBA32,false,linear){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            tex.SetPixels32(cells);tex.Apply(false,true);return tex;
        }

        static Material Side15FleetPaintMat(Material template,Texture2D palette,Texture2D mask,Texture2D lamps){
            var paint=new Material(template){enableInstancing=true};
            paint.SetTexture("_BaseMap",palette);
            paint.SetTexture("_MetallicGlossMap",mask);
            paint.SetTexture("_OcclusionMap",mask);
            paint.SetTexture("_EmissionMap",lamps);
            LitGlow.Set(paint,Color.white*6200);
            return paint;
        }

        static void Side15FleetSkip(BinaryReader input){
            int n=input.ReadInt32(),len=input.ReadInt32();
            input.BaseStream.Position+=n*32+len*2;
        }

        static Mesh Side15FleetMesh(BinaryReader input,int entries,bool pane,string name,bool keep){
            int n=input.ReadInt32(),len=input.ReadInt32();
            if(!keep){input.BaseStream.Position+=n*32+len*2;return null;}
            if(n<3||len<3)return null;
            var data=new float[n*8];
            System.Buffer.BlockCopy(input.ReadBytes(n*32),0,data,0,n*32);
            var p=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];
            for(int i=0;i<n;i++){
                int j=i*8;
                p[i]=new Vector3(data[j],data[j+1],data[j+2]);
                normals[i]=new Vector3(data[j+3],data[j+4],data[j+5]);
                uv[i]=new Vector2((data[j+6]+.5f)/entries,pane?data[j+7]:.5f);
            }
            var ids=new ushort[len];
            System.Buffer.BlockCopy(input.ReadBytes(len*2),0,ids,0,len*2);
            var mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=name,vertices=p,normals=normals,uv=uv};
            mesh.SetIndices(ids,MeshTopology.Triangles,0);mesh.RecalculateBounds();
            return mesh;
        }

        internal void Side15BeginPlayProbe(){
            if(side15PlayProbe)return;
            side15PlayProbe=true;
            StartCoroutine(Side15PlayProbeRun());
        }

        IEnumerator Side15PlayProbeRun(){
            int fails=0;
            void Line(bool pass,string what,string numbers){
                if(pass)Debug.Log("PROBE PASS "+what);
                else{fails++;Debug.Log("PROBE FAIL "+what+" "+numbers);}
            }
            var game=side15Game;
            float waitJump=Time.time;
            while(!side15JumpsReady&&Time.time-waitJump<60f)yield return null;
            Line(Side15RaceCount==6,"six races",Side15RaceCount+" 6");
            Line(Side15JumpCount==12,"twelve jumps",Side15JumpCount+" 12");
            Line(Side15FindCount==40,"forty finds",Side15FindCount+" 40");
            int sets=0;for(int s=0;s<5;s++){int n=0;for(int i=0;i<40;i++)if(side15FindSet[i]==s)n++;if(n==8)sets++;}
            Line(sets==5,"five sets of eight",sets+" 5");
            var sample=new List<Vector2>(4){Vector2.zero,new Vector2(100,0)};
            float clock=Side15LimitSeconds(game,sample);
            Line(clock>=28&&clock<=240,"fare clock",(int)clock+" 28");
            Line(Side15SaveKey=="amherst.sidejobs.v1","save key",Side15SaveKey.Length+" 18");
            // Through the save and back: what a race paid today must survive loading the game again.
            string kept=Side15SaveText();
            side15RacePaid[2]=340;string mine=Side15SaveText();side15RacePaid[2]=0;
            Side15LoadText(mine);
            Line(side15RacePaid[2]==340&&Side15SaveText()==mine,"race prize of the day is saved",side15RacePaid[2]+" 340");
            Side15LoadText(kept);
            Line(Side15SaveText()==kept,"save goes there and back",kept.Length+" "+Side15SaveText().Length);
            Line(!side15Stats,"stats closed",(side15Stats?1:0)+" 0");
            int named=0;
            for(int i=0;i<Side15JumpCount;i++)if(!string.IsNullOrEmpty(side15JumpName[i]))named++;
            Line(named==12,"jump names",named+" 12");

            game.StreetPay(4000,"probe");
            if(Side15ProbeOnly("ramps")){
                game.Side15BoardCar();
                yield return Side15ProbeRampTraffic(game,Line,Side15JumpCount);
                Line(fails==0,"sidejobs probe",fails+" 0");
                Application.Quit();yield break;
            }
            if(Side15ProbeOnly("jam")){
                yield return Side15ProbeJam(game,Line);
                yield return Side15ProbeUnseenMove(game,Line);
                Line(fails==0,"sidejobs probe",fails+" 0");
                Application.Quit();yield break;
            }
            if(Side15ProbeOnly("race5")||Side15ProbeOnly("rivals")){
                if(Side15ProbeOnly("rivals")){
                    yield return Side15ProbeGrid(game,Line);
                    yield return Side15ProbeRaceCourses(game,Line);
                    yield return Side15ProbeRivalStoppedCar(game,Line);
                    yield return Side15ProbeStandoff(game,Line);
                    yield return Side15ProbeJam(game,Line);
                    yield return Side15ProbeUnseenMove(game,Line);
                    yield return Side15ProbeLeaning(game,Line);
                }
                yield return Side15ProbeRaceReal(game,Line);
                Line(fails==0,"sidejobs probe",fails+" 0");
                Application.Quit();yield break;
            }
            yield return Side15ProbeRacePlace(game,Line);
            yield return Side15ProbeGrid(game,Line);
            yield return Side15ProbeRaceCourses(game,Line);
            yield return Side15ProbeRaceReal(game,Line);
            yield return Side15ProbeRivalStoppedCar(game,Line);
            yield return Side15ProbeStandoff(game,Line);
            yield return Side15ProbeJam(game,Line);
            yield return Side15ProbeUnseenMove(game,Line);
            yield return Side15ProbeLeaning(game,Line);
            yield return Side15ProbeRaceClear(game,Line);
            yield return Side15ProbeFare(game,false,Line);
            yield return Side15ProbeFare(game,true,Line);
            yield return Side15ProbeRace(game,Line);
            yield return Side15ProbeJump(game,Line);
            yield return Side15ProbeFind(game,Line);
            Line(fails==0,"sidejobs probe",fails+" 0");
            Application.Quit();
        }

        // -side15Only <name> with -sidejobs15Probe runs one part of the probe.
        static bool Side15ProbeOnly(string what){
            var args=System.Environment.GetCommandLineArgs();int at=System.Array.IndexOf(args,"-side15Only");
            return at>=0&&at+1<args.Length&&args[at+1]==what;
        }

        IEnumerator Side15ProbeFare(Homecoming game,bool food,System.Action<bool,string,string> line){
            string tag=food?"supper":"fare";
            float limit=food?50f:50f,began=Time.time;
            int cash=game.StreetCash,had=food?side15Foods:side15Fares;
            if(game.Side15Walking)game.Side15BoardCar();
            Side15ToggleJob(game,food);
            line(side15JobOn&&side15JobFood==food,tag+" start",(side15JobOn?1:0)+" "+(int)(Time.time-began));
            while(side15JobOn&&!side15JobCarry&&Time.time-began<limit){
                Side15ProbeHop(game,side15JobPick);
                yield return null;
            }
            line(side15JobCarry,tag+" pickup",(side15JobCarry?1:0)+" "+(int)(Time.time-began));
            while(side15JobOn&&side15JobCarry&&Time.time-began<limit){
                Side15ProbeHop(game,side15JobDrop);
                yield return null;
            }
            int now=food?side15Foods:side15Fares;
            bool paid=now==had+1&&game.StreetCash>cash;
            line(paid,tag+" paid",game.StreetCash+" "+cash+" "+now);
            line(Time.time-began<limit,tag+" time",(int)((Time.time-began)*10)+" "+(int)(limit*10));
            if(side15JobOn)Side15JobsClear("probe");
        }

        IEnumerator Side15ProbeRacePlace(Homecoming game,System.Action<bool,string,string> line){
            var savedPos=game.Side15Player;
            float savedHead=game.Side15Heading;
            var earlier=new Side15Rival{done=true,finished=true,finishClock=8f,along=0f};
            var sameMoment=new Side15Rival{done=true,finished=true,finishClock=10.25f,along=0f};
            var afterPlayer=new Side15Rival{done=true,finished=true,finishClock=12f,along=0f};
            var unfinished=new Side15Rival{done=false,finished=false,finishClock=float.PositiveInfinity,along=200f};
            var wrecked=new Side15Rival{done=true,finished=false,finishClock=float.PositiveInfinity,along=200f};
            bool rules=Side15RivalAhead(earlier,100f,false,10.25f)
                &&Side15RivalAhead(earlier,100f,true,10.25f)
                &&!Side15RivalAhead(sameMoment,100f,true,10.25f)
                &&!Side15RivalAhead(afterPlayer,100f,true,10.25f)
                &&!Side15RivalAhead(unfinished,100f,true,10.25f)
                &&Side15RivalAhead(unfinished,100f,false,10.25f)
                &&!Side15RivalAhead(wrecked,100f,false,10.25f);
            line(rules,"race rival ahead rules",rules?"1":"0");

            int race=side15RacePath[0]!=null&&side15RacePath[0].Count>=2?0:1;
            int paidWas=side15RacePaid[race],winsWas=side15RaceWins;
            byte wonWas=side15RaceWon[race];
            float bestWas=side15Best[race];
            side15RacePaid[race]=0;
            if(game.Side15Walking)game.Side15BoardCar();
            game.Teleport(side15RaceStart[race],side15RaceHead[race]);
            Side15RaceBegin(game,race);
            side15RaceCount=0f;
            side15RaceClock=10f;
            // Rival 0 finished earlier, rival 1 at the exact same moment, rival 2 wrecked.
            side15Rival[0].done=true;side15Rival[0].finished=true;side15Rival[0].finishClock=8f;side15Rival[0].along=0f;
            side15Rival[1].done=true;side15Rival[1].finished=true;side15Rival[1].finishClock=10.25f;side15Rival[1].along=0f;
            side15Rival[2].done=true;side15Rival[2].finished=false;side15Rival[2].finishClock=float.PositiveInfinity;side15Rival[2].along=500f;
            side15RaceGate=Mathf.Max(1,side15GateCount-1);
            game.Teleport(side15Gate[side15RaceGate],side15GateHead[side15RaceGate]);
            int cash0=game.StreetCash;
            Side15RacesTick(game,.25f);
            int expectPay=Side15RacePrize[race]/2;
            bool finishOk=!side15RaceOn&&side15RacePlace==2&&game.StreetCash==cash0+expectPay;
            line(finishOk,"race finished rival counts ahead",side15RacePlace+" "+(game.StreetCash-cash0)+" "+expectPay);
            if(side15RaceOn)Side15RaceClear(false);
            side15RacePaid[race]=paidWas;side15RaceWon[race]=wonWas;side15RaceWins=winsWas;side15Best[race]=bestWas;
            game.Teleport(savedPos,savedHead);
            side15LastMap=game.Side15Player;
            for(int w=0;w<3||game.Side15Loading;w++)yield return null;
        }

        // Runs the computer rivals to the end of all six courses with time sped up.
        // None may finish earlier than course length divided by its top speed.
        IEnumerator Side15ProbeRaceCourses(Homecoming game,System.Action<bool,string,string> line){
            var savedPos=game.Side15Player;
            float savedHead=game.Side15Heading;
            float savedHour=Valley.Hour;
            if(game.Side15Walking)game.Side15BoardCar();
            const float stepDt=.05f;
            for(int race=0;race<Side15RaceCount;race++){
                var path=side15RacePath[race];
                if(path==null||path.Count<2){line(false,"race "+race+" rivals plausible","no path");continue;}
                float length=Side15PathLength(path);
                game.Teleport(side15RaceStart[race],side15RaceHead[race]);
                side15LastMap=game.Side15Player;
                yield return null;
                Side15RaceBegin(game,race);
                side15RaceCount=0f;
                bool playerStartOk=side15PlayerAlong<40f;

                // Last gate lies at the end of the path; gate arc lengths are stored and non-decreasing.
                var endPt=path[path.Count-1];
                bool lastGateOk=side15GateCount>=2
                    &&(side15Gate[side15GateCount-1]-endPt).sqrMagnitude<1e-4f
                    &&Mathf.Abs(side15GateAlong[side15GateCount-1]-side15PathTotal)<1e-2f
                    &&Mathf.Abs(side15GateAlong[0])<1e-4f;
                for(int g=1;g<side15GateCount&&lastGateOk;g++)
                    if(side15GateAlong[g]<side15GateAlong[g-1]-1e-4f)lastGateOk=false;

                // Straight-line car from gate to gate: at every gate at least that gate's arc length and never above the next.
                bool straightOk=side15GateCount>=2;
                int simGate=1;
                float p0=Side15GateAlong(path,side15PathCum,side15GateAlong,side15GateCount,simGate,side15Gate[0]);
                if(p0<side15GateAlong[0]-1e-3f||p0>side15GateAlong[1]+1e-3f)straightOk=false;
                for(int k=0;k<side15GateCount-1&&straightOk;k++){
                    for(int s=1;s<=8;s++){
                        var pos=Vector2.Lerp(side15Gate[k],side15Gate[k+1],s/8f);
                        if(simGate==k+1&&(pos-side15Gate[simGate]).sqrMagnitude<14f*14f)simGate++;
                        float p=Side15GateAlong(path,side15PathCum,side15GateAlong,side15GateCount,simGate,pos);
                        float lo=side15GateAlong[simGate-1];
                        float hi=simGate<side15GateCount?side15GateAlong[simGate]:side15PathTotal;
                        if(p<lo-1e-3f||p>hi+1e-3f){straightOk=false;break;}
                    }
                    if(!straightOk||simGate!=k+2){straightOk=false;break;}
                    float atGate=Side15GateAlong(path,side15PathCum,side15GateAlong,side15GateCount,simGate,side15Gate[k+1]);
                    float nextHi=simGate<side15GateCount?side15GateAlong[simGate]:side15PathTotal;
                    if(atGate<side15GateAlong[k+1]-1e-3f||atGate>nextHi+1e-3f)straightOk=false;
                }

                // Two cars at the same point with the same gate get the same progress (player, co-op guest, loose rival).
                int midGate=Mathf.Clamp(side15GateCount/2,1,side15GateCount-1);
                var samePt=Vector2.Lerp(side15Gate[midGate-1],side15Gate[midGate],.5f)+new Vector2(3f,-2f);
                float pPlayer=Side15GateAlong(path,side15PathCum,side15GateAlong,side15GateCount,midGate,samePt);
                float pGuest=Coop16Along(race,midGate,samePt);
                side15Rival[0].gate=midGate;side15Rival[0].done=false;
                Collide16RivalPlace(0,samePt,Vector2.up,10f,false);
                float pLoose=side15Rival[0].along;
                bool sameProgressOk=Mathf.Abs(pPlayer-pGuest)<1e-4f&&Mathf.Abs(pPlayer-pLoose)<1e-4f
                    &&pPlayer>=side15GateAlong[midGate-1]-1e-3f&&pPlayer<=side15GateAlong[midGate]+1e-3f;

                // Park the player car well off to the side so loop finishes stay clear without tripping the 90 m reset.
                var ahead=WorldData.Direction(side15RaceHead[race]);
                var aside=new Vector2(-ahead.y,ahead.x);
                game.Teleport(side15RaceStart[race]+aside*45f,side15RaceHead[race]);
                side15LastMap=game.Side15Player;

                // A rival cannot finish before it reached the last gate.
                game.Side15ProbeClearTraffic();
                int earlyGate=-1;
                for(int g=1;g<side15GateCount-1;g++)
                    if((endPt-side15Gate[g]).sqrMagnitude>=20f*20f){earlyGate=g;break;}
                bool earlyBlocked=earlyGate>0;
                if(earlyBlocked){
                    for(int n=1;n<Side15RivalCount;n++)side15Rival[n].done=true;
                    var r0=side15Rival[0];
                    r0.map=endPt;r0.forward=WorldData.Direction(side15GateHead[side15GateCount-1]);
                    r0.speed=0f;r0.wasSpeed=0f;r0.pathIndex=path.Count-2;r0.along=side15PathTotal-1f;
                    r0.gate=earlyGate;r0.done=false;r0.finished=false;r0.finishClock=float.PositiveInfinity;
                    Side15DriveRivals(game,stepDt);
                    earlyBlocked=!r0.finished&&!r0.done&&r0.gate<side15GateCount;
                }
                line(lastGateOk&&straightOk&&sameProgressOk&&earlyBlocked,"race "+race+" gates and progress",
                    $"gates={side15GateCount} end={lastGateOk} straight={straightOk} same={sameProgressOk} early={earlyBlocked}");

                // Reset cleanly on the start grid before simulating all three rivals to the finish.
                game.Teleport(side15RaceStart[race],side15RaceHead[race]);
                side15LastMap=game.Side15Player;
                Side15RaceBegin(game,race);
                side15RaceCount=0f;
                game.Teleport(side15RaceStart[race]+aside*45f,side15RaceHead[race]);
                side15LastMap=game.Side15Player;
                float maxSim=Mathf.Max(420f,length/2.5f);
                int stepsThisFrame=0;
                while(side15RaceClock<maxSim&&side15RaceOn){
                    bool allDone=true;
                    for(int n=0;n<Side15RivalCount;n++)if(!side15Rival[n].done){allDone=false;break;}
                    if(allDone)break;
                    if(stepsThisFrame==0)game.Side15ProbeClearTraffic();
                    side15RaceClock+=stepDt;
                    float keepDt=Valley.Dt;
                    Valley.Dt=stepDt;
                    try{
                        Side15DriveRivals(game,stepDt);
                        game.Side15ProbeCollideStep(stepDt);
                    }finally{
                        Valley.Dt=keepDt;
                    }
                    if(++stepsThisFrame>=24){
                        stepsThisFrame=0;
                        yield return null;
                    }
                }
                bool raceOk=playerStartOk&&side15RaceOn;
                int finishedCount=0;
                float earliest=float.PositiveInfinity,worstRatio=float.PositiveInfinity;
                for(int n=0;n<Side15RivalCount;n++){
                    var r=side15Rival[n];
                    float minTime=(length-14f)/Side15RivalTopSpeed(race,n);     // the line is 14 m before the end, as for the player
                    if(r.finished){
                        finishedCount++;
                        if(r.finishClock<earliest)earliest=r.finishClock;
                        float ratio=r.finishClock/Mathf.Max(1f,minTime);
                        if(ratio<worstRatio)worstRatio=ratio;
                        if(r.finishClock<minTime)raceOk=false;
                    }else raceOk=false;
                }
                string raceDetail=$"{finishedCount}/{Side15RivalCount} earliest={earliest:F1}s minRatio={worstRatio:F2} len={length:F0}m pAlong={side15PlayerAlong:F1}";
                if(!raceOk)raceDetail+=Side15UnfinishedReport(game,race);
                line(raceOk,"race "+race+" rivals finish plausibly",raceDetail);
                // Home rivals are out of the way of whoever comes after: off the course line, or well past the finish
                // (the player is home 14 m short of the end; past -4 is more than a car length beyond that).
                string kerbs="";bool clearOfLine=true;
                for(int n=0;n<Side15RivalCount;n++){
                    var r=side15Rival[n];
                    Side15CourseEnd(path,r.map,out float past,out float side,out _,out _);
                    kerbs+=$" [{n} aside={side:F1} past={past:F1}]";
                    if(!r.finished||side<1.8f&&past<-4f)clearOfLine=false;
                }
                line(clearOfLine,"race "+race+" finished rivals leave the finish clear",kerbs);
                if(side15RaceOn)Side15RaceClear(false);
            }
            game.Teleport(savedPos,savedHead);
            Valley.RequestHour(savedHour,true);
            side15LastMap=game.Side15Player;
            for(int w=0;w<3||game.Side15Loading;w++)yield return null;
        }

        static void Side15SamplePath(List<Vector2> path,float[] cum,float along,out Vector2 pos,out float head){
            if(path==null||path.Count==0){pos=default;head=0f;return;}
            if(path.Count==1||cum==null||along<=0f){
                pos=path[0];
                head=path.Count>1?WorldData.Heading(path[1]-path[0]):0f;
                return;
            }
            int last=path.Count-1;
            if(along>=cum[last]){
                pos=path[last];
                head=WorldData.Heading(path[last]-path[last-1]);
                return;
            }
            for(int i=1;i<=last;i++){
                if(cum[i]>=along){
                    float span=cum[i]-cum[i-1];
                    float t=span>1e-4f?Mathf.Clamp01((along-cum[i-1])/span):0f;
                    pos=Vector2.Lerp(path[i-1],path[i],t);
                    head=WorldData.Heading(path[i]-path[i-1]);
                    return;
                }
            }
            pos=path[last];
            head=WorldData.Heading(path[last]-path[last-1]);
        }

        string Side15UnfinishedReport(Homecoming game,int race){
            var path=race>=0&&race<Side15RaceCount?side15RacePath[race]:null;
            var sb=new System.Text.StringBuilder();
            for(int n=0;n<Side15RivalCount;n++){
                var r=side15Rival[n];
                if(r.finished)continue;
                bool loose=game.Collide16RivalDown(n);
                var target=r.map+r.forward*10f;
                if(path!=null&&path.Count>1){
                    int aim=Mathf.Min(path.Count-1,r.pathIndex+1);
                    if(aim+1<path.Count&&(path[aim]-r.map).sqrMagnitude<14f*14f)aim++;
                    target=path[aim];
                }
                float want=Side15RivalTopSpeed(race,n);
                game.Side15ProbeRivalBlocker(n,r.map,r.forward,r.speed,r.shape,want,target,out string bKind,out int bIndex,out float bGap);
                sb.Append($" [n={n} map=({r.map.x:F1},{r.map.y:F1}) along={r.along:F1} speed={r.speed:F1} loose={(loose?1:0)}{game.Collide16RivalLies(n)} block={bKind}:{bIndex}");
                if(bIndex>=0)sb.Append($" gap={bGap:F2}");
                sb.Append("]");
            }
            return sb.ToString();
        }

        int Side15CountActiveRivals(){
            int n=0;
            for(int i=0;i<Side15RivalCount;i++)
                if(Collide16Rival(i,out _,out _,out _,out _))n++;
            return n;
        }

        // Race 5 at normal speed, one step a frame, with live traffic and parked cars, player following ~40 m behind the last rival.
        IEnumerator Side15ProbeRaceReal(Homecoming game,System.Action<bool,string,string> line){
            const int race=5;
            const float maxSim=120f,stillLimit=20f;
            var path=side15RacePath[race];
            if(path==null||path.Count<2){line(false,"race 5 real speed","no path");yield break;}
            var savedPos=game.Side15Player;
            float savedHead=game.Side15Heading;
            float savedHour=Valley.Hour;
            if(game.Side15Walking)game.Side15BoardCar();
            game.Teleport(side15RaceStart[race],side15RaceHead[race]);
            side15LastMap=game.Side15Player;
            for(int w=0;w<5||game.Side15Loading;w++)yield return null;
            Side15RaceBegin(game,race);
            side15RaceCount=0f;
            side15LastMap=game.Side15Player;
            side15SeenImpacts=game.Side15Impacts;
            game.Side15ProbeCostStart();          // police and rivals: looking ahead, steering, meeting

            var anchor=new Vector2[Side15RivalCount];
            var still=new float[Side15RivalCount];
            var worstStill=new float[Side15RivalCount];
            for(int n=0;n<Side15RivalCount;n++)anchor[n]=side15Rival[n].map;
            float realStart=Time.realtimeSinceStartup;
            int peakTraffic=0,peakParked=0;
            while(side15RaceOn&&side15RaceClock<maxSim&&Time.realtimeSinceStartup-realStart<180f){
                bool allDone=true;
                float minAlong=float.PositiveInfinity;
                for(int n=0;n<Side15RivalCount;n++){
                    var r=side15Rival[n];
                    if(!r.done){
                        allDone=false;
                        if(r.along<minAlong)minAlong=r.along;
                    }
                }
                if(allDone)break;
                float followAlong=Mathf.Max(0f,minAlong-40f);
                Side15SamplePath(path,side15PathCum,followAlong,out var pAt,out float pHead);
                game.Side15ProbeSlidePlayer(pAt,pHead);
                side15LastMap=game.Side15Player;
                yield return null;
                float dt=Valley.Paused?0f:Valley.Dt;
                game.Side15ProbeTrafficCounts(out int tc,out int pc);
                if(tc>peakTraffic)peakTraffic=tc;
                if(pc>peakParked)peakParked=pc;
                bool anyOver=false;
                for(int n=0;n<Side15RivalCount;n++){
                    var r=side15Rival[n];
                    if(r.done){still[n]=0f;continue;}
                    if((r.map-anchor[n]).sqrMagnitude>3f*3f){
                        anchor[n]=r.map;still[n]=0f;
                    }else{
                        still[n]+=dt;
                        if(still[n]>worstStill[n])worstStill[n]=still[n];
                        if(still[n]>stillLimit+1f)anyOver=true;
                    }
                }
                if(anyOver)break;
            }
            float maxStill=0f;
            int finishedCount=0;
            bool allDoneNow=true;
            for(int n=0;n<Side15RivalCount;n++){
                if(worstStill[n]>maxStill)maxStill=worstStill[n];
                if(side15Rival[n].finished)finishedCount++;
                if(!side15Rival[n].done)allDoneNow=false;
            }
            bool ok=side15RaceOn&&allDoneNow&&maxStill<=stillLimit;
            string detail=$"finished={finishedCount}/{Side15RivalCount} maxStill={maxStill:F1}s clock={side15RaceClock:F1}s traffic={peakTraffic} parked={peakParked}";
            if(!ok)detail+=Side15UnfinishedReport(game,race);
            Debug.Log("AMHERST race 5 at real speed "+detail);
            Debug.Log("AMHERST race 5 steering cost a frame, three rivals: "+game.Side15ProbeCost());
            line(ok,"race 5 real speed",detail);
            if(side15RaceOn)Side15RaceClear(false);
            game.Teleport(savedPos,savedHead);
            Valley.RequestHour(savedHour,true);
            side15LastMap=game.Side15Player;
            for(int w=0;w<3||game.Side15Loading;w++)yield return null;
        }

        // All six grids: ahead of the player, in the right-hand lane, clear of cars, parked cars and walls.
        IEnumerator Side15ProbeGrid(Homecoming game,System.Action<bool,string,string> line){
            var savedPos=game.Side15Player;
            float savedHead=game.Side15Heading,savedHour=Valley.Hour;
            if(game.Side15Walking)game.Side15BoardCar();
            bool standing=false;
            for(int race=0;race<Side15RaceCount;race++){
                var path=side15RacePath[race];
                game.Teleport(side15RaceStart[race],side15RaceHead[race]);
                side15LastMap=game.Side15Player;
                for(int w=0;w<5||game.Side15Loading;w++)yield return null;
                Side15RaceBegin(game,race);
                bool ok=true;string detail="";
                float last=side15PlayerAlong;
                for(int n=0;n<Side15RivalCount;n++){
                    var r=side15Rival[n];
                    bool clear=game.Side15ClearFor(r.map,r.forward,r.shape);
                    bool lane=(game.Side15OwnLane(r.map,r.forward)-r.map).sqrMagnitude<.25f;
                    Side15SamplePath(path,side15PathCum,r.along,out var on,out _);
                    float off=Vector2.Distance(r.map,on);
                    bool behind=r.along>=last+5f;
                    detail+=$" [{n} along={r.along:F1} off={off:F1} clear={clear} lane={lane}]";
                    if(!clear||!lane||off>3.5f||!behind)ok=false;
                    last=r.along;
                }
                line(ok,"race "+race+" grid is free and in lane",detail);
                // A car standing on the first place: the grid goes further up the road.
                var first=side15Rival[0];
                var taken=first.map;var way=first.forward;float was=first.along;
                if(!standing&&game.Side15ProbeStand(taken,way)){
                    standing=true;
                    Side15RaceBegin(game,race);
                    var moved=side15Rival[0];
                    line(moved.along>was+3f&&game.Side15ClearFor(moved.map,moved.forward,moved.shape),"race grid moves past a standing car",
                        $"race={race} along={was:F1}->{moved.along:F1}");
                    game.Side15ProbeDropStand();
                }
                Side15RaceClear(false);
            }
            if(!standing)line(false,"race grid moves past a standing car","no car could be stood on any grid");
            // One finish for everyone: a rival 13 m short of the end with every gate taken is home.
            Side15RaceBegin(game,0);
            var line0=side15RacePath[0];
            var r0=side15Rival[0];
            side15Rival[1].done=side15Rival[2].done=true;
            Side15SamplePath(line0,side15PathCum,side15PathTotal-13f,out r0.map,out float h0);
            r0.forward=WorldData.Direction(h0);r0.along=r0.best=side15PathTotal-13f;r0.pathIndex=line0.Count-2;
            while(r0.pathIndex>0&&side15PathCum[r0.pathIndex]>r0.along)r0.pathIndex--;
            r0.gate=side15GateCount-1;side15RaceCount=0;side15RaceClock=30f;
            Side15DriveRivals(game,.02f);
            line(r0.finished,"race finish line is the same for rivals",$"gate={r0.gate}/{side15GateCount} along={r0.along:F1}/{side15PathTotal:F1}");
            Side15RaceClear(false);
            line(Homecoming.Coop16Ahead(10f,2,10.2f,1)&&!Homecoming.Coop16Ahead(10.2f,1,10f,2)
                &&Homecoming.Coop16Ahead(10f,1,10f,2)&&!Homecoming.Coop16Ahead(10f,2,10f,1),"race co-op close finish has one winner","");
            line(Homecoming.Coop16NoRivals(true,0,0)&&!Homecoming.Coop16NoRivals(true,1,0)&&!Homecoming.Coop16NoRivals(true,0,4)
                &&!Homecoming.Coop16NoRivals(false,0,0),"race co-op alone is not a win","");
            game.Teleport(savedPos,savedHead);
            Valley.RequestHour(savedHour,true);
            side15LastMap=game.Side15Player;
            for(int w=0;w<3||game.Side15Loading;w++)yield return null;
        }

        // Knocked loose, leaning over and never quite still: the rival comes back into the race.
        IEnumerator Side15ProbeLeaning(Homecoming game,System.Action<bool,string,string> line){
            if(!game.Side15ProbeCollideLive)yield break;
            var savedPos=game.Side15Player;
            float savedHead=game.Side15Heading;
            if(game.Side15Walking)game.Side15BoardCar();
            game.Teleport(side15RaceStart[0],side15RaceHead[0]);
            side15LastMap=game.Side15Player;
            for(int w=0;w<5||game.Side15Loading;w++)yield return null;
            Side15RaceBegin(game,0);
            side15RaceCount=1e6f;
            game.Side15ProbeLoosenRival(0);
            bool loose=game.Collide16RivalDown(0);
            float elapsed=0f,realStart=Time.realtimeSinceStartup;
            while(side15RaceOn&&game.Collide16RivalDown(0)&&elapsed<18f&&Time.realtimeSinceStartup-realStart<50f){
                game.Side15ProbeLean(0);
                yield return null;
                elapsed+=Valley.Paused?0f:Valley.Dt;
            }
            line(loose&&side15RaceOn&&!game.Collide16RivalDown(0),"rival leaning loose is stood up again",
                $"loose={loose} after={elapsed:F1}s{game.Collide16RivalLies(0)}");
            if(side15RaceOn)Side15RaceClear(false);
            game.Teleport(savedPos,savedHead);
            side15LastMap=game.Side15Player;
            for(int w=0;w<3||game.Side15Loading;w++)yield return null;
        }

        // Head on with a standing car and no side free at first: the rival backs off and finds a way.
        // Both lanes full, three cars each, the rival held to those lanes: the cars must make way.
        IEnumerator Side15ProbeJam(Homecoming game,System.Action<bool,string,string> line){
            // Creeping 3.5 m every 3 s is shuffling, not getting on; 8 m/s is getting on.
            float mark=0,net=0,quick=0,pace=0;bool creeping=false,driving=false;
            for(float t=0;t<15;t+=.1f){
                creeping|=Side15RivalNet(ref mark,ref net,3.5f*(int)(t/3),.1f);
                driving|=Side15RivalNet(ref quick,ref pace,8*t,.1f);
            }
            line(creeping&&!driving,"rival that only shuffles counts as stuck",$"creeping={creeping} driving={driving}");
            if(!game.Side15ProbeStraightRoad(out var lane,out var way)){line(false,"rival gets through a two-lane jam","no straight road");yield break;}
            var savedPos=game.Side15Player;
            float savedHead=game.Side15Heading;
            var savedPath=new List<Vector2>(side15RacePath[0]);
            var savedStart=side15RaceStart[0];
            float savedRaceHead=side15RaceHead[0];
            bool savedNight=side15RaceNight[0];
            if(game.Side15Walking)game.Side15BoardCar();
            var right=new Vector2(-way.y,way.x);
            var path=side15RacePath[0];path.Clear();
            var start=lane+way*20f;
            for(int i=0;i<=10;i++)path.Add(start+way*(i*20f));
            side15RaceStart[0]=start;side15RaceHead[0]=WorldData.Heading(way);side15RaceNight[0]=false;
            game.Teleport(start,side15RaceHead[0]);
            side15LastMap=game.Side15Player;
            for(int w=0;w<5||game.Side15Loading;w++)yield return null;
            var front=start+way*40f;
            // The second step on its own: the car in the way backs up.
            bool asked=game.Side15ProbeStand(front,-way,-right*3.2f);
            for(int w=0;w<5;w++){game.Side15ProbeKeepJam();yield return null;}          // the town's own cars go first
            asked=asked&&game.Side15ProbeGiveUp(front-way*8f-right*3.2f,way);
            float backed=0;
            if(asked){
                var from=game.Side15ProbeStandNow(0);
                for(float t=0;t<12&&backed<11f;t+=Valley.Dt){game.Side15ProbeKeepJam();yield return null;backed=Vector2.Dot(game.Side15ProbeStandNow(0)-from,way);}
            }
            line(backed>=8f,"car in a stuck rival's way backs up",$"asked={asked} backed={backed:F1}m");
            game.Side15ProbeDropStand();
            int spawned=0;
            for(int k=0;k<3;k++){
                if(game.Side15ProbeStand(front+way*(k*6.5f),way))spawned++;
                if(game.Side15ProbeStand(front+way*(k*6.5f+1f)-right*3.2f,-way))spawned++;
            }
            Side15RaceBegin(game,0);
            side15RaceCount=1e6f;
            var r0=side15Rival[0];
            r0.map=front-way*10f;r0.forward=way;r0.along=r0.best=r0.mark=30f;r0.pathIndex=1;
            for(int n=1;n<Side15RivalCount;n++){side15Rival[n].map=start-way*(10f*n);side15Rival[n].done=true;}
            side15SeenImpacts=game.Side15Impacts;
            for(int w=0;w<10;w++){game.Side15ProbeKeepJam();yield return null;}
            game.Side15ProbeJamLog();
            game.Side15ProbeKerb(2.6f);              // the two lanes and no more
            side15RaceCount=0f;
            int skips=side15Skips;
            float elapsed=0f,most=-99f,realStart=Time.realtimeSinceStartup;
            while(side15RaceOn&&elapsed<40f&&most<20f&&Time.realtimeSinceStartup-realStart<90f){
                game.Side15ProbeKeepJam();
                yield return null;
                elapsed+=Valley.Paused?0f:Valley.Dt;
                most=Mathf.Max(most,Vector2.Dot(r0.map-front,way));
            }
            line(spawned==6&&most>=20f&&side15Skips==skips,"rival gets through a two-lane jam",
                $"spawned={spawned} past={most:F1}m after={elapsed:F1}s moved={side15Skips-skips} map=({r0.map.x:F1},{r0.map.y:F1})");
            game.Side15ProbeKerb(0);
            if(side15RaceOn)Side15RaceClear(false);
            game.Side15ProbeDropStand();
            path.Clear();path.AddRange(savedPath);
            side15RaceStart[0]=savedStart;side15RaceHead[0]=savedRaceHead;side15RaceNight[0]=savedNight;
            game.Teleport(savedPos,savedHead);
            side15LastMap=game.Side15Player;
            for(int w=0;w<3||game.Side15Loading;w++)yield return null;
        }

        // Stuck for 25 s: moved on when it is over 60 m from the camera, never when the player is close by.
        IEnumerator Side15ProbeUnseenMove(Homecoming game,System.Action<bool,string,string> line){
            if(!game.Side15ProbeStraightRoad(out var lane,out var way)){line(false,"stuck rival is moved only out of sight","no straight road");yield break;}
            var savedPos=game.Side15Player;
            float savedHead=game.Side15Heading;
            var savedPath=new List<Vector2>(side15RacePath[0]);
            var savedStart=side15RaceStart[0];
            float savedRaceHead=side15RaceHead[0];
            if(game.Side15Walking)game.Side15BoardCar();
            var path=side15RacePath[0];path.Clear();
            var start=lane+way*20f;
            for(int i=0;i<=10;i++)path.Add(start+way*(i*20f));
            side15RaceStart[0]=start;side15RaceHead[0]=WorldData.Heading(way);
            game.Teleport(start,side15RaceHead[0]);
            side15LastMap=game.Side15Player;
            for(int w=0;w<30||game.Side15Loading;w++)yield return null;
            Side15RaceBegin(game,0);
            side15RaceCount=1e6f;
            var r0=side15Rival[0];
            float[] at={25f,110f};float[] moved=new float[2];
            for(int k=0;k<2;k++){
                r0.map=start+way*at[k];r0.forward=way;r0.along=r0.best=r0.mark=at[k];r0.pathIndex=(int)(at[k]/20f);
                r0.finished=r0.done=false;r0.gate=1;r0.stall=0;r0.nextTry=1e6f;r0.net=30f;r0.nextGive=1e6f;
                int finished=0;
                var from=r0.map;
                Side15RivalProgress(game,path,0,r0,.6f,ref finished);
                moved[k]=Vector2.Distance(from,r0.map);
            }
            line(moved[0]<.1f&&moved[1]>=8f,"stuck rival is moved only out of sight",$"at 25 m moved {moved[0]:F1} m, at 110 m moved {moved[1]:F1} m");
            Side15RaceClear(false);
            path.Clear();path.AddRange(savedPath);
            side15RaceStart[0]=savedStart;side15RaceHead[0]=savedRaceHead;
            game.Teleport(savedPos,savedHead);
            side15LastMap=game.Side15Player;
            for(int w=0;w<3||game.Side15Loading;w++)yield return null;
        }

        IEnumerator Side15ProbeStandoff(Homecoming game,System.Action<bool,string,string> line){
            if(!game.Side15ProbeStraightRoad(out var lane,out var way)){line(false,"rival leaves a head-on stand-off","no straight road");yield break;}
            var savedPos=game.Side15Player;
            float savedHead=game.Side15Heading;
            var savedPath=new List<Vector2>(side15RacePath[0]);
            var savedStart=side15RaceStart[0];
            float savedRaceHead=side15RaceHead[0];
            bool savedNight=side15RaceNight[0];
            if(game.Side15Walking)game.Side15BoardCar();
            var right=new Vector2(-way.y,way.x);
            var path=side15RacePath[0];path.Clear();
            var start=lane+way*20f;
            for(int i=0;i<=10;i++)path.Add(start+way*(i*20f));
            side15RaceStart[0]=start;side15RaceHead[0]=WorldData.Heading(way);side15RaceNight[0]=false;
            game.Teleport(start,side15RaceHead[0]);
            side15LastMap=game.Side15Player;
            for(int w=0;w<5||game.Side15Loading;w++)yield return null;
            var front=start+way*45f;
            bool spawned=game.Side15ProbeStand(front,-way,-right*1f)&&game.Side15ProbeStand(front+way*12f,way,right*3.6f)
                &&game.Side15ProbeStand(front+way*10f,-way,-right*4.6f);
            Side15RaceBegin(game,0);
            side15RaceCount=1e6f;
            var r0=side15Rival[0];
            r0.map=front-way*9f;r0.forward=way;r0.along=r0.best=36f;r0.pathIndex=1;
            for(int n=1;n<Side15RivalCount;n++){side15Rival[n].map=start-way*(10f*n);side15Rival[n].done=true;}
            side15SeenImpacts=game.Side15Impacts;
            for(int w=0;w<10;w++){game.Side15ProbeKeepStand();yield return null;}
            side15RaceCount=0f;
            float elapsed=0f,most=-99f,realStart=Time.realtimeSinceStartup;
            while(side15RaceOn&&elapsed<25f&&most<20f&&Time.realtimeSinceStartup-realStart<60f){
                game.Side15ProbeKeepStand();
                yield return null;
                elapsed+=Valley.Paused?0f:Valley.Dt;
                most=Mathf.Max(most,Vector2.Dot(r0.map-front,way));
            }
            line(spawned&&most>=20f,"rival leaves a head-on stand-off",$"spawned={spawned} past={most:F1}m after={elapsed:F1}s map=({r0.map.x:F1},{r0.map.y:F1})");
            if(side15RaceOn)Side15RaceClear(false);
            game.Side15ProbeDropStand();
            path.Clear();path.AddRange(savedPath);
            side15RaceStart[0]=savedStart;side15RaceHead[0]=savedRaceHead;side15RaceNight[0]=savedNight;
            game.Teleport(savedPos,savedHead);
            side15LastMap=game.Side15Player;
            for(int w=0;w<3||game.Side15Loading;w++)yield return null;
        }

        // A rival behind a car that never moves (pace 0), course points every 20 m: must get past within 20 s.
        IEnumerator Side15ProbeRivalStoppedCar(Homecoming game,System.Action<bool,string,string> line){
            if(!game.Side15ProbeStraightRoad(out var lane,out var along)){
                line(false,"rival passes stopped car","no straight road");
                yield break;
            }
            var savedPos=game.Side15Player;
            float savedHead=game.Side15Heading;
            var savedPath=new List<Vector2>(side15RacePath[0]);
            var savedStart=side15RaceStart[0];
            float savedRaceHead=side15RaceHead[0];
            bool savedNight=side15RaceNight[0],savedLoop=side15RaceLoop[0];
            if(game.Side15Walking)game.Side15BoardCar();

            game.Teleport(lane+along*4f,WorldData.Heading(along));
            side15LastMap=game.Side15Player;
            for(int w=0;w<5||game.Side15Loading;w++)yield return null;

            bool spawned=game.Side15ProbeSpawnStopped(lane+along*70f,along,out var carLane,out var carFwd);
            if(!spawned){
                line(false,"rival passes stopped car","no stopped car");
                game.Teleport(savedPos,savedHead);
                side15LastMap=game.Side15Player;
                yield break;
            }
            var path=side15RacePath[0];
            path.Clear();
            var startPt=carLane-carFwd*60f;
            for(int i=0;i<=12;i++)path.Add(startPt+carFwd*(i*20f));
            side15RaceStart[0]=startPt;
            side15RaceHead[0]=WorldData.Heading(carFwd);
            side15RaceNight[0]=false;
            side15RaceLoop[0]=false;

            game.Side15ProbeSlidePlayer(startPt,side15RaceHead[0]);
            side15LastMap=game.Side15Player;
            Side15RaceBegin(game,0);
            side15RaceCount=1e6f;
            side15SeenImpacts=game.Side15Impacts;
            var r0=side15Rival[0];
            r0.map=carLane-carFwd*35f;r0.forward=carFwd;r0.speed=r0.wasSpeed=0f;
            r0.pathIndex=0;r0.along=0f;r0.gate=1;r0.done=false;r0.finished=false;r0.finishClock=float.PositiveInfinity;
            Side15AdvanceAlong(path,side15PathCum,r0.map,60f,ref r0.pathIndex,ref r0.along);
            for(int n=1;n<Side15RivalCount;n++){
                var rn=side15Rival[n];
                rn.map=carLane-carFwd*(90f+8f*n);rn.forward=carFwd;rn.speed=rn.wasSpeed=0f;rn.done=true;rn.finished=false;
            }
            float settleStart=Time.realtimeSinceStartup;
            for(float s=0f;s<.3f&&Time.realtimeSinceStartup-settleStart<5f;){
                game.Side15ProbeKeepStopped(out _,out _,out _,out _);
                yield return null;
                s+=Valley.Paused?0f:Valley.Dt;
            }
            side15RaceCount=0f;
            float elapsed=0f,passTime=float.PositiveInfinity,maxAhead=-999f,deepest=0f;
            float realStart=Time.realtimeSinceStartup;
            while(side15RaceOn&&elapsed<20f&&Time.realtimeSinceStartup-realStart<40f){
                game.Side15ProbeKeepStopped(out var cLane,out float cLen,out float cWid,out var cFwd);
                yield return null;
                float dt=Valley.Paused?0f:Valley.Dt;
                elapsed+=dt;
                float overlap=game.Side15ProbeBoxOverlap(r0.map,r0.forward,r0.shape,cLane,cFwd,cLen,cWid);
                if(overlap>deepest)deepest=overlap;
                float ahead=Vector2.Dot(r0.map-cLane,carFwd);
                if(ahead>maxAhead)maxAhead=ahead;
                if(float.IsInfinity(passTime)&&ahead>6f)passTime=elapsed;
                if(ahead>12f)break;
            }
            bool passed=!float.IsInfinity(passTime)&&passTime<=20f;
            string detail=$"passTime={(passed?$"{passTime:F1}s":"never")} maxAhead={maxAhead:F1}m deepest={deepest:F2}m";
            if(!passed){
                int aim=Mathf.Min(path.Count-1,r0.pathIndex+1);
                if(aim+1<path.Count&&(path[aim]-r0.map).sqrMagnitude<14f*14f)aim++;
                game.Side15ProbeRivalBlocker(0,r0.map,r0.forward,r0.speed,r0.shape,Side15RivalTopSpeed(0,0),path[aim],out string bKind,out int bIndex,out float bGap);
                detail+=$" map=({r0.map.x:F1},{r0.map.y:F1}) speed={r0.speed:F1} loose={(game.Collide16RivalDown(0)?1:0)} block={bKind}:{bIndex}";
                if(bIndex>=0)detail+=$" gap={bGap:F2}";
            }
            line(passed,"rival passes stopped car",detail);

            if(side15RaceOn)Side15RaceClear(false);
            game.Side15ProbeDropStopped();
            path.Clear();path.AddRange(savedPath);
            side15RaceStart[0]=savedStart;side15RaceHead[0]=savedRaceHead;
            side15RaceNight[0]=savedNight;side15RaceLoop[0]=savedLoop;
            game.Teleport(savedPos,savedHead);
            side15LastMap=game.Side15Player;
            for(int w=0;w<3||game.Side15Loading;w++)yield return null;
        }

        // Finished rivals stay solid while the race runs, and clear away both after finish and on quit.
        IEnumerator Side15ProbeRaceClear(Homecoming game,System.Action<bool,string,string> line){
            int race=side15RacePath[0]!=null&&side15RacePath[0].Count>=2?0:1;
            var savedPos=game.Side15Player;
            float savedHead=game.Side15Heading;
            int paidWas=side15RacePaid[race],winsWas=side15RaceWins;
            byte wonWas=side15RaceWon[race];
            float bestWas=side15Best[race];
            side15RacePaid[race]=0;
            if(game.Side15Walking)game.Side15BoardCar();
            bool collideOn=game.Side15ProbeCollideLive;

            // Case 1: finished rivals stay solid while the race is on, then clear on finish.
            game.Teleport(side15RaceStart[race],side15RaceHead[race]);
            side15LastMap=game.Side15Player;
            Side15RaceBegin(game,race);
            side15RaceCount=0f;
            side15RaceClock=12f;
            side15SeenImpacts=game.Side15Impacts;
            for(int i=0;i<Side15RivalCount;i++){
                var r=side15Rival[i];
                r.done=true;r.finished=true;r.finishClock=10f+i;r.speed=r.wasSpeed=0f;
            }
            int activeBeforeFin=Side15CountActiveRivals();
            game.Side15ProbeRivalSolids(out int solidBeforeFin,out int looseBeforeFin);
            side15RaceGate=Mathf.Max(1,side15GateCount-1);
            game.Side15ProbeSlidePlayer(side15Gate[side15RaceGate],side15GateHead[side15RaceGate]);
            side15LastMap=game.Side15Player;
            Side15RacesTick(game,.25f);
            int activeAfterFin=Side15CountActiveRivals();
            game.Side15ProbeRivalSolids(out int solidAfterFin,out int looseAfterFin);
            bool finOff=!side15RaceOn;
            yield return null;
            int activeAfterFin1=Side15CountActiveRivals();
            game.Side15ProbeRivalSolids(out int solidAfterFin1,out int looseAfterFin1);
            bool finishClearOk=activeBeforeFin==Side15RivalCount
                &&(!collideOn||solidBeforeFin==Side15RivalCount&&looseBeforeFin==0)
                &&finOff&&activeAfterFin==0&&activeAfterFin1==0
                &&solidAfterFin==0&&looseAfterFin==0&&solidAfterFin1==0&&looseAfterFin1==0;
            line(finishClearOk,"race finished rivals stay solid then clear",
                $"before={activeBeforeFin}/{solidBeforeFin}+{looseBeforeFin} after={activeAfterFin}/{solidAfterFin}+{looseAfterFin} next={activeAfterFin1}/{solidAfterFin1}+{looseAfterFin1}");

            // Case 2: finished rivals (including a knocked-loose one) clear when the player quits.
            game.Side15ProbeSlidePlayer(side15RaceStart[race],side15RaceHead[race]);
            side15LastMap=game.Side15Player;
            Side15RaceBegin(game,race);
            side15RaceCount=0f;
            for(int i=0;i<Side15RivalCount;i++){
                var r=side15Rival[i];
                r.done=true;r.finished=true;r.finishClock=10f+i;r.speed=r.wasSpeed=0f;
            }
            if(collideOn)game.Side15ProbeLoosenRival(0);
            int activeBeforeQuit=Side15CountActiveRivals();
            game.Side15ProbeRivalSolids(out int solidBeforeQuit,out int looseBeforeQuit);
            Side15RaceClear(true);
            int activeAfterQuit=Side15CountActiveRivals();
            game.Side15ProbeRivalSolids(out int solidAfterQuit,out int looseAfterQuit);
            bool quitOff=!side15RaceOn;
            yield return null;
            int activeAfterQuit1=Side15CountActiveRivals();
            game.Side15ProbeRivalSolids(out int solidAfterQuit1,out int looseAfterQuit1);
            bool quitClearOk=activeBeforeQuit==Side15RivalCount
                &&(!collideOn||solidBeforeQuit+looseBeforeQuit==Side15RivalCount)
                &&quitOff&&activeAfterQuit==0&&activeAfterQuit1==0
                &&solidAfterQuit==0&&looseAfterQuit==0&&solidAfterQuit1==0&&looseAfterQuit1==0;
            line(quitClearOk,"race quit clears rivals",
                $"before={activeBeforeQuit}/{solidBeforeQuit}+{looseBeforeQuit} after={activeAfterQuit}/{solidAfterQuit}+{looseAfterQuit} next={activeAfterQuit1}/{solidAfterQuit1}+{looseAfterQuit1}");

            if(side15RaceOn)Side15RaceClear(false);
            side15RacePaid[race]=paidWas;side15RaceWon[race]=wonWas;side15RaceWins=winsWas;side15Best[race]=bestWas;
            game.Teleport(savedPos,savedHead);
            side15LastMap=game.Side15Player;
            for(int w=0;w<3||game.Side15Loading;w++)yield return null;
        }

        IEnumerator Side15ProbeRace(Homecoming game,System.Action<bool,string,string> line){
            float limit=80f,began=Time.time;
            int cash=game.StreetCash;
            if(game.Side15Walking)game.Side15BoardCar();
            int race=0;
            if(side15RacePath[race]==null||side15RacePath[race].Count<2)race=1;
            while((game.Side15Player-side15RaceStart[race]).sqrMagnitude>4f&&Time.time-began<limit){
                Side15ProbeHop(game,side15RaceStart[race]);
                yield return null;
            }
            Side15RaceBegin(game,race);
            line(side15RaceOn,"race start",(side15RaceOn?1:0)+" "+race);
            while(side15RaceOn&&side15RaceCount>0&&Time.time-began<limit)yield return null;
            while(side15RaceOn&&Time.time-began<limit){
                int g=Mathf.Clamp(side15RaceGate,0,Mathf.Max(0,side15GateCount-1));
                if(side15GateCount>0)Side15ProbeHop(game,side15Gate[g]);
                yield return null;
            }
            bool paid=!side15RaceOn&&game.StreetCash>cash;
            line(paid,"race paid",game.StreetCash+" "+cash);
            line(Time.time-began<limit,"race time",(int)((Time.time-began)*10)+" "+(int)(limit*10));
            if(side15RaceOn)Side15RaceClear(false);
        }

        // Drives at every named jump from a standstill with the scripted keys. All must pay and leave the car on its wheels.
        // AMHERST_RAMPS names a file of candidates (x,y,degrees,kind,road): those are driven instead, to choose the table.
        IEnumerator Side15ProbeJump(Homecoming game,System.Action<bool,string,string> line){
            const float each=26f;
            string file=System.Environment.GetEnvironmentVariable("AMHERST_RAMPS");
            var scout=string.IsNullOrEmpty(file)?null:System.IO.File.ReadAllLines(file);
            int total=scout!=null?scout.Length:Side15JumpCount,good=0,cash=game.StreetCash,had=side15JumpsFound;
            float hurt=game.StreetHealthNow;
            game.Side15ProbeLost=0;
            if(game.Side15Walking)game.Side15BoardCar();
            line(side15JumpsReady,"jump start",total+" "+had);
            for(int n=0;n<total;n++){
                int k=scout!=null?0:n;
                if(scout!=null){
                    var f=scout[n].Split(',');var inv=System.Globalization.CultureInfo.InvariantCulture;
                    Side15JumpSet(0,float.Parse(f[0],inv),float.Parse(f[1],inv),float.Parse(f[2],inv),f[4]);
                    side15JumpBit[0]=0;Side15PlaceRamps(game);
                }
                var at=side15JumpAt[k];var dir=WorldData.Direction(side15JumpHead[k]);
                game.Side15ProbeSet(at-dir*(Side15RampLen+80f),side15JumpHead[k]);
                for(int w=0;w<20||game.Side15Loading;w++)yield return null;
                float from=Time.time,top=0,closest=999,air=0,aside=0,told=0;bool shot=false;
                game.Side15ProbeWatch();
                while(Time.time-from<each){
                    game.Side15ProbeLog(n,at,dir,"run");game.Side15ProbeSpin(n,at,dir);
                    game.Side15ProbeEmpty();           // this measures the ramp, not who comes the other way
                    Side15ProbeJumpDrive(game,at,dir);
                    var off=game.Side15Player-at;float along=Vector2.Dot(off,dir);
                    if(Mathf.Abs(along)<30){top=Mathf.Max(top,game.Side15Speed*2.237f);air=Mathf.Max(air,side15AirTime);}
                    if(Mathf.Abs(along)<2)aside=off.x*dir.y-off.y*dir.x;
                    closest=Mathf.Min(closest,off.magnitude);
                    if(along>50)break;
                    if(scout!=null&&n<2&&(Time.time-told>1.5f||Mathf.Abs(along)<30&&Time.time-told>.12f)){
                        told=Time.time;
                        Debug.Log($"AMHERST sidejobs trace along {along:F1} aside {off.x*dir.y-off.y*dir.x:F1} mph {game.Side15Speed*2.237f:F1} y {Valley.CarPos.y:F2} ground {game.TownData.World(game.Side15Player,0).y:F2} turned {Mathf.DeltaAngle(side15JumpHead[k]*Mathf.Rad2Deg,game.Side15Heading*Mathf.Rad2Deg):F0} pitch {(Valley.CarRot*Vector3.forward).y:F2}");
                        if(along>3&&!shot){shot=true;ScreenCapture.CaptureScreenshot(System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT")+"/scout"+n+".png");}
                    }
                    yield return null;
                }
                Side15ProbeJumpKeys(game,false,false,false);
                // On down the line with the foot off, as a driver would, not with the wheel let go.
                for(float t=0;t<1.2f;t+=Time.deltaTime){
                    game.Side15ProbeEmpty();
                    Side15ProbeJumpSteer(game,at,dir,false);
                    yield return null;game.Side15ProbeLog(n,at,dir,"roll-out");game.Side15ProbeSpin(n,at,dir);
                }
                Side15ProbeJumpKeys(game,false,false,false);
                float up=(Valley.CarRot*Vector3.up).y;
                bool ok=side15JumpBit[k]!=0&&up>.8f;if(ok)good++;
                Debug.Log($"AMHERST sidejobs jump {n} {(ok?"GOOD":"BAD")} {side15JumpName[k]} at {at.x:F1},{at.y:F1} closest {closest:F1} m, aside {aside:F1}, {top:F0} mph, {air:F2} s in the air, paid {side15JumpBit[k]!=0}, upright {up:F2}");
            }
            line(good==total,"every jump pays and lands upright",good+" of "+total);
            if(scout==null)yield return Side15ProbeRampTraffic(game,line,Side15JumpCount);
            // Every loss counts: waking at the clinic fills the health up again.
            line(game.Side15ProbeLost<15,"jumps do not hurt",$"health {hurt:F0} to {game.StreetHealthNow:F0}, lost {game.Side15ProbeLost:F0}");
            line(game.StreetCash>cash,"jump paid",game.StreetCash+" "+cash+" "+side15JumpsFound);
        }

        IEnumerator Side15ProbeRampTraffic(Homecoming game,System.Action<bool,string,string> line,int most){
            // Traffic has to get past a ramp without touching it, both ways.
            for(int k=0,done=0;k<Side15JumpCount&&done<most;k++){
                var dir=WorldData.Direction(side15JumpHead[k]);
                // Facing the ramp: a car behind the player's back is out of sight, and traffic takes it away again.
                game.Side15ProbeSet(side15JumpAt[k]+dir*70f,side15JumpHead[k]+Mathf.PI);
                for(int w=0;w<20||game.Side15Loading;w++)yield return null;
                if(!game.Side15ProbeCar(side15JumpAt[k]-dir*62f,dir))continue;
                done++;float gap=99,past=-99;
                for(float t=0;t<45&&past<12;t+=Time.deltaTime){
                    yield return null;
                    if(!game.Side15ProbeCarSee(side15JumpAt[k],dir,ref gap,ref past)){Debug.Log($"AMHERST sidejobs ramp car {k}: taken out of traffic at {past:F1} m");break;}
                }
                line(gap>.1f&&past>0,"traffic goes round ramp "+k,$"gap {gap:F2} m, past {past:F1} m");
            }
        }

        void Side15ProbeJumpDrive(Homecoming game,Vector2 at,Vector2 dir){
            float along=Vector2.Dot(game.Side15Player-at,dir);
            float mph=Mathf.Abs(game.Side15Speed)*2.236936f;
            Side15ProbeJumpSteer(game,at,dir,along<36f&&mph<57f||along>=-12f&&along<28f&&mph<45f);
        }

        void Side15ProbeJumpSteer(Homecoming game,Vector2 at,Vector2 dir,bool gas){
            var me=game.Side15Player;
            float along=Vector2.Dot(me-at,dir);
            // The aim stays 16 m ahead on the ramp's line. Capped, it ended up beside the car and steered it off the road.
            var aim=at+dir*Mathf.Max(along+16f,-110f);
            float want=WorldData.Heading(aim-me);
            float err=Mathf.DeltaAngle(game.Side15Heading*Mathf.Rad2Deg,want*Mathf.Rad2Deg);
            Side15ProbeJumpKeys(game,gas,err< -2.4f,err>2.4f);
        }

        void Side15ProbeJumpKeys(Homecoming game,bool gas,bool left,bool right){
            game.Side15CastHold(Key.W,gas);
            game.Side15CastHold(Key.A,left);
            game.Side15CastHold(Key.D,right);
        }

        IEnumerator Side15ProbeFind(Homecoming game,System.Action<bool,string,string> line){
            float limit=40f,began=Time.time;
            int cash=game.StreetCash,had=side15FindsFound;
            line(true,"find start",had+" 0");
            int set=-1;
            for(int s=0;s<5&&set<0;s++){
                int left=0;for(int i=0;i<8;i++)if(side15FindBit[s*8+i]==0)left++;
                if(left>0)set=s;
            }
            if(set<0)set=0;
            for(int i=0;i<8&&Time.time-began<limit;i++){
                int id=set*8+i;
                if(side15FindBit[id]!=0)continue;
                while(side15FindBit[id]==0&&Time.time-began<limit){
                    Side15ProbeHop(game,side15FindAt[id]);
                    yield return null;
                }
            }
            bool got=side15FindsFound>had;
            bool paid=side15SetPaid[set]!=0&&game.StreetCash>cash;
            line(got,"find finished",side15FindsFound+" "+had);
            line(paid,"find paid",game.StreetCash+" "+cash+" "+side15SetPaid[set]);
            line(Time.time-began<limit,"find time",(int)((Time.time-began)*10)+" "+(int)(limit*10));
        }

        void Side15ProbeHop(Homecoming game,Vector2 to){
            var from=game.Side15Player;
            var d=to-from;
            float dist=d.magnitude;
            float heading=dist>0.05f?WorldData.Heading(d):game.Side15Heading;
            if(dist>70f)game.Teleport(from+d*(70f/dist),heading);
            else game.Teleport(to,heading);
        }
    }

    public sealed partial class Homecoming
    {
        internal void Side15BoardCar(){
            if(!walking)return;
            ToggleCar();
        }
        internal void Side15CastHold(Key key,bool on){
            if(on)castHeld.Add(key);else castHeld.Remove(key);
        }
    }

    public sealed partial class Homecoming
    {
        static readonly string[] side15BlockKind={"player","traffic","loose","police","rival","other","parked"};
        Neighbor side15ProbeStopCar;
        Vector2 side15ProbeStopPos,side15ProbeStopLane,side15ProbeStopFwd;
        int side15ProbeStopUid;

        // For the jump test: the car on that spot, at rest, facing that way.
        internal void Side15ProbeSet(Vector2 at,float bearing)=>Teleport(at,bearing);
        internal void Side15ProbeCollideStep(float dt){collide16Stamp=-1;Collide16Frame(dt);}
        internal Solid8World Side15Solid=>solid8;
        internal bool Side15Loading=>town.Queued>0;
        internal bool Side15ProbeCollideLive=>Collide16Live;

        internal void Side15ClearRivals(){
            for(int i=0;i<3;i++){
                int m=6+i;
                Collide16Drop(m);collide16Way[m]=default;
                collide16PassKey[m]=0;
                collide16PassSide[m]=0;
                collide16Jam[m]=0;
                collide16Back[m]=0;
                collide16Still[m]=0;
                collide16Age[m]=0;
                collide16Try[m]=0;
                collide16Stall[m]=0;
                collide16InWay[m]=null;
            }
            collide16Stamp=-1;
        }

        // Nobody can see this spot.
        internal bool Side15FarOff(Vector2 at)=>(at-player).sqrMagnitude>30*30&&Valley.CamDistance2(data.World(at,1))>60*60;
        internal bool Side15Hidden(Vector2 at)=>(at-player).sqrMagnitude>30*30&&!Valley.Visible(data.World(at,1),3.5f);

        // The course may begin on the middle of a road: keep to the right-hand lane.
        internal Vector2 Side15OwnLane(Vector2 at,Vector2 dir){
            if(!RoadNear(at,out var road)||Mathf.Abs(Vector2.Dot(WorldData.Direction(road.heading),dir))<.9f)return at;
            var right=new Vector2(-dir.y,dir.x);
            float want=Vector2.Dot(data.LanePoint(road.id,road.point,dir)-road.point,right),have=Vector2.Dot(at-road.point,right);
            return want>0&&have<want-.3f?at+right*(want-have):at;
        }

        // Room for a rival here: no car, parked or driving, and no wall.
        internal bool Side15ClearFor(Vector2 at,Vector2 dir,int shape){
            float length=Valley.CarLength[shape%6],width=Valley.CarWidth[shape%6];
            var right=new Vector2(-dir.y,dir.x);
            for(int c=0;c<5;c++)
                if(town.InBuilding(c==4?at:at+dir*((c&1)==0?length*.5f:-length*.5f)+right*((c&2)==0?width*.5f:-width*.5f)))return false;
            Collide16Rebuild();
            for(int i=0;i<collide16Count;i++){
                ref var e=ref collide16List[i];
                if(e.kind==Collide16IsRival||(e.map-at).sqrMagnitude>12*12)continue;
                if(BoxGap(at,dir,length+1f,width+.2f,e.map,e.forward,e.length,e.width,out _)<=0)return false;
            }
            return true;
        }

        internal void Side15ClearUnseenTraffic(Vector2 at,float reach){
            for(int i=traffic.Count-1;i>=0;i--){
                var c=traffic[i];
                if(c.crash8==0&&!c.ride14&&(c.lane-at).sqrMagnitude<reach*reach&&Side15Hidden(c.lane))traffic.RemoveAt(i);
            }
            collide16Stamp=-1;
        }

        internal void Side15ProbeClearTraffic(){
            for(int i=traffic.Count-1;i>=0;i--)if(traffic[i].crash8==0)traffic.RemoveAt(i);
            collide16Stamp=-1;
        }

        internal void Side15ProbeRivalSolids(out int solidRivals,out int looseRivals){
            solidRivals=0;looseRivals=0;
            if(!Collide16Live)return;
            collide16Stamp=-1;
            Collide16Build();
            for(int i=0;i<collide16Count;i++)
                if(collide16List[i].kind==Collide16IsRival)solidRivals++;
            for(int i=0;i<3;i++)
                if(collide16Slot[6+i]!=0)looseRivals++;
        }

        internal void Side15ProbeLoosenRival(int i){
            if(Collide16Live&&Crash8On&&i>=0&&i<3)Collide16Loosen(6+i);
        }

        internal bool Side15ProbeRivalBlocker(int i,Vector2 map,Vector2 forward,float pace,int shape,float want,Vector2 target,out string kind,out int index,out float gap){
            kind="none";index=-1;gap=float.PositiveInfinity;
            if(!Collide16Live||i<0||i>=3)return false;
            int m=6+i,own=10+m;
            int ownLoose=collide16Slot[m]!=0?100+collide16Slot[m]-1:-1;
            float length=Valley.CarLength[shape%6],width=Valley.CarWidth[shape%6];
            collide16Stamp=-1;
            Collide16Build();
            var dir=target-map;
            dir=dir.sqrMagnitude>1?dir.normalized:forward;
            var right=new Vector2(-dir.y,dir.x);
            float look=4+Mathf.Max(pace,5)*1.7f;
            int n=Collide16Near(map,Mathf.Min(80,look+30));
            int blocker=-1;float nearest=float.PositiveInfinity,gapAt=0;
            for(int k=0;k<n;k++){
                ref var e=ref collide16List[collide16Found[k]];
                if(e.key==own||e.key==ownLoose||e.deck!=null)continue;
                var rel=e.map-map;
                float along=Vector2.Dot(rel,dir),side=Vector2.Dot(rel,right);
                float c=Mathf.Abs(Vector2.Dot(e.forward,dir)),s=Mathf.Abs(Vector2.Dot(e.forward,right));
                float room=.5f*(width+e.width*c+e.length*s)+.45f;
                float reach=.5f*(length+e.length*c+e.width*s);
                float speedAlong=Vector2.Dot(e.velocity,dir);
                bool passing=collide16PassKey[m]==e.key;
                if(passing?along<-reach-1:along<=0||Mathf.Abs(side)>=room)continue;
                if(along-reach>look+Mathf.Max(0,-speedAlong)*1.5f||!passing&&speedAlong>Mathf.Max(pace,want)+1)continue;
                if(along<nearest){nearest=along;blocker=collide16Found[k];gapAt=along-reach;}
            }
            if(blocker<0)return false;
            ref var hit=ref collide16List[blocker];
            kind=(uint)hit.kind<(uint)side15BlockKind.Length?side15BlockKind[hit.kind]:hit.kind.ToString();
            index=hit.kind==Collide16IsRival?hit.index-6:hit.index;
            gap=gapAt;
            return true;
        }

        internal void Side15ProbeSlidePlayer(Vector2 at,float bearing){
            ParkPhysics();
            walking=cruise=false;
            speed=0f;
            player=parked=lastPose=at;
            heading=parkedHeading=bodyAngle=yaw=bearing;
            floor=parkFloor=data.spans.Enter(player,WorldData.Direction(heading));
            Physics.SyncTransforms();
        }

        internal void Side15ProbeTrafficCounts(out int trafficCount,out int parkedCount){
            trafficCount=traffic.Count;
            parkedCount=parkedNear.Count;
        }

        internal bool Side15ProbeStraightRoad(out Vector2 lane,out Vector2 along){
            lane=default;along=Vector2.up;
            if(data==null||data.roads==null)return false;
            Vector2 from=default;float longest=0f;
            foreach(var road in data.roads){
                if(road.type<2)continue;
                for(int i=1;i<road.points.Length;i++){
                    Vector2 a=road.points[i-1],b=road.points[i];
                    float length=Vector2.Distance(a,b);
                    if(length<=longest||length>600f||(a-new Vector2(0,500)).sqrMagnitude>2500f*2500f||data.spans.At((a+b)*.5f)!=null)continue;
                    longest=length;from=a;along=(b-a)/length;
                }
            }
            if(longest<220f)return false;
            var across=new Vector2(-along.y,along.x);
            lane=from+across*1.6f;
            return true;
        }

        internal bool Side15ProbeSpawnStopped(Vector2 at,Vector2 along,out Vector2 carLane,out Vector2 carFwd){
            carLane=at;carFwd=along;
            Side15ProbeDropStopped();
            if(data==null||data.roads==null)return false;
            WorldData.Road road=null;int to=0;float best=25f;
            foreach(var r in data.roads){
                if(r.type<2)continue;
                for(int i=1;i<r.points.Length;i++){
                    Vector2 a=r.points[i-1],b=r.points[i],ab=b-a;
                    float length=ab.magnitude;
                    if(length<1f||Mathf.Abs(Vector2.Dot(ab/length,along))<.95f)continue;
                    float t=Mathf.Clamp01(Vector2.Dot(at-a,ab)/(length*length));
                    float d=(a+ab*t-at).sqrMagnitude;
                    if(d<best){best=d;road=r;to=Vector2.Dot(ab,along)>0?i:i-1;}
                }
            }
            if(road==null)return false;
            var c=trafficLive?FreeCar():null;
            if(c==null)c=new Neighbor();
            c.Fresh();c.uid=++carSerial;
            int step=to>0&&Vector2.Dot(road.points[to]-road.points[to-1],along)>0?1:-1;
            c.road=road;c.step=step;c.to=to;
            c.position=at-new Vector2(-along.y,along.x)*1.6f;
            c.type=2;c.color=4;c.factor=0f;c.offset=SideOffset(road);
            c.lane=TrafficLane(c,c.position,to,out c.forward);
            c.deck=data.spans.ForRoad(c.lane,road.id);
            c.speed=c.startSpeed=0f;c.holdFor=1f;
            traffic.Add(c);
            PoseCar(c);
            side15ProbeStopCar=c;side15ProbeStopUid=c.uid;
            side15ProbeStopPos=c.position;side15ProbeStopLane=c.lane;side15ProbeStopFwd=c.forward;
            carLane=c.lane;carFwd=c.forward;
            collide16Stamp=-1;
            return true;
        }

        internal void Side15ProbeKeepStopped(out Vector2 carLane,out float carLength,out float carWidth,out Vector2 carFwd){
            carLane=side15ProbeStopLane;carFwd=side15ProbeStopFwd;
            carLength=Valley.CarLength[2];carWidth=Valley.CarWidth[2];
            for(int i=traffic.Count-1;i>=0;i--){
                var c=traffic[i];
                if(c==side15ProbeStopCar)continue;
                if(c.crash8==0)traffic.RemoveAt(i);
            }
            if(side15ProbeStopCar!=null&&side15ProbeStopCar.uid==side15ProbeStopUid){
                if(!traffic.Contains(side15ProbeStopCar))traffic.Add(side15ProbeStopCar);
                if(side15ProbeStopCar.crash8==0){
                    side15ProbeStopCar.position=side15ProbeStopPos;
                    side15ProbeStopCar.lane=side15ProbeStopLane;
                    side15ProbeStopCar.forward=side15ProbeStopFwd;
                    side15ProbeStopCar.speed=side15ProbeStopCar.startSpeed=0f;
                    side15ProbeStopCar.factor=0f;
                    side15ProbeStopCar.holdFor=1f;
                    side15ProbeStopCar.stuck=0f;
                }
                carLane=side15ProbeStopCar.lane;
                carFwd=side15ProbeStopCar.forward;
                carLength=BodyLength(side15ProbeStopCar);
                carWidth=BodyWidth(side15ProbeStopCar);
            }
            collide16Stamp=-1;
        }

        internal void Side15ProbeDropStopped(){
            if(side15ProbeStopCar!=null){
                if(side15ProbeStopCar.crash8!=0)Crash8Release(side15ProbeStopCar.crash8-1);
                traffic.Remove(side15ProbeStopCar);
                side15ProbeStopCar=null;side15ProbeStopUid=0;
                collide16Stamp=-1;
            }
        }

        // Any number of cars that stand exactly where the check wants them.
        readonly System.Collections.Generic.List<Neighbor> side15ProbeStands=new System.Collections.Generic.List<Neighbor>();
        readonly System.Collections.Generic.List<Vector2> side15ProbeStandAt=new System.Collections.Generic.List<Vector2>();

        // Spawned on the road at 'at', then stood 'aside' from there.
        internal bool Side15ProbeStand(Vector2 at,Vector2 facing,Vector2 aside=default){
            var other=side15ProbeStopCar;int uid=side15ProbeStopUid;
            side15ProbeStopCar=null;
            bool ok=Side15ProbeSpawnStopped(at,facing,out _,out _);
            if(ok){
                var c=side15ProbeStopCar;
                var stand=at+aside;
                c.crash8Blend=stand-c.lane;c.lane=stand;
                side15ProbeStands.Add(c);side15ProbeStandAt.Add(stand);
                collide16Stamp=-1;
            }
            side15ProbeStopCar=other;side15ProbeStopUid=uid;
            return ok;
        }
        internal void Side15ProbeKeepStand(){
            for(int i=traffic.Count-1;i>=0;i--)if(traffic[i].crash8==0&&!side15ProbeStands.Contains(traffic[i]))traffic.RemoveAt(i);
            for(int i=0;i<side15ProbeStands.Count;i++){
                var c=side15ProbeStands[i];
                if(!traffic.Contains(c))traffic.Add(c);
                if(c.crash8==0){c.lane=side15ProbeStandAt[i];c.speed=c.startSpeed=0;c.factor=0;c.holdFor=1;c.stuck=0;}
            }
            collide16Stamp=-1;
        }
        // Stood cars that still make way: they wait like any queue, and keep what they do about a rival.
        internal void Side15ProbeKeepJam(){
            for(int i=traffic.Count-1;i>=0;i--)if(traffic[i].crash8==0&&!side15ProbeStands.Contains(traffic[i]))traffic.RemoveAt(i);
            foreach(var c in side15ProbeStands){
                if(!traffic.Contains(c))traffic.Add(c);
                if(c.crash8==0){c.speed=c.startSpeed=0;c.factor=0;c.holdFor=1;c.stuck=0;}
            }
        }
        internal void Side15ProbeKerb(float metres){collide16Kerb=metres;}
        internal void Side15ProbeJamLog(){
            foreach(var c in side15ProbeStands)Debug.Log(System.FormattableString.Invariant($"AMHERST jam car at {c.lane.x:F1},{c.lane.y:F1} heading {c.forward.x:F2},{c.forward.y:F2} width {BodyWidth(c):F2}")+(RoadNear(c.lane,out var road)?System.FormattableString.Invariant($" from centre {(c.lane-road.point).magnitude:F1} of {road.width:F1}"):""));
        }
        internal void Side15ProbeDropStand(){
            foreach(var c in side15ProbeStands){
                if(c.crash8!=0)Crash8Release(c.crash8-1);
                traffic.Remove(c);
            }
            side15ProbeStands.Clear();side15ProbeStandAt.Clear();collide16Stamp=-1;
        }

        internal float Side15ProbeBoxOverlap(Vector2 aMap,Vector2 aFwd,int aShape,Vector2 bMap,Vector2 bFwd,float bLen,float bWid){
            float gap=BoxGap(aMap,aFwd,Valley.CarLength[aShape%6],Valley.CarWidth[aShape%6],bMap,bFwd,bLen,bWid,out _);
            return Mathf.Max(0f,-gap);
        }
    }

    [DefaultExecutionOrder(200)]
    public sealed class Side15PlayProbe:MonoBehaviour
    {
        static Side15PlayProbe side15PlayLive;
        float side15PlayWait;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Side15PlayProbeBoot(){
            if(!Valley.Has("-sidejobs15Probe")||side15PlayLive!=null)return;
            var go=new GameObject("sidejobs play probe");
            DontDestroyOnLoad(go);
            side15PlayLive=go.AddComponent<Side15PlayProbe>();
        }

        void Update(){
            side15PlayWait+=Time.unscaledDeltaTime;
            var host=Side15Host.Market15Live;
            var game=Homecoming.Game;
            if((host==null||game==null||!game.Side15Alive)&&side15PlayWait<25f)return;
            if(host!=null&&game!=null&&game.Side15Alive&&side15PlayWait<2f)return;
            if(host!=null&&!host.Side15JumpsReady&&side15PlayWait<60f)return;
            if(host==null||game==null||!game.Side15Alive){
                Debug.Log("PROBE FAIL sidejobs play host 0 0");
                Application.Quit();
                enabled=false;
                return;
            }
            enabled=false;
            host.Side15BeginPlayProbe();
        }
    }
}
