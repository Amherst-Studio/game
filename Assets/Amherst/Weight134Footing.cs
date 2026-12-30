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
