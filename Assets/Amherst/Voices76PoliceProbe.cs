#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Amherst.Net16;
using UnityEngine;
using UnityEngine.UIElements;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Radio15
    {
        internal float radio125Target;
        internal static Radio15 Radio125Live=>radio15Live;
        internal bool Radio125Ready=>radio15Ready&&radio15DialCount>=2&&radio15Speaker&&radio15CrossSrc;
        internal (bool on,int station,float save) Radio125Dial{
            get=>(radio15On,radio15Station,radio15SaveWait);
            set=>(radio15On,radio15Station,radio15SaveWait)=value;
        }
        // Keep the probe's temporary choice out of the player's save.
        internal void Radio125Tune(int dial)=>Radio125Dial=(dial>=0,radio15Dial[Math.Max(0,dial)],float.PositiveInfinity);
        internal Radio15Talk.Radio15Station Radio125Station=>radio15Book[radio15Station];
        internal bool Radio125Playing=>Radio15Src(radio15Cur).isPlaying&&radio15PlayStation==radio15Station;
        internal bool Radio125Settled=>radio15On?Radio125Playing&&!radio15Crossing:!radio15Speaker.isPlaying&&!radio15CrossSrc.isPlaying;
        internal float Radio125Sum=>radio15Speaker.volume+radio15CrossSrc.volume;
        internal bool Radio125Both=>radio15Speaker.isPlaying&&radio15CrossSrc.isPlaying&&
            radio15Speaker.volume>.01f&&radio15CrossSrc.volume>.01f;
        internal string Radio125Levels()=>
            $"target={radio125Target:F4} a={radio15Speaker.volume:F4} b={radio15CrossSrc.volume:F4} clock={Radio125Station.Clock:F3}";
    }

    public sealed partial class Homecoming
    {
        int policeFailures76;
        void CheckPoliceVoice76(bool ok,string what,string numbers){
            if(!ok)policeFailures76++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} voices76Police {what} {numbers}");
        }

        IEnumerator RunPoliceVoices76(){
            float limit=Time.realtimeSinceStartup+390;
            var test=ShotGuard(PoliceVoicesProbe76());
            while(test.MoveNext()){
                if(Time.realtimeSinceStartup>=limit){
                    CheckPoliceVoice76(false,"timeout","seconds=390");
                    yield break;
                }
                yield return test.Current;
            }
        }

        // Exercise the actual selectors before checking what was sent to the speakers.
        List<(string want,string got,int speaker)> PoliceScenes76(){
            var scenes=new List<(string,string,int)>();
            void Car(string expected,PatrolState76 state)=>scenes.Add(("police.pa."+expected,PatrolGroup76(state),2000));
            Car("first.commanding",new PatrolState76{seen=true,speed=10});
            Car("ignored.annoyed",new PatrolState76{seen=true,speed=10,orders=1,elapsed=8.1f});
            Car("last.angry",new PatrolState76{seen=true,speed=10,orders=2,elapsed=25});
            Car("wrong.tense",new PatrolState76{seen=true,speed=10,wrong=true});
            Car("reckless.angry",new PatrolState76{seen=true,speed=33,reckless=true});
            Car("car.tense",new PatrolState76{seen=true,speed=10,car=true});
            Car("person.angry",new PatrolState76{seen=true,speed=10,person=true});
            Car("crowd.tense",new PatrolState76{seen=true,speed=10,crowd=true});
            Car("stopped.commanding",new PatrolState76{seen=true});
            Car("run.commanding",new PatrolState76{seen=true,foot=true,speed=5});
            Car("hands.commanding",new PatrolState76{seen=true,foot=true});
            Car("weapon.angry",new PatrolState76{seen=true,foot=true,weapon=true});
            Car("surrounded.commanding",new PatrolState76{seen=true,surrounded=true,foot=true});
            Car("search.tense",new PatrolState76{searching=true});
            Car("losing.tense",new PatrolState76{losing=true});
            float min=100,max=0;
            int errors=0;
            for(int n=0;n<256;n++){
                float t=PatrolDelay76(n);
                min=Mathf.Min(min,t);max=Mathf.Max(max,t);
                if(PatrolDue76(t-.01f,t,false,false)||PatrolDue76(t,t,true,false)||PatrolDue76(t,t,false,true)||
                    !PatrolDue76(t,t,false,false))errors++;
            }
            CheckPoliceVoice76(min>=7&&max<=14&&errors==0&&PatrolGroup76(new PatrolState76{seen=true,arrest=true})==null,
                "one car, arrest veto",$"min={min:F2} max={max:F2} errors={errors}/256");
            CheckPoliceVoice76(PatrolGroup76(new PatrolState76{seen=true,speed=10,orders=1,elapsed=7.99f})==null,
                "no early repeat","elapsed=7.99");
            scenes.Add(("police.air.driver.commanding",AirGroup76(true,false,false),2100));
            scenes.Add(("police.air.foot.commanding",AirGroup76(true,false,true),2100));
            scenes.Add(("police.air.search.tense",AirGroup76(false,true,false),2100));
            string[] radio={"cabin.calm","one.calm","two.annoyed","three.tense","four.tense","five.afraid"};
            for(int n=0;n<radio.Length;n++)scenes.Add(("police.radio."+radio[n],RadioGroup76(n),n==0?2201:2200));

            var o=new Street13Officer();
            void Foot(string expected,float d=10,bool seen=true,bool gun=false,bool running=false,bool fire=false,bool cover=false)=>
                scenes.Add(("police.foot."+expected,FootGroup76(o,0,d,seen,gun,running,fire,cover,cover),1000));
            int stars=street13Stars;
            street13Stars=1;
            Foot("joke.calm",4);Foot("hands.commanding");
            street13Stars=3;
            Foot("ground.commanding",4);Foot("drop.commanding",gun:true);Foot("fire.afraid",fire:true);
            Foot("behind.tense",cover:true);Foot("stop.angry",running:true);
            o.clock=9;Foot("escape.angry",running:true);
            o.running76=6;Foot("run.breathless",running:true);
            o.seen76=true;Foot("lost.tense",seen:false);
            o.lost76=true;Foot("found.commanding");
            o.arrest=.3f;Foot("arrest.commanding");
            o.down76=true;Foot("down.afraid");
            street13Stars=stars;
            scenes.Add(("police.foot.lethal.angry",FootShotGroup76(1,false),1000));
            scenes.Add(("police.foot.reload.tense",FootShotGroup76(Guns27OfficerRounds,false),1000));
            scenes.Add(("police.foot.cover.tense",FootShotGroup76(3,true),1000));
            CheckPoliceVoice76(FootShotGroup76(0,false)==null&&FootShotGroup76(0,true)==null,"no threat before firing","shots=0");
            return scenes;
        }

        static AudioSource PoliceSource76(AudioSource[] sources,Voice76.Line76 line){
            if(line?.clip)foreach(var s in sources)if(s.clip==line.clip&&s.isPlaying)return s;
            return null;
        }

        IEnumerator PoliceSamples76(AudioSource[] sources,List<(string want,string got,int speaker)> scenes){
            int samples=0,matched=0;
            var wave=new float[2048];
            foreach(var (want,got,speaker) in scenes){
                int voice=speaker==1000?OfficerVoice76(0):speaker==2000?DriverVoice76(0):speaker==2100?105:106;
                bool female=speaker<=2000?street13Officers[0].rig.person.female:voice==106;
                var line=got==null?null:Voice76.Pick76(got,voice);
                bool identity=line!=null&&line.female==female&&line.voice==voice;
                bool started=identity&&Voice76.Play76(line,speaker,2,Valley.CamPos+lens.transform.forward*2);
                bool overlap=started&&Voice76.Play76(line,speaker,2,Valley.CamPos);
                var src=PoliceSource76(sources,line);
                float peak=0;
                // A Play call alone does not prove that the mixer received a sample.
                for(float limit=Time.realtimeSinceStartup+3;src&&src.isPlaying&&Time.realtimeSinceStartup<limit&&peak<.001f;){
                    yield return null;
                    src.GetOutputData(wave,0);
                    if(src.timeSamples>0)foreach(float x in wave)peak=Mathf.Max(peak,Mathf.Abs(x));
                }
                samples++;
                if(started&&identity)matched++;
                CheckPoliceVoice76(started&&!overlap&&want==got&&line.group==want&&peak>.0001f,want,
                    $"got={got} voice={voice} female={female} peak={peak:F5} overlap={overlap}");
                Voice76.Hush76(speaker);
            }
            CheckPoliceVoice76(matched==samples,"voice and gender",$"matched={matched}/{samples}");
        }

        void PoliceInventory76(List<(string want,string got,int speaker)> scenes){
            var path=Path.Combine(Application.streamingAssetsPath,"Sound","voices","police","pack.json");
            var all=JsonUtility.FromJson<PoliceBook76>(File.ReadAllText(path)).lines;
            var writer=new Net16Writer(Net16Session.MaxDatagram);
            var reader=new Net16Reader();
            var expected=new HashSet<string>();
            foreach(var (group,_,speaker) in scenes){
                if(speaker==1000||speaker==2000)for(int i=100;i<=104;i++)expected.Add(group+i);
                else expected.Add(group+(speaker==2100?105:106));
            }
            for(int i=100;i<=104;i++){
                expected.Add("police.foot.tackle.angry"+i);
                expected.Add("police.foot.hit.hurt"+i);
                expected.Add("police.foot.death.hurt"+i);
            }
            var valid=new HashSet<string>(expected);
            int matched=0;
            foreach(var spec in all){
                bool foot=spec.group.StartsWith("police.foot.",StringComparison.Ordinal);
                int source=spec.voice==105?2100:spec.voice==106?2200:2000;
                int v=spec.voice;
                bool female=v==106;
                if(v>=100&&v<=104){
                    int car=v switch{100=>1,101=>3,102=>5,103=>0,_=>2};
                    int index=Police28Seat(-100-car,Seat23.Driver)-folk9Bodies;
                    var o=street13Officers[index];
                    source=foot?index:2000+car;
                    int previous=o.cop;
                    o.cop=car;
                    female=o.rig.person.female;
                    bool stable=OfficerVoice76(index)==v&&DriverVoice76(car)==v;
                    o.cop=previous;
                    if(!stable)continue;
                }
                var packet=new Coop29Say{speaker=foot?2:0,index=source,tenths=2,text=spec.text};
                packet.Write(writer.Reset());
                Coop29Say copy=default;
                bool wire=writer.Ok&&copy.Read(reader.Set(writer.Data,0,writer.Length))&&copy.speaker==packet.speaker&&
                    copy.index==source&&copy.tenths==2&&copy.text==spec.text;
                var line=Voice76.Find76(copy.text);
                if(wire&&valid.Contains(spec.group+v)&&line!=null&&line.clip&&line.clip.channels==1&&line.clip.frequency==44100&&
                    line.group==spec.group&&line.file==spec.file&&line.voice==v&&line.female==female){
                    expected.Remove(spec.group+v);matched++;
                }else CheckPoliceVoice76(false,spec.file,$"voice={v} female={female}");
            }
            CheckPoliceVoice76(matched==all.Length&&expected.Count==0,"body, recording and guest lookup",
                $"matched={matched}/{all.Length} missing={expected.Count} {string.Join(",",expected)}");
        }

        // Pause unrelated sources for two plays of the same recording at fixed distances.
        IEnumerator PoliceRange76(AudioSource[] sources){
            var line=Voice76.Pick76("police.pa.first.commanding",100);
            var wave=new float[4096];
            float[] peaks=new float[2];
            bool paused=AudioListener.pause;
            AudioSource source=null;
            try{
                for(int i=0;i<2;i++){
                    var at=Valley.CamPos+lens.transform.forward*(i==0?3:115);
                    if(!Voice76.Play76(line,2001,2,at,140))break;
                    source=PoliceSource76(sources,line);
                    if(!source)break;
                    source.ignoreListenerPause=true;
                    AudioListener.pause=true;
                    for(float end=Time.realtimeSinceStartup+4;source.isPlaying&&Time.realtimeSinceStartup<end;){
                        yield return null;
                        if(source.time<.15f)continue;
                        AudioListener.GetOutputData(wave,0);
                        foreach(float x in wave)peaks[i]=Mathf.Max(peaks[i],Mathf.Abs(x));
                    }
                    Voice76.Hush76(2001);
                    source.ignoreListenerPause=false;
                    AudioListener.pause=paused;
                }
            }finally{
                if(source)source.ignoreListenerPause=false;
                AudioListener.pause=paused;
                Voice76.Hush76(2001);
            }
            bool outside=Voice76.Play76(line,2001,2,Valley.CamPos+Vector3.forward*141,140);
            CheckPoliceVoice76(!outside&&peaks[0]>2*peaks[1]&&peaks[1]>0,"listener peak",
                $"3m={peaks[0]:F5} 115m={peaks[1]:F5} 141m={outside}");
        }

        Rect PoliceLabel76(string words){
            if(string.IsNullOrEmpty(words))return default;
            var root=GetComponent<Hud>().Document.rootVisualElement;
            foreach(var label in root.Query<Label>().ToList()){
                if(label.text==null||!label.text.Contains(words))continue;
                VisualElement p=label;
                while(p!=null&&p.resolvedStyle.display!=DisplayStyle.None&&p.resolvedStyle.opacity>.1f)p=p.parent;
                if(p==null)return label.worldBound;
            }
            return default;
        }

        void PoliceCost76(){
            // Measure a fresh scan every time so the throttle cannot hide an expensive check.
            float gain=patrolGain76,speech=Radio125SpeechGain,radio=speech;
            void Scan(){
                patrolClocks76[Coop29Quarry].scan=0;
                PatrolTick76();FootTick76();CabinTick76();
                radio=Radio125SpeechGain;
            }
            for(int i=0;i<32;i++)Scan();
            long before=GC.GetAllocatedBytesForCurrentThread();
            long from=Stopwatch.GetTimestamp();
            for(int i=0;i<512;i++)Scan();
            long ticks=Stopwatch.GetTimestamp()-from;
            long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
            double ms=ticks*1000d/Stopwatch.Frequency/512;
            CheckPoliceVoice76(gain==patrolGain76&&radio==speech&&bytes==0,"radio125 read only",
                $"patrol={gain:F3} radio={radio:F3} bytes={bytes}");
            CheckPoliceVoice76(ms<.1&&bytes==0,"active patrol scan",$"meanMs={ms:F5} bytes={bytes} samples=512");
        }

        IEnumerator Radio125Patrol(Voice76.Line76 line){
            var radio=Radio15.Radio125Live;
            if(!radio||!radio.Radio125Ready||!Radio15InCabin||line==null||!line.clip){
                CheckPoliceVoice76(false,"radio125 setup","needs a driver, a PA take and two live stations");
                yield break;
            }
            var dial=radio.Radio125Dial;
            int view=View33;
            float talk=sayLong14;
            try{
                SetView33(ViewSeat);
                for(int pass=0;pass<3;pass++){
                    bool off=pass==0,cross=pass==2;
                    string label=off?"radio125 off":cross?"radio125 crossfade":"radio125 normal";
                    radio.Radio125Tune(off?-1:0);
                    float full=off?0:.86f;
                    float limit=Time.realtimeSinceStartup+6;
                    do{yield return null;}while(Time.realtimeSinceStartup<limit&&
                        (Mathf.Abs(radio.Radio125Sum-full)>.005f||!radio.Radio125Settled||patrolGain76<1));
                    bool far=PolicePlay76(line,2000,2000,Valley.CamPos+Vector3.forward*141,2);
                    CheckPoliceVoice76(!far&&patrolMouth76==0&&Mathf.Abs(radio.radio125Target-full)<.001f&&
                        Mathf.Abs(radio.Radio125Sum-full)<.006f&&radio.Radio125Settled,label+" before",radio.Radio125Levels());
                    if(pass==1){yield return new WaitForEndOfFrame();SaveView("radio125-before.png");}
                    var station=radio.Radio125Station;
                    double clock=station.Clock;
                    if(!PolicePlay76(line,2000,2000,roofs76[0].position,2)){
                        CheckPoliceVoice76(false,label,"PA did not start");yield break;
                    }
                    float start=Valley.Time,previous=radio.Radio125Sum;
                    bool sampled=false,steady=true,overlap=false,changed=false;
                    while(Voice76.Speaking76(2000)&&Valley.Time-start<5){
                        yield return null;
                        if(!Voice76.Speaking76(2000))break;
                        float sum=radio.Radio125Sum;
                        steady&=sum<=previous+.001f&&sum>=full*(changed?.18f:.22f)-.001f;
                        previous=sum;
                        if(!sampled&&Valley.Time-start>=.4f&&(!cross||radio.Radio125Both)){
                            sampled=true;
                            CheckPoliceVoice76(Voice76.Audible76(2000,line)&&Mathf.Abs(radio.radio125Target-full*.22f)<.001f&&
                                Mathf.Abs(sum-full*.22f)<.055f&&(off||radio.Radio125Playing),label+" during",radio.Radio125Levels());
                            if(pass==1){yield return new WaitForEndOfFrame();SaveView("radio125-during.png");}
                            if(cross){sayLong14=sayTime14+5;changed=true;}
                        }
                        if(cross&&Valley.Time-start>=.32f&&radio.Radio125Station==station)
                            radio.Radio125Tune(1);
                        if(changed&&Mathf.Abs(radio.radio125Target-full*.18f)<.001f)overlap=true;
                    }
                    sayLong14=talk;
                    float end=Valley.Time;
                    while(Valley.Time-end<1&&(patrolGain76<1||Mathf.Abs(radio.Radio125Sum-full)>.01f))yield return null;
                    CheckPoliceVoice76(sampled&&steady&&(!cross||overlap)&&station.Clock>clock&&Valley.Time-end<=1&&
                        Mathf.Abs(radio.radio125Target-full)<.001f&&Mathf.Abs(radio.Radio125Sum-full)<=.01f&&radio.Radio125Settled,label+" after",
                        $"{radio.Radio125Levels()} recovery={Valley.Time-end:F3} steady={steady} overlap={overlap}");
                }
            }finally{
                PoliceCut76(2000);sayLong14=talk;radio.Radio125Dial=dial;SetView33(view);
            }
        }

        IEnumerator PolicePatrolPicture76(){
            StreetSetStars(1);
            street13Spawn=999;street13Alert=0;street13Seen=true;
            for(int i=0;i<2;i++){
                var c=street13Cops[i];
                Collide16Drop(i);
                c.on=true;c.who=Coop29Quarry;c.sent=false;
                c.map=player+Vector2.up*(8+10*i);c.forward=Vector2.down;c.speed=0;c.repath=999;
                Street13Place(c);
            }
            // Keep the drivers seated through both warnings. A real stop can end in an arrest first.
            bool frozen=freeze81;
            freeze81=true;
            try{
                var line=Voice76.Pick76("police.pa.stopped.commanding",DriverVoice76(0));
                yield return Radio125Patrol(line);
                var car=street13Cops[0];
                var roof=roofs76[0];
                HoldCamera(roof.position+car.turn*new Vector3(4,1,5),roof.position-Vector3.up*.55f,46);
                CutHistory();
                PatrolTick76();
                float start=Valley.Time;
                float next=patrolClocks76[Coop29Quarry].next;
                var name="voices76-police-pa.png";
                var caption=toast??"";
                float duration=toastUntil-Time.unscaledTime;
                for(int i=0;i<4;i++)yield return null;
                yield return new WaitForEndOfFrame();
                // Sample the source and its moving parent on the same rendered frame.
                var src=Voice76.Source76(2000,line,out _);
                // Banner97 centers the text in a label that spans the HUD.
                var box=PoliceLabel76(caption);
                var point=lens.WorldToViewportPoint(roof.position);
                float error=src?Vector3.Distance(src.transform.position,roof.position):float.PositiveInfinity;
                SaveView(name);
                CheckPoliceVoice76(src&&src.isPlaying&&src.maxDistance==140&&error*error<.5f&&
                    line.text.Length>0&&caption.Contains(line.text)&&duration>0&&duration<=3.01f&&
                    box.width>0&&Mathf.Abs(box.center.x-Hud.W*.5f)<8&&box.y>=0&&box.yMax<Hud.H*.25f&&
                    point.z>0&&point.y<.85f&&point.y>.35f&&Mathf.Abs(point.x-.5f)<.15f,
                    name,$"caption={box} roof={point:F3} sourceError={error:F3} seconds={duration:F2}");
                PoliceCost76();
                float low=patrolGain76,high=0;
                bool expired=false,second=false;
                int overlaps=0,together=0;
                var audio=townAudio?.Director23;
                while(Valley.Time-start<15){
                    yield return null;
                    PatrolTick76();
                    if(Voice76.Speaking76(2000)){
                        low=Mathf.Min(low,patrolGain76);
                        if(audio!=null&&Voice76.Audible76(2000,line)&&audio.Siren124Audible(0))together++;
                    }else high=Mathf.Max(high,patrolGain76);
                    if(!expired&&Valley.Time-start>3.3f)expired=PoliceLabel76(caption).width==0;
                    int count=0;
                    for(int j=0;j<Street13CopCount;j++)if(Voice76.Speaking76(2000+j))count++;
                    if(count>1)overlaps++;
                    if(patrolClocks76[Coop29Quarry].next!=next&&count==1){second=true;break;}
                }
                float gap=Valley.Time-start;
                CheckPoliceVoice76(second&&overlaps==0&&together>0&&gap>=7&&gap<=14&&low<.5f&&high>.95f&&expired,
                    "siren and PA interval",$"gap={gap:F2} concurrentPAs={overlaps} sirenWithPA={together} gain={low:F2}..{high:F2} expired={expired}");
            }finally{
                freeze81=frozen;
                StreetSetStars(0);PatrolTick76();ReleaseCamera();
            }
        }

        IEnumerator PoliceFootPicture76(AudioSource[] sources){
            var o=street13Officers[0];
            o.cop=0;o.on=true;o.clock=0;o.map=player+Vector2.up*7;o.heading=0;
            o.ResetFoot76(false);
            o.rig.body.gameObject.SetActive(true);
            Street13Stand(o,0);
            var aim=o.rig.body.position+Vector3.up*1.36f;
            HoldCamera(aim+Vector3.forward*4,aim,43);CutHistory();
            for(int i=0;i<6;i++)yield return null;
            FootCall76(o,"police.foot.hands.commanding",2);
            for(int i=0;i<3;i++)yield return null;
            yield return new WaitForEndOfFrame();
            bool bubble=Coop29Bubble(out var head,out var words,out float fade);
            var label=PoliceLabel76(words);
            var screen=lens.WorldToScreenPoint(o.rig.head.position);
            var line=Voice76.Find76(words);
            var name="voices76-police-officer.png";
            SaveView(name);
            CheckPoliceVoice76(bubble&&fade>0&&line?.group=="police.foot.hands.commanding"&&PoliceSource76(sources,line)&&
                head.y>o.rig.head.position.y&&screen.z>0&&label.width>0&&label.yMin>0&&label.yMax<Hud.H-screen.y/Hud.Scale&&
                Mathf.Abs(label.center.x-screen.x/Hud.Scale)<25,name,$"head={screen:F1} label={label} fade={fade:F2}");
            foreach(string expected in new[]{"police.foot.hit.hurt","police.foot.tackle.angry","police.foot.death.hurt"}){
                o.clock+=2;
                if(expected=="police.foot.tackle.angry")FootTackle76(o);
                else FootHit76(o,expected=="police.foot.death.hurt");
                var take=Voice76.Pick76(expected,OfficerVoice76(0));
                CheckPoliceVoice76(o.said76==expected&&take!=null&&take.female==o.rig.person.female&&PoliceSource76(sources,take)&&
                    !PoliceSource76(sources,line),expected,$"speaker=1000 voice={take?.voice} clock={o.clock}");
                line=take;
                while(Voice76.Speaking76(1000))yield return null;
            }
            Street13Dismiss(o);ReleaseCamera();
        }

        IEnumerator PoliceVoicesProbe76(){
            page=0;mute=cleanFrame=testThrottle=false;
            castHeld.Clear();castTaps.Clear();
            if(Valley.Headless){CheckPoliceVoice76(false,"needs display and mixer","headless=1");yield break;}
            StreetSetStars(0);
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            Teleport(police30Starts[1][0],0);
            for(int i=0;i<45||!Voice76.Ready76||HoldNotices36;i++)yield return null;
            var sources=UnityEngine.Object.FindAnyObjectByType<Voice76>().GetComponentsInChildren<AudioSource>();
            var scenes=PoliceScenes76();
            PoliceInventory76(scenes);
            yield return PoliceSamples76(sources,scenes);
            yield return PoliceRange76(sources);
            yield return PolicePatrolPicture76();
            yield return PoliceFootPicture76(sources);
        }
    }
}
#endif
