using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Amherst
{
    // Cached north-up raster of the nearby town for the radar. Collect and
    // rasterise in slices under a 1 ms budget, into a back buffer, then swap.
    sealed class Radar15Map
    {
        public const int Radar15Tex=192;
        public Texture2D Radar15TexLive;
        public Vector2 Radar15Origin;
        public float Radar15Metres=280;
        public float Radar15LastMs;
        public int Radar15Builds;
        public bool Radar15HaveLive;
        public bool Radar15Busy=>radar15Phase!=0;
        Color32[] radar15Front,radar15Back;
        Texture2D radar15TexBack;
        readonly Stopwatch radar15Clock=new Stopwatch();
        Vector2 radar15BuiltAt=new Vector2(1e9f,1e9f);
        float radar15BuiltZoom=-1;
        int radar15BuiltCells=-1;
        Vector2 radar15WorkAt,radar15WorkOrigin;
        float radar15WorkMetres,radar15WorkStep;
        int radar15WorkCells,radar15Phase,radar15Row,radar15Index;
        WorldData radar15Data;
        Neighborhood radar15Town;
        WorldData.Tile radar15Tile;
        Vector2Int radar15TileCell=new Vector2Int(int.MinValue,int.MinValue);
        readonly List<WorldData.Footprint> radar15Houses=new List<WorldData.Footprint>(256);
        readonly List<int> radar15RoadIds=new List<int>(128);
        bool radar15RoadsAny;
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
            Radar15TexLive=Radar15MakeTex("Radar15 map");
            radar15TexBack=Radar15MakeTex("Radar15 map back");
            radar15Front=new Color32[Radar15Tex*Radar15Tex];
            radar15Back=new Color32[Radar15Tex*Radar15Tex];
        }

        static Texture2D Radar15MakeTex(string name){
            return new Texture2D(Radar15Tex,Radar15Tex,TextureFormat.RGBA32,false){
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,name=name
            };
        }

        public void Radar15Drop(){
            if(Radar15TexLive!=null){Object.Destroy(Radar15TexLive);Radar15TexLive=null;}
            if(radar15TexBack!=null){Object.Destroy(radar15TexBack);radar15TexBack=null;}
            radar15Front=radar15Back=null;
            radar15Houses.Clear();
            radar15RoadIds.Clear();
            radar15Phase=0;
            Radar15HaveLive=false;
            radar15BuiltAt=new Vector2(1e9f,1e9f);
            radar15BuiltZoom=-1;
            radar15BuiltCells=-1;
        }

        public void Radar15Reset(){
            radar15Phase=0;
            Radar15HaveLive=false;
            radar15BuiltAt=new Vector2(1e9f,1e9f);
            radar15BuiltZoom=-1;
            radar15BuiltCells=-1;
        }

        public bool Radar15Need(Vector2 player,float metres,int cells){
            if(Radar15TexLive==null||!Radar15HaveLive)return true;
            float moved=(player-radar15BuiltAt).magnitude;
            // Start well before the live texture edge so the sliced rebuild
            // finishes while the current raster still covers the view.
            if(moved>8f)return true;
            if(Mathf.Abs(metres-radar15BuiltZoom)>12f)return true;
            if(cells!=radar15BuiltCells)return true;
            return false;
        }

        public void Radar15Rebuild(Homecoming game,Vector2 player,float metres){
            Radar15Begin(game,player,metres);
            int guard=0;
            while(radar15Phase!=0&&guard++<800)Radar15Slice(game,8f);
        }

        public void Radar15Advance(Homecoming game,Vector2 player,float metres,int cells,float budgetMs){
            if(radar15Phase==0){
                if(!Radar15Need(player,metres,cells))return;
                Radar15Begin(game,player,metres);
            }
            Radar15Slice(game,budgetMs);
        }

        void Radar15Begin(Homecoming game,Vector2 player,float metres){
            Radar15Make();
            radar15WorkAt=player;
            radar15WorkMetres=Mathf.Clamp(metres,160f,480f);
            radar15WorkOrigin=player-Vector2.one*(radar15WorkMetres*.5f);
            radar15WorkStep=radar15WorkMetres/Radar15Tex;
            radar15WorkCells=game.TownView!=null?game.TownView.LiveCount:0;
            radar15Data=game.TownData;
            radar15Town=game.TownView;
            radar15Tile=null;
            radar15TileCell=new Vector2Int(int.MinValue,int.MinValue);
            radar15Houses.Clear();
            radar15RoadIds.Clear();
            radar15RoadsAny=false;
            radar15Row=0;
            radar15Index=0;
            radar15Phase=1;
        }

        void Radar15Slice(Homecoming game,float budgetMs){
            if(radar15Phase==0)return;
            radar15Clock.Restart();
            if(game!=null){
                radar15Data=game.TownData;
                radar15Town=game.TownView;
            }
            while(radar15Phase!=0&&radar15Clock.Elapsed.TotalMilliseconds<budgetMs){
                if(radar15Phase==1)Radar15Collect();
                else if(radar15Phase==2)Radar15GroundRows();
                else if(radar15Phase==3)Radar15WaterRows();
                else if(radar15Phase==4)Radar15HouseStep();
                else if(radar15Phase==5)Radar15RoadStep();
                else if(radar15Phase==6)Radar15SpanStep();
                else if(radar15Phase==7)Radar15Upload();
                else radar15Phase=0;
            }
            radar15Clock.Stop();
            Radar15LastMs=(float)radar15Clock.Elapsed.TotalMilliseconds;
        }

        void Radar15Collect(){
            radar15Houses.Clear();
            radar15RoadIds.Clear();
            radar15RoadsAny=false;
            if(radar15Town!=null){
                Vector2Int mid=WorldData.Cell(radar15WorkAt);
                for(int dy=-2;dy<=2;dy++)for(int dx=-2;dx<=2;dx++){
                    var houses=radar15Town.Houses(mid+new Vector2Int(dx,dy));
                    if(houses==null)continue;
                    for(int i=0;i<houses.Count;i++){
                        var h=houses[i];
                        if(h==null||h.low)continue;
                        if((h.center-radar15WorkAt).sqrMagnitude>220f*220f)continue;
                        radar15Houses.Add(h);
                    }
                }
                Vector2Int lo=WorldData.Cell(radar15WorkOrigin);
                Vector2Int hi=WorldData.Cell(radar15WorkOrigin+Vector2.one*radar15WorkMetres);
                for(int cy=lo.y;cy<=hi.y;cy++)for(int cx=lo.x;cx<=hi.x;cx++){
                    var cell=new Vector2Int(cx,cy);
                    var tile=radar15Town.Tile(WorldData.Origin(cell)+Vector2.one*2);
                    if(tile==null||tile.roadIds==null)continue;
                    radar15RoadsAny=true;
                    for(int i=0;i<tile.roadIds.Length;i++)radar15RoadIds.Add(tile.roadIds[i]);
                }
            }
            radar15Row=0;
            radar15Index=0;
            radar15Phase=2;
        }

        void Radar15GroundRows(){
            int n=Radar15Tex;
            float step=radar15WorkStep;
            int y=radar15Row;
            float my=radar15WorkOrigin.y+(n-1-y+.5f)*step;
            for(int x=0;x<n;x++){
                float mx=radar15WorkOrigin.x+(x+.5f)*step;
                var cell=WorldData.Cell(new Vector2(mx,my));
                if(radar15Town!=null&&(cell.x!=radar15TileCell.x||cell.y!=radar15TileCell.y)){
                    radar15Tile=radar15Town.Tile(new Vector2(mx,my));
                    radar15TileCell=cell;
                }
                radar15Back[y*n+x]=Radar15Ground(radar15Tile,mx,my);
            }
            radar15Row++;
            if(radar15Row>=n){radar15Row=0;radar15Phase=3;}
        }

        void Radar15WaterRows(){
            if(radar15Data==null){radar15Phase=4;radar15Index=0;return;}
            int n=Radar15Tex;
            float step=radar15WorkStep;
            int y=radar15Row;
            float my=radar15WorkOrigin.y+(n-1-y+.5f)*step;
            for(int x=0;x<n;x+=2){
                float mx=radar15WorkOrigin.x+(x+.5f)*step;
                if(radar15Data.lakes.Distance(new Vector2(mx,my))<=0)continue;
                radar15Back[y*n+x]=Radar15Water;
                if(x+1<n)radar15Back[y*n+x+1]=Radar15Water;
                if(y+1<n){
                    radar15Back[(y+1)*n+x]=Radar15Water;
                    if(x+1<n)radar15Back[(y+1)*n+x+1]=Radar15Water;
                }
            }
            radar15Row+=2;
            if(radar15Row>=n){radar15Row=0;radar15Index=0;radar15Phase=4;}
        }

        void Radar15HouseStep(){
            if(radar15Index>=radar15Houses.Count){radar15Index=0;radar15Phase=5;return;}
            Radar15FillHouse(radar15Houses[radar15Index],radar15WorkStep);
            radar15Index++;
        }

        void Radar15RoadStep(){
            if(radar15Data==null||radar15Data.roads==null){radar15Index=0;radar15Phase=6;return;}
            if(!radar15RoadsAny){
                Radar15PaintRoadsBrute(radar15Data,radar15WorkStep);
                radar15Index=0;radar15Phase=6;return;
            }
            if(radar15Index>=radar15RoadIds.Count){radar15Index=0;radar15Phase=6;return;}
            int id=radar15RoadIds[radar15Index++];
            var roads=radar15Data.roads;
            if((uint)id>=(uint)roads.Length)return;
            Radar15StrokeRoad(roads[id],radar15WorkStep);
        }

        void Radar15SpanStep(){
            var spans=radar15Data!=null&&radar15Data.spans!=null?radar15Data.spans.spans:null;
            if(spans==null||radar15Index>=spans.Length){radar15Phase=7;return;}
            var b=spans[radar15Index++];
            if(b==null)return;
            var a=b.Point(-b.end);
            var c=b.Point(b.end);
            if(!Radar15Near(a)&&!Radar15Near(c)&&!Radar15Near(b.Center))return;
            Radar15Stroke(a,c,Mathf.Max(3.2f,b.half),Radar15Bridge,radar15WorkStep);
        }

        void Radar15Upload(){
            var swapPix=radar15Front;radar15Front=radar15Back;radar15Back=swapPix;
            var swapTex=Radar15TexLive;Radar15TexLive=radar15TexBack;radar15TexBack=swapTex;
            Radar15TexLive.SetPixels32(radar15Front);
            Radar15TexLive.Apply(false,false);
            Radar15Origin=radar15WorkOrigin;
            Radar15Metres=radar15WorkMetres;
            radar15BuiltAt=radar15WorkAt;
            radar15BuiltZoom=Radar15Metres;
            radar15BuiltCells=radar15WorkCells;
            Radar15HaveLive=true;
            Radar15Builds++;
            radar15Phase=0;
        }

        Color32 Radar15Ground(WorldData.Tile tile,float mx,float my){
            if(tile==null)return Radar15Land;
            Color32 c=tile.At(new Vector2(mx,my));
            if(c.a==2)return Radar15Land;
            if(c.g>c.b*1.35f&&c.g>=c.r)return tile.houses.Count==0?Radar15Wood:Radar15Park;
            return Radar15Land;
        }

        void Radar15PaintRoadsBrute(WorldData data,float step){
            var roads=data.roads;
            float pad=16;
            float minx=radar15WorkOrigin.x-pad,miny=radar15WorkOrigin.y-pad;
            float maxx=radar15WorkOrigin.x+radar15WorkMetres+pad,maxy=radar15WorkOrigin.y+radar15WorkMetres+pad;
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
            int x0=Mathf.Clamp(Mathf.FloorToInt((minx-radar15WorkOrigin.x)/step),0,n-1);
            int x1=Mathf.Clamp(Mathf.CeilToInt((maxx-radar15WorkOrigin.x)/step),0,n-1);
            int yTop=Mathf.Clamp(n-1-Mathf.CeilToInt((maxy-radar15WorkOrigin.y)/step),0,n-1);
            int yBot=Mathf.Clamp(n-1-Mathf.FloorToInt((miny-radar15WorkOrigin.y)/step),0,n-1);
            if(yTop>yBot){int t=yTop;yTop=yBot;yBot=t;}
            for(int y=yTop;y<=yBot;y++){
                float my=radar15WorkOrigin.y+(n-1-y+.5f)*step;
                for(int x=x0;x<=x1;x++){
                    float mx=radar15WorkOrigin.x+(x+.5f)*step;
                    if(Radar15Inside(poly,mx,my))radar15Back[y*n+x]=Radar15House;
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
            if(maxx<radar15WorkOrigin.x||maxy<radar15WorkOrigin.y||minx>radar15WorkOrigin.x+radar15WorkMetres||miny>radar15WorkOrigin.y+radar15WorkMetres)return;
            int x0=Mathf.Clamp(Mathf.FloorToInt((minx-radar15WorkOrigin.x)/step),0,n-1);
            int x1=Mathf.Clamp(Mathf.CeilToInt((maxx-radar15WorkOrigin.x)/step),0,n-1);
            int yTop=Mathf.Clamp(n-1-Mathf.CeilToInt((maxy-radar15WorkOrigin.y)/step),0,n-1);
            int yBot=Mathf.Clamp(n-1-Mathf.FloorToInt((miny-radar15WorkOrigin.y)/step),0,n-1);
            if(yTop>yBot){int t=yTop;yTop=yBot;yBot=t;}
            var ab=b-a;
            float ab2=Mathf.Max(1e-6f,ab.sqrMagnitude);
            float r2=half*half;
            for(int y=yTop;y<=yBot;y++){
                float my=radar15WorkOrigin.y+(n-1-y+.5f)*step;
                for(int x=x0;x<=x1;x++){
                    float mx=radar15WorkOrigin.x+(x+.5f)*step;
                    var p=new Vector2(mx,my);
                    float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab2);
                    if((a+ab*t-p).sqrMagnitude<=r2)radar15Back[y*n+x]=ink;
                }
            }
        }

        bool Radar15Near(Vector2 p){
            return p.x>=radar15WorkOrigin.x-20&&p.y>=radar15WorkOrigin.y-20&&
                p.x<=radar15WorkOrigin.x+radar15WorkMetres+20&&p.y<=radar15WorkOrigin.y+radar15WorkMetres+20;
        }

        public Vector2 Radar15Uv(Vector2 map){
            float u=(map.x-Radar15Origin.x)/Radar15Metres;
            float v=1f-(map.y-Radar15Origin.y)/Radar15Metres;
            return new Vector2(u,v);
        }
    }
}
