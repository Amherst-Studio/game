#if AMHERST_TESTS
using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The common runner connects, checks transport and exercises leave/rejoin.
        IEnumerator Coop29SceneProbe(bool lead){
            if(!Valley.Testing||!Valley.Has("-amherstTest"))yield break;
            if(coop16Client){
                float own=coop28Hour,current=dayHour;int sky=coop28Weather,shared=weather;bool day=coop28Day,clear=clearDay;
                try{
                    coop28Hour=10;coop28Weather=0;coop28Day=true;
                    dayHour=23;weather=2;clearDay=false;
                    Save();SaveHooks();
                    var progress=JsonUtility.FromJson<Progress>(U4Save.Get(SaveKey));
                    var store=new Valley.Store();store.FromJson(U4Save.Get(ExtrasKey));
                    Coop16Check(progress.day&&progress.weather==0&&store.GetFloat("light.hour",-1)==10,
                        "guest save keeps local sky");
                }finally{
                    coop28Hour=own;coop28Weather=sky;coop28Day=day;
                    dayHour=current;weather=shared;clearDay=clear;
                }
            }
            var at=new Vector2(660,-1045);
            if(!coop16ServerOn)Coop16Place(at+(lead?Vector2.zero:Vector2.right*4),0);
            yield return Coop16Wait(2);
            yield return Coop16Stage(2,30);
            var host=Events16Host.Live;
            int cash=StreetCash;
            if(lead){
                Coop16Check(host!=null&&host.Events16Begin(this,Events16Host.Events16Wallet,at,0,true),"request wallet encounter");
            }
            yield return Coop16Until(()=>coop16ServerOn?Coop29ProbeLease():host!=null&&host.Events16Active&&
                host.Events16KindNow==Events16Host.Events16Wallet&&host.Events16SayShowing,8);
            Coop16Check(coop16Waited,"wallet and greeting reach nearby player");
            if(coop16ServerOn)Coop16Check(host==null||!host.Events16Active,"no local server director");
            else if(host!=null)Coop16Check((host.Events16HomeNow-at).sqrMagnitude<1,"same wallet position");
            yield return Coop16Stage(3,20);
            bool helper=!lead&&!coop16ServerOn&&(coop16Duo>0||Coop16Me<2);
            if(helper&&coop29Watching>=0){
                bool answered=false,allowed=false;
                bool sent=Coop29Ask(Coop29StartScene,Events16Host.Events16Wallet,0,at,0,
                    (ok,_)=>{answered=true;allowed=ok;});
                if(sent)yield return Coop16Until(()=>answered,3);
                Coop16Check(sent&&answered&&!allowed,"overlapping encounter refused");
                if(coop29Watching>=0)Coop29Assist(coop29Watching,0,0);
            }
            if(!coop16ServerOn){
                yield return Coop16Until(()=>host!=null&&host.Events16PhaseNow==2,5);
                Coop16Check(coop16Waited,"helper picked up wallet");
            }
            yield return Coop16Stage(4,20);
            if(helper&&coop29Watching>=0)Coop29Assist(coop29Watching,1,0);
            yield return Coop16Until(()=>!Coop29ProbeLease()&&(host==null||!host.Events16Active),7);
            Coop16Check(coop16Waited,"end releases place and removes picture");
            if(lead||helper)Coop16Check(StreetCash-cash>=12&&StreetCash-cash<=30,"one full wallet award",(StreetCash-cash).ToString());
            yield return Coop16Stage(5,20);

            if(coop16Client){
                var running=new Coop29Race{sub=2,race=0,starter=1,seconds=60,n=1,
                    finishers=new[]{new Coop29Finish{seat=1,time=54.25f}}};
                int before=Side15Host.Coop16Race(out _);
                Coop29HearRunning(running);
                Coop16Check(before==Side15Host.Coop16Race(out _)&&coop29Runs[0].time[1]==54.25f,
                    "late standings do not line up");
                coop29Runs[0].Clear();
            }
            var clock=new Coop29SceneClock();
            var picture=new Coop29Scene{number=1,leader=1,part=1,stamp=1};
            bool first=clock.Accept(picture,0);
            picture.part=5;bool ended=clock.Accept(picture,1);
            picture.part=1;picture.stamp=2;
            Coop16Check(first&&ended&&!clock.Accept(picture,2),"late picture stays ended");
            yield return Coop29ProbeGrid(lead,helper);
        }
        // Enter through the same action as the organizer. Skip the scheduled
        // meeting window so the test never changes the shared time of day.
        sealed partial class Live23 {
            public void Coop29ProbeFinish(bool leader){
                var bay=g.coop29Bay;
                if(leader){
                    var peer=g.coop16Guests[bay.Seat(4)];
                    var before=race.Cars[4];var map=peer.map;double stamp=peer.last;
                    peer.map=Point(0);peer.last=stamp+1;race.Cars[4].along=L;
                    Coop29Drivers();
                    peer.map=Point(50);peer.last+=2;
                    Coop29Drivers();
                    g.Coop16Check(Mathf.Abs(race.Cars[4].along-L-50)<1,"recover 50 m across two seconds of missing poses");
                    peer.map=map;peer.last=stamp;race.Cars[4]=before;
                    var here=g.player;float speed=g.speed;
                    g.player=Organizer30At;g.speed=0;Now=State.Idle;
                    g.Coop16Check(Near30()&&!Offer30,"unfinished shared field keeps the organizer closed");
                    Now=State.Run;g.player=here;g.speed=speed;
                    return;
                }
                // Dismiss as a finisher, then deliver the reliable final board twice.
                int mine=Coop29Me,points=Points[Cars];
                race.Cars[mine].finish=1;Now=State.Results;standingsDue=true;
                Close();
                g.Coop16Check(coop29Number==bay.number&&Coop29Me==mine&&!Settled,"hidden results keep the guest slot");
                var final=new Coop29Lease{number=bay.number,roster=bay.roster,frame=bay.frame,board="#1"+bay.board.Substring(2)};
                final.times[mine]=1;
                Coop29Field(final);Coop29Field(final);
                g.Coop16Check(Settled&&Points[Cars]==points+Race23.Points(race.Cars[mine].place),"hidden results score exactly once");
            }
            public void Coop29ProbeEnter(){
                Timed=false;Choice=0;Now=State.Card;Act(1);
            }
        }
        IEnumerator Coop29ProbeGrid(bool lead,bool helper){
            if(!coop16ServerOn){
                Coop16Place(Circuit23.Arch+Vector2.right*(Coop16Me*5),Circuit23.ArchBearing);
                yield return Coop16Until(()=>live23!=null&&live23.Built,30);
                Coop16Check(coop16Waited,"circuit built");
            }
            yield return Coop16Wait(1);
            yield return Coop16Stage(6,45);
            if(lead&&live23!=null&&live23.Built)live23.Coop29ProbeEnter();
            yield return Coop16Until(()=>coop29Bay!=null,5);
            Coop16Check(coop16Waited,"circuit roster received");
            if(helper&&live23!=null&&live23.Built)live23.Coop29ProbeEnter();
            yield return Coop16Until(()=>coop29Bay!=null&&coop29Bay.Seat(4)>=0&&
                coop29Bay.frame.part==6&&coop29Bay.board!=null&&coop29Bay.frame.stamp>=6000,45);   // game time: a loaded computer counts down slowly
            Coop16Check(coop16Waited,"two starters, shared field and green light");
            if(coop29Bay!=null){
                var bay=coop29Bay;
                Coop16Check(bay.Seat(5)==bay.leader&&bay.Seat(4)!=bay.leader,"distinct grid slots");
                if(!coop16ServerOn&&(lead||helper))Coop16Check(Radar15Course(out _),"circuit course on the radar");
                Coop29SceneShot("grid",lead);
                if(!coop16ServerOn){
                    int slot=bay.Grid(Coop16Me);
                    Coop16Check(slot==(lead?5:helper?4:-1),"driver or spectator",slot.ToString());
                    yield return Coop16Until(()=>live23!=null&&live23.race!=null&&
                        live23.race.Cars[4].driver<0&&live23.race.Cars[5].driver<0&&
                        (slot<0||live23.Now==Live23.State.Run&&live23.Coop29Me==slot),15);
                    Coop16Check(coop16Waited,"both human slots replaced the local field");
                    if(coop16Waited&&slot>=0)live23.Coop29ProbeFinish(lead);
                }
            }
            yield return Coop16Stage(7,60);
            if(lead&&live23!=null)live23.Stop("");
            yield return Coop16Until(()=>coop29Bay==null&&!Rally21.Held,7);
            Coop16Check(coop16Waited,"leader departure releases grid and controls");
            if(coop16Duo==0&&!coop16ServerOn&&Coop29Expected==2)yield return Coop29ProbeStreet(lead);   // its two times are for two players
        }
        // Both at the first gate, the leader starts; each reports a finish and both must read both times.
        IEnumerator Coop29ProbeStreet(bool lead){
            yield return Coop16Stage(8,45);
            var gate=Side15Host.Coop16Gate(0);
            Teleport(gate+(lead?Vector2.zero:WorldData.Direction(heading+Mathf.PI*.5f)*3),heading);
            yield return Coop16Wait(5);
            yield return Coop16Stage(9,45);
            if(lead)Coop16Check(Side15Host.Coop16LineUp(this,0,false),"street race starts at the gate");
            yield return Coop16Until(()=>Side15Host.Coop16Race(out _)==0,10);
            Coop16Check(coop16Waited,"both line up in the street race");
            yield return Coop16Wait(5);
            yield return Coop16Stage(10,45);
            Coop16RaceFinished(0,lead?61:63);
            var run=coop29Runs[0];
            yield return Coop16Until(()=>(run.finished&3)==3,10);
            string line=Coop29RunningLine(0);
            Coop16Check(coop16Waited&&run.time[Coop16Me]==(lead?61:63)&&run.time[1-Coop16Me]==(lead?63:61),
                "street race standings hold both times",line??"none");
            Coop29SceneShot("street-race",lead);
            yield return Coop16Stage(11,45);
        }
        void Coop29SceneShot(string what,bool lead){
            var folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(!string.IsNullOrEmpty(folder))ScreenCapture.CaptureScreenshot(folder+"/scene-"+what+(lead?"-lead":"-other")+".png");
        }
        bool Coop29ProbeLease(){
            foreach(var lease in coop29Leases)if(lease.number!=0)return true;
            return false;
        }
    }
}
#endif
