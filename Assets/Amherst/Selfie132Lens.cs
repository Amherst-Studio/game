using System;
using System.Threading;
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
        // A single outstanding readback also bounds the worker queue.
        sealed class Selfie132Encoder
        {
            readonly byte[] pixels=new byte[Selfie132Width*Selfie132Height*4];
            readonly AutoResetEvent wake=new(false);
            readonly Action<AsyncGPUReadbackRequest> done;
            volatile bool stopped,busy;
            bool reading;
            RenderTexture retire;
            internal byte[] jpeg;
            internal int mask,quality;
            internal bool Idle=>!busy;

            internal Selfie132Encoder(){
                done=Read;
                new Thread(Run){IsBackground=true,Name="Selfie132 JPEG",Priority=System.Threading.ThreadPriority.BelowNormal}.Start();
            }
            internal void Start(RenderTexture source,int viewers,int q){
                mask=viewers;quality=q;busy=reading=true;
                AsyncGPUReadback.Request(source,0,TextureFormat.RGBA32,done);
            }
            void Read(AsyncGPUReadbackRequest request){
                reading=false;
                if(stopped){
                    if(retire)UnityEngine.Object.Destroy(retire);
                    return;
                }
                if(request.hasError){busy=false;return;}
                var data=request.GetData<byte>();
                if(data.Length!=pixels.Length){busy=false;return;}
                data.CopyTo(pixels);
                wake.Set();
            }
            void Run(){
                while(true){
                    wake.WaitOne();
                    if(stopped)break;
                    try{
                        jpeg=ImageConversion.EncodeArrayToJPG(pixels,GraphicsFormat.R8G8B8A8_UNorm,
                            Selfie132Width,Selfie132Height,0,quality);
                    }catch(Exception){jpeg=null;}
                    busy=false;
                }
                lock(wake)wake.Dispose();
            }
            internal void Stop(RenderTexture target){
                // The GPU may still own the source when the caller hangs up.
                if(reading)retire=target;
                else if(target)UnityEngine.Object.Destroy(target);
                lock(wake){stopped=true;wake.Set();}
            }
        }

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

        internal void Selfie132Clear(){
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
                s.Reset();
                if(s.texture)Destroy(s.texture);
                s.texture=null;
            }
        }

        void Selfie132Open(){
            var go=new GameObject("Call portrait");
            go.transform.SetParent(transform,false);
            var cam=selfie132Camera=go.AddComponent<Camera>();
            cam.enabled=false;
            cam.cameraType=CameraType.Preview;
            cam.clearFlags=CameraClearFlags.Skybox;
            cam.nearClipPlane=.038f;cam.farClipPlane=34;
            cam.aspect=(float)Selfie132Width/Selfie132Height;
            cam.allowDynamicResolution=cam.allowMSAA=cam.allowHDR=false;
            cam.depthTextureMode=DepthTextureMode.None;
            cam.stereoTargetEye=StereoTargetEyeMask.None;
            var extra=cam.GetUniversalAdditionalCameraData();
            extra.renderPostProcessing=extra.renderShadows=extra.allowXRRendering=false;
            extra.requiresDepthOption=extra.requiresColorOption=CameraOverrideOption.Off;
            extra.antialiasing=AntialiasingMode.None;
            extra.volumeLayerMask=0;
            selfie132Lens=go.AddComponent<Selfie132Lens>();
            selfie132Lens.owner=this;
        }

        void Selfie132Tick(float dt){
            if(coop16ServerOn||Valley.Headless||selfie132Frame==Time.frameCount)return;
            selfie132Frame=Time.frameCount;
            selfie132Film=false;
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
                selfie132Encoder=new Selfie132Encoder();return;
            }
            double now=Coop16Now;
            if(selfie132Encoder!=null){
                var e=selfie132Encoder;
                if(e.mask!=audience)e.mask=0;
                if(e.Idle&&e.jpeg!=null){
                    if(e.mask!=0){
                        int cost=e.jpeg.Length+Selfie132Pieces(e.jpeg.Length)*Selfie132Overhead;
                        selfie132Quality=Math.Clamp(selfie132Quality+(cost>3800?-5:cost<2900?2:0),25,65);
                        if(cost>5400)selfie132Slow=now+.65;
                        Selfie132Queue(e.jpeg,e.mask);
                    }
                    e.jpeg=null;
                }
            }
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
                RenderPipeline.SubmitRenderRequest(selfie132Camera,selfie132Request);
                // Keep the transmitted image upright and mirror only the live GPU preview.
                Graphics.Blit(selfie132Target,selfie132Preview,new Vector2(-1,1),Vector2.right);
                selfie132Ready=true;selfie132Dim=false;
                if(mask!=0&&now>=selfie132Upload&&selfie132Encoder!=null&&selfie132Encoder.Idle&&selfie132Encoder.jpeg==null){
                    // Pace each copy on the host without slowing down its own preview.
                    selfie132Upload=now+copies*(poor?.12:.082);
                    // Below 25 the encoder leaves the plain format friends accept.
                    int quality=poor?25:copies>1?34:65;
                    selfie132Encoder.Start(selfie132Target,mask,Math.Min(quality,selfie132Quality));
                }
#if AMHERST_TESTS
                if(selfie132Testing){
                    selfie132Films++;
                    double ms=Selfie132Ms(start);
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
