using System;
using UnityEngine;
using S=Amherst.Deform124Solver;

namespace Amherst
{
    // Dimensions refer to the sheet metal. Mirrors and roof equipment are outside it.
    internal struct Deform126Steel
    {
        internal S.Result bend;
        internal float width,length,height,jamb,latch;
        internal Vector3 lamp,dent152Tail;
        internal float dent152Axle,dent152Radius,dent156InnerTread;
        internal int flags;
        internal bool dent214Sport;
        // The first panel can start as soon as the solver finishes.
        internal void Deform129Finish(S.Result result){
            bend=result;
            flags|=result.parts;
            if(bend.front>.45f){
                flags|=S.Glass;
                bend.crack=new Vector3(bend.nose126.x,Math.Min(height*.76f,Cap+.27f),jamb);
            }
            bend.crack.y=Mathf.Clamp(bend.crack.y,.87f,height-.07f);
            bend.crack.x=Mathf.Clamp(bend.crack.x,-.7f,.7f);
        }
        internal float Hinge=>Math.Max(jamb+.12f,length*.54f);
        internal float Cap=>lamp.y+.16f;
        static float Unit(float x)=>Math.Max(0,Math.Min(x,1));
        static float Abs(float v)=>Math.Abs(v);

        static float Dent152Ramp(float t){
            t=Unit(t);
            return t*t*(3-2*t);
        }
        internal float Dent152Corner(bool front)=>Dent152Ramp(Abs(front?bend.nose126.x:bend.tail126.x)/width);
        internal float Dent152Depth(float end,bool front){
            // The outer rails stop early on a corner hit. A center hit loads both rails.
            float corner=front?Dent152Ramp(Abs(bend.nose126.x)/width):0;
            return Math.Min(.46f,end*(1.31f-.68f*Dent152Ramp(end/.25f)+.35f*corner));
        }
        internal Vector3 Dent152Shift(Vector3 p,float dent208Edge=0){
            Vector3 d=default;
            float sign=p.z<0?-1:1;
            bool front=sign>0;
            float end=front?bend.front:bend.rear;
            float x=Abs(p.x),z=Abs(p.z);
            if(end>0){
                float at=front?bend.nose126.x:bend.tail126.x;
                float corner=Dent152Corner(front);
                float across=Abs(p.x-at)/width;
                float depth=Dent152Depth(end,front)*(1-(.22f+.74f*corner)*Dent152Ramp(across*.76f));
                float run=length-z;
                float arch=Dent152Ramp((x/width-.49f)*2.1f)*Dent152Ramp((dent152Radius*2+.22f-p.y)*3.6f);
                float stop=front?length-dent152Axle-dent152Radius:.48f;
                float press=Dent152Ramp((1.34f-run)/1.21f);
                press*=1-arch*(1-Dent152Ramp((stop-run+.06f)/.55f));
                float belt=Dent152Ramp((p.y-lamp.y+.18f)/.49f);
                float shoulder=front?corner*Dent152Ramp(1-across)*Dent152Ramp((p.y-lamp.y+.19f)/.18f):0;
                press+=shoulder*(Dent152Ramp((.77f-run)/.48f)-press);
                // A diagonal ridge runs out into a shorter return fold behind the lamps.
                float seam=run-(front?.59f:.48f)+.12f*x/width+.13f*corner*p.x;
                // A long diagonal must not push the return fold past the bumper.
                float halfWave=Math.Min(.21f,Math.Max(.145f,.8f*dent208Edge));
                float ridge=Unit(1-Abs(seam)/.44f);
                float returnFold=Unit(1-Abs(seam+.27f)/halfWave);
                float crown=(.51f-.15f*Dent152Ramp(x/width))*ridge;
                d.z=-sign*depth*press*(1-.16f*belt);
                d.y=depth*(belt*(crown-.115f*returnFold+.11f*corner*press)-.09f*(1-belt)*press);
                d.y+=depth*shoulder*(.32f*ridge-.22f*returnFold);
                // Leave room across the tread, including the inner shoulder.
                if(front&&p.y<dent152Radius*2+.08f&&z>dent152Axle){
                    float overlap=Dent152Ramp((x-dent156InnerTread+.22f)/.22f)*Dent152Ramp((dent152Radius*2+.08f-p.y)*6);
                    float travel=Math.Max(0,z-dent152Axle-dent152Radius-.045f);
                    // A hard stop flattens adjacent ribs onto one plane. Compress the rail along its length.
                    float span157=Math.Max(.01f,stop-.045f);
                    float crush157=Math.Min(depth,.55f*span157)*Unit(travel/span157);
                    float load157=Dent152Ramp((depth-.23f)/.17f)*(1-corner);
                    float limited=Math.Min(-d.z,travel);
                    d.z+=overlap*(-d.z-limited+(limited-crush157)*load157);
                }
            }
            float side=p.x<0?-1:1;
            float load=side<0?bend.left:bend.right;
            if(load>0){
                var center=side<0?bend.doorL126:bend.doorR126;
                // Spread the load along the sill so its narrow return lip stays upright.
                float span=Unit(1-Math.Max(0,Abs(p.z-center.z)-.092f)/(.86f+.36f*Dent152Ramp((.64f-p.y)/.29f)));
                float belt=1-.87f*Dent152Ramp((p.y/height-.56f)/.42f);
                // Carry the lining through the full stroke before tapering toward the tunnel.
                d.x=-side*Math.Min(.246f,load*1.12f)*Dent152Ramp(x/(width*.68f))*span*belt;
                d.y-=.033f*span*Dent152Ramp((p.y/height-.73f)*4)*Unit(load/.21f)*Unit(x/width);
            }
            if(bend.top>0)d.y-=Math.Min(.21f,bend.top)*Dent152Ramp(p.y/height)*Dent152Ramp(1-z/2.45f);
            return d;
        }

        internal bool Gone(Vector3 p,Vector3 n){
            if(p.y<height*.45f||Abs(p.z)>length*.88f||p.z>length-.34f&&p.y<lamp.y+.18f)return false;
            if((flags&S.Roof126)!=0)return true;
            if((flags&(p.x<0?S.LeftDoor:S.RightDoor))==0)return false;
            return Abs(p.x)>width*.52f&&Abs(n.x)>.62f&&p.z<jamb+.1f&&p.z>latch-.035f;
        }
        internal int Tear(Vector3 p,bool lens){
            int mirror=p.x<0?S.LeftMirror:S.RightMirror;
            if((flags&mirror)!=0&&Abs(p.x)>width*.98f&&p.y>height*.50f&&p.y<height*.86f
                &&p.z>jamb-.55f&&p.z<jamb+.1f)return mirror;
            int light=p.x<0?S.DropL126:S.DropR126;
            if((flags&light)!=0&&p.z>lamp.z-.135f&&Abs(p.x)>.27f&&
                (lens||Abs(p.y-lamp.y)<.109f&&Abs(Abs(p.x)-lamp.x)<.205f))return light;
            return 0;
        }
    }
}
