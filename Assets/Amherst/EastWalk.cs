using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // -amherstTest -offscreenTour -eastWalk [-eastFilm].
        // The car starts on 1078. After that only F, W, Q and E move
        // the player. Fixed 30 Hz controls are for geometry, not timing.
        IEnumerator EastWalk(){
            Require(testing&&Keys==null&&auditTarget!=null&&lens.targetTexture==auditTarget&&
                lens.pixelWidth==1920&&lens.pixelHeight==1080&&page==0&&!cleanFrame&&
                !testThrottle&&castHeld.Count==0&&castTaps.Count==0,"East isolated 1080p");
            bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-eastFilm")>=0;
            var frames=Path.Combine(TestFolder,"frames");
            if(film)Directory.CreateDirectory(frames);
            const float a=2.967129565f,ground=-15.57f;
            var o=new Vector2(705.4f,-1016.6f);
            var u=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            var v=new Vector2(-u.y,u.x);
            Vector2 At(float x,float z)=>o+x*u+z*v;
            Vector2 Local(Vector2 p)=>new Vector2(Vector2.Dot(p-o,u),Vector2.Dot(p-o,v));
            float Top(Vector2 p)=>data.Height(p)+Mathf.Max(FrontDeck(p),town.WalkLift(p));
            var end=new WaitForEndOfFrame();
            float saved=Time.captureDeltaTime;
            using var csv=new StreamWriter(Path.Combine(TestFolder,"east-walk.csv"));
            csv.WriteLine("frame,key,east,south,u,v,grade,walk,porch,floor,advance,stepY,eyeEast,eyeSouth,eyeY,arm,first,heelToeL,heelToeR,foot,shoe,head,heading,yaw,shot");
            try{
                Time.captureFramerate=30;
                mute=true;clearDay=true;ChangeWeather(0);Navigate(-1);
                var carSlot=At(7.581f,18.58f);
                Place(carSlot,a-.036f);
                yield return Settle(30);
                Require(!town.Blocked(carSlot,.92f),"East parking space occupied");
                castTaps.Add(Key.F);yield return null;castTaps.Clear();
                yield return Settle(18);yield return end;
                Require(walking&&Vector2.Distance(parked,carSlot)<.02f&&
                    Vector2.Distance(player,At(5.64225f,18.64981f))<.025f,"East driver exit "+Local(player));
                // Check all four rendered caps and both rail solids before playback.
                void Cap(float x,float z,float y){
                    var p=At(x,z);
                    Require(!town.Blocked(p,.24f)&&Mathf.Abs(Top(p)-ground-y)<.002f,
                        $"East cap ({x:F4},{z:F4}) y={Top(p):F5} target={ground+y:F5}");
                }
                for(int j=-1;j<=1;j++){
                    float x=-4.4412482f+.175f*j;
                    Cap(x,4.777f,.085f);Cap(x,4.537f,.216f);Cap(x,4.297f,.348f);Cap(x,4.034f,.48f);
                    var bay=At(5.92f+j*1.99f,3.56f);
                    Require(!town.Blocked(bay,.24f)&&Mathf.Abs(town.WalkLift(bay)-.026f)<.002f&&
                        town.Blocked(At(5.92f+j*1.99f,3.26f),.24f),"East garage "+j);
                }
                Require(town.Blocked(At(-4.44125f,3.87f),.24f)&&town.Blocked(At(-5.03125f,4.49f),.24f)&&
                    town.Blocked(At(-3.85125f,4.49f),.24f),"East door and posts");
                float Shoe(BodySide side){
                    float Bottom(Vector3 p,float lift)=>lens.WorldToViewportPoint(p-lift*Vector3.up).y;
                    return Mathf.Min(Bottom(side.ankle.position,side.heelHeight),Bottom(side.toe.position,side.toeHeight));
                }
                int frame=0,shots=0,movie=0,cuts=0;
                float travel=0,peak=0,armMin=10,minShoe=10,minSole=10,maxSole=-10;
                var before=player;
                float prior=Top(player);
                bool first=false;
                void Record(string key){
                    var q=Local(player);
                    float grade=data.Height(player),walk=town.WalkLift(player),porch=FrontDeck(player);
                    float floorY=grade+Mathf.Max(walk,porch);
                    float advance=Vector2.Distance(before,player),dy=floorY-prior;
                    bool eyes=frame>=449&&frame<573;
                    if(eyes!=first){cuts++;first=eyes;}
                    var eye=lens.transform.position;
                    var cam=new Vector2(eye.x,-eye.z);
                    float arm=Vector2.Distance(player,cam);
                    bool visible=walker.gameObject.activeInHierarchy;
                    Require(page==0&&walking&&floor==null&&!inspecting&&!onFootView&&visible!=eyes&&
                        !town.Blocked(player,.24f)&&!town.InBuilding(player)&&!InParkedCar(player)&&
                        !town.InBuilding(cam)&&!InParkedCar(cam),
                        $"East collision {frame} foot={q:F3} eye={Local(cam):F3} arm={arm:F3}");
                    float expected=key.StartsWith("W")?FootSpeed(false)/30:0;
                    Require(float.IsFinite(floorY)&&Mathf.Abs(walker.position.y-floorY-.009f)<.002f&&
                        Mathf.Abs(advance-expected)<.00035f&&Mathf.Abs(dy)<.08f,
                        $"East movement {frame} {key} uv={q:F4} step={advance:F5} dy={dy:F5}");
                    if(q.x>2.86f)
                        Require(Mathf.Abs(walk-.026f)<.002f,"East 1078 "+frame+" "+walk);
                    else if(q.x>2.72f)
                        Require(Mathf.Min(Mathf.Abs(walk-.026f),Mathf.Abs(walk-.036f))<.002f,"East join "+frame);
                    else if(q.x> -3.781f||q.y>4.965f)
                        Require(Mathf.Abs(walk-.036f)<.002f,"East 2427 "+frame+" "+walk);
                    else {
                        Require(Mathf.Abs(q.x+4.4412482f)<.08f&&q.y>=4.045f,"East entry "+q);
                        if(q.y<4.106f)Require(Mathf.Abs(floorY-ground-.48f)<.002f,"East landing "+frame);
                        Require(floorY+1.92f<ground+3.083f-.50f,"East porch headroom "+frame);
                    }
                    float left=0,right=0,boot=0,shoe=0,head=0;
                    if(eyes){
                        Require(arm<.001f&&Mathf.Abs(eye.y-floorY-1.648f)<.017f&&
                            Mathf.Abs(lens.fieldOfView-68)<.01f,"East porch eyes "+frame);
                    }else{
                        left=TravelerSole(true);right=TravelerSole(false);
                        float support=Mathf.Min(left,right);
                        minSole=Mathf.Min(minSole,support);maxSole=Mathf.Max(maxSole,support);
                        armMin=Mathf.Min(armMin,arm);
                        shoe=Mathf.Min(Shoe(activePerson.left),Shoe(activePerson.right));
                        minShoe=Mathf.Min(minShoe,shoe);
                        boot=lens.WorldToViewportPoint(walker.position-Vector3.up*.05f).y;
                        head=lens.WorldToViewportPoint(walker.position+Vector3.up*1.92f).y;
                        Require(support>-.025f&&support<.10f&&arm>.95f&&arm<3.122f&&
                            shoe>.005f&&boot>.005f&&head>.30f&&head<.995f&&Mathf.Abs(lens.fieldOfView-58)<.01f,
                            $"East gait {frame} uv={q:F4} sole={support:F4} shoe={shoe:F4} arm={arm:F3} head={head:F3}");
                    }
                    string shot=frame switch {
                        0=>"drive",105=>"neighbor",220=>"bend",245=>"garage",281=>"join",345=>"walk",
                        414=>"turn",436=>"entry",448=>"step",454=>"stairs",461=>"door",508=>"out",
                        522=>"down",555=>"post",580=>"return",725=>"apron",809=>"lane",969=>"car",_=>null
                    };
                    if(shot!=null||film&&frame<=461){
                        var image=CaptureView();
                        Require(image&&image.width==1920&&image.height==1080,"East 1080p readback");
                        float lo=1,hi=0;
                        for(int j=12;j<1080;j+=32)for(int i=12;i<1920;i+=32){
                            float l=image.GetPixel(i,j).grayscale;lo=Mathf.Min(lo,l);hi=Mathf.Max(hi,l);
                        }
                        Require(hi-lo>.04f,"East blank capture "+frame);
                        if(shot!=null){
                            File.WriteAllBytes(Path.Combine(TestFolder,"east-"+shot+".png"),image.EncodeToPNG());shots++;
                        }
                        if(film&&frame<=461){
                            File.WriteAllBytes(Path.Combine(frames,frame.ToString("D4")+".jpg"),image.EncodeToJPG(94));movie++;
                        }
                        Destroy(image);
                    }
                    csv.WriteLine(System.FormattableString.Invariant($"{frame},{key},{(double)player.x:F6},{(double)player.y:F6},{q.x:F5},{q.y:F5},{grade:F5},{walk:F5},{porch:F5},{floorY:F5},{advance:F5},{dy:F5},{(double)eye.x:F6},{-(double)eye.z:F6},{eye.y:F5},{arm:F5},{(eyes?1:0)},{left:F5},{right:F5},{boot:F5},{shoe:F5},{head:F5},{heading:F6},{yaw:F6},{shot}"));
                    travel+=advance;peak=Mathf.Max(peak,Mathf.Abs(dy));prior=floorY;before=player;frame++;
                }
                Record("None");
                // Bend from 1078 onto 2427, turn at the end of SWALK_CL 4285,
                // then reverse the keys from the door without resetting pose.
                var legs=new (string key,int count)[]{
                    ("W",230),("WQ",23),("W",161),("E",23),("W",24),("E",47),
                    ("W",24),("Q",23),("W",161),("WE",23),("W",230)
                };
                foreach(var leg in legs){
                    foreach(char key in leg.key)castHeld.Add(key=='W'?Key.W:key=='Q'?Key.Q:Key.E);
                    for(int i=0;i<leg.count;i++){yield return end;Record(leg.key);}
                    castHeld.Clear();
                    if(frame==462)Require(Vector2.Distance(player,At(-4.443f,4.089f))<.035f&&first,
                        "East door turn "+Local(player));
                }
                csv.Flush();
                Require(frame==970&&shots==18&&movie==(film?462:0)&&cuts==2&&
                    Vector2.Distance(player,At(5.711f,18.616f))<.045f&&Mathf.Abs(travel-47.583f)<.045f,
                    $"East route {frame} {shots} movie={movie} cuts={cuts} p={Local(player):F4} travel={travel:F4}");
                castTaps.Add(Key.F);yield return end;castTaps.Clear();
                Require(!walking&&!walker.gameObject.activeInHierarchy&&Vector2.Distance(player,carSlot)<.02f,
                    "East return to car");
                Debug.Log($"AMHERST East walk passed samples={frame} shots={shots} movie={movie} cuts={cuts} travel={travel:F3} peakStep={peak:F5} minArm={armMin:F3} shoe={minShoe:F4} soles={minSole:F4}/{maxSole:F4}");
            }finally{
                castTaps.Clear();castHeld.Clear();Time.captureDeltaTime=saved;
            }
        }
    }
}
