using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Amherst
{
    // Sample the town in slices. UI Toolkit paints the north-up back texture
    // after Update, so the next tick can publish it together with its origin.
    sealed class Radar15Map
    {
        public const int Radar15Tex=192;
        public RenderTexture Radar15TexLive;
        public Vector2 Radar15Origin;
        public float Radar15Metres=280;
        public float Radar15LastMs;
        public int Radar15Builds;
        public bool Radar15HaveLive;
        IEnumerator radar15Build;
        public bool Radar15Busy=>radar15Build!=null;
        internal bool Radar15Painting{get;private set;}
        UIDocument radar15Document;
        PanelSettings radar15Panel;
        Texture2D radar15Ground;
        Color32[] radar15Back;
        readonly List<(Vector2 a,Vector2 b,float radius,Color32 ink)> radar15Lines=new(256);
        readonly Stopwatch radar15Clock=new Stopwatch();
        Vector2 radar15BuiltAt;
        int radar15BuiltCells;
        Vector2 radar15WorkOrigin;
        float radar15WorkMetres,radar15WorkStep;
        readonly List<WorldData.Footprint> radar15Houses=new List<WorldData.Footprint>(256);
        readonly List<int> radar15RoadIds=new List<int>(128);
        readonly Dictionary<int,int> radar15LastRoad=new(128);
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

        public void Radar15Make(GameObject host,System.Action<System.Exception> fail){
            if(Radar15TexLive!=null||Valley.Headless)return;
            Radar15TexLive=Radar15Target();
            radar15Panel=Object.Instantiate(Resources.Load<PanelSettings>("AmherstPanel"));
            radar15Panel.scaleMode=PanelScaleMode.ConstantPixelSize;
            radar15Panel.scale=1;
            radar15Panel.targetTexture=Radar15Target();
            radar15Panel.clearColor=radar15Panel.clearDepthStencil=false;
            radar15Panel.forceGammaRendering=false;
            radar15Ground=new Texture2D(Radar15Tex,Radar15Tex,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            radar15Back=new Color32[Radar15Tex*Radar15Tex];
            radar15Document=host.AddComponent<UIDocument>();
            radar15Document.panelSettings=radar15Panel;
            var root=radar15Document.rootVisualElement;
            root.pickingMode=PickingMode.Ignore;
            root.style.width=root.style.height=Radar15Tex;
            root.style.backgroundImage=radar15Ground;
            root.generateVisualContent+=context=>{
                try{Radar15Paint(context);}
                catch(System.Exception e){fail(e);}
            };
            root.style.display=DisplayStyle.None;
        }

        static RenderTexture Radar15Target()=>new RenderTexture(Radar15Tex,Radar15Tex,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){
            wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,name="Radar15 map"
        };

        public void Radar15Drop(){
            if(radar15Document){
                radar15Document.panelSettings=null;
                Object.Destroy(radar15Document);
            }
            if(radar15Panel){
                Object.Destroy(radar15Panel.targetTexture);
                Object.Destroy(radar15Panel);
            }
            Object.Destroy(Radar15TexLive);
            Object.Destroy(radar15Ground);
            Radar15TexLive=null;
            radar15Back=null;
            radar15Houses.Clear();
            radar15Lines.Clear();
            radar15Document=null;
            radar15Panel=null;
            radar15Ground=null;
            Radar15Reset();
        }

        public void Radar15Reset(){
            if(radar15Document)radar15Document.rootVisualElement.style.display=DisplayStyle.None;
            radar15Build=null;
            Radar15Painting=false;
            Radar15HaveLive=false;
        }

        public bool Radar15Need(Vector2 player,float metres,int cells)=>
            !Radar15HaveLive||!Radar15TexLive.IsCreated()||(player-radar15BuiltAt).magnitude>8f||
            Mathf.Abs(metres-Radar15Metres)>12f||cells!=radar15BuiltCells;

        public void Radar15Advance(Homecoming game,Vector2 player,float metres,int cells,float budgetMs){
            if(!radar15Document||Radar15Painting)return;
            if(!Radar15Busy&&!Radar15Need(player,metres,cells))return;
            radar15Clock.Restart();
            radar15Build??=Radar15Build(game,player,metres,cells);
            while(!Radar15Painting&&radar15Clock.Elapsed.TotalMilliseconds<budgetMs){
                if(!radar15Build.MoveNext()){radar15Build=null;break;}
            }
            radar15Clock.Stop();
            Radar15LastMs=(float)radar15Clock.Elapsed.TotalMilliseconds;
        }

        // Each yield is a budget checkpoint. Only the final one waits for a frame.
        IEnumerator Radar15Build(Homecoming game,Vector2 player,float metres,int cells){
            radar15WorkMetres=Mathf.Clamp(metres,160f,480f);
            radar15WorkOrigin=player-Vector2.one*(radar15WorkMetres*.5f);
            radar15WorkStep=radar15WorkMetres/Radar15Tex;
            Radar15Collect(game.TownView,player);
            yield return null;

            const int n=Radar15Tex;
            float step=radar15WorkStep;
            WorldData.Tile tile=null;
            var last=new Vector2Int(int.MinValue,int.MinValue);
            for(int y=0;y<n;y++){
                var town=game.TownView;
                float my=radar15WorkOrigin.y+(n-1-y+.5f)*step;
                for(int x=0;x<n;x++){
                    float mx=radar15WorkOrigin.x+(x+.5f)*step;
                    var at=new Vector2(mx,my);
                    var cell=WorldData.Cell(at);
                    if(town!=null&&cell!=last){
                        tile=town.Tile(at);
                        last=cell;
                    }
                    radar15Back[y*n+x]=Radar15Ground(tile,at);
                }
                yield return null;
            }
            for(int y=0;y<n;y+=2){
                var data=game.TownData;
                if(data==null)break;
                float my=radar15WorkOrigin.y+(n-1-y+.5f)*step;
                for(int x=0;x<n;x+=2){
                    var at=new Vector2(radar15WorkOrigin.x+(x+.5f)*step,my);
                    if(data.lakes.Distance(at)<=0&&!(my<Lake27Data.Seam&&data.lake27!=null&&data.lake27.Water(at,out float level)&&level>data.Height(at)))continue;
                    // The even-sized grid samples one water level per 2x2 block.
                    int i=y*n+x;
                    radar15Back[i]=radar15Back[i+1]=radar15Back[i+n]=radar15Back[i+n+1]=Radar15Water;
                }
                yield return null;
            }

            radar15Lines.Clear();
            var roads=game.TownData?.roads;
            if(roads!=null){
                int count=radar15RoadsAny?radar15RoadIds.Count:roads.Length;
                for(int i=0;i<count;i++){
                    int id=radar15RoadsAny?radar15RoadIds[i]:i;
                    if((uint)id<(uint)roads.Length&&(!radar15RoadsAny||radar15LastRoad[id]==i))
                        Radar15RoadLines(roads[id]);
                    yield return null;
                }
            }
            var spans=game.TownData?.spans?.spans;
            if(spans!=null)foreach(var b in spans){
                if(b==null)continue;
                var a=b.Point(-b.end);
                var c=b.Point(b.end);
                if(Radar15Near(a)||Radar15Near(c)||Radar15Near(b.Center))
                    Radar15Line(a,c,Mathf.Max(3.2f,b.half),Radar15Bridge);
                yield return null;
            }

            radar15Ground.SetPixels32(radar15Back);
            radar15Ground.Apply(false,false);
            var root=radar15Document.rootVisualElement;
            root.panel.SetTextureDirty(radar15Ground);
            Radar15Painting=true;
            root.style.display=DisplayStyle.Flex;
            root.MarkDirtyRepaint();
            yield return null;

            root.style.display=DisplayStyle.None;
            var previous=Radar15TexLive;
            Radar15TexLive=radar15Panel.targetTexture;
            radar15Panel.targetTexture=previous;
            Radar15Origin=radar15WorkOrigin;
            Radar15Metres=radar15WorkMetres;
            radar15BuiltAt=player;
            radar15BuiltCells=cells;
            Radar15HaveLive=true;
            Radar15Builds++;
        }

        void Radar15Collect(Neighborhood town,Vector2 player){
            radar15Houses.Clear();
            radar15RoadIds.Clear();
            radar15LastRoad.Clear();
            radar15RoadsAny=false;
            if(town==null)return;
            Vector2Int mid=WorldData.Cell(player);
            for(int dy=-2;dy<=2;dy++)for(int dx=-2;dx<=2;dx++){
                var houses=town.Houses(mid+new Vector2Int(dx,dy));
                if(houses==null)continue;
                for(int i=0;i<houses.Count;i++){
                    var h=houses[i];
                    if(h==null||h.low)continue;
                    if((h.center-player).sqrMagnitude>220f*220f)continue;
                    radar15Houses.Add(h);
                }
            }
            Vector2Int lo=WorldData.Cell(radar15WorkOrigin);
            Vector2Int hi=WorldData.Cell(radar15WorkOrigin+Vector2.one*radar15WorkMetres);
            for(int cy=lo.y;cy<=hi.y;cy++)for(int cx=lo.x;cx<=hi.x;cx++){
                var cell=new Vector2Int(cx,cy);
                var tile=town.Tile(WorldData.Origin(cell)+Vector2.one*2);
                if(tile==null||tile.roadIds==null)continue;
                radar15RoadsAny=true;
                // Adjacent tiles repeat roads. Keep the last occurrence for crossing order.
                foreach(int id in tile.roadIds){
                    radar15LastRoad[id]=radar15RoadIds.Count;
                    radar15RoadIds.Add(id);
                }
            }
        }

        void Radar15RoadLines(WorldData.Road road){
            var pts=road?.points;
            if(pts==null||pts.Length<2)return;
            // Without a loaded road index, keep the original 16 m point filter.
            if(!radar15RoadsAny){
                int k=0;
                while(k<pts.Length&&!Radar15Near(pts[k],16))k++;
                if(k==pts.Length)return;
            }
            int type=Mathf.Clamp(road.type,0,4);
            for(int i=1;i<pts.Length;i++){
                float half=WorldData.HalfWidths[type];
                if(road.widths!=null&&i<road.widths.Length)
                    half=.5f*Mathf.Lerp(road.widths[i-1],road.widths[i],.5f);
                Radar15Line(pts[i-1],pts[i],half,Radar15Road[type]);
            }
        }

        static Color32 Radar15Ground(WorldData.Tile tile,Vector2 at){
            if(tile==null)return Radar15Land;
            Color32 c=tile.At(at);
            if(c.a==2)return Radar15Land;
            if(c.g>c.b*1.35f&&c.g>=c.r)return tile.Homes==0?Radar15Wood:Radar15Park;
            return Radar15Land;
        }

        bool Radar15Near(Vector2 p,float pad=20)=>
            p.x>=radar15WorkOrigin.x-pad&&p.y>=radar15WorkOrigin.y-pad&&
            p.x<=radar15WorkOrigin.x+radar15WorkMetres+pad&&p.y<=radar15WorkOrigin.y+radar15WorkMetres+pad;

        void Radar15Line(Vector2 a,Vector2 b,float half,Color32 ink){
            float pad=half+radar15WorkStep;
            if(Mathf.Max(a.x,b.x)<radar15WorkOrigin.x-pad||Mathf.Max(a.y,b.y)<radar15WorkOrigin.y-pad||
                Mathf.Min(a.x,b.x)>radar15WorkOrigin.x+radar15WorkMetres+pad||Mathf.Min(a.y,b.y)>radar15WorkOrigin.y+radar15WorkMetres+pad)return;
            radar15Lines.Add((Radar15Pixel(a),Radar15Pixel(b),half/radar15WorkStep,ink));
        }

        // Panel y increases south, just like map y. Only texture UVs flip.
        Vector2 Radar15Pixel(Vector2 at)=>(at-radar15WorkOrigin)/radar15WorkStep;

        void Radar15Paint(MeshGenerationContext context){
            if(!Radar15Painting)return;
            // Charge path submission to the same slice as the texture upload.
            radar15Clock.Start();
            var p=context.painter2D;
            p.fillColor=Radar15House;
            foreach(var h in radar15Houses){
                p.BeginPath();
                if(h.poly!=null&&h.poly.Length>=3){
                    p.MoveTo(Radar15Pixel(h.poly[0]));
                    for(int i=1;i<h.poly.Length;i++)p.LineTo(Radar15Pixel(h.poly[i]));
                }else{
                    var x=new Vector2(h.cos,h.sin)*h.half.x;
                    var y=new Vector2(-h.sin,h.cos)*h.half.y;
                    p.MoveTo(Radar15Pixel(h.center+x+y));
                    p.LineTo(Radar15Pixel(h.center+x-y));
                    p.LineTo(Radar15Pixel(h.center-x-y));
                    p.LineTo(Radar15Pixel(h.center-x+y));
                }
                p.ClosePath();
                p.Fill(FillRule.OddEven);
            }
            p.lineCap=LineCap.Round;
            foreach(var line in radar15Lines){
                p.BeginPath();
                if(line.a==line.b){
                    p.fillColor=line.ink;
                    p.Arc(line.a,line.radius,0,360);
                    p.Fill();
                }else{
                    p.strokeColor=line.ink;
                    p.lineWidth=2*line.radius;
                    p.MoveTo(line.a);
                    p.LineTo(line.b);
                    p.Stroke();
                }
            }
            radar15Clock.Stop();
            Radar15LastMs=(float)radar15Clock.Elapsed.TotalMilliseconds;
            Radar15Painting=false;
        }

        public Vector2 Radar15Uv(Vector2 map){
            float u=(map.x-Radar15Origin.x)/Radar15Metres;
            float v=1f-(map.y-Radar15Origin.y)/Radar15Metres;
            return new Vector2(u,v);
        }
    }
}
