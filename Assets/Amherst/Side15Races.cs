using System.Collections.Generic;
using UnityEngine;

// Six street races on real roads. Digit 8 starts one at its gate, 9 leaves it.
namespace Amherst
{
    public sealed partial class Side15Host
    {
        const int Side15RaceCount=6,Side15RivalCount=3,Side15GateMax=16;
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
        int side15GateCount;
        readonly Side15Rival[] side15Rival=new Side15Rival[Side15RivalCount];
        string side15RaceLine="",side15RaceSub="";
        int side15RaceStamp=-1;
        Material side15ArchMat;

        sealed class Side15Rival
        {
            public Vector2 map,forward;
            public float speed,travel,along;
            public int gate,shape,paint;
            public bool done;
        }

        void Side15RacesStart(Homecoming game){
            for(int i=0;i<Side15RivalCount;i++)side15Rival[i]=new Side15Rival();
            for(int i=0;i<Side15RaceCount;i++)side15RacePath[i]=new List<Vector2>(160);
            Side15MakeArchMat();
            Side15BuildRaces(game);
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
            for(int i=start;i<leg.Count&&path.Count<220;i++)path.Add(leg[i]);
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
            side15Race=race;side15RaceOn=true;side15RaceGate=1;side15RaceClock=0;side15RaceCount=3.2f;side15RacePlace=1;
            if(side15RaceNight[race])Valley.RequestHour(21.4f,true);
            Side15LayGates(race);
            var path=side15RacePath[race];
            var ahead=WorldData.Direction(side15RaceHead[race]);
            var side=new Vector2(-ahead.y,ahead.x);
            // Chase camera looks forward, so the grid sits beside and ahead of the player.
            float[] gridAhead={7.4f,7.4f,12.2f};
            float[] gridSide={-2.7f,2.7f,0f};
            var stand=game.Side15Player;
            for(int i=0;i<Side15RivalCount;i++){
                var r=side15Rival[i];
                r.map=stand+ahead*gridAhead[i]+side*gridSide[i];
                r.forward=ahead;r.speed=0;r.travel=0;r.along=Side15Along(path,r.map);r.gate=1;r.done=false;
                r.shape=(race+i)%6;r.paint=i;
            }
            Side15ChimePlay(side15RaceClip,.5f);
            game.Side15Tell(Side15RaceName[race]);
            side15RaceStamp=-1;
        }

        void Side15LayGates(int race){
            side15GateCount=0;
            var path=side15RacePath[race];
            if(path==null||path.Count<2)return;
            float walked=0,next=0;
            side15Gate[0]=path[0];side15GateHead[0]=WorldData.Heading(path[1]-path[0]);side15GateCount=1;
            for(int i=1;i<path.Count&&side15GateCount<Side15GateMax;i++){
                walked+=Vector2.Distance(path[i-1],path[i]);
                if(walked>=next+90||i==path.Count-1){
                    side15Gate[side15GateCount]=path[i];
                    side15GateHead[side15GateCount]=WorldData.Heading(path[i]-path[i-1]);
                    side15GateCount++;
                    next=walked;
                }
            }
        }

        void Side15RaceClear(bool told){
            if(told&&side15RaceOn&&side15Game!=null)side15Game.Side15Tell("Race left");
            side15RaceOn=false;side15Race=-1;side15RaceCount=0;side15GateCount=0;
            side15RaceLine="";side15RaceStamp=-1;
        }

        void Side15RacesTick(Homecoming game,float dt){
            side15NearRace=game.Side15Walking?-1:Side15NearestRace(game.Side15Player,28);
            if(!side15RaceOn||side15Race<0||dt<=0){Side15RaceText();return;}
            if(game.Side15Walking){Side15RaceClear(true);return;}
            if(Side15HitHard(game)){Side15RaceClear(false);game.Side15Tell("The race ends with the wreck");return;}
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
            side15RacePlace=1;
            float mine=Side15Along(side15RacePath[side15Race],here);
            for(int i=0;i<Side15RivalCount;i++)if(!side15Rival[i].done&&side15Rival[i].along>mine+2)side15RacePlace++;
            if(side15RaceGate>=side15GateCount)Side15RaceFinish(game);
            Side15RaceText();
        }

        void Side15DriveRivals(Homecoming game,float dt){
            var path=side15RacePath[side15Race];
            if(path==null||path.Count<2)return;
            var data=game.TownData;
            for(int n=0;n<Side15RivalCount;n++){
                var r=side15Rival[n];
                if(r.done)continue;
                int look=Side15NearestIndex(path,r.map);
                int aim=Mathf.Min(path.Count-1,look+2);
                var target=path[aim];
                var to=target-r.map;
                float want=16+n*1.1f;
                if(side15Race==3)want+=4;
                if(side15RaceNight[side15Race])want-=1.5f;
                if(data!=null&&data.controls!=null&&game.RoadNear(r.map,out var road)){
                    int mph=data.controls.Speed(road.id,r.map,r.forward);
                    if(mph>0)want=Mathf.Min(want,mph*.44704f*1.05f);
                }
                if(aim+1<path.Count){
                    float bend=Mathf.Abs(Mathf.DeltaAngle(WorldData.Heading(path[aim]-r.map)*Mathf.Rad2Deg,WorldData.Heading(path[aim+1]-path[aim])*Mathf.Rad2Deg))*Mathf.Deg2Rad;
                    if(bend>.28f)want=Mathf.Min(want,7.5f+Vector2.Distance(r.map,path[aim])*.35f);
                }
                r.speed=Mathf.MoveTowards(r.speed,want,(want<r.speed?14:7)*dt);
                if(to.sqrMagnitude>.04f){
                    float facing=WorldData.Heading(r.forward);
                    float turn=Mathf.DeltaAngle(facing*Mathf.Rad2Deg,WorldData.Heading(to)*Mathf.Rad2Deg)*Mathf.Deg2Rad;
                    float rate=Mathf.Lerp(3.2f,1.5f,Mathf.Clamp01(r.speed/28))*dt;
                    facing+=Mathf.Clamp(turn,-rate,rate);
                    r.forward=WorldData.Direction(facing);
                }
                var next=r.map+r.forward*(r.speed*dt);
                r.travel+=Vector2.Distance(r.map,next);
                r.map=next;
                r.along=Side15Along(path,r.map);
                if(r.gate<side15GateCount&&(r.map-side15Gate[r.gate]).sqrMagnitude<16*16)r.gate++;
                if(r.gate>=side15GateCount||r.along>Side15PathLength(path)-8)r.done=true;
            }
        }

        void Side15RaceFinish(Homecoming game){
            int place=side15RacePlace;
            int race=side15Race;
            float time=side15RaceClock;
            if(side15Best[race]<=0||time<side15Best[race])side15Best[race]=time;
            int pay=place==1?Side15RacePrize[race]:place==2?Side15RacePrize[race]/2:place==3?Side15RacePrize[race]/4:20;
            Side15Pay(game,pay,"race");
            if(place==1&&side15RaceWon[race]==0){side15RaceWon[race]=1;side15RaceWins++;}
            Side15ChimePlay(side15RaceClip,.6f);
            game.Side15Tell((place==1?"Won  $":"Finished  $")+pay+"   "+Side15Clock(time));
            Side15RaceClear(false);
        }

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
            if(!side15RaceOn||side15Game==null||side15Game.TownData==null)return;
            var data=side15Game.TownData;
            for(int i=0;i<Side15RivalCount;i++){
                var r=side15Rival[i];
                var pos=data.World(r.map,.02f);
                if(!Valley.Visible(pos,8))continue;
                var rot=data.Orientation(r.map,WorldData.Heading(r.forward));
                var shell=side15Game.Side15Shell(r.shape);
                var paint=side15Paint[r.paint%3];
                if(shell!=null)Side15Put(shell,paint,Matrix4x4.TRS(pos,rot,Vector3.one));
                else Side15Put(side15Cube,paint,Matrix4x4.TRS(pos+Vector3.up*.6f,rot,new Vector3(1.8f,1.1f,4.4f)));
                Side15WheelAt(pos,rot,new Vector3(.78f,.34f,1.35f),r.travel);
                Side15WheelAt(pos,rot,new Vector3(-.78f,.34f,1.35f),r.travel);
                Side15WheelAt(pos,rot,new Vector3(.78f,.34f,-1.35f),r.travel);
                Side15WheelAt(pos,rot,new Vector3(-.78f,.34f,-1.35f),r.travel);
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
            side15ArchMat.SetColor("_EmissiveColor",new Color(.18f,.52f,.48f)*36f);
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
    }
}
