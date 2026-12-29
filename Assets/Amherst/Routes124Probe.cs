#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal void Routes124Setup(){
            SetupPond84(false);Pad16Page=0;stage46=Start46.Free;missions13?.Still(450);
        }
        internal bool Routes124BusNear(Vector2 at){
            foreach(var c in traffic)if(c.manners22.job==Job22.Bus&&(c.lane-at).sqrMagnitude<40*40)return true;
            return false;
        }
    }

    public sealed partial class Events16Host
    {
        abstract partial class Routes124Story
        {
            internal bool ProbeReady=>root&&root.activeSelf&&made==bone.Length;
            internal bool ProbeHidden=>!root||!root.activeSelf&&(!source||!source.isPlaying);
            internal bool ProbeEnding(bool second){
                if(!ProbeReady)return false;
                bool On(int i)=>bone[i].gameObject.activeInHierarchy;
                return kind switch{
                    43=>second?On(17)&&On(19)&&On(6):On(16)&&On(18)&&!On(6),
                    44=>second?!On(2)&&On(12)&&On(13):On(2)&&On(3)&&On(4),
                    _=>second?On(10)&&Actor(1).act84==19:On(7)&&On(8)&&!On(10)
                };
            }
        }

        int Routes124Errors;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Routes124Probe(){
            if(!Valley.Probe("-routes124Probe"))return;
            Events16Boot();Live.events16Probe=true;
            Live.StartCoroutine(Live.Routes124Run());
        }
        void Routes124Check(bool ok,string name){
            if(!ok)Routes124Errors++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} routes124 {name} phase={events16Phase} seconds={events16Play:F2}");
        }
        IEnumerator Routes124Picture(Homecoming g,string name,Vector2 focus,Vector2 side,float distance=5){
            string dir=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR")??
                Environment.GetEnvironmentVariable("AMHERST_OUTPUT")??Application.temporaryCachePath;
            Directory.CreateDirectory(dir);
            Vector3 aim=g.Events20ProbeAt(focus,1.1f);
            var view=side+new Vector2(side.y,-side.x)*.32f;
            g.HoldCamera(aim+new Vector3(view.x,.29f,-view.y)*distance,aim,51);
            for(int i=0;i<5;i++)yield return null;
            yield return new WaitForEndOfFrame();
            Routes124Check(!g.Cover42(aim),name+" clear view");
            ScreenCapture.CaptureScreenshot(Path.Combine(dir,name+".png"));
            yield return null;yield return null;
            g.ReleaseCamera();
        }
        void Routes124Press(Homecoming g,bool hold=false){
            Events16ProbePress();Events16ProbeHold(true);
            Events16ReadKeys(g,.05f);
            if(hold)for(int i=0;i<14;i++)Events16ReadKeys(g,.05f);
            Events16ProbeHold(false);Events16ReadKeys(g,.05f);
            events16ProbeTap=false;
        }
        void Routes124Wait(Homecoming g,int phase,float seconds=0){
            for(int i=0;i<600&&events16LiveOn&&(events16Phase!=phase||events16Prop[0].speed<seconds);i++)
                Events16LiveTick(g,.05f);
            Routes124Check(events16LiveOn&&events16Phase==phase,"reach "+phase);
        }
        IEnumerator Routes124Run(){
            float deadline=Time.realtimeSinceStartup+90;
            while(!Events16FolkReadyNow||!events16Ready){
                if(Time.realtimeSinceStartup>=deadline){Routes124Check(false,"startup");Application.Quit(3);yield break;}
                yield return null;
            }
            var g=events16Game;
            var original=Homecoming.U4Save.Get(Quest84Key);
            int rep=events16Rep,cash=g.StreetCash;
            var savedRep=Homecoming.U4Save.Get(Events16SaveKey);
            try{
                g.Routes124Setup();
                for(int k=43;k<=45;k++){
                    var story=(Routes124Story)Quest84Of(k);
                    bool found=false;
                    Vector2 at=default;float yaw=0;
                    if(k==43){
                        foreach(var road in g.TownData.roads){
                            if(road.name!="Henry Street")continue;
                            for(int i=1;i<road.points.Length&&!found;i++){
                                var p=road.points[i];
                                if(!g.Events16Resident(p)||(p-g.Events16Player).sqrMagnitude>75*75){
                                    g.Teleport(p,WorldData.Heading(p-road.points[i-1]));
                                    yield return new WaitForSecondsRealtime(1);
                                }
                                g.StandOdd84(p,p+p-road.points[i-1]);
                                found=story.ProbeSite(g,out at,out yaw);
                            }
                            if(found)break;
                        }
                        // The same survey also admits other wooded residential shoulders.
                        int visited=0;
                        foreach(var road in g.TownData.roads){
                            if(found||visited>=16)break;
                            if(road.points.Length<3||road.name=="Henry Street")continue;
                            int mid=road.points.Length/2;
                            var point=road.points[mid];
                            if(g.TownView.Woods30Cover(point)<.32f)continue;
                            visited++;
                            g.Teleport(point,WorldData.Heading(road.points[mid+1]-point));
                            yield return new WaitForSecondsRealtime(.6f);
                            found=story.ProbeSite(g,out at,out yaw);
                        }
                    }else if(k==44){
                        var trail=Routes124Local.trail;
                        for(int s=0;s<trail.Length-1&&!found;s++){
                            if(s is 1 or 5)continue;
                            var length=Vector2.Distance(trail[s],trail[s+1]);
                            for(float m=92;m<length&&!found;m+=165){
                                yield return g.VisitPond84(Vector2.Lerp(trail[s],trail[s+1],m/length));
                                for(int i=0;i<24&&!found;i++){
                                    found=story.ProbeSite(g,out at,out yaw);
                                    yield return null;
                                }
                            }
                        }
                    }else{
                        if(!g.Routes124Stop(out var seed,out _)){Routes124Check(false,"Campus South");continue;}
                        g.Teleport(seed,0);
                        for(int i=0;i<120&&!found;i++){
                            yield return null;
                            if(i%10==9)found=story.ProbeSite(g,out at,out yaw);
                        }
                    }
                    Routes124Check(found,story.Id+" dry strip "+at);
                    if(!found)continue;
                    var along=WorldData.Direction(yaw);var side=new Vector2(-along.y,along.x);
                    yield return g.VisitPond84(at+side*3);
                    yield return new WaitForSecondsRealtime(.6f);
                    for(int run=-3;run<2;run++){
                        Events16Clear("fresh");Forget84();
                        int before=g.StreetCash;
                        bool second=run==1;
                        string id=story.Id+(second?"-b":"-a");
                        // The second ending uses normal publication, cooldown and save rules.
                        if(second)g.StandOdd84(at-along*178,at);
                        else g.StandPond84(at+side*.6f-along,at);
                        bool started=Events16Begin(g,k,at,yaw,!second);
                        for(int i=0;i<128&&pending49;i++)ContinueLayout49(g);
                        Routes124Check(started&&events16LiveOn,id+" begin");
                        if(!events16LiveOn)continue;
                        g.StandPond84(at+side*.6f-along,at);
                        if(run==0){
                            float end=Time.realtimeSinceStartup+10;
                            while(!story.ProbeReady&&Time.realtimeSinceStartup<end)yield return null;
                            Routes124Check(story.ProbeReady,id+" ready");
                            yield return Routes124Picture(g,id+"-hook",at+along*(k==45?3.5f:1),side,k==45?9:6);
                            yield return Events128Approach(g,story.Id,k==44?side*6-along*39:side);
                        }
                        Routes124Press(g);
                        Routes124Check(events16Joined&&events16Phase==1&&events16Limit==120,id+" join");
                        if(!events16Joined)continue;
                        if(run<0){
                            if(run==-3)Harm84(g,0,6);
                            else if(run==-2){
                                g.StandOdd84(at+side*320,at);Events16LiveTick(g,.05f);
                            }else{events16Play=119.99f;Events16LiveTick(g,.05f);}
                            Routes124Check(!events16LiveOn&&!Done84(k)&&g.StreetCash==before&&story.ProbeHidden,
                                id+" no pay after "+(run==-3?"hit":run==-2?"leaving":"timeout"));
                            continue;
                        }
                        if(k==43){
                            Routes124Wait(g,2);
                            if(!second){Routes124Wait(g,3);Routes124Wait(g,2,2);}
                            Routes124Press(g);
                            Routes124Wait(g,5);
                            Routes124Check(!story.Reach(g),id+" wrong station");
                            g.StandOdd84(events16Mark+side,events16Mark);Routes124Press(g);
                            Routes124Wait(g,8,2);
                            g.StandOdd84(events16Mark+side,events16Mark);
                            yield return Routes124Picture(g,id+"-fork",at,side,2.5f);
                            Routes124Press(g);
                        }else if(k==44){
                            Routes124Wait(g,2);
                            g.StandOdd84(events16Mark+side,events16Mark);Routes124Press(g);
                            Routes124Wait(g,6);
                            if(!second){Routes124Wait(g,7);Routes124Wait(g,8);}
                            g.StandOdd84(events16Mark+side,events16Mark);
                            yield return Routes124Picture(g,id+"-post",events16Mark,side);
                            Routes124Press(g);
                        }else{
                            Routes124Wait(g,3);
                            g.Routes124Stop(out var wait,out var toward);
                            float until=Time.realtimeSinceStartup+(second?35:15);
                            while(g.Routes124BusNear(wait)!=second&&Time.realtimeSinceStartup<until)yield return null;
                            Routes124Check(g.Routes124BusNear(wait)==second&&Vector2.Dot(wait-at,toward)>4,
                                id+(second?" passing bus":" empty stop"));
                            g.StandOdd84(events16Mark+side,events16Mark);Routes124Press(g);
                            story.Use(g);
                            Routes124Check(events16Phase==4,id+" single reveal");
                            Routes124Wait(g,5);
                            yield return Routes124Picture(g,id+"-fare",events16Mark,side,3.6f);
                        }
                        Routes124Wait(g,24);
                        if(!events16LiveOn)continue;
                        var target=events16Mark;
                        g.StandOdd84(target+side*1.25f+along*1.2f,target);
                        var prompt=story.Prompt(g);
                        Routes124Check(story.HasAlt&&prompt.Contains("{Use}")&&!Pad16.Text(prompt).Contains("{Use}"),
                            id+" tap or hold, layout "+Pad16Hints.Stamp);
                        Routes124Check(System.Text.Encoding.UTF8.GetByteCount(events16Say+events16Who+prompt+events16GoalLine)+10<255,
                            id+" shared words");
                        Routes124Press(g,second);
                        story.Use(g);story.Alt(g);
                        Routes124Check(events16Phase==(second?26:25)&&!story.HasAlt,id+" first choice wins");
                        if(k==45&&second){
                            Routes124Wait(g,26,2.1f);
                            yield return Routes124Picture(g,id+"-dive",at+along*9,side,5);
                        }
                        Routes124Wait(g,second?26:25,4.7f);
                        yield return Routes124Picture(g,id+"-end",at+along*(k==43?1.5f:k==44?15:6),side,k==45?9:6);
                        Routes124Check(story.ProbeEnding(second)&&events16SayLeft>0,id+" reply and tableau");
                        for(int i=0;i<210&&events16LiveOn;i++)Events16LiveTick(g,.05f);
                        Events16Help(g);
                        int pay=k==43?(second?18:22):k==44?(second?24:27):(second?20:16);
                        Routes124Check(!events16LiveOn&&story.ProbeHidden&&events16Near==""&&
                            g.StreetCash-before==pay&&events16Play>=30&&events16Play<120,
                            id+" one payment "+pay);
                        if(second){
                            Forget84();Load84();
                            Routes124Check(Done84(k)&&Events20TooSoon(k),id+" completed on reload");
                        }
                    }
                }
            }finally{
                g.ReleaseCamera();Events16Clear("fresh");Forget84();
                Homecoming.U4Save.Set(Quest84Key,original);Load84();events16Rep=rep;
                g.StreetPay(cash-g.StreetCash,"Routes probe");
                Homecoming.U4Save.Set(Events16SaveKey,savedRep);Homecoming.U4Save.Flush();
            }
            Debug.Log($"PROBE {(Routes124Errors==0?"PASS":"FAIL")} routes124 failures={Routes124Errors}");
            Application.Quit(Routes124Errors==0?0:3);
        }
    }
}
#endif
