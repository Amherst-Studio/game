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
        // Bird habitat by district. The bank owns every ambient bed.
        static readonly float[] soundPlaces={
            // canopy, birds, traffic
            .35f,.8f,.22f,     // rural
            .55f,.9f,.36f,     // residential
            .6f,1f,.24f,       // home
            .15f,.35f,1f,      // downtown
            .4f,.6f,.6f,       // college
            .35f,.6f,.52f,     // campus
            .1f,.28f,1f,       // commercial
            1f,1f,.07f,        // woods
            .5f,.9f,.1f};      // waterside
        readonly float[] placeNow={.55f,.9f,.36f};
        float canopy,canopyClock,birdClock=1.5f,owlClock=6,lastHour=-1;
        int birdDraw;
#if AMHERST_TESTS
        float gearShift;
        int audioGear=1,wasFoot=-1,wasRide;
#endif
        public long audioMainTicks,audioMainWorst,audioMainCalls,audioMainSlow;

        partial void AudioStart(){
            if(coop16ServerOn||sound==null||AudioSettings.outputSampleRate<=0)return;
            mix=new MixBus(AudioSettings.outputSampleRate,4207);
#if AMHERST_TESTS
            if(Valley.Probe("-audioProbe"))mix.silent=true;
#endif
            WarmUp(mix.sampleRate);
            sound.Attach(mix);
            townAudio=TownAudio.Begin();
            Begin80();
        }
        // Compile every voice now, behind the loading card, so the first audio buffers are not late.
        void WarmUp(int rate){
            var spare=new MixBus(rate,4207);
            spare.state.master=1;spare.town=new TownSound.Mixer();
            var buffer=new float[2048];
            for(int i=0;i<AirVoice.Species;i++){spare.air.Sing(i,.05f,0,1,.5f);spare.Render(buffer,2);}
            Listen(0);
        }
        partial void AudioDispose(){
            End80();
            if(mix!=null)mix.town=null;
            if(townAudio!=null){townAudio.Dispose();townAudio=null;}
            if(sound!=null)sound.Attach(null);mix=null;
        }
        partial void AudioReset(){
            canopyClock=0;townAudioArmed=0;townAudio?.Reset();
            pressure83=0;contact83=mark83=grounded75=0;cycleBrake83=bikeOn83=false;
#if AMHERST_TESTS
            audioGear=1;gearShift=0;wasRide=0;
#endif
        }
        bool cycleBrake83,bikeOn83;
        readonly bool[] nearBike122=new bool[Net16.Net16Session.MaxPeers];
        int contact83;
        float pressure83;
        partial void AudioImpact(in Valley.Impact impact){
            if(mix==null)return;
            mix.state.thudStrength=Mathf.Clamp(.25f+Mathf.Abs(impact.forwardSpeed)/14,0,1);
            mix.state.thuds++;
            if(townAudio!=null&&townAudio.Live)
                townAudio.Director23.Impact83(Mathf.Abs(impact.forwardSpeed),impact.bridge?3:contact83);
        }
        // The hull against a dock or the bank: heard, not felt.
        internal void Lake27Thud(float speed)=>townAudio?.Bump(Mathf.Clamp(speed*.08f,.05f,.5f));
        partial void AudioFootfall(int side,Vector3 position,Valley.Ground ground,float pace){
            if(townAudio==null||!townAudio.Live)return;
            if(Lake27Mounted)return;
            if(m10State==M10.Land||m10State==M10.Roll||m10State==M10.Stagger)return;
            if(Swim21Swimming)return;
            if(Swim21Immersion()>.08f){LifeFx82("fx.stream82",position,.48f*Weight134Noise);return;}
            if(ground==Valley.Ground.Wood){LifeFx82("fx.dock82",position,.38f*Weight134Noise);return;}
            if(Surface80(ground,position,pace>.5f,.8f*Weight134Noise))return;
            townAudio.Footfall(side,ground,pace,canopy>.45f||ground==Valley.Ground.Forest,Weight134Noise);
        }
        partial void AudioLate(float dt){
            World80(dt);
            if(mix==null)return;
            long began;
            try{
                if(!townAudio.Ready(mix))return;
                began=Stopwatch.GetTimestamp();
                Listen(dt);TownAudioDrive(dt);
            }
            catch{
                // Detach both the mixer and positional voices on a fault.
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
            townAudio.Level23(mix.silent||Valley.Muted,1-.9f*Switch30Wind);
            if(dt>0&&folkReady&&Valley.WalkerCount>0)Footsteps23();
            if(townAudioArmed==0){townAudioArmed=1;townAudioJumps=m10Jumps;townAudioAir=m10State==M10.Air?1:0;}
            bool trees=canopy>.45f;
            bool afoot=Valley.OnFoot&&!Lake27Mounted;
            if(m10Jumps!=townAudioJumps){townAudioJumps=m10Jumps;if(afoot)townAudio.Jump(Valley.OnSurface,trees);}
            bool air=m10State==M10.Air;
            if(townAudioAir!=0&&!air&&afoot)townAudio.Land(Valley.OnSurface,trees);
            townAudioAir=air?1:0;

            townAudio.BeginMovers23();
            bool skid83=Bike29Riding&&Bike29RearBrake&&Mathf.Abs(Bike29Core.U)>2;
            if(skid83&&!cycleBrake83)townAudio.Director23.Once83("cars/d83cycle1",player.x,player.y,.4f,1,0);
            cycleBrake83=skid83;
            if(bikeOn83!=TriumphRiding)townAudio.Director23.Once83(TriumphRiding?"cars/d83stand0":"cars/d83stand1",player.x,player.y,.4f,-3,0);
            bikeOn83=TriumphRiding;
            if(coop16On)for(int id=0;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(g==null||!g.here||!g.heard||id==Coop16Me||(g.flags&(F16Walking|F16Riding))!=0){nearBike122[id]=false;continue;}
                float distance122=(g.map-player).sqrMagnitude;
                if((g.flags&F16Triumph)==0||distance122>16*16)nearBike122[id]=false;
                else if(distance122<9*9&&!nearBike122[id]){
                    nearBike122[id]=true;
                    if(Mathf.Abs(g.speed)>3)LifeFx82(Bike29Peer(g)?"fx.cycle82":"fx.motor82",data.World(g.map,.4f),.25f);
                }
                if(Bike29Peer(g))continue;
                var peer=new Valley.Car{id=-2-id,map=g.map,speed=g.speed,heading=g.heading,braking=(g.flags&F16Braking)!=0};
                townAudio.Traffic(peer,dt,PeerVehicle23(g),(g.flags&F16Horn)!=0);
            }
            for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                if(c==null||!c.on||Wreck31Dead(Wreck31Police(i))||Collide16Wrecked(i))continue;
                var patrol83=new Valley.Car{id=-100-i,map=c.map,speed=c.speed,heading=Heading(c.forward)};
                townAudio.Traffic(patrol83,dt,"police",false);
            }
            if(crash8ScrapeWait<=0)pressure83=Mathf.MoveTowards(pressure83,0,dt*6);
            string vehicle=DriverVehicle23();
            if(TriumphRiding&&triumphBike!=null&&triumphBike.Box!=null)
                townAudio.Late(dt,"motorcycle",false,canopy,pressure83,triumphBike.Box.Rpm,Mathf.Clamp01(triumphBike.Box.Demand),triumphBike.Speed);
            // The outboard: a small single-lever motor, the scooter's sound in the game's bank.
            else if(lake27Riding)townAudio.Late(dt,"scooter",false,canopy,0f,Lake27Rpm,Lake27Load,Mathf.Abs(Lake27Speed));
            else townAudio.Late(dt,vehicle,vehicle!="roadster",canopy,pressure83);
        }
        internal TownSound.Ground Under83(Vector2 location){
            return Drive10Under(new Vector3(location.x,0,-location.y),false) switch{
                Drive10Surface.Gravel=>TownSound.Ground.Gravel,Drive10Surface.Grass=>TownSound.Ground.Grass,
                Drive10Surface.Sand or Drive10Surface.Mud=>TownSound.Ground.Dirt,_=>TownSound.Ground.Asphalt};
        }
        readonly float[] travel75=new float[4];
        int grounded75,mark83;
        internal void Wheels75(TownSound.World w,bool bike,float dt){
            w.Drop83=0;
            w.Gear75=TriumphRiding&&triumphBike!=null?triumphBike.Box.Gear:Valley.Gear;w.Speech75=Score17Talk||Voice76.Duck80;w.Travel75=0;
            w.Flats75=Wreck31Current?.Flats??0;
            w.Indicator=!walking&&(lampTurn!=0||lampHazards);
            w.Water75=Valley.OnSurface==Valley.Ground.Water;
            w.Load75=1;
            w.Lock83=w.Spin83=w.Abs83=0;
            townAudio.Director23.Partner83=contact83;
            w.Roof83=!walking&&car.up.y<-.35f;
            w.Side83=!walking&&Mathf.Abs(car.up.y)<.55f;
            if(rooms19Room!=null)w.Ear=TownSound.Ear.Room;
            if(bike&&TriumphRiding&&triumphBike!=null){
                var front75=triumphBike.Wheels[0];var rear75=triumphBike.Wheels[1];
                w.Grounded=front75.Grounded||rear75.Grounded;
                w.SlipFront=front75.Grounded?Mathf.InverseLerp(1,7,front75.Slide):0;
                w.SlipRear=rear75.Grounded?Mathf.InverseLerp(1,7,rear75.Slide):0;
                w.GroundLeft=w.GroundRight=rear75.Surface switch{
                    Ground.Gravel=>TownSound.Ground.Gravel,Ground.Grass=>TownSound.Ground.Grass,
                    Ground.Sand or Ground.Mud=>TownSound.Ground.Dirt,_=>TownSound.Ground.Asphalt};
            }
            w.Wipers=!walking&&Valley.FirstPerson&&Valley.Rain>.14f;
            w.Brake75=!walking&&(I1Held(Cmd.JumpBrake)||handbrakeInput);
            var build=walking?null:Upgrades20Current;
            w.Tune75=build?.engine??0;
            w.Boost75=w.Kind==TownSound.EngineKind.Rally75?1:build?.turbo??0;
            w.Burn75=walking?0:Burnout20Squeal;
            if(w.Kind==null||bike||!Drive10On||!drive10Ready){grounded75=0;return;}
            w.Idle=Gears.idle;w.Redline=Gears.redline;
            float load=0;int mask=0,touch83=0;
            w.SlipFront=w.SlipRear=0;
            for(int i=0;i<4;i++){
                ref var tire=ref drive10Wheels[i];if(!tire.grounded)continue;
                mask|=1<<i;load+=tire.load;
                if(!w.Water75&&fountains30!=null){
                    var point75=new Vector2(tire.point.x,-tire.point.z);
                    foreach(var f75 in fountains30)if(f75!=null&&f75.left>0&&(point75-f75.map).sqrMagnitude<2.6f*2.6f){w.Water75=true;break;}
                }
                if(w.Speed>1&&tire.surface==Drive10Surface.Asphalt)
                    touch83|=Marks18.Contact83(new Vector2(tire.point.x,-tire.point.z));
                float y=car.InverseTransformPoint(tire.point).y;
                if((grounded75&(1<<i))!=0)w.Travel75=Mathf.Max(w.Travel75,(y-travel75[i])*.01667f/Mathf.Max(.008f,dt));
                if((grounded75&(1<<i))!=0)w.Drop83=Mathf.Max(w.Drop83,(travel75[i]-y)*.01667f/Mathf.Max(.008f,dt));
                travel75[i]=y;
                // Normalize by the same longitudinal and lateral peaks as the tire model.
                float x83=tire.slip.x/Mathf.Max(.01f,tune18.PeakX*tire.peak83),y83=tire.slip.y/Mathf.Max(.01f,tune18.PeakY*tire.peak83);
                float load83=Mathf.Clamp(tire.load/Mathf.Max(1,tune18.LoadRef[i>>1]),.12f,1.45f);
                float slip=Mathf.Clamp01(Mathf.Sqrt(x83*x83+y83*y83)*.54f*Mathf.Sqrt(load83))*Mathf.Clamp01(tire.slideSpeed*2);
                float spin83=Mathf.InverseLerp(.12f,.8f,Mathf.Abs(tire.slip.x))*Mathf.Clamp01(tire.slideSpeed*.45f);
                if(w.Brake75&&tire.slip.x*tire.vx<0){
                    w.Lock83=Mathf.Max(w.Lock83,spin83);
                    if(tune18.Abs>0&&!handbrakeInput)w.Abs83=1;
                }else if(w.Load>.1f&&Mathf.Abs(tire.omega)>.8f)w.Spin83=Mathf.Max(w.Spin83,spin83);
                if(i<2)w.SlipFront=Mathf.Max(w.SlipFront,slip);else w.SlipRear=Mathf.Max(w.SlipRear,slip);
                var ground=tire.surface switch{
                    Drive10Surface.Gravel=>TownSound.Ground.Gravel,Drive10Surface.Grass=>TownSound.Ground.Grass,
                    Drive10Surface.Sand or Drive10Surface.Mud=>TownSound.Ground.Dirt,
                    _=>Valley.WheelSurface[i] switch{
                        Valley.Ground.Concrete=>TownSound.Ground.Concrete,Valley.Ground.Wood=>TownSound.Ground.Wood,
                        Valley.Ground.Forest=>TownSound.Ground.Leaves,_=>TownSound.Ground.Asphalt}};
                if((i&1)==0)w.GroundLeft=ground;else w.GroundRight=ground;
            }
            if((touch83&~mark83)!=0){
                bool cover=(touch83&~mark83&1)!=0;
                string cue83=cover?"cars/d83manhole0":"cars/d83paint0";
                townAudio.Director23.Once83(cue83,w.X,w.Y,.3f,cover?-7:-16,0);
            }
            mark83=touch83;
            w.Load75=load/Mathf.Max(1,chassis.mass*9.81f);w.Grounded=mask!=0;grounded75=mask;
        }
        string DriverVehicle23()=>(street13Other?bus30Taken:MissionBus56)?"bus":street13Other?TownAudio.Vehicle23(street13Type):
            missions13LoanActor>=0?TownAudio.Vehicle23(missions13LoanShape):FleetOwn78?TownAudio.Vehicle23(OwnShape78):touring?"coupe":"roadster";
        static string PeerVehicle23(Coop16Guest g)=>Bus30Driver(g)?"bus":(g.flags&F16Triumph)!=0?"motorcycle":
            (g.flags&F16Other)!=0?TownAudio.Vehicle23(g.type):g.shape78>=0?TownAudio.Vehicle23(g.shape78):(g.flags&F16Coupe)!=0?"coupe":"roadster";
        // Map bearing in radians, shop in map metres (east, south), bus door in Unity world space.
        public void Thunder(float metres,float bearing=0)=>townAudio?.Lightning(metres,bearing);
        public void Door(Vector2 place,bool glass=true)=>townAudio?.Door(place,glass);
        public void BusStop(Vector3 door,bool opening)=>townAudio?.BusStop(door,opening);

        readonly int[] nearest23=new int[6];
        readonly float[] distance23=new float[6];
        sealed partial class Folk {public int contactFrame23,contactId23,contactMask23;}
        void Footsteps23(){
            // Rank independently of visibility. A jogger behind the camera still has feet.
            int count=0;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.rag!=null||f.pace<.3f||f.state==FolkState.Sitting||f.vel.sqrMagnitude<.01f)continue;
                float sq=(f.map-Valley.PlayerMap).sqrMagnitude;
                if(sq>32*32||count==6&&sq>=distance23[5])continue;
                int at=Mathf.Min(count,5);
                while(at>0&&sq<distance23[at-1]){
                    nearest23[at]=nearest23[at-1];distance23[at]=distance23[at-1];at--;
                }
                nearest23[at]=i;distance23[at]=sq;if(count<6)count++;
            }
            for(int i=0;i<count;i++){
                var f=folks[nearest23[i]];
                int down;
                bool run=f.jogger;
                if(f.near>=0){
                    // FolkLate has already solved both shoes using this mask.
                    var gait=folk9States[f.near].gait;
                    down=gait.contact;run=gait.speed>=2.4f;
                }else{
                    // The mid mesh uses the contact track of its baked stride frame.
                    var set=folk9Library.sets[folk9Female[f.rig]];
                    var clip=Folk9Gait.Lead(set,run?Folk9Jog:Folk9Pace);
                    int frames=run?FolkLooks.RunFrames:FolkLooks.WalkFrames;
                    int first=run?FolkLooks.FirstRun:0;
                    int frame=Folk9Share(first+(int)(f.phase*frames)%frames)-first;
                    down=clip.Contact(clip.Phase(frame/(float)frames));
                }
                int landed=f.contactId23==f.id&&f.contactFrame23==Valley.Frame-1?down&~f.contactMask23:0;
                f.contactFrame23=Valley.Frame;f.contactId23=f.id;f.contactMask23=down;
                if(landed==0)continue;
                bool road=f.state==FolkState.Crossing&&folkWalks.Kind(f.map)!=FolkWalks.Walk;
                for(int foot=1;foot<=2;foot*=2)if((landed&foot)!=0){
                    Vector3 point=f.near<0?data.World(f.map,f.lift):
                        (foot==1?folkPool[f.near].left:folkPool[f.near].right).ankle.position;
                    if(f.near>=0&&distance23[i]<64&&(f.wear&Child22)==0){
                        // One person in five wears hard soles, always the same ones.
                        string shoe=(f.wear&Worker22)!=0?"fx.boot82":!f.jogger&&Valley.Hash01(f.id,122)<.2f?"fx.dress82":"fx.sneaker82";
                        LifeFx82(shoe,point,run?.21f:.15f);
                    }else if(!Surface80(road?Valley.Ground.Asphalt:Valley.Ground.Concrete,point,run,.42f))townAudio.Landing23(point,road,run,foot);
                }
            }
        }
        static float Span(float x,float from,float to)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,x));
        void Listen(float dt){
            var s=mix.state;
            s.master=Valley.Muted?0:.9f;
            bool riding=TriumphRiding&&triumphBike!=null&&triumphBike.Box!=null;
            bool foot=Valley.OnFoot&&!riding&&!lake27Riding;
            float v=riding?triumphBike.Speed:lake27Riding?Mathf.Abs(Lake27Speed):foot?0:Mathf.Abs(Valley.Speed);
#if AMHERST_TESTS
            // Legacy telemetry for the probe trace only. TownAudio reads drivetrain and tyre state directly.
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
                        float amount=Mathf.Clamp01(over*3.2f)*Mathf.Max(Mathf.Clamp01((v-2)/4),Homecoming.Burnout20Squeal);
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
            s.openTop=riding||!touring&&!Taken18?1:0;
            float windy=Mathf.Clamp01(v/42);
            s.windNoise=Mathf.Max(Switch30Wind,windy*windy*(!riding&&Valley.FirstPerson&&touring?.6f:1));
            s.Switch30Air=Switch30Wind;
#endif
            float rainNow=Mathf.Clamp01(Valley.Rain);

            // Place
            canopyClock-=Valley.RealDt;
            if(canopyClock<=0){canopyClock=.5f;canopy=Canopy(Valley.PlayerMap,canopy);}
            int region=Mathf.Clamp((int)Valley.Region,0,8)*3;
            float blend=1-Mathf.Exp(-Valley.RealDt/1.5f);
            // Thick trees around a quiet spot turn it into woods whatever the district says.
            float wooded=Span(canopy,.4f,.75f);
            var region0=(Valley.District)(region/3);
            if(region0!=Valley.District.Rural&&region0!=Valley.District.Residential)wooded*=.35f;
            bool snap=lastHour<0||Mathf.Abs(Valley.Hour-lastHour)>.5f;
            lastHour=Valley.Hour;
            for(int i=0;i<placeNow.Length;i++){
                float want=Mathf.Lerp(soundPlaces[region+i],soundPlaces[7*3+i],wooded);
                if(i==0)want=Mathf.Max(want*.7f,canopy);
                placeNow[i]=snap?want:Mathf.Lerp(placeNow[i],want,blend);
            }
            float hour=Mathf.Repeat(Valley.Hour,24);
            float day=Span(hour,6.5f,8)*(1-Span(hour,17,19.5f));
            float dawn=Span(hour,4.6f,5.6f)*(1-Span(hour,7,8.5f));
            float evening=Span(hour,17,18.5f)*(1-Span(hour,19,20.3f));
            float night=Mathf.Clamp01(Valley.Night);
            float wet=1-.8f*rainNow,fog=Valley.Weather==3?.45f:1;

            var right=Valley.Cam!=null?Valley.Cam.transform.right:Vector3.right;
            var pond=data.stops[1].position;
            float pondFar=Vector2.Distance(Valley.PlayerMap,pond);
            float shore=1-Span(pondFar,35,100);
            if(Valley.Region==Valley.District.Waterside)shore=Mathf.Max(shore,.55f);
            // Indoors or out: the open GT lets the world in, the coupe shuts it away.
            float quiet=1-.45f*Mathf.Clamp01(v/25);
            if(foot||riding){s.air=1;s.cutoff=15000;}
            else if(touring||Taken18||missions13LoanActor>=0){s.air=(Valley.FirstPerson?.42f:.55f)*quiet;s.cutoff=Valley.FirstPerson?1700:3200;}
            else {s.air=.75f*quiet;s.cutoff=8000;}

            Birdsong(dt,right,hour,day,dawn,evening,night,wet*fog,shore);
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
#if AMHERST_TESTS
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
#endif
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
            const float bird=.5f;
            mix.air.Sing(kind,gain*level*bird*(1-.72f*distance),pan,.96f+.08f*Draw01(6),distance);
        }
    }
}
