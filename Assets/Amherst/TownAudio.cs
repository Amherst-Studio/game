using System;
using System.IO;
using System.Threading;
using UnityEngine;
using static Amherst.WorldData;
using T=Amherst.TownSound;

namespace Amherst
{
    // Main-thread glue for the town mixer. The bank loads on a worker; Late feeds World.
    public sealed partial class TownAudio
    {
        readonly T.Gears[] gears=new T.Gears[48];
        readonly float[] was=new float[48];
        readonly int[] who=new int[48];
        static readonly string[] places=Enum.GetNames(typeof(Valley.District));
        readonly string folder;
        volatile T.Director d;
        volatile int phase;                 // 0 loading, 1 ready, 2 failed, 3 disposed
        string fault;
        float ownHorn;
        bool told;

        TownAudio(string folder){this.folder=folder;}

        public static TownAudio Begin(){
            var audio=new TownAudio(Path.Combine(Application.streamingAssetsPath,"Sound"));
            var worker=new Thread(audio.Load){IsBackground=true,Name="TownSound"};
            worker.Start();
            return audio;
        }

        public bool Live=>ready75&&phase==1&&d!=null;
        public T.Mixer Mixer{get{var made=d;return made!=null?made.mix:null;}}

        void Load(){
            try{
                var made=T.Bank.Load23(folder);
                d=made;
                if(Interlocked.CompareExchange(ref phase,1,0)!=0)d=null;
            }catch(Exception e){
                fault=e.Message;
                Interlocked.CompareExchange(ref phase,2,0);
            }
        }

        // Publish only the complete bank to the audio thread.
        public bool Ready(MixBus mix){
            if(mix==null||phase==3)return false;
            if(phase==2){
                if(!told){told=true;Debug.LogWarning("AMHERST town sound unavailable. Run scripts/restore-assets. "+fault);}
                return false;
            }
            if(!ready75||phase!=1||d==null)return false;
            if(mix.town==null){
                d.firstBell80=Homecoming.Bell80;
                mix.town=d.mix;
                if(!told){told=true;Debug.Log("AMHERST townsounds ready: "+d.bank.Sounds.Length+" sounds, "+T.Dsp.Rate+" Hz");}
            }
            return mix.town!=null;
        }

        internal static string Vehicle23(int type)=>type switch{
            Rally21.Pippin=>"rally",Rally21.Vetta=>"box",Rally21.Quabbin=>"pickup",Cars18.Wagon or Cars18.Orchard124=>"wagon",Cars18.Hatchback=>"hatchback",Cars18.Pickup or Cars18.Granite124=>"pickup",
            Cars18.Muscle=>"muscle",Cars18.Suv or Cars18.Juniper124=>"suv",Cars18.Van=>"van",Cars18.Taxi=>"taxi",
            Cars18.Police=>"police",Cars18.Ambulance=>"ambulance",Cars18.BoxTruck=>"truck",_=>"sedan"};

        // Only the new positional events need Unity clips. Split variants once, before publishing the mixer.
        static readonly string[] events23={
            "step/concrete/walk","step/concrete/run","step/asphalt/walk","step/asphalt/run",
            "door/shop_bell","bike/freewheel","cars/bell","cars/d83prop0","cars/d83propFar0","cars/d83jet0","cars/d83jetFar0","cars/fire","cars/hiss","cars/implement","cars/open3","cars/close3",
            "bus/air","bus/door","car/open_car","car/shut_car","car/open_old","car/shut_old","car/open_truck","car/shut_truck"};

        AudioClip[][] clips23;
        AudioSource[] pool23;
        readonly float[] gains23=new float[16];
        readonly int[] buses23=new int[16];
        T.Rng draw23=new T.Rng(4207);
        int next23;
        bool muted23;
        float engine23=1,ambient23=1;
        void Prepare23(T.Bank bank){
            clips23=new AudioClip[bank.Sounds.Length][];
            foreach(string name in events23){
                int id=bank.Find(name);if(id<0)continue;
                var s=bank.Sounds[id];
                var variants=clips23[id]=new AudioClip[s.Length.Length];
                for(int k=0;k<variants.Length;k++){
                    var samples=new float[s.Length[k]];
                    var take75=s.Variants75==null?s:s.Variants75[k];
                    float gain75=T.Dsp.Db(s.Lufs-take75.Lufs)/32768f;
                    for(int j=0;j<samples.Length;j++)samples[j]=take75.Pcm[s.Start[k]+j]*gain75;
                    var clip=variants[k]=AudioClip.Create(name,samples.Length,1,s.Rate75,false);
                    if(!clip.SetData(samples,0))throw new InvalidOperationException("Cannot load "+name);
                }
            }

            pool23=new AudioSource[gains23.Length];
            for(int i=0;i<pool23.Length;i++){
                var source=pool23[i]=new GameObject("Town one shot").AddComponent<AudioSource>();
                source.playOnAwake=false;source.spatialBlend=1;source.dopplerLevel=0;
                source.rolloffMode=AudioRolloffMode.Logarithmic;
            }
        }
        internal AudioClip Clip75(string name){
            int id=d.bank.Find(name);
            return id<0?null:clips23[id]?[0];
        }
        void Stop23(){
            if(pool23!=null)foreach(var source in pool23)source.Stop();
        }
        float Volume23(int i)=>gains23[i]*(buses23[i]==0?engine23:ambient23);
        internal void Level23(bool muted,float distance){
            if(muted==muted23&&engine23==MixBus.EngineVolume&&ambient23==MixBus.AmbienceVolume*distance)return;
            muted23=muted;engine23=MixBus.EngineVolume;ambient23=MixBus.AmbienceVolume*distance;
            for(int i=0;i<pool23.Length;i++){pool23[i].mute=muted;pool23[i].volume=Volume23(i);}
        }
        bool Play23(string name,Vector3 position,float delay=0,float gain=0,int variant=-1,float pitch=1){
            if(pool23==null||Valley.Muted)return false;
            int id=d.bank.Find(name);if(id<0||clips23[id]==null)return false;
            var s=d.bank.Sounds[id];
            if((new Vector2(position.x,-position.z)-Valley.PlayerMap).sqrMagnitude>s.Reach*s.Reach)return false;
            for(int n=0;n<pool23.Length;n++){
                int i=next23;next23=(i+1)%pool23.Length;
                var source=pool23[i];if(source.isPlaying)continue;
                source.transform.position=position;
                source.pitch=pitch;
                source.minDistance=s.Near;source.maxDistance=s.Reach;
                source.clip=clips23[id][variant>=0?variant:d.bank.Draw(id,ref draw23)];
                gains23[i]=.9f*T.Dsp.Db(s.Level-s.Lufs+gain)*s.Ref/s.Near;
                buses23[i]=s.Bus;source.volume=Volume23(i);
                if(delay>0)source.PlayDelayed(delay);else source.Play();
#if AMHERST_TESTS
                if(!source.isPlaying)return false;
                Starts23++;
#endif
                return true;
            }
            return false;
        }
#if AMHERST_TESTS
        internal int Landings23,Steps23,Starts23;
#endif
        internal void Landing23(Vector3 at,bool road,bool run,int foot){
            string name=road?(run?"step/asphalt/run":"step/asphalt/walk"):(run?"step/concrete/run":"step/concrete/walk");
            bool played=Play23(name,at,0,foot==1?-3.4f:-2.4f);
#if AMHERST_TESTS
            if(!Valley.Muted){Landings23++;if(played)Steps23++;}
#endif
        }
        internal void CarDoor23(Vector3 at,string vehicle,float open,float shut){
            if(vehicle=="van"&&d!=null&&d.bank.Find("cars/open3")>=0&&d.bank.Find("cars/close3")>=0){
                Play23("cars/open3",at,open);Play23("cars/close3",at,shut);return;
            }
            bool heavy=vehicle=="pickup"||vehicle=="van"||T.EngineKind.For(vehicle)==T.EngineKind.Diesel;
            bool old=vehicle=="hatchback"||vehicle=="roadster"||vehicle=="muscle";
            Play23(heavy?"car/open_truck":old?"car/open_old":"car/open_car",at,open);
            Play23(heavy?"car/shut_truck":old?"car/shut_old":"car/shut_car",at,shut);
        }
        internal T.Director Director23=>d;
        public void BusStop(Vector3 door,bool opening){
            if(opening)Play23("bus/air",door);
            Play23("bus/door",door,opening?.25f:0,0,opening?0:1);
        }
        public void Lightning(float metres,float bearing){if(Live)d.Lightning(metres,bearing);}
        public void Door(Vector2 place,bool glass){if(Live)d.Door(place.x,place.y,glass);}

        float carIdle,carRedline;
        internal void BeginMovers23(){
            var movers=d.world.Movers;
            for(int i=0;i<movers.Length;i++)movers[i].Live=false;
        }
        public void Late(float dt,string vehicle,bool closed,float canopy,float scrape,float rpm=-1,float load=-1,float speed=-1){
            if(!Live)return;
            var w=d.world;
            // Valley.OnFoot stays true on the Triumph; the name still decides the ride.
            bool bike=vehicle=="motorcycle"||vehicle=="scooter";
            var ride=Valley.OnFoot&&!bike?null:T.EngineKind.For(vehicle);
            w.X=Valley.PlayerMap.x;w.Y=Valley.PlayerMap.y;
            w.Heading=Valley.OnFoot&&!bike&&Valley.Cam!=null?Heading(new Vector2(Valley.CamForward.x,-Valley.CamForward.z)):Valley.PlayerHeading;
            w.Hour=Valley.Hour;w.Wind=new Vector2(Valley.Wind.x,Valley.Wind.z).magnitude;w.Gust=Valley.Gust;w.Rain=Valley.Rain;w.Wet=Valley.Wet;
            int region=Mathf.Clamp((int)Valley.Region,0,places.Length-1);
            w.District=places[region];w.Canopy=canopy;
            w.Ear=ride==null?T.Ear.Outside:bike?T.Ear.Bike:closed&&Valley.FirstPerson?T.Ear.Car:T.Ear.CarOpen;
            if(Homecoming.Rooms19Inside)w.Ear=T.Ear.Room;
            w.Kind=ride;w.EngineOn=ride!=null&&(bike||Homecoming.Game?.Wreck31Current?.Power!=0);
            w.Rpm=rpm>=0?rpm:Valley.Rpm;w.Load=load>=0?Mathf.Clamp01(load):Mathf.Clamp01(Valley.Load);w.Speed=speed>=0?speed:Mathf.Abs(Valley.Speed);
            if(carRedline<=0){carIdle=w.Idle;carRedline=w.Redline;}       // what the mixer has for cars, back again after a ride
            bool twin=vehicle=="motorcycle";
            w.Idle=twin?VehicleTables.Motorcycle.Idle:carIdle;w.Redline=twin?VehicleTables.Motorcycle.Redline:carRedline;
            w.SlipFront=Slip(0);w.SlipRear=Slip(2);w.GroundRight=Under(Valley.WheelSurface[0]);w.GroundLeft=Under(Valley.WheelSurface[1]);
            w.Grounded=Valley.WheelGrounded[0]||Valley.WheelGrounded[1]||Valley.WheelGrounded[2]||Valley.WheelGrounded[3];
            w.Horn=ownHorn>0;w.HornType=ride==T.EngineKind.Diesel?"bus":bike?vehicle:ride==T.EngineKind.Old75?"big":vehicle=="hatchback"?"small":"car";w.Scrape=ride!=null?scrape:0;w.Hedge=false;
            int near=0;for(int i=0;i<Valley.WalkerCount;i++)if((Valley.Walkers[i].map-Valley.PlayerMap).sqrMagnitude<1600)near++;
            w.People=near;w.Talk=.6f;
            ownHorn=Mathf.Max(0,ownHorn-dt);
            for(int i=0;i<Valley.CarCount;i++){
                ref var c=ref Valley.Cars[i];
                if(Homecoming.Game?.Wreck31Finish(new Vector3(c.map.x,0,-c.map.y))?.Dead!=true)Traffic(c,dt,TrafficVehicle75(c),c.horn23);
            }
            for(int i=0;i<who.Length;i++)if(!w.Movers[i].Live)who[i]=0;
            Homecoming.Game?.Wheels75(w,bike,dt);
            d.Update(dt);
        }

        internal static string TrafficVehicle75(in Valley.Car c)=>c.role75 switch{
            2=>"bus",5=>"fire_engine",6=>"tractor",_=>Vehicle23(c.type)};
        readonly float[] yaw83=new float[48];
        internal void Traffic(in Valley.Car c,float dt,string vehicle,bool horn){
            if((c.map-Valley.PlayerMap).sqrMagnitude>270*270)return;
            int at=-1,free=-1;                                                                       // the same place for as long as the car lives
            for(int i=0;i<who.Length;i++){if(who[i]==c.id+1){at=i;break;}if(free<0&&who[i]==0)free=i;}
            if(at<0){if(free<0)return;at=free;who[at]=c.id+1;yaw83[at]=c.heading;d.world.Movers[at].Skid83=d.world.Movers[at].Under83=0;was[at]=Mathf.Abs(c.speed);gears[at]=default;}
            ref var m=ref d.world.Movers[at];float v=Mathf.Abs(c.speed);
            m.Live=true;m.Fire75=vehicle=="fire_engine";m.Kind=T.EngineKind.For(vehicle);
            m.X=c.map.x;m.Y=c.map.y;m.Vx=Mathf.Sin(c.heading)*c.speed;m.Vy=-Mathf.Cos(c.heading)*c.speed;
            m.Horn=horn;
            m.Under83-=dt;
            if(m.Under83<=0){
                m.Ground=c.upper?T.Ground.Asphalt:Homecoming.Game.Under83(c.map);
                m.Under83=.16f+.01f*(at%5);
            }
            if(dt>0){
                float turn83=Mathf.Abs(Mathf.Sin(c.heading-yaw83[at]))*v/dt;
                float brake83=(was[at]-v)/dt*(c.braking?1:.65f);
                m.Skid83=Mathf.Lerp(m.Skid83,Mathf.InverseLerp(5,13,Mathf.Max(turn83,brake83)),dt*12);
            }
            yaw83[at]=c.heading;
            gears[at].Step(m.Kind,v,dt>0?(v-was[at])/dt:0,dt,out m.Rpm,out m.Load);was[at]=v;
        }

        public void OwnHorn(){ownHorn=Mathf.Max(ownHorn,.36f);}

        static float Slip(int first){
            float most=0;
            for(int i=first;i<first+2;i++)if(Valley.WheelGrounded[i])most=Mathf.Max(most,Mathf.Max(Mathf.Abs(Valley.WheelSlipSide[i])-.17f,Mathf.Abs(Valley.WheelSlipForward[i])-.3f));
            return Mathf.Clamp01(most*3.2f)*Mathf.Clamp01((Mathf.Abs(Valley.Speed)-2)/4);
        }
        static T.Ground Under(Valley.Ground g)=>g switch{
            Valley.Ground.Concrete=>T.Ground.Concrete,Valley.Ground.Grass=>T.Ground.Grass,Valley.Ground.Dirt=>T.Ground.Dirt,Valley.Ground.Sand=>T.Ground.Dirt,
            Valley.Ground.Wood=>T.Ground.Wood,Valley.Ground.Forest=>T.Ground.Leaves,_=>T.Ground.Asphalt};

        public void Footfall(int side,Valley.Ground g,float pace,bool trees,float gain){
            StepOn(g,pace>.5f?T.Gait.Run:T.Gait.Walk,side,pace,trees,gain);
        }
        public void Jump(Valley.Ground g,bool trees){StepOn(g,T.Gait.Jump,1,1,trees);}
        public void Land(Valley.Ground g,bool trees){StepOn(g,T.Gait.Land,-1,1,trees);}
        void StepOn(Valley.Ground g,T.Gait gait,int side,float pace,bool trees,float gain=1){
            if(!Live)return;
            string s=g switch{Valley.Ground.Concrete=>"concrete",Valley.Ground.Wood=>"wood",Valley.Ground.Dirt=>"gravel",Valley.Ground.Forest=>"leaves_dry",
                Valley.Ground.Grass=>trees?"leaves_dry":"grass",Valley.Ground.Sand=>"grass",Valley.Ground.Water=>null,_=>"asphalt"};
            if(s!=null)d.Step(s,gait,side,Valley.PlayerMap.x,Valley.PlayerMap.y,true,gain*(.85f+.3f*Mathf.Clamp01(pace)));
        }
        public void At(string sound,Vector2 map,float gain,bool scene=false){
            if(Live)d.Once(d.bank.Id(sound),map.x,map.y,.6f,gain,scene:scene);
        }
        public void Bump(float strength){if(Live)d.Bump(Mathf.Clamp01(strength));}
        public void Reset(){
            if(!Live)return;
            Stop23();d.Reset();ownHorn=0;
            for(int i=0;i<who.Length;i++){who[i]=0;was[i]=0;gears[i]=default;}
        }
        public void Dispose(){
            Interlocked.Exchange(ref phase,3);
            if(pool23!=null){
                foreach(var source in pool23)if(source)UnityEngine.Object.Destroy(source.gameObject);
                pool23=null;
            }
            if(clips23!=null)foreach(var group in clips23)if(group!=null)foreach(var clip in group)if(clip)UnityEngine.Object.Destroy(clip);
            clips23=null;
            d=null;
        }
    }
}
