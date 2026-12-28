using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Amherst
{
    // Outlined silhouettes in a 20-unit square. Shared across the HUD, map and phone.
    internal sealed class Symbols31:VisualElement
    {
        static readonly int[][] paths={
            new[]{0,-9,8,0,0,9,-8,0},                                      // diamond
            new[]{-8,-6,8,-6,8,1,0,9,-8,1},                                // shield
            new[]{-9,-4,-4,-4,-4,-8,4,-8,4,-4,9,-4,9,7,-9,7},             // case
            new[]{-8,9,-8,-9,1,-9,1,-6,9,-6,9,3,0,3,0,0,-4,0,-4,9},       // flag
            new[]{-9,1,0,-9,9,1,9,9,0,0,-9,9},                             // chevron
            new[]{0,-10,3,-3,10,0,3,3,0,10,-3,3,-10,0,-3,-3},             // spark
            new[]{-10,6,-8,-5,-5,-7,5,-7,8,-5,10,6,7,8,3,4,-3,4,-7,8},         // controller
            new[]{-9,-1,-6,-8,6,-8,9,-1,7,0,7,8,2,8,2,2,-2,2,-2,8,-7,8,-7,0},
            new[]{-9,-5,0,-10,9,-5,9,5,0,10,-9,5},
            new[]{-8,-8,8,-8,8,9,4,9,4,6,-4,6,-4,9,-8,9}
        };
        struct Symbol {internal Kind31 kind;internal Vector2 p,bearing,offset;internal float r,alpha,height;internal bool focus;}
        readonly List<Symbol> symbols=new List<Symbol>(64);
        int count,badges;
#if AMHERST_TESTS
        internal float Radius74(Vector2 p){
            float radius=0;
            for(int i=0;i<count;i++)if((symbols[i].p-p).sqrMagnitude<1)radius=Mathf.Max(radius,symbols[i].r);
            return radius;
        }
#endif
        Vector2 arrow,forward;
        float arrowSize;
        bool hasArrow;
        static readonly string[] numbers={"","","2","3","4","5","6","7","8","9","9+"};
        bool dirty;
        public Symbols31(){
            pickingMode=PickingMode.Ignore;
            generateVisualContent+=Draw;
        }
        internal void Begin(){count=badges=0;hasArrow=false;}
        internal void Player(Vector2 at,float angle,float size){
            var dir=WorldData.Direction(angle);
            if(arrow!=at||forward!=dir||arrowSize!=size)dirty=true;
            arrow=at;forward=dir;arrowSize=size;hasArrow=true;
            // Child labels paint after the vector layer. Keep them clear of the player.
            for(int i=0;i<badges;i++){
                var b=this[i];
                float dx=b.style.left.value.value-at.x,dy=b.style.top.value.value-at.y;
                float edge=size+3;
                if(dx<edge&&dx+17> -edge&&dy<edge&&dy+15> -edge)b.style.left=at.x+edge;
            }
        }
        void Badge(Vector2 at,int n){
            if(badges==childCount){
                var label=new Label{pickingMode=PickingMode.Ignore};
                label.style.position=Position.Absolute;
                label.style.width=17;label.style.height=15;
                label.style.fontSize=12;label.style.unityFontStyleAndWeight=FontStyle.Bold;
                label.style.unityTextAlign=TextAnchor.MiddleCenter;
                label.style.color=Color.white;label.style.backgroundColor=new Color(.033f,.071f,.108f);
                Add(label);
            }
            var b=(Label)this[badges++];
            b.text=numbers[Mathf.Min(n,10)];
            b.style.left=at.x-4;b.style.top=at.y-10;
            b.style.display=DisplayStyle.Flex;
        }
        internal void Add(Kind31 kind,Vector2 p,float r,float alpha=1,float height=0,bool focus=false,Vector2 bearing=default,Vector2 offset=default,int stack=1){
            if(stack>1)Badge(p+new Vector2(r*.6f,-r*.5f),stack);
            if(count<symbols.Count){
                var s=symbols[count];
                if(s.kind==kind&&s.p==p&&s.r==r&&s.alpha==alpha&&s.height==height&&s.focus==focus&&s.bearing==bearing&&s.offset==offset){count++;return;}
            }else symbols.Add(default);
            symbols[count++]=new Symbol{kind=kind,p=p,r=r,alpha=alpha,height=height,focus=focus,bearing=bearing,offset=offset};
            dirty=true;
        }
        internal void Finish(){
            for(int i=badges;i<childCount;i++)this[i].style.display=DisplayStyle.None;
            if(!hasArrow&&arrowSize!=0){arrowSize=0;dirty=true;}
            if(symbols.Count>count){symbols.RemoveRange(count,symbols.Count-count);dirty=true;}
            if(dirty)MarkDirtyRepaint();
            dirty=false;
        }
        internal void Single(Kind31 kind,float size){
            Begin();Add(kind,Vector2.one*(size*.5f),size*.4f);Finish();
        }
        void Draw(MeshGenerationContext context){
            if(contentRect.width<1||contentRect.height<1)return;
            long start=Homecoming.Begin31();
            var p=context.painter2D;
            p.lineJoin=LineJoin.Round;
            for(int i=0;i<count;i++){
                var s=symbols[i];
                var ink=new Color(.033f,.071f,.108f,s.alpha);
                var fill=Mark31.Palette[(int)s.kind];fill.a=s.alpha;
                var path=paths[(int)s.kind];
                float scale=s.r*.1f;
                Vector2 at=s.p;
                if(s.offset!=Vector2.zero){
                    p.BeginPath();p.MoveTo(at-s.offset);p.LineTo(at);
                    p.strokeColor=ink;p.lineWidth=3;p.Stroke();
                    p.strokeColor=fill;p.lineWidth=1;p.Stroke();
                }
                p.BeginPath();
                p.MoveTo(at+new Vector2(path[0],path[1])*scale);
                for(int k=2;k<path.Length;k+=2)p.LineTo(at+new Vector2(path[k],path[k+1])*scale);
                p.ClosePath();
                if(s.focus){
                    p.strokeColor=new Color(1,.96f,.84f,s.alpha);p.lineWidth=6;p.Stroke();
                }
                p.strokeColor=ink;p.lineWidth=3.3f;p.Stroke();
                p.fillColor=fill;p.Fill();
                if(s.kind==Kind31.Mission||s.kind==Kind31.Goal){
                    p.BeginPath();
                    p.MoveTo(at+Vector2.up*(s.r*.35f));p.LineTo(at+Vector2.down*(s.r*.35f));
                    p.lineWidth=scale*(s.kind==Kind31.Mission?3:7);p.Stroke();
                }
                if(s.kind==Kind31.Game){
                    p.BeginPath();
                    p.MoveTo(at+new Vector2(-6,-1)*scale);p.LineTo(at+new Vector2(-2,-1)*scale);
                    p.MoveTo(at+new Vector2(-4,-3)*scale);p.LineTo(at+new Vector2(-4,1)*scale);
                    p.MoveTo(at+new Vector2(3,-1)*scale);p.LineTo(at+new Vector2(6,-1)*scale);
                    p.lineWidth=2*scale;p.Stroke();
                }
                if(s.kind==Kind31.Transit){
                    p.BeginPath();p.MoveTo(at+new Vector2(-5,-2)*scale);p.LineTo(at+new Vector2(5,-2)*scale);
                    p.lineWidth=4*scale;p.Stroke();
                }
                if(s.bearing!=Vector2.zero){
                    var normal=new Vector2(-s.bearing.y,s.bearing.x)*3.8f;
                    var basePoint=at+s.bearing*(s.r+1);
                    p.BeginPath();p.MoveTo(basePoint+normal);p.LineTo(basePoint+s.bearing*5);
                    p.LineTo(basePoint-normal);p.ClosePath();p.lineWidth=2;p.Stroke();p.Fill();
                }
                if(s.height!=0){
                    var tip=at+new Vector2(0,-s.height*(s.r+3));
                    p.BeginPath();p.MoveTo(tip+new Vector2(-4,0));p.LineTo(tip+new Vector2(0,-s.height*5));
                    p.LineTo(tip+new Vector2(4,0));p.ClosePath();p.lineWidth=2.5f;p.Stroke();p.Fill();
                }
            }
            if(arrowSize>0){
                var tip=forward*arrowSize;
                var wing=new Vector2(-tip.y,tip.x)*.68f;
                p.BeginPath();p.MoveTo(arrow+tip);
                p.LineTo(arrow-tip*.78f+wing);p.LineTo(arrow-tip*.42f);p.LineTo(arrow-tip*.78f-wing);p.ClosePath();
                p.strokeColor=new Color(.033f,.071f,.108f);p.lineWidth=4;p.Stroke();
                p.fillColor=Color.white;p.Fill();
            }
            Homecoming.End31(start);
        }
    }

    public sealed partial class Homecoming
    {
        internal static long Begin31(){
#if AMHERST_TESTS
            if(measure31)return System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            return 0;
        }
        internal static void End31(long start){
#if AMHERST_TESTS
            if(start!=0)elapsed31+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
#endif
        }

        // A sight line walks through walls, trees and cars and takes half a millisecond, so each marker keeps its answer
        // for half a second and only every eighth frame looks one up. A marker nobody has looked at yet stays hidden until its turn.
        readonly Dictionary<Vector3Int,(float until,bool clear)> sight31=new Dictionary<Vector3Int,(float,bool)>(64);
        int sights31;
        bool Clear31(in Mark31 m,Vector3 world,float height){
            var key=new Vector3Int(Mathf.RoundToInt(m.at.x),Mathf.RoundToInt(m.at.y),(int)m.kind);
            bool known=sight31.TryGetValue(key,out var last);
            if(known&&Time.unscaledTime<last.until||sights31>=1||(Time.frameCount&7)!=0)return known&&last.clear;
            sights31++;
            long began=Begin31();
            // The physics ray is the cheap one: it settles most walls and cars first.
            bool clear=!Physics.Linecast(Valley.CamPos,world,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&
                Guns27Sight(Valley.CamPos,world)&&(height<=2.5f||m.kind==Kind31.Transit||Guns27Sight(Valley.CamPos,data.World(m.at,1.7f)));
            Sighted31(began);
            if(!known&&sight31.Count>=256)sight31.Clear();
            sight31[key]=(Time.unscaledTime+.5f,clear);
            return clear;
        }
        static void Sighted31(long start){
#if AMHERST_TESTS
            if(start!=0)sighted31+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
#endif
        }
        static void Collected31(long start){
#if AMHERST_TESTS
            if(start!=0)collected31+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
#endif
        }
        internal void World31(){
            long start=Begin31();
            Collect31();
            Notices31();
            Collected31(start);
            sights31=0;
            var canvas=Hud.Layer("world31").Element<Symbols31>(0,0,Hud.W,Hud.H);
            canvas.Begin();
            if(lens!=null&&!window16&&!inspecting&&!openingOn&&!up14){
                for(int i=0;i<marks31.Count;i++){
                    var m=marks31[i];
                    if(!Visible31(m)||m.d2>=m.range*m.range)continue;
                    float distance=Mathf.Sqrt(m.d2);
                    float fade=Mathf.Clamp01((m.range-distance)*.08f);
                    float height=m.person?2.28f:m.kind==Kind31.Transit?3.4f:1.95f;      // over the roof of a bus shelter
                    if(m.radius>0&&missions13Tube)Missions13Column(m.Color,m.at,m.radius,.38f,fade*m.Alpha);
                    bool beam=!m.faint&&(m.objective||(m.Story||m.active)&&mode31==0)&&missions13Tube;
                    if(beam)height+=Mathf.SmoothStep(0,6,Mathf.InverseLerp(7,60,distance));
                    var world=data.World(m.at,height);
                    var spot=lens.WorldToScreenPoint(world);
                    if(spot.z<=0)continue;
                    var p=new Vector2(spot.x/Hud.Scale,Hud.H-spot.y/Hud.Scale);
                    if(p.x<16||p.x>Hud.W-16||p.y<26||p.y>Hud.H-34||p.x<255&&p.y>Hud.H-190)continue;
                    // Check the giver as well as the high tip, so it cannot float above a close wall.
                    if((distance<55||(Valley.CamPos-world).sqrMagnitude<55*55)&&!Clear31(m,world,height))continue;
                    if(beam)Missions13Column(m.Color,m.at,.24f,height,fade*Mathf.InverseLerp(4,17,distance));
                    if(!m.person)fade*=Mathf.InverseLerp(1.5f,5,distance);
                    if(fade<=0)continue;
                    canvas.Add(m.kind,p,m.tracked74?17:m.person&&distance<9?8:m.Rim?12:9,fade*m.Alpha,stack:m.count);
                    SeenSymbol46(m.kind);Drawn31(2,i);
                }
            }
            canvas.Finish();
            End31(start);
        }
        static void Wave31(CastRig rig,float phase){
            if(rig==null||rig.head==null||phase>=1.55f)return;
            var arm=rig.right;
            if(arm.upper==null||arm.lower==null||arm.wrist==null)return;
            float t=Mathf.SmoothStep(0,1,Mathf.Min(phase,1.55f-phase)*4);
            var turn=rig.body.rotation;
            var hand=rig.head.position+turn*(new Vector3(.34f+.085f*Mathf.Sin(phase*13),.08f,.19f)*rig.WorldSize);
            Reach(arm.upper,arm.lower,arm.wrist,Vector3.Lerp(arm.wrist.position,hand,t),turn*new Vector3(.7f,-1,-.15f));
            if(arm.digits!=null&&arm.digits[2,0]!=null){
                var v=arm.digits[2,0].position-arm.wrist.position;
                arm.wrist.rotation=Quaternion.Slerp(arm.wrist.rotation,Quaternion.FromToRotation(v,Vector3.up)*arm.wrist.rotation,t);
            }
        }
        partial void Drawn31(int surface,int row);
        internal void Radar31(Radar15 radar,Symbols31 canvas,float x,float y,float width,float height,float angle,bool course){
            long start=Begin31();
            canvas.Begin();
            var origin=radar.Project31(player,x,y,width,height,false);
            float feet=walking&&walker?walker.position.y:data.Height(player);
            for(int n=nearest31>=0?-1:0;!course&&n<marks31.Count;n++){
                if(n==nearest31)continue;
                int i=n<0?nearest31:n;
                var m=marks31[i];
                if(!Visible31(m)||!m.Rim&&m.d2>(m.kind==Kind31.Shop?120*120:280*280))continue;
                var p=radar.Project31(m.at,x,y,width,height,false);
                bool rim=p.x<x+10||p.x>x+width-10||p.y<y+10||p.y>y+height-10;
                Vector2 bearing=default;
                if(rim){
                    if(!m.tracked74&&(!m.Rim||m.Story&&i!=nearest31&&i!=chosen31&&i!=newest31||
                        m.kind==Kind31.Event&&i!=eventRim31))continue;
                    bearing=(p-origin).normalized;
                    p=radar.Project31(m.at,x,y,width,height,true);
                    p.x=Mathf.Clamp(p.x,x+11,x+width-11);p.y=Mathf.Clamp(p.y,y+11,y+height-11);
                    // Spread crowded offers along the edge, retaining the actual bearing for the nearest.
                    if(i!=nearest31)p=Spread31(p,x,y,width,height);
                }
                float r=i==nearest31?9:m.Rim?7.5f:6;
                if(m.kind==Kind31.Event&&pulse31>Time.unscaledTime)r+=1.6f*(1+Mathf.Cos((pulse31-Time.unscaledTime)*8));
                float dy=m.d2>160*160?0:data.Height(m.at)-feet;
                canvas.Add(m.kind,p,m.tracked74?r*1.6f:r,m.Alpha,Mathf.Abs(dy)>4?Mathf.Sign(dy):0,i==nearest31||m.active,bearing,stack:m.count);
                SeenSymbol46(m.kind);Drawn31(1,i);
                rim31.Add(p);
            }
            rim31.Clear();
            canvas.Player(origin,angle,10);
            canvas.Finish();
            End31(start);
        }
        readonly List<Vector2> rim31=new List<Vector2>(48);
        Vector2 Spread31(Vector2 p,float x,float y,float w,float h){
            bool vertical=p.x<=x+11||p.x>=x+w-11;
            for(int k=0;k<9;k++){
                var q=p+(vertical?Vector2.up:Vector2.right)*((k+1)/2*17*(k%2==1?1:-1));
                if(q.x<x+11||q.x>x+w-11||q.y<y+11||q.y>y+h-11)continue;
                bool free=true;
                foreach(var other in rim31)if((other-q).sqrMagnitude<16*16){free=false;break;}
                if(free)return q;
            }
            return p;
        }
    }
}
