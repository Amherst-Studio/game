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
                float hour=Valley.Hour;var before=walking?parked:player;int stage=0,picture=0;float next=0,began=Time.realtimeSinceStartup;
                bool early=false,skippedFilm=false,skippedBus=false,tail=false;double length=0;
                Save();
                OpeningPlay(saved?JsonUtility.FromJson<Progress>(U4Save.Get(SaveKey)):null);
                Line(openingOn&&cleanFrame&&Intro30Covers,(film?"film":"logo")+" starts at once");
                while(openingOn&&Time.realtimeSinceStartup-began<200){
                    if(Intro30Covers){
                        early|=schoolTime>0;
                        if(intro30Video&&intro30Video.isPlaying){stage|=1;length=intro30Video.length;}
                        if(intro30Studio!=null)stage|=4;
                        if(skip&&!skippedFilm&&intro30Started&&Time.realtimeSinceStartup-began>1.5f){
                            skippedFilm=true;
                            yield return Intro30Twice(keys,(pass,what)=>Line(pass,what));
                        }
                    }else if(Intro30Playing&&intro30Sound&&intro30Sound.isPlaying)tail=true;
                    if(schoolTime>1)stage|=2;
                    if(skip&&!skippedBus&&schoolTime>4){
                        skippedBus=true;
                        yield return Intro30Twice(pad,(pass,what)=>Line(pass,what));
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
                    Line(!walking&&Vector2.Distance(player,before)<3,"returns to the saved place",$"{Vector2.Distance(player,before):F2} m off");
                    Line(Mathf.Abs(Mathf.DeltaAngle(Valley.Hour*15,hour*15))<6,"returns to the saved hour",$"{hour:F2} and {Valley.Hour:F2}");
                }else Line(walking&&Vector2.Distance(parked,SchoolBay)<1&&!town.Blocked(player,.24f),"new game goes on at the school");
                Line(JsonUtility.FromJson<Progress>(U4Save.Get(SaveKey)).opening,"will not play again by itself");
                yield return new WaitForSecondsRealtime(6);
                if(saved){page=3;yield return Settle(20);yield return end;SchoolFrame(95);page=0;}
            }
            intro30Root=null;
            // Walk up to the first three people with a mission: each must introduce it once, and then ask.
            int met=0,asked=0,offered=0;
            for(int i=0;missions13Starts!=null&&i<missions13Starts.Length&&offered<3;i++){
                if(!Missions13Waiting(i)||!missions13.CanStart(i))continue;
                offered++;
                var side=new Vector2(0,2.6f);
                for(int k=0;k<8&&town.Blocked(missions13Starts[i]+side,.3f);k++)side=new Vector2(Mathf.Sin(k*.785f),Mathf.Cos(k*.785f))*2.6f;
                Place(missions13Starts[i]+side,Heading(-side));walking=true;parked=player+new Vector2(9,9);
                bool seen=false;
                for(float t=0;t<14&&!(seen&&introShotIndex<0);t+=Time.unscaledDeltaTime){
                    if(!seen&&introShotIndex==i){
                        seen=true;met++;
                        yield return new WaitForSecondsRealtime(.6f);yield return end;SchoolFrame(300+i*2);
                    }
                    yield return null;
                }
                if(missions13Offer>=0)asked++;
                yield return end;SchoolFrame(301+i*2);
                missions13Offer=-1;
            }
            Line(offered>0&&met>0,"mission introductions",$"{met} of {offered} shown, {asked} then asked");
            Debug.Log("AMHERST opening probe done: "+(passed?"0 failed":"FAILED"));
            Application.Quit(passed?0:3);
        }
    }
}
#endif
