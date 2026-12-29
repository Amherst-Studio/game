using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // Kerbside parking outside downtown: which streets have cars along one side, where
    // they would stand, and how far both lanes move over beside them. Made once from the
    // map alone, so every PC has the same streets and the same cars; never changed
    // afterwards, so any thread may read it.
    internal sealed partial class Parking17Plan
    {
        // Both directions move this far to the free side; the widest car and its gap
        // to the kerb take 2.33 m, the narrowest asphalt that is used is 7.6 m.
        internal const float Shift=1.32f,Ramp=16,Narrowest=3.8f,Free=5.2f;
        // A run of parked cars starts no nearer than this to a junction, way end, bend or
        // narrow piece: room for the lanes to come back.
        const float Clear=19,Step=2,Lead=3;

        internal struct Space { public float s,roll; public Vector2 point,along; public float half; public int type,paint; public float gap,wobble,nudge; }
        internal sealed class Street
        {
            internal int road,side;                  // side: +1 the right of the point order, -1 the left
            internal Vector2[] points;
            internal float[] along,half;             // arc length and half width at each point
            internal float[] runs;                   // start,end pairs where the lanes are fully moved over
            internal readonly List<Space> spaces=new List<Space>();
            internal float Length=>along[along.Length-1];
            internal float Weight(float s){
                float k=0;
                for(int i=0;i<runs.Length;i+=2){
                    float outside=Mathf.Max(runs[i]-s,s-runs[i+1]);
                    if(outside>=Ramp)continue;
                    float u=outside<=0?1:1-outside/Ramp;
                    k=Mathf.Max(k,u*u*(3-2*u));
                }
                return k;
            }
            // Nearest point of the street: arc length, direction of the piece, half width.
            internal float Project(Vector2 p,out Vector2 dir,out float width,out float distance){
                float best=float.PositiveInfinity,s=0;int found=1;float part=0;
                for(int i=1;i<points.Length;i++){
                    Vector2 a=points[i-1],ab=points[i]-a;
                    float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(.0001f,ab.sqrMagnitude));
                    float d=(a+ab*t-p).sqrMagnitude;
                    if(d>=best)continue;
                    best=d;found=i;part=t;s=Mathf.Lerp(along[i-1],along[i],t);
                }
                dir=(points[found]-points[found-1]).normalized;
                width=Mathf.Lerp(half[found-1],half[found],part);
                distance=Mathf.Sqrt(best);
                return s;
            }
            internal Vector2 At(float s,out Vector2 dir,out float width){
                int i=1;
                while(i<points.Length-1&&along[i]<s)i++;
                float span=along[i]-along[i-1],t=span>.0001f?Mathf.Clamp01((s-along[i-1])/span):0;
                dir=(points[i]-points[i-1]).normalized;
                width=Mathf.Lerp(half[i-1],half[i],t);
                return Vector2.Lerp(points[i-1],points[i],t);
            }
        }

        readonly Street[] streets;
        readonly WorldData world;
        internal readonly List<Street> all=new List<Street>();
        // Pieces of parked streets by 64 m square, for lines that do not know their road.
        readonly Dictionary<Vector2Int,List<Street>> near=new Dictionary<Vector2Int,List<Street>>();
        internal bool On(int road)=>streets[road]!=null;
        internal Street Of(int road)=>streets[road];

        // ------------------------------------------------------------ the lanes
        // How much farther right of the centre line than 'offset' a lane lies at p, travelling dir.
        internal float Delta(int road,Vector2 p,Vector2 dir,float offset){
            var street=streets[road];
            return street==null?0:Delta(street,p,dir,offset,out _);
        }
        // slope: change of that distance per metre travelled.
        internal float Delta(int road,Vector2 p,Vector2 dir,float offset,out float slope){
            var street=streets[road];
            slope=0;
            return street==null?0:Delta(street,p,dir,offset,out slope);
        }
        static float Delta(Street street,Vector2 p,Vector2 dir,float offset,out float slope){
            float s=street.Project(p,out var along,out float width,out _);
            float k=street.Weight(s);
            slope=0;
            float ahead=Vector2.Dot(dir,along)>=0?1:-1;
            float target=-street.side*ahead*Shift+Mathf.Min(offset,width-2.3f);
            slope=(street.Weight(s+ahead*.75f)-street.Weight(s-ahead*.75f))/1.5f*(target-offset);
            return k*(target-offset);
        }
        // A guided way (one point a junction or so) with the same move laid into it.
        internal void Bend(List<Vector2> path,List<Vector2> buffer=null){
            if(path.Count<2)return;
            var result=buffer??new List<Vector2>(path.Count);result.Clear();result.Add(path[0]);
            bool moved=false,was=false;          // was: the last point put down is a moved one
            var from=path[0];                    // the way as it was, not as moved so far
            for(int i=1;i<path.Count;i++){
                Vector2 a=from,b=path[i],dir=b-a;
                from=b;
                float length=dir.magnitude;
                if(length>.01f){
                    dir/=length;
                    int steps=Mathf.CeilToInt(length/3);
                    Vector2 last=a;
                    for(int j=1;j<steps;j++){
                        var q=Vector2.Lerp(a,b,j/(float)steps);
                        float delta=Along(q,dir);
                        if(Mathf.Abs(delta)>.02f){
                            if(!was&&(last-result[result.Count-1]).sqrMagnitude>1)result.Add(last);
                            result.Add(q+new Vector2(-dir.y,dir.x)*delta);was=moved=true;
                        }else if(was){result.Add(q);was=false;}
                        last=q;
                    }
                    if(i<path.Count-1){
                        float delta=Along(b,dir);
                        was=Mathf.Abs(delta)>.02f;
                        if(was){b+=new Vector2(-dir.y,dir.x)*delta;moved=true;}
                    }
                }
                result.Add(b);
            }
            if(!moved)return;
            path.Clear();path.AddRange(result);
        }
        float Along(Vector2 q,Vector2 dir){
            if(!near.TryGetValue(Vector2Int.FloorToInt(q/64),out var list))return 0;
            foreach(var street in list){
                float s=street.Project(q,out var along,out float width,out float distance);
                if(distance>3.5f||Mathf.Abs(Vector2.Dot(along,dir))<.92f||street.Weight(s)<=0)continue;
                return Delta(street,q,dir,world.RightLane(street.road,q,dir.x),out _);
            }
            return 0;
        }

        // ------------------------------------------------------------ making it
        static readonly Vector2 Centre=new Vector2(-380,1560),College=new Vector2(-213,2112),Campus=new Vector2(-1155,83);
        static float Busy(Vector2 p){
            float d=Mathf.Sqrt(Mathf.Min((p-Centre).sqrMagnitude,Mathf.Min((p-College).sqrMagnitude,(p-Campus).sqrMagnitude)));
            return d<1000?1:d<1800?.55f:d<3000?.22f:.04f;
        }
        internal Parking17Plan(WorldData data){
            streets=new Street[data.roads.Length];
            world=data;
            var barred=new bool[data.roads.Length];
            for(int i=0;i<Parking17Barred.Length;i+=2)
                for(int id=Parking17Barred[i];id<=Parking17Barred[i+1]&&id<barred.Length;id++)barred[id]=true;
            var open=new List<Road>();
            foreach(var road in data.roads){
                if(barred[road.id]||road.type<1||road.type>3||string.IsNullOrEmpty(road.name)||road.points.Length<2)continue;
                if(OnMain(road.id)||System.Array.IndexOf(data.spans.buried,road.id)>=0)continue;
                if(data.controls.direction[road.id]!=0||data.controls.lanes[road.id]!=2)continue;
                int limit=data.controls.limit[road.id];
                if(limit>=35||road.type==3&&limit<=0)continue;
                bool fast=false;
                for(int i=1;i<road.points.Length;i++){
                    var way=(road.points[i]-road.points[i-1]).normalized;
                    var mid=(road.points[i]+road.points[i-1])*.5f;
                    if(data.controls.Speed(road.id,mid,way)>=35||data.controls.Speed(road.id,mid,-way)>=35){fast=true;break;}
                }
                if(!fast)open.Add(road);
            }
            // Junctions: three ways or more, not counting the unnamed service ways that are driveways.
            var legs=new Dictionary<Vector2,int>(40000);
            var drives=new Dictionary<Vector2Int,List<Vector2>>();
            foreach(var road in data.roads){
                if(road.points.Length<2)continue;
                if(road.type<1&&string.IsNullOrEmpty(road.name)){
                    foreach(var end in new[]{road.points[0],road.points[road.points.Length-1]})Put(drives,end,32);
                    continue;
                }
                for(int i=0;i<road.points.Length;i++){
                    legs.TryGetValue(road.points[i],out int n);
                    legs[road.points[i]]=n+(i>0?1:0)+(i<road.points.Length-1?1:0);
                }
            }
            var junctions=new Dictionary<Vector2Int,List<Vector2>>();
            foreach(var pair in legs)if(pair.Value>=3)Put(junctions,pair.Key,32);
            var crossings=new Dictionary<Vector2Int,List<Vector2>>();
            for(int i=0;i<Parking17Crossings.Length;i+=2)
                Put(crossings,new Vector2(Parking17Crossings[i]*.1f,Parking17Crossings[i+1]*.1f),32);
            var bad=new List<float>();
            foreach(var road in open){
                var points=road.points;
                var street=new Street{road=road.id,points=points,along=new float[points.Length],half=new float[points.Length]};
                for(int i=0;i<points.Length;i++){
                    if(i>0)street.along[i]=street.along[i-1]+Vector2.Distance(points[i-1],points[i]);
                    street.half[i]=road.widths!=null?road.widths[i]*.5f:HalfWidths[road.type];
                }
                float length=street.Length;
                if(length<Clear*2)continue;
                var middle=street.At(length*.5f,out _,out _);
                if(Valley.Hash01(road.id,9001)>=Busy(middle)*.8f)continue;
                bool full=Valley.Hash01(road.id,9002)<.45f;
                street.side=Valley.Hash01(road.id,9003)<.5f?1:-1;
                // Pieces the lanes must not be moved over on.
                bad.Clear();bad.Add(0);bad.Add(length);
                for(int i=0;i<points.Length;i++)if(legs.TryGetValue(points[i],out int n)&&n>=3)bad.Add(street.along[i]);
                for(float s=0;s<=length;s+=Step){
                    var p=street.At(s,out _,out float width);
                    bool no=width<Narrowest||!data.walks.Has(Cell(p))||(p-Centre).sqrMagnitude<450*450||data.spans.At(p)!=null||
                        Side15Host.Side15OnRun(p);
                    if(!no&&s>=8&&s<=length-8){
                        var a=p-street.At(s-8,out _,out _);var b=street.At(s+8,out _,out _)-p;
                        no=Vector2.Angle(a,b)>11.5f;          // tighter than about 40 m
                    }
                    if(no)bad.Add(s);
                }
                bad.Sort();
                int serial=0;
                float Roll()=>Valley.Hash01(road.id,++serial*7+9100);
                var runs=new List<float>();
                for(int b=1;b<bad.Count;b++){
                    float from=bad[b-1]+Clear,to=bad[b]-Clear;
                    float s=from+Roll()*(full?5:25),first=-1,last=-1;
                    while(s<=to){
                        float pick=Roll();
                        int group=pick<.25f?1:pick<.6f?2:pick<.85f?3:4;
                        for(int g=0;g<group&&s<=to;g++,s+=6.3f+Roll()*.6f){
                            var p=street.At(s,out var way,out float width);
                            var side=new Vector2(-way.y,way.x)*street.side;
                            var kerb=p+side*(width-1.3f);
                            if(Within(junctions,kerb,15,32)||Within(junctions,p,15,32)||Within(drives,p+side*width,6,32)||
                               Within(crossings,kerb,11,32)||Stands(data,kerb))continue;
                            int seed=unchecked(road.id*9176+serial*31);
                            street.spaces.Add(new Space{s=s,point=p,along=way,half=width,roll=Roll(),
                                type=Cars18.Ordinary78(Valley.HashInt(seed,6)),paint=Valley.HashInt(seed+17,12),
                                gap=.17f+.16f*Roll(),wobble=(Roll()-.5f)*.05f,nudge=(Roll()-.5f)*.3f});
                            if(first>=0&&s-last>45){runs.Add(first-Lead);runs.Add(last+Lead);first=-1;}
                            if(first<0)first=s;
                            last=s;
                        }
                        s+=full?1+8*Roll():16+36*Roll();
                    }
                    if(first>=0){runs.Add(first-Lead);runs.Add(last+Lead);}
                }
                street.runs=runs.ToArray();
                for(int i=street.spaces.Count-1;i>=0;i--)if(Gap(street,street.spaces[i])<.1f)street.spaces.RemoveAt(i);
                if(street.spaces.Count==0)continue;
                streets[road.id]=street;all.Add(street);
                for(float s=0;s<=length;s+=16){
                    var key=Vector2Int.FloorToInt(street.At(s,out _,out _)/64);
                    for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                        var k=key+new Vector2Int(i,j);
                        if(!near.TryGetValue(k,out var list))near[k]=list=new List<Street>(2);
                        if(!list.Contains(street))list.Add(street);
                    }
                }
            }
        }
        // Least daylight between a car of the widest kind in either lane and one standing in the space.
        internal float Gap(Street street,in Space space){
            const float width=1.98f,reach=5.06f;
            var n=new Vector2(-space.along.y,space.along.x)*street.side;
            var p=space.point+space.along*space.nudge+n*(space.half-space.gap-width*.5f);
            float least=99;
            for(float s=space.s-4;s<=space.s+4;s+=1){
                if(s<0||s>street.Length)continue;
                var at=street.At(s,out var way,out _);
                for(int step=-1;step<=1;step+=2){
                    var dir=way*step;
                    float offset=world.RightLane(street.road,at,dir.x);
                    offset+=Delta(street,at,dir,offset,out _);
                    var rel=at+new Vector2(-dir.y,dir.x)*offset-p;
                    if(Mathf.Abs(Vector2.Dot(rel,space.along))<=reach)least=Mathf.Min(least,Mathf.Abs(Vector2.Dot(rel,n))-width);
                }
            }
            return least;
        }
        // Bus stops of the map, painted stop lines and crossing buttons.
        static bool Stands(WorldData data,Vector2 p){
            foreach(var stop in data.stops)if((stop.position-p).sqrMagnitude<13*13)return true;
            var cell=Cell(p);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var district=data.controls.Get(cell+new Vector2Int(i,j));
                if(district==null)continue;
                foreach(var button in district.buttons)if((button.pos-p).sqrMagnitude<11*11)return true;
                foreach(var bar in district.bars)if((bar.point-p).sqrMagnitude<11*11)return true;
            }
            return false;
        }
        static void Put(Dictionary<Vector2Int,List<Vector2>> map,Vector2 p,float size){
            var key=Vector2Int.FloorToInt(p/size);
            if(!map.TryGetValue(key,out var list))map[key]=list=new List<Vector2>(2);
            list.Add(p);
        }
        static bool Within(Dictionary<Vector2Int,List<Vector2>> map,Vector2 p,float reach,float size){
            var key=Vector2Int.FloorToInt(p/size);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)if(map.TryGetValue(key+new Vector2Int(i,j),out var list))
                foreach(var q in list)if((q-p).sqrMagnitude<reach*reach)return true;
            return false;
        }
    }
}
