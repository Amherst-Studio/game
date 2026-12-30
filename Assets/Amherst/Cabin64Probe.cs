#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        internal Mesh CabinMesh64(int id)=>fleet.Mesh64(id);
        internal Mesh CabinGlass64(int id)=>fleet.Glass64(id);
        internal string[] Labels67(int id)=>fleet.Labels67(id);
        internal Mesh[] Split67(int id,out int[] pads)=>fleet.Split67(id,out pads);
        internal static long ticks64;
        sealed partial class StreetFleet
        {
            readonly string[][] labels67=new string[Shapes][];
            internal string[] Labels67(int id)=>labels67[id];
            readonly int[][] padCounts67=new int[Shapes][];
            internal Mesh[] Split67(int id,out int[] pads){
                pads=padCounts67[id];return split64[id];
            }
            internal Mesh Mesh64(int id)=>closed64[id];
            internal Mesh Glass64(int id)=>parts[id*Levels].windows;
        }
    }

    public sealed partial class Homecoming
    {
        int probeDoor64=-1;
        bool passed64;

        // Vertex distances alone miss a thin panel crossing a large triangle.
        readonly struct Face64
        {
            readonly Vector3 a64,b64,c64,n64;
            internal readonly Bounds box64;
            internal Face64(Vector3 a,Vector3 b,Vector3 c){
                a64=a;b64=b;c64=c;n64=Vector3.Cross(b-a,c-a).normalized;
                var box=new Bounds(a,Vector3.zero);box.Encapsulate(b);box.Encapsulate(c);box64=box;
            }
            internal static Face64[] Read64(Mesh mesh,int paintCells=-1){
                var p=mesh.vertices;var t=paintCells<0?mesh.triangles:mesh.GetTriangles(0);
                // Palette bodies put the upholstery in the same submesh as the paint.
                if(paintCells>0){
                    var uv=mesh.uv;
                    int n=0;
                    for(int i=0;i<t.Length;i+=3)if(uv[t[i]].x*paintCells<3){
                        t[n++]=t[i];t[n++]=t[i+1];t[n++]=t[i+2];
                    }
                    Array.Resize(ref t,n);
                }
                var result=new Face64[t.Length/3];
                for(int i=0;i<t.Length;i+=3)result[i/3]=new Face64(p[t[i]],p[t[i+1]],p[t[i+2]]);
                return result;
            }
            bool Inside64(Vector3 p)=>n64.sqrMagnitude>0&&
                Vector3.Dot(Vector3.Cross(b64-a64,p-a64),n64)>=0&&
                Vector3.Dot(Vector3.Cross(c64-b64,p-b64),n64)>=0&&
                Vector3.Dot(Vector3.Cross(a64-c64,p-c64),n64)>=0;
            static float Edge64(Vector3 p,Vector3 a,Vector3 b){
                var d=b-a;var delta=p-a;
                return (delta-d*Mathf.Clamp01(Vector3.Dot(delta,d)/Mathf.Max(1e-16f,d.sqrMagnitude))).sqrMagnitude;
            }
            internal float Point64(Vector3 p){
                if(Inside64(p)){float h=Vector3.Dot(n64,p-a64);return h*h;}
                return Mathf.Min(Edge64(p,a64,b64),Mathf.Min(Edge64(p,b64,c64),Edge64(p,c64,a64)));
            }
            static float Cross64(Vector3 a,Vector3 u,Vector3 b,Vector3 v,float best){
                var n=Vector3.Cross(u,v);
                float d=n.sqrMagnitude;
                if(d<1e-20f)return best;
                float s=Vector3.Dot(Vector3.Cross(b-a,v),n)/d,t=Vector3.Dot(Vector3.Cross(b-a,u),n)/d;
                if(s<0||s>1||t<0||t>1)return best;
                return Mathf.Min(best,(a+u*s-b-v*t).sqrMagnitude);
            }
            float Segment64(Vector3 p,Vector3 q,float best){
                float a=Vector3.Dot(p-a64,n64),b=Vector3.Dot(q-a64,n64);
                if(a*b<=0&&a!=b&&Inside64(p+(q-p)*(a/(a-b))))return 0;
                best=Mathf.Min(best,Point64(p));
                best=Cross64(p,q-p,a64,b64-a64,best);
                best=Cross64(p,q-p,b64,c64-b64,best);
                return Cross64(p,q-p,c64,a64-c64,best);
            }
            float Edges64(in Face64 other,float best){
                best=Segment64(other.a64,other.b64,best);
                best=Segment64(other.b64,other.c64,best);
                return Segment64(other.c64,other.a64,best);
            }
            internal static float Gap64(Face64[] cabin,Mesh shell,int paintCells=-1){
                var outer=Read64(shell,paintCells);
                if(outer.Length==0)return float.NaN;
                float best=float.PositiveInfinity;
                // Test a pad at a time so most of the car falls outside its bounds.
                for(int i=0;i<cabin.Length;i+=92){
                    int end=Math.Min(i+92,cabin.Length);
                    var box=cabin[i].box64;
                    for(int j=i+1;j<end;j++)box.Encapsulate(cabin[j].box64);
                    foreach(ref readonly var face in outer.AsSpan()){
                        if(best==0)return 0;
                        if(!Near64(box,face.box64,best))continue;
                        for(int j=i;j<end;j++){
                            if(!Near64(cabin[j].box64,face.box64,best))continue;
                            best=face.Edges64(cabin[j],best);
                            best=cabin[j].Edges64(face,best);
                        }
                    }
                }
                return Mathf.Sqrt(best);
            }
            static bool Near64(Bounds a,Bounds b,float best){
                var d=a.center-b.center;var r=a.extents+b.extents;
                float x=Mathf.Max(0,Mathf.Abs(d.x)-r.x),y=Mathf.Max(0,Mathf.Abs(d.y)-r.y),z=Mathf.Max(0,Mathf.Abs(d.z)-r.z);
                return x*x+y*y+z*z<best;
            }
        }

        float DriverGap64(Face64[] cabin,string[] labels,Mesh[] split,int[] pads,out string nearest,out int triangles){
            var rig=activePerson;
            float best=float.PositiveInfinity,support=float.PositiveInfinity;
            string pair="",rest="";
            void Measure(Face64[] faces,int first,string jamb){
                void Joint(Transform joint,string name,bool seated=false){
                    var p=car.InverseTransformPoint(joint.position);
                    for(int i=first;i<faces.Length;i++){
                        ref readonly var face=ref faces[i];
                        string part=jamb??labels[i/92];
                        // Hips and thighs bear weight on the cushion. Keep testing every bolster.
                        bool bearing=seated&&part=="cushion";
                        float limit=bearing?support:best;
                        if(face.box64.SqrDistance(p)>=limit)continue;
                        float d=face.Point64(p);
                        if(d>=limit)continue;
                        if(bearing){support=d;rest=part+"/"+name;}
                        else {best=d;pair=part+"/"+name;}
                    }
                }
                Joint(rig.pelvis,"pelvis",true);Joint(rig.spine,"spine");Joint(rig.head,"head");
                foreach(var side in new[]{rig.left,rig.right}){
                    string s=side.sign<0?"left_":"right_";
                    Joint(side.thigh,s+"thigh",true);Joint(side.knee,s+"knee");Joint(side.ankle,s+"ankle");Joint(side.toe,s+"toe");
                    Joint(side.upper,s+"shoulder");Joint(side.lower,s+"elbow");Joint(side.wrist,s+"wrist");
                }
            }
            Measure(cabin,0,null);
            triangles=0;
            // The returns meet the paint by design and only draw when split.
            for(int i=0;i<split.Length;i++){
                var faces=Face64.Read64(split[i]);
                triangles+=faces.Length;
                Measure(faces,pads[i]*92,i==0?"frame":"jamb"+i);
            }
            nearest=pair+(rest.Length>0?$" excluded={rest} support_cm={Mathf.Sqrt(support)*100:F3}":"");
            return Mathf.Sqrt(best);
        }

        IEnumerator CabinProbe64(){
            double limit=Time.realtimeSinceStartupAsDouble+190;
            while(!ready&&Time.realtimeSinceStartupAsDouble<limit)yield return null;
            if(!ready||Valley.Headless||Life21Dedicated||!ProbeRoad()){Debug.LogError("cabin64 needs a rendered road");yield break;}
            testing=mute=trafficNone=crash8Scripted=true;
            page=0;Navigate(-1);missions13?.Still(1e6f);
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            string folder=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrEmpty(folder))folder=TestFolder;
            Directory.CreateDirectory(folder);
            Crash8Straight();
            var spot=Crash8At(20,0);
            var end=new WaitForEndOfFrame();
            Time.captureFramerate=60;
            bool all=Cars18.Rally21Head!=null;
            for(int id=0;id<Cars18.Loaded;id++){
                if(Cars18.Have21(id)!=id)continue;
                Street13CarsDispose();Course18Take(id);Place(spot,Heading(crash8Along));
                street13OwnMap=spot+crash8Along*30;street13OwnHeading=heading;street13OwnDeck=null;
                speed=0;cockpit=hood=false;
                for(int n=0;n<8;n++)yield return null;
                var b=Cars18.Body(id);
                var cabin=Face64.Read64(town.CabinMesh64(id));
                float joints=DriverGap64(cabin,town.Labels67(id),town.Split67(id,out var pads),pads,out string nearest,out int triangles);
                var body=town.Street13Shell(id);
                float packed=Face64.Gap64(cabin,body);
                float shell=Face64.Gap64(cabin,body,b.sheet?0:Rally21.Is(id)?Cars18.Rally21Head.cells:106);
                float glass=Face64.Gap64(cabin,town.CabinGlass64(id));
                Texture2D sheet=null;
                double ms=0;
                bool open=true;
                for(int cell=0;cell<4;cell++){
                    probeDoor64=cell<2?cell:-1;
                    var aim=b.Seat+new Vector3(0,.18f,.13f);
                    if(cell<2){
                        int side=cell==0?-1:1;
                        aim.x=side*.28f;
                        HoldCamera(car.TransformPoint(aim+new Vector3(side*2.6f,.36f,-1.24f)),car.TransformPoint(aim),36);
                    }else if(cell==2){
                        aim.x=0;
                        HoldCamera(car.TransformPoint(aim+new Vector3(0,.81f,3.23f)),car.TransformPoint(aim),31);
                    }else {ReleaseCamera();cockpit=seatFresh=true;}
                    for(int n=0;n<5;n++)yield return null;
                    Neighborhood.ticks64=0;
                    for(int n=0;n<8;n++)yield return end;
                    ms+=Neighborhood.ticks64*1000.0/Stopwatch.Frequency;
                    if(cell<2)open&=Neighborhood.Player18.shown38>.95f;
                    var shot=ScreenCapture.CaptureScreenshotAsTexture();
                    if(!sheet)sheet=new Texture2D(shot.width*2,shot.height*2,TextureFormat.RGB24,false);
                    sheet.SetPixels32(cell%2*shot.width,(1-cell/2)*shot.height,shot.width,shot.height,shot.GetPixels32());
                    Destroy(shot);
                }
                sheet.Apply();File.WriteAllBytes(Path.Combine(folder,"cabin64-"+b.name+".png"),sheet.EncodeToPNG());
                Destroy(sheet);
                ms/=32;
                bool ok=open&&joints>=.03f&&glass>0&&shell>0&&triangles<6000&&ms<.05;
                Debug.Log($"cabin64 {b.name} triangles={triangles} closed={cabin.Length} submission_ms={ms:F4} joints_cm={joints*100:F3} nearest={nearest} shell_cm={shell*100:F3} including_trim_cm={packed*100:F3} glass_cm={glass*100:F3} open={open} PROBE {(ok?"PASS":"FAIL")}");
                all&=ok;
            }
            passed64=all;
        }
    }
}
#endif
