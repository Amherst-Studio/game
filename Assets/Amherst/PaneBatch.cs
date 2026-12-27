using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    // Lit samples its emission map at UV0. Pack tint, brightness and the sash
    // into one atlas so all visible windows of a kit family are one mesh on one additive renderer.
    sealed class PaneBatch {
        const int Tones=4,Levels=4,size=256;
        readonly Mesh mesh=new Mesh{name="Window light",indexFormat=IndexFormat.UInt32,
            vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
        readonly MeshRenderer view;
        int drawn;                  // the frame Draw last showed the panes
        readonly List<Vector3> vertices=new List<Vector3>(8192),normals=new List<Vector3>(8192);
        readonly List<Vector2> uv=new List<Vector2>(8192);
        readonly List<int> indices=new List<int>(8192);
        readonly Texture2D atlas;
        readonly Material material;
        readonly Vector2 scale;

        public PaneBatch(Material mat){
            material=mat;
            scale=new Vector2(1f/(size*Tones),1f/(size*Levels));
            mesh.MarkDynamic();
            atlas=new Texture2D(size*Tones,size*Levels,TextureFormat.RGBA32,false,true){
                name="Window emission",wrapMode=TextureWrapMode.Clamp};
            var mask=SashMask(size);
            var pixels=new Color32[atlas.width*atlas.height];
            for(int y=0;y<atlas.height;y++)for(int x=0;x<atlas.width;x++){
                int row=y/size;
                var tint=Tone(x/size);
                float gain=Mathf.Lerp(.35f,1.25f,row/3f);
                var body=Color.white*(mask==null?1:mask[y%size*size+x%size]);
                pixels[y*atlas.width+x]=tint*body*(gain/1.6f);
            }
            atlas.SetPixels32(pixels);atlas.Apply(false,true);
            mat.SetTexture("_EmissionMap",atlas);
            var go=new GameObject("Window light");
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            view=go.AddComponent<MeshRenderer>().Unbounced();
            view.sharedMaterial=material;view.enabled=false;
            view.shadowCastingMode=ShadowCastingMode.Off;view.receiveShadows=false;
            view.lightProbeUsage=LightProbeUsage.Off;view.reflectionProbeUsage=ReflectionProbeUsage.Off;
            view.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
            Application.onBeforeRender+=HideStale;
        }
        // The caller leaves Draw out altogether by day: the renderer must not keep the last night's panes.
        void HideStale(){if(view&&view.enabled&&drawn!=Time.frameCount)view.enabled=false;}
        static Color Tone(int i){
            return i==3?new Color(.4f,.55f,1):i==2?new Color(.82f,.9f,1):
                i==1?new Color(1,.75f,.47f):new Color(1,.64f,.35f);
        }
        // Sashes is imported non-readable. Read a small linear copy once at initialization.
        static float[] SashMask(int size){
            var source=Resources.Load<Texture2D>("Sashes");
            if(!source){Debug.LogError("AMHERST night: Sashes texture missing");return null;}
            var rt=RenderTexture.GetTemporary(size,size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var old=RenderTexture.active;
            var copy=new Texture2D(size,size,TextureFormat.RGBA32,false,true);
            try{
                Graphics.Blit(source,rt);
                RenderTexture.active=rt;
                copy.ReadPixels(new Rect(0,0,size,size),0,0,false);
                var pixels=copy.GetPixels();
                var mask=new float[pixels.Length];
                for(int i=0;i<mask.Length;i++){
                    var c=pixels[i];
                    float frame=c.b<=c.r*1.02f?NightRig.Ramp(.45f,.62f,c.r):0;
                    mask[i]=Mathf.Min(1.25f,(1-frame)*(.42f+2.4f*(.3f*c.r+.59f*c.g+.11f*c.b)));
                }
                return mask;
            }finally{
                RenderTexture.active=old;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(copy);
            }
        }
        public void Add(Vector3 world,Vector2 local,int tint,float brightness,Vector3 eye){
            var ray=eye-world;
            float d=Mathf.Max(ray.magnitude,.05f);
            vertices.Add(world+ray*(Mathf.Min(.006f+.0007f*d,.12f)/d));
            normals.Add(Vector3.up);
            int row=Mathf.RoundToInt(Mathf.Clamp01(brightness)*(Levels-1));
            uv.Add(new Vector2((tint*size+.5f+Mathf.Clamp01(local.x)*(size-1))*scale.x,
                (row*size+.5f+Mathf.Clamp01(local.y)*(size-1))*scale.y));
        }
        public void Draw(float strength){
            if(vertices.Count>0&&strength>=.0001f){
                LitGlow.Shown(material,Color.white*(1.6f*strength));
                for(int i=indices.Count;i<vertices.Count;i++)indices.Add(i);
                mesh.Clear();
                mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
                mesh.SetTriangles(indices,0,vertices.Count,0);
                drawn=Time.frameCount;
                if(!view.enabled)view.enabled=true;
            }
            vertices.Clear();normals.Clear();uv.Clear();
        }
        public void Release(){
            Application.onBeforeRender-=HideStale;
            if(view)Object.Destroy(view.gameObject);
            Object.Destroy(mesh);Object.Destroy(atlas);
        }
    }
}
