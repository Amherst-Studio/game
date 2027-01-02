using UnityEngine;

namespace Amherst {
    // Imported together. The near and far meshes stay adjacent for both plant passes.
    public sealed class PlantDetailMeshes : ScriptableObject {
        [SerializeField] internal Mesh[] grass,wood;
        [SerializeField] internal int[] blades;

        // The runtime patch jobs copy these authored silhouettes into their combined meshes.
        internal static PlantDetailMeshes Load()=>Resources.Load<PlantDetailMeshes>("Grass9/DetailMeshes");
    }
}
