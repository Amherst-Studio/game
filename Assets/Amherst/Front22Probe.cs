#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Clock=System.Diagnostics.Stopwatch;
using K=Amherst.FrontKind22;

// -amherstTest -detail -front22Probe. This owns its run (no regular DriveTest).
namespace Amherst {
    internal sealed class FrontRun22 : MonoBehaviour {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(!Valley.Has("-front22Probe"))return;
            var go=new GameObject("Front22 probe");DontDestroyOnLoad(go);go.AddComponent<FrontRun22>();
        }
        IEnumerator Start(){
            double limit=Time.realtimeSinceStartupAsDouble+120;
            while((!Homecoming.Game||!Homecoming.Game.Side15Alive||Valley.Frame<12)&&Time.realtimeSinceStartupAsDouble<limit)yield return null;
            var game=Homecoming.Game;
            if(!game||!game.Side15Alive||!Valley.Testing){
                Debug.LogError("PROBE FAIL front22 needs a ready game with -amherstTest -detail");Application.Quit(3);yield break;
            }
            var run=game.FrontProbe22();
            // Iterate this one flat coroutine explicitly so failures always have
            // the same prefix, even if a screenshot could not be written.
            while(true){
                bool more;
                try{more=run.MoveNext();}
                catch(Exception e){
                    Debug.LogError("PROBE FAIL front22 "+e);game.ReleaseCamera();Application.Quit(3);yield break;
                }
                if(!more)yield break;
                yield return run.Current;
            }
        }
    }

    public sealed partial class Neighborhood {
        internal bool FrontQuiet22(Vector2 at){
            if(frontFault22||fabric==null||frontFrame22.sites==0||frontFrame22.waiting>0)return false;
            var home=WorldData.Cell(at);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var key=home+new Vector2Int(i,j);
                if(FabricGap(key,frontEye22)<95&&fabric.cells.ContainsKey(key)&&
                    (!fabricLive.TryGetValue(key,out var live)||!live.nearShown))return false;
            }
            return true;
        }
        internal bool FrontFits22=>frontArt22!=null&&!frontArt22.Exhausted;
        internal bool FrontOff22()=>frontArt22==null&&frontFrame22.instances==0&&frontFrame22.sites==0;
        internal int FrontRead22(Vector2 at){
            // Null graphics has no FabricDraw to publish a page. Exercise the
            // same loader, including the real kit and room hooks, without a GPU.
            if(fabric==null)return -1;
            var cell=WorldData.Cell(at);
            if(!fabric.cells.ContainsKey(cell))return -1;
            using var built=new FabricReader(fabric,Data).Read(cell,true);
            return built.fronts22?.Count??0;
        }
        internal bool FrontFind22(K kind,Vector2 around,out FrontSite22 found){
            found=default;
            float best=85*85;
            foreach(var pair in fabricLive){
                var live=pair.Value;
                if(!live.nearShown||live.front22==null)continue;
                foreach(var s in live.front22){
                    if(s.kind!=kind||(s.Ground||kind==K.Workshop)&&s.attempt!=FrontPlaced22)continue;
                    if(kind==K.Porch&&(s.rank<110||s.glow>0))continue;
                    if(kind==K.Window&&(s.roll>=.48f||!HomeHours.Lit(s.rank,HomeHours.At(20))))continue;
                    float distance=(s.Map-around).sqrMagnitude;
                    if(distance>=best)continue;
                    found=s;best=distance;
                }
            }
            return best<85*85;
        }
        internal int FrontShown22(K kind,Vector2 around){
            int count=0;
            foreach(var pair in fabricLive){
                var live=pair.Value;
                if(!live.nearShown||live.front22==null)continue;
                foreach(var s in live.front22)if(s.kind==kind&&s.shown&&(s.Map-around).sqrMagnitude<65*65)count++;
            }
            return count;
        }
        internal bool FrontSensed22(Vector3 at){
            for(int i=0;i<frontLampCount22;i++)
                if((frontLamps22[i].at-at).sqrMagnitude<.001f&&frontLamps22[i].glow>0)return true;
            return false;
        }
        internal long FrontSurvey22(Vector2 at,out int sites,out int ground,out int bad){
            long hash=0;sites=ground=bad=0;
            foreach(var pair in fabricLive){
                var live=pair.Value;
                if(!live.nearShown||live.front22==null)continue;
                foreach(var s in live.front22){
                    if((s.Map-at).sqrMagnitude>66*66||s.attempt==FrontRejected22)continue;
                    sites++;
                    unchecked{hash+=((long)Mathf.RoundToInt(s.at.x*100)*73856093)^(Mathf.RoundToInt(s.at.z*100)*19349663L)^
                        ((int)s.kind*83492791L+Mathf.RoundToInt(s.roll*65536));}
                    if(!s.Ground&&s.kind!=K.Workshop)continue;
                    ground++;
                    var f=FrontMap22(s.face);
                    var p=s.Map+(s.kind==K.Workshop?f*.6f:Vector2.zero);
                    if(s.attempt!=FrontPlaced22||!FrontClear22(p,f,new Vector2(-f.y,f.x),FrontHalf22(s),
                        s.kind==K.Table||s.kind==K.Board,s.kind==K.Drive,s.kind==K.Workshop,out var actual,out _)||
                        Mathf.Abs(actual.y-s.at.y)>.02f)bad++;
                }
            }
            return hash;
        }
    }

    public sealed partial class Homecoming {
        int frontFails22;
        void FrontCheck22(bool ok,string detail){
            if(!ok)frontFails22++;
            Debug.Log((ok?"PROBE PASS ":"PROBE FAIL ")+"front22 "+detail);
        }
        void FrontPhoto22(string name){
            string dir=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrWhiteSpace(dir))return;
            Directory.CreateDirectory(dir);
            var image=CaptureView();
            try{
                if(!image)throw new IOException("no image");
                var file=Path.Combine(dir,"front22-"+name+".png");
                File.WriteAllBytes(file,image.EncodeToPNG());
                float low=1,high=0;
                for(int y=1;y<20;y++)for(int x=1;x<32;x++){
                    float grey=image.GetPixel(image.width*x/32,image.height*y/20).grayscale;
                    low=Mathf.Min(low,grey);high=Mathf.Max(high,grey);
                }
                FrontCheck22(high-low>.015f&&new FileInfo(file).Length>1024,"photo "+name+" "+image.width+"x"+image.height);
            }finally{if(image)Destroy(image);}
        }
        internal IEnumerator FrontProbe22(){
            Vector2 homes=new Vector2(-770.08f,3091.70f),shops=new Vector2(-270.19f,1109.29f),snell=new Vector2(-1282.84f,2653.90f);
            if(Valley.Headless){
                int read=town.FrontRead22(homes);
                FrontCheck22(town.FrontOff22()&&read>0,"renderer idle, real page sites "+read);
                Debug.Log("AMHERST front22 graphics, pictures and draw cost skipped for a headless run");
                Application.Quit(frontFails22==0?0:3);yield break;
            }
            page=0;mute=true;          // not cleanFrame: that stops the world, and nothing would move
            long original=0,busyTicks=0,totalTicks=0,allocated=0;
            int busy=0,samples=0,peak=0;
            var end=new WaitForEndOfFrame();
            bool photos=!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR"));
            for(int stop=0;stop<4;stop++){
                bool shop=stop==1,drive=stop==2;
                var origin=shop?shops:drive?snell:homes;
                float bearing=shop?.83748f:drive?1.6411f:1.31804f;
                var aim=shop?new Vector2(-261.29f,1119.17f):drive?new Vector2(-1285.9f,2666.6f):new Vector2(-763.9f,3112.7f);
                var eye=data.World(origin,1.71f);var target=data.World(aim,shop?1.58f:2.1f);
                Teleport(origin,bearing);page=0;
                Valley.RequestWeather(0,true);Valley.RequestHour(shop?12:6,true);
                HoldCamera(eye,target,56);
                double limit=Time.realtimeSinceStartupAsDouble+60;
                int quiet=0;
                while(quiet<30&&Time.realtimeSinceStartupAsDouble<limit){
                    yield return null;
                    if(page!=0)page=0;
                    quiet=town.Queued==0&&town.FrontQuiet22(origin)?quiet+1:0;
                    var frame=town.frontFrame22;
                    if(frame.waiting>0){busy++;busyTicks+=frame.ticks;}
                }
                FrontCheck22(quiet==30,"stream stop "+stop+" sites "+town.frontFrame22.sites+" waiting "+town.frontFrame22.waiting);
                if(quiet<30)continue;
                long hash=town.FrontSurvey22(origin,out int count,out int ground,out int bad);
                FrontCheck22(count>0&&bad==0&&(shop||ground>0),$"stop {stop} contacts {ground}, bad {bad}, sites {count}, hash {hash}");
                if(stop==0)original=hash;
                else if(stop==3){
                    FrontCheck22(original!=0&&original==hash,"same sites after retirement and return");
                    break;
                }
                if(shop){
                    FrontCheck22(!town.Resident(WorldData.Cell(homes)),"residential block retired");
                    FrontCheck22(town.frontFrame22.open>0,"stationary view after teleport has open signs "+town.frontFrame22.open);
                }

                // Turn away between visits, just as a player does when walking
                // around the block. Stay trained on the driveway for one jump.
                int parkedBefore=0,evening=0,late=0,tables=0;
                int views=shop?4:drive?3:6;
                for(int v=0;v<views;v++){
                    float hour=shop?(v==0?12:v==1?20:v==2?1:13):drive?(v==0?5.5f:12):
                        v==0?6:v==1?13:v==2?20:v==3?3:v==4?5.9f:1.25f;
                    string name=shop?"shops":drive?"drive":"homes";
                    Valley.RequestHour(hour,true);
                    Valley.RequestWeather(shop&&v==3?2:0,true);
                    if(!(drive&&v==1)){
                        var high=eye+Vector3.up*15;
                        HoldCamera(high,high+Vector3.up+Vector3.forward*.06f,36);
                        for(int i=0;i<5;i++)yield return null;
                    }
                    bool porch=!drive&&!shop&&v==5;
                    var look=target;var from=eye;
                    if(!drive&&!shop&&v>=2&&!porch)look=data.World(new Vector2(-773,3074.88f),2.2f);
                    if(drive&&town.FrontFind22(K.Drive,origin,out var car))look=car.at+Vector3.up*.75f;
                    if(shop&&town.FrontFind22(K.Vent,aim,out var vent)){
                        look=vent.at-Vector3.up*.49f;
                        from=look+vent.face*5.4f;from.y=data.Height(new Vector2(from.x,-from.z))+1.72f;
                    }
                    if(porch&&town.FrontFind22(K.Porch,origin,out var lamp)){
                        look=lamp.at;from=look+lamp.face*6-Vector3.up*.3f;
                        var p=lamp.Map+new Vector2(lamp.face.x,-lamp.face.z)*3;
                        // A real person: the sensor asks who is near, not what traffic must brake for.
                        int slot=FolkSlot();
                        if(slot>=0){
                            var passer=FolkMake(slot,p,WorldData.Heading(lamp.Map-p));
                            passer.jogger=false;passer.state=FolkState.Standing;passer.act=Doing.Bus;passer.face=lamp.Map;passer.clock=60;
                        }
                    }
                    HoldCamera(from,look,shop?54:68);
                    for(int i=0;i<25;i++)yield return null;
                    var f=town.frontFrame22;
                    FrontCheck22(Mathf.Abs(Valley.Hour-hour)<.1f&&f.ticks>0&&f.sites>0&&(drive||f.instances>0),
                        $"{name}-{v} hour {Valley.Hour:F2}, {f.instances} visible parts, smoke {f.plumes}, steam {f.vents}, flags {f.flags}, windows {f.lights} (TV {f.tv}), sensors {f.porches}, shops {f.open}/{f.signs}, cafe {f.tables}, boards {f.boards}, bays {f.workshops}, cars {f.cars}, laundry {f.laundry}, leaves {f.rakes}, hoses {f.hoses}");
                    if(shop){
                        if(v==0){
                            tables=town.FrontShown22(K.Table,origin);
                            FrontCheck22(f.open>0&&f.open==f.signs&&f.vents>0,"daytime hours, signs and restaurant steam");
                            FrontCheck22(tables>0,"dry cafe tables "+tables+", boards "+town.FrontShown22(K.Board,origin));
                        }
                        if(v==2)FrontCheck22(f.signs>0&&f.open==0&&f.tables+f.boards+f.vents==0&&town.FrontShown22(K.Table,origin)==0,"shut overnight, furniture indoors");
                        if(v==3)FrontCheck22(Valley.Rain>.5f&&f.open>0&&f.tables==0&&town.FrontShown22(K.Table,origin)==0,"rain keeps tables in, shops still open");
                    }else if(drive){
                        if(v==0){parkedBefore=f.cars;FrontCheck22(parkedBefore>0,"driveway occupied before work");}
                        if(v==1)FrontCheck22(parkedBefore>0&&f.cars==parkedBefore,"no car vanished under observation");
                        if(v==2)FrontCheck22(parkedBefore>0&&f.cars==0,"drive empty after looking away at noon");
                    }else{
                        if(v==0)FrontCheck22(f.plumes>0,"chimneys in the morning");
                        if(v==1){
                            FrontCheck22(f.plumes==0&&f.workshops>0,"workshop in daylight and no daytime smoke");
                            int washing=town.FrontShown22(K.Laundry,origin),rakes=town.FrontShown22(K.Rake,origin),hoses=town.FrontShown22(K.Hose,origin);
                            FrontCheck22(washing+rakes+hoses>0&&town.FrontShown22(K.Flag,origin)>0,$"clotheslines {washing}, rakes {rakes}, hoses {hoses}, flags {town.FrontShown22(K.Flag,origin)}");
                        }
                        if(v==2){evening=f.lights;FrontCheck22(f.tv>0,"evening television");}
                        if(v==3){late=f.lights;FrontCheck22(late<evening,"windows go dark");}
                        if(v==4)FrontCheck22(f.lights>late,"windows come back before work");
                        if(porch){
                            FrontCheck22(f.porches>0&&town.FrontSensed22(look),"passer triggers the selected dark porch");
                        }
                    }
                    if(photos){yield return end;FrontPhoto22(name+"-"+v);}
                    if(v==0||!drive&&v==2){
                        double delta=0;float last=town.frontFrame22.motion;
                        for(int i=0;i<120;i++){
                            yield return null;
                            if(page!=0){Debug.Log("PROBE INFO front22 page "+page+" stopped the clock");page=0;}
                            var m=town.frontFrame22;
                            totalTicks+=m.ticks;allocated+=m.bytes;samples++;
                            peak=Mathf.Max(peak,m.instances);
                            delta+=Mathf.Abs(last-m.motion);last=m.motion;
                        }
                        if(!shop&&!drive)FrontCheck22(delta>.001,"motion in visible parts "+delta.ToString("F3"));
                    }
                }
            }
            ReleaseCamera();
            double mean=1000.0*totalTicks/Clock.Frequency/Math.Max(1,samples);
            double cold=1000.0*busyTicks/Clock.Frequency/Math.Max(1,busy);
            double attach=1000.0*town.frontAttachTicks22/Clock.Frequency;
            double combined=(1000.0*(totalTicks+busyTicks)/Clock.Frequency+attach)/Math.Max(1,samples+busy);
            FrontCheck22(samples>=600&&peak>0&&mean<.2&&combined<.2,$"main thread {mean:F4} ms steady, {samples} frames, peak {peak} instances, placement frames {busy} at {cold:F4} ms, {town.frontAttachCount22} shop blocks in {attach:F3} ms, combined {combined:F4} ms");
            FrontCheck22(town.FrontFits22,"all visible parts fit in the pools");
            FrontCheck22(samples>=600&&allocated==0,"steady managed bytes "+allocated);
            Debug.Log((frontFails22==0?"PROBE PASS ":"PROBE FAIL ")+"front22 complete, failures "+frontFails22);
            Application.Quit(frontFails22==0?0:3);
        }
    }
}
#endif
