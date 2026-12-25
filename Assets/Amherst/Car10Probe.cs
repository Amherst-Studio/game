using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst {
    // -car10Probe [-car10Part cause,grid,window,cost]: traffic cars on a straight road, "was" (old rules) against "now".
    public sealed partial class Homecoming {
        static readonly int[] Car10Colours={0,4,5};
        static readonly string[] Car10Names={"white","dark","red"};
        static bool Car10Part(string name){
            var args=System.Environment.GetCommandLineArgs();
            for(int i=0;i+1<args.Length;i++)if(args[i]=="-car10Part")return args[i+1].Contains(name);
            return true;
        }
        void Car10Snap(string name){
            var image=CaptureView();
            File.WriteAllBytes(Path.Combine(TestFolder,name+".png"),image.EncodeToPNG());
            Destroy(image);
            Debug.Log("CARPROBE shot "+name+" "+town.Car10Stats);
        }
        // Six shapes abreast, 'ahead' metres down the road, driving at the camera at 12 m/s or standing.
        IEnumerator Car10Row(string name,float ahead,int colour,bool moving,bool off,int level){
            town.Car10Draw(off,level);
            var feed=town.car10Feed=new List<Neighborhood.PassingCar>();
            const int frames=45;const float step=.2f;
            var turn=Crash8Turn(205);
            for(int f=0;f<=frames;f++){
                feed.Clear();
                float gone=moving?step*f:0;
                for(int i=0;i<6;i++){
                    float along=20+ahead+(moving?step*(frames-f):0),side=(i-2.5f)*2.45f;
                    feed.Add(new Neighborhood.PassingCar{type=i,paint=colour,parked=!moving,travel=gone,
                        pose=Matrix4x4.TRS(Crash8World(along,side,0),turn,Vector3.one)});
                }
                if(f<frames)yield return null;
            }
            yield return new WaitForEndOfFrame();
            Car10Snap(name);
        }
        IEnumerator Car10Probe(){
            testing=true;page=0;crash8Scripted=true;mute=true;
            Directory.CreateDirectory(TestFolder);
            if(auditTarget==null){
                auditTarget=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);
                lens.targetTexture=auditTarget;
            }
            Valley.TrafficCap=0;crash8NoParked=true;Navigate(-1);
            Valley.RequestHour(14,true);Valley.RequestWeather(0,true);
            yield return Settle(10);
            if(!ProbeRoad()){Debug.Log("CARPROBE FAIL no straight road");yield break;}
            Crash8Straight();
            var camera=Crash8At(20,0);
            town.Stream(camera,true);
            // The player's car waits behind the camera.
            Place(Crash8At(6,0),Mathf.Atan2(crash8Along.x,-crash8Along.y));
            HoldCamera(Crash8World(20,0,1.75f),Crash8World(40,0,.7f),60);
            yield return Settle(40);
            if(Car10Part("cause")){
                foreach(float d in new[]{15f,40f}){
                    for(int level=0;level<3;level++)yield return Car10Row($"cause-{d:F0}m-level{level}-still",d,0,false,true,level);
                    yield return Car10Row($"cause-{d:F0}m-level0-moving-was",d,0,true,true,0);
                    yield return Car10Row($"cause-{d:F0}m-level0-moving-now",d,0,true,false,0);
                }
            }
            if(Car10Part("grid"))foreach(float d in new[]{8f,15f,25f,40f,70f})for(int c=0;c<3;c++){
                yield return Car10Row($"grid-{d:F0}m-{Car10Names[c]}-was",d,Car10Colours[c],true,true,-1);
                yield return Car10Row($"grid-{d:F0}m-{Car10Names[c]}-now",d,Car10Colours[c],true,false,-1);
            }
            if(Car10Part("window")){
                var feed=town.car10Feed=new List<Neighborhood.PassingCar>();
                for(int i=0;i<6;i++){
                    feed.Clear();
                    var pose=Matrix4x4.TRS(Crash8World(30,0,0),Crash8Turn(0),Vector3.one);
                    feed.Add(new Neighborhood.PassingCar{type=i,paint=0,parked=true,pose=pose});
                    HoldCamera(pose.MultiplyPoint3x4(new Vector3(2.7f,1.75f,-2.7f)),pose.MultiplyPoint3x4(new Vector3(.6f,.95f,-.5f)),40);
                    foreach(bool off in new[]{true,false}){
                        town.Car10Draw(off,-1);
                        for(int f=0;f<30;f++)yield return null;
                        yield return new WaitForEndOfFrame();
                        Car10Snap($"window-{i}-{(off?"was":"now")}");
                    }
                }
            }
            town.car10Feed=null;town.Car10Draw(false,-1);ReleaseCamera();
            if(Car10Part("cost")){
                // Downtown with real traffic: the same moment drawn both ways.
                crash8NoParked=false;Valley.TrafficCap=40;
                var at=new Vector2(-395.5f,1520);
                Place(at,0);town.Stream(at,true);
                HoldCamera(data.World(new Vector2(-395.5f,1530),2.2f),data.World(new Vector2(-398,1470),.8f),60);
                yield return Settle(600);
                foreach(bool off in new[]{true,false,true,false}){
                    town.Car10Draw(off,-1);
                    for(int f=0;f<3;f++)yield return null;
                    yield return new WaitForEndOfFrame();
                    Debug.Log("CARPROBE downtown "+(off?"was ":"now ")+town.Car10Stats);
                    Car10Snap("downtown-"+(off?"was":"now"));
                }
                town.Car10Draw(false,-1);ReleaseCamera();
            }
            Debug.Log("CARPROBE done");
        }
    }
}
