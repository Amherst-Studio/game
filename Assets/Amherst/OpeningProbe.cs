#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // -amherstTest -openingProbe: the opening exactly as a normal start plays it, first for a saved game with the whole
    // film, then for a new game without the film. Pictures go to the test folder.
    public sealed partial class Homecoming
    {
        bool openingProbe,openingNoFilm;
        IEnumerator OpeningProbe(){
            bool passed=true;
            void Line(bool pass,string what,FormattableString numbers=null){
                passed&=pass;
                Debug.Log((pass?"PROBE PASS opening ":"PROBE FAIL opening ")+what+" "+(numbers==null?"":FormattableString.Invariant(numbers)));
            }
            yield return Settle(60);
            openingProbe=true;
            var end=new WaitForEndOfFrame();
            for(int round=0;round<2;round++){
                bool saved=round==0;
                openingNoFilm=!saved;openingSeen=false;page=0;
                float hour=Valley.Hour;var before=walking?parked:player;int stage=0,picture=0;float next=0,began=Time.realtimeSinceStartup;
                Save();
                OpeningPlay(saved?JsonUtility.FromJson<Progress>(U4Save.Get(SaveKey)):null);
                Line(openingOn&&cleanFrame,"starts at once");
                while(openingOn&&Time.realtimeSinceStartup-began<200){
                    if(squad!=null&&squad.isPlaying)stage|=1;
                    if(schoolTime>1)stage|=2;
                    if(Time.realtimeSinceStartup>next){
                        next=Time.realtimeSinceStartup+(schoolTime>0?3:9);
                        yield return end;
                        SchoolFrame(round*100+picture++);
                    }
                    yield return null;
                }
                float took=Time.realtimeSinceStartup-began;
                yield return Settle(30);
                yield return end;SchoolFrame(round*100+90);
                Line(!openingOn&&!cleanFrame&&openingSeen,"gives the controls back",$"after {took:F1} s");
                Line(((stage&1)!=0)==saved,"film "+(saved?"played":"left out"));
                Line((stage&2)!=0,"bus scene played");
                if(saved){
                    Line(!walking&&Vector2.Distance(player,before)<3,"returns to the saved place",$"{Vector2.Distance(player,before):F2} m off");
                    Line(Mathf.Abs(Mathf.DeltaAngle(Valley.Hour*15,hour*15))<6,"returns to the saved hour",$"{hour:F2} and {Valley.Hour:F2}");
                }else Line(walking&&Vector2.Distance(parked,SchoolBay)<1&&!town.Blocked(player,.24f),"new game goes on at the school");
                Line(JsonUtility.FromJson<Progress>(U4Save.Get(SaveKey)).opening,"will not play again by itself");
                Line(squad==null&&!AudioListener.pause,"film is gone and the game is heard");
                yield return new WaitForSecondsRealtime(6);
                if(saved){page=3;yield return Settle(20);yield return end;SchoolFrame(95);page=0;}
            }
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
