"""Run from the worktree root with Python and the installed .NET SDK. No Unity."""
from pathlib import Path
import os, subprocess, tempfile

path = 'Assets/Amherst/Facing18.cs'
before = subprocess.check_output(['git','show','HEAD:'+path], text=True)
after = Path(path).read_text()
def model(src, name):
    start = src.index('internal struct Steer79')
    code = src[start:src.index('        partial class Neighbor',start)]
    return code.replace('Steer79',name).replace('Mathf.', 'M.')

# Fleet and surface assets are external. Use fixed dimensions and dry pavement.
support = r"""
using System;
using System.Diagnostics;
using System.Numerics;
using M = Math86;
struct Vector2 {
 public float x,y;
 public Vector2(float a,float b){x=a;y=b;}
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
 public static float Max(float a,float b)=>MathF.Max(a,b);
 public static float Clamp(float v,float a,float b)=>Math.Clamp(v,a,b);
 public static int Clamp(int v,int a,int b)=>Math.Clamp(v,a,b);
 public static float Clamp01(float v)=>Math.Clamp(v,0,1);
 public static int CeilToInt(float v)=>(int)MathF.Ceiling(v);
 public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
 public static float MoveTowards(float a,float b,float d)=>a+Clamp(b-a,-d,d);
}
class Cars18 {public static (float front,float back,float length,float tread) Body(int i)=>(1.35f,-1.25f,2.25f,1.5f);}
class Valley {public const float Wet=0,Time=0;}
enum Drive10Surface {Asphalt}
class Drive10Pacejka {public static float Curve79(float shape,float ratio)=>1;}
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
traffic = Path('Assets/Amherst/Crash8Traffic.cs').read_text()
ramp = traffic[traffic.index('        const int RampPast'):traffic.index('        // A car that is out round')]
support += r"""
 class Side15Host {
  public static bool Side15RampsUp=true;
  public const float Side15RampWide=4.2f,Side15RampLen=13;
  public static Vector2[] Side15RampAt={new(0,0)},Side15RampWay={new(1,0)};
 }
 enum Duty22 { None }
 enum Move22 { Lane }
 struct Intent {
  public float cap,throttle71,yield89,stop89,brake71,coast71,acceleration71;
  public bool late71;
  public bool Priority;
  public Move22 move;
 }
 readonly System.Collections.Generic.List<Neighbor> traffic=new();
 static void Flash22(Neighbor c){}
 class Neighbor {
  public Intent manners22;
  public Duty22 duty22=Duty22.None;
  public int uid,deck=0,crash8=0;
  public float traveled,walk12Hit=0,stuck,length=4.5f,width=1.85f;
  public bool ride14=false;
  public Vector2 lane,forward=new(1,0);
  public float speed,offset86,crash8Want,crash8Swerve;
  public bool curving=false,braking;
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
manners = Path('Assets/Amherst/Manners22.cs').read_text()
queue = Path('Assets/Amherst/Traffic.cs').read_text()
support += manners[manners.index('        static void Accelerate71'):manners.index('        bool Farm22')].replace('Mathf.', 'M.')
support += queue[queue.index('        static float QueueSpeed'):queue.index('        // Cars step')].replace('Mathf.', 'M.')
solid = Path('Assets/Amherst/TrafficSolid.cs').read_text()
support += solid[solid.index('        static float BoxGap'):solid.index("        // A traffic car will")].replace('Mathf.', 'M.')
support += traffic[traffic.index('        const float PassSpeed89'):traffic.index('        // Held up behind a wreck:')].replace('Mathf.', 'M.')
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
    subprocess.run(['dotnet',dll],env=dict(os.environ,DOTNET_TieredCompilation='0'),check=True)
