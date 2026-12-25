using UnityEngine;

namespace Amherst {
    // Under hard braking the drawn body may sit only a little lower on its front wheels than it
    // does at rest, so the arches do not swallow the tyres. Picture only: springs, grip and
    // stopping distance are untouched. -nodivecap switches it off.
    public sealed partial class Homecoming {
        const float Car10Sink=.025f,Car10Axle=2.6f;
        readonly float[] car10Rest={float.NaN,float.NaN};
        float car10Lift,car10Lifted;
        Quaternion Car10Raise=>Quaternion.Euler(-car10Lift,0,0);
        Vector3 Car10Raised(Vector3 p){var rear=new Vector3(0,.37f,-1.05f);return rear+Car10Raise*(p-rear);}
        // wheelAt holds the two front wheels at 0 and 1, read just before the body is leaned.
        void Car10Dive(Transform body){
            car10Lift=0;
            if(Valley.Off("divecap")||!wheelParts[0]||!wheelParts[1])return;
            // How high the front hubs stand in the body: higher than at rest means the nose is down.
            float hub=(car.InverseTransformPoint(wheelAt[0]).y+car.InverseTransformPoint(wheelAt[1]).y)*.5f;
            int which=touring?1:0;
            if(float.IsNaN(car10Rest[which]))car10Rest[which]=hub;
            if(Mathf.Abs(swayAccel)<1.2f)car10Rest[which]=Mathf.Lerp(car10Rest[which],hub,1-Mathf.Exp(-Time.deltaTime*2));
            float over=hub-car10Rest[which]-Car10Sink;
            if(over>0&&swayAccel<0)car10Lift=Mathf.Min(2.2f,Mathf.Atan(over/Car10Axle)*Mathf.Rad2Deg);
            car10Lifted=Mathf.Max(car10Lifted,car10Lift);
        }
    }
}
