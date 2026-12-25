using System.Collections.Generic;
using UnityEngine;

// Where paving meets lawn: stray specks and saw-cut corners in the surveyed ground pages, grass poking through
// hand-built drives. -noedgeclean switches it all off. Front paths to house steps are in groundedge.bin.
namespace Amherst {
    static class EdgeClean {
        public static readonly bool On=!Valley.Classic&&!Valley.Has("-noedgeclean");

        // The specks and saw-cut corners of the surveyed ground pages are mended, and front paths drawn, offline by
        // tools/GroundEdge.cs, which writes groundedge.bin (too slow to do as each block is built).
    }

    public sealed partial class Neighborhood {
        // ------------------------------------------------- hand-built paving and step paths
        // Triangles in map metres, in 8 m bins: the grass and litter must treat them as hard ground.
        readonly Dictionary<Vector2Int,List<Vector2>> handPaving=new Dictionary<Vector2Int,List<Vector2>>();
        void NoteHandPaving(Vector3 a,Vector3 b,Vector3 c){
            var face=Vector3.Cross(b-a,c-a);
            if(Mathf.Abs(face.y)<.8f*face.magnitude)return;
            Vector2 p=new Vector2(a.x,-a.z),q=new Vector2(b.x,-b.z),r=new Vector2(c.x,-c.z);
            if(a.y-Data.Height(p)>.4f||b.y-Data.Height(q)>.4f||c.y-Data.Height(r)>.4f)return;
            var lo=Vector2Int.FloorToInt((Vector2.Min(p,Vector2.Min(q,r))-Vector2.one*.5f)/8);
            var hi=Vector2Int.FloorToInt((Vector2.Max(p,Vector2.Max(q,r))+Vector2.one*.5f)/8);
            for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++){
                var key=new Vector2Int(x,y);
                if(!handPaving.TryGetValue(key,out var list))handPaving.Add(key,list=new List<Vector2>(96));
                list.Add(p);list.Add(q);list.Add(r);
            }
        }
        static bool InTriangle(Vector2 p,Vector2 a,Vector2 b,Vector2 c){
            Vector2 u=b-a,v=c-a,w=p-a;
            float det=u.x*v.y-u.y*v.x;
            if(Mathf.Abs(det)<1e-6f)return false;
            float s=(w.x*v.y-w.y*v.x)/det,t=(u.x*w.y-u.y*w.x)/det;
            return s>=-.02f&&t>=-.02f&&s+t<=1.02f;
        }
        bool HandPaved(Vector2 p,float margin){
            if(!handPaving.TryGetValue(Vector2Int.FloorToInt(p/8),out var list))return false;
            for(int k=0;k<(margin>0?5:1);k++){
                var q=p+new Vector2(k==1?margin:k==2?-margin:0,k==3?margin:k==4?-margin:0);
                for(int i=0;i<list.Count;i+=3)if(InTriangle(q,list[i],list[i+1],list[i+2]))return true;
            }
            return false;
        }
    }
}
