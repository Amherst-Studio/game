using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // Map axes from scripts/field/strong/evidence.json. Positive station
        // is eastbound. The actual approach is oblique to both ends.
        static readonly Vector2 StrongOrigin=new Vector2(48.4935f,203.9205f);
        static readonly Vector2 StrongT=new Vector2(.91563115f,-.40201941f);
        static readonly Vector2 StrongN=new Vector2(-StrongT.y,StrongT.x);
        static Vector2 StrongAt(float s,float v)=>StrongOrigin+s*StrongT+v*StrongN;

        void StrongFootStations(){
            var cell=WorldData.Cell(StrongOrigin);
            var raw=data.controls.Paint(cell).ToArray();
            var paint=Neighborhood.DecodePaint(raw,cell,data);
            Require(paint!=null&&town.Tile(StrongOrigin)!=null,"Strong crossing missing");
            // Check the loaded mark height and confirm that no walking
            // panel masks the paint or continues between the bars.
            int white=0,gaps=0;
            void Sample(float s,float v,bool mark=true){
                var p=StrongAt(s,v);
                float rise=float.NaN;
                for(int i=0;i<paint.count;i+=3){
                    if(raw[13*(i/3)]!=0)continue;
                    var a=paint.p[i];var b=paint.p[i+1]-a;var c=paint.p[i+2]-a;
                    float det=b.x*c.z-c.x*b.z;
                    if(Mathf.Abs(det)<1e-8f)continue;
                    float x=p.x-a.x,z=-p.y-a.z,u=(x*c.z-z*c.x)/det,w=(z*b.x-x*b.z)/det;
                    if(u<-.0001f||w<-.0001f||u+w>1.0001f)continue;
                    rise=a.y+u*b.y+w*c.y-data.Height(p);break;
                }
                Require(town.WalkLift(p)<.001f&&(mark?Mathf.Abs(rise-.012f)<.001f:float.IsNaN(rise)),
                    $"Strong paint s={s:F3} v={v:F3} rise={rise:F4} mark={mark}");
                if(mark)white++;else gaps++;
            }
            var bars=new[]{-7.31681f,-5.93633f,-4.65657f,-3.29579f,-1.99594f,-.67547f,
                            .66470f,2.07564f,3.31549f,4.67627f,5.95603f,7.31681f};
            for(int i=0;i<bars.Length;i++){
                for(int j=-1;j<=1;j++)Sample(bars[i],.68f*j);
                if(i>0)Sample(.5f*(bars[i]+bars[i-1]),0,false);
            }
            for(int i=-15;i<=15;i++){Sample(.5f*i,-1.02f);Sample(.5f*i,1.02f);}
            int profiles=0;
            for(int side=-1;side<=1;side+=2)for(int j=-7;j<=7;j++){
                float v=.1f*j;
                float edge=side<0?-8.9477f+.403f*v:8.001635f-.1956f*v;
                var road=StrongAt(edge-.012f*side,v);
                var tip=StrongAt(edge+.105f*side,v);
                var ramp=StrongAt(edge+.46f*side,v);
                Require(town.WalkLift(road)<.001f&&Mathf.Abs(town.WalkLift(tip)-.012f)<.006f&&
                    town.WalkLift(ramp)>.009f&&!town.Blocked(tip,.24f)&&!town.Blocked(ramp,.24f),
                    $"Strong landing side={side} v={v:F2} tip={town.WalkLift(tip):F5} rise={town.WalkLift(ramp):F5}");
                profiles++;
            }
            Require(white==98&&gaps==11&&profiles==30,"Strong coverage");
            Debug.Log($"AMHERST Strong stations paint={white} gaps={gaps} profiles={profiles}");
        }

        // -strongWalk [-strongFilm]. Both 417-frame passes use the same
        // key input as play. Record only the 319 frames spanning both lips.
        IEnumerator StrongWalk(){
            Require(testing&&auditTarget!=null&&Keys==null&&lens.pixelWidth==1920&&lens.pixelHeight==1080,
                "Strong isolated 1080p capture");
            bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-strongFilm")>=0;
            var frames=Path.Combine(TestFolder,"frames");
            if(film)Directory.CreateDirectory(frames);
            using var csv=new StreamWriter(Path.Combine(TestFolder,"strong-walk.csv"));
            csv.WriteLine("pass,frame,key,east,south,s,v,floor,lift,heelToeL,heelToeR,advance,stepY,eyeEast,eyeSouth,eyeY,arm,foot,head,shot");
            const int hz=30,half=208,limit=2*half,first=49,last=367;
            float old=Time.captureDeltaTime,step=FootSpeed(false)/hz;
            var end=new WaitForEndOfFrame();
            var along=(StrongT+.035f*StrongN).normalized;
            var middle=StrongAt(-.5225f,.40f-.5225f*.035f);
            var record=new Vector3[limit+1];
            float peak=0,travel=0,divergence=0;
            int shots=0,movie=0;
            try{
                Time.captureFramerate=hz;
                mute=true;clearDay=true;page=0;cleanFrame=false;
                ChangeWeather(0);Navigate(-1);Jump(2);
                yield return Settle(30);
                castTaps.Add(Key.F);yield return null;castTaps.Clear();
                Require(walking&&!InParkedCar(player),"Strong car exit");
                player=middle-half*step*along;
                for(int dir=1;dir>=-1;dir-=2){
                    string pass=dir==1?"east":"west";
                    // Hold at the end of the first take to reverse the camera.
                    // The player stays at the last real step, with no reset.
                    heading=bodyAngle=yaw=WorldData.Heading(dir*along);gaze=0;pitch=.74f;
                    Pose(1);yield return Settle(24);yield return end;
                    if(dir==1)StrongFootStations();
                    var prev=player;
                    float prior=data.Height(player)+town.WalkLift(player);
                    int west=0,east=0,cross=0;
                    for(int i=0;i<=limit;i++){
                        if(i>0){castHeld.Add(Key.W);yield return end;}
                        float s=Vector2.Dot(player-StrongOrigin,StrongT),v=Vector2.Dot(player-StrongOrigin,StrongN);
                        float lift=town.WalkLift(player),y=data.Height(player)+lift;
                        float advance=Vector2.Distance(player,prev),dy=y-prior;
                        var pos=new Vector3(player.x,y,-player.y);
                        if(dir==1)record[i]=pos;
                        else divergence=Mathf.Max(divergence,Vector3.Distance(pos,record[limit-i]));
                        Require(Vector2.Distance(player,middle+dir*(i-half)*step*along)<.006f&&
                            Mathf.Abs(advance-(i==0?0:step))<.00035f&&Mathf.Abs(dy)<.025f&&
                            !town.Blocked(player,.24f)&&!town.InBuilding(player)&&!InParkedCar(player),
                            $"Strong step {pass} {i} s={s:F4} v={v:F4} y={y:F4} dy={dy:F5} advance={advance:F4}");
                        if(s< -9.05f)west++;else if(s>8.05f)east++;else if(s> -8.86f&&s<7.82f)cross++;
                        if(s< -9.05f||s>8.05f)Require(lift>.009f&&lift<.19f,$"Strong landing {pass} {i} lift={lift:F5}");
                        if(s> -8.86f&&s<7.82f)Require(lift<.001f,$"Strong road {pass} {i} lift={lift:F5}");
                        float left=TravelerSole(true),right=TravelerSole(false),support=Mathf.Min(left,right);
                        var eye=lens.transform.position;var camera=new Vector2(eye.x,-eye.z);
                        float arm=Vector2.Distance(player,camera);
                        var foot=lens.WorldToViewportPoint(walker.position-Vector3.up*.05f);
                        var head=lens.WorldToViewportPoint(walker.position+Vector3.up*1.92f);
                        Require(page==0&&walking&&floor==null&&!inspecting&&!onFootView&&walker.gameObject.activeInHierarchy&&
                            Mathf.Abs(walker.position.y-y-.009f)<.002f&&support>-.02f&&support<.09f&&arm>3.04f&&
                            !town.InBuilding(camera)&&!InParkedCar(camera)&&foot.z>0&&head.z>0&&
                            foot.y>.035f&&head.y<.975f&&foot.x>.10f&&foot.x<.90f,
                            $"Strong contact {pass} {i} soles={left:F4}/{right:F4} camera={arm:F4} root={walker.position.y:F4} y={y:F4}");
                        string mark=i==0?"start":i==first?"lip":i==85?"enter":i==half?"middle":
                            i==limit-85?"leave":i==last?"rise":i==limit?"end":null;
                        string shot=mark==null?null:"strong-foot-"+pass+"-"+mark;
                        bool movingFrame=film&&dir==1&&i>=first&&i<=last;
                        if(shot!=null||movingFrame){
                            var image=CaptureView();
                            Require(image&&image.width==1920&&image.height==1080,"Strong frame readback");
                            float lo=1,hi=0;
                            for(int b=12;b<1080;b+=32)for(int a=12;a<1920;a+=32){
                                float l=image.GetPixel(a,b).grayscale;lo=Mathf.Min(lo,l);hi=Mathf.Max(hi,l);
                            }
                            Require(hi-lo>.04f,$"Strong blank {pass} {i}");
                            if(shot!=null){File.WriteAllBytes(Path.Combine(TestFolder,shot+".png"),image.EncodeToPNG());shots++;}
                            if(movingFrame){File.WriteAllBytes(Path.Combine(frames,movie.ToString("D4")+".jpg"),image.EncodeToJPG(94));movie++;}
                            Destroy(image);
                        }
                        string key=i==0?"None":"W";
                        csv.WriteLine(System.FormattableString.Invariant($"{pass},{i},{key},{player.x:F5},{player.y:F5},{s:F5},{v:F5},{y:F5},{lift:F5},{left:F5},{right:F5},{advance:F5},{dy:F5},{eye.x:F5},{-eye.z:F5},{eye.y:F5},{arm:F5},{foot.y:F5},{head.y:F5},{shot}"));
                        travel+=advance;peak=Mathf.Max(peak,Mathf.Abs(dy));prev=player;prior=y;
                    }
                    castHeld.Clear();
                    Require(west>=50&&east>=50&&cross>=306,$"Strong coverage {pass} {west}/{cross}/{east}");
                }
                csv.Flush();
                Require(shots==14&&movie==(film?319:0)&&divergence<.001f&&Mathf.Abs(travel-limit*step*2)<.015f,
                    $"Strong coverage shots={shots} movie={movie} divergence={divergence:F5} distance={travel:F3}");
                Debug.Log($"AMHERST Strong walk passed samples={2*record.Length} shots={shots} travel={travel:F3} peakStep={peak:F5} match={divergence:F6} movie={movie}");
            }finally{
                castTaps.Clear();castHeld.Clear();Time.captureDeltaTime=old;
            }
        }
    }
}
