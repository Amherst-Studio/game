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
        Still163Bone[] still163Bones;
        Still163Skin[] still163Skins;
        int still163Frame;

        struct Still163Bone
        {
            internal Transform joint;
            Vector3 position;
            Quaternion rotation;

            internal bool Sample(ref bool continuous){
                joint.GetPositionAndRotation(out var p,out var q);
                float step=(p-position).sqrMagnitude;
                if(step>=1f)continuous=false;
                bool changed=step>1e-10f||!q.Equals(rotation);
                position=p;rotation=q;
                return changed;
            }
        }

        struct Still163Skin
        {
            internal SkinnedMeshRenderer skin;
            Mesh last;
            bool reporting;

            internal void Sample(bool changed){
                // Visibility here is from the last render. A hidden part has no reliable history.
                var current=skin.enabled&&!skin.forceRenderingOff&&skin.gameObject.activeInHierarchy?skin.sharedMesh:null;
                bool next=changed&&current is not null&&ReferenceEquals(current,last)&&skin.isVisible;
                last=current;
                if(next==reporting)return;
                reporting=next;
                skin.motionVectorGenerationMode=next?MotionVectorGenerationMode.Object:MotionVectorGenerationMode.Camera;
            }
        }

        internal static void MaterialPass(Material finish){
            if(finish&&finish.renderQueue<=2500&&!finish.GetShaderPassEnabled("MotionVectors"))
                finish.SetShaderPassEnabled("MotionVectors",true);
        }

        internal static void Track(Transform root,Rigidbody loose=null,Dictionary<string,Transform> bones=null){
            if(Valley.Headless||root.TryGetComponent<Blur129>(out _))return;
            var owner=root.gameObject.AddComponent<Blur129>();
            owner.debris=loose;
            if(owner.parts==null)owner.Blur129Bind();
            if(bones==null)return;
            owner.still163Bones=new Still163Bone[]{
                new(){joint=root},new(){joint=bones["Bip01 Pelvis"]},new(){joint=bones["Bip01 Head"]},
                new(){joint=bones["Bip01 L Hand"]},new(){joint=bones["Bip01 R Hand"]},
                new(){joint=bones["Bip01 L Foot"]},new(){joint=bones["Bip01 R Foot"]}
            };
            int count=0;
            foreach(var part in owner.parts)if(part is SkinnedMeshRenderer)count++;
            owner.still163Skins=new Still163Skin[count];
            foreach(var part in owner.parts)if(part is SkinnedMeshRenderer skin)owner.still163Skins[--count].skin=skin;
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
            if(still163Bones!=null){
                int frame=Time.frameCount;
                bool continuous=!cut&&!first&&still163Frame==frame-1;
                bool changed=false;
                // Sample even on cuts so the next step starts at the new pose.
                for(int i=0;i<still163Bones.Length;i++)changed|=still163Bones[i].Sample(ref continuous);
                still163Frame=frame;first=false;
                for(int i=0;i<still163Skins.Length;i++)still163Skins[i].Sample(continuous&&changed);
                if(reporting==continuous)return;
                reporting=continuous;
                foreach(var part in parts)if(part is MeshRenderer rigid&&rigid)
                    rigid.motionVectorGenerationMode=continuous?MotionVectorGenerationMode.Object:MotionVectorGenerationMode.Camera;
                return;
            }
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
