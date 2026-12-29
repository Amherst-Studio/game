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
 class Neighbor {
  public Vector2 lane,forward=new(1,0);
  public float speed,offset86,crash8Want,crash8Swerve;
  public bool curving=false,braking;
  public int crash8Past=RampPast;
 }
 static float BodyWidth(Neighbor c)=>1.85f;
 static float BodyLength(Neighbor c)=>4.5f;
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
