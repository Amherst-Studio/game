using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        // The foot needs the flat cap. The root can keep using the eased lip.
        bool HawthornAxis(Vector3 root,out Vector3 start,out Vector3 up,out float length,
                          out float s,out float margin){
            start=up=default;
            length=s=margin=0;
            if(root.x<731 || root.x>735 || root.z<1128 || root.z>1133)return false;
            var lo=gableLips[0];
            Vector3 Middle(GableLip lip)=>new Vector3(lip.x+lip.dx*lip.width*.5f,0,-lip.z-lip.dz*lip.width*.5f);
            start=Middle(lo);
            var span=Middle(gableLips[9])-start;
            length=span.magnitude;
            if(length<1)return false;
            up=span/length;
            s=Vector3.Dot(root-start,up);
            margin=lo.width*.5f-Mathf.Abs(Vector3.Dot(root-start,Vector3.Cross(Vector3.up,up)));
            return margin>0&&s>-.64f&&s<length+.78f;
        }
        internal float Move277Run(Vector2 p,Vector2 way,out float rise){
            rise=0;
            if(!HawthornAxis(new Vector3(p.x,0,-p.y),out _,out var axis,out float length,out float s,out float margin)
                ||margin<.08f||s<-.52f||s>length+.38f)return 0;
            float along=axis.x*way.x-axis.z*way.y;
            if(Mathf.Abs(along)<.57f)return 0;
            rise=Mathf.Sign(along)*(gableLips[1].top-gableLips[0].top);
            return length/(9*Mathf.Abs(along));
        }
        internal const float HalfSole536=.08f;
        internal bool Move277Tread(ref Vector3 heel,Vector3 forward){
            if(!HawthornAxis(heel,out _,out var axis,out float length,out float s,out float margin))return false;
            float run=length/9;
            float half=Vector3.Dot(axis,forward)*HalfSole536;
            int tread=Mathf.FloorToInt((s+half)/run);
            if(tread<0||tread>9||margin<.075f)return false;
            // Center the sole between two measured noses before transferring weight.
            heel+=axis*((tread+.5f)*run-half-s);
            heel.y=gableLips[tread].top;
            return true;
        }

#if AMHERST_TESTS
        internal bool Move277Flight(out Vector2 at,out Vector2 way,out float grade){
            at=way=default;grade=0;
            if(!HawthornAxis(new Vector3(733,0,1130),out var first,out var axis,out float length,out _,out _)&&length<1)
                return false;
            way=new Vector2(axis.x,-axis.z);
            at=new Vector2(first.x,-first.z)-way*1.1f;
            grade=(gableLips[9].top-gableLips[0].top)/length;
            return true;
        }
#endif
    }
}
