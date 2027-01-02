#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool gloss151Passed;
        bool glare173Subtract;

        static float Glare173Y(Texture2D image,int x,int y){
            var c=image.GetPixel(x,y).linear;
            return .2126f*c.r+.7152f*c.g+.0722f*c.b;
        }

        static float Glare173Grain(Texture2D image){
            double sum=0;
            int cx=image.width/2,cy=image.height/2;
            for(int y=cy-24;y<cy+24;y++)for(int x=cx-24;x<cx+24;x++){
                float a=Glare173Y(image,x,y);
                sum+=Mathf.Abs(a-Glare173Y(image,x+1,y))+Mathf.Abs(a-Glare173Y(image,x,y+1));
            }
            return (float)(sum/(48*48*2));
        }

        IEnumerator Glare173Window(string folder){
            var center=new Vector2(-261.29f,1119.17f);
            Valley.RequestHour(12,true);
            Teleport(center,0);
            for(int i=0;i<360;i++){
                yield return null;
                if(i>80&&town.FrontFind22(FrontKind22.Shop,center,out _))break;
            }
            Require(town.FrontFind22(FrontKind22.Shop,center,out var shop),"glare254 missing shop window");
            // The hours sign is centered on the glass. Sample above the sign.
            var pane=shop.at-shop.face*.025f+Vector3.up*.31f;
            HoldCamera(pane+shop.face*3,pane,32);
            CutHistory();
            var mode=gfx15Mirror.mode.value;
            try{
                yield return Course18Draw(48);
                var image=CaptureView();
                float grain;
                try{
                    File.WriteAllBytes(Path.Combine(folder,"window-3m.png"),image.EncodeToPNG());
                    grain=Glare173Grain(image);
                }finally{Destroy(image);}
                gfx15Mirror.mode.Override(UnityEngine.Rendering.Universal.ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled);
                CutHistory();
                yield return Course18Draw(48);
                image=CaptureView();
                try{
                    Debug.Log($"GLARE173 window 3m mean neighbor delta linear Y={grain:F6} SSR={mode} off={Glare173Grain(image):F6} AA={lensData.antialiasing} MSAA={auditTarget.antiAliasing}");
                }finally{Destroy(image);}
            }finally{gfx15Mirror.mode.Override(mode);ReleaseCamera();}
        }

        // Two RGB24 captures can differ by one sRGB code each near black.
        const float Glare254Floor=2f/(255*12.92f);

        float Glare173LensDelta(Vector3 lamp,Texture2D lit,Texture2D dark){
            var center=lens.WorldToScreenPoint(lamp);
            var edge=lens.WorldToScreenPoint(lamp+lens.transform.right*(lampHeadSize.x*.65f));
            int radius=Mathf.Max(2,Mathf.CeilToInt(Vector3.Distance(center,edge)));
            int x=Mathf.RoundToInt(center.x),y=Mathf.RoundToInt(center.y);
            Require(center.z>0&&x>=radius&&x+radius<lit.width&&y>=radius&&y+radius<lit.height,
                "glare173 headlamp lens outside the capture");
            float peak=0;
            for(int j=y-radius;j<=y+radius;j++)for(int i=x-radius;i<=x+radius;i++)
                peak=Mathf.Max(peak,Glare173Y(lit,i,j)-Glare173Y(dark,i,j));
            return peak;
        }

        IEnumerator Glare173Headlights(string folder,List<Neighborhood.PassingCar> feed,Vector2 street){
            Valley.RequestHour(22.5f,true);
            feed.Clear();
            var turn=data.Orientation(street,Heading(crash8Along));
            var pose=Matrix4x4.TRS(data.World(street,.012f),turn,Vector3.one);
            feed.Add(new Neighborhood.PassingCar{type=Cars18.Sedan,paint=5,parked=true,pose=pose});
            var lamp=pose.MultiplyPoint3x4(lampFleetHead[Cars18.Sedan]);
            bool processing=lensData.renderPostProcessing;
            for(int view=0;view<4;view++){
                bool raw=view==0;
                int i=Mathf.Max(0,view-1);
                string name=raw?"head-6m-no-post":i==0?"head-6m":i==1?"head-25m":"head-60deg";
                var dir=turn*Quaternion.Euler(0,i==2?60:0,0)*Vector3.forward;
                HoldCamera(lamp+dir*(i==1?25:6),lamp,i==1?8:32);
                lensData.renderPostProcessing=processing&&!raw;
                CutHistory();
                yield return Course18Draw(48);
                var lit=CaptureView();
                try{
                    File.WriteAllBytes(Path.Combine(folder,name+".png"),lit.EncodeToPNG());
                    glare173Subtract=true;
                    CutHistory();
                    yield return Course18Draw(48);
                    var dark=CaptureView();
                    Texture2D repeat=null;
                    try{
                        if(i==0){
                            CutHistory();
                            yield return Course18Draw(48);
                            repeat=CaptureView();
                        }
                        File.WriteAllBytes(Path.Combine(folder,name+"-off.png"),dark.EncodeToPNG());
                        float signal=Glare173LensDelta(lamp,lit,dark);
                        float drift=repeat?Glare173LensDelta(lamp,repeat,dark):0;
                        Debug.Log($"GLARE173 {name} native lens peak linear Y delta={signal:F6} off/off={drift:F6}");
                        if(raw)Require(signal>drift+Glare254Floor,"glare173 native headlamp lens did not brighten");
                    }finally{Destroy(repeat);Destroy(dark);}
                }finally{lensData.renderPostProcessing=processing;glare173Subtract=false;Destroy(lit);ReleaseCamera();}
            }
        }

        // Sample the sedan in body space so each view measures the same patches.
        void Gloss151Meter(Texture2D image,string shot,Matrix4x4 pose,int radius){
            void Patch(string part,Vector3 at){
                var q=lens.WorldToScreenPoint(pose.MultiplyPoint3x4(at));
                Require(q.z>0&&q.x>=radius&&q.y>=radius&&q.x<image.width-radius&&q.y<image.height-radius,
                    "gloss151 off screen "+shot+" "+part);
                Vector3 sum=default,peak=default;
                float high=-1,low=1;
                double total=0,squares=0;
                for(int y=-radius;y<=radius;y++)for(int x=-radius;x<=radius;x++){
                    var c=image.GetPixel((int)q.x+x,(int)q.y+y).linear;
                    var rgb=new Vector3(c.r,c.g,c.b);
                    sum+=rgb;
                    float light=Vector3.Dot(rgb,new Vector3(.2126f,.7152f,.0722f));
                    low=Mathf.Min(low,light);
                    total+=light;squares+=(double)light*light;
                    if(light>high){peak=rgb;high=light;}
                }
                int side=2*radius+1;
                if(shot=="white"&&part=="hood"){
                    double mean=total/(side*side);
                    double sigma=System.Math.Sqrt(System.Math.Max(0,squares/(side*side)-mean*mean));
                    Debug.Log($"GLOSS152 white hood linear Y min={low:F5} mean={mean:F5} max={high:F5} sigma={sigma:F5}");
                }
                Debug.Log($"GLOSS151 {shot} {part} linear RGB mean={sum/(side*side):F5} brightest={peak:F5}");
            }
            Patch("hood",new(-.22f,.93f,1.4f));
            if(shot=="white"){
                Patch("hood-left",new(-.48f,.91f,1.4f));
                Patch("hood-right",new(.48f,.91f,1.4f));
                Patch("hood-front",new(0,.85f,1.75f));
            }
            Patch("door",new(-.78f,.66f,.35f));
            Patch("window",new(-.62f,1.16f,.36f));
            Patch("tire",new(-.795f,.545f,1.417f));
        }

        // Keep the camera on the open side of a building shadow.
        Vector2 Gloss151Shade(Vector2 center,out float bearing){
            bearing=0;
            for(int j=0;j<40;j++){
                var road=town.Street(center+Direction(j*2.4f)*(4+j*1.6f));
                var across=Direction(road.heading+Mathf.PI*.5f);
                for(int sign=-1;sign<=1;sign+=2){
                    var p=road.point+across*(sign*Mathf.Max(0,road.width-1.2f));
                    if(town.Blocked(p,1))continue;
                    float yaw=road.heading+(sign<0?Mathf.PI:0);
                    var turn=data.Orientation(p,yaw);
                    var origin=data.World(p,1);
                    if(town.Guns27Built(origin,Valley.SunDir,0,22)>=22||
                        town.Guns27Built(origin+turn*Vector3.forward*1.4f,Valley.SunDir,0,22)>=22)continue;
                    var view=turn*new Vector3(-4.4f,1.3f,5.2f);
                    if(town.Guns27Built(origin,view.normalized,0,view.magnitude)<view.magnitude)continue;
                    bearing=yaw;
                    return p;
                }
            }
            Require(false,"gloss151 missing building shadow");
            return center;
        }

        // Check actual visible seats against the replacement feed, including the distant mesh.
        bool Gloss152SeatsCovered(){
            bool Body(Vector3 origin){
                foreach(var c in town.passing)
                    if((c.pose.GetPosition()-origin).sqrMagnitude<=1)return true;
                return false;
            }
            if(!walking&&driver&&driver.gameObject.activeInHierarchy&&Driver191Visible(activePerson?.person?.skin)&&!Body(car.position)){
                var sport=touring?coupe:concept;
                if(!sport||!sport.gameObject.activeInHierarchy||(sport.position-car.position).sqrMagnitude>1)return false;
            }
            foreach(var g in figures23)
                if(g!=null&&Driver191Visible(g.rig.person.skin)&&!Body(g.root.position))return false;
            foreach(var s in stills23)
                if(s!=null&&Driver191Visible(s.renderer)&&!Body(s.paint165Origin))return false;
            return true;
        }

        IEnumerator Gloss151Probe(){
            Require(!Valley.Headless,"gloss151 needs graphics");
            testing=mute=trafficNone=crash8Scripted=true;
            page=0;Navigate(-1);missions13?.Still(1e6f);
            yield return Settle(10);
            Require(ProbeRoad(),"gloss151 road");
            Crash8Straight();
            var street=Crash8At(48,0);
            var center=new Vector2(-389.5f,1568);
            var folder=Path.Combine(TestFolder,"gloss151");
            Directory.CreateDirectory(folder);
            var previous=auditTarget;
            var target=TestPicture(2560,1440);
            var names=new[]{"red","white","dark-metallic","shade","sunset","lamp","rain","grazing","pair-25m","glass"};
            var feed=new List<Neighborhood.PassingCar>(2);
            try{
                lens.targetTexture=auditTarget=target;
                town.car10Feed=feed;
                for(int i=0;i<names.Length;i++){
                    feed.Clear();
                    bool city=i==3||i==5,pair=i==8,side=i==7;
                    float bearing=Heading(crash8Along);
                    var p=street;
                    if(i==0||city||i==4||i==6){
                        Place(city?center+Vector2.right*24:Crash8At(22,0),bearing);
                        ParkPhysics();page=0;
                    }
                    Valley.RequestWeather(i==6?2:0,true);
                    Valley.RequestHour(i==4?18f:i==5?22.5f:12,true);
                    yield return Settle(25);
                    if(i==3)p=Gloss151Shade(center,out bearing);
                    if(i==5){
                        var lamp=Night148Nearest(center,0,90);
                        Require(lamp!=null,"gloss151 missing street lamp");
                        var pole=Night148Map(lamp.lens);
                        var road=town.Street(pole);
                        p=Vector2.MoveTowards(pole,road.point,1.8f);
                        bearing=road.heading;
                    }
                    if(i==6)Require(Valley.Wet>.5f,"gloss151 missing rain");
                    var origin=data.World(p,.012f);
                    var turn=data.Orientation(p,bearing);
                    var aim=side?new Vector3(-.55f,.89f,.48f):new Vector3(0,.77f,0);
                    var eye=side?new Vector3(-2.18f,1.47f,3.92f):new Vector3(-4.4f,2.3f,5.2f);
                    if(i==9){
                        aim=new Vector3(-.45f,1.14f,.24f);
                        eye=new Vector3(-2.55f,1.42f,1.14f);
                    }
                    if(pair)eye=aim+new Vector3(-.32f,.078f,1).normalized*25;
                    for(int j=0;j<(pair?2:1);j++){
                        var at=origin+turn*Vector3.right*(pair?j*3.6f-1.8f:0);
                        feed.Add(new Neighborhood.PassingCar{type=Cars18.Sedan,paint=i==1?0:i==2?11:5,
                            parked=j==0,pose=Matrix4x4.TRS(at,turn,Vector3.one)});
                    }
                    HoldCamera(origin+turn*eye,origin+turn*aim,pair?14:side?39:34);
                    CutHistory();
                    double until=Time.realtimeSinceStartupAsDouble+40;
                    while(town.Queued>0&&Time.realtimeSinceStartupAsDouble<until)yield return null;
                    Require(town.Queued==0,"gloss151 streaming timeout "+names[i]);
                    yield return Course18Draw(48);
                    // Measure settled frames before readback and PNG encoding.
                    Gfx15Clear();
                    for(int frame=0;frame<60;frame++){
                        if(Application.isBatchMode)lens.Render();
                        yield return null;
                        Gfx15Sample();
                    }
                    string level=gfx15On?Gfx15Presets[gfx15.preset]:"unknown";
                    Debug.Log($"GLOSS151 {names[i]} 2560x1440 {level} GPU median={Gfx15At(gfx15Gpu,.5f):F3} ms samples={gfx15Gpu.Count}");
                    yield return Course18Draw(1);
                    Require(Gloss152SeatsCovered(),"gloss152 seated driver without a car within 1 m in "+names[i]);
                    var image=CaptureView();
                    try{
                        File.WriteAllBytes(Path.Combine(folder,names[i]+".png"),image.EncodeToPNG());
                        for(int j=0;i!=9&&j<feed.Count;j++)
                            Gloss151Meter(image,pair?j==0?"parked":"traffic":names[i],feed[j].pose,pair?1:4);
                    }finally{Destroy(image);}
                    ReleaseCamera();
                }
                yield return Glare173Headlights(folder,feed,street);
                yield return Glare173Window(folder);
                gloss151Passed=true;
                Debug.Log("GLOSS151 PASS pictures "+folder);
            }finally{
                ReleaseCamera();town.car10Feed=null;
                lens.targetTexture=auditTarget=previous;
                target.Release();Destroy(target);
            }
        }
    }
}
#endif
