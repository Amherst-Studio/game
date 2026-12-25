using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Debug=UnityEngine.Debug;
using Object=UnityEngine.Object;

// Stunts anywhere the car is driven, and twelve named jumps on open corridors.
namespace Amherst
{
    public sealed partial class Side15Host
    {
        const int Side15JumpCount=12;
        static readonly string[] Side15JumpFallback={
            "Orchard crest","Mill rise","Campus lip","River brow","East bank","South pitch",
            "Quarry lip","North saddle","Pond shoulder","College hump","Ridge step","Home rise"
        };
        static readonly Vector2 Side15Downtown=new Vector2(-385,1540);
        const float Side15JumpRun=80f,Side15JumpLand=50f,Side15JumpWide=5f,Side15JumpStep=2f;
        const float Side15JumpBudgetMs=.85f;

        readonly Vector2[] side15JumpAt=new Vector2[Side15JumpCount];
        readonly string[] side15JumpName=new string[Side15JumpCount];
        readonly float[] side15JumpHead=new float[Side15JumpCount];
        readonly bool[] side15JumpRamp=new bool[Side15JumpCount];
        readonly GameObject[] side15RampGo=new GameObject[Side15JumpCount];
        bool side15JumpsReady;
        internal bool Side15JumpsReady=>side15JumpsReady;
        int side15Air,side15Drift,side15Near,side15Two,side15Top,side15ComboCash,side15ComboMul=1;
        float side15AirTime,side15DriftTime,side15TwoTime,side15TopHold,side15ComboLeft,side15LineLeft,side15NearCool;
        float side15BestSpeed,side15PayClock,side15Ride=.48f,side15JumpAir;
        string side15Line="",side15LineDraw="";
        int side15LineCash=-1,side15LineMul=-1,side15JumpLive=-1,side15JumpSettle;
        bool side15WasAir,side15JumpFlying;
        int side15NearSeen;

        int side15JumpPhase,side15JumpRoad,side15JumpSeg,side15JumpCandAt,side15JumpFilled;
        float side15JumpWalk;
        readonly List<Side15JumpCand> side15JumpCands=new List<Side15JumpCand>(96);
        readonly Dictionary<Vector2Int,List<int>> side15RoadGrid=new Dictionary<Vector2Int,List<int>>();
        readonly Dictionary<Vector2Int,WorldData.Tile> side15JumpTiles=new Dictionary<Vector2Int,WorldData.Tile>();
        readonly List<Vector2> side15JumpPoles=new List<Vector2>(4096);
        readonly Dictionary<Vector2Int,List<int>> side15PoleGrid=new Dictionary<Vector2Int,List<int>>();
        int side15JumpSample;
        bool side15JumpNeedTile;
        int side15JumpSalt=1;
        bool side15JumpTownPass=true;
        readonly List<Matrix4x4> side15PoleScratch=new List<Matrix4x4>(64);
        FabricData side15JumpFabric;
        Lots10 side15JumpLots;
        bool side15JumpGear;
        int side15JumpGearStep;
        readonly Stopwatch side15JumpClock=new Stopwatch();
        readonly Solid8Shape[] side15SolidScratch=new Solid8Shape[48];

        struct Side15JumpCand
        {
            public Vector2 lip,dir;
            public float head,score;
            public string name;
            public bool downtown,open;
        }

        void Side15StuntsStart(Homecoming game){
            Side15JumpSearchBegin(game);
            side15BestSpeed=0;
        }

        void Side15JumpSearchBegin(Homecoming game){
            side15JumpsReady=false;side15JumpPhase=0;side15JumpRoad=0;side15JumpSeg=1;side15JumpWalk=0;
            side15JumpCandAt=0;side15JumpFilled=0;side15JumpGear=false;side15JumpGearStep=0;
            side15JumpCands.Clear();side15RoadGrid.Clear();side15JumpTiles.Clear();side15JumpPoles.Clear();side15PoleGrid.Clear();
            side15JumpSample=0;side15JumpNeedTile=false;side15JumpSalt=1;side15JumpTownPass=true;
            for(int i=0;i<Side15JumpCount;i++){
                side15JumpName[i]=Side15JumpFallback[i];side15JumpAt[i]=Vector2.zero;
                side15JumpHead[i]=0;side15JumpRamp[i]=true;
            }
            if(game==null||game.TownData==null||game.TownData.roads==null){
                Side15JumpFinish(game);return;
            }
        }

        void Side15JumpSearchTick(Homecoming game){
            if(side15JumpsReady)return;
            side15JumpClock.Restart();
            var data=game!=null?game.TownData:null;
            if(data==null||data.roads==null){Side15JumpFinish(game);return;}
            if(!Side15RampLandsClean()){Side15JumpFinish(game);return;}
            while(side15JumpClock.Elapsed.TotalMilliseconds<Side15JumpBudgetMs){
                if(side15JumpPhase==0){if(!Side15JumpLoadGear())break;side15JumpPhase=1;continue;}
                if(side15JumpPhase==1){if(!Side15JumpIndexRoads(data))break;side15JumpPhase=2;continue;}
                if(side15JumpPhase==2){if(!Side15JumpScan(game,data))break;side15JumpPhase=3;side15JumpCandAt=0;continue;}
                if(side15JumpPhase==3){if(!Side15JumpSift(game,data))break;side15JumpPhase=4;continue;}
                if(side15JumpPhase==4){if(!Side15JumpFillRest(game,data))break;Side15JumpFinish(game);return;}
                Side15JumpFinish(game);return;
            }
        }

        bool Side15JumpOverBudget()=>side15JumpClock.Elapsed.TotalMilliseconds>=Side15JumpBudgetMs;

        bool Side15JumpLoadGear(){
            if(side15JumpGear)return true;
            if(side15JumpGearStep==0){
                try{
                    string fabric=Path.Combine(Application.streamingAssetsPath,"Amherst","fabric.bin");
                    if(File.Exists(fabric)&&!Valley.Off("fabric"))side15JumpFabric=new FabricData(fabric);
                }catch(System.Exception e){Debug.LogWarning("AMHERST sidejobs fabric "+e.Message);}
                side15JumpGearStep=1;
                if(Side15JumpOverBudget())return false;
            }
            if(side15JumpGearStep==1){
                try{side15JumpLots=Lots10.Load();}catch(System.Exception){side15JumpLots=null;}
                side15JumpGearStep=2;
                if(Side15JumpOverBudget())return false;
            }
            Side15JumpLoadPoles();
            side15JumpGear=true;
            return !Side15JumpOverBudget();
        }

        void Side15JumpLoadPoles(){
            var file=Resources.Load<TextAsset>("Wayside");
            if(file==null)return;
            try{
                using(var r=new BinaryReader(new MemoryStream(file.bytes))){
                    if(r.ReadUInt32()!=0x31594157||r.ReadInt32()!=10)return;
                    for(int i=0;i<10;i++){
                        int n=r.ReadInt32();
                        if(n<=0)return;
                        r.BaseStream.Position+=n;
                    }
                    int size=r.ReadInt32();
                    var raw=r.ReadBytes(checked((int)(r.BaseStream.Length-r.BaseStream.Position)));
                    int at=0;
                    for(int i=0;i<size&&at+8<=raw.Length;i++){
                        int n=System.BitConverter.ToUInt16(raw,at+4);
                        at+=8;
                        for(int k=0;k<n&&at+16<=raw.Length;k++,at+=16)
                            side15JumpPoles.Add(new Vector2(System.BitConverter.ToSingle(raw,at),System.BitConverter.ToSingle(raw,at+4)));
                        int w=System.BitConverter.ToUInt16(raw,at-8+6);
                        at+=w*24;
                    }
                }
            }catch(System.Exception){}
            for(int i=0;i<side15JumpPoles.Count;i++){
                var key=WorldData.Cell(side15JumpPoles[i]);
                if(!side15PoleGrid.TryGetValue(key,out var list))side15PoleGrid[key]=list=new List<int>(8);
                list.Add(i);
            }
        }

        bool Side15JumpIndexRoads(WorldData data){
            for(;side15JumpRoad<data.roads.Length;side15JumpRoad++){
                var road=data.roads[side15JumpRoad];
                if(road==null||road.points==null||road.type<1)continue;
                for(int i=1;i<road.points.Length;i++){
                    var a=road.points[i-1];var b=road.points[i];
                    var lo=WorldData.Cell(Vector2.Min(a,b)-Vector2.one*8);
                    var hi=WorldData.Cell(Vector2.Max(a,b)+Vector2.one*8);
                    int pack=side15JumpRoad*4096+i;
                    for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++){
                        var key=new Vector2Int(x,y);
                        if(!side15RoadGrid.TryGetValue(key,out var list))side15RoadGrid[key]=list=new List<int>(8);
                        list.Add(pack);
                    }
                }
                if(Side15JumpOverBudget()){side15JumpRoad++;return false;}
            }
            side15JumpRoad=0;side15JumpSeg=1;side15JumpWalk=0;
            return true;
        }

        bool Side15JumpScan(Homecoming game,WorldData data){
            float[] offsets={14f,22f,32f,44f};
            for(;side15JumpRoad<data.roads.Length;side15JumpRoad++){
                var road=data.roads[side15JumpRoad];
                if(road==null||road.points==null||road.points.Length<2||road.type<1){side15JumpSeg=1;side15JumpWalk=0;continue;}
                for(;side15JumpSeg<road.points.Length;side15JumpSeg++){
                    var a=road.points[side15JumpSeg-1];var b=road.points[side15JumpSeg];
                    float len=Vector2.Distance(a,b);
                    if(len<1f)continue;
                    var along=(b-a)/len;
                    var side=new Vector2(-along.y,along.x);
                    for(;side15JumpWalk<len;side15JumpWalk+=28f){
                        var mid=a+along*side15JumpWalk;
                        for(int s=-1;s<=1;s+=2){
                            for(int o=0;o<offsets.Length;o++){
                                var centre=mid+side*(s*offsets[o]);
                                Side15JumpOffer(game,data,centre,along,road.name,true);
                                Side15JumpOffer(game,data,centre,-along,road.name,true);
                                if(Side15JumpOverBudget()){side15JumpWalk+=28f;return false;}
                            }
                            var into=mid+side*(s*12f);
                            Side15JumpOffer(game,data,into+side*s*Side15JumpRun,side*s,road.name,false);
                            if(Side15JumpOverBudget()){side15JumpWalk+=28f;return false;}
                        }
                    }
                    side15JumpWalk=0;
                }
                side15JumpSeg=1;
            }
            side15JumpCands.Sort((p,q)=>q.score.CompareTo(p.score));
            return true;
        }

        void Side15JumpOffer(Homecoming game,WorldData data,Vector2 runStart,Vector2 dir,string roadName,bool parallel){
            if(dir.sqrMagnitude<1e-6f)return;
            dir.Normalize();
            var lip=runStart+dir*(Side15JumpRun+Side15RampLen);
            if(!Side15JumpCheap(data,lip,dir))return;
            float score=Side15JumpScore(data,lip,dir,parallel);
            if(side15JumpCands.Count>=96){
                int worst=0;for(int i=1;i<side15JumpCands.Count;i++)if(side15JumpCands[i].score<side15JumpCands[worst].score)worst=i;
                if(score<=side15JumpCands[worst].score)return;
                side15JumpCands.RemoveAt(worst);
            }
            string tag=string.IsNullOrEmpty(roadName)?"Field":roadName;
            side15JumpCands.Add(new Side15JumpCand{
                lip=lip,dir=dir,head=WorldData.Heading(dir),score=score,
                name=tag+(parallel?" field":" lot"),
                downtown=(lip-Side15Downtown).sqrMagnitude<2500*2500,
                open=!parallel
            });
        }

        bool Side15JumpCheap(WorldData data,Vector2 lip,Vector2 dir){
            var start=lip-dir*(Side15JumpRun+Side15RampLen);
            float hMin=float.PositiveInfinity,hMax=float.NegativeInfinity,prev=data.Height(start);
            bool nearRoad=false;
            int steps=Mathf.CeilToInt((Side15JumpRun+Side15RampLen+Side15JumpLand)/Side15JumpStep);
            for(int i=0;i<=steps;i++){
                float s=Mathf.Min(i*Side15JumpStep,Side15JumpRun+Side15RampLen+Side15JumpLand);
                var p=start+dir*s;
                float h=data.Height(p);
                hMin=Mathf.Min(hMin,h);hMax=Mathf.Max(hMax,h);
                if(s<=Side15JumpRun&&h>prev+.06f)return false;
                prev=h;
                if(data.lakes!=null&&data.lakes.Distance(p)>-.2f)return false;
                if(!Side15RoadGap(data,p,out float gap,out float width,out _))return false;
                if(gap<6f||gap<width+.8f)return false;
                if(gap<=60f)nearRoad=true;
            }
            if(hMax-hMin>=1.5f||!nearRoad)return false;
            return true;
        }

        float Side15JumpScore(WorldData data,Vector2 lip,Vector2 dir,bool parallel){
            float score=parallel?2f:1.2f;
            if(lip.x<-1600f)score+=2.4f;
            if((lip-Side15Downtown).sqrMagnitude<2500*2500)score+=1.6f;
            var start=lip-dir*(Side15JumpRun+Side15RampLen);
            float h0=data.Height(start),h1=data.Height(lip+dir*Side15JumpLand);
            score+=Mathf.Clamp(1.5f-Mathf.Abs(h1-h0),0,1.5f);
            if(Side15RoadGap(data,lip,out float gap,out _,out _))score+=Mathf.Clamp01((40f-Mathf.Abs(gap-22f))/40f);
            return score;
        }

        bool Side15RoadGap(WorldData data,Vector2 p,out float gap,out float width,out string name){
            gap=float.PositiveInfinity;width=3;name="";
            var cell=WorldData.Cell(p);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                if(!side15RoadGrid.TryGetValue(cell+new Vector2Int(x,y),out var list))continue;
                for(int i=0;i<list.Count;i++){
                    int pack=list[i],id=pack/4096,seg=pack%4096;
                    if((uint)id>=(uint)data.roads.Length)continue;
                    var road=data.roads[id];
                    if(road?.points==null||seg<1||seg>=road.points.Length)continue;
                    var a=road.points[seg-1];var b=road.points[seg];
                    var ab=b-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(ab.sqrMagnitude,.001f));
                    float d=Vector2.Distance(p,a+ab*t);
                    if(d>=gap)continue;
                    gap=d;name=road.name??"";
                    width=road.widths!=null&&seg<road.widths.Length?.5f*Mathf.Lerp(road.widths[seg-1],road.widths[seg],t):WorldData.HalfWidths[Mathf.Clamp(road.type,0,4)];
                }
            }
            return gap<1e6f;
        }

        bool Side15JumpSift(Homecoming game,WorldData data){
            for(;side15JumpCandAt<side15JumpCands.Count&&side15JumpFilled<Side15JumpCount;){
                var c=side15JumpCands[side15JumpCandAt];
                if(side15JumpSample==0){
                    if(!Side15JumpFarEnough(c.lip)){side15JumpCandAt++;continue;}
                    if(side15JumpTownPass&&Side15JumpDowntownCount()<4&&!c.downtown){side15JumpCandAt++;continue;}
                }
                int free=Side15JumpCorridorFree(game,data,c.lip,c.dir);
                if(free<0)return false;
                if(free==0){side15JumpCandAt++;side15JumpSample=0;continue;}
                int slot=side15JumpFilled++;
                side15JumpAt[slot]=c.lip;side15JumpHead[slot]=c.head;side15JumpRamp[slot]=true;
                side15JumpName[slot]=string.IsNullOrEmpty(c.name)?Side15JumpFallback[slot]:c.name;
                side15JumpCandAt++;side15JumpSample=0;
                if(Side15JumpOverBudget())return side15JumpFilled>=Side15JumpCount;
            }
            side15JumpSample=0;
            if(side15JumpTownPass&&side15JumpFilled<Side15JumpCount){
                side15JumpTownPass=false;side15JumpCandAt=0;return false;
            }
            return true;
        }

        int Side15JumpDowntownCount(){
            int n=0;for(int i=0;i<side15JumpFilled;i++)if((side15JumpAt[i]-Side15Downtown).sqrMagnitude<2500*2500)n++;
            return n;
        }

        bool Side15JumpFarEnough(Vector2 lip){
            for(int i=0;i<side15JumpFilled;i++)if((side15JumpAt[i]-lip).sqrMagnitude<350*350)return false;
            return true;
        }

        // 1 free, 0 blocked, -1 pause for the next frame.
        int Side15JumpCorridorFree(Homecoming game,WorldData data,Vector2 lip,Vector2 dir){
            var start=lip-dir*(Side15JumpRun+Side15RampLen);
            var lat=new Vector2(-dir.y,dir.x);
            float[] lanes={-1.67f,0,1.67f};
            int steps=Mathf.CeilToInt((Side15JumpRun+Side15RampLen+Side15JumpLand)/Side15JumpStep);
            for(int i=side15JumpSample;i<=steps;i++){
                float s=Mathf.Min(i*Side15JumpStep,Side15JumpRun+Side15RampLen+Side15JumpLand);
                var mid=start+dir*s;
                for(int L=0;L<3;L++){
                    var p=mid+lat*lanes[L];
                    side15JumpNeedTile=false;
                    if(Side15JumpBusy(game,data,p))return side15JumpNeedTile?-1:0;
                }
                side15JumpSample=i+1;
                if(Side15JumpOverBudget()&&i<steps)return -1;
            }
            side15JumpSample=0;
            return 1;
        }

        bool Side15JumpBusy(Homecoming game,WorldData data,Vector2 p){
            if(p.x<-10245||p.y<-8390||p.x>20995||p.y>13095)return true;
            if(data.lakes!=null&&data.lakes.Distance(p)>-.35f)return true;
            if(side15JumpFabric!=null&&side15JumpFabric.Covers(p))return true;
            if(Side15JumpPoleNear(p,1.3f))return true;
            if(Side15JumpLotNear(p))return true;
            var town=game!=null?game.TownView:null;
            if(town!=null&&town.Tile(p)!=null){
                if(town.Blocked(p,1.05f)||town.InBuilding(p))return true;
                if(!game.Side15MissionFree(p))return true;
                if(town.KerbsideTrunk(p,1.6f)||town.Crash8Water(p,1f))return true;
                if(game.Side15ParkedNear(p)||game.Side15BridgeRail(p))return true;
                if(game.Side15Solid!=null){
                    int n=game.Side15Solid.Query(p,1.4f,side15SolidScratch);
                    for(int i=0;i<n;i++){
                        var sh=side15SolidScratch[i];
                        if(sh==null||sh.dead)continue;
                        if(sh.Distance(p,out _) < 1.05f)return true;
                    }
                }
                var tile=town.Tile(p);
                if(tile!=null&&Side15JumpPixelBusy(tile,p))return true;
                return false;
            }
            var page=Side15JumpTile(data,p);
            if(page==null){side15JumpNeedTile=true;return true;}
            if(Side15JumpPixelBusy(page,p))return true;
            if(page.houses!=null)foreach(var h in page.houses)if(h.Contains(p,1.05f))return true;
            if(page.instances!=null){
                foreach(var entry in page.instances){
                    int id=(int)entry[0];
                    var q=new Vector2((float)entry[1],(float)entry[3]);
                    if(id>=6&&id<24&&(q-p).sqrMagnitude<1.8f*1.8f)return true;
                    if(id>=44&&id<50&&(q-p).sqrMagnitude<3.2f*3.2f)return true;
                }
            }
            return false;
        }

        bool Side15JumpPixelBusy(WorldData.Tile tile,Vector2 p){
            if(tile?.pixels==null)return false;
            Color32 c=tile.At(p);
            if(c.b>c.r*1.7f)return true;
            return false;
        }

        WorldData.Tile Side15JumpTile(WorldData data,Vector2 p){
            var cell=WorldData.Cell(p);
            if(side15JumpTiles.TryGetValue(cell,out var hit))return hit;
            if(Side15JumpOverBudget()){side15JumpNeedTile=true;return null;}
            try{hit=data.Read(cell);}catch(System.Exception){hit=null;}
            if(side15JumpTiles.Count>64){
                Vector2Int drop=default;bool any=false;
                foreach(var kv in side15JumpTiles){drop=kv.Key;any=true;break;}
                if(any)side15JumpTiles.Remove(drop);
            }
            side15JumpTiles[cell]=hit;
            return hit;
        }

        bool Side15JumpPoleNear(Vector2 p,float reach){
            float r2=reach*reach;
            var cell=WorldData.Cell(p);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                if(!side15PoleGrid.TryGetValue(cell+new Vector2Int(x,y),out var ids))continue;
                for(int i=0;i<ids.Count;i++)if((side15JumpPoles[ids[i]]-p).sqrMagnitude<r2)return true;
            }
            var town=side15Game!=null?side15Game.TownView:null;
            if(town==null)return false;
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                side15PoleScratch.Clear();
                town.PolePoses(cell+new Vector2Int(x,y),side15PoleScratch);
                for(int i=0;i<side15PoleScratch.Count;i++){
                    var m=side15PoleScratch[i];
                    var q=new Vector2(m.m03,-m.m23);
                    if((q-p).sqrMagnitude<r2)return true;
                }
            }
            return false;
        }

        bool Side15JumpLotNear(Vector2 p){
            if(side15JumpLots==null)return false;
            var key=Lots10.At(p);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                if(!side15JumpLots.tiles.TryGetValue(key+new Vector2Int(x,y),out var list))continue;
                for(int i=0;i<list.Count;i++){
                    var r=side15JumpLots.records[list[i]];
                    float reach=r.kind==Lots10.Kind.Car?2.6f:r.kind==Lots10.Kind.Pole||r.kind==Lots10.Kind.Tree||r.kind==Lots10.Kind.Corral?1.3f:0;
                    if(reach>0&&(r.p-p).sqrMagnitude<reach*reach)return true;
                }
            }
            return false;
        }

        // Handling.cs: mass 1490, four springs 41800 N/m, travel 0.31 m, recover if up.y < .31.
        static bool Side15RampLandsClean(){
            float lip=Side15RampLipSlope();
            if(lip<=.04f||lip>18f*Mathf.Deg2Rad)return false;
            const float mass=1490f,spring=41800f,travel=.31f,g=9.81f;
            for(int n=0;n<2;n++){
                float speed=n==0?20.1f:26.82f;
                float vy=speed*Mathf.Sin(lip),vx=speed*Mathf.Cos(lip);
                float air=2f*vy/g,range=vx*air;
                if(range>Side15JumpLand-2f)return false;
                float energy=.5f*mass*vy*vy;
                float absorb=.5f*(spring*4f)*travel*travel;
                float left=Mathf.Max(0,energy-absorb);
                float bounce=Mathf.Sqrt(2f*left/mass);
                if(lip+bounce*.04f>50f*Mathf.Deg2Rad)return false;
                if(vy>8.2f)return false;
            }
            return Mathf.Cos(lip)>.31f;
        }

        bool Side15JumpFillRest(Homecoming game,WorldData data){
            while(side15JumpFilled<Side15JumpCount&&data!=null&&data.roads!=null&&side15JumpSalt<400){
                int r=Valley.HashInt(side15JumpSalt*17,data.roads.Length);side15JumpSalt++;
                var road=data.roads[r];
                if(road==null||road.points==null||road.points.Length<2||road.type<1)continue;
                int mid=road.points.Length/2;
                var a=road.points[Mathf.Max(0,mid-1)];var b=road.points[Mathf.Min(road.points.Length-1,mid+1)];
                var dir=b-a;if(dir.sqrMagnitude<1e-4f)continue;dir.Normalize();
                var side=new Vector2(-dir.y,dir.x);
                var lip=road.points[mid]+side*24f+dir*(Side15JumpRun+Side15RampLen);
                if(!Side15JumpCheap(data,lip,dir)||!Side15JumpFarEnough(lip))continue;
                int free=game!=null?Side15JumpCorridorFree(game,data,lip,dir):0;
                if(free<0){side15JumpSalt--;return false;}
                if(free==0){side15JumpSample=0;continue;}
                int slot=side15JumpFilled++;
                side15JumpAt[slot]=lip;side15JumpHead[slot]=WorldData.Heading(dir);
                side15JumpName[slot]=(string.IsNullOrEmpty(road.name)?"Lane":road.name)+" jump";
                side15JumpRamp[slot]=true;
                if(Side15JumpOverBudget())return side15JumpFilled>=Side15JumpCount;
            }
            return true;
        }

        void Side15JumpFinish(Homecoming game){
            while(side15JumpFilled<Side15JumpCount){
                int i=side15JumpFilled;
                side15JumpAt[i]=Side15Downtown+new Vector2((i-6)*400f,800f+i*40f);
                side15JumpHead[i]=0;side15JumpName[i]=Side15JumpFallback[i];side15JumpRamp[i]=true;
                side15JumpFilled++;
            }
            Side15PlaceRamps(game);
            side15JumpTiles.Clear();
            side15JumpsReady=true;
        }

        void Side15PlaceRamps(Homecoming game){
            Side15DropRamps();
            var data=game!=null?game.TownData:null;
            if(data==null||side15Ramp==null)return;
            for(int i=0;i<Side15JumpCount;i++){
                if(!side15JumpRamp[i])continue;
                var dir=WorldData.Direction(side15JumpHead[i]);
                var centre=side15JumpAt[i]-dir*(Side15RampLen*.5f);
                var rot=Quaternion.LookRotation(new Vector3(dir.x,0,-dir.y),Vector3.up);
                var go=new GameObject("side15 ramp "+i);
                go.transform.SetPositionAndRotation(data.World(centre,.01f),rot);
                var hit=go.AddComponent<MeshCollider>();
                hit.sharedMesh=side15Ramp;
                side15RampGo[i]=go;
            }
        }

        void Side15DropRamps(){
            for(int i=0;i<side15RampGo.Length;i++){
                if(side15RampGo[i]!=null){Object.Destroy(side15RampGo[i]);side15RampGo[i]=null;}
            }
        }

        void Side15DrawRamps(){
            if(!side15JumpsReady||side15Game==null||side15Game.TownData==null)return;
            var data=side15Game.TownData;
            var wood=side15Wood!=null?side15Wood:side15Body;
            var board=side15Paint[2]!=null?side15Paint[2]:wood;
            for(int i=0;i<Side15JumpCount;i++){
                if(!side15JumpRamp[i]||side15Ramp==null||wood==null)continue;
                var dir=WorldData.Direction(side15JumpHead[i]);
                var lat=new Vector2(-dir.y,dir.x);
                var centre=side15JumpAt[i]-dir*(Side15RampLen*.5f);
                if((Valley.PlayerMap-centre).sqrMagnitude>220*220)continue;
                var rot=Quaternion.LookRotation(new Vector3(dir.x,0,-dir.y),Vector3.up);
                Side15Put(side15Ramp,wood,Matrix4x4.TRS(data.World(centre,.01f),rot,Vector3.one));
                if(side15Arrow!=null){
                    var post=centre+lat*(Side15RampWide*.5f+1.1f);
                    Side15Put(side15Arrow,board,Matrix4x4.TRS(data.World(post,0),rot,Vector3.one));
                }
            }
        }

        void Side15StuntsTick(Homecoming game,float dt){
            if(dt<=0){Side15LineFade(dt);return;}
            if(game.Side15Walking||!Valley.Motoring){
                if(side15ComboCash>0)Side15StuntBank(game);
                side15WasAir=false;side15JumpFlying=false;side15JumpLive=-1;side15JumpAir=0;
                Side15LineFade(Valley.RealDt);return;
            }
            if(Side15HitHard(game)){Side15StuntBreak(true);Side15LineFade(dt);return;}

            int grounded=0,left=0,right=0;
            for(int i=0;i<4;i++){
                if(!Valley.WheelGrounded[i])continue;
                grounded++;
                if(i==1||i==3)left++;else right++;
            }
            float speed=Mathf.Abs(game.Side15Speed);
            bool air=Side15Airborne(game,grounded,speed);
            side15PayClock-=dt;
            bool pay=side15PayClock<=0;
            if(pay)side15PayClock=.2f;
            if(air){
                side15AirTime+=dt;
                if(side15AirTime>.28f&&pay)Side15StuntAdd(ref side15Air,"Air",Mathf.RoundToInt(side15AirTime*40));
            }else{
                if(side15WasAir&&side15AirTime>.35f)Side15StuntNote("Air  "+side15AirTime.ToString("0.0")+" s");
                side15AirTime=0;
            }
            Side15JumpCheck(game,air,speed);
            side15WasAir=air;

            float slip=Side15Slip(game);
            if(!air&&speed>9&&Mathf.Abs(slip)>14){
                side15DriftTime+=dt;
                if(side15DriftTime>.35f&&pay)Side15StuntAdd(ref side15Drift,"Drift",Mathf.RoundToInt(Mathf.Abs(slip)*side15DriftTime));
            }else{
                if(side15DriftTime>.5f)Side15StuntNote("Drift  "+Mathf.RoundToInt(Mathf.Abs(slip))+" deg");
                side15DriftTime=0;
            }

            bool two=(left==2&&right==0)||(right==2&&left==0);
            if(two&&speed>7){
                side15TwoTime+=dt;
                if(side15TwoTime>.3f&&pay)Side15StuntAdd(ref side15Two,"Two wheels",Mathf.RoundToInt(side15TwoTime*30));
            }else side15TwoTime=0;

            if(speed>side15BestSpeed+0.4f&&speed>28){
                side15BestSpeed=speed;
                side15TopHold+=dt;
                if(side15TopHold>.4f){Side15StuntAdd(ref side15Top,"Top speed",Mathf.RoundToInt(speed*2.237f));side15TopHold=0;}
            }else side15TopHold=0;

            side15NearCool-=dt;
            if(side15NearCool<=0&&speed>8)Side15NearMiss(game,speed);

            if(side15ComboCash>0){
                side15ComboLeft-=dt;
                if(side15ComboLeft<=0)Side15StuntBank(game);
            }
            Side15LineFade(dt);
        }

        static float Side15Slip(Homecoming game){
            var v=Valley.PlayerVel;
            var f=Valley.PlayerForward;
            float forward=v.x*f.x+v.z*f.z;
            float side=v.x*f.z-v.z*f.x;
            if(forward<3)return 0;
            return Mathf.Atan2(side,forward)*Mathf.Rad2Deg;
        }

        void Side15NearMiss(Homecoming game,float speed){
            var me=game.Side15Player;
            var fwd=WorldData.Direction(game.Side15Heading);
            int count=Valley.CarCount;
            for(int i=0;i<count;i++){
                var c=Valley.Cars[i];
                var d=c.map-me;
                float dist=d.magnitude;
                if(dist<1.7f||dist>3.4f)continue;
                if(Mathf.Abs(Vector2.Dot(d,fwd))>4.5f)continue;
                if(c.speed<2&&speed<12)continue;
                side15NearSeen++;
                side15NearCool=.8f;
                Side15StuntAdd(ref side15Near,"Near miss",25);
                Side15StuntNote("Near miss");
                return;
            }
            // Race rivals count too.
            if(side15RaceOn){
                for(int i=0;i<Side15RivalCount;i++){
                    float dist=(side15Rival[i].map-me).magnitude;
                    if(dist>1.8f&&dist<3.3f){
                        side15NearCool=.8f;
                        Side15StuntAdd(ref side15Near,"Near miss",25);
                        Side15StuntNote("Near miss");
                        return;
                    }
                }
            }
        }

        void Side15StuntAdd(ref int bucket,string name,int points){
            if(points<=0)return;
            int add=Mathf.Max(1,points/8);
            bucket=points;
            side15ComboCash+=add;
            side15ComboMul=Mathf.Min(8,1+side15ComboCash/40);
            side15ComboLeft=2.4f;
            if(side15ComboCash>side15BestCombo)side15BestCombo=side15ComboCash;
            Side15StuntNote(name);
        }

        void Side15StuntNote(string text){
            side15Line=text;
            side15LineLeft=1.6f;
            side15LineCash=-1;
        }

        void Side15StuntBank(Homecoming game){
            if(side15ComboCash<=0){side15ComboMul=1;return;}
            int pay=side15ComboCash*side15ComboMul;
            Side15Pay(game,pay,"stunt");
            side15StuntPays++;
            game.Side15Tell("Stunt  $"+pay+"   x"+side15ComboMul);
            side15ComboCash=0;side15ComboMul=1;side15ComboLeft=0;
            side15Air=side15Drift=side15Near=side15Two=side15Top=0;
        }

        void Side15StuntBreak(bool crash){
            if(crash&&side15ComboCash>0&&side15Game!=null)side15Game.Side15Tell("Combo lost");
            side15ComboCash=0;side15ComboMul=1;side15ComboLeft=0;
            side15AirTime=side15DriftTime=side15TwoTime=0;
            side15Air=side15Drift=side15Near=side15Two=side15Top=0;
            side15JumpFlying=false;side15JumpLive=-1;side15JumpAir=0;side15JumpSettle=0;
        }

        bool Side15Airborne(Homecoming game,int grounded,float speed){
            if(speed<=6)return false;
            var data=game.TownData;
            float road=data!=null?data.Height(game.Side15Player):Valley.CarPos.y;
            float lift=Valley.CarPos.y-road;
            if(grounded>=2||lift<side15Ride+.08f)side15Ride=Mathf.Lerp(side15Ride,lift,.25f);
            bool lifted=lift>side15Ride+.32f;
            // Wheels stay marked down in classic tests, and a snapped pose never leaves the road.
            if(grounded==0&&lifted)return true;
            if(lifted&&Valley.PlayerVel.y>.15f)return true;
            return grounded==0&&speed>6&&lift>side15Ride+.18f;
        }

        void Side15JumpCheck(Homecoming game,bool air,float speed){
            if(!side15JumpsReady)return;
            var me=game.Side15Player;
            if(side15JumpFlying){
                if(air){side15JumpAir+=Valley.Dt>0?Valley.Dt:Time.deltaTime;side15JumpSettle=0;return;}
                if(++side15JumpSettle<3)return;
                int i=side15JumpLive;
                bool near=i>=0&&i<Side15JumpCount&&(me-side15JumpAt[i]).sqrMagnitude<52*52;
                bool landed=side15JumpAir>=.26f&&near&&speed>8;
                side15JumpFlying=false;side15JumpLive=-1;side15JumpAir=0;side15JumpSettle=0;
                if(!landed||side15JumpBit[i]!=0)return;
                side15JumpBit[i]=1;side15JumpsFound=Side15Count(side15JumpBit);
                int prize=70+i*8;
                Side15Pay(game,prize,"jump");
                Side15BeginSlow(game);
                Side15ChimePlay(side15FindClip,.5f);
                game.Side15Tell(side15JumpName[i]+"   $"+prize);
                Side15StuntNote(side15JumpName[i]);
                return;
            }
            if(!air||speed<18f)return;
            for(int i=0;i<Side15JumpCount;i++){
                if(side15JumpBit[i]!=0)continue;
                var dir=WorldData.Direction(side15JumpHead[i]);
                var rel=me-side15JumpAt[i];
                float along=Vector2.Dot(rel,dir);
                if(along<.35f||along>48f)continue;
                if(rel.sqrMagnitude>52*52)continue;
                side15JumpFlying=true;side15JumpLive=i;side15JumpAir=Valley.Dt>0?Valley.Dt:Time.deltaTime;
                return;
            }
        }

        void Side15LineFade(float dt){
            if(side15LineLeft>0)side15LineLeft-=Mathf.Max(dt,Valley.RealDt);
        }
    }

    public sealed partial class Homecoming
    {
        internal bool Side15MissionFree(Vector2 p)=>Missions13Free(p);
        internal bool Side15ParkedNear(Vector2 p)=>InParkedCar(p)||ParkedAt(p,.45f);
        internal bool Side15BridgeRail(Vector2 p)=>BridgeBarrier(p,.94f);
    }
}
