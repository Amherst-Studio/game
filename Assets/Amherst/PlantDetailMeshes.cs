using UnityEngine;

namespace Amherst {
    // Imported together. The near and far meshes stay adjacent for both plant passes.
    public sealed class PlantDetailMeshes : ScriptableObject {
        [SerializeField] internal Mesh[] grass,wood;
        [SerializeField] internal int[] blades;

        internal static PlantDetailMeshes Load(){
            var set=Resources.Load<PlantDetailMeshes>("Grass9/DetailMeshes");
            if(set && !Application.isEditor){
                foreach(var mesh in set.grass)if(mesh.isReadable)mesh.UploadMeshData(true);
                foreach(var mesh in set.wood)if(mesh.isReadable)mesh.UploadMeshData(true);
            }
            return set;
        }
    }
}
