using System.Collections.Generic;
using UnityEngine;

// Lamps, screens and lit signs on Unity's Lit shader: the emission of the material, the same at every hour.
namespace Amherst {
    static class LitGlow {
        const float White=1060;                         // nits that a strength of 1 stands for
        static readonly int Colour=Shader.PropertyToID("_EmissionColor");
        const MaterialGlobalIlluminationFlags Lamp=MaterialGlobalIlluminationFlags.RealtimeDirectEmission|MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
        static readonly Dictionary<Material,Color> asked=new Dictionary<Material,Color>();
        internal static void Set(Material m,Color nits){asked[m]=nits;Emit(m,nits/White);}
        internal static Color Get(Material m)=>asked.TryGetValue(m,out var nits)?nits:Color.black;
        // As bright as given: 1 is white on the screen.
        internal static void Shown(Material m,Color c)=>Emit(m,c);
        static void Emit(Material m,Color c){
            if(m.GetColor(Colour)==c&&m.IsKeywordEnabled("_EMISSION"))return;
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags=Lamp;
            m.SetColor(Colour,c);
        }
    }
}
