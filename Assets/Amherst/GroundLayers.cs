using UnityEngine;

namespace Amherst {
    // True-scale material layers on the town ground (Resources/GroundLayers).
    // The baked 1024 page stays the large-scale tint. Off with -nogroundlayers
    // and in classic runs.
    public sealed partial class Neighborhood {
        Shader groundLayerShader;
        MaterialPropertyBlock groundLayerProps;
        void InitGroundLayers(){
            // Leaf mould and moss under trees in place of bare dirt (GroundMix).
            Shader.SetGlobalFloat("_YardLitter",Valley.Off("litter")?0:1);
            if(Valley.Off("groundlayers"))return;
            var template=Resources.Load<Material>("GroundLayers/GroundLit");
            if(template==null||!template.shader.isSupported){Debug.LogWarning("AMHERST groundlayers disabled: no shader");return;}
            groundLayerShader=template.shader;
            groundLayerProps=new MaterialPropertyBlock();
            GroundLayerTexture("_GroundAsphalt","worn_asphalt_Diffuse");
            GroundLayerTexture("_GroundAsphaltN","worn_asphalt_nor_gl");
            GroundLayerTexture("_GroundGrit","clean_asphalt");
            GroundLayerTexture("_GroundGrass","leafy_grass");
            GroundLayerTexture("_GroundGrassN","leafy_grass_nor_gl");
            GroundLayerTexture("_GroundSoil","forest_ground_04");
            GroundLayerTexture("_GroundConcrete","CampusConcrete");
            Shader.SetGlobalFloat("_EdgeSoft",EdgeClean.On?1:0);
            // The page now holds only macro and meso colour.
            groundMix.SetFloat("_Layered",1);
            Debug.Log("AMHERST groundlayers ready: 7 textures");
            Shader.SetGlobalFloat("_Seam13Old",Valley.Has("-noseam13")?1:0);
        }
        static void GroundLayerTexture(string name,string resource){
            var texture=Resources.Load<Texture2D>(resource);
            texture.wrapMode=TextureWrapMode.Repeat;texture.filterMode=FilterMode.Trilinear;
            texture.anisoLevel=4;
            Shader.SetGlobalTexture(name,texture);
        }
        void GroundLayerAttach(Block block,Vector2 origin){
            if(groundLayerShader!=null)block.mat.shader=groundLayerShader;
        }
        // After every generator has finished with the distance page.
        void GroundLayerPage(Block block,Vector2 origin){
            if(groundLayerShader==null)return;
            var page=block.tile.ground;
            if(page!=null){
                block.groundLayerPage=new Texture2D(Aprons.Side,Aprons.Side,TextureFormat.RGBA32,false,true){
                    wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
                };
                block.groundLayerPage.LoadRawTextureData(page);block.groundLayerPage.Apply(false,true);
            }
            groundLayerProps.Clear();
            groundLayerProps.SetVector("_GroundCell",new Vector4(origin.x,origin.y,page!=null?1:0,0));
            groundLayerProps.SetTexture("_GroundDist",page!=null?block.groundLayerPage:Texture2D.blackTexture);
            block.surface.GetComponent<MeshRenderer>().SetPropertyBlock(groundLayerProps);
        }
    }
}
