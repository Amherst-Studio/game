#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// -woods30Probe (with -amherstTest -detail): dark patches while driving through woods. The road with the most trees along it is
// driven at a fixed speed and picture rate, once for every variant, and the same places are saved as pictures each time.
//   -woodsTry "name:key=v;key=v|..."  the variants; without keys the options stay as the owner has them (keys: Gfx15Key and Woods30Key)
//   -woodsSpeed 20 (m/s)  -woodsRate 30 (pictures a second)  -woodsSize 3840x2160  -woodsWarm 420 (m)  -woodsFrames 60  -woodsHour 13
//   -woodsRoad 0 (which of the best stretches)
// Writes <name>_NNN.png (half size) and <name>.csv: for every picture the fill of Unity's store of bounced light and the mean brightness.
namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // Share of 12 m squares with a tree over 6 m within 30 m of a place, from the atlas of the whole valley.
        internal float Woods30Cover(Vector2 p){
            int x=Mathf.FloorToInt(p.x/12)+72*12,z=Mathf.FloorToInt(p.y/12)+59*12,n=0,all=0;
            for(int j=z-2;j<=z+2;j++)for(int i=x-2;i<=x+2;i++){
                all++;if((uint)i>=218*12||(uint)j>=150*12)continue;
                if((woodland[9+2*(218*(j/12)*144+j%12*12+(i/12)*144+i%12)]&127)*.4f>6)n++;
            }
            return n/(float)all;
        }
    }
    public sealed partial class Homecoming
    {
        static float Woods30Number(string flag,float other)=>float.TryParse(Gfx15Word(flag),NumberStyles.Float,CultureInfo.InvariantCulture,out float v)?v:other;
        List<Vector2> Woods30Road(int which){
            var found=new List<(float cover,int road,int from,List<Vector2> line)>();
            for(int r=0;r<data.roads.Length;r++){
                var p=data.roads[r].points;var even=new List<Vector2>();float carry=0;
                for(int i=1;i<p.Length;i++){
                    float len=Vector2.Distance(p[i-1],p[i]);if(len<.01f)continue;
                    for(;carry<len;carry+=2)even.Add(Vector2.Lerp(p[i-1],p[i],carry/len));
                    carry-=len;
                }
                const int Need=330;                 // 660 m
                if(even.Count<Need)continue;
                var sum=new float[even.Count+1];for(int i=0;i<even.Count;i++)sum[i+1]=sum[i]+(i%6==0?town.Woods30Cover(even[i])*6:0);
                float best=-1;int at=0;
                for(int i=0;i+Need<=even.Count;i+=6){float c=(sum[i+Need]-sum[i])/Need;if(c>best){best=c;at=i;}}
                found.Add((best,r,at,even.GetRange(at,Need)));
            }
            found.Sort((a,b)=>b.cover.CompareTo(a.cover));
            for(int i=0;i<Mathf.Min(8,found.Count);i++){
                var f=found[i];
                Debug.Log(FormattableString.Invariant($"AMHERST woods30 road {i}: '{data.roads[f.road].name}' type {data.roads[f.road].type}, trees {f.cover:F2}, from {f.line[0]} to {f.line[f.line.Count-1]}"));
            }
            return found[which].line;
        }
        bool Woods30Key(string key,float v){
            switch(key){
                case "gires":bounceLight.volumeResolution.Override((int)v);return true;
                case "gicascades":bounceLight.volumeCascadeCount.Override((int)v);return true;
                case "gisize":bounceLight.volumeSize.Override(v);return true;
                case "gidefrag":bounceLight.lightTransportDefragCount.Override((int)v);return true;
                case "gilight":bounceLight.intensity.Override(v);return true;
                case "gimulti":bounceLight.lightTransportMultiBounce.Override(v>.5f);return true;
                case "giwarm":bounceLight.lightTransportWarmupSampleMultiplier.Override((int)v);return true;
                case "gismooth":bounceLight.patchFilteringTemporalSmoothing.Override(v);return true;
                case "gilookup":bounceLight.screenFilteringLookupSampleCount.Override((int)v);return true;
                case "gidenoise":bounceLight.screenFilteringDenoisingPassCount.Override((int)v);return true;
                case "fog":RenderSettings.fog=v>.5f;return true;
                case "sway":Shader.SetGlobalFloat("_TreeSway",v);return true;
            }
            return false;
        }
        // How many of its 65536 patches Unity's Surface Cache holds. Its classes are internal, hence the search by name.
        int Woods30Patches(uint[] read){
            const BindingFlags All=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
            foreach(var part in gfx15Asset.rendererDataList)if(part!=null)foreach(var feature in part.rendererFeatures){
                if(!(feature is SurfaceCacheGIRendererFeature))continue;
                var states=(IDictionary)typeof(SurfaceCacheGIRendererFeature).GetField("_cameraStates",All).GetValue(feature);
                foreach(var state in states.Values){
                    object Of(object o,string name)=>o.GetType().GetProperty(name,All)?.GetValue(o)??o.GetType().GetField(name,All)?.GetValue(o);
                    var ring=Of(Of(state,"Cache"),"RingConfig");
                    ((GraphicsBuffer)Of(ring,"Buffer")).GetData(read);
                    return (int)read[(uint)Of(ring,"OffsetA")];
                }
            }
            return -1;
        }
        IEnumerator Woods30Probe(){
            testing=true;page=0;crash8Scripted=true;mute=true;
            Directory.CreateDirectory(TestFolder);
            // The owner's own options of Dec 27, but the pace of the screen.
            var owner=new Gfx15Options{preset=4,upscaler="nvidia.dlss4",mode=1,aa=3,size=3,gi=2,reflect=1,shadow=3,plants=2,crowd=1,sharp=.45f,trees=3,ao=2,blur=1,sync=0};
            gfx15=owner.Copy();Gfx15Apply();
            var size=(Gfx15Word("-woodsSize")??"3840x2160").Split('x');int wide=int.Parse(size[0]),high=int.Parse(size[1]);
            if(auditTarget==null){auditTarget=TestPicture(wide,high);lens.targetTexture=auditTarget;}
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
            float pace=Woods30Number("-woodsSpeed",20),rate=Woods30Number("-woodsRate",30),warm=Woods30Number("-woodsWarm",420);
            int frames=(int)Woods30Number("-woodsFrames",60);
            Valley.RequestHour(Woods30Number("-woodsHour",13),true);Valley.RequestWeather(0,true);
            var route=Woods30Road((int)Woods30Number("-woodsRoad",0));
            var along=new float[route.Count];for(int i=1;i<along.Length;i++)along[i]=along[i-1]+Vector2.Distance(route[i-1],route[i]);
            var half=new RenderTexture(wide/2,high/2,0,RenderTextureFormat.ARGB32);var tiny=new RenderTexture(160,90,0,RenderTextureFormat.ARGB32);
            var read=new Texture2D(wide/2,high/2,TextureFormat.RGB24,false);var small=new Texture2D(160,90,TextureFormat.RGB24,false);
            var ring=new uint[6];bool first=true;var end=new WaitForEndOfFrame();
            Place(route[0],WorldData.Heading(route[4]-route[0]));
            yield return Stream13Settle(200);
            Debug.Log($"AMHERST woods30 {Gfx15Line()}, running {Gfx15Running()}, ao {gfx15.ao}, sun hour {Valley.Hour:F2}, speed {pace} m/s, {rate} pictures a second");
            foreach(string one in (Gfx15Word("-woodsTry")??"base:").Split('|')){
                int cut=one.IndexOf(':');string name=one.Substring(0,cut);
                gfx15=owner.Copy();bounceLight.intensity.Override(1);RenderSettings.fog=true;Shader.SetGlobalFloat("_TreeSway",1);
                town.testHideTrees=false;sun.shadows=LightShadows.Soft;
                Gfx15Apply();
                var keys=one.Substring(cut+1).Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries).Select(k=>k.Split('=')).Select(k=>(k[0],float.Parse(k[1],CultureInfo.InvariantCulture))).ToList();
                foreach(var (key,v) in keys)if(!"gires gicascades gisize gidefrag gilight gimulti giwarm gismooth gilookup gidenoise fog sway".Split(' ').Contains(key))Gfx15Key(key,v);
                foreach(var (key,v) in keys)Woods30Key(key,v);
                speed=0;Place(route[0],WorldData.Heading(route[4]-route[0]));
                Time.captureDeltaTime=0;
                yield return Stream13Settle(500);            // the store lets go of what was not seen for 240 pictures
                Time.captureDeltaTime=1/rate;
                var csv=new StringBuilder("picture,metres,patches,mean\n");
                int n=0,shot=0,full=0;float s=0;double began=Time.realtimeSinceStartupAsDouble;
                while(shot<frames){
                    s+=pace/rate;if(s>along[along.Length-1]-10)break;
                    var p=Stream13At(route,along,s);var to=Stream13At(route,along,s+7)-p;
                    float face=WorldData.Heading(to);
                    player=p;heading=face;bodyAngle=face;speed=pace;gaze=pitch=0;
                    yield return end;
                    var was=RenderTexture.active;
                    Graphics.Blit(auditTarget,half);Graphics.Blit(half,tiny);
                    RenderTexture.active=tiny;small.ReadPixels(new Rect(0,0,160,90),0,0,false);
                    float mean=0;var dots=small.GetRawTextureData<byte>();for(int i=1;i<dots.Length;i+=3)mean+=dots[i];mean/=dots.Length/3;
                    int patches=Woods30Patches(ring);if(patches>=65536)full++;
                    if(s>=warm){
                        RenderTexture.active=half;read.ReadPixels(new Rect(0,0,wide/2,high/2),0,0,false);
                        File.WriteAllBytes(Path.Combine(TestFolder,FormattableString.Invariant($"{name}_{shot:D3}.png")),read.EncodeToPNG());shot++;
                    }
                    RenderTexture.active=was;
                    csv.AppendLine(FormattableString.Invariant($"{n++},{s:F2},{patches},{mean:F2}"));
                }
                // The first variant also stands still at every sixth place until its light has settled: what the place should look like.
                if(first){
                    first=false;speed=0;
                    for(int k=0;k<shot;k+=6){
                        float at=s-(shot-1-k)*pace/rate;var p=Stream13At(route,along,at);float face=WorldData.Heading(Stream13At(route,along,at+7)-p);
                        for(int i=0;i<300;i++){player=p;heading=face;bodyAngle=face;speed=0;gaze=pitch=0;yield return end;}
                        var was=RenderTexture.active;Graphics.Blit(auditTarget,half);RenderTexture.active=half;read.ReadPixels(new Rect(0,0,wide/2,high/2),0,0,false);RenderTexture.active=was;
                        File.WriteAllBytes(Path.Combine(TestFolder,FormattableString.Invariant($"still_{k:D3}.png")),read.EncodeToPNG());
                        csv.AppendLine(FormattableString.Invariant($"still{k},{at:F2},{Woods30Patches(ring)},0"));
                    }
                }
                File.WriteAllText(Path.Combine(TestFolder,name+".csv"),csv.ToString());
                Debug.Log(FormattableString.Invariant($"AMHERST woods30 {name}: {n} pictures, {shot} saved, store full in {full}, running {Gfx15Running()}, gi {bounceLight.enabled.value} {bounceLight.volumeResolution.value} {bounceLight.volumeCascadeCount.value} {bounceLight.volumeSize.value}, {(Time.realtimeSinceStartupAsDouble-began)*1000/Mathf.Max(1,n):F1} ms a picture"));
            }
            speed=0;Time.captureDeltaTime=0;
            Debug.Log("AMHERST woods30 probe done");
        }
    }
}
#endif
