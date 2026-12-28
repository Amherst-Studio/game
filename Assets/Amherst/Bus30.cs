using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Only the host dispatches. The traffic packet already carries uid, bus
        // role, open doors, road and position. No extra network clock or vehicle.
        const float Bus30Period=12; // 48 real minutes per game day
        sealed class Bus30Call
        {
            internal readonly int road,from,pole;
            internal readonly float along;
            internal readonly string name;
            internal Vector2 point,wait,forward;
            internal int leg;
            internal float due;
            internal Bus30Call(string name,int road,int from,float along,int pole=-1){
                this.road=road;this.from=from;this.along=along;this.pole=pole;this.name=name;
            }
        }
        // The two outer districts have no Transit parcel. Use the right curb
        // there. All other waiting positions are the actual survey poles.
        readonly Bus30Call[] bus30Calls={
            new Bus30Call("North Pleasant",2118,21,1.87f,39),
            new Bus30Call("Campus South",2025,39,1.35f,30),
            new Bus30Call("Campus Center",2025,14,40.83f,21),
            new Bus30Call("Fairfield",2340,15,.46f,3),
            new Bus30Call("North Amherst",2524,5,61.58f),
            new Bus30Call("Fairfield South",2340,8,13.3f,2),
            new Bus30Call("Governors",199,0,25.52f,9),
            new Bus30Call("Commonwealth",3483,1,16.2f,25),
            new Bus30Call("Stadium",5190,3,12.11f,32),
            new Bus30Call("University Drive",4049,2,8.44f,44),
            new Bus30Call("Amity West",4905,2,16.15f,75),
            new Bus30Call("Mall Westbound",117,4,8.24f),
            new Bus30Call("Hadley Mall",3482,8,17.85f),
            new Bus30Call("Northampton Rd",557,0,2.18f,73),
            new Bus30Call("Amity Street",4879,5,8.39f,77),
            new Bus30Call("Downtown",4879,14,31.16f,78)
        };
        bool bus30Ready;
        float bus30Poll;
        partial class Neighbor { public int bus30Leg=-1,bus30Next; }
        static int Bus30Step(int leg)=>Bus30Ways[leg].through>Bus30Ways[leg].from?1:-1;
        int Bus30Next(int index)=>(index+1)%bus30Calls.Length;
        void Bus30Start(){
            bus30Ready=false;
            if(lifeStops.Count==0)town.LifeStopList(lifeStops);
            for(int i=0;i<Bus30Ways.Length;i++){
                var w=Bus30Ways[i];var next=Bus30Ways[(i+1)%Bus30Ways.Length];
                if(w.road>=data.roads.Length||next.road>=data.roads.Length||
                   data.controls.direction[w.road]==-Bus30Step(i))return;
                var a=data.roads[w.road].points;var b=data.roads[next.road].points;
                if(w.through>=a.Length||next.from>=b.Length||a[w.through]!=b[next.from])return;
            }
            // Search in service order. Fairfield uses the same road twice,
            // on opposite sides of the North Amherst turnaround.
            int leg=0;
            foreach(var stop in bus30Calls){
                while(leg<Bus30Ways.Length&&Bus30Ways[leg].road!=stop.road)leg++;
                if(leg==Bus30Ways.Length||stop.pole>=lifeStops.Count)return;
                stop.leg=leg;
                var p=data.roads[stop.road].points;
                stop.forward=(p[stop.from+Bus30Step(leg)]-p[stop.from]).normalized;
                stop.point=p[stop.from]+stop.forward*stop.along;
                stop.wait=stop.pole<0?stop.point+Right22(stop.forward)*6:lifeStops[stop.pole].pole;
                if((stop.wait-stop.point).sqrMagnitude>121)return;
            }
            bus30Ready=true;
        }

        // TrafficLife still plans the actual lane curve, junction reservation,
        // signals, yielding and pedestrian braking. Supply just its outgoing link.
        bool Bus30Choose(Neighbor c,int at){
            int leg=c.bus30Leg;
            if(!bus30Ready||leg<0||c.manners22.job!=Job22.Bus)return false;
            var w=Bus30Ways[leg];
            if(w.road!=c.road.id)return false;
            int next=at==w.through?(leg+1)%Bus30Ways.Length:leg;
            c.exit=data.roads[Bus30Ways[next].road];
            c.exitTo=next==leg?at:Bus30Ways[next].from;
            c.exitStep=Bus30Step(next);
            var incoming=(c.road.points[at]-c.road.points[at-c.step]).normalized;
            var outgoing=(c.exit.points[c.exitTo+c.exitStep]-c.exit.points[c.exitTo]).normalized;
            c.turnKind=Vector2.Dot(incoming,outgoing)>.79f?0:Vector2.Dot(Right22(incoming),outgoing)>0?2:1;
            c.bus30Leg=next;
            return true;
        }

        // Walk upstream across way boundaries, never spawn on a junction.
        bool Bus30Approach(int n,float distance,out int leg,out int to,out Vector2 p){
            var stop=bus30Calls[n];
            leg=stop.leg;to=stop.from+Bus30Step(leg);p=stop.point;
            for(int k=0;k<96;k++){
                var w=Bus30Ways[leg];int from=to-Bus30Step(leg);
                var prev=data.roads[w.road].points[from];
                float length=Vector2.Distance(prev,p);
                if(length>distance){p=Vector2.MoveTowards(p,prev,distance);return true;}
                distance-=length;p=prev;to=from;
                if(from==w.from){
                    leg=(leg+Bus30Ways.Length-1)%Bus30Ways.Length;
                    to=Bus30Ways[leg].through;
                }
            }
            return false;
        }
        void Bus30Assign(Neighbor c,int leg,int n){
            c.bus30Leg=leg;c.bus30Next=n;c.type=Cars18.BoxTruck;c.color=6;c.factor=1;
            c.manners22=new Intent22{job=Job22.Bus,driver=Driver22.Careful,seed=c.uid};
        }
        bool Bus30Demand(Vector2 wait){
            if(!coop16ServerOn&&bus30Seat==null&&(player-wait).sqrMagnitude<105*105)return true;
            if(coop16On)for(int i=0;i<coop16Guests.Length;i++){
                var g=coop16Guests[i];
                if(i!=Coop16Me&&g.here&&g.heard&&(g.flags&F16Riding)==0&&(g.map-wait).sqrMagnitude<105*105)return true;
            }
            return false;
        }
        void Bus30Dispatch(float dt){
            if(!bus30Ready||!mannersLive22||!Coop29Host||(bus30Poll-=dt)>0)return;
            bus30Poll=.4f;
            int count=bus30Taken&&street13Other?1:0;
            foreach(var parkedBus in parkedNear)if(parkedBus.bus30)count++;
            if(coop16On)for(int i=0;i<coop16Guests.Length;i++){
                var guest=coop16Guests[i];
                if(i!=Coop16Me&&guest.here&&guest.heard&&Bus30Driver(guest))count++;
            }
            foreach(var c in traffic)if(c.manners22.job==Job22.Bus)count++;
            for(int n=0;n<bus30Calls.Length&&count<4;n++){
                var stop=bus30Calls[n];
                if(trafficClock<stop.due||!Bus30Demand(stop.wait))continue;
                bool queued=false;
                foreach(var c in traffic)if(c.manners22.job==Job22.Bus&&c.bus30Next==n&&
                    (c.lane-stop.point).sqrMagnitude<85*85){queued=true;break;}
                if(queued)continue;
                for(int d=54;d<=130;d+=8){
                    if(!Bus30Approach(n,d,out int leg,out int to,out var p))break;
                    if(coop16On&&Coop16Nearest2(p)<24*24)continue;
                    var bus=SpawnAt(data.roads[Bus30Ways[leg].road],Bus30Step(leg),to,p,true,false,Duty22.None,true);
                    if(bus==null)continue;
                    Bus30Assign(bus,leg,n);count++;stop.due=trafficClock+Bus30Period;break;
                }
            }
        }

        // Only call on the signed side. Reject a blocked bay or a turn in the
        // stopping zone. Keep the front door just short of the pole.
        void Bus30Stop(Neighbor c,float junction){
            ref var m=ref c.manners22;
            var stop=bus30Calls[c.bus30Next];
            var delta=stop.point-c.lane;
            float ahead=Vector2.Dot(delta,stop.forward);
            if(delta.sqrMagnitude>55*55||Vector2.Dot(c.forward,stop.forward)<.72f)return;
            if(ahead<0){c.bus30Next=Bus30Next(c.bus30Next);return;}
            if(ahead>36||junction<ahead+13||ahead<2||Mathf.Abs(Vector2.Dot(delta,Right22(c.forward)))>6)return;
            var goal=stop.point-stop.forward*2.45f;
            float left=Vector2.Dot(goal-c.lane,c.forward);
            if(left<.145f*c.speed*c.speed)return;
            goal=c.lane+c.forward*left;
            float side=Mathf.Clamp(Vector2.Dot(stop.wait-goal,Right22(c.forward))-3,0,1.4f);
            // Outside the host's streamed tiles stay in the known traffic lane.
            if(coop16On&&town.Tile(goal)==null){
                if(Obstacle22(c,goal,c.forward))return;
                side=0;
            }else if(!Pocket22(c,goal,side,false)){
                side=0;
                if(!Pocket22(c,goal,0,false))return;
            }
            m.move=Move22.Approach;m.target=side;m.stop=goal;m.pole=stop.wait;
            m.left=left;m.dwell=0;m.delay=.62f;
        }
    }
}
