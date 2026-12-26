using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// All open water with one Shader Graph (workspace issue 116), Fx/Water18.shadergraph: colour by depth, a soft shore,
// foam, and two ripple layers that the graph moves by itself. No refraction. Three settings of it: still (lakes, ponds,
// reservoirs), flowing (Mill River below the falls) and falling (the cascade).
//   -gfxTune water18=0      the plain Lit water again
//   -gfxTune waterClear=1   metres of water until the bottom is two thirds gone (.5)
//   -gfxTune waterBump=.7   strength of the ripples (1)
// The surface stays exactly flat at the height it always had. A swell is only in the ripples, so whatever floats can go
// on using that height: Reservoirs.levels, -28.96 for Puffer's Pond and -29.08 for the Campus Pond.
namespace Amherst
{
    // In TownRenderer the depth picture is copied after the transparent things. A depth prepass (mirrors, bounced light)
    // makes it earlier, but the low preset has none. This empty pass is URP's way to say that it is needed before.
    sealed class WaterDepth18 : MonoBehaviour
    {
        sealed class Ask : ScriptableRenderPass{
            public Ask(){
                renderPassEvent=RenderPassEvent.BeforeRenderingTransparents;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }
            public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame){}
        }
        Ask ask;
        void OnEnable(){ask??=new Ask();RenderPipelineManager.beginCameraRendering+=Begin;}
        void OnDisable(){RenderPipelineManager.beginCameraRendering-=Begin;}
        void Begin(ScriptableRenderContext context,Camera cam){
            if(cam.cameraType==CameraType.Game)cam.GetUniversalAdditionalCameraData().scriptableRenderer?.EnqueuePass(ask);
        }
    }
    public sealed partial class Neighborhood
    {
        enum WaterKind18{Still,Flowing,Falling}
        Material stream18;          // the river; lake and cascade are the materials there always were
        Shader waterGraph18;
        WaterDepth18 waterDepth18;
        bool waterOn18,waterDressed18,waterMissing18;

        // Called by LoadRiver, after Rain() may have run already.
        Material WaterStream18(){
            waterDressed18=false;
            return stream18=new Material(Resources.Load<Material>("Fx/StillWater")){name="River"};
        }
        // Once a frame from Rain(). True while the graph draws the water; then nothing slides a picture by hand.
        // The switch changes the shader inside the three materials, so every mesh follows, also those that stream in later.
        bool Water18Frame(float wet){
            bool on=New18.On(New18.Water)&&!Valley.Headless&&!waterMissing18;
            if(on&&waterGraph18==null){
                waterGraph18=Resources.Load<Shader>("Fx/Water18");
                if(!waterGraph18||!waterGraph18.isSupported){
                    Debug.LogWarning("AMHERST water: shader graph missing, the plain water stays");
                    waterMissing18=true;on=false;
                }
            }
            if(!waterDressed18||on!=waterOn18){
                // Nothing to undo when the old water has not been touched yet.
                if(on||waterOn18){
                    WaterDress18(lake,"Fx/StillWater",WaterKind18.Still,on);
                    WaterDress18(stream18,"Fx/StillWater",WaterKind18.Flowing,on);
                    WaterDress18(cascade,"Fx/Falls",WaterKind18.Falling,on);
                    damp=-1;        // Rain() sets the ripples for the weather again
                }
                waterOn18=on;waterDressed18=true;
                if(on&&waterDepth18==null)waterDepth18=gameObject.AddComponent<WaterDepth18>();
                if(waterDepth18!=null)waterDepth18.enabled=on;
            }
            if(stream18!=null){
                if(on)stream18.SetFloat("_BumpScale",Mathf.Lerp(.32f,.45f,wet)*G15.Get("waterBump",1));
                else{
                    stream18.SetTextureOffset("_BaseMap",lake.GetTextureOffset("_BaseMap"));
                    stream18.SetFloat("_BumpScale",lake.GetFloat("_BumpScale"));
                }
            }
            return on;
        }
        void WaterDress18(Material m,string plain,WaterKind18 kind,bool on){
            if(m==null)return;
            var old=Resources.Load<Material>(plain);
            if(!on){m.shader=old.shader;m.CopyPropertiesFromMaterial(old);return;}
            int queue=m.renderQueue;
            m.shader=waterGraph18;m.renderQueue=queue;
            m.SetTexture("_Ripples",old.GetTexture("_BumpMap"));
            m.SetTexture("_FoamMap",Resources.Load<Material>("Fx/Falls").GetTexture("_BaseMap"));
            bool falls=kind==WaterKind18.Falling,flows=kind==WaterKind18.Flowing;
            // The alpha of a colour is how much it hides: of the bottom near the shore, and where the water is deep.
            m.SetColor("_Shallow",falls?new Color(.30f,.42f,.43f,.55f):new Color(.16f,.25f,.21f,.45f));
            m.SetColor("_Deep",falls?new Color(.30f,.42f,.43f,.55f):new Color(.085f,.17f,.17f,.92f));
            m.SetColor("_FoamColor",new Color(.74f,.84f,.86f,.95f));
            m.SetFloat("_Clear",G15.Get("waterClear",.5f));
            // Straight down to the bottom, or for the upright sheet of the falls along the view to the stone behind it,
            // which is only a few centimetres away.
            m.SetFloat("_Falling",falls?1:0);
            m.SetFloat("_Shore",falls?.02f:.12f);
            m.SetFloat("_FoamDepth",flows?.2f:.1f);
            m.SetFloat("_FoamEdge",falls?0:flows?.45f:.15f);
            m.SetFloat("_FoamSheet",falls?1:0);
            m.SetFloat("_Smoothness",falls?.55f:.94f);
            m.SetFloat("_BumpScale",falls?.65f:.15f);
            // One unit of the lakes' and the river's map is 6 m, and a layer moves against its flow. The river runs west.
            // On the falls the map is the water's travel time in seconds, so one unit a second is its true speed.
            m.SetVector("_TilingA",Vector2.one);
            m.SetVector("_FlowA",falls?Vector2.down:flows?new Vector2(.1f,.01f):new Vector2(.009f,.027f));
            m.SetVector("_TilingB",falls?new Vector2(1.37f,.8f):new Vector2(1.73f,1.61f));
            m.SetVector("_FlowB",falls?new Vector2(.03f,-.8f):flows?new Vector2(.145f,-.012f):new Vector2(-.021f,.012f));
        }
    }
}
