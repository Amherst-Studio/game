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
    }
}
