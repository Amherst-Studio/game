using UnityEngine;
namespace Amherst {
    // Comparison mode keeps transparency and the same Lit shader variants.
    static class TownPane {
        internal static Material Clear(){
            var m=new Material(Resources.Load<Material>("AutoGlass"));
            if(Valley.Off("townglass"))m.SetFloat("_Smoothness",.45f);
            return m;
        }
    }
    public sealed partial class Homecoming {
        Material windshield;
        void CabinSky(){
            if(windshield&&!Valley.Off("townglass"))windshield.SetFloat("_Smoothness",Mathf.Lerp(.96f,.86f,rain));
        }
        void CabinPose(){
            var p=walking?parked:player;
            var deck=walking?parkFloor:floor;
            town.Contact=Matrix4x4.TRS(data.spans.Position(p,deck,.048f),data.spans.Rotation(p,walking?parkedHeading:heading,deck),Vector3.one);
        }
    }
}
