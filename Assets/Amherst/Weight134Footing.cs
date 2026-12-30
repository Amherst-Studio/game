using System;
using System.Numerics;

namespace Amherst
{
    internal enum Weight134Surface
    {
        Asphalt, WetAsphalt, Concrete, Wood, Tile, Grass, WetGrass, Gravel, Forest, Mud, Sand, Snow, Ice, Water, Metal
    }

    internal readonly struct Weight134Footing
    {
        internal readonly float Grip, Sink, Reach, Lift, Noise;

        Weight134Footing(float grip,float sink,float reach,float lift,float noise){
            Grip=grip;
            Sink=sink;
            Reach=reach;
            Lift=lift;
            Noise=noise;
        }

        // Effective shoe friction, compression (m), step length factor, extra clearance (m), sound gain.
        internal static Weight134Footing On(Weight134Surface ground)=>ground switch{
            Weight134Surface.Asphalt    => new(.88f,0,     1,    0,    1),
            Weight134Surface.WetAsphalt => new(.54f,0,     .99f, .002f,1.06f),
            Weight134Surface.Concrete   => new(.83f,0,     1,    0,    1.04f),
            Weight134Surface.Wood       => new(.68f,0,     1,    .002f,1.10f),
            Weight134Surface.Tile       => new(.59f,0,     .98f, 0,    1.07f),
            Weight134Surface.Grass      => new(.69f,.008f, 1,    .010f,.78f),
            Weight134Surface.WetGrass   => new(.39f,.014f, .94f, .017f,.82f),
            Weight134Surface.Gravel     => new(.52f,.006f, .95f, .016f,1.16f),
            Weight134Surface.Forest     => new(.49f,.013f, .94f, .026f,1.12f),
            Weight134Surface.Mud        => new(.32f,.038f, .79f, .043f,.88f),
            Weight134Surface.Sand       => new(.48f,.031f, .83f, .034f,.69f),
            Weight134Surface.Snow       => new(.26f,.026f, .93f, .041f,.73f),
            Weight134Surface.Ice        => new(.12f,0,     .80f, .001f,.74f),
            Weight134Surface.Water      => new(.42f,.004f, .91f, .042f,1.18f),
            Weight134Surface.Metal      => new(.55f,0,     .97f, .003f,1.19f),
            _=>throw new ArgumentOutOfRangeException(nameof(ground))
        };
    }

#if AMHERST_TESTS
    // Independent straight stop. Integrate the load curve over a contact, then coast through flight.
    // The constant-deceleration formula gives the wrong distance when the pressure arrives early.
    internal struct Weight134BrakeStudy
    {
        const int Hz=720, Period=241;
        int phase,loaded;
        internal double Speed,Distance;
        internal int Ticks;

        // Pressure is .72 + 1.68u(1-u). These are its first two integrals.
        static double Impulse(double u)=>u*(.72+u*(.84-.56*u));
        static double Travel(double u)=>u*u*(.36+u*(.28-.14*u));

        internal void Read(int ticks,double grade,in Weight134Ground ground){
            while(Ticks<ticks&&Speed>0){
                if(phase==0){
                    double run=System.Math.Clamp((Speed-3.6)/3.3,0,1);
                    double rough=System.Math.Min(1,System.Math.Abs(grade)*1.45+System.Math.Abs(ground.Riser)*4);
                    loaded=(int)System.Math.Round(Period*(1-.46*run*(1-rough)));
                }
                int count=System.Math.Min(ticks-Ticks,(phase<loaded?loaded:Period)-phase);
                if(phase>=loaded)Distance+=Speed*count/Hz;
                else{
                    double gravity=9.81*grade*ground.Normal;
                    double rate=System.Math.Min(5.78+gravity,(9.81*ground.Shoe.Grip+gravity)*ground.Normal);
                    double a=(double)phase/loaded,b=(double)(phase+count)/loaded;
                    double dv=rate*Period/Hz;
                    // Stop inside the interval without integrating backward.
                    if(dv*(Impulse(b)-Impulse(a))>Speed){
                        double lo=a,hi=b;
                        for(int i=0;i<18;i++){
                            double mid=(lo+hi)*.5;
                            if(dv*(Impulse(mid)-Impulse(a))>Speed)hi=mid;else lo=mid;
                        }
                        b=hi;
                    }
                    Distance+=((b-a)*Speed-dv*(Travel(b)-Travel(a)-(b-a)*Impulse(a)))*loaded/Hz;
                    Speed=System.Math.Max(0,Speed-dv*(Impulse(b)-Impulse(a)));
                }
                Ticks+=count;
                phase=(phase+count)%Period;
            }
        }
    }
#endif

    // A sample is valid for the current plant. The next foothold can be higher than the local slope.
    internal readonly struct Weight134Ground
    {
        internal readonly Weight134Surface Surface;
        internal readonly Weight134Footing Shoe;
        internal readonly Vector2 Gradient;
        internal readonly float Riser, Normal, Tread;
        internal readonly bool Edge;

        internal Weight134Ground(Weight134Surface surface,Vector2 gradient=default,float riser=0,bool edge=false,float tread=0){
            Surface=surface;
            Shoe=Weight134Footing.On(surface);
            Gradient=gradient;
            Riser=riser;
            Tread=tread;
            Edge=edge;
            Normal=1/MathF.Sqrt(1+gradient.LengthSquared());
        }
    }
}
