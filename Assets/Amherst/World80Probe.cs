#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool passed80;
        long ticks80;
        int frames80;
        IEnumerator Probe80(){
            double stop=Time.realtimeSinceStartupAsDouble+425;
            int failures=0,missing=0,repeated=0,checkedSeams=0,pictures=0,angles=0;
            void Check80(bool ok,string message){
                if(!ok)failures++;
                Debug.Log("PROBE "+(ok?"PASS ":"FAIL ")+"world80 "+message);
            }
            while((!ready||!Voice76.Ready76)&&Time.realtimeSinceStartupAsDouble<stop)yield return null;
            Check80(ready&&Voice76.Ready76&&!Valley.Headless,"ready="+ready+" failed="+Voice76.Failed76);
            if(failures>0)yield break;
            mute=false;page=0;Navigate(-1);missions13?.Still(1e6f);
            string root=Path.Combine(Application.streamingAssetsPath,"Sound","voices","world");
            var bank=JsonUtility.FromJson<Voice76.Pack76>(File.ReadAllText(Path.Combine(root,"pack.json")));
            long resident=0,peak=0;
            float worst=0;
            var head=new float[2205];var tail=new float[2205];
            foreach(var entry in bank.lines){
                string path=Path.Combine(root,entry.file);
                if(!File.Exists(path)){missing++;continue;}
                if(!entry.loop80){
                    var loaded=entry.voice>=500?Voice76.Loop80(entry.group,entry.voice-500):Voice76.Find76(entry.text,entry.voice);
                    if(loaded==null||!loaded.clip)missing++;
                    else resident+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(loaded.clip);
                    continue;
                }
                // The runtime now retains each compressed loop even when its layer is idle.
                var loop=Voice76.Loop80(entry.group,entry.voice-500);
                if(loop==null||!loop.clip||loop.file!=entry.file)missing++;
                else resident+=System.Math.Max(new FileInfo(path).Length,UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(loop.clip));
                using var get=UnityWebRequestMultimedia.GetAudioClip(new System.Uri(path).AbsoluteUri,AudioType.OGGVORBIS);
                yield return get.SendWebRequest();
                if(get.result!=UnityWebRequest.Result.Success){missing++;continue;}
                var clip=DownloadHandlerAudioClip.GetContent(get);
                if(!clip||clip.channels!=1||clip.frequency!=44100||clip.samples<4410||
                   !clip.GetData(head,0)||!clip.GetData(tail,clip.samples-tail.Length))missing++;
                else{
                    double start=0,end=0;
                    for(int i=0;i<head.Length;i++){start+=head[i]*head[i];end+=tail[i]*tail[i];}
                    float jump=Mathf.Abs(10*Mathf.Log10((float)((start+1e-12)/(end+1e-12))));
                    if(jump>=1)Debug.Log("PROBE FAIL world80 seam "+entry.file+" dB="+jump);
                    worst=Mathf.Max(worst,jump);checkedSeams++;
                }
                if(clip)Destroy(clip);
                if(Time.realtimeSinceStartupAsDouble>=stop){Check80(false,"timeout clips="+checkedSeams);yield break;}
            }
            Check80(missing==0&&Voice76.Failed76==0,"files="+bank.lines.Length+" missing="+missing+" failed="+Voice76.Failed76);
            Check80(checkedSeams>0&&worst<1,$"loops={checkedSeams} maximum seam={worst:F3} dB");
            FindStraight();SelectVehicle(true);hood=cockpit=true;
            Valley.RequestHour(14,true);Valley.RequestWeather(2,true);
            yield return OnRoad(0);
            hood=cockpit=true;
            Vector2 woods=data.stops[12].position;
            var places=new (string name,Vector2 at,float hour)[]{
                ("roof",player,14),("main",new(-399,1590),13),("dusk",new(-399,1590),19),
                ("lamps",new(-399,1590),23),("campus",new(-1067,113),11),("bridge",new(-946,172),13),
                ("porch",new(643,-1068),8),("farm",new(-2326,-2110),15),("woods",woods,9),
                ("owls",woods,23),("pond",data.stops[1].position,17),("dealer",DealerLot78.Center78,12),
                ("garage",Shops15Places.Tuning,10),("road",new(426,-1390),4)};
            var sources=Object.FindFirstObjectByType<Voice76>().GetComponentsInChildren<AudioSource>();
            var samples=new float[1024];
            foreach(var point in places){
                if(Time.realtimeSinceStartupAsDouble>=stop)break;
                bool roof=point.name=="roof";
                Valley.RequestHour(point.hour,true);Valley.RequestWeather(roof||point.name=="bridge"?2:0,true);
                if(!roof){
                    cockpit=false;
                    yield return OnFootAt(point.name=="woods"||point.name=="owls"?DeepWoods(woods):point.at,Vector2.down);
                }
                if(point.name=="dealer")Store30TestStand(Desk78+Vector2.down,Mathf.PI);
                yield return Run(roof?6:2);     // the game's sound fades in with the first picture
                if(point.name=="lamps"&&nightRig!=null){
                    Vector3 eye=Valley.CamPos,closest=default;float distance=float.MaxValue;
                    foreach(var pair in nightRig.lamps)foreach(var lamp in pair.Value){
                        float d=(lamp.lens-eye).sqrMagnitude;
                        if(d<distance){closest=lamp.lens;distance=d;}
                    }
                    if(distance<float.MaxValue){
                        var view=closest+Vector3.down*3+Vector3.back*5;
                        HoldCamera(view,closest,60);
                    }
                    yield return Run(1.4f);
                }
                if(point.name=="dealer"){
                    Check80(DealerLot78.Inside78(player)&&room80,"showroom player="+player);
                    var seller=new Vector3(Desk78.x,town.Floor78+1.66f,-2741.65f);
                    HoldCamera(seller+new Vector3(.55f,.1f,3.2f),seller,53);
                    yield return Run(.3f);
                    var look=lens.WorldToViewportPoint(seller);
                    Check80(look.z>0&&look.x>0&&look.x<1&&look.y>0&&look.y<1,"seller screen="+look);
                }
                // Start each source's output history before measuring a full second later.
                foreach(var layer in layers80)if(layer.source80.isPlaying)layer.source80.GetOutputData(samples,0);
                ticks80=0;frames80=0;
                yield return Run(1);
                int active=0;bool cabin=false;
                foreach(var one in sources)if(one.isPlaying&&one.clip){
                    Debug.Log($"world80 {point.name} one-shot {one.clip.name} distance={Vector3.Distance(one.transform.position,Valley.CamPos):F2} gain={one.volume:F3}");
                }
                long bytes=resident;
                foreach(var layer in layers80){
                    var src=layer.source80;
                    if(!src.clip||!src.isPlaying||src.volume<=0||src.timeSamples==0)continue;
                    src.GetOutputData(samples,0);
                    float level=0;
                    foreach(float sample in samples)level=Mathf.Max(level,Mathf.Abs(sample));
                    if(level>1e-7f)active++;
                    // Active layers reference the resident bank.
                    Debug.Log($"world80 {point.name} {layer.line80.file} distance={Vector3.Distance(src.transform.position,Valley.CamPos):F2} gain={src.volume:F3} peak={level:F6}");
                    if(layer.line80.group=="fx.raincab"&&level>1e-7f)cabin=true;
                    if(layer.line80.group!="fx.lampbuzz"||point.name!="lamps")continue;
                    Vector3 light=default;float best=24*24;
                    foreach(var pair in nightRig.lamps)foreach(var l in pair.Value){
                        float gap=(lens.transform.position-l.lens).sqrMagnitude;
                        if(gap<best){light=l.lens;best=gap;}
                    }
                    var screen=lens.WorldToViewportPoint(light);
                    float angle=Vector3.Angle(lens.ViewportPointToRay(screen).direction,src.transform.position-lens.transform.position);
                    Check80(level>0&&angle<10&&screen.z>0&&screen.x>0&&screen.x<1&&screen.y>0&&screen.y<1,
                        $"lamp angle={angle:F2} screen={screen}");angles++;
                }
                peak=System.Math.Max(peak,bytes);
                double ms=1000.0*ticks80/System.Diagnostics.Stopwatch.Frequency/Mathf.Max(1,frames80);
                Check80(active>=2&&active<=10&&frames80>0&&ms<.25&&Mathf.Abs(Valley.Hour-point.hour)<.4f,
                    $"{point.name} hour={Valley.Hour:F2} layers={active} frames={frames80} mean={ms:F4}ms bytes={bytes}");
                if(roof)Check80(cabin&&Valley.FirstPerson&&ClosedCar76&&Valley.Rain>.05f&&!AudioListener.pause&&AudioListener.volume>0,
                    $"inside={ClosedCar76} rain={Valley.Rain:F2} roof={cabin} listener={AudioListener.volume:F3} paused={AudioListener.pause}");
                yield return Shot("world80-"+point.name);pictures++;
                if(point.name=="lamps"||point.name=="dealer")ReleaseCamera();
            }
            int pairs=0;
            foreach(var entry in bank.lines)if(!entry.loop80&&entry.voice==500){
                if(Time.realtimeSinceStartupAsDouble>=stop){Check80(false,"timeout pairs="+pairs);yield break;}
                string key=entry.group.Substring(3);
                if(!cues76.TryGetValue(key,out var cue)){repeated++;continue;}
                var first=Voice76.Pick76(entry.group,500+cue.next);
                if(!Effect76(key,Valley.CamPos,.12f,false)){repeated++;continue;}
                yield return null;
                if(!Playing76(sources,first.clip))repeated++;
                var second=Voice76.Pick76(entry.group,500+cue.next);
                if(first==second||first?.clip==second?.clip||!Effect76(key,Valley.CamPos,.12f,false))repeated++;
                yield return null;
                if(second==null||!Playing76(sources,second.clip))repeated++;
                pairs++;yield return Run(.48f);
            }
            Check80(angles>0&&pictures==14,"pictures="+pictures+" directions="+angles);
            Check80(repeated==0&&pairs>0,"pairs="+pairs+" repeated or silent="+repeated);
            Check80(peak>0&&peak<=40*1024*1024,"peak clip bytes="+peak);
            passed80=failures==0;
        }
    }
}
#endif
