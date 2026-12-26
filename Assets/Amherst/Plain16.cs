using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using static Amherst.WorldData;

// Plain Unity light, to judge what we add to it. Nothing here runs without the first switch.
//   -plainlight     one sun and one sky in real units, a fixed exposure set from the grey card, stock ACES, nothing else.
//                   The hour is held at 12.6 and the sky is fair. -plaincube takes our cloud sky, in nits, for HDRP's own.
//   -plainprobe     a reflection probe where the camera is, drawn one face at a time and faded in only when it is whole
//   -plaingi        bounce light by HDRP's screen-space global illumination
//   -plaincontact   HDRP contact shadows and a stronger SSAO
//   -plainhaze      the air of a clear day between the eye and the distance
//   -plainTune key=v,key=v   any number below for one run
// For tests only: -testballs (grey, white, black and chrome balls, grey cards and the Highlander, in shots called
// "balls..." and "car..."), -plainMeasure (reads them, before and after the curve), -plainAlbedo (draws surface colours).
namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool plainLight,plainPhysical,plainProbe,plainGi,plainContact,plainHaze,plainAlbedo;
        PhysicallyBasedSky plainSky;
        Tonemapping plainCurve;
        float plainPush;                        // stops the reader of the cards closes the lens by
        const float PlainHour=12.6f;
        static float Plain(string key,float standard)=>L14.Get(key,standard);
        float PlainEv=>Plain("ev",14.3f);

        void PlainRig(){
            L14.Read(ScatterWord("-plainTune"));
            plainLight=true;plainPhysical=!Valley.Has("-plaincube");
            plainProbe=Valley.Has("-plainprobe");plainGi=Valley.Has("-plaingi");plainContact=Valley.Has("-plaincontact");plainHaze=Valley.Has("-plainhaze");
            Shader.SetGlobalVector("_L14FarFrame",Vector4.zero);
            Shader.SetGlobalVector(BounceFrameId,Vector4.zero);Shader.SetGlobalVector(BounceGainId,Vector4.zero);
            // No painted dark under cars and people, neither ours nor the older flat one.
            Neighborhood.ContactCars14=cars=>true;
            var profile=GetComponent<Volume>().profile;
            if(plainPhysical&&profile.TryGet<VisualEnvironment>(out var world)){
                world.skyType.Override((int)SkyType.PhysicallyBased);
                plainSky=profile.Add<PhysicallyBasedSky>();
                // The air of an ordinary clear day: a vertical optical depth of dust of .12. Measured on the shaded grey card it
                // gives 13,700 lux of sky on level ground. At .07, very clean air, it gave 11,000.
                plainSky.aerosolDensity.Override(1-Mathf.Exp(-Plain("dust",.12f)));
                plainSky.atmosphericScattering.Override(plainHaze);
            }
            profile.TryGet(out plainCurve);plainCurve.mode.Override(TonemappingMode.ACES);
            if(profile.TryGet<ScreenSpaceAmbientOcclusion>(out var ao)){
                ao.intensity.Override(plainContact?Plain("ao",1):.5f);ao.radius.Override(plainContact?Plain("aoRadius",2):2);ao.directLightingStrength.Override(0);
            }
            // The reach of the shadows is the shipped one.
            if(profile.TryGet<HDShadowSettings>(out var shadows)){
                shadows.maxShadowDistance.Override(118);shadows.cascadeShadowSplit0.Override(.062f);
                shadows.cascadeShadowSplit1.Override(.165f);shadows.cascadeShadowSplit2.Override(.42f);
            }
            if(profile.TryGet<Vignette>(out var vignette))vignette.intensity.Override(0);
            if(profile.TryGet<Bloom>(out var bloom))bloom.intensity.Override(0);
            if(plainContact){
                var contact=profile.Add<ContactShadows>();
                contact.enable.Override(true);contact.length.Override(Plain("contact",.3f));contact.opacity.Override(1);
                contact.maxDistance.Override(50);contact.fadeDistance.Override(10);contact.sampleCount=10;
                var touch=sun.GetComponent<HDAdditionalLightData>().useContactShadow;
                touch.useOverride=true;touch.@override=true;
                ScatterFrame(FrameSettingsField.ContactShadows,true);
            }
            if(plainGi)ScatterSsgi(true,Plain("giFull",0)>.5f,(int)Plain("giSteps",48));
            Debug.Log("AMHERST plain ready: sky "+(plainPhysical?"physical":"cube")+" probe "+plainProbe+" gi "+plainGi+" contact "+plainContact+" haze "+plainHaze);
        }
        void PlainDispose(){
            if(!plainLight)return;
            plainLight=false;Neighborhood.ContactCars14=null;Plain16.AllRound=false;
            foreach(var p in plainProbes)if(p)Destroy(p.gameObject);
        }

        // In place of our sky's recipe: the same cloud picture, its brightness a plain number of nits. The glass of cars and
        // shops always mirrors this cube.
        float PlainPaint(Vector3 sunAt){
            sky.exposure.Override(PlainEv);
            var toSun=Lifted(sunAt,1);
            skyBlend.SetVector(L14Id,new Vector4(1,0,0,1));
            skyBlend.SetVector(L14SunId,new Vector4(toSun.x,toSun.y,toSun.z,1));
            skyBlend.SetVector(L14ZenId,new Vector4(.17f,.43f,1.06f,3.4f));
            skyBlend.SetVector(L14HorId,new Vector4(.92f,1.115f,1.345f,.92f));
            skyBlend.SetVector(L14GroundId,new Vector4(.36f,.37f,.34f,2.2f));
            skyBlend.SetVector(L14GoldZenId,new Vector4(.38f,.56f,.92f,.22f));
            skyBlend.SetVector(L14GoldHorId,new Vector4(2.5f,1.55f,.74f,.55f));
            skyBlend.SetVector(L14GoldAwayId,new Vector4(1.5f,1.12f,.93f,0));
            // Its light on level ground is 3.15 of the cube's own units; HDRP makes 2^EV/1.2 nits of one unit.
            return Plain("sky",15000)/(3.15f*Mathf.Pow(2,PlainEv)/1.2f);
        }
        // The last word on the day's values.
        void PlainStep(Vector3 sunAt){
            float rise=Mathf.Max(.02f,sunAt.y);
            sun.cookie=null;sun.shadowStrength=1;
            // Sunlight above the air, 128,000 lux and 5,778 K. The physical sky takes out what the air takes out; for the cube it
            // is done here: a fifth per thickness of air, and warmer for it.
            Color tint=Mathf.CorrelatedColorTemperatureToRGB(plainPhysical?5778:5300);
            float lum=.2126729f*tint.r+.7151522f*tint.g+.072175f*tint.b;
            sun.color=tint.gamma;
            sun.intensity=Plain("sun",128000)/lum*(plainPhysical?1:Mathf.Exp(-.21f/rise));
            cameraExposure.fixedExposure.Override(PlainEv+plainPush);
            indirect.indirectDiffuseLightingMultiplier.Override(1);indirect.reflectionLightingMultiplier.Override(1);
            grading.saturation.Override(0);grading.contrast.Override(0);// -plainTune day=1 is not part of step 0: it is what "daylight" on a camera does, the sunlit grey card made grey.
            grading.colorFilter.Override(Plain("day",0)>.5f?new Color(.84f,1.035f,1.28f):Color.white);
            atmosphere.enabled.Override(plainHaze&&!plainPhysical);
            if(plainHaze&&!plainPhysical){
                atmosphere.tint.Override(Color.white);atmosphere.meanFreePath.Override(14000);atmosphere.maxFogDistance.Override(40000);
                atmosphere.baseHeight.Override(0);atmosphere.maximumHeight.Override(5500);
                atmosphere.mipFogNear.Override(0);atmosphere.mipFogFar.Override(1000);
            }
            if(plainAlbedo){
                sun.intensity=0;indirect.indirectDiffuseLightingMultiplier.Override(0);indirect.reflectionLightingMultiplier.Override(0);atmosphere.enabled.Override(false);
                if(plainSky!=null)plainSky.atmosphericScattering.Override(false);
            }
            Shader.SetGlobalFloat("_PlainShow",plainAlbedo?1.2f*Mathf.Pow(2,PlainEv+plainPush):0);
        }

        // ------------------------------------------------------------ the reflection probe
        // Two probes take turns. The new one is drawn a face a frame while it counts for nothing, then the two cross-fade, so
        // no half-drawn cube is ever seen.
        readonly HDAdditionalReflectionData[] plainProbes=new HDAdditionalReflectionData[2];
        int plainNow=-1,plainBake;float plainFade=1;Vector3 plainAt=new Vector3(1e9f,0,0);
        void PlainProbeTick(){
            if(!plainProbe)return;
            var eye=lens.transform.position;
            if(plainBake>0){
                if(--plainBake==0){Plain16.AllRound=false;plainFade=0;}
                return;
            }
            if(plainFade<1){
                plainFade=Mathf.Min(1,plainFade+Mathf.Min(Valley.RealDt,.1f)*1.5f);
                plainProbes[plainNow].weight=Mathf.Max(.001f,plainFade);
                var old=plainProbes[1-plainNow];
                if(old){old.weight=Mathf.Max(.001f,1-plainFade);if(plainFade>=1)old.gameObject.SetActive(false);}
                return;
            }
            float gone=(eye-plainAt).magnitude;
            if(gone<Plain("probeStep",25)||town.Queued>0)return;
            if(gone>120&&plainNow>=0)plainProbes[plainNow].gameObject.SetActive(false);
            plainNow=plainNow<0?0:1-plainNow;
            var p=plainProbes[plainNow];
            if(!p){
                var go=new GameObject("Plain probe "+plainNow);
                go.AddComponent<ReflectionProbe>();p=plainProbes[plainNow]=go.AddComponent<HDAdditionalReflectionData>();
                p.mode=ProbeSettings.Mode.Realtime;p.realtimeMode=ProbeSettings.RealtimeMode.OnDemand;p.timeSlicing=true;
                p.settingsRaw.cubeResolution.useOverride=true;p.settingsRaw.cubeResolution.@override=CubeReflectionResolution.CubeReflectionResolution256;
                p.influenceVolume.shape=InfluenceShape.Box;p.influenceVolume.boxSize=new Vector3(120,60,120);
                p.influenceVolume.boxBlendDistancePositive=p.influenceVolume.boxBlendDistanceNegative=Vector3.one*12;
            }
            plainAt=eye;
            var map=new Vector2(eye.x,-eye.z);
            p.transform.position=new Vector3(eye.x,Mathf.Max(eye.y,data.Height(map)+Plain("probeHeight",2.2f)),eye.z);
            p.weight=.001f;p.gameObject.SetActive(true);p.RequestRenderNextUpdate();
            // The town draws only what the camera sees; for these frames it draws all round.
            Plain16.AllRound=true;plainBake=16;
            Debug.Log(FormattableString.Invariant($"AMHERST plain probe {plainNow} at {eye.x:F0},{-eye.z:F0}"));
        }

        // ------------------------------------------------------------ test props
        readonly List<GameObject> plainProps=new List<GameObject>();
        bool plainCarShown;Matrix4x4 plainCar;
        Vector3 plainSunCard,plainShadeCard,plainWhite,plainGrey,plainBlack,plainChrome;
        void PlainLate(){
            if(plainLight)PlainProbeTick();
            if(!plainCarShown||!models14.TryGetValue("highlander",out var m)||m==null)return;
            m.shown=true;m.inside=false;m.pose=plainCar;m.night=0;m.braking=m.blinkLeft=m.blinkRight=false;
            town.Draw16(m,lens);
        }
        GameObject PlainProp(PrimitiveType kind,string name,float albedo,float metal,float smooth,Vector3 at,Vector3 size){
            var go=GameObject.CreatePrimitive(kind);go.name=name;
            Destroy(go.GetComponent<Collider>());
            var ink=Valley.NewMaterial("Lit");
            ink.SetColor("_BaseColor",new Color(albedo,albedo,albedo).gamma);ink.SetFloat("_Metallic",metal);ink.SetFloat("_Smoothness",smooth);
            go.GetComponent<MeshRenderer>().sharedMaterial=ink;
            go.transform.position=at;go.transform.localScale=size;
            plainProps.Add(go);return go;
        }
        // Called by the shot tour once the place is there and before it settles.
        void PlainRow(ShotRow row){
            foreach(var p in plainProps)if(p){Destroy(p.GetComponent<MeshRenderer>().sharedMaterial);Destroy(p);}
            plainProps.Clear();plainCarShown=false;
            if(!Valley.Testing||!Valley.Has("-testballs"))return;
            if(row.name.StartsWith("balls",StringComparison.Ordinal)){
                Vector2 f=(row.aim-row.eye).normalized,r=new Vector2(-f.y,f.x);
                Vector3 On(float ahead,float side,float up)=>data.World(row.eye+f*ahead+r*side,up);
                const float size=.8f;
                plainGrey=On(8,1.1f,size/2);plainWhite=On(8,2.1f,size/2);plainBlack=On(8,3.1f,size/2);plainChrome=On(8,4.1f,size/2);
                PlainProp(PrimitiveType.Sphere,"Grey ball",.18f,0,0,plainGrey,Vector3.one*size);
                PlainProp(PrimitiveType.Sphere,"White ball",.8f,0,0,plainWhite,Vector3.one*size);
                PlainProp(PrimitiveType.Sphere,"Black ball",.04f,0,0,plainBlack,Vector3.one*size);
                PlainProp(PrimitiveType.Sphere,"Chrome ball",.65f,1,1,plainChrome,Vector3.one*size);
                // Two level grey cards on posts. A plate that only casts a shadow stands between the second one and the sun.
                plainSunCard=On(6.2f,1.5f,.5f);plainShadeCard=On(6.2f,3f,.5f);
                PlainProp(PrimitiveType.Cube,"Grey card in sun",.18f,0,0,plainSunCard,new Vector3(.7f,.02f,.7f));
                PlainProp(PrimitiveType.Cube,"Grey card in shade",.18f,0,0,plainShadeCard,new Vector3(.7f,.02f,.7f));
                PlainProp(PrimitiveType.Cube,"Post",.18f,0,0,plainSunCard+Vector3.down*.26f,new Vector3(.06f,.48f,.06f));
                PlainProp(PrimitiveType.Cube,"Post",.18f,0,0,plainShadeCard+Vector3.down*.26f,new Vector3(.06f,.48f,.06f));
                var back=-sun.transform.forward;
                var blind=PlainProp(PrimitiveType.Cube,"Blind",.18f,0,0,plainShadeCard+back*4,new Vector3(1.3f,1.3f,.02f));
                blind.transform.rotation=Quaternion.LookRotation(back);
                blind.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.ShadowsOnly;
                PlainCar(row.eye+f*Plain("carAhead",13)+r*Plain("carSide",5.2f),Heading(-f)+Plain("carTurn",.5f));
            }else if(row.name.StartsWith("car",StringComparison.Ordinal)){
                roads14=roadsJob14.Result;
                foreach(var spot in Spots14(row.eye,70,true)){
                    if(spot.dir.y<.5f||town.Blocked(spot.at,1.1f)||ParkedHitsCar(spot.at,spot.dir,6.4f,2)||data.spans.At(spot.at)!=null)continue;
                    PlainCar(spot.at,Heading(spot.dir));
                    Debug.Log(FormattableString.Invariant($"AMHERST plain car at {spot.at.x:F1},{spot.at.y:F1} along {spot.dir.x:F2},{spot.dir.y:F2}"));
                    break;
                }
                // The view of the phone's picture 10.
                if(plainCarShown)HoldCamera(plainCar.MultiplyPoint3x4(new Vector3(3.6f,1.55f,5.6f)),plainCar.MultiplyPoint3x4(new Vector3(0,.8f,.2f)),42);
            }
        }
        void PlainCar(Vector2 at,float bearing){
            plainCar=Matrix4x4.TRS(data.spans.Position(at,null,.012f),data.spans.Rotation(at,bearing,null),Vector3.one);plainCarShown=true;
        }

        // ------------------------------------------------------------ reading the cards
        static float PlainLinear(float v)=>Mathf.GammaToLinearSpace(v);
        // Mean of the linear colour over a few pixels round a point of the world, in 1/1 of the picture's white.
        Vector3 PlainRead(Texture2D image,Vector3 at,int half,out float peak){
            var p=lens.WorldToViewportPoint(at);int cx=(int)(p.x*image.width),cy=(int)(p.y*image.height);
            var sum=Vector3.zero;int n=0;peak=0;
            for(int y=cy-half;y<=cy+half;y++)for(int x=cx-half;x<=cx+half;x++){
                if(x<0||y<0||x>=image.width||y>=image.height)continue;
                var c=image.GetPixel(x,y);sum+=new Vector3(PlainLinear(c.r),PlainLinear(c.g),PlainLinear(c.b));n++;
                peak=Mathf.Max(peak,Mathf.Max(c.r,Mathf.Max(c.g,c.b)));
            }
            return n==0||p.z<=0?Vector3.one*-1:sum/n;
        }
        static float PlainLum(Vector3 c)=>.2126729f*c.x+.7151522f*c.y+.072175f*c.z;
        IEnumerator PlainMeasure(string name){
            Vector3 middle=(plainSunCard+plainShadeCard)*.5f;
            var eyes=new[]{Vector3.zero,new Vector3(-2.2f,2.4f,-2.2f),new Vector3(2.4f,2.2f,1.8f)};
            float usual=cameraExposure.fixedExposure.value;var mode=plainCurve!=null?plainCurve.mode.value:TonemappingMode.ACES;
            for(int e=0;e<eyes.Length;e++){
                if(e>0)HoldCamera(middle+eyes[e],middle,50);
                // Before the curve as it is, before the curve two stops down (for what is above white), and after the curve.
                for(int k=0;k<(plainLight?3:1);k++){
                    if(plainLight){plainCurve.mode.Override(k==2?TonemappingMode.ACES:TonemappingMode.None);plainPush=k==1?2:0;}
                    yield return Settle(40);
                    yield return new WaitForEndOfFrame();
                    var image=CaptureView();float gain=k==1?4:1;string what=!plainLight?"shipped":k==0?"raw":k==1?"raw-2":"aces";
                    void Say(string thing,Vector3 at,int half){
                        var c=PlainRead(image,at,half,out float peak)*gain;float l=PlainLum(c);
                        string nits=plainLight&&k<2?FormattableString.Invariant($" nits {l*1.2f*Mathf.Pow(2,PlainEv):F0}"):"";
                        Debug.Log(FormattableString.Invariant($"AMHERST plain read {name} eye {e} {what} {thing}: linear {l:F3} rgb {c.x:F3} {c.y:F3} {c.z:F3} screen {Mathf.LinearToGammaSpace(c.x/gain)*255:F0} {Mathf.LinearToGammaSpace(c.y/gain)*255:F0} {Mathf.LinearToGammaSpace(c.z/gain)*255:F0} peak {peak*255:F0}{nits}"));
                    }
                    Say("card in sun",plainSunCard+Vector3.up*.01f,6);Say("card in shade",plainShadeCard+Vector3.up*.01f,6);
                    Vector3 lit=-sun.transform.forward*.4f;
                    Say("white ball, side to the sun",plainWhite+lit,4);Say("grey ball, side to the sun",plainGrey+lit,4);Say("black ball, side to the sun",plainBlack+lit,4);
                    if(e==0){Say("white ball, middle",plainWhite,4);Say("grey ball, middle",plainGrey,4);Say("black ball, middle",plainBlack,4);}
                    File.WriteAllBytes(Path.Combine(TestFolder,"read-"+name+"-"+e+"-"+what+".png"),image.EncodeToPNG());
                    Destroy(image);
                }
            }
            if(plainLight){
                // The sky itself, before the curve: straight up, and 20 degrees up away from the sun.
                plainCurve.mode.Override(TonemappingMode.None);
                var away=sun.transform.forward;away.y=0;away.Normalize();
                var from=lens.transform.position;
                foreach(var look in new[]{Vector3.up+away*.02f,away+Vector3.up*.364f,away+Vector3.up*.03f}){
                    HoldCamera(from+Vector3.up*3,from+Vector3.up*3+look.normalized*10,30);yield return Settle(20);yield return new WaitForEndOfFrame();
                    var image=CaptureView();var c=PlainRead(image,lens.transform.position+look.normalized*10,40,out _);Destroy(image);
                    Debug.Log(FormattableString.Invariant($"AMHERST plain read {name} sky {Mathf.Asin(look.normalized.y)*Mathf.Rad2Deg:F0} deg up: nits {PlainLum(c)*1.2f*Mathf.Pow(2,PlainEv):F0} rgb {c.x:F3} {c.y:F3} {c.z:F3}"));
                }
                plainPush=0;plainCurve.mode.Override(mode);
            }
            Debug.Log(FormattableString.Invariant($"AMHERST plain numbers {name}: sun set {sun.intensity:F0} lux, height {sunElevation:F1} deg, EV {usual:F2}, lens at y {lens.transform.position.y:F0}, level sun share {-sun.transform.forward.y:F3}"));
        }
        // Time per frame at 1920x1080 without a window, where nothing waits for the screen. In batch mode Unity draws nothing by
        // itself, so the camera is told to; reading one point back at the end waits for the graphics card.
        IEnumerator PlainTime(string name){
            if(!Valley.Has("-plainTime"))yield break;
            var target=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);var before=lens.targetTexture;lens.targetTexture=target;
            var point=new Texture2D(1,1,TextureFormat.RGB24,false);
            void Sync(){var was=RenderTexture.active;RenderTexture.active=target;point.ReadPixels(new Rect(960,540,1,1),0,0);RenderTexture.active=was;}
            for(int i=0;i<90;i++){lens.Render();yield return null;}
            for(int round=0;round<3;round++){
                Sync();var clock=System.Diagnostics.Stopwatch.StartNew();
                for(int i=0;i<100;i++){lens.Render();yield return null;}
                Sync();Debug.Log(FormattableString.Invariant($"AMHERST plain time {name} round {round}: {clock.Elapsed.TotalMilliseconds/100:F2} ms a frame"));
            }
            lens.targetTexture=before;Destroy(target);Destroy(point);
        }
        // The surface colour each shader really hands to the light, as a picture: no sun, no sky, colour drawn as light.
        IEnumerator PlainColours(string name){
            if(!plainLight||!Valley.Has("-plainAlbedo"))yield break;
            plainAlbedo=true;var mode=plainCurve.mode.value;plainCurve.mode.Override(TonemappingMode.None);
            yield return Settle(40);yield return new WaitForEndOfFrame();
            var image=CaptureView();File.WriteAllBytes(Path.Combine(TestFolder,"albedo-"+name+".png"),image.EncodeToPNG());Destroy(image);
            plainAlbedo=false;plainCurve.mode.Override(mode);
            yield return Settle(4);
        }
    }
    public sealed partial class Neighborhood
    {
        readonly Plane[] planes16=new Plane[6];
        internal void Draw16(Model14 m,Camera cam){
            GeometryUtility.CalculateFrustumPlanes(cam,planes16);
            if(Plain16.AllRound)Plain16.Around(planes16);
            m.Draw(cam,planes16,fleet.WindowMaterial);
        }
    }
    static class Plain16
    {
        // While a reflection probe is drawn the town is drawn on every side, not only where the camera looks.
        internal static bool AllRound;
        internal static void Around(Plane[] planes){for(int i=0;i<planes.Length;i++){planes[i].normal=Vector3.zero;planes[i].distance=1;}}
    }
}
