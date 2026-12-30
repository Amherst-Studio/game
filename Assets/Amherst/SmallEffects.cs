using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // A batch owns its mesh because Unity submits RenderMesh later in the frame.
    // Keep the HDR tint in float vertex colours, independent of the shape's alpha.
    internal sealed class EffectCards
    {
        public enum Shape { Lamp, Beam, Tail, Halo, Pool, Head }
        readonly bool glare173Head;
        readonly List<Vector3> glare173Centers;
        readonly List<Vector3> positions=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Color> colours=new List<Color>();
        readonly List<int> indices=new List<int>();
        readonly Mesh mesh;
        readonly Texture2D mask;
        readonly Material material;
        Vector3 eye,right,up;
        float pixel;

        public EffectCards(Material ink,Shape shape){
            material=ink;
            mesh=new Mesh{name=ink.name,indexFormat=IndexFormat.UInt32};
            mesh.MarkDynamic();
            if(shape==Shape.Lamp||shape==Shape.Halo||shape==Shape.Head){
                glare173Head=shape==Shape.Head;
                glare173Centers=new List<Vector3>();
                int queue=ink.renderQueue;
                ink.shader=Resources.Load<Shader>("Fx/Glare173");
                ink.renderQueue=queue;
                ink.SetFloat("_Profile",glare173Head?2:shape==Shape.Halo?1:0);
                return;
            }
            const int n=128;
            mask=new Texture2D(n,n,TextureFormat.RGBA32,true,true){name=ink.name,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[n*n];
            for(int j=0;j<n;j++)for(int i=0;i<n;i++){
                float x=(i+.5f)*2/n-1,v=(j+.5f)/n;
                float a=Coverage(shape,x,v);
                pixels[j*n+i]=new Color(1,1,1,Mathf.Clamp01(a));
            }
            mask.SetPixels32(pixels);mask.Apply(true,true);
            material.SetTexture("_BaseMap",mask);
        }
        static float Coverage(Shape shape,float x,float v){
            float y=v*2-1,d=x*x+y*y,k=Mathf.Max(0,1-d);
            float Ramp(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            switch(shape){
                case Shape.Beam:
                    float u=x/Mathf.Lerp(.34f,1,v*1.6f);
                    return Mathf.Exp(-3.6f*u*u)*Ramp(0,.2f,v)*(1-Ramp(.3f,1,v))*(1-Ramp(.5f,1,Mathf.Abs(x)));
                case Shape.Tail:
                    y=(v-.3f)*1.7f;
                    return Mathf.Exp(-2.8f*(x*x+y*y))*Ramp(0,.08f,v)*(1-Ramp(.6f,1,v))*(1-Ramp(.55f,1,Mathf.Abs(x)));
                default:return k*k;
            }
        }
        public void Begin(Camera cam){
            positions.Clear();uv.Clear();indices.Clear();colours.Clear();
            glare173Centers?.Clear();
            var t=cam.transform;
            eye=t.position;right=t.right;up=t.up;
            pixel=2/(Mathf.Abs(cam.projectionMatrix.m11)*Mathf.Max(1,cam.scaledPixelHeight));
        }
        public void Quad(Vector3 at,Vector3 x,Vector3 y,Color tint,float v0=0,float v1=1){
            int i=positions.Count;
            positions.Add(at-x-y);positions.Add(at+x-y);positions.Add(at+x+y);positions.Add(at-x+y);
            uv.Add(new Vector2(0,v0));uv.Add(new Vector2(1,v0));uv.Add(new Vector2(1,v1));uv.Add(new Vector2(0,v1));
            for(int j=0;j<4;j++){colours.Add(tint);glare173Centers?.Add(at);}
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }
        public void Car(Matrix4x4 pose,float size,Color tint){
            Vector3 at=pose.GetColumn(3),toEye=eye-at;
            float d=Mathf.Max(.01f,toEye.magnitude);
            toEye/=d;
            float cosine=Vector3.Dot(pose.MultiplyVector(Vector3.forward).normalized,toEye);
            float facing=glare173Head?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1,cosine)):
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.02f,.5f,cosine));
            if(facing<=0)return;
            size*=pose.MultiplyVector(Vector3.right).magnitude;
            float shown=Mathf.Max(size,d*.0045f),push=Mathf.Min(.32f,d*.4f);
            tint.a=1.13f*facing*Mathf.Sqrt(size/shown)*Mathf.Exp(-d*Valley.FogDensity*.7f);
            if(glare173Head){
                float near=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1.7f,d));
                shown*=Mathf.Lerp(.55f,1,facing)*Mathf.Lerp(.8f,1,near);
                tint.a*=near*1.6f/Mathf.Sqrt(1+d*d/900);
            }
            shown*=1-push/d;
            Quad(at+toEye*push,right*shown,up*shown,tint);
        }
        public void Slice(Matrix4x4 pose,Color tint){
            Vector3 at=pose.GetColumn(3);
            // Multiply by 1 + gain so lane markings and road grain show through.
            tint+=Color.white;
            tint.a=pose.m21*Mathf.Exp(-Vector3.Distance(at,eye)*Valley.FogDensity*1.6f);
            Quad(at,pose.MultiplyVector(Vector3.right)*.5f,pose.MultiplyVector(Vector3.forward)*.5f,tint,pose.m01,pose.m11);
        }
        public void Night(Vector3 at,float radius,float a,float b,float r,float g,float blue,bool pool=false){
            Vector3 delta=eye-at;
            float d=Mathf.Max(.05f,delta.magnitude);
            var tint=new Color(r,g,blue,Mathf.Exp(-d*Valley.FogDensity));
            if(pool){
                var normal=new Vector3(a,1,b).normalized;
                var axis=Vector3.Cross(normal,Vector3.forward).normalized;
                Quad(at,axis*radius,Vector3.Cross(axis,normal)*radius,tint);
            }else{
                float shown=Mathf.Max(radius,pixel*d*3.2f);
                tint.a*=1.2f*Mathf.Max(radius/shown,.22f);
                Quad(at+delta*Mathf.Min(a/d,.5f),right*shown,up*(shown*(1+b)),tint);
            }
        }
        public void Draw(Camera cam){
            if(positions.Count==0)return;
            mesh.Clear();
            mesh.SetVertices(positions);mesh.SetUVs(0,uv);mesh.SetColors(colours);
            if(glare173Centers!=null)mesh.SetUVs(1,glare173Centers);
            mesh.SetTriangles(indices,0);
            var args=new RenderParams(material){camera=cam,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false};
            Graphics.RenderMesh(args,mesh,0,Matrix4x4.identity);
        }
        public void Release(){
            Object.Destroy(mesh);Object.Destroy(mask);Object.Destroy(material);
        }
    }

    // Things a feature shows for as long as it says so: MeshRenderers made once, kept, moved and switched off.
    // Put names what shows in this frame; what nobody put is switched off before the picture is taken.
    [DefaultExecutionOrder(32000)]
    internal sealed class Shown18 : MonoBehaviour
    {
        sealed class Slot{
            public MeshRenderer view;public MeshFilter form;
            public Mesh mesh;public Material first,second,hasFirst,hasSecond;
            public readonly Material[] one=new Material[1],two=new Material[2];
            public Matrix4x4 pose;
            internal Blur129.Slot blur129;
        }
        readonly List<Slot> slots=new List<Slot>();
        int used;

        // It goes with its owner; without one the caller destroys its gameObject.
        public static Shown18 New(string title,Transform owner){
            var go=new GameObject(title);
            go.transform.SetParent(owner,false);
            return go.AddComponent<Shown18>();
        }

        // A part above 0 of the mesh just put, at the same pose, is that object's next material.
        // Without a mesh the place stays empty, so that the puts after it keep their objects.
        public MeshRenderer Put(Mesh mesh,Material material,in Matrix4x4 pose,int part=0,
            ShadowCastingMode shadows=ShadowCastingMode.On,MotionVectorGenerationMode motion=MotionVectorGenerationMode.Object){
            if(part>0){
                if(used==0||slots[used-1].mesh!=mesh)return null;
                var last=slots[used-1];
                if(last.hasSecond!=material&&motion==MotionVectorGenerationMode.Object)Blur129.MaterialPass(material);
                last.second=material;
                return last.view;
            }
            if(used==slots.Count)slots.Add(Make(shadows));
            var slot=slots[used++];
            if(slot.first!=material&&motion==MotionVectorGenerationMode.Object)Blur129.MaterialPass(material);
            slot.blur129.Pose(slot.view,pose,motion==MotionVectorGenerationMode.Object&&mesh&&slot.mesh==mesh&&slot.view.enabled&&slot.first==material);
            slot.mesh=mesh;slot.first=material;slot.second=null;
            var view=slot.view;
            if(view.shadowCastingMode!=shadows)view.shadowCastingMode=shadows;
            if(slot.pose!=pose){
                slot.pose=pose;
                var t=view.transform;
                t.SetPositionAndRotation(pose.GetColumn(3),pose.rotation);t.localScale=pose.lossyScale;
            }
            return view;
        }

        Slot Make(ShadowCastingMode shadows){
            var go=new GameObject(name);
            go.transform.SetParent(transform,false);
            var slot=new Slot{form=go.AddComponent<MeshFilter>(),view=go.AddComponent<MeshRenderer>()};
            var view=slot.view;
            view.enabled=false;view.shadowCastingMode=shadows;view.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
            view.lightProbeUsage=LightProbeUsage.Off;view.reflectionProbeUsage=ReflectionProbeUsage.Off;
            view.Unbounced();
            return slot;
        }

        void LateUpdate(){
            for(int i=0;i<slots.Count;i++){
                var slot=slots[i];
                if(i>=used||!slot.mesh){if(slot.view.enabled)slot.view.enabled=false;continue;}
                if(slot.form.sharedMesh!=slot.mesh)slot.form.sharedMesh=slot.mesh;
                if(slot.hasFirst!=slot.first||slot.hasSecond!=slot.second){
                    slot.hasFirst=slot.first;slot.hasSecond=slot.second;
                    var set=slot.second?slot.two:slot.one;
                    set[0]=slot.first;if(slot.second)set[1]=slot.second;
                    slot.view.sharedMaterials=set;
                }
                if(!slot.view.enabled)slot.view.enabled=true;
            }
            used=0;
        }
    }
}
