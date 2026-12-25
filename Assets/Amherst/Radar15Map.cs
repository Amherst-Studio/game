using System.Diagnostics;
using UnityEngine;

namespace Amherst
{
    // Cached north-up raster of the nearby town for the radar. Rebuilds only when
    // the player has moved on or the zoom band changes, never every frame.
    sealed class Radar15Map
    {
        public const int Radar15Tex=192;
        public Texture2D Radar15TexLive;
        public Vector2 Radar15Origin;
        public float Radar15Metres=280;
        public float Radar15LastMs;
        public int Radar15Builds;
        Color32[] radar15Pixels;
        readonly Stopwatch radar15Clock=new Stopwatch();
        Vector2 radar15BuiltAt=new Vector2(1e9f,1e9f);
        float radar15BuiltZoom=-1;
        int radar15BuiltCells=-1;
        static readonly Color32 Radar15Land=new Color32(46,62,48,255);
        static readonly Color32 Radar15Park=new Color32(38,92,52,255);
        static readonly Color32 Radar15Wood=new Color32(28,70,40,255);
        static readonly Color32 Radar15Water=new Color32(32,78,112,255);
        static readonly Color32 Radar15House=new Color32(92,86,78,255);
        static readonly Color32 Radar15Bridge=new Color32(168,164,150,255);
        static readonly Color32[] Radar15Road={
            new Color32(118,118,112,255),
            new Color32(138,136,126,255),
            new Color32(158,154,140,255),
            new Color32(176,168,148,255),
            new Color32(196,184,150,255)
        };

        public void Radar15Make(){
            if(Radar15TexLive!=null)return;
            Radar15TexLive=new Texture2D(Radar15Tex,Radar15Tex,TextureFormat.RGBA32,false){
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,name="Radar15 map"
            };
            radar15Pixels=new Color32[Radar15Tex*Radar15Tex];
        }

        public void Radar15Drop(){
            if(Radar15TexLive!=null){Object.Destroy(Radar15TexLive);Radar15TexLive=null;}
            radar15Pixels=null;
            radar15BuiltAt=new Vector2(1e9f,1e9f);
            radar15BuiltZoom=-1;
            radar15BuiltCells=-1;
        }

        public void Radar15Reset(){
            radar15BuiltAt=new Vector2(1e9f,1e9f);
            radar15BuiltZoom=-1;
            radar15BuiltCells=-1;
        }

        public bool Radar15Need(Vector2 player,float metres,int cells){
            if(Radar15TexLive==null)return true;
            if((player-radar15BuiltAt).sqrMagnitude>22f*22f)return true;
            if(Mathf.Abs(metres-radar15BuiltZoom)>18f)return true;
            if(cells!=radar15BuiltCells)return true;
            return false;
        }

        public void Radar15Rebuild(Homecoming game,Vector2 player,float metres){
            Radar15Make();
            radar15Clock.Restart();
            Radar15Metres=Mathf.Clamp(metres,160f,420f);
            Radar15Origin=player-Vector2.one*(Radar15Metres*.5f);
            int n=Radar15Tex;
            float step=Radar15Metres/n;
            var data=game.TownData;
            var town=game.TownView;
            WorldData.Tile tile=null;
            Vector2Int tileCell=new Vector2Int(int.MinValue,int.MinValue);
            for(int y=0;y<n;y++){
                float my=Radar15Origin.y+(n-1-y+.5f)*step;
                for(int x=0;x<n;x++){
                    float mx=Radar15Origin.x+(x+.5f)*step;
                    var cell=WorldData.Cell(new Vector2(mx,my));
                    if(town!=null&&(cell.x!=tileCell.x||cell.y!=tileCell.y)){
                        tile=town.Tile(new Vector2(mx,my));
                        tileCell=cell;
                    }
                    radar15Pixels[y*n+x]=Radar15Ground(tile,mx,my);
                }
            }
            if(data!=null)Radar15PaintWater(data,step);
            if(town!=null)Radar15PaintHouses(town,player,step);
            if(data!=null){
                Radar15PaintRoads(data,town,step);
                Radar15PaintSpans(data,step);
            }
            Radar15TexLive.SetPixels32(radar15Pixels);
            Radar15TexLive.Apply(false,false);
            radar15BuiltAt=player;
            radar15BuiltZoom=Radar15Metres;
            radar15BuiltCells=town!=null?town.LiveCount:0;
            radar15Clock.Stop();
            Radar15LastMs=(float)radar15Clock.Elapsed.TotalMilliseconds;
            Radar15Builds++;
        }

        Color32 Radar15Ground(WorldData.Tile tile,float mx,float my){
            if(tile==null)return Radar15Land;
            Color32 c=tile.At(new Vector2(mx,my));
            if(c.a==2)return Radar15Land;
            if(c.g>c.b*1.35f&&c.g>=c.r)return tile.houses.Count==0?Radar15Wood:Radar15Park;
            return Radar15Land;
        }

        void Radar15PaintWater(WorldData data,float step){
            int n=Radar15Tex;
            for(int y=0;y<n;y+=2){
                float my=Radar15Origin.y+(n-1-y+.5f)*step;
                for(int x=0;x<n;x+=2){
                    float mx=Radar15Origin.x+(x+.5f)*step;
                    if(data.lakes.Distance(new Vector2(mx,my))<=0)continue;
                    radar15Pixels[y*n+x]=Radar15Water;
                    if(x+1<n)radar15Pixels[y*n+x+1]=Radar15Water;
                    if(y+1<n){
                        radar15Pixels[(y+1)*n+x]=Radar15Water;
                        if(x+1<n)radar15Pixels[(y+1)*n+x+1]=Radar15Water;
                    }
                }
            }
        }

        void Radar15PaintRoads(WorldData data,Neighborhood town,float step){
            var roads=data.roads;
            if(roads==null)return;
            Vector2Int lo=WorldData.Cell(Radar15Origin);
            Vector2Int hi=WorldData.Cell(Radar15Origin+Vector2.one*Radar15Metres);
            bool any=false;
            for(int cy=lo.y;cy<=hi.y;cy++)for(int cx=lo.x;cx<=hi.x;cx++){
                var cell=new Vector2Int(cx,cy);
                int[] ids=null;
                if(town!=null){
                    var tile=town.Tile(WorldData.Origin(cell)+Vector2.one*2);
                    if(tile!=null)ids=tile.roadIds;
                }
                if(ids==null)continue;
                any=true;
                for(int i=0;i<ids.Length;i++){
                    int id=ids[i];
                    if((uint)id>=(uint)roads.Length)continue;
                    Radar15StrokeRoad(roads[id],step);
                }
            }
            if(!any)Radar15PaintRoadsBrute(data,step);
        }

        void Radar15PaintRoadsBrute(WorldData data,float step){
            var roads=data.roads;
            float pad=16;
            float minx=Radar15Origin.x-pad,miny=Radar15Origin.y-pad;
            float maxx=Radar15Origin.x+Radar15Metres+pad,maxy=Radar15Origin.y+Radar15Metres+pad;
            for(int i=0;i<roads.Length;i++){
                var road=roads[i];
                if(road?.points==null||road.points.Length<2)continue;
                bool hit=false;
                for(int k=0;k<road.points.Length;k++){
                    var p=road.points[k];
                    if(p.x>=minx&&p.y>=miny&&p.x<=maxx&&p.y<=maxy){hit=true;break;}
                }
                if(hit)Radar15StrokeRoad(road,step);
            }
        }

        void Radar15StrokeRoad(WorldData.Road road,float step){
            int type=Mathf.Clamp(road.type,0,4);
            var ink=Radar15Road[type];
            var pts=road.points;
            for(int i=1;i<pts.Length;i++){
                float half=WorldData.HalfWidths[type];
                if(road.widths!=null&&i<road.widths.Length)
                    half=.5f*Mathf.Lerp(road.widths[i-1],road.widths[i],.5f);
                Radar15Stroke(pts[i-1],pts[i],half,ink,step);
            }
        }

        void Radar15PaintSpans(WorldData data,float step){
            var spans=data.spans!=null?data.spans.spans:null;
            if(spans==null)return;
            for(int i=0;i<spans.Length;i++){
                var b=spans[i];
                if(b==null)continue;
                var a=b.Point(-b.end);
                var c=b.Point(b.end);
                if(!Radar15Near(a)&&!Radar15Near(c)&&!Radar15Near(b.Center))continue;
                Radar15Stroke(a,c,Mathf.Max(3.2f,b.half),Radar15Bridge,step);
            }
        }

        void Radar15PaintHouses(Neighborhood town,Vector2 player,float step){
            Vector2Int mid=WorldData.Cell(player);
            for(int dy=-2;dy<=2;dy++)for(int dx=-2;dx<=2;dx++){
                var houses=town.Houses(mid+new Vector2Int(dx,dy));
                if(houses==null)continue;
                for(int i=0;i<houses.Count;i++){
                    var h=houses[i];
                    if(h==null||h.low)continue;
                    if((h.center-player).sqrMagnitude>220f*220f)continue;
                    Radar15FillHouse(h,step);
                }
            }
        }

        void Radar15FillHouse(WorldData.Footprint h,float step){
            if(h.poly!=null&&h.poly.Length>=3){
                float minx=h.poly[0].x,maxx=minx,miny=h.poly[0].y,maxy=miny;
                for(int i=1;i<h.poly.Length;i++){
                    var p=h.poly[i];
                    if(p.x<minx)minx=p.x;if(p.x>maxx)maxx=p.x;
                    if(p.y<miny)miny=p.y;if(p.y>maxy)maxy=p.y;
                }
                Radar15FillPoly(h.poly,minx,maxx,miny,maxy,step);
                return;
            }
            float hx=h.half.x,hy=h.half.y;
            var c=h.center;
            float cs=h.cos,sn=h.sin;
            var q0=c+new Vector2(cs*hx-sn*hy,sn*hx+cs*hy);
            var q1=c+new Vector2(cs*hx+sn*hy,sn*hx-cs*hy);
            var q2=c+new Vector2(-cs*hx+sn*hy,-sn*hx-cs*hy);
            var q3=c+new Vector2(-cs*hx-sn*hy,-sn*hx+cs*hy);
            radar15Quad[0]=q0;radar15Quad[1]=q1;radar15Quad[2]=q2;radar15Quad[3]=q3;
            float minx2=Mathf.Min(Mathf.Min(q0.x,q1.x),Mathf.Min(q2.x,q3.x));
            float maxx2=Mathf.Max(Mathf.Max(q0.x,q1.x),Mathf.Max(q2.x,q3.x));
            float miny2=Mathf.Min(Mathf.Min(q0.y,q1.y),Mathf.Min(q2.y,q3.y));
            float maxy2=Mathf.Max(Mathf.Max(q0.y,q1.y),Mathf.Max(q2.y,q3.y));
            Radar15FillPoly(radar15Quad,minx2,maxx2,miny2,maxy2,step);
        }

        readonly Vector2[] radar15Quad=new Vector2[4];

        void Radar15FillPoly(Vector2[] poly,float minx,float maxx,float miny,float maxy,float step){
            int n=Radar15Tex;
            int x0=Mathf.Clamp(Mathf.FloorToInt((minx-Radar15Origin.x)/step),0,n-1);
            int x1=Mathf.Clamp(Mathf.CeilToInt((maxx-Radar15Origin.x)/step),0,n-1);
            int yTop=Mathf.Clamp(n-1-Mathf.CeilToInt((maxy-Radar15Origin.y)/step),0,n-1);
            int yBot=Mathf.Clamp(n-1-Mathf.FloorToInt((miny-Radar15Origin.y)/step),0,n-1);
            if(yTop>yBot){int t=yTop;yTop=yBot;yBot=t;}
            for(int y=yTop;y<=yBot;y++){
                float my=Radar15Origin.y+(n-1-y+.5f)*step;
                for(int x=x0;x<=x1;x++){
                    float mx=Radar15Origin.x+(x+.5f)*step;
                    if(Radar15Inside(poly,mx,my))radar15Pixels[y*n+x]=Radar15House;
                }
            }
        }

        static bool Radar15Inside(Vector2[] poly,float x,float y){
            bool inside=false;
            for(int i=0,j=poly.Length-1;i<poly.Length;j=i++){
                var a=poly[i];var b=poly[j];
                if((a.y>y)!=(b.y>y)&&x<(b.x-a.x)*(y-a.y)/(b.y-a.y+1e-8f)+a.x)inside=!inside;
            }
            return inside;
        }

        void Radar15Stroke(Vector2 a,Vector2 b,float half,Color32 ink,float step){
            int n=Radar15Tex;
            float pad=half+step;
            float minx=Mathf.Min(a.x,b.x)-pad,maxx=Mathf.Max(a.x,b.x)+pad;
            float miny=Mathf.Min(a.y,b.y)-pad,maxy=Mathf.Max(a.y,b.y)+pad;
            if(maxx<Radar15Origin.x||maxy<Radar15Origin.y||minx>Radar15Origin.x+Radar15Metres||miny>Radar15Origin.y+Radar15Metres)return;
            int x0=Mathf.Clamp(Mathf.FloorToInt((minx-Radar15Origin.x)/step),0,n-1);
            int x1=Mathf.Clamp(Mathf.CeilToInt((maxx-Radar15Origin.x)/step),0,n-1);
            int yTop=Mathf.Clamp(n-1-Mathf.CeilToInt((maxy-Radar15Origin.y)/step),0,n-1);
            int yBot=Mathf.Clamp(n-1-Mathf.FloorToInt((miny-Radar15Origin.y)/step),0,n-1);
            if(yTop>yBot){int t=yTop;yTop=yBot;yBot=t;}
            var ab=b-a;
            float ab2=Mathf.Max(1e-6f,ab.sqrMagnitude);
            float r2=half*half;
            for(int y=yTop;y<=yBot;y++){
                float my=Radar15Origin.y+(n-1-y+.5f)*step;
                for(int x=x0;x<=x1;x++){
                    float mx=Radar15Origin.x+(x+.5f)*step;
                    var p=new Vector2(mx,my);
                    float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab2);
                    if((a+ab*t-p).sqrMagnitude<=r2)radar15Pixels[y*n+x]=ink;
                }
            }
        }

        bool Radar15Near(Vector2 p){
            return p.x>=Radar15Origin.x-20&&p.y>=Radar15Origin.y-20&&
                p.x<=Radar15Origin.x+Radar15Metres+20&&p.y<=Radar15Origin.y+Radar15Metres+20;
        }

        public Vector2 Radar15Uv(Vector2 map){
            float u=(map.x-Radar15Origin.x)/Radar15Metres;
            float v=1f-(map.y-Radar15Origin.y)/Radar15Metres;
            return new Vector2(u,v);
        }
    }
}
