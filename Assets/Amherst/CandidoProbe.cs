using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using A13=Amherst.Activities;

// -amherstTest -detail -candidoProbe -candidoLock [-missions13Shot <folder>]
// A new game with Candido locked: the N key, his calls, his scene at the CVS played with the
// game's own keys, and the two kinds of old save. Saves nothing. A co-op guest is not covered:
// that takes a host and a guest, each with their own saved unlock.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial void CandidoProbeStart(){
            if(testing&&Valley.Has("-candidoProbe"))StartCoroutine(CandidoProbeTake());
        }
        IEnumerator CandidoRound(string what,bool reaches){
            bool seen=false;
            for(int i=0;i<5;i++){
                yield return Missions13Press(Key.N);
                yield return Missions13Wait(.6f);
                seen|=traveler==3;
            }
            Missions13Check(seen==reaches,what,$"roster {CandidoRoster} seen {seen}");
            while(traveler!=0){yield return Missions13Press(Key.N);yield return Missions13Wait(.6f);}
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
        IEnumerator CandidoProbeTake(){
            while(!ready)yield return null;
            missions13ProbeId="candido";
            StartCoroutine(Missions13Clock());
            yield return Missions13Frames(30);
            var e=missions13;mute=true;move10Known=true;move10On=!Valley.Off("move10");
            int arrival=missions13Book.Find("vega_arrival");
            Missions13Check(candidoLocked&&CandidoRoster==3,"locked at the start (needs -candidoLock)",candidoLocked+" "+CandidoRoster);
            Missions13Check(!e.Can.Contains("candido")&&!e.CanStart(arrival),"no calls while locked");
            yield return CandidoRound("N leaves him out",false);

            Valley.RequestHour(12,true);missions13AskedHour=12;missions13ClockWait=4;
            Teleport(CandidoKerb+new Vector2(0,25),WorldData.Heading(Vector2.down));
            yield return Missions13Frames(40);
            yield return Missions13Out();
            yield return Missions13Travel(CandidoSpot,true,2.6f);
            yield return Missions13Wait(1);
            Missions13Check(candidoMan!=null&&candidoSeen,"he stands at the CVS",$"hour {Valley.Hour:F1} distance {Vector2.Distance(player,CandidoSpot):F1}");
            Missions13Picture13("candido_cvs");
            if(candidoMan==null){Application.Quit(3);yield break;}
            float began=missions13ProbeClock;var shot=new System.Collections.Generic.HashSet<CandidoBeat>();
            while(candidoLocked&&missions13ProbeClock-began<600){
                if(candidoMan==null){Missions13Check(false,"scene stayed","gone at "+player);break;}
                var beat=candidoBeat;
                if((beat==CandidoBeat.Carts||beat==CandidoBeat.Bag||beat==CandidoBeat.Burning)&&shot.Add(beat))Missions13Picture13("candido_"+beat);
                switch(beat){
                    case CandidoBeat.Waiting:
                        yield return Missions13Travel(candidoMan.at,true,2.4f);
                        yield return Missions13Press(Key.E);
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
            Missions13Check(!candidoLocked&&CandidoRoster==4&&e.Can.Contains("candido"),"unlocked by the scene",candidoBeat.ToString());
            Missions13Check(e.CanStart(arrival),"his first call is open");
            yield return CandidoRound("N reaches him",true);

            // Old saves.
            void Lock(){candidoLocked=true;e.Can.Remove("candido");}
            Lock();CandidoLoaded();
            Missions13Check(candidoLocked,"old save with nothing of his stays locked");
            int was=e.Times[arrival];
            Lock();e.Times[arrival]=1;CandidoLoaded();
            Missions13Check(!candidoLocked,"old save with a mission of his done");
            e.Times[arrival]=was;
            Lock();int own=traveler;traveler=3;CandidoLoaded();traveler=own;
            Missions13Check(!candidoLocked,"old save that had chosen him");
            Debug.Log($"AMHERST candido probe done: {missions13ProbeFails} failed");
            Application.Quit(missions13ProbeFails==0?0:3);
        }
    }
}
