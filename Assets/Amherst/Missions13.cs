using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using A13=Amherst.Activities;

// The sixteen written activities (town/activities) played in the game. The engine in
// Activities/ decides everything; this file feeds it the world and carries out what it
// says. Actors and vehicles: Missions13Actors.cs. Screen and map: Missions13Hud.cs.
// I opens the list, E talks, 1-4 answer.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Another system owns the wallet. It implements this in its own file.
        partial void Missions13Pay(int dollars,string why);
        // The heists' test files implement these (Heist29Probe, Heist29Crew, Heist29LotCheck).
        partial void Heist29ProbeBegin();partial void Heist29CrewBegin();partial void Heist29LotCheckBegin();

        static readonly Key[] missions13Digits={Key.Digit1,Key.Digit2,Key.Digit3,Key.Digit4};
        A13.Book missions13Book;
        A13.Engine missions13;
        readonly int[] missions13Serial=new int[A13.Book.MaxActors];
        Vector2[] missions13Starts;
        bool[] missions13HasStart;
        int missions13Offer=-1,missions13Near=-1,missions13Tracked=-1,missions13Later=-1;
        // Every job turned down where the player still stands: up to three begin at one place.
        readonly List<int> missions13Declined=new List<int>(8);
        bool Missions13Turned(int i)=>missions13Declined.Contains(i);
        void Missions13Decline(int i){if(i>=0&&!Missions13Turned(i))missions13Declined.Add(i);}
        float missions13OfferLeft,missions13PrevSpeed,missions13PrevHeading,missions13Lean;
        bool missions13Fresh=true,missions13WasWalking,missions13RouteDirty,missions13PaceTaken,missions13Wrapping;
        int missions13Day,missions13ClockWait,missions13SkyAsked=-1,missions13SkyBefore=-1,missions13LastDone=-1;
        float missions13Hour,missions13AskedHour;

        // Both hosts read this clock, even when the dedicated server skips MissionsTick.
        internal void Sleep124Mission(float hour){
            missions13Day++;
            missions13Hour=missions13AskedHour=hour;
            missions13ClockWait=1;
        }

        partial void MissionsStart(){
            try{
                string folder=Path.Combine(Application.streamingAssetsPath,"Activities");
                var files=Directory.GetFiles(Path.Combine(folder,"activities"),"*.json");
                Array.Sort(files,StringComparer.Ordinal);
                var texts=new string[files.Length];var names=new string[files.Length];
                for(int i=0;i<files.Length;i++){texts[i]=File.ReadAllText(files[i]);names[i]=Path.GetFileName(files[i]);}
                missions13Book=A13.Book.Load(File.ReadAllText(Path.Combine(folder,"places.json")),File.ReadAllText(Path.Combine(folder,"ways.json")),
                    File.ReadAllText(Path.Combine(folder,"cast.json")),texts,names);
            }catch(Exception e){Debug.LogWarning("AMHERST activities unavailable: "+e.Message);return;}
            missions13=new A13.Engine(missions13Book,testing?1u:(uint)Environment.TickCount);
            if(stage46==Start46.Free)missions13.Still(240);
            hattie46=missions13Book.Find("overdue");dob46=missions13Book.Find("slice");board46=missions13Book.Find("rides");
            Bike29Start();
            if(Valley.Failed("sidejobs"))missions13.Can.Remove("ramps");
            CandidoStart();
            Missions13FindStarts();
            Missions13ActorsStart();
            Missions13HudStart();
            Heist29Start();Heist29LotStart();
            missions13Hour=Valley.Hour;missions13Fresh=true;
            int offered=0;for(int i=0;i<missions13Book.Activities.Length;i++)if(Missions13Offered(i))offered++;
            Debug.Log($"AMHERST errands ready: {missions13Book.Activities.Length} activities, {offered} offered, {missions13Book.Places.Count} places, {missions13Book.People.Count} people");
            Missions13ProbeStart();
            Heist29ProbeBegin();Heist29CrewBegin();Heist29LotCheckBegin();
        }
        bool Missions13Offered(int i){
            foreach(var need in missions13Book.Activities[i].Needs)if(!missions13.Can.Contains(need))return false;
            return true;
        }
        static Vector2 Missions13Kerb(A13.Place p){
            var at=new Vector2(p.X,p.Y);
            if(p.Kind=="road"){float a=p.Heading*Mathf.Deg2Rad;at+=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*A13.Engine.Kerb;}
            return at;
        }
        // Where an activity begins: the giver's fixed place, or where the giver first stands.
        void Missions13FindStarts(){
            int n=missions13Book.Activities.Length;
            missions13Starts=new Vector2[n];missions13HasStart=new bool[n];
            for(int i=0;i<n;i++){
                var a=missions13Book.Activities[i];
                int place=a.OfferPlace;
                foreach(var d in a.Actors)if(place<0&&d.Who==a.Giver&&d.Place>=0)place=d.Place;
                foreach(var d in a.Actors)if(place<0&&d.Place>=0)place=d.Place;
                if(place<0&&a.Picks.Length>0)place=a.Picks[0].From[0];
                if(place<0)continue;
                missions13Starts[i]=Missions13Kerb(missions13Book.Places[place]);missions13HasStart[i]=true;
            }
        }

        // ---------------------------------------------------------------- save
        partial void MissionsSave(Valley.Store store){
            if(missions13==null||coop16Client||cine136Visiting)return;
            Cine132Store(store,true);
            store.SetString("missions13.save",missions13.Save());
            store.SetInt("missions13.day",missions13Day);
        }
        partial void MissionsLoad(Valley.Store store){
            if(missions13==null)return;
            Cine132Store(store,false);
            if(!store.Has("missions13.save")){CandidoLoaded();return;}
            missions13Day=store.GetInt("missions13.day");
            string trouble=missions13.Load(store.GetString("missions13.save"));
            if(trouble!=null)Debug.LogWarning("AMHERST activities save: "+trouble);
            CandidoLoaded();
        }

        // ---------------------------------------------------------------- each frame
        partial void MissionsTick(float dt){
            if(missions13==null)return;
            var e=missions13;var w=e.In;
            Call132Seat();
            CandidoTick(dt);
            if(coop16Client){Coop16MissionTick(dt);Missions13TricksTick(dt);return;}
            Missions13Riding();
            Missions13Buttons();
            Missions13Loaning(dt);
            // The clock: hours since the first midnight.
            float hour=missions13Hour;
            if(!Rally21.SkyHeld){
                hour=Valley.Hour;
                if(missions13ClockWait>0){missions13ClockWait--;hour=missions13AskedHour;}
                else if(hour<missions13Hour-12)missions13Day++;
                missions13Hour=hour;
            }

            float hit=0;
            if(!walking&&!missions13Fresh&&dt>0){
                float change=Mathf.Abs(speed-missions13PrevSpeed);
                // Far harder than any brake: something was struck.
                if(change>2&&change/dt>18)hit=change;
                float g=Mathf.Abs(speed*Angle(missions13PrevHeading,heading)/dt)/9.81f;
                missions13Lean=Mathf.Lerp(missions13Lean,Mathf.Min(g,2),1-Mathf.Exp(-dt/.2f));
            }else missions13Lean=0;
            missions13PrevSpeed=speed;missions13PrevHeading=heading;missions13Fresh=false;
            missions13HitNow=hit;

            w.X=player.x;w.Y=player.y;w.Heading=heading*Mathf.Rad2Deg;w.Speed=walking?pace*FootSpeed(runWeight>.5f):Mathf.Abs(speed);
            w.Clock=missions13Day*24.0+hour;w.Weather=weather;
            w.Car=walking||street13Other?-1:missions13LoanActor;
            w.Vehicle=walking?-1:w.Car>=0?missions13LoanKind:0;
            w.Driving=!walking;
            if(Bike29Riding){
                w.Vehicle=Bike29Type;w.Car=Bike29Loan;w.Driving=true;w.Speed=Bike29Core.Speed;
                hit=Bike29Hit;missions13Lean=Mathf.Abs(Mathf.Tan(Bike29Core.Lean));
            }
            Bike29Hit=0;
            // In a friend's car: nobody's foot and nobody's wheel.
            if(aboard14){w.Speed=rideCar14!=null?Mathf.Abs(rideCar14.speed):0;w.Vehicle=A13.Book.Vehicle("suv");w.Car=-1;w.Driving=false;}
            if(hit>w.Hit)w.Hit=hit;
            w.Lean=missions13Lean;
            // P took a picture this frame.
            if(cleanFrame&&!window16&&lens!=null){
                var f=lens.transform.forward;
                w.Shot=true;w.ShotHeading=Mathf.Atan2(f.x,f.z)*Mathf.Rad2Deg;
                w.ShotWidth=2*Mathf.Atan(Mathf.Tan(lens.fieldOfView*.5f*Mathf.Deg2Rad)*lens.aspect)*Mathf.Rad2Deg;
            }
            Missions13Sense(dt);
            Coop16Fill(e);
            Heist29Sense();
            Missions13Report();
            // Leave the call unoffered until the player has answered the person here.
            Calls46(dt);
            e.Step(Cine136MissionDelta(dt));
            Missions13Drain();
            Missions13ActorsTick(dt);
            Heist29Tick(dt);
            Missions13World(dt);
            Missions13TricksTick(dt);
        }
        bool missions13Rode;
        float missions13HitNow;
        bool missions13Skipping;
        Vector2 missions13SkipFrom;
        // A skipped ride still takes its time. Set down again, whatever the activity relies on is brought along.
        void Missions13Riding(){
            if(skipping14&&!missions13Skipping)missions13SkipFrom=player;
            // The phone drives at about 10.5 m/s of the player's time.
            else if(!skipping14&&missions13Skipping)missions13.Skip(Vector2.Distance(player,missions13SkipFrom)/10.5f);
            missions13Skipping=skipping14;
            if(missions13Rode&&!aboard14&&missions13.State==A13.State.Running&&Vector2.Distance(player,parked)>30){
                bool needed=missions13LoanActor>=0;
                for(int k=0;k<missions13.CastCount;k++)needed|=missions13Actors[k].here&&missions13Actors[k].aboard;
                if(needed)Missions13FetchCar();
            }
            missions13Rode=aboard14;
        }
        // What the engine said, then the new orders.
        void Missions13Drain(int retryBy=-1,bool cine132Start=false){
            while(missions13.Take(out var happened)){
                Cine132Tag(ref happened,cine132Start);
                if(happened.Kind==A13.EventKind.Say){
                    happened.C=1+(cine132Start?coop29Starter:Face315MissionSeat);
                    string words=Heist29Words(happened.Text);
                    if(words!=happened.Text){
                        happened.Text=words;
                        happened.Seconds=A13.Engine.Reading(words);
                    }
                }
                // Bicycle PutPlayer always means driving. Use its C slot for the one rider.
                if(happened.Kind==A13.EventKind.PutPlayer&&happened.A==Bike29Type)happened.C=retryBy>=0?retryBy:coop29Starter;
                // A borrowed vehicle after a retry: who gets the wheel goes with the event, in C.
                else if(happened.Kind==A13.EventKind.PutPlayer&&happened.A>=0&&happened.B>=0)happened.C=Coop16Wheel(happened.B,retryBy);
                Missions13Event(in happened);
            }
            for(int k=0;k<missions13.CastCount;k++)
                if(missions13Serial[k]!=missions13.Cast[k].Serial){
                    missions13Serial[k]=missions13.Cast[k].Serial;
                    Missions13Order(k,missions13.Now.Actors[k],missions13.Cast[k]);
                }
        }
        // Speed of the day and the sky while something runs.
        void Missions13World(float dt){
            var e=missions13;
            bool busy=e.State!=A13.State.Idle;
            if(busy){
                if(dayReady){dayRate=testing?0:HoursPerSecond*e.DayPace;missions13PaceTaken=true;}
                if(e.Sky>=0&&e.Sky!=missions13SkyAsked){
                    if(missions13SkyBefore<0)missions13SkyBefore=weather;
                    missions13SkyAsked=e.Sky;Valley.RequestWeather(e.Sky);
                }
            }else{
                if(missions13PaceTaken){dayRate=testing?0:HoursPerSecond;missions13PaceTaken=false;}
                if(missions13SkyBefore>=0){Valley.RequestWeather(missions13SkyBefore);missions13SkyBefore=-1;}
                missions13SkyAsked=-1;
            }
        }
        bool Missions13Digit(int n)=>!window16&&Tap(missions13Digits[n]);     // in a shop or home the keys are the window's
        bool calls125Phone,calls125LaterPhone,calls125Release,calls125Client,calls125Resume;
        float calls125Left;
        int calls125Shown=-1;
        (string who,string yes,string no) call132Paused;
        bool Calls125Held()=>I1Held(Cmd.Answer1)||I1Held(Cmd.Answer2)||Pad16.On&&Pad16.Host.pad16Wheel;
        bool Calls125Blocked()=>page!=0||typing||inspecting||Hoops21Host.Hoops21Owns||
            QuestOn84||RaceBusy23||candidoAsk278||Events16First||Switch30Scene||InTalk36||window16||
            openingOn||active72||Intro30Covers||CandidoTalking||up14||ride14.OnCall||
            missions13SaidLeft>0&&!OfferLine278||missions13DoneUp||Calls125Local();

        void Calls125Park(int i,bool phone,float left,bool resume){
            // Other calls are still in Messages. Keep the first caller in line.
            if(missions13Later>=0)return;
            if(resume){
                call132Paused=(missions13OfferWho,missions13Yes,missions13No);
                if(OfferLine278)Silence278();
            }
            missions13Later=i;calls125LaterPhone=phone;calls125Left=left;
            calls125Client=coop16Client;calls125Resume=resume;
        }

        void Calls125Update(bool talking=false){
            if(missions13Offer<0&&missions13Later<0)return;
            var e=missions13;
            if(e.State!=A13.State.Idle||coop16ServerOn){missions13Offer=missions13Later=-1;return;}
            if(missions13Later>=0&&calls125Client!=coop16Client)missions13Later=-1;
            if(missions13Offer>=0){
                if(!calls125Phone&&Switch30Scene)missions13Offer=-1;
                else if(calls125Phone?talking||Calls125Blocked():Events16First||QuestOn84){
                    Calls125Park(missions13Offer,calls125Phone,missions13OfferLeft,true);
                    missions13Offer=-1;
                    return;
                }else return;
            }
            int i=missions13Later;
            if(i<0)return;
            if(!calls125LaterPhone&&Switch30Scene){missions13Later=-1;return;}
            // The reliable ring can beat the guest's first snapshot of the offer.
            if(coop16Client&&calls125LaterPhone&&!e.Offered[i])return;
            if((coop16Client?!e.Open[i]:!e.CanStart(i))||calls125LaterPhone&&e.Times[i]>0){
                missions13Later=-1;return;
            }
            if(calls125LaterPhone?talking||Calls125Blocked():Events16First||QuestOn84||RaceBusy23)return;
            missions13Later=-1;
            // A resumed line already has its text and voice. Ring only on first delivery.
            if(calls125Resume){
                (missions13OfferWho,missions13Yes,missions13No)=call132Paused;
            }else{
                Missions13Ask(i,calls125LaterPhone);
                if(calls125LaterPhone)QuestCue76("message");
            }
            missions13Offer=i;missions13OfferLeft=calls125Left;calls125Phone=calls125LaterPhone;
            calls125Shown=Time.frameCount;calls125Release=Calls125Held();
        }

        void Missions13Buttons(){
            var e=missions13;
            if(coop16ServerOn||Valley.Headless||candidoAsk278||Organizer30Open)return;
            if(e.Question!=question278){
                question278=e.Question;
                marked278=stick278=0;
                if(question278!=null&&e.Now!=null&&!InTalk36&&(!coop16On||localTalk278||cine136RemoteCrew==(1<<Coop16Me))){
                    // Some questions name a listener, and the refund machine has no rig.
                    var step=e.Now.Steps[e.StepIndex];
                    Missions13Actor actor=null;
                    foreach(var need in step.Need){
                        if(need.Actor<0||need.Actor>=e.CastCount)continue;
                        var target=missions13Actors[need.Actor];
                        if(target?.body?.rig!=null&&target.here&&!target.aboard){actor=target;break;}
                    }
                    if(actor==null&&(step.Id=="refund"||missions13Speaker=="The machine"))
                        for(int k=0;k<e.CastCount;k++){
                            var target=missions13Actors[k];
                            if(target!=null&&target.here&&target.model=="paybox"){actor=target;break;}
                        }
                    actor??=Cine132Actor(missions13Speaker);
                    if(actor?.body?.root!=null&&actor.here)
                        Open278(Question278,actor.body.rig,actor.body.root.transform.position);
                }
                localTalk278=false;
            }
            if(Cine132Active)Mouse132Sync();
            if(e.Question!=null){
                int answer=Pick278(Count278);
                if(answer>=0)e.In.Answer=answer;
                return;
            }
            if(Cine132Active)return;
            for(int i=missions13Declined.Count-1;i>=0;i--){
                int turned=missions13Declined[i];
                if(missions13HasStart!=null&&turned<missions13HasStart.Length&&missions13HasStart[turned]&&
                   (player-missions13Starts[turned]).sqrMagnitude>8f*8f)missions13Declined.RemoveAt(i);
            }
            // The nearest start point within reach.
            missions13Near=-1;
            if(e.State==A13.State.Idle){
                float reach=walking?4.5f:11,best=reach;
                int rank=int.MaxValue;
                for(int i=0;i<missions13HasStart.Length;i++){
                    if(!missions13HasStart[i]||!Missions13Waiting(i)||Mathf.Abs(speed)>1.5f&&!walking)continue;
                    float d=Vector2.Distance(player,missions13Starts[i]);
                    // At a shared start, offer the job the player came for first.
                    int r=Missions13Turned(i)?int.MaxValue-1:i==missions13Tracked?-1:e.Times[i];
                    if(d<reach&&(r<rank||r==rank&&d<best)){best=d;rank=r;missions13Near=i;}
                }
                if(e.Reach>=0&&missions13Near<0)missions13Near=e.Reach;
                if(aboard14||rooms19Room!=null)missions13Near=-1;
            }
            // E also turns the view on foot: give that turn back when E means talk.
            bool talkable=missions13Near>=0||Missions13Listener()>=0;
            Calls125Update((missions13Later>=0||missions13Offer>=0)&&I1Tap(Cmd.Interact));
            if(QuestOn84){
                if(talkable&&I1Tap(Cmd.Interact))RefuseOdd84(LaneOdd84.Mission);
                missions13Near=-1;
                return;
            }
            if(talkable&&walking&&!Bike29Riding&&!inspecting&&!Swim21Swimming&&Held(Key.E))heading-=Time.deltaTime*2;
            if(e.State==A13.State.Stopped){
                int answer=Pick278(2);
                if(answer==0)Missions13Retry();
                else if(answer==1&&!Coop16Ask(C16Quit,0))e.Quit();
                return;
            }
            if(missions13Offer>=0){
                if(calls125Shown==Time.frameCount)return;
                missions13OfferLeft-=Time.deltaTime;
                int answer=calls125Release?-1:Pick278(2);
                if(calls125Release)calls125Release=Calls125Held();
                if(answer==0){
                    int i=missions13Offer;
                    missions13Offer=-1;
                    bool started=Missions13Begin(i);
                    if(Intro278){
                        handoff278=started&&(coop16Client||cine132Row>=0);
                        handoffUntil278=Time.unscaledTime+(coop16Client?5:.8f);
                        if(!handoff278)IntroShotEnd();
                    }
                }else if(missions13OfferLeft<=0||answer==1){
                    if(OfferLine278)Silence278();
                    Missions13Decline(missions13Offer);missions13Offer=-1;
                    IntroShotEnd();
                }
                return;
            }
            if(Heist29Press())return;
            if(!Tap(Key.E))return;
            if(missions13Near>=0){if(!window16&&!Events16First&&!(Missions13Turned(missions13Near)&&Shops15Host.Events16ShopWantsE))Missions13Ask(missions13Near);}
            else{int k=Missions13Listener();if(k>=0){e.In.Talk=k;localTalk278=true;}else Hint132Approach();}
        }
        // The offer engine checks prerequisites and cooldowns. Starting sets the scene.
        bool Missions13Waiting(int i)=>missions13.State==A13.State.Idle&&missions13.Open[i];
        void Missions13Ask(int i,bool phone278=false){
            var a=missions13Book.Activities[i];
            if(missions13Later==i)missions13Later=-1;
            // A conversation can temporarily cover a paused call.
            calls125Phone=phone278;calls125Release=Calls125Held();calls125Shown=Time.frameCount;
            marked278=stick278=0;freedJob278=-1;
            missions13Offer=i;missions13OfferLeft=30;
            missions13OfferWho=a.Id=="vega_hearing_run"?"Tomas Vega":missions13Book.People[a.Giver].Name;
            missions13Yes=a.Texts[a.Yes];missions13No=a.Texts[a.No];
            if(!phone278&&!Intro278&&missions13Givers!=null)OfferView278(i);
            if(!phone278&&Intro278&&introShotIndex!=i)IntroShotEnd();
            if(Heard278(i)||coop16ServerOn||Valley.Headless)return;
            heard278??=new int[missions13Book.Activities.Length];
            heard278[i]=Day278;
            string words=a.Texts[a.Message];
            Missions13Said(missions13OfferWho,words,A13.Engine.Reading(words));
            if(!phone278)missions13Heading1=missions13OfferWho;
        }

        A13.Condition question278;
        bool localTalk278;
        int marked278,stick278;
        Vector2 pointer278;
        bool OfferLine278=>missions13Offer>=0&&missions13Speaker==missions13OfferWho&&
            missions13Said1==missions13Book.Activities[missions13Offer].Texts[missions13Book.Activities[missions13Offer].Message];
        internal bool Answers278=>Count278>0;
        int Count278=>missions13==null?0:missions13.State==A13.State.Stopped?2:
            missions13.Question!=null?Mathf.Min(4,missions13.Question.Options.Length):
            missions13Offer>=0&&missions13.State==A13.State.Idle||candidoAsk278?2:Organizer30Open?4:StreetCount278;

        float Top278(int count)=>Hud.H-(InTalk36?72:104)-count*40;
        // A second mouse can win the position action while the first owns the press.
        Vector2 AnswerPointer278(){
            var button=Actions.Cine132Held(Cmd.Primary);
            return button?.device is UnityEngine.InputSystem.Pointer pointer?
                pointer.position.ReadValue():Actions.Talk278Vector(Cmd.Pointer);
        }

        Rect AnswerRect278(int count,int row)=>new Rect(Hud.W*.5f-290,Top278(count)+row*40,580,38);
        int Row278(Vector2 mouse,int count){
            if(Hud.Scale<=0)return -1;
            var point=new Vector2(mouse.x,Screen.height-mouse.y)/Hud.Scale;
            for(int i=0;i<count;i++)if(AnswerRect278(count,i).Contains(point))return i;
            return -1;
        }

        int Pick278(int count){
            if(count<=0||page!=0||typing||window16||up14||cleanFrame||Talk132Answering||Actions.Listening)return -1;
            var mouse=AnswerPointer278();
            int hover=Row278(mouse,count);
            bool click=Actions.Talk278Tap(Cmd.Primary);
#if AMHERST_TESTS
            if(click&&voices278!=null)Debug.Log($"PROBE talk278 click frame={Time.frameCount} pointer={mouse} action={Actions.Talk278Vector(Cmd.Pointer)} row={hover} lock={Cursor.lockState} visible={Cursor.visible}");
#endif
            if(hover>=0&&click)return hover;
            if(mouse!=pointer278&&hover>=0)marked278=hover;
            pointer278=mouse;
            var pad=Pad16.Host;
            float v=Actions.Talk278Vector(pad!=null&&pad.pad16Southpaw?Cmd.Look:Cmd.Move).y;
            int stick=v>.6f?-1:v<-.6f?1:0;
            float wheel=Actions.Talk278Vector(Cmd.Scroll).y;
            int step=wheel>0||Actions.Talk278Tap(Cmd.UpStep)?-1:wheel<0||Actions.Talk278Tap(Cmd.DownStep)?1:
                stick!=stick278?stick:0;
            if(stick!=0||Mathf.Abs(v)<.3f)stick278=stick;
            marked278=(marked278+count+step)%count;
            for(int n=0;n<count;n++)if(Missions13Digit(n)||Actions.Talk278Tap(Cmd.Answer1+n))return n;
            return Actions.Talk278Tap(Cmd.Accept)||Actions.Talk278Tap(Cmd.Select)?marked278:-1;
        }
        bool Missions13Begin(int i,int by=0){
            if(RefuseOdd84(LaneOdd84.Mission))return false;
            if(SharedOdd84(false)){Tell("Wait for the street encounter to end");return false;}
            if(Coop16Ask(C16Begin,i)){missions13Offer=missions13Later=-1;return true;}
            if(!missions13.CanStart(i)){Tell("Not just now");return false;}
            // A borrowed vehicle still on loan goes back first.
            Missions13GiveBack();
            if(!missions13.Start(i)){Tell("Not just now");return false;}
            missions13RouteDirty=true;
            Face315MissionSeat=coop29Starter=missions13HotGuest=by;
            heist29Taken=false;
            missions13Offer=missions13Later=-1;missions13Tracked=-1;missions13LastDone=-1;missions13SkyAsked=-1;
            System.Array.Clear(coop16Drove,0,coop16Drove.Length);
            Missions13ClearGivers();
            Missions13ClearCard();
            Missions13Drain(cine132Start:true);
            return true;
        }
        void Missions13Retry(int by=0){
            if(Coop16Ask(C16Retry,0))return;
            // The fade of an arrest would move them to the station after the retry.
            if(Heist29Fades()){Missions13Sign("ONE MOMENT");return;}
            if(missions13.Retry()){heist29Taken=false;Missions13ClearCard();Missions13Drain(by);}
        }
        void Missions13Event(in A13.Event e){
            Coop16MissionEvent(in e);
            Cine132Event(in e);
            switch(e.Kind){
                case A13.EventKind.Message:
                    if(coop16ServerOn||missions13Later>=0||missions13Offer>=0&&(calls125Phone||missions13Offer==e.A))break;
                    Calls125Park(e.A,true,22,false);
                    // Guest packets can arrive before this frame's hand actions.
                    if(!coop16Client)Calls125Update();
                    break;
                case A13.EventKind.Say:Face315MissionSeat=e.C-1;Missions13Said(e.Who,e.Text,e.Seconds);break;
                case A13.EventKind.Goal:Missions13GoalChanged();QuestCue76(e.A==0?"quest":"step");missions13RouteDirty=true;break;
                case A13.EventKind.Clock:{
                    float to=(float)(e.Clock-Math.Floor(e.Clock/24)*24);
                    missions13Day=(int)Math.Floor(e.Clock/24);missions13Hour=missions13AskedHour=to;missions13ClockWait=4;
                    Valley.RequestHour(to,true);if(!InTalk36&&!returningTalk32)Missions13Fade();
                }break;
                case A13.EventKind.PutPlayer:
                    if(e.A==Bike29Type&&e.B>=0)Bike29Retry(e.B,new Vector2(e.X,e.Y),e.Heading*Mathf.Deg2Rad,e.C);
                    else if(!coop16ServerOn)Missions13PutPlayer(in e);
                    break;
                case A13.EventKind.PutActor:Missions13PutActor(in e);break;
                case A13.EventKind.Release:Missions13Release(e.A);break;
                case A13.EventKind.Checkpoint:Missions13Sign("CHECKPOINT");Missions13Chime();break;
                case A13.EventKind.Found:Missions13Sign($"{e.B} OF {e.C}");Missions13Chime();break;
                case A13.EventKind.Wrong:Missions13Sign("NOT THAT ONE");QuestCue76("error");break;
                case A13.EventKind.Failed:Missions13FailCard(e.Text);QuestCue76("failed");break;
                case A13.EventKind.Star:Missions13CardStar(e.Text);break;
                case A13.EventKind.Done:
                    if(!coop16Client&&stage46==Start46.Hattie&&e.A==hattie46)stage46=Start46.Scene;
                    missions13LastDone=e.A;
                    Missions13DoneCard(e.Text,e.B,e.Seconds);QuestCue76("passed");missions13Wrapping=true;missions13RouteDirty=true;break;
                case A13.EventKind.Cash:
                    int paid=Skills16.MissionPay(e.A,missions13Book.Activities[missions13.Last.Activity]);
                    missions13.Extra(paid-e.A);Missions13CardCash(paid,missions13.Cash);
                    var done=missions13Book.Activities[missions13.Last.Activity];
                    Missions13Pay(paid,done.Texts[done.Title]);
                    // Saved in the frame of the pay: a purchase could store the money before the run counted as finished.
                    if(coop16ServerOn)Coop16ServerWrite();else Save();
                    break;
                case A13.EventKind.Unlock:Missions13CardUnlock(e.Text);break;
                case A13.EventKind.Quit:Missions13ClearCard();missions13Wrapping=true;missions13RouteDirty=true;Tell("Left: "+e.Text);break;
            }
        }
        int stepFrame76=-1;
        void Missions13Chime()=>QuestCue76("step");
        void QuestCue76(string key){
            // A new goal and its checkpoint arrive together.
            if(key=="step"){
                if(stepFrame76==Time.frameCount)return;
                stepFrame76=Time.frameCount;
            }
            Ui76(key);
        }
        void Missions13PutPlayer(in A13.Event e){
            var at=new Vector2(e.X,e.Y);
            Missions13DropLoan();
            if(coop16On&&e.A>=0&&e.B>=0&&e.C!=0){
                var side=WorldData.Direction(e.Heading*Mathf.Deg2Rad+Mathf.PI*.5f)*1.6f;
                Teleport(town.Blocked(at+side,.3f)?at-side:at+side,e.Heading*Mathf.Deg2Rad);
                Missions13StepOut();return;
            }
            Teleport(at,e.Heading*Mathf.Deg2Rad);
            if(e.A>=0){
                if(e.B>=0)Missions13TakeWheel(e.B);
                return;
            }
            Missions13StepOut();
            player=at;lastPose=at;
            // A borrowed vehicle stays where it was left.
            for(int k=0;k<missions13.CastCount;k++)if(Missions13Borrowable(k)){Missions13LendAt(k);break;}
        }
        // Out of the car, whatever the room.
        void Missions13StepOut(){
            if(walking)return;
            speed=0;ToggleCar();
            if(!walking){ParkPhysics();parked=player;parkedHeading=heading;walking=true;bodyAngle=heading;}
        }

        partial void MissionsReset(){
            if(missions13==null)return;
            missions13Fresh=true;missions13RouteDirty=true;
            Heist29Reset();
        }
        partial void MissionsDispose(){
            Cine132Stop();
            if(missions13==null)return;
            CandidoDispose();
            Missions13TricksDispose();
            Missions13ActorsDispose();
            Missions13HudDispose();
            Heist29LotDispose();Heist29Dispose();
            if(missions13PaceTaken){dayRate=testing?0:HoursPerSecond;missions13PaceTaken=false;}
            missions13=null;missions13Book=null;
        }
    }
}
