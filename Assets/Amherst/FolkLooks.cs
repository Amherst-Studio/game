using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // People20 materials and the pose meshes shared by the mid and far draws.
    internal sealed class FolkLooks
    {
        public static int Rigs=3,PerRig=11;   // twelve bodies and three looks with -folk9 (Folk9.cs)
        public const int WalkFrames=16,RunFrames=10,IdleFrames=3;
        public const int FirstRun=WalkFrames,FirstIdle=WalkFrames+RunFrames,BaseFrames=WalkFrames+RunFrames+IdleFrames;
        // Street life: phone, three talking gestures, two seated, then an umbrella walk and stand.
        public const int FirstPhone=BaseFrames,FirstTalk=FirstPhone+1,FirstSit=FirstTalk+3,FirstUmbrella=FirstSit+2,FirstPark=FirstUmbrella+WalkFrames+1,Frames=FirstPark+3;
        // materials[rig*PerRig+look][submesh]
        public readonly Material[][] materials=new Material[Rigs*PerRig][];
        public readonly Mesh[,,] meshes=new Mesh[Rigs,2,Frames];  // Both slots alias one mesh. Selfie141People reads slot 1.
        public int Triangles0,Triangles1;
        readonly List<Mesh> owned=new List<Mesh>();

        // Drivers23Bake clips seated occupants at the window before reducing them.
        public sealed class Reduction {
            int[] map,rep;           // source vertex -> cluster; cluster -> representative source vertex
            int[] weight;
            int[][] triangles;
            Vector2[] uv;
            Vector3[] p,n;Vector4[] t;
            readonly int Count;
            public Reduction(Vector3[] pose,Vector2[] uvs,int[][] subs,float[] cell){
                map=new int[pose.Length];for(int i=0;i<map.Length;i++)map[i]=-1;
                var keys=new Dictionary<(int,int,int,int,int,int),int>(8192);
                var reps=new List<int>(8192);
                triangles=new int[subs.Length][];
                for(int s=0;s<subs.Length;s++){
                    var list=new List<int>(subs[s].Length);
                    var seen=new HashSet<(int,int,int)>();
                    for(int k=0;k<subs[s].Length;k+=3){
                        int a=Cluster(subs[s][k],s),b=Cluster(subs[s][k+1],s),c=Cluster(subs[s][k+2],s);
                        if(a==b||b==c||a==c)continue;
                        if(!seen.Add((a,b,c)))continue;
                        list.Add(a);list.Add(b);list.Add(c);
                    }
                    triangles[s]=list.ToArray();
                }
                int Cluster(int v,int s){
                    if(map[v]>=0)return map[v];
                    var q=pose[v];var w=uvs[v];float size=cell[s];
                    var key=(s,Mathf.FloorToInt(q.x/size),Mathf.FloorToInt(q.y/size),Mathf.FloorToInt(q.z/size),
                        Mathf.FloorToInt(w.x*10),Mathf.FloorToInt(w.y*10));
                    if(!keys.TryGetValue(key,out int id)){id=reps.Count;keys.Add(key,id);reps.Add(v);}
                    return map[v]=id;
                }
                Count=reps.Count;rep=reps.ToArray();
                weight=new int[Count];for(int i=0;i<map.Length;i++)if(map[i]>=0)weight[map[i]]++;
                uv=new Vector2[Count];for(int i=0;i<Count;i++)uv[i]=uvs[rep[i]];
                p=new Vector3[Count];n=new Vector3[Count];t=new Vector4[Count];
            }
            public Mesh Apply(Vector3[] vertices,Vector3[] normals,Vector4[] tangents){
                System.Array.Clear(p,0,Count);System.Array.Clear(n,0,Count);
                for(int i=0;i<map.Length;i++){int c=map[i];if(c<0)continue;p[c]+=vertices[i];n[c]+=normals[i];}
                for(int c=0;c<Count;c++){
                    p[c]/=weight[c];
                    n[c]=n[c].sqrMagnitude>.04f?n[c].normalized:normals[rep[c]];
                    t[c]=tangents[rep[c]];
                }
                var mesh=new Mesh{name="Folk pose"};
                if(Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices=p;mesh.normals=n;mesh.tangents=t;mesh.uv=uv;
                mesh.subMeshCount=triangles.Length;
                for(int s=0;s<triangles.Length;s++)mesh.SetTriangles(triangles[s],s,false);
                mesh.RecalculateBounds();mesh.UploadMeshData(true);
                return mesh;
            }
        }
        public void Own(Mesh mesh)=>owned.Add(mesh);
        public void Dispose(){
            foreach(var mesh in owned)Object.Destroy(mesh);
            owned.Clear();
        }
    }
}
