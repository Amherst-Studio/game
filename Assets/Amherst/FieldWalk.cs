using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // -amherstTest -westWalk. SWALK 7330 in registered school coordinates.
        // After the initial mark, all travel and turns go through Update.
        // Fixed time here is for input reproducibility, not a performance test.
        IEnumerator WildwoodWestWalk(){
            Require(testing&&Keys==null&&lens.pixelWidth==1920&&lens.pixelHeight==1080,"Wildwood west native 1080p");
            bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-westFilm")>=0;
            var folder=Path.Combine(TestFolder,"frames");
            if(film)Directory.CreateDirectory(folder);
            var end=new WaitForEndOfFrame();
            float priorStep=Time.captureDeltaTime;
            const float dt=1f/30;
            var origin=new Vector2(155.9f,253.65f);
            var u=new Vector2(Mathf.Cos(-.675f),Mathf.Sin(-.675f));
            var v=new Vector2(-u.y,u.x);
            Vector2 At(float x,float z)=>origin+x*u+z*v;
            Vector2 Local(Vector2 p)=>new Vector2(Vector2.Dot(p-origin,u),Vector2.Dot(p-origin,v));
            using var log=new StreamWriter(Path.Combine(TestFolder,"field-walk.csv"));
            log.WriteLine("frame,key,sprint,east,south,u,v,floor,lift,eyeEast,eyeSouth,eyeY,arm,advance,stepY,heading,yaw,foot,head,blocked,shot");
            try{
                Time.captureFramerate=30;
                mute=true;clearDay=true;page=0;cleanFrame=false;
                ChangeWeather(0);Navigate(-1);Jump(2);
                yield return Settle(30);
                castTaps.Add(Key.F);yield return null;castTaps.Clear();
                Require(walking&&!InParkedCar(player),"Wildwood west exit");
                player=At(-114,-21.87f);
                heading=bodyAngle=yaw=WorldData.Heading(v)-15*(2*dt);
                gaze=0;pitch=.14f;Pose(1);
                yield return Settle(26);yield return end;

                // Check the full footprint and the free sides, including
                // neighboring furniture. Player collision radius is 24 cm.
                int objects=0,probes=0;
                void Solid(float x,float z,float a,bool bike=false){
                    var p=At(x,z);
                    Require(town.InBuilding(p)&&town.Blocked(p,.24f),"Wildwood west missing solid "+objects);
                    for(int i=0;i<4;i++){
                        float angle=a+i*Mathf.PI/2;
                        var normal=u*Mathf.Cos(angle)+v*Mathf.Sin(angle);
                        float half=i%2==0?(bike?1.1858375f:.915f):(bike?.073f:.81f);
                        Require(town.Blocked(p+normal*(half+.20f),.24f)&&!town.Blocked(p+normal*(half+.30f),.24f),
                            $"Wildwood west collider {objects} side {i}");
                    }
                    objects++;
                }
                Solid(-80.15231f,-1.99749f,.02024f,true);
                Solid(-83.2064f,-2.05067f,.02024f,true);
                Solid(-86.24627f,-2.12594f,.02024f,true);
                Solid(-81.35f,2.15f,-.04f);Solid(-76.5f,-1.38f,.1f);
                Solid(-73.58f,.54f,-.03f);Solid(-76.3f,4.36f,.04f);Solid(-71.72f,4.56f,-.12f);

                // Secondary fork toward the hall. This is a static contact
                // survey, independent of the continuously walked east spur.
                for(int i=-75;i<=143;i++){
                    float z=.1f*i;
                    var p=At(-90.15f,z);
                    float expected=z<.56081f?Mathf.Lerp(.035f,.012f,Mathf.InverseLerp(-1.60317f,.56081f,z)):
                        Mathf.Lerp(.012f,.058f,Mathf.InverseLerp(.56081f,14.91529f,z));
                    float h=town.WalkLift(p);
                    Require(!town.Blocked(p,.24f)&&!InParkedCar(p)&&Mathf.Abs(h-expected)<.003f,
                        $"Wildwood west fork v={z:F3} lift={h:F5} expected={expected:F5}");
                    probes++;
                }
                int frame=0,shots=0,stops=0,join=0;
                float travel=0,peak=0,armMin=99;
                var before=player;
                float prior=data.Height(before)+town.WalkLift(before);
                void Record(Key key,bool sprint,string shot){
                    var q=Local(player);
                    float lift=town.WalkLift(player),floorY=data.Height(player)+lift;
                    var eye=lens.transform.position;
                    var camera=new Vector2(eye.x,-eye.z);
                    float arm=Vector2.Distance(player,camera),advance=Vector2.Distance(before,player),delta=floorY-prior;
                    Require(page==0&&walking&&!inspecting&&!onFootView&&walker.gameObject.activeInHierarchy&&
                        lens.pixelWidth==1920&&lens.pixelHeight==1080,"Wildwood west gameplay view "+frame);
                    Require(!town.InBuilding(player)&&!town.Blocked(player,.24f)&&!InParkedCar(player)&&
                        !town.InBuilding(camera)&&!InParkedCar(camera)&&arm>3.04f,
                        $"Wildwood west clearance {frame} uv={q:F4} eye={Local(camera):F4} arm={arm:F4}");
                    // The five extra W frames at the center rack must be
                    // stopped by its near bar. Every other stride is free.
                    bool blocked=frame>=446&&frame<=450;
                    float step=(key==Key.W||key==Key.S)&&!blocked?(sprint?3.95f:1.63f)*dt:0;
                    if(blocked){
                        Require(key==Key.W&&Mathf.Abs(q.x+83.2064f)<.04f&&Mathf.Abs(q.y+2.384f)<.016f&&
                            town.Blocked(player+v*(1.63f*dt),.24f),"Wildwood west rack stop "+q);
                        stops++;
                    }
                    Require(float.IsFinite(floorY)&&Mathf.Abs(delta)<.018f&&
                        Mathf.Abs(walker.position.y-floorY-.009f)<.002f&&Mathf.Abs(advance-step)<.00035f,
                        $"Wildwood west motion {frame} {key} uv={q:F4} dy={delta:F5} advance={advance:F5} lift={lift:F4}");
                    // The entry taper reaches 35 mm before the junction.
                    // The graded return beside the concrete rises locally.
                    if(q.x< -111){
                        float entry=Mathf.Min(.035f,.035f+.0075f*(q.y+20.07123f));
                        Require(Mathf.Abs(lift-entry)<.003f,"Wildwood west taper "+q+" "+lift);
                    }else if(q.x> -68.84f&&q.y<2.65f){
                        Require(lift>.033f&&lift<.061f,"Wildwood west turn "+q+" "+lift);
                        if(q.x> -67.85f&&q.y<0){
                            Require(lift>.054f,"Wildwood west landing "+q+" "+lift);
                            join++;
                        }
                    }else Require(Mathf.Abs(lift-.035f)<.002f,"Wildwood west ground "+q+" "+lift);
                    var foot=lens.WorldToViewportPoint(walker.position-Vector3.up*.05f);
                    var head=lens.WorldToViewportPoint(walker.position+Vector3.up*1.92f);
                    Require(foot.z>0&&head.z>0&&foot.y>.035f&&head.y<.975f&&foot.x>.1f&&foot.x<.9f,
                        $"Wildwood west framing {frame} foot={foot} head={head}");
                    if(shot!=null||film){
                        var image=CaptureView();
                        Require(image&&image.width==1920&&image.height==1080,"Wildwood west 1080p readback");
                        float lo=1,hi=0;
                        for(int y=12;y<1080;y+=32)for(int x=12;x<1920;x+=32){
                            float l=image.GetPixel(x,y).grayscale;lo=Mathf.Min(lo,l);hi=Mathf.Max(hi,l);
                        }
                        Require(hi-lo>.04f,"Wildwood west empty capture "+shot);
                        if(shot!=null){
                            File.WriteAllBytes(Path.Combine(TestFolder,shot+".png"),image.EncodeToPNG());shots++;
                        }
                        if(film)File.WriteAllBytes(Path.Combine(folder,frame.ToString("D4")+".jpg"),image.EncodeToJPG(94));
                        Destroy(image);
                    }
                    log.WriteLine(System.FormattableString.Invariant($"{frame},{key},{(sprint?1:0)},{player.x:F5},{player.y:F5},{q.x:F5},{q.y:F5},{floorY:F5},{lift:F5},{eye.x:F5},{-eye.z:F5},{eye.y:F5},{arm:F5},{advance:F5},{delta:F5},{heading:F6},{yaw:F6},{foot.y:F5},{head.y:F5},{(blocked?1:0)},{shot}"));
                    travel+=advance;peak=Mathf.Max(peak,Mathf.Abs(delta));armMin=Mathf.Min(armMin,arm);
                    before=player;prior=floorY;frame++;
                }
                Record(Key.None,false,"field-approach");
                // Real Q/E turns at 2 rad/s. Jog the long straights, walk
                // onto the bicycle slab, back off the bar, finish on foot.
                var legs=new (Key key,int frames,bool run,string shot)[]{
                    (Key.W,126,true,"field-bend"),(Key.Q,1,false,null),
                    (Key.W,86,true,"field-junction"),(Key.Q,5,false,null),
                    (Key.W,70,false,null),(Key.Q,1,false,null),(Key.W,59,false,null),
                    (Key.E,22,false,"field-bikes"),(Key.W,80,false,"field-rack"),
                    (Key.S,74,false,null),(Key.Q,23,false,null),(Key.W,68,true,"field-court"),
                    (Key.Q,1,false,null),(Key.W,49,true,null),(Key.E,24,false,null),
                    (Key.W,32,true,"field-classroom"),(Key.W,97,true,null),
                    (Key.W,65,false,"field-return")
                };
                foreach(var leg in legs){
                    castHeld.Add(leg.key);
                    if(leg.run)castHeld.Add(Key.LeftShift);
                    for(int i=0;i<leg.frames;i++){
                        yield return end;
                        Record(leg.key,leg.run,i+1==leg.frames?leg.shot:null);
                    }
                    castHeld.Clear();
                }
                log.Flush();
                var finish=Local(player);
                Require(objects==8&&probes==219&&stops==5&&join>=68&&shots==8&&frame==884&&
                    Mathf.Abs(travel-78.94f)<.04f&&Vector2.Distance(finish,new Vector2(-67.793f,14.259f))<.035f&&
                    town.InBuilding(At(-67.793f,15.3f))&&town.Blocked(At(-67.793f,15.3f),.24f),
                    $"Wildwood west coverage finish={finish:F4} frames={frame} travel={travel:F3} landing={join}");
                Debug.Log($"AMHERST Wildwood west passed frames={frame} shots={shots} travel={travel:F3} peakStep={peak:F4} minArm={armMin:F3} solids={objects} rackStops={stops} fork={probes} landing={join}");
            }finally{
                castTaps.Clear();castHeld.Clear();Time.captureDeltaTime=priorStep;
            }
        }
    }
}
