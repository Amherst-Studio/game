using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Roof patches, rain runs and sill stains on near shells. -noweathering disables them.
namespace Amherst {
    public sealed partial class Neighborhood {
        Material fabricWearWall,fabricWearRoof,fabricWearNone,fabricWearSill;
        bool fabricWearOn;
        void FabricWearInit(){
            if(Valley.Off("weathering"))return;
            fabricWearWall=FabricWearMaterial(0);fabricWearRoof=FabricWearMaterial(1);
            fabricWearNone=FabricWearMaterial(2);fabricWearSill=FabricWearMaterial(3);
            fabricWearOn=true;
            Debug.Log($"AMHERST weathering ready: {fabric.slots.Length} slots, walls, roofs and sill runs");
        }
        // Lit alpha overlays. UV0 already tiles on textured walls and roofs.
        static Material FabricWearMaterial(int kind){
            var m=Valley.NewMaterial("FabricWear");m.name="Fabric wear "+kind;
            if(kind==2){
                m.SetColor("_BaseColor",Color.clear);
                m.SetShaderPassEnabled("UniversalForward",false);
                return m;
            }
            var map=new Texture2D(128,128,TextureFormat.RGBA32,true);
            var pixels=new Color32[128*128];
            for(int y=0;y<128;y++)for(int x=0;x<128;x++){
                float u=x/128f,v=y/128f;
                float runs=Mathf.PerlinNoise(u*32,v*2);
                float patches=Mathf.PerlinNoise(u*5,v*5);
                float alpha=kind==3?(1-v)*runs*.48f:
                    Mathf.Max(0,runs+patches-.85f)*(kind==1?.26f:.19f);
                pixels[y*128+x]=new Color(.14f,.15f,.09f,alpha);
            }
            if(kind==3)map.wrapModeV=TextureWrapMode.Clamp;
            map.SetPixels32(pixels);map.Apply(true,true);
            m.SetTexture("_BaseMap",map);
            return m;
        }
        void FabricWearRelease(){
            if(!fabricWearOn)return;
            Destroy(fabricWearWall.GetTexture("_BaseMap"));
            Destroy(fabricWearRoof.GetTexture("_BaseMap"));
            Destroy(fabricWearSill.GetTexture("_BaseMap"));
            Destroy(fabricWearWall);Destroy(fabricWearRoof);Destroy(fabricWearNone);Destroy(fabricWearSill);
            fabricWearOn=false;
        }
        // Children of the near object, so they appear, hide and die with it.
        void FabricWearAttach(GameObject near,Mesh mesh,FabricBuilt built){
            if(!fabricWearOn)return;
            var mats=new Material[built.slots.Length];
            for(int k=0;k<mats.Length;k++){
                string slot=fabric.slots[built.slots[k]];
                mats[k]=slot=="glass"||slot=="lit_glass"||slot=="shopfront"||slot.StartsWith("sign_")?fabricWearNone:slot.StartsWith("roof")?fabricWearRoof:fabricWearWall;
            }
            FabricWearChild(near,mesh,mats);
            if(built.sillPosition==null||built.sillPosition.Length==0)return;
            var runs=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name="Fabric sill runs "+built.cell};
            if(built.sillPosition.Length>65000)runs.indexFormat=IndexFormat.UInt32;
            runs.vertices=built.sillPosition;runs.normals=built.sillNormal;runs.tangents=null;
            runs.SetUVs(0,built.sillUv);
            runs.triangles=built.sillIndex;
            runs.RecalculateBounds();runs.UploadMeshData(true);
            var child=FabricWearChild(near,runs,new[]{fabricWearSill});
            child.AddComponent<FabricWearOwned>().mesh=runs;
        }
        static GameObject FabricWearChild(GameObject parent,Mesh mesh,Material[] mats){
            var go=new GameObject("Wear");go.transform.SetParent(parent.transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>().Unbounced();r.sharedMaterials=mats;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return go;
        }
    }
    sealed class FabricWearOwned : MonoBehaviour {
        internal Mesh mesh;
        void OnDestroy(){if(mesh)Destroy(mesh);}
    }

    // Worker side.
    sealed partial class FabricReader {
        readonly List<Vector3> wearPosition=new List<Vector3>(),wearNormal=new List<Vector3>();
        readonly List<Vector2> wearUv=new List<Vector2>();
        readonly List<int> wearIndex=new List<int>();
        void FabricWearSills(FabricBuilt built){
            wearPosition.Clear();wearNormal.Clear();wearUv.Clear();wearIndex.Clear();
            if(built.groups==null)return;
            var centre=new Vector3(built.cell.x*144+72,0,-(built.cell.y*144+72));
            foreach(var group in built.groups){
                var kit=set.kits[group.kit];
                if(!kit.name.StartsWith("win"))continue;
                Vector3 lo=Vector3.positiveInfinity,hi=Vector3.negativeInfinity;
                foreach(var p in kit.lods[0].position){lo=Vector3.Min(lo,p);hi=Vector3.Max(hi,p);}
                foreach(var pose in group.poses){
                    var right=(Vector3)pose.GetColumn(0);var up=Vector3.up;
                    var outward=-((Vector3)pose.GetColumn(2)).normalized;
                    var foot=(Vector3)pose.GetColumn(3)-centre+up*(lo.y+.02f)+outward*.022f;
                    float width=(hi.x-lo.x)*right.magnitude;
                    var dir=right.normalized;
                    float mid=(hi.x+lo.x)*.5f*right.magnitude;
                    int at=wearPosition.Count;
                    for(int i=0;i<4;i++){
                        float u=(i==1||i==2)?1:0,t=i>=2?1:0;
                        wearPosition.Add(foot+dir*(mid+(u-.5f)*width)-up*(t*.75f));
                        wearNormal.Add(outward);wearUv.Add(new Vector2(u*width,t));
                    }
                    // wind the quad towards the street whichever way the piece is turned
                    bool flip=Vector3.Dot(Vector3.Cross(wearPosition[at+1]-wearPosition[at],wearPosition[at+2]-wearPosition[at]),outward)<0;
                    wearIndex.Add(at);wearIndex.Add(at+(flip?2:1));wearIndex.Add(at+(flip?1:2));
                    wearIndex.Add(at);wearIndex.Add(at+(flip?3:2));wearIndex.Add(at+(flip?2:3));
                }
            }
            built.sillPosition=wearPosition.ToArray();built.sillNormal=wearNormal.ToArray();
            built.sillUv=wearUv.ToArray();built.sillIndex=wearIndex.ToArray();
        }
    }
    sealed partial class FabricBuilt {
        internal Vector3[] sillPosition,sillNormal;
        internal Vector2[] sillUv;
        internal int[] sillIndex;
    }
}
