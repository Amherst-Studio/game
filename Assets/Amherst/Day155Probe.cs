#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool day155Passed;

        // -amherstTest -detail -gfx High -day155Probe. Left card is open, right is flagged.
        IEnumerator Day155Probe(){
            Require(!Valley.Headless,"day155 needs graphics");
            string dir=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrWhiteSpace(dir))dir=TestFolder;
            Directory.CreateDirectory(dir);
            var old=auditTarget;
            var oldLens=lens.targetTexture;
            bool post=lensData.renderPostProcessing,oldMute=mute;
            var target=TestPicture(1280,720);
            var raw=new Texture2D(1280,720,TextureFormat.RGBAHalf,false,true);
            var end=new WaitForEndOfFrame();
            var gray=Valley.NewMaterial("Lit");
            gray.SetColor("_BaseColor",new Color(.18f,.18f,.18f).gamma);
            gray.SetFloat("_Smoothness",0);
            gray.SetFloat("_Metallic",0);
            Transform Card(string name,ShadowCastingMode mode){
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name=name;
                go.GetComponent<Collider>().enabled=false;
                var view=go.GetComponent<MeshRenderer>();
                view.sharedMaterial=gray;
                view.shadowCastingMode=mode;
                go.transform.localScale=new Vector3(.24f,.006f,.24f);
                return go.transform;
            }
            var open=Card("Open gray",ShadowCastingMode.Off);
            var shade=Card("Shaded gray",ShadowCastingMode.Off);
            var flag=Card("Sun flag",ShadowCastingMode.ShadowsOnly);
            flag.localScale=new Vector3(.42f,.01f,.42f);
            static float Y(Vector3 c)=>Vector3.Dot(c,new Vector3(.2126f,.7152f,.0722f));
            void Read(Texture2D image,bool scene,string label,string site){
                // Sample in PNG coordinates. Only the display copy needs sRGB decoding.
                Vector3 Mean(int x,int y,int r){
                    Vector3 sum=default;
                    for(int j=y-r;j<y+r;j++)for(int i=x-r;i<x+r;i++){
                        var c=image.GetPixel(i,719-j);
                        if(!scene)c=c.linear;
                        sum+=new Vector3(c.r,c.g,c.b);
                    }
                    return sum/(4*r*r);
                }
                var a=Mean(240,600,6);
                var b=Mean(1040,600,6);
                string samples="";
                if(site=="shoulder")
                    samples=$" asphalt={Mean(340,570,24):F5} shoulder={Mean(570,610,12):F5} white={Mean(134,608,6):F5}";
                if(site=="brick")
                    samples=$" brickSun={Mean(102,396,6):F5} brickShade={Mean(102,438,6):F5}";
                if(site=="curb")
                    samples=$" curb={Mean(938,418,6):F5} walk={Mean(1032,418,10):F5}";
                Debug.Log($"DAY155 {site} {label} hour={Valley.Hour:F2} weather={weather} {(scene?"scene":"screen")} linear sun={a:F5} shade={b:F5} ratio={Y(a)/Mathf.Max(1e-6f,Y(b)):F3} fog={Valley.FogDensity:F6}{samples}");
                if(site=="shoulder")
                    Require(Y(a)>Y(b)&&Y(b)>0,"day155 check the open road cards");
            }
            IEnumerator View(string site,Vector2 eye,Vector2 aim,float height,bool save=true,bool car=false){
                var way=(aim-eye).normalized;
                Teleport(car?aim:eye-way*5,car?town.Street(aim).heading:Mathf.Atan2(way.x,-way.y));
                page=0;
                HoldCamera(data.World(eye,1.62f),data.World(aim,height),51);
                int quiet=0;
                double limit=Time.realtimeSinceStartupAsDouble+45;
                while(quiet<32&&Time.realtimeSinceStartupAsDouble<limit){
                    yield return null;
                    quiet=town.Queued==0&&town.Resident(WorldData.Cell(aim))?quiet+1:0;
                }
                Require(quiet==32,"day155 streaming "+site);
                open.position=lens.ScreenToWorldPoint(new Vector3(240,120,1.35f));
                shade.position=lens.ScreenToWorldPoint(new Vector3(1040,120,1.35f));
                flag.position=shade.position+Valley.SunDir*.8f;
                for(int pass=0;pass<2;pass++){
                    day155Reference=pass==0;
                    string label=pass==0?"before":"after";
                    lensData.renderPostProcessing=false;
                    for(int i=0;i<12;i++)yield return null;
                    yield return end;
                    var active=RenderTexture.active;
                    var copy=RenderTexture.GetTemporary(1280,720,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
                    try{
                        Graphics.Blit(target,copy);
                        RenderTexture.active=copy;
                        raw.ReadPixels(new Rect(0,0,1280,720),0,0,false);
                        Read(raw,true,label,site);
                    }finally{RenderTexture.active=active;RenderTexture.ReleaseTemporary(copy);}
                    lensData.renderPostProcessing=true;
                    yield return null;
                    yield return end;
                    var image=CaptureView();
                    try{
                        Read(image,false,label,site);
                        if(save&&pass==1)File.WriteAllBytes(Path.Combine(dir,"day155-"+site+".png"),image.EncodeToPNG());
                    }finally{Destroy(image);}
                }
                ReleaseCamera();
            }
            try{
                lens.targetTexture=auditTarget=target;
                mute=true;
                Valley.RequestWeather(0,true);
                Valley.RequestHour(13,true);
                // Reproduce the surveyed view132 edge for fixed asphalt, dust and paint samples.
                var at=new Vector2(83,-2145);
                Place(at,0);
                var road=town.Street(at);
                var along=WorldData.Direction(road.heading);
                var side=new Vector2(-along.y,along.x);
                if(Vector2.Dot(side,at-road.point)<0)side=-side;
                var eye=at-along*3-side*.85f;
                yield return View("shoulder",eye,at,.03f,false);
                Valley.RequestHour(SolarNoon,true);
                yield return View("road",road.point-along*4,road.point+along*28,1);
                yield return View("car",road.point-along*5+side*3,road.point,.8f,true,true);
                var lawn=new Vector2(-175.45f,2184.03f);
                yield return View("lawn",lawn+new Vector2(2.2f,4.6f),lawn+new Vector2(-.8f,.6f),.12f);
                yield return View("brick",new(-341.6f,1024),new(-337.18f,1021.1f),1.6f);
                yield return View("beach",new(-175.5f,-2915),new(-179,-2921),.04f);
                var median=new Vector2(-783.58f,495.77f);
                Place(median,0);
                road=town.Street(median);
                along=WorldData.Direction(road.heading);
                side=new Vector2(-along.y,along.x);
                var curb=road.point+side*road.width;
                yield return View("street",curb-along*5+side*.72f,curb+along*6,1);
                foreach(var state in new[]{(6.95f,0),(13f,0),(17.6f,0),(22.5f,0),(13f,2),(13f,1)}){
                    Valley.RequestWeather(state.Item2,true);
                    Valley.RequestHour(state.Item1,true);
                    yield return View("curb",curb-along*3.8f+side*.72f,curb,.08f,false);
                }
                day155Passed=true;
                Debug.Log("PROBE PASS day155 six views");
            }finally{
                day155Reference=false;
                ReleaseCamera();
                mute=oldMute;
                lensData.renderPostProcessing=post;
                lens.targetTexture=oldLens;
                auditTarget=old;
                Destroy(open.gameObject);Destroy(shade.gameObject);Destroy(flag.gameObject);
                Destroy(gray);Destroy(raw);target.Release();Destroy(target);
            }
        }
    }
}
#endif
