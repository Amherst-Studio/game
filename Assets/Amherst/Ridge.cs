using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        // 4623. The existing -17 and -30 surface slots already register
        // as walkable. Keep only the 210 asphalt faces of driveway 989.
        static bool RidgeDrive(Vector3 a,Vector3 b,Vector3 c){
            static bool Inside(Vector3 q)=>q.x>=456.95f&&q.x<=490.94f&&q.z>=1351.50f&&q.z<=1365.72f;
            return Inside(a)&&Inside(b)&&Inside(c);
        }
        const float RidgeDatum=-16.74f;
        static readonly Vector2 ridgeU=new Vector2(Mathf.Cos(1.3042073f),Mathf.Sin(1.3042073f));
        static Vector2 RidgeLocal(Vector2 d)=>new Vector2(Vector2.Dot(d,ridgeU),d.y*ridgeU.x-d.x*ridgeU.y);
        static Vector2 RidgeSite(Vector2 p)=>RidgeLocal(p-new Vector2(485.9f,-1345.3f));

        // Use the packed faces at every step center. Ease only the root
        // height change as a foot rolls across the narrow lip of a riser.
        static float RidgeSurface(Vector2 p,float ground,float top){
            if(p.x<477||p.x>502||p.y< -1349||p.y> -1333)return top;
            Vector2 q=RidgeSite(p);
            float u=q.x,v=q.y;
            float Band(float distance,float lower,float higher){
                if(Mathf.Abs(distance)>=.0675f)return top;
                // A missing or unloaded surface must not create a hidden floor.
                if(Mathf.Abs(top-lower)>.002f&&Mathf.Abs(top-higher)>.002f)return top;
                return Mathf.Max(ground,Mathf.Lerp(lower,higher,.5f+distance/.135f));
            }
            if(u>=1.1f&&u<=4.4f&&v>=8&&v<=8.77f){
                if(v>8.54f)return Band(8.7001381f-v,ground+.036f,RidgeDatum+.55f);
                if(v>8.23f)return Band(8.39f-v,RidgeDatum+.55f,RidgeDatum+.683f);
                return Band(8.08f-v,RidgeDatum+.683f,RidgeDatum+.815f);
            }
            if(v< -11.522f||v> -7.8334f)return top;
            if(Mathf.Abs(u-7.98f)<.0675f)return Band(7.98f-u,RidgeDatum+.70f,RidgeDatum+.83f);
            // 7761 and 7764 meet the opposite ends of deck 6032.
            float Flight(float toe,float run,float rise,int count,float crest){
                int j=Mathf.Clamp(Mathf.RoundToInt((u-toe)/run),0,count);
                float d=(u-toe-j*run)*Mathf.Sign(run);
                float higher=RidgeDatum+crest-(count-j)*rise;
                return Band(d,j==0?ground:higher-rise,higher);
            }
            if(u>9.50f&&u<12.47f&&v<= -10.643f)
                return Flight(12.3983562f,-.2350977f,.1780921f,12,.70f);
            if(u>1.58f&&u<3.96f&&v<= -10.6629f+.8535f*Mathf.Max(0,u-2.877f))
                return Flight(1.6486543f,.2030017f,.1762945f,11,.83f);
            return top;
        }

        internal static bool RidgeRail(WorldData.Footprint h){
            if(Mathf.Abs(h.half.y-.049f)>.0001f||h.center.x<496||h.center.x>500||
               h.center.y< -1346||h.center.y> -1334||h.poly.Length!=0)return false;
            var q=RidgeSite(h.center);
            return q.x>1.59f&&q.x<13.83f&&q.y> -11.53f&&q.y< -7.41f;
        }
        // The rear deck is over two metres above grade. When descending,
        // raise the chase camera over the flight behind the walker too.
        // Interpolate the slope here so the eye never bobs over the nosings.
        internal static void RidgeRearAim(Vector2 p,Vector2 cam,float foot,float range,float pitch,
                                          ref Vector3 eye,ref Vector3 aim){
            if(p.x<490||p.x>504||p.y< -1350||p.y> -1331)return;
            var q=RidgeSite(p);
            float weight=Mathf.SmoothStep(0,1,(q.x+1.6f)/2.4f)*Mathf.SmoothStep(0,1,(15.7f-q.x)/1.95f)
                       *Mathf.SmoothStep(0,1,(q.y+14.1f)/2.36f)*Mathf.SmoothStep(0,1,(-q.y-6.9f)/.91f);
            if(weight<=0)return;
            var b=RidgeSite(cam);
            float floor=RidgeDatum+Mathf.Lerp(.83f,.70f,Mathf.SmoothStep(0,1,(b.x-7.78f)/.4f));
            if(b.x<3.882f)floor-=.86845f*(3.882f-b.x);
            if(b.x>9.577f)floor-=.75752f*(b.x-9.577f);
            float above=Mathf.Clamp01((12.46f+b.y)/.93f)*Mathf.Clamp01((-b.y-7.3f)/.59f);
            float lensFloor=Mathf.Lerp(foot,Mathf.Max(foot,floor),above);
            float height=Mathf.Max(eye.y,lensFloor+1.86f+pitch);
            float center=foot+1.08f;
            eye.y=Mathf.Lerp(eye.y,height,weight);
            aim.y=Mathf.Lerp(aim.y,center+(center-height)*2.34f/Mathf.Max(range,1.16f),weight);
        }
        // As on the gallery at 175, use eye height in the recessed entry.
        // On the exposed back stairs the ordinary raised boom stays active.
        internal static bool RidgeEyes(Vector2 p,float deck){
            if(deck<=.23f||p.x<477||p.x>481||p.y< -1343||p.y> -1338)return false;
            var q=RidgeSite(p);
            return q.x>=1.1f&&q.x<=4.4f&&q.y>6.76f&&q.y<8.71f;
        }

        // The projecting bay turns the private path twice. Anticipate the
        // outside corner as the shoulder view rotates towards the garage.
        internal static float RidgeRange(Vector2 pivot,Vector2 back,float range,float maximum){
            if(pivot.x<472||pivot.x>484||pivot.y< -1352||pivot.y> -1340)return maximum;
            var q=RidgeSite(pivot);
            var d=RidgeLocal(back);
            float x=-.708f-q.x,z=8.34f-q.y;
            float along=x*d.x+z*d.y,side=x*d.y-z*d.x;
            if(along<=0||x<=0||d.x<=0||side>=1.45f)return maximum;
            float gap=Mathf.Sqrt(x*x+z*z)-.405f;
            float blend=Mathf.SmoothStep(0,1,(1.45f-side)/1.12f)*Mathf.SmoothStep(0,1,d.x/.52f)*
                        Mathf.SmoothStep(0,1,along/1.04f)*Mathf.SmoothStep(0,1,x/.75f);
            return Mathf.Min(maximum,Mathf.Lerp(range,Mathf.Max(1.22f,gap),blend));
        }
        internal static void RidgeAim(Vector3 feet,float range,ref Vector3 eye,ref Vector3 aim){
            if(range>=3.08f||feet.x<472||feet.x>484||feet.z<1338||feet.z>1352)return;
            var q=RidgeSite(new Vector2(feet.x,-feet.z));
            float k=Mathf.SmoothStep(0,1,(3.08f-range)/1.84f)*
                    Mathf.SmoothStep(0,1,q.y-5.4f)*Mathf.SmoothStep(0,1,11.4f-q.y);
            if(k<=0)return;
            eye.y+=.59f*k;
            var boots=(feet-Vector3.up*.05f-eye).normalized;
            var head=(feet+Vector3.up*1.92f-eye).normalized;
            aim=eye+Vector3.Slerp((aim-eye).normalized,(boots+head).normalized,k);
        }
    }
}
