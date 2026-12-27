using UnityEngine;
namespace Amherst {
    static class TownPane {
        internal static Material Clear(){
            var source=Resources.Load<Material>("AutoGlass");
            if(!source)throw new MissingReferenceException("AMHERST missing AutoGlass material");
            return new Material(source);
        }
    }
    public sealed partial class Homecoming {
        Material windshield;
        void CabinSky(){
            if(windshield)windshield.SetFloat("_Smoothness",Mathf.Lerp(.96f,.86f,rain));
        }
        void CabinPose(){
            var p=walking?parked:player;
            var deck=walking?parkFloor:floor;
            town.Contact=Matrix4x4.TRS(data.spans.Position(p,deck,.048f),data.spans.Rotation(p,walking?parkedHeading:heading,deck),Vector3.one);
        }
    }
}
