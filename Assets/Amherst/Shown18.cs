using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // Things a feature shows for as long as it says so: MeshRenderers made once, kept, moved and switched off.
    // Put names what shows in this frame; what nobody put is switched off before the picture is taken.
    [DefaultExecutionOrder(32000)]
    internal sealed class Shown18 : MonoBehaviour
    {
        sealed class Slot{
            public MeshRenderer view;public MeshFilter form;
            public Mesh mesh;public Material first,second,hasFirst,hasSecond;
            public Matrix4x4 pose;
        }
        readonly List<Slot> slots=new List<Slot>();
        readonly List<Material> materials=new(2);
        int used;

        // It goes with its owner; without one the caller destroys its gameObject.
        public static Shown18 New(string title,Transform owner){
            var go=new GameObject(title);
            go.transform.SetParent(owner,false);
            return go.AddComponent<Shown18>();
        }

        // A part above 0 of the mesh just put, at the same pose, is that object's next material.
        // Without a mesh the place stays empty, so that the puts after it keep their objects.
        public MeshRenderer Put(Mesh mesh,Material material,in Matrix4x4 pose,int part=0,
            ShadowCastingMode shadows=ShadowCastingMode.On,MotionVectorGenerationMode motion=MotionVectorGenerationMode.Camera){
            if(part>0){
                if(used==0||slots[used-1].mesh!=mesh)return null;
                var last=slots[used-1];
                last.second=material;
                return last.view;
            }
            if(used==slots.Count)slots.Add(Make(shadows,motion));
            var slot=slots[used++];
            slot.mesh=mesh;slot.first=material;slot.second=null;
            var view=slot.view;
            if(view.shadowCastingMode!=shadows)view.shadowCastingMode=shadows;
            if(view.motionVectorGenerationMode!=motion)view.motionVectorGenerationMode=motion;
            if(slot.pose!=pose){
                slot.pose=pose;
                var t=view.transform;
                t.SetPositionAndRotation(pose.GetColumn(3),pose.rotation);t.localScale=pose.lossyScale;
            }
            return view;
        }

        Slot Make(ShadowCastingMode shadows,MotionVectorGenerationMode motion){
            var go=new GameObject(name);
            go.transform.SetParent(transform,false);
            var slot=new Slot{form=go.AddComponent<MeshFilter>(),view=go.AddComponent<MeshRenderer>()};
            var view=slot.view;
            view.enabled=false;view.shadowCastingMode=shadows;view.motionVectorGenerationMode=motion;
            view.lightProbeUsage=LightProbeUsage.Off;view.reflectionProbeUsage=ReflectionProbeUsage.Off;
            view.Unbounced();
            return slot;
        }

        void LateUpdate(){
            for(int i=0;i<slots.Count;i++){
                var slot=slots[i];
                if(i>=used||!slot.mesh){if(slot.view.enabled)slot.view.enabled=false;continue;}
                if(slot.form.sharedMesh!=slot.mesh)slot.form.sharedMesh=slot.mesh;
                if(slot.hasFirst!=slot.first||slot.hasSecond!=slot.second){
                    slot.hasFirst=slot.first;slot.hasSecond=slot.second;
                    materials.Add(slot.first);if(slot.second)materials.Add(slot.second);
                    slot.view.SetSharedMaterials(materials);
                    materials.Clear();
                }
                if(!slot.view.enabled)slot.view.enabled=true;
            }
            used=0;
        }
    }
}
