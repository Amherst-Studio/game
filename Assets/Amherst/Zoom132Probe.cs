#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        bool zoom132Passed;
        IEnumerator Zoom132Probe(){
            float capture=Time.captureDeltaTime;
            int setting=gfx15.blur;
            double deadline=Time.realtimeSinceStartupAsDouble+210;
            bool ok=gfx15On&&active72&&!Valley.Headless;
            int frames=0,shots=0;
            float worst=0;
            try{
                page=0;
                testThrottle=false;
                Time.captureFramerate=60;
                gfx15.blur=2;
                yield return Measure("arrival",false,false);
                gfx15.blur=1;
                int id=Depart();
                yield return Measure("out",true,true);
                yield return Measure("in",true,false);
                while(Switch30Transition&&Time.realtimeSinceStartupAsDouble<deadline)yield return null;
                ok&=traveler==id&&!Switch30Transition;
                Street13Begin(1);
                while(!active72&&street13Outcome!=0&&Time.realtimeSinceStartupAsDouble<deadline)yield return null;
                yield return Measure("clinic",false,false);
                gfx15.blur=0;
                Depart();
                yield return Measure("off",true,true);
                yield return Measure("off-in",true,false);
                zoom132Passed=ok&&shots==20&&Time.realtimeSinceStartupAsDouble<deadline;
                Debug.Log($"PROBE zoom132 done pass={zoom132Passed} frames={frames} shots={shots} maxDelta60={worst:F6}");
            }finally{
                gfx15.blur=setting;
                Time.captureDeltaTime=capture;
            }

            int Depart(){
                int id=(traveler+1)%3;
                if((Switch30Home(id).map-player).sqrMagnitude<900)id=(traveler+2)%3;
                Switch30Lives[id]=Switch30Home(id);
                Switch30Start(id);
                return id;
            }

            IEnumerator Measure(string label,bool flight,bool up){
                int rests=0,peaks=0,count=0,images=0;
                float previous=0,peak=0,jump=0,previousPhase=-1;
                int previousLeg=-1;
                bool valid=flight?Switch30Flying&&!Switch30Near:active72;
                float rate=flight?(up?1:Switch30Up/Switch30DownTime):Switch30Up/duration72;
                float maximum=(gfx15.blur==1?.18f:gfx15.blur==2?.09f:0)*rate;
                // Independent clock boundaries catch a changed pause or a shifted shutter.
                float[] starts={0,.56f,1.09f},ends={.48f,1.01f,1.61f};
                bool reported=false;
                while((flight?Switch30Flying:active72)&&Time.realtimeSinceStartupAsDouble<deadline){
                    // Depart runs at the end of the landing frame. It still shows the first rest.
                    if(!up||count!=0)yield return Switch30Frame;
                    if(!flight&&active72&&(!passed72||black72>0)){
                        valid&=zoom132Strength==0&&zoom132Pass?.recorded!=Time.frameCount;
                        continue;
                    }
                    float t=flight?(up?Switch30Clock:(Switch30End-Switch30Clock)*Switch30Up/Switch30DownTime):
                        Switch30Up*(1-zoom72/duration72);
                    if(flight&&!up&&t>Switch30Up){
                        valid&=Switch30Flying&&zoom132Strength==0&&zoom132Pass?.recorded!=Time.frameCount&&!gfx15Blur.active;
                        continue;
                    }
                    float actual=zoom132Strength,expected=0;
                    int leg=0;
                    while(leg<3&&t>=ends[leg])leg++;
                    if(leg==3||t<=starts[leg]){
                        rests|=1<<leg;
                        valid&=actual==0;
                    }else{
                        float u=(t-starts[leg])/(ends[leg]-starts[leg]);
                        float speed=1-(2*u-1)*(2*u-1);
                        expected=maximum*speed*speed;
                        valid&=Mathf.Abs(zoom132Speed-speed)<.00001f;
                        // The unscaled flight clock can cross the peak during a capture.
                        float phase=up?u:1-u;
                        if(previousLeg==leg){
                            if(phase<=.5f)valid&=actual>=previous;
                            if(previousPhase>=.5f)valid&=actual<=previous;
                            if(previousPhase<=.5f&&phase>=.5f){
                                // Verify the unsampled apex too. A slow frame may miss the top one percent.
                                Zoom132Altitude((starts[leg]+ends[leg])*.5f,out float apex);
                                float gap=(phase-previousPhase)*(ends[leg]-starts[leg]);
                                if(Mathf.Abs(apex-1)<.00001f&&gap<=.066f)peaks|=1<<leg;
                            }
                        }
                        previousLeg=leg;previousPhase=phase;
                    }
                    bool drawn=zoom132Pass?.recorded==Time.frameCount;
                    valid&=Mathf.Abs(actual-expected)<.00001f&&drawn==(actual>0)&&!gfx15Blur.active;
                    if(drawn)valid&=zoom132Pass.material.shader.isSupported&&zoom132Pass.material.GetFloat(Zoom132Pass.strength)==actual;
                    jump=Mathf.Max(jump,Mathf.Abs(actual-previous));
                    peak=Mathf.Max(peak,actual);
                    previous=actual;
                    count++;
                    // Both rests are inside the flat sections, away from a frame boundary.
                    // The picture itself costs a long frame, so the middle one waits until the peak is measured.
                    float point=images==0?.52f:images==4?1.05f:images==2?.805f:.56f+.45f*images/4;
                    if(!up)point=1.57f-point;
                    if(maximum>0&&images<5&&(up?t>=point-rate/120:t<=point+rate/120)){
                        string file=$"zoom132-{label}-{images*25:D3}.png";
                        var image=CaptureView();
                        if(!image)valid=false;
                        else try{
                            // Reject blank or solid error frames even when a camera pass was recorded.
                            float lo=1,hi=0;
                            for(int y=image.height/5;y<image.height*4/5;y+=23)
                                for(int x=image.width/5;x<image.width*4/5;x+=23){
                                    float light=image.GetPixel(x,y).grayscale;
                                    lo=Mathf.Min(lo,light);hi=Mathf.Max(hi,light);
                                }
                            valid&=hi-lo>.01f;
                            File.WriteAllBytes(Path.Combine(TestFolder,file),image.EncodeToPNG());
                        }finally{Destroy(image);}
                        Debug.Log($"PROBE zoom132 {file} step={t:F5} strength={actual:F6}");
                        images++;
                    }
                    if(!valid&&!reported){
                        Debug.LogError($"PROBE FAIL zoom132 {label} step={t} expected={expected} actual={actual} pass={drawn}");
                        reported=true;
                    }
                    if(flight?(up?Switch30Clock>=Switch30Up:!Switch30Flying):!active72)break;
                }
                valid&=rests==15&&peaks==7&&jump<=.15f&&images==(maximum>0?5:0);
                ok&=valid;
                frames+=count;shots+=images;worst=Mathf.Max(worst,jump);
                Debug.Log($"PROBE {(valid?"PASS":"FAIL")} zoom132 {label} frames={count} stops={rests} peaks={peaks} peak={peak:F6} maxDelta60={jump:F6}");
            }
        }
    }
}
#endif
