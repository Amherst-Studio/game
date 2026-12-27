using UnityEngine;
using System.Collections.Generic;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Background traffic stays on long through streets and yields locally.
        partial class Neighbor {
            public int type,color;
            public float traveled;
            // Snapshot all lane poses before advancing any car in this tick.
            public Vector2 lane,forward;
            public Overpasses.Deck deck;
            public float startSpeed;
            public Road road;
            public int to,step;
            public Vector2 position;
            public float speed;
            public readonly Streets.Driver driver=new Streets.Driver();
        }
        readonly List<Neighbor> traffic=new List<Neighbor>();
        float coop29CarsKeepUntil;
        void ResetTraffic(){
            if(coop16On)coop29CarsKeepUntil=Valley.Time+2;
            if(!coop16On)traffic.Clear();
            else for(int i=traffic.Count-1;i>=0;i--)
                if(traffic[i].ride14||!Coop29Keeps(traffic[i].lane))traffic.RemoveAt(i);
            town.passing.Clear();
        }
        // Integrate a short length of the actual polyline on either side of
        // the axle. Work relative to the axle for precision far from the origin.
        // At the end of a way extend the last tangent, never guess a turn.
        // Keep the 29-degree Pine Street arc below the .32 m lane-offset
        // cap so the direction of travel remains continuous at the apex.
        const float TrafficReach=6.5f;          // metres of rounding each side of a bend
        static Vector2 TrafficProbe(Vector2[] points,Vector2 p,int target,int step,
                                    Vector2 tangent,ref Vector2 integral){
            Vector2 at=Vector2.zero;
            float left=TrafficReach;
            for(int i=target;i>=0&&i<points.Length&&left>0;i+=step){
                Vector2 delta=(points[i]-p)-at;
                float length=delta.magnitude;
                if(length<.0001f)continue;
                tangent=delta/length;
                float d=Mathf.Min(left,length);
                Vector2 next=at+tangent*d;
                integral+=(at+next)*(.5f*d);
                at=next;left-=d;
            }
            integral+=(at+tangent*(.5f*left))*left;
            return at+tangent*left;
        }
        Vector2 TrafficLane(Neighbor car,Vector2 p,int to,out Vector2 dir){
            Road road=car.road;
            int step=car.step;
            var points=road.points;
            int id=road.id,from=to-step;
            dir=(points[to]-p).normalized;
            // Keep the surveyed Main Street guide, including its turn bays.
            if(WorldData.OnMain(id)){
                var lane=data.LanePoint(id,p,dir);
                dir=(data.LanePoint(id,p+dir*.65f,dir)-data.LanePoint(id,p-dir*.65f,dir)).normalized;
                return lane;
            }
            if(from>=0&&from<points.Length&&step!=0&&
               ((points[to]-p).sqrMagnitude<TrafficReach*TrafficReach||
                (points[from]-p).sqrMagnitude<TrafficReach*TrafficReach)){
                // The derivative of the window average is the chord between
                // its ends. Use that same direction for the lane and body.
                Vector2 integral=Vector2.zero;
                var ahead=TrafficProbe(points,p,to,step,dir,ref integral);
                var behind=TrafficProbe(points,p,from,-step,-dir,ref integral);
                Vector2 chord=ahead-behind;
                if(chord.sqrMagnitude>1){
                    dir=chord.normalized;
                    p+=Vector2.ClampMagnitude(integral/(2*TrafficReach),1.8f);
                }
            }
            var result=data.LanePoint(id,p,dir);
            float slant=0;
            if(data.parking17!=null&&data.parking17.On(id))data.parking17.Delta(id,p,dir,data.RightLane(id,p,dir.x),out slant);
            // Living traffic runs both ways, so split one-lane streets.
            if(Living&&car.offset>0)result+=new Vector2(-dir.y,dir.x)*car.offset;
            // The body follows the slant of the move round parked cars.
            if(slant!=0)dir=(dir+new Vector2(-dir.y,dir.x)*slant).normalized;
            return result;
        }
        // For the moving-average curve, slope at the midpoint is cos(a/2)
        // and the second derivative is sin(a/2)/reach. Apply the actual
        // right-lane offset to this radius. Brake before an inside bend
        // rather than demanding the outside lane's speed through it.
        float CornerLimit(Neighbor car,int node,float approach){
            var points=car.road.points;
            if(node<=0||node>=points.Length-1||approach>24)return float.PositiveInfinity;
            Vector2 a=(points[node]-points[node-car.step]).normalized;
            Vector2 b=(points[node+car.step]-points[node]).normalized;
            float sine=.5f*(a-b).magnitude;
            if(sine<.09f)return float.PositiveInfinity;
            float offset=data.RightLane(car.road.id,car.position,car.forward.x);
            float radius=TrafficReach*(1-sine*sine)/sine-Mathf.Sign(a.x*b.y-a.y*b.x)*offset;
            // 5 m/s² lateral ceiling, 3.4 m/s² braking on the approach.
            return Mathf.Sqrt(5*Mathf.Max(1.5f,radius)+6.8f*Mathf.Max(0,approach));
        }
        float BendLimit(Neighbor car){
            if(WorldData.OnMain(car.road.id))return float.PositiveInfinity;
            var points=car.road.points;
            float limit=CornerLimit(car,car.to,Vector2.Distance(car.position,points[car.to])-TrafficReach);
            int from=car.to-car.step;
            if(from>=0&&from<points.Length&&(points[from]-car.position).sqrMagnitude<TrafficReach*TrafficReach)
                limit=Mathf.Min(limit,CornerLimit(car,from,0));
            return limit;
        }
        // The path of the axle on the lane is longer or shorter than the
        // road axis through a bend. Solve for centreline progress matching
        // one tick of wheel travel.
        float LaneProgress(Neighbor car,Vector2 start,float meters){
            if(meters<.001f||WorldData.OnMain(car.road.id))return meters;
            var points=car.road.points;
            int from=car.to-car.step;
            float reach=TrafficReach+1.5f*meters;
            if(from<0||from>=points.Length||((points[car.to]-car.position).sqrMagnitude>reach*reach&&
               (points[from]-car.position).sqrMagnitude>TrafficReach*TrafficReach))return meters;
            float guess=meters,best=meters,error=float.PositiveInfinity;
            for(int i=0;i<5;i++){
                int to=car.to;
                Vector2 p=car.position;
                float left=guess;
                while(true){
                    Vector2 delta=points[to]-p;
                    float length=delta.magnitude;
                    if(length>left){
                        p+=delta*(left/length);
                        break;
                    }
                    p=points[to];left-=length;to+=car.step;
                    if(to<0||to>=points.Length)return best;
                }
                Vector2 lane=TrafficLane(car,p,to,out _);
                float actual=Vector2.Distance(start,lane);
                float residual=Mathf.Abs(actual-meters);
                if(residual>=error||actual<.0001f)break;
                error=residual;best=guess;
                if(residual<.00015f)break;
                guess=Mathf.Clamp(guess*meters/actual,.65f*meters,1.5f*meters);
            }
            return best;
        }
        // Solve v*t + v²/(2a) <= gap - standOff + u²/(2a) for following
        // speed v, given lead speed u. The 7.25 m centre spacing leaves
        // 2.19 m between the largest 5.06 m fleet envelopes at rest.
        static float QueueSpeed(float gap,float lead){
            const float standOff=7.25f,deceleration=3.4f,lag=.45f*deceleration;
            float headroom=lead*lead+2*deceleration*(gap-standOff);
            float speed=Mathf.Sqrt(lag*lag+Mathf.Max(0,headroom))-lag;
            // Settle once below walking pace instead of creeping forever.
            return speed<.05f?0:speed;
        }
        // Cars step from their guarded Tick hook (TrafficLife.cs). After a fault there the streets are empty.
        void UpdateTraffic(){
            if(Living)return;
            if(trafficLive){trafficLive=false;Valley.CarsOwned=false;Valley.CarCount=0;traffic.Clear();}
            town.passing.Clear();
        }
    }
}
