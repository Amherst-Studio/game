using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // Local addition to WaterField. The one-metre study follows a real shoe strike.
    // Its outer band tapers into the normal 16 m mesh. No second sheet or height collider.
    internal sealed class LiveReach
    {
        const int N=160;
        readonly ComputeShader shader;
        readonly int transport,continuity;
        readonly RenderTexture a,b;
        readonly Texture2D bed,hits;
        readonly float[] depth=new float[N*N];
        readonly Vector4[] state=new Vector4[N*N];
        Vector2 centre,along,right;
        float time=1f,force;
        Vector4 previous;
        int serial;
        bool pending,valid,disposed;
        public float peak,foam;
        public static LiveReach Create(){
            if(!SystemInfo.supportsComputeShaders||!SystemInfo.supportsAsyncGPUReadback||
               !SystemInfo.SupportsRandomWriteOnRenderTextureFormat(RenderTextureFormat.ARGBFloat))return null;
            var source=Resources.Load<ComputeShader>("Wading");
            return source&&source.HasKernel("Transport")&&source.HasKernel("Continuity")?new LiveReach(source):null;
        }
        static RenderTexture Field(){
            var rt=new RenderTexture(N,N,0,RenderTextureFormat.ARGBFloat){enableRandomWrite=true,wrapMode=TextureWrapMode.Clamp};
            rt.Create();return rt;
        }
        LiveReach(ComputeShader source){
            shader=Object.Instantiate(source);
            transport=shader.FindKernel("Transport");continuity=shader.FindKernel("Continuity");
            a=Field();b=Field();
            bed=new Texture2D(N,N,TextureFormat.RFloat,false,true);hits=new Texture2D(N,N,TextureFormat.RFloat,false,true);
            hits.SetPixelData(depth,0);hits.Apply(false);
            shader.SetTexture(transport,"State",a);shader.SetTexture(transport,"Result",b);
            shader.SetTexture(continuity,"State",b);shader.SetTexture(continuity,"Result",a);
            shader.SetTexture(transport,"Bed",bed);shader.SetTexture(continuity,"Bed",bed);
            shader.SetTexture(continuity,"Hits",hits);
        }
        public void Strike(WaterField field,Vector2 p,Vector2 direction,float power){
            if(time<.07f)return;
            along=direction.sqrMagnitude>.01f?direction.normalized:Vector2.right;
            right=new Vector2(-along.y,along.x);centre=p;time=0;force=Mathf.Clamp01(power);
            serial++;valid=false;peak=foam=0;
            var old=RenderTexture.active;RenderTexture.active=a;GL.Clear(false,true,Color.clear);RenderTexture.active=old;
            Vector2 flow=default;
            for(int z=0,i=0;z<N;z++)for(int x=0;x<N;x++,i++){
                Vector2 q=(p-field.origin+along*((x+.5f)/N-.5f)+right*((z+.5f)/N-.5f))/WaterField.Dx;
                int j=Mathf.RoundToInt(q.x),k=Mathf.RoundToInt(q.y);
                depth[i]=0;
                if(j<0||j>=WaterField.N||k<0||k>=WaterField.N)continue;
                int idx=j+k*WaterField.N;
                if(field.solid[idx])continue;
                depth[i]=Mathf.Clamp(field.depth[idx],0,.052f);
                if(x==N/2&&z==N/2)flow=field.flow[idx];
            }
            bed.SetPixelData(depth,0);bed.Apply(false);
            shader.SetVector("LocalCurrent",new Vector4(Vector2.Dot(flow,along),Vector2.Dot(flow,right),0,0));
            shader.SetVector("Tune",new Vector4(1,1.42f,.36f,1));
            previous=new Vector4(-.055f,.01f,0,0);
        }
        public void Step(float seconds){
            if(disposed||time>=.55f)return;
            float dt=Mathf.Clamp(seconds,0,1f/30);
            if(dt<=0)return;
            int steps=Mathf.CeilToInt(dt*360);
            shader.SetFloat("dt",dt/steps);
            for(int i=0;i<steps;i++){
                time+=dt/steps;
                float t=Mathf.Clamp01(time/.18f);
                var sole=new Vector4(-.055f+.11f*t,.01f-(.024f+.029f*force)*Mathf.Sin(Mathf.PI*t),0,0);
                shader.SetVector("PreviousSole",previous);shader.SetVector("Sole",sole);
                shader.Dispatch(transport,N/8,N/8,1);shader.Dispatch(continuity,N/8,N/8,1);previous=sole;
            }
            if(pending)return;
            pending=true;int id=serial;
            AsyncGPUReadback.Request(a,0,result=>{
                pending=false;
                if(disposed||serial!=id||result.hasError)return;
                result.GetData<Vector4>().CopyTo(state);
                valid=true;
#if AMHERST_TESTS
                if(Valley.Has("-river100Probe")){
                    foreach(var v in state){
                        if(!float.IsFinite(v.sqrMagnitude)){valid=false;peak=-1;break;}
                        peak=Mathf.Max(peak,Mathf.Abs(v.z));foam=Mathf.Max(foam,v.w);
                    }
                }
#endif
            });
        }
        // Reuse a separate buffer for the worker. Only the main thread reads GPU results.
        internal sealed class Snapshot {
            internal readonly Vector4[] state=new Vector4[N*N];
            internal Vector2 centre,along,right;
            internal float time;
            public float Sample(Vector2 p){
                if(time>=.55f)return 0;
                var d=p-centre;
                if(d.sqrMagnitude>.51f)return 0;
                float x=Vector2.Dot(d,along),z=Vector2.Dot(d,right),edge=Mathf.Max(Mathf.Abs(x),Mathf.Abs(z));
                if(edge>=.49f)return 0;
                int index=(int)((x+.5f)*N)+N*(int)((z+.5f)*N);
                var q=state[index];
                if(!float.IsFinite(q.z)||!float.IsFinite(q.w))return 0;
                return Mathf.Clamp(q.z+q.w*.003f,-.025f,.032f)*Mathf.InverseLerp(.49f,.31f,edge)*Mathf.InverseLerp(.55f,.32f,time);
            }
        }
        internal void Capture(ref Snapshot copy){
            if(!valid||time>=.55f){
                if(copy!=null)copy.time=1;
                return;
            }
            copy??=new Snapshot();
            copy.centre=centre;copy.along=along;copy.right=right;copy.time=time;
            System.Array.Copy(state,copy.state,state.Length);
        }
        public void Release(){
            disposed=true;a.Release();b.Release();
            Object.Destroy(a);Object.Destroy(b);Object.Destroy(bed);Object.Destroy(hits);Object.Destroy(shader);
        }
    }
}
