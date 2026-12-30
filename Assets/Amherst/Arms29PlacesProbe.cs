#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        double arms29BuildWorst;

        // Orthogonal projections onto the nearest route or walking path in the map survey.
        static readonly Vector2[] arms29Approach={
            new(2273.9f,1053.1f),new(-592.9f,-3233.1f),new(-4503.4f,-1430.9f),
            new(833.3f,-954.7f),new(477.2f,2961.8f),new(576,-2803),new(-3997.5f,3017.3f),
            new(-1132.5f,-3928),new(352,4389.1f),new(1233.5f,-1442.7f),new(2240,-1679.3f),
            new(-4829.2f,1706),new(-2006.5f,-5332.2f),new(-2053.2f,4596.3f),new(-1269.2f,-4362.8f),
            new(-3201.6f,1735.4f),new(-3127,-5228.2f),new(2940.7f,-2436.3f),new(-3475.4f,-7040.5f),
            new(-5309.1f,6021.2f),new(297.3f,-3429.5f),new(-5811.4f,-3755.3f),new(-5512.2f,-598.7f),
            new(659.1f,-983.4f),new(-400,1560.9f)
        };

        partial void Arms29TestPlaces(ref bool done){
            done=true;arms29ProbeSteps=Arms29VisitAll();
        }
        void Arms29Expect(bool ok,string label){
            if(ok)return;
            arms29ProbeFailures++;
            Debug.Log("PROBE FAIL arms29 places "+label);
        }

        // Keep each sample inside a streamed section. A blocked straight approach
        // is a failure to inspect, never counted as proof of a successful walk.
        IEnumerator Arms29WalkLine(string id,Vector2 a,Vector2 b,bool swim){
            int steps=Mathf.Max(1,Mathf.CeilToInt((a-b).magnitude/.3f));
            float last=0;
            for(int k=0;k<=steps;k++){
                var q=Vector2.Lerp(a,b,k/(float)steps);
                if(k%120==0){
                    if(k==0)Teleport(q,WorldData.Heading(b-a));
                    Factions28Foot(q,(b-a).normalized);
                    for(int n=0;n<120&&(n<3||town.Queued>0);n++)yield return null;
                }
                if(!town.Resident(WorldData.Cell(q))){Arms29Expect(false,id+" unloaded "+q);yield break;}
                if(k%8==0)Move10Gather(q,5);
                float ground=Arms29Ground(q);
                bool wet=town.Swim21Surface(q,out float level)&&level>ground;
                if(wet&&swim)ground=level;
                if((wet&&!swim)||(!wet&&!Move10Room(q,ground))||k>0&&Mathf.Abs(ground-last)>.45f){
                    Arms29Expect(false,id+" blocked approach "+q);yield break;
                }
                last=ground;
            }
        }

        IEnumerator Arms29Photo(string path,Vector2 p,float metres=8){
            var eye=p+Vector2.up*metres;
            Factions28Foot(eye,Vector2.down);
            onFootView=true;pitch=-.09f;Pose(1);
            yield return null;yield return null;
            ScreenCapture.CaptureScreenshot(path+".png");
            yield return null;yield return null;
        }

        IEnumerator Arms29VisitAll(){
            var origin=player;float bearing=heading,hour=Valley.Hour;
            bool oldView=onFootView;
            string folder=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR")??Application.temporaryCachePath;
            Directory.CreateDirectory(folder);

            move10Known=move10On=swim21Known=swim21Live=true;
            int boxes=0,taken=0;
            var saved=new int[Arms29.PlaceCount+Arms29.BoxCount];
            Arms29PlacesPack(true,null);
            for(int i=0;i<arms29Sites.Length;i++){
                var s=arms29Sites[i];
                arms29Own=4094;arms29Held=0;
                Valley.RequestHour(s.night?22:14,true);
                var end=s.raft?s.box:s.point;
                if(s.id=="G01"){
                    var door=end+Vector2.up*5;
                    yield return Arms29WalkLine(s.id,arms29Approach[i],door,false);
                    yield return Arms29WalkLine(s.id,door,end,false);
                }else if(!s.snap)yield return Arms29WalkLine(s.id,arms29Approach[i],end,false);
                if(s.raft)yield return Arms29WalkLine(s.id,s.box,s.point,true);
                Teleport(s.point,0);
                Factions28Foot(s.point+Vector2.up*6,Vector2.down);
                for(int n=0;n<150&&(n<8||town.Queued>0);n++)yield return null;
                Arms29Scan();
                var scene=arms29Scenes[i];
                if(scene==null||!scene.live){Arms29Expect(false,s.id+" missing scene");continue;}
                var p=scene.at;
                if(s.snap)yield return Arms29WalkLine(s.id,arms29Approach[i],p,false);
                float ground=Arms29Ground(p);
                if(s.raft){
                    Arms29Expect(town.Swim21Surface(p,out var surface)&&surface-ground>=Swim21Float,"raft depth");
                    ground=surface;
                }
                Arms29Expect(!Move10House(p,.35f)&&scene.top.y-ground>=.6f&&scene.top.y-ground<=1.1f,s.id+" support");
                if(s.yard>=0)Arms29Expect(Factions28Count(s.yard)>0,s.id+" guards");
                if(s.night)Arms29Expect(!s.Open(20+59/60f)&&s.Open(21+1/60f)&&!s.Open(5+1/60f),s.id+" hours");
                arms29Own=0;
                string path=Path.Combine(folder,"arms29-"+s.id);
                yield return Arms29Photo(path,p);
                yield return Arms29Photo(path+"-6m",p,6);
                if(s.night){
                    Valley.RequestHour(14,true);yield return null;
                    yield return Arms29Photo(path+"-day",p);
                    Valley.RequestHour(22,true);yield return null;
                }
                if(s.id=="T02"||s.id=="G01"){
                    Valley.RequestWeather(2,true);
                    yield return new WaitForSeconds(3);
                    yield return Arms29Photo(path+"-rain",p);
                    Valley.RequestWeather(0,true);
                }
                Factions28Foot(p,Vector2.down);
                Move10Begin();
                if(s.raft){swim21Surf=ground;m10Y=ground-1;Swim21Enter(0);}
                Arms29PlacesTick(0);
                if(!s.raft&&Move10Active){
                    Arms29Expect(!Arms29Owns(s.row),s.id+" wind-up");
                    for(int frame=0;frame<45&&!Arms29Owns(s.row);frame++)yield return null;
                }
                Arms29PlacesPack(false,saved);
                Arms29Expect(Arms29Owns(s.row)&&!Arms29Available(i,22)&&saved[i]==s.Minutes&&(!s.raft||arms29Held==0),s.id+" take");
                if(Arms29Owns(s.row))taken++;
                arms29Own=arms29Held=0;
                arms29Played+=s.Minutes*60;
                Arms29Expect(Arms29Available(i,22)==(s.yard<0),s.id+" expiry");
                if(s.yard>=0){
                    player=p+Vector2.right*65;Arms29Scan();
                    Arms29Expect(Arms29Available(i,22),s.id+" exit");
                }
                if(s.slot<0)continue;
                var stand=s.box+Vector2.up;
                Factions28Foot(stand,Vector2.down);Move10Begin();
                yield return null;
                Arms29Scan();
                arms29Own=1<<4;arms29Held=4;
                Array.Clear(arms29Rounds,0,arms29Rounds.Length);
                bool hit=false;
                Arms29Expect(Arms29CanHold&&Move10Room(stand,Arms29Ground(stand)),s.id+" box approach");
                Arms29BoxStruck(player,Vector2.down,4,ref hit);
                int slot=Arms29.PlaceCount+s.slot;
                Arms29Expect(hit&&arms29Until[slot]<=arms29Played,s.id+" empty hands");
                arms29Own=4094;hit=false;
                Arms29BoxStruck(player,Vector2.down,4,ref hit);
                if(hit&&arms29Until[slot]>arms29Played)boxes++;
                for(int r=7;r<12;r++){
                    var row=Arms29.Rows[r];
                    Arms29Expect(arms29Rounds[r]==(r==s.row?row.ownBox:row.box),s.id+" rounds "+r);
                }
                arms29Played+=47*60;
                Arms29Expect(arms29Played<arms29Until[slot],s.id+" 47 minutes");
                arms29Played+=120;
                Arms29Expect(arms29Played>=arms29Until[slot],s.id+" 49 minutes");
            }
            Arms29Expect(taken==Arms29.PlaceCount&&boxes==14,"totals");
            arms29Own=0;arms29Held=0;
            Arms29PlacesPack(true,null);
            Factions28Foot(arms29Sites[Arms29.PlaceCount-1].point+Vector2.up*6,Vector2.down);
            Arms29PlacesTick(0);Arms29PlacesLate(0);
            var watch=Stopwatch.StartNew();
            for(int n=0;n<1200;n++){Arms29PlacesTick(1/60f);Arms29PlacesLate(1/60f);}
            watch.Stop();
            double ms=watch.Elapsed.TotalMilliseconds/1200;
            Arms29Expect(ms<=.02,"tick cost");
            Arms29Expect(arms29BuildWorst<=1,"build cost");
            Debug.Log($"PROBE arms29 places taken={taken} boxes={boxes} mean={ms:F5} ms buildMax={arms29BuildWorst:F4} ms shots={folder}");
            onFootView=oldView;
            Valley.RequestHour(hour,true);Teleport(origin,bearing);
        }
    }
}
#endif
