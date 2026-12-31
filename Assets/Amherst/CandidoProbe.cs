#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using A13=Amherst.Activities;

// -amherstTest -detail -candidoProbe -candidoLock [-missions13Shot <folder>]
// A new game with Candido locked: the N key, his calls, his scene at the CVS played with the
// game's own keys, walking off in the middle and after the fire, and the two kinds of old save.
// Nothing is skipped: he drives there. The unlock is saved and read back under a key of its own.
// A co-op guest is not covered: that takes a host and a guest, each with their own saved unlock.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial void CandidoProbeStart(){
            if(testing&&Valley.Has("-candidoProbe"))StartCoroutine(CandidoProbeTake());
        }
        IEnumerator CandidoRound(string what,bool reaches){
            // N now returns to the previous traveler. The strip owns the unlock gate.
            while(Switch30Lives==null)yield return null;
            bool seen=Switch30Gate(3,Switch30Block.Free)!=Switch30Block.Locked;
            Missions13Check(seen==reaches,what,$"roster {CandidoRoster} seen {seen}");
        }
        // Walk into something from the side that is away from 'from'.
        IEnumerator CandidoBump(Vector2 at,Vector2 from){
            var side=(at-from).normalized;
            yield return Missions13WalkTo(at-side*1.8f,.4f);
            float end=missions13ProbeClock+1.2f;
            while(missions13ProbeClock<end){heading=WorldData.Heading(at-player);Missions13Hold(Key.W,true);yield return null;}
            Missions13LetGo();
            yield return Missions13Wait(1.2f);
        }
        // Where the robot is, now and then, for a run that stops half way.
        IEnumerator CandidoWatch(){
            float clock=-1;
            while(true){
                yield return new WaitForSecondsRealtime(20);
                Debug.Log($"PROBE NOTE candido at {missions13ProbeClock:F0} s: {candidoBeat} walking {walking} player {player} car {parked} ride {candidoRide?.at} man {candidoMan?.at} stars {StreetStars}");
                // A menu stops the clock and with it every wait in this run. Say which one, then give the slot back.
                if(missions13ProbeClock==clock){
                    Missions13Check(false,"the world keeps running",$"page {page} typing {typing} frozen {World16Frozen} scale {Time.timeScale} pad lost {Pad16.Lost} dealer {DealerUp78} beat {candidoBeat}");
                    Application.Quit(3);yield break;
                }
                clock=missions13ProbeClock;
            }
        }
        IEnumerator CandidoProbeTake(){
            while(!ready)yield return null;
            missions13ProbeId="candido";
            StartCoroutine(Missions13Clock());
            StartCoroutine(CandidoWatch());
            yield return Missions13Frames(30);
            var e=missions13;mute=true;move10Known=true;move10On=!Valley.Failed("move10");
            int arrival=missions13Book.Find("vega_arrival");
            missions13ProbeReal=true;
            Missions13Check(candidoLocked&&CandidoRoster==3,"locked at the start (needs -candidoLock)",candidoLocked+" "+CandidoRoster);
            Missions13Check(!e.Can.Contains("candido")&&!e.CanStart(arrival),"no calls while locked");
            yield return CandidoRound("N leaves him out",false);

            Valley.RequestHour(12,true);missions13AskedHour=12;missions13ClockWait=4;
            yield return Missions13Travel(CandidoSpot,true,2.6f);
            yield return Missions13Wait(1);
            Missions13Check(candidoMan!=null&&candidoSeen,"he stands at the CVS",$"hour {Valley.Hour:F1} distance {Vector2.Distance(player,CandidoSpot):F1}");
            Missions13Picture13("candido_cvs");
            if(candidoMan==null){Application.Quit(3);yield break;}
            float began=missions13ProbeClock;var shot=new System.Collections.Generic.HashSet<CandidoBeat>();
            bool walkedOff=false,boxed=false;int lost=0;
            while(candidoLocked&&missions13ProbeClock-began<900){
                if(candidoMan==null){
                    // Arrested or lost on the way: back again, as a player would.
                    if(candidoBeat!=CandidoBeat.Waiting||++lost>4){Missions13Check(false,"scene stayed","gone at "+player);break;}
                    Debug.Log($"PROBE NOTE candido away from the scene at {player}, stars {StreetStars}: going back");
                    yield return Missions13Travel(CandidoSpot,true,2.6f);
                    yield return Missions13Wait(1);
                    continue;
                }
                // Once, in the middle: walk away. It has to start again and he stays locked.
                if(!walkedOff&&candidoBeat==CandidoBeat.Bag){
                    walkedOff=true;
                    // Stay on the west sidewalk. Driving through the square can start a pursuit.
                    var near124Candido=new Vector2(-414.5f,1411);
                    var mid124Candido=new Vector2(-414.4f,1301);
                    yield return Missions13WalkTo(near124Candido,3);
                    yield return Missions13WalkTo(mid124Candido,4);
                    yield return Missions13WalkTo(new Vector2(-408,1212),5);
                    yield return Missions13Wait(1);
                    float distance124Candido=Vector2.Distance(player,CandidoSpot);
                    Missions13Check(distance124Candido>220&&candidoLocked&&candidoBeat==CandidoBeat.Waiting,"walking off early starts the scene again",candidoBeat+" "+candidoLocked+" "+distance124Candido);
                    // Get back within walking range before the travel helper tries to fetch the car.
                    yield return Missions13WalkTo(mid124Candido,4);
                    yield return Missions13WalkTo(near124Candido,3);
                    continue;
                }
                var beat=candidoBeat;
                if((beat==CandidoBeat.Carts||beat==CandidoBeat.Bag||beat==CandidoBeat.Burning)&&shot.Add(beat))Missions13Picture13("candido_"+beat);
                switch(beat){
                    case CandidoBeat.Waiting:
                        yield return Missions13Travel(candidoMan.at,true,2.4f);
                        if(!boxed&&walking){
                            // A car where his has to stand: he sends the player to move it.
                            boxed=true;parked=CandidoKerb;
                            yield return Missions13Press(Key.E);
                            yield return Missions13Wait(1);
                            Missions13Check(candidoBeat==CandidoBeat.Waiting&&candidoRide==null,"he waits until the car in his spot is moved",candidoBeat.ToString());
                        }
                        if(walking&&CandidoBoxed())parked=CandidoKerb+new Vector2(-9.6f,-10.6f);
                        yield return Missions13Press(Key.E);
                        if(candidoAsk278)yield return Missions13Press(missions13Digits[0]);
                        yield return Missions13Wait(1);
                        break;
                    case CandidoBeat.Carts:
                        foreach(var cart in candidoCarts)
                            if(cart!=null&&Vector2.Distance(cart.at,candidoRide.at)<=5.2f){yield return CandidoBump(cart.at,candidoRide.at);break;}
                        break;
                    case CandidoBeat.Bag:
                        yield return Missions13Travel(candidoBag.at,true,1.8f);
                        yield return Missions13Wait(.5f);
                        break;
                    case CandidoBeat.Return:
                        yield return Missions13Travel(candidoMan.at,true,2.4f);
                        yield return Missions13Wait(1);
                        break;
                    case CandidoBeat.Start:
                        yield return Missions13Travel(candidoRide.at+new Vector2(-2.2f,0),true,.8f);
                        yield return Missions13Press(Key.E);
                        if(candidoAsk278)yield return Missions13Press(missions13Digits[0]);
                        yield return Missions13Wait(1);
                        break;
                    case CandidoBeat.Push:{
                        yield return Missions13WalkTo(candidoRide.at+new Vector2(0,-3),.6f);
                        float end=missions13ProbeClock+2;
                        while(candidoBeat==CandidoBeat.Push&&missions13ProbeClock<end){heading=WorldData.Heading(candidoRide.at-player);Missions13Hold(Key.W,true);yield return null;}
                        Missions13LetGo();
                    }break;
                    case CandidoBeat.Runaway:
                        yield return Missions13Travel(candidoRide.at,true,3);
                        yield return Missions13Press(Key.E);
                        yield return Missions13Wait(.3f);
                        break;
                    default:yield return Missions13Wait(1);break;
                }
                yield return null;
            }
            Missions13LetGo();
            Debug.Log($"PROBE NOTE candido scene {missions13ProbeClock-began:F0} s for the robot, stopped at {candidoBeat}");
            Missions13Check(!candidoLocked&&CandidoRoster==4&&e.Can.Contains("candido"),"unlocked when the car burns",candidoBeat.ToString());
            Missions13Check(candidoBeat==CandidoBeat.Burning&&CandidoTalking,"he is won before he has finished talking",candidoBeat.ToString());
            Missions13Picture13("candido_Burning");
            yield return Missions13Travel(CandidoSpot+new Vector2(0,320),false,20);
            yield return Missions13Wait(2);
            Missions13Check(!candidoLocked&&candidoMan==null&&missions13Fires.Count==0,"driving off during the last words keeps him",$"{candidoLocked} {candidoBeat} fires {missions13Fires.Count}");
            Missions13Check(CandidoSaved==2,"the unlock is saved",CandidoSaved.ToString());
            // As a new start of the game reads it.
            candidoLocked=true;e.Can.Remove("candido");
            candidoLocked=CandidoSaved<2;if(!candidoLocked)e.Can.Add("candido");
            Missions13Check(!candidoLocked,"and read back");
            // His first call comes once one other job is done.
            int other=missions13Book.Find("overdue"),had=e.Times[other];
            e.Times[other]=1;
            Missions13Check(e.CanStart(arrival),"his first call is open");
            e.Times[other]=had;
            yield return CandidoRound("N reaches him",true);

            // Old saves.
            void Lock(){candidoLocked=true;e.Can.Remove("candido");U4Save.Set(CandidoKey,null);}   // such a save has no entry for him
            Lock();CandidoLoaded();
            Missions13Check(candidoLocked,"old save with nothing of his stays locked");
            int was=e.Times[arrival];
            Lock();e.Times[arrival]=1;CandidoLoaded();
            Missions13Check(!candidoLocked,"old save with a mission of his done");
            e.Times[arrival]=was;
            Lock();int own=traveler;traveler=3;CandidoLoaded();traveler=own;
            Missions13Check(!candidoLocked,"old save that had chosen him");
            CandidoSave(0);
            Debug.Log($"AMHERST candido probe done: {missions13ProbeFails} failed");
            Application.Quit(missions13ProbeFails==0?0:3);
        }
    }
}
#endif
