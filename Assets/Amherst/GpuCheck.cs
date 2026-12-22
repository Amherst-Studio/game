using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Amherst {
    public sealed partial class Homecoming {
        // Test-only, fixed location, no input or saved state. Cost comparisons
        // run into an offscreen buffer so changes never flash in the game.
        IEnumerator MeasureScene(string label,int warmup,int count){
            yield return Settle(warmup);
            var gpu=new double[count];
            var wall=new double[count];
            int n=0;
            double start=Time.realtimeSinceStartupAsDouble;
            Debug.Log($"AMHERST sampling {label}");
            int frames=Time.renderedFrameCount;
            for(int i=0;i<count;i++){
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                if(FrameTimingManager.GetLatestTimings(1,timing)>0&&timing[0].gpuFrameTime>0)gpu[n++]=timing[0].gpuFrameTime;
                wall[i]=(updateStart-lastUpdate)*1000;
            }
            double seconds=Time.realtimeSinceStartupAsDouble-start;
            Array.Sort(wall);Array.Sort(gpu,0,n);
            Debug.Log(FormattableString.Invariant($"AMHERST gpu {label} rendered={Time.renderedFrameCount-frames} seconds={seconds:F3} fps={count/seconds:F1} gpu50={gpu[n/2]:F2} gpu95={gpu[95*n/100]:F2} samples={n} wall95={wall[95*count/100]:F2} sync={QualitySettings.vSyncCount}"));
        }
        IEnumerator GpuStudy(){
            mute=true;
            Require(testing,"QA only");
            yield return Settle(60);
            for(int i=0;i<12;i++){
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
            }
            Debug.Log($"AMHERST screen {Screen.width}x{Screen.height} Hz={Screen.currentResolution.refreshRateRatio.value:F2}");
            if(auditTarget==null){
                if(paceDisplay){
                    yield return MeasureScene("active",12,120);
                    yield return Shot("active");
                    yield return new WaitForSecondsRealtime(6.25f);
                    yield return MeasureScene("resting",12,108);
                    Require(lastSync==restSync,"resting pace");
                    yield return Shot("resting");
                    Jump(0);
                    yield return MeasureScene("resumed",18,135);
                    Require(lastSync==driveSync,"resumed pace");
                    yield break;
                }
                // Metal may present differently on different refresh panels.
                // Measure native frames without modifying the scene.
                foreach(int sync in new[]{1,2,3,4,1}){
                    QualitySettings.vSyncCount=sync;
                    yield return MeasureScene("sync"+sync,30,180);
                }
                yield break;
            }
            Require(lens.pixelWidth==1920&&lens.pixelHeight==1080,"1080p camera");
            yield return MeasureScene("intact",30,105);
            var mode=sun.shadows;
            sun.shadows=LightShadows.None;
            yield return MeasureScene("without-sun-shadows",24,105);
            sun.shadows=mode;
            town.testHideTrees=true;
            yield return MeasureScene("without-trees",24,105);
            town.testHideTrees=false;
            town.testHideDistance=true;
            yield return MeasureScene("without-distance",24,105);
            town.testHideDistance=false;
            var ao=GetComponent<UnityEngine.Rendering.Volume>().profile;
            if(ao.TryGet<ScreenSpaceAmbientOcclusion>(out var occlusion)){
                occlusion.active=false;
                yield return MeasureScene("without-ao",24,105);
                occlusion.active=true;
            }
            yield return MeasureScene("restored",30,105);
        }
    }
}
