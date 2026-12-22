using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;

namespace Amherst {
    // Created only by the opted-in offscreen Eastbank QA coroutine. No scene
    // attachment, player-loop replacements, or callbacks in ordinary play.
    [DefaultExecutionOrder(-24000)]
    public sealed class DriveClock : MonoBehaviour {
        struct Row {
            public int frame,step,gc,png;
            public double input,early,game,resume,late,begin,end,finish,thread;
        }
        readonly Row[] rows=new Row[12288];
        Camera lens;
        int count;
        double input;
        bool active,hasCpu;
        internal bool clean,warm;
        static double Now=>Time.realtimeSinceStartupAsDouble;
#if UNITY_STANDALONE_OSX
        // Darwin SDK _time.h: CLOCK_THREAD_CPUTIME_ID = 16. Optional
        // main-thread CPU counter (not elapsed time), no additional library.
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern ulong clock_gettime_nsec_np(int clock);
        static double Cpu()=>clock_gettime_nsec_np(16)*1e-9;
#else
        static double Cpu()=>0;
#endif
        internal void Begin(Camera view,string[] args){
            lens=view;
            clean=Array.IndexOf(args,"-clockClean")>=0;
            warm=Array.IndexOf(args,"-clockWarm")>=0;
            try {hasCpu=Cpu()>0;} catch(Exception){hasCpu=false;}
            active=true;
            InputSystem.onBeforeUpdate+=BeforeInput;
            RenderPipelineManager.beginCameraRendering+=BeginCamera;
            RenderPipelineManager.endCameraRendering+=EndCamera;
            StartCoroutine(Ends());
            Debug.Log($"AMHERST drive clock clean={clean} warm={warm} cpu={hasCpu}");
        }
        void BeforeInput(){input=Now;}
        void Update(){
            if(!active||count>=rows.Length)return;
            ref var r=ref rows[count++];
            r.early=Now;r.input=input;input=0;
            r.thread=hasCpu?Cpu():0;
            r.frame=Time.frameCount;r.gc=GC.CollectionCount(0);
        }
        internal void Resume(int step,double started,bool png){
            ref var r=ref rows[count-1];
            r.resume=Now;r.step=step;r.game=started;r.png=png?1:0;
        }
        void LateUpdate(){if(active&&count>0)rows[count-1].late=Now;}
        void BeginCamera(ScriptableRenderContext _,Camera c){
            if(active&&count>0&&c==lens)rows[count-1].begin=Now;
        }
        void EndCamera(ScriptableRenderContext _,Camera c){
            if(active&&count>0&&c==lens)rows[count-1].end=Now;
        }
        IEnumerator Ends(){
            var end=new WaitForEndOfFrame();
            while(active){
                yield return end;
                if(active&&count>0)rows[count-1].finish=Now;
            }
        }
        void OnDisable(){
            if(!active)return;
            active=false;
            InputSystem.onBeforeUpdate-=BeforeInput;
            RenderPipelineManager.beginCameraRendering-=BeginCamera;
            RenderPipelineManager.endCameraRendering-=EndCamera;
        }
        internal void SaveTrace(string folder){
            enabled=false;
            if(count>=rows.Length)throw new InvalidOperationException("QA clock capacity");
            using var writer=new StreamWriter(Path.Combine(folder,"clock.csv"));
            writer.WriteLine("frame,step,gc,png,input,early,game,resume,late,begin,end,finish,thread");
            for(int i=0;i<count;i++){
                var r=rows[i];
                writer.WriteLine(FormattableString.Invariant($"{r.frame},{r.step},{r.gc},{r.png},{r.input:F7},{r.early:F7},{r.game:F7},{r.resume:F7},{r.late:F7},{r.begin:F7},{r.end:F7},{r.finish:F7},{r.thread:F7}"));
            }
        }
    }
}
