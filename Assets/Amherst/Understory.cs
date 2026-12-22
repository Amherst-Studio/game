using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        int brushStart,frondStart;
        Material fronds;
        // Individual segmented fronds arc outward from two or three offset
        // rhizomes. Bramble stems stand above them with a more upright habit.
        static Mesh FrondGroup(int kind){
            var rng=new System.Random(9327+kind*6563);
            float R()=>(float)rng.NextDouble();
            var vertices=new List<Vector3>();
            var normals=new List<Vector3>();
            var uv=new List<Vector2>();
            var faces=new List<int>();
            bool fern=kind<3;
            int shoots=fern?18:14;
            for(int i=0;i<shoots;i++){
                float t=(i+.5f)/shoots;
                float heading=2.39996f*i+R()*.86f;
                var dir=new Vector3(Mathf.Cos(heading),0,Mathf.Sin(heading));
                var side=new Vector3(-dir.z,0,dir.x);
                var basePos=new Vector3((i%3-1)*1.62f,.2f,Mathf.Cos(i%3*2.08f)*1.4f);
                float breadth=fern?.84f+.47f*R():1.11f+.77f*R();
                float lean=(fern?3.1f:1.5f)*(.34f+1.11f*t)+R()*1.4f;
                float pole=(fern?5.2f:9.1f)*(.68f+.46f*R())*(1-.41f*t);
                float fall=fern?pole*t*.79f:pole*t*.18f;
                int col=fern?(i%5==0?3:(i+kind)%3):(i%6==0?6:4+(kind+i)%2+(kind==4&&i%2==0?2:0));
                float twist=R()-.5f;
                for(int j=0;j<=3;j++){
                    float v=j/3f;
                    var center=basePos+dir*(lean*v*v)+Vector3.up*(v*pole-fall*v*v*v);
                    var tangent=(Vector3.up*(pole-3*fall*v*v)+dir*(2*lean*v)).normalized;
                    var up=Vector3.Cross(side,tangent);
                    var span=Quaternion.AngleAxis(twist*(fern?74:138)+v*18,tangent)*side;
                    var n=(up*.6f+Vector3.up*.57f+dir*.22f).normalized;
                    int q=vertices.Count;
                    for(int k=0;k<2;k++){
                        vertices.Add(center+span*((k*2-1)*breadth*(.74f+.34f*v)));
                        normals.Add(n);
                        uv.Add(new Vector2((col%4+.006f+.988f*k)*.25f,1-(col/4+.994f-v*.988f)*.5f));
                    }
                    if(j==0)continue;
                    faces.Add(q-2);faces.Add(q+1);faces.Add(q-1);
                    faces.Add(q-2);faces.Add(q);faces.Add(q+1);
                }
            }
            var mesh=new Mesh{name="Woodland edge "+kind};
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(faces,0);
            mesh.RecalculateBounds();mesh.UploadMeshData(true);
            return mesh;
        }
        // A leafy thicket grows from multiple arching stems, with no exposed
        // tree trunk. Pose scales match the old sapling slots in the map pack.
        static Mesh Brush(int kind){
            var random=new System.Random(kind*439+2639);
            float R()=>(float)random.NextDouble();
            var vertices=new List<Vector3>();
            var normals=new List<Vector3>();
            var uv=new List<Vector2>();
            var faces=new List<int>();
            for(int i=0;i<29;i++){
                float a=i*2.4f+.38f*R(),t=(i+.5f)/29;
                var direction=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                var left=new Vector3(direction.z,0,-direction.x);
                float angle=R()*2.8f;
                int index=vertices.Count;
                float reach=(3.28f+R()*.94f)*Mathf.Sqrt(t);
                float rise=(8.4f+2.75f*R())*Mathf.Sqrt(1-t)+1.62f;
                var tip=direction*reach+Vector3.up*rise;
                int col=kind==0?(i%3==0?0:2):kind==1?(i%5==0?5:0):(i%4==0?1:2);
                if((i&1)!=0)col+=8;
                for(int j=0;j<=2;j++){
                    float f=j*.5f;
                    var stem=direction*(reach*(.056f+.944f*f*f))+Vector3.up*(rise*(.14f+f*.86f)+Mathf.Sin(f*3.14159f)*.72f);
                    var axis=Vector3.Cross(left,tip.normalized);
                    var width=(left*Mathf.Cos(angle)+axis*Mathf.Sin(angle))*(1.67f+.42f*f);
                    for(int side=0;side<2;side++){
                        var v=stem+width*(side*2-1);
                        vertices.Add(v);
                        normals.Add(new Vector3(v.x,v.y*.39f+.39f,v.z).normalized);
                        uv.Add(new Vector2((col%4+.004f+.992f*side)*.25f,1-(col/4+.996f-.992f*f)*.25f));
                    }
                    if(j>0){
                        int k=index+2*j;
                        faces.Add(k-2);faces.Add(k-1);faces.Add(k+1);
                        faces.Add(k-2);faces.Add(k+1);faces.Add(k);
                    }
                }
            }
            var mesh=new Mesh{name="Understory "+kind};
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(faces,0);
            mesh.RecalculateBounds();mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
