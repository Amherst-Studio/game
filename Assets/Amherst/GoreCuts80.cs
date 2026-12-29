using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Read Unity objects on the main thread. Only plain arrays cross to the worker.
        sealed class Model80 {
            internal int[][] tris80;
            internal int[][] group80;
            internal Task ready80;
            internal int present80;
            internal int[] weld80;
            internal readonly HashSet<ulong> open80=new HashSet<ulong>();
            internal readonly Dictionary<int,Task<int[][]>> sets80=new Dictionary<int,Task<int[][]>>();
            internal Task<int[][]> Set80(int key){
                if(!sets80.TryGetValue(key,out var result)){
                    result=Start80(key);sets80.Add(key,result);
                }
                return result;
            }
            Task<int[][]> Start80(int key)=>Task.Run(()=>Build80(key));
            // Cancel interior edges before walking the separate rims. Never join two wounds.
            int[][] Build80(int key){
                int mask=System.Math.Abs(key),n=tris80.Length;
                var result=new int[n+2][];
                var edges=new HashSet<ulong>();
                void Edge80(int x,int y){
                    x=weld80[x];y=weld80[y];
                    if(open80.Contains(((ulong)(uint)x<<32)|(uint)y))return;
                    if(!edges.Remove(((ulong)(uint)y<<32)|(uint)x))
                        edges.Add(((ulong)(uint)x<<32)|(uint)y);
                }
                var indices=new List<int>();
                for(int s=0;s<n;s++){
                    var t=tris80[s];var groups=group80[s];indices.Clear();
                    for(int j=0;j<t.Length;j+=3){
                        if(((mask&(1<<groups[j/3]))!=0)!=(key>0))continue;
                        int x=t[j],y=t[j+1],z=t[j+2];
                        indices.Add(x);indices.Add(y);indices.Add(z);
                        Edge80(x,y);Edge80(y,z);Edge80(z,x);
                    }
                    result[s]=indices.ToArray();
                }
                var next=new Dictionary<int,Stack<int>>();
                foreach(var e in edges){
                    int x=(int)(e>>32);
                    if(!next.TryGetValue(x,out var list))next.Add(x,list=new Stack<int>());
                    list.Push((int)e);
                }
                var cap=new List<int>();var bone=new List<int>();var rim=new List<int>();
                foreach(var pair in next)while(pair.Value.Count!=0){
                    int start=pair.Key,end=start;rim.Clear();
                    do{
                        rim.Add(end);
                        if(!next.TryGetValue(end,out var stack)||stack.Count==0)break;
                        end=stack.Pop();
                    }while(end!=start);
                    if(end!=start||rim.Count<3)continue;
                    // Three fans leave a small triangular center for the bone.
                    int a=rim.Count/3,b=rim.Count*2/3;
                    void Fan80(int first,int last){
                        for(int k=first+1;k<last;k++){
                            cap.Add(rim[first]);cap.Add(rim[(k+1)%rim.Count]);cap.Add(rim[k]);
                        }
                    }
                    Fan80(0,a);Fan80(a,b);Fan80(b,rim.Count);
                    var center=rim.Count<8?cap:bone;
                    center.Add(rim[0]);center.Add(rim[b]);center.Add(rim[a]);
                }
                result[n]=cap.ToArray();result[n+1]=bone.ToArray();return result;
            }
            internal void Sort80(BoneWeight[] weights,int[] bones,Vector3[] vertices){
                // Texture seams duplicate vertices. Leave pre-existing openings alone.
                var shared=new Dictionary<Vector3,int>(vertices.Length);
                weld80=new int[vertices.Length];
                for(int i=0;i<vertices.Length;i++){
                    if(!shared.TryGetValue(vertices[i],out int k))shared.Add(vertices[i],k=i);
                    weld80[i]=k;
                }
                void Pair80(int u,int v){
                    int a=weld80[u],b=weld80[v];
                    if(!open80.Remove(((ulong)(uint)b<<32)|(uint)a))open80.Add(((ulong)(uint)a<<32)|(uint)b);
                }
                group80=new int[tris80.Length][];
                for(int s=0;s<tris80.Length;s++){
                    var t=tris80[s];var groups=group80[s]=new int[t.Length/3];
                    for(int j=0;j<t.Length;j+=3){
                        Pair80(t[j],t[j+1]);Pair80(t[j+1],t[j+2]);Pair80(t[j+2],t[j]);
                        var a=weights[t[j]];var b=weights[t[j+1]];var c=weights[t[j+2]];
                        int x=bones[a.boneIndex0],y=bones[b.boneIndex0],z=bones[c.boneIndex0];
                        groups[j/3]=x==y||x==z?x:y==z?y:a.weight0>=b.weight0&&a.weight0>=c.weight0?x:b.weight0>=c.weight0?y:z;
                        present80|=1<<groups[j/3];
                    }
                }
            }
        }
        readonly Dictionary<Mesh,Model80> models80=new Dictionary<Mesh,Model80>();
        Model80 Prepare80(SkinnedMeshRenderer skin,Rag10Doll d){
            var mesh=skin.sharedMesh;
            if(!mesh||!mesh.isReadable)return null;
            if(models80.TryGetValue(mesh,out var m))return m;
            return Read80(mesh,skin,d);
        }
        Model80 Read80(Mesh mesh,SkinnedMeshRenderer skin,Rag10Doll d){
            var weights=mesh.boneWeights;
            if(weights.Length!=mesh.vertexCount)return null;
            var bones=skin.bones;var ids=new int[bones.Length];
            for(int k=0;k<bones.Length;k++)for(var t=bones[k];t&&t!=d.root;t=t.parent){
                int n=System.Array.IndexOf(d.bone,t);
                if(n>=0){ids[k]=n;break;}
            }
            var m=new Model80{tris80=new int[mesh.subMeshCount][]};
            for(int i=0;i<mesh.subMeshCount;i++)m.tris80[i]=mesh.GetTriangles(i);
            var vertices=mesh.vertices;
            models80.Add(mesh,m);m.ready80=Task.Run(()=>m.Sort80(weights,ids,vertices));return m;
        }
        sealed class Body80 {
            internal Rag10Body rag80;
            internal float age80;
            internal int count80,next80,code80;
            internal bool pool80,slide80;
            internal Vector3 last80;
            internal readonly int[] mask80=new int[4];
            internal readonly Piece80[] loose80=new Piece80[4];
            internal readonly List<SkinnedMeshRenderer> skins80=new List<SkinnedMeshRenderer>(16);
            internal readonly List<Material[]> saved80=new List<Material[]>(16);
            internal readonly List<Mesh> original80=new List<Mesh>(16);
            internal readonly List<Mesh> cut80=new List<Mesh>(16);
        }
        sealed class Piece80 {
            internal Rigidbody rb80;
            internal SphereCollider shape80;
            internal Body80 owner80;
            internal float age80;
            internal bool landed80;
            internal int used80,joint80;
            #if AMHERST_TESTS
            internal readonly Dictionary<MeshFilter,Model80> sources80=new Dictionary<MeshFilter,Model80>();
#endif
            internal readonly List<MeshFilter> layers80=new List<MeshFilter>(6);
        }
        readonly Piece80[] parts80=new Piece80[24];
        readonly Body80[] bodies80=new Body80[6];
        void InitCuts80(){
            for(int i=0;i<6;i++)bodies80[i]=new Body80();
            for(int i=0;i<24;i++){
                var go=new GameObject("Detached"){layer=Rag10Layer};go.transform.SetParent(root80.transform,false);go.SetActive(false);
                var rb=go.AddComponent<Rigidbody>();rb.mass=3;rb.interpolation=RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                parts80[i]=new Piece80{rb80=rb,shape80=go.AddComponent<SphereCollider>()};
            }
        }
        void Park80(Piece80 p){
            if(p.owner80==null)return;
            p.rb80.gameObject.SetActive(false);p.owner80=null;
            foreach(var layer in p.layers80)layer.gameObject.SetActive(false);
            p.used80=0;
        }
        void DisposeCuts80(){
            foreach(var p in parts80)foreach(var layer in p.layers80)Destroy(layer.sharedMesh);
            models80.Clear();
        }
        void Restore80(Rag10Body r){
            if(r==m10Doll)playerHit80=0;
            if(!root80)return;
            foreach(var b in bodies80)if(b.rag80==r)Clear80(b);
        }
        void Clear80(Body80 b){
            if(b.rag80==null)return;
            foreach(var p in b.loose80)if(p!=null&&p.owner80==b&&p.used80==0)Park80(p);
            for(int k=0;k<b.original80.Count;k++){
                var skin=b.skins80[k];
                if(skin&&b.cut80[k]&&skin.sharedMesh==b.cut80[k]){skin.sharedMesh=b.original80[k];skin.sharedMaterials=b.saved80[k];}
                if(b.cut80[k])Destroy(b.cut80[k]);
            }
            var root=b.rag80.doll?.root;
            if(root)foreach(var m in marks80)if(m.life80>0&&m.node80&&m.node80.IsChildOf(root))Hide80(m);
            b.saved80.Clear();b.skins80.Clear();b.cut80.Clear();b.original80.Clear();b.rag80=null;
        }
        static int Mask80(int joint){
            int mask=1<<joint;
            if(joint==4||joint==5)mask|=1<<(joint+2);
            if(joint>=4&&joint<=7)mask|=1<<(8+joint%2);
            if(joint==10||joint==11)mask|=1<<(joint+2);
            return mask;
        }
        void Hit80(Rag10Body r,int id,int code,bool car){
            bool high=(code&128)!=0;code&=127;
            if(code>=112||code<16||gore80==2||!root80||r?.doll==null||id==Danny14||r.folk!=null&&(r.folk.wear&Child22)!=0)return;
            foreach(var old in bodies80)if(old.rag80==r){
                if(old.count80!=0||code<32)return;
                Clear80(old);
            }
            bool shotgun=(code>>4)==6;
            var d=r.doll;int level=shotgun?2:code>>4;
            var dir=Way80(code);var at=(high?d.bone[2]:d.hips).position-dir*.13f;
            int count=gore80==0?level-1:0;
            var b=bodies80[bodyNext80++%6];Clear80(b);
            b.rag80=r;b.age80=0;b.pool80=b.slide80=false;b.last80=at;b.next80=0;b.count80=count;b.code80=code;
            Burst80(at,dir,count>0?60:20);Fx76(count>0?"gore_heavy":"gore_light",at);
            fearUntil80=Valley.Time+14;
            if(car&&level>=2)Splash80();
            MarkAt80(at,-dir,.32f,1.4f,d.bone[high?2:0]);
            if(count==0)return;
            if(level>3)Fx76("gore_spray",at,.6f);
            Fx76(level>4?"gore_crush":"gore_snap",at);
            Fx76((id&1)==0?"gore_tear":"gore_burst",at);
            int side=code&1;
            for(int i=0;i<count;i++){
                int joint=i switch{
                    0=>shotgun?12+side:high?3:4+side+2*(id&1),
                    1=>10+side+2*((id>>1)&1),
                    2=>high?4+side:3,
                    _=>2
                };
                b.mask80[i]=Mask80(joint);
                if(joint==2){
                    // A separated chest carries the arm still attached to it.
                    b.mask80[i]|=(Mask80(10)|Mask80(11))&~b.mask80[1];
                }
                var p=parts80[partNext80++%24];Park80(p);b.loose80[i]=p;
                p.joint80=joint;p.owner80=b;p.age80=0;p.landed80=false;
                var rb=p.rb80;rb.transform.SetPositionAndRotation(d.bone[joint].position,Quaternion.identity);
                p.shape80.radius=joint==2?.21f:.115f;
                if(d.end[joint])p.shape80.center=(d.end[joint].position-d.bone[joint].position)*.55f;
                else p.shape80.center=Vector3.zero;
                // Keep the collider parked until its first visible layer is ready.
            }
            d.root.GetComponentsInChildren(false,b.skins80);
        }

        readonly List<Material> materials80=new List<Material>(12);
        static bool Ready80(Body80 b,Model80 model){
            if(!model.ready80.IsCompletedSuccessfully)return false;
            int all=0;bool ready=true;
            for(int i=0;i<b.count80;i++){
                int mask=b.mask80[i];
                if((mask&model.present80)==0)continue;
                all|=mask;ready&=model.Set80(mask).IsCompletedSuccessfully;
            }
            return all==0||model.Set80(-all).IsCompletedSuccessfully&&ready;
        }
        void Slice80(Mesh mesh,Model80 m,int mask,bool keep,Renderer draw,Material[] mats){
            int n=m.tris80.Length;
            var indices=m.sets80[keep?mask:-mask].Result;
            mesh.subMeshCount=n+2;
            for(int i=0;i<indices.Length;i++)mesh.SetTriangles(indices[i],i,false);
            materials80.Clear();
            for(int i=0;i<n;i++)materials80.Add(mats[Mathf.Min(i,mats.Length-1)]);
            materials80.Add(wet80);materials80.Add(bone80);draw.SetSharedMaterials(materials80);
        }
        void GoreLayer80(Body80 b,SkinnedMeshRenderer skin,Model80 model){
            int all=0;var mats=b.saved80[b.next80]=skin.sharedMaterials;if(mats.Length==0)return;
            for(int i=0;i<b.count80;i++){
                var p=b.loose80[i];if(p.owner80!=b)continue;
                int mask=b.mask80[i];
                if((model.present80&mask)==0)continue;
                all|=mask;
                var rb=p.rb80;
                if(p.used80==p.layers80.Count){
                    var go=new GameObject("Clothing");go.transform.SetParent(rb.transform,false);
                    var layer=go.AddComponent<MeshFilter>();layer.sharedMesh=new Mesh();go.AddComponent<MeshRenderer>();p.layers80.Add(layer);
                }
                var filter=p.layers80[p.used80++];
                #if AMHERST_TESTS
                p.sources80[filter]=model;
#endif
                filter.gameObject.SetActive(true);
                var anchor=b.rag80.doll.bone[p.joint80];
                if(!rb.gameObject.activeSelf){
                    rb.transform.SetPositionAndRotation(anchor.position,anchor.rotation);
                    p.shape80.center=Quaternion.Inverse(anchor.rotation)*p.shape80.center;
                }
                var inverse=Quaternion.Inverse(anchor.rotation);
                filter.transform.localPosition=inverse*(skin.transform.position-anchor.position);
                filter.transform.localRotation=inverse*skin.transform.rotation;
                filter.transform.localScale=skin.transform.lossyScale;
                var mesh=filter.sharedMesh;skin.BakeMesh(mesh);
                Slice80(mesh,model,mask,true,filter.GetComponent<MeshRenderer>(),mats);
                if(!rb.gameObject.activeSelf){
                    rb.gameObject.SetActive(true);
                    rb.linearVelocity=b.rag80.doll.body[0].linearVelocity*.5f+Way80(b.code80)*(4+i)+Vector3.up*(2+i*.38f);
                    rb.angularVelocity=new Vector3(4+i,2,-6+i);
                }
            }
            if(all==0)return;
            var copy=Instantiate(skin.sharedMesh);
            Slice80(copy,model,all,false,skin,mats);
            b.cut80[b.next80]=copy;skin.sharedMesh=copy;
        }
        void TickCuts80(float dt){
            bool sliced=false;
            foreach(var b in bodies80){
                var r=b.rag80;if(r==null)continue;
                if(!r.used||r.rising||r.doll==null){Clear80(b);continue;}
                b.age80+=dt;live80=true;
                if(!sliced&&b.next80<b.skins80.Count){
                    var skin=b.skins80[b.next80];
                    var model=skin&&skin.enabled?Prepare80(skin,r.doll):null;
                    if(model==null||model.ready80.IsFaulted||Ready80(b,model)){
                        b.saved80.Add(null);b.original80.Add(skin?skin.sharedMesh:null);b.cut80.Add(null);
                        if(model!=null&&model.ready80.IsCompletedSuccessfully){GoreLayer80(b,skin,model);sliced=true;}
                        b.next80++;
                    }
                }
                if(b.pool80)continue;
                var pos=r.doll.hips.position;
                if((pos-b.last80).sqrMagnitude>.35f){
                    b.last80=pos;Road80(pos,.12f);
                    if(!b.slide80&&pos.y-Rag10Ground(pos)<.4f){Fx76("gore_slide",pos);b.slide80=true;}
                }
                if(b.age80>1.2f&&(r.folk!=null?Guns27Dead(r.folk):b.code80>=32)&&pos.y-Rag10Ground(pos)<.42f){
                    b.pool80=true;Road80(pos,1.25f,true);Fx76("gore_drop",pos);
                }
            }
            foreach(var p in parts80){
                if(p.owner80==null||p.used80==0)continue;
                var rb=p.rb80;var pos=rb.position;p.age80+=dt;live80=true;
                if(p.age80>60||p.age80>4&&!Valley.Visible(pos,1)){Park80(p);continue;}
                if(p.age80<2.5f&&(int)(p.age80*6)!=(int)((p.age80-dt)*6)){
                    Burst80(pos,Vector3.down,2);Road80(pos,.055f);
                }
                if(p.landed80&&rb.IsSleeping())continue;
                if(!p.landed80&&chassis&&(pos-chassis.position).sqrMagnitude<6&&rb.linearVelocity.y<0&&
                    Physics.Raycast(pos,Vector3.down,out var hood80,.26f,~0,QueryTriggerInteraction.Ignore)&&hood80.rigidbody==chassis){
                    p.landed80=true;Fx76("gore_hood",pos);continue;
                }
                float y=Rag10Ground(pos);
                float low=Rag10Lowest(rb,p.shape80);
                if(low<y-.04f){rb.position+=Vector3.up*(y-low);var v=rb.linearVelocity;v.y=Mathf.Max(0,v.y);rb.linearVelocity=v;}
                if(!p.landed80&&low<y+.06f){
                    p.landed80=true;
                    Fx76(GroundKind(Move10Map(pos))==Valley.Ground.Grass?"gore_grass":"gore_road",pos);
                }
            }
        }
    }
}
