using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        readonly List<Mesh> fascia=new List<Mesh>();
        Material running,reverse;
        // Rear body samples run from the center out to each shoulder. Lens
        // strips follow the curvature of the hatch at the actual car scale.
        static readonly float[,] hatch={
            {1.937f,1.936f,1.935f,1.931f,1.926f,1.918f,1.907f,1.891f,1.872f,1.846f,1.820f},
            {1.928f,1.927f,1.925f,1.922f,1.916f,1.908f,1.896f,1.880f,1.859f,1.830f,1.800f},
            {1.911f,1.911f,1.909f,1.905f,1.899f,1.890f,1.878f,1.861f,1.836f,1.802f,1.767f},
            {1.880f,1.880f,1.878f,1.874f,1.868f,1.859f,1.846f,1.828f,1.797f,1.754f,1.716f},
            {1.825f,1.824f,1.822f,1.819f,1.810f,1.804f,1.794f,1.773f,1.729f,1.673f,1.61f}
        };
        static Vector3 Rear(float x,float y,float depth){
            float u=Mathf.Abs(x*10),v=(y-.59f)/.07f;
            int a=Mathf.Min(9,(int)u),b=Mathf.Min(3,(int)v);
            float z=Mathf.Lerp(Mathf.Lerp(hatch[b,a],hatch[b,a+1],u-a),Mathf.Lerp(hatch[b+1,a],hatch[b+1,a+1],u-a),v-b);
            return new Vector3(x,y,-z-depth);
        }
        void RearLighting(Transform parent){
            running=new Material(CarFinish(13));reverse=new Material(CarFinish(14));
            StockLens(1,running,new Color(1100,8,1));StockLens(3,reverse);
            void Rib(float sign,float start,float end,float height,float thickness,float rise,float depth,Material mat){
                var vertices=new List<Vector3>();var indices=new List<int>();
                for(int k=0;k<=32;k++){
                    float f=k/32f,x=Mathf.Lerp(start,end,f),y=height+rise*Mathf.Pow(x,3);
                    vertices.Add(Rear(sign*x,y+thickness*.5f,depth));vertices.Add(Rear(sign*x,y-thickness*.5f,depth));
                    int b=2*k;
                    // Mirrored, the left half turns the other way round, or its normals point into the car.
                    if(k<32)indices.AddRange(sign>0?new[]{b,b+2,b+1,b+1,b+2,b+3}:new[]{b,b+1,b+2,b+1,b+3,b+2});
                }
                var mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();fascia.Add(mesh);
                var piece=new GameObject("Rear lamp");piece.transform.SetParent(parent,false);
                piece.AddComponent<MeshFilter>().sharedMesh=mesh;piece.AddComponent<MeshRenderer>().Unbounced().sharedMaterial=mat;
            }
            foreach(int side in new[]{-1,1}){
                Rib(side,0,.94f,.705f,.155f,.079f,.011f,CarFinish(0));
                Rib(side,0,.918f,.751f,.017f,.08f,.021f,running);
                Rib(side,.395f,.923f,.71f,.043f,.068f,.021f,CarFinish(13));
                Rib(side,.562f,.877f,.663f,.016f,.07f,.021f,running);
                Rib(side,.278f,.365f,.702f,.035f,.064f,.019f,reverse);
            }
        }
        void ReleaseLights(){
            LampRelease();
            doors18.Stop();
            if(fascia.Count>0)Doors18.Clear();
            ReleaseGarage();
            foreach(var mesh in fascia)Destroy(mesh);
            foreach(var mat in finish.Values)Destroy(mat);
            Destroy(running);Destroy(reverse);
        }
    }
}
