#if AMHERST_TESTS
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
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
        bool coop16Probing,coop16Claim,coop16Waited;
        int coop16Duo;                                     // 1 or 2 against a server, else 0
        // The other one in the script.
        int Coop16Other(){
            if(coop16Duo==0)return coop16Client?0:1;
            for(int id=1;id<coop16Guests.Length;id++)if(id!=Coop16Me&&coop16Guests[id].here&&coop16Guests[id].heard)return id;
            return 0;
        }
        int coop16PeerStage=-1,coop16Fails,coop16Fell=-1,coop16Seen,coop16Close,coop16SkyWeather=-1;
        float coop16SkyHour,coop16Error,coop16CarError;int coop16CarsSeen,coop16CarsClose;
        double coop16ClaimAt=-1;Vector2 coop16ClaimPoint;int coop16ClaimTick;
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
            coop16OnlyIds=Missions13Value("-coop16Only");
            coop16Probing=testing&&Valley.Has("-coop16Probe");
            if(coop16Probing)StartCoroutine(Coop16ProbeTake());
        }
        IEnumerator Coop16ProbeTake(){
            while(!ready)yield return null;
            yield return null;
            testThrottle=false;
            // The gangs' test moves both players itself (Factions28Probe.cs).
            if(Valley.Has("-factions28Probe"))yield break;
            // The mission test's driver, which plays the shared missions here, waits by this clock.
            StartCoroutine(Missions13Clock());
            bool host=Valley.Has("-coop16Host");
            StartCoroutine(coop16Duo>0?Coop16ProbeDuo():host?Coop16ProbeHost():Coop16ProbeGuest());
        }
        void Coop16Check(bool ok,string what,string numbers=""){
            if(ok)Debug.Log("PROBE PASS coop16 "+what+" "+numbers);
            else{coop16Fails++;Debug.Log("PROBE FAIL coop16 "+what+" "+numbers);}
        }
        IEnumerator Coop16Until(Func<bool> done,float seconds){
            float end=Time.realtimeSinceStartup+seconds;
            while(!done()&&Time.realtimeSinceStartup<end)yield return null;
            coop16Waited=done();
        }
        IEnumerator Coop16Wait(float seconds){yield return new WaitForSecondsRealtime(seconds);}
        // Both wait here for the other.
        IEnumerator Coop16Stage(int stage,float seconds=240){
            float end=Time.realtimeSinceStartup+seconds,again=0;
            while((coop16PeerStage<stage)&&Time.realtimeSinceStartup<end){
                if(Time.realtimeSinceStartup>again){again=Time.realtimeSinceStartup+.5f;Coop16Reached(stage);}
                yield return null;
            }
            Coop16Reached(stage);
            if(coop16PeerStage<stage)Coop16Check(false,"keep step","the other never reached stage "+stage);
            Debug.Log("AMHERST coop16 stage "+stage);
        }
        void Coop16Reached(int stage){var w=Coop16Begin16(C16Probe);w.Byte(C16AtStage);w.Byte(stage);Coop16Send(w);}

        partial void Coop16ProbeFrame(){
            if(!coop16Probing||!coop16On)return;
            if(coop16Claim&&coop16Tick%5==0&&coop16Tick!=coop16ClaimTick){
                coop16ClaimTick=coop16Tick;
                var w=Coop16Begin16(C16Probe);w.Byte(C16Where);w.I32(Coop16Stamp);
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
                case C16AtStage:coop16PeerStage=Mathf.Max(coop16PeerStage,r.Byte());break;
                case C16Where:{
                    int stamp=r.I32();var p=new Vector2(r.F32(),r.F32());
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

        // Walk, then drive, while the other checks where we are seen.
        IEnumerator Coop16Move(){
            coop16Seen=coop16Close=0;coop16Error=0;
            yield return Coop16Wait(1);
            Missions13StepOut();
            coop16Claim=true;castHeld.Add(Key.W);
            yield return Coop16Wait(5);
            castHeld.Clear();coop16Claim=false;
            yield return Coop16Wait(1);
            Coop16Check(coop16Seen>5&&coop16Close==coop16Seen,"sees the other walking within 0.5 m",$"{coop16Close}/{coop16Seen} worst {coop16Error:F2}");
            coop16Seen=coop16Close=0;coop16Error=0;
            if(walking)Teleport(parked,parkedHeading);
            yield return Coop16Wait(2);
            coop16Claim=true;castHeld.Add(Key.W);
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

        IEnumerator Coop16ProbeHost(){
            // Actors hurry, but not faster than the test can walk: at five times her pace nobody keeps up with the professor.
            missions13Haste=2;mute=true;
            if(Valley.Has("-rooms19Coop")){yield return Rooms19CoopHost();Coop16Done();yield break;}
            Coop16OnRoad(coop16Town,0);
            yield return Coop16Until(()=>coop16On&&coop16.Count==2&&coop16Guests[1].heard,240);
            Coop16Check(coop16Waited,"connect","players "+(coop16==null?0:coop16.Count));
            if(Valley.Has("-coop28All")||Valley.Has("-coop28Extra")){yield return Coop28Run();yield break;}
            if(!string.IsNullOrEmpty(coop16OnlyIds)){
                if(Coop16Plays("switch"))yield return Switch30GuestProbe();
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
            yield return Coop16Until(()=>coop16On&&coop16Guests[0].heard,20);
            Coop16Check(coop16Waited,"connect",coop16Why);
            if(!coop16On){Coop16Done();yield break;}
            if(Valley.Has("-coop28All")||Valley.Has("-coop28Extra")){yield return Coop28Run();yield break;}
            if(!string.IsNullOrEmpty(coop16OnlyIds)){
                if(Coop16Plays("switch"))yield return Switch30GuestProbe();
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
                    if(!f.alive||f.rag!=null||f.state==FolkState.Sitting)continue;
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
                yield return Coop16Until(()=>street13Stars>0,75);
                Coop16Check(coop16Waited,"wanted is shared with the one nearby","stars "+street13Stars);
                yield return Coop16Wait(3);
                StreetSetStars(0);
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
                    yield return Coop28Play(id,id=="change_job"||guest);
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

        // One activity, its steps shared: the guest starts it; the two take turns, the host answers
        // questions, and whoever fetched the passenger in "overdue" is the guest, who drives them.
        IEnumerator Coop16Mission(string id,int stage){
            var e=missions13;int at=missions13Book.Find(id);
            bool starter=coop16Duo>0?coop16Duo==1:coop16Client;       // starts it and takes the guest's steps
            yield return Coop16Stage(stage);
            if(!Coop16Plays(id)){yield return Coop16Stage(stage+1);yield break;}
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
                bool turn=e.Question!=null?(coop16Duo>0?starter:!coop16Client):guest==starter;
                // The passenger is out and stands still: both machines have her in one place, near the step's. The host
                // lets the last step wait a few seconds so that the guest can look as well.
                bool hold=false;
                if(id=="overdue"&&step==count-1){
                    if(tellAt<0)tellAt=Time.realtimeSinceStartup;
                    var h=missions13Actors[0];float since=Time.realtimeSinceStartup-tellAt;
                    hold=!coop16Client&&since<3;
                    if(!placed&&since>12){placed=true;Coop16Check(false,"passenger out on both machines, in one place near the step's","she was never seen standing out");}
                    if(!coop16Client&&h.here&&!h.aboard&&since>1&&since<3&&Time.realtimeSinceStartup>sentAt+.25f){
                        sentAt=Time.realtimeSinceStartup;
                        var w=Coop16Begin16(C16Probe);w.Byte(C16Hattie);w.F32(h.at.x);w.F32(h.at.y);Coop16Send(w);
                    }
                    if(!placed&&h.here&&!h.aboard&&(coop16Client?coop16PassengerHeard||since>8:since>2)){
                        placed=true;
                        var lib=missions13Book.Places[missions13Book.Places.FindIndex(q=>q.Id=="library")];
                        float toStep=Vector2.Distance(h.at,new Vector2(lib.X,lib.Y)),apart=coop16Client?(coop16PassengerHeard?Vector2.Distance(h.at,coop16PassengerAt):1e3f):0;
                        Coop16Check(apart<=2&&toStep<=15,"passenger out on both machines, in one place near the step's",$"{(coop16Client?"guest":"host")} at {h.at} {toStep:F1} m from the library, {apart:F1} m from the other's");
                    }
                }
                if(turn&&hold)yield return null;
                else if(turn){
                    if(step!=last){mine++;last=step;}
                    yield return Missions13Act13();
                }else yield return null;
            }
            yield return Coop16Wait(3);
            Coop16Check(e.State==A13.State.Idle&&missions13LastDone==at&&mine>0,id+" completed, steps by both",
                $"state {e.State} step {e.StepIndex} mine {mine} {e.Why}");
            if(!coop16Client&&e.State!=A13.State.Idle){e.Quit();Missions13Drain();}
            yield return Coop16Stage(stage+1);
        }
    }
}
#endif
