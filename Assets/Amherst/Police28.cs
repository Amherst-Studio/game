using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Extend only the seated pool. Co-op sends the foot slot and car index unchanged.
        int Police28Bodies=>folk9Bodies+Street13OfficerCount;
        static GameObject Police28Prefab(int slot)=>
            Resources.Load<GameObject>("People20/Officer"+slot)
            ??throw new System.IO.FileNotFoundException($"Officer{slot} missing. Run Police28Build.Batch.");

        void Street13Uniforms(){
            for(int i=0;i<street13Officers.Length;i++)
                street13Officers[i]=new Street13Officer{rig=new CastRig(Police28Prefab(i),street13Root,i)};
        }

        int Police28Seat(int key,Seat23 seat){
            int car=key<=-100&&key>-100-Street13CopCount?-100-key:Drivers23Hash(key,1);
            return folk9Bodies+(car%Street13OfficerCount+(int)seat)%Street13OfficerCount;
        }
    }
}
