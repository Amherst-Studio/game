#if AMHERST_TESTS
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;

// A test game that stays open and takes orders, so that a light value is judged in seconds, without a build or a start.
//   -amherstTest -detail -live18 <folder>
// It waits for <folder>/go.txt, does its lines in order, deletes the file and writes done.txt:
//   views <file.csv>      the views to use (the rows of a shot list)
//   view <name>           stand there
//   hour 17   weather 2
//   set <key>=<value>     any key of Gfx15Key; @name=value for a number of the look
//   shot <name>           a picture in the test folder
//   wait <seconds>        lets the game run on, for pictures of the streets that are made one after another
//   speed <name>          frame times of 120 frames, in the log
//   probes <name>         what the reflection probes hold: one row of six faces for each probe, as a picture
//   leaf <smoothness>     shine of the leaves of the street trees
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
                    else if(word=="shot"){for(int i=0;i<30;i++)yield return null;yield return Gfx15Picture(rest);}
                    else if(word=="wait"&&float.TryParse(rest,NumberStyles.Float,CultureInfo.InvariantCulture,out float pause)){double until=Time.realtimeSinceStartupAsDouble+pause;while(Time.realtimeSinceStartupAsDouble<until)yield return null;}
                    else if(word=="speed")yield return Gfx15Measure(rest,60,120);
                    else if(word=="probes")File.WriteAllBytes(Path.Combine(TestFolder,rest+".png"),LiveProbes18());
                    else if(word=="leaf"&&float.TryParse(rest,NumberStyles.Float,CultureInfo.InvariantCulture,out float shine)){
                        foreach(var m in Resources.FindObjectsOfTypeAll<Material>())if(m.name.StartsWith("Leaves")&&m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",shine);
                    }
                    else ok=false;
                    said.Append(ok?"ok ":"NOT UNDERSTOOD ").Append(line).Append('\n');
                }
                File.WriteAllText(done,said.ToString());idle=Time.realtimeSinceStartupAsDouble;
            }
            Debug.Log("AMHERST live ended: idle");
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
