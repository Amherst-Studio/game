#if AMHERST_TESTS
using System.Collections;
using System.IO;
using Timer308=System.Diagnostics.Stopwatch;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool play308Finished,climbFinished496;
        int climbSnaps496;
        static readonly string[] names308={
            "own_idle","own_idle_b","own_walk_start","own_run_start","own_walk_stop","own_run_stop",
            "own_walk","own_jog","own_run","own_sprint","own_turn_90_l","own_turn_180_l","own_pivot_180",
            "own_back","own_side_l","own_crouch_idle","own_crouch_walk","own_stairs_up","own_stairs_down",
            "own_jump","own_leap","own_fall","own_land","own_land_hard","own_vault","own_climb"
        };
        readonly bool[] shown308=new bool[names308.Length];
        Film308 film308;
        Vector3 camera308,root308;
        float view308;

        void Play308Begin(){
            if(film308==null)return;
            camera308=lens.transform.position;root308=walker.position;view308=m10CamY;
        }
        void Play308End(){
            if(film308==null)return;
            float movement=Mathf.Max(Vector3.Distance(camera308,lens.transform.position),Mathf.Abs(view308-m10CamY));
            film308.camera=Mathf.Max(film308.camera,Mathf.Max(movement,Vector3.Distance(root308,walker.position)));
        }
        void Play308Raw()=>film308?.Sample(folk9Me,fade308.Key);

        Solid8Shape Move277Box(Vector2 at,Vector2 way,float extent,float height){
            float y=Move10Base(at);
            return new Solid8Shape{source=Solid8Source.Mesh,c=at,axis=new Vector2(-way.y,way.x),
                hx=2,hz=extent,walk=M10Radius,y0=y-.2f,y1=y+height};
        }

        bool Move277Lane(Vector2 center,float length,out Vector2 at,out Vector2 way,bool studio=false){
            at=way=default;
            for(int i=0;i<550;i++){
                var p=center+new Vector2(Valley.Hash01(i,32)-.5f,Valley.Hash01(i,69)-.5f)*170;
                if(!RoadNear(p,out var road)||road.width<2)continue;
                p=road.point;
                var dir=Direction(road.heading)*(i%2==0?1:-1);
                if(town.Tile(p)==null||data.spans.At(p)!=null||town.Blocked(p,.32f))continue;
                if(Move10Run(p,dir,length)<length)continue;
                if(studio){
                    float y=Move10Base(p);
                    var across=Hit132World(new Vector2(-dir.y,dir.x))*FilmDistance308;
                    bool clear=true;
                    for(float d=0;d<=length;d+=.5f){
                        var q=p+dir*d;
                        var chest=Hit132World(q)+Vector3.up*(y+1);
                        if(Mathf.Abs(Move10Base(q)-y)>.14f||!ClearTalk32(chest,chest+across)||
                            !ClearTalk32(chest,chest-Hit132World(dir)*FilmDistance308)){clear=false;break;}
                    }
                    if(!clear)continue;
                }
                at=p;way=dir;
                return true;
            }
            return false;
        }

        struct Plant308Sample {
            bool planted,toe;
            Vector3 origin;
            internal float worst;
            internal int samples;
            int start;
            Folk9Clip first;
            internal int begin,end;
            internal Folk9Clip source,target;
            internal void Read(BodySide leg,bool down,int frame,Folk9Clip clip){
                if(!down){planted=false;return;}
                // Observe the sole even if the solve lost its pin.
                bool tip=leg.toe.position.y-leg.toeHeight<leg.ankle.position.y-leg.heelHeight+(toe?.008f:-.008f);
                var point=tip?leg.toe.position:leg.ankle.position;
                if(!planted||toe!=tip){origin=point;toe=tip;planted=true;start=frame;first=clip;return;}
                var delta=point-origin;
                delta.y=0;
                if(samples==0||delta.magnitude>worst){
                    worst=delta.magnitude;begin=start;end=frame;source=first;target=clip;
                }
                samples++;
            }
        }


        // Sample each input alone at its two actual play times on an identical avatar.
        sealed partial class Film308 {
            readonly Transform[] joints,reference;
            readonly Quaternion[] previous,from,turned;    // turned: what each joint turned in the frame before
            readonly Quaternion[] before;
            readonly Quaternion[] climbMix496,climbDelta496;
            readonly float[] climbHit496;
            readonly bool[] faceMotion536;
            readonly float[] naturalSnap;                // and its largest change of speed there
            readonly float[] natural;                    // each joint's own largest step in the source clips
            readonly Folk9Pose prior=new(),single=new();
            readonly Folk9Body actor;
            Folk9Clip last,lead;
            int key,oldKey;
            Plant308Sample left,right;
            internal int frames,changes,samples;
            internal readonly bool[] shown=new bool[names308.Length];
            internal bool Saw(string clip)=>shown[System.Array.IndexOf(names308,clip)];
            byte support;
            float leadPhase;
            internal float camera,added,jump;
            // A 42-degree blink closes in 57 ms, about 18 degrees in its fastest frame.
            internal const float FaceLimit536=20;
            internal float faceStep536;
            internal Transform faceJoint536;
            internal int faceFrame536;
            internal string FaceReport536=>Move10F($"face={faceStep536:F2}deg/{FaceLimit536:F0} {faceJoint536?.name} frame={faceFrame536}");
            internal Transform worst;
            internal int worstFrame;
            internal float gameStep,sourceStep,snap;     // snap: the largest change of a joint's speed from one frame to the next
            internal Transform snapJoint;
            internal int snapFrame,snaps;
            internal string Hold {
                get {
                    bool useLeft=right.samples==0||left.samples>0&&left.worst>=right.worst;
                    var h=useLeft?left:right;
                    return Holds==0?"none":$"{(useLeft?"left":"right")} {h.source.name}->{h.target.name} frames={h.begin}-{h.end}";
                }
            }
            internal float Slide=>Mathf.Max(left.worst,right.worst);
            internal int Holds=>left.samples+right.samples;

            internal Film308(Folk9Body source,Folk9Body actor){
                this.actor=actor;joints=source.joints;
                reference=new Transform[joints.Length];
                faceMotion536=new bool[joints.Length];
                climbMix496=new Quaternion[joints.Length];
                climbDelta496=new Quaternion[joints.Length];
                climbHit496=new float[joints.Length];
                previous=new Quaternion[joints.Length];from=new Quaternion[joints.Length];turned=new Quaternion[joints.Length];natural=new float[joints.Length];
                before=new Quaternion[joints.Length];naturalSnap=new float[joints.Length];
                for(int i=0;i<joints.Length;i++){
                    string name=joints[i].name;
                    // Face127 drives blinks and gaze separately from the movement clips.
                    faceMotion536[i]=name.StartsWith("FACIAL_",System.StringComparison.Ordinal)||
                        name.EndsWith("_Eye",System.StringComparison.Ordinal);
                    foreach(var bone in actor.joints)if(name==bone.name){reference[i]=bone;break;}
                    if(!reference[i])throw new System.InvalidOperationException(name);
                }
            }
            internal void Sample(Folk9Pose pose,int state){
                // Measure the mixer before the wall, pelvis and limb targets move the bones.
                for(int i=0;i<joints.Length;i++){
                    var q=joints[i].localRotation;
                    if(samples>0){
                        var delta=q*Quaternion.Inverse(climbMix496[i]);
                        if(samples>1)climbHit496[i]=Quaternion.Angle(climbDelta496[i],delta);
                        climbDelta496[i]=delta;
                    }
                    climbMix496[i]=q;
                }
                key=state;samples++;support=pose.Support();lead=null;
                System.Array.Clear(natural,0,natural.Length);System.Array.Clear(naturalSnap,0,naturalSnap.Length);
                float weight=0;
                for(int k=0;k<pose.count;k++){
                    var layer=pose.layers[k];
                    if(layer.weight>weight){lead=layer.clip;leadPhase=layer.phase;weight=layer.weight;}
                    // An incoming clip has no preceding sample in the mix yet.
                    float nearest=.25f,phase=layer.phase-1f/(60*layer.clip.length);
                    phase=layer.clip.Loops?Mathf.Repeat(phase,1):Mathf.Max(0,phase);
                    for(int j=0;j<prior.count;j++){
                        var old=prior.layers[j];
                        if(old.clip!=layer.clip)continue;
                        float d=Mathf.Abs(layer.phase-old.phase);
                        if(layer.clip.Loops)d=Mathf.Min(d,1-d);
                        if(d<nearest){nearest=d;phase=old.phase;}
                    }
                    if(phase==layer.phase)continue;
                    float earlier=phase-(layer.phase-phase-(layer.clip.Loops?Mathf.Round(layer.phase-phase):0));
                    earlier=layer.clip.Loops?Mathf.Repeat(earlier,1):Mathf.Max(0,earlier);
                    single.Begin(true,true);single.Add(layer.clip,earlier,1);single.Apply(actor);
                    for(int i=0;i<joints.Length;i++)before[i]=reference[i].localRotation;
                    single.layers[0].phase=phase;single.Apply(actor);
                    for(int i=0;i<joints.Length;i++)from[i]=reference[i].localRotation;
                    single.layers[0].phase=layer.phase;single.Apply(actor);
                    for(int i=0;i<joints.Length;i++){
                        var now=reference[i].localRotation;
                        natural[i]=Mathf.Max(natural[i],Quaternion.Angle(from[i],now));
                        naturalSnap[i]=Mathf.Max(naturalSnap[i],Quaternion.Angle(from[i]*Quaternion.Inverse(before[i]),now*Quaternion.Inverse(from[i])));
                    }
                }
                prior.count=pose.count;
                System.Array.Copy(pose.layers,prior.layers,pose.count);
            }
            struct Hand374 { internal float w,raw,bend; }
            Folk9Soles soles348;
            Hand374 leftHand374,rightHand374;
            float bodyY364,walkerY364,hips348,bodyFwd354,bodySide354,bodyYaw354;
            int told348;
            static string Leg348(in Folk9Foot f)=>
                Move10F($"{(f.Planted?(f.OnToe?"down/toe":"down/heel"):f.Swing308?"swing":"free")}{(f.Missed308?"!":"")} raw={f.rawFlex321:F1} bend={f.flex321:F1} may={f.change347:F1} level={f.Level308:F3} settle={f.Settle335:F3} shoe={f.Ankle364.y:F3} clip={f.Raw370:F3}");
            static string Snap433(in Folk9Foot f)=>
                Move10F($"{(f.Planted?(f.OnToe?"toe":"heel"):f.Swing308?"swing":"free")}/{f.rawFlex321:F1}/{f.flex321:F1}");
            static int ClimbBrace496(in Folk9Soles feet)=>
                (feet.left.Planted&&feet.left.brace443?1:0)|(feet.right.Planted&&feet.right.brace443?2:0);
            static Hand374 ReadHand374(BodySide arm){
                if(arm.edge374.frame==Time.frameCount)
                    return new Hand374{w=arm.edge374.weight,raw=arm.edge374.rawFlex,bend=arm.edge374.flex};
                float angle=Elbow374(arm);
                return new Hand374{w=0,raw=angle,bend=angle};
            }
            static string HandText374(in Hand374 h)=>Move10F($"w={h.w:F2} raw={h.raw:F1} bend={h.bend:F1}");
            internal void Read(Homecoming game,CastRig peer489=null){
                bool change=frames>0&&(key!=oldKey||lead!=last);
                // A joint is held against its own source, never against a faster one elsewhere in the body.
                float peak=0,over=float.MinValue,moved=0,own=0;Transform joint=null;
                for(int i=0;i<joints.Length;i++){
                    // A ragdoll can change its root facing without moving its hips.
                    var q=peer489!=null&&joints[i]==peer489.pelvis?joints[i].rotation:joints[i].localRotation;
                    if(frames>0){
                        float step=Quaternion.Angle(previous[i],q);
                        if(faceMotion536[i]){
                            if(step>faceStep536){faceStep536=step;faceJoint536=joints[i];faceFrame536=frames;}
                            previous[i]=q;
                            continue;
                        }
                        peak=Mathf.Max(peak,step);
                        if(step-natural[i]>over){over=step-natural[i];moved=step;own=natural[i];joint=joints[i];}
                        // A fast leg turns as far in each frame. A jerk turns far in one and not in its neighbor.
                        var turn=q*Quaternion.Inverse(previous[i]);
                        float hit=frames>1?Quaternion.Angle(turned[i],turn):0;
                        turned[i]=turn;
                        if(peer489==null&&hit>6&&hit-naturalSnap[i]>4){
                            snaps++;
                            var rig=game.activePerson;
                            var feet=game.anim124Floor;
                            Debug.Log(Move10F($"play308 snap frame={frames} {joints[i].name} game={hit:F1} source={naturalSnap[i]:F1} speed={Quaternion.Angle(Quaternion.identity,turn):F1} clip={lead?.name} L {Snap433(soles348.left)}>{Snap433(game.anim124Floor.left)} R {Snap433(soles348.right)}>{Snap433(game.anim124Floor.right)} sink={soles348.sink347:F3}>{feet.sink347:F3} mix={climbHit496[i]:F2} grip={leftHand374.w:F2}>{ReadHand374(rig.left).w:F2}/{rightHand374.w:F2}>{ReadHand374(rig.right).w:F2} brace={ClimbBrace496(soles348)}>{ClimbBrace496(feet)} hips={(feet.shift443-soles348.shift443).magnitude*100:F2}cm"));
                            if(hit>snap){snap=hit;snapJoint=joints[i];snapFrame=frames;}
                        }
                    }
                    previous[i]=q;
                }
                if(lead==null)return;
                if(frames==0||change){
                    for(int i=0;i<names308.Length;i++){
                        string name=names308[i];
                        if(lead.name!=name&&!(lead.name.Length==name.Length+6&&lead.name.StartsWith(name,System.StringComparison.Ordinal)&&
                            lead.name.EndsWith("_other",System.StringComparison.Ordinal)))continue;
                        shown[i]=game.shown308[i]=true;
                        break;
                    }
                    if(peer489==null)Debug.Log(Move10F($"play308 frame={frames} state={game.m10State}/{game.step20} {last?.name}->{lead.name} phase={leadPhase:F3} key={oldKey}->{key} joint step={peak:F2} deg slide={100*Slide:F3}cm"));
                    else Note489(lead);
                }
                if(change)changes++;
                jump=Mathf.Max(jump,peak);
                if(joint&&over>added){
                    added=over;worst=joint;worstFrame=frames;gameStep=moved;sourceStep=own;
                }
                if(peer489!=null){
                    Feet489(peer489);
                    return;
                }
                // Name what each leg did in the frame before a jerk and in the frame itself.
                float hips=game.activePerson.pelvis.position.y-game.m10Y;
                var body=game.activePerson.body;
                var offset=body.position-game.walker.position;
                float bodyFwd=Vector3.Dot(offset,game.walker.forward)*100f;
                float bodySide=Vector3.Dot(offset,game.walker.right)*100f;
                float bodyYaw=body.eulerAngles.y;
                var soles=game.anim124Floor;
                var leftHand=ReadHand374(game.activePerson.left);
                var rightHand=ReadHand374(game.activePerson.right);
                if(frames>0&&over>4&&told348<40){
                    told348++;
                    Debug.Log(Move10F($"play308 jerk frame={frames} {joint.name} game={moved:F1} source={own:F1} clip={lead.name} hips={hips-hips348:F3} sink={soles348.sink347:F3}->{soles.sink347:F3} y={bodyY364:F3}/{walkerY364:F3}->{body.position.y:F3}/{game.walker.position.y:F3} body=({bodyFwd354:F1},{bodySide354:F1})->({bodyFwd:F1},{bodySide:F1})cm yaw={bodyYaw354:F1}->{bodyYaw:F1} L {Leg348(soles348.left)} -> {Leg348(soles.left)} R {Leg348(soles348.right)} -> {Leg348(soles.right)} LH {HandText374(leftHand374)} -> {HandText374(leftHand)} RH {HandText374(rightHand374)} -> {HandText374(rightHand)}"));
                }
                hips348=hips;soles348=soles;leftHand374=leftHand;rightHand374=rightHand;bodyY364=body.position.y;walkerY364=game.walker.position.y;bodyFwd354=bodyFwd;bodySide354=bodySide;bodyYaw354=bodyYaw;
                // Takeoff marks precede lift in the source. The motor has already left the ground.
                if(game.m10State==M10.Air)support=0;
                Feet489(game.activePerson);
            }
            void Feet489(CastRig rig){
                left.Read(rig.left,(support&1)!=0,frames,lead);
                right.Read(rig.right,(support&2)!=0,frames,lead);
                last=lead;oldKey=key;frames++;
            }
        }

        IEnumerator Play308People(Vector2 lane,Vector2 way){
            var cast=new Events16Rig();
            Events16CastMake(cast,0,Color.white);
            try{
                if(!(cast.held is CastRig rig)){Move10Line(false,"play308 missing pedestrian");yield break;}
                const float dt=1/60f;
                var facing=Quaternion.Euler(0,Heading(way)*Mathf.Rad2Deg,0);
                for(int pass=0;pass<2;pass++){
                    var point=lane+way*(pass==0?1:26);
                    long ticks=0,allocated=0;
                    int count=0;
                    for(int n=0;n<120;n++){
                        point+=way*(M10WalkSpeed*dt);
                        cast.root.transform.SetPositionAndRotation(data.World(point,.004f),facing);
                        rig.body.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                        long bytes=System.GC.GetAllocatedBytesForCurrentThread();
                        long start=Timer308.GetTimestamp();
                        FolkSteps48(rig,n*dt,dt,M10WalkSpeed,cadence59:1);
                        long cost=Timer308.GetTimestamp()-start;
                        if(n>=30){
                            ticks+=cost;allocated+=System.GC.GetAllocatedBytesForCurrentThread()-bytes;count++;
                        }
                        yield return null;
                    }
                    Move10Line(count==90&&ticks>0&&allocated==0,Move10F($"play308 pedestrian distance={(rig.body.position-Valley.CamPos).magnitude:F1}m n={count} mean={Move10Ms(ticks)/count:F4}ms allocated={allocated}B"));
                }
            }finally{if(cast.root)Destroy(cast.root);}
        }

        IEnumerator Play308BlockedTurn(Vector2 lane,Vector2 way){
            Move10Put(lane,Heading(way));
            folk9Traveler=-1;
            yield return Move10Frames(22);
            m10InDir=way;m10InRun=true;
            yield return Move10Frames(68);
            int attempts=m10Vaults+m10Mantles;
            m10InDir=-way;
            var end=new WaitForEndOfFrame();
            int duration=0;
            bool stopped=false;
            float pitch=0;
            try{
                for(int n=0;n<115;n++){
                    yield return end;
                    if(move277Turning)duration=n+1;
                    if(n==30){
                        m10Block=Move277Box(player-way*.65f,way,.075f,1.13f);
                        m10Block.hx=.09f;
                        m10HasBlock=true;
                    }
                    if(n>30&&move277Blocked>0)stopped=true;
                    if(n>60){
                        var line=activePerson.head.position-activePerson.pelvis.position;
                        pitch=Mathf.Max(pitch,Vector3.Angle(line,Vector3.up));
                    }
                }
                Move10Line(stopped&&duration>0&&duration<=36&&attempts==m10Vaults+m10Mantles&&pitch<30&&m10State==M10.Ground,
                    Move10F($"play308 blocked turn stopped={stopped} duration={duration}f peak tilt={pitch:F1} traversals={m10Vaults+m10Mantles-attempts}"));
            }finally{m10HasBlock=m10InRun=false;m10InDir=default;}
        }

        float FilmDistance308=>1.65f*PlayerSize/Mathf.Tan(lens.fieldOfView*.5f*Mathf.Deg2Rad);

        // Pick a side once for the whole flight, including the upper landing.
        int Open308(Vector2 lane,Vector2 way,Vector3 offset){
            int clear=0;
            for(int i=0;i<=8;i++){
                var chest=Hit132World(lane+way*(i*.5f))+Vector3.up*(m10Y+1+i*.18f);
                if(ClearTalk32(chest,chest+offset))clear++;
            }
            return clear;
        }

        // Measure the rendered lens against the capsule. Animated joints can move several inches per stride.
        struct View536 {
            float distance,horizontal,height,maxRange,maxHeight;
            int cut,frame,samples,walls,cuts;
            Vector3 lastEye536;
            Collider obstacle536,lastObstacle536;
            int peakFrame536;
            float peakMove536;
            Vector3 lastRoot536;
            bool gap;
            internal void Read(Homecoming game){
                var lens=game.lens;
                var eye=lens.transform.position;
                var delta=eye-game.walker.position;
                var shoulder=game.current67?.shoulder;
                var obstacle=shoulder?shoulder.CurrentObstacle:null;
                float range=(delta-Vector3.up*1.62f).magnitude;
                float radius=new Vector2(delta.x,delta.z).magnitude;
                if(samples>0){
                    gap|=Time.frameCount!=frame+1;
                    if(game.cut536!=cut)cuts++;
                    else{
                        float rangeStep=Mathf.Max(Mathf.Abs(range-distance),Mathf.Abs(radius-horizontal));
                        float upStep=Mathf.Abs(eye.y-height);
                        if(Mathf.Max(rangeStep,upStep)>Mathf.Max(maxRange,maxHeight)){
                            peakFrame536=samples;
                            peakMove536=Vector3.Distance(game.walker.position,lastRoot536);
                            obstacle536=obstacle?obstacle:lastObstacle536;
                        }
                        maxRange=Mathf.Max(maxRange,rangeStep);
                        maxHeight=Mathf.Max(maxHeight,upStep);
                        // A thin wall can fall entirely between two clear samples.
                        if(Physics.Linecast(lastEye536,eye,Outside67,QueryTriggerInteraction.Ignore))walls++;
                    }
                }
                lastObstacle536=obstacle;lastRoot536=game.walker.position;
                lastEye536=eye;frame=Time.frameCount;cut=game.cut536;
                distance=range;horizontal=radius;height=eye.y;samples++;
                // Include the room's camera-only shapes and check the near plane even on cuts.
                float near=lens.nearClipPlane;
                var a=lens.ViewportToWorldPoint(new Vector3(0,0,near));
                var b=lens.ViewportToWorldPoint(new Vector3(1,1,near));
                var turn=lens.transform.rotation;
                var half=Quaternion.Inverse(turn)*(b-a)*.5f;
                if(!float.IsFinite(range+height)||game.Wall278(eye,out _,out _)||
                    Physics.CheckSphere(eye,.015f,Outside67,QueryTriggerInteraction.Ignore)||
                    Physics.CheckBox((a+b)*.5f,new Vector3(Mathf.Abs(half.x),Mathf.Abs(half.y),.005f),
                        turn,Outside67,QueryTriggerInteraction.Ignore))walls++;
            }

            internal void Report(Homecoming game,string scene,bool exercised){
                game.Move10Line(exercised&&!gap&&samples-cuts>=30&&walls==0&&maxRange<=.03f&&maxHeight<=.03f,
                    Move10F($"play308 camera {scene} exercised={exercised} frames={samples} gap={gap} cuts={cuts} walls={walls} max range={maxRange*100:F3}cm height={maxHeight*100:F3}cm peakFrame={peakFrame536} rootStep={peakMove536*100:F2}cm obstacle={(obstacle536?obstacle536.name:"none")}"));
            }
        }

        IEnumerator Views536(Vector2 lane,Vector2 way){
            var end=new WaitForEndOfFrame();
            SetView33(ViewNormal);
            Move10Put(lane+way*4,Heading(way));
            yield return Move10Frames(30);
            var view=new View536();
            bool other=false;
            try{
                for(int i=0;i<105;i++){
                    if(i==12)ChooseTraveler(1);
                    if(i==60)ChooseTraveler(0);
                    yield return end;
                    view.Read(this);
                    other|=traveler==1&&activePerson==travelers[1];
                }
                view.Report(this,"switch players",other&&traveler==0);
                var host=Rooms19Host.Live;
                // The diner cuts to its interior. CVS has a continuous, all-day entrance.
                int entrance=-1,diner=-1;
                if(host!=null)for(int i=0;i<host.Count;i++){
                    if(host.Room(i).name=="cvs")entrance=i;
                    if(host.Room(i).name=="diner")diner=i;
                }
                if(diner<0||host.Doors(diner).Length==0){Move10Line(false,"play308 camera diner crouch: diner door missing");yield break;}
                if(entrance<0){Move10Line(false,"play308 missing CVS");yield break;}
                var door=host.Doors(entrance)[0];
                var inside=Direction(host.DoorHeading(entrance,0)*Mathf.Deg2Rad);
                yield return Move10Visit(door-inside*3);
                host.Load(entrance);
                for(int i=0;i<360&&host.Loaded(entrance) is {failed:false} site&&
                    (site.aperture==null||!site.aperture.Ready);i++)yield return null;
                for(int pass=0;pass<2;pass++){
                    SetView33(pass==0?ViewNormal:3);
                    Move10Put(door-inside*.42f,Heading(inside));
                    yield return Move10Frames(40);
                    view=default;
                    float standing=lens.transform.position.y,low=standing;
                    bool doorway=false;
                    for(int i=0;i<112;i++){
                        if(i==8||i==60)Move277Crouched=i==8;
                        yield return end;
                        view.Read(this);
                        low=Mathf.Min(low,lens.transform.position.y);
                        doorway|=Move277Lower>.99f&&weight67>.9f&&host.AtDoor(player,out _,out _)==entrance;
                    }
                    float drop=standing-low;
                    view.Report(this,pass==0?"door crouch":"door crouch eyes",doorway&&
                        Mathf.Abs(drop-.46f*PlayerSize)<.03f&&Mathf.Abs(standing-lens.transform.position.y)<.03f);
                }
                SetView33(ViewNormal);
                door=host.Doors(diner)[0];
                inside=Direction(host.DoorHeading(diner,0)*Mathf.Deg2Rad);
                yield return Move10Visit(door-inside*3);
                if(!WallSpot536(door,inside,out var wall)){Move10Line(false,"play308 camera diner crouch: diner wall not found");yield break;}
                Move10Put(wall-inside*.85f,Heading(-inside));
                yield return Move10Frames(35);
                view=default;
                float start=footDistance;
                for(int i=0;i<95;i++){
                    m10InDir=i>=8&&i<38?inside:default;
                    yield return end;
                    view.Read(this);
                }
                bool pushed=footDistance<1.5f&&footDistance<start-.25f;
                view.Report(this,"shoulder at wall",pushed);
                if(!pushed||!Move277OnFoot||(player-wall).sqrMagnitude>1){
                    Move10Line(false,"play308 camera diner crouch: did not reach the diner wall with the camera pushed in");
                    yield break;
                }

                var beside=player;
                bool stood=false,crouched=false,rose=false;
                int framed=0,shown=0,hiddenFramed=0,headCuts=0;
                for(int i=0;i<300;i++){
                    if(i==12||i==72)Move277Crouched=i==12;
                    m10InDir=i>=132&&i<264?-inside:default;
                    yield return end;
                    if(Move277OnFoot&&footDistance<1.5f){
                        if(i<12)stood|=Move277Lower<.01f;
                        else if(i<72)crouched|=Move277Lower>.99f;
                        else if(i<132)rose|=Move277Lower<.01f;
                    }
                    // Use the capsule even when the hidden rig stops animating.
                    var feet=walker.position;
                    var head=feet+Vector3.up*((1.62f-.46f*Move277Lower)*PlayerSize);
                    float radius=.24f*PlayerSize;
                    bool visible=walker.gameObject.activeInHierarchy;
                    if(InFrame536(lens.WorldToViewportPoint(feet),lens.nearClipPlane)&&
                        InFrame536(lens.WorldToViewportPoint(head+Vector3.up*radius),lens.nearClipPlane)){
                        framed++;
                        if(!visible)hiddenFramed++;
                    }
                    if(visible){
                        shown++;
                        if(lens.WorldToViewportPoint(head).z-radius<lens.nearClipPlane)headCuts++;
                    }
                }
                float away=Vector2.Dot(beside-player,inside);
                Move10Line(stood&&crouched&&rose&&away>1&&footDistance>1.5f&&framed>0&&shown>0&&hiddenFramed==0&&headCuts==0,
                    Move10F($"play308 camera diner crouch stood={stood} crouched={crouched} rose={rose} away={away:F2}m range={footDistance:F2} framed={framed} shown={shown} hiddenFramed={hiddenFramed} headCuts={headCuts}"));
            }finally{
                if(traveler!=0)ChooseTraveler(0);
                m10InDir=default;Move277ClearOrder();SetView33(ViewNormal);
            }
        }

        static bool InFrame536(Vector3 p,float near)=>p.z>near&&p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1;

        bool WallSpot536(Vector2 door,Vector2 inside,out Vector2 wall){
            var side=new Vector2(-inside.y,inside.x);
            for(int k=0;k<32;k++){
                var spot=door+side*((k%2==0?1:-1)*(2.8f+.4f*(k/2)));
                for(float d=.35f;d<5;d+=.2f){
                    var at=spot-inside*d;
                    if(town.Blocked(at,.28f)||town.Blocked(at-inside*.85f,.28f)||town.CameraRange(at,inside,2,true)>1)continue;
                    wall=at;return true;
                }
            }
            wall=default;return false;
        }

        IEnumerator Play308Probe(Vector2 lane,Vector2 way,bool climb496){
            bool film=!climb496&&Valley.Has("-playGifs308");
            climbSnaps496=0;
            if(Valley.Headless||coop16On){Move10Line(false,"play308 needs offline graphics");yield break;}
            Time.captureFramerate=60;yield return null;
            Debug.Log(Move10F($"play308 timestep {Time.deltaTime*1000:F2} ms"));
            cleanFrame=showStats=onFootView=false;
            trafficNone=crash8NoParked=true;Valley.TrafficCap=0;
            ResetTraffic();SolidClear();FolkClear();
            if(traveler!=0||traveler==Danny14){Move10Line(false,"play308 needs the standard traveler");yield break;}
            var set=folk9Library.players[activePerson.person.female?1:0];
            System.Array.Clear(shown308,0,shown308.Length);
            foreach(string name in names308)
                Move10Line(set.clips.TryGetValue(name,out var clip)&&clip.contact.Length>0&&clip.travel.Length==clip.contact.Length+1,
                    "play308 loaded "+name);
            if(move10Fails>0)yield break;
            if(!film){
                yield return Play308People(lane,way);
                yield return Play308BlockedTurn(lane,way);
            }
            if(!Move277Lane(lane,27,out var start,out var forward,true)){
                Move10Line(false,"play308 no clear level film lane");yield break;
            }
            lane=start;way=forward;
            yield return Move10Visit(lane);
            if(!film&&!climb496){
                yield return Views536(lane,way);
                yield return Move10Visit(lane);
            }
            var blur=gfx15.blur;
            var host=new GameObject("Clip reference");
            if(film)gfx15.blur=0;
            host.transform.position=Vector3.down*500;
            try{
                var rig=new CastRig(0,host.transform);
                rig.body.gameObject.SetActive(true);
                var actor=new Folk9Body(folk9Library,rig.person.female?1:0,rig.body,rig.named);
                using var take=film?new Gif235Take(this,100):null;
                if(film)yield return take.Prepare();
                var scenes=film?new[]{"walk","walk-stop","walk-sprint","sprint-stop","reverse","jump","leap","fall-hard","vault","climb","stairs"}:
                    new[]{"idle","walk","walk-stop","walk-sprint","sprint-stop","turn90","turn180","reverse","back","side","crouch",
                        "jump","leap","fall-hard","vault","low-vault","climb","low-climb","stairs","down"};
                foreach(string scene in scenes){
                    if(scene=="stairs"){
                        yield return Move10Visit(new Vector2(733,-1130));
                        if(!town.Move277Flight(out lane,out way,out _)){Move10Line(false,"play308 stairs missing");break;}
                    }
                    if(scene=="down"){lane=player;way=-way;}
                    yield return Take308(scene,lane,way,false,actor,take,climb496);
                    if(film)yield return Take308(scene,lane,way,true,actor,take);
                }
                if(!film)for(int i=0;i<names308.Length;i++)Move10Line(shown308[i],"play308 led "+names308[i]);
                if(climb496)Move10Line(climbSnaps496<=30,$"climb496 total snaps={climbSnaps496} limit=30");
                play308Finished=true;
            }finally{
                film308=null;gfx15.blur=blur;Destroy(host);
            }
        }
        IEnumerator Take308(string scene,Vector2 lane,Vector2 way,bool side,Folk9Body actor,Gif235Take take,bool climb496=false){
            bool vault=scene is "vault" or "low-vault",climb=scene is "climb" or "low-climb",stairs=scene is "stairs" or "down",stop=scene=="sprint-stop";
            bool still=scene=="idle",turn=scene is "turn90" or "turn180",strafe=scene is "back" or "side";
            float since=street13SinceSwing;
            bool reverse=scene=="reverse",leap=scene=="leap",drop=scene=="fall-hard",jump=scene=="jump",sprint=scene=="walk-sprint";
            string name=scene+(side?"-side":"-behind");
            ReleaseCamera();
            float bearing=Heading(way);
            Move10Put(lane,bearing+(scene=="back"?Mathf.PI:scene=="side"?Mathf.PI*.5f:0));folk9Traveler=-1;
            GameObject wall=null;
            try{
                if(vault||climb){
                    m10Block=Move277Box(lane+way*(climb?1.55f:4.75f),way,climb?1:.15f,scene=="low-climb"?1.44f:climb?2.2f:scene=="low-vault"?.52f:.95f);
                    m10HasBlock=true;wall=Move10ShowWall();
                }
                yield return Move10Frames(30);
                var measure=film308=new Film308(folk9Travelers[traveler],actor);
                int frames=still?Mathf.CeilToInt(folk9Library.players[0].clips["own_idle"].length*60)+45:
                    sprint?300:reverse||stop?240:180;
                int count=0,resets=m10Resets,hidden=0;
                bool saw=false,landed=false,clean=true,seenWalk=false,seenRun=false;
                float y=m10Y;
                var end=new WaitForEndOfFrame();
                var across=Hit132World(new Vector2(-way.y,way.x))*FilmDistance308;
                if(take!=null&&stairs&&Open308(lane,way,-across)>Open308(lane,way,across))across=-across;
                var offset=side?across:-Hit132World(way)*FilmDistance308;
                var angle=Quaternion.LookRotation(-offset);
                float launchSpeed=0;
                bool continuous=true;
                bool watch=take==null&&!climb496&&(reverse||scene=="down");
                var view=new View536();
                for(int n=0;n<frames;n++){
                    Input489(scene,way,bearing,n);
                    if(leap&&n==78)launchSpeed=m10Vel.magnitude;
                    if(take!=null)DirectedShot536(walker.position+Vector3.up*PlayerSize+offset,angle,lens.fieldOfView);
                    yield return end;
                    if(traveler!=0||traveler==Danny14){Move10Line(false,"play308 traveler changed");yield break;}
                    if(watch)view.Read(this);
                    measure.Read(this);
                    seenWalk|=m10Speed>=M10WalkSpeed-.12f&&m10Speed<=M10WalkSpeed+.12f;
                    seenRun|=m10Speed>M10SprintSpeed-.16f;
                    saw|=climb?m10State==M10.Mantle:vault?m10State==M10.Vault:
                        jump||leap?m10State==M10.Air&&m10Vy>0:drop?m10State==M10.Air&&m10Vy<0:
                        stairs?(scene=="down"?y-m10Y:m10Y-y)>.9f:still?measure.Saw("own_idle_b"):
                        turn?move277Turning:scene=="crouch"?Move277Lower>.9f:reverse?Vector2.Dot(m10Vel,way)<-3:
                        stop||sprint?m10Speed>M10SprintSpeed-.16f:m10Speed>M10WalkSpeed-.12f;
                    if(leap&&launchSpeed>0){
                        continuous&=step20!=Step20.Start&&player308.air?.name!="own_fall";
                        if(!landed&&player308.land!=null)continuous&=m10Vel.magnitude>=launchSpeed-.1f;
                    }
                    landed|=player308.land?.name==(drop?"own_land_hard":"own_land");
                    if(take!=null&&n%3==2){
                        hidden=Gif212Hidden()?hidden+1:0;
                        clean&=!take.CaptureBlack(count++)&&hidden<=2&&Gif212Inside(activePerson.head.position)&&
                            Gif212Inside(activePerson.left.ankle.position)&&Gif212Inside(activePerson.right.ankle.position);
                    }
                    yield return null;
                }
                if(watch)view.Report(this,scene,saw&&(!reverse||seenRun));
                film308=null;m10InDir=default;m10InJog=m10InRun=false;
                bool action=saw&&(!sprint||seenWalk)&&(!reverse||seenRun)&&(!(jump||leap||drop)||landed)&&(!stop||m10Speed<.05f)&&m10Resets==resets&&m10State==M10.Ground;
                bool expected=scene switch{
                    "idle"=>measure.Saw("own_idle")&&measure.Saw("own_idle_b"),
                    "walk"=>measure.Saw("own_walk_start")&&measure.Saw("own_walk"),
                    "walk-stop"=>measure.Saw("own_walk_stop"),
                    "walk-sprint"=>measure.Saw("own_jog")&&measure.Saw("own_run")&&measure.Saw("own_sprint"),
                    "sprint-stop"=>measure.Saw("own_run_start")&&measure.Saw("own_run_stop"),
                    "turn90"=>measure.Saw("own_turn_90_l"),"turn180"=>measure.Saw("own_turn_180_l"),
                    "reverse"=>measure.Saw("own_pivot_180"),"back"=>measure.Saw("own_back"),"side"=>measure.Saw("own_side_l"),
                    "crouch"=>measure.Saw("own_crouch_idle")&&measure.Saw("own_crouch_walk"),
                    "stairs"=>measure.Saw("own_stairs_up"),"down"=>measure.Saw("own_stairs_down"),
                    "jump"=>measure.Saw("own_jump")&&measure.Saw("own_land"),"leap"=>measure.Saw("own_leap")&&continuous&&launchSpeed>2&&!measure.Saw("own_land_hard"),
                    "fall-hard"=>measure.Saw("own_fall")&&measure.Saw("own_land_hard"),
                    "climb" or "low-climb"=>measure.Saw("own_climb"),"vault" or "low-vault"=>measure.Saw("own_vault"),_=>false
                };
                // The climb probe checks changes in angular speed. Play308 keeps its peak step check.
                bool motion=measure.Slide<=.02f&&measure.added<=4;
                if(climb496){
                    climbSnaps496+=measure.snaps;
                    int limit=scene switch{"climb"=>7,"low-climb"=>10,"reverse"=>7,"stairs"=>6,_=>30};
                    motion=measure.Slide<.01f&&measure.snaps<=limit;
                }
                Move10Line(expected&&action&&clean&&measure.samples>=frames-1&&measure.changes>0&&measure.Holds>0&&motion&&measure.faceStep536<=Film308.FaceLimit536&&measure.camera==0,
                    Move10F($"{(climb496?"climb496":"play308")} {name} expected={expected} action={action} clean={clean} jpg={count} samples={measure.samples} holds={measure.Holds} slide={100*measure.Slide:F3}cm hold={measure.Hold} extra={measure.added:F2}deg {measure.worst?.name} frame={measure.worstFrame} game={measure.gameStep:F2} source={measure.sourceStep:F2} snap={measure.snap:F1}deg {measure.snapJoint?.name} frame={measure.snapFrame} snaps={measure.snaps} changes={measure.changes} jump={measure.jump:F2}deg camera={measure.camera*1000:F3}mm {measure.FaceReport536}"));
                if(take!=null){
                    string path=Path.Combine(TestFolder,"play308",name);
                    Directory.CreateDirectory(path);
                    foreach(var file in Directory.GetFiles(path,"????.jpg"))
                        if(int.TryParse(Path.GetFileNameWithoutExtension(file),out int i)&&i>count)File.Delete(file);
                    yield return take.Save(path,count);
                }
            }finally{
                film308=null;m10InDir=default;m10InJump=m10InRun=m10InJog=m10HasBlock=false;
                Move277Look=Move277Crouched=false;street13SinceSwing=since;
                if(wall)Destroy(wall);
            }
        }
    }
}
#endif
