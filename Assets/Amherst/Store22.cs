using UnityEngine;

namespace Amherst {
    static class Store22 {
        // Puffs of the Store pack. Each picture is a sheet of frames, one puff growing and dissolving: 'across' by 'down'.
        internal static bool Puff(Material ink,string material,out int across,out int down){
            string source=material is "TyreSmoke" or "Steam"?"SmokePuff":material is "TyreDust" or "CrashDust"?"DustPuffSmall":null;
            across=down=source=="SmokePuff"?5:2;
            if(source==null||!ink.HasProperty("_BaseMap"))return false;
            var image=Resources.Load<Texture2D>("Store22/"+source);
            if(image==null){Debug.LogError($"AMHERST missing Store22/{source}");return false;}
            Debug.Log($"AMHERST store22 loaded {source} {image.width}x{image.height} {image.graphicsFormat}");
            ink.SetTexture("_BaseMap",image);
            return true;
        }
    }
}
