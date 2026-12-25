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
        public const int FirstPhone=BaseFrames,FirstTalk=FirstPhone+1,FirstSit=FirstTalk+3,FirstUmbrella=FirstSit+2,Frames=FirstUmbrella+WalkFrames+1;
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

        public bool Build(Material[][] originals,int count=Classic){
            var shader=Valley.Template("FolkTint");
            bool tint=shader!=null&&shader.shader!=null&&shader.shader.name=="Amherst/Fx/FolkTint"&&shader.shader.isSupported;
            if(!tint)Debug.LogWarning("AMHERST folk tint shader unavailable: original clothes only");
            var blit=tint?new Material(shader){hideFlags=HideFlags.HideAndDontSave}:null;
            for(int rig=0;rig<Rigs;rig++){
                var source=originals[rig];
                Color mean=Color.gray;float meanA=.05f,meanB=.05f;
                if(tint)foreach(var m in source)if(m.name.Contains("body")){
                    var tex=m.GetTexture("_BaseColorMap");
                    meanA=Mean(tex,jacket[rig]);meanB=Mean(tex,trousers[rig]);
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
                        if(look==0||!tint){set[s]=original;continue;}
                        var copy=new Material(original){enableInstancing=true,name=original.name+" folk "+look};
                        owned.Add(copy);set[s]=copy;
                        if(original.name.Contains("opacity")){
                            copy.SetColor("_BaseColor",new Color(Mathf.Min(hair.r,3),Mathf.Min(hair.g,3),Mathf.Min(hair.b,3),1));
                            continue;
                        }
                        var atlas=original.GetTexture("_BaseColorMap");
                        if(!atlas)continue;
                        bool head=original.name.Contains("head");
                        blit.SetFloat("_Head",head?1:0);
                        blit.SetVector("_A0",jacket[rig][0]);blit.SetVector("_A1",jacket[rig][1]);blit.SetVector("_A2",jacket[rig][2]);
                        blit.SetVector("_B0",trousers[rig][0]);blit.SetVector("_B1",trousers[rig][1]);
                        blit.SetVector("_S0",hands[rig][0]);blit.SetVector("_S1",hands[rig][1]);blit.SetVector("_S2",hands[rig][2]);
                        blit.SetVector("_X0",head?R(0,0,.36f,.44f):rig==2?R(.29f,.89f,.71f,1):R(0,0,0,0));
                        blit.SetVector("_TintA",new Vector4(coat.r,coat.g,coat.b,1/Mathf.Max(.01f,meanA)));
                        blit.SetVector("_TintB",newLegs?new Vector4(leg.r,leg.g,leg.b,1/Mathf.Max(.01f,meanB)):Vector4.zero);
                        blit.SetVector("_Tone",new Vector4(tone.r,tone.g,tone.b,1));
                        blit.SetVector("_Hair",new Vector4(hair.r,hair.g,hair.b,1));
                        int size=head?512:1024;
                        var rt=new RenderTexture(size,size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){
                            useMipMap=true,autoGenerateMips=false,filterMode=FilterMode.Trilinear,anisoLevel=4,wrapMode=atlas.wrapMode,name=copy.name};
                        rt.Create();owned.Add(rt);
                        var active=RenderTexture.active;
                        Graphics.Blit(atlas,rt,blit,0);
                        rt.GenerateMips();
                        RenderTexture.active=active;
                        copy.SetTexture("_BaseColorMap",rt);
                    }
                }
            }
            if(blit)Object.Destroy(blit);
            return tint;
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
            public Reduction(Vector3[] pose,Vector2[] uvs,int[][] subs,float[] cell){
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
                    var q=pose[v];var w=uvs[v];float size=cell[s];
                    var key=size>0?(s,Mathf.FloorToInt(q.x/size),Mathf.FloorToInt(q.y/size),Mathf.FloorToInt(q.z/size),
                        Mathf.FloorToInt(w.x*10),Mathf.FloorToInt(w.y*10)):(s,v,-1,-1,-1,-1);
                    if(!keys.TryGetValue(key,out int id)){id=reps.Count;keys.Add(key,id);reps.Add(v);}
                    return map[v]=id;
                }
                Count=reps.Count;rep=reps.ToArray();
                weight=new int[Count];for(int i=0;i<map.Length;i++)if(map[i]>=0)weight[map[i]]++;
                uv=new Vector2[Count];for(int i=0;i<Count;i++)uv[i]=uvs[rep[i]];
                p=new Vector3[Count];n=new Vector3[Count];t=new Vector4[Count];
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
        public void Dispose(){
            foreach(var o in owned)if(o){if(o is RenderTexture rt)rt.Release();Object.Destroy(o);}
            owned.Clear();
        }
    }
}
