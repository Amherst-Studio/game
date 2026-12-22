using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        IEnumerator HearthWeather(){
            Require(testing&&auditTarget!=null,"Hearth weather needs an isolated player");
            mute=true;
            var presets=new[]{"day","overcast","mist","rain","dusk","late-rain"};
            int i=0;
            foreach(int w in new[]{0,1,3,2,0,2}){
                clearDay=i<4;
                ChangeWeather(w);
                while(w==2?rain<1:rain>0)yield return null;
                yield return Settle(48);
                string label=presets[i++];
                yield return FrontView("home-"+label,677.22f,-1038.06f,663.6f,-1018.4f,1.46f,56,2.26f);
                yield return FrontView("steps-"+label,663.144f,-1029.248f,660.748f,-1021.238f,1.648f,59,1.69f);
            }
            Debug.Log("AMHERST Hearth weather passed 12 views");
        }
        // -amherstTest -offscreenTour -hearthWalk [-hearthFilm].
        // The car starts on 1077. After that only F, W, Q and E move
        // the player. Fixed 30 Hz controls are for geometry, not timing.
        IEnumerator HearthWalk(){
            Require(testing&&Keys==null&&auditTarget!=null&&lens.targetTexture==auditTarget&&
                lens.pixelWidth==1920&&lens.pixelHeight==1080&&page==0&&!cleanFrame&&
                !testThrottle&&castHeld.Count==0&&castTaps.Count==0,"Hearth isolated 1080p");
            bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-hearthFilm")>=0;
            var frames=Path.Combine(TestFolder,"frames");
            if(film)Directory.CreateDirectory(frames);
            const float a=-2.851f,ground=-12.367f;
            var o=new Vector2(662,-1016);
            var u=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            var v=new Vector2(-u.y,u.x);
            Vector2 At(float x,float z)=>o+x*u+z*v;
            Vector2 Local(Vector2 p)=>new Vector2(Vector2.Dot(p-o,u),Vector2.Dot(p-o,v));
            float Top(Vector2 p)=>data.Height(p)+Mathf.Max(FrontDeck(p),town.WalkLift(p));
            var end=new WaitForEndOfFrame();
            float saved=Time.captureDeltaTime;
            using var csv=new StreamWriter(Path.Combine(TestFolder,"hearth-walk.csv"));
            csv.WriteLine("frame,key,east,south,u,v,grade,walk,porch,floor,advance,stepY,eyeEast,eyeSouth,eyeY,arm,first,heelToeL,heelToeR,foot,head,heading,yaw,shot");
            try{
                Time.captureFramerate=30;
                mute=true;clearDay=true;ChangeWeather(0);Navigate(-1);
                var carSlot=At(-8.86f,17.65f);
                Place(carSlot,a);
                yield return Settle(30);
                Require(!town.Blocked(carSlot,.92f),"Hearth parking space occupied");
                castTaps.Add(Key.F);yield return null;castTaps.Clear();
                yield return Settle(18);yield return end;
                Require(walking&&Vector2.Distance(parked,carSlot)<.02f&&
                    Vector2.Distance(player,At(-10.80f,17.65f))<.025f,"Hearth driver exit "+Local(player));
                CheckHomeDrive();
                // Independent control points on the four timber caps. Avoid
                // their projecting noses where the feet begin the next rise.
                for(int i=0;i<4;i++)for(int j=-1;j<=1;j++){
                    var q=At(2.7f+j*.41f,7.251f+i*.315f);
                    float top=Top(q);
                    Require(!town.Blocked(q,.24f)&&Mathf.Abs(top-(ground+.324f-.16f*i))<.003f,
                        $"Hearth cap {i} side {j} y={top:F5}");
                }
                Require(town.Blocked(At(2.7f,4.7f),.24f)&&town.Blocked(At(1.17f,6.98f),.24f)&&
                    town.Blocked(At(4.23f,6.98f),.24f),"Hearth door and rail contacts");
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
                    bool eyes=porch>.23f;
                    if(eyes!=first){cuts++;first=eyes;}
                    var eye=lens.transform.position;
                    var cam=new Vector2(eye.x,-eye.z);
                    float arm=Vector2.Distance(player,cam);
                    bool visible=walker.gameObject.activeInHierarchy;
                    Require(page==0&&walking&&floor==null&&!inspecting&&!onFootView&&visible!=eyes&&
                        !town.Blocked(player,.24f)&&!town.InBuilding(player)&&!InParkedCar(player)&&
                        !town.InBuilding(cam)&&!InParkedCar(cam),
                        $"Hearth collision {frame} foot={q:F3} eye={Local(cam):F3} arm={arm:F3}");
                    float expected=key.StartsWith("W")?FootSpeed(false)/30:0;
                    Require(float.IsFinite(floorY)&&Mathf.Abs(walker.position.y-floorY-.009f)<.002f&&
                        Mathf.Abs(advance-expected)<.00035f&&Mathf.Abs(dy)<.08f,
                        $"Hearth movement {frame} {key} uv={q:F4} step={advance:F5} dy={dy:F5}");
                    if(q.x< -7.20f)Require(Mathf.Abs(walk-.026f)<.002f,"Hearth 1077 "+frame+" "+walk);
                    else if(q.x> -6.90f&&(q.x<1.19f||q.y>8.56f))
                        Require(Mathf.Abs(walk-.036f)<.002f,"Hearth 2428 "+frame+" "+walk);
                    if(q.x>1.2f&&q.y<7.02f)
                        Require(Mathf.Abs(floorY-(ground+.3395f))<.002f&&q.y>5.60f,"Hearth gallery "+q);
                    float left=0,right=0,boot=0,head=0;
                    if(eyes){
                        Require(arm<.001f&&Mathf.Abs(eye.y-floorY-1.648f)<.017f&&
                            Mathf.Abs(lens.fieldOfView-68)<.01f,"Hearth porch eyes "+frame);
                    }else{
                        left=TravelerSole(true);right=TravelerSole(false);
                        float support=Mathf.Min(left,right);
                        minSole=Mathf.Min(minSole,support);maxSole=Mathf.Max(maxSole,support);
                        armMin=Mathf.Min(armMin,arm);
                        boot=lens.WorldToViewportPoint(walker.position-Vector3.up*.05f).y;
                        head=lens.WorldToViewportPoint(walker.position+Vector3.up*1.92f).y;
                        Require(support>-.025f&&support<.10f&&arm>.95f&&arm<3.122f&&
                            head>.30f&&head<.995f&&Mathf.Abs(lens.fieldOfView-58)<.01f,
                            $"Hearth gait {frame} uv={q:F4} sole={support:F4} arm={arm:F3} head={head:F3}");
                    }
                    string shot=frame switch {
                        0=>"drive",120=>"garage",199=>"turn",255=>"join",320=>"path",416=>"landing",
                        463=>"stairs",472=>"step",498=>"gallery",518=>"door",565=>"out",
                        611=>"down",644=>"return",788=>"bend",849=>"wall",958=>"lane",1083=>"car",_=>null
                    };
                    if(shot!=null||film&&frame<=518){
                        var image=CaptureView();
                        Require(image&&image.width==1920&&image.height==1080,"Hearth 1080p readback");
                        float lo=1,hi=0;
                        for(int j=12;j<1080;j+=32)for(int i=12;i<1920;i+=32){
                            float l=image.GetPixel(i,j).grayscale;lo=Mathf.Min(lo,l);hi=Mathf.Max(hi,l);
                        }
                        Require(hi-lo>.04f,"Hearth blank capture "+frame);
                        if(shot!=null){
                            File.WriteAllBytes(Path.Combine(TestFolder,"hearth-"+shot+".png"),image.EncodeToPNG());shots++;
                        }
                        if(film&&frame<=518){
                            File.WriteAllBytes(Path.Combine(frames,frame.ToString("D4")+".jpg"),image.EncodeToJPG(94));movie++;
                        }
                        Destroy(image);
                    }
                    csv.WriteLine(System.FormattableString.Invariant($"{frame},{key},{(double)player.x:F6},{(double)player.y:F6},{q.x:F5},{q.y:F5},{grade:F5},{walk:F5},{porch:F5},{floorY:F5},{advance:F5},{dy:F5},{(double)eye.x:F6},{-(double)eye.z:F6},{eye.y:F5},{arm:F5},{(eyes?1:0)},{left:F5},{right:F5},{boot:F5},{head:F5},{heading:F6},{yaw:F6},{shot}"));
                    travel+=advance;peak=Mathf.Max(peak,Mathf.Abs(dy));prior=floorY;before=player;frame++;
                }
                Record("None");
                // TOA09 SWALK_CL 6408 runs through the last wooden tread.
                // Swing around that nose on the widened pad, then turn in.
                var legs=new (string key,int count)[]{
                    ("W",176),("WE",23),("W",38),("WE",9),("W",36),("WQ",8),("W",149),
                    ("Q",24),("W",55),("E",47),("W",55),("E",24),("W",149),("WE",8),
                    ("W",36),("WQ",9),("W",38),("WQ",23),("W",176)
                };
                foreach(var leg in legs){
                    foreach(char key in leg.key)castHeld.Add(key=='W'?Key.W:key=='Q'?Key.Q:Key.E);
                    for(int i=0;i<leg.count;i++){yield return end;Record(leg.key);}
                    castHeld.Clear();
                    if(frame==519)Require(Vector2.Distance(player,At(2.7f,5.774f))<.035f&&first,
                        "Hearth door turn "+Local(player));
                }
                csv.Flush();
                Require(frame==1084&&shots==17&&movie==(film?519:0)&&cuts==2&&
                    Vector2.Distance(player,At(-10.645f,17.82f))<.045f&&Mathf.Abs(travel-53.682f)<.045f,
                    $"Hearth route {frame} {shots} movie={movie} cuts={cuts} p={Local(player):F4} travel={travel:F4}");
                castTaps.Add(Key.F);yield return end;castTaps.Clear();
                Require(!walking&&!walker.gameObject.activeInHierarchy&&Vector2.Distance(player,carSlot)<.02f,
                    "Hearth return to car");
                Debug.Log($"AMHERST Hearth walk passed samples={frame} shots={shots} movie={movie} cuts={cuts} travel={travel:F3} peakStep={peak:F5} minArm={armMin:F3} soles={minSole:F4}/{maxSole:F4}");
            }finally{
                castTaps.Clear();castHeld.Clear();Time.captureDeltaTime=saved;
            }
        }
    }
}
