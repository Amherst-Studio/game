using UnityEngine;

namespace Amherst {
    // True-scale material layers on the town ground (Resources/GroundLayers/Ground.shadergraph, URP Lit).
    // The baked 1024 page stays the large-scale tint. Each square has a material of its own with its page in it,
    // so the bounced light sees its real colours.
    public sealed partial class Neighborhood {
        static readonly int GroundCellId=Shader.PropertyToID("_GroundCell"),GroundDistId=Shader.PropertyToID("_GroundDist");
        void InitGroundLayers(){
            // Leaf mould and moss under trees in place of bare dirt (GroundMix).
            Shader.SetGlobalFloat("_YardLitter",Valley.Off("litter")?0:1);
            GroundLayerTexture("_GroundAsphalt","worn_asphalt_Diffuse");
            GroundLayerTexture("_GroundAsphaltN","worn_asphalt_nor_gl");
            bool road=GroundLayerTexture("_GroundGrit","clean_asphalt","road_N");
            Shader.SetGlobalFloat("_RoadStudy",road?1:0);
            GroundLayerTexture("_GroundGrass","leafy_grass","Grass_B_BaseColor");
            bool grass=GroundLayerTexture("_GroundGrassN","leafy_grass_nor_gl","Grass_B_Normal");
            Shader.SetGlobalFloat("_GrassStudy",grass?1:0);
            GroundLayerTexture("_GroundSoil","forest_ground_04","Grass_Soil_A_Albedo");
            GroundLayerTexture("_GroundConcrete","CampusConcrete");
            Shader.SetGlobalFloat("_EdgeSoft",EdgeClean.On?1:0);
            // The page now holds only macro and meso colour.
            groundMix.SetFloat("_Layered",1);
            Debug.Log("AMHERST groundlayers ready: 7 textures");
            Shader.SetGlobalFloat("_Seam13Old",Valley.Has("-noseam13")?1:0);
        }
        static bool GroundLayerTexture(string name,string resource,string pack=null){
            var replacement=pack==null?null:Store22.Load<Texture2D>(pack);
            var texture=replacement!=null?replacement:Resources.Load<Texture2D>(resource);
            texture.wrapMode=TextureWrapMode.Repeat;texture.filterMode=FilterMode.Trilinear;
            texture.anisoLevel=4;
            Shader.SetGlobalTexture(name,texture);
            return replacement!=null;
        }
        // After every generator has finished with the distance page.
        void GroundLayerPage(Block block,Vector2 origin){
            var page=block.tile.ground;
            if(page!=null){
                block.groundLayerPage=new Texture2D(Aprons.Side,Aprons.Side,TextureFormat.RGBA32,false,true){
                    wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
                };
                block.groundLayerPage.LoadRawTextureData(page);block.groundLayerPage.Apply(false,true);
            }
            block.mat.SetVector(GroundCellId,new Vector4(origin.x,origin.y,page!=null?1:0,0));
            block.mat.SetTexture(GroundDistId,page!=null?block.groundLayerPage:Texture2D.blackTexture);
        }
    }
}
