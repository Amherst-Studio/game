using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // Cell-bucketed instanced renderer for small static props. Types are registered
    // once, instances are added per streamed cell and dropped when it retires.
    // Draw() culls by cell, distance and frustum and submits one batch per type and
    // level of detail. Nothing is allocated while drawing.
    // Every placement of a cell becomes an ordinary renderer, and Unity's GPU Resident Drawer does all of that;
    // Draw() then only covers what is not made yet.
    internal sealed class PropField
    {
        sealed class Kind{
            public Mesh near,far;
            public Material own;
            public float reach,range,radius,height;
        }
        public struct Item{
            public Matrix4x4 pose;
            public Vector3 center;
            public int type;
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
            public void Add(int type,Matrix4x4 pose,float height,float radius){
                var c=new Vector3(pose.m03,pose.m13+height*.5f,pose.m23);
                items.Add(new Item{pose=pose,center=c,type=type});
                var b=new Bounds(c,new Vector3(radius*2,height,radius*2));
                if(empty){bounds=b;empty=false;}else bounds.Encapsulate(b);
            }
        }
        const int Batch=511;
        const float NearRange=28;
        readonly List<Kind> kinds=new List<Kind>(32);
        readonly Dictionary<Vector2Int,Bucket> cells=new Dictionary<Vector2Int,Bucket>(64);
        Matrix4x4[][] batches;
        int[] counts;
        public Material material;
        public int Drawn,Calls;
        public double LastDrawMs;
        readonly System.Diagnostics.Stopwatch watch=new System.Diagnostics.Stopwatch();

        public int Register(Mesh near,Mesh far,float reach){
            var b=near.bounds;
            kinds.Add(new Kind{near=near,far=far,range=reach,reach=reach,height=b.max.y,
                radius=Mathf.Max(.2f,b.extents.magnitude)});
            batches=null;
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
            Solid18.Reach(near.gameObject,near.transform.InverseTransformPoint(item.center),NearRange*scale,near,k.reach*scale,far);
            return near.gameObject;
        });
        public float Height(int type)=>kinds[type].height;
        public Mesh Near(int type)=>kinds[type].near;
        public Bucket Cell(Vector2Int key){
            if(!cells.TryGetValue(key,out var bucket))cells[key]=bucket=new Bucket();
            return bucket;
        }
        public void Add(Bucket bucket,int type,Matrix4x4 pose){
            var k=kinds[type];bucket.Add(type,pose,k.height,k.radius);
        }
        // Streaming probe: what each placement within 'within' metres draws as (0 none, 1 near mesh, 2 far mesh).
        internal void Watch13(Vector3 eye,float within,float quality,System.Action<Vector2Int,int,int,Vector3,float> see){
            float scale=Mathf.Lerp(.7f,1f,Mathf.InverseLerp(.35f,1,quality))*Neighborhood.gfx15Near,near=NearRange*scale;
            foreach(var pair in cells){
                var bucket=pair.Value;
                if(bucket.empty||bucket.bounds.SqrDistance(eye)>within*within)continue;
                bool drawn=bucket.bounds.SqrDistance(eye)<=140*140;
                var items=bucket.items;
                for(int i=0;i<items.Count;i++){
                    var item=items[i];var k=kinds[item.type];
                    float d2=(item.center-eye).sqrMagnitude,reach=k.reach*scale;
                    if(d2>within*within)continue;
                    see(pair.Key,i,!drawn||d2>reach*reach?0:d2<near*near?1:2,item.center,k.radius);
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

        public void Draw(Plane[] planes,Vector3 eye,float quality){
            if(material==null||planes==null)return;
            watch.Restart();
            if(batches==null){
                batches=new Matrix4x4[kinds.Count*2][];counts=new int[kinds.Count*2];
                for(int i=0;i<batches.Length;i++)batches[i]=new Matrix4x4[Batch];
            }
            Drawn=Calls=0;
            float scale=Mathf.Lerp(.7f,1f,Mathf.InverseLerp(.35f,1,quality))*Neighborhood.gfx15Near;
            foreach(var pair in cells){
                var bucket=pair.Value;
                if(bucket.empty)continue;
                Stand18(bucket,scale);
                int stands=bucket.items.solid18!=null?bucket.items.solid18.Made:0;
                if(stands==bucket.items.Count)continue;
                if(bucket.bounds.SqrDistance(eye)>140*140)continue;
                if(!GeometryUtility.TestPlanesAABB(planes,bucket.bounds))continue;
                var items=bucket.items;
                for(int i=stands,n=items.Count;i<n;i++){
                    var item=items[i];
                    var k=kinds[item.type];
                    float dx=item.center.x-eye.x,dy=item.center.y-eye.y,dz=item.center.z-eye.z;
                    float d2=dx*dx+dy*dy+dz*dz,reach=k.reach*scale;
                    if(d2>reach*reach||!Inside(planes,item.center,k.radius))continue;
                    int slot=item.type*2+(d2<NearRange*NearRange*scale*scale?0:1);
                    batches[slot][counts[slot]++]=item.pose;
                    Drawn++;
                    if(counts[slot]==Batch)Flush(slot);
                }
            }
            for(int i=0;i<counts.Length;i++)if(counts[i]>0)Flush(i);
            LastDrawMs=watch.Elapsed.TotalMilliseconds;
        }
        void Flush(int slot){
            var k=kinds[slot>>1];
            bool close=(slot&1)==0;
            var args=new RenderParams(k.own!=null?k.own:material){
                shadowCastingMode=close?ShadowCastingMode.On:ShadowCastingMode.Off,receiveShadows=true};
            Graphics.RenderMeshInstanced(args,close?k.near:k.far,0,batches[slot],counts[slot]);
            counts[slot]=0;Calls++;
        }
        static bool Inside(Plane[] planes,Vector3 p,float radius){
            for(int i=0;i<6;i++){
                var n=planes[i].normal;
                if(n.x*p.x+n.y*p.y+n.z*p.z+planes[i].distance< -radius)return false;
            }
            return true;
        }
        public void Destroy(){
            foreach(var k in kinds){
                if(k.near!=null)Object.Destroy(k.near);
                if(k.far!=null)Object.Destroy(k.far);
            }
            kinds.Clear();Clear();
        }
    }
}
