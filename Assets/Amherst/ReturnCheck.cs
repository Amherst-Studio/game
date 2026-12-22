using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // A single trip with no camera resets or map jumps. Use the actual
        // graph, including the ring at the end of Sheerman Lane. Force the
        // long way around that ring so the two legs meet without a U-turn.
        IEnumerator ReturnCheck(){
            Require(testing&&auditTarget==null&&QualitySettings.vSyncCount==(paceDisplay?driveSync:1),"normal window");
            mute=true;
            yield return Settle(50);
            Require(lens.pixelWidth==1920&&lens.pixelHeight==1080&&page==0&&!cleanFrame,"HUD and resolution");
            Debug.Log($"AMHERST window departure 1920x1080 HUD=True focused={Application.isFocused}");
            var circle=data.roads[684];
            Require(circle.name=="Sheerman Lane"&&circle.points.Length==56,"Sheerman loop changed");
            var p=circle.points;
            var outStop=data.Pin((p[29]+p[30])*.5f,circle.name);
            outStop.laneStop=true;
            var path=data.Route(player,outStop);
            for(int i=30;i<=50;i++){
                var unit=(p[i+1]-p[i-1]).normalized;
                path.Add(p[i]+new Vector2(-unit.y,unit.x)*data.RightLane(circle.id,p[i]));
            }
            path.AddRange(data.Route((p[50]+p[51])*.5f,0));
            guidePath=new GuidedPath(player,path);
            target=0;next=0;route=guidePath.points;
            remaining=guidePath.Remaining(0,player);
            Debug.Log($"AMHERST Cherry and Emily via Sheerman {remaining:F2} m");
            Require(remaining>1050&&remaining<1650,"return distance");
            ParkPhysics();guide.Reset();cruise=true;speed=0;gaze=0;
            var start=Time.realtimeSinceStartupAsDouble;
            int outside=0,home=0;bool turn=false;
            Vector2 entry=new Vector2(578,-1123);
            StartMetrics();
            while(cruise&&Time.realtimeSinceStartupAsDouble-start<245){
                yield return null;
                if((player-new Vector2(391,-1279)).sqrMagnitude<36)turn=true;
                if((player-entry).sqrMagnitude<81){if(turn)home++;else outside++;}
                Require(town.Tile(player)!=null&&page==0&&!cleanFrame,"missing active tile or HUD");
                Require(lens.pixelWidth==1920&&lens.pixelHeight==1080,"window size changed");
            }
            EndMetrics("trip");
            Require(!cruise&&Near(0,1)&&speed==0&&turn&&home>0&&outside>0,"must drive through the bend twice and stop at home");
            yield return Settle(40);
            Require(town.LiveCount==49&&town.Queued==0,"grid after reversal");
            yield return Shot("arrival");
            Debug.Log($"AMHERST window ride passed 1920x1080 in {Time.realtimeSinceStartupAsDouble-start:F1}s. Bend frames {outside} out and {home} back.");
        }
    }
    public sealed partial class Neighborhood {
        internal int HouseFaces(){
            // Frustum upper bound only. The GPU can reject additional faces.
            int total=0;
            if(cherry.activeSelf)foreach(var mesh in loopMeshes)
                if(GeometryUtility.TestPlanesAABB(planes,mesh.bounds))total+=mesh.vertexCount/3;
            return total;
        }
    }
}
