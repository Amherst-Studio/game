using System;
using UnityEditor;

// Pick the large player material sheets by path. Source dimensions aren't reliable before import.
sealed class TextureStreamingImport : AssetPostprocessor
{
    public override uint GetVersion()=>2; // Reimport cached textures when this policy changes.
    public override int GetPostprocessOrder()=>20; // After PropsAssets marks the readable corn atlas.

    void OnPreprocessTexture(){
        if(!Surface(assetPath))return;
        var t=(TextureImporter)assetImporter;
        if(t.streamingMipmaps||!t.mipmapEnabled||t.isReadable||t.ignoreMipmapLimit||t.vtOnly)return;
        if(t.textureShape!=TextureImporterShape.Texture2D||
            t.textureType is not (TextureImporterType.Default or TextureImporterType.NormalMap))return;
        t.streamingMipmaps=true;
    }

    static bool Surface(string path){
        const string root="Assets/Resources/";
        string folder=path.Substring(0,path.LastIndexOf('/')+1);
        string file=path.Substring(folder.Length);
        string suffix=file.Substring(file.LastIndexOf('_')+1);
        if(folder.StartsWith("Assets/MetaHumans/People/",StringComparison.Ordinal))
            return suffix is "hair.png" or "normal.png" or "color.png" or "mask.png" or
                "look0.png" or "look1.png" or "look2.png" or "look3.png";

        // HoseReel and Leaves are 512px. Print.png is used for blitting.
        bool prop=suffix is "Base.png" or "Base.jpg" or "Normal.png" or "Mask.png" or "Glow.png";
        if(folder.StartsWith(PropsImport.Home,StringComparison.Ordinal))
            return prop&&folder!=PropsImport.Home+"HoseReel/";

        return folder switch {
            Props32People.Home or Props32Wheels.Home => prop,
            Props32Town.Home => prop||file=="Rider88Cloth.png",
            Props32Races.Home => prop&&!file.StartsWith("Leaves_",StringComparison.Ordinal),
            "Assets/Shelter28/Model/" => suffix is "color.png" or "mask.png" or "normal.png",
            root+"Fabric/" => suffix is "base.png" or "mask.png" or "normal.png",
            root+"Heist29/" => file is "Bays.png" or "Enamel.png",
            root+"Triumph/" => file is "motorcycle_color.png" or "motorcycle_normal.png",
            root+"Valley127/" => file is "Finish.png" or "Wear.png",
            root+"Wild22/" => file is "doe-body.png" or "doe-head.png",
            root+"Factions28/" => file=="bike.png",
            root+"Rooms19/" => file is "print.png" or "decal.png" || file.StartsWith("sign_",StringComparison.Ordinal),
            // Only limbs avoid the direct instanced draw of the last tree LOD.
            root+"Trees18/" => file is "Limbs_albedo.png" or "Limbs_normal.png" or
                "LimbsWhitePine_albedo.png" or "LimbsWhitePine_normal.png",
            root+"GroundLayers/" => file is "asphalt_normal.jpg" or "road_wear.png",
            // Restored town surfaces share the root with maps, sky, blit sources and procedural foliage.
            root => file is
                "ApronBitumen.png" or "AsphaltWork.png" or "BankGranite.png" or "Bark.png" or "Bracken.jpg" or "Brick.png" or "CampusConcrete.png" or
                "ChapelStone.png" or "Cinder.jpg" or "CommonBitumen.png" or "CommonWalk.png" or
                "CourtPair.jpg" or "CurbStone.png" or "DistrictBrick.png" or "DistrictSigns.png" or "Fronds.png" or "GraniteBand.png" or
                "HallBrick.png" or "HallTile.png" or "HomePaint.png" or "Infield.jpg" or "LibraryPavers.png" or
                "Membrane.png" or "MillMaterials.png" or "NorthStone.png" or "PavementGrain.png" or "PavementGrainNormal.png" or
                "PlaygroundBark.png" or "RoadPlates.png" or "SchoolLettering.png" or "SchoolRoute.png" or "ScoredConcrete.png" or
                "Softball.jpg" or "StreetExtra.png" or "TrailBoards.png" or "TrailGrass.png" or "TransitCards.png" or
                "Tuft.jpg" or "WildGrass.jpg" or "northern_foliage.png" or
                "clean_asphalt.jpg" or "facades.png" or "red_bricks_04.jpg" or "red_sandstone_wall.jpg" or
                "roof_slates_03.jpg" or "streetSigns.png" or "worn_asphalt_Diffuse.jpg",
            _ => false
        };
    }
}
