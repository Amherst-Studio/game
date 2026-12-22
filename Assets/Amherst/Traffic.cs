using UnityEngine;
using System.Collections.Generic;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Background traffic stays on long through streets and yields locally.
        class Neighbor {
            public int type,color;
            public float traveled;
            public Road road;
            public int to,step;
            public Vector2 position;
            public float speed;
            public readonly Streets.Driver driver=new Streets.Driver();
        }
        readonly List<Neighbor> traffic=new List<Neighbor>();
        float nextTraffic;
        void ResetTraffic(){
            traffic.Clear();town.passing.Clear();nextTraffic=0;
        }
        void SpawnTraffic(){
            if(traffic.Count>=6)return;
            Road road=null;int to=0;
            foreach(var tile in town.VisibleTiles())foreach(var id in tile.roadIds){
                var r=data.roads[id];
                if(r.type<2||r.points.Length<4||traffic.Exists(o=>o.road==r))continue;
                for(int j=1;j<r.points.Length-1;j++){
                    float d=(r.points[j]-player).sqrMagnitude;
                    if(d<10000||d>185*185)continue;
                    road=r;to=j;break;
                }
                if(road!=null)break;
            }
            if(road==null)return;
            int step=Vector2.Dot(road.points[to+1]-road.points[to-1],player-road.points[to])>0?1:-1;
            if(data.controls.direction[road.id]!=0)step=data.controls.direction[road.id];
            int seed=unchecked(road.id*8317+to*2381)&int.MaxValue;
            traffic.Add(new Neighbor{type=seed%6,color=(seed/23)%12,road=road,to=to+step,step=step,position=road.points[to],speed=8});
        }
        // OSM often splits a continuous road at each signal or change of
        // speed limit. Follow the best legal continuation at the shared node.
        bool ContinueRoad(Neighbor car,Vector2 incoming){
            Road best=null;int next=0,step=0;
            float score=.48f;
            foreach(var tile in town.VisibleTiles())foreach(int id in tile.roadIds){
                var r=data.roads[id];
                if(r==car.road||r.type<2)continue;
                for(int i=0;i<r.points.Length;i++){
                    if((r.points[i]-car.position).sqrMagnitude>.0025f)continue;
                    for(int s=-1;s<=1;s+=2){
                        if(i+s<0||i+s>=r.points.Length||data.controls.direction[id]==-s)continue;
                        var dir=(r.points[i+s]-r.points[i]).normalized;
                        float alignment=Vector2.Dot(incoming,dir);
                        if(alignment<.45f)continue;
                        float match=alignment+(r.name==car.road.name?.23f:0);
                        if(match<=score)continue;
                        best=r;score=match;step=s;next=i+s;
                    }
                }
            }
            if(best==null)return false;
            car.road=best;car.to=next;car.step=step;return true;
        }
        void UpdateTraffic(float dt){
            town.passing.Clear();
            if(Time.time>nextTraffic){SpawnTraffic();nextTraffic=Time.time+.75f;}
            for(int i=traffic.Count-1;i>=0;i--){
                var item=traffic[i];var points=item.road.points;
                if(item.to<0||item.to>=points.Length){traffic.RemoveAt(i);continue;}
                var dest=points[item.to];
                var dir=(dest-item.position).normalized;
                Vector2 lane=data.LanePoint(item.road.id,item.position,dir);
                if(WorldData.OnMain(item.road.id)){
                    var ahead=item.position+dir*.65f;
                    var behind=item.position-dir*.65f;
                    dir=(data.LanePoint(item.road.id,ahead,dir)-data.LanePoint(item.road.id,behind,dir)).normalized;
                }
                float distance=Vector2.Distance(lane,player);
                if(distance>245){
                    traffic.RemoveAt(i);continue;
                }
                var level=data.spans.ForRoad(lane,item.road.id);
                bool wait=level==floor&&distance<9&&Vector2.Dot(player-lane,dir)>0&&Mathf.Abs(Vector2.Dot(player-lane,new Vector2(dir.y,-dir.x)))<1.85f;
                foreach(var other in traffic){
                    if(item==other||data.spans.ForRoad(other.position,other.road.id)!=level)continue;
                    Vector2 gap=other.position-item.position;
                    if(gap.sqrMagnitude>11*11||Vector2.Dot(gap,dir)<=.01f)continue;
                    var laneDir=(other.road.points[Mathf.Clamp(other.to,0,other.road.points.Length-1)]-other.position).normalized;
                    if(Vector2.Dot(dir,laneDir)>.75f&&Mathf.Abs(gap.x*dir.y-gap.y*dir.x)<1.9f)wait=true;
                }
                float cap=item.driver.Limit(data.controls,lane,dir,item.speed,town.RoadTime,dt,
                    walking&&level==floor?(Vector2?)player:null);
                int mph=data.controls.Speed(item.road.id,lane,dir);
                float desired=wait?0:Mathf.Min(cap,mph>0?Mathf.Min(12,mph*.44704f):12);
                bool braking=desired<item.speed-.31f||desired<.1f;
                item.speed=Mathf.MoveTowards(item.speed,desired,dt*(wait?16:desired<item.speed?7:3));
                var vehicle=new Neighborhood.PassingCar{type=item.type,paint=item.color,travel=item.traveled,braking=braking,
                    pose=Matrix4x4.TRS(data.spans.Position(lane,level,.012f),data.spans.Rotation(lane,Heading(dir),level),Vector3.one)};
                var start=item.position;
                item.position=Vector2.MoveTowards(item.position,dest,dt*item.speed);
                item.traveled+=Vector2.Distance(start,item.position);
                if((dest-item.position).sqrMagnitude<.001f){
                    item.position=dest;
                    item.to+=item.step;
                    if((item.to<0||item.to>=points.Length)&&!ContinueRoad(item,dir)){
                        continue;
                    }
                }
                town.passing.Add(vehicle);
            }
        }
    }
}
