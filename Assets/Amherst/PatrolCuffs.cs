using UnityEngine;
using System;
using System.Collections.Generic;
namespace Amherst {
    // Unity Cloth at kilometre-scale coordinates loses more precision than the
    // cuff seam permits. Carry a translated simulation of each rigid cuff and
    // send its local displacements to the original, LOD-controlled renderer.
    [DefaultExecutionOrder(130)]
    public sealed class PatrolCuffs:MonoBehaviour {
        readonly Dictionary<SkinnedMeshRenderer,Driver> drivers=new Dictionary<SkinnedMeshRenderer,Driver>(2);
        bool prepared,live;
        SkinnedMeshRenderer sleeve;
        Transform eye;
        Vector3 origin;
        internal int LiveCount=>live?drivers.Count:0;
        void Awake(){
            foreach(var skin in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if(skin.name.Contains("_near_Sleeve_")){sleeve=skin;break;}
        }
        void OnDisable(){Switch(false);}
        void OnDestroy(){foreach(var d in drivers.Values)d.Dispose();}
        void Switch(bool active){
            if(live==active)return;
            live=active;origin=transform.position;
            foreach(var d in drivers.Values)d.Switch(active,origin);
        }
        void LateUpdate(){
            if(!eye||!eye.gameObject.activeInHierarchy)eye=Camera.main?.transform;
            bool near=eye&&sleeve&&sleeve.isVisible&&
                (eye.position-transform.position).sqrMagnitude<(live?36f:25f);
            if(near&&!prepared){
                prepared=true;
                foreach(var s in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if(s.name.Contains("_near_Sleeve_"))drivers.Add(s,new Driver(s));
            }
            Switch(near&&drivers.Count==2);
            if(!live)return;
            bool reset=(origin-transform.position).sqrMagnitude>256;
            if(reset)origin=transform.position;
            foreach(var d in drivers.Values)d.Tick(origin,reset);
        }
#if AMHERST_TESTS
        internal Driver TestDriver(SkinnedMeshRenderer r)=>drivers.TryGetValue(r,out var d)?d:null;
#endif
        internal sealed class Driver {
            readonly SkinnedMeshRenderer source,local;
            readonly Mesh original,sim,work,output;
            readonly Transform joint;
            readonly Matrix4x4 toLocal,fromLocal;
            readonly Vector3[] rest,render;
            readonly List<Vector3> points;
            readonly bool[] pinned;
            internal readonly Cloth cloth;
            internal readonly int[] indices;
            internal readonly Vector3[] anchors;
            bool warm;
            internal Driver(SkinnedMeshRenderer r){
                source=r;original=r.sharedMesh;joint=r.rootBone;
                int k=Array.IndexOf(r.bones,joint);
                if(k<0)throw new InvalidOperationException("Missing sleeve joint");
                toLocal=Matrix4x4.Scale(joint.lossyScale)*original.bindposes[k];
                fromLocal=toLocal.inverse;
                rest=original.vertices;render=original.vertices;anchors=original.vertices;
                var weights=original.boneWeights;
                var normals=original.normals;
                var colors=original.colors;
                for(int i=0;i<anchors.Length;i++){
                    if(weights[i].boneIndex0!=k||weights[i].weight0<.99999f)throw new InvalidOperationException("Expected rigid cuff");
                    anchors[i]=toLocal.MultiplyPoint3x4(rest[i]);normals[i]=toLocal.MultiplyVector(normals[i]).normalized;
                    weights[i]=new BoneWeight{boneIndex0=0,weight0=1};
                }
                work=new Mesh{name="Cuff readback"};work.MarkDynamic();
                output=Instantiate(original);output.MarkDynamic();
                points=new List<Vector3>(rest.Length);
                sim=Instantiate(original);
                sim.vertices=anchors;sim.normals=normals;sim.bindposes=new[]{Matrix4x4.identity};sim.boneWeights=weights;
                sim.RecalculateBounds();
                var go=new GameObject("Local cuff solver"){hideFlags=HideFlags.HideAndDontSave};
                local=go.AddComponent<SkinnedMeshRenderer>();
                local.forceRenderingOff=true;local.updateWhenOffscreen=true;
                local.sharedMesh=sim;local.bones=new[]{go.transform};local.rootBone=go.transform;
                cloth=go.AddComponent<Cloth>();
                var v=cloth.vertices;var pins=cloth.coefficients;
                var max=new float[v.Length];Array.Fill(max,1f);
                pinned=new bool[rest.Length];indices=new int[rest.Length];
                for(int j=0;j<anchors.Length;j++){
                    float best=1e-8f;int id=-1;
                    for(int i=0;i<v.Length;i++){
                        float ds=(anchors[j]-v[i]).sqrMagnitude;
                        if(ds<best){best=ds;id=i;}
                    }
                    if(id<0)throw new InvalidOperationException("Unmapped cuff particle");
                    indices[j]=id;max[id]=Mathf.Min(max[id],colors[j].r);
                }
                for(int i=0;i<pins.Length;i++){
                    pins[i].maxDistance=.0018f*max[i];pins[i].collisionSphereDistance=0;
                }
                for(int j=0;j<rest.Length;j++)pinned[j]=max[indices[j]]==0;
                cloth.coefficients=pins;cloth.useGravity=true;cloth.damping=.55f;cloth.worldVelocityScale=.05f;
                cloth.worldAccelerationScale=.025f;cloth.stretchingStiffness=.95f;cloth.bendingStiffness=.6f;
                cloth.clothSolverFrequency=240;
                cloth.enabled=false;go.SetActive(false);
            }
            public void Switch(bool active,Vector3 origin){
                if(source)source.sharedMesh=active?output:original;
                warm=false;
                if(!local)return;
                if(active){
                    local.transform.SetPositionAndRotation(joint.position-origin,joint.rotation);
                    local.gameObject.SetActive(true);cloth.enabled=true;cloth.ClearTransformMotion();
                    output.vertices=rest;
                }else{cloth.enabled=false;local.gameObject.SetActive(false);}
            }
            public void Tick(Vector3 origin,bool reset){
                if(warm&&!reset){
                    local.BakeMesh(work,true);
                    work.GetVertices(points);
                    for(int i=0;i<render.Length;i++){
                        if(pinned[i])continue;
                        var offset=Vector3.ClampMagnitude(points[i]-anchors[i],.00185f);
                        render[i]=rest[i]+fromLocal.MultiplyVector(offset);
                    }
                    output.vertices=render;
                }
                local.transform.SetPositionAndRotation(joint.position-origin,joint.rotation);
                if(reset)cloth.ClearTransformMotion();
                warm=true;
            }
#if AMHERST_TESTS
            public Vector3 Surface(int i)=>toLocal.MultiplyPoint3x4(render[i]);
            public float ReadbackError(Vector3[] solved){
                local.BakeMesh(work,true);work.GetVertices(points);
                float max=0;
                for(int i=0;i<points.Count;i++)max=Mathf.Max(max,Vector3.Distance(points[i],solved[indices[i]]));
                return max;
            }
#endif
            internal void Dispose(){
                if(source)source.sharedMesh=original;
                if(local)Destroy(local.gameObject);
                Destroy(work);Destroy(output);Destroy(sim);
            }
        }
    }
}
