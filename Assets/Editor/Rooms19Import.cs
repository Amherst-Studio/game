using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// The pictures of the walk-in rooms (tools/rooms19/pack.py writes them) and the four materials that carry their shaders
// into the player: Unity's own particle shaders, because they multiply the vertex colour in, which URP's Lit does not.
sealed class Rooms19Import : AssetPostprocessor
{
    void OnPreprocessTexture(){
        if(!assetPath.StartsWith("Assets/Resources/Rooms19/"))return;
        var t=(TextureImporter)assetImporter;
        var name=Path.GetFileNameWithoutExtension(assetPath);
        bool sheet=name=="print"||name=="decal"||name.StartsWith("sign_"),normal=name.EndsWith("_normal");
        t.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        t.sRGBTexture=sheet;
        t.alphaSource=name=="decal"?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;
        t.alphaIsTransparency=name=="decal";
        t.wrapMode=sheet?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
        t.filterMode=FilterMode.Trilinear;
        t.mipmapEnabled=true;
        t.anisoLevel=4;
        t.npotScale=TextureImporterNPOTScale.None;
        t.maxTextureSize=2048;
        t.textureCompression=sheet||normal?TextureImporterCompression.CompressedHQ:TextureImporterCompression.Compressed;
    }
}

sealed class Rooms19Templates : IPreprocessBuildWithReport
{
    public int callbackOrder=>0;
    public void OnPreprocessBuild(BuildReport report)=>Ensure();

    public static void Ensure(){
        Make("Solid","Universal Render Pipeline/Particles/Lit",null,false);
        Make("Surface","Universal Render Pipeline/Particles/Lit","_NORMALMAP",false);
        Make("Clear","Universal Render Pipeline/Particles/Lit",null,true);
        Make("Glow","Universal Render Pipeline/Particles/Unlit",null,false);
        AssetDatabase.SaveAssets();
    }
    static void Make(string name,string shader,string keyword,bool clear){
        const string folder="Assets/Resources/Rooms19";
        var path=folder+"/"+name+".mat";
        var old=AssetDatabase.LoadAssetAtPath<Material>(path);
        // Unity drops _NORMALMAP from a material that has no normal map: give it one, so the variant is in the build.
        var bump=keyword=="_NORMALMAP"?AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"/brick_normal.png"):null;
        if(old){
            if(bump&&!old.IsKeywordEnabled(keyword)){
                old.SetTexture("_BumpMap",bump);old.EnableKeyword(keyword);EditorUtility.SetDirty(old);
            }
            return;
        }
        var found=Shader.Find(shader);
        if(!found)throw new BuildFailedException("Rooms19: shader missing "+shader);
        var m=new Material(found){enableInstancing=true};
        m.SetFloat("_Cull",2);
        if(bump)m.SetTexture("_BumpMap",bump);
        if(keyword!=null)m.EnableKeyword(keyword);
        if(clear){
            m.SetFloat("_Surface",1);m.SetFloat("_SrcBlend",5);m.SetFloat("_DstBlend",10);
            m.SetFloat("_SrcBlendAlpha",1);m.SetFloat("_DstBlendAlpha",10);m.SetFloat("_ZWrite",0);
            m.SetFloat("_BlendModePreserveSpecular",0);      // or the room's reflection stays at full strength: frosted glass
            m.SetOverrideTag("RenderType","Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue=3000;
            m.SetShaderPassEnabled("ShadowCaster",false);
        }
        AssetDatabase.CreateAsset(m,path);
    }
}
