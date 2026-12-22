using System.IO;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        // Verge clusters are grouped in 24 m squares. Cull them with the
        // actual camera. No actor, contact, lane or ground-mask ownership.
        (Vector2Int cell,Mesh mesh)[] walkMargins;
        void LoadWalkMargins(){
            var file=Resources.Load<TextAsset>("StrollVerge");
            if(!file)throw new InvalidDataException("Missing Cherry margins");
            try {
                using var r=new BinaryReader(new MemoryStream(file.bytes));
                int magic=r.ReadInt32(),count=r.ReadInt32();
                if(magic!=0x31475653||count<1||count>128)throw new InvalidDataException("Cherry margins");
                walkMargins=new (Vector2Int,Mesh)[count];
                for(int n=0;n<count;n++){
                    var cell=new Vector2Int(r.ReadInt32(),r.ReadInt32());
                    var mesh=ToMesh(HearthSection(r),-3);
                    loopMeshes.Add(mesh);
                    if(cell.y!=-8||cell.x<4||cell.x>5||mesh.subMeshCount!=1||
                       mesh.vertexCount==0||mesh.bounds.size.x>25||mesh.bounds.size.z>25)
                        throw new InvalidDataException("Unexpected Cherry verge "+n);
                    walkMargins[n]=(cell,mesh);
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Trailing verge");
            }finally{Resources.UnloadAsset(file);}
        }
        void DrawWalkMargins(Vector3 eye,RenderParams args){
            if((strollMask&6)==0)return;
            args.material=walls;
            args.receiveShadows=true;
            foreach(var strip in walkMargins){
                var bounds=strip.mesh.bounds;
                if(bounds.SqrDistance(eye)>92*92||!GeometryUtility.TestPlanesAABB(planes,bounds)||
                   !active.ContainsKey(strip.cell))continue;
                Graphics.RenderMesh(args,strip.mesh,0,Matrix4x4.identity);
            }
        }
    }
}
