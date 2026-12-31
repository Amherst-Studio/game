using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming {
        static Vector3 Break61Mouth(CastRig rig,out Vector3 forward){
            var face=rig.head.rotation*rig.face61;
            forward=face*Vector3.forward;
            return rig.head.position+face*rig.mouth61*rig.WorldSize;
        }
        // Where the lips meet, in millimeters over and in front of the head bone, measured on each model.
        static Vector3 Mouth61(string who){
            var (up,ahead)=who switch{
                "Aoi"=>(-9f,118f),"Bo"=>(-5,116.5f),"Cameron"=>(-8,124.5f),"Danny"=>(-10,124.5f),"Grace"=>(-12,94.5f),"Jorge"=>(-19,114),
                "Omari"=>(-13,125),"Sunita"=>(-9,116),"Vivian"=>(-10,111.5f),"Walter"=>(-11,99.5f),"Zuri"=>(-12,117),_=>(-10,117)
            };
            return new Vector3(0,up,ahead)*.001f;
        }
    }
}
