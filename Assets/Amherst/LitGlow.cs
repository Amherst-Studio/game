using System.Collections.Generic;
using UnityEngine;

// Lamps, screens and lit signs on Unity's Lit shader: the emission of the material, the same at every hour.
namespace Amherst {
    static class LitGlow {
        // Night (LightRig prefab) exposes the picture by 2.5 stops. Glows that were painted for the screen are given before that.
        internal const float AtNight=.177f;
        const float White=6000;                         // nits that a strength of 1 stands for
        static readonly int Colour=Shader.PropertyToID("_EmissionColor");
        const MaterialGlobalIlluminationFlags Lamp=MaterialGlobalIlluminationFlags.RealtimeDirectEmission|MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
        static readonly Dictionary<Material,Color> asked=new Dictionary<Material,Color>();
        internal static void Set(Material m,Color nits){asked[m]=nits;Emit(m,nits/White);}
        internal static Color Get(Material m)=>asked.TryGetValue(m,out var nits)?nits:Color.black;
        // As bright on screen as given, at night.
        internal static void Shown(Material m,Color c)=>Emit(m,c*AtNight);
        static void Emit(Material m,Color c){
            if(m.GetColor(Colour)==c&&m.IsKeywordEnabled("_EMISSION"))return;
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags=Lamp;
            m.SetColor(Colour,c);
        }
    }
}
