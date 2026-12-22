using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // Independent piecewise-linear expectation for SWALK 7386. Survey
        // U,V below include the registration once. The north and south edges
        // are skewed, so distance from the pole cannot identify the landing.
        static float WildwoodLinkLift(Vector2 q){
            var nw=new Vector2(-44.96311f,-34.74592f);
            var ne=new Vector2(-41.86471f,-34.82031f);
            var sw=new Vector2(-44.87979f,-28.71832f);
            var se=new Vector2(-41.73301f,-28.73995f);
            float Det(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
            float Sample(Vector2 a,Vector2 b,Vector2 c,float x,float y,float z){
                var e=b-a;var f=c-a;var p=q-a;
                float det=Det(e,f),s=Det(p,f)/det,t=Det(e,p)/det;
                if(s<-.00001f||t<-.00001f||s+t>1.00001f)return float.NaN;
                return x+s*(y-x)+t*(z-x);
            }
            // Each of the ramps and the landing splits from its NW to SE
            // corner before it is cut to the shared terrain triangles.
            var left=nw;var right=ne;float from=.016f;
            for(int i=0;i<3;i++){
                float station=i==0?.25f:i==1?.61f:1f;
                float to=i==2?.016f:.104f;
                var l=Vector2.Lerp(nw,sw,station);var r=Vector2.Lerp(ne,se,station);
                float lift=Sample(left,l,r,from,to,to);
                if(float.IsFinite(lift))return lift;
                lift=Sample(left,r,right,from,to,from);
                if(float.IsFinite(lift))return lift;
                left=l;right=r;from=to;
            }
            return float.NaN;
        }
        // -amherstTest -wildWalk. The optional -wildWalkFilm also writes
        // fixed-time JPEGs. This is an input and geometry check, not timing.
        IEnumerator WildwoodWalk(){
            Require(testing&&Keys==null&&lens.pixelWidth==1920&&lens.pixelHeight==1080,"Wildwood native 1080p walk");
            bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-wildWalkFilm")>=0;
            var folder=Path.Combine(TestFolder,"frames");
            Directory.CreateDirectory(film?folder:TestFolder);
            var end=new WaitForEndOfFrame();
            const float dt=1f/30,step=1.63f*dt;
            float priorStep=Time.captureDeltaTime;
            var origin=new Vector2(155.9f,253.65f);
            var u=new Vector2(Mathf.Cos(-.675f),Mathf.Sin(-.675f));
            var v=new Vector2(-u.y,u.x);
            Vector2 At(float x,float z)=>origin+x*u+z*v;
            Vector2 Local(Vector2 p)=>new Vector2(Vector2.Dot(p-origin,u),Vector2.Dot(p-origin,v));
            var pole=At(-43.29599f,-31.37567f);
            using var log=new StreamWriter(Path.Combine(TestFolder,"wild-walk.csv"));
            log.WriteLine("frame,key,east,south,u,v,floor,lift,eyeEast,eyeSouth,eyeY,arm,advance,stepY,foot,head,shot");
            try{
                Time.captureFramerate=30;
                // cleanFrame disables the movement branch of Update. The
                // offscreen audit target already excludes the screen HUD.
                mute=true;clearDay=true;page=0;cleanFrame=false;
                ChangeWeather(0);Navigate(-1);Jump(2);
                yield return Settle(30);
                // Leave the car at its usual school stop. Establish one initial
                // on-foot mark. Every subsequent movement goes through Update.
                castTaps.Add(Key.F);yield return null;castTaps.Clear();
                Require(walking&&!InParkedCar(player),"Wildwood exit");
                player=At(-44.08f,-35.62f);
                heading=bodyAngle=yaw=WorldData.Heading(v);
                gaze=0;pitch=.14f;Pose(1);
                yield return Settle(26);
                yield return end;
                Require(town.Tile(player)!=null&&town.Tile(At(-42.6f,1))!=null&&
                    town.InBuilding(pole)&&town.Blocked(pole,.24f)&&
                    !town.Blocked(pole-u*.74f,.24f)&&!town.Blocked(pole+u*.74f,.24f),
                    "Wildwood missing or obstructed pole bypass");
                for(int i=0;i<24;i++){
                    float angle=i*Mathf.PI/12;
                    var shoe=pole+.22f*(u*Mathf.Cos(angle)+v*Mathf.Sin(angle));
                    Require(Mathf.Abs(town.WalkLift(shoe)-.104f)<.002f,"Wildwood flag base "+i);
                }
                int frame=0,shots=0,doors=0,west=0,east=0,ramps=0;
                float travel=0,peak=0,clearance=99,armMin=99;
                var before=player;
                float prior=data.Height(before)+town.WalkLift(before);
                void Record(Key key,string shot){
                    var q=Local(player);
                    float lift=town.WalkLift(player),floorY=data.Height(player)+lift;
                    var eye=lens.transform.position;
                    var camera=new Vector2(eye.x,-eye.z);
                    float arm=Vector2.Distance(player,camera),advance=Vector2.Distance(before,player);
                    float delta=floorY-prior,d=Vector2.Distance(player,pole);
                    Require(page==0&&walking&&!inspecting&&!onFootView&&walker.gameObject.activeInHierarchy&&
                        lens.pixelWidth==1920&&lens.pixelHeight==1080,"Wildwood lost gameplay view "+frame);
                    Require(!town.InBuilding(player)&&!town.Blocked(player,.24f)&&!InParkedCar(player)&&
                        !town.InBuilding(camera)&&!InParkedCar(camera)&&d>.60f&&arm>3.04f,
                        $"Wildwood clipped {frame} uv={q:F4} eye={Local(camera):F4} arm={arm:F4}");
                    Require(float.IsFinite(floorY)&&Mathf.Abs(delta)<.025f&&
                        Mathf.Abs(walker.position.y-floorY-.009f)<.002f&&
                        Mathf.Abs(advance-(key==Key.None?0:step))<.00035f,
                        $"Wildwood motion {frame} {key} uv={q:F4} dy={delta:F5} advance={advance:F5} lift={lift:F4}");
                    float link=WildwoodLinkLift(q);
                    if(float.IsFinite(link)){
                        Require(Mathf.Abs(lift-link)<.002f,
                            $"Wildwood 7386 {frame} uv={q:F5} lift={lift:F5} expected={link:F5}");
                    }
                    if(q.y> -34.72f&&q.y< -28.81f){
                        Require(float.IsFinite(link)&&lift>.012f&&lift<.106f,"Wildwood missing 7386 "+q);
                        if(Mathf.Abs(q.y+31.37567f)<.38f){
                            if(q.x< -43.29599f)west++;else east++;
                        }
                    }
                    if(q.y> -9.42f&&q.y< -6.20f){
                        float expected=Mathf.Lerp(.016f,.098f,Mathf.InverseLerp(-9.43f,-7.29f,q.y));
                        Require(Mathf.Abs(lift-expected)<.002f,"Wildwood curb return "+q+" lift="+lift);
                        ramps++;
                    }
                    if(q.y>=-6.2f)Require(lift>.012f&&lift<.125f,"Wildwood unsupported entrance "+q);
                    var foot=lens.WorldToViewportPoint(walker.position-Vector3.up*.05f);
                    var head=lens.WorldToViewportPoint(walker.position+Vector3.up*1.92f);
                    Require(foot.z>0&&head.z>0&&foot.y>.035f&&head.y<.975f&&foot.x>.1f&&foot.x<.9f,
                        $"Wildwood framing {frame} foot={foot} head={head}");
                    if(shot!=null||film){
                        var image=CaptureView();
                        Require(image&&image.width==1920&&image.height==1080,"Wildwood 1080p readback");
                        if(shot!=null){
                            float lo=1,hi=0;
                            for(int y=12;y<1080;y+=32)for(int x=12;x<1920;x+=32){
                                float l=image.GetPixel(x,y).grayscale;lo=Mathf.Min(lo,l);hi=Mathf.Max(hi,l);
                            }
                            Require(hi-lo>.04f,"Wildwood empty capture "+shot);
                            File.WriteAllBytes(Path.Combine(TestFolder,shot+".png"),image.EncodeToPNG());shots++;
                        }
                        if(film)File.WriteAllBytes(Path.Combine(folder,frame.ToString("D4")+".jpg"),image.EncodeToJPG(94));
                        Destroy(image);
                    }
                    log.WriteLine(System.FormattableString.Invariant($"{frame},{key},{player.x:F5},{player.y:F5},{q.x:F5},{q.y:F5},{floorY:F5},{lift:F5},{eye.x:F5},{-eye.z:F5},{eye.y:F5},{arm:F5},{advance:F5},{delta:F5},{foot.y:F5},{head.y:F5},{shot}"));
                    travel+=advance;peak=Mathf.Max(peak,Mathf.Abs(delta));clearance=Mathf.Min(clearance,d);
                    armMin=Mathf.Min(armMin,arm);before=player;prior=floorY;frame++;
                }
                Record(Key.None,"wild-start");
                // Fixed facing keeps the real follow camera behind the walker
                // while backing out, avoiding a camera swing through the pole.
                var legs=new (Key key,float target,string shot)[]{
                    (Key.W,-32.32f,"wild-west-pole"),(Key.W,-26.05f,null),
                    (Key.A,-42.51f,null),(Key.S,-35.55f,null),
                    (Key.W,-31.78f,"wild-east-pole"),(Key.W,-23.5f,null),
                    (Key.D,-43.26f,null),(Key.W,-13.4f,"wild-front"),
                    (Key.W,-8.45f,"wild-cut"),(Key.W,-2.10f,null),
                    (Key.D,-44.1645f,null),(Key.W,1.01f,null),(Key.S,-2.10f,null),
                    (Key.A,-43.1215f,null),(Key.W,1.01f,"wild-door"),(Key.S,-2.10f,null),
                    (Key.A,-42.0785f,null),(Key.W,1.01f,null),(Key.S,-2.10f,null),
                    (Key.A,-41.0355f,null),(Key.W,1.01f,null)
                };
                foreach(var leg in legs){
                    bool side=leg.key==Key.A||leg.key==Key.D;
                    var q=Local(player);
                    int count=Mathf.RoundToInt(Mathf.Abs(leg.target-(side?q.x:q.y))/step);
                    Require(count>0&&count<300,"Wildwood route length");
                    castHeld.Add(leg.key);
                    for(int i=0;i<count;i++){
                        yield return end;
                        Record(leg.key,i==count-1?leg.shot:null);
                    }
                    castHeld.Clear();q=Local(player);
                    Require(Mathf.Abs(leg.target-(side?q.x:q.y))<.031f,"Wildwood missed mark "+leg.target+" at "+q);
                    if(leg.key==Key.W&&leg.target>0){
                        var inside=At(q.x,1.61f);
                        Require(Mathf.Abs(q.x-(-44.1645f+doors*1.043f))<.031f&&Mathf.Abs(prior-3.853f)<.002f&&
                            town.InBuilding(inside)&&town.Blocked(inside,.24f),"Wildwood door "+doors);
                        doors++;
                    }
                }
                log.Flush();
                Require(shots==6&&doors==4&&west>=12&&east>=24&&ramps>=56&&travel>67,
                    $"Wildwood coverage {shots} doors={doors} pole={west}/{east} ramp={ramps} travel={travel:F3}");
                Debug.Log($"AMHERST Wildwood walk passed frames={frame} shots={shots} doors={doors} pole={west}/{east} ramp={ramps} travel={travel:F3} peakStep={peak:F4} minArm={armMin:F3} minPole={clearance:F3}");
            }finally{
                castTaps.Clear();castHeld.Clear();Time.captureDeltaTime=priorStep;
            }
        }
    }
}
