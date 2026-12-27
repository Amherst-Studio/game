#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using static Amherst.WorldData;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Rage27Samples=4000,Rage27QuarrelSalt=219,Rage27FightSalt=351;
        const float Rage27TestRoad=130,Rage27TestMax=600,Rage27TestStart=24,Rage27TestPass=3,
            Rage27TestStop=75,Rage27TestPace=9,Rage27TestDistance=20,Rage27TestBudget=.1f,
            Rage27TestHit=3.5f,Rage27TestOff=5,Rage27TestRecovery=30,Rage27TestDelay=4;
        int rage27Failures,rage27Frames;
        long rage27From,rage27Ticks,rage27Worst;
        partial void Rage27Measure(bool begin){
            if(!rage27Testing)return;
            long now=Stopwatch.GetTimestamp();
            if(begin){rage27From=now;return;}
            long ticks=now-rage27From;
            rage27Frames++;rage27Ticks+=ticks;rage27Worst=System.Math.Max(ticks,rage27Worst);
        }
        bool rage27Testing;
        partial void Rage27Force(ref bool chase){
            if(Valley.Probe("-rage27Force"))chase=true;
        }
        partial void Rage27ProbeBegin(){
            if(Valley.Probe("-rage27Probe"))StartCoroutine(ShotGuard(Rage27Probe()));
        }
        void Rage27Check(bool ok,string what){
            if(!ok)rage27Failures++;
            Debug.Log((ok?"PROBE PASS ":"PROBE FAIL ")+"Rage27 "+what);
        }
        static void Rage27Statistics(out int chase,out int fight){
            chase=fight=0;
            for(int i=1;i<=Rage27Samples;i++){
                if(Rage27Draw(i,i))chase++;
                if(Valley.Hash01(i,Rage27QuarrelSalt)<Life21CrashQuarrel&&Valley.Hash01(i,Rage27FightSalt)>=Life21CrashFight)fight++;
            }
        }
        IEnumerator Rage27Probe(){
            while(!ready)yield return null;
            yield return null;
            page=0;mute=true;testThrottle=false;castHeld.Clear();castTaps.Clear();
            StreetSetStars(0);street13Health=Street13MaxHealth;Knife20Sheath();street13Bat=false;
            Rage27Statistics(out int chase,out int fight);
            float pc=100f*chase/Rage27Samples,pf=100f*fight/Rage27Samples;
            Rage27Check(Mathf.Abs(pc-15)<=2&&Mathf.Abs(pf-25)<=3,
                $"draws={Rage27Samples} chases={chase} ({pc:F2}%) fights={fight} ({pf:F2}%)");
            Road road=null;int to=0;float longest=Rage27TestRoad;
            foreach(var r in data.roads){
                if(r.type<2||data.controls.direction[r.id]!=0)continue;
                for(int k=1;k<r.points.Length;k++){
                    var a=r.points[k-1];var b=r.points[k];
                    float length=(b-a).magnitude;
                    if(length<longest||length>Rage27TestMax||data.spans.At((a+b)*.5f)!=null||
                        (a-new Vector2(0,500)).sqrMagnitude>2500*2500)continue;
                    road=r;longest=length;to=k;
                }
            }
            if(road==null){Rage27Check(false,"no through road");Application.Quit(3);yield break;}
            var dir=(road.points[to]-road.points[to-1]).normalized;
            var right=Life21Right(dir);
            var start=road.points[to-1]+dir*Rage27TestStart;
            Teleport(start,Heading(dir));
            yield return Street13Wait(Rage27TestDelay);
            bool loaded=town.Resident(Cell(start))&&town.Resident(Cell(start+dir*Rage27TestStop));
            Rage27Check(loaded,$"loaded {road.name} id={road.id} segment={to} length={longest:F1}");
            if(!loaded){Application.Quit(3);yield break;}
            rage27Testing=true;crash8Scripted=true;
            for(int run=0;run<4;run++){
                // Separate accidents. Only the cooldown between fixtures is cleared.
                Rage27Reset();rage27Ready=0;ProbeQuiet();walking=false;ParkPhysics();
                var c=Life21TestCar(road,to,1,start,0,1);
                if(c==null){Rage27Check(false,"traffic pool exhausted");break;}
                int uid=c.uid;
                // Without -rage27Force, choose a known winning draw for this fixture.
                if(!Valley.Probe("-rage27Force"))while(!Rage27Draw(uid,rage27Serial+1))rage27Serial++;
                var at=c.lane;
                ProbeMove(at-dir*Rage27Gap,Heading(dir));Pose(1);SolidShell();
                player=lastPose=at-dir*((shellLength+BodyLength(c))*.5f+shellShift+Rage27Contact*.5f);
                speed=Rage27TestHit;Engage();
                // Feed the real chassis velocity and the two body extents through the contact pass.
                Collide16Part(0);
                ParkPhysics();speed=0;
                Rage27Check(rage27Count==1&&rage27Hits[0].car==c,$"contact {run} uid={uid} closing={Rage27TestHit:F1} remembered={rage27Count}");
                c.holdFor=Rage27Window;
                if(run==0){
                    yield return Street13Wait(Rage27Stay-Rage27Wait);
                    bool watching=rage27Count==1;
                    yield return Street13Wait(2*Rage27Wait);
                    player=at+dir*(Rage27Away+Rage27Gap);
                    yield return null;
                    Rage27Check(watching&&rage27Count==0&&rage27Car==null&&rage27Ready==0,
                        $"stayed {Rage27Stay+Rage27Wait:F1}s then left, pending={rage27Count} stage={rage27Stage}");
                    continue;
                }
                // Pass on the left, regain the travel lane, then brake. Only the player is scripted.
                float along=Vector2.Dot(player-at,dir),off=0,peak=0,side=0,t=0,next=0;
                bool pursued=false,planned=false;
                var prior=c.lane;
                while(t<Rage27TestRecovery&&rage27Slot<0){
                    float dt=Valley.Dt;
                    speed=along<Rage27TestStop?Rage27TestPace:0;
                    off=Mathf.MoveTowards(off,along<Rage27Gap?Rage27TestPass:0,dt*Rage27TestPace);
                    if(off>=Rage27TestPass||along>=Rage27Gap)along+=speed*dt;
                    player=at+dir*along-right*off;
                    yield return null;
                    t+=Valley.Dt;
                    peak=Mathf.Max(peak,(c.lane-prior).magnitude);prior=c.lane;
                    side=Mathf.Max(side,Mathf.Abs(Vector2.Dot(c.lane-at,right)));
                    pursued|=rage27Car==c&&rage27Uid==uid;
                    planned|=rage27Car==c&&rage27Pilot.route!=null&&rage27Pilot.route.Count>0;
                    if(t>=next){
                        Debug.Log($"PROBE INFO Rage27 uid={uid} t={t:F2} distance={(player-c.lane).magnitude:F2} speed={c.speed:F2} stage={rage27Stage}");
                        next++;
                    }
                    if(run==2&&pursued&&planned)break;
                    if(rage27Car==null&&rage27Count==0)break;
                }
                speed=0;
                if(run==2){
                    player=c.lane+dir*(Rage27Range+Rage27Gap);
                    yield return null;
                    Rage27Check(pursued&&planned&&rage27Car==null&&c.life21==0&&c.uid==uid,
                        $"escape distance={(player-c.lane).magnitude:F1} stage={rage27Stage} uid={uid}");
                    continue;
                }
                float moved=Vector2.Dot(c.lane-at,dir);
                Rage27Check(pursued&&planned&&moved>Rage27TestDistance&&side<Rage27TestOff&&peak<=Rage27Step,
                    $"road uid={uid} travel={moved:F2} offset={side:F2} peak step={peak:F3} planned={planned}");
                if(rage27Slot<0){Rage27Check(false,$"no exit after {t:F1}s");continue;}
                if(run==3){
                    // The driver is gone for good: the car may not drive off without one while somebody looks.
                    int count=traffic.Count;
                    // Behind the car, which the camera then has in view.
                    player=c.lane-dir*Rage27Near;
                    for(int k=0;k<20&&rage27Slot>=0;k++)yield return null;
                    if(rage27Slot<0||Life21Hidden(c.lane)){Rage27Check(false,$"the car is not in view, slot={rage27Slot}");continue;}
                    FolkRemove(rage27Slot);
                    var stood=c.lane;float shift=0;bool empty=true;
                    for(t=0;t<Rage27Stay;t+=Valley.Dt){
                        yield return null;
                        if(Life21Hidden(c.lane))break;
                        shift=Mathf.Max(shift,(c.lane-stood).magnitude);empty&=DriverOut23(c);
                    }
                    bool left=rage27Stage==Rage27Stage.Left&&rage27Slot<0;
                    Rage27Check(left&&empty&&shift<Rage27Park&&t>Rage27Wait,
                        $"driver gone: stage={rage27Stage} empty={empty} moved={shift:F2} watched={t:F1}s");
                    player=c.lane+dir*Rage27Away;          // ahead of it, with the back to it
                    for(t=0;t<Rage27TestRecovery&&rage27Car!=null;t+=Valley.Dt)yield return null;
                    Rage27Check(rage27Car==null&&c.life21==0,$"out of sight it is traffic again after {t:F1}s, cars {count}->{traffic.Count}");
                    continue;
                }
                var f=folks[rage27Slot];int id=f.id;
                bool matched=DriverOut23(c)&&f.rig==Drivers23Rig(uid,Seat23.Driver)&&
                    f.look==Mathf.Min(Drivers23Look(uid,Seat23.Driver,false),FolkLooks.PerRig-1);
                float hp=street13Health;
                ToggleCar();
                float distance=(player-f.map).magnitude;
                for(t=0;t<Rage27Window&&street13Health>=hp;t+=Valley.Dt)yield return null;
                Rage27Check(matched&&Feet13&&Rage27Pursuer(id)&&street13Health<hp&&(player-f.map).magnitude<distance,
                    $"driver={id} matched={matched} approach={distance:F2}->{(player-f.map).magnitude:F2} damage={hp-street13Health:F2}");
                int witness=FolkSlot();
                if(witness>=0)FolkMake(witness,player+dir*Rage27Gap,Heading(-dir)).pinned=true;
                int recovered=rag10Recovered;
                bodyAngle=Heading(f.map-player);street13Combo=3;Street13Land();
                bool down=f.rag!=null;
                prior=c.lane;
                for(t=0;t<Rage27TestRecovery&&(rage27Car!=null||c.speed<Rage27Stop);t+=Valley.Dt){
                    yield return null;
                    peak=Mathf.Max(peak,(c.lane-prior).magnitude);prior=c.lane;
                }
                Rage27Check(down&&witness>=0&&StreetStars==0&&rag10Recovered>recovered&&rage27Car==null&&
                    Life21Valid(c,uid)&&!DriverOut23(c)&&c.speed>=Rage27Stop&&peak<=Rage27Step,
                    $"down={down} stars={StreetStars} rose={rag10Recovered-recovered} driverOut={DriverOut23(c)} rejoined={c.speed:F1}m/s peak step={peak:F3} t={t:F1}");
                if(witness>=0)FolkRemove(witness);
            }
            rage27Testing=false;
            double ms=rage27Ticks*1000.0/Stopwatch.Frequency/Mathf.Max(1,rage27Frames);
            Rage27Check(rage27Frames>0&&ms<=Rage27TestBudget,$"active frames={rage27Frames} mean={ms:F4}ms worst={rage27Worst*1000.0/Stopwatch.Frequency:F4}ms");
            Debug.Log($"AMHERST Rage27 probe finished, {rage27Failures} failed");
            Application.Quit(rage27Failures==0?0:3);
        }
    }
}
#endif
