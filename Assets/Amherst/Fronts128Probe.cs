#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst {
    sealed class ZFight179 {
        internal static readonly bool Enabled=Valley.Probe("-fronts128Probe");
        readonly List<(int pane,int axis,float depth,Rect rect,bool before)> panels=new();
        internal Vector3Int before,after;
        // F128 is in millimeters. Count the whole quad once, including opposed jamb faces.
        internal void Record(int pane,Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool raw){
            var lo=Vector3.Min(Vector3.Min(a,b),Vector3.Min(c,d));
            var hi=Vector3.Max(Vector3.Max(a,b),Vector3.Max(c,d));
            int axis=lo.x==hi.x?0:lo.y==hi.y?1:lo.z==hi.z?2:-1;
            if(axis<0)return;
            int x=(axis+1)%3,y=(axis+2)%3;
            var r=Rect.MinMaxRect(lo[x],lo[y],hi[x],hi[y]);
            if(r.width*r.height<=200000)return;
            foreach(var p in panels){
                if(p.before!=raw||p.pane!=pane||p.axis!=axis||Mathf.Abs(p.depth-lo[axis])>=5)continue;
                float w=Mathf.Min(r.xMax,p.rect.xMax)-Mathf.Max(r.xMin,p.rect.xMin);
                float h=Mathf.Min(r.yMax,p.rect.yMax)-Mathf.Max(r.yMin,p.rect.yMin);
                if(w<=0||w*h<=200000)continue;
                int kind=axis==2?0:p.depth==lo[axis]?1:2;
                if(raw)before[kind]++;else after[kind]++;
            }
            panels.Add((pane,axis,lo[axis],r,raw));
        }

        internal struct Front {
            internal Vector3 center,normal;
            internal float half,height,key;
            internal string kind;
            internal bool glass;
        }
        internal readonly List<Front> fronts=new();
        readonly Dictionary<(Vector3,Vector3,string),Vector3> halves=new();
        // Landmark triangles have separate vertices. Join the two halves by their diagonal.
        internal void Triangle(Vector3 a,Vector3 b,Vector3 c,string kind,bool glass,float key){
            if((a-b).sqrMagnitude>(a-c).sqrMagnitude)(b,c)=(c,b);
            if((b-c).sqrMagnitude>(a-c).sqrMagnitude)(a,b)=(b,a);
            if(a.y>c.y)(a,c)=(c,a);
            float h=c.y-a.y;
            if(h<.02f||Mathf.Min(Mathf.Abs(b.y-a.y),Mathf.Abs(b.y-c.y))>.001f)return;
            var u=c-a;u.y=0;
            float w=u.magnitude;
            if(w*h<=.2f)return;
            var end=b.y-a.y<h*.5f?c:a;
            if(Mathf.Abs(b.x-end.x)+Mathf.Abs(b.z-end.z)>.001f)return;
            var id=(a,c,kind);
            if(!halves.TryGetValue(id,out var other)){halves[id]=b;return;}
            if((b+other-a-c).sqrMagnitude>.000004f)return;
            halves.Remove(id);
            fronts.Add(new Front{center=(a+c)*.5f,normal=new Vector3(u.z,0,-u.x)/w,
                half=w*.5f,height=h*.5f,kind=kind,glass=glass,key=key});
        }
        internal void Finish(){halves.Clear();halves.TrimExcess();panels.Clear();}
    }

    sealed partial class FabricBuilt {
        internal readonly ZFight179 zFight179=ZFight179.Enabled?new ZFight179():null;
        internal int view132Prints,view133Kicks,view139Slots;
        internal Vector3 view139Goods,view139Panel,view139Normal;
    }

    // Keep the evidence with the worker's page until that page is actually uploaded.
    struct View132Survey {
        internal int green,dry,edge,invalid,paint,road;
        internal int view133Sand,view133Gutter;

        internal Vector2 shoulder,stripe;
        internal void Lawn(float mix){
            if(mix>=.08f&&mix<.20f)green++;
            if(mix>.44f&&mix<.85f)dry++;
        }
        internal void Shoulder(Vector2 p,Color32 from,Color32 to,float gap){
            int loss=from.r-to.r;
            if(loss<0||loss>from.r*.48f+.5f||from.b!=to.b||to.g<from.g||to.a<from.a||
                loss!=to.g-from.g+to.a-from.a)invalid++;
            if(gap<.5f&&to.a-from.a>=28){
                if(edge==0)shoulder=p;
                edge++;
            }
        }
        internal void Lane(Vector2 p,bool marking,float delta){
            if(!marking){
                if(Mathf.Abs(delta)>.06f)road++;
            }else if(delta>.16f){
                if(paint==0)stripe=p;
                paint++;
            }
        }
    }

    public sealed partial class Neighborhood {
        readonly Dictionary<Vector2Int,ZFight179> zFight179Town=new(),zFight179Fabric=new();
        void ZFight179Landmark(Vector2Int cell,SurfaceBuffers src){
            var survey=zFight179Town[cell]=new ZFight179();
            for(int k=0;k<src.groupCount;k++){
                var ix=src.groups[k];
                string kind="landmark-"+k;
                for(int i=0;i+2<ix.Count;i+=3)
                    survey.Triangle(src.vertices[ix[i]],src.vertices[ix[i+1]],src.vertices[ix[i+2]],
                        kind,k==5||k==9||k==10||k==14,src.uv[ix[i]].x);
            }
            survey.Finish();
        }
        void ZFight179Fabric(FabricBuilt built){
            var survey=zFight179Fabric[built.cell]=built.zFight179;
            var shift=built.root36.transform.position;
            Vector3 At(int i)=>built.vertices[(int)built.indices[i]].position+shift;
            for(int k=0,i=0;k<built.slots.Length;k++){
                string kind=fabric.slots[built.slots[k]];
                bool glass=kind=="glass"||kind=="lit_glass"||kind=="shopfront"||kind==Shops12Book.Fronts128Slot;
                int end=i+built.counts[k];
                for(;i<end;i+=3)survey.Triangle(At(i),At(i+1),At(i+2),kind,glass,0);
            }
            survey.Finish();
        }
        internal bool ZFight179Window(Vector3 eye,Vector3 forward,out Vector3 pane,out Vector3 face){
            pane=face=default;
            // In the pool shot the hours sign is 290 pixels right of center at 960 x 540, 56 degrees.
            var right=Vector3.Cross(Vector3.up,forward);
            float slope=290f/270f*Mathf.Tan(28*Mathf.Deg2Rad);
            float best=.10f;
            foreach(var pair in active){
                var block=pair.Value;
                if(block.front22==null||!zFight179Town.TryGetValue(pair.Key,out var survey))continue;
                foreach(var s in block.front22){
                    if(s.kind!=FrontKind22.Shop||s.Open(22.5f))continue;
                    var delta=s.at-eye;
                    float ahead=Vector3.Dot(delta,forward);
                    if(ahead<=0||ahead>40||Vector3.Dot(delta,s.face)>=0)continue;
                    float miss=Mathf.Abs(Vector3.Dot(delta,right)/ahead-slope);
                    if(miss>=best)continue;
                    var center=s.at-s.face*.035f;
                    foreach(var f in survey.fronts){
                        if(f.kind!="landmark-9"||f.key<1000)continue;
                        var offset=center-f.center;
                        if(Mathf.Abs(Vector3.Dot(offset,f.normal))>.01f||Mathf.Abs(offset.y)>f.height||
                            Mathf.Abs(Vector3.Dot(offset,Vector3.Cross(f.normal,Vector3.up)))>f.half)continue;
                        best=miss;
                        face=s.face;
                        pane=center;
                        break;
                    }
                }
            }
            return face!=default;
        }
        internal int ZFight179Survey(string stop,Vector3 window){
            var all=new List<ZFight179.Front>();
            Vector3Int before=default,after=default;
            foreach(var pair in active)
                if(pair.Value.details&&zFight179Town.TryGetValue(pair.Key,out var survey))all.AddRange(survey.fronts);
            foreach(var pair in fabricLive){
                if(!pair.Value.nearShown||!zFight179Fabric.TryGetValue(pair.Key,out var page))continue;
                all.AddRange(page.fronts);
                before+=page.before;after+=page.after;
            }
            all.Sort((a,b)=>a.center.x.CompareTo(b.center.x));
            float widest=0;
            foreach(var f in all)widest=Mathf.Max(widest,f.half);
            int panes=0,own=after.x+after.y+after.z,left=0;
            var pairs=new Dictionary<string,int>();
            for(int i=0;i<all.Count;i++){
                var a=all[i];
                if(!a.glass)continue;
                panes++;
                var axis=Vector3.Cross(a.normal,Vector3.up);
                var offset=window-a.center;
                bool target=window!=default&&Mathf.Abs(Vector3.Dot(offset,a.normal))<.01f&&
                    Mathf.Abs(offset.y)<=a.height&&Mathf.Abs(Vector3.Dot(offset,axis))<=a.half;
                if(target)Debug.Log($"ZFIGHT179 pane={a.center:F5} normal={a.normal:F6} kind={a.kind} UV={a.key:F5}");
                float reach=target?1:.005f;
                while(left<i&&a.center.x-all[left].center.x>2*widest+1)left++;
                for(int j=left;j<all.Count;j++){
                    var b=all[j];
                    if(j==i||b.glass&&j<i)continue;
                    var d=b.center-a.center;
                    if(d.x>a.half+widest+reach)break;
                    if(Mathf.Abs(d.x)>a.half+b.half+reach||Mathf.Abs(Vector3.Dot(b.normal,axis))>.0005f)continue;
                    float gap=Mathf.Abs(Vector3.Dot(d,a.normal));
                    if(gap>=.005f&&!target)continue;
                    float h=Mathf.Min(2*Mathf.Min(a.height,b.height),a.height+b.height-Mathf.Abs(d.y));
                    float w=Mathf.Min(2*Mathf.Min(a.half,b.half),a.half+b.half-Mathf.Abs(Vector3.Dot(d,axis)));
                    if(h<=0||w*h<=.2f)continue;
                    if(target&&gap<1)Debug.Log($"ZFIGHT179 {b.kind} at {b.center:F5} gap={gap*1000:F3}mm area={w*h:F3}");
                    if(gap>=.005f)continue;
                    string key=a.kind+"/"+b.kind;
                    pairs.TryGetValue(key,out int n);pairs[key]=n+1;
                }
            }
            Debug.Log($"ZFIGHT179 {stop} panes={panes} scene pairs (diagnostic)={string.Join(", ",pairs)} cabinet/jamb/sign {before} -> {after} own={own} limit=0");
            if(window!=default&&panes==0)throw new InvalidOperationException("ZFIGHT179 no downtown glass measured");
            return own;
        }
        internal View132Survey view132Total;
        internal Vector2Int view132PaintCell;
        internal static readonly Vector2 View132Campus=new(-175.45f,2184.03f);
        internal static readonly Vector2 View133Woods=new(5470.53f,-6089.31f);
        internal Vector2 view133Walk,view133Clump,view139Edge,view139Out;
        internal Vector3 view139Goods,view139Panel,view139Normal;
        internal float view137WalkError;
        internal int View137Returns(Vector2Int cell){
            var origin=WorldData.Origin(cell);
            int x=((int)origin.x-woodOrigin.x)/4,y=((int)origin.y-woodOrigin.y)/4;
            if(x<0||y<0||x+36>woodWidth||y+36>woodHeight)return -1;
            int hits=0;
            for(int j=0;j<36;j++)for(int i=0;i<36;i++)
                if(lowerReturns[(y+j)*woodWidth+x+i]>=2)hits++;
            return hits;
        }
        internal int view133Walks,view133Kicks,view137Planted,view137Survived;
        internal bool View133Curb(Vector2 at){
            if(!active.TryGetValue(WorldData.Cell(at),out var b)||!b.details)return false;
            int slot=Array.IndexOf(b.detailSlots,19);
            return slot>=0&&b.details.GetIndexCount(slot)>0&&fronts[19].shader==walkShader39&&
                fronts[19].GetFloat("_View133Curb")==1;
        }
        internal bool View133Dock(Vector2 at){
            if(!Lake27Ready)return false;
            foreach(var filter in lake27Things.GetComponentsInChildren<MeshFilter>()){
                var mesh=filter.sharedMesh;
                if(!mesh||mesh.name!="Lake dock straight 0")continue;
                var p=filter.transform.position;
                if((new Vector2(p.x,-p.z)-at).sqrMagnitude<9&&mesh.vertexCount==1608+24*40&&
                   mesh.GetIndexCount(0)==2796+24*60&&filter.GetComponentInParent<LODGroup>().fadeMode==LODFadeMode.CrossFade)return true;
            }
            return false;
        }
        int view132Main,view132West,view132Brick;
        void View132Publish(FabricBuilt built){
            if(ZFight179.Enabled)ZFight179Fabric(built);
            if(built.cell==new Vector2Int(0,11)){
                view133Kicks=built.view133Kicks;
                view139Goods=built.view139Goods;
                view139Panel=built.view139Panel;
                view139Normal=built.view139Normal;
                view132Main=built.view132Prints==1?built.view139Slots:-1;
            }
            if(built.cell==new Vector2Int(-3,7))view132West=built.view132Prints==1?built.view139Slots:-1;
            if(built.cell==new Vector2Int(-2,7))view132Brick=built.view132Prints==1?built.view139Slots:-1;
        }
        internal int View139Slots(Vector2 aim)=>WorldData.Cell(aim).x switch{
            0=>view132Main,-3=>view132West,-2=>view132Brick,_=>-1
        };
        void View132Upload(GroundCut cut,Block block){
            var cell=block.tile.cell;
            var page=cut.view132Survey;
            view132Total.view133Gutter=Math.Max(view132Total.view133Gutter,page.view133Gutter);
            if(cut.beach&&cut.faces[0].Count>0)
                view132Total.view133Sand=Math.Max(view132Total.view133Sand,page.view133Sand);
            // Both borrowed plants must survive all of the walk and lot exclusions.
            view137Planted+=cut.view137Count;
            for(int i=0;i<cut.view137Count;i++){
                var root=cut.view137Roots[2*i];
                var mate=cut.view137Roots[2*i+1];
                int pair=0;
                foreach(var t in block.grove){
                    if(t.model13!=Evergreen13||t.brushRange!=157)continue;
                    if(Woods128Root(t)==root)pair|=1;
                    if(Woods128Root(t)==mate)pair|=2;
                    if(pair==3)break;
                }
                if(pair!=3)continue;
                view137Survived++;
                if(view133Clump==default||(root-View133Woods).sqrMagnitude<(view133Clump-View133Woods).sqrMagnitude)
                    view133Clump=root;
            }
            if(cell==WorldData.Cell(View132Campus)&&cut.faces[0].Count>0){
                view132Total.green=page.green;
                view132Total.dry=page.dry;
            }
            if(page.edge>view132Total.edge&&cut.faces[0].Count>0){
                view132Total.edge=page.edge;
                view132Total.shoulder=page.shoulder;
            }
            if(page.paint>view132Total.paint){
                view132Total.paint=page.paint;
                view132Total.stripe=page.stripe;
                view132PaintCell=cell;
            }
            view132Total.invalid+=page.invalid;
            view132Total.road=Math.Max(view132Total.road,page.road);
        }
        internal bool View132LawnBound(){
            var block=active[WorldData.Cell(View132Campus)];
            var props=new MaterialPropertyBlock();
            block.root.transform.Find("Ground").GetComponent<MeshRenderer>().GetPropertyBlock(props,0);
            return block.cover&&props.GetTexture("_Control")==block.cover&&
                Mathf.Abs(props.GetVector("_Splat0_ST").x-80)<.001f&&Mathf.Abs(props.GetVector("_Splat1_ST").x-61)<.001f;
        }
        internal bool View132RoadBound(Vector2Int cell,int count){
            if(!active.TryGetValue(cell,out var block)||!block.striping||!block.paving)return false;
            return block.striping.vertexCount>=count&&stripes39.GetFloat("_Chips")>1.25f&&
                block.striping.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)&&
                block.paving.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color);
        }

        internal int Fronts128Panes(Vector2 at){
            if(!fabricLive.TryGetValue(WorldData.Cell(at),out var live)||!live.nearShown||!live.nearMesh)return -1;
            int slot=Shops12Book.First+Shops12Book.Fronts128Glass;
            int index=Array.IndexOf(live.nearSlots,slot);
            if(index<0||!fabricShown[slot])return 0;
            return (int)live.nearMesh.GetIndexCount(index)/6;
        }
    }

    sealed partial class Rooms19Host {
        internal static int view133Tiles;
        internal bool View137InRoom=>inside!=null;
        internal bool View133Floor(){
            if(inside?.room.name!="diner"||!inside.ready||Fading||view133Tiles!=466)return false;
            game.HoldCamera(inside.World(5.35f,2.45f,1.53f),inside.World(1.9f,2.75f,.12f),61);
            return true;
        }
    }

    public sealed partial class Homecoming {
        // -amherstTest -detail -view132Probe. Use a graphics player.
        IEnumerator View132Probe(){
            Require(!Valley.Headless,"view132 needs graphics");
            mute=true;
            Valley.RequestHour(13,true);
            var dir=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrWhiteSpace(dir))dir=TestFolder;
            Directory.CreateDirectory(dir);
            int failures=0;
            void Check(bool ok,string reason){
                if(!ok)throw new InvalidOperationException(reason);
            }
            // ShotGuard quits on the first exception, including one in a nested capture.
            IEnumerator Attempt(string name,IEnumerator shot){
                var stack=new System.Collections.Generic.Stack<IEnumerator>();
                stack.Push(shot);
                while(stack.Count>0){
                    var step=stack.Peek();
                    object value;
                    try{
                        if(!step.MoveNext()){stack.Pop();continue;}
                        value=step.Current;
                    }catch(Exception e){
                        failures++;
                        ReleaseCamera();
                        Debug.LogError($"PROBE FAIL view132 {name} {e.Message}");
                        yield break;
                    }
                    if(value is IEnumerator child)stack.Push(child);
                    else yield return value;
                }
                Debug.Log("PROBE PASS view132 "+name);
            }
            IEnumerator Save(string name){
                yield return new WaitForEndOfFrame();
                var image=CaptureView();
                Check(image!=null,"view132 capture "+name);
                try{File.WriteAllBytes(Path.Combine(dir,"view132-"+name+".png"),image.EncodeToPNG());}
                finally{Destroy(image);ReleaseCamera();}
            }
            IEnumerator Frame(string name,Vector2 eye,Vector2 aim,float height,int panes=0,int slots=0,float? floor=null,float eyeHeight=1.62f){
                var direction=(aim-eye).normalized;
                Teleport(eye-direction*5,Mathf.Atan2(direction.x,-direction.y));
                page=0;
                Vector3 At(Vector2 p,float up)=>floor.HasValue?new Vector3(p.x,floor.Value+up,-p.y):data.World(p,up);
                HoldCamera(At(eye,eyeHeight),At(aim,height),51);
                int quiet=0;
                double limit=Time.realtimeSinceStartupAsDouble+40;
                while(quiet<28&&Time.realtimeSinceStartupAsDouble<limit){
                    yield return null;
                    bool ready=town.Queued==0&&town.Resident(WorldData.Cell(aim));
                    if(panes!=0)ready&=town.Fronts128Panes(aim)==panes;
                    if(name=="dock")ready&=town.Lake27Ready;
                    quiet=ready?quiet+1:0;
                }
                Check(quiet==28,"view132 page timeout "+name);
                if(panes!=0)Check(town.View139Slots(aim)==slots,"view132 "+name+" slots "+town.View139Slots(aim));
                yield return Save(name);
                Debug.Log($"VIEW132 {name} aim={aim} panes={panes} slots={slots}");
            }
            IEnumerator Campus(){
                var lawn=Neighborhood.View132Campus;
                yield return Frame("campus",lawn+new Vector2(2.2f,4.6f),lawn+new Vector2(-.8f,.6f),.12f);
                Check(town.View132LawnBound(),"view132 campus control and grass scales");
            }
            IEnumerator Cabinet(){
                yield return Frame("cabinet",new(136.4f,1600.8f),new(133.65f,1599.24f),.38f,5,9);
                var normal=new Vector2(town.view139Normal.x,-town.view139Normal.z);
                Check(normal.sqrMagnitude>.9f,"view139 fitted shelf");
                var goods=new Vector2(town.view139Goods.x,-town.view139Goods.z);
                var panel=new Vector2(town.view139Panel.x,-town.view139Panel.z);
                yield return Frame("goods",goods+normal*1.24f,goods,.13f,5,9,town.view139Goods.y,.32f);
                yield return Frame("panel",panel+normal*1.56f,panel,-.74f,5,9,town.view139Panel.y,-.53f);
                Check(town.view133Kicks==14,"view133 cabinet count "+town.view133Kicks);
            }
            IEnumerator Walk(){
                var walk=town.view133Walk;
                Check(town.view133Walks>0&&(walk-town.Campus124Library).sqrMagnitude<120*120,"view133 college walk");
                yield return Frame("walk",walk+(walk-town.Campus124Library).normalized*4,walk,.02f);
                var edge=town.view139Edge;
                Check((edge-walk).sqrMagnitude<400,"view139 walk boundary");
                yield return Frame("outline",edge+town.view139Out*2.6f,edge,.02f,eyeHeight:3.2f);
                Debug.Log($"VIEW137 walk peak centroid error={town.view137WalkError:F5} m");
                Check(town.view137WalkError<.005f,"college walk terrain mismatch");
            }
            IEnumerator Curb(){
                var median=new Vector2(-783.58f,495.77f);
                Place(median,0);
                var avenue=town.Street(median);
                var way=WorldData.Direction(avenue.heading);
                var right=new Vector2(-way.y,way.x);
                var curb=avenue.point+right*avenue.width;
                yield return Frame("curb",curb-way*3.8f+right*.72f,curb,.08f);
                var target=curb+right*1.65f;
                var slabs=town.WalkTriangles(WorldData.Cell(target));
                float best=4;
                var edge=target;
                if(slabs!=null)for(int i=0;i<slabs.Count;i+=3){
                    for(int j=0;j<3;j++){
                        var a=slabs[i+j];var b=slabs[i+(j+1)%3];
                        var start=new Vector2(a.x,-a.z);var end=new Vector2(b.x,-b.z);
                        if(Mathf.Abs(Vector2.Dot((end-start).normalized,way))<.98f)continue;
                        float dist=Kerb17.Away(target,start,end,out float t);
                        if(dist>=best)continue;
                        best=dist;edge=Vector2.Lerp(start,end,t);
                    }
                }
                yield return Frame("step",edge-right*.87f-way*.82f,edge,.055f,eyeHeight:.67f);
                Check(town.View133Curb(curb),"view133 curb stone mesh and finish");
            }
            IEnumerator Verge(){
                Place(Neighborhood.View133Woods,0);
                yield return Stream13Settle(35);
                var site=Neighborhood.View133Woods;
                Debug.Log($"VIEW137 woods eligible survey bins={town.View137Returns(WorldData.Cell(site))} (-1 outside) pairs={town.view137Planted} surviving={town.view137Survived}");
                // Visit surveyed roadside pages if the old camera is outside dense brush.
                if(town.view133Clump==default){
                    int visits=0;
                    foreach(var cell in town.Roadside125Cells(site)){
                        if(town.Resident(cell)||town.View137Returns(cell)<80)continue;
                        Place(WorldData.Origin(cell)+Vector2.one*72,0);
                        yield return Stream13Settle(35);
                        if(town.view133Clump!=default||++visits==6)break;
                    }
                }
                var verge=town.view133Clump;
                Debug.Log($"VIEW137 planted={town.view137Planted} survived={town.view137Survived} nearest={verge} distance={Vector2.Distance(verge,Neighborhood.View133Woods):F1}");
                Check(verge!=default,"view133 no surviving verge pair on surveyed pages");
                if(!town.Resident(WorldData.Cell(verge))){
                    Place(verge,0);
                    yield return Stream13Settle(35);
                }
                Check(town.Resident(WorldData.Cell(verge)),"verge page timeout");
                var lane=town.Street(verge);
                yield return Frame("verge",lane.point-WorldData.Direction(lane.heading)*4,verge,.38f);
            }
            IEnumerator Beach(){
                yield return Frame("beach",new(-175.5f,-2915),new(-179,-2921),.04f);
                Check(town.view132Total.view133Sand>12,"view133 compacted sand");
            }
            IEnumerator Dock(){
                var lake=data.lake27;
                var dock=lake.DockAt(lake.Berth.at,3);
                Check(dock!=null,"view133 berth survey");
                var deck=dock.Nearest(lake.Berth.at);
                yield return Frame("dock",deck-(dock.b-dock.a).normalized*3,deck,0,floor:dock.top);
                Check(town.View133Dock(deck),"view133 floating berth, fasteners and cross-fade");
            }
            IEnumerator Diner(){
                var rooms=Rooms19Host.Live;
                Check(rooms!=null,"view133 rooms host");
                yield return rooms.CoopEnter();
                Check(rooms.View133Floor(),"view133 diner upload");
                yield return null;
                yield return Save("diner");
            }
            IEnumerator Survey(){
                FindStraight();
                yield return OnRoad(0);
                // The longest road can lie outside the shoulder survey. Visit real pages before judging coverage.
                var cells=town.Roadside125Cells(probeFrom);
                for(int i=1;i<cells.Count&&i<=16&&(town.view132Total.edge<=8||town.view132Total.paint<=12);i++){
                    if(town.Resident(cells[i]))continue;
                    Place(WorldData.Origin(cells[i])+Vector2.one*72,0);
                    yield return Stream13Settle(35);
                }
            }
            IEnumerator LeaveDiner(){
                var rooms=Rooms19Host.Live;
                if(rooms!=null&&rooms.View137InRoom)yield return rooms.CoopLeave();
            }
            IEnumerator Road(bool paint){
                var s=town.view132Total;
                var paintCell=town.view132PaintCell;
                Check(paint?s.paint>12:s.edge>8,paint?"insufficient paint":"insufficient shoulder");
                var at=paint?s.stripe:s.shoulder;
                Place(at,0);
                double limit=Time.realtimeSinceStartupAsDouble+40;
                while(!town.Resident(WorldData.Cell(at))&&Time.realtimeSinceStartupAsDouble<limit)yield return null;
                Check(town.Resident(WorldData.Cell(at)),"view132 road page timeout");
                var road=town.Street(at);
                var along=WorldData.Direction(road.heading);
                var side=new Vector2(-along.y,along.x);
                if(Vector2.Dot(side,at-road.point)<0)side=-side;
                yield return Frame(paint?"paint":"shoulder",at-along*3-side*.85f,at,.03f);
                if(paint)Check(town.View132RoadBound(paintCell,s.paint),"view132 wear on both road meshes");
            }

            yield return Attempt("campus",Campus());
            yield return Attempt("main",Frame("main",new(137,1600),new(133.65f,1599.24f),1.43f,5,9));
            yield return Attempt("cabinet",Cabinet());
            yield return Attempt("west",Frame("west",new(-341.6f,1024),new(-337.18f,1021.1f),1.6f,12,15));
            yield return Attempt("brick",Frame("brick",new(-265.9f,1121.25f),new(-263.3f,1121.45f),1.38f,7,6));
            yield return Attempt("walk",Walk());
            yield return Attempt("curb",Curb());
            yield return Attempt("verge",Verge());
            yield return Attempt("beach",Beach());
            yield return Attempt("dock",Dock());
            yield return Attempt("diner",Diner());
            yield return Attempt("leave diner",LeaveDiner());
            if(failures==0)Debug.Log($"PROBE PASS view133 seven surfaces walk={town.view133Walks} kicks={town.view133Kicks} "+
                $"gutter={town.view132Total.view133Gutter} sand={town.view132Total.view133Sand} tile={Rooms19Host.view133Tiles}");
            yield return Attempt("road survey",Survey());
            yield return Attempt("shoulder",Road(false));
            yield return Attempt("paint",Road(true));
            var totals=town.view132Total;
            Debug.Log($"VIEW132 campus green={totals.green} dry={totals.dry} shoulder={totals.edge} invalid={totals.invalid} asphalt={totals.road} paint={totals.paint}");
            if(totals.green<=40||totals.dry<=40||totals.invalid!=0||totals.road<=30){
                failures++;
                Debug.LogError("PROBE FAIL view132 lawn or road samples");
            }
            Require(failures==0,$"view132 {failures} failed checks after all captures");
            Debug.Log("PROBE PASS view132 all twelve surfaces");
        }

        // -amherstTest -detail -fronts128Probe. Repeat each camera after dark.
        IEnumerator Fronts128Probe(){
            Require(!Valley.Headless,"fronts128 needs graphics");
            var dir=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrWhiteSpace(dir))dir=TestFolder;
            Directory.CreateDirectory(dir);
            mute=true;
            var stops=new (string name,Vector2 eye,Vector2 aim,int panes)[]{
                ("window-3m",new(-389.5f,1568),new(-389.5f,1578),0),
                ("campus",Neighborhood.View132Campus,Neighborhood.View132Campus+Vector2.up*10,0),
                ("residential",new(-770.08f,3091.7f),new(-773,3074.88f),0),
                ("pleasant-original",new(-394,1535),new(-387.2f,1532.3f),0),
                ("main-original",new(-368,1588),new(-374.7f,1580.4f),0),
                ("main-east",new(139.0f,1602.4f),new(133.65f,1599.24f),5),
                ("awnings",new(-352.2f,1079.5f),new(-347.77f,1084.13f),12),
                ("pottery",new(-341.6f,1024.0f),new(-337.18f,1021.1f),12),
                ("brick",new(-265.9f,1121.25f),new(-263.3f,1121.45f),7)
            };
            int zFight179Failures=0;
            foreach(var stop in stops){
                var direction=(stop.aim-stop.eye).normalized;
                Teleport(stop.name=="window-3m"?stop.eye:stop.eye-direction*5,Mathf.Atan2(direction.x,-direction.y));
                page=0;
                var eye=data.World(stop.eye,1.65f);
                var aim=data.World(stop.aim,stop.name=="brick"?1.38f:1.83f);
                HoldCamera(eye,aim,53);
                for(int night=0;night<2;night++){
                    float hour=night==0?13:stop.name=="window-3m"?22.5f:21;
                    Valley.RequestHour(hour,true);
                    int quiet=0;
                    double limit=Time.realtimeSinceStartupAsDouble+40;
                    while(quiet<28&&Time.realtimeSinceStartupAsDouble<limit){
                        yield return null;
                        bool ready=town.Queued==0&&Mathf.Abs(Valley.Hour-hour)<.15f;
                        if(stop.panes!=0)ready&=town.Fronts128Panes(stop.aim)==stop.panes;
                        quiet=ready?quiet+1:0;
                    }
                    Vector3 window=default;
                    if(stop.name=="window-3m"){
                        var first=Night148Nearest(stop.eye,0,100);
                        Require(first!=null,"ZFIGHT179 missing pool lamp");
                        var second=Night148Nearest(Night148Map(first.ground),16,85);
                        Require(second!=null,"ZFIGHT179 missing second lamp");
                        var forward=second.ground-first.ground;forward.y=0;forward.Normalize();
                        Require(town.ZFight179Window(first.ground-forward*7+Vector3.up*1.75f,forward,out window,out var face),
                            "ZFIGHT179 missing closed shop");
                        HoldCamera(window+face*3,window+Vector3.up*.45f,56);
                        CutHistory();
                        yield return Course18Draw(32);
                    }
                    if(night==0)zFight179Failures+=town.ZFight179Survey(stop.name,window);
                    string name="fronts128-"+stop.name+(night==0?"-day":"-night");
                    yield return new WaitForEndOfFrame();
                    var image=CaptureView();
                    Require(image!=null,name+" capture");
                    try{
                        File.WriteAllBytes(Path.Combine(dir,name+".png"),image.EncodeToPNG());
                    }finally{Destroy(image);}
                    Require(quiet==28,name+" timed out, page panes "+town.Fronts128Panes(stop.aim));
                    Debug.Log("PROBE PASS "+name+" hour "+Valley.Hour);
                }
            }
            ReleaseCamera();
            Require(zFight179Failures==0,"ZFIGHT179 overlapping display faces");
        }
    }
}
#endif
