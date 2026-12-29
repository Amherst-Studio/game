#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int park100Fails,park100Pictures;

        void Park100Check(bool ok,string detail){
            if(!ok)park100Fails++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} park100 {detail}");
        }

        IEnumerator Park100Deadline(){
            yield return new WaitForSecondsRealtime(190);
            Park100Check(false,"timeout at 190 seconds");
            Application.Quit(3);
        }

        int Park100Count(Park100Site site){
            int count=0;
            foreach(var seat in site.seats)
                if(seat.slot>=0&&folks[seat.slot].alive&&folks[seat.slot].park100==seat)count++;
            return count;
        }

        void Park100Census(int index,Vector2 eye){
            int copies=0,total=0;
            for(int i=0;i<folks.Length;i++){
                var a=folks[i];
                if(!a.alive||Factions28Member(a)||(a.map-eye).sqrMagnitude>120*120)continue;
                total++;
                for(int j=0;j<i;j++){
                    var b=folks[j];
                    if(b.alive&&!Factions28Member(b)&&a.rig==b.rig&&a.look==b.look&&
                        (b.map-eye).sqrMagnitude<=120*120&&(a.map-b.map).sqrMagnitude<25*25)copies++;
                }
            }
            int n=Park100Count(park100[index]),min=index==0?14:10;
            Park100Check(n>=min&&n<=min+6&&Mathf.Abs(Valley.Hour-12)<.1f&&Valley.Weather==0,
                $"site={index} noon lawn={n} crowd120={total} target={folkTarget}");
            Park100Check(copies==0,$"site={index} copies25={copies}");
        }

        bool Park100Camera(Park100Site site,int role,int last,Vector2 aim,Vector2 offset,float height,out Vector2 eye){
            eye=default;
            for(int k=0;k<16;k++){
                var q=aim+Direction(Heading(offset)+(k%2)*Mathf.PI+(k/2)*Mathf.PI/8)*offset.magnitude;
                if(town.Blocked(q,.45f)||town.KerbsideTrunk(q,.9f)||town.InBuilding(q))continue;
                bool clear=true;
                for(int j=role;j<=last&&clear;j++){
                    var seat=site.seats[j];
                    if(seat.slot<0)return false;
                    var at=folks[seat.slot].map;
                    clear=Guns27Sight(data.World(q,1.65f),data.World(at,height));
                    for(int step=1;step<16&&clear;step++)
                        clear=!town.KerbsideTrunk(Vector2.Lerp(q,at,step/16f),.62f);
                }
                if(clear){eye=q;return true;}
            }
            return false;
        }

        void Park100GroundCheck(int index,Park100Site site){
            foreach(int role in park100Order){
                if(role>=site.seats.Length)continue;
                var dir=Direction(site.headings[role]);
                var center=site.spots[role]+dir*(role==0?5:role==2?3:role==5?.9f:role>=7?1.04f:0);
                town.Park100Gather(center,9);
                bool grass=site.spots[role]!=default&&Park100Footprint(role,center,dir);
                int count=role>=7?3:role==0||role==5?2:1;
                for(int i=0;i<count;i++){
                    var s=site.seats[role+i];
                    grass&=s.slot>=0&&town.Park100Lawn(folks[s.slot].map)&&!FolkProbePaved(folks[s.slot].map);
                }
                Park100Check(grass,$"site={index} role={role} grass seats={count} center={center}");
                if(role!=0)continue;
                bool clear=town.Park100Corridor(center-dir*6.7f,center+dir*6.7f);
                for(int i=-20;i<=20;i++){
                    var q=center+dir*(i*.335f);
                    clear&=!WildWall22(q,1.5f)&&!WildObstruction22(q,1.5f,data.Height(q)+.95f,2.25f);
                }
                Park100Check(clear,$"site={index} disc clearance=1.5");
            }
        }

        IEnumerator Park100Group(int index,int role,int last,string kind){
            var site=park100[index];
            var seats=site.seats;
            int start=seats[role].slot;
            if(start<0||!folks[start].alive||folks[start].park100!=seats[role]){
                Park100Check(false,$"site={index} missing {kind}");yield break;
            }
            var lead=folks[start];
            Vector2 aim=lead.map,forward=Direction(lead.heading);
            bool game=role==0||role==2;
            if(role==0&&seats[1].slot>=0){
                var other=folks[seats[1].slot];
                forward=(other.map-lead.map).normalized;
                aim=(other.map+lead.map)*.5f;
            }else if(game)aim+=forward*(role==0?5:2.8f);
            else if(last>role)aim+=forward*.65f;
            Vector2 offset=game?Life21Right(forward)*7:Direction(lead.heading+.64f)*6.8f;
            float height=role==0?.97f:role==4?.38f:.72f;
            if(!Park100Camera(site,role,last,aim,offset,height,out var eye)){
                Park100Check(false,$"site={index} {kind} no clear camera");yield break;
            }
            for(int i=role;i<=last;i++)seats[i].grounded100=false;
            HoldCamera(data.World(eye,1.65f),data.World(aim,height),role==0?56:role==2?42:31);
            yield return Settle(8);
            // Watch a live exchange with both players on screen, including the arm poses.
            if(role==0){
                int release=site.throws,catchCount=site.catches;
                float end=Valley.Time+12;
                folkCostSum=folkCostPeak=0;folkCostFrames=0;
                while(Valley.Time<end)yield return null;
                double mean=folkCostSum/Mathf.Max(1,folkCostFrames);
                Debug.Log($"PROBE NOTE park100 site={index} disc people={folkAlive} target={folkTarget} {FolkParts105()}");
                Park100Check(mean>0&&mean<=1&&folkCostPeak<=1.8,
                    $"site={index} disc folkCpuMs={mean:F3} peakMs={folkCostPeak:F3} frames={folkCostFrames}");
                Park100Check(site.throws>release&&site.catches>catchCount&&site.throwError<=.05f&&site.catchError<=.05f,
                    $"site={index} throws={site.throws-release} catches={site.catches-catchCount} releaseM={site.throwError:F4} catchM={site.catchError:F4}");
                // Frame the next flight instead of the wait between passes.
                int previous=site.throws;
                while(Valley.Time<end+7&&site.throws==previous)yield return null;
                if(site.throws!=previous)yield return new WaitForSeconds(.4f);
            }
            int visible=0,near=0,measured=0;
            float worst=0;
            for(int i=role;i<=last;i++){
                var s=seats[i];
                if(s.slot<0||!folks[s.slot].alive||folks[s.slot].park100!=s)continue;
                var f=folks[s.slot];
                if(InView71(lens.WorldToViewportPoint(data.World(f.map,height))))visible++;
                if(f.near<0)continue;
                near++;
                if(s.grounded100){measured++;worst=Mathf.Max(worst,Mathf.Abs(s.groundError));}
            }
            string id="park100-"+(++park100Pictures);
            Park100Check(visible==last-role+1,$"site={index} {kind} {id} visible={visible}");
            if(role>=3)Park100Check(near>0&&measured==near&&worst<=.02f,
                $"site={index} {kind} contactSamples={measured} nearOnly={near} groundM={worst:F4}");
            yield return Shot(id);
            ReleaseCamera();
        }

        // Run the whole search once and print it. The map is fixed, so the game reads the result from a table.
        IEnumerator Park100Places(){
            mute=true;page=0;testThrottle=false;park100Searching=true;
            for(int index=0;index<park100.Length;index++){
                var survey=park100Survey[index]=new Park100Survey(index);var site=park100[index];
                System.Array.Clear(site.spots,0,site.spots.Length);
                yield return FolkStand(survey.center,0,12,0);
                float began=Time.realtimeSinceStartup;
                while(survey.done<8&&Time.realtimeSinceStartup-began<150){
                    Park100Layout(index,site.spots,site.headings,System.Diagnostics.Stopwatch.GetTimestamp()+System.Diagnostics.Stopwatch.Frequency/25);
                    yield return null;
                }
                Debug.Log($"PROBE PLACES site={index} ready={survey.ready} done={survey.done} places={survey.places} trees={survey.trees} cursor={string.Join(",",survey.cursor)}");
                for(int i=0;i<site.spots.Length;i++)
                    Debug.Log(System.FormattableString.Invariant($"PROBE PLACE site={index} seat={i} x={site.spots[i].x:F2} y={site.spots[i].y:F2} h={site.headings[i]:F3}"));
                // One letter per grid point: paving, bare ground, lawn, or a lawn wide enough for a blanket.
                for(float y=-survey.half.y;y<=survey.half.y;y+=2){
                    var line=new System.Text.StringBuilder();
                    for(float x=-survey.half.x;x<=survey.half.x;x+=2){
                        var q=survey.center+new Vector2(x,y);
                        town.Park100Gather(q,3);
                        line.Append(!town.Park100Surface(q)?'#':!town.Park100Lawn(q)?'b':!Park100Footprint(7,q,Vector2.up)?'l':Park100Grass(q,1.94f,false)?'O':'o');
                    }
                    Debug.Log($"PROBE PLACEMAP {index} {line}");
                    yield return null;
                }
            }
        }

        IEnumerator RunPark100Probe(){
            if(Valley.Has("-park100Places")){yield return Settle(12);yield return Park100Places();yield break;}
            var guard=StartCoroutine(Park100Deadline());
            mute=true;page=0;testThrottle=false;
            Directory.CreateDirectory(TestFolder);
            if(auditTarget==null){auditTarget=TestPicture(1920,1080);lens.targetTexture=auditTarget;}
            yield return Settle(12);
            Park100Check(folkReady&&StreetLife,"crowd ready");
            if(!folkReady||!StreetLife)yield break;
            var ids=new int[FolkCapacity];
            var seen=new bool[FolkCapacity];
            float saved=Time.captureDeltaTime;
            Time.captureDeltaTime=.05f;
            for(int index=0;index<2;index++){
                var center=Park100Center(index);
                var eye=center+new Vector2(-12,57);
                var aim=(center-eye).normalized;
                // Give the survey time to find legal seats outside the camera's view.
                HoldCamera(data.World(eye,1.65f),data.World(eye-aim*20,1),65);
                yield return FolkStand(eye-aim*5,Heading(aim),12,0);
                var site=park100[index];
                for(int frame=0;frame<240&&Park100Count(site)<(index==0?16:13);frame++)yield return null;
                HoldCamera(data.World(eye,1.65f),data.World(center,1),65);
                yield return Settle(8);
                TownPops99(eye,ids,seen,false);
                int pops=0;
                folkCostSum=folkCostPeak=0;folkCostFrames=0;
                for(int frame=0;frame<120;frame++){
                    yield return null;
                    pops+=TownPops99(eye,ids,seen,true);
                }
                double mean=folkCostSum/Mathf.Max(1,folkCostFrames);
                Debug.Log($"PROBE NOTE park100 site={index} still people={folkAlive} target={folkTarget} {FolkParts105()}");
                Park100Check(mean>0&&mean<=1&&folkCostPeak<=1.8&&pops==0,
                    $"site={index} folkCpuMs={mean:F3} peakMs={folkCostPeak:F3} frames={folkCostFrames} pops90={pops}");
                Park100Census(index,eye);
                Park100GroundCheck(index,site);
                yield return Park100Group(index,0,1,"disc");
                yield return Park100Group(index,2,2,"fetch");
                yield return Park100Group(index,3,3,"guitar");
                yield return Park100Group(index,4,4,"reader");
                yield return Park100Group(index,5,6,"study");
                yield return Park100Group(index,7,9,"picnic");
                yield return Park100Group(index,10,12,"picnic");
                if(index==0)yield return Park100Group(index,13,15,"picnic");
                // Keep the camera still through departure. A second teleport would clear the cast.
                HoldCamera(data.World(eye,1.65f),data.World(center,1),65);
                yield return Settle(6);
                TownPops99(eye,ids,seen,false);
                pops=0;
                int before=Park100Count(site);
                if(index==0)Valley.RequestHour(DaySteps[3],true);
                else Valley.RequestWeather(2,true);
                for(int frame=0;frame<240;frame++){
                    yield return null;
                    pops+=TownPops99(eye,ids,seen,true);
                    if(index==0&&frame==119){
                        Park100Check(Mathf.Abs(Valley.Hour-DaySteps[3])<.1f&&Park100Count(site)<before,
                            $"dusk hour={Valley.Hour:F2} seated={Park100Count(site)} before={before}");
                        yield return Shot("park100-"+(++park100Pictures));
                        Valley.RequestHour(20,true);
                    }
                }
                int after=Park100Count(site);
                bool weather=index==0?Valley.Hour>=19.9f:Valley.Weather==2;
                Park100Check(weather&&before>0&&after==0&&pops==0,
                    $"{(index==0?"dusk":"rain")} before={before} after={after} pops90={pops}");
                yield return Shot("park100-"+(++park100Pictures));
                ReleaseCamera();
            }
            Time.captureDeltaTime=saved;
            StopCoroutine(guard);
            Debug.Log($"AMHERST park100 probe failures={park100Fails} pictures={park100Pictures}");
        }
    }
}
#endif
