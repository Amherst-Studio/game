using System;
using UnityEngine;
using UnityEngine.UIElements;
using UiButton=UnityEngine.UIElements.Button;

// The Graphics page of the pause menu.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        readonly FrameTiming[] gfx15Timing=new FrameTiming[1];

        const int Gfx15Page=Valley.PagePlay;
        static readonly int[] Gfx15Limits={0,30,60,75,90,100,120,144,165,240};
        float gfx15Fps,gfx15Ms,gfx15Clock;int gfx15Count;string gfx15Live="";

        bool I2GraphicsAvailable=>valleyOn&&On(Valley.Sys.Play)&&gfx15On;

        partial void PlayPause(Rect panel){
            I2Bind("graphics-link",()=>page=Gfx15Page,I2GraphicsAvailable);
        }
        void Gfx15Measured(){
            FrameTimingManager.CaptureFrameTimings();
            if(FrameTimingManager.GetLatestTimings(1,gfx15Timing)>0&&gfx15Timing[0].gpuFrameTime>0)gfx15Ms=Mathf.Lerp(gfx15Ms,(float)gfx15Timing[0].gpuFrameTime,gfx15Ms>0?.1f:1);
            gfx15Clock+=Time.unscaledDeltaTime;gfx15Count++;
            if(gfx15Clock<.5f)return;
            gfx15Fps=gfx15Count/gfx15Clock;gfx15Clock=0;gfx15Count=0;
            gfx15Live=FormattableString.Invariant($"{gfx15Fps:F0} real frames per second    /    GPU {(gfx15Ms>0?gfx15Ms.ToString("F1")+" ms":"not reported")}    /    {Gfx15Running()}");
        }

        partial void PlayPage(int which){
            if(which!=Gfx15Page||!I2GraphicsAvailable){page=0;return;}
            i2Timings=i2Root.Q<Label>("timings");
            I2Bind("back",I4Back);
            I2Bind("best",()=>{
                Gfx15Preset(gfx15,Gfx15Guess());
                gfx15.upscaler="";
                Gfx15Apply();Gfx15Store();
                I2Options();
            });
            I2Options();
            i2Root.Q<UiButton>("options-first").Focus();
        }

        // Keep the same arrow elements focused while dependent values change.
        VisualElement Gfx15Row(string title,int index){
            var row=new VisualElement();
            row.AddToClassList("option");
            row.Add(new Label(title));
            var value=new Label();
            value.AddToClassList("value");
            row.Add(value);
            var previous=new UiButton(()=>I2Options(index,-1)){text="‹"};
            var next=new UiButton(()=>I2Options(index,1)){text="›"};
            if(index==0)previous.name="options-first";
            next.AddToClassList("next");
            row.Add(previous);
            row.Add(next);
            return row;
        }

        void I2Options(int selected=-1,int delta=0){
            if(page!=Gfx15Page||i2Page!=page)return;
            var rows=i2Root.Q("options");
            int index=0;
            int Row(string name,string value,bool fixedValue=false){
                int current=index++;
                if(current==rows.childCount)rows.Add(Gfx15Row(name,current));
                var row=rows[current];
                ((Label)row[1]).text=value;
                row.EnableInClassList("fixed",fixedValue);
                row[2].style.display=row[3].style.display=fixedValue?DisplayStyle.None:DisplayStyle.Flex;
                return !fixedValue&&current==selected?delta:0;
            }
            var o=gfx15;bool own=false,changed=false;
            int Turn(int value,int step,int count)=>(value+step+count)%count;
            void Own(ref int value,int step,int count){if(step==0)return;value=Mathf.Clamp(value+step,0,count-1);own=changed=true;}

            int s=Row("Preset",Gfx15Presets[o.preset]);
            if(s!=0){Gfx15Preset(o,o.preset>3?(s>0?0:3):Turn(o.preset,s,4));changed=true;}
            s=Row("Display mode",o.window==1?"Windowed":"Full screen");
            if(s!=0){o.window=o.window==1?0:1;changed=true;}
            s=Row("Resolution",o.window==1?"Resize window":Gfx15SizeNames[Gfx15SizeIndex()],o.window==1);
            if(s!=0){o.size=Turn(Gfx15SizeIndex(),s,4);changed=true;}
            int at=Gfx15Index();
            string active=Gfx15Active();
            s=Row("Upscaler",active==Gfx15UpscalerId()?Gfx15UpscalerName():"Auto, "+gfx15Upscalers.Find(u=>u.id==active).name);
            if(s!=0){
                o.upscaler=gfx15Upscalers[Turn(at,s,gfx15Upscalers.Count)].id;changed=true;
                if((o.upscaler==Dlss||o.upscaler==MetalTemporal||o.upscaler==MetalSpatial)&&o.mode==0){o.mode=2;own=true;} // choosing it means wanting it
                active=Gfx15Active();
            }
            Own(ref o.mode,Row("Upscaler mode",Gfx15Modes[o.mode]),6);
            if(o.mode>0&&Gfx15Temporal(active))Row("Anti-aliasing",active==Dlss?"Set by DLSS":active==MetalTemporal?"Set by MetalFX":"Set by STP",true);
            else Own(ref o.aa,Row("Anti-aliasing",Gfx15AA[o.aa]),Gfx15AA.Length);
            Own(ref o.gi,Row("Global illumination",new[]{"Off","On","High"}[o.gi]),3);
            Own(ref o.ao,Row("Ambient occlusion",new[]{"Off","Standard","GTAO"}[o.ao]),3);
            Own(ref o.reflect,Row("Reflections",new[]{"Off","On","High"}[o.reflect]),3);
            Own(ref o.shadow,Row("Shadows",new[]{"Low","Medium","High","Ultra"}[o.shadow]),4);
            Own(ref o.plants,Row("Vegetation density",new[]{"Low","Medium","High"}[o.plants]),3);
            if(o.mode==0||Gfx15UpscalerId()!="amd.fsr1")Row("Sharpness","FSR 1 only",true);
            else if((s=Row("Sharpness",Mathf.RoundToInt(o.sharp*100)+" %"))!=0){o.sharp=Mathf.Clamp01(Mathf.Round(o.sharp*20+s)/20);changed=true;}
            s=Row("V-Sync",new[]{"Off","On, even pace","Full refresh"}[o.sync]);
            if(s!=0){o.sync=Turn(o.sync,s,3);changed=true;}
            if(o.sync!=0)Row("Frame limit","Set by V-Sync",true);
            else if((s=Row("Frame limit",o.limit==0?"None":o.limit+" per second"))!=0){
                o.limit=Gfx15Limits[Turn(Mathf.Max(0,Array.IndexOf(Gfx15Limits,o.limit)),s,Gfx15Limits.Length)];changed=true;}
            s=Row("Field of view",o.fov==0?"Standard":(o.fov>0?"+":"−")+Mathf.Abs(o.fov)+"°");
            if(s!=0){o.fov=Mathf.Clamp(o.fov+s*2,-10,20);changed=true;}
            s=Row("Motion blur",o.blur==0?"Off":"At speed");
            if(s!=0){o.blur=1-o.blur;changed=true;}
            if(Row("Intro movie",o.intro30Off?"Off":"On")!=0){
                o.intro30Off=!o.intro30Off;Gfx15Store();I2Options();
            }
            if(own)o.preset=4;
            if(changed){
                Gfx15Apply();Gfx15Store();
                // A preset or mode change can affect rows already visited.
                I2Options();
            }
        }
    }
}
