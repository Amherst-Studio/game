#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using A13=Amherst.Activities;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // -heist29Probe [-missions13Only change_job:0] [-missions13Drive] [-missions13Shot folder]
        // Bits 1 and 2 select the ticket and Hattie. A bare job uses the actual preparation state.
        partial void Heist29ProbeBegin(){
            if(testing&&Valley.Has("-heist29Probe")&&!Valley.Has("-coop16Probe")&&!Valley.Has("-missions13Probe"))
                StartCoroutine(Heist29Run());
        }
        IEnumerator Heist29Run(){
            while(!ready)yield return null;
            StartCoroutine(Missions13Clock());
            yield return Missions13Frames(30);
            var e=missions13;
            if(e==null||missions13Book.Find("change_job")<0||missions13Book.Find("change_case")<0
                ||missions13Book.Find("change_ticket")<0||missions13Book.Find("change_hattie")<0){
                Missions13Check(false,"heist book");Application.Quit(3);yield break;
            }
            Heist29Story.Heist29Check(missions13Book,Missions13Check);
            move10Known=move10On=true;
            missions13ProbeReal=Valley.Has("-missions13Drive");
            missions13ProbeTrace=Valley.Has("-missions13Trace");
            int job=missions13Book.Find("change_job"),ticket=missions13Book.Find("change_ticket"),hand=missions13Book.Find("change_hattie");
            var only=Missions13Value("-missions13Only")??"change_case,change_ticket,change_hattie,change_job,change_job:0,change_job:1,change_job:2";
            foreach(string entry in only.Split(',')){
                var part=entry.Split(':');string id=part[0];int at=missions13Book.Find(id);
                if(at<0||!id.StartsWith("change_",StringComparison.Ordinal)){Missions13Check(false,"unknown "+entry);continue;}
                Missions13Unlock(at);
                if(at!=job)e.Times[at]=0;
                else{
                    if(part.Length>1){
                        if(!int.TryParse(part[1],out int mask)||mask<0||mask>3){Missions13Check(false,"bad scenario "+entry);continue;}
                        e.Times[ticket]=mask&1;e.Times[hand]=(mask>>1)&1;
                        e.When[ticket]=e.When[hand]=e.In.Clock;
                    }
                    if(e.Times[job]>0)e.When[job]=e.In.Clock-48;
                }
                int before=e.Times[at];
                bool pass=e.Ready(ticket),hattie=e.Ready(hand);
                yield return Missions13Play(id);
                if(at!=job||e.Times[job]!=before+1)continue;
                int dollars=200+Mathf.RoundToInt(700*e.Last.Cargo)+(before==0?1500:0);
                Missions13Check(Math.Abs(e.Last.Cash-dollars)<=1,"14 card "+entry,$"{e.Last.Cash} expected {dollars}");
                Missions13Check(!e.CanStart(job)&&!e.Ready(ticket)&&!e.Ready(hand),"12 closed and used "+entry);
                var copy=new A13.Engine(missions13Book);copy.Can.UnionWith(e.Can);
                bool restored=copy.Load(e.Save())==null;
                copy.In.Clock=e.When[job]+47.99;bool shut=!copy.CanStart(job);
                copy.In.Clock=e.When[job]+48;
                Missions13Check(restored&&shut&&copy.CanStart(job)&&copy.Cash==e.Cash,"12 saved cooldown "+entry);
                Missions13Note($"ticket {pass} Hattie {hattie} run {before+1} take {e.Last.Cargo:P0}");
            }
            Missions13LetGo();
            Debug.Log($"AMHERST heist29 probe done: {missions13ProbeFails} failed");
            Application.Quit(missions13ProbeFails==0?0:3);
        }

        // The short approach stays on the same side while stepping out of reach.
        IEnumerator Heist29Post(int actor,int side){
            var e=missions13;
            // From the actor as it is drawn: a guest's engine is not told where the cast stands.
            var thing=missions13Actors[actor];
            var centre=thing.at;
            var target=centre+new Vector2(Mathf.Cos(thing.facing),Mathf.Sin(thing.facing))*(side==0?-A13.Condition.PostSide:A13.Condition.PostSide);
            if(e.Look!=0)target+=(target-centre).normalized*2.8f;
            if(Vector2.Distance(player,target)>.6f)yield return Missions13WalkTo(target,.55f);
            yield return null;
        }

        // Watch even when the robot is inside a long drive. Only the driver spends.
        IEnumerator Heist29Watch(){
            var e=missions13;
            int last=-1;byte look=0;
            float start=missions13ProbeClock,call=-1,seen=-1;
            bool ticket=e.Ready(missions13Book.Find("change_ticket")),hand=e.Ready(missions13Book.Find("change_hattie"));
            int run=e.Times[e.Now.Index];string tag=$"heist-{run}-{ticket}-{hand}-";
            while(e.State==A13.State.Running&&e.Now.Id=="change_job"){
                var step=e.Now.Steps[e.StepIndex];string id=step.Id;
                float now=missions13ProbeClock;
                if(last!=e.StepIndex){
                    if(last>=0)Missions13Note($"{e.Now.Steps[last].Id} {(now-start)/60:F3} min");
                    last=e.StepIndex;start=now;
                    if(id=="call")call=now;
                    if(!coop16On&&(id=="paid"||id=="unpaid"||id=="roll"||id=="slip"))
                        Missions13Check((id=="paid"||id=="roll")==ticket,"10 exit "+id+" "+tag);
                    if(!coop16On){
                        if(id=="truck"||id=="rock"||id=="lose"||id=="drop")
                            Missions13Check(!string.IsNullOrEmpty(Heist29NoRide),"53 ride refused "+id+" "+tag);
                        if(id=="call")Missions13Check(StreetStars==(ticket?2:3),"10 call "+tag,StreetStars+" stars");
                        if(id=="held")Missions13Check(hand&&StreetStars<=1,"25 crossing "+tag,StreetStars+" stars");
                        if(id=="refund"||id=="question")Missions13Check((id=="refund")==(run==0),"12 ending "+tag,id);
                        if(id=="load")Missions13Check(e.Catches==0,"15 stepped back "+tag,e.Catches+" caught");
                    }
                    if(id=="bay"||id=="paid"||id=="unpaid"||id=="held"||id=="open"||id=="coins")
                        StartCoroutine(Missions13SnapAfter(tag+id,id=="coins"?2:.6f));
                }
                if(e.Look!=look){
                    look=e.Look;
                    if(look!=0)Missions13Picture13(tag+id+"-"+look+"-"+Time.frameCount);
                }
                if(call>=0&&seen<0)foreach(var cop in street13Cops)
                    if(cop!=null&&cop.on&&Vector2.Distance(cop.map,player)<150){seen=now-call;break;}
                if(e.Hush>0&&e.Hush<=10&&Heist29CanPay){
                    int cash=StreetCash;float hush=e.Hush;
                    yield return Missions13Press(Key.Digit1);
                    yield return Missions13Wait(.35f);
                    if(!coop16On&&e.State==A13.State.Running&&e.Hush>=0)
                        Missions13Check(StreetCash==cash-1&&Mathf.Abs(e.Hush-hush-20)<1,"24 dollar "+tag,$"{cash}->{StreetCash}, {hush}->{e.Hush}");
                }
                yield return null;
            }
            if(last>=0)Missions13Note($"last step {(missions13ProbeClock-start)/60:F3} min");
            if(missions13ProbeReal)Missions13Note($"11 police within 150 m in 40 s: {seen>=0&&seen<=40} ({seen:F1}s)");
            if(e.State==A13.State.Idle){
                Missions13Picture13(tag+"card");
                if(!coop16On)Missions13Check(Heist29NoRide==null,"53 ride restored "+tag);
            }
        }

        // P5 running-game checklist, numbers in PACKAGES.md. No simulated pass for an observation.
        // 1-8 lot, collisions, streaming, spare, sound and access: -heist29Lot, -missions13Places/Reach.
        // 9-17,20,24,25,38 above: also drive each mask, check HUD, .8 s retreat, empty wallet and cop release.
        // 18-19,21-23,26-27: -heist29Crew plus three exits, hiding, three impacts, ram and pickup.
        // 28-33: break off, arrest fades, quit, kill/reload at each checkpoint and pay, inject fault.
        // 34-35: -pad16Probe plus full pad play, wheel and steering in both seats.
        // 36-48: -coop16Probe -coop28All -coop16Only change_job checks start, steps and both payments.
        // Also compare lists, join/leave, tour, driver swaps, passenger, arrests and server restart.
        // 49-51: regression probes, profiler, packet size and screenshot review (including daytime).
        // 52-55: three passing offsets, refused ride, retry ownership and simultaneous payments on both hosts.
    }
    // Script the inputs at the mission boundary. No Unity objects, live save or test overrides.
    internal static class Heist29Story
    {
        internal static void Heist29Check(A13.Book book,Action<bool,string,string> check,bool baseOnly=false){
            int job=book.Find("change_job"),ticket=book.Find("change_ticket"),hand=book.Find("change_hattie");
            A13.Engine Fresh(){
                var e=new A13.Engine(book);
                e.Can.Add("candido");e.Can.Add("pickup");e.In.Clock=6.5;
                e.Times[book.Find("vega_arrival")]=1;
                return e;
            }
            var prep=Fresh();
            foreach(var id in new[]{"change_case","change_ticket","change_hattie"}){
                int i=book.Find(id);
                bool ok=prep.Start(i);
                for(int frame=0;ok&&frame<1500&&prep.State==A13.State.Running;frame++){
                    var w=prep.In;
                    void At(string place){var p=book.Places[book.FindPlace(place)];w.X=p.X;w.Y=p.Y;}
                    void Ride(){w.Driving=true;w.Vehicle=A13.Book.Vehicle("sedan");w.Actors[0].Here=w.Actors[0].Aboard=true;}
                    w.Vehicle=-1;w.Driving=false;w.Actors[0]=default;
                    switch(prep.Now.Steps[prep.StepIndex].Id){
                        case "meet":At("common_walk");w.Talk=0;break;
                        case "picture":At("common_walk");w.Shot=true;w.ShotHeading=90;break;
                        case "garage":Ride();At("cover");break;
                        case "plan":At("cover");break;
                        case "sample":Ride();At(prep.Count==0?"bay_middle":prep.Count==1?"bay_lane":"bay_south");break;
                        case "taste":At("change_taste");w.Talk=0;break;
                        case "answer":w.Answer=2;break;
                        case "ticket":w.Answer=0;break;
                        case "first":Ride();At("door_triangle");break;
                        case "second":Ride();At("fare_college");break;
                        case "sedan":case "pickup":w.X=prep.Cast[0].X;w.Y=prep.Cast[0].Y;break;
                        case "watch":w.Actors[1].Here=w.Actors[1].Arrived=true;break;
                        case "watchagain":w.Actors[2].Here=w.Actors[2].Arrived=true;break;
                        case "home":Ride();At("common_east");break;
                    }
                    prep.Step(.1f);
                    while(prep.Take(out _)){}
                }
                check(ok&&prep.State==A13.State.Idle&&prep.Times[i]==1&&prep.Last.Cash==(id=="change_case"?200:125),
                    "09 story "+id,$"{prep.State} {prep.StepIndex} {prep.Why}");
            }
            // Fail without advancing the goal on the same tick. The snapshot must survive a disk round trip.
            foreach(string failure in new[]{"machine","timeout","truck","host","busted","knocks"}){
                var e=Fresh();e.Times[book.Find("change_case")]=e.Times[ticket]=e.Times[hand]=1;
                if(!e.Start(job)){check(false,"28 start "+failure,"");continue;}
                int checkpoint=failure=="machine"?3:failure=="busted"||failure=="knocks"?12:6;
                var w=e.In;
                w.X=e.Cast[5].X;w.Y=e.Cast[5].Y;
                w.Actors[2]=new A13.Seen{Here=true,X=w.X+4,Y=w.Y};
                e.TestEnter(3);
                if(checkpoint>=6)e.TestEnter(6);
                if(checkpoint==12||failure=="timeout")e.TestEnter(7);
                if(checkpoint==12){e.TestEnter(8);e.TestEnter(12);}
                if(failure=="machine")w.Actors[5].Here=w.Actors[5].Arrived=true;
                if(failure=="truck")w.Actors[2].X+=180;
                if(failure=="host")w.Actors[4].Here=w.Actors[4].Down=true;
                if(failure=="busted")w.Busted=true;
                if(failure=="knocks"){
                    for(int n=0;n<3;n++){w.Hit=5;for(int t=0;t<11;t++)e.Step(.1f);}
                    check(Math.Abs(e.Cargo-.7375f)<.04f&&e.Hits==3,"26 three knocks",$"{e.Cargo} left, {e.Hits} hits");
                    continue;
                }
                for(int t=0;t<410&&e.State==A13.State.Running;t++)e.Step(.1f);
                string why=e.Why;
                string expected=failure=="machine"?"You parked on the machine.":failure=="truck"?"The truck is still waiting for you.":
                    failure=="timeout"?"Wendell would like to join you.":failure=="busted"?"Busted":e.Now.Texts[e.Now.HurtText];
                var restore=Fresh();
                string trouble=restore.Load(e.Save());
                check(trouble==null&&restore.State==A13.State.Stopped&&restore.Retry()&&restore.StepIndex==checkpoint
                    &&restore.PlaceOf(0)==e.PlaceOf(0)&&restore.Cash==0&&restore.Cast[2].Order==A13.Order.Stand,
                    "31 checkpoint "+failure,trouble??restore.StepIndex.ToString());
                check(e.State==A13.State.Stopped&&why.StartsWith(expected,StringComparison.Ordinal)&&e.Retry()
                    &&e.StepIndex==checkpoint&&e.Cash==0&&e.Times[hand]==1&&e.Times[ticket]==1&&e.When[hand]>=0&&e.When[ticket]>=0,
                    "28 failure "+failure,why);
                check(e.Quit()&&e.CastCount==0&&e.Cash==0&&e.CanStart(job),"30 leave "+failure,"");
            }
            var sample=Fresh();sample.Times[book.Find("change_case")]=1;
            var picks=new HashSet<string>();
            for(int i=0;i<20&&sample.Start(job);i++){
                picks.Add(book.Places[sample.PlaceOf(0)].Id);
                sample.Quit();while(sample.Take(out _)){}
            }
            check(picks.SetEquals(new[]{"over_1","over_2","over_3"}),"13 machine draw",string.Join(",",picks));
            var saved=Fresh();saved.Times[book.Find("change_case")]=1;
            saved.Times[hand]=saved.Times[ticket]=1;
            if(saved.Start(job)){
                saved.In.Vehicle=A13.Book.Vehicle("pickup");saved.In.Car=2;saved.In.Driving=true;
                foreach(int step in new[]{0,1,2,3,6,7,8,12,16,17}){
                    if(step!=0)saved.TestEnter(step);
                    if(!saved.Now.Steps[step].Checkpoint)continue;
                    var copy=Fresh();string error=copy.Load(saved.Save());
                    bool ok=error==null&&copy.Retry()&&copy.StepIndex==step&&copy.PlaceOf(0)==saved.PlaceOf(0)
                        &&copy.CastCount==8&&copy.Cash==0;
                    for(int k=0;k<8&&ok;k++){
                        var a=saved.Cast[k];var b=copy.Cast[k];
                        ok=a.Order==b.Order&&Math.Abs(a.X-b.X)<.05f&&Math.Abs(a.Y-b.Y)<.05f;
                    }
                    check(ok,"31 restore "+saved.Now.Steps[step].Id,error??"changed cast or machine");
                    while(saved.Take(out _)){}
                }
            }else check(false,"31 start checkpoint tour","");
            if(baseOnly)return;
            for(int mask=0;mask<4;mask++){
                var e=Fresh();
                e.Times[book.Find("change_case")]=1;
                bool pass=(mask&1)!=0,hattie=(mask&2)!=0;
                e.Times[ticket]=pass?1:0;e.Times[hand]=hattie?1:0;
                if(!e.Start(job)){check(false,"10 start "+mask,"");continue;}
                bool route=e.Skips(8)!=pass&&e.Skips(9)==pass&&e.Skips(10)!=pass&&e.Skips(11)==pass
                    &&e.Skips(13)!=hattie&&e.Skips(14)!=hattie&&e.WantedNow(e.Now.Steps[12])==(pass?2:3)
                    &&e.Now.Steps[14].Ease==1&&!e.Skips(18)&&e.Skips(19);
                check(route,"10 branches "+mask,"unexpected gate, call, crossing or refund");
                e.TestEnter(6);
                int box=5,truck=2;
                var w=e.In;
                float x=e.Cast[box].X,y=e.Cast[box].Y;
                w.X=x;w.Y=y;
                w.Actors[box]=new A13.Seen{Here=true,X=x,Y=y,Heading=92.1f};
                w.Actors[truck]=new A13.Seen{Here=true,X=x+4,Y=y};
                bool stay=mask==1,two=mask==2,delay=mask==3;
                float turn=-1,elapsed=0,working54=0;int looks=0;byte previous=0;
                bool timing=true,waited=false,both54=false;
                for(int f=0;f<2050&&e.State==A13.State.Running&&e.StepIndex==6;f++){
                    if(e.Look==1&&previous==0){turn=elapsed;looks++;}
                    if(e.Look==2&&previous==1)timing&=Math.Abs(elapsed-turn-2)<.101f;
                    if(two&&e.Look==0)working54+=.05f;
                    both54|=e.Posted==3;
                    previous=e.Look;
                    for(int k=0;k<(two?2:1);k++){
                        e.Side(box,k,out float sx,out float sy);
                        if(!stay&&e.Look!=0)sy+=k==0?-4:4;
                        w.Mates[k]=new A13.Mate{Here=true,Foot=true,X=sx,Y=sy};
                        if(k==0){w.X=sx;w.Y=sy;}
                    }
                    if(delay&&elapsed>30&&elapsed<85){w.Actors[truck].X=x+40;waited|=e.Holding>=.999f;}
                    else w.Actors[truck].X=x+4;
                    e.Step(.05f);elapsed+=.05f;
                    while(e.Take(out _)){}
                }
                string detail=$"{elapsed:F2}s, {looks} looks, {e.Catches} caught, {e.Why}";
                if(stay){
                    check(e.State==A13.State.Stopped&&e.Catches==3&&e.Retry()&&e.StepIndex==6&&e.Holding==0&&e.Ready(ticket)&&e.Cash==0,"16 third catch and retry",detail);
                }else{
                    bool ended=e.StepIndex==7&&e.Catches==0;
                    if(delay)check(ended&&waited&&elapsed>=85,"20 wait for truck",detail);
                    else if(two){
                        // A late second look can fall after the crew finishes.
                        var posts=e.Now.Steps[6].Need[0];
                        float expected54=posts.Hold/posts.Together;
                        check(ended&&both54&&looks>=1&&looks<=2&&Math.Abs(working54-expected54)<.11f&&
                            Math.Abs(elapsed-working54-looks*(A13.LookDef.Turning+A13.LookDef.Looking))<.21f,
                            "38 two sides",detail+$" work {working54:F2} of {expected54:F2}s");
                    }
                    else{
                        check(ended&&elapsed>=50&&elapsed<=75,"15 solo",detail);
                        check(timing&&looks>=2,"17 turning time",detail);
                    }
                }
            }
        }
    }
}
#endif
