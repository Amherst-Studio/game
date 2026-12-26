using UnityEngine;

namespace Amherst {
    // Optional art overrides, loaded when the existing systems construct their materials.
    static class Store22 {
        internal static T Load<T>(string name) where T:Texture {
            if(Valley.Off("store22"))return null;
            var t=Resources.Load<T>("Store22/"+name);
            if(t!=null)Debug.Log($"AMHERST store22 loaded {name} {t.width}x{t.height} {t.graphicsFormat}");
            return t;
        }

        internal static bool Particle(Material ink,string material){
            string source=material switch {
                "TyreSmoke" or "Steam"=>"SmokePuff",
                "TyreDust" or "CrashDust"=>"DustPuffSmall",
                "Splash"=>"ImpactSplashParticle",
                _=>null
            };
            if(source==null||!ink.HasProperty("_BaseMap"))return false;
            var image=Load<Texture2D>(source);
            if(image==null)return false;
            ink.SetTexture("_BaseMap",image);
            return true;
        }
    }
}
