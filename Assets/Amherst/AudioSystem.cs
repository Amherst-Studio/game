using System;
using System.Diagnostics;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // Main-thread side of the soundscape: reads the town and writes targets for the audio thread.
    public sealed partial class Homecoming
    {
        MixBus mix;
        TownAudio townAudio;
        int townAudioJumps,townAudioAir,townAudioArmed;
        // Per district, in Valley.District order: canopy, birds, distant traffic, voices, open wind, crickets.
        static readonly float[] soundPlaces={
            .35f,.8f,.22f,0f,1f,1f,      // rural
            .55f,.9f,.36f,0f,.6f,.85f,   // residential
            .6f,1f,.24f,0f,.55f,.9f,     // home
            .15f,.35f,1f,1f,.45f,.2f,    // downtown
            .4f,.6f,.6f,.5f,.6f,.4f,     // college
            .35f,.6f,.52f,.55f,.7f,.4f,  // campus
            .1f,.28f,1f,.22f,.85f,.25f,  // commercial
            1f,1f,.07f,0f,.38f,1f,       // woods
            .5f,.9f,.1f,0f,1f,1f};       // waterside
        readonly float[] placeNow={.55f,.9f,.36f,0f,.6f,.85f};
        float canopy,canopyClock,birdClock=1.5f,owlClock=6,gearShift,lastHour=-1;
        int audioGear=1,birdDraw,wasFoot=-1,wasRide;
        public long audioMainTicks,audioMainWorst,audioMainCalls,audioMainSlow;

        partial void AudioStart(){
            if(sound==null||AudioSettings.outputSampleRate<=0)return;
            mix=new MixBus(AudioSettings.outputSampleRate,4207);
            if(Valley.Probe("-audioProbe"))mix.silent=true;
            WarmUp(mix.sampleRate);
            sound.Attach(mix);
            UnityEngine.Debug.Log($"AMHERST audio ready: {MixBus.BusCount} buses, {AirVoice.Species} bird calls, {soundPlaces.Length/6} districts, {mix.sampleRate} Hz stereo");
            if(Valley.Has("-townsound"))townAudio=TownAudio.Begin(mix.sampleRate);
        }
        // Compile every voice now, behind the loading card, so the first audio buffers are not late.
        void WarmUp(int rate){
            var spare=new MixBus(rate,4207);
            var s=spare.state;
            s.master=1;s.engineOn=1;s.load=s.throttle=1;s.speed=20;s.rolling=1;s.looseLeft=1;s.wood=1;s.water=1;s.wet=1;s.skid=1;s.skidLoose=1;
            s.roofRain=1;s.windNoise=1;s.starts=1;s.thuds=1;s.thudStrength=1;s.wind=s.leaves=s.traffic=s.murmur=s.lap=s.falls=s.crickets=s.rain=s.rainNear=1;
            spare.chime=1;
            var buffer=new float[2048];
            for(int i=0;i<AirVoice.Species;i++){spare.air.Sing(i,.05f,0,1,.5f);spare.Render(buffer,2);}
            Listen(0);
        }
        partial void AudioDispose(){
            if(mix!=null)mix.town=null;
            if(townAudio!=null){townAudio.Dispose();townAudio=null;}
            if(sound!=null)sound.Attach(null);mix=null;
        }
        partial void AudioReset(){canopyClock=0;audioGear=1;gearShift=0;wasRide=0;if(townAudio!=null)townAudio.Reset();}
        partial void AudioImpact(in Valley.Impact impact){
            if(mix==null)return;
            mix.state.thudStrength=Mathf.Clamp(.25f+Mathf.Abs(impact.forwardSpeed)/14,0,1);
            mix.state.thuds++;
            if(townAudio!=null)townAudio.Bump(mix.state.thudStrength);
        }
        partial void AudioFootfall(int side,Vector3 position,Valley.Ground ground,float pace){
            if(townAudio==null||!townAudio.Live)return;
            if(TriumphRiding)return;
            if(m10State==M10.Land||m10State==M10.Roll||m10State==M10.Stagger)return;
            townAudio.Footfall(side,ground,pace,canopy>.45f||ground==Valley.Ground.Forest);
        }
        partial void AudioLate(float dt){
            if(mix==null)return;
            long began=Stopwatch.GetTimestamp();
            try{Listen(dt);TownAudioDrive(dt);}
            catch{
                // Fall back to the original sound rather than leave the last values ringing.
                if(mix!=null)mix.town=null;
                if(townAudio!=null){townAudio.Dispose();townAudio=null;}
                if(sound!=null)sound.Attach(null);
                mix=null;throw;
            }
            long spent=Stopwatch.GetTimestamp()-began;
            audioMainTicks+=spent;audioMainCalls++;if(spent>audioMainWorst)audioMainWorst=spent;
            if(spent>Stopwatch.Frequency/1000)audioMainSlow++;
        }
        void TownAudioDrive(float dt){
            if(townAudio==null||mix==null||!townAudio.Ready(mix))return;
            var s=mix.state;
            s.wind=s.leaves=s.traffic=s.murmur=s.lap=s.falls=s.rain=s.rainNear=s.crickets=0;
            if(hornVoice!=null)hornVoice.enabled=false;
            if(townAudioArmed==0){townAudioArmed=1;townAudioJumps=m10Jumps;townAudioAir=m10State==M10.Air?1:0;}
            bool trees=canopy>.45f;
            bool afoot=Valley.OnFoot&&!TriumphRiding;
            if(m10Jumps!=townAudioJumps){townAudioJumps=m10Jumps;if(afoot)townAudio.Jump(Valley.OnSurface,trees);}
            bool air=m10State==M10.Air;
            if(townAudioAir!=0&&!air&&afoot)townAudio.Land(Valley.OnSurface,trees);
            townAudioAir=air?1:0;
            if(!Valley.Paused&&Rag10On&&!walking&&!inspecting&&Tap(UnityEngine.InputSystem.Key.E))townAudio.OwnHorn();
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];if(c==null)continue;
                townAudio.WatchHorn(TownAudioId(c,i),c.hornIn);
            }
            // TownAudio.Late and EngineKind.For know "motorcycle"; keep a car name only when not on the bike.
            if(TriumphRiding&&triumphBike!=null&&triumphBike.Box!=null)
                townAudio.Late(dt,"motorcycle",false,canopy,crash8ScrapeWait>0?1f:0f,triumphBike.Box.Rpm,Mathf.Clamp01(triumphBike.Box.Demand),triumphBike.Speed);
            else townAudio.Late(dt,touring?"coupe":"roadster",touring,canopy,crash8ScrapeWait>0?1f:0f);
        }
        int TownAudioId(Neighbor c,int i){
            if(Valley.CarsOwned)return c.uid;
            for(int k=0;k<Valley.CarCount;k++)if((Valley.Cars[k].map-c.lane).sqrMagnitude<.25f)return Valley.Cars[k].id;
            return i;
        }
        static float Span(float x,float from,float to)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,x));
        void Listen(float dt){
            var s=mix.state;
            s.master=Valley.Muted?0:.9f;
            bool riding=TriumphRiding&&triumphBike!=null&&triumphBike.Box!=null;
            bool foot=Valley.OnFoot&&!riding;
            float v=riding?triumphBike.Speed:foot?0:Mathf.Abs(Valley.Speed);
            // Engine
            if(riding){
                if(wasRide==0)s.starts++;
                wasRide=1;wasFoot=1;
                s.engineOn=1;
                s.cylinders=TownSound.EngineKind.For(triumphBike.T.Name).Fire.Length;
                s.rpm=triumphBike.Box.Rpm;
                s.load=Mathf.Clamp01(triumphBike.Box.Demand);
                s.throttle=Mathf.Clamp01(triumphBike.Throttle);
                audioGear=triumphBike.Box.Gear;
            }else{
                wasRide=0;
                if(wasFoot==1&&!foot)s.starts++;
                wasFoot=foot?1:0;
                s.engineOn=foot?0:1;
                s.cylinders=touring?6:8;
                float pedal=Mathf.Clamp01(Mathf.Abs(Valley.Throttle));
                if(Valley.EngineOwned){
                    s.rpm=Valley.Rpm;s.load=Mathf.Clamp01(Valley.Load);s.throttle=pedal;
                }else Gearbox(v,pedal,dt,foot);
            }
            // Tyres
            float looseL=0,looseR=0,wood=0,water=0,slip=0,slipLoose=0;
            bool rolling=!foot;
            if(riding){
                for(int i=0;i<2;i++){
                    var w=triumphBike.Wheels[i];
                    bool loose=w.Surface==Ground.Gravel||w.Surface==Ground.Grass||w.Surface==Ground.Sand;
                    if(loose){looseL+=.5f;looseR+=.5f;}
                    if(w.Grounded){
                        float over=Mathf.Max(Mathf.Abs(w.SlipY)-.17f,Mathf.Abs(w.SlipX)-.3f);
                        float amount=Mathf.Clamp01(over*3.2f)*Mathf.Clamp01((v-2)/4);
                        if(loose)slipLoose=Mathf.Max(slipLoose,amount);else slip=Mathf.Max(slip,amount);
                    }
                }
            }else for(int i=0;i<4;i++){
                var ground=Valley.Motoring?Valley.WheelSurface[i]:Valley.OnSurface;
                bool loose=ground==Valley.Ground.Grass||ground==Valley.Ground.Dirt||ground==Valley.Ground.Sand||ground==Valley.Ground.Forest;
                bool leftSide=(i&1)==1;
                if(loose){if(leftSide)looseL+=.5f;else looseR+=.5f;}
                if(ground==Valley.Ground.Wood)wood+=.25f;
                if(ground==Valley.Ground.Water)water+=.25f;
                if(Valley.Motoring&&Valley.WheelGrounded[i]){
                    float over=Mathf.Max(Mathf.Abs(Valley.WheelSlipSide[i])-.17f,Mathf.Abs(Valley.WheelSlipForward[i])-.3f);
                    float amount=Mathf.Clamp01(over*3.2f)*Mathf.Clamp01((v-2)/4);
                    if(loose)slipLoose=Mathf.Max(slipLoose,amount);else slip=Mathf.Max(slip,amount);
                }
            }
            s.speed=v;s.rolling=rolling?1:0;
            s.looseLeft=looseL;s.looseRight=looseR;s.hardLeft=1-looseL;s.hardRight=1-looseR;
            s.wood=wood;s.water=water;s.skid=slip;s.skidLoose=slipLoose;
            s.wet=foot?0:Mathf.Clamp01(Valley.Wet);
            s.openTop=riding||!touring?1:0;
            float windy=Mathf.Clamp01(v/42);
            s.windNoise=windy*windy*(!riding&&Valley.FirstPerson&&touring?.6f:1);
            float rainNow=Mathf.Clamp01(Valley.Rain);
            s.roofRain=foot||riding?0:rainNow;

            // Place
            canopyClock-=Valley.RealDt;
            if(canopyClock<=0){canopyClock=.5f;canopy=Canopy(Valley.PlayerMap,canopy);}
            int region=Mathf.Clamp((int)Valley.Region,0,8)*6;
            float blend=1-Mathf.Exp(-Valley.RealDt/1.5f);
            // Thick trees around a quiet spot turn it into woods whatever the district says.
            float wooded=Span(canopy,.4f,.75f);
            var region0=(Valley.District)(region/6);
            if(region0!=Valley.District.Rural&&region0!=Valley.District.Residential)wooded*=.35f;
            bool snap=lastHour<0||Mathf.Abs(Valley.Hour-lastHour)>.5f;
            lastHour=Valley.Hour;
            for(int i=0;i<6;i++){
                float want=Mathf.Lerp(soundPlaces[region+i],soundPlaces[7*6+i],wooded);
                if(i==0)want=Mathf.Max(want*.7f,canopy);
                placeNow[i]=snap?want:Mathf.Lerp(placeNow[i],want,blend);
            }
            float hour=Mathf.Repeat(Valley.Hour,24);
            float day=Span(hour,6.5f,8)*(1-Span(hour,17,19.5f));
            float dawn=Span(hour,4.6f,5.6f)*(1-Span(hour,7,8.5f));
            float evening=Span(hour,17,18.5f)*(1-Span(hour,19,20.3f));
            float crickets=hour>=12?Span(hour,17.3f,19.8f)*(1-.65f*Span(hour,21,24)):.35f*(1-Span(hour,3.8f,5.8f));
            float night=Mathf.Clamp01(Valley.Night);
            float wet=1-.8f*rainNow,fog=Valley.Weather==3?.45f:1;

            float breeze=new Vector2(Valley.Wind.x,Valley.Wind.z).magnitude;
            s.gust=Valley.Gust;
            s.wind=Mathf.Clamp(breeze/4.5f,.12f,1.3f)*(.35f+.65f*placeNow[4])*(1-.45f*night);
            s.leaves=placeNow[0]*Mathf.Clamp(breeze/3.5f,.15f,1.25f)*(1-.55f*night);
            float hum=placeNow[2]*(.4f+.6f*Span(hour,5.5f,8)*(1-.75f*Span(hour,18,23)));
            // The quiet of the night keeps a far road going.
            s.traffic=Mathf.Max(hum,.2f*night)*(1+.3f*rainNow);
            s.murmur=placeNow[3]*Span(hour,8,11)*(1-.9f*Span(hour,18,22))*(1-.75f*rainNow);
            s.crickets=crickets*placeNow[5]*(1-.9f*rainNow);
            s.cricketCount=Mathf.RoundToInt(Mathf.Lerp(3,7,Valley.Quality));
            s.rain=rainNow;s.rainNear=rainNow*(foot||riding?1:.25f);

            // Water
            var ear=Valley.CamPos;
            var right=Valley.Cam!=null?Valley.Cam.transform.right:Vector3.right;
            var pond=data.stops[1].position;
            float pondFar=Vector2.Distance(Valley.PlayerMap,pond);
            float shore=1-Span(pondFar,35,100);
            if(Valley.Region==Valley.District.Waterside)shore=Mathf.Max(shore,.55f);
            s.lap=shore;s.lapPan=shore>0?Side(right,ear,new Vector3(pond.x,ear.y,-pond.y))*.6f:0;
            float falls=1-Span(Vector2.Distance(Valley.PlayerMap,new Vector2(-355,-2857)),21,114);
            s.falls=falls;s.fallsPan=falls>0?Side(right,ear,new Vector3(-355,ear.y,2857))*.8f:0;

            // Indoors or out: the open GT lets the world in, the coupe shuts it away.
            float quiet=1-.45f*Mathf.Clamp01(v/25);
            if(foot||riding){s.air=1;s.cutoff=15000;}
            else if(touring){s.air=(Valley.FirstPerson?.42f:.55f)*quiet;s.cutoff=Valley.FirstPerson?1700:3200;}
            else {s.air=.75f*quiet;s.cutoff=8000;}

            Birdsong(dt,right,hour,day,dawn,evening,night,wet*fog,shore);
        }
        static float Side(Vector3 right,Vector3 ear,Vector3 at){
            var d=at-ear;d.y=0;
            float far=d.magnitude;
            return far<.5f?0:Vector3.Dot(d/far,right);
        }
        // Fraction of forest in the land raster on two rings round the player.
        float Canopy(Vector2 at,float previous){
            if(town==null)return previous;
            int known=0,trees=0;
            for(int i=0;i<16;i++){
                float a=i*.7853982f+(i>7?.39f:0),reach=i>7?48:18;
                var q=at+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*reach;
                var tile=town.Tile(q);
                if(tile==null)continue;
                Color32 c=tile.At(q);
                if(c.a==255)continue;
                known++;
                if(c.a>=9&&c.a<=13)trees++;
            }
            return known<6?previous:(float)trees/known;
        }
        // An estimate of gears and revs for as long as the real gearbox is not there.
        void Gearbox(float v,float pedal,float dt,bool foot){
            var s=mix.state;
            bool reverse=Valley.Speed<-.4f;
            if(Valley.Braking)pedal=0;
            if(foot){audioGear=1;gearShift=0;s.rpm=850;s.load=s.throttle=0;return;}
            float top=reverse?11:audioGear==1?13:audioGear==2?21:audioGear==3?30:audioGear==4?40:54;
            float geared=v/top*6200;
            gearShift=Mathf.Max(0,gearShift-dt);
            if(reverse)audioGear=1;
            else if(gearShift<=0&&dt>0){
                if(audioGear<5&&geared>Mathf.Lerp(2900,5700,pedal)){audioGear++;gearShift=.28f;}
                else if(audioGear>1&&geared<Mathf.Lerp(1500,2300,pedal)){audioGear--;gearShift=.2f;}
            }
            top=reverse?11:audioGear==1?13:audioGear==2?21:audioGear==3?30:audioGear==4?40:54;
            geared=v/top*6200;
            // Clutch slip from a standstill lets the engine rev ahead of the wheels.
            float free=850+pedal*1900*(1-Mathf.Clamp01(v/9));
            s.rpm=Mathf.Clamp(Mathf.Max(geared,free),850,6800);
            s.load=gearShift>0?pedal*.2f:pedal;s.throttle=gearShift>0?0:pedal;
        }
        float Draw01(int salt)=>Valley.Hash01(birdDraw,salt);
        void Birdsong(float dt,Vector3 right,float hour,float day,float dawn,float evening,float night,float damp,float shore){
            if(dt<=0)return;
            float habitat=placeNow[1];
            // Calls per second: a chorus at dawn, steady by day, thinning at dusk, silent at night.
            float rate=(dawn*1.7f+day*.5f*(1-dawn)+evening*.3f)*habitat*damp*Mathf.Lerp(.55f,1,Valley.Quality);
            birdClock-=dt*rate;
            if(birdClock<=0){
                birdDraw++;
                birdClock=-Mathf.Log(1-Draw01(1)*.95f)*.8f+.2f;
                float woods=placeNow[0],town0=placeNow[2];
                float a=Draw01(2);
                int kind=a<.19f?0:a<.34f?1:a<.53f?2:a<.63f?3:a<.74f?4:a<.83f?5:a<.91f?6:7;
                if(kind==7&&shore<.2f)kind=2;
                if(kind==6&&woods<.55f)kind=0;
                if(kind==3&&town0>.7f)kind=4;
                if(dawn>.5f&&kind==5&&Draw01(7)<.7f)kind=2;
                Sing(kind,right,1);
            }
            if(night>.7f){
                owlClock-=dt*placeNow[0]*damp;
                if(owlClock<=0){birdDraw++;owlClock=14+22*Draw01(3);if(placeNow[0]>.55f)Sing(8,right,.8f);}
            }
        }
        void Sing(int kind,Vector3 right,float gain){
            float a=Draw01(4)*6.2831853f,distance=Draw01(5);
            float pan=Vector3.Dot(new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)),right)*.92f;
            float level=kind==4?.052f:kind==8?.062f:kind==6?.11f:kind==5?.05f:.058f;
            float bird=townAudio!=null&&townAudio.Live?.5f:1f;
            mix.air.Sing(kind,gain*level*bird*(1-.72f*distance),pan,.96f+.08f*Draw01(6),distance);
        }
    }
}
