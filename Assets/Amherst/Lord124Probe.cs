#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool Lord124Fitted=>lord124Skin&&lord124Skin.sharedMesh==lord124Kit.parts[0].near&&
            lord124Actor.person.skin.sharedMesh==lord124Kit.parts[1].near&&lord124Hat?.filter&&lord124Hat.filter.sharedMesh;
        internal int Lord126Triangles(bool far){
            int sum=0;
            for(int i=0;i<3;i++){
                var pair=lord124Kit.parts[i];
                var mesh=far?pair.far:pair.near;
                for(int sub=0;sub<mesh.subMeshCount;sub++)sum+=(int)mesh.GetIndexCount(sub)/3;
            }
            return sum;
        }
        internal void Lord124Restore(string hat){
            U4Save.Set(Lord124HatKey,hat);lord124Wear=-1;
        }
    }

    public sealed partial class Events16Host
    {
        IEnumerator RunLord124(){
            int errors=0;
            void Check(bool pass,string what){
                if(!pass)errors++;
                Debug.Log($"PROBE {(pass?"PASS":"FAIL")} lord124 {what}");
            }
            float end=Time.realtimeSinceStartup+140;
            while(!events16Ready||!Events16FolkReadyNow){
                if(Time.realtimeSinceStartup>=end){Check(false,"load");Application.Quit(3);yield break;}
                yield return null;
            }
            events16Probe=true;
            var g=events16Game;
            string original=Homecoming.U4Save.Get(Quest84Key);
            string hat=Homecoming.U4Save.Get("amherst.lord124.tricorn");
            int cash=g.StreetCash,rep=events16Rep;
            g.Lord124Restore(null);
            Events16Clear("fresh");Forget84();
            var q=Quest84Of(Lord124Kind);
            Check(q is Lord124&&q.kind==52,"kind 52");
            for(int k=40;k<52;k++)if(Quest84Of(k)==null)Check(Closed84(k),"reserved "+k);
            int[] amounts={30,16,20,12,25};
            IEnumerator Picture(string name,Vector2 target,float h=1.17f){
                var aim=g.Events20ProbeAt(target,h);
                g.HoldCamera(g.Events20ProbeAt(target+new Vector2(1.2f,h<.3f?.48f:3.2f),h+.58f),aim,43);
                for(int i=0;i<4;i++)yield return null;
                yield return new WaitForEndOfFrame();
                var dir=Environment.GetEnvironmentVariable("AMHERST_OUTPUT")??Application.temporaryCachePath;
                Directory.CreateDirectory(dir);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir,"lord124-"+name+".png"));
                var screen=Valley.Cam.WorldToViewportPoint(aim);
                Check(screen.z>0&&Mathf.Abs(screen.x-.5f)<.3f&&!g.Cover42(aim),name+" visible");
                yield return null;yield return null;
                g.ReleaseCamera();
            }
            Valley.RequestHour(13,true);
            for(int run=-2;run<6;run++){
                int route=run==5?4:run;
                q.Place(g,out var at,out float face);
                g.Teleport(at+Vector2.up*8,0);g.Events16OnFoot();
                for(int i=0;i<32;i++)yield return null;
                g.StandOdd84(at+Vector2.up*(route==-2?100:2),at);
                int before=g.StreetCash;
                bool begin=Events16Begin(g,Lord124Kind,at,face,true);
                TrackOdd84();
                Check(begin&&Foot42(g,at),"site "+at);
                if(!begin)break;
                if(route==-2){
                    UntilOdd84(g,()=>events16Age>=55,57);
                    g.StandOdd84(at+Vector2.up*12,at);
                    Events16LiveTick(g,.05f);
                    Check(events16Age<1&&idle42<1&&events16Say==Lord124Lines[0].text,"slow approach");
                    UntilOdd84(g,()=>events16Say==Lord124Lines[16].text,45);
                    Check(events16LiveOn&&events16Say==Lord124Lines[16].text,"full greeting");
                }
                for(int i=0;i<180&&!g.Lord124Fitted;i++)yield return null;
                Check(g.Lord124Fitted,"skin, wig and hat");
                if(run==-2&&g.Lord124Fitted){
                    Check(g.Lord126Triangles(false)<=45000,"near budget");
                    Check(g.Lord126Triangles(true)<=6000,"far budget");
                }
                UntilOdd84(g,()=>events16Folk[0].travel>3.2f,5);
                g.StandOdd84(events16Folk[0].at+Vector2.up*2,at);
                yield return Picture("arrival-"+(run+2),events16Folk[0].at);
                Events16Help(g);
                Check(events20Asking,"reply");
                if(route<0){
                    if(route==-2){
                        g.StandOdd84(at+Vector2.up*40,at);
                        Events16LiveTick(g,.05f);
                    }else{
                        float hp=health84[1];
                        Harm84(g,1,12);
                        Check(health84[1]<hp&&events16Folk[1].act84==27,"resident hurt");
                    }
                    Check(events16LiveOn&&!events20Asking&&events16Say==Lord124Lines[53].text,"failure line stays live");
                    UntilOdd84(g,()=>!events16LiveOn,6);
                    Save84();Forget84();Load84();
                    Check(Lord124Mask==0&&Wait84(Lord124Kind)>1190&&before==g.StreetCash,"failure cooldown");
                    events20LastAt[Lord124Kind]-=1201;
                    Check(!Events20TooSoon(Lord124Kind),"retry");
                    continue;
                }
                if(run==4){
                    int standing=events16Rep;
                    Harm84(g,0,120);
                    UntilOdd84(g,()=>events16Phase==Lord124.Vanish&&events16Folk[0].act84==5,20);
                    Check(events16LiveOn&&events16Phase==Lord124.Vanish,"repeat flash");
                    UntilOdd84(g,()=>!events16LiveOn,8);
                    Check(!events16LiveOn&&events16Rep==standing&&g.StreetCash==before&&Lord124Mask==15,"repeat is neutral");
                    events20LastAt[Lord124Kind]=-9999;
                    continue;
                }
                // Each prior first choice has been removed from the list.
                if(route==3)Harm84(g,0,120);
                else Events20Answer(g,0);
                if(route==0){
                    for(int step=0;step<4;step++){
                        Check(events16Phase==Lord124.Shop+step,"order "+step);
                        g.StandOdd84(events16Mark,at);
                        Events16Help(g);
                    }
                }else if(route==1)UntilOdd84(g,()=>events16Folk[0].act84==3,10);
                else if(route==2)UntilOdd84(g,()=>events16Say==Lord124Lines[37].text,26);
                else if(route==4){
                    UntilOdd84(g,()=>events16Phase==Lord124.Search,4);
                    Check(Mathf.Abs((events16Mark-at).magnitude-100)<.01f&&Foot42(g,events16Mark),"watch 100 m");
                    g.StandOdd84(events16Mark+Vector2.up,events16Mark);
                    yield return Picture("watch",events16Mark,.06f);
                    Events16Help(g);
                    g.StandOdd84(events16Mark+Vector2.up,events16Mark);
                    Events16Help(g);
                }
                yield return Picture(Lord124Ids[route],events16Folk[0].at);
                UntilOdd84(g,()=>events16Phase==Lord124.Vanish&&events16Say==Lord124Lines[49+route%3].text,45);
                Check(events16LiveOn&&events16Folk[0].act84==5&&events16SayLeft>0,"last line stays live");
                UntilOdd84(g,()=>!events16LiveOn,6);
                Check(!events16LiveOn&&g.StreetCash-before==amounts[route],"payout "+route);
                Save84();Forget84();Load84();
                Check(Lord124Mask==(2<<route)-1&&g.Lord124Owned&&Wait84(Lord124Kind)>1190,"saved ending "+route);
                if(route==0)g.Lord124Toggle();
                Check(!g.Lord124Wearing,"hat stays off after first award");
                events20LastAt[Lord124Kind]=-9999;
                if(events16LiveOn)break;
            }
            Check(Done84(Lord124Kind)&&Events20TooSoon(Lord124Kind),"all five retired");
            Events16Clear("fresh");Forget84();Homecoming.U4Save.Set(Quest84Key,original);Load84();
            g.Lord124Restore(hat);events16Rep=rep;
            if(cash!=g.StreetCash)g.StreetPay(cash-g.StreetCash,"Probe");
            Events16Save();
            Debug.Log($"PROBE {(errors==0?"PASS":"FAIL")} lord124 errors={errors}");
            Application.Quit(errors==0?0:3);
        }
    }
}
#endif
