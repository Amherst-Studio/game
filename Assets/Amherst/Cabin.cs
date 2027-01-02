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
    }
}
