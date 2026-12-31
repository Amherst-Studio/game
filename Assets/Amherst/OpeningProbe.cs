#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

namespace Amherst
{
    // -amherstTest -openingProbe or -intro30Probe: the returning player (Intro30Probe.cs), then the opening exactly as
    // a normal start plays it: a saved game with the whole film, a new game without a film, a new game with both parts
    // skipped. Pictures go to the test folder.
    public sealed partial class Homecoming
    {
        bool openingProbe;
        // Numbers in place of pictures: a film under test may never be looked at elsewhere. Four times a second the
        // brightness, the change since the last look and the longest frame; around the end of the film's picture its sound.
        IEnumerator Opening30Look(int round){
            var frameEnd=new WaitForEndOfFrame();
            var last=new float[32*18];
            float began=Time.realtimeSinceStartup,next=0,worst=0,quietest=float.MaxValue;
            double was=-1,step=0;int heard=0;bool told=false;
            while(true){
                yield return frameEnd;
                worst=Mathf.Max(worst,Time.unscaledDeltaTime*1000);
                var v=intro30Video;
                if(!told&&v&&v.isPlaying&&v.time>Intro30PictureEnd-1.5){
                    intro30Sound.GetOutputData(intro30Samples,0);
                    float peak=0;foreach(float s in intro30Samples)peak=Mathf.Max(peak,Mathf.Abs(s));
                    quietest=Mathf.Min(quietest,peak);
                    if(was>=0)step=Math.Max(step,v.time-was);
                    was=v.time;heard++;
                    if(v.time>Intro30PictureEnd+1.5){
                        told=true;
                        Debug.Log(FormattableString.Invariant($"AMHERST sound30 round {round}: {heard} frames around {Intro30PictureEnd} s, quietest peak {quietest:F4}, longest step of the film clock {step*1000:F0} ms"));
                    }
                }
                float t=Time.realtimeSinceStartup-began;
                if(t<next)continue;
                next=t+.25f;
                var image=ScreenCapture.CaptureScreenshotAsTexture();
                float light=0,change=0;
                for(int y=0;y<18;y++)for(int x=0;x<32;x++){
                    float g=image.GetPixel((2*x+1)*image.width/64,(2*y+1)*image.height/36).grayscale;
                    light+=g;change+=Mathf.Abs(g-last[y*32+x]);last[y*32+x]=g;
                }
                Destroy(image);
                Debug.Log(FormattableString.Invariant($"AMHERST look30 round {round} at {t:F2} film {(Intro30Covers?1:0)} bus {schoolTime:F2} light {light/576:F3} change {change/576:F3} worst {worst:F0} ms"));
                worst=0;
            }
        }
        IEnumerator OpeningProbe(){
            bool passed=true;
            void Line(bool pass,string what,FormattableString numbers=null){
                passed&=pass;
                Debug.Log((pass?"PROBE PASS opening ":"PROBE FAIL opening ")+what+" "+(numbers==null?"":FormattableString.Invariant(numbers)));
            }
            yield return Settle(60);
            openingProbe=true;
            var end=new WaitForEndOfFrame();
            var keys=InputSystem.AddDevice<Keyboard>();
            var pad=InputSystem.AddDevice<Gamepad>();
            bool haveFilm=Intro30Folders();
            Line(haveFilm,"a test film is there");
            yield return Intro30Returning(haveFilm,keys,(pass,what)=>Line(pass,what));
            for(int round=0;round<3;round++){
                bool saved=round==0,film=round!=1&&haveFilm,skip=round==2;
                intro30Root=film?intro30With:intro30Without;intro30Peak=0;openingSeen=false;page=0;
                if(saved&&!walking)ToggleCar();
                var onFoot=player;
                float hour=Valley.Hour;var before=walking?parked:player;int stage=0,picture=0;float next=0,began=Time.realtimeSinceStartup;
                bool early=false,skippedFilm=false,skippedBus=false,tail=false;double length=0;
                Save();
                OpeningPlay(saved?JsonUtility.FromJson<Progress>(U4Save.Get(SaveKey)):null);
                var look=StartCoroutine(Opening30Look(round));
                Line(openingOn&&cleanFrame&&Intro30Covers,(film?"film":"logo")+" starts at once");
                while(openingOn&&Time.realtimeSinceStartup-began<200){
                    if(Intro30Covers){
                        early|=schoolTime>0;
                        if(intro30Video&&intro30Video.isPlaying){stage|=1;length=intro30Video.length;}
                        if(intro30Studio!=null)stage|=4;
                        if(skip&&!skippedFilm&&intro30Started&&Time.realtimeSinceStartup-began>1.5f){
                            skippedFilm=true;
                            yield return IntroHold72(keys,(pass,what)=>Line(pass,what));
                        }
                    }else if(Intro30Playing&&intro30Sound&&intro30Sound.isPlaying)tail=true;
                    if(schoolTime>1)stage|=2;
                    if(skip&&!skippedBus&&schoolTime>4){
                        skippedBus=true;
                        yield return IntroHold72(pad,(pass,what)=>Line(pass,what));
                    }
                    if(Time.realtimeSinceStartup>next){
                        next=Time.realtimeSinceStartup+(schoolTime>0?3:9);
                        yield return end;
                        SchoolFrame(round*100+picture++);
                    }
                    yield return null;
                }
                float took=Time.realtimeSinceStartup-began;
                yield return Settle(30);
                yield return new WaitForSecondsRealtime(1.3f);
                yield return end;SchoolFrame(round*100+90);
                StopCoroutine(look);
                Line(!openingOn&&!cleanFrame&&openingSeen&&Intro30Back,"gives the controls and the sound back",$"after {took:F1} s");
                Line(((stage&1)!=0)==film&&((stage&4)!=0)!=film,film?"film played, no logo":"logo shown, no film");
                Line(!early,"the bus waits under the "+(film?"film":"logo"));
                Line((stage&2)!=0,"bus scene played");
                if(film&&!skip){
                    Line(intro30Peak>.00001f,"film was heard");
                    if(length>Intro30PictureEnd+2)Line(tail,"film sound carries on over the bus");
                }
                if(skip){
                    Line(skippedFilm||!haveFilm,"skip 2, during the film: the bus follows");
                    Line(skippedBus&&schoolTime<SchoolLength,"skip 3, during the bus: hand-over",$"at {schoolTime:F1} s of the bus");
                }
                if(saved){
                    var restored=JsonUtility.FromJson<Progress>(U4Save.Get(SaveKey)).lives[traveler];
                    Line(walking&&Vector2.Distance(player,onFoot)<1&&Vector2.Distance(parked,before)<1&&
                         restored.onFoot&&Vector2.Distance(restored.map,onFoot)<1&&Vector2.Distance(restored.car,before)<1,
                         "replay preserves walker and parked car in the next save");
                    Line(Mathf.Abs(Mathf.DeltaAngle(Valley.Hour*15,hour*15))<6,"returns to the saved hour",$"{hour:F2} and {Valley.Hour:F2}");
                }else Line(walking&&Vector2.Distance(parked,SchoolBay)<1&&!town.Blocked(player,.24f),"new game goes on at the school");
                Line(JsonUtility.FromJson<Progress>(U4Save.Get(SaveKey)).opening,"will not play again by itself");
                yield return new WaitForSecondsRealtime(6);
                if(saved){page=3;yield return Settle(20);yield return end;SchoolFrame(95);page=0;}
            }
            intro30Root=null;
            // The choices should already be live while the giver speaks.
            int met=0,asked=0,offered=0;
            for(int i=0;missions13Starts!=null&&i<missions13Starts.Length&&offered<3;i++){
                if(!Missions13Waiting(i)||!missions13.CanStart(i))continue;
                offered++;
                var side=new Vector2(0,2.6f);
                for(int k=0;k<8&&town.Blocked(missions13Starts[i]+side,.3f);k++)side=new Vector2(Mathf.Sin(k*.785f),Mathf.Cos(k*.785f))*2.6f;
                Place(missions13Starts[i]+side,Heading(-side));walking=true;parked=player+new Vector2(9,9);
                bool seen=false;
                for(float t=0;t<5&&!seen;t+=Time.unscaledDeltaTime){
                    if(!seen&&introShotIndex==i){
                        seen=true;met++;
                        yield return new WaitForSecondsRealtime(.6f);yield return end;SchoolFrame(300+i*2);
                    }
                    yield return null;
                }
                if(Intro278&&missions13Offer==i&&Count278==2)asked++;
                yield return end;SchoolFrame(301+i*2);
                Silence278();missions13Offer=-1;StopTalk32();
            }
            Line(offered>0&&met>0&&asked==met,"mission introductions",$"{met} of {offered} shown, {asked} in scene");
            Debug.Log("AMHERST opening probe done: "+(passed?"0 failed":"FAILED"));
            Application.Quit(passed?0:3);
        }
    }
}
#endif
