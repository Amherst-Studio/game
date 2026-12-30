using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

// Factions28: clothes. Twelve outfits, made during loading: a copy of the body's first colour sheet with the group's
// shirt (Resources/Factions28) over the shirt quarter and work trousers. The sheets are Epic's and stay out
// of Git; only the two shirts are ours. Until an outfit is there, a member wears what anybody wears.
// The outfits have no alpha (half the memory): the sheet's own smoothness becomes one value for the whole body.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The four existing cuts of the Patrol work trousers and boots, by roster slot.
        static readonly int[] factions28Cut={0,3,0,3,3,3,1,0,0,2,1,2};
        Mesh[] factions28Work;
        Material[][] factions28Close;
        Material[][] factions28Outfits;
        readonly int[] factions28OutfitRig=new int[12];
        readonly List<Object> factions28Clothes=new List<Object>(24);
        const int factions28Sheet=512;

        void Factions28LooksStart(){                                           // during loading: make the outfits here
            if(!folkReady||folkLooks==null||people20==null||Valley.Headless||factions28Outfits!=null)return;
            float began=Time.realtimeSinceStartup;
            int made=0;
            try{
                var shirts=new Color32[2][];
                shirts[0]=Factions28Read("Factions28/overdues");
                shirts[1]=Factions28Read("Factions28/gravel");
                factions28Outfits=new Material[12][];
                factions28Close=new Material[12][];
                var people=people20.source.people;
                factions28Work=new Mesh[people.Length];
                var cuts=new SkinnedMeshRenderer[4];
                for(int c=0;c<cuts.Length;c++)
                    cuts[c]=Array.Find(Resources.Load<GameObject>("People20/Officer"+c).GetComponentsInChildren<SkinnedMeshRenderer>(true),
                        s=>s.name.EndsWith("_near_uniform",StringComparison.Ordinal));
                Array.Fill(factions28OutfitRig,-1);
                for(int m=0;m<12;m++){
                    int rig=-1;
                    for(int i=0;i<people.Length;i++)if(people[i].prefab.name==factions28Names[m]){rig=i;break;}
                    var shirt=shirts[m/6];
                    if(rig<0||shirt==null||people[rig].looks.Length==0)continue;
                    // Repeated roster slots wear the same shirt on the same body.
                    int prior=Array.IndexOf(factions28OutfitRig,rig,m/6*6,m%6);
                    if(prior>=0){
                        factions28Close[m]=factions28Close[prior];factions28Outfits[m]=factions28Outfits[prior];
                        factions28OutfitRig[m]=rig;made++;continue;
                    }
                    var source=people[rig].looks[0];
                    var map=source?source.GetTexture("_BaseMap"):null;
                    var sheet=map?Factions28Pixels(map,factions28Sheet):null;
                    if(sheet==null)continue;
                    var cut=cuts[factions28Cut[m]];
                    if(!factions28Work[rig]){
                        factions28Work[rig]=Factions28Tailor(people[rig].prefab.GetComponent<People20Rig>().skin,cut,source);
                        factions28Clothes.Add(factions28Work[rig]);
                    }
                    var cloth=Factions28Dress(sheet,shirt);
                    cloth.name="Factions28 sheet "+m;
                    var material=new Material(source){name="Factions28 clothes "+m};
                    material.SetTexture("_BaseMap",cloth);
                    material.SetFloat("_Smoothness",.18f);
                    if(material.HasProperty("_MainTex"))material.SetTexture("_MainTex",cloth);
                    factions28Clothes.Add(cloth);factions28Clothes.Add(material);
                    var set=(Material[])folkLooks.materials[rig*FolkLooks.PerRig].Clone();
                    for(int s=0;s<set.Length;s++)set[s]=material;
                    factions28Close[m]=new[]{material,cut.sharedMaterial};
                    factions28Outfits[m]=set;factions28OutfitRig[m]=rig;made++;
                }
            }catch(Exception e){Debug.LogException(e);}
            Debug.Log($"AMHERST factions28 clothes: {made} of 12 outfits in {(Time.realtimeSinceStartup-began)*1000:F0} ms");
        }
        static Color32[] Factions28Read(string name){
            var texture=Resources.Load<Texture2D>(name);
            if(!texture){Debug.LogError("AMHERST factions28: Resources/"+name+" is missing");return null;}
            var pixels=Factions28Pixels(texture,factions28Sheet/2);
            Resources.UnloadAsset(texture);
            return pixels;
        }
        // Any texture's pixels at a size, bottom row first, in the sRGB values it was drawn with.
        static Color32[] Factions28Pixels(Texture source,int size){
            var active=RenderTexture.active;
            var target=RenderTexture.GetTemporary(size,size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var read=new Texture2D(size,size,TextureFormat.RGBA32,false);
            try{
                Graphics.Blit(source,target);
                RenderTexture.active=target;
                read.ReadPixels(new Rect(0,0,size,size),0,0,false);
                return read.GetPixels32();
            }finally{
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(read);
            }
        }
        // Mirrored leg islands in People20's body quarter. Follow the gap below the hands.
        static bool Factions28Leg(float u,float v){
            float x=Mathf.Min(u,.5f-u);
            return x>=0&&v<(x<.03f?.313f:x<.06f?.317f:x<.085f?.324f:x<.10f?.307f:.275f);
        }
        // Keep the civilian head, hands and shirt. Rebind only the trousers and boots
        // to this person's skeleton, once per body. All four cuts use the same atlas.
#if AMHERST_TESTS
        static float factions28Cloth=float.PositiveInfinity;                    // square meters of the smallest pair of trousers with boots
#endif
        static Mesh Factions28Tailor(SkinnedMeshRenderer body,SkinnedMeshRenderer cut,Material shirt){
            var a=body.sharedMesh;var b=cut.sharedMesh;
            // Keep only vertices referenced after replacing the civilian legs.
            var points=new List<Vector3>();var normals=new List<Vector3>();
            // URP Lit needs tangents for normal, height and detail maps.
            static bool NeedsTangents(Material m)=>m.HasProperty("_Grazing")||m.IsKeywordEnabled("_NORMALMAP")||   // SkinLit always reads bumps
                m.IsKeywordEnabled("_PARALLAXMAP")
                ||m.IsKeywordEnabled("_DETAIL_MULX2")||m.IsKeywordEnabled("_DETAIL_SCALED");
            var tangents=NeedsTangents(shirt)||NeedsTangents(cut.sharedMaterial)?new List<Vector4>():null;
            var uv=new List<Vector2>();
            var weights=new List<BoneWeight>();
            var av=a.vertices;var an=a.normals;var atg=tangents!=null?a.tangents:null;var au=a.uv;var aw=a.boneWeights;
            var kept=new int[av.Length];
            int Upper(int j){
                if(kept[j]==0){
                    points.Add(av[j]);normals.Add(an[j]);tangents?.Add(atg[j]);uv.Add(au[j]);weights.Add(aw[j]);
                    kept[j]=points.Count;
                }
                return kept[j]-1;
            }
            var upper=new List<int>();var lower=new List<int>();
            var tris=a.triangles;
            for(int i=0;i<tris.Length;i+=3){
                var p=au[tris[i]];
                if(Factions28Leg(p.x,p.y)||p.x>.5f&&p.x<.75f&&p.y>.25f&&p.y<.5f||p.x>.75f&&p.y<.25f)continue;
                upper.Add(Upper(tris[i]));upper.Add(Upper(tris[i+1]));upper.Add(Upper(tris[i+2]));
            }
            var bones=body.bones;var src=cut.bones;
            var bind=a.bindposes;var from=b.bindposes;
            var map=new int[src.Length];var fit=new Matrix4x4[src.Length];
            for(int i=0;i<src.Length;i++){
                map[i]=Array.FindIndex(bones,t=>t.name==src[i].name);
                if(map[i]<0)continue;
                // The officers' bones count in centimeters under a node 100 times as large, the civilians' in meters.
                // Without the ratio the trousers shrink to threads along the bones.
                float units=src[i].lossyScale.x/bones[map[i]].lossyScale.x;
                fit[i]=bind[map[i]].inverse*Matrix4x4.Scale(Vector3.one*units)*from[i];
            }
            var v=b.vertices;var n=b.normals;var t=tangents!=null?b.tangents:null;var u=b.uv;var w=b.boneWeights;
            var used=new int[v.Length];
            int Append(int i){
                if(used[i]!=0)return used[i];
                var bw=w[i];Vector3 at=Vector3.zero,face=Vector3.zero,along=Vector3.zero;
                int Joint(int j,float weight){
                    if(weight==0)return 0;
                    if(map[j]<0)throw new InvalidOperationException("Missing workwear joint "+src[j].name);
                    at+=fit[j].MultiplyPoint3x4(v[i])*weight;
                    face+=fit[j].MultiplyVector(n[i])*weight;
                    if(t!=null)along+=fit[j].MultiplyVector(t[i])*weight;
                    return map[j];
                }
                bw.boneIndex0=Joint(bw.boneIndex0,bw.weight0);bw.boneIndex1=Joint(bw.boneIndex1,bw.weight1);
                bw.boneIndex2=Joint(bw.boneIndex2,bw.weight2);bw.boneIndex3=Joint(bw.boneIndex3,bw.weight3);
                used[i]=points.Count;
                points.Add(at);normals.Add(face.normalized);uv.Add(u[i]);weights.Add(bw);
                if(t!=null){along.Normalize();tangents.Add(new Vector4(along.x,along.y,along.z,t[i].w));}
                return used[i];
            }
            Vector3 JointAt(string name)=>from[Array.FindIndex(src,j=>j.name==name)].inverse.MultiplyPoint3x4(Vector3.zero);
            var ankle=(JointAt("foot_l")+JointAt("foot_r"))*.5f;
            var up=JointAt("pelvis")-ankle;
            tris=b.triangles;
            for(int i=0;i<tris.Length;i+=3){
                int j=tris[i];
                bool trousers=u[j].x>.5f&&u[j].y>.5f;
                if(!trousers&&Vector3.Dot(v[j]-ankle,up)>.3f*up.sqrMagnitude)continue;
                lower.Add(Append(j));lower.Add(Append(tris[i+1]));lower.Add(Append(tris[i+2]));
            }
#if AMHERST_TESTS
            float area=0;
            for(int i=0;i<lower.Count;i+=3)
                area+=.5f*Vector3.Cross(points[lower[i+1]]-points[lower[i]],points[lower[i+2]]-points[lower[i]]).magnitude;
            factions28Cloth=Mathf.Min(factions28Cloth,area);
#endif
            var mesh=new Mesh{name="Work clothes "+a.name};
            mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
            if(tangents!=null)mesh.SetTangents(tangents);
            mesh.bindposes=bind;mesh.boneWeights=weights.ToArray();mesh.subMeshCount=2;
            mesh.SetTriangles(upper,0);mesh.SetTriangles(lower,1);
            mesh.UploadMeshData(false); // Keep the head readable until its first close-up.
            return mesh;
        }
        void Factions28Fit(Folk f,SkinnedMeshRenderer skin){
            bool dressed=Factions28Dressed(f);
            skin.sharedMesh=dressed?factions28Work[f.rig]:folk9Prefabs[f.rig].GetComponent<People20Rig>().skin.sharedMesh;
            skin.sharedMaterials=dressed?factions28Close[f.faction28-1]:Factions28Set(f);
        }
        static Texture2D Factions28Dress(Color32[] sheet,Color32[] shirt){
            const int size=factions28Sheet,half=size/2,quarter=size/4;
            var linear=new float[256];
            for(int i=0;i<256;i++)linear[i]=Mathf.GammaToLinearSpace(i/255f);
            var gamma=new byte[4097];
            for(int i=0;i<gamma.Length;i++)gamma[i]=(byte)Mathf.RoundToInt(255*Mathf.LinearToGammaSpace(i/4096f));
            byte Back(float v)=>gamma[(int)(Mathf.Clamp01(v)*4096)];
            float Light(Color32 c)=>.2126f*linear[c.r]+.7152f*linear[c.g]+.0722f*linear[c.b];
            float Mean(int x0,int y0,int x1,int y1){
                float sum=0;int n=0;
                for(int y=y0;y<y1;y+=4)for(int x=x0;x<x1;x+=4){sum+=Light(sheet[y*size+x]);n++;}
                return Mathf.Max(.01f,sum/n);
            }
            var pixels=(Color32[])sheet.Clone();
            // The shirt quarter is top right. The folds of the old cloth stay: its light over its mean.
            float cloth=Mean(half+20,half+16,half+120,half+126);
            for(int y=0;y<half;y++)for(int x=0;x<half;x++){
                var c=shirt[y*half+x];
                if(c.a==0)continue;
                int k=(half+y)*size+half+x;
                var s=sheet[k];
                float fold=Mathf.Clamp(Light(s)/cloth,.45f,1.3f),a=c.a/255f;
                pixels[k]=new Color32(Back(linear[c.r]*fold*a+linear[s.r]*(1-a)),
                    Back(linear[c.g]*fold*a+linear[s.g]*(1-a)),Back(linear[c.b]*fold*a+linear[s.b]*(1-a)),s.a);
            }
            // Distant baked poses share a single civilian mesh. Continue the cloth to the ankles.
            float worn=Mean(half+9,quarter+9,half+119,quarter+119);
            for(int y=0;y<half;y++)for(int x=0;x<size;x++){
                int k=y*size+x;
                bool shorts=x>=half&&x<half+quarter&&y>=quarter;
                bool shoe=x>=half+quarter&&y<quarter;
                if(!shorts&&!shoe&&!Factions28Leg((x+.5f)/size,(y+.5f)/size))continue;
                float fold=shorts?Mathf.Clamp(Light(sheet[k])/worn,.5f,1.6f):shoe?.5f:1;
                pixels[k]=new Color32(Back(.022f*fold),Back(.023f*fold),Back(.027f*fold),255);
            }
            var texture=new Texture2D(size,size,TextureFormat.RGB24,true){wrapMode=TextureWrapMode.Clamp,anisoLevel=4};
            texture.SetPixels32(pixels);
            texture.Apply(true);
            texture.Compress(true);
            texture.Apply(false,true);
            return texture;
        }
        void Factions28LooksReset(){}                                          // any teleport
        void Factions28LooksDispose(){                                         // free what Start made
            foreach(var made in factions28Clothes)if(made)Destroy(made);
            factions28Clothes.Clear();factions28Outfits=null;factions28Close=null;factions28Work=null;
        }
        // The member's own outfit, if there is one and it was cut for this body.
        bool Factions28Dressed(Folk f){
            int m=f.faction28-1;
            return factions28Outfits!=null&&(uint)m<12&&factions28Outfits[m]!=null&&factions28OutfitRig[m]==f.rig;
        }
        Material[] Factions28Set(Folk f)=>Factions28Dressed(f)?factions28Outfits[f.faction28-1]:folkLooks.materials[f.rig*FolkLooks.PerRig+f.look];
        int Factions28LookKey(Folk f)=>Factions28Dressed(f)?1000+f.faction28-1:f.rig*FolkLooks.PerRig+f.look;          // for folkPoolLook. Own clothes: 1000+member
    }
}
