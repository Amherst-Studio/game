using System.Collections.Generic;
using UnityEngine;

// Lamps, screens and lit signs on Unity's Lit shader. Their strength is given in nits, as before; Lit wants it after
// exposure, so it is divided by _TownNits (DayCycle) and set again when the light of the day has moved on.
namespace Amherst {
    static class LitGlow {
        static readonly int Colour=Shader.PropertyToID("_EmissionColor"),Nits=Shader.PropertyToID("_TownNits");
        const MaterialGlobalIlluminationFlags Lamp=MaterialGlobalIlluminationFlags.RealtimeDirectEmission|MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
        static readonly Dictionary<Material,Color> asked=new Dictionary<Material,Color>();
        static readonly List<Material> gone=new List<Material>();
        static float scale=1;
        internal static void Set(Material m,Color nits){
            if(asked.TryGetValue(m,out var old)&&old==nits)return;
            asked[m]=nits;Shown(m,nits/scale);
        }
        internal static Color Get(Material m)=>asked.TryGetValue(m,out var nits)?nits:Color.black;
        // As bright on screen as given, whatever the hour.
        internal static void Shown(Material m,Color c){
            if(m.GetColor(Colour)==c&&m.IsKeywordEnabled("_EMISSION"))return;
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags=G15.Get("giGlow",1)<1?MaterialGlobalIlluminationFlags.EmissiveIsBlack:Lamp;
            m.SetColor(Colour,c);
        }
        // Once a frame. A change below two per cent cannot be seen and would only redo the bounced light.
        internal static void Tick(){
            float now=Mathf.Max(1,Shader.GetGlobalFloat(Nits));
            if(Mathf.Abs(now/scale-1)<.02f)return;
            scale=now;gone.Clear();
            foreach(var pair in asked)if(pair.Key)Shown(pair.Key,pair.Value/scale);else gone.Add(pair.Key);
            foreach(var m in gone)asked.Remove(m);
        }
    }
}
