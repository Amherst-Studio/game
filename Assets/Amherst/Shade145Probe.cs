#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // -amherstTest -detail -gfx High -shade145Probe. Coordinates start at the top left of the PNG.
        IEnumerator Shade145Probe(){
            Require(!Valley.Headless,"shade145 needs graphics");
            string dir=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrWhiteSpace(dir))dir=TestFolder;
            Directory.CreateDirectory(dir);
            var old=auditTarget;
            var target=TestPicture(1280,720);
            lens.targetTexture=auditTarget=target;
            mute=true;
            Valley.RequestWeather(0,true);
            Valley.RequestHour(13,true);
            var end=new WaitForEndOfFrame();
            var westSun=new Vector3[2];
            var streetSun=new Vector3[2];
            var brickSun=new RectInt(90,390,24,12);
            var brickShadow=new RectInt(90,432,24,12);

            static float Y(Vector3 c)=>Vector3.Dot(c,new Vector3(.2126f,.7152f,.0722f));
            static Vector3 Mean(Texture2D image,RectInt area){
                var rgb=Vector3.zero;
                foreach(var p in area.allPositionsWithin){
                    Color c=image.GetPixel(p.x,719-p.y).linear;
                    rgb+=new Vector3(c.r,c.g,c.b);
                }
                return rgb/(area.width*area.height);
            }
            static void Mark(Texture2D image,RectInt box,Color ink){
                for(int x=box.xMin-1;x<=box.xMax;x++){
                    image.SetPixel(x,720-box.yMin,ink);
                    image.SetPixel(x,719-box.yMax,ink);
                }
                for(int y=box.yMin;y<box.yMax;y++){
                    image.SetPixel(box.xMin-1,719-y,ink);
                    image.SetPixel(box.xMax,719-y,ink);
                }
            }
            IEnumerator Pair(string name,RectInt shade,RectInt sunBox,string reference){
                Require(shade145Grade!=null,"shade145 missing day grade");
                bool protectedView=name=="sunset"||name=="night"||name=="diner";
                Require(shade145Grade.active!=protectedView,"shade145 wrong grade state "+name);
                for(int i=0;i<2;i++){
                    // Compare consecutive settled frames through the same camera and GI history.
                    shade145Grade.shadows.overrideState=i==1;
                    yield return null;
                    yield return end;
                    var image=CaptureView();
                    try{
                        string tag=name+(i==0?"-before":"-after");
                        var dark=Mean(image,shade);
                        var light=sunBox.width==0?Vector3.zero:Mean(image,sunBox);
                        if(name=="west"){
                            westSun[i]=Mean(image,brickSun);
                            var shadow=Mean(image,brickShadow);
                            Debug.Log($"SHADE145 {tag} same brick shade={shadow:F5} sun={westSun[i]:F5} Yratio={Y(shadow)/Mathf.Max(1e-6f,Y(westSun[i])):F4}");
                            Mark(image,brickShadow,Color.cyan);
                            Mark(image,brickSun,Color.yellow);
                        }
                        if(name=="street")streetSun[i]=light;
                        // Neither close-up has a sunlit wall. After dusk use the identical noon sidewalk.
                        var lit=sunBox.width==0?westSun[i]:name=="night"||name=="sunset"?streetSun[i]:light;
                        Require(Y(lit)>0&&Y(dark)>0,"shade145 empty sample "+tag);
                        Mark(image,shade,Color.cyan);
                        if(sunBox.width>0)Mark(image,sunBox,Color.yellow);
                        File.WriteAllBytes(Path.Combine(dir,"shade145-"+tag+".png"),image.EncodeToPNG());
                        Debug.Log($"SHADE145 {tag} linear shade={dark:F5} sun={lit:F5} Yratio={Y(dark)/Y(lit):F4} ref={reference} localYellow={light:F5} GI={bounceLight.intensity.value} grade={(i==1&&shade145Grade.active?shade145Grade.shadows.value:new Vector4(1,1,1,0)):F3}");
                    }finally{Destroy(image);}
                }
            }
            IEnumerator Frame(string name,Vector2 eye,Vector2 aim,float height,RectInt shade,RectInt lit,string reference){
                var direction=(aim-eye).normalized;
                Teleport(eye-direction*5,Mathf.Atan2(direction.x,-direction.y));
                page=0;
                HoldCamera(data.World(eye,1.62f),data.World(aim,height),51);
                int quiet=0;
                double limit=Time.realtimeSinceStartupAsDouble+40;
                while(quiet<48&&Time.realtimeSinceStartupAsDouble<limit){
                    yield return null;
                    bool ready=town.Queued==0&&town.Resident(WorldData.Cell(aim));
                    quiet=ready?quiet+1:0;
                }
                Require(quiet==48,"shade145 page timeout "+name);
                yield return Pair(name,shade,lit,reference);
                ReleaseCamera();
            }
            try{
                var wall=new RectInt(960,260,96,72);
                yield return Frame("west",new(-341.6f,1024),new(-337.18f,1021.1f),1.6f,wall,new(410,656,96,52),"foreground block");
                yield return Frame("main",new(137,1600),new(133.65f,1599.24f),1.43f,new(384,340,96,72),default,"west brick control");
                yield return Frame("brick",new(-265.9f,1121.25f),new(-263.3f,1121.45f),1.38f,wall,default,"west brick control");
                var campus=new Vector2(-1155,83);
                Place(campus,0);
                yield return Stream13Settle(35);
                var lawn=town.Plants153Site(campus,true);
                yield return Frame("tree",lawn+new Vector2(2.2f,4.6f),lawn+new Vector2(-.8f,.6f),.12f,new(495,465,64,36),new(495,355,64,24),"grass");
                var median=new Vector2(-783.58f,495.77f);
                Place(median,0);
                var road=town.Street(median);
                var way=WorldData.Direction(road.heading);
                var curb=road.point+new Vector2(-way.y,way.x)*road.width;
                var eye=curb-way*3.8f+new Vector2(-way.y,way.x)*.72f;
                var edge=new RectInt(932,405,13,26);
                var walk=new RectInt(1000,405,64,26);
                yield return Frame("street",eye,curb,.08f,edge,walk,"sidewalk");
                Valley.RequestHour(17.6f,true);
                yield return Frame("sunset",eye,curb,.08f,edge,walk,"noon sidewalk");
                Valley.RequestHour(22.5f,true);
                yield return Frame("night",eye,curb,.08f,edge,walk,"noon sidewalk");
                Valley.RequestHour(13,true);
                yield return null;
                var rooms=Rooms19Host.Live;
                Require(rooms!=null,"shade145 rooms host");
                yield return rooms.CoopEnter();
                Require(Rooms19Inside,"shade145 diner entry");
                for(int frame=0;frame<30;frame++)yield return null;
                yield return Pair("diner",new(520,402,26,16),new(485,330,24,9),"white floor tile");
                Debug.Log("PROBE PASS shade145 eight pairs");
            }finally{
                if(shade145Grade)shade145Grade.shadows.overrideState=true;
                ReleaseCamera();
                lens.targetTexture=auditTarget=old;
                target.Release();
                Destroy(target);
            }
        }
    }
}
#endif
