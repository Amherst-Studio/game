#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Side15Host
    {
        internal void Jam86(Homecoming game,Vector2 front,Vector2 way){
            Collide16ProbeRace(game,front-way*40,front+way*160);
            Collide16ProbePut(0,front-way*10,way);
            var r=side15Rival[0];
            r.along=r.best=r.mark=30;r.pathIndex=1;
            for(int i=1;i<Side15RivalCount;i++){
                side15Rival[i].done=true;side15Rival[i].map=front-way*(40+i*10);
            }
            Collide16ProbeGo();
        }
        internal int Skips86=>side15Skips;
    }

    public sealed partial class Homecoming
    {
        int groundPassed96;
        IEnumerator GroundProbe96(){
            mute=true;page=0;trafficNone=true;crash8NoParked=true;
            if(auditTarget==null){auditTarget=TestPicture(1920,1080);lens.targetTexture=auditTarget;}
            Valley.RequestWeather(0,true);
            yield return Settle(10);
            var sites=new Vector2[]{
                // Six isolated patches, six driveways, then the gravel on road 1558.
                new Vector2(-3514.5f,12145),new Vector2(-3569,12151),
                new Vector2(-3545.5f,12163),new Vector2(3974,12348.5f),
                new Vector2(3924.5f,12376.5f),new Vector2(3876,12403.5f),
                new Vector2(598.25f,-3362.75f),new Vector2(597.25f,-3034.75f),
                new Vector2(186.25f,-2683.75f),new Vector2(362.25f,-2668.25f),
                new Vector2(752.25f,-2561.75f),new Vector2(457.25f,-2345.75f),
                new Vector2(-8495.85f,-7220.25f)
            };
            for(int i=0;i<sites.Length;i++){
                Vector2 at=sites[i];
                Valley.RequestHour(12,true);
                Place(at,0);
                yield return Settle(6);
                var road=town.Street(at);
                Vector2 along=Direction(road.heading);
                bool highway=i==12;
                // Look from the street so the entrance is visible in both sets.
                Vector2 offset=highway?new Vector2(-along.y,along.x)*4:(road.point-at).normalized*7-along*9;
                Place(at+offset*2,Heading(-offset));
                // Match the 3-second view after the body slid past the lane stripe.
                var aim=highway?data.World(new Vector2(-8494.472f,-7219.676f),.075f):data.World(at);
                HoldCamera(aim+new Vector3(offset.x,highway?1.2f:7,-offset.y),aim,highway?48:62);
                yield return Settle(24);
                string id="ground96-"+(i+1);
                yield return Shot(id);
                var foot=GroundKind(at);
                var tire=GroundKind(at,false);
                bool open=foot==Valley.Ground.Grass||foot==Valley.Ground.Forest;
                bool paved=foot==Valley.Ground.Asphalt||foot==Valley.Ground.Concrete;
                bool ok=town.Tile(at)!=null&&foot==tire&&(i<6?open:paved)&&(!highway||road.id==1558);
                if(ok)groundPassed96++;
                Debug.Log($"PROBE {(ok?"PASS":"FAIL")} {id} at={at} road={road.id} foot={foot} tire={tire}");
                ReleaseCamera();
            }
        }

        const int StuckCases86=10;
        int passed86;
        Neighbor Driver86(Road road,int step,int to,Vector2 point){
            var c=SpawnAt(road,step,to,point,true,true);
            if(c==null)return null;
            c.type=Cars18.Hatchback;c.manners22.job=Job22.Car;c.manners22.seeking=false;
            c.speed=c.startSpeed=8;
            return c;
        }
        partial class Neighbor {
            internal int lastChain98,chainUid98;
        }
        void SampleChain98(Neighbor c){
            int tick=Mathf.Min(3,(int)(c.stuck/20));
            if(c.chainUid98!=c.uid){c.chainUid98=c.uid;c.lastChain98=0;}
            if(tick>c.lastChain98)Chain86(c,tick*20);
            c.lastChain98=tick;
        }
        readonly Neighbor[] chain86=new Neighbor[PoolCars];
        static int Blocker86(Neighbor c)=>c.waitUid62!=0?c.waitUid62:
            c.meeting.yieldTo!=0?c.meeting.yieldTo:c.meeting.blocker;
        void Chain86(Neighbor c,int seconds){
            int n=0;
            while(c!=null){
                for(int i=0;i<n;i++)if(chain86[i]==c){
                    Debug.Log($"PROBE INFO stuck86 chain={seconds}s cycle={c.uid}");
                    return;
                }
                chain86[n++]=c;
                int id=Blocker86(c);
                string light=c.driver.Light86(town.RoadTime);
                var person=c.waitReason62=="walker"&&c.walker100>=0?published100[c.walker100]:null;
                string detail=person==null?"":$" walker={person.id} state={person.state} act={person.act} place={person.map} distance={Vector2.Distance(person.map,c.lane):F2}m";
                bool service=c.speed<.2f&&(Unloading22(c)||c.duty22==Duty22.Bus&&c.flash22);
                string stop=service?(c.duty22==Duty22.Bus||c.manners22.job==Job22.Bus?"bus":
                    c.duty22==Duty22.Refuse?"refuse":"delivery"):
                    light=="red"&&c.waitReason62=="signal or stop"?"red":"none";
                Debug.Log($"PROBE INFO stuck86 chain={seconds}s link={n} uid={c.uid} at={c.lane} forward={c.forward} road={c.road.id} wait={c.waitReason62} blocker={id}{detail} holding={c.holding} want={c.want} held={c.held} planned={c.planned} node={c.planNode} exit={c.exit?.id} light={light} reaction={c.driver.green71:F2} speed={c.speed:F3} duty={c.duty22} job={c.manners22.job} move={c.manners22.move} stop={stop} stuck={c.stuck:F2}");
                if(id<=0)return;
                c=ById22(id);
                if(c==null)Debug.Log($"PROBE INFO stuck86 chain={seconds}s missing={id}");
            }
        }
        Neighbor Lead86(Neighbor car){
            // Follow the recorded blockers. A cycle has no unique leader.
            var first=car;
            for(int n=0;n<traffic.Count;n++){
                int id=Blocker86(car);
                var next=id>0?ById22(id):null;
                if(next==null||next==first||next.speed>.2f)break;
                car=next;
            }
            return car;
        }
        void Trace86(Neighbor c){
            Debug.Log($"PROBE INFO stuck86 uid={c.uid} type={c.type} road={c.road.id} step={c.step} to={c.to} at={c.lane} dir={c.forward} shift={c.shift71:F2} curve={c.curving} exit={c.exit?.id} holding={c.holding} held={c.held} wait={c.waitReason62} blocker={c.waitUid62} past={c.crash8Past} stuck={c.stuck:F2} retry={c.manners22.retry:F2}");
        }
        IEnumerator StuckProbe86(){
            mute=true;page=0;
            if(auditTarget==null){auditTarget=TestPicture(1920,1080);lens.targetTexture=auditTarget;}
            Valley.RequestWeather(0,true);Valley.RequestHour(17.5f,true);
            yield return Settle(10);
            Time.captureDeltaTime=.05f;
            var sites=TownRoads71();
            string[] names={"King Street","Massachusetts Avenue","ramp 2","ramp 6","ramp 7","jam","delivery","dead end",
                "delivery with oncoming traffic","delivery, three cars behind"};
            int retries=0;
            for(int k=0;k<StuckCases86;k++){
                var side=Side15Host.Market15Live;
                bool townSite=k<2,ramp=k>=2&&k<=4,jam=k==5,dead=k==7,delivery=k==6||k>=8;
                Vector2 goal=default,way=default;
                Road road=null;
                int step=1,to=0;
                float shoulder=0;
                if(townSite){
                    foreach(var s in sites)if(s.name71==names[k]){goal=s.center71;way=s.way71;shoulder=s.half71+.85f;break;}
                }else if(ramp){
                    int i=k==2?2:k+3;
                    way=Side15Host.Side15RampWay[i];
                    goal=Side15Host.Side15RampAt[i]+way*(Side15Host.Side15RampLen*.5f);
                }else if(jam){
                    if(side!=null&&Side15ProbeStraightRoad(out var lane,out way))goal=lane+way*60;
                    else way=default;
                }else{
                    foreach(var r in data.roads){
                        if(r.type<(dead?1:2)||data.controls.direction[r.id]!=0||r.points.Length<2)continue;
                        int end=r.points.Length-1;
                        for(int j=1;j<=end;j++){
                            var delta=r.points[j]-r.points[j-1];
                            float required=k==8?152:k==9?150:65;
                            if(delta.sqrMagnitude<required*required||WorldData.HalfRoad(r,j,.5f)>4.2f)continue;
                            if(dead){
                                if(j==end&&DeadEnd(r,j-1,1))step=1;
                                else if(j==1&&DeadEnd(r,j,-1))step=-1;
                                else continue;
                            }
                            to=step==1?j:j-1;way=delta.normalized*step;
                            goal=r.points[to]-way*(dead?0:k==8?104:k==9?42:22);road=r;break;
                        }
                        if(road!=null)break;
                    }
                }
                if(way==default){Debug.Log($"PROBE FAIL stuck86 {names[k]} no site");continue;}
                if(townSite){
                    var eye=goal+Life21Right(way)*shoulder;
                    Place(eye-way*3,Heading(way));walking=true;parked=eye-way*350;
                    HoldCamera(data.World(eye,1.65f),data.World(goal+way*35,1.2f),62);
                }else{
                    if(walking)Side15BoardCar();
                    Teleport(goal+way*(ramp?70:k==9?-114:-55),Heading(ramp?-way:way));
                    HoldCamera(data.World(goal-way*17,10),data.World(goal,1),62);
                }
                for(int w=0;w<20||Side15Loading&&w<600;w++)yield return null;
                Neighbor car=null,van=null,oncoming=null;
                var drivers=new Neighbor[k==9?3:1];
                var ids=new int[drivers.Length];
                int left=0,right=0,home=0;
                bool met=false;
                int skips=side?.Skips86??0;
                float stopped=0,longestStop98=0;
                if(townSite){
                    // Match the town survey, including queues that form late.
                    float longest=-1;int leadId=0,tailId=0,blocker=0;
                    string reason=null;
                    var meetings=new int[PoolCars];
                    for(float t=0;t<60;t+=Valley.Dt){
                        yield return null;
                        foreach(var c in traffic){
                            if(c.duty22!=Duty22.None||c.life21!=0||
                                (c.lane-goal).sqrMagnitude>260*260)continue;
                            if(k==0&&c.meeting.first>0&&meetings[c.uid%PoolCars]!=c.uid){
                                meetings[c.uid%PoolCars]=c.uid;
                                Trace86(c);
                                var peer=ById22(c.meeting.first);
                                if(peer!=null)Trace86(peer);
                            }
                            SampleChain98(c);
                            if(c.stuck<=longest)continue;
                            var head=Lead86(c);
                            longest=c.stuck;tailId=c.uid;leadId=head.uid;
                            reason=head.waitReason62;blocker=head.waitUid62;
                        }
                    }
                    Debug.Log($"PROBE INFO stuck86 {names[k]} longest={longest:F1}s tail={tailId} leader={leadId} wait={reason} blocker={blocker}");
                    longestStop98=longest;
                    car=ById22(leadId);
                    if((car==null||!traffic.Contains(car))&&longest<35){
                        car=null;
                        foreach(var c in traffic)if(c.road.name==names[k]&&c.crash8==0&&
                           (car==null||(c.lane-goal).sqrMagnitude<(car.lane-goal).sqrMagnitude))car=c;
                    }
                    if(car!=null){
                        if(car.gone){
                            Trace86(car);
                            Debug.Log($"PROBE INFO stuck86 ended direction={data.controls.direction[car.road.id]} position={car.position} points={car.road.points.Length} plan={car.planAt} recover={car.recover79}");
                        }
                        Debug.Log($"PROBE INFO stuck86 {names[k]} tracking={car.uid} road={car.road.name} meeting={car.meeting.yieldTo} move={car.manners22.move} held={car.held} gone={car.gone} at={car.lane}");
                        stopped=car.stuck;
                        way=car.Facing;goal=car.lane+way*12;
                    }
                }else if(jam){
                    Side15ProbeEmpty();
                    for(int j=0;j<3;j++){
                        Side15ProbeStand(goal+way*(6.5f*j),way);
                        Side15ProbeStand(goal+way*(6.5f*j+1)-Life21Right(way)*3.2f,-way);
                    }
                    Side15ProbeKerb(2.6f);side.Jam86(this,goal,way);
                }else{
                    if(delivery)ResetTraffic();
                    else Side15ProbeEmpty();
                    if(ramp){
                        if(Side15ProbeCar(goal-way*62,way))car=side15ProbeCar;
                    }else{
                        if(dead)car=SpawnAt(road,step,to,goal-way*30,true,true);
                        else{
                            // SpawnAt reserves 28 m behind each driver. Let them queue naturally.
                            for(int j=0;j<drivers.Length;j++){
                                drivers[j]=Driver86(road,step,to,goal-way*(30+30*j));
                                ids[j]=drivers[j]?.uid??0;
                            }
                            car=drivers[0];
                            van=Driver86(road,step,to,goal);
                            if(van!=null){
                                van.type=Cars18.BoxTruck;van.speed=van.startSpeed=0;
                                van.manners22.job=Job22.Delivery;van.manners22.move=Move22.Dwell;
                            }
                            if(k==8)oncoming=Driver86(road,-step,to-step,goal+way*83);
                        }
                    }
                }
                // A single clear-out still lets the stream refill the opposing lane.
                float spawn=spawnClock,stream=streamClock;
                if(delivery){
                    spawnClock=streamClock=65;
                    Debug.Log($"PROBE INFO stuck86 case={k} road={road.id} segment={to} half={WorldData.HalfRoad(road,to,.5f):F4} way={way}");
                }
                int uid=car?.uid??0;
                float elapsed=0,turn=0,gap=99,past=-99;
                bool shot=false,through=false,returned=false;
                int vanId=van?.uid??0,oppositeId=oncoming?.uid??0;
                var last=default(Vector2);var facing=last;
                while(elapsed<60){
                    Vector2 p,f;
                    if(jam){
                        if(side15ProbeStands.Count!=6||!side.Collide16ProbeRival(0,out p,out f,out _))break;
                        Side15ProbeKeepJam();
                    }else{
                        if(k==9&&home!=0&&home<7){
                            var next=drivers[(home&2)==0?1:2];
                            if(next!=car){car=next;uid=car?.uid??0;facing=default;}
                        }
                        if(car==null||car.uid!=uid||!traffic.Contains(car)||delivery&&van==null){
                            Debug.Log($"PROBE INFO stuck86 lost leader={uid} current={car?.uid} present={traffic.Contains(car)}");
                            break;
                        }
                        if(townSite){
                            SampleChain98(car);
                            longestStop98=Mathf.Max(longestStop98,car.stuck);
                        }
                        if(van!=null){
                            if(van.uid!=vanId||!traffic.Contains(van)||van.crash8!=0||van.manners22.move!=Move22.Dwell)break;
                            van.manners22.dwell=0;
                            if(k==8&&!met){
                                if(oncoming==null||oncoming.uid!=oppositeId||!traffic.Contains(oncoming)||oncoming.crash8!=0)break;
                                met=Vector2.Dot(oncoming.lane-car.lane,way)< -5;
                                if(!met&&car.crash8Past!=0)break;
                            }
                            for(int j=0;j<drivers.Length;j++){
                                int bit=1<<j;
                                if((home&bit)!=0)continue;
                                var d=drivers[j];
                                if(d==null||d.uid!=ids[j]||!traffic.Contains(d)||d.crash8!=0){
                                    Debug.Log($"PROBE INFO stuck86 lost index={j} expected={ids[j]} current={d?.uid} present={traffic.Contains(d)} crash={d?.crash8} at={d?.lane} stuck={d?.stuck}");
                                    gap=-1;break;
                                }
                                gap=Mathf.Min(gap,BoxGap(d.lane,d.Facing,BodyLength(d),BodyWidth(d),
                                    van.lane,van.Facing,BodyLength(van),BodyWidth(van),out _));
                                float lateral=Vector2.Dot(d.lane-van.lane,Life21Right(way));
                                if(d.manners22.blink==1&&d.crash8Past==vanId)left|=bit;
                                if((left&bit)!=0&&lateral< -1&&d.manners22.blink==2)right|=bit;
                                if((right&bit)!=0&&Vector2.Dot(d.lane-van.lane,way)>12&&Mathf.Abs(lateral)<.4f)home|=bit;
                            }
                            if(gap<0)break;
                        }
                        p=car.lane;f=car.Facing;
                        if(ramp&&!Side15ProbeCarSee(goal,way,ref gap,ref past))break;
                    }
                    if(facing!=default&&(p-last).sqrMagnitude<1e-10f)
                        turn=Mathf.Max(turn,Mathf.Abs(Mathf.Atan2(facing.x*f.y-facing.y*f.x,Vector2.Dot(facing,f))));
                    last=p;facing=f;
                    float along=Vector2.Dot(p-goal,way);
                    if(dead&&along> -5)returned=true;
                    through=delivery?home==(1<<drivers.Length)-1:dead?returned&&along< -12&&Vector2.Dot(f,way)<-.8f:along>=(jam?20:townSite?0:12);
                    if(!shot&&(along>=(dead?-3:jam?5:townSite?-6:ramp?-25:-9)||elapsed>=30)){
                        if(k==9)HoldCamera(data.World(goal-way*49+Life21Right(way)*8,19),data.World(goal-way*12,1),62);
                        else HoldCamera(data.World(p-way*9+Life21Right(way)*7,7),data.World(p,1),62);
                        yield return Shot("stuck86-"+k);shot=true;
                    }
                    if(through)break;
                    yield return null;elapsed+=Valley.Dt;
                }
                if(k==2&&!through&&(car==null||car.uid!=uid||!traffic.Contains(car))&&retries<3){
                    retries++;ReleaseCamera();k--;continue;
                }
                bool ok=through&&shot&&(k!=0||longestStop98<=45)&&turn<=(dead?1e-4f:0)&&(delivery?gap>=.7f:gap>.1f)&&(!jam||skips==side.Skips86);
                if(ok)passed86++;
                Debug.Log($"PROBE {(ok?"PASS":"FAIL")} stuck86 {names[k]} through={through} seconds={elapsed+stopped:F2} longestStop={longestStop98:F2} standingRad={turn:G6} gap={gap:F2} left={left} right={right} home={home} wait={car?.waitReason62} at={last}");
                if(jam){side.Collide16ProbeEnd();Side15ProbeKerb(0);}
                if(delivery){
                    if(!ok)foreach(var d in drivers)if(d!=null&&traffic.Contains(d))Trace86(d);
                    spawnClock=spawn;streamClock=stream;
                    Side15ProbeEmpty();
                }
                Side15ProbeDropStand();ReleaseCamera();
            }
        }
    }
}
#endif
