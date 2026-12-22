using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // -amherstTest -offscreenTour -ridgeWalk [-ridgeFilm].
        // The car starts on 989. After that only F, W, Q and E move
        // the player. Fixed 30 Hz controls are for geometry, not timing.
        IEnumerator RidgeWalk(){
            Require(testing&&Keys==null&&auditTarget!=null&&lens.targetTexture==auditTarget&&
                lens.pixelWidth==1920&&lens.pixelHeight==1080&&page==0&&!cleanFrame&&
                !testThrottle&&castHeld.Count==0&&castTaps.Count==0,"Ridge isolated 1080p");
            bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-ridgeFilm")>=0;
            var frames=Path.Combine(TestFolder,"frames");
            if(film)Directory.CreateDirectory(frames);
            const float a=1.3042073f,ground=-16.74f;
            var o=new Vector2(485.9f,-1345.3f);
            var u=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            var v=new Vector2(-u.y,u.x);
            Vector2 At(float x,float z)=>o+x*u+z*v;
            Vector2 Local(Vector2 p)=>new Vector2(Vector2.Dot(p-o,u),Vector2.Dot(p-o,v));
            float Top(Vector2 p)=>data.Height(p)+Mathf.Max(FrontDeck(p),town.WalkLift(p));
            var end=new WaitForEndOfFrame();
            float saved=Time.captureDeltaTime;
            using var csv=new StreamWriter(Path.Combine(TestFolder,"ridge-walk.csv"));
            csv.WriteLine("frame,key,east,south,u,v,grade,walk,porch,floor,advance,stepY,eyeEast,eyeSouth,eyeY,arm,first,heelToeL,heelToeR,foot,head,heading,yaw,shot");
            try{
                Time.captureFramerate=30;
                mute=true;clearDay=true;ChangeWeather(0);Navigate(-1);
                var carSlot=At(-15.50f,-1.06f);
                Place(carSlot,a+Mathf.PI);
                yield return Settle(30);
                Require(!town.Blocked(carSlot,.92f),"Ridge parking space occupied");
                castTaps.Add(Key.F);yield return null;castTaps.Clear();
                yield return Settle(18);yield return end;
                Require(walking&&Vector2.Distance(parked,carSlot)<.02f&&
                    Vector2.Distance(player,At(-13.56f,-1.06f))<.025f,"Ridge driver exit "+Local(player));
                // 4623 has a concave floor. The recessed approach is free,
                // both flanks and the garage backing wall remain solid.
                void Cap(float x,float z,float y){
                    var p=At(x,z);
                    Require(!town.Blocked(p,.24f)&&Mathf.Abs(Top(p)-ground-y)<.002f,
                        $"Ridge cap ({x:F4},{z:F4}) y={Top(p):F5} target={ground+y:F5}");
                }
                for(int j=-1;j<=1;j++){
                    float x=2.727f+.98f*j;
                    Cap(x,8.545f,.550f);Cap(x,8.235f,.683f);Cap(x,7.56f,.815f);
                    var bay=At(-10.95f,-1.8392f+j*1.98f);
                    Require(!town.Blocked(bay,.24f)&&Mathf.Abs(town.WalkLift(bay)-.026f)<.002f&&
                        town.Blocked(At(-10.53f,-1.8392f+j*1.98f),.24f),"Ridge garage "+j);
                }
                Require(town.Blocked(At(2.727f,6.91f),.24f)&&town.Blocked(At(1.18f,7.64f),.24f)&&
                    town.Blocked(At(4.25f,7.64f),.24f),"Ridge entry walls");
                // Independent of rear navigation. Validate the 23 top faces
                // at tread centers only, where the nose blend must be zero.
                for(int j=0;j<12;j++)Cap(12.3983562f-(j+.5f)*.2350977f,-11.08231f,.70f-(12-j)*.1780921f);
                for(int j=0;j<11;j++)Cap(1.6486543f+(j+.5f)*.2030017f,-11.09229f,.83f-(11-j)*.1762945f);
                Cap(4.27f,-11.087f,.83f);Cap(7.8f,-11.087f,.83f);
                Cap(8.16f,-11.087f,.70f);Cap(9.22f,-11.087f,.70f);
                Require(town.Blocked(At(6,-11.5f),.24f)&&town.Blocked(At(11,-10.65f),.24f),
                    "Ridge deck guards");
                int frame=0,shots=0,movie=0,cuts=0;
                float travel=0,peak=0,armMin=10,minSole=10,maxSole=-10;
                var before=player;
                float prior=Top(player);
                bool first=false;
                void Record(string key){
                    var q=Local(player);
                    float grade=data.Height(player),walk=town.WalkLift(player),porch=FrontDeck(player);
                    float floorY=grade+Mathf.Max(walk,porch);
                    float advance=Vector2.Distance(before,player),dy=floorY-prior;
                    bool eyes=q.x>1.10f&&q.x<4.40f&&q.y<8.71f&&walk>.23f;
                    if(eyes!=first){cuts++;first=eyes;}
                    var eye=lens.transform.position;
                    var cam=new Vector2(eye.x,-eye.z);
                    float arm=Vector2.Distance(player,cam);
                    bool visible=walker.gameObject.activeInHierarchy;
                    Require(page==0&&walking&&floor==null&&!inspecting&&!onFootView&&visible!=eyes&&
                        !town.Blocked(player,.24f)&&!town.InBuilding(player)&&!InParkedCar(player)&&
                        !town.InBuilding(cam)&&!InParkedCar(cam),
                        $"Ridge collision {frame} foot={q:F3} eye={Local(cam):F3} arm={arm:F3}");
                    float expected=key.StartsWith("W")?FootSpeed(false)/30:0;
                    Require(float.IsFinite(floorY)&&Mathf.Abs(walker.position.y-floorY-.009f)<.002f&&
                        Mathf.Abs(advance-expected)<.00035f&&Mathf.Abs(dy)<.08f,
                        $"Ridge movement {frame} {key} uv={q:F4} step={advance:F5} dy={dy:F5}");
                    if(q.x< -13.36f)
                        Require(Mathf.Abs(walk-.026f)<.002f,"Ridge 989 "+frame+" "+walk);
                    else if(q.x< -13.22f)
                        Require(Mathf.Min(Mathf.Abs(walk-.026f),Mathf.Abs(walk-.036f))<.002f,"Ridge join "+frame);
                    else if(q.x<1.10f||q.y>8.77f)
                        Require(Mathf.Abs(walk-.036f)<.002f,"Ridge 2047 "+frame+" "+walk);
                    else {
                        Require(Mathf.Abs(q.x-2.727f)<.06f&&q.y>=7.22f,"Ridge entry "+q);
                        if(q.y<8.01f)Require(Mathf.Abs(floorY-ground-.815f)<.002f,"Ridge landing "+frame);
                        Require(floorY+1.92f<ground+3.395f-.50f,"Ridge porch headroom "+frame);
                    }
                    float left=0,right=0,boot=0,head=0;
                    if(eyes){
                        Require(arm<.001f&&Mathf.Abs(eye.y-floorY-1.648f)<.017f&&
                            Mathf.Abs(lens.fieldOfView-68)<.01f,"Ridge porch eyes "+frame);
                    }else{
                        left=TravelerSole(true);right=TravelerSole(false);
                        float support=Mathf.Min(left,right);
                        minSole=Mathf.Min(minSole,support);maxSole=Mathf.Max(maxSole,support);
                        armMin=Mathf.Min(armMin,arm);
                        boot=lens.WorldToViewportPoint(walker.position-Vector3.up*.05f).y;
                        head=lens.WorldToViewportPoint(walker.position+Vector3.up*1.92f).y;
                        Require(support>-.025f&&support<.10f&&arm>.95f&&arm<3.122f&&
                            boot>.005f&&head>.30f&&head<.995f&&Mathf.Abs(lens.fieldOfView-58)<.01f,
                            $"Ridge gait {frame} uv={q:F4} sole={support:F4} arm={arm:F3} head={head:F3}");
                    }
                    string shot=frame switch {
                        0=>"drive",80=>"garage",124=>"join",175=>"path",294=>"bay",352=>"corner",
                        391=>"porch",464=>"entry",487=>"stairs",500=>"landing",510=>"door",557=>"out",
                        580=>"down",634=>"return",728=>"bend",736=>"wing",855=>"lane",1067=>"car",_=>null
                    };
                    if(shot!=null||film&&frame<=510){
                        var image=CaptureView();
                        Require(image&&image.width==1920&&image.height==1080,"Ridge 1080p readback");
                        float lo=1,hi=0;
                        for(int j=12;j<1080;j+=32)for(int i=12;i<1920;i+=32){
                            float l=image.GetPixel(i,j).grayscale;lo=Mathf.Min(lo,l);hi=Mathf.Max(hi,l);
                        }
                        Require(hi-lo>.04f,"Ridge blank capture "+frame);
                        if(shot!=null){
                            File.WriteAllBytes(Path.Combine(TestFolder,"ridge-"+shot+".png"),image.EncodeToPNG());shots++;
                        }
                        if(film&&frame<=510){
                            File.WriteAllBytes(Path.Combine(frames,frame.ToString("D4")+".jpg"),image.EncodeToJPG(94));movie++;
                        }
                        Destroy(image);
                    }
                    csv.WriteLine(System.FormattableString.Invariant($"{frame},{key},{(double)player.x:F6},{(double)player.y:F6},{q.x:F5},{q.y:F5},{grade:F5},{walk:F5},{porch:F5},{floorY:F5},{advance:F5},{dy:F5},{(double)eye.x:F6},{-(double)eye.z:F6},{eye.y:F5},{arm:F5},{(eyes?1:0)},{left:F5},{right:F5},{boot:F5},{head:F5},{heading:F6},{yaw:F6},{shot}"));
                    travel+=advance;peak=Mathf.Max(peak,Mathf.Abs(dy));prior=floorY;before=player;frame++;
                }
                Record("None");
                // Bend from 989 onto 2047, turn twice along SWALK_CL 2893,
                // then reverse the keys from the door without resetting pose.
                var legs=new (string key,int count)[]{
                    ("W",112),("WQ",16),("W",49),("WQ",7),("W",144),("WE",16),("W",23),("WQ",16),
                    ("W",62),("Q",24),("W",41),("E",47),("W",41),("E",24),("W",62),("WE",16),
                    ("W",23),("WQ",16),("W",144),("WE",7),("W",49),("WE",16),("W",112)
                };
                foreach(var leg in legs){
                    foreach(char key in leg.key)castHeld.Add(key=='W'?Key.W:key=='Q'?Key.Q:Key.E);
                    for(int i=0;i<leg.count;i++){yield return end;Record(leg.key);}
                    castHeld.Clear();
                    if(frame==511)Require(Vector2.Distance(player,At(2.727f,7.303f))<.035f&&first,
                        "Ridge door turn "+Local(player));
                }
                csv.Flush();
                Require(frame==1068&&shots==18&&movie==(film?511:0)&&cuts==2&&
                    Vector2.Distance(player,At(-13.601f,-.980f))<.045f&&Mathf.Abs(travel-52.815f)<.045f,
                    $"Ridge route {frame} {shots} movie={movie} cuts={cuts} p={Local(player):F4} travel={travel:F4}");
                castTaps.Add(Key.F);yield return end;castTaps.Clear();
                Require(!walking&&!walker.gameObject.activeInHierarchy&&Vector2.Distance(player,carSlot)<.02f,
                    "Ridge return to car");
                Debug.Log($"AMHERST Ridge walk passed samples={frame} shots={shots} movie={movie} cuts={cuts} travel={travel:F3} peakStep={peak:F5} minArm={armMin:F3} soles={minSole:F4}/{maxSole:F4}");
            }finally{
                castTaps.Clear();castHeld.Clear();Time.captureDeltaTime=saved;
            }
        }
    }
}
