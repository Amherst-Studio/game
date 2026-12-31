#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Amherst.Net16;
using A13=Amherst.Activities;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int frame46=-1,boxes46,tourBoxes46,newCount46;
        readonly int[] tips46=new int[10];
        int frames46,peak46,early46,scenes46,kind46=-1;
        float sat46=-1,ring46=-1,route46=-1,last46=-1,scene46=-1,ahead46;
        int call132HeldFrames,call132Early,call132Rings;
        bool call132Up;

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
                if(sat46>=0&&ring46<0&&call132Driving&&Valley.Time<call132LocalUntil){
                    call132HeldFrames++;
                    if(!BusyCall46()||!missions13.In.HoldCalls36||missions13.Offered[hattie46]||
                        missions13Offer==hattie46)call132Early++;
                }
                if(!call132Up&&missions13Offer==hattie46)call132Rings++;
                call132Up=missions13Offer==hattie46;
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

        // Cross the interruption and the first clear frame with the same answer held.
        IEnumerator Calls125First(){
            var yes=missions13Digits[0];
            float left=missions13OfferLeft;
            try{
                fireNear46=true;
                Missions13Hold(yes,true);castTaps.Add(yes);
                Missions13Buttons();
                Missions13Check(missions13Offer<0&&missions13Later==hattie46&&!Missions13OnJob&&calls125Left==left,
                    "calls125 fire parks the open call before input");
                fireNear46=false;
                yield return null;
                Missions13Check(missions13Offer==hattie46&&missions13Later<0&&missions13OfferLeft==left,
                    $"calls125 first clear frame left={missions13OfferLeft:F3} expected={left:F3}");
                yield return null;
                Missions13Check(!Missions13OnJob&&missions13Offer==hattie46,"calls125 held answer ignored");
            }finally{
                fireNear46=false;castTaps.Remove(yes);Missions13Hold(yes,false);
            }
            yield return null;
        }

        // The host accepts while this guest is swinging. Exercise the actual mission snapshot.
        void Calls125Friend(){
            var saved=missions13;
            float swing=street13Swing;
            try{
                var host=new A13.Engine(missions13Book,1);
                var w=new Net16Writer(4096);
                host.In.Request46=hattie46;host.Step(.01f);
                missions13=new A13.Engine(missions13Book,1);coop16Client=true;
                street13Swing=0;
                Missions13Event(new A13.Event{Kind=A13.EventKind.Message,A=hattie46});
                Calls125Update();
                Missions13Check(missions13Later==hattie46&&missions13Offer<0,"calls125 ring waits for host eligibility");
                host.Coop16Write(w);
                bool read=missions13.Coop16Read(new Net16Reader().Set(w.Data,0,w.Length));
                Calls125Update();
                Missions13Check(read&&missions13Offer<0&&missions13Later==hattie46&&missions13.Offered[hattie46],
                    "calls125 guest receives the ring before the snapshot and waits through a swing");
                bool started=host.Start(hattie46);
                w=new Net16Writer(4096);host.Coop16Write(w);
                read=missions13.Coop16Read(new Net16Reader().Set(w.Data,0,w.Length));
                Calls125Update();
                missions13.Coop16Idle();street13Swing=-1;Calls125Update();
                Missions13Check(started&&read&&missions13Offer<0&&missions13Later<0,
                    $"calls125 accepted on host, no return after idle, snapshot bytes={w.Length}");
            }finally{
                missions13=saved;coop16Client=false;street13Swing=swing;
                missions13Offer=missions13Later=-1;
            }
        }

        IEnumerator Calls125Later(){
            Missions13Check(!Calls125Pose(5,0)&&!Calls125Pose(5,128)&&Calls125Pose(5,255)&&Calls125Pose(24,100)&&
                Calls125Pose(6,255)&&Calls125Pose(7,0)&&Calls125Pose(3,0),"calls125 guest hold phases");
            var stage=life21Stage;var at=life21At;
            life21Stage=Life21Stage.Call;life21At=player+Vector2.right*500;
            bool distant=Calls125Crash();
            life21Stage=stage;life21At=at;
            Missions13Check(!distant,"calls125 bystander 500 m away is free");
            // Dob starts talking as the player walks up. Leave that conversation first.
            StopTalk32();Silence278();missions13Offer=missions13Later=-1;
            for(float left=Time.realtimeSinceStartup+3;(InTalk36||returningTalk32)&&Time.realtimeSinceStartup<left;)yield return null;
            Calls125Friend();
            var e=missions13;
            var focus=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            guns27Mouse=InputSystem.AddDevice<Mouse>();guns27Raw=true;
            try{
                guns27Keys=InputSystem.AddDevice<Keyboard>();
                var eye=lens.transform;
                HoldCamera(eye.position,eye.position+eye.forward,lens.fieldOfView);
                float ready=Time.realtimeSinceStartup+3;
                while((!Arms29CanHold||!GameOwnsInput||Move10Busy)&&Time.realtimeSinceStartup<ready)yield return null;
                Arms29Give(7,12);Arms29Draw(7);
                Guns27Buttons(true,false);yield return Guns27Wait(.5f);
                Missions13Check(guns27Aiming&&Guns27Out&&BusyCall46(),
                    $"call132 aim before ring aim={guns27Aiming} row={arms29Held} walking={walking} input={GameOwnsInput} focus={Application.isFocused} hands={Guns27HandsFull}");
                e.In.Request46=board46;e.In.HoldCalls36=false;e.Step(.01f);Missions13Drain();
                Missions13Event(new A13.Event{Kind=A13.EventKind.Message,A=dob46});
                yield return Missions13Press(missions13Digits[0]);
                Missions13Check(guns27Aiming&&e.Offered[board46]&&missions13Later==board46&&missions13Offer<0&&!Missions13OnJob,
                    $"calls125 aiming keeps the first incoming ID and ignores an answer aim={guns27Aiming} offered={e.Offered[board46]} board={board46} later={missions13Later} card={missions13Offer} state={e.State}");
                yield return Shot("calls125-aim");
                long before=System.GC.GetAllocatedBytesForCurrentThread();
                for(int n=0;n<64;n++)Calls125Update();
                long bytes=System.GC.GetAllocatedBytesForCurrentThread()-before;
                Missions13Check(bytes==0,$"calls125 64 warm checks bytes={bytes}");
                yield return Missions13Press(Actions.Legacy(Cmd.Interact));
                Missions13Check(missions13Offer==dob46&&missions13Later==board46,
                    $"calls125 direct talk keeps priority near={missions13Near} dob={dob46} card={missions13Offer} later={missions13Later}");
                yield return Missions13Press(missions13Digits[1]);
                Guns27Buttons(false,false);
                float clear=Time.realtimeSinceStartup;
                while(missions13Offer<0&&Time.realtimeSinceStartup-clear<2)yield return null;
                float delay=Time.realtimeSinceStartup-clear;
                int shown=calls125Shown;
                yield return Missions13Frames(3);
                Missions13Check(delay<=2&&missions13Offer==board46&&missions13Later<0&&calls125Shown==shown,
                    $"calls125 one return after aim seconds={delay:F3}");
                yield return Shot("calls125-clear");
                // Dry fire exercises the trigger without starting a police search.
                int reserve=guns27Rounds;
                guns27Rounds=guns27Mag=0;
                guns27Cool=0;
                Guns27Buttons(false,true);
                yield return null;
                Missions13Check(guns27Clicking&&guns27Cool>0&&missions13Offer<0&&missions13Later==board46,"call132 fire press reaches the weapon");
                yield return Guns27Wait(.4f);
                Guns27Buttons(false,false);
                yield return Guns27Wait(.2f);
                Missions13Check(missions13Offer==board46&&missions13Later<0,"call132 release restores the card");
                guns27Rounds=reserve;guns27Mag=1;
                yield return Guns27Key(Key.R);
                Missions13Check(guns27Reload>0&&missions13Offer<0&&missions13Later==board46,"calls125 reload interrupts the open card");
                yield return Shot("calls125-reload");
                yield return Guns27Wait(Arms29.Rows[7].reload+.3f);
                Missions13Check(guns27Mag>1&&missions13Offer==board46&&missions13Later<0,"calls125 reload releases the card");
                yield return Missions13Press(missions13Digits[1]);
                Missions13Check(missions13Offer<0&&missions13Later<0&&Missed47(board46),"calls125 missed call stays in Messages");
            }finally{
                ReleaseCamera();guns27Raw=false;InputSystem.RemoveDevice(guns27Mouse);guns27Mouse=null;Guns27Holster();
                if(guns27Keys!=null){InputSystem.RemoveDevice(guns27Keys);guns27Keys=null;}
                InputSystem.settings.backgroundBehavior=focus;
            }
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
                Missions13Check(call132HeldFrames>0&&call132Early==0&&call132Rings==1&&!BusyCall46()&&missions13Offer==hattie46,
                    $"call132 ignition held={call132HeldFrames} early={call132Early} rings={call132Rings} delay={ring46-sat46:F3}");
                yield return Calls125First();
                int rings=call132Rings;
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
                Missions13Check(done&&missions13Offer!=hattie46&&missions13Later!=hattie46&&call132Rings==rings,
                    $"call132 answered through idle extra rings={call132Rings-rings}");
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
                yield return Calls125Later();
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
