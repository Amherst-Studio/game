using System;
using System.Collections.Generic;

namespace Amherst.TownSound
{
    public enum Ear{Outside,Car,CarOpen,Bike,Room}                 // where the listener is; CarOpen: windows down or no roof
    public enum Gait{Walk,Run,Jump,Land}

    // What the game knows and the sound needs. Plain fields, written before Update.
    public sealed class World
    {
        public float X,Y,Height=1.7f,Heading;                       // map metres and radians as in WorldData.Direction: (sin a, -cos a)
        public float Hour=12,Wind=2.5f,Gust=.5f,Rain,Wet;public int Day;
        public float Fallen=.35f;                                   // share of the leaves that are down: .1 early October, .9 mid November
        public string District="Residential";public float Canopy=-1; // Canopy 0..1 from the game's ground, -1 if unknown
        public int People;public float Talk=1;                      // people within 40 m; 0..1 how many of them speak
        public Ear Ear;public string Room;public string Space;      // Room: cafe, shop, hall, home. Space: a name from reverb.json to force it
        public float WallLeft=99,WallRight=99;                      // metres to the walls beside the listener, for the slap of a street
        // the player's own vehicle; Kind null on foot
        internal float Load75=1,Travel75,Burn75,Tune75,Boost75;
        internal float Lock83,Spin83,Abs83,Drop83;
        internal bool Roof83,Side83;
        internal int Gear75,Flats75;
        internal bool Brake75,Speech75,Water75;
        public EngineKind Kind;public bool EngineOn,Horn,Indicator,Wipers;public float Rpm,Load,Idle=800,Redline=6500,Speed,SlipFront,SlipRear,Heavy=1,Scrape;public string HornType="car";
        public Ground GroundLeft,GroundRight;public bool Grounded=true,Hedge;
        // other vehicles
        public struct Mover{public bool Live,Horn;internal bool Far75,Fire75;internal float Skid83,Under83;public EngineKind Kind;public float X,Y,Vx,Vy,Rpm,Load,Gain;public Ground Ground;}
        public readonly Mover[] Movers=new Mover[48];
        // 0 clear .. 1 a building in between, from (x0,y0) to (x1,y1). Asked at most eight times per Update.
        public Func<float,float,float,float,float> Blocked=(a,b,c,d)=>0;
    }

    // The game thread: decides what is worth hearing, gives the 29 voices to the best, and lets the rest be silent.
    public sealed class Director
    {
        const int Beds=16,MoverKeys=1000,PointKeys=5000,MaxPending=96;
        const float Floor=-60,Window=44;                             // LUFS below which nothing plays; dB under the loudest thing that still counts
        public readonly World world;public readonly Mixer mix;public readonly Bank bank;public readonly SoundMap map;
        readonly Dictionary<string,Space> spaces;readonly Dictionary<string,float[]> districts=new Dictionary<string,float[]>();
        readonly struct Spot{
            public readonly int sound,layer;public readonly float rate,from,to,near,far,low,high,wind,weight;
            public Spot(int sound,int layer,float rate,float from,float to,float near,float far,float low,float high,float wind,float weight){this.sound=sound;this.layer=layer;this.rate=rate;this.from=from;this.to=to;this.near=near;this.far=far;this.low=low;this.high=high;this.wind=wind;this.weight=weight;}
        }
        readonly Spot[] spots;readonly float[] spotClock;
        struct Pending{public int sound;public float wait,x,y,h,gain,rate;public bool own,scene;}
        readonly Pending[] pending=new Pending[MaxPending];int waiting;
        struct Held{public int key,sound;public float x,y,h,gain,score,rate,block,blockAsked;public bool own,once,scene;}
        readonly Held[] held=new Held[Mixer.Slots];                   // what each slot plays
        struct Candidate{public int key,sound;public float x,y,h,gain,score,rate;public bool own;}
        readonly Candidate[] list=new Candidate[512];int count;
        // blockage remembered per source, so that a new voice starts right
        readonly float[] bedGain=new float[Beds];readonly int[] bedSound=new int[Beds];readonly float[] bedPan=new float[Beds];
        readonly float[] layers=new float[SoundMap.Layers],want=new float[SoundMap.Layers];
        readonly int[,] steps;readonly int[] engineIds75=new int[EngineKind.All.Length];
        int implement75=-1;
        internal void Install75(Cars75 cars){
            bank.Install75(cars);
            mix.Engine.Cars75=cars;mix.Road.Install75(cars);
            for(int i=0;i<engineIds75.Length;i++)engineIds75[i]=bank.Find("cars/"+EngineKind.All[i].Name);
            implement75=bank.Find("cars/implement");
        }
        static readonly string[] stepNames={"asphalt","concrete","brick","tile","wood","stairs","stairs_wood","gravel","grass","leaves_dry","leaves_wet"};
        readonly int wetStep,cloth,tick,wiper,cooling,passDry,passWet,passGravel,scrapeMetal,scrapeHedge,goose,curb,trainRoll,trainHorn,leafBlower,drip,stream,shore;
        readonly int[] thunder=new int[3],bumps=new int[3];readonly Dictionary<string,int> horns=new Dictionary<string,int>();
        Rng r=new Rng(4207);
        float layerClock,pickClock,roadPan,roadLevel=-80,roadTo=-80,busy,lull,nextLull=70,lullNow,lastHour=-1,time,loud=-60,duck,tickClock,wiperClock,startClock,coolClock=-1,cool,flockClock=150,flockLeft,flockCall,fx,fy,fvx,fvy,trainAt=-1000,fallClock;
        int tickSide,trainNext;bool wasOn;
        public Space Place;public int Playing,Culled,Refused;public float Duck=>duck;public IReadOnlyList<float> LayerValues=>layers;
        public static readonly float[] TrainHours={5.6f,9.4f,13.2f,17.1f,20.4f,23.2f};

        public Director(Bank bank,string mixJson,string mapJson,string reverbJson,World world=null){
            Array.Fill(engineIds75,-1);this.bank=bank;this.world=world??new World();mix=new Mixer();map=new SoundMap(mapJson);spaces=Space.Read(reverbJson);
            var m=Json.Map(Json.Read(mixJson));
            foreach(var pair in Json.Map(m["districts"])){var l=(List<object>)pair.Value;var a=new float[SoundMap.Layers];for(int i=0;i<a.Length;i++)a[i]=(float)(double)l[i];districts[pair.Key]=a;}
            var s=Json.List(m["spots"]);spots=new Spot[s.Count];spotClock=new float[s.Count];
            for(int i=0;i<spots.Length;i++){
                var o=Json.Map(s[i]);var h=Json.Nums(o,"hours");var d=Json.Nums(o,"distance");var up=Json.Nums(o,"height");
                spots[i]=new Spot(bank.Id(Json.Str(o,"sound")),(int)Enum.Parse(typeof(Layer),Json.Str(o,"layer"),true),Json.Num(o,"per_minute")/60,h[0],h[1],d[0],d[1],up[0],up[1],Json.Num(o,"wind"),Json.Num(o,"weight",1));
                spotClock[i]=r.Wait(1);
            }
            string[] beds={"wind/leaves_calm","wind/leaves_gust","wind/bare","wind/open","wind/pine","road/far","people/campus","insects/field","rain/leaves","rain/ground","rain/car","rain/roof","cafe/room","machine/cooler"};
            for(int i=0;i<Beds;i++){bedSound[i]=i<beds.Length?bank.Id(beds[i]):-1;bedGain[i]=-90;}
            steps=new int[stepNames.Length,4];string[] gaits={"walk","run","jump","land"};
            for(int i=0;i<stepNames.Length;i++)for(int g=0;g<4;g++)steps[i,g]=bank.Id("step/"+stepNames[i]+"/"+gaits[g]);
            wetStep=bank.Id("step/wet");cloth=bank.Id("step/cloth");tick=bank.Id("car/tick");wiper=bank.Id("car/wiper");cooling=bank.Id("car/cooling");
            passDry=bank.Id("pass/asphalt");passWet=bank.Id("pass/wet");passGravel=bank.Id("pass/gravel");scrapeMetal=bank.Id("car/scrape_metal");scrapeHedge=bank.Id("car/scrape_hedge");
            goose=bank.Id("bird/goose");curb=bank.Id("leaves/curb");trainRoll=bank.Id("train/roll");trainHorn=bank.Id("train/horn");leafBlower=bank.Id("machine/leaf_blower");drip=bank.Id("weather/drip");stream=bank.Id("water/stream");shore=bank.Id("water/shore");
            thunder[0]=bank.Id("weather/thunder_near");thunder[1]=bank.Id("weather/thunder_mid");thunder[2]=bank.Id("weather/thunder_far");
            bumps[0]=bank.Id("car/bump_soft");bumps[1]=bank.Id("car/bump_mid");bumps[2]=bank.Id("car/bump_hard");
            foreach(var h in new[]{"small","car","big","bus","air","motorcycle","scooter"})horns[h]=bank.Id("horn/"+h);
            foreach(var p in map.Points){p.Index=bank.Id(p.Sound);p.Clock=r.Unit()*p.Every;}
            for(int i=0;i<held.Length;i++)held[i].key=-1;
        }

#if AMHERST_TESTS
        internal void StartSceneProbe45()=>Start(.02f);
        [NonSerialized]internal int HornStarts23;
        // Name the actual routing table and distinguish routes that main has no producer for.
        public string Inventory23(){
            var rows=new System.Text.StringBuilder("sound,variants,caller,status\n");
            for(int id=0;id<bank.Sounds.Length;id++){
                var sound=bank.Sounds[id];string name=sound.Name;
                string caller=null,status="wired";
                if(Array.IndexOf(bedSound,id)>=0)caller="Director.Bed";
                foreach(var s in spots)if(s.sound==id)caller="Director.Spots";
                foreach(var p in map.Points)if(p.Index==id)
                    caller=p.Event=="door"?"Director.Door":p.Event==null?"Director.Collect":"Director.Events";
                if(Array.IndexOf(bumps,id)>=0)caller="Director.Bump";
                if(Array.IndexOf(thunder,id)>=0){caller="Homecoming.Thunder > Director.Lightning";status="weather hook";}
                if(horns.ContainsValue(id))caller="Director.Collect (horn)";
                if(name.StartsWith("cars/",StringComparison.Ordinal))caller="Cars75";
                foreach(int step in steps)if(step==id)caller="Director.Step";
                if(id==cloth||id==wetStep)caller="Director.Step";
                if(id==cooling||id==wiper)caller="Director.Vehicle";
                if(id==tick)caller="Director.Vehicle > Tick";
                if(id==passDry||id==passWet||id==passGravel||id==scrapeMetal||id==scrapeHedge||id==stream||id==shore||id==trainRoll)caller="Director.Collect";
                if(id==trainHorn)caller="Director.Train";
                if(id==curb||id==drip||id==goose)caller="Director.Events";
                if(name.StartsWith("car/open_",StringComparison.Ordinal)||name.StartsWith("car/shut_",StringComparison.Ordinal))caller="Board18 / ToggleCar / Coop16HearPlayer > TownAudio.CarDoor23";
                if(name=="bus/air"||name=="bus/door"){caller="Homecoming.BusStop > TownAudio.BusStop";status="bus hook";}
                if(name.StartsWith("door/",StringComparison.Ordinal)){caller="Homecoming.Door > Director.Door";status="place hook";}
                if(name=="bike/freewheel")caller="Homecoming.Bike29Input > TownAudio.Bike29Sound";
                if(name=="door/shop_bell")caller+=" + TownAudio.Bike29Sound";
                if(name=="step/asphalt/walk"||name=="step/asphalt/run"||name=="step/concrete/walk"||name=="step/concrete/run")
                    caller+=" + Homecoming.Footsteps23 > TownAudio.Landing23";
                if(name.StartsWith("cafe/",StringComparison.Ordinal)||id==bedSound[11]||id==bedSound[13])status="needs room state";
                if(name=="horn/scooter")status="no scooter in main";
                if(name=="horn/motorcycle")status="needs rider horn input";
                if(id==tick||id==wiper||id==passGravel||id==scrapeHedge)status="needs world input";
                if(name.StartsWith("step/brick/",StringComparison.Ordinal)||name.StartsWith("step/tile/",StringComparison.Ordinal)||
                    name.StartsWith("step/stairs",StringComparison.Ordinal))status="needs surface input";
                if(caller==null)throw new InvalidOperationException("Unclassified sound "+name);
                rows.Append(name).Append(',').Append(sound.Length.Length).Append(',').Append(caller).Append(',').AppendLine(status);
            }
            return rows.ToString();
        }

        // Run on a separate director. Keep the live listener and the recording untouched.
        public void CheckEvents23(){
            int towers=0;
            foreach(var p in map.Points)if(p.Event=="hour"){
                towers++;world.X=p.X;world.Y=p.Y;
                foreach(int hour in new[]{6,9,12,16,23}){
                    waiting=0;lastHour=hour-.001f;world.Hour=hour;Events(.016f);
                    int expected=hour==12?12:hour==9?9:hour==16&&p.Every==1?4:0;
                    int count=0;
                    for(int j=0;j<waiting;j++)if(pending[j].sound==p.Index)count++;
                    if(count!=expected)throw new InvalidOperationException(p.Id+" at "+hour+" struck "+count+" expected "+expected);
                }
            }
            if(towers!=4)throw new InvalidOperationException("Expected four bell towers");
            for(int i=0;i<3;i++){
                waiting=0;float metres=343*(1<< (2*i));Lightning(metres,0);
                if(waiting!=1||pending[0].sound!=thunder[i]||MathF.Abs(pending[0].wait-metres/343)>.001f)
                    throw new InvalidOperationException("Thunder delay or distance band "+i);
            }
            int doors=0;
            foreach(var p in map.Points)if(p.Event=="door"){
                doors++;waiting=0;Door(p.X,p.Y);
                if(waiting!=2||pending[0].sound!=p.Index||pending[1].sound!=bank.Id("door/glass"))
                    throw new InvalidOperationException("Shop bell "+p.Id);
            }
            if(doors!=64)throw new InvalidOperationException("Expected 64 mapped shop bells");
            Reset();
        }
#endif

        // ---------- what the game calls when something happens ----------
        // A single sound at a place. gain in dB on top of mix.json, wait in seconds.
        public void Once(int sound,float x,float y,float h=1,float gain=0,float wait=0,float rate=1,bool own=false,bool scene=false){
            if(waiting==MaxPending){Refused++;return;}
            pending[waiting++]=new Pending{sound=sound,x=x,y=y,h=h,gain=gain,wait=wait,rate=rate,own=own,scene=scene};
        }
        // Cancel queued taps too, without cutting off traffic.
        internal void StopScene45(){
            int n=0;
            for(int i=0;i<waiting;i++)if(!pending[i].scene)pending[n++]=pending[i];
            waiting=n;
            for(int i=0;i<held.Length;i++){
                if(!held[i].scene)continue;
                held[i].scene=false;
                mix.Stop(i);held[i].key=-3;
            }
        }
        public void Once(string sound,float x,float y,float h=1,float gain=0,float wait=0)=>Once(bank.Id(sound),x,y,h,gain,wait);
        // surface: a name from bank "step/..."; side -1 left, 1 right; own: the player's foot.
        public void Step(string surface,Gait gait,int side,float x,float y,bool own,float pace=1){
            int s=Array.IndexOf(stepNames,surface);if(s<0)s=0;
            if(world.Wet>.5f&&surface=="leaves_dry")s=Array.IndexOf(stepNames,"leaves_wet");
            // no two steps alike: pitch, weight and the two last variants left out; one foot always a little heavier
            float rate=1+.035f*r.Normal()*.7f+(side>0?.012f:-.008f),gain=1.3f*r.Normal()*.7f+(side>0?.6f:-.4f)+6*(pace-1);
            float rx=MathF.Cos(world.Heading)*side*.13f,ry=MathF.Sin(world.Heading)*side*.13f;
            if(!own){rx=ry=0;gain-=3;}
            Once(steps[s,(int)gait],x+rx,y+ry,own?.0f:.05f,gain,0,rate,false);
            if(world.Wet>.35f&&s<=5&&s!=3&&world.Ear!=Ear.Room)Once(wetStep,x+rx,y+ry,0,gain+8*(world.Wet-1),.004f,rate);
            if(own&&gait!=Gait.Walk)Once(cloth,x,y,1.2f,gain-2,0,rate);
        }
        // strength 0..1 of a hit on the player's vehicle
        public void Bump(float strength){
            int k=strength<.3f?0:strength<.7f?1:2;
            if(k==2)Detail75("cars/glass",1,.04f);
            if(k>0&&r.Unit()<.22f)Detail75("cars/cap",-6,.25f);
            Once(bumps[k],world.X,world.Y,.5f,8*(strength-(k==0?.15f:k==1?.5f:.85f)),0,r.Range(.94f,1.06f),true);
        }
        // A door of a shop, cafe or house has been opened: the bell above it, if the map hangs one there, then the leaf itself.
        public void Door(float x,float y,bool glass=true){
            SoundMap.Point best=null;float near=4;
            foreach(var p in map.Points)if(p.Event=="door"){float d=MathF.Abs(p.X-x)+MathF.Abs(p.Y-y);if(d<near){near=d;best=p;}}
            if(best!=null)Once(best.Index,best.X,best.Y,best.H,best.Gain,.12f);
            Once(bank.Id(glass?"door/glass":"door/wood"),x,y,1);
        }
        // Flash bearing in map radians. The strike stays put while the listener travels.
        public void Lightning(float metres,float bearing){
            if(!(metres>=0&&metres<9999)||!float.IsFinite(bearing))return;
            int sound=thunder[metres<600?0:metres<1800?1:2];
            Once(sound,world.X+MathF.Sin(bearing)*metres,world.Y-MathF.Cos(bearing)*metres,world.Height,0,metres/343f);
        }
        // After a teleport nothing old may ring on.
        public void Reset(){Array.Clear(airFleet83,0,airFleet83.Length);Array.Clear(signals83,0,signals83.Length);waiting=0;for(int i=0;i<held.Length;i++)if(held[i].key!=-1)mix.Stop(i);layerClock=pickClock=0;roadLevel=roadTo;flockLeft=0;trainAt=-1000;lastHour=-1;snap=true;}
        bool snap=true;

        // ---------- once per frame ----------
        public void Update(float dt){
            if(dt<=0)return;
            time+=dt;var w=world;
            layerClock-=dt;if(layerClock<=0){layerClock=.25f;Layers();}
            float glide=snap?1:Dsp.Ease(1.2f,dt);
            for(int i=0;i<layers.Length;i++)layers[i]+=(want[i]-layers[i])*glide;
            roadLevel+=(roadTo-roadLevel)*glide;
            Lulls(dt);Bed(dt);snap=false;
            Vehicle(dt);Events(dt);Spots(dt);
            // what is loud pushes the beds down, gently and late to come back
            float to=Dsp.Clamp((loud+25)*.5f,0,8);duck+=(to-duck)*Dsp.Ease(to>duck?.06f:1.4f,dt);
            Collect();
            pickClock-=dt;if(pickClock<=0){pickClock=.1f;Choose();}
            Start(dt);Steer(dt);
        }
        float L(Layer l)=>layers[(int)l];
        void Layers(){
            var w=world;
            if(!districts.TryGetValue(w.District,out var row))row=districts["Rural"];
            Array.Copy(row,want,want.Length);
            string space=w.District=="Woods"?"woods":w.District=="Downtown"?"street_brick":w.District=="Campus"||w.District=="College"?"court":"field";
            float best=.5f;
            foreach(var a in map.Areas){
                float k=SoundMap.Inside(a,w.X,w.Y);if(k<=0)continue;
                for(int i=0;i<want.Length;i++)if(a.Has[i])want[i]=Dsp.Lerp(want[i],a.Layer[i],k);
                if(a.Space!=null&&k>=best){space=a.Space;best=k;}
            }
            if(w.Canopy>=0){want[(int)Layer.Leaves]=MathF.Max(want[(int)Layer.Leaves]*.6f,w.Canopy);if(w.Canopy>.65f&&w.District!="Downtown")space="woods";}
            if(w.Ear==Ear.Room)space=w.Room=="hall"?"hall":w.Room=="deck"?"deck":"room";
            if(w.Space!=null)space=w.Space;
            if(spaces.TryGetValue(space,out var s)&&s!=Place){Place=s;mix.Reverb.Go(s);}
            if(space=="street_brick"||space=="alley")mix.Reverb.Walls(MathF.Min(w.WallLeft,25),MathF.Min(w.WallRight,25));
            // the nearest big road
            float power=0,px=0;
            foreach(var l in map.Roads){
                float gx=MathF.Max(0,MathF.Max(l.X0-w.X,w.X-l.X1)),gy=MathF.Max(0,MathF.Max(l.Y0-w.Y,w.Y-l.Y1));if(gx*gx+gy*gy>4e6f)continue;
                float d=SoundMap.Nearest(l,w.X,w.Y,out float x,out float y,out _);
                // a line of cars falls 3 dB per doubling, plus what the air takes; closer than 130 m the single cars take over
                float p=l.Weight*100/MathF.Max(d,130)*MathF.Pow(10,-.0011f*d);power+=p;
                float side=d<1?0:((x-w.X)*MathF.Cos(w.Heading)+(y-w.Y)*MathF.Sin(w.Heading))/d;px+=p*side;
            }
            foreach(var l in map.Waters){
                float gx=MathF.Max(0,MathF.Max(l.X0-w.X,w.X-l.X1)),gy=MathF.Max(0,MathF.Max(l.Y0-w.Y,w.Y-l.Y1));
                l.D=gx*gx+gy*gy>8100?1e9f:SoundMap.Nearest(l,w.X,w.Y,out l.PX,out l.PY,out _);
            }
            float traffic=-13+13*Dsp.Sat(Dsp.Hours(w.Hour,6.2f,19.5f)+.45f*Dsp.Hours(w.Hour,19.5f,23.5f)+.35f*Dsp.Smooth(w.Hour,15.5f,16.5f)*(1-Dsp.Smooth(w.Hour,18,18.7f)));
            roadTo=power<1e-5f?-80:-37+10*MathF.Log10(power)+traffic+2.5f*w.Wet;roadPan=power<1e-5f?0:px/power*.55f;
        }
        // Silence is a sound too: now and then outside the centre everything takes a breath for some seconds.
        void Lulls(float dt){
            busy=MathF.Max(0,busy-dt/5);
            nextLull-=dt;if(nextLull<=0){lull=r.Range(7,14);nextLull=r.Range(60,140);}
            lull-=dt;float to=lull>0&&world.District!="Downtown"&&world.Rain<.2f?1:0;lullNow+=(to-lullNow)*Dsp.Ease(1.8f,dt);
        }
        void Bed(float dt){
            var w=world;float hour=w.Hour,dry=1-Dsp.Sat(w.Wet);
            float night=1-Dsp.Hours(hour,6,21);
            bool room=w.Ear==Ear.Room;
            // wind force: leaves answer from 1 m/s, a bare crown sings from 3
            float now=w.Wind*(.55f+.9f*w.Gust)*(1-.35f*night)*(1-.45f*lullNow),leaf=(1-w.Fallen)*L(Layer.Leaves),lay=w.Fallen*L(Layer.Leaves);
            float still=-4*lullNow;
            Set(0,-38+22*MathF.Log10(MathF.Max(now,.25f)/2.5f)-3*w.Wet,leaf,-14*Dsp.Smooth(now,5,10),dt,.5f);
            Set(1,-29+26*MathF.Log10(MathF.Max(now,.25f)/6),leaf*Dsp.Smooth(now,2.6f,6),0,dt,.6f);
            Set(2,-37+34*MathF.Log10(MathF.Max(now,.25f)/5),MathF.Max(lay,L(Layer.Bare))*Dsp.Smooth(now,1.4f,5),0,dt,.8f);
            Set(3,-37+32*MathF.Log10(MathF.Max(now,.25f)/3.5f),L(Layer.Open),0,dt,.7f);
            Set(4,-36+28*MathF.Log10(MathF.Max(now,.25f)/3.5f),L(Layer.Pine),0,dt,.8f);
            Set(5,roadLevel+still*.5f,L(Layer.Road),0,dt,1);
            float talkers=w.People*w.Talk;
            float crowd=talkers>=2.5f?-45+11*MathF.Log10(talkers/3):-90;
            Set(6,room?-90:MathF.Max(crowd,-40+20*MathF.Log10(MathF.Max(L(Layer.People),.001f))+Class(hour)),1,-9*w.Rain,dt,1);
            float dusk=Dsp.Hours(hour,18.3f,25.5f)*(1-.6f*Dsp.Smooth(hour<6?hour+24:hour,22,26));
            Set(7,-38,L(Layer.Insects)*dusk,-12*w.Rain-6*Dsp.Smooth(now,4,9)-2*lullNow,dt,2);
            bool shut=w.Ear==Ear.Car||room;
            float pour=w.Rain>.02f?16*MathF.Log10(w.Rain):-90;
            Set(8,-28+pour,MathF.Max(leaf,.35f*lay),0,dt,1);
            Set(9,-29+pour,1-.6f*L(Layer.Leaves),0,dt,1);
            Set(10,w.Kind!=null&&(w.Ear==Ear.Car||w.Ear==Ear.CarOpen)?(w.Ear==Ear.Car?-25:-33)+pour:-90,1,0,dt,.4f);
            Set(11,room?-33+pour:-90,1,0,dt,.5f);
            Set(12,room&&w.Room=="cafe"?-30+10*MathF.Log10(MathF.Max(.05f,.25f+.75f*Dsp.Hours(hour,8,21))):-90,1,0,dt,.5f);
            Set(13,room&&(w.Room=="cafe"||w.Room=="shop")?-44:-90,1,0,dt,.5f);
        }
        // Lectures end shortly before the hour and begin shortly after: the paths fill for a quarter of an hour.
        public static float Class(float hour){
            float m=(hour-MathF.Floor(hour))*60;float change=m>45?Dsp.Smooth(m,46,52):1-Dsp.Smooth(m,6,13);
            return -30+30*Dsp.Sat(Dsp.Hours(hour,8,18.5f)*(.45f+.55f*change)+.18f*Dsp.Hours(hour,18.5f,23));
        }
        void Set(int i,float level,float share,float more,float dt,float seconds){
            float to=share<.004f||level<-85?-90:level+more+(i<9?-duck*.8f:0)+20*MathF.Log10(share);
            if(snap)bedGain[i]=to;
            // glide in loudness, but do not crawl up from nothing
            float least=i>=10?to-15:-66;if(bedGain[i]<least&&to>least)bedGain[i]=least;
            bedGain[i]+=(to-bedGain[i])*Dsp.Ease(seconds,dt);
        }
        int gear75,flats75;
        float cut75,oldLoad75,stone75,body75,duck75=1,heat83,rattle83,air83;
        bool bag83,rolled83;
        internal int Partner83;
        static readonly string[] partners83={"cars/d83masonry00","cars/d83auto00","cars/d83tree00","cars/d83pole00","cars/d83hydrant00"};
        internal void RemoteImpact83(float x,float y,float speed){
            float gain=-4+14*Dsp.Sat(speed/27.78f);
            Once83("cars/d83auto00",x,y,.6f,gain,0);
            Once83("cars/d83body00",x,y,.6f,gain,.018f);
            if(speed>5)Once83("cars/d83crumple00",x,y,.6f,gain,.05f);
            if(speed>13)Once83("cars/d83glass00",x,y,.6f,gain-2,.09f);
        }
        internal void Impact83(float speed,int partner){
            Partner83=partner;
            float strength=Dsp.Sat(speed/27.78f);
            Bump(strength);
            float gain=-15+strength*15;
            Detail75(partners83[partner],gain,.013f);
            Detail75("cars/d83body00",gain,.024f);
            if(speed>1)Detail75("cars/d83plastic00",gain-3,.046f);
            if(speed>4)Detail75("cars/d83crumple00",gain,.071f);
            if(speed>9)Detail75("cars/d83parts00",gain-3,.17f);
            if(speed>13){
                Detail75("cars/d83glass00",gain,.083f);
                Detail75("cars/d83shards0",gain-4,.39f);
                Detail75("cars/d83drip0",gain-10,1.1f);
            }
            if(world.Roof83||world.Side83){Detail75("cars/d83roll0",gain+5);rolled83=true;}
            if(world.Ear!=Ear.Car)return;
            if(speed>4){Detail75("cars/d83belt0",-5);Detail75("cars/d83cargo0",gain,.12f);}
            if(!bag83&&speed>12.5f){bag83=true;Detail75("cars/d83bag0",1,.033f);}
        }
        bool brake75,water75,skid75;
        void Detail75(string key,float gain=0,float wait=0){
            int id=bank.Find(key);
            if(id>=0)Once(id,world.X,world.Y,.6f,gain,wait,r.Range(.965f,1.035f),true);
        }
        void Drive75(float dt){
            var w=world;
            bool on=w.Kind!=null&&w.EngineOn;
            bool sport=w.Kind==EngineKind.Flat75||w.Kind==EngineKind.Rally75||w.Kind==EngineKind.Eight;
            if(on&&(!wasOn||mix.Engine.Kind!=w.Kind)){
                Detail75(w.Kind==EngineKind.Diesel||w.Kind==EngineKind.Tractor75?"cars/startHeavy":
                    w.Kind==EngineKind.Twin||w.Kind==EngineKind.Single?"cars/startBike":sport?"cars/startSport":"cars/startSmall");
                if(w.Ear==Ear.Car)Detail75("cars/belt",-9,.38f);
                bag83=false;heat83=0;gear75=w.Gear75;flats75=w.Flats75;oldLoad75=0;cut75=0;
            }
            if(!on&&wasOn)Detail75("cars/stop",-3);
            if(on&&gear75!=w.Gear75){
                if(w.Load>.6f&&w.Speed>4&&w.Grounded)Detail75("cars/chirp",-12,.09f);
                if(w.Gear75<1||gear75<1)Detail75("cars/d83diff0",-7);
                gear75=w.Gear75;cut75=.105f;
                Detail75("cars/lever",-7);Detail75("cars/clutch",-4,.09f);
            }
            if(on&&oldLoad75>.5f&&w.Load<.24f&&w.Rpm>w.Redline*.4f){
                if(sport)Detail75("cars/pop",-2,.07f);
                if(w.Boost75>0)Detail75("cars/blow",-4);
            }
            if(on&&w.Brake75&&!brake75)Detail75("cars/brake",-5);
            if(on&&(w.Flats75&~flats75)!=0)Detail75("cars/burst",4);
            flats75=w.Flats75;brake75=w.Brake75;oldLoad75=w.Load;
            float slip83=MathF.Max(w.SlipFront,w.SlipRear);
            bool skid=on&&w.Grounded&&slip83>(skid75?.08f:.24f);
            if(skid&&!skid75&&!RoadVoice.Loose(w.GroundLeft))
                Detail75(w.Wet>.45f?"cars/d83cycle0":"cars/chirp",-14+4*Dsp.Sat(w.Load75)+6*slip83);
            if(rolled83&&w.Speed<.8f){rolled83=false;Detail75("cars/d83settle0",-3,.23f);}
            if(!on)air83=0;
            else if(!w.Grounded)air83+=dt;
            else{
                if(on&&air83>.13f)Detail75(air83>.8f?"cars/d83bottom1":air83>.42f?"cars/d83bottom0":"cars/d83bounce0",-5);
                air83=0;
            }
            rattle83=MathF.Max(rattle83*MathF.Exp(-5*dt),Dsp.Sat(w.Travel75*7)*.09f);
            heat83=Dsp.Sat(heat83+dt*(w.Brake75?w.Speed*.011f:-.07f));
            skid75=skid;cut75-=dt;body75-=dt;stone75-=dt;
            if(on&&w.Speed>2&&body75<=0&&w.Drop83>.11f){
                Detail75("cars/d83bounce1",-6);
                body75=.17f;
            }
            if(on&&w.Speed>2&&body75<=0&&w.Travel75>.075f){
                Detail75(w.Travel75>.19f?"cars/curb":"cars/thump",-4);
                if(w.Travel75>.14f||w.Kind==EngineKind.Old75)Detail75("cars/creak",-9,.06f);
                body75=.26f;
            }
            if(on&&w.Grounded&&stone75<=0&&w.Spin83>.15f&&(w.GroundLeft==Ground.Dirt||w.GroundRight==Ground.Dirt)){
                Detail75("cars/thump",-14+6*w.Spin83);stone75=r.Range(.19f,.48f);
            }
            if(on&&w.Speed>3&&w.Grounded&&stone75<=0&&(w.GroundLeft==Ground.Gravel||w.GroundRight==Ground.Gravel)){
                Detail75("cars/stones",w.Kind==EngineKind.Rally75?-2:-5);
                stone75=r.Range(.27f,.8f)/(1+slip83);
            }
            if(on&&w.Water75&&!water75&&w.Speed>2)Detail75("cars/puddle",1);
            water75=w.Water75;
            duck75+=((w.Speech75?.52f:1)-duck75)*Dsp.Ease(w.Speech75?.07f:.48f,dt);
            mix.Duck75=duck75;
        }
        void Vehicle(float dt){
            Drive75(dt);
            var w=world;var e=mix.Engine;var road=mix.Road;
            bool shut=w.Ear==Ear.Car;
            if(w.Kind!=null&&w.EngineOn&&(!wasOn||e.Kind!=w.Kind)){startClock=.72f;if(e.Kind!=w.Kind)e.Use(w.Kind);}
            if(wasOn&&(!w.EngineOn||w.Kind==null)){cool=70;coolClock=2;}
            wasOn=w.EngineOn&&w.Kind!=null;
            startClock-=dt;
            e.On=wasOn&&startClock<=0;e.Idle=w.Idle;e.Redline=w.Redline;
            e.Rpm=startClock>-.5f&&wasOn?MathF.Max(w.Rpm,w.Idle*(1.55f+startClock)):w.Rpm;     // it flares as it catches
            e.Load=cut75>0?w.Load*.12f:w.Load;
            e.Tune75=w.Tune75;
            road.Revs75=wasOn?Dsp.Sat(w.Rpm/w.Redline):0;road.Boost75=w.Boost75*road.Revs75*e.Load;
            road.Kind83=w.Kind;road.Flat83=w.Kind==null?0:w.Flats75;
            road.Lock83=w.Lock83;road.Spin83=w.Spin83;road.Abs83=w.Abs83;
            road.Reverse83=w.Gear75<0?1:0;road.Water83=w.Water75;road.Rattle83=wasOn?rattle83:0;
            road.Heat83=heat83;road.Brake83=w.Kind==EngineKind.Old75&&w.Brake75?1:0;
            road.Burn75=wasOn?w.Burn75:0;road.Load75=w.Load75;
            e.Inside=shut?1:w.Ear==Ear.CarOpen?.35f:0;e.Gain=Dsp.Db(w.Ear==Ear.Bike?1:0);
            mix.EngineSend=w.Ear==Ear.Outside||w.Ear==Ear.Bike||w.Ear==Ear.CarOpen?.35f:.04f;mix.RoadSend=shut?.02f:.12f;
            road.Speed=w.Kind!=null?w.Speed:0;road.SlipFront=w.Kind!=null?w.SlipFront:0;road.SlipRear=w.Kind!=null?w.SlipRear:0;road.Wet=w.Wet;road.Left=w.GroundLeft;road.Right=w.GroundRight;road.Grounded=w.Grounded;
            road.Inside=shut?1:w.Ear==Ear.CarOpen?.3f:0;road.Heavy=w.Heavy;road.Wind=w.Kind==null||w.Ear==Ear.Outside?0:shut?1:w.Ear==Ear.CarOpen?2:3;
            float v=MathF.Abs(w.Speed);
            loud=MathF.Max(-60,MathF.Max(loud-14*dt,wasOn?-34+13*w.Load+MathF.Min(10,v*.35f)+4*MathF.Max(w.SlipFront,w.SlipRear):-60));
            if(w.Kind!=null&&w.Indicator){tickClock-=dt;if(tickClock<=0){tickClock+=1f/3;if(tickClock<0)tickClock=1f/3;Tick();}}else tickClock=0;
            if(w.Kind!=null&&w.Wipers){wiperClock-=dt;if(wiperClock<=0){wiperClock=1.32f;Once(wiper,w.X,w.Y,1,0,0,1,true);}}
            if(cool>0){cool-=dt;coolClock-=dt;if(coolClock<=0){coolClock=r.Wait(1.6f*cool/70)+.08f;if(w.Kind==null)Once(cooling,w.X,w.Y,.5f,-3);}}
        }
        void Tick(){
            // tick and tock are the even and the odd variants
            int free=Slot(0);if(free<0)return;
            var s=bank.Sounds[tick];int v=(int)(r.Unit()*3)%3*2+tickSide;tickSide^=1;
            float g=Dsp.Db(s.Level-s.Lufs)*.707f;mix.Play(free,s,v,false,g*1.1f,g*.9f,20000,1,0);held[free]=new Held{key=-2,sound=tick,own=true,once=true,score=0,gain=0,rate=1};
        }
        void Events(float dt){
            var w=world;
            // hours: every tower with its own clock, a few seconds apart
            int h=(int)MathF.Floor(w.Hour);
            if(lastHour>=0&&h!=(int)lastHour&&MathF.Abs(w.Hour-lastHour)<.5f||lastHour>23.5f&&w.Hour<.5f){
                int strokes=h%12==0?12:h%12;
                foreach(var p in map.Points)if(p.Event=="hour"&&h%(int)p.Every==0&&h>=p.From&&h<=p.To&&Dist(p.X,p.Y)<1700)
                    for(int i=0;i<strokes;i++)Once(p.Index,p.X,p.Y,p.H,p.Gain+.8f*r.White(),p.Late+i*2.45f);
                for(int i=0;i<TrainHours.Length;i++)if(TrainHours[i]>=h&&TrainHours[i]<h+1)trainNext=i+1;
            }
            lastHour=w.Hour;
            Train(dt);
            // geese go over in the morning and before dusk
            flockClock-=dt*(Dsp.Hours(w.Hour,6.5f,10)*1.4f+Dsp.Hours(w.Hour,15.5f,18.8f)*1.6f+.25f*Dsp.Hours(w.Hour,10,15.5f))*(1-.9f*w.Rain)*L(Layer.Birds);
            if(flockClock<=0)Geese(r.Range(0,6.28f));
            if(flockLeft>0){
                flockLeft-=dt;fx+=fvx*dt;fy+=fvy*dt;flockCall-=dt;
                if(flockCall<=0){flockCall=r.Wait(4.2f)+.05f;Once(goose,fx+r.Range(-25,25),fy+r.Range(-25,25),70,2.5f*r.White(),0,r.Range(.9f,1.12f));}
            }
            foreach(var p in map.Points){
                if(p.Event!="now and then")continue;
                float dx=p.X-w.X,dy=p.Y-w.Y;if(dx*dx+dy*dy>160*160||(p.Clock-=dt*Dsp.Hours(w.Hour,p.From,p.To))>0)continue;
                p.Clock=p.Every*r.Range(.35f,1.6f);int calls=1+(int)(r.Unit()*r.Unit()*5);
                for(int i=0;i<calls;i++)Once(p.Index,p.X+r.Range(-6,6),p.Y+r.Range(-6,6),p.H,p.Gain+r.Range(-4,1),i*r.Range(.35f,.9f),r.Range(.92f,1.1f));
            }
            // a gust runs down the street and takes the leaves along
            fallClock-=dt*Dsp.Smooth(w.Wind*(.5f+w.Gust),2.2f,7)*(1-w.Wet)*L(Layer.Curb)*(.4f+w.Fallen);
            if(fallClock<=0){fallClock=r.Range(1.2f,5);if(w.Ear==Ear.Outside)Near(curb,1.5f,9,0,0,r.Range(-5,1),r.Range(.85f,1.2f));}
            if(w.Wet>.6f&&w.Rain<.15f&&L(Layer.Leaves)>.3f&&r.Unit()<dt*2.2f)Near(drip,1,9,0,0,r.Range(-8,0),r.Range(.8f,1.25f));
        }
        // A flock crosses near the player, coming from this bearing.
        public void Geese(float from){
            flockClock=r.Range(200,420);flockLeft=48;float side=r.Range(-90,90),a=from,sx=MathF.Sin(a),sy=-MathF.Cos(a);
            fx=world.X+sx*340-sy*side;fy=world.Y+sy*340+sx*side;fvx=-sx*15;fvy=-sy*15;flockCall=0;
        }
        void Train(float dt){
            if(map.Rail==null)return;var w=world;
            if(trainNext>0&&w.Hour>=TrainHours[trainNext-1]){trainNext=0;TrainGo(-300);}
            if(trainAt<-900)return;
            float was=trainAt;trainAt+=11*dt;
            if(trainAt>map.Rail.Length+900){trainAt=-1000;return;}
            foreach(float c in map.Crossings)if(was<c-320&&trainAt>=c-320){SoundMap.Along(map.Rail,Dsp.Clamp(trainAt,0,map.Rail.Length),out float x,out float y);if(Dist(x,y)>300)Once(trainHorn,x,y,5);}
        }
        // Heard far away only: the game has no train to show yet, so none is started within 350 m of the player.
        public bool TrainGo(float at){
            if(map.Rail==null)return false;
            float d=SoundMap.Nearest(map.Rail,world.X,world.Y,out _,out _,out _);if(d<350)return false;
            trainAt=at;return true;
        }
        void Spots(float dt){
            var w=world;if(w.Ear==Ear.Room&&w.Room!="cafe")return;
            for(int i=0;i<spots.Length;i++){
                ref readonly var s=ref spots[i];
                bool inside=s.layer==(int)Layer.People;                     // the cafe's own noises stand under People
                if(inside!=(w.Ear==Ear.Room))continue;
                float rate=s.rate*Dsp.Hours(w.Hour,s.from,s.to)*(inside?1:layers[s.layer]*(1-Dsp.Sat(w.Rain*2.5f)))*(s.wind>0?Dsp.Smooth(w.Wind*w.Gust,s.wind*.6f,s.wind*1.4f):1)*(1-lullNow);
                spotClock[i]-=dt*rate;
                if(spotClock[i]>0)continue;
                // If much has just happened, this one waits: events come in ones and twos with air between.
                if(busy>1.6f&&!inside){spotClock[i]=rate*r.Range(2,6);continue;}
                spotClock[i]=r.Wait(1);busy+=s.weight;
                Near(s.sound,s.near,s.far,s.low,s.high,r.Range(-3,2),r.Range(.95f,1.05f));
            }
        }
        void Near(int sound,float near,float far,float low,float high,float gain,float rate){
            float a=r.Range(0,6.2832f),d=MathF.Sqrt(r.Range(near*near,far*far));
            Once(sound,world.X+MathF.Sin(a)*d,world.Y-MathF.Cos(a)*d,r.Range(low,high),gain,0,rate);
        }
        float Dist(float x,float y){x-=world.X;y-=world.Y;return MathF.Sqrt(x*x+y*y);}

        // ---------- who may sound ----------
        // Loudness at the ear without the angle: level, distance, what is in the way, and the shell around the listener.
        float Heard(int sound,float x,float y,float h,float gain,float block,bool own,out float d,out float hz){
            var s=bank.Sounds[sound];float dh=h-world.Height;d=MathF.Sqrt((x-world.X)*(x-world.X)+(y-world.Y)*(y-world.Y)+dh*dh);
            hz=20000;if(own)return s.Level+gain;
            float level=s.Level+gain-20*MathF.Log10(MathF.Max(d,s.Near)/s.Ref);
            level-=30*Dsp.Smooth(d,s.Reach*.8f,s.Reach);
            hz=MathF.Min(20000,2.4e6f/(d+110));                              // the air takes the top: 11 kHz at 100 m, 4 at 500, 1.1 at 2 km
            // Round a corner the low notes still come.
            level-=block*11;hz*=1-.82f*block;hz=MathF.Max(hz,350);
            Shell(ref level,ref hz);return level;
        }
        void Shell(ref float level,ref float hz){
            switch(world.Ear){
                case Ear.Car:level-=14;hz=MathF.Min(hz,1100);break;
                case Ear.CarOpen:level-=4;hz=MathF.Min(hz,6500);break;
                case Ear.Bike:level-=6;hz=MathF.Min(hz,4200);break;
                case Ear.Room:level-=22;hz=MathF.Min(hz,650);break;
            }
        }
        void Add(int key,int sound,float x,float y,float h,float gain,float rate,bool own=false){
            if(count==list.Length)return;
            float level=Heard(sound,x,y,h,gain,Known(key),own,out _,out _);
            if(level<Floor||level<loud-Window)return;
            list[count++]=new Candidate{key=key,sound=sound,x=x,y=y,h=h,gain=gain,rate=rate,own=own,score=level+bank.Sounds[sound].Order};
        }
        float Known(int key){for(int i=0;i<held.Length;i++)if(held[i].key==key)return held[i].block;return 0;}
        struct Air83 {
            internal float X83,Y83,H83,Range83,Pitch83,Age83,Turn83,Damage83,Rate83,Flight83;
            internal bool Live83,Fall83,Wreck83,Light83,Broken83;
        }
        readonly Air83[] airFleet83=new Air83[16];
        internal void Silence83(int slot){if((uint)slot<airFleet83.Length)airFleet83[slot]=default;}
        internal void Rotor83(int slot,float x,float y,float height,float turn,float flight,float damage,float rate,bool light,bool falling,bool wreck,float dt,bool broken83=false){
            if((uint)slot>=airFleet83.Length||dt<=0)return;
            ref var a=ref airFleet83[slot];
            float dx=x-world.X,dy=y-world.Y,d=MathF.Sqrt(dx*dx+dy*dy+height*height);
            float radial=a.Live83?Dsp.Clamp((d-a.Range83)/dt,-72,72):0;
            float delay=d/343;
            float h=height+world.Height;
            if(light&&!a.Light83)Once83("cars/d83relay0",x,y,h,-9,delay);
            if(a.Live83&&damage>a.Damage83)Once83("cars/d83hitA0",x,y,h,1,delay);
            if(broken83&&!a.Broken83&&!falling&&!wreck)Once83("cars/d83pane0",x,y,h,-4,delay);
            if(falling&&!a.Fall83&&!wreck){
                Once83("cars/d83cough0",x,y,h,2,delay);
                Once83("cars/d83rise0",x,y,h,-1,delay+.18f);
                Once83("cars/d83alarm0",x,y,h,-9,delay+.34f);
            }
            if(wreck&&!a.Wreck83&&a.Live83){
                Once83("cars/d83wreck0",x,y,h,7,delay);
                Once83("cars/d83blades0",x,y,h,1,delay+.22f);
                Once83("cars/d83pane1",x,y,h,-3,delay+.09f);
            }
            // Aim at the earlier position while the sound travels.
            float vx=a.Live83?Dsp.Clamp((x-a.X83)/dt,-80,80):0,vy=a.Live83?Dsp.Clamp((y-a.Y83)/dt,-80,80):0;
            a.X83=x;a.Y83=y;a.H83=h;a.Range83=d;a.Age83+=dt;a.Live83=true;
            a.Pitch83=343/(343+radial);a.Turn83=turn;a.Flight83=flight;a.Rate83=rate;
            a.Damage83=damage;a.Fall83=falling;a.Wreck83=wreck;a.Light83=light;a.Broken83=broken83;
            airX83[slot]=x-vx*delay;airY83[slot]=y-vy*delay;
        }
        readonly float[] airX83=new float[16],airY83=new float[16];
        internal void Once83(string name,float x,float y,float h,float gain,float wait){
            int id=bank.Find(name);if(id>=0)Once(id,x,y,h,gain,wait,r.Range(.96f,1.04f));
        }
        void RotorLayer83(int i,int layer,string name,float weight,float pitch){
            if(weight<.018f)return;
            int id=bank.Find(name);if(id<0)return;
            ref var a=ref airFleet83[i];
            Add(3000+i*16+layer,id,airX83[i],airY83[i],a.H83,20*MathF.Log10(weight),pitch*a.Pitch83);
        }
        struct Signal83 {
            internal float X83,Y83,Until83,Gain83,Pitch83;
            internal int Id83;
            internal bool Crossing83;
        }
        readonly Signal83[] signals83=new Signal83[14];
        internal void SignalAt83(int i,float x,float y,int type,bool crossing,float duck){
            ref var v=ref signals83[i];
            int id=bank.Find(crossing?"cars/yelp":type==5?"cars/d83firetruck0":type==4?"cars/d83medic0":"cars/wail");
            if(id<0)return;
            if(crossing&&!v.Crossing83)Once83("cars/d83horn0",x,y,1,-2,0);
            v.X83=x;v.Y83=y;v.Id83=id;v.Crossing83=crossing;
            v.Until83=time+.18f;v.Gain83=20*MathF.Log10(MathF.Max(.01f,duck));
            v.Pitch83=.945f+.021f*(i%7);
        }
        void Signals83(){
            for(int i=0;i<signals83.Length;i++){
                ref var v=ref signals83[i];if(v.Until83==0)continue;
                if(v.Until83<time){Once83("cars/d83down0",v.X83,v.Y83,1,-5,0);v=default;continue;}
                Add(3300+i,v.Id83,v.X83,v.Y83,1,v.Gain83,v.Pitch83);
            }
        }
#if AMHERST_TESTS
        internal float Gain83(string prefix){
            float peak=0;
            foreach(var slot in mix.slots)if(slot.taken&&slot.sound!=null&&slot.sound.Name.StartsWith(prefix,StringComparison.Ordinal))
                peak=MathF.Max(peak,MathF.Max(slot.left,slot.right));
            return peak;
        }
#endif
        void Aircraft83(){
            for(int i=0;i<airFleet83.Length;i++){
                ref var a=ref airFleet83[i];if(!a.Live83||a.Age83<a.Range83/343)continue;
                float d=a.Range83,close=1-Dsp.Smooth(d,34,102),far=Dsp.Smooth(d,98,230);
                float high=Dsp.Sat(MathF.Abs(a.H83-world.Height)/MathF.Max(1,d));
                float pitch=MathF.Max(.3f,a.Rate83),gain=a.Rate83*(1+.3f*a.Flight83);
                bool alt=(i&1)!=0;
                RotorLayer83(i,0,alt?"cars/d83near1":"cars/d83near0",gain*close,pitch);
                RotorLayer83(i,1,alt?"cars/d83mid1":"cars/d83mid0",gain*(1-close-far)*1.52f,pitch);
                RotorLayer83(i,2,alt?"cars/d83far1":"cars/d83far0",gain*far*2.1f,pitch);
                RotorLayer83(i,3,"cars/d83wash0",high*high*close*gain*.82f,pitch);
                RotorLayer83(i,4,"cars/d83tail0",close*gain*.3f,pitch);
                RotorLayer83(i,5,"cars/d83turbine0",close*gain*.42f,pitch);
                RotorLayer83(i,6,"cars/d83turn0",a.Turn83*gain*(1-far),pitch);
                RotorLayer83(i,7,"cars/d83gust0",gain*close*(1-Dsp.Smooth(a.H83,10,31)),1);
                if(a.Damage83>.24f&&!a.Wreck83)RotorLayer83(i,8,"cars/d83steam0",.38f,1);
                if(a.Fall83&&!a.Wreck83)RotorLayer83(i,9,"cars/d83fall0",1.1f,1+1.6f*(1-pitch));
                if(a.Wreck83)RotorLayer83(i,10,"cars/d83flame0",.46f,1);
            }
        }
        void Collect(){
            count=0;var w=world;
            Aircraft83();Signals83();
            for(int i=0;i<Beds;i++){
                if(bedSound[i]<0||bedGain[i]<-66)continue;
                float level=bedGain[i],hz=20000;if(i<10)Shell(ref level,ref hz);
                if(level<Floor-8)continue;
                list[count++]=new Candidate{key=i,sound=bedSound[i],gain=bedGain[i],rate=1,own=i>=10,score=level+bank.Sounds[bedSound[i]].Order};
            }
            for(int i=0;i<w.Movers.Length;i++){
                ref var m=ref w.Movers[i];if(!m.Live)continue;
                float dx=m.X-w.X,dy=m.Y-w.Y,d=MathF.Sqrt(dx*dx+dy*dy)+.01f;if(d>260)continue;
                float toward=-(dx*(m.Vx-(w.Kind!=null?MathF.Sin(w.Heading)*w.Speed:0))+dy*(m.Vy+(w.Kind!=null?MathF.Cos(w.Heading)*w.Speed:0)))/d;
                float shift=343/(343-Dsp.Clamp(toward,-60,60)),v=MathF.Sqrt(m.Vx*m.Vx+m.Vy*m.Vy);
                if(v>1.5f)Add(MoverKeys+4*i,RoadVoice.Loose(m.Ground)?passGravel:w.Wet>.4f?passWet:passDry,m.X,m.Y,.3f,m.Gain-7.5f+30*MathF.Log10(v/13.9f),shift*(.8f+.2f*v/13.9f));
                if(m.Kind!=null&&m.Rpm>100){
                    int kind75=Array.IndexOf(EngineKind.All,m.Kind);
                    int id=kind75>=0?engineIds75[kind75]:-1;
                    if(id>=0){
                        int closer=0;
                        for(int j=0;j<w.Movers.Length&&closer<2;j++){
                            ref var other=ref w.Movers[j];if(!other.Live||j==i)continue;
                            float x=other.X-w.X,y=other.Y-w.Y;
                            if(x*x+y*y<(d-.01f)*(d-.01f))closer++;
                        }
                        m.Far75=closer>=2||d>45;
                        Add(MoverKeys+4*i+1,id,m.X,m.Y,.4f,m.Gain+1.6f+8*(m.Load-.65f)+(m.Kind==EngineKind.Hybrid?-5:0),shift*m.Rpm);
                    }
                    if(m.Kind==EngineKind.Tractor75&&v>.5f&&implement75>=0)
                        Add(MoverKeys+4*i+3,implement75,m.X,m.Y,.4f,-5,shift);
                }
                if(m.Skid83>.025f&&m.Kind!=EngineKind.Tractor75){
                    int tire83=bank.Find(m.Ground==Ground.Gravel?"cars/d83stones0":m.Ground==Ground.Grass?"cars/d83field0":
                        m.Ground==Ground.Dirt?"cars/d83soil0":w.Wet>.4f?"cars/d83slick0":"cars/d83slide0");
                    if(tire83>=0)Add(MoverKeys+4*i+3,tire83,m.X,m.Y,.3f,18*MathF.Log10(m.Skid83),shift);
                }
                if(m.Horn)Add(MoverKeys+4*i+2,horns[m.Fire75?"air":m.Kind==EngineKind.Diesel?"bus":m.Kind==EngineKind.Twin?"motorcycle":m.Kind==EngineKind.Single?"scooter":(i&1)==0?"car":"small"],m.X,m.Y,.8f,0,shift);
            }
            if(w.Kind!=null){
                if(w.Horn)Add(4000,horns[w.HornType],w.X,w.Y,.8f,0,1,true);
                if(w.Scrape>.02f){
                    string key83=w.GroundLeft==Ground.Gravel?"cars/d83grit0":w.GroundLeft==Ground.Grass?"cars/d83sod0":
                        w.Roof83?"cars/d83roof0":w.Side83?"cars/d83drag0":Partner83==1?"cars/d83side0":Partner83==3?"cars/d83rail0":"cars/d83wall0";
                    int sound83=bank.Find(key83);
                    if(sound83>=0)Add(4001,w.Hedge?scrapeHedge:sound83,w.X,w.Y,.6f,14*MathF.Log10(w.Scrape),.62f+.65f*Dsp.Sat(w.Speed/30),true);
                }
            }
            for(int i=0;i<map.Points.Count;i++){
                var p=map.Points[i];if(p.Event!=null)continue;
                var s=bank.Sounds[p.Index];float dx=p.X-w.X,dy=p.Y-w.Y;if(dx*dx+dy*dy>s.Reach*s.Reach)continue;
                float open=Dsp.Hours(w.Hour,p.From,p.To);if(p.To-p.From>=24)open=1;
                if(p.Index==leafBlower)open*=Blowing(i)*(1-Dsp.Sat(w.Rain*4));
                if(open<.02f)continue;
                Add(PointKeys+i,p.Index,p.X,p.Y,p.H,p.Gain+20*MathF.Log10(open),1);
            }
            for(int i=0;i<map.Waters.Count;i++){
                var l=map.Waters[i];if(l.D>85)continue;
                bool runs=l.Kind=="stream";Add(PointKeys+2000+i,runs?stream:shore,l.PX,l.PY,0,l.Gain+(runs?0:20*MathF.Log10(.4f+w.Wind*w.Gust*.35f)),1);
            }
            if(trainAt>-900){
                // nearest part of 700 m of wagons
                float d=SoundMap.Nearest(map.Rail,w.X,w.Y,out float x,out float y,out float along);float s=Dsp.Clamp(along,trainAt-700,trainAt);
                SoundMap.Along(map.Rail,Dsp.Clamp(s,0,map.Rail.Length),out x,out y);
                if(Dist(x,y)>250)Add(4002,trainRoll,x,y,2,0,1);
            }
        }
        // At most three leaf blowers at once in the whole town: who works changes every ninety minutes.
        float Blowing(int point){int n=0,me=-1;for(int i=0;i<map.Points.Count;i++)if(map.Points[i].Index==leafBlower){if(i==point)me=n;n++;}
            var pick=new Rng(world.Day*31+(int)(world.Hour/1.5f));int a=(int)(pick.Unit()*n)%n,b=(int)(pick.Unit()*n)%n,c=(int)(pick.Unit()*n)%n;return me==a||me==b||me==c?1:0;}
        // Ten times a second: the best continuous sounds get the voices, with a little loyalty to those already playing.
        void Choose(){
            const int most=21;                                                // eight voices stay for single sounds
            for(int i=0;i<count;i++)for(int j=0;j<held.Length;j++)if(held[j].key==list[i].key&&held[j].sound==list[i].sound&&!held[j].once)list[i].score+=4;
            int keep=Math.Min(most,count);
            for(int i=0;i<keep;i++){int b=i;for(int j=i+1;j<count;j++)if(list[j].score>list[b].score)b=j;var t=list[i];list[i]=list[b];list[b]=t;}
            Culled=count-keep;
            for(int j=0;j<held.Length;j++){
                if(held[j].key<0||held[j].once)continue;
                bool stay=false;for(int i=0;i<keep;i++)if(list[i].key==held[j].key&&list[i].sound==held[j].sound){stay=true;break;}
                if(!stay){mix.Stop(j);held[j].key=-3;}                        // fading; the slot comes back by itself
            }
            for(int i=0;i<keep;i++){
                ref var c=ref list[i];bool plays=false;
                for(int j=0;j<held.Length;j++)if(held[j].key==c.key&&held[j].sound==c.sound){plays=true;break;}
                if(plays)continue;
                int slot=-1;for(int j=0;j<held.Length;j++)if(mix.Free(j)){slot=j;break;}
                if(slot<0)break;
                var s=bank.Sounds[c.sound];
                held[slot]=new Held{key=c.key,sound=c.sound,x=c.x,y=c.y,h=c.h,gain=c.gain,rate=c.rate,own=c.own,score=c.score,block=c.key<Beds||c.own?0:world.Blocked(world.X,world.Y,c.x,c.y),blockAsked=time};
                Aim(ref held[slot],out float l,out float rr,out float hz,out float send);
                if(s.Set75!=null){
                    ref var m75=ref world.Movers[(c.key-MoverKeys)/4];
                    mix.slots[slot].Load75=m75.Load;mix.slots[slot].Far75=m75.Far75;
                }
                mix.Play(slot,s,0,c.key<Beds,l,rr,hz,c.rate,send);
#if AMHERST_TESTS
                if(s.Name.StartsWith("horn/",StringComparison.Ordinal))HornStarts23++;
#endif
            }
        }
        // A slot for a single sound: a free one, or that of the least important single sound playing.
        int Slot(float score){
            for(int j=0;j<held.Length;j++)if(mix.Free(j))return j;
            int worst=-1;float low=score;
            for(int j=0;j<held.Length;j++)if(held[j].key==-2&&held[j].score<low){low=held[j].score;worst=j;}
            if(worst>=0){mix.Stop(worst);held[worst].key=-3;}                 // this sound waits for the next frame
            return -1;
        }
        void Start(float dt){
            int n=0;
            for(int i=0;i<waiting;i++){
                var p=pending[i];p.wait-=dt;
                if(p.wait>0){pending[n++]=p;continue;}
                var s=bank.Sounds[p.sound];
                float level=Heard(p.sound,p.x,p.y,p.h,p.gain,0,p.own,out float d,out _),score=level+s.Order;
                if(level<Floor||level<loud-Window-6||p.wait<-.12f){Refused+=level<Floor?0:1;continue;}
                int same=0;for(int j=0;j<held.Length;j++)if(held[j].sound==p.sound&&held[j].key==-2&&!mix.Free(j))same++;
                if(same>=s.Most){Refused++;continue;}
                int slot=Slot(score);
                if(slot<0){pending[n++]=p;continue;}
                float block=p.own||d<4?0:world.Blocked(world.X,world.Y,p.x,p.y);
                held[slot]=new Held{key=-2,sound=p.sound,x=p.x,y=p.y,h=p.h,gain=p.gain,rate=p.rate,own=p.own,scene=p.scene,once=true,score=score,block=block,blockAsked=time};
                Aim(ref held[slot],out float l,out float rr,out float hz,out float send);
                int v=bank.Draw(p.sound,ref r);
                mix.Play(slot,s,v,false,l,rr,hz,p.rate,send,p.scene);
                loud=MathF.Max(loud,level-3);
            }
            waiting=n;
        }
        // Where it is, turned into two gains, a dulling and a share for the reverb.
        void Aim(ref Held q,out float left,out float right,out float hz,out float send){
            var s=bank.Sounds[q.sound];
            if(q.key>=0&&q.key<Beds){
                float level=q.gain;hz=20000;if(q.key<10)Shell(ref level,ref hz);
                float pan=q.key==5?roadPan:0,g=Dsp.Db(level-s.Lufs);
                left=g*(1-MathF.Max(0,pan)*.7f)*.75f;right=g*(1+MathF.Min(0,pan)*.7f)*.75f;send=0;return;
            }
            float heard=Heard(q.sound,q.x,q.y,q.h,q.gain,q.block,q.own,out float d,out hz);
            float amp=Dsp.Db(heard-s.Lufs);
            if(q.own){left=right=amp*.707f;send=world.Ear==Ear.Car?0:amp*.3f;hz=q.key==4001&&world.Ear==Ear.Car?2500:20000;return;}
            float dx=q.x-world.X,dy=q.y-world.Y,flat=MathF.Sqrt(dx*dx+dy*dy)+1e-3f,sin=MathF.Sin(world.Heading),cos=MathF.Cos(world.Heading);
            float side=(dx*cos+dy*sin)/flat,ahead=(dx*sin-dy*cos)/flat;
            side*=Dsp.Smooth(flat,.05f,2.2f)*.85f+.1f;                         // what is at one's feet is in the middle
            Dsp.Pan(side*.92f,out left,out right);left*=amp;right*=amp;
            if(ahead<0)hz=MathF.Min(hz,20000+9500*ahead);                      // behind the head
            // near: mostly the thing itself; far: mostly the place
            send=amp*Dsp.Sat(.22f+.55f*Dsp.Smooth(d,4,120)+.25f*q.block);
        }
        void Steer(float dt){
            Playing=0;int asked=0;float loudest=-60;
            for(int j=0;j<held.Length;j++){
                ref var q=ref held[j];
                if(q.key==-1)continue;
                if(mix.Free(j)){q.key=-1;continue;}
                Playing++;
                if(q.key==-3||q.sound==tick&&q.own)continue;
                if(q.key>=0)for(int i=0;i<count;i++)if(list[i].key==q.key&&list[i].sound==q.sound){q.x=list[i].x;q.y=list[i].y;q.h=list[i].h;q.gain=list[i].gain;q.rate=list[i].rate;break;}
                if(q.key<0||q.key>=Beds){
                    if(!q.own&&asked<4&&time-q.blockAsked>.3f){asked++;q.blockAsked=time;q.block+=(world.Blocked(world.X,world.Y,q.x,q.y)-q.block)*.7f;}
                    loudest=MathF.Max(loudest,Heard(q.sound,q.x,q.y,q.h,q.gain,q.block,q.own,out _,out _));
                }
                Aim(ref q,out float l,out float rr,out float hz,out float send);
                ref var s=ref mix.slots[j];s.left=l;s.right=rr;s.hz=hz;s.rate=q.rate;s.send=send;
                if(q.key>=MoverKeys&&q.key<MoverKeys+4*world.Movers.Length&&bank.Sounds[q.sound].Set75!=null){
                    ref var m75=ref world.Movers[(q.key-MoverKeys)/4];
                    s.Load75=m75.Load;s.Far75=m75.Far75;
                }
            }
            loud=MathF.Max(loud,loudest);
        }
    }
}
