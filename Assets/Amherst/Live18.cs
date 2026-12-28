#if AMHERST_TESTS
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// A test game that stays open and takes orders, so that a light value is judged in seconds, without a build or a start.
//   -amherstTest -detail -live18 <folder>
// It waits for <folder>/go.txt, does its lines in order, deletes the file and writes done.txt:
//   views <file.csv>      the views to use (the rows of a shot list)
//   view <name>           stand there
//   hour 17   weather 2
//   set <key>=<value>     any key of Gfx15Key; @name=value for a number of the look
//   look <what>=<number>  the look, while the game runs: haze exposure contrast saturation vignette bloom tone (0 none, 1 neutral, 2 ACES)
//                         night (0 leaves out the Night volume), nightexposure, nightcontrast, or a number of LightRig by its name
//   look now              everything as the files have it
//   shot <name>           a picture in the test folder
//   wait <seconds>        lets the game run on, for pictures of the streets that are made one after another
//   speed <name>          frame times of 120 frames, in the log
//   probes <name>         what the reflection probes hold: one row of six faces for each probe, as a picture
//   mat <name> <property>=<value>   a number of every material whose name starts like this; <property>=r,g,b for a colour
//   pictures              every material in Resources with the pictures it holds, in pictures.txt
//   quit
// It ends by itself after ten idle minutes and draws slowly while it waits.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        IEnumerator Live18(){
            string folder=Gfx15Word("-live18"),go=Path.Combine(folder,"go.txt"),done=Path.Combine(folder,"done.txt");
            Directory.CreateDirectory(folder);Directory.CreateDirectory(TestFolder);
            mute=true;Gfx15Target();File.Delete(go);
            var views=ReadShots(Environment.GetEnvironmentVariable("AMHERST_SHOTS"));
            yield return Settle(60);
            Debug.Log("AMHERST live ready");File.WriteAllText(done,"ready\n");
            double idle=Time.realtimeSinceStartupAsDouble;
            while(Time.realtimeSinceStartupAsDouble-idle<600){
                QualitySettings.vSyncCount=0;Application.targetFrameRate=10;
                yield return null;
                if(!File.Exists(go))continue;
                string[] orders;try{orders=File.ReadAllLines(go);File.Delete(go);}catch(IOException){continue;}
                Gfx15Uncap();
                var said=new System.Text.StringBuilder();
                foreach(string line in orders){
                    int cut=line.IndexOf(' ');string word=cut<0?line.Trim():line.Substring(0,cut),rest=cut<0?"":line.Substring(cut+1).Trim();
                    if(word.Length==0)continue;
                    bool ok=true;
                    if(word=="quit"){File.WriteAllText(done,"quit\n");yield break;}
                    else if(word=="views")views=ReadShots(rest);
                    else if(word=="view"){
                        ok=false;
                        foreach(var row in views)if(row.name==rest){ok=true;yield return TakeShot(row);Valley.RequestHour(row.hour,true);yield return Settle(40);break;}
                    }
                    else if(word=="hour"&&float.TryParse(rest,NumberStyles.Float,CultureInfo.InvariantCulture,out float hour)){Valley.RequestHour(hour,true);yield return Settle(40);}
                    else if(word=="weather"&&int.TryParse(rest,out int sky)){Valley.RequestWeather(sky,true);yield return Settle(60);}
                    else if(word=="set"){
                        var kv=rest.Split('=');
                        if(kv.Length==2&&float.TryParse(kv[1],NumberStyles.Float,CultureInfo.InvariantCulture,out float v)){Gfx15Key(kv[0].Trim(),v);for(int i=0;i<90;i++)yield return null;}else ok=false;
                    }
                    else if(word=="look"){
                        var kv=rest.Split('=');
                        if(rest=="now")foreach(var undo in liveLook)undo.Value();
                        else ok=kv.Length==2&&float.TryParse(kv[1],NumberStyles.Float,CultureInfo.InvariantCulture,out float v)&&LiveLook18(kv[0].Trim(),v);
                        for(int i=0;i<60;i++)yield return null;
                    }
                    else if(word=="shot"){for(int i=0;i<30;i++)yield return null;yield return Gfx15Picture(rest);}
                    else if(word=="wait"&&float.TryParse(rest,NumberStyles.Float,CultureInfo.InvariantCulture,out float pause)){double until=Time.realtimeSinceStartupAsDouble+pause;while(Time.realtimeSinceStartupAsDouble<until)yield return null;}
                    else if(word=="speed")yield return Gfx15Measure(rest,60,120);
                    else if(word=="probes")File.WriteAllBytes(Path.Combine(TestFolder,rest+".png"),LiveProbes18());
                    else if(word=="pictures"){
                        var held=new System.Text.StringBuilder();
                        foreach(var m in Resources.LoadAll<Material>("")){
                            held.Append(m.name).Append('\t').Append(m.shader?m.shader.name:"none");
                            foreach(string slot in m.GetTexturePropertyNames()){var t=m.GetTexture(slot);if(t)held.Append('\t').Append(slot).Append('=').Append(t.name);}
                            held.Append('\n');
                        }
                        File.WriteAllText(Path.Combine(TestFolder,"pictures.txt"),held.ToString());
                    }
                    else if(word=="mat"){
                        var part=rest.Split(' ','=',',');ok=false;
                        float N(int i)=>float.Parse(part[i],CultureInfo.InvariantCulture);
                        if(part.Length>2)foreach(var m in Resources.FindObjectsOfTypeAll<Material>())if(m.name.StartsWith(part[0])&&m.HasProperty(part[1])){
                            ok=true;if(part.Length>4)m.SetColor(part[1],new Color(N(2),N(3),N(4)));else m.SetFloat(part[1],N(2));
                        }
                    }
                    else ok=false;
                    said.Append(ok?"ok ":"NOT UNDERSTOOD ").Append(line).Append('\n');
                }
                File.WriteAllText(done,said.ToString());idle=Time.realtimeSinceStartupAsDouble;
            }
            Debug.Log("AMHERST live ended: idle");
        }
        readonly System.Collections.Generic.Dictionary<string,Action> liveLook=new();
        bool LiveLook18(string key,float v){
            void Turn(float was,Action<float> set){if(!liveLook.ContainsKey(key))liveLook[key]=()=>set(was);set(v);}
            if(!rig.Day.profile.TryGet<ColorAdjustments>(out var day)||!rig.Night.profile.TryGet<ColorAdjustments>(out var dark)||
               !rig.Day.profile.TryGet<Vignette>(out var edge)||!rig.Day.profile.TryGet<Bloom>(out var bloom)||!rig.Day.profile.TryGet<Tonemapping>(out var tone))return false;
            switch(key){
                case "woodsgrass":Turn(town.woodsGrass43,x=>town.woodsGrass43=Mathf.Clamp01(x));return true;
                case "floorforms":Turn(town.floorForms43,x=>town.PaintFloor43(Mathf.Clamp01(x),town.floorTone43));return true;
                case "floortone":Turn(town.floorTone43,x=>town.PaintFloor43(town.floorForms43,Mathf.Clamp01(x)));return true;
                // The reflections on wet streets. rough: blur, + more, - less; near: how sharp they stay close to the thing they show.
                case "mirrorrough":Turn(gfx15Mirror.roughnessScale.value,x=>gfx15Mirror.roughnessScale.Override(x));return true;
                case "mirrornear":Turn(gfx15Mirror.contactHardeningScale.value,x=>gfx15Mirror.contactHardeningScale.Override(x));return true;
                case "mirrorthick":Turn(gfx15Mirror.objectThickness.value,x=>gfx15Mirror.objectThickness.Override(x));return true;
                case "mirrorsteps":Turn(gfx15Mirror.maxRaySteps.value,x=>gfx15Mirror.maxRaySteps.Override((int)x));return true;
                case "mirrorfilter":Turn((float)gfx15Mirror.roughnessFilter.value,x=>gfx15Mirror.roughnessFilter.Override((ScreenSpaceReflectionVolumeSettings.RoughReflectionsQuality)(int)x));return true;
                case "mirrorsize":Turn((float)gfx15Mirror.resolution.value,x=>gfx15Mirror.resolution.Override((ScreenSpaceReflectionVolumeSettings.Resolution)(int)x));return true;
                case "mirrorscale":Turn((float)gfx15Mirror.upscalingMethod.value,x=>gfx15Mirror.upscalingMethod.Override((ScreenSpaceReflectionVolumeSettings.UpscalingMethod)(int)x));return true;
                case "mirrorway":Turn((float)gfx15Mirror.marchingMethod.value,x=>gfx15Mirror.marchingMethod.Override((ScreenSpaceReflectionVolumeSettings.MarchingMethod)(int)x));return true;
                case "mirror":Turn(gfx15Mirror.reflectionStrength.value,x=>gfx15Mirror.reflectionStrength.Override(x));return true;
                case "haze":Turn(haze32,x=>haze32=x);return true;
                case "exposure":Turn(day.postExposure.value,x=>day.postExposure.value=x);return true;
                case "contrast":Turn(day.contrast.value,x=>day.contrast.value=x);return true;
                case "saturation":Turn(day.saturation.value,x=>day.saturation.value=x);return true;
                case "nightexposure":Turn(dark.postExposure.value,x=>dark.postExposure.value=x);return true;
                case "nightcontrast":Turn(dark.contrast.value,x=>dark.contrast.value=x);return true;
                case "vignette":Turn(edge.intensity.value,x=>edge.intensity.value=x);return true;
                case "bloom":Turn(bloom.intensity.value,x=>bloom.intensity.value=x);return true;
                case "tone":Turn((float)tone.mode.value,x=>tone.mode.value=(TonemappingMode)(int)x);return true;
                case "night":Turn(rig.Night.enabled?1:0,x=>rig.Night.enabled=x>.5f);return true;
            }
            var field=typeof(LightRig).GetField(key);
            if(field==null||field.FieldType!=typeof(float))return false;
            Turn((float)field.GetValue(rig),x=>field.SetValue(rig,x));return true;
        }
        static byte[] LiveProbes18(){
            const int n=128;
            var probes=FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.InstanceID);
            var sheet=new Texture2D(6*n,n*Mathf.Max(1,probes.Length),TextureFormat.RGBAFloat,false,true);
            sheet.SetPixels(new Color[sheet.width*sheet.height]);
            for(int i=0;i<probes.Length;i++){
                var cube=probes[i].texture as RenderTexture;
                Debug.Log($"AMHERST probe {probes[i].name} size {probes[i].size} picture {(cube?cube.width+" "+cube.graphicsFormat:"none")} decode {probes[i].textureHDRDecodeValues}");
                if(!cube||cube.width!=n)continue;
                var way=cube.descriptor;way.dimension=UnityEngine.Rendering.TextureDimension.Tex2D;way.useMipMap=false;way.autoGenerateMips=false;way.depthBufferBits=0;way.volumeDepth=1;
                var flat=RenderTexture.GetTemporary(way);var old=RenderTexture.active;
                for(int f=0;f<6;f++){
                    Graphics.CopyTexture(cube,f,0,flat,0,0);RenderTexture.active=flat;
                    sheet.ReadPixels(new Rect(0,0,n,n),f*n,i*n,false);
                }
                RenderTexture.active=old;RenderTexture.ReleaseTemporary(flat);
            }
            var px=sheet.GetPixels();var mean=Color.black;
            for(int k=0;k<px.Length;k++){mean+=px[k];px[k]=new Color(px[k].r/(1+px[k].r),px[k].g/(1+px[k].g),px[k].b/(1+px[k].b),1).gamma;}
            Debug.Log($"AMHERST probes mean {mean/Mathf.Max(1,px.Length)}");
            sheet.SetPixels(px);sheet.Apply();var file=sheet.EncodeToPNG();Destroy(sheet);return file;
        }
    }
}
#endif
