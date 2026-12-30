using UnityEngine;
using System.Collections.Generic;

namespace Amherst
{
    // Foot patrols only. The civilian roster, car occupants and mid LOD never simulate.
    public sealed class PatrolCuffs:MonoBehaviour
    {
        readonly List<Cloth> cuffs=new List<Cloth>(2);
        bool prepared,live;
        void OnDisable(){Switch(false);}
        void Switch(bool on){
            if(live==on)return;live=on;
            foreach(var c in cuffs)if(c){c.enabled=on;if(on)c.ClearTransformMotion();}
        }
        void LateUpdate(){
            var eye=Camera.main;
            bool near=eye&&(eye.transform.position-transform.position).sqrMagnitude<42;
            if(near&&!prepared){
                prepared=true;
                foreach(var s in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if(s.name.Contains("_near_Sleeve_"))Prepare(s);
                Debug.Log("PATROL simulated cuffs "+cuffs.Count);
            }
            Switch(near);
        }
        void Prepare(SkinnedMeshRenderer skin){
            var colors=skin.sharedMesh.colors;
            if(colors.Length!=skin.sharedMesh.vertexCount)return;
            var baked=new Mesh();skin.BakeMesh(baked);
            var pose=baked.vertices;Destroy(baked);
            var raw=skin.sharedMesh.vertices;
            var cloth=skin.gameObject.AddComponent<Cloth>();
            var vertices=cloth.vertices;var pins=cloth.coefficients;
            var frame=skin.rootBone.worldToLocalMatrix*skin.transform.localToWorldMatrix;
            bool Bind(Vector3[] points,bool local){
                var map=new Dictionary<Vector3Int,float>();
                foreach(int i in System.Linq.Enumerable.Range(0,points.Length)){
                    var point=local?points[i]:frame.MultiplyPoint3x4(points[i]);
                    var key=Vector3Int.RoundToInt(point*1000);
                    if(!map.TryGetValue(key,out float red)||colors[i].r<red)map[key]=colors[i].r;
                }
                int held=0;
                for(int i=0;i<vertices.Length;i++){
                    var key=Vector3Int.RoundToInt(vertices[i]*1000);
                    if(!map.TryGetValue(key,out var red))return false;
                    pins[i].maxDistance=.0018f*red;pins[i].collisionSphereDistance=0;
                    if(red==0)held++;
                }
                return held>0&&held<vertices.Length;
            }
            if(vertices.Length==0||pins.Length!=vertices.Length||
               !(Bind(pose,true)||Bind(pose,false)||Bind(raw,true)||Bind(raw,false))){
                cloth.enabled=false;Destroy(cloth);return;
            }
            cloth.coefficients=pins;cloth.useGravity=true;cloth.damping=.55f;cloth.worldVelocityScale=.05f;
            cloth.worldAccelerationScale=.05f;cloth.enabled=false;cuffs.Add(cloth);
        }
    }
}
