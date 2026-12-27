#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

// -amherstTest -detail -season22Probe [ -gfx low ]
namespace Amherst
{
    public sealed class Season22Probe:MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(!Valley.Has("-season22Probe"))return;
            var go=new GameObject("Season probe");
            DontDestroyOnLoad(go);go.AddComponent<Season22Probe>();
        }
        IEnumerator Start(){
            for(int i=0;i<3600;i++){
                var game=Homecoming.Game;
                if(game!=null&&game.SeasonReady22){
                    yield return game.SeasonProbe22();
                    yield break;
                }
                yield return null;
            }
            Debug.LogError("PROBE FAIL season22 boot timed out");Application.Quit(2);
        }
    }

    public sealed partial class Season22
    {
        internal IEnumerable<Site> ProbeSites(){
            foreach(var page in pages)if(page.tile!=null)
                foreach(var s in page.sites)yield return s;
        }
    }

    public sealed partial class Homecoming
    {
        internal bool SeasonReady22=>ready&&data!=null&&town!=null;
        int seasonFails22;
        string seasonShots22;
        void SeasonLine22(bool ok,string message){
            if(!ok)seasonFails22++;
            Debug.Log((ok?"PROBE PASS ":"PROBE FAIL ")+"season22 "+message);
        }
        internal IEnumerator SeasonProbe22(){
            // Unwind nested enumerators here so an exception cannot leave a test
            // player running with no verdict or strand it in a locked camera.
            var stack=new Stack<IEnumerator>();
            float old=Time.captureDeltaTime;
            stack.Push(SeasonScenarios22());
            while(stack.Count>0){
                object what=null;
                try{
                    var top=stack.Peek();
                    if(!top.MoveNext()){stack.Pop();continue;}
                    what=top.Current;
                }catch(System.Exception e){SeasonLine22(false,e.ToString());break;}
                if(what is IEnumerator child)stack.Push(child);else yield return what;
            }
            ReleaseCamera();Time.captureDeltaTime=old;
            rag10Calm=hiddenTraffic=frozenTraffic=false;
            SeasonLine22(seasonFails22==0,"complete");
            Application.Quit(seasonFails22==0?0:2);
        }
        IEnumerator SeasonShot22(string name){
            if(string.IsNullOrEmpty(seasonShots22)||Valley.Headless)yield break;
            yield return new WaitForEndOfFrame();
            var dest=Path.Combine(seasonShots22,"season22-"+name+".png");
            var shot=CaptureView();
            if(!shot){SeasonLine22(false,"no picture "+name);yield break;}
            try{File.WriteAllBytes(dest,shot.EncodeToPNG());}
            finally{Destroy(shot);}
            SeasonLine22(new FileInfo(dest).Length>0,"picture "+dest);
        }
        IEnumerator SeasonSettle22(int frames){
            for(int i=0;i<frames+360;i++){
                yield return null;
                if(i>=frames&&season22.remaining==0&&town.Queued==0)yield break;
            }
            SeasonLine22(false,"survey timeout "+season22.remaining);
        }
        // Find a real pool within reach of a paved retreat. Point the right
        // front tyre along it using the active car's actual track width.
        bool SeasonCourse22(out Season22.Site pool,out Vector2 stand,out Vector2 axis){
            pool=default;stand=axis=default;
            float best=55*55;
            foreach(var s in season22.ProbeSites()){
                if(s.pool==default||s.low)continue;
                var at=Season22.Map(s.pool);
                float score=(at-player).sqrMagnitude;
                if(score>=best)continue;
                var across=Season22.Map(s.across).normalized;
                var along=new Vector2(across.y,-across.x);
                var start=at-along*6.2f-across*tires[0].transform.localPosition.x;
                if(town.Blocked(start,.97f)||town.Blocked(start+along*4,.96f))continue;
                for(int n=0;n<=8;n++){
                    var p=at+across*(1.05f+n*.15f)-along*.69f;
                    var dest=p+across*.46f;
                    if(folkWalks.Kind(p)!=FolkWalks.Walk||folkWalks.Kind(dest)!=FolkWalks.Walk||
                        town.Blocked(p,.24f)||town.Blocked(dest,.24f)||town.Paving(dest)==1||FolkBumps(p,dest))continue;
                    best=score;pool=s;stand=p;axis=along;break;
                }
            }
            return pool.pool!=default;
        }
        IEnumerator SeasonPass22(Season22.Site site,Vector2 stand,Vector2 axis){
            var system=season22;
            var across=Season22.Map(site.across).normalized;
            var at=Season22.Map(site.pool);
            var start=at-axis*6.2f-across*tires[0].transform.localPosition.x;
            frozenTraffic=hiddenTraffic=rag10Calm=true;
            Place(start,Heading(axis));
            HoldCamera(data.World(at+axis*5-across*3.7f,1.35f),data.World(at,.65f),49);
            yield return SeasonSettle22(40);
            bool same=false;
            foreach(var s in system.ProbeSites())if(s.pool==site.pool)same=true;
            SeasonLine22(same,"same surveyed pool after reposition "+at);
            if(!same){rag10Calm=hiddenTraffic=frozenTraffic=false;yield break;}
            int slot=FolkSlot();
            SeasonLine22(slot>=0,"pedestrian available");
            if(slot<0){rag10Calm=hiddenTraffic=frozenTraffic=false;yield break;}
            var f=FolkMake(slot,stand,Heading(-across));
            f.state=FolkState.Standing;f.clock=15;f.pace=0;f.partner=-1;f.act=Doing.Bus;f.face=at;
            int person=f.id,hits=system.splashes,wakes=system.lifted;
            speed=14;Engage();
            for(int j=0;j<4;j++)tires[j].rotationSpeed=speed/tires[j].radius*Mathf.Rad2Deg;
            bool pictured=false,wet=false,travelling=false,early=false;float retreat=0,rise=0;
            for(int i=0;i<23;i++){
                yield return null;
                if(!f.alive||f.id!=person)break;
                float left=f.seasonWet22-Valley.Time;
                travelling|=left>3.6f;
                early|=left>3.6f&&f.seasonLift22>.001f;
                wet|=left>0&&left<=3.6f;
                retreat=Mathf.Max(retreat,Vector2.Dot(f.map-stand,across));
                rise=Mathf.Max(rise,f.seasonLift22);
                if(!pictured&&rise>.07f){pictured=true;yield return SeasonShot22("wheel");}
            }
            SeasonLine22(system.splashes>hits,"wheel crossed water, sheets "+(system.splashes-hits));
            SeasonLine22(system.lifted>wakes,"car wake "+(system.lifted-wakes));
            SeasonLine22(travelling&&!early,"spray reached the walker before the jump");
            SeasonLine22(wet&&retreat>.23f&&rise>.08f&&!town.InBuilding(f.map),
                $"soaked {wet}, retreated {retreat:F2} m, rose {rise:F2} m");
            ParkPhysics();speed=0;rag10Calm=hiddenTraffic=frozenTraffic=false;
        }
        // Point the camera at a real lower roof edge instead of hoping the
        // street selected for the wheel pass also has pitched roofs.
        bool SeasonRoofShot22(){
            var key=Cell(player);
            float best=90*90;
            Vector3 eye=default,target=default;
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                int count=town.SeasonEaves22(key+new Vector2Int(x,y),out var points,out int first);
                for(int i=0;i<count;i+=season22.low?3:1){
                    var e=points[first+i];
                    var p=Season22.Map(e);
                    float d=(p-player).sqrMagnitude,h=e.y-data.Height(p);
                    if(d>best||h<1.5f||h>12)continue;
                    for(int j=0;j<8;j++){
                        var way=Direction(Heading(player-p)+j*(Mathf.PI*.25f));
                        if(!season22.Dry(p+way*5)||town.InBuilding(p+way*2)||town.InBuilding(p+way*.6f))continue;
                        best=d;eye=data.World(p+way*5,1.72f);target=e-Vector3.up*1.2f;
                        break;
                    }
                }
            }
            if(target==default)return false;
            HoldCamera(eye,target,56);
            return true;
        }
        IEnumerator SeasonMeadow22(){
            // Survey real open-ground sites on the existing grass probe route.
            foreach(var spot in new[]{new Vector2(-4600,2752),new Vector2(-2060,2895),new Vector2(-2560,3560)}){
                Place(spot,0);
                yield return SeasonSettle22(55);
                Vector3 target=default;
                float best=60*60;
                foreach(var site in season22.ProbeSites()){
                    if(site.pond||site.bank==default||season22.low&&site.seed>.55f)continue;
                    float d=(Season22.Map(site.bank)-spot).sqrMagnitude;
                    if(d<15*15||d>best)continue;
                    best=d;target=site.bank;
                }
                if(target==default)continue;
                HoldCamera(data.World(spot,2.1f),target+Vector3.up*.9f,52);
                yield return SeasonSettle22(28);
                var p=Season22.Map(target);
                SeasonLine22(season22.banks>0&&season22.mist>.8f&&season22.Dry(p)&&
                    Mathf.Abs(data.Height(p)-target.y)<.008f,"dawn mist above meadow "+p);
                yield return SeasonShot22("meadow");
                ReleaseCamera();
                yield break;
            }
            SeasonLine22(false,"no meadow bank along the grass route");
        }
        IEnumerator SeasonScenarios22(){
            testing=true;page=0;mute=true;
            SeasonLine22(season22!=null,"enabled (use -amherstTest -detail)");
            if(season22==null)yield break;
            var s=season22;
            Time.captureDeltaTime=.05f;
            seasonShots22=System.Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(!Valley.Headless&&!string.IsNullOrEmpty(seasonShots22))Directory.CreateDirectory(seasonShots22);
            Valley.RequestHour(6.55f,true);Valley.RequestWeather(0,true);
            var downtown=new Vector2(-389.5f,1575);
            Place(downtown,0);
            walking=true;ParkAside(downtown+Vector2.up*25,Vector2.down);Pose(1);
            HoldCamera(data.World(downtown,2.1f),data.World(downtown+Vector2.down*24,1.6f),54);
            yield return SeasonSettle22(70);
            // The old fixed place is inside a wall since the streets have their real widths.
            var ahead=Vector2.down;
            if(ProbePavement22(downtown,out var walk22,out float bearing)){
                ahead=Direction(bearing);downtown=walk22;
                Place(downtown,bearing);
                HoldCamera(data.World(downtown,2.1f),data.World(downtown+ahead*24,1.6f),54);
                yield return SeasonSettle22(70);
            }
            // The standalone probe can have started in a saved rainstorm.
            for(int i=0;i<1600&&s.water>0;i++)s.Climate(.05f);
            var breeze=Season22.Wind;
            float dry=s.water;
            ReleaseCamera();Place(downtown,Heading(ahead));
            HoldCamera(data.World(downtown,2.1f),data.World(downtown+ahead*24,1.6f),54);
            Valley.RequestWeather(2,true);
            for(int i=0;i<38;i++)yield return null;
            float part=s.water;
            for(int i=0;i<86;i++)yield return null;
            SeasonLine22(dry<part&&part<s.water&&s.water>.95f,$"filling {dry:F2} {part:F2} {s.water:F2}");
            SeasonLine22((breeze-Season22.Wind).sqrMagnitude>.01f&&Season22.Wind==Valley.Wind,"shared gust "+Season22.Wind);
            SeasonLine22(s.exhaust>0&&s.breath>0,$"cold exhaust {s.exhaust}, breath {s.breath}");
            var writer=new Net16.Net16Writer(3);
            var reader=new Net16.Net16Reader();
            var guest=new Season22(data,town){water=0,drain=0};
            s.WriteFilm(writer);
            for(int j=0;j<10;j++){
                guest.ReadFilm(reader.Set(writer.Data,0,writer.Length));
                for(int k=0;k<4;k++)guest.FollowHost(.05f);
            }
            SeasonLine22(reader.Ok&&reader.Left==0&&Mathf.Abs(guest.water-s.water)<.035f&&Mathf.Abs(guest.drain-s.drain)<.06f,
                $"joining guest water {guest.water:F2}, runoff {guest.drain:F2}");
            int count=0,bad=0;
            foreach(var q in s.ProbeSites())if(q.pool!=default){
                count++;
                var p=Season22.Map(q.pool);
                if(!s.Dry(p)||Mathf.Abs(data.Height(p)-q.pool.y)>.008f||town.Paving(p)==2)bad++;
            }
            SeasonLine22(count>0&&bad==0,$"{count} pools, misplaced {bad}");
            seasonTicks22=seasonPeak22=seasonBytes22=0;seasonFrames22=0;
            int frames=0,drawn=0,peakRenderers=0;
            for(int i=0;i<140;i++){
                yield return null;frames++;
                if(s.renderers>0)drawn++;
                peakRenderers=Mathf.Max(peakRenderers,s.renderers);
            }
            double mean=1000.0*seasonTicks22/System.Diagnostics.Stopwatch.Frequency/Mathf.Max(1,seasonFrames22);
            SeasonLine22(seasonFrames22>=frames-1&&mean<.2,$"CPU mean {mean:F4} ms, peak {seasonPeak22*1000.0/System.Diagnostics.Stopwatch.Frequency:F3} ms, {seasonFrames22} frames, low {s.low}");
            SeasonLine22(seasonBytes22==0,$"allocated {seasonBytes22} bytes after warmup");
            SeasonLine22(Valley.Headless?drawn==0:drawn>0&&!s.Exhausted,$"draw frames {drawn}, peak active renderers {peakRenderers}, headless {Valley.Headless}");
            SeasonLine22(s.falling>0&&s.tumbling>0&&s.drifts>0,$"fall {s.falling}, tumble {s.tumbling}, drifts {s.drifts}");
            SeasonLine22(s.rings>0&&s.streams>0,$"rings {s.rings}, flowing gutters {s.streams}");
            yield return SeasonShot22("street");
            bool course=SeasonCourse22(out var pool,out var stand,out var axis);
            for(int k=0;k<2&&!course;k++){
                ReleaseCamera();
                Place(k==0?new Vector2(-401.25f,1419):new Vector2(-330,1850),0);
                yield return SeasonSettle22(65);
                course=SeasonCourse22(out pool,out stand,out axis);
            }
            SeasonLine22(course,"gutter and walk for wheel pass");
            if(course)yield return SeasonPass22(pool,stand,axis);
            ReleaseCamera();
            Valley.RequestHour(22,true);
            Place(downtown,Heading(ahead));
            HoldCamera(data.World(downtown,2.1f),data.World(downtown+ahead*24,1.6f),54);
            yield return SeasonSettle22(55);
            SeasonLine22(Valley.Night>.7f&&s.water>.9f&&s.mist==0,"wet night");
            yield return SeasonShot22("night");
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            int drips=s.drips,roofs=s.eaves;
            for(int i=0;i<55;i++)yield return null;
            if(!Valley.Headless)SeasonLine22(SeasonRoofShot22(),"visible roof selected");
            for(int i=0;i<61;i++)yield return null;
            SeasonLine22(s.water>.5f&&s.water<.99f&&s.drain>0&&s.drips>drips,$"after rain water {s.water:F2}, canopy drops {s.drips-drips}");
            if(!Valley.Headless)SeasonLine22(s.eaves>roofs,"roof drops "+(s.eaves-roofs));
            yield return SeasonShot22("after-rain");
            ReleaseCamera();
            // Accelerate the identical local water-balance step only. No changes
            // to the world clock, traffic or the tested geometry.
            for(int i=0;i<800&&s.water>0;i++)s.Climate(.05f);
            yield return null;
            SeasonLine22(s.water==0&&s.pools==0&&s.drain==0,"dried out");
            var beach=new Vector2(-179,-2922);
            Valley.RequestHour(6.75f,true);
            yield return SeasonMeadow22();
            Place(beach,Heading(new Vector2(-.43f,-.903f)));
            walking=true;cruise=hood=onFootView=false;ParkAside(beach+Vector2.up*25,Vector2.down);
            Pose(1);
            // Beside the traveler, not inside the head.
            HoldCamera(data.World(beach,1.65f)+new Vector3(1.6f,0,1.2f),data.World(beach,1.65f)+new Vector3(-15,-1,32),57);
            yield return SeasonSettle22(88);
            bool stale=false,pond=false;
            foreach(var q in s.ProbeSites()){
                if(q.pool!=default&&(Season22.Map(q.pool)-downtown).sqrMagnitude<100*100)stale=true;
                if(q.pond&&Mathf.Abs(q.bank.y+28.96f)<.01f&&Valley.Visible(q.bank,15))pond=true;
            }
            SeasonLine22(!stale&&pond&&s.banks>0&&s.mist>.8f,$"teleported to pond at dawn, banks {s.banks}");
            yield return SeasonShot22("daybreak");
            Valley.RequestHour(11,true);
            for(int i=0;i<65;i++)yield return null;
            SeasonLine22(s.mist==0&&s.banks==0&&s.cold==0,"mist lifted");
            yield return SeasonShot22("late-morning");
            SeasonLine22(!s.Exhausted,"all surveyed surfaces and leaves fit in the pools");
            SeasonLine22(season22==s,"system remained live");
            double total=1000.0*seasonTicks22/System.Diagnostics.Stopwatch.Frequency/Mathf.Max(1,seasonFrames22);
            SeasonLine22(total<.2,$"including streaming, wheel pass and teleports {total:F4} ms mean over {seasonFrames22} frames");
        }
    }
}
#endif
