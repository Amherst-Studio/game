using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

// Serialized materials for the detail pass. A player build strips every
// shader variant that no serialized material uses, so runtime code must
// never build a material from Shader.Find. It loads one of these instead:
//   Resources.Load<Material>("Fx/<Name>")   or   Valley.Template("<Name>")
// and clones it with Valley.NewMaterial("<Name>").
// Called once from BuildAmherst.Mac(). Safe to run again: every template is
// rebuilt from the table below, so the table is the single source of truth.
public static class BuildExtras
{
    const string Folder="Assets/Resources/Fx";
    const string LitSource="Assets/Resources/TownSurface.mat";
    const string WhitePath=Folder+"/White.asset";

    // name, base, overrides.
    //   base       "HDRP/Lit" (a copy of TownSurface.mat: instanced, double sided, the variant the town already uses),
    //              "HDRP/Unlit", or the name of an EARLIER row.
    //   overrides  ';' separated. "_Float=1.5", "_Color=r,g,b,a", "_Texture=tex:Assets/Resources/File.png",
    //              "surface=transparent" or "surface=opaque", "queue=+5" (offset after validation), "keyword=_NAME".
    // APPEND ONLY. Never edit or reorder an existing row: add a new name at the end of the list.
    static readonly (string name,string source,string overrides)[] Table={
        // Opaque instanced Lit, exactly the town's own variant (no new shader variant, already warm).
        ("Lit","HDRP/Lit",""),
        // Lit with the emission keyword. Set _EmissiveColor (HDR, nits) and optionally _EmissiveColorMap at runtime.
        ("LitEmissive","Lit","_EmissiveColorMap=tex:"+WhitePath+";_EmissiveColor=0,0,0,1;_AlbedoAffectEmissive=0;_EmissiveExposureWeight=1"),
        // Alpha-tested Lit: leaves, fences, signs with cut-out shapes. Alpha comes from _BaseColorMap.a * _BaseColor.a.
        ("LitCutout","Lit","_AlphaCutoffEnable=1;_AlphaCutoff=.5"),
        // Alpha-blended Lit, no depth write, fogged.
        ("LitTransparent","Lit","surface=transparent;_BlendMode=0;_TransparentZWrite=0;_EnableFogOnTransparent=1;_EnableBlendModePreserveSpecularLighting=0;_TransparentDepthPrepassEnable=0;_TransparentDepthPostpassEnable=0;_TransparentWritingMotionVec=0;_TransparentSortPriority=0"),
        // Ground overlays (stains, puddles, patches, fallen leaves): transparent Lit drawn right after the lane paint
        // (sort priority -20; FilteredPaint is -31) and before every other transparent. Lift the mesh 5.5 mm off the ground.
        ("LitDecal","LitTransparent","_TransparentSortPriority=-20;_Smoothness=.3"),
        // HDRP/Unlit. _UnlitColor / _UnlitColorMap are written to the screen as they are: they do NOT darken at night.
        ("Unlit","HDRP/Unlit",""),
        ("UnlitTransparent","Unlit","surface=transparent;_BlendMode=0;_TransparentZWrite=0;_EnableFogOnTransparent=1;_DoubleSidedEnable=1"),
        ("UnlitAdditive","Unlit","surface=transparent;_BlendMode=1;_TransparentZWrite=0;_EnableFogOnTransparent=1;_DoubleSidedEnable=1"),
        // ---- builders append below this line ----
        // Record-built town (Fabric.cs): single sided; detail map on the second UV set, in metres.
        ("FabricPlain","Lit","_DoubleSidedEnable=0"),
        ("FabricLit","FabricPlain","_DetailMap=tex:Assets/Resources/Fabric/brick_detail.png;_UVDetail=1;_UVDetailsMappingMask=0,1,0,0;_LinkDetailsWithBase=0"),
        ("FabricGlow","LitEmissive","_DoubleSidedEnable=0;_EmissiveExposureWeight=0"),
    };

    // A fault here must not stop the game from building: it is reported loudly and the runtime falls back to TownSurface.
    public static void Ensure(){
        Folk9Bake.Ensure();   // townspeople and motion (Folk9Bake.cs)
        Move10Bake.Ensure();  // crouch, run start and stop (Move10Bake.cs)
        try{StockShaders();Build();BounceShaders();Flora13Templates();}
        catch(Exception e){
            Debug.LogError("AMHERST build extras failed: "+e.Message);
            Debug.LogException(e);
        }
    }
    // Every HDRP/Lit material in Resources is drawn by Amherst/TownLit (the stock Lit surface plus the world-space
    // bounce). The swap is the last step: templates are built and validated on the stock shader.
    const string TownLitPath="Assets/Resources/Bounce/TownLit.shader";
    static void StockShaders(){
        var town=AssetDatabase.LoadAssetAtPath<Shader>(TownLitPath);
        var stock=Shader.Find("HDRP/Lit");
        foreach(var mat in LitMaterials())if(town&&mat.shader==town)Swap(mat,stock);
    }
    static void BounceShaders(){
        var town=AssetDatabase.LoadAssetAtPath<Shader>(TownLitPath);
        if(!town)throw new BuildFailedException("TownLit shader missing");
        var foliage=AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>(Profiles+"FoliageDiffusionProfile.asset");
        if(!foliage)throw new BuildFailedException("Diffusion profiles missing");
        int leaves=0,swapped=0;
        // Leaf cards let the sun through (translucent).
        foreach(string path in new[]{"Assets/Resources/Canopy.mat",Folder+"/CanopyNear.mat"}){
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat)continue;
            var own=mat.shader;Swap(mat,Shader.Find("HDRP/Lit"));
            mat.SetFloat("_MaterialID",5);mat.SetFloat("_Thickness",.7f);mat.SetFloat("_TransmissionMask",1);
            HDMaterial.SetDiffusionProfile(mat,foliage);
            HDMaterial.ValidateMaterial(mat);
            if(!mat.IsKeywordEnabled("_MATERIAL_FEATURE_TRANSMISSION"))throw new BuildFailedException(path+" has no transmission");
            if(own!=town&&own.name!="HDRP/Lit")Swap(mat,own);
            EditorUtility.SetDirty(mat);leaves++;
        }
        foreach(var mat in LitMaterials()){
            if(mat.shader.name!="HDRP/Lit")continue;
            Swap(mat,town);EditorUtility.SetDirty(mat);swapped++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("AMHERST bounce shaders ready: "+swapped+" materials, "+leaves+" leaf");
    }
    // The new plants (Flora13.cs): the leaf card material of the old trees on a shader that reads vertex colour,
    // and the same without the sun coming through for their bark.
    static void Flora13Templates(){
        const string folder="Assets/Resources/Flora13/";
        var shader=AssetDatabase.LoadAssetAtPath<Shader>(folder+"Flora13.shader");
        var canopy=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Canopy.mat");
        var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"bark_maple_normal.png");
        var albedo=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"bark_maple_albedo.png");
        if(!shader||!canopy||!normal||!albedo)throw new BuildFailedException("Flora13 sources missing");
        foreach(bool leaf in new[]{true,false}){
            string path=folder+(leaf?"Flora13Leaf.mat":"Flora13Bark.mat");
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(canopy){name=leaf?"Flora13Leaf":"Flora13Bark"};AssetDatabase.CreateAsset(mat,path);}
            mat.shader=Shader.Find("HDRP/Lit");
            mat.CopyPropertiesFromMaterial(canopy);
            mat.SetTexture("_BaseColorMap",albedo);mat.SetTexture("_NormalMap",normal);
            mat.SetFloat("_NormalScale",leaf?.45f:.8f);
            // Alpha test on the bark too, so that its levels can dissolve.
            mat.SetFloat("_AlphaCutoffEnable",1);mat.SetFloat("_AlphaCutoff",.5f);
            mat.SetFloat("_Smoothness",leaf?.24f:.14f);
            if(!leaf){
                mat.SetFloat("_MaterialID",1);mat.SetFloat("_TransmissionMask",0);
                mat.SetFloat("_DoubleSidedEnable",0);
            }
            mat.enableInstancing=true;
            HDMaterial.ValidateMaterial(mat);
            Check(mat,"_ALPHATEST_ON");
            Swap(mat,shader);
            EditorUtility.SetDirty(mat);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("AMHERST flora13 materials ready");
    }
    const string Profiles="Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/";
    static void Swap(Material mat,Shader shader){
        if(mat.shader==shader)return;
        var keywords=mat.shaderKeywords;int queue=mat.renderQueue;
        mat.shader=shader;mat.shaderKeywords=keywords;mat.renderQueue=queue;
    }
    static IEnumerable<Material> LitMaterials(){
        foreach(string guid in AssetDatabase.FindAssets("t:Material",new[]{"Assets/Resources"})){
            var mat=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if(mat&&mat.shader)yield return mat;
        }
    }
    static void Build(){
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Resources","Fx");
        var white=AssetDatabase.LoadAssetAtPath<Texture2D>(WhitePath);
        if(!white){
            white=new Texture2D(4,4,TextureFormat.RGBA32,false,false){name="White",wrapMode=TextureWrapMode.Repeat};
            var pixels=new Color32[16];
            for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(255,255,255,255);
            white.SetPixels32(pixels);white.Apply(false,false);
            AssetDatabase.CreateAsset(white,WhitePath);
        }
        var built=new Dictionary<string,Material>();
        foreach(var row in Table){
            if(built.ContainsKey(row.name))throw new BuildFailedException("Duplicate material template "+row.name);
            Material source;
            bool scratch=false;
            if(row.source=="HDRP/Lit")source=AssetDatabase.LoadAssetAtPath<Material>(LitSource);
            else if(row.source=="HDRP/Unlit"){
                var shader=Shader.Find("HDRP/Unlit");
                if(!shader)throw new BuildFailedException("HDRP/Unlit shader not found");
                source=new Material(shader);scratch=true;
            }else if(!built.TryGetValue(row.source,out source))
                throw new BuildFailedException("Template "+row.name+" is based on "+row.source+", which is not an earlier row");
            if(!source)throw new BuildFailedException("Missing base material for template "+row.name);
            string path=Folder+"/"+row.name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){
                mat=new Material(source){name=row.name};
                AssetDatabase.CreateAsset(mat,path);
            }else{
                mat.shader=source.shader;
                mat.CopyPropertiesFromMaterial(source);
            }
            if(scratch)UnityEngine.Object.DestroyImmediate(source);
            Apply(mat,row.name,row.overrides);
            EditorUtility.SetDirty(mat);
            built.Add(row.name,mat);
        }
        Check(built["LitEmissive"],"_EMISSIVE_COLOR_MAP");
        Check(built["LitCutout"],"_ALPHATEST_ON");
        Check(built["LitTransparent"],"_SURFACE_TYPE_TRANSPARENT");
        Check(built["LitDecal"],"_SURFACE_TYPE_TRANSPARENT");
        Check(built["UnlitTransparent"],"_SURFACE_TYPE_TRANSPARENT");
        Check(built["UnlitAdditive"],"_SURFACE_TYPE_TRANSPARENT");
        Check(built["FabricLit"],"_DETAIL_MAP");
        Check(built["FabricGlow"],"_EMISSIVE_COLOR_MAP");
        // One instanced material per custom shader in Resources/Fx, created once and then left alone.
        int shaders=0;
        foreach(string guid in AssetDatabase.FindAssets("t:Shader",new[]{Folder})){
            string file=AssetDatabase.GUIDToAssetPath(guid);
            if(!file.EndsWith(".shader",StringComparison.OrdinalIgnoreCase))continue;
            string name=Path.GetFileNameWithoutExtension(file);
            if(built.ContainsKey(name))throw new BuildFailedException("Shader "+file+" has the name of a material template");
            shaders++;
            string path=Folder+"/"+name+".mat";
            var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(file);
            if(!shader)throw new BuildFailedException("Shader failed to import: "+file);
            if(existing){
                if(existing.shader!=shader){existing.shader=shader;EditorUtility.SetDirty(existing);}
                if(!existing.enableInstancing){existing.enableInstancing=true;EditorUtility.SetDirty(existing);}
                continue;
            }
            AssetDatabase.CreateAsset(new Material(shader){name=name,enableInstancing=true},path);
        }
        GroundLayerTemplate();
        AssetDatabase.SaveAssets();
        Debug.Log("AMHERST build extras ready: "+built.Count+" templates, "+shaders+" shader materials");
    }
    // The town ground: HDRP/Lit with true-scale layers (Resources/GroundLayers).
    static void GroundLayerTemplate(){
        var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/GroundLayers/GroundLit.shader");
        var bed=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Weatherbed.mat");
        if(!shader||!bed)throw new BuildFailedException("Ground layer sources missing");
        const string path="Assets/Resources/GroundLayers/GroundLit.mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){mat=new Material(bed){name="GroundLit"};mat.shader=shader;AssetDatabase.CreateAsset(mat,path);}
        else{mat.shader=shader;mat.CopyPropertiesFromMaterial(bed);}
        mat.shaderKeywords=bed.shaderKeywords;
        mat.renderQueue=bed.renderQueue;
        foreach(var pass in new[]{"TransparentDepthPrepass","TransparentDepthPostpass","TransparentBackface","RayTracingPrepass","MOTIONVECTORS"})
            mat.SetShaderPassEnabled(pass,false);
        EditorUtility.SetDirty(mat);
    }
    static void Check(Material mat,string keyword){
        if(!mat.IsKeywordEnabled(keyword))throw new BuildFailedException("Template "+mat.name+" lost keyword "+keyword);
        if(!mat.enableInstancing)throw new BuildFailedException("Template "+mat.name+" is not instanced");
    }
    static void Apply(Material mat,string name,string overrides){
        var plain=CultureInfo.InvariantCulture;
        bool surface=false,transparent=false;
        int queue=0;
        foreach(string raw in overrides.Split(';')){
            string item=raw.Trim();
            if(item.Length==0)continue;
            int cut=item.IndexOf('=');
            if(cut<=0)throw new BuildFailedException("Template "+name+": expected key=value, got "+item);
            string key=item.Substring(0,cut).Trim(),value=item.Substring(cut+1).Trim();
            if(key=="surface"){surface=true;transparent=value=="transparent";continue;}
            if(key=="queue"){queue=int.Parse(value,NumberStyles.AllowLeadingSign,plain);continue;}
            if(key=="keyword"){mat.EnableKeyword(value);continue;}
            if(!mat.HasProperty(key))throw new BuildFailedException("Template "+name+": "+mat.shader.name+" has no property "+key);
            if(value.StartsWith("tex:",StringComparison.Ordinal)){
                var texture=AssetDatabase.LoadAssetAtPath<Texture>(value.Substring(4));
                if(!texture)throw new BuildFailedException("Template "+name+": texture not found "+value.Substring(4));
                mat.SetTexture(key,texture);
                continue;
            }
            var parts=value.Split(',');
            if(parts.Length==1)mat.SetFloat(key,float.Parse(parts[0],NumberStyles.Float,plain));
            else{
                var v=Vector4.zero;
                for(int i=0;i<parts.Length&&i<4;i++)v[i]=float.Parse(parts[i],NumberStyles.Float,plain);
                if(parts.Length==3)v.w=1;
                mat.SetVector(key,v);
            }
        }
        mat.enableInstancing=true;
        if(surface)HDMaterial.SetSurfaceType(mat,transparent);
        // Recompute the render queue from the surface type, sort priority and alpha clipping.
        if(mat.HasProperty("_SurfaceType"))HDMaterial.SetRenderingPass(mat,HDMaterial.RenderingPass.Default);
        HDMaterial.ValidateMaterial(mat);
        if(queue!=0)mat.renderQueue+=queue;
    }
}
