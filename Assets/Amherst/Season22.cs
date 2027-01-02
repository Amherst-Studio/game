using System;
using UnityEngine;
using static Amherst.WorldData;
using Clock22=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal Season22 season22;
        bool seasonMeasure22;
        long seasonTicks22,seasonBytes22,seasonPeak22,seasonHopTicks22;
        int seasonFrames22,seasonSoaked22,seasonDodges22;
        void SeasonStart22(){
            try{
                season22=new Season22(data,town);
                if(!coop16ServerOn)season22.Init();
                seasonMeasure22=Valley.Probe("-season22Probe");
                Debug.Log("AMHERST season22 ready");
            }catch(Exception e){SeasonFault22(e);}
        }
        internal void SeasonFault22(Exception e){
            FeatureFault22("season22",e);
            if(folkReady)foreach(var f in folks){
                f.lift-=f.seasonLift22;
                f.seasonJump22=f.seasonLift22=0;
            }
            SeasonDispose22();
        }
        void SeasonDispose22(){
            var old=season22;season22=null;
            old?.Dispose();
        }
        void SeasonFrame22(float dt){
            if(season22==null)return;
            long began=seasonMeasure22?Clock22.GetTimestamp():0;
            long bytes=seasonMeasure22?GC.GetAllocatedBytesForCurrentThread():0;
            try{
                var here=coop16ServerOn?player:Season22.Map(Valley.CamPos);
                if((here-season22.eye).sqrMagnitude>110*110){
                    season22.Reset();
                    season22.eye=here;
                }
                // The dedicated loop only needs wet ground and wheel contacts.
                // A headless probe still simulates all effects for its checks.
                if(coop16ServerOn){
                    season22.low=true;
                    season22.Climate(dt);
                    if(dt>0&&season22.water>=.06f){
                        season22.Survey(here);
                        SeasonCars22(dt);
                    }
                    return;
                }
                season22.Begin(dt,here,gfx15.preset==0||Valley.Quality<=.5f);
                if(dt>0)SeasonCars22(dt);
                SeasonWalkers22();
                season22.Finish(dt);
            }catch(Exception e){SeasonFault22(e);}
            if(!seasonMeasure22)return;
            long ticks=Clock22.GetTimestamp()-began+town.seasonRoofTicks22+seasonHopTicks22;
            town.seasonRoofTicks22=seasonHopTicks22=0;
            seasonBytes22+=GC.GetAllocatedBytesForCurrentThread()-bytes;
            seasonTicks22+=ticks;seasonFrames22++;
            if(ticks>seasonPeak22)seasonPeak22=ticks;
        }

        void SeasonCars22(float dt){
            if(!coop16ServerOn&&!walking&&!Valley.OnBridge&&!Coop16Riding&&!TriumphRiding&&!aboard14)
                SeasonVehicle22(Valley.CarPos,Valley.CarRot*Vector3.forward,speed,shellLength*.5f,-1,0,dt);
            for(int i=0;!hiddenTraffic&&!frozenTraffic&&i<Valley.CarCount&&i<Valley.Cars.Length;i++){
                ref var c=ref Valley.Cars[i];
                if(!c.upper)SeasonVehicle22(c.pos,c.forward,c.speed,c.length*.5f,c.type,Valley.CarsOwned?c.id:i,dt);
            }
            if(!coop16On)return;
            for(int i=0;i<coop16Guests.Length;i++){
                var g=coop16Guests[i];
                if(g==null||!g.here||!g.heard||i==Coop16Me||(g.flags&(F16Riding|F16Down|F16Triumph))!=0)continue;
                var dir=Direction(coop16ServerOn?g.heading:g.yaw);
                var fwd=new Vector3(dir.x,0,-dir.y);
                if((g.flags&F16Walking)!=0){
                    if(!coop16ServerOn&&g.rig?.head)season22.Plume(g.rig.head.position+fwd*.15f,fwd,i*.43f,false);
                    continue;
                }
                if(data.spans.At(g.map)!=null)continue;
                int type=(g.flags&F16Other)!=0?g.type:g.shape78>=0?g.shape78:-2;
                SeasonVehicle22(coop16ServerOn?data.World(g.map):g.at,fwd,g.speed,type<0?2.2f:Cars18.Body(type).length,type,4096+i,dt);
            }
        }
        // A remote garage car has no simulated wheel contacts here. Fleet
        // vehicles use the very same front/back and half-track as Fleet.Draw.
        void SeasonVehicle22(Vector3 at,Vector3 forward,float velocity,float half,int type,int id,float dt){
            bool distant=Valley.CamDistance2(at)>58*58;
            // A host also owns walkers near the other players. Only check
            // distant contacts when someone could actually get splashed.
            if(distant){
                if(!coop16On||coop16Client||!folkReady||season22.water<.06f||Mathf.Abs(velocity)<2.4f)return;
                var map=Season22.Map(at);
                if((map-player).sqrMagnitude>Coop16Full*Coop16Full)return;
                bool nearby=false;
                foreach(int k in NearPeople22(map,7))
                    if((folks[k].map-map).sqrMagnitude<=7*7){nearby=true;break;}
                if(!nearby)return;
            }
            float v=Mathf.Abs(velocity);
            var side=new Vector3(forward.z,0,-forward.x);
            var rear=at-forward*half;
            if(!coop16ServerOn)season22.Plume(rear-side*.52f+Vector3.up*.29f,-forward,Valley.Hash01(id,45),true);
            if(v<2.4f)return;
            var travel=velocity<0?-forward:forward;
            float period=season22.low?.39f:.19f;
            if(!coop16ServerOn&&season22.Pulse(period,Valley.Hash01(id,21)))
                season22.Wake(at-travel*half,travel,side,v,Valley.Hash01(id,(int)(town.RoadTime*7)));
            if(type!=-1&&!distant&&!coop16ServerOn&&OnSpray18)
                RainSpray501(at,forward,travel,side,v,type,id);
            if(season22.water<.06f||!season22.NearWater(at,distant))return;
            var body=type>=0?Cars18.Body(type):null;
            for(int j=0;j<4;j++){
                var outward=(j&1)==0?side:-side;
                Vector3 point;
                if(type==-1){
                    if(motoring){
                        if(!drive10Wheels[j].grounded)continue;
                        point=drive10Wheels[j].point;
                    }else{
                        if(!Valley.WheelGrounded[j])continue;
                        point=Valley.WheelPoint[j];
                    }
                }else{
                    float axle=body!=null?(j<2?body.front:body.back):(j<2?1.28f:-1.34f);
                    point=at+forward*axle+outward*(body?.track??.79f);
                }
                SeasonWheel22(point,travel,outward,v,dt);
            }
        }
        void SeasonWheel22(Vector3 point,Vector3 along,Vector3 outward,float v,float dt){
            if(!season22.Crossing(point,along,v*dt,out var hit,out float depth))return;
            bool local=!coop16ServerOn&&Valley.CamDistance2(hit)<64*64;
            if(local)season22.Splash(hit,outward,along,v,depth);
            if(local&&!Valley.Headless&&OnSpray18){
                for(int i=-1;i<=1;i++)
                    kitSpray18.Tyre(2,hit+Vector3.up*.11f,outward*(2.6f+depth)+along*(i*1.4f)+Vector3.up*(1.5f+depth),
                        .16f,.48f,.41f*depth);
            }
            SeasonSoak22(hit,outward,v,depth);
        }

        sealed partial class Folk
        {
            internal int seasonOwner22;
            internal float seasonWet22,seasonJump22,seasonLift22;
            internal Vector2 seasonAway22;
        }
        void SeasonSoak22(Vector3 hit,Vector3 outward,float v,float depth){
            if(!folkReady||TalkMirrored22)return;
            float reach=Season22.Reach(v,depth);
            var p=Season22.Map(hit);var side=Season22.Map(outward);
            foreach(int i in NearPeople22(p,reach)){
                var f=folks[i];
                if(!f.alive||f.rag!=null||f.pinned||f.state==FolkState.Sitting)continue;
                var gap=f.map-p;
                float d=gap.sqrMagnitude;
                if(d<.01f||d>reach*reach||Vector2.Dot(gap,side)<.58f*Mathf.Sqrt(d))continue;
                if(f.seasonOwner22==f.id&&f.seasonWet22>Valley.Time)continue;
                if(town.InBuilding(p+gap*.5f)||Mathf.Abs(data.Height(f.map)+f.lift-hit.y)>.58f)continue;
                // The first drops reach the walker ahead of the main sheet.
                f.seasonOwner22=f.id;f.seasonWet22=Valley.Time+3.6f+.46f*Mathf.Sqrt(d)/reach;seasonSoaked22++;
                if(Interrupted22(f)||Assigned22(f)||Talking22(i,f)||f.act==Doing.Phone||
                    f.state==FolkState.Waiting||f.state==FolkState.Crossing)continue;
                var away=gap.normalized;
                var dest=f.map+away*.46f;
                if(!season22.Dry(dest)||town.Blocked(dest,.23f)||town.InBuilding((dest+f.map)*.5f)||FolkBumps(f.map,dest)||
                    folkWalks.Kind(dest)==FolkWalks.None||town.Paving(dest)==1||FolkOnRoad(dest))continue;
                f.seasonJump22=.42f;f.seasonLift22=0;f.seasonAway22=away;
                seasonDodges22++;
            }
        }
        // Use the existing backwards gait and collision-aware feet. Restore
        // the temporary vertical offset before the next ground query.
        bool SeasonJump22(Folk f,float dt){
            if(f.seasonOwner22!=f.id||f.seasonJump22<=0||dt<=0)return false;
            long began=seasonMeasure22?Clock22.GetTimestamp():0;
            if(Interrupted22(f)||Assigned22(f)||f.state==FolkState.Crossing){f.seasonJump22=0;return false;}
            if(f.seasonWet22-Valley.Time>3.6f){
                f.vel=default;f.pace=0;
                if(seasonMeasure22)seasonHopTicks22+=Clock22.GetTimestamp()-began;
                return true;
            }
            float before=1-f.seasonJump22/.42f;
            f.seasonJump22=Mathf.Max(0,f.seasonJump22-dt);
            float t=1-f.seasonJump22/.42f;
            float step=.46f*(Mathf.SmoothStep(0,1,t)-Mathf.SmoothStep(0,1,before));
            f.heading=FolkTurn(f.heading,Heading(-f.seasonAway22),6*dt);
            Rag10Walk(f,f.seasonAway22*(step/dt),dt,true);
            f.seasonLift22=t<1?.13f*Mathf.Sin(t*Mathf.PI):0;
            f.lift+=f.seasonLift22;
            if(seasonMeasure22)seasonHopTicks22+=Clock22.GetTimestamp()-began;
            return true;
        }
        void SeasonWalkers22(){
            if(!coop16ServerOn&&walking&&!Valley.FirstPerson&&!TriumphRiding&&!Coop16Riding&&!aboard14&&activePerson?.head)
                season22.Plume(activePerson.head.position+Valley.PlayerForward*.16f,Valley.PlayerForward,0,false);
            if(!folkReady)return;
            foreach(int i in NearPeople22(season22.eye,32)){
                var f=folks[i];
                if(!f.alive||f.rag!=null||(season22.eye-f.map).sqrMagnitude>32*32)continue;
                if(f.seasonOwner22==f.id&&f.seasonWet22>Valley.Time&&f.seasonWet22-Valley.Time<=3.6f)
                    season22.WetClothes(data.World(f.map,f.lift),f.seasonWet22-Valley.Time);
                if(season22.cold<.01f)continue;
                var face=Direction(f.heading);
                var ahead=new Vector3(face.x,0,-face.y);
                var head=f.near>=0&&folkPool[f.near].head?folkPool[f.near].head.position:data.World(f.map,f.lift+1.59f*f.scale);
                season22.Plume(head+ahead*.16f,ahead,Valley.Hash01(f.id,22)*3.15f,false);
            }
        }
    }

    public sealed partial class Season22
    {
        internal static float Reach(float speed,float depth)=>.68f+2.13f*Ease(speed/14)*(.36f+.64f*depth);
        // Optional tail on the host's existing weather update. Older peers
        // ignore it. A late joiner can see the last shower drying up too.
        internal void WriteFilm(Net16.Net16Writer w){
            w.Byte(22);w.Byte(Mathf.RoundToInt(water*255));w.Byte(Mathf.RoundToInt(drain*255));
        }
        internal void ReadFilm(Net16.Net16Reader r){
            if(r.Left<3||r.Data[r.At]!=22)return;
            r.Byte();
            hostWater=r.Byte()/255f;hostDrain=r.Byte()/255f;hostFor=.3f;
        }
        internal void WetClothes(Vector3 feet,float remaining){
            for(int i=0;i<6;i++){
                float t=Mathf.Repeat((3.6f-remaining)*1.86f+i*.269f,1);
                var at=feet+right*(.24f*Mathf.Sin(i*2.31f))+Vector3.up*(.18f+1.04f*(1-t*t));
                Card(Bead,at,right*.015f,up*.052f,.77f*Ease(remaining*.55f)*Mathf.Sin(t*Mathf.PI));
            }
        }
        // Query once per car, at most 5 x 5 squares, including a wheelbase
        // and four metres of travel. A separate small cache holds only wet
        // ground, never render objects or borrowed rasters, for distant guests.
        readonly Site[][] candidates=new Site[25][];
        readonly int[] candidateIndex=new int[25];
        readonly Site[] distantSites=new Site[256];
        readonly Vector2Int[] distantKeys=new Vector2Int[256];
        readonly int[] distantTiles=new int[256];
        int candidateCount;
        internal bool NearWater(Vector3 at,bool distant){
            candidateCount=0;
            var p=Map(at);
            var first=Vector2Int.FloorToInt((p-Vector2.one*22)/Step);
            var last=Vector2Int.FloorToInt((p+Vector2.one*22)/Step);
            for(int y=first.y;y<=last.y;y++)for(int x=first.x;x<=last.x;x++){
                var key=Cell(new Vector2(x*Step+1,y*Step+1));
                var page=pages[Index(key)];
                var sites=page.sites;
                int index=(y-key.y*Side)*Side+x-key.x*Side;
                if(page.tile==null||page.tile.cell!=key){
                    if(!distant)continue;
                    var centre=new Vector2(x*Step+Step/2,y*Step+Step/2);
                    var tile=town.Tile(centre);
                    if(tile?.pixels==null)continue;
                    int identity=System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(tile);
                    sites=distantSites;index=(x&15)+16*(y&15);
                    if(distantTiles[index]!=identity||distantKeys[index]!=new Vector2Int(x,y)){
                        distantTiles[index]=identity;distantKeys[index]=new Vector2Int(x,y);
                        sites[index]=default;
                        Place(tile,centre,ref sites[index]);
                        sites[index].born=Valley.Time-1;
                    }
                }
                if(sites[index].pool==default||(sites[index].pool-at).sqrMagnitude>100)continue;
                candidates[candidateCount]=sites;candidateIndex[candidateCount++]=index;
            }
            return candidateCount>0;
        }
        // Sweep all grounded wheels in normalized pool space, even when a
        // fast wheel crosses the water between rendered frames.
        internal bool Crossing(Vector3 point,Vector3 travel,float distance,out Vector3 hit,out float depth){
            hit=default;depth=0;
            var delta=travel*Mathf.Min(4,distance);
            for(int i=0;i<candidateCount;i++){
                ref var s=ref candidates[i][candidateIndex[i]];
                if(s.pool==default||Valley.Time-s.lastSplash<.32f)continue;
                float growth=Growth(in s)*Ease((Valley.Time-s.born)*1.25f);
                if(growth<.16f)continue;
                var offset=point-s.pool;
                if(Mathf.Abs(offset.y)>.6f||offset.sqrMagnitude>42)continue;
                float a=1/(s.width*growth),b=1/(s.length*growth);
                var o=new Vector2(Vector3.Dot(offset,s.poolWide)*a,Vector3.Dot(offset,s.poolLong)*b);
                var d=new Vector2(Vector3.Dot(delta,s.poolWide)*a,Vector3.Dot(delta,s.poolLong)*b);
                float t=Mathf.Clamp01(Vector2.Dot(o,d)/Mathf.Max(.00001f,d.sqrMagnitude));
                if((o-d*t).sqrMagnitude>.87f)continue;
                hit=data.World(Map(point-delta*t),.026f);depth=growth;s.lastSplash=Valley.Time;
                return true;
            }
            return false;
        }
    }
}
