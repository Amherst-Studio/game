#if AMHERST_TESTS
using System;
using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // Factions28Probe runs on Homecoming. Keep the real grass predicate and block private.
        internal bool Arms29GrassClear(Vector2Int cell,Vector2 p)=>Grass9Clear(active[cell],cell,p,false,.08f);
    }

    public sealed partial class Homecoming
    {
        bool arms29ProbeChecked;
        // Each implemented part sets done=true and may supply a coroutine for the runner to await.
        IEnumerator arms29ProbeSteps;
        int arms29ProbeFailures;

        partial void Arms29ProbeTick(){
            if(arms29ProbeChecked||!ready)return;
            arms29ProbeChecked=true;
            if(Valley.Testing&&Valley.Has("-arms29Probe"))StartCoroutine(Arms29ProbeRun());
        }

        static string Arms29ProbePart(string[] args){
            for(int i=0;i+1<args.Length;i++)
                if(string.Equals(args[i],"-arms29Probe",StringComparison.OrdinalIgnoreCase)&&!args[i+1].StartsWith("-"))
                    return args[i+1].ToLowerInvariant();
            return "";
        }

        IEnumerator Arms29ProbeRun(){
            string part=Arms29ProbePart(Environment.GetCommandLineArgs());
            int ran=0,missing=0;
            foreach(string name in new[]{"art","places","use","choose"}){
                if(part!=""&&part!=name)continue;
                bool done=false;
                arms29ProbeSteps=null;
                switch(name){
                    case "art": Arms29TestArt(ref done);break;
                    case "places": Arms29TestPlaces(ref done);break;
                    case "use": Arms29TestUse(ref done);break;
                    case "choose": Arms29TestChoose(ref done);break;
                }
                if(!done){Debug.Log($"PROBE arms29 {name} not there");missing++;continue;}
                if(arms29ProbeSteps!=null)yield return arms29ProbeSteps;
                ran++;
            }
            if(ran+missing==0){Debug.Log($"PROBE FAIL arms29 unknown part {part}");arms29ProbeFailures++;}
            Debug.Log($"AMHERST arms29 probe finished, {ran} ran, {missing} not there, {arms29ProbeFailures} failed");
            Application.Quit(arms29ProbeFailures==0?0:3);
        }
    }
}
#endif
