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
    }
}
