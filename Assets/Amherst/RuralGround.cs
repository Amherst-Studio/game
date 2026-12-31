using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace Amherst {
    // Immutable after WorldData starts. Only agricultural cells have a field
    // page. Alpha in the original world tile is NOAA C-CAP land cover.
    internal sealed class RuralGround {
        sealed class Survey {
            public int[] dirt;
            public int[][] fields,adjustments;
            public float[][] tracks;
        }
        const int Side=WorldData.Size/6;
        readonly Dictionary<Vector2Int,byte[]> fields=new();
        readonly bool[] dirt;
        const float TrailHalf=1.6f;
        readonly Dictionary<Vector2Int,List<(Vector2 a,Vector2 b)>> trails=new();
        static readonly Vector2[] across=Directions();
        static Vector2[] Directions(){
            var directions=new Vector2[181];
            for(int i=1;i<=180;i++){
                float a=(i-1)*Mathf.Deg2Rad;
                directions[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            }
            return directions;
        }
        internal RuralGround(string root,int roadCount,short[][] grading){
            var data=JsonConvert.DeserializeObject<Survey>(File.ReadAllText(Path.Combine(root,"rural.json")));
            // The same strip may reach across both borders of a tile.
            // Include the one-metre feather plus a conservative half-metre
            // margin so exact border samples on either side see the same trail.
            var pad=Vector2.one*(TrailHalf+1.5f);
            foreach(var trail in data.tracks){
                if(trail==null||trail.Length<4||trail.Length%2!=0)
                    throw new InvalidDataException("Bad field track");
                var a=Point(0);
                for(int i=2;i<trail.Length;i+=2){
                    var b=Point(i);
                    var lo=WorldData.Cell(Vector2.Min(a,b)-pad);
                    var hi=WorldData.Cell(Vector2.Max(a,b)+pad);
                    for(int y=lo.y;y<=hi.y;y++)for(int x=lo.x;x<=hi.x;x++){
                        var cell=new Vector2Int(x,y);
                        if(!trails.TryGetValue(cell,out var list))trails[cell]=list=new();
                        list.Add((a,b));
                    }
                    a=b;
                }
                Vector2 Point(int i){
                    float x=trail[i],y=trail[i+1];
                    if(!(x>=-10368&&x<=21024&&y>=-8496&&y<=13104))
                        throw new InvalidDataException("Field track outside the map");
                    return new Vector2(x,y);
                }
            }
            dirt=new bool[roadCount];
            foreach(int id in data.dirt)dirt[id]=true;
            foreach(var run in data.fields){
                int row=run[1],end=run[0]+run[2];
                if(run[0]<0||row<0||end>5232||row>=3600||run[3]<1||run[3]>180)
                    throw new InvalidDataException("Bad crop run");
                for(int i=run[0];i<end;){
                    var key=new Vector2Int(i/Side-72,row/Side-59);
                    if(!fields.TryGetValue(key,out var page))fields[key]=page=new byte[Side*Side];
                    int count=Math.Min(end-i,Side-i%Side);
                    Array.Fill(page,(byte)run[3],row%Side*Side+i%Side,count);
                    i+=count;
                }
            }
            // Change the one shared height grid before road decks apply
            // their own grading. Never offset just the visible surface.
            foreach(var edit in data.adjustments){
                int x=edit[0]+10800,y=edit[1]+9300;
                if(x%3!=0||y%3!=0||x<0||y<0||x>=32994||y>=23394||Math.Abs(edit[2])>750)
                    throw new InvalidDataException("Bad terrain correction");
                int i=x/3,j=y/3;
                var page=grading[i/48+j/48*256]??=new short[48*48];
                int k=i%48+j%48*48;
                page[k]=checked((short)(page[k]+edit[2]));
            }
            Debug.Log($"AMHERST rural: {fields.Count} field cells, {data.dirt.Length} loose roads, {data.adjustments.Length} grade corrections");
        }
        // A gravel lane of the lake: the same loose surface as the town's dirt roads.
        internal void Lake27Loose(int road)=>dirt[road]=true;
        internal byte[] Fields(Vector2Int cell)=>fields.TryGetValue(cell,out var page)?page:null;
        // OSM park ring containing (-9219,5472) in src/map.json, in decimetres.
        // Its enclosing river used to paint over woodland and meadow alike.
        static readonly int[] island={
            -92255,52693,-92706,52687,-93650,52525,-94841,52208,-94827,52560,-94700,53110,
            -94530,53533,-94332,53772,-94473,53265,-94473,52912,-94049,54026,-93908,54477,
            -93979,54872,-93710,55295,-93236,55816,-92933,56281,-92409,56824,-91872,57212,
            -91399,57437,-90621,57670,-88988,58614,-88635,58931,-88324,59143,-87928,59284,
            -87069,59752,-86488,60021,-85808,60271,-85646,60302,-85505,60264,-85489,60199,
            -85588,60013,-85730,59918,-85977,59467,-86116,59135,-86191,58448,-86434,57819,
            -87228,56239,-87829,55464,-88303,55020,-88868,54688,-89900,54357,-89830,54230,
            -89123,54385,-88557,54569,-88041,54879,-87709,55182,-87264,55746,-86296,57472,
            -86239,57402,-86522,56239,-86861,55443,-87511,54526,-88253,53913,-88769,53610,
            -89702,53230,-90268,53032
        };
        static void IslandCover(WorldData data,WorldData.Tile tile){
            if(tile.pixels==null||tile.cell.x< -66||tile.cell.x> -60||tile.cell.y<36||tile.cell.y>41)return;
            var origin=WorldData.Origin(tile.cell);
            // Scan the original half-metre pixel centres. The ring can cross
            // a row more than twice. Keep the shore, the paths and the source
            // land-cover byte used by the regular stand and grass builders.
            var cuts=new float[island.Length/2];
            var rgb=tile.pixels;
            for(int j=0;j<288;j++){
                float z=origin.y+j*.5f+.25f;
                int n=0;
                for(int a=island.Length-2,b=0;b<island.Length;a=b,b+=2){
                    float y0=island[a+1]*.1f,y1=island[b+1]*.1f;
                    if((y0>z)==(y1>z))continue;
                    float x=Mathf.Lerp(island[a],island[b],(z-y0)/(y1-y0))*.1f;
                    cuts[n++]=(x-origin.x)*2-.5f;
                }
                Array.Sort(cuts,0,n);
                for(int k=0;k+1<n;k+=2){
                    int left=Mathf.Max(0,Mathf.CeilToInt(cuts[k]));
                    int right=Mathf.Min(288,Mathf.CeilToInt(cuts[k+1]));
                    for(int i=left;i<right;i++){
                        int at=(j*288+i)*4;
                        if(rgb[at+2]<=rgb[at]*1.7f)continue;
                        int cover=rgb[at+3];
                        if(cover!=8&&cover!=9&&cover!=10&&cover!=12&&cover!=13&&cover!=14&&cover!=15)continue;
                        float d=data.lakes.Distance(new Vector2(origin.x+i*.5f+.25f,z));
                        if(d> -4||d< -12.05f)continue;
                        rgb[at]=141;rgb[at+1]=156;rgb[at+2]=69;
                    }
                }
            }
        }
        // One surface page for the ground cut, plant clearance and
        // tyre contacts. Only cells crossed by a loose road allocate it.
        internal void Prepare(WorldData data,WorldData.Tile tile){
            IslandCover(data,tile);
            tile.fields=Fields(tile.cell);
            Vector2 origin=WorldData.Origin(tile.cell);
            foreach(int id in tile.roadIds){
                if(!dirt[id])continue;
                var road=data.roads[id];
                for(int i=1;i<road.points.Length;i++){
                    float w=road.widths==null?WorldData.HalfWidths[road.type]:
                        Mathf.Max(road.widths[i-1],road.widths[i])*.5f;
                    Stamp(road.points[i-1],road.points[i],w,false);
                }
            }
            if(trails.TryGetValue(tile.cell,out var nearby))
                foreach(var segment in nearby)Stamp(segment.a,segment.b,TrailHalf,true);

            void Stamp(Vector2 a,Vector2 b,float width,bool trail){
                var ab=b-a;
                float length=ab.sqrMagnitude;
                var extent=Vector2.one*(width+1);
                var lo=(Vector2.Min(a,b)-extent-origin)*2;
                var hi=(Vector2.Max(a,b)+extent-origin)*2;
                if(hi.x<0||hi.y<0||lo.x>288||lo.y>288||length<.001f)return;
                tile.loose??=new byte[GroundCut.Side*GroundCut.Side];
                int left=Mathf.Max(0,Mathf.FloorToInt(lo.x)),right=Mathf.Min(288,Mathf.CeilToInt(hi.x));
                int top=Mathf.Max(0,Mathf.FloorToInt(lo.y)),bottom=Mathf.Min(288,Mathf.CeilToInt(hi.y));
                for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++){
                    var local=new Vector2(x*.5f,y*.5f);
                    var p=origin+local;
                    float distance=(p-a-ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/length)).magnitude;
                    if(distance>width+1)continue;
                    float depth=width-distance;
                    // A field track cannot pave over a road or surveyed walk.
                    var hit=data.Nearest(tile,p);
                    if(trail){
                        if(hit.distance<=hit.width+.5f||Groundwork.Paved(tile.ground,local,.1f))continue;
                    }else{
                        if(!dirt[hit.id])continue;
                        distance=hit.distance;
                        depth=hit.width-distance;
                    }
                    int k=y*GroundCut.Side+x;
                    // Outside the road, store signed clearance for grass and
                    // feathering. Inside, keep the high bit for grip and use
                    // the remaining range for tyre wear on one or two lanes.
                    int strength;
                    if(depth<0)strength=Mathf.Clamp(128+Mathf.RoundToInt(depth*120),0,127);
                    else{
                        float half=distance+depth;
                        float offset=half<2.55f?distance:Mathf.Abs(distance-half*.5f);
                        float wear=Mathf.Clamp01(1-Mathf.Abs(offset-.77f)/.54f);
                        strength=128+Mathf.RoundToInt(127*wear);
                    }
                    if(strength>tile.loose[k])tile.loose[k]=(byte)strength;
                }
            }
        }
        // A field track isn't a road in Nearest. Leave room beyond its edge
        // for the trunk, even on the next tile or at a bend in the track.
        internal bool TrackRoot(WorldData.Tile tile,Vector2 p)=>tile.loose!=null&&TrackRoot(tile.cell,p);
        internal bool TrackRoot(Vector2Int cell,Vector2 p){
            const float limit=TrailHalf+.7f;
            if(!trails.TryGetValue(cell,out var nearby))return false;
            foreach(var (a,b) in nearby){
                var ab=b-a;
                float length=ab.sqrMagnitude;
                if(length<.001f)continue;
                var d=p-a;
                if((d-ab*Mathf.Clamp01(Vector2.Dot(d,ab)/length)).sqrMagnitude<=limit*limit)return true;
            }
            return false;
        }
        internal static bool IsLoose(WorldData.Tile tile,Vector2 local,float margin=0){
            if(tile==null)return false;
            int i=Mathf.RoundToInt(local.x*2),j=Mathf.RoundToInt(local.y*2);
            if((uint)i>=GroundCut.Side||(uint)j>=GroundCut.Side)return false;
            // The surveyed gravel channel also covers driveways missing
            // from the loose road list. Walks keep priority at crossings.
            if(Groundwork.Owns(tile.ground,local,out int k)){
                if(tile.ground[k+1]>=128)return false;
                if(tile.ground[k+2]>=128&&tile.ground[k+2]>tile.ground[k]&&
                   OuterRoads.Includes(tile.cell,local))return true;
            }
            if(tile.loose==null)return false;
            return tile.loose[j*GroundCut.Side+i]>=Mathf.Max(1,128-margin*120);
        }

        // The authored area alone may contain woodland, water or houses.
        // Only the original ochre farm fill on cultivated land grows rows.
        static bool FarmFill(Color32 c)=>c.r==184&&c.g==162&&c.b==80;
        internal static bool Cultivated(Color32 c)=>c.a==6&&FarmFill(c);
        internal static bool Pasture(Color32 c)=>(c.a==7||c.a==8)&&FarmFill(c);
        internal static float Row(byte[] page,Vector2 local,Vector2 map){
            if(page==null)return -1;
            int x=Mathf.Clamp((int)(local.x/6),0,Side-1),y=Mathf.Clamp((int)(local.y/6),0,Side-1);
            int angle=page[y*Side+x];
            if(angle==0)return -1;
            // World space keeps the planted bands continuous across tiles.
            float phase=Vector2.Dot(map,across[angle]);
            return .5f+.5f*Mathf.Cos(phase*(2*Mathf.PI/1.8f));
        }
    }
}
