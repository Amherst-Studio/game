using System.Collections.Generic;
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

        // Rendering layers: the town throws light back; things that move, far hills and water only receive it.
        // What throws light back has to be kept in Unity's ray structure, which is rebuilt when a part of it moves.
        static readonly uint Bounces=RenderingLayerMask.defaultRenderingLayerMask;
        public const uint Receives=1u<<6;
        const uint Waits=Receives|1u<<7;
        public const uint Out=Waits;
        // Day.asset excludes bits 1, 6 and 7 from Surface Cache contribution. Keep
        // the aisle bit independent of GI, including during admission and eviction.
        public const uint Aisle=1u<<1;
        static readonly uint StateBits=Bounces|Waits;
        static uint State(Renderer r)=>r.renderingLayerMask&StateBits;
        static void State(Renderer r,uint state)=>r.renderingLayerMask=(r.renderingLayerMask&~StateBits)|state;
        public static T Unbounced<T>(this T r) where T:Renderer {State(r,Receives);return r;}

        // Ordinary direct lights must reach both admitted and receive-only objects.
        public static Light TownLight(this Light light){
            light.GetUniversalAdditionalLightData().renderingLayers=Bounces|Receives;
            return light;
        }
        public static void AisleLight(this Renderer r,bool on){
            uint mask=r.renderingLayerMask;
            uint next=on?mask|Aisle:mask&~Aisle;
            if(mask!=next)r.renderingLayerMask=next;
        }

        // Unity builds the ray structure of every new mesh in the frame it arrives, however many there are, and a town
        // part that is loaded brings hundreds: the card stood still for up to 120 ms. So a new part only receives at
        // first, and is let in here, nearest first, a few triangles a frame.
        // Only the parts around the player take part: the whole town in it is over a gigabyte, and each time one of Unity's
        // shared buffers is full everything in it is copied to a larger one within one frame (184 to 276 MB: 114 ms).
        struct Guest{public MeshRenderer view;public int triangles;public float far;}
        static readonly List<Guest> guests=new List<Guest>(),inside=new List<Guest>();
        static int turn;
        static int sorted;
        static int most,let;
        public static void Bounce(this MeshRenderer r,Mesh mesh){
            if(!r||!mesh)return;
            int n=0;for(int i=0;i<mesh.subMeshCount;i++)n+=(int)(mesh.GetIndexCount(i)/3);
            State(r,Waits);guests.Add(new Guest{view=r,triangles=n});sorted=0;
        }
        // Once a frame.
        public static void Admit(Vector3 eye){
            // Wider behind the opening card, so the buffers have grown before the drive starts.
            float reach=300*(Time.timeSinceLevelLoad<4?1.6f:1);
            // A few of those inside are looked at in every frame; the margin keeps a part from going in and out at the edge.
            float gone=reach*1.25f+20;gone*=gone;
            for(int i=Mathf.Min(24,inside.Count);i>0&&inside.Count>0;i--){
                turn=(turn+1)%inside.Count;var g=inside[turn];bool there=g.view&&State(g.view)==Bounces;
                if(there&&g.view.bounds.SqrDistance(eye)<gone)continue;
                if(there){State(g.view,Waits);guests.Add(g);sorted=0;}
                inside[turn]=inside[inside.Count-1];inside.RemoveAt(inside.Count-1);
            }
            if(guests.Count==0)return;
            if(sorted--<=0){
                sorted=20;
                for(int i=guests.Count-1;i>=0;i--){
                    var g=guests[i];
                    // Gone, or a caller has made it one that only receives.
                    if(!g.view||State(g.view)!=Waits){guests[i]=guests[guests.Count-1];guests.RemoveAt(guests.Count-1);continue;}
                    g.far=g.view.bounds.SqrDistance(eye);guests[i]=g;
                }
                guests.Sort((a,b)=>b.far.CompareTo(a.far));      // the nearest is the last
            }
            int left=20000*(Time.timeSinceLevelLoad<20?20:1);
            while(guests.Count>0&&left>0){
                var g=guests[guests.Count-1];
                if(g.view&&State(g.view)==Waits){
                    if(g.far>reach*reach)return;
                    if(g.triangles>left&&let>0&&left<20000)return;       // a big one has a frame of its own
                    State(g.view,Bounces);inside.Add(g);
                    left-=g.triangles;let++;
                    if(g.triangles>most){most=g.triangles;if(Valley.Testing)Debug.Log($"AMHERST bounce: largest part so far {most} triangles, {g.view.name}, {guests.Count} waiting, {let} in");}
                }
                guests.RemoveAt(guests.Count-1);
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void BounceReset(){guests.Clear();inside.Clear();turn=sorted=most=let=0;}
    }
}
