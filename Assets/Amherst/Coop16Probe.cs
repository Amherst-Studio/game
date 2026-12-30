#if AMHERST_TESTS
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Amherst.Net16;
using A13=Amherst.Activities;
using static Amherst.WorldData;

// Two players on one PC playing a script, because nobody can sit at two:
//   -amherstTest -detail -coop16Probe -coop16Host 47616 ABC234
//   -amherstTest -detail -coop16Probe -coop16Join 127.0.0.1:47616 ABC234
// Each logs PROBE PASS or PROBE FAIL for what it can see itself. The two keep step by message.
// Against a dedicated server, two guests (the server passes their messages on):
//   -amherstTest -detail -coop16Probe -coop16Duo 1|2 -coop16Join 127.0.0.1:47616 ABC234
// Added to the pair above, in place of the script below:
//   -coop28All     every activity from start to end, the host and the guest leading in turn (-coop16Only for some)
//   -coop28Extra   both at once, the guest leaving in the middle and coming back, late joining, save and load
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const byte C16AtStage=0,C16Where=1,C16Sky=2,C16Traffic=3,C16Punched=4,C16Fell=5,C16Window=6,C16Hattie=7;
        int coop16PeerWindow;
        bool coop29Testing;int coop29GrantsTest;
        bool coop16Probing,coop16Claim,coop16Waited;
        readonly int[] arrest101Ticks=new int[Net16Session.MaxPeers];
        void Arrest101Note(){
            int seat=Coop29Quarry;
            int ticks=++arrest101Ticks[seat];
            if(ticks%(int)(10/Police30Every)!=0)return;
            Debug.Log($"PROBE NOTE arrest101 seat={seat} t={ticks*Police30Every:F0} stars={street13Stars} seen={street13Seen} report={street13LastSeen} dry={street13Dry}");
            for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                if(!c.on||c.who!=seat)continue;
                string wait=Wreck31Dead(Wreck31Police(i))?"wreck":Collide16Down(i)?"down":c.sent?"deployed":
                    c.steer79.phase79==2?"backing":c.wait101=="moving"&&Mathf.Abs(c.speed)<.5f?"steering":c.wait101;
                Debug.Log($"PROBE NOTE arrest101 seat={seat} car={i} at={c.map} distance={(player-c.map).magnitude:F1} speed={c.speed:F2} wait={wait} blocker={c.blocker101}");
            }
            for(int i=0;i<street13Officers.Length;i++){
                var o=street13Officers[i];
                if(!o.on||street13Cops[o.cop].who!=seat)continue;
                string state=o.guns27Dead?"dead":o.rag!=null||o.coop29Down>0?"down":o.arrest>0?"arrest":
                    stops94[seat].officer==o?"pull":o.detour65>0?"detour":!street13Seen?"search":o.guns27Drawn?"armed":"approach";
                Debug.Log($"PROBE NOTE arrest101 seat={seat} officer={i} car={o.cop} distance={(player-o.map).magnitude:F1} state={state} refused={o.refused101} why={o.reason101??"none"}");
            }
        }
        int coop16Duo;                                     // 1 or 2 against a server, else 0
        // The other one in the script.
        int Coop16Other(){
            if(coop16Duo==0)return coop16Client?0:1;
            for(int id=1;id<coop16Guests.Length;id++)if(id!=Coop16Me&&coop16Guests[id].here&&coop16Guests[id].heard)return id;
            return 0;
        }
        readonly int[] coop29Stages=new int[Net16Session.MaxPeers];
        // Every check counts its stages from 2 again. The part keeps the high stages of the one before from opening them.
        int coop29Part;
        int coop16PeerStage{
            get{
                if(!coop29Testing)return coop29Stages[Coop16Other()];
                int low=coop16Duo>0?coop29Stages[0]:int.MaxValue,count=coop16Duo>0?1:0;
                for(int i=0;i<coop16Guests.Length;i++){
                    var g=coop16Guests[i];
                    if(i==Coop16Me||g==null||!g.here||!g.heard)continue;
                    low=Math.Min(low,coop29Stages[i]);count++;
                }
                // The video call test keeps step only after its third player has left.
                return count<(selfie132Testing?1:Coop29Expected-1)?-1:low;
            }
            set{Array.Fill(coop29Stages,value);}
        }
        int coop16Fails,coop16Fell=-1,coop16Seen,coop16Close,coop16SkyWeather=-1;
        float coop16SkyHour,coop16Error,coop16CarError;int coop16CarsSeen,coop16CarsClose;
        double coop16ClaimAt=-1;Vector2 coop16ClaimPoint;int coop16ClaimTick,coop16PoseStamp;
        // The host's cars at one moment, judged when the guest's copies have got that far.
        readonly int[] coop16ClaimCar=new int[40];readonly Vector2[] coop16ClaimAtCar=new Vector2[40];int coop16ClaimCars;double coop16CarsAt;float coop16CarsDue;

        // -coop16Only <id,id>: after connecting, only these missions are played (the rest is skipped by both).
        string coop16OnlyIds;
        Vector2 coop16PassengerAt;bool coop16PassengerHeard;
        bool Coop16Plays(string id)=>string.IsNullOrEmpty(coop16OnlyIds)||(","+coop16OnlyIds+",").Contains(","+id+",");
        partial void Coop16ProbeName(string[] args){
            int duo=Array.IndexOf(args,"-coop16Duo");
            if(duo>=0&&duo+1<args.Length)int.TryParse(args[duo+1],out coop16Duo);
            if(coop16Duo>0)coop16MyName+=coop16Duo;
        }
        partial void Coop16ProbeStart(){
            if(testing&&Valley.Has("-events128Coop"))StartCoroutine(Events128Deadline());
            coop16OnlyIds=Missions13Value("-coop16Only");
            coop16PeerStage=-1;
            coop29Testing=testing&&Coop29ProbeSelected;
            coop16Probing=testing&&(Valley.Has("-coop16Probe")||coop29Testing);
            if(testing&&Valley.Has("-wreck31Probe")&&!coop16Probing)StartCoroutine(Wreck31Probe());
            if(testing&&Valley.Has("-deform124Probe")&&!coop16Probing)StartCoroutine(Deform124Probe());
            if(coop16Probing)StartCoroutine(Coop16ProbeTake());
        }
        IEnumerator Coop16ProbeTake(){
            while(!ready)yield return null;
            yield return null;
            testThrottle=false;
            // The video call test places its players itself. The trio script asks for the base test too, which had one arrested.
            // It still needs the guests to join, as often as it takes while the host is loading.
            if(Valley.Has("-selfie132Coop")){
                for(int attempt=0;attempt<12&&!coop16On&&Valley.Has("-coop16Join");attempt++){
                    Coop16JoinTyped();
                    yield return Coop16Until(()=>coop16On||coop16==null,20);
                    if(!coop16On)yield return Coop16Wait(3);
                }
                yield break;
            }
            if(coop29Testing){
                if(!coop16ServerOn)StartCoroutine(Missions13Clock());
                yield return Coop29ProbeRun();yield break;
            }
            // These probes drive both players themselves.
            if(Valley.Has("-factions28Probe")||Valley.Has("-breakaway30PairProbe"))yield break;
            // The mission test's driver, which plays the shared missions here, waits by this clock.
            StartCoroutine(Missions13Clock());
            bool host=Valley.Has("-coop16Host");
            if(Valley.Has("-pull94Probe")){yield return Pair94(host);yield break;}
            if(Valley.Has("-mailPairProbe")||Valley.Has("-mailFar124Probe")){yield return MailPair22(host);yield break;}
            if(Valley.Has("-odd84Probe")){yield return PairOdd84(host);yield break;}
            if(Valley.Has("-wreck31Probe")){yield return Wreck31Pair(host);yield break;}
            StartCoroutine(coop16Duo>0?Coop16ProbeDuo():host?Coop16ProbeHost():Coop16ProbeGuest());
        }
        void Coop16Check(bool ok,string what,string numbers=""){
            if(ok)Debug.Log("PROBE PASS coop16 "+what+" "+numbers);
            else{coop16Fails++;Debug.Log("PROBE FAIL coop16 "+what+" "+numbers);}
        }
        // Seconds of the game: on a loaded computer it runs slower than the clock on the wall (Time.maximumDeltaTime),
        // and a fade, a star or a police car needs its time in the game. At most three times as long on the wall.
        IEnumerator Coop16Until(Func<bool> done,float seconds){
            float left=seconds,end=Time.realtimeSinceStartup+seconds*3;
            while(!done()&&left>0&&Time.realtimeSinceStartup<end){
                yield return null;
                left-=Time.deltaTime>0?Mathf.Min(Time.deltaTime,Time.unscaledDeltaTime):Time.unscaledDeltaTime;
            }
            coop16Waited=done();
        }
        IEnumerator Coop16Wait(float seconds){yield return new WaitForSecondsRealtime(seconds);}
        // Both wait here for the other.
        IEnumerator Coop16Stage(int stage,float seconds=240){
            float end=Time.realtimeSinceStartup+seconds,again=0;int want=coop29Part*256+stage;
            while((coop16PeerStage<want)&&Time.realtimeSinceStartup<end){
                if(Time.realtimeSinceStartup>again){again=Time.realtimeSinceStartup+.5f;Coop16Reached(stage);}
                yield return null;
            }
            Coop16Reached(stage);
            if(coop16PeerStage<want)Coop16Check(false,"keep step","the other never reached stage "+stage);
            Debug.Log("AMHERST coop16 stage "+stage);
        }
        void Coop16Reached(int stage){var w=Coop16Begin16(C16Probe);w.Byte(C16AtStage);w.Byte(coop29Part);w.Byte(stage);Coop16Send(w);}

        partial void Coop16ProbeFrame(){
            if(!coop16Probing||!coop16On)return;
            if(coop16MissionStage>0&&Time.realtimeSinceStartup>=coop16ReportAt){
                coop16ReportAt=Time.realtimeSinceStartup+10;
                var e=missions13;
                if(e.State==A13.State.Running)
                    Missions13State($"{e.Now.Id} stage {coop16MissionStage} clock {e.Seconds:F1}s waiting for {coop16MissionWait}");
                else Debug.Log($"AMHERST coop16 stage {coop16MissionStage} waiting for {coop16MissionWait} state {e.State} peer {coop16PeerStage}");
            }
            if(coop16Claim&&coop16Tick%5==0&&coop16Tick!=coop16ClaimTick){
                coop16ClaimTick=coop16Tick;
                var w=Coop16Begin16(C16Probe);w.Byte(C16Where);w.I32(coop16PoseStamp);
                var body=walking?walker.position:car.position;var at=new Vector2(body.x,-body.z);
                w.F32(at.x);w.F32(at.y);Coop16Send(w);
            }
            if(coop16ClaimCars>0&&Time.realtimeSinceStartup>coop16CarsDue){
                for(int i=0;i<coop16ClaimCars;i++){
                    if(!coop16CarTracks.TryGetValue(coop16ClaimCar[i],out var track)||!track.At(coop16CarsAt,out var q))continue;
                    float error=Vector2.Distance(new Vector2(q.x,q.z),coop16ClaimAtCar[i]);
                    coop16CarsSeen++;if(error<=1.5f)coop16CarsClose++;coop16CarError=Mathf.Max(coop16CarError,error);
                }
                coop16ClaimCars=0;
            }
            // A claim is judged once what was shown has caught up with it.
            if(coop16ClaimAt>=0){
                var g=coop16Guests[Coop16Other()];
                if(g.heard&&g.track.Shown>=coop16ClaimAt){
                    if(g.track.At(coop16ClaimAt,out var p)){
                        float error=Vector2.Distance(new Vector2(p.x,-p.z),coop16ClaimPoint);
                        if(error>.5f)Debug.Log($"AMHERST coop16 pose {coop16ClaimAt:F3} expected {coop16ClaimPoint} sampled {p} shown {g.at} latest {g.map}");
                        coop16Seen++;if(error<=.5f)coop16Close++;coop16Error=Mathf.Max(coop16Error,error);
                    }
                    coop16ClaimAt=-1;
                }
            }
        }
        partial void Coop16HearProbe(int from,Net16Reader r){
            int what=r.Byte();
            if(!coop16Probing)return;
            switch(what){
                case C16AtStage:{
                    int part=r.Byte(),stage=r.Byte();
                    if(!r.Ok)break;
                    coop29Stages[from]=Mathf.Max(coop29Stages[from],part*256+stage);
                    if(events128Peer!=null)events128Peer[part]=stage+1;
                    break;
                }
                case C16Where:{
                    int stamp=r.I32();var p=new Vector2(r.F32(),r.F32());
                    if(dent234Reports!=null){if(r.Ok)Dent234Hear(from,stamp,p);break;}
                    if(r.Ok&&coop16ClaimAt<0){coop16ClaimAt=stamp*.001;coop16ClaimPoint=p;}
                }break;
                case C16Hattie:{var p=new Vector2(r.F32(),r.F32());if(r.Ok){coop16PassengerAt=p;coop16PassengerHeard=true;}}break;
                case C16Sky:coop16SkyHour=r.F32();coop16SkyWeather=r.Byte();break;
                case C16Traffic:{
                    double t=r.I32()*.001;int n=r.Byte();
                    if(n>coop16ClaimCar.Length||coop16ClaimCars>0)break;
                    for(int i=0;i<n;i++){coop16ClaimCar[i]=r.U16();coop16ClaimAtCar[i]=new Vector2(r.F32(),r.F32());}
                    if(r.Ok){coop16ClaimCars=n;coop16CarsAt=t;coop16CarsDue=Time.realtimeSinceStartup+(coop16Duo>0?.02f:.2f);}    // relayed claims are older already
                }break;
                case C16Punched:{
                    // Host: the person the guest hit must be down here too.
                    int id=r.U16();if(r.Ok&&(!coop16Client||coop16Duo==2))StartCoroutine(Coop16SawFall(id));
                }break;
                case C16Fell:coop16Fell=r.Byte();break;
                case C16Window:coop16PeerWindow=Mathf.Max(coop16PeerWindow,r.Byte());break;
            }
        }
        IEnumerator Coop16SawFall(int id){
            yield return Coop16Until(()=>{foreach(var f in folks)if(f.alive&&(f.id&0xffff)==id&&f.rag!=null)return true;return false;},5);
            Coop16Check(coop16Waited,coop16Duo>0?"sees the other's punched person fall":"punched person falls on the host");
            var w=Coop16Begin16(C16Probe);w.Byte(C16Fell);w.Byte(coop16Waited?1:0);Coop16Send(w);
        }

        void Coop16TeleportCheck(){
            var track=new Coop16Track();
            var townAt=new Vector3(coop16Town.x,0,-coop16Town.y);
            track.Add(1000,1,Vector3.zero,0,1);
            track.Add(1050,1.05,townAt,1,1);
            bool before=track.Sample(1.149,out var p,out var yaw)&&p==Vector3.zero&&yaw==0&&
                track.At(1.049,out p)&&p==Vector3.zero&&track.Coop29At(1,1049,1.05,out p,out yaw)&&p==Vector3.zero;
            bool after=track.Sample(1.151,out p,out yaw)&&p==townAt&&yaw==1&&
                track.At(1.05,out p)&&p==townAt&&track.Coop29At(1,1050,1.05,out p,out yaw)&&p==townAt;
            Coop16Check(before&&after,"teleport changes position only at the packet timestamp");
        }

        // Walk, then drive, while the other checks where we are seen.
        IEnumerator Coop16Move(){
            coop16Seen=coop16Close=0;coop16Error=0;
            yield return Coop16Wait(1);
            Missions13StepOut();
            coop16ClaimTick=coop16Tick;coop16Claim=true;castHeld.Add(Key.W);
            yield return Coop16Wait(5);
            castHeld.Clear();coop16Claim=false;
            yield return Coop16Wait(1);
            Coop16Check(coop16Seen>5&&coop16Close==coop16Seen,"sees the other walking within 0.5 m",$"{coop16Close}/{coop16Seen} worst {coop16Error:F2}");
            coop16Seen=coop16Close=0;coop16Error=0;
            if(walking)Teleport(parked,parkedHeading);
            yield return Coop16Wait(2);
            coop16ClaimTick=coop16Tick;coop16Claim=true;castHeld.Add(Key.W);
            yield return Coop16Wait(3);
            castHeld.Clear();castHeld.Add(Key.Space);
            yield return Coop16Wait(3);
            castHeld.Clear();coop16Claim=false;
            yield return Coop16Wait(1);
            Coop16Check(coop16Seen>5&&coop16Close==coop16Seen,"sees the other driving within 0.5 m",$"{coop16Close}/{coop16Seen} worst {coop16Error:F2}");
        }
        // A shop open on one side, then on the other: that side's world goes on.
        void Coop16WindowAt(int step){var w=Coop16Begin16(C16Probe);w.Byte(C16Window);w.Byte(step);Coop16Send(w);}
        bool Coop16OpenShop(){
            var shops=Shops15Host.Show15Live;
            if(shops!=null)shops.Show15Open(0);
            return window16;
        }
        IEnumerator Coop16Windows(){
            bool host=!coop16Client;
            int other=Coop16Other(),mine=host?3:1,theirs=host?1:3;
            Missions13StepOut();
            yield return Coop16Wait(2);
            for(int turn=1;turn<=3;turn+=2){
                if(turn==mine){
                    Coop16Check(Coop16OpenShop(),"shop window opens");
                    Vector2 from=player;float clock=Valley.Time;
                    castHeld.Add(Key.W);
                    Coop16Check(Coop16Mask(Key.W)&&Coop16Mask(Key.Escape)&&Coop16Mask(Key.M),"keys are held back behind a window");
                    Coop16WindowAt(turn);
                    yield return Coop16Until(()=>coop16PeerWindow>=turn+1,30);
                    castHeld.Clear();
                    Coop16Check(window16&&!Valley.Paused&&Valley.Time-clock>1,"the world goes on behind a window",$"seconds {Valley.Time-clock:F1}");
                    Coop16Check((player-from).magnitude<.5f,"the player stands still behind a window",$"metres {(player-from).magnitude:F1}");
                    if(!host){
                        Teleport(player+new Vector2(30,0),heading);
                        Coop16Check(!window16&&!cleanFrame,"a window closes when the player is moved");
                    }else{
                        var shops=Shops15Host.Show15Live;
                        if(shops!=null)shops.Shops15Close();
                        Coop16Check(!window16&&!cleanFrame,"a closed window leaves nothing behind");
                    }
                }else{
                    yield return Coop16Until(()=>coop16PeerWindow>=turn,60);
                    var g=coop16Guests[other];int stamp=g.stamp;
                    yield return Coop16Wait(2);
                    Coop16Check(coop16Waited&&g.stamp-stamp>1000,"the other with a shop open keeps sending",$"ms {g.stamp-stamp}");
                    Coop16WindowAt(theirs+1);
                }
            }
        }
        void Coop16OnRoad(Vector2 near,float back){
            if(!LaneNear(near,near+Vector2.up*30,out var lane,out float bearing)){lane=near;bearing=0;}
            Teleport(lane-Direction(bearing)*back,bearing);
        }
        static readonly Vector2 coop16Town=new Vector2(-399,1590);

        bool seat135Narrow;
        Vector2 seat135Wall;
        IEnumerator Fix135Pair(){
            if(!coop16On||!coop16Waited)yield break;
            yield return Coop16Stage(1,20);
            int other=coop16Client?0:1;
            yield return Coop16Until(()=>coop16Guests[other].name.Length>0,10);
            var peer=coop16Guests[other];
            const int actor=0;
            peer.loan=actor;
            string first=Hint135Borrower(actor,true);
            Coop16Check(first=="Bike / "+peer.name&&ReferenceEquals(first,Hint135Borrower(actor,true)),
                "135 parked bike names the peer and reuses the label",first);
            peer.name="WWWWWWWWWWWWWW 2";
            string wide=Hint135Borrower(actor,true);
            Coop16Check(Hud.Measure(wide,14,true).x<=194&&wide.EndsWith("2"),"135 long name retains its suffix",wide);
            peer.name="River";
            Coop16Check(Hint135Borrower(actor,false)=="Car / River","135 renamed borrower");
            peer.loan=-1;
            if(coop16Client){
                coop16ActorFlags[actor]=1|(1<<5);
                Coop16Check(Hint135Borrower(actor,false)=="Car / River","135 parked snapshot includes host zero");
                peer.name="";
                Coop16Check(Hint135Borrower(actor,false)=="In use by a friend","135 waits for the roster");
            }
            int spare=coop16Guests.Length-1;
            cine132Crew=1|(1<<spare);
            if(!coop16Client){
                Coop29SceneGone(spare);
                Coop16Check(cine132Crew==1,"135 host removes only the departed crew member");
                cine132Crew|=1<<spare;
            }
            if(coop16Client)coop16ActorFlags[actor]=1|((spare+1)<<5);
            Coop16Forget(spare);
            Coop16Check(cine132Crew==1,"135 roster retirement clears the crew seat");
            var next=coop16Guests[spare];
            next.here=true;next.name="Sky";
            Coop16Check(Hint135Borrower(actor,false)=="In use by a friend","135 replacement does not inherit a loan");
            next.here=false;cine132Crew=0;coop16ActorFlags[actor]=0;
            if(!coop16Client){
                var at=player;
                peer.map=at;peer.heading=heading;peer.speed=0;peer.at=data.spans.Position(at,floor);
                peer.yaw=heading;peer.flags=F16Other;peer.type=Cars18.Sedan;guestY73[other]=peer.at.y;
                coop16Seat=other;walking=true;
                seat135Wall=Direction(heading+Mathf.PI*.5f);seat135Narrow=true;
                Coop16Door();
                Coop16Check(coop16Seat==other&&player==at&&door127Local.elapsed52<0,"135 blocked doors keep the seat");
                Coop16GetOut(false);
                Coop16Check(!Coop16Riding&&(player-at).sqrMagnitude>9&&Seat133Exit(player),
                    "135 forced exit clears the bumper",player.ToString());
                seat135Narrow=false;
                coop16Seat=other;player=lastPose=at;
                Coop16Door();
                Coop16Check(!Coop16Riding&&(player-at).sqrMagnitude>1&&Seat133Exit(player),"135 clear door lets the passenger out");
            }else{
                void Receive(int bits){
                    var w=new Net16Writer(8);
                    new Coop29Arrest{bits=bits}.Write(w);
                    Coop29Hear(C16Arrest,0,new Net16Reader().Set(w.Data,0,w.Length));
                }
                active72=true;cine132Row=0;
                Receive(1);
                Coop16Check(cine132Row<0&&street13Outcome==0&&!heat21Gave&&!heat21HadBat,
                    "135 rejected arrest clears queued scene and surrender");
                active72=false;
                int arrests=street13Arrests;
                cine132Row=0;cine132Own=false;cine132Body=new Missions13Body();
                Receive(1);Receive(0);
                Coop16Check(!Cine132Active&&cine132Row<0&&street13Outcome==2&&street13Arrests==arrests+1&&heat21Gave,
                    "135 arrest stops the scene once and ignores a conflicting duplicate");
            }
            yield return Coop16Stage(2,20);
        }

        // Use -coop16Only name132 -coop16Name Sky on both sides of the normal pair.
        IEnumerator Name132Pair(){
            if(!coop16On||!coop16Waited)yield break;
            var session=coop16;
            bool guest=coop16Client;
            Coop16Check(coop16.Peers[0].Name=="Sky"&&coop16Guests[1].name=="Sky 2"&&coop16.Peers[1].Name=="Sky 2",
                "name132 both see the numbered guest",coop16.Peers[0].Name+" / "+coop16Guests[1].name);
            if(!guest){
                var w=new Net16Writer(32);
                w.Byte(1);w.Byte(0);w.Byte(coop16Gen[1]);w.Text("Other");w.U16(0);
                var r=new Net16Reader().Set(w.Data,0,w.Length);
                Name132Request(1,r);
                Coop16Check(!r.Ok&&coop16.Peers[0].Name=="Sky","name132 cannot rename another seat");
            }
            yield return Coop16Stage(1,20);
            Coop16Open();yield return Settle(4);
            Name132Ask(Name132Action.Rename);yield return Settle(4);
            name132Field.value=guest?"O'Neil-7":"River";
            Name132Continue();
            yield return Coop16Until(()=>coop16==session&&coop16.Peers[0].Name=="River"&&coop16Guests[1].name=="O'Neil-7",12);
            yield return null;
            Coop16Check(coop16Waited&&coop16On&&name132Rows[0]=="River"&&name132Rows[1]=="O'Neil-7",
                "name132 both renames reach the list without reconnecting",name132Rows[0]+" / "+name132Rows[1]);
            yield return Coop16Stage(2,20);
            yield return Coop16Wait(1);
        }

        bool name132Finished;
        IEnumerator Name132Click(Mouse mouse,string id){
            var at=I4ScreenPoint(id);
            foreach(bool down in new[]{false,true,false}){
                InputSystem.QueueStateEvent(mouse,new MouseState{position=at}.WithButton(MouseButton.Left,down));
                yield return Coop16Wait(.1f);
            }
            yield return Settle(3);
        }
        IEnumerator Name132Probe(){
            yield return Settle(30);
            var host=Pad16.Host;
            host.pad16ProbeStarted=host.pad16Probe=true;
            host.pad16Virtual=InputSystem.AddDevice<Gamepad>();
            var mouse=InputSystem.AddDevice<Mouse>();
            var keyboard=InputSystem.AddDevice<Keyboard>();
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            try{
                host.pad16UsingPad=false;
                coop16MyName="Sky";coop16JoinAddress="";
                Coop16Open();yield return Settle(6);
                yield return Name132Click(mouse,"host");
                var selection=name132Field.textSelection;
                Coop16Check(name132Action==Name132Action.Host&&coop16==null&&name132Field.value=="Sky"&&
                    Math.Abs(selection.cursorIndex-selection.selectIndex)==3,"name132 selected before hosting");
                yield return Gfx15Picture("name132-mouse");
                foreach(string bad in new[]{"","Q","01234567890123456"," A","A ","A_","<b>"}){
                    name132Field.value=bad;
                    yield return Name132Click(mouse,"name132-continue");
                    Coop16Check(name132Action==Name132Action.Host&&coop16==null&&name132Rule.ClassListContains("invalid"),
                        "name132 rejected before connecting",bad);
                }
                yield return Gfx15Picture("name132-error");
                yield return Name132Click(mouse,"name132-back");
                Coop16Check(name132Action==Name132Action.None&&coop16==null&&coop16MyName=="Sky","name132 Back discards edits");
                yield return Name132Click(mouse,"join");
                Coop16Check(name132Action==Name132Action.Join&&name132Field.value=="Sky"&&coop16==null,"name132 address waits");
                // An empty address stops before any socket opens.
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Actions.Legacy(Cmd.Select)));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return Settle(4);
                Coop16Check(name132Action==Name132Action.None&&coop16Why.StartsWith("Type an address"),"name132 Enter continues");
                host.pad16UsingPad=true;
                Name132Ask(Name132Action.Join);yield return Settle(5);
                yield return Gfx15Picture("name132-pad");
                yield return PadPress47(GamepadButton.South);yield return Settle(4);
                Coop16Check(name132Action==Name132Action.None&&coop16==null,"name132 one pad press continues");
                Name132Ask(Name132Action.Join);yield return Settle(4);
                yield return PadPress47(GamepadButton.West);yield return Settle(4);
                Coop16Check(I5aKeyboardOpen,"name132 pad keyboard");
                yield return PadPress47(GamepadButton.South);
                yield return PadPress47(GamepadButton.DpadRight);
                yield return PadPress47(GamepadButton.South);
                Coop16Check(name132Field.value=="AB","name132 replaces selection and moves",name132Field.value);
                yield return Gfx15Picture("name132-keys");
                yield return PadPress47(GamepadButton.East);
                Coop16Check(name132Field.value=="A","name132 pad delete");
                yield return PadPress47(GamepadButton.South);
                yield return PadPress47(GamepadButton.DpadUp);
                yield return PadPress47(GamepadButton.South);
                Coop16Check(!I5aKeyboardOpen&&name132Field.value=="AB"&&name132Action==Name132Action.Join,
                    "name132 finish pad entry",$"open={I5aKeyboardOpen} text={name132Field.value} action={name132Action}");
                yield return PadPress47(GamepadButton.East);
                Coop16Check(name132Action==Name132Action.None&&page==Coop16PageId,"name132 pad Back returns to lobby");
                Name132Ask(Name132Action.Join);yield return Settle(4);
                yield return PadPress47(GamepadButton.West);
                Coop16Check(I5aKeyboardOpen,"name132 reopen for Done shortcut");
                yield return PadPress47(GamepadButton.West);
                Coop16Check(!I5aKeyboardOpen&&name132Action==Name132Action.Join,"name132 edit and Done shortcut");
                yield return PadPress47(GamepadButton.East);
                Coop16Check(Name132Error("O'Neil-7 A")==null&&Name132Error("0123456789abcdef")==null&&Name132Error("Jo")==null,
                    "name132 punctuation and length limits");
                // Supply a discovery result without opening a socket.
                var search=Coop16Session();
                search.Found.Add(new Net16Found{Address=new Net16Address(0x7f000001,47616),SameContent=true,Players=1});
                coop16JoinCode="ABC234";
                I5aJoinFound(0);yield return Settle(3);
                Coop16Check(name132Action==Name132Action.Join&&coop16==search&&coop16.State==Net16State.Off&&
                    coop16JoinAddress=="127.0.0.1:47616","name132 found game waits for confirmation");
                Name132Back();Coop16Stop();Coop16ClosePage(0);yield return Settle(3);
                coop16MyName="";
                yield return Name132Startup(Name132Action.Host,47617,"ABC234");yield return Settle(4);
                Coop16Check(name132Action==Name132Action.Host&&name132Code=="ABC234"&&name132Port==47617&&coop16==null&&
                    (name132Field.value==""||Switch30Name(traveler).StartsWith(name132Field.value)),
                    "name132 command-line host waits with traveler suggestion");
                Name132Back();Coop16ClosePage(0);yield return Settle(3);
                yield return Name132Startup(Name132Action.Join);yield return Settle(4);
                Coop16Check(name132Action==Name132Action.Join&&coop16==null,"name132 command-line guest waits");
                Name132Back();
                name132Finished=true;
            }finally{
                InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(host.pad16Virtual);host.pad16Virtual=null;host.pad16Probe=false;
                page=0;
            }
        }

        IEnumerator Coop16ProbeHost(){
            // Actors hurry, but not faster than the test can walk: at five times her pace nobody keeps up with the professor.
            missions13Haste=2;mute=true;
            if(Valley.Has("-rooms19Coop")){yield return Rooms19CoopHost();Coop16Done();yield break;}
            Coop16OnRoad(coop16Town,0);
            yield return Coop16Until(()=>coop16On&&coop16.Count==2&&coop16Guests[1].heard,240);
            Coop16Check(coop16Waited,"connect","players "+(coop16==null?0:coop16.Count));
            if(coop16OnlyIds=="fix135"){yield return Fix135Pair();Coop16Done();yield break;}
            if(coop16OnlyIds=="name132"){yield return Name132Pair();Coop16Done();yield break;}
            if(Valley.Has("-shelter28Coop")){yield return Shelter28CoopRun(true);Coop16Done();yield break;}
            if(Valley.Has("-bike29Coop")){yield return Bike29Coop();Coop16Done();yield break;}
            if(Valley.Has("-coop28All")||Valley.Has("-coop28Extra")){yield return Coop28Run();yield break;}
            if(!string.IsNullOrEmpty(coop16OnlyIds)){
                if(Coop16Plays("switch"))yield return Switch30GuestProbe();
                if(Coop16Plays("action30"))yield return Action30Host();
                yield return Coop16Stage(6);goto missions;
            }
            yield return Coop16Stage(1);
            yield return Coop16Move();
            yield return Coop16Windows();
            yield return Coop16Stage(2);
            // Sky and clock.
            ChangeWeather((weather+1)%conditions.Length);
            yield return Coop16Wait(3);
            {var w=Coop16Begin16(C16Probe);w.Byte(C16Sky);w.F32(Valley.Hour);w.Byte(weather);Coop16Send(w);}
            yield return Coop16Stage(3);
            // Traffic, with both standing in town, and what it costs.
            Coop16OnRoad(coop16Town,0);
            long sent=coop16.Peers[1].BytesOut,got=coop16.Peers[1].BytesIn;float began=Time.realtimeSinceStartup;
            yield return Coop16Wait(5);
            for(int n=0;n<20;n++){
                var w=Coop16Begin16(C16Probe);w.Byte(C16Traffic);w.I32(Coop16Stamp);
                int count=Mathf.Min(40,traffic.Count);w.Byte(count);
                for(int i=0;i<count;i++){var c=traffic[i];w.U16(c.uid&0xffff);w.F32(c.lane.x);w.F32(c.lane.y);}
                Coop16Send(w);
                yield return Coop16Wait(.25f);
            }
            float span=Time.realtimeSinceStartup-began;
            float down=(coop16.Peers[1].BytesOut-sent)/span/1000,up=(coop16.Peers[1].BytesIn-got)/span/1000;
            Coop16Check(down<60&&up<60,"bandwidth under 60 kB/s",$"to the guest {down:F1}, from the guest {up:F1} (probe messages included)");
            yield return Coop16Stage(4);
            yield return Coop16Stage(5);
            // Police: stand well away so that the pursuit is the guest's.
            Coop16OnRoad(coop16Guests[1].map+new Vector2(260,0),0);
            yield return Coop16Until(()=>coop16Guests[1].stars>0&&Street13PoliceWithin(coop16Guests[1].map,60),60);
            Coop16Check(coop16Waited,"police chase the guest","stars "+coop16Guests[1].stars);
            yield return Coop16Stage(6);
            missions:
            yield return Coop16Mission("professor",6);
            yield return Coop16Mission("overdue",8);
            if(!string.IsNullOrEmpty(coop16OnlyIds)){Coop16Done();yield break;}
            yield return Coop16Stage(10);
            // Race.
            Coop16OnRoad(Side15Host.Coop16Gate(0),0);
            Teleport(Side15Host.Coop16Gate(0),heading);
            yield return Coop16Wait(5);
            yield return Coop16Stage(11);
            bool began16=Side15Host.Coop16LineUp(this,0,false);
            yield return Coop16Wait(2);
            Coop16Check(began16&&coop16Guests[1].race==0,"race start","host "+began16+" guest race "+coop16Guests[1].race);
            yield return Coop16Stage(12);
            yield return Coop16Until(()=>coop16.Count==1,40);
            Coop16Check(coop16Waited,"guest leaves");
            yield return Coop16Until(()=>coop16.Count==2&&coop16Guests[1].heard,60);
            Coop16Check(coop16Waited,"guest rejoins");
            yield return Coop16Stage(13,60);
            yield return Coop16Wait(1);
            Coop16Stop();
            yield return Coop16Wait(4);
            Coop16Check(coop16==null&&!coop16On,"host ends the game");
            Coop16Done();
        }
        IEnumerator Coop16ProbeGuest(){
            missions13Haste=2;mute=true;
            if(Valley.Has("-rooms19Coop")){yield return Rooms19CoopGuest();Coop16Done();yield break;}
            if(Valley.Has("-shelter28Server"))shelter28JoinCash=StreetCash;
            string right=coop16JoinCode;
            yield return Coop16Wait(5);
            coop16JoinCode=(right.Length==6&&right[0]=='Z'?"Y":"Z")+right.Substring(1);
            // While the host is still loading nobody answers: that says nothing about the code.
            for(int attempt=0;attempt<12;attempt++){
                coop16Why="";Coop16JoinTyped();
                yield return Coop16Until(()=>coop16==null,20);
                if(coop16Why!=Coop16ReasonText(Net16Reason.NoAnswer))break;
                yield return Coop16Wait(3);
            }
            Coop16Check(coop16Waited&&!coop16On&&coop16Why==Coop16ReasonText(Net16Reason.WrongCode),"wrong code refused",coop16Why);
            coop16JoinCode=right;
            // The host may still be loading.
            for(int attempt=0;attempt<12&&!coop16On;attempt++){
                Coop16JoinTyped();
                yield return Coop16Until(()=>coop16On||coop16==null,20);
                if(!coop16On)yield return Coop16Wait(3);
            }
            yield return Coop16Until(()=>coop16On&&(coop16Guests[0].heard||Valley.Has("-shelter28Server")),20);
            Coop16Check(coop16Waited,"connect",coop16Why);
            if(!coop16On){Coop16Done();yield break;}
            if(coop16OnlyIds=="fix135"){yield return Fix135Pair();Coop16Done();yield break;}
            if(coop16OnlyIds=="name132"){yield return Name132Pair();Coop16Done();yield break;}
            if(Valley.Has("-shelter28Coop")){
                if(Valley.Has("-shelter28Server"))yield return Shelter28ServerRun();else yield return Shelter28CoopRun(false);
                Coop16Done();yield break;
            }
            if(Valley.Has("-bike29Coop")){yield return Bike29Coop();Coop16Done();yield break;}
            if(Valley.Has("-coop28All")||Valley.Has("-coop28Extra")){yield return Coop28Run();yield break;}
            if(!string.IsNullOrEmpty(coop16OnlyIds)){
                if(Coop16Plays("switch"))yield return Switch30GuestProbe();
                if(Coop16Plays("action30"))yield return Action30Guest();
                yield return Coop16Stage(6);goto missions;
            }
            yield return Coop16Stage(1);
            yield return Coop16Move();
            yield return Coop16Windows();
            yield return Coop16Stage(2);
            yield return Coop16Until(()=>coop16SkyWeather>=0,30);
            yield return Coop16Wait(1);
            Coop16Check(coop16Waited&&weather==coop16SkyWeather&&Mathf.Abs(Mathf.DeltaAngle(Valley.Hour*15,coop16SkyHour*15))<1.5f,
                "same clock and weather",$"hour {Valley.Hour:F2}/{coop16SkyHour:F2} weather {weather}/{coop16SkyWeather}");
            yield return Coop16Stage(3);
            Coop16OnRoad(coop16Town,9);
            coop16CarsSeen=coop16CarsClose=0;coop16CarError=0;
            yield return Coop16Stage(4);
            Coop16Check(coop16CarsSeen>10&&coop16CarsClose>=coop16CarsSeen*.95f,"same traffic cars within 1.5 m",$"{coop16CarsClose}/{coop16CarsSeen} worst {coop16CarError:F2}");
            yield return Coop16Punch();
            yield return Coop16Stage(5);
            yield return Coop16Chase();
            yield return Coop16Stage(6);
            missions:
            yield return Coop16Mission("professor",6);
            yield return Coop16Mission("overdue",8);
            if(!string.IsNullOrEmpty(coop16OnlyIds)){Coop16Done();yield break;}
            yield return Coop16Stage(10);
            Coop16OnRoad(Side15Host.Coop16Gate(0),0);
            Teleport(Side15Host.Coop16Gate(0)+Direction(heading+Mathf.PI*.5f)*3,heading);
            yield return Coop16Wait(5);
            yield return Coop16Stage(11);
            yield return Coop16Until(()=>Side15Host.Coop16Race(out _)==0,10);
            Coop16Check(coop16Waited,"race start reaches the guest");
            yield return Coop16Stage(12);
            // Leave and come back.
            Coop16Stop();
            yield return Coop16Wait(5);
            Coop16Check(!coop16On&&!coop16Client,"leave");
            coop16PeerStage=-1;
            Coop16JoinTyped();
            yield return Coop16Until(()=>coop16On&&coop16Guests[0].heard,30);
            Coop16Check(coop16Waited,"rejoin",coop16Why);
            Missions13StepOut();
            Coop16Check(Coop16OpenShop(),"shop window open as the host leaves");
            Coop16Reached(13);
            yield return Coop16Until(()=>coop16==null,60);
            Coop16Check(!window16&&!cleanFrame,"a window closes when the session ends");
            yield return Coop16Wait(4);
            Coop16Check(coop16Waited&&!coop16On&&!coop16Client&&traffic.Count>0&&!Coop16Riding,"host left, back in single player","cars "+traffic.Count);
            Coop16Done();
        }
        IEnumerator Coop16Punch(){
            // Punch somebody.
            Missions13StepOut();
            Folk victim=null;
            for(int attempt=0;attempt<30&&victim==null;attempt++){
                float best=80*80;
                foreach(var f in folks){
                    if(!f.alive||f.rag!=null||f.state==FolkState.Sitting||Guns27Dead(f)||(f.wear&Child22)!=0||Factions28Member(f))continue;
                    float d=(f.map-player).sqrMagnitude;
                    if(d<best){best=d;victim=f;}
                }
                if(victim==null)yield return Coop16Wait(1);
            }
            if(victim!=null){
                int id=victim.id&0xffff;
                for(int swing=0;swing<6&&victim.rag==null;swing++){
                    var dir=Direction(victim.heading);
                    player=lastPose=victim.map-dir*.8f;
                    heading=bodyAngle=Heading(dir);
                    yield return Coop16Wait(.3f);
                    bodyAngle=heading=Heading(victim.map-player);
                    yield return Missions13Press(Key.Z);
                    yield return Coop16Wait(.6f);
                }
                Coop16Check(victim.rag!=null,"punched person falls here",victim.rag!=null?"":
                    $"walking {walking} limp {Move10Limp} busy {Move10Busy} metres {(victim.map-player).magnitude:F1} alive {victim.alive} stars {street13Stars} health {street13Health:F0}");
                coop16Fell=-1;
                var w=Coop16Begin16(C16Probe);w.Byte(C16Punched);w.U16(id);Coop16Send(w);
                yield return Coop16Until(()=>coop16Fell>=0,15);
                Coop16Check(coop16Fell==1,"both see it fall");
            }else Coop16Check(false,"both see it fall","nobody to punch");
        }
        IEnumerator Coop16Chase(){
            StreetSetStars(0);
            yield return Coop16Wait(2);
            Street13Crime(1,2);
            yield return Coop16Until(()=>street13Stars>0&&Street13PoliceWithin(player,60),60);
            Coop16Check(coop16Waited,"chased by police","stars "+street13Stars);
            StreetSetStars(0);
        }

        // Two guests of a dedicated server. 1 starts things and answers; 2 watches, leaves and rejoins.
        IEnumerator Coop16ProbeDuo(){
            missions13Haste=2;mute=true;
            bool one=coop16Duo==1;
            string right=coop16JoinCode;
            yield return Coop16Wait(5);
            if(one){
                coop16JoinCode=(right.Length==6&&right[0]=='Z'?"Y":"Z")+right.Substring(1);
                coop16Why="";Coop16JoinTyped();
                yield return Coop16Until(()=>coop16==null,20);
                Coop16Check(coop16Waited&&!coop16On&&coop16Why==Coop16ReasonText(Net16Reason.WrongCode),"wrong code refused",coop16Why);
                coop16JoinCode=right;
            }
            for(int attempt=0;attempt<20&&!coop16On;attempt++){
                Coop16JoinTyped();
                yield return Coop16Until(()=>coop16On||coop16==null,20);
                if(!coop16On)yield return Coop16Wait(3);
            }
            yield return Coop16Until(()=>coop16On&&Coop16Other()>0,240);
            Coop16Check(coop16Waited,"two guests on the server see each other","me "+Coop16Me+" other "+(coop16On?Coop16Other():0));
            if(!coop16On){Coop16Done();yield break;}
            yield return Coop16Stage(1);
            Coop16TeleportCheck();
            Coop16Check(!coop16Guests[0].here,"the server is not a player");
            Coop16OnRoad(coop16Town,one?0:12);
            yield return Coop16Move();
            yield return Coop16Stage(2);
            if(one){
                yield return Coop16Wait(1);
                var w=Coop16Begin16(C16Probe);w.Byte(C16Sky);w.F32(Valley.Hour);w.Byte(weather);Coop16Send(w);
            }else{
                yield return Coop16Until(()=>coop16SkyWeather>=0,30);
                Coop16Check(coop16Waited&&weather==coop16SkyWeather&&Mathf.Abs(Mathf.DeltaAngle(Valley.Hour*15,coop16SkyHour*15))<1.5f,
                    "same clock and weather",$"hour {Valley.Hour:F2}/{coop16SkyHour:F2} weather {weather}/{coop16SkyWeather}");
            }
            yield return Coop16Stage(3);
            Coop16OnRoad(coop16Town,one?0:9);
            coop16CarsSeen=coop16CarsClose=0;coop16CarError=0;
            yield return Coop16Wait(8);
            long sent=coop16.Peers[0].BytesOut,got=coop16.Peers[0].BytesIn;float began=Time.realtimeSinceStartup;
            for(int n=0;n<20;n++){
                if(one){
                    double t=coop16CarStamp*.001;
                    var w=Coop16Begin16(C16Probe);w.Byte(C16Traffic);w.I32(coop16CarStamp);
                    int countAt=w.Length,count=0;w.Byte(0);
                    for(int i=0;i<coop16CarCount&&count<40;i++){
                        if(!coop16CarTracks.TryGetValue(coop16Cars[i].uid,out var track)||!track.At(t,out var q))continue;
                        w.U16(coop16Cars[i].uid);w.F32(q.x);w.F32(q.z);count++;
                    }
                    w.Data[countAt]=(byte)count;Coop16Send(w);
                }
                yield return Coop16Wait(.5f);
            }
            float span=Time.realtimeSinceStartup-began;
            float down=(coop16.Peers[0].BytesIn-got)/span/1000,up=(coop16.Peers[0].BytesOut-sent)/span/1000;
            Coop16Check(down<60&&up<60,"bandwidth under 60 kB/s",$"from the server {down:F1}, to the server {up:F1}");
            yield return Coop16Stage(4);
            if(one)Coop16Check(traffic.Count>5,"the server's traffic is here","cars "+traffic.Count);
            else Coop16Check(coop16CarsSeen>10&&coop16CarsClose>=coop16CarsSeen*.95f,"same traffic cars within 1.5 m",$"{coop16CarsClose}/{coop16CarsSeen} worst {coop16CarError:F2}");
            if(one)yield return Coop16Punch();
            yield return Coop16Stage(5);
            if(one){
                yield return Coop16Chase();
            }else{
                // Stage six means the other guest finished the chase check.
                int peak=street13Stars;
                var suspect=coop16Guests[Coop16Other()];
                float gap=Vector2.Distance(player,suspect.map);
                yield return Coop16Until(()=>{
                    peak=Math.Max(peak,street13Stars);
                    return coop16PeerStage>=6;
                },75);
                Coop16Check(coop16Waited&&peak==0&&gap<100,"nearby bystander stays clean",$"peak stars {peak} gap {gap:F1} m");
            }
            yield return Coop16Stage(6);
            yield return Coop16Mission("professor",6);
            yield return Coop16Mission("overdue",8);
            yield return Coop16Stage(10);
            Coop16OnRoad(Side15Host.Coop16Gate(0),0);
            Teleport(Side15Host.Coop16Gate(0)+Direction(heading+Mathf.PI*.5f)*(one?0:3),heading);
            yield return Coop16Wait(5);
            yield return Coop16Stage(11);
            if(one){
                bool lined=Side15Host.Coop16LineUp(this,0,false);
                yield return Coop16Wait(2);
                Coop16Check(lined&&coop16Guests[Coop16Other()].race==0,"race start","mine "+lined+" the other's race "+coop16Guests[Coop16Other()].race);
            }else{
                yield return Coop16Until(()=>Side15Host.Coop16Race(out _)==0,10);
                Coop16Check(coop16Waited,"race start reaches the other");
            }
            yield return Coop16Stage(12);
            if(one){
                yield return Coop16Until(()=>Coop16Other()==0,40);
                Coop16Check(coop16Waited,"the other leaves");
                yield return Coop16Until(()=>Coop16Other()>0,60);
                Coop16Check(coop16Waited,"the other rejoins");
            }else{
                Coop16Stop();
                yield return Coop16Wait(5);
                Coop16Check(!coop16On&&!coop16Client,"leave");
                coop16PeerStage=-1;
                Coop16JoinTyped();
                yield return Coop16Until(()=>coop16On&&Coop16Other()>0,30);
                Coop16Check(coop16Waited,"rejoin",coop16Why);
            }
            yield return Coop16Stage(13,60);
            Debug.Log("AMHERST coop16 waiting for the server to stop");
            yield return Coop16Until(()=>coop16==null,120);
            yield return Coop16Wait(4);
            Coop16Check(coop16Waited&&!coop16On&&!coop16Client&&traffic.Count>0,"server gone, back in single player","cars "+traffic.Count+" "+coop16Why);
            Coop16Done();
        }
        bool Coop29ProbeSelected=>Valley.Has("-dentPair234")||Valley.Has("-weight134Pair")||Valley.Has("-talk132Coop")||Valley.Has("-coop16Probe")&&Valley.Has("-summon124Probe")||PairRoad84Selected||Valley.Has("-town84Probe")||Valley.Has("-friends85Probe")||Valley.Has("-coop29Base")||Valley.Has("-shotsCoop")||Valley.Has("-lawCoop")||
            Valley.Has("-seenCoop")||Valley.Has("-sceneCoop")||Valley.Has("-guns30Coop")||Valley.Has("-events128Coop");
        int Coop29Expected=>coop16ServerOn||coop16Duo>0||Valley.Has("-coop29Trio")?3:2;
        bool Coop29Lead=>!coop16ServerOn&&(Missions13Value("-coop16Lead")=="guest"?
            (coop16Duo>0?coop16Duo==2:Coop16Me==1):(coop16Duo>0?coop16Duo==1:!coop16Client));
        int coop29Faults;
        void Coop29Log(string line,string trace,LogType type){
            if(type==LogType.Exception||line.Contains("Connection lost")||line.Contains("PROBE FAIL"))coop29Faults++;
        }
        bool Coop29Connected(){
            if(!coop16On)return false;
            int count=1;
            if(coop16Duo>0)count++; // the server never has a player track
            for(int i=0;i<coop16Guests.Length;i++)if(i!=Coop16Me&&coop16Guests[i].here&&coop16Guests[i].heard)count++;
            return count>=Coop29Expected;
        }
        IEnumerator Coop29Connect(){
            for(int i=0;i<12&&!coop16On;i++){
                if(coop16==null)Coop16JoinTyped();
                yield return Coop16Until(()=>coop16On||coop16==null,25);
                if(!coop16On)yield return Coop16Wait(2);
            }
        }
        IEnumerator Coop29ProbeRun(){
            mute=true;
            if(Valley.Has("-friends85Probe"))StartCoroutine(Deadline85());
            Application.logMessageReceived+=Coop29Log;
            if(Valley.Has("-coop16Join")){
                if(Valley.Has("-friends85Probe"))use72=true;
                yield return Coop29Connect();
                if(Valley.Has("-friends85Probe")&&coop16On)yield return Arrival85("arrival");
            }
            yield return Coop16Until(Coop29Connected,240);
            Coop16Check(coop16Waited,"all peers connected","seat "+Coop16Me);
            if(!coop16Waited){Coop16Done();yield break;}
            if(Valley.Has("-friends85Probe")){yield return FriendsProbe85();yield break;}
            bool lead=Coop29Lead;
            Debug.Log($"AMHERST coop29 seat {Coop16Me} lead {lead}");
            yield return Coop16Stage(1);
            if(!coop16On){Coop16Check(false,"connected at start");Coop16Done();yield break;}
            if(Valley.Has("-weight134Pair")){yield return Weight134Pair(lead);Coop16Done();yield break;}
            if(Valley.Has("-dentPair234")){yield return DentPair234(lead);Coop16Done();yield break;}
            if(talk132Probe){yield return Talk132Run();Coop16Done();yield break;}
            if(events128Peer!=null){yield return Events128Pair();Coop16Done();yield break;}
            var bytes=new long[Net16Session.MaxPeers];
            for(int i=1;i<bytes.Length;i++)bytes[i]=coop16.Peers[i].BytesOut;
            double start=Coop16Now;float played=Time.time;
            if(Valley.Has("-summon124Probe")){yield return Summon124Pair(lead);Coop16Done();yield break;}
            if(PairRoad84Selected){yield return PairRoad84(lead);Coop16Done();yield break;}
            if(Valley.Has("-town84Probe")){yield return PairTown84(lead);Coop16Done();yield break;}
            if(Valley.Has("-coop29Base")){coop29Part=1;yield return Coop29BaseProbe(lead);}
            // Its own short run: two players, and no leaving and joining again after it.
            if(Valley.Has("-guns30Coop")){yield return Guns30CoopProbe();yield break;}
            if(Valley.Has("-shotsCoop")){coop29Part=2;yield return Coop29ShotsProbe(lead);}
            if(Valley.Has("-lawCoop")){coop29Part=3;yield return Coop29LawProbe(lead);}
            if(Valley.Has("-seenCoop")){coop29Part=4;yield return Coop29SeenProbe(lead);}
            if(Valley.Has("-sceneCoop")){coop29Part=5;yield return Coop29SceneProbe(lead);}
            coop29Part=6;
            Debug.Log($"AMHERST coop29 the game ran at {(Time.time-played)/(Coop16Now-start):F2} of real time");
            yield return Coop16Stage(230,480);
            // Include the whole scenario and at least ten seconds of play.
            yield return Coop16Wait(10);
            if(!coop16On){Coop16Check(false,"still connected");Coop16Done();yield break;}
            if(Coop29Host)for(int i=1;i<bytes.Length;i++){
                var peer=coop16.Peers[i];if(!peer.Live)continue;
                double rate=(peer.BytesOut-bytes[i])/(Coop16Now-start);
                Coop16Check(rate>0&&rate<60000,"bytes/s to seat "+i,rate.ToString("F0"));
            }
            yield return Coop16Stage(231);
            // One guest leaves. Verify the same player returns through the normal
            // late-join path, including the roster and a fresh world snapshot.
            bool leaving=coop16Client&&(coop16Duo==0?Coop16Me==1:coop16Duo==2);
            if(leaving){
                yield return Coop16Wait(1);
                Coop16Stop();yield return Coop16Wait(1);
                Coop16Check(Coop29Empty(),"clean local session after leaving");
                yield return Coop16Wait(4);
                coop16PeerStage=-1;
                // As if this guest had left while two people were on the phone about them.
                heat132Caller=701;heat132Other=702;heat132Late=true;
                yield return Coop29Connect();
                yield return Coop16Until(()=>Coop29Connected()&&coop16CarsHeard&&coop16FolkHeard,45);
                Coop16Check(coop16Waited,"late join sees players, traffic and crowd");
                Coop16Check(coop16FolkHeard&&coop16PoliceStamp<0&&heat132Caller==-1&&heat132Other==-1,
                    "no caller of the last session with the first crowd",$"{heat132Caller} {heat132Other} police {coop16PoliceStamp}");
                heat132Late=false;
            }else{
                yield return Coop16Until(()=>!Coop29Connected(),25);
                Coop16Check(coop16Waited,"guest left during play");
                if(Coop29Host){
                    for(int i=1;i<coop16Guests.Length;i++)if(!coop16Guests[i].here){
                        bool clean=coop29Records[i].street13Stars==0;
                        foreach(var a in coop29Answers)if(a.answer&&a.seat==i)clean=false;
                        foreach(var p in street13People)if(p.mode!=0&&p.foe==i)clean=false;
                        Coop16Check(clean,"released seat "+i);
                    }
                }
                yield return Coop16Until(Coop29Connected,80);
                Coop16Check(coop16Waited,"guest rejoined");
            }
            if(!coop16On){Coop16Check(false,"connected after rejoin");Coop16Done();yield break;}
            yield return Coop16Stage(232,60);
            if(Coop29Host){
                coop16Guests[1].stars=2;coop16Heat[1]=2;
                yield return Coop16Until(()=>coop16Chasing,10);
                Coop16Check(coop16Waited,"stop during a pursuit");
                yield return Coop16Wait(2);
                if(coop16ServerOn)Coop16ServerShutdown();else Coop16Stop();
            }else yield return Coop16Until(()=>!coop16On,30);
            yield return Coop16Wait(1);
            Coop16Check(!coop16On&&Coop29Empty(),"clean after host stop");
            Coop16Check(coop29Dropped==0,"relay drops",coop29Dropped.ToString());
            Application.logMessageReceived-=Coop29Log;
            Coop16Check(coop29Faults==0,"no exception, lost connection or failed probe",coop29Faults.ToString());
            Coop16Done();
        }
        bool Coop29Empty(){
            if(coop29Away||coop29Quiet||coop16PoliceFor!=-1||coop16Chasing)return false;
            foreach(var r in coop29Records)if(r.street13Stars!=0||r.street13Heat!=0||r.heat21Circle||r.call0.on||r.call1.on)return false;
            foreach(var p in coop29Pending)if(p.open)return false;
            foreach(var a in coop29Answers)if(a.answer)return false;
            foreach(var g in coop29Grants)if(g.request.sub!=0)return false;
            foreach(var f in street13People)if(f.mode!=0&&f.foe>0)return false;
            foreach(var c in street13Cops)if(c!=null&&c.on&&street13Stars==0)return false;
            return true;
        }
        IEnumerator Coop29BaseProbe(bool lead){
            if(!coop16ServerOn)Coop16OnRoad(coop16Town,Coop16Me*9);
            yield return Coop16Wait(4);
            yield return Coop16Stage(2);
            if(lead){
                int callbacks=0,grants=0;double began=Coop16Now;
                Coop29Ask(7,254,1,player,0,(ok,n)=>{callbacks++;if(ok)grants=n;});
                // Deliberate duplicate, including on the host's loopback path.
                var q=new Coop29Request{seat=Coop16Me,seq=coop29Seq[7],serial=coop29Serial,sub=7,kind=254,index=1,x=player.x,y=player.y};
                if(Coop29Host)Coop29Decide(q);
                else{var w=Coop16Begin16(C29Ask);q.Write(w);Coop16Send(w);}
                yield return Coop16Wait(2.1f);
                if(coop29Pending[7].open){
                    Coop16Check(!Coop29Waiting(7),"prompt back at two seconds");
                    Coop29Ask(7,254,1,player,0,null);
                    Coop16Check(coop29Seq[7]==q.seq,"unchanged retry sequence");
                }
                yield return Coop16Until(()=>callbacks>0,25);
                Coop16Check(callbacks==1&&grants==1,"one yes applied once",$"callbacks {callbacks} elapsed {Coop16Now-began:F1}");
            }
            yield return Coop16Stage(3);
            if(Coop29Host)Coop16Check(coop29GrantsTest==1,"one grant at authority",coop29GrantsTest.ToString());
            if(coop16ServerOn){
                var nobody=Coop29As(0);
                Coop16Check(!nobody.active&&coop16PoliceFor<0&&Coop29Safe(0)&&
                    !Coop29Where(5,0,Coop16Stamp,out _,out _)&&coop29Records[0].street13Alert==0,
                    "dedicated seat zero is not a player");
                Coop29Back(nobody);
                Coop16Check(Coop29Actor<0&&Street13Record(0,folks[0])<0,"no fighter outside guest shoes");
                yield return Coop29Falls();
            }
            if(coop16Duo>0||coop16ServerOn){yield return Coop16Stage(4,180);yield break;}
            int arrests=street13Arrests;
            if(Coop16Me==1){
                yield return Missions13Press(Key.F);
                Coop16Check(Feet13,"target on foot");
            }else if(Coop29Host){
                walking=true;TriumphParkAt(player,heading);TriumphMount();
            }
            yield return Coop16Stage(4);
            if(Coop29Host){
                yield return Coop16Until(()=>(coop16Guests[1].flags&F16Walking)!=0,15);
                Coop16Check(coop16Waited&&TriumphRiding&&!Guns27Out,"host mounted, guest walking");
                coop16Guests[1].stars=2;coop16Heat[1]=2;
                var kept=Coop29As(1);
                try{Coop16Check(Feet13&&!TriumphRiding&&!Guns27Out&&street13Stars==2,"guest shoes");}
                finally{Coop29Back(kept);}
                Coop16Check(TriumphRiding,"restored host");
            }
            if(Coop16Me==1){
                yield return Coop16Until(()=>street13Arrests>arrests,60);
                Coop16Check(coop16Waited,"arrest within 60 seconds");
                yield return Coop16Wait(5);
                Teleport(coop16Town,0);
            }
            yield return Coop16Stage(5,100);
            if(Coop29Host){
                TriumphAbandon();
                yield return Coop16Wait(4);
                var at=coop16Guests[1].map;
                Teleport(at-Vector2.right*200,0);
                yield return Coop16Wait(8);
                yield return Coop29Travel(at,false);
                if(!live14)Coop16Check(false,"phone active");
                else{
                    yield return Stand14("coop29 skip",at-Vector2.right*200,false);
                    // Skip14 stops 85 m short of the pin on the road.
                    pin=data.Pin(at+Vector2.right*335,"coop29 skip");Navigate(PinId);
                    yield return Ask14(0);
                    yield return Coop16Until(()=>ride14.state==Ride14.Waiting||ride14.state==Ride14.Failed,260);
                    if(ride14.state==Ride14.Waiting){
                        yield return GetIn14();yield return Coop16Until(()=>!pending14&&s14>30,40);
                        yield return Coop29Travel(at,true);
                    }else Coop16Check(false,"phone ride arrived");
                }
            }
            yield return Coop16Stage(6,420);
        }
        IEnumerator Coop29Travel(Vector2 at,bool phone){
            var cars=new System.Collections.Generic.HashSet<int>();
            var people=new System.Collections.Generic.HashSet<int>();
            foreach(var c in traffic)if(!c.ride14&&(c.lane-at).sqrMagnitude<80*80)cars.Add(c.uid);
            foreach(var f in folks)if(f.alive&&!Factions28Member(f)&&(f.map-at).sqrMagnitude<80*80)people.Add(f.id);
            if(phone){
                int skips=skips14;
                StartCoroutine(Skip14());
                yield return Coop16Until(()=>skips14>skips||!skipping14,40);
                Coop16Check(skips14>skips,"phone skip completed");
            }else{pin=data.Pin(at+Vector2.right*250,"coop29");Jump(PinId);}
            yield return Coop16Wait(1);
            int keptCars=0,keptPeople=0;
            foreach(var c in traffic)if(cars.Contains(c.uid))keptCars++;
            foreach(var f in folks)if(f.alive&&people.Contains(f.id))keptPeople++;
            Coop16Check(cars.Count>0&&people.Count>0&&keptCars*5>=cars.Count*4&&keptPeople*5>=people.Count*4,
                phone?"phone skip keeps street":"map GO keeps street",
                $"{keptCars}/{cars.Count} cars and {keptPeople}/{people.Count} people");
            // Check beyond the old two-second grace period. Cars can drive
            // away and people can walk on, so count the street, not old ids.
            yield return Coop16Wait(4);
            int nearCars=0,nearPeople=0;
            foreach(var c in traffic)if(!c.ride14&&(c.lane-at).sqrMagnitude<Coop16CarReach*Coop16CarReach)nearCars++;
            foreach(var f in folks)if(f.alive&&!Factions28Member(f)&&(f.map-at).sqrMagnitude<Coop16FolkReach*Coop16FolkReach)nearPeople++;
            Coop16Check(nearCars>0&&nearPeople>0,phone?"phone street after 5s":"map street after 5s",
                $"{nearCars} cars and {nearPeople} people");
        }
        bool coop29TestMissingRig;
        IEnumerator Coop29Falls(){
            int physical=0,timed=0;
            var victims=new Folk[10];var ids=new int[10];var stood=new bool[10];
            int up=0;
            if(!folkReady){Coop16Check(false,"server pedestrian pool");yield break;}
            for(int n=0;n<10;n++){
                int slot=FolkSlot();
                if(slot<0){Coop16Check(false,"free pedestrian slot");yield break;}
                var f=FolkMake(slot,player+new Vector2(5+n,5),0);
                victims[n]=f;ids[n]=f.id;
                bool fell=Rag10Hit(slot,new Vector3(1,.8f,0),3);
                if(f.rag!=null)physical++;else if(f.coop29Down>0)timed++;
                Coop16Check(fell&&(f.rag!=null||f.coop29Down>0),"server fall "+n,f.rag!=null?"rig":"clock");
                float next=Valley.Time+(n==9?18:8);
                while(Valley.Time<next){
                    for(int i=0;i<=n;i++){
                        var v=victims[i];
                        if(!stood[i]&&v.id==ids[i]&&v.alive&&v.rag==null&&v.coop29Down==0&&v.hurt){
                            stood[i]=true;up++;
                        }
                    }
                    yield return null;
                }
            }
            Coop16Check(up==10,"ten stand again",$"{up}/10, rigs {physical}, clock {timed}");
            // Exercise the unavailable-rig branch even when all ten dolls worked.
            int spare=FolkSlot();
            if(spare>=0){
                var test=FolkMake(spare,player+new Vector2(-6,5),0);
                int id=test.id;var at=test.map;float began=Valley.Time;
                coop29TestMissingRig=true;
                try{Rag10Hit(spare,Vector3.right,3);}
                finally{coop29TestMissingRig=false;}
                bool down=test.rag==null&&test.coop29Down==6;
                yield return Coop16Until(()=>test.coop29Down<=0,20);
                float elapsed=Valley.Time-began;
                Coop16Check(down&&test.alive&&test.id==id&&test.hurt&&(test.map-at).sqrMagnitude<.01f&&
                    elapsed>=5.92f&&elapsed<6.15f,"missing rig stands in place after six seconds",elapsed.ToString("F2"));
            }else Coop16Check(false,"slot for timed fall");
            var s=Crash8Spawn(0,data.World(player+Vector2.right*12),Quaternion.identity,Vector3.forward*5);
            if(s==null){Coop16Check(false,"loose car available");yield break;}
            var start=s.body.position;
            yield return Coop16Until(()=>!s.active||s.still>.8f,20);
            Coop16Check(s.active&&s.still>.8f&&(s.body.position-start).sqrMagnitude>1,"hit car moves then rests");
        }

        void Coop16Done(){
            Debug.Log($"AMHERST coop16 probe done: {coop16Fails} failed");
            Application.Quit(coop16Fails==0?0:3);
        }

        // ------------------------------------------------------------ every activity, and the awkward moments
        int coop28Stage=100,coop28Done,coop28Tried;
        IEnumerator Coop28Both(){yield return Coop16Stage(++coop28Stage,2000);}
        IEnumerator Coop28Run(){
            // The single player's mission driver plays here: players have the new walk.
            move10Known=true;move10On=true;
            missions13Haste=1;   // as alone: hurrying, a tail walks away from the test's walker
            if(Valley.Has("-coop28Extra"))yield return Coop28Extra();
            else{
                int at=0;
                for(int i=0;i<missions13Book.Activities.Length;i++){
                    var id=missions13Book.Activities[i].Id;
                    if(!Missions13Offered(i))continue;
                    bool guest=at++%2==1;                 // counted over all, so a short run keeps its leader
                    if(!Coop16Plays(id))continue;
                    yield return Coop28Play(id,id!="railtrail"&&(id=="change_job"||guest));
                }
                Debug.Log($"AMHERST coop28 finished {coop28Done} of {coop28Tried}");
            }
            yield return Coop28Both();
            // The guest goes first, so that neither is left calling into nothing.
            if(coop16Client){yield return Coop16Wait(1);Coop16Stop();}
            else yield return Coop16Until(()=>coop16.Count==1,30);
            Coop16Done();
        }
        // Out of the leader's way: parked, on foot.
        void Coop28Aside(){
            Coop16OnRoad(coop16Town+new Vector2(0,coop16Client?430:400),0);
            Missions13StepOut();
        }
        // The host makes the activity possible: nothing running, what it waits for marked done, weather that offers it.
        void Coop28Ready(int at){
            var e=missions13;
            if(e.State!=A13.State.Idle){e.Quit();Missions13Drain();}
            Missions13Unlock(at);e.Times[at]=0;          // unlocking another may have marked this one done
            int sky=missions13Book.Activities[at].OfferWeather;
            if((sky>>weather&1)==0)for(int w=0;w<4;w++)if((sky>>w&1)!=0){ChangeWeather(w);break;}
        }
        // The steps of the running activity, with the game's keys, until it is over or 'until' says so.
        IEnumerator Coop28Steps(string id,Func<bool> until=null){
            var e=missions13;float end=Time.realtimeSinceStartup+1500;   // the long drives take the test's driver over ten minutes
            missions13ProbeId=id;missions13ProbeStep=-1;
            bool retried=false;
            while(e.State!=A13.State.Idle&&Time.realtimeSinceStartup<end&&(until==null||!until())){
                if(e.State==A13.State.Stopped){
                    Debug.Log($"AMHERST coop28 {id} lost at step {e.StepIndex} {e.Now.Steps[e.StepIndex].Id}: {e.Why}");
                    if(retried)break;
                    retried=true;
                    // "1  Again", as whoever leads.
                    yield return Missions13Press(Key.Digit1);
                    yield return Coop16Until(()=>e.State!=A13.State.Stopped,15);
                    missions13ProbeStep=-1;
                    continue;
                }
                Missions13Stall(id);
                yield return Missions13Act13();
            }
            Missions13LetGo();
        }
        // After it is over: both know it, and each was paid once what is theirs.
        IEnumerator Coop28Result(string id,int at){
            var e=missions13;
            yield return Coop16Until(()=>e.State==A13.State.Idle&&missions13LastDone==at,30);
            bool done=coop16Waited;
            yield return Coop16Wait(1);
            Coop16Check(done,"done "+id,$"state {e.State} step {e.StepIndex} {e.Why}");
            if(done){
                int due=Skills16.MissionPay(e.Last.Cash,missions13Book.Activities[at]);
                Coop16Check(e.Last.Cash>0?missions13ProbePays==1&&missions13ProbePaid==due:missions13ProbePays==0,
                    "paid once "+id,$"wallet {missions13ProbePaid} in {missions13ProbePays}, due {due}");
                coop28Done++;
            }
        }
        IEnumerator Coop28Play(string id,bool guestLeads){
            var e=missions13;int at=missions13Book.Find(id);
            bool lead=guestLeads==coop16Client;
            coop28Tried++;
            Debug.Log($"AMHERST coop28 {id}: the {(guestLeads?"guest":"host")} leads");
            if(!coop16Client)Coop28Ready(at);
            missions13LastDone=-1;missions13ProbeId=id;missions13ProbePaid=missions13ProbePays=0;
            yield return Coop28Both();
            if(lead){
                yield return Coop16Wait(1);
                yield return Missions13Open(at);
                // Where two givers stand together the right card can come up late: "1" once more.
                yield return Missions13Wait(1.5f);
                if(e.State==A13.State.Idle&&missions13Offer==at)yield return Missions13Press(Key.Digit1);
                yield return Coop16Until(()=>e.State!=A13.State.Idle&&e.Now.Index==at,15);
                Coop16Check(coop16Waited,(guestLeads?"the guest":"the host")+" starts "+id,$"state {e.State} near {missions13Near} offer {missions13Offer} open {e.Open[at]}");
                if(coop16Waited){
                    if(id=="change_job")StartCoroutine(Heist29Watch());
                    yield return Coop28Steps(id);
                }
            }else{
                Coop28Aside();
                yield return Coop16Until(()=>e.State!=A13.State.Idle&&e.Now.Index==at,900);   // the leader may have a long walk there
                Coop16Check(coop16Waited,"sees "+id+" begin");
                if(coop16Waited&&id=="railtrail"){
                    // One bicycle. Follow the host's loan through the halfway checkpoint.
                    var host=coop16Guests[Coop16Other()];
                    yield return Coop16Until(()=>e.State==A13.State.Idle||coop16PeerStage>coop28Stage||
                        e.StepIndex==3&&Bike29Peer(host)&&host.loan>=0,600);
                    Coop16Check(e.StepIndex==3&&Bike29Peer(host)&&host.loan>=0,"sees the host riding west");
                }
                if(coop16Waited&&id=="change_job"){
                    // Join the guest at the other post. Leave all driving and dialogue to the guest.
                    yield return Coop16Until(()=>e.State!=A13.State.Running||e.Now.Steps[e.StepIndex].Id=="rock",900);
                    if(e.State==A13.State.Running&&e.Now.Steps[e.StepIndex].Id=="rock"){
                        var box=missions13Actors[e.Now.Steps[e.StepIndex].Looks.At];
                        var gate=missions13Book.Places[missions13Book.FindPlace("over_gate")];
                        yield return Missions13Travel(new Vector2(gate.X+5,gate.Y),true,3);
                        if(e.State==A13.State.Running&&e.Now.Steps[e.StepIndex].Id=="rock")
                            yield return Missions13WalkTo(box.at+new Vector2(0,-3),1);
                        while(e.State==A13.State.Running&&e.Now.Steps[e.StepIndex].Id=="rock")
                            yield return Missions13Act13();
                        Missions13LetGo();
                    }
                }
                if(coop16Waited)yield return Coop16Until(()=>e.State==A13.State.Idle||coop16PeerStage>coop28Stage,1600);
            }
            yield return Coop28Result(id,at);
            yield return Coop28Both();
        }

        IEnumerator Coop28Ride(bool guest){
            yield return Coop28Both();
            // Their own cars stay on another street: left standing in the lane here, one stops the friend's car.
            Coop16OnRoad(coop16Town+new Vector2(coop16Client?14:0,400),0);
            Missions13StepOut();
            yield return Missions13Frames(20);
            player=lastPose=Missions13Beside(coop16Town+new Vector2(coop16Client?14:0,0),0,6);
            yield return Coop16Wait(3);
            string whose=guest?"the guest's":"the host's";
            if(guest==coop16Client){
                yield return Ask14(1);
                yield return Wait14(()=>ride14.state==Ride14.Waiting||ride14.state==Ride14.Failed,260);
                Coop16Check(ride14.state==Ride14.Waiting&&rideCar14!=null,whose+" ride arrives",ride14.state.ToString());
                if(ride14.state==Ride14.Waiting){
                    yield return GetIn14();
                    var from=player;
                    float began=Time.realtimeSinceStartup;
                    yield return Coop16Until(()=>Vector2.Distance(from,player)>80,120);
                    Coop16Check(aboard14&&rideCar14!=null&&coop16Waited,whose+" ride drives",
                        $"metres {Vector2.Distance(from,player):F0} in {Time.realtimeSinceStartup-began:F0} s, {ride14.state}, halt '{halt14}', speed {(rideCar14==null?0:rideCar14.speed):F1}");
                    Debug.Log($"AMHERST coop28 {whose} ride: {Vector2.Distance(from,player):F0} m in {Time.realtimeSinceStartup-began:F0} s");
                }
                if(up14)yield return Key14(PhoneKey14);
            }
            yield return Coop28Both();
            Coop16Check(coop16On&&coop16.Peers[Coop16Other()].Bad==0,"still connected after "+whose+" ride","cars "+traffic.Count);
            if(guest==coop16Client){Leave14();aboard14=false;ride14.Clear();ReleaseCamera();}
        }
        IEnumerator Coop28Extra(){
            var e=missions13;
            bool joiner=coop16Client;                     // coop16Client is false while they are out of the game
            int rides=missions13Book.Find("rides"),slice=missions13Book.Find("slice"),over=missions13Book.Find("overdue"),
                couch=missions13Book.Find("couch"),hunt=missions13Book.Find("hunt");
            // A friend fetches the guest, then the host: each in their own car, and nobody is dropped for it.
            yield return Coop28Ride(true);
            yield return Coop28Ride(false);
            e=missions13;
            // Both ask for a different one in the same moment: one runs, the same on both.
            if(!coop16Client){Coop28Ready(rides);Missions13Unlock(slice);}
            yield return Coop28Both();
            yield return Coop16Wait(2);
            Missions13Begin(coop16Client?slice:rides);
            yield return Coop16Wait(3);
            Coop16Check(e.State==A13.State.Running&&(e.Now.Index==rides||e.Now.Index==slice),"both start at once, one runs",e.State.ToString());
            {var w=Coop16Begin16(C16Probe);w.Byte(C16Window);w.Byte(100+(e.State==A13.State.Running?e.Now.Index:99));Coop16Send(w);}
            yield return Coop16Until(()=>coop16PeerWindow>=100,30);
            Coop16Check(coop16Waited&&e.State==A13.State.Running&&coop16PeerWindow==100+e.Now.Index,"both see the same one",$"the other {coop16PeerWindow-100}");
            // The guest leaves it from the pause menu; it ends for both.
            yield return Coop28Both();
            if(coop16Client)Coop16Ask(C16Quit,0);
            yield return Coop16Until(()=>e.State==A13.State.Idle,15);
            Coop16Check(coop16Waited,"the guest leaves an activity for both");
            yield return Coop28Both();

            // The guest carries the passenger, leaves the game, and the host finishes.
            missions13LastDone=-1;missions13ProbeId="overdue";missions13ProbePaid=missions13ProbePays=0;
            if(!coop16Client)Coop28Ready(over);
            yield return Coop28Both();
            if(coop16Client){
                yield return Coop16Wait(1);
                yield return Missions13Open(over);
                yield return Coop16Until(()=>e.State==A13.State.Running,15);
                yield return Coop28Steps("overdue",()=>e.StepIndex>=2);
                Coop16Check(e.State==A13.State.Running&&e.StepIndex>=2,"the guest has the passenger aboard","step "+e.StepIndex);
                Coop16Stop();
                e=missions13;                              // their own engine again
                yield return Coop16Wait(3);
                Coop16Check(!coop16On&&e.State==A13.State.Idle&&missions13LoanActor<0,"leaving gives back their own activities",e.State.ToString());
            }else{
                Coop28Aside();
                yield return Coop16Until(()=>e.State==A13.State.Running&&e.StepIndex>=2,300);
                yield return Coop16Until(()=>coop16.Count==1,60);
                Coop16Check(coop16Waited&&e.State!=A13.State.Idle,"the guest left in the middle",e.State.ToString());
                yield return Coop28Steps("overdue");
                Coop16Check(e.State==A13.State.Idle&&missions13LastDone==over,"the host finishes what the guest left",$"{e.State} step {e.StepIndex} {e.Why}");
                // Late join: the next one is well under way when the guest comes.
                Coop28Ready(couch);
                yield return Missions13Open(couch);
                yield return Coop28Steps("couch",()=>e.State==A13.State.Running&&e.StepIndex>=2);
                Coop16Check(e.State==A13.State.Running,"the host is in the middle of couch",e.State.ToString());
                yield return Missions13Stop();
            }
            if(joiner){
                // Long enough for the host to finish one and to start the next.
                yield return Coop16Wait(150);
                for(int attempt=0;attempt<30&&!coop16On;attempt++){
                    Coop16JoinTyped();
                    yield return Coop16Until(()=>coop16On||coop16==null,20);
                    if(!coop16On)yield return Coop16Wait(5);
                }
                yield return Coop16Until(()=>coop16On,20);
                e=missions13;                              // the host's again
                yield return Coop16Until(()=>e.State==A13.State.Running&&e.Now.Index==couch&&e.MarkerCount>0,300);
                Coop16Check(coop16Waited&&e.Now.Index==couch&&e.GoalText.Length>0&&e.MarkerCount>0,"a late joiner sees what runs, its goal and its marks",
                    $"state {e.State} step {e.StepIndex} marks {e.MarkerCount}");
                yield return Coop16Wait(3);
                bool there=false;foreach(var a in missions13Actors)there|=a.here;
                Coop16Check(there,"a late joiner sees its people and things");
                coop16PeerStage=-1;missions13LastDone=-1;missions13ProbeId="couch";missions13ProbePaid=missions13ProbePays=0;
            }else{
                yield return Coop16Until(()=>coop16.Count==2&&coop16Guests[1].heard,600);
                Coop16Check(coop16Waited,"the guest comes back");
                missions13LastDone=-1;missions13ProbeId="couch";missions13ProbePaid=missions13ProbePays=0;
            }
            yield return Coop28Both();
            if(!coop16Client){yield return Coop28Steps("couch");}
            else{Coop28Aside();yield return Coop16Until(()=>e.State==A13.State.Idle,600);}
            yield return Coop28Result("couch",couch);
            yield return Coop28Both();

            // The host saves in the middle, loads that save, and either may take it up again: the guest does.
            missions13LastDone=-1;
            if(!coop16Client)Coop28Ready(hunt);
            yield return Coop28Both();
            missions13ProbeId="hunt";missions13ProbePaid=missions13ProbePays=0;
            if(!coop16Client){
                yield return Missions13Open(hunt);
                yield return Coop28Steps("hunt",()=>e.State==A13.State.Running&&e.StepIndex>=4);
                int step=e.StepIndex,times=e.Times[over];
                Save();
                e.Quit();Missions13Drain();
                var store=new Valley.Store();store.FromJson(U4Save.Get(ExtrasKey));
                MissionsLoad(store);
                Coop16Check(e.State==A13.State.Stopped&&e.Now.Index==hunt&&e.Times[over]==times&&times>0,"the host saves and loads",$"{e.State} step {e.StepIndex} was {step} overdue x{e.Times[over]}");
            }
            yield return Coop28Both();
            if(coop16Client){
                yield return Coop16Until(()=>e.State==A13.State.Stopped,15);
                Coop16Check(coop16Waited,"the guest sees the loaded activity waiting",e.State.ToString());
                yield return Missions13Press(Key.Digit1);
                yield return Coop16Until(()=>e.State==A13.State.Running,15);
                Coop16Check(coop16Waited,"the guest takes it up again",e.State.ToString());
                yield return Coop28Steps("hunt");
            }else{Coop28Aside();yield return Coop16Until(()=>e.State==A13.State.Idle,600);}
            yield return Coop28Result("hunt",hunt);
        }

        IEnumerator Switch30GuestProbe(){
            yield return Coop16Stage(1,20);
            var other=coop16Guests[coop16Client?0:1];
            int mine=traveler,theirs=other.person;
            var origin=other.map;
            int cars=traffic.Count,people=folkAlive;
            yield return Coop16Stage(2,20);
            if(coop16Client){
                Switch30Show(true);
                Coop16Check(Switch30Protected&&Coop29Safe(Coop16Me),"guest selector advertises safety",Switch30Busy().ToString());
                Switch30Finish(-1);
                yield return null;
                Switch30Previous=traveler==1?2:1;
                var life=Switch30Lives[Switch30Previous]=Switch30Home(Switch30Previous);
                yield return CastKey(Actions.Legacy(Cmd.Traveler));
                yield return Coop16Until(()=>traveler!=mine&&!Switch30Transition,16);
                Coop16Check(coop16Waited&&walking&&(player-life.map).sqrMagnitude<9&&other.person==theirs,
                    "guest switches and regains control",Switch30Busy().ToString());
            }else{
                yield return Coop16Until(()=>other.person!=theirs&&(other.map-origin).sqrMagnitude>30*30,16);
                Coop16Check(coop16Waited&&traveler==mine&&other.rigPerson==other.person,
                    "host sees new guest body and position",other.map.ToString());
                Coop16Check((cars==0||traffic.Count>0)&&(people==0||folkAlive>0),
                    "host street survives",cars+"/"+traffic.Count+" cars "+people+"/"+folkAlive+" people");
            }
            yield return Coop16Stage(3,20);
        }

        void Coop16ServerProgress(){
            var e=missions13;
            if(!coop16ReportMission||e.State!=A13.State.Running||Time.realtimeSinceStartup<coop16ReportAt)return;
            coop16ReportAt=Time.realtimeSinceStartup+10;
            var step=e.Now.Steps[e.StepIndex];
            Debug.Log($"AMHERST server {e.Now.Id} stage {e.StepIndex} {step.Id} clock {e.Seconds:F1}s waiting for {e.GoalText} seat {coop16Subject}");
        }
        bool coop16ReportMission;
        int coop16MissionStage;
        float coop16ReportAt;
        string coop16MissionWait;
        // The starter drives. The other player talks and answers.
        IEnumerator Coop16Mission(string id,int stage){
            coop16MissionStage=stage;coop16MissionWait="peer";
            coop16ReportAt=Time.realtimeSinceStartup+10;
            var e=missions13;int at=missions13Book.Find(id);
            bool starter=coop16Duo>0?coop16Duo==1:coop16Client;       // starts it and takes the guest's steps
            yield return Coop16Stage(stage);
            if(!Coop16Plays(id)){yield return Coop16Stage(stage+1);coop16MissionStage=0;yield break;}
            coop16MissionWait=id+" start";
            missions13LastDone=-1;
            if(!starter){
                if(e.State!=A13.State.Idle&&!coop16Client){e.Quit();Missions13Drain();}
                // Out of the way, parked, so that the passenger does not pick this car.
                Coop16OnRoad(coop16Town+new Vector2(0,400),0);
                Missions13StepOut();
            }else{
                yield return Coop16Wait(3);
                Missions13Begin(at);
            }
            yield return Coop16Until(()=>e.State==A13.State.Running,30);
            Coop16Check(coop16Waited,"guest starts "+id);
            int mine=0,last=-1;float end=Time.realtimeSinceStartup+400,tellAt=-1,sentAt=0;bool placed=false;
            coop16PassengerHeard=false;
            while(e.State==A13.State.Running&&Time.realtimeSinceStartup<end){
                int step=e.StepIndex,count=e.Now.Steps.Length;
                // The passenger rides with whoever fetched them. The professor is lost when nobody is near for
                // eight seconds, so whoever takes the notes follows her too: the other starts 400 m away.
                bool guest=id=="overdue"?step<count-1:step<2;
                bool turn=guest==starter;
                coop16MissionWait=turn?"local step":"peer step";
                // Give both players time to compare the passenger after she steps out.
                bool hold=false;
                if(id=="overdue"&&step==count-1){
                    if(tellAt<0)tellAt=Time.realtimeSinceStartup;
                    var h=missions13Actors[0];float since=Time.realtimeSinceStartup-tellAt;
                    hold=!starter&&since<3;
                    if(hold)coop16MissionWait="passenger position";
                    if(!placed&&since>12){placed=true;Coop16Check(false,"passenger out on both machines, in one place near the step's","she was never seen standing out");}
                    if(!starter&&h.here&&!h.aboard&&since>1&&since<3&&Time.realtimeSinceStartup>sentAt+.25f){
                        sentAt=Time.realtimeSinceStartup;
                        var w=Coop16Begin16(C16Probe);w.Byte(C16Hattie);w.F32(h.at.x);w.F32(h.at.y);Coop16Send(w);
                    }
                    if(!placed&&h.here&&!h.aboard&&(starter?coop16PassengerHeard||since>8:since>2)){
                        placed=true;
                        var lib=missions13Book.Places[missions13Book.Places.FindIndex(q=>q.Id=="library")];
                        float toStep=Vector2.Distance(h.at,new Vector2(lib.X,lib.Y)),apart=starter?(coop16PassengerHeard?Vector2.Distance(h.at,coop16PassengerAt):1e3f):0;
                        Coop16Check(apart<=2&&toStep<=15,"passenger out on both machines, in one place near the step's",$"{(coop16Client?"guest":"host")} at {h.at} {toStep:F1} m from the library, {apart:F1} m from the other's");
                    }
                }
                if(turn&&hold)yield return null;
                else if(turn){
                    if(step!=last){mine++;last=step;}
                    yield return Missions13Act13();
                }else yield return null;
            }
            coop16MissionWait="mission result";
            yield return Coop16Wait(3);
            Coop16Check(e.State==A13.State.Idle&&missions13LastDone==at&&mine>0,id+" completed, steps by both",
                $"state {e.State} step {e.StepIndex} mine {mine} {e.Why}");
            if(!coop16Client&&e.State!=A13.State.Idle){e.Quit();Missions13Drain();}
            coop16MissionStage=stage+1;coop16MissionWait="peer";
            yield return Coop16Stage(stage+1);
            coop16MissionStage=0;
        }
    }
}
#endif
