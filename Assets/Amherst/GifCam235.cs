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
            Valley.RequestHour(15,true);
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
                    Place(Crash8At(40,0),WorldData.Heading(crash8Along)+(side?Mathf.PI*.5f:0));
                    SelectVehicle(name=="crash-coupe");
                    FolkClear();ResetTraffic();Crash8CarsClear();
                    speed=0;Engage();Pose(1);
                    if(!crash8Built)Crash8Build();else Crash8Shape();
                    Wreck31Forget(Wreck31Active);Wreck31Mend();
                    Crash8Prepare(touring?1:0);
                    var road=Crash8Turn(0);
                    // A broadside skid puts the left door against the post.
                    Crash8Box(Crash8World(side?53.5f:53,0,2.8f),road,new Vector3(.29f,6,.29f));
                    Physics.SyncTransforms();
                    yield return Settle(12);
                    // Check the full tracking path before choosing a side of the road.
                    var lead=road*(side?new Vector3(.42f,0,.65f):Vector3.forward*1.1f);
                    Vector3 offset=default;
                    for(int i=0;i<6;i++){
                        var candidate=road*(side?new Vector3(3.5f,2.35f,4.7f):new Vector3(-4.8f,2.4f,3.6f));
                        if(i%2==1)candidate=Vector3.Reflect(candidate,road*Vector3.right);
                        candidate.y+=i/2;
                        var eye=chassis.position+Vector3.up*.72f+lead+candidate;
                        if(Physics.CheckSphere(eye,.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||
                            Physics.SphereCast(eye,.4f,road*Vector3.forward,out _,17,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                        offset=candidate;break;
                    }
                    if(offset==default){Debug.LogError(name+" camera path blocked");yield break;}
                    crash8Impacts=0;
                    bool loose=false;
                    float impact=-1;
                    (Vector3,Vector3,float) Frame(float t){
                        if(t==0){
                            chassis.linearVelocity=road*Vector3.forward*(side?21:16);
                            CutHistory();
                        }else Motor(.05f,0,0,false);
                        street13Health=1e6f;
                        if(crash8Impacts>0&&impact<0)impact=t;
                        if(side&&!loose&&wreck31.TryGetValue(Wreck31Active,out var record)&&record.deform124 is Deform124State state)
                            foreach(var piece in deform126Loose)
                                if(piece?.dent154MirrorOwner==state&&piece.life>0)loose=true;
                        var aim=car.position+Vector3.up*.72f+lead;
                        return (aim+offset,aim,34);
                    }
                    yield return Gif235Film(name,3.5f,Frame);
                    bool ok=gif235Clear&&impact>0&&Crash8Deepest>0&&(!side||loose);
                    Debug.Log($"PROBE {(ok?"PASS":"FAIL")} gif235 {name} hit={impact:F2}s depth={Crash8Deepest:F3} mirror={loose}");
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
