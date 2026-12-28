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
                float own=coop28Hour;int sky=coop28Weather;bool day=coop28Day;
                try{
                    coop28Hour=10;coop28Weather=0;coop28Day=true;
                    dayHour=23;weather=2;clearDay=false;
                    Save();SaveHooks();
                    var progress=JsonUtility.FromJson<Progress>(U4Save.Get(SaveKey));
                    var store=new Valley.Store();store.FromJson(U4Save.Get(ExtrasKey));
                    Coop16Check(progress.day&&progress.weather==0&&store.GetFloat("light.hour",-1)==10,
                        "guest save keeps local sky");
                }finally{coop28Hour=own;coop28Weather=sky;coop28Day=day;}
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
            if(helper&&coop29Watching>=0)Coop29Assist(coop29Watching,0,0);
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
        }
        bool Coop29ProbeLease(){
            foreach(var lease in coop29Leases)if(lease.number!=0)return true;
            return false;
        }
    }
}
#endif
