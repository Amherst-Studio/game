using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Position, tint and UV for the URP particle material of the smoke.
        // A single upload includes the curved segments of any breaking sheets.
        internal sealed class SeasonCards22
        {
            const int Max=768;
            readonly Vertex22[] vertices=new Vertex22[4*Max];
            struct Vertex22 { public Vector3 at; public Color32 tint; public Vector2 uv; }
            Mesh mesh;
            Material ink;
            Texture2D atlas;
            internal int count;
            static Mesh Sheet22(string name,int capacity){
                var mesh=new Mesh{name=name};
                mesh.MarkDynamic();
                mesh.SetVertexBufferParams(capacity*4,
                    new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                    new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                    new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
                var index=new int[capacity*6];
                for(int q=0;q<capacity;q++){
                    int v=q*4,n=q*6;
                    index[n]=v;index[n+1]=v+2;index[n+2]=v+1;index[n+3]=v+1;index[n+4]=v+2;index[n+5]=v+3;
                }
                mesh.SetIndexBufferParams(index.Length,IndexFormat.UInt32);
                mesh.SetIndexBufferData(index,0,0,index.Length);
                mesh.subMeshCount=1;
                mesh.bounds=new Bounds(Vector3.zero,Vector3.one*90000);
                return mesh;
            }
            static void Upload22(Mesh mesh,Material ink,Vertex22[] verts,int count,Bounds bounds){
                const MeshUpdateFlags keep=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
                mesh.SetVertexBufferData(verts,0,0,count*4,0,keep);
                mesh.SetSubMesh(0,new SubMeshDescriptor(0,count*6){vertexCount=count*4,bounds=bounds},keep);
                var rp=new RenderParams(ink){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false,worldBounds=bounds};
                Graphics.RenderMesh(rp,mesh,0,Matrix4x4.identity);
            }
            internal void Init(){
                mesh=Sheet22("Cold air and water",Max);
                ink=Valley.NewMaterial("Drive10Puff");
                atlas=Season22.ParticleMap();
                ink.SetTexture("_BaseMap",atlas);
            }
            internal void Quad(int tile,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 tint){
                if(count>=Max||tint.a==0)return;
                int v=4*count++;
                float x=(tile&1)*.5f+.004f,y=(tile>>1)*.5f+.004f;
                vertices[v]=new Vertex22{at=a,tint=tint,uv=new Vector2(x,y)};
                vertices[v+1]=new Vertex22{at=b,tint=tint,uv=new Vector2(x+.492f,y)};
                vertices[v+2]=new Vertex22{at=c,tint=tint,uv=new Vector2(x,y+.492f)};
                vertices[v+3]=new Vertex22{at=d,tint=tint,uv=new Vector2(x+.492f,y+.492f)};
            }
            internal void Draw(Bounds bounds){
                if(count>0)Upload22(mesh,ink,vertices,count,bounds);
            }
            internal void Dispose(){
                if(mesh)Destroy(mesh);
                if(atlas)Destroy(atlas);
                if(ink)Destroy(ink);
            }
        }
    }

    public sealed partial class Season22
    {
        const int Maple=0,Oak=1,Drift=2,Pool=3,Rill=4;
        const int Air=0,Ripple=1,Bead=2,Sheet=3;
        sealed class Batch
        {
            internal Mesh mesh;
            internal Material ink;
            internal readonly Matrix4x4[] poses=new Matrix4x4[480];
            internal int used;
        }
        readonly Batch[] batches={new Batch(),new Batch(),new Batch(),new Batch(),new Batch()};
        readonly Homecoming.SeasonCards22 cards=new Homecoming.SeasonCards22();
        Texture2D foliage,film;
        Material leafInk,waterInk;
        int rainFinish,smoothness;
        float finish=-1;
        Vector3 right,up;
        Color haze,silver;
        internal int instances,calls;

        internal void Init(){
            if(Valley.Headless)return;
            leafInk=Valley.NewMaterial("Lit");
            foliage=Paint(false);
            leafInk.SetTexture("_BaseMap",foliage);
            leafInk.SetFloat("_Smoothness",.21f);
            waterInk=Valley.NewMaterial("LitDecal");
            film=Paint(true);
            waterInk.SetTexture("_BaseMap",film);
            rainFinish=Shader.PropertyToID("_Rain9Pool");
            smoothness=Shader.PropertyToID("_Smoothness");
            for(int k=0;k<batches.Length;k++){
                var batch=batches[k];
                batch.ink=k<Pool?leafInk:waterInk;
                batch.mesh=k<Pool?Leaves(k):Decal(k);
            }
            cards.Init();
        }
        internal void Dispose(){
            foreach(var b in batches)if(b.mesh)Object.Destroy(b.mesh);
            if(leafInk)Object.Destroy(leafInk);
            if(waterInk)Object.Destroy(waterInk);
            if(foliage)Object.Destroy(foliage);
            if(film)Object.Destroy(film);
            cards.Dispose();
        }
        static Texture2D Texture(string name,int n,Color32[] pixels,bool linear){
            var map=new Texture2D(n,n,TextureFormat.RGBA32,true,linear){
                name=name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=2};
            map.SetPixels32(pixels);map.Apply(true,true);
            return map;
        }
        // Four colour families on one sheet. Dark freckling, a cream midrib
        // and fine chevrons pick up the light when a blade turns over.
        static Texture2D Paint(bool wet){
            const int n=128;
            var pixels=new Color32[n*n];
            Color[] autumn={new Color(.89f,.42f,.075f),new Color(.70f,.20f,.066f),
                new Color(.93f,.64f,.13f),new Color(.49f,.245f,.073f)};
            for(int j=0;j<n;j++)for(int i=0;i<n;i++){
                int k=j*n+i;
                float noise=Mathf.PerlinNoise(11+i*.09f,8+j*.12f);
                if(wet){
                    float x=(i+.5f)/64-1,y=(j+.5f)/64-1;
                    float core=Ease((1-Mathf.Sqrt(x*x+y*y)+.09f*(noise-.5f))*8);
                    float tint=.78f+.22f*noise;
                    pixels[k]=new Color(.18f*tint,.23f*tint,.255f*tint,.52f*core);
                }else{
                    float x=Mathf.Abs((i%64-31.5f)/32),y=(j%64)/64f;
                    float vein=Mathf.Min(x,Mathf.Abs(Mathf.Repeat(y-x*.34f+.08f,.16f)-.08f)*2);
                    var c=autumn[(i>>6)+2*(j>>6)]*(.76f+noise*.4f-.18f*x);
                    c=Color.Lerp(c,new Color(1,.75f,.32f),.55f*Ease(1-vein*36));
                    if(Valley.Hash01(k,2)<.032f)c*=.53f;
                    c.a=1;pixels[k]=c;
                }
            }
            return Texture(wet?"Rain film":"October veins",n,pixels,false);
        }
        internal static Texture2D ParticleMap(){
            const int n=256;
            var pixels=new Color32[n*n];
            for(int j=0;j<n;j++)for(int i=0;i<n;i++){
                float x=((i%128)+.5f)/64-1,y=((j%128)+.5f)/64-1,r=Mathf.Sqrt(x*x+y*y);
                float noise=Mathf.PerlinNoise(17+x*3,31+y*3);
                float edge=Ease((1-r)*1.4f);
                int tile=(i>>7)+2*(j>>7);
                float a=tile==Air?edge*edge*(.24f+noise):
                    tile==Ripple?Ease(1-Mathf.Abs(r-.83f)*22)+.36f*Ease(1-Mathf.Abs(r-.65f)*30):
                    tile==Bead?edge:Ease((1-Mathf.Abs(y))*3)*(.31f+.83f*noise);
                pixels[j*n+i]=new Color(1,1,1,Mathf.Clamp01(a));
            }
            return Texture("Mist, ring, drop and spray",n,pixels,true);
        }

        // One folded lobed blade in the air, or a scattered mat of blades as
        // one instance at the gutter. Local +Z is the length of a drift.
        static Mesh Leaves(int kind){
            var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            int count=kind==Drift?22:1;
            for(int i=0;i<count;i++){
                int family=kind==Drift?i%4:kind;
                float x=.5f*(family&1)+.25f,y=.5f*(family>>1)+.25f;
                float size=kind==Drift?.085f+.09f*Valley.Hash01(i,4):1;
                float turn=kind==Drift?6.28f*Valley.Hash01(i,8):0;
                var mid=kind==Drift?new Vector3((Valley.Hash01(i,9)-.5f)*.27f,.003f+.009f*Valley.Hash01(i,10),
                    (Valley.Hash01(i,11)-.5f)*1.76f):Vector3.zero;
                var rot=Quaternion.Euler(0,turn*Mathf.Rad2Deg,0);
                int start=v.Count;
                v.Add(mid);uv.Add(new Vector2(x,y));
                const int points=20;
                for(int j=0;j<points;j++){
                    float t=j*2*Mathf.PI/points;
                    float len=family%2==0?(j%4==0?.54f:j%2==0?.28f:.39f):(.47f+.047f*Mathf.Cos(t*10));
                    float u=Mathf.Sin(t)*len*(family%2==0?.95f:.63f),w=Mathf.Cos(t)*len;
                    v.Add(mid+rot*new Vector3(u,.105f*Mathf.Abs(u)+.076f*w*w,w)*size);
                    uv.Add(new Vector2(x+.42f*u,y+.42f*w));
                    tri.Add(start);tri.Add(start+1+j);tri.Add(start+1+(j+1)%points);
                }
            }
            return Make("Folded litter",v,uv,tri);
        }
        // Instanced, shallow mesh decals like the project's painted road wear.
        // A scuffed perimeter keeps the specular lobe inside the waterline.
        static Mesh Decal(int kind){
            var v=new List<Vector3>{Vector3.zero};var uv=new List<Vector2>{Vector2.one*.5f};var tri=new List<int>();
            const int count=40;
            for(int i=0;i<count;i++){
                float a=2*Mathf.PI*i/count;
                float r=.91f+.064f*Mathf.Sin(a*5)+.044f*Mathf.Sin(a*9+.3f);
                float x=Mathf.Sin(a)*r,z=Mathf.Cos(a)*r;
                if(kind==Rill)x+=.13f*Mathf.Sin(z*5);
                v.Add(new Vector3(x,0,z));uv.Add(new Vector2(.5f+.5f*x,.5f+.5f*z));
                tri.Add(0);tri.Add(i+1);tri.Add(1+(i+1)%count);
            }
            return Make("Gutter water",v,uv,tri);
        }
        static Mesh Make(string name,List<Vector3> v,List<Vector2> uv,List<int> tri){
            var m=new Mesh{name=name};
            m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tri,0);
            m.RecalculateNormals();m.RecalculateTangents();m.UploadMeshData(true);
            return m;
        }
        void BeginDraw(){
            foreach(var b in batches)b.used=0;
            cards.count=instances=calls=0;
            var cam=Valley.Cam;
            right=cam?cam.transform.right:Vector3.right;
            up=cam?cam.transform.up:Vector3.up;
            float value=Mathf.Lerp(1,.14f,Valley.Night);
            haze=new Color(.64f,.7f,.74f)*value;
            silver=new Color(.65f,.78f,.91f)*value;
        }
        void Submit(){
            if(Valley.Headless||!Valley.Cam)return;
            if(batches[Pool].used+batches[Rill].used>0){
                // Follow Rain9's street reflection setting, including the
                // softer finish on machines without the Wet18 probes.
                float rain=Shader.GetGlobalFloat(rainFinish);
                if(rain!=finish){
                    finish=rain;
                    waterInk.SetFloat(smoothness,Mathf.Lerp(.81f,.96f,finish/1.6f));
                }
            }
            var bounds=new Bounds(Valley.CamPos,Vector3.one*230);
            foreach(var b in batches){
                if(b.used==0)continue;
                var rp=new RenderParams(b.ink){camera=Valley.Cam,worldBounds=bounds,receiveShadows=true,
                    shadowCastingMode=ShadowCastingMode.Off,lightProbeUsage=LightProbeUsage.Off};
                Graphics.RenderMeshInstanced(rp,b.mesh,0,b.poses,b.used);
                calls++;
            }
            cards.Draw(bounds);
            if(cards.count>0)calls++;
        }
        void Stamp(int kind,Vector3 at,Quaternion rot,Vector3 size){
            var b=batches[kind];
            if(b.used>=b.poses.Length||size.x<.001f)return;
            b.poses[b.used++]=Matrix4x4.TRS(at,rot,size);
            instances++;
        }
        void Card(int tile,Vector3 at,Vector3 x,Vector3 y,float opacity){
            var colour=tile==Air?haze:silver;
            colour.a=Mathf.Clamp01(opacity);
            cards.Quad(tile,at-x-y,at+x-y,at-x+y,at+x+y,colour);
        }
    }
}
