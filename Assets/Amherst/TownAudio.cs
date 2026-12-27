using System;
using System.IO;
using System.Threading;
using UnityEngine;
using static Amherst.WorldData;
using T=Amherst.TownSound;

namespace Amherst
{
    // Main-thread glue for the town mixer. The bank loads on a worker; Late feeds World.
    // Nothing here is constructed unless -townsound is on the command line.
    public sealed class TownAudio
    {
        readonly T.Gears[] gears=new T.Gears[48];
        readonly float[] was=new float[48],hornLeft=new float[48],hornWas=new float[64],hornAsk=new float[64];
        readonly int[] who=new int[48],hornWho=new int[64];
        static readonly string[] places=Enum.GetNames(typeof(Valley.District));
        readonly string folder;
        volatile T.Director d;
        volatile int phase;                 // 0 loading, 1 ready, 2 failed, 3 disposed
        string fault;
        float ownHorn;
        int hornSlots;
        bool told;

        TownAudio(string folder){this.folder=folder;}

        // Synths and the bank assume 48 kHz. A different device rate falls back.
        public static TownAudio Begin(int rate){
            if(rate!=T.Dsp.Rate){
                Debug.Log("AMHERST townsounds off: device is "+rate+" Hz, bank is "+T.Dsp.Rate+" Hz");
                return null;
            }
            string folder=Path.Combine(Application.streamingAssetsPath,"Sound");
            if(!Directory.Exists(folder)||!File.Exists(Path.Combine(folder,"mix.json"))||!File.Exists(Path.Combine(folder,"map.json"))
                ||!File.Exists(Path.Combine(folder,"reverb.json"))||!File.Exists(Path.Combine(folder,"bank","bank.json"))){
                Debug.Log("AMHERST townsounds off: "+folder+" is missing");
                return null;
            }
            var audio=new TownAudio(folder);
            var worker=new Thread(audio.Load){IsBackground=true,Name="TownSound"};
            worker.Start();
            return audio;
        }

        public bool Live=>phase==1&&d!=null;
        public T.Mixer Mixer{get{var made=d;return made!=null?made.mix:null;}}

        void Load(){
            try{
                string Text(string f)=>File.ReadAllText(Path.Combine(folder,f));
                var bank=new T.Bank(Text("bank/bank.json"),Text("mix.json"),f=>File.ReadAllBytes(Path.Combine(folder,"bank",f)));
                var made=new T.Director(bank,Text("mix.json"),Text("map.json"),Text("reverb.json"));
                d=made;
                if(Interlocked.CompareExchange(ref phase,1,0)!=0)d=null;
            }catch(Exception e){
                fault=e.Message;
                Interlocked.CompareExchange(ref phase,2,0);
            }
        }

        // Hand the mixer to MixBus once the bank is in memory. False: keep today's sound.
        public bool Ready(MixBus mix){
            if(mix==null||phase==3)return false;
            if(phase==2){
                if(!told){told=true;Debug.Log("AMHERST townsounds off: "+fault);}
                return false;
            }
            if(phase!=1||d==null)return false;
            if(mix.town==null){
                mix.town=d.mix;
                if(!told){told=true;Debug.Log("AMHERST townsounds ready: "+d.bank.Sounds.Length+" sounds, "+T.Dsp.Rate+" Hz");}
            }
            return mix.town!=null;
        }

        float carIdle,carRedline;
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
            w.Kind=ride;w.EngineOn=ride!=null;
            w.Rpm=rpm>=0?rpm:Valley.Rpm;w.Load=load>=0?Mathf.Clamp01(load):Mathf.Clamp01(Valley.Load);w.Speed=speed>=0?speed:Mathf.Abs(Valley.Speed);
            if(carRedline<=0){carIdle=w.Idle;carRedline=w.Redline;}       // what the mixer has for cars, back again after a ride
            bool twin=vehicle=="motorcycle";
            w.Idle=twin?VehicleTables.Motorcycle.Idle:carIdle;w.Redline=twin?VehicleTables.Motorcycle.Redline:carRedline;
            w.SlipFront=Slip(0);w.SlipRear=Slip(2);w.GroundRight=Under(Valley.WheelSurface[0]);w.GroundLeft=Under(Valley.WheelSurface[1]);
            w.Grounded=Valley.WheelGrounded[0]||Valley.WheelGrounded[1]||Valley.WheelGrounded[2]||Valley.WheelGrounded[3];
            w.Horn=ownHorn>0;w.HornType=vehicle=="coupe"?"car":vehicle=="motorcycle"?"motorcycle":vehicle=="scooter"?"scooter":"big";w.Scrape=ride!=null?scrape:0;w.Hedge=false;
            int near=0;for(int i=0;i<Valley.WalkerCount;i++)if((Valley.Walkers[i].map-Valley.PlayerMap).sqrMagnitude<1600)near++;
            w.People=near;w.Talk=.6f;
            if(dt>0){ownHorn=Mathf.Max(0,ownHorn-dt);for(int i=0;i<hornLeft.Length;i++)if(hornLeft[i]>0)hornLeft[i]-=dt;}
            for(int i=0;i<w.Movers.Length;i++){w.Movers[i].Live=false;w.Movers[i].Horn=false;}
            for(int i=0;i<Valley.CarCount;i++)Traffic(Valley.Cars[i],dt);
            for(int i=0;i<who.Length;i++)if(!w.Movers[i].Live){who[i]=0;hornLeft[i]=0;}
            d.Update(dt);
        }

        void Traffic(in Valley.Car c,float dt){
            if((c.map-Valley.PlayerMap).sqrMagnitude>270*270)return;
            int at=-1,free=-1;                                                                       // the same place for as long as the car lives
            for(int i=0;i<who.Length;i++){if(who[i]==c.id+1){at=i;break;}if(free<0&&who[i]==0)free=i;}
            if(at<0){if(free<0)return;at=free;who[at]=c.id+1;was[at]=c.speed;gears[at]=default;hornLeft[at]=0;}
            ref var m=ref d.world.Movers[at];float v=Mathf.Abs(c.speed);
            m.Live=true;m.Kind=T.EngineKind.Four;                                                     // fleet shapes have no names yet
            m.X=c.map.x;m.Y=c.map.y;m.Vx=Mathf.Sin(c.heading)*c.speed;m.Vy=-Mathf.Cos(c.heading)*c.speed;
            for(int i=0;i<hornSlots;i++)if(hornWho[i]==c.id&&hornAsk[i]>0){hornLeft[at]=Mathf.Max(hornLeft[at],hornAsk[i]);hornAsk[i]=0;}
            m.Horn=hornLeft[at]>0;m.Ground=T.Ground.Asphalt;
            gears[at].Step(m.Kind,v,dt>0?(v-was[at])/dt:0,dt,out m.Rpm,out m.Load);was[at]=v;
        }

        public void WatchHorn(int id,float hornIn){
            int at=-1;
            for(int i=0;i<hornSlots;i++)if(hornWho[i]==id){at=i;break;}
            if(at<0){
                if(hornSlots<hornWho.Length){at=hornSlots++;hornWho[at]=id;hornWas[at]=0;hornAsk[at]=0;}
                else{
                    for(int i=0;i<hornSlots;i++){
                        bool live=false;for(int j=0;j<who.Length;j++)if(who[j]==hornWho[i]+1){live=true;break;}
                        if(!live){at=i;hornWho[at]=id;hornWas[at]=0;hornAsk[at]=0;break;}
                    }
                    if(at<0)return;
                }
            }
            if(hornIn>hornWas[at]+.5f)hornAsk[at]=hornIn>5?.55f:.4f;
            hornWas[at]=hornIn;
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

        public void Footfall(int side,Valley.Ground g,float pace,bool trees){
            StepOn(g,pace>.5f?T.Gait.Run:T.Gait.Walk,side,pace,trees);
        }
        public void Jump(Valley.Ground g,bool trees){StepOn(g,T.Gait.Jump,1,1,trees);}
        public void Land(Valley.Ground g,bool trees){StepOn(g,T.Gait.Land,-1,1,trees);}
        void StepOn(Valley.Ground g,T.Gait gait,int side,float pace,bool trees){
            if(!Live)return;
            string s=g switch{Valley.Ground.Concrete=>"concrete",Valley.Ground.Wood=>"wood",Valley.Ground.Dirt=>"gravel",Valley.Ground.Forest=>"leaves_dry",
                Valley.Ground.Grass=>trees?"leaves_dry":"grass",Valley.Ground.Sand=>"grass",Valley.Ground.Water=>null,_=>"asphalt"};
            if(s!=null)d.Step(s,gait,side,Valley.PlayerMap.x,Valley.PlayerMap.y,true,.85f+.3f*Mathf.Clamp01(pace));
        }
        public void At(string sound,Vector2 map,float gain){if(Live)d.Once(sound,map.x,map.y,.6f,gain);}
        public void Bump(float strength){if(Live)d.Bump(Mathf.Clamp01(strength));}
        public void Reset(){
            if(!Live)return;
            d.Reset();ownHorn=0;hornSlots=0;
            for(int i=0;i<who.Length;i++){who[i]=0;hornLeft[i]=0;was[i]=0;gears[i]=default;}
            for(int i=0;i<hornAsk.Length;i++){hornAsk[i]=0;hornWas[i]=0;hornWho[i]=0;}
        }
        public void Dispose(){
            Interlocked.Exchange(ref phase,3);
            d=null;
        }
    }
}
