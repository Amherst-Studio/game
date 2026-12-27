using UnityEngine;
using static Amherst.WorldData;

// Landings from more than 1.15 m. With a direction held: up to 2.5 m the legs take
// it in a deep knee bend and run on; from 2.5 to 5 m a shoulder roll that keeps most
// of the speed. Without a direction, up to 5 m, a crouched landing. Higher falls are
// as they were (and over 7 m the rag doll). Jump heights, speeds and keys are
// unchanged. -noland12 gives the old landings.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        static readonly bool walk12Lands=!Valley.Has("-noland12");
        bool walk12Roll;
        int walk12Runs,walk12Rolls,walk12Crouches;

        // True when this landing is ours; speed is what they came down with.
        bool Walk12Land(float fall,float speed){
            walk12Roll=false;
            if(!walk12Lands||fall<=1.15f||fall>5)return false;
            bool held=m10InDir.sqrMagnitude>.01f;
            if(!held){
                // Deep on the heels; hardly any carry.
                m10State=M10.Land;m10Impact=Mathf.Lerp(.75f,1.05f,Mathf.InverseLerp(1.15f,5,fall));
                m10Length=Mathf.Lerp(.5f,.95f,Mathf.InverseLerp(1.15f,5,fall));m10Vel*=.2f;
                walk12Crouches++;
                return true;
            }
            // The way they were going, unless they have turned the stick right round.
            var way=speed>1&&Vector2.Dot(m10Vel,m10InDir)>0?m10Vel/speed:m10InDir.normalized;
            bodyAngle=Heading(way);
            if(m10InRun&&speed>4.5f)m10RunHeld=1;     // still sprinting: no second run-up
            if(fall<=2.5f){
                m10Vel=way*Mathf.Max(speed*.85f,M10WalkSpeed);
                m10State=M10.Ground;
                walk12Runs++;
            }else{
                m10Vel=way*Mathf.Clamp(speed*.96f,3.2f,5.6f);
                m10State=M10.Roll;m10Length=.8f;m10Impact=1;walk12Roll=true;
                walk12Rolls++;
            }
            return true;
        }
    }
}
