#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Dictionary<string,int> voices278;
        int talkFailures278;

        void Check278(bool ok,string what){
            if(!ok)talkFailures278++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} talk278 {what}");
        }

        IEnumerator Talk278Probe(){
            talkFailures278=1; // A stopped coroutine must fail the run.
            Require(missions13!=null,"talk278 needs the mission book");
            var prior=Time.captureDeltaTime;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            var pad=InputSystem.AddDevice<Gamepad>();
            var end=new WaitForEndOfFrame();
            try{
                Time.captureFramerate=60;
                page=0;missions13.Still(3600);
                System.Array.Fill(missions13.Offered,true);
                yield return Settle(15);
                voices278=new Dictionary<string,int>();
                heard278=null;
                int job=missions13Book.Find("slice");
                for(int i=0;i<missions13Book.Activities.Length;i++){
                    var a=missions13Book.Activities[i];
                    string line=a.Texts[a.Message];
                    voices278.Clear();
                    Missions13Ask(i,true);
                    Silence278();
                    missions13Offer=-1;
                    Missions13Ask(i,true);
                    Check278(voices278.TryGetValue(line,out int count)&&count==1&&missions13SaidLeft<=0,
                        $"{a.Id} {missions13OfferWho} voice calls={count}");
                    missions13Offer=-1;
                }
                var store=new Valley.Store();
                Cine132Store(store,true);Cine132Store(store,false);
                Check278(Heard278(job),"offer survives save and load");
                missions13Day++;
                Check278(!Heard278(job),"new day allows a greeting");
                Missions13Unlock(job);
                missions13.Times[job]=0;
                missions13Tracked=job;
                var site=missions13Starts[job];
                Place(site,0);
                yield return Settle(40);
                var giver=missions13Givers[job];
                Require(giver?.body?.rig!=null,"talk278 missing giver");
                bool placed=false;
                for(int k=0;k<12&&!placed;k++){
                    var ahead=WorldData.Direction(k*Mathf.PI/6);
                    var stand=giver.at-ahead*2.35f;
                    if(!Missions13Free(stand))continue;
                    Place(stand,WorldData.Heading(ahead));
                    ParkAside(stand-ahead*14,ahead);
                    walking=true;SetView33(0);Pose(1);
                    introShotVisited=true;introShotSite=site;
                    yield return Settle(20);
                    placed=IntroShotPlace(giver.body.rig,giver.body.root.transform.position)&&
                        Heads160Clear(new ViewTalk32(lens),EyesTalk32(giver.body.rig));
                }
                Require(placed,"talk278 could not find an open shoulder");
                var center=player;
                float height=0,turn=0;
                for(int view=0;view<2;view++){
                    onFootView=view!=0;Pose(1);
                    var before=new ViewTalk32(lens);
                    for(int n=0;n<90;n++){
                        float sign=(n&1)==0?1:-1;
                        player=center+new Vector2(.015f,.02f)*sign;
                        bodyAngle+=.15f;
                        m10ViewY+=.18f*sign;
                        Pose(1f/60);
                        height=Mathf.Max(height,Mathf.Abs(lens.transform.position.y-before.eye.y));
                        turn=Mathf.Max(turn,Quaternion.Angle(before.turn,lens.transform.rotation));
                        before=new ViewTalk32(lens);
                    }
                }
                Check278(height<=.015f&&turn<=.1f,$"jolts step={height:F4} m rotation={turn:F3} degrees");
                onFootView=false;player=center;bodyAngle=heading;Pose(1);
                yield return Settle(15);
                voices278.Clear();
                var def=missions13Book.Activities[job];
                string words=def.Texts[def.Message];
                var names=new[]{"mouse","number","controller","mouse break","stick break"};
                for(int pass=0;pass<names.Length;pass++){
                    if(pass>3){
                        heading=yaw=bodyAngle=WorldData.Heading(giver.at-player);pitch=gaze=0;
                        Pose(1);yield return Settle(12);
                    }
                    missions13Declined.Remove(job);
                    var last=new ViewTalk32(lens);
                    Missions13Ask(job);
                    Check278(Intro278&&shotCamera&&Count278==2,names[pass]+" in scene");
                    float enter=0,exit=0,inTurn=0,outTurn=0;
                    bool clear=true,answered=false;
                    for(int frame=0;frame<220;frame++){
                        if(frame==50)InputSystem.QueueStateEvent(mouse,new MouseState{delta=new Vector2(135,0)});
                        if(frame==54)InputSystem.QueueStateEvent(mouse,new MouseState{delta=new Vector2(6,1)});
                        if(frame==60){
                            Check278(Intro278,"small motion stays in scene");
                            if(pass==0){
                                var point=new Vector2(Screen.width*.5f,Screen.height-(Top278(2)+60)*Hud.Scale);
                                InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));
                            }
                            if(pass==1)InputSystem.QueueStateEvent(keyboard,new KeyboardState(Actions.Legacy(Cmd.Answer2)));
                            if(pass==2)InputSystem.QueueStateEvent(pad,new GamepadState(GamepadButton.DpadDown));
                        }
                        if(frame==61){
                            InputSystem.QueueStateEvent(mouse,new MouseState());
                            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                            InputSystem.QueueStateEvent(pad,new GamepadState());
                        }
                        if(pass==2&&frame==63)InputSystem.QueueStateEvent(pad,new GamepadState(GamepadButton.South));
                        if(pass==2&&frame==64)InputSystem.QueueStateEvent(pad,new GamepadState());
                        if(pass==3&&frame>=61&&frame<68&&Intro278)
                            InputSystem.QueueStateEvent(mouse,new MouseState{delta=new Vector2(20,0)});
                        if(pass==4&&frame>=61&&frame<99)
                            InputSystem.QueueStateEvent(pad,new GamepadState{rightStick=Intro278?Vector2.right:default});
                        yield return null;
                        yield return end;
                        var now=new ViewTalk32(lens);
                        float distance=Vector3.Distance(last.eye,now.eye),degrees=Quaternion.Angle(last.turn,now.turn);
                        if(Intro278){
                            enter=Mathf.Max(enter,distance);inTurn=Mathf.Max(inTurn,degrees);
                            var face=EyesTalk32(giver.body.rig);
                            clear&=ClearTalk32(face,now.eye)&&Heads160Clear(now,face)&&!LensInWall();
                        }else{
                            exit=Mathf.Max(exit,distance);outTurn=Mathf.Max(outTurn,degrees);
                            if(frame>=60&&!returningTalk32){answered=true;break;}
                        }
                        last=now;
                    }
                    Check278(clear&&answered&&enter<=.12f&&exit<=.12f&&inTurn<=3&&outTurn<=3,
                        $"{names[pass]} clear={clear} entry={enter:F4} m/{inTurn:F3} deg return={exit:F4} m/{outTurn:F3} deg");
                    Check278(pass>=3?missions13Offer==job&&!Intro278:missions13Offer<0&&Missions13Turned(job),names[pass]+" decision");
                    missions13Offer=-1;StopTalk32();
                }
                Check278(voices278.TryGetValue(words,out int calls)&&calls==1,$"scene and revisits voice calls={calls}");
                heading=yaw=bodyAngle=WorldData.Heading(giver.at-player);pitch=gaze=0;
                Pose(1);yield return Settle(12);
                if(Valley.Has("-talk278Film")){
                    missions13Day++;missions13Declined.Remove(job);
                    (Vector3 eye,Vector3 aim,float fov) Frame278(float t){
                        if(t==0)Missions13Ask(job);
                        if(t>=3&&Intro278)IntroShotEnd();
                        var view=lens.transform;
                        return (view.position,view.position+view.forward*2,lens.fieldOfView);
                    }
                    yield return Gif235Film("talk278",4.5f,Frame278);
                    Check278(gif235Clear,"film visibility");
                    missions13Offer=-1;
                }

                // Take the long approach too, then keep the scene through the first goal.
                voices278.Clear();missions13Day++;missions13Declined.Remove(job);
                cine132Seen=null;
                Missions13Ask(job);
                yield return Settle(150);
                Check278(Intro278&&shotCamera,"portrait holds for a decision");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Actions.Legacy(Cmd.Answer1)));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return end;
                Check278(missions13.State==Activities.State.Running&&Cine132Active&&shotCamera&&!returningTalk32,
                    "accept directly into opening");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Actions.Legacy(Cmd.Phone)));
                yield return Settle(54);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return Settle(90);
                Check278(!Cine132Active&&!returningTalk32&&!shotCamera&&missions13Offer<0&&
                    voices278.TryGetValue(words,out var heard)&&heard==1,"skip without offer replay");
                foreach(var pair in voices278)Check278(pair.Value==1,$"opening voice calls={pair.Value} {pair.Key}");
            }finally{
                voices278=null;Time.captureDeltaTime=prior;
                InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(pad);
                StopTalk32();
            }
            talkFailures278--;
            Debug.Log($"PROBE talk278 done failures={talkFailures278}");
        }
    }
}
#endif
