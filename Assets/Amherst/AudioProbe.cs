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
            Require(live.bank.Sounds.Length==TownSound.Bank.Expected23,"incomplete town bank");
            Require(TownSound.EngineKind.For(TownAudio.Vehicle23(Cars18.BoxTruck))==TownSound.EngineKind.Diesel&&
                TownSound.EngineKind.For(TownAudio.Vehicle23(Cars18.Ambulance))==TownSound.EngineKind.Diesel&&
                TownSound.EngineKind.For("bus")==TownSound.EngineKind.Diesel&&TownSound.EngineKind.For("tractor")==TownSound.EngineKind.Diesel&&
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

            // The other car, then an engine start, a bump and the UI chime.
            SelectVehicle(false);
            yield return OnRoad(0);
            yield return Record("j_gt",7,t=>{castHeld.Clear();if(t<6){castHeld.Add(Key.W);SteerKeys();}});
            SelectVehicle(true);
            yield return OnFootAt(new Vector2(-399,1590),new Vector2(0,-1));
            int done=0;
            yield return Record("k_start",5,t=>{
                if(done==0&&t>.5f){done=1;Place(data.LanePoint(probeRoad,probeFrom+probeDir*8,probeDir),Heading(probeDir));}
                else if(done==1&&t>2.5f){done=2;AudioImpact(new Valley.Impact{forwardSpeed=8});}
                else if(done==2&&t>3.5f){done=3;mix.chime++;}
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
            test.CheckEvents23();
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
        // Old partial rule, kept here so 6 and 8 can be hashed against the formula from before the twin fix.
        static void AudioProbeOldEngine(int rate,AudioState s,int seed,float[] left,float[] right,int frames){
            const int Partials=32,Block=64;
            var noise=new Noise(seed);
            var amp=new float[Partials+1];var step=new float[Partials+1];var colour=new float[Partials+1];
            for(int k=1;k<=Partials;k++)colour[k]=.35f+.65f*Valley.Hash01(k,seed);
            float phase=0,rpm=850,load=0,throttle=0,on=0,time=0,exhaust=0,exhaust2=0,level=0,intakeGain=0,exhaustGain=0;
            Svf intake=default;int startsSeen=0;float starter=9,starterPhase=0;
            for(int at=0;at<frames;at+=Block){
                int n=Math.Min(Block,frames-at);
                float dt=(float)n/rate;
                if(s.starts!=startsSeen){startsSeen=s.starts;starter=0;}
                float fast=1-(float)Math.Exp(-dt/.045f),slow=1-(float)Math.Exp(-dt/.09f);
                float wantedOn=starter<.4f?0:s.engineOn;
                rpm+=(Math.Max(600,s.rpm)-rpm)*fast;
                load+=(s.load-load)*slow;throttle+=(s.throttle-throttle)*slow;
                on+=(wantedOn-on)*(1-(float)Math.Exp(-dt/(wantedOn>on?.08f:.14f)));
                time+=dt;
                bool audible=on>.001f||level>.0001f;
                if(starter<.5f){
                    for(int i=0;i<n;i++){
                        starter+=1f/rate;starterPhase+=165f/rate;
                        float e=Math.Min(1,starter*40)*Math.Max(0,Math.Min(1,(.5f-starter)*12));
                        float churn=.6f+.4f*Dsp.Sin(starter*11);
                        float v=e*churn*(.035f*Dsp.Sin(starterPhase)+.018f*Dsp.Sin(starterPhase*3.02f)+.012f*noise.White());
                        left[at+i]+=v;right[at+i]+=v;
                    }
                }
                if(!audible){level=0;continue;}
                float idle=Math.Max(0,Math.Min(1,(1500-rpm)/600));
                float wobble=1+idle*(.017f*Dsp.Sin(time*1.35f)+.006f*noise.White());
                float turn=rpm*wobble/120f;
                int fire=(int)s.cylinders;
                float bright=.3f+.7f*load;
                float cut=380+1500*load+rpm*.14f;
                float f1=fire==8?170:135,f2=fire==8?620:470;
                float sum=0;
                for(int k=1;k<=Partials;k++){
                    float hz=k*turn,a;
                    if(k==fire)a=1;
                    else if(k==fire*2)a=.6f*bright;
                    else if(k==fire*3)a=.34f*bright*bright;
                    else if(k==fire*4)a=.2f*bright*bright;
                    else if(k==fire/2)a=.30f+.12f*idle;
                    else if(k%(fire/2)==0)a=.16f*bright;
                    else if(k%2==0)a=(.09f+.07f*idle)*colour[k];
                    else a=(.035f+.07f*idle)*colour[k];
                    float d1=(hz-f1)/90,d2=(hz-f2)/230,x=hz/cut;
                    a*=(1+1.1f/(1+d1*d1*d1*d1)+.8f/(1+d2*d2*d2*d2))/(1+x*x);
                    a*=Math.Min(1,hz/45f);
                    if(hz>rate*.4f)a=0;
                    step[k]=(a-amp[k])/n;
                    sum+=a*a;
                }
                float target=on*(.064f+.075f*load+.030f*Math.Min(1,rpm/5000))/(float)Math.Sqrt(Math.Max(.6f,sum*.5f));
                float levelStep=(target-level)/n;
                float exhaustTo=on*(.05f+.13f*load),intakeTo=on*.16f*throttle*throttle*Math.Min(1,rpm/3500);
                float exhaustStep=(exhaustTo-exhaustGain)/n,intakeStep=(intakeTo-intakeGain)/n;
                float a1=Dsp.Coef(260+rpm*.22f+600*load,rate);
                intake.Set(320+rpm*.26f,1.4f,rate);
                float advance=turn/rate;
                for(int i=0;i<n;i++){
                    phase+=advance;if(phase>=1)phase-=1;
                    level+=levelStep;exhaustGain+=exhaustStep;intakeGain+=intakeStep;
                    float v=0;
                    for(int k=1;k<=Partials;k++){
                        amp[k]+=step[k];
                        if(amp[k]>.004f)v+=amp[k]*Dsp.Sin(k*phase);
                    }
                    float pulse=Math.Max(0,Dsp.Sin(fire*phase));pulse*=pulse;pulse*=pulse;
                    float white=noise.White();
                    exhaust+=(white-exhaust)*a1;exhaust2+=(exhaust-exhaust2)*a1;
                    float rasp=exhaust2*(.3f+1.7f*pulse)*exhaustGain;
                    float suck=intake.Band(noise.White())*intakeGain;
                    float tone=v*level;
                    left[at+i]+=tone+rasp+suck*1.12f;
                    right[at+i]+=tone+rasp*.92f+suck*.82f;
                }
            }
        }
        static void AudioProbeNewEngine(int rate,AudioState s,int seed,float[] left,float[] right,int frames){
            var voice=new EngineVoice(rate,s,seed);
            const int Block=64;
            var l=new float[Block];var r=new float[Block];
            for(int at=0;at<frames;at+=Block){
                int n=Math.Min(Block,frames-at);
                Array.Clear(l,0,n);Array.Clear(r,0,n);
                voice.Render(l,r,n);
                Array.Copy(l,0,left,at,n);Array.Copy(r,0,right,at,n);
            }
        }
        static uint AudioProbeHash(float[] left,float[] right,int frames){
            uint h=2166136261;
            for(int i=0;i<frames;i++){
                h=(h^(uint)BitConverter.ToInt32(BitConverter.GetBytes(left[i]),0))*16777619;
                h=(h^(uint)BitConverter.ToInt32(BitConverter.GetBytes(right[i]),0))*16777619;
            }
            return h;
        }
        static float AudioProbeGoertzel(float[] x,int n,float hz,int rate){
            float w=2*(float)Math.PI*hz/rate,coeff=2*(float)Math.Cos(w),s1=0,s2=0;
            for(int i=0;i<n;i++){float s0=x[i]+coeff*s1-s2;s2=s1;s1=s0;}
            return s1*s1+s2*s2-coeff*s1*s2;
        }
        void AudioProbeEngineChecks(int rate){
            const int seed=4207;float rpmHold=3000,loadHold=.55f,throttleHold=.55f;
            int frames=rate*2;
            var nowL=new float[frames];var nowR=new float[frames];var oldL=new float[frames];var oldR=new float[frames];
            foreach(int cyl in new[]{6,8}){
                var state=new AudioState{master=1,engineOn=1,rpm=rpmHold,load=loadHold,throttle=throttleHold,cylinders=cyl};
                Array.Clear(nowL,0,frames);Array.Clear(nowR,0,frames);Array.Clear(oldL,0,frames);Array.Clear(oldR,0,frames);
                AudioProbeNewEngine(rate,state,seed,nowL,nowR,frames);
                var oldState=new AudioState{master=1,engineOn=1,rpm=rpmHold,load=loadHold,throttle=throttleHold,cylinders=cyl};
                AudioProbeOldEngine(rate,oldState,seed,oldL,oldR,frames);
                uint now=AudioProbeHash(nowL,nowR,frames),was=AudioProbeHash(oldL,oldR,frames);
                UnityEngine.Debug.Log(FormattableString.Invariant($"AMHERST audio probe cylinders {cyl} rpm {rpmHold:F0} load {loadHold:F2} seed {seed} frames {frames} hash {now:X8} old {was:X8} same {now==was}"));
                Require(now==was,"engine hash changed for "+cyl+" cylinders");
            }
            int bikeCyl=TownSound.EngineKind.For(VehicleTables.Motorcycle.Name).Fire.Length;
            foreach(float rpm in new[]{1500f,4000f,7000f}){
                var state=new AudioState{master=1,engineOn=1,rpm=rpm,load=loadHold,throttle=throttleHold,cylinders=bikeCyl};
                Array.Clear(nowL,0,frames);Array.Clear(nowR,0,frames);
                // Let the voice settle on the asked rpm, then take the two seconds that are hashed and measured.
                var warm=new EngineVoice(rate,state,seed);
                var skipL=new float[MixBus.Block];var skipR=new float[MixBus.Block];
                for(int t=0;t<rate/2;t+=MixBus.Block){Array.Clear(skipL,0,MixBus.Block);Array.Clear(skipR,0,MixBus.Block);warm.Render(skipL,skipR,MixBus.Block);}
                const int Block=64;
                var l=new float[Block];var r=new float[Block];
                for(int at=0;at<frames;at+=Block){
                    int n=Math.Min(Block,frames-at);
                    Array.Clear(l,0,n);Array.Clear(r,0,n);
                    warm.Render(l,r,n);
                    Array.Copy(l,0,nowL,at,n);Array.Copy(r,0,nowR,at,n);
                }
                double sq=0;float peak=0;int nans=0,over=0;
                for(int i=0;i<frames;i++){
                    float a=nowL[i],b=nowR[i];
                    if(float.IsNaN(a)||float.IsNaN(b)||float.IsInfinity(a)||float.IsInfinity(b))nans++;
                    float m=Math.Max(Math.Abs(a),Math.Abs(b));if(m>peak)peak=m;if(m>1)over++;
                    sq+=a*a+b*b;
                }
                float rms=(float)Math.Sqrt(sq/(frames*2));
                float fireHz=rpm/120f*bikeCyl,bestHz=0,bestPow=-1;
                float cam=rpm/120f;
                for(int k=1;k<=32;k++){
                    float hz=k*cam;if(hz>rate*.4f)break;
                    float p=AudioProbeGoertzel(nowL,frames,hz,rate);
                    if(p>bestPow){bestPow=p;bestHz=hz;}
                }
                float err=fireHz>0?Math.Abs(bestHz-fireHz)/fireHz:1;
                UnityEngine.Debug.Log(FormattableString.Invariant($"AMHERST audio probe motorcycle rpm {rpm:F0} cylinders {bikeCyl} fire {fireHz:F2} Hz strongest {bestHz:F2} Hz err {100*err:F2} percent rms {rms:F4} peak {peak:F4} nans {nans} over1 {over}"));
                Require(nans==0&&over==0&&peak<=1,"motorcycle engine sample fault at "+rpm+" rpm");
                Require(rms>=.02f&&rms<=.25f,"motorcycle rms "+rms+" at "+rpm+" rpm");
                Require(err<=.03f,"motorcycle strongest partial "+bestHz+" Hz, firing "+fireHz+" Hz at "+rpm+" rpm");
            }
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
