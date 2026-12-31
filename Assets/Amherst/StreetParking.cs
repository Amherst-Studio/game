using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        internal void LifeStopList(List<(Vector2 pole,Vector2 along,int style)> into){
            foreach(var s in stops)into.Add((s.pole,s.t,s.style));
        }
    }

    // Cars left along the downtown kerbs. A space is kept only where the asphalt
    // is wide enough that no lane of any street runs through it. Outside downtown
    // the streets of Parking17Plan have them along one side, the lanes moved over.
    public sealed partial class Homecoming
    {
        struct ParkedSlot {
            internal int cars128Id;
            public Vector2 map,forward;
            public int type,paint,roadKey; // road index + 1 for generated spaces
            public int garage,build;  // session only, never an entry in somebody else's book
            public float roll,length,width;
            public Matrix4x4 pose;
            public bool bus30;
            // Set while drawing: a space fills or empties only where nobody sees it happen.
            public bool parking17Street,parking17Shown,parking17Known,parking17Drawn;
        }
        readonly Dictionary<Vector2Int,List<ParkedSlot>> parkedCells=new Dictionary<Vector2Int,List<ParkedSlot>>();
        readonly List<ParkedSlot> parkedNear=new List<ParkedSlot>(256);
        readonly List<(Vector2 pole,Vector2 along,int style)> lifeStops=new List<(Vector2,Vector2,int)>();
        float parkedClock;
        int parkedBuilt,parkedSlots;
        double parkedWorst;
        readonly System.Diagnostics.Stopwatch parkedWatch=new System.Diagnostics.Stopwatch();
        static bool Downtown(Vector2 p)=>(p-new Vector2(-380,1560)).sqrMagnitude<430*430;

        // One cell a tick: the nearest downtown cell that has not been looked at.
        void ParkedStep(float dt){
            if(parkedMaking!=null){
                parkedWatch.Restart();
                bool more=true;
                while(more&&parkedWatch.Elapsed.TotalMilliseconds<1)more=parkedMaking.MoveNext();
                parkedWorst=System.Math.Max(parkedWorst,parkedWatch.Elapsed.TotalMilliseconds);
                parking17Ms+=parkedWatch.Elapsed.TotalMilliseconds;
                if(!more){parkedMaking=null;parkedBuilt++;parkedSlots+=parkedMade.Count;}
                return;
            }
            bool flight44=Flying44&&!Coop16Runs;
            if(!flight44&&(parkedClock-=dt)>0)return;
            parkedClock=.2f;
            var centre=WorldData.Cell(flight44?Switch30Stream:player);
            for(int ring=0;ring<=2;ring++)for(int i=-ring;i<=ring;i++)for(int j=-ring;j<=ring;j++){
                if(Mathf.Max(Mathf.Abs(i),Mathf.Abs(j))!=ring)continue;
                var key=centre+new Vector2Int(i,j);
                if(parkedCells.ContainsKey(key)||!town.Resident(key))continue;
                parkedCells[key]=parkedMade=new List<ParkedSlot>();
                parkedMaking=ParkedBuild(key,parkedMade);
                return;
            }
        }
        void ParkedFill(){
            parking17Fresh=Time.realtimeSinceStartup+2;
            // TrafficTick advances the destination one slice at a time through landing.
            if(Flying44&&!Coop16Runs)return;
            for(int i=0;i<25;i++){
                if(parkedMaking==null){parkedClock=0;ParkedStep(0);}
                if(parkedMaking==null)continue;
                while(parkedMaking.MoveNext()){}
                parkedMaking=null;parkedBuilt++;parkedSlots+=parkedMade.Count;
            }
        }
        System.Collections.IEnumerator parkedMaking;
        List<ParkedSlot> parkedMade;
        // For a distant guest verify a single road's generated candidate without streaming its tile.
        System.Collections.IEnumerator ParkedBuild(Vector2Int key,List<ParkedSlot> made,int roadId=-1,Vector2 wanted=default){
            bool remote=roadId>=0;
            var ids=remote?new[]{roadId}:town.Tile(WorldData.Origin(key)+Vector2.one*72)?.roadIds;
            if(ids==null)yield break;
            if(!remote&&lifeStops.Count==0)town.LifeStopList(lifeStops);
            foreach(int id in ids){
                var road=data.roads[id];
                if(road.type<2||string.IsNullOrEmpty(road.name)||road.points.Length<2)continue;
                int only=data.controls.direction[id];
                for(int s=1;s<road.points.Length;s++){
                    Vector2 a=road.points[s-1],b=road.points[s];
                    float length=Vector2.Distance(a,b);
                    if(length<.5f)continue;
                    var along=(b-a)/length;
                    var across=new Vector2(-along.y,along.x);
                    float wa=road.widths!=null?road.widths[s-1]*.5f:WorldData.HalfWidths[road.type];
                    float wb=road.widths!=null?road.widths[s]*.5f:wa;
                    for(float at=2.6f;at<length;at+=6.3f){
                        var centre=a+along*at;
                        if(!Downtown(centre)||(remote?(centre-wanted).sqrMagnitude>400:WorldData.Cell(centre)!=key))continue;
                        float width=Mathf.Lerp(wa,wb,at/length);
                        for(int side=-1;side<=1;side+=2){
                            int hx=Mathf.RoundToInt(centre.x*2),hy=Mathf.RoundToInt(centre.y*2)+side*7919;
                            float roll=Valley.Hash01(hx,hy,1);
                            if(roll>.78f)continue;
                            if(!remote)yield return null;
                            var forward=only!=0?along*only:side>0?along:-along;
                            // Widest first: as near the kerb as the asphalt allows.
                            for(float inset=1.05f;inset<=2.05f;inset+=.25f){
                                float shift=(Valley.Hash01(hx,hy,2)-.5f)*.7f;
                                var p=centre+along*shift+across*(side*(width+1.2f-inset-1.2f));
                                if(remote?Coop16CarKey(p)!=Coop16CarKey(wanted):!ParkedClear(p,forward,made))continue;
                                var slot=new ParkedSlot{roadKey=id+1,map=p,forward=forward,roll=roll,type=Cars18.PickParked(Valley.HashInt(hx*31+hy,1000)),paint=Valley.HashInt(hx+hy*17+3,12)};
                                if(remote){made.Add(slot);yield break;}
                                slot.length=Valley.CarLength[slot.type];slot.width=Valley.CarWidth[slot.type];
                                var deck=data.spans.ForRoad(p,id);
                                float yaw=Heading(forward)+(Valley.Hash01(hx,hy,3)-.5f)*.05f;
                                slot.pose=Matrix4x4.TRS(data.spans.Position(p,deck,.012f),data.spans.Rotation(p,yaw,deck),Vector3.one);
                                made.Add(slot);
                                break;
                            }
                        }
                    }
                }
            }
            foreach(int id in ids){
                var street=data.parking17.Of(id);
                if(street==null)continue;
                foreach(var space in street.spaces){
                    if(remote){
                        Parking17Slot(street,in space,null,out var candidate);
                        if(Coop16CarKey(candidate.map)==Coop16CarKey(wanted)){made.Add(candidate);yield break;}
                        continue;
                    }
                    if(WorldData.Cell(space.point)!=key)continue;
                    yield return null;
                    if(Parking17Slot(street,in space,made,out var slot))made.Add(slot);
                }
            }
        }
        // Why spaces of the plan were not used here; read by the probe.
        readonly int[] parking17Refused=new int[6];
        internal static readonly string[] parking17Reasons={"asphalt","driveway or lot way","building or thing","bus stop","taken","lane"};
        float parking17Fresh,parking17Forced=-1;      // forced: the probe's share of spaces in use
        double parking17Ms;
        // The plan's space against what only the loaded ground knows.
        bool Parking17Slot(Parking17Plan.Street street,in Parking17Plan.Space space,List<ParkedSlot> made,out ParkedSlot slot){
            var side=new Vector2(-space.along.y,space.along.x)*street.side;
            var forward=space.along*street.side;
            slot=new ParkedSlot{roadKey=street.road+1,forward=forward,type=space.type,paint=space.paint,roll=Mathf.Max(.001f,space.roll),parking17Street=true,
                length=Valley.CarLength[space.type],width=Valley.CarWidth[space.type]};
            var p=space.point+space.along*space.nudge+side*(space.half-space.gap-slot.width*.5f);
            slot.map=p;
            if(DealerLot78.Reserved78(p))return false;
            if(made==null)return true;
            if(data.boltwood?.Opening(p,3)==true)return Parking17No(0);
            if(space.half*2-space.gap-slot.width<Parking17Plan.Free)return Parking17No(0);
            float l=slot.length*.5f-.25f,w=slot.width*.5f-.1f;
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j+=2){
                var c=p+forward*(i*l)+side*(j*w);
                if(town.Paving(c)!=1||data.spans.At(c)!=null)return Parking17No(0);
                if(town.InBuilding(c))return Parking17No(2);
            }
            for(int i=-1;i<=1;i++){
                var kerb=p+forward*(i*l)+side*(slot.width*.5f+.9f);
                if(town.KerbsideDriveway(kerb)||town.KerbsideDriveway(p+forward*(i*l)))return Parking17No(1);
            }
            var cell=WorldData.Cell(p);
            var lots=town.lots10;
            if(lots!=null)for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)if(lots.cells.TryGetValue(cell+new Vector2Int(i,j),out var records))
                foreach(int id in records){
                    var record=lots.records[id];
                    if(record.kind==Lots10.Kind.Access&&(record.p-p).sqrMagnitude<9*9)return Parking17No(1);
                }
            if(town.Blocked(p,.9f))return Parking17No(2);
            foreach(var stop in lifeStops)if((stop.pole-p).sqrMagnitude<11*11)return Parking17No(3);
            if(Parking17Taken(p,made))return Parking17No(4);
            if(Parking17InLane(p,forward,slot.length,slot.width,.2f))return Parking17No(5);
            var deck=data.spans.ForRoad(p,street.road);
            float yaw=Heading(forward)+space.wobble;
            slot.pose=Matrix4x4.TRS(data.spans.Position(p,deck,.012f),data.spans.Rotation(p,yaw,deck),Vector3.one);
            return true;
        }
        bool Parking17No(int why){parking17Refused[why]++;return false;}
        bool Parking17Taken(Vector2 p,List<ParkedSlot> made){
            foreach(var other in made)if((other.map-p).sqrMagnitude<5.6f*5.6f)return true;
            var cell=WorldData.Cell(p);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)if(parkedCells.TryGetValue(cell+new Vector2Int(i,j),out var list)&&list!=made)
                foreach(var other in list)if((other.map-p).sqrMagnitude<5.6f*5.6f)return true;
            return false;
        }
        // Does any lane of any street, either way, pass within 'clear' of a body parked here
        // with a car of ordinary width in it?
        bool Parking17InLane(Vector2 p,Vector2 forward,float length,float width,float clear){
            var cell=WorldData.Cell(p);
            var across=new Vector2(-forward.y,forward.x);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                if(!roadCells.TryGetValue(cell+new Vector2Int(i,j),out var list))continue;
                for(int n=0;n<list.Count;n++){
                    var road=data.roads[list[n].road];
                    if(road.type<1)continue;
                    int end=list[n].index;
                    Vector2 a=road.points[end-1],b=road.points[end],ab=b-a;
                    if(ab.sqrMagnitude<.25f)continue;
                    float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude);
                    if((a+ab*t-p).sqrMagnitude>12*12)continue;
                    for(int step=-1;step<=1;step+=2){
                        if(data.controls.direction[road.id]==-step)continue;
                        int to=step>0?end:end-1;
                        for(int k=-1;k<=1;k++){
                            var near=p+forward*(k*length*.5f);
                            // Short of the nodes, where the direction of the piece is still its own.
                            float u=Mathf.Clamp(Vector2.Dot(near-a,ab)/ab.sqrMagnitude,.02f,.98f);
                            var at=a+ab*u;
                            carProbe.road=road;carProbe.step=step;carProbe.to=to;carProbe.position=at;
                            carProbe.offset=SideOffset(road);
                            var lane=TrafficLane(carProbe,at,to,out var dir);
                            var rel=near-lane;
                            float ahead=Vector2.Dot(rel,dir),off=Mathf.Abs(rel.x*dir.y-rel.y*dir.x);
                            float reach=width*.5f*Mathf.Abs(Vector2.Dot(across,new Vector2(-dir.y,dir.x)))+.99f+clear;
                            if(Mathf.Abs(ahead)<1.5f&&off<reach)return true;
                        }
                    }
                }
            }
            return false;
        }
        bool ParkedClear(Vector2 p,Vector2 forward,List<ParkedSlot> made){
            if(DealerLot78.Reserved78(p))return false;
            if(data.boltwood?.Opening(p,3)==true)return false;
            var side=new Vector2(-forward.y,forward.x);
            // Asphalt under the whole body, off every building and bridge.
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j+=2){
                var c=p+forward*(i*2.4f)+side*(j*.95f);
                if(town.Paving(c)!=1||town.InBuilding(c)||town.KerbsideDriveway(c)||data.spans.At(c)!=null)return false;
            }
            if(town.Blocked(p,.9f))return false;
            foreach(var stop in lifeStops)if((stop.pole-p).sqrMagnitude<11*11)return false;
            if(Parking17Taken(p,made))return false;
            foreach(var fixedStop in data.stops)if((fixedStop.position-p).sqrMagnitude<13*13)return false;
            var cell=WorldData.Cell(p);
            var district=data.controls.Get(cell);
            if(district!=null){
                foreach(var button in district.buttons)if((button.pos-p).sqrMagnitude<10*10)return false;
                foreach(var bar in district.bars)if((bar.point-p).sqrMagnitude<11*11)return false;
            }
            // No lane, either way, within a car's width; no junction within 15 m.
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                if(!roadCells.TryGetValue(cell+new Vector2Int(i,j),out var list))continue;
                for(int n=0;n<list.Count;n++){
                    var road=data.roads[list[n].road];
                    int end=list[n].index;
                    Vector2 a=road.points[end-1],b=road.points[end],ab=b-a;
                    float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(.0001f,ab.sqrMagnitude));
                    var q=a+ab*t;
                    if((q-p).sqrMagnitude>16*16)continue;
                    foreach(var corner in new[]{a,b}){
                        int node=NodeAt(corner);
                        if(node>=0&&roadNodes[node].legs>=3&&(corner-p).sqrMagnitude<15*15)return false;
                    }
                    if(ab.sqrMagnitude<.25f)continue;
                    for(int step=-1;step<=1;step+=2){
                        if(data.controls.direction[road.id]==-step)continue;
                        int to=step>0?end:end-1;
                        for(int k=-1;k<=1;k++){
                            var near=p+forward*(k*2.3f);
                            float u=Mathf.Clamp(Vector2.Dot(near-a,ab)/ab.sqrMagnitude,.02f,.98f);
                            carProbe.road=road;carProbe.step=step;carProbe.to=to;carProbe.position=a+ab*u;
                            carProbe.offset=SideOffset(road);
                            var lane=TrafficLane(carProbe,a+ab*u,to,out var dir);
                            var rel=near-lane;
                            float ahead=Vector2.Dot(rel,dir),off=Mathf.Abs(rel.x*dir.y-rel.y*dir.x);
                            if(Mathf.Abs(ahead)<3&&off<2.25f)return false;
                        }
                    }
                }
            }
            return true;
        }
        // Fewer are left at night.
        float ParkedShare(){
            float h=Valley.Hour;
            return h<6||h>=23?.14f:h<8?.3f:h<9?.55f:h<19?.78f:h<21?.55f:.35f;
        }
        // Residential kerbs are the other way round from downtown: fullest at night.
        float Parking17Share(){
            float h=Valley.Hour;
            if(parking17Forced>=0)return parking17Forced;
            return h<6||h>=21?1:h<8?.85f:h<9?.72f:h<17?.62f:h<19?.78f:.9f;
        }
        const int Parking17Most=160;                // drawn and solid at once; the nearest
        readonly float[] parking17Far=new float[1024];
        void ParkedSubmit(){
            parkedNear.Clear();
            var centre=WorldData.Cell(player);
            float downtown=ParkedShare(),street=Parking17Share();
            bool fresh=Time.realtimeSinceStartup<parking17Fresh;
            for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++){
                var cell=centre+new Vector2Int(i,j);
                if(!parkedCells.TryGetValue(cell,out var list))continue;
                if(Solid18.New&&(parkedMaking==null||list!=parkedMade)&&town.KerbNeed316(cell)){
                    town.KerbStart316(cell,list.Count);
                    for(int n=0;n<list.Count;n++){
                        var ks=list[n];
                        if(ks.roadKey>0&&ks.roll>0&&!ks.bus30&&RareModel78(ks.type,ks.paint)<0)
                            town.KerbAdd316(ks.type,ks.paint,in ks.pose,ks.map);
                    }
                    town.KerbFinish316();
                }
                for(int n=0;n<list.Count;n++){
                    var s=list[n];
                    if(coop16On&&coop29Kerb.Contains(Coop16CarKey(s.map)))continue;
                    float far=(s.map-player).sqrMagnitude;
                    // popin21: in at 230 m, out at 260, both further on the better presets.
                    float cut=(s.parking17Drawn?260:230)*Neighborhood.gfx15Near;
                    if(far>cut*cut){if(s.parking17Drawn){s.parking17Drawn=false;list[n]=s;}continue;}
                    bool want=s.roll<=(s.parking17Street?street:downtown);
                    // Cars left by the player (roll 0) are simply there. The rest come and go unseen.
                    if(s.roll<=0){s.parking17Shown=s.parking17Known=true;}
                    else if(!s.parking17Known||want!=s.parking17Shown){
                        // Never put down inside the player's own car.
                        bool inside=walking?(s.map-parked).sqrMagnitude<5.5f*5.5f:far<5.5f*5.5f;
                        if(!(want&&inside)&&(fresh||far>60*60||!Valley.Visible(s.pose.GetColumn(3),5))){
                            s.parking17Shown=want;s.parking17Known=true;list[n]=s;
                        }
                    }
                    if(!s.parking17Known||!s.parking17Shown)continue;
                    if(!s.parking17Drawn){s.parking17Drawn=true;list[n]=s;}
                    parkedNear.Add(s);
                }
            }
            if(parkedNear.Count>Parking17Most){
                int count=Mathf.Min(parkedNear.Count,parking17Far.Length);
                for(int i=0;i<count;i++)parking17Far[i]=(parkedNear[i].map-player).sqrMagnitude;
                System.Array.Sort(parking17Far,0,count);
                float reach=parking17Far[Parking17Most-1];
                // In the order they were in: the solid world keeps its boxes by place in the list.
                int kept=0;
                for(int i=0;i<parkedNear.Count;i++)if((parkedNear[i].map-player).sqrMagnitude<=reach)parkedNear[kept++]=parkedNear[i];
                parkedNear.RemoveRange(kept,parkedNear.Count-kept);
            }
            if(!coop16On&&rareLot78>=0&&(rareSlot78.map-player).sqrMagnitude<260*260)parkedNear.Add(rareSlot78);
            if(coop16On)foreach(var slot in street13Left)if((slot.map-player).sqrMagnitude<260*260)parkedNear.Add(slot);
            town.KerbBegin316();
            foreach(var s in parkedNear){
                if(s.bus30)continue;
                byte flat=Knife20Flats(s.map,s.pose);
                if(s.roadKey>0&&s.roll>0&&flat==0&&RareModel78(s.type,s.paint)<0&&town.KerbMark316(s.map,s.type,s.paint))continue;
                town.passing.Add(new Neighborhood.PassingCar{type=s.type,paint=s.paint,pose=s.pose,cars128Id=s.cars128Id,parked=true,flat=flat,lift=s.roll<=0?Upgrades20Parked(in s):0});
            }
            town.KerbEnd316();
        }
        bool ParkedAt(Vector2 p,float margin){
            for(int i=0;i<parkedNear.Count;i++){
                var s=parkedNear[i];
                var d=p-s.map;
                if(d.sqrMagnitude>25)continue;
                if(Mathf.Abs(Vector2.Dot(d,s.forward))<s.length*.5f+margin&&Mathf.Abs(d.x*s.forward.y-d.y*s.forward.x)<s.width*.5f+margin)return true;
            }
            return false;
        }
        bool ParkedHitsCar(Vector2 centre,Vector2 forward,float length,float width){
            for(int i=0;i<parkedNear.Count;i++){
                var s=parkedNear[i];
                if(Overlap(centre,forward,length,width,s.map,s.forward,s.length,s.width))return true;
            }
            return false;
        }
    }
}
