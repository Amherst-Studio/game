using System;
using Amherst;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace AmherstEditor
{
    [InitializeOnLoad]
    public static class MechanicCheckRunner
    {
        const string Session="Amherst.Mechanic.Check";
        static Keyboard keyboard;
        static InputSettings previous;
        static double limit;
        static int step,hits,order,site,end,failed,passed;
        static bool lifted,lowered,entered,exited;
        static float previousDoor;
        static int filmSite=-1,filmFrame,lastFrame=-1;
        static int Argument(string name,int fallback){
            var args=Environment.GetCommandLineArgs();
            int k=Array.IndexOf(args,name);
            return k<0?fallback:int.Parse(args[k+1]);
        }
        static int began;
        static MechanicCheckRunner(){if(SessionState.GetBool(Session,false))Watch();}
        static void Watch(){
            limit=EditorApplication.timeSinceStartup+1800;
            EditorApplication.update-=Tick;EditorApplication.update+=Tick;
        }
        public static void Run(){
            if(!Application.isBatchMode)throw new Exception("Requires a separate batch Editor");
            Watch();SessionState.SetBool(Session,true);
            ClubHatchDrive.Start(ClubHatchBuild.ForModel(ClubHatchParts.Model.ClubHatch));
        }
        static void Press(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
        static void Tick(){
            try{
                if(EditorApplication.timeSinceStartup>limit)throw new TimeoutException("Mechanic timeout "+step);
                if(!EditorApplication.isPlaying)return;
                var g=Homecoming.ClubHatchSession;
                if(!g||!g.ClubHatchReady||g.ClubHatchBusy)return;
                float age=(Time.frameCount-began)*Time.captureDeltaTime;
                if(keyboard==null){
                    site=Argument("-firstBay",0);
                    filmSite=Argument("-filmBay",-1);
                    end=Argument("-lastBay",Homecoming.MechanicLocations().Count-1);
                    Time.captureDeltaTime=.05f;
                    previous=InputSystem.settings;
                    var settings=UnityEngine.Object.Instantiate(previous);
                    settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings=settings;
                    keyboard=InputSystem.AddDevice<Keyboard>();
                }
                void Next(int value){began=Time.frameCount;step=value;}
                if(site==filmSite&&Time.frameCount!=lastFrame&&
                    (step==2&&age>=1.4f||step>=3&&step<=5||step==16||step==19)){
                    lastFrame=Time.frameCount;
                    g.MechanicPicture("frame-"+(filmFrame++).ToString("D4"));
                }
                if(step>1){
                    float door=g.DoorTravel;
                    if(door>0&&door<1){
                        if(door>previousDoor){
                            if(!lifted&&door>=.4f){lifted=true;g.MechanicPicture("lifting");}
                        }else if(door<previousDoor&&!lowered&&door<=.6f){
                            lowered=true;g.MechanicPicture("lowering");
                        }
                    }
                    if(Mathf.Abs(g.ToDoor)<2.2f){
                        if(!g.DoorClear)throw new Exception("Door obstructed crossing "+g.MechanicStatus);
                        if(step==3||step==4)entered=true;
                        if(step==16)exited=true;
                    }
                    previousDoor=door;
                }
                if(age>9&&step>1)throw new TimeoutException("Mechanic step "+step+" "+g.MechanicStatus);
                switch(step){
                    case 0:
                        if(site>end){
                            Debug.Log($"MECHANIC SUMMARY passed={passed} failed={failed}");
                            Finish(failed==0&&passed>0?0:2);return;
                        }
                        Debug.Log("MECHANIC RUN "+site+" "+Homecoming.MechanicLocations()[site]);
                        lifted=lowered=entered=exited=false;
                        previousDoor=order=0;
                        Press(Key.Space);g.MechanicTestSave();g.GarageVisitMechanic(site);Next(1);break;
                    case 1:
                        g.MechanicPictureStart();Next(2);break;
                    case 2:
                        if(age<2)break;
                        Debug.Log("MECHANIC approach "+g.MechanicStatus);
                        g.MechanicPicture("approach");hits=g.MechanicHits;
                        if(g.DoorTravel!=0||g.DoorClear)throw new Exception("Expected closed shutter "+g.MechanicStatus);
                        Press(Key.W);Next(3);break;
                    case 3:
                        if(g.MechanicRemaining>g.WashSpeed*g.WashSpeed/23+.32f){
                            if(age>5){g.MechanicPicture("blocked");throw new Exception("Blocked "+g.MechanicStatus);}
                            break;
                        }
                        Press(Key.S,Key.Space);Next(4);break;
                    case 4:
                        if(age<1.45f&&g.WashSpeed>.9f)break;
                        Press(Key.Space);Next(5);break;
                    case 5:
                        if(age<1.4f)break;
                        Debug.Log("MECHANIC stop "+g.MechanicStatus);
                        g.MechanicPicture("stop");
                        if(!lifted||!entered||!g.MechanicAtStop||g.MechanicHits!=hits)throw new Exception("Bad stop "+g.MechanicStatus);
                        Press(Key.E,Key.Space);Next(6);break;
                    case 6:
                        if(age<.24f)break;
                        Press(Key.Space);g.MechanicCheck("open");g.MechanicPicturePanel();Next(7);break;
                    case 7:
                        if(age<1.2f)break;
                        g.MechanicPicture("repair");g.MechanicPress("checkout");Next(8);break;
                    case 8:
                        if(age<.3f)break;
                        g.MechanicCheck("confirm");g.MechanicPress("checkout");Next(9);break;
                    case 9:
                        if(age<.4f)break;
                        g.MechanicCheck("repair");g.MechanicCheck("inspect");Next(10);break;
                    case 10:
                        if(age<.6f)break;
                        g.MechanicPicture("tires");g.MechanicPress("checkout");Next(11);break;
                    case 11:
                        if(age<.24f)break;
                        g.MechanicPress("cancel");g.MechanicCheck("cancel");g.MechanicCheck("poor");Next(12);break;
                    case 12:
                        if(age<.7f)break;
                        g.MechanicPicture("mechanic");g.MechanicPress("checkout");Next(13);break;
                    case 13:
                        if(age<.35f)break;
                        g.MechanicPress("checkout");Next(14);break;
                    case 14:
                        if(age<.6f)break;
                        g.MechanicCheck("fit");g.MechanicPicture("installed");Next(17);break;
                    case 17:
                        if(age<.15f)break;
                        if(order<g.MechanicOrders){g.MechanicOrder(order,true);Next(18);break;}
                        g.MechanicPictureEnd();
                        g.MechanicPress("leaveBay");g.MechanicPictureStart();Next(15);break;
                    case 18:
                        if(age<.15f)break;
                        g.MechanicOrder(order++,false);Next(17);break;
                    case 15:
                        if(age<.3f)break;
                        if(g.MechanicWindow)throw new Exception("Cannot dismiss");
                        Press(Key.S);Next(16);break;
                    case 16:
                        if(g.ToDoor> -g.ExitDistance-.05f)break;
                        Press(Key.Space);Next(19);break;
                    case 19:
                        if(age<2)break;
                        if(!exited||!lowered)throw new Exception("Missing exit or close "+g.MechanicStatus);
                        if(g.MechanicHits!=hits)throw new Exception("Exit collision "+g.MechanicStatus);
                        g.MechanicCheck("exit");g.MechanicPicture("closed");g.MechanicPictureEnd();passed++;site++;Next(0);break;
                }
            }catch(Exception e){
                Debug.LogException(e);
                Homecoming.ClubHatchSession?.MechanicPictureEnd();
                var game=Homecoming.ClubHatchSession;
                if(step<=1||game==null||EditorApplication.timeSinceStartup>limit){Finish(2);return;}
                Debug.LogError("MECHANIC FAILED "+site+" step="+step+" "+game.MechanicStatus);
                failed++;
                if(game.MechanicWindow)game.MechanicPress("leaveBay");
                Press(Key.Space);site++;step=0;
            }
        }
        static void Finish(int code){
            EditorApplication.update-=Tick;SessionState.EraseBool(Session);
            if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
            if(previous)InputSystem.settings=previous;
            EditorApplication.Exit(code);
        }
    }
}
