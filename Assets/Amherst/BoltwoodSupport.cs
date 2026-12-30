using System;

namespace Amherst
{
    // Point support only. The caller owns collision, contact and safe-pose validation.
    // BoltwoodGarage registers a validated plan. A default instance passes through the existing surface.
    internal readonly struct BoltwoodSupport
    {
        internal enum Level { Invalid, Upper, Ramp, Lower, EastTunnel, SouthTunnel }

        internal readonly struct Pose
        {
            internal readonly Level Surface;
            internal readonly float East, South, Height;
            internal Pose(Level surface, float east, float south, float height){
                Surface=surface;
                East=east;
                South=south;
                Height=height;
            }
        }

        // #416 09bb935e, metres east/south. Floor elevation is provisional.
        const float Mouth=1471.14f, Toe=1494f, Crest=-3.53f, Floor=-5.292f;
        const float Left=-313.5148f, Right=-305.2852f, ThroatEnd=1494.3048f;
        const float West=-347.0428f, East=-278.4628f, South=1530.8808f;
        readonly bool enabled;
        internal BoltwoodSupport(bool enabled){this.enabled=enabled;}

        static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        static bool Inside(float x)=>Left<x&&x<Right;

        // Resolve an explicit surface only. Never promote a failed lower query to terrain.
        internal bool TrySample(Level surface, float x, float s, float upper, out Pose pose){
            pose=default;
            if(!Finite(x)||!Finite(s))return false;
            float h;
            switch(surface){
                case Level.Upper:
                    if(!Finite(upper))return false;
                    h=upper;
                    break;
                case Level.Ramp:
                    if(!enabled||!Inside(x)||s<Mouth||s>=Toe)return false;
                    h=Crest+(Floor-Crest)*((s-Mouth)/(Toe-Mouth));
                    break;
                case Level.Lower:
                    if(!enabled||s<Toe||s>=South||x<=West||x>=East)return false;
                    if(s<=ThroatEnd&&!Inside(x))return false;
                    h=Floor;
                    break;
                default:return false;
            }
            pose=new Pose(surface,x,s,h);
            return true;
        }

        // Evaluate both ends of a straight step clipped to the ramp and retaining walls.
        // This catches diagonal corner cuts and steps spanning more than one boundary.
        static float At(Pose from, float x, float s, float line){
            if(line==from.South)return from.East;
            if(line==s)return x;
            return (float)(from.East+((double)x-from.East)*(line-from.South)/(s-from.South));
        }

        // Never accept an invalid saved height or a lower pose from an older floor profile.
        bool Valid(Pose p){
            return Finite(p.Height)&&TrySample(p.Surface,p.East,p.South,p.Height,out var actual)
                &&Math.Abs(actual.Height-p.Height)<.001f;
        }

        internal bool TryMove(Pose from, float x, float s, float upper, out Pose next){
            next=default;
            if(!Valid(from))return false;
            if(!enabled)return TrySample(Level.Upper,x,s,upper,out next);
            if(!Finite(x)||!Finite(s))return false;

            if(from.Surface==Level.Upper){
                // Only a southbound crossing at the north mouth can leave the upper surface.
                if(from.South>Mouth||s<Mouth||s<=from.South||!Inside(At(from,x,s,Mouth)))
                    return TrySample(Level.Upper,x,s,upper,out next);
            }
            if(s!=from.South){
                float a=Math.Max(Mouth,Math.Min(s,from.South));
                float b=Math.Min(ThroatEnd,Math.Max(s,from.South));
                if(a<=b&&(!Inside(At(from,x,s,a))||!Inside(At(from,x,s,b))))return false;
            }
            Level target=s<Mouth?Level.Upper:s<Toe?Level.Ramp:Level.Lower;
            return TrySample(target,x,s,upper,out next);
        }

        // The caller supplies the last verified safe pose for this actor, never a nearest road.
        internal bool TryRecover(Pose safe, float upperAtSafe, out Pose restored){
            restored=default;
            return Valid(safe)&&TrySample(safe.Surface,safe.East,safe.South,upperAtSafe,out restored);
        }
    }
}
