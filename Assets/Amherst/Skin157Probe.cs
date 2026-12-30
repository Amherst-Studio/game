#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using System.Collections.Generic;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine;
using UnityEngine.Rendering;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool skin157Passed;
        bool heads160Audit,heads160Missing,heads160Passed;
        int heads160Baked,still163Dressed,still163Split;
        bool still163Reported;

        bool Still163OnScreen(Vector3 head){
            var v=lens.WorldToViewportPoint(head);
            return v.z>=lens.nearClipPlane&&v.z<=lens.farClipPlane&&v.x>=0&&v.x<=1&&v.y>=0&&v.y<=1;
        }

        void Still163Baked(Folk f,int frame,Vector3 head,bool dressed,bool split,Mesh body,Mesh face,bool drawn){
            if(!Still163OnScreen(head))return;
            heads160Baked++;
            if(split)still163Split++;
            else if(dressed)still163Dressed++;
            if(!drawn)Still163Miss(f,split?"split":dressed?"dressed":"baked",head,body,face,frame);
        }

        void Still163Miss(Folk f,string kind,Vector3 head,Mesh body,Mesh face,int pose=-1){
            heads160Missing=true;
            if(still163Reported)return;
            still163Reported=true;
            string Describe(Mesh m)=>m?$"{m.name} ({m.vertexCount} vertices, {m.subMeshCount} submeshes)":"none";
            Debug.Log($"heads160 missing person {f.id} rig {f.rig} kind {kind} pose {pose} distance {Vector3.Distance(head,lens.transform.position):F2} m body {Describe(body)} head {Describe(face)}");
        }

        IEnumerator Heads160Probe(){
            double limit=Time.realtimeSinceStartupAsDouble+120;
            while((!ready||!folkReady)&&Time.realtimeSinceStartupAsDouble<limit)yield return null;
            Require(ready&&folkReady&&!Valley.Headless,"heads160 needs a rendered crowd");
            Talk16ProbeTakeControl();
            testing=true;
            Valley.RequestHour(14,true);
            var center=new Vector2(-389.5f,1575);
            Talk16ProbeStand(center,0);
            var end=new WaitForEndOfFrame();
            int frames=0,missing=0,near=0,baked=0,minimum=int.MaxValue;
            still163Reported=false;
            still163Dressed=still163Split=0;
            try{
                var eye=data.World(center,1.7f+town.WalkLift(center));
                HoldCamera(eye,eye+Vector3.forward,78);
                limit=Time.realtimeSinceStartupAsDouble+45;
                while((folkAlive<40||town.Queued>0)&&Time.realtimeSinceStartupAsDouble<limit)yield return null;
                Require(folkAlive>=40,"heads160 fewer than 40 townspeople");
                double start=Time.timeAsDouble;
                heads160Audit=true;
                do{
                    heads160Missing=false;heads160Baked=0;
                    var turn=Quaternion.Euler(3,(float)(Time.timeAsDouble-start)*18,0);
                    HoldCamera(eye,eye+turn*Vector3.forward,78);
                    yield return end;
                    minimum=Mathf.Min(minimum,folkAlive);
                    for(int i=0;i<folkPool.Length;i++){
                        int slot=folkPoolUser[i];
                        if(slot<0)continue;
                        var f=folks[slot];
                        var rig=folkPool[i];
                        // Hidden drivers belong to figures23, outside the pedestrian pool.
                        if(!f.alive||f.near!=i||!Still163OnScreen(rig.head.position))continue;
                        near++;
                        var skin=rig.person.skin;
                        var mesh=skin?skin.sharedMesh:null;
                        var material=skin?skin.sharedMaterial:null;
                        if(!skin||!skin.enabled||skin.forceRenderingOff||!skin.gameObject.activeInHierarchy||
                            skin.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly||
                            !mesh||mesh.vertexCount==0||mesh.subMeshCount==0||mesh.GetIndexCount(0)==0||
                            !material||!material.shader||!material.shader.isSupported||
                            skin.bounds.SqrDistance(rig.head.position)>.04f){
                            var mid=rig.person.mid;
                            Still163Miss(f,"near",rig.head.position,mid&&mid.enabled?mid.sharedMesh:mesh,mesh);
                        }
                    }
                    baked+=heads160Baked;
                    if(heads160Missing&&missing++==0){
                        string folder=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
                        if(string.IsNullOrWhiteSpace(folder))folder=TestFolder;
                        Directory.CreateDirectory(folder);
                        Course18Save(folder,"heads160-missing");
                    }
                    frames++;
                }while(Time.timeAsDouble-start<20);
                Debug.Log($"heads160 20 s minimum crowd {minimum}, near {near}, baked {baked}, missing frames {missing}/{frames}, plain {baked-still163Dressed-still163Split}, dressed {still163Dressed}, split {still163Split}");
                Require(minimum>=40&&near>0&&baked>0&&missing==0,"heads160 crowd coverage or missing head");
                heads160Audit=false;
                bool clean=true;
                var logged=new int[4];
                foreach(int aa in new[]{1,3}){
                    yield return Smear180Walk(center,aa,logged);
                    clean&=smear180Clean;
                }
                Require(clean,"smear180 missing coverage or motion over 2 px");
                heads160Passed=true;
                Debug.Log("PROBE PASS heads160");
            }finally{heads160Audit=false;ReleaseCamera();}
        }

        bool smear180Walking,smear180Clean;
        // The raster ray includes TAA jitter. Velocity uses the two unjittered cameras.
        sealed class Smear203Depth : ScriptableRenderPass
        {
            internal RTHandle target;
            internal int stamp=-1;
            internal Matrix4x4 raster,projection,view;
            internal Smear203Depth(){
                renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }
            public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame){
                var source=frame.Get<UniversalResourceData>().motionVectorDepth;
                if(!source.IsValid())return;
                var camera=frame.Get<UniversalCameraData>();
                raster=camera.GetProjectionMatrix();
                projection=camera.camera.nonJitteredProjectionMatrix;
                view=camera.GetViewMatrix();
                graph.AddBlitPass(source,graph.ImportTexture(target),Vector2.one,Vector2.zero,
                    passName:"SMEAR203 sample depth");
                stamp=Time.frameCount;
            }
        }

        // Baked poses share vertex order. Keep only the submitted submesh's triangles.
        sealed class Smear203Geometry
        {
            internal readonly int[] indices;
            internal readonly Vector3[] points;
            internal Smear203Geometry(Mesh mesh,int sub){
                if(mesh.isReadable){
                    indices=sub<0?mesh.triangles:mesh.GetTriangles(sub);
                    points=mesh.vertices;
                    return;
                }
                int stream=mesh.GetVertexAttributeStream(VertexAttribute.Position);
                if(mesh.GetVertexAttributeFormat(VertexAttribute.Position)!=VertexAttributeFormat.Float32)
                    throw new InvalidOperationException("SMEAR203 position format "+mesh.name);
                using var vb=mesh.GetVertexBuffer(stream);
                using var ib=mesh.GetIndexBuffer();
                var v=AsyncGPUReadback.Request(vb);
                var t=AsyncGPUReadback.Request(ib);
                v.WaitForCompletion();t.WaitForCompletion();
                if(v.hasError||t.hasError)throw new InvalidOperationException("SMEAR203 mesh readback "+mesh.name);
                int stride=mesh.GetVertexBufferStride(stream)/4;
                int offset=mesh.GetVertexAttributeOffset(VertexAttribute.Position)/4;
                var data=v.GetData<float>();
                points=new Vector3[mesh.vertexCount];
                for(int i=0;i<points.Length;i++,offset+=stride)
                    points[i]=new Vector3(data[offset],data[offset+1],data[offset+2]);
                int start=(int)mesh.GetIndexStart(sub),baseVertex=(int)mesh.GetBaseVertex(sub);
                indices=new int[mesh.GetIndexCount(sub)];
                if(mesh.indexFormat==IndexFormat.UInt32){
                    var ids=t.GetData<int>();
                    for(int i=0;i<indices.Length;i++)indices[i]=baseVertex+ids[start+i];
                }else{
                    var ids=t.GetData<ushort>();
                    for(int i=0;i<indices.Length;i++)indices[i]=baseVertex+ids[start+i];
                }
            }
        }

        sealed class Smear203Part
        {
            internal Renderer view;
            internal Mesh mesh;
            internal int stamp=-2,owner,sub;
            internal bool first,changed;
            internal MotionVectorGenerationMode mode;
            internal Matrix4x4 pose,last,submittedPrevious;
            internal Smear203Geometry geometry,prior;
            internal Blur129Surface skin,previous;
            internal void Hit(Ray ray,ref float depth,ref Vector3 old){
                if(skin!=null){
                    skin.Hit(ray,pose,last,ref depth,ref old,first?null:previous);
                    return;
                }
                var inverse=pose.inverse;
                var origin=inverse.MultiplyVector(ray.origin-pose.GetPosition());
                var dir=inverse.MultiplyVector(ray.direction);
                var ids=geometry.indices;
                var points=geometry.points;
                var before=first?points:prior.points;
                float epsilon=1e-10f*Mathf.Abs(inverse.determinant);
                for(int n=0;n+2<ids.Length;n+=3){
                    int a=ids[n],b=ids[n+1],c=ids[n+2];
                    var e=points[b]-points[a];var f=points[c]-points[a];
                    var p=Vector3.Cross(dir,f);
                    float det=Vector3.Dot(e,p);
                    if(Mathf.Abs(det)<=epsilon)continue;
                    var s=origin-points[a];
                    float u=Vector3.Dot(s,p)/det;
                    if(u<0||u>1)continue;
                    var q=Vector3.Cross(s,e);
                    float v=Vector3.Dot(dir,q)/det;
                    if(v<0||u+v>1)continue;
                    float d=Vector3.Dot(f,q)/det;
                    if(d<0||d>=depth)continue;
                    depth=d;
                    old=last.GetPosition()-ray.origin+last.MultiplyVector(before[a]*(1-u-v)+before[b]*u+before[c]*v);
                }
            }
            internal string Describe(){
                var s=view as SkinnedMeshRenderer;
                return $"owner={owner} renderer={(view?view.name:"instanced")} mesh={mesh.name} sub={sub} mode={mode}"+
                    $" isVisible={(view?view.isVisible.ToString():"n/a")} first={first} poseChange={changed}"+
                    (s?$" skinnedMV={s.skinnedMotionVectors} offscreen={s.updateWhenOffscreen} recalc={s.forceMatrixRecalculationPerRender}":"");
            }
        }

        sealed class Smear203Scene
        {
            readonly Dictionary<(Mesh,int),Smear203Geometry> cache=new();
            readonly Dictionary<(Folk,int),Smear203Part> instances=new();
            readonly Dictionary<Renderer,Smear203Part> renderers=new();
            readonly List<Vector3> scratch=new(65536);
            readonly List<Renderer> views=new(32);
            readonly List<Smear203Part> parts=new(128);
            internal readonly Mesh baked=new Mesh();
            Smear203Geometry Geometry(Mesh mesh,int sub){
                if(!cache.TryGetValue((mesh,sub),out var g))cache[(mesh,sub)]=g=new Smear203Geometry(mesh,sub);
                return g;
            }
            internal void Draw(Folk f,int index,Mesh mesh,int sub,Neighborhood.Car10Pose pose,MotionVectorGenerationMode mode){
                if(!instances.TryGetValue((f,index),out var p)){
                    instances[(f,index)]=p=new Smear203Part();parts.Add(p);
                }
                p.first=f.smear203First||p.stamp!=Time.frameCount-1||p.owner!=f.id||p.sub!=sub||
                    p.mesh.vertexCount!=mesh.vertexCount||Blur129.cut;
                p.changed=!p.first&&p.mesh!=mesh;
                p.owner=f.id;p.stamp=Time.frameCount;p.sub=sub;p.mesh=mesh;p.mode=mode;
                p.last=p.pose;p.pose=pose.objectToWorld;
                p.submittedPrevious=pose.prevObjectToWorld;
                p.prior=p.geometry;
            }
            internal void Wear(int owner,MeshRenderer view){
                Track(owner,view,false);
            }
            void Track(int owner,Renderer view,bool restart){
                var skin=view as SkinnedMeshRenderer;
                Mesh mesh=skin?skin.sharedMesh:view.TryGetComponent<MeshFilter>(out var filter)?filter.sharedMesh:null;
                if(!mesh||view.forceRenderingOff||view.shadowCastingMode==ShadowCastingMode.ShadowsOnly)return;
                if(!renderers.TryGetValue(view,out var p)){
                    renderers[view]=p=new Smear203Part{view=view};parts.Add(p);
                }
                p.first=restart||Blur129.cut||p.stamp!=Time.frameCount-1||p.owner!=owner||p.mesh!=mesh;
                p.stamp=Time.frameCount;p.owner=owner;p.mesh=mesh;
                p.last=p.pose;p.pose=view.transform.localToWorldMatrix;
                if(!skin){p.prior=p.geometry;return;}
                (p.previous,p.skin)=(p.skin,p.previous);
                skin.BakeMesh(baked,false);
                if(p.skin==null||p.skin.danny167Source!=mesh)p.skin=new Blur129Surface(baked,mesh);
                p.skin.Danny167Pose(baked,scratch);
            }
            internal void Rig(Folk f,CastRig rig){
                rig.body.GetComponentsInChildren(false,views);
                bool restart=rig.body.TryGetComponent<Blur129>(out var history)&&history.smear203First;
                foreach(var r in views)if(r.enabled&&(r is SkinnedMeshRenderer||r is MeshRenderer))Track(f.id,r,restart);
            }
            internal void Finish(){
                foreach(var p in parts)if(p.stamp==Time.frameCount){
                    if(p.view)p.mode=p.view.motionVectorGenerationMode;
                    if(p.skin==null)p.geometry=Geometry(p.mesh,p.sub);
                }
            }
            internal Smear203Part Hit(Ray ray,out float depth,out Vector3 old){
                Smear203Part hit=null;
                depth=float.PositiveInfinity;old=default;
                foreach(var p in parts){
                    if(p.stamp!=Time.frameCount)continue;
                    if(p.view){
                        if(!p.view.bounds.IntersectRay(ray))continue;
                    }else{
                        var inv=p.pose.inverse;
                        var localRay=new Ray(inv.MultiplyVector(ray.origin-p.pose.GetPosition()),inv.MultiplyVector(ray.direction));
                        if(!p.mesh.bounds.IntersectRay(localRay))continue;
                    }
                    float limit=depth;
                    p.Hit(ray,ref depth,ref old);
                    if(depth<limit)hit=p;
                }
                return hit;
            }
        }
        Smear203Scene smear203Scene;

        struct Smear180Pose
        {
            internal Vector3 head,chest;
            internal int path;
        }

        Smear180Pose Smear180Bones(Folk f){
            if(f.near>=0){
                var rig=folkPool[f.near];
                var face=rig.person.skin.sharedMesh;
                return new Smear180Pose{path=face.blendShapeCount>0?1:0,
                    head=rig.head.position+Vector3.up*.045f,chest=rig.spine.position+Vector3.up*.12f};
            }
            int frame=f.poseFrame71;
            var pose=f.gfx15Was;
            return new Smear180Pose{path=(f.blur129Tier%8)>=4?2:3,
                head=pose.MultiplyPoint3x4(wearHead[f.rig,frame])+Vector3.up*.045f,
                chest=pose.MultiplyPoint3x4(wearChest[f.rig,frame])+Vector3.up*.12f};
        }

        IEnumerator Smear180Walk(Vector2 center,int aa,int[] logged){
            const int width=960,height=540,hz=60,count=12,extras=7;
            int savedAA=gfx15.aa,savedMode=gfx15.mode;
            var timing=Time.captureDeltaTime;
            var previous=lens.targetTexture;
            var audit=auditTarget;
            var end=new WaitForEndOfFrame();
            var names=new[]{"rig","shape","split","whole"};
            var frames=new int[4];var wrong=new int[4];var coverage=new int[count];
            var was=new Smear180Pose[count];
            var depths=new RenderTexture(width,height,0,RenderTextureFormat.RFloat);
            var capture=new Smear203Depth();
            void Depth(ScriptableRenderContext context,Camera camera){
                if(camera==lens)lensData.scriptableRenderer.EnqueuePass(capture);
            }
            int lastFrame=-1,poseResiduals=0,covered=0;
            Matrix4x4 lastProjection=default,lastView=default;
            Vector3 lastEye=default;
            var vectors=new RenderTexture(width,height,0,RenderTextureFormat.RGHalf);
            var photo=new Texture2D(width,height,TextureFormat.RGBA32,false);
            RenderTexture picture=null;
            RTHandle target=null;
            smear180Clean=false;
            try{
                gfx15.mode=0;gfx15.aa=aa;Gfx15Upscale();
                Time.captureFramerate=hz;
                lens.targetTexture=auditTarget=picture=TestPicture(width,height);
                Require(vectors.Create()&&depths.Create(),"smear180 motion and depth targets");
                capture.target=RTHandles.Alloc(depths);
                RenderPipelineManager.beginCameraRendering+=Depth;
                smear203Scene=new Smear203Scene();
                if(streetKit!=null)streetKit.smear203Wear=smear203Scene.Wear;
                target=RTHandles.Alloc(vectors);
                blur130Pass=new Blur130VectorPass(this,target);
                blur130Missing=null;blur129Capture=true;
                RenderPipelineManager.beginCameraRendering+=Blur130Capture;
                // Keep street furniture and the player out of the sampled rays.
                float floor=data.Height(center)+12;
                var eye=new Vector3(center.x,floor+1.48f,-center.y);
                HoldCamera(eye,eye+Vector3.forward,50);
                smear180Walking=true;
                FolkClear();
                for(int i=0;i<count;i++){
                    var f=Model105(extras+i,center,Mathf.PI*.5f,i%4==3?Cut104.Original:
                        i%4==2?Cut104.Knit:Cut104.Denim);
                    f.rig=i%FolkLooks.Rigs;f.state=FolkState.Walking;f.act=Doing.None;
                    f.life21First=0;
                    if(i%4==3){f.wear=1<<(int)StreetKit.Item.Beanie;f.coat=0;}
                    f.pace=1;f.speed=(1.5f+2.5f*i/(count-1))*.56f;
                    f.vel=Vector2.right*f.speed;
                }
                float worst=-1;
                int worstFrame=0,worstWalker=0,worstPath=0,missing=0;
                Vector2 worstHead=default,worstChest=default,worstH=default,worstC=default;
                var size=new Vector2(width,height);
                Vector2 Pixel(Vector3 p)=>Vector2.Scale(size,new Vector2(p.x+1,p.y+1)*.5f);
                for(int step=-30;step<hz*10;step++){
                    // Earlier slots enter and leave, displacing walkers from the seven full rigs.
                    int live=(step+30)/45%2==0?0:extras;
                    for(int j=0;j<extras;j++){
                        if(j>=live){if(folks[j].alive)FolkRemove(j);continue;}
                        if(folks[j].alive)continue;
                        var p=center+new Vector2((j-3)*.7f,-6);
                        var extra=Model105(j,p,Mathf.PI,Cut104.Denim);
                        extra.rig=j%FolkLooks.Rigs;extra.life21First=20;extra.lift=floor-data.Height(p);
                        extra.wear=1<<(int)StreetKit.Item.Beanie;extra.coat=0;
                    }
                    for(int i=0;i<count;i++){
                        var f=folks[extras+i];
                        float z=1.5f+2.5f*i/(count-1);
                        float t=step/(float)hz-(.6f+.8f*i);
                        f.map=center+new Vector2(f.speed*t,-z);
                        f.lift=floor-data.Height(f.map);
                        f.phase=Mathf.Repeat(f.phase+f.speed/(hz*Folk9Stride(f)),1);
                    }
                    yield return end;
                    if(step<0&&step!=-1)continue;
                    Require(blur129Copied==Time.frameCount,blur130Missing??"smear180 missing vectors");
                    Require(capture.stamp==Time.frameCount&&(step<0||Time.frameCount==lastFrame+1),
                        "smear203 missing depth or nonconsecutive renders");
                    var read=AsyncGPUReadback.Request(vectors,0,TextureFormat.RGFloat);
                    var depthRead=AsyncGPUReadback.Request(depths,0,TextureFormat.RFloat);
                    read.WaitForCompletion();depthRead.WaitForCompletion();
                    Require(!read.hasError&&!depthRead.hasError,"smear180 readback");
                    var zBuffer=depthRead.GetData<float>();
                    var view=capture.view;
                    var eyeNow=view.inverse.GetPosition();
                    var inverse=capture.raster.inverse;
                    var toWorld=view.inverse;
                    for(int i=0;i<extras+count;i++){
                        var walker=folks[i];
                        if(walker.alive&&walker.near>=0)smear203Scene.Rig(walker,folkPool[walker.near]);
                    }
                    smear203Scene.Finish();
                    var pixels=read.GetData<Vector2>();
                    int seen=0,bad=0;
                    for(int i=0;i<count;i++){
                        var f=folks[extras+i];
                        var old=was[i];
                        if(f.near<0&&f.gfx15Frame!=Time.frameCount){
                            if(step>=0&&Still163OnScreen(data.World(f.map,f.lift+1.6f)))missing++;
                            was[i].path=-1;continue;
                        }
                        var now=was[i]=Smear180Bones(f);
                        if(step<0)continue;
                        var h=Pixel(capture.raster.MultiplyPoint(view.MultiplyPoint3x4(now.head)));
                        var c=Pixel(capture.raster.MultiplyPoint(view.MultiplyPoint3x4(now.chest)));
                        if(h.x<1||c.x<1||h.y<1||c.y<1||h.x>=width-1||c.x>=width-1||h.y>=height-1||c.y>=height-1)continue;
                        int bit=1<<now.path;
                        seen|=bit;coverage[i]++;
                        bool poseResidual=false;
                        float Sample(Vector2 point,out Vector2 actual,out Vector2 expected,out Smear203Part part,
                            out float measuredZ,out float surfaceZ){
                            int x=(int)point.x,y=(int)point.y,index=y*width+x;
                            actual=Vector2.Scale(size,pixels[index]);
                            float z=zBuffer[index];
                            if(SystemInfo.usesReversedZBuffer)z=1-z;
                            measuredZ=1/((1-z)/lens.nearClipPlane+z/lens.farClipPlane);
                            var local=inverse.MultiplyPoint(new Vector3(2*(x+.5f)/width-1,2*(y+.5f)/height-1,0));
                            var ray=new Ray(eyeNow,toWorld.MultiplyVector(local));
                            part=smear203Scene.Hit(ray,out float distance,out var prior);
                            surfaceZ=-view.MultiplyVector(ray.direction).z*distance;
                            expected=default;
                            // A miss is a coverage failure, never a zero-motion pass.
                            if(part==null)return float.PositiveInfinity;
                            var relative=ray.direction*distance;
                            if(part.first)prior=relative;
                            expected=Pixel(capture.projection.MultiplyPoint(view.MultiplyVector(relative)))-
                                Pixel(lastProjection.MultiplyPoint(lastView.MultiplyVector(prior+(eyeNow-lastEye))));
                            float residual=(actual-expected).magnitude;
                            // Something in front that moves only with the camera: the roof's parapet, not a person.
                            if(float.IsFinite(measuredZ)&&measuredZ<surfaceZ-.01f){
                                var front=relative*(measuredZ/surfaceZ);
                                var still=Pixel(capture.projection.MultiplyPoint(view.MultiplyVector(front)))-
                                    Pixel(lastProjection.MultiplyPoint(lastView.MultiplyVector(front+(eyeNow-lastEye))));
                                if((actual-still).magnitude<.05f){covered++;return 0;}
                            }
                            // A depth mismatch leaves the writer unknown. Keep the failure in the totals.
                            if(!float.IsFinite(measuredZ)||Mathf.Abs(measuredZ-surfaceZ)>.01f)return float.PositiveInfinity;
                            if(residual>2&&now.path==3&&part.owner==f.id&&part.changed){
                                var localHit=part.pose.inverse.MultiplyVector(relative+(eyeNow-part.pose.GetPosition()));
                                var rigid=part.submittedPrevious.MultiplyVector(localHit)+(part.submittedPrevious.GetPosition()-lastEye);
                                var rootOnly=Pixel(capture.projection.MultiplyPoint(view.MultiplyVector(relative)))-
                                    Pixel(lastProjection.MultiplyPoint(lastView.MultiplyVector(rigid)));
                                poseResidual|=(actual-rootOnly).magnitude<=2;
                            }
                            return residual;
                        }
                        float he=Sample(h,out var head,out var eh,out var hp,out float hzRead,out float hzWant);
                        float ce=Sample(c,out var chest,out var ec,out var cp,out float czRead,out float czWant);
                        // A swinging arm and a turning head can both be correct at different velocities.
                        float error=Mathf.Max(he,ce);
                        if(!float.IsFinite(he)||!float.IsFinite(ce))error=float.PositiveInfinity;
                        if(error>2){
                            if(poseResidual)poseResiduals++;
                            if((bad&bit)==0&&logged[now.path]<12){
                                logged[now.path]++;
                                Debug.Log($"SMEAR203 aa={aa} frame={step} render={Time.frameCount} walker={i} id={f.id} path={names[now.path]} wholePoseResidual={poseResidual}"+
                                    $" boneStep={(now.head-old.head):F4}/{(now.chest-old.chest):F4}"+
                                    $" head={head:F2}/{eh:F2} depth={hzRead:F4}/{hzWant:F4} {hp?.Describe()??"no surface"}"+
                                    $" chest={chest:F2}/{ec:F2} depth={czRead:F4}/{czWant:F4} {cp?.Describe()??"no surface"}");
                            }
                            bad|=bit;
                        }
                        if(error<=worst)continue;
                        worst=error;worstFrame=step;worstWalker=i;worstPath=now.path;
                        worstHead=head;worstChest=chest;worstH=eh;worstC=ec;
                    }
                    lastFrame=Time.frameCount;lastEye=eyeNow;lastView=view;lastProjection=capture.projection;
                    if(worstFrame==step&&worst>=0)ReadPicture(picture,photo);
                    if(step>=0&&seen==0)missing++;
                    for(int k=0;k<4;k++){
                        if((seen&(1<<k))!=0)frames[k]++;
                        if((bad&(1<<k))!=0)wrong[k]++;
                    }
                }
                string dir=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
                if(string.IsNullOrWhiteSpace(dir))dir=TestFolder;
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir,$"smear180-aa{aa}-worst.png"),photo.EncodeToPNG());
                Debug.Log($"smear180 aa={aa} worst={worst:F2}px frame={worstFrame} walker={worstWalker} {names[worstPath]} head={worstHead:F2}/{worstH:F2} chest={worstChest:F2}/{worstC:F2}");
                Debug.Log($"smear180 aa={aa} missing samples {missing}, covered {covered}, whole pose residuals {poseResiduals}, coverage {string.Join(",",coverage)}");
                smear180Clean=missing==0;
                for(int k=0;k<4;k++){
                    Debug.Log($"smear180 aa={aa} {names[k]} wrong frames {wrong[k]}/{frames[k]}");
                    smear180Clean&=frames[k]>0&&wrong[k]==0;
                }
                foreach(int samples in coverage)smear180Clean&=samples>0;
            }finally{
                RenderPipelineManager.beginCameraRendering-=Blur130Capture;
                blur129Capture=false;blur130Pass=null;
                RenderPipelineManager.beginCameraRendering-=Depth;
                if(streetKit!=null)streetKit.smear203Wear=null;
                if(smear203Scene!=null)Destroy(smear203Scene.baked);
                smear203Scene=null;
                capture.target?.Release();depths.Release();Destroy(depths);
                target?.Release();vectors.Release();Destroy(vectors);Destroy(photo);
                lens.targetTexture=previous;auditTarget=audit;
                if(picture){picture.Release();Destroy(picture);}
                smear180Walking=false;Time.captureDeltaTime=timing;
                gfx15.aa=savedAA;gfx15.mode=savedMode;Gfx15Upscale();
            }
        }

        // Read the imported maps through the GPU. Compression and streaming affect the samples.
        static Color Skin157Sample(Material m,string slot,float u,float v){
            var map=m.GetTexture(slot);
            if(!map)return Color.white;
            var old=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(1,1,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
            var read=new Texture2D(1,1,TextureFormat.RGBAHalf,false,true);
            try{
                Graphics.Blit(map,rt,Vector2.zero,new Vector2(u,v));
                RenderTexture.active=rt;
                read.ReadPixels(new Rect(0,0,1,1),0,0,false);
                return read.GetPixel(0,0);
            }finally{RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Destroy(read);}
        }

        void Skin157Report(CastRig rig){
            var parts=rig.body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Material Find(string name){
                foreach(var part in parts)foreach(var mat in part.sharedMaterials)
                    if(mat&&mat.name.Equals(name,StringComparison.OrdinalIgnoreCase))return mat;
                throw new InvalidOperationException("skin157 missing "+name);
            }
            void Log(string label,Color c,float smooth){
                Debug.Log($"skin157 {label} linear albedo ({c.r:F4}, {c.g:F4}, {c.b:F4}) estimated frontal perceptual roughness {1-smooth:F3}");
            }
            var head=Find("head");
            void Skin(string label,float u,float v,float surface,float warmth){
                var c=Skin157Sample(head,"_BaseMap",u,v)*head.GetColor("_BaseColor").linear;
                float gloss=Skin157Sample(head,"_MaskMap",u,v).a*head.GetFloat("_Smoothness");
                Log(label,c*new Color(1+.115f*warmth,1-.035f*warmth,1-.043f*warmth),.3f*gloss+.7f*surface);
            }
            Skin("forehead",.5f,.764f,.54f,0);
            Skin("cheek",.645f,.53f,.36f,.32f);
            var eye=Find("headeyeL");
            var white=Skin157Sample(eye,"_BaseMap",.72f,.5f)*eye.GetColor("_BaseColor").linear;
            float L(Color c)=>Vector3.Dot(new Vector3(c.r,c.g,c.b),new Vector3(.2126f,.7152f,.0722f));
            Log("eye white",white*(1-.12f*Mathf.Clamp01(2*L(white))),.82f);
            var hair=Find("hair");
            var tone=hair.GetColor("_BaseColor").linear;
            var strand=Skin157Sample(hair,"_BaseMap",.5f,.76f);
            float grain=Mathf.Clamp(L(strand)/Mathf.Max(.0001f,tone.a),.35f,2);
            Log("hair",tone*Mathf.Lerp(1,grain,.58f),.29f+.15f*(grain-.35f)/1.65f);
            var coat=Find("coat");
            Log("cloth",Skin157Sample(coat,"_BaseMap",.5f,.5f)*coat.GetColor("_BaseColor").linear,
                Skin157Sample(coat,"_MetallicGlossMap",.5f,.5f).a*coat.GetFloat("_Smoothness"));
        }

        // Look past the subject to pavement, with room for the edges of the shot.
        bool Still163Street(Vector2 p,Vector2 front,float width){
            var behind=new Vector3(-front.x,0,front.y);
            var face=data.World(p,1.65f+town.WalkLift(p));
            var edge=Vector3.Cross(Vector3.up,behind)*width;
            for(int meters=12;meters>=6;meters-=2){
                if(!FolkOnRoad(p-front*meters))continue;
                var far=face+behind*meters;
                return ClearTalk32(face,far)&&ClearTalk32(face-edge,far-edge)&&ClearTalk32(face+edge,far+edge);
            }
            return false;
        }

        // Cast up and out through the shirt. Rays through the opening see exposed neck.
        int Collar175Check(CastRig actor,Mesh scratch,string label,bool dressed){
            Vector3[] Bake(SkinnedMeshRenderer part){
                part.BakeMesh(scratch);
                var p=scratch.vertices;
                var matrix=part.transform.localToWorldMatrix;
                for(int i=0;i<p.Length;i++)p[i]=matrix.MultiplyPoint3x4(p[i]);
                return p;
            }
            var skin=actor.person.skin;
            var body=Bake(skin);
            var uv=skin.sharedMesh.uv;
            var cloth=dressed?Bake(actor.person.mid):body;
            var faces=dressed?actor.person.mid.sharedMesh.GetTriangles(0):skin.sharedMesh.triangles;
            var center=(actor.left.upper.position+actor.right.upper.position)*.5f;
            var up=actor.body.up;
            int samples=0,outside=0;
            float worst=0;
            for(int i=0;i<body.Length;i++){
                if(uv[i].x>=.5f||uv[i].y<=.5f)continue;
                var delta=body[i]-center;
                var radial=Vector3.ProjectOnPlane(delta,up);
                if(radial.sqrMagnitude>.14f*.14f||Mathf.Abs(Vector3.Dot(delta,up))>.12f)continue;
                var ray=(radial+up*.085f).normalized;
                float distance=float.NegativeInfinity,penetration=0;
                for(int j=0;j<faces.Length;j+=3){
                    int id=faces[j];
                    if(!dressed&&(uv[id].x<.5f||uv[id].y<.5f))continue;
                    var a=cloth[id];
                    if((a-center).sqrMagnitude>.25f*.25f)continue;
                    var e=cloth[faces[j+1]]-a;
                    var f=cloth[faces[j+2]]-a;
                    var normal=Vector3.Cross(e,f);
                    float det=Vector3.Dot(ray,normal);
                    if(det<=1e-9f)continue;
                    var cross=Vector3.Cross(body[i]-a,ray);
                    float x=-Vector3.Dot(cross,f),y=Vector3.Dot(cross,e);
                    if(x<0||y<0||x+y>det)continue;
                    float t=Vector3.Dot(a-body[i],normal)/det;
                    if(t<=distance)continue;
                    distance=t;
                    penetration=-t*det/normal.magnitude;
                }
                if(float.IsNegativeInfinity(distance))continue;
                samples++;
                worst=Mathf.Max(worst,penetration);
                if(penetration>.002f)outside++;
            }
            Debug.Log($"collar175 {label} outside over 2 mm {outside}/{samples}, worst {1000*worst:F2} mm");
            Require(samples>0,"collar175 no covered neck vertices "+label);
            return outside;
        }

        bool smear189Passed;
        int smear189Failures;

        IEnumerator Smear189Walker(Vector2 center){
            var end=new WaitForEndOfFrame();
            var timing=Time.captureDeltaTime;
            try{
                Time.captureFramerate=60;
                smear180Walking=true;
                FolkClear();
                float floor=data.Height(center)+12;
                var eye=new Vector3(center.x,floor+1.48f,-center.y);
                HoldCamera(eye,eye+Vector3.forward,50);CutHistory();
                var mark=center+Vector2.down*2;
                var f=Model105(0,mark,Mathf.PI*.72f,Cut104.Original);
                f.rig=3;f.state=FolkState.Walking;f.act=Doing.None;
                f.pace=1;f.speed=1.12f;f.vel=Vector2.right*f.speed;
                f.lift=floor-data.Height(mark);
                // Keep the same walker in the close expression set while the shapes upload.
                double until=Time.realtimeSinceStartupAsDouble+12;
                while((f.near<0||!Face127Ready(folkPool[f.near]))&&Time.realtimeSinceStartupAsDouble<until)
                    yield return end;
                Require(f.near>=0&&Face127Ready(folkPool[f.near]),"smear189 missing shaped walker");
                var rig=folkPool[f.near];
                void Walk(int step){
                    f.map=mark+Vector2.right*(step*f.speed/60);
                    f.lift=floor-data.Height(f.map);
                    f.phase=Mathf.Repeat(f.phase+f.speed/(60*Folk9Stride(f)),1);
                }
                // Restart each take at the same distance, well before the sampled frames.
                yield return Smear189Measure(rig,"walker",Walk);
            }finally{smear180Walking=false;Time.captureDeltaTime=timing;FolkClear();}
        }

        sealed class Smear189Part
        {
            internal readonly Renderer view;
            internal readonly SkinnedMeshRenderer skin;
            internal readonly bool off,live;
            internal readonly int layer;
            internal readonly string name;
            internal Blur129Surface now,prior;
            internal Matrix4x4 pose,last;
            internal Smear189Part(Renderer r,int index){
                view=r;skin=r as SkinnedMeshRenderer;
                name=r.name+"#"+index;
                off=r.forceRenderingOff;layer=r.gameObject.layer;
                var mesh=skin?skin.sharedMesh:r.TryGetComponent<MeshFilter>(out var filter)?filter.sharedMesh:null;
                live=mesh&&r.enabled&&!off&&r.gameObject.activeInHierarchy&&r.shadowCastingMode!=ShadowCastingMode.ShadowsOnly;
                if(live&&!skin)now=prior=new Blur129Surface(mesh);
                var line=new System.Text.StringBuilder($"SMEAR189 {name} mesh={(mesh?mesh.name:"none")}");
                if(mesh){
                    line.Append($" vertices={mesh.vertexCount} shapes={mesh.blendShapeCount}");
                    for(int i=0;i<mesh.blendShapeCount;i++)line.Append(" "+mesh.GetBlendShapeName(i));
                    foreach(var a in mesh.GetVertexAttributes())
                        line.Append($" {a.attribute.ToString().ToUpperInvariant()}:{a.format}x{a.dimension}@stream{a.stream}");
                }
                line.Append($" root={(skin&&skin.rootBone?skin.rootBone.name:"none")} mode={r.motionVectorGenerationMode}"+
                    $" skinnedMV={skin&&skin.skinnedMotionVectors} updateOffscreen={skin&&skin.updateWhenOffscreen}"+
                    $" visible={r.isVisible} enabled={r.enabled} active={r.gameObject.activeInHierarchy} off={off} block={r.HasPropertyBlock()}");
                var tag=new ShaderTagId("LightMode");
                foreach(var m in r.sharedMaterials){
                    if(!m||!m.shader){line.Append(" shader=none");continue;}
                    bool pass=false;
                    for(int p=0;p<m.passCount;p++)pass|=m.shader.FindPassTagValue(p,tag).name=="MotionVectors";
                    line.Append($" shader={m.shader.name} MotionVectors={pass} enabled={m.GetShaderPassEnabled("MotionVectors")}");
                }
                Debug.Log(line.ToString());
            }
            internal void Sample(Mesh baked,System.Collections.Generic.List<Vector3> scratch){
                last=pose;pose=view.transform.localToWorldMatrix;
                if(!skin)return;
                (prior,now)=(now,prior);
                skin.BakeMesh(baked,false);
                if(now==null||now.danny167Source!=skin.sharedMesh)now=new Blur129Surface(baked,skin.sharedMesh);
                now.Danny167Pose(baked,scratch);
            }
        }

        IEnumerator Smear189Measure(CastRig actor,string label,Action<int> walk){
            var end=new WaitForEndOfFrame();
            var eye=shotEye;var rotation=shotRotation;float fov=shotFov;
            var mask=lens.cullingMask;
            float scale=gfx15Asset?gfx15Asset.renderScale:1;
            int width=(int)(lens.pixelWidth*scale),height=(int)(lens.pixelHeight*scale);
            var size=new Vector2(width,height);
            var vectors=new RenderTexture(width,height,0,RenderTextureFormat.RGHalf);
            var baked=new Mesh();
            var scratch=new System.Collections.Generic.List<Vector3>();
            RTHandle target=null;
            var views=actor.body.GetComponentsInChildren<Renderer>(true);
            var parts=new Smear189Part[views.Length];
            var face=actor.person.skin;
            var saved=new MaterialPropertyBlock();
            face.GetPropertyBlock(saved);
            bool skinned=face.skinnedMotionVectors;
            var origin=lens.nonJitteredProjectionMatrix.MultiplyPoint(lens.worldToCameraMatrix.MultiplyPoint3x4(Vector3.zero));
            Debug.Log($"SMEAR189 {label} camera={eye:F3} at={actor.body.position:F3} screen={width}x{height} originPx={Pixel(origin):F2}");
            Vector2 Pixel(Vector3 ndc)=>Vector2.Scale(size,new Vector2(ndc.x+1,ndc.y+1)*.5f);
            for(int i=0;i<views.Length;i++)parts[i]=new Smear189Part(views[i],i);
            try{
                Require(vectors.Create(),"smear189 motion target");
                target=RTHandles.Alloc(vectors);
                blur130Pass=new Blur130VectorPass(this,target);
                blur130Missing=null;blur129Capture=true;
                RenderPipelineManager.beginCameraRendering+=Blur130Capture;
                // Exclude traffic and other walkers even in holes between strands.
                foreach(var part in parts)if(part.live)part.view.gameObject.layer=30;
                lens.cullingMask=1<<30;
                IEnumerator Take(Smear189Part only,string name,bool control=false){
                    foreach(var p in parts)if(p.live)p.view.forceRenderingOff=only!=null&&only!=p;
                    bool Draw(Smear189Part p)=>p.live&&(only==null||only==p);
                    bool wide=false;
                    float worst=-1,peak=0,expected=0;
                    Vector2 actual=default,want=default,where=default;
                    int samples=0,shaped=0;
                    for(int frame=-8;frame<6;frame++){
                        walk?.Invoke(frame);
                        yield return end;
                        if(frame< -1)continue;
                        foreach(var p in parts)if(Draw(p))p.Sample(baked,scratch);
                        if(frame<0)continue;
                        Require(blur129Copied==Time.frameCount,blur130Missing??"smear189 missing motion");
                        if(Face127Ready(actor))shaped++;
                        var projection=lens.nonJitteredProjectionMatrix;
                        var view=lens.worldToCameraMatrix;
                        Vector2 low=Vector2.one,high=-Vector2.one;
                        foreach(var p in parts)if(Draw(p))p.now.Smear189Box(projection*(view*p.pose),ref low,ref high);
                        var lo=Pixel(low);var hi=Pixel(high);
                        if(hi.x<=lo.x||hi.y<=lo.y){
                            // Shoes and trousers are outside the original portrait.
                            if(wide||walk!=null)break;
                            wide=true;
                            HoldCamera(eye,actor.pelvis.position,75);CutHistory();
                            frame=-9;continue;
                        }
                        int x=Mathf.Max(0,Mathf.FloorToInt(lo.x)-2),y=Mathf.Max(0,Mathf.FloorToInt(lo.y)-2);
                        int w=Mathf.Min(width,Mathf.CeilToInt(hi.x)+2)-x,h=Mathf.Min(height,Mathf.CeilToInt(hi.y)+2)-y;
                        var read=AsyncGPUReadback.Request(vectors,0,x,w,y,h,0,1,TextureFormat.RGFloat);
                        read.WaitForCompletion();
                        Require(!read.hasError,"smear189 motion readback");
                        var pixels=read.GetData<Vector2>();
                        float max=-1;
                        int index=0;
                        for(int i=0;i<pixels.Length;i++){
                            float sq=Vector2.Scale(size,pixels[i]).sqrMagnitude;
                            if(!float.IsFinite(sq)){max=float.PositiveInfinity;index=i;break;}
                            if(sq>max){max=sq;index=i;}
                        }
                        var measured=Vector2.Scale(size,pixels[index]);
                        var pixel=new Vector2(x+index%w+.5f,y+index/w+.5f);
                        // Compare the winning pixel with the same triangle in the preceding pose.
                        var local=projection.inverse.MultiplyPoint(new Vector3(2*pixel.x/width-1,2*pixel.y/height-1,0));
                        var ray=new Ray(lens.transform.position,lens.cameraToWorldMatrix.MultiplyVector(local));
                        var old=Vector3.zero;
                        float depth=float.PositiveInfinity;
                        foreach(var p in parts)if(Draw(p)&&p.now.danny167Source==p.prior.danny167Source)
                            p.now.Hit(ray,p.pose,p.last,ref depth,ref old,p.prior);
                        var predicted=Vector2.zero;
                        if(float.IsFinite(depth)){
                            predicted=pixel-Pixel(projection.MultiplyPoint(view.MultiplyVector(old)));
                        }else if(walk!=null){
                            predicted.x=width*.5f*projection.m00*1.12f/120;
                        }
                        float error=float.IsFinite(max)?(measured-predicted).magnitude:float.PositiveInfinity;
                        if(error>worst)worst=error;
                        if(samples++==0||max>peak*peak){
                            peak=Mathf.Sqrt(max);expected=predicted.magnitude;
                            actual=measured;want=predicted;where=pixel;
                        }
                    }
                    bool ok=samples==6&&worst<=2&&(walk==null||shaped==samples&&peak>2);
                    if(!ok&&!control)smear189Failures++;
                    Debug.Log($"SMEAR189 {name} peak={peak:F2} expected={expected:F2} scene={label} measured={actual:F2}"+
                        $" want={want:F2} pixel={where:F1} previous={where-actual:F1} maxError={worst:F2} samples={samples} shaped={shaped} mode={(only?.view??face).motionVectorGenerationMode}"+
                        $" {(control?"control":ok?"OK":"FAIL")}");
                    if(wide){HoldCamera(eye,eye+rotation*Vector3.forward,fov);CutHistory();}
                }
                foreach(var part in parts)if(part.live)yield return Take(part,part.name);
                var subject=Array.Find(parts,p=>p.view==face&&p.live);
                Require(subject!=null,"smear189 missing face renderer");
                // Change just one input at a time, then restore the shipping path for the verdict.
                var block=new MaterialPropertyBlock();
                if(face132Pores)block.SetTexture("_Face132Pores",face132Pores);
                block.SetFloat("_Smear189PoresReady",face132Pores?1:0);
                face.SetPropertyBlock(block);
                yield return Take(subject,subject.name+"-propertyBlock",true);
                face.SetPropertyBlock(saved.isEmpty?null:saved);
                face.skinnedMotionVectors=false;
                yield return Take(subject,subject.name+"-matrixOnly",true);
                face.skinnedMotionVectors=skinned;
                yield return Take(null,"all");
            }finally{
                face.skinnedMotionVectors=skinned;
                face.SetPropertyBlock(saved.isEmpty?null:saved);
                foreach(var p in parts)if(p.live){p.view.forceRenderingOff=p.off;p.view.gameObject.layer=p.layer;}
                lens.cullingMask=mask;
                HoldCamera(eye,eye+rotation*Vector3.forward,fov);
                RenderPipelineManager.beginCameraRendering-=Blur130Capture;
                blur129Capture=false;blur130Pass=null;
                target?.Release();vectors.Release();Destroy(vectors);Destroy(baked);
            }
        }

        IEnumerator Skin157Probe(bool smear189){
            double limit=Time.realtimeSinceStartupAsDouble+120;
            while((!ready||!folkReady)&&Time.realtimeSinceStartupAsDouble<limit)yield return null;
            Require(ready&&folkReady&&!Valley.Headless,"skin157 needs the rendered cast");
            Talk16ProbeTakeControl();
            testing=trafficNone=true;
            if(traveler!=0)ChooseTraveler(0);
            string dir=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrWhiteSpace(dir))dir=TestFolder;
            Directory.CreateDirectory(dir);
            var old=auditTarget;
            var previous=lens.targetTexture;
            var rt=TestPicture(1280,720);
            var photo=new Texture2D(1280,720,TextureFormat.RGBA32,false);
            var stage=new GameObject("Skin157 portraits");
            var end=new WaitForEndOfFrame();
            int shots=0;
            bool smear189Still=true;
            void Save(string name){
                File.WriteAllBytes(Path.Combine(dir,"skin157-"+name+".png"),photo.EncodeToPNG());
                shots++;
            }
            IEnumerator Settle(){
                int quiet=0;
                double until=Time.realtimeSinceStartupAsDouble+45;
                while(quiet<24&&Time.realtimeSinceStartupAsDouble<until){
                    yield return null;
                    quiet=town.Queued==0?quiet+1:0;
                }
                Require(quiet==24,"skin157 stream timeout");
            }
            IEnumerator Frame(Vector3 at,Vector3 aim,float fov){
                Require(ClearTalk32(aim,at),"skin157 obstructed portrait");
                HoldCamera(at,aim,fov);CutHistory();
                for(int i=0;i<14;i++)yield return end;
                Require(Vector3.Distance(lens.transform.position,at)<.05f,"skin157 camera moved");
                ReadPicture(rt,photo);
            }
            var center=new Vector2(-389.5f,1568);
            try{
                lens.targetTexture=auditTarget=rt;
                Valley.RequestHour(15,true);
                Talk16ProbeStand(center,0);
                yield return Settle();
                var sun=-RenderSettings.sun.transform.forward;
                var toward=Night148Map(sun).normalized;
                town.NearObstacles(center,70,slideWalls,slidePosts);
                bool Walk(Vector2 p)=>folkWalks.Kind(p)==FolkWalks.Walk&&!town.InBuilding(p)&&!town.Blocked(p,.42f);
                Vector3 Axis(Vector2 d)=>new Vector3(d.x,0,-d.y);
                bool Clear(Vector3 a,Vector3 b){
                    var edge=Vector3.Cross(Vector3.up,(b-a).normalized)*.23f;
                    return ClearTalk32(a,b)&&ClearTalk32(a-edge,b-edge)&&ClearTalk32(a+edge,b+edge);
                }
                bool Lane(Vector2 p,Vector2 d,bool group){
                    if(town.InBuilding(p+d*4)||!Still163Street(p,d,group?1.2f:.65f))return false;
                    var face=data.World(p,1.65f+town.WalkLift(p));
                    if(!Clear(face,face+Axis(d)*4.25f))return false;
                    if(!group)return true;
                    var side=new Vector2(-d.y,d.x)*.65f;
                    for(int sign=-1;sign<=1;sign+=2){
                        var mark=p+side*sign;
                        var at=face+Axis(side)*sign;
                        if(!Walk(mark)||!Clear(at,face+Axis(d)*2)||town.Guns27Built(at,sun,0,60)<60||
                            !ClearTalk32(at,at+(at-face-Axis(d)*2).normalized*7))return false;
                    }
                    return true;
                }
                (Vector2,Vector2) Site(bool shade){
                    for(int k=1;k<=48;k++)for(int j=0;j<48;j++){
                        var p=center+Direction(j*Mathf.PI/24)*k;
                        if(!Walk(p))continue;
                        var face=data.World(p,1.65f+town.WalkLift(p));
                        if((town.Guns27Built(face,sun,0,60)<60)!=shade)continue;
                        for(int a=0;a<=14;a++){
                            float offset=((a+1)/2)*(a%2==0?1:-1)*Mathf.PI/18;
                            var d=Direction(Heading(shade?-toward:toward)+offset);
                            if(Lane(p,d,!shade))return (p,d);
                        }
                    }
                    throw new InvalidOperationException("skin157 missing clear sidewalk, shade="+shade);
                }
                var (lit,front)=Site(false);
                var (shadow,back)=Site(true);
                if(smear189){
                    smear189Failures=0;
                    foreach(bool shaded in new[]{false,true}){
                        var look=shaded?back:front;
                        Talk16ProbeStand(shaded?shadow:lit,Heading(look));
                        yield return Settle();
                        var aim=Break61Mouth(activePerson,out _)+Vector3.up*.05f;
                        yield return Frame(aim+Axis(look)*1.6f,aim,19);
                        yield return Heads160Motion(shaded?"shade":"sun",peak=>{
                            if(!(peak<=2))smear189Failures++;
                        });
                        yield return Smear189Measure(activePerson,shaded?"shade":"sun",null);
                    }
                    yield return Smear189Walker(center);
                    smear189Passed=smear189Failures==0;
                    Debug.Log($"PROBE {(smear189Passed?"PASS":"FAIL")} smear189 failures={smear189Failures}");
                    yield break;
                }
                foreach(string label in new[]{"sun","shade","lamp"}){
                    var at=label=="shade"?shadow:lit;
                    var look=label=="shade"?back:front;
                    NightRig.Lamp pole=null;
                    if(label=="lamp"){
                        Valley.RequestHour(22.5f,true);
                        yield return Settle();
                        bool found=false;
                        float best=45*45;
                        foreach(var cell in nightRig.lamps)foreach(var candidate in cell.Value){
                            var basePoint=Night148Map(candidate.ground);
                            float range=(basePoint-center).sqrMagnitude;
                            if(range>=best||candidate.lit<=0)continue;
                            for(int a=0;a<36;a++){
                                var radial=Direction(a*Mathf.PI/18);
                                var mark=basePoint-radial*1.8f;
                                if(!Walk(mark))continue;
                                for(int b=-1;b<=1;b+=2){
                                    var dirLamp=Direction(Heading(radial)+b*.83f);
                                    if(!Lane(mark,dirLamp,false))continue;
                                    look=dirLamp;at=mark;pole=candidate;best=range;found=true;
                                    break;
                                }
                                if(pole==candidate)break;
                            }
                        }
                        Require(found,"skin157 no clear lamp sidewalk");
                    }
                    Talk16ProbeStand(at,Heading(look));
                    yield return Settle();
                    foreach(float distance in new[]{1.6f,4f}){
                        var aim=Break61Mouth(activePerson,out _)+Vector3.up*.05f;
                        var forward=Axis(look);
                        Require(Clear(aim,aim+forward*distance),"skin157 obstructed "+label);
                        yield return Frame(aim+forward*distance,aim,19);
                        if(pole!=null)Require(pole.lit>0,"skin157 lamp unlit");
                        Save(label+(distance<2?"-near":"-four"));
                        if(distance<2)yield return Heads160Motion(label,peak=>smear189Still&=peak<4);
                    }
                    if(label!="sun")continue;
                    Skin157Report(activePerson);
                    var side=new Vector2(-front.y,front.x);
                    Talk16ProbeStand(lit,Heading(side));
                    yield return Settle();
                    var crown=activePerson.head.position+Vector3.up*.092f;
                    yield return Frame(crown+Axis(front)*1.6f,crown,14);
                    Save("hair");
                    var axis=-Axis(front);
                    var camera=data.World(lit,1.65f+town.WalkLift(lit))-axis*2;
                    Talk16ProbeStand(lit+front*4,Heading(front));
                    yield return Settle();
                    Require(wardrobe105!=null&&folk9Prefabs.Length==9,"collar175 needs nine dressed rigs");
                    string[] names={"Grace","Jorge","Omari"};
                    for(int i=0;i<3;i++){
                        int index=Array.FindIndex(folk9Prefabs,p=>p.name==names[i]);
                        Require(index>=0,"skin157 missing "+names[i]);
                        var actor=new CastRig(folk9Prefabs[index],stage.transform,index);
                        actor.person.skin.sharedMesh=wardrobe105.full[index];
                        foreach(var part in actor.body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                            if(part.name.EndsWith("_hair",StringComparison.Ordinal))
                                part.sharedMaterial=wardrobe105.hair[index*folk9PerBody].sharedMaterial;
                        var ray=Quaternion.AngleAxis((i-1)*18,Vector3.up)*axis;
                        Require(Clear(camera+ray*2,camera),"skin157 blocked lineup");
                        actor.body.SetPositionAndRotation(camera+ray*2-Vector3.up*1.65f,Quaternion.LookRotation(-ray));
                        actor.body.gameObject.SetActive(true);
                        actor.idle.Apply(.2f);
                        actor.body.position+=camera+ray*2-(Break61Mouth(actor,out _)+Vector3.up*.05f);
                    }
                    yield return Frame(camera,camera+axis,30);
                    Save("town");
                    foreach(Transform child in stage.transform)child.gameObject.SetActive(false);
                    var sheet=new Texture2D(1440,1440,TextureFormat.RGBA32,false);
                    const int tile189=320;
                    int cuts189=1+(int)Cut104.Skirt;
                    var rear189=new Texture2D(cuts189*tile189,folk9Prefabs.Length*tile189,TextureFormat.RGBA32,false);
                    var scratch=new Mesh();
                    int failures=0;
                    try{
                        var w=wardrobe105;
                        for(int rig=0;rig<folk9Prefabs.Length;rig++){
                            var prefab=folk9Prefabs[rig];
                            var actor=new CastRig(prefab,stage.transform,rig);
                            actor.body.SetPositionAndRotation(camera+axis*2-Vector3.up*1.65f,Quaternion.LookRotation(-axis));
                            actor.body.gameObject.SetActive(true);
                            var skin=actor.person.skin;
                            var mid=actor.person.mid;
                            var hair=Array.Find(actor.body.GetComponentsInChildren<SkinnedMeshRenderer>(true),
                                r=>r.name.EndsWith("_hair",StringComparison.Ordinal));
                            Require(hair,"collar175 missing hair "+prefab.name);
                            hair.sharedMaterial=w.hair[rig*folk9PerBody].sharedMaterial;
                            int key=rig*folk9Looks;
                            skin.sharedMaterials=folkLooks.materials[key];
                            for(int k=0;k<=(int)Cut104.Skirt;k++){
                                var cut=(Cut104)k;
                                bool dress=Dressed105(cut);
                                string outfit=prefab.name+"-"+cut;
                                skin.sharedMesh=dress?w.face[rig]:w.full[rig];
                                mid.enabled=dress;
                                if(dress){
                                    mid.sharedMesh=w.close[rig,k];
                                    mid.sharedMaterials=w.sets[key,Finish105(cut)];
                                }
                                hair.sharedMesh=dress?w.cards[rig,cut==Cut104.Knit?1:cut==Cut104.Rain?2:0]:w.locks[rig];
                                actor.idle.Apply(.2f);
                                // Rows follow the cast. Columns follow Cut104, including hats and hoods.
                                actor.body.rotation=Quaternion.LookRotation(axis);
                                var scalp189=actor.head.position+Vector3.up*.08f;
                                yield return Frame(scalp189-axis*1.5f,scalp189,32);
                                actor.body.rotation=Quaternion.LookRotation(-axis);
                                var pixels189=photo.GetRawTextureData<Color32>();
                                var row189=rear189.GetRawTextureData<Color32>();
                                for(int y=0;y<tile189;y++)
                                    Unity.Collections.NativeArray<Color32>.Copy(pixels189,(200+y)*1280+480,row189,
                                        ((folk9Prefabs.Length-1-rig)*tile189+y)*rear189.width+k*tile189,tile189);
                                var aim=Break61Mouth(actor,out _)-Vector3.up*.015f;
                                for(int pose=0;pose<2;pose++){
                                    if(pose==1){
                                        actor.head.rotation=Quaternion.AngleAxis(60,Vector3.up)*actor.head.rotation;
                                        failures+=Collar175Check(actor,scratch,outfit+" turn60",dress);
                                        void Raise(BodySide side){
                                            var direction=(side.upper.position-actor.spine.position).normalized+Vector3.up;
                                            side.upper.rotation=Quaternion.FromToRotation(side.lower.position-side.upper.position,direction)*side.upper.rotation;
                                        }
                                        Raise(actor.left);Raise(actor.right);
                                    }
                                    failures+=Collar175Check(actor,scratch,outfit+(pose==0?" rest":" turn60 arms up"),dress);
                                    for(int view=0;view<2;view++){
                                        var direction=Quaternion.AngleAxis(45*view,Vector3.up)*-axis;
                                        yield return Frame(aim+direction*1.2f,aim,24);
                                        var src=photo.GetRawTextureData<Color32>();
                                        var dst=sheet.GetRawTextureData<Color32>();
                                        for(int row=0;row<720;row++)
                                            Unity.Collections.NativeArray<Color32>.Copy(src,row*1280+280,dst,
                                                ((1-pose)*720+row)*1440+view*720,720);
                                    }
                                }
                                File.WriteAllBytes(Path.Combine(dir,"collar175-"+outfit+".png"),sheet.EncodeToPNG());
                            }
                            actor.body.gameObject.SetActive(false);
                        }
                        File.WriteAllBytes(Path.Combine(dir,"skin157-rear189.png"),rear189.EncodeToPNG());
                    }finally{Destroy(rear189);Destroy(sheet);Destroy(scratch);}
                    Require(failures==0,$"collar175 {failures} vertices over 2 mm");
                    stage.SetActive(false);
                }
                Require(shots==8,"skin157 missing portrait");
                Require(smear189Still,"skin157 excessive standing face motion");
                skin157Passed=true;
                Debug.Log("PROBE PASS skin157 eight frames, rear189 and 108 collar175 sheets");
            }finally{
                ReleaseCamera();
                lens.targetTexture=previous;auditTarget=old;
                Destroy(stage);Destroy(photo);rt.Release();Destroy(rt);
            }
        }
    }
}
#endif
