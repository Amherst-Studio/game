using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // Registered 33+64 driveway crossing, in game metres east/south.
        // Local s is positive toward school. Offsets at the lips are game
        // surface heights, independent of any claim about the real grade.
        static readonly Vector2 RampCenter=new Vector2(41.040823f,307.58743f);
        static readonly Vector2 RampAxis=new Vector2(.9973461023f,.0728062655f);
        static readonly Vector2 RampAcross=new Vector2(-RampAxis.y,RampAxis.x);
        const float RampEdge=4.2672f,RampLip=RampEdge+.045f;
        static Vector2 RampAt(float s,float v=0)=>RampCenter+s*RampAxis+v*RampAcross;
        static float RampRise(int side,float s){
            if(s<0)return 0;
            if(s<=.762f)return Mathf.Lerp(.012f,.014f,s/.762f);
            float mid=side<0?.025f:.017f;
            if(s<=1.22f)return Mathf.Lerp(.014f,mid,(s-.762f)/.458f);
            float length=(side<0?6.9f:6.5f)*.3048f;
            return s<=length?Mathf.Lerp(mid,side<0?.039f:.019f,(s-1.22f)/(length-1.22f)):float.NaN;
        }

        // Re-read the actual white triangles with the native paint decoder.
        // The live mesh's staging buffers have already returned to its pool.
        void RampStations(){
            var cell=WorldData.Cell(RampCenter);
            var bytes=data.controls.Paint(cell).ToArray();
            var mesh=Neighborhood.DecodePaint(bytes,cell,data);
            Require(mesh!=null&&mesh.count>0&&town.Tile(RampCenter)!=null,"Wildwood ramp missing paint");
            float White(Vector2 p){
                for(int i=0;i<mesh.count;i+=3){
                    if(bytes[i/3*13]!=0)continue;
                    var a=mesh.p[i];var b=mesh.p[i+1]-a;var c=mesh.p[i+2]-a;
                    float det=b.x*c.z-b.z*c.x;
                    if(Mathf.Abs(det)<1e-8f)continue;
                    float x=p.x-a.x,z=-p.y-a.z;
                    float u=(x*c.z-z*c.x)/det,v=(z*b.x-x*b.z)/det;
                    if(u>=-.0001f&&v>=-.0001f&&u+v<=1.0001f)return a.y+u*b.y+v*c.y;
                }
                return float.NaN;
            }
            int painted=0,gaps=0,profiles=0;
            void Check(float s,float v,bool white){
                var p=RampAt(s,v);
                float lift=town.WalkLift(p),rise=White(p)-data.Height(p);
                Require(lift<.001f&&(white?Mathf.Abs(rise-.012f)<.001f:float.IsNaN(rise)),
                    $"Wildwood ramp paint s={s:F4} v={v:F4} rise={rise:F5} lift={lift:F5} white={white}");
                if(white)painted++;else gaps++;
            }
            // Both outer rails, then each bar and open interval, including
            // witnesses just inside and outside the seven 0.6096 m strokes.
            for(int i=-42;i<=42;i++){
                Check(.1f*i,-1.0668f,true);Check(.1f*i,1.0668f,true);
            }
            for(int j=-2;j<=2;j++){
                for(int k=-3;k<=3;k++){
                    float s=1.2192f*k,v=.42f*j;
                    Check(s,v,true);
                    for(int sign=-1;sign<=1;sign+=2){
                        Check(s+.285f*sign,v,true);Check(s+.325f*sign,v,false);
                    }
                    if(k<3)Check(s+.6096f,v,false);
                }
            }
            // 74 profiles across the same clear width as the packed-world
            // survey. The 45 mm margin must end before the first tread.
            var marks=new[]{-.010f,.010f,.381f,.762f,1.22f,1.75f};
            for(int side=-1;side<=1;side+=2)for(int j=-18;j<=18;j++){
                float v=.05f*j;
                foreach(float s in marks){
                    var p=RampAt(side*(RampLip+s),v);
                    float rise=town.WalkLift(p);
                    Require(Mathf.Abs(rise-RampRise(side,s))<.0015f&&!town.Blocked(p,.24f)&&
                        !InParkedCar(p)&&float.IsNaN(White(p)),
                        $"Wildwood ramp contact side={side} v={v:F3} s={s:F3} lift={rise:F5} at {p:F5}");
                }
                profiles++;
            }
            Require(painted==275&&gaps==100&&profiles==74,"Wildwood ramp station count");
            Debug.Log($"AMHERST ramp stations paint={painted} gaps={gaps} profiles={profiles} contacts={profiles*marks.Length}");
        }

        // -amherstTest -rampWalk [-rampFilm]. The film retains the entire
        // eastbound take. A stationary reset of view separates the takes.
        IEnumerator WildwoodRampWalk(){
            Require(testing&&Keys==null&&auditTarget!=null&&lens.pixelWidth==1920&&lens.pixelHeight==1080,
                "Wildwood ramp isolated 1080p camera");
            bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rampFilm")>=0;
            var frames=Path.Combine(TestFolder,"frames");
            if(film)Directory.CreateDirectory(frames);
            using var log=new StreamWriter(Path.Combine(TestFolder,"ramp-walk.csv"));
            log.WriteLine("pass,frame,key,east,south,s,v,floor,lift,heelToeL,heelToeR,advance,stepY,eyeEast,eyeSouth,eyeY,arm,foot,head,shot");
            var end=new WaitForEndOfFrame();
            const int hz=30;
            float old=Time.captureDeltaTime,step=FootSpeed(false)/hz;
            int half=Mathf.RoundToInt(7.172f/step),lip=Mathf.RoundToInt(4.51f/step);
            var match=new Vector3[2*half+1];
            try{
                Time.captureFramerate=hz;
                mute=true;clearDay=true;page=0;cleanFrame=false;
                ChangeWeather(0);Navigate(-1);Jump(2);
                yield return Settle(30);
                castTaps.Add(Key.F);yield return null;castTaps.Clear();
                Require(walking&&!InParkedCar(player),"Wildwood ramp car exit");
                player=RampAt(-half*step);
                float distance=0,peak=0,minArm=99,matchError=0,minSole=99,maxSupport=0;
                int shots=0,total=0;
                for(int pass=0;pass<=1;pass++){
                    int dir=pass==0?1:-1;
                    string label=dir>0?"east":"west";
                    heading=bodyAngle=yaw=WorldData.Heading(dir*RampAxis);
                    gaze=0;pitch=.74f;Pose(1);
                    yield return Settle(22);yield return end;
                    if(pass==0)RampStations();
                    var prev=player;
                    float last=data.Height(player)+town.WalkLift(player);
                    int west=0,east=0,road=0;
                    for(int i=0;i<=2*half;i++){
                        if(i>0){castHeld.Add(Key.W);yield return end;}
                        float s=Vector2.Dot(player-RampCenter,RampAxis),v=Vector2.Dot(player-RampCenter,RampAcross);
                        float lift=town.WalkLift(player),y=data.Height(player)+lift;
                        float advance=Vector2.Distance(player,prev),delta=y-last;
                        int station=dir*(i-half);
                        Require(Mathf.Abs(s-station*step)<.006f&&Mathf.Abs(v)<.006f&&
                            Mathf.Abs(advance-(i==0?0:step))<.00035f&&Mathf.Abs(delta)<.020f,
                            $"Wildwood ramp stride {label} {i} s={s:F5} v={v:F5} advance={advance:F5} dy={delta:F5}");
                        float offset=Mathf.Abs(s)-RampLip;
                        float expected=RampRise(s<0?-1:1,offset);
                        Require(float.IsFinite(expected)?Mathf.Abs(lift-expected)<.0015f:lift>.009f&&lift<.065f,
                            $"Wildwood ramp lift {label} {i} s={s:F5} lift={lift:F5} expected={expected:F5}");
                        if(offset<0)road++;else if(s<0)west++;else east++;
                        var point=new Vector3(player.x,y,-player.y);
                        if(pass==0)match[i]=point;
                        else matchError=Mathf.Max(matchError,Vector3.Distance(point,match[2*half-i]));
                        var eye=lens.transform.position;var camera=new Vector2(eye.x,-eye.z);
                        float arm=Vector2.Distance(player,camera),left=TravelerSole(true),right=TravelerSole(false);
                        float support=Mathf.Min(left,right);
                        Require(page==0&&walking&&floor==null&&!inspecting&&!onFootView&&walker.gameObject.activeInHierarchy&&
                            !town.Blocked(player,.24f)&&!town.InBuilding(player)&&!InParkedCar(player)&&
                            !town.InBuilding(camera)&&!InParkedCar(camera)&&arm>3.04f&&
                            Mathf.Abs(walker.position.y-y-.009f)<.002f&&support>-.02f&&support<.09f,
                            $"Wildwood ramp contact {label} {i} arm={arm:F4} soles={left:F4}/{right:F4} root={walker.position.y:F4} y={y:F4}");
                        var foot=lens.WorldToViewportPoint(walker.position-Vector3.up*.05f);
                        var head=lens.WorldToViewportPoint(walker.position+Vector3.up*1.92f);
                        Require(foot.z>0&&head.z>0&&foot.y>.035f&&head.y<.975f&&foot.x>.1f&&foot.x<.9f,
                            $"Wildwood ramp framing {label} {i} {foot} {head}");
                        string key=i==0?"None":"W";
                        string mark=i==0?"start":i==half-lip?"near":i==half?"middle":i==half+lip?"far":i==2*half?"end":null;
                        string shot=mark==null?null:"ramp-"+label+"-"+mark;
                        if(shot!=null||film&&pass==0){
                            var image=CaptureView();
                            Require(image&&image.width==1920&&image.height==1080,"Wildwood ramp camera readback");
                            float lo=1,hi=0;
                            for(int b=12;b<1080;b+=32)for(int a=12;a<1920;a+=32){
                                float l=image.GetPixel(a,b).grayscale;lo=Mathf.Min(lo,l);hi=Mathf.Max(hi,l);
                            }
                            Require(hi-lo>.04f,"Wildwood ramp blank "+label+" "+i);
                            if(shot!=null){File.WriteAllBytes(Path.Combine(TestFolder,shot+".png"),image.EncodeToPNG());shots++;}
                            if(film&&pass==0)File.WriteAllBytes(Path.Combine(frames,i.ToString("D4")+".jpg"),image.EncodeToJPG(94));
                            Destroy(image);
                        }
                        log.WriteLine(System.FormattableString.Invariant($"{label},{i},{key},{player.x:F5},{player.y:F5},{s:F5},{v:F5},{y:F5},{lift:F5},{left:F5},{right:F5},{advance:F5},{delta:F5},{eye.x:F5},{-eye.z:F5},{eye.y:F5},{arm:F5},{foot.y:F5},{head.y:F5},{shot}"));
                        distance+=advance;peak=Mathf.Max(peak,Mathf.Abs(delta));minArm=Mathf.Min(minArm,arm);
                        minSole=Mathf.Min(minSole,support);maxSupport=Mathf.Max(maxSupport,support);
                        prev=player;last=y;total++;
                    }
                    castHeld.Clear();
                    Require(west*step>2.8f&&east*step>2.8f&&road*step>8.50f,
                        $"Wildwood ramp pass {label} stations {west}/{road}/{east}");
                }
                log.Flush();
                Require(shots==10&&total==match.Length*2&&Mathf.Abs(distance-4*half*step)<.015f&&matchError<.001f,
                    $"Wildwood ramp coverage shots={shots} samples={total} distance={distance:F4} error={matchError:F6}");
                Debug.Log($"AMHERST Wildwood ramp passed samples={total} shots={shots} travel={distance:F3} peakStep={peak:F5} minArm={minArm:F4} sole={minSole:F5}..{maxSupport:F5} match={matchError:F6} movie={(film?match.Length:0)}");
            }finally{
                castTaps.Clear();castHeld.Clear();Time.captureDeltaTime=old;
            }
        }
    }
}
