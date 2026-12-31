using System;
using Amherst;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace AmherstEditor
{
    [InitializeOnLoad]
    public static class WashCheckRunner
    {
        const string Session="Amherst.Wash.Check";
        static Keyboard keyboard;
        static InputSettings previous;
        static double limit;
        static int step,site;
        static float began;
        static bool shot;
        static readonly ClubHatchParts.Model[] fleet=(ClubHatchParts.Model[])Enum.GetValues(typeof(ClubHatchParts.Model));
        static int car,blocked;
        static WashCheckRunner(){if(SessionState.GetBool(Session,false))Watch();}
        static void Watch(){
            limit=EditorApplication.timeSinceStartup+500;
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
                if(EditorApplication.timeSinceStartup>limit)throw new TimeoutException("Wash timeout "+step);
                if(!EditorApplication.isPlaying)return;
                var g=Homecoming.ClubHatchSession;
                if(!g||!g.ClubHatchReady||g.ClubHatchBusy)return;
                float age=Time.time-began;
                if(keyboard==null){
                    Time.captureDeltaTime=.05f;
                    previous=InputSystem.settings;
                    var settings=UnityEngine.Object.Instantiate(previous);
                    settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings=settings;
                    keyboard=InputSystem.AddDevice<Keyboard>();
                    if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)step=25;
                }
                void Next(int value){began=Time.time;step=value;}
                switch(step){
                    case 25:
                        Press(Key.Space);g.GarageView(site);Next(26);break;
                    case 26:
                        if(age<.65f)break;
                        g.GarageViewAim(site);Next(27);break;
                    case 27:
                        if(age<1.8f)break;
                        g.WashShot(site,"garage");
                        if(++site<g.GarageViewCount){Next(25);break;}
                        Debug.Log("WASH garage street views "+site);site=0;Next(0);break;
                    case 0:
                        Press(Key.Space);
                        g.GarageVisitWash(site);Next(12);break;
                    case 12:
                        if(age<.35f)break;
                        g.WashExterior(site);Next(23);break;
                    case 23:
                        if(age<.65f)break;
                        g.WashShot(site,"front");
                        Debug.Log("WASH approach "+g.WashTestInfo(site));
                        Press(Key.W);Next(13);break;
                    case 13:
                        if(age>6){
                            Debug.Log("WASH FAIL approach "+site+" "+g.WashTestInfo(site));g.WashProbe(site,"approach");blocked++;Next(24);break;
                        }
                        if(g.WashDistance(site)>g.WashSpeed*g.WashSpeed/23+.32f)break;
                        Debug.Log("WASH brake "+g.WashTestInfo(site));
                        Press(Key.S,Key.Space);Next(14);break;
                    case 14:
                        if(age<1.5f&&g.WashSpeed>.9f)break;
                        Press(Key.Space);g.WashTestSetup(site,site==3);g.WashFrame(site,true);Next(15);break;
                    case 15:
                        if(age<1.2f)break;
                        g.WashShot(site,"dirty");g.WashFrame(site);Next(1);break;
                    case 1:
                        if(age<1.3f)break;
                        Debug.Log("WASH place "+site+" "+g.WashTestInfo(site));
                        g.WashShot(site,"before");shot=false;Press(Key.E,Key.Space);Next(2);break;
                    case 2:
                        if(age<.2f)break;
                        if(!g.WashTestActive){Debug.Log("WASH FAIL E "+site+" "+g.WashTestInfo(site));blocked++;Next(24);break;}
                        Press(Key.Space);Next(3);break;
                    case 3:
                        if(!shot&&age>.59f){shot=true;g.WashShot(site,"foam");}
                        if(age<6.25f)break;
                        g.WashTestResult(site,true);g.WashShot(site,"after");
                        Debug.Log("WASH PASS service, damage and flat preserved "+site+" "+g.WashTestInfo(site));
                        g.WashFrame(site,true);Next(16);break;
                    case 16:
                        if(age<.5f)break;
                        g.WashShot(site,"clean");
                        Press(Key.W);Next(22);break;
                    case 22:
                        if(age>6){
                            Debug.Log("WASH FAIL exit "+site+" "+g.WashTestInfo(site));g.WashProbe(site,"exit");blocked++;Next(24);break;
                        }
                        if(!g.WashExited(site))break;
                        Debug.Log("WASH EXIT "+site+" "+g.WashTestInfo(site));Next(24);break;
                    case 24:
                        Press(Key.Space);
                        if(++site<g.WashCount){Next(0);break;}
                        if(blocked>0)throw new Exception("Blocked lanes "+blocked);
                        site=0;g.GarageVisitWash(site,0);Next(4);break;
                    case 4:
                        if(age<1.3f)break;
                        g.WashTestSetup(site);Press(Key.E,Key.Space);Next(5);break;
                    case 5:
                        if(age<.5f)break;
                        if(!g.WashTestActive)throw new Exception("No cancel test");
                        Press(Key.W);Next(6);break;
                    case 6:
                        if(age<1.15f)break;
                        g.WashTestResult(site,false);
                        Debug.Log("WASH PASS drive-away cancellation "+g.WashTestInfo(site));
                        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null){Press(Key.Space);Next(17);break;}
                        Press(Key.Space);g.ClubHatchRestart(new ClubHatchParts{model=ClubHatchParts.Model.Coupe});
                        Next(7);break;
                    case 7:
                        g.GarageVisitWash(0,0);Next(8);break;
                    case 8:
                        if(age<1.4f||!g.WashMeshReady())break;
                        Next(9);break;
                    case 9:
                        if(age<.55f)break;
                        if(!g.WashMeshPainted(false)){if(age>4)throw new Exception("No paint rub");break;}
                        Press(Key.Space,Key.E);Next(10);break;
                    case 10:
                        if(age<.3f)break;
                        if(!g.WashTestActive)throw new Exception("No polish "+g.WashTestInfo(0));
                        Press(Key.Space);Next(11);break;
                    case 11:
                        if(age<6.5f)break;
                        if(!g.WashMeshPainted(true)||!g.WashTestDone)throw new Exception("Polish failed "+g.WashTestInfo(0));
                        g.WashEndPictures();
                        Debug.Log("WASH PASS Coupe mesh polish, gouges and bent panels preserved");
                        Next(17);break;
                    case 17:
                        Time.captureDeltaTime=.1f;
                        if(car>=fleet.Length){
                            Debug.Log("WASH PASS "+car+" models through service");
                            Finish(0);break;
                        }
                        g.ClubHatchRestart(new ClubHatchParts{model=fleet[car]});Next(18);break;
                    case 18:
                        site=car%2;
                        g.GarageVisitWash(site,0);Next(19);break;
                    case 19:
                        if(age<1.25f)break;
                        if(!g.GarageDriving(new ClubHatchParts{model=fleet[car]})||g.WashDistance(site)>1)
                            throw new Exception("Missing "+fleet[car]+" "+g.WashTestInfo(site));
                        Press(Key.E,Key.Space);Next(20);break;
                    case 20:
                        if(age<.25f)break;
                        if(!g.WashTestActive)throw new Exception("Cannot service "+fleet[car]+" "+g.WashTestInfo(site));
                        Press(Key.Space);Next(21);break;
                    case 21:
                        if(age<6.2f)break;
                        g.WashFleetResult(site);
                        Debug.Log("WASH SERVICED "+fleet[car]+" at "+site);
                        car++;Next(17);break;
                }
            }catch(Exception ex){Debug.LogException(ex);Finish(2);}
        }
        static void Finish(int code){
            EditorApplication.update-=Tick;
            SessionState.EraseBool(Session);
            if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
            if(previous)InputSystem.settings=previous;
            EditorApplication.Exit(code);
        }
    }
}
