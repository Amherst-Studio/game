#if AMHERST_TESTS
using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal IEnumerator Season127Photo(string name)=>Shot(name);
    }

    public sealed partial class Events16Host
    {
        abstract partial class Season127Story
        {
            internal bool OnStage=>ready&&root&&root.gameObject.activeSelf;
            internal bool FinaleShown(bool other){
                if(!OnStage||high!=low||parts.Count!=high||!source)return false;
                foreach(var r in imported)if(!r||!r.GetComponent<MeshFilter>().sharedMesh)return false;
                foreach(var cue in cues)if(cue!=null&&(!cue.isDone||!cue.asset))return false;
                return kind switch{
                    53=>parts["Harness"].gameObject.activeSelf==other&&parts["Case"].gameObject.activeSelf!=other,
                    54=>parts["Ribbon"].gameObject.activeSelf==other&&parts["WallR"].localRotation==Quaternion.identity&&
                        parts["WallL"].localRotation==Quaternion.identity&&host.events20Cars[0].parked&&host.events20Cars[0].type==Cars18.Van,
                    _=>parts["Tea"].gameObject.activeSelf==other&&parts["StoolR"].gameObject.activeSelf!=other&&
                        !parts["Column"].gameObject.activeSelf&&parts["Cart"].localPosition.x==(other?2.07f:0)
                };
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Season127Probe(){
            if(!Valley.Probe("-season127Probe")||Valley.Headless)return;
            Events16Boot();
            Live.events16Probe=true;
            Live.StartCoroutine(Live.Season127Run());
        }
        int season127Failures;
        void Season127Check(bool ok,string message){
            if(!ok)season127Failures++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} season127 {message} kind={events16Kind} phase={events16Phase} t={events16Play:F1}");
        }
        void Season127Distances(Homecoming g,int own,Vector2 at){
            void Distance(string name,Vector2 point){
                float d=Vector2.Distance(point,at);
                Season127Check(d>=25,$"{name} {d:F2} m");
            }
            foreach(var shop in Shops15Places.All)Distance(shop.name,shop.door);
            foreach(var lot in Homecoming.dealers124){
                Distance(lot.name,lot.center);
                Season127Check(!lot.InRow(at,25),lot.name+" lot perimeter");
            }
            if(g.Routes124Stop(out var stop,out _))Distance("45 stop",stop);
            for(int k=20;k<=55;k++){
                var other=Quest84Of(k);
                if(other is StoryPond84 pond)Distance(other.Id,pond.ProbeCenter);
                if(other is StoryCampus124 campus&&float.IsFinite(campus.Center(g).x))Distance(other.Id,campus.Center(g));
                if(other is ShowExhibits124 show)Distance(other.Id,show.Seed);
                if(k!=own&&other is Civic124Story civic)Distance(other.Id,civic.Seed);
            }
        }
        IEnumerator Season127Picture(Homecoming g,Season127Story q,string label){
            float distance=q.kind==53?6.5f:5.2f;
            var aim=g.Events20ProbeAt(events16At,label=="arrival"&&q.kind==53?1.7f:1.08f);
            var eye=g.Events20ProbeAt(q.Point(-1.52f,distance),q.kind==55?3.28f:2.15f);
            g.HoldCamera(eye,aim,49);
            for(int i=0;i<5;i++)yield return null;
            Season127Check(q.OnStage&&g.Events16CastShown==2&&!g.Cover42(aim),q.Id+" "+label+" cast and display");
            yield return g.Season127Photo(q.Id+"-"+label);
            g.ReleaseCamera();
        }
        static int Season127Pay(int kind,bool other)=>kind switch{53=>other?19:16,54=>other?22:20,_=>other?24:26};

        IEnumerator Season127Solo(Homecoming g,Season127Story q,Vector2 at,float face){
            int k=q.kind;
            for(int pass=-3;pass<=1;pass++){
                Events16Clear("fresh");Forget84();
                int cash=g.StreetCash;
                bool other=pass==1;
                g.StandPond84(at+WorldData.Direction(face)*176,at);
                if(pass==0)Season127Check(q.Weight(g,0,13,0,0)>0,"eligible unseen");
                bool began=Events16Begin(g,k,at,face,false);
                for(int i=0;i<240&&pending49;i++)yield return null;
                Season127Check(began&&events16LiveOn&&!forced84,q.Id+" unforced start");
                if(!events16LiveOn)yield break;
                g.StandPond84(events16Mark,at);
                Events16LiveTick(g,.05f);
                if(pass==-3){
                    for(int i=0;i<600&&!q.OnStage;i++)yield return null;
                    yield return Season127Picture(g,q,"arrival");
                    yield return Events128Approach(g,q.Id,WorldData.Direction(face));
                }
                Season127Check(q.Reach(g)&&!q.HasAlt&&q.Prompt(g).Contains("{Use}"),"offer");
                Civic124Press(g);
                Season127Check(events16Joined&&events16Phase==1&&events16Limit==120,"join");
                if(pass<0){
                    if(pass==-3)Harm84(g,1,5);
                    if(pass==-2)g.StandPond84(at+Vector2.right*39,at);
                    if(pass==-1)events16Play=119.99f;
                    if(events16LiveOn)Events16LiveTick(g,.05f);
                    Season127Check(!events16LiveOn&&Wait84(k)>1190&&!Done84(k)&&g.StreetCash==cash&&!q.OnStage,"interruption "+pass);
                    events20LastAt[k]-=1201;
                    Season127Check(!Events20TooSoon(k),"retry");
                    continue;
                }
                Civic124Step(g,11,2);
                int side=other?1:-1;
                g.StandPond84(q.End(side),at);
                Season127Check(events16Phase==2&&q.Reach(g),"either end");
                Civic124Press(g);
                int next=other?6:5;
                Civic124Step(g,6,next);
                Events16Help(g);Events16Alt(g);
                Season127Check(events16Phase==next&&!q.Reach(g),"same station ignored");
                if(other){
                    g.coop29Helper=q.End(-side);
                    try{Events16Help(g);}finally{g.coop29Helper=null;}
                }else{
                    g.StandPond84(q.End(-side),at);Civic124Press(g);
                }
                Season127Check(events16Phase==7&&!q.HasAlt,"other end locked");
                Civic124Step(g,3);
                if(!other)yield return Season127Picture(g,q,"mechanism");
                Civic124Step(g,9,8);
                if(events16Phase!=8){Season127Check(false,"decision reached");continue;}
                g.StandPond84(events16Mark,at);
                Season127Check(q.HasAlt&&q.Prompt(g).Contains("Hold {Use}"),"choice");
                Civic124Press(g,other);
                Events16Alt(g);Events16Help(g);
                Season127Check(events16Phase==(other?10:9)&&!q.HasAlt&&!q.Reach(g),"simultaneous choice locked");
                Civic124Step(g,3.35f);
                yield return Season127Picture(g,q,other?"B-action":"A-action");
                Civic124Step(g,3,other?12:11);
                Civic124Step(g,1.75f);
                Season127Check(events16LiveOn&&g.StreetCash==cash&&events16Play>=27,"reply before payout");
                yield return Season127Picture(g,q,other?"B":"A");
                Season127Check(q.FinaleShown(other),"final poses, paired meshes and sounds");
                Civic124Step(g,4);
                int pay=Season127Pay(k,other);
                Season127Check(!events16LiveOn&&events16Near==""&&!q.OnStage&&events16FolkN==0&&events16PropN==0&&!events20Cars[0].on,"clean exit");
                Season127Check(events16Play>=30&&events16Play<=120&&Done84(k)&&g.StreetCash-cash==pay,"one payout "+pay);
                Forget84();Load84();
                Season127Check(Done84(k)&&Closed84(k)&&g.StreetCash-cash==pay&&q.Reward(Prize.None,0)==0&&
                    Events16Reward(k,other?Prize.Answer2:Prize.Answer1,777,null)==pay,"reload and server award");
            }
        }

        IEnumerator Season127Pair(Homecoming g,Season127Story q,Vector2 at,float face){
            for(int pass=0;pass<2;pass++){
                bool lead=(Valley.Has("-coop16Host")||Valley.Has("-season127First"))==(pass==0);
                int sync=20+(q.kind-53)*8+pass*4;
                Forget84();
                int before=g.StreetCash;
                g.StandPond84(at+Vector2.right*(lead?1:185),at);
                yield return g.SyncPond84(sync);
                if(lead)Events16Begin(g,q.kind,at,face,true);
                float deadline=Time.realtimeSinceStartup+20;
                while(!events16LiveOn&&Time.realtimeSinceStartup<deadline)yield return null;
                if(!events16LiveOn){Season127Check(false,"lease");yield break;}
                forced84=false;
                g.StandPond84(lead?events16Mark:q.End(1),events16At);
                yield return g.SyncPond84(sync+1);
                if(lead)Events16Help(g);
                int sent=-1;
                deadline=Time.realtimeSinceStartup+96;
                while(events16LiveOn&&Time.realtimeSinceStartup<deadline){
                    int p=events16Phase;
                    if(p!=sent&&(lead?p==2:p is 5 or 6 or 8)){
                        var spot=p==2?q.End(pass==0?-1:1):events16Mark;
                        g.StandPond84(spot,events16At);
                        yield return new WaitForSecondsRealtime(.65f);
                        if(events16Phase!=p||!q.Reach(g))continue;
                        if(lead)Events16Help(g);
                        else g.Coop29Assist(coop29Mirror,p==8?pass:0,0);
                        sent=p;
                    }
                    if(p is 11 or 12){
                        yield return Season127Picture(g,q,"pair-"+pass+"-"+g.SceneSeat42);
                        Season127Check(q.FinaleShown(pass==1),"shared ending");
                        break;
                    }
                    yield return null;
                }
                deadline=Time.realtimeSinceStartup+14;
                while((events16LiveOn||!Done84(q.kind))&&Time.realtimeSinceStartup<deadline)yield return null;
                Season127Check(!events16LiveOn&&Done84(q.kind)&&g.StreetCash-before==Season127Pay(q.kind,pass==1),"pair payout");
                yield return g.SyncPond84(sync+2);
            }
        }

        IEnumerator Season127Run(){
            float until=Time.realtimeSinceStartup+120;
            while((!events16Ready||!events16Game.Events16FolkReady)&&Time.realtimeSinceStartup<until)yield return null;
            if(!events16Ready||!events16Game.Events16FolkReady){Season127Check(false,"cast ready");Application.Quit(3);yield break;}
            var g=events16Game;
            bool pair=Valley.Has("-coop16Host")||Valley.Has("-coop16Join");
            g.SetupPond84(pair);
            if(pair){
                until=Time.realtimeSinceStartup+80;
                while(!g.PairPond84&&Time.realtimeSinceStartup<until)yield return null;
                if(!g.PairPond84){Season127Check(false,"pair ready");Application.Quit(3);yield break;}
            }
            string save=Homecoming.U4Save.Get(Quest84Key);
            int cash=g.StreetCash,rep=events16Rep,prior=Civic124Failures;
            for(int k=53;k<=55;k++){
                var q=(Season127Story)Quest84Of(k);
                yield return g.VisitPond84(q.Seed);
                for(int i=0;i<80&&!q.FindSite(g,2);i++)yield return null;
                if(!q.Place(g,out var at,out float face)){Season127Check(false,"no survey site "+q.Id);continue;}
                Season127Check(Foot42(g,at)&&q.Weight(g,0,13,2,0)==0,$"{q.Id} dry site {at}");
                Season127Distances(g,k,at);
                if(pair)yield return Season127Pair(g,q,at,face);
                else yield return Season127Solo(g,q,at,face);
            }
            Events16Clear("fresh");
            if(g.StreetCash!=cash)g.StreetPay(cash-g.StreetCash,"Season probe reset");
            Events16SetRep(rep);
            Homecoming.U4Save.Set(Quest84Key,save);Forget84();Load84();Homecoming.U4Save.Flush();
            season127Failures+=Civic124Failures-prior;
            Debug.Log($"PROBE {(season127Failures==0?"PASS":"FAIL")} season127 failures={season127Failures}");
            Application.Quit(season127Failures==0?0:3);
        }
    }
}
#endif
