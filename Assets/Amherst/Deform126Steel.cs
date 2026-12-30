using System;
using UnityEngine;
using S=Amherst.Deform124Solver;

namespace Amherst
{
    // Dimensions refer to the sheet metal. Mirrors and roof equipment are outside it.
    internal struct Deform126Steel
    {
        internal S.Result bend;
        internal float width,length,height,axle,radius,jamb,latch;
        internal Vector3 lamp;
        internal int flags;
        internal bool deck,trim;
        // The first panel can start as soon as the solver finishes.
        internal void Deform129Finish(S.Result result){
            bend=result;
            flags|=result.parts;
            bend.crack.y=Mathf.Clamp(bend.crack.y,.87f,height-.07f);
            bend.crack.x=Mathf.Clamp(bend.crack.x,-.7f,.7f);
        }
        internal float Hinge=>Math.Max(jamb+.12f,length*.54f);
        internal float Cap=>lamp.y+.16f;
        internal static float Unit(float x)=>Math.Max(0,Math.Min(x,1));
        static float Abs(float v)=>Math.Abs(v);

        // The two slopes meet at a die line. Keep its one-sided derivative for the normal.
        static float Ridge(float d,float run,float rise,ref float slope){
            if(Abs(d)>=run)return 0;
            slope+=(d<0?1:-1)*rise/run;
            return rise*(1-Abs(d)/run);
        }

        internal void Fold(Vector3 p,ref Vector3 shift,ref Vector3 dx,ref Vector3 dy,ref Vector3 dz){
            float x=Abs(p.x),z=Abs(p.z),side=p.x<0?-1:1;
            if((flags&S.Roof126)!=0&&p.y>height-.32f){
                float weight=Unit((p.y-height+.32f)*4)*Unit((1.45f-z)*2);
                float edge=p.z-.12f+p.x*.35f,slope=0;
                float kink=Ridge(edge,.42f,-.024f,ref slope)+Ridge(edge+.38f,.26f,.013f,ref slope);
                // Keep the coarse headliner below the crown as the denser skin folds.
                float inside=Unit((height-p.y-.03f)*12);
                shift.y=Math.Max(-.218f,shift.y+weight*(kink-inside*.049f));
                dz.y+=weight*slope;dx.y+=weight*.35f*slope;
            }
            float load=p.x<0?bend.left:bend.right;
            if(load>.045f&&x>width*.53f){
                Vector3 center=p.x<0?bend.doorL126:bend.doorR126;
                float distance=p.z-center.z;
                float span=Unit((1.02f-Abs(distance))*3.2f)*Unit((x/width-.53f)*4);
                float belt=Unit((p.y-.24f)*4)*Unit((height*.79f-p.y)*4);
                float strength=Unit((load-.045f)*6)*span*belt;
                if(strength>0){
                    float line=p.y-center.y+.24f*distance+.025f;
                    float slope=0;
                    float kink=Ridge(line,.21f,.049f,ref slope)+Ridge(line+.148f,.077f,-.021f,ref slope);
                    // Recessed door skins sit inside the mirror line and miss the outer node.
                    float extra=Unit((width-x)*5)*.07f+.027f;
                    shift.x-=side*strength*(kink+extra);
                    dy.x-=side*strength*slope;dz.x-=side*strength*.24f*slope;
                }
                if((flags&(side<0?S.LeftDoor:S.RightDoor))!=0){
                    // The latch misses its striker. Leave the hinge and sill in place.
                    float reach=Unit((jamb-p.z)/Math.Max(.6f,jamb-latch));
                    float ajar=reach*reach*Unit((p.z-latch+.036f)*25)*Unit((x/width-.57f)*5);
                    shift.x+=side*.078f*ajar*Unit((p.y-.22f)*5)*Unit((height*.9f-p.y)*4);
                    float pillar=Unit((.26f-Abs(p.z-latch))*6)*Unit((p.y-height*.48f)*6);
                    shift.x-=side*pillar*Unit((height-p.y)*4)*.043f;
                }
                if(-side*shift.x>.19f)
                    shift.x=-side*Math.Min(.246f,.19f+(-side*shift.x-.19f)*.54f);
            }
            bool front=p.z>0;
            float end=front?bend.front:bend.rear;
            if(end<.065f||z<length*.36f)return;
            float sign=front?1:-1;
            float at=front?bend.nose126.x:bend.tail126.x;
            float crush=Unit((end-.065f)*2.25f)*Unit((z/length-.36f)*6);
            float across=Unit(1.35f-Abs(p.x-at)*.97f);
            float crown=Unit((p.y-lamp.y+.02f)*6)*Unit((Cap+.45f-p.y)*5);
            float hood=crush*across*crown;
            float run=length-(front?Hinge:length*.67f);
            if(hood>0&&run>.2f){
                float line=z-length+.51f*run-.085f*(p.x-at)+.055f*Abs(p.x-at);
                float slope=0;
                float rise=Ridge(line,.29f,.141f,ref slope)+Ridge(line-.205f,.116f,-.044f,ref slope);
                shift.y+=rise*hood;
                if(front&&end>.48f){
                    float hold=Unit((end-.48f)*3)*crown*Unit((width-x)*5)*.37f;
                    shift.z*=1-hold;dz.z*=1-hold;
                }
                dz.y+=slope*hood*sign;dx.y+=slope*hood*(-.085f+(p.x<at?-.055f:.055f));
                if(!front&&deck&&(flags&S.Lid126)!=0){
                    float lift=Unit((z-length*.66f)*2)*crown*Unit((width-x)*5);
                    shift.y+=.132f*lift;
                    shift.z*=1-.32f*lift;
                    dz.y-=.23f*lift;
                }
            }
            float arch=crush*Unit((x/width-.57f)*3.6f)*Unit((p.y-1.64f*radius)*6)*Unit((Cap+.33f-p.y)*5);
            if(arch>0){
                float line=z-(front?axle:length*.61f)-.44f*(p.y-Cap);
                float slope=0;
                float pleat=Ridge(line,.24f,.074f,ref slope)+Ridge(line-.18f,.11f,-.035f,ref slope);
                shift.x+=side*pleat*arch;dz.x+=side*sign*slope*arch;dy.x-=side*.44f*slope*arch;
            }
            if(z<length-.63f)return;
            float lip=Unit((lamp.y+.14f-p.y)*6)*Unit((z-length+.63f)*3.3f)*crush;
            if(lip<=0)return;
            float rib=p.y-lamp.y+.19f+.12f*Abs(p.x-at);
            float tilt=0;
            float fold=Ridge(rib,.094f,.042f,ref tilt)+Ridge(rib+.11f,.08f,-.031f,ref tilt);
            shift.z+=sign*lip*fold;dy.z+=sign*lip*tilt;dx.z+=sign*lip*tilt*(p.x<at?-.12f:.12f);
            if((flags&(front?S.Front:S.Back))!=0){
                float torn=at<-.025f?-1:1;
                float amount=Unit(.5f+.56f*torn*p.x/width);
                shift.y=Math.Max(.059f-p.y,shift.y-lip*(.019f+.158f*amount));
                shift.z+=sign*lip*amount*.061f;
                dx.y-=torn*lip*.088f/width;
            }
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
        internal bool Bar(Vector3 p){
            return (flags&S.Grille126)!=0&&p.z>length-.315f&&Abs(p.x)<width*.57f
                &&p.y>lamp.y-.34f&&p.y<lamp.y+.071f;
        }
        internal bool Bonnet(Vector3 p,Vector3 n){
            return (flags&S.Hood)!=0&&p.z>Hinge&&Abs(p.x)<width*.78f&&p.y>lamp.y+.048f
                &&p.y<Cap+.35f&&n.y>.49f;
        }
    }
}
