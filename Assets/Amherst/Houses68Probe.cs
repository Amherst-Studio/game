#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Timer68=System.Diagnostics.Stopwatch;

namespace Amherst {
    sealed class HousesRun68 : MonoBehaviour {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot68(){
            if(!Valley.Has("-houses68Probe"))return;
            var go=new GameObject("House survey");DontDestroyOnLoad(go);go.AddComponent<HousesRun68>();
        }
        IEnumerator Start(){
            double limit=Time.realtimeSinceStartupAsDouble+120;
            while((!Homecoming.Game||!Homecoming.Game.Side15Alive||Valley.Frame<12)&&Time.realtimeSinceStartupAsDouble<limit)yield return null;
            var game=Homecoming.Game;
            if(!game||!game.Side15Alive||!Valley.Testing||Valley.Headless){
                Debug.LogError("PROBE FAIL houses68 needs graphics, -amherstTest -detail");Application.Quit(3);yield break;
            }
            var run=game.Survey68();
            while(true){
                try{if(!run.MoveNext())yield break;}
                catch(Exception e){Debug.LogError("PROBE FAIL houses68 "+e);game.ReleaseCamera();Application.Quit(3);yield break;}
                yield return run.Current;
            }
        }
    }
    public sealed partial class Neighborhood {
        internal bool Settled68(Vector2 at){
            if(Queued!=0)return false;
            foreach(var pair in fabricLive){
                var p=pair.Value.houses68;
                if(p!=null&&pair.Value.nearShown&&p.next68<p.parts68.Count&&FabricGap(pair.Key,new Vector3(at.x,0,-at.y))<90)return false;
            }
            return true;
        }
        internal bool Survey68(string name,Vector3 eye,bool roof,bool home,ref Vector3 from,ref Vector3 aim){
            int[] counts=new int[(int)Part68.Count],tris=new int[(int)Part68.Count];
            int loose=0,cross=0,total=0;long ticks=0;
            float best=roof?140*140:45*45;
            bool found=false;
            foreach(var live in fabricLive.Values){
                var p=live.houses68;
                if(!live.nearShown||p==null||p.next68<p.parts68.Count||live.bounds.SqrDistance(eye)>10000)continue;
                for(int i=0;i<counts.Length;i++){counts[i]+=p.counts68[i];tris[i]+=p.tris68[i];total+=p.counts68[i];}
                loose+=p.loose68;cross+=p.cross68;ticks+=p.ticks68;
                var point=roof?p.roof68:p.door68;
                if(point==default||!roof&&!home||(point-eye).sqrMagnitude>=best)continue;
                best=(point-eye).sqrMagnitude;found=true;aim=point;
                from=roof?point+new Vector3(5,7,6):point+p.face68*7+Vector3.up*.3f;
                if(home)from.y=Data.Height(new Vector2(from.x,-from.z))+1.76f;
            }
            double ms=1000.0/Timer68.Frequency;
            string line="";
            for(int i=0;i<counts.Length;i++)line+=$" {(Part68)i}={counts[i]}/{tris[i]}";
            Debug.Log($"houses68 {name} complete nearby pages pieces/triangles{line} floating={loose} crossings={cross} worker={ticks*ms:F3}ms uploadMean={uploadTicks68*ms/Math.Max(1,frames68):F4}ms uploadMax={worst68*ms:F3}ms meshBytes={bytes68} pendingBytes={pendingBytes68} peakMeshAndPending={peak68}");
            return (!roof||found)&&total>0&&loose==0&&cross==0&&peak68<40*1024*1024&&worst68*ms<=1&&uploadTicks68*ms<.15*Math.Max(1,frames68);
        }
    }
    public sealed partial class Homecoming {
        internal IEnumerator Survey68(){
            var stops=new (string name,float x,float y,float tx,float ty,bool night)[]{
                ("homes",-770,3092,-764,3113,true),("snell",-1283,2654,-1286,2667,false),
                ("east-homes",490,1390,481,1384,true),("west-homes",253,1459,266,1458,false),
                ("shops",-270,1109,-261,1119,true),("pleasant",-402,1500,-343,1529,false),
                ("main",-362,1593,-347,1547,false),("pond",-1067,113,-1035,176,true),
                ("campus-west",-1300,222,-1349,217,false),("campus-north",-1114,201,-1124,232,false),
                ("roof-east",-1035,176,-1035,177,false),("roof-west",-1315,268,-1315,269,false)
            };
            string dir=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrWhiteSpace(dir))dir=TestFolder;
            Directory.CreateDirectory(dir);
            int failures=0,shots=0;
            var end=new WaitForEndOfFrame();
            mute=true;
            for(int i=0;i<stops.Length;i++){
                var s=stops[i];var at=new Vector2(s.x,s.y);
                var from=data.World(at,1.75f);var aim=data.World(new Vector2(s.tx,s.ty),i<4?2.5f:5);
                Teleport(at,0);page=0;
                Valley.RequestWeather(0,true);Valley.RequestHour(12,true);
                HoldCamera(from,aim,61);
                double until=Time.realtimeSinceStartupAsDouble+45;
                int quiet=0;
                while(quiet<30&&Time.realtimeSinceStartupAsDouble<until){
                    yield return null;page=0;
                    quiet=town.Settled68(at)?quiet+1:0;
                }
                var eye=from;
                if(!town.Survey68(s.name,eye,i>=10,i<4,ref from,ref aim)||quiet<30){
                    Debug.LogError("PROBE FAIL houses68 "+s.name);failures++;
                }
                HoldCamera(from,aim,61);
                for(int j=0;j<(s.night?2:1);j++){
                    int hour=j==0?12:21;
                    Valley.RequestHour(hour,true);
                    for(int frame=0;frame<35;frame++)yield return null;
                    yield return end;
                    var image=CaptureView();
                    try{
                        string file=Path.Combine(dir,$"houses68-{s.name}-{hour}.png");
                        File.WriteAllBytes(file,image.EncodeToPNG());shots++;
                    }finally{if(image)Destroy(image);}
                }
            }
            ReleaseCamera();
            bool ok=failures==0&&shots==16;
            Debug.Log((ok?"PROBE PASS ":"PROBE FAIL ")+$"houses68 {shots} shots, {failures} failures");
            Application.Quit(ok?0:3);
        }
    }
}
#endif
