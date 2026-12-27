using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Amherst.Net16;

namespace Amherst
{
#if AMHERST_TESTS
    public sealed partial class Shops15Host
    {
        internal static Shops15Host Show15Live=>shops15Live;
        internal void Show15Open(int index)=>Shops15Open(index);
    }
#endif

    public sealed partial class Homecoming
    {
        RenderTexture auditTarget;
        // What a test draws into instead of the window. URP takes the MSAA from the texture, not from the pipeline asset, so it gets the player's.
        static RenderTexture TestPicture(int width,int height)=>new RenderTexture(width,height,24,RenderTextureFormat.ARGB32){
            antiAliasing=((UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline).msaaSampleCount};
        // Opt-in local acceptance run. Never change the player's save or photo library.
        string TestFolder=>Environment.GetEnvironmentVariable("AMHERST_OUTPUT")??Path.Combine(Application.temporaryCachePath,"AmherstPlayCheck");

        readonly HashSet<Key> castTaps = new HashSet<Key>();
        readonly HashSet<Key> castHeld = new HashSet<Key>();

        // Where the game calls a test. Without AMHERST_TESTS nobody answers and the compiler leaves the call out.
        partial void StartTests();
        partial void PlayTests(bool lightCheck);
        partial void EndTests();
        partial void FollowTestLine(ref float gas,ref float turn);
        partial void P1ProbeDriving();
        partial void Coop16ProbeName(string[] args);
        partial void Coop16ProbeStart();
        partial void Coop16ProbeFrame();
        partial void Coop16HearProbe(int from,Net16Reader r);
        partial void Missions13ProbeStart();
        partial void Street13ProbeBegin();
        partial void Rag10Measure();
        partial void Mark(int part);
        partial void TrafficTimed();
        partial void TrafficTimedEnd();

#if AMHERST_TESTS
        // What the game asks the tests.
        bool testing,testThrottle,rag10Probing,probeWalks;
        Valley.Walker probeWalker;

        IEnumerator CastKey(Key key){
            Require(testing&&page==0&&!cleanFrame,"cast controls in gameplay");
            castTaps.Add(key);
            yield return null;
            castTaps.Remove(key);
        }
#else
        // No tests in this build: the answers are fixed.
        static bool testing=>false;
        static bool testThrottle=>false;
        static bool crash8Scripted=>false;
        static bool rag10Probing=>false;
        static bool probeWalks=>false;
        static Valley.Walker probeWalker=>default;
        static string Near14(Neighbor car)=>"";
#endif
    }
}
