#if AMHERST_TESTS
using System;
using System.Collections;
using UnityEngine;

// -pace17Probe (with -amherstTest, in a window): the choice of sync interval and the frame governor with
// invented numbers, then the running game resting and in a menu. "PROBE PASS <what>" or
// "PROBE FAIL <what> <numbers>", then quits.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        int pace17Fails;
        void Pace17Line(bool pass,string what,string numbers){
            if(!pass)pace17Fails++;
            Debug.Log(pass?"PROBE PASS "+what:"PROBE FAIL "+what+" "+numbers);
        }
        // A PC that needs 'cost' ms a frame and reports 'told' of them, for a while. Returns the changes of interval.
        static int Pace17Run(ref Pace17Cap c,float hz,float cost,float told,float seconds,float wobble=0){
            int changes=0;
            for(float t=0;t<seconds;){
                float swing=1+wobble*Mathf.Sin(t*2.1f);
                float shown=Mathf.Max(c.sync,Mathf.Ceil(cost*swing*hz/1000))*1000/hz;
                int was=c.sync;
                Pace17Step(ref c,hz,told*swing,shown,1,Pace17Slowest(hz),shown/1000);
                if(c.sync!=was)changes++;
                t+=shown/1000;
            }
            return changes;
        }
        static float Pace17Govern(float quality,ref float load,ref float clock,bool idle,float busy,float aim,float longest,float seconds){
            for(float t=0;t<seconds;t+=1f/60)
                quality=Mathf.Clamp(quality+Pace17Governor(ref load,ref clock,idle,busy,aim,longest,1f/60),.35f,1);
            return quality;
        }
        void Pace17Numbers(){
            float[] screens={60,90,100,120,144,165,240};
            int[] quick={1,1,1,1,1,1,1},middling={1,2,2,2,2,2,3},weak={2,3,3,4,4,4,4};
            for(int i=0;i<screens.Length;i++){
                float hz=screens[i],frame=1000/hz;
                var start=new Pace17Cap{sync=Mathf.Clamp(Mathf.RoundToInt(hz/60),1,4)};
                var fast=start;Pace17Run(ref fast,hz,3,3,40);
                var mid=start;Pace17Run(ref mid,hz,9,9,40);
                var slow=start;Pace17Run(ref slow,hz,21,21,40);
                Pace17Line(fast.sync==quick[i]&&mid.sync==middling[i]&&slow.sync==weak[i],$"pace17 interval {hz}",
                    $"3ms={fast.sync}/{quick[i]} 9ms={mid.sync}/{middling[i]} 21ms={slow.sync}/{weak[i]}");
                var back=slow;Pace17Run(ref back,hz,3,3,20);
                Pace17Line(back.sync==1,$"pace17 pace recovers {hz}",$"sync={back.sync}");
                // Right on the margin of the middling interval.
                var edge=start;Pace17Run(ref edge,hz,.8f*middling[i]*frame,.8f*middling[i]*frame,30,.08f);
                int moved=Pace17Run(ref edge,hz,.8f*middling[i]*frame,.8f*middling[i]*frame,120,.08f);
                Pace17Line(moved<=1,$"pace17 calm {hz}",$"changes={moved}");
                // The card is the limit and gives no time: only the late frames tell.
                var card=start;Pace17Run(ref card,hz,1.5f*frame,.3f*frame,300);
                int again=Pace17Run(ref card,hz,1.5f*frame,.3f*frame,100);
                Pace17Line(card.sync==2&&again<=2,$"pace17 card unknown {hz}",$"sync={card.sync} changes={again}");

                float even=start.sync*frame;Pace17Aims(hz,out float aim,out float longest);
                float load=0,clock=0;
                float q=Pace17Govern(1,ref load,ref clock,false,.6f*mid.sync*frame,aim,longest,60);
                Pace17Line(q>.999f,$"pace17 governor holds {hz}",$"quality={q:F2}");
                q=Pace17Govern(1,ref load,ref clock,true,3*even,aim,longest,60);
                q=Pace17Govern(q,ref load,ref clock,false,.6f*mid.sync*frame,aim,longest,10);
                Pace17Line(q>.999f,$"pace17 governor rest and menu {hz}",$"quality={q:F2}");
                q=Pace17Govern(1,ref load,ref clock,false,1.5f*even,aim,longest,30);
                Pace17Line(q<.5f,$"pace17 governor slow pc {hz}",$"quality={q:F2}");
                q=Pace17Govern(q,ref load,ref clock,false,.5f*even,aim,longest,150);
                Pace17Line(q>.999f,$"pace17 governor recovers {hz}",$"quality={q:F2}");
                // A weak PC whose work shrinks with the streets: it ends at about 60 with thinner ones, not at 30.
                var both=start;load=clock=0;q=1;int late=0;
                for(float t=0;t<240;){
                    float cost=even*(.45f+.6f*q),shown=Mathf.Max(both.sync,Mathf.Ceil(cost/frame))*frame;
                    int was=both.sync;
                    Pace17Step(ref both,hz,cost,shown,1,Pace17Slowest(hz),shown/1000);
                    q=Mathf.Clamp(q+Pace17Governor(ref load,ref clock,false,cost,aim,longest,shown/1000),.35f,1);
                    if(t>120&&both.sync!=was)late++;
                    t+=shown/1000;
                }
                Pace17Line(both.sync<=start.sync&&q>.35f&&q<.99f&&late==0,$"pace17 weak pc keeps 60 {hz}",$"sync={both.sync}/{start.sync} quality={q:F2} changes={late}");
            }
            // Recorded on a Mac at a steady 60: 1 to 3 ms of processor, 19.9 ms told by the card, 16.7 ms a frame.
            // Then a card that is late in earnest: an even slower pace with full streets.
            foreach(float hz in new[]{60f,120f}){
                Pace17Range(hz,true,out int fastest,out int slowest);
                int even=Mathf.RoundToInt(hz/60);Pace17Aims(hz,out float aim,out float longest);
                float Play(ref Pace17Cap c,float cpu,float shown,float seconds){
                    float load=0,clock=0,q=1;
                    for(float t=0;t<seconds;t+=shown/1000){
                        float work=Pace17Busy(cpu,0,1,Pace17CardTime(19.9f,true),out bool card);
                        Pace17Step(ref c,hz,work,shown,fastest,slowest,shown/1000);
                        if(!card&&shown>1.25f*c.sync*1000/hz)work=Mathf.Max(work,shown);      // as in Govern
                        q=Mathf.Clamp(q+Pace17Governor(ref load,ref clock,false,work,aim,longest,shown/1000),.35f,1);
                    }
                    return q;
                }
                var mac=new Pace17Cap{sync=even};
                float full=Play(ref mac,3,16.7f,120);
                Pace17Line(mac.sync==even&&full>.999f,$"pace17 mac keeps 60 {hz}",$"sync={mac.sync}/{even} quality={full:F2}");
                mac.calm=120;                                 // as while driving
                float thin=Play(ref mac,3,25,60);
                Pace17Line(mac.sync==even+1&&thin>.9f,$"pace17 mac slows down when late {hz}",$"sync={mac.sync}/{even} quality={thin:F2}");
            }
            foreach(float hz in screens){
                Pace17Range(hz,false,out int fastest,out int slowest);
                Pace17Line(fastest==1&&slowest==Pace17Slowest(hz)&&Pace17CardTime(19.9f,false)==19.9f,$"pace17 other systems unchanged {hz}",$"{fastest} to {slowest}");
            }
            float busy=Pace17Busy(33,27,2,.01f,out bool known);
            Pace17Line(Mathf.Abs(busy-6)<.01f&&!known,"pace17 waiting is not work",$"busy={busy} card={known}");
            busy=Pace17Busy(14,0,3,.01f,out known);
            Pace17Line(busy==14&&!known,"pace17 card .01 is unknown",$"busy={busy} card={known}");
            busy=Pace17Busy(14,4,3,19,out known);
            Pace17Line(busy==19&&known,"pace17 card time counts",$"busy={busy} card={known}");
            busy=Pace17Busy(0,0,0,0,out known);
            Pace17Line(busy==0&&!known,"pace17 no timing",$"busy={busy} card={known}");
        }
        IEnumerator Pace17Probe(){
            mute=true;
            Pace17Numbers();
            yield return Settle(60);
            paceDisplay=true;governorOff=false;lastSync=0;page=0;lastActivity=Time.realtimeSinceStartupAsDouble;
            yield return new WaitForSecondsRealtime(1);
            float before=Valley.Quality;
            yield return new WaitForSecondsRealtime(12);
            Pace17Line(Valley.Quality>=before-.001f&&pace17Resting&&lastSync==restSync,"pace17 game resting",
                $"quality={before:F2}->{Valley.Quality:F2} sync={lastSync} rest={restSync} busy={pace17Work:F1}");
            before=Valley.Quality;page=3;
            yield return new WaitForSecondsRealtime(8);
            Pace17Line(Valley.Quality>=before-.001f,"pace17 game menu",$"quality={before:F2}->{Valley.Quality:F2}");
            page=0;lastActivity=Time.realtimeSinceStartupAsDouble;
            yield return null;yield return null;
            Pace17Line(!pace17Resting&&QualitySettings.vSyncCount==driveSync,"pace17 game resumes",
                $"sync={QualitySettings.vSyncCount} drive={driveSync}");
            // Playing on, it must come to the interval that its work allows.
            float shownSum=0;int shownCount=0;
            for(float until=Time.realtimeSinceStartup+20;Time.realtimeSinceStartup<until;){
                lastActivity=Time.realtimeSinceStartupAsDouble;yield return null;
                if(until-Time.realtimeSinceStartup<5){shownSum+=Time.unscaledDeltaTime*1000;shownCount++;}
            }
            int fits=Pace17Fit(pace17Hz,pace17Cap.load,.8f,pace17Fastest,pace17Slowest);
            Pace17Line(driveSync<=(pace17Cap.calm>0?fits+1:fits),"pace17 game full pace",FormattableString.Invariant($"drive={driveSync} fits={fits} load={pace17Cap.load:F1} shown={shownSum/Mathf.Max(1,shownCount):F1} patience={pace17Cap.patience:F0} focus={Application.isFocused} background={Application.runInBackground}"));
            Debug.Log(FormattableString.Invariant($"AMHERST pace17 screen {pace17Hz:F0} Hz drive {driveSync} rest {restSync} busy {pace17Work:F2} ms card {pace17Card}"));
            float[] want={.7f,1,1.25f,1.5f};
            for(int i=0;i<4;i++){
                Gfx15Preset(gfx15,i);Gfx15Apply();
                yield return null;
                float got=town.Pace17TreeReach();
                // Without the new trees there is no distance to check.
                if(got>0)Pace17Line(gfx15On&&got==want[i],"pace17 trees "+Gfx15Presets[i],FormattableString.Invariant($"{got}"));
            }
            Debug.Log($"AMHERST pace17 probe done: {pace17Fails} failed");
            Application.Quit(pace17Fails==0?0:3);
        }
    }
}
#endif
