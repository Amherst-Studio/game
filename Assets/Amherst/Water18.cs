using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// All open water with one Shader Graph (workspace issue 116), Fx/Water18.shadergraph: colour by depth, a soft shore,
// foam, and two ripple layers that the graph moves by itself. No refraction. Three settings of it: still (lakes, ponds,
// reservoirs), flowing (Mill River below the falls) and falling (the cascade).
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
        // LoadRiver can supply new material instances after the first frame.
        bool Water18Frame(float wet){
            if(Valley.Headless)return false;
            if(!waterDressed18){
                if(!waterMissing18&&!waterGraph18){
                    waterGraph18=Resources.Load<Shader>("Fx/Water18");
                    if(!waterGraph18||!waterGraph18.isSupported){
                        Debug.LogError("AMHERST water disabled: Fx/Water18 shader missing or unsupported");
                        waterMissing18=true;
                    }
                }
                waterDressed18=true;
                if(waterMissing18){
                    S2HideWater(lake);
                    S2HideWater(stream18);
                    S2HideWater(cascade);
                    return false;
                }
                WaterDress18(lake,"Fx/StillWater",WaterKind18.Still);
                WaterDress18(stream18,"Fx/StillWater",WaterKind18.Flowing);
                WaterDress18(cascade,"Fx/Falls",WaterKind18.Falling);
                damp=-1;
                waterOn18=true;
                if(waterDepth18==null)waterDepth18=gameObject.AddComponent<WaterDepth18>();
            }
            if(waterOn18&&stream18!=null)stream18.SetFloat("_BumpScale",Mathf.Lerp(.32f,.45f,wet));
            return waterOn18;
        }
        // These instances are shared by existing and newly streamed water meshes.
        static void S2HideWater(Material m){
            if(!m)return;
            var lightMode=new ShaderTagId("LightMode");
            for(int i=0;i<m.passCount;i++){
                string pass=m.shader.FindPassTagValue(i,lightMode).name;
                if(!string.IsNullOrEmpty(pass))m.SetShaderPassEnabled(pass,false);
            }
        }
        void WaterDress18(Material m,string plain,WaterKind18 kind){
            if(m==null)return;
            var old=Resources.Load<Material>(plain);
            int queue=m.renderQueue;
            m.shader=waterGraph18;m.renderQueue=queue;
            m.SetTexture("_Ripples",old.GetTexture("_BumpMap"));
            m.SetTexture("_FoamMap",kind==WaterKind18.Falling?Resources.Load<Material>("Fx/Falls").GetTexture("_BaseMap"):FrothMap());
            bool falls=kind==WaterKind18.Falling,flows=kind==WaterKind18.Flowing;
            // The alpha of a colour is how much it hides: of the bottom near the shore, and where the water is deep.
            m.SetColor("_Shallow",falls?new Color(.30f,.42f,.43f,.55f):new Color(.17f,.225f,.162f,.79f));
            m.SetColor("_Deep",falls?new Color(.30f,.42f,.43f,.55f):new Color(.076f,.14f,.13f,.98f));
            m.SetColor("_FoamColor",new Color(.74f,.84f,.86f,.95f));
            m.SetFloat("_Clear",falls?.5f:.32f);
            // Straight down to the bottom, or for the upright sheet of the falls along the view to the stone behind it,
            // which is only a few centimetres away.
            m.SetFloat("_Falling",falls?1:0);
            m.SetFloat("_Shore",falls?.02f:.12f);
            m.SetFloat("_FoamDepth",(falls||flows)?.1f:.07f);
            m.SetFloat("_FoamEdge",falls?0:flows?.29f:.14f);
            m.SetFloat("_FoamSheet",falls?1:0);
            m.SetFloat("_Smoothness",falls?.55f:flows?.94f:.81f);
            m.SetFloat("_BumpScale",falls?.65f:.105f);
            // One unit of the lakes' and the river's map is 6 m, and a layer moves against its flow. The river runs west.
            // On the falls the map is the water's travel time in seconds, so one unit a second is its true speed.
            m.SetVector("_TilingA",Vector2.one);
            m.SetVector("_FlowA",falls?Vector2.down:flows?new Vector2(.1f,.01f):new Vector2(.009f,.027f));
            m.SetVector("_TilingB",falls?new Vector2(1.37f,.8f):new Vector2(1.73f,1.61f));
            m.SetVector("_FlowB",falls?new Vector2(.03f,-.8f):flows?new Vector2(.145f,-.012f):new Vector2(-.021f,.012f));
        }
    }
}
