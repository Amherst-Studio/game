using System;
using Amherst;
using UnityEditor;
using UnityEngine;

namespace AmherstEditor
{
    // -batchmode -nographics -executeMethod AmherstEditor.FleetTrafficCheckRunner.Run
    [InitializeOnLoad]
    public static class FleetTrafficCheckRunner
    {
        const string Key="Amherst.FleetTrafficCheck";
        static bool began;
        static double deadline;
        static FleetTrafficCheckRunner(){
            if(SessionState.GetBool(Key,false))Watch();
        }
        static void Watch(){
            deadline=EditorApplication.timeSinceStartup+900;
            EditorApplication.update-=Tick;
            EditorApplication.update+=Tick;
        }
        public static void Run(){
            if(!Application.isBatchMode)throw new InvalidOperationException("Use a batch Editor");
            SessionState.SetBool(Key,true);
            Watch();
            ClubHatchDrive.Start(ClubHatchBuild.Current());
        }
        static void Tick(){
            try {
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Fleet drive timed out");
                if(!EditorApplication.isPlaying)return;
                var game=Homecoming.ClubHatchSession;
                if(!game||!game.ClubHatchReady)return;
                if(!began){
                    began=true;
                    Time.captureDeltaTime=.05f;
                    Application.logMessageReceived+=OnLog;
                    game.FleetBegin();
                }
                if(game.FleetDone)Finish(game.FleetPassed?0:2);
            }catch(Exception ex){Debug.LogException(ex);Finish(2);}
        }
        static void OnLog(string message,string trace,LogType type){
            if(type==LogType.Exception&&trace.Contains("FleetRuns")&&!trace.Contains("FleetCheck ("))
                EditorApplication.delayCall+=()=>Finish(2);
        }
        static void Finish(int code){
            Application.logMessageReceived-=OnLog;
            EditorApplication.update-=Tick;
            SessionState.EraseBool(Key);
            EditorApplication.Exit(code);
        }
    }
}
