using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // Optional -eastDrive. Keep the original Cherry stop pose. Follow
        // packed 717 clockwise through the fork and stop near 175's driveway.
        Vector2[] EastLoopLine(){
            const int id=717;
            var road=data.roads[id];
            var p=road.points;
            Require(road.name=="Cherry Lane"&&p.Length==126&&p[86]==p[125]&&
                    Vector2.Distance(p[103],new Vector2(701.7f,-1044.6f))<.04f,"Eastbank road");
            var line=new Vector2[39];
            line[0]=data.stops[0].position;
            Require(Vector2.Distance(player,line[0])<.02f&&
                    Mathf.Abs(Angle(heading,data.stops[0].heading))<.01f,"Eastbank original start");
            for(int i=1;i<line.Length;i++){
                // 94..87 → 125 (same as 86) → 124..96. Stop short of
                // the departure so nearest-segment projection stays unique.
                int j=i<=8?95-i:134-i;
                var incoming=p[j]-p[j==125?87:j+1];
                var dir=(incoming.normalized+(p[j-1]-p[j]).normalized).normalized;
                var lane=data.LanePoint(id,p[j],dir);
                line[i]=Vector2.Lerp(p[j],lane,Mathf.SmoothStep(0,1,i/3f));
            }
            return line;
        }
        static readonly Vector2 EastDoor=new Vector2(709.126f,-1021.047f);
        void EastGlance(float along){
            // Follow the doorway briefly, then ease the chase view back.
            // Only the camera yaw input changes. The steering continues to
            // use the actual chassis heading and the measured road.
            float weight=Mathf.SmoothStep(0,1,(along-145)/13)*Mathf.SmoothStep(1,0,(along-175)/15);
            gaze=weight*Mathf.Clamp(Angle(heading,WorldData.Heading(EastDoor-player)),-1.28f,0);
        }
        bool EastInView(float along){
            if(along<155||along>177||speed<6.7f||street.id!=717)return false;
            var p=lens.WorldToViewportPoint(new Vector3(EastDoor.x,data.Height(EastDoor)+1.8f,-EastDoor.y));
            return p.z>0&&p.x>.1f&&p.x<.9f&&p.y>.1f&&p.y<.9f;
        }
    }
}
