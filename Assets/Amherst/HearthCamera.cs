using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // Approach an exposed end of the gallery rail before the normal
        // .33 m clearance box crosses the boom. Its hard limit still wins.
        static float GalleryRange(Vector2 pivot,Vector2 back,float range,float maximum){
            var d=pivot-new Vector2(662,-1016);
            if(d.sqrMagnitude>17*17)return maximum;
            const float a=-2.851f;
            var u=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            var v=new Vector2(-u.y,u.x);
            float x=Vector2.Dot(d,u),z=Vector2.Dot(d,v);
            float dx=Vector2.Dot(back,u),dz=Vector2.Dot(back,v);
            // Signed horizontal distance from the open side of each end.
            // The two inner ends flank the steps. Local +v faces the drive.
            float Corner(float edge,float sign){
                float h=edge-x,k=7.35f-z;
                float ahead=h*dx+k*dz;
                if(h*sign<=0||ahead<=0)return range;
                float radius=Mathf.Sqrt(h*h+k*k);
                if(radius>=range+.082f)return range;
                float align=ahead/radius;
                float blend=align*align*align*Mathf.SmoothStep(0,1,h*sign/.51f);
                return Mathf.Lerp(range,Mathf.Max(.20f,radius-.082f),blend);
            }
            float left=Mathf.Min(Corner(-6.78f,1),Corner(1.64f,-1));
            float right=Mathf.Min(Corner(3.76f,1),Corner(9.78f,-1));
            return Mathf.Min(maximum,Mathf.Min(left,right));
        }
    }
}
