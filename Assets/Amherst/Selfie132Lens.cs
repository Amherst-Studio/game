using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Amherst
{
    // Sample after the body, face and clothing have settled.
    [DefaultExecutionOrder(310)]
    public sealed class Selfie132Lens : MonoBehaviour
    {
        internal Homecoming owner;
        void LateUpdate(){if(owner)owner.Selfie132Late();}
        void OnDestroy(){owner?.Selfie132Clear();}
    }

    // These last-level meshes live only in the phone's render request.
    internal sealed class Selfie141Street
    {
        readonly (MeshFilter filter,MeshRenderer view)[] slots=new (MeshFilter,MeshRenderer)[128];
        readonly List<Material> coats=new(8);
        readonly GameObject root=new("Call street");
        internal readonly Plane[] planes=new Plane[6];
        internal Vector3 eye;
        int count,used;
        internal int Free=>count-used;


        internal void Grow(){
            int end=Math.Min(count+8,slots.Length);
            while(count<end){
                var go=new GameObject("Call detail");
                go.transform.SetParent(root.transform,false);
                var filter=go.AddComponent<MeshFilter>();
                var view=go.AddComponent<MeshRenderer>();
                view.shadowCastingMode=ShadowCastingMode.Off;
                view.lightProbeUsage=LightProbeUsage.Off;
                view.reflectionProbeUsage=ReflectionProbeUsage.Off;
                view.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
                view.enabled=false;
                slots[count++]=(filter,view);
            }
        }
        internal void Begin(Camera cam){
            eye=cam.transform.position;
            GeometryUtility.CalculateFrustumPlanes(cam,planes);
            used=0;
        }
        internal void Add(Mesh mesh,in Matrix4x4 pose,Material first,Material second=null,Material[] set=null){
            if(used>=count||!mesh||!first)return;
            var slot=slots[used++];
            slot.filter.sharedMesh=mesh;
            var t=slot.filter.transform;
            t.SetPositionAndRotation(pose.GetPosition(),pose.rotation);
            t.localScale=pose.lossyScale;
            coats.Clear();
            for(int i=0;i<mesh.subMeshCount;i++)
                coats.Add(set!=null&&i<set.Length?set[i]:i>0&&second?second:first);
            slot.view.SetSharedMaterials(coats);

        }
        internal void Show(){
            for(int i=0;i<used;i++)slots[i].view.enabled=true;
        }
        internal void Hide(){
            // Restore before Unity culls the main camera.
            for(int i=0;i<used;i++)slots[i].view.enabled=false;
        }
        internal void Release()=>UnityEngine.Object.Destroy(root);
    }

    public sealed partial class Neighborhood
    {
        sealed partial class StreetFleet
        {
            internal void Selfie141Car(Selfie141Street street,Plane[] main,int type,int paint,
                in Matrix4x4 pose,int state){
                if(street.Free<6)return;
                var at=pose.GetPosition();
                if((at-street.eye).sqrMagnitude>125*125)return;
                var box=new Bounds(at+Vector3.up*.85f,new Vector3(6.6f,3.6f,6.6f));
                if(!GeometryUtility.TestPlanesAABB(street.planes,box)||
                   main!=null&&GeometryUtility.TestPlanesAABB(main,box))return;
                int id=Cars18.Have21(type);
                var q=parts[id*Levels+Levels-1];
                street.Add(q.shell,pose,colors[Finish18(id,paint)+state*liveries],trims[state]);
                street.Add(q.windows,pose,glass);
                var size=sizes[id];
                for(int i=0;i<4;i++){
                    var hub=new Vector3(i%2==0?size.track:-size.track,size.radius,i<2?-size.front:-size.back);
                    var tire=pose*Matrix4x4.TRS(hub,i%2==0?Quaternion.identity:Quaternion.Euler(0,180,0),Vector3.one);
                    street.Add(q.tire,tire,q.sheet?trims[0]:q.alloy??colors[0]);
                }
            }
        }

        internal void Selfie141Town(Selfie141Street street,Vector3 mainEye){
            int free=street.Free;
            foreach(var c in passing){
                if(free-street.Free>=36)break;
                if(!c.own&&c.seat124==null)
                    fleet.Selfie141Car(street,planes,c.type,c.paint,c.pose,c.parked?0:c.braking?2:1);
            }
            var cell=WorldData.Cell(new Vector2(street.eye.x,-street.eye.z));
            // Spend the remaining slots on the closest blocks first.
            int parked=0;
            for(int ring=0;ring<=2;ring++)
            for(int y=-ring;y<=ring;y++)for(int x=-ring;x<=ring;x++){
                if(street.Free<2)return;
                if(Math.Max(Math.Abs(x),Math.Abs(y))!=ring||
                   !active.TryGetValue(cell+new Vector2Int(x,y),out var block)||
                   !GeometryUtility.TestPlanesAABB(street.planes,block.bounds))continue;
                bool main=GeometryUtility.TestPlanesAABB(planes,block.bounds);
                if(block.fixedCars!=null)foreach(var c in block.fixedCars){
                    if(parked>=3)break;
                    int before=street.Free;
                    fleet.Selfie141Car(street,main?planes:null,c.type,c.paint,c.pose,0);
                    if(street.Free<before)parked++;
                }
                if(kinds18==null||block.grove==null)continue;
                foreach(var tree in block.grove){
                    if(street.Free<2)return;
                    if(tree.model13==0||tree.model13>Trees13)continue;
                    var at=tree.pose.GetPosition();
                    if((at-street.eye).sqrMagnitude>215*215||
                       !GeometryUtility.TestPlanesAABB(street.planes,new Bounds(at+Vector3.up*10,new Vector3(28,40,28)))||
                       stand18.ContainsKey(new Vector2(at.x,at.z)))continue;
                    // Grove21 already submitted trees inside the main view or its shadow margin.
                    if(main&&Inside((at-mainEye).sqrMagnitude>105*105?canopyPlanes:shadePlanes,at.x,at.y,at.z))continue;
                    int which=Which18(tree.model13);
                    var k=kinds18[which];
                    var pose=Pose18(which,tree.species,tree.treeWell,tree.pose,out _);
                    street.Add(k.wood,pose,k.trunk);
                    street.Add(k.leaves,pose,k.leaf);
                }
            }
        }
    }

    public sealed partial class Homecoming
    {
        // The readback owns its pixels until the callback returns.
        sealed class Selfie132Encoder
        {
            readonly Action<AsyncGPUReadbackRequest> done;
            Homecoming owner;
            RenderTexture retire;
            internal int mask,quality;
            internal bool reading;
#if AMHERST_TESTS
            internal double selfie138Capture;
#endif

            internal Selfie132Encoder(Homecoming game){owner=game;done=Read;}
            internal void Start(RenderTexture source,int viewers,int q){
                mask=viewers;quality=q;reading=true;
                AsyncGPUReadback.Request(source,0,TextureFormat.RGBA32,done);
            }
            void Read(AsyncGPUReadbackRequest request){
                reading=false;
                if(retire)UnityEngine.Object.Destroy(retire);
                if(!owner||request.hasError||mask==0||mask!=owner.Selfie132Audience(owner.Coop16Me))return;
                var pixels=request.GetData<byte>();
                if(pixels.Length!=Selfie132Width*Selfie132Height*4)return;
#if AMHERST_TESTS
                long start=Stopwatch.GetTimestamp();
#endif
                var jpeg=ImageConversion.EncodeNativeArrayToJPG(pixels,GraphicsFormat.R8G8B8A8_UNorm,
                    Selfie132Width,Selfie132Height,0,quality);
#if AMHERST_TESTS
                long encoded=Stopwatch.GetTimestamp();
#endif
                using(jpeg){
                    int cost=jpeg.Length+Selfie132Pieces(jpeg.Length)*Selfie132Overhead;
                    owner.selfie132Quality=Math.Clamp(owner.selfie132Quality+(cost>3800?-5:cost<2900?2:0),25,65);
                    if(cost>5400)owner.selfie132Slow=Coop16Now+.65;
                    owner.Selfie132Queue(jpeg,mask);
                }
#if AMHERST_TESTS
                if(owner.selfie132Testing){
                    long end=Stopwatch.GetTimestamp();
                    owner.selfie138Encode.Add(start,encoded);
                    owner.selfie138Queue.Add(encoded,end);
                    double extra=(end-start)*1000d/Stopwatch.Frequency;
                    owner.selfie132FilmMs+=extra;
                    owner.selfie132FilmMax=Math.Max(owner.selfie132FilmMax,selfie138Capture+extra);
                    if(selfie138Capture<=1.2&&selfie138Capture+extra>1.2)owner.selfie132Over++;
                }
#endif
            }
            internal void Stop(RenderTexture target){
                owner=null;
                if(reading)retire=target;
                else if(target)UnityEngine.Object.Destroy(target);
            }
        }

        Selfie141Street selfie141Street;
        double selfie141Budget;

        void Selfie141People(){
            if(folks==null||folkLooks==null)return;
            int left=12;
            foreach(var f in folks){
                if(left==0||selfie141Street.Free==0)break;
                if(!f.alive||f.near>=0)continue;
                var at=data.World(f.map,f.lift+.004f);
                if((at-selfie132Eye).sqrMagnitude>80*80||Valley.Visible(at+Vector3.up*.9f,f.park100?.role==2?7:1.3f)||
                   !GeometryUtility.TestPlanesAABB(selfie141Street.planes,new Bounds(at+Vector3.up,Vector3.one*2)))continue;
                int frame=StreetLife?StreetFrame(f):-1;
                if(frame<0)frame=f.pace<.3f?FolkLooks.FirstIdle:(int)(f.phase*FolkLooks.WalkFrames)%FolkLooks.WalkFrames;
                var mesh=folkLooks.meshes[f.rig,1,frame];
                var set=folkLooks.materials[f.rig*folk9Looks+f.look];
                if(set==null||set.Length==0)continue;
                var pose=Matrix4x4.TRS(at,Quaternion.Euler(0,f.heading*Mathf.Rad2Deg,0),new Vector3(f.wide,f.scale,f.wide));
                selfie141Street.Add(mesh,pose,set[0],set:set);
                left--;
            }
        }

        double selfie138ReleaseAt;
        Camera selfie132Camera;
        Selfie132Lens selfie132Lens;
        RenderTexture selfie132Preview,selfie132Target;
        UniversalRenderPipeline.SingleCameraRequest selfie132Request;
        Selfie132Encoder selfie132Encoder;
        double selfie132Due,selfie132Slow,selfie132Upload;
        int selfie132Frame=-1,selfie132LastFilm=-2,selfie132Quality=48;
        bool selfie132Ready,selfie132Film,selfie132Dim;
        float selfie132Weight;
        Vector3 selfie132Eye,selfie132Focus;
        bool selfie132Mounted,selfie132Tracked;

        internal Texture Selfie132Picture(int seat){
            if((uint)seat>=Selfie132Seats||coop16ServerOn||(Selfie132Video&(1<<seat))==0)return null;
            if(seat==Coop16Me)return selfie132Ready?selfie132Preview:null;
            var s=selfie132Streams?[seat];
            if(!coop16On||s==null||!s.visible||s.mask!=Selfie132Audience(seat)||
               s.generation!=(coop16Client?coop16Guests[seat].gen:coop16Gen[seat]))return null;
            return s.texture;
        }

        // Invalidate consent immediately, even if the same seats call back this frame.
        void Selfie138Changed(int group,int video){
            if(selfie132Encoder!=null)selfie132Encoder.mask=0;
            if((video&(1<<Coop16Me))==0)selfie132Ready=false;
            if(selfie132Streams==null)return;
            for(int i=0;i<Selfie132Seats;i++){
                var s=selfie132Streams[i];
                if(s!=null&&(i==Coop16Me||s.visible||s.pending)&&
                   ((video&(1<<i))==0||s.mask!=(group&~(1<<i))))s.Reset();
            }
        }

        internal void Selfie132Clear(bool leaving=true){
            selfie141Street?.Release();
            selfie141Street=null;
            selfie141Budget=0;
            selfie138ReleaseAt=0;
            if(selfie132Lens)selfie132Lens.owner=null;
            if(selfie132Camera)Destroy(selfie132Camera.gameObject);
            if(selfie132Preview)Destroy(selfie132Preview);
            if(selfie132Encoder!=null)selfie132Encoder.Stop(selfie132Target);
            else if(selfie132Target)Destroy(selfie132Target);
            selfie132Encoder=null;selfie132Request=null;
            selfie132Camera=null;selfie132Lens=null;selfie132Preview=selfie132Target=null;
            selfie132Ready=selfie132Film=selfie132Tracked=selfie132Dim=false;
            selfie132Weight=0;selfie132Extension=1;selfie132Due=selfie132Slow=selfie132Upload=0;
            if(selfie132Streams!=null)foreach(var s in selfie132Streams)if(s!=null){
                // A host can still be relaying a separate call.
                if(leaving||s.visible||s.pending)s.Reset();
                if(s.texture)Destroy(s.texture);
                s.texture=null;
            }
            if(leaving){selfie132Streams=null;selfie132Links=null;selfie132Writer=null;}
        }

        void Selfie132Open(){
            var go=new GameObject("Call portrait");
            go.transform.SetParent(transform,false);
            var cam=selfie132Camera=go.AddComponent<Camera>();
            cam.enabled=false;
            cam.cameraType=CameraType.Preview;
            cam.clearFlags=CameraClearFlags.Skybox;
            cam.nearClipPlane=.038f;cam.farClipPlane=420;
            cam.eventMask=0;
            cam.aspect=(float)Selfie132Width/Selfie132Height;
            cam.allowDynamicResolution=cam.allowMSAA=cam.allowHDR=false;
            cam.depthTextureMode=DepthTextureMode.None;
            cam.stereoTargetEye=StereoTargetEyeMask.None;
            var extra=cam.GetUniversalAdditionalCameraData();
            extra.renderPostProcessing=extra.renderShadows=extra.allowXRRendering=false;
            extra.requiresDepthOption=extra.requiresColorOption=CameraOverrideOption.Off;
            extra.antialiasing=AntialiasingMode.None;
            extra.volumeLayerMask=0;
            cam.SetVolumeFrameworkUpdateMode(VolumeFrameworkUpdateMode.ViaScripting);
            selfie141Street=new Selfie141Street();
            selfie132Lens=go.AddComponent<Selfie132Lens>();
            selfie132Lens.owner=this;
        }

        void Selfie132Tick(float dt){
            if(coop16ServerOn||Valley.Headless||selfie132Frame==Time.frameCount)return;
            selfie132Frame=Time.frameCount;
            selfie132Film=false;
            if(Selfie132Video!=0)selfie138ReleaseAt=Coop16Now+3;
            else if(selfie138ReleaseAt>0&&Coop16Now>=selfie138ReleaseAt)Selfie132Clear(false);
            if(selfie132Lens)selfie132Lens.enabled=Selfie132Filming;
            if(!Selfie132Filming){
                selfie132Ready=selfie132Tracked=selfie132Dim=false;
                selfie132Weight=0;selfie132Extension=1;
                if(selfie132Encoder!=null)selfie132Encoder.mask=0;
                if(Selfie132Video!=0)Selfie132DecodeTimed();
                return;
            }
            if(slab14&&slab14.gameObject.activeSelf)slab14.gameObject.SetActive(false);
            if(!selfie132Camera){Selfie132Open();return;}
            selfie141Street.Grow();
            if(!selfie132Target){
                selfie132Target=new RenderTexture(Selfie132Width,Selfie132Height,24,RenderTextureFormat.ARGB32);
                selfie132Target.Create();
                selfie132Request=new UniversalRenderPipeline.SingleCameraRequest{destination=selfie132Target};
                return;
            }
            if(!selfie132Preview){
                selfie132Preview=new RenderTexture(Selfie132Width,Selfie132Height,0,RenderTextureFormat.ARGB32);
                selfie132Preview.Create();
                return;
            }
            int audience=Selfie132Audience(Coop16Me);
            if(audience!=0&&SystemInfo.supportsAsyncGPUReadback&&selfie132Encoder==null){
                selfie132Encoder=new Selfie132Encoder(this);return;
            }
            double now=Coop16Now;
            if(selfie132Encoder!=null&&selfie132Encoder.mask!=audience)selfie132Encoder.mask=0;
            // On slow frames a stream must still get a turn between captures.
            if(now<selfie132Due||selfie132LastFilm==Time.frameCount-1&&Selfie132Waiting()){
                Selfie132DecodeTimed();return;
            }
            selfie132Film=true;
        }

        void Selfie132DecodeTimed(){
#if AMHERST_TESTS
            long start=Stopwatch.GetTimestamp();
#endif
            Selfie132Decode();
#if AMHERST_TESTS
            if(selfie132Testing)selfie132DecodeMax=Math.Max(selfie132DecodeMax,Selfie132Ms(start));
#endif
        }

        internal void Selfie132Late(){
            if(!selfie132Film||selfie132Frame!=Time.frameCount||!Selfie132Filming)return;
            selfie132Film=false;
            double now=Coop16Now;
            selfie132LastFilm=Time.frameCount;
            int me=Coop16Me,mask=Selfie132Audience(me),copies=0;
            bool poor=now<selfie132Slow;
            if(coop16On)for(int i=0;i<Selfie132Seats;i++){
                if(coop16Client?i!=0:(mask&(1<<i))==0)continue;
                copies++;
                if(Selfie132Poor(coop16.Peers[i]))poor=true;
            }
            double interval=poor?.2:.1;
            selfie132Due=now-selfie132Due>interval?now+interval:selfie132Due+interval;
#if AMHERST_TESTS
            long start=Stopwatch.GetTimestamp();
#endif
            var previous=RenderTexture.active;
            var head=activePerson?.head;
            var scale=head?head.localScale:Vector3.one;
            bool hidden=head&&(head==hiddenHead||head==knife20NoHead);
            try{
                if(hidden)head.localScale=head==hiddenHead?headScale:Vector3.one;
                if(!Selfie132Aim()){
                    if(selfie132Ready&&!selfie132Dim)Selfie132Hold();
                    return;
                }
#if AMHERST_TESTS
                long aimed=Stopwatch.GetTimestamp();
#endif
                long sceneStart=Stopwatch.GetTimestamp();
                selfie141Street.Begin(selfie132Camera);
                try{
                    Selfie141People();
                    town.Selfie141Town(selfie141Street,lens.transform.position);
                    selfie141Street.Show();
                    RenderPipeline.SubmitRenderRequest(selfie132Camera,selfie132Request);
                }finally{selfie141Street.Hide();}
                // Pace the full view against the old 32 ms per second budget.
                double seconds=(Stopwatch.GetTimestamp()-sceneStart)/(double)Stopwatch.Frequency;
                selfie141Budget=Math.Min(now+.4,Math.Max(now-.1,selfie141Budget)+seconds/.032);
                selfie132Due=Math.Max(selfie132Due,selfie141Budget);
#if AMHERST_TESTS
                long rendered=Stopwatch.GetTimestamp();
#endif
                // Keep the transmitted image upright and mirror only the live GPU preview.
                Graphics.Blit(selfie132Target,selfie132Preview,new Vector2(-1,1),Vector2.right);
#if AMHERST_TESTS
                long mirrored=Stopwatch.GetTimestamp();
#endif
                selfie132Ready=true;selfie132Dim=false;
                bool upload=mask!=0&&now>=selfie132Upload&&selfie132Encoder!=null&&!selfie132Encoder.reading;
                if(upload){
                    // Pace each copy on the host without slowing down its own preview.
                    selfie132Upload=now+copies*(poor?.12:.082);
                    // Below 25 the encoder leaves the plain format friends accept.
                    int quality=poor?25:copies>1?34:65;
                    selfie132Encoder.Start(selfie132Target,mask,Math.Min(quality,selfie132Quality));
                }
#if AMHERST_TESTS
                if(selfie132Testing){
                    long submitted=Stopwatch.GetTimestamp();
                    selfie138Aim.Add(start,aimed);
                    selfie138Render.Add(aimed,rendered);
                    selfie138Mirror.Add(rendered,mirrored);
                    if(upload)selfie138Submit.Add(mirrored,submitted);
                    selfie132Films++;
                    double ms=(submitted-start)*1000d/Stopwatch.Frequency;
                    if(upload)selfie132Encoder.selfie138Capture=ms;
                    if(ms>1.2)selfie132Over++;
                    selfie132FilmMs+=ms;
                    selfie132FilmMax=Math.Max(ms,selfie132FilmMax);
                }
#endif
            }finally{
                if(hidden)head.localScale=scale;
                RenderTexture.active=previous;
            }
        }

        void Selfie132Hold(){
            selfie132Dim=true;
            RenderTexture.active=selfie132Preview;
            GL.PushMatrix();
            try{
                GL.LoadPixelMatrix(0,Selfie132Width,0,Selfie132Height);
                Graphics.DrawTexture(new Rect(0,0,Selfie132Width,Selfie132Height),Texture2D.blackTexture,
                    new Rect(0,0,1,1),0,0,0,0,new Color(0,0,0,.4f));
            }finally{GL.PopMatrix();}
        }
    }
}
