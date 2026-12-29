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
        int passed86;
        Neighbor Lead86(Neighbor car){
            // Follow the recorded blockers. A cycle has no unique leader.
            var first=car;
            for(int n=0;n<traffic.Count;n++){
                int id=car.waitUid62!=0?car.waitUid62:car.meeting.yieldTo;
                var next=id>0?ById22(id):null;
                if(next==null||next==first||next.speed>.2f)break;
                car=next;
            }
            return car;
        }
        IEnumerator StuckProbe86(){
            mute=true;page=0;
            if(auditTarget==null){auditTarget=TestPicture(1920,1080);lens.targetTexture=auditTarget;}
            Valley.RequestWeather(0,true);Valley.RequestHour(17.5f,true);
            yield return Settle(10);
            Time.captureDeltaTime=.05f;
            var sites=TownRoads71();
            string[] names={"King Street","Massachusetts Avenue","ramp 2","ramp 6","ramp 7","jam","delivery","dead end"};
            for(int k=0;k<8;k++){
                var side=Side15Host.Market15Live;
                bool townSite=k<2,ramp=k>=2&&k<=4,jam=k==5,dead=k==7;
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
                            if(delta.sqrMagnitude<65*65||WorldData.HalfRoad(r,j,.5f)>4.2f)continue;
                            if(dead){
                                if(j==end&&DeadEnd(r,j-1,1))step=1;
                                else if(j==1&&DeadEnd(r,j,-1))step=-1;
                                else continue;
                            }
                            to=step==1?j:j-1;way=delta.normalized*step;
                            goal=r.points[to]-way*(dead?0:22);road=r;break;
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
                    Teleport(goal+way*(ramp?70:-55),Heading(ramp?-way:way));
                    HoldCamera(data.World(goal-way*17,10),data.World(goal,1),62);
                }
                for(int w=0;w<20||Side15Loading&&w<600;w++)yield return null;
                Neighbor car=null,van=null;
                int skips=side?.Skips86??0;
                float stopped=0;
                if(townSite){
                    // Match the town survey, including queues that form late.
                    float longest=-1;int leadId=0,tailId=0,blocker=0;
                    string reason=null;
                    for(float t=0;t<60;t+=Valley.Dt){
                        yield return null;
                        foreach(var c in traffic){
                            if(c.duty22!=Duty22.None||c.life21!=0||c.stuck<=longest||
                                (c.lane-goal).sqrMagnitude>260*260)continue;
                            var head=Lead86(c);
                            longest=c.stuck;tailId=c.uid;leadId=head.uid;
                            reason=head.waitReason62;blocker=head.waitUid62;
                        }
                    }
                    Debug.Log($"PROBE INFO stuck86 {names[k]} longest={longest:F1}s tail={tailId} leader={leadId} wait={reason} blocker={blocker}");
                    car=ById22(leadId);
                    if((car==null||!traffic.Contains(car))&&longest<35){
                        car=null;
                        foreach(var c in traffic)if(c.road.name==names[k]&&c.crash8==0&&
                           (car==null||(c.lane-goal).sqrMagnitude<(car.lane-goal).sqrMagnitude))car=c;
                    }
                    if(car!=null){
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
                    Side15ProbeEmpty();
                    if(ramp){
                        if(Side15ProbeCar(goal-way*62,way))car=side15ProbeCar;
                    }else{
                        car=SpawnAt(road,step,to,goal-way*30,true,true);
                        if(car!=null&&!dead&&Side15ProbeStand(car.lane+way*30,way)){
                            van=side15ProbeStands[0];van.type=Cars18.BoxTruck;van.holdFor=0;
                            van.manners22.job=Job22.Delivery;van.manners22.move=Move22.Dwell;
                            van.manners22.dwell=0;
                        }
                    }
                }
                int uid=car?.uid??0;
                float elapsed=0,turn=0,gap=99,past=-99;
                bool shot=false,through=false,returned=false;
                int vanId=van?.uid??0;
                var last=default(Vector2);var facing=last;
                while(elapsed<60){
                    Vector2 p,f;
                    if(jam){
                        if(side15ProbeStands.Count!=6||!side.Collide16ProbeRival(0,out p,out f,out _))break;
                        Side15ProbeKeepJam();
                    }else{
                        if(car==null||car.uid!=uid||!traffic.Contains(car)||k==6&&van==null)break;
                        if(van!=null){
                            if(van.uid!=vanId||!traffic.Contains(van)||van.crash8!=0)break;
                            van.manners22.move=Move22.Dwell;van.manners22.dwell=0;
                            gap=Mathf.Min(gap,BoxGap(car.lane,car.Facing,BodyLength(car),BodyWidth(car),
                                van.lane,van.Facing,BodyLength(van),BodyWidth(van),out _));
                        }
                        p=car.lane;f=car.Facing;
                        if(ramp&&!Side15ProbeCarSee(goal,way,ref gap,ref past))break;
                    }
                    if(facing!=default&&(p-last).sqrMagnitude<1e-10f)
                        turn=Mathf.Max(turn,Mathf.Abs(Mathf.Atan2(facing.x*f.y-facing.y*f.x,Vector2.Dot(facing,f))));
                    last=p;facing=f;
                    float along=Vector2.Dot(p-goal,way);
                    if(dead&&along> -5)returned=true;
                    through=dead?returned&&along< -12&&Vector2.Dot(f,way)<-.8f:along>=(jam?20:townSite?0:12);
                    if(!shot&&(along>=(dead?-3:jam?5:townSite?-6:ramp?-25:-9)||elapsed>=30)){
                        HoldCamera(data.World(p-way*9+Life21Right(way)*7,7),data.World(p,1),62);
                        yield return Shot("stuck86-"+k);shot=true;
                    }
                    if(through)break;
                    yield return null;elapsed+=Valley.Dt;
                }
                bool ok=through&&shot&&turn==0&&gap>.1f&&(!jam||skips==side.Skips86);
                if(ok)passed86++;
                Debug.Log($"PROBE {(ok?"PASS":"FAIL")} stuck86 {names[k]} through={through} seconds={elapsed+stopped:F2} standingRad={turn:G6} gap={gap:F2} wait={car?.waitReason62} at={last}");
                if(jam){side.Collide16ProbeEnd();Side15ProbeKerb(0);}
                Side15ProbeDropStand();ReleaseCamera();
            }
        }
    }
}
#endif
