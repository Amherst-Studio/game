#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.Profiling;
using Unity.Profiling.LowLevel;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Measuring for the graphics pass, uncapped, at a chosen size.
//   -amherstTest -detail -gfxBench      the shot list in AMHERST_SHOTS: one picture and one timing line per row
//     -gfxSize 2560x1440                size of the picture (default 2560x1440, offscreen; -shotHud draws to the window)
//     -gfxTry "a:gi=0|b:shadow=0;gi=0"  after each row, the same view again with these keys changed (Gfx15Key)
//     -gfxTryShots                      a picture of every variant too
//   -amherstTest -detail -gfxDrive 60   a guided ride through town for so many seconds: frame times and hitches
namespace Amherst
{
    public sealed partial class Homecoming
    {
        readonly List<float> gfx15Frame=new List<float>(16384),gfx15Cpu=new List<float>(16384),gfx15Gpu=new List<float>(16384),gfx15Thread=new List<float>(16384);
        void Gfx15Uncap(){QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;}
        void Gfx15Target(){
            var size=(Gfx15Word("-gfxSize")??"2560x1440").Split('x');
            if(Valley.Has("-shotHud")){Screen.SetResolution(int.Parse(size[0]),int.Parse(size[1]),FullScreenMode.FullScreenWindow);return;}
            if(auditTarget!=null)return;
            auditTarget=TestPicture(int.Parse(size[0]),int.Parse(size[1]));
            lens.targetTexture=auditTarget;
        }
        IEnumerator Gfx15Bench(){
            if(coop16ServerOn||Valley.Headless)yield break;
            var rows=ReadShots(Environment.GetEnvironmentVariable("AMHERST_SHOTS"));
            Directory.CreateDirectory(TestFolder);
            mute=true;Gfx15Uncap();Gfx15Target();
            Debug.Log($"AMHERST gfx bench {rows.Count} views, {lens.pixelWidth}x{lens.pixelHeight}, {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}");
            var tries=(Gfx15Word("-gfxTry")??"").Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries);
            yield return Settle(60);
            foreach(var row in rows){
                Gfx15Uncap();
                yield return TakeShot(row);
                Valley.RequestHour(row.hour,true);
                yield return Gfx15Measure(row.name,60,240);
                foreach(var one in tries){
                    int cut=one.IndexOf(':');
                    string label=one.Substring(0,cut);
                    var undo=new List<(string,float)>();
                    float ambient=RenderSettings.ambientIntensity;
                    foreach(var pair in one.Substring(cut+1).Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries)){
                        var kv=pair.Split('=');
                        undo.Add((kv[0],Gfx15Key(kv[0],float.Parse(kv[1],CultureInfo.InvariantCulture))));
                    }
                    Require(RenderSettings.ambientIntensity==ambient,"gfx changed sky intensity "+label);
                    Require(QualitySettings.GetQualityLevel()==gfx15.shadow&&GraphicsSettings.currentRenderPipeline==gfx15Asset,"gfx level "+label);
                    Require(gfx15Cache&&gfx15Cache.isActive==(gfx15.gi>0)&&gfx15Cache.isActive==bounceLight.enabled.value,"gfx GI "+label);
                    yield return Gfx15Measure(row.name,90,240,label);
                    if(Valley.Has("-gfxTryShots"))yield return Gfx15Picture(row.name+"-"+label);
                    for(int i=undo.Count-1;i>=0;i--)Gfx15Key(undo[i].Item1,undo[i].Item2);
                }
            }
            if(Valley.Has("-gfxMenu")){
                page=3;for(int i=0;i<30;i++)yield return null;yield return Gfx15Picture("menu_pause");
                page=Gfx15Page;for(int i=0;i<150;i++)yield return null;yield return Gfx15Picture("menu_graphics");
                page=0;
                // What the menu saves comes back the same (under a name of its own, the player's options are not touched).
                const string check="amherst.gfx15.check";
                var mine=gfx15.Copy();mine.preset=4;mine.gi=2;mine.fov=6;mine.sharp=.7f;mine.limit=120;mine.upscaler="unity.stp";
                PlayerPrefs.SetString(check,JsonUtility.ToJson(mine));
                string back=JsonUtility.ToJson(JsonUtility.FromJson<Gfx15Options>(PlayerPrefs.GetString(check)));
                Debug.Log("AMHERST gfx save check "+(back==JsonUtility.ToJson(mine)?"passed ":"FAILED ")+back);
                PlayerPrefs.DeleteKey(check);
            }
            ReleaseCamera();
            Debug.Log("AMHERST gfx bench passed");
        }
        IEnumerator Gfx15Picture(string name){
            yield return new WaitForEndOfFrame();
            var image=CaptureView();
            File.WriteAllBytes(Path.Combine(TestFolder,name+".png"),image.EncodeToPNG());
            Destroy(image);
        }
        // Both APIs expose the same timing. Reject the entire band that rounds to 0.01 ms in these logs.
        static bool CardTime33(double ms)=>ms>=.015&&!double.IsInfinity(ms);
        sealed class Measure33 : IDisposable {
            ProfilerRecorder card=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"GPU Frame Time");
            ProfilerRecorder draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            ProfilerRecorder passes=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls Count");
            ProfilerRecorder triangles=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
            struct Average {
                double sum;
                int count;
                public void Add(double value){if(value>0){sum+=value;count++;}}
                public string Text(string format)=>count==0?"n/a":(sum/count).ToString(format,CultureInfo.InvariantCulture);
            }
            Average gpu,draw,pass,tri;
            static long Read(ProfilerRecorder r)=>r.Valid&&r.Count>0?r.LastValue:0;
            public void Sample(){
                if(card.Valid&&card.UnitType==ProfilerMarkerDataUnit.TimeNanoseconds){
                    double ms=Read(card)*1e-6;
                    if(CardTime33(ms))gpu.Add(ms);
                }
                draw.Add(Read(draws));pass.Add(Read(passes));tri.Add(Read(triangles));
            }
            public string Results()=>$"card={gpu.Text("F2")} draws={draw.Text("F0")} passes={pass.Text("F0")} triangles={tri.Text("F0")}";
            public void Dispose(){card.Dispose();draws.Dispose();passes.Dispose();triangles.Dispose();}
        }
        string MeasureLine33(Measure33 counters,string place,string details){
            int n=gfx15Frame.Count;
            Require(n>0,"no frame samples for "+place);
            gfx15Frame.Sort();
            double sum=0;
            foreach(float ms in gfx15Frame)sum+=ms;
            float At(int percent)=>gfx15Frame[(n*percent-1)/100];
            string level=gfx15On?Gfx15Presets[gfx15.preset]:"n/a";
            string timing=gfx15Gpu.Count>0?Gfx15At(gfx15Gpu,.5f).ToString("F2",CultureInfo.InvariantCulture):"n/a";
            return FormattableString.Invariant($"MEASURE32 place={place} level={level} mean={sum/n:F2} p95={At(95):F2} p99={At(99):F2} worst={gfx15Frame[n-1]:F2} {counters.Results()} ftmMedian={timing} frames={n} size={lens.pixelWidth}x{lens.pixelHeight} {details}");
        }
        void Gfx15Clear(int capacity=0){
            gfx15Frame.Clear();gfx15Cpu.Clear();gfx15Gpu.Clear();gfx15Thread.Clear();
            if(capacity>gfx15Frame.Capacity)
                gfx15Frame.Capacity=gfx15Cpu.Capacity=gfx15Gpu.Capacity=gfx15Thread.Capacity=capacity;
        }
        void Gfx15Sample(Measure33 counters=null){
            if(counters!=null&&gfx15Frame.Count==gfx15Frame.Capacity)throw new InvalidOperationException("Frame sample buffer full");
            if(Time.unscaledDeltaTime<=0)return;
            counters?.Sample();
            gfx15Frame.Add(Time.unscaledDeltaTime*1000);
            FrameTimingManager.CaptureFrameTimings();
            if(FrameTimingManager.GetLatestTimings(1,gfx15Timing)==0)return;
            if(gfx15Timing[0].cpuMainThreadFrameTime>0)gfx15Cpu.Add((float)(gfx15Timing[0].cpuMainThreadFrameTime-gfx15Timing[0].cpuMainThreadPresentWaitTime));
            if(gfx15Timing[0].cpuRenderThreadFrameTime>0)gfx15Thread.Add((float)gfx15Timing[0].cpuRenderThreadFrameTime);
            if(CardTime33(gfx15Timing[0].gpuFrameTime))gfx15Gpu.Add((float)gfx15Timing[0].gpuFrameTime);
        }
        static float Gfx15At(List<float> values,float share){
            if(values.Count==0)return float.NaN;
            values.Sort();
            return values[Mathf.Clamp((int)(values.Count*share),0,values.Count-1)];
        }
        IEnumerator Gfx15Measure(string place,int warm,int count,string variant="base"){
            if(coop16ServerOn||Valley.Headless)yield break;
            using var counters=new Measure33();
            for(int i=0;i<warm;i++){yield return null;if(page!=0)page=0;}
            Gfx15Clear();Load13.Clear();Load13.On=true;
            for(int i=0;i<count;i++){yield return null;Gfx15Sample(counters);}
            Load13.On=false;
            Debug.Log(MeasureLine33(counters,place,"variant="+variant));
            string label=place+" "+variant;
            var parts=new List<string>();
            for(int k=Load13.Stream;k<Load13.Count;k++)if(Load13.Ms[k]/count>.04)parts.Add(FormattableString.Invariant($"{Load13.Names[k]} {Load13.Ms[k]/count:F2}"));
            if(Valley.Has("-gfxParts"))Debug.Log("AMHERST gfx parts "+label+": "+string.Join(", ",parts));
            Debug.Log(FormattableString.Invariant($"AMHERST gfx {label}: main {Gfx15At(gfx15Cpu,.5f):F2} render {Gfx15At(gfx15Thread,.5f):F2} | {(gfx15On?Gfx15Running():"old picture")}"));
        }
        readonly HashSet<EntityId> gfx15Seen=new HashSet<EntityId>(),gfx15Shapes=new HashSet<EntityId>();
        // -gfxArrivals: which objects bounced light has to take in, frame by frame.
        void Gfx15Arrivals(double at){
            var names=new Dictionary<string,Vector3Int>();int many=0;long shapes=0,triangles=0;bool first=gfx15Seen.Count==0;
            foreach(var r in FindObjectsByType<MeshRenderer>()){
                if(!r.enabled||!gfx15Seen.Add(r.GetEntityId())||!r.TryGetComponent<MeshFilter>(out var f)||f.sharedMesh==null)continue;
                long n=0;bool fresh=gfx15Shapes.Add(f.sharedMesh.GetEntityId());
                if(fresh)for(int k=0;k<f.sharedMesh.subMeshCount;k++)n+=f.sharedMesh.GetIndexCount(k)/3;
                many++;if(fresh)shapes++;triangles+=n;
                string name=r.name.Split(' ','_','(','-')[0];names.TryGetValue(name,out var had);names[name]=had+new Vector3Int(1,fresh?1:0,(int)n);
            }
            if(!first&&triangles<20000&&many<60)return;
            var top=new List<string>();foreach(var kv in names)top.Add(kv.Key+" "+kv.Value.x+"/"+kv.Value.y+"/"+kv.Value.z);
            top.Sort((p,q)=>int.Parse(q.Substring(q.LastIndexOf('/')+1)).CompareTo(int.Parse(p.Substring(p.LastIndexOf('/')+1))));
            if(top.Count>9)top.RemoveRange(9,top.Count-9);
            Debug.Log(FormattableString.Invariant($"AMHERST arrivals {at:F2}s objects {many} shapes {shapes} triangles {triangles}: ")+string.Join(", ",top));
        }
        // -blurProbe: full throttle down the longest straight road; at rising speeds the same view with and without motion blur.
        IEnumerator Gfx15BlurProbe(){
            if(coop16ServerOn||Valley.Headless)yield break;
            Directory.CreateDirectory(TestFolder);
            mute=true;Gfx15Target();FindStraight();
            Valley.RequestHour(15,true);Valley.RequestWeather(0,true);
            yield return OnRoad(0);
            yield return Settle(90);
            Debug.Log($"AMHERST blur probe standing: active {gfx15Blur.active}");
            testLine=probeLine;testVertex=0;testThrottle=true;testPace=60;
            float began=Time.time;
            foreach(int target in new[]{10,18,26,34,42}){
                while(speed<target&&Time.time-began<40)yield return null;
                if(speed<target)break;
                for(int kind=1;kind>=0;kind--){
                    gfx15.blur=kind;for(int i=0;i<12;i++)yield return null;
                    Debug.Log(FormattableString.Invariant($"AMHERST blur probe {speed*2.23694f:F0} mph, blur {kind}: active {gfx15Blur.active}, intensity {gfx15Blur.intensity.value:F3}, frame {Time.unscaledDeltaTime*1000:F1} ms"));
                    yield return Gfx15Picture($"speed{target}-{(kind==1?"blur":"plain")}");
                }
                gfx15.blur=1;
            }
            testThrottle=false;testPace=14.5f;castHeld.Clear();
        }
        IEnumerator Gfx15Drive(){
            if(coop16ServerOn||Valley.Headless)yield break;
            Directory.CreateDirectory(TestFolder);
            mute=true;Gfx15Uncap();Gfx15Target();
            float.TryParse(Gfx15Word("-gfxDrive"),NumberStyles.Float,CultureInfo.InvariantCulture,out float seconds);
            if(seconds<=0)seconds=60;
            float.TryParse(Gfx15Word("-gfxHour")??"16.5",NumberStyles.Float,CultureInfo.InvariantCulture,out float hour);
            Valley.RequestHour(hour,true);
            int.TryParse(Gfx15Word("-gfxWeather"),out int sky);Valley.RequestWeather(sky,true);
            // From the south end of downtown north towards the pond.
            // -gfxFrom x,z,stop: another start and goal.
            var line=(Gfx15Word("-gfxFrom")??"-385,1700,1").Split(',');int goal=int.Parse(line[2]);
            var start=data.Snap(new Vector2(float.Parse(line[0],CultureInfo.InvariantCulture),float.Parse(line[1],CultureInfo.InvariantCulture)));
            Place(start,WorldData.Heading(new Vector2(0,-1)));
            yield return Settle(90);
            page=0;if(!Valley.Has("-gfxStill")){Navigate(goal);GuidedRide();}
            Debug.Log($"AMHERST gfx drive {seconds:F0} s, {lens.pixelWidth}x{lens.pixelHeight}, riding {cruise}");
            using var counters=new Measure33();
            var bad=new List<(double at,float ms,Vector2 position,double clock,int collections)>(20);
            Gfx15Clear(Mathf.CeilToInt(seconds*1000));
            for(int i=0;i<120;i++)yield return null;
            double from=Time.realtimeSinceStartupAsDouble,gone=0;int over=0,over16=0,swept=GC.CollectionCount(0);float worst=0,metres=0;var was=player;
            int picture=0;
            float mutual=0,longest=0;int heldBy=0;Vector2 heldAt=default;
            while(gone<seconds){
                yield return null;Gfx15Sample(counters);
                int id=guideWait.first!=0?guideWait.first:guideWait.yieldTo!=0?guideWait.yieldTo:guideWait.blocker;
                var blocker=id!=0?ById22(id):null;
                mutual=blocker!=null&&(blocker.meeting.blocker==OwnUid16||guideWait.left>0)&&
                    blocker.speed<.2f&&(was-player).sqrMagnitude<.04f*ride19Dt*ride19Dt?mutual+ride19Dt:0;
                if(mutual>longest){longest=mutual;heldAt=player;heldBy=blocker.uid;}
                gone=Time.realtimeSinceStartupAsDouble-from;
                if(Valley.Has("-gfxArrivals"))Gfx15Arrivals(gone);
                float ms=Time.unscaledDeltaTime*1000;
                metres+=Vector2.Distance(was,player);was=player;
                if(ms>16.7f)over16++;
                if(ms>25){
                    over++;
                    if(bad.Count<20)bad.Add((gone,ms,player,Time.realtimeSinceStartupAsDouble,GC.CollectionCount(0)-swept));
                }
                worst=Mathf.Max(worst,ms);
                if(Valley.Has("-gfxDriveShots")&&gone>picture*10+5){picture++;yield return Gfx15Picture("ride"+picture);yield return null;}
                if(!cruise&&page==0&&!Valley.Has("-gfxStill")){Navigate(goal);GuidedRide();}
            }
            Debug.Log(MeasureLine33(counters,"drive",FormattableString.Invariant($"metres={metres:F1}")));
            float mean=0;foreach(float v in gfx15Frame)mean+=v;mean/=gfx15Frame.Count;
            Debug.Log($"AMHERST gfx drive longest mutual wait {longest:F2}s with car {heldBy} at {heldAt}");
            Debug.Log(FormattableString.Invariant($"AMHERST gfx drive result: {gfx15Frame.Count} frames, {metres:F0} m, {1000/mean:F1} fps, frame {Gfx15At(gfx15Frame,.5f):F2} worst {worst:F1} | main {Gfx15At(gfx15Cpu,.5f):F2} render {Gfx15At(gfx15Thread,.5f):F2} | over 16.7 ms {over16}, over 25 ms {over}"));
            foreach(var h in bad)Debug.Log(FormattableString.Invariant($"AMHERST gfx hitch {h.at:F1}s {h.ms:F0}ms at {h.position.x:F0},{h.position.y:F0} clock {h.clock:F2} collections {h.collections}"));
        }
    }
}
#endif
