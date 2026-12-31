using UnityEngine;

namespace Amherst {
    // Half-metre town paving is more precise than the old grass colour.
    // Keep authored pixels, land cover, walks and loose surfaces intact.
    internal static class OuterRoads {
        // MassGIS municipalities, Amherst outline in east/south map metres.
        // Rows start at tile -34. The inner pair covers whole tiles, the
        // outer pair also admits tiles cut by the municipal boundary.
        static readonly (int left,int right,int west,int east)[] rows={
            (0,-1,9,14),(10,13,3,14),(4,13,-3,14),(-2,13,-9,15),(-8,14,-15,15),
            (-14,14,-17,15),(-16,14,-17,15),(-16,14,-17,15),(-16,14,-17,15),(-16,14,-18,16),
            (-17,15,-18,16),(-17,15,-18,16),(-17,15,-18,16),(-17,15,-18,16),(-17,15,-18,16),
            (-17,15,-18,17),(-17,16,-18,17),(-17,16,-18,17),(-17,16,-18,17),(-17,16,-18,17),
            (-17,16,-18,17),(-17,16,-18,18),(-17,17,-18,18),(-17,17,-19,18),(-18,17,-19,18),
            (-9,17,-19,18),(-9,17,-19,18),(-9,17,-10,19),(-9,18,-10,19),(-9,18,-10,19),
            (-9,18,-10,19),(-9,18,-11,19),(-10,18,-11,19),(-10,18,-11,19),(-10,18,-11,20),
            (-10,19,-11,20),(-10,19,-11,20),(-10,19,-11,20),(-10,19,-11,20),(-10,19,-11,20),
            (-10,19,-11,21),(-10,20,-11,21),(-10,20,-11,21),(-10,20,-11,21),(-10,20,-12,21),
            (-11,20,-12,21),(-11,20,-12,21),(-11,20,-12,22),(-11,21,-12,22),(-11,21,-12,22),
            (-11,21,-12,22),(-11,21,-12,22),(-11,21,-12,22),(-11,21,-13,23),(-12,22,-13,23),
            (-12,22,-13,23),(-12,22,-13,23),(-11,22,-13,23),(-11,22,-13,23),(-12,22,-13,23),
            (-12,22,-13,24),(-12,23,-13,24),(-12,23,-13,24),(-12,23,-13,24),(-12,23,-13,24),
            (-12,23,-13,24),(-12,23,-13,24),(-12,23,-13,25),(-12,24,-13,25),(-12,24,-14,25),
            (-13,24,-14,25),(-13,24,-14,25),(-13,24,-14,25),(-13,24,-14,25),(-13,24,-14,25),
            (-13,24,-14,26),(-13,25,-14,26),(-13,25,-14,26),(-13,25,-14,26),(-13,25,-15,26),
            (-14,25,-15,26),(-14,25,-15,26),(-14,25,-15,27),(-14,26,-15,27),(-14,26,-15,27),
            (-14,26,-15,27),(-14,26,-15,27),(-13,26,-15,27),(-13,26,-15,27),(-12,26,-14,28),
            (-12,27,-13,28),(-12,27,-13,28),(-12,27,-13,28),(-12,27,-13,28),(-12,27,-13,28),
            (-12,27,-13,28),(-11,27,-13,29),(-11,19,-12,29),(-11,2,-12,20),(-11,-1,-12,18),
            (-5,-3,-12,15),(0,-1,-9,13),(0,-1,-8,-7),
        };
        static readonly Vector2[] boundary={
            new Vector2(2578.608f,-1941.969f),new Vector2(2578.608f,-1941.919f),
            new Vector2(3133.120f,1655.430f),new Vector2(3517.275f,4279.391f),
            new Vector2(4183.864f,9103.545f),new Vector2(3081.125f,9207.562f),
            new Vector2(2976.120f,9215.899f),new Vector2(2907.474f,9231.321f),
            new Vector2(2626.999f,9407.217f),new Vector2(2242.889f,9475.103f),
            new Vector2(2020.293f,9587.410f),new Vector2(1763.384f,9746.043f),
            new Vector2(1397.120f,9429.401f),new Vector2(1307.905f,9302.292f),
            new Vector2(1173.857f,9424.189f),new Vector2(893.382f,9390.243f),
            new Vector2(686.369f,9288.405f),new Vector2(516.849f,9341.491f),
            new Vector2(392.412f,9380.353f),new Vector2(-528.787f,9755.594f),
            new Vector2(-796.624f,9647.548f),new Vector2(-975.277f,9786.728f),
            new Vector2(-1067.916f,9836.415f),new Vector2(-1335.076f,9595.405f),
            new Vector2(-1466.141f,9567.347f),new Vector2(-1659.420f,9525.694f),
            new Vector2(-1893.799f,7756.876f),new Vector2(-2133.050f,7816.746f),
            new Vector2(-1711.704f,3335.798f),new Vector2(-1793.588f,3347.536f),
            new Vector2(-1767.489f,2763.686f),new Vector2(-1685.377f,2750.416f),
            new Vector2(-1365.919f,-1277.459f),new Vector2(-2616.768f,-1120.455f),
            new Vector2(-2404.596f,-4127.081f),new Vector2(-1315.045f,-4316.238f),
            new Vector2(1275.332f,-4723.987f),new Vector2(2067.715f,-4867.555f),
        };

        static bool Candidate(Vector2Int cell,out bool whole){
            whole=false;
            int row=cell.y+34;
            if((uint)row>=rows.Length)return false;
            var limits=rows[row];
            if(cell.x<limits.west||cell.x>limits.east)return false;
            if(cell.y>=8&&cell.y<=12&&cell.x>=-5&&cell.x<=-1)return false;
            if(cell.y>=-5&&cell.y<=3&&cell.x>=-11&&cell.x<=-4)return false;
            whole=cell.x>=limits.left&&cell.x<=limits.right;
            return true;
        }

        static bool Inside(float x,float y){
            bool inside=false;
            var a=boundary[boundary.Length-1];
            foreach(var b in boundary){
                if((a.y>y)!=(b.y>y)&&x<a.x+(y-a.y)*(b.x-a.x)/(b.y-a.y))inside=!inside;
                a=b;
            }
            return inside;
        }

        internal static bool Includes(Vector2Int cell,Vector2 local){
            if(!Candidate(cell,out bool whole))return false;
            if(whole)return true;
            var p=WorldData.Origin(cell)+local;
            return Inside(p.x,p.y);
        }

        // Drive 818 crosses the edge of the campus exclusion. This window
        // is over two metres inside its surveyed paving. Keep the rest of
        // the tile excluded, including for loose-surface queries.
        static void MatchWestDrive(WorldData.Tile tile){
            var page=tile.ground;
            var pixels=tile.pixels;
            for(int y=65;y<75;y++){
                for(int x=206;x<222;x++){
                    int g=((y+1)*Aprons.Side+x+1)*4;
                    if(page[g]!=255||page[g+3]<128||page[g+1]>=128||page[g+2]>=128)continue;
                    int i=(y*WorldData.Pixels+x)*4;
                    // Only legacy cover 5 where the tint triggers LooseGround.
                    if(pixels[i+3]!=5)continue;
                    if(pixels[i+1]<=pixels[i+2]*1.35f&&pixels[i]<=pixels[i+2]*1.46f)continue;
                    pixels[i]=76;pixels[i+1]=77;pixels[i+2]=78;
                }
            }
        }

        internal static void MatchPaving(WorldData.Tile tile){
            if(tile.ground==null)return;
            if(tile.cell.x==-8&&tile.cell.y==-5){
                MatchWestDrive(tile);
                return;
            }
            if(!Candidate(tile.cell,out bool whole))return;
            var origin=WorldData.Origin(tile.cell);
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
                    if(!whole&&!Inside(origin.x+x*.5f+.25f,origin.y+y*.5f+.25f))continue;
                    pixels[i]=76;pixels[i+1]=77;pixels[i+2]=78;
                }
            }
        }
    }
}
