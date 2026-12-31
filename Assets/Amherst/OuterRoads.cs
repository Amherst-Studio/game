using UnityEngine;

namespace Amherst {
    // Half-metre town paving is more precise than the old grass colour.
    // Keep authored pixels, land cover, walks and loose surfaces intact.
    internal static class OuterRoads {
        // Inclusive 144 m tile columns for each row starting at -34.
        // Largest contiguous run of whole cells inside the MassGIS
        // Amherst municipal polygon. Leave boundary cells alone.
        static readonly (int left,int right)[] rows={
            (0,-1),(10,13),(4,13),(-2,13),(-8,14),(-14,14),(-16,14),(-16,14),
            (-16,14),(-16,14),(-17,15),(-17,15),(-17,15),(-17,15),(-17,15),(-17,15),
            (-17,16),(-17,16),(-17,16),(-17,16),(-17,16),(-17,16),(-17,17),(-17,17),
            (-18,17),(-9,17),(-9,17),(-9,17),(-9,18),(-9,18),(-9,18),(-9,18),
            (-10,18),(-10,18),(-10,18),(-10,19),(-10,19),(-10,19),(-10,19),(-10,19),
            (-10,19),(-10,20),(-10,20),(-10,20),(-10,20),(-11,20),(-11,20),(-11,20),
            (-11,21),(-11,21),(-11,21),(-11,21),(-11,21),(-11,21),(-12,22),(-12,22),
            (-12,22),(-11,22),(-11,22),(-12,22),(-12,22),(-12,23),(-12,23),(-12,23),
            (-12,23),(-12,23),(-12,23),(-12,23),(-12,24),(-12,24),(-13,24),(-13,24),
            (-13,24),(-13,24),(-13,24),(-13,24),(-13,25),(-13,25),(-13,25),(-13,25),
            (-14,25),(-14,25),(-14,25),(-14,26),(-14,26),(-14,26),(-14,26),(-13,26),
            (-13,26),(-12,26),(-12,27),(-12,27),(-12,27),(-12,27),(-12,27),(-12,27),
            (-11,27),(-11,19),(-11,2),(-11,-1),(-5,-3),(0,-1),(0,-1),
        };

        internal static bool Includes(Vector2Int cell){
            int row=cell.y+34;
            if((uint)row>=rows.Length)return false;
            var limits=rows[row];
            if(cell.x<limits.left||cell.x>limits.right)return false;
            // Downtown and the authored campus have separate surface passes.
            if(cell.y>=8&&cell.y<=12&&cell.x>=-5&&cell.x<=-1)return false;
            if(cell.y>=-5&&cell.y<=3&&cell.x>=-11&&cell.x<=-4)return false;
            return true;
        }

        internal static void MatchPaving(WorldData.Tile tile){
            if(tile.ground==null||!Includes(tile.cell))return;
            var page=tile.ground;
            var pixels=tile.pixels;
            const int side=WorldData.Pixels;
            for(int y=0;y<side;y++){
                int i=y*side*4;
                int g=((y+1)*Aprons.Side+1)*4;
                for(int x=0;x<side;x++,i+=4,g+=4){
                    // R is signed distance in 1/60 m, G concrete, B gravel.
                    // Leave the blended fringe and unowned samples untouched.
                    if(page[g]<=135||page[g+3]<128||page[g+1]>=128||page[g+2]>=128)continue;
                    if(pixels[i+3]==2||pixels[i]!=146||pixels[i+1]!=155||pixels[i+2]!=67)continue;
                    pixels[i]=76;pixels[i+1]=77;pixels[i+2]=78;
                }
            }
        }
    }
}
