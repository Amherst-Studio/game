using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

// Keep the HDRP/Lit transparent variant and a reusable coverage texture in
// Resources. Pigment color matches the original quantized campus swatch.
public static class PrepareLaneFilter {
    public static void Ensure(Material source) {
        const string maskPath="Assets/Resources/FilteredBrush.asset";
        const string paintPath="Assets/Resources/FilteredPaint.mat";
        var mask=AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
        if(!mask){
            mask=new Texture2D(128,256,TextureFormat.RGBA32,true,false);
            var pixels=new Color32[128*256];
            for(int i=0;i<pixels.Length;i++){
                int x=i%128,y=i/128;
                byte cover=(byte)(x>=60&&x<68&&y>=32&&y<224?255:0);
                pixels[i]=new Color32(197,189,180,cover);
            }
            mask.name="FilteredBrush";
            mask.SetPixels32(pixels);
            mask.filterMode=FilterMode.Trilinear;
            mask.wrapMode=TextureWrapMode.Clamp;
            mask.anisoLevel=16;
            mask.Apply(true,false);
            AssetDatabase.CreateAsset(mask,maskPath);
        }
        var mat=AssetDatabase.LoadAssetAtPath<Material>(paintPath);
        if(!mat){
            mat=new Material(source){name="FilteredPaint"};
            mat.SetTexture("_BaseColorMap",mask);
            mat.SetColor("_BaseColor",Color.white);
            mat.SetFloat("_Smoothness",.23f);
            mat.SetFloat("_BlendMode",0);
            mat.SetFloat("_TransparentSortPriority",-31);
            mat.SetFloat("_EnableBlendModePreserveSpecularLighting",0);
            mat.SetFloat("_AlphaCutoffEnable",0);
            mat.SetFloat("_TransparentZWrite",0);
            mat.SetFloat("_TransparentDepthPrepassEnable",0);
            mat.SetFloat("_TransparentDepthPostpassEnable",0);
            mat.SetFloat("_TransparentWritingMotionVec",0);
            HDMaterial.SetSurfaceType(mat,true);
            HDMaterial.SetRenderingPass(mat,HDMaterial.RenderingPass.Default);
            HDMaterial.ValidateMaterial(mat);
            AssetDatabase.CreateAsset(mat,paintPath);
        }
        if(!mat.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT")||mat.GetFloat("_ZWrite")!=0||
            mat.GetFloat("_EnableBlendModePreserveSpecularLighting")!=0||mat.renderQueue>=2971||
            mat.renderQueue<2900||mat.GetTexture("_BaseColorMap")!=mask||mask.mipmapCount!=9)
            throw new System.InvalidOperationException("Review filtered coverage material");
        Debug.Log("AMHERST FilteredPaint ready, queue "+mat.renderQueue);
    }
}
