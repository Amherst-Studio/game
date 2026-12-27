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
        readonly float[][] tracks;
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
            tracks=data.tracks;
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
        internal byte[] Fields(Vector2Int cell)=>fields.TryGetValue(cell,out var page)?page:null;
        // One surface page for the ground cut, plant clearance and
        // tyre contacts. Only cells crossed by a loose road allocate it.
        internal void Prepare(WorldData data,WorldData.Tile tile){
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
            foreach(var trail in tracks)
                for(int i=2;i<trail.Length;i+=2)
                    Stamp(new Vector2(trail[i-2],trail[i-1]),new Vector2(trail[i],trail[i+1]),1.6f,true);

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
        internal static bool IsLoose(WorldData.Tile tile,Vector2 local,float margin=0){
            if(tile?.loose==null)return false;
            int i=Mathf.RoundToInt(local.x*2),j=Mathf.RoundToInt(local.y*2);
            if((uint)i>=GroundCut.Side||(uint)j>=GroundCut.Side)return false;
            if(Groundwork.Owns(tile.ground,local,out int k)&&tile.ground[k+1]>=128)return false;
            return tile.loose[j*GroundCut.Side+i]>=Mathf.Max(1,128-margin*120);
        }

        // The authored area alone may contain woodland, water or houses.
        // Only the original ochre farm fill on cultivated land grows rows.
        internal static bool Cultivated(Color32 c)=>c.a==6&&c.r==184&&c.g==162&&c.b==80;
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
