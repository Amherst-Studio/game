using System;
using Amherst;
using UnityEditor;
using UnityEngine;

namespace AmherstEditor
{
    [InitializeOnLoad]
    public static class FleetRaceCheckRunner
    {
        const string Key="Amherst.FleetRaceCheck";
        static bool began,failed;
        static double deadline;
        static FleetRaceCheckRunner(){
            if(SessionState.GetBool(Key,false))Watch();
        }
        static void Watch(){
            deadline=EditorApplication.timeSinceStartup+5400;
            EditorApplication.update-=Tick;
            EditorApplication.update+=Tick;
        }
        public static void Run(){
            if(!Application.isBatchMode)throw new InvalidOperationException("Run in a batch Editor");
            SessionState.SetBool(Key,true);
            Watch();
            ClubHatchDrive.Start(ClubHatchBuild.Current());
        }
        static void OnLog(string message,string trace,LogType type){
            if(type!=LogType.Exception&&type!=LogType.Assert)return;
            // A reflection probe can initialise URP in the null graphics device.
            // Keep its diagnostic in the log. Gameplay errors still fail the run.
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null&&
               (trace.Contains("UnityEngine.Rendering.")||message.Contains("GTAO compute shader"))&&
               !trace.Contains("Amherst."))return;
            failed=true;
        }
        static void Tick(){
            try{
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Fleet race timeout");
                if(!EditorApplication.isPlaying)return;
                var game=Homecoming.ClubHatchSession;
                if(!game||!game.ClubHatchReady)return;
                if(!began){
                    began=true;
                    Time.captureDeltaTime=.05f;
                    Application.SetStackTraceLogType(LogType.Log,StackTraceLogType.None);
                    Application.logMessageReceived+=OnLog;
                    if(Array.IndexOf(Environment.GetCommandLineArgs(),"-drivingSafety")>=0)game.MeasureDrivingSafety();
                    else game.MeasureFleetRaces();
                }
                if(failed||game.FleetRacesDone)Finish(!failed&&game.FleetRacesValid?0:2);
            }catch(Exception ex){Debug.LogException(ex);Finish(2);}
        }
        static void Finish(int code){
            Application.logMessageReceived-=OnLog;
            EditorApplication.update-=Tick;
            SessionState.EraseBool(Key);
            EditorApplication.Exit(code);
        }
    }
}
