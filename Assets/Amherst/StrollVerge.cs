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
        // The squares of the two cells as ordinary renderers (issue 118), under the cell's root so that they go with it.
        // They end by LODGroup, which measures to the middle of a square and not to its edge, so its half width is added.
        readonly GameObject[] marginRoot18=new GameObject[2];
        void StandMargins18(int x){
            var cell=new Vector2Int(x,-8);
            if(!active.TryGetValue(cell,out var block)||marginRoot18[x-4]==block.root)return;
            marginRoot18[x-4]=block.root;
            if(Solid18.New)LoadMargins18(cell,block.root.transform);
        }
        // Apart from StandMargins18, which runs every frame: a method with a lambda allocates each time it is called.
        void LoadMargins18(Vector2Int cell,Transform parent){
            var own=System.Array.FindAll(walkMargins,strip=>strip.cell==cell);
            Solid18.Load(parent,"Cherry verges",own.Length,(home,i)=>{
                var box=own[i].mesh.bounds;
                var r=Solid18.Stand(home,"Cherry verge",own[i].mesh,walls,Matrix4x4.identity,UnityEngine.Rendering.ShadowCastingMode.Off);
                Solid18.Reach(r.gameObject,box.center,92+box.extents.magnitude,r);
                return r.gameObject;
            });
        }
        // Skyline.cs calls this each frame; only the objects are made here.
        void DrawWalkMargins(Vector3 eye,RenderParams args){
            if((strollMask&6)==0)return;
            StandMargins18(4);StandMargins18(5);
        }
    }
}
