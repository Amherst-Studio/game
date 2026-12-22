using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Only the guided ride uses this trajectory. The map, A* cost,
        // traffic controls, painted centre lines and manual steering all
        // continue to use the original street geometry.
        sealed class GuidedPath
        {
            public readonly List<Vector2> points=new List<Vector2>();
            readonly List<float> angles=new List<float>(),caps=new List<float>();
            readonly List<float> lengths=new List<float>(),tails=new List<float>();
            float initial;
            const float Brake=3.8f;
            public float Speed(int i,float distance)=>Mathf.Sqrt(caps[i]+2*Brake*distance);
            public float Remaining(int i,Vector2 at)=>i==points.Count?0:tails[i]+Vector2.Distance(at,points[i]);
            public float Yaw(int i,float distance){
                float a=i==0?initial:angles[i-1];
                return angles[i]+Angle(angles[i],a)*Mathf.Clamp01(distance/lengths[i]);
            }
            public GuidedPath(Vector2 start,List<Vector2> path){
                // A lane-offset node can coincide with the starting point.
                var p=new List<Vector2>(path.Count+1){start};
                foreach(var v in path)if((v-p[p.Count-1]).sqrMagnitude>.0001f)p.Add(v);
                if(p.Count<2)return;
                // At Cherry Lane heading west into northbound East Pleasant,
                // two surveyed centreline points 2.24 m apart become a 1.2 m
                // dogleg after the right-lane offset. A pair of tangent arcs
                // there forced the driver to pivot inside the car's length.
                // Use one control point for this approach only. Keep all
                // original road nodes, stop targets and destination points.
                for(int i=1;i+2<p.Count;i++){
                    if((p[i]-new Vector2(11,-1629)).sqrMagnitude>6.25f||
                        (p[i+1]-new Vector2(11.4f,-1631.2f)).sqrMagnitude>6.25f||
                        p[i-1].x-p[i].x<7||p[i+1].y-p[i+2].y<7||
                        (p[i+1]-p[i]).sqrMagnitude>4)continue;
                    p[i]=Vector2.Lerp(p[i],p[i+1],.22f);
                    p.RemoveAt(i+1);
                    break;
                }
                initial=Heading(p[1]-start);
                var trim=new float[p.Count];
                for(int i=1;i<p.Count-1;i++){
                    var a=(p[i]-p[i-1]).normalized;var b=(p[i+1]-p[i]).normalized;
                    float bend=Angle(Heading(a),Heading(b)),half=Mathf.Abs(bend)*.5f;
                    if(half<.018f||half>1.43f)continue;
                    // A tangent circle departs from its nearer lane segment
                    // by R*(1-cos(half)) at most. Less room on a right turn.
                    float cut=bend>0?1.08f:2.25f;
                    float radius=Mathf.Min(32,cut/(1-Mathf.Cos(half)));
                    trim[i]=Mathf.Min(6.8f,radius*Mathf.Tan(half));
                }
                // Short blocks share their usable length in proportion to
                // each requested arc, leaving a little straight between them.
                for(int i=1;i<p.Count;i++){
                    float available=.94f*Vector2.Distance(p[i-1],p[i]);
                    float total=trim[i-1]+trim[i];
                    if(total>available){trim[i-1]*=available/total;trim[i]*=available/total;}
                }
                var prev=start;
                void Add(Vector2 q,float yaw,float limitSquared){
                    float d=Vector2.Distance(prev,q);
                    if(d<.0005f)return;
                    points.Add(q);angles.Add(yaw);caps.Add(limitSquared);
                    lengths.Add(d);tails.Add(0);prev=q;
                }
                for(int i=1;i<p.Count-1;i++){
                    var a=(p[i]-p[i-1]).normalized;var b=(p[i+1]-p[i]).normalized;
                    float yaw=Heading(a),bend=Angle(yaw,Heading(b)),d=trim[i];
                    if(d<.03f){
                        Add(p[i],yaw+.5f*bend,Mathf.Abs(bend)>.38f?9:400);
                        continue;
                    }
                    float r=d/Mathf.Tan(Mathf.Abs(bend)*.5f);
                    float cap=Mathf.Max(8.4f,3.65f*r);
                    var enter=p[i]-a*d;var exit=p[i]+b*d;
                    var normal=new Vector2(-a.y,a.x)*(r*Mathf.Sign(bend));
                    Add(enter,yaw,cap);
                    int steps=Mathf.Max(2,Mathf.CeilToInt(Mathf.Abs(bend)/.105f));
                    for(int j=1;j<steps;j++){
                        float turn=bend*j/steps;
                        Add(enter+normal*(1-Mathf.Cos(turn))+a*(r*Mathf.Sin(Mathf.Abs(turn))),yaw+turn,cap);
                    }
                    Add(exit,yaw+bend,cap);
                }
                Add(p[p.Count-1],Heading(p[p.Count-1]-p[p.Count-2]),0);
                // Backward pass on v^2 = u^2 + 2as. Keep the braking
                // distance independent of how finely the arc is sampled.
                for(int i=points.Count-2;i>=0;i--){
                    caps[i]=Mathf.Min(caps[i],caps[i+1]+2*Brake*lengths[i+1]);
                    tails[i]=tails[i+1]+lengths[i+1];
                }
            }
        }
        GuidedPath guidePath;
    }
}
