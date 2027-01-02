using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // All trees and shrubs: ready-made ones from Poly Haven (CC0) as ordinary Unity prefabs in Assets/Resources/Trees18, made by
    // Trees18Import. Near trees are GameObjects: Unity's LOD Group picks the level and fades between levels, Unity culls
    // and casts the shadows. Farther away, a pooled pair of renderers holds the prefab's last level.
    public sealed partial class Neighborhood
    {
        const int IdlePerKind18=16; // 9 resource prefabs + 4 woodland variants, at most 208 idle
        sealed class Kind18{
            internal GameObject prefab;
            internal Mesh wood,leaves;internal Material trunk,leaf;   // the last level, for the far trees
            internal Material[] woodCoat,leafCoat;
            internal readonly Dictionary<Vector3,LastTree18> farther=new();
            internal float height,width;
            internal Vector2 crownSpan; // LOD0 local X and Z dimensions for individually sized plants
            internal float size,last;   // the LOD Group's size, and the share of the screen height where its last level is alone
            internal readonly List<Matrix4x4> far=new List<Matrix4x4>(1024);
            internal UnityEngine.Pool.ObjectPool<GameObject> pool;
            internal LODGroup group;
            internal MeshRenderer[] parts;

            // Trees18Import puts every renderer directly under the LODGroup.
            // Read the variant's current shared slots into one reusable list.
            internal LODGroup Restore(GameObject go,List<Material> slots){
                go.layer=prefab.layer;
                var t=go.transform;
                foreach(var source in parts){
                    var from=source.transform;
                    var child=t.GetChild(from.GetSiblingIndex());
                    child.SetLocalPositionAndRotation(from.localPosition,from.localRotation);
                    child.localScale=from.localScale;
                    child.gameObject.layer=source.gameObject.layer;
                    child.gameObject.SetActive(source.gameObject.activeSelf);
                    child.GetComponent<MeshFilter>().sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;
                    var view=child.GetComponent<MeshRenderer>();
                    source.GetSharedMaterials(slots);
                    view.SetSharedMaterials(slots);
                    if(view.HasPropertyBlock()){
                        view.SetPropertyBlock(null);
                        for(int j=0;j<slots.Count;j++)view.SetPropertyBlock(null,j);
                    }
                    view.shadowCastingMode=source.shadowCastingMode;
                    view.receiveShadows=source.receiveShadows;
                    view.renderingLayerMask=source.renderingLayerMask;
                    view.forceRenderingOff=source.forceRenderingOff;
                    view.enabled=source.enabled;
                }
                var lod=go.GetComponent<LODGroup>();
                lod.localReferencePoint=group.localReferencePoint;lod.size=size;
                lod.fadeMode=group.fadeMode;lod.animateCrossFading=group.animateCrossFading;
                lod.enabled=group.enabled;
                return lod;
            }
        }
        struct Stand18{public GameObject go;public Kind18 kind;public float keep,since;}
        struct LastTree18{
            internal FarPiece18 wood,leaf;
            internal Matrix4x4 pose;
            internal int seen;
        }
        Kind18[] kinds18;
        FarStore18 lastTrees18;
        int lastTreeDraw18;
        readonly List<Vector3> retiredTrees18=new();
        readonly List<(float distance,Kind18 kind,Matrix4x4 pose)> requestedTrees18=new();
        Vector2[] oldBush18;       // height and width of the generated thickets the shrubs stand in for
        readonly Dictionary<Vector2,Stand18> stand18=new Dictionary<Vector2,Stand18>(1024);
        readonly List<Vector2> gone18=new List<Vector2>();
        int made18,planted18,told18;float sweep18;
        readonly List<Material> slots18=new(4);
        Transform root18;

        void StandUp18(Vector2 at,Kind18 kind,in Matrix4x4 pose,float keep){
            // On a miss the clone is under an inactive parent. On a hit it is disabled
            // under Trees. Never enable either until the new pose and entry are complete.
            GameObject go;
            bool reuse;
            do{
                reuse=kind.pool.CountInactive!=0;
                go=kind.pool.Get();
            }while(reuse&&!Poolable18(go));
            if(go.activeSelf)go.SetActive(false);
            LODGroup lod=null;
            if(reuse)lod=kind.Restore(go,slots18);
            else go.transform.SetParent(root18,false);
            go.transform.SetPositionAndRotation(pose.GetColumn(3),pose.rotation);
            go.transform.localScale=pose.lossyScale;
            stand18.Add(at,new Stand18{go=go,kind=kind,keep=keep,since=Time.time});
            go.SetActive(true);
            if(lod&&lod.enabled&&go.activeInHierarchy)lod.ForceLOD(-1);
#if AMHERST_TESTS
            if(reuse)stats18.reused++;else stats18.created++;
#endif
        }

        // Solid8 and Shelter28 instantiate their own loose copies from the template.
        bool Poolable18(GameObject go){
            if(!go||go.transform.parent!=root18||go.GetComponentInChildren<Rigidbody>(true))return false;
            if(!go.GetComponentInChildren<Collider>(true))return true;
            // Standing prefabs have no colliders. Discard a modified static clone.
            go.SetActive(false);Destroy(go);return false;
        }

        void RemoveStand18(Vector2 at){
            if(!stand18.Remove(at,out var s)||!s.go)return;
            var t=s.go.transform;
            // BendTrees73 restores last frame's rotations *after* this frame's rentals.
            for(int i=0;i<restore73;i++)if(bent73[i].tree==t)bent73[i]=default;
            if(!Poolable18(s.go))return;
#if AMHERST_TESTS
            if(s.kind.pool.CountInactive==IdlePerKind18)stats18.overflow++;
#endif
            s.kind.pool.Release(s.go);
#if AMHERST_TESTS
            stats18.returned++;
            stats18.peak=Mathf.Max(stats18.peak,Inactive18());
#endif
        }

        void ClearStands18(){
            for(int i=0;i<restore73;i++)bent73[i]=default;
            restore73=0;
            stand18.Clear();gone18.Clear();slots18.Clear();sweep18=0;
            lens18=-1;
#if AMHERST_TESTS
            stats18=default;
#endif
        }

        // How far trees stand as objects, by the tree option (Low to Ultra). 1 is what was measured, the others are guesses.
        static readonly float[] Pace17Reach={.7f,1,1.25f,1.5f};
        float pace17Reach=1;
        internal void Pace17Trees(int level)=>pace17Reach=Pace17Reach[Mathf.Clamp(level,0,3)];
        // 0 without the new trees.
        internal float Pace17TreeReach()=>kinds18==null?0:pace17Reach;

        const int Woods156First=9,Woods156Kinds=4;
        readonly Dictionary<(int family,Material source),Material> woods156Materials=new(12);
        int Woods156Kind(in Tree tree){
            int kind=Which18(tree.model13);
            // Only the forest records have local roll. Keep material selection independent of wind.
            if(kinds18.Length<=Woods156First||tree.treeWell||Mathf.Abs(tree.pose.m10)<.00001f||Mathf.Abs(tree.pose.m12)>=.00001f)return kind;
            return Woods156First+(tree.model13==5?3:kind);
        }

        // A material may be shared by several levels, but each family needs its own band.
        Material Woods156Paint(int family,Material original){
            if(woods156Materials.TryGetValue((family,original),out var tinted))return tinted;
            tinted=new Material(original);
            var band=original.GetVector("_Flora13Band");
            band.w=family==3?3:family==0?2:4;
            tinted.SetVector("_Flora13Band",band);
            woods156Materials.Add((family,original),tinted);
            return tinted;
        }

        void LoadTrees18(){
            string[] names={"StreetTreeGreen","WhitePineTree","HemlockTree",
                "HedgePlant","EvergreenPlant","RhododendronPlant","BurningBushPlant","HydrangeaPlant","BareShrubPlant"};   // Hedge13..Bare13
            // Servers need the existing tree dimensions for collision, but no extra shrub prefabs.
            bool server=Valley.Headless||Homecoming.Plants145Server;
            if(server)names[5]=names[6]=names[7]=names[4];
            // The inactive template parent also stages new clones. One root owns both.
            Transform staging=null;
            if(!Valley.Headless){
                root18=new GameObject("Trees").transform;
                staging=new GameObject("Woodland templates").transform;
                staging.gameObject.SetActive(false);
                staging.SetParent(root18,false);
            }
            kinds18=new Kind18[names.Length+(server?0:Woods156Kinds)];
            for(int i=0;i<kinds18.Length;i++){
                int family=i-Woods156First;
                int index=family<0?i:family%Shrubs18;
                var k=kinds18[i]=new Kind18{prefab=family<0?Resources.Load<GameObject>("Trees18/"+names[index]):
                    Instantiate(kinds18[index].prefab,staging,false)};
                if(!k.prefab)throw new System.IO.InvalidDataException("no tree "+names[index]);
                string last=index<Shrubs18?"3":"2";
                if(staging)k.pool=new UnityEngine.Pool.ObjectPool<GameObject>(
                    ()=>Instantiate(k.prefab,staging,false),actionOnRelease:go=>go.SetActive(false),
                    actionOnDestroy:go=>Destroy(go),defaultCapacity:IdlePerKind18,maxSize:IdlePerKind18);
                k.parts=k.prefab.GetComponentsInChildren<MeshRenderer>(true);
                foreach(var r in k.parts){
                    if(family>=0){
                        r.GetSharedMaterials(slots18);
                        for(int j=0;j<slots18.Count;j++)slots18[j]=Woods156Paint(family,slots18[j]);
                        r.SetSharedMaterials(slots18);
                    }
                    var mesh=r.GetComponent<MeshFilter>().sharedMesh;
                    if(r.name=="Crown_LOD0"){
                        var bounds=mesh.bounds;
                        k.height=bounds.max.y;k.width=Mathf.Max(bounds.size.x,bounds.size.z);
                        k.crownSpan=new Vector2(bounds.size.x,bounds.size.z);
                    }
                    if(r.name=="Wood_LOD"+last){k.wood=mesh;k.trunk=r.sharedMaterial;}
                    if(r.name=="Crown_LOD"+last){k.leaves=mesh;k.leaf=r.sharedMaterial;}
                }
                k.woodCoat=new[]{k.trunk};k.leafCoat=new[]{k.leaf};
                k.group=k.prefab.GetComponent<LODGroup>();var lods=k.group.GetLODs();k.size=k.group.size;k.last=lods[lods.Length-2].screenRelativeTransitionHeight;
                if(!k.wood||!k.leaves||k.height<.3f)throw new System.IO.InvalidDataException("tree without far level "+names[index]);
            }
            oldBush18=new Vector2[9];
            for(int i=0;i<9;i++){
                var size=models[i<3?brushStart+i:frondStart+i-3].bounds;
                oldBush18[i]=new Vector2(size.max.y,Mathf.Max(size.size.x,size.size.z));
            }
        }
        // Which tree stands there, by the kind of the record (Pick13): the leafy one, the pine or the hemlock.
        static int Which18(int model13)=>model13<7?0:model13==7?1:2;
        // The record's place and height; the breadth is the model's own.
        Matrix4x4 Pose18(int which,int species,bool planted,in Matrix4x4 m,out float tall){
            tall=Canopy.Heights[species]*Mathf.Sqrt(m.m01*m.m01+m.m11*m.m11+m.m21*m.m21);
            float s=tall/kinds18[which].height;
            float wide,lean=0;
            if(!planted&&Mathf.Abs(m.m10)>.00001f&&Mathf.Abs(m.m12)<.00001f){
                // Recover local roll after changing yaw. Clamp the original size before varying it.
                lean=Mathf.Atan2(m.m10,Mathf.Sqrt(m.m00*m.m00+m.m20*m.m20))*Mathf.Rad2Deg;
                float height=Woods156Height(m.m03,m.m23);
                float basis=Mathf.Clamp(s/height,.2f,1.7f);
                wide=basis*Woods156Width(m.m03,m.m23);
                s=basis*height;
            }else{
                s=planted?Mathf.Clamp(s,.6f,1.35f):Mathf.Clamp(s,.2f,1.7f);
                wide=s*(.92f+.2f*Valley.Hash01(m.m03,m.m23,1803));
            }
            tall=s*kinds18[which].height;
            return Matrix4x4.TRS(new Vector3(m.m03,m.m13,m.m23),Quaternion.Euler(0,Valley.Hash01(m.m03,m.m23,1802)*360,lean),new Vector3(wide,s,wide));
        }
        // From how far on Unity's LOD Group shows the last level alone. The object must not appear or go nearer than that:
        // it would jump between two models.
        // A new LODGroup can fade in at its last level. Keep the matching silhouette during that handoff.
        const float Settle18=.7f;
        int lens18=-1;float lensFactor18;
        static float Widest18(in Matrix4x4 pose){var s=pose.lossyScale;return Mathf.Max(s.x,s.y,s.z);}
        float LastLevel18(Kind18 kind,float widest){
            if(lens18!=Time.frameCount){
                // Both promotion paths pass here before spending their separate budgets.
                made18=planted18=0;
                lens18=Time.frameCount;var cam=Camera.main;
                lensFactor18=QualitySettings.lodBias/(2*Mathf.Tan((cam?cam.fieldOfView:50)*.5f*Mathf.Deg2Rad));
            }
            return kind.size*widest*lensFactor18/kind.last*1.05f+3;
        }
        // The visual ring loads before Solid312Props removes broken saplings. Consult
        // the same map-space key and dimensions, never a second set of tombstones.
        static bool BrokenSapling18(in Tree tree,HashSet<long> broken){
            if(broken==null||broken.Count==0||tree.brushRange>0||tree.species>=18)return false;
            var m=tree.pose;
            if(!broken.Contains(Solid8Shape.KeyAt(new Vector2(m.m03,-m.m23),(int)Solid8Source.Tree)))return false;
            float r=Canopy.Radius[tree.species]*new Vector2(m.m00,m.m20).magnitude*1.08f;
            float height=Canopy.Heights[tree.species]*m.m11;
            return height>=.8f&&r>=.015f&&(height<4.6f||r<.065f);
        }

        // From GatherGrove: m is the record's pose, smaller where the far forest takes over.
        // kept, n: where the finished pose of this tree is remembered (Burst21Trees.cs); none in the old loop.
        void Tree18(in Tree tree,in Matrix4x4 m,float range,Grove21 kept=null,int n=0){
            var at=new Vector2(m.m03,m.m23);
            if(BrokenSapling18(tree,host?.solid8?.broken)){
                RemoveStand18(at);
                return;
            }
            bool stands=stand18.TryGetValue(at,out var there);
            if(stands&&Time.time>there.since+Settle18)return;
            int which;Matrix4x4 pose;float widest;
            if(kept!=null&&kept.Has(n)){which=kept.which[n];pose=kept.pose[n];widest=kept.widest[n];}
            else{
                which=Woods156Kind(tree);pose=Pose18(which,tree.species,tree.treeWell,tree.pose,out _);widest=Widest18(pose);
                kept?.Keep(n,which,pose,widest);
            }
            var kind=kinds18[which];
            float near=Mathf.Max(60,LastLevel18(kind,widest))*Mathf.Max(1,pace17Reach);
            if(!stands&&range<near*near&&made18++<(Time.timeSinceLevelLoad<20?60:3))
                StandUp18(at,kind,pose,near+30);
            float taper=m.m11/Mathf.Max(.001f,tree.pose.m11);
            if(taper<.999f)pose*=Matrix4x4.Scale(Vector3.one*taper);
            kind.far.Add(pose);
        }
        const int Shrubs18=3;      // the first shrub in kinds18
        // A shrub the size of the generated thicket 'bush' (0..2 brush, 3..8 frond) at that place; m is the thicket's pose.
        Matrix4x4 ShrubPose18(int model13,int bush,in Matrix4x4 m,out float tall,bool wild=false){
            float breadth=Mathf.Sqrt(m.m00*m.m00+m.m20*m.m20),high=Mathf.Sqrt(m.m01*m.m01+m.m11*m.m11+m.m21*m.m21);
            var kind=kinds18[model13-Hedge13+Shrubs18];
            Vector3 scale;
            if(model13==Hedge13)scale=new Vector3(1,.8f,.85f);     // one clipped section for each of the old plants, 1.36 m apart
            else{
                float up=oldBush18[bush].x*high/kind.height;
                float across=Mathf.Clamp(oldBush18[bush].y*breadth/kind.width,up*.6f,up*1.2f);
                up=Mathf.Clamp(up,across*.85f,across*1.35f);
                scale=new Vector3(across,up,across);
            }
            var turn=m.rotation;
            if(wild){
                // Cache the same asymmetry for the standing prefab and its distant mesh.
                float width=.75f+.6f*Valley.Hash01(m.m03,m.m23,1471);
                scale.x*=width;
                scale.z*=1.05f+.45f*(width-1.05f);
                scale.y*=.75f+.6f*Valley.Hash01(m.m03,m.m23,1472);
                turn*=Quaternion.Euler(3+13*Valley.Hash01(m.m03,m.m23,1473),360*Valley.Hash01(m.m03,m.m23,1474),0);
            }
            tall=scale.y*kind.height;
            var at=(Vector3)m.GetColumn(3);
            // Garden shrubs are leafy to the ground: their bare feet stand in the mulch.
            if(model13==Rhodo13||model13==Hydrangea13||model13==Burning13)at.y-=.14f*tall;
            return Matrix4x4.TRS(at,turn,scale);
        }
        void Shrub18(int model13,int bush,in Matrix4x4 m,float grown,float d,Grove21 kept=null,int n=0,bool fitted=false,bool wild=false){
            var at=new Vector2(m.m03,m.m23);
            bool stands=stand18.TryGetValue(at,out var there);
            if(stands&&Time.time>there.since+Settle18)return;
            var kind=kinds18[model13-Hedge13+Shrubs18];
            Matrix4x4 pose;float widest;
            if(kept!=null&&kept.Has(n)){pose=kept.pose[n];widest=kept.widest[n];}
            else{
                pose=fitted?m:ShrubPose18(model13,bush,m,out _,wild);
                widest=Widest18(pose);kept?.Keep(n,0,pose,widest);
            }
            float near=LastLevel18(kind,widest);
            if(!stands&&d<near*near&&planted18++<(Time.timeSinceLevelLoad<20?60:4))
                StandUp18(at,kind,pose,near+8);
            if(grown<.999f)pose*=Matrix4x4.Scale(new Vector3(1,grown,1));
            kind.far.Add(pose);
        }
        void Trees18Sweep(Vector3 eye){
            if(gone18.Count==0){
                if(stand18.Count==0||Time.unscaledTime<sweep18)return;
                sweep18=Time.unscaledTime+2;
                foreach(var s in stand18)if(Far(s.Key,s.Value))gone18.Add(s.Key);
            }
            // A flight across town leaves a thousand trees behind. Freeing them all took 10 ms in one frame.
            for(int n=0;n<16&&gone18.Count>0;n++){
                var at=gone18[^1];gone18.RemoveAt(gone18.Count-1);
                // The camera can be back, or the tree knocked over, before its turn.
                if(!stand18.TryGetValue(at,out var s)||!Far(at,s))continue;
                RemoveStand18(at);
            }
            bool Far(Vector2 at,in Stand18 s){float x=at.x-eye.x,z=at.y-eye.z;return x*x+z*z>s.keep*s.keep;}
        }
        static LastTree18 TakeLastTree18(FarStore18 store,Kind18 kind,in Matrix4x4 pose){
            return new LastTree18{
                wood=store.Take(new FarLot18{mesh=kind.wood,coat=kind.woodCoat},pose,ShadowCastingMode.Off,true,true),
                leaf=store.Take(new FarLot18{mesh=kind.leaves,coat=kind.leafCoat},pose,ShadowCastingMode.Off,true,true),
                pose=pose
            };
        }
        static void ShowLastTree18(in LastTree18 tree,bool shown){
            if(tree.wood.view.enabled==shown)return;
            tree.wood.view.enabled=shown;tree.leaf.view.enabled=shown;
        }
        static void MoveLastTree18(in LastTree18 tree,in Matrix4x4 pose){
            var at=(Vector3)pose.GetColumn(3);
            var rotation=pose.rotation;
            var scale=pose.lossyScale;
            Move(tree.wood.view.transform);Move(tree.leaf.view.transform);
            void Move(Transform model){
                model.SetPositionAndRotation(at,rotation);model.localScale=scale;
            }
        }
        void Trees18Draw(){
            if(kinds18==null||!root18)return;
            if(low73!=0||restore73!=0)BendTrees73();
            lastTrees18??=new FarStore18(root18,"Distant trees and shrubs",108);
            lastTrees18.Begin(false);
            if(Time.timeSinceLevelLoad<20)lastTrees18.effort=384;
            int frame=++lastTreeDraw18;
            var cam=Camera.main;var eye=cam?cam.transform.position:Vector3.zero;
            requestedTrees18.Clear();
            foreach(var kind in kinds18){
                foreach(var pose in kind.far){
                    var at=(Vector3)pose.GetColumn(3);
                    if(!kind.farther.TryGetValue(at,out var tree)){
                        requestedTrees18.Add(((at-eye).sqrMagnitude,kind,pose));
                        continue;
                    }
                    if(tree.pose!=pose){MoveLastTree18(tree,pose);tree.pose=pose;}
                    ShowLastTree18(tree,true);
                    tree.seen=frame;kind.farther[at]=tree;
                }
                retiredTrees18.Clear();
                foreach(var pair in kind.farther){
                    var tree=pair.Value;
                    if(tree.seen==frame)continue;
                    ShowLastTree18(tree,false);
                    if(frame-tree.seen>12&&lastTrees18.effort>72){
                        lastTrees18.Give(tree.wood);lastTrees18.Give(tree.leaf);
                        retiredTrees18.Add(pair.Key);
                    }
                }
                foreach(var at in retiredTrees18)kind.farther.Remove(at);
            }
            requestedTrees18.Sort(static (a,b)=>a.distance.CompareTo(b.distance));
            foreach(var request in requestedTrees18){
                if(lastTrees18.effort<=0)break;
                var at=(Vector3)request.pose.GetColumn(3);
                if(request.kind.farther.ContainsKey(at))continue;
                var tree=TakeLastTree18(lastTrees18,request.kind,request.pose);
                tree.seen=frame;request.kind.farther.Add(at,tree);
            }
            if(Valley.Testing&&++told18==300){
                told18=0;int n=0;
                foreach(var kind in kinds18)foreach(var tree in kind.farther.Values)if(tree.seen==frame)n++;
                Debug.Log($"AMHERST trees18 standing {stand18.Count} far in view {n}");
#if AMHERST_TESTS
                if(report18)ReportPool18();
#endif
            }
        }
        // A tree that was knocked over: takes the standing one away and says what has to fall.
        GameObject Tree18Fell(in Tree tree,out Matrix4x4 pose){
            pose=tree.pose;
            if(kinds18==null||tree.model13==0)return null;
            var at=new Vector2(pose.m03,pose.m23);
#if AMHERST_TESTS
            stats18.fellCalls++;
#endif
            RemoveStand18(at);
            if(tree.model13>Trees13)return null;
            int which=Woods156Kind(tree);
            pose=Pose18(which,tree.species,tree.treeWell,tree.pose,out _);
            return kinds18[which].prefab;
        }

#if AMHERST_TESTS
        bool report18;
        struct PoolStats18{
            public int created,reused,returned,overflow,peak,fellCalls;
        }
        PoolStats18 stats18;
        int Inactive18(){
            int n=0;
            foreach(var k in kinds18)n+=k?.pool?.CountInactive??0;
            return n;
        }
        void ReportPool18(){
            Debug.Log($"AMHERST pool18 active={stand18.Count} created={stats18.created} reused={stats18.reused} returned={stats18.returned} overflow={stats18.overflow} inactive={Inactive18()} peakInactive={stats18.peak} fellCalls={stats18.fellCalls}");
        }

        // -amherstTest -detail -burst21Probe -trees18Check. Before any cells attach,
        // exercise the real gather, sweep, removal and helicopter paths with private records.
        void CheckPool18(){
            static void Check(bool ok,string what){
                if(!ok)throw new System.InvalidOperationException("PROBE FAIL pool18 "+what);
            }
            void Settle(Vector2 at){
                var s=stand18[at];s.since=Time.time-Settle18-.1f;stand18[at]=s;
            }
            var kind=kinds18[0];
            var a=new Vector2(11,27);var b=new Vector2(82,36);
            var first=new Tree(new Tree(6,Matrix4x4.Translate(new Vector3(a.x,2,a.y))),1);
            var next=new Tree(new Tree(6,Matrix4x4.TRS(new Vector3(b.x,4,b.y),Quaternion.identity,Vector3.one*.8f)),1);
            try{
                Tree18(first,first.pose,float.MaxValue);
                Check(stand18.Count==0&&kind.far.Count==1,"far only");
                Tree18(first,first.pose,0);
                var go=stand18[a].go;
                Check(kind.far.Count==2&&go.activeInHierarchy,"overlap");
                Settle(a);
                Tree18(first,first.pose,0);
                Check(kind.far.Count==2&&stand18.Count==1,"settled");

                var r=go.GetComponentInChildren<MeshRenderer>();
                var material=r.sharedMaterial;
                var shadow=r.shadowCastingMode;
                var block=new MaterialPropertyBlock();
                block.SetFloat("_Tree",-1);
                r.SetPropertyBlock(block);r.SetPropertyBlock(block,0);
                r.enabled=false;r.forceRenderingOff=true;r.renderingLayerMask=0;
                r.shadowCastingMode=ShadowCastingMode.Off;
                r.sharedMaterial=null;r.transform.localScale=Vector3.zero;
                r.gameObject.SetActive(false);go.layer=12;
                var group=go.GetComponent<LODGroup>();
                group.enabled=false;
                bent73[restore73++]=(go.transform,Quaternion.Euler(40,0,0));
                gone18.Add(a);
                var whole=Tree18Fell(first,out var fell);
                Check(whole==kind.prefab&&whole!=go&&fell==kind.far[1]&&!go.activeSelf&&!stand18.ContainsKey(a),"fell");
                Tree18Fell(first,out _);
                Check(stats18.returned==1&&kind.pool.CountInactive==1,"single return");
                Tree18(next,next.pose,0);
                BendTrees73();
                Trees18Sweep(Vector3.zero);
                var pose=Pose18(0,next.species,false,next.pose,out _);
                Check(stand18[b].go==go&&go.activeInHierarchy&&go.transform.position==(Vector3)pose.GetColumn(3)&&
                    go.transform.rotation==pose.rotation&&go.transform.localScale==pose.lossyScale,"reuse after wash and stale sweep");
                Check(go.layer==kind.prefab.layer&&r.gameObject.activeInHierarchy&&group.enabled&&r.enabled&&!r.forceRenderingOff&&r.renderingLayerMask==(1u<<6)&&r.shadowCastingMode==shadow&&
                    r.sharedMaterial==material&&!r.HasPropertyBlock()&&r.transform.localScale==Vector3.one,"renderer reset");
                Check(kind.far.Count==3&&kind.far[2]==pose,"renewed overlap");
                Trees18Sweep(new Vector3(10000,0,0));
                Check(stand18.Count==0&&!go.activeSelf,"out of range");
                var seed=Matrix4x4.TRS(new Vector3(a.x,2,a.y),Quaternion.identity,new Vector3(.12f,.4f,.12f));
                var sapling=new Tree(6,seed);
                var broken=new HashSet<long>{Solid8Shape.KeyAt(new Vector2(a.x,-a.y),(int)Solid8Source.Tree)};
                Check(BrokenSapling18(sapling,broken)&&!BrokenSapling18(next,broken)&&!BrokenSapling18(first,broken),"reload broken key");
                broken.Clear();
                Check(!BrokenSapling18(sapling,broken),"authoritative reset");

                Shrub18(Hedge13,0,first.pose,1,0);
                var shrub=stand18[a].go;
                RemoveStand18(a);
                Shrub18(Hedge13,0,next.pose,1,0,fitted:true);
                Check(shrub!=go&&stand18[b].go==shrub&&shrub.transform.localScale==next.pose.lossyScale,"fitted shrub");
                var hedge=kinds18[Shrubs18];
                Check(hedge.far.Count==2,"shrub overlap");
                Settle(b);
                Shrub18(Hedge13,0,next.pose,1,0,fitted:true);
                Check(hedge.far.Count==2,"shrub settled");
                RemoveStand18(b);
                if(kinds18.Length>Woods156First){
                    var woods=kinds18[Woods156First];
                    StandUp18(a,woods,pose,1);
                    Check(stand18[a].go!=go&&stand18[a].go.GetComponentInChildren<MeshRenderer>().sharedMaterial!=material,"woodland variant");
                    RemoveStand18(a);
                }
                for(int i=0;i<=IdlePerKind18;i++)StandUp18(new Vector2(i,0),kind,pose,1);
                sweep18=0;
                Trees18Sweep(new Vector3(10000,0,0));
                Check(stand18.Count==1&&kind.pool.CountInactive==IdlePerKind18,"sweep budget");
                Trees18Sweep(new Vector3(10000,0,0));
                int idle=IdlePerKind18+1+(kinds18.Length>Woods156First?1:0);
                Check(stand18.Count==0&&kind.pool.CountInactive==IdlePerKind18&&stats18.overflow==1&&
                    stats18.peak==idle&&Inactive18()==idle&&stats18.reused>=3,"bounded returns");
                StandUp18(a,kind,pose,1);
                var dynamicTree=stand18[a].go;
                dynamicTree.AddComponent<Rigidbody>().useGravity=false;
                RemoveStand18(a);
                Check(dynamicTree.activeSelf&&kind.pool.CountInactive==IdlePerKind18-1,"physics stays live");
                Destroy(dynamicTree);
                ReportPool18();
                Debug.Log("PROBE PASS pool18");
            }finally{
                foreach(var item in stand18.Values)Destroy(item.go);
                foreach(var k in kinds18){k.pool.Clear();k.far.Clear();}
                ClearStands18();
            }
        }
#endif
    }
}
