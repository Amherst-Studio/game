#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Keep compression and disk writes out of the action.
        sealed class Gif235Take : IDisposable {
            readonly Homecoming game;
            readonly RenderTexture prior,priorLens,target;
            readonly Texture2D[] frames;
            internal Gif235Take(Homecoming game,int count){
                this.game=game;
                prior=game.auditTarget;priorLens=game.lens.targetTexture;
                frames=new Texture2D[count];
                target=TestPicture(960,540);
                game.auditTarget=game.lens.targetTexture=target;
            }
            internal IEnumerator Prepare(){
                for(int i=0;i<frames.Length;i++){
                    frames[i]=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                    if(i%5==4)yield return null;
                }
            }
            internal bool CaptureBlack(int index){
                var frame=frames[index];
                ReadPicture(target,frame);
                var pixels=frame.GetRawTextureData<byte>();
                for(int i=0;i<pixels.Length;i+=127)if(pixels[i]>8)return false;
                return true;
            }
            internal IEnumerator Save(string path,int count){
                for(int i=0;i<count;i++){
                    File.WriteAllBytes(Path.Combine(path,$"{i+1:0000}.jpg"),frames[i].EncodeToJPG(92));
                    if(i%5==4)yield return null;
                }
            }
            public void Dispose(){
                game.auditTarget=prior;game.lens.targetTexture=priorLens;
                target.Release();Destroy(target);
                foreach(var frame in frames)if(frame)Destroy(frame);
            }
        }

        bool gif235Passed,gif235Clear;
        string Gif235Folder(string name){
            string path=Path.Combine(TestFolder,"gif235",name);
            Directory.CreateDirectory(path);
            // Shorter retakes must end at the last new frame.
            foreach(string file in Directory.GetFiles(path,"*.jpg"))
                if(int.TryParse(Path.GetFileNameWithoutExtension(file),out int id)&&id>0&&Path.GetFileName(file)==$"{id:0000}.jpg")
                    File.Delete(file);
            return path;
        }

        IEnumerator Fall271Film(Vector2 at,Vector2 downhill){
            const int limit=140;
            string path=Gif235Folder("fall");
            using var take=new Gif235Take(this,limit);
            yield return take.Prepare();
            ResetSlide();Move10Put(at,WorldData.Heading(downhill));
            var end=new WaitForEndOfFrame();
            int count=0,stood=-1,recovered=m10Recovered;
            bool limp=false,complete=false;
            float largest=0,lowest=float.PositiveInfinity;
            int worst=0,worstPhoto=0,walls=0;
            Vector3 last=default;
            // Keep the probe's 30 Hz clock and sample at alternating two and three tick intervals.
            for(int tick=-20;count<limit;tick++){
                street13Health=Street13MaxHealth;
                yield return end;
                limp|=Move10Limp;
                if(!limp||Move10Limp||m10State!=M10.Ground)stood=-1;
                else if(stood<0)stood=tick;
                // The film skips rendered frames. Measure before decimation.
                var eye=lens.transform.position;
                if(tick>=-15){
                    float step=Vector3.Distance(last,eye);
                    if(step>largest){largest=step;worst=tick;worstPhoto=count+1;}
                    if(Wall278(eye))walls++;
                    lowest=Mathf.Min(lowest,eye.y-Ground278(eye));
                }
                last=eye;
                if(tick+15==count*30/12){
                    take.CaptureBlack(count++);
                    if(stood>=0&&tick-stood>=30){complete=true;break;}
                }
                if(tick==-1)Fall271Launch(downhill,2);
                yield return null;
            }
            m10Vel=default;
            yield return null;
            yield return take.Save(path,count);
            bool ok=complete&&m10Recovered>recovered&&largest<=travel278PerSecond/30+.001f&&walls==0&&lowest>=knee278-.001f;
            for(int i=1;i<=count;i++){
                var file=new FileInfo(Path.Combine(path,$"{i:0000}.jpg"));
                ok&=file.Exists&&file.Length>0;
            }
            gif235Passed=ok;
            Debug.Log(Move10F($"PROBE {(ok?"PASS":"FAIL")} gif235 fall frames={count} largest lens step={largest:F3} m tick={worst} next jpg={worstPhoto} walls={walls} min height={lowest:F3} m"));
        }

        IEnumerator Fall271Record(){
            float prior=Time.captureDeltaTime;
            try{
                Time.captureFramerate=30;
                move10Known=move10On=true;
                crash8Scripted=onFootView=false;
                ReleaseCamera();
                Navigate(-1);
                ChooseTraveler(0);
                FolkClear();
                yield return Fall271Slope(Fall271Film,()=>Debug.LogError("PROBE FAIL gif235 fall no slope found"));
            }finally{Time.captureDeltaTime=prior;}
        }

        IEnumerator Gif235Film(string name,float seconds,Func<float,(Vector3 eye,Vector3 aim,float fov)> pose,
            Func<bool> stopWhen=null){
            int limit=Mathf.RoundToInt(seconds*20);
            if(limit<1||string.IsNullOrWhiteSpace(name)||name=="."||name==".."||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)
                throw new ArgumentException("Invalid clip name or duration");
            string path=Gif235Folder(name);
            using var take=new Gif235Take(this,limit);
            yield return take.Prepare();
            var end=new WaitForEndOfFrame();
            float prior=Time.captureDeltaTime,fov=lens.fieldOfView;
            var pos=lens.transform.position;
            var rot=lens.transform.rotation;
            int count=0,black=0,covered=0;
            try{
                Time.captureFramerate=20;
                yield return null;
                while(count<limit){
                    var view=pose(count*.05f);
                    lens.transform.SetPositionAndRotation(view.eye,Quaternion.LookRotation(view.aim-view.eye));
                    lens.fieldOfView=view.fov;
                    yield return end;
                    if(take.CaptureBlack(count++))black++;
                    var ray=view.aim-view.eye;
                    float distance=ray.magnitude;
                    if(Physics.CheckSphere(view.eye,.18f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||
                        Physics.Raycast(view.eye,ray,out var hit,distance-.15f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                        &&(!chassis||hit.rigidbody!=chassis)&&hit.distance<distance-.6f)covered++;
                    if(stopWhen?.Invoke()==true||count==limit)break;
                    yield return null;
                }
            }finally{
                Time.captureDeltaTime=prior;
                lens.transform.SetPositionAndRotation(pos,rot);lens.fieldOfView=fov;
            }
            gif235Clear=black+covered==0;
            Debug.Log($"AMHERST gif235 {name} frames={count} black={black} covered={covered}");
            yield return null;
            yield return take.Save(path,count);
        }

        readonly RaycastHit[] dent243SunHits=new RaycastHit[16];
        bool Dent243Sun(Vector3 point){
            var sun=Valley.SunDir;
            if(sun.y<=0||!town.Dent243Sky(point,sun))return false;
            int count=Physics.RaycastNonAlloc(point,sun,dent243SunHits,100,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)if(!chassis||dent243SunHits[i].rigidbody!=chassis)return false;
            return count<dent243SunHits.Length;
        }
        bool Dent243Straight(float start,bool side){
            var a=ProbeAt(start);
            var b=ProbeAt(start+40);
            var d=(b-a).normalized;
            for(int i=5;i<40;i+=5){
                var v=ProbeAt(start+i)-a;
                if(Mathf.Abs(v.x*d.y-v.y*d.x)>.32f)return false;
            }
            if(Mathf.Abs(data.Height(a)-data.Height(b))>1.6f)return false;
            crash8Along=d;
            if(Vector3.Dot(Crash8Turn(0)*(side?Vector3.left:Vector3.forward),Valley.SunDir)<0){
                a=b;crash8Along=-d;
            }
            crash8Side=new Vector2(-crash8Along.y,crash8Along.x);
            crash8Origin=a-30*crash8Along;
            return true;
        }

        IEnumerator Gif235Crashes(){
            if(Valley.Headless||coop16On){Debug.LogError("gif235 needs an offline graphics player");yield break;}
            while(!ready||!street13On||!folkReady)yield return null;
            string[] scenes={"crash-side","crash-pole","crash-coupe"};
            const string prefix="-gifs235Only=";
            string[] only=scenes;
            foreach(string arg in Environment.GetCommandLineArgs())
                if(arg.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))only=arg.Substring(prefix.Length).Split(',');
            foreach(string key in only)if(key!="fall"&&Array.IndexOf(scenes,key)<0){Debug.LogError("Unknown gif235 scene "+key);yield break;}
            testing=mute=trafficNone=crash8Scripted=crash8NoParked=true;
            page=0;cleanFrame=showStats=false;
            Coop16OnRoad(coop16Town,0);
            Valley.RequestWeather(0,true);Valley.RequestHour(15,true);
            folkCheck=anchorClock=1e9f;folkTarget=0;
            yield return Settle(8);
            bool fall=Array.IndexOf(only,"fall")>=0;
            if(fall&&Array.TrueForAll(only,key=>key=="fall")){
                yield return Fall271Record();
                yield break;
            }
            if(!ProbeRoad()){Debug.LogError("gif235 needs an open road");yield break;}
            SolidWorldLive=true;
            crash8Probing=Valley.NewMaterial("Lit");
            crash8Probing.SetColor("_BaseColor",new Color(.24f,.18f,.12f));
            bool passed=true;
            try{
                foreach(string name in scenes){
                    if(Array.IndexOf(only,name)<0)continue;
                    bool side=name=="crash-side";
                    ParkPhysics();ReleaseCamera();
                    SelectVehicle(name=="crash-coupe");
                    FolkClear();ResetTraffic();
                    float launch=side?15:22;
                    var lead=side?new Vector3(-.86f,0,.06f):Vector3.forward*1.1f;
                    Vector3 offset=default;
                    Quaternion road=default;
                    for(float start=20;start+40<probeArc[probeArc.Length-1];start+=18){
                        if(!Dent243Straight(start,side))continue;
                        road=Crash8Turn(0);
                        Crash8Start(40,0,0,launch);
                        Pose(1);
                        if(!crash8Built)Crash8Build();else Crash8Shape();
                        Crash8Prepare(touring?1:0);
                        yield return Settle(12);
                        Physics.SyncTransforms();
                        // Test the streamed crowns as well as the solid trunks.
                        bool bright=true;
                        for(int j=0;j<=16;j+=2)
                            if(!Dent243Sun(Crash8World(40+j,0,.85f))){bright=false;break;}
                        if(!bright)continue;
                        for(int i=0;i<6;i++){
                            var candidate=road*(side?new Vector3(-3.35f,1.28f,-1.55f):new Vector3(-4.8f,2.4f,3.6f));
                            if(!side&&i%2==1)candidate=Vector3.Reflect(candidate,road*Vector3.right);
                            candidate.y+=side?i*.25f:i/2;
                            var eye=chassis.position+Vector3.up*.72f+road*lead+candidate;
                            if(Physics.CheckSphere(eye,.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||
                                Physics.SphereCast(eye,.4f,road*Vector3.forward,out _,17,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                            bool clear=true;
                            for(int j=0;j<=16;j+=2)if(!Dent243Sun(eye+road*Vector3.forward*j)){clear=false;break;}
                            if(clear){offset=candidate;break;}
                        }
                        if(offset!=default)break;
                    }
                    if(offset==default){Debug.LogError(name+" no sunlit camera path");yield break;}
                    var shell=chassis.GetComponent<BoxCollider>();
                    float across=side?shell.center.x-shell.size.x*.5f-.54f:0;
                    var post=Crash8Box(Crash8World(side?51:56,across,side?.32f:2.8f),road,
                        new Vector3(.29f,side?.84f:6,.29f)).GetComponent<Collider>();
                    Physics.SyncTransforms();
                    bool loose=false,smoke=false,kicked=false;
                    float impact=-1,lastSmoke=-10,time=0;
                    int mixed=0,hitFrame=-1,delay=-1;
                    bool EndFrame(){
                        if(impact<0)return false;
                        if(hitFrame<0)hitFrame=Time.frameCount;
                        if(wreck31.TryGetValue(Wreck31Active,out var r)&&r.deform124?.shape is Crash8Shape_ body){
                            if(!Dent243Consistent(body))mixed++;
                            if(delay<0&&body.dent243Revision>0)delay=Time.frameCount-hitFrame;
                        }
                        return time-impact>=2.1999f;
                    }
                    var forward=road*Vector3.forward;
                    var left=road*Vector3.left;
                    var localEye=Quaternion.Inverse(road)*offset;
                    int steps=Mathf.RoundToInt(.05f/Step);
                    (Vector3,Vector3,float) Frame(float t){
                        time=t;
                        if(t==0)CutHistory();
                        for(int j=0;t>0&&j<steps;j++){
                            if(impact<0&&!kicked){
                                var v=chassis.linearVelocity;
                                v+=forward*(launch-Vector3.Dot(v,forward));
                                // Let the nose clear before the lateral shove at the mirror mount.
                                if(side&&Vector3.Dot(post.transform.position-chassis.position,forward)<=.98f){
                                    v+=left*23;
                                    kicked=true;
                                }
                                chassis.linearVelocity=v;
                            }
                            Crash8Motor(0,0,false);
                            float now=t-(steps-1-j)*Step;
                            // Damage reports lag first contact by five steps.
                            if(impact<0&&crash8Last==post)impact=now;
                        }
                        // Drive10Late emits once per rendered frame from the final wheel sample.
                        for(int i=0;i<4;i++){
                            var w=drive10Wheels[i];
                            if(!w.grounded||w.surface!=Drive10Surface.Asphalt||w.power<=9000)continue;
                            if(impact<0)smoke=true;
                            lastSmoke=t;
                        }
                        if(side&&!loose&&wreck31.TryGetValue(Wreck31Active,out var record)&&record.deform124 is Deform124State state)
                            foreach(var piece in deform126Loose)
                                if(piece?.dent154MirrorOwner==state&&piece.life>0)loose=true;
                        var aim=car.position+Vector3.up*.72f+car.rotation*lead;
                        return (aim+(side?car.rotation*localEye:offset),aim,side?30:34);
                    }
                    yield return Gif235Film(name,3.5f,Frame,EndFrame);
                    bool ok=gif235Clear&&impact>=.4f&&impact<=1.2f&&crash8Impacts>0&&!smoke
                        &&mixed==0&&delay>=0&&time-impact>=2.1999f&&lastSmoke+1.95f<=time&&Crash8Deepest>.15f&&(!side||loose);
                    Debug.Log($"PROBE {(ok?"PASS":"FAIL")} gif235 {name} hit={impact:F2}s depth={Crash8Deepest:F3} mirror={loose} preSmoke={smoke} lastSmoke={lastSmoke:F2} mixed={mixed} dentFrames={delay}");
                    passed&=ok;
                    Crash8Clear();
                }
                if(fall){
                    yield return Fall271Record();
                    passed&=gif235Passed;
                }
                gif235Passed=passed;
            }finally{
                Crash8Clear();Destroy(crash8Probing);
            }
        }
    }

    public sealed partial class Neighborhood
    {
        internal bool Dent243Sky(Vector3 point,Vector3 sun){
            var cell=WorldData.Cell(new Vector2(point.x,-point.z));
            var ray=new Ray(point,sun);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                if(!active.TryGetValue(cell+new Vector2Int(x,y),out var block)||block.grove==null)continue;
                foreach(var tree in block.grove){
                    if(!Shed133Size(tree,out float radius,out float height))continue;
                    var center=tree.pose.GetPosition()+Vector3.up*(height*.65f);
                    var crown=new Bounds(center,new Vector3(radius*2,height*.7f,radius*2));
                    if(crown.IntersectRay(ray))return false;
                }
            }
            return true;
        }
    }
}
#endif
