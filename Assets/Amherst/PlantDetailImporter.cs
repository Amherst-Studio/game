#if UNITY_EDITOR
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Amherst {
    [ScriptedImporter(1,"amherstplants")]
    public sealed class PlantDetailImporter : ScriptedImporter {
        public override void OnImportAsset(AssetImportContext ctx){
            // Rebuild the subassets when a generator changes.
            foreach(var source in System.IO.File.ReadLines(ctx.assetPath))ctx.DependsOnSourceAsset(source);
            Neighborhood.ImportPlants18(ctx);
        }
    }

    public sealed partial class Neighborhood {
        internal static void ImportPlants18(AssetImportContext ctx){
            var set=ScriptableObject.CreateInstance<PlantDetailMeshes>();
            set.grass=new Mesh[grass18Reach.Length*2];
            set.blades=new int[set.grass.Length];
            for(int i=0;i<set.grass.Length;i++){
                var mesh=Grass18Mesh(i/2,i%2!=0,out set.blades[i]);
                ctx.AddObjectToAsset("grass"+i,mesh);
                set.grass[i]=mesh;
            }
            set.wood=new Mesh[(Woods156Fern-Sapling40)*2];
            for(int i=0;i<set.wood.Length;i++){
                var mesh=WoodMesh40(Sapling40+i/2,i%2);
                ctx.AddObjectToAsset("wood"+i,mesh);
                set.wood[i]=mesh;
            }
            ctx.AddObjectToAsset("prototypes",set);
            ctx.SetMainObject(set);
        }
    }
}
#endif
