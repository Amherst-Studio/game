using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // Cell-bucketed instanced renderer for small static props. Types are registered
    // once, instances are added per streamed cell and dropped when it retires.
    // Draw() culls by cell, distance and frustum and submits one batch per type and
    // level of detail. Nothing is allocated while drawing.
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
        public sealed class Bucket{
            public readonly List<Item> items=new List<Item>(64);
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
        public void Own(int type,Material m)=>kinds[type].own=m;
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
            float scale=Mathf.Lerp(.7f,1f,Mathf.InverseLerp(.35f,1,quality)),near=NearRange*scale;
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
        public void Drop(Vector2Int key)=>cells.Remove(key);
        internal void Replace13(Vector2Int key,Bucket bucket)=>cells[key]=bucket;
        public void Clear()=>cells.Clear();

        public void Draw(Plane[] planes,Vector3 eye,float quality){
            if(material==null||planes==null)return;
            watch.Restart();
            if(batches==null){
                batches=new Matrix4x4[kinds.Count*2][];counts=new int[kinds.Count*2];
                for(int i=0;i<batches.Length;i++)batches[i]=new Matrix4x4[Batch];
            }
            Drawn=Calls=0;
            float scale=Mathf.Lerp(.7f,1f,Mathf.InverseLerp(.35f,1,quality));
            foreach(var pair in cells){
                var bucket=pair.Value;
                if(bucket.empty)continue;
                if(bucket.bounds.SqrDistance(eye)>140*140)continue;
                if(!GeometryUtility.TestPlanesAABB(planes,bucket.bounds))continue;
                var items=bucket.items;
                for(int i=0,n=items.Count;i<n;i++){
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
            kinds.Clear();cells.Clear();
        }
    }
}
