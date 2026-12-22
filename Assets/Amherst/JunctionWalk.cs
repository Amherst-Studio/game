using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // North Whitney Street at Main, measured eastward
        // between SWALK 5306 and 5171. Positive lateral is south.
        static readonly Vector2 JunctionMid=new Vector2(537.480f,1574.815f);
        static readonly Vector2 JunctionAlong=new Vector2(.99854554f,.05391472f);
        static readonly Vector2 JunctionAcross=new Vector2(-JunctionAlong.y,JunctionAlong.x);
        static Vector2 JunctionPoint(float s,float v)=>JunctionMid+s*JunctionAlong+v*JunctionAcross;

        // Arc intersections at 50 mm intervals, extracted from both town
        // polygons independently of the triangles used for WalkLift.
        void JunctionFootStations(){
            var west=new[]{-6.53903f,-6.58915f,-6.63928f,-6.68940f,-6.74446f,-6.80387f,
                -6.86329f,-6.92270f,-6.98212f,-7.04153f,-7.10095f,-7.16037f,
                -7.21978f,-7.27920f,-7.34891f,-7.41974f,-7.49056f,-7.56138f,
                -7.63221f};
            var east=new[]{6.62490f,6.68182f,6.74894f,6.81607f,6.88319f,6.95031f,
                7.01743f,7.08455f,7.15168f,7.21880f,7.28592f,7.36488f,
                7.44653f,7.52817f,7.60982f,7.69146f,7.77311f,7.85475f,
                7.93640f};
            var marks=new[]{-.05f,.05f,.5f};
            int contacts=0;
            for(int side=-1;side<=1;side+=2)for(int j=0;j<19;j++){
                float v=.05f*(j-9),edge=side<0?west[j]:east[j];
                foreach(float station in marks){
                    var p=JunctionPoint(edge+side*station,v);
                    float expected=station<0?0:.012f,actual=town.WalkLift(p);
                    Require(Mathf.Abs(actual-expected)<.0015f&&!town.Blocked(p,.24f)&&!InParkedCar(p),
                        $"Junction landing side={side} v={v:F2} station={station:F2} y={actual:F5}");
                    contacts++;
                }
            }
            Require(contacts==114&&town.Tile(JunctionMid)!=null,"Junction coverage");
            // Inspect the actual white triangles, including vertical drape,
            // at each transverse stripe and the gaps to either side.
            var cell=WorldData.Cell(JunctionMid);
            var raw=data.controls.Paint(cell).ToArray();
            var paint=Neighborhood.DecodePaint(raw,cell,data);
            Require(paint!=null&&paint.count>0,"Junction missing paint");
            int white=0,open=0;
            void Probe(Vector2 p,bool mark){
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
                    $"Junction paint p={p:F4} rise={rise:F4} mark={mark}");
                if(mark)white++;else open++;
            }
            var rungs=new[]{530.76f,532.54f,534.36f,536.24f,538.06f,540.05f,541.86f,543.80f};
            // Aerial peak positions. Hold the observed transverse centre
            // within the measured sidewalk opening on each oblique end.
            for(int j=-1;j<=1;j++)for(int i=0;i<rungs.Length;i++){
                float s=(rungs[i]-JunctionMid.x)/JunctionAlong.x;
                Probe(JunctionPoint(s,j*.10f),true);
                if(i>0)Probe(JunctionPoint(s-.5f*(rungs[i]-rungs[i-1])/JunctionAlong.x,j*.10f),false);
            }
            Require(white==24&&open==21,"Junction paint coverage");
            Debug.Log($"AMHERST Junction stations profiles=38 contacts={contacts} paint={white} gaps={open}");
        }

        // -junctionWalk [-junctionFilm]. Capture only the camera target, before
        // the screen GUI. cleanFrame would disable the actual Update controls.
        IEnumerator JunctionWalk(){
            Require(testing&&Keys==null&&auditTarget!=null&&lens.targetTexture==auditTarget&&
                lens.pixelWidth==1920&&lens.pixelHeight==1080&&castHeld.Count==0,"Junction offscreen 1080p");
            bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-junctionFilm")>=0;
            var frames=Path.Combine(TestFolder,"frames");
            if(film)Directory.CreateDirectory(frames);
            using var csv=new StreamWriter(Path.Combine(TestFolder,"junction-walk.csv"));
            using var neighbors=new StreamWriter(Path.Combine(TestFolder,"junction-clearance.csv"));
            csv.WriteLine("pass,frame,key,east,south,s,v,floor,lift,heelToeL,heelToeR,advance,stepY,eyeEast,eyeSouth,eyeY,arm,foot,head,shot");
            neighbors.WriteLine("pass,frame,cars,nearby,footGap,viewGap");
            const int hz=30,half=169,last=2*half;
            var foot=new Vector3[last+1];
            var end=new WaitForEndOfFrame();
            float old=Time.captureDeltaTime,step=FootSpeed(false)/hz;
            float travel=0,peak=0,error=0,nearest=500,viewGap=500;
            int shots=0,movie=0;
            try{
                Time.captureFramerate=hz;
                mute=true;clearDay=true;page=0;cleanFrame=false;
                ChangeWeather(0);Navigate(-1);Jump(4);
                yield return Settle(30);
                castTaps.Add(Key.F);yield return null;castTaps.Clear();
                Require(walking&&!InParkedCar(player),"Junction school car exit");
                player=JunctionPoint(-half*step,0);
                town.Stream(player,true);
                for(int dir=1;dir>=-1;dir-=2){
                    string pass=dir==1?"east":"west";
                    // Reverse the view while stationary. No reset of the
                    // player or neighboring traffic between the two passes.
                    heading=bodyAngle=yaw=WorldData.Heading(dir*JunctionAlong);gaze=0;pitch=.74f;
                    Pose(1);yield return Settle(24);yield return end;
                    if(dir==1)JunctionFootStations();
                    var prev=player;
                    float prior=data.Height(prev)+town.WalkLift(prev);
                    int west=0,east=0,road=0;
                    for(int i=0;i<=last;i++){
                        if(i>0){castHeld.Add(Key.W);yield return end;}
                        float s=Vector2.Dot(player-JunctionMid,JunctionAlong),v=Vector2.Dot(player-JunctionMid,JunctionAcross);
                        float lift=town.WalkLift(player),y=data.Height(player)+lift;
                        float advance=Vector2.Distance(player,prev),dy=y-prior;
                        var pos=new Vector3(player.x,y,-player.y);
                        if(dir==1)foot[i]=pos;
                        else error=Mathf.Max(error,Vector3.Distance(pos,foot[last-i]));
                        // Float32 north/south increments quantize to 1/8192 m.
                        Require(Mathf.Abs(s-dir*(i-half)*step)<.0035f&&Mathf.Abs(v)<.001f&&
                            Mathf.Abs(advance-(i==0?0:step))<.0001f&&Mathf.Abs(dy)<.025f&&
                            !town.Blocked(player,.24f)&&!town.InBuilding(player)&&!InParkedCar(player),
                            $"Junction step {pass} {i} s={s:F4} v={v:F4} y={y:F4} dy={dy:F5} advance={advance:F5}");
                        if(s< -7.04153f)west++;else if(s>7.21880f)east++;else road++;
                        float expected=s< -7.04153f||s>7.21880f?.012f:0;
                        Require(Mathf.Abs(lift-expected)<.0015f,$"Junction floor {pass} {i} lift={lift:F5} want={expected:F5}");
                        float left=TravelerSole(true),right=TravelerSole(false),support=Mathf.Min(left,right);
                        var eye=lens.transform.position;var camera=new Vector2(eye.x,-eye.z);
                        float arm=Vector2.Distance(player,camera);
                        var boot=lens.WorldToViewportPoint(walker.position-Vector3.up*.05f);
                        var head=lens.WorldToViewportPoint(walker.position+Vector3.up*1.92f);
                        Require(page==0&&walking&&floor==null&&!inspecting&&!onFootView&&walker.gameObject.activeInHierarchy&&
                            Mathf.Abs(walker.position.y-y-.009f)<.002f&&support>-.02f&&support<.09f&&arm>3.04f&&
                            !town.InBuilding(camera)&&!InParkedCar(camera)&&boot.z>0&&head.z>0&&
                            boot.y>.035f&&head.y<.975f&&boot.x>.1f&&boot.x<.9f,
                            $"Junction contact {pass} {i} soles={left:F4}/{right:F4} arm={arm:F4} root={walker.position.y:F4} y={y:F4}");
                        float contact=500,line=500;
                        int nearby=0;
                        // Reuse the six measured traffic envelopes used at Harvard.
                        foreach(var other in town.passing){
                            var q=new Vector2(other.pose.m03,-other.pose.m23);
                            var axis=new Vector2(other.pose.m02,-other.pose.m22).normalized;
                            contact=Mathf.Min(contact,WhitneyVehicle(player,q,axis));
                            if((q-player).sqrMagnitude>400)continue;
                            nearby++;
                            for(int k=0;k<=12;k++)
                                line=Mathf.Min(line,WhitneyVehicle(Vector2.Lerp(player,camera,k/12f),q,axis));
                        }
                        Require(contact>.45f&&line>.20f,$"Junction traffic {pass} {i} foot={contact:F3} view={line:F3}");
                        nearest=Mathf.Min(nearest,contact);viewGap=Mathf.Min(viewGap,line);
                        neighbors.WriteLine(System.FormattableString.Invariant($"{pass},{i},{town.passing.Count},{nearby},{contact:F4},{line:F4}"));
                        string mark=i==0?"start":i==34?"lip":i==89?"enter":i==half?"middle":
                            i==last-89?"leave":i==last-34?"rise":i==last?"end":null;
                        string shot=mark==null?null:"junction-foot-"+pass+"-"+mark;
                        if(shot!=null||film&&dir==1){
                            var image=CaptureView();
                            Require(image&&image.width==1920&&image.height==1080,"Junction frame readback");
                            float lo=1,hi=0;
                            for(int b=12;b<1080;b+=32)for(int a=12;a<1920;a+=32){
                                float l=image.GetPixel(a,b).grayscale;lo=Mathf.Min(lo,l);hi=Mathf.Max(hi,l);
                            }
                            Require(hi-lo>.04f,$"Junction blank {pass} {i}");
                            if(shot!=null){File.WriteAllBytes(Path.Combine(TestFolder,shot+".png"),image.EncodeToPNG());shots++;}
                            if(film&&dir==1){File.WriteAllBytes(Path.Combine(frames,i.ToString("D4")+".jpg"),image.EncodeToJPG(94));movie++;}
                            Destroy(image);
                        }
                        string key=i==0?"None":"W";
                        csv.WriteLine(System.FormattableString.Invariant($"{pass},{i},{key},{(double)player.x:F6},{(double)player.y:F6},{s:F5},{v:F5},{y:F5},{lift:F5},{left:F5},{right:F5},{advance:F5},{dy:F5},{(double)eye.x:F6},{-(double)eye.z:F6},{eye.y:F5},{arm:F5},{boot.y:F5},{head.y:F5},{shot}"));
                        travel+=advance;peak=Mathf.Max(peak,Mathf.Abs(dy));prev=player;prior=y;
                    }
                    castHeld.Clear();
                    Require(west==40&&east==37&&road==262,$"Junction coverage {pass} {west}/{road}/{east}");
                }
                csv.Flush();neighbors.Flush();
                Require(shots==14&&movie==(film?last+1:0)&&error<.001f&&Mathf.Abs(travel-last*step*2)<.025f,
                    $"Junction coverage shots={shots} movie={movie} error={error:F5} distance={travel:F3}");
                Debug.Log($"AMHERST Junction walk passed samples={2*foot.Length} shots={shots} travel={travel:F3} peakStep={peak:F5} match={error:F6} movie={movie} vehicle={nearest:F3} view={viewGap:F3}");
            }finally{
                castTaps.Clear();castHeld.Clear();Time.captureDeltaTime=old;
            }
        }
    }
}
