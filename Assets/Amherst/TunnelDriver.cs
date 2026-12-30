using UnityEngine;
using Level = Amherst.BoltwoodSupport.Level;
using SitePose = Amherst.BoltwoodSupport.Pose;

namespace Amherst {
    public sealed partial class Homecoming {
        // Map coordinates alone cannot distinguish an upper road, either
        // tunnel at the crossing, or a parked car on a different level.
        static int InteriorLayer(Level level)=>level==Level.EastTunnel?-3:level==Level.SouthTunnel?-4:BoltwoodLayer;
        static Level TunnelLevel(int layer)=>layer==-3?Level.EastTunnel:layer==-4?Level.SouthTunnel:Level.Invalid;
        int parkedInterior;
        bool boltwoodParked {
            get=>parkedInterior<0;
            set=>parkedInterior=value?InteriorLayer(boltwoodPose.Surface):0;
        }
        int CarInterior=>walking?parkedInterior:InteriorLayer(boltwoodPose.Surface);
        void RestoreParked(int layer)=>parkedInterior=layer==BoltwoodLayer||TunnelLevel(layer)!=Level.Invalid?layer:0;

        bool InteriorAt(Vector2 p,int layer,out SitePose pose){
            if(data.tunnels!=null&&WorldData.Cell(p)==ServiceTunnels.Cell){
                var bore=data.tunnels.For(TunnelLevel(layer))??data.tunnels.Mouth(p);
                if(bore!=null&&bore.Inside(p)){pose=bore.At(p);return true;}
            }
            pose=default;
            return data.boltwood!=null&&data.boltwood.Sample(p,layer==BoltwoodLayer,out pose);
        }
        bool CarSite(Vector2 p,out SitePose pose)=>InteriorAt(p,BoltwoodCarBelow?CarInterior:0,out pose);

        bool TunnelStep(Vector2 p,ServiceTunnels.Bore bore,bool entering,out SitePose next){
            next=default;
            // Only the exposed approach joins the ordinary surface. In
            // particular, a walker cannot drop from the roof into a bore.
            if(entering){
                if(bore.Along(player)>=bore.lip||!bore.Opening(p))return false;
                if(!bore.Opening(player)&&bore.Along(player)>=bore.start)return false;
            }else if(bore.Along(p)<bore.start)return true;
            if(!bore.Inside(p))return false;
            next=bore.At(p);
            return true;
        }

        void TunnelCamera(ServiceTunnels.Bore bore,ref Vector3 eye,ref Vector3 aim){
            // The normal outdoor chase calculation clamps to hill height.
            // Follow the same view direction but shorten at the first panel.
            var delta=new Vector2(eye.x,-eye.z)-player;
            float length=delta.magnitude;
            Vector2 at=player;
            for(float d=0;d<length;){
                d=Mathf.Min(length,d+.15f);
                var p=player+delta*(d/length);
                if(bore.Along(p)>=bore.start&&!bore.Inside(p,.23f))break;
                at=p;
            }
            float baseY=bore.Along(at)<bore.start?data.Height(at):bore.Height(at);
            float lift=walking?StrollLift33*PlayerSize:hood?1.32f:ChaseLift33(2.18f+view19Speed*.018f);
            eye=new Vector3(at.x,baseY+Mathf.Clamp(lift+pitch,.65f,ServiceTunnels.Clear-.38f),-at.y);
            aim.y=bore.Height(player)+(walking?1.35f:.95f);
        }
    }
}
