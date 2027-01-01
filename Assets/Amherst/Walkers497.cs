using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial class Folk {
            internal Streets.Approach signal497;
            internal float startledUntil497;
        }

        bool WalkersNear497(Vector2 p)=>(p-folkCentre).sqrMagnitude<=60*60||coop16On&&Coop16Nearest2(p)<=60*60;

        // The nearest stop line often faces across the walk. Use the parallel
        // approach in that same signal group, including the return direction.
        Streets.Approach WalkersSignal497(Vector2 from,Vector2 to){
            var mid=(from+to)*.5f;
            var key=Cell(mid);
            var way=(to-from).normalized;
            Streets.Approach nearest=null,parallel=null;
            float best=16*16,alignment=-1;
            for(int pass=0;pass<2;pass++){
                for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                    var area=data.controls.Get(key+new Vector2Int(x,y));
                    if(area==null)continue;
                    foreach(var b in area.bars){
                        if(b.kind!=3)continue;
                        float d=(mid-b.point).sqrMagnitude;
                        if(pass==0){
                            if(d<best){best=d;nearest=b;}
                        }else if(b.group==nearest.group&&d<45*45){
                            float a=Mathf.Abs(Vector2.Dot(way,b.forward));
                            if(a>alignment){alignment=a;parallel=b;}
                        }
                    }
                }
                if(nearest==null)return null;
            }
            // At skewed junctions every head can share one phase.
            return parallel.phase==nearest.phase?nearest:parallel;
        }

        void WalkersCurb497(Folk f,Vector2 landing){
            f.goal=landing;f.from=f.map;f.state=FolkState.Waiting;
            f.signal497=WalkersSignal497(f.map,landing);
            f.pace=0;f.clock=1.15f+Valley.Hash01(f.id,4971)*.5f;f.think=.2f;
        }

        // A single vehicle phase leaves the other half of the cycle for walkers.
        readonly Streets.Approach walkersOpposite497=new Streets.Approach{kind=3};
        bool WalkersGreen497(Streets.Approach b,Vector2 walk,float clock){
            if(b==null||b.cycle?.At(clock)==Streets.Indication.Walk)return true;
            float along=Vector2.Dot(walk,b.forward);
            if(along*along>=.36f*walk.sqrMagnitude)return b.Aspect(clock)==2;
            walkersOpposite497.group=b.group;
            walkersOpposite497.phase=1-b.phase;
            walkersOpposite497.cycle=b.cycle;
            return walkersOpposite497.Aspect(clock)==2;
        }

        // One disposition per person. A long red must not give everyone a winning roll.
        static bool WalkersRisk497(int id,bool quiet)=>Valley.Hash01(id,497)<(quiet?.10f:.06f);

        void WalkersWait497(Folk f,float dt){
            float aim=Heading(f.goal-f.map);
            float look=f.clock>.8f?-.85f:f.clock>.32f?.85f:0;
            f.heading=FolkTurn(f.heading,aim+look,5*dt);
            if(f.think>0)return;
            f.think=.25f;
            if(f.clock>0)return;
            if(f.clock< -55||!WalkersNear497(f.map)){
                f.lead=-1;f.state=FolkState.Walking;f.want=aim+Mathf.PI;f.think=.5f;
                return;
            }
            var b=f.signal497;
            bool green=WalkersGreen497(b,f.goal-f.from,town.RoadTime);
            if(!green&&(!WalkersRisk497(f.id,true)||f.clock> -1))return;
            if(!WalkersClear497(f.map,f.goal,out bool quiet)||!green&&!WalkersRisk497(f.id,quiet))return;
            f.state=FolkState.Crossing;f.from=f.map;f.clock=0;folkCrossings++;
        }

        // Project the whole crossing onto the car's path. A stopped car behind
        // the stripe can yield even if its center is close to the walk.
        static bool WalkersThreat497(Vector2 from,Vector2 to,Vector2 at,Vector2 dir,float pace,float half,float width,ref bool quiet){
            if(pace<0){dir=-dir;pace=-pace;}
            var a=from-at;var b=to-at;
            var side=Right22(dir);
            float left=Vector2.Dot(a,side),right=Vector2.Dot(b,side);
            if(Mathf.Min(left,right)>width+.45f||Mathf.Max(left,right)<-width-.45f)return false;
            float start=Vector2.Dot(a,dir),end=Vector2.Dot(b,dir);
            float near=Mathf.Min(start,end)-half,far=Mathf.Max(start,end)+half;
            if(far<-.45f||near>30)return false;
            if(pace>.4f)quiet=false;
            return near<.45f||pace>.4f&&near<2+pace*3;
        }

        bool WalkersClear497(Vector2 from,Vector2 to,out bool quiet){
            quiet=true;
            Vector2 mid=(from+to)*.5f;
            for(int i=0;i<Valley.CarCount;i++){
                ref readonly var car=ref Valley.Cars[i];
                if(car.upper||(mid-car.map).sqrMagnitude>40*40)continue;
                if(WalkersThreat497(from,to,car.map,Direction(car.heading),car.speed,car.length*.5f,car.width*.5f,ref quiet))return false;
            }
            if(!coop16ServerOn&&!walking&&!aboard14&&!Coop16Riding&&floor==null&&
               WalkersThreat497(from,to,player,Direction(heading),speed,shellLength*.5f,shellWidth*.5f,ref quiet))return false;
            if(coop16On)for(int i=0;i<coop16Guests.Length;i++){
                if(i==Coop16Me||!Coop29Present(i))continue;
                var g=coop16Guests[i];
                if((g.flags&(F16Walking|F16Riding|F16Indoors))!=0)continue;
                int shape=(g.flags&F16Other)!=0?g.type:g.shape78;
                bool known=(uint)shape<Valley.CarLength.Length;
                if(WalkersThreat497(from,to,g.map,Direction(g.heading),g.speed,known?Valley.CarLength[shape]*.5f:2.5f,
                    known?Valley.CarWidth[shape]*.5f:1,ref quiet))return false;
            }
            return !FolkCarAcross(from,to);
        }

        // The body can still face the old lane when the route starts turning.
        static bool WalkersFront497(Neighbor c,Vector2 p){
            var d=p-c.lane;
            float ahead=Vector2.Dot(d,c.Facing);
            return ahead>0&&ahead<Nose440(c)+2&&Mathf.Abs(Vector2.Dot(d,Right22(c.Facing)))<BodyWidth(c)*.5f+.5f;
        }

        static bool WalkersEntering497(float side,Vector2 normal,Vector2 velocity)=>
            Mathf.Abs(side)<5&&Mathf.Abs(side+Vector2.Dot(normal,velocity)*1.8f)<=2.4f;

        // Only confirmed red runners reach this hook. Reuse the short backward step.
        void WalkersStartle497(Vector2 p,Vector2 velocity){
            if(velocity.sqrMagnitude<4||!WalkersNear497(p))return;
            var dir=velocity.normalized;
            int witness=-1;
            float best=12*12;
            foreach(int i in NearPeople22(p,12)){
                var f=folks[i];
                if(!f.alive||f.state!=FolkState.Waiting&&f.state!=FolkState.Crossing||
                    f.rag!=null||f.pinned||f.flee>0||f.bump>0||f.startledUntil497>Valley.Time)continue;
                var delta=f.map-p;
                float ahead=Vector2.Dot(delta,dir);
                if(delta.sqrMagnitude>=best||ahead<0||ahead>4+velocity.magnitude||
                   Mathf.Abs(Vector2.Dot(delta,Right22(dir)))>5)continue;
                witness=i;best=delta.sqrMagnitude;
            }
            if(witness<0)return;
            var person=folks[witness];
            person.startledUntil497=Valley.Time+4;
            var away=Right22(dir);
            if(Vector2.Dot(person.map-p,away)<0)away=-away;
            if(Life21ClearStep(person,person.map,person.map+away*.7f,true)){
                person.bumpWay=away;person.bump=.48f;person.flinch=1;
            }else React76(witness,Miss76);
        }

#if AMHERST_TESTS
        bool walkersPassed497;
        System.Collections.IEnumerator WalkersProbe497(){
            walkersPassed497=false;
            double end=Time.realtimeSinceStartupAsDouble+180;
            while(!ready&&Time.realtimeSinceStartupAsDouble<end)yield return null;
            if(!ready||!Living||!folkReady||!mannersLive22||coop16On){
                Debug.LogError("PROBE FAIL walkers497 needs solo -detail traffic and people");yield break;
            }
            int risk=0,quiet=0,ordinary=0,jay=0;
            for(int i=1;i<=10000;i++){
                if(WalkersRisk497(i,false)){risk++;jay=i;}
                if(WalkersRisk497(i,true))quiet++;else ordinary=i;
            }
            var bar=Stripe440(2851,7,1);
            if(bar==null||bar.kind!=3){Debug.LogError("PROBE FAIL walkers497 missing signal");yield break;}
            var side=Right22(bar.forward);
            var along=WalkersSignal497(bar.point-bar.forward*5,bar.point+bar.forward*5);
            var across=WalkersSignal497(bar.point-side*5,bar.point+side*5);
            bool directions=along!=null&&across!=null&&along.group==bar.group&&along.phase==bar.phase&&
                across.group==bar.group&&across.phase!=bar.phase;
            if(!directions){Debug.LogError("PROBE FAIL walkers497 directional signal");yield break;}
            var single=new Streets.Approach{kind=3,forward=Vector2.up,cycle=new Streets.Cycle{clearance=7}};
            directions&=!WalkersGreen497(single,Vector2.right,2)&&WalkersGreen497(single,Vector2.right,21);
            single.cycle.Call(1);
            directions&=WalkersGreen497(single,Vector2.right,single.cycle.WalkAt)&&
                !WalkersGreen497(single,Vector2.right,single.cycle.CountAt);
            var road=data.roads[2036];var dir=(road.points[2]-road.points[1]).normalized;
            page=0;mute=true;walking=false;crash8Scripted=true;
            int slot=-1;
            try{
                Place(road.points[1]+dir*92-Right22(dir)*19,Heading(dir));
                yield return Settle(25);
                EmptyRoad22();
                var car=Fixture22(road,2,60,Job22.Car,9);
                slot=FolkSlot();
                if(car==null||slot<0){Debug.LogError("PROBE FAIL walkers497 fixture");yield break;}
                car.manners22.driver=Driver22.Hurried;
                var stripe=car.lane+dir*21;
                var curb=stripe-Right22(dir)*5;
                var f=FolkMake(slot,curb,Heading(Right22(dir)));
                WalkersCurb497(f,stripe+Right22(dir)*5);
                int id=f.id;
                var head=Mathf.Abs(Vector2.Dot(bar.forward,Right22(dir)))>.65f?bar:across;
                f.id=ordinary;f.signal497=head;
                void Decide(float clock){
                    f.think=0;f.clock=clock;WalkersWait497(f,.1f);
                }
                void Phase(float t)=>town.TickRoads(Mathf.Repeat(t-town.RoadTime-head.group*4.71f+head.phase*19,38));
                Phase(22);Decide(-3);
                bool waits=f.state==FolkState.Waiting;
                Phase(16);Decide(-3);waits&=f.state==FolkState.Waiting;
                Phase(3);PublishCars();Decide(-3);
                bool looks=f.state==FolkState.Waiting;
                Valley.CarCount=0;Decide(-3);
                bool goes=f.state==FolkState.Crossing;
                f.state=FolkState.Waiting;f.signal497=null;f.from=curb;
                Decide(.95f);float first=f.heading;Decide(.5f);
                looks&=f.state==FolkState.Waiting&&Mathf.Abs(Angle(first,f.heading))>.2f;
                PublishCars();Decide(-1);looks&=f.state==FolkState.Waiting;
                Valley.CarCount=0;Decide(-1);looks&=f.state==FolkState.Crossing;
                f.id=jay;f.state=FolkState.Waiting;f.signal497=head;
                Phase(22);PublishCars();Decide(-3);
                bool breaks=f.state==FolkState.Waiting;
                Valley.CarCount=0;Decide(-3);breaks&=f.state==FolkState.Crossing;
                f.id=id;f.map=stripe;f.vel=default;
                peopleNear22.frame=-1;
                CutOff440(car,0,stripe-dir*6,dir*8,bar);
                bool startled=f.bump>0&&f.flinch>0;
                f.bump=f.flinch=0;
                int horns=solidHorns;
                const float dt=.05f;
                void Step(){
                    trafficClock+=dt;town.TickRoads(dt);collide16Stamp=-1;
                    FolkPublish();StepCars440(dt);
                }
                for(int i=0;i<120;i++)Step();
                bool stopped=car.speed==0&&car.braking&&Vector2.Dot(stripe-car.lane,dir)>Nose440(car);
                bool honk=solidHorns>horns&&car.horn23.Active23(Valley.Time);
                var held=car.lane;
                f.map=held+dir*(Nose440(car)+.7f);f.state=FolkState.Walking;
                for(int i=0;i<20;i++)Step();
                stopped&=car.lane==held&&car.speed==0;
                FolkRemove(slot);slot=-1;
                for(int i=0;i<40;i++)Step();
                bool restart=car.speed>1;
                walkersPassed497=risk>=500&&risk<=700&&quiet>risk&&directions&&waits&&looks&&goes&&breaks&&
                    startled&&stopped&&honk&&restart;
                Debug.Log($"PROBE {(walkersPassed497?"PASS":"FAIL")} walkers497 risk={risk}/10000 quiet={quiet} directions={directions} waits={waits} looks={looks} green={goes} jay={breaks} startled={startled} stopped={stopped} horn={honk} restart={restart}");
            }finally{
                if(slot>=0&&folks[slot].alive)FolkRemove(slot);
                crash8Scripted=false;
            }
        }
#endif
    }
}
