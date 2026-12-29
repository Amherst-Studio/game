using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Timer68=System.Diagnostics.Stopwatch;

namespace Amherst {
    internal enum Part68 { Gutter, Fascia, Soffit, Leader, Block, Corner, Meter, Conduit, AC, Vent, Lamp, Number, Cap, HVAC, Duct, Pipe, Exhaust, Hatch, Coping, Drain, Count }

    // Use the shell palette and vertex layout so the finish follows the rest of the house.
    sealed class Skin68 {
        internal readonly List<FabricVertex> vertices68=new();
        internal readonly List<ushort> indices68=new();
        internal Bounds bounds68;
        internal int Capacity68=>vertices68.Capacity*36+indices68.Capacity*2;
        internal int Bytes68=>vertices68.Count*36+indices68.Count*2;
        internal void Face68(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int paint){
            int i=vertices68.Count;
            var n=Vector3.Cross(b-a,c-a).normalized;
            sbyte x=(sbyte)Mathf.RoundToInt(n.x*127),y=(sbyte)Mathf.RoundToInt(n.y*127),z=(sbyte)Mathf.RoundToInt(n.z*127);
            if(i==0)bounds68=new Bounds(a,Vector3.zero);
            void Add68(Vector3 p){
                bounds68.Encapsulate(p);
                vertices68.Add(FabricVertex.Make(p,x,y,z,paint,default));
            }
            Add68(a);Add68(b);Add68(c);Add68(d);
            indices68.Add((ushort)i);indices68.Add((ushort)(i+1));indices68.Add((ushort)(i+2));
            indices68.Add((ushort)i);indices68.Add((ushort)(i+2));indices68.Add((ushort)(i+3));
        }
    }
    sealed class Batch68 {
        internal readonly Skin68 close68=new(),low68=new();
        internal Vector3 center68;
    }
    sealed class Page68 {
        internal readonly List<Batch68> parts68=new();
        internal int next68,bytes68,held68;
        internal readonly int[] counts68=new int[(int)Part68.Count],tris68=new int[(int)Part68.Count];
        internal long ticks68;
        internal int loose68,cross68;
        internal Vector3 roof68,door68,face68;
        internal Batch68 At68(Vector3 p){
            foreach(var b in parts68)
                if((p-b.center68).sqrMagnitude<14*14&&b.close68.vertices68.Count<6000)return b;
            var batch=new Batch68{center68=p};parts68.Add(batch);return batch;
        }
    }
    sealed partial class FabricBuilt {internal Page68 houses68;}

    public sealed partial class Neighborhood {
        long uploadTicks68,worst68,frames68;
        int bytes68,pendingBytes68,peak68;
        void Accept68(FabricLive live,Page68 page){
            foreach(var part in page.parts68)page.held68+=part.close68.Capacity68+part.low68.Capacity68;
            if(bytes68+pendingBytes68+page.held68>32*1024*1024)return;
            live.houses68=page;
            pendingBytes68+=page.held68;
            peak68=Math.Max(peak68,bytes68+pendingBytes68);
        }
        MeshRenderer Surface68(GameObject parent,Skin68 skin){
            var mesh=new Mesh{name="House fittings",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            mesh.SetVertexBufferParams(skin.vertices68.Count,fabricLayout);
            mesh.SetIndexBufferParams(skin.indices68.Count,IndexFormat.UInt16);
            mesh.SetVertexBufferData(skin.vertices68,0,0,skin.vertices68.Count,0,FabricQuiet);
            mesh.SetIndexBufferData(skin.indices68,0,0,skin.indices68.Count,FabricQuiet);
            mesh.subMeshCount=1;
            mesh.SetSubMesh(0,new SubMeshDescriptor(0,skin.indices68.Count){bounds=skin.bounds68,vertexCount=skin.vertices68.Count},FabricQuiet);
            mesh.bounds=skin.bounds68;mesh.UploadMeshData(true);
            var go=new GameObject(mesh.name);go.transform.SetParent(parent.transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<FabricWearOwned>().mesh=mesh;
            var view=go.AddComponent<MeshRenderer>().Unbounced();
            view.sharedMaterial=fabricMats[0];view.shadowCastingMode=ShadowCastingMode.Off;
            return view;
        }
        // Drain the nearest page first. A teleport can leave dozens of ready pages.
        void Upload68(FabricLive live){
            long start=Timer68.GetTimestamp();
            var page=live.houses68;
            var b=page.parts68[page.next68];
            int size=b.close68.Bytes68+b.low68.Bytes68;
            int held=b.close68.Capacity68+b.low68.Capacity68;
            pendingBytes68-=held;page.held68-=held;
            page.parts68[page.next68++]=null;
            if(size==0)return;
            var near=Surface68(live.near,b.close68);
            var far=b.low68.vertices68.Count>0?Surface68(live.near,b.low68):null;
            Solid18.Reach(near.gameObject,b.center68,70,near,144,far);
            var cast=new GameObject("Fitting shadows");cast.transform.SetParent(live.near.transform,false);
            cast.AddComponent<MeshFilter>().sharedMesh=near.GetComponent<MeshFilter>().sharedMesh;
            var shadow=cast.AddComponent<MeshRenderer>().Unbounced();
            shadow.sharedMaterial=near.sharedMaterial;shadow.shadowCastingMode=ShadowCastingMode.ShadowsOnly;
            Solid18.Reach(cast,b.center68,40,shadow);
            bytes68+=size;page.bytes68+=size;
            long elapsed=Timer68.GetTimestamp()-start;
            uploadTicks68+=elapsed;worst68=Math.Max(worst68,elapsed);
        }
        void Retire68(FabricLive live){
            pendingBytes68-=live.houses68?.held68??0;
            bytes68-=live.houses68?.bytes68??0;live.houses68=null;
        }
    }
}
