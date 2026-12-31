using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;
using Debug=UnityEngine.Debug;

// Sprint 10 traversal: a kinematic capsule for the player on top of the surfaces
// that are already there (terrain, walks, porches, the solid8 shapes, bridge
// decks). Gravity, ground snap, step up, sliding, jumping, falling, vaulting,
// climbing, hanging. -nomove10 brings back the old walk. The scripted walk
// checks never run it (testing without -moveProbe).
namespace Amherst
{
    public sealed partial class Homecoming
    {
        enum M10{Ground,Air,Land,Roll,Stagger,Vault,Mantle,Hang,Lower,Limp,Swim}

        const float M10Radius=.24f,M10Step=.42f,M10Gravity=9.81f;
        const float M10WalkSpeed=1.6f,M10JogSpeed=3.6f,M10SprintSpeed=6.9f;

        // A rag doll, when the system that makes one is present (Rag10).
        partial void Move10Ragdoll(Vector3 velocity,ref bool handled);

        bool move10Known,move10On,move10Live,move10Scripted;
        M10 m10State;
        float m10Y,m10ViewY,m10CamY,m10CamSpeed,m10Vy,m10Peak,m10Time,m10Length,m10Buffer,m10Coyote;
        float m10Impact,m10Fall,m10Stuck,m10SafeWait,m10SafeY,m10Speed;
        Vector2 m10Vel,m10Last,m10Safe,m10From,m10To,m10Dir;
        float m10FromY,m10ToY,m10TopY,m10Depth;
        Vector3 m10Edge,m10LandPoint,m10Palm;
        bool m10HasSafe,m10Over,m10Refused,m10HasPalm,m10NoHands;
        int m10Resets,m10Jumps,m10Vaults,m10Mantles,m10Refusals,m10Ragdolls;
        float m10LastLandFall;M10 m10LastLandKind;
        // What the keys (or the probe) ask for this frame.
        Vector2 m10InDir;bool m10InRun,m10InJump,m10InDrop,m10InJog;

        bool Move10On{get{
            if(!move10Known){move10Known=true;move10On=!Valley.Off("move10")&&(!testing||Valley.Probe("-start72Probe")||Valley.Probe("-switch30Probe")||Valley.Has("-moveProbe")||Valley.Has("-play308Probe")||Valley.Has("-playGifs308")||Valley.Has("-moveGifs")||Valley.Has("-store30Probe")||Valley.Has("-town84Probe")||Valley.Has("-guns30Coop")||Valley.Has("-fight30Probe")||Valley.Has("-swim30Probe")||Valley.Has("-pieces33Probe")||Valley.Has("-pad16Probe")||Valley.Has("-guns27Probe")||Valley.Has("-arms30Probe")||Valley.Has("-wheel70Probe")||Valley.Has("-swim21Probe")||Valley.Has("-rooms19Probe")||Valley.Has("-height27Probe")||Valley.Has("-lake27Probe")||Valley.Has("-seenCoop")||Valley.Has("-shotsCoop")||Valley.Has("-lawCoop")||Valley.Has("-sceneCoop")||Valley.Probe("-hoops21Probe")||Valley.Probe("-shelter28Probe")||Valley.Has("-shelter28Coop"));}
            return move10On;
        }}
        bool Move10Active=>move10Live&&walking&&Move10On;
        bool Move10Busy=>Coop29Guest!=null?(Move10Limp||Coop29Guest.pose.pose>=9&&Coop29Guest.pose.pose<=15):Move10Active&&m10State!=M10.Ground;

        // ---------------------------------------------------------------- shapes near the player
        readonly Solid8Shape[] m10Near=new Solid8Shape[768];
        readonly Solid8Shape[] m10Mobile=new Solid8Shape[96];
        int m10Count,m10MobileCount;
        Vector2 m10GatherAt=new Vector2(1e9f,0);

        Solid8Shape Move10Car(Vector2 c,Vector2 forward,float width,float length){
            var s=m10Mobile[m10MobileCount]??=new Solid8Shape{source=Solid8Source.Car,walk=M10Radius};
            m10MobileCount++;
            s.c=c;s.axis=new Vector2(-forward.y,forward.x);s.hx=width*.5f-.04f;s.hz=length*.5f-.05f;
            float g=data.Height(c);s.y0=g-.2f;s.y1=g+1.5f;
            return s;
        }
        Solid8Shape m10Block;bool m10HasBlock;float m10CamSlow;
        void Move10ParkedCar(Vector2 p,float reach){
            if(Summon124Moving)return;
            if((parked-p).sqrMagnitude>=(reach+4)*(reach+4))return;
            BoltwoodSupport.Pose pose=default;
            bool onSite=InteriorAt(parked,parkedInterior,out pose);
            if(BoltwoodBelow!=boltwoodParked&&!BoltwoodApproach.AcrossMouth(boltwoodPose.Surface,pose.Surface))return;
            var nose=Direction(parkedHeading);
            var own=MissionBus56?Move10Car(parked,nose,Valley.CarWidth[DrivenShape56],Valley.CarLength[DrivenShape56]):
                Move10Car(parked+nose*OwnOffset78,nose,OwnWidth78,OwnLength78);
            if(onSite){own.y0=pose.Height-.2f;own.y1=pose.Height+1.5f;}
            m10Near[m10Count++]=own;
        }
        bool Move321Ready(Vector2Int key){
            if(!solid8.cells.TryGetValue(key,out var cell))return false;
            // The street can finish after the block was published.
            var yard=kerbside?.Standing30(key);
            return yard==null||!yard.done||cell.street==yard&&cell.props==yard.placed.Count+1;
        }
        void Move10Gather(Vector2 p,float reach){
            m10Count=0;m10MobileCount=0;m10GatherAt=p;
            if(BoltwoodBelow){
                Move10ParkedCar(p,reach);
                return;
            }
            Door149Split("step setup");
            town.Move10Around(player);
            Door149Split("walk and floor grids");
            if(solid8!=null){
                // A ledge can belong to the next cell while our own cell is already live.
                var corner=Vector2.one*reach;
                var first=WorldData.Cell(p-corner);
                var last=WorldData.Cell(p+corner);
                var beside=new Vector2Int(first.x,last.y);
                var below=new Vector2Int(last.x,first.y);
                if(!solid8.cells.ContainsKey(first)||first!=last&&(!solid8.cells.ContainsKey(last)||
                    !solid8.cells.ContainsKey(beside)||!solid8.cells.ContainsKey(below)))Solid8Ensure(p,reach);
                // An older copy still carries the walker while the worker gathers the new one.
                else if(!Move321Ready(first)||first!=last&&(!Move321Ready(last)||
                    !Move321Ready(beside)||!Move321Ready(below)))Solid8Ensure(p,reach,1);
                Door149Split("solid cell lookup and ensure");
                int found=solid8.Query(p,reach,solid8Found);
                Door149Split("solid query");
                for(int i=0;i<found&&m10Count<m10Near.Length-m10Mobile.Length;i++){
                    var s=solid8Found[i];
                    float r=s.Reach+reach;
                    if((s.c-p).sqrMagnitude<r*r)m10Near[m10Count++]=s;
                }
                for(int i=0;i<solid8ParkedCount&&m10Count<m10Near.Length-m10Mobile.Length;i++)
                    if((solid8Parked[i].c-p).sqrMagnitude<(reach+4)*(reach+4))m10Near[m10Count++]=solid8Parked[i];
            }
            Door149Split("solid and parked shapes");
            // The woods shelter's standing posts and walls: the map's own shapes know nothing of it.
            Shelter28Gather(p,reach);
            // The probe's own wall, where the town offers none of the height asked for.
            if(m10HasBlock&&m10Count<m10Near.Length)m10Near[m10Count++]=m10Block;
            m10Count=Factions28Shapes(p,reach,m10Near,m10Count);
            Door149Split("shelter and faction shapes");
            // The player's own car, and cars on the road.
            Move10ParkedCar(p,reach);
            if(Valley.Cars!=null)for(int i=0;i<Valley.CarCount&&m10MobileCount<m10Mobile.Length&&m10Count<m10Near.Length;i++){
                var c=Valley.Cars[i];
                if((c.map-p).sqrMagnitude<(reach+4)*(reach+4)&&(c.map-parked).sqrMagnitude>1)
                    m10Near[m10Count++]=Move10Car(c.map,Direction(c.heading),c.width>1?c.width:1.9f,c.length>2?c.length:4.4f);
            }
        }
        // May be climbed and stood on. Houses, trees, poles and shelters may not.
        static bool Move10Climbable(Solid8Shape s)=>s.source==Solid8Source.Car||s.source==Solid8Source.Rail||s.source==Solid8Source.Mesh
            ||s.source==Solid8Source.Porch||s.source==Solid8Source.Prop||s.source==Solid8Source.Mailbox;
        // The height of a shape above a point: cars have a bonnet and boot lower than the roof.
        float Move10Height(Solid8Shape s,Vector2 p){
            if(s.source!=Solid8Source.Car)return s.y1;
            var d=p-s.c;
            float along=Mathf.Abs(d.y*s.axis.x-d.x*s.axis.y);
            return s.y1-1.5f+(along>s.hz*.52f?.94f:1.45f);
        }
        // ---------------------------------------------------------------- the ground
        // The surface the game itself puts a person on: deck, walk, porch floor or grass.
        // A step asks for the same few points several times and the walk surface is a search, so the last are kept.
        readonly Vector2[] m10AskedAt=new Vector2[8];readonly float[] m10Asked=new float[8];int m10AskNext,m10AskCount;
        float Move10Base(Vector2 p){
            if(Move10Active&&town.FortBelow(p,m10Y,out float bottom))return bottom;
            if(BoltwoodAt(p,out var site))return site.Height;
            var deck=data.spans.At(p);
            if(deck!=null&&floor==deck)return data.spans.Position(p,deck,Mathf.Abs(deck.Across(p))>deck.carriageway*.5f?.19f:0).y;
            for(int i=0;i<m10AskCount;i++)if(m10AskedAt[i].x==p.x&&m10AskedAt[i].y==p.y)return m10Asked[i];
            long began=Stopwatch.GetTimestamp();
            town.move10Fast=true;
            float h=data.Height(p)+Mathf.Max(Mathf.Max(FrontDeck(p),town.WalkLift(p)),Shelter28Lift(p));
            town.move10Fast=false;
            m10TBase+=Stopwatch.GetTimestamp()-began;m10NBase++;
            m10AskedAt[m10AskNext]=p;m10Asked[m10AskNext]=h;
            m10AskNext=(m10AskNext+1)&7;m10AskCount=Mathf.Min(8,m10AskCount+1);
            return h;
        }
        float Move10Base(Vector2 p,float near){
            float h=Move10Base(p);
            // A floor far overhead (a balcony) is not something to walk into.
            return h-near>2.7f?data.Height(p):h;
        }
        // Skip distant shapes before computing a contact normal for every sample along a climb.
        static bool Move10Near56(Solid8Shape s,Vector2 p,float margin){
            float reach=(s.circle?s.r:s.hx+s.hz)+margin;
            return Mathf.Abs(s.c.x-p.x)<=reach&&Mathf.Abs(s.c.y-p.y)<=reach;
        }
        // The highest thing at p, within 'spread' of it, no higher than 'most'.
        float Move10Top(Vector2 p,float near,float most,float spread){
            float top=Move10Base(p,near);
            if(top>most)top=data.Height(p);
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(!Move10Climbable(s)||!Move10Near56(s,p,spread)||s.Distance(p,out _)>spread)continue;
                float h=Move10Height(s,p);
                if(h>top&&h<=most)top=h;
            }
            return top;
        }
        long m10TBase,m10TBlocked,m10THouse;int m10NBase,m10NBlocked,m10NHouse;
        long m10Apron58;
        Vector2 m10BlockedAt58;
        long m10Longest58;
        bool Move10Blocked(Vector2 p,float margin){
            if(Move10Active&&town.FortBelow(p,m10Y,out _))return false;
            if(Wreck31Blocked(p)||BoltwoodFootBlocked(p,margin))return true;
            if(BoltwoodAt(p,out _))return false;
            long began=Stopwatch.GetTimestamp();
            town.swim21Pass=Swim21On;
            town.Move277Start(began);
            bool hit=town.Blocked(p,margin);
            town.Move277Split(0);
            town.swim21Pass=false;
            if(hit){
                long door=Stopwatch.GetTimestamp();
                hit=!Rooms19Apron(p);
                m10Apron58+=Stopwatch.GetTimestamp()-door;
            }
            long elapsed=Stopwatch.GetTimestamp()-began;
            if(elapsed>m10Longest58){m10Longest58=elapsed;m10BlockedAt58=p;}
            m10TBlocked+=elapsed;m10NBlocked++;
            return hit;
        }
        bool Move10House(Vector2 p,float margin){
            if(BoltwoodAt(p,out _))return false;
            Door149Split("house approach");
            long began=Stopwatch.GetTimestamp();
            bool hit=Move10House1(p,margin);
            m10THouse+=Stopwatch.GetTimestamp()-began;m10NHouse++;
            Door149Split("house scan");
            return hit;
        }
        bool Move10House1(Vector2 p,float margin){
            var cell=WorldData.Cell(p);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
#if AMHERST_TESTS
                long read=door149Timing?Stopwatch.GetTimestamp():0;
#endif
                var list=town.Step162Houses(cell+new Vector2Int(x,y),p);
#if AMHERST_TESTS
                if(door149Timing)step162Reads+=Stopwatch.GetTimestamp()-read;
#endif
                if(list==null)continue;
                for(int i=0;i<list.Count;i++){
                    var f=list[i];
                    if(Mathf.Abs(p.x-f.center.x)>40||Mathf.Abs(p.y-f.center.y)>40)continue;
                    // Trunk squares and parked cars share the list with the buildings.
                    if((f.poly==null||f.poly.Length==0)&&(f.half.x<.6f&&f.half.y<.6f||f.half.x<1.4f&&f.half.y>2&&f.half.y<3))continue;
#if AMHERST_TESTS
                    step162Tests++;
#endif
                    if(!f.Contains(p,margin,true))continue;
                    Door149Split("house scan");
                    bool blocked=!Rooms19Apron(p);
                    Door149Split("house apron");
                    return blocked;
                }
            }
            return false;
        }
        bool Move10Supported(Vector2 p,float y,float spread){
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(Move10Climbable(s)&&s.Distance(p,out _)<spread&&Move10Height(s,p)<=y+.06f)return true;
            }
            return false;
        }
        // May a person with their feet at y be at p?
        bool Move10Legal(Vector2 p,float y){
            if(BoltwoodFootBlocked(p,M10Radius))return false;
            if(BridgeBarrier(p,M10Radius))return false;
            if(floor!=null&&!floor.Contains(p))return data.spans.At(p)==null&&!Move10Blocked(p,M10Radius);
            if(!Move10Blocked(p,M10Radius))return true;
            // Over or on top of a fence, wall or car that the walking rules fence off.
            return Move10Supported(p,y,M10Radius+.06f)&&!Move10House(p,.16f);
        }
        static bool Move10Above(Solid8Shape s,float y)=>s.y0>y+1.7f;
        bool Move10Blocks(Solid8Shape s,Vector2 p,float y,float step){
            if(Move10Above(s,y))return false;
            if(!Move10Climbable(s))return s.y1>y+.4f;
            return Move10Height(s,p)>y+step;
        }
        // Where a move from 'at' by 'move' ends: turned along whatever stands in the way.
        Vector2 Move10Slide(Vector2 at,Vector2 move,float y,float step,out bool hit){
            var p=Move10Push(at,move,y,step,out hit);
            // Caught or turned: take the face of all that is touched as one (Walk12Slide.cs).
            if(hit&&Walk12Along(m10Near,m10Count,at,move,true,y,step,out var along)){
                var q=Move10Push(at,along,y,step,out _);
                if((q-at).sqrMagnitude>move.sqrMagnitude*.01f)return q;
            }
            return p;
        }
        Vector2 Move10Push(Vector2 at,Vector2 move,float y,float step,out bool hit){
            hit=false;
            var next=at+move;
            for(int pass=0;pass<3;pass++){
                bool turned=false;
                for(int i=0;i<m10Count;i++){
                    var s=m10Near[i];
                    if(!Move10Near56(s,next,s.walk))continue;
                    float then=s.Distance(next,out _);
                    if(then>=s.walk||!Move10Blocks(s,next,y,step))continue;
                    // A car can overlap us. Allow sliding out without demanding the whole gap in one step.
                    float now=s.Distance(at,out var normal),keep=Solid8Keep(s,now);
                    if(then>=keep-.0005f)continue;
                    float into=Vector2.Dot(next-at,normal),room=now-keep;
                    if(into< -room){next+=normal*(-room-into);turned=true;hit=true;}
                }
                if(!turned)break;
            }
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(!Move10Near56(s,next,s.walk))continue;
                float then=s.Distance(next,out _);
                if(then>=s.walk||!Move10Blocks(s,next,y,step))continue;
                if(then<Solid8Keep(s,s.Distance(at,out _))-.004f){hit=true;return at;}
            }
            return next;
        }
        bool Move10People(Vector2 to){
            if(!valleyOn)return false;
            bool blocked=false;
            if(On(Valley.Sys.Folk))try{FolkWalkBlocked(player,to,ref blocked);}catch(Exception e){Fault(Valley.Sys.Folk,e);}
            if(!blocked&&On(Valley.Sys.Errands))try{ErrandsWalkBlocked(player,to,ref blocked);}catch(Exception e){Fault(Valley.Sys.Errands,e);}
            if(!blocked&&On(Valley.Sys.Missions))try{MissionsWalkBlocked(player,to,ref blocked);}catch(Exception e){Fault(Valley.Sys.Missions,e);}
            return blocked;
        }
        static Vector2 Move10Turn(Vector2 v,float a){float c=Mathf.Cos(a),s=Mathf.Sin(a);return new Vector2(v.x*c-v.y*s,v.x*s+v.y*c);}
        static readonly float[] m10Rounds={0,.5f,-.5f,1f,-1f,1.4f,-1.4f};

        // One horizontal move with the ground under it. Returns the distance covered.
        float Move10Travel(Vector2 move,bool air,out bool hit){
            Door149Split("travel approach");
            long began=Stopwatch.GetTimestamp();
            float covered=Move10Travel1(move,air,out hit);
            m10TTravel+=Stopwatch.GetTimestamp()-began;
            Door149Split("travel finish");
            return covered;
        }
        float Move10Travel1(Vector2 move,bool air,out bool hit){
            hit=false;
            float length=move.magnitude;
            if(length<1e-5f)return 0;
            int n=Mathf.Max(1,Mathf.CeilToInt(length/.06f));
            var part=move/n;
            float covered=0,step=air?.07f:M10Step;
            for(int k=0;k<n;k++){
                bool moved=false;
                var from=player;
                float side=0;
                Vector2 ahead=default;
                bool caught=false;
                // Walk12Slide.cs: caught among small things, follow round them on one side.
                if(!air){
                    ahead=Move10Slide(player,part,m10Y,step,out caught);
                    // A clear detour still means the forward step hit a wall.
                    hit|=caught;
                    if(caught&&Walk12Stalled(player,part,ahead)){
                        if(move277CutEnd>0||move277Blocked>0)return covered;
                        side=Walk12Way(m10Near,m10Count,player,part);
                    }
                }
                int rounds=air?1:m10Rounds.Length,follows=side!=0?walk12Turns.Length:0;
                for(int a=0;a<follows+rounds;a++){
                    int r=a-follows;
                    var way=a<follows?Move10Turn(part,side*walk12Turns[a]):r==0?part:Move10Turn(part,m10Rounds[r])*Mathf.Cos(m10Rounds[r]);
                    bool struck=caught;
                    var p=!air&&r==0?ahead:Move10Slide(player,way,m10Y,step,out struck);
                    if((a==0||r==0)&&struck)hit=true;
                    if((p-player).sqrMagnitude<part.sqrMagnitude*(a<follows?.25f:.02f))continue;
                    Door149Split("travel slide");
                    float under=Move10Top(p,m10Y,m10Y+step+.001f,.05f);
                    // A walk, porch floor or deck too high to step onto is a wall to whoever walks.
                    if(Move10Base(p,m10Y)>m10Y+step){hit=true;continue;}
                    if(!air&&under<m10Y-.46f&&Move277HoldEdge(part)){hit=true;return covered;}
                    Door149Split("travel support");
                    bool legal=Move10Legal(p,air||under<m10Y-.46f?m10Y:under);
                    Door149Split("travel legal");
                    if(!legal){hit=true;continue;}
                    bool person=!BoltwoodBelow&&m10Y-data.Height(p)<1.5f&&Move10People(p);
                    Door149Split("travel people");
                    if(person){Move277Person=true;hit=true;continue;}
                    covered+=(p-player).magnitude;
                    if(!air)Walk12Went(p,(p-player).magnitude,a<follows);
                    if(BoltwoodStep(p,out var site))boltwoodPose=site;
                    player=p;moved=true;
                    if(!air){
                        if(under>=m10Y-.46f){m10Y=under;}
                        else return covered;   // walked off an edge: the caller lets go
                    }
                    break;
                }
                if(!moved)break;
            }
            return covered;
        }
        // ---------------------------------------------------------------- state
        void Move10Begin()=>Move10Begin(false);
        void Move10Begin(bool respawn){
            if(m10Doll!=null)Move10LimpDrop();
            Move10Warm();
            move10Live=true;m10State=M10.Ground;m10AskCount=m10AskNext=0;Swim21Reset();swim21Leaving=0;
            if(Rag10On&&activePerson!=null)Rag10DollFor(activePerson);
            Move10Gather(player,6);
            m10Y=Move10Top(player,Move10Base(player),Move10Base(player)+.3f,.05f);
            m10ViewY=m10CamY=m10Y;m10CamSpeed=0;m10Vy=0;m10Vel=default;m10Speed=0;
            Move277ClearOrder();
            move277HeightRate=0;
            m10Last=player;m10Safe=player;m10SafeY=m10Y;m10HasSafe=true;
            m10Time=m10Buffer=m10Coyote=m10Stuck=sprintSeconds76=0;m10Impact=0;
            Move277Reset(respawn);
        }
        void Move10Restore(string why){
            m10Resets++;
            Debug.Log(FormattableString.Invariant($"AMHERST move10 back to safe: {why} at ({player.x:F2},{player.y:F2}) y {m10Y:F2} state {m10State} safe ({m10Safe.x:F2},{m10Safe.y:F2})"));
            if(m10HasSafe){player=m10Safe;m10Y=m10SafeY;}
            m10State=M10.Ground;m10Vel=default;m10Vy=0;m10ViewY=m10Y;m10Last=player;m10Stuck=0;
            Move277Reset();
        }
        // The keys, or the probe's stand-ins, once a frame from Walk.
        void Move10Walk(float dt,float forward,float strafe){
            if(!move10Live||(player-m10Last).sqrMagnitude>.04f)Move10Begin();
            Move277Stick=0;
            if(!move10Scripted){
                var dir=Direction(heading)*forward+Direction(heading+Mathf.PI/2)*strafe;
                m10InDir=dir.sqrMagnitude>.01f?dir.normalized:default;
                m10InRun=Held(Key.LeftShift)||Held(Key.RightShift)||runInput;
                m10InJog=Pad16.Jog;
                // Pad16 already applied the dead zone and camera rotation, but sends unit axes.
                // Keep the action's radius across the walk/jog boundary. Keys still give full speed.
                if(Pad16.On&&m10InDir!=default&&Pad16.Host.Switch30Stick.sqrMagnitude>=.02f*.02f
                    &&!I1Held(Cmd.Forward)&&!I1Held(Cmd.Up)&&!I1Held(Cmd.ReverseDrop)&&!I1Held(Cmd.Down)
                    &&!I1Held(Cmd.Left)&&!I1Held(Cmd.Previous)&&!I1Held(Cmd.Right)&&!I1Held(Cmd.Next))
                    Move277Stick=Mathf.Clamp01(Actions.Vector(Pad16.Host.pad16Southpaw?Cmd.Look:Cmd.Move).magnitude);
                m10InJump=Tap(Key.Space);
                m10InDrop=Tap(Key.S)||Tap(Key.DownArrow);
            }
            // Before the step: the bin is gone before it can be run into or vaulted (Street20Things.cs).
            if(m10State==M10.Ground&&(m10InRun||m10InJog)&&m10InDir!=default)Street20Kick(m10InDir,m10Y);
            Move10Sim(dt);
        }
        partial void Door149Split(string part);
        // Where a step's time goes: gather, cars, planning a climb, moving, everything else.
        long m10TGather,m10TCars,m10TPlan,m10TTravel;int m10Gc;
        static double Move10Ms(long ticks)=>ticks*1000.0/Stopwatch.Frequency;
        double m10CostSum,m10CostWorst;int m10CostCount;
        void Move10Sim(float dt){
            if(dt<=0)return;
            m10Longest58=m10Apron58=0;m10BlockedAt58=default;
#if AMHERST_TESTS
            Move277MotorCost=town.Move277Sections=0;
            town.Move277Section=0;
#endif
            m10TGather=m10TCars=m10TPlan=m10TTravel=0;m10TBase=m10TBlocked=m10THouse=0;m10NBase=m10NBlocked=m10NHouse=0;
            bool trace=move10Scripted;
#if AMHERST_TESTS
            trace|=Move277Keys;
#endif
            int gc=trace?GC.CollectionCount(0):0;
#if AMHERST_TESTS
            Door149Start(trace);
#endif
            long started=Stopwatch.GetTimestamp();
#if AMHERST_TESTS
            if(trace)door149Mark=started;
#endif
            // Bound the number of contacts extrapolated from a single map sample during a hitch.
            int parts=m10State==M10.Ground?Mathf.Clamp(Mathf.CeilToInt(dt*30-.00001f),1,3):1;
            float chunk=parts==1?dt:Mathf.Min(1f/30,dt/parts);
            for(int i=0;i<parts;i++){
                Move10Step10(chunk);
                m10InJump=false;m10InDrop=false;
                Door149Split("step finish");
            }
#if AMHERST_TESTS
            double ms=Move10Ms((trace?door149Mark:Stopwatch.GetTimestamp())-started);
            if(trace)Door149End(ms);
#else
            double ms=Move10Ms(Stopwatch.GetTimestamp()-started);
#endif
            m10CostSum+=ms;m10CostCount++;m10CostWorst=Math.Max(m10CostWorst,ms);
            if(trace&&ms>1.5){
                int did=GC.CollectionCount(0)-gc;m10Gc+=did;
                string details="";
#if AMHERST_TESTS
                Move277Spike();
                details=Step162Details();
#endif
                Debug.Log(FormattableString.Invariant($"AMHERST move10 slow step {ms:F2} ms, step {m10CostCount}, state {m10State}, gather {Move10Ms(m10TGather):F2} cars {Move10Ms(m10TCars):F2} plan {Move10Ms(m10TPlan):F2} travel {Move10Ms(m10TTravel):F2} collections {did} near {m10Count} | walk surface {Move10Ms(m10TBase):F2}/{m10NBase} blocked {Move10Ms(m10TBlocked):F2}/{m10NBlocked} at {m10BlockedAt58} incl apron {Move10Ms(m10Apron58):F2} house {Move10Ms(m10THouse):F2}/{m10NHouse}{details}"));
            }
        }
        float sprintSeconds76;
        // Read contacts from the pose drawn here, never the arrival time of a packet.
        void PeerSteps76(Coop16Guest g,CastRig rig,float dt){
            int frame=Time.frameCount;
            if(dt<=0||g.footFrame76==frame)return;
            int pose=g.pose.pose,down=rig.steps48.gait.contact;
            bool fresh=g.footFrame76!=frame-1||g.movePerson76!=g.person;
            int contact=down&~g.footMask76;
            int was=g.movePose76,phase=g.movePhase76;
            g.footFrame76=frame;g.footMask76=down;g.movePose76=pose;g.movePhase76=g.pose.phase;g.movePerson76=g.person;
            float y=g.at.y,prior=g.lastHeight76;g.lastHeight76=y;
            if(fresh){g.peak76=y;g.runSeconds76=0;return;}
            string effort=null;
            if(pose==9){
                if(was!=9)g.peak76=prior;
                g.peak76=Mathf.Max(g.peak76,y);
                if(was!=9&&y>prior+.01f)effort="jump";
                if(g.peak76-prior<3&&g.peak76-y>=3)effort="falling";
            }else if(pose==11&&g.pose.phase>=64&&(was!=11||phase<64))effort="climb";
            else if(was==9&&(pose==0||pose==28)&&g.peak76-y>1.65f)effort="landing";
            float speed=Mathf.Abs(g.speed);
            if(pose==0&&speed>M10JogSpeed+.4f)g.runSeconds76+=dt;
            else{
                if(pose==0&&g.runSeconds76>=9)effort??="breath";
                g.runSeconds76=0;
            }
            if(effort!=null)RemoteBody76(g.coop29Id,g.person,rig.person.female,effort,g.at);
            if(contact==0||speed<.3f||pose is >=9 and <=16||pose==27||pose==Coop29PronePose)return;
            var foot=(contact&1)!=0?rig.left:rig.right;
            var point=foot.ankle.position;
            if((point-Valley.CamPos).sqrMagnitude>32*32)return;
            var map=new Vector2(point.x,-point.z);
            if((g.flags&F16Indoors)==0&&WaterStep107(point,g.at.y,Direction(g.yaw),speed))return;
            var ground=FrontDeck(map)>.02f||Neighborhood.AtFootbridge(map)?Valley.Ground.Wood:GroundKind(map);
            StepSound76(ground,point,speed>=2.4f,.52f);
        }
        internal static void StepSound76(Valley.Ground ground,Vector3 at,bool run,float gain){
            if(Game&&Game.Surface80(ground,at,run,gain))return;
            string key=ground switch{
                Valley.Ground.Grass or Valley.Ground.Sand=>run?"run_grass":"walk_grass",
                Valley.Ground.Forest=>run?"run_leaves":"walk_leaves",
                Valley.Ground.Dirt=>run?"run_gravel":"walk_gravel",
                Valley.Ground.Water=>run?"run_water":"walk_water",
                Valley.Ground.Wood=>run?"run_wood":"walk_wood",
                _=>run?"run_asphalt":"walk_asphalt"};
            Fx76(key,at,gain);
        }

        void Move10Step10(float dt){
            if(m10State!=M10.Ground)Move277Reset();
            if(m10State==M10.Limp){Move10Gather(player,4);Move10LimpStep(dt);m10InJump=false;return;}
            if((Time.frameCount&63)==0)m10AskCount=m10AskNext=0;
            long mark=Stopwatch.GetTimestamp();
            Move10Gather(player,Mathf.Max(5,m10Vel.magnitude*.2f+4));
            m10TGather+=Stopwatch.GetTimestamp()-mark;
            Door149Split("vehicle shapes");
            mark=Stopwatch.GetTimestamp();
            bool struck=!BoltwoodBelow&&Move10Cars(dt);
            m10TCars+=Stopwatch.GetTimestamp()-mark;
            Door149Split("cars");
            if(struck&&m10State==M10.Limp){m10Last=player;return;}
#if AMHERST_TESTS
            if(m10AutoTrack&&m10State!=M10.Ground)Move365AutoPush(false,false,move300VaultTime);
#endif
            var was=player;
            if(m10InJump)m10Buffer=m10State is M10.Vault or M10.Mantle or M10.Land or M10.Roll?.32f:.16f;
            else if(!(m10State is M10.Vault or M10.Mantle or M10.Roll or M10.Land))m10Buffer-=dt;
            m10Coyote-=dt;
            m10Time+=dt;
            float metres=0;
            switch(m10State){
                case M10.Ground:metres=Move10Grounded(dt);break;
                case M10.Air:Move10Airborne(dt);break;
                case M10.Land:case M10.Stagger:case M10.Roll:metres=Move10Recover(dt);break;
                case M10.Vault:case M10.Mantle:case M10.Lower:Move10Scripted(dt);break;
                case M10.Hang:Move10Hanging(dt);break;
                case M10.Swim:Swim21Swim(dt);if(swim21Jumped){swim21Jumped=false;return;}break;
            }
            Door149Split("movement state");
            Swim21Watch(dt);
            Door149Split("swim watch");
            // Never inside a house, never under the ground.
            if(float.IsNaN(player.x+player.y+m10Y))Move10Restore("not a number");
            else if(m10State!=M10.Vault&&m10State!=M10.Mantle){
                float ground=BoltwoodAt(player,out var here)?here.Height:
                    town.FortBelow(player,m10Y,out float bed)?bed:data.Height(player);
                Door149Split("ground height");
                if(floor==null&&m10Y<ground-.6f&&m10State!=M10.Hang)Move10Restore("under the ground");
                else if(m10State==M10.Ground&&Move10House(player,0)&&!Move10House(m10Safe,0))Move10Restore("inside a house");
            }
            if((m10State==M10.Vault||m10State==M10.Mantle||m10State==M10.Lower)&&m10Time>m10Length+1)Move10Restore("move took too long");
            if(m10State==M10.Air&&m10Time>6)Move10Restore("falling too long");
            Door149Split("surface and recovery checks");
            // Animation drivers, as the old walk fed them.
            m10Speed=(player-was).magnitude/dt;
            bool moving=(m10State==M10.Ground||Move10Running)&&m10Speed>.15f;   // a rolled landing runs straight on
            if(moving&&m10Speed>M10JogSpeed+.4f)sprintSeconds76+=dt;
            else if(m10State==M10.Ground){
                if(sprintSeconds76>=9&&walker)PlayerBody76("breath",walker.position);
                sprintSeconds76=0;
            }
            pace=Mathf.MoveTowards(pace,moving?1:0,dt*9);
            runWeight=Mathf.MoveTowards(runWeight,moving&&m10Speed>2.4f?1:0,dt*6);
            if(metres>0){
                float cycles=metres/Move277Stride(m10Speed,PlayerSize);
                stride=Mathf.Repeat(stride+cycles*(2*Mathf.PI),2*Mathf.PI);
                folk9Metres+=metres;
            }
            m10Last=player;
            m10CamSlow=Move10Busy?.7f:Mathf.Max(0,m10CamSlow-dt);
            // Smooth steps for the body, and a slower follow for the lens.
            bool onFoot=m10State==M10.Ground||m10State==M10.Land||m10State==M10.Stagger||m10State==M10.Roll;
            if(onFoot&&Mathf.Abs(m10ViewY-m10Y)<.48f)
                m10ViewY=Mathf.SmoothDamp(m10ViewY,m10Y,ref move277HeightRate,.054f,5,dt);
            else{m10ViewY=m10Y;move277HeightRate=0;}
            m10CamY=Mathf.SmoothDamp(m10CamY,m10State==M10.Swim?swim21Surf-1.1f:m10ViewY,ref m10CamSpeed,m10State==M10.Air?.14f:.11f,30,dt);
        }
        bool Move300CapAhead(Vector2 face,Vector2 move){
            // At 30 Hz a stride can cross a whole rail between samples.
            float half=Mathf.Max(0,Vector2.Dot(move,face))*.5f;
            var at=player+face*(.55f+half);
            float reach=half+.05f;
            for(int i=0;i<m10Count;i++){
                var shape=m10Near[i];
                if(shape.dead||!Move10Climbable(shape)||!Move10Near56(shape,at,reach))continue;
                float rise=Move10Height(shape,at)-m10Y;
                if(rise>M10Step&&rise<=Vault144Height&&shape.Distance(at,out _)<=reach)return true;
            }
            return false;
        }
        float Move10Grounded(float dt){
            var input=m10InDir;
            if(boltwoodPose.Surface==BoltwoodSupport.Level.Lower)m10Buffer=0;
            Move277Control(dt,input);
            Door149Split("ground control");
            bool pushing=input.sqrMagnitude>.01f;
            float speed=m10Vel.magnitude;
#if AMHERST_TESTS
            long began134=Stopwatch.GetTimestamp();
#endif
            var move=Move277Move(dt,input,pushing);
#if AMHERST_TESTS
            Move277MotorCost+=Stopwatch.GetTimestamp()-began134;
            Door149Split("ground motor");
#endif
            if(Move277Leave(input)){
                if(m10State==M10.Air){m10Time=dt;Move10Airborne(dt);}
                return 0;
            }
            // Keep the approach through a brief stop, but never through a change of intent.
            bool running=pushing&&m10InRun&&activePerson!=null&&!BoltwoodBelow&&move277CutEnd<=0&&move277Recoil<=0;
            var face=input.normalized;
            if(!running||Vector2.Dot(face,move300Approach.normalized)<.94f)move300VaultTime=0;
            if(running&&speed>2.4f&&Vector2.Dot(m10Vel,face)>2.4f){
                move300Approach=face*speed;
                move300VaultTime=.115f;
            }
#if AMHERST_TESTS
            bool autoCap365=m10AutoTrack&&pushing&&Move300CapAhead(face,move);
#endif
            // Catch thin mesh caps before the slide can carry the runner past the face.
            if(move300VaultTime>0&&speed>2.4f&&Move300CapAhead(face,move)&&!Move10People(player+move)&&Move10Plan(face,false))
                return 0;
            var from=player;
            float covered=Move10Travel(move,false,out bool hit);
            Door149Split("ground travel");
            // Running at something low goes over it without asking.
            if(hit&&Move277Person&&move277Recoil<=0)Move277Meet(m10Vel,true);
            if(Move277Person)move300VaultTime=0;
#if AMHERST_TESTS
            if(m10AutoTrack)Move365AutoPush(autoCap365,hit,move300VaultTime);
#endif
            if(move300VaultTime>0&&(hit||move277Blocked>0)&&Move10Plan(face,false)){
                m10Vel=Vector2.ClampMagnitude(move300Approach,3.6f);
                move300VaultTime=0;
                return covered;
            }
            float under=Move10Top(player,m10Y,m10Y+M10Step,.05f);
            if(under<m10Y-.46f){
                // At the edge of a high drop a walker turns and lowers themself; a runner just goes.
                if(m10Y-under>1.55f&&speed<2.2f&&pushing&&Move10Lower(from))return covered;
                m10State=M10.Air;m10Time=0;m10Vy=0;m10Peak=m10Y;m10Coyote=.1f;
                return covered;
            }
            m10Y=under;
            Move277Resolve(move,player-from,dt,hit);
            Door149Split("ground support and fall");
            // Boxed in with nowhere to go at all: back to the last good spot.
            if(pushing&&covered<.002f){
                m10Stuck+=dt;
                if(m10Stuck>1.2f){m10Stuck=0;if(!Move10Open(player,m10Y,.25f))Move10Restore("no way out");}
            }else m10Stuck=0;
            Door149Split("ground obstacles");
            Move277Safe(dt);
            Door149Split("safe position");
            return covered;
        }
        // Is there a direction in which a person here can move 'distance'?
        bool Move10Open(Vector2 p,float y,float distance){
            for(int k=0;k<8;k++){
                var dir=Direction(k*Mathf.PI/4);
                var at=p;bool ok=true;
                for(int i=1;i<=4&&ok;i++){
                    var next=Move10Slide(at,dir*(distance/4),y,M10Step,out bool hit);
                    ok=!hit&&Move10Legal(next,Move10Top(next,y,y+M10Step,.05f));at=next;
                }
                if(ok)return true;
            }
            return false;
        }
        void Move10Takeoff(){
            float speed=m10Vel.magnitude;
            float height=Mathf.Lerp(.6f,.82f,Mathf.InverseLerp(M10WalkSpeed,M10SprintSpeed,speed));
            move277TakeLeft=folk9Gait.phase%1<.5f;
            m10Vy=Mathf.Sqrt(2*M10Gravity*height);
            m10State=M10.Air;m10Time=0;m10Peak=m10Y;m10Coyote=0;m10Jumps++;m10Fall=0;
            Door149Split("takeoff setup");
            if(walker)PlayerBody76("jump",walker.position);
            Door149Split("jump voice");
        }
        void Move10Airborne(float dt){
            if(m10Buffer>0&&m10Coyote>0){m10Buffer=0;Move10Takeoff();}
            if(m10InDir.sqrMagnitude>.01f){
                float most=Mathf.Max(m10Vel.magnitude,1.6f);
                m10Vel=Vector2.ClampMagnitude(m10Vel+m10InDir*(3.2f*dt),most);
                bodyAngle+=Angle(bodyAngle,Heading(m10InDir))*Mathf.Min(1,dt*3);
            }
            float from=m10Y;
            // Exact for constant gravity, so the height does not depend on the frame rate.
            m10Y+=m10Vy*dt-.5f*M10Gravity*dt*dt;
            m10Vy=Mathf.Max(-24,m10Vy-M10Gravity*dt);
            m10Peak=Mathf.Max(m10Peak,m10Y);
            var step=m10Vel*dt;
            if(step.sqrMagnitude>1e-8f){
                Move10Travel(step,true,out bool hit);
                if(hit)m10Vel*=.85f;
                // Caught a ledge on the way: Space held near a climbable edge grabs it.
            }
            Door149Split("air travel");
            if(Swim21Plunge())return;
            Door149Split("air plunge check");
            if(m10Peak-from<3&&m10Peak-m10Y>=3&&walker)PlayerBody76("falling",walker.position);
            if(m10Vy<=0){
                float under=Move10Top(player,from,from+.12f,.1f);
                Door149Split("air support");
                if(m10Y<=under){
                    m10Y=under;
                    Move10Touchdown(m10Peak-under);
                }
            }
        }
        void Move10Touchdown(float fall){
            if(Move10Thin(player,m10Y)&&Move10OffThin())return;
            Door149Split("landing width");
            m10Fall=fall;m10LastLandFall=fall;m10Vy=0;m10Time=0;
            m10ViewY=m10Y;
            // Nowhere a person may stand: the nearest place that is.
            if(!Move10Legal(player,m10Y)){
                bool found=false;
                for(float r=.15f;r<1.3f&&!found;r+=.15f)for(int k=0;k<8&&!found;k++){
                    var p=player+Direction(k*Mathf.PI/4)*r;
                    float h=Move10Top(p,m10Y,m10Y+.3f,.05f);
                    if(Move10Legal(p,h)&&!Move10House(p,.16f)){player=p;m10Y=h;found=true;}
                }
                if(!found){Move10Restore("landed out of bounds");return;}
            }
            Door149Split("landing clearance");
            float speed=m10Vel.magnitude;
            if(fall>7){
                bool handled=false;
                Move10Ragdoll(new Vector3(m10Vel.x,-Mathf.Sqrt(2*M10Gravity*fall),-m10Vel.y),ref handled);
                if(handled){m10Ragdolls++;return;}
            }
            if(Walk12Land(fall,speed)){}   // Walk12Land.cs
            else if(fall>4){
                if(speed>1.4f&&fall<=7){m10State=M10.Roll;m10Length=.85f;m10Impact=1;m10Vel=m10Vel.normalized*Mathf.Clamp(speed,2.6f,3.6f);}
                else{m10State=M10.Stagger;m10Length=fall>7?2.2f:1.15f;m10Impact=1;m10Vel*=.2f;}
            }else if(fall>1.15f){
                m10State=M10.Land;m10Impact=Mathf.InverseLerp(1.15f,4,fall)*.5f+.5f;m10Length=Mathf.Lerp(.32f,.65f,m10Impact);m10Vel*=.45f;
            }else{
                // A small hop: the knees give and the legs carry on.
                m10State=M10.Land;m10Impact=Mathf.Clamp(.16f+fall*.25f,.16f,.45f);m10Length=speed>2?.1f:.2f;
                if(speed<2)m10Vel*=.6f;
            }
            if(m10State==M10.Land&&fall<=1.15f&&m10InDir.sqrMagnitude>.01f)m10State=M10.Ground;
            m10LastLandKind=m10State==M10.Ground?M10.Land:m10State;   // a run-on counts as a landing
            Door149Split("landing response");
            if(walker!=null){
                Footfall(-1,walker.position);
                Door149Split("landing footfall");
                if(fall>1.65f&&fall<=Street13FallFree)PlayerBody76("landing",walker.position);
            }
        }
        // Held up only by something narrower than a quarter of a metre: a rail, a fence, a picket top.
        bool Move10Thin(Vector2 p,float y){
            if(Move10Base(p,y)>=y-.07f)return false;
            bool thin=false;
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(!Move10Climbable(s)||s.Distance(p,out _)>.1f||Mathf.Abs(Move10Height(s,p)-y)>.07f)continue;
                if(s.source==Solid8Source.Car||(s.circle?s.r:Mathf.Min(s.hx,s.hz))>=.125f)return false;
                thin=true;
            }
            return thin;
        }
        int m10Slips;
        // Off one side of it, the way they were going if that side is free.
        bool Move10OffThin(){
            var lead=m10Vel.sqrMagnitude>.04f?m10Vel.normalized:Direction(bodyAngle);
            for(float r=.18f;r<.75f;r+=.09f)for(int k=0;k<8;k++){
                var p=player+Move10Turn(lead,m10Rounds[k%7]*1.1f+(k==7?Mathf.PI:0))*r;
                if(Move10Thin(p,m10Y)||Move10Top(p,m10Y,m10Y+.02f,.05f)>m10Y-.2f)continue;
                if(Move10House(p,.16f)||!Move10Legal(p,m10Y)||!Move10Path(player,p,m10Y))continue;
                Fx76("fence",walker.position,.56f);
                player=p;m10Vy=0;m10State=M10.Air;m10Slips++;
                return true;
            }
            return false;
        }
        float Move10Recover(float dt){
            float covered=0;
            if(m10State==M10.Roll){
                covered=Move10Travel(m10Vel*dt,false,out _);
                m10Vel=Vector2.MoveTowards(m10Vel,m10Vel.normalized*2.2f,dt*(walk12Roll?.8f:2));
            }else if(m10State==M10.Land&&m10Impact<.5f){
                var want=m10InDir*(m10InRun?M10JogSpeed:M10WalkSpeed);
                m10Vel=Vector2.MoveTowards(m10Vel,want,dt*7);
                covered=Move10Travel(m10Vel*dt,false,out _);
            }else{
                m10Vel=Vector2.MoveTowards(m10Vel,default,dt*(m10State==M10.Stagger?3:9));
                covered=Move10Travel(m10Vel*dt,false,out _);
            }
            Door149Split("recovery travel");
            float under=Move10Top(player,m10Y,m10Y+M10Step,.05f);
            Door149Split("recovery support");
            if(under<m10Y-.46f){m10State=M10.Air;m10Time=0;m10Vy=0;m10Peak=m10Y;return covered;}
            m10Y=under;
            // A soft landing may spring straight into the next jump.
            if(m10State==M10.Land&&m10Impact<.5f&&m10Buffer>0&&m10Time>.085f){m10Buffer=0;Move10Takeoff();return covered;}
            if(m10Time>=m10Length){
                m10State=M10.Ground;m10Time=0;
                Door149Split("recovery to ground");
            }
            return covered;
        }
        // ---------------------------------------------------------------- climbing
        // A shape that may not be climbed stands at q.
        bool Move10Wall(Vector2 q,float y){
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(!Move10Climbable(s)&&!Move10Above(s,y)&&s.y1>y+.4f&&Move10Near56(s,q,.05f)&&s.Distance(q,out _)<.05f)return true;
            }
            return false;
        }
        float Move10Reach(Vector2 q,float y)=>Move10Top(q,y,y+3.2f,.04f);
#if AMHERST_TESTS
        // Keep last plan and auto-vault telemetry without per-frame allocations.
        struct Move365AutoFrame {
            internal bool cap,hit;
            internal float vaultTime;
        }
        string m10PlanWhy="none";
        int m10PlanLine,m10AutoCount,m10AutoHead;
        float m10PlanNear,m10PlanPeak,m10PlanDepth;
        Vector2 m10PlanTo;
        bool m10PlanRan,m10AutoTrack;
        readonly Move365AutoFrame[] m10AutoRing=new Move365AutoFrame[20];
        void Move365PlanMark(string why,[System.Runtime.CompilerServices.CallerLineNumber] int line=0){
            m10PlanWhy=why;m10PlanLine=line;
        }
        void Move365AutoClear(){m10AutoCount=m10AutoHead=0;}
        void Move365AutoPush(bool cap,bool hit,float vaultTime){
            m10AutoRing[m10AutoHead]=new Move365AutoFrame{cap=cap,hit=hit,vaultTime=vaultTime};
            m10AutoHead=(m10AutoHead+1)%m10AutoRing.Length;
            if(m10AutoCount<m10AutoRing.Length)m10AutoCount++;
        }
#endif
        bool Move10Refuse(string why,bool ask
#if AMHERST_TESTS
            ,[System.Runtime.CompilerServices.CallerLineNumber] int line=0
#endif
        ){
            m10Why=why;
#if AMHERST_TESTS
            m10PlanWhy=why;m10PlanLine=line;
#endif
            if(ask){m10Refusals++;m10Refused=true;}
            return false;
        }
        string m10Why="";
        // Room for a person to stand at q with feet at y.
        bool Move10Room(Vector2 q,float y){
            if(Move10House(q,.2f)||!Move10Legal(q,y))return false;
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(Move10Above(s,y))continue;
                if(Move10Climbable(s)){if(Move10Height(s,q)>y+M10Step&&s.Distance(q,out _)<Mathf.Min(s.walk,.14f))return false;}
                else if(s.y1>y+.4f&&s.Distance(q,out _)<s.walk)return false;
            }
            return true;
        }
        // Look ahead for an edge: how high, how deep, what is beyond. Starts the move if there is room.
        bool Move10Plan(Vector2 f,bool asked){
            Door149Split("before climb plan");
            long began=Stopwatch.GetTimestamp();
            bool found=Move10Plan1(f,asked);
            m10TPlan+=Stopwatch.GetTimestamp()-began;
            Door149Split("climb plan");
            return found;
        }
        bool Move10Plan1(Vector2 f,bool asked){
            m10Refused=false;
#if AMHERST_TESTS
            m10PlanRan=true;m10PlanWhy="none";m10PlanLine=0;
            m10PlanNear=-1;m10PlanPeak=m10Y;m10PlanDepth=-1;m10PlanTo=m10To;
#endif
            if(floor!=null&&data.spans.At(player)==floor)return Move10Refuse("on a bridge",false);
            f.Normalize();
            float y=m10Y,near=-1,last=0;
            for(float d=.06f;d<=1.0f;d+=.05f){
                var q=player+f*d;
                if(Move10Wall(q,y))return Move10Refuse("a house, tree or pole",asked);
                if(Move10Reach(q,y)>y+M10Step){near=d;break;}
                last=d;
            }
            if(near<0)return Move10Refuse("no raised surface within reach",false);
#if AMHERST_TESTS
            m10PlanNear=near;
#endif
            float peak=y,car=0;
            for(float d=near;d<=near+.45f;d+=.05f){
                var q=player+f*d;
                if(Move10Wall(q,y))return Move10Refuse("a wall behind it",asked);
                float h=Move10Reach(q,y);
                if(h<y+M10Step&&d>near+.12f)break;
                peak=Mathf.Max(peak,h);
            }
#if AMHERST_TESTS
            m10PlanPeak=peak;
#endif
            for(int i=0;i<m10Count;i++)if(m10Near[i].source==Solid8Source.Car&&m10Near[i].Distance(player+f*(near+.05f),out _)<.1f)car=1;
            float rise=peak-y;
            if(rise>2.45f||peak-data.Height(player)>2.7f)return Move10Refuse("too high",asked);
            // Where the top ends: a third of a metre of lower ground.
            float far=-1,low=-1;
            for(float d=near+.05f;d<=near+2.9f;d+=.05f){
                if(Move10Reach(player+f*d,y)<peak-.33f){
                    if(low<0)low=d;
                    if(d-low>=.3f){far=low;break;}
                }else low=-1;
            }
            float depth=far<0?9:far-near;
#if AMHERST_TESTS
            m10PlanDepth=depth;
#endif
            // The broad search has a 4 cm margin. Locate the face again without it.
            float front=near+.055f;
            if(Move10Top(player+f*front,y,peak+.02f,0)>=peak-.03f){
                for(int i=0;i<7;i++){
                    float middle=(front+last)*.5f;
                    if(Move10Top(player+f*middle,y,peak+.02f,0)>=peak-.03f)front=middle;
                    else last=middle;
                }
                near=front;
            }
#if AMHERST_TESTS
            m10PlanNear=near;
#endif
            var edge=player+f*near;
            bool low1=peak<=y+Vault144Height,thin=depth<=(car>0?2.35f:1.1f);
            var vaultEdge=edge;
            bool hasPalm=false,noHands=false;
            Vector2 vaultPalm=default;
            if(!asked){
                // Reject small street fixtures even if a neighboring cap could carry the palm.
                for(int i=0;i<m10Count;i++){
                    var shape=m10Near[i];
                    if(shape.source==Solid8Source.Prop&&(shape.element==(int)KerbsideKit.Kind.Meter||Street20IsBin(shape.element))&&
                        shape.Distance(edge,out _)<=.05f&&Mathf.Abs(shape.y1-peak)<.04f)
                        return Move10Refuse("small street fixture",false);
                }
                // An angled rail meets the palm farther along than the center of the chest.
                var forward=Hit132World(f);
                var palm=Move10Map(VaultPalm308(activePerson,Hit132World(edge),forward,depth));
                bool supported=rise<.6f;
                // Find the closest real cap, including the end of a diagonal rail.
                float best=.24f;
                for(int i=0;rise>=.6f&&i<m10Count;i++){
                    var cap=m10Near[i];
                    if(cap.dead||!Move10Climbable(cap)||!Move10Near56(cap,palm,best))continue;
                    float gap=cap.Distance(palm,out var normal);
                    if(gap>best)continue;
                    var shift=-normal*Mathf.Max(0,gap);
                    float along=Vector2.Dot(shift,f);
                    // Keep the hand outside the chest. A single post cannot support a vault.
                    if(near+along<=0||Mathf.Abs(shift.x*f.y-shift.y*f.x)>.11f||
                        Mathf.Abs(Move10Height(cap,palm+shift)-peak)>.03f)continue;
                    best=Mathf.Max(0,gap);
                    vaultEdge=edge+shift;
                    supported=true;
                    if(best==0)break;
                }
                // On a narrow top, rail end, or sloped seam, place the palm on the obstacle without shifting the body sideways.
                if(!supported){
                    var right=new Vector2(-f.y,f.x);
                    float bestScore=float.PositiveInfinity;
                    for(int i=0;i<m10Count;i++){
                        var cap=m10Near[i];
                        if(cap.dead||!Move10Climbable(cap)||!Move10Near56(cap,edge,.6f))continue;
                        for(int k=0;k<2;k++){
                            var probe=k==0?palm:edge+f*Mathf.Min(.1f,depth*.5f);
                            float gap=cap.Distance(probe,out var normal);
                            var at=gap>0?probe-normal*gap:probe;
                            if(Mathf.Abs(Move10Height(cap,at)-peak)>.03f)continue;
                            var rel=at-edge;
                            float along=Vector2.Dot(rel,f),across=Vector2.Dot(rel,right);
                            // Keep the palm in front of the torso and within natural right-arm reach.
                            if(near+along<.06f||along>Mathf.Min(depth,.45f)+.15f||across<-.18f||across>.42f)continue;
                            float score=(at-palm).sqrMagnitude;
                            if(score<bestScore){bestScore=score;vaultPalm=at;hasPalm=true;supported=true;}
                        }
                    }
                }
                // Low enough to clear in stride without planting a hand when no shape carries the palm.
                if(!supported&&rise<=.72f){supported=true;noHands=true;}
                if(!supported)return Move10Refuse("no support under the vault palm",false);
            }
            if(far>0&&thin&&(low1||depth<.3f)){
                for(float beyond=.4f;beyond<=1.05f;beyond+=.2f){
                    var b=player+f*(far+beyond);
                    float yb=Move10Top(b,y,peak-.25f,.05f);
                    if(yb<y-2.0f||!Move10Room(b,yb)||!Move10Path(player,b,y)||!Move10Open(b,yb,.6f))continue;
                    m10Over=!low1;
                    Move10Start(M10.Vault,f,vaultEdge,peak,b,yb,low1?Mathf.Lerp(.9f,1.05f,rise/1.15f)+depth*.12f:1.25f+rise*.15f,depth);
                    m10HasPalm=hasPalm;
                    m10Palm=new Vector3(vaultPalm.x,peak,-vaultPalm.y);
                    m10NoHands=noHands;
                    m10Vaults++;
#if AMHERST_TESTS
                    m10PlanTo=m10To;
#endif
                    return true;
                }
            }
            if(!asked&&!low1){
#if AMHERST_TESTS
                Move365PlanMark("too high without Space");
#endif
                return false;
            }
            if(depth>=.28f){
                for(float inset=.42f;inset>=.2f;inset-=.11f){
                    if(inset>depth-.06f)continue;
                    var b=player+f*(near+inset);
                    float yb=Move10Top(b,y,peak+.05f,.04f);
                    if(yb<peak-.28f||!Move10Room(b,yb)||!Move10Path(player,b,y))continue;
                    m10Over=false;
                    Move10Start(M10.Mantle,f,edge,peak,b,yb,rise<=1.15f?.7f:Mathf.Lerp(1.05f,1.6f,(rise-1.15f)/1.3f),depth);
                    m10Mantles++;
#if AMHERST_TESTS
                    m10PlanTo=m10To;
#endif
                    return true;
                }
            }
            return Move10Refuse("no room beyond",asked);
        }
        // Nothing that may not be crossed lies between, and no house.
        bool Move10Path(Vector2 a,Vector2 b,float y){
            var d=b-a;
            int n=Mathf.CeilToInt(d.magnitude/.1f);
            for(int i=1;i<=n;i++){
                var q=a+d*(i/(float)n);
                if(Move10Wall(q,y)||Move10House(q,.12f)||BridgeBarrier(q,.1f))return false;
            }
            return true;
        }
        void Move10Start(M10 state,Vector2 f,Vector2 edge,float top,Vector2 to,float toY,float length,float depth){
            m10State=state;m10Time=0;m10Length=length;m10Depth=depth;
            m10HasPalm=m10NoHands=false;
            m10Dir=f;m10From=player;m10FromY=m10Y;m10To=to;m10ToY=toY;m10TopY=top;
            m10Edge=new Vector3(edge.x,top,-edge.y);
            m10Vel=f*Mathf.Min(m10Vel.magnitude,3.6f);
            bodyAngle=Heading(f);
        }
        static float Move10Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        // Where the feet are along the set piece; the pose is laid over this.
        void Move10Scripted(float dt){
            float t=Mathf.Clamp01(m10Time/m10Length);
            // The hands take the weight a quarter of the way up.
            if(m10State==M10.Mantle&&t>=.25f&&m10Time-dt<.25f*m10Length&&walker)PlayerBody76("climb",walker.position);
            var face=m10Edge;var edge=new Vector2(face.x,-face.z);
            bodyAngle+=Angle(bodyAngle,Heading(m10Dir))*Mathf.Min(1,dt*18);
            if(m10State==M10.Vault){
                float u=m10Over?Move10Ease(.0f,1,t):t*t*(3-2*t)*.35f+t*.65f;
                player=Vector2.Lerp(m10From,m10To,u);
                float total=Mathf.Max(.1f,(m10To-m10From).magnitude),at=Vector2.Dot(edge-m10From,m10Dir)/total;
                // Up to clear the top, along it, and down the far side.
                float up=Move10Ease(0,Mathf.Max(.15f,at),u),down=Move10Ease(Mathf.Min(.85f,at+m10Depth/total+.05f),1,u);
                m10Y=Mathf.Lerp(Mathf.Lerp(m10FromY,m10TopY-(m10Over?.15f:.28f),up),m10ToY,down);
            }else if(m10State==M10.Mantle){
                var hold=edge-m10Dir*.3f;
                player=t<.25f?Vector2.Lerp(m10From,hold,Move10Ease(0,.25f,t)):Vector2.Lerp(hold,m10To,Move10Ease(.55f,.95f,t));
                m10Y=Mathf.Lerp(m10FromY,m10TopY,Move10Ease(.24f,.74f,t));
                if(t>.74f)m10Y=Mathf.Lerp(m10TopY,m10ToY,Move10Ease(.74f,.9f,t));
            }else{
                player=Vector2.Lerp(m10From,m10To,Move10Ease(0,.7f,t));
                m10Y=Mathf.Lerp(m10FromY,m10ToY,Move10Ease(.3f,1,t));
            }
            m10ViewY=m10Y;
            if(t<1)return;
            m10Time=0;
            if(m10State==M10.Lower){m10State=M10.Hang;m10Vel=default;return;}
            player=m10To;m10Y=m10ToY;
            var was=m10State;
            m10State=M10.Ground;
            m10Vel=was==M10.Vault?m10Dir*Mathf.Min(m10Vel.magnitude,2.6f):default;
            Move10Gather(player,5);
            if(!Move10Legal(player,m10Y)||Move10House(player,0))Move10Restore("a climb ended out of bounds");
        }
        // At a high edge, walking: turn round and let the body down to hang from it.
        Vector2 m10LipStand56;
        bool Move10Lower(Vector2 from){
            // A turning walk can cross the lip sideways to the stick.
            var f=player-from;
            if(f.sqrMagnitude<1e-10f)return false;
            f.Normalize();
            Vector2 edge=player;
            float y=m10Y;
            for(float d=.02f;d<.6f;d+=.04f)if(Move10Top(player+f*d,y,y+.1f,.02f)<y-.5f){edge=player+f*d;break;}
            var to=edge+f*.3f;
            float ground=Move10Top(to,y,y-.6f,.05f);
            if(y-ground<1.55f||!Move10Legal(to,ground)||Move10House(to,.2f)||Move10Wall(to,ground))return false;
            var face=-f;
            m10LipStand56=from;
            m10State=M10.Lower;m10Time=0;m10Length=.7f;
            m10Dir=face;m10From=player;m10FromY=y;m10To=to;m10ToY=Mathf.Max(ground,y-1.95f);m10TopY=y;
            m10Edge=new Vector3(edge.x,y,-edge.y);
            m10Vel=default;
            return true;
        }
        void Move10Hanging(float dt){
            var f=m10Dir;
            bool up=m10InJump||m10Buffer>0||m10InDir.sqrMagnitude>.01f&&Vector2.Dot(m10InDir,f)>.5f&&m10Time>.35f;
            bool release=m10InDrop||m10InDir.sqrMagnitude>.01f&&Vector2.Dot(m10InDir,f)< -.5f&&m10Time>.35f;
            bodyAngle=Heading(f);
            if(up){
                m10Buffer=0;
                var edge=new Vector2(m10Edge.x,-m10Edge.z);
                // A narrow top can end before a full stride. Recheck where we stood.
                for(int i=0;i<2;i++){
                    var b=i==0?edge+f*.35f:m10LipStand56;
                    float yb=Move10Top(b,m10TopY,m10TopY+.05f,.05f);
                    if(yb<=m10TopY-.3f||!Move10Room(b,yb))continue;
                    m10From=player;m10FromY=m10Y;m10To=b;m10ToY=yb;
                    m10State=M10.Mantle;m10Length=1.25f;m10Time=.22f*1.25f;m10Mantles++;
                    return;
                }
                release=true;
            }
            if(release||m10Time>20){
                m10State=M10.Air;m10Time=0;m10Vy=0;m10Vel=default;m10Peak=m10Y;m10Buffer=0;
            }
        }
        // ---------------------------------------------------------------- what Pose reads
        // Feet height and lens height in place of the old deck and porch numbers.
        void Move10Lift(ref float deck,float porch){
            if((player-m10Last).sqrMagnitude>.04f)Move10Begin();
            float surface=data.spans.Position(player,floor,0).y;
            deck=m10ViewY-surface;
            floorLift=m10CamY-surface;
        }
        // Under a shoe while the player stands on something the survey does not know.
        bool Move10Sole(Vector2 p,out float y){
            y=m10ViewY;
            return m10Y-Move10Base(player)>.06f;
        }
    }
}
