#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int blur129Failures;
        RenderTexture blur129Vectors;
        int blur129Copied=-1;
        bool blur129Capture;

        Blur130VectorPass blur130Pass;
        string blur130Missing;

        sealed class Blur130VectorPass : ScriptableRenderPass
        {
            readonly Homecoming probe;
            readonly RTHandle target;
            internal Blur130VectorPass(Homecoming owner,RTHandle destination){
                probe=owner;target=destination;
                renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing;
                ConfigureInput(ScriptableRenderPassInput.Motion);
            }
            public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame){
                var source=frame.Get<UniversalResourceData>().motionVectorColor;
                if(!source.IsValid()){probe.blur130Missing="URP motionVectorColor unavailable";return;}
                var desc=source.GetDescriptor(graph);
                if(desc.width!=target.rt.width||desc.height!=target.rt.height){
                    probe.blur130Missing=$"motion texture {desc.width}x{desc.height} differs from probe target";
                    return;
                }
                // Imported targets survive the graph until the pixel readback.
                graph.AddBlitPass(source,graph.ImportTexture(target),Vector2.one,Vector2.zero,
                    passName:"BLUR130 capture motion");
                probe.blur129Copied=Time.frameCount;
            }
        }

        void Blur130Capture(ScriptableRenderContext context,Camera camera){
            if(blur129Capture&&camera==lens)lensData.scriptableRenderer.EnqueuePass(blur130Pass);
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

            internal readonly Mesh danny167Source;
            internal bool danny167ObjectMotion;
            internal Blur129Surface(Mesh baked,Mesh source){
                indices=baked.triangles;
                points=new Vector3[baked.vertexCount];
                danny167Source=source;
            }

            internal void Danny167Pose(Mesh baked,List<Vector3> scratch){
                baked.GetVertices(scratch);
                scratch.CopyTo(points);
            }

            // Renderer bounds cover a whole stride, even on a single eyelash.
            internal void Smear189Box(Matrix4x4 clip,ref Vector2 low,ref Vector2 high){
                foreach(int i in indices){
                    var v=clip.MultiplyPoint(points[i]);
                    low=Vector2.Min(low,v);
                    high=Vector2.Max(high,v);
                }
            }

            // Prefer the camera side of the limb so rounding lands inside its silhouette.
            internal void Danny167Aim(Matrix4x4 pose,Vector3 target,ref float best,ref Vector3 aim){
                foreach(int index in indices){
                    var point=pose.MultiplyPoint3x4(points[index]);
                    float d=(point-target).sqrMagnitude;
                    if(d>=best)continue;
                    best=d;aim=point;
                }
            }

            internal void Hit(Ray ray,Matrix4x4 now,Matrix4x4 before,ref float depth,ref Vector3 oldPoint,
                Blur129Surface oldSkin=null){
                var inv=now.inverse;
                var origin=inv.MultiplyVector(ray.origin-now.GetPosition());
                var direction=inv.MultiplyVector(ray.direction);
                var previous=oldSkin?.points??points;
                // A centimeter rig changes the determinant by the cube of its scale.
                float epsilon=1e-10f*Mathf.Abs(inv.determinant);
                for(int n=0;n+2<indices.Length;n+=3){
                    int a=indices[n],b=indices[n+1],c=indices[n+2];
                    var e=points[b]-points[a];var f=points[c]-points[a];
                    var p=Vector3.Cross(direction,f);
                    float det=Vector3.Dot(e,p);
                    if(Mathf.Abs(det)<=epsilon)continue;
                    var s=origin-points[a];
                    float u=Vector3.Dot(s,p)/det;
                    if(u<0||u>1)continue;
                    var q=Vector3.Cross(s,e);
                    float v=Vector3.Dot(direction,q)/det;
                    if(v<0||u+v>1)continue;
                    float d=Vector3.Dot(f,q)/det;
                    if(d<0||d>=depth)continue;
                    depth=d;
                    oldPoint=(before.GetPosition()-ray.origin)+before.MultiplyVector(previous[a]*(1-u-v)+previous[b]*u+previous[c]*v);
                }
            }
        }

        void Blur129Check(bool ok,string detail){
            if(!ok)blur129Failures++;
            Debug.Log($"BLUR129 {(ok?"PASS":"FAIL")} {detail}");
        }

        // Keep both endpoints relative to the eye. Near-plane points lose pixels miles from town.
        void Blur129Pixel(string label,Vector3 aim,Matrix4x4 oldVP,bool zero,
            Blur129Surface surface=null,Matrix4x4 now=default,Matrix4x4 before=default,
            Blur129Surface[] skins=null,Blur129Surface[] prior=null,Matrix4x4[] poses=null,Matrix4x4[] last=null,Transform wrist=null){
            var tex=blur129Vectors;
            if(blur129Copied!=Time.frameCount||!tex||tex.width!=lens.pixelWidth||tex.height!=lens.pixelHeight){
                Blur129Check(false,label+" "+(blur130Missing??"motion pass missing for this frame or lens size changed"));return;
            }
            var screen=lens.WorldToScreenPoint(aim);
            int x=Mathf.FloorToInt(screen.x),y=Mathf.FloorToInt(screen.y);
            if(screen.z<=0||(uint)x>=tex.width||(uint)y>=tex.height){
                Blur129Check(false,label+" off screen");return;
            }
            var pixel=new Vector2(x+.5f,y+.5f);
            var projection=lens.nonJitteredProjectionMatrix;
            var local=projection.inverse.MultiplyPoint(new Vector3(2*pixel.x/tex.width-1,2*pixel.y/tex.height-1,0));
            var ray=new Ray(lens.transform.position,lens.cameraToWorldMatrix.MultiplyVector(local));
            float distance=float.PositiveInfinity;
            Vector3 world=ray.direction*10;
            if(surface!=null)surface.Hit(ray,now,before,ref distance,ref world);
            Blur129Surface hit=null;
            if(skins!=null)for(int i=0;i<skins.Length;i++){
                if(skins[i]==null)continue;
                if(prior[i]==null||prior[i].danny167Source!=skins[i].danny167Source){
                    Blur129Check(false,label+" missing previous skin");return;
                }
                float depth=distance;
                skins[i].Hit(ray,poses[i],last[i],ref distance,ref world,prior[i]);
                if(distance<depth)hit=skins[i];
            }
            if((surface!=null||skins!=null)&&float.IsInfinity(distance)){
                Blur129Check(false,label+" missed geometry");return;
            }
            if(wrist&&Vector3.Distance(ray.GetPoint(distance),wrist.position)>.09f){
                Blur129Check(false,label+" visible surface outside 9 cm of wrist");return;
            }
            if(hit!=null)Blur129Check(hit.danny167ObjectMotion,label+" skinned object motion on "+hit.danny167Source.name);
            var ndc=oldVP.MultiplyPoint(world);
            var size=new Vector2(tex.width,tex.height);
            var expected=zero?Vector2.zero:pixel-Vector2.Scale(size,new Vector2(ndc.x+1,ndc.y+1)*.5f);
            var request=AsyncGPUReadback.Request(tex,0,x,1,y,1,0,1,TextureFormat.RGFloat);
            request.WaitForCompletion();
            if(request.hasError||request.GetData<Vector2>().Length!=1){
                Blur129Check(false,label+" RGFloat pixel readback failed");return;
            }
            var measured=Vector2.Scale(size,request.GetData<Vector2>()[0]);
            float error=(measured-expected).magnitude;
            bool correct=zero?measured.magnitude<.01f:expected.magnitude>.5f&&error<.5f;
            Blur129Check(correct,$"{label} pixel={x},{y} expected={expected:F3} got={measured:F3} error={error:F3}px");
        }

        static void Danny167Bake(SkinnedMeshRenderer[] actors,Blur129Surface[] surfaces,Matrix4x4[] poses,
            Mesh baked,List<Vector3> scratch){
            for(int i=0;i<actors.Length;i++){
                var skin=actors[i];
                if(!skin.enabled||skin.forceRenderingOff||!skin.isVisible||!skin.gameObject.activeInHierarchy||!skin.sharedMesh){
                    surfaces[i]=null;
                    continue;
                }
                // BakeMesh(false) leaves scale to the transform, including the rig's import scale.
                skin.BakeMesh(baked,false);
                if(surfaces[i]==null||surfaces[i].danny167Source!=skin.sharedMesh)
                    surfaces[i]=new Blur129Surface(baked,skin.sharedMesh);
                surfaces[i].Danny167Pose(baked,scratch);
                surfaces[i].danny167ObjectMotion=skin.skinnedMotionVectors&&
                    skin.motionVectorGenerationMode==MotionVectorGenerationMode.Object;
                poses[i]=skin.transform.localToWorldMatrix;
            }
        }

        IEnumerator Blur129Probe(){
            if(coop16ServerOn||Valley.Headless)yield break;
            if(!SystemInfo.supportsAsyncGPUReadback){Blur129Check(false,"GPU readback unsupported");yield break;}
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
            var scratch=new List<Vector3>();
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
            RTHandle target=null;
            try{
                if(!blur129Vectors.Create()){Blur129Check(false,"cannot create RGHalf motion target");yield break;}
                target=RTHandles.Alloc(blur129Vectors);
                blur130Pass=new Blur130VectorPass(this,target);
                RenderPipelineManager.beginCameraRendering+=Blur130Capture;
                foreach(int fps in new[]{30,60,120}){
                    float step=1f/fps;
                    float mid=Cars128Kit.Blur130RimFade(31*step,step,.01f);
                    Blur129Check(Cars128Kit.Blur130RimFade(80*step,step,0)==0&&
                        Cars128Kit.Blur130RimFade(16*step,step,.01f)==0&&Mathf.Abs(mid-.5f)<.001f&&
                        Cars128Kit.Blur130RimFade(80*step,step,.00001f)<.001f&&
                        Cars128Kit.Blur130RimFade(2*Mathf.PI,step,.01f)==1,$"{fps} fps rim fade midpoint={mid:F3}");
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
                    float offMs=float.NaN;
                    foreach(int level in new[]{0,1}){
                        gfx15.blur=level;
                        CutHistory();
                        string label=shot+(level==0?"-Off":"-Full");
                        Matrix4x4 oldVP=default,old=default,oldWheel=default;
                        Vector3 oldEye=default;
                        using var counters=new Measure33();
                        gfx15Gpu.Clear();
                        ulong stamp=0;
                        for(int frame=-26;frame<=0;frame++){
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
                            if(blur129Capture)blur130Missing=null;
                            HoldCamera(eye,aim,48);
                            yield return null;
                            yield return eof;
                            if(frame<0){
                                // Exclude the previous shot and delayed GPU results from the median.
                                if(frame>=-12)counters.Sample();
                                FrameTimingManager.CaptureFrameTimings();
                                if(FrameTimingManager.GetLatestTimings(1,gfx15Timing)>0){
                                    var sample=gfx15Timing[0];
                                    if(frame>=-12&&sample.frameStartTimestamp>stamp&&CardTime33(sample.gpuFrameTime))
                                        gfx15Gpu.Add((float)sample.gpuFrameTime);
                                    stamp=sample.frameStartTimestamp;
                                }
                                if(frame!=-1)continue;
                                oldEye=lens.transform.position;
                                var view=lens.worldToCameraMatrix;
                                view.SetColumn(3,new Vector4(0,0,0,1));
                                oldVP=lens.nonJitteredProjectionMatrix*view;
                                old=pose;oldWheel=tire;
                                if(person)Danny167Bake(actors,prior,last,baked,scratch);
                                continue;
                            }
                            bool pan=shot==Blur129Shot.Houses;
                            Blur129Check(gfx15Blur.active==(level!=0&&!pan),
                                $"{label} intensity={gfx15Blur.intensity.value:F4}");
                            float ms=Gfx15At(gfx15Gpu,.5f);
                            if(gfx15Gpu.Count<3){
                                Debug.Log($"BLUR129 INFO {label} FrameTimingManager returned {gfx15Gpu.Count} fresh GPU times. {counters.Results()}");
                            }else{
                                Blur129Check(true,$"{label} GPU frame median={ms:F3} ms samples={gfx15Gpu.Count}");
                                if(level==0)offMs=ms;
                                else if(!pan&&!float.IsNaN(offMs))
                                    Debug.Log($"BLUR129 {label} estimated blur GPU cost (Full minus Off)={ms-offMs:F3} ms");
                            }
                            oldVP*=Matrix4x4.Translate(lens.transform.position-oldEye);
                            if(vehicle){
                                bool reset=shot==Blur129Shot.Teleport;
                                Blur129Pixel(label+" body",pose.MultiplyPoint3x4(up*.72f),oldVP,drive||reset,shell,pose,old);
                                if(drive)Blur129Pixel(label+" wheel",tire.MultiplyPoint3x4(up*(axle.x*.87f)),oldVP,false,wheel,tire,oldWheel);
                                else Blur129Pixel(label+" road",origin+right*2,oldVP,true);
                            }else if(pan)Blur129Pixel(label+" camera only",aim,oldVP,false);
                            else if(person){
                                Danny167Bake(actors,skins,poses,baked,scratch);
                                var hand=runner.right;
                                bool punch=shot==Blur129Shot.Punch;
                                var joint=punch?Vector3.Lerp(hand.wrist.position,hand.digits[2,0].position,.5f):runner.spine.position;
                                var targetPoint=joint+(lens.transform.position-joint).normalized*(punch?.035f:.13f);
                                float best=float.PositiveInfinity;
                                Vector3 point=default;
                                for(int i=0;i<skins.Length;i++)
                                    skins[i]?.Danny167Aim(poses[i],targetPoint,ref best,ref point);
                                if(float.IsInfinity(best)){Blur129Check(false,label+" no drawn skin");continue;}
                                Blur129Pixel(label,point,oldVP,false,skins:skins,prior:prior,poses:poses,last:last,
                                    wrist:punch?hand.wrist:null);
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
                RenderPipelineManager.beginCameraRendering-=Blur130Capture;
                blur129Capture=false;blur130Pass=null;
                target?.Release();
                if(blur129Vectors){blur129Vectors.Release();Destroy(blur129Vectors);}
                blur129Vectors=null;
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
