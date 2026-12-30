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
        internal Vector3 lamp;
        internal int flags;
        // The first panel can start as soon as the solver finishes.
        internal void Deform129Finish(S.Result result){
            bend=result;
            flags|=result.parts;
            bend.crack.y=Mathf.Clamp(bend.crack.y,.87f,height-.07f);
            bend.crack.x=Mathf.Clamp(bend.crack.x,-.7f,.7f);
        }
        internal float Hinge=>Math.Max(jamb+.12f,length*.54f);
        internal float Cap=>lamp.y+.16f;
        static float Unit(float x)=>Math.Max(0,Math.Min(x,1));
        static float Abs(float v)=>Math.Abs(v);

        // Both skins follow one broad profile with zero slope at the center.
        static float Dent151Ramp(float t){
            t=Unit(t);
            return t*t*(3-2*t);
        }
        static float Dent151Bell(float t){
            float u=Math.Max(0,1-t*t);
            return u*u*u;
        }
        internal Vector3 Dent151Shift(Vector3 p){
            Vector3 d=default;
            float sign=p.z<0?-1:1;
            float end=sign>0?bend.front:bend.rear;
            if(end>0){
                float at=sign>0?bend.nose126.x:bend.tail126.x;
                float cross=(p.x-at)/(width*2.35f);
                float depth=Math.Min(.34f,end)*Dent151Bell(cross);
                float run=Abs(p.z)/(length*1.08f);
                float press=depth*Dent151Ramp(run);
                float belt=Dent151Ramp((p.y-lamp.y+.47f)/1.08f);
                // Roll the bumper under the raised crown without detaching the grille.
                d.z=-sign*press*(1-.36f*belt);
                float crest=Dent151Bell((run-.71f-.045f*cross)/.58f);
                d.y=depth*crest*belt*(sign>0?.49f:.31f)-press*(1-belt)*.14f;
            }
            float side=p.x<0?-1:1;
            float load=side<0?bend.left:bend.right;
            if(load>0){
                var center=side<0?bend.doorL126:bend.doorR126;
                float span=Dent151Bell((p.z-center.z)/2.05f);
                float belt=Dent151Bell((p.y-center.y+.09f*(p.z-center.z))/1.72f);
                d.x=-side*Math.Min(.231f,load*1.23f)*Dent151Ramp(Abs(p.x)/width)*span*belt;
            }
            if(bend.top>0)d.y-=Math.Min(.21f,bend.top)*Dent151Ramp(p.y/height)*Dent151Bell(p.z/2.45f);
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
            if((flags&mirror)!=0&&Abs(p.x)>width*.98f&&p.y>height*.60f&&p.y<height*.86f
                &&p.z>jamb-.47f&&p.z<jamb+.1f)return mirror;
            int light=p.x<0?S.DropL126:S.DropR126;
            if((flags&light)!=0&&p.z>lamp.z-.135f&&Abs(p.x)>.27f&&
                (lens||Abs(p.y-lamp.y)<.109f&&Abs(Abs(p.x)-lamp.x)<.205f))return light;
            return 0;
        }
    }
}
