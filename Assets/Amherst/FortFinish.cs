using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // Capture the near canopy from the waterline, one face at a time.
        // A single probe follows the nearest reach only while it is in view.
        ReflectionProbe fortSky;
        int fortShot=-1;
        float fortNext,fortHour;
        int fortWeather;
        void FortReflection(Vector3 eye){
            if(fortShot>=0&&fortSky){
                if(!fortSky.IsFinishedRendering(fortShot))return;
                fortShot=-1;
                fortSky.size=new Vector3(66,10,66);
            }
            if(Time.unscaledTime<fortNext)return;
            fortNext=Time.unscaledTime+.55f;
            var p=new Vector2(eye.x,-eye.z);
            float closest=24*24;
            FortPlant at=default;
            if(fortPlants.TryGetValue(WorldData.Cell(p),out var nearby))
                foreach(var candidate in nearby){
                    float gap=(candidate.at-p).sqrMagnitude;
                    if(gap>=closest||Mathf.Abs(eye.y-candidate.y)>17)continue;
                    at=candidate;closest=gap;
                }
            if(closest>=24*24){
                if(fortSky)fortSky.enabled=false;
                return;
            }
            var anchor=FortPoint(at.at,at.y+.43f);
            if(fortSky&&fortSky.enabled&&(fortSky.transform.position-anchor).sqrMagnitude<144&&
               Mathf.Abs(fortHour-Valley.Hour)<.6f&&fortWeather==Valley.Weather)return;
            if(!fortSky){
                var go=new GameObject("Fort River canopy");
                go.transform.SetParent(transform,false);
                fortSky=go.AddComponent<ReflectionProbe>();
                fortSky.mode=ReflectionProbeMode.Realtime;
                fortSky.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
                fortSky.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
                fortSky.resolution=128;fortSky.hdr=true;
                fortSky.cullingMask=~(1<<8);
                fortSky.clearFlags=ReflectionProbeClearFlags.Skybox;
                fortSky.boxProjection=true;fortSky.importance=8;
                fortSky.nearClipPlane=.25f;fortSky.farClipPlane=70;
            }
            fortSky.enabled=true;
            fortSky.size=Vector3.one*.01f;
            fortSky.transform.position=anchor;
            fortHour=Valley.Hour;fortWeather=Valley.Weather;
            fortShot=fortSky.RenderProbe();
            fortNext=Time.unscaledTime+1.6f;
        }

        static void FortFinish(Mesh mesh, MeshRenderer view)
        {
            if (!mesh || !view) return;

            // A sheltered current has much finer ripples than the open tailwater.
            var water = new MaterialPropertyBlock();
            view.GetPropertyBlock(water);
            water.SetColor("_Shallow", new Color(.24f, .235f, .115f, .84f));
            water.SetColor("_Deep", new Color(.096f, .13f, .071f, .985f));
            water.SetFloat("_Clear", .28f);
            water.SetFloat("_Smoothness", .925f);
            water.SetFloat("_BumpScale", .068f);

            water.SetFloat("_Shore", .027f);
            water.SetFloat("_FoamDepth", .088f);
            water.SetFloat("_FoamEdge", .27f);
            water.SetColor("_FoamColor", new Color(.91f, .94f, .86f, .86f));

            // Shared UV0 runs downstream in +V at 6 m per unit. Water18 scrolls
            // opposite its flow vectors. Keep the two broad patterns nearly in step.
            water.SetVector("_TilingA", new Vector4(1.47f, 2.16f, 0f, 0f));
            water.SetVector("_FlowA", new Vector4(0f, -.091f, 0f, 0f));
            water.SetVector("_TilingB", new Vector4(2.37f, 3.08f, 0f, 0f));
            water.SetVector("_FlowB", new Vector4(.003f, -.142f, 0f, 0f));
            view.SetPropertyBlock(water);
        }
    }
}
