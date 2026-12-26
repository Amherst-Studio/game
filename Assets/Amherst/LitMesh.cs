using UnityEngine;

namespace Amherst
{
    // Unity's live bounced light (Surface Cache) reads the vertices of every MeshRenderer on the GPU, so the buffers of
    // a mesh made while the game runs must also be open as Raw. Imported meshes get this from the project's
    // "Default Mesh Buffer Target". Set before the vertices go in.
    static class LitMesh
    {
        public const GraphicsBuffer.Target Vertices=GraphicsBuffer.Target.Vertex|GraphicsBuffer.Target.Raw;
        public const GraphicsBuffer.Target Indices=GraphicsBuffer.Target.Index|GraphicsBuffer.Target.Raw;
        // Rendering layers: the town throws light back; things that move, far hills and water only receive it.
        // What throws light back has to be kept in Unity's ray structure, which is rebuilt when a part of it moves.
        public const uint Receives=1u<<6;
        public static UnityEngine.MeshRenderer Unbounced(this UnityEngine.MeshRenderer r){r.renderingLayerMask=Receives;return r;}
    }
}
