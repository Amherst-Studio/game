using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // Small static props by streamed cell. Types are registered once, instances are added per cell and dropped when it
    // retires. Every placement is an ordinary renderer (issue 118): Unity's LODGroup changes the mesh and ends it, and
    // the GPU Resident Drawer culls and draws.
    internal sealed class PropField
    {
        sealed class Kind{
            public Mesh near,far;
            public System.Func<Vector2,(Mesh mesh,Material material)> nearDetail;
            public Material own;
            public float reach,range,radius,height;
            public bool madeNear,madeFar;   // ours to destroy; an imported mesh is not
        }
        public struct Item{
            public Matrix4x4 pose;
            public Vector3 center;
            public int type;
            public long postKey;
        }
        // The placements of a cell. Taking one out takes its object away in the same frame (SolidWorld, a struck prop).
        public sealed class Items{
            readonly List<Item> list=new List<Item>(64);
            internal Solid18.Part solid18;
            public int Count=>list.Count;
            public Item this[int i]=>list[i];
            public void Add(Item item)=>list.Add(item);
            public void RemoveAt(int i){list.RemoveAt(i);solid18?.Remove(i);}
        }
        public sealed class Bucket{
            public readonly Items items=new Items();
            internal bool seen18;
            public Bounds bounds;
            public bool empty=true;
            public void Add(int type,Matrix4x4 pose,float height,float radius,long postKey=0){
                var c=new Vector3(pose.m03,pose.m13+height*.5f,pose.m23);
                items.Add(new Item{pose=pose,center=c,type=type,postKey=postKey});
                var b=new Bounds(c,new Vector3(radius*2,height,radius*2));
                if(empty){bounds=b;empty=false;}else bounds.Encapsulate(b);
            }
        }
        const float NearRange=28,Soon=60;
        const double SoonMilliseconds=.5;
        readonly List<Kind> kinds=new List<Kind>(32);
        readonly Dictionary<Vector2Int,Bucket> cells=new Dictionary<Vector2Int,Bucket>(64);
        public Material material;
        readonly System.Diagnostics.Stopwatch watch=new System.Diagnostics.Stopwatch();

        public int Register(Mesh near,Mesh far,float reach,bool madeNear,bool madeFar){
            var b=near.bounds;
            kinds.Add(new Kind{near=near,far=far,range=reach,reach=reach,height=b.max.y,madeNear=madeNear,madeFar=madeFar,
                radius=Mathf.Max(.2f,b.extents.magnitude)});
            return kinds.Count-1;
        }
        // One type drawn with its own material (the mailbox, Rain9.cs).
        public void Own(int type,Material m){
            kinds[type].own=m;
            foreach(var bucket in cells.Values){
                var part=bucket.items.solid18;
                if(part!=null)for(int i=0;i<part.Made;i++)if(bucket.items[i].type==type)Paint18(part[i],m);
            }
        }
        // Optional shared layer. The registering owner supplies and releases the meshes.
        internal void NearDetail(int type,System.Func<Vector2,(Mesh mesh,Material material)> detail)=>kinds[type].nearDetail=detail;
        readonly Renderer[] pair18=new Renderer[2];
        internal Material Look(int type)=>kinds[type].own!=null?kinds[type].own:material;
        static void Paint18(GameObject go,Material m){
            go.GetComponent<MeshRenderer>().sharedMaterial=m;
            go.transform.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial=m;
        }
        // Starts the objects of a bucket, or adds what was placed since. A bucket built ahead of its porch floors stays
        // hidden until Replace13, and gets its objects only then.
        void Stand18(Bucket bucket,float scale){
            var items=bucket.items;
            if(!bucket.seen18){
                bucket.seen18=true;
                if(Solid18.New)items.solid18=Load18(items,scale);
            }else if(items.solid18!=null&&items.solid18.Count!=items.Count)items.solid18.Grow(items.Count);
        }
        // Apart from Stand18, which runs every frame: a method with a lambda allocates each time it is called.
        Solid18.Part Load18(Items items,float scale)=>Solid18.Load(null,"Street furniture",items.Count,(home,i)=>{
            var item=items[i];var k=kinds[item.type];
            var m=k.own!=null?k.own:material;
            var near=Solid18.Stand(home,"Prop "+item.type,k.near,m,item.pose,ShadowCastingMode.On);
            var far=Solid18.Stand(near.transform,"Far",k.far,m,item.pose,ShadowCastingMode.Off);
            var middle=near.transform.InverseTransformPoint(item.center);
            (Mesh mesh,Material material) extra=k.nearDetail==null?default:k.nearDetail(new Vector2(item.pose.m03,-item.pose.m23));
            if(extra.mesh&&extra.material){
                // Keep Far as child zero for Paint18. Reach copies its renderer arrays into the native LODGroup.
                pair18[0]=near;
                pair18[1]=Solid18.Stand(near.transform,"Detail",extra.mesh,extra.material,item.pose,ShadowCastingMode.Off);
                Solid18.Reach(near.gameObject,middle,NearRange*scale,pair18,k.reach*scale,far);
                pair18[0]=pair18[1]=null;
            }else Solid18.Reach(near.gameObject,middle,NearRange*scale,near,k.reach*scale,far);
            if(item.postKey!=0&&Homecoming.Game?.solid8?.broken.Contains(item.postKey)==true)near.gameObject.SetActive(false);
            return near.gameObject;
        });
        public float Height(int type)=>kinds[type].height;
        public Mesh Near(int type)=>kinds[type].near;
        public Bucket Cell(Vector2Int key){
            if(!cells.TryGetValue(key,out var bucket))cells[key]=bucket=new Bucket();
            return bucket;
        }
        public void Add(Bucket bucket,int type,Matrix4x4 pose,long postKey=0){
            var k=kinds[type];bucket.Add(type,pose,k.height,k.radius,postKey);
        }
        internal void Show30(Vector2Int cell,long key,bool stand){
            if(!cells.TryGetValue(cell,out var bucket))return;
            var items=bucket.items;var part=items.solid18;
            if(part==null)return;
            for(int i=0;i<part.Made;i++)if(items[i].postKey==key)part[i].SetActive(stand);
        }
        // Streaming probe: what each placement within 'within' metres draws as (0 none, 1 near mesh, 2 far mesh).
        internal void Watch13(Vector3 eye,float within,float quality,System.Action<Vector2Int,int,int,Vector3,float> see){
            float scale=Mathf.Lerp(.7f,1f,Mathf.InverseLerp(.35f,1,quality))*Neighborhood.gfx15Near,near=NearRange*scale;
            foreach(var pair in cells){
                var bucket=pair.Value;
                if(bucket.empty||bucket.bounds.SqrDistance(eye)>within*within)continue;
                var items=bucket.items;
                for(int i=0;i<items.Count;i++){
                    var item=items[i];var k=kinds[item.type];
                    float d2=(item.center-eye).sqrMagnitude,reach=k.reach*scale;
                    if(d2>within*within)continue;
                    see(pair.Key,i,d2>reach*reach?0:d2<near*near?1:2,item.center,k.radius);
                }
            }
        }
        public void Drop(Vector2Int key){
            if(cells.TryGetValue(key,out var old))old.items.solid18?.Release();
            cells.Remove(key);
        }
        internal void Replace13(Vector2Int key,Bucket bucket){Drop(key);cells[key]=bucket;}
        public void Clear(){
            foreach(var bucket in cells.Values)bucket.items.solid18?.Release();
            cells.Clear();
        }

        // KerbsideProps calls this each frame. Objects come a few each frame (Solid18); those of the cells close by are
        // taken first, so that what stands next to the player is not last in line after a jump.
        public void Draw(Plane[] planes,Vector3 eye,float quality){
            if(material==null)return;
            float scale=Mathf.Lerp(.7f,1f,Mathf.InverseLerp(.35f,1,quality))*Neighborhood.gfx15Near;
            watch.Restart();
            foreach(var pair in cells){
                var bucket=pair.Value;
                if(bucket.empty)continue;
                Stand18(bucket,scale);
                var part=bucket.items.solid18;
                if(part==null||part.Done||bucket.bounds.SqrDistance(eye)>Soon*Soon)continue;
                while(!part.Done&&watch.Elapsed.TotalMilliseconds<SoonMilliseconds)part.Step();
            }
        }
        public void Destroy(){
            foreach(var k in kinds){
                if(k.madeNear&&k.near!=null)Object.Destroy(k.near);
                if(k.madeFar&&k.far!=null)Object.Destroy(k.far);
            }
            kinds.Clear();Clear();
        }
    }
}
