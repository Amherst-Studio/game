using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // One reader owns this storage through the final Mesh.Set* copy.
        // A large landmark may exceed the cap. Decode it once at exact size
        // without permanently sizing every subsequent street to match it.
        internal sealed class MeshStaging
        {
            internal const int Limit=98304;
            internal readonly int ceiling;
            internal bool busy;
            internal readonly BlockUpload upload=new BlockUpload();
            internal MeshStaging(int ceiling=Limit){
                this.ceiling=ceiling;
                if(ceiling<=Limit)return;
                // Allocate only the shared large readers up front. This
                // avoids several multi-megabyte allocations at one boundary.
                Reserve(ceiling*24);
                layers[0].Capacity=ceiling;
                upload.Warm(ceiling);
                Reset();
            }
            public byte[] packed;
            public Vector3[] positions,normals;
            public Vector2[] uv;
            public List<int>[] layers;
            public int reused,requests;
            public long avoided;
            public bool Accepts(int bytes)=>bytes>0&&bytes%72==0&&bytes<=ceiling*24;
            public byte[] Reserve(int bytes){
                int n=bytes/24;
                requests++;
                if(positions==null||positions.Length<n){
                    int capacity=1536;
                    while(capacity<n)capacity*=2;
                    positions=new Vector3[capacity];
                    normals=new Vector3[capacity];
                    uv=new Vector2[capacity];
                    packed=new byte[capacity*24];
                }else{
                    ++reused;
                    // Exact payload of the four arrays reused for this read.
                    avoided+=(long)n*(24+12+12+8);
                }
                if(layers==null){
                    layers=new List<int>[32];
                    for(int k=0;k<layers.Length;k++)layers[k]=new List<int>();
                }
                return packed;
            }
            public void Reset(){
                requests=reused=0;avoided=0;
                if(layers==null)return;
                int capacity=0;
                foreach(var layer in layers){
                    layer.Clear();
                    capacity+=layer.Capacity;
                }
                if(capacity>3*ceiling)layers=null;
            }
        }
        // Published on the main thread, including discarded prefetch jobs.
        public int MeshRequests{get;private set;}
        public int MeshReused{get;private set;}
        public long MeshBytesSaved{get;private set;}
        public int LargeLoans{get;private set;}
        public int LargeBypasses{get;private set;}
    }
}
