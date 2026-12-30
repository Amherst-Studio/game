using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // Clothing, skin and hair variety made at start-up from the three traveler
    // atlases, and the pose-baked, decimated meshes of the mid and far tiers.
    internal sealed class FolkLooks
    {
        public static int Rigs=3,PerRig=11;   // twelve bodies and three looks with -folk9 (Folk9.cs)
        public const int Classic=6,WalkFrames=16,RunFrames=10,IdleFrames=3;
        public const int FirstRun=WalkFrames,FirstIdle=WalkFrames+RunFrames,BaseFrames=WalkFrames+RunFrames+IdleFrames;
        // Street life: phone, three talking gestures, two seated, then an umbrella walk and stand.
        public const int FirstPhone=BaseFrames,FirstTalk=FirstPhone+1,FirstSit=FirstTalk+3,FirstUmbrella=FirstSit+2,FirstPark=FirstUmbrella+WalkFrames+1,Frames=FirstPark+3;
        // materials[rig*PerRig+look][submesh]
        public readonly Material[][] materials=new Material[Rigs*PerRig][];
        public readonly Mesh[,,] meshes=new Mesh[Rigs,2,Frames];  // rig, lod (0 mid, 1 far), pose
        public int Triangles0,Triangles1;
        readonly List<Object> owned=new List<Object>();

        static Vector4 R(float x0,float y0,float x1,float y1)=>new Vector4(x0,y0,x1,y1); // atlas uv, v up
        // Jacket rectangles (A), trouser rectangles (B), skin (S), excluded (X), measured on the 512 px atlases.
        static readonly Vector4[][] jacket={
            new[]{R(.29f,.18f,.71f,.97f),R(0,.17f,.285f,.56f),R(.70f,.17f,1,.56f)},
            new[]{R(.19f,.12f,.815f,1),R(0,.455f,.19f,.73f),R(.815f,.455f,1,.73f)},
            new[]{R(.365f,.17f,.635f,.90f),R(0,.17f,.235f,.58f),R(.755f,.17f,1,.58f)}};
        static readonly Vector4[][] trousers={
            new[]{R(0,.575f,.285f,1),R(.715f,.575f,1,1)},
            new[]{R(0,.12f,.30f,.455f),R(.70f,.12f,1,.455f)},
            new[]{R(0,.58f,.30f,1),R(.70f,.58f,1,1)}};
        static readonly Vector4[][] hands={
            new[]{R(0,0,.245f,.17f),R(.76f,0,1,.17f),R(0,0,0,0)},
            new[]{R(0,.74f,.19f,1),R(.815f,.74f,1,1),R(.44f,.41f,.56f,.555f)},
            new[]{R(0,0,.22f,.165f),R(.78f,0,1,.165f),R(0,0,0,0)}};
        // Linear albedo of the new cloth. a: 0 keeps the original.
        static readonly Color[] cloth={
            new Color(.20f,.022f,.028f),new Color(.015f,.045f,.16f),new Color(.02f,.09f,.04f),new Color(.36f,.20f,.02f),
            new Color(.38f,.36f,.31f),new Color(.012f,.012f,.015f),new Color(.015f,.13f,.15f),new Color(.11f,.025f,.14f),
            new Color(.27f,.075f,.012f),new Color(.16f,.17f,.19f),new Color(.45f,.06f,.04f),new Color(.05f,.22f,.42f)};
        static readonly Color[] legs={
            new Color(.015f,.015f,.018f),new Color(.23f,.17f,.085f),new Color(.09f,.095f,.10f),new Color(.07f,.038f,.018f),new Color(.02f,.035f,.09f)};
        // Autumn coats for the added looks, and what is worn under the waist with them.
        static readonly Color[] autumn={
            new Color(.42f,.24f,.015f),new Color(.30f,.055f,.008f),new Color(.085f,.095f,.022f),new Color(.11f,.008f,.018f),
            new Color(.30f,.18f,.075f),new Color(.006f,.012f,.05f),new Color(.55f,.50f,.40f),new Color(.035f,.038f,.043f),
            new Color(.006f,.085f,.095f),new Color(.24f,.03f,.02f),new Color(.23f,.24f,.26f),new Color(.012f,.055f,.028f),
            new Color(.50f,.11f,.09f),new Color(.09f,.16f,.30f),new Color(.14f,.065f,.028f)};
        static readonly Color[] tones={Color.white,new Color(.62f,.50f,.42f),new Color(.30f,.21f,.16f),new Color(.86f,.76f,.66f)};
        static readonly Color[] hairs={
            new Color(.9f,.75f,.6f),new Color(5.5f,3.9f,1.7f),new Color(.45f,.45f,.5f),new Color(3.6f,1.4f,.55f),new Color(2.8f,2.8f,2.9f),new Color(2,1.3f,.75f)};

        // Read imported (possibly non-readable) textures only once per rig.
        sealed class Atlas {
            public readonly int size;
            public readonly Color32[] pixels;
            public readonly TextureWrapMode wrap;
            public Atlas(Texture source,bool head){
                size=Mathf.Min(source.width,head?512:1024);
                wrap=source.wrapMode;
                var active=RenderTexture.active;
                var rt=RenderTexture.GetTemporary(size,size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                var read=new Texture2D(size,size,TextureFormat.RGBA32,false);
                try{
                    Graphics.Blit(source,rt);
                    RenderTexture.active=rt;
                    read.ReadPixels(new Rect(0,0,size,size),0,0,false);
                    pixels=read.GetPixels32();
                }finally{
                    RenderTexture.active=active;
                    RenderTexture.ReleaseTemporary(rt);
                    Object.Destroy(read);
                }
            }
        }

        // Traveller prefabs still use TownLit. Copy their inputs without changing the player.
        static Material Lit(Material original){
            if(original.shader.name=="Universal Render Pipeline/Lit")return new Material(original);
            // Keep both shader variants in player builds via Resources.
            bool cutout=original.GetFloat("_AlphaClip")>.5f;
            var m=Valley.NewMaterial(cutout?"FolkTintHair":"FolkTint");
            m.mainTexture=original.mainTexture;
            m.color=original.color;
            m.SetFloat("_Smoothness",original.GetFloat("_Smoothness"));
            m.SetFloat("_Cull",original.GetFloat("_Cull"));
            var normal=original.GetTexture("_BumpMap");
            m.SetTexture("_BumpMap",normal);
            if(normal){
                m.SetFloat("_BumpScale",original.GetFloat("_BumpScale"));
                m.EnableKeyword("_NORMALMAP");
            }
            else m.DisableKeyword("_NORMALMAP");
            if(cutout)m.SetFloat("_Cutoff",original.GetFloat("_Cutoff"));
            return m;
        }
        static bool Inside(float u,float v,Vector4[] regions){
            foreach(var r in regions)if(u>=r.x&&u<=r.z&&v>=r.y&&v<=r.w)return true;
            return false;
        }

        public void Build(Material[][] originals,int count=Classic){
            for(int rig=0;rig<Rigs;rig++){
                var source=originals[rig];
                float meanA=.05f,meanB=.05f;
                var atlases=new Atlas[source.Length];
                for(int s=0;s<source.Length;s++){
                    var m=source[s];
                    var tex=m.mainTexture;
                    if(!tex||m.name.Contains("opacity"))continue;
                    atlases[s]=new Atlas(tex,m.name.Contains("head"));
                    if(m.name.Contains("body")){
                        meanA=Mathf.Max(.01f,Mean(tex,jacket[rig]));
                        meanB=Mathf.Max(.01f,Mean(tex,trousers[rig]));
                    }
                }
                for(int look=0;look<count;look++){
                    int id=rig*PerRig+look;
                    var set=materials[id]=new Material[source.Length];
                    var coat=look<Classic?cloth[(rig*5+look*7+1)%cloth.Length]:autumn[((look-Classic)*3+rig)%autumn.Length];
                    var leg=legs[(rig*2+look*3+(look<Classic?0:1))%legs.Length];
                    bool newLegs=look>=Classic||(look+rig)%3!=0;
                    // The third atlas is already dark skinned: vary it gently.
                    var tone=rig==2?(look%3==0?Color.white:look%3==1?new Color(1.3f,1.25f,1.2f):new Color(.78f,.74f,.72f))
                        :tones[(look+rig*2)%tones.Length];
                    var hair=hairs[(look*5+rig)%hairs.Length];
                    for(int s=0;s<source.Length;s++){
                        var original=source[s];
                        var copy=look==0?Lit(original):new Material(materials[rig*PerRig][s]);
                        copy.name=original.name+" folk "+look;
                        copy.enableInstancing=true;
                        owned.Add(copy);set[s]=copy;
                        if(look==0)continue;
                        if(original.name.Contains("opacity")){
                            copy.color=new Color(Mathf.Min(hair.r,3),Mathf.Min(hair.g,3),Mathf.Min(hair.b,3),1);
                            continue;
                        }
                        var atlas=atlases[s];
                        if(atlas==null)continue;
                        bool head=original.name.Contains("head");
                        int size=atlas.size;
                        var map=new Texture2D(size,size,TextureFormat.RGBA32,true){
                            filterMode=FilterMode.Trilinear,anisoLevel=4,wrapMode=atlas.wrap,name=copy.name};
                        owned.Add(map);
                        var pixels=map.GetPixelData<Color32>(0);
                        // Apply the old atlas masks in linear space, leaving face details and gutters alone.
                        System.Threading.Tasks.Parallel.For(0,size,y=>{
                            float v=(y+.5f)/size;
                            for(int x=0;x<size;x++){
                                float u=(x+.5f)/size;
                                int i=y*size+x;
                                var src=atlas.pixels[i];
                                Color c=((Color)src).linear;
                                float lum=.2126f*c.r+.7152f*c.g+.0722f*c.b;
                                if(head){
                                    if(u<=.36f&&v<=.44f){pixels[i]=src;continue;}
                                    bool scalp=v>=.45f&&(v>=.74f||u<=.17f||u>=.83f);
                                    float h=scalp?Mathf.SmoothStep(1,0,(lum-.03f)/.055f):0;
                                    c=Color.Lerp(c*tone,hair*lum,h);
                                }else if(Inside(u,v,hands[rig]))c*=tone;
                                else if(Inside(u,v,trousers[rig])){
                                    if(!newLegs){pixels[i]=src;continue;}
                                    c=leg*Mathf.Min(lum/meanB,3);
                                }else if(Inside(u,v,jacket[rig])&&!(rig==2&&u>=.29f&&u<=.71f&&v>=.89f))
                                    c=coat*Mathf.Min(lum/meanA,3);
                                else{pixels[i]=src;continue;}
                                Color32 tinted=c.gamma;
                                tinted.a=src.a;
                                pixels[i]=tinted;
                            }
                        });
                        map.Apply(true,true);
                        copy.mainTexture=map;
                    }
                }
            }
        }
        // Mean linear luminance of the atlas inside some rectangles.
        static float Mean(Texture tex,Vector4[] rects){
            if(!tex)return .05f;
            var active=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(64,64,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex,rt);
            RenderTexture.active=rt;
            var read=new Texture2D(64,64,TextureFormat.RGBA32,false);
            read.ReadPixels(new Rect(0,0,64,64),0,0);read.Apply(false);
            var pixels=read.GetPixels32();
            RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Object.Destroy(read);
            double sum=0;int n=0;
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){
                var uv=new Vector2((x+.5f)/64,(y+.5f)/64);
                bool inside=false;
                foreach(var r in rects)if(uv.x>r.x&&uv.x<r.z&&uv.y>r.y&&uv.y<r.w){inside=true;break;}
                if(!inside)continue;
                Color c=((Color)pixels[y*64+x]).linear;
                float l=.2126f*c.r+.7152f*c.g+.0722f*c.b;
                if(l<.003f)continue; // atlas gutters
                sum+=l;n++;
            }
            return n==0?.05f:(float)(sum/n);
        }

        // ---- decimation -------------------------------------------------
        // One vertex-clustering map per rig and tier, applied to every pose so
        // all frames share their topology.
        public sealed class Reduction {
            int[] map,rep;           // source vertex -> cluster; cluster -> representative source vertex
            int[] weight;
            int[][] triangles;
            Vector2[] uv;
            Vector3[] p,n;Vector4[] t;
            public int Count;
            public int TriangleCount{get{int c=0;foreach(var s in triangles)c+=s.Length;return c/3;}}
            // cell: cluster edge in metres per submesh, 0 keeps that submesh whole.
            public Reduction(Vector3[] pose,Vector2[] uvs,int[][] subs,float[] cell,int tiles=10,bool[] collar175=null){
                map=new int[pose.Length];for(int i=0;i<map.Length;i++)map[i]=-1;
                var keys=new Dictionary<(int,int,int,int,int,int),int>(8192);
                var reps=new List<int>(8192);
                triangles=new int[subs.Length][];
                for(int s=0;s<subs.Length;s++){
                    var list=new List<int>(subs[s].Length);
                    var seen=new HashSet<(int,int,int)>();
                    for(int k=0;k<subs[s].Length;k+=3){
                        int a=Cluster(subs[s][k],s),b=Cluster(subs[s][k+1],s),c=Cluster(subs[s][k+2],s);
                        if(a==b||b==c||a==c)continue;
                        if(cell[s]>0&&!seen.Add((a,b,c)))continue;
                        list.Add(a);list.Add(b);list.Add(c);
                    }
                    triangles[s]=list.ToArray();
                }
                int Cluster(int v,int s){
                    if(map[v]>=0)return map[v];
                    var q=pose[v];var w=uvs[v];float size=collar175!=null&&collar175[v]?0:cell[s];
                    var key=size>0?(s,Mathf.FloorToInt(q.x/size),Mathf.FloorToInt(q.y/size),Mathf.FloorToInt(q.z/size),
                        Mathf.FloorToInt(w.x*tiles),Mathf.FloorToInt(w.y*tiles)):(s,v,-1,-1,-1,-1);
                    if(!keys.TryGetValue(key,out int id)){id=reps.Count;keys.Add(key,id);reps.Add(v);}
                    return map[v]=id;
                }
                Count=reps.Count;rep=reps.ToArray();
                weight=new int[Count];for(int i=0;i<map.Length;i++)if(map[i]>=0)weight[map[i]]++;
                uv=new Vector2[Count];for(int i=0;i<Count;i++)uv[i]=uvs[rep[i]];
                p=new Vector3[Count];n=new Vector3[Count];t=new Vector4[Count];
            }
            // Bake the reduced skin directly so the other poses never need full-size copies.
            internal Mesh Skin105(Mesh source){
                var mesh=new Mesh{name="Fall pose source"};
                var vertices=source.vertices;var normals=source.normals;var tangents=source.tangents;
                var weights=source.boneWeights;var reduced=new BoneWeight[Count];
                for(int i=0;i<Count;i++){
                    int j=rep[i];
                    p[i]=vertices[j];n[i]=normals[j];t[i]=tangents[j];reduced[i]=weights[j];
                }
                mesh.vertices=p;mesh.normals=n;mesh.tangents=t;mesh.uv=uv;
                mesh.bindposes=source.bindposes;mesh.boneWeights=reduced;
                mesh.subMeshCount=triangles.Length;
                for(int s=0;s<triangles.Length;s++)mesh.SetTriangles(triangles[s],s,false);
                mesh.RecalculateBounds();
                return mesh;
            }
            public Mesh Apply(Vector3[] vertices,Vector3[] normals,Vector4[] tangents){
                System.Array.Clear(p,0,Count);System.Array.Clear(n,0,Count);
                for(int i=0;i<map.Length;i++){int c=map[i];if(c<0)continue;p[c]+=vertices[i];n[c]+=normals[i];}
                for(int c=0;c<Count;c++){
                    p[c]/=weight[c];
                    n[c]=n[c].sqrMagnitude>.04f?n[c].normalized:normals[rep[c]];
                    t[c]=tangents[rep[c]];
                }
                var mesh=new Mesh{name="Folk pose"};
                if(Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices=p;mesh.normals=n;mesh.tangents=t;mesh.uv=uv;
                mesh.subMeshCount=triangles.Length;
                for(int s=0;s<triangles.Length;s++)mesh.SetTriangles(triangles[s],s,false);
                mesh.RecalculateBounds();mesh.UploadMeshData(true);
                return mesh;
            }
        }
        public void Own(Mesh mesh)=>owned.Add(mesh);
        internal void Own104(Object asset)=>owned.Add(asset);
        public void Dispose(){
            foreach(var o in owned)if(o){if(o is RenderTexture rt)rt.Release();Object.Destroy(o);}
            owned.Clear();
        }
    }
}
