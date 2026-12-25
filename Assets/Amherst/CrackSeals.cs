using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Amherst
{
    // The Cherry Lane road bake carries its crack seals as solid black ribbons,
    // which read as cords lying on the asphalt. Narrow them, break them up and
    // paint them dark grey. -noCrackTrim restores the bake.
    public sealed partial class Neighborhood
    {
        // 'faces' holds all the positions (map x, height, map y) and then all the colours.
        void TrimCrackSeals(byte[] faces){
            var f=MemoryMarshal.Cast<byte,float>(faces.AsSpan());
            int n=f.Length/6;
            var seal=new bool[n/3];
            // Where each end of a ribbon moves to: half way to the other side.
            var narrowed=new System.Collections.Generic.Dictionary<Vector3,Vector3>();
            for(int t=0;t<n/3;t++){
                int i=t*3,c=(n+i)*3;
                if(Mathf.Abs(f[c]-.02f)>.004f||Mathf.Abs(f[c+1]-.02f)>.004f||Mathf.Abs(f[c+2]-.02f)>.004f)continue;
                Vector3 a=Point(f,i),b=Point(f,i+1),d=Point(f,i+2);
                var normal=Vector3.Cross(b-a,d-a);
                if(normal.sqrMagnitude<1e-12f||Mathf.Abs(normal.normalized.y)<.9f)continue;
                float ab=(a-b).magnitude,bd=(b-d).magnitude,da=(d-a).magnitude;
                float width=Mathf.Min(ab,Mathf.Min(bd,da));
                if(width>.05f||Mathf.Max(ab,Mathf.Max(bd,da))>.45f)continue;
                if(a.y-Data.Height(new Vector2(a.x,a.z))>.4f)continue;
                seal[t]=true;
                var p=width==ab?a:width==bd?b:d;var q=width==ab?b:width==bd?d:a;
                narrowed[p]=Vector3.Lerp(p,q,.25f);narrowed[q]=Vector3.Lerp(q,p,.25f);
            }
            for(int t=0;t<n/3;t++){
                if(!seal[t])continue;
                int i=t*3;
                var mid=(Point(f,i)+Point(f,i+1)+Point(f,i+2))/3;
                bool gap=Mathf.PerlinNoise(mid.x*1.9f,mid.z*1.9f)<.4f;
                for(int j=i;j<i+3;j++){
                    var p=Point(f,j);
                    if(narrowed.TryGetValue(p,out var moved))p=moved;
                    f[j*3]=p.x;f[j*3+1]=p.y;f[j*3+2]=p.z;
                    int c=(n+j)*3;
                    f[c]=.062f;f[c+1]=.062f;f[c+2]=.068f;
                }
                if(gap)for(int j=i+1;j<i+3;j++){f[j*3]=f[i*3];f[j*3+1]=f[i*3+1];f[j*3+2]=f[i*3+2];}
            }
        }
        static Vector3 Point(Span<float> f,int i)=>new Vector3(f[i*3],f[i*3+1],f[i*3+2]);
    }
}
