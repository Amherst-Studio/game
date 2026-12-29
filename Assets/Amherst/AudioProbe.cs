#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

namespace Amherst
{
    // -audioProbe: drives set scenes, records the final stereo mix to WAV files in AMHERST_OUTPUT
    // and logs callback and main-thread cost. The speakers stay silent (the tap is before the mute).
    public sealed partial class Homecoming
    {
        int scenes23;
        float peak23;
        float[] probeTap;
        readonly StringBuilder probeTrace=new StringBuilder("scene,sample,rpm,gear,speed,load,skid,loose,region,canopy\n");
        List<Vector2> probeLine;
        int probeRoad;
        Vector2 probeFrom,probeDir;

        bool passed83;
        IEnumerator DriveProbe83(){
            int errors83=0;
            void Check83(bool ok,string line){
                if(!ok)errors83++;
                UnityEngine.Debug.Log("PROBE "+(ok?"PASS ":"FAIL ")+"drive83 "+line);
            }
            Directory.CreateDirectory(TestFolder);
            if(townAudio==null||!townAudio.Live){Check83(false,"ready=0");yield break;}
            var live=townAudio.Director23;var bank=live.bank.Cars75;
            int files=0,missing=0;long memory=0;
            foreach(var pair in bank.Sounds75){
                var v=pair.Value;
                if(!pair.Key.StartsWith("d83",StringComparison.Ordinal))continue;
                files++;
                var cut=v.Variants75==null?v:v.Variants75[0];
                memory+=cut.Pcm.Length*2;
                if(cut.Pcm.Length==0)missing++;
            }
            Check83(files==205&&missing==0&&memory<25000000,$"files={files}/205 empty={missing} pcm={memory}");
            var test=new TownSound.Mixer();
            test.Engine.Cars75=bank;test.Engine.Use(TownSound.EngineKind.Flat75);
            test.Engine.On=true;test.Engine.Rpm=5100;test.Engine.Load=.85f;
            test.Road.Install75(bank);test.Road.Speed=24;test.Road.SlipRear=.9f;test.Road.SlipFront=.6f;
            float[][] bus=new float[8][];
            for(int j=0;j<8;j++){
                bus[j]=new float[64];
                var profile=bank.Get75(TownSound.EngineKind.All[j].Name);
                if(profile==null){Check83(false,$"missing motor={j}");yield break;}
                test.slots[j].Far75=j>=2;test.slots[j].Load75=.3f;
                test.Play(j,profile,0,false,.01f,.015f,9000,2100,.004f);
            }
            long ticks=0,alloc=0;
            for(int frame=0;frame<200;frame++){
                long bytes=GC.GetAllocatedBytesForCurrentThread(),start=Stopwatch.GetTimestamp();
                for(int block=0;block<16;block++){
                    for(int j=0;j<8;j++)Array.Clear(bus[j],0,64);
                    test.Render(bus,64);
                }
                if(frame>=40){ticks+=Stopwatch.GetTimestamp()-start;alloc+=GC.GetAllocatedBytesForCurrentThread()-bytes;}
                if(frame%10==9)yield return null;
            }
            double ms=ticks*1000.0/Stopwatch.Frequency/160;
            Check83(test.Active==8&&ms<=.6&&alloc==0,$"ms={ms:F4} alloc={alloc} movers={test.Active}");
            mute=false;page=0;FindStraight();SelectVehicle(true);hood=cockpit=false;
            foreach(string surface in new[]{"dry","wet","gravel","grass"}){
                drive10Forced=(int)(surface=="grass"?Drive10Surface.Grass:surface=="gravel"?Drive10Surface.Gravel:Drive10Surface.Asphalt);
                Valley.RequestWeather(surface=="wet"?2:0,true);
                yield return OnRoad(0);
                testLine=probeLine;testVertex=0;testThrottle=true;
                yield return Run(3.8f);testThrottle=false;
                var w=live.world;
                var ground83=w.GroundLeft;
                float wet83=w.Wet;
                Check83(ground83==(surface=="grass"?TownSound.Ground.Grass:surface=="gravel"?TownSound.Ground.Gravel:TownSound.Ground.Asphalt)&&
                    (surface=="wet"?wet83>.5f:wet83<.2f),$"{surface} ground={ground83} wet={wet83:F3}");
                float first=-1,audible=-1,full=-1,peak=0,screenTurn=0;
                float start=Time.realtimeSinceStartup;
                var nose=lens.WorldToViewportPoint(car.position+car.forward);
                var tail=lens.WorldToViewportPoint(car.position-car.forward);
                var before=(Vector2)(nose-tail);
                while(Time.realtimeSinceStartup-start<1.55f){
                    castHeld.Clear();castHeld.Add(Key.Space);castHeld.Add(Key.D);
                    yield return null;
                    float t=Time.realtimeSinceStartup-start;
                    float slip=Mathf.Max(w.SlipRear,w.SlipFront);
                    if(first<0&&slip>.12f)first=t;
                    if(first>=0&&audible<0&&live.mix.Road.Level83>.0005f)audible=t;
                    nose=lens.WorldToViewportPoint(car.position+car.forward);
                    tail=lens.WorldToViewportPoint(car.position-car.forward);
                    float angle=Vector2.Angle(before,nose-tail);
                    if(nose.z>0&&tail.z>0&&nose.x>0&&nose.x<1&&nose.y>0&&nose.y<1)screenTurn=Mathf.Max(screenTurn,angle);
                    if(full<0&&screenTurn>8&&Mathf.Abs(Drive10Slide())>7)full=t;
                    peak=Mathf.Max(peak,slip);
                }
                castHeld.Clear();
                Check83(first>=0&&audible>=first&&audible-first<=.06f&&full>=audible&&peak>.45f,
                    $"{surface} slip={first:F3} audible={audible:F3} full={full:F3} screenDeg={screenTurn:F1} peak={peak:F3} wet={w.Wet:F2} ground={w.GroundLeft}");
                yield return Shot("drive83-"+surface);
                yield return Run(3);
                Check83(live.mix.Road.Level83<.002f,$"{surface} release={live.mix.Road.Level83:F5}");
                // Subtract a matched rolling wheel to isolate skid energy in the rendered samples.
                var a=new TownSound.RoadVoice();var b=new TownSound.RoadVoice();
                foreach(var wheel in new[]{a,b}){
                    wheel.Install75(bank);wheel.Speed=19;wheel.Left=wheel.Right=ground83;wheel.Wet=wet83;
                }
                float prior=0,maxStep=0,early=0,late=0;
                for(int frame=0;frame<150;frame++){
                    a.SlipRear=.25f+.65f*frame/150;
                    float energy=0;
                    for(int block=0;block<15;block++){
                        for(int j=0;j<4;j++)Array.Clear(bus[j],0,64);
                        a.Render(bus[0],bus[1],64);b.Render(bus[2],bus[3],64);
                        for(int j=0;j<64;j++){float z=bus[0][j]-bus[2][j];energy+=z*z;}
                    }
                    float rms=Mathf.Sqrt(energy/960);
                    if(frame>12&&prior>.0001f)maxStep=Mathf.Max(maxStep,20*Mathf.Log10(rms/prior));
                    if(frame>=15&&frame<40)early+=rms;if(frame>=125)late+=rms;
                    prior=rms;
                }
                Check83(late>early&&maxStep<=3,$"{surface} early={early/25:F5} late={late/25:F5} riseDb20ms={maxStep:F2}");
            }
            drive10Forced=-1;Valley.RequestWeather(0,true);
            ProbeDispatch73();street13Spawn=999;
            var h=heli73;float lastGain83=0;
            foreach(int distance in new[]{300,100,30}){
                h.pos73=car.position+Vector3.up*distance;
                h.rot73=Quaternion.identity;h.velocity73=Vector3.zero;
                float start=Time.realtimeSinceStartup;
                while(Time.realtimeSinceStartup-start<1.6f){
                    h.pos73=car.position+Vector3.up*distance;
                    DrawAir73(Time.deltaTime);yield return null;
                }
                string key=distance==300?"far":distance==100?"mid":"near";
                float gain=live.Gain83("cars/d83"+key);
                Check83(gain>lastGain83,$"range={distance} gain={gain:F5} prior={lastGain83:F5}");
                lastGain83=gain;
                yield return Picture73("drive83-"+distance,new Vector3(12,4,9),50);
            }
            var rooms=Rooms19Host.Live;
            if(rooms!=null){
                Teleport(rooms.DinerDoor,0);yield return Run(.65f);rooms.Door73();yield return rooms.Diner73();
                h.active73=true;h.pos73=Valley.CamPos+Vector3.up*30;
                for(float end83=Time.realtimeSinceStartup+1.2f;Time.realtimeSinceStartup<end83;){
                    h.pos73=Valley.CamPos+Vector3.up*30;DrawAir73(Time.deltaTime);yield return null;
                }
                float inside83=live.Gain83("cars/d83near");
                Check83(inside83>0&&inside83<lastGain83*.4f,$"indoors gain={inside83:F5} outside={lastGain83:F5}");
                Check83(live.world.Ear==TownSound.Ear.Room,$"indoors={(int)live.world.Ear}");
                yield return Shot("drive83-indoors");
                if(rooms19Room!=null)yield return rooms.CoopLeave();
            }else Check83(false,"rooms=0");
            yield return OnRoad(0);ProbeDispatch73();street13Spawn=999;
            h.pos73=car.position+Vector3.up*35;h.rot73=Quaternion.identity;
            DrawAir73(.02f);
            bool hit=Round73(7,Vector3.zero);
            float hitGain83=0;
            for(float end83=Time.realtimeSinceStartup+.5f;Time.realtimeSinceStartup<end83;){
                yield return null;hitGain83=Mathf.Max(hitGain83,live.Gain83("cars/d83hit"));
            }
            Check83(hit&&h.damage73>0&&hitGain83>0,$"hit={h.damage73:F3} gain={hitGain83:F4}");
            yield return Picture73("drive83-hit",new Vector3(11,3,8),50);
            for(int i=0;i<20&&!h.falling73;i++)Round73(7,Vector3.zero);
            for(float end=Time.realtimeSinceStartup+20;!h.wreck73&&Time.realtimeSinceStartup<end;)yield return null;
            yield return Run(.6f);
            Check83(h.wreck73&&live.Gain83("cars/d83flame")>0,$"wreck={h.wreck73} gain={live.Gain83("cars/d83flame"):F5}");
            yield return Picture73("drive83-crash",new Vector3(11,4,8),50);
            passed83=errors83==0&&heliFails73==0;
        }

        bool soundPassed75;
        IEnumerator SoundProbe75(){
            Directory.CreateDirectory(TestFolder);
            int failures75=0;
            void Check75(bool ok,string label){
                if(!ok)failures75++;
                UnityEngine.Debug.Log("PROBE "+(ok?"PASS ":"FAIL ")+"sound75 "+label);
            }
            if(mix==null||townAudio==null||!townAudio.Live){Check75(false,"ready=0");yield break;}
            mute=false;page=0;
            FindStraight();SelectVehicle(true);hood=cockpit=false;
            yield return OnRoad(0);
            var live=townAudio.Director23;
            var cars=live.bank.Cars75;
            var screen=lens.WorldToViewportPoint(car.position+Vector3.up*.7f);
            Check75(screen.z>0&&Mathf.Abs(screen.x-.5f)<.2f&&screen.y>0&&screen.y<.8f&&
                live.world.Kind==TownSound.EngineKind.Flat75&&live.world.Ear==TownSound.Ear.CarOpen,
                $"outside x={screen.x:F3} y={screen.y:F3} z={screen.z:F2} kind={live.world.Kind?.Name}");
            yield return Shot("sound75-outside");
            var start=player;
            testLine=probeLine;testVertex=0;testThrottle=true;
            yield return Run(2);
            testThrottle=false;
            var moved=Vector2.Dot(player-start,probeDir);
            Check75(moved>1&&live.world.Rpm>live.world.Idle,$"pull forward={moved:F1} rpm={live.world.Rpm:F0}");
            yield return Shot("sound75-pull");
            hood=cockpit=true;
            yield return Run(.8f);
            Vector3 eye=car.InverseTransformPoint(lens.transform.position);
            Check75(live.world.Ear==TownSound.Ear.Car&&Mathf.Abs(eye.z)<2&&Mathf.Abs(eye.x)<1&&Vector3.Dot(lens.transform.forward,car.forward)>.65f,
                $"cabin eye={eye} rpm={live.world.Rpm:F0}");
            yield return Shot("sound75-cabin");

            string[] models={"sedan","van","muscle","coupe","rally","box","pickup","bus","fire_engine","tractor","motorcycle","scooter","taxi"};
            string[] want={"four","six","eight","flat","rally","old","pickup","diesel","diesel","tractor","twin","single","hybrid"};
            int matches=0;
            for(int i=0;i<models.Length;i++){
                var kind=TownSound.EngineKind.For(models[i]);
                var set=cars.For75(kind);
                if(kind.Name==want[i]&&set!=null&&set.Count75>=2)matches++;
            }
            Check75(matches==models.Length,$"profiles={matches}/{models.Length}");
            var peer=new Coop16Guest{flags=F16Other,type=Rally21.Vetta};
            string guest=PeerVehicle23(peer);
            peer.flags=F16Coupe;
            Check75(guest=="box"&&PeerVehicle23(peer)=="coupe",$"guest={guest} flags={peer.flags}");
            var tractor=new Valley.Car{role75=6,type=Cars18.Pickup};
            var fire=new Valley.Car{role75=5,type=Cars18.Van};
            var shuttle=new Valley.Car{role75=2,type=Cars18.BoxTruck};
            Check75(TownAudio.TrafficVehicle75(tractor)=="tractor"&&TownAudio.TrafficVehicle75(fire)=="fire_engine"&&
                TownAudio.TrafficVehicle75(shuttle)=="bus",$"traffic roles={tractor.role75},{fire.role75},{shuttle.role75}");
            int repeat=0;
            var draw=new TownSound.Rng(75);
            foreach(string severity in new[]{"car/bump_soft","car/bump_mid","car/bump_hard"}){
                int id=live.bank.Id(severity),last=-1;
                for(int i=0;i<32;i++){
                    int variant=live.bank.Draw(id,ref draw);
                    if(variant==last)repeat++;
                    last=variant;
                }
            }
            Check75(repeat==0,$"impacts=96 repeated={repeat}");
            var test=new TownSound.Mixer();
            test.Engine.Cars75=cars;test.Road.Install75(cars);
            var engine=test.Engine;
            engine.Use(TownSound.EngineKind.Flat75);engine.On=true;engine.Load=1;engine.Rpm=850;
            test.Road.Speed=22;
            float[][] bus=new float[8][];
            for(int i=0;i<8;i++)bus[i]=new float[64];
            for(int i=0;i<8;i++){
                string model=i switch{0=>guest,1=>TownAudio.TrafficVehicle75(tractor),2=>TownAudio.TrafficVehicle75(fire),
                    3=>TownAudio.TrafficVehicle75(shuttle),_=>models[i]};
                var profile=cars.Get75(TownSound.EngineKind.For(model).Name);
                if(profile==null){Check75(false,"missing mover="+i);yield break;}
                test.slots[i].Load75=.4f;
                test.Play(i,profile,0,false,.012f,.018f,9000,1600+i*180,.004f);
            }
            long ticks=0;float peak=0,jump=0,prior=0,shiftStep75=0;
            var buffers124Sound=new long[240];
            int gears=0;
            long bytes=GC.GetAllocatedBytesForCurrentThread();
            for(int frame=0;frame<320;frame++){
                engine.Rpm=850+frame%80*79;engine.Load=frame%80<5?.1f:1;
                if(frame%80==0&&frame>0)gears++;
                long t=Stopwatch.GetTimestamp();
                for(int k=0;k<16;k++){
                    for(int j=0;j<8;j++)Array.Clear(bus[j],0,64);
                    test.Render(bus,64);
                    long measured=Stopwatch.GetTimestamp();
                    if(frame>=80){
                        ticks+=measured-t;
                        buffers124Sound[frame-80]+=measured-t;
                    }
                    for(int j=0;j<64;j++){
                        for(int side=0;side<2;side++){
                            float side75=bus[side][j]+bus[2+side][j]+bus[4+side][j];
                            peak=Math.Max(peak,Math.Abs(side75));
                        }
                        float sample=bus[0][j]+bus[2][j]+bus[4][j];
                        if(frame%80<6&&frame>=80)shiftStep75=Math.Max(shiftStep75,Math.Abs(sample-prior));
                        jump=Math.Max(jump,Math.Abs(sample-prior));prior=sample;
                    }
                    t=Stopwatch.GetTimestamp();
                }
            }
            bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            double ms=ticks*1000.0/Stopwatch.Frequency/240;
            // Show scheduling spikes separately without changing the mean budget.
            Array.Sort(buffers124Sound);
            double median124Sound=(buffers124Sound[119]+buffers124Sound[120])*500.0/Stopwatch.Frequency;
            double p95124Sound=buffers124Sound[227]*1000.0/Stopwatch.Frequency;
            Check75(ms<.6&&bytes==0&&test.Active==8,$"1024 frames ms={ms:F4} alloc={bytes} movers={test.Active} median={median124Sound:F4} p95={p95124Sound:F4}");
            Check75(peak>.01f&&peak<1&&jump<.38f,$"peak={peak:F4} maxStep={jump:F4} shiftStep={shiftStep75:F4} shifts={gears}");
            soundPassed75=failures75==0;
        }

        IEnumerator AudioProbe(){
            UnityEngine.Debug.Log("AMHERST audio probe start mix="+(mix!=null));
            Require(mix!=null,"audio probe needs the mix");
            Directory.CreateDirectory(TestFolder);
            mix.silent=true;mute=false;
            // A covered test window must not be throttled to the display.
            QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
            probeTap=new float[mix.sampleRate*2*30];
            Valley.TrafficCap=0;
            yield return Settle(30);
            for(int i=0;i<600&&mix.town==null;i++)yield return null;
            Require(mix.town!=null&&mix.sampleRate==48000,"audio probe needs the 48 kHz town bank");
            var live=townAudio.Director23;
            File.WriteAllText(Path.Combine(TestFolder,"sound23-bank.csv"),live.Inventory23());
            Require(live.bank.Sounds.Length>=TownSound.Bank.Expected23,"incomplete town bank");
            Require(TownSound.EngineKind.For(TownAudio.Vehicle23(Cars18.BoxTruck))==TownSound.EngineKind.Diesel&&
                TownSound.EngineKind.For(TownAudio.Vehicle23(Cars18.Ambulance))==TownSound.EngineKind.Diesel&&
                TownSound.EngineKind.For("bus")==TownSound.EngineKind.Diesel&&TownSound.EngineKind.For("tractor")==TownSound.EngineKind.Tractor75&&
                TownSound.EngineKind.For("motorcycle")==TownSound.EngineKind.Twin,"wrong vehicle voice");
            scenes23=0;peak23=0;
            FindStraight();

            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            yield return OnRoad(0);
            yield return Record("a_idle",4);

            // Full throttle from rest, then lift.
            yield return OnRoad(0);
            yield return Record("b_throttle",15,t=>{
                castHeld.Clear();
                if(t<12)castHeld.Add(Key.W);
                SteerKeys();
            });
            // Handbrake turn at speed.
            yield return OnRoad(0);
            yield return Record("h_skid",8,t=>{
                castHeld.Clear();
                if(t<5){castHeld.Add(Key.W);SteerKeys();}
                else if(t<6.8f){castHeld.Add(Key.Space);castHeld.Add(Key.D);}
            });
            // Onto the verge.
            yield return OnRoad(0);
            yield return Record("i_verge",9,t=>{
                castHeld.Clear();
                if(t<2.5f){castHeld.Add(Key.W);SteerKeys();}
                else if(t<8){if(speed<9)castHeld.Add(Key.W);if(t<3.6f)castHeld.Add(Key.D);else if(t<4.4f)castHeld.Add(Key.A);}
            });
            castHeld.Clear();

            // Steady cruise on asphalt.
            yield return OnRoad(0);
            testLine=probeLine;testVertex=0;testThrottle=true;
            yield return Run(5);
            yield return Record("c_cruise",6);
            testThrottle=false;

            // The other car, then an engine start, a bump. Recorded UI cues play outside this mix.
            SelectVehicle(false);
            yield return OnRoad(0);
            yield return Record("j_gt",7,t=>{castHeld.Clear();if(t<6){castHeld.Add(Key.W);SteerKeys();}});
            SelectVehicle(true);
            yield return OnFootAt(new Vector2(-399,1590),new Vector2(0,-1));
            int done=0;
            yield return Record("k_start",5,t=>{
                if(done==0&&t>.5f){done=1;Place(data.LanePoint(probeRoad,probeFrom+probeDir*8,probeDir),Heading(probeDir));}
                else if(done==1&&t>2.5f){done=2;AudioImpact(new Valley.Impact{forwardSpeed=8});}
            });

            var woods=DeepWoods(data.stops[12].position);
            foreach(int hour in new[]{6,13,20,2}){
                Valley.RequestHour(hour,true);Valley.RequestWeather(0,true);
                yield return OnFootAt(woods,new Vector2(1,0));
                yield return Record("d_woods_"+hour.ToString("00"),14);
            }
            Valley.RequestHour(13,true);
            yield return OnFootAt(new Vector2(-399,1590),new Vector2(0,-1));
            yield return Record("e_downtown_13",14);

            // The motorcycle: mounted at rest, away through the gears, foot off.
            bool bikeScene23=triumphPlaced;
            if(bikeScene23){
                yield return OnFootAt(data.LanePoint(probeRoad,probeFrom+probeDir*4,probeDir),probeDir);
                TriumphRestart(data.LanePoint(probeRoad,probeFrom+probeDir*4,probeDir),probeDir);
                yield return Record("n_motorcycle",12,t=>{castHeld.Clear();if(t>2.5f&&t<9)castHeld.Add(Key.W);});
                UnityEngine.Debug.Log($"AMHERST audio probe motorcycle scene ends {triumphState}");
                TriumphAbandon();castHeld.Clear();walking=true;
            }else UnityEngine.Debug.Log("AMHERST audio probe motorcycle scene left out: not placed");

            Valley.RequestWeather(2,true);
            yield return OnRoad(0);
            testLine=probeLine;testVertex=0;testThrottle=true;
            yield return Run(5);
            yield return Record("f_rain_car",8);
            testThrottle=false;
            yield return OnFootAt(new Vector2(-399,1590),new Vector2(0,-1));
            yield return Record("f_rain_foot",8);
            // The mixer tap precedes the probe mute. Positional AudioSources are checked separately.
            int starts23=townAudio.Starts23;
            BusStop(Valley.PlayerPos,true);
            Require(townAudio.Starts23==starts23+2,"bus air and door did not start");
            BusStop(Valley.PlayerPos,false);
            Require(townAudio.Starts23==starts23+3,"bus door did not close");
            BusStop(Valley.PlayerPos+Vector3.right*500,true);
            Require(townAudio.Starts23==starts23+3,"distant bus allocated a voice");

            Valley.RequestWeather(0,true);
            yield return OnFootAt(new Vector2(-355,-2838),new Vector2(0,-1));
            yield return Record("g_falls",6);
            yield return OnFootAt(data.stops[1].position,new Vector2(0,-1));
            yield return Record("g_pond",10);
            mute=true;
            yield return null;yield return null;
            yield return Run(.8f);
            yield return Record("m_muted",2);
            mute=false;

            File.WriteAllText(Path.Combine(TestFolder,"trace.csv"),probeTrace.ToString());
            double toUs=1e6/Stopwatch.Frequency;
            var m=mix;
            double bufferUs=1e6*m.lastLength/m.sampleRate;
            double mean=m.ticks*toUs/Math.Max(1,m.calls);
            UnityEngine.Debug.Log(FormattableString.Invariant($"AMHERST audio probe callback calls {m.calls} frames {m.lastLength} channels {m.lastChannels} rate {m.sampleRate} buffer {bufferUs:F0} us mean {mean:F0} us worst {m.worstTicks*toUs:F0} us load {100*mean/bufferUs:F1} percent over10ms {m.late} nans {m.nans}"));
            UnityEngine.Debug.Log(FormattableString.Invariant($"AMHERST audio probe main thread mean {audioMainTicks*toUs/1000/Math.Max(1,audioMainCalls):F4} ms worst {audioMainWorst*toUs/1000:F3} ms frames {audioMainCalls} over1ms {audioMainSlow} collections {GC.CollectionCount(0)}"));
            int steps=townAudio.Steps23,landings=townAudio.Landings23;
            UnityEngine.Debug.Log($"AMHERST audio probe scenes {scenes23} peak {peak23:F5} mixer only; NPC contacts {landings} pooled starts {steps}; bank {live.bank.Sounds.Length} waiting {TownSound.Bank.WaitingForOwner23.Length}");
            Require(landings>0&&steps>=landings*.95f&&steps<=landings*1.05f,"missing nearby walking contacts or step starts");
            Require(scenes23==(bikeScene23?18:17)&&m.nans==0&&peak23<.891251f,"expected 17 scenes plus any mounted scene below -1 dBFS without NaNs");
            Require(m.calls>0&&mean<=bufferUs*.1,"audio callback above 10 percent");
            Require(audioMainCalls>0&&audioMainTicks*toUs/audioMainCalls<=150,"audio main thread above 0.15 ms");

            // Exercise the production renderer with its own slots, never render live slots twice.
            var test=TownSound.Bank.Load23(Path.Combine(Application.streamingAssetsPath,"Sound"));
            test.Install75(live.bank.Cars75);test.CheckEvents23();
            var w=test.world;w.Hour=13;w.X=-399;w.Y=1590;w.Rain=.6f;w.Wet=.8f;w.District="Downtown";
            w.Kind=TownSound.EngineKind.Diesel;w.EngineOn=true;w.Rpm=1400;w.Load=.6f;w.Speed=12;
            for(int i=0;i<16;i++)w.Movers[i]=new TownSound.World.Mover{Live=true,Kind=TownSound.EngineKind.All[i%6],
                X=w.X+i*9,Y=w.Y+8,Vx=10,Rpm=1300,Load=.5f};
            var scratch=new float[2048];
            var spare=new MixBus(m.sampleRate,4207){town=test.mix};
            spare.state.master=.9f;
            for(int i=0;i<60;i++){test.Update(.016f);spare.Render(scratch,2);}
            long before=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<600;i++){Listen(.016f);TownAudioDrive(.016f);}
            long mainBytes=GC.GetAllocatedBytesForCurrentThread()-before;
            before=GC.GetAllocatedBytesForCurrentThread();
            long start=Stopwatch.GetTimestamp();
            for(int i=0;i<400;i++){test.Update(1024f/m.sampleRate);spare.Render(scratch,2);}
            double heavy=(Stopwatch.GetTimestamp()-start)*toUs/400;
            long audioBytes=GC.GetAllocatedBytesForCurrentThread()-before;
            UnityEngine.Debug.Log(FormattableString.Invariant($"AMHERST audio probe main 600 calls {mainBytes} bytes, town update and render 400 buffers {audioBytes} bytes, {heavy:F0} us per 1024 frames; four towers, thunder and shop bells passed"));
            Require(mainBytes==0&&audioBytes==0&&spare.nans==0,"town audio allocation or sample fault");
            AudioProbeEngineChecks(m.sampleRate);
            UnityEngine.Debug.Log("AMHERST audio probe passed");
        }
        void AudioProbeEngineChecks(int rate){
            var rideWas=triumphState;var bikeWas=triumphBike;
            if(triumphBike==null)triumphBike=new Bike(VehicleTables.Motorcycle,new TriumphGround{game=this},player.x,-player.y,heading);
            int starts0=mix.state.starts;
            triumphState=TriumphState.Riding;
            Listen(.016f);
            float onMounted=mix.state.engineOn;int startsMounted=mix.state.starts;float rpmMounted=mix.state.rpm;float cylMounted=mix.state.cylinders;
            Listen(.016f);
            int startsHeld=mix.state.starts;
            triumphState=TriumphState.Parked;
            Listen(.016f);
            float onParked=mix.state.engineOn;
            triumphState=TriumphState.Riding;
            Listen(.016f);
            triumphState=TriumphState.Down;
            Listen(.016f);
            float onDown=mix.state.engineOn;
            triumphState=rideWas;triumphBike=bikeWas;
            Listen(.016f);
            UnityEngine.Debug.Log(FormattableString.Invariant($"AMHERST audio probe motorcycle mount engineOn {onMounted:F0} rpm {rpmMounted:F0} cylinders {cylMounted:F0} starts {starts0}->{startsMounted} held {startsHeld} dismount engineOn {onParked:F0} crash engineOn {onDown:F0}"));
            Require(onMounted==1&&onParked==0&&onDown==0,"motorcycle engineOn mounted "+onMounted+" dismounted "+onParked+" crash "+onDown);
            Require(startsMounted==starts0+1&&startsHeld==startsMounted,"motorcycle starter counted "+(startsMounted-starts0)+" then "+(startsHeld-startsMounted));
        }
        // The most wooded dry spot on rings round a point (the tiles there must be loaded first).
        Vector2 DeepWoods(Vector2 near){
            Place(near,0);
            float best=-1;var found=near;
            for(int ring=0;ring<=6;ring++)for(int i=0;i<16;i++){
                var q=near+new Vector2(Mathf.Cos(i*.3927f),Mathf.Sin(i*.3927f))*ring*30;
                if(town.Tile(q)==null||town.Blocked(q,.5f))continue;
                float trees=Canopy(q,0);
                if(trees>best){best=trees;found=q;}
            }
            UnityEngine.Debug.Log(FormattableString.Invariant($"AMHERST audio probe woods at {found.x:F0},{found.y:F0} canopy {best:F2}"));
            return found;
        }
        // The longest nearly straight stretch of road, for full-throttle runs.
        void FindStraight(){
            float best=0;
            for(int r=0;r<data.roads.Length;r++){
                var p=data.roads[r].points;
                for(int i=0;i+1<p.Length;i++){
                    var first=(p[i+1]-p[i]).normalized;
                    float length=0;
                    int j=i;
                    while(j+1<p.Length){
                        var d=p[j+1]-p[j];
                        var off=p[j+1]-p[i];
                        if(Vector2.Dot(d.normalized,first)<.995f||Mathf.Abs(off.x*first.y-off.y*first.x)>6||data.spans.At(p[j+1])!=null)break;
                        length+=d.magnitude;j++;
                    }
                    if(length>best&&data.roads[r].name!=null&&data.roads[r].name.Length>0){best=length;probeRoad=r;probeFrom=p[i];probeDir=first;}
                }
            }
            probeLine=new List<Vector2>();
            for(float d=0;d<best;d+=6){
                var at=probeFrom+probeDir*d;
                probeLine.Add(data.LanePoint(probeRoad,at,probeDir));
            }
            UnityEngine.Debug.Log(FormattableString.Invariant($"AMHERST audio probe straight road '{data.roads[probeRoad].name}' {best:F0} m from {probeFrom.x:F0},{probeFrom.y:F0}"));
        }
        IEnumerator OnRoad(float along){
            castHeld.Clear();testThrottle=false;
            Place(data.LanePoint(probeRoad,probeFrom+probeDir*(along+8),probeDir),Heading(probeDir));
            yield return Run(2.5f);
        }
        IEnumerator OnFootAt(Vector2 at,Vector2 look){
            castHeld.Clear();testThrottle=false;
            look.Normalize();
            Place(at,Heading(look));
            yield return Settle(20);
            Vector2 stand=town.Blocked(at+look*2,.3f)?at:at+look*2;
            Place(stand,Heading(look));
            parkFloor=null;
            if(LaneNear(at-look*30,look,out var lane,out float bearing)){parked=lane;parkedHeading=bearing;}
            walking=true;cruise=hood=onFootView=false;speed=0;Pose(1);
            yield return Run(3);
        }
        void SteerKeys(){
            int nearest=0;float best=float.MaxValue;
            for(int i=0;i<probeLine.Count;i++){float d=(probeLine[i]-player).sqrMagnitude;if(d<best){best=d;nearest=i;}}
            var aim=probeLine[Mathf.Min(probeLine.Count-1,nearest+4)];
            float off=Angle(heading,Heading(aim-player));
            if(off>.015f)castHeld.Add(Key.D);else if(off<-.015f)castHeld.Add(Key.A);
        }
        IEnumerator Run(float seconds){
            float until=Time.unscaledTime+seconds;
            while(Time.unscaledTime<until){page=0;yield return null;}
        }
        IEnumerator Record(string name,float seconds,Action<float> script=null){
            var m=mix;
            m.tap=probeTap;m.tapCount=0;
            float began=Time.unscaledTime;
            m.tapping=true;
            int drawn=0;
            float peakRpm=0,peakSpeed=0;
            while(Time.unscaledTime-began<seconds){
                page=0;
                script?.Invoke(Time.unscaledTime-began);
                yield return null;
                drawn++;
                var s=m.state;
                peakRpm=Mathf.Max(peakRpm,s.rpm);peakSpeed=Mathf.Max(peakSpeed,s.speed);
                probeTrace.Append(name).Append(',').Append(m.tapCount/2).Append(',').Append(s.rpm.ToString("F0",CultureInfo.InvariantCulture))
                    .Append(',').Append(audioGear).Append(',').Append(s.speed.ToString("F1",CultureInfo.InvariantCulture))
                    .Append(',').Append(s.load.ToString("F2",CultureInfo.InvariantCulture)).Append(',').Append(s.skid.ToString("F2",CultureInfo.InvariantCulture))
                    .Append(',').Append((s.looseLeft+s.looseRight).ToString("F2",CultureInfo.InvariantCulture))
                    .Append(',').Append(Valley.Region).Append(',').Append(canopy.ToString("F2",CultureInfo.InvariantCulture)).Append('\n');
            }
            m.tapping=false;
            castHeld.Clear();
            yield return null;
            int count=m.tapCount;
            Require(count>0,"empty recording "+name);
            for(int i=0;i<count;i++)peak23=Mathf.Max(peak23,Mathf.Abs(probeTap[i]));
            scenes23++;
            using(var file=new BinaryWriter(File.Create(Path.Combine(TestFolder,name+".wav")))){
                file.Write(Encoding.ASCII.GetBytes("RIFF"));file.Write(36+count*2);file.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                file.Write(16);file.Write((short)1);file.Write((short)2);file.Write(m.sampleRate);file.Write(m.sampleRate*4);file.Write((short)4);file.Write((short)16);
                file.Write(Encoding.ASCII.GetBytes("data"));file.Write(count*2);
                for(int i=0;i<count;i++)file.Write((short)Mathf.RoundToInt(Mathf.Clamp(probeTap[i],-1,1)*32767));
            }
            UnityEngine.Debug.Log(FormattableString.Invariant($"AMHERST audio probe {name} frames {count/2} seconds {count/2f/m.sampleRate:F1} hour {Valley.Hour:F1} weather {Valley.Weather} region {Valley.Region} canopy {canopy:F2} foot {Valley.OnFoot} peak rpm {peakRpm:F0} peak speed {peakSpeed:F1} fps {drawn/Mathf.Max(.1f,Time.unscaledTime-began):F0} wall {Time.unscaledTime-began:F1} sung {m.air.sung} engineOwned {Valley.EngineOwned}"));
        }
    }
}
#endif
