using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Amherst
{
    // Unity's live bounced light (Surface Cache) reads the vertices of every MeshRenderer on the GPU, so the buffers of
    // a mesh made while the game runs must also be open as Raw. Imported meshes get this from the project's
    // "Default Mesh Buffer Target". Set before the vertices go in.
    static class LitMesh
    {
        public const GraphicsBuffer.Target Vertices=GraphicsBuffer.Target.Vertex|GraphicsBuffer.Target.Raw;
        public const GraphicsBuffer.Target Indices=GraphicsBuffer.Target.Index|GraphicsBuffer.Target.Raw;
        internal static void UploadTextured(this Mesh mesh){
            mesh.SetMipMetrics();
            mesh.UploadMeshData(true);
        }
        // Once on the final CPU mesh, before upload. Unity ignores zero-area UVs
        // (palette faces mixed in with tiled surfaces) at its default threshold.
        internal static void SetMipMetrics(this Mesh mesh){
            if(Valley.Headless||!SystemInfo.supportsMipStreaming||!mesh.isReadable||mesh.vertexCount<3||
               mesh.GetVertexAttributeDimension(VertexAttribute.Position)!=3||
               mesh.GetVertexAttributeFormat(VertexAttribute.Position)!=VertexAttributeFormat.Float32||
               mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord0)!=2||
               mesh.GetVertexAttributeFormat(VertexAttribute.TexCoord0)!=VertexAttributeFormat.Float32)return;
            bool indexed=false;
            for(int i=0,n=mesh.subMeshCount;i<n;i++){
                var part=mesh.GetSubMesh(i);
                if(part.topology!=MeshTopology.Triangles)return;
                if(part.indexCount>=3)indexed=true;
            }
            if(indexed)mesh.RecalculateUVDistributionMetrics();
        }

        // Default-layer meshes contribute to Surface Cache GI. Moving and distant
        // renderers receive light on their own layer, and garage lights keep their separate bit.
        static readonly uint Bounces=RenderingLayerMask.defaultRenderingLayerMask;
        public const uint Receives=1u<<6;
        public const uint Aisle=1u<<1;

        public static T Unbounced<T>(this T renderer) where T:Renderer {
            renderer.renderingLayerMask=(renderer.renderingLayerMask&~Bounces)|Receives;
            return renderer;
        }

        public static void ContributeGi(this MeshRenderer renderer){
            renderer.renderingLayerMask=(renderer.renderingLayerMask&~Receives)|Bounces;
        }

        public static Light TownLight(this Light light){
            light.GetUniversalAdditionalLightData().renderingLayers=Bounces|Receives;
            return light;
        }
        public static void AisleLight(this Renderer r,bool on){
            uint mask=r.renderingLayerMask;
            uint next=on?mask|Aisle:mask&~Aisle;
            if(mask!=next)r.renderingLayerMask=next;
        }
    }
}
