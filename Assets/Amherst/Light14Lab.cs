using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// The bench of Light14: at every view of a shot list it draws each named set of numbers in turn, times it and
// saves a picture.   -amherstTest -shotTour -light14Lab FILE   where each line of FILE is "name key=v,key=v";
// a set called "off" is the old picture. -light14Pair also saves a second picture a tenth of a second later.
// -light14Ride FILE.csv drives on from each view for 25 s and logs what the eye does.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        void Light14Case(string name,string values){
            L14.Clear();L14.Read(ScatterWord("-light14Tune"));L14.Read(values);
            Light14Show(!name.StartsWith("off"));
            cloudInked=-1;farSunAt=Vector3.zero;contactAt=new Vector3(1e9f,0,0);contactBuilds=-1;skyDirty=true;
            eyeHold=1;cloudHold=.6f;
        }
        IEnumerator Light14Lab(){
            var rows=ReadShots(Environment.GetEnvironmentVariable("AMHERST_SHOTS"));
            Directory.CreateDirectory(TestFolder);
            if(auditTarget==null){auditTarget=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);lens.targetTexture=auditTarget;}
            mute=true;
            yield return Settle(20);
            var names=new List<string>();var values=new List<string>();
            foreach(string raw in File.ReadAllLines(ScatterWord("-light14Lab"))){
                string line=raw.Trim();
                if(line.Length==0||line[0]=='#')continue;
                int cut=line.IndexOf(' ');
                names.Add(cut<0?line:line.Substring(0,cut));values.Add(cut<0?"":line.Substring(cut+1));
            }
            bool pair=Valley.Has("-light14Pair");
            var total=new double[names.Count];int views=0;
            foreach(var row in rows){
                Light14Case(names[0],values[0]);
                yield return TakeShot(row);
                var sum=new double[names.Count];var n=new int[names.Count];
                for(int pass=0;pass<2;pass++)for(int k=0;k<names.Count;k++){
                    int i=pass==1?k:names.Count-1-k;
                    Light14Case(names[i],values[i]);
                    for(int f=0;f<30;f++)yield return null;
                    for(int f=0;f<40;f++){
                        yield return null;
                        FrameTimingManager.CaptureFrameTimings();
                        if(FrameTimingManager.GetLatestTimings(1,shotTiming)>0&&shotTiming[0].gpuFrameTime>0){sum[i]+=shotTiming[0].gpuFrameTime;n[i]++;}
                    }
                    if(pass==0)continue;
                    yield return Light14Save(row.name+"_"+names[i]);
                    if(pair){
                        float from=Time.unscaledTime;
                        while(Time.unscaledTime-from<.1f)yield return null;
                        yield return Light14Save(row.name+"_"+names[i]+"_b");
                    }
                }
                views++;
                double zero=sum[0]/Math.Max(1,n[0]);
                for(int i=0;i<names.Count;i++){
                    double gpu=sum[i]/Math.Max(1,n[i]);total[i]+=gpu-zero;
                    Debug.Log(FormattableString.Invariant($"AMHERST light14 lab {row.name} {names[i]} gpu {gpu:F2} delta {gpu-zero:F2} frames {n[i]} stop {light14Stop:F2} eye {eyeStop:F2}"));
                }
            }
            for(int i=0;i<names.Count;i++)Debug.Log(FormattableString.Invariant($"AMHERST light14 lab mean {names[i]} delta {total[i]/Math.Max(1,views):F2} ms over {views} views"));
            ReleaseCamera();
            Debug.Log("AMHERST light14 lab passed");
        }
        IEnumerator Light14Save(string name){
            yield return new WaitForEndOfFrame();
            var image=CaptureView();
            File.WriteAllBytes(Path.Combine(TestFolder,name+".png"),image.EncodeToPNG());
            Destroy(image);
        }
        // Does the exposure pump under a row of trees? Rides the guided car and counts how often the eye turns round.
        IEnumerator Light14Ride(){
            var rows=ReadShots(Environment.GetEnvironmentVariable("AMHERST_SHOTS"));
            if(auditTarget==null){auditTarget=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);lens.targetTexture=auditTarget;}
            mute=true;
            yield return Settle(20);
            foreach(var row in rows){
                yield return TakeShot(row);
                ParkPhysics();guide.Reset();cruise=true;speed=10;
                float began=Valley.Time,last=eyeStop,low=eyeStop,high=eyeStop,fastest=0,turn=eyeStop,next=0;int turns=0,way=0;var start=player;
                var trace=new System.Text.StringBuilder();
                while(Valley.Time-began<25){
                    yield return null;
                    float rate=Mathf.Abs(eyeStop-last)/Mathf.Max(.001f,Valley.RealDt);last=eyeStop;
                    fastest=Mathf.Max(fastest,rate);low=Mathf.Min(low,eyeStop);high=Mathf.Max(high,eyeStop);
                    // A turn counts once the eye has come back by a tenth of a stop.
                    if(way>=0&&eyeStop<turn-.1f){way=-1;turns++;turn=eyeStop;}else if(way<=0&&eyeStop>turn+.1f){way=1;turns++;turn=eyeStop;}
                    if(way>0)turn=Mathf.Max(turn,eyeStop);else if(way<0)turn=Mathf.Min(turn,eyeStop);
                    if(Valley.Time-began>=next){next+=1;trace.Append(FormattableString.Invariant($" {eyeStop:F2}/{eyeGoal:F2}"));}
                }
                Debug.Log(FormattableString.Invariant($"AMHERST light14 ride {row.name} moved {(player-start).magnitude:F0} m eye {low:F2} to {high:F2} fastest {fastest:F2} stops/s turns {turns} trace{trace}"));
            }
            ReleaseCamera();
            Debug.Log("AMHERST light14 ride passed");
        }
    }
}
