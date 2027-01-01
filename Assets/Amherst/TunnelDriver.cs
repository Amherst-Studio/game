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
    }
}
