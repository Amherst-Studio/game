using UnityEngine;
using Kind=Amherst.KerbsideKit.Kind;

namespace Amherst {
    // MassGIS 2025 orthophotos registered to the streamed walls and existing
    // parking. Positions are map metres east and south. Cabinet, bin and
    // drainage details are inferred. Never extend a row across a shop walk.
    internal static partial class BackLane {
        // Append only. The game uses the record index for parked car identity.
        static readonly (float x,float s,float yaw,int paint,byte roll)[] courtCars={
            (-332,1390,0,2,60),(-332,1396,Mathf.PI,1,83),
            (-432,1610.5f,-.675f,0,102),(-428,1615.5f,-.675f,3,46),
            (-433.35f,1637,0,1,84),(-433.35f,1643,Mathf.PI,2,119),
            (-460.1f,1725,Mathf.PI,2,58),(-460.1f,1721,Mathf.PI,1,102),
            (-460.1f,1700,Mathf.PI,0,79),(-460.1f,1692,Mathf.PI,3,125)
        };
        internal static readonly (Kind kind,float x,float s)[] courtFixtures={
            (Kind.BinBlue,-453.46f,1430.81f),(Kind.BinGrey,-452.04f,1431.85f),
            (Kind.Cabinet,-358.51f,1321.29f),(Kind.Bollard,-358.9f,1319.7f),
            (Kind.Crate,-425,1709.2f),(Kind.BinBlue,-268.7f,1614.7f),(Kind.BinGrey,-266,1614.9f)
        };

        // Reserve the approaches before generating street props. Fixed
        // transit shelters, trees, curbs and building colliders stay intact.
        internal static bool Access(Vector2 p,float r){
            if(p.x< -450||p.x> -400)return false;
            if(Mathf.Abs(p.x+443)<2.25f+r&&Mathf.Abs(p.y-1583)<5+r)return true;
            if(Mathf.Abs(p.x+407)>3+r)return false;
            return Mathf.Abs(p.y-1711.2f)<1.88f+r||Mathf.Abs(p.y-1733.05f)<1.85f+r||
                Mathf.Abs(p.y-1682.75f)<.85f+r;
        }

        static void CourtSurface(float x,float s,ref float road,ref float slab){
            // The grade already runs to the entry. Fill the discontinuity
            // from the road edge to the walk, retaining the concrete band.
            if(x> -449&&x< -437&&s>1574&&s<1590){
                float flare=Mathf.Clamp01((1583-s)/4);
                float edge=2.25f+.85f*flare-Mathf.Abs(x+443);
                road=Mathf.Max(road,Mathf.Min(edge,Mathf.Min(s-1578,1586.25f-s)));
            }
            if(x> -363&&x< -354&&s>1316&&s<1325){
                float pad=Mathf.Min(1.03f-Mathf.Abs(x+358.51f),1.54f-Mathf.Abs(s-1320.68f));
                slab=Mathf.Max(slab,pad);
            }
        }
    }

    public sealed partial class Neighborhood {
        sealed partial class LaneMesh {
            internal bool Empty=>points.Count==0;

            // A row starts at the centre of its first stall. The two vectors
            // describe stall spacing and the direction the cars face.
            void Row(Vector2 start,Vector2 pitch,Vector2 axis,int count,float depth=4.9f){
                Vector2 half=axis.normalized*(depth*.5f);
                for(int i=0;i<=count;i++){
                    var centre=start+pitch*(i-.5f);
                    Line(centre-half,centre+half,.09f,chalk,.014f,true);
                }
            }
            void Inlet(float x,float s){
                var p=new Vector2(x,s);
                for(int i=-4;i<=4;i++){
                    Vector2 c=p+Vector2.up*(i*.06f),r=Vector2.right*.36f;
                    Line(c-r,c+r,.061f,i%2==0?iron:dark,.015f);
                }
                for(int i=-1;i<=1;i++){
                    var c=p+Vector2.right*(i*.33f);
                    Line(c-Vector2.up*.27f,c+Vector2.up*.27f,.023f,steel,.018f);
                }
            }
            internal void ServiceMarks(Vector2Int key){
                if(key.x==-4&&key.y==9){
                    // Theatre loading strip outside the narrow passage.
                    Line(new Vector2(-455.1f,1429.6f),new Vector2(-455.1f,1434.5f),.09f,brass,.014f,true);
                    for(int i=0;i<4;i++){
                        float s=1431+i*1.13f;
                        Line(new Vector2(-455.1f,s),new Vector2(-453.98f,s-1.02f),.084f,brass,.014f,true);
                    }
                    Inlet(-459.6f,1439.9f);
                }
                if(key.x==-3&&key.y==9){
                    // Preserve the existing northern stalls and pump area.
                    Line(new Vector2(-357.34f,1319),new Vector2(-357.34f,1322.48f),.085f,brass,.014f,true);
                    Inlet(-355.1f,1334.2f);
                }
                if(key.x==-3&&key.y==10){
                    // Keep both levels of the garage and the raised walks clear.
                    Inlet(-337.8f,1497.8f);
                    Inlet(-331.9f,1472.4f);
                }
                if(key.x==-2&&key.y==11){
                    Inlet(-273,1620.4f);
                    Line(new Vector2(-269.6f,1616.15f),new Vector2(-265.12f,1616.15f),.092f,brass,.014f,true);
                }
                if(key.x==-3&&key.y==11){
                    // Follow both rows of existing parked cars. The crossing
                    // at the west end remains outside the first divider.
                    Row(new Vector2(-380.09f,1680.68f),new Vector2(2.65f,.032f),Vector2.up,17,4.7f);
                    Row(new Vector2(-380.12f,1696.85f),new Vector2(2.62f,.029f),Vector2.up,17,4.7f);
                    Inlet(-428.4f,1711.3f);
                    Inlet(-427.4f,1683);
                    Row(new Vector2(-432,1610.5f),new Vector2(2,2.5f),new Vector2(.781f,-.625f),3);
                }
                if(key.x==-4&&key.y==11){
                    // The back wall closes this court. Retain the turning head.
                    Inlet(-445.4f,1601.6f);
                    Line(new Vector2(-442.6f,1709.9f),new Vector2(-437.5f,1709.9f),.08f,brass,.013f,true);
                    for(int i=0;i<4;i++){
                        float s=1595.2f+i*1.2f;
                        Line(new Vector2(-440.4f,s),new Vector2(-438.65f,s-1.18f),.094f,chalk,.014f,true);
                    }
                }
            }
        }
    }
}
