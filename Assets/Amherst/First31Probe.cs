#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using A13=Amherst.Activities;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int frame46=-1,boxes46,tourBoxes46,newCount46;
        readonly int[] tips46=new int[10];
        int frames46,peak46,early46,scenes46,kind46=-1;
        float sat46=-1,ring46=-1,route46=-1,last46=-1,scene46=-1,ahead46;

        void WatchScene46(int kind,Vector2 at,int phase){
            if(phase!=0)return;
            if(last46<0)early46++;
            if(++scenes46!=1)return;
            kind46=kind;scene46=Time.realtimeSinceStartup;
            ahead46=Vector2.Dot(at-player,WorldData.Direction(SceneHeading42));
        }

        IEnumerator WatchFirst46(){
            float start=Time.realtimeSinceStartup;
            var end=new WaitForEndOfFrame();
            while(true){
                yield return end;
                float now=Time.realtimeSinceStartup;
                if(now-start>=470){
                    Missions13Check(false,$"first31 timeout seconds={now-start:F1} step={missions13.StepIndex}");
                    Application.Quit(3);yield break;
                }
                if(openingOn)continue;
                frames46++;
                if(frame46==Time.frameCount)peak46=Mathf.Max(peak46,boxes46);
                if(!walking&&sat46<0)sat46=now;
                if(missions13Offer==hattie46&&ring46<0)ring46=now;
                if(missions13Aiming&&missions13Route.Count>0&&Missions13OnJob&&route46<0)route46=now;
                if(last46<0){
                    if(tourBoxes46!=0||newCount46!=0||SceneLive46)early46++;
                    if(missions13.Times[hattie46]>0&&!missions13.Speaking46&&missions13SaidLeft<=0)last46=now;
                }
            }
        }

        // Advance the schedule across skipped drives. Deadlines use real time.
        IEnumerator Minute46(int minute){
            elapsed46=Mathf.Max(elapsed46,60*minute);
            yield return Shot("first31-"+minute);
        }

        IEnumerator FirstProbe46(){
            if(auditTarget!=null){Missions13Check(false,"first31 window required, offscreen=1");yield break;}
            missions13ProbeId="overdue";
            var watch=StartCoroutine(WatchFirst46());
            Events16Host.Scene31+=WatchScene46;
            try{
                move10Known=move10On=true;
                openingOn=true;
                yield return SchoolOpening();
                StartCoroutine(Missions13Clock());
                yield return Settle(5);
                Missions13Check(walking&&stage46==Start46.Hattie&&chapter==0&&target<0,$"first31 school walking={walking} chapter={chapter} target={target}");
                yield return Minute46(0);
                // Check the seat before the wreck update can put the driver on the sidewalk.
                var mine=Wreck31Here();
                var saved=Wreck31At(mine.key);
                try{
                    walking=false;
                    Calls46(0);
                    Missions13Check(!missions13.In.HoldCalls36&&missions13.In.Request46==hattie46,
                        "first31 Hattie due before fire");
                    Wreck31Get(mine).damage=new Wreck31Damage();
                    Wreck31Apply(mine,Wreck31Damage.Zone.Front,0,1,-1);
                    Calls46(0);
                    Missions13Check(Wreck31Current.Burning&&BusyCall46()&&missions13.In.HoldCalls36&&
                        missions13.In.Request46<0&&!missions13.Offered[hattie46],"first31 fire in seat holds Hattie");
                }finally{
                    walking=true;
                    if(saved==null)Wreck31Forget(mine.key);
                    else Wreck31Get(mine).damage=saved;
                }
                // Another car burns beside the walker. Hattie is due even without getting in.
                var spot=player+Vector2.right*3;
                var beside=new Wreck31Car(Wreck31Park(spot),data.World(spot),Quaternion.identity);
                var guestX=Vector4.positiveInfinity;
                var guestY=Vector4.positiveInfinity;
                guestX.w=spot.x+3;guestY.w=spot.y;
                bool held=GuestFire46(spot,guestX,guestY);
                guestX.w=spot.x+13;
                Missions13Check(held&&!GuestFire46(spot,guestX,guestY),"first31 fourth guest leaves fire radius");
                float before=elapsed46;
                try{
                    Wreck31Apply(beside,Wreck31Damage.Zone.Front,0,1,-1);
                    yield return Missions13Frames(3);
                    elapsed46=90;
                    yield return Missions13Frames(5);
                    Missions13Check(walking&&Clear46&&Wreck31At(beside.key)?.Burning==true&&
                        missions13.In.HoldCalls36&&!missions13.Offered[hattie46]&&ring46<0,"first31 nearby fire holds Hattie");
                }finally{
                    Wreck31Forget(beside.key);
                    elapsed46=before;
                }
                yield return Missions13Enter();
                while(sat46>=0&&ring46<0&&Time.realtimeSinceStartup-sat46<5)yield return null;
                Missions13Check(sat46>=0&&ring46>=sat46&&ring46-sat46<=5&&missions13.Offered[hattie46],$"first31 fire clear seat={sat46:F3} ring={ring46:F3} delay={ring46-sat46:F3}");
                yield return Minute46(1);
                float yes=Time.realtimeSinceStartup;
                yield return Missions13Press(missions13Digits[0]);
                while(route46<0&&Time.realtimeSinceStartup-yes<1)yield return null;
                Missions13Check(route46>=yes&&route46-yes<=1&&missions13.Now?.Index==hattie46,
                    $"first31 yes={yes:F3} route={route46:F3} delay={route46-yes:F3} points={missions13Route.Count}");
                bool third=false;
                while(missions13.State==A13.State.Running){
                    if(!third&&missions13.StepIndex>=2){third=true;yield return Minute46(3);}
                    yield return Missions13Act13();
                }
                Missions13LetGo();
                bool done=missions13.Times[hattie46]==1;
                Missions13Check(done&&third,$"first31 overdue={missions13.Times[hattie46]} step={missions13.StepIndex} third={third}");
                while(done&&last46<0)yield return null;
                Missions13Check(done&&early46==0,$"first31 early={early46} tour={tourBoxes46} new={newCount46} frames={frames46}");
                while(done&&scene46<0&&Time.realtimeSinceStartup-last46<90){
                    // Look down another street if the library blocks the view.
                    if(walking){bodyAngle+=Time.deltaTime*.18f;heading=bodyAngle;}
                    yield return null;
                }
                bool safe=kind46==Events16Host.Events16Visitor||kind46==Events16Host.Events16Dog||kind46==Events16Host.Events16Bag;
                Missions13Check(done&&safe&&scenes46==1&&ahead46>0&&scene46>=last46&&scene46-last46<90,
                    $"first31 scenes={scenes46} kind={kind46} ahead={ahead46:F1} last={last46:F2} delay={scene46-last46:F2}");
                yield return Minute46(9);
                if(done){
                    yield return Missions13Travel(missions13Starts[dob46],true,3);
                    yield return Settle(5);
                }
                yield return Minute46(12);
                Missions13Check(stage46==Start46.Dob&&!missions13.Offered[board46],$"first31 phase={(int)stage46} board={missions13.Offered[board46]}");
                Missions13Check(frames46>0&&peak46==1,$"first31 frames={frames46} max boxes={peak46}");
                int total=0;
                for(int i=0;i<tips46.Length;i++){
                    total+=tips46[i];
                    Missions13Check(tips46[i]<=1,$"first31 {Mark31.Names[i]} hints={tips46[i]}");
                }
                Missions13Check(total>0,$"first31 total hints={total}");
                // Whoever says no to Hattie must still get events and calls.
                stage46=Start46.Hattie;idle46=0;elapsed46=100;
                float no=Time.realtimeSinceStartup;
                while(stage46==Start46.Hattie&&Time.realtimeSinceStartup-no<150)yield return null;
                Missions13Check(stage46==Start46.Scene,$"first31 refused moves on after={Time.realtimeSinceStartup-no:F1} s clear={Clear46} waited={idle46:F1}");
                var old=JsonUtility.FromJson<Progress>("{\"chapter\":3,\"goal\":4}");
                LoadFirst46(old);ResumeStop46(old);
                Missions13Check(!tourOff46&&chapter==3&&target==tour[3]&&stage46==Start46.Legacy,
                    $"first31 old chapter={chapter} target={target} expected={tour[3]} hidden={tourOff46}");
            }finally{
                Events16Host.Scene31-=WatchScene46;
                StopCoroutine(watch);
            }
        }
    }
}
#endif
