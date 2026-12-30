#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Clock76=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool soundsPassed76;
        static AudioSource Playing76(AudioSource[] sources,AudioClip clip){
            foreach(var s in sources)if(s.clip==clip&&s.isPlaying&&s.volume>0)return s;
            return null;
        }
        IEnumerator SoundsProbe76(){
            double deadline=Time.realtimeSinceStartupAsDouble+420;
            while((!ready||!Voice76.Ready76)&&Time.realtimeSinceStartupAsDouble<deadline)yield return null;
            if(!ready||!Voice76.Ready76||Valley.Headless){Debug.Log("PROBE FAIL sounds76 ready=0");yield break;}
            mute=false;page=0;Navigate(-1);missions13?.Still(1e6f);
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            yield return null;
            var sources=UnityEngine.Object.FindFirstObjectByType<Voice76>().GetComponentsInChildren<AudioSource>();
            string folder=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrEmpty(folder))folder=TestFolder;
            Directory.CreateDirectory(folder);
            int bad=0,contacts=0,pictures=0,voices=0,plays=0,repeats=0,peak=0;
            long memory=0,ticks=0;
            double worst=0;
            var start=data.World(player,0)+Vector3.up*.1f;
            var owner=new GameObject("Contact test");
            var rig=new CastRig(0,owner.transform);
            rig.body.gameObject.SetActive(true);
            var guest=new Coop16Guest{rig=rig,speed=1.6f,flags=F16Walking};
            var end=new WaitForEndOfFrame();
            // Track the shoe the viewer sees as the pose crosses the screen.
            HoldCamera(start+new Vector3(3,1,1.5f),start+new Vector3(0,.85f,1.5f),48);
            yield return null;
            for(int n=0;n<120;n++){
                guest.at=start+Vector3.forward*(n*1.6f/60);
                guest.map=new Vector2(guest.at.x,-guest.at.z);guest.stride=Mathf.Repeat(n*1.6f/90,1);
                rig.body.SetPositionAndRotation(guest.at,Quaternion.identity);
                CoopSteps48(guest,rig,1f/60);
                int down=rig.steps48.gait.contact&~guest.footMask76;
                int before=Voice76.Spoken76;
                double contact=AudioSettings.dspTime;
                PeerSteps76(guest,rig,1f/60);
                if(n>0&&down!=0){
                    contacts++;
                    var ankle=((down&1)!=0?rig.left:rig.right).ankle.position;
                    var screen=Valley.Cam.WorldToViewportPoint(ankle);
                    AudioSource heard=null;
                    foreach(var s in sources)if(s.isPlaying&&(s.transform.position-ankle).sqrMagnitude<.001f)heard=s;
                    if(Voice76.Spoken76<=before||!heard||screen.z<=0||screen.x<=0||screen.x>=1||screen.y<=0||screen.y>=1)bad++;
                    yield return end;
                    if(heard){
                        double lag=1000*(AudioSettings.dspTime-contact-(double)heard.timeSamples/heard.clip.frequency)+20;
                        worst=Math.Max(worst,lag);
                        if(lag>50)bad++;
                    }
                    if(pictures<2){
                        var shot=ScreenCapture.CaptureScreenshotAsTexture();
                        File.WriteAllBytes(Path.Combine(folder,"sounds76-contact-"+(++pictures)+".png"),shot.EncodeToPNG());
                        Destroy(shot);
                    }
                }else yield return null;
            }
            Destroy(owner);ReleaseCamera();
            string[] actions={"light","hard","shot","stabbed","runover","falling","burning","drowning","dying","punch","kick","jump","climb","landing","breath","cough"};
            string[] moods={"hurt","hurt","hurt","hurt","hurt","afraid","hurt","afraid","hurt","angry","angry","breathless","breathless","hurt","breathless","hurt"};
            AudioClip previous=null;
            for(int i=0;i<8;i++)for(int j=0;j<actions.Length;j++)for(int take=0;take<2;take++){
                if(Time.realtimeSinceStartupAsDouble>deadline){Debug.Log("PROBE FAIL sounds76 timeout=420");yield break;}
                string expected="body."+actions[j]+"."+moods[j];
                var line=NextBody76(expected,400+i);
                if(line==null||!line.clip||line.female!=(i>=4)||line.voice!=400+i){bad++;continue;}
                if(take==1&&previous==line.clip)repeats++;
                previous=line.clip;
                memory+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(line.clip);
                if(!Body76(9999,i,i>=4,actions[j],Valley.CamPos)||Voice76.Last76!=line.group||
                    (line.group!=expected&&line.group!=expected.Insert(5,"alt."))||!Playing76(sources,line.clip))bad++;
                else voices++;
                yield return new WaitForSecondsRealtime(.13f);
                Voice76.Hush76(9999);
            }
            int due=0;
            foreach(var pair in cues76){
                var cue=pair.Value;
                if(Voice76.Loop80(cue.group,0)?.world80==true)continue;
                due+=cue.count;
                AudioClip last=null;
                for(int i=0;i<cue.count;i++){
                    if(Time.realtimeSinceStartupAsDouble>deadline){Debug.Log("PROBE FAIL sounds76 timeout=420");yield break;}
                    var line=Voice76.Pick76(cue.group,500+cue.next);
                    if(line==null||!line.clip||line.clip.channels!=1||line.clip.frequency!=44100){bad++;Debug.Log($"PROBE INFO sounds76 no clip for {pair.Key}");continue;}
                    memory+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(line.clip);
                    if(last==line.clip)repeats++;
                    last=line.clip;
                    bool ui=cue.group.StartsWith("ui.",StringComparison.Ordinal);
                    long t=Clock76.GetTimestamp();
                    bool ok=Effect76(pair.Key,Valley.CamPos,1,ui);
                    ticks+=Clock76.GetTimestamp()-t;
                    if(!ok||(ui?!voice14||!voice14.Interface76.isPlaying:!Playing76(sources,line.clip))){bad++;Debug.Log($"PROBE INFO sounds76 {pair.Key} {i}: started={ok}, not heard as {line.clip.name}");}
                    plays++;
                    int active=0;
                    foreach(var s in sources)if(s.isPlaying)active++;
                    if(voice14&&voice14.Interface76&&voice14.Interface76.isPlaying)active++;
                    peak=Math.Max(peak,active);
                    yield return new WaitForSecondsRealtime(.19f);
                }
            }
            double cost=ticks*1000.0/Clock76.Frequency/Math.Max(1,plays);
            soundsPassed76=bad==0&&contacts>=2&&pictures==2&&voices==256&&plays==due&&Voice76.Failed76==0&&repeats==0&&peak<=24&&cost<.2;
            Debug.Log($"PROBE {(soundsPassed76?"PASS":"FAIL")} sounds76 bad={bad} contacts={contacts} maxContactMs={worst:F2} genderMood={voices}/256 effects={plays} missing={Voice76.Failed76} repeats={repeats} peak={peak} dispatchMs={cost:F4} clipBytes={memory}");
        }
    }
}
#endif
