using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // Centre of the two TOA09 6424 and 6330 landings. Positive station
        // runs south across Harvard. Positive lateral displacement is west.
        static readonly Vector2 WhitneyMid=new Vector2(593.370f,1048.861f);
        static readonly Vector2 WhitneyAlong=new Vector2(-.06183968f,.99808610f);
        static readonly Vector2 WhitneyAcross=new Vector2(-WhitneyAlong.y,WhitneyAlong.x);
        static Vector2 WhitneyPoint(float s,float v)=>WhitneyMid+s*WhitneyAlong+v*WhitneyAcross;

        // Samples at 50 mm lateral intervals on each surveyed curved end,
        // sourced independently from SWALK 6424[5..15], 6330[8..18,0].
        void WhitneyFootStations(){
            var north=new[]{-6.70938f,-6.65000f,-6.59072f,-6.53145f,-6.47509f,-6.41889f,-6.36268f,
                -6.30882f,-6.25541f,-6.20200f,-6.15035f,-6.09968f,-6.04901f,-5.99924f,
                -5.95112f,-5.90300f,-5.85487f,-5.80913f,-5.76343f,-5.71773f,-5.67323f};
            var south=new[]{6.88320f,6.79825f,6.71448f,6.63445f,6.55442f,6.47773f,6.40211f,
                6.32719f,6.25573f,6.18427f,6.11464f,6.04700f,5.97936f,5.91419f,
                5.85012f,5.78605f,5.72466f,5.66394f,5.60321f,5.54506f,5.48747f};
            var marks=new[]{-.05f,.05f,.5f};
            int contacts=0;
            for(int side=-1;side<=1;side+=2)for(int j=0;j<21;j++){
                float v=.05f*(j-10),edge=side<0?north[j]:south[j];
                foreach(float station in marks){
                    var p=WhitneyPoint(edge+side*station,v);
                    float expected=station<0?0:WhitneyLip(p.y),actual=town.WalkLift(p);
                    Require(Mathf.Abs(actual-expected)<.0015f&&!town.Blocked(p,.24f)&&!InParkedCar(p),
                        $"Whitney landing side={side} v={v:F2} station={station:F2} y={actual:F5}");
                    contacts++;
                }
            }
            Require(contacts==126&&town.Tile(WhitneyMid)!=null,"Whitney coverage");
            // Inspect the actual white triangles, including vertical drape,
            // at each transverse stripe and the gaps to either side.
            var cell=WorldData.Cell(WhitneyMid);
            var raw=data.controls.Paint(cell).ToArray();
            var paint=Neighborhood.DecodePaint(raw,cell,data);
            Require(paint!=null&&paint.count>0,"Whitney missing paint");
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
                    $"Whitney paint p={p:F4} rise={rise:F4} mark={mark}");
                if(mark)white++;else open++;
            }
            for(int bar=0;bar<9;bar++)for(int j=-1;j<=1;j++){
                float station=1043.90f+1.24f*bar;
                float s=(station-WhitneyMid.y+.125f*(WhitneyMid.x-593.4f))/(WhitneyAlong.y-.125f*WhitneyAlong.x);
                var center=WhitneyPoint(s,.24f*j);
                Probe(center,true);
                Probe(center-.30f*WhitneyAlong,false);
                Probe(center+.30f*WhitneyAlong,false);
            }
            Require(white==27&&open==54,"Whitney paint coverage");
            Debug.Log($"AMHERST Whitney stations profiles=42 contacts={contacts} paint={white} gaps={open}");
        }
        static float WhitneyLip(float z)=>.012f+.023f*Mathf.Clamp01((z-1056)/6);

        // Conservative plan clearance. The six close traffic meshes including
        // their mirrors fit half-width 1.178 and half-length 2.521 metres.
        static float WhitneyVehicle(Vector2 p,Vector2 center,Vector2 axis){
            var q=p-center;
            float dx=Mathf.Max(0,Mathf.Abs(q.x*axis.y-q.y*axis.x)-1.20f);
            float dz=Mathf.Max(0,Mathf.Abs(Vector2.Dot(q,axis))-2.55f);
            return Mathf.Sqrt(dx*dx+dz*dz);
        }

        // -whitneyWalk [-whitneyFilm]. Capture only the camera target, before
        // the screen GUI. cleanFrame would disable the actual Update controls.
        IEnumerator WhitneyWalk(){
            Require(testing&&Keys==null&&auditTarget!=null&&lens.targetTexture==auditTarget&&
                lens.pixelWidth==1920&&lens.pixelHeight==1080&&castHeld.Count==0,"Whitney offscreen 1080p");
            bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-whitneyFilm")>=0;
            var frames=Path.Combine(TestFolder,"frames");
            if(film)Directory.CreateDirectory(frames);
            using var csv=new StreamWriter(Path.Combine(TestFolder,"whitney-walk.csv"));
            using var neighbors=new StreamWriter(Path.Combine(TestFolder,"whitney-clearance.csv"));
            csv.WriteLine("pass,frame,key,east,south,s,v,floor,lift,heelToeL,heelToeR,advance,stepY,eyeEast,eyeSouth,eyeY,arm,foot,head,shot");
            neighbors.WriteLine("pass,frame,cars,nearby,footGap,viewGap");
            const int hz=30,half=156,last=2*half;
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
                Require(walking&&!InParkedCar(player),"Whitney school car exit");
                player=WhitneyPoint(-half*step,0);
                town.Stream(player,true);
                for(int dir=1;dir>=-1;dir-=2){
                    string pass=dir==1?"south":"north";
                    // Reverse the view while stationary. No reset of the
                    // player or neighboring traffic between the two passes.
                    heading=bodyAngle=yaw=WorldData.Heading(dir*WhitneyAlong);gaze=0;pitch=.74f;
                    Pose(1);yield return Settle(24);yield return end;
                    if(dir==1)WhitneyFootStations();
                    var prev=player;
                    float prior=data.Height(prev)+town.WalkLift(prev);
                    int north=0,south=0,road=0;
                    for(int i=0;i<=last;i++){
                        if(i>0){castHeld.Add(Key.W);yield return end;}
                        float s=Vector2.Dot(player-WhitneyMid,WhitneyAlong),v=Vector2.Dot(player-WhitneyMid,WhitneyAcross);
                        float lift=town.WalkLift(player),y=data.Height(player)+lift;
                        float advance=Vector2.Distance(player,prev),dy=y-prior;
                        var pos=new Vector3(player.x,y,-player.y);
                        if(dir==1)foot[i]=pos;
                        else error=Mathf.Max(error,Vector3.Distance(pos,foot[last-i]));
                        // Float32 increments quantize to 1/8192 m in this tile.
                        Require(Mathf.Abs(s-dir*(i-half)*step)<.012f&&Mathf.Abs(v)<.002f&&
                            Mathf.Abs(advance-(i==0?0:step))<.0001f&&Mathf.Abs(dy)<.025f&&
                            !town.Blocked(player,.24f)&&!town.InBuilding(player)&&!InParkedCar(player),
                            $"Whitney step {pass} {i} s={s:F4} v={v:F4} y={y:F4} dy={dy:F5} advance={advance:F5}");
                        if(s< -6.15035f)north++;else if(s>6.11464f)south++;else road++;
                        float expected=s< -6.15035f||s>6.11464f?WhitneyLip(player.y):0;
                        Require(Mathf.Abs(lift-expected)<.0015f,$"Whitney floor {pass} {i} lift={lift:F5} want={expected:F5}");
                        float left=TravelerSole(true),right=TravelerSole(false),support=Mathf.Min(left,right);
                        var eye=lens.transform.position;var camera=new Vector2(eye.x,-eye.z);
                        float arm=Vector2.Distance(player,camera);
                        var boot=lens.WorldToViewportPoint(walker.position-Vector3.up*.05f);
                        var head=lens.WorldToViewportPoint(walker.position+Vector3.up*1.92f);
                        Require(page==0&&walking&&floor==null&&!inspecting&&!onFootView&&walker.gameObject.activeInHierarchy&&
                            Mathf.Abs(walker.position.y-y-.009f)<.002f&&support>-.02f&&support<.09f&&arm>3.04f&&
                            !town.InBuilding(camera)&&!InParkedCar(camera)&&boot.z>0&&head.z>0&&
                            boot.y>.035f&&head.y<.975f&&boot.x>.1f&&boot.x<.9f,
                            $"Whitney contact {pass} {i} soles={left:F4}/{right:F4} arm={arm:F4} root={walker.position.y:F4} y={y:F4}");
                        float contact=500,line=500;
                        int nearby=0;
                        foreach(var other in town.passing){
                            var q=new Vector2(other.pose.m03,-other.pose.m23);
                            var axis=new Vector2(other.pose.m02,-other.pose.m22).normalized;
                            contact=Mathf.Min(contact,WhitneyVehicle(player,q,axis));
                            if((q-player).sqrMagnitude>400)continue;
                            nearby++;
                            for(int k=0;k<=12;k++)
                                line=Mathf.Min(line,WhitneyVehicle(Vector2.Lerp(player,camera,k/12f),q,axis));
                        }
                        Require(contact>.45f&&line>.20f,$"Whitney traffic {pass} {i} foot={contact:F3} view={line:F3}");
                        nearest=Mathf.Min(nearest,contact);viewGap=Mathf.Min(viewGap,line);
                        neighbors.WriteLine(System.FormattableString.Invariant($"{pass},{i},{town.passing.Count},{nearby},{contact:F4},{line:F4}"));
                        string mark=i==0?"start":i==39?"lip":i==81?"enter":i==half?"middle":
                            i==last-81?"leave":i==last-39?"rise":i==last?"end":null;
                        string shot=mark==null?null:"whitney-foot-"+pass+"-"+mark;
                        if(shot!=null||film&&dir==1){
                            var image=CaptureView();
                            Require(image&&image.width==1920&&image.height==1080,"Whitney frame readback");
                            float lo=1,hi=0;
                            for(int b=12;b<1080;b+=32)for(int a=12;a<1920;a+=32){
                                float l=image.GetPixel(a,b).grayscale;lo=Mathf.Min(lo,l);hi=Mathf.Max(hi,l);
                            }
                            Require(hi-lo>.04f,$"Whitney blank {pass} {i}");
                            if(shot!=null){File.WriteAllBytes(Path.Combine(TestFolder,shot+".png"),image.EncodeToPNG());shots++;}
                            if(film&&dir==1){File.WriteAllBytes(Path.Combine(frames,i.ToString("D4")+".jpg"),image.EncodeToJPG(94));movie++;}
                            Destroy(image);
                        }
                        string key=i==0?"None":"W";
                        csv.WriteLine(System.FormattableString.Invariant($"{pass},{i},{key},{(double)player.x:F6},{(double)player.y:F6},{s:F5},{v:F5},{y:F5},{lift:F5},{left:F5},{right:F5},{advance:F5},{dy:F5},{(double)eye.x:F6},{-(double)eye.z:F6},{eye.y:F5},{arm:F5},{boot.y:F5},{head.y:F5},{shot}"));
                        travel+=advance;peak=Mathf.Max(peak,Mathf.Abs(dy));prev=player;prior=y;
                    }
                    castHeld.Clear();
                    Require(north==43&&south==44&&road==226,$"Whitney coverage {pass} {north}/{road}/{south}");
                }
                csv.Flush();neighbors.Flush();
                Require(shots==14&&movie==(film?last+1:0)&&error<.001f&&Mathf.Abs(travel-last*step*2)<.025f,
                    $"Whitney coverage shots={shots} movie={movie} error={error:F5} distance={travel:F3}");
                Debug.Log($"AMHERST Whitney walk passed samples={2*foot.Length} shots={shots} travel={travel:F3} peakStep={peak:F5} match={error:F6} movie={movie} vehicle={nearest:F3} view={viewGap:F3}");
            }finally{
                castTaps.Clear();castHeld.Clear();Time.captureDeltaTime=old;
            }
        }
    }
}
