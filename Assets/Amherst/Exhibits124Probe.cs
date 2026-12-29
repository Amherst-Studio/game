#if AMHERST_TESTS
using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal IEnumerator Exhibits124Photo(string name)=>Shot(name);
    }

    public sealed partial class Events16Host
    {
        abstract partial class ShowExhibits124
        {
            internal bool Visible124=>root&&root.gameObject.activeSelf&&nHigh==nLow&&nHigh>0;
            internal Vector2 Station124=>Station;
            internal Vector3 Local124(string key)=>Part(key).localPosition;
            internal bool Shown124(string key)=>Part(key).gameObject.activeInHierarchy;
        }
        int exhibits124Failures;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Exhibits124Probe(){
            if(!Valley.Probe("-exhibits124Probe"))return;
            Events16Boot();Live.events16Probe=true;
            Live.StartCoroutine(Live.Exhibits124Run());
        }
        void Exhibits124Check(bool ok,string message){
            if(!ok)exhibits124Failures++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} exhibits124 {message}");
        }
        void Exhibits124Step(float seconds,int until=-1){
            // Accelerate the regular leader tick, including the subtitle timer normally owned by Update.
            for(int i=0;i<Mathf.RoundToInt(seconds*20)&&events16LiveOn&&events16Phase!=until;i++){
                events16SayLeft-=.05f;Events16LiveTick(events16Game,.05f);
            }
        }
        void Exhibits124Press(bool hold=false){
            Events16ProbePress();Events16ProbeHold(hold);
            for(int i=0;i<(hold?14:1);i++)Events16ReadKeys(events16Game,.05f);
            Events16ProbeHold(false);Events16ReadKeys(events16Game,.05f);
        }
        IEnumerator Exhibits124Snap(ShowExhibits124 q,string name){
            var g=events16Game;
            var at=events16At;
            var dir=WorldData.Direction(events16Prop[0].face);
            // Keep the player on the surveyed apron, clear of passing and parked cars.
            if(name!="point"){
                g.StandPond84(at+dir*1.85f+new Vector2(-dir.y,dir.x)*3.4f,at);
                g.HoldCamera(g.Events20ProbeAt(at+dir*6.3f,2.65f),g.Events20ProbeAt(at,1.1f),51);
            }
            float until=Time.realtimeSinceStartup+10;
            while(!q.Visible124&&events16LiveOn&&Time.realtimeSinceStartup<until)yield return null;
            yield return null;yield return null;
            Exhibits124Check(q.Visible124&&Events16BodiesShown==2,q.Id+" "+name+" cast and LODs");
            if(q.Visible124)yield return g.Exhibits124Photo(q.Id+"-"+name);
            if(name!="point")g.ReleaseCamera();
        }
        IEnumerator Exhibits124Run(){
            float start=Time.realtimeSinceStartup;
            while((!events16Ready||!events16Game.Events16FolkReady)&&Time.realtimeSinceStartup-start<90)yield return null;
            if(!events16Ready||!events16Game.Events16FolkReady){Exhibits124Check(false,"cast ready");Application.Quit(3);yield break;}
            var g=events16Game;g.SetupPond84(false);
            for(int k=49;k<=51;k++){
                var q=(ShowExhibits124)Quest84Of(k);
                yield return g.VisitPond84(q.Seed);
                if(!q.Survey(g,96)){Exhibits124Check(false,q.Id+" dry placement");continue;}
                q.Place(g,out var at,out float face);
                var front=WorldData.Direction(face);
                string id=q.Id;
                int before=g.StreetCash;
                Exhibits124Check(q.Reward(Prize.None,1)==0&&q.Reward(Prize.Complete,0)==0,id+" rejects unrelated prizes");
                for(int loss=0;loss<3;loss++){
                    g.StandPond84(at+front*4,at);
                    if(!Events16Begin(g,k,at,face,true)){Exhibits124Check(false,id+" trial offer");break;}
                    g.StandPond84(events16Mark+front,at);Exhibits124Press();
                    Exhibits124Check(events16Joined&&events16Phase==1,id+" join");
                    if(loss==0){g.StandPond84(at+front*31,at);Exhibits124Step(.1f);}
                    if(loss==1)Harm84(g,0,1);
                    if(loss==2){events16Play=119.95f;Exhibits124Step(.2f);}
                    Exhibits124Check(!events16LiveOn&&before==g.StreetCash&&events16Near==""&&!q.Visible124,id+" unpaid exit "+loss);
                    if(events16LiveOn)Events16Clear("probe");
                }
                for(int ending=0;ending<2;ending++){
                    bool other=ending==1;
                    // The second pass uses the real unseen layout and save path.
                    if(other){
                        done84.Remove(id);events20LastAt[k]=-6000;
                        bool eligible=q.Survey(g,96);
                        q.Place(g,out at,out face);front=WorldData.Direction(face);
                        g.StandPond84(at+front*172,at);
                        eligible=eligible&&q.Weight(g,0,12,0,0)>0;
                        Exhibits124Check(eligible,id+" daylight survey");
                        if(!eligible)continue;
                    }else g.StandPond84(at+front*5,at);
                    bool began=Events16Begin(g,k,at,face,!other);
                    for(int i=0;i<90&&pending49;i++)yield return null;
                    Exhibits124Check(began&&events16LiveOn&&events16Kind==k,id+" publish");
                    if(!events16LiveOn)continue;
                    if(!other){
                        yield return Exhibits124Snap(q,"offer");
                        yield return Events128Approach(g,q.Id,front);
                    }
                    before=g.StreetCash;
                    g.StandPond84(events16Mark+front,at);
                    Exhibits124Press();Exhibits124Step(10,2);
                    Exhibits124Check(events16Phase==2&&!q.HasAlt,id+" single action");
                    if(!events16LiveOn)continue;
                    g.StandPond84(events16Mark+front*.8f,at);Exhibits124Press();
                    if(k==49){
                        if(!other){
                            Exhibits124Step(18.4f);
                            Exhibits124Check(events16Phase==8,id+" droop");
                            yield return Exhibits124Snap(q,"droop");
                            Exhibits124Step(2);
                            g.StandPond84(events16Mark+front*.8f,at);Exhibits124Press();
                        }
                        Exhibits124Step(5,4);
                        for(int i=4;i<=6;i++){
                            g.StandPond84(events16Mark+front*.44f,at);
                            Exhibits124Step(1.3f);
                            Exhibits124Check(events16Phase==i+1,id+" carry "+i);
                        }
                        g.coop29Helper=events16Mark+front;
                        try{Events16Help(g);Events16Help(g);}finally{g.coop29Helper=null;}
                        Exhibits124Check(events16Phase==9,id+" helper serves once");
                        Exhibits124Step(7,20);
                    }else if(k==50){
                        Exhibits124Step(6,4);
                        if(!other){
                            Exhibits124Step(10.1f);
                            Exhibits124Check(events16Phase==5,id+" missed brake");
                            yield return Exhibits124Snap(q,"return");
                            Exhibits124Step(6,4);
                        }
                        g.StandPond84(events16Mark+front,at);Exhibits124Step(other?7.9f:3.9f);
                        Exhibits124Press();Exhibits124Press();
                        Exhibits124Check(events16Phase==(other?7:6),id+" catch "+ending);
                        Exhibits124Step(7,20);
                    }else{
                        var mat=(StrideExhibits124)q;
                        g.StandPond84(at+front*2,at);
                        for(int i=0;i<6;i++){
                            Exhibits124Step(5,4+2*i);
                            if(!other&&i==2){
                                g.StandPond84(mat.Print(3),at);Exhibits124Step(.2f);
                                Exhibits124Check(events16Phase==8&&events16Folk[1].act84==6,id+" missed print");
                                yield return Exhibits124Snap(q,"point");
                            }
                            if(other||i==2){
                                g.StandPond84(q.Station124-front*.65f,at);
                                Exhibits124Press();Exhibits124Press();
                            }else{
                                g.StandPond84(mat.Print(i),at);Exhibits124Step(.1f);
                            }
                            Exhibits124Check(events16Phase==5+2*i,id+" one stamp "+i);
                        }
                        Exhibits124Step(6,20);
                    }
                    if(!events16LiveOn||events16Phase!=20){
                        Exhibits124Check(false,id+" reaches choice");
                        if(events16LiveOn)Events16Clear("probe");
                        continue;
                    }
                    g.StandPond84(events16Mark+front*.8f,at);
                    Exhibits124Check(q.HasAlt&&Events16Reach(g)&&q.Prompt(g).Contains("Hold {Use}"),id+" two choices");
                    Exhibits124Press(other);
                    Events16Alt(g);Events16Help(g);
                    Exhibits124Check(events16Phase==21+ending&&!q.HasAlt,id+" first input wins");
                    Exhibits124Step(1.65f);
                    yield return Exhibits124Snap(q,other?"B-turn":"A-turn");
                    if(q.Visible124&&k==49)Exhibits124Check(q.Shown124("Wafer")==other&&(q.Local124("Flag").y>2.6f)!=other,id+" reveal order");
                    Exhibits124Step(6.6f);
                    yield return Exhibits124Snap(q,other?"B":"A");
                    if(q.Visible124&&k==50){
                        var destination=other?new Vector3(.96f,1.27f,1.18f):new Vector3(2.45f,1.22f,.18f);
                        Exhibits124Check(q.Shown124("Block")==other&&(q.Local124("Block")-destination).sqrMagnitude<.001f,id+" destination");
                    }
                    if(q.Visible124&&k==51){
                        for(int i=0;i<2;i++){
                            string key=(other?"Shoe":"Toe")+i;
                            var delta=q.Local124(key)-q.Local124("Print"+(i+4));
                            Exhibits124Check(q.Shown124(key)&&delta.sqrMagnitude<.001f,id+" heel "+i);
                        }
                    }
                    Exhibits124Step(5);
                    int expected=k==49?(other?23:20):k==50?(other?22:26):(other?23:25);
                    Exhibits124Check(!events16LiveOn&&g.StreetCash-before==expected&&!q.Visible124&&events16Near=="",id+" paid once "+expected);
                    Exhibits124Check(!events16LiveOn&&events16Play>=30&&events16Play<120,id+" duration "+events16Play);
                    if(events16LiveOn)Events16Clear("probe");
                    if(other){
                        Save84();done84.Remove(id);Load84();
                        Exhibits124Check(Done84(k)&&Closed84(k),id+" settled after reload");
                    }
                }
            }
            Debug.Log($"PROBE exhibits124 failures={exhibits124Failures}");
            Application.Quit(exhibits124Failures==0?0:3);
        }
    }
}
#endif
