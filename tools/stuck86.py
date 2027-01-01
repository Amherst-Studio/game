"""Use --king95 for junctions and way ends only. Add --before for the HEAD baseline."""
from pathlib import Path
import json, math, os, subprocess, sys, tempfile

def blob(path):
    return subprocess.check_output(['git','show','HEAD:'+path])

def source(name):
    p = 'Assets/Amherst/'+name+'.cs'
    return (blob(p) if '--before' in sys.argv else Path(p).read_bytes()).decode('utf8').replace('\r\n','\n')

fleet = blob('Assets/StreamingAssets/Cars18/fleet.bytes')
bodies = json.loads(fleet[8:8+int.from_bytes(fleet[4:8],'little')])['bodies']
rules = json.loads(blob('Assets/Resources/RoadRules.json'))
# Count distinct road pairs, including approaches whose closest points are between vertices.
def pairs99(roads, profiles):
    cells, pairs = {}, set()
    for rid, (_, kind, coords, *_) in enumerate(roads):
        direction, _, _, widths = profiles[rid][:4]
        if kind < 1 or not direction:
            continue
        points = list(zip(coords[::2], coords[1::2]))
        half = [w/2 for w in widths] if widths else [[2.85,4.3,5,5.9,7][kind]]*len(points)
        for i, (a,b) in enumerate(zip(points,points[1:])):
            size = math.dist(a,b)
            if not size:
                continue
            f = tuple(direction*(y-x)/size for x,y in zip(a,b))
            radius = max(half[i:i+2])
            rows = [range(math.floor((min(x,y)-radius)/144),math.floor((max(x,y)+radius)/144)+1)
                    for x,y in zip(a,b)]
            for u in rows[0]:
                for v in rows[1]:
                    bucket = cells.setdefault((u,v), [])
                    for oid, x, y, g, h, k in bucket:
                        if oid==rid or (oid,rid) in pairs or f[0]*g[0]+f[1]*g[1]>-.8:
                            continue
                        dx,dy = y[0]-x[0],y[1]-x[1]
                        def gap(t):
                            px = a[0]+(b[0]-a[0])*t-x[0]
                            py = a[1]+(b[1]-a[1])*t-x[1]
                            q = max(0,min(1,(px*dx+py*dy)/(dx*dx+dy*dy)))
                            return math.hypot(px-q*dx,py-q*dy)-half[i]*(1-t)-half[i+1]*t-h*(1-q)-k*q
                        # On each projection interval the gap is convex.
                        cuts = [0,1]
                        slope = (b[0]-a[0])*dx+(b[1]-a[1])*dy
                        for end in (x,y):
                            t = ((end[0]-a[0])*dx+(end[1]-a[1])*dy)/slope
                            if 0<t<1:
                                cuts.append(t)
                        cuts.sort()
                        for lo,hi in zip(cuts,cuts[1:]):
                            for _ in range(32):
                                l,r = (2*lo+hi)/3,(lo+2*hi)/3
                                if gap(l)<gap(r): hi=r
                                else: lo=l
                            if gap((lo+hi)/2)<0:
                                pairs.add((oid,rid))
                                break
                    bucket.append((rid,a,b,f,half[i],half[i+1]))
    return pairs

if '--map99' in sys.argv:
    routes = Path('Assets/StreamingAssets/Amherst/routes.bin')
    if not routes.exists():
        sys.exit(f"Missing {routes}. {sum(bool(r[0]) for r in rules['profile'])} one-way profiles lack coordinates.")
    pairs = pairs99(json.loads(routes.read_bytes())['roads'], rules['profile'])
    print(f'KING99 overlapping opposite one-way pairs: {len(pairs)}')
    assert (5079,5082) in pairs

assert pairs99([['',1,[0,0,0,20]],['',1,[10,20,0,0]],['',1,[15,20,15,0]]],
               [[1,2,30,[8.53,8.53]]]*3)=={(0,1)}

# The 40 mph marker by the first junction is on the first pavement profile.
widths = rules['profile'][0][3]
half = (widths[0]+widths[1])/4
assert rules['profile'][0][:3]==[0,2,40] and half<=4.2

path = 'Assets/Amherst/Facing18.cs'
before = subprocess.check_output(['git','show','HEAD:'+path], text=True)
after = source('Facing18')
def model(src, name):
    start = src.index('internal struct Steer79')
    code = src[start:src.index('        partial class Neighbor',start)]
    return code.replace('Steer79',name).replace('Mathf.', 'M.')

# Dry pavement. The ramp and generic steering checks use the original fixture.
support = r"""
using System;
using System.Diagnostics;
using System.Numerics;
using M = Math86;
struct Vector2 {
 public float x,y;
 public Vector2(float a,float b){x=a;y=b;}
 public static bool operator ==(Vector2 a,Vector2 b)=>(a-b).sqrMagnitude<1e-10f;
 public static bool operator !=(Vector2 a,Vector2 b)=>!(a==b);
 public override bool Equals(object obj)=>obj is Vector2 v&&x==v.x&&y==v.y;
 public override int GetHashCode()=>HashCode.Combine(x,y);
 public static Vector2 operator -(Vector2 a)=>new(-a.x,-a.y);
 public static Vector2 operator +(Vector2 a,Vector2 b)=>new(a.x+b.x,a.y+b.y);
 public static Vector2 operator -(Vector2 a,Vector2 b)=>new(a.x-b.x,a.y-b.y);
 public static Vector2 operator *(Vector2 a,float b)=>new(a.x*b,a.y*b);
 public static float Dot(Vector2 a,Vector2 b)=>a.x*b.x+a.y*b.y;
 public static Vector2 Lerp(Vector2 a,Vector2 b,float t)=>a+(b-a)*t;
 public float sqrMagnitude=>Dot(this,this);
 public float magnitude=>MathF.Sqrt(sqrMagnitude);
 public Vector2 normalized=>magnitude>1e-5f?this*(1/magnitude):default;
 public void Normalize()=>this=normalized;
}
class Math86 {
 public const float PI=MathF.PI,Deg2Rad=PI/180;
 public static float Tan(float v)=>MathF.Tan(v);
 public static float Atan(float v)=>MathF.Atan(v);
 public static float Atan2(float y,float x)=>MathF.Atan2(y,x);
 public static float Abs(float v)=>MathF.Abs(v);
 public static float Sin(float v)=>MathF.Sin(v);
 public static float Cos(float v)=>MathF.Cos(v);
 public static float Sqrt(float v)=>MathF.Sqrt(v);
 public static float Sign(float v)=>v<0?-1:1;
 public static float Min(float a,float b)=>MathF.Min(a,b);
 public static int Max(int a,int b)=>Math.Max(a,b);
 public static float Max(float a,float b)=>MathF.Max(a,b);
 public static float Clamp(float v,float a,float b)=>Math.Clamp(v,a,b);
 public static int Clamp(int v,int a,int b)=>Math.Clamp(v,a,b);
 public static float Clamp01(float v)=>Math.Clamp(v,0,1);
 public static int CeilToInt(float v)=>(int)MathF.Ceiling(v);
 public static float SmoothStep(float a,float b,float t)=>Lerp(a,b,t*t*(3-2*t));
 public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
 public static float MoveTowards(float a,float b,float d)=>a+Clamp(b-a,-d,d);
}
class Cars18 {
 static readonly (float,float,float,float)[] axles={""" + ','.join(
    '('+','.join(str(x[k])+'f' for k in ('front','back','length','tread'))+')' for x in bodies) + r"""};
 public static (float front,float back,float length,float tread) Body(int i)=>i==0?(1.35f,-1.25f,2.25f,1.5f):axles[i-1];
}
class Valley {public const float Wet=0,Time=0;public static float Hash01(int id,int seed)=>.999f;}
enum Drive10Surface {Asphalt}
class Wreck31Damage { public float Power=1,steeringOffset=0;public int Flats=0;public float[] wheel=new float[4]; }
class Homecoming {
 public float rain=0,Shape=1,LooseRear=0,GripX=1,Mass=1500,Brake=1800,SteerMax=34,ReverseTorque=520,Torque=800,ReverseFade=10,Fade=50,Power=120000;
 public float[] GripY={1,1},Radius={.32f,.32f};
 public Homecoming Tune18Row(int i)=>this;
 public Drive10Surface Drive10Under(Vector3 p,bool b)=>Drive10Surface.Asphalt;
 public void Drive10Grip(Drive10Surface s,float w,out float g,out float x,out float c,out float r){g=x=c=1;r=.01f;}
}
class Test {
 static Homecoming game=new();
"""
# Use the actual ramp envelope and stop calculation on an unobstructed road.
traffic = source('Crash8Traffic')
ramp = traffic[traffic.index('        const int RampPast'):traffic.index('        // A car that is out round')]
support += r"""
 class Side15Host {
  public static bool Side15RampsUp=true;
  public const float Side15RampWide=4.2f,Side15RampLen=13;
  public static Vector2[] Side15RampAt={new(0,0)},Side15RampWay={new(1,0)};
 }
 enum Duty22 { None }
 enum Move22 { Lane, Dwell, Merge }
 enum Driver22 { Local, Hurried, Careful, Senior71, Student, Visitor }
 struct Intent {
  public float cap,throttle71,yield89,stop89,brake71,coast71,acceleration71;
  public bool late71;
  public bool Priority;
  public Move22 move;
  public Driver22 driver;
  public float retry;
 }
 readonly System.Collections.Generic.List<Neighbor> traffic=new();
 static void Flash22(Neighbor c){}
 class Neighbor {
  public Intent manners22;
  public Duty22 duty22=Duty22.None;
  public int uid,deck=0,crash8=0,holding=-1,returnNode99=-1;
  public int planNode,exitStep,exitTo;public bool planned;public Road exit;
  public float traveled,walk12Hit=0,stuck,length=4.5f,width=1.85f;
  public bool ride14=false;
  public Vector2 lane,forward=new(1,0);
  public float speed,offset86,crash8Want,crash8Swerve;
  public bool curving=false,braking;
  public bool held=false,gone=false;public float holdFor=0;
  public int life21=0,waitUid62;
  public float recover79=0,pull22=0,hornIn=0,stops127Back,stops128Wait,stops128Refused;
  public int stops128Site,stops128Passes;
  public bool stops127Lead;
  public Vector2 stops127Exit,stops127Way;
  public string waitReason62;
  public TrafficWait meeting;

  public int crash8Past=RampPast;
 }
 static float BodyWidth(Neighbor c)=>c.width;
 static float BodyLength(Neighbor c)=>c.length;
 static float RampOncoming(Neighbor c,float step)=>step;
 void RampTest(float dt,float side){
  Side15Host.Side15RampAt[0]=new(0,side);
  Neighbor car=new(){lane=new(-45,0),speed=12};
  New s=default;Vector2 f=car.forward;
  float axis=-45;
  for(int i=0;i<15/dt&&car.lane.x<12;i++){
   car.speed=M.Min(12,car.speed+2.5f*dt);
   float step=RampRoom(car,car.speed*dt);
   axis+=step;var physical=car.lane;
   car.lane=new(axis,0);
   if(!RampAhead(car,0,out _,out car.crash8Want))car.crash8Want=0;
   car.crash8Swerve=M.MoveTowards(car.crash8Swerve,car.crash8Want,.7f*step);
   car.lane=physical;
   s.Lane79(ref car.lane,ref f,new(axis,car.crash8Swerve),new(1,0),step,0,dt,game);
   car.offset86=car.lane.y;
   if(M.Abs(car.lane.x)<8.75f)Check(M.Abs(car.lane.y-side)>3.025f,"ramp clearance");
  }
  Check(car.lane.x>=12,"ramp timeout");
 }
""" + ramp.replace('Mathf.', 'M.')
manners = source('Manners22')
queue = source('Traffic')
support += manners[manners.index('        static void Accelerate71'):manners.index('        bool Farm22')].replace('Mathf.', 'M.')
support += queue[queue.index('        // Solve v*t'):queue.index('        // Cars step')].replace('Mathf.', 'M.')
solid = source('TrafficSolid')
support += solid[solid.index('        static float BoxGap'):solid.index("        // A traffic car will")].replace('Mathf.', 'M.')
support += traffic[traffic.index('        static float Half22'):traffic.index('        // After the lane pose')].replace('Mathf.', 'M.')
support += solid[solid.index('        struct TrafficWait'):solid.index('        TrafficWait guideWait')]
probe = source('Stuck86Probe')
# Clear terrain for the two drivers. Extract the pair decision and shoulder distance.
if 'bool RearBlocked99' in solid:
    support += solid[solid.index('        bool RearBlocked99'):solid.index('        float Shoulder92')].replace('Mathf.', 'M.')
    support += queue[queue.index('        static float Right99'):queue.index('        float Split99')].replace('Mathf.', 'M.')
if 'void MeetPair92' in solid:
    support += solid[solid.index('        void MeetPair92'):solid.index('\n        }',solid.index('        void MeetPair92'))+10]
    support += 'float Shoulder92(Neighbor c,float travel){'+solid[solid.index('            return 1.2f;',solid.index('float Shoulder92')):solid.index('        void MeetPair92')]
    support += 'float Target92(Neighbor c)=>c.meeting.shoulder92;'
else:
    support += 'void MeetPair92(Neighbor go,Neighbor back){go.meeting.Meet(back.uid,true);back.meeting.Meet(go.uid,false);} float Target92(Neighbor c)=>0;'

life = source('TrafficLife')

# Run the actual routing, ring and crossing methods with controlled obstacle queries.
def method95(src, name):
    start = src.index("        " + name)
    return src[start:src.index("\n        }", start) + 10].replace("Mathf.", "M.")

if 'int ExitBlocker99' in life:
    support += r"""
 class Road { public Vector2[] points; }
 float ToNode(Neighbor c)=>7;
 float ExitSide71(Neighbor c,Road road,Vector2 p,float east)=>0;
 float Split99(Road road,int to,int step,Vector2 p,Vector2 dir,float side,float width)=>side;
 void TestExit99(){
  var c=new Neighbor{planned=true,planNode=20413,exitStep=1,exitTo=0,
    exit=new Road{points=new Vector2[]{new(0,0),new(3,0),new(18,0)}}};
  var o=new Neighbor{uid=47,lane=new(13,0),forward=new(-1,0)};
  traffic.Add(c);traffic.Add(o);
  Check(ExitBlocker99(c)==47,"nose inside first 12 m");
  o.lane=new(15,0);Check(ExitBlocker99(c)==0,"clear beyond 12 m");
  o.lane=new(1,2);o.forward=new(0,1);
  Check(ExitBlocker99(c)==47,"crossing at exit mouth");
  o.deck=1;Check(ExitBlocker99(c)==0,"separate decks");
  o.deck=0;o.speed=2;Check(ExitBlocker99(c)==0,"moving car");
  Console.WriteLine("PASS King99 exit sweep");
 }
"""
    support += method95(life,'int ExitBlocker99').replace('o.Facing','o.forward')
    support += life[life.index('        static bool Overlap'):life.index('        static float BodyLength')].replace('Mathf.', 'M.')
else:
    support += 'class Road{} void TestExit99(){}'

ring = (method95(solid, "void ResolveRing95") if "ResolveRing95" in solid
        else "void ResolveRing95(Neighbor c){}")  # The old pair timer has not elapsed at two seconds.
cross = method95(life, "bool Crosses")
if "out float room" not in cross:
    cross = cross.replace("Vector2 node){", "Vector2 node,out float room){room=999;")
support += r"""
#pragma warning disable CS0649
class Replay95 {
    class Road { public int id,type; public string name; public Vector2[] points; }
    class Neighbor {
        public int uid,waitUid62,step,exitStep,exitTo,turnKind,deck,duty22;
        public float speed,along; public bool curving,playerAhead,stream;
        public string waitReason62; public Vector2 lane,forward,Facing;
        public Road road,exit; public Wait meeting=new Wait();
        public int rings99,returnNode99,returnTo99,planAt,planNode,to,holding,want,bus30Leg=-1,manners22;
        public bool held,planned,gone;
        public float traveled,offset,recover79;
        public Vector2 position,exitPosition;
        public float[] arc=new float[CurveSteps+1];
        public Driver driver=new(),steer79=new();
    }
    class Driver { public void Reset(){} public void Start79(int side){} }
    const int CurveSteps=16;
    void FinishLane71(Neighbor c){}
    float SideOffset(Road r)=>0;
    float LaneProgress(Neighbor c,Vector2 p,float m)=>m;
    void PlanWay(Neighbor c){c.planned=true;c.planAt=c.to;Choose(c,0,c.to);}
    bool SameWay(Neighbor c)=>c.exit==c.road;
    float ToNode(Neighbor c)=>(c.position-c.road.points[c.to]).magnitude;
    float TurnEntry(Neighbor c)=>5;
    void Advance(Neighbor c,float m){}
    Vector2 TrafficLane(Neighbor c,Vector2 p,int to,out Vector2 d){d=c.forward;return p;}
    void CountTurn(Neighbor c){}
    bool StartCurve(Neighbor c)=>c.curving=true;
    float Coop16Nearest2(Vector2 p)=>0;
    void Indicate22(ref int blink,int side,float dt)=>blink=side;
    class Wait { public int blocker; public float left,back; }
    class Round { public Neighbor car; public bool HasCar; }
    class Duty22 { public const int None=0,Mail=1; }
    class Link { public int road,index; }
    class Node { public int first,count; }
    class Lane { public int count71; }
    class Controls { public int[] direction={1,1}; }
    class Data { public Road[] roads; public Controls controls=new Controls(); }
    class Valley { public static float Hash01(int id,int n){return .5f;} }
    Round[] rounds22=new Round[3];
    Data data=new Data();
    Node[] roadNodes={new Node{count=2}};
    Link[] roadLinks={new Link{index=1},new Link{road=1}};
    Lane[] lanes71={new Lane(),new Lane()};
    const int ChoiceLimit=32,PathSteps=13;
    const float PathStep=3;
    Link[] choice=new Link[32];int[] choiceStep=new int[32],choiceKind=new int[32];
    float[] choiceWeight=new float[32];
    bool Bus30Choose(Neighbor c,int i){return false;}
    bool DeadEnd(Road r,int i,int s){return false;}
    float ClassWeight(int t){return 1;}
    const int PoolCars=52;
    Neighbor[] traffic=new Neighbor[PoolCars];
    Vector2[] pathPoint=new Vector2[26],pathDir=new Vector2[26];
    Neighbor ById22(int id){foreach(var c in traffic)if(c!=null&&c.uid==id)return c;return null;}
    bool TrafficCanYield(Neighbor c){return true;}
    float BodyLength(Neighbor c)=>free<0?fleet[c.uid==5?7:9].length:4.6f;
    float BodyWidth(Neighbor c)=>free<0?fleet[c.uid==5?7:9].width:2;
""" + next(line for line in solid.splitlines() if "readonly Neighbor[] ring95=" in line) + r"""
    int winner,free;
    void MeetPair92(Neighbor a,Neighbor b){winner=a.uid;}
    Vector2 OnCurve(Neighbor c,float m,out Vector2 way){way=c.forward;return c.lane+way*m;}
    bool Obstacle22(Neighbor c,Vector2 p,Vector2 d){
        if(free>=0)return c.uid!=free;
        var o=traffic[c==traffic[0]?1:0];
        return Overlap(p,d,BodyLength(c)+.32f,BodyWidth(c)+.28f,
                       o.lane,o.forward,BodyLength(o),BodyWidth(o));
    }
    bool ParkedHitsCar(Vector2 p,Vector2 d,float l,float w){return false;}
    int errors;
    void Check(bool ok,string name){Console.WriteLine((ok?"PASS ":"FAIL ")+name);if(!ok)errors++;}
    public void Run(){
        var a=new Road{points=new[]{-new Vector2(1,0),new Vector2(0,0)}};
        var b=new Road{id=1,points=new[]{new Vector2(0,0),new Vector2(-4,3)}};
        data.roads=new[]{a,b};
        var driver=new Neighbor{road=a,step=1};
        Choose(driver,0,1);Check(driver.exit==b&&driver.exitStep==1,"legal acute exit");
        data.controls.direction[1]=-1;
        Choose(driver,0,1);Check(driver.exit==null,"wrong way rejected");
        b.points[1]=new Vector2(1,0);data.controls.direction[1]=1;
        Choose(driver,0,1);Check(driver.exit==b,"straight connector");
        driver.to=driver.planAt=1;driver.planned=driver.held=true;
        driver.position=new(-.05f,0);
        MoveCar(driver,.1f);
        Check(!driver.gone&&driver.exit==b&&driver.position.x<0,"held car keeps its exit");
        driver.held=false;MoveCar(driver,.1f);
        Check(driver.curving&&!driver.gone,"released car continues");
        driver=new Neighbor{road=a,to=1,step=1,position=new(-.05f,0)};
        MoveCar(driver,.1f);
        Check(driver.curving&&!driver.gone,"connector ends inside one step");
        data.controls.direction[1]=-1;
        driver=new Neighbor{road=a,to=1,step=1,position=new(-.05f,0)};
        MoveCar(driver,.1f);
        Check(driver.gone&&driver.manners22==3,"no legal exit has hazards");
        // Logged poses and fleet sizes. Extrapolate the tangent for the missing curve.
        traffic[0]=new Neighbor{uid=5,waitUid62=47,waitReason62="following",curving=true,
            lane=new(-9822.92f,6541.91f),forward=new(.61f,.79f)};
        traffic[1]=new Neighbor{uid=47,waitUid62=5,waitReason62="reserved",
            lane=new(-9821.81f,6548.94f),forward=new(-.45f,-.90f)};
        free=-1;
        for(int i=0;i<2;i++)traffic[i].Facing=traffic[i].forward.normalized;
        ResolveRing95(traffic[0]);
        Check(winner==47,"King Street reservation yields to 47");
        // Only 47 -> 93 is recorded in next74. Vary the unseen tail.
        int[] ids={47,93,11,24,30,37,85};
        for(int n=2;n<=ids.Length;n++){
            for(int i=0;i<n;i++)traffic[i]=new Neighbor{uid=ids[i],waitUid62=ids[(i+1)%n],
                waitReason62=i==1?"reserved":"following",forward=i%2==0?new Vector2(1,0):-new Vector2(1,0)};
            free=ids[n-1];winner=0;
            ResolveRing95(traffic[0]);Check(winner==free,"free car in ring of "+n);
            if(n>2){
                traffic[n-1].waitUid62=ids[1];winner=0;
                ResolveRing95(traffic[0]);Check(winner==0,"tail outside ring "+n);
            }
            traffic[n-1].waitUid62=0;winner=0;
            ResolveRing95(traffic[0]);Check(winner==0,"open queue "+n);
        }
        for(int i=0;i<PathSteps;i++){
            pathPoint[i]=new Vector2(1,0)*(i*3);pathDir[i]=new Vector2(1,0);
            pathPoint[i+PathSteps]=new Vector2(12,i*3-12);pathDir[i+PathSteps]=new Vector2(0,1);
        }
        traffic[1].lane=pathPoint[PathSteps];traffic[1].forward=new Vector2(0,1);
        float room;
        Check(Crosses(0,traffic[1],1,new Vector2(21,0),out room)&&room>0&&room+2.3f<11,
              "bumper stops before adjacent crossing");
        Test.Check(errors==0,"KING95");
    }
""" + method95(life,"void Choose") + method95(life,"void MoveCar") + ring + cross
support += life[life.index('        static bool Overlap'):life.index('        static float BodyLength')].replace('Mathf.', 'M.')
support += "}\n#pragma warning restore CS0649\n"

decision = life[life.index('                if(car.pull22==0&&'):life.index('                Crash8Offset(car,meters,dt);')]
support += 'void Decide92(Neighbor car,Vector2 lane,float meters){'+decision[decision.index('))')+2:]+'}\n'
if 'ServiceQueue92' not in traffic:
    old = life[life.index('                        float stop=RunUp89'):life.index('                    float queue=QueueSpeed(gap-space')]
    support += 'float ServiceQueue92(Neighbor car,Neighbor other,float gap,float lead,ref bool wait){float space=0;'
    support += old.rsplit('}',1)[0].replace('Mathf.', 'M.')+'return QueueSpeed(gap-space,lead);}'
support += 'static readonly Vector2 road92=new('+','.join(str(x)+'f' for x in rules['marker'][0][2:4])+');'
support += traffic[traffic.index('        void Crash8Offset'):traffic.index('            if(car.crash8Blend!=default')].replace('Mathf.', 'M.')+'}\n'


support += ' static readonly (float length,float width)[] fleet={'+','.join(
    f"({2*b['length']}f,{2*b['width']}f)" for b in bodies)+'};\n'
support += f' const float half92={half}f;\n'
support += r"""
 const bool coop16ServerOn=false;
 const float Life21Wait35=1;
 bool OwnRound16(Neighbor c)=>false;
 bool Unloading22(Neighbor c)=>c.manners22.move==Move22.Dwell;
 bool Parked86(Neighbor c)=>Unloading22(c)||c.gone;
 // Empty road fixture. No crash pair, pedestrians or audio listeners.
 enum Life21Stage { Idle }
 readonly Life21Stage life21Stage=Life21Stage.Idle;
 readonly Vector2 life21At=default;
 readonly (Neighbor car,int uid)[] life21Pair=new (Neighbor,int)[2];
 bool Life21Paired(Neighbor c)=>false;
 static Vector2 Life21Right(Vector2 dir)=>new Vector2(-dir.y,dir.x);
 static void Sound(Neighbor c,int sound,float volume){}
 bool Life21Leaving(Neighbor c)=>false;
 bool Life21Beside(Neighbor a,Neighbor b)=>false;
 float Life21Extra(Neighbor c)=>0;
 float Life21Round(Neighbor a,Neighbor b)=>float.PositiveInfinity;
 Neighbor Van92(){
  var van=new Neighbor{uid=4,crash8Past=0,length=fleet[11].length,width=fleet[11].width};
  van.manners22.move=Move22.Dwell;
  return van;
 }
 void Approach92(){
  Side15Host.Side15RampsUp=false;
  const float dt=.05f;
  Vector2 f=road92.normalized,right=new(-f.y,f.x);
  float lane=M.Min(1.77f,.44f*half92);
  var at=new Vector2(-3558.43f,12158.08f);
  var van=Van92();
  van.forward=f;van.lane=at+f*RunUp89(fleet[2].length,van.length);
  float worst=0,minGap=99;
  for(int shape=0;shape<fleet.Length;shape++)foreach(bool first in new[]{true,false})foreach(float vigor in new[]{0f,1f}){
   var body=fleet[shape];traffic.Clear();
   var car=new Neighbor{uid=1,length=body.length,width=body.width,crash8Past=0,speed=8,
    forward=f,lane=van.lane-f*30};
   var axis=car.lane-right*lane;
   car.manners22.cap=18;car.manners22.throttle71=1.55f+1.9f*vigor;
   car.manners22.brake71=6.4f+vigor;
   traffic.Add(first?van:car);traffic.Add(first?car:van);
   New steer=default;var facing=f;
   bool passed=false;float t=0;
   for(;t<24;t+=dt){
    car.manners22.retry-=dt;
    bool wait=false;
    float gap=Vector2.Dot(van.lane-car.lane,f);
    float cap=car.crash8Past!=0?PassSpeed89:gap<0?12:ServiceQueue92(car,van,gap,0,ref wait);
    Accelerate71(car,wait?0:cap,wait,dt);
    float roll=car.speed*dt;
    car.stuck=car.speed<.1f?car.stuck+dt:0;
    var actual=car.lane;
    axis+=f*roll;car.lane=axis+right*lane;
    Decide92(car,actual,roll);
    Crash8Offset(car,roll,dt);
    steer.Lane79(ref actual,ref facing,car.lane,f,roll,shape+1,dt,game);
    car.lane=actual;
    minGap=M.Min(minGap,BoxGap(actual,facing,body.length,body.width,van.lane,f,van.length,van.width,out _));
    if(gap< -12&&M.Abs(Vector2.Dot(actual-van.lane,right))<.4f){passed=true;break;}
   }
   Check(passed,$"approach {body} stuck={car.stuck} speed={car.speed} wait={car.waitReason62}");
   worst=M.Max(worst,t);
  }
  Console.WriteLine($"52 straight approaches: longest={worst:F2} minGap={minGap:F2}");
  Check(minGap>=.7f,"service clearance");
  Side15Host.Side15RampsUp=true;
 }
 void Solo92(){
  Side15Host.Side15RampsUp=false;
  var van=Van92();
  float lane=M.Min(1.77f,.44f*half92);
  Console.WriteLine($"road 0 half={half92} lane={lane} truck={fleet[11]} hatch={fleet[2]}");
  // The stopped body can lead its route target. No roll means Lane79 cannot close the error.
  foreach(float extra in new[]{0f,1.5f})foreach(float error in new[]{0f,1.1f})foreach(var body in fleet)
  foreach(Driver22 style in Enum.GetValues<Driver22>())foreach(bool first in new[]{false,true}){
   traffic.Clear();
   float stop=RunUp89(body.length,van.length);
   var car=new Neighbor{uid=1,length=body.length,width=body.width,crash8Past=0,
    lane=new(-stop-extra-error,0),stuck=0};
   car.manners22.driver=style;car.manners22.cap=18;
   traffic.Add(first?van:car);traffic.Add(first?car:van);
   bool brake=false;Check(ServiceQueue92(car,van,stop,0,ref brake)==0,"queue standstill");
   for(int tick=0;tick<85&&car.crash8Past==0;tick++){
    car.manners22.retry-=.05f;
    car.stuck+=.05f;
    Decide92(car,new(-stop-extra,0),0);
   }
   Check(car.crash8Past==4&&car.crash8Want>=-4.6f&&car.crash8Want<0,$"solo extra={extra} targetError={error} body={body}");
  }
  // A replenished oncoming lane can veto the same 11 m stop on every retry.
  traffic.Clear();
  var hatch=new Neighbor{uid=1,crash8Past=0,stuck=6,length=fleet[2].length,width=fleet[2].width};
  hatch.lane=new(-RunUp89(hatch.length,van.length),0);
  var opposing=new Neighbor{uid=9,lane=new(4,-2*lane),forward=new(-1,0),speed=10};
  traffic.Add(hatch);traffic.Add(van);traffic.Add(opposing);
  Crash8Round(hatch);
  Check(hatch.crash8Past==0&&hatch.waitReason62=="passing gap","unsafe opposing lane");
  opposing.lane=new(-24,-2*lane);
  for(int j=0;j<8;j++){hatch.manners22.retry-=.05f;Crash8Round(hatch);}
  Check(hatch.crash8Past==4,"oncoming tail cleared");
  Side15Host.Side15RampsUp=true;
 }
 void Queue92(){
  Side15Host.Side15RampsUp=false;
  var van=Van92();
  var cars=new Neighbor[3];
  for(int i=0;i<3;i++){
   cars[i]=new(){uid=i+1,length=fleet[2].length,width=fleet[2].width,stuck=5,crash8Past=0};
   traffic.Add(cars[i]);
  }
  traffic.Add(van);
  float run=RunUp89(cars[0].length,van.length);
  for(int i=0;i<3;i++){
   for(int j=i;j<3;j++)cars[j].lane=new(-run-7.25f*(j-i),0);
   for(int j=2;j>=i;j--)Crash8Round(cars[j]);
   Check(cars[i].crash8Past==4,"queue blocked");
   for(int j=i+1;j<3;j++)Check(cars[j].crash8Past==0,"jumped queue");
   cars[i].lane=new(30+10*(3-i),0);
   Crash8Round(cars[i]);
  }
  // Use the shot's 16:9 frustum and the retirement sphere on a level road.
  Vector2 way=new(1,0),goal=default,p=new(-9,Offset89(0,cars[0].width,van.width*.5f));
  Vector2 Life21Right(Vector2 v)=>new(-v.y,v.x);
  Vector3 World(Vector2 v,float h)=>new(v.x,h,v.y);
  void HoldCamera(Vector3 eye,Vector3 target,int angle){
   var forward=Vector3.Normalize(target-eye);
   var right=Vector3.Normalize(Vector3.Cross(forward,Vector3.UnitY));
   var up=Vector3.Cross(right,forward);
   float slope=M.Tan(angle*M.Deg2Rad*.5f);
   // The leader signaled back, so the second car can close up to the truck.
   for(int j=1;j<=2;j++){
    var to=new Vector3(-run-7.25f*(j-1),.9f,0)-eye;
    float z=Vector3.Dot(to,forward);
    bool Inside(Vector3 axis,float t)=>M.Abs(Vector3.Dot(to,axis))<=z*t+4*M.Sqrt(1+t*t);
    bool seen=z>=-4&&Inside(right,slope*16/9)&&Inside(up,slope);
    Console.WriteLine($"queued driver {j+1}: seen={seen} distance={114-run-(j-1)*7.25f:F1}");
    Check(seen,$"driver {j+1} eligible for retirement after 35 s");
   }
  }
  int k=9;_ = k;_ = goal;
""" + probe[probe.index('                    if(!shot'):probe.index('                        yield return Shot')].split('{',1)[1].replace('data.World(', 'World(') + """
  Side15Host.Side15RampsUp=true;
 }
""" + (r""" void King99(){
  var a=new Neighbor{uid=47,lane=new(-9818.46f,6554.14f)};
  var b=new Neighbor{uid=93,lane=new(-9820.98f,6547.21f)};
  var tail=new Neighbor{uid=85,lane=new(-9816.46f,6559.54f)};
  a.forward=tail.forward=(b.lane-a.lane).normalized;b.forward=-a.forward;
  b.holding=b.returnNode99=20413;
  traffic.Add(a);traffic.Add(b);traffic.Add(tail);
  foreach(bool swap in new[]{false,true}){
   if(swap)MeetPair92(a,b);else MeetPair92(b,a);
   Check(a.meeting.first==93&&b.meeting.yieldTo==47&&b.meeting.back>=12,"85 pins 47, 93 backs");
  }
  traffic.Add(new Neighbor{lane=b.lane-b.forward*6});
  MeetPair92(a,b);Check(b.meeting.back==0,"both pinned");
  float last=-1.75f;
  for(int i=0;i<=100;i++){
   float side=Right99(-1.75f,4.265f,2,i*.01f);
   Check(side>=last&&side+1<=4.265f,"King lane taper");last=side;
  }
  Check(2*last>2,"King opposing bodies clear");
  Console.WriteLine("PASS King99 47/93 with 85 behind, both orders, pinned pair and lane taper");
 }
""" if 'bool RearBlocked99' in solid else 'void King99(){}') + r"""
 void King92(){
  var leader=new Neighbor{uid=5};var peer=new Neighbor{uid=7,forward=new(-1,0)};
  ref var a=ref leader.meeting;ref var b=ref peer.meeting;a.blocker=7;b.blocker=5;
  for(int i=0;i<4;i++){
   if(i%2==1)MeetPair92(leader,peer);else MeetPair92(peer,leader);
  }
  Check(b.yieldTo==5&&b.back>5&&b.left>=6&&b.left<=10,"no shoulder retry");
  // Two opposite cars sharing a centerline with five meters clear behind.
  New go=default,back=default;
  Vector2 p=new(0,0),q=new(7.25f,0),f=new(1,0),r=new(-1,0);
  float x=0,y=q.x,shift=0,min=99;
  for(int j=0;j<320;j++){
   float roll=.05f*1.25f,reverse=M.Min(.05f*1.2f,M.Max(0,12.25f-y));
   y+=reverse;x+=roll;
   shift=M.MoveTowards(shift,Target92(leader),roll*.45f);
   back.Lane79(ref q,ref r,new(y,-Target92(peer)),new(-1,0),-reverse,3,.05f,game);
   go.Lane79(ref p,ref f,new(x,shift),new(1,0),roll,3,.05f,game);
   min=M.Min(min,BoxGap(p,f,fleet[2].length,fleet[2].width,q,r,fleet[2].length,fleet[2].width,out _));
   if(p.x>q.x+5)break;
  }
  Check(min>.15f&&p.x>q.x+5,"head-on clearance");
  Console.WriteLine($"King shared lane minGap={min:F2}");
  for(int t=0;t<161;t++){a.Tick(.05f,true);b.Tick(.05f,true);}
  Check(a.first==0&&b.yieldTo==0,"hazards never released");
 }
"""
support += r"""
 const float Walk12Brake=10;
 void Delivery(float dt,float length){
  Neighbor car=new(){uid=1,stuck=3},van=new(){uid=2,length=length,width=2.51f};
  float run=RunUp89(car.length,length),axis=-30;
  car.speed=8;car.manners22.throttle71=2;car.manners22.brake71=6.4f;
  for(int i=0;i<10/dt&&car.speed>0;i++){
   float room=-axis-run;
   bool brake=car.speed>3&&car.speed*car.speed>12*M.Max(0,room);
   Accelerate71(car,brake?0:QueueSpeed(room+7.25f,0),brake,dt);
   axis+=car.speed*dt;
  }
  Check(car.speed==0&&M.Abs(axis+run)<1,"stopped in pass range");
  run=-axis;
  float want=Offset89(0,car.width,van.width*.5f);
  car.lane=new(axis,0);car.manners22.cap=12;
  Vector2 right=new(0,1);
  bool Free()=>Clear89(car,van,run,want,right);
  Check(Free(),"empty opposing lane");
  Neighbor oncoming=new(){uid=3,lane=new(75,-3),forward=new(-1,0),speed=14};
  traffic.Add(oncoming);
  Check(!Free()&&oncoming.manners22.yield89==0,"oncoming has priority");
  oncoming.lane=new(240,-3);Check(Free(),"distant traffic");
  oncoming.lane=new(75,-3);car.stuck=20;
  Check(!Free()&&oncoming.manners22.yield89>0,"request yield");
  bool admitted=false;
  for(int i=0;i<12/dt&&!admitted;i++){
   ref var m=ref oncoming.manners22;
   float target=m.yield89>0?M.Min(14,YieldSpeed89(oncoming)):14;
   m.yield89-=dt;
   Accelerate71(oncoming,target,false,dt);
   oncoming.lane.x-=oncoming.speed*dt;oncoming.traveled+=oncoming.speed*dt;
   if(i%(int)MathF.Ceiling(.25f/dt)==0)admitted=Free();
  }
  Check(admitted&&oncoming.speed<.2f&&oncoming.lane.x>20,"oncoming stopped short");
  Check(Free()&&oncoming.manners22.yield89>5,"hold until clear");
  car.stuck=3;
  Check(Free(),"follower accepts a held gap");
  traffic.Add(new(){lane=new(3,-3),forward=new(-1,0),speed=8});
  Check(!Free(),"last car must clear");
  traffic.Clear();
  var first=new Neighbor{lane=new(axis+7,0)};
  traffic.Add(first);Check(!Free(),"no queue jumping");
  first.crash8Past=van.uid;first.lane=new(axis+12,want);
  Check(Free(),"next driver");
  New s=default;
  float shift=0,speed=0,gap=99;
  Vector2 f=car.forward;
  for(int i=0;i<18/dt&&axis<25;i++){
   Accelerate71(car,PassSpeed89,false,dt);speed=car.speed;
   float step=speed*dt;
   axis+=step;
   bool passing=axis<=Return89(car.length,length);
   shift=M.MoveTowards(shift,passing?want:0,step*(passing?.7f:M.Min(.42f,.1f+.3f*M.Abs(shift))));
   s.Lane79(ref car.lane,ref f,new(axis,shift),new(1,0),step,0,dt,game);
   gap=M.Min(gap,BoxGap(car.lane,f,car.length,car.width,default,van.forward,length,van.width,out _));
  }
  Console.WriteLine($"delivery dt={dt} length={length} gap={gap:F2} returned={car.lane.y:F2}");
  Check(gap>=.7f&&car.lane.x>22&&M.Abs(car.lane.y)<.4f,"delivery clearance and return");
 }
"""
bench = r"""
 static double TimeMODEL(){
  var cars=new MODEL[128];var p=new Vector2[128];var f=new Vector2[128];
  Array.Fill(f,new Vector2(0,1));
  long bytes=GC.GetAllocatedBytesForCurrentThread(),t=Stopwatch.GetTimestamp();
  for(int j=0;j<2000;j++)for(int i=0;i<128;i++)
   cars[i].Lane79(ref p[i],ref f[i],p[i]+new Vector2(.05f,.2f),new Vector2(0,1),.2f,i%6,.02f,game);
  var ms=Stopwatch.GetElapsedTime(t).TotalMilliseconds/2000;
  if(bytes!=GC.GetAllocatedBytesForCurrentThread())throw new Exception("allocation");
  return ms;
 }
"""
tests = r"""
 static void Check(bool pass,string label){if(!pass)throw new Exception(label);}
 static void Main(){
  try{Run();}catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}
 }
 static void Run(){
  new Replay95().Run();
  new Test().King99();new Test().TestExit99();
  if(Environment.GetCommandLineArgs().Length>1)return;
  int failures=0;
  foreach(var test in new Action[]{new Test().Approach92,new Test().Solo92,new Test().Queue92,new Test().King92}){
   try{test();Console.WriteLine(test.Method.Name+" passed");}
   catch(Exception ex){Console.WriteLine(test.Method.Name+" FAILED "+ex.Message);failures++;}
  }
  Check(failures==0,"VAN92");
  var track=new Amherst.RaceTrack23{step=5,length=1000,half=5,pace=new float[200],bend=new float[200]};
  Array.Fill(track.pace,15);Array.Fill(track.bend,.001f);
  var race=new Amherst.Race23(track,13,true);
  race.Retire();race.Obstacle(true,105,0,0);race.Run(.1f);
  race.Cars[0].along=100;race.Cars[0].across=0;race.Cars[0].speed=0;
  bool backed=false;
  for(int j=0;j<600;j++){
   var old=race.Cars[0];race.Step();var car=race.Cars[0];
   if(car.speed<0)backed=true;
   Check(car.along!=old.along||car.across==old.across,"lateral shift at rest");
   if(car.along>115)break;
  }
  Console.WriteLine($"rally backed={backed} along={race.Cars[0].along}");
  Check(backed&&race.Cars[0].along>115,"rally pass");
  foreach(float dt in new[]{.01f,.02f,.05f,1f/30}){
   foreach(float length in new[]{4.5f,7.5f,11.42f})new Test().Delivery(dt,length);
   foreach(float side in new[]{-2f,-1f,0f,1f})new Test().RampTest(dt,side);
   New s=default;Vector2 p=default,f=new(1,0);float speed=0;
   for(int i=0;i<100;i++)s.Lane79(ref p,ref f,new(0,3),new(1,0),0,0,dt,game);
   Check(p.sqrMagnitude==0&&f.x==1&&f.y==0,"stationary turn");
   s.Block79(p,1);bool reverse=false,forward=false;
   for(int j=0;j<8/dt;j++){
    var old=p;var dir=f;
    s.Drive79(ref p,ref f,ref speed,new(p.x+7,3),4,0,dt,game);
    float yaw=M.Abs(M.Atan2(dir.x*f.y-dir.y*f.x,Vector2.Dot(dir,f)));
    Check(yaw<=(p-old).magnitude/3.7f+.00001f,"spin");
    if(speed<0)reverse=true;
    if(reverse&&speed>0)forward=true;
   }
   Check(forward&&p.x>10&&M.Abs(p.y-3)<.5f,"reverse and rejoin");
   s=default;
   for(int j=0;j<6;j++)Check(s.Try86(default)==(j<5),"retry cap");
   Check(s.Try86(new(11,0)),"new obstacle");
   foreach(int sign in new[]{-1,1}){
    p=default;f=new(1,0);s=default;float axis=0,shift=0;
    for(int j=0;j<8/dt;j++){
     axis+=dt*1.5f;shift=M.Min(1.2f,axis*.45f);
     s.Lane79(ref p,ref f,new(sign*axis,shift),new(1,0),sign*1.5f*dt,0,dt,game);
    }
    Check(p.x*sign>10&&M.Abs(p.y-1.2f)<.2f,"yield to center lane");
   }
   Console.WriteLine($"dt={dt} four ramp offsets clear, stop yaw=0 reverse/rejoin, five retries, both rows clear");
  }
  TimeOld();TimeNew();var a=new double[11];var b=new double[11];
  for(int i=0;i<a.Length;i++){a[i]=TimeOld();b[i]=TimeNew();}
  Array.Sort(a);Array.Sort(b);
  Console.WriteLine($"128 Lane79 calls/step, median before={a[5]:F5} after={b[5]:F5} ms, allocated=0");
 }
}
"""
sdk = subprocess.check_output(['dotnet','--list-sdks'],text=True).splitlines()[-1]
ver, folder = sdk.split(' [')
base = Path(folder.rstrip(']'))
refs = sorted((base.parent/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net*'))[-1]
with tempfile.TemporaryDirectory(dir='.') as temp:
    tmp = Path(temp)
    cs = tmp/'test.cs'
    cs.write_text(support+model(before,'Old')+model(after,'New')+
                  bench.replace('MODEL','Old')+bench.replace('MODEL','New')+tests)
    dll = tmp/'test.dll'
    subprocess.run(['dotnet',base/ver/'Roslyn/bincore/csc.dll','-nologo','-optimize+',
                    '-out:'+str(dll),'Assets/Amherst/Race23.cs',*['-r:'+str(p) for p in refs.glob('*.dll')],cs],check=True)
    (tmp/'test.runtimeconfig.json').write_text('{"runtimeOptions":{"framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}')
    status = subprocess.run(['dotnet',dll]+(['king95'] if '--king95' in sys.argv else []),env=dict(os.environ,DOTNET_TieredCompilation='0')).returncode
sys.exit(status)
