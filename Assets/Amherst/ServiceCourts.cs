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
            (-460.1f,1700,Mathf.PI,0,79),(-460.1f,1692,Mathf.PI,3,125),
            (-451.9f,1321.8f,0,1,51),(-451.9f,1327.6f,0,0,82),
            (-585.8f,1608.7f,0,3,113),(-585.8f,1614.2f,0,2,69),
            (-585.8f,1619.9f,0,1,100),(-467.5f,1792.6f,0,0,56),
            (-467.5f,1809.3f,0,3,87),(-467.5f,1815,0,2,118),
            (-222.5f,1338,1.571f,1,74),(-217,1338,1.571f,0,105),
            (-211,1338,1.571f,3,61),(-193.27f,1394,0.02f,2,92),
            (-193.37f,1399.5f,0.02f,1,123),(-194.14f,1442,0.02f,0,79),
            (-228.08f,1504.48f,0.355f,3,110),(-226.2f,1510,0.355f,2,66),
            (-224.32f,1515.52f,0.355f,1,97),(-221.5f,1523.8f,0.355f,0,53),
            (-205.69f,1733.06f,1.653f,3,84),(-200.07f,1735.05f,1.849f,2,115),
            (-194.55f,1736.81f,2.009f,1,71),(-188.81f,1738.8f,2.009f,0,102),
            (-181.53f,1742.44f,1.918f,3,58),(-176.9f,1744.2f,1.918f,2,89),
            (-168.19f,1746.63f,1.719f,1,120)
        };
        internal static readonly (Kind kind,float x,float s)[] courtFixtures={
            (Kind.BinBlue,-453.46f,1430.81f),(Kind.BinGrey,-452.04f,1431.85f),
            (Kind.Cabinet,-358.51f,1321.29f),(Kind.Bollard,-358.9f,1319.7f),
            (Kind.Crate,-425,1709.2f),(Kind.BinBlue,-268.7f,1614.7f),(Kind.BinGrey,-266,1614.9f),
            (Kind.BinGrey,-466.7f,1330),(Kind.BinBlue,-448.9f,1319.7f),
            (Kind.BinGrey,-612,1461.5f),(Kind.BinGrey,-585.8f,1611.5f),
            (Kind.BinBlue,-458.1f,1814),(Kind.LitterBin,-224.164f,1530.51f)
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

        // The service drive follows the clearing between the existing walks.
        // Its bend is set back from the simplified corner of the building.
        internal static readonly Vector2[] hotelDrive={
            new Vector2(-155.8f,1740),
            new Vector2(-163.2f,1740),
            new Vector2(-172.6f,1738.6f),
            new Vector2(-184.2f,1734.4f),
            new Vector2(-195.3f,1729.2f),
            new Vector2(-201.6f,1727.4f),
            new Vector2(-210.1f,1726.7f),
            new Vector2(-214.3f,1726.65f),
            new Vector2(-216.66f,1726.18f),
            new Vector2(-218.65f,1724.85f),
            new Vector2(-219.98f,1722.86f),
            new Vector2(-220.45f,1720.5f),
            new Vector2(-220.2f,1716),
            new Vector2(-219.8f,1697),
            new Vector2(-219.8f,1691.5f)
        };
        static float HotelPaving(Vector2 p){
            float distance=-8;
            for(int i=1;i<hotelDrive.Length;i++){
                Vector2 a=hotelDrive[i-1],b=hotelDrive[i];
                if(p.x<Mathf.Min(a.x,b.x)-6||p.x>Mathf.Max(a.x,b.x)+6||
                   p.y<Mathf.Min(a.y,b.y)-6||p.y>Mathf.Max(a.y,b.y)+6)continue;
                Vector2 edge=b-a;
                float t=Mathf.Clamp01(Vector2.Dot(p-a,edge)/edge.sqrMagnitude);
                float radius=Mathf.Lerp(2.25f,2.65f,Mathf.InverseLerp(1716,1726,a.y+t*edge.y));
                distance=Mathf.Max(distance,radius-(p-a-t*edge).magnitude);
            }
            // Parked vehicles share a continuous paved apron along the south side.
            for(int i=1;i<6;i++){
                Vector2 a=hotelDrive[i],d=hotelDrive[i+1]-a;
                Vector2 u=d.normalized,v=new Vector2(u.y,-u.x);
                float t=Vector2.Dot(p-a,u),side=Vector2.Dot(p-a,v);
                float along=Mathf.Min(t+1.6f,d.magnitude+1.6f-t);
                float depth=Mathf.Min(side,10.1f-side);
                distance=Mathf.Max(distance,Mathf.Min(along,depth));
            }
            return distance;
        }

        // At these access points the older colour raster has a green verge
        // across surveyed blacktop. Match the half-metre paving lookup before
        // the tile streams in. Keep the land-use byte and unpaved edges intact.
        internal static void MatchCourtPaving(WorldData.Tile tile){
            if(tile.pixels==null||tile.ground==null&&tile.walkField==null)return;
            Vector2 origin=WorldData.Origin(tile.cell);
            if(!Tile(origin))return;
            Patch(-356,1312,-350,1345); // north shop drive
            Patch(-537,1338,-529,1357); // northwest yard
            Patch(-621,1608,-615,1618); // garage entrance
            Patch(-232,1338,-226,1377); // northeast yard
            Patch(-232,1335,-208,1351); // parking and turning space
            Patch(-202,1452,-197,1462); // apartment spur
            Patch(-197,1390,-190,1403); // apartment parking, north row
            Patch(-198,1439,-190,1446); // apartment parking, south row
            Patch(-463,1689,-457,1703); // south service yard parking

            void Patch(int west,int north,int east,int south){
                const int size=WorldData.Pixels;
                int x0=Mathf.Max(0,2*(west-(int)origin.x)),x1=Mathf.Min(size,2*(east-(int)origin.x));
                int y0=Mathf.Max(0,2*(north-(int)origin.y)),y1=Mathf.Min(size,2*(south-(int)origin.y));
                if(x0>=x1||y0>=y1)return;
                var pixels=tile.pixels;
                for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++){
                    int i=(y*size+x)*4;
                    if(pixels[i+3]==2||pixels[i+1]<=pixels[i+2]*1.35f)continue;
                    int k=((y+1)*Aprons.Side+x+1)*4;
                    if(tile.ground!=null&&tile.ground[k+3]>=128){
                        if(tile.ground[k]<128||tile.ground[k+1]>=128)continue;
                    }else{
                        var field=tile.walkField;
                        if(field==null||k+3>=field.Length||field[k+2]<65||field[k+3]>=65)continue;
                    }
                    pixels[i]=76;pixels[i+1]=77;pixels[i+2]=78;
                }
            }
        }

        static void CourtSurface(float x,float s,ref float road,ref float slab){
            if(x> -230&&x< -149&&s>1684&&s<1756&&slab<=0)
                road=Mathf.Max(road,HotelPaving(new Vector2(x,s)));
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
                if(key.x==-5&&key.y==10){
                    // Two separate drives. No new connection across the yards.
                    Inlet(-590.2f,1471.4f);
                    Inlet(-603.3f,1531.2f);
                }
                if(key.x==-5&&key.y==11){
                    Row(new Vector2(-585.8f,1608.7f),new Vector2(0,2.8f),Vector2.right,5);
                }
                if(key.x==-4&&key.y==12){
                    Inlet(-464.4f,1804.3f);
                    Row(new Vector2(-467.5f,1809.3f),new Vector2(0,2.85f),Vector2.right,3);
                }
                if(key.x==-2&&key.y==9){
                    Row(new Vector2(-193.27f,1394),new Vector2(-.05f,2.75f),new Vector2(1,.02f),3);
                }
                if(key.x==-2&&key.y==10){
                    // Keep the opening at the mature tree and the dead end.
                    Row(new Vector2(-228.08f,1504.48f),new Vector2(.94f,2.76f),new Vector2(.938f,.348f),5);
                    Inlet(-201,1461.8f);
                }
                if(key.x==-2&&key.y==12){
                    for(int i=1;i<6;i++){
                        var a=BackLane.hotelDrive[i];
                        var b=BackLane.hotelDrive[i+1];
                        var d=(b-a).normalized;
                        var offset=new Vector2(d.y,-d.x)*3.23f;
                        Line(a+offset,b+offset,.075f,chalk,.014f,true);
                    }
                    Inlet(-192.6f,1732.5f);
                }
                if(key.x==-4&&key.y==9){
                    Row(new Vector2(-451.9f,1321.8f),new Vector2(0,2.9f),Vector2.right,3);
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
