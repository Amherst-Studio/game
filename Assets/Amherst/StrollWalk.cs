using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // -strollWalk [-strollFilm]. Traverse the public walk via ordinary
        // W/Q/E, pausing at three overlooks. C toggles the normal eye camera.
        static string StrollKey(int i){
            if(i==0)return "None";
            string Look(int k,int sweep){
                if(k<=sweep)return "E";
                k-=sweep;
                if(k<=9)return "None";
                if(k==10||k==31)return "C";
                if(k==11||k==17||k==23)return "E";
                if(k==26||k==28||k==30||k>31)return "Q";
                return "None";
            }
            if(i>55&&i<=116)return Look(i-55,15);
            if(i>408&&i<=479)return Look(i-408,20);
            if(i>868&&i<=945)return Look(i-868,23);
            return i switch {
                54 or 147 or 189 or 252 or 319 or 372 or 398 or 496 or 639 or 672 or 719 or 752 or 770 or 840 or 971=>"WQ",
                _=>"W"
            };
        }
        IEnumerator StrollWalk(){
            Require(testing&&Keys==null&&auditTarget!=null&&lens.targetTexture==auditTarget&&
                lens.pixelWidth==1920&&lens.pixelHeight==1080&&page==0&&!cleanFrame&&!testThrottle&&
                castHeld.Count==0&&castTaps.Count==0,"Stroll isolated 1080p");
            bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-strollFilm")>=0;
            var frames=Path.Combine(TestFolder,"frames");
            if(film)Directory.CreateDirectory(frames);
            var end=new WaitForEndOfFrame();
            float old=Time.captureDeltaTime;
            using var csv=new StreamWriter(Path.Combine(TestFolder,"stroll-walk.csv"));
            csv.WriteLine("frame,key,east,south,grade,lift,floor,advance,stepY,eyeEast,eyeSouth,eyeY,arm,first,heelToeL,heelToeR,shoe,head,heading,yaw,shot");
            int shots=0,movie=0,cuts=0,aprons=0;
            float total=0,peak=0,minShoe=1,minArm=5;
            float Shoe(BodySide side){
                float Bottom(Vector3 p,float lift)=>lens.WorldToViewportPoint(p-lift*Vector3.up).y;
                return Mathf.Min(Bottom(side.ankle.position,side.heelHeight),Bottom(side.toe.position,side.toeHeight));
            }
            try{
                Time.captureFramerate=30;mute=true;clearDay=true;ChangeWeather(0);Navigate(-1);
                Place(new Vector2(659.22546f,-1038.443f),2.08f);
                walking=true;parked=data.stops[4].position;Pose(1);
                yield return Settle(32);yield return end;
                var before=player;
                float prior=data.Height(player)+town.WalkLift(player);
                for(int i=0;i<990;i++){
                    string key=StrollKey(i);
                    if(i>0){
                        if(key.StartsWith("W"))castHeld.Add(Key.W);
                        if(key.EndsWith("Q"))castHeld.Add(Key.Q);
                        if(key=="E")castHeld.Add(Key.E);
                        if(key=="C"){castTaps.Add(Key.C);cuts++;}
                        yield return end;castHeld.Clear();castTaps.Clear();
                    }
                    float g=data.Height(player),lift=town.WalkLift(player),y=g+lift;
                    float advance=Vector2.Distance(player,before),dy=y-prior;
                    bool first=i>=80&&i<101||i>=438&&i<459||i>=901&&i<922;
                    var eye=lens.transform.position;
                    var cam=new Vector2(eye.x,-eye.z);
                    float arm=Vector2.Distance(cam,player);
                    Require(page==0&&walking&&floor==null&&!inspecting&&onFootView==first&&
                        walker.gameObject.activeInHierarchy!=first&&!town.Blocked(player,.24f)&&
                        !town.InBuilding(player)&&!InParkedCar(player)&&!town.InBuilding(cam)&&!InParkedCar(cam),
                        $"Stroll collision or camera mode {i} at {player:F4} eye {cam:F4}");
                    bool apron=i>=371&&i<532||i>=764&&i<850;
                    if(apron)aprons++;
                    Require(Mathf.Abs(lift-(apron?.026f:.031f))<.0015f&&Mathf.Abs(y+.009f-walker.position.y)<.002f&&
                        Mathf.Abs(dy)<.015f&&Mathf.Abs(advance-(key.StartsWith("W")?FootSpeed(false)/30:0))<.00035f,
                        $"Stroll path {i} at {player:F5} lift={lift:F5} dy={dy:F5} advance={advance:F5}");
                    float left=0,right=0,shoe=0,head=0;
                    if(first){
                        Require(arm<.001f&&Mathf.Abs(eye.y-y-1.648f)<.017f&&Mathf.Abs(lens.fieldOfView-68)<.01f,"Stroll eyes "+i);
                    }else{
                        left=TravelerSole(true);right=TravelerSole(false);
                        float support=Mathf.Min(left,right);
                        shoe=Mathf.Min(Shoe(activePerson.left),Shoe(activePerson.right));
                        head=lens.WorldToViewportPoint(walker.position+Vector3.up*1.92f).y;
                        minShoe=Mathf.Min(minShoe,shoe);minArm=Mathf.Min(minArm,arm);
                        Require(support>-.025f&&support<.10f&&shoe>.005f&&head>.3f&&head<.995f&&
                            arm>1.5f&&arm<3.122f&&Mathf.Abs(lens.fieldOfView-58)<.01f,
                            $"Stroll framing {i} support={support:F4} shoe={shoe:F4} arm={arm:F3} head={head:F3}");
                    }
                    string shot=i switch {
                        0=>"start",55=>"west",78=>"home",94=>"home-eye",167=>"curve",334=>"approach",
                        370=>"near-lip",398=>"hoop-left",436=>"hoop",451=>"hoop-eye",532=>"far-lip",
                        641=>"verge",763=>"neighbor-lip",810=>"neighbor-drive",850=>"neighbor-edge",
                        899=>"neighbor",913=>"neighbor-eye",989=>"finish",_=>null
                    };
                    if(shot!=null||film){
                        var img=CaptureView();
                        Require(img&&img.width==1920&&img.height==1080,"Stroll capture "+i);
                        if(shot!=null){
                            File.WriteAllBytes(Path.Combine(TestFolder,"stroll-"+shot+".png"),img.EncodeToPNG());shots++;
                        }
                        if(film){
                            File.WriteAllBytes(Path.Combine(frames,i.ToString("D4")+".jpg"),img.EncodeToJPG(87));movie++;
                        }
                        Destroy(img);
                    }
                    csv.WriteLine(System.FormattableString.Invariant($"{i},{key},{(double)player.x:F6},{(double)player.y:F6},{g:F5},{lift:F5},{y:F5},{advance:F5},{dy:F5},{(double)eye.x:F6},{-(double)eye.z:F6},{eye.y:F5},{arm:F5},{(first?1:0)},{left:F5},{right:F5},{shoe:F5},{head:F5},{heading:F6},{yaw:F6},{shot}"));
                    peak=Mathf.Max(peak,Mathf.Abs(dy));total+=advance;
                    before=player;prior=y;
                }
                csv.Flush();
                Require(shots==18&&movie==(film?990:0)&&cuts==6&&aprons==247&&Mathf.Abs(total-42.377f)<.03f&&
                    Vector2.Distance(player,new Vector2(699.837f,-1037.282f))<.02f,"Stroll endpoint "+player);
                Debug.Log($"AMHERST Stroll walk passed samples=990 shots={shots} movie={movie} cuts={cuts} travel={total:F3} peakStep={peak:F5} minArm={minArm:F3} shoe={minShoe:F4}");
            }finally{castTaps.Clear();castHeld.Clear();Time.captureDeltaTime=old;}
        }
    }
}
