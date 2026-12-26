using System.IO;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        // Indexed, measured pavement for the two Main × Whitney approach
        // cells. Independent of home registration, collision and WalkLift.
        static readonly Vector2Int[] junctionWalkKeys={new(3,10),new(3,11)};
        readonly Mesh[,] junctionSurfaces=new Mesh[2,3];

        void InitJunctionApproach(){
            var asset=Resources.Load<TextAsset>("JunctionWalks");
            if(asset==null)throw new InvalidDataException("Missing JunctionWalks");
            try{
                using var r=new BinaryReader(new MemoryStream(asset.bytes));
                if(r.ReadUInt32()!=0x314c574a||r.ReadInt32()!=2)
                    throw new InvalidDataException("Expected JWL1 walk surfaces");
                for(int row=0;row<2;row++)for(int variant=0;variant<3;variant++){
                    var key=new Vector2Int(r.ReadUInt16(),r.ReadUInt16());
                    int west=r.ReadUInt16(),east=r.ReadUInt16(),grid=r.ReadUInt16(),slot=r.ReadUInt16();
                    int count=r.ReadUInt16(),size=r.ReadUInt16();
                    if(key!=junctionWalkKeys[row]||grid!=variant+1||slot!=30||
                        west!=(row==0?5306:5134)||east!=(row==0?5171:5121)||
                        count<3||size<3||size%3!=0)
                        throw new InvalidDataException("Junction walk ownership");
                    var points=new Vector3[count];
                    var tex=new Vector2[count];
                    var index=new int[size];
                    for(int p=0;p<count;p++){
                        points[p]=new Vector3(r.ReadSingle(),r.ReadSingle(),-r.ReadSingle());
                        tex[p]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    }
                    for(int p=0;p<size;p++){
                        int t=r.ReadUInt16();
                        if(t>=count)throw new InvalidDataException("Junction walk index");
                        index[p]=t;
                    }
                    var mesh=junctionSurfaces[row,variant]=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,
                        name=$"Main walks {west}/{east} grid {grid}",
                        vertices=points,uv=tex,triangles=index
                    };
                    mesh.RecalculateNormals();
                    mesh.UploadMeshData(true);
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)
                    throw new InvalidDataException("Trailing JWL1 data");
            }finally{Resources.UnloadAsset(asset);}
        }

        void DrawJunctionApproach(RenderParams args){
            // Never infer this from the moving player. The published paint
            // and horizon may lag a crossing while the worker is preparing.
            args.material=fronts[30];
            for(int row=0;row<2;row++){
                var key=junctionWalkKeys[row];
                if(active.ContainsKey(key)||!painted.TryGetValue(key,out var tile))continue;
                var mesh=junctionSurfaces[row,tile.grid-1];
                if(GeometryUtility.TestPlanesAABB(planes,mesh.bounds))
                    Graphics.RenderMesh(args,mesh,0,Matrix4x4.identity);
            }
        }

        void ReleaseJunctionApproach(){
            foreach(var mesh in junctionSurfaces)if(mesh!=null)Destroy(mesh);
        }
    }
}
