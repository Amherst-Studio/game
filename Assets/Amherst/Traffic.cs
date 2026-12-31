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
        void ResetTraffic(){
            if(!coop16On)traffic.Clear();
            else for(int i=traffic.Count-1;i>=0;i--)
                if(traffic[i].ride14||!Coop29Keeps(traffic[i].lane))traffic.RemoveAt(i);
            town.passing.Clear();
            town.KerbClear316();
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
        struct Layout71 {
            internal int count71;
            internal float outer71,pitch71;
        }
        Layout71[] lanes71;
        Layout71 LayoutFor71(Road road){
            int id=road.id;
            bool divided=data.controls.direction[id]!=0;
            int count=data.controls.lanes[id];
            // An odd center lane isn't a through lane. Keep the surveyed turn bays.
            if(!divided)count/=2;
            if(count<2||WorldData.OnMain(id)||id==Aprons.Jeffrey||id==2191||id==2807||id==696||
                id==2798||id==809||id==808||id==2799||id==3438||
                road.name=="Boltwood Avenue"&&road.points[0].y<1590)return default;
            float width=road.widths==null?2*WorldData.HalfWidths[road.type]:float.MaxValue;
            if(road.widths!=null)foreach(float w in road.widths)width=Mathf.Min(width,w);
            float room=divided?width:width*.5f;
            count=Mathf.Min(count,Mathf.FloorToInt(room/2.7f));
            if(count<2)return divided?new Layout71{count71=1}:default;
            float pitch=Mathf.Min(3.5f,room/count);
            return new Layout71{count71=count,pitch71=pitch,outer71=(divided?(count-1)*.5f:count-.5f)*pitch};
        }
        float ExitShift71(Neighbor c,Road road){
            var l=lanes71[road.id];
            if(l.count71<2||c.turnKind==2)return 0;
            float inner=(l.count71-1)*l.pitch71;
            return c.turnKind==1?inner:Mathf.Min(inner,c.shift71);
        }
        float ExitSide71(Neighbor c,Road road,Vector2 p,float east){
            var l=lanes71[road.id];
            return l.count71>0?l.outer71-ExitShift71(c,road):data.RightLane(road.id,p,east)+SideOffset(road);
        }
        void FinishLane71(Neighbor c){
            c.target71=c.shift71=ExitShift71(c,c.exit);
            c.drift71=c.rate71=c.review71=0;
            c.manners22.laneSignal71=0;
        }
        // Check both the gap and where the other drivers are merging.
        bool ClearLane71(Neighbor c,float shift,bool opposing){
            var f=c.forward;
            var right=new Vector2(-f.y,f.x);
            var dest=c.lane+right*(c.shift71-shift-c.drift71);
            for(int i=0;i<traffic.Count;i++){
                var o=traffic[i];
                if(o==c||o.deck!=c.deck)continue;
                var d=o.lane-dest;
                float along=Vector2.Dot(d,f);
                float closing=c.speed-o.speed*Vector2.Dot(o.forward,f);
                if(along< -10+Mathf.Min(0,closing)*2||along>(opposing?175:15+Mathf.Max(0,closing)*2))continue;
                float side=Vector2.Dot(d,right);
                if(Mathf.Abs(side)<2.48f||Mathf.Abs(side+(o.shift71-o.target71)*Vector2.Dot(o.forward,f))<2.48f)return false;
            }
            for(int i=0;i<=3;i++){
                var p=dest+f*(i*7);
                if(Obstacle22(c,p,f)||ParkedHitsCar(p,f,BodyLength(c),BodyWidth(c)))return false;
            }
            return true;
        }
        void PickLane71(Neighbor c,Layout71 l){
            bool opposing=l.count71<2;
            if(opposing&&(!c.manners22.reckless71||data.controls.direction[c.road.id]!=0||
                data.controls.lanes[c.road.id]!=2||c.road.type<3))return;
            float pitch=opposing?2*data.RightLane(c.road.id,c.position,c.forward.x):l.pitch71;
            if(pitch<2.7f)return;
            float left=opposing?pitch:(l.count71-1)*pitch;
            bool turn=c.planned&&c.turnKind==1&&c.exit!=null&&!opposing;
            float want=Mathf.Max(0,c.target71-pitch);
            if(turn)want=Mathf.Min(left,c.target71+pitch);
            else if(!c.planned&&c.target71<left-.1f){
                for(int i=0;i<traffic.Count;i++){
                    var o=traffic[i];
                    if(o==c||o.deck!=c.deck||o.speed<1||o.speed+1>c.speed||Vector2.Dot(o.forward,c.forward)<.96f)continue;
                    var d=o.lane-c.lane;
                    float distance=Vector2.Dot(d,c.forward);
                    if(distance<13||distance>35||Mathf.Abs(d.x*c.forward.y-d.y*c.forward.x)>1.4f)continue;
                    if(opposing){
                        // Don't borrow the other side without sight of the whole pass.
                        var end=c.road.points[c.to]-c.position;
                        if(o.speed>5||c.speed<10||Vector2.Dot(end,c.forward)<160||
                            !FreeLeft22(c,o.uid,-pitch,65))return;
                    }
                    want=Mathf.Min(left,c.target71+pitch);
                    break;
                }
            }
            if(Mathf.Abs(want-c.target71)>.1f&&ClearLane71(c,want,opposing&&want>0))c.target71=want;
        }
#if AMHERST_TESTS
        // 1: every driver on a parked street wants the most sway toward the parked cars. 2: and is let.
        readonly int sway17=Valley.Has("-sway17Free")?2:Valley.Has("-sway17")?1:0;
#endif
        void LaneStep71(Neighbor c,float meters,float dt){
            if(c.curving||c.duty22!=Duty22.None||c.bus30Leg>=0||WorldData.OnMain(c.road.id))return;
            if(meters<=0||c.manners22.move!=Move22.Lane)return;
            if(c.meeting.shoulder92>0){
                // Let the wheels follow the same arc as the driver backing opposite us.
                c.drift71=Mathf.MoveTowards(c.drift71,c.meeting.shoulder92,meters*.45f);
                return;
            }
            var l=lanes71[c.road.id];
            if((c.review71-=dt)<=0){
                c.review71=.32f+.17f*Valley.Hash01(c.uid,725);
                if(Mathf.Abs(c.shift71-c.target71)<.08f&&c.speed>3&&(!c.planned||ToNode(c)>18))
                    PickLane71(c,l);
            }
            float delta=c.target71-c.shift71;
            c.manners22.laneSignal71=Mathf.Abs(delta)<.08f?0:delta>0?1:2;
            float rate=Mathf.Clamp(delta*2,-1.55f,1.55f);
            c.rate71=Mathf.MoveTowards(c.rate71,rate,dt*2.6f);
            float next=Mathf.MoveTowards(c.shift71,c.target71,Mathf.Min(meters*.19f,Mathf.Abs(c.rate71)*dt));
            float wander=0;
            if((!c.planned||c.planDistance>28)&&c.offset==0&&c.speed>3&&data.controls.lanes[c.road.id]>=2){
                float phase=c.uid*1.37f+trafficClock*(.51f+.38f*Valley.Hash01(c.uid,721));
                float wave=Mathf.Sin(phase);
                if(c.uid%11==0)wave=2*Mathf.Clamp01(Mathf.Repeat(phase,5.4f)/5)-1;
                wander=wave*Mathf.Lerp(.1f,.25f,Valley.Hash01(c.uid,722))+.12f*(Valley.Hash01(c.uid,723)-.5f);
                var nextDir=(c.road.points[c.to]-c.position).normalized;
                wander*=Mathf.Clamp01(1-5*(nextDir-c.forward).magnitude);
            }
            var parked17=data.parking17?.Of(c.road.id);
            if(parked17!=null){
                // A row of parked cars leaves about a third of a meter: sway only away from it.
                int row=parked17.side*c.step;
#if AMHERST_TESTS
                if(sway17>0)wander=.31f*row;
                if(sway17<2)
#endif
                if(wander*row>0)wander=0;
            }
            float drift=Mathf.MoveTowards(c.drift71,wander,Mathf.Min(meters*.06f,dt*(c.uid%11==0?.85f:.23f)));
            if(Mathf.Abs(delta)>.08f&&Obstacle22(c,c.lane+new Vector2(-c.forward.y,c.forward.x)*(c.shift71-next+drift-c.drift71),c.forward))return;
            c.shift71=next;c.drift71=drift;
        }
        // Cache nearby opposing segments once. Long segments can meet between vertices.
        List<RoadLink>[] opposite99;
        void IndexOpposite99(){
            opposite99=new List<RoadLink>[data.roads.Length];
            var cells=new Dictionary<Vector2Int,List<RoadLink>>();
            foreach(var r in data.roads)if(r.type>=1&&data.controls.direction[r.id]!=0)
            for(int i=1;i<r.points.Length;i++){
                var p=r.points[i-1];var q=r.points[i];
                var f=(q-p).normalized*data.controls.direction[r.id];
                float half=Mathf.Max(HalfRoad(r,i,0),HalfRoad(r,i,1));
                var low=Cell(Vector2.Min(p,q)-Vector2.one*half);
                var high=Cell(Vector2.Max(p,q)+Vector2.one*half);
                for(int u=low.x;u<=high.x;u++)for(int v=low.y;v<=high.y;v++){
                    var key=new Vector2Int(u,v);
                    if(!cells.TryGetValue(key,out var segments))cells.Add(key,segments=new List<RoadLink>());
                    var a=new RoadLink{road=r.id,index=i};
                    foreach(var b in segments){
                        if(b.road==a.road)continue;
                        var other=data.roads[b.road];
                        var x=other.points[b.index-1];var y=other.points[b.index];
                        float reach=half+Mathf.Max(HalfRoad(other,b.index,0),HalfRoad(other,b.index,1));
                        if(Mathf.Min(x.x,y.x)>Mathf.Max(p.x,q.x)+reach||Mathf.Max(x.x,y.x)<Mathf.Min(p.x,q.x)-reach||
                           Mathf.Min(x.y,y.y)>Mathf.Max(p.y,q.y)+reach||Mathf.Max(x.y,y.y)<Mathf.Min(p.y,q.y)-reach||
                           Vector2.Dot(f,(y-x).normalized*data.controls.direction[b.road])>-.8f)continue;
                        var list=opposite99[a.road]??=new List<RoadLink>();
                        if(!list.Contains(b))list.Add(b);
                        list=opposite99[b.road]??=new List<RoadLink>();
                        if(!list.Contains(a))list.Add(a);
                    }
                    segments.Add(a);
                }
            }
        }
        static float Right99(float side,float half,float width,float overlap){
            float room=Mathf.Max(0,half-width*.5f-.15f);
            float target=Mathf.Min(room,half*.5f);
            return Mathf.Clamp(Mathf.SmoothStep(side,Mathf.Max(side,target),overlap),-room,room);
        }
        float Split99(Road road,int to,int step,Vector2 p,Vector2 dir,float side,float width){
            var list=opposite99?[road.id];
            if(list==null)return side;
            int i=Mathf.Max(to,to-step);
            if(i<1||i>=road.points.Length)return side;
            var start=road.points[i-1];var axis=road.points[i]-start;
            float half=HalfRoad(road,i,Vector2.Dot(p-start,axis)/Mathf.Max(.001f,axis.sqrMagnitude));
            float overlap=0;
            foreach(var link in list){
                var other=data.roads[link.road];
                var x=other.points[link.index-1];var d=other.points[link.index]-x;
                if(Vector2.Dot(dir,d.normalized*data.controls.direction[link.road])>-.8f)continue;
                float t=Mathf.Clamp01(Vector2.Dot(p-x,d)/Mathf.Max(.001f,d.sqrMagnitude));
                float span=half+HalfRoad(other,link.index,t);
                overlap=Mathf.Max(overlap,1-Vector2.Distance(p,x+d*t)/span);
            }
            return overlap>0?Right99(side,half,width,overlap):side;
        }
        Vector2 TrafficLane(Neighbor car,Vector2 p,int to,out Vector2 dir){
            Road road=car.road;
            int step=car.step;
            var points=road.points;
            int id=road.id,from=to-step;
            var center=p;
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
            var layout=lanes71==null?default:lanes71[id];
            var right=new Vector2(-dir.y,dir.x);
            var result=layout.count71>0?p+right*layout.outer71:data.LanePoint(id,p,dir);
            result+=right*(car.drift71-car.shift71);
            if(opposite99?[id]!=null){
                // Include bend smoothing in the curb clearance.
                float side=Vector2.Dot(result-center,right);
                result+=right*(Split99(road,to,step,center,dir,side,BodyWidth(car))-side);
            }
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
            float offset=Vector2.Dot(car.lane-car.position,new Vector2(-car.forward.y,car.forward.x));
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
        const float QueueStand92=7.25f;
        static float QueueSpeed(float gap,float lead){
            const float deceleration=3.4f,lag=.45f*deceleration;
            float headroom=lead*lead+2*deceleration*(gap-QueueStand92);
            float speed=Mathf.Sqrt(lag*lag+Mathf.Max(0,headroom))-lag;
            // Settle once below walking pace instead of creeping forever.
            return speed<.05f?0:speed;
        }
        // Cars step from their guarded Tick hook (TrafficLife.cs). After a fault there the streets are empty.
        void UpdateTraffic(){
            if(Living)return;
            if(trafficLive){trafficLive=false;Valley.CarsOwned=false;Valley.CarCount=0;traffic.Clear();}
            town.passing.Clear();
            town.KerbClear316();
        }
    }
}
