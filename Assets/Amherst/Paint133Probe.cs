#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        internal bool Paint133Pair(int a,int b)=>fleet.Paint133Pair(a,b);
        sealed partial class StreetFleet
        {
            internal bool Paint133Pair(int a,int b){
                uint first=Cars128Kit.Style(a)>>24,second=Cars128Kit.Style(b)>>24;
                for(int i=1;i<paint133Used;i++)
                    if(paint133Pixels[i-1].g==first&&paint133Pixels[i].g==second&&
                        paint133Pixels[i-1].r!=paint133Pixels[i].r)return true;
                return false;
            }
        }
    }

    public sealed partial class Homecoming
    {
        bool paint133Passed;
        float paint133Override=-1;
        IEnumerator Paint133Probe(){
            testing=mute=trafficNone=crash8Scripted=true;
            page=0;Navigate(-1);missions13?.Still(1e6f);
            yield return Settle(10);
            if(!ProbeRoad()){Debug.LogError("PAINT133 FAIL road");yield break;}
            Crash8Straight();ResetTraffic();SolidClear();
            var coat=Resources.Load<Shader>("Paint133");
            var pane=Resources.Load<Shader>("Paint133Glass");
            if(!coat||!pane||!coat.isSupported||!pane.isSupported||
                !Shader.GetGlobalTexture(Paint133.Grain)||!Shader.GetGlobalTexture(Paint133.Rows)){
                Debug.LogError("PAINT133 FAIL materials");yield break;
            }
            float trail=Paint133Soil(.1f,100,1,0);
            if(Mathf.Abs(trail-.45f)>.001f||Mathf.Abs(Paint133Soil(trail,0,0,30)-.18f)>.001f||
                Paint133Soil(0,200,2,0)!=1||Paint133Soil(trail,0,0,90)!=0){
                Debug.LogError("PAINT133 FAIL road film");yield break;
            }
            string folder=Path.Combine(TestFolder,"paint133");
            Directory.CreateDirectory(folder);
            if(!auditTarget){auditTarget=TestPicture(1920,1080);lens.targetTexture=auditTarget;}
            int[] models={0,1,2,3,4,5,9,16,17,18};
            int[] paints={6,1,2,4,5,7,3,0,10,8};
            string[] conditions={"dry","dirty","wet","night"};
            float yaw=Heading(crash8Along);
            var spot=Crash8At(48,0);
            Place(Crash8At(-14,0),yaw);ParkPhysics();town.Stream(spot,true);
            var origin=data.World(spot,.012f);
            var turn=data.Orientation(spot,yaw);
            int saved=0;
            town.car10Feed=new List<Neighborhood.PassingCar>(2);
            try{
                // Same mesh, paint and light state must keep two distinct values after batching.
                for(int i=0;i<2;i++){
                    var pose=Matrix4x4.TRS(origin+turn*Vector3.right*(i==0?-1.35f:1.35f),turn,Vector3.one);
                    town.car10Feed.Add(new Neighborhood.PassingCar{type=0,paint=2,parked=true,
                        cars128Id=Cars128Traffic(1334+i),pose=pose});
                }
                HoldCamera(origin+turn*new Vector3(0,1.8f,7),origin+Vector3.up,48);
                yield return Course18Draw(8);
                if(!town.Paint133Pair(Cars128Traffic(1334),Cars128Traffic(1335))){
                    Debug.LogError("PAINT133 FAIL mixed batch");yield break;
                }
                ReleaseCamera();
                for(int pass=0;pass<4;pass++){
                    Valley.RequestWeather(pass==2?2:0,true);
                    paint133Override=pass==1?.94f:pass==2?.52f:-1;
                    Valley.RequestHour(pass==3?22:14,true);
                    yield return Settle(25);
                    if((Valley.Wet>.5f)!=(pass==2)){
                        Debug.LogError("PAINT133 FAIL wetness "+Valley.Wet);yield break;
                    }
                    for(int i=0;i<models.Length;i++){
                        int id=models[i];
                        var b=Cars18.Body(id);
                        int key=Cars128Traffic(1330+i);
                        town.car10Feed.Clear();
                        town.car10Feed.Add(new Neighborhood.PassingCar{type=id,paint=paints[i],parked=pass!=3,
                            braking=pass==3&&i%2==1,cars128Id=key,pose=Matrix4x4.TRS(origin,turn,Vector3.one)});
                        int sign=pass==1||pass==3&&i%2==1?-1:1;
                        for(int far=0;far<2;far++){
                            var aim=new Vector3(0,b.height*.46f,0);
                            Vector3 eye;
                            if(far==0){
                                // Two meters from the driver's side corner, looking along the flank.
                                eye=new Vector3(-b.width,b.height*.58f,sign*b.length)+new Vector3(-1.6f,0,sign*1.2f);
                                aim.x=-b.width*.43f;aim.z=sign*b.length*.39f;
                            }else eye=aim+new Vector3(-2.1f,2.4f,sign*40).normalized*40;
                            HoldCamera(origin+turn*eye,origin+turn*aim,far==0?56:32);
                            CutHistory();
                            yield return Course18Draw(8);
                            string label=$"{i:00}-{b.name}-{conditions[pass]}-{(far==0?"2m":"40m")}";
                            Course18Save(folder,label);
                            if(!File.Exists(Path.Combine(folder,label+".png"))){
                                Debug.LogError("PAINT133 FAIL "+label);yield break;
                            }
                            Debug.Log("PAINT133 "+label+" "+town.Car10Stats);
                            saved++;
                            ReleaseCamera();
                        }
                    }
                }
                paint133Passed=saved==80;
                Debug.Log("PAINT133 "+(paint133Passed?"PASS":"FAIL")+" captures="+saved);
            }finally{
                town.car10Feed=null;paint133Override=-1;ReleaseCamera();
            }
        }
    }
}
#endif
