#if AMHERST_TESTS
using System.Collections;
using Amherst.Net16;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // pair.sh <build> rules440 240 -rules440Pair
        // One datagram each way is enough for a hello and its refusal.
        sealed class HelloLink440:INet16Link {
            internal HelloLink440 other;
            internal readonly Net16Address address;
            readonly byte[] packet=new byte[Net16Session.MaxDatagram];
            int length=-1;
            internal HelloLink440(uint ip){address=new Net16Address(ip,Net16Session.DefaultPort);}
            public bool Open(int port,out string error){error=null;return true;}
            public void Close(){length=-1;}
            public void Send(Net16Address to,byte[] data,int count){
                if(!to.Equals(other.address))return;
                System.Array.Copy(data,other.packet,count);
                other.length=count;
            }
            public int Receive(byte[] into,out Net16Address from){
                from=other.address;
                int n=length;length=-1;
                if(n>0)System.Array.Copy(packet,into,n);
                return n;
            }
            internal bool PreviousHello(){
                if(length<5||packet[3]!=Net16Session.Version||packet[4]!=3)return false;
                packet[3]=Net16Session.Version-1;
                return true;
            }
            internal bool PreviousReject=>length==10&&packet[3]==Net16Session.Version-1&&packet[4]==5;
        }

        void CheckHello440(string probe="rules440Pair"){
            var a=new HelloLink440(1);
            var b=new HelloLink440(2){other=a};a.other=b;
            var host=new Net16Session(a);
            var guest=new Net16Session(b);
            bool ok=host.Host(a.address.Port,"Host",440,"ABC234",out _)&&guest.Join(a.address,"ABC234","Guest",440,out _);
            guest.Update(1);
            ok&=a.PreviousHello();
            host.Update(1);
            ok&=b.PreviousReject;
            guest.Update(1.1);
            string message=Coop16ReasonText(guest.Reason);
            Coop16Check(ok&&host.Count==1&&guest.State==Net16State.Failed&&guest.Reason==Net16Reason.Version&&
                message=="The other game speaks a different version",probe+" reject previous hello",message);
            guest.Close();host.Close();
        }

        static bool BumpOrder440(){
            var track=new Coop16Track(true);
            var c=new Neighbor{type=Cars18.Sedan,forward=Vector2.right,lane=new Vector2(4.5f,0),speed=2};
            var bump=new Coop29Bump{stamp=1020,x=5.6f};
            track.Add(1000,1,default,Heading(Vector2.right),1,driving440:10);
            for(int pass=0;pass<2;pass++){
                if(!track.BeforeBump440(bump.stamp,out var map,out float yaw,out float speed))return false;
                float closing=BumpClosing440(c,bump,map,yaw,speed,out float into);
                if(Mathf.Abs(closing-8)>.01f||closing<Rage27Impact||into<=0)return false;
                track.Add(1050,1.05,new Vector3(.2f,0,0),Heading(Vector2.right),1,driving440:0);
            }
            return !track.BeforeBump440(999,out _,out _,out _)&&BumpPush440(bump,0).magnitude<=2.001f;
        }

        bool FullSnapshot440(){
            ClearRoad440();
            int serial=carSerial;
            var road=data.roads[857];var origin=road.points[4];
            var f=(road.points[5]-origin).normalized;
            try{
                carSerial=100;
                for(int i=0;i<PoolCars-2;i++){
                    var c=Life21TestCar(road,5,1,origin+f*(42+i*6),4,1);
                    if(c==null||i<14&&!Crash8Wake(c))return false;
                }
                // Both chase cars would fall beyond the byte limit in list order.
                carSerial=16;
                rage27Car=Life21TestCar(road,5,1,origin+f*18,4,1);
                carSerial=65552;
                target440=Life21TestCar(road,5,1,origin+f*30,4,2);
                if(rage27Car==null||target440==null)return false;
                rage27Uid=rage27Car.uid;targetId440=target440.uid;rage27Stage=Rage27Stage.Chase;
                carSerial=65535;
                if(rage27Uid!=17||targetId440!=65554||(NextCar440()&65535)==0)return false;
                var w=CarSnapshot440(origin);
                if(!w.Ok||w.Length>Net16Session.Part)return false;
                var r=new Net16Reader().Set(w.Data,0,w.Length);
                if(r.Byte()!=C16Cars||r.I32()<0||r.Byte()!=255||r.U16()!=17||r.U16()!=18)return false;
                int count=r.Byte(),driver=0,quarry=0,thrown=0;
                for(int i=0;i<count;i++){
                    int id=r.U16();r.Byte();int flags=r.Byte();
                    if(id==17)driver++;
                    if(id==18)quarry++;
                    if((flags&2)!=0)thrown++;
                    r.At+=(flags&2)!=0?23:14;
                }
                return r.Ok&&r.Left==count&&count<PoolCars&&thrown==14&&driver==1&&quarry==1;
            }finally{
                Rage27Reset();ProbeQuiet();carSerial=serial;
            }
        }

        void CheckTarget440(string kind,int driver,int target){
            if(!coop16Client)return;
            Coop16Check(pursuer440==driver&&quarry440==target,"rules440Pair guest target "+kind,
                $"driver={pursuer440} target={quarry440} expected={driver},{target}");
        }

        int firstUid440,secondUid440;
        Neighbor LocalCar440(int id){
            foreach(var c in traffic)if((c.uid&65535)==id)return c;
            return null;
        }
        bool Horn440(int id){
            for(int i=0;i<Valley.CarCount;i++)
                if((Valley.Cars[i].id&65535)==id&&Valley.Cars[i].horn23)return true;
            return false;
        }
        bool Chasing440(int id,int target){
            if(coop16Client)return pursuer440==id&&quarry440==target;
            if(rage27Stage!=Rage27Stage.Chase||following440||rage27Car!=LocalCar440(id)||rage27Car==null)return false;
            return target>=0?target440!=null&&(target440.uid&65535)==target&&rage27Guest==null:
                target440==null&&rage27Peer==1&&rage27Guest==coop16Guests[1]&&Rage27Target==coop16Guests[1].map;
        }
        bool Released440()=>coop16Client?pursuer440<0&&quarry440==0:
            Free440()&&rage27Guest==null&&rage27Stage==Rage27Stage.Idle;

        IEnumerator Deadline440(){
            while(Time.realtimeSinceStartup<215)yield return null;
            Coop16Check(false,"rules440Pair timed out");Application.Quit(3);
        }
        IEnumerator Site440(int stage,Vector2 center,Vector2 f){
            float side=coop16Client?32:-32;
            Teleport(center+Right22(f)*side,Heading(f));
            yield return Coop16Until(()=>town.Queued==0,5);
            yield return Coop16Stage(stage,18);
            yield return Coop16Until(()=>Coop29Connected()&&(coop16Guests[Coop16Other()].map-center).sqrMagnitude<60*60,5);
            Coop16Check(coop16Waited,"rules440Pair both nearby",center.ToString());
        }
        void ClearRoad440(){
            ProbeQuiet();spawnClock=retireClock=1e9f;
            frozenTraffic=true;rage27Ready=0;force440=null;
        }
        void Phase440(Streets.Approach bar,float phase){
            town.TickRoads(Mathf.Repeat(phase-town.RoadTime-bar.group*4.71f+bar.phase*19,38));
            Coop16SendClock(1);
        }
        // Compare the same instant on both machines, despite the guest's drawing delay.
        bool checkingPair440;
        bool Sample440(int uid,out Vector2 p){
            p=default;
            if(!coop16CarTracks.TryGetValue(uid,out var track)||!track.At(coop16CarsAt,out var q))return false;
            if(checkingPair505&&(track.Shown<coop16CarsAt||!track.At(track.Shown,out var shown)||
                LocalCar440(uid) is not Neighbor car||(car.lane-new Vector2(shown.x,shown.z)).sqrMagnitude>.25f))return false;
            p=new Vector2(q.x,q.z);return true;
        }
        void Claim440(int stamp,int first,Vector2 p,int second=-1,Vector2 q=default){
            var w=Coop16Begin16(C16Probe);w.Byte(C16Traffic);w.I32(stamp);w.Byte(second<0?1:2);
            w.U16(first);w.F32(p.x);w.F32(p.y);
            if(second>=0){w.U16(second);w.F32(q.x);w.F32(q.y);}
            Coop16Send(w);
        }
        IEnumerator Picture440(int stage,Neighbor a,Neighbor b,bool setup,float tolerance=1.5f){
            string label=checkingPair505?"siren505Pair":"rules440Pair";
            yield return Coop16Stage(stage,18);
            int stamp=Coop16Stamp;
            Vector2 p=default,q=default;
            if(!coop16Client){
                if(setup){firstUid440=a.uid&65535;secondUid440=b==null?-1:b.uid&65535;}
                p=a.lane;q=b?.lane??default;
                Claim440(stamp,firstUid440,p,secondUid440,q);
            }
            if(coop16Client||!setup){
                yield return Coop16Until(()=>coop16ClaimCars>0,5);
                Require(coop16Waited,label+" missing traffic claim");
                if(setup){
                    firstUid440=coop16ClaimCar[0];secondUid440=coop16ClaimCars==2?coop16ClaimCar[1]:-1;
                    yield return Coop16Until(()=>LocalCar440(firstUid440)!=null&&
                        (secondUid440<0||LocalCar440(secondUid440)!=null),4);
                    Coop16Check(coop16Waited,label+" received traffic",$"ids={firstUid440},{secondUid440}");
                }else{
                    if(coop16Client){
                        stamp=(int)System.Math.Round(coop16CarsAt*1000);
                        yield return Coop16Until(()=>Sample440(firstUid440,out p)&&
                            (secondUid440<0||Sample440(secondUid440,out q)),2);
                        Claim440(stamp,firstUid440,p,secondUid440,q);
                    }
                    bool same=coop16Waited&&System.Math.Abs(coop16CarsAt*1000-stamp)<.5&&
                        coop16ClaimCar[0]==firstUid440&&coop16ClaimCars==(secondUid440<0?1:2)&&
                        (secondUid440<0||coop16ClaimCar[1]==secondUid440);
                    float error=Vector2.Distance(p,coop16ClaimAtCar[0]);
                    if(secondUid440>=0)error=Mathf.Max(error,Vector2.Distance(q,coop16ClaimAtCar[1]));
                    Coop16Check(same&&error<=tolerance,$"{label} stage {stage} within {tolerance} m",
                        $"ids={firstUid440},{secondUid440} worst={error:F2}");
                }
                coop16ClaimCars=0;
            }
            yield return Coop16Stage(stage+1,10);
        }

        static float GapPair440(Neighbor c,Streets.Approach b)=>
            b.Gap440(c.lane,c.Facing,Nose440(c),BodyWidth(c)*.5f);

        IEnumerator Lines440(int stage,bool signal){
            var a=signal?Stripe440(600,10,1):Stripe440(525,15,1);
            var b=signal?a:Stripe440(594,29,1);
            Require(a!=null&&b!=null&&(signal?a.kind==3:a.allWay&&b.allWay),"rules440Pair missing control");
            yield return Site440(stage,a.point,a.forward);
            Neighbor lead=null,tail=null;
            if(!coop16Client){
                ClearRoad440();
                if(signal)Phase440(a,21);
                lead=signal?Approach440(a,10,1,2541,1,10,6):Approach440(a,15,1,525,1,5,3);
                tail=signal?Approach440(b,10,1,2541,1,23,7):Approach440(b,29,1,594,1,11,5);
                Require(lead!=null&&tail!=null,"rules440Pair approach");
                Require(Pick440(lead,a,false)&&Pick440(tail,b,false),"rules440Pair queue drivers");
                lead.driver.reaction71=.8f;tail.manners22.headway71=1.7f;
            }
            yield return Picture440(stage+1,lead,tail,true);
            if(signal){
                yield return Coop16Until(()=>a.Aspect(town.RoadTime)==0,3);
                Coop16Check(coop16Waited,"rules440Pair red before approach");
                yield return Coop16Stage(stage+3,6);
            }
            frozenTraffic=false;
            bool one=false,two=false,bad=false,left=false,passed=false;
            float end=Time.realtimeSinceStartup+15;
            while(Time.realtimeSinceStartup<end&&coop16On){
                lead=LocalCar440(firstUid440);tail=LocalCar440(secondUid440);
                if(lead==null||tail==null){bad=true;break;}
                float front=GapPair440(lead,a),rear=GapPair440(tail,b);
                bool red=!signal||a.Aspect(town.RoadTime)==0;
                one|=red&&front>=0&&front<1.3f&&Mathf.Abs(lead.speed)<.05f;
                two|=red&&rear>=0&&rear<(signal?13:1.3f)&&Mathf.Abs(tail.speed)<.05f;
                if(signal){
                    bad|=!red||front<0||rear<0||rear-front<4;
                    if(one&&two)break;
                }else{
                    if(rear<0){bad|=!two||!left;passed=true;break;}
                    if(front<0){bad|=!one;left=true;}
                }
                yield return null;
            }
            Coop16Check(one&&two&&!bad&&(signal||passed),"rules440Pair "+(signal?"both behind red":"all-way stops in order"),
                $"ids={firstUid440},{secondUid440} first={one} second={two}");
            if(lead==null||tail==null)yield break;
            yield return Picture440(stage+4,lead,tail,false);
            if(!signal)yield break;
            if(!coop16Client)Phase440(a,.1f);
            end=Time.realtimeSinceStartup+13;
            while(Time.realtimeSinceStartup<end&&coop16On){
                lead=LocalCar440(firstUid440);tail=LocalCar440(secondUid440);
                if(lead==null||tail==null)break;
                if(GapPair440(lead,a)<0&&!left){
                    left=true;bad|=a.Aspect(town.RoadTime)!=2||lead.speed<=0;
                }
                if(GapPair440(tail,b)<0){
                    passed=left&&tail.speed>0&&a.Aspect(town.RoadTime)==2;break;
                }
                yield return null;
            }
            Coop16Check(!bad&&passed,"rules440Pair same queue crosses on green");
            if(lead!=null&&tail!=null)yield return Picture440(stage+7,lead,tail,false);
        }

        Streets.Approach pairBar440;
        bool pairWalker440;

        // FolkPublish refreshes the list before traffic. Keep walker and owner slots together.
        void PrepareCrossing440(){
            var bar=pairBar440;
            int n=0;
            for(int i=0;i<Valley.WalkerCount;i++){
                var w=Valley.Walkers[i];
                var d=w.map-bar.point;
                if(bar.Occupied(w.map)||w.crossing&&d.sqrMagnitude<16*16&&
                   Mathf.Abs(Vector2.Dot(d,bar.forward))<10&&Mathf.Abs(Vector2.Dot(d,Right22(bar.forward)))<bar.width+2)continue;
                Valley.Walkers[n]=w;
                published100[n++]=published100[i];
            }
            if(pairWalker440){
                var at=bar.point+bar.forward*2;
                published100[n]=null;
                Valley.Walkers[n++]=new Valley.Walker{map=at,pos=data.World(at),crossing=true};
            }
            Valley.WalkerCount=n;
            peopleNear22.frame=-1;
        }

        IEnumerator Breaker440(int stage,bool pedestrian){
            try{
                yield return MeasureBreaker440(stage,pedestrian);
            }finally{
                if(pairBar440!=null){
                    pairBar440=null;pairWalker440=false;
                    FolkPublish();
                }
                boost440=false;
            }
        }

        IEnumerator MeasureBreaker440(int stage,bool pedestrian){
            var bar=Stripe440(600,10,1);
            Neighbor runner=null;
            if(!coop16Client){
                ClearRoad440();boost440=true;
                runner=Approach440(bar,10,1,2541,1,7,8);
                Require(runner!=null,"rules440Pair runner");
                Require(Pick440(runner,bar,true),"rules440Pair no breaker");
                Phase440(bar,18.05f);
            }
            yield return Picture440(stage,runner,null,true);
            runner=LocalCar440(firstUid440);
            bool approach=runner!=null&&GapPair440(runner,bar)>0;
            yield return Coop16Until(()=>bar.Aspect(town.RoadTime)==0,3);
            Coop16Check(coop16Waited,"rules440Pair breaker approaches red");
            if(!coop16Client){
                pairBar440=bar;
                PrepareCrossing440();
                RedTrace440("setup",runner,bar);
                yield return Coop16Until(()=>RedClear440(runner)&&!Crossing440(bar,runner),4);
                Coop16Check(coop16Waited,"rules440Pair clear crossing");
            }
            yield return Coop16Stage(stage+2,6);
            if(!coop16Client){
                Phase440(bar,18.05f);
                Coop16Check(Break440(runner,bar)&&runner.speed==8&&RedClear440(runner)&&!Crossing440(bar,runner),
                    "rules440Pair moving breaker has a clear road");
                frozenTraffic=false;
            }
            RedTrace440("release",runner,bar);
            bool first=true,blocked=false,braked=false;
            yield return Coop16Until(()=>{
                var c=LocalCar440(firstUid440);
                if(c==null)return false;
                float gap=GapPair440(c,bar);
                if(gap<0)return true;
                if(pedestrian){
                    // Step out only after the driver commits to running the red.
                    if(!coop16Client&&c.driver.run440)pairWalker440=true;
                    float red=bar.RedAge440(town.RoadTime);
                    if(red>=0&&red<1.65f&&c.braking&&c.speed<8&&
                       (coop16Client||pairWalker440&&Crossing440(bar,c)&&c.driver.waiting==bar&&
                        c.driver.held440&&!c.driver.run440&&RedClear440(c)))braked=true;
                    if(braked&&gap<1.3f&&Mathf.Abs(c.speed)<.05f)return true;
                }
                if(!coop16Client&&c.driver.waiting!=null){
                    if(first)RedTrace440("first step",c,bar);
                    first=false;
                    if(!blocked&&(!c.driver.run440||c.speed<=1)){
                        RedTrace440("blocked",c,bar);
                        blocked=true;
                    }
                }
                return false;
            },4);
            runner=LocalCar440(firstUid440);
            float age=bar.RedAge440(town.RoadTime);
            RedTrace440("result",runner,bar);
            if(pedestrian){
                Coop16Check(approach&&coop16Waited&&braked&&GapPair440(runner,bar)>=0&&
                    bar.Aspect(town.RoadTime)==0&&(coop16Client||runner.violation440!=bar),
                    "rules440Pair braked for walker on fresh red",$"id={firstUid440} red={age:F2}s");
            }else{
                Coop16Check(approach&&coop16Waited&&runner.speed>1&&(coop16Client||runner.violation440==bar)&&
                    bar.Aspect(town.RoadTime)==0&&age>=0&&age<1.65f,
                    "rules440Pair ran fresh red",$"id={firstUid440} red={age:F2}s");
            }
            yield return Picture440(stage+3,runner,null,false);
        }

        void RedTrace440(string step,Neighbor c,Streets.Approach bar){
            if(c==null){Debug.Log($"AMHERST rules440Pair {step} missing driver={firstUid440}");return;}
            string decision=coop16Client?"mirror":$"selected={Break440(c,bar)} clear={RedClear440(c)} walker={Crossing440(bar,c)} "+
                $"node={c.planNode} exit={c.exitBlock99} bar={c.driver.waiting==bar} run={c.driver.run440} held={c.driver.held440} wait={c.waitReason62}";
            Debug.Log($"AMHERST rules440Pair {step} driver={c.uid} speed={c.speed:F2} gap={GapPair440(c,bar):F2} red={bar.RedAge440(town.RoadTime):F2} {decision}");
        }

        bool contact440,sent440,received440;
        string lastRefusal440;
        void Contact440(Neighbor c,float closing,float into,string refused){
            if(c.uid!=firstUid440||contact440)return;
            contact440=true;
            Debug.Log($"AMHERST rules440Pair guest contact driver={c.uid} seat={Coop16Me} closing={closing:F2} into={into:F2} refused={refused??"none"}");
        }
        void Sent440(in Coop29Bump bump,bool sent){
            if(bump.uid!=firstUid440)return;
            sent440|=sent;
            Debug.Log($"AMHERST rules440Pair C29Bump sent={sent} driver={bump.uid} stamp={bump.stamp} push=({bump.x:F2},{bump.z:F2})");
        }
        void Received440(in Coop29Bump bump,Coop16Guest g,Neighbor c,int delta,string refused){
            if(bump.uid!=firstUid440)return;
            received440|=refused==null&&g==coop16Guests[1];
            Debug.Log($"AMHERST rules440Pair C29Bump received driver={bump.uid} seat={g.coop29Id} stamp={bump.stamp} deltaMs={delta} "+
                $"flags={g.flags} speed={g.speed:F2} distance={(c==null?-1:Vector2.Distance(c.lane,g.map)):F2} refused={refused??"none"}");
        }
        void Refused440(Neighbor c,Coop16Guest g,string reason,float closing,float into){
            if((c.uid&65535)!=firstUid440||reason==lastRefusal440)return;
            lastRefusal440=reason;
            Debug.Log($"AMHERST rules440Pair reaction refused={reason} driver={c.uid} seat={g.coop29Id} closing={closing:F2} into={into:F2} "+
                $"flags={g.flags} stars={g.stars} loan={g.loan} race={g.race} scene={SceneBusy440} life={c.life21}");
        }

        bool Bumped440(Response440 response){
            if(!Horn440(firstUid440))return false;
            if(coop16Client){
                // A local contact can also sound a horn. Require the host's pulse.
                for(int i=0;i<coop16CarCount;i++)
                    if(coop16Cars[i].uid==firstUid440&&(coop16Cars[i].duty&16)!=0)return true;
                return false;
            }
            for(int i=0;i<rage27Count;i++){
                var h=rage27Hits[i];
                if((h.uid&65535)==firstUid440&&h.guest==coop16Guests[1]&&h.response440==response)return true;
            }
            return false;
        }

        IEnumerator GuestHit440(int stage,Response440 response,bool leave){
            var road=data.roads[857];
            var f=(road.points[5]-road.points[4]).normalized;
            var start=road.points[4]+f*36;
            yield return Site440(stage,start,f);
            Neighbor victim=null;
            if(!coop16Client){
                ClearRoad440();force440=response;
                victim=Life21TestCar(road,5,1,start,0,1);
                victim.holdFor=15;
                ProbeMove(victim.lane-f*26,Heading(f));Pose(1);
            }
            yield return Picture440(stage+1,victim,null,true);
            victim=LocalCar440(firstUid440);
            Require(victim!=null,"rules440Pair missing victim");
            Vector2 origin=victim.lane;
            contact440=sent440=received440=false;lastRefusal440=null;
            if(coop16Client){
                SolidShell();
                ProbeMove(origin-f*((shellLength+BodyLength(victim))*.5f+shellShift+2.5f),Heading(f));
                Pose(1);
            }else frozenTraffic=false;
            yield return Coop16Wait(.5f);
            yield return Coop16Stage(stage+3,6);
            if(coop16Client){
                crash8Scripted=false;speed=4.8f;Engage();
            }
            var pedal=Actions.Legacy(Cmd.Forward);
            yield return Coop16Until(()=>{
                // Maintain the approach speed until contact, then lift off.
                if(coop16Client){
                    if(!contact440&&speed<4.8f)castHeld.Add(pedal);
                    else castHeld.Remove(pedal);
                }
                return (coop16Client?sent440:received440)&&Bumped440(response);
            },5);
            bool reacted=coop16Waited;
            if(coop16Client){
                castHeld.Remove(pedal);
                Debug.Log($"AMHERST rules440Pair contact={contact440} sent={sent440} horn={Horn440(firstUid440)} speed={speed:F2} distance={Vector2.Distance(player,origin):F2}");
                ProbeMove(origin-f*9,Heading(f));Pose(1);crash8Scripted=true;
            }
            Coop16Check(reacted,"rules440Pair guest bump "+response,"driver="+firstUid440);
            yield return Coop16Stage(stage+4,8);
            var away=origin+f*36;
            if(coop16Client){ProbeMove(away,Heading(f));Pose(1);}
            if(response==Response440.Horn){
                bool chased=false;
                float end=Time.realtimeSinceStartup+2;
                while(Time.realtimeSinceStartup<end){
                    chased|=coop16Client?pursuer440>=0:rage27Car!=null;
                    yield return null;
                }
                Coop16Check(!chased&&Released440(),"rules440Pair horn only");
                yield return Coop16Stage(stage+5,6);
                yield break;
            }
            yield return Coop16Until(()=>Chasing440(firstUid440,-2)&&LocalCar440(firstUid440) is Neighbor c&&
                c.crash8==0&&c.speed>1,12);
            bool active=coop16Waited;
            CheckTarget440("player",firstUid440,-1-Coop16Me);
            var from=LocalCar440(firstUid440)?.lane??origin;
            yield return Coop16Until(()=>Chasing440(firstUid440,-2)&&LocalCar440(firstUid440) is Neighbor c&&
                Vector2.Distance(c.lane,away)<Vector2.Distance(from,away)-3&&
                Vector2.Distance(c.lane,origin-f*26)>Vector2.Distance(from,origin-f*26)+2,6);
            Coop16Check(active&&coop16Waited,"rules440Pair pursuit closes on guest and leaves host","driver="+firstUid440);
            yield return Coop16Stage(stage+5,10);
            if(leave){
                Coop16Check(Chasing440(firstUid440,-2),"rules440Pair active at disconnect");
                if(coop16Client){
                    // Let the host confirm the chase before closing the reliable queue.
                    yield return Coop16Until(()=>coop16PeerStage>=stage+6,4);
                    Coop16Check(coop16Waited&&Chasing440(firstUid440,-2),"rules440Pair host ready for departure");
                    Coop16Stop();
                    yield return null;
                    Coop16Check(!coop16On&&coop16==null&&pursuer440<0&&quarry440==0&&Released440()&&coop16CarTracks.Count==0,"rules440Pair guest left cleanly");
                }else{
                    Coop16Reached(stage+6);
                    yield return Coop16Until(()=>coop16On&&coop16.Count==1&&!coop16Guests[1].here&&Released440(),10);
                    float before=trafficClock;
                    yield return Coop16Wait(.5f);
                    Coop16Check(coop16Waited&&trafficClock>before&&Released440(),"rules440Pair host keeps driving after departure");
                }
                yield break;
            }
            if(coop16Client){ProbeMove(origin+f*260,Heading(f));Pose(1);}
            yield return Coop16Until(()=>Released440()&&LocalCar440(firstUid440)!=null,7);
            Coop16Check(coop16Waited,"rules440Pair pursuit released");
            yield return Coop16Stage(stage+6,10);
        }

        IEnumerator Npcs440(){
            var bar=Stripe440(702,15,-1);
            yield return Site440(50,bar.point,bar.forward);
            Neighbor angry=null,runner=null;
            if(!coop16Client){
                ClearRoad440();boost440=true;force440=Response440.Chase;
                Require(PairCars440(bar,out runner,out angry),"rules440Pair NPC cars");
            }
            yield return Picture440(51,angry,runner,true);
            frozenTraffic=false;
            bool horn=false,chase=false,moved=false;
            Vector2 from=default;
            float end=Time.realtimeSinceStartup+10;
            while(Time.realtimeSinceStartup<end&&coop16On){
                angry=LocalCar440(firstUid440);runner=LocalCar440(secondUid440);
                if(angry!=null&&runner!=null&&Chasing440(firstUid440,secondUid440)){
                    if(!chase)from=angry.lane;
                    chase=true;horn|=Horn440(firstUid440);
                    moved|=(angry.lane-from).sqrMagnitude>4;
                    if(moved&&horn)break;
                }
                yield return null;
            }
            CheckTarget440("other driver",firstUid440,secondUid440);
            Coop16Check(chase&&horn&&moved,"rules440Pair NPC pursuit",$"driver={firstUid440} target={secondUid440}");
            boost440=false;
            yield return Coop16Stage(53,12);
            ProbeMove(bar.point+bar.forward*200,0);Pose(1);
            yield return Coop16Until(Released440,6);
            CheckTarget440("none",-1,0);
            Coop16Check(coop16Waited,"rules440Pair NPCs released");
            yield return Coop16Stage(54,9);
        }

        IEnumerator RulesPair440(){
            StartCoroutine(Deadline440());
            while(!ready)yield return null;
            yield return null;
            mute=true;testThrottle=false;page=0;checkingPair440=true;
            Require(coop16Probing&&Living&&Valley.Has("-detail"),"rules440Pair needs -coop16Probe -detail");
            if(Valley.Has("-coop16Join"))yield return Coop29Connect();
            yield return Coop16Until(Coop29Connected,30);
            Coop16Check(coop16Waited,"rules440Pair connected","seat="+Coop16Me);
            if(!coop16Waited)yield break;
            Debug.Log($"AMHERST rules440Pair C16Cars v{Net16Session.Version} header: stamp i32, target u8 (0 none, seat+1 player, 255 driver), pursuer u16 if chasing, target uid u16 if driver, count u8");
            Debug.Log("AMHERST rules440Pair C16Cars records: uid u16, look u8, flags u8, road u24, lane x/z i32 + yaw i16 + speed u8 or thrown xyz i32 + quaternion i16, then one duty/flash/horn/empty/door byte per car");
            CheckHello440();
            crash8Scripted=trafficNone=true;
            Coop16Check(BumpOrder440(),"rules440Pair same closing speed in both packet orders");
            if(!coop16Client)Coop16Check(FullSnapshot440(),"rules440Pair distinct wrapped IDs in a full chase snapshot");
            StreetSetStars(0);street13Health=Street13MaxHealth;
            yield return Lines440(1,true);
            yield return Breaker440(12,false);
            yield return Breaker440(17,true);
            yield return Lines440(22,false);
            yield return GuestHit440(30,Response440.Horn,false);
            yield return GuestHit440(40,Response440.Chase,false);
            yield return Npcs440();
            yield return GuestHit440(60,Response440.Chase,true);
            Debug.Log($"AMHERST rules440Pair {(coop16Fails==0?"PASS":"FAIL")} elapsed={Time.realtimeSinceStartup:F1}s");
        }
    }
}
#endif
