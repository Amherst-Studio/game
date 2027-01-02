using System;
#if AMHERST_TESTS
using Stopwatch=System.Diagnostics.Stopwatch;
#endif
using UnityEngine;
using A13=Amherst.Activities;
using static Amherst.WorldData;

// Every vehicle collides with every other. Police and race opponents look ahead, brake and
// steer round; what still meets hard goes loose in a Crash8 slot and shares its momentum;
// what meets softly stops or slides. Probe: -collide16Probe.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Collide16Most=256,Collide16Buckets=256,Collide16Movers=15;
        const int Collide16IsPlayer=0,Collide16IsTraffic=1,Collide16IsLoose=2,Collide16IsPolice=3,
            Collide16IsRival=4,Collide16IsOther=5,Collide16IsParked=6;
        const float Collide16Cell=16,Collide16Hard=2.5f;
        struct Collide16V {
            public Vector2 map,forward,velocity;
            public float length,width;
            public Overpasses.Deck deck;
            public Neighbor car;
            public int kind,index,key,next,cx,cy;
        }
        readonly Collide16V[] collide16List=new Collide16V[Collide16Most];
        readonly int[] collide16Head=new int[Collide16Buckets];
        readonly int[] collide16Found=new int[Collide16Most];
        // Movers: police cars 0..5, race opponents 6..8, the cars of the live races 9..14 (Live23Cars.cs).
        readonly int[] collide16Slot=new int[Collide16Movers],collide16PassKey=new int[Collide16Movers+1],collide16PassSide=new int[Collide16Movers+1];
        readonly float[] collide16Still=new float[Collide16Movers],collide16Age=new float[Collide16Movers],
            collide16Jam=new float[Collide16Movers],collide16Back=new float[Collide16Movers],collide16Stall=new float[Collide16Movers];
        // A rival that gets nowhere: the side it tries now (0 while it gets on), and the traffic car last in its way.
        readonly int[] collide16Try=new int[Collide16Movers];
        readonly Neighbor[] collide16InWay=new Neighbor[Collide16Movers];
        // Where each rival's course runs beside it, and which way.
        readonly Vector2[] collide16Course=new Vector2[Collide16Movers],collide16Way=new Vector2[Collide16Movers];
        readonly Vector2[] collide16Aim=new Vector2[Collide16Movers],collide16AimWay=new Vector2[Collide16Movers];
        float collide16Kerb;                         // probe: a rival keeps this close to the middle of the road
        readonly Vector2[] collide16At=new Vector2[Collide16Movers];          // where each rival is
        partial class Neighbor {
            // Making way for a stuck race rival (its number + 1): for which car, how long, how far over, how far still back.
            public int collide16For,collide16Uid;
            public float collide16Since,collide16Over,collide16Back;
        }
        int collide16Count,collide16Stamp=-1;
        float collide16RivalHit=-99;

        bool Collide16On=>!Valley.Failed("collide16");
        bool Collide16Live=>Collide16On&&!coop16Client;
        bool collide16NoAvoid;                       // probe: police and rivals drive straight on
#if AMHERST_TESTS
        long collide16Spent;
        double collide16CostSum,collide16CostWorst;int collide16CostFrames,collide16CostOver;
#endif
        int collide16Crashes;
        internal bool Collide16RivalStruck=>Collide16On&&Time.time-collide16RivalHit<1.5f;

        // The police car as it is drawn and as its loose body is built.
        static float Collide16CopLength=>Valley.CarLength[Street13PoliceType];
        static float Collide16CopWidth=>Valley.CarWidth[Street13PoliceType];
        static float Collide16Mass(float length,float width)=>Mathf.Clamp(1500*length*width/(4.5f*1.85f),1150,2600);

        // The player's car where the physics has it now. The drawn car is posed once a frame,
        // which is up to a metre behind at speed.
        void Collide16Self(out Vector2 map,out Vector2 forward){
            SolidShell();
            map=shellMap;forward=shellForward;
            if(!motoring)return;
            forward=Collide16Flat(chassis.rotation,shellForward);
            map=SolidMap(chassis.position)+forward*shellShift;
        }

        // ------------------------------------------------------------ the list
        void Collide16Add(int kind,int index,int key,Vector2 map,Vector2 forward,Vector2 velocity,float length,float width,Overpasses.Deck deck,Neighbor car){
            if(collide16Count>=Collide16Most)return;
            int i=collide16Count++;
            ref var v=ref collide16List[i];
            v.kind=kind;v.index=index;v.key=key;v.map=map;v.forward=forward;v.velocity=velocity;
            v.length=length;v.width=width;v.deck=deck;v.car=car;
            v.cx=Mathf.FloorToInt(map.x/Collide16Cell);v.cy=Mathf.FloorToInt(map.y/Collide16Cell);
            int bucket=Collide16Bucket(v.cx,v.cy);
            v.next=collide16Head[bucket];collide16Head[bucket]=i;
        }
        static int Collide16Bucket(int x,int y)=>unchecked(x*73856093^y*19349663)&(Collide16Buckets-1);
        // Entries whose centres lie within reach of p.
        int Collide16Near(Vector2 p,float reach){
            int n=0;
            int x0=Mathf.FloorToInt((p.x-reach)/Collide16Cell),x1=Mathf.FloorToInt((p.x+reach)/Collide16Cell);
            int y0=Mathf.FloorToInt((p.y-reach)/Collide16Cell),y1=Mathf.FloorToInt((p.y+reach)/Collide16Cell);
            float r2=reach*reach;
            for(int x=x0;x<=x1;x++)for(int y=y0;y<=y1;y++)
                for(int i=collide16Head[Collide16Bucket(x,y)];i>=0;i=collide16List[i].next){
                    ref var v=ref collide16List[i];
                    if(v.cx==x&&v.cy==y&&(v.map-p).sqrMagnitude<=r2&&n<Collide16Most)collide16Found[n++]=i;
                }
            return n;
        }
        static Vector2 Collide16Flat(Quaternion turn,Vector2 fallback){
            var f=turn*Vector3.forward;
            var flat=new Vector2(f.x,-f.z);
            return flat.sqrMagnitude>.01f?flat.normalized:fallback;
        }
        void Collide16Build(){
            if(collide16Stamp!=Time.frameCount)Collide16Rebuild();
        }
        void Collide16Rebuild(){
            collide16Stamp=Time.frameCount;collide16Count=0;
            for(int i=0;i<Collide16Buckets;i++)collide16Head[i]=-1;
            if(car!=null){
                Collide16Self(out var me,out var nose);
                var v=motoring?SolidMap(chassis.linearVelocity):default;
                Collide16Add(Collide16IsPlayer,0,1,me,nose,v,shellLength,shellWidth,walking?parkFloor:floor,null);
            }
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                if(c.crash8!=0)continue;
                Collide16Add(Collide16IsTraffic,i,1000+c.uid,c.lane,c.Facing,c.Facing*c.speed,BodyLength(c),BodyWidth(c),c.deck,c);
            }
            for(int k=0;k<Crash8Slots;k++){
                var s=crash8Cars[k];
                if(s==null||!s.active)continue;
                Collide16Add(Collide16IsLoose,k,100+k,SolidMap(s.body.position),Collide16Flat(s.body.rotation,Vector2.up),SolidMap(s.body.linearVelocity),
                    Valley.CarLength[s.type%Valley.CarLength.Length],Valley.CarWidth[s.type%Valley.CarWidth.Length],s.car?.deck,s.car);
            }
            for(int m=0;m<Collide16Movers;m++){
                if(collide16Slot[m]!=0||!Collide16State(m,out var map,out var forward,out float pace,out float length,out float width))continue;
                Collide16Add(m<6?Collide16IsPolice:Collide16IsRival,m,10+m,map,forward,forward*pace,length,width,null,null);
            }
            if(missions13!=null){
                for(int k=0;k<missions13.CastCount;k++){
                    var a=missions13Actors[k];
                    if(a!=null&&a.here&&!a.aboard&&a.kind==A13.Stuff.Vehicle&&k!=missions13LoanActor&&!Coop16Loaned(k))Collide16Actor(a,200+k);
                }
                for(int k=0;k<missions13Leaving.Count;k++)if(missions13Leaving[k].kind==A13.Stuff.Vehicle)Collide16Actor(missions13Leaving[k],260+k);
            }
            if(coop16On)for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(g==null||!g.here||!g.heard||(g.flags&(F16Walking|F16Riding))!=0)continue;
                var f=Direction(g.heading);
                Collide16Add(Collide16IsOther,id,300+id,g.map,f,f*g.speed,4.3f,1.93f,data.spans.At(g.map),null);
            }
            for(int i=0;i<parkedNear.Count;i++){
                var p=parkedNear[i];
                Collide16Add(Collide16IsParked,i,400+i,p.map,p.forward,default,p.length,p.width,null,null);
            }
        }
        void Collide16Actor(Missions13Actor a,int key){
            var f=Direction(a.facing);
            Collide16Add(Collide16IsOther,0,key,a.at,f,f*a.speed,Valley.CarLength[a.shape%Valley.CarLength.Length],
                Valley.CarWidth[a.shape%Valley.CarWidth.Length],null,null);
        }
        // A police car or an opponent as it stands now.
        bool Collide16State(int m,out Vector2 map,out Vector2 forward,out float pace,out float length,out float width){
            map=default;forward=Vector2.up;pace=0;length=Collide16CopLength;width=Collide16CopWidth;
            if(m<6){
                var c=street13Cops[m];
                if(c==null||!c.on)return false;
                map=c.map;forward=c.forward;pace=c.speed;
                return true;
            }
            int shape;
            if(m>=9){if(!Live23Rival(m-9,out map,out forward,out pace,out shape))return false;}
            else{
                var side=Side15Host.Market15Live;
                if(side==null||!side.Collide16Rival(m-6,out map,out forward,out pace,out shape))return false;
            }
            length=Valley.CarLength[shape];width=Valley.CarWidth[shape];
            return true;
        }

        // ------------------------------------------------------------ avoid first
        // Looking a second or two along the way wanted: slow behind what is slower, and aim
        // beside it when that side is free and still on the road.
        void Collide16Steer(int m,Vector2 map,Vector2 forward,float pace,float length,float width,bool minds,float braking,
                ref float want,ref Vector2 target){
            // A blocker ahead cannot prevent backing away. Contact checks still cover the rear.
            if(collide16NoAvoid||m<6&&street13Cops[m].steer79.phase79==2)return;
#if AMHERST_TESTS
            long began=Stopwatch.GetTimestamp();
#endif
            Collide16Build();
            var dir=target-map;
            dir=dir.sqrMagnitude>1?dir.normalized:forward;
            var right=new Vector2(-dir.y,dir.x);
            float look=4+Mathf.Max(pace,5)*1.7f;
            int n=Collide16Near(map,Mathf.Min(80,look+30));
            int blocker=-1,own=m==Collide16Movers?1000+rage27Uid:10+m;
            float nearest=float.PositiveInfinity,atSide=0,need=0,gapAt=0,lead=0;
            for(int k=0;k<n;k++){
                ref var e=ref collide16List[collide16Found[k]];
                if(e.key==own||e.deck!=null||!minds&&Collide16Quarry(in e,own))continue;
                var rel=e.map-map;
                float along=Vector2.Dot(rel,dir),side=Vector2.Dot(rel,right);
                float c=Mathf.Abs(Vector2.Dot(e.forward,dir)),s=Mathf.Abs(Vector2.Dot(e.forward,right));
                float room=.5f*(width+e.width*c+e.length*s)+.45f;
                float reach=.5f*(length+e.length*c+e.width*s);
                float speedAlong=Vector2.Dot(e.velocity,dir);
                bool passing=collide16PassKey[m]==e.key;
                if(passing?along<-reach-1:along<=0||Mathf.Abs(side)>=room)continue;
                if(along-reach>look+Mathf.Max(0,-speedAlong)*1.5f||!passing&&speedAlong>Mathf.Max(pace,want)+1)continue;
                if(along<nearest){nearest=along;blocker=collide16Found[k];atSide=side;need=room;gapAt=along-reach;lead=Mathf.Max(0,speedAlong);}
            }
            if(blocker<0){
                collide16PassKey[m]=0;
#if AMHERST_TESTS
                collide16Spent+=Stopwatch.GetTimestamp()-began;
#endif
                return;
            }
            int key=collide16List[blocker].key;
#if AMHERST_TESTS
            if(m<6){street13Cops[m].blocker101=key;street13Cops[m].wait101="traffic";}
#endif
            // The left first, as one passes here, unless already going the other way.
            int first=collide16PassKey[m]==key?collide16PassSide[m]:-1;
            int chosen=0;float shift=0;
            for(int attempt=0;attempt<2&&chosen==0;attempt++){
                int s=attempt==0?first:-first;
                float lateral=s<0?Mathf.Min(0,atSide-need-.3f):Mathf.Max(0,atSide+need+.3f);
                if(Mathf.Abs(lateral)>6||!Collide16Free(own,key,map,dir,right,lateral,nearest,length,width,minds,n))continue;
                chosen=s;shift=lateral;
            }
            bool inWay=Mathf.Abs(atSide)<need-.2f&&(m<6||nearest>0);
            if(chosen!=0){
                collide16PassKey[m]=key;collide16PassSide[m]=chosen;
                target=map+dir*Mathf.Clamp(gapAt+2,6,11)+right*shift;
                if(inWay){
                    float safe=Mathf.Sqrt(lead*lead+braking*Mathf.Max(0,gapAt-1.5f));
                    // Creep while there is room to turn the nose out; race rivals keep creeping so jam/back-off can run.
                    want=Mathf.Min(want,Mathf.Max(safe,gapAt>1.2f?3.5f:m>=6?2f:0f));
                }else want=Mathf.Min(want,lead+9);
            }else{
                collide16PassKey[m]=0;
                if(m<6||nearest>0)want=Mathf.Min(want,gapAt<1.6f?lead*.8f:Mathf.Sqrt(lead*lead+braking*(gapAt-1.6f)));
            }
            if((m<6||m==Collide16Movers)&&gapAt<1.6f&&want<.1f&&Mathf.Abs(pace)<.5f&&collide16List[blocker].velocity.sqrMagnitude<.25f)
                stopped79[m]=Time.frameCount;
#if AMHERST_TESTS
            collide16Spent+=Stopwatch.GetTimestamp()-began;
#endif
        }
        readonly int[] stopped79=new int[Collide16Movers+1];
        // Whom the police are after: this player, or in a session the guest they are chasing now.
        bool Collide16Quarry(in Collide16V e,int own){
            if(own==1000+rage27Uid&&target440!=null)return e.car==target440;
            int peer=own==1000+rage27Uid?rage27Peer:coop16PoliceFor;
            return peer>0?e.key==300+peer:e.kind==Collide16IsPlayer;
        }
        bool Collide16Free(int own,int skip,Vector2 map,Vector2 dir,Vector2 right,float lateral,float ahead,float length,float width,bool minds,int n){
            for(int k=0;k<n;k++){
                ref var e=ref collide16List[collide16Found[k]];
                if(e.key==own||e.key==skip||e.deck!=null||!minds&&Collide16Quarry(in e,own))continue;
                var rel=e.map-map;
                float along=Vector2.Dot(rel,dir);
                float c=Mathf.Abs(Vector2.Dot(e.forward,dir)),s=Mathf.Abs(Vector2.Dot(e.forward,right));
                float reach=.5f*(length+e.length*c+e.width*s);
                if(along<-reach||along>ahead+12+Mathf.Max(0,-Vector2.Dot(e.velocity,dir))*2.5f)continue;
                if(Mathf.Abs(Vector2.Dot(rel,right)-lateral)<.5f*(width+e.width*c+e.length*s)+.25f)return false;
            }
            var at=map+dir*Mathf.Max(6,ahead)+right*lateral;
            if(town.InBuilding(at))return false;
            return !RoadNear(at,out var road)||(road.point-at).magnitude<=road.width+.6f;
        }

        // A rival chooses a lane across its course, from the other side of the road to the kerb, and takes the one
        // with the longest clear run. Measured from the course, not from its own nose, so it cannot wander off it.
        static readonly float[] collide16Lanes={0,-1.5f,1.5f,-3f,3f,-4.5f,4.5f,-6f,6f,-7.5f};
        readonly float[] collide16Lane=new float[Collide16Movers];
        void Collide16Weave(int m,Vector2 map,float pace,float length,float width,ref float want,ref Vector2 target){
            if(collide16NoAvoid)return;
#if AMHERST_TESTS
            long began=Stopwatch.GetTimestamp();
#endif
            Collide16Build();
            var way=collide16Way[m];var right=new Vector2(-way.y,way.x);
            float here=Vector2.Dot(map-collide16Course[m],right),look=10+pace*1.7f;
            int own=10+m,n=Collide16Near(map,Mathf.Min(80,look+30));
            float best=float.NegativeInfinity,lane=here,run=0,lead=0;
            Neighbor first=null;
            // One that got nowhere may also use the far edges.
            bool wide=collide16Try[m]!=0;
            for(int l=0;l<collide16Lanes.Length-(wide?0:2);l++){
                float to=collide16Lanes[l],aside=to-here,clear=look,speed=0;
                Neighbor stop=null;
                var spot=map+way*7+right*aside;
                if(town.InBuilding(spot)||RoadNear(spot,out var road)&&(road.point-spot).magnitude>(collide16Kerb>0?collide16Kerb:road.width+(wide?4f:2.2f))&&Mathf.Abs(aside)>.5f)continue;
                for(int k=0;k<n;k++){
                    ref var e=ref collide16List[collide16Found[k]];
                    if(e.key==own||e.deck!=null)continue;
                    var rel=e.map-map;
                    float along=Vector2.Dot(rel,way),side=Vector2.Dot(e.map-collide16Course[m],right);
                    float c=Mathf.Abs(Vector2.Dot(e.forward,way)),sn=Mathf.Abs(Vector2.Dot(e.forward,right));
                    float half=.5f*(width+e.width*c+e.length*sn)+.2f,reach=.5f*(length+e.length*c+e.width*sn);
                    if(along<=-reach*.5f)continue;
                    float gap;
                    if(along<reach){
                        // Alongside: no moving across it, and no going on where the noses would meet.
                        bool across=side>Mathf.Min(here,to)-half*.5f&&side<Mathf.Max(here,to)+half*.5f&&Mathf.Abs(side-to)<Mathf.Abs(side-here);
                        if(!across)continue;
                        gap=0;
                    }else{
                        // In the lane wanted, or on the way across to it.
                        float cross=Mathf.Clamp01((along-reach)/Mathf.Max(4,Mathf.Abs(aside)*1.6f));
                        if(Mathf.Abs(side-Mathf.Lerp(here,to,cross))>=half)continue;
                        gap=along-reach;
                    }
                    float going=Vector2.Dot(e.velocity,way),seen=gap+(going>0?going*1.5f:going*.8f);
                    if(seen<clear){clear=seen;speed=Mathf.Max(0,going);stop=e.car;}
                }
                // Long clear run first; then little sideways movement, its own lane, and the lane it chose last.
                float score=Mathf.Max(clear,0)-.8f*Mathf.Abs(aside)-.4f*Mathf.Abs(to)+(Mathf.Abs(to-collide16Lane[m])<.1f?3:0)
                    +(collide16Try[m]!=0&&aside*collide16Try[m]>1?8:0);
                if(score>best){best=score;lane=to;run=clear;lead=speed;first=stop;}
            }
            collide16Lane[m]=lane;collide16InWay[m]=first;
            if(run<look-.1f){
                float safe=Mathf.Sqrt(lead*lead+14*Mathf.Max(0,run-1.5f));
                want=Mathf.Min(want,Mathf.Max(safe,run>.6f?2.5f:0));
            }
            float off=lane-here;
            if(Mathf.Abs(off)>.4f||run<look-.1f){
                var aim=collide16AimWay[m];
                target=collide16Aim[m]+new Vector2(-aim.y,aim.x)*lane;
            }
#if AMHERST_TESTS
            collide16Spent+=Stopwatch.GetTimestamp()-began;
#endif
        }

        // ------------------------------------------------------------ then collide
        // A police car's or opponent's step. False: it has gone loose and the body has it now.
        bool Collide16Move(int m,Vector2 map,ref Vector2 next,Vector2 forward,ref float pace,float length,float width){
#if AMHERST_TESTS
            long began=Stopwatch.GetTimestamp();
#endif
            Collide16Build();
            float dt=Valley.Dt;
            int n=Collide16Near(next,9);
            bool held=false,whole=true;
            for(int k=0;k<n&&whole;k++){
                int i=collide16Found[k];
                ref var e=ref collide16List[i];
                if(e.key==10+m||e.deck!=null)continue;
                // Traffic may have moved since the list was made this frame: a car made loose from its old place
                // would be born inside the other.
                if(e.kind==Collide16IsTraffic&&e.car.crash8==0){e.map=e.car.lane;e.forward=e.car.Facing;}
                float gap=BoxGap(next,forward,length,width,e.map,e.forward,e.length,e.width,out var normal);
                if(gap>.05f||gap>=BoxGap(map,forward,length,width,e.map,e.forward,e.length,e.width,out _)-.001f)continue;
#if AMHERST_TESTS
                if(m<6){street13Cops[m].blocker101=e.key;street13Cops[m].wait101="contact";}
#endif
                float closing=Vector2.Dot(forward*pace-e.velocity,normal);
                if(closing>Collide16Hard&&Collide16Crash(m,i,normal,closing)){whole=false;break;}
                // Keep the rolling direction when only part of the step fits.
                float into=Vector2.Dot(next-map,normal);
                if(into>0)next=Vector2.Lerp(map,next,1+(gap-.05f)/into);
                else next=map;
                float sign=Mathf.Sign(pace);
                pace=sign*Mathf.Min(Mathf.Abs(pace),Mathf.Max(0,Vector2.Dot(e.velocity,forward)*sign));
                held=true;
            }
            bool blocked=held||m<6&&stopped79[m]==Time.frameCount;
            collide16Jam[m]=blocked&&Mathf.Abs(pace)<.5f?collide16Jam[m]+dt:Mathf.Max(0,collide16Jam[m]-dt*.5f);
            if(m<6&&collide16Jam[m]>1.2f){collide16Jam[m]=0;collide16Back[m]=.8f;}
            // The list shows where it went, for whoever moves next.
            if(whole)for(int i=0;i<collide16Count;i++)if(collide16List[i].key==10+m){collide16List[i].map=next;collide16List[i].velocity=forward*pace;break;}
#if AMHERST_TESTS
            collide16Spent+=Stopwatch.GetTimestamp()-began;
#endif
            return whole;
        }
        // Two that meet hard: whatever can move goes loose with its own speed, and the solver shares it.
        bool Collide16Crash(int m,int other,Vector2 normal,float closing){
            var mine=Collide16Loosen(m);
            if(mine==null)return false;
            var e=collide16List[other];
            if(m<6&&!coop16Client){
                var c=street13Cops[m];
                var point=data.World(c.map+normal*2,.65f);
                float loss=Wreck31Damage.Energy(closing*.65f);
                Wreck31Hit(new Wreck31Car(Wreck31Police(m),c.at,c.turn,Street13PoliceType),point,loss,-1);
                if(e.kind==Collide16IsTraffic)Wreck31Hit(Wreck31Lane(e.car),point,loss,-1);
                if(e.kind==Collide16IsParked&&Coop29KerbAt(e.map,out var parkedCar))
                    Wreck31Hit(Wreck31Standing(parkedCar.pose,parkedCar.type),point,loss,-1);
            }
            switch(e.kind){
                case Collide16IsTraffic:
                    if(e.car.crash8==0&&Crash8Wake(e.car)){
                        var s=crash8Cars[e.car.crash8-1];
                        Collide16Apart(mine,s,normal);
                        s.damage=Mathf.Max(s.damage,closing*.25f);
                        e.car.holdFor=1.5f;
                    }
                    break;
                case Collide16IsPolice:
                case Collide16IsRival:Collide16Loosen(e.index);break;
                case Collide16IsParked:Collide16WakeParked(e.map);break;
                case Collide16IsPlayer:
                    if(!walking&&!motoring&&!cruise){speed=0;Engage();}
                    break;
                case Collide16IsOther:{
                    // Nothing there for the solver to push against: bounce off it.
                    var v=mine.body.linearVelocity;
                    var n=new Vector3(normal.x,0,-normal.y);
                    mine.body.linearVelocity=v-n*(Mathf.Max(0,Vector3.Dot(v,n))*1.25f);
                    break;
                }
            }
            if(m>=6&&e.kind==Collide16IsPlayer)collide16RivalHit=Time.time;
            Collide16Effects(mine.body.position,normal,closing);
            Physics.SyncTransforms();
            return true;
        }
        // Two bodies that start inside each other only squeeze and wedge: the first one back to the point of touching.
        void Collide16Apart(Crash8Car a,Crash8Car b,Vector2 normal){
            int i=a.type%Valley.CarLength.Length,j=b.type%Valley.CarLength.Length;
            float gap=BoxGap(SolidMap(a.body.position),Collide16Flat(a.body.rotation,normal),Valley.CarLength[i],Valley.CarWidth[i],
                SolidMap(b.body.position),Collide16Flat(b.body.rotation,normal),Valley.CarLength[j],Valley.CarWidth[j],out var way);
            if(gap>=0)return;
            var to=a.body.position+new Vector3(way.x,0,-way.y)*(gap-.02f);
            a.body.position=to;a.go.transform.position=to;
        }
        // Sparks, sound and a dent for a blow the player had no part in.
        void Collide16Effects(Vector3 at,Vector2 normal,float closing){
            collide16Crashes++;
            float far=(SolidMap(at)-shellMap).magnitude;
            if(!crash8Built||far>70)return;
            var n=new Vector3(normal.x,0,-normal.y);
            var point=at+n*1.6f+Vector3.up*.7f;
            Crash8Sparks(point,new Vector3(-n.z,0,n.x)*closing,-n);
            // A remote collision has a location and cannot fire the listener's airbag.
            if(townAudio!=null&&townAudio.Live&&On(Valley.Sys.Audio))
                townAudio.Director23.RemoteImpact83(point.x,-point.z,closing);
            crash8Other=null;
            Crash8DentOther(point,-n,closing*.55f);
        }
        // Leaning on an opponent that is still loose counts as the same scuffle.
        void Collide16Touched(Collider other){
            if(other==null||!Collide16On)return;
            var body=other.attachedRigidbody;
            if(body==null)return;
            for(int m=6;m<Collide16Movers;m++)if(collide16Slot[m]!=0&&crash8Cars[collide16Slot[m]-1].body==body){collide16RivalHit=Time.time;return;}
        }
        void Collide16WakeParked(Vector2 map){
            for(int i=0;i<parkedNear.Count;i++){
                if(Coop16CarKey(parkedNear[i].map)!=Coop16CarKey(map))continue;
                var slot=parkedNear[i];
                Crash8WakeParked(in slot);
                return;
            }
        }
        Crash8Car Collide16Loosen(int m){
            if(collide16Slot[m]!=0)return crash8Cars[collide16Slot[m]-1];
            if(!crash8Built)Crash8Build();
            Vector3 at;Quaternion turn;int type;float pace,kg;
            if(m<6){
                var c=street13Cops[m];
                if(c==null||!c.on)return null;
                at=data.spans.Position(c.map,null,0);turn=data.spans.Rotation(c.map,Heading(c.forward),null);
                type=Street13PoliceType;pace=c.speed;kg=1750;
            }else{
                Vector2 map,forward;
                if(m>=9){if(!Live23Rival(m-9,out map,out forward,out pace,out type))return null;}
                else{
                    var side=Side15Host.Market15Live;
                    if(side==null||!side.Collide16Rival(m-6,out map,out forward,out pace,out type))return null;
                }
                at=data.World(map,0);turn=data.Orientation(map,Heading(forward));kg=1400;
            }
            var s=Crash8Spawn(type,at,turn,turn*Vector3.forward*pace);
            if(s==null)return null;
            Collide16Weigh(s,kg);
            s.collide16Owner=m+1;
            collide16Slot[m]=System.Array.IndexOf(crash8Cars,s)+1;
            collide16Still[m]=collide16Age[m]=collide16Jam[m]=collide16Back[m]=0;collide16PassKey[m]=0;
            if(m<6){street13Cops[m].steer79=default;street13Cops[m].go.SetActive(false);}
            if(m>=9)s.color=Live23Loose(m-9);
            return s;
        }
        void Collide16Weigh(Crash8Car s,float kg){
            s.body.mass=kg;
            s.body.inertiaTensor=new Vector3(2400,2700,800)*(kg/1500);
        }
        // Called by Crash8Spawn for every body: its own mass, and nobody's.
        void Collide16Spawned(Crash8Car s,float length,float width){
            s.collide16Owner=0;
            Collide16Weigh(s,Collide16On?Collide16Mass(length,width):1500);
        }
        // Called by Crash8Release: the pool or a teleport has taken the body away.
        void Collide16Released(Crash8Car s){
            int m=s.collide16Owner-1;
            s.collide16Owner=0;
            if(m<0||m>=Collide16Movers)return;
            collide16Slot[m]=0;
            if(m<6&&s.wreck){var c=street13Cops[m];if(c!=null){c.on=false;c.go.SetActive(false);}}
        }
        void Collide16Drop(int m){
            if(collide16Slot[m]==0)return;
            int k=collide16Slot[m]-1;
            crash8Cars[k].collide16Owner=0;collide16Slot[m]=0;
            Crash8Release(k);
        }
        // Just before a physics step: whatever the player is about to hit goes loose first.
        void Collide16Watch(){
            if(!Collide16Live)return;
            var v=chassis.linearVelocity;
            var mine=new Vector2(v.x,-v.z);
            Collide16Self(out var me,out var nose);
            for(int m=0;m<Collide16Movers;m++){
                if(collide16Slot[m]!=0||!Collide16State(m,out var map,out var forward,out float pace,out float length,out float width))continue;
                if((map-me).sqrMagnitude>8*8||floor!=null)continue;
                float gap=BoxGap(me,nose,shellLength,shellWidth,map,forward,length,width,out var normal);
                float closing=Vector2.Dot(mine-forward*pace,normal);
                // A police car near by has a solid box to lean on; an opponent has nothing until it is loose.
                if(closing<=(m<6?1:.2f)||gap>.12f+closing*Step*3)continue;
                if(m<6){
                    var c=street13Cops[m];
                    // Driving into them is a crime; their driving into us is not.
                    if(Vector2.Dot(mine,normal)>4&&c.rammed<=0){c.rammed=3;Street13Crime(Street13HeatRam,2);}
                }else collide16RivalHit=Time.time;
                Collide16Loosen(m);
                Physics.SyncTransforms();
            }
        }

        // ------------------------------------------------------------ loose, then driving on
        // True while a body has this car: the lane figures follow it.
        bool Collide16Down(int m){
            if(collide16Slot[m]==0)return false;
            var s=crash8Cars[collide16Slot[m]-1];
            var p=s.body.position;
            var turn=s.body.rotation;
            var v=s.body.linearVelocity;
            if(m<6){
                var c=street13Cops[m];
                var map=new Vector2(p.x,-p.z);
                c.travel+=Vector2.Dot(map-c.map,c.forward);c.map=map;
                c.forward=Collide16Flat(turn,c.forward);
                c.speed=v.x*c.forward.x-v.z*c.forward.y;
                c.at=p+Vector3.up*.012f;c.turn=turn;
            }
            return true;
        }
        void Collide16Recover(float dt){
            for(int m=0;m<Collide16Movers;m++){
                if(collide16Slot[m]==0)continue;
                int k=collide16Slot[m]-1;
                var s=crash8Cars[k];
                bool gone=m<6?street13Cops[m]==null||!street13Cops[m].on:
                    m>=9?!Live23Rival(m-9,out _,out _,out _,out _):Side15Host.Market15Live==null||!Side15Host.Market15Live.Collide16Rival(m-6,out _,out _,out _,out _);
                if(gone){Collide16Drop(m);continue;}
                var p=s.body.position;
                if(float.IsNaN(p.x+p.y+p.z)||p.y<data.Height(new Vector2(p.x,-p.z))-2){
                    if(m<6){street13Cops[m].on=false;street13Cops[m].go.SetActive(false);}
                    Collide16Drop(m);continue;
                }
                Collide16Down(m);
                if(m>=9)Live23RivalPlace(m-9,new Vector2(p.x,-p.z),Collide16Flat(s.body.rotation,Vector2.up),SolidMap(s.body.linearVelocity).magnitude,s.wreck);
                else if(m>=6)Side15Host.Market15Live.Collide16RivalPlace(m-6,new Vector2(p.x,-p.z),
                    Collide16Flat(s.body.rotation,Vector2.up),SolidMap(s.body.linearVelocity).magnitude,s.wreck);
                s.unseen=0;
                if(s.wreck){
                    // A wreck police car is out of it, and goes when nobody is looking.
                    if(m<6&&(SolidMap(p)-shellMap).sqrMagnitude>200*200&&!Valley.Visible(p+Vector3.up,3.5f)){
                        street13Cops[m].on=false;street13Cops[m].go.SetActive(false);Collide16Drop(m);
                    }
                    continue;
                }
                float up=(s.body.rotation*Vector3.up).y;
                bool still=s.body.linearVelocity.sqrMagnitude<.5f&&s.body.angularVelocity.sqrMagnitude<.2f;
                collide16Still[m]=still?collide16Still[m]+dt:0;
                collide16Age[m]+=dt;
                if(up<.5f){
                    if(collide16Still[m]>1){s.wreck=true;if(m<6){street13Cops[m].speed=0;street13Cops[m].sent=false;}}
                    continue;
                }
                // A rival is not left lying half over and creeping for ever: after 12 s it is stood up again.
                if(!(up>.85f&&(collide16Still[m]>1||collide16Age[m]>7)||collide16Still[m]>3||m>=6&&collide16Age[m]>12))continue;
                Collide16Drop(m);
                if(m<6){
                    var c=street13Cops[m];
                    c.stuck=0;c.repath=Mathf.Min(c.repath,0);
                    Street13Place(c);
                }else if(m>=9)Live23RivalPlace(m-9,new Vector2(p.x,-p.z),Collide16Flat(s.body.rotation,Vector2.up),0,false);
                else Side15Host.Market15Live.Collide16RivalPlace(m-6,new Vector2(p.x,-p.z),Collide16Flat(s.body.rotation,Vector2.up),0,false);
            }
        }
        bool Collide16Wrecked(int m)=>collide16Slot[m]!=0&&crash8Cars[collide16Slot[m]-1].wreck;

        // ------------------------------------------------------------ nobody stays inside anybody
        bool Collide16Movable(in Collide16V v)=>v.kind==Collide16IsPolice||v.kind==Collide16IsRival||v.kind==Collide16IsTraffic&&!v.car.ride14;
        void Collide16Part(float dt){
            Collide16Rebuild();
            float most=7*dt+.01f;
            for(int i=0;i<collide16Count;i++){
                ref var a=ref collide16List[i];
                if(!Collide16Movable(in a))continue;
                int n=Collide16Near(a.map,7);
                for(int k=0;k<n;k++){
                    int j=collide16Found[k];
                    ref var b=ref collide16List[j];
                    bool both=Collide16Movable(in b);
                    // Each pair once; traffic is laid out clear of the kerbside cars.
                    if(j==i||both&&j<i||a.deck!=b.deck||a.kind==Collide16IsTraffic&&b.kind==Collide16IsParked)continue;
                    float gap=BoxGap(a.map,a.forward,a.length,a.width,b.map,b.forward,b.length,b.width,out var normal);
                    // Only the guest's chassis can confirm contact with its mirrored car.
                    if(a.kind==Collide16IsTraffic&&gap<=Rage27Contact&&b.kind==Collide16IsPlayer)
                        Rage27Hit(a.car,Vector2.Dot(a.velocity-b.velocity,normal),Vector2.Dot(b.velocity,-normal));
                    if(gap<=Rage27Contact&&a.kind==Collide16IsTraffic&&b.car!=null)
                        NpcHit440(a.car,b.car,a.velocity,b.velocity,normal);
                    if(gap>-.07f)continue;
                    if(a.kind==Collide16IsTraffic&&b.kind==Collide16IsTraffic&&gap<-.25f&&Vector2.Dot(a.velocity-b.velocity,normal)>Collide16Hard
                            &&a.car.crash8==0&&b.car.crash8==0){
                        // Apart first: two bodies born inside each other only squeeze and wedge.
                        Collide16Shove(ref a,normal*(gap*.5f));Collide16Shove(ref b,-normal*(gap*.5f));
                        float closing=Vector2.Dot(a.velocity-b.velocity,normal);
                        a.car.speed=a.velocity.magnitude;b.car.speed=b.velocity.magnitude;   // the shove slowed them
                        if(Crash8Wake(a.car)&&Crash8Wake(b.car))Collide16Effects(crash8Cars[a.car.crash8-1].body.position,normal,closing);
                        continue;
                    }
                    float push=Mathf.Min(-gap-.04f,most);
                    Collide16Shove(ref a,-normal*(both?push*.5f:push));
                    if(both)Collide16Shove(ref b,normal*(push*.5f));
                }
            }
        }
        void Collide16Shove(ref Collide16V v,Vector2 by){
#if AMHERST_TESTS
            if(log79!=null){
                if(v.kind==Collide16IsTraffic)v.car.shoved79=Time.frameCount;
                else shoved79[v.index]=Time.frameCount;
            }
#endif
            v.map+=by;
            if(v.kind==Collide16IsTraffic){
                if(v.car.crash8!=0)return;
                v.car.crash8Blend=Vector2.ClampMagnitude(v.car.crash8Blend+by,5);
                v.car.lane+=by;v.car.speed=Mathf.Min(v.car.speed,1);
            }else if(v.kind==Collide16IsPolice)street13Cops[v.index].map+=by;
            else if(v.index>=9)Live23RivalShove(v.index-9,by);
            else Side15Host.Market15Live?.Collide16RivalShove(v.index-6,by);
        }

        // Once a frame, after everyone has moved.
        internal void Collide16Frame(float dt){
            if(car==null||data==null)return;
            if(Collide16Live&&dt>0){
#if AMHERST_TESTS
                long began=Stopwatch.GetTimestamp();
#endif
                Collide16Recover(dt);
                Collide16Part(dt);
#if AMHERST_TESTS
                collide16Spent+=Stopwatch.GetTimestamp()-began;
                double ms=collide16Spent*1000.0/Stopwatch.Frequency;
                collide16CostSum+=ms;collide16CostFrames++;
                if(ms>collide16CostWorst)collide16CostWorst=ms;
                if(ms>.4)collide16CostOver++;
#endif
            }
#if AMHERST_TESTS
            collide16Spent=0;
#endif
        }
        void Collide16Reset(){
            for(int m=0;m<Collide16Movers;m++){
                collide16Slot[m]=0;collide16PassKey[m]=0;collide16Still[m]=collide16Age[m]=collide16Jam[m]=collide16Back[m]=collide16Stall[m]=0;
                collide16Try[m]=0;collide16InWay[m]=null;collide16Way[m]=default;collide16Lane[m]=0;
            }
            collide16Stamp=-1;collide16RivalHit=-99;
        }

        // ------------------------------------------------------------ traffic
        // Police cars, opponents and mission cars ahead: brake as for a guest.
        // ------------------------------------------------------------ making way for a stuck rival
        static bool Collide16MakesWay(Neighbor c)=>c.collide16Uid==c.uid&&(c.collide16For!=0||c.collide16Back>0);
        // Every car by a stuck rival, on the road it drives and going along it or against it, pulls over to its own kerb.
        internal void Collide16RivalMakeWay(int n){
            var at=collide16At[6+n];var way=collide16Way[6+n];
            if(way==default)return;
#if AMHERST_TESTS
            long began=Stopwatch.GetTimestamp();
#endif
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                if(c.crash8!=0||c.deck!=null||c.ride14||Mathf.Abs(Vector2.Dot(c.forward,way))<.6f)continue;
                var rel=c.lane-at;
                float ahead=Vector2.Dot(rel,way);
                if(ahead<-6||ahead>25||Mathf.Abs(rel.x*way.y-rel.y*way.x)>9)continue;
                if(c.collide16Uid!=c.uid){c.collide16Uid=c.uid;c.collide16Over=c.collide16Back=0;c.collide16For=0;}
                if(c.collide16For==0){
                    c.collide16Since=0;
                    // Move the whole row away from the rival so each driver has steering room.
                    if(c.speed<.2f&&Vector2.Dot(c.forward,way)<0)c.collide16Back=8;
                }
                c.collide16For=n+1;
            }
#if AMHERST_TESTS
            collide16Spent+=Stopwatch.GetTimestamp()-began;
#endif
        }
        // Still there: the nearest car in its way that has room behind backs up 12 m.
        internal bool Collide16RivalGiveUp(int n){
            var at=collide16At[6+n];var way=collide16Way[6+n];
            Neighbor best=null;float near=25;
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                if(c.crash8!=0||c.deck!=null||c.ride14||c.curving)continue;
                var rel=c.lane-at;
                float ahead=Vector2.Dot(rel,way);
                if(ahead<-2||ahead>=near||Mathf.Abs(rel.x*way.y-rel.y*way.x)>4.5f||!Collide16BehindFree(c,1.5f))continue;
                near=ahead;best=c;
            }
            if(best==null)return false;
            if(best.collide16Uid!=best.uid){best.collide16Uid=best.uid;best.collide16Over=0;best.collide16For=0;}
            best.collide16Back=12;
            return true;
        }
#if AMHERST_TESTS
        internal void Side15ProbeCostStart(){collide16CostSum=collide16CostWorst=0;collide16CostFrames=collide16CostOver=0;}
        internal string Side15ProbeCost()=>FormattableString.Invariant($"mean={(collide16CostFrames>0?collide16CostSum/collide16CostFrames:0):F3}ms worst={collide16CostWorst:F3}ms frames={collide16CostFrames} over 0.4ms={collide16CostOver}");
        // A test: a rival at 'at' heading 'way' asks the car in front of it to give up its place.
        internal bool Side15ProbeGiveUp(Vector2 at,Vector2 way){collide16At[6]=at;collide16Way[6]=way;bool asked=Collide16RivalGiveUp(0);collide16Way[6]=default;return asked;}
        internal Vector2 Side15ProbeStandNow(int i)=>side15ProbeStands[i].lane;
#endif
        // Making way never takes a car into a rival, a police car or the player.
        bool Collide16NotInto(Neighbor c,Vector2 from,Vector2 to){
            Collide16Build();
            float length=BodyLength(c),width=BodyWidth(c);
            for(int i=0;i<collide16Count;i++){
                ref var e=ref collide16List[i];
                if(e.kind==Collide16IsTraffic||e.kind==Collide16IsParked||e.deck!=c.deck||(e.map-to).sqrMagnitude>64)continue;
                float gap=BoxGap(to,c.forward,length,width,e.map,e.forward,e.length,e.width,out _);
                if(gap<.15f&&gap<BoxGap(from,c.forward,length,width,e.map,e.forward,e.length,e.width,out _))return false;
            }
            return true;
        }
        bool Collide16BehindFree(Neighbor c,float step){
            var next=c.lane-c.forward*step;
            float length=BodyLength(c),width=BodyWidth(c);
            if(!Collide16NotInto(c,c.lane,next)||ParkedHitsCar(next,c.forward,length,width)||town.InBuilding(next-c.forward*(length*.5f)))return false;
            for(int i=0;i<traffic.Count;i++){
                var o=traffic[i];
                if(o!=c&&o.deck==c.deck&&(o.lane-next).sqrMagnitude<64&&Overlap(next,c.forward,length,width,o.lane,o.forward,BodyLength(o),BodyWidth(o)))return false;
            }
            for(int w=0;w<Valley.WalkerCount&&w<Valley.Walkers.Length;w++)
                if(Overlap(next,c.forward,length+.6f,width+.6f,Valley.Walkers[w].map,c.forward,.6f,.6f))return false;
            return BoxGap(next,c.forward,length,width,shellMap,shellForward,shellLength,shellWidth,out _)>.3f;
        }
        // After the lane pose is set: the move over to the kerb, the backing up, and the way back.
        void Collide16Aside(Neighbor c,float meters,float dt,bool released){
            if(c.collide16Uid!=c.uid)return;
            if(c.collide16For!=0){
                int n=c.collide16For-1;var at=collide16At[6+n];var way=collide16Way[6+n];
                c.collide16Since+=dt;
                // Until the rival is past, or has gone, or there is no more race.
                if(way==default||Vector2.Dot(c.lane-at,way)<-7||(c.lane-at).sqrMagnitude>50*50||c.collide16Since>30)c.collide16For=0;
            }
            // The front row pulls forward. The facing row backs out of its way.
            if(released&&c.collide16For!=0&&meters==0&&c.collide16Back<=0&&c.collide16Since<6&&
                !c.curving&&!c.held&&c.walk12Hit<=0&&c.waitReason62!="walker"&&
                Vector2.Dot(c.forward,collide16Way[5+c.collide16For])>.6f){
                float step=dt*Mathf.Min(1.4f,c.collide16Since*2);
                var next=c.at18+c.Facing*step;
                if(!Obstacle22(c,next,c.Facing,true)&&Collide16NotInto(c,c.at18,next)&&
                    !ParkedHitsCar(next,c.Facing,BodyLength(c),BodyWidth(c))&&!town.InBuilding(next+c.Facing*(BodyLength(c)*.5f))){
                    meters=step;MoveCar(c,step);PoseCar(c);
                }
            }
            var right=new Vector2(-c.forward.y,c.forward.x);
            float over=0;
            if(c.collide16For!=0&&RoadNear(c.lane,out var road))
                over=Mathf.Clamp(road.width-BodyWidth(c)*.5f-.2f-Vector2.Dot(c.lane-road.point,right),0,1.2f);
            else if(c.collide16For!=0)over=c.collide16Over;
            if(c.collide16Over!=over){
                // The target can move to the curb only as the wheels roll.
                float roll=c.collide16Back>0?Mathf.Min(c.collide16Back,1.5f*dt):meters;
                float next=Mathf.MoveTowards(c.collide16Over,over,roll*.45f);
                var to=c.lane+right*next;
                bool free=!ParkedHitsCar(to,c.forward,BodyLength(c),BodyWidth(c))&&Collide16NotInto(c,c.lane+right*c.collide16Over,to);
                for(int i=0;i<traffic.Count&&free;i++){
                    var o=traffic[i];
                    if(o!=c&&o.deck==c.deck&&(o.lane-to).sqrMagnitude<64&&(o.lane-to).sqrMagnitude<(o.lane-c.lane-right*c.collide16Over).sqrMagnitude)
                        free=!Overlap(to,c.forward,BodyLength(c),BodyWidth(c),o.lane,o.forward,BodyLength(o),BodyWidth(o));
                }
                if(free)c.collide16Over=next;
            }
            c.lane+=right*c.collide16Over;
            if(c.collide16Back>0&&meters<=0&&c.speed<.1f){
                if(c.curving||!Reverse86(c,ref c.collide16Back,dt,c.collide16Over,1.5f))c.collide16Back=0;
            }
        }

        void Collide16Traffic(Neighbor self,Vector2 lane,Vector2 dir,Overpasses.Deck level,ref float following,ref bool wait){
            if(Collide16MakesWay(self)){
                // It creeps to the kerb, then stands there.
                if(self.collide16Back>0||self.collide16Since>3)wait=true;
                else following=Mathf.Min(following,2);
            }
            if(!Collide16Live||level!=null)return;
#if AMHERST_TESTS
            long began=Stopwatch.GetTimestamp();
#endif
            Collide16Build();
            for(int i=0;i<collide16Count;i++){
                ref var e=ref collide16List[i];
                if(e.kind!=Collide16IsPolice&&e.kind!=Collide16IsRival&&!(e.kind==Collide16IsOther&&e.key<300))continue;
                var rel=e.map-lane;
                float ahead=Vector2.Dot(rel,dir);
                float aside=Mathf.Abs(rel.x*dir.y-rel.y*dir.x);
                if(ahead<=0||ahead>30||aside>2.1f)continue;
                // A rival that faces this car and gets nowhere is not waited for where there is room beside it.
                if(e.kind==Collide16IsRival&&collide16Stall[e.index]>2&&Vector2.Dot(e.forward,dir)<0
                    &&aside>.5f*(BodyWidth(self)+e.width*Mathf.Abs(Vector2.Dot(e.forward,dir))+e.length*Mathf.Abs(e.forward.x*dir.y-e.forward.y*dir.x))+.1f)continue;
                float lead=Mathf.Max(0,Vector2.Dot(e.velocity,dir));
                following=Mathf.Min(following,QueueSpeed(ahead,lead));
                if(ahead<9&&lead<1){wait=true;self.waitReason62="police or opponent";self.waitUid62=0;}
            }
#if AMHERST_TESTS
            collide16Spent+=Stopwatch.GetTimestamp()-began;
#endif
        }
        // A traffic car's step into one of them: stop short, or if it comes too fast, hit.
        bool Collide16Blocks(Neighbor self,Vector2 next,Vector2 dir){
            if(!Collide16Live||self.deck!=null)return false;
            Collide16Build();
            int n=Collide16Near(next,8);
            for(int k=0;k<n;k++){
                int i=collide16Found[k];
                ref var e=ref collide16List[i];
                if(e.kind!=Collide16IsPolice&&e.kind!=Collide16IsRival&&e.kind!=Collide16IsOther)continue;
                float length=BodyLength(self),width=BodyWidth(self);
                float gap=BoxGap(next,dir,length,width,e.map,e.forward,e.length,e.width,out var normal);
                if(gap>.15f||gap>=BoxGap(self.lane,dir,length,width,e.map,e.forward,e.length,e.width,out _)-.0002f)continue;
                float closing=Vector2.Dot(dir*self.speed-e.velocity,normal);
                if(closing>Collide16Hard&&e.kind!=Collide16IsOther&&Collide16Loosen(e.index)!=null&&Crash8Wake(self))
                    Collide16Effects(crash8Cars[self.crash8-1].body.position,normal,closing);
                return true;
            }
            return false;
        }
    }

    public sealed partial class Side15Host
    {
        // A race opponent, while there is one that this game drives.
        internal bool Collide16Rival(int i,out Vector2 map,out Vector2 forward,out float pace,out int shape){
            var r=side15Rival[i];
            bool on=side15RaceOn&&r!=null&&side15Game!=null&&!side15Game.Coop16Racing(side15Race);
            map=on?r.map:default;forward=on?r.forward:Vector2.up;pace=on?r.speed:0;shape=on?r.shape%6:0;
            return on;
        }
        internal void Collide16RivalPlace(int i,Vector2 map,Vector2 forward,float pace,bool wreck){
            var r=side15Rival[i];
            r.travel+=Vector2.Dot(map-r.map,forward);
            r.steer79=default;
            r.map=map;r.forward=forward;r.speed=r.wasSpeed=pace;
            if(wreck)r.done=true;
            var path=side15Race>=0?side15RacePath[side15Race]:null;
            if(path!=null&&path.Count>1&&!wreck)
                r.along=Side15GateAlong(path,side15PathCum,side15GateAlong,side15GateCount,r.gate,map,out r.pathIndex);
        }
        internal void Collide16RivalShove(int i,Vector2 by){side15Rival[i].map+=by;}
        internal bool Collide16ProbeRival(int i,out Vector2 map,out Vector2 forward,out int shape)=>Collide16Rival(i,out map,out forward,out _,out shape);
    }

    public sealed partial class Homecoming
    {
        // The opponents' side of it (Side15Races.cs).
        internal bool Collide16RivalDown(int i)=>Collide16Live&&collide16Slot[6+i]!=0;
        // How long this rival has got nowhere; nothing once it gets on again.
        internal void Collide16RivalStall(int i,float seconds){
            collide16Stall[6+i]=seconds;
            if(seconds<=0)collide16Try[6+i]=0;
        }
        // Back off, touching or not, and then take the other side.
        internal int PassSide86(int i)=>collide16Try[6+i];
        internal void Collide16RivalEscape(int i,int tries){
            int m=6+i;
            int was=collide16Try[m]!=0?collide16Try[m]:collide16PassSide[m]!=0?collide16PassSide[m]:-1;
            collide16Try[m]=-was;collide16PassKey[m]=0;collide16Jam[m]=0;
            collide16Back[m]=1.5f;
        }
        // Let the driver shift into reverse instead of forcing a backward step.
        internal bool Blocked79(int m){
            if(collide16Back[m]<=0)return false;
            collide16Back[m]=0;
            return true;
        }
#if AMHERST_TESTS
        // For a failed check: how a loose rival lies.
        internal string Collide16RivalLies(int i)=>collide16Slot[6+i]==0?""
            :$" up={(crash8Cars[collide16Slot[6+i]-1].body.rotation*Vector3.up).y:F2} for={collide16Age[6+i]:F1}s";
        // Holds a loose rival leaning over and creeping.
        internal void Side15ProbeLean(int i){
            if(collide16Slot[6+i]==0)return;
            var body=crash8Cars[collide16Slot[6+i]-1].body;
            var ahead=Vector3.ProjectOnPlane(body.rotation*Vector3.forward,Vector3.up).normalized;
            body.rotation=Quaternion.AngleAxis(42,ahead)*Quaternion.LookRotation(ahead);
            body.linearVelocity=ahead*1.5f;body.angularVelocity=Vector3.zero;
        }
#endif
        // Beside the rival, and a little further on: where it aims.
        internal void Collide16RivalCourse(int i,Vector2 at,Vector2 way,Vector2 aim,Vector2 aimWay){
            collide16Course[6+i]=at;collide16Way[6+i]=way;collide16Aim[6+i]=aim;collide16AimWay[6+i]=aimWay;
        }
        // The traffic car in a rival's way, taken out only where nobody can see it go.
        internal bool Collide16RivalRetire(int i){
            var c=collide16InWay[6+i];
            if(c==null||c.ride14||c.crash8!=0||!Side15Hidden(c.lane)||!traffic.Remove(c))return false;
            collide16InWay[6+i]=null;collide16Stamp=-1;
            return true;
        }
        internal void Collide16RivalSteer(int i,Vector2 map,Vector2 forward,float pace,int shape,ref float want,ref Vector2 target){
            collide16At[6+i]=map;
            if(!Collide16Live)return;
            // On the course: pick a lane across it. Home and heading for the kerb: as the police steer.
            if(collide16Way[6+i]!=default)Collide16Weave(6+i,map,pace,Valley.CarLength[shape%6],Valley.CarWidth[shape%6],ref want,ref target);
            else Collide16Steer(6+i,map,forward,pace,Valley.CarLength[shape%6],Valley.CarWidth[shape%6],true,14,ref want,ref target);
        }
        internal bool Collide16RivalMove(int i,Vector2 map,ref Vector2 next,Vector2 forward,ref float pace,int shape)=>
            !Collide16Live||Collide16Move(6+i,map,ref next,forward,ref pace,Valley.CarLength[shape%6],Valley.CarWidth[shape%6]);
        internal void Collide16RivalPose(int i,ref Vector3 position,ref Quaternion turn){
            if(!Collide16RivalDown(i))return;
            var body=crash8Cars[collide16Slot[6+i]-1].body;
            position=body.position+Vector3.up*.012f;turn=body.rotation;
        }
    }

    [DefaultExecutionOrder(90)]
    public sealed class Collide16Host:MonoBehaviour
    {
        static Collide16Host collide16Live;
        bool collide16Fault;
#if AMHERST_TESTS
        bool collide16Probed;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Collide16Boot(){
            if(collide16Live!=null)return;
            if(Valley.Failed("collide16")&&!Valley.Probe("-collide16Probe"))return;
            var go=new GameObject("Collide16");
            DontDestroyOnLoad(go);
            collide16Live=go.AddComponent<Collide16Host>();
            if(!Valley.Failed("collide16"))Debug.Log("AMHERST collide16 ready: police, rivals, traffic");
        }

        void Update(){
            var game=Homecoming.Game;
            if(game==null||!game.Side15Alive)return;
#if AMHERST_TESTS
            if(!collide16Probed&&Valley.Has("-collide16Probe")){
                var side=Side15Host.Market15Live;
                if(side==null||!side.Side15JumpsReady)return;
                collide16Probed=true;
                game.Collide16BeginProbe();
            }
#endif
            if(collide16Fault)return;
            try{game.Collide16Frame(Valley.Paused?0:Valley.Dt);}
            catch(System.Exception e){
                collide16Fault=true;
                Debug.LogException(e);
                Valley.Disable("collide16",e.GetType().Name+": "+e.Message);
            }
        }
        void OnDestroy(){if(collide16Live==this)collide16Live=null;}
    }
}
