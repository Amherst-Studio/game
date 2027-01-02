using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Amherst;

// Brings the MetaHuman people and Epic's animations into the game:
//   People20Build.All   (menu Amherst/Build people, or -executeMethod People20Build.Batch)
// Reads the exported people from PEOPLE20_SOURCE (see PEOPLE.md) and writes
// Assets/MetaHumans and Assets/Resources/People20. Neither folder goes into Git.
public static class People20Build
{
    const string Work="Assets/MetaHumans/",Out="Assets/Resources/People20/",Seats="Assets/Folk9/Moves/";
    static string Source=>Environment.GetEnvironmentVariable("PEOPLE20_SOURCE")??"/Volumes/2TB_SFP/Amherst-Studio/MetaHuman-Test/Export";

    // game2 holds the people in Epic's own clothes and hair (wear.py); the others still come from game (dress.py).
    // The hero is Epic's High quality build (hero7_face.py to hero14_maps.py): in Epic's shirt and shorts for everybody,
    // and in Fab's hoodie, jeans and sneakers for those who may have them. Fab's licence keeps those out of this public
    // repository: they live in Assets/PrivateClothes, which Git ignores, and come from Amherst-Studio/clothes.
    static string Fine=>$"{Source}/HeroLight/public";
    static string Fab=>$"{Source}/HeroLight/private";
    const string Private="Assets/PrivateClothes/",Wardrobe=Private+"Cameron/",Dressing=Private+"Resources/People20Private/";
    internal static readonly string[] Mids={"head","headbody","top","trousers","headshoes","headeyeL","headeyeR","hair"};   // MIDS in hero13_game.py
    static string Dressed(string n)=>Directory.Exists($"{Source}/{n}/game2")?$"{Source}/{n}/game2":$"{Source}/{n}/game";

    // ------------------------------------------------------------------ who
    const string Hero="Cameron";
    static readonly string[] Women={"Vivian","Zuri","Grace","Sunita","Celeste"},Men={"Jorge","Walter","Omari","Bo","Mateo","Aoi","TestAdult"};

    // -------------------------------------------------------------- which clip
    // Name in the game, Epic's file, mirrored, loops.
    struct Use { public Marks marks;public string stamp,measurement; public string name,file;public bool mirror,loop;public int gender; }
    static IEnumerable<Use> Clips(){
        Use E(string n,string f,bool loop=true,bool mirror=false)=>new Use{name=n,file=Work+"Clips/"+f+".fbx",loop=loop,mirror=mirror,gender=2};
        const string N="metahuman/AS_MH_Neutral_";
        yield return E("idle_neutral_01",N+"Stand_Idle_Loop");
        yield return E("idle_neutral_03",N+"Stand_Idle_Loop",true,true);
        yield return E("walk_neutral",N+"Walk_Loop_F");
        yield return E("run_neutral",N+"Run_Loop_F");
        yield return E("run_fast_01","manny/MF_Unarmed_Jog_Fwd");
        foreach(var (n,f) in new[]{("walk_start","Walk_Start_F_"),("run_start","Run_Start_F_"),("walk_stop","Walk_Stop_F_"),("run_stop","Run_Stop_F_")}){
            string file=Directory.GetFiles(Work+"Clips/metahuman","AS_MH_Neutral_"+f+"*foot.fbx").OrderBy(x=>x).FirstOrDefault();
            if(file==null)throw new Exception("no clip for "+n);
            file="metahuman/"+Path.GetFileNameWithoutExtension(file);
            yield return E(n,file,false);yield return E(n+"_other",file,false,true);
        }
        yield return E("crouch_idle",Find("MM_Unarmed_Crouch_Idle"));
        yield return E("hit",Find("MM_HitReact_Front_Hvy_01"),false);
        // Epic ships one way to stand and one to walk, and no sitting, phoning, chatting or limping: Microsoft Rocketbox
        // motion (MIT) on the same bodies. Its walks are made for
        // 0.7 to 1.7 m/s, as townspeople go; Epic's is made for 2.2 and looks like slow motion below that.
        foreach(var n in new[]{"sit_chair_idle_neutral_01","sit_chair_idle_relaxed_01","cell_phone_talk_01","cell_phone_textmessage","gestic_talk_neutral_01",
            "gestic_talk_relaxed_01","gestic_listen_neutral_01","gestic_listen_accept_02","idle_waiting_01","idle_look_around_01","walk_injured",
            "idle_neutral_02","idle_neutral_05","idle_breathe_01","sit_chair_idle_look_around"})
            for(int g=0;g<2;g++)yield return new Use{name=n,file=Seats+(g==0?"m_":"f_")+n+".fbx",loop=true,gender=g};
        foreach(var u in Gaits())yield return u;
        foreach(var u in PlayerClips())yield return u;
    }

    [Serializable] sealed class PlayerSheet { public Marks[] clips; }
    [Serializable] sealed class Marks {
        public string name,feet;
        public bool loop;
        public int fps,shelf;
        public float cycle,speed,height,exitPhase;
        public float[] forward,left,up,turn;
        public People20Library.Grip[] hands;
    }
    static IEnumerable<Use> PlayerClips(){
        const string folder=Work+"Clips/own/";
        var rows=JsonUtility.FromJson<PlayerSheet>(File.ReadAllText(folder+"marks.json")).clips;
        if(rows.Length!=26||rows.Select(r=>r.name).Distinct().Count()!=rows.Length)
            throw new InvalidDataException("Expected 26 distinct player clips");
        foreach(var row in rows){
            string name=row.name,path=folder+name+".fbx";
            string stamp="play308-3-"+Hash128.Compute(File.ReadAllBytes(path))+"-"+row.loop;
            var use=new Use{name=name,file=path,loop=row.loop,gender=2,marks=row,stamp=stamp,
                measurement=stamp+"-"+Hash128.Compute(JsonUtility.ToJson(row))};
            yield return use;
            if(name.EndsWith("_l")||name.EndsWith("_start")||name.EndsWith("_stop")||name is "own_leap" or "own_pivot_180"){
                use.name+="_other";use.mirror=true;
                yield return use;
            }
        }
    }
    // Epic's walk is a hurry (2.3 m/s) and its run a fast one (5.7). For the speeds at which people stroll, walk and jog: Rocketbox (MIT).
    static IEnumerable<Use> Gaits(){
        foreach(var (n,m,f) in new[]{("walk_slow","m_walk_slow_01","f_walk_slow_01"),("walk_easy","m_walk_neutral","f_walk_fast_01"),("run_easy","m_run_neutral","f_run_neutral")})
            for(int g=0;g<2;g++)yield return new Use{name=n,file=Seats+(g==0?m:f)+".fbx",loop=true,gender=g};
    }
    static string Find(string name){
        var f=Directory.GetFiles(Work+"Clips",name+".fbx",SearchOption.AllDirectories).OrderBy(x=>x).FirstOrDefault()??throw new Exception("no clip "+name);
        return f.Substring((Work+"Clips/").Length).Replace(".fbx","").Replace('\\','/');
    }

    [MenuItem("Amherst/Build people")]
    public static void All(){
        foreach(var d in new[]{Work+"Clips",Work+"People",Out})Directory.CreateDirectory(d);
        var names=new[]{Hero}.Concat(Women).Concat(Men).Where(n=>File.Exists($"{Source}/{n}/game/{n}_near.fbx")).ToArray();
        if(names.Length==0)throw new Exception("no exported people in "+Source);
        AssetDatabase.StartAssetEditing();
        try{
            // Only the clips the game plays: the rest would travel in the repository for nothing.
            var wanted=new HashSet<string>(Clips().Select(c=>c.file));
            foreach(var f in Directory.GetFiles(Source+"/animation","*.fbx",SearchOption.AllDirectories)){
                string kind=Path.GetFileName(Path.GetDirectoryName(f));
                if(!kind.StartsWith("body_")&&!wanted.Contains(Work+"Clips/"+kind+"/"+Path.GetFileName(f)))continue;
                Copy(f,kind.StartsWith("body_")?Work+"Clips/"+kind+".fbx":Work+"Clips/"+kind+"/"+Path.GetFileName(f));
            }
            foreach(var n in names.Where(n=>n!=Hero||!Directory.Exists(Fine)))foreach(var f in Directory.GetFiles(Dressed(n),n+"_*").Where(f=>(n=="Jorge"||!f.EndsWith("_look3.png"))&&!f.Contains("picture")&&!f.EndsWith(".blend")))
                Copy(f,$"{Work}People/{n}/{Path.GetFileName(f)}");
            if(Directory.Exists(Fine))foreach(var f in Directory.GetFiles(Fine,Hero+"_*"))Copy(f,$"{Work}People/{Hero}/{Path.GetFileName(f)}");
            if(Directory.Exists(Fab)){
                Directory.CreateDirectory(Wardrobe);Directory.CreateDirectory(Dressing);
                foreach(var f in Directory.GetFiles(Fab,Hero+"_*"))Copy(f,Wardrobe+Path.GetFileName(f));
            }
        }finally{AssetDatabase.StopAssetEditing();}
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        var library=ScriptableObject.CreateInstance<People20Library>();
        var made=names.ToDictionary(n=>n,n=>Person(n));
        if(File.Exists(Wardrobe+Hero+"_near.fbx"))Person(Hero,true);
        var women=Women.Where(made.ContainsKey).ToArray();var men=Men.Where(made.ContainsKey).ToArray();
        // Women and men in turn, as long as there are both.
        var order=new List<string>();
        for(int i=0;i<6;i++){if(i<women.Length)order.Add(women[i]);if(i<men.Length)order.Add(men[i]);}
        library.people=order.Select(n=>made[n]).ToArray();
        library.hero=made.ContainsKey(Hero)?made[Hero]:made[order[0]];
        Measure(library);
        string at=Out+"library.asset";
        AssetDatabase.DeleteAsset(at);AssetDatabase.CreateAsset(library,at);AssetDatabase.SaveAssets();
        Debug.Log($"PEOPLE20 OK hero {library.hero.name}, {library.people.Length} townspeople, {library.clips.Length} clips");
    }
    public static void Batch(){
        try{All();EditorApplication.Exit(0);}
        catch(Exception e){Debug.LogException(e);Debug.Log("PEOPLE20 FAILED "+e.Message);EditorApplication.Exit(1);}
    }
    static void Copy(string from,string to){
        Directory.CreateDirectory(Path.GetDirectoryName(to));
        var a=new FileInfo(from);var b=new FileInfo(to);
        if(!b.Exists||a.Length!=b.Length||a.LastWriteTimeUtc>b.LastWriteTimeUtc)File.Copy(from,to,true);
    }

    // -------------------------------------------------------------- skeletons
    // Unity's human bones and the names Epic (or Rocketbox) gives them.
    static IEnumerable<(string human,string bone)> Map(bool biped){
        if(biped){
            string B="Bip01 ";
            foreach(var (h,b) in new[]{("Hips","Pelvis"),("Spine","Spine"),("Chest","Spine1"),("UpperChest","Spine2"),("Neck","Neck"),("Head","Head")})yield return (h,B+b);
            foreach(var (S,s) in new[]{("Left","L "),("Right","R ")}){
                foreach(var (h,b) in new[]{("Shoulder","Clavicle"),("UpperArm","UpperArm"),("LowerArm","Forearm"),("Hand","Hand"),("UpperLeg","Thigh"),("LowerLeg","Calf"),("Foot","Foot"),("Toes","Toe0")})yield return (S+h,B+s+b);
                int f=0;
                foreach(var F in new[]{"Thumb","Index","Middle","Ring","Little"}){int j=0;foreach(var k in new[]{"Proximal","Intermediate","Distal"}){yield return ($"{S} {F} {k}",$"{B}{s}Finger{f}{(j==0?"":j.ToString())}");j++;}f++;}
            }
            yield break;
        }
        foreach(var (h,b) in new[]{("Hips","pelvis"),("Spine","spine_01"),("Chest","spine_03"),("UpperChest","spine_05"),("Neck","neck_01"),("Head","head")})yield return (h,b);
        foreach(var (S,s) in new[]{("Left","_l"),("Right","_r")}){
            foreach(var (h,b) in new[]{("Shoulder","clavicle"),("UpperArm","upperarm"),("LowerArm","lowerarm"),("Hand","hand"),("UpperLeg","thigh"),("LowerLeg","calf"),("Foot","foot"),("Toes","ball")})yield return (S+h,b+s);
            foreach(var (F,f) in new[]{("Thumb","thumb"),("Index","index"),("Middle","middle"),("Ring","ring"),("Little","pinky")}){int j=1;foreach(var k in new[]{"Proximal","Intermediate","Distal"})yield return ($"{S} {F} {k}",$"{f}_0{j++}{s}");}
        }
    }
    static void Plain(ModelImporter m){
        m.materialImportMode=ModelImporterMaterialImportMode.None;m.importBlendShapes=false;m.importCameras=false;m.importLights=false;
        m.animationType=ModelImporterAnimationType.Generic;m.avatarSetup=ModelImporterAvatarSetup.NoAvatar;
    }
    static readonly Dictionary<string,HumanDescription> poses=new Dictionary<string,HumanDescription>();
    // A body stands with its arms down; Unity measures people in a T pose.
    static HumanDescription TPose(string path,bool biped){
        if(poses.TryGetValue(path,out var done))return done;
        var map=Map(biped).ToDictionary(x=>x.human,x=>x.bone);
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var g=UnityEngine.Object.Instantiate(model);g.name=model.name;
        var back=UnityEngine.Object.Instantiate(model);
        Transform In(GameObject o,string human)=>o.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==map[human]);
        Transform T(string human)=>In(g,human);
        void Aim(string a,string b,Vector3 to){var x=T(a);var y=T(b);if(x&&y)x.rotation=Quaternion.FromToRotation(y.position-x.position,to)*x.rotation;}
        float left=Mathf.Sign(T("LeftHand").position.x-T("RightHand").position.x);
        float ahead=Mathf.Sign(T("LeftToes").position.z-T("LeftFoot").position.z);
        foreach(var (S,k) in new[]{("Left",left),("Right",-left)}){
            var o=Vector3.right*k;
            Aim(S+"UpperArm",S+"LowerArm",o);Aim(S+"LowerArm",S+"Hand",o);Aim(S+"Hand",S+" Middle Proximal",o);
            // Palms down: from the little finger to the index finger points ahead.
            var h=T(S+"Hand");var i=T(S+" Index Proximal");var q=T(S+" Little Proximal");
            if(h&&i&&q)h.rotation=Quaternion.FromToRotation(Vector3.ProjectOnPlane(i.position-q.position,o),Vector3.forward*ahead)*h.rotation;
            foreach(var F in new[]{"Index","Middle","Ring","Little"}){Aim($"{S} {F} Proximal",$"{S} {F} Intermediate",o);Aim($"{S} {F} Intermediate",$"{S} {F} Distal",o);}
            Aim(S+"UpperLeg",S+"LowerLeg",Vector3.down);Aim(S+"LowerLeg",S+"Foot",Vector3.down);
            T(S+"Foot").rotation=In(back,S+"Foot").rotation;
        }
        UnityEngine.Object.DestroyImmediate(back);
        var d=new HumanDescription{upperArmTwist=.5f,lowerArmTwist=.5f,upperLegTwist=.5f,lowerLegTwist=.5f,armStretch=.05f,legStretch=.05f};
        d.human=map.Where(x=>T(x.Key)).Select(x=>new HumanBone{humanName=x.Key,boneName=x.Value,limit=new HumanLimit{useDefaultValues=true}}).ToArray();
        d.skeleton=g.GetComponentsInChildren<Transform>(true).Where(t=>!t.GetComponent<Renderer>())
            .Select(t=>new SkeletonBone{name=t.name,position=t.localPosition,rotation=t.localRotation,scale=t.localScale}).ToArray();
        UnityEngine.Object.DestroyImmediate(g);
        return poses[path]=d;
    }
    static Avatar Human(ModelImporter m,HumanDescription d){
        m.animationType=ModelImporterAnimationType.Human;m.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;m.humanDescription=d;
        m.SaveAndReimport();
        var a=AssetDatabase.LoadAllAssetsAtPath(m.assetPath).OfType<Avatar>().FirstOrDefault();
        if(!a||!a.isValid||!a.isHuman)throw new Exception("no human skeleton in "+m.assetPath);
        return a;
    }

    // -------------------------------------------------------------- one person
    static Material Sheet(string name,string look,Texture normal,string kind){
        string at=$"{Work}People/{name}/{kind}.mat";
        var t=(TextureImporter)AssetImporter.GetAtPath(look);
        t.sRGBTexture=true;t.alphaSource=TextureImporterAlphaSource.FromInput;t.alphaIsTransparency=false;t.maxTextureSize=name==Hero?2048:1024;
        t.anisoLevel=4;t.filterMode=FilterMode.Trilinear;t.mipmapEnabled=true;t.streamingMipmaps=true;t.textureCompression=TextureImporterCompression.Compressed;
        if(EditorUtility.IsDirty(t))t.SaveAndReimport();
        var m=AssetDatabase.LoadAssetAtPath<Material>(at);
        if(!m){m=new Material(PeopleShader37("SkinLit"));AssetDatabase.CreateAsset(m,at);}
        m.name=kind;m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(look));m.SetColor("_BaseColor",Color.white);
        m.SetTexture("_BumpMap",normal);m.SetFloat("_BumpScale",1);
        // Smoothness is painted in the alpha of the colour sheet.
        m.SetFloat("_Smoothness",1);
        m.enableInstancing=true;EditorUtility.SetDirty(m);
        return m;
    }
    static Shader PeopleShader37(string graph){
        var shader=AssetDatabase.LoadAssetAtPath<Shader>(Out+graph+".shadergraph");
        if(!shader||ShaderUtil.ShaderHasError(shader))throw new InvalidDataException(graph);
        return shader;
    }

    // Read the source once at import. Runtime textures stay compressed and unreadable.
    static Color HairMean37(Texture map,bool atlas){
        var raw=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
        try{
            var path=AssetDatabase.GetAssetPath(map);
            if(!raw.LoadImage(File.ReadAllBytes(path)))throw new InvalidDataException(path);
            int w=raw.width,h=raw.height;
            var pixels=raw.GetPixels32();
            Color sum=Color.clear;
            int count=0;
            // Mid meshes sample the square above the shoes. Exclude the padding around it.
            for(int y=atlas?h*9/32:0;y<(atlas?h*15/32:h);y+=3)
                for(int x=atlas?w*25/32:0;x<(atlas?w*31/32:w);x+=3){
                    Color32 c=pixels[y*w+x];
                    if(!atlas&&c.a<90)continue;
                    sum+=((Color)c).linear;
                    count++;
                }
            if(count==0)throw new InvalidDataException(path);
            return sum/count;
        }finally{UnityEngine.Object.DestroyImmediate(raw);}
    }

    // Keep the material GUIDs. Officers borrow the same look0 and hair as their civilian bodies.
    static void Dress37(string name){
        string dir=Work+"People/"+name+"/";
        Material Read(string part)=>AssetDatabase.LoadAssetAtPath<Material>(dir+part+".mat");
        var hair=Read("hair");
        if(!hair)throw new InvalidDataException(dir+"hair.mat");
        var map=hair.GetTexture("_BaseMap");
        var mean=HairMean37(map,false);
        bool separate=name==Hero||name=="Danny";
        var tone=separate?mean:HairMean37(Read("look0").GetTexture("_BaseMap"),true);
        tone.a=1;
        var color=tone.gamma;
        hair.shader=PeopleShader37("HairLit");
        hair.shaderKeywords=Array.Empty<string>();
        hair.SetTexture("_BaseMap",map);
        var strand=color;
        strand.a=mean.r*.2126f+mean.g*.7152f+mean.b*.0722f;
        hair.SetColor("_BaseColor",strand);
        hair.SetFloat("_Rows",name switch{
            "Vivian"=>1,"Sunita" or "Omari"=>2,"Aoi" or "Grace" or "Walter" or "Zuri"=>3,_=>5});
        hair.SetOverrideTag("RenderType","TransparentCutout");
        hair.renderQueue=2450;hair.doubleSidedGI=true;hair.enableInstancing=true;
        EditorUtility.SetDirty(hair);

        var skin=PeopleShader37("SkinLit");
        void Face(string part,int layout){
            var m=Read(part);
            if(!m)throw new InvalidDataException(dir+part+".mat");
            var sheet=m.GetTexture("_BaseMap");
            var normal=m.GetTexture("_BumpMap");
            m.shader=skin;m.shaderKeywords=Array.Empty<string>();
            m.SetTexture("_BaseMap",sheet);m.SetTexture("_BumpMap",normal);
            m.SetFloat("_Layout",layout);m.SetColor("_HairTone",color);
            m.SetFloat("_Grazing",1);m.SetFloat("_Scalp",1);
            EditorUtility.SetDirty(m);
        }
        if(separate)Face("head",1);
        else for(int i=0;i<People20Rig.Outfits;i++)Face("look"+i,2);
        if(name=="Jorge")Face("look3",2); // The event outfit is separate from the civilian rotation.
        if(name==Hero){Face("headeyeL",3);Face("headeyeR",3);}
    }

    // No external export, animation import or prefab rebuild for a material change.
    public static void Hair37(){
        Dress37(Hero);
        Dress37("Danny");
        var library=AssetDatabase.LoadAssetAtPath<People20Library>(Out+"library.asset");
        foreach(var person in library.people)Dress37(person.name);
        AssetDatabase.SaveAssets();
        Debug.Log("HAIR37 OK");
    }

    static Material Strands(string name){
        string at=$"{Work}People/{name}/hair.mat",sheet=$"{Work}People/{name}/{name}_hair.png";
        var t=(TextureImporter)AssetImporter.GetAtPath(sheet);
        t.sRGBTexture=true;t.alphaSource=TextureImporterAlphaSource.FromInput;t.alphaIsTransparency=true;t.mipmapEnabled=true;t.mipMapsPreserveCoverage=true;t.alphaTestReferenceValue=.35f;
        t.maxTextureSize=name==Hero?2048:1024;t.anisoLevel=4;t.filterMode=FilterMode.Trilinear;t.textureCompression=TextureImporterCompression.Compressed;t.SaveAndReimport();
        var m=AssetDatabase.LoadAssetAtPath<Material>(at);
        if(!m){m=new Material(PeopleShader37("HairLit"));AssetDatabase.CreateAsset(m,at);}
        m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(sheet));
        return m;
    }

    // One part of the High quality hero with URP's own Lit shader: colour, bumps and shine from Epic's maps, fine pores or weave on top.
    static Material Epic(string kind,bool fab=false){
        fab&=kind=="coat"||kind=="trousers"||kind=="headshoes";
        string dir=fab?Wardrobe:$"{Work}People/{Hero}/",at=$"{dir}{kind}.mat";
        string part=kind switch{"head"=>"face","headbody"=>"body","headeyeL"=>"eyeL","headeyeR"=>"eyeR","headteeth"=>"teeth","headshoes"=>"shoes","hairlashes"=>"lashes","hairbrows"=>"brows","coat"=>"shirt","trousers"=>"shorts",_=>kind};
        if(fab)part=kind switch{"coat"=>"hoodie","trousers"=>"jeans",_=>"sneakers"};
        bool strands=kind.StartsWith("hair");float cut=part=="hair"?.35f:.2f;   // brows and lashes thin out to faint tips
        Texture2D Map(string what,bool colour,bool bump=false){
            string file=$"{dir}{Hero}_{what}.png";
            if(!File.Exists(file))file=$"{Work}People/{Hero}/{Hero}_{what}.png";      // the knit is the same for both
            if(!File.Exists(file))return null;
            var t=(TextureImporter)AssetImporter.GetAtPath(file);
            t.textureType=bump?TextureImporterType.NormalMap:TextureImporterType.Default;t.sRGBTexture=colour;t.maxTextureSize=4096;t.anisoLevel=4;t.filterMode=FilterMode.Trilinear;
            t.mipmapEnabled=true;t.streamingMipmaps=true;t.textureCompression=TextureImporterCompression.CompressedHQ;
            if(colour&&strands){t.alphaIsTransparency=true;t.mipMapsPreserveCoverage=true;t.alphaTestReferenceValue=cut;}
            t.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        }
        // Written into the same file, so its id and everything that points at it stay.
        // Skin wears SkinLit.shadergraph: URP Lit, plus the sunlight that travels a little way through it.
        bool skin=part=="face"||part=="body";
        var shader=part=="hair"?PeopleShader37("HairLit"):skin||part.StartsWith("eye")?PeopleShader37("SkinLit"):Shader.Find("Universal Render Pipeline/Lit");
        var m=AssetDatabase.LoadAssetAtPath<Material>(at);
        if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,at);}
        else{var fresh=new Material(shader);m.shader=fresh.shader;m.CopyPropertiesFromMaterial(fresh);m.shaderKeywords=new string[0];UnityEngine.Object.DestroyImmediate(fresh);}
        m.name=kind;var look=Map(part+"_color",true);if(look)m.SetTexture("_BaseMap",look);
        if(part=="hair")return m;
        m.SetColor("_BaseColor",part switch{"shirt"=>new Color32(0x5b,0x6b,0x5a,255),"shorts"=>new Color32(0x3a,0x46,0x57,255),"hoodie"=>new Color32(0x2c,0x37,0x4a,255),"jeans"=>new Color32(0x5e,0x71,0x8c,255),_=>Color.white});
        if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",0);
        var bumps=Map(part+"_normal",false,true);if(bumps){m.SetTexture("_BumpMap",bumps);m.EnableKeyword("_NORMALMAP");}
        var mask=Map(part+"_mask",false);
        if(skin){if(mask)m.SetTexture("_MaskMap",mask);m.SetFloat("_Smoothness",mask?1:.35f);}   // the body's shine is the middle of the face's: Epic's map of it comes out blank
        else if(mask){m.SetTexture("_MetallicGlossMap",mask);m.SetTexture("_OcclusionMap",mask);m.EnableKeyword("_METALLICSPECGLOSSMAP");m.EnableKeyword("_OCCLUSIONMAP");m.SetFloat("_Smoothness",1);}
        else m.SetFloat("_Smoothness",part.StartsWith("eye")?.92f:part=="teeth"?.6f:strands?0:.3f);     // a smooth strand seen edge-on turns sky grey, even with reflections off
        var (fine,times,much)=part=="face"||part=="body"?("pores",44f,.7f):part=="shirt"?("knit",40f,.6f):part=="shorts"?("weave",40f,.6f):part=="hoodie"?("knit",75f,.45f):part=="jeans"?("denim",70f,.5f):("",0f,0f);
        if(skin){m.SetTexture("_DetailNormalMap",Map(fine+"_normal",false,true));m.SetFloat("_DetailTiling",times);m.SetFloat("_DetailNormalMapScale",much);}
        else if(fine!=""){m.SetTexture("_DetailNormalMap",Map(fine+"_normal",false,true));m.SetTextureScale("_DetailAlbedoMap",Vector2.one*times);m.SetFloat("_DetailNormalMapScale",much);m.EnableKeyword("_DETAIL_MULX2");}
        if(strands){
            m.SetFloat("_AlphaToMask",1);   // with MSAA the edge of a strand covers part of a pixel instead of all or nothing
            m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",cut);m.EnableKeyword("_ALPHATEST_ON");m.SetOverrideTag("RenderType","TransparentCutout");m.renderQueue=2450;m.SetFloat("_Cull",0);m.doubleSidedGI=true;
            // Strips would mirror the surroundings like one grey sheet; strands do not.
            m.SetFloat("_EnvironmentReflections",0);m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            // A low sun turned the whole strip into one pale glint, and the hair went grey.
            m.SetFloat("_SpecularHighlights",0);m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        }
        m.enableInstancing=true;EditorUtility.SetDirty(m);return m;
    }
    internal static People20Library.Person Person(string name,bool fab=false,Func<string,Material[]> outfit=null,Action<People20Rig> fit=null,string modelStem=null){
        string dir=fab?Wardrobe:$"{Work}People/{name}/",stem=modelStem??(dir+name);
        string near=stem+"_near.fbx",mid=stem+"_mid.fbx";
        foreach(var f in new[]{near,mid}){
            var m=(ModelImporter)AssetImporter.GetAtPath(f);
            Plain(m);m.importAnimation=false;m.isReadable=true;m.importNormals=ModelImporterNormals.Import;m.importTangents=ModelImporterTangents.CalculateMikk;
            m.optimizeGameObjects=false;m.maxBonesPerVertex=4;
            if(name==Hero)m.globalScale=Stature27.HeroImport;   // HeroHeight27
            m.SaveAndReimport();
        }
        var avatar=Human((ModelImporter)AssetImporter.GetAtPath(near),TPose(near,false));
        bool hero=name==Hero,epic=fab||hero&&File.Exists(dir+name+"_face_color.png");
        Texture2D normal=null;var sheets=new string[0];
        if(!epic&&outfit==null){
            string bump=$"{dir}{name}_normal.png";
            var n=(TextureImporter)AssetImporter.GetAtPath(bump);
            if(n.textureType!=TextureImporterType.NormalMap){n.textureType=TextureImporterType.NormalMap;n.maxTextureSize=name==Hero?2048:1024;n.SaveAndReimport();}
            normal=AssetDatabase.LoadAssetAtPath<Texture2D>(bump);
            sheets=Directory.GetFiles(dir,name+"_look*.png").OrderBy(f=>f).Take(People20Rig.Outfits).Select(f=>f.Replace('\\','/')).ToArray();
        }

        var body=new GameObject(name);
        var model=(GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(near),body.transform,false);
        model.name="Body";
        var rig=body.AddComponent<People20Rig>();
        rig.animator=model.GetComponent<Animator>();if(!rig.animator)rig.animator=model.AddComponent<Animator>();
        if(!avatar)throw new Exception("no skeleton for "+name);rig.animator.avatar=avatar;rig.animator.applyRootMotion=false;rig.female=Women.Contains(name);rig.hero=hero;
        var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach(var s in skins){
            string part=s.name=="Holster"?"Holster":s.name.Contains("_near_")?s.name.Substring(s.name.LastIndexOf('_')+1):"head";
            s.sharedMaterials=outfit?.Invoke(part)??new[]{epic?Epic(part=="top"?"coat":part,fab):part=="hair"&&File.Exists($"{dir}{name}_hair.png")?Strands(name):Sheet(name,sheets[0],normal,hero?(part=="top"?"coat":part):"look0")};
            s.quality=SkinQuality.Bone4;s.updateWhenOffscreen=false;
            if(part=="head"){rig.skin=s;s.transform.SetAsFirstSibling();}
        }
        if(!rig.skin)rig.skin=skins[0];
        if(!hero)rig.looks=sheets.Select((f,i)=>Sheet(name,f,normal,"look"+i)).ToArray();
        if(name=="Jorge"&&outfit==null)rig.dark=Sheet(name,dir+name+"_look3.png",normal,"look3");
        if(outfit==null||name=="Danny")Dress37(name);
        // The middle mesh hangs on the same bones; the crowd is drawn from it.
        var other=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(mid));
        var from=other.GetComponentInChildren<SkinnedMeshRenderer>(true);
        var bones=model.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
        var holder=new GameObject("Middle");holder.transform.SetParent(rig.skin.transform.parent,false);
        holder.transform.SetLocalPositionAndRotation(rig.skin.transform.localPosition,rig.skin.transform.localRotation);holder.transform.localScale=rig.skin.transform.localScale;
        var to=holder.AddComponent<SkinnedMeshRenderer>();
        to.sharedMesh=from.sharedMesh;to.bones=from.bones.Select(b=>bones[b.name]).ToArray();to.rootBone=from.rootBone?bones[from.rootBone.name]:null;
        to.sharedMaterials=outfit!=null?outfit("mid"):epic?Mids.Select(k=>AssetDatabase.LoadAssetAtPath<Material>($"{(fab&&(k=="top"||k=="trousers"||k=="headshoes")?Wardrobe:$"{Work}People/{Hero}/")}{(k=="top"?"coat":k)}.mat")).ToArray():rig.skin.sharedMaterials;
        if(to.sharedMaterials.Any(m=>!m)||to.sharedMesh.subMeshCount!=to.sharedMaterials.Length)throw new Exception($"{name}: the far mesh has {to.sharedMesh.subMeshCount} parts for {to.sharedMaterials.Length} materials");to.enabled=false;rig.mid=to;
        UnityEngine.Object.DestroyImmediate(other);
        if(hero&&!fab)Coat(rig,skins.FirstOrDefault(s=>s.name.EndsWith("_top")),bones);
        // How far the back reaches behind the chest bone: bags hang there.
        float back=0,front=0,shoulder=0;var chest=bones["spine_03"].position;var points=new Mesh();rig.mid.BakeMesh(points,true);
        // Hair, jaw and neck hang over the shoulders: only points that move with the trunk or the collar bones count.
        var sharing=rig.mid.sharedMesh.boneWeights;var trunk=rig.mid.bones.Select(b=>b&&(b.name.StartsWith("spine_")||b.name.StartsWith("clavicle_"))).ToArray();var all=points.vertices;
        for(int i=0;i<all.Length;i++){var p=rig.mid.transform.TransformPoint(all[i]);if(Mathf.Abs(p.y-chest.y)<.08f&&Mathf.Abs(p.x-chest.x)<.12f)back=Mathf.Max(back,chest.z-p.z);
            if(Mathf.Abs(Mathf.Abs(p.x-chest.x)-.105f)<.03f&&p.y>chest.y-.1f&&trunk[sharing[i].boneIndex0]){front=Mathf.Max(front,p.z-chest.z);shoulder=Mathf.Max(shoulder,p.y-chest.y);}}
        UnityEngine.Object.DestroyImmediate(points);Debug.Log($"PEOPLE20 {name} back {back:F3} m behind the chest bone, front {front:F3}, shoulder {shoulder:F3} above it");
        fit?.Invoke(rig);
        string at=(fab?Dressing:Out)+name+".prefab";
        var prefab=PrefabUtility.SaveAsPrefabAsset(body,at);UnityEngine.Object.DestroyImmediate(body);
        if(!prefab||!prefab.GetComponent<People20Rig>())throw new Exception("the person was not saved: "+at);
        return new People20Library.Person{name=name,female=Women.Contains(name),prefab=prefab,back=back,front=front,shoulder=shoulder,looks=prefab.GetComponent<People20Rig>().looks};
    }
    // Unity Cloth on the hero's top: held at the shoulders and chest, loose at the hem.
    static void Coat(People20Rig rig,SkinnedMeshRenderer top,Dictionary<string,Transform> bones){
        if(!top)return;
        var cloth=top.gameObject.AddComponent<Cloth>();
        // No colliders: a lifted thigh pushed single points of the hem far out. The short leash below keeps it off the body.
        float waist=bones["spine_03"].position.y,hem=bones["thigh_l"].position.y;
        var points=cloth.vertices;var set=cloth.coefficients;int loose=0;
        // Cloth keeps its points in the space of the root bone.
        var space=(top.rootBone?top.rootBone:top.transform).localToWorldMatrix;
        for(int i=0;i<set.Length;i++){
            var p=space.MultiplyPoint3x4(points[i]);
            bool arm=Mathf.Abs(p.x-bones["pelvis"].position.x)>.24f;
            float free=arm?0:Mathf.InverseLerp(waist,hem,p.y);
            set[i].maxDistance=free*free*.025f;
            if(set[i].maxDistance>.002f)loose++;
        }
        cloth.coefficients=set;
        cloth.stretchingStiffness=.95f;cloth.bendingStiffness=.6f;cloth.damping=.25f;cloth.useGravity=true;
        cloth.worldVelocityScale=.35f;cloth.worldAccelerationScale=.35f;cloth.clothSolverFrequency=90;cloth.friction=.4f;
        rig.cloth=cloth;
        Debug.Log($"PEOPLE20 cloth {points.Length} points, {loose} loose, hem at {hem:F2}");
    }

    // ---------------------------------------------------------------- the clips
    [MenuItem("Amherst/Measure people's clips")]
    public static void Moves(){
        var library=AssetDatabase.LoadAssetAtPath<People20Library>("Assets/Resources/People20/library.asset");
        Measure(library);EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();
        Debug.Log($"PEOPLE20 clips measured, {library.clips.Length} clips");
    }
    // -executeMethod People20Build.MovesBatch
    public static void MovesBatch(){
        try{Moves();EditorApplication.Exit(0);}
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
    public static void Play308Batch(){
        try{
            var library=AssetDatabase.LoadAssetAtPath<People20Library>(Out+"library.asset");
            if(!library||!library.hero?.prefab||library.clips==null)throw new InvalidOperationException("Restore the people library first");
            var uses=PlayerClips().ToArray();
            var saved=library.clips.Where(c=>c.name.StartsWith("own_",StringComparison.Ordinal)).ToDictionary(c=>c.name);
            bool Changed(Use u)=>!saved.TryGetValue(u.name,out var c)||!c.clip||c.measurement!=u.measurement||
                AssetDatabase.GetAssetPath(c.clip)!=u.file||AssetImporter.GetAtPath(u.file)?.userData!=u.stamp;
            var changed=uses.Where(Changed).ToArray();
            Import(library,changed);
            foreach(var u in changed)saved[u.name]=Taken(null,u);
            Upright(library,saved);
            var keep=library.clips.Where(c=>!c.name.StartsWith("own_",StringComparison.Ordinal)&&
                c.name is not ("jump" or "fall_loop" or "land" or "vault" or "crouch_in" or "crouch_out"));
            var updated=keep.Concat(uses.Select(u=>saved[u.name])).ToArray();
            if(changed.Length>0||updated.Length!=library.clips.Length){
                library.clips=updated;
                EditorUtility.SetDirty(library);
                AssetDatabase.SaveAssetIfDirty(library);
            }
            Debug.Log($"PLAY308 measured {changed.Length} of {uses.Length} player takes");
            EditorApplication.Exit(0);
        }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
    // A wrong axis or scale still imports without an error. Stand the hero in each take that belongs upright.
    static void Upright(People20Library library,Dictionary<string,People20Library.Clip> takes){
        var stage=UnityEngine.Object.Instantiate(library.hero.prefab);
        try{
            var rig=stage.GetComponent<People20Rig>();
            var joints=stage.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
            foreach(var name in new[]{"own_idle","own_idle_b","own_walk","own_walk_start","own_jog","own_run","own_sprint","own_stairs_up","own_back","own_side_l"})
                for(int i=0;i<4;i++){
                    rig.Sample(takes[name].clip,takes[name].clip.length*i*.25f,name);
                    var head=stage.transform.InverseTransformPoint(joints["head"].position);
                    float foot=Mathf.Min(stage.transform.InverseTransformPoint(joints["foot_l"].position).y,stage.transform.InverseTransformPoint(joints["foot_r"].position).y);
                    if(i==0)Debug.Log($"PLAY308 stands {name} head {head.y:F2} foot {foot:F2} aside {new Vector2(head.x,head.z).magnitude:F2}");
                    if(head.y-foot<1.15f||Mathf.Abs(foot)>.35f||new Vector2(head.x,head.z).magnitude>.7f)
                        throw new InvalidDataException($"{name} does not stand: head {head} foot {foot}");
                }
        }finally{UnityEngine.Object.DestroyImmediate(stage);}
    }
    static void Import(People20Library library,Use[] uses){
        string biped="Assets/Folk9/skeleton.fbx";
        string manny=Directory.GetFiles(Work+"Clips","body_manny*.fbx").FirstOrDefault(),mover=Directory.GetFiles(Work+"Clips","body_mover*.fbx").FirstOrDefault()??manny;
        string epic=$"{Work}People/{(library.hero.name)}/{library.hero.name}_near.fbx";
        foreach(var file in uses.GroupBy(u=>u.file)){
            string kind=Path.GetFileName(Path.GetDirectoryName(file.Key));
            bool rocket=file.Key.StartsWith(Seats);
            string reference=rocket?biped:kind is "metahuman" or "own"?Body(epic):kind=="mover"?Body(mover):Body(manny);
            if(!AssetImporter.GetAtPath(file.Key))AssetDatabase.ImportAsset(file.Key,ImportAssetOptions.ForceSynchronousImport);
            var m=(ModelImporter)AssetImporter.GetAtPath(file.Key);
            string stamp=file.First().stamp??"people20-5";
            if(m.userData==stamp)continue;
            // A file with one top bone loses it on import, and with it the turn from Z up to Y up. The body then lies down.
            if(kind=="own")m.preserveHierarchy=true;
            Plain(m);m.importAnimation=true;m.animationCompression=ModelImporterAnimationCompression.Optimal;m.SaveAndReimport();
            // Made on another body: the T pose of that body with this file's own bone lengths.
            var top=AssetDatabase.LoadAssetAtPath<GameObject>(file.Key).transform;
            var own=top.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
            var d=TPose(reference,rocket);
            // Epic's clips are made on a smaller body than the reference: its hips stand lower by as much as its legs are shorter.
            string[] shin=rocket?new[]{"Bip01 L Calf","Bip01 L Foot"}:new[]{"calf_l","foot_l"};
            float legs=shin.Sum(n=>own[n].localPosition.magnitude)/shin.Sum(n=>d.skeleton.First(b=>b.name==n).position.magnitude);
            Debug.Log($"PEOPLE20 {Path.GetFileName(file.Key)} legs {legs:F3} of the reference");
            var kept=new List<SkeletonBone>{new SkeletonBone{name=top.name,position=top.localPosition,rotation=Quaternion.identity,scale=Vector3.one}};
            foreach(var b in d.skeleton.Skip(1)){
                if(!own.TryGetValue(b.name,out var t)||t==top)continue;
                var x=b;
                if(b.name=="root")x.rotation=d.skeleton[0].rotation*x.rotation;
                else if(b.name!="pelvis"&&b.name!="Bip01"&&b.name!="Bip01 Pelvis")x.position=t.localPosition;
                else x.position*=legs;
                kept.Add(x);
            }
            d.skeleton=kept.ToArray();d.human=d.human.Where(h=>own.ContainsKey(h.boneName)).ToArray();
            var take=m.defaultClipAnimations[0];
            m.clipAnimations=file.Select(u=>u.mirror).Distinct().Select(mirror=>new ModelImporterClipAnimation{
                name=mirror?"mirrored":"plain",takeName=take.takeName,firstFrame=take.firstFrame,lastFrame=take.lastFrame,loopTime=file.First().loop,mirror=mirror,
                lockRootRotation=true,keepOriginalOrientation=true,lockRootHeightY=true,keepOriginalPositionY=true,
                lockRootPositionXZ=kind is "metahuman" or "own"||rocket&&!file.First().name.StartsWith("walk")&&!file.First().name.StartsWith("run"),keepOriginalPositionXZ=true}).ToArray();
            m.userData=stamp;
            Human(m,d);
        }
    }
    static void Measure(People20Library library){
        var uses=Clips().ToArray();
        Import(library,uses);
        // Played on the hero's skeleton, the feet tell the speed.
        var stage=UnityEngine.Object.Instantiate(library.hero.prefab);
        var rig=stage.GetComponent<People20Rig>();
        library.humanScale=rig.animator.humanScale;
        library.clips=uses.Select(u=>Taken(rig,u)).ToArray();
        // Epic's standing pose bends the knees 13 and 17 degrees; more than that is ours.
        var joints=stage.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First().transform);
        rig.Sample(library.clips.First(c=>c.name=="idle_neutral_01").clip,.1f,"idle_neutral_01");
        float Bend(string k)=>Vector3.Angle(joints["calf_"+k].position-joints["thigh_"+k].position,joints["foot_"+k].position-joints["calf_"+k].position);
        Debug.Log($"PEOPLE20 standing knees left {Bend("l"):F0} right {Bend("r"):F0} degrees");
        UnityEngine.Object.DestroyImmediate(stage);
    }
    static People20Library.Clip Taken(People20Rig rig,Use u){
        var clip=AssetDatabase.LoadAllAssetsAtPath(u.file).OfType<AnimationClip>().First(c=>c.name==(u.mirror?"mirrored":"plain"));
        var made=new People20Library.Clip{name=u.name,gender=u.gender,clip=clip,contact=new byte[0],travel=new float[0]};
        if(u.name.StartsWith("own_")){
            if(!clip.isHumanMotion||clip.length<=0)throw new InvalidDataException(u.file);
            PlayerMarks(made,u);
        }else if(u.name.StartsWith("walk")||u.name.StartsWith("run"))Steps(rig,made,u.loop);
        return made;
    }
    // These roots stay fixed. Stage travel and shoe holds came from the 60 Hz export.
    static void PlayerMarks(People20Library.Clip c,Use u){
        var m=u.marks;
        int n=m.feet.Length-1;
        if(n<1||m.fps<=0||Mathf.Abs(c.clip.length*m.fps-n)>.51f||c.clip.isLooping!=m.loop)
            throw new InvalidDataException("Unexpected duration or loop "+c.name);
        foreach(var line in new[]{m.left,m.forward,m.up,m.turn})
            if(line!=null&&line.Length!=0&&line.Length!=n+1)throw new InvalidDataException(c.name);
        c.measurement=u.measurement;
        c.cycle=m.cycle;c.offset=u.mirror&&m.cycle>0?.5f:0;
        c.exitPhase=Mathf.Repeat(m.exitPhase+(u.mirror?.5f:0),1);
        c.height=m.height;c.shelf=m.shelf;c.hands=m.hands;
        c.forward=m.forward;c.up=m.up;
        c.turn=m.turn==null?null:m.turn.Select(angle=>u.mirror?angle:-angle).ToArray();
        c.contact=new byte[n];c.travel=new float[n+1];c.stride=new float[n+1];
        float lastX=0,lastZ=0;
        for(int i=0;i<=n;i++){
            float x=m.left?.Length>0?m.left[i]:0,z=m.forward?.Length>0?m.forward[i]:m.speed*i/m.fps;
            if(i>0)c.travel[i]=c.travel[i-1]+new Vector2(x-lastX,z-lastZ).magnitude;
            lastX=x;lastZ=z;
            if(i==n)break;
            int bits=m.feet[i]-'0';
            if((uint)bits>3)throw new InvalidDataException(c.name);
            c.contact[i]=(byte)(u.mirror?((bits&1)<<1)|(bits>>1):bits);
        }
        // A start joins the loop on its second touchdown. The opening hold is not a step.
        int touch=0;
        if(m.name.EndsWith("_start",StringComparison.Ordinal)){
            while(touch<n&&((m.feet[touch]-'0')&1)!=0)touch++;
            while(touch<n&&((m.feet[touch]-'0')&1)==0)touch++;
            if(touch==n)throw new InvalidDataException(c.name);
        }
        for(int i=0;i<=n;i++)
            c.stride[i]=m.cycle>0?c.travel[i]/m.cycle:
                (u.mirror?.5f:0)+m.exitPhase*Mathf.InverseLerp(touch,n,i);
        Debug.Log($"PLAY308 {c.name} {c.clip.length:F3}s cycle={c.cycle:F3} travel={c.travel[n]:F3}");
    }
    // The template bodies come as they were exported; the person is imported already.
    static readonly HashSet<string> plain=new HashSet<string>();
    static string Body(string path){
        path=path.Replace('\\','/');
        if(path.Contains("/People/")||!plain.Add(path))return path;
        var m=(ModelImporter)AssetImporter.GetAtPath(path);Plain(m);m.importAnimation=false;m.SaveAndReimport();
        return path;
    }
    static void Steps(People20Rig rig,People20Library.Clip c,bool loop){
        var bones=rig.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
        string[] parts={"foot_l","ball_l","foot_r","ball_r"};
        float length=c.clip.length;int n=Mathf.Max(8,Mathf.RoundToInt(length*60));
        var z=new float[4,n+1];var y=new float[4,n+1];
        for(int i=0;i<=n;i++){
            rig.Sample(c.clip,length*i/n,c.name);
            for(int k=0;k<4;k++){var p=rig.transform.InverseTransformPoint(bones[parts[k]].position);z[k,i]=p.z;y[k,i]=p.y;}
        }
        // Lowest each part gets: that is the ground under it.
        var ground=new float[4];for(int k=0;k<4;k++){ground[k]=float.MaxValue;for(int i=0;i<=n;i++)ground[k]=Mathf.Min(ground[k],y[k,i]);}
        float Low(int foot,int i)=>Mathf.Min(y[foot*2,i]-ground[foot*2],y[foot*2+1,i]-ground[foot*2+1]);
        c.contact=new byte[n+1];
        var speed=new float[n+1];
        for(int i=0;i<=n;i++){
            int a=Mathf.Max(0,i-1),b=Mathf.Min(n,i+1);float best=float.MaxValue;speed[i]=float.NaN;
            for(int foot=0;foot<2;foot++){
                float low=Low(foot,i);
                // The part of the foot nearest the ground is the one that stands still.
                int k=foot*2+(y[foot*2,i]-ground[foot*2]<y[foot*2+1,i]-ground[foot*2+1]?0:1);
                // A real walk swings the foot past only 2 to 3 cm up: going forward is not standing.
                bool swings=z[k,b]-z[k,a]>.35f*(b-a)*length/n;
                if(low<.03f&&!swings)c.contact[i]|=(byte)(1<<foot);
                if(low<.03f&&low<best){best=low;speed[i]=Mathf.Max(0,-(z[k,b]-z[k,a])/((b-a)*length/n));}
            }
        }
        // In the air the body keeps the speed it had.
        for(int i=0;i<=n;i++)if(float.IsNaN(speed[i])){
            int a=i,b=i;while(a>=0&&float.IsNaN(speed[a]))a--;while(b<=n&&float.IsNaN(speed[b]))b++;
            float va=a>=0?speed[a]:b<=n?speed[b]:0,vb=b<=n?speed[b]:va;speed[i]=Mathf.Lerp(va,vb,b>a?(i-a)/(float)(b-a):0);
        }
        // Left foot landing: the moment it is furthest ahead of the right one.
        float D(int i){if(loop)i=(i%n+n)%n;else i=Mathf.Clamp(i,0,n);return z[0,i]-z[2,i];}
        int near=Mathf.Max(3,Mathf.RoundToInt(.16f*n/length));
        var lands=new List<(int at,int foot)>();
        for(int i=0;i<(loop?n:n+1);i++)foreach(int foot in new[]{0,1}){
            float s=foot==0?1:-1,d=s*D(i);if(d<.1f)continue;
            bool top=true;for(int k=1;k<=near&&top;k++)if(s*D(i-k)>=d&&(s*D(i-k)>d||loop||i-k>=0)||s*D(i+k)>d)top=false;
            if(top)lands.Add((i,foot));
        }
        if(lands.Count==0){Debug.Log("PEOPLE20 no steps in "+c.name);c.cycle=0;return;}
        if(loop){
            c.strides=Mathf.Max(1,lands.Count(l=>l.foot==0));
            c.offset=(lands.Any(l=>l.foot==0)?lands.First(l=>l.foot==0).at:0)/(float)n;
            // While one foot carries the body, its ball goes back as fast as the ground does. Rolling over the heel is slower: counting
            // that too made clips too slow, and the shoes slid by as much.
            float gone=0;int held=0;
            for(int i=1;i<n;i++)for(int foot=0;foot<2;foot++){
                if(c.contact[i]!=1<<foot||y[foot*2+1,i]-ground[foot*2+1]>.03f)continue;
                gone+=(z[foot*2+1,i-1]-z[foot*2+1,i+1])*.5f;held++;
            }
            c.cycle=(held>4?gone*n/(held*length):speed.OrderBy(v=>v).Skip(n/4).Take(n/2).Average())*length/c.strides;
            c.travel=new float[0];
        }else{
            c.travel=new float[n+1];
            for(int i=1;i<=n;i++)c.travel[i]=c.travel[i-1]+(speed[i]+speed[i-1])*.5f*length/n;
            c.cycle=0;
            // Whole numbers are left landings, halves right ones, as in the loops.
            c.stride=new float[n+1];
            float first=lands[0].foot==0?1:.5f;var marks=new List<(float at,float value)>();
            foreach(var l in lands){float v=marks.Count==0?first:marks[marks.Count-1].value+.5f;if(marks.Count>0&&Mathf.Abs(Mathf.Repeat(v,1)-(l.foot==0?0:.5f))>.1f)continue;marks.Add((l.at,v));}
            float pace=marks.Count>1?.5f/((marks[marks.Count-1].at-marks[0].at)/(marks.Count-1)):.5f/(.5f*n/length);
            for(int i=0;i<=n;i++){
                float v=marks[0].value-(marks[0].at-i)*pace;
                for(int k=0;k+1<marks.Count;k++)if(i>=marks[k].at)v=Mathf.Lerp(marks[k].value,marks[k+1].value,(i-marks[k].at)/(marks[k+1].at-marks[k].at));
                if(i>=marks[marks.Count-1].at)v=marks[marks.Count-1].value+(i-marks[marks.Count-1].at)*pace;
                c.stride[i]=Mathf.Max(0,v);
            }
        }
        Debug.Log($"PEOPLE20 clip {c.name} {length:F2}s strides {c.strides} offset {c.offset:F2} cycle {c.cycle:F2} speed {(loop?c.cycle*c.strides/length:speed[n]):F2} own {c.clip.averageSpeed.z:F2} "+
            $"travel {(c.travel.Length>0?c.travel[n]:0):F2} lands {string.Join(" ",lands.Select(l=>(l.foot==0?"L":"R")+(l.at/(float)n).ToString("F2")))}");
    }
}
