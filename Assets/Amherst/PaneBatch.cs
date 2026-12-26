using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    // Lit samples its emission map at UV0. Pack tint, brightness and the curtain or sash
    // into one atlas so all visible windows of a kit family take one additive draw.
    sealed class PaneBatch {
        const int Tones=4,Levels=4,Styles=4;
        readonly Mesh mesh=new Mesh{name="Window light",indexFormat=IndexFormat.UInt32};
        readonly List<Vector3> vertices=new List<Vector3>(8192),normals=new List<Vector3>(8192);
        readonly List<Vector2> uv=new List<Vector2>(8192);
        readonly List<int> indices=new List<int>(8192);
        readonly Texture2D atlas;
        readonly Material material;
        readonly int size,rows;
        readonly Vector2 scale;

        public PaneBatch(Material mat,bool sash){
            material=mat;
            size=sash?256:48;
            rows=sash?Levels:Levels*Styles;
            scale=new Vector2(1f/(size*Tones),1f/(size*rows));
            mesh.MarkDynamic();
            atlas=new Texture2D(size*Tones,size*rows,TextureFormat.RGBA32,false,true){
                name="Window emission",wrapMode=TextureWrapMode.Clamp};
            var mask=sash?SashMask(size):null;
            var pixels=new Color32[atlas.width*atlas.height];
            for(int y=0;y<atlas.height;y++)for(int x=0;x<atlas.width;x++){
                int row=y/size;
                var tint=Tone(x/size,sash);
                float gain=Mathf.Lerp(sash?.35f:.5f,sash?1.25f:1.12f,(row%Levels)/3f);
                var body=sash?Color.white*(mask==null?1:mask[y%size*size+x%size]):
                    Curtain(row/Levels,(x%size)/(size-1f)-.5f,(y%size)/(size-1f));
                pixels[y*atlas.width+x]=tint*body*(gain/1.6f);
            }
            atlas.SetPixels32(pixels);atlas.Apply(false,true);
            mat.SetTexture("_EmissionMap",atlas);
        }
        static Color Tone(int i,bool sash){
            if(sash)return i==3?new Color(.4f,.55f,1):i==2?new Color(.82f,.9f,1):
                i==1?new Color(1,.75f,.47f):new Color(1,.64f,.35f);
            return i==3?new Color(.46f,.6f,.95f):i==2?new Color(1,.72f,.42f):
                i==1?new Color(1,.55f,.2f):new Color(1,.41f,.09f);
        }
        static Color Curtain(int style,float x,float up){
            if(style==0)return Color.Lerp(Color.white,new Color(.62f,.42f,.3f),
                NightRig.Ramp(.18f,.62f,Mathf.Abs(x)*2.1f+(1-up)*.12f));
            if(style==1)return up>.67f?new Color(.46f,.34f,.24f):Color.white;
            float dx=x-.18f,dy=up-.28f;
            return Color.white*(style==2?.3f+.9f*Mathf.Exp(-5*(dx*dx+dy*dy)):.72f+.38f*up);
        }
        // Sashes is imported non-readable. Read a small linear copy once at initialization.
        static float[] SashMask(int size){
            var source=Resources.Load<Texture2D>("Sashes");
            if(!source)return null;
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
        public void Add(Vector3 world,Vector2 local,int tint,int style,float brightness,Vector3 eye){
            var ray=eye-world;
            float d=Mathf.Max(ray.magnitude,.05f);
            vertices.Add(world+ray*(Mathf.Min(.006f+.0007f*d,.12f)/d));
            normals.Add(Vector3.up);
            int row=style*Levels+Mathf.RoundToInt(Mathf.Clamp01(brightness)*(Levels-1));
            uv.Add(new Vector2((tint*size+.5f+Mathf.Clamp01(local.x)*(size-1))*scale.x,
                (row*size+.5f+Mathf.Clamp01(local.y)*(size-1))*scale.y));
        }
        public void Draw(float strength){
            if(vertices.Count==0)return;
            if(strength>=.0001f){
                LitGlow.Shown(material,Color.white*(1.6f*strength));
                for(int i=indices.Count;i<vertices.Count;i++)indices.Add(i);
                mesh.Clear();
                mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
                mesh.SetTriangles(indices,0,vertices.Count,0);
                var args=new RenderParams(material){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false};
                Graphics.RenderMesh(args,mesh,0,Matrix4x4.identity);
            }
            vertices.Clear();normals.Clear();uv.Clear();
        }
        public void Release(){Object.Destroy(mesh);Object.Destroy(atlas);}
    }
}
