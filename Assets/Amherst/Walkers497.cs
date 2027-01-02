using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial class Folk {
            internal Streets.Cycle crossing497;
            internal float startledUntil497;
        }

        bool WalkersNear497(Vector2 p)=>(p-folkCentre).sqrMagnitude<=60*60||coop16On&&Coop16Nearest2(p)<=60*60;

        void WalkersCurb497(Folk f,Vector2 landing,Streets.Cycle cycle){
            f.walkCorner=null;f.crossing497=cycle;
            f.goal=landing;f.from=f.map;f.state=FolkState.Waiting;
            f.pace=0;f.clock=1.15f+Valley.Hash01(f.id,4971)*.5f;f.think=.2f;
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
            var cycle=f.crossing497;
            if(cycle==null){f.state=FolkState.Walking;f.think=0;return;}
            // Ask again if traffic blocked the entire WALK interval.
            cycle.Call(town.RoadTime);
            bool green=cycle.At(town.RoadTime)==Streets.Indication.Walk;
            if(!green&&(!WalkersRisk497(f.id,true)||f.clock> -1))return;
            if(!folkWalks.CanEnter(f.map,f.goal,green?null:f.id))return;
            f.state=FolkState.Crossing;f.from=f.map;f.clock=0;folkCrossings++;
        }

        const float WalkersSeconds497=3;
        static float WalkersReach497(float pace)=>Mathf.Max(30,2+WalkersSeconds497*Mathf.Abs(pace));

        // Allow for both crossing ends and the car's corners before checking its heading.
        static bool WalkersInRange497(Vector2 offset,float span,float pace,float half,float width){
            float radius=WalkersReach497(pace)+span+half+width+.45f;
            return offset.sqrMagnitude<=radius*radius;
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
            if(far<-.45f||near>WalkersReach497(pace))return false;
            float travel=pace*WalkersSeconds497;
            bool arrives=pace>0&&near<=travel;
            if(pace>.4f||arrives)quiet=false;
            return near<.45f||arrives||pace>.4f&&near<2+travel;
        }

        bool WalkersClear497(Vector2 from,Vector2 to,int? risk){
            bool quiet=true;
            Vector2 mid=(from+to)*.5f;
            float span=(to-from).magnitude*.5f;
            for(int i=0;i<Valley.CarCount;i++){
                ref readonly var car=ref Valley.Cars[i];
                float half=car.length*.5f,width=car.width*.5f;
                if(car.upper||!WalkersInRange497(mid-car.map,span,car.speed,half,width))continue;
                if(WalkersThreat497(from,to,car.map,Direction(car.heading),car.speed,half,width,ref quiet))return false;
            }
            if(!coop16ServerOn&&!walking&&!aboard14&&!Coop16Riding&&floor==null&&
               WalkersThreat497(from,to,player,Direction(heading),speed,shellLength*.5f,shellWidth*.5f,ref quiet))return false;
            if(coop16On)for(int i=0;i<coop16Guests.Length;i++){
                if(i==Coop16Me||!Coop29Present(i))continue;
                var g=coop16Guests[i];
                if((g.flags&(F16Walking|F16Riding|F16Indoors))!=0&&!Coop29Phone(g)||g.pose.pose==Lake27BoatPose)continue;
                int shape=(g.flags&F16Other)!=0||Coop29Phone(g)?g.type:g.shape78;
                bool known=(uint)shape<Valley.CarLength.Length;
                if(WalkersThreat497(from,to,g.map,Direction(g.heading),g.speed,known?Valley.CarLength[shape]*.5f:2.5f,
                    known?Valley.CarWidth[shape]*.5f:1,ref quiet))return false;
            }
            return (!risk.HasValue||WalkersRisk497(risk.Value,quiet))&&!FolkCarAcross(from,to);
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
            if(!Coop29OwnCrowd||velocity.sqrMagnitude<4||!WalkersNear497(p))return;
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
            static bool Gap(float bumper,float pace,bool expected){
                var at=Vector2.down*(bumper+2);
                bool calm=true;
                bool threat=WalkersInRange497(-at,5,pace,2,1)&&
                    WalkersThreat497(Vector2.left*5,Vector2.right*5,at,Vector2.up,pace,2,1,ref calm);
                if(threat==expected&&calm!=expected)return true;
                Debug.LogError($"PROBE FAIL walkers497 bumper={bumper} pace={pace} threat={threat} quiet={calm}");
                return false;
            }
            if(!Gap(29,18,true)||!Gap(32,18,true)||!Gap(54,18,true)||
               !Gap(29,-18,false)||!Gap(32,-18,false)||!Gap(32,2,false)||!Gap(1,.4f,true))yield break;
            int risk=0,quiet=0,ordinary=0,jay=0;
            for(int i=1;i<=10000;i++){
                if(WalkersRisk497(i,false)){risk++;jay=i;}
                if(WalkersRisk497(i,true))quiet++;else ordinary=i;
            }
            var bar=Stripe440(2851,7,1);
            if(bar==null||bar.kind!=3){Debug.LogError("PROBE FAIL walkers497 missing signal");yield break;}
            var road=data.roads[2036];var dir=(road.points[2]-road.points[1]).normalized;
            page=0;mute=true;walking=false;crash8Scripted=true;
            int slot=-1;
            try{
                var post=new Vector2(-390.74f,1558.69f);
                Place(post+Vector2.right*19,0);
                yield return Settle(25);
                Vector2 start,goal;
                Streets.Cycle cycle;
                while(!folkWalks.ProbeLink497(post,out start,out goal,out cycle)){
                    if(Time.realtimeSinceStartupAsDouble>end){Debug.LogError("PROBE FAIL walkers497 missing NavMesh crossing");yield break;}
                    yield return null;
                }
                EmptyRoad22();Valley.CarCount=0;
                slot=FolkSlot();
                if(slot<0){Debug.LogError("PROBE FAIL walkers497 no walker");yield break;}
                var test=FolkMake(slot,start,Heading(goal-start));
                float saved=cycle.start;
                bool looks,waits,breaks,goes;
                try{
                    test.id=ordinary;
                    folkWalks.ProbePhase497(cycle,town.RoadTime);
                    WalkersCurb497(test,goal,cycle);
                    void Decide(float clock){
                        test.think=0;test.clock=clock;WalkersWait497(test,.1f);
                    }
                    Decide(.95f);float first=test.heading;Decide(.5f);
                    looks=test.state==FolkState.Waiting&&Mathf.Abs(Angle(first,test.heading))>.2f;
                    Decide(-3);
                    waits=test.state==FolkState.Waiting;
                    folkWalks.ProbePhase497(cycle,town.RoadTime-10);
                    Decide(-3);waits&=test.state==FolkState.Waiting;
                    test.id=jay;Decide(-3);
                    breaks=test.state==FolkState.Crossing;
                    test.id=ordinary;WalkersCurb497(test,goal,cycle);
                    folkWalks.ProbePhase497(cycle,town.RoadTime-3);
                    Decide(-3);
                    goes=test.state==FolkState.Crossing;
                }finally{folkWalks.ProbePhase497(cycle,saved);}
                FolkRemove(slot);slot=-1;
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
                var landing=stripe+Right22(dir)*5;
                PublishCars();
                looks&=!WalkersClear497(curb,landing,null);
                breaks&=!WalkersClear497(curb,landing,jay);
                Valley.CarCount=0;
                looks&=WalkersClear497(curb,landing,null);
                f.state=FolkState.Crossing;f.map=stripe;f.vel=default;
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
                walkersPassed497=risk>=500&&risk<=700&&quiet>risk&&waits&&looks&&goes&&breaks&&
                    startled&&stopped&&honk&&restart;
                Debug.Log($"PROBE {(walkersPassed497?"PASS":"FAIL")} walkers497 risk={risk}/10000 quiet={quiet} waits={waits} looks={looks} green={goes} jay={breaks} startled={startled} stopped={stopped} horn={honk} restart={restart}");
            }finally{
                if(slot>=0&&folks[slot].alive)FolkRemove(slot);
                crash8Scripted=false;
            }
        }
#endif
    }
}
