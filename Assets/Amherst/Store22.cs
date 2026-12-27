using UnityEngine;

namespace Amherst {
    // Optional art overrides, loaded when the existing systems construct their materials.
    static class Store22 {
        internal static T Load<T>(string name) where T:Texture {
            var t=Resources.Load<T>("Store22/"+name);
            if(t!=null)Debug.Log($"AMHERST store22 loaded {name} {t.width}x{t.height} {t.graphicsFormat}");
            else Debug.LogError($"AMHERST missing Store22/{name}");
            return t;
        }

        // Puffs of the Store pack. Each picture is a sheet of frames, one puff growing and dissolving: 'across' by 'down'.
        internal static bool Puff(Material ink,string material,out int across,out int down){
            string source=material is "TyreSmoke" or "Steam"?"SmokePuff":material is "TyreDust" or "CrashDust"?"DustPuffSmall":null;
            across=down=source=="SmokePuff"?5:2;
            if(source==null||!ink.HasProperty("_BaseMap"))return false;
            var image=Load<Texture2D>(source);
            if(image==null)return false;
            ink.SetTexture("_BaseMap",image);
            return true;
        }
    }
}
