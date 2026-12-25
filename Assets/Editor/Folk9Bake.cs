using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering.HighDefinition;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Obj=UnityEngine.Object;

// Cooks the twelve townspeople and the motion library into Resources/Folk9.
// Called by BuildExtras.Ensure(), so a clean build makes everything it needs.
public static class Folk9Bake {
    const string Source="Assets/Folk9/",Out="Assets/Resources/Folk9/";
    const string Version="folk9-v3b-rag10";
    public const int People=12;
    static readonly string[] Locomotion={"walk_neutral","walk_neutral_01","walk_neutral_02","walk_slow_01","walk_stroll_01","walk_fast_01",
        "run_slow_01","run_neutral","run_fast_01","walk_injured"};
    static readonly string[] Others={"idle_neutral_01","idle_neutral_02","idle_neutral_03","idle_neutral_05","idle_breathe_01","idle_look_around_01",
        "idle_waiting_01","cell_phone_textmessage","cell_phone_talk_01","gestic_talk_neutral_01","gestic_talk_relaxed_01",
        "gestic_listen_neutral_01","gestic_listen_accept_02","sit_chair_idle_neutral_01","sit_chair_idle_relaxed_01","sit_chair_idle_look_around","crouch_idle"};

    public static void Ensure(){
        try{
            if(!Directory.Exists(Source+"People"))return;
            var stamp=Out+"stamp.txt";
            if(File.Exists(stamp)&&File.ReadAllText(stamp)==Version&&File.Exists(Out+"clips.bytes")&&File.Exists(Out+"p11.prefab"))return;
            Directory.CreateDirectory(Out);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var people=new StringBuilder();
            for(int i=0;i<People;i++)people.AppendLine(Person(i));
            File.WriteAllText(Out+"people.txt",people.ToString());
            Clips();
            File.WriteAllText(stamp,Version);
            AssetDatabase.SaveAssets();AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("AMHERST folk9 bake complete");
        }catch(System.Exception e){
            Debug.LogError("AMHERST build extras failed: folk9 "+e.Message);Debug.LogException(e);
        }
    }
    static T Keep<T>(T asset,string path) where T:Obj{
        var old=AssetDatabase.LoadAssetAtPath<T>(path);
        if(old){EditorUtility.CopySerialized(asset,old);EditorUtility.SetDirty(old);Obj.DestroyImmediate(asset);return old;}
        AssetDatabase.CreateAsset(asset,path);return asset;
    }
    static Material Surface(string folder,string kind,string name){
        var colour=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+kind+"_color.png");
        if(!colour)throw new System.Exception("missing "+folder+kind+"_color.png");
        bool cut=kind=="opacity",head=kind=="head";
        var m=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/TownSurface.mat"));
        // HDRP only sets keywords on its own shader; BuildExtras swaps to TownLit later.
        m.shader=Shader.Find("HDRP/Lit");
        m.name=name;
        m.SetTexture("_BaseColorMap",colour);m.SetColor("_BaseColor",Color.white);
        m.SetFloat("_DoubleSidedEnable",cut?1:0);
        m.SetFloat("_CullMode",cut?0:2);m.SetFloat("_CullModeForward",cut?0:2);
        m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",cut?.16f:head?.3f:.18f);
        m.SetFloat("_EnableGeometricSpecularAA",1);m.SetFloat("_SpecularAAScreenSpaceVariance",.2f);m.SetFloat("_SpecularAAThreshold",.2f);
        if(!cut){
            var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+kind+"_normal.png");
            var mask=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+kind+"_mask.png");
            if(normal){m.SetTexture("_NormalMap",normal);m.SetFloat("_NormalScale",head?.6f:.9f);}
            if(mask){
                m.SetTexture("_MaskMap",mask);
                m.SetFloat("_MetallicRemapMin",0);m.SetFloat("_MetallicRemapMax",0);
                m.SetFloat("_AORemapMin",1);m.SetFloat("_AORemapMax",1);
                // Skin has a soft sheen, cloth almost none.
                m.SetFloat("_SmoothnessRemapMin",head?.16f:.04f);
                m.SetFloat("_SmoothnessRemapMax",head?.48f:.34f);
            }
        }else{
            m.SetFloat("_AlphaCutoffEnable",1);m.SetFloat("_AlphaCutoff",.4f);m.SetFloat("_AlphaCutoffShadow",.4f);
            m.SetFloat("_DoubleSidedNormalMode",1);
        }
        m.enableInstancing=true;
        m.renderQueue=cut?2450:2000;
        HDMaterial.ValidateMaterial(m);
        return Keep(m,Out+name+".mat");
    }
    static string Dominant(Transform[] bones,BoneWeight w)=>bones[w.boneIndex0].name;
    static void Fill(bool[] mask,int size,Vector2 a,Vector2 b,Vector2 c){
        float area=(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
        if(Mathf.Abs(area)<1e-6f)return;
        int x0=Mathf.Max(0,(int)Mathf.Min(a.x,b.x,c.x)-2),x1=Mathf.Min(size-1,(int)Mathf.Max(a.x,b.x,c.x)+2);
        int y0=Mathf.Max(0,(int)Mathf.Min(a.y,b.y,c.y)-2),y1=Mathf.Min(size-1,(int)Mathf.Max(a.y,b.y,c.y)+2);
        for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
            var p=new Vector2(x+.5f,y+.5f);
            // A margin of two texels past each edge, so no seam keeps the old colour.
            if(Inside(p,a,b,c,area)&&Inside(p,b,c,a,area)&&Inside(p,c,a,b,area))mask[y*size+x]=true;
        }
    }
    static bool Inside(Vector2 p,Vector2 a,Vector2 b,Vector2 c,float area){
        var e=b-a;
        float d=(e.x*(p.y-a.y)-e.y*(p.x-a.x))*Mathf.Sign(area);
        return d>=-2*e.magnitude;
    }
    static readonly Color[] Wool={
        new Color32(150,66,32,255),new Color32(100,36,46,255),new Color32(86,92,52,255),new Color32(48,66,104,255),
        new Color32(172,130,50,255),new Color32(34,88,92,255),new Color32(120,92,66,255),new Color32(96,100,108,255),
        new Color32(146,54,48,255),new Color32(184,170,142,255),new Color32(40,76,54,255),new Color32(92,54,92,255)};
    // Recolour the masked cloth, keeping its weave and folds. Bare skin stays.
    static void Tops(int id,string tag,Texture2D atlas,bool[] cloth,Vector3 hand){
        var from=atlas.GetPixels32();
        var skin=new Color(hand.x,hand.y,hand.z);
        float Luma(Color c)=>c.r*.3f+c.g*.59f+c.b*.11f;
        double sum=0;int counted=0,like=0;
        for(int i=0;i<from.Length;i++){
            if(!cloth[i])continue;
            Color c=from[i];
            float unlike=Mathf.Abs((c.r-c.g)-(skin.r-skin.g))+Mathf.Abs((c.g-c.b)-(skin.g-skin.b))+.3f*Mathf.Abs(Luma(c)-Luma(skin));
            if(unlike<.14f){cloth[i]=false;like++;continue;}
            sum+=Luma(c);counted++;
        }
        float mean=(float)(sum/Mathf.Max(1,counted));
        // Cloth close to the skin's own colour cannot be told from it: half of it would keep
        // the old colour and look like foil. Those tops stay as they were made.
        bool keep=like>counted*.12f;
        for(int look=1;look<3;look++){
            var wool=Wool[(id*5+look*3)%Wool.Length];
            var to=(Color32[])from.Clone();
            for(int i=0;i<to.Length;i++){
                if(keep||!cloth[i])continue;
                // Folds and weave, softened: the full contrast reads as satin.
                float shade=Mathf.Clamp(Mathf.Pow(Mathf.Max(.02f,Luma(from[i]))/Mathf.Max(.04f,mean),.6f),.45f,1.35f);
                var c=wool*shade;c.a=1;
                to[i]=c;
            }
            var image=new Texture2D(atlas.width,atlas.height,TextureFormat.RGBA32,false);
            image.SetPixels32(to);
            var path=Out+tag+"_top"+look+".png";
            File.WriteAllBytes(path,image.EncodeToPNG());
            Obj.DestroyImmediate(image);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        }
        Debug.Log($"AMHERST folk9 tops {tag} texels {counted} like skin {like} kept {keep} mean {mean:F2}");
    }
    static string Person(int id){
        string folder=Source+"People/p"+id.ToString("D2")+"/",tag="p"+id.ToString("D2");
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"model.fbx");
        if(!source)throw new System.Exception("missing model "+folder);
        var a=Obj.Instantiate(source);a.name=tag;
        var skin=a.GetComponentInChildren<SkinnedMeshRenderer>();
        var clipper=a.GetComponent<Animation>();if(clipper)Obj.DestroyImmediate(clipper);
        var animator=a.GetComponent<Animator>();if(animator)Obj.DestroyImmediate(animator);
        var mesh=Obj.Instantiate(skin.sharedMesh);mesh.name=tag+" body";
        var names=skin.sharedMaterials.Select(m=>m?m.name.ToLowerInvariant():"").ToArray();
        var bones=skin.bones;var weights=mesh.boneWeights;var uv=mesh.uv;
        int body=System.Array.FindIndex(names,n=>n.Contains("body"));
        if(body<0)throw new System.Exception("no body material "+tag+" "+string.Join(",",names));
        // The colour of this person's own hands tells bare skin from cloth.
        var atlas=new Texture2D(2,2,TextureFormat.RGBA32,false);
        ImageConversion.LoadImage(atlas,File.ReadAllBytes(folder+"body_color.png"));
        Vector3 hand=Vector3.zero;int hands=0;
        for(int v=0;v<weights.Length;v++){
            var n=Dominant(bones,weights[v]);
            if(!n.Contains("Finger"))continue;
            var c=atlas.GetPixelBilinear(uv[v].x,uv[v].y);
            hand+=new Vector3(c.r,c.g,c.b);hands++;
        }
        hand/=Mathf.Max(1,hands);
        // Where the upper garment sits in the texture: torso and arm triangles.
        var tris=mesh.GetTriangles(body);
        int size=atlas.width;
        var cloth=new bool[size*size];
        // Whole texture islands go one way or the other, so a hem stays straight.
        var root=new int[mesh.vertexCount];
        for(int v=0;v<root.Length;v++)root[v]=v;
        int Find(int v){while(root[v]!=v){root[v]=root[root[v]];v=root[v];}return v;}
        for(int k=0;k<tris.Length;k+=3){root[Find(tris[k+1])]=Find(tris[k]);root[Find(tris[k+2])]=Find(tris[k]);}
        var share=new float[mesh.vertexCount];var whole=new float[mesh.vertexCount];
        var points=mesh.vertices;
        for(int k=0;k<tris.Length;k+=3){
            int upper=0;
            for(int c=0;c<3;c++){
                var n=Dominant(bones,weights[tris[k+c]]);
                if(n.Contains("Spine")||n.Contains("Clavicle")||n.Contains("UpperArm")||n.Contains("Forearm"))upper++;
            }
            float area=Vector3.Cross(points[tris[k+1]]-points[tris[k]],points[tris[k+2]]-points[tris[k]]).magnitude;
            int island=Find(tris[k]);
            whole[island]+=area;share[island]+=area*upper/3f;
        }
        for(int k=0;k<tris.Length;k+=3){
            int island=Find(tris[k]);
            if(share[island]>whole[island]*.55f)Fill(cloth,size,uv[tris[k]]*size,uv[tris[k+1]]*size,uv[tris[k+2]]*size);
        }
        Tops(id,tag,atlas,cloth,hand);
        Obj.DestroyImmediate(atlas);
        var materials=new Material[mesh.subMeshCount];
        for(int m=0;m<materials.Length;m++){
            string kind=names[m].Contains("opacity")?"opacity":names[m].Contains("head")?"head":"body";
            materials[m]=Surface(folder,kind,tag+"_"+kind);
        }
        // The same clothes in two autumn colours.
        for(int look=1;look<3;look++){
            var other=new Material(Surface(folder,"body",tag+"_look"+look)){name=tag+"_look"+look};
            other.SetTexture("_BaseColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Out+tag+"_top"+look+".png"));
            HDMaterial.ValidateMaterial(other);
            Keep(other,Out+tag+"_look"+look+".mat");
        }
        mesh=Keep(mesh,Out+tag+"mesh.asset");skin.sharedMesh=mesh;
        skin.sharedMaterials=materials;
        skin.quality=SkinQuality.Bone4;
        skin.updateWhenOffscreen=false;
        var box=skin.localBounds;box.Expand(.8f);skin.localBounds=box;
        var pelvis=a.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Bip01 Pelvis");
        float hip=pelvis.position.y;
        float height=skin.bounds.max.y;
        if(!PrefabUtility.SaveAsPrefabAsset(a,Out+tag+".prefab"))throw new System.Exception("prefab "+tag);
        string origin=File.ReadAllText(folder+"source.txt").Trim();
        bool female=origin.Contains("Female");
        Debug.Log($"AMHERST folk9 person {tag} {origin} verts {mesh.vertexCount} tris {mesh.triangles.Length/3} materials {string.Join(",",names)} hip {hip:F3} height {height:F2}");
        Obj.DestroyImmediate(a);
        return string.Format(CultureInfo.InvariantCulture,"{0} {1} {2:F4} {3}",tag,female?1:0,hip,origin);
    }
    // ---------------------------------------------------------------- clips
    static void Clips(){
        using var w=new BinaryWriter(File.Open(Out+"clips.bytes",FileMode.Create));
        for(int g=0;g<2;g++){
            string prefix=g==0?"m_":"f_";
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Source+"People/"+(g==0?"p01":"p00")+"/model.fbx");
            var a=Obj.Instantiate(source);
            var clipper=a.GetComponent<Animation>();if(clipper)Obj.DestroyImmediate(clipper);
            a.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            var all=a.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Bip01")).ToList();
            var head=all.First(t=>t.name=="Bip01 Head");
            // The face stays at its own bind pose.
            var bones=all.Where(t=>t==head||!t.IsChildOf(head)).ToArray();
            var rest=bones.Select(t=>t.localRotation).ToArray();
            var rootBone=bones.First(t=>t.name=="Bip01");
            var pelvis=bones.First(t=>t.name=="Bip01 Pelvis");
            Transform Find(string n)=>bones.First(t=>t.name==n);
            var ankle=new[]{Find("Bip01 L Foot"),Find("Bip01 R Foot")};
            var toe=new[]{Find("Bip01 L Toe0"),Find("Bip01 R Toe0")};
            float heelRest=ankle[0].position.y,toeRest=toe[0].position.y;
            w.Write(bones.Length);foreach(var b in bones)w.Write(b.name);
            w.Write(pelvis.position.y);
            var names=Locomotion.Concat(Others).Where(n=>File.Exists(Source+"Moves/"+prefix+n+".fbx")).ToArray();
            w.Write(names.Length);
            foreach(var name in names){
                var clip=AssetDatabase.LoadAllAssetsAtPath(Source+"Moves/"+prefix+name+".fbx").OfType<AnimationClip>().First(q=>!q.name.StartsWith("__"));
                bool moving=Locomotion.Contains(name);
                float fps=moving?30:15;
                int count=Mathf.Max(2,Mathf.RoundToInt(clip.length*fps));
                clip.SampleAnimation(a,0);
                var start=pelvis.position;
                clip.SampleAnimation(a,clip.length-.00003f);
                var step=pelvis.position-start;step.y=0;
                if(moving&&step.z<.5f)throw new System.Exception("no root motion in "+prefix+name);
                var turns=new Quaternion[count*bones.Length];var roots=new Vector3[count];var hips=new Vector3[count];
                var feet=new Vector3[count,4];var clear=new float[count,2];
                float floor=99;
                for(int k=0;k<count;k++){
                    float u=(float)k/count;
                    for(int z=0;z<bones.Length;z++)bones[z].localRotation=rest[z];
                    clip.SampleAnimation(a,u*clip.length);
                    for(int z=0;z<bones.Length;z++)turns[k*bones.Length+z]=bones[z].localRotation;
                    roots[k]=rootBone.position-new Vector3(start.x+u*step.x,0,start.z+u*step.z);
                    hips[k]=pelvis.localPosition;
                    for(int s=0;s<2;s++){
                        feet[k,s*2]=ankle[s].position;feet[k,s*2+1]=toe[s].position;
                        clear[k,s]=Mathf.Min(ankle[s].position.y-heelRest,toe[s].position.y-toeRest);
                        floor=Mathf.Min(floor,clear[k,s]);
                    }
                }
                if(name.StartsWith("sit"))floor=0;
                for(int k=0;k<count;k++)roots[k].y-=floor;
                var contact=new byte[count];
                for(int k=0;k<count;k++){
                    int n=(k+1)%count,p=(k+count-1)%count;
                    for(int s=0;s<2;s++){
                        float h=clear[k,s]-floor;
                        int point=ankle[s].position.y>-99&&feet[k,s*2].y-heelRest<feet[k,s*2+1].y-toeRest?s*2:s*2+1;
                        // Ground speed of the lower point, with the forward travel left in.
                        Vector3 d=feet[n,point]-feet[p,point];
                        if(n<p)d+=step;
                        d.y=0;
                        float speed=d.magnitude/(2*clip.length/count);
                        if(!moving||h<.045f&&speed<(name.StartsWith("run")?1.6f:.6f))contact[k]|=(byte)(1<<s);
                    }
                }
                // Every walk and run starts as the left foot touches down.
                int shift=0;
                if(moving)for(int k=0;k<count;k++)if((contact[k]&1)!=0&&(contact[(k+count-1)%count]&1)==0){shift=k;break;}
                w.Write(name);w.Write(fps);w.Write(clip.length);w.Write(moving?step.z:0);w.Write(count);
                for(int k=0;k<count;k++){
                    int from=(k+shift)%count;
                    for(int z=0;z<bones.Length;z++){
                        var q=turns[from*bones.Length+z];
                        w.Write((short)Mathf.RoundToInt(q.x*32767));w.Write((short)Mathf.RoundToInt(q.y*32767));
                        w.Write((short)Mathf.RoundToInt(q.z*32767));w.Write((short)Mathf.RoundToInt(q.w*32767));
                    }
                    Vector3 r=roots[from];w.Write(r.x);w.Write(r.y);w.Write(r.z);
                    Vector3 h=hips[from];w.Write(h.x);w.Write(h.y);w.Write(h.z);
                    w.Write(contact[from]);
                }
                int down=0;for(int k=0;k<count;k++)down+=(contact[k]&1)+(contact[k]>>1);
                Debug.Log($"AMHERST folk9 clip {prefix}{name} frames {count} length {clip.length:F2} travel {step.z:F3} speed {step.z/clip.length:F2} floor {floor:F3} contact {50f*down/count:F0}%");
            }
            Obj.DestroyImmediate(a);
        }
    }
}
