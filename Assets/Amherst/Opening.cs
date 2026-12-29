using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst
{
    // When the opening plays, and who has the controls meanwhile. The film is in Intro30.cs, the bus in OpeningSchool.cs.
    public sealed partial class Homecoming
    {
        bool openingOn,openingSeen;
        bool opening126Staged,opening126ReturnFailed;
        float openingDark;

        // First start of a new game, and once for a game saved before there was an opening.
        void OpeningStart(Progress save){
            openingSeen=save!=null&&save.opening;
            if(!testing&&!coop16ServerOn&&!Coop16Runs&&OpeningDue(save,Valley.Has))OpeningPlay(save);
            if(!openingOn&&intro30Fresh)Intro30Done();
        }
        bool OpeningFree=>ready&&!openingOn&&!Coop16Runs&&!RaceBusy23&&!aboard14&&!TriumphRiding&&!Swim21Swimming&&
            (missions13==null||missions13.State==Amherst.Activities.State.Idle);
        // From the pause menu. The player finds the car where it stands now.
        void OpeningAgain(){
            page=0;
            if(!OpeningFree)return;
            Save();
            OpeningPlay(JsonUtility.FromJson<Progress>(U4Save.Get(SaveKey)));
        }
        void OpeningPlay(Progress back){
            if(!OpeningBusThere){
                Debug.LogWarning("AMHERST no opening: schoolbus.bin is missing");
                openingSeen=true;
                return;
            }
#if AMHERST_TESTS
            // Exercise the same frozen shot on early skips in the opening probe.
            if(openingProbe)use72=true;
#endif
            if(use72)Cover72();
            openingOn=true;openingDark=0;
            if(!Intro30Playing)Intro30Open(true);      // at the start of the game it is up already
            opening126Staged=false;
            StartCoroutine(OpeningGuard(SchoolOpening(back),back));
        }
        // A fault in a scene must never keep the controls from the player.
        IEnumerator OpeningGuard(IEnumerator root,Progress back){
            float hour=Valley.Hour;
            int sky=weather;
            bool returning=false,failed=false;
            var stack=new Stack<IEnumerator>();
            stack.Push(root);
            while(true){
                if(stack.Count==0){
                    // A replay must leave the school even if a nested coroutine failed.
                    if(back!=null&&opening126Staged&&!returning){
                        returning=true;
                        stack.Push(Opening126Return(back,hour,sky));
                    }else break;
                }
                object now=null;bool more;
                try{
                    more=stack.Peek().MoveNext();
                    if(more)now=stack.Peek().Current;
                }catch(Exception e){
                    Debug.LogException(e);
                    failed=true;
                    if(returning)opening126ReturnFailed=true;
                    while(stack.Count>0)(stack.Pop() as IDisposable)?.Dispose();
                    continue;
                }
                if(!more){stack.Pop();continue;}
                if(now is IEnumerator child){stack.Push(child);continue;}
                yield return now;
            }
            if(back!=null||failed){
                if(returning&&!failed)opening126ReturnFailed=false;
                OpeningDone(!failed);
                OpeningEnd();
                if(opening126ReturnFailed)Tell("Couldn’t return to your spot. Reload your save to resume saving.",8);
            }
        }
        IEnumerator OpeningSettle(){
            float left=20;
            for(int i=0;i<30||town.Queued>0&&left>0;i++){left-=Mathf.Min(.1f,Time.unscaledDeltaTime);yield return null;}
        }
        void OpeningDone(bool save=true){
            if(use72)Uncover72();
#if AMHERST_TESTS
            if(openingProbe)use72=false;
#endif
            openingOn=false;openingSeen=true;
            nextSave=Time.time+12;
            if(save)Save();
            Intro30Done();
        }
        void OpeningEnd(){
            Hud.Paint-=SchoolTitles;
            openingOn=cleanFrame=false;openingDark=0;
            P1Resume();
        }
    }
}
