using System;
using UnityEngine;
using static Amherst.WorldData;
using Debug=UnityEngine.Debug;

// Sprint 10: the player goes limp. A fall of more than 7 m, or a moving car, hands
// the traveler to the rag doll of Rag10.cs; while limp the walk code neither moves
// nor poses them, keys do nothing, and the lens follows the hips. Once at rest they
// get up and the walker takes over from where the body lies. -nomove10 or -norag10
// switch it off (then a hit is a stagger).
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Move10HitSpeed=2.5f;
        Rag10Body m10Doll;CastRig m10DollRig;
        bool Move10Limp=>Coop29Guest!=null?((Coop29Guest.flags&F16Down)!=0):m10Doll!=null;
        Quaternion m10RigTurn;
        float m10Down,m10LimpTime,m10HitWait,m10CamBlend,m10CamYaw,m10CamRange,m10CamLift;
        Vector3 m10CamEye,m10CamLook,m10LookSpeed;
        readonly Vector3[] m10Free=new Vector3[Rag10Parts];readonly bool[] m10FreeSet=new bool[Rag10Parts];
        // Read by the probe.
        int m10Knocks,m10Shoves,m10Staggers,m10Recovered,m10Fenced,m10Forced,m10Moved;
        float m10LastHit,m10RestAfter,m10SpotShift;string m10LastKnock="";

        partial void Move10Ragdoll(Vector3 velocity,ref bool handled){
            var down=new Vector3(velocity.x,Mathf.Max(velocity.y,-6f),velocity.z);
            handled=Move10Knock(down,default,default,"fall");
            if(handled)PlayerHit80(-velocity.y,velocity);
        }
        // False: no rag doll to be had.
        bool Move10Knock(Vector3 velocity,Vector3 impulse,Vector3 at,string why){
            if(active72||m10Doll!=null||walker==null||activePerson==null)return false;
            var rig=activePerson;
            // The walker has not been placed yet this frame.
            float surface=data.spans.Position(player,floor,0).y;
            walker.position=data.spans.Position(player,floor,m10Y-surface+.015f);
            if(!walker.gameObject.activeSelf)walker.gameObject.SetActive(true);
            var turn=rig.body.localRotation;
            // Probe only: what the scene still owed the physics world (streamed cells),
            // timed apart from making the body limp.
            long owed=System.Diagnostics.Stopwatch.GetTimestamp();
            if(move10Scripted)Physics.SyncTransforms();
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
            int collected=GC.CollectionCount(0);
            var doll=Rag10Start(rig,traveler==1?1:0,velocity,impulse,at);
            if(doll==null)return false;
            if(move10Scripted)Debug.Log(FormattableString.Invariant($"AMHERST move10 cost go limp {Move10Ms(System.Diagnostics.Stopwatch.GetTimestamp()-began):F2} ms, pending scene sync {Move10Ms(began-owed):F2} ms, collections {GC.CollectionCount(0)-collected}"));
            m10Doll=doll;m10DollRig=rig;m10RigTurn=turn;
            m10State=M10.Limp;m10Time=0;m10Vel=default;m10Vy=0;m10Speed=0;pace=0;runWeight=0;
            m10Down=m10LimpTime=0;m10Buffer=0;m10Last=player;
            for(int i=0;i<Rag10Parts;i++)m10FreeSet[i]=false;
            m10CamYaw=yaw;m10CamEye=lens.transform.position;
            // The ordinary camera may not have caught up with a jump across town yet.
            if((m10CamEye-walker.position).sqrMagnitude>81){var behind=Direction(yaw);m10CamEye=walker.position+new Vector3(-behind.x*3.4f,2.1f,behind.y*3.4f);}m10CamLook=walker.position+Vector3.up*1.1f;m10LookSpeed=default;
            m10CamRange=Mathf.Clamp(Vector2.Distance(new Vector2(m10CamEye.x,-m10CamEye.z),player),1.5f,3.6f);m10CamBlend=0;m10CamLift=0;fall263Stuck=fall263Late=0;
            m10Knocks++;m10LastKnock=why;
            Debug.Log(FormattableString.Invariant($"AMHERST move10 limp: {why} at ({player.x:F1},{player.y:F1}) speed {velocity.magnitude:F1}"));
            return true;
        }
        bool m10Warm,m10WalkWarm56;
#if ENABLE_MONO
        delegate bool Move10CarCall58(Vector2 velocity,Vector2 at,Vector2 forward,float length,float width,float ground,float dt,out bool knocked);
        // Ask Mono to compile the entry points without simulating a step or a collision.
        static void Move10Compile56(Delegate method)=>method.Method.MethodHandle.GetFunctionPointer();
        // Compile callees too. Mono only compiles the method named by a delegate.
        delegate void Weight134InputCall(float dt,ref Vector2 input);
        delegate void Weight134ApproachCall(float dt,ref float yaw,ref float speed,bool strafe);
        delegate float Weight134TreadCall(Vector2 at,Vector2 way,out float step);
        delegate void Weight134EffortCall(ref Weight134Body body);
        delegate Vector2 Step162Slide(Vector2 at,Vector2 move,float y,float step,out bool hit);
        delegate void Step162People(Vector2 from,Vector2 to,ref bool blocked);
        delegate ReadOnlySpan<int> Step162Nearby(Vector2 p,float radius);
        delegate void Fall263Impact(Vector3 velocity,ref bool handled);
        const int Weight134Slices=15;
        int Weight134Prepared;

        System.Collections.IEnumerator Weight134Warm(){
            while(Weight134Prepared<Weight134Slices){
                Weight134Prepare(Weight134Prepared);
                yield return null;
            }
        }

        void Weight134Prepare(int slice){
            switch(slice){
                case 0:
                    // A walking spawn can use these before the coroutine resumes.
                    Move10Compile56((Func<float,Vector2,bool,Vector2>)Weight134Move);
                    Move10Compile56((Action<Vector2>)Weight134SampleGround);
                    Move10Compile56((Func<Vector2,Weight134Surface>)Weight134Under);
                    Move10Compile56((Func<Vector2,float,bool>)Move10House);
                    Move10Compile56((Func<Vector2,float,bool>)Move10House1);
                    Move10Compile56((Func<Vector2,bool>)Rooms19Apron);
                    Move10Travel(default,false,out _);
                    Move10House(player,0);
                    break;
                case 1:
                    // Mono compiles the timed wrapper separately from the first jump search.
                    Move10Compile56((Func<Vector2,bool,bool>)Move10Plan1);
                    Move10Compile56((Func<Vector2,float,bool>)Move10Wall);
                    Move10Compile56((Func<Vector2,float,float>)Move10Reach);
                    Move10Compile56((Weight134InputCall)Weight134Control);
                    Move10Compile56((Weight134EffortCall)Weight134Breathe);
                    Move10Compile56((Weight134EffortCall)Weight134EffortNow);
                    Move10Compile56((Action<float>)Weight134ReachLoad);
                    Move10Compile56((Func<float,Vector2,bool>)Weight134Leave);
                    Move10Compile56((Action)Weight134Fall);
                    break;
                case 2:
                    Move10Compile56((Action<string,Vector3>)PlayerBody76);
                    Move10Compile56((Func<int,int,bool,string,Vector3,bool>)Body76);
                    Move10Compile56((Func<string,int,Voice76.Line76>)NextBody76);
                    Move10Compile56((Func<Vector2,bool,Valley.Ground>)GroundKind);
                    Move10Compile56((Func<Valley.Ground,Weight134Surface>)Weight134Material);
                    Move10Compile56((Weight134TreadCall)town.Weight134Run);
                    Move10Compile56((Weight134ApproachCall)Weight134Approach);
                    Move10Compile56((Func<Vector2,float,Vector2>)Weight134Chest);
                    Move10Compile56((Action<Solid8Shape,Vector2,float>)Weight134Hurdle);
                    break;
                case 3:
                    Move10Compile56((Step162Nearby)NearPeople22);
                    Move10Compile56((Action<float,Vector2,bool>)Weight134Balance);
                    Move10Compile56((Func<float,bool>)Weight134Bodies);
                    Move10Compile56((Func<Vector2,bool,bool>)Weight134Meet);
                    Move10Compile56((Func<Neighborhood.Open18,bool>)Weight134Door);
                    Move10Compile56((Action<Vector2,Vector2,float,bool,float>)Weight134ObstacleHit);
                    break;
                case 4:
                    Move10Compile56((Action<Folk>)FolkSteer);
                    Move10Compile56((Func<Folk,bool>)FolkSeekCrossing);
                    Move10Compile56((Func<Vector2,bool>)FolkOnRoad);
                    Move10Compile56((Func<Vector2,Vector2,bool,bool>)FolkBumps);
                    Move10Compile56((Func<Vector2,Vector2,float,float>)FolkRun);
                    break;
                case 5:
                    Move10Compile56((Action<Folk,float,bool>)Weight134PeopleStart);
                    Move10Compile56((Action<Folk>)Weight134WalkStep);
                    Move10Compile56((Action<Folk,CastRig,float>)Weight134PersonPose);
                    Move10Compile56((Action<int,Folk,float>)FolkStep);
                    break;
                case 6:
                    var footprint=new Footprint{cos=1,half=Vector2.one,poly=Array.Empty<Vector2>()};
                    footprint.Contains(default,.16f,true);
                    Move10Compile56((Action<Vector2,float>)Move10Gather);
                    Move10Compile56((Action<Vector2>)town.Move10Around);
                    Move10Compile56((Func<Vector2,float,float,float,float>)Move10Top);
                    Move10Compile56((Func<Vector2,float>)Move10Base);
                    Move10Compile56((Func<Vector2,float,float>)Move10Base);
                    Move10Compile56((Action<Vector2,Vector2>)Weight134Anticipate);
                    Move10Compile56((Action)Weight134Support);
                    Move10Compile56((Action<Vector2,float,bool>)Walk12Went);
                    break;
                case 7:
                    Move10Compile56((Step162Slide)Move10Slide);
                    Move10Compile56((Step162Slide)Move10Push);
                    Move10Compile56((Func<Vector2,float,bool>)Move10Legal);
                    Move10Compile56((Func<Vector2,bool>)Move10People);
                    Move10Compile56((Step162People)FolkWalkBlocked);
                    Move10Compile56((Step162People)MissionsWalkBlocked);
                    Move10Compile56((Func<Vector2,float,bool>)ParkedAt);
                    break;
                case 8:
                    // Prime both finite support and flight without moving a character or reading input.
                    Weight134Body mover=default;
                    mover.Reset(0,default);
                    var run=new Weight134Request(0,M10SprintSpeed);
                    for(var kind=Weight134Surface.Asphalt;kind<=Weight134Surface.Metal;kind++){
                        var ground=new Weight134Ground(kind);
                        mover.Advance(1f/60,default,ground);
                        mover.Advance(1f/30,run,ground);
                    }
                    mover.Advance(1f/30,default,new Weight134Ground(Weight134Surface.Asphalt));
                    mover.React(default,default,1f/30);
                    break;
                case 9:
                    // Exercise input transitions on a copy so no command reaches the player.
                    Weight134Action order=default;
                    order.Elapse(1f/30);
                    order.Crouch(true,1f/30);
                    var bearing=Weight134Body.Forward(0);
                    order.Plan(bearing,false);
                    order.Push(bearing,true,1f/30);
                    order.Cancel();
                    Weight134Body rested=default;
                    Weight134EffortNow(ref rested);
                    Move10Compile56((Func<float>)Swim21Drag);
                    Move10Compile56((Func<float>)Swim21Immersion);
                    Move10Compile56((Func<float,float>)Hoops21Host.Hoops21Speed);
                    break;
                case 10:
                    // Allocate the two triangle grids before the first walk.
                    town.Flight168WarmGrids(player);
                    town.Weight134Run(player,Direction(bodyAngle),out _);
                    Weight134Under(player);
                    break;
                case 11:
                    // Prime the shared bins without resolving contacts or pushing anyone.
                    NearPeople22(player,1.27f);
                    Move10Compile56((Func<Vector2,bool>)Weight134HoldEdge);
                    Move10Compile56((Func<Vector2,float,bool>)Move10Thin);
                    Move10Compile56((Func<Vector2,float,float,bool>)Move10Supported);
                    Move10Compile56((Func<bool>)Swim21Plunge);
                    Move10Compile56((Func<float,float,bool>)Walk12Land);
                    break;
                case 12:
                    Move10Compile56((Action<float>)Weight134Landing);
                    Move10Compile56((Action<Vector2,float,float,float,bool>)Weight134Impact);
                    Move10Compile56((Action<int,Vector3>)Footfall);
                    Move10Compile56((Action<Vector3,Valley.Ground,float>)Stride82);
                    Weight134Body landing=default;
                    landing.Reset(0,default);
                    landing.Impulse(default,0,.4f);
                    break;
                case 13:
                    // The warm doll skips the player's impact and damage callbacks.
                    if(!Rag10On)break;
                    Move10Compile56((Fall263Impact)Move10Ragdoll);
                    Move10Compile56((Func<Vector3,Vector3,Vector3,string,bool>)Move10Knock);
                    Move10Compile56((Action<float,Vector3>)PlayerHit80);
                    Move10Compile56((Func<float,Vector3,Vector3,int>)Code80);
                    Move10Compile56((Action<Rag10Body,int,int,bool>)Hit80);
                    Move10Compile56((Action<float>)Move10LimpStep);
                    break;
                case 14:
                    if(!Rag10On)break;
                    Move10Compile56((Action<Body80>)Clear80);
                    Move10Compile56((Action<Vector3,Vector3,int,Vector3>)Burst80);
                    Move10Compile56((Action<Vector3,Vector3,float,float,Transform,bool,bool,bool,Vector3,bool>)MarkAt80);
                    Move10Compile56((Action<Vector3,float>)Rag10Thump);
                    Move10Compile56((Action<Neighbor,int,float>)Sound);
                    if(walk12Hits)Move10Compile56((Action<int,float,float,float,float,float,float>)Walk12Slab);
                    break;
            }
            Weight134Prepared=slice+1;
        }
#endif
        // The first doll and the first get-up cost several milliseconds (the code is
        // compiled then): pay for them on stepping out of the car, not on impact.
        void Move10Warm(){
            if(!m10WalkWarm56){
                m10WalkWarm56=true;
                if(Rooms19Host.Live!=null)Rooms19Host.Live.StartCoroutine(Rooms19Host.Live.Step162Aprons());
#if ENABLE_MONO
                Move10Compile56((Action<float>)Move10Step10);
                Move10Compile56((Func<float,float>)Move10Grounded);
                Move10Compile56((Func<float,bool>)Move10Cars);
                Move10Compile56((Action<Vector2,Vector2,float,bool>)Weight134Resolve);
                Move10Compile56((Action)Weight134Begin);
                Move10Compile56((Action<float>)Weight134Safe);
                Move10Compile56((Action)Move10Takeoff);
                Move10Compile56((Action<float>)Move10Airborne);
                Move10Compile56((Action<float>)Move10Touchdown);
                Move10Compile56((Func<float,float>)Move10Recover);
                Move10Compile56((Func<Vector2,bool,bool>)Move10Plan);
                Move10Compile56((Move10CarCall58)Move10Car);
                Move10Compile56((Func<Vector2,float,bool>)Move10Blocked);
                Move10Compile56((Func<Vector2,float,bool>)town.Blocked);
                Move10Compile56((Action<float>)Swim21Watch);
                if(walk12Hits&&Rag10On){
                    Move10Compile56((Func<Vector2,Vector2,Vector2,float,float,float,float,Vector3,bool>)Walk12Knock);
                    Move10Compile56((Action<Vector2,Vector2,Vector2,float,float,float,int>)Walk12Strike);
                }
                // A walking spawn can skip the driver's loading sequence.
                if(Weight134Prepared==0)StartCoroutine(Weight134Warm());
#endif
                // Read each shell once before a driver can hit the walker.
                if(walk12Hits&&Rag10On){
                    if(!walk12Car)Walk12Build();
                    if(walk12Hulls)for(int i=0;i<walk12Profile.Length;i++)Walk12Hull(i);
                }
            }
            // A new neighborhood can take a different path through the barriers.
            town.Blocked(player,M10Radius);
            Rooms19Apron(player);
            if(m10Warm||m10Doll!=null||!Rag10On||activePerson==null)return;
            m10Warm=true;
            var rig=activePerson;var turn=rig.body.localRotation;
            var doll=Rag10Start(rig,traveler==1?1:0,default,default,default);
            if(doll==null)return;
            Rag10Rise(doll);Rag10End(doll);
            rig.body.localRotation=turn;rig.body.localPosition=Vector3.zero;folk9Traveler=-1;
        }
        // Teleport, another traveler, a car: the doll is given up at once.
        void Move10LimpDrop(){
            if(m10Doll==null)return;
            Rag10End(m10Doll);
            Walk12HitEnd();walk12Shot=false;
            m10Doll=null;
            if(m10DollRig!=null)m10DollRig.body.localRotation=m10RigTurn;
            m10DollRig=null;m10State=M10.Ground;m10CamBlend=0;folk9Traveler=-1;
        }
        static Vector2 Move10Map(Vector3 w)=>new Vector2(w.x,-w.z);
        void Move10LimpStep(float dt){
            var r=m10Doll;
            if(r==null||!r.used||activePerson!=m10DollRig){Move10LimpDrop();m10State=M10.Ground;return;}
            m10LimpTime+=dt;pace=0;runWeight=0;
            var hips=r.rising?r.doll.hips.position:r.doll.now[0];
            player=Move10Map(hips);
            m10Y=m10ViewY=m10CamY=Mathf.Min(hips.y,Rag10Ground(hips));
            m10Last=player;
            if(!r.rising&&Rag10Resting(r)){
                if(m10Down==0)m10RestAfter=m10LimpTime;
                m10Down+=dt;
                if(m10Down>.7f)Move10GetUp();
            }else if(r.rising&&Rag10Risen(r))Move10HandBack();
            else if(m10LimpTime>14){
                // The doll system stopped answering.
                m10Forced++;
                Move10LimpDrop();Move10Restore("rag doll never came to rest");
            }
        }
        // Somewhere a person may stand, as near as can be to where they lie.
        bool Move10Landing(Vector2 at,out Vector2 spot,out float y){
            Move10Gather(at,6);
            float ground=Move10Base(at);
            for(int ring=0;ring<=18;ring++){
                int n=ring==0?1:12;
                for(int k=0;k<n;k++){
                    var p=ring==0?at:at+Direction(k*Mathf.PI*2/n)*(ring*.17f);
                    float g=Move10Base(p,ground);
                    float h=Move10Top(p,g,g+.45f,.05f);
                    if(Move10House(p,.28f)||!Move10Room(p,h)||Move10Thin(p,h)||!Move10Open(p,h,.6f))continue;
                    if(ring>0&&!Move10Path(at,p,h)&&!Move10House(at,.1f))continue;
                    spot=p;y=h;return true;
                }
            }
            spot=m10Safe;y=m10SafeY;return false;
        }
        Vector2 m10RiseAt;float m10RiseY;
        void Move10GetUp(){
            var r=m10Doll;var d=r.doll;
            var at=Move10Map(d.now[0]);
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
            Move10Landing(at,out m10RiseAt,out m10RiseY);
            var shift=new Vector3(m10RiseAt.x-at.x,0,at.y-m10RiseAt.y);
            m10SpotShift=shift.magnitude;
            if(m10SpotShift>.01f){
                m10Moved++;
                for(int i=0;i<d.count;i++){d.now[i]+=shift;d.was[i]+=shift;}
            }
            long found=System.Diagnostics.Stopwatch.GetTimestamp();
            Walk12HitEnd();
            Rag10Rise(r);
            if(move10Scripted)Debug.Log(FormattableString.Invariant($"AMHERST move10 cost get up: spot {Move10Ms(found-began):F2} ms, rise keys {Move10Ms(System.Diagnostics.Stopwatch.GetTimestamp()-found):F2} ms"));
        }
        void Move10HandBack(){
            var r=m10Doll;
            float turn=r.yaw*Mathf.Deg2Rad;
            Move10LimpDrop();
            player=m10RiseAt;
            var lost=m10Safe;float lostY=m10SafeY;
            Move10Begin();
            bodyAngle=heading=turn;gaze=pitch=0;yaw=turn;
            m10Safe=lost;m10SafeY=lostY;
            m10Y=m10ViewY=m10CamY=m10RiseY;
            if(!Move10Legal(player,m10Y)||Move10House(player,0))Move10Restore("got up out of bounds");
            m10CamBlend=1;fall263Late=0;m10Recovered++;steady=false;
        }
        // One person never sinks into a house or through a wall. Called from Rag10Settle.
        void Move10Fence(Rigidbody[] body,int count){
            if(m10Doll==null)return;
            Walk12Advance();
            var push=Vector3.zero;float most=0;
            for(int i=0;i<count;i++){
                var p=body[i].position;var q=Move10Map(p);
                Vector3 off=Vector3.zero;
                if(Move10House(q,.07f)){
                    if(m10FreeSet[i])off=new Vector3(m10Free[i].x-p.x,0,m10Free[i].z-p.z);
                }else{
                    for(int k=0;k<m10Count;k++){
                        var s=m10Near[k];
                        if(Walk12Own(s))continue;
                        float gap=s.Distance(q,out var n);
                        if(gap>=.07f||p.y<s.y0||p.y>Move10Height(s,q))continue;
                        var away=new Vector3(n.x,0,-n.y)*(.07f-gap);
                        if(away.sqrMagnitude>off.sqrMagnitude)off=away;
                    }
                    if(off==Vector3.zero){m10Free[i]=p;m10FreeSet[i]=true;}
                }
                float size=off.sqrMagnitude;
                if(size>most){most=size;push=off;}
            }
            if(most<1e-6f)return;
            m10Fenced++;
            push=Vector3.ClampMagnitude(push,.25f);
            var into=push.normalized;
            for(int i=0;i<count;i++){
                body[i].position+=push;
                var v=body[i].linearVelocity;
                float back=Vector3.Dot(v,into);
                if(back<0)body[i].linearVelocity=v-into*back;
            }
        }
        // ---------------------------------------------------------------- cars
        // A moving car against the walker. True when it put them down.
        bool Move10Cars(float dt){
            m10HitWait-=dt;
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                if(c.deck!=floor||c.crash8!=0||c.speed<.3f||(c.lane-player).sqrMagnitude>64)continue;
                var f=c.forward.normalized;
                walk12Striker=c;   // Walk12Hit.cs
                if(Move10Car(f*c.speed,c.lane,f,BodyLength(c),BodyWidth(c),data.Height(c.lane),dt,out bool knocked)){
                    c.holdFor=Mathf.Max(c.holdFor,knocked?3f:1.2f);
                    if(c.hornIn<=0){Sound(c,1,1);c.hornIn=3;}
                    if(knocked)return true;
                }
            }
            walk12Striker=null;
            if(coop16On&&!Coop29Safe(Coop16Me))for(int i=0;Coop29CarAt(i,out var box);i++){
                if(box.seat<0||Mathf.Abs(box.speed)<.3f||(box.map-player).sqrMagnitude>64)continue;
                if(!Move10Car(box.forward*box.speed,box.map,box.forward,box.size.z,box.size.x,box.at.y,dt,out bool knocked)||!knocked)continue;
                // Charge this hit while the driver is known. Street13Damage
                // must not count the same knock or stagger a second time.
                street13SeenKnocks=m10Knocks;street13SeenStaggers=m10Staggers;
                if(street13Health>0){
                    Street13Hurt(Mathf.Clamp(m10LastHit*Street13CarHitPerSpeed,8,60),"runover");
                    Coop29Knockout(box.seat);
                }
                return true;
            }
            for(int i=0;i<Crash8Slots;i++){
                var s=crash8Cars[i];
                if(s==null||!s.active)continue;
                var v=s.body.linearVelocity;
                if(v.x*v.x+v.z*v.z<.09f)continue;
                var turn=s.body.rotation;
                var centre=s.body.position+turn*s.box.center;
                var c=Move10Map(centre);
                if((c-player).sqrMagnitude>64)continue;
                var f=Move10Map(turn*Vector3.forward);
                if(f.sqrMagnitude<.1f)continue;
                if(Move10Car(Move10Map(v),c,f.normalized,s.box.size.z,s.box.size.x,s.body.position.y,dt,out bool knocked)&&knocked)return true;
            }
            return false;
        }
        // vel: the car's, in map metres a second. True when they touched.
        bool Move10Car(Vector2 vel,Vector2 at,Vector2 f,float length,float width,float ground,float dt,out bool knocked){
            knocked=false;
            if(m10Y>ground+1.15f||m10Y<ground-1.8f)return false;     // on its roof, or on another level
            var side=new Vector2(-f.y,f.x);
            var rel=player-at;
            float along=Vector2.Dot(rel,f),across=Vector2.Dot(rel,side);
            float hl=length*.5f+M10Radius,hw=width*.5f+M10Radius;
            // Where the car will be by the end of this frame.
            float reach=Vector2.Dot(vel-m10Vel,f)*dt;
            if(Mathf.Abs(across)>=hw||along>=hl+Mathf.Max(0,reach)||along<=-hl+Mathf.Min(0,reach))return false;
            float overX=Mathf.Abs(across)-hw,overZ=Mathf.Abs(along)-hl;
            bool flank=overX>overZ;
            var n=flank?side*Mathf.Sign(across):f*Mathf.Sign(along);
            float normal80=Vector2.Dot(vel-m10Vel,n);
            float car=Vector2.Dot(vel,n);
            float closing=car+Mathf.Max(0,-Vector2.Dot(m10Vel,n))*(car>0?.5f:0);
            // Walking into the flank of a car that is going by.
            if(flank)closing=Mathf.Max(closing,vel.magnitude*.35f);
            if(closing<=0)return false;
            float pen=flank?-overX:-overZ;
            float impulse=Mathf.Max(62,closing*76);
            if(m10State==M10.Ground&&(closing<Move10HitSpeed||Weight134OnFoot&&
                Weight134Motion.CanStand(impulse,Weight134Floor.Shoe.Grip))){
                if(m10HitWait>0)return false;
                // Separate the shells once. Subsequent travel belongs to the recovery steps.
                if(pen>0)Move10Travel(n*Mathf.Min(pen,.14f),false,out _);
                if(closing<Move10HitSpeed)m10Shoves++;
                else{m10Staggers++;m10LastHit=closing;knocked=true;}
                m10HitWait=.6f;
                Weight134Impact(n*impulse,.72f);
                return true;
            }
            if(m10HitWait>0)return false;
            m10HitWait=.6f;m10LastHit=closing;knocked=true;
            if(!flank&&n==f){
                var shin=data.spans.Position(player,floor,0);shin.y=m10Y+.45f;
                if(Walk12Knock(vel,at,f,length,width,ground,normal80,shin))return true;
            }
            var carried=new Vector3(vel.x,0,-vel.y);
            var out_=new Vector3(n.x,0,-n.y);
            var push=(flank?carried*.45f+out_*Mathf.Min(closing,4)*.9f:carried*1.08f)+Vector3.up*Mathf.Clamp(closing*.2f,1,3);
            var low=data.spans.Position(player,floor,0);low.y=m10Y+.45f;
            if(pen>0&&Move10Legal(player+n*Mathf.Min(pen,.3f),m10Y))player+=n*Mathf.Min(pen,.3f);
            if(Move10Knock(push,carried.normalized*(closing*1.8f),low,"car")){PlayerHit80(normal80,carried);Rag10Thump(low,closing);return true;}
            // No doll to be had: knocked back on their feet.
            m10Staggers++;
            m10State=M10.Ground;m10Time=0;
            Weight134Impact((n*.7f+vel.normalized*.5f).normalized*250,.66f,.7f);
            Rag10Thump(low,closing);
            return true;
        }
        // ---------------------------------------------------------------- the lens
        // After the ordinary camera: while limp it follows the hips, and eases back afterwards.
        void Move10After(float dt){
            if(m10Doll!=null){
                if(!Move10Active){Move10LimpDrop();return;}
                if(!walker.gameObject.activeSelf)walker.gameObject.SetActive(true);
            }else if(m10CamBlend>0){
                if(!Move10Active){m10CamBlend=0;return;}
                Fall263Recover(dt);
                return;
            }else return;
            var hips=m10Doll.doll.hips.position;
            float floorAt=Rag10Ground(hips);
            var look=hips;look.y=Mathf.Max(hips.y,floorAt+.3f)+.2f;
            float Want=3.6f;bool shot=walk12Shot&&!m10Doll.rising;
            if(shot){look=Walk12Frame(out Want);look.y=Mathf.Max(look.y,floorAt+.5f);}
            m10CamLook=dt>0?Vector3.SmoothDamp(m10CamLook,look,ref m10LookSpeed,shot?.06f:.13f,40,dt):m10CamLook;
            var pivot=Move10Map(m10CamLook);
            town.NearObstacles(pivot,7,slideWalls,slidePosts);
            // Turn slowly to a clearer side when a wall comes close behind.
            float room=Room(pivot,-Direction(m10CamYaw),Want);
            if(room<2.4f){
                float best=room+.3f,goal=m10CamYaw;
                for(int k=1;k<12;k++){
                    float turn=(k%2==1?1:-1)*((k+1)/2)*.55f;
                    float got=Room(pivot,-Direction(m10CamYaw+turn),Want)-Mathf.Abs(turn)*.25f;
                    if(got>best){best=got;goal=m10CamYaw+turn;}
                }
                m10CamYaw+=Mathf.Clamp(Angle(m10CamYaw,goal),-dt*2.2f,dt*2.2f);
                room=Room(pivot,-Direction(m10CamYaw),Want);
            }
            float fit=Mathf.Max(.15f,room-.2f);
            m10CamRange=fit<m10CamRange?fit:Mathf.MoveTowards(m10CamRange,fit,dt*(shot?7:1.8f));
            var back=pivot-Direction(m10CamYaw)*m10CamRange;
            float height=m10CamLook.y+(shot?.8f:1.15f)+Mathf.Max(0,2.4f-m10CamRange)*.75f;
            var want=new Vector3(back.x,height,-back.y);
            want.y=Mathf.Max(want.y,Move10Base(back)+.55f);
            // Not inside a car, fence or wall that the footprints do not know.
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(s.Distance(back,out _)<.2f&&want.y<s.y1+.25f&&want.y>s.y0)want.y=s.y1+.3f;
            }
            var eye=Vector3.Lerp(m10CamEye,want,1-Mathf.Exp(-dt*9));
            eye=Fall263Step(eye,dt,shot);
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(m10CamLook-eye));
            lens.fieldOfView=58;
        }
        // Seconds the eye has waited behind a wall, and seconds the arc has run over its time.
        float fall263Stuck,fall263Late;
        void Fall263Recover(float dt){
            var view=lens.transform;
            var target=view.position;
            // Carry the last visible eye around the walker, even when they stand facing back.
            var from=Move10Map(m10CamEye)-player;
            var to=Move10Map(target)-player;
            float left=Mathf.Max(0,m10CamBlend-dt*1.4f);
            float t=left==0?1:1-Mathf.SmoothStep(0,1,left)/Mathf.SmoothStep(0,1,m10CamBlend);
            float bearing=Bearing(from),range=Mathf.Lerp(from.magnitude,to.magnitude,t);
            float turn=Way(bearing,Bearing(to),range,out _);
            var back=Toward(bearing+turn*t);
            var at=player+back*Room(player,back,range);
            var next=left==0?target:new Vector3(at.x,Mathf.Lerp(m10CamEye.y,target.y,t),-at.y);
            var eye=Fall263Step(next,dt,false);
            // Finish the arc before releasing the lens on a long turn.
            // The walking camera moves on, so a few centimeters are close enough, and it never waits long.
            if(left==0&&fall263Late<.5f&&(eye-target).sqrMagnitude>.0025f&&Fall263Clear(target)){fall263Late+=dt;left=m10CamBlend;}
            // A point on the walking sight line gives the exact walking rotation at the end.
            var focus=target+view.forward*Mathf.Max(1,to.magnitude);
            m10CamLook=Vector3.Lerp(m10CamLook,focus,t);
            view.SetPositionAndRotation(eye,Quaternion.LookRotation(m10CamLook-eye));
            lens.fieldOfView=Mathf.Lerp(lens.fieldOfView,58,Mathf.SmoothStep(0,1,left));
            m10CamBlend=left;
        }
        Vector3 Fall263Step(Vector3 goal,float dt,bool shot){
            // The hillside under an intermediate eye can be higher than either endpoint.
            float travel=Mathf.Min((shot?18:14)*dt,.7f);
            var eye=Vector3.MoveTowards(m10CamEye,goal,travel);
            for(int i=0;i<6;i++){
                var at=Move10Map(eye);
                eye.y=Mathf.Max(eye.y,data.Height(at)+.26f);
                if((eye-m10CamEye).sqrMagnitude<=travel*travel+.00001f&&Fall263Clear(eye)){
                    if((eye-goal).sqrMagnitude<(m10CamEye-goal).sqrMagnitude-.0001f||(eye-goal).sqrMagnitude<.25f)fall263Stuck=0;
                    else fall263Stuck+=dt;
                    if(fall263Stuck<.4f)return m10CamEye=eye;
                    break;
                }
                if(i==2){
                    // Retract around a corner instead of waiting against the wall.
                    eye=Vector3.MoveTowards(m10CamEye,new Vector3(player.x,m10CamEye.y,-player.y),travel);
                }else eye=Vector3.Lerp(m10CamEye,eye,.5f);
            }
            if(Fall263Clear(m10CamEye)){
                // A wall between the eye and the player: cut to the free side instead of staying behind.
                if((fall263Stuck+=dt)<.4f||!Fall263Clear(goal))return m10CamEye;
                fall263Stuck=0;
                return m10CamEye=goal;
            }
            // A moving obstacle may have covered the previous eye.
            var center=new Vector3(player.x,m10CamLook.y+.5f,-player.y);
            for(int i=0;i<=24;i++){
                eye=Vector3.Lerp(m10CamEye,center,i/24f);
                var at=Move10Map(eye);
                eye.y=Mathf.Max(eye.y,data.Height(at)+.26f);
                if(!Move10EyeFree(eye))continue;
                for(int j=0;j<m10Count;j++){
                    var s=m10Near[j];
                    if(s.Distance(at,out _)<.02f)eye.y=Mathf.Max(eye.y,Move10Height(s,at)+.05f);
                }
                return m10CamEye=eye;
            }
            return m10CamEye=Fall263Clear(goal)?goal:m10CamEye;
        }
        bool Fall263Clear(Vector3 eye){
            if(!Move10EyeFree(eye))return false;
            var at=Move10Map(eye);
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(eye.y>s.y0&&eye.y<Move10Height(s,at)&&s.Distance(at,out _)<.02f)return false;
            }
            return true;
        }
        bool Move10EyeFree(Vector3 eye){
            var at=Move10Map(eye);
            if(eye.y<data.Height(at)+.25f)return false;
            foreach(var h in slideWalls)if(!h.low&&h.Contains(at,.1f,true))return false;
            return true;
        }
    }
}
