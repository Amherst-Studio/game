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
        sealed class Entry {
            internal int[] dent152Sizes;
            internal int Dent152Count(int side){
                int n=0;
                for(int i=1;i<runs[side].Length;i+=2)n+=runs[side][i];
                return n*3;
            }
            public int triangles;public int[][] runs=new int[2][];}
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
        // Only the readable crash copy has extra faces. Preserve the sorted door boundaries.
        internal static void Dent152Panel(string part,ref Vector3[] points,ref Vector3[] normals,ref Vector2[] uv,ref int[] ids){
            if(Table.TryGetValue(part,out var e)){
                int left=e.Dent152Count(0),right=e.Dent152Count(1);
                e.dent152Sizes=new[]{ids.Length-left-right,left,right};
                Cars18.Dent152Divide(e.dent152Sizes,ref points,ref normals,ref uv,ref ids,int.MaxValue);
            }else Cars18.Dent152Divide(new[]{ids.Length},ref points,ref normals,ref uv,ref ids,int.MaxValue);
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
            bool divided=mesh.GetIndexCount(0)!=e.triangles*3;
            int left=divided?e.dent152Sizes[1]:e.Dent152Count(0);
            int right=divided?e.dent152Sizes[2]:e.Dent152Count(1);
            int body=divided?e.dent152Sizes[0]:e.triangles*3-left-right;
            return new[]{whole.Take(part+" body",(0,body)),whole.Take(part+" left door",(body,left)),whole.Take(part+" right door",(body+left,right))};
        }

        internal struct Panel52 {
            internal Bounds box;
            internal Vector3 grip;
        }
        // Cast across the panel, so mirrors and flared wheel arches cannot set the grip depth.
        internal static Panel52 Measure52(Vector3[] points,int[] indices,int start,int count,int trim=0,int trimCount=0){
            var box=new Bounds(points[indices[start]],Vector3.zero);
            for(int i=start;i<start+count;i++)box.Encapsulate(points[indices[i]]);
            var grip=box.min+new Vector3(0,Mathf.Min(.78f,box.size.y*.72f),box.size.z*.16f);
            float sign=Mathf.Sign(box.center.x);
            grip.x=box.center.x+sign*box.extents.x;
            // Some bodies put the metal around the handle in the trim submesh.
            float best=float.PositiveInfinity;
            var target=grip;
            void Consider(Vector3 hit){
                float y=hit.y-target.y,z=hit.z-target.z;
                float distance=y*y+z*z;
                if(distance<best-1e-7f||distance<=best+1e-7f&&hit.x*sign>grip.x*sign){
                    best=distance;grip=hit;
                }
            }
            void Edge(Vector3 a,Vector3 b){
                var d=b-a;
                float length=d.y*d.y+d.z*d.z;
                float k=length>1e-9f?Mathf.Clamp01(((target.y-a.y)*d.y+(target.z-a.z)*d.z)/length):0;
                Consider(a+d*k);
            }
            void Face(int first,int length){
                for(int i=first;i<first+length;i+=3){
                    var a=points[indices[i]];var b=points[indices[i+1]]-a;var c=points[indices[i+2]]-a;
                    float det=b.y*c.z-c.y*b.z;
                    if(Mathf.Abs(det)>1e-8f){
                        var d=target-a;
                        float u=(d.y*c.z-c.y*d.z)/det,v=(b.y*d.z-d.y*b.z)/det;
                        if(u>=0&&v>=0&&u+v<=1){Consider(a+b*u+c*v);continue;}
                    }
                    if(best>1e-7f){Edge(a,a+b);Edge(a+b,a+c);Edge(a+c,a);}
                }
            }
            Face(start,count);Face(trim,trimCount);
            return new Panel52{box=box,grip=grip};
        }
        static readonly Dictionary<Mesh,Panel52> panels52=new Dictionary<Mesh,Panel52>();
        internal static Panel52 PanelFor52(Transform model,int side){
            Panel52 panel=default;
            for(int i=0;i<model.childCount;i++){
                var filter=model.GetChild(i).GetComponent<MeshFilter>();
                if(!filter||!filter.sharedMesh||!shut.TryGetValue(filter.sharedMesh.name,out var three))continue;
                var mesh=three[side+1];
                if(mesh&&panels52.TryGetValue(mesh,out var p)&&p.box.size.z*p.box.size.y>panel.box.size.z*panel.box.size.y)panel=p;
            }
            return panel;
        }

        // A mesh to take pieces out of.
        internal sealed class Whole
        {
            readonly Vector3[] at,normals;readonly Vector4[] tangents;readonly List<Vector4> dent208UV;
            readonly int[] ids,place;
            public Whole(Mesh from){
                at=from.vertices;normals=from.normals;tangents=from.tangents;dent208UV=new List<Vector4>(at.Length);from.GetUVs(0,dent208UV);ids=from.triangles;place=new int[at.Length];
            }
            // Some inner faces were packed with the fixed trim. Move only those
            // indices in the display copy so grip and damage still use the original ranges.
            int[] cards64,lower64;
            int start64;
            internal int[] Paint67=>lower64;
            internal int[] Cards64(int id,Cars18Body body,int start,bool paint=false){
                bool wagon=id==Cars18.Wagon;
                if(paint&&!wagon)return null;
                float inner=id switch{
                    Cars18.Wagon=>.67f,Cars18.Pickup=>.68f,
                    Cars18.Sedan=>.58f,Cars18.Muscle=>.69f,Cars18.Police or Cars18.Sedan2=>.63f,
                    Cars18.Van or Cars18.Ambulance=>.77f,Cars18.Taxi=>.73f,Cars18.Hatchback=>.62f,_=>0
                };
                if(inner==0)return null;
                var left=body.pieces[0];
                float rear=left.panel52.box.min.z,front=left.Pivot.z;
                int fixedCount=paint?body.bodyIndices:body.trimIndices;
                var group=new byte[fixedCount/3];
                var lengths=new int[body.pieces.Length+1];
                for(int i=0;i<group.Length;i++){
                    int index=start+3*i;
                    var a=at[ids[index]];var b=at[ids[index+1]];var c=at[ids[index+2]];
                    var m=(a+b+c)/3;
                    float x=Mathf.Abs(m.x);
                    // The pickup splits each armrest between fixed trim and the swinging leaf.
                    if(id==Cars18.Pickup){
                        if(x>inner&&x<.76f&&m.y>.83f&&m.y<.94f&&m.z>.29f&&m.z<.69f)
                            group[i]=(byte)(m.x<0?1:2);
                        continue;
                    }
                    // The wagon cut includes only the belt rail. Keep the lower leaf with it.
                    if(wagon?(x>inner&&m.z>rear&&m.z<front+.018f&&m.y>.345f&&m.y<.754f&&
                        Mathf.Min(a.z,Mathf.Min(b.z,c.z))>rear-.035f&&Mathf.Max(a.z,Mathf.Max(b.z,c.z))<front+.065f):
                       x>inner&&x<Mathf.Abs(left.Pivot.x)-.038f&&m.z>rear+.014f&&m.z<front-.025f&&
                       m.y>body.floor-.048f&&m.y<body.Seat.y+.39f&&
                       Mathf.Min(Mathf.Abs(a.x),Mathf.Min(Mathf.Abs(b.x),Mathf.Abs(c.x)))>inner-.045f&&
                       Mathf.Min(a.z,Mathf.Min(b.z,c.z))>rear-.047f)
                        group[i]=(byte)(m.x<0?1:2);
                }
                var copy=new int[paint?start64:ids.Length-start];
                if(paint)lower64=copy;
                else {start64=start;cards64=copy;}
                int write=0,read=start+fixedCount;
                for(int j=0;j<lengths.Length;j++){
                    int before=write;
                    if(j>0){
                        int count=paint?body.pieces[j-1].shell:body.pieces[j-1].trim;
                        System.Array.Copy(ids,read,copy,write,count);read+=count;write+=count;
                    }
                    if(j<3)for(int i=0;i<group.Length;i++)if(group[i]==j){
                        System.Array.Copy(ids,start+i*3,copy,write,3);write+=3;
                    }
                    lengths[j]=write-before;
                }
                return lengths;
            }
            internal Panel52 Panel(int index,int count,int trim=0,int trimCount=0)=>Measure52(at,ids,index,count,trim,trimCount);
            // The triangles of these stretches of the index list, with a submesh for each stretch that has any. Null: none has.
            public Mesh Take(string name,params (int first,int count)[] stretches){
                var from=new List<int>();var parts=new List<int[]>();
                foreach(var (first,count) in stretches){
                    if(count<=0)continue;
                    var mine=new int[count];
                    for(int i=0;i<count;i++){
                        int v=cards64!=null&&first>=start64?cards64[first+i-start64]:(lower64??ids)[first+i];
                        if(place[v]==0){from.Add(v);place[v]=from.Count;}
                        mine[i]=place[v]-1;
                    }
                    parts.Add(mine);
                }
                if(parts.Count==0)return null;
                T[] Some<T>(T[] all){var some=new T[from.Count];for(int i=0;i<some.Length;i++)some[i]=all[from[i]];return some;}
                var mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=name,
                    indexFormat=from.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                // Opening a door must preserve the damage on both sides of the cut.
                using var storage=new Unity.Collections.NativeArray<Vector4>(from.Count,Unity.Collections.Allocator.Temp);
                var uv=storage;
                for(int i=0;i<from.Count;i++)uv[i]=dent208UV[from[i]];
                Deform124Skin.Dent208Stock(mesh,Some(at),Some(normals),uv,tangents.Length==at.Length?Some(tangents):null);
                mesh.subMeshCount=parts.Count;
                for(int i=0;i<parts.Count;i++)mesh.SetTriangles(parts[i],i,false);
                mesh.RecalculateBounds();
                if(name.EndsWith(" door",System.StringComparison.Ordinal))
                    panels52[mesh]=Panel(stretches[0].first,stretches[0].count);
                mesh.UploadMeshData(true);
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
            var mode=own&&!Blur129.cut?MotionVectorGenerationMode.Object:MotionVectorGenerationMode.Camera;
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
            internal readonly Panel52[] panel52=new Panel52[2];
#if AMHERST_TESTS
            internal Transform Door52(int side)=>On?doors[side]:null;
#endif
            public bool On=>root!=null;
            // Called every frame; side 0 left, 1 right, open 0 to 1.
            public void Pose(Transform body,Vector3 hinge,float angle,int side,float open){
                if(body!=root||open<=0)Stop();
                if(open<=0||!body||!body.gameObject.activeInHierarchy)return;
                bool first=root==null;
                if(first)Start(body);
                bool same129=!first&&(stand.position-body.position).sqrMagnitude<16;
                foreach(var v in views)Moves(v,same129);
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
                        if(i>0&&panels52.TryGetValue(three[i],out var p)){
                            var old=panel52[i-1].box.size;
                            if(p.box.size.y*p.box.size.z>old.y*old.z)panel52[i-1]=p;
                        }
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
                foreach(var m in dented){panels52.Remove(m);Object.Destroy(m);}
                panel52[0]=panel52[1]=default;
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
