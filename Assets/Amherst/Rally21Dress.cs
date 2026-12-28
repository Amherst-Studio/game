using System.Collections.Generic;
using UnityEngine;

// What makes a stage read as a rally stage: arches, boards, snow fence and tape, hay bales, barriers at drops, a farm
// stand and a few cars at the start. Laid out once from data (the same on every machine), drawn instanced, growing in
// from far off. Boards, fence, tape, bales and the table break; arch posts, barriers and cars stop a car.
namespace Amherst
{
    internal sealed class Rally21Props
    {
        internal const int ArrowRight=0,ArrowLeft=1,Fence=2,Tape=3,Bale=4,Table=5,Barrier=6,Kinds=7,Single=7;
        internal sealed class Item {
            public int kind,stage;public Vector2 a,b;   // the line it takes up on the map: equal ends for a small thing
            public Vector3 at;public Quaternion turn;
            public string model;
            public float archScale;
            public Mesh near,far;
            public MeshFilter filter;
            public MeshRenderer renderer;
            public bool close;
            public float broken=-1;public Vector3 push;
            public Transform body;
        }
        internal struct Car { public Vector2 map;public Matrix4x4 pose;public int type,paint; }

        internal readonly List<Item> items=new List<Item>(1024);
        internal readonly List<WorldData.Footprint> solids=new List<WorldData.Footprint>();
        internal readonly List<Car> cars=new List<Car>();
        internal readonly List<Vector3> clear=new List<Vector3>();      // x, y on the map and radius kept free of plants
        internal readonly Dictionary<Vector2Int,List<int>> bins=new Dictionary<Vector2Int,List<int>>();
        static readonly string[] Models={"RallyRight","RallyLeft","RallyFence","RallyTape","Bale","RallyTable","RallyBarrier"};
        readonly WorldData data;
        List<Vector4> road;List<float> roadHalf;

        static Rally21Props cached;
        internal static Rally21Props For(WorldData data){
            if(cached==null||cached.data!=data){cached=new Rally21Props(data);}
            return cached;
        }

        Rally21Props(WorldData data){
            this.data=data;
            Roads();
            foreach(var stage in Rally21.Stages){
                Arch(stage,stage.start,"START");Arch(stage,stage.finish,"FINISH");
                for(int k=0;k<stage.splits.Length;k++)Arch(stage,stage.splits[k],"SPLIT "+(k+1));
                StartArea(stage);
                Boards(stage);
                Corners(stage);
                Crossings(stage);
                Drops(stage);
            }
            for(int i=0;i<items.Count;i++){
                if(items[i].kind!=Single)items[i].model=Models[items[i].kind];
                var key=Bin((items[i].a+items[i].b)*.5f);
                if(!bins.TryGetValue(key,out var list))bins[key]=list=new List<int>(8);
                list.Add(i);
            }
            road=null;roadHalf=null;
        }
        internal static Vector2Int Bin(Vector2 p)=>new Vector2Int(Mathf.FloorToInt(p.x/8),Mathf.FloorToInt(p.y/8));

        // ---- existing roads near the stages: nothing is put on them
        void Roads(){
            road=new List<Vector4>();roadHalf=new List<float>();
            foreach(var r in data.roads){
                for(int i=1;i<r.points.Length;i++){
                    Vector2 a=r.points[i-1],b=r.points[i],lo=Vector2.Min(a,b),hi=Vector2.Max(a,b);
                    foreach(var s in Rally21.Stages){
                        if(hi.x<s.low.x-8||lo.x>s.high.x+8||hi.y<s.low.y-8||lo.y>s.high.y+8)continue;
                        road.Add(new Vector4(a.x,a.y,b.x,b.y));roadHalf.Add(WorldData.HalfRoad(r,i,0));
                        break;
                    }
                }
            }
        }
        bool OnRoad(Vector2 p,float margin){
            for(int i=0;i<road.Count;i++){
                var s=road[i];Vector2 a=new Vector2(s.x,s.y),ab=new Vector2(s.z,s.w)-a;
                float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(1e-6f,ab.sqrMagnitude));
                float reach=roadHalf[i]+margin;
                if((p-a-ab*t).sqrMagnitude<reach*reach)return true;
            }
            return false;
        }
        // Off every road and off every stage, the own one included.
        bool Free(Vector2 p,float margin){
            if(OnRoad(p,margin))return false;
            return !Rally21.Near(p,Rally21.Margin,out var g)||Mathf.Abs(g.across)>=Rally21.Wide(in g)+Mathf.Min(margin,.3f);
        }
        static float Edge(Rally21Stage s,float along)=>s.Section(along).drive?Mathf.Max(6,s.half):s.half;

        // ---- places
        Vector3 World(Vector2 p,float lift=0)=>data.World(p,lift);
        static Quaternion Facing(Vector2 way)=>Quaternion.LookRotation(new Vector3(way.x,0,-way.y),Vector3.up);
        Item Put(int kind,Rally21Stage s,Vector2 p,Vector2 way){
            var item=new Item{kind=kind,stage=s.index,a=p,b=p,at=World(p),turn=Facing(way)};
            items.Add(item);return item;
        }
        // A thing 4 m long lying between two map points, following the slope. Its x axis runs from a to b.
        void Span(int kind,Rally21Stage s,Vector2 a,Vector2 b){
            if(!Free(a,.5f)||!Free(b,.5f)||!Free((a+b)*.5f,.5f))return;
            Vector3 from=World(a),to=World(b),x=to-from;
            if(x.sqrMagnitude<.25f)return;
            x.Normalize();
            Vector3 z=Vector3.Cross(x,Vector3.up);
            var item=new Item{kind=kind,stage=s.index,a=a,b=b,at=(from+to)*.5f,turn=Quaternion.LookRotation(z,Vector3.Cross(z,x))};
            items.Add(item);
        }
        // Fence or tape beside the track from one distance to another. side: +1 right, -1 left.
        void Run(int kind,Rally21Stage s,float from,float to,int side,float off){
            from=Mathf.Max(0,from);to=Mathf.Min(s.length,to);
            for(float d=from;d+4<=to;d+=4)Span(kind,s,s.Beside(d,side*(Edge(s,d)+off)),s.Beside(d+4,side*(Edge(s,d+4)+off)));
        }
        void Solid(Vector2 p,Vector2 way,float halfAcross,float halfAlong,float tall=0){
            float a=WorldData.Heading(way);
            solids.Add(new WorldData.Footprint{low=true,rally=true,tall=tall,center=p,half=new Vector2(halfAcross,halfAlong),cos=Mathf.Cos(a),sin=Mathf.Sin(a),poly=System.Array.Empty<Vector2>()});
        }

        void Arch(Rally21Stage s,float along,string word){
            Vector2 p=s.Point(along),way=s.Way(along);
            float post=Edge(s,along)+1;
            foreach(int side in new[]{-1,1}){
                var at=s.Beside(along,side*post);
                Solid(at,way,.2f,.2f);clear.Add(new Vector3(at.x,at.y,1.5f));
            }
            var arch=Put(Single,s,p,way);
            arch.model="Rally"+word.Replace(" ","");
            arch.archScale=post/4f;
        }

        // Orange snow fence along both sides, the farm stand on the left, cars of spectators behind the fence.
        void StartArea(Rally21Stage s){
            float from=s.start-20,to=s.start+18;
            // Open towards the yard (Rally21Cars.cs), whose cars drive out there.
            for(int side=-1;side<=1;side+=2)for(float a=Mathf.Max(0,from);a+4<=to;a+=4)
                if(!Homecoming.Yard21Near(s.index,s.Beside(a+2,side*(Edge(s,a+2)+1.6f)),6.5f,3))Run(Fence,s,a,a+4,side,1.6f);
            for(int b=0;b<4;b++){var bay=Homecoming.Bay21At(s.index,b);clear.Add(new Vector3(bay.x,bay.y,3));}
            float d=Mathf.Max(2,s.start-8);
            Vector2 way=s.Way(d),right=new Vector2(-way.y,way.x);
            Vector2 table=s.Beside(d,-(Edge(s,d)+3.4f));
            if(Free(table,1.2f)){Put(Table,s,table,-right);clear.Add(new Vector3(table.x,table.y,2.5f));}
            int parked=0;
            for(int k=0;k<10&&parked<3;k++){
                int side=(k&1)==0?1:-1;
                float along=Mathf.Max(2,s.start-18+(k/2)*6.5f);
                Vector2 w=s.Way(along),p=s.Beside(along,side*(Edge(s,along)+5.6f));
                Vector2 across=new Vector2(-w.y,w.x)*side;
                // The table's side starts further on.
                if(side<0&&(p-table).sqrMagnitude<25||Homecoming.Yard21Near(s.index,p,4.2f,4))continue;
                if(!Free(p,3)||!Free(p+across*2.3f,1)||!Free(p-across*2.3f,.6f))continue;
                if(Mathf.Abs(data.Height(p+across*2)-data.Height(p-across*2))>.7f)continue;
                float a=WorldData.Heading(across);
                cars.Add(new Car{map=p,pose=Matrix4x4.TRS(World(p,.012f),data.Orientation(p,a),Vector3.one),type=Cars18.Ordinary78((s.index+parked*2)%6),paint=(s.index*3+parked*5)%12});
                Solid(p,across,1,2.43f);clear.Add(new Vector3(p.x,p.y,3.2f));
                parked++;
            }
        }

        // Distance from the start every 250 m, on the right.
        void Boards(Rally21Stage s){
            for(int n=1;s.start+n*250<s.finish-60;n++){
                float along=s.start+n*250;
                Vector2 p=s.Beside(along,Edge(s,along)+1.1f);
                if(!Free(p,.6f))continue;
                Put(Single,s,p,s.Way(along)).model="Distance"+(n*250);
                clear.Add(new Vector3(p.x,p.y,1));
            }
        }

        // Arrow boards before tight corners; bales, tape and a second board outside the tightest few.
        void Corners(Rally21Stage s){
            var found=new List<Vector3>();             // entry, apex, sharpest bend
            int n=s.line.Length,i=Mathf.RoundToInt(s.start/Rally21.Step)+12,end=Mathf.RoundToInt(s.finish/Rally21.Step)-6;
            while(i<end){
                if(Mathf.Abs(s.bend[i])<1/34f){i++;continue;}
                int first=i,apex=i;float side=Mathf.Sign(s.bend[i]),turned=0;
                while(i<end&&s.bend[i]*side>1/55f){
                    turned+=Mathf.Abs(s.bend[i])*Rally21.Step;
                    if(Mathf.Abs(s.bend[i])>Mathf.Abs(s.bend[apex]))apex=i;
                    i++;
                }
                i++;
                if(turned>.6f)found.Add(new Vector3(first*Rally21.Step,apex*Rally21.Step,s.bend[apex]));
            }
            float last=-100;
            foreach(var c in found){
                float along=Mathf.Max(s.start+8,c.x-22);
                if(along-last<25)continue;
                last=along;
                int out_=c.z>0?-1:1;                    // the outside of a right hand corner is on the left
                Vector2 p=s.Beside(along,out_*(Edge(s,along)+1));
                if(!Free(p,.6f))continue;
                Put(c.z>0?ArrowRight:ArrowLeft,s,p,s.Way(along));
                clear.Add(new Vector3(p.x,p.y,1));
            }
            var tight=new List<Vector3>(found);
            tight.Sort((a,b)=>Mathf.Abs(b.z).CompareTo(Mathf.Abs(a.z)));
            var used=new List<float>();
            foreach(var c in tight){
                if(used.Count>=4)break;
                if(used.Exists(u=>Mathf.Abs(u-c.y)<80))continue;
                used.Add(c.y);
                int out_=c.z>0?-1:1;
                Vector2 apexSpot=s.Beside(c.y,out_*(Edge(s,c.y)+1));
                if(Free(apexSpot,.6f)){Put(c.z>0?ArrowRight:ArrowLeft,s,apexSpot,s.Way(c.y));clear.Add(new Vector3(apexSpot.x,apexSpot.y,1));}
                for(int k=-2;k<=2;k++){
                    float d=c.y+k*1.7f+3;
                    Vector2 p=s.Beside(d,out_*(Edge(s,d)+.95f));
                    if(Free(p,.5f))Put(Bale,s,p,s.Way(d));
                }
                // People stand behind tape at the two sharpest.
                if(used.Count<=2)Run(Tape,s,c.y-14,c.y+16,out_,2.6f);
            }
        }

        // A warning board before and after every road or paved stretch the stage crosses.
        void Crossings(Rally21Stage s){
            var at=new List<float>();
            for(int i=0;i+1<s.line.Length;i++){
                float along=(i+.5f)*Rally21.Step;
                ref readonly var part=ref s.Section(along);
                if(part.drive)continue;
                if((part.soil==Rally21Soil.None||OnRoad(s.Point(along),0))&&along>s.start&&along<s.length-4)at.Add(along);
            }
            for(int k=0;k<at.Count;){
                int e=k;
                while(e+1<at.Count&&at[e+1]-at[e]<30)e++;
                Warning(s,at[k]-24,1);Warning(s,at[e]+24,-1);
                k=e+1;
            }
        }
        void Warning(Rally21Stage s,float along,int ahead){
            if(along<4||along>s.length-4)return;
            Vector2 way=s.Way(along)*ahead,right=new Vector2(-way.y,way.x),p=s.Point(along)+right*(Edge(s,along)+1.1f);
            if(!Free(p,.6f))return;
            Put(Single,s,p,way).model="RallyWarning";
            clear.Add(new Vector3(p.x,p.y,1));
        }

        // A guard of timber only where the ground falls away more than 1.6 m within 4 m of the edge.
        void Drops(Rally21Stage s){
            for(float d=0;d+4<=s.length;d+=4)for(int side=-1;side<=1;side+=2){
                float mid=d+2;
                if(s.Section(mid).soil==Rally21Soil.None)continue;
                if(data.Height(s.Point(mid))-data.Height(s.Beside(mid,side*(Edge(s,mid)+4)))<1.6f)continue;
                Vector2 a=s.Beside(d,side*(Edge(s,d)+1.1f)),b=s.Beside(d+4,side*(Edge(s,d+4)+1.1f));
                int before=items.Count;
                Span(Barrier,s,a,b);
                if(items.Count==before)continue;
                Vector2 way=(b-a).normalized;
                for(int k=0;k<4;k++){var p=Vector2.Lerp(a,b,(k+.5f)/4);Solid(p,way,.18f,.56f,.8f);}
                clear.Add(new Vector3((a.x+b.x)*.5f,(a.y+b.y)*.5f,2));
            }
        }

    }

    public sealed partial class Homecoming
    {
        Rally21Props rally21Props;
        readonly List<Rally21Props.Item> rally32Close=new(64);
        GameObject[] rally21Roots;          // what stands along each stage
        readonly List<Rally21Props.Item> rally21Down=new List<Rally21Props.Item>(64);
        int rally21Ran=-1;
        float rally21Mend;
        const float Rally21Far=620;         // from here on a stage stands there whole

        partial void TrackStart21(){
            rally21Props=Rally21Props.For(data);
            var paint=Valley.Headless?null:Resources.Load<Material>(Props32Path+"Rally");
            var straw=Valley.Headless?null:Resources.Load<Material>(Props32Path+"Timber");
            if(!Valley.Headless&&(!paint||!straw))Debug.LogError("Missing rally prop material");
            rally21Roots=new GameObject[Rally21.Stages.Length];
            foreach(var stage in Rally21.Stages){
                var root=rally21Roots[stage.index]=new GameObject("Rally "+stage.name);
                root.SetActive(false);root.transform.SetParent(town.transform,false);
            }
            foreach(var item in rally21Props.items){
                var thing=new GameObject("Rally prop");
                item.body=thing.transform;item.body.SetParent(rally21Roots[item.stage].transform,false);
                item.body.SetPositionAndRotation(item.at,item.turn);
                if(Valley.Headless)continue;
                var model=Props32Load(item.model);
                bool bale=item.kind==Rally21Props.Bale;
                if(!model.near||!model.far||!(bale?straw:paint))continue;
                if(item.archScale>0)item.body.localScale=new Vector3(item.archScale,1,1);
                if(bale){
                    // The reusable barn bale lies crosswise. Keep the fall pivot on the road.
                    thing=new GameObject("Straw");
                    thing.transform.SetParent(item.body,false);
                    thing.transform.localRotation=Quaternion.Euler(0,90,0);
                    thing.transform.localPosition=Vector3.down*.05f;
                }
                item.near=model.near;
                item.far=model.far;
                item.filter=thing.AddComponent<MeshFilter>();
                item.renderer=thing.AddComponent<MeshRenderer>();
                item.renderer.sharedMaterial=bale?straw:paint;
                Rally32Level(item,false);
            }
            rally21Ran=-1;rally21Down.Clear();
            foreach(var item in rally21Props.items)item.broken=-1;
        }
        partial void TrackDispose21(){
            if(rally21Roots!=null)foreach(var root in rally21Roots)if(root)Destroy(root);
            rally21Roots=null;
            rally32Close.Clear();
            if(rally21Props!=null)foreach(var item in rally21Props.items){
                item.filter=null;item.renderer=null;item.near=item.far=null;item.close=false;
            }
            rally21Props=null;rally21Down.Clear();
        }
        partial void TrackTick21(float dt){
            if(rally21Props==null||dt<=0)return;
            if(Rally21.Running!=rally21Ran){
                rally21Ran=Rally21.Running;
                if(rally21Ran>=0){Rally21Mend(true);Rally21Sweep();}
            }
            if((rally21Mend-=dt)<=0){rally21Mend=1;Rally21Mend(false);}
            for(int i=0;i<rally21Down.Count;i++){var item=rally21Down[i];if(item.broken<1){item.broken=Mathf.Min(1,item.broken+dt*2.5f);Rally21Fall(item);}}
            if(walking||!motoring||Mathf.Abs(speed)<1)return;
            // The car as a line of 3.2 m; small things round it give way.
            Vector2 way=WorldData.Direction(heading),front=player+way*1.6f,back=player-way*1.6f;
            var cell=Rally21Props.Bin(player);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                if(!rally21Props.bins.TryGetValue(new Vector2Int(cell.x+x,cell.y+y),out var list))continue;
                for(int k=0;k<list.Count;k++){
                    var item=rally21Props.items[list[k]];
                    if(item.broken>=0||item.kind==Rally21Props.Barrier)continue;
                    // Arches stand on their own posts.
                    if(item.archScale>0)continue;
                    float reach=item.kind==Rally21Props.Bale?1.25f:item.kind==Rally21Props.Table?1.7f:1.05f;
                    float gap=Mathf.Min(Mathf.Min(Rally21Gap(front,back,item.a),Rally21Gap(front,back,item.b)),
                        Mathf.Min(Rally21Gap(item.a,item.b,front),Rally21Gap(item.a,item.b,back)));
                    gap=Mathf.Min(gap,Rally21Gap(item.a,item.b,player));
                    if(gap>reach*reach||Mathf.Abs(item.at.y-data.Height(player))>2)continue;
                    item.broken=0;
                    Vector2 go=way*Mathf.Sign(speed);
                    item.push=new Vector3(go.x,0,-go.y)*Mathf.Min(1,Mathf.Abs(speed)/15);
                    rally21Down.Add(item);
                    float keep=item.kind==Rally21Props.Bale?.93f:item.kind==Rally21Props.Table?.9f:.985f;
                    if(chassis!=null)chassis.linearVelocity*=keep;
                }
            }
        }
        static float Rally21Gap(Vector2 a,Vector2 b,Vector2 p){
            var ab=b-a;
            return (p-a-ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(1e-6f,ab.sqrMagnitude))).sqrMagnitude;
        }
        // Stands everything up again: at the start of a run, and by and by what nobody is near.
        void Rally21Mend(bool all){
            for(int i=rally21Down.Count-1;i>=0;i--){
                var item=rally21Down[i];
                if(!all&&(item.a-player).sqrMagnitude<Rally21Far*Rally21Far)continue;
                item.broken=-1;Rally21Fall(item);rally21Down.RemoveAt(i);
            }
        }
        // Knocked flat, away from the car; or standing.
        static void Rally21Fall(Rally21Props.Item item){
            float fall=Mathf.Max(0,item.broken);
            bool bale=item.kind==Rally21Props.Bale;
            var axis=Vector3.Cross(Vector3.up,item.push.sqrMagnitude>.001f?item.push:Vector3.forward).normalized;
            item.body.SetPositionAndRotation(item.at+(fall>0?item.push*(fall*(bale?1.6f:.8f))+Vector3.up*(.08f*fall):Vector3.zero),
                Quaternion.AngleAxis((bale?35:82)*fall*fall,axis)*item.turn);
        }
        static void Rally32Level(Rally21Props.Item item,bool close){
            item.close=close;
            item.filter.sharedMesh=close?item.near:item.far;
            if(item.kind==Rally21Props.Fence)
                item.renderer.shadowCastingMode=close?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // A stage stands there while the eye is near it.
        partial void TrackLate21(float dt){
            if(rally21Roots==null||lens==null)return;
            Vector3 eye=lens.transform.position;
            Vector2 seen=new Vector2(eye.x,-eye.z);
            if(!Valley.Headless){
                for(int i=rally32Close.Count-1;i>=0;i--){
                    var item=rally32Close[i];
                    if((item.at-eye).sqrMagnitude<=400)continue;
                    Rally32Level(item,false);
                    rally32Close.RemoveAt(i);
                }
                var cell=Rally21Props.Bin(seen);
                for(int x=-3;x<=3;x++)for(int y=-3;y<=3;y++){
                    if(!rally21Props.bins.TryGetValue(new Vector2Int(cell.x+x,cell.y+y),out var list))continue;
                    foreach(int index in list){
                        var item=rally21Props.items[index];
                        if(item.close||!item.filter||(item.at-eye).sqrMagnitude>400)continue;
                        Rally32Level(item,true);
                        rally32Close.Add(item);
                    }
                }
            }
            foreach(var stage in Rally21.Stages){
                bool near=seen.x>stage.low.x-Rally21Far&&seen.y>stage.low.y-Rally21Far&&seen.x<stage.high.x+Rally21Far&&seen.y<stage.high.y+Rally21Far;
                if(rally21Roots[stage.index].activeSelf!=near)rally21Roots[stage.index].SetActive(near);
            }
        }
    }
}
