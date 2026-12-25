using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst
{
    // -amherstTest -detail -nightProbe: steps the clock from dusk to morning downtown and on a house street,
    // drives a camera 200 m along North Pleasant Street, and times the frame with the system on and muted.
    public sealed partial class Neighborhood
    {
        // The shader's rule, repeated on the CPU: how many house windows are lit near the camera. An estimate:
        // the last bits of the GPU's hash may differ from these.
        internal int NightCountLit(Vector3 eye,float hour,out int panes){
            var share=NightShares(hour);
            int lit=0;panes=0;
            var centre=WorldData.Cell(new Vector2(eye.x,-eye.z));
            int reach=Valley.Quality>.7f?3:2;
            for(int j=-reach;j<=reach;j++)for(int i=-reach;i<=reach;i++){
                var key=centre+new Vector2Int(i,j);
                if(!streetHomes.TryGetValue(key,out var group)||!GeometryUtility.TestPlanesAABB(planes,group.bounds))continue;
                foreach(var site in group.sites){
                    if(site.custom&&cherry.activeSelf||!Valley.Visible(site.center,site.reach))continue;
                    var kit=nightKits[HomeModel(site.slot)];
                    if(kit==null)continue;
                    var m=site.matrix;
                    float house=NightShaderHash(m.m00*613.7f+m.m11*71.3f,m.m20*419.9f);
                    bool someone=Mathf.Repeat(house*13.7f,1)>=.11f;
                    for(int w=0;w<kit.pick.Length;w++){
                        panes++;
                        if(someone&&Mathf.Repeat(kit.pick[w]+house,1)<=(kit.kind[w]==0?share.x:share.y))lit++;
                    }
                }
            }
            return lit;
        }
        static float NightShaderHash(float x,float y){
            float a=Mathf.Repeat(x*.1031f,1),b=Mathf.Repeat(y*.1031f,1),c=a;
            float d=a*(b+33.33f)+b*(c+33.33f)+c*(a+33.33f);
            a+=d;b+=d;c+=d;
            return Mathf.Repeat((a+b)*c,1);
        }
    }

    public sealed partial class Homecoming
    {
        readonly FrameTiming[] nightTiming=new FrameTiming[1];

        IEnumerator NightProbe(){
            Directory.CreateDirectory(TestFolder);
            if(auditTarget==null){auditTarget=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);lens.targetTexture=auditTarget;}
            mute=true;
            yield return Settle(30);
            if(nightRig==null){Debug.LogError("AMHERST failed night probe: system not running");Application.Quit(3);yield break;}
            yield return NightClock("downtown",new Vector2(-395.5f,1530),new Vector2(-398,1500));
            yield return NightClock("residential",new Vector2(-619.5f,1095),new Vector2(-628.5f,1056));
            yield return NightDriveCamera();
            yield return NightCost("downtown",new Vector2(-395.5f,1530),new Vector2(-398,1500));
            yield return NightCost("residential",new Vector2(-619.5f,1095),new Vector2(-628.5f,1056));
            ReleaseCamera();
            Debug.Log("AMHERST night probe passed");
        }
        IEnumerator NightAim(Vector2 eye,Vector2 aim,float hour){
            Valley.RequestHour(hour,true);Valley.RequestWeather(0,true);
            var look=(aim-eye).normalized;
            Place(eye-look*14,WorldData.Heading(look));
            HoldCamera(data.World(eye,1.7f),data.World(aim,.6f),60);
            yield return Settle(30);
        }
        IEnumerator NightClock(string name,Vector2 eye,Vector2 aim){
            yield return NightAim(eye,aim,16);
            for(int step=0;step<=32;step++){
                float hour=Mathf.Repeat(16+step*.5f,24);
                Valley.RequestHour(hour,true);
                yield return Settle(4);
                double cpu=0;
                for(int f=0;f<10;f++){yield return null;cpu+=nightRig.stepMs+nightRig.drawMs;}
                if(Valley.Night<=0)cpu=0;
                int panes=0,lit=0;
                if(Valley.Night>0)lit=town.NightCountLit(lens.transform.position,hour,out panes);
                Debug.Log(FormattableString.Invariant($"AMHERST night probe {name} hour {hour:F1} night {Valley.Night:F2} lights {nightRig.activeLights} glows {nightRig.drawnGlows} pools {nightRig.drawnPools} porches {nightRig.drawnPorches} houses {nightRig.drawnWindows} litWindows {lit}/{panes} cpu {cpu/10:F3} ms"));
            }
        }
        IEnumerator NightDriveCamera(){
            Vector2 from=new Vector2(-397,1600),to=new Vector2(-397,1400);
            yield return NightAim(from,to,21);
            int before=nightRig.reassigned;
            float start=Valley.Time,t=0,worst=0,sum=0;int frames=0,slow=0;
            while((t=(Valley.Time-start)/20f)<1){
                var p=Vector2.Lerp(from,to,t);
                HoldCamera(data.World(p,1.7f),data.World(p+(to-from).normalized*30,1),60);
                yield return null;
                frames++;
                float cpu=(float)(nightRig.stepMs+nightRig.drawMs);
                sum+=cpu;worst=Mathf.Max(worst,cpu);if(cpu>1)slow++;
            }
            Debug.Log(FormattableString.Invariant($"AMHERST night probe move 200 m in 20 s: reassigned {nightRig.reassigned-before} ({(nightRig.reassigned-before)/20f:F2} per s) frames {frames} cpu mean {sum/Mathf.Max(1,frames):F3} worst {worst:F3} ms, frames over 1 ms {slow}"));
        }
        IEnumerator NightCost(string name,Vector2 eye,Vector2 aim){
            yield return NightAim(eye,aim,21);
            for(int round=0;round<4;round++){
                nightRig.muted=(round&1)==1;
                yield return Settle(20);
                double gpu=0,main=0,own=0;int n=0;
                for(int f=0;f<240;f++){
                    yield return null;
                    own+=nightRig.muted?0:nightRig.stepMs+nightRig.drawMs;
                    FrameTimingManager.CaptureFrameTimings();
                    if(FrameTimingManager.GetLatestTimings(1,nightTiming)>0){gpu+=nightTiming[0].gpuFrameTime;main+=nightTiming[0].cpuMainThreadFrameTime;n++;}
                }
                Debug.Log(FormattableString.Invariant($"AMHERST night probe cost {name} {(nightRig.muted?"off":"on ")} gpu {gpu/Math.Max(1,n):F2} ms main {main/Math.Max(1,n):F2} ms own cpu {own/240:F3} ms samples {n} lights {nightRig.activeLights}"));
            }
            nightRig.muted=false;
        }
    }
}
