using UnityEngine;
namespace Amherst {
    public sealed partial class Homecoming {
        // Optional -ridgeDrive with -wheelReplay or -manualRide. The house
        // number is unknown. 63 is the site key, not a civic address.
        Vector2[] RidgeLane(){
            const int id=717;
            var road=data.roads[id];
            var p=road.points;
            Require(road.name=="Cherry Lane"&&p.Length==126&&
                    Vector2.Distance(p[71],new Vector2(459.732f,-1334.254f))<.04f,"Ridge turn");
            var line=new Vector2[16];
            for(int i=0;i<line.Length;i++){
                int j=75-i;
                var dir=((p[j-1]-p[j]).normalized+(p[j]-p[j+1]).normalized).normalized;
                line[i]=data.LanePoint(id,p[j],dir);
            }
            return line;
        }
        // Mirror a driver's rightward camera glance. No changes to steering,
        // position, speed, lens or exposure. The existing chase camera eases.
        void RidgeGlance(float along){
            float weight=Mathf.SmoothStep(0,1,(along-32)/23)*Mathf.SmoothStep(1,0,(along-81)/19);
            float turn=Angle(heading,WorldData.Heading(new Vector2(478.573f,-1340.472f)-player));
            if(turn<0)turn+=2*Mathf.PI;
            gaze=Mathf.Min(1.55f,turn)*weight;
        }
        bool RidgeInView(){
            if(player.y> -1330||player.y< -1350||speed<8||street.id!=717)return false;
            var target=new Vector2(478.573f,-1340.472f);
            var projected=lens.WorldToViewportPoint(new Vector3(target.x,data.Height(target)+2.1f,-target.y));
            return projected.z>0&&projected.x>.08f&&projected.x<.92f&&projected.y>.1f&&projected.y<.9f;
        }
    }
}
