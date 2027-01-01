using UnityEngine;

namespace Amherst
{
    // Measure the center of the windshield once, while the glass is readable.
    internal struct RainGlass501
    {
        internal Vector3 sill,up;
        internal float length;
        internal void Fit501(Mesh pane){
            var points=pane.vertices;
            var indices=pane.triangles;
            Vector3 low=Vector3.up*10,high=Vector3.zero;
            for(int i=0;i<indices.Length;i+=3){
                for(int j=0;j<3;j++){
                    var a=points[indices[i+j]];
                    var b=points[indices[i+(j+1)%3]];
                    if(a.x*b.x>0||a.x==b.x)continue;
                    var p=Vector3.LerpUnclamped(a,b,a.x/(a.x-b.x));
                    if(p.z<.02f||p.y<.55f)continue;
                    if(p.y<low.y)low=p;
                    if(p.y>high.y)high=p;
                }
            }
            if(high.y-low.y<.16f||high.z>low.z+.05f)return;
            var slope=high-low;
            up=slope.normalized;
            length=Mathf.Min(.61f,slope.magnitude*.84f);
            sill=low+up*.03f+Vector3.Cross(Vector3.right,up)*.028f;
        }
    }

    public sealed partial class Homecoming
    {
        internal readonly RainGlass501[] rainGarage501=new RainGlass501[2];
        internal float RainClock501=>town.RoadTime;
        internal void RainGarageWipers501(Cars128Kit kit,in Matrix4x4 pose,int model,uint style,float show){
            kit.RainBlades501(pose,rainGarage501[model],style,show);
        }
    }

    internal sealed partial class Cars128Kit
    {
        internal readonly RainGlass501[] rainFleet501=new RainGlass501[Cars18.Count];
        float rainClock501;
        internal static float RainSweep501(float time,uint style){
            float phase=time/1.32f+(style%103)/103f;
            return .5f-.5f*Mathf.Cos(phase*(2*Mathf.PI));
        }
        internal void RainBlades501(in Matrix4x4 pose,in RainGlass501 glass,uint style,float show){
            if(Valley.Rain<=.14f||glass.length<=0)return;
            float angle=Mathf.Lerp(.08f,1.44f,RainSweep501(rainClock501,style));
            var dir=Vector3.right*Mathf.Cos(angle)+glass.up*Mathf.Sin(angle);
            var across=Vector3.Cross(Vector3.right,glass.up);
            var thickness=pose.MultiplyVector(Vector3.Cross(across,dir))*(.011f*show);
            for(int i=0;i<2;i++){
                var pivot=glass.sill+Vector3.right*((i-1)*glass.length);
                var a=pose.MultiplyPoint3x4(pivot+dir*.035f);
                var b=pose.MultiplyPoint3x4(pivot+dir*glass.length);
                RainBlade501(a,b,thickness);
            }
        }
        void RainBlade501(Vector3 a,Vector3 b,Vector3 thickness){
            // Two faces so the driver can see the same blade as the sidewalk.
            Quad(a-thickness,b-thickness,b+thickness,a+thickness,511.5f,.5f,511.5f,.5f);
            Quad(a+thickness,b+thickness,b-thickness,a-thickness,511.5f,.5f,511.5f,.5f);
        }
    }
}
