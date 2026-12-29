using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Rally stages on gravel and mud, and three cars for them. Switch: -norally21 (also off in classic runs): then there
// are no stages, no lookup finds anything, no host starts, and every hook in an older file must do what it did before.
//
// WHO OWNS WHAT. This file is the contract: all four build against it, only the architect changes it.
//   cars   Rally21Cars.cs, StreamingAssets/Rally21/rally.bytes, Cars18, Fleet, Lots10, Radar15FleetNames, Course18:
//          bodies 13 to 15, their parked places, Lend21Cars, GiveBack21Cars, CarsReady.
//   drive  Rally21Drive.cs, Rally21Rows.cs, Drive10, Drive10Tyre, Drive10Fx, Handling, Drivetrain, Tune18, Vehicles13:
//          tyres on gravel and mud, PutBack21Drive, Wheels, Held.
//   track  Rally21Track.cs, Rally21Dress.cs, Groundwork, GroundKind in Hooks, GroundPaving, WorldData height, tree
//          removal, arches and what else stands beside the track. Rally21Drawn: At(), less what stays asphalt.
//   event  Rally21Event.cs, Rally21Notes.cs, Rally21Ghost.cs, Rally21Hud.cs, Rally21Probe.cs, map, radar, saving:
//          Running, Clock, Swept, Held on and off.
// A part never edits another part's file. Members added to Homecoming, Neighborhood and other old partial classes end in
// 21. Rally21 is built in its static constructor, perhaps on a tile worker: no Unity objects in here, and no static field
// initialiser elsewhere may use Stages. Who subscribes to an event here unsubscribes in the Dispose of their part.
//
// EXISTING ROADS stay as they are. Farm lies in the field beside lane 2378, North beside lane 2052, Power starts where lane
// 2364 ends, South ends before lanes 4622 and 2108 and leaves the crossing with 2116 and the rail trail paved. Only the
// farm drives 2283 (North) and 2358 (South) are gravel now: the town's records call them unpaved.
namespace Amherst
{
    public enum Rally21Soil:byte { None, Gravel, Mud }

    // From this distance on, up to the next section. loose: 0 swept hard .. 1 deep. drive: lies on an unpaved drive that is
    // drawn as asphalt today: the soil covers that drive's whole width, up to 6 m from the middle of the stage.
    public readonly struct Rally21Section
    {
        public readonly float from,loose;public readonly Rally21Soil soil;public readonly bool drive;
        public Rally21Section(float from,Rally21Soil soil,float loose,bool drive=false){this.from=from;this.soil=soil;this.loose=loose;this.drive=drive;}
    }

    // One stage. All distances are metres along the line, on the map (heights come from the game: GroundHeight, GroundPoint).
    public sealed class Rally21Stage
    {
        public int index,weather,body;           // weather as Valley.Weather, and hour: first run only. body: the car it suits
        public string key,name,about;
        public float half,length,start,finish,hour;   // half: half width. The line goes on behind the finish: room to stop
        public float gold,silver,bronze;         // seconds from start to finish
        public float[] splits;                   // two split gates between start and finish
        public Rally21Section[] sections;
        public Vector2[] line;                   // map points every Rally21.Step metres
        public float[] bend;                     // 1/m over 16 m, right is positive
        public float[] pace;                     // m/s, what the suggested car can do on flat ground: rivals, notes, test driver
        public Vector2 low,high;                 // bounds with the margin of Near

        public Vector2 Point(float along){
            float f=Mathf.Clamp(along/Rally21.Step,0,line.Length-1.001f);int i=(int)f;
            return Vector2.LerpUnclamped(line[i],line[i+1],f-i);
        }
        public Vector2 Way(float along){
            int i=Mathf.Clamp((int)(along/Rally21.Step),1,line.Length-3);
            return Vector2.LerpUnclamped(line[i+1]-line[i-1],line[i+2]-line[i],Mathf.Clamp01(along/Rally21.Step-i)).normalized;
        }
        public float Bearing(float along)=>WorldData.Heading(Way(along));
        // To the right of the line is positive.
        public Vector2 Beside(float along,float across){var w=Way(along);return Point(along)+new Vector2(-w.y,w.x)*across;}
        public float Bend(float along)=>bend[Mathf.Clamp(Mathf.RoundToInt(along/Rally21.Step),0,bend.Length-1)];
        public float Pace(float along)=>pace[Mathf.Clamp(Mathf.RoundToInt(along/Rally21.Step),0,pace.Length-1)];
        public ref readonly Rally21Section Section(float along){
            int i=sections.Length-1;while(i>0&&sections[i].from>along)i--;return ref sections[i];
        }
    }

    // What lies at a map point. across: metres to the right of the line.
    public struct Rally21Ground { public Rally21Soil soil;public float loose,along,across;public int stage; }

    // One wheel, filled by drive while WheelsOwned; else grounded stays false. wheel as in Valley: right front, left front, right
    // rear, left rear. slide: m/s of tread over ground; power: W burnt there; spin: m/s of tread less road speed.
    public struct Rally21Contact
    {
        public int wheel;public bool grounded;public Rally21Ground ground;
        public Vector3 point,normal,forward;public float load,slide,spin,power;
    }

    // Numbers of a tyre on a soil. peak: factor on the row's PeakX and PeakY. tail: loss of grip far behind the peak.
    // plough: extra push of the earth in front of a wheel that slides, as a share of its load.
    public struct Rally21Surface { public float grip,peak,shape,tail,rolling,plough; }

    // For the card, the map and the radar; the driving rows (Rally21Rows.cs) use the same power and mass.
    // drive: 0 front, 1 all, 2 rear. stand: the body shown while the car's own model is not there.
    public sealed class Rally21Car { public int body,drive,stand;public string name,about;public float kilowatt,mass; }

    public delegate void Rally21Touch(in Rally21Contact contact);

    public static partial class Rally21
    {
        public static readonly bool On;
        public const int Pippin=13,Vetta=14,Quabbin=15;
        public const float Step=2;               // of line, bend and pace
        public const float Margin=6;             // Near answers this far beyond the edge of a track
        public const float Clear=.8f;            // no trunk, post or wall nearer to the edge than this
        public const string SaveKey="amherst.rally21.v1";

        public static readonly Rally21Stage[] Stages;          // empty when off
        public static readonly Rally21Stage[] Courses;         // the stages, then the closed circuit, its lane and paddock (Circuit23.cs): ground only
        public static readonly Rally21Car[] Cars={
            new Rally21Car{body=Pippin,name="Pippin",about="Small, front-wheel drive",drive=0,kilowatt=108,mass=1150,stand=Cars18.Hatchback},
            new Rally21Car{body=Vetta,name="Vetta",about="Boxy, four-wheel drive",drive=1,kilowatt=170,mass=1310,stand=Cars18.Hatchback},
            new Rally21Car{body=Quabbin,name="Quabbin",about="Pickup, rear-wheel drive",drive=2,kilowatt=150,mass=1750,stand=Cars18.Pickup}};
        public static bool Is(int body)=>body>=Pippin&&body<=Quabbin;
        public static string Name(int body)=>Is(body)?Cars[body-Pippin].name:null;
        // cars sets this once bodies 13 to 15 are loaded. Until then a town car stands in.
        public static bool CarsReady;
        public static int Shown(int body)=>!Is(body)||CarsReady&&body<Cars18.Count?body:Cars[body-Pippin].stand;

        // ---- the run: written by event only, read by all
        public static int Running=-1;            // stage being driven, from the countdown until the finish; else -1
        public static float Clock;               // seconds since the start, penalties not included
        public static bool Held;                 // countdown: drive keeps the car in place, the engine may rev
        public static bool SkyHeld;              // the stage's own hour is on: it is no new day for shops, races and incomes
        public static float Swept=.5f;           // 0 first car on the road, all gravel still there .. 1 many went before

        // ---- wheels: written by drive every physics step
        public static readonly Rally21Contact[] Wheels=new Rally21Contact[4];
        public static bool WheelsOwned;
        // A wheel came down, or rolled on to another soil. For the first, load is that of the landing.
        public static event Rally21Touch Touched;
        // All four wheels are down again after more than .2 s: seconds in the air, m/s of fall.
        public static event Action<float,float> Landed;
        public static void Touch(in Rally21Contact c)=>Touched?.Invoke(in c);
        public static void Land(float air,float fall)=>Landed?.Invoke(air,fall);

        // ---- the ground. Safe on every thread, no allocation, about 1 us near a stage, nothing elsewhere: fine for wheels and
        // feet, too slow for every sample of a ground page (go along the runs of In() there).
        // Track under this point, all day long and for every car. False: not on a track, or on a stretch that stays paved.
        public static bool At(Vector2 map,out Rally21Ground g)=>Near(map,Margin,out g)&&g.soil!=Rally21Soil.None&&
            Mathf.Abs(g.across)<=Wide(in g);
        // Half the width of the soil there: wider than the track on an old drive.
        public static float Wide(in Rally21Ground g){
            var s=Courses[g.stage];return s.Section(g.along).drive?Mathf.Max(6,s.half):s.half;
        }
        // The nearest stage whose edge is within margin metres (at most Margin). Its soil may be None.
        public static bool Near(Vector2 map,float margin,out Rally21Ground g){
            g=default;g.stage=-1;
            bool inside=false;
            for(int s=0;s<Courses.Length;s++){
                var b=Courses[s];
                if(map.x>b.low.x&&map.y>b.low.y&&map.x<b.high.x&&map.y<b.high.y){inside=true;break;}
            }
            if(!inside||!bins.TryGetValue(Bin(map.x,map.y),out var run))return false;
            float best=1e9f;int hit=-1;float part=0;
            for(int k=run.x;k<run.x+run.y;k++){
                int id=pieces[k];var line=Courses[id>>16].line;int i=id&65535;
                float d=Gap(line[i],line[i+1],map,out float t);
                if(d<best){best=d;hit=id;part=t;}
            }
            if(hit<0)return false;
            var stage=Courses[hit>>16];float reach=stage.half+Mathf.Min(margin,Margin);
            if(best>reach*reach)return false;
            int at=hit&65535;var way=stage.line[at+1]-stage.line[at];var off=map-stage.line[at];
            g.stage=stage.index;g.along=(at+part)*Step;
            g.across=Mathf.Sqrt(best)*Mathf.Sign(way.x*off.y-way.y*off.x);
            ref readonly var section=ref stage.Section(g.along);
            g.soil=section.soil;
            // The cars that went before threw the loose stones to the sides.
            float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.5f,1,Mathf.Abs(g.across)/stage.half));
            g.loose=Mathf.Clamp01(Mathf.Lerp(section.loose*(1.3f-.6f*Swept),section.loose+.3f,edge));
            return true;
        }
        // How far along one stage a car is. Looks only within reach metres of the last answer: a stage passes close to
        // itself, and Near would jump there. across: to the right; also far off the track.
        public static float Along(int stage,Vector2 map,float last,float reach,out float across){
            var s=Courses[stage];var line=s.line;
            int a=Mathf.Clamp((int)((last-reach)/Step),0,line.Length-2),b=Mathf.Clamp((int)((last+reach)/Step),a,line.Length-2);
            float best=1e18f,part=0;int hit=a;
            for(int i=a;i<=b;i++){float d=Gap(line[i],line[i+1],map,out float t);if(d<best){best=d;hit=i;part=t;}}
            var way=line[hit+1]-line[hit];var off=map-line[hit];
            across=Mathf.Sqrt(best)*Mathf.Sign(way.x*off.y-way.y*off.x);
            return (hit+part)*Step;
        }
        // Stretches of stages in a 144 m cell (WorldData.Cell) and up to 8 m beyond their edge, or null: for the ground page,
        // the trees and the things beside the track. first and last are indices into line.
        public readonly struct Run { public readonly int stage,first,last;public Run(int s,int a,int b){stage=s;first=a;last=b;} }
        public static Run[] In(Vector2Int cell)=>cells.TryGetValue(cell,out var runs)?runs:null;

        // ---- tyres. Rally cars get the loose-surface curve; other cars keep the numbers Drive10Grip has for gravel, and mud
        // is new for all. wet 0..1.
        public static Rally21Surface Surface(int body,Rally21Soil soil,float loose,float wet){
            var s=new Rally21Surface{grip=1,peak=1,shape=1.35f,rolling=.013f};
            if(soil==Rally21Soil.Mud)s=new Rally21Surface{grip=Mathf.Lerp(.52f,.40f,wet),peak=3,shape=1.6f,tail=.02f,rolling=Mathf.Lerp(.06f,.085f,wet),plough=.12f};
            else if(soil==Rally21Soil.Gravel)s=Is(body)?
                new Rally21Surface{grip=Mathf.Lerp(.72f,.60f,loose)*(1-.06f*wet),// The pickup keeps the wide peak: its slide is held on the throttle, and with the narrow one it was not.
                    peak=body==Quabbin?Mathf.Lerp(2,2.8f,loose):Mathf.Lerp(1.7f,2.3f,loose),shape=1.65f,
                    tail=Mathf.Lerp(.12f,.04f,loose),rolling=Mathf.Lerp(.025f,.045f,loose),plough=.14f*loose}:
                new Rally21Surface{grip=Mathf.Lerp(.66f,.6f,wet),peak=2.2f,shape=1.22f,rolling=.035f};
            return s;
        }

        // Seconds from start to finish at the fastest speed on flat ground, and that speed at every point (into may be null).
        public static float Ideal(Rally21Stage s,Rally21Car car,float[] into){
            const float g=9.81f,Top=36;
            int n=s.line.Length;into??=new float[n];
            float wet=s.weather==2?.8f:0;
            for(int i=0;i<n;i++)into[i]=Mathf.Min(Top,Mathf.Sqrt(.8f*Hold(i)*g/Mathf.Max(1e-4f,Mathf.Abs(s.bend[i]))));
            int from=Mathf.RoundToInt(s.start/Step),to=Mathf.RoundToInt(s.finish/Step);
            for(int i=0;i<=from;i++)into[i]=0;
            float traction=car.drive==1?.92f:.58f;
            for(int i=from+1;i<n;i++){
                float v=into[i-1],push=Mathf.Min(traction*Hold(i)*g,car.kilowatt*850/car.mass/Mathf.Max(v,3))-.3f-.0004f*v*v;
                into[i]=Mathf.Min(into[i],Mathf.Sqrt(v*v+2*Step*Mathf.Max(.2f,push)));
            }
            for(int i=n-2;i>from;i--)into[i]=Mathf.Min(into[i],Mathf.Sqrt(into[i+1]*into[i+1]+2*Step*.8f*Hold(i)*g));
            float time=0;
            for(int i=from+1;i<=to;i++)time+=2*Step/(into[i]+into[i-1]);
            return time;
            float Hold(int i){
                ref readonly var part=ref s.Section(i*Step);
                return part.soil==Rally21Soil.Mud?Mathf.Lerp(.52f,.40f,wet):part.soil==Rally21Soil.None?.9f-.3f*wet:Mathf.Lerp(.72f,.60f,part.loose)*(1-.06f*wet);
            }
        }

        // ---- building
        const float BinSize=8;
        static readonly Dictionary<int,Vector2Int> bins=new Dictionary<int,Vector2Int>();
        static readonly int[] pieces;            // stage<<16 | index into its line
        static readonly Dictionary<Vector2Int,Run[]> cells=new Dictionary<Vector2Int,Run[]>();
        static int Bin(float x,float y)=>(Mathf.FloorToInt(x/BinSize)+4096)*8192+Mathf.FloorToInt(y/BinSize)+4096;
        static float Gap(Vector2 a,Vector2 b,Vector2 p,out float t){
            float x=b.x-a.x,y=b.y-a.y,u=p.x-a.x,v=p.y-a.y;
            t=(u*x+v*y)/Mathf.Max(1e-6f,x*x+y*y);t=t<0?0:t>1?1:t;
            u-=x*t;v-=y*t;return u*u+v*v;
        }
        static Rally21(){
            On=!Valley.Has("-norally21");
            Stages=On?new[]{Farm(),North(),South(),Power()}:Array.Empty<Rally21Stage>();
            Courses=On?new[]{Stages[0],Stages[1],Stages[2],Stages[3],Ring23(),Lane23(),Paddock23()}:Stages;
            var sorted=new List<(int bin,int piece)>();
            var found=new Dictionary<Vector2Int,List<Run>>();
            for(int s=0;s<Courses.Length;s++){
                var stage=Courses[s];stage.index=s;Complete(stage);
                float r=stage.half+Margin;
                for(int i=0;i+1<stage.line.Length;i++){
                    Vector2 a=Vector2.Min(stage.line[i],stage.line[i+1]),b=Vector2.Max(stage.line[i],stage.line[i+1]);
                    for(float x=Mathf.Floor((a.x-r)/BinSize)*BinSize;x<b.x+r;x+=BinSize)for(float y=Mathf.Floor((a.y-r)/BinSize)*BinSize;y<b.y+r;y+=BinSize)
                        sorted.Add((Bin(x+1,y+1),s<<16|i));
                    var from=WorldData.Cell(a-Vector2.one*(r+2));var to=WorldData.Cell(b+Vector2.one*(r+2));
                    for(int x=from.x;x<=to.x;x++)for(int y=from.y;y<=to.y;y++){
                        var key=new Vector2Int(x,y);
                        if(!found.TryGetValue(key,out var list))found[key]=list=new List<Run>();
                        int k=list.Count-1;
                        if(k>=0&&list[k].stage==s&&list[k].last==i)list[k]=new Run(s,list[k].first,i+1);
                        else list.Add(new Run(s,i,i+1));
                    }
                }
            }
            foreach(var entry in found)cells[entry.Key]=entry.Value.ToArray();
            sorted.Sort();
            pieces=new int[sorted.Count];
            for(int i=0;i<pieces.Length;i++){
                pieces[i]=sorted[i].piece;int bin=sorted[i].bin;
                bins[bin]=bins.TryGetValue(bin,out var run)?new Vector2Int(run.x,run.y+1):new Vector2Int(i,1);
            }
        }
        // The circuit beside Bay Road, the dirt lane to it and the gravel of its paddock (Circuit23.cs). They are ground
        // like a stage (soil, wear, no trees), and no stage: nothing of the timed events looks at them.
        static Rally21Stage Ring23()=>Short23("circuit",Circuit23.Half,Circuit23.Line(true),Circuit23.Sections());
        static Rally21Stage Lane23()=>Short23("circuit lane",Circuit23.AccessHalf,Circuit23.Access(),new[]{Part(0,Gravel,.3f)});
        static Rally21Stage Paddock23(){
            var a=WorldData.Direction(Circuit23.ArchBearing);var p=new Vector2[16];
            for(int i=0;i<p.Length;i++)p[i]=Circuit23.Paddock+a*(i*2-15);
            return Short23("paddock",Circuit23.PaddockHalf,p,new[]{Part(0,Gravel,.2f)});
        }
        static Rally21Stage Short23(string key,float half,Vector2[] line,Rally21Section[] sections)=>new Rally21Stage{key=key,name=key,about="",
            half=half,start=0,finish=(line.Length-3)*Step,weather=0,hour=13,body=Vetta,line=line,sections=sections};
        // Where a split arch can stand: no sharp bend (under 50 m) for 75 m before it, or its post stands where every car runs wide.
        static float Straight(Rally21Stage s,float at){
            float best=at,least=99;
            for(int k=0;k<=60;k++){
                float a=at+(k%2==0?k:-k-1)*Step,bent=0;       // the nearest such place, up to 120 m either way
                for(float d=-75;d<=20;d+=Step)bent=Mathf.Max(bent,Mathf.Abs(s.Bend(a+d)));
                if(bent<.019f)return a;
                if(bent<least-.002f){least=bent;best=a;}
            }
            return best;
        }
        static void Complete(Rally21Stage s){
            var p=s.line;int n=p.Length;s.length=(n-1)*Step;
            s.low=s.high=p[0];
            foreach(var q in p){s.low=Vector2.Min(s.low,q);s.high=Vector2.Max(s.high,q);}
            s.low-=Vector2.one*(s.half+Margin);s.high+=Vector2.one*(s.half+Margin);
            s.bend=new float[n];
            const int k=4;                       // two chords of 8 m
            for(int i=k;i<n-k;i++)s.bend[i]=Vector2.SignedAngle(p[i]-p[i-k],p[i+k]-p[i])*Mathf.Deg2Rad/(k*Step);
            s.splits=new[]{Straight(s,Mathf.Lerp(s.start,s.finish,.34f)),Straight(s,Mathf.Lerp(s.start,s.finish,.67f))};
            s.pace=new float[n];
            float ideal=Ideal(s,Cars[s.body-Pippin],s.pace);
            // Tune by hand once people have driven it. Steps of half a second.
            s.gold=Mathf.Round(ideal*1.12f*2)/2;s.silver=Mathf.Round(ideal*1.26f*2)/2;s.bronze=Mathf.Round(ideal*1.5f*2)/2;
        }
        // Points every 5 m in tenths of a metre: the first, then steps. A smooth curve through them, cut every 2 m.
        static Vector2[] Line(string packed){
            var words=packed.Split(' ');var p=new Vector2[words.Length+2];int x=0,y=0;
            for(int i=0;i<words.Length;i++){
                int c=words[i].IndexOf(',');
                x+=int.Parse(words[i].Substring(0,c),CultureInfo.InvariantCulture);y+=int.Parse(words[i].Substring(c+1),CultureInfo.InvariantCulture);
                p[i+1]=new Vector2(x*.1f,y*.1f);
            }
            int n=words.Length;p[0]=2*p[1]-p[2];p[n+1]=2*p[n]-p[n-1];
            var made=new List<Vector2>(n*3){p[1]};
            var last=p[1];float left=Step;
            for(int i=1;i<n;i++)for(int k=1;k<=20;k++){
                float t=k/20f,t2=t*t,t3=t2*t;
                var q=.5f*(2*p[i]+(p[i+1]-p[i-1])*t+(2*p[i-1]-5*p[i]+4*p[i+1]-p[i+2])*t2+(3*p[i]-p[i-1]-3*p[i+1]+p[i+2])*t3);
                float d=Vector2.Distance(last,q);
                while(d>=left){last=Vector2.Lerp(last,q,left/d);made.Add(last);d=Vector2.Distance(last,q);left=Step;}
                left-=d;last=q;
            }
            return made.ToArray();
        }

        // ---- the stages. Distances were measured on these lines: new points need new sections.
        const Rally21Soil None=Rally21Soil.None,Gravel=Rally21Soil.Gravel,Mud=Rally21Soil.Mud;
        static Rally21Section Part(float from,Rally21Soil soil,float loose,bool drive=false)=>new Rally21Section(from,soil,loose,drive);
        static Rally21Stage Farm()=>new Rally21Stage{key="farm",name="Farm",about="Mud in an open field. Room for mistakes",
            half=3.4f,start=24,finish=2170,weather=1,hour=10,body=Vetta,
            sections=new[]{Part(0,Gravel,.4f),Part(280,Mud,.5f),Part(1290,Gravel,.6f),Part(1560,Mud,.7f)},
            line=Line("20520,10020 50,7 49,5 50,3 50,3 50,0 50,0 50,-1 50,-2 50,-3 49,-3 50,-4 50,-3 50,-4 50,-3 50,-3 50,-3 50,-1 50,-1 49,0 50,2 50,3 50,5 50,6 49,8 49,10 49,11 48,12 49,12 48,13 48,13 48,13 49,12 48,12 49,11 49,10 49,8 50,7 49,6 50,6 50,6 49,6 50,6 49,8 49,8 49,10 49,12 48,15 47,16 46,19 46,20 46,20 45,21 45,21 46,20 47,18 47,16 48,14 49,10 50,6 49,1 50,-3 50,-6 49,-8 49,-10 49,-9 49,-10 50,-8 49,-6 50,-4 50,0 50,5 49,10 48,14 46,18 46,20 45,21 45,22 45,22 45,21 46,20 47,17 48,13 50,7 50,1 49,-5 49,-11 48,-14 47,-18 46,-19 45,-21 46,-21 45,-20 46,-19 47,-18 48,-14 49,-11 49,-6 50,-1 50,5 49,8 49,12 48,14 47,16 47,17 47,18 46,18 47,17 47,16 48,15 49,13 49,10 49,6 50,4 50,0 50,-4 49,-6 49,-10 48,-13 48,-16 46,-18 46,-21 44,-23 43,-25 42,-27 40,-30 38,-33 34,-36 29,-41 20,-45 6,-50 -10,-49 -20,-45 -25,-43 -28,-42 -28,-41 -26,-43 -21,-45 -15,-48 -4,-50 7,-49 15,-48 22,-44 27,-42 32,-39 36,-35 38,-32 41,-28 43,-26 44,-24 44,-23 44,-23 44,-25 41,-28 37,-33 30,-40 20,-46 9,-49 2,-50 -6,-50 -10,-48 -15,-48 -20,-46 -23,-44 -27,-42 -31,-39 -36,-36 -38,-31 -42,-27 -45,-23 -46,-18 -48,-15 -49,-10 -49,-8 -50,-4 -50,-2 -50,0 -50,2 -50,4 -49,7 -49,8 -49,11 -48,13 -47,16 -46,20 -45,23 -42,27 -40,30 -36,34 -33,38 -31,39 -29,40 -29,41 -30,40 -31,39 -34,37 -37,34 -40,29 -43,25 -46,20 -48,14 -49,10 -50,5 -50,0 -49,-6 -48,-13 -46,-21 -41,-28 -36,-34 -32,-39 -28,-41 -26,-43 -26,-42 -27,-42 -30,-41 -33,-37 -36,-35 -39,-30 -43,-27 -44,-22 -47,-18 -48,-13 -49,-9 -50,-3 -50,3 -49,8 -49,13 -46,18 -45,22 -42,26 -41,30 -38,32 -36,34 -34,37 -33,37 -32,39 -32,38 -33,38 -34,36 -38,33 -41,28 -46,20 -48,12 -50,3 -50,-4 -49,-10 -47,-16 -46,-20 -43,-25 -40,-30 -36,-34 -31,-40 -26,-42 -21,-45 -18,-47 -15,-48 -15,-48 -15,-47 -16,-48 -18,-46 -22,-45 -25,-43 -28,-42 -31,-38 -35,-36 -38,-33 -41,-28 -44,-23 -47,-17 -49,-9 -50,-1 -50,6 -49,10 -48,15 -47,15 -47,17 -48,15 -48,13 -49,8 -50,-1 -49,-11 -44,-23 -40,-30 -36,-34 -34,-37 -34,-37 -33,-37 -35,-36 -37,-34 -39,-31 -41,-27 -44,-24 -46,-21 -47,-17 -48,-12 -49,-9 -50,-5 -50,-1 -50,3 -49,7 -49,12 -48,15 -46,18 -45,22 -43,24 -42,28 -40,29 -39,32 -36,34 -35,36 -33,38 -30,40 -29,41 -26,42 -22,45 -20,46 -16,47 -13,48 -8,50 -5,49 0,50 5,50 8,49 13,49 17,47 21,45 26,42 31,40 36,34 41,29 45,22 48,15 49,10 49,8 49,8 49,9 48,14 46,21 39,30 33,37 27,42 24,44 22,45 22,45 23,44 28,42 33,37 38,33 42,25 46,20 48,15 49,10 49,7 50,2 50,0 50,-2 50,-5 49,-8 49,-10 48,-12 48,-16 47,-18 45,-21 44,-24 42,-26 41,-29 39,-30 39,-33 38,-32 38,-32 39,-31 41,-29 43,-25 46,-20 48,-13 49,-5 50,2 49,10 48,15 45,22 42,26 38,33 33,37 27,42 21,45 17,47 14,48 12,49 13,48 16,47 20,46 28,42 34,36 41,29 44,22 47,18 48,13 49,9 50,7 50,4 50,2 50,1 50,-1 50,-2 49,-4 50,-6 49,-8 49,-10 49,-12 47,-15 47,-18 45,-21 44,-24 42,-27 41,-29 39,-32 38,-32 38,-32 39,-32 40,-29 42,-27 44,-23 47,-18 48,-12 50,-7 50,-1 50,5 49,9 47,14 46,20 44,24 40,30 37,34 34,36 31,39 30,40 30,41 29,40 30,40 33,38 35,35 39,31 43,26 46,17 49,10 50,2 50,-5 49,-10 48,-14")};
        static Rally21Stage North()=>new Rally21Stage{key="north",name="North",about="Farm drive, field edge, then the woods",
            half=2.7f,start=24,finish=1440,weather=0,hour=16.5f,body=Vetta,
            sections=new[]{Part(0,Gravel,.3f,true),Part(262,Gravel,.5f),Part(780,Mud,.5f),Part(1000,Gravel,.6f),Part(1320,Gravel,.3f)},
            line=Line("-9750,-11920 47,16 48,15 48,14 48,12 49,11 50,7 49,4 50,0 50,-5 49,-9 48,-14 47,-17 46,-21 44,-23 43,-25 42,-26 41,-29 41,-30 39,-30 39,-32 38,-32 38,-33 39,-30 43,-25 45,-23 45,-22 45,-22 45,-22 45,-20 48,-16 48,-13 48,-15 46,-19 43,-25 42,-27 43,-26 43,-26 44,-23 44,-23 45,-22 45,-22 44,-23 45,-22 45,-22 45,-22 44,-22 45,-23 45,-22 44,-23 42,-27 38,-32 41,-29 45,-22 46,-19 48,-14 49,-9 50,-4 50,2 49,11 46,19 42,27 38,31 37,34 38,33 39,31 42,27 45,23 46,17 49,11 50,4 50,-2 49,-7 49,-12 47,-15 46,-19 46,-21 44,-23 44,-23 45,-23 45,-21 46,-21 46,-19 46,-19 46,-19 47,-18 46,-19 46,-20 45,-21 45,-22 44,-24 44,-23 44,-25 43,-24 44,-25 43,-24 44,-24 45,-22 45,-23 45,-21 45,-21 46,-20 46,-20 46,-19 47,-17 47,-16 48,-13 50,-8 50,-2 49,4 49,9 48,15 47,18 44,22 43,26 42,28 39,30 38,33 36,35 36,34 39,31 43,26 43,26 43,25 43,25 43,26 43,25 43,25 43,26 43,25 43,25 43,26 43,25 44,25 43,26 43,25 43,25 43,26 43,25 43,25 43,25 43,26 43,26 42,26 42,27 43,26 42,27 42,27 42,26 43,27 43,25 44,24 44,22 45,23 44,23 44,25 42,26 41,30 38,32 34,36 30,40 24,44 19,46 13,48 9,49 3,50 -1,50 -6,50 -10,48 -12,49 -6,50 2,50 4,49 4,50 5,50 4,50 4,49 5,50 4,50 4,50 5,49 4,50 5,50 4,50 4,50 5,49 2,50 -4,50 -14,48 -19,46 -26,42 -32,39 -33,37 -33,38 -34,37 -32,38 -30,40 -26,43 -21,45 -16,47 -12,49 -9,49 -8,49 -9,49 -13,48 -17,47 -21,46 -25,43 -30,40 -34,37 -38,32 -41,27 -45,22 -48,15 -49,8 -50,0 -49,-9 -47,-17 -43,-26 -41,-27 -44,-25 -44,-22 -45,-22 -45,-22 -45,-23 -45,-22 -45,-22 -44,-22 -45,-22 -45,-22 -45,-22 -45,-22 -44,-23 -44,-24 -43,-25 -44,-25 -43,-24 -43,-25 -44,-25 -43,-25 -43,-25 -44,-25 -43,-24 -43,-25 -44,-24 -45,-22 -46,-20 -47,-18 -46,-19 -46,-18 -47,-19 -46,-18 -46,-20 -45,-21 -44,-25 -42,-26 -42,-27 -42,-27 -42,-27 -43,-27 -43,-24 -45,-23 -44,-22 -46,-21 -46,-18 -48,-14 -48,-14 -48,-15 -45,-22 -38,-32 -31,-39 -25,-43 -23,-44 -23,-45 -23,-44 -23,-45 -23,-44 -25,-43 -29,-41 -32,-38 -38,-33 -40,-29 -35,-36 -22,-44 -12,-49 -10,-49 -12,-48 -16,-48 -18,-46 -19,-46 -20,-46 -22,-45 -22,-45 -21,-45 -22,-45 -21,-45 -22,-45 -22,-45 -21,-45 -22,-45 -22,-45 -21,-45")};
        static Rally21Stage South()=>new Rally21Stage{key="south",name="South",about="Narrow woods tracks and two hairpins",
            half=2.7f,start=30,finish=2044,weather=2,hour=13,body=Pippin,
            // 684 to 704: lane 2116 and the rail trail stay paved.
            sections=new[]{Part(0,Gravel,.4f),Part(160,Mud,.5f),Part(460,Gravel,.5f),Part(536,Gravel,.25f,true),Part(684,None,0),
                Part(704,Gravel,.5f),Part(1000,Mud,.6f),Part(1250,Gravel,.45f)},
            line=Line("-4175,25485 43,25 44,24 43,25 43,24 43,26 42,27 42,28 41,28 42,27 42,28 42,27 43,24 46,19 47,17 47,18 46,20 43,25 44,25 42,26 41,29 38,32 36,34 35,36 35,36 35,35 36,35 36,34 39,32 40,29 42,28 44,24 44,24 45,21 47,16 49,10 50,5 50,3 50,3 50,2 49,3 50,4 50,8 48,11 48,15 46,19 45,21 46,21 46,19 47,16 48,13 50,8 50,4 49,3 50,2 50,3 50,3 50,2 50,-2 48,-11 47,-18 44,-24 42,-28 39,-30 40,-30 40,-30 42,-27 45,-23 47,-15 50,-6 50,1 49,6 50,6 50,2 50,-1 49,-3 50,-2 50,-3 50,-1 50,2 50,5 49,7 50,6 49,7 50,6 49,7 50,6 49,7 50,6 49,7 50,7 50,6 49,3 50,0 50,-2 50,-1 50,-1 50,3 50,5 49,5 50,4 50,6 49,8 47,16 46,20 46,21 45,20 46,21 46,19 48,10 50,-6 48,-14 47,-15 48,-15 48,-14 49,-10 50,-4 50,-2 49,-2 50,-4 50,-5 50,-4 49,-5 50,-4 50,-5 50,-4 49,-5 50,-4 50,-5 49,-7 49,-13 47,-17 45,-20 45,-23 43,-25 40,-29 37,-34 36,-35 38,-32 42,-28 43,-24 47,-19 47,-14 50,-9 50,-2 49,5 49,12 46,19 43,25 43,25 47,17 49,10 49,9 49,9 49,9 50,10 49,7 50,5 49,4 50,3 50,3 50,4 50,3 50,2 50,0 50,-4 49,-5 50,-5 50,-5 49,-5 50,-5 50,-4 50,-1 49,8 45,20 37,34 30,40 24,44 22,45 22,45 21,45 21,45 22,45 21,45 21,46 16,47 11,49 8,49 8,49 8,50 8,49 8,49 10,49 15,48 18,47 19,46 19,46 19,46 20,46 24,44 28,41 28,42 28,41 28,41 28,42 28,41 28,41 28,42 29,40 32,39 35,35 32,39 26,42 21,46 16,47 12,48 11,49 11,49 12,48 16,48 20,45 25,43 32,39 37,33 43,25 48,14 50,4 49,-7 46,-20 39,-32 30,-39 23,-44 18,-47 15,-48 12,-48 10,-49 10,-49 8,-49 1,-50 -3,-50 -5,-50 -6,-49 -5,-50 -5,-50 -5,-50 -5,-49 -6,-50 -5,-50 -5,-49 -4,-50 -3,-50 0,-50 0,-50 -1,-50 -5,-50 -8,-49 -10,-49 -12,-48 -13,-48 -15,-48 -14,-48 -15,-48 -16,-47 -19,-46 -20,-46 -22,-45 -21,-45 -24,-44 -27,-42 -29,-41 -28,-41 -28,-41 -29,-41 -28,-41 -31,-40 -34,-37 -35,-35 -37,-34 -39,-31 -41,-28 -43,-26 -42,-27 -42,-26 -43,-27 -42,-26 -42,-27 -43,-26 -42,-27 -41,-29 -39,-31 -38,-31 -40,-31 -40,-29 -40,-30 -40,-30 -39,-32 -37,-33 -35,-36 -32,-38 -28,-42 -23,-44 -18,-47 -11,-48 -5,-50 1,-50 9,-49 15,-47 24,-44 31,-39 38,-33 43,-25 47,-16 50,-6 49,4 48,15 43,24 41,30 37,33 35,36 34,36 35,36 35,35 38,33 38,32 37,34 35,36 34,36 35,36 35,36 35,35 35,36 34,36 35,36 35,36 35,36 35,35 34,36 35,36 35,36 35,36 34,36 35,36 35,35 35,36 35,36 34,36 35,36 35,36 35,35 35,36 35,35 36,36 35,35 36,35 35,35 35,36 36,35 36,34 37,34 38,32 38,33 38,32 35,35 31,40 28,41 24,44 17,47 7,49 -1,50 -7,50 -13,48 -17,47 -18,46 -16,48 -13,48 -11,48 -6,50 -1,50 0,50 1,50 0,50 0,50 -1,50 -4,50 -7,49 -12,48 -15,48 -16,47 -16,48 -16,47 -16,47 -16,48 -15,47 -17,47 -20,46 -19,46 -17,47 -13,48 -9,50 -3,49 4,50 13,48 22,45 30,40 37,34 41,28 44,24 46,18 48,15 48,12 49,11 49,11 49,11 48,11 49,11 49,12 48,12 49,11 49,11 48,11 49,10 49,10 49,8")};
        static Rally21Stage Power()=>new Rally21Stage{key="power",name="Power",about="Crests and jumps under the open sky",
            half=3,start=24,finish=1768,weather=0,hour=17.5f,body=Quabbin,
            sections=new[]{Part(0,Gravel,.5f),Part(900,Gravel,.7f),Part(1400,Gravel,.85f)},
            line=Line("56571,-17849 -23,-44 -29,-41 -31,-39 -32,-39 -29,-40 -25,-44 -22,-44 -20,-46 -20,-46 -19,-46 -18,-47 -19,-46 -22,-45 -25,-43 -30,-40 -33,-37 -37,-34 -37,-33 -36,-34 -35,-36 -33,-38 -30,-40 -28,-41 -26,-43 -24,-44 -21,-45 -20,-46 -20,-45 -23,-45 -24,-44 -24,-43 -25,-44 -23,-44 -24,-44 -24,-44 -26,-42 -30,-40 -33,-37 -37,-34 -40,-30 -41,-28 -42,-28 -41,-28 -39,-31 -37,-34 -33,-37 -31,-40 -28,-41 -28,-41 -27,-42 -27,-42 -25,-43 -25,-44 -24,-43 -24,-44 -24,-44 -21,-45 -20,-46 -20,-46 -21,-45 -24,-44 -27,-42 -30,-40 -32,-38 -32,-39 -32,-37 -34,-37 -36,-35 -37,-33 -37,-34 -33,-38 -27,-42 -22,-45 -22,-44 -27,-42 -32,-38 -38,-33 -39,-31 -41,-28 -41,-29 -39,-31 -38,-33 -34,-36 -31,-40 -27,-41 -27,-42 -29,-41 -31,-39 -34,-37 -36,-34 -38,-33 -36,-34 -35,-36 -32,-39 -29,-40 -26,-43 -23,-44 -22,-45 -22,-45 -23,-44 -26,-43 -27,-42 -28,-41 -28,-41 -28,-42 -28,-41 -27,-42 -28,-42 -28,-41 -27,-42 -28,-41 -28,-41 -29,-41 -29,-41 -29,-41 -29,-40 -29,-41 -28,-42 -28,-41 -27,-41 -28,-42 -29,-41 -30,-40 -31,-39 -33,-37 -34,-37 -35,-36 -34,-37 -32,-38 -29,-40 -28,-42 -27,-42 -27,-42 -29,-40 -32,-39 -33,-37 -34,-37 -35,-36 -34,-36 -33,-37 -32,-39 -31,-39 -29,-40 -28,-42 -25,-43 -24,-44 -23,-44 -25,-44 -26,-42 -27,-42 -28,-42 -28,-41 -30,-40 -31,-39 -34,-36 -36,-35 -37,-33 -37,-34 -36,-35 -33,-37 -31,-40 -29,-40 -28,-42 -28,-41 -28,-41 -28,-41 -30,-41 -31,-39 -32,-38 -34,-36 -35,-36 -35,-36 -35,-35 -35,-36 -34,-36 -33,-38 -32,-38 -30,-40 -29,-41 -28,-42 -27,-41 -28,-42 -28,-41 -28,-42 -28,-41 -28,-41 -29,-41 -29,-41 -28,-41 -26,-43 -24,-43 -22,-45 -23,-45 -23,-44 -26,-43 -28,-41 -31,-39 -34,-36 -37,-33 -39,-32 -39,-32 -36,-34 -32,-38 -30,-41 -26,-42 -25,-43 -26,-43 -26,-43 -27,-41 -29,-41 -31,-39 -32,-38 -34,-37 -35,-36 -35,-36 -35,-35 -35,-36 -35,-35 -35,-37 -33,-37 -31,-39 -30,-40 -29,-41 -28,-40 -30,-41 -31,-39 -35,-35 -39,-32 -40,-29 -42,-28 -41,-29 -39,-31 -38,-32 -39,-31 -40,-30 -38,-32 -36,-35 -33,-38 -30,-39 -29,-41 -28,-41 -28,-42 -28,-41 -28,-41 -29,-41 -29,-41 -29,-41 -29,-41 -27,-41 -26,-43 -24,-44 -24,-44 -25,-43 -29,-40 -34,-36 -38,-33 -40,-31 -39,-31 -38,-32 -37,-33 -36,-35 -36,-35 -35,-35 -36,-36 -35,-35 -35,-35 -35,-35 -36,-36 -35,-35 -35,-36 -35,-36 -33,-37 -32,-38 -31,-40 -30,-40 -30,-40 -31,-38 -35,-36 -37,-34 -39,-31 -39,-30 -40,-31 -37,-33 -35,-36 -30,-40 -26,-43 -23,-44 -22,-45 -23,-44 -25,-43 -26,-43 -27,-42 -28,-41 -30,-40 -32,-39 -34,-36 -36,-35 -37,-33 -37,-34 -37,-34 -36,-34 -36,-35 -32,-38 -26,-43 -20,-45 -23,-45 -28,-41 -32,-38 -35,-36 -36,-35 -38,-32 -39,-31 -40,-30 -41,-28 -42,-28 -42,-27 -44,-22 -50,-1 -49,-2 -40,-28 -24,-44 -8,-49 1,-50 2,-50 -7,-49 -19,-46 -28,-41 -35,-37 -37,-32 -39,-31 -40,-31 -38,-32 -36,-35 -34,-36 -33,-38 -33,-38 -31,-38 -31,-39 -30,-40 -30,-41 -30,-39 -32,-39 -33,-37 -34,-36 -35,-36 -36,-35 -35,-36 -35,-35 -35,-35 -36,-36 -35,-35 -35,-36 -34,-36 -33,-38 -33,-38 -32,-38 -32,-38 -34,-37 -35,-35 -36,-35 -37,-33 -39,-32 -40,-30 -41,-29 -41,-28 -41,-28 -40,-30")};
    }

    // Starts by itself and calls the parts in the order cars, drive, track, event. A part that throws is logged once and gets
    // no more calls; the others go on. No part needs a hook in Hooks.cs for its start, tick, drawing or end.
    [DefaultExecutionOrder(81)]
    public sealed class Rally21Host:MonoBehaviour
    {
        Homecoming live;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(!Rally21.On)return;
            var go=new GameObject("Rally");DontDestroyOnLoad(go);go.AddComponent<Rally21Host>();
        }
        void Update(){
            var game=Homecoming.Game;
            if(game==null||!game.Side15Alive){End();return;}
            if(live!=game){End();live=game;live.Begin21();}
            live.Tick21(Valley.Paused?0:Valley.Dt);
        }
        void LateUpdate(){
            if(live!=null)live.Late21(Valley.Paused?0:Valley.Dt);
        }
        void OnDestroy()=>End();
        // The old game may be destroyed already: its plain fields still answer.
        void End(){if(live is null)return;var old=live;live=null;old.End21();}
    }

    public sealed partial class Homecoming
    {
        // ---- what each part supplies: implement those of your own part, in your own file; the rest compiles away.
        // Start once, Tick each frame (dt 0 while paused), Late after the camera is posed, Reset after a jump of more than
        // 90 m that the rally did not order (map, garage, load), Dispose at the end.
        partial void CarsStart21();partial void CarsTick21(float dt);partial void CarsLate21(float dt);partial void CarsReset21();partial void CarsDispose21();
        partial void DriveStart21();partial void DriveTick21(float dt);partial void DriveLate21(float dt);partial void DriveReset21();partial void DriveDispose21();
        partial void TrackStart21();partial void TrackTick21(float dt);partial void TrackLate21(float dt);partial void TrackReset21();partial void TrackDispose21();
        partial void EventStart21();partial void EventTick21(float dt);partial void EventLate21(float dt);partial void EventReset21();partial void EventDispose21();
        partial void Lend21Cars(int body,Vector2 map,float bearing);
        partial void GiveBack21Cars(Vector2 map,float bearing);
        // done: moved while rolling. Else (standing, or far away) PutBack21 parks the car there.
        partial void PutBack21Drive(Vector2 map,float bearing,float speed,ref bool done);

        // ---- for all parts, mostly for event. These three move the car at once: event calls them only behind its own short
        // fade, so that no jump and no snap between two poses is ever seen.
        // Sit in a rally car on loan, standing at this place. The car they came in is kept and GiveBack21 puts them in it
        // again. A second call changes the car on loan. False: not possible now.
        internal bool Lend21(int body,Vector2 map,float bearing){
            if(!Rally21.On||!Rally21.Is(body)||down21[0]||!CanLend21)return false;
            Lend21Cars(body,map,bearing);
            lent21=body;seen21=player;return true;
        }
        internal bool GiveBack21(Vector2 map,float bearing){
            if(lent21<0)return false;
            GiveBack21Cars(map,bearing);
            lent21=-1;seen21=player;return true;
        }
        int lent21=-1;                           // cars sets it to -1 when the player walks away from the car
        internal int Lent21=>lent21;             // body on loan, or -1
        // The body being driven: 0 and up a street body, -1 the coupe, -2 the GT. For Surface() and the card.
        internal int Body21=>street13Other&&!walking?lent21>=0&&street13Type==Rally21.Shown(lent21)?lent21:street13Type:FleetOwn78?OwnShape78:touring?-1:-2;
        // The car back on the track, on its wheels, facing along it, rolling at this speed: a rewind, a reset, the start line.
        // Damage stays. across: metres to the right of the line.
        internal void PutBack21(int stage,float along,float speed,float across=0){
            var s=Rally21.Stages[stage];Set21(s.Beside(along,across),s.Bearing(along),speed);
        }
        internal void SetPlace21(Vector2 map,float bearing)=>Set21(map,bearing,0);
        void Set21(Vector2 map,float bearing,float speed){
            bool done=false,far=(map-player).sqrMagnitude>150*150;
            PutBack21Drive(map,bearing,speed,ref done);
            if(!done){
                ParkPhysics();                   // Motor picks the car up again from these
                player=lastPose=map;floor=null;heading=bodyAngle=yaw=bearing;gaze=pitch=0;this.speed=speed;
                crash8Flipped=0;crash8Told=false;
            }
            if(far)town.Stream(player,true);
            seen21=player;
        }

        // ---- run by Rally21Host
        readonly bool[] down21=new bool[4];
        static readonly string[] part21={"cars","drive","track","event"};
        Vector2 seen21;
        internal bool Up21(int part)=>Rally21.On&&!down21[part];      // 0 cars, 1 drive, 2 track, 3 event
        void Fault21(int part,Exception e){
            if(down21[part])return;
            down21[part]=true;
            Debug.LogWarning("AMHERST rally "+part21[part]+" disabled: "+e.Message);Debug.LogException(e);
            if(part==1){Rally21.WheelsOwned=false;for(int i=0;i<4;i++)Rally21.Wheels[i].grounded=false;}
            if(part==3){Rally21.Running=-1;Rally21.Held=Rally21.SkyHeld=false;}
        }
        internal void Begin21(){
            seen21=player;
            try{CarsStart21();}catch(Exception e){Fault21(0,e);}
            try{DriveStart21();}catch(Exception e){Fault21(1,e);}
            try{TrackStart21();}catch(Exception e){Fault21(2,e);}
            try{EventStart21();}catch(Exception e){Fault21(3,e);}
            float all=0;foreach(var s in Rally21.Stages)all+=s.length;
            Debug.Log("AMHERST rally ready: "+Rally21.Stages.Length+" stages, "+Mathf.RoundToInt(all)+" m, own cars "+Rally21.CarsReady);
        }
        internal void Tick21(float dt){
            if((player-seen21).sqrMagnitude>90*90){
                if(!down21[0])try{CarsReset21();}catch(Exception e){Fault21(0,e);}
                if(!down21[1])try{DriveReset21();}catch(Exception e){Fault21(1,e);}
                if(!down21[2])try{TrackReset21();}catch(Exception e){Fault21(2,e);}
                if(!down21[3])try{EventReset21();}catch(Exception e){Fault21(3,e);}
            }
            seen21=player;
            if(!down21[0])try{CarsTick21(dt);}catch(Exception e){Fault21(0,e);}
            if(!down21[1])try{DriveTick21(dt);}catch(Exception e){Fault21(1,e);}
            if(!down21[2])try{TrackTick21(dt);}catch(Exception e){Fault21(2,e);}
            if(!down21[3])try{EventTick21(dt);}catch(Exception e){Fault21(3,e);}
        }
        internal void Late21(float dt){
            if(!down21[0])try{CarsLate21(dt);}catch(Exception e){Fault21(0,e);}
            if(!down21[1])try{DriveLate21(dt);}catch(Exception e){Fault21(1,e);}
            if(!down21[2])try{TrackLate21(dt);}catch(Exception e){Fault21(2,e);}
            if(!down21[3])try{EventLate21(dt);}catch(Exception e){Fault21(3,e);}
        }
        internal void End21(){
            try{EventDispose21();}catch(Exception e){Debug.LogException(e);}
            try{TrackDispose21();}catch(Exception e){Debug.LogException(e);}
            try{DriveDispose21();}catch(Exception e){Debug.LogException(e);}
            try{CarsDispose21();}catch(Exception e){Debug.LogException(e);}
            Rally21.Running=-1;Rally21.Held=Rally21.WheelsOwned=Rally21.SkyHeld=false;Rally21.Swept=.5f;lent21=-1;
        }
    }
}
