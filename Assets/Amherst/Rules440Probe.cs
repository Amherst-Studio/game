#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        static bool boost440;
        bool passed440;
        Response440? force440;
        struct Counts440 {
            internal int red,sign,stoppedRed,stoppedSign,rights,breakers,wrongRed,bad,box,crashes,late;
            internal float worst;
        }

        // Only two car samples per sign and one fresh red per signal can run.
        const int MaxBreakers440=6*2+6;
        static bool Verdict440(in Counts440 c,bool scenes)=>
            scenes&&c.red==36&&c.sign==36&&c.bad==0&&c.crashes==0&&c.box==0&&c.late==0&&
            c.wrongRed==0&&c.breakers>=1&&c.breakers<=MaxBreakers440;

        static bool CheckVerdict440(){
            bool ok=true;
            void Test(string name,bool expected,int crashes=0,int box=0,int late=0,int wrongRed=0,int breakers=1,int red=36){
                var c=new Counts440{red=red,sign=36,breakers=breakers,crashes=crashes,box=box,late=late,wrongRed=wrongRed};
                bool pass=Verdict440(c,true)==expected;
                Debug.Log($"AMHERST rules440 verdict {name} {(pass?"PASS":"FAIL")}");
                ok&=pass;
            }
            Test("clean",true);
            Test("crash",false,crashes:1);
            Test("blocked",false,box:1);
            Test("late",false,late:1);
            Test("blocked plus late",false,box:1,late:1);
            Test("wrong red",false,wrongRed:1);
            Test("missing breakers",false,breakers:0);
            Test("excess breakers",false,breakers:MaxBreakers440+1);
            Test("too few samples",false,red:35);
            return ok;
        }

        // The last inbound segment identifies the stripe independently of the driver.
        Streets.Approach Stripe440(int id,int to,int step){
            var road=data.roads[id];var node=road.points[to];
            var dir=(node-road.points[to-step]).normalized;
            var key=Cell(node);
            Streets.Approach first=null;float best=20;
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                var area=data.controls.Get(key+new Vector2Int(x,y));
                if(area==null)continue;
                foreach(var b in area.bars){
                    float d=Vector2.Dot(node-b.point,dir);
                    if(b.road!=id||Vector2.Dot(dir,b.forward)<.96f||d<2||d>=best)continue;
                    best=d;first=b;
                }
            }
            return first;
        }

        Neighbor Approach440(Streets.Approach b,int to,int step,int exit,int way,float back,float velocity){
            var road=data.roads[b.road];var node=road.points[to];
            var f=(node-road.points[to-step]).normalized;
            // The stripe on South Pleasant is upstream of the last segment.
            float left=Vector2.Dot(node-b.point,f)+back;
            int next=to;
            while(true){
                if((uint)(next-step)>=road.points.Length)return null;
                var segment=road.points[next]-road.points[next-step];
                if(left<=segment.magnitude)break;
                left-=segment.magnitude;
                next-=step;
            }
            var start=road.points[next]+(road.points[next-step]-road.points[next]).normalized*left;
            var c=Life21TestCar(road,next,step,start,velocity,1);
            if(c==null)return null;
            c.type=Cars18.Sedan;c.manners22.cap=c.manners22.contour=float.PositiveInfinity;
            PlanWay(c);
            if(c.planAt!=to||c.planNode<0)return null;
            var r=data.roads[exit];
            int at=System.Array.IndexOf(r.points,node);
            if(at<0||(uint)(at+way)>=r.points.Length)return null;
            c.exit=r;c.exitTo=at;c.exitStep=way;
            var dir=(r.points[at+way]-node).normalized;
            c.turnKind=Vector2.Dot(dir,f)>.79f?0:Vector2.Dot(dir,Right22(f))>0?2:1;
            return c;
        }

        bool Free440(){
            if(rage27Car!=null||target440!=null||rage27Count!=0||firstActor440>=0||secondActor440>=0)return false;
            foreach(var c in carPool)if(c.life21==Rage27Held||c.life21==TargetHeld440)return false;
            return true;
        }

        StadiumTrace440 stadium440;
        sealed class StadiumTrace440 {
            internal Neighbor car;
            internal Streets.Approach bar,selected;
            internal bool skipExit,ordinary,rolled;
            internal int tick,cross=-1;
            struct Sample {
                internal long line,waiting;
                internal bool held;
                internal float meters,gap,speed;
                internal string Text()=>$"{line}/{(held?1:0)}/{waiting}/{meters:F3}/{gap:F3}/{speed:F2}";
            }
            readonly Sample[] samples=new Sample[220*3];
            float start;
            internal void Record(int phase){
                if(phase==0)start=car.traveled;
                ref var s=ref samples[tick*3+phase];
                s.line=selected?.source??0;s.waiting=car.driver.waiting?.source??0;
                s.held=car.driver.held440;s.meters=car.traveled-start;s.speed=car.speed;
                s.gap=bar.Gap440(car.lane,car.Facing,Nose440(car),BodyWidth(car)*.5f);
                rolled|=car.driver.rolled440;
                if(phase==2&&cross<0&&s.gap<0)cross=tick;
            }
            internal void Report(in Counts440 counts){
                string mode=skipExit?"exit-off":ordinary?"ordinary":"exit-on";
                int first=Mathf.Clamp(cross-5,0,Mathf.Max(0,tick-9));
                for(int i=first;i<=tick&&i<first+10;i++){
                    int k=i*3;
                    Debug.Log($"RULES440 TRACE {mode} road=635 sample=1 tick={i} before={samples[k].Text()} drive={samples[k+1].Text()} facing={samples[k+2].Text()}");
                }
                string cause="no crossing";
                if(cross>=0){
                    int k=cross*3;
                    cause=counts.stoppedSign!=0?"none (stopped before crossing)":
                        samples[k].line!=bar.source||samples[k].waiting!=bar.source?"lost stop line":
                        samples[k+1].gap>=0?"steering correction":"braking";
                }
                Debug.Log($"RULES440 TRACE {mode} sign={bar.source} line/held440/waiting/meters/gap/speed cross={cross} rolled={rolled} late={counts.late} past={counts.worst:F3} cause={cause}");
            }
        }

        bool Stadium440(bool skipExit,bool ordinary){
            var b=Stripe440(635,0,-1);
            if(b==null||b.kind!=1||b.source!=61795651)return false;
            ProbeMove(b.point+Right22(b.forward)*45,Heading(b.forward));Pose(1);SolidShell();
            Counts440 counts=default;
            stadium440=new StadiumTrace440{bar=b,skipExit=skipExit,ordinary=ordinary};
            try{
                Measure440(ref counts,b,0,-1,93,1,1);
                stadium440.Report(counts);
                return skipExit?stadium440.rolled&&stadium440.cross>=0:
                    counts.bad==0&&counts.stoppedSign==1&&counts.late==0;
            }finally{stadium440=null;}
        }

        void Measure440(ref Counts440 counts,Streets.Approach bar,int to,int step,int exit,int way,int sample){
            ProbeQuiet();
            var c=Approach440(bar,to,step,exit,way,sample==2?4:12,7);
            if(c==null){counts.bad++;return;}
            bool red=bar.kind==3;
            if(red){
                counts.red++;
                float phase=town.RoadTime+bar.group*4.71f-bar.phase*19;
                town.TickRoads(Mathf.Repeat((sample==1?18.02f:22)-phase,38));
                if(bar.Aspect(town.RoadTime)!=0){counts.bad++;return;}
            }else counts.sign++;
            if(sample==2)c.manners22.job=Job22.Delivery;
            if(sample==3){c.type=Cars18.BoxTruck;c.duty22=Duty22.Bus;}
            if(sample==4)c.manners22.job=Job22.Tractor;
            if(sample==5)c.type=Cars18.Police;
            if(stadium440!=null){
                // These IDs pick a roll and a normal stop regardless of earlier samples.
                c.uid=stadium440.ordinary?1:3;
                if(c.turnKind!=2||Break440(c,bar)==stadium440.ordinary||
                   !stadium440.ordinary&&!Roll440(c,bar)||ExitBlocker99(c,52)!=OwnUid16){
                    counts.bad++;return;
                }
                stadium440.car=c;
            }
            bool chosen=Break440(c,bar),run=false;
            bool stopped=false,crossed=false,wrong=false,standing=false,hit=false;
            float past=0,inside=0;
            const float dt=.05f;
            for(int tick=0;tick<220;tick++){
                if(stadium440!=null){stadium440.tick=tick;stadium440.selected=null;}
                trafficClock+=dt;town.TickRoads(dt);
                StepCars440(dt);
                float gap=bar.Gap440(c.lane,c.Facing,Nose440(c),BodyWidth(c)*.5f);
                hit|=c.crash8!=0;
                if(!crossed&&gap>=0&&gap<1.2f&&c.speed<.02f)stopped=true;
                if(!crossed&&gap<0){
                    crossed=true;
                    bool right=red&&stopped&&c.turnKind==2&&bar.Aspect(town.RoadTime)==0;
                    run=chosen&&c.violation440==bar&&!stopped&&(!red||bar.Aspect(town.RoadTime)==0&&bar.RedAge440(town.RoadTime)<1.65f);
                    if(right)counts.rights++;
                    else if(run)counts.breakers++;
                    else if(red&&bar.Aspect(town.RoadTime)==0&&!(c.driver.yellow71>0&&bar.RedAge440(town.RoadTime)<.95f)){counts.wrongRed++;wrong=true;}
                    else if(!red&&!stopped)wrong=true;
                }
                if(crossed&&c.speed<.05f&&gap<0){
                    if(wrong||!stopped)past=Mathf.Max(past,-gap);
                    if((c.lane-data.roads[bar.road].points[to]).sqrMagnitude<36)
                        inside+=dt;
                    standing|=inside>.75f;
                }
                if(crossed&&gap< -10||c.gone)break;
                if(red&&stopped&&!crossed&&tick==100){
                    // Release the queue on the real next green.
                    town.TickRoads(Mathf.Repeat(-town.RoadTime-bar.group*4.71f+bar.phase*19,38)+.05f);
                }
            }
            if(stopped){if(red)counts.stoppedRed++;else counts.stoppedSign++;}
            if(hit)counts.crashes++;
            if(standing)counts.box++;
            if(past>0){counts.late++;counts.worst=Mathf.Max(counts.worst,past);}
            if(hit||!crossed||wrong||standing||past>0||!stopped&&!run||!Free440()){
                counts.bad++;
                Debug.Log($"AMHERST rules440 missed road={bar.road} sample={sample} crossed={crossed} stop={stopped} late={past:F2} reason={c.waitReason62}");
            }
        }

        bool Queue440(){
            ProbeQuiet();
            var b=Stripe440(557,6,1);
            if(b==null)return false;
            ProbeMove(b.point+Right22(b.forward)*45,0);Pose(1);SolidShell();
            var lead=Approach440(b,6,1,557,1,10,6);
            var tail=Approach440(b,6,1,557,1,24,8);
            if(lead==null||tail==null)return false;
            lead.type=tail.type=Cars18.Police;
            var road=lead.road;var node=road.points[6];
            var block=Life21TestCar(road,7,1,node+(road.points[7]-node).normalized*8,0,1);
            block.holdFor=20;
            town.TickRoads(Mathf.Repeat(22-town.RoadTime-b.group*4.71f+b.phase*19,38));
            for(int i=0;i<180;i++){
                if(i==100)town.TickRoads(Mathf.Repeat(.2f-town.RoadTime-b.group*4.71f+b.phase*19,38));
                trafficClock+=.05f;town.TickRoads(.05f);StepCars440(.05f);
                if(b.Gap440(lead.lane,lead.Facing,Nose440(lead),BodyWidth(lead)*.5f)<0||
                   Vector2.Dot(lead.lane-tail.lane,b.forward)<5)return false;
            }
            bool waited=lead.speed<.1f&&tail.speed<.1f&&lead.exitBlock99==block.uid;
            traffic.Remove(block);
            for(int i=0;i<100;i++){trafficClock+=.05f;town.TickRoads(.05f);StepCars440(.05f);}
            return waited&&Vector2.Dot(lead.lane-b.point,b.forward)>0&&tail.traveled>14;
        }

        bool Order440(){
            ProbeQuiet();
            var a=Stripe440(525,15,1);var b=Stripe440(594,29,1);
            if(a==null||b==null||!a.allWay||!b.allWay)return false;
            ProbeMove(a.point+Right22(a.forward)*45,0);Pose(1);SolidShell();
            // Put the second arrival first in the list.
            var second=Approach440(b,29,1,594,1,11,5);
            var first=Approach440(a,15,1,525,1,5,3);
            if(first==null||second==null)return false;
            first.type=second.type=Cars18.Police;
            bool stopA=false,stopB=false,left=false;
            for(int i=0;i<320;i++){
                trafficClock+=.05f;town.TickRoads(.05f);StepCars440(.05f);
                stopA|=first.driver.stopped440;stopB|=second.driver.stopped440;
                if(a.Gap440(first.lane,first.Facing,Nose440(first),BodyWidth(first)*.5f)<0)left=true;
                if(b.Gap440(second.lane,second.Facing,Nose440(second),BodyWidth(second)*.5f)<0)
                    return left&&stopA&&stopB;
            }
            return false;
        }

        // Straight approaches isolate right of way from bends in the town roads.
        Road Axis440(Vector2 node,Vector2 f){
            return new Road{id=525,type=3,points=new[]{node-f*90,node,node+f*90}};
        }
        Neighbor AtStop440(Road road,int step,Road exit,int way){
            var node=road.points[1];
            var f=(node-road.points[1-step]).normalized;
            var c=Life21TestCar(road,1,step,node-f*9,0,1);
            c.type=Cars18.Sedan;c.lane=c.position+Right22(f)*1.65f;
            c.manners22.cap=c.manners22.contour=float.PositiveInfinity;
            c.planned=true;c.planAt=c.exitTo=1;c.nodePoint=node;c.planNode=NodeAt(node);
            c.exit=exit;c.exitStep=way;c.turnKind=exit==road?0:1;
            return c;
        }

        float Sign440(Neighbor c,Streets.Approach bar,float dt)=>
            Signal440(c,bar,dt,Nose440(c),BodyWidth(c)*.5f);

        bool FourWay440(){
            ProbeQuiet();
            var node=data.roads[525].points[15];
            ProbeMove(node+new Vector2(20,20),0);Pose(1);SolidShell();
            var x=Axis440(node,Vector2.right);var y=Axis440(node,Vector2.up);
            var first=AtStop440(x,1,y,-1);
            var mail=AtStop440(y,1,y,1);
            mail.type=Cars18.Van;mail.duty22=Duty22.Mail;
            AtStop440(x,-1,x,-1);AtStop440(y,-1,y,-1);
            if(first.planNode<0||TrafficCanYield(mail))return false;
            const float dt=.05f;
            for(int i=0;i<4;i++){
                var c=traffic[i];
                var bar=new Streets.Approach{kind=1,allWay=true,road=x.id,forward=c.forward,width=2,
                    point=c.lane+c.forward*(Nose440(c)+.55f)};
                c.manners22.job=Job22.Delivery;
                c.signal440=Sign440(c,bar,1.5f);
                if(!c.driver.stopped440||c.held)return false;
                c.want=c.planNode;
                TracePath(c,i);
            }
            for(int tick=0;tick<240;tick++){
                for(int i=0;i<4;i++){
                    var c=traffic[i];
                    c.signal440=Sign440(c,c.driver.waiting,dt);
                    if(c.holding<0)Junction(c,i,dt);
                    if(c.holding>=0){
                        if(tick<80||c!=first)return false;
                        // A reservation alone does not clear the intersection.
                        for(int k=0;k<140;k++){
                            TracePath(c,i);DriveCar(c,i,dt);
                            if(c.crash8!=0)return false;
                            if(!c.curving&&c.road==y&&c.lane.y<node.y-10)return true;
                        }
                        return false;
                    }
                }
            }
            return false;
        }

        bool LeftTurn440(){
            ProbeQuiet();
            var node=data.roads[525].points[15];
            var c=AtStop440(Axis440(node,Vector2.right),1,Axis440(node,Vector2.up),-1);
            ProbeMove(node+Vector2.up*5.5f,Heading(Vector2.right));
            walking=true;floor=c.deck;
            int saved=coop29SolidCount;
            var original=coop29Solids[saved];
            try{
                if(!ClearTurn440(c,false))return false;
                heading=Heading(Vector2.down);
                if(!ClearTurn440(c,false))return false;
                ref var b=ref coop29Solids[coop29SolidCount++];
                b.map=node+Vector2.up*5.5f;b.forward=Vector2.left;b.speed=0;b.size=new Vector3(1.93f,1,4.3f);
                if(!ClearTurn440(c,false)||ExitBlocker99(c)!=0)return false;
                b.map=node+Vector2.down*6+Vector2.right*1.65f;
                if(ExitBlocker99(c)!=OwnUid16)return false;
                b.map=node+Vector2.right*12;b.speed=8;
                if(ClearTurn440(c,false))return false;
                coop29SolidCount=saved;
                if(Junction(c,0,.05f)==0||c.holding!=c.planNode)return false;
                player=node;
                var bar=new Streets.Approach{kind=1,point=node,forward=c.forward,width=2};
                return Crossing440(bar,c)&&!PedestrianClear440(c.lane,node,c.forward,Nose440(c),BodyWidth(c)*.5f);
            }finally{walking=false;coop29Solids[saved]=original;coop29SolidCount=saved;}
        }

        bool ExitQueue440(int distance){
            ProbeQuiet();
            var node=data.roads[525].points[15];var f=Vector2.right;
            var road=Axis440(node,f);
            var bar=new Streets.Approach{kind=1,road=road.id,point=node-f*10,forward=f,width=2};
            ProbeMove(node+Vector2.up*45,0);
            var c=Life21TestCar(road,1,1,node-f*distance,8,1);
            var block=Life21TestCar(road,2,1,node+f*25,0,2);
            if(!Pick440(c,bar,true))return false;
            PlanWay(c);
            if(c.planned!=(distance==59))return false;
            if(c.planned){c.exit=road;c.exitTo=c.exitStep=1;c.turnKind=0;}
            Sign440(c,bar,.05f);
            if(!c.driver.held440||c.driver.run440||c.driver.rolls71)return false;
            Life21TestLane(c,road,1,1,node-f*58);
            if(!c.planned)PlanWay(c);
            c.exit=road;c.exitTo=c.exitStep=1;c.turnKind=0;
            Sign440(c,bar,.05f);
            if(ExitBlocker99(c,52)!=block.uid||!c.driver.held440)return false;
            traffic.Remove(block);c.driver.Reset();
            Sign440(c,bar,.05f);
            return c.driver.run440;
        }

        bool Hits440(){
            var r=data.roads[857];var dir=(r.points[5]-r.points[4]).normalized;
            var start=r.points[4]+dir*36;
            bool ok=true;
            foreach(var response in new[]{Response440.Calm,Response440.Horn,Response440.Chase}){
                ProbeQuiet();rage27Ready=0;force440=response;
                var c=Life21TestCar(r,5,1,start,0,1);
                ProbeMove(c.lane-dir*7,Heading(dir));Pose(1);SolidShell();
                player=lastPose=c.lane-dir*((shellLength+BodyLength(c))*.5f+shellShift+Rage27Contact*.5f);
                speed=4;Engage();
                int before=solidHorns;
                Collide16Part(0);ParkPhysics();speed=0;
                bool hit=rage27Count==1&&rage27Hits[0].car==c;
                bool honk=solidHorns>before;
                ProbeMove(c.lane+dir*32,Heading(dir));
                Rage27Tick(.05f);Rage27Tick(.05f);
                bool chase=rage27Car==c&&c.life21==Rage27Held;
                ProbeMove(c.lane+dir*240,Heading(dir));Rage27Tick(.05f);
                bool pass=hit&&honk==(response!=Response440.Calm)&&chase==(response==Response440.Chase)&&Free440();
                Debug.Log($"AMHERST rules440 hit={response} contact={hit} horn={honk} chase={chase} released={Free440()}");
                ok&=pass;
                if(!pass)Rage27Reset();
            }
            return ok;
        }

        bool Pick440(Neighbor c,Streets.Approach b,bool run){
            for(int i=0;i<128;i++){
                if(Break440(c,b)==run&&(!run||b.kind!=1||!Roll440(c,b)))return true;
                c.uid=NextCar440();
            }
            return false;
        }

        bool RedGap440(){
            ProbeQuiet();
            var bar=Stripe440(600,10,1);
            if(bar==null)return false;
            ProbeMove(bar.point+Right22(bar.forward)*40,0);Pose(1);SolidShell();
            var runner=Approach440(bar,10,1,2541,1,7,8);
            if(runner==null||!Pick440(runner,bar,true))return false;
            TracePath(runner,0);
            town.TickRoads(Mathf.Repeat(18.05f-town.RoadTime-bar.group*4.71f+bar.phase*19,38));
            var road=data.roads[637];var node=road.points[0];
            var across=Life21TestCar(road,0,-1,node+(road.points[1]-node).normalized*8,6,2);
            if(across==null)return false;
            collide16Stamp=-1;
            Signal440(runner,0,.05f);
            if(!runner.driver.held440||runner.driver.run440)return false;
            traffic.Remove(across);collide16Stamp=-1;
            Signal440(runner,0,.05f);
            if(!runner.driver.run440)return false;
            town.TickRoads(1.65f);
            Signal440(runner,0,.05f);
            return runner.driver.held440&&!runner.driver.run440;
        }

        bool PairCars440(Streets.Approach bar,out Neighbor runner,out Neighbor angry){
            angry=null;
            runner=Approach440(bar,15,-1,702,-1,3,8);
            if(runner==null||!Pick440(runner,bar,true))return false;
            var road=data.roads[857];var node=road.points[5];var dir=(node-road.points[4]).normalized;
            angry=Life21TestCar(road,5,1,node-dir*13,9,2);
            if(angry==null)return false;
            angry.manners22.cap=angry.manners22.contour=float.PositiveInfinity;
            return true;
        }

        bool Pair440(){
            ProbeQuiet();rage27Ready=0;force440=Response440.Chase;collide16Stamp=-1;
            var bar=Stripe440(702,15,-1);
            ProbeMove(bar.point+Right22(bar.forward)*40,0);Pose(1);SolidShell();
            if(!PairCars440(bar,out var runner,out var angry))return false;
            bool ran=false,follow=false;float moved=0;
            const float dt=.05f;
            int before=solidHorns;
            for(int tick=0;tick<660;tick++){
                trafficClock+=dt;town.TickRoads(dt);
                collide16Stamp=-1;StepCars440(dt);Rage27Tick(dt);
                ran|=bar.Gap440(runner.lane,runner.Facing,Nose440(runner),BodyWidth(runner)*.5f)<0;
                if(target440==runner&&rage27Car==angry){
                    follow=true;moved=Mathf.Max(moved,rage27Pilot.travel);
                }else if(follow||tick>60)break;
            }
            Debug.Log($"AMHERST rules440 NPC sign={ran} followed={follow} travel={moved:F1} released={Free440()}");
            return ran&&follow&&moved>2&&solidHorns>before&&Free440();
        }

        IEnumerator Rules440Probe(){
            passed440=false;
            if(!CheckVerdict440()){Debug.LogError("AMHERST rules440 FAIL verdict self-test");yield break;}
            double deadline=Time.realtimeSinceStartupAsDouble+225;
            while(!ready&&Time.realtimeSinceStartupAsDouble<deadline)yield return null;
            if(!ready||!Living||!Valley.Has("-detail")||coop16On){
                Debug.LogError("AMHERST rules440 FAIL needs -detail and solo traffic");yield break;
            }
            page=0;mute=true;testThrottle=false;castHeld.Clear();castTaps.Clear();
            StreetSetStars(0);street13Health=Street13MaxHealth;
            var sites=new (int id,int to,int step,int exit,int way)[]{
                (2851,7,1,941,-1),(557,6,1,557,1),(3480,4,1,2534,1),
                (1952,2,1,209,1),(255,51,-1,255,-1),(5134,0,-1,4835,-1),
                (631,8,1,631,1),(857,12,1,857,1),(702,15,-1,702,-1),
                (525,15,1,525,1),(635,0,-1,93,1),(447,0,-1,970,-1)
            };
            Counts440 counts=default;
            bool hits=false,pair=false,queue=false,order=false;
            try{
                crash8Scripted=true;boost440=true;walking=false;
                foreach(var site in sites){
                    if(Time.realtimeSinceStartupAsDouble>=deadline)break;
                    var b=Stripe440(site.id,site.to,site.step);
                    if(b==null){counts.bad++;continue;}
                    ProbeMove(b.point+Right22(b.forward)*45,Heading(b.forward));Pose(1);SolidShell();
                    for(int sample=0;sample<6;sample++)
                        Measure440(ref counts,b,site.to,site.step,site.exit,site.way,sample);
                    ProbeQuiet();yield return null;
                }
                queue=Queue440();order=Order440();
                bool gap=RedGap440();
                bool four=FourWay440(),left=LeftTurn440(),near=ExitQueue440(59),far=ExitQueue440(61);
                Debug.Log($"AMHERST rules440 fourWay={four} left={left} exit59={near} exit61={far}");
                ProbeQuiet();
                Teleport(data.roads[857].points[5],0);
                for(int i=0;(i<30||town.Queued>0)&&Time.realtimeSinceStartupAsDouble<deadline;i++)yield return null;
                if(Time.realtimeSinceStartupAsDouble>=deadline){
                    Debug.LogError("AMHERST rules440 FAIL timeout");yield break;
                }
                walking=false;
                hits=Hits440();pair=Pair440();
                force440=null;
                bool replay=Stadium440(true,false),roll=Stadium440(false,false),ordinary=Stadium440(false,true);
                Debug.Log($"AMHERST rules440 stadium replay={replay} roll={roll} ordinary={ordinary}");
                ProbeQuiet();
                int total=counts.red+counts.sign;
                passed440=Verdict440(counts,replay&&roll&&ordinary&&hits&&pair&&queue&&order&&gap&&four&&left&&near&&far&&Free440()&&Time.realtimeSinceStartupAsDouble<deadline);
                Debug.Log($"AMHERST rules440 {(passed440?"PASS":"FAIL")} red={counts.red} stoppedRed={counts.stoppedRed} signs={counts.sign} stoppedSigns={counts.stoppedSign} rights={counts.rights} breakers={counts.breakers} expected=1..{MaxBreakers440} wrongRed={counts.wrongRed} late={counts.late} worstMeters={counts.worst:F2} box={counts.box} crashes={counts.crashes} correct={total-counts.bad}/{total} queue={queue} order={order} redGap={gap} hits={hits} pair={pair} released={Free440()}");
            }finally{
                boost440=false;force440=null;crash8Scripted=false;Rage27Reset();
            }
        }
    }
}
#endif
