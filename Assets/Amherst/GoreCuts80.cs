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
            readonly Dictionary<ulong,int>[] rims80=new Dictionary<ulong,int>[Rag10Parts];
            internal Task ready80;
            internal bool player80;
            internal int present80;
            internal int[] weld80;
            Vector3[] rest80;
            internal readonly Dictionary<ulong,int> open80=new Dictionary<ulong,int>();
            static ulong Key80(int x,int y)=>((ulong)(uint)x<<32)|(uint)y;
            internal static void Pair80(Dictionary<ulong,int> edges,int x,int y){
                if(x==y)return;
                ulong reverse=Key80(y,x);
                if(edges.TryGetValue(reverse,out int count)){
                    if(count==1)edges.Remove(reverse);else edges[reverse]=count-1;
                }else{
                    ulong key=Key80(x,y);
                    edges.TryGetValue(key,out count);edges[key]=count+1;
                }
            }
            internal readonly Dictionary<int,Task<int[][]>> sets80=new Dictionary<int,Task<int[][]>>();
            internal Task<int[][]> Set80(int key){
                if(!sets80.TryGetValue(key,out var result)){
                    result=CreateMask80(key);sets80.Add(key,result);
                }
                if(result.Status==TaskStatus.Created)result.Start(TaskScheduler.Default);
                return result;
            }
            Task<int[][]> CreateMask80(int key)=>new Task<int[][]>(()=>Build80(key));
            // Cancel interior edges before walking the separate rims. Never join two wounds.
            int[][] Build80(int key){
                int mask=System.Math.Abs(key),n=tris80.Length;
                var result=new int[n+2][];
                var edges=new Dictionary<ulong,int>();
                // Only boundaries between bone groups can change on a hit.
                for(int g=0;g<rims80.Length;g++){
                    if(rims80[g]==null||((mask&(1<<g))!=0)!=(key>0))continue;
                    foreach(var edge in rims80[g])
                        for(int j=0;j<edge.Value;j++)Pair80(edges,(int)(edge.Key>>32),(int)edge.Key);
                }
                var indices=new List<int>();
                for(int s=0;s<n;s++){
                    var t=tris80[s];var groups=group80[s];indices.Clear();
                    for(int j=0;j<t.Length;j+=3){
                        if(((mask&(1<<groups[j/3]))!=0)!=(key>0))continue;
                        int x=t[j],y=t[j+1],z=t[j+2];
                        indices.Add(x);indices.Add(y);indices.Add(z);
                    }
                    result[s]=indices.ToArray();
                }
                var next=new Dictionary<int,Stack<int>>();
                // Keep source seams in the walk so a cut through a cuff can return.
                // Each triangle contributes one arrival and one departure per vertex.
                foreach(var pair in edges){
                    int x=(int)(pair.Key>>32);
                    if(!next.TryGetValue(x,out var list))next.Add(x,list=new Stack<int>());
                    for(int i=0;i<pair.Value;i++)list.Push((int)pair.Key);
                }
                var cap=new List<int>();var bone=new List<int>();var rim=new List<int>();
                var path=new List<int>();var seen=new Dictionary<int,int>();
                foreach(var pair in next)while(pair.Value.Count!=0){
                    path.Clear();seen.Clear();int end=pair.Key;
                    while(next.TryGetValue(end,out var stack)&&stack.Count!=0){
                        seen[end]=path.Count;path.Add(end);end=stack.Pop();
                        if(!seen.TryGetValue(end,out int begin))continue;
                        rim.Clear();bool cut=false;
                        for(int i=begin;i<path.Count;i++){
                            int u=path[i],v=i+1<path.Count?path[i+1]:end;
                            ulong edge=Key80(u,v);
                            if(!open80.TryGetValue(edge,out int old)||edges[edge]>old)cut=true;
                            rim.Add(u);seen.Remove(u);
                        }
                        path.RemoveRange(begin,path.Count-begin);
                        if(!cut||rim.Count<3)continue;
                        // A fold can have several tips. Minimize the longest edge across the cut.
                        int tip=0;
                        float best=float.PositiveInfinity;
                        for(int start=0;start<rim.Count;start++){
                            float span=Strip80(rim,start,best,null,null);
                            if(span<best){best=span;tip=start;}
                        }
                        Strip80(rim,tip,float.PositiveInfinity,cap,bone);
                    }
                }
                result[n]=cap.ToArray();result[n+1]=bone.ToArray();return result;
            }
            float Strip80(List<int> rim,int left,float best,List<int> cap,List<int> bone){
                int n=rim.Count,right=left+n-1;
                float span=0;
                while(right-left>=2){
                    int x=rim[left%n],z=rim[right%n];
                    int a=rim[(left+1)%n],b=rim[(right-1)%n];
                    float l=(rest80[a]-rest80[z]).sqrMagnitude,r=(rest80[x]-rest80[b]).sqrMagnitude;
                    span=System.Math.Max(span,System.Math.Min(l,r));
                    if(span>=best)break;
                    if(cap!=null){
                        var face=n>=8&&right-left==n/2?bone:cap;
                        face.Add(x);face.Add(z);face.Add(l<=r?a:b);
                    }
                    if(l<=r)left++;else right--;
                }
                return span;
            }
            internal void Sort80(BoneWeight[] weights,int[] bones,Vector3[] vertices){
                // Texture seams duplicate vertices. Leave pre-existing openings alone.
                var shared=new Dictionary<Vector3,int>(vertices.Length);
                weld80=new int[vertices.Length];
                for(int i=0;i<vertices.Length;i++){
                    if(!shared.TryGetValue(vertices[i],out int k))shared.Add(vertices[i],k=i);
                    weld80[i]=k;
                }
                void Source80(int g,int u,int v){
                    var rim=rims80[g]??=new Dictionary<ulong,int>();
                    Pair80(rim,weld80[u],weld80[v]);
                }
                group80=new int[tris80.Length][];
                for(int s=0;s<tris80.Length;s++){
                    var t=tris80[s];var groups=group80[s]=new int[t.Length/3];
                    for(int j=0;j<t.Length;j+=3){
                        var a=weights[t[j]];var b=weights[t[j+1]];var c=weights[t[j+2]];
                        int x=bones[a.boneIndex0],y=bones[b.boneIndex0],z=bones[c.boneIndex0];
                        groups[j/3]=x==y||x==z?x:y==z?y:a.weight0>=b.weight0&&a.weight0>=c.weight0?x:b.weight0>=c.weight0?y:z;
                        int g=groups[j/3];present80|=1<<g;
                        Source80(g,t[j],t[j+1]);Source80(g,t[j+1],t[j+2]);Source80(g,t[j+2],t[j]);
                    }
                }
                foreach(var rim in rims80)if(rim!=null)
                    foreach(var edge in rim)
                        for(int j=0;j<edge.Value;j++)Pair80(open80,(int)(edge.Key>>32),(int)edge.Key);
                // Single-bone layers have no cut edges.
                if((present80&(present80-1))!=0)rest80=vertices;
                // These pieces recur across impact speeds and directions.
                for(int joint=3;joint<Rag10Parts;joint++){
                    if(joint==8||joint==9)continue;
                    int mask=Mask80(joint)&present80;
                    if(mask!=0&&!sets80.ContainsKey(mask))sets80.Add(mask,Task.FromResult(Build80(mask)));
                }
                // Allocate the player's work items here so a quiet frame only starts one.
                if(player80)for(int i=0;i<12;i++){
                    int key=WarmKey80(i,present80);
                    if(key!=0&&!sets80.ContainsKey(key))sets80.Add(key,CreateMask80(key));
                }
            }
        }
        readonly Dictionary<Mesh,Model80> models80=new Dictionary<Mesh,Model80>();
        Model80 Prepare80(SkinnedMeshRenderer skin,Rag10Doll d,bool player=false){
            var mesh=skin.sharedMesh;
            if(!mesh||!mesh.isReadable)return null;
            if(models80.TryGetValue(mesh,out var m))return m;
            return Read80(mesh,skin,d,player);
        }
        Model80 Read80(Mesh mesh,SkinnedMeshRenderer skin,Rag10Doll d,bool player){
            var weights=mesh.boneWeights;
            if(weights.Length!=mesh.vertexCount)return null;
            var bones=skin.bones;var ids=new int[bones.Length];
            var root=d?.root??skin.transform.root;
            for(int k=0;k<bones.Length;k++)for(var t=bones[k];t&&t!=root;t=t.parent){
                int n=d==null?-1:System.Array.IndexOf(d.bone,t);
                if(n<0)n=t.name switch{
                    "pelvis"=>0,"spine_01"=>1,"spine_03"=>d!=null&&d.bone[2]==t?2:1,
                    "spine_05"=>2,"head"=>3,"thigh_l"=>4,"thigh_r"=>5,"calf_l"=>6,"calf_r"=>7,
                    "foot_l"=>8,"foot_r"=>9,"upperarm_l"=>10,"upperarm_r"=>11,"lowerarm_l"=>12,"lowerarm_r"=>13,
                    _=>-1
                };
                if(n>=0){ids[k]=n;break;}
            }
            var m=new Model80{player80=player,tris80=new int[mesh.subMeshCount][]};
            for(int i=0;i<mesh.subMeshCount;i++)m.tris80[i]=mesh.GetTriangles(i);
            var vertices=mesh.vertices;
            models80.Add(mesh,m);m.ready80=Task.Run(()=>m.Sort80(weights,ids,vertices));return m;
        }
        sealed class Body80 {
            internal Rag10Body rag80;
            internal float age80;
            internal int count80,next80,code80,piece80;
            internal bool revealed80,glass80;
            internal MeshFilter pending80;
            internal readonly List<MeshRenderer> props80=new List<MeshRenderer>(8);
            internal readonly List<Transform> parents80=new List<Transform>(8);
            internal readonly List<Vector3> offsets80=new List<Vector3>(8);
            internal readonly List<Quaternion> turns80=new List<Quaternion>(8);
            internal bool pool80,slide80;
            internal Vector3 last80;
            internal readonly int[] mask80=new int[4];
            internal readonly Piece80[] loose80=new Piece80[4];
            internal readonly List<SkinnedMeshRenderer> skins80=new List<SkinnedMeshRenderer>(16);
            internal readonly List<List<Material>> saved80=new List<List<Material>>(16);
            internal Body80(){
                for(int i=0;i<16;i++)saved80.Add(new List<Material>(12));
            }
            internal readonly List<Mesh> original80=new List<Mesh>(16);
            internal readonly List<Mesh> cut80=new List<Mesh>(16);
        }
        sealed class Piece80 {
            internal Rigidbody rb80;
            internal CapsuleCollider shape80;
            internal Vector3 launch80,spin80;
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
            // Read each shared costume once while the town is loading.
            warmIndex80=warmMask80=0;
            void Warm80(GameObject prefab,bool player=false){
                if(!prefab)return;
                foreach(var skin in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if(skin.enabled){
                        var model=Prepare80(skin,null,player);
                        if(player&&model!=null&&!warmModels80.Contains(model))warmModels80.Add(model);
                    }
            }
            Warm80(People20Traveler(0),true);
            foreach(var prefab in folk9Prefabs)Warm80(prefab);
            for(int i=0;i<Street13OfficerCount;i++)Warm80(Police28Prefab(i));
            for(int i=0;i<6;i++)bodies80[i]=new Body80();
            for(int i=0;i<24;i++){
                var go=new GameObject("Detached"){layer=Rag10Layer};go.transform.SetParent(root80.transform,false);go.SetActive(false);
                var rb=go.AddComponent<Rigidbody>();rb.mass=3;rb.interpolation=RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                rb.maxAngularVelocity=24;rb.maxDepenetrationVelocity=2;
                var shape=go.AddComponent<CapsuleCollider>();shape.sharedMaterial=rag10Skin;
                var part=parts80[i]=new Piece80{rb80=rb,shape80=shape};
                for(int k=0;k<3;k++)AddCutLayer80(part);
            }
        }
        static void AddCutLayer80(Piece80 p){
            var go=new GameObject("Clothing");go.SetActive(false);go.transform.SetParent(p.rb80.transform,false);
            p.layers80.Add(go.AddComponent<MeshFilter>());go.AddComponent<MeshRenderer>();
        }
        void Park80(Piece80 p){
            if(p.owner80==null)return;
            p.rb80.gameObject.SetActive(false);p.owner80=null;
            foreach(var layer in p.layers80){
                if(!layer.sharedMesh)continue;
                layer.gameObject.SetActive(false);Destroy(layer.sharedMesh);layer.sharedMesh=null;
            }
            p.used80=0;
        }
        void DisposeCuts80(){
            foreach(var p in parts80)Park80(p);
            warmModels80.Clear();warming80=null;models80.Clear();
        }
        void Restore80(Rag10Body r){
            if(r==m10Doll)playerHit80=0;
            if(!root80)return;
            foreach(var b in bodies80)if(b.rag80==r)Clear80(b);
        }
        void Clear80(Body80 b){
            if(b.rag80==null)return;
            for(int i=0;i<b.parents80.Count;i++){
                if(!b.props80[i]||!b.parents80[i])continue;
                var t=b.props80[i].transform;t.SetParent(b.parents80[i],true);
                t.SetLocalPositionAndRotation(b.offsets80[i],b.turns80[i]);
            }
            b.props80.Clear();b.parents80.Clear();b.offsets80.Clear();b.turns80.Clear();
            foreach(var p in b.loose80)if(p!=null&&p.owner80==b)Park80(p);
            for(int k=0;k<b.original80.Count;k++){
                var skin=b.skins80[k];
                if(skin&&b.cut80[k]&&skin.sharedMesh==b.cut80[k]){skin.sharedMesh=b.original80[k];skin.SetSharedMaterials(b.saved80[k]);}
                if(b.cut80[k])Destroy(b.cut80[k]);
            }
            var root=b.rag80.doll?.root;
            if(root)foreach(var m in marks80)if(m.life80>0&&m.node80&&m.node80.IsChildOf(root))Hide80(m);
            foreach(var saved in b.saved80)saved.Clear();
            b.skins80.Clear();b.cut80.Clear();b.original80.Clear();b.rag80=null;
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
            var dir=Way80(code);
            var carried=d.body[0].linearVelocity;
            // A remote down pose can arrive with no remaining walking velocity.
            if(level>=2&&!shotgun&&carried.sqrMagnitude<1)carried=dir*(4+1.4f*level);
            var at=(high?d.bone[2]:d.hips).position-dir*.065f;
            int count=gore80==0?level-1:0;
            int slot=bodyNext80++%bodies80.Length;
            var b=bodies80[slot];Clear80(b);
            b.rag80=r;b.age80=0;b.pool80=b.slide80=false;b.last80=at;b.next80=b.piece80=0;b.revealed80=false;b.count80=count;b.code80=code;
            b.pending80=null;b.glass80=false;
            Burst80(at,dir,count>0?60:20,carried);Fx76(count>0?"gore_heavy":"gore_light",at);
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
                var p=parts80[slot*4+i];Park80(p);b.loose80[i]=p;
                p.joint80=joint;p.owner80=b;p.age80=0;p.landed80=false;
                var lateral=Vector3.Cross(Vector3.up,dir)*(((i+side)&1)==0?1:-1);
                p.launch80=carried+dir*(1.2f+.7f*i)+lateral*(1.8f+.5f*i)+Vector3.up*(1.5f+.48f*i);
                p.spin80=lateral*(10+2*i)+dir*(4-i)+Vector3.up*(2-2*i);
            }
            d.root.GetComponentsInChildren(false,b.skins80);
            // TickCuts80 queues missing masks under its time budget, one layer at a time.
            for(int i=0;i<count;i++)if(b.loose80[i].joint80==3){
                d.bone[3].GetComponentsInChildren(false,b.props80);
                for(int j=b.props80.Count-1;j>=0;j--)
                    if(b.props80[j].transform==d.bone[3])b.props80.RemoveAt(j);
                break;
            }
        }

        readonly List<Material> materials80=new List<Material>(12);
        readonly List<Model80> warmModels80=new List<Model80>();
        int warmIndex80,warmMask80;
        Task warming80;
        // Prime leg and torso cuts after startup, one worker request per quiet frame.
        void WarmCuts80(){
            if(warmIndex80>=warmModels80.Count||gore80!=0||Valley.Time<10||updateStart-lastUpdate>.05||
                warming80!=null&&!warming80.IsCompleted)return;
            // Old stains can stay live for minutes after the cutting work ends.
            foreach(var b in bodies80)if(b.rag80!=null&&!b.revealed80)return;
            var m=warmModels80[warmIndex80];
            if(!m.ready80.IsCompletedSuccessfully)return;
            int i=warmMask80++;
            int key=WarmKey80(i,m.present80);
            if(key!=0)warming80=m.Set80(key);
            if(warmMask80==12){warmMask80=0;warmIndex80++;}
        }
        static int WarmKey80(int i,int present){
            int arms=Mask80(10)|Mask80(11);
            // A detached chest keeps the other arm. The body loses both arms.
            if(i>=8)return (Mask80(2)|(arms&~Mask80(10+i%4)))&present;
            int removed=Mask80(4+i%4);
            if(i>=4)removed|=arms|Mask80(2)|Mask80(3);
            return -(removed&present);
        }
        static bool Ready80(Body80 b,Model80 model){
            if(!model.ready80.IsCompletedSuccessfully)return false;
            int all=0;
            for(int i=0;i<b.count80;i++){
                int mask=b.mask80[i]&model.present80;
                if(mask==0)continue;
                all|=mask;
                if(!model.Set80(mask).IsCompletedSuccessfully)return false;
            }
            return all==0||model.Set80(-all).IsCompletedSuccessfully;
        }
        void Slice80(Mesh mesh,Model80 m,int mask,bool keep,Renderer draw,List<Material> mats){
            int n=m.tris80.Length;
            var indices=m.sets80[keep?mask:-mask].Result;
            mesh.subMeshCount=n+2;
            for(int i=0;i<indices.Length;i++)mesh.SetTriangles(indices[i],i,false);
            if(!draw)return;
            Dress80(draw,mats,n);
        }
        void Dress80(Renderer draw,List<Material> mats,int n){
            materials80.Clear();
            for(int i=0;i<n;i++)materials80.Add(mats[Mathf.Min(i,mats.Count-1)]);
            materials80.Add(wet80);materials80.Add(bone80);draw.SetSharedMaterials(materials80);
        }
        // Stage one bake at a time. Swap every layer in the same rendered frame.
        bool GoreLayer80(Body80 b,SkinnedMeshRenderer skin,Model80 model){
            int k=b.next80;
            if(b.piece80==0)skin.GetSharedMaterials(b.saved80[k]);
            var mats=b.saved80[k];if(mats.Count==0)return true;
            // Keep the index upload out of the CPU skinning frame.
            if(b.pending80){
                var layer=b.pending80;b.pending80=null;
                int mask=b.mask80[b.piece80-1]&model.present80;
                Slice80(layer.sharedMesh,model,mask,true,layer.GetComponent<MeshRenderer>(),mats);
#if !AMHERST_TESTS
                layer.sharedMesh.UploadMeshData(true);
#endif
                return false;
            }
            while(b.piece80<b.count80){
                int i=b.piece80++;
                var p=b.loose80[i];
                int mask=b.mask80[i]&model.present80;
                if(mask==0)continue;
                if(p.used80==p.layers80.Count)AddCutLayer80(p);
                var filter=p.layers80[p.used80++];
                #if AMHERST_TESTS
                p.sources80[filter]=model;
#endif
                filter.gameObject.SetActive(true);
                var anchor=b.rag80.doll.bone[p.joint80];
                var inverse=Quaternion.Inverse(anchor.rotation);
                filter.transform.localPosition=inverse*(skin.transform.position-anchor.position);
                filter.transform.localRotation=inverse*skin.transform.rotation;
                filter.transform.localScale=skin.transform.lossyScale;
                // The layer transform already carries the imported rig scale.
                filter.sharedMesh=new Mesh();skin.BakeMesh(filter.sharedMesh,true);
                b.pending80=filter;
                return false;
            }
            int all=0;
            for(int i=0;i<b.count80;i++)all|=b.mask80[i]&model.present80;
            if(all!=0){
                if(!b.cut80[k]){
                    b.cut80[k]=Instantiate(skin.sharedMesh);
                    return false;
                }
                Slice80(b.cut80[k],model,all,false,null,mats);
            }
            return true;
        }
        void Reveal80(Body80 b){
            b.revealed80=true;
            for(int k=0;k<b.cut80.Count;k++){
                var skin=b.skins80[k];var mesh=b.cut80[k];
                if(!skin||!mesh)continue;
                Dress80(skin,b.saved80[k],mesh.subMeshCount-2);skin.sharedMesh=mesh;
            }
            for(int i=0;i<b.count80;i++){
                var p=b.loose80[i];if(p.used80==0)continue;
                var rb=p.rb80;var anchor=b.rag80.doll.bone[p.joint80];
                rb.transform.SetPositionAndRotation(anchor.position,anchor.rotation);
                var doll=b.rag80.doll;int joint=p.joint80;
                var tip=joint==4||joint==5?doll.bone[joint+4]:joint==10||joint==11?doll.end[joint+2]:doll.end[joint];
                Vector3 span=Quaternion.Inverse(anchor.rotation)*(tip?tip.position-anchor.position:Vector3.up*.15f);
                var shape=p.shape80;
                shape.center=span*.5f;
                shape.direction=Mathf.Abs(span.x)>Mathf.Abs(span.y)?0:1;
                if(Mathf.Abs(span.z)>Mathf.Abs(span[shape.direction]))shape.direction=2;
                shape.radius=joint==2?.177f:joint==3?.112f:joint>=10?.063f:.088f;
                shape.height=span.magnitude+shape.radius*.85f;
                if(joint==3)foreach(var prop in b.props80){
                    if(!prop)break;
                    var t=prop.transform;
                    b.parents80.Add(t.parent);b.offsets80.Add(t.localPosition);b.turns80.Add(t.localRotation);
                    t.SetParent(rb.transform,true);
                }
                rb.gameObject.SetActive(true);
                rb.linearVelocity=p.launch80;rb.angularVelocity=p.spin80;
                rb.linearDamping=.28f;rb.angularDamping=.55f;
            }
        }
        void TickCuts80(float dt){
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            foreach(var b in bodies80){
                var r=b.rag80;if(r==null)continue;
                if(!r.used||r.rising||r.doll==null){Clear80(b);continue;}
                b.age80+=dt;live80=true;
                bool staged=b.next80<b.skins80.Count;
                while(b.next80<b.skins80.Count&&System.Diagnostics.Stopwatch.GetTimestamp()-start<System.Diagnostics.Stopwatch.Frequency/6000){
                    var skin=b.skins80[b.next80];
                    var model=skin&&skin.enabled?Prepare80(skin,r.doll):null;
                    if(model!=null&&!model.ready80.IsFaulted&&!Ready80(b,model))break;
                    if(System.Diagnostics.Stopwatch.GetTimestamp()-start>=System.Diagnostics.Stopwatch.Frequency/6000)break;
                    if(b.next80==b.original80.Count){
                        if(b.next80==b.saved80.Count)b.saved80.Add(new List<Material>(12));
                        b.original80.Add(skin?skin.sharedMesh:null);b.cut80.Add(null);
                    }
                    if(model!=null&&model.ready80.IsCompletedSuccessfully&&!GoreLayer80(b,skin,model))break;
                    b.next80++;b.piece80=0;
                }
                if(!staged&&!b.revealed80)Reveal80(b);
                if(r==m10Doll&&b.count80>0){
                    // Keep the trailing eye clear when a fast body overtakes it.
                    var delta=m10CamEye-r.doll.hips.position;
                    if(delta.sqrMagnitude<2.25f)m10CamEye=r.doll.hips.position+Vector3.up*1.65f-lens.transform.forward;
                }
                if(b.pool80)continue;
                var pos=r.doll.hips.position;
                if((pos-b.last80).sqrMagnitude>.35f){
                    var slide=pos-b.last80;slide.y=0;b.last80=pos;
                    if(pos.y-Rag10Ground(pos)<.4f)Road80(pos,.18f,false,false,slide);
                    else Road80(pos,.055f);
                    if(!b.slide80&&pos.y-Rag10Ground(pos)<.4f){Fx76("gore_slide",pos);b.slide80=true;}
                }
                if(b.age80>1.2f&&(r.frozen||r.doll.body[0].linearVelocity.sqrMagnitude<1)&&(r.folk!=null?Guns27Dead(r.folk):b.code80>=32)&&pos.y-Rag10Ground(pos)<.42f){
                    b.pool80=true;Road80(pos,1.25f,true);Fx76("gore_drop",pos);
                }
            }
            foreach(var p in parts80){
                if(p.owner80==null||!p.owner80.revealed80||p.used80==0)continue;
                var rb=p.rb80;var pos=rb.position;p.age80+=dt;live80=true;
                if(p.age80>60||p.age80>4&&!Valley.Visible(pos,1)){Park80(p);continue;}
                if(p.age80<2.5f&&(int)(p.age80*6)!=(int)((p.age80-dt)*6)){
                    Burst80(pos,Vector3.down,2,rb.linearVelocity);Road80(pos,.055f);
                }
                if(p.landed80&&p.age80>1){
                    // A long capsule balanced on its end still has to tip over.
                    Vector3 axis=rb.rotation*(p.shape80.direction==0?Vector3.right:p.shape80.direction==1?Vector3.up:Vector3.forward);
                    if(p.shape80.height>p.shape80.radius*3&&Mathf.Abs(axis.y)>.78f&&rb.angularVelocity.sqrMagnitude<2)
                        rb.AddTorque(Vector3.Cross(axis,Vector3.down+Vector3.right*.24f).normalized*4*Mathf.Sign(axis.y),ForceMode.VelocityChange);
                    else if(rb.IsSleeping())continue;
                }
                if(!p.landed80&&chassis&&(pos-chassis.position).sqrMagnitude<6&&rb.linearVelocity.y<0&&
                    Physics.Raycast(pos,Vector3.down,out var hood80,.26f,~0,QueryTriggerInteraction.Ignore)&&hood80.rigidbody==chassis){
                    Fx76("gore_hood",pos);p.landed80=true;rb.linearDamping=2.8f;rb.angularDamping=2.4f;continue;
                }
                float y=Rag10Ground(pos);
                float low=Rag10Lowest(rb,p.shape80);
                if(low<y-.04f){rb.position+=Vector3.up*(y-low);var v=rb.linearVelocity;v.y=Mathf.Max(0,v.y);rb.linearVelocity=v;}
                if(!p.landed80&&low<y+.06f){
                    p.landed80=true;rb.linearDamping=2.8f;rb.angularDamping=2.4f;
                    Fx76(GroundKind(Move10Map(pos))==Valley.Ground.Grass?"gore_grass":"gore_road",pos);
                }
            }
        }
    }
}
