using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // GableTour only, after FrontView has settled and captured this row.
        void ExitLensCheck(string[] row){
            string id=row[0];
            Require(testing&&walking&&onFootView&&auditTarget!=null&&
                auditTarget.width==1920&&auditTarget.height==1080&&town.Queued==0,"Exit view unsettled "+id);
            float N(int index)=>float.Parse(row[index],System.Globalization.CultureInfo.InvariantCulture);
            var pos=lens.transform.position;
            var point=new Vector2(pos.x,-pos.z);
            var camera=data.World(new Vector2(N(1),N(2)),N(5));
            var target=data.World(new Vector2(N(3),N(4)),N(7));
            var forward=(target-camera).normalized;
            Require(Vector3.Distance(pos,camera)<.00005f&&Vector3.Distance(lens.transform.forward,forward)<.000005f
                &&Mathf.Abs(lens.fieldOfView-N(6))<.0001f,"Exit view changed "+id);
            Require(town.Tile(point)!=null&&!town.InBuilding(point),"Exit camera inside scenery "+id);
            // Inspect all live cells directly too. A neighboring cell can own
            // a footprint that crosses into the current camera cell.
            int checkedHouses=town.ExitLensObstacles(point);
            Require(checkedHouses>0,"Exit camera footprint conflict "+id);
            Debug.Log(System.FormattableString.Invariant(
                $"AMHERST Exit lens {id} x={point.x:F5} z={point.y:F5} eye={pos.y:F5} target={target.y:F5} fov={lens.fieldOfView:F4} obstacles={checkedHouses} clear=1"));
        }
    }
    public sealed partial class Neighborhood {
        internal int ExitLensObstacles(Vector2 p){
            int n=0;
            foreach(var b in active.Values)
                foreach(var h in b.tile.houses){
                    if(h.Contains(p,.24f,true))return -1;
                    n++;
                }
            return n;
        }
    }
}
