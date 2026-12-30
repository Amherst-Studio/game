using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Amherst {
    public sealed partial class Homecoming {
        int zoom132Frame=-1;
        float zoom132Speed,zoom132Strength;
        Zoom132Pass zoom132Pass;

        void Zoom132Land(){
            // Keep the walking shutter closed through the handoff frame.
            zoom132Frame=Time.frameCount;
            zoom132Speed=0;
        }

        bool Zoom132Frame(){
            zoom132Strength=0;
            if(zoom132Frame!=Time.frameCount)return false;
            if(zoom132Speed<=0||gfx15.blur==0||page!=0||typing||window16||Pad16.OverMenu||
                Life21Dedicated||Valley.Headless||(!testing&&!Application.isFocused))return true;

            // Square the normalized speed for zero slope at the stops. Fast skips keep the same peak.
            float rate=active72?Switch30Up/duration72:Switch30Clock>Switch30Up?Switch30Up/Switch30DownTime:1;
            zoom132Strength=(gfx15.blur==2?.09f:.18f)*rate*zoom132Speed*zoom132Speed;
            if(zoom132Pass==null){
                zoom132Pass=new Zoom132Pass();
                RenderPipelineManager.beginCameraRendering+=Zoom132Render;
            }
            return true;
        }

        void Zoom132Render(ScriptableRenderContext context,Camera camera){
            if(camera!=lens||zoom132Frame!=Time.frameCount||zoom132Strength<=0||!isActiveAndEnabled)return;
            zoom132Pass.material.SetFloat(Zoom132Pass.strength,zoom132Strength);
            lensData.scriptableRenderer.EnqueuePass(zoom132Pass);
        }

        void Zoom132Dispose(){
            if(zoom132Pass==null)return;
            RenderPipelineManager.beginCameraRendering-=Zoom132Render;
            CoreUtils.Destroy(zoom132Pass.material);
            zoom132Pass=null;
        }

        sealed class Zoom132Pass : ScriptableRenderPass {
            internal static readonly int strength=Shader.PropertyToID("_Zoom132Strength");
            internal readonly Material material=CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("Fx/Zoom132"));
#if AMHERST_TESTS
            internal int recorded=-1;
#endif
            internal Zoom132Pass(){
                // Keep the blur out of temporal history and the overlay UI.
                renderPassEvent=RenderPassEvent.AfterRenderingPostProcessing;
                requiresIntermediateTexture=true;
            }
            public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame){
                var data=frame.Get<UniversalResourceData>();
                if(data.isActiveTargetBackBuffer)return;
                var source=data.activeColorTexture;
                var desc=source.GetDescriptor(graph);
                desc.name="Zoom132 color";
                desc.clearBuffer=false;
                var result=graph.CreateTexture(desc);
                var blit=new RenderGraphUtils.BlitMaterialParameters(source,result,material,0,null,
                    RenderGraphUtils.FullScreenGeometryType.ProceduralTriangle);
                graph.AddBlitPass(blit,passName:"Zoom132 radial blur");
                data.cameraColor=result;
#if AMHERST_TESTS
                recorded=Time.frameCount;
#endif
            }
        }
    }
}
