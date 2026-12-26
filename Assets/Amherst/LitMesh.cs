using System.Collections.Generic;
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

        // Unity builds the ray structure of every new mesh in the frame it arrives, however many there are, and a town
        // part that is loaded brings hundreds: the card stood still for up to 120 ms. So a new part only receives at
        // first, and is let in here, nearest first, a few triangles a frame.
        //   -gfxTune giStep=0      all at once, as before     giStep=20000   triangles a frame
        //   -gfxTune giReach=300   metres; parts farther away do not throw light back until the player comes near
        const uint Waits=Receives|1u<<7;
        struct Guest{public MeshRenderer view;public int triangles;public float far;}
        static readonly List<Guest> guests=new List<Guest>();
        static int sorted;
        static int most,let;
        public static void Bounce(this MeshRenderer r,Mesh mesh){
            if(!r||!mesh||G15.Get("giStep",20000)<=0)return;
            int n=0;for(int i=0;i<mesh.subMeshCount;i++)n+=(int)(mesh.GetIndexCount(i)/3);
            r.renderingLayerMask=Waits;guests.Add(new Guest{view=r,triangles=n});sorted=0;
        }
        // Once a frame.
        public static void Admit(Vector3 eye){
            if(guests.Count==0)return;
            if(sorted--<=0){
                sorted=20;
                for(int i=guests.Count-1;i>=0;i--){
                    var g=guests[i];
                    // Gone, or a caller has made it one that only receives.
                    if(!g.view||g.view.renderingLayerMask!=Waits){guests[i]=guests[guests.Count-1];guests.RemoveAt(guests.Count-1);continue;}
                    g.far=g.view.bounds.SqrDistance(eye);guests[i]=g;
                }
                guests.Sort((a,b)=>b.far.CompareTo(a.far));      // the nearest is the last
            }
            float reach=G15.Get("giReach",300);
            int left=(int)G15.Get("giStep",20000)*(Time.timeSinceLevelLoad<20?20:1);
            while(guests.Count>0&&left>0){
                var g=guests[guests.Count-1];
                if(g.view&&g.view.renderingLayerMask==Waits){
                    if(g.far>reach*reach)return;
                    if(g.triangles>left&&let>0&&left<(int)G15.Get("giStep",20000))return;       // a big one has a frame of its own
                    g.view.renderingLayerMask=RenderingLayerMask.defaultRenderingLayerMask;
                    left-=g.triangles;let++;
                    if(g.triangles>most){most=g.triangles;if(Valley.Testing)Debug.Log($"AMHERST bounce: largest part so far {most} triangles, {g.view.name}, {guests.Count} waiting, {let} in");}
                }
                guests.RemoveAt(guests.Count-1);
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void BounceReset(){guests.Clear();sorted=most=let=0;}
    }
}
