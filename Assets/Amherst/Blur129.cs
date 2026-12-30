using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // One history per actor, even when a pooled rig changes owners without missing a frame.
    [DisallowMultipleComponent,DefaultExecutionOrder(31999)]
    internal sealed class Blur129 : MonoBehaviour
    {
        internal static bool cut;
        internal static float blur130Shutter;
        static readonly List<Material> finishes=new List<Material>(16);
        Renderer[] parts;
        Transform anchor;
        Vector3 previous;
        bool first,reporting;
        Rigidbody debris;

        internal static void MaterialPass(Material finish){
            if(finish&&finish.renderQueue<=2500&&!finish.GetShaderPassEnabled("MotionVectors"))
                finish.SetShaderPassEnabled("MotionVectors",true);
        }

        internal static void Track(Transform root,Rigidbody loose=null){
            if(Valley.Headless||root.TryGetComponent<Blur129>(out _))return;
            var owner=root.gameObject.AddComponent<Blur129>();
            owner.debris=loose;
            if(owner.parts==null)owner.Blur129Bind();
        }

        // Garage clones need their own renderer references.
        void Awake(){if(parts==null)Blur129Bind();}
        void Blur129Bind(){
            anchor=transform;
            parts=GetComponentsInChildren<Renderer>(true);
            foreach(var part in parts){
                if(part is SkinnedMeshRenderer skin)skin.skinnedMotionVectors=true;
                else if(!(part is MeshRenderer))continue;
                part.GetSharedMaterials(finishes);
                foreach(var material in finishes)MaterialPass(material);
                part.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
            }
            finishes.Clear();
        }

        void OnEnable()=>first=true;
        internal void Blur129Restart()=>first=true;

        void LateUpdate(){
            var at=anchor.position;
            bool moving=!cut&&!first&&(at-previous).sqrMagnitude<16&&
                (!debris||!debris.isKinematic&&!debris.IsSleeping());
            previous=at;first=false;
            if(reporting==moving)return;
            reporting=moving;
            foreach(var part in parts)
                if(part&&(part is MeshRenderer||part is SkinnedMeshRenderer))
                    part.motionVectorGenerationMode=moving?MotionVectorGenerationMode.Object:MotionVectorGenerationMode.Camera;
        }

        // Reuse the renderer's own matrix history only for consecutive poses of the same part.
        internal struct Slot
        {
            Matrix4x4 last;
            int frame,index;
            object owner;
            bool moving;

            internal void Pose(MeshRenderer view,in Matrix4x4 now,bool same,object who=null,int part=0){
                bool continuous=same&&!cut&&frame==Time.frameCount-1&&ReferenceEquals(who,owner)&&index==part;
                bool next=continuous&&!now.Equals(last)&&(now.GetPosition()-last.GetPosition()).sqrMagnitude<9;
                if(next!=moving||frame==0)
                    view.motionVectorGenerationMode=next?MotionVectorGenerationMode.Object:MotionVectorGenerationMode.Camera;
                moving=next;last=now;frame=Time.frameCount;owner=who;index=part;
            }
        }
    }
}
