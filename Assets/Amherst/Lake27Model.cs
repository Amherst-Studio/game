using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // The boat, the moored boats and the floating dock: StreamingAssets/Amherst/lake/<name>.bin (LKB1), one pair of
    // pictures for all of them. A model is ordinary GameObjects under a LODGroup; every copy shares the meshes.
    sealed class Lake27Model
    {
        struct Piece{internal int part,look;internal Mesh mesh;}
        readonly string name;
        readonly Material[] looks;
        readonly string[] parts;
        readonly int[] parent;
        readonly Vector3[] pivot;
        readonly Piece[][] levels;

        internal static string Folder=>Path.Combine(Application.streamingAssetsPath,"Amherst","lake");
        // Null when the file is absent or broken; the rest of the lake does without it.
        internal static Lake27Model Load(string name,Texture2D colours,Texture2D bumps){
            string file=Path.Combine(Folder,name+".bin");
            if(!File.Exists(file)){Debug.LogError("AMHERST lake absent: "+name+".bin");return null;}
            try{return new Lake27Model(name,File.ReadAllBytes(file),colours,bumps);}
            catch(Exception e){Debug.LogException(e);return null;}
        }
        internal static Texture2D Picture(string name,bool linear){
            var t=new Texture2D(2,2,TextureFormat.RGBA32,true,linear){name="Lake "+name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4};
            try{
                double start=Time.realtimeSinceStartupAsDouble;
                if(!ImageConversion.LoadImage(t,File.ReadAllBytes(Path.Combine(Folder,name+".png")),false))throw new InvalidDataException(name+".png");
                double decoded=Time.realtimeSinceStartupAsDouble;
                t.Compress(true);t.Apply(false,true);
                if(Valley.Testing)Debug.Log($"AMHERST lake36 {name} read+decode={(decoded-start)*1000:F2}ms compress+apply={(Time.realtimeSinceStartupAsDouble-decoded)*1000:F2}ms");
                return t;
            }catch(Exception e){UnityEngine.Object.Destroy(t);Debug.LogException(e);return null;}
        }
        Lake27Model(string name,byte[] data,Texture2D colours,Texture2D bumps){
            this.name=name;
            using var r=new BinaryReader(new MemoryStream(data));
            if(r.ReadUInt32()!=0x31424b4c)throw new InvalidDataException("Expected LKB1");
            string Text()=>Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));
            Vector3 Point()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            looks=new Material[r.ReadByte()];
            for(int i=0;i<looks.Length;i++){
                var m=looks[i]=Valley.NewMaterial("Lit");
                m.name="Lake "+Text();
                m.SetTexture("_BaseMap",colours);
                m.SetFloat("_Metallic",r.ReadSingle());m.SetFloat("_Smoothness",r.ReadSingle());
                float bump=r.ReadSingle();
                if(bump>0){m.SetTexture("_BumpMap",bumps);m.SetFloat("_BumpScale",bump);m.EnableKeyword("_NORMALMAP");}
                m.SetColor("_BaseColor",new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),1).gamma);
            }
            int n=r.ReadByte();parts=new string[n];parent=new int[n];pivot=new Vector3[n];
            for(int i=0;i<n;i++){parts[i]=Text();parent[i]=r.ReadSByte();pivot[i]=Point();}
            levels=new Piece[r.ReadByte()][];
            for(int l=0;l<levels.Length;l++){
                var level=levels[l]=new Piece[r.ReadUInt16()];
                for(int k=0;k<level.Length;k++){
                    int part=r.ReadByte(),look=r.ReadByte();
                    var at=new Vector3[r.ReadUInt32()];var order=new int[r.ReadUInt32()];
                    var normal=new Vector3[at.Length];var uv=new Vector2[at.Length];
                    for(int i=0;i<at.Length;i++)at[i]=Point();
                    for(int i=0;i<at.Length;i++)normal[i]=Point();
                    for(int i=0;i<at.Length;i++)uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    for(int i=0;i<order.Length;i++)order[i]=r.ReadUInt16();
                    if(name=="dock"&&l==0&&look==1)(at,normal,uv,order)=View133Deck(at,normal,uv,order);
                    var mesh=new Mesh{name=$"Lake {name} {parts[part]} {l}",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                    mesh.vertices=at;mesh.normals=normal;mesh.uv=uv;mesh.triangles=order;
                    mesh.RecalculateTangents();mesh.RecalculateBounds();mesh.UploadMeshData(true);
                    level[k]=new Piece{part=part,look=look,mesh=mesh};
                }
            }
        }
        // Each tread used the same narrow strip of grain. Cut flush heads into its top,
        // keeping the original bevel, gaps and shorter boards around the landing corners.
        static (Vector3[],Vector3[],Vector2[],int[]) View133Deck(Vector3[] at,Vector3[] normals,Vector2[] uv,int[] order){
            int original=order.Length;
            bool Top(int i){
                int a=order[i];
                return i+5<original&&normals[a].y>.99f&&Mathf.Abs(at[a].y-.3025f)<.0001f&&
                    order[i+1]==a+2&&order[i+2]==a+1&&order[i+3]==a&&order[i+4]==a+3&&order[i+5]==a+2;
            }
            int count=0;
            for(int i=0;i<order.Length;i+=3)if(Top(i))count++;
            int vertex=at.Length,index=order.Length;
            Array.Resize(ref at,vertex+count*40);Array.Resize(ref normals,at.Length);
            Array.Resize(ref uv,at.Length);Array.Resize(ref order,index+count*60);
            for(int i=0;i<original;i+=3){
                if(!Top(i))continue;
                int a=order[i];
                var lo=at[a];var hi=at[a+2];
                float left=lo.x+.068f,right=hi.x-.068f,z=(lo.z+hi.z)*.5f;
                float seed=Valley.Hash01(a,133),grain=.014f+.207f*seed;
                float wear=.13f+.13f*Valley.Hash01(a,134);
                // Reuse the original four corners and indices for the first strip.
                Quad(a,lo.x,left-.009f,lo.z,hi.z,.034f+.08f*seed,.19f,.016f,.012f);
                Head(left);
                Strip(left+.009f,-wear,grain);
                // Sample the scuffed off-white patch above the ribbed stock.
                if(seed>.62f)Face(-wear,wear,lo.z,hi.z,.04f+.32f*seed,.47f,.018f,.07f);
                else Strip(-wear,wear,.151f+.062f*seed);
                Strip(wear,right-.009f,grain);
                Head(right);
                Strip(right+.009f,hi.x,.029f+.073f*seed);

                void Strip(float x,float to,float u)=>Face(x,to,lo.z,hi.z,u,.25f+x*.16f,.016f,(to-x)*.16f);
                void Head(float x){
                    Face(x-.009f,x+.009f,lo.z,z-.009f,grain,.24f,.006f,.003f);
                    Face(x-.009f,x+.009f,z-.009f,z+.009f,.27f,.392f,.004f,.004f);
                    Face(x-.009f,x+.009f,z+.009f,hi.z,grain+.01f,.24f,.006f,.003f);
                }
                void Face(float x,float to,float from,float far,float u,float v,float du,float dv){
                    Quad(vertex,x,to,from,far,u,v,du,dv);
                    order[index++]=vertex;order[index++]=vertex+2;order[index++]=vertex+1;
                    order[index++]=vertex;order[index++]=vertex+3;order[index++]=vertex+2;
                    vertex+=4;
                }
                void Quad(int first,float x,float to,float from,float far,float u,float v,float du,float dv){
                    for(int j=0;j<4;j++){
                        bool high=j==1||j==2;
                        at[first+j]=new Vector3(high?to:x,lo.y,j<2?from:far);
                        normals[first+j]=Vector3.up;
                        uv[first+j]=new Vector2(j<2?u:u+du,high?v+dv:v);
                    }
                }
            }
            return (at,normals,uv,order);
        }
        // One copy: the whole model, or only one of its parts (a piece of dock). "found" gets the moving parts by name.
        internal GameObject Make(Transform home,string only=null,Dictionary<string,Transform> found=null,params float[] sizes){
            var root=new GameObject("Lake "+(only??name));
            root.transform.SetParent(home,false);
            var stand=new Transform[parts.Length];
            for(int i=0;i<parts.Length;i++){
                if(only!=null&&parts[i]!=only)continue;
                var t=stand[i]=new GameObject(parts[i]).transform;
                bool top=only!=null||parent[i]<0;
                t.SetParent(top?root.transform:stand[parent[i]],false);
                t.localPosition=only!=null?Vector3.zero:top?pivot[i]:pivot[i]-pivot[parent[i]];
                if(found!=null)found[parts[i]]=t;
            }
            var lods=new LOD[levels.Length];
            for(int l=0;l<levels.Length;l++){
                var views=new List<Renderer>();
                foreach(var piece in levels[l]){
                    if(!stand[piece.part])continue;
                    var go=new GameObject("lod "+l);
                    go.transform.SetParent(stand[piece.part],false);
                    go.AddComponent<MeshFilter>().sharedMesh=piece.mesh;
                    var view=go.AddComponent<MeshRenderer>().Unbounced();
                    view.sharedMaterial=looks[piece.look];
                    view.shadowCastingMode=l<2?ShadowCastingMode.On:ShadowCastingMode.Off;
                    views.Add(view);
                }
                lods[l]=new LOD(l<sizes.Length?sizes[l]:l==0?.18f:l==1&&levels.Length>2?.05f:.006f,views.ToArray());
                if(name=="dock")lods[l].fadeTransitionWidth=l==0?.035f:.006f;
            }
            var group=root.AddComponent<LODGroup>();
            if(name=="dock")group.fadeMode=LODFadeMode.CrossFade;
            group.SetLODs(lods);group.RecalculateBounds();
            if(found!=null)Blur129.Track(root.transform);
            return root;
        }
        // Use the real vertex layout and both normal-map states on the warm-up camera.
        internal void Warm36(Action<Mesh,Material> add){
            int seen=0;
            foreach(var piece in levels[0]){
                var look=looks[piece.look];
                int bit=look.IsKeywordEnabled("_NORMALMAP")?2:1;
                if((seen&bit)!=0)continue;
                seen|=bit;
                add(piece.mesh,look);
            }
        }
        internal void Release(){
            foreach(var level in levels)foreach(var piece in level)UnityEngine.Object.Destroy(piece.mesh);
            foreach(var look in looks)UnityEngine.Object.Destroy(look);
        }
    }
}
