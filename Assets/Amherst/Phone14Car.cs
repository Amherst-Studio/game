using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // The friend's car among the traffic. It is one of the town's own cars (a Neighbor), so the others
    // queue behind it, it is solid, it can be hit, and its lamps work; only where it goes is decided here.
    public sealed partial class Homecoming
    {
        partial class Neighbor { public bool ride14; }

        readonly Ride14Machine ride14=new Ride14Machine();
        Neighbor rideCar14;                 // null when there is none in town
        readonly Neighbor own14=new Neighbor(); // never lent out to the traffic
        Body14 body14;                      // the shape of the car that comes; set in ErrandsStart (Unity allows no paths before that)
        Friends14.Friend14 friend14;
        Task<Roads14> roadsJob14;
        Track14 track14;
        float s14,stop14,goal14,sideStop14,sideFrom14,depart14=-99;
        float pass14,passWant14,passEnd14,block14,fitClock14,pullOut14,hardStop14;
        Vector2 slip14;float slipYaw14;
        bool stand14,fitted14,soon14,loose14,pending14,roam14,doubled14,replanning14;
        int run14,junction14;
        float seenFor14,remain14;
        // Where the ride goes.
        struct Goal14 {public Vector2 at;public string name;public bool roam;}
        Goal14 goalOf14;
        Vector2 meet14;string meetAt14;     // set while the player has to walk to a corner
        // Read by the probe.
        int spawnSeen14,vanishSeen14,overlaps14,respawns14;
        float spawnFar14;string vanished14="";

        bool Standing14(Neighbor c)=>c.crash8!=0?crash8Cars[c.crash8-1].wreck:c.ride14&&stand14;
        static Vector2 Right14(Vector2 d)=>new Vector2(-d.y,d.x);

        void RoadsStart14(){roadsJob14=Task.Run(()=>new Roads14(this));}

        // ------------------------------------------------------------ places to stop
        // Kerbs around a point, best first. Runs once per call for a ride.
        List<Spot14> Spots14(Vector2 near,float reach,bool onFoot,int piece=-1){
            var list=new List<Spot14>();
            var cell=WorldData.Cell(near);
            int ring=Mathf.CeilToInt(reach/WorldData.Size);
            for(int x=-ring;x<=ring;x++)for(int y=-ring;y<=ring;y++){
                if(!roadCells.TryGetValue(cell+new Vector2Int(x,y),out var links))continue;
                foreach(var link in links){
                    var road=data.roads[link.road];
                    Vector2 a=road.points[link.index-1],b=road.points[link.index];
                    float size=Vector2.Distance(a,b);
                    if(size<.5f)continue;
                    int part=roads14!=null?roads14.Piece(link.road,link.index):-1;
                    if(piece>=0&&part!=piece||roads14!=null&&roads14.Shut(link.road,link.index))continue;
                    var u=(b-a)/size;
                    int na=NodeAt(a),nb=NodeAt(b);
                    bool ja=na>=0&&roadNodes[na].legs>=3,jb=nb>=0&&roadNodes[nb].legs>=3;
                    int only=data.controls.direction[road.id];
                    for(float d=Mathf.Min(2,size*.5f);d<size;d+=4){
                        if(ja&&d<13||jb&&size-d<13)continue;
                        var c=a+u*d;
                        if((c-near).sqrMagnitude>reach*reach)continue;
                        for(int step=-1;step<=1;step+=2){
                            if(only==-step)continue;
                            var dir=u*step;var right=Right14(dir);
                            float side=Mathf.Max(.5f,HalfRoad(road,link.index,d/size)-body14.width*.5f-body14.kerb);
                            var at=c+right*side;
                            var door=c+right*(side+body14.frontDoor.x);
                            float walk=Vector2.Distance(near,door);
                            float score=walk+(Vector2.Dot(near-c,right)<0?7+(road.type>=3?8:0):0)+(walk<3?6:0);
                            if(data.controls.Speed(road.id,c,dir)>=40)score+=14;
                            if(data.spans.At(c)!=null)score+=60;
                            if(roads14!=null&&roads14.Small(part))score+=90;
                            if(road.type<2&&string.IsNullOrEmpty(road.name))score+=onFoot?45:25;   // back lanes and drives
                            list.Add(new Spot14{road=road.id,to=step>0?link.index:link.index-1,step=step,centre=c,dir=dir,at=at,side=side,score=score});
                        }
                    }
                }
            }
            list.Sort((p,q)=>p.score.CompareTo(q.score));
            // The dear questions only for the best few: walls between, driveways, parked cars.
            int n=Mathf.Min(list.Count,40);
            for(int i=0;i<n;i++){
                var s=list[i];
                if(onFoot&&Walled14(near,s.at))s.score+=45;
                if(town.InBuilding(s.at))s.score+=200;
                if(ParkedHitsCar(s.at,s.dir,body14.length+1,body14.width+.3f))s.score+=9;
                list[i]=s;
            }
            if(n>0)list.Sort(0,n,Comparer<Spot14>.Create((p,q)=>p.score.CompareTo(q.score)));
            return list;
        }
        bool Walled14(Vector2 a,Vector2 b){
            float d=Vector2.Distance(a,b);
            for(float t=1;t<d-1.5f;t+=1.2f)if(town.InBuilding(Vector2.Lerp(a,b,t/d)))return true;
            return false;
        }
        // The nearest crossing of two named streets, for a message.
        string Corner14(Vector2 p){
            float best=float.PositiveInfinity;string name=null;
            for(int i=0;i<roadNodes.Length;i++){
                ref var n=ref roadNodes[i];
                float d=(n.point-p).sqrMagnitude;
                if(n.legs<3||d>=best||d>900*900)continue;
                string a=null,b=null;
                for(int k=n.first;k<n.first+n.count;k++){
                    var road=data.roads[roadLinks[k].road].name;
                    if(string.IsNullOrEmpty(road))continue;
                    if(a==null)a=road;else if(road!=a){b=road;break;}
                }
                if(b==null)continue;
                best=d;name=CompactName(a)+" & "+CompactName(b);
            }
            return name??CompactName(data.stops[NearestStop14(p)].area);
        }
        int NearestStop14(Vector2 p){
            int best=0;
            for(int i=1;i<data.stops.Length;i++)if((p-data.stops[i].position).sqrMagnitude<(p-data.stops[best].position).sqrMagnitude)best=i;
            return best;
        }

        // ------------------------------------------------------------ coming
        IEnumerator Fetch14(bool again){
            int run=++run14;
            while(!roadsJob14.IsCompleted)yield return null;
            if(roadsJob14.IsFaulted){Debug.LogException(roadsJob14.Exception);ride14.Fail("noRoad");yield break;}
            roads14=roadsJob14.Result;
            var near=player;
            var spots=Spots14(near,130,true);
            if(spots.Count==0)spots=Spots14(near,520,true);
            for(int k=0,tried=0;k<spots.Count&&tried<5;k++){
                var spot=spots[k];
                bool twin=false;
                for(int j=0;j<k&&!twin;j++)twin=spots[j].road==spot.road&&spots[j].step==spot.step&&spots[j].to==spot.to;
                if(twin&&k<spots.Count-1&&k>0)continue;
                tried++;
                var next=new Dictionary<int,int>();
                var job=Task.Run(()=>roads14.Before(spot,140,760,next));
                while(!job.IsCompleted)yield return null;
                if(run!=run14||job.IsFaulted){if(job.IsFaulted)Debug.LogException(job.Exception);yield break;}
                var from=job.Result;
                if(from.Count==0)continue;
                from.Sort((a,b)=>Mathf.Abs(a.metres-260).CompareTo(Mathf.Abs(b.metres-260)));
                float began=ride14.time;
                while(run==run14&&(ride14.state==Ride14.OnTheWay||ride14.state==Ride14.Waiting)){
                    bool patient=ride14.time-began<14;
                    int found=-1;
                    for(int i=0;i<from.Count&&found<0;i++)if(Hidden14(from[i],patient))found=i;
                    // The car of the ride before is still about: it goes out of sight first.
                    if(rideCar14!=null&&Valley.Visible(data.spans.Position(rideCar14.lane,rideCar14.deck,.9f),5))found=-1;
                    if(found>=0){
                        var source=from[found];
                        var legs=roads14.Follow(source.id,next);
                        var build=Task.Run(()=>Track14.Build(this,roads14,source.centre,legs,spot.centre));
                        while(!build.IsCompleted)yield return null;
                        if(run!=run14)yield break;
                        if(build.IsFaulted){Debug.LogException(build.Exception);break;}
                        if(build.Result.Length<40||Shut14(build.Result)||!Hidden14(source,patient)){from.RemoveAt(found);yield return null;continue;}
                        Enter14(build.Result);
                        float walk=Vector2.Distance(near,spot.at);
                        meetAt14=null;
                        if(walk>75){meet14=spot.at;meetAt14=Corner14(spot.at);Say14(L=>L.meetAt,true,meetAt14);}
                        ride14.patience=Mathf.Max(Ride14Machine.Patience,walk/1.4f+Ride14Machine.Patience);
                        if(again)respawns14++;
                        yield break;
                    }
                    if(!patient&&ride14.time-began>40)break;
                    yield return new WaitForSeconds(.5f);
                }
                if(run!=run14)yield break;
            }
            if(run==run14)ride14.Fail("noRoad");
        }
        // Where the way was found blocked during this ride: a fresh start comes from another side.
        const int Tries14=3;int shutRiding14;
        readonly List<Vector2> shutAt14=new List<Vector2>();
        bool Shut14(Track14 track){
            foreach(var p in shutAt14)for(float s=0;s<track.Length;s+=4)if((track.Sample(s,out _,out _,out _)-p).sqrMagnitude<9*9)return true;
            return false;
        }
        // Can the car be put here without anybody seeing it appear?
        bool Hidden14(in Source14 s,bool strict){
            float d=Vector2.Distance(s.centre,player);
            if(d<110||d>900)return false;
            var road=data.roads[s.leg.road];
            if(road.type<2&&strict)return false;
            var dir=(road.points[s.leg.to]-road.points[s.leg.to-s.leg.step]).normalized;
            var lane=Lane14(s.leg.road,s.centre,dir);
            var deck=data.spans.ForRoad(lane,s.leg.road);
            if(Valley.Visible(data.spans.Position(lane,deck,.9f),14)&&(strict||d<230))return false;
            for(int i=0;i<traffic.Count;i++)if((traffic[i].lane-lane).sqrMagnitude<15*15)return false;
            int node=roads14.Node(s.leg.road,s.leg.to);
            if(roads14.Junction(node)&&Vector2.Distance(s.centre,roadNodes[node].point)<14)return false;
            return !ParkedHitsCar(lane,dir,body14.length+1,body14.width);
        }
        void Enter14(Track14 track){
            Leave14();
            if(!summon124Active)body14=Body14.Named(friend14.drives.car)??body14;
            if(traffic.Count>=PoolCars)for(int i=traffic.Count-1;i>=0;i--)
                if(!Valley.Visible(data.spans.Position(traffic[i].lane,traffic[i].deck,.9f),5)){traffic.RemoveAt(i);break;}
            var car=own14;
            car.Fresh();car.uid=++carSerial;car.ride14=true;car.stream=false;car.inStream=false;
            car.type=body14.shape;car.color=summon124Active?BodyPaint78(summon124Paint):FriendPaint14(friend14);car.factor=body14.cruise;
            rideCar14=car;
            Anew14();Take14(track,true);
            var leg=track.legs[0];
            car.lane=track.Sample(0,out float yaw,out _,out _);car.forward=Direction(yaw);car.speed=car.startSpeed=8;
            traffic.Add(car);
            Pose14(car);
            bool seen=Valley.Visible(data.spans.Position(car.lane,car.deck,.9f),3);
            spawnFar14=Vector2.Distance(car.lane,player);
            if(seen&&spawnFar14<230)spawnSeen14++;
        }
        // Nothing of the ride before may stay: a car that was only driving off would never stop for the next one.
        void Anew14(){
            stand14=roam14=pending14=soon14=loose14=false;
            slip14=default;slipYaw14=0;sideFrom14=0;depart14=-99;pass14=passWant14=0;pullOut14=0;retreat14=0;yield14=null;
            parked14=0;parkedTries14=0;parkedAt14=default;relay14=false;turnedAt14=default;
        }
        // Follow a new line from here on. The car keeps its place and eases over to it.
        void Take14(Track14 track,bool fresh){
            var car=rideCar14;
            Vector2 was=car.lane;float yawWas=Heading(car.forward);
            track14=track;junction14=0;fitted14=false;fitAt14=-1;soon14=false;fitClock14=0;block14=0;doubled14=false;
            s14=0;relay14=false;goal14=stop14=track.Length;sideStop14=0;pass14=passWant14=0;
            car.planned=true;car.exit=null;car.curving=car.gone=false;car.planNode=-1;car.planAt=-1;car.want=-1;car.driver.Reset();
            if(fresh)return;
            float best=float.PositiveInfinity;
            for(float s=0;s<Mathf.Min(70,track.Length);s+=.5f){
                var p=track.Sample(s,out float yaw,out _,out _);
                float d=(p-was).sqrMagnitude+(1-Vector2.Dot(Direction(yaw),car.forward))*20;
                if(d<best){best=d;s14=s;}
            }
            var at=track.Sample(s14,out float now,out _,out _);
            sideFrom14=0;depart14=-99;
            slip14=was-at;slipYaw14=Angle(now,yawWas);
        }
        // The same way again, laid from where the car stands now.
        void Relay14(){
            track14.Sample(s14,out _,out int on,out _);
            var legs=track14.legs.GetRange(on,track14.legs.Count-on);
            Vector2 a=roads14.Begin(legs[0]),way=roads14.Dir(legs[0]);
            float along=Mathf.Clamp(Vector2.Dot(rideCar14.lane-a,way),0,Mathf.Max(0,Vector2.Distance(a,roads14.End(legs[0]))-.5f));
            var track=Track14.Build(this,roads14,a+way*along,legs,track14.goal);
            if(track.Count<2)return;
            bool soon=soon14;Take14(track,false);soon14=soon;
        }
        void Leave14(){
            if(rideCar14==null)return;
            if(!coop16Client)Wreck31Reuse(Wreck31Phone(Coop16Me));
            if(rideCar14.crash8!=0)Crash8Release(rideCar14.crash8-1);
            rideCar14.ride14=false;
            traffic.Remove(rideCar14);rideCar14=null;track14=null;stand14=false;
        }
        // Below zero: the town never picks a friend's paint for a car of its own (Fleet.cs).
        int FriendPaint14(Friends14.Friend14 f)=>-1-Mathf.Max(0,Friends14.All.IndexOf(f));

        // ------------------------------------------------------------ going somewhere
        // Find the way from where the car is to the goal and take it.
        // turn: round in three moves where it stands, and a way that does not come back over this piece.
        IEnumerator Way14(Goal14 goal,bool leaving,int avoid=-1,bool turn=false){
            int run=++run14;replanning14=true;
            while(!roadsJob14.IsCompleted)yield return null;
            roads14=roadsJob14.Result;
            // Not in the middle of a bend: the next straight piece comes soon.
            for(float t=0;t<4&&rideCar14!=null&&run==run14&&!stand14&&track14!=null;t+=Time.deltaTime){
                track14.Sample(s14,out float yaw,out int leg,out bool back);
                if(!back&&Vector2.Dot(Direction(yaw),roads14.Dir(track14.legs[leg]))>.985f)break;
                yield return null;
            }
            if(run!=run14)yield break;
            if(rideCar14==null||track14==null){replanning14=false;yield break;}
            track14.Sample(s14,out _,out int on,out _);
            var here=track14.legs[on];
            Vector2 a=roads14.Begin(here),b=roads14.End(here);
            float along=Mathf.Clamp(Vector2.Dot(rideCar14.lane-a,roads14.Dir(here)),0,Mathf.Max(0,Vector2.Distance(a,b)-.5f));
            var from=a+roads14.Dir(here)*along;
            var ahead=here;
            if(turn){
                if(!roads14.Open(here.road,-here.step)){replanning14=false;yield break;}
                avoid=roads14.Segment(here);
                here=new Leg14{road=here.road,to=here.to-here.step,step=-here.step};
            }
            List<Spot14> spots=null;
            if(!goal.roam&&!leaving){
                // Only roads that this one leads to.
                int piece=roads14.Piece(here.road,here.to);
                spots=Spots14(goal.at,130,false,piece);
                if(spots.Count==0)spots=Spots14(goal.at,600,false,piece);
                if(spots.Count==0){replanning14=false;Say14(L=>L.noRoad,false);yield break;}
            }
            float metres=leaving?700:1500;
            List<Leg14> took=null;Vector2 to=default;
            var job=Task.Run(()=>{
                List<Leg14> legs=null;Vector2 end=default;
                if(spots==null){
                    legs=roads14.Find(here,from,0,0,default,0,false,avoid,metres)??roads14.Find(here,from,0,0,default,0,true,avoid,metres)
                        ??roads14.Find(here,from,0,0,default,0,true,avoid,120);
                    if(legs!=null)end=Vector2.Lerp(roads14.Begin(legs[legs.Count-1]),roads14.End(legs[legs.Count-1]),.5f);
                }else{
                    List<Leg14> To(in Spot14 s){
                        var right=roads14.Find(here,from,s.road,s.Segment,s.centre,s.step>0?1:2,false,avoid);
                        var any=roads14.Find(here,from,s.road,s.Segment,s.centre,3,false,avoid)??roads14.Find(here,from,s.road,s.Segment,s.centre,3,true,avoid);
                        return right!=null&&(any==null||Metres14(right)<Metres14(any)+500)?right:any;
                    }
                    int first=-1;
                    for(int k=0;k<spots.Count&&k<60&&legs==null;k+=k<4?1:7){legs=To(spots[k]);end=spots[k].centre;first=k;}
                    // The two sides of a divided road are two roads: rather over there than half a kilometre more to turn round.
                    var seen=new HashSet<(int,int)>();
                    if(legs!=null&&Metres14(legs)>500){
                        seen.Add((spots[first].road,spots[first].step));
                        float least=Metres14(legs)-500;
                        for(int k=0;k<spots.Count&&seen.Count<8&&spots[k].score<spots[first].score+45;k++){
                            var s=spots[k];
                            if(!seen.Add((s.road,s.step)))continue;
                            var other=To(s);
                            if(other==null||Metres14(other)>=least)continue;
                            legs=other;end=s.centre;least=Metres14(other);
                        }
                    }
                }
                if(turn&&legs!=null)legs.Insert(0,ahead);
                took=legs;to=end;
                return legs==null?null:Track14.Build(this,roads14,from,legs,end,0,0,turn);
            });
            while(!job.IsCompleted)yield return null;
            if(run!=run14)yield break;
            replanning14=false;
            if(job.IsFaulted)Debug.LogException(job.Exception);
            if(job.IsFaulted||job.Result==null||job.Result.Count<2){
                if(!leaving&&!goal.roam)Say14(L=>L.noRoad,false);
                yield break;
            }
            if(rideCar14==null)yield break;
            bool was=stand14;
            void Join(Track14 line){
                Take14(line,false);
                if(!was)return;
                // Pull out from the kerb: the offset it stood at fades over the first metres.
                var at=track14.Sample(s14,out float yaw,out _,out _);
                float side=Vector2.Dot(rideCar14.lane-at,Right14(Direction(yaw)));
                sideFrom14=side;depart14=s14;slip14-=Right14(Direction(yaw))*side;
            }
            bool asked=turn&&soon14;      // "let me out here" outlives a turn round
            Join(job.Result);
            // Turning round beside the player who has just got out, the tail would sweep over them, and the car would
            // stand there for good: straight on a few metres first, where there is room for that.
            if(leaving&&Sweeps14(rideCar14)){
                bool found=false;
                for(float lead=1.5f;lead<=6&&!found;lead+=1.5f){
                    var other=Track14.Build(this,roads14,from,took,to,0,lead,turn);
                    if(!Room14(other))continue;
                    Join(other);found=!Sweeps14(rideCar14);
                }
                if(!found)Join(job.Result);
            }
            roam14=goal.roam||leaving;pending14=false;soon14|=asked;
            if(was){pullOut14=0;stand14=false;}
        }
        // On the first metres of its line, would the car come over the player on foot? Posed as Drive14 poses it and
        // measured by its rule for someone standing beside it; then everything is put back.
        bool Sweeps14(Neighbor car){
            if(aboard14||!walking||car.deck!=floor)return false;
            var lane=car.lane;var forward=car.forward;var road=car.road;var position=car.position;var deck=car.deck;
            int step=car.step,to=car.to;float offset=car.offset;
            float along=s14,side=sideNow14,slipYaw=slipYaw14,skin=Skin14(car,player);var slip=slip14;
            bool hit=false;
            while(!hit&&s14<along+24&&s14<track14.Length){
                s14+=.2f;slip14=Vector2.MoveTowards(slip14,default,.2f*.16f);slipYaw14=Mathf.MoveTowards(slipYaw14,0,.2f*.12f);
                Pose14(car);
                float next=Skin14(car,player);hit=next<Mathf.Min(.3f,skin-.0005f);skin=next;
            }
            s14=along;sideNow14=side;slip14=slip;slipYaw14=slipYaw;
            car.lane=lane;car.forward=forward;car.road=road;car.position=position;car.deck=deck;car.step=step;car.to=to;car.offset=offset;
            return hit;
        }
        // No building and no parked car in the way of those metres.
        bool Room14(Track14 track){
            for(float s=0;s<Mathf.Min(24,track.Length);s+=.8f){
                var p=track.Sample(s,out float yaw,out _,out _);var f=Direction(yaw);
                if(ParkedHitsCar(p,f,body14.length,body14.width))return false;
                for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
                    if(town.InBuilding(p+Right14(f)*(x*body14.width*.5f)+f*(z*body14.length*.5f)))return false;
            }
            return true;
        }
        float Metres14(List<Leg14> legs){float m=0;foreach(var l in legs)m+=Vector2.Distance(roads14.Begin(l),roads14.End(l));return m;}

        // ------------------------------------------------------------ driving
        float sideNow14,easeStop14=17;          // metres over which it draws in to the kerb: fewer when it was asked to stop at once
        const float Out14=13;                   // metres over which it swings out from the kerb again
        float Side14(float s,out float slope){
            float side=0;slope=0;
            float left=stop14-s,into=easeStop14;
            if(sideStop14!=0&&left<into+2){
                float t=Mathf.Clamp01((into+2-left)/into);
                side+=sideStop14*t*t*(3-2*t);slope+=sideStop14*6*t*(1-t)/into;
            }
            float gone=s-depart14;
            if(sideFrom14!=0&&gone<Out14){
                float t=1-Mathf.Clamp01(gone/Out14);
                side+=sideFrom14*t*t*(3-2*t);slope-=sideFrom14*6*t*(1-t)/Out14;
            }
            return side+pass14;
        }
        void Pose14(Neighbor car){
            var p=track14.Sample(s14,out float yaw,out int leg,out bool back);
            float side=sideNow14=Side14(s14,out float slope);
            var dir=Direction(yaw);
            car.lane=p+Right14(dir)*side+slip14;
            car.forward=Direction(yaw+Mathf.Atan(slope)*(back?-1:1)+slipYaw14);
            var l=track14.legs[leg];
            car.road=data.roads[l.road];car.step=l.step;car.to=l.to;car.position=p;car.offset=SideOffset(car.road);
            car.deck=data.spans.ForRoad(car.lane,l.road);
        }
        // The line ahead, for the traffic's own questions about who gives way.
        void Trace14(Neighbor car,int slot){
            int at=slot*PathSteps;
            pathPoint[at]=car.lane;pathDir[at]=car.forward;
            car.planned=true;car.exit=null;
            if(track14==null||stand14){
                for(int k=1;k<PathSteps;k++){pathPoint[at+k]=car.lane+car.forward*(k*.02f);pathDir[at+k]=car.forward;}
                car.planNode=-1;return;
            }
            for(int k=1;k<PathSteps;k++){
                float s=Mathf.Min(s14+k*PathStep,Mathf.Max(stop14,s14+k*.02f));
                var p=track14.Sample(s,out float yaw,out _,out bool back);
                var d=Direction(yaw);
                pathPoint[at+k]=p+Right14(d)*Side14(s,out _)+slip14*Mathf.Clamp01(1-k*.25f);
                if(car.wreck124.passing)pathPoint[at+k]+=Right14(d)*Mathf.MoveTowards(car.offset86,car.crash8Want,k*PathStep*.4f);
                pathDir[at+k]=back?-d:d;
            }
            while(junction14<track14.junctions.Count&&track14.junctions[junction14].s<s14-1)junction14++;
            if(junction14<track14.junctions.Count&&track14.junctions[junction14].s<s14+45&&track14.junctions[junction14].s<stop14){
                car.planNode=track14.junctions[junction14].node;car.planDistance=Mathf.Max(0,track14.junctions[junction14].s-s14);
            }else{car.planNode=-1;car.planDistance=99;}
        }
        // A kerb where the car may stand at s along its line; side is the shift to the right.
        bool Kerb14(float s,out float side){
            side=0;
            var p=track14.Sample(s,out float yaw,out int leg,out bool back);
            if(back)return false;
            track14.Sample(s-6,out float before,out _,out _);track14.Sample(Mathf.Min(s+3,track14.Length),out float after,out _,out _);
            if(Mathf.Abs(Angle(before,yaw))>.1f||Mathf.Abs(Angle(yaw,after))>.1f)return false;
            for(int i=0;i<track14.junctions.Count;i++)if(Mathf.Abs(track14.junctions[i].s-s)<11.5f)return false;
            var dir=Direction(yaw);var right=Right14(dir);
            var l=track14.legs[leg];
            var road=data.roads[l.road];
            int index=l.step>0?l.to:l.to+1;
            Vector2 a=road.points[index-1],b=road.points[index];
            float size=Vector2.Distance(a,b),t=Mathf.Clamp01(Vector2.Dot(p-a,b-a)/Mathf.Max(.01f,size*size));
            var centre=Vector2.Lerp(a,b,t);
            side=HalfRoad(road,index,t)-body14.width*.5f-body14.kerb-Vector2.Dot(p-centre,right);
            if(side<0||side>9)side=0;
            var at=p+right*side;
            if(data.spans.At(at)!=null)return false;
            if(!Free14(at,dir,1.2f))return false;
            // A gap long enough to steer into.
            for(int k=1;k<=2;k++)if(side>.8f&&ParkedHitsCar(at-dir*(k*2.4f)-right*(side*.33f*k),dir,body14.length,body14.width))return false;
            // And room to swing out again: not close behind a parked car, the player's own least of all.
            if(side>.8f)for(float g=2.5f;g<=Out14+1;g+=2.5f){
                float u=1-Mathf.Clamp01(g/Out14);
                if(ParkedHitsCar(at+dir*g-right*(side*(1-u*u*(3-2*u))),dir,body14.length+.4f,body14.width))return false;
            }
            if(!OwnClear14(s,side))return false;
            // Nor a wall on the way in: the body swings on the curve to the kerb, not only where it ends up.
            float into=Mathf.Clamp(s-s14-2.1f,5,17);
            for(float left=1.5f;left<into+2&&side>0;left+=1.5f){
                float u=Mathf.Clamp01((into+2-left)/into);
                var q=track14.Sample(s-left,out float y,out _,out _)+Right14(Direction(y))*(side*u*u*(3-2*u));
                var f=Direction(y+Mathf.Atan(side*6*u*(1-u)/into));
                for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z++)if(town.InBuilding(q+Right14(f)*(x*body14.width*.5f)+f*(z*body14.length*.5f))){
                    if(testing)Debug.Log(FormattableString.Invariant($"AMHERST phone14 no stop at {at.x:F0},{at.y:F0}: a wall on the way in at {q.x:F0},{q.y:F0}"));
                    return false;
                }
            }
            var near=data.controls;
            var cell=WorldData.Cell(at);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                var area=near.Get(cell+new Vector2Int(x,y));
                if(area==null)continue;
                foreach(var bar in area.bars){
                    var d=bar.point-at;
                    if(d.sqrMagnitude<100&&Vector2.Dot(bar.forward,dir)>.7f&&Vector2.Dot(d,dir)>-3)return false;
                }
            }
            return true;
        }
        // From a stop at s, can the car get by the player's own parked one? Along the line it will really drive, turned as it
        // will be turned, and with the air that SolidBlocks asks for: less, and it would stand there for good.
        const float OwnAir14=.4f;
        bool OwnClear14(float s,float side){
            if(!walking||summon124Active)return true;
            for(float g=0;g<=22;g+=.8f){
                var p=track14.Sample(s+g,out float yaw,out _,out _);
                float u=1-Mathf.Clamp01(g/Out14),slope=-side*6*u*(1-u)/Out14;
                var at=p+Right14(Direction(yaw))*(side*u*u*(3-2*u));
                if((at-shellMap).sqrMagnitude<8*8&&BoxGap(at,Direction(yaw+Mathf.Atan(slope)),body14.length,body14.width,shellMap,shellForward,shellLength,shellWidth,out _)<OwnAir14)return false;
            }
            return true;
        }
        bool Free14(Vector2 at,Vector2 dir,float longer){
            var right=Right14(dir);
            for(int x=-1;x<=1;x++)for(int z=-2;z<=2;z++)
                if(town.InBuilding(at+right*(x*body14.width*.5f)+dir*(z*body14.length*.25f)))return false;
            if(ParkedHitsCar(at,dir,body14.length+longer,body14.width+.2f))return false;
            if(!summon124Active&&Overlap(at,dir,body14.length+longer,body14.width+.2f,shellMap,shellForward,shellLength,shellWidth))return false;
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                if(c!=rideCar14&&c.speed<.3f&&Overlap(at,dir,body14.length+longer,body14.width+.2f,c.lane,c.forward,BodyLength(c),BodyWidth(c)))return false;
            }
            return true;
        }
        // Close to the goal: look for the best kerb still ahead. When the player asked to get out, the first good one.
        // A few places are looked at per frame, so that the search is never felt.
        float fitAt14=-1;int fitPhase14;
        void Fit14(Neighbor car){
            float brake=car.speed*car.speed/(2*body14.comfort)+7,least=s14+brake;
            if(fitted14){
                fitClock14=.4f;
                if(stop14-s14<16||(doubled14?Free14(track14.Sample(stop14,out float y,out _,out _),Direction(y),.4f):Kerb14(stop14,out _)))return;
                fitted14=doubled14=false;fitAt14=-1;
            }
            float wish=soon14?Mathf.Min(least+90,track14.Length):goal14,low=Mathf.Max(least,wish-60);
            if(fitAt14<0){fitPhase14=0;fitAt14=soon14?least+8:wish;}
            for(int n=0;n<4;n++){
                bool past=soon14?fitAt14>wish:fitAt14<low;
                if(past){
                    if(fitPhase14++==1){fitAt14=-1;fitClock14=.3f;return;}
                    // No room at the kerb: stand in the lane with the hazards on, like everybody else does.
                    fitAt14=soon14?least+4:wish;
                    if(soon14?fitAt14>wish:fitAt14<low){fitAt14=-1;fitClock14=.3f;return;}
                }
                if(soon14)fitAt14=Mathf.Max(fitAt14,least+3);
                float s=fitAt14,side=0;
                fitAt14+=soon14?2:-1.5f;
                bool good;
                if(fitPhase14==0)good=Kerb14(s,out side);
                else{
                    good=true;
                    for(int i=0;i<track14.junctions.Count;i++)good&=Mathf.Abs(track14.junctions[i].s-s)>=9;
                    var p=track14.Sample(s,out float yaw,out _,out bool back);
                    good=good&&!back&&Free14(p,Direction(yaw),.6f)&&OwnClear14(s,0);
                }
                if(!good)continue;
                stop14=s;sideStop14=side;easeStop14=Mathf.Clamp(s-s14-2.1f,5,17);fitted14=true;doubled14=fitPhase14==1;fitAt14=-1;fitClock14=.4f;return;
            }
        }
        float Ahead14(Neighbor car,Vector2 what,int at,float half){
            for(int k=0;k<PathSteps-1;k++){
                var a=pathPoint[at+k];var along=pathPoint[at+k+1]-a;
                float size=along.magnitude;
                if(size<.1f)return -1;
                var t=along/size;var rel=what-a;
                float d=Vector2.Dot(rel,t);
                if(d<0||d>size||Mathf.Abs(rel.x*t.y-rel.y*t.x)>half)continue;
                return k*PathStep+d;
            }
            return -1;
        }
        string stuckWhy14="",halt14="";
        void Drive14(Neighbor car,int slot,float dt){
            if(track14==null){car.speed=0;return;}
            if(loose14){
                // Back on its wheels after a knock: carry on from where it lies.
                loose14=false;
                Take14(track14,true);
                float best=float.PositiveInfinity;
                for(float s=0;s<track14.Length;s+=1){float d=(track14.Sample(s,out _,out _,out _)-car.lane).sqrMagnitude;if(d<best){best=d;s14=s;}}
                var on=track14.Sample(s14,out float turn,out _,out _);
                sideFrom14=0;slip14=car.lane-on;slipYaw14=Angle(turn,Heading(car.forward));
            }
            if(stand14){car.stuck=car.speed=0;car.braking=true;return;}
            // Backed away from a parked car: from here the line is laid anew.
            if(relay14&&retreat14<=0){relay14=false;if(!replanning14)Relay14();}
            Vector2 lane=car.lane;
            track14.Sample(s14+.03f,out float yaw,out int leg,out bool back);
            Vector2 dir=back?-car.forward:car.forward;
            var level=car.deck;
            float left=stop14-s14;
            if((fitClock14-=dt)<=0&&!roam14&&(left<72+car.speed*car.speed/(2*body14.comfort)||soon14)&&(summon124Active||town.Tile(lane+dir*Mathf.Min(left,40))!=null)){Fit14(car);left=stop14-s14;}
            if(roam14&&left<150&&!replanning14)StartCoroutine(Way14(new Goal14{roam=true},!ride14.Wanted));
            int at=slot*PathSteps;
            float following=float.PositiveInfinity;bool wait=false,held=false,firm=false,queue=false;
            float stuckGap=-1;                 // to one ahead that has stood longer than any light
            for(int j=0;j<traffic.Count;j++){
                var other=traffic[j];
                if(other==car||other.deck!=level||(other.lane-lane).sqrMagnitude>40*40||other.uid==car.crash8Past||Wreck124Rounds(car,other)||Rounds22(car,other))continue;
                float facing=Vector2.Dot(dir,other.forward);
                float gap=Ahead14(car,other.lane,at,Mathf.Abs(facing)>.8f?1.9f:2.3f);
                if(gap<.05f||facing<.5f&&(gap>14||block14>8))continue;
                float lead=Mathf.Max(0,other.speed*facing);
                following=Mathf.Min(following,QueueSpeed(gap-PassRoom88(other),lead));
                // One that has stood longer than any light lasts is stuck itself: no queue worth waiting three times as long for.
                if(facing>.7f&&gap<12&&other.speed<1&&other.stuck<45)queue=true;
                if(facing>.7f&&gap<14&&other.speed<.2f&&other.stuck>45&&(stuckGap<0||gap<stuckGap))stuckGap=gap;
                if(gap<11&&car.speed*car.speed>lead*lead+14*Mathf.Max(0,gap-5.6f))wait=true;
            }
            if(summon124Active&&coop16On)Coop16Obstacles(car,lane,dir,level,ref following,ref wait);
            // Someone on foot: the player, unless on board, and the people crossing.
            car.playerAhead=false;
            if(!aboard14&&walking&&level==floor){
                float gap=Ahead14(car,player,at,body14.width*.5f+.45f);
                if(gap>=0){following=Mathf.Min(following,Mathf.Sqrt(5*Mathf.Max(0,gap-body14.length*.5f-1.6f)));if(gap<body14.length*.5f+1.4f)wait=true;held=true;}
            }else if(!walking&&level==floor){
                float gap=Ahead14(car,player,at,1.9f);
                if(gap>=0){following=Mathf.Min(following,QueueSpeed(gap,Mathf.Max(0,speed*Vector2.Dot(Direction(heading),dir))));held=true;}
            }
            if(!summon124Active&&walking&&parkFloor==level&&passWant14==0&&yield14==null){
                float gap=OwnAhead14(car,at,out float over,out float deep);
                // Stops with room enough to steer out.
                if(gap>=0){
                    Round14(car,gap,over,deep);
                    if(passWant14==0){following=Mathf.Min(following,Mathf.Sqrt(9*Mathf.Max(0,gap-12.5f)));firm=true;}
                }
            }
            // A car parked where the line goes: by it on the left like the player's own, or round before it.
            if(level==null&&passWant14==0&&yield14==null){
                float gap=ParkedAhead14(car,at,out float over,out float deep);
                if(gap>=0){
                    if(over>=-4.8f&&PassRoom14(car,gap,over,deep))Round14(car,gap,over,deep);
                    else if(car.speed<.1f&&block14>1.5f&&retreat14<=0){
                        TurnShort14(car,gap,"a parked car");
                    }
                    if(passWant14==0){following=Mathf.Min(following,Mathf.Sqrt(9*Mathf.Max(0,gap-12.5f)));firm=true;}
                }
            }
            // Behind a car that will not move again, and not on the way past it: round.
            if(car.wreck124.site==0&&stuckGap>=0&&level==null&&passWant14==0&&car.crash8Past==0){
                // Stops with room to turn, and does not creep up again once it has backed away.
                following=Mathf.Min(following,Mathf.Sqrt(9*Mathf.Max(0,stuckGap-12.5f)));
                if(yield14==null&&retreat14<=0&&car.speed<.1f&&block14>1.5f)TurnShort14(car,stuckGap,"a car that stays");
            }
            if(!back&&!car.wreck124.passing&&car.wreck124.back<=0)FaceOff14(car,dir,at,level,dt);
            if(car.wreck124.back>0&&retreat14<=0&&s14>0)retreat14=Mathf.Min(s14,car.wreck124.back);
            for(int w=0;w<Valley.WalkerCount&&w<Valley.Walkers.Length;w++){
                if(!Valley.Walkers[w].crossing||(Valley.Walkers[w].map-lane).sqrMagnitude>30*30)continue;
                float gap=Ahead14(car,Valley.Walkers[w].map,at,2.2f);
                if(gap<0||gap>26)continue;
                following=Mathf.Min(following,Mathf.Sqrt(6*Mathf.Max(0,gap-4.6f)));
                if(gap<car.speed*car.speed/14+3.2f)wait=true;
            }
            float signal=back||car.speed<3.3f&&track14.Cap(s14)<3.3f?float.PositiveInfinity:
                car.driver.Limit(data.controls,lane,dir,car.speed,town.RoadTime,dt,!aboard14&&walking&&level==floor?(Vector2?)player:null);
            var road=data.roads[track14.legs[leg].road];
            int mph=data.controls.Speed(road.id,lane,dir);
            float free=(mph>0?Mathf.Min(mph>=35?17.5f:13.4f,mph*.44704f):road.type>=2?10:7)*car.factor*(Valley.Rain>.4f?.9f:1);
            following=Mathf.Min(following,GiveWay14(car,level,dt));
            float pace=Mathf.Min(following,track14.Cap(s14));
            pace=Mathf.Min(pace,Junction(car,slot,signal,dt));
            // Off the kerb only when nobody is coming up from behind.
            if(sideFrom14>1&&s14-depart14<.5f&&pullOut14<7&&Behind14(car)){pullOut14+=dt;pace=0;}
            float stop=roam14?float.PositiveInfinity:Mathf.Sqrt(2*body14.comfort*Mathf.Max(0,left-.05f));
            if(!roam14&&left<1.2f)stop=Mathf.Max(stop,.45f);
            if(car.holdFor>0){car.holdFor-=dt;wait=true;}
            if(car.walk12Hit>0){car.walk12Hit-=dt;wait=true;}
            // Backed up for another car: stand until it has driven past, or they meet in the same place again.
            bool yields=yield14!=null&&(pass14>-.5f||retreat14>0)&&passWant14==0&&(yieldFor14-=dt)>0&&traffic.Contains(yield14)&&(yield14.lane-lane).sqrMagnitude<yieldReach14*yieldReach14&&Vector2.Dot(yield14.lane-lane,dir)>-2;
            if(!yields)yield14=null;else if(retreat14<=0)wait=true;
            // Backing up, it gives no throttle.
            float desired=wait||retreat14>0?0:Mathf.Min(Mathf.Min(signal,free),Mathf.Min(pace,stop));
            desired=Wreck124Pace(car,desired);
            if(Wreck31At(Wreck31Traffic(car)) is Wreck31Damage damage)desired*=damage.Power*(damage.Flats==0?1:.45f);
            SolidWaiting(car,signal,dt);
            car.braking=desired<car.speed-.31f||desired<.1f||stop<free&&car.speed>.2f;
            car.speed=Mathf.MoveTowards(car.speed,desired,dt*(wait?14:desired<car.speed?signal<stop||firm?6:3.4f:1.9f+.8f*Mathf.Clamp01(1-car.speed/8)));
            float meters=car.speed*dt;halt14="";Neighbor beside=null;
            if(retreat14>0)BackUp14(car,dir,level,dt);
            if(meters>0){
                var next=lane+dir*(meters+.15f);
                for(int j=0;j<traffic.Count;j++){
                    var other=traffic[j];
                    if(other==car||other.deck!=level||(next-other.lane).sqrMagnitude>=(lane-other.lane).sqrMagnitude)continue;
                    float margin=Vector2.Dot(dir,other.forward)>.8f&&Vector2.Dot(other.lane-lane,dir)>2?1.4f:.2f;
                    if(Overlap(next,car.forward,BodyLength(car)+margin,BodyWidth(car)+.1f,other.lane,other.forward,BodyLength(other),BodyWidth(other))){
                        meters=car.speed=0;car.braking=true;halt14="car beside";beside=other;
                        break;
                    }
                }
                if(meters>0&&SolidBlocks(car,next,dir,level)){meters=car.speed=0;car.braking=true;halt14="solid";}
                if(meters>0&&ParkedHitsCar(next,car.forward,BodyLength(car)-.2f,BodyWidth(car)-.25f)&&!ParkedHitsCar(lane,car.forward,BodyLength(car)-.2f,BodyWidth(car)-.25f)){
                    meters=car.speed=0;car.braking=true;halt14="parked car";}
            }
            if(Crash8On&&meters>0){meters=Crash8Limit(car,meters);if(meters<=0)halt14="crash limit";}
            // Pulled up too close to a wreck to get its nose out round it: back, and come at it again.
            if(halt14=="crash limit"&&car.crash8Past!=0&&block14>3&&retreat14<=0&&Mathf.Abs(car.crash8Want-car.offset86)>.3f&&car.steer79.Try86(car.lane)){
                // By where the axles are, as in DriveCar: the line was all the way over and the ride stood there for good.
                car.crash8Swerve=car.offset86;
                retreat14=Mathf.Clamp(Mathf.Abs(car.crash8Want-car.offset86)*1.5f+2,3,7);
            }
            // Body against body in a crossing, and neither can go: a few metres back lets the other one out. Twice in one place.
            if(Mathf.Abs(s14-backAt14)>12)backs14=0;
            if(!car.wreck124.passing&&beside!=null&&beside.speed<.1f&&block14>5&&face14==0&&retreat14<=0&&backs14<2){
                backs14++;backedUp14++;backAt14=s14;retreat14=4;yield14=beside;yieldFor14=13;yieldReach14=14;
                if(testing)Debug.Log(FormattableString.Invariant($"AMHERST phone14 backs up from {lane.x:F1},{lane.y:F1} heading {Heading(car.forward):F2} on {car.road.name}: at {beside.lane.x:F1},{beside.lane.y:F1} heading {Heading(beside.forward):F2} on {beside.road.name} ")+Held16(beside)+Near14(car));
            }
            bool near=!aboard14&&walking&&level==floor;
            float skin=Skin14(car,player),passWas=pass14,yawWas=slipYaw14;var slipWas=slip14;
            car.traveled+=back?-meters:meters;
            s14+=meters;
            pass14=Mathf.MoveTowards(pass14,passWant14,meters*(car.speed>4?.2f:.62f));
            if(passWant14!=0&&s14>passEnd14)passWant14=0;
            slip14=Vector2.MoveTowards(slip14,default,meters*.16f);slipYaw14=Mathf.MoveTowards(slipYaw14,0,meters*.12f);
            float was=block14;
            block14=car.speed<.12f&&left>.3f&&retreat14<=0?block14+dt*(signal<1.2f?.18f:queue||yields?.3f:held?.5f:1):Mathf.Max(0,block14-dt*4);
            if(!roam14&&stop14-s14<.14f){stand14=true;car.speed=0;block14=0;}
            var faceWas=car.forward;
            Pose14(car);
            // Not against the player standing beside it: straight on first and back to the line later, or not at all.
            bool Touches()=>near&&Skin14(car,player)<Mathf.Min(.3f,skin-.0005f);
            bool held14=false;
            if(Touches()){
                slip14=slipWas;slipYaw14=yawWas;pass14=passWas;Pose14(car);
                if(Touches()&&meters>0){
                    // Straight on as it stands, so that the tail does not swing out; back to the line when clear.
                    slip14+=lane+dir*meters-car.lane;slipYaw14+=Angle(Heading(car.forward),Heading(faceWas));Pose14(car);
                }
                if(Touches()){slip14=slipWas;slipYaw14=yawWas;s14-=meters;car.traveled-=back?-meters:meters;car.speed=0;car.braking=true;Pose14(car);held14=true;}
            }
            // Held by the player beside it: wait, sound the horn once, then back away and come round wider.
            if(held14)touch14+=dt;else if(car.speed>1){touch14=0;tooted14=false;}
            if(touch14>2&&!tooted14){tooted14=true;Sound(car,1,.8f);}
            if(touch14>4&&retreat14<=0){touch14=2;retreat14=3;}
            if(Crash8On){Crash8Round(car);Crash8Offset(car,meters,dt);}
            car.stuck=car.speed<.1f&&!stand14&&retreat14<=0?car.stuck+dt:0;
            if(testing&&block14>19)stuckWhy14=FormattableString.Invariant($"wait {wait} queue {queue} held {held} firm {firm} signal {signal:F1} following {following:F1} pace {pace:F1} stop {stop:F1} crash8 {car.crash8} halt {halt14} back {back}");
            // Do not convert a queue into a pickup stop in the passing lane.
            if(!car.wreck124.passing&&car.wreck124.site==0&&(block14>45||block14>20&&was<=20)){
                block14=Mathf.Min(block14,20.01f);Blocked14(car);
            }
            // Halted against a parked car after all: back a few metres and lay the line again, twice. After that the
            // count of standing still finds another way (Blocked14), at its own spacing.
            if(halt14=="parked car")parked14+=dt;else if(car.speed>1)parked14=0;
            if(parked14>5&&retreat14<=0&&!replanning14&&!stand14&&car.crash8Swerve==0){   // a line laid from a swerving car would swerve twice
                parked14=0;
                if((car.lane-parkedAt14).sqrMagnitude>12*12){parkedAt14=car.lane;parkedTries14=0;}
                if(testing)Debug.Log(FormattableString.Invariant($"AMHERST phone14 parked car in the way at {car.lane.x:F1},{car.lane.y:F1} on {car.road.name}, try {parkedTries14+1}")+Near14(car));
                if(parkedTries14<2){parkedTries14++;retreat14=4;relay14=true;}
            }
        }
        // Metres from the side of the car to a point, below zero inside.
        static float Skin14(Neighbor car,Vector2 p){
            var d=p-car.lane;
            return Mathf.Max(Mathf.Abs(Vector2.Dot(d,car.forward))-BodyLength(car)*.5f,Mathf.Abs(Vector2.Dot(d,Right14(car.forward)))-BodyWidth(car)*.5f);
        }
        bool Behind14(Neighbor car){
            for(int j=0;j<traffic.Count;j++){
                var o=traffic[j];
                if(o==car||o.speed<1.5f||Vector2.Dot(o.forward,car.forward)<.7f)continue;
                var rel=o.lane-car.lane;
                float along=Vector2.Dot(rel,car.forward),across=Vector2.Dot(rel,Right14(car.forward));
                if(along<2&&along>-8-o.speed*2.6f&&across<-.4f&&across>-6)return true;
            }
            return false;
        }
        // How far along its line the player's own car is in the way, by the bodies and not by their middles; -1 when it is not.
        // over: how far to shift the line to get by on the left; deep: half the length of the own car along the line.
        float OwnAhead14(Neighbor car,int at,out float over,out float deep)=>
            BodyAhead14(car,at,shellMap,shellForward,shellLength,shellWidth,.27f,out over,out deep);
        // The nearest parked car the body would really run into, by the measure that halts it: the kerbside ones
        // the lanes clear are not it.
        float ParkedAhead14(Neighbor car,int at,out float over,out float deep){
            float best=-1;over=deep=0;
            for(int i=0;i<parkedNear.Count;i++){
                var p=parkedNear[i];
                float gap=BodyAhead14(car,at,p.map,p.forward,p.length,p.width,-.125f,out float o,out float d);
                if(gap>=0&&(best<0||gap<best)){best=gap;over=o;deep=d;}
            }
            return best;
        }
        // Still on the road's width, and no other car or wall, where it would run while going by.
        bool PassRoom14(Neighbor car,float gap,float over,float deep){
            if(noPass14)return false;
            float reach=deep+BodyLength(car)*.5f;
            for(float g=Mathf.Max(0,gap-reach);g<=gap+reach;g+=1){
                var p=track14.Sample(s14+g,out float yaw,out int leg,out _);var f=Direction(yaw);var at=p+Right14(f)*over;
                var l=track14.legs[leg];var road=data.roads[l.road];int index=l.step>0?l.to:l.to+1;
                Vector2 a=road.points[index-1],ab=road.points[index]-a;
                float t=Mathf.Clamp01(Vector2.Dot(at-a,ab)/Mathf.Max(.01f,ab.sqrMagnitude));
                if(Vector2.Distance(at,a+ab*t)+body14.width*.5f>HalfRoad(road,index,t)||town.InBuilding(at-Right14(f)*(body14.width*.5f))||
                    ParkedHitsCar(at,f,body14.length,body14.width))return false;
            }
            return true;
        }
        float BodyAhead14(Neighbor car,int at,Vector2 map,Vector2 forward,float length,float width,float air,out float over,out float deep){
            over=deep=0;
            if((map-car.lane).sqrMagnitude>44*44)return -1;
            for(int k=0;k<PathSteps-1;k++){
                var a=pathPoint[at+k];var along=pathPoint[at+k+1]-a;
                float size=along.magnitude;
                if(size<.1f)return -1;
                var t=along/size;var rel=map-a;
                float d=Vector2.Dot(rel,t);
                if(d<0||d>size)continue;
                float turned=Mathf.Abs(Vector2.Dot(forward,Right14(t))),with=Mathf.Abs(Vector2.Dot(forward,t));
                float broad=(turned*length+with*width)*.5f,aside=Vector2.Dot(rel,Right14(t)),sum=broad+BodyWidth(car)*.5f;
                deep=(with*length+turned*width)*.5f;
                // The least air is that of SolidBlocks. Side by side already, it slides past.
                if(Mathf.Abs(aside)>sum+air||Mathf.Abs(aside)>=sum&&k*PathStep+d<deep+BodyLength(car)*.5f)continue;
                over=aside-sum-.45f;
                return k*PathStep+d;
            }
            return -1;
        }
        bool noPass14;                             // for the test of the turn round: no room to pass, anywhere
        // For the log, two cars face to face: metres each stands right of the road's middle (below zero, in the other
        // lane), and which of the town car's two rules holds it (DriveCar: QueueSpeed behind a car, never into a body).
        string Nose14(Neighbor car,Neighbor o){
            var rel=car.lane-o.lane;float ahead=Vector2.Dot(rel,o.forward),aside=Vector2.Dot(rel,Right14(o.forward));
            bool queue=ahead>0&&Mathf.Abs(aside)<=1.9f&&QueueSpeed(ahead,0)<=0;
            bool body=Overlap(o.lane+o.forward*.2f,o.forward,BodyLength(o),BodyWidth(o)+.1f,car.lane,car.forward,BodyLength(car),BodyWidth(car));
            return FormattableString.Invariant($"friend {Middle14(car):F1} m right of the middle, v {car.speed:F1}, pass {pass14:F1}, halt '{halt14}', still {block14:F0} s; town car {o.uid} {Side14(o.lane,o.forward,o.road,o.step>0?o.to:o.to+1):F1} m, v {o.speed:F1}, stands {o.stuck:F0} s, sees the friend {ahead:F1} m ahead {aside:F1} right: queue rule stops it {queue}, body rule {body}");
        }
        float Middle14(Neighbor car){
            track14.Sample(s14,out _,out int leg,out _);var l=track14.legs[leg];
            return Side14(car.lane,car.forward,data.roads[l.road],l.step>0?l.to:l.to+1);
        }
        static float Side14(Vector2 at,Vector2 forward,Road road,int index){
            index=Mathf.Clamp(index,1,road.points.Length-1);
            Vector2 a=road.points[index-1],ab=road.points[index]-a;
            return Vector2.Dot(at-a-ab*Mathf.Clamp01(Vector2.Dot(at-a,ab)/Mathf.Max(.01f,ab.sqrMagnitude)),Right14(forward));
        }
        // No way past what is ahead: round, by the three-point turn, once in one place.
        void TurnShort14(Neighbor car,float gap,string what){
            if(summon124Active)return;
            if(replanning14||(car.lane-turnedAt14).sqrMagnitude<=144||ride14.state==Ride14.OnTheWay&&shutAt14.Count>0)return;
            if(gap<11){retreat14=11-gap;return;}    // room to turn first
            turnedAt14=car.lane;
            if(testing)Debug.Log(FormattableString.Invariant($"AMHERST phone14 turns round short of {what} at {car.lane.x:F1},{car.lane.y:F1}, {gap:F1} m on")+Near14(car));
            var goal=!ride14.Wanted?new Goal14{roam=true}:ride14.state==Ride14.Riding||ride14.state==Ride14.Arriving?goalOf14:new Goal14{at=player,name="you"};
            StartCoroutine(Way14(goal,!ride14.Wanted,-1,true));
        }
        float touch14;bool tooted14;               // held by the player beside it
        // The player's own car stands in the lane: go round it when nobody comes the other way.
        float retreat14;                           // metres still to back up, to have room for that
        Neighbor yield14;float yieldFor14;         // the car it backed up for, and how long it gives it
        int backs14,backedUp14;float backAt14;
        float face14,yieldReach14=14;             // nose to nose: for how long; how far the car given way to may be
        float parked14;int parkedTries14;Vector2 parkedAt14;bool relay14;   // held by a parked car
        Vector2 turnedAt14;                                                 // where it last turned round short of one
        string locked14="";                        // for the test: where it stood for good, body against body
        void Round14(Neighbor car,float gap,float over,float deep){
            float half=BodyLength(car)*.5f,room=gap-deep-half-.4f;
            passWhy14="far";
            if(gap>24||over<-4.8f)return;
            if(-over>room*(car.speed>2.5f?.2f:.62f)){
                if(testing)passWhy14=FormattableString.Invariant($"no room: over {over:F2} in {room:F2}");
                if(car.speed<.1f&&retreat14<=0&&block14>1.5f)retreat14=Mathf.Clamp(-over/.62f-room+.4f,.5f,10);
                return;
            }
            var right=Right14(car.forward);
            for(int k=0;k<traffic.Count;k++){
                var o=traffic[k];
                if(o==car||o.deck!=car.deck)continue;
                var rel=o.lane-car.lane;
                float a=Vector2.Dot(rel,car.forward),b=Vector2.Dot(rel,right);
                if(Mathf.Abs(b-over)>2.1f)continue;
                // With us: only who is beside the own car or comes up on the left. Against us: anybody near enough to meet.
                if(Vector2.Dot(o.forward,car.forward)>.5f?Mathf.Abs(b)<1.2f?a<0||a>gap+deep+half*2+3:a<-6-o.speed*2||a>gap+deep+half*2+3:a<-5||a>44)continue;
                if(testing)passWhy14=FormattableString.Invariant($"car in the way {a:F0} ahead {b:F1} right v {o.speed:F1} ")+Held16(o);
                return;
            }
            // And along the line itself, where the road bends: nobody coming there, moving or standing.
            for(float g=0;g<=44;g+=2){
                var p=track14.Sample(s14+g,out float yaw,out _,out _);var f=Direction(yaw);p+=Right14(f)*over;
                foreach(var o in traffic)if(o!=car&&o.deck==car.deck&&Vector2.Dot(o.forward,f)<-.5f&&(o.lane-p).sqrMagnitude<2.1f*2.1f){
                    if(testing)passWhy14=FormattableString.Invariant($"car coming {g:F0} m on ")+Held16(o);
                    return;
                }
            }
            passWhy14="passing";retreat14=0;
            passWant14=over;passEnd14=s14+gap+deep+half+.8f;
        }
        // Nose to nose with a standing car neither would ever move, and ours is the one that gives way: out of its lane
        // after 3 s, back until it is in it again; in its lane after 6 s, back far enough for the other's way round.
        void FaceOff14(Neighbor car,Vector2 dir,int at,Overpasses.Deck level,float dt){
            Neighbor facing=null;
            if(car.speed<.2f&&retreat14<=0&&yield14==null&&!replanning14)
                foreach(var o in traffic){
                    if(o==car||o.deck!=level||o.speed>=.2f||Vector2.Dot(dir,o.forward)>-.7f)continue;
                    float gap=Ahead14(car,o.lane,at,2.3f);
                    if(gap>=0&&gap-(BodyLength(car)+BodyLength(o))*.5f<8){facing=o;break;}
                }
            if(facing==null){face14=0;return;}
            face14+=dt;
            bool wrong=pass14<-.5f||Middle14(car)<.5f;
            if(face14<(wrong?3:6))return;
            if(testing)Debug.Log("AMHERST phone14 nose to nose, gives way: "+Nose14(car,facing)+Near14(car));
            face14=0;backedUp14++;passWant14=0;
            yield14=facing;yieldFor14=20;yieldReach14=40;
            retreat14=pass14<-.5f?20:wrong?6:9;       // out on a pass, only until it is back in its lane (BackUp14)
        }
        // Straight back the way it came, at a walk, as far as nothing stands behind.
        // Turning across somebody's way: let them past first, for once nose to nose neither gets out.
        // Only while the way is still clear for them, and not for ever.
        // Not while it goes round a standing car in the other lane: there it has to get on.
        float gaveWay14;bool waited14;
        float GiveWay14(Neighbor car,Overpasses.Deck level,float dt){
            track14.Sample(s14,out float now,out _,out _);track14.Sample(s14+9,out float then,out _,out _);
            // Waited long enough: go, and do not begin again before the turn is done.
            if(gaveWay14>9)waited14=true;else if(gaveWay14<=1)waited14=false;
            if(Mathf.Abs(Angle(now,then))<.45f||waited14||pass14!=0||passWant14!=0){gaveWay14=Mathf.Max(0,gaveWay14-dt*.5f);return float.PositiveInfinity;}
            float first=float.PositiveInfinity;
            for(int j=0;j<traffic.Count;j++){
                var o=traffic[j];
                if(o==car||o.deck!=level||(o.lane-car.lane).sqrMagnitude>18*18||o.speed<.3f&&o.stuck>2||Vector2.Dot(o.forward,car.forward)>.7f)continue;
                bool open=true;
                for(float b=0;b<=9&&open;b+=1.5f)open=!Overlap(car.lane,car.forward,BodyLength(car)+.5f,BodyWidth(car)+.4f,o.lane+o.forward*b,o.forward,BodyLength(o),BodyWidth(o));
                if(!open)continue;
                for(float a=1;a<=9&&a<first;a+=1){
                    var at=track14.Sample(s14+a,out float turn,out _,out _);var way=Direction(turn);bool meet=false;
                    for(float b=0;b<=9&&!meet;b+=1.5f)meet=Overlap(at,way,BodyLength(car)+.5f,BodyWidth(car)+.4f,o.lane+o.forward*b,o.forward,BodyLength(o),BodyWidth(o));
                    if(meet){first=a;break;}
                }
            }
            if(float.IsPositiveInfinity(first)){gaveWay14=Mathf.Max(0,gaveWay14-dt*.5f);return first;}
            if(car.speed<.5f)gaveWay14+=dt;
            return Mathf.Sqrt(6*Mathf.Max(0,first-1.3f));
        }
        void BackUp14(Neighbor car,Vector2 dir,Overpasses.Deck level,float dt){
            float step=Mathf.Min(retreat14,1.2f*dt);
            var next=car.lane-dir*(step+.5f);
            bool free=!ParkedHitsCar(next,dir,body14.length,body14.width);
            string why=free?"":"parked car";
            for(int j=0;j<traffic.Count&&free;j++){free=traffic[j]==car||traffic[j].deck!=level||!Overlap(next,dir,body14.length,body14.width,traffic[j].lane,traffic[j].forward,BodyLength(traffic[j]),BodyWidth(traffic[j]));
                if(!free&&testing)why=FormattableString.Invariant($"town car {traffic[j].uid} at {traffic[j].lane.x:F1},{traffic[j].lane.y:F1} heading {Heading(traffic[j].forward):F2} v {traffic[j].speed:F1}");}
            for(int x=-1;x<=1&&free;x++)free=!town.InBuilding(next-dir*(body14.length*.5f)+Right14(dir)*(x*body14.width*.5f));
            bool Behind(Vector2 p){var d=p-next;return Mathf.Abs(Vector2.Dot(d,Right14(dir)))<body14.width*.5f+.3f&&Mathf.Abs(Vector2.Dot(d,dir))<body14.length*.5f+.5f;}
            for(int w=0;w<Valley.WalkerCount&&w<Valley.Walkers.Length&&free;w++)free=!Behind(Valley.Walkers[w].map);
            if(!aboard14&&level==floor&&Behind(player))free=false;
            bool Own(Vector2 p,Vector2 f)=>walking&&parkFloor==level&&Overlap(p,f,body14.length,body14.width,shellMap,shellForward,shellLength,shellWidth);
            if(free&&Own(next,dir)){free=false;why="own car";}
            if(!free){
                if(testing)Debug.Log(FormattableString.Invariant($"AMHERST phone14 cannot back up at {car.lane.x:F1},{car.lane.y:F1}, {retreat14:F1} m short: ")+(why==""?"building or person":why)+Near14(car));
                retreat14=0;return;
            }
            retreat14-=step;s14-=step;car.traveled-=step;
            // Out on a pass, it steers back in as soon as nothing stands beside it there; a metre more and it waits.
            if(pass14<0){
                var p=track14.Sample(s14,out float yaw,out _,out _);var f=Direction(yaw);
                float nearer=Mathf.Min(0,pass14+step*.62f);var q=p+Right14(f)*nearer;
                if(!ParkedHitsCar(q,f,body14.length,body14.width)&&!Own(q,f)){pass14=nearer;if(nearer==0)retreat14=Mathf.Min(retreat14,1);}
            }
        }
        string passWhy14="";
        // For the test's log: where the player's own car lies from the friend's, ahead and to the right.
        string OwnCar14(Neighbor car){
            var rel=shellMap-car.lane;var right=Right14(car.forward);
            return FormattableString.Invariant($"own car {Vector2.Dot(rel,car.forward):F2} ahead {Vector2.Dot(rel,right):F2} right turned {Angle(Heading(car.forward),Heading(shellForward)):F2} size {shellLength:F2}x{shellWidth:F2}, gap {BoxGap(car.lane,car.forward,BodyLength(car),BodyWidth(car),shellMap,shellForward,shellLength,shellWidth,out _):F2}; side {sideNow14:F2} slip {Vector2.Dot(slip14,right):F2} pass {pass14:F2} {passWhy14}");
        }
        // Nothing has moved for a good while, and it is not a red light.
        void Blocked14(Neighbor car){
            if(summon124Active){summon124Blocked=true;return;}
            float d=Vector2.Distance(car.lane,player);
            bool seen=Valley.Visible(data.spans.Position(car.lane,car.deck,.9f),5);
            if(halt14=="car beside"&&locked14=="")locked14=FormattableString.Invariant($"20 s at {car.lane.x:F0},{car.lane.y:F0}, {ride14.state}");
            if(testing)Debug.Log(FormattableString.Invariant($"AMHERST phone14 blocked at {car.lane.x:F0},{car.lane.y:F0} s {s14:F0} of {stop14:F0} {ride14.state}, {d:F0} m off, seen {seen}: {stuckWhy14}; {OwnCar14(car)}"));
            switch(ride14.state){
                case Ride14.OnTheWay:
                    shutAt14.Add(car.lane+car.forward*12);
                    // Three times is enough: the friend says so, and the ride is over.
                    if(shutAt14.Count>=Tries14&&d>=90){ride14.Fail("stuck");break;}
                    if(!seen&&d>70||d>260)StartCoroutine(Fetch14(true));
                    else if(d<90){
                        // Close enough: wait right there.
                        stand14=doubled14=true;car.speed=0;stop14=s14;sideStop14=0;sideFrom14=0;
                        if(d>25){meet14=car.lane;meetAt14=Corner14(car.lane);Say14(L=>L.blocked,true,meetAt14);}
                    }else{track14.Sample(s14+8,out _,out int leg,out _);Detour14(roads14.Segment(track14.legs[leg]));}
                    break;
                case Ride14.Riding:
                    if(++shutRiding14>=Tries14){
                        // No way through with the player on board: this is as far as it goes.
                        run14++;replanning14=pending14=roam14=soon14=false;
                        stand14=doubled14=true;car.speed=0;stop14=s14;sideStop14=0;sideFrom14=0;shutRiding14=0;break;
                    }
                    {track14.Sample(s14+8,out _,out int leg,out _);StartCoroutine(Way14(goalOf14,false,roads14.Segment(track14.legs[leg])));break;}
                default:{track14.Sample(s14+8,out _,out int leg,out _);StartCoroutine(Way14(goalOf14,true,roads14.Segment(track14.legs[leg])));break;}
            }
        }
        void Detour14(int avoid){
            var g=new Goal14{at=player,name="you"};
            StartCoroutine(Way14(g,false,avoid));
        }

        // ------------------------------------------------------------ once a frame, after the traffic has moved
        void CarTick14(float dt){
            var car=rideCar14;
            if(car==null)return;
            if(!traffic.Contains(car)||Wreck31Dead(Wreck31Traffic(car))){
                if(ride14.Wanted)ride14.Fail("crash");
                if(aboard14&&bus30Seat==null)Eject14();
                Leave14();
                return;
            }
            // A stranded body can outlast its booking. Keep it off the next call.
            if(!ride14.Wanted&&car.crash8!=0&&crash8Cars[car.crash8-1].wreck){
                var body=crash8Cars[car.crash8-1];
                body.car=null;body.parked=true;car.crash8=0;
                if(!coop16Client){
                    body.wreck31Key=--wreck31Abandoned;
                    Wreck31Move(Wreck31Phone(Coop16Me),body.wreck31Key);
                }
                Leave14();
                return;
            }
            if(car.crash8!=0)loose14=true;
            remain14=track14==null?0:Mathf.Max(0,stop14-s14);
            if(!ride14.Wanted){
                float d=Vector2.Distance(car.lane,player);
                bool seen=Valley.Visible(data.spans.Position(car.lane,car.deck,.9f),5);
                if(!seen&&d>(block14>8?30:60)||d>650){
                    if(seen&&d<230)vanishSeen14++;
                    vanished14=FormattableString.Invariant($"{d:F0} m {(seen?"seen":"unseen")}");
                    Leave14();
                }else if(stand14&&car.crash8==0&&!replanning14&&ride14.time>1.6f)StartCoroutine(Way14(new Goal14{roam=true},true));
            }
        }
        // The town was refilled after a jump of the player: the car keeps its place if that is near.
        void CarReset14(){
            var car=rideCar14;
            if(car==null)return;
            bool wanted=ride14.state==Ride14.OnTheWay||ride14.state==Ride14.Waiting||aboard14;
            if(!wanted||car.crash8!=0||(car.lane-player).sqrMagnitude>420*420){
                Leave14();
                if(ride14.state==Ride14.OnTheWay||ride14.state==Ride14.Waiting)ride14.Fail("noRoad");
                else if(ride14.state==Ride14.Riding||ride14.state==Ride14.Arriving)ride14.Clear();
                return;
            }
            for(int i=traffic.Count-1;i>=0;i--)if(traffic[i]==car||(traffic[i].lane-car.lane).sqrMagnitude<13*13)traffic.RemoveAt(i);
            while(traffic.Count>=PoolCars)traffic.RemoveAt(traffic.Count-1);
            car.crash8=0;car.ride14=true;traffic.Add(car);Pose14(car);PublishCars();SubmitCars(0);
        }
        int Minutes14()=>Mathf.Max(1,Mathf.CeilToInt(remain14/8.2f/60));
    }
}
