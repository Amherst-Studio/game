#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Use live poles so a map revision cannot leave the meter over an empty sidewalk.
        static Vector2 Night148Map(Vector3 p)=>new Vector2(p.x,-p.z);
        NightRig.Lamp Night148Nearest(Vector2 p,float min,float max){
            NightRig.Lamp best=null;
            foreach(var cell in nightRig.lamps)foreach(var lamp in cell.Value){
                float d=(Night148Map(lamp.ground)-p).sqrMagnitude;
                if(d<min*min||d>=max*max)continue;
                best=lamp;max=Mathf.Sqrt(d);
            }
            return best;
        }

        Vector2 Night148Woods(Vector2 pond){
            int most=-1;
            var at=pond;
            for(int r=0;r<18;r++)for(int k=0;k<16;k++){
                var p=pond+Direction(k*Mathf.PI/8)*r*9;
                if(!Echo17Ground(p)||!Echo17Lonely(p)||!Echo17Ground(p-Vector2.right*3))continue;
                int count=0;
                for(int i=0;i<16;i++)if(Echo17Trees(p+Direction(i*Mathf.PI/8)*16))count++;
                if(count>most){most=count;at=p;}
            }
            Require(most>0,"night148 missing pond woods");
            return at;
        }

        bool Night148Traffic(){
            foreach(var car in traffic){
                var p=lens.WorldToViewportPoint(data.World(car.lane,.8f));
                if(p.z>3&&p.z<55&&p.x>.05f&&p.x<.95f&&p.y>0&&p.y<1&&
                    Vector2.Dot(car.forward,Night148Map(lens.transform.position)-car.lane)>0)return true;
            }
            return false;
        }

        void Night148Meter(Texture2D image,string name,Vector2 forward){
            var chest=Guns27Chest(player,PlayerSize)-Vector3.up*.13f;
            var torso=lens.WorldToScreenPoint(chest);
            bool Mean(Vector3 at,out Vector3 mean,bool clothes=false){
                mean=default;
                var q=lens.WorldToScreenPoint(at);
                if(q.z<1||q.z>40||q.x<5||q.x>1274||q.y<5||q.y>714)return false;
                if(!clothes&&Mathf.Abs(q.x-torso.x)<65&&Mathf.Abs(q.y-torso.y)<200)return false;
                for(int y=-4;y<=4;y++)for(int x=-4;x<=4;x++){
                    var c=image.GetPixel((int)q.x+x,(int)q.y+y).linear;
                    mean+=new Vector3(c.r,c.g,c.b);
                }
                mean/=81;
                return true;
            }
            string Read(Vector3 p,bool fabric=false)=>Mean(p,out var c,fabric)?c.ToString("F5"):"n/a";
            Vector3 Ground(Vector2 map)=>data.World(map,town.WalkLift(map));
            float peak=-1;
            string pool="n/a",edge="n/a",open="n/a";
            foreach(var cell in nightRig.lamps)foreach(var lamp in cell.Value){
                if(lamp.lit<.9f)continue;
                var center=Night148Map(lamp.ground);
                if(!Mean(Ground(center),out var rgb))continue;
                float y=Vector3.Dot(rgb,new Vector3(.2126f,.7152f,.0722f));
                if(y<=peak)continue;
                peak=y;pool=rgb.ToString("F5");
                edge=Read(Ground(center+9*forward));
                if(edge=="n/a")edge=Read(Ground(center-9*forward));
            }
            // An unlit patch must be outside every lamp's range.
            var eye=Night148Map(lens.transform.position);
            for(int m=8;m<=36;m+=2){
                var p=eye+forward*m;
                if(Echo17Trees(p)||!Echo17Ground(p)||Night148Nearest(p,0,44)!=null)continue;
                open=Read(Ground(p));
                if(open!="n/a")break;
            }
            Debug.Log($"NIGHT148 {name} hour={Valley.Hour:F2} weather={weather} linear RGB pool={pool} ground9m={edge} open={open} clothes={Read(chest,true)} GI={bounceLight.intensity.value} moon={sun.intensity:F4}");
        }

        IEnumerator Night148Probe(){
            Require(!Valley.Headless&&nightRig!=null,"night148 needs graphics and street lights");
            string dir=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrWhiteSpace(dir))dir=TestFolder;
            Directory.CreateDirectory(dir);
            var old=auditTarget;
            var target=TestPicture(1280,720);
            var end=new WaitForEndOfFrame();
            var downtown=new Vector2(-389.5f,1568);
            var yard=Factions28Centre(0);
            var across=Factions28Across(0);
            var names=new[]{"pool","between","crossing","porches","field","woods","yard","rain"};
            IEnumerator Ready(){
                int quiet=0;
                double limit=Time.realtimeSinceStartupAsDouble+45;
                while(quiet<48&&Time.realtimeSinceStartupAsDouble<limit){
                    yield return null;
                    quiet=town.Queued==0?quiet+1:0;
                }
                Require(quiet==48,"night148 stream timeout");
            }
            try{
                lens.targetTexture=auditTarget=target;
                mute=true;
                for(int i=0;i<names.Length;i++){
                    var origin=i==3?new Vector2(-770.08f,3091.7f):i==4?yard+across*75:
                        i==5?data.stops[1].position:i==6?yard+across*20:downtown;
                    Valley.RequestWeather(i==7?2:0,true);
                    Valley.RequestHour(22.5f,true);
                    Teleport(origin,0);page=0;
                    Factions28Foot(origin,Direction(0));
                    yield return Ready();
                    var forward=Direction(0);
                    var eye=origin;
                    if(i==0||i==1||i==7){
                        var first=Night148Nearest(origin,0,100);
                        Require(first!=null,"night148 no downtown lamp");
                        var a=Night148Map(first.ground);
                        var second=Night148Nearest(a,16,85);
                        Require(second!=null,"night148 missing lamp pair");
                        var b=Night148Map(second.ground);
                        forward=(b-a).normalized;
                        eye=i==1?(a+b)*.5f:a-forward*7;
                    }else if(i==2){
                        float best=100*100;
                        foreach(var node in roadNodes){
                            float d=(node.point-origin).sqrMagnitude;
                            if(node.legs<3||d>=best)continue;
                            best=d;
                            forward=Direction(town.Street(node.point).heading);
                            eye=node.point-forward*15;
                        }
                        Require(best<100*100,"night148 missing crossing");
                    }else if(i==3){
                        Require(town.FrontFind22(FrontKind22.Porch,origin,out var porch),"night148 no porch");
                        forward=-Night148Map(porch.face).normalized;
                        eye=porch.Map-forward*6;
                    }else if(i==4)forward=across.normalized;
                    else if(i==5){forward=Vector2.right;eye=Night148Woods(origin)-forward*3;}
                    else if(i==6)forward=-across.normalized;
                    var side=new Vector2(-forward.y,forward.x);
                    var foot=eye+forward*3+(i==5?0:1.12f)*side;
                    Factions28Foot(foot,forward);Pose(1);
                    var from=data.World(eye,1.75f+town.WalkLift(eye));
                    var aim=data.World(eye+forward*10,i==3?1.55f:.55f);
                    HoldCamera(from,aim,56);CutHistory();
                    yield return Ready();
                    if(i==7){
                        double limit=Time.realtimeSinceStartupAsDouble+10;
                        while(rain<.99f&&Time.realtimeSinceStartupAsDouble<limit)yield return null;
                        Require(rain>=.99f,"night148 rain did not settle");
                    }
                    if(i==2){
                        double limit=Time.realtimeSinceStartupAsDouble+20;
                        while(!Night148Traffic()&&Time.realtimeSinceStartupAsDouble<limit)yield return null;
                        if(!Night148Traffic())Debug.LogWarning("NIGHT148 crossing lacks oncoming traffic");
                    }
                    yield return end;
                    Require(Mathf.Abs(Valley.Hour-22.5f)<.01f&&weather==(i==7?2:0),"night148 sky mismatch");
                    var image=CaptureView();
                    try{
                        Night148Meter(image,names[i],forward);
                        File.WriteAllBytes(Path.Combine(dir,"night148-"+names[i]+".png"),image.EncodeToPNG());
                    }finally{Destroy(image);}
                    ReleaseCamera();
                }
                Debug.Log("NIGHT148 captured eight views");
            }finally{
                ReleaseCamera();
                lens.targetTexture=auditTarget=old;
                target.Release();Destroy(target);
            }
        }
    }
}
#endif
