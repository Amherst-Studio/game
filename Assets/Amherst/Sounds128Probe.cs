#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool sounds128Passed;
        int sounds128Failures,sounds128Count,sounds128Peak;
        AudioSource[] sounds128Mouths;
        readonly float[] sounds128Samples=new float[512];

        IEnumerator Sounds128Measure(string site,string name,bool asked,Voice76.Line76 line,AudioSource src){
            bool loaded=line!=null&&line.clip&&line.clip.loadState==AudioDataLoadState.Loaded;
            float distance=src?Vector3.Distance(src.transform.position,Valley.CamPos):-1;
            bool playing=false;
            float rms=0;
            double end=Time.realtimeSinceStartupAsDouble+.65;
            while(loaded&&src&&src.clip==line.clip&&Time.realtimeSinceStartupAsDouble<end){
                int active=0;
                foreach(var s in sounds128Mouths)if(s.isPlaying)active++;
                foreach(var layer in layers80)if(layer.source80.isPlaying)active++;
                sounds128Peak=Mathf.Max(sounds128Peak,active);
                src.GetOutputData(sounds128Samples,0);
                float energy=0;
                foreach(float v in sounds128Samples)energy+=v*v;
                rms=Mathf.Max(rms,Mathf.Sqrt(energy/sounds128Samples.Length));
                playing|=src.isPlaying&&src.timeSamples>0&&src.volume>0;
                if(playing&&rms>1e-6f)break;
                yield return null;
            }
            bool ok=asked&&loaded&&playing&&distance>=0&&rms>1e-6f;
            if(!ok)sounds128Failures++;
            sounds128Count++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} sounds128 site={site} sound={name} asked={asked} loaded={loaded} playing={playing} distance={distance:F2}m loudness={20*Mathf.Log10(Mathf.Max(1e-8f,rms)):F2}dBFS");
        }

        IEnumerator Sounds128Visit(string site,Vector2 where,float hour,string expect=null){
            Valley.RequestHour(hour,true);
            yield return OnFootAt(where,Vector2.down);
            yield return Run(1.3f);
            yield return Sounds128Listen(site,expect);
        }

        IEnumerator Sounds128Listen(string site,string expect){
            bool heard=false,found=expect==null;
            foreach(var l in layers80){
                if(l.line80==null||l.target80<=0)continue;
                heard=true;
                if(l.line80.group==expect)found=true;
                yield return Sounds128Measure(site,l.line80.file,true,l.line80,l.source80);
            }
            if(!found||!heard){
                sounds128Failures++;
                Debug.Log($"PROBE FAIL sounds128 site={site} expected={expect} active={heard}");
            }
        }

        IEnumerator Sounds128Probe(){
            double deadline=Time.realtimeSinceStartupAsDouble+420;
            while((!ready||!Voice76.Ready76)&&Time.realtimeSinceStartupAsDouble<deadline)yield return null;
            if(!ready||!Voice76.Ready76||Valley.Headless||coop16ServerOn){
                Debug.Log("PROBE FAIL sounds128 unable to listen");yield break;
            }
            mute=false;page=0;Navigate(-1);missions13?.Still(1e6f);
            Valley.RequestWeather(0,true);
            sounds128Mouths=UnityEngine.Object.FindFirstObjectByType<Voice76>().GetComponentsInChildren<AudioSource>();
            ticks80=0;frames80=0;
            foreach(var p in sounds128Main)yield return Sounds128Visit("morning",p,8,"fx.s128_commute");
            yield return Sounds128Visit("evening",sounds128Main[0],19);
            yield return Sounds128Visit("midnight",sounds128Main[0],0);
            foreach(var p in sounds128Campus)yield return Sounds128Visit("class",p,10.02f,"fx.s128_change");
            foreach(var p in sounds128Trail)yield return Sounds128Visit("trail",p,11,"fx.s128_trail");
            foreach(var lot in ParkingStops)yield return Sounds128Visit(lot.name,lot.at,12,"fx.s128_lot");
            var rooms=Rooms19Host.Live;
            if(!rooms)sounds128Failures++;
            else for(int i=0;i<rooms.Count;i++){
                var r=rooms.Room(i);
                yield return Sounds128Visit(r.name,rooms.Doors(i)[0],13,Food80(r)&&r.Open(13)?"fx.s128_threshold":null);
                if(!r.Open(13)||r.name is not ("library" or "store" or "diner"))continue;
                rooms.Enter(i,0);
                double until=Time.realtimeSinceStartupAsDouble+12;
                while((rooms.Fading||rooms.InsideIndex!=i)&&Time.realtimeSinceStartupAsDouble<until)yield return null;
                if(rooms.InsideIndex!=i){
                    sounds128Failures++;
                    Debug.Log("PROBE FAIL sounds128 could not enter "+r.name);
                    continue;
                }
                yield return Run(1.2f);
                yield return Sounds128Listen(r.name+" inside",r.name switch{
                    "library"=>"fx.library","diner"=>"fx.diner",_=>"fx.shopfloor"});
                yield return rooms.CoopLeave();
            }
            foreach(var row in dealers124)yield return Sounds128Visit("dealer",row.Desk,12);
            for(int i=0;i<Shops15Places.FoodPlaces;i++){
                if(!Rooms19Host.LeadsIn(i))
                    yield return Sounds128Visit("counter",Shops15Places.All[i].door,13,"fx.s128_threshold");
            }
            yield return Sounds128Visit("farm",new Vector2(-2326,-2110),14);
            var woods=DeepWoods(data.stops[12].position);
            yield return Sounds128Visit("woods",woods,10);
            yield return Sounds128Visit("woods",woods,23);
            yield return Sounds128Visit("pond",data.stops[1].position,18);
            if(townAudio?.Director23!=null)foreach(var point in townAudio.Director23.map.Points)
                if(point.Event=="hour")yield return Sounds128Visit(point.Id,new Vector2(point.X,point.Y),11.99f);
            double ms=1000.0*ticks80/System.Diagnostics.Stopwatch.Frequency/Math.Max(1,frames80);
            if(ms>.15||frames80==0)sounds128Failures++;

            // Audition every take, including rare choices, without changing a quest or a car.
            yield return Sounds128Visit("props",sounds128Main[0],13);
            var folder=Path.Combine(Application.streamingAssetsPath,"Sound","voices","sound128");
            var bank=JsonUtility.FromJson<Voice76.Pack76>(File.ReadAllText(Path.Combine(folder,"pack.json")));
            int tested=0;
            poll80=999;
            foreach(var item in bank.lines){
                int take=item.voice-1280;
                double until=Time.realtimeSinceStartupAsDouble+3;
                while(!Voice76.Sounds128Ready(item.group)&&Time.realtimeSinceStartupAsDouble<until)yield return null;
                var line=Voice76.Loop80(item.group,take);
                if(line==null||line.file!=item.file||!line.clip||line.clip.channels!=1||line.clip.frequency!=44100){
                    yield return Sounds128Measure("catalog",item.file,false,line,null);continue;
                }
                AudioSource src=null;
                bool asked;
                if(item.loop80){
                    foreach(var layer in layers80)layer.Release80();
                    n80=0;
                    if(take==0)takes80[item.group]=0;
                    Sounds128Bed(item.group,player,1,.2f,45);
                    asked=n80==1;Match80();
                    foreach(var layer in layers80)if(layer.line80==line)src=layer.source80;
                }else{
                    if(take==0)nextTake82[item.group]=0;
                    asked=Sounds128One(item.group,player,1,.25f);
                    if(asked)src=lastSlot82?.source82;
                }
                yield return Sounds128Measure("catalog",item.file,asked,line,src);
                if(src&&src.clip==line.clip)src.Stop();
                tested++;
            }
            poll80=0;
            sounds128Passed=sounds128Failures==0&&tested==bank.lines.Length&&tested==81&&sounds128Peak<=32;
            Debug.Log($"PROBE {(sounds128Passed?"PASS":"FAIL")} sounds128 catalog={tested}/{bank.lines.Length} checks={sounds128Count} failures={sounds128Failures} pooledPeak={sounds128Peak} worldMeanMs={ms:F4}");
        }
    }
}
#endif
