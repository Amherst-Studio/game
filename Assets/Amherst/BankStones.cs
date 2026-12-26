using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Amherst
{
    public sealed partial class Neighborhood
    {
        readonly Mesh[] stones=new Mesh[6];
        Material mineral;
        void RockKit(){
            var tex=Resources.Load<Texture2D>("BankGranite");
            tex.anisoLevel=6;mineral=Lit(tex,.186f);
            // Three irregular rings give each split piece a shoulder,
            // cleaved planes and a beveled crown. UVs stay inside one swatch.
            var random=new System.Random(17391);
            float R()=>(float)random.NextDouble();
            for(int k=0;k<stones.Length;k++){
                var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
                int sides=6+k%3;
                var ring=new Vector3[3,sides];
                Vector2 offset=new Vector2(k%2*.5f+.252f,(k/2%2)*.5f+.246f);
                void Face(Vector3 a,Vector3 b,Vector3 c){
                    int i=v.Count;
                    v.Add(a);v.Add(b);v.Add(c);
                    tris.Add(i);tris.Add(i+1);tris.Add(i+2);
                    Vector3 n=Vector3.Cross(b-a,c-a).normalized;
                    Vector3 u=Vector3.Cross(n,Mathf.Abs(n.y)>.85f?Vector3.forward:Vector3.up).normalized;
                    Vector3 w=Vector3.Cross(u,n);
                    Vector2 Project(Vector3 p)=>offset+new Vector2(Vector3.Dot(p,u),Vector3.Dot(p,w))*.276f;
                    uv.Add(Project(a));uv.Add(Project(b));uv.Add(Project(c));
                }
                for(int i=0;i<sides;i++){
                    float t=2*Mathf.PI*(i+R()*.46f)/sides,r=.47f+R()*.18f;
                    Vector3 p=new Vector3(Mathf.Cos(t)*r,0,Mathf.Sin(t)*r);
                    ring[0,i]=p*(.77f+.23f*R())+Vector3.down*.49f;
                    ring[1,i]=p+Vector3.up*(.08f+R()*.14f);
                    ring[2,i]=p*(.41f+.39f*R())+Vector3.up*(.29f+R()*.14f);
                }
                for(int i=0;i<sides;i++){
                    int j=(i+1)%sides;
                    for(int row=0;row<2;row++){
                        Face(ring[row,i],ring[row+1,i],ring[row,j]);
                        Face(ring[row,j],ring[row+1,i],ring[row+1,j]);
                    }
                    Face(ring[2,j],ring[2,i],new Vector3(.05f,.465f,-.018f));
                }
                var mesh=stones[k]=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,vertices=v.ToArray(),uv=uv.ToArray(),triangles=tris.ToArray()};
                mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(true);
            }
        }
        void RockBank(Block block,Vector2 origin,Vector2[] shore){
            bool onDam=origin.x>13745&&origin.x<14410&&origin.y>11354&&origin.y<12161;
            var rng=new System.Random(block.tile.cell.x*89051+block.tile.cell.y*7747);
            float R()=>(float)rng.NextDouble();
            var groups=new List<Matrix4x4>[stones.Length];
            for(int j=0;j<48;j++)for(int i=0;i<48;i++){
                float d=shore[i+j*49].x;
                if(!onDam&&(d< -7||d>5))continue;
                var corner=origin+new Vector2(3*i,3*j);
                bool revetment=false;
                if(onDam&&corner.x>13901&&corner.x<14404){
                    float gap=Winsor.Offset(corner,out _,out float side);
                    revetment=gap<40&&side<0;
                }
                if(!revetment&&(d< -7||d>5))continue;
                int density=revetment?3:2;
                for(int a=0;a<density;a++)for(int b=0;b<density;b++){
                    var p=corner+new Vector2(a+.18f+.64f*R(),b+.18f+.64f*R())*(3f/density);
                    float bank=-Data.lakes.Distance(p);
                    if(bank<-.52f)continue;
                    if(revetment){
                        float offset=Winsor.Offset(p,out _,out float side);
                        if(offset<5.55f||offset>34||side>=0||p.x>14398||p.y>12122)continue;
                    }else{
                        if(bank>4.5f||bank<- .32f||Mathf.PerlinNoise(p.x*.119f,p.y*.119f)+R()*.55f<.66f+bank*.10f)continue;
                        var road=Data.Nearest(block.tile,p);
                        if(road.distance-road.width<1.15f)continue;
                    }
                    float w=revetment?.92f+.53f*R():.18f+.84f*R()*R();
                    float h=w*(.43f+R()*.49f)*(revetment?.83f:1);
                    int id=rng.Next(stones.Length);
                    var group=groups[id]??=new List<Matrix4x4>();
                    float angle=360*R();
                    var rot=Quaternion.Euler(-14+R()*28,angle,-12+R()*24);
                    group.Add(Matrix4x4.TRS(Data.World(p,-.084f*h),rot,new Vector3(w,h,w*(.61f+R()*.47f))));
                }
            }
            for(int i=0;i<groups.Length;i++){
                var group=groups[i];
                if(group==null)continue;
                block.shingle??=new List<(int,Matrix4x4[])>();
                for(int j=0;j<group.Count;j+=480){
                    int count=Mathf.Min(480,group.Count-j);
                    var poses=new Matrix4x4[count];group.CopyTo(j,poses,0,count);
                    block.shingle.Add((i,poses));
                }
            }
            BedStones18(block,origin);
        }
        void DrawRocks(Block block,Vector3 eye){
            if(New18.On(New18.Solid))return;        // the stones are objects (Stones18)
            var o=WorldData.Origin(block.tile.cell);
            float dx=Mathf.Max(0,Mathf.Abs(o.x+72-eye.x)-72),dz=Mathf.Max(0,Mathf.Abs(o.y+72+eye.z)-72);
            if(dx*dx+dz*dz>308*308)return;
            var draw=new RenderParams(mineral){receiveShadows=true,shadowCastingMode=dx*dx+dz*dz<88*88?ShadowCastingMode.On:ShadowCastingMode.Off};
            foreach(var group in block.shingle)Graphics.RenderMeshInstanced(draw,stones[group.shape],0,group.poses,group.poses.Length);
        }
    }
}
