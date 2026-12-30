using System;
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
            cam.nearClipPlane=.038f;cam.farClipPlane=34;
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
                RenderPipeline.SubmitRenderRequest(selfie132Camera,selfie132Request);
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
