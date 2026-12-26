using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // Cars left along the downtown kerbs. A space is kept only where the asphalt
    // is wide enough that no lane of any street runs through it.
    public sealed partial class Homecoming
    {
        struct ParkedSlot {
            public Vector2 map,forward;
            public int type,paint;
            public float roll,length,width;
            public Matrix4x4 pose;
        }
        readonly Dictionary<Vector2Int,List<ParkedSlot>> parkedCells=new Dictionary<Vector2Int,List<ParkedSlot>>();
        readonly List<ParkedSlot> parkedNear=new List<ParkedSlot>(128);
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
                if(!more){parkedMaking=null;parkedBuilt++;parkedSlots+=parkedMade.Count;}
                return;
            }
            if((parkedClock-=dt)>0)return;
            parkedClock=.2f;
            var centre=WorldData.Cell(player);
            for(int ring=0;ring<=2;ring++)for(int i=-ring;i<=ring;i++)for(int j=-ring;j<=ring;j++){
                if(Mathf.Max(Mathf.Abs(i),Mathf.Abs(j))!=ring)continue;
                var key=centre+new Vector2Int(i,j);
                if(parkedCells.ContainsKey(key)||!town.Resident(key)||!Downtown(WorldData.Origin(key)+Vector2.one*72))continue;
                parkedCells[key]=parkedMade=new List<ParkedSlot>();
                parkedMaking=ParkedBuild(key,parkedMade);
                return;
            }
        }
        void ParkedFill(){
            for(int i=0;i<25;i++){
                if(parkedMaking==null){parkedClock=0;ParkedStep(0);}
                if(parkedMaking==null)continue;
                while(parkedMaking.MoveNext()){}
                parkedMaking=null;parkedBuilt++;parkedSlots+=parkedMade.Count;
            }
        }
        System.Collections.IEnumerator parkedMaking;
        List<ParkedSlot> parkedMade;
        System.Collections.IEnumerator ParkedBuild(Vector2Int key,List<ParkedSlot> made){
            var tile=town.Tile(WorldData.Origin(key)+Vector2.one*72);
            if(tile==null)yield break;
            if(lifeStops.Count==0)town.LifeStopList(lifeStops);
            foreach(int id in tile.roadIds){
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
                        if(WorldData.Cell(centre)!=key||!Downtown(centre))continue;
                        float width=Mathf.Lerp(wa,wb,at/length);
                        for(int side=-1;side<=1;side+=2){
                            int hx=Mathf.RoundToInt(centre.x*2),hy=Mathf.RoundToInt(centre.y*2)+side*7919;
                            float roll=Valley.Hash01(hx,hy,1);
                            if(roll>.78f)continue;
                            yield return null;
                            var forward=only!=0?along*only:side>0?along:-along;
                            // Widest first: as near the kerb as the asphalt allows.
                            for(float inset=1.05f;inset<=2.05f;inset+=.25f){
                                float shift=(Valley.Hash01(hx,hy,2)-.5f)*.7f;
                                var p=centre+along*shift+across*(side*(width+1.2f-inset-1.2f));
                                if(!ParkedClear(p,forward,made))continue;
                                var slot=new ParkedSlot{map=p,forward=forward,roll=roll,type=Cars18.PickParked(Valley.HashInt(hx*31+hy,1000)),paint=Valley.HashInt(hx+hy*17+3,12)};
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
        }
        bool ParkedClear(Vector2 p,Vector2 forward,List<ParkedSlot> made){
            var side=new Vector2(-forward.y,forward.x);
            // Asphalt under the whole body, off every building and bridge.
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j+=2){
                var c=p+forward*(i*2.4f)+side*(j*.95f);
                if(town.Paving(c)!=1||town.InBuilding(c)||town.KerbsideDriveway(c)||data.spans.At(c)!=null)return false;
            }
            if(town.Blocked(p,.9f))return false;
            foreach(var stop in lifeStops)if((stop.pole-p).sqrMagnitude<11*11)return false;
            foreach(var other in made)if((other.map-p).sqrMagnitude<5.6f*5.6f)return false;
            foreach(var list in parkedCells.Values)foreach(var other in list)if((other.map-p).sqrMagnitude<5.6f*5.6f)return false;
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
                            carProbe.joinTarget=-1;carProbe.offset=SideOffset(road);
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
        void ParkedSubmit(){
            parkedNear.Clear();
            var centre=WorldData.Cell(player);
            float share=ParkedShare();
            for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++){
                if(!parkedCells.TryGetValue(centre+new Vector2Int(i,j),out var list))continue;
                for(int n=0;n<list.Count;n++){
                    var s=list[n];
                    if(s.roll>share||(s.map-player).sqrMagnitude>230*230)continue;
                    // Never on top of the player's own car, or the player.
                    if((s.map-parked).sqrMagnitude<5.5f*5.5f&&walking||!walking&&(s.map-player).sqrMagnitude<3*3)continue;
                    parkedNear.Add(s);
                    town.passing.Add(new Neighborhood.PassingCar{type=s.type,paint=s.paint,pose=s.pose,parked=true});
                }
            }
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
        int LifeParkedHits(Valley.Car car)=>ParkedHitsCar(car.map,new Vector2(car.forward.x,-car.forward.z),car.length,car.width)?1:0;
    }
}
