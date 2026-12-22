using System.Collections.Generic;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        // 4571 sits in a separate Cherry packet. Read the same triangle
        // vertices used on screen, with the world south axis restored.
        readonly List<Vector3> eastFront=new List<Vector3>(840);
        void ReadEastApproach(SurfaceBuffers mesh){
            void Keep(int slot){
                var ids=mesh.groups[slot];
                for(int i=0;i<ids.Count;i++){
                    var p=mesh.vertices[ids[i]];
                    eastFront.Add(new Vector3(p.x,p.y,-p.z));
                }
            }
            Keep(8);   // 1078 asphalt and the four -30 stair caps
            Keep(22);  // private walk 2427
        }
        static readonly Vector2 eastU=new Vector2(Mathf.Cos(2.967129565f),Mathf.Sin(2.967129565f));
        static Vector2 EastLocal(Vector2 d)=>new Vector2(Vector2.Dot(d,eastU),d.y*eastU.x-d.x*eastU.y);
        internal static Vector2 EastLot(Vector2 p)=>EastLocal(p-new Vector2(705.4f,-1016.6f));

        float EastSurface(Vector2 p,float ground,float top){
            if(p.x<688||p.x>716||p.y< -1042||p.y> -1005)return top;
            var q=EastLot(p);
            float u=q.x,v=q.y;
            // A narrow transition centered at each nose preserves the
            // landing, tread centers and graded toe on both flights.
            float Blend(float distance,float lower,float higher){
                if(Mathf.Abs(distance)>=.0675f||
                   Mathf.Abs(top-lower)>.002f&&Mathf.Abs(top-higher)>.002f)return top;
                return Mathf.Max(ground,Mathf.Lerp(lower,higher,.5f+distance/.135f));
            }
            if(Mathf.Abs(u+4.2404314f)<.733f&&v> -10.16f&&v< -8.77f){
                int i=Mathf.Clamp(Mathf.RoundToInt((-v-8.840487f)/.312f),0,4);
                float high=-15.02f-i*.16272797f;
                return Blend(v+8.840487f+i*.312f,i==4?ground:high-.16272797f,high);
            }
            if(u< -5.76f||u>10.27f||v<3.12f||v>22.34f)return top;
            for(int i=0;i<eastFront.Count;i+=3){
                var a=eastFront[i];
                float x=p.x-a.x,z=p.y-a.z;
                if(Mathf.Abs(x)>4||Mathf.Abs(z)>4)continue;
                var b=eastFront[i+1]-a;var c=eastFront[i+2]-a;
                float d=b.x*c.z-b.z*c.x;
                if(Mathf.Abs(d)<1e-8f)continue;
                float s=(x*c.z-z*c.x)/d,t=(z*b.x-x*b.z)/d;
                if(s>=-.0001f&&t>=-.0001f&&s+t<=1.0001f)
                    top=Mathf.Max(top,a.y+s*b.y+t*c.y);
            }
            if(Mathf.Abs(u+4.4412482f)>.66f||v<4.10f||v>4.97f)return top;
            if(v>4.777f)return Blend(4.897f-v,ground+.036f,-15.485f);
            if(v>4.537f)return Blend(4.657f-v,-15.485f,-15.354f);
            if(v>4.297f)return Blend(4.417f-v,-15.354f,-15.222f);
            return Blend(4.177f-v,-15.222f,-15.09f);
        }

        // Anticipate the two outside corners that the shoulder camera
        // passes when turning at 1078. Preserve the hard collision limit.
        internal static float EastRange(Vector2 player,Vector2 back,float range,float maximum){
            if(player.x<693||player.x>705||player.y< -1027||player.y> -1016)return maximum;
            var q=EastLot(player);
            var d=EastLocal(back);
            float Limit(float x,float z){
                float along=x*d.x+z*d.y;
                if(along<=0)return range;
                float dist=Mathf.Sqrt(x*x+z*z);
                if(dist>=range+.08f)return range;
                float side=Mathf.Abs(x*d.y-z*d.x);
                float weight=Mathf.SmoothStep(0,1,(1.13f-side)/.99f)*
                             Mathf.SmoothStep(0,1,along/1.5f);
                return Mathf.Lerp(range,Mathf.Max(1.91f,dist-.08f),weight);
            }
            // Local plan corners expanded by the same .33 m gap as CameraRange.
            float parked=q.y<8.0517f?Limit(5.4687f-q.x,8.0517f-q.y):range;
            float garage=Limit(2.6693f-q.x,4.0624f-q.y);
            return Mathf.Min(maximum,Mathf.Min(parked,garage));
        }
        internal static void EastAim(Vector3 feet,float range,ref Vector3 eye,ref Vector3 aim){
            if(range>=3.1f||feet.x<693||feet.x>705||feet.z<1016||feet.z>1027)return;
            var q=EastLot(new Vector2(feet.x,-feet.z));
            float k=Mathf.SmoothStep(0,1,(3.10f-range)/1.20f)*
                    Mathf.SmoothStep(0,1,q.y-3.15f)*Mathf.SmoothStep(0,1,10-q.y);
            eye.y+=.44f*k;
            var back=new Vector3(eye.x-feet.x,0,eye.z-feet.z).normalized;
            var boots=(feet+back*.44f-Vector3.up*.06f-eye).normalized;
            var head=(feet+Vector3.up*1.92f-eye).normalized;
            aim=eye+Vector3.Slerp((aim-eye).normalized,(boots+head).normalized,k);
        }
    }

    public sealed partial class Homecoming {
        // The .445 m upper landing leaves no space between the door and
        // the traveler for an exterior camera on descent. Switch once on
        // entry, then leave enough room to turn clear of the post on exit.
        bool onEastStoop;
        bool EastEyes(Vector2 p){
            if(p.x<707||p.x>712||p.y< -1025||p.y> -1019)return onEastStoop=false;
            var q=Neighborhood.EastLot(p);
            float dx=Mathf.Abs(q.x+4.4412482f);
            return onEastStoop=q.y>=3.7f&&(onEastStoop?dx<1.03f&&q.y<5.76f:dx<.66f&&q.y<4.77f);
        }
    }
}
