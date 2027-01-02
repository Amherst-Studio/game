using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // Living traffic. Cars keep the verified lane-length motion model of
    // Traffic.cs; this adds density by road, district and hour, turns at
    // junctions, queuing, giving way and an overlap guard. All storage is
    // allocated in TrafficStart. Every choice comes from Valley.Hash01.
    public sealed partial class Homecoming
    {
        partial class Neighbor {
            internal float shift71,drift71,rate71,review71,target71;
            public int uid;
            public int away23;             // the uid while the driver is out of the car (Drivers23.cs)
            // Chosen way through the next node ahead on this road.
            internal int exitBlock99,returnNode99=-1,returnTo99;
            public int planAt=-1,planNode=-1,exitTo,exitStep,turnKind;
            public Road exit;
            public bool planned,curving,braking,gone,held;
            // Turn path: a cubic between the two lane poses, by arc length.
            public Vector2 c0,c1,c2,c3,exitPosition,nodePoint;
            public readonly float[] arc=new float[CurveSteps+1];
            public float along,planDistance,offset,factor,stuck,waited,cap;
            public int holding=-1,want=-1;
            public float wantSince;
            public TrafficWait meeting;
            internal string waitReason62;
            internal int waitUid62;
            internal int walker100;
            internal float stream100,lastYield100,passTo100;
            internal readonly WalkWait100[] walkers100=new WalkWait100[FolkCapacity];
            public void Fresh(){
                stream100=lastYield100=passTo100=0;
                signal440=limit440=float.PositiveInfinity;annoyed440=blocked440=0;held=false;away23=blocker440=0;violation440=null;until440=lastBlock440=0;walker100=-1;
                approaching82=false;
                returnNode99=-1;exitBlock99=0;
                planAt=planNode=holding=want=-1;exit=null;planned=curving=braking=gone=false;
                along=stuck=waited=0;meeting=default;traveled=0;speed=0;startSpeed=0;deck=null;driver.Fresh71();
                shift71=drift71=rate71=target71=review71=0;
                StreamFresh();SolidFresh();
                duty22=Duty22.None;flash22=false;pull22=0;grow22=1;
                manners22=default;bus30Leg=-1;bus30Next=0;
            }
        }
        internal struct WalkWait100 {
            internal int id,car;
            internal float last,edge,still;
        }
        const int PoolCars=52,CurveSteps=16,PathSteps=13;
        static int LiveCars=>StreetLife?38:28;
        const float PathStep=3,OneLaneOffset=1.5f;
        struct RoadLink { public int road,index; }
        struct RoadNode { public Vector2 point; public int first,count,legs; }
        bool trafficLive;
        bool Living=>trafficLive&&!Valley.Failed(Valley.Sys.Traffic);
        readonly Dictionary<Vector2,int> nodeIds=new Dictionary<Vector2,int>(48000);
        RoadNode[] roadNodes;
        RoadLink[] roadLinks;
        readonly Dictionary<Vector2Int,List<RoadLink>> roadCells=new Dictionary<Vector2Int,List<RoadLink>>();
        Neighbor[] carPool;
        Neighbor carProbe;
        readonly Vector2[] pathPoint=new Vector2[PoolCars*PathSteps],pathDir=new Vector2[PoolCars*PathSteps];
        struct FollowingSegment {
            public float length;
            public Vector2 tangent;
        }
        readonly FollowingSegment[] followingSegments=new FollowingSegment[PathSteps-1];
        const int SiteLimit=6000;
        readonly RoadLink[] sites=new RoadLink[SiteLimit];
        readonly float[] siteWeight=new float[SiteLimit];
        const int ChoiceLimit=32;
        readonly RoadLink[] choice=new RoadLink[ChoiceLimit];
        readonly int[] choiceStep=new int[ChoiceLimit],choiceKind=new int[ChoiceLimit];
        readonly float[] choiceWeight=new float[ChoiceLimit];
        float trafficClock,spawnClock,densityClock,retireClock;
        // Cost probe only: cars hold still while draw settings are compared.
        bool frozenTraffic,hiddenTraffic;
        int spawnSerial,carSerial,carDraw440,trafficTarget;
        int NextCar440(){
            // At most one skip per live car, plus the zero reserved on the wire.
            while(true){
                carSerial=unchecked(carSerial+1)&int.MaxValue;
                int id=carSerial&65535;
                if(id==0||rideCar14!=null&&(rideCar14.uid&65535)==id)continue;
                bool used=false;
                foreach(var car in traffic)if((car.uid&65535)==id){used=true;break;}
                if(!used)return carSerial;
            }
        }
        // Running totals, read by the probe.
        int wentStraight,wentLeft,wentRight,retiredCars,spawnedCars;
        Vector2 countAt;float countRadius=float.PositiveInfinity;

        partial void TrafficStart(){
            if(data==null||data.roads==null||data.controls==null){Debug.LogError("AMHERST traffic has no road data: the streets stay empty");return;}
            BuildRoadGraph();
            carPool=new Neighbor[PoolCars];
            for(int i=0;i<PoolCars;i++)carPool[i]=new Neighbor();
            carProbe=new Neighbor();
            traffic.Capacity=Mathf.Max(traffic.Capacity,64);
            town.passing.Capacity=Mathf.Max(town.passing.Capacity,64);
            town.FleetSizes(Valley.CarLength,Valley.CarWidth);
            rareSchedule78.Start78(System.Environment.TickCount);
            // Build the shared rows before the first chase.
            for(int shape79=0;shape79<tune18Kind.Length;shape79++)if(!Rally21.Is(shape79))Tune18Row(shape79);
            trafficLive=true;Valley.CarsOwned=true;
            SolidStart();
            Bus30Start();
            FillStreets();
            int junctions=0;
            foreach(var n in roadNodes)if(n.legs>=3)junctions++;
            Debug.Log($"AMHERST traffic ready: {roadNodes.Length} road nodes, {junctions} junctions, {traffic.Count} cars, target {trafficTarget}");
            if(Valley.Probe("-trafficProbe"))Debug.Log("AMHERST traffic probe armed");
        }
        int steps268TrafficFilled=-1;
        partial void TrafficReset(){
            if(!Living)return;
#if AMHERST_TESTS
            long part312=Load13.Begin();
#endif
            SolidClear(coop16On);
#if AMHERST_TESTS
            Load13.Next(Load13.Clear312,ref part312);
#endif
            FillStreets();
#if AMHERST_TESTS
            part312=Load13.Begin();
#endif
            // At a solo flight cut the player is on foot high in the air; SolidStep places
            // kinematic traffic colliders on the next tick.
            if(Flight301Solo&&Flight259Cut)SolidShell();
            else SolidPlace();
#if AMHERST_TESTS
            Load13.End(Load13.Place312,part312);
#endif
            if(Flying44&&!Coop16Runs&&Flight259Cut)steps268TrafficFilled=Time.frameCount;
        }
        partial void TrafficDispose(){ Rage27Reset();Valley.CarsOwned=false;Valley.CarCount=0;SolidDispose(); }

        void BuildRoadGraph(){
            lanes71=new Layout71[data.roads.Length];
            streetClass=new Dictionary<string,int>();
            var lists=new List<List<RoadLink>>(48000);
            var points=new List<Vector2>(48000);
            foreach(var road in data.roads){
                string name=road.name??"";
                if(!streetClass.TryGetValue(name,out int high)||road.type>high)streetClass[name]=road.type;
                if(road.type<1||road.points.Length<2||System.Array.IndexOf(data.spans.buried,road.id)>=0)continue;
                lanes71[road.id]=LayoutFor71(road);
                SideOffset(road);
                for(int i=0;i<road.points.Length;i++){
                    var p=road.points[i];
                    if(!nodeIds.TryGetValue(p,out int id)){
                        nodeIds.Add(p,id=lists.Count);lists.Add(new List<RoadLink>(2));points.Add(p);
                    }
                    lists[id].Add(new RoadLink{road=road.id,index=i});
                    if(i==0)continue;
                    var key=WorldData.Cell((road.points[i-1]+p)*.5f);
                    if(!roadCells.TryGetValue(key,out var cell))roadCells.Add(key,cell=new List<RoadLink>());
                    cell.Add(new RoadLink{road=road.id,index=i});
                }
            }
            roadNodes=new RoadNode[lists.Count];
            var flat=new List<RoadLink>(64000);
            for(int n=0;n<lists.Count;n++){
                int legs=0;
                foreach(var link in lists[n]){
                    var line=data.roads[link.road].points;
                    if(link.index>0)legs++;
                    if(link.index<line.Length-1)legs++;
                }
                roadNodes[n]=new RoadNode{point=points[n],first=flat.Count,count=lists[n].Count,legs=legs};
                flat.AddRange(lists[n]);
            }
            roadLinks=flat.ToArray();
            IndexOpposite99();
        }
        int NodeAt(Vector2 p)=>nodeIds.TryGetValue(p,out int id)?id:-1;
        // A way that runs out without meeting any other street.
        bool DeadEnd(Road road,int index,int step){
            var line=road.points;
            float length=0;
            for(int i=index+step;i>=0&&i<line.Length;i+=step){
                length+=Vector2.Distance(line[i],line[i-step]);
                int n=NodeAt(line[i]);
                if(n>=0&&(roadNodes[n].legs>=3||roadNodes[n].count>1))return false;
                if(length>260)return false;
            }
            return true;
        }
        static float ClassWeight(int type)=>type>=4?1.3f:type==3?1:type==2?.6f:.2f;

        // ------------------------------------------------------------ density
        static float HourFactor(float h){
            // Rush 7-9 and 16-18, steady by day, nearly empty around 3.
            if(h<4)return Mathf.Lerp(.15f,.05f,h/3);
            if(h<5.5f)return .08f;
            if(h<7)return Mathf.Lerp(.15f,1,(h-5.5f)/1.5f);
            if(h<=9)return 1;
            if(h<10)return Mathf.Lerp(1,.7f,h-9);
            if(h<15)return .7f;
            if(h<16)return Mathf.Lerp(.7f,1,h-15);
            if(h<=18)return 1;
            if(h<19.5f)return Mathf.Lerp(1,.55f,(h-18)/1.5f);
            if(h<22)return .42f;
            return Mathf.Lerp(.42f,.15f,(h-22)/2);
        }
        // The main roads fill up at going-to-work and going-home time.
        static float Rush(float h)=>!StreetLife?1:1+.25f*Mathf.Max(Mathf.Clamp01(1-Mathf.Abs(h-8)/1.6f),Mathf.Clamp01(1-Mathf.Abs(h-17)/1.8f));
        struct RoadLengths312 { internal float arterial,collector,local; }
        RoadLengths312 MeasureRoads312(Vector2 player){
            float arterial=0,collector=0,local=0;
            var centre=WorldData.Cell(player);
            for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++){
                if(!roadCells.TryGetValue(centre+new Vector2Int(i,j),out var list))continue;
                for(int k=0;k<list.Count;k++){
                    var road=data.roads[list[k].road];
                    var a=road.points[list[k].index-1];var b=road.points[list[k].index];
                    if(((a+b)*.5f-player).sqrMagnitude>300*300)continue;
                    float length=Vector2.Distance(a,b);
                    if(road.type>=3)arterial+=length;else if(road.type==2)collector+=length;else local+=length;
                }
            }
            return new RoadLengths312{arterial=arterial,collector=collector,local=local};
        }
        int DensityTarget()=>DensityTargetFor(player,Flight312Ready?flight312Lengths:MeasureRoads312(player));
        int DensityTargetFor(Vector2 at,RoadLengths312 lengths){
            float arterial=lengths.arterial,collector=lengths.collector,local=lengths.local;
            var district=DistrictOf(at);
            float busy=district==Valley.District.Downtown?1.2f:district==Valley.District.Commercial?1.35f:
                district==Valley.District.College||district==Valley.District.Campus?1.1f:
                district==Valley.District.Woods||district==Valley.District.Rural?.75f:1;
            float peak=Mathf.Clamp((StreetLife?arterial/52+collector/105+local/800:arterial/70+collector/120+local/550)*busy,arterial+collector+local>200?3:0,LiveCars);
            float wanted=peak*HourFactor(Valley.Hour)*Mathf.Clamp01(Valley.Quality)*Rush(Valley.Hour);
            return Mathf.Min(LiveCars,Mathf.RoundToInt(wanted));
        }

        // ------------------------------------------------------------ spawning
        const int Flight312Done=5;
        struct Flight325Car {
            public Road road;
            public int step,to,type,color;
            public Vector2 position,lane,forward;
            public Overpasses.Deck deck;
            public float offset,shift71,speed,corridorAt;
            public bool stream,inStream,sameWay;
        }
        readonly RoadLink[] flight312Sites=new RoadLink[SiteLimit];
        readonly float[] flight312Weights=new float[SiteLimit];
        readonly StreamSegment[] flight325Stream=new StreamSegment[StreamSegments];
        readonly Flight325Car[] flight325Cars=new Flight325Car[PoolCars];
        RoadLengths312 flight312Lengths;
        Vector2 flight312Map;
        int flight312Stage,flight312Count;
        int flight325StreamCount,flight325StreamType,flight325WantOwn,flight325WantOncoming;
        int flight325Target,flight325Count,flight325StreamIndex,flight325TryIndex,flight325SpawnSerial,flight325StreamDraw;
        bool flight312Night;
        // Switch30Prepare can nudge a first landing by up to ~3.8 m.
        bool Flight312Ready=>flight312Stage>=2&&Flight301Solo&&Flight259Cut&&traveler==Switch30Target&&(player-flight312Map).sqrMagnitude<=16;
        bool Flight325Ready=>flight312Stage==Flight312Done&&Flight312Ready&&!trafficNone&&flight312Night==(Valley.Hour<6||Valley.Hour>22);
        // Spread road survey, stream trace, and spawn placement across climb frames (<= 0.45 ms each).
        void Flight312Survey(Vector2 at){
            if(flight312Stage==0){
                flight312Map=at;
                flight312Lengths=MeasureRoads312(at);
                flight325Count=flight325StreamCount=0;
                flight312Stage=1;
            }else if(flight312Stage==1){
                flight312Night=Valley.Hour<6||Valley.Hour>22;
                flight312Count=GatherSites(20,285,flight312Map,flight312Sites,flight312Weights);
                flight312Stage=2;
            }else if(flight312Stage==2){
                if(town.Tile(flight312Map)==null)return;
                var landing=Switch30Lives[Switch30Target];
                var deck=landing.layer>0?data.spans.At(flight312Map):null;
                TraceStreamAt(flight312Map,landing.yaw,town.Street(flight312Map,deck),flight325Stream,out flight325StreamCount,out flight325StreamType);
                flight325Target=StreamTargetFor(DensityTargetFor(flight312Map,flight312Lengths),flight325Stream,flight325StreamCount,flight325StreamType,out flight325WantOwn,out flight325WantOncoming);
                flight325Count=flight325StreamIndex=flight325TryIndex=0;
                flight325SpawnSerial=spawnSerial;
                flight325StreamDraw=streamDraw;
                flight312Stage=3;
            }else if(flight312Stage==3){
                int total=Mathf.Max(flight325WantOwn,flight325WantOncoming);
                if(flight325StreamCount>0&&total>0){
                    double until=Time.realtimeSinceStartupAsDouble+.00045;
                    while(flight325StreamIndex<total){
                        int i=flight325StreamIndex++;
                        for(int side=0;side<2;side++){
                            bool same=side==0;
                            int want=same?flight325WantOwn:flight325WantOncoming;
                            if(i>=want)continue;
                            float first=same?24:18,gap=(same?250f:280f)/want;
                            for(int attempt=0;attempt<4;attempt++)
                                if(Flight325StreamSpawn(first+gap*i+Valley.Hash01(++flight325StreamDraw,side)*gap*.45f+attempt*7,same))break;
                        }
                        if(flight325StreamIndex<total&&Time.realtimeSinceStartupAsDouble>=until)return;
                    }
                    if(flight325WantOwn>2)Flight325StreamSpawn(-60,true);
                }
                flight312Stage=4;
            }else if(flight312Stage==4){
                double until=Time.realtimeSinceStartupAsDouble+.00045;
                while(flight325TryIndex<900&&flight325Count<flight325Target){
                    Flight325TrySpawn(flight312Count);
                    flight325TryIndex++;
                    if((flight325TryIndex&7)==0&&Time.realtimeSinceStartupAsDouble>=until)return;
                }
                flight312Stage=Flight312Done;
            }
        }
        bool Flight325StreamSpawn(float at,bool same){
            for(int k=0;k<flight325StreamCount;k++){
                ref var s=ref flight325Stream[k];
                if(at<s.at||at>s.at+s.length||s.length<1)continue;
                var road=data.roads[s.road];
                if(road.type<2)continue;
                int to=same?s.b:s.a,step=same?s.b-s.a:s.a-s.b;
                int only=data.controls.direction[road.id];
                if(only!=0&&only!=step)continue;
                if(!Flight325PlanAt(road,step,to,Vector2.Lerp(s.from,s.to,(at-s.at)/s.length),true,out int idx))continue;
                ref var car=ref flight325Cars[idx];
                car.inStream=true;car.sameWay=same;car.corridorAt=at;car.speed=9;
                return true;
            }
            return false;
        }
        bool Flight325TrySpawn(int count){
            if(count==0||flight325Count>=PoolCars)return false;
            int serial=++flight325SpawnSerial;
            float total=flight312Weights[count-1];
            float pick=Valley.Hash01(serial,7919)*total;
            int lo=0,hi=count-1;
            while(lo<hi){int mid=(lo+hi)/2;if(flight312Weights[mid]<pick)lo=mid+1;else hi=mid;}
            var road=data.roads[flight312Sites[lo].road];
            int end=flight312Sites[lo].index;
            int step=data.controls.direction[road.id];
            if(step==0){
                int balance=0;
                for(int i=0;i<flight325Count;i++)if(flight325Cars[i].road==road)balance+=flight325Cars[i].step;
                step=balance==0?(Valley.Hash01(serial,104729)<.5f?1:-1):balance>0?-1:1;
            }
            int to=step>0?end:end-1,from=to-step;
            Vector2 a=road.points[from],b=road.points[to];
            float length=Vector2.Distance(a,b);
            if(length<1)return false;
            var p=Vector2.Lerp(a,b,.1f+.8f*Valley.Hash01(serial,611953));
            return Flight325PlanAt(road,step,to,p,false,out _)||
                data.controls.direction[road.id]==0&&Flight325PlanAt(road,-step,from,p,false,out _);
        }
        bool Flight325PlanAt(Road road,int step,int to,Vector2 p,bool streamed,out int index){
            index=-1;
            if(trafficNone||data.controls.direction[road.id]==-step)return false;
            int from=to-step;
            if(flight325Count>=PoolCars||from<0||from>=road.points.Length||to<0||to>=road.points.Length)return false;
            Vector2 a=road.points[from],b=road.points[to];
            // Add 4 m clearance so Switch30Prepare's foot nudge keeps cars outside the minimum radius.
            float distance=Vector2.Distance(p,flight312Map);
            if(distance<(streamed?18:28))return false;
            int na=NodeAt(a),nb=NodeAt(b);
            if(na>=0&&roadNodes[na].legs>=3&&Vector2.Distance(p,a)<14)return false;
            if(nb>=0&&roadNodes[nb].legs>=3&&Vector2.Distance(p,b)<14)return false;
            if(!streamed&&DeadEnd(road,from,step))return false;
            int draw=unchecked(carDraw440+flight325Count+1)&int.MaxValue;
            int seed=unchecked(road.id*8317+draw*2381)&int.MaxValue;
            int type=Cars18.Pick(seed),color=(seed/23)%12;
            var layout=lanes71[road.id];
            float shift71=layout.count71>1&&Valley.Hash01(draw,731)<.35f?layout.pitch71*(1+draw%(layout.count71-1)):0;
            float offset=SideOffset(road);
            carProbe.road=road;carProbe.step=step;carProbe.to=to;carProbe.position=p;
            carProbe.type=type;carProbe.duty22=Duty22.None;carProbe.offset=offset;
            carProbe.shift71=shift71;carProbe.drift71=0;
            var lane=TrafficLane(carProbe,p,to,out var forward);
            carProbe.shift71=0;
            if(!SpawnClear440(lane,forward,3.6f))return false;
            var rel=flight312Map-lane;
            float ahead=Vector2.Dot(rel,forward);
            if(Mathf.Abs(rel.x*forward.y-rel.y*forward.x)<2.5f&&ahead>-14&&ahead<(streamed?22:34))return false;
            float len=Valley.CarLength[type%Valley.CarLength.Length],wid=Valley.CarWidth[type%Valley.CarWidth.Length];
            for(int i=0;i<flight325Count;i++){
                ref var other=ref flight325Cars[i];
                var gap=other.lane-lane;
                float olen=Valley.CarLength[other.type%Valley.CarLength.Length],owid=Valley.CarWidth[other.type%Valley.CarWidth.Length];
                if(gap.sqrMagnitude<12*12&&(Mathf.Abs(Vector2.Dot(other.forward,forward))<.98f||
                    Mathf.Abs(gap.x*forward.y-gap.y*forward.x)<(wid+owid)*.5f+.55f||
                    Overlap(lane,forward,len+1,wid+.5f,other.lane,other.forward,olen,owid)))return false;
                if(Vector2.Dot(other.forward,forward)>.7f&&gap.sqrMagnitude<28*28&&
                   Mathf.Abs(gap.x*forward.y-gap.y*forward.x)<2.4f)return false;
            }
            if(data.boltwood?.Opening(lane,3)==true||Rally21Closed(lane,6))return false;
            index=flight325Count++;
            flight325Cars[index]=new Flight325Car{
                road=road,step=step,to=to,type=type,color=color,
                position=p,lane=lane,forward=forward,
                deck=data.spans.ForRoad(lane,road.id),
                offset=offset,shift71=shift71,speed=streamed?10:7,stream=streamed
            };
            return true;
        }
        void Flight325Commit(){
            streamCount=flight325StreamCount;
            streamType=flight325StreamType;
            streamWantOwn=flight325WantOwn;
            streamWantOncoming=flight325WantOncoming;
            if(streamCount>0)System.Array.Copy(flight325Stream,streamPath,streamCount);
            trafficTarget=flight325Target;
            Valley.TrafficCap=trafficTarget;
            spawnSerial=flight325SpawnSerial;
            streamDraw=flight325StreamDraw;
            if(StreetLife)ParkedFill();
            fillCursor312=0;
            try{
                for(int i=0;i<flight325Count&&traffic.Count<PoolCars;i++){
                    ref var s=ref flight325Cars[i];
                    var rel=player-s.lane;
                    float ahead=Vector2.Dot(rel,s.forward);
                    if(Mathf.Abs(rel.x*s.forward.y-rel.y*s.forward.x)<2.5f&&ahead>-14&&ahead<(s.stream?22:34))continue;
                    bool copNear=false;
                    foreach(var cop in street13Cops)if(cop!=null&&cop.on&&(cop.map-s.lane).sqrMagnitude<12*12){copNear=true;break;}
                    if(copNear)continue;
                    var car=FreeCar();
                    if(car==null)break;
                    car.Fresh();
                    carDraw440++;car.uid=NextCar440();
                    car.road=s.road;car.step=s.step;car.to=s.to;car.position=s.position;
                    car.type=s.type;car.color=s.color;car.factor=1;
                    car.target71=car.shift71=s.shift71;
                    car.offset=s.offset;car.stream=s.stream;
                    car.inStream=s.inStream;car.sameWay=s.sameWay;car.corridorAt=s.corridorAt;
                    car.lane=s.lane;car.forward=s.forward;
                    car.speed=car.startSpeed=s.speed;
                    car.deck=s.deck;car.duty22=Duty22.None;
                    try{SpawnManners22(car);}catch(System.Exception e){MannersFault22(e);}
                    if(rareDriveDue78)RareDrive78(car,rel);
                    traffic.Add(car);spawnedCars++;
#if AMHERST_TESTS
                    Hitch36.Current?.Vehicle(car.type);
#endif
                    if(mannersLive22)try{FarmLine22(car);}catch(System.Exception e){MannersFault22(e);}
                }
            }finally{fillCursor312=-1;}
        }
        int GatherSites(float near,float far)=>GatherSites(near,far,player,sites,siteWeight);
        int GatherSites(float near,float far,Vector2 player,RoadLink[] sites,float[] siteWeight){
            int n=0;float total=0;
            var centre=WorldData.Cell(player);
            int reach=Mathf.CeilToInt(far/WorldData.Size);
            bool night=Valley.Hour<6||Valley.Hour>22;
            for(int i=-reach;i<=reach;i++)for(int j=-reach;j<=reach;j++){
                if(!roadCells.TryGetValue(centre+new Vector2Int(i,j),out var list))continue;
                for(int k=0;k<list.Count&&n<SiteLimit;k++){
                    var road=data.roads[list[k].road];
                    var a=road.points[list[k].index-1];var b=road.points[list[k].index];
                    float d=((a+b)*.5f-player).sqrMagnitude;
                    if(d>far*far||d<near*near)continue;
                    float w=ClassWeight(road.type)*Mathf.Max(1,lanes71[road.id].count71);
                    if(night&&road.type<3)w*=.35f;
                    total+=w*Vector2.Distance(a,b);
                    sites[n]=list[k];siteWeight[n++]=total;
                }
            }
            return n;
        }
        int fillCursor312=-1;
        Neighbor FreeCar(){
            // Filling only appends. A rejected spawn retries the same slot.
            for(int i=Mathf.Max(0,fillCursor312);i<PoolCars;i++)if(!traffic.Contains(carPool[i])){
                if(fillCursor312>=0)fillCursor312=i;
                return carPool[i];
            }
            return null;
        }
        // On a narrow road with one lane for both ways a car keeps its wheels just inside the edge of the pavement.
        // Taken from the narrow end of the road's widths, so it stays the same along the road.
        float SideOffset(Road road){
            if(data.controls.direction[road.id]!=0||data.controls.lanes[road.id]>=2)return 0;
            if(road.widths==null)return OneLaneOffset;
            if(!sideOffsets.TryGetValue(road.id,out float side)){
                var widths=(float[])road.widths.Clone();System.Array.Sort(widths);
                sideOffsets[road.id]=side=Mathf.Clamp(widths[widths.Length/10]*.5f-1.05f,.6f,OneLaneOffset);
            }
            return side;
        }
        readonly Dictionary<int,float> sideOffsets=new Dictionary<int,float>();
        bool TrySpawn(int count,bool prefill){
            if(count==0||traffic.Count>=PoolCars)return false;
            int serial=++spawnSerial;
            float total=siteWeight[count-1];
            float pick=Valley.Hash01(serial,7919)*total;
            int lo=0,hi=count-1;
            while(lo<hi){int mid=(lo+hi)/2;if(siteWeight[mid]<pick)lo=mid+1;else hi=mid;}
            var road=data.roads[sites[lo].road];
            int end=sites[lo].index;
            int step=data.controls.direction[road.id];
            if(step==0){
                int balance=0;
                for(int i=0;i<traffic.Count;i++){
                    var c=traffic[i];
                    if(c.road==road)balance+=c.step;
                }
                step=balance==0?(Valley.Hash01(serial,104729)<.5f?1:-1):balance>0?-1:1;
            }
            int to=step>0?end:end-1,from=to-step;
            Vector2 a=road.points[from],b=road.points[to];
            float length=Vector2.Distance(a,b);
            if(length<1)return false;
            var p=Vector2.Lerp(a,b,.1f+.8f*Valley.Hash01(serial,611953));
            return SpawnAt(road,step,to,p,prefill,false)!=null||
                data.controls.direction[road.id]==0&&SpawnAt(road,-step,from,p,prefill,false)!=null;
        }
        // Put one car on a lane if the spot is clear and cannot be watched.
        Neighbor SpawnAt(Road road,int step,int to,Vector2 p,bool prefill,bool streamed,Duty22 duty=Duty22.None,bool scheduled=false,int rescueType505=-1){
            // Scheduled buses bypass the density target on empty-road probes.
            if(trafficNone||data.controls.direction[road.id]==-step)return null;
            int from=to-step;
            if(traffic.Count>=PoolCars||from<0||from>=road.points.Length||to<0||to>=road.points.Length)return null;
            Vector2 a=road.points[from],b=road.points[to];
            float distance=Vector2.Distance(p,player);
            if(distance<(prefill?streamed?14:24:70))return null;
            // Never start on top of a junction, or into a cul-de-sac.
            int na=NodeAt(a),nb=NodeAt(b);
            if(na>=0&&roadNodes[na].legs>=3&&Vector2.Distance(p,a)<14)return null;
            if(nb>=0&&roadNodes[nb].legs>=3&&Vector2.Distance(p,b)<14)return null;
            if(!scheduled&&!streamed&&DeadEnd(road,from,step))return null;
            var car=FreeCar();
            if(car==null)return null;
            car.Fresh();
            // Rejected sites can draw a different body without consuming a network ID.
            int draw=unchecked(++carDraw440)&int.MaxValue;
            car.road=road;car.step=step;car.to=to;car.position=p;
            int seed=unchecked(road.id*8317+draw*2381)&int.MaxValue;
            car.type=rescueType505>=0?rescueType505:Cars18.Pick(seed);car.color=(seed/23)%12;
            car.factor=1;
            var layout=lanes71[road.id];
            if(!scheduled&&duty==Duty22.None&&layout.count71>1&&Valley.Hash01(draw,731)<.35f)
                car.target71=car.shift71=layout.pitch71*(1+draw%(layout.count71-1));
            car.offset=SideOffset(road);
            car.stream=streamed;
            car.lane=TrafficLane(car,p,to,out car.forward);
            if(!SpawnClear440(car.lane,car.forward,duty==Duty22.Bus?5.71f:3.6f))return null;
            // The dedicated server has no host camera. Its players are all guests.
            bool rescue=rescueType505>=0;
            if(rescue&&GuestSees90(car.lane,520))return null;
            if(!prefill&&(rescue?!coop16ServerOn:distance<HiddenBeyond)){
                var deckAt=data.spans.ForRoad(car.lane,road.id);
                // A wide margin: the view may be swinging round a corner.
                if(Valley.Visible(data.spans.Position(car.lane,deckAt,.9f),14))return null;
            }
            // In the player's own lane keep well clear.
            var rel=player-car.lane;
            float ahead=Vector2.Dot(rel,car.forward);
            if(Mathf.Abs(rel.x*car.forward.y-rel.y*car.forward.x)<2.5f&&ahead>-14&&ahead<(streamed&&prefill?22:34))return null;
            for(int i=0;i<traffic.Count;i++){
                var other=traffic[i];
                var gap=other.lane-car.lane;
                if(gap.sqrMagnitude<12*12&&(Mathf.Abs(Vector2.Dot(other.forward,car.forward))<.98f||
                    Mathf.Abs(gap.x*car.forward.y-gap.y*car.forward.x)<(BodyWidth(car)+BodyWidth(other))*.5f+.55f||
                    Overlap(car.lane,car.forward,BodyLength(car)+1,BodyWidth(car)+.5f,other.lane,other.Facing,BodyLength(other),BodyWidth(other))))return null;
                if(Vector2.Dot(other.forward,car.forward)>.7f&&gap.sqrMagnitude<28*28&&
                   Mathf.Abs(gap.x*car.forward.y-gap.y*car.forward.x)<2.4f)return null;
            }
            foreach(var cop in street13Cops)if(cop!=null&&cop.on&&(cop.map-car.lane).sqrMagnitude<12*12)return null;
            if(data.boltwood?.Opening(car.lane,3)==true||Rally21Closed(car.lane,6))return null;
            car.uid=NextCar440();
            car.speed=car.startSpeed=streamed?10:7;
            car.deck=data.spans.ForRoad(car.lane,road.id);
            car.duty22=duty;
            if(!scheduled&&duty==Duty22.None)try{SpawnManners22(car);}catch(System.Exception e){MannersFault22(e);}
            if(!scheduled&&duty==Duty22.None&&rareDriveDue78)RareDrive78(car,rel);
            traffic.Add(car);spawnedCars++;
#if AMHERST_TESTS
            Hitch36.Current?.Vehicle(car.type);
#endif
            if(mannersLive22)try{FarmLine22(car);}catch(System.Exception e){MannersFault22(e);}
            return car;
        }
        // After a teleport the streets are already busy.
        void FillStreets(){
#if AMHERST_TESTS
            long part312=Load13.Begin();
#endif
            try{ResetManners22();}catch(System.Exception e){MannersFault22(e);}
            ResetTraffic();
            spawnClock=densityClock=0;
            streamClock=0;
            if(Flight325Ready){
                Flight325Commit();
#if AMHERST_TESTS
                Load13.Next(Load13.Spawn312,ref part312);
#endif
                PublishCars();
                SubmitCars(0);
#if AMHERST_TESTS
                Load13.End(Load13.Publish312,part312);
#endif
                return;
            }
            TraceStream();
            trafficTarget=StreamTarget(DensityTarget());
            Valley.TrafficCap=trafficTarget;
            if(StreetLife)ParkedFill();
#if AMHERST_TESTS
            Load13.Next(Load13.Trace312,ref part312);
#endif
            fillCursor312=0;
            try{
                StreamFill();
#if AMHERST_TESTS
            Load13.Next(Load13.Stream312,ref part312);
#endif
                int count;
                if(Flight312Ready&&flight312Night==(Valley.Hour<6||Valley.Hour>22)){
                    count=flight312Count;
                    System.Array.Copy(flight312Sites,sites,count);
                    System.Array.Copy(flight312Weights,siteWeight,count);
                }else count=GatherSites(20,285);
#if AMHERST_TESTS
            Load13.Next(Load13.Sites312,ref part312);
#endif
                for(int i=0;i<900&&traffic.Count<trafficTarget;i++)TrySpawn(count,true);
            }finally{fillCursor312=-1;}
#if AMHERST_TESTS
            Load13.Next(Load13.Spawn312,ref part312);
#endif
            PublishCars();
            SubmitCars(0);
#if AMHERST_TESTS
            Load13.End(Load13.Publish312,part312);
#endif
        }
        void RetireCars(){
            float farthest=0;int spare=-1;
            for(int i=traffic.Count-1;i>=0;i--){
                var car=traffic[i];
                if(car.ride14||car.life21!=0||car.manners22.call505!=null)continue;
                float d=coop16On?Coop16Nearest2(car.lane):(car.lane-player).sqrMagnitude;
                bool seen=!coop16ServerOn&&d<520*520&&Valley.Visible(data.spans.Position(car.lane,car.deck,.9f),4);
                // The host's frustum says nothing about a guest's street.
                bool kept=coop16On&&!seen&&Coop29Keeps(car.lane);
                // A friend nearby keeps the street full, but only one who looks keeps a car that has given up.
                bool over=car.gone||car.stuck>35&&d>30*30;
                if(!seen&&(!kept&&(car.bus30Leg>=0&&d>230*230&&car.crash8==0||d>300*300)||over&&!GuestSees90(car.lane,250))){
                    traffic.RemoveAt(i);retiredCars++;continue;
                }
                if(car.bus30Leg<0&&!seen&&d>60*60&&!kept&&!car.inStream&&d>farthest&&car.duty22==Duty22.None&&(!mannersLive22||car.manners22.move==Move22.Lane&&!car.manners22.Priority)){farthest=d;spare=i;}
            }
            if(spare>=0&&spare<traffic.Count&&traffic.Count>trafficTarget){traffic.RemoveAt(spare);retiredCars++;}
        }

        // ------------------------------------------------------------ routing
        // Look for the next junction or way end on this road and pick a way out.
        void PlanWay(Neighbor car){
            if(car.ride14)return;
            var line=car.road.points;
            float distance=Vector2.Distance(car.position,line[car.to]);
            for(int i=car.to;i>=0&&i<line.Length;i+=car.step){
                if(i!=car.to)distance+=Vector2.Distance(line[i],line[i-car.step]);
                if(distance>60)return;
                int n=NodeAt(line[i]);
                bool wayEnd=i+car.step<0||i+car.step>=line.Length;
                if(n<0){if(wayEnd){car.planned=true;car.planAt=i;car.exit=null;car.planNode=-1;return;}continue;}
                if(roadNodes[n].legs<3&&!wayEnd)continue;
                car.planned=true;car.planAt=i;car.planDistance=distance;
                car.planNode=roadNodes[n].legs>=3?n:-1;
                car.nodePoint=line[i];
                Choose(car,n,i);
                return;
            }
        }
        void Choose(Neighbor car,int node,int at){
            if(Bus30Choose(car,at)||SirenExit505(car,node,at))return;
            car.exit=null;
            var line=car.road.points;
            int back=at-car.step;
            Vector2 incoming=back>=0&&back<line.Length?(line[at]-line[back]).normalized:car.forward;
            // Keep the mail van on its scheduled way through side streets.
            // PlanWay still reserves the junction and obeys its controls.
            if(car.duty22==Duty22.Mail && rounds22[2].car==car && rounds22[2].HasCar &&
                (uint)(at+car.step)<line.Length){
                car.exit=car.road;car.exitStep=car.step;car.exitTo=at;car.turnKind=0;
                return;
            }
            int count=0;
            var n=roadNodes[node];
            for(int pass=0;pass<3&&count==0;pass++){
                for(int k=n.first;k<n.first+n.count;k++){
                    var link=roadLinks[k];
                    var road=data.roads[link.road];
                    for(int s=-1;s<=1;s+=2){
                        int next=link.index+s;
                        if(next<0||next>=road.points.Length||data.controls.direction[road.id]==-s||count>=ChoiceLimit)continue;
                        var dir=(road.points[next]-road.points[link.index]).normalized;
                        float dot=Vector2.Dot(incoming,dir);
                        // A sharp legal exit still beats stranding a car on a one-way street.
                        if(dot<-.55f&&pass<2||dir.sqrMagnitude==0)continue;
                        if(road==car.road&&link.index==at&&s==-car.step)continue;
                        // Second pass accepts cul-de-sacs when nothing else leads on.
                        if(pass==0&&DeadEnd(road,link.index,s))continue;
                        float cross=incoming.x*dir.y-incoming.y*dir.x;
                        int kind=dot>.79f?0:cross>0?2:1;
                        float w=ClassWeight(road.type)*(kind==0?(road.name==car.road.name?car.stream?40:7:3.5f):1.25f);
                        if(kind==0&&lanes71[road.id].count71>1)w*=1.5f;
                        choice[count]=link;choiceStep[count]=s;choiceKind[count]=kind;choiceWeight[count]=w;count++;
                    }
                }
            }
            if(count==0)return;
            float total=0;
            for(int i=0;i<count;i++)total+=choiceWeight[i];
            float pick=Valley.Hash01(car.uid,node)*total;
            int chosen=0;
            for(;chosen<count-1;chosen++){pick-=choiceWeight[chosen];if(pick<=0)break;}
            car.exit=data.roads[choice[chosen].road];
            car.exitStep=choiceStep[chosen];
            car.exitTo=choice[chosen].index;
            car.turnKind=choiceKind[chosen];
        }
        // Metres of road from the axle to the planned node.
        float ToNode(Neighbor car){
            if(car.ride14)return car.planDistance;
            var line=car.road.points;
            float distance=Vector2.Distance(car.position,line[car.to]);
            for(int i=car.to;i!=car.planAt;i+=car.step){
                int next=i+car.step;
                if(next<0||next>=line.Length)return 0;
                distance+=Vector2.Distance(line[i],line[next]);
            }
            return distance;
        }
        bool SameWay(Neighbor car){
            int node=car.planAt;
            if(car.exit!=car.road||car.exitStep!=car.step||car.exitTo!=node)return false;
            return true;
        }
        static float TurnEntry(Neighbor car){
            if(car.turnKind==0)return 5;
            float radius=car.steer79.Radius79(car.type,car.duty22==Duty22.Bus,car.Service79);
            return Mathf.Max(car.turnKind==1?9.5f:7.5f,radius+BodyLength(car)*.6f);
        }
        // Build the path from the present lane pose onto the exit's lane.
        bool StartCurve(Neighbor car){
            var road=car.exit;var line=road.points;
            float left=TurnEntry(car);
            var p=line[car.exitTo];
            int to=car.exitTo+car.exitStep;
            while(true){
                Vector2 delta=line[to]-p;
                float length=delta.magnitude;
                int n=NodeAt(line[to]);
                bool last=to+car.exitStep<0||to+car.exitStep>=line.Length||n>=0&&roadNodes[n].legs>=3;
                if(length>left){p+=delta*(left/length);break;}
                // Do not carry the turn through the following junction.
                if(last){p+=delta*.7f;break;}
                p=line[to];left-=length;to+=car.exitStep;
            }
            carProbe.road=road;carProbe.step=car.exitStep;carProbe.to=to;carProbe.position=p;
            carProbe.offset=SideOffset(road);
            carProbe.type=car.type;carProbe.duty22=car.duty22;
            carProbe.shift71=ExitShift71(car,road);
            var lane=TrafficLane(carProbe,p,to,out var dir);
            carProbe.shift71=0;
            var start=car.lane;
            float chord=Vector2.Distance(start,lane);
            if(chord<.3f)return false;
            float handle=chord*.39f;
            car.c0=start;car.c1=start+car.forward*handle;car.c2=lane-dir*handle;car.c3=lane;
            car.exitPosition=p;car.exitTo=to;
            var previous=start;car.arc[0]=0;
            for(int i=1;i<=CurveSteps;i++){
                var q=Bezier(car,i/(float)CurveSteps);
                car.arc[i]=car.arc[i-1]+Vector2.Distance(previous,q);previous=q;
            }
            car.curving=true;car.along=0;
            return true;
        }
        static Vector2 Bezier(Neighbor car,float t){
            float u=1-t;
            return car.c0*(u*u*u)+car.c1*(3*u*u*t)+car.c2*(3*u*t*t)+car.c3*(t*t*t);
        }
        static Vector2 OnCurve(Neighbor car,float s,out Vector2 dir){
            int i=1;
            while(i<CurveSteps&&car.arc[i]<s)i++;
            float span=car.arc[i]-car.arc[i-1];
            float t=(i-1+(span>.0001f?Mathf.Clamp01((s-car.arc[i-1])/span):0))/CurveSteps;
            float u=1-t;
            var slope=(car.c1-car.c0)*(u*u)+(car.c2-car.c1)*(2*u*t)+(car.c3-car.c2)*(t*t);
            dir=slope.sqrMagnitude>.0001f?slope.normalized:(car.c3-car.c0).normalized;
            return Bezier(car,t);
        }
        void CountTurn(Neighbor car){
            if(car.planNode<0||(car.nodePoint-countAt).sqrMagnitude>countRadius*countRadius)return;
            if(car.turnKind==0)wentStraight++;else if(car.turnKind==1)wentLeft++;else wentRight++;
        }
        void MoveCar(Neighbor car,float meters){
            if(meters<=0)return;
            car.traveled+=meters;
            if(car.curving){
                float length=car.arc[CurveSteps];
                if(car.along+meters<length){car.along+=meters;return;}
                meters=car.along+meters-length;
                car.returnNode99=car.planNode;car.returnTo99=car.exitTo;
                FinishLane71(car);
                car.road=car.exit;car.step=car.exitStep;car.to=car.exitTo;car.position=car.exitPosition;
                car.offset=SideOffset(car.road);
                car.curving=car.planned=false;car.planAt=car.planNode=-1;car.exit=null;
            }else meters=LaneProgress(car,car.lane,meters);
            for(int guard=0;guard<32&&meters>0;guard++){
                var line=car.road.points;
                // A short connector can end in the same step that finished the last turn.
                if(!car.planned&&(uint)(car.to+car.step)>=line.Length&&
                   (line[car.to]-car.position).sqrMagnitude<=meters*meters)PlanWay(car);
                if(car.planned&&car.exit!=null&&!SameWay(car)){
                    float left=ToNode(car),entry=TurnEntry(car);
                    if(car.held&&left<=meters){
                        car.traveled-=meters;car.speed=0;return;
                    }
                    if(left-meters<=entry&&!car.held){
                        float before=Mathf.Max(0,left-entry);
                        Advance(car,before);
                        car.lane=TrafficLane(car,car.position,car.to,out car.forward);
                        CountTurn(car);
                        if(StartCurve(car)){car.along=Mathf.Min(meters-before,car.arc[CurveSteps]);return;}
                        car.returnNode99=-1;
                        FinishLane71(car);
                        car.road=car.exit;car.step=car.exitStep;car.to=car.exitTo+car.exitStep;
                        car.position=car.road.points[car.exitTo];car.offset=SideOffset(car.road);
                        car.planned=false;car.planAt=car.planNode=-1;car.exit=null;
                        return;
                    }
                }
                var delta=line[car.to]-car.position;
                float length=delta.magnitude;
                if(length>meters){car.position+=delta*(meters/length);return;}
                car.position=line[car.to];meters-=length;
                if(car.planned&&car.to==car.planAt){
                    if(car.exit!=null)CountTurn(car);
                    car.planned=false;car.planAt=car.planNode=-1;car.exit=null;
                }
                int next=car.to+car.step;
                if(next<0||next>=line.Length){
                    car.speed=0;
                    if(data.controls.direction[car.road.id]==0&&car.duty22==Duty22.None&&car.bus30Leg<0&&
                        Coop16Nearest2(car.lane)<175*175){
                        car.step=-car.step;car.to+=car.step;car.planned=false;car.exit=null;
                        car.recover79=.001f;car.steer79.Start79(-1);
                    }else{
                        car.gone=true;car.holding=car.want=-1;
                        Indicate22(ref car.manners22,3,0);
                    }
                    return;
                }
                car.to=next;
            }
        }
        // Move along the polyline without crossing into another way.
        static void Advance(Neighbor car,float meters){
            var line=car.road.points;
            while(meters>0){
                var delta=line[car.to]-car.position;
                float length=delta.magnitude;
                if(length>meters){car.position+=delta*(meters/length);return;}
                car.position=line[car.to];meters-=length;
                int next=car.to+car.step;
                if(next<0||next>=line.Length)return;
                car.to=next;
            }
        }
        // Lane points ahead of the car, every few metres, through its chosen turn.
        void TracePath(Neighbor car,int slot){
            if(car.ride14){Trace14(car,slot);return;}
            int at=slot*PathSteps;
            pathPoint[at]=car.lane;pathDir[at]=car.forward;
            var road=car.road;var line=road.points;
            int to=car.to,step=car.step;
            var p=car.position;
            var parking=data.parking17;
            float side=Vector2.Dot(car.lane-p,new Vector2(-car.forward.y,car.forward.x));
            if(opposite99?[road.id]!=null){
                var layout=lanes71[road.id];
                side=(layout.count71>0?layout.outer71:data.RightLane(road.id,p,car.forward.x))-car.shift71+car.drift71;
            }
            float travelled=0,curveAt=car.along;
            bool curve=car.curving,turned=false;
            if(curve){road=car.exit;line=road.points;to=car.exitTo;step=car.exitStep;p=car.exitPosition;}
            for(int k=1;k<PathSteps;k++){
                if(curve){
                    curveAt+=PathStep;
                    if(curveAt<=car.arc[CurveSteps]){
                        pathPoint[at+k]=OnCurve(car,curveAt,out pathDir[at+k]);continue;
                    }
                    curve=false;travelled=curveAt-car.arc[CurveSteps];
                    side=ExitSide71(car,road,p,car.c3.x-car.c2.x);
                }else travelled=PathStep;
                var dir=pathDir[at+k-1];
                for(int guard=0;guard<24;guard++){
                    var delta=line[to]-p;
                    float length=delta.magnitude;
                    if(length>.001f)dir=delta/length;
                    if(length>travelled){p+=dir*travelled;break;}
                    p=line[to];travelled-=length;
                    if(!turned&&car.planned&&!car.curving&&car.exit!=null&&road==car.road&&to==car.planAt){
                        turned=true;
                        road=car.exit;line=road.points;step=car.exitStep;p=line[car.exitTo];to=car.exitTo+step;
                        if(road!=car.road)side=ExitSide71(car,road,p,line[to].x-p.x);
                        continue;
                    }
                    if(to+step<0||to+step>=line.Length){p+=dir*travelled;break;}
                    to+=step;
                }
                pathDir[at+k]=dir;
                var right=new Vector2(-dir.y,dir.x);
                pathPoint[at+k]=parking!=null&&parking.On(road.id)?data.LanePoint(road.id,p,dir)+right*car.drift71:p+right*Split99(road,to,step,p,dir,side,BodyWidth(car));
            }
        }

        // ------------------------------------------------------------ giving way
        // Would my way through this node cross the other car's way?
        bool Crosses(int mine,Neighbor other,int theirs,Vector2 node,out float room){
            room=float.PositiveInfinity;
            int a=mine*PathSteps,b=theirs*PathSteps;
            var rear=other.lane-other.forward*2.5f;
            for(int i=0;i<PathSteps;i++){
                var p=pathPoint[a+i];
                if((p-node).sqrMagnitude>12*12)continue;
                var d=pathDir[a+i];
                if((p-rear).sqrMagnitude<2.6f*2.6f&&Vector2.Dot(d,other.forward)<.8f){
                    room=i*PathStep-BodyLength(traffic[mine])*.5f-PathStep*.5f;
                    return true;
                }
                for(int j=0;j<PathSteps;j++){
                    var q=pathPoint[b+j];
                    if((q-node).sqrMagnitude>12*12)continue;
                    if((p-q).sqrMagnitude>=2.8f*2.8f)continue;
                    float dot=Vector2.Dot(d,pathDir[b+j]);
                    if(dot>=.8f)continue;
                    // Project the turning body and half a sample on each side onto our lane.
                    float reach=(BodyLength(other)+PathStep)*Mathf.Abs(dot)+
                        BodyWidth(other)*Mathf.Sqrt(Mathf.Max(0,1-dot*dot));
                    room=i*PathStep+Vector2.Dot(q-p,d)-(BodyLength(traffic[mine])+reach)*.5f-.5f;
                    return true;
                }
            }
            return false;
        }
        // Map y points south. A car coming from our right heads towards our left.
        static bool TrafficFirst(bool inside,Vector2 dir,int slot,bool otherInside,Vector2 other,int otherSlot){
            if(inside!=otherInside)return inside;
            float cross=dir.x*other.y-dir.y*other.x;
            return Mathf.Abs(cross)>.35f?cross>0:slot<otherSlot;
        }
        // Who came to the crossing first goes first; together, the one from the right.
        static bool TrafficEarlier(Neighbor a,int slot,Neighbor b,int otherSlot){
            // A follower can request the turn first while the leader pulls out.
            if(a.want==b.want&&Vector2.Dot(a.forward,b.forward)>.9f){
                var delta=a.lane-b.lane;
                float ahead=Vector2.Dot(delta,a.forward+b.forward);
                if(Mathf.Abs(ahead)>2&&Mathf.Abs(delta.x*(a.forward.y+b.forward.y)-delta.y*(a.forward.x+b.forward.x))<6){
                    // They trade places in the queue, or a third car could wait for the one and hold up the other.
                    if(ahead>0==a.wantSince>b.wantSince)(a.wantSince,b.wantSince)=(b.wantSince,a.wantSince);
                    return ahead>0;
                }
            }
            float later=a.wantSince-b.wantSince;
            // Break a circular right-hand tie by arrival, then stable identity.
            if(a.waited>=20||b.waited>=20)
                return later!=0?later<0:a.uid<b.uid;
            return Mathf.Abs(later)>.5f?later<0:TrafficFirst(false,a.forward,slot,false,b.forward,otherSlot);
        }
        // Sweep the outgoing lane before either driver can claim the crossing.
        int ExitBlocker99(Neighbor c,float look440=0){
            if(!c.planned||c.curving||c.planNode<0||look440==0&&ToNode(c)>30)return 0;
            if(c.ride14){
                int at=traffic.IndexOf(c)*PathSteps;
                for(int k=Mathf.CeilToInt(c.planDistance/PathStep);k<PathSteps&&k*PathStep<c.planDistance+14;k++){
                    int blocker=ExitBody440(c,pathPoint[at+k],pathDir[at+k],PathStep,BodyWidth(c));
                    if(blocker!=0)return blocker;
                }
                return 0;
            }
            if(c.exit==null)return 0;
            var road=c.exit;int step=c.exitStep,to=c.exitTo+step;
            var p=road.points[c.exitTo];
            float left=Mathf.Max(look440,8+2*Nose440(c)),width=BodyWidth(c);
            while(left>0&&(uint)to<road.points.Length){
                var delta=road.points[to]-p;
                float length=Mathf.Min(2,Mathf.Min(left,delta.magnitude));
                var dir=delta.normalized;
                if(length>.001f){
                    var mid=p+dir*(length*.5f);
                    float side=ExitSide71(c,road,mid,dir.x);
                    mid+=new Vector2(-dir.y,dir.x)*Split99(road,to,step,mid,dir,side,width);
                    int blocker=ExitBody440(c,mid,dir,length,width);
                    if(blocker!=0)return blocker;
                }
                left-=length;
                if(delta.sqrMagnitude>4)p+=dir*length;
                else{p=road.points[to];to+=step;}
            }
            return 0;
        }
        // Returns the fastest speed at which the car may approach its node.
        float Junction(Neighbor car,int slot,float dt){
            if(car.holding>=0){
                var at=roadNodes[car.holding].point;
                var rel=at-car.lane;
                if(rel.sqrMagnitude>13*13&&Vector2.Dot(rel,car.forward)<0||rel.sqrMagnitude>40*40)car.holding=-1;
            }
            if(!car.planned||car.planNode<0||car.holding==car.planNode){car.want=-1;return float.PositiveInfinity;}
            float distance=car.curving?0:ToNode(car);
            if(distance>30){car.want=-1;return float.PositiveInfinity;}
            // Not yet released by its signal or stop sign: the bar already holds it.
            if(car.held){car.want=-1;return float.PositiveInfinity;}
            float hold=Mathf.Max(9,TurnEntry(car)+1);
            float room440=Mathf.Max(0,distance-hold);
            if(car.driver.waiting!=null)room440=Mathf.Min(room440,Mathf.Max(0,car.driver.gap440-.5f));
            float approach=Mathf.Sqrt(6.4f*room440);
            bool left440=car.turnKind==1&&!car.curving&&distance<=26&&car.driver.waiting?.allWay!=true&&
                !ClearTurn440(car,false);
            if(car.exitBlock99!=0||left440){
                car.limit440=Mathf.Min(car.limit440,room440);
                car.want=-1;car.held=true;
                if(approach<.2f){
                    car.waitReason62=left440?"oncoming":"blocked exit";
                    car.waitUid62=car.meeting.blocker=car.exitBlock99;
                }
                return approach;
            }
            if(car.curving){car.holding=car.planNode;car.want=-1;return float.PositiveInfinity;}
            if(car.want!=car.planNode){car.want=car.planNode;car.wantSince=trafficClock;car.waited=0;}
            var node=roadNodes[car.planNode].point;
            bool blocked=false;
            for(int j=0;j<traffic.Count&&(!blocked||approach>.2f);j++){
                var other=traffic[j];
                if(other==car||other.deck!=car.deck||car.meeting.first==other.uid)continue;
                // A slow turn still owns the crossing. Only release an abandoned reservation.
                bool holds=other.holding>=0&&!(car.waited>9&&other.speed<.5f&&
                    (car.waited>25||other.gone||other.crash8!=0||!TrafficInside(other)))&&(roadNodes[other.holding].point-node).sqrMagnitude<22*22;
                // Still holding the crossing just behind us, we keep the other from going: then we go first, whoever asked first.
                bool ours=car.holding>=0&&other.want>=0&&(roadNodes[car.holding].point-roadNodes[other.want].point).sqrMagnitude<22*22;
                bool first=!holds&&!ours&&other.want>=0&&(roadNodes[other.want].point-node).sqrMagnitude<22*22&&
                    Priority440(other,j,car,slot);
                if((holds||first)&&Crosses(slot,other,j,node,out float room)){
                    approach=Mathf.Min(approach,Mathf.Sqrt(6.4f*Mathf.Max(0,room)));
                    blocked=true;
                    if(approach<.2f){car.waitReason62=holds?"reserved":"priority";car.waitUid62=other.uid;}
                    if(approach<.2f)car.meeting.blocker=other.uid;
                }
            }
            if(!blocked){
                // Announce the approach before reserving. A car 30 m away isn't in the crossing.
                if(distance<=TurnEntry(car)+1||car.driver.waiting!=null&&car.driver.gap440<=1.2f){car.holding=car.planNode;car.want=-1;car.waited=0;}
                return float.PositiveInfinity;
            }
            if(car.speed<.1f&&approach<.2f)car.waited+=dt;
            car.held=true;
            car.limit440=Mathf.Min(car.limit440,room440);
            return approach;
        }
        static bool Overlap(Vector2 a,Vector2 af,float al,float aw,Vector2 b,Vector2 bf,float bl,float bw){
            var d=b-a;
            if(d.sqrMagnitude>64&&al<10&&bl<10)return false;
            var ar=new Vector2(-af.y,af.x);var br=new Vector2(-bf.y,bf.x);
            al*=.5f;aw*=.5f;bl*=.5f;bw*=.5f;
            return !Apart(af,d,al,af,ar,aw,bl,bf,br,bw)&&!Apart(ar,d,al,af,ar,aw,bl,bf,br,bw)&&
                   !Apart(bf,d,al,af,ar,aw,bl,bf,br,bw)&&!Apart(br,d,al,af,ar,aw,bl,bf,br,bw);
        }
        static bool Apart(Vector2 axis,Vector2 d,float al,Vector2 af,Vector2 ar,float aw,float bl,Vector2 bf,Vector2 br,float bw)=>
            Mathf.Abs(Vector2.Dot(d,axis))>al*Mathf.Abs(Vector2.Dot(af,axis))+aw*Mathf.Abs(Vector2.Dot(ar,axis))+
                bl*Mathf.Abs(Vector2.Dot(bf,axis))+bw*Mathf.Abs(Vector2.Dot(br,axis));
        static float BodyLength(Neighbor car)=>car.duty22==Duty22.Bus?11.42f:Valley.CarLength[car.type%Valley.CarLength.Length];
        static float BodyWidth(Neighbor car)=>car.duty22==Duty22.Bus?2.51f:Valley.CarWidth[car.type%Valley.CarWidth.Length];

        // ------------------------------------------------------------ the step
        partial void TrafficTick(float dt){
            if(StreetLife&&Living)ParkedStep(dt);
            if(!trafficLive)return;
            if(coop16Client){Coop16MirrorCars(dt);return;}
            TrafficTimed();
            trafficClock+=dt;
            if(frozenTraffic){SubmitCars(0);return;}
            if(!coop16Client&&dt>0)RareTick78(dt);
            if((densityClock-=dt)<=0){densityClock=1;trafficTarget=StreamTarget(DensityTarget());if(coop16On){Coop16CountCars();trafficTarget=Mathf.Min(PoolCars-2,trafficTarget+coop16FarWant);}Valley.TrafficCap=trafficTarget;}
            Mark(0);
            if((retireClock-=dt)<=0){retireClock=.4f;RetireCars();}
            if(RoutineOn22)try{RoutineTraffic22(dt);}catch(System.Exception e){RoutineFault22(e);}
            Mark(1);
            Bus30Dispatch(dt);
            SirenDispatch505(dt);
            StreamStep(dt);
            if((spawnClock-=dt)<=0){
                spawnClock=.3f;
                if(traffic.Count-coop16FarCars<trafficTarget-coop16FarWant-streamShort){
                    int count=GatherSites(75,285);
                    for(int i=0;i<12;i++)if(TrySpawn(count,false))break;
                }
            }
            if(coop16On&&spawnClock>=.3f)Coop16SpawnAround();
            Mark(2);
            if(cruise)SolidShell();
            StepCars440(dt);
            Mark(4);
            PublishCars();
            SubmitCars(dt);
            SolidStep(dt);
            Mark(5);
            TrafficTimedEnd();
        }
        void StepCars440(float dt){
            requestCount22=0;
            for(int i=0;i<traffic.Count;i++){
                var car=traffic[i];
                car.startSpeed=car.speed;
                car.meeting.blocker=0;
                // Everyone follows the same snapshot, even the first driver in the list.
                car.stops128Room=PassRoom88(car);
                car.waitReason62="driver";car.waitUid62=0;
                if(!car.planned&&!car.curving&&!car.gone)PlanWay(car);
                TracePath(car,i);
                car.exitBlock99=ExitBlocker99(car);
                if(car.exitBlock99!=0)car.want=-1;
                if(mannersLive22&&requestCount22<requests22.Length)RequestRoom22(car);
            }
            try{PlanManners22(dt);}catch(System.Exception e){MannersFault22(e);}
            Mark(3);
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                if(c.ride14||c.gone||c.crash8!=0||Rage27Driving(c))continue;
                c.signal440=Signal440(c,i,dt);
                if(c.held||c.exitBlock99!=0)c.want=-1;
                else if(c.planned&&c.planNode>=0&&c.driver.waiting?.allWay==true&&c.driver.stopped440&&
                        c.holding!=c.planNode&&c.want!=c.planNode){
                    // Announce all arrivals before the first driver takes the crossing.
                    c.want=c.planNode;c.wantSince=trafficClock;c.waited=0;
                }
            }
            WatchRoad440(dt);
            for(int i=0;i<traffic.Count;i++){
                var car=traffic[i];
#if AMHERST_TESTS
                var trace=stadium440?.car==car?stadium440:null;
                trace?.Record(0);
#endif
                DriveCar(car,i,dt);
#if AMHERST_TESTS
                trace?.Record(1);
                long start79=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
                if(car.recover79==0)Facing18(car,dt);
#if AMHERST_TESTS
                trace?.Record(2);
#endif
                Crossed440(car);
#if AMHERST_TESTS
                trafficTicks79+=System.Diagnostics.Stopwatch.GetTimestamp()-start79;
#endif
            }
        }
        void DriveCar(Neighbor car,int slot,float dt){
            if(Crash8Drive(car,dt))return;
            var damage=Wreck31At(Wreck31Traffic(car));
            if(damage!=null&&damage.Dead){car.waitReason62="disabled";car.braking=true;car.speed=0;return;}
            if(Rage27Driving(car))return;
            if(car.recover79>0){
                car.waitReason62="rejoining";
#if AMHERST_TESTS
                long began79=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
                Recover79(car,dt);
#if AMHERST_TESTS
                trafficTicks79+=System.Diagnostics.Stopwatch.GetTimestamp()-began79;
#endif
                return;
            }
            if(car.ride14){Drive14(car,slot,dt);return;}
            if(car.gone&&car.speed==0&&car.duty22==Duty22.None&&car.life21==0){
                car.stuck+=dt;car.braking=true;car.waitReason62="route ended";return;
            }
            if(car.life21!=0&&Life21Drives(car,dt))return;
            if(car.meeting.left>0&&!TrafficCanYield(car))car.meeting=default;
            if(Crash8Back(car,dt))return;
            if(car.meeting.yieldTo!=0){
                car.waitReason62="yielding";car.waitUid62=car.meeting.yieldTo;
                TrafficBack(car,dt);return;
            }
            Vector2 lane=car.lane,dir=car.forward;
            var level=car.deck;
            float following=float.PositiveInfinity;
            bool wait=false;
            int at=slot*PathSteps;
            // Nearby cars use the same traced lane. Prepare only the segments this driver scans.
            int segmentsReady=0;
            for(int j=0;j<traffic.Count;j++){
                var other=traffic[j];
                if(other==car||other.deck!=level||(other.lane-lane).sqrMagnitude>40*40||other.uid==car.crash8Past||Life21Beside(car,other)||Rounds22(car,other))continue;
                if(other.recover79>0&&(other.lane-lane).sqrMagnitude<144&&Vector2.Dot(other.lane-lane,dir)>0){
                    float cap=QueueSpeed((other.lane-lane).magnitude,0);
                    if(cap<following&&cap<.2f){car.waitReason62="turning car";car.waitUid62=other.uid;}
                    following=Mathf.Min(following,cap);
                    continue;
                }
                if(Passing22(car,other.uid)||car.meeting.first==other.uid)continue;
                for(int k=0;k<PathSteps-1;k++){
                    var a=pathPoint[at+k];
                    ref var segment=ref followingSegments[k];
                    if(k==segmentsReady){
                        var delta=pathPoint[at+k+1]-a;
                        float length=delta.magnitude;
                        segment.length=length;
                        segment.tangent=length<.1f?default:delta/length;
                        segmentsReady++;
                    }
                    float size=segment.length;
                    if(size<.1f)continue;
                    var tangent=segment.tangent;
                    var rel=other.lane-a;
                    float along=Vector2.Dot(rel,tangent);
                    if(along<(k==0?.05f:0)||along>size)continue;
                    float facing=Vector2.Dot(tangent,other.forward);
                    float side=Mathf.Abs(rel.x*tangent.y-rel.y*tangent.x);
                    bool stoppedService=facing>.8f&&other.speed<.2f&&(other.gone||Unloading22(other));
                    float clearance=stoppedService?ServiceSide92(car,other):Mathf.Abs(facing)>.8f?1.9f:2.3f;
                    if(side>clearance)continue;
                    float gap=k*PathStep+along;
                    if(facing<.5f&&gap>14)break;
                    float lead=Mathf.Max(0,other.speed*facing);
                    float queue;
                    // RunUp89 already includes both bodies, even for a bus.
                    if(stoppedService){
                        // Measure the straight run-up from the same body position used to pull out.
                        if(!car.curving&&Vector2.Dot(dir,tangent)>.98f)gap=Vector2.Dot(other.lane-lane,dir);
                        queue=ServiceQueue92(car,other,gap,lead,ref wait);
                    }
                    else{
                        if(car.duty22==Duty22.Bus||other.duty22==Duty22.Bus)gap=RoutineGap22(car,other,gap);
                        // Room to steer out round the wreck, and behind that car room to back up for a second try.
                        float space=other.life21!=0&&other.crash8!=0?5:Gap22(car,lead)+other.stops128Room;
                        queue=QueueSpeed(gap-space,lead);
                    }
                    if(queue<following&&queue<.2f){
                        car.meeting.blocker=car.waitUid62=other.uid;
                        car.waitReason62=other.crash8!=0?"wreck":"following";
                    }
                    following=Mathf.Min(following,queue);
                    if(gap<11&&car.speed*car.speed>lead*lead+14*Mathf.Max(0,gap-5.6f))wait=true;
                    break;
                }
            }
            // The player's car, or the player on foot in the lane.
            car.playerAhead=false;
            if(!BoltwoodBelow&&level==floor&&!aboard14&&!Coop16Riding&&!coop16ServerOn&&!Passing22(car,PlayerPass22)&&
               (walking||car.meeting.first!=OwnUid16)){
                var rel=player-lane;
                float ahead=Vector2.Dot(rel,dir);
                if(ahead>0&&ahead<30&&Mathf.Abs(rel.x*dir.y-rel.y*dir.x)<1.85f){
                    float rider=Bike29Riding?Mathf.Max(0,Bike29Core.U*Vector2.Dot(dir,Direction(Bike29Bearing))):0;
                    following=Mathf.Min(following,QueueSpeed(ahead+(Bike29Riding?-.9f:walking?1.5f:0),rider));
                    if(ahead<9){car.waitReason62="player";wait=true;car.playerAhead=true;if(!walking)car.meeting.blocker=OwnUid16;}
                }
            }
            if(coop16On)Coop16Obstacles(car,lane,dir,level,ref following,ref wait);
            Collide16Traffic(car,lane,dir,level,ref following,ref wait);
            Rally21Yield(lane,at,ref following,ref wait);
            if(data.boltwood!=null&&Mathf.Abs(lane.x+309.4f)<50&&Mathf.Abs(lane.y-1480)<60){
                for(int k=1;k<PathSteps;k++)if(data.boltwood.Opening(pathPoint[at+k],1.5f)){
                    float room=Mathf.Max(0,k*PathStep-BodyLength(car)*.5f-2);
                    following=Mathf.Min(following,Mathf.Sqrt(6*room));
                    if(room==0)car.gone=true;
                    break;
                }
            }
            // A car left standing by someone on foot is still an obstacle.
            if(walking&&!boltwoodParked&&parkFloor==level&&!coop16ServerOn&&car.crash8Past!=OwnUid16){
                var rel=parkedMap-lane;
                float ahead=Vector2.Dot(rel,dir);
                if(ahead>0&&ahead<30&&Mathf.Abs(rel.x*dir.y-rel.y*dir.x)<1.85f){following=Mathf.Min(following,QueueSpeed(ahead,0));if(following<.2f)car.waitReason62="parked player";}
            }
            // Hold the next group outside the swept lane until this car has passed.
            float width100=BodyWidth(car)*.5f+.48f,nearest100=7,rear100=-BodyLength(car)*.5f-.35f;
            bool passing100=car.passTo100>car.traveled;
            if(Valley.Time-car.lastYield100>.75f||passing100)car.stream100=0;
            car.walker100=-1;
            for(int w=0;w<Valley.WalkerCount&&w<Valley.Walkers.Length;w++){
                var walker=published100[w];
                bool crossing=Valley.Walkers[w].crossing;
                if(!crossing&&(walker==null||level!=null))continue;
                if(OwnCourier22(car,walker))continue;
                var person=Valley.Walkers[w].map;
                if((person-lane).sqrMagnitude>(crossing?30*30:13*13))continue;
                for(int k=0;k<8;k++){
                    var rel=person-pathPoint[at+k];
                    var tangent=pathDir[at+k];
                    float along=Vector2.Dot(rel,tangent);
                    if(along<(k==0?rear100:0)||along>PathStep)continue;
                    var normal=new Vector2(-tangent.y,tangent.x);
                    float side=Vector2.Dot(normal,rel);
                    if(Mathf.Abs(side)>2.4f)continue;
                    float gap=k*PathStep+along;
                    bool inside=Mathf.Abs(side)<=width100;
                    if(gap<0&&inside)break;
                    if(walker!=null&&walker.rag==null&&gap<12){
                        ref var turn=ref car.walkers100[walker.slot100];
                        if(turn.id!=walker.id||turn.car!=car.uid||Valley.Time-turn.last>.25f)
                            turn=new WalkWait100{id=walker.id,car=car.uid};
                        turn.last=Valley.Time;
                        if(inside){
                            turn.edge=0;
                            // Let moving crossers finish. Lead stalled walkers out of the lane.
                            if(Mathf.Abs(Vector2.Dot(walker.vel,normal))<.25f)turn.still+=dt;
                            else if(turn.still<3)turn.still=0;
                            if(turn.still>=3)walker.curb100=normal*Mathf.Sign(side);
                        }else{
                            if(turn.still>=3)turn.edge=3;
                            turn.still=0;
                            if(gap<7&&car.speed<.4f)turn.edge+=dt;
                            bool giveWay=passing100||turn.edge>=3;
                            if((giveWay||car.speed>.05f)&&Mathf.Abs(side)<width100+.4f){
                                var outward=normal*Mathf.Sign(side);
                                if(walker.guard100==default)walker.guard100=outward;
                                else walker.otherGuard100=outward;
                            }
                            if(giveWay&&!crossing)break;
                        }
                    }
                    if(gap<0||!crossing&&!inside)break;
                    float clearance440=gap-Nose440(car);
                    car.limit440=Mathf.Min(car.limit440,Mathf.Max(0,clearance440-.5f));
                    following=Mathf.Min(following,Mathf.Sqrt(6*Mathf.Max(0,clearance440-2)));
                    if(mannersLive22&&gap<12&&car.speed<3)Flash22(car);
                    if(gap<nearest100||clearance440<3){
                        wait=true;car.waitReason62="walker";car.waitUid62=0;
                        nearest100=gap;car.walker100=w;
                    }
                    break;
                }
            }
            if(car.walker100>=0&&!passing100&&car.speed<.4f){
                car.lastYield100=Valley.Time;
                car.stream100+=dt;
                if(car.stream100>=8)car.passTo100=car.traveled+nearest100+BodyLength(car)*.5f+1;
            }
            if(wildRoads22>0)WildBrake22(car,at,ref following,ref wait);   // Wild22Dash.cs
            float signal=car.signal440;
            int mph=data.controls.Speed(car.road.id,lane,dir);
            float free=StreamPace(car,Cruise71(car,mph));
            Guns27Rush(car,dt,ref free);    // shots nearby (Guns27Aim.cs)
            float desired=Mathf.Min(signal,free);
            if(car.crash8Past>0)desired=Mathf.Min(desired,PassSpeed89);
            float pace=Mathf.Min(following,car.curving?float.PositiveInfinity:BendLimit(car));
            pace=Mathf.Min(pace,Junction(car,slot,dt));
            bool shoulder=false;
            if(car.planned&&car.exit==null){
                float left=ToNode(car);
                int beyond=car.planAt+car.step;
                shoulder=data.controls.direction[car.road.id]!=0&&car.duty22==Duty22.None&&car.bus30Leg<0&&
                    (uint)beyond>=car.road.points.Length&&left<24;
                if(shoulder||data.controls.direction[car.road.id]==0)
                    pace=Mathf.Min(pace,Mathf.Sqrt(1+5*Mathf.Max(0,left)));
            }
            if(car.curving)pace=Mathf.Min(pace,car.turnKind==0?11:car.turnKind==1?6.5f:5);
            else if(car.planned&&car.exit!=null&&car.turnKind!=0){
                float corner=car.turnKind==1?6.5f:5;
                pace=Mathf.Min(pace,Mathf.Sqrt(corner*corner+5*Mathf.Max(0,ToNode(car)-TurnEntry(car))));
            }
            // Just struck: stand a moment before driving on.
            if(car.holdFor>0){car.holdFor-=dt;wait=true;}
            if(car.stops128Wait>0){car.stops128Wait-=dt;wait=true;}
            if(car.walk12Hit>0){car.walk12Hit-=dt;wait=true;}   // Walk12Hit.cs
            if(car.duty22!=Duty22.None)try{RoutinePace22(car,ref pace);}catch(System.Exception e){RoutineFault22(e);}
            desired=wait||car.gone?0:Mathf.Min(desired,pace);
            if(car.meeting.first!=0)desired=Mathf.Min(1.25f,desired);
            try{LimitManners22(car,dt,ref desired);}catch(System.Exception e){MannersFault22(e);}
            if(car.gone){car.waitReason62="route ended";car.waitUid62=0;}
            else if(car.holdFor>0||car.walk12Hit>0)car.waitReason62="impact";
            else if(signal<.2f&&car.waitReason62!="blocked exit"){
                car.waitReason62=car.driver.green71>0?"green reaction":"signal or stop";car.waitUid62=0;
            }
            else if(desired<.2f&&car.manners22.cap<.2f&&pace>=.2f&&car.waitUid62==0)car.waitReason62="maneuver";
            else if(car.duty22!=Duty22.None&&pace<.2f&&car.waitReason62=="driver")car.waitReason62="service";
            SolidWaiting(car,signal,dt);
            if(Cine132Brake(lane,dir,BodyLength(car)*.5f+6+car.speed*car.speed*.07f)){wait=true;desired=0;}
            car.braking=desired<car.speed-.31f||desired<.1f||pace<car.speed-.005f;
            if(damage!=null)desired*=damage.Power*(damage.Flats==0?1:.45f);
            Accelerate71(car,desired,wait,dt);
            float meters=ClampStep440(car,car.speed*dt);
            if(meters>0){
                // Never move closer into another body.
                var next=lane+dir*(meters+.15f);
                // A body standing or crossing within braking distance: brake now, not on contact.
                float stopping=meters+.4f+car.speed*car.speed*.0625f;bool soon=false;var reachDir=dir;
                var reach=car.curving?OnCurve(car,car.along+stopping,out reachDir):lane+dir*stopping;
                for(int j=0;j<traffic.Count;j++){
                    var other=traffic[j];
                    if(other==car||other.deck!=level||(next-other.lane).sqrMagnitude>=(lane-other.lane).sqrMagnitude)continue;
                    if(!soon&&car.speed>1.5f&&(other.lane-lane).sqrMagnitude<400&&other.speed*Vector2.Dot(dir,other.forward)<car.speed*.5f&&
                       Overlap(reach,reachDir,BodyLength(car),BodyWidth(car),other.lane,other.Facing,BodyLength(other),BodyWidth(other)))soon=true;
                    // Leave a metre of daylight behind a car going our way.
                    // Round a wreck Crash8Limit keeps the distance, and only while the car is still behind it.
                    float margin=car.crash8Past!=other.uid&&Vector2.Dot(dir,other.forward)>.8f&&Vector2.Dot(other.lane-lane,dir)>2?2:.2f;
                    if(Overlap(next,dir,BodyLength(car)+margin,BodyWidth(car)+.1f,other.lane,other.forward,BodyLength(other),BodyWidth(other))){
                        // Only the daylight is gone, not the last hand's width: brake for it.
                        if(margin>1&&car.speed>.3f&&!Overlap(next,dir,BodyLength(car)+.2f,BodyWidth(car)+.1f,other.lane,other.forward,BodyLength(other),BodyWidth(other))){soon=true;continue;}
                        meters=car.speed=0;car.braking=true;car.waitReason62="body";car.meeting.blocker=car.waitUid62=other.uid;break;
                    }
                }
                if(soon&&meters>0){car.speed=Mathf.Max(0,car.speed-dt*10);meters=Mathf.Min(meters,car.speed*dt);car.braking=true;}
                if(meters>0&&car.meeting.first!=0){
                    var way=dir;
                    var step=car.curving?OnCurve(car,car.along+meters,out way):lane+dir*meters;
                    // No room beside the road after all: stay in the lane.
                    if(car.meeting.shoulder92>0&&town.Blocked(step+Life21Right(way)*Mathf.Max(0,car.meeting.shoulder92-car.drift71)+way*(BodyLength(car)*.5f),BodyWidth(car)*.5f))
                        car.meeting.shoulder92=0;
                    if(car.meeting.shoulder92>0&&!car.curving)step+=Life21Right(way)*Mathf.Min(meters*.45f,Mathf.Max(0,car.meeting.shoulder92-car.drift71));
                    if(Obstacle22(car,step,way)||Obstacle22(car,step,car.Facing)||ParkedHitsCar(step,way,BodyLength(car),BodyWidth(car))){
                        meters=car.speed=0;car.braking=true;car.waitReason62="meeting";car.waitUid62=car.meeting.first;
                    }
                }
                // Nor into the player's car, driven or parked.
                if(meters>0&&SolidBlocks(car,next,dir,level)){meters=car.speed=0;car.braking=true;car.waitReason62="player body";car.playerAhead=true;if(!walking)car.meeting.blocker=OwnUid16;}
                // Nor into a police car or an opponent: unless too fast to stop, when it is a crash.
                if(meters>0&&Collide16Blocks(car,next,dir)){car.waitReason62="police or opponent";meters=car.speed=0;car.braking=true;}
            }
            if(signal<1||car.holdFor>0||car.stops128Wait>0||car.walk12Hit>0)car.meeting.blocker=0;
            if(Crash8On&&meters>0){meters=Crash8Limit(car,meters);if(meters<=0)car.waitReason62="wreck or ramp";}
            if(meters>0){meters=Street13Limit(car,meters);if(meters<=0)car.waitReason62="police";}
            // A hard stop can cancel every attempt to start. Count that time toward backing up.
            car.stuck=car.speed<.1f?car.stuck+dt:0;
            if(meters>0)car.stops128Refused=0;
            if(meters<=0&&car.stuck>2&&signal>=1&&!car.held&&!wait&&car.crash8Past!=0&&
                !car.curving&&Mathf.Abs(car.crash8Want-car.offset86)>.3f&&car.steer79.Try86(car.lane)){
                // From where the axles are: the line can be all the way over while the car still stands behind the wreck.
                car.crash8Swerve=car.offset86;
                car.crash8Back=Mathf.Clamp(Mathf.Abs(car.crash8Want-car.crash8Swerve)*1.5f+2,3,7);
                if(car.hornIn<=0){Sound(car,1,.75f);car.hornIn=8;}
                car.stuck=0;
            }
            try{AdvanceManners22(car,ref meters,dt);}catch(System.Exception e){MannersFault22(e);}
            if(data.boltwood!=null&&meters>0){
                var nextLane=car.curving?OnCurve(car,car.along+meters,out _):lane+dir*meters;
                if(data.boltwood.Opening(nextLane,.5f*BodyLength(car)+.4f)){
                    car.gone=car.braking=true;car.speed=0;return;
                }
            }
            if(shoulder&&car.deck==null&&car.crash8Past==0&&car.crash8Swerve==0){
                Indicate22(ref car.manners22,3,dt);
                // Steer toward the outside edge only while rolling and clear of the curb.
                float shift=Mathf.Min(meters*.25f,Mathf.Max(0,car.shift71+BodyWidth(car)+.5f-car.drift71));
                var p=lane+dir*meters+Life21Right(dir)*shift;
                if(shift>0&&!town.Blocked(p+dir*(BodyLength(car)*.5f),BodyWidth(car)*.5f)&&
                   !ParkedHitsCar(p,dir,BodyLength(car),BodyWidth(car))&&!Obstacle22(car,p,dir))
                    car.drift71+=shift;
            }else if(car.crash8Past==0&&car.crash8Swerve==0)LaneStep71(car,meters,dt);
            MoveCar(car,meters);
            // At the last point the line has no tangent. Keep the last rolling pose.
            if(car.gone){car.traveled=car.odo79;return;}
            if(car.recover79>0){
                car.lane=car.at18;car.traveled=car.odo79;
                return;
            }
            PoseCar(car);
            if(Courier22(car))try{PullOver22(car,meters);}catch(System.Exception e){RoutineFault22(e);}
            if(Crash8On){
                if(car.pull22==0&&(!mannersLive22||car.manners22.move==Move22.Lane)){
                    // PoseCar is a steering target. At rest the wheels are still at the old pose.
                    var target=car.lane;
                    if(meters==0&&car.crash8Past==0)car.lane=lane;
                    Crash8Round(car);
                    car.lane=target;
                }
                Crash8Offset(car,meters,dt);
            }
            Collide16Aside(car,meters,dt,signal>=1&&!car.gone&&!car.playerAhead);
            FinishManners22(car,dt);
        }
        // Behind a car that is about to go round something: room for it to back up and try again.
        static float PassRoom88(Neighbor other)=>
            other.speed<1&&(other.crash8Past>0||other.waitReason62=="passing gap"||other.waitReason62=="wreck")?3:0;
        void PoseCar(Neighbor car){
            if(car.curving)car.lane=OnCurve(car,car.along,out car.forward);
            else car.lane=TrafficLane(car,car.position,car.to,out car.forward);
            car.deck=data.spans.ForRoad(car.lane,car.road.id);
        }
        void SubmitCars(float dt){
            carsFrame72=Time.frameCount;
            town.passing.Clear();town.model14=null;
            if(StreetLife)ParkedSubmit();
            Crash8SubmitParked();Events16SubmitCars();Summon124Mirrors(dt);
            for(int i=0;i<traffic.Count&&!hiddenTraffic;i++){
                var car=traffic[i];
                var pose=car.crash8!=0?Crash8Pose(car):Matrix4x4.TRS(data.spans.Position(car.lane,car.deck,.012f),data.spans.Rotation(car.lane,Heading(car.Facing),car.deck),Vector3.one);
                if(car.duty22!=Duty22.None)try{if(Vehicle22(car,ref pose,dt))continue;}catch(System.Exception e){RoutineFault22(e);}
                if(car.ride14&&summon124Active&&Summon124Body(car,pose))continue;
                Pass82(car,pose.GetPosition());
                if(PoseManners22(car,pose))continue;
                town.passing.Add(new Neighborhood.PassingCar{type=car.type,paint=car.color,cars128Id=car.ride14?Cars128Phone(Coop16Me):Cars128Traffic(car.uid),travel=car.traveled,braking=car.braking,
                    reverse79=car.backing79&&car.crash8==0,rack79=car.crash8==0?car.steer79.wheel79:null,dent=Crash8Shell(car),pose=pose,own=ModelOwn14(car,pose)});
            }
            flight275Cars=town.passing.Count;
        }
        void PublishCars(){
            int n=0;
            for(int i=0;i<traffic.Count&&n<Valley.Cars.Length;i++){
                var car=traffic[i];
                ref var c=ref Valley.Cars[n++];
                c.map=car.lane;c.forward=new Vector3(car.Facing.x,0,-car.Facing.y);
                c.pos=data.spans.Position(car.lane,car.deck,0);
                c.heading=Heading(car.Facing);c.speed=car.speed;
                c.role75=(int)car.manners22.job;
                c.horn23=car.horn23.Active23(Valley.Time);
                c.braking=car.braking;c.upper=car.deck!=null;c.type=car.type;c.id=car.uid;
                c.length=BodyLength(car);c.width=BodyWidth(car);
            }
            Valley.CarCount=n;
        }
    }

    public static class Traffic
    {
        // True when a moving car will pass within a few metres of this map
        // point, coming from no farther than "metres" away.
        public static bool Approaching(Vector2 map,float metres){
            for(int i=0;i<Valley.CarCount;i++){
                ref var car=ref Valley.Cars[i];
                var rel=map-car.map;
                if(rel.sqrMagnitude>metres*metres||car.speed<.3f)continue;
                var forward=new Vector2(car.forward.x,-car.forward.z);
                if(Vector2.Dot(rel,forward)>-1&&Mathf.Abs(rel.x*forward.y-rel.y*forward.x)<4)return true;
            }
            return false;
        }
    }
}
