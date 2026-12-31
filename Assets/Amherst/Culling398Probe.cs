#if AMHERST_TESTS
using System;
using System.Collections;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool culling398Passed;

        // Every view tests every live renderer, so list what they are.
        void Culling398Count(string label){
            var kinds=new System.Collections.Generic.Dictionary<string,int[]>();
            int all=0,cast=0,near=0;
            float reach=UniversalRenderPipeline.asset.shadowDistance;
            foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None)){
                if(!r.enabled||r.forceRenderingOff)continue;
                bool casts=r.shadowCastingMode!=ShadowCastingMode.Off;
                bool close=(r.bounds.center-lens.transform.position).sqrMagnitude<reach*reach;
                var parent=r.transform.parent;
                string kind=(parent?parent.name.TrimEnd(' ','(',')',',','-','0','1','2','3','4','5','6','7','8','9')+"/":"")+
                    r.name.TrimEnd(' ','(',')',',','-','0','1','2','3','4','5','6','7','8','9');
                if(!kinds.TryGetValue(kind,out var n))kinds[kind]=n=new int[4];
                n[0]++;all++;
                if(casts){n[1]++;cast++;}
                if(close){n[2]++;near++;if(casts)n[3]++;}
            }
            Debug.Log($"CULLING398 {label} renderers={all} casting={cast} within {reach:F0} m={near}");
            var order=new System.Collections.Generic.List<string>(kinds.Keys);
            order.Sort((x,y)=>kinds[y][0].CompareTo(kinds[x][0]));
            for(int i=0;i<order.Count&&i<30;i++){
                var n=kinds[order[i]];
                Debug.Log($"CULLING398 {label} kind {order[i]} count={n[0]} casting={n[1]} near={n[2]} nearCasting={n[3]}");
            }
        }

        // The whole program's processor time with fewer worker threads, with and without a 60 frame limit.
        // Far objects past their own reach were tried here too: 5,491 fewer of them saved .14 ms.
        IEnumerator Culling398Workers(){
            int most=Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerMaximumCount,usual=Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerCount;
            Debug.Log($"CULLING398 workers usual={usual} most={most} processor threads={SystemInfo.processorCount}");
            var process=System.Diagnostics.Process.GetCurrentProcess();
            int[] counts={usual,16,12,8,6,4,usual};
            try{
                for(int limit=0;limit<2;limit++)
                foreach(int count in counts){
                    if(count>most)continue;
                    Application.targetFrameRate=limit==0?-1:60;
                    Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerCount=count;
                    for(int i=0;i<40;i++){yield return null;if(page!=0)page=0;}
                    process.Refresh();
                    var before=process.TotalProcessorTime;
                    double start=Time.realtimeSinceStartupAsDouble,worst=0;int frames=0;
                    while(Time.realtimeSinceStartupAsDouble-start<3){
                        yield return null;frames++;
                        worst=Math.Max(worst,Time.unscaledDeltaTime*1000);
                    }
                    process.Refresh();
                    double wall=Time.realtimeSinceStartupAsDouble-start,used=(process.TotalProcessorTime-before).TotalSeconds;
                    Debug.Log(FormattableString.Invariant($"CULLING398 workers={count} limit={(limit==0?"none":"60")} threadsBusy={used/wall:F2} programMs={used*1000/frames:F1} frameMs={wall*1000/frames:F2} worst={worst:F1}"));
                }
            }finally{
                Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerCount=usual;Gfx15Uncap();
            }
        }

        // -amherstTest -detail -gfx High -culling398Probe: counts cameras, shadow lights, and render counters at 12:00 and 22:00.
        IEnumerator Culling398Probe(){
            Require(!Valley.Headless,"culling398 needs graphics");
            const int Frames=120,MaxCameras=32;
            bool oldMute=mute;
            var camRefs=new Camera[MaxCameras];
            var camNames=new string[MaxCameras];
            var camTypes=new CameraType[MaxCameras];
            var camRenders=new int[MaxCameras];
            var camThisFrame=new int[MaxCameras];
            var camMaxPerFrame=new int[MaxCameras];
            int camCount=0;
            bool sampling=false;

            // Cached delegate avoids per-frame allocations while counting every rendered camera.
            void OnCamera(ScriptableRenderContext context,Camera cam){
                if(!cam)return;
                for(int i=0;i<camCount;i++){
                    if(!ReferenceEquals(camRefs[i],cam))continue;
                    if(sampling){camRenders[i]++;camThisFrame[i]++;}
                    return;
                }
                if(camCount>=MaxCameras)return;
                int slot=camCount++;
                camRefs[slot]=cam;
                camTypes[slot]=cam.cameraType;
                // Reading Camera.name allocates a managed string; defer it until after the timed loop.
                camNames[slot]=sampling?null:cam.name;
                if(sampling){camRenders[slot]=1;camThisFrame[slot]=1;}
            }

            static double Avg(long sum,int count)=>count>0?(double)sum/count:0;
            static double AvgDouble(double sum,int count)=>count>0?sum/count:0;

            var timing=new FrameTiming[1];
            var recShadowCasters=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Shadow Casters Count");
            var recSetPass=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls Count");
            var recDrawCalls=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            var recBatches=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Batches Count");
            var recTriangles=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
            Action<ScriptableRenderContext,Camera> onCamera=OnCamera;
            RenderPipelineManager.beginCameraRendering+=onCamera;

            try{
                mute=true;
                Gfx15Uncap();
                Gfx15Target();
                Valley.RequestWeather(0,true);

                // Park downtown near the Pleasant/Main crossing where lamps, porches, and street probes overlap.
                var spot=data.Snap(new Vector2(-398f,1590f));
                var road=town.Street(spot);
                Place(road.point,road.heading);
                ParkPhysics();
                speed=0;page=0;

                float[] hours={12f,22f};
                string[] labels={"12:00","22:00"};

                for(int h=0;h<hours.Length;h++){
                    Valley.RequestHour(hours[h],true);
                    int quiet=0;
                    double limit=Time.realtimeSinceStartupAsDouble+45;
                    while(quiet<30&&Time.realtimeSinceStartupAsDouble<limit){
                        yield return null;
                        if(page!=0)page=0;
                        quiet=town.Queued==0?quiet+1:0;
                    }
                    Require(quiet==30,"culling398 stream timeout "+labels[h]);
                    for(int i=0;i<15;i++){yield return null;if(page!=0)page=0;}

                    Culling398Count(labels[h]);

                    // Collect scene lights and cache their names outside the loop so sampling allocates nothing.
                    var lights=FindObjectsByType<Light>(FindObjectsInactive.Include,FindObjectsSortMode.None);
                    var lightNames=new string[lights.Length];
                    var lightTypes=new LightType[lights.Length];
                    var lightRes=new int[lights.Length];
                    var lightFrames=new int[lights.Length];
                    for(int i=0;i<lights.Length;i++)lightNames[i]=lights[i].name;

                    var urp=UniversalRenderPipeline.asset;
                    float shadowDist=urp!=null?urp.shadowDistance:QualitySettings.shadowDistance;
                    int mainRes=urp!=null?urp.mainLightShadowmapResolution:0;
                    int mainCascades=urp!=null?urp.shadowCascadeCount:1;
                    int addRes=urp!=null?urp.additionalLightsShadowmapResolution:0;

                    for(int i=0;i<camCount;i++){camRenders[i]=0;camThisFrame[i]=0;camMaxPerFrame[i]=0;}
                    long scSum=0,spSum=0,dcSum=0,baSum=0,trSum=0;
                    int scN=0,spN=0,dcN=0,baN=0,trN=0;
                    double mainSum=0,renderSum=0,wallSum=0;
                    int mainN=0,renderN=0,lightReachSum=0;

                    sampling=true;
                    for(int frame=0;frame<Frames;frame++){
                        yield return null;

                        for(int c=0;c<camCount;c++){
                            if(camThisFrame[c]>camMaxPerFrame[c])camMaxPerFrame[c]=camThisFrame[c];
                            camThisFrame[c]=0;
                        }

                        var camPos=lens.transform.position;
                        float camFar=lens.farClipPlane;
                        float reach=shadowDist>0?Mathf.Min(camFar,shadowDist):camFar;
                        for(int i=0;i<lights.Length;i++){
                            var l=lights[i];
                            if(!l||!l.enabled||!l.gameObject.activeInHierarchy||l.shadows==LightShadows.None)continue;
                            bool inReach=l.type==LightType.Directional;
                            if(!inReach){
                                float maxRange=reach+l.range;
                                inReach=(l.transform.position-camPos).sqrMagnitude<=maxRange*maxRange;
                            }
                            if(!inReach)continue;
                            lightFrames[i]++;
                            lightTypes[i]=l.type;
                            lightRes[i]=l.type==LightType.Directional?mainRes:(l.shadowCustomResolution>0?l.shadowCustomResolution:addRes);
                            lightReachSum++;
                        }

                        if(recShadowCasters.Valid&&recShadowCasters.Count>0){scSum+=recShadowCasters.LastValue;scN++;}
                        if(recSetPass.Valid&&recSetPass.Count>0){spSum+=recSetPass.LastValue;spN++;}
                        if(recDrawCalls.Valid&&recDrawCalls.Count>0){dcSum+=recDrawCalls.LastValue;dcN++;}
                        if(recBatches.Valid&&recBatches.Count>0){baSum+=recBatches.LastValue;baN++;}
                        if(recTriangles.Valid&&recTriangles.Count>0){trSum+=recTriangles.LastValue;trN++;}

                        wallSum+=Time.unscaledDeltaTime*1000.0;
                        FrameTimingManager.CaptureFrameTimings();
                        if(FrameTimingManager.GetLatestTimings(1,timing)>0){
                            double mainMs=timing[0].cpuMainThreadFrameTime-timing[0].cpuMainThreadPresentWaitTime;
                            if(timing[0].cpuMainThreadFrameTime>0&&mainMs>=0){mainSum+=mainMs;mainN++;}
                            double renderMs=timing[0].cpuRenderThreadFrameTime;
                            if(renderMs>0){renderSum+=renderMs;renderN++;}
                        }
                    }
                    sampling=false;

                    int activeCams=0,totalCamRenders=0;
                    for(int i=0;i<camCount;i++){
                        if(camRenders[i]==0)continue;
                        activeCams++;
                        totalCamRenders+=camRenders[i];
                        if(camNames[i]==null)camNames[i]=camRefs[i]?camRefs[i].name:camTypes[i].ToString();
                        Debug.Log(FormattableString.Invariant(
                            $"CULLING398 {labels[h]} camera name={camNames[i]} type={camTypes[i]} renders={camRenders[i]} perFrame={(double)camRenders[i]/Frames:F3} maxPerFrame={camMaxPerFrame[i]}"));
                    }

                    int activeShadowLights=0;
                    for(int i=0;i<lights.Length;i++){
                        if(lightFrames[i]==0)continue;
                        activeShadowLights++;
                        int cascades=lightTypes[i]==LightType.Directional?mainCascades:1;
                        Debug.Log(FormattableString.Invariant(
                            $"CULLING398 {labels[h]} light name={lightNames[i]} type={lightTypes[i]} res={lightRes[i]} cascades={cascades} frames={lightFrames[i]}/{Frames}"));
                    }
                    if(activeShadowLights==0)Debug.Log($"CULLING398 {labels[h]} light none");

                    Debug.Log(FormattableString.Invariant(
                        $"CULLING398 {labels[h]} summary frames={Frames} cameras={activeCams} camRendersPerFrame={(double)totalCamRenders/Frames:F3} shadowLightsPerFrame={(double)lightReachSum/Frames:F3} shadowCasters={Avg(scSum,scN):F1} setPass={Avg(spSum,spN):F1} drawCalls={Avg(dcSum,dcN):F1} batches={Avg(baSum,baN):F1} triangles={Avg(trSum,trN):F0} mainMs={AvgDouble(mainSum,mainN):F2} renderMs={AvgDouble(renderSum,renderN):F2} frameMs={wallSum/Frames:F2}"));
                    if(h==0)yield return Culling398Workers();
                }

                culling398Passed=true;
                Debug.Log("PROBE PASS culling398");
            }finally{
                sampling=false;
                RenderPipelineManager.beginCameraRendering-=onCamera;
                recShadowCasters.Dispose();
                recSetPass.Dispose();
                recDrawCalls.Dispose();
                recBatches.Dispose();
                recTriangles.Dispose();
                mute=oldMute;
            }
        }
    }
}
#endif
