using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst
{
    // When the opening plays, and who has the controls meanwhile. The scenes are in OpeningFilm.cs and OpeningSchool.cs.
    public sealed partial class Homecoming
    {
        bool openingOn,openingSeen;
#if AMHERST_TESTS
        bool OpeningFilmOff=>openingNoFilm;
#else
        const bool OpeningFilmOff=false;
#endif
        float openingDark,openingShown;

        // First start of a new game, and once for a game saved before there was an opening.
        void OpeningStart(Progress save){
            openingSeen=save!=null&&save.opening;
            if(testing||coop16ServerOn||Coop16Runs||openingSeen)return;
            OpeningPlay(save);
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
            if(!File.Exists(Path.Combine(Application.streamingAssetsPath,"Amherst","schoolbus.bin"))){
                Debug.LogWarning("AMHERST no opening: schoolbus.bin is missing");
                openingSeen=true;
                return;
            }
            openingOn=true;openingDark=openingShown=0;
            StartCoroutine(OpeningGuard(SchoolOpening(back)));
        }
        // A fault in a scene must never keep the controls from the player.
        IEnumerator OpeningGuard(IEnumerator root){
            var stack=new Stack<IEnumerator>();
            stack.Push(root);
            while(stack.Count>0){
                object now=null;bool more;
                try{
                    more=stack.Peek().MoveNext();
                    if(more)now=stack.Peek().Current;
                }catch(Exception e){
                    Debug.LogException(e);
                    foreach(var part in stack)(part as IDisposable)?.Dispose();
                    OpeningDone();OpeningEnd();
                    yield break;
                }
                if(!more){stack.Pop();continue;}
                if(now is IEnumerator child){stack.Push(child);continue;}
                yield return now;
            }
        }
        IEnumerator OpeningSettle(){
            float left=20;
            for(int i=0;i<30||town.Queued>0&&left>0;i++){left-=Mathf.Min(.1f,Time.unscaledDeltaTime);yield return null;}
        }
        void OpeningDone(){
            openingOn=false;openingSeen=true;
            nextSave=Time.time+12;
            Save();
        }
        void OpeningEnd(){
            Hud.Paint-=SchoolTitles;
            SquadStop();
            openingOn=cleanFrame=false;openingDark=0;
            P1Resume();
        }
        void OpeningHint(ScreenLayer panel){
            if((openingShown+=Mathf.Min(.1f,Time.unscaledDeltaTime))>7)return;
            float a=Mathf.Clamp01(7-openingShown);
            panel.Word(Pad16.Text("SPACE")+"     SKIP",Hud.W-230,Hud.H-52,190,22,14,new Color(1,1,1,.8f*a),"heavy");
        }
    }
}
