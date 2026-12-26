using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Makes the light of the town as normal assets: two skies, one volume profile, and the scene Assets/Town/Light/Light.unity
// with the sun, the volume and TownLight. Load that scene beside the cell scenes. Safe to repeat.
// Run: tools/bake.sh <lab> --method Amherst.Town.LightSetup.Run
namespace Amherst.Town
{
    public static class LightSetup {
        const string Home="Assets/Town/Light",Skies="Assets/Resources/TownLight";
        public static void Run(){
            try{UrpSetup.Apply();Apply();if(Application.isBatchMode)EditorApplication.Exit(0);}
            catch(Exception e){Debug.LogException(e);Debug.Log("AMHERST light FAILED");if(Application.isBatchMode)EditorApplication.Exit(1);}
        }
        [MenuItem("Amherst/Town light")]
        public static void Apply(){
            UrpSetup.Folder(Home);UrpSetup.Folder(Skies);
            var high=Sky("HighSky","kloofendal_48d_partly_cloudy_puresky",8);var low=Sky("LowSky","qwantani_sunset_puresky",8);
            var profile=Profile();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var root=new GameObject("Town light");
            var sun=new GameObject("Sun").AddComponent<Light>();sun.transform.SetParent(root.transform,false);sun.type=LightType.Directional;sun.shadows=LightShadows.Soft;
            var volume=root.AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=profile;
            root.SetActive(false);
            var light=root.AddComponent<TownLight>();light.Sun=sun;light.Profile=profile;light.HighSky=high;light.LowSky=low;
            root.SetActive(true);
            EditorSceneManager.SaveScene(scene,Home+"/Light.unity");AssetDatabase.SaveAssets();
            Debug.Log($"AMHERST light Succeeded: {profile.components.Count} overrides, sun {sun.intensity:0} at hour {light.Hour}, sky {RenderSettings.skybox?.shader.name}");
        }
        static VolumeProfile Profile(){
            const string path=Home+"/TownLight.asset";
            var p=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if(!p){p=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(p,path);}
            T Get<T>() where T:VolumeComponent {
                if(p.TryGet(out T c))return c;
                c=p.Add<T>();c.name=typeof(T).Name;AssetDatabase.AddObjectToAsset(c,p);return c;
            }
            var gi=Get<SurfaceCacheGIVolumeOverride>();gi.enabled.Override(true);gi.ApplyPreset(SurfaceCacheGIVolumeOverride.PresetQuality.Medium);
            gi.volumeSize.Override(512);gi.volumeCascadeCount.Override(6);gi.volumeDistanceFallback.Override(true);
            // Tree crowns stand on their own Rendering Layer and stay out of the bounced light (they would block it like a solid).
            gi.lightTransportRenderingLayerMask.Override(~TownLight.CrownLayer);
            gi.lightTransportBouncePatchAllocation.Override(true);
            TownLight.Mirrors(Get<ScreenSpaceReflectionVolumeSettings>());
            if(p.TryGet(out ExposureVolume old)){p.Remove<ExposureVolume>();UnityEngine.Object.DestroyImmediate(old,true);}     // TownLight divides the light itself
            Get<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var white=Get<WhiteBalance>();white.temperature.Override(-21);white.tint.Override(-6.1f);
            foreach(var c in p.components)EditorUtility.SetDirty(c);EditorUtility.SetDirty(p);return p;
        }
        // The photograph with its sun cut out, because the sun is a light of its own.
        static Material Sky(string name,string photo,float cut){
            string to=Skies+"/"+name+".exr",mat=Home+"/"+name+".mat";
            if(!File.Exists(to)){
                string from=Home+"/reading.hdr";File.Copy("Assets/Resources/"+photo+".hdr",from,true);AssetDatabase.ImportAsset(from);
                var im=(TextureImporter)AssetImporter.GetAtPath(from);im.isReadable=true;im.textureShape=TextureImporterShape.Texture2D;im.mipmapEnabled=false;im.maxTextureSize=2048;
                im.textureCompression=TextureImporterCompression.Uncompressed;im.npotScale=TextureImporterNPOTScale.None;im.SaveAndReimport();
                var t=AssetDatabase.LoadAssetAtPath<Texture2D>(from);var px=t.GetPixels();
                for(int i=0;i<px.Length;i++){float l=.2126f*px[i].r+.7152f*px[i].g+.0722f*px[i].b;if(l>cut)px[i]*=cut/l;px[i].a=1;}
                var o=new Texture2D(t.width,t.height,TextureFormat.RGBAHalf,false,true);o.SetPixels(px);File.WriteAllBytes(to,o.EncodeToEXR(Texture2D.EXRFlags.CompressZIP));
                AssetDatabase.DeleteAsset(from);AssetDatabase.ImportAsset(to);
                var ex=(TextureImporter)AssetImporter.GetAtPath(to);ex.mipmapEnabled=false;ex.maxTextureSize=2048;ex.wrapModeU=TextureWrapMode.Repeat;ex.wrapModeV=TextureWrapMode.Clamp;ex.sRGBTexture=false;ex.SaveAndReimport();
            }
            var m=AssetDatabase.LoadAssetAtPath<Material>(mat);
            if(!m){m=new Material(Shader.Find("Skybox/Panoramic"));AssetDatabase.CreateAsset(m,mat);}
            m.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>(to));m.EnableKeyword("_MAPPING_LATITUDE_LONGITUDE_LAYOUT");EditorUtility.SetDirty(m);return m;
        }
    }
}
