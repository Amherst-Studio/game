#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        int Civic124Failures;
        // Keep the unzoomed approach, including any street furniture in the way.
        IEnumerator Events128Approach(Homecoming g,string id,Vector2 front){
            var aim=g.Events20ProbeAt(events16At,1.25f);
            var eye=g.Events20ProbeAt(events16At+front.normalized*40,1.65f);
            g.HoldCamera(eye,aim,60);
            for(int i=0;i<5;i++)yield return null;
            yield return g.Exhibits124Photo(id+"-40m");
            g.ReleaseCamera();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Civic124Probe(){
            if(!Valley.Probe("-civic124Probe")||Valley.Headless)return;
            Events16Boot();
            Live.events16Probe=true;
            Live.StartCoroutine(Live.Civic124Run());
        }
        void Civic124Check(bool pass,string test){
            if(!pass)Civic124Failures++;
            Debug.Log($"PROBE {(pass?"PASS":"FAIL")} civic124 {test} kind={events16Kind} phase={events16Phase} time={events16Play:F1}");
        }
        void Civic124Table(){
            var ids=new HashSet<string>();
            for(int k=0;k<Quest84First;k++)ids.Add(Id84(k));
            Civic124Check(Quest84First==Events16KindCount+Events20KindCount&&
                Events20TotalKinds==Quest84First+Quest84Count&&Events20TotalKinds==64,"combined event slots");
            for(int k=Quest84First;k<Events20TotalKinds;k++){
                var q=Quest84Of(k);
                if(q==null){
                    Civic124Check(k>=43&&Closed84(k)&&!Scene128Installed(k),"uninstalled slot "+k);
                    continue;
                }
                Civic124Check(Scene128Installed(k)&&q.kind==k&&!string.IsNullOrEmpty(q.Id)&&ids.Add(q.Id)&&!string.IsNullOrEmpty(q.Title),"registration "+k);
                if(k<40||k>51)continue;
                Civic124Check(Events16Reward(k,Prize.Answer1,933,null)>0&&Events16Reward(k,Prize.Answer2,347,null)>0&&
                    q.Reward(Prize.Complete,23)==0,"server payout "+k);
            }
        }
        void Civic124Step(Homecoming g,float seconds,int until=-1){
            for(int i=0;i<seconds*20&&events16LiveOn&&events16Phase!=until;i++){
                events16SayLeft-=.05f;
                Events16LiveTick(g,.05f);
            }
        }
        void Civic124Press(Homecoming g,bool hold=false){
            int before=events16Phase;
            Civic124Check(Events16Reach(g)&&(!hold||Events16HasAlt()),"in reach");
            Events16ProbePress();Events16ProbeHold(true);
            Events16ReadKeys(g,.05f);
            if(hold)for(int i=0;i<14;i++)Events16ReadKeys(g,.05f);
            Events16ProbeHold(false);Events16ReadKeys(g,.05f);
            Civic124Check(events16Phase!=before,hold?"hold":"tap");
        }
        IEnumerator Civic124Shot(Homecoming g,Civic124Story q,string label,float x=0,float y=1,float z=0,float distance=5){
            var point=q.Point(x,z);
            var aim=g.Events20ProbeAt(point,y);
            var eye=g.Events20ProbeAt(q.Point(x+distance*.19f,z-distance),1.72f);
            g.HoldCamera(eye,aim,Mathf.Abs(distance)<2?36:53);
            for(int i=0;i<5;i++)yield return null;
            yield return new WaitForEndOfFrame();
            var screen=Valley.Cam.WorldToViewportPoint(aim);
            Civic124Check(q.Visible&&events16Game.Events16CastShown==events16FolkN&&screen.z>0&&
                Mathf.Abs(screen.x-.5f)<.15f&&!g.Cover42(aim),label+" cast and props");
            string dir=Environment.GetEnvironmentVariable("AMHERST_OUTPUT")??Application.temporaryCachePath;
            Directory.CreateDirectory(dir);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir,q.Id+"-"+label+".png"));
            yield return null;yield return null;
            g.ReleaseCamera();
        }
        IEnumerator Civic124Route(Homecoming g,Civic124Story q,bool second){
            int k=q.kind;
            string end=second?"B":"A";
            var at=events16At;
            g.StandPond84(q.Point(.35f,-1.5f),at);
            int before=g.StreetCash;
            for(int i=0;i<600&&events16LiveOn&&!q.Visible;i++)yield return null;
            if(!second){
                yield return Civic124Shot(g,q,"street");
                yield return Events128Approach(g,q.Id,at-events16Home);
            }
            Civic124Press(g);
            Civic124Check(events16Joined&&events16Limit==120&&!Events16HasAlt(),"joined");
            if(k==40){
                Civic124Step(g,18,3);
                g.StandPond84(q.Point(2.7f,-1),at);
                Civic124Check(events16Phase==3&&!q.Reach(g),"wrong card");
                if(!second){
                    Civic124Step(g,5,2);
                    Civic124Check(events16Phase==2&&!q.Reach(g),"missed ears");
                    Civic124Step(g,4,3);
                }
                g.StandPond84(q.Point(-2.7f,-1),at);
                yield return Civic124Shot(g,q,"ears-"+end,-2.7f,1.45f,0,2.6f);
                Civic124Press(g);
                Civic124Step(g,8,6);
                Civic124Check(!q.Reach(g),"cannot repeat fleece");
                g.StandPond84(q.Point(2.7f,-1),at);
                Civic124Press(g);
            }else if(k==41){
                Civic124Step(g,10,2);
                g.StandPond84(q.Point(-.65f,-1.15f),at);
                Civic124Press(g);
                Civic124Step(g,6,4);
                Civic124Check(!q.Reach(g),"wrong side of frame");
                g.StandPond84(q.Point(-.42f,1.47f),at);
                yield return Civic124Shot(g,q,"recipe-"+end,-.63f,1.4f,0,1.28f);
                Civic124Press(g);
                Civic124Step(g,5,6);
                g.StandPond84(q.Point(.87f,-1.4f),at);
                yield return Civic124Shot(g,q,"verse-"+end,-.63f,1.4f,0,-1.28f);
            }else{
                Civic124Step(g,10,2);
                float x=second?2.7f:-2.7f;
                g.StandPond84(q.Point(x,-1),at);
                Civic124Press(g);
                Civic124Step(g,6,second?6:5);
                int saved=events16Phase;
                Events16Help(g);
                Civic124Check(!q.Reach(g)&&events16Phase==saved&&saved==(second?6:5),"same chair twice");
                g.coop29Helper=q.Point(-x,-1);
                try{Events16Help(g);}finally{g.coop29Helper=null;}
                Civic124Check(events16Phase==7,"other chair by helper");
                Civic124Step(g,3);
                yield return Civic124Shot(g,q,"pond-"+end,0,1,0,2.6f);
            }
            Civic124Step(g,9,8);
            Civic124Step(g,3);
            g.StandPond84(q.Point(k==41?.87f:0,-1.54f),at);
            Civic124Check(events16Phase==8&&q.HasAlt&&q.Prompt(g).Contains("Hold {Use}"),"both choices");
            Civic124Press(g,second);
            Events16Alt(g);Events16Help(g);
            Civic124Check(events16Phase==(second?10:9)&&!q.HasAlt&&!q.Reach(g),"first choice wins");
            Civic124Step(g,3.3f);
            if(k==41)yield return Civic124Shot(g,q,"print-"+end,1.12f,1.17f,0,1.88f);
            else yield return Civic124Shot(g,q,"finale-"+end,k==40?-.65f:0,1,0,k==40?3.1f:5);
            Civic124Step(g,3,second?12:11);
            Civic124Check(events16Phase==(second?12:11)&&g.StreetCash==before,"reply before settlement");
            Civic124Step(g,2.7f);
            yield return Civic124Shot(g,q,"reply-"+end);
            Civic124Check(q.Ending(second),"ending props, meshes and clips "+end);
            Civic124Step(g,4);
            int pay=k==40?23:k==41?second?22:18:second?19:21;
            Civic124Check(!events16LiveOn&&!q.Visible&&events16Near==""&&events16FolkN==0,"scene cleared");
            Civic124Check(events16Play>=30&&events16Play<120&&g.StreetCash-before==pay&&Done84(k),"paid once "+pay);
            Forget84();Load84();
            events20LastAt[k]=-9999;
            Civic124Check(Closed84(k)&&Done84(k)&&g.StreetCash-before==pay,"closed after reload");
        }
        IEnumerator Civic124Solo(Homecoming g,Civic124Story q,Vector2 at,float face){
            int k=q.kind;
            for(int test=0;test<3;test++){
                Forget84();
                int before=g.StreetCash;
                g.StandPond84(at-WorldData.Direction(face)*1.5f,at);
                if(!Events16Begin(g,k,at,face,true)){Civic124Check(false,"start retry");yield break;}
                forced84=false;
                Events16Help(g);
                if(test==0)Harm84(g,0,12);
                if(test==1){events16Play=119.99f;Events16LiveTick(g,.05f);}
                if(test==2){g.StandPond84(at+Vector2.right*40,at);Events16LiveTick(g,.05f);}
                Civic124Check(!events16LiveOn&&g.StreetCash==before&&!Done84(k)&&Wait84(k)>1190,"failure and cooldown "+test);
                events20LastAt[k]-=1201;
                Civic124Check(!Events20TooSoon(k),"retry");
            }
            for(int choice=0;choice<2;choice++){
                Forget84();
                // Exercise the unforced, unseen layout and save path before the repeat.
                if(choice==0){
                    g.StandPond84(at+Vector2.right*174,at);
                    Civic124Check(q.Weight(g,Events16PlaceBand(g,g.Events16Player),13,0,0)>0,"eligible off camera");
                }
                else g.StandPond84(at-WorldData.Direction(face)*1.6f,at);
                bool began=Events16Begin(g,k,at,face,choice!=0);
                for(int i=0;i<180&&pending49;i++)yield return null;
                Civic124Check(began&&events16LiveOn&&events16Kind==k,"published "+q.Id);
                if(!events16LiveOn)continue;
                if(choice!=0)forced84=false;
                yield return Civic124Route(g,q,choice==1);
                Events16Clear("fresh");
            }
        }

        IEnumerator Civic124Pair(Homecoming g,Civic124Story q,Vector2 at,float face){
            for(int second=0;second<2;second++){
                bool lead=(Valley.Has("-coop16Host")||Valley.Has("-civic124First"))==(second==0);
                int sync=10+((q.kind-40)*2+second)*5;
                Forget84();
                int before=g.StreetCash;
                g.StandPond84(at+(lead?-WorldData.Direction(face)*1.5f:Vector2.right*185),at);
                yield return new WaitForSecondsRealtime(1);
                yield return g.SyncPond84(sync);
                if(lead)Events16Begin(g,q.kind,at,face,true);
                else{
                    yield return new WaitForSecondsRealtime(2);
                    g.StandPond84(at-WorldData.Direction(face)*1.4f,at);
                }
                float deadline=Time.realtimeSinceStartup+18;
                while(!events16LiveOn&&Time.realtimeSinceStartup<deadline)yield return null;
                Civic124Check(events16LiveOn&&events16Kind==q.kind,"pair met");
                if(!events16LiveOn)yield break;
                forced84=false;
                yield return g.SyncPond84(sync+1);
                if(lead)Events16Help(g);
                int done=-1;
                deadline=Time.realtimeSinceStartup+95;
                while(events16LiveOn&&Time.realtimeSinceStartup<deadline){
                    int p=events16Phase;
                    bool first=q.kind==40?p==3:p==2;
                    bool next=q.kind==40?p==6:q.kind==41?p==4:p is 5 or 6;
                    if(p!=done&&(lead?first:next||p==8)){
                        var station=q.kind==42&&first?q.Point(second==0?-2.7f:2.7f,-.9f):events16Mark;
                        if(q.kind!=41||p==8)station-=(events16Home-events16At).normalized*.85f;
                        g.StandPond84(station,events16At);
                        yield return new WaitForSecondsRealtime(.52f);
                        if(p!=events16Phase||!q.Reach(g))continue;
                        if(lead)Events16Help(g);
                        else g.Coop29Assist(coop29Mirror,p==8?second:0,0);
                        done=p;
                    }
                    if(p==11||p==12){
                        yield return Civic124Shot(g,q,"pair-"+second+"-"+g.SceneSeat42);
                        break;
                    }
                    yield return null;
                }
                deadline=Time.realtimeSinceStartup+14;
                while((events16LiveOn||!Done84(q.kind))&&Time.realtimeSinceStartup<deadline)yield return null;
                int pay=q.Reward(second==0?Prize.Answer1:Prize.Answer2,0);
                Civic124Check(!events16LiveOn&&Done84(q.kind)&&g.StreetCash-before==pay,"pair payout "+pay);
                yield return g.SyncPond84(sync+2);
            }
        }

        IEnumerator Civic124Run(){
            float deadline=Time.realtimeSinceStartup+120;
            while(!events16Ready||!Events16FolkReadyNow){
                if(Time.realtimeSinceStartup>=deadline){Civic124Check(false,"cast load");Application.Quit(3);yield break;}
                yield return null;
            }
            var g=events16Game;
            bool pair=Valley.Has("-coop16Host")||Valley.Has("-coop16Join");
            g.SetupPond84(pair);
            if(!pair)Valley.RequestHour(14,true);
            if(pair){
                deadline=Time.realtimeSinceStartup+80;
                while(!g.PairPond84&&Time.realtimeSinceStartup<deadline)yield return null;
                if(!g.PairPond84){Civic124Check(false,"connect");Application.Quit(3);yield break;}
            }
            string original=Homecoming.U4Save.Get(Quest84Key);
            int cash=g.StreetCash;
            Civic124Table();
            for(int k=40;k<=42;k++){
                var q=(Civic124Story)Quest84Of(k);
                yield return g.VisitPond84(q.Seed);
                bool found=false;
                for(int i=0;i<56&&!found;i++){
                    found=q.Survey(g,1,false);
                    yield return null;
                }
                Civic124Check(found,"dry street site "+q.Id);
                if(!found)continue;
                q.Place(g,out var at,out float face);
                if(pair)yield return Civic124Pair(g,q,at,face);
                else yield return Civic124Solo(g,q,at,face);
            }
            Events16Clear("fresh");
            if(g.StreetCash!=cash)g.StreetPay(cash-g.StreetCash,"Civic probe reset");
            Homecoming.U4Save.Set(Quest84Key,original);
            Forget84();Load84();Homecoming.U4Save.Flush();
            Debug.Log($"PROBE {(Civic124Failures==0?"PASS":"FAIL")} civic124 failures={Civic124Failures}");
            Application.Quit(Civic124Failures==0?0:3);
        }
    }
}
#endif
