#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst{
    // -coop16Probe -mailPairProbe with -coop16Host or -coop16Join: the morning mail round beside a guest while the host is
    // more than 150 m away. The van must come by the ordinary dispatch, serve two boxes of the guest's street, take its
    // courier back aboard and drive on; both sides count couriers, vans and people who appear in front of the guest.
    public sealed partial class Homecoming{
        static readonly Vector2[] MailPairStreets={new(-1087,1992),new(-1148,1301),new(-1285,3998),new(-1684,5888)};
        const float MailPairStay=170;
        IEnumerator MailPair22(bool host){
            mute=true;page=0;
            if(host)Coop16OnRoad(coop16Town,0);else yield return Coop29Connect();
            yield return Coop16Until(()=>coop16On&&(host?coop16.Count==2&&coop16Guests[1].heard:coop16Guests[0].heard),240);
            Coop16Check(coop16Waited,"mail connect");
            if(!coop16Waited){Coop16Done();yield break;}
            if(host)yield return MailPairHost();else yield return MailPairGuest();
            ReleaseCamera();
            Coop16Done();
        }
        // Where the round stands: which way the courier is walking and what he has reached.
        string MailWhere22(Round22 r){
            var w=r.HasWorker?r.worker:null;
            if(w==null)return $"[leg {r.leg}, dwell {r.dwell:F0} s, nobody out]";
            var d=w.map-r.car.lane;var right=RoutineRight22(r.car.forward);
            return $"[leg {r.leg}, dwell {r.dwell:F0} s, courier {Vector2.Dot(d,r.car.forward):F1} ahead {Vector2.Dot(d,right):F1} right of the van at {w.map:F1}, clear {Clear22(w.map,.22f)}, speed {w.vel.magnitude:F1}]";
        }
        static bool MailPairCourier(Folk f)=>f!=null&&f.alive&&(f.wear&Worker22)!=0&&(f.wear&Bag22)!=0;
        IEnumerator MailPairHost(){
            // A weekday morning. The guest gets the clock from here.
            missions13Day=routineFallbackDay22=1;routineLastHour22=missions13Hour=9.6f;missions13ClockWait=0;
            Valley.RequestHour(9.6f,true);Valley.RequestWeather(0,true);
            yield return null;
            bool far=Valley.Has("-mailFar124Probe");
            var r=rounds22[2];
            float end=Time.realtimeSinceStartup+MailPairStay*MailPairStreets.Length+60;
            int vans=0,most=0,couriers=0,extra=0;bool success=false;string best="no van came";
            while(!success&&Time.realtimeSinceStartup<end){
                // The whole test happens in the mail's hours.
                if(Valley.Hour>10.6f){routineLastHour22=missions13Hour=9.6f;Valley.RequestHour(9.6f,true);}
                // The far run needs a real keeper and unloaded host yards.
                var ward=coop16Guests[1].map;float apart=(ward-player).magnitude;
                if(!r.HasCar&&(far?apart<900||apart>1500:apart<190||apart>300)){
                    Place(ward+new Vector2(0,(ward.y>3000?-1:1)*(far?1200:230)),0);walking=true;speed=0;ParkAside(player+Vector2.right*35,Vector2.up);
                    yield return Coop16Until(()=>town.Queued==0,30);
                    if(ProbePavement22(player,out var spot,out _)&&(spot-ward).magnitude>190)Place(spot,0);
                    walking=true;Debug.Log($"PROBE INFO mail host {(player-ward).magnitude:F0} m from the guest, guest's yards loaded={town.Resident(Cell(ward))}");
                }
                if(!r.HasCar){yield return null;continue;}
                bool remote=net124Keeper==1&&!town.Resident(Cell(r.stop.target));
                var van=r.car;int uid=van.uid,visits=mailboxVisits22,outs=0,windows=0;vans++;
                var guest=coop16Guests[1].map;
                float toGuest=(r.stop.centre-guest).magnitude,toHost=(r.stop.centre-player).magnitude,beside=99,near=99;
                string left="";bool was=false,stopped=false,back=true,on=false;int counted=0;Vector2 served=default;var last=r.stop.target;
                float give=Time.realtimeSinceStartup+150;
                Debug.Log($"PROBE INFO mail van {vans} uid={uid} stop={r.stop.centre:F0} guest={toGuest:F0} m, host={toHost:F0} m, window={r.stop.window}");
                while(Time.realtimeSinceStartup<give&&van.uid==uid&&traffic.Contains(van)&&van.crash8==0){
                    if(r.HasCar&&r.parked&&van.speed<.1f)stopped=true;
                    bool has=far?DriverOut23(van):r.HasWorker;
                    if(has&&!was)outs++;
                    if(has&&!was&&r.HasWorker){
                        beside=Mathf.Min(beside,(r.worker.map-van.position).magnitude);
                        near=Mathf.Min(near,(r.worker.map-coop16Guests[1].map).magnitude);
                    }
                    was=has;if(r.HasCar)left=MailWhere22(r);
                    int now=0,alike=0;
                    foreach(var f in folks)if(MailPairCourier(f)&&(f.map-van.position).sqrMagnitude<60*60)now++;
                    foreach(var c in traffic)if(c.duty22==Duty22.Mail&&Coop16Nearest2(c.position)<90*90)alike++;
                    couriers=Mathf.Max(couriers,now);extra=Mathf.Max(extra,alike);
                    if(mailboxVisits22-visits>counted){counted=mailboxVisits22-visits;served=van.position;if(r.HasCar&&r.stop.window)windows++;}
                    back=!DriverOut23(van)&&r.worker==null;
                    if(counted>=2&&back&&van.speed>1&&(van.position-served).sqrMagnitude>1){on=true;break;}
                    yield return null;
                }
                string line=$"boxes={counted} on foot={outs} by window={windows} guest={toGuest:F0} m host={toHost:F0} m courier {beside:F1} m from the van, {near:F0} m from the guest aboard={back} droveOn={on} {left}";
                Debug.Log($"PROBE INFO mail van {vans} done: {line}");
                if(counted>most||vans==1){most=counted;best=line;}
                success=stopped&&on&&outs>0&&toGuest<160&&(!far||remote)&&
                    (player-coop16Guests[1].map).magnitude>(far?900:150);
                if(success)best=line;
                while(!success&&r.HasCar&&van.uid==uid&&traffic.Contains(van)&&Time.realtimeSinceStartup<end)yield return null;
            }
            Coop16Check(success,"mail round beside the guest, host far away",$"vans={vans} {best}");
            Coop16Check(vans>0&&couriers<=1,"mail: never two couriers",$"most at once={couriers}");
            Coop16Check(vans>0&&extra<=1,"mail: never two vans",$"most at once={extra}");
            yield return Coop16Wait(12);
        }
        IEnumerator MailPairGuest(){
            bool done=false;int vans=0,couriers=0,popped=0,seenCouriers=0,alike=0;float first=99,popNear=99;string best="no van seen";
            foreach(var street in MailPairStreets){
                if(done)break;
                Place(street,0);walking=true;speed=0;ParkAside(player+Vector2.right*35,Vector2.up);
                yield return Coop16Until(()=>town.Queued==0,30);
                if(ProbePavement22(player,out var spot,out _))Place(spot,0);
                walking=true;
                var stand=player;Neighbor van=null;int uid=0;bool stopped=false,wasOut=false,shot=false;int stops=0;float still=0;
                yield return Coop16Wait(8);
                var known=new HashSet<int>();var watched=new HashSet<int>();
                foreach(var f in folks)if(f.alive)known.Add(f.id);
                float end=Time.realtimeSinceStartup+MailPairStay-10;
                while(!done&&coop16On&&Time.realtimeSinceStartup<end){
                    if(van==null||van.uid!=uid||!traffic.Contains(van)){
                        van=null;
                        foreach(var c in traffic)if(c.duty22==Duty22.Mail&&(c.position-stand).sqrMagnitude<140*140){van=c;uid=c.uid;vans++;stopped=wasOut=false;stops=0;still=0;break;}
                    }
                    var look=van!=null?van.position:street;
                    if((look-stand).sqrMagnitude<4)look=stand+Vector2.up*8;
                    HoldCamera(data.World(stand,2.2f),data.World(look,1),62);
                    yield return null;
                    int now=0,cars=0;Folk courier=null;
                    foreach(var c in traffic)if(c.duty22==Duty22.Mail&&(c.position-stand).sqrMagnitude<90*90)cars++;
                    alike=Mathf.Max(alike,cars);
                    foreach(var f in folks){
                        if(!f.alive)continue;
                        if(MailPairCourier(f)){
                            now++;courier=f;
                            if(watched.Add(f.id)){seenCouriers++;if(van!=null)first=Mathf.Min(first,(f.map-van.position).magnitude);}
                            known.Add(f.id);continue;
                        }
                        if(!known.Add(f.id))continue;
                        float d=(f.map-stand).magnitude;
                        if(d<60&&CrowdSeen99(f.map)){popped++;popNear=Mathf.Min(popNear,d);Debug.Log($"PROBE INFO mail: person {f.id} wear={f.wear} appeared in view {d:F0} m from the guest");}
                    }
                    couriers=Mathf.Max(couriers,now);
                    if(van==null)continue;
                    bool driverOut=DriverOut23(van);
                    if(driverOut)wasOut=true;
                    if(van.speed<.15f){still+=Time.deltaTime;if(still>1&&!stopped){stopped=true;stops++;}}
                    else if(van.speed>1){still=0;stopped=false;}
                    if(!shot&&(courier!=null||stops>0&&still>1.2f)){shot=true;yield return MailPairShot("guest-"+(courier!=null?"courier":"van"));}
                    if(driverOut&&courier==null&&still>4&&!string.IsNullOrEmpty(best))best="van stands with an empty seat and no courier";
                    if(stops>=2&&van.speed>1&&!driverOut&&now==0){done=true;best=$"stops={stops} driver was out={wasOut} couriers seen={seenCouriers}";}
                }
            }
            // The host still has to see the van drive on beside this guest.
            yield return Coop16Wait(10);
            Coop16Check(done,"mail: the guest sees the van serve and drive on",$"vans={vans} {best}");
            Coop16Check(couriers<=1&&alike<=1,"mail: the guest never sees two",$"couriers={couriers} vans={alike}");
            Coop16Check(seenCouriers>0,"mail: the guest sees the courier on foot",$"couriers={seenCouriers} first {first:F1} m from the van");
            Coop16Check(popped==0,"mail: nobody else appears in front of the guest",$"people={popped} nearest={popNear:F0} m");
        }
        IEnumerator MailPairShot(string name){
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(TestFolder,name+".png"));
            yield return null;
        }
    }
}
#endif
