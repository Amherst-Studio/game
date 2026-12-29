#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int blur129Failures;
        RenderTexture blur129Vectors;
        int blur129Copied=-1;
        bool blur129Capture;

        // Copy before Render Graph recycles the camera's transient RG16 texture.
        void Blur129Capture(RenderTargetIdentifier color,CommandBuffer commands){
            if(!blur129Capture)return;
            commands.CopyTexture(new RenderTargetIdentifier("_MotionVectorTexture"),blur129Vectors);
            blur129Copied=Time.frameCount;
        }
        bool blur129Finished;
        enum Blur129Shot { Pass, Houses, Follow, Rotor, Run, Punch, Can, Teleport }

        // Pick the visible triangle at the pixel center. A bone pivot is inside the skin.
        sealed class Blur129Surface
        {
            readonly int[] indices;
            readonly Vector3[] points;
            internal Blur129Surface(Mesh mesh){
                if(mesh.isReadable){indices=mesh.triangles;points=mesh.vertices;return;}
                int stream=mesh.GetVertexAttributeStream(VertexAttribute.Position);
                int stride=mesh.GetVertexBufferStride(stream)/4;
                using var vertices=mesh.GetVertexBuffer(stream);
                using var triangles=mesh.GetIndexBuffer();
                var v=AsyncGPUReadback.Request(vertices);
                var t=AsyncGPUReadback.Request(triangles);
                v.WaitForCompletion();t.WaitForCompletion();
                if(v.hasError||t.hasError||mesh.GetVertexAttributeFormat(VertexAttribute.Position)!=VertexAttributeFormat.Float32)
                    throw new InvalidOperationException("BLUR129 unreadable positions on "+mesh.name);
                var floats=v.GetData<float>();
                points=new Vector3[mesh.vertexCount];
                int offset=mesh.GetVertexAttributeOffset(VertexAttribute.Position)/4;
                for(int i=0;i<points.Length;i++,offset+=stride)
                    points[i]=new Vector3(floats[offset],floats[offset+1],floats[offset+2]);
                if(mesh.indexFormat==IndexFormat.UInt32)indices=t.GetData<int>().ToArray();
                else{
                    var shorts=t.GetData<ushort>();
                    indices=new int[shorts.Length];
                    for(int i=0;i<indices.Length;i++)indices[i]=shorts[i];
                }
            }

            internal void Hit(Ray ray,Matrix4x4 now,Matrix4x4 before,ref float depth,ref Vector3 oldPoint,
                Blur129Surface oldSkin=null){
                var inv=now.inverse;
                var origin=inv.MultiplyPoint3x4(ray.origin);
                var direction=inv.MultiplyVector(ray.direction);
                var previous=oldSkin?.points??points;
                for(int n=0;n+2<indices.Length;n+=3){
                    int a=indices[n],b=indices[n+1],c=indices[n+2];
                    var e=points[b]-points[a];var f=points[c]-points[a];
                    var p=Vector3.Cross(direction,f);
                    float det=Vector3.Dot(e,p);
                    if(Mathf.Abs(det)<1e-10f)continue;
                    var s=origin-points[a];
                    float u=Vector3.Dot(s,p)/det;
                    if(u<0||u>1)continue;
                    var q=Vector3.Cross(s,e);
                    float v=Vector3.Dot(direction,q)/det;
                    if(v<0||u+v>1)continue;
                    float d=Vector3.Dot(f,q)/det;
                    if(d<0||d>=depth)continue;
                    depth=d;
                    oldPoint=before.MultiplyPoint3x4(previous[a]*(1-u-v)+previous[b]*u+previous[c]*v);
                }
            }
        }

        void Blur129Check(bool ok,string detail){
            if(!ok)blur129Failures++;
            Debug.Log($"BLUR129 {(ok?"PASS":"FAIL")} {detail}");
        }

        // Render textures use Unity's bottom-left viewport convention after the GPU projection flip.
        void Blur129Pixel(string label,Vector3 aim,Matrix4x4 oldVP,bool zero,
            Blur129Surface surface=null,Matrix4x4 now=default,Matrix4x4 before=default,
            Blur129Surface[] skins=null,Blur129Surface[] prior=null,Matrix4x4[] poses=null,Matrix4x4[] last=null){
            var tex=blur129Vectors;
            if(blur129Copied!=Time.frameCount||!tex||tex.width!=lens.pixelWidth||tex.height!=lens.pixelHeight){
                Blur129Check(false,label+" missing native motion texture");return;
            }
            var screen=lens.WorldToScreenPoint(aim);
            int x=Mathf.FloorToInt(screen.x),y=Mathf.FloorToInt(screen.y);
            if(screen.z<=0||(uint)x>=tex.width||(uint)y>=tex.height){
                Blur129Check(false,label+" off screen");return;
            }
            var pixel=new Vector2(x+.5f,y+.5f);
            var ray=lens.ScreenPointToRay(pixel);
            float distance=float.PositiveInfinity;
            Vector3 world=ray.GetPoint(10);
            if(surface!=null)surface.Hit(ray,now,before,ref distance,ref world);
            if(skins!=null)for(int i=0;i<skins.Length;i++)
                skins[i]?.Hit(ray,poses[i],last[i],ref distance,ref world,prior[i]);
            if((surface!=null||skins!=null)&&float.IsInfinity(distance)){
                Blur129Check(false,label+" missed geometry");return;
            }
            var ndc=oldVP.MultiplyPoint(world);
            var size=new Vector2(tex.width,tex.height);
            var expected=zero?Vector2.zero:pixel-Vector2.Scale(size,new Vector2(ndc.x+1,ndc.y+1)*.5f);
            var request=AsyncGPUReadback.Request(tex,0,x,1,y,1,0,1,TextureFormat.RGFloat);
            request.WaitForCompletion();
            if(request.hasError){Blur129Check(false,label+" vector readback");return;}
            var measured=Vector2.Scale(size,request.GetData<Vector2>()[0]);
            float error=(measured-expected).magnitude;
            bool correct=zero?measured.magnitude<.01f:expected.magnitude>.5f&&error<.5f;
            Blur129Check(correct,$"{label} pixel={x},{y} expected={expected:F3} got={measured:F3} error={error:F3}px");
        }

        static void Blur129Bake(SkinnedMeshRenderer[] actors,Mesh scratch,Blur129Surface[] surfaces,Matrix4x4[] poses){
            for(int i=0;i<actors.Length;i++){
                var skin=actors[i];
                if(!skin.enabled||!skin.gameObject.activeInHierarchy||!skin.sharedMesh)continue;
                skin.BakeMesh(scratch);
                surfaces[i]=new Blur129Surface(scratch);
                poses[i]=skin.localToWorldMatrix;
            }
        }

        IEnumerator Blur129Probe(){
            if(coop16ServerOn||Valley.Headless)yield break;
            string folder=Path.Combine(TestFolder,"blur129");
            Directory.CreateDirectory(folder);
            testing=mute=trafficNone=crash8Scripted=true;
            page=0;Navigate(-1);missions13?.Still(1e6f);
            yield return Settle(10);
            if(!ProbeRoad()){Blur129Check(false,"no road");yield break;}
            Crash8Straight();ResetTraffic();SolidClear();
            var map=Crash8At(45,0);
            Place(Crash8At(26,0),WorldData.Heading(crash8Along));
            walking=true;
            var saved=gfx15.Copy();
            var timing=Time.captureDeltaTime;
            var jitter=lensData.taaSettings.jitterScale;
            // Keep the vector texture available even in Off and on the first frame of a cut.
            gfx15.aa=3;gfx15.mode=0;Gfx15Apply();lensData.taaSettings.jitterScale=0;
            Gfx15Target();
            if(auditTarget&&auditTarget.antiAliasing!=1){auditTarget.Release();auditTarget.antiAliasing=1;}
            yield return Settle(45);
            const int model=Cars18.Hatchback;
            town.Rival18(model,out _,out var wheelMesh);
            var shell=new Blur129Surface(town.Street13Shell(model));
            var wheel=new Blur129Surface(wheelMesh);
            var axle=town.Axles18(model);
            var center=new Vector3(axle.y,axle.x,axle.z);
            var runner=new CastRig(1,transform);
            var actors=runner.body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var baked=new Mesh();
            var prior=new Blur129Surface[actors.Length];var skins=new Blur129Surface[actors.Length];
            var last=new Matrix4x4[actors.Length];var poses=new Matrix4x4[actors.Length];
            var heli=new HeliView73(this);
            var rotor=heli.Speaker76.Find("Rotor");
            var vane=new Blur129Surface(rotor.GetComponent<MeshFilter>().sharedMesh);
            var bin=new GameObject("Blur129 bin");
            var binMesh=KerbsideKit.Build(KerbsideKit.Kind.BinGrey,false);
            var can=new Blur129Surface(binMesh);
            var atlas=KerbsideKit.Atlas();
            var paint=Valley.NewMaterial("Lit");
            paint.SetTexture("_BaseMap",atlas);
            bin.AddComponent<MeshFilter>().sharedMesh=binMesh;
            bin.AddComponent<MeshRenderer>().Unbounced().sharedMaterial=paint;
            Blur129.Track(bin.transform);
            var eof=new WaitForEndOfFrame();
            town.car10Feed=new List<Neighborhood.PassingCar>(1);
            blur129Vectors=new RenderTexture(lens.pixelWidth,lens.pixelHeight,0,RenderTextureFormat.RGHalf);
            blur129Vectors.Create();
            CameraCaptureBridge.AddCaptureAction(lens,Blur129Capture);
            var meter=UnityEngine.Profiling.Recorder.Get("MotionBlur");
            bool recording=meter.isValid&&meter.enabled;
            if(meter.isValid)meter.enabled=true;
            try{
                foreach(int fps in new[]{30,60,120}){
                    float step=1f/fps;
                    float shutter=2*step*Mathf.Clamp01(.5f*Blur129Exposure(1,true,0,0)/step);
                    Blur129Check(Mathf.Abs(shutter-.010f)<1e-6f,$"{fps} fps shutter={shutter:F5}s");
                    float previous=0;
                    foreach(float pace in new[]{10f,18f,26f,34f,42f}){
                        float drive=2*step*Mathf.Clamp01(.5f*Blur129Exposure(1,false,pace,0)/step);
                        Blur129Check(drive>=previous&&drive<=.00401f&&(pace<12?drive==0:drive>0),
                            $"{fps} fps pace={pace} shutter={drive:F5}s");
                        previous=drive;
                    }
                }
                const float dt=1f/60;
                Time.captureDeltaTime=dt;
                var origin=data.World(map,.02f);
                var turn=Quaternion.LookRotation(new Vector3(crash8Along.x,0,-crash8Along.y));
                var right=turn*Vector3.right;
                var ahead=turn*Vector3.forward;
                var up=Vector3.up;
                var house=Vector2.zero;
                yield return eof;
                foreach(Blur129Shot shot in Enum.GetValues(typeof(Blur129Shot))){
                    bool person=shot==Blur129Shot.Run||shot==Blur129Shot.Punch;
                    bool drive=shot==Blur129Shot.Follow;
                    bool vehicle=drive||shot==Blur129Shot.Pass||shot==Blur129Shot.Teleport;
                    blur129Capture=false;
                    if(shot==Blur129Shot.Houses){
                        var townCenter=new Vector2(-350,1650);
                        Place(townCenter,0);walking=true;yield return Settle(24);
                        float best=float.PositiveInfinity;
                        for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                            var row=town.Houses(WorldData.Cell(townCenter)+new Vector2Int(x,y));
                            if(row==null)continue;
                            foreach(var home in row){
                                float d=(home.center-townCenter).sqrMagnitude;
                                if(d<best&&d>225){best=d;house=home.center;}
                            }
                        }
                        Blur129Check(!float.IsInfinity(best),"house selected");
                        yield return eof;
                    }
                    if(drive){
                        Cars20Take(model,new Car20{manual=1});
                        cars128Taken=Cars128Traffic(95);
                        Place(Crash8At(26,0),WorldData.Heading(crash8Along));
                        ParkPhysics();yield return Settle(24);yield return eof;
                    }
                    if(shot==Blur129Shot.Rotor){
                        Place(Crash8At(26,0),WorldData.Heading(crash8Along));
                        walking=true;yield return Settle(12);yield return eof;
                    }
                    runner.body.gameObject.SetActive(person);
                    bin.SetActive(shot==Blur129Shot.Can);
                    heli.Speaker76.gameObject.SetActive(shot==Blur129Shot.Rotor);
                    foreach(int level in new[]{0,1}){
                        gfx15.blur=level;
                        CutHistory();
                        string label=shot+(level==0?"-Off":"-Full");
                        Matrix4x4 oldVP=default,old=default,oldWheel=default;
                        using var stats=new Measure33();
                        long gpu129=0;int samples129=0;
                        for(int frame=-12;frame<=0;frame++){
                            float time=frame*dt;
                            var eye=origin+right*5+up*1.35f;
                            var aim=origin+up*.83f;
                            var pose=Matrix4x4.identity;
                            var tire=Matrix4x4.identity;
                            town.car10Feed.Clear();
                            if(vehicle){
                                float distance=time*(drive?26.8224f:13.4112f);
                                if(shot==Blur129Shot.Teleport&&frame<0)distance-=5;
                                var at=origin+ahead*distance;
                                pose=Matrix4x4.TRS(at,turn,Vector3.one);
                                tire=pose*Matrix4x4.TRS(center,Quaternion.AngleAxis(distance/axle.x*Mathf.Rad2Deg,Vector3.right),Vector3.one);
                                town.car10Feed.Add(new Neighborhood.PassingCar{type=model,paint=2,cars128Id=Cars128Traffic(95),
                                    pose=pose,travel=distance});
                                if(drive){eye+=ahead*distance;aim+=ahead*distance;speed=26.8224f;}
                            }else if(shot==Blur129Shot.Houses){
                                eye=data.World(new Vector2(-350,1650),1.65f);
                                aim=eye+Quaternion.AngleAxis(time*60,up)*(data.World(house,2)-eye);
                            }else if(shot==Blur129Shot.Rotor){
                                var at=origin+up*32;
                                heli.Speaker76.SetPositionAndRotation(at,turn);
                                rotor.localRotation=Quaternion.Euler(0,time*2160,0);
                                pose=rotor.localToWorldMatrix;
                                aim=at+up*1.4f;eye=aim+right*3+up*13;
                            }else if(person){
                                runner.body.SetPositionAndRotation(origin+ahead*(shot==Blur129Shot.Run?time*4:0),turn);
                                runner.run.Apply(.34f+time/runner.run.duration);
                                if(shot==Blur129Shot.Punch)Street13Arm(runner,1,Mathf.Clamp01(.46f+time/.34f));
                                eye=origin+right*3+up*1.3f;aim=origin+up*1.08f;
                            }else{
                                var at=origin+up*(1+time*2-4.905f*time*time)+ahead*(time*8);
                                bin.transform.SetPositionAndRotation(at,turn*Quaternion.Euler(26+time*150,0,0));
                                pose=bin.transform.localToWorldMatrix;
                                aim=origin+up*1.5f;
                            }
                            blur129Capture=frame==0;
                            HoldCamera(eye,aim,48);
                            yield return null;
                            yield return eof;
                            if(frame<0){
                                if(frame>=-6){
                                    stats.Sample();
                                    long ns=meter.isValid?meter.gpuElapsedNanoseconds:0;
                                    if(ns>0){gpu129+=ns;samples129++;}
                                }
                                if(frame!=-1)continue;
                                oldVP=lens.nonJitteredProjectionMatrix*lens.worldToCameraMatrix;
                                old=pose;oldWheel=tire;
                                if(person)Blur129Bake(actors,baked,prior,last);
                                continue;
                            }
                            bool pan=shot==Blur129Shot.Houses;
                            string cost=samples129==0?"n/a":(gpu129*1e-6/samples129).ToString("F3");
                            Blur129Check(gfx15Blur.active==(level!=0&&!pan),
                                $"{label} intensity={gfx15Blur.intensity.value:F4} MotionBlur GPU ms={cost} GPU frame ms {stats.Results()}");
                            if(vehicle){
                                bool reset=shot==Blur129Shot.Teleport;
                                Blur129Pixel(label+" body",pose.MultiplyPoint3x4(up*.72f),oldVP,drive||reset,shell,pose,old);
                                if(drive)Blur129Pixel(label+" wheel",tire.MultiplyPoint3x4(up*(axle.x*.87f)),oldVP,false,wheel,tire,oldWheel);
                                else Blur129Pixel(label+" road",origin+right*2,oldVP,true);
                            }else if(pan)Blur129Pixel(label+" camera only",aim,oldVP,false);
                            else if(person){
                                Blur129Bake(actors,baked,skins,poses);
                                var point=shot==Blur129Shot.Run?runner.spine.position:runner.right.wrist.position;
                                Blur129Pixel(label,point,oldVP,false,skins:skins,prior:prior,poses:poses,last:last);
                            }else if(shot==Blur129Shot.Rotor)
                                Blur129Pixel(label,rotor.TransformPoint(0,.085f,2.55f),oldVP,false,vane,pose,old);
                            else Blur129Pixel(label,bin.transform.TransformPoint(binMesh.bounds.center),oldVP,false,can,pose,old);
                            Course18Save(folder,label);
                        }
                    }
                }
                blur129Finished=true;
                Debug.Log($"BLUR129 complete failures={blur129Failures}");
            }finally{
                if(meter.isValid)meter.enabled=recording;
                CameraCaptureBridge.RemoveCaptureAction(lens,Blur129Capture);
                blur129Vectors.Release();Destroy(blur129Vectors);
                lensData.taaSettings.jitterScale=jitter;
                ReleaseCamera();town.car10Feed=null;
                heli.Dispose73();Destroy(runner.body.gameObject);Destroy(baked);
                Destroy(bin);Destroy(binMesh);Destroy(atlas);Destroy(paint);
                Time.captureDeltaTime=timing;gfx15=saved;
            }
        }
    }
}
#endif
