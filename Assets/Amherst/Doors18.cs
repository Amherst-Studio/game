using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // The doors of the player's own two cars. Their models came as one body, with the doors as loose pieces in it;
    // StreamingAssets/Cars18/doors.bytes (town/vehicles/doors.py of the workspace) names the triangles of each door.
    // They go to the end of the index list, and body and doors are kept once more as meshes of their own. A shut car is
    // drawn whole, as it always was; only while a door moves do those three stand in its place, each on its own object.
    static class Doors18
    {
        sealed class Entry {public int triangles;public int[][] runs=new int[2][];}
        static Dictionary<string,Entry> table;
        static Dictionary<string,Entry> Table{get{
            if(table!=null)return table;
            table=new Dictionary<string,Entry>();
            var path=Path.Combine(Application.streamingAssetsPath,"Cars18/doors.bytes");
            if(!File.Exists(path))return table;
            using(var r=new BinaryReader(File.OpenRead(path))){
                if(r.ReadUInt32()!=0x52383144)throw new InvalidDataException("Unknown door list");
                for(int n=r.ReadInt32();n>0;n--){
                    var name=Encoding.ASCII.GetString(r.ReadBytes(r.ReadInt32()));
                    var e=new Entry{triangles=r.ReadInt32()};
                    for(int s=0;s<2;s++){e.runs[s]=new int[r.ReadInt32()*2];for(int i=0;i<e.runs[s].Length;i++)e.runs[s][i]=r.ReadInt32();}
                    table.Add(name,e);
                }
            }
            return table;
        }}
        // Body first, then the left door, then the right one.
        public static void Sort(string part,int[] ids){
            if(!Table.TryGetValue(part,out var e))return;
            if(e.triangles*3!=ids.Length){Debug.LogError("AMHERST doors18: the list is of another model, doors stay shut: "+part);Table.Remove(part);return;}
            var side=new byte[e.triangles];
            for(int s=0;s<2;s++)for(int i=0;i<e.runs[s].Length;i+=2)for(int k=0;k<e.runs[s][i+1];k++)side[e.runs[s][i]+k]=(byte)(s+1);
            var from=(int[])ids.Clone();int at=0;
            for(int s=0;s<3;s++)for(int t=0;t<side.Length;t++)if(side[t]==s){ids[at++]=from[t*3];ids[at++]=from[t*3+1];ids[at++]=from[t*3+2];}
        }
        // Body, left door, right door of each part. Taken just before it goes to the graphics card, where it cannot be read.
        static readonly Dictionary<string,Mesh[]> shut=new Dictionary<string,Mesh[]>();
        public static void Keep(Mesh mesh){
            var part=mesh.name;
            if(!Table.ContainsKey(part)||shut.TryGetValue(part,out var made)&&(made[0]||made[1]))return;
            shut[part]=Cut(mesh,part);
        }
        static Mesh[] Cut(Mesh mesh,string part){
            var e=Table[part];var whole=new Whole(mesh);
            int Count(int s){int n=0;for(int i=1;i<e.runs[s].Length;i+=2)n+=e.runs[s][i];return n*3;}
            int left=Count(0),right=Count(1),body=e.triangles*3-left-right;
            return new[]{whole.Take(part+" body",(0,body)),whole.Take(part+" left door",(body,left)),whole.Take(part+" right door",(body+left,right))};
        }

        // A mesh to take pieces out of.
        internal sealed class Whole
        {
            readonly Vector3[] at,normals;readonly Vector4[] tangents;readonly Vector2[] uv;
            readonly int[] ids,place;
            public Whole(Mesh from){
                at=from.vertices;normals=from.normals;tangents=from.tangents;uv=from.uv;ids=from.triangles;place=new int[at.Length];
            }
            // The triangles of these stretches of the index list, with a submesh for each stretch that has any. Null: none has.
            public Mesh Take(string name,params (int first,int count)[] stretches){
                var from=new List<int>();var parts=new List<int[]>();
                foreach(var (first,count) in stretches){
                    if(count<=0)continue;
                    var mine=new int[count];
                    for(int i=0;i<count;i++){
                        int v=ids[first+i];
                        if(place[v]==0){from.Add(v);place[v]=from.Count;}
                        mine[i]=place[v]-1;
                    }
                    parts.Add(mine);
                }
                if(parts.Count==0)return null;
                T[] Some<T>(T[] all){var some=new T[from.Count];for(int i=0;i<some.Length;i++)some[i]=all[from[i]];return some;}
                var mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=name,
                    indexFormat=from.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16,vertices=Some(at),normals=Some(normals),uv=Some(uv)};
                if(tangents.Length==at.Length)mesh.tangents=Some(tangents);
                mesh.subMeshCount=parts.Count;
                for(int i=0;i<parts.Count;i++)mesh.SetTriangles(parts[i],i,false);
                mesh.RecalculateBounds();mesh.UploadMeshData(true);
                foreach(int v in from)place[v]=0;
                return mesh;
            }
        }
        // One renderer among the moving parts of a car: it is lit and shadowed, but throws no bounced light.
        internal static MeshRenderer Stand(Transform home,Mesh mesh,ShadowCastingMode shadows,params Material[] materials){
            var r=Solid18.Stand(home,mesh.name,mesh,null,Matrix4x4.identity,shadows);
            r.transform.SetParent(home,false);r.transform.localPosition=Vector3.zero;r.transform.localRotation=Quaternion.identity;
            r.sharedMaterials=materials;return r;
        }
        // Where a part turned about its pins goes, in the space of the car.
        internal static void Turn(Transform part,Vector3 pins,Quaternion turn){part.localRotation=turn;part.localPosition=pins-turn*pins;}
        // An object that has just appeared was nowhere a frame ago: only from its second frame does its own movement count.
        internal static void Moves(MeshRenderer view,bool own){
            var mode=own?MotionVectorGenerationMode.Object:MotionVectorGenerationMode.Camera;
            if(view.motionVectorGenerationMode!=mode)view.motionVectorGenerationMode=mode;
        }

        // One car whose door is moving.
        internal sealed class Swing
        {
            readonly List<Renderer> hidden=new List<Renderer>();
            readonly List<MeshRenderer> views=new List<MeshRenderer>();
            readonly List<Mesh> dented=new List<Mesh>();
            readonly Transform[] doors=new Transform[2];
            Transform root,stand;
            public bool On=>root!=null;
            // Called every frame; side 0 left, 1 right, open 0 to 1.
            public void Pose(Transform body,Vector3 hinge,float angle,int side,float open){
                if(body!=root||open<=0)Stop();
                if(open<=0||!body||!body.gameObject.activeInHierarchy)return;
                bool first=root==null;
                if(first)Start(body);
                foreach(var v in views)Moves(v,!first);
                if(side==0)hinge.x=-hinge.x;
                stand.SetPositionAndRotation(body.position,body.rotation);stand.localScale=body.lossyScale;
                for(int s=0;s<2;s++)Turn(doors[s],hinge,s==side?Quaternion.AngleAxis((side==0?angle:-angle)*open,Vector3.up):Quaternion.identity);
            }
            void Start(Transform body){
                root=body;
                stand=new GameObject("Open car").transform;
                for(int s=0;s<2;s++){doors[s]=new GameObject(s==0?"Left door":"Right door").transform;doors[s].SetParent(stand,false);}
                foreach(Transform child in body){
                    var view=child.GetComponent<MeshRenderer>();var filter=child.GetComponent<MeshFilter>();
                    if(!view||!filter||!filter.sharedMesh||view.forceRenderingOff)continue;
                    var mesh=filter.sharedMesh;
                    // Scratches lie on the shut door: not to be left hanging in the air.
                    if(child.name.StartsWith("Crash8 scrapes")){hidden.Add(view);view.forceRenderingOff=true;continue;}
                    if(!shut.TryGetValue(mesh.name,out var three)||mesh.subMeshCount!=1)continue;
                    // A dented body is a copy that can be read: its doors have dents of their own.
                    if(mesh.isReadable){three=Cut(mesh,mesh.name);foreach(var m in three)if(m)dented.Add(m);}
                    for(int i=0;i<3;i++){
                        if(!three[i])continue;
                        var v=Stand(i==0?stand:doors[i-1],three[i],view.shadowCastingMode,view.sharedMaterial);
                        v.gameObject.layer=view.gameObject.layer;v.renderingLayerMask=view.renderingLayerMask;
                        v.receiveShadows=view.receiveShadows;v.reflectionProbeUsage=view.reflectionProbeUsage;
                        views.Add(v);
                    }
                    hidden.Add(view);view.forceRenderingOff=true;
                }
            }
            public void Stop(){
                if(root==null)return;
                foreach(var v in hidden)if(v)v.forceRenderingOff=false;
                if(stand){stand.gameObject.SetActive(false);Object.Destroy(stand.gameObject);}
                foreach(var m in dented)Object.Destroy(m);
                hidden.Clear();views.Clear();dented.Clear();root=stand=null;
            }
        }
    }

    public sealed partial class Homecoming
    {
        readonly Doors18.Swing doors18=new Doors18.Swing();
        float doors18Open;int doors18Side;               // set by the boarding (Board18.cs)
        // Front pins of the doors, right side; and how far they open.
        static readonly Vector3 doors18Coupe=new Vector3(.86f,0,.86f),doors18GT=new Vector3(.98f,0,.95f);
        // After the body has its lean for this frame.
        void Doors18Late(){
            if(doors18Open<=0&&!doors18.On)return;
            doors18.Pose(touring?coupe:concept,touring?doors18Coupe:doors18GT,touring?62:56,doors18Side,doors18Open);
        }
    }
}
