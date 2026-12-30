using System;
using UnityEngine;
using S=Amherst.Dent177Solver;

namespace Amherst
{
    // Dimensions refer to the sheet metal. Mirrors and roof equipment are outside it.
    internal struct Dent177Steel
    {
        internal S.Result bend;
        internal float width,length,height,lampY,arch,radius,inner;
        static float Unit(float x)=>Math.Max(0,Math.Min(x,1));
        static float Abs(float v)=>Math.Abs(v);

        static float Dent177Ramp(float t){
            t=Unit(t);
            return t*t*(3-2*t);
        }
        internal float Dent177Corner(bool front)=>Dent177Ramp(Abs(front?bend.nose177.x:bend.tail177.x)/width);
        internal float Dent177Depth(float end,bool front){
            // The outer rails stop early on a corner hit. A center hit loads both rails.
            float corner=front?Dent177Ramp(Abs(bend.nose177.x)/width):0;
            return Math.Min(.46f,end*(1.31f-.68f*Dent177Ramp(end/.25f)+.35f*corner));
        }
        internal Vector3 Dent177Shift(Vector3 p,float edge){
            Vector3 d=default;
            float sign=p.z<0?-1:1;
            bool front=sign>0;
            float end=front?bend.front:bend.rear;
            float x=Abs(p.x),z=Abs(p.z);
            if(end>0){
                float at=front?bend.nose177.x:bend.tail177.x;
                float corner=Dent177Corner(front);
                float across=Abs(p.x-at)/width;
                float depth=Dent177Depth(end,front)*(1-(.22f+.74f*corner)*Dent177Ramp(across*.76f));
                float run=length-z;
                float nearArch=Dent177Ramp((x/width-.49f)*2.1f)*Dent177Ramp((radius*2+.22f-p.y)*3.6f);
                float stop=front?length-arch-radius:.48f;
                float press=Dent177Ramp((1.34f-run)/1.21f);
                press*=1-nearArch*(1-Dent177Ramp((stop-run+.06f)/.55f));
                float belt=Dent177Ramp((p.y-lampY+.22f)/.30f);
                float shoulder=front?corner*Dent177Ramp(1-across)*Dent177Ramp((p.y-lampY+.19f)/.18f):0;
                press+=shoulder*(Dent177Ramp((.77f-run)/.48f)-press);
                // Keep the crests in phase across the hood as triangle sizes change.
                float seam=run-(front?.43f:.38f)+.085f*corner*p.x;
                float coarse=Math.Max(.64f,3.04f*edge);
                float fine=Dent177Ramp((.46f-3.04f*edge)/.19f);
                float wave=Mathf.Lerp(Mathf.Cos(6.283185f*seam/coarse),Mathf.Cos(6.283185f*seam/.46f),fine);
                float envelope=Dent177Ramp((1.29f-run)/.64f)*Dent177Ramp((run+.04f)/.32f);
                float fold=(.16f+.34f*wave)*envelope*Unit(1.28f-.75f*across);
                d.z=-sign*depth*press;
                d.y=depth*(belt*(fold+.11f*corner*press)-.07f*(1-belt)*press);
                // Leave room across the tread, including the inner shoulder.
                if(front&&p.y<radius*2+.08f&&z>arch){
                    float overlap=Dent177Ramp((x-inner+.22f)/.22f)*Dent177Ramp((radius*2+.08f-p.y)*6);
                    float travel=Math.Max(0,z-arch-radius-.045f);
                    d.z+=overlap*Math.Max(0,-d.z-travel);
                }
            }
            float side=p.x<0?-1:1;
            float load=side<0?bend.left:bend.right;
            if(load>0){
                var center=side<0?bend.doorL177:bend.doorR177;
                // Spread the load along the sill so its narrow return lip stays upright.
                float span=Unit(1-Math.Max(0,Abs(p.z-center.z)-.092f)/(.86f+.36f*Dent177Ramp((.64f-p.y)/.29f)));
                float belt=1-.87f*Dent177Ramp((p.y/height-.56f)/.42f);
                // Carry the lining through the full stroke before tapering toward the tunnel.
                float line=p.y-center.y+.31f*Abs(p.z-center.z);
                float halfWave=Math.Max(.19f,1.58f*edge);
                float rib=Dent177Ramp(1-Abs(line-halfWave)/halfWave);
                float crease=Dent177Ramp(1-Abs(line)/halfWave);
                d.x=-side*Math.Min(.15f,load)*Dent177Ramp(x/(width*.68f))*span*belt*(.74f+.55f*crease-1.09f*rib);
                d.y-=.033f*span*Dent177Ramp((p.y/height-.73f)*4)*Unit(load/.21f)*Unit(x/width);
            }
            if(bend.top>0){
                var q=p-bend.dent184Roof;
                float line=Abs(q.z+.36f*q.x);
                float halfWave=Math.Max(.32f,1.6f*edge);
                float bow=Dent177Ramp(1-Abs(line-halfWave)/halfWave);
                float sag=Unit(1-line/.55f)-.42f*bow;
                d.y-=bend.top*Dent177Ramp((p.y/height-.52f)*2.4f)*Unit(1.35f-Abs(q.x)*1.68f)*sag;
            }
            return d;
        }
    }
}
