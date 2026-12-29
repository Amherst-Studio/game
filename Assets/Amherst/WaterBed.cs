using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        Texture2D waterSediment;
        // Sample other mapped channels on the same three-metre terrain grid.
        // Include a fringe only where a corner actually lies below the surface.
        void AtlasBed(Block block){
            const int count=WorldData.Size/3;
            var start=block.tile.cell*count;
            var cells=new List<Vector2Int>();
            for(int j=0;j<count;j++)for(int i=0;i<count;i++){
                var k=start+new Vector2Int(i,j);
                var p=new Vector2(k.x*3,k.y*3);
                if(RiverWetRoot(p)||RiverWetRoot(p+Vector2.right*3)||
                   RiverWetRoot(p+Vector2.up*3)||RiverWetRoot(p+Vector2.one*3))cells.Add(k);
            }
            if(cells.Count==0)return;
            WaterBed(block,cells,true);
            FortGravel(block,cells,true);
        }

        void WaterBed(Block block,List<Vector2Int> cells,bool atlas=false){
            if(Valley.Headless || cells.Count==0)return;
            var points=new List<Vector3>();
            var normals=new List<Vector3>();
            var uv=new List<Vector2>();
            var field=new List<Vector2>();
            var ids=new Dictionary<Vector2Int,int>();
            var sand=new List<int>();
            var silt=new List<int>();

            int Node(Vector2Int key){
                if(ids.TryGetValue(key,out int id))return id;

                ids[key]=id=points.Count;
                float x=3*key.x,s=3*key.y;
                float H(Vector2Int k)=>!atlas&&fortGrid.TryGetValue(k,out var v)?v.bed:Data.Height((Vector2)k*3);
                float bed=H(key);
                float depth=atlas?(RiverAtlasLevel(new Vector2(x,s),out float level)?level-bed:-.35f):fortGrid[key].level-bed;
                // Follow the lowered span too. Clear millimetre grading without moving contact.
                points.Add(new Vector3(x,bed+.014f,-s));
                float dx=H(key-Vector2Int.right)-H(key+Vector2Int.right);
                float dz=H(key+Vector2Int.up)-H(key-Vector2Int.up);
                normals.Add(new Vector3(dx,6,dz).normalized);

                // World-locked grain and broad, irregular pockets of darker silt.
                float bank=Mathf.Clamp01(Mathf.PerlinNoise(x*.137f,s*.137f));
                float bar=Mathf.Clamp01(Mathf.PerlinNoise(x*.071f+31,s*.093f));
                uv.Add(new Vector2(.74f*x+.31f*s+.53f*bank,.74f*s-.31f*x+.67f*bar));
                field.Add(new Vector2(depth+.075f+.09f*bank,depth-.02f-.43f*bar));
                return id;
            }

            // Partition a convex face, interpolating from negative to positive
            // on either traversal so neighbouring tiles agree down to the last bit.
            int Split(int[] src,int count,int axis,int[] high,int[] low,out int below){
                int above=0;
                below=0;
                bool negative=false;
                int a=src[count-1];
                for(int i=0;i<count;i++){
                    int b=src[i];
                    float u=field[a][axis],v=field[b][axis];
                    if((u<0 && v>0)||(u>0 && v<0)){
                        int l=u<0?a:b,h=u<0?b:a;
                        float t=-field[l][axis]/(field[h][axis]-field[l][axis]);
                        int k=points.Count;
                        points.Add(Vector3.Lerp(points[l],points[h],t));
                        normals.Add(Vector3.Lerp(normals[l],normals[h],t).normalized);
                        uv.Add(Vector2.Lerp(uv[l],uv[h],t));
                        field.Add(Vector2.Lerp(field[l],field[h],t));
                        high[above++]=low[below++]=k;
                    }
                    if(v>=0)high[above++]=b;
                    if(v<=0)low[below++]=b;
                    if(v<0)negative=true;
                    a=b;
                }
                if(!negative)below=0;
                return above;
            }
            void Fan(int[] face,int count,List<int> target){
                for(int i=2;i<count;i++){
                    int a=face[0],b=face[i-1],c=face[i];
                    if(Vector3.Cross(points[b]-points[a],points[c]-points[a]).y<=0)continue;
                    target.Add(a);target.Add(b);target.Add(c);
                }
            }
            var tri=new int[3];var wet=new int[4];
            var deep=new int[5];var shelf=new int[5];
            void Face(int a,int b,int c){
                tri[0]=a;tri[1]=b;tri[2]=c;
                int n=Split(tri,3,0,wet,shelf,out _);
                if(n<3)return;
                int m=Split(wet,n,1,deep,shelf,out int r);
                Fan(deep,m,silt);
                Fan(shelf,r,sand);
            }
            foreach(var key in cells){
                int a=Node(key),b=Node(key+Vector2Int.right);
                int c=Node(key+Vector2Int.up),d=Node(key+Vector2Int.one);
                Face(a,b,c);Face(b,d,c);
            }
            if(sand.Count+silt.Count==0)return;
            bool both=sand.Count>0 && silt.Count>0;
            var mesh=new Mesh{name="Riverbed",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            if(points.Count>=65535)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
            mesh.subMeshCount=both?2:1;
            mesh.SetTriangles(sand.Count>0?sand:silt,0);
            if(both)mesh.SetTriangles(silt,1);
            mesh.RecalculateTangents();mesh.UploadMeshData(true);
            (block.bridgeMeshes??=new List<Mesh>()).Add(mesh);
            var granite=riverFinish[2];
            var view=Make(block.root.transform,mesh.name,mesh,granite).GetComponent<MeshRenderer>();
            if(both)view.sharedMaterials=new[]{granite,granite};
            view.shadowCastingMode=ShadowCastingMode.Off;
            if(!waterSediment)waterSediment=Resources.Load<Texture2D>("forest_ground_04");
            var props=new MaterialPropertyBlock();
            if(waterSediment)props.SetTexture("_BaseMap",waterSediment);
            void Tint(int slot,Color color){
                props.SetColor("_BaseColor",color);
                view.SetPropertyBlock(props,slot);
            }
            if(sand.Count>0)Tint(0,new Color(.97f,.93f,.84f));
            if(silt.Count>0)Tint(both?1:0,new Color(.68f,.635f,.57f));
        }
    }
}
