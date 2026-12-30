using System;
using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // The walker asks the ground height at many points a step, and the walk and porch
    // floors are long lists searched from end to end (up to a quarter of a millisecond
    // a question). This keeps the triangles around the walker in one-metre bins. Same
    // tests, same answers; only the walker's questions come through it (move10Fast).
    public sealed partial class Neighborhood
    {
        // IndexCollisions encloses every center. A block still attaching needs the full scan.
        internal List<Footprint> Step162Houses(Vector2Int cell,Vector2 p){
            if(!active.TryGetValue(cell,out var b))return null;
            if(b!=building49&&(p.x<b.lower.x-40.01f||p.x>b.upper.x+40.01f||
                p.y<b.lower.y-40.01f||p.y>b.upper.y+40.01f))return null;
            return b.tile?.houses;
        }

        sealed class Move10Grid{
            public const int Side=20;
            public readonly Vector3[] a=new Vector3[6000],b=new Vector3[6000],c=new Vector3[6000];
            public readonly Vector2Int[] from=new Vector2Int[6000];   // the block each came in
            public Vector2Int block;
            public readonly int[] start=new int[Side*Side+1],fill=new int[Side*Side],items=new int[24000];
            public int count;
            public Vector2 low;          // map corner
            public bool ok;
        }
        Move10Grid m10Walks,m10Floors;
        internal bool move10Fast;
        int m10GridAge;
        Vector2 m10GridAt=new Vector2(1e9f,0);

#if ENABLE_MONO
        internal void Flight168WarmGrids(Vector2 p){
            if(m10Walks!=null)return;
            Move10Around(p);
            // Streaming can change the floors before the first real step.
            m10GridAge=120;
            m10Walks.ok=m10Floors.ok=false;
        }
#endif

        // Once a step, from the walker. Rebuilt after 3 m, or now and then as cells stream.
        internal void Move10Around(Vector2 p){
            if(++m10GridAge<120&&Mathf.Abs(p.x-m10GridAt.x)<3&&Mathf.Abs(p.y-m10GridAt.y)<3)return;
            m10GridAge=0;m10GridAt=p;
            m10Walks??=new Move10Grid();m10Floors??=new Move10Grid();
            var low=p-Vector2.one*(Move10Grid.Side*.5f);
            Move10BuildWalks(m10Walks,low);
            Move10BuildFloors(m10Floors,low);
        }
        static bool Move10Keep(Move10Grid g,Vector3 a,Vector3 b,Vector3 c,float grow){
            float x0=Mathf.Min(a.x,Mathf.Min(b.x,c.x))-grow,x1=Mathf.Max(a.x,Mathf.Max(b.x,c.x))+grow;
            float z0=-Mathf.Max(a.z,Mathf.Max(b.z,c.z))-grow,z1=-Mathf.Min(a.z,Mathf.Min(b.z,c.z))+grow;
            if(x1<g.low.x||x0>g.low.x+Move10Grid.Side||z1<g.low.y||z0>g.low.y+Move10Grid.Side)return true;
            if(g.count>=g.a.Length)return false;
            g.a[g.count]=a;g.b[g.count]=b-a;g.c[g.count]=c-a;g.from[g.count]=g.block;g.count++;
            return true;
        }
        static void Move10Bins(Move10Grid g,float grow){
            const int n=Move10Grid.Side;
            Array.Clear(g.fill,0,g.fill.Length);
            for(int pass=0;pass<2;pass++){
                for(int t=0;t<g.count;t++){
                    Vector3 a=g.a[t],b=g.b[t],c=g.c[t];
                    float x0=a.x+Mathf.Min(0,Mathf.Min(b.x,c.x))-grow,x1=a.x+Mathf.Max(0,Mathf.Max(b.x,c.x))+grow;
                    float z0=-(a.z+Mathf.Max(0,Mathf.Max(b.z,c.z)))-grow,z1=-(a.z+Mathf.Min(0,Mathf.Min(b.z,c.z)))+grow;
                    int i0=Mathf.Max(0,(int)(x0-g.low.x-.01f)),i1=Mathf.Min(n-1,(int)(x1-g.low.x+.01f));
                    int j0=Mathf.Max(0,(int)(z0-g.low.y-.01f)),j1=Mathf.Min(n-1,(int)(z1-g.low.y+.01f));
                    for(int j=j0;j<=j1;j++)for(int i=i0;i<=i1;i++){
                        int bin=j*n+i;
                        if(pass==0)g.fill[bin]++;else g.items[g.fill[bin]++]=t;
                    }
                }
                if(pass==0){
                    int sum=0;
                    for(int k=0;k<n*n;k++){g.start[k]=sum;sum+=g.fill[k];g.fill[k]=g.start[k];}
                    g.start[n*n]=sum;
                    if(sum>g.items.Length){g.ok=false;return;}
                }
            }
            g.ok=true;
        }
        void Move10BuildWalks(Move10Grid g,Vector2 low){
            g.low=low;g.count=0;g.ok=false;
            var first=WorldData.Cell(low-Vector2.one*7);
            var last=WorldData.Cell(low+Vector2.one*(Move10Grid.Side+7));
            for(int i=first.x;i<=last.x;i++)for(int j=first.y;j<=last.y;j++){
                if(!active.TryGetValue(new Vector2Int(i,j),out var block)||block.walks==null)continue;
                var list=block.walks;
                g.block=new Vector2Int(i,j);
                for(int k=0;k<list.Count;k+=3){
                    var a=list[k];
                    // Move10Walks ignores a triangle past 7 m from its first vertex.
                    if(Mathf.Abs(a.x-m10GridAt.x)>Move10Grid.Side/2+7||Mathf.Abs(a.z+m10GridAt.y)>Move10Grid.Side/2+7)continue;
                    if(!Move10Keep(g,a,list[k+1],list[k+2],0))return;
                }
            }
            Move10Bins(g,0);
        }
        void Move10BuildFloors(Move10Grid g,Vector2 low){
            g.low=low;g.count=0;g.ok=false;
            if(fabric==null)return;
            var first=WorldData.Cell(low);var last=WorldData.Cell(low+Vector2.one*Move10Grid.Side);
            for(int i=first.x-1;i<=last.x+1;i++)for(int j=first.y-1;j<=last.y+1;j++){
                if(!fabricLive.TryGetValue(new Vector2Int(i,j),out var live)||live.floors==null)continue;
                var f=live.floors;
                for(int k=0;k<f.Length;k+=3){
                    var a=f[k];
                    // The porch query uses a 14 m limit, even for its offset samples.
                    if(Mathf.Abs(a.x-m10GridAt.x)>Move10Grid.Side/2+14||Mathf.Abs(a.z+m10GridAt.y)>Move10Grid.Side/2+14)continue;
                    if(!Move10Keep(g,a,f[k+1],f[k+2],.21f))return;
                }
            }
            Move10Bins(g,.21f);
        }
        static int Move10Bin(Move10Grid g,Vector2 p){
            float x=p.x-g.low.x,y=p.y-g.low.y;
            if(!g.ok||x<0||y<0||x>=Move10Grid.Side||y>=Move10Grid.Side)return -1;
            return (int)y*Move10Grid.Side+(int)x;
        }
        // The walk loop of WalkLift.
        bool Move10Walks(Vector2 p,ref float top){
            if(!move10Fast||m10Walks==null)return false;
            var g=m10Walks;int bin=Move10Bin(g,p);
            if(bin<0)return false;
            var first=WorldData.Cell(p-Vector2.one*7);var last=WorldData.Cell(p+Vector2.one*7);
            for(int k=g.start[bin];k<g.start[bin+1];k++){
                int t=g.items[k];
                var key=g.from[t];
                if(key.x<first.x||key.x>last.x||key.y<first.y||key.y>last.y)continue;
                var a=g.a[t];
                float dx=p.x-a.x,dz=-p.y-a.z;
                if(Mathf.Abs(dx)>7||Mathf.Abs(dz)>7)continue;
                var b=g.b[t];var c=g.c[t];
                float det=b.x*c.z-b.z*c.x;
                if(Mathf.Abs(det)<1e-7f)continue;
                float u=(dx*c.z-dz*c.x)/det,v=(dz*b.x-dx*b.z)/det;
                if(u>=-.0001f&&v>=-.0001f&&u+v<=1.0001f)top=Mathf.Max(top,a.y+u*b.y+v*c.y);
            }
            return true;
        }
        // The porch loop of FabricFloor.
        bool Move10PorchFloors(Vector2 p,ref float top){
            if(!move10Fast||m10Floors==null)return false;
            var g=m10Floors;int bin=Move10Bin(g,p);
            if(bin<0)return false;
            for(int k=g.start[bin];k<g.start[bin+1];k++){
                int t=g.items[k];
                var a=g.a[t];
                float dx=p.x-a.x,dz=-p.y-a.z;
                if(Mathf.Abs(dx)>14||Mathf.Abs(dz)>14)continue;
                var b=g.b[t];var c=g.c[t];
                float det=b.x*c.z-b.z*c.x;
                if(Mathf.Abs(det)<1e-6f)continue;
                for(int n=0;n<5;n++){
                    float x=n==1?dx+.2f:n==2?dx-.2f:dx,z=n==3?dz+.2f:n==4?dz-.2f:dz;
                    float u=(x*c.z-z*c.x)/det,v=(z*b.x-x*b.z)/det;
                    if(u>=-.001f&&v>=-.001f&&u+v<=1.001f){top=Mathf.Max(top,a.y+u*b.y+v*c.y);break;}
                }
            }
            return true;
        }
    }
}
