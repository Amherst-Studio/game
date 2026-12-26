using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        static readonly Vector2Int EastOwner=new Vector2Int(4,-8);
        static readonly Vector2Int EastAddress=Address(705.4f,-1016.6f);
        GameObject eastShell,eastNear;
        readonly Mesh[] eastPaving=new Mesh[9];
        int eastGrid;
        static readonly int[] FarPaving18={8,22};
        readonly Mesh[] eastCompact18=new Mesh[9];

        // Read the surveyed geometry once, including the original glass,
        // doorknobs, stepped porch and deck. It is no longer tied to the
        // legacy 795 m circle. The remaining packet fragments stay on it.
        SurfaceBuffers SplitEast(byte[] faces){
            var asset=Resources.Load<TextAsset>("East");
            if(asset==null)throw new InvalidDataException("Missing East packet");
            try{
                using var r=new BinaryReader(new MemoryStream(asset.bytes));
                if(r.ReadInt32()!=0x31534145||!loopHomes.Contains(EastAddress))
                    throw new InvalidDataException("Expected East EAS1 parcel");
                int end=r.ReadInt32(),deck=r.ReadInt32(),after=r.ReadInt32(),site=r.ReadInt32(),count=faces.Length/72;
                if(!(0<end&&end<deck&&deck<after&&after<site&&site<count))
                    throw new InvalidDataException("East packet bounds");

                SurfaceBuffers Select(int a,int b,int c,int d){
                    int n=(b-a+d-c)*36;
                    var raw=new byte[2*n];
                    for(int k=0;k<2;k++){
                        int at=k*count*36;
                        Buffer.BlockCopy(faces,at+36*a,raw,k*n,36*(b-a));
                        if(d>c)Buffer.BlockCopy(faces,at+36*c,raw,k*n+36*(b-a),36*(d-c));
                    }
                    return DecodeSurface(raw,-3);
                }
                GameObject Part(string label,SurfaceBuffers buffer){
                    var materials=new List<Material>();
                    for(int j=0;j<buffer.groupCount;j++){
                        if(buffer.groups[j].Count==0)continue;
                        buffer.groups[materials.Count]=buffer.groups[j];
                        materials.Add(j==14?hearthGlass:fronts[j]);
                    }
                    buffer.groupCount=materials.Count;
                    var part=UploadSurface(buffer,-3);
                    loopMeshes.Add(part);
                    var obj=Make(transform,label,part,materials[0]);
                    obj.GetComponent<MeshRenderer>().sharedMaterials=materials.ToArray();
                    return obj;
                }
                eastShell=Part("Cherry Lane 4571 and deck 6009",Select(0,end,deck,after));
                eastNear=Part("Cherry Lane 1078 and walk 2427",Select(end,deck,after,site));
                for(int grid=0;grid<9;grid++){
                    var paving=DecodeSurface(HearthSection(r),-3);
                    var mesh=eastPaving[grid]=UploadSurface(paving,-3);
                    eastCompact18[grid]=Compact18(paving,FarPaving18);
                    if(mesh.subMeshCount!=23||mesh.GetIndexCount(8)==0||mesh.GetIndexCount(22)==0)
                        throw new InvalidDataException("Missing East ground layer");
                    mesh.name="Cherry Lane 1078 + 2427 grid "+grid;
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("East trailing data");
                return Select(site,count,0,0);
            }finally{Resources.UnloadAsset(asset);}
        }
        void UpdateEast(){
            bool live=active.ContainsKey(EastOwner);
            bool show=live||(!testHideDistance&&Distance(previous,EastOwner)<=FarCells);
            if(eastShell.activeSelf!=show)eastShell.SetActive(show);
            if(eastNear.activeSelf!=live)eastNear.SetActive(live);
        }
        void DrawEastGround(RenderParams args){
            if(!eastShell.activeSelf||eastNear.activeSelf)return;
            var mesh=eastPaving[eastGrid];
            if(!GeometryUtility.TestPlanesAABB(planes,mesh.bounds))return;
            args.material=fronts[8];
            Graphics.RenderMesh(args,mesh,8,Matrix4x4.identity);
            args.material=fronts[22];
            Graphics.RenderMesh(args,mesh,22,Matrix4x4.identity);
        }
    }
}
