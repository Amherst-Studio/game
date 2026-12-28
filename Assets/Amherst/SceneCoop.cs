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
                coop29Bay.frame.part==6&&coop29Bay.board!=null&&coop29Bay.frame.stamp>=6000,12);
            Coop16Check(coop16Waited,"two starters, shared field and green light");
            if(coop29Bay!=null){
                var bay=coop29Bay;
                Coop16Check(bay.Seat(5)==bay.leader&&bay.Seat(4)!=bay.leader,"distinct grid slots");
                if(!coop16ServerOn){
                    int slot=bay.Grid(Coop16Me);
                    Coop16Check(slot==(lead?5:helper?4:-1),"driver or spectator",slot.ToString());
                    yield return Coop16Until(()=>live23!=null&&live23.race!=null&&
                        live23.race.Cars[4].driver<0&&live23.race.Cars[5].driver<0&&
                        (slot<0||live23.Now==Live23.State.Run&&live23.Coop29Me==slot),3);
                    Coop16Check(coop16Waited,"both human slots replaced the local field");
                }
            }
            yield return Coop16Stage(7,20);
            if(lead&&live23!=null)live23.Stop("");
            yield return Coop16Until(()=>coop29Bay==null&&!Rally21.Held,7);
            Coop16Check(coop16Waited,"leader departure releases grid and controls");
        }
        bool Coop29ProbeLease(){
            foreach(var lease in coop29Leases)if(lease.number!=0)return true;
            return false;
        }
    }
}
#endif
