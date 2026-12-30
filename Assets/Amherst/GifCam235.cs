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
        IEnumerator Gif235Film(string name,float seconds,Func<float,(Vector3 eye,Vector3 aim,float fov)> pose,
            Func<bool> stopWhen=null){
            int limit=Mathf.RoundToInt(seconds*20);
            if(limit<1||string.IsNullOrWhiteSpace(name)||name=="."||name==".."||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)
                throw new ArgumentException("Invalid clip name or duration");
            string path=Path.Combine(TestFolder,"gif235",name);
            Directory.CreateDirectory(path);
            // Shorter retakes must end at the last new frame.
            foreach(string file in Directory.GetFiles(path,"*.jpg"))
                if(int.TryParse(Path.GetFileNameWithoutExtension(file),out int id)&&id>0&&Path.GetFileName(file)==$"{id:0000}.jpg")
                    File.Delete(file);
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

        IEnumerator Gif235Crashes(){
            if(Valley.Headless||coop16On){Debug.LogError("gif235 needs an offline graphics player");yield break;}
            while(!ready||!street13On||!folkReady)yield return null;
            string[] scenes={"crash-side","crash-pole","crash-coupe"};
            const string prefix="-gifs235Only=";
            string[] only=scenes;
            foreach(string arg in Environment.GetCommandLineArgs())
                if(arg.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))only=arg.Substring(prefix.Length).Split(',');
            foreach(string key in only)if(Array.IndexOf(scenes,key)<0){Debug.LogError("Unknown gif235 scene "+key);yield break;}
            testing=mute=trafficNone=crash8Scripted=crash8NoParked=true;
            page=0;cleanFrame=showStats=false;
            Coop16OnRoad(coop16Town,0);
            Valley.RequestWeather(0,true);Valley.RequestHour(15,true);
            folkCheck=anchorClock=1e9f;folkTarget=0;
            yield return Settle(8);
            if(!ProbeRoad()){Debug.LogError("gif235 needs an open road");yield break;}
            Crash8Straight();
            SolidWorldLive=true;
            crash8Probing=Valley.NewMaterial("Lit");
            crash8Probing.SetColor("_BaseColor",new Color(.24f,.18f,.12f));
            bool passed=true;
            try{
                foreach(string name in scenes){
                    if(Array.IndexOf(only,name)<0)continue;
                    bool side=name=="crash-side";
                    ParkPhysics();ReleaseCamera();
                    // Reverse the run when the damaged panel faces away from the sun.
                    var road=Crash8Turn(0);
                    if(Vector3.Dot(road*(side?Vector3.left:Vector3.forward),Valley.SunDir)<0){
                        crash8Origin=Crash8At(90,0);
                        crash8Along=-crash8Along;crash8Side=-crash8Side;
                        road=Crash8Turn(0);
                    }
                    SelectVehicle(name=="crash-coupe");
                    FolkClear();ResetTraffic();
                    float launch=side?15:22;
                    Crash8Start(40,0,0,launch);
                    Pose(1);
                    if(!crash8Built)Crash8Build();else Crash8Shape();
                    Crash8Prepare(touring?1:0);
                    var shell=chassis.GetComponent<BoxCollider>();
                    float across=side?shell.center.x-shell.size.x*.5f-.54f:0;
                    // Keep the side post below the mirror.
                    var post=Crash8Box(Crash8World(side?51:56,across,side?.32f:2.8f),road,
                        new Vector3(.29f,side?.84f:6,.29f)).GetComponent<Collider>();
                    Physics.SyncTransforms();
                    yield return Settle(12);
                    var lead=side?new Vector3(-.86f,0,.06f):Vector3.forward*1.1f;
                    Vector3 offset=default;
                    for(int i=0;i<6;i++){
                        var candidate=road*(side?new Vector3(-3.35f,1.28f,-1.55f):new Vector3(-4.8f,2.4f,3.6f));
                        if(!side&&i%2==1)candidate=Vector3.Reflect(candidate,road*Vector3.right);
                        candidate.y+=side?i*.25f:i/2;
                        var eye=chassis.position+Vector3.up*.72f+road*lead+candidate;
                        if(Physics.CheckSphere(eye,.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||
                            Physics.SphereCast(eye,.4f,road*Vector3.forward,out _,17,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                        offset=candidate;break;
                    }
                    if(offset==default){Debug.LogError(name+" camera path blocked");yield break;}
                    bool loose=false,smoke=false,kicked=false;
                    float impact=-1,lastSmoke=-10;
                    var forward=road*Vector3.forward;
                    var left=road*Vector3.left;
                    var localEye=Quaternion.Inverse(road)*offset;
                    int steps=Mathf.RoundToInt(.05f/Step);
                    (Vector3,Vector3,float) Frame(float t){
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
                    const float duration=4.5f;
                    yield return Gif235Film(name,duration,Frame);
                    bool ok=gif235Clear&&impact>=.4f&&impact<=1.2f&&crash8Impacts>0&&!smoke
                        &&lastSmoke+2.1f<=duration-.05f&&Crash8Deepest>.15f&&(!side||loose);
                    Debug.Log($"PROBE {(ok?"PASS":"FAIL")} gif235 {name} hit={impact:F2}s depth={Crash8Deepest:F3} mirror={loose} preSmoke={smoke} lastSmoke={lastSmoke:F2}");
                    passed&=ok;
                    Crash8Clear();
                }
                gif235Passed=passed;
            }finally{
                Crash8Clear();Destroy(crash8Probing);
            }
        }
    }
}
#endif
