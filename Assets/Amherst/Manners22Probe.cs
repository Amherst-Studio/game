#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // -amherstTest -detail -manners22Probe. No screenshot work on a null device.
    internal sealed class Manners22Probe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(!Valley.Has("-manners22Probe"))return;
            var go=new GameObject("Traffic manners probe");
            DontDestroyOnLoad(go);go.AddComponent<Manners22Probe>();
        }
        IEnumerator Start(){
            float began=Time.realtimeSinceStartup;
            while((Homecoming.Game==null || !Homecoming.Game.Side15Alive) && Time.realtimeSinceStartup-began<150)yield return null;
            var game=Homecoming.Game;
            if(game==null || !game.Side15Alive || !Valley.Testing){
                Debug.LogError("PROBE FAIL manners22 needs a ready -amherstTest -detail player");Application.Quit(3);yield break;
            }
            // Drive nested enumerators here so an exception cannot stall an unattended run.
            var stack=new Stack<IEnumerator>();
            stack.Push(game.ProbeManners22());
            while(stack.Count>0){
                object next=null;
                try{
                    var step=stack.Peek();
                    if(!step.MoveNext()){stack.Pop();continue;}
                    next=step.Current;
                    if(next is IEnumerator inner){stack.Push(inner);continue;}
                }catch(System.Exception e){
                    while(stack.Count>0)(stack.Pop() as System.IDisposable)?.Dispose();
                    Debug.LogError("PROBE FAIL manners22 "+e);Application.Quit(3);yield break;
                }
                yield return next;
            }
        }
    }

    public sealed partial class Homecoming
    {
        int failures22;
        string shots22;
        void Check22(bool pass,string what){
            if(!pass)failures22++;
            Debug.Log((pass?"PROBE PASS manners22 ":"PROBE FAIL manners22 ")+what);
        }
        IEnumerator Picture22(string name,Vector2 target,Vector2 offset,float height){
            if(string.IsNullOrWhiteSpace(shots22) || Valley.Headless)yield break;
            HoldCamera(data.World(target+offset,height),data.World(target,1.12f),48);
            for(int i=0;i<4;i++)yield return null;
            if(Application.isBatchMode)lens.Render();else yield return new WaitForEndOfFrame();
            var image=CaptureView();
            if(image==null){Check22(false,"capture "+name);ReleaseCamera();yield break;}
            try{
                float lo=1,hi=0;
                for(int y=6;y<image.height;y+=24)for(int x=6;x<image.width;x+=24){
                    float v=image.GetPixel(x,y).grayscale;lo=Mathf.Min(lo,v);hi=Mathf.Max(hi,v);
                }
                Directory.CreateDirectory(shots22);
                File.WriteAllBytes(Path.Combine(shots22,"manners22-"+name+".png"),image.EncodeToPNG());
                Check22(hi-lo>.025f,"nonempty picture "+name);
            }finally{Destroy(image);ReleaseCamera();}
        }
        // Set only the starting jobs and locations. All steps, stops, body
        // placements, blinkers and passing decisions run through TrafficTick.
        Neighbor Fixture22(Road road,int to,float s,Job22 job,float velocity){
            if(road==null || to<1 || to>=road.points.Length)return null;
            var a=road.points[to-1];var dir=(road.points[to]-a).normalized;
            if(s<0 || s>Vector2.Distance(a,road.points[to]))return null;
            var c=SpawnAt(road,1,to,a+dir*s,true,true,scheduled:true);
            if(c==null)return null;
            c.manners22=new Intent22{job=job,cap=float.PositiveInfinity,contour=float.PositiveInfinity};
            c.type=job==Job22.Delivery?Cars18.Van:job==Job22.Bus || job==Job22.Fire?Cars18.BoxTruck:
                job==Job22.Tractor?Cars18.Pickup:job==Job22.Police?Cars18.Police:job==Job22.Ambulance?Cars18.Ambulance:Cars18.Sedan;
            c.factor=1;c.speed=c.startSpeed=velocity;
            return c;
        }
        void EmptyRoad22(){
            ProbeQuiet();retireClock=1000;MannersEmpty22();Valley.CarCount=0;
        }
        internal IEnumerator ProbeManners22(){
            failures22=0;
            float saved=Time.captureDeltaTime;
            var original=auditTarget;
            shots22=System.Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            try{
                Time.captureDeltaTime=1/30f;page=0;mute=true;crash8Scripted=true;
                if(!string.IsNullOrWhiteSpace(shots22) && !Valley.Headless)ProbeOffscreen();
                Check22(Living,"living traffic active");
                if(Living){
                    Valley.RequestHour(17.5f,true);Valley.RequestWeather(0,true);
                    yield return Settle(8);
                    Place(new Vector2(-398,1500),0);
                    yield return Settle(45);
                    yield return Downtown22();
                    yield return StraightProbe22();
                    yield return ShuttleProbe22();
                    Check22(Valley.Headless||signals22?.Exhausted==false,"all traffic signals fit in the pool");
                }
            }finally{
                measuring22=false;probeWalks=false;crash8Scripted=false;ReleaseCamera();
                Time.captureDeltaTime=saved;
                if(original==null && auditTarget!=null){
                    lens.targetTexture=null;auditTarget.Release();Destroy(auditTarget);auditTarget=null;
                }
            }
            Debug.Log((failures22==0?"PROBE PASS ":"PROBE FAIL ")+"manners22 complete failures="+failures22);
            Application.Quit(failures22==0?0:3);
        }

        IEnumerator Downtown22(){
            var pending=new Dictionary<int,int>();
            var turning=new HashSet<int>();
            int entries=0,missed=0,cancels=0,lamps=0,brakes=0,count=0;
            ticks22=bytes22=0;measuring22=true;
            const int frames=720;
            for(int f=0;f<frames;f++){
                yield return null;
                count+=traffic.Count;lamps+=drawnSignals22;
                foreach(var c in traffic){
                    if(c.ride14 || c.crash8!=0)continue;
                    if(c.braking && c.speed<c.startSpeed)brakes++;
                    if(c.planned && !c.curving && c.exit!=null && c.turnKind!=0 && c.manners22.blink==c.turnKind)
                        pending[c.uid]=c.turnKind;
                    if(c.curving && c.turnKind!=0 && turning.Add(c.uid)){
                        if(f<90)continue; // already turning on arrival
                        entries++;
                        if(!c.manners22.forget71 && (!pending.TryGetValue(c.uid,out int kind) || kind!=c.turnKind || c.manners22.blink!=kind)){missed++;Debug.Log(System.FormattableString.Invariant($"PROBE INFO manners22 no signal: car {c.uid} at {c.lane} on {c.road?.name} turn {c.turnKind} seen {kind} blink {c.manners22.blink} move {c.manners22.move} job {c.manners22.job} duty {c.duty22} past {c.crash8Past} swerve {c.crash8Swerve:F1} speed {c.speed:F1} life {c.life21} for {c.waitReason62}"));}
                    }
                    if(!c.curving && c.manners22.blink==0 && turning.Remove(c.uid)){pending.Remove(c.uid);cancels++;}
                }
            }
            measuring22=false;
            double mean=ticks22*1000.0/System.Diagnostics.Stopwatch.Frequency/frames;
            Check22(Living && count>frames && ticks22>0 && mean<.2,$"main thread {mean:F4} ms/frame incl. submissions, {count/(float)frames:F1} cars, {frames} frames");
            Check22(bytes22==0,"thread allocation in measured hooks "+bytes22+" B");
            // Ten seconds more at a time until somebody has turned and straightened out again.
            for(int f=0;f<3600 && (cancels==0 || lamps==0);f++){
                yield return null;
                lamps+=drawnSignals22;
                foreach(var c in traffic){
                    if(c.ride14 || c.crash8!=0)continue;
                    if(c.planned && !c.curving && c.exit!=null && c.turnKind!=0 && c.manners22.blink==c.turnKind)pending[c.uid]=c.turnKind;
                    if(c.curving && c.turnKind!=0 && turning.Add(c.uid)){
                        entries++;
                        if(!c.manners22.forget71 && (!pending.TryGetValue(c.uid,out int kind) || kind!=c.turnKind || c.manners22.blink!=kind)){missed++;Debug.Log(System.FormattableString.Invariant($"PROBE INFO manners22 no signal: car {c.uid} at {c.lane} on {c.road?.name} turn {c.turnKind} seen {kind} blink {c.manners22.blink} move {c.manners22.move} job {c.manners22.job} duty {c.duty22} past {c.crash8Past} swerve {c.crash8Swerve:F1} speed {c.speed:F1} life {c.life21} for {c.waitReason62}"));}
                    }
                    if(!c.curving && c.manners22.blink==0 && turning.Remove(c.uid)){pending.Remove(c.uid);cancels++;}
                }
            }
            Check22(entries>0 && missed==0 && cancels>0,$"signalled before turn {entries-missed}/{entries}, cancelled {cancels}");
            Check22(brakes>0 && (Valley.Headless || lamps>0),$"braking samples {brakes}, amber lenses {lamps}");
            yield return Picture22("downtown",player,new Vector2(7,17),9);
        }

        IEnumerator StraightProbe22(){
            // University Drive, 183 m straight, no stop lines in its middle.
            var road=data.roads.Length>2036?data.roads[2036]:null;
            bool valid=road!=null && road.points.Length>2 && (road.points[2]-road.points[1]).sqrMagnitude>160*160;
            Check22(valid,"University Drive fixture");
            if(!valid)yield break;
            var a=road.points[1];var f=(road.points[2]-a).normalized;var r=Right22(f);
            Place(a+f*92-r*19,Heading(f));
            yield return Settle(25);
            EmptyRoad22();
            var car=Fixture22(road,2,60,Job22.Car,9);
            if(car==null){Check22(false,"walker fixture");yield break;}
            var stripe=car.lane+f*21;
            probeWalker=new Valley.Walker{map=stripe,pos=data.World(stripe),crossing=true};probeWalks=true;
            bool flash=false;float closest=100;
            for(int i=0;i<155;i++){
                yield return null;
                flash|=car.manners22.flash>0;
                closest=Mathf.Min(closest,Vector2.Distance(stripe,car.lane));
            }
            Check22(flash && closest>3 && car.speed<.1f && car.braking,$"walker flash and stop {closest:F2} m");
            probeWalks=false;
            for(int i=0;i<80;i++)yield return null;
            Check22(car.speed>1 && car.manners22.flash==0,"walk clear and restart");

            EmptyRoad22();
            var van=Fixture22(road,2,78,Job22.Delivery,8);
            car=Fixture22(road,2,36,Job22.Car,8);
            if(van==null || car==null){Check22(false,"delivery fixture");yield break;}
            bool hazards=false,outward=false,back=false,passed=false,returned=false,picture=false;
            int deliveryHorns=solidHorns;
            var home=car.lane;
            float gap=99;
            for(int i=0;i<660;i++){
                yield return null;
                hazards|=van.speed<.1f && van.manners22.blink==3;
                outward|=car.speed<.2f && solidHorns>deliveryHorns && car.manners22.blink==1 && car.crash8Past==van.uid && car.crash8Swerve==0;
                back|=outward && car.manners22.blink==2 && Vector2.Dot(car.lane-home,r)< -1;
                passed|=Vector2.Dot(car.lane-van.lane,f)>6;
                returned|=passed && back && Mathf.Abs(car.crash8Swerve)<.05f && Mathf.Abs(Vector2.Dot(car.lane-home,r))<.5f;
                gap=Mathf.Min(gap,BoxGap(car.lane,car.Facing,BodyLength(car),BodyWidth(car),van.lane,van.Facing,BodyLength(van),BodyWidth(van),out _));
                if(!picture && hazards && Mathf.Abs(Vector2.Dot(car.lane-van.lane,f))<4){
                    picture=true;yield return Picture22("delivery",van.lane,-f*11-r*6,4);
                }
            }
            Check22(hazards && van.speed>1,"delivery hazards and departure");
            Check22(returned && gap>=0,$"indicated pass and return, minimum clearance {gap:F2} m, waited {outward} signalled back {back} passed {passed} speed {car.speed:F1} off {Vector2.Dot(car.lane-home,r):F2} swerve {car.crash8Swerve:F2} past {car.crash8Past==van.uid} horns {solidHorns-deliveryHorns}");

            EmptyRoad22();
            var tractor=Fixture22(road,2,89,Job22.Tractor,3.55f);
            var first=Fixture22(road,2,58,Job22.Car,10);
            var last=Fixture22(road,2,27,Job22.Car,10);
            if(tractor==null || first==null || last==null){Check22(false,"farm queue fixture");yield break;}
            for(int i=0;i<390;i++)yield return null;
            float one=Vector2.Dot(tractor.lane-first.lane,f),two=Vector2.Dot(first.lane-last.lane,f);
            Check22(one>6 && one<17 && two>6 && two<17 && last.speed<5,$"tractor queue gaps {one:F2} / {two:F2} m");
            yield return Picture22("queue",first.lane,f*19+r*9,4);
            EmptyRoad22();
            Valley.RequestWeather(2,true);Valley.RequestHour(21,true);
            car=Fixture22(road,2,78,Job22.Car,6);
            var rescue=Fixture22(road,2,42,Job22.Fire,10);
            if(car==null || rescue==null){Check22(false,"emergency fixture");yield break;}
            float edge=0;
            for(int i=0;i<380;i++){
                yield return null;
                edge=Mathf.Max(edge,car.manners22.shift);
                if(i==110)yield return Picture22("response",car.lane,-f*14-r*5,3.6f);
            }
            Check22(edge>.45f && Vector2.Dot(rescue.lane-car.lane,f)>5,$"yield right {edge:F2} m and fire engine clears");
            Check22(Valley.Headless || townAudio!=null&&townAudio.Live&&townAudio.Director23.bank.Cars75.Get75("wail")?.Pcm.Length>0,"siren source (probe muted)");
            var replica=new Neighbor();
            Mirror22(replica,Flags22(rescue),1/30f);
            Check22(replica.manners22.job==Job22.Fire && replica.manners22.blink==rescue.manners22.blink,"guest mirrors call and signal");

            // Put the actual player's shell in the lane. Do not set any
            // waiting timers, offsets, horn requests or bypass permissions.
            EmptyRoad22();
            car=Fixture22(road,2,54,Job22.Car,8);
            if(car==null){Check22(false,"blocked driver fixture");yield break;}
            car.manners22.driver=Driver22.Hurried;
            home=car.lane;
            int horns=solidHorns;
            ProbeMove(car.lane+f*31,Heading(f));Pose(1);SolidShell();
            bool appealed=false,indicated=false,cleared=false;
            gap=99;
            for(int i=0;i<525;i++){
                yield return null;
                appealed|=car.speed<.2f && car.manners22.arm>0;
                indicated|=appealed && car.manners22.blink==1 && car.manners22.shift==0;
                cleared|=indicated && Vector2.Dot(car.lane-shellMap,f)>7 && Mathf.Abs(car.manners22.shift)<.05f &&
                    Mathf.Abs(Vector2.Dot(car.lane-home,r))<.5f;
                gap=Mathf.Min(gap,BoxGap(car.lane,car.Facing,BodyLength(car),BodyWidth(car),shellMap,shellForward,shellLength,shellWidth,out _));
                if(cleared)break;
            }
            Check22(appealed && solidHorns>horns && indicated,"blocked driver waits, sounds horn and signals");
            Check22(cleared && gap>=0,$"passed player's car and returned, minimum clearance {gap:F2} m");
        }

        IEnumerator ShuttleProbe22(){
            Valley.RequestWeather(0,true);Valley.RequestHour(8,true);
            yield return Settle(6);
            // The Main Street shelter used by StreetLife. Arrive 30 m upstream.
            var old=new Vector2(625.6877f,1590.8817f);var pole=old;
            float near=60*60;                   // where the shelter stands since the street has its real width
            foreach(var s in lifeStops)if((s.pole-old).sqrMagnitude<near){near=(s.pole-old).sqrMagnitude;pole=s.pole;}
            Place(pole+new Vector2(-12,-20),0);
            yield return Settle(40);
            EmptyRoad22();
            var road=data.roads.Length>2851?data.roads[2851]:null;
            if(road==null || road.points.Length<=22){Check22(false,"Main Street fixture");yield break;}
            var f=(road.points[22]-road.points[21]).normalized;
            var bus=Fixture22(road,22,Vector2.Dot(pole-road.points[21],f)-30,Job22.Bus,8);
            if(bus==null){Check22(false,"shuttle fixture");yield break;}
            {
                var d=pole-bus.lane;
                Debug.Log($"PROBE INFO manners22 stop {pole} (was {old}), along {Vector2.Dot(d,bus.forward):F1}, across {Vector2.Dot(d,Right22(bus.forward)):F1}, walk kind {folkWalks.Kind(pole)}, to the junction {(bus.planned?ToNode(bus):-1):F1}");
            }
            int boarded=mannersBoarded22,alighted=mannersAlighted22;
            bool open=false,rolling=false,waiting=false;
            for(int i=0;i<690;i++){
                yield return null;
                // The wheels determine where the door stops. Leave the exit clear first.
                if(!waiting && mannersAlighted22>alighted && bus.manners22.dwell>=4 && bus.manners22.dwell<5.5f)
                    waiting=WaitingPassenger22(bus.uid,pole,f);
                if(bus.manners22.door>.01f && bus.speed>.05f)rolling=true;
                if(!open && bus.manners22.door>.99f){
                    open=true;
                    yield return Picture22("boarding",bus.lane+f,Right22(f)*8+f*4,2.1f);
                }
            }
            Check22(open && !rolling && bus.manners22.door==0 && bus.speed>1,$"shuttle stopped, doors opened, closed before departure, open {open} rolling {rolling} door {bus.manners22.door:F2} speed {bus.speed:F2} {bus.manners22.move}");
            Check22(mannersAlighted22>alighted,"passenger reached sidewalk");
            Check22(mannersBoarded22>boarded,"waiting passenger boarded through doorway");
        }
        bool WaitingPassenger22(int uid,Vector2 pole,Vector2 f){
            foreach(var visit in mannersVisits22){
                if(visit.uid!=uid)continue;
                for(int k=0;k<15;k++){
                    var spot=visit.step+visit.right*(.8f+.55f*(k/5))+f*((k%5-2)*.7f);
                    if((spot-pole).sqrMagnitude>30 || folkWalks.Kind(spot)!=FolkWalks.Walk || FolkOnRoad(spot) ||
                        !StreetRoom(spot) || !MannersAisle22(in visit,spot,-1))continue;
                    int seat=StreetNewAt(spot,Heading(-visit.right));
                    if(seat<0)return false;
                    var person=folks[seat];person.act=Doing.Bus;person.state=FolkState.Standing;
                    person.wear&=~(1<<(int)StreetKit.Item.Umbrella);
                    person.face=spot-visit.right;person.clock=100;
                    return true;
                }
            }
            return false;
        }
    }
}
#endif
