// Vehicle data and maths shared by the game and standalone checks.
using System;
namespace Amherst {
    public struct Vec {
        public float X,Y,Z;public Vec(float x,float y,float z){X=x;Y=y;Z=z;}
        public static Vec operator+(Vec a,Vec b)=>new Vec(a.X+b.X,a.Y+b.Y,a.Z+b.Z);
        public static Vec operator-(Vec a,Vec b)=>new Vec(a.X-b.X,a.Y-b.Y,a.Z-b.Z);
        public static Vec operator*(Vec a,float k)=>new Vec(a.X*k,a.Y*k,a.Z*k);
        public static float Dot(Vec a,Vec b)=>a.X*b.X+a.Y*b.Y+a.Z*b.Z;
        public static Vec Cross(Vec a,Vec b)=>new Vec(a.Y*b.Z-a.Z*b.Y,a.Z*b.X-a.X*b.Z,a.X*b.Y-a.Y*b.X);
        public float Length=>MathF.Sqrt(Dot(this,this));
        public Vec Unit{get{float m=Length;return m>1e-5f?new Vec(X/m,Y/m,Z/m):default;}}
    }
    public enum Ground{Asphalt,Gravel,Grass,Sand,Mud}
    public interface IGround{void At(float x,float z,out float height,out Vec normal,out Ground surface);}
    static class Num {
        public const float Deg=180f/MathF.PI,Rad=MathF.PI/180f;
        public static float Clamp(float v,float a,float b)=>v<a?a:v>b?b:v;
        public static float Sat(float v)=>v<0?0:v>1?1:v;
        public static float Lerp(float a,float b,float t)=>a+(b-a)*Sat(t);
        public static float Unlerp(float a,float b,float v)=>a!=b?Sat((v-a)/(b-a)):0;
        public static float Sign(float v)=>v>=0?1:-1;
        public static float Toward(float a,float b,float d)=>MathF.Abs(b-a)<=d?b:a+Sign(b-a)*d;
    }
    /// <summary>All numbers of one vehicle. Arrays are per axle, front first; the fields are explained in ../README.md.</summary>
    public class VehicleTable {
        public string Name;public float Mass;public Vec Com,Inertia;public float Damping,SpinDamping,Drag;
        public float[] Spring,Damper,Rest,Travel,Bar,WheelMass,AxleInertia,Drive,BrakeShare,Hand,SteerAxles,GripY,LoadRef,Traction,Coast,Gears,Radius,Rack;
        public float StrutHeight,Torque,ReverseTorque,Fade,ReverseFade,ThrottleRate,Brake,HandAll,Hold,SteerGain,SteerSoft,SteerExtra,SteerMin,SteerMax,Counter,Catch,Spin,GripX,LoadFall,LoadMax,PeakX,PeakY,Shape,RelaxX,RelaxY,
            RestDamping,RestLoad,LatHeight,Abs,ShiftGap,Governor,Power,Stability,Idle,Redline,CruiseUp,ShiftCut,Peak,PeakAt,Fall,Launch,ReverseTop;
        public bool AnalogBrake,TractionControl,Rally;public float SpinFrom=28,CatchFrom=6,TurboShare,TurboUp=.35f,TurboDown=.2f,TurboFrom=.35f,TurboFull=.55f,StopRate=6,SlideFront,LooseRear;public float[] LockPre={0,0,0},LockPull={0,0,0},LockCoast={0,0,0};public Vec[] Sockets;
        public VehicleTable Copy()=>(VehicleTable)MemberwiseClone();
    }
    public static class Tyre {
        /// <summary>Grip, width of the slip peak, shape and rolling resistance of a surface.</summary>
        public static void On(Ground surface,float wet,float shape,out float grip,out float peak,out float curve,out float rolling){
            switch(surface){
                case Ground.Gravel:grip=Num.Lerp(.66f,.6f,wet);peak=2.2f;curve=1.22f;rolling=.035f;break;
                case Ground.Grass:grip=Num.Lerp(.56f,.42f,wet);peak=1.9f;curve=1.26f;rolling=.06f;break;
                case Ground.Sand:grip=.55f;peak=2.4f;curve=1.15f;rolling=.11f;break;
                default:grip=Num.Lerp(1,.66f,wet);peak=1;curve=shape;rolling=.013f;break;
            }
        }
        public static void Knob(Ground g,float wet,float loose,float v,out float grip,out float peak,out float curve,out float rolling,out float plough){
            switch(g){
                case Ground.Gravel:grip=Num.Lerp(.72f,.60f,loose)*(1-.06f*wet);peak=Num.Lerp(2.0f,2.8f,loose);curve=1.65f;rolling=Num.Lerp(.025f,.045f,loose);plough=.14f*loose;break;
                case Ground.Mud:grip=Num.Lerp(.52f,.40f,wet);peak=3.0f;curve=1.6f;rolling=Num.Lerp(.06f,.085f,wet);plough=.12f;break;
                case Ground.Grass:grip=Num.Lerp(.56f,.42f,wet);peak=2.2f;curve=1.6f;rolling=.06f;plough=.05f;break;
                case Ground.Sand:grip=.55f;peak=2.6f;curve=1.6f;rolling=.11f;plough=.15f;break;
                default:grip=Num.Lerp(.86f,.60f,wet);peak=1.1f;curve=1.35f;rolling=.016f;plough=0;break;
            }
            if(g!=Ground.Asphalt)grip*=Num.Clamp(1.03f-.0022f*v,.94f,1.03f);
        }
        /// <summary>Combined slip on a friction ellipse with relaxation length; sx, sy are carried between steps. camber: pull of a leaning tyre as a share of the slip peak (two wheels only).</summary>
        public static void Force(VehicleTable T,float vx,float vy,float omega,float radius,float load,float mux,float muy,float px,float py,float shape,ref float sx,ref float sy,float h,out float fx,out float fy,float camber=0,float tail=-1){
            float slide=omega*radius-vx,transport=MathF.Max(MathF.Abs(vx),MathF.Abs(omega*radius)),carried=MathF.Max(0,transport-.03f);
            sx=(sx+h*slide/T.RelaxX)/(1+h*carried/T.RelaxX);sy=(sy+h*vy/T.RelaxY)/(1+h*carried/T.RelaxY);
            float wide=Num.Sat(transport/6),lx=Num.Lerp(px*1.6f,2.5f,wide),ly=Num.Lerp(py*1.6f,2.5f,wide);sx=Num.Clamp(sx,-lx,lx);sy=Num.Clamp(sy,-ly,ly);
            float nx=sx/px,ny=sy/py-camber,n=MathF.Sqrt(nx*nx+ny*ny);fx=fy=0;
            if(n>1e-6f){float g=(tail>=0&&n>1?1-tail*(1-1/n)*(1-1/n):MathF.Sin(shape*MathF.Atan(MathF.Tan(MathF.PI/(2*shape))*n)))/n;fx=mux*load*g*nx;fy=-muy*load*g*ny;}
            float rest=1-Num.Sat(transport/3);
            if(rest>0){
                float c=T.RestDamping*rest*Num.Sat(load/T.RestLoad);fx+=c*slide;fy-=c*vy;
                float ex=fx/(mux*load+1),ey=fy/(muy*load+1),e=ex*ex+ey*ey;if(e>1){float k=1/MathF.Sqrt(e);fx*=k;fy*=k;}
            }
        }
    }
    public sealed class Gearbox {
        readonly VehicleTable T;public int Gear=1;public float Rpm,Age=9,Cut,Demand,Vd;
        public Gearbox(VehicleTable t){T=t;Rpm=t.Idle;}
        public float Pull(float v){
            float x=Rpm/T.Redline-T.PeakAt,p=MathF.Max(.8f,T.Peak-T.Fall*x*x);p*=Num.Lerp(T.Launch,1,v/7);return Cut>0?p*.3f:p;
        }
        public float Coast()=>Num.Lerp(T.Coast[0],T.Coast[1],Num.Unlerp(T.Idle,T.Redline*.85f,Rpm));
        public void Step(float dt,float u,float pedal,bool brakes){
            var top=T.Gears;float red=T.Redline,v=T.Rally?MathF.Max(MathF.Abs(u),T.Drive[0]>0?MathF.Min(Vd,MathF.Abs(u)+8):Vd):MathF.Abs(u),press=MathF.Abs(pedal);Age+=dt;Cut=MathF.Max(0,Cut-dt);
            Demand=Num.Toward(Demand,brakes?0:Num.Sat(pedal),dt*(pedal>Demand?1.7f:.9f));
            if(u<-.3f||(v<1&&pedal<-.05f))Gear=-1;
            else if(v<1||Gear<1)Gear=1;
            else if(Age>=T.ShiftGap){
                float up=Num.Lerp(T.CruiseUp,red*.91f,Demand),now=red*v/top[Gear-1];
                if(!brakes&&pedal>.1f&&Gear<top.Length&&now>up){Gear++;Age=0;Cut=T.ShiftCut;}
                else if(Gear>1&&now<(brakes?red*.43f:Num.Lerp(T.Idle*2.3f,red*.47f,Demand))){
                    int want=Gear;float ceiling=Num.Lerp(red*.6f,red*.86f,Demand);
                    while(want>1&&red*v/top[want-2]<ceiling){want--;if(red*v/top[want-1]>T.Idle*2.6f)break;}
                    if(want!=Gear){Gear=want;Age=0;Cut=T.ShiftCut*.7f;}
                }
            }
            float target=MathF.Max(T.Idle,red*v/(Gear<0?T.ReverseTop:top[Math.Max(1,Gear)-1]));
            if((Gear==1||Gear<0)&&!brakes)target=MathF.Max(target,T.Idle+press*(red*.36f-T.Idle));
            target=MathF.Min(target,red);Rpm=Num.Clamp(Rpm+(target-Rpm)*Num.Sat(1-MathF.Exp(-dt*14)),T.Idle,red);
        }
    }
    public sealed class Wheel {
        // from the last step of the body
        public bool Grounded;public Vec Point,Normal=new Vec(0,1,0),GroundSpeed;public float Force;public Ground Surface;
        // state and results
        public float Travel,Steer,Omega,Load,SlipX,SlipY,Fx,Fy,Slide,Power,Peak;internal float Ext;internal bool Touched;
        public void Rest(){Omega=Load=SlipX=SlipY=Fx=Fy=Slide=Power=0;}
    }
}
