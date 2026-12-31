using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Core plumbing for the Events20 street encounters: 12-figure hand/sign posing,
// hand-painted protest sign textures, overhead speech bubbles, extra encounter cars,
// safe sidewalk/grass placement, and repeat cooldowns (Quest84.cs).
namespace Amherst
{
    public sealed partial class Homecoming
    {
#if AMHERST_TESTS
        internal bool events20ProbeServer;
#endif
        internal bool Events20PunchedNow=>street13Swing>=0&&street13Swing<.16f;
        internal void Events20CallPolice(int minStars){
            if(coop16Client){
                var w=Coop16Begin16(C16Crime);
                new Coop29Crime{seat=Coop16Me,least=Mathf.Max(2,minStars),victim=65535,bits=1}.Write(w);
                Coop16Send(w);
            }else if(street13Stars<minStars)StreetSetStars(minStars);
        }
        internal void Events20Heal(float amount){if(street13On)street13Health=Mathf.Min(Street13MaxHealth,street13Health+amount);}
        internal void Events20PlayHorn(){if(Rag10On)Rag10Horn();}
        internal void Events20CrashSound(Vector2 at){if(On(Valley.Sys.Audio)&&chassis!=null)Rag10Thump(data.World(at,.9f),7f);}
        internal bool Events20Airborne(){
            if(walking||!Valley.Motoring||data==null)return false;
            int g=0;
            for(int i=0;i<4;i++)if(Valley.WheelGrounded[i])g++;
            float lift=Valley.CarPos.y-data.Height(player);
            return g==0&&lift>.58f||lift>.82f&&Valley.PlayerVel.y>.1f;
        }

        // Submit extra encounter vehicles (dented cars, tow truck, prophet's crashing cars) via the fleet.
        void Events20SubmitCars(){
            var host=Events16Host.Live;
            if(host==null)return;
            for(int i=0;host.Events20CarRead(i,out bool on,out int type,out int paint,out bool parked,out bool braking,out var at,out float face,out float travel);i++){
                if(!on)continue;
                town.passing.Add(new Neighborhood.PassingCar{
                    type=type,cars128Id=23000+i,paint=paint,parked=parked,braking=braking,travel=travel,
                    pose=Matrix4x4.TRS(data.spans.Position(at,null,.012f),data.spans.Rotation(at,face,null),Vector3.one)
                });
            }
        }

        // Pose a figure's right hand (raising it if holding a sign) and report hand/head world poses.
        // Uses only the existing Events16 cast slots, with a transform fallback if bodies are swapped later.
        internal bool Events20CastHand(int folk,bool raiseSign,float bob,out Vector3 handPos,out Quaternion handRot,out Vector3 headPos,int row77=0){
            handPos=default;handRot=Quaternion.identity;headPos=default;
            if(events16Cast==null)return false;
            Events16Rig rig=null;
            for(int i=0;i<events16Cast.Length;i++)if(events16Cast[i]!=null&&events16Cast[i].folk==folk){rig=events16Cast[i];break;}
            if(rig==null||rig.root==null||!rig.root.activeSelf)return false;
            var root=rig.root.transform;
            handRot=root.rotation;
            float size=rig.held is CastRig person?person.WorldSize:root.lossyScale.y;
            if(rig.held is CastRig cr&&cr.body!=null&&cr.right!=null&&cr.right.wrist!=null){
                if(row77==19){
                    // The strap spans local X. Keep its long side parallel to the stride.
                    handRot=cr.body.rotation*Quaternion.Euler(0,-90,0);
                    handPos=EventBag77(cr,handRot);
                }
                else if(row77!=0)handPos=EventPole77(cr,bob,row77,handRot);
                else if(raiseSign){
                    Vector3 o=cr.body.position,f=cr.body.forward,r=cr.body.right,u=Vector3.up;
                    Vector3 goal=o+u*(Events20Grip(cr)+bob)+(f*.28f+r*.29f)*cr.WorldSize;
                    Reach(cr.right.upper,cr.right.lower,cr.right.wrist,goal,r-u*.45f-f*.35f);
                    Palm64(cr.right,f,u);
                    handPos=Center77(cr.right,0);
                }
                else handPos=Center77(cr.right,0);
                headPos=cr.head!=null?cr.head.position+Vector3.up*.34f:root.position+Vector3.up*(1.92f*size);
                return true;
            }
            handPos=root.position+(Vector3.up*(raiseSign?1.44f:1.05f)+root.forward*.26f+root.right*.23f)*size+Vector3.up*(raiseSign?bob:0);
            headPos=root.position+Vector3.up*(1.92f*size);
            return true;
        }

        // Where a sign is held: below the chin, or a short person has the pole across the face.
        static float Events20Grip(CastRig cr)=>cr.head!=null?Mathf.Min(1.44f*cr.WorldSize,cr.head.position.y-cr.body.position.y-.24f*cr.WorldSize):1.3f*cr.WorldSize;

        // Flat handles need clearance at the corners as well as against each face.
        static void EventPads116(BodySide hand,Quaternion turn,Vector3 center,int row){
            var inverse=Quaternion.Inverse(turn);
            bool strap=row==19;
            float half=strap?.006f:row==17?.016f:.012f;
            float depth=strap?.015f:row==17?.009f:.012f;
            for(int i=0;i<5;i++){
                float skin=Skin77(hand,i);
                for(int j=2;j>=0;j--){
                    var pad=Pad77(hand,i);
                    var p=inverse*(pad-center);
                    // The strap falls away on either side of its crown.
                    float drop=strap?(.16f*(1-Mathf.Sqrt(Mathf.Max(0,1-p.x*p.x/(.125f*.125f))))):0;
                    var radial=new Vector2(strap?p.y+drop:p.x,p.z);
                    var edge=new Vector2(Mathf.Clamp(radial.x,-half,half),Mathf.Clamp(radial.y,-depth,depth));
                    var normal=radial-edge;
                    if(normal.sqrMagnitude<1e-10f){
                        if(half-Mathf.Abs(radial.x)<depth-Mathf.Abs(radial.y)){
                            normal=Vector2.right*Mathf.Sign(radial.x);edge.x=normal.x*half;
                        }else{
                            normal=Vector2.up*Mathf.Sign(radial.y);edge.y=normal.y*depth;
                        }
                    }
                    var move=edge+normal.normalized*(skin+.001f)-radial;
                    var shift=turn*(strap?new Vector3(0,move.x,move.y):new Vector3(move.x,0,move.y));
                    var joint=hand.digits[i,j];
                    var from=pad-joint.position;
                    var q=Quaternion.FromToRotation(from,from+shift);
                    joint.rotation=Quaternion.RotateTowards(Quaternion.identity,q,22)*joint.rotation;
                }
            }
        }

        static Vector3 EventBag77(CastRig cr,Quaternion handRot){
            ref readonly var bag=ref grips77[19];
            var side=cr.body.right;
            var goal=cr.right.thigh.position+side*.23f+cr.body.forward*.095f;
            Grip77(cr.right,goal,side-cr.body.forward,Vector3.down,handRot*bag.axis77,bag.radius77);
            var center=Center77(cr.right,bag.radius77);
            EventPads116(cr.right,handRot,center,19);
            return center-handRot*bag.right77;
        }

        static Vector3 EventPole77(CastRig rig,float bob,int row,Quaternion turn){
            ref readonly var grip=ref grips77[row];
            var f=rig.body.forward;
            var r=rig.body.right;
            var goal=rig.body.position+Vector3.up*(Events20Grip(rig)+bob)+(f*.28f+r*.29f)*rig.WorldSize;
            Grip77(rig.right,goal,r-Vector3.up*.45f-f*.35f,f,turn*grip.axis77,grip.radius77);
            var center=Center77(rig.right,grip.radius77);
            EventPads116(rig.right,turn,center,row);
            return center-turn*grip.right77;
        }

        // Pose the player's right hand when marching in the protest with a sign.
        internal bool Events20PlayerSign(float bob,out Vector3 handPos,out Quaternion handRot){
            handPos=default;handRot=Quaternion.identity;
            if(!walking||walker==null||!walker.gameObject.activeSelf||activePerson==null||activePerson.right==null)return false;
            if(Move10Limp||aboard14)return false;
            handRot=walker.rotation;
            handPos=EventPole77(activePerson,bob,17,handRot);
            return true;
        }
    }

    public sealed partial class Events16Host
    {
        internal const int Events20KindCount=10;
        internal const int Events20TotalKinds=Events16KindCount+Events20KindCount+Quest84Count;
        internal const int Events20Protest=10,Events20Dent=11,Events20Influencer=12,Events20Turkey=13,Events20Tow=14;
        internal const int Events20LostStudent=15,Events20Cousin=16,Events20Proposal=17,Events20Prophet=18;
        internal const float Events20RepeatSeconds=1200f;     // from the end of an unfinished or failed one
        internal const int Events20CarMax=4,Events20BubbleMax=3,Events20SignSlots=5;

        // Roles in events16Folk for Events20:
        // 10 protester, 11 counter-protester, 12 suit, 13 watching officer,
        // 14 secondary/cousin/rival, 15 proposer, 16 partner.
        internal const byte Events20RoleProtester=10,Events20RoleCounter=11,Events20RoleSuit=12,Events20RoleOfficer=13;
        internal const byte Events20RoleOther=14,Events20RoleProposer=15,Events20RolePartner=16;

        internal struct Events20Car
        {
            internal Homecoming.Steer79 steer79;
            public bool on,parked,braking;
            public int type,paint;
            public Vector2 at,goal;
            public float face,speed,travel;
        }
        internal struct Events20Bubble
        {
            public bool on;
            public int folk;
            public string text;
            public float left,duration;
        }

        readonly float[] events20LastAt=new float[Events20TotalKinds];
        bool events20HistoryInit;
        readonly Events20Car[] events20Cars=new Events20Car[Events20CarMax];
        readonly Events20Bubble[] events20Bubbles=new Events20Bubble[Events20BubbleMax];
        readonly Texture2D[] events20SignTex=new Texture2D[Events20SignSlots];
        readonly Material[] events20SignMat=new Material[Events20SignSlots];
        Mesh events20SignMesh,events20TurkeyMesh,events20PhoneMesh,events20RingBoxMesh,events20RampMesh;
        Material events20TurkeyMat,events20PhoneMat,events20VelvetMat,events20GoldMat,events20RampMat;
        GameObject events20RampGo;
        PhysicsMaterial events20RampPhys;

        // Per-encounter scratch state for Events20 kinds.
        int events20Cause,events20ChantTurn,events20SubStep,events20Honks,events20SuitFolk=-1,events20CounterFolk=-1,events20MarchSec=-1;
        bool events20PlayerSign,events20Honked,events20Fought,events20Crashed,events20Prevented,events20Asking;
        float events20Timer,events20ChantClock,events20AirClock,events20MarchClock,events20EndClock;
        Vector2 events20Center,events20RampAt,events20CrashAt;
        float events20RampFace;
        readonly Vector2[] events20Loop=new Vector2[8];
        readonly int[] events20LoopNode=new int[Events16FolkMax];
        readonly Vector2[] events20Stops=new Vector2[3];
#if AMHERST_TESTS
        bool events20ProbeHorn,events20ProbeFight,events20ProbeAir;
        int events20ProbeChoice=-1;
#endif

        void Events20EnsureHistory(){
            if(events20HistoryInit)return;
            events20HistoryInit=true;
            for(int i=0;i<Events20TotalKinds;i++)events20LastAt[i]=-9999f;
        }
        internal bool Events20TooSoon(int kind){
            Events20EnsureHistory();
            return (uint)kind<Events20TotalKinds&&Closed84(kind)||(uint)kind<Events20TotalKinds&&events20LastAt[kind]>-5000f&&Valley.Time-events20LastAt[kind]<Events20RepeatSeconds;
        }
#if AMHERST_TESTS
        internal void Events20ResetHistory(){
            events20HistoryInit=true;
            for(int i=0;i<Events20TotalKinds;i++)events20LastAt[i]=-9999f;
        }
        internal void Events20MarkPlayed(int kind){
            Events20EnsureHistory();
            if((uint)kind<Events20TotalKinds)events20LastAt[kind]=Valley.Time;
        }
#endif

        void Events20OnBegin(int kind,bool force){
            Events20EnsureHistory();
            if(!force&&(uint)kind<Events20TotalKinds)events20LastAt[kind]=Valley.Time;
            ResetTownFight84();forced84=force;for(int i=0;i<health84.Length;i++)health84[i]=100;
            events20SubStep=0;events20Honks=0;events20SuitFolk=-1;events20CounterFolk=-1;
            events20PlayerSign=false;events20Honked=false;events20Fought=false;
            events20Crashed=false;events20Prevented=false;events20Asking=false;
            events20Timer=0;events20ChantClock=1.2f;events20AirClock=0;events20MarchClock=0;events20EndClock=0;
#if AMHERST_TESTS
            events20ProbeHorn=false;events20ProbeFight=false;events20ProbeAir=false;events20ProbeChoice=-1;
#endif
            events20ChantTurn=0;events20MarchSec=-1;
            if(kind==Events20Mugger)Mugger20ResetState(force);
        }

        void Events20Clear(string why){
            Mugger20Clear(why);
            Now84?.Cleared();
            Array.Clear(fights84,0,fights84.Length);
            for(int i=0;i<Events20CarMax;i++)events20Cars[i]=default;
            for(int i=0;i<Events20BubbleMax;i++)events20Bubbles[i]=default;
            events20PlayerSign=false;events20Asking=false;events20Fought=false;events20Honked=false;
            events20Crashed=false;events20Prevented=false;events20EndClock=0;events20MarchSec=-1;
            events20SuitFolk=-1;events20CounterFolk=-1;
#if AMHERST_TESTS
            events20ProbeHorn=false;events20ProbeFight=false;events20ProbeAir=false;events20ProbeChoice=-1;
#endif
            Events20DropRamp();
            Events20DropProtestSigns();
        }

        // ------------------------------------------------------------ extra cars
        internal int Events20CarAdd(int type,int paint,Vector2 at,float face,bool parked){
            for(int i=0;i<Events20CarMax;i++){
                if(events20Cars[i].on)continue;
                events20Cars[i]=new Events20Car{on=true,type=type,paint=paint,at=at,goal=at,face=face,parked=parked};
                return i;
            }
            return -1;
        }
        internal bool Events20CarRead(int i,out bool on,out int type,out int paint,out bool parked,out bool braking,out Vector2 at,out float face,out float travel){
            on=parked=braking=false;type=paint=0;at=default;face=travel=0;
            if((uint)i>=Events20CarMax)return false;
            ref var c=ref events20Cars[i];
            on=c.on;type=c.type;paint=c.paint;parked=c.parked;braking=c.braking;at=c.at;face=c.face;travel=c.travel;
            return true;
        }

        // ------------------------------------------------------------ safe sidewalk / grass placement
        // True when p lies on a vehicle carriageway (not a mapped sidewalk).
        internal bool Events20OnRoad(Homecoming game,Vector2 p){
            if(game==null||game.TownView==null)return false;
            using var timer=Time50(Query50.OnRoad);
            if(game.TownView.Paving(p)==2)return false;
            if(!Road50(game,p,out var r))return false;
            return r.distance<=r.width+.25f;
        }
        internal bool Events20FootSafe(Homecoming game,Vector2 p){
            if(game==null||!game.Events16Resident(p)||!Clear50(game,p))return false;
            return !Events20OnRoad(game,p);
        }
        struct FootSearch49 {
            internal int stage,side,ring,k;
            internal float offset;
            internal WorldData.Match road;
            internal Vector2 normal;
        }
        internal bool Events20SafeFootSpot(Homecoming game,Vector2 want,Vector2 fallback,out Vector2 safe){
            FootSearch49 cursor=default;
            return SafeFoot49(game,want,fallback,ref cursor,long.MaxValue,out safe)==true;
        }
        bool? SafeFoot49(Homecoming game,Vector2 want,Vector2 fallback,ref FootSearch49 q,long until,out Vector2 safe){
            safe=fallback;
            if(game==null)return false;
            do{
                Vector2 p;
                if(q.stage==0){
                    q.stage=1;p=want;
                }else if(q.stage==1){
                    q.stage=2;
                    using(Time50(Query50.SidewalkNear))if(!game.SidewalkNear(want,out p))continue;
                }else if(q.stage==2){
                    q.stage=3;q.ring=1;
                    if(!Road50(game,want,out q.road)){q.side=2;continue;}
                    var axis=WorldData.Direction(q.road.heading);
                    q.normal=new Vector2(-axis.y,axis.x);
                    if(Vector2.Dot(q.normal,want-q.road.point)<0)q.normal=-q.normal;
                    q.offset=q.road.width+1.3f;
                    continue;
                }else if(q.side<2){
                    p=q.road.point+q.normal*q.offset;
                    q.offset+=.9f;
                    if(q.offset>q.road.width+6.5f){
                        q.side++;q.normal=-q.normal;q.offset=q.road.width+1.3f;
                    }
                }else if(q.ring<=5){
                    p=want+WorldData.Direction(q.k*(Mathf.PI*2f/12f))*(q.ring*1.8f);
                    if(++q.k==12){q.k=0;q.ring++;}
                }else return Events20FootSafe(game,fallback);
                if(Events20FootSafe(game,p)){safe=p;return true;}
            }while(until==long.MaxValue||System.Diagnostics.Stopwatch.GetTimestamp()<until);
            return null;
        }
        // Walk while avoiding buildings and (unless allowRoad) vehicle lanes.
        internal bool Events20WalkFoot(Homecoming game,ref Vector2 at,ref float face,Vector2 to,float pace,float dt,bool allowRoad=false){
            var v=to-at;float left=v.magnitude;
            if(left<.4f)return true;
            float step=Mathf.Min(left,pace*dt),want=WorldData.Heading(v);
            bool onRoad=Events20OnRoad(game,at);
            bool stuck=!game.Events16Clear(at);
            if(!allowRoad){
                for(int i=0;i<9;i++){
                    float turn=want+(i==0?0:(i+1)/2*((i&1)==1?.75f:-.75f));
                    var next=at+WorldData.Direction(turn)*step;
                    if(Events20FootSafe(game,next)){
                        at=next;face+=Mathf.Clamp(Events16Angle(face,turn),-8f*dt,8f*dt);
                        return false;
                    }
                }
            }
            if(allowRoad||onRoad||stuck){
                for(int i=0;i<9;i++){
                    float turn=want+(i==0?0:(i+1)/2*((i&1)==1?.75f:-.75f));
                    var next=at+WorldData.Direction(turn)*step;
                    if(game.Events16Resident(next)&&(game.Events16Clear(next)||stuck&&!game.Events16Indoors(next))){
                        at=next;face+=Mathf.Clamp(Events16Angle(face,turn),-8f*dt,8f*dt);
                        return false;
                    }
                }
            }
            return false;
        }

        // ------------------------------------------------------------ overhead speech bubbles
        internal void Events20BubbleSay(int folk,string text,float seconds,bool Face315Partner=false){
            if(string.IsNullOrEmpty(text))return;
            if(events16Kind==Events20Mugger&&folk==mugger20Folk&&folk>=0&&events16Game!=null)
                seconds=Homecoming.Named76(304,text,seconds,events16Game.TownData.World(events16Folk[folk].at,1.6f));
            if(events16Kind==Events20Protest&&folk>=0&&events16Game!=null&&events16Folk[folk].role==Events20RoleProtester)
                seconds=Homecoming.Named76((folk&1)==0?317:318,text,seconds,events16Game.TownData.World(events16Folk[folk].at,1.6f));
            var face127Head=events16Game?.Face127EventRig(folk);
            if(face127Head)events16Game.Face127Say(1271000+folk,face127Head,face127Head.position,text,null,duration:seconds,Face315Seat:Face315Partner?-2:-1);
            for(int i=0;i<Events20BubbleMax;i++){
                if(events20Bubbles[i].on&&events20Bubbles[i].folk==folk){
                    events20Bubbles[i]=new Events20Bubble{on=true,folk=folk,text=text,left=seconds,duration=seconds};
                    return;
                }
            }
            int pick=0;float least=1e9f;
            for(int i=0;i<Events20BubbleMax;i++){
                if(!events20Bubbles[i].on){pick=i;break;}
                if(events20Bubbles[i].left<least){least=events20Bubbles[i].left;pick=i;}
            }
            events20Bubbles[pick]=new Events20Bubble{on=true,folk=folk,text=text,left=seconds,duration=seconds};
        }
#if AMHERST_TESTS
        internal int Events20BubbleLiveCount{
            get{
                int n=0;
                for(int i=0;i<Events20BubbleMax;i++)if(events20Bubbles[i].on&&events20Bubbles[i].left>0)n++;
                return n;
            }
        }
#endif
        void Events20TickBubbles(float dt){
            for(int i=0;i<Events20BubbleMax;i++){
                if(!events20Bubbles[i].on)continue;
                events20Bubbles[i].left-=dt;
                if(events20Bubbles[i].left<=0)events20Bubbles[i].on=false;
            }
        }
        void Events20DrawBubbles(){
            if(!events16LiveOn||events16Game==null)return;
            var cam=Valley.Cam!=null?Valley.Cam:events16Game.GameCamera;
            if(cam==null)return;
            var data=events16Game.TownData;
            if(data==null)return;
            for(int i=0;i<Events20BubbleMax;i++){
                ref var b=ref events20Bubbles[i];
                if(!b.on||b.left<=0||(uint)b.folk>=Events16FolkMax||!events16Folk[b.folk].on||events16Folk[b.folk].aboard)continue;
                Vector3 head;
                if(!events16Game.Events20CastHand(b.folk,false,0,out _,out _,out head))
                    head=data.World(events16Folk[b.folk].at,1.95f);
                Vector3 pt=cam.WorldToScreenPoint(head);
                if(pt.z<=.2f||pt.z>46f)continue;
                float distScale=Mathf.Lerp(1f,.78f,Mathf.Clamp01((pt.z-5f)/32f));
                int fsize=Mathf.Clamp(Mathf.RoundToInt(14f*distScale),11,14);
                Vector2 sz=Hud.Measure(b.text,fsize,true);
                float bw=Mathf.Clamp(sz.x+20f,70f,420f);
                float bh=Mathf.Max(26f,sz.y*Mathf.Ceil(sz.x/(bw-12f))+10f);
                float hx=pt.x/Hud.Scale;
                float hy=Hud.H-pt.y/Hud.Scale;
                float bx=Mathf.Clamp(hx-bw*.5f,14f,Mathf.Max(14f,Hud.W-bw-14f));
                float by=Mathf.Clamp(hy-bh-8f,68f,Mathf.Max(68f,Hud.H-265f-bh));
                float age=b.duration-b.left;
                float alpha=Mathf.Clamp01(age/.18f)*Mathf.Clamp01(b.left/.32f);
                var bg=new Color(.03f,.048f,.072f,.88f*alpha);
                var rim=new Color(1,.745f,.234f,.55f*alpha);
                Events16Fill(bx,by,bw,bh,bg);
                Events16Fill(bx,by,bw,2f,rim);
                Hud.Layer("events").Word(b.text,bx+6,by,bw-12,bh,fsize,new Color(1,.96f,.85f,alpha),"heavy",TextAnchor.MiddleCenter,true);
            }
        }

        // ------------------------------------------------------------ protest sign textures (drawn once per protest)
#if AMHERST_TESTS
        internal bool Events20ProtestSignsReady=>events20SignTex[0]!=null&&events20SignMat[0]!=null;
#endif

        void Events20BuildProtestSigns(int causeIndex){
            Events20DropProtestSigns();
            var cause=Events20Causes[Mathf.Abs(causeIndex)%Events20Causes.Length];
            Color32[] boards={
                new Color32(236,214,174,255),   // warm cardboard
                new Color32(248,244,218,255),   // cream posterboard
                new Color32(250,236,158,255),   // yellow posterboard
                new Color32(232,240,234,255),   // pale mint board
                new Color32(246,246,244,255)    // crisp white counter-protester sign
            };
            Color32[] inks={
                new Color32(24,22,26,255),
                new Color32(158,24,22,255),
                new Color32(22,42,102,255),
                new Color32(20,76,42,255),
                new Color32(18,20,24,255)
            };
            for(int s=0;s<Events20SignSlots;s++){
                string txt=s<4?cause.signs[s]:cause.counterSign;
                var tex=Events20DrawSignTex(txt,boards[s],inks[s],causeIndex*17+s*31,s==4);
                var mat=Valley.NewMaterial("Lit");
                if(mat!=null){
                    mat.SetTexture("_BaseMap",tex);
                    mat.SetColor("_BaseColor",Color.white);
                    mat.SetFloat("_Smoothness",.08f);
                }
                events20SignTex[s]=tex;
                events20SignMat[s]=mat;
            }
        }
        void Events20DropProtestSigns(){
            for(int i=0;i<Events20SignSlots;i++){
                if(events20SignMat[i]){Object.Destroy(events20SignMat[i]);events20SignMat[i]=null;}
                if(events20SignTex[i]){Object.Destroy(events20SignTex[i]);events20SignTex[i]=null;}
            }
        }

        // Small 160x112 CPU-painted sign texture using an embedded 5x7 uppercase bitmap font.
        static Texture2D Events20DrawSignTex(string text,Color32 bg,Color32 ink,int seed,bool neat){
            const int W=160,H=112;
            var px=new Color32[W*H];
            for(int y=0;y<H;y++)for(int x=0;x<W;x++){
                int grain=(int)((Valley.Hash01(x+seed*7,y+seed*13)-.5f)*(neat?6f:16f));
                byte r=(byte)Mathf.Clamp(bg.r+grain,0,255);
                byte g=(byte)Mathf.Clamp(bg.g+grain,0,255);
                byte b=(byte)Mathf.Clamp(bg.b+grain,0,255);
                bool border=x<5||x>=W-5||y<5||y>=H-5;
                if(border&&(x>=2&&x<W-2&&y>=2&&y<H-2))px[y*W+x]=ink;
                else px[y*W+x]=new Color32(r,g,b,255);
            }
            string upper=(text??"").ToUpperInvariant().Trim();
            var lines=Events20WrapSign(upper,12);
            int lineCount=Mathf.Min(lines.Count,3);
            int maxChars=1;
            for(int i=0;i<lineCount;i++)if(lines[i].Length>maxChars)maxChars=lines[i].Length;
            int scale=Mathf.Clamp(Mathf.Min((W-20)/(maxChars*6),(H-24)/(Mathf.Max(1,lineCount)*9)),2,4);
            int charW=6*scale,lineH=9*scale;
            int totalH=lineCount*lineH-2*scale;
            int topY=(H+totalH)/2;
            for(int li=0;li<lineCount;li++){
                string row=lines[li];
                int rowW=row.Length*charW-scale;
                int x0=(W-rowW)/2;
                int y0=topY-(li+1)*lineH+2*scale;
                for(int ci=0;ci<row.Length;ci++){
                    Events20BlitGlyph(px,W,H,row[ci],x0+ci*charW,y0,scale,ink);
                }
            }
            var tex=new Texture2D(W,H,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            tex.SetPixels32(px);
            tex.Apply(true,true);
            return tex;
        }
        static List<string> Events20WrapSign(string s,int maxPerLine){
            var outLines=new List<string>(3);
            string[] words=s.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            string cur="";
            for(int i=0;i<words.Length;i++){
                string w=words[i];
                if(cur.Length==0)cur=w;
                else if(cur.Length+1+w.Length<=maxPerLine)cur+=" "+w;
                else{outLines.Add(cur);cur=w;}
            }
            if(cur.Length>0)outLines.Add(cur);
            if(outLines.Count==0)outLines.Add("PROTEST");
            return outLines;
        }
        static void Events20BlitGlyph(Color32[] px,int W,int H,char ch,int x0,int y0,int s,Color32 ink){
            int[] rows=Events20Glyph(ch);
            if(rows==null)return;
            for(int r=0;r<7;r++){
                int bits=rows[r];
                int py=y0+(6-r)*s;
                for(int c=0;c<5;c++){
                    if((bits&(1<<(4-c)))==0)continue;
                    int px0=x0+c*s;
                    for(int dy=0;dy<s;dy++){
                        int y=py+dy;if((uint)y>=H)continue;
                        for(int dx=0;dx<s;dx++){
                            int x=px0+dx;if((uint)x>=W)continue;
                            px[y*W+x]=ink;
                        }
                    }
                }
            }
        }
        // Compact 5x7 uppercase + digit + punctuation bitmap glyphs.
        static int[] Events20Glyph(char c){
            switch(c){
                case 'A':return new[]{14,17,17,31,17,17,17};
                case 'B':return new[]{30,17,17,30,17,17,30};
                case 'C':return new[]{14,17,16,16,16,17,14};
                case 'D':return new[]{28,18,17,17,17,18,28};
                case 'E':return new[]{31,16,16,30,16,16,31};
                case 'F':return new[]{31,16,16,30,16,16,16};
                case 'G':return new[]{14,17,16,23,17,17,15};
                case 'H':return new[]{17,17,17,31,17,17,17};
                case 'I':return new[]{14,4,4,4,4,4,14};
                case 'J':return new[]{7,2,2,2,18,18,12};
                case 'K':return new[]{17,18,20,24,20,18,17};
                case 'L':return new[]{16,16,16,16,16,16,31};
                case 'M':return new[]{17,27,21,21,17,17,17};
                case 'N':return new[]{17,25,21,19,17,17,17};
                case 'O':return new[]{14,17,17,17,17,17,14};
                case 'P':return new[]{30,17,17,30,16,16,16};
                case 'Q':return new[]{14,17,17,17,21,18,13};
                case 'R':return new[]{30,17,17,30,20,18,17};
                case 'S':return new[]{15,16,16,14,1,1,30};
                case 'T':return new[]{31,4,4,4,4,4,4};
                case 'U':return new[]{17,17,17,17,17,17,14};
                case 'V':return new[]{17,17,17,17,17,10,4};
                case 'W':return new[]{17,17,17,21,21,27,17};
                case 'X':return new[]{17,17,10,4,10,17,17};
                case 'Y':return new[]{17,17,10,4,4,4,4};
                case 'Z':return new[]{31,1,2,4,8,16,31};
                case '0':return new[]{14,17,19,21,25,17,14};
                case '1':return new[]{4,12,4,4,4,4,14};
                case '2':return new[]{14,17,1,6,8,16,31};
                case '3':return new[]{30,1,1,14,1,1,30};
                case '4':return new[]{2,6,10,18,31,2,2};
                case '5':return new[]{31,16,30,1,1,17,14};
                case '6':return new[]{14,16,30,17,17,17,14};
                case '7':return new[]{31,1,2,4,8,8,8};
                case '8':return new[]{14,17,17,14,17,17,14};
                case '9':return new[]{14,17,17,15,1,2,12};
                case '!':return new[]{4,4,4,4,4,0,4};
                case '?':return new[]{14,17,2,4,4,0,4};
                case '\'':return new[]{4,4,8,0,0,0,0};
                case ',':return new[]{0,0,0,0,4,4,8};
                case '.':return new[]{0,0,0,0,0,12,12};
                case '-':return new[]{0,0,0,14,0,0,0};
                case '=':return new[]{0,0,31,0,31,0,0};
                case '&':return new[]{12,18,20,8,21,18,13};
                case '$':return new[]{4,15,20,14,5,30,4};
                default:return null;
            }
        }

        // ------------------------------------------------------------ meshes & materials
#if AMHERST_TESTS
        internal Mesh Events20SignMesh=>events20SignMesh;
        internal Mesh Events20TurkeyMesh=>events20TurkeyMesh;
        internal Mesh Events20RampMesh=>events20RampMesh;
#endif

        void Events20MakeAssets(){
            events20TurkeyMat=Valley.NewMaterial("Lit");
            if(events20TurkeyMat!=null){events20TurkeyMat.SetColor("_BaseColor",new Color(.88f,.78f,.74f));events20TurkeyMat.SetFloat("_Smoothness",.65f);}
            events20PhoneMat=Valley.NewMaterial("Lit");
            if(events20PhoneMat!=null){events20PhoneMat.SetColor("_BaseColor",new Color(.12f,.14f,.18f));events20PhoneMat.SetFloat("_Smoothness",.7f);}
            events20VelvetMat=Valley.NewMaterial("Lit");
            if(events20VelvetMat!=null){events20VelvetMat.SetColor("_BaseColor",new Color(.36f,.06f,.09f));events20VelvetMat.SetFloat("_Smoothness",.18f);}
            events20GoldMat=Valley.NewMaterial("LitEmissive");
            if(events20GoldMat!=null){events20GoldMat.SetColor("_BaseColor",new Color(.96f,.78f,.25f));LitGlow.Set(events20GoldMat,new Color(.95f,.75f,.2f)*400);}
            events20RampMat=Valley.NewMaterial("Lit");
            if(events20RampMat!=null){events20RampMat.SetColor("_BaseColor",new Color(.62f,.42f,.2f));events20RampMat.SetFloat("_Smoothness",.15f);}
            events20SignMesh=Events20SignMeshMake();
            events20TurkeyMesh=Events20TurkeyMeshMake();
            events20PhoneMesh=Events20PhoneMeshMake();
            events20RingBoxMesh=Events20RingBoxMeshMake();
            events20RampMesh=Events20RampMeshMake();
            Mugger20MakeAssets();
        }
        void Events20DropAssets(){
            events20Props.Dispose();
            Mugger20DropAssets();
            Events20DropRamp();
            Events20DropProtestSigns();
            Events16Drop(ref events20TurkeyMat);Events16Drop(ref events20PhoneMat);
            Events16Drop(ref events20VelvetMat);Events16Drop(ref events20GoldMat);Events16Drop(ref events20RampMat);
            Events16DropMesh(ref events20SignMesh);Events16DropMesh(ref events20TurkeyMesh);
            Events16DropMesh(ref events20PhoneMesh);Events16DropMesh(ref events20RingBoxMesh);Events16DropMesh(ref events20RampMesh);
            if(events20RampPhys){Object.Destroy(events20RampPhys);events20RampPhys=null;}
        }

        // Thin posterboard box (submesh 0, readable UVs on front & back) + wooden handle stick (submesh 1).
        static Mesh Events20SignMeshMake(){
            var v=new List<Vector3>(64);
            var uv=new List<Vector2>(64);
            var board=new List<int>(64);
            var stick=new List<int>(64);
            const float w=.32f,y0=.46f,y1=.92f,d=.012f;
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 e,Vector2 ua,Vector2 ub,Vector2 uc,Vector2 ue,Vector3 outward){
                int o=v.Count;
                v.Add(a);v.Add(b);v.Add(c);v.Add(e);
                uv.Add(ua);uv.Add(ub);uv.Add(uc);uv.Add(ue);
                Events16Tri(v,board,o,o+1,o+2,outward);
                Events16Tri(v,board,o,o+2,o+3,outward);
            }
            // Front (+Z): looking at +Z from in front, left is +X, right is -X.
            Quad(new Vector3(w,y0,d),new Vector3(w,y1,d),new Vector3(-w,y1,d),new Vector3(-w,y0,d),
                new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0),Vector3.forward);
            // Back (-Z): looking at -Z from behind, left is -X, right is +X.
            Quad(new Vector3(-w,y0,-d),new Vector3(-w,y1,-d),new Vector3(w,y1,-d),new Vector3(w,y0,-d),
                new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0),Vector3.back);
            // Thin edges.
            var edgeUv=new Vector2(.02f,.02f);
            Quad(new Vector3(-w,y0,-d),new Vector3(-w,y0,d),new Vector3(-w,y1,d),new Vector3(-w,y1,-d),edgeUv,edgeUv,edgeUv,edgeUv,Vector3.left);
            Quad(new Vector3(w,y0,d),new Vector3(w,y0,-d),new Vector3(w,y1,-d),new Vector3(w,y1,d),edgeUv,edgeUv,edgeUv,edgeUv,Vector3.right);
            Quad(new Vector3(-w,y1,d),new Vector3(w,y1,d),new Vector3(w,y1,-d),new Vector3(-w,y1,-d),edgeUv,edgeUv,edgeUv,edgeUv,Vector3.up);
            Quad(new Vector3(-w,y0,-d),new Vector3(w,y0,-d),new Vector3(w,y0,d),new Vector3(-w,y0,d),edgeUv,edgeUv,edgeUv,edgeUv,Vector3.down);
            // Wooden picket stick from hand (y = -0.14) up behind board (y = 0.72).
            Events16BoxAdd(v,stick,new Vector3(-.016f,-.14f,-.026f),new Vector3(.016f,.72f,-.008f));
            while(uv.Count<v.Count)uv.Add(Vector2.zero);
            var m=new Mesh{name="events20 sign"};
            m.SetVertices(v);m.SetUVs(0,uv);
            m.subMeshCount=2;m.SetTriangles(board,0);m.SetTriangles(stick,1);
            m.RecalculateNormals();m.RecalculateBounds();
            return m;
        }
        static Mesh Events20TurkeyMeshMake(){
            var v=new List<Vector3>(192);
            var t=new List<int>(384);
            Events16Ellipsoid(v,t,new Vector3(0,.12f,0),new Vector3(.15f,.12f,.21f),10,7);
            Events16Ellipsoid(v,t,new Vector3(-.12f,.14f,.12f),new Vector3(.055f,.055f,.11f),8,5);
            Events16Ellipsoid(v,t,new Vector3(.12f,.14f,.12f),new Vector3(.055f,.055f,.11f),8,5);
            return Events16Finish("events20 turkey",v,t);
        }
        static Mesh Events20PhoneMeshMake(){
            var v=new List<Vector3>(64);
            var t=new List<int>(144);
            Events16BoxAdd(v,t,new Vector3(-.012f,-.08f,-.012f),new Vector3(.012f,.26f,.012f));
            Events16BoxAdd(v,t,new Vector3(-.085f,.24f,-.012f),new Vector3(.085f,.35f,.012f));
            return Events16Finish("events20 phone",v,t);
        }
        static Mesh Events20RingBoxMeshMake(){
            var v=new List<Vector3>(64);
            var box=new List<int>(72);
            var ring=new List<int>(96);
            Events16BoxAdd(v,box,new Vector3(-.04f,0,-.04f),new Vector3(.04f,.05f,.04f));
            Events16Ellipsoid(v,ring,new Vector3(0,.065f,0),new Vector3(.022f,.022f,.022f),8,5);
            return Events16Finish("events20 ringbox",v,box,ring);
        }
        // 5.6 m long x 3.2 m wide x 0.85 m high jump wedge, rising along +Z.
        static Mesh Events20RampMeshMake(){
            var v=new List<Vector3>(16);
            var t=new List<int>(36);
            const float hw=1.6f,hl=2.8f,h=.85f;
            v.Add(new Vector3(-hw,0,-hl)); // 0 back-left bottom
            v.Add(new Vector3(hw,0,-hl));  // 1 back-right bottom
            v.Add(new Vector3(hw,0,hl));   // 2 front-right bottom
            v.Add(new Vector3(-hw,0,hl));  // 3 front-left bottom
            v.Add(new Vector3(-hw,h,hl));  // 4 front-left top
            v.Add(new Vector3(hw,h,hl));   // 5 front-right top
            var slopeOut=new Vector3(0,2*hl,-h).normalized;
            Events16Tri(v,t,0,4,5,slopeOut);Events16Tri(v,t,0,5,1,slopeOut);       // slope
            Events16Tri(v,t,3,2,5,Vector3.forward);Events16Tri(v,t,3,5,4,Vector3.forward); // lip vertical
            Events16Tri(v,t,0,3,4,Vector3.left);                                  // left side
            Events16Tri(v,t,1,5,2,Vector3.right);                                 // right side
            Events16Tri(v,t,0,1,2,Vector3.down);Events16Tri(v,t,0,2,3,Vector3.down); // base
            return Events16Finish("events20 ramp",v,t);
        }

        void Events20PlaceRamp(Homecoming game,Vector2 at,float face){
            Events20DropRamp();
            if(game==null||game.TownData==null||events20RampMesh==null)return;
            events20RampAt=at;events20RampFace=face;
            var world=game.TownData.World(at,-.02f);
            var rot=game.TownData.Orientation(at,face);
            events20RampGo=new GameObject("events20 ramp");
            events20RampGo.transform.SetPositionAndRotation(world,rot);
            var col=events20RampGo.AddComponent<MeshCollider>();
            col.sharedMesh=events20RampMesh;
            events20RampPhys??=new PhysicsMaterial("events20 ramp"){dynamicFriction=0,staticFriction=0,bounciness=0,frictionCombine=PhysicsMaterialCombine.Minimum,bounceCombine=PhysicsMaterialCombine.Minimum};
            col.sharedMaterial=events20RampPhys;
        }
        void Events20DropRamp(){
            if(events20RampGo!=null){Object.Destroy(events20RampGo);events20RampGo=null;}
        }

        // ------------------------------------------------------------ world prop & sign rendering
        readonly Street20Props events20Props=new();
        void Events20DrawWorld(WorldData data){
            if(!events16LiveOn||events16Game==null||events16Kind<Events16KindCount)return;
            if(events16Kind==Events20Mugger){Mugger20DrawWorld(data);return;}
            if(Now84 is Quest84 quest){quest.Draw(events16Game,data);return;}
            if(events16Kind==Events20Protest){
                for(int i=0;i<Events16FolkMax;i++){
                    if(!events16Folk[i].on||events16Folk[i].aboard||events16Folk[i].down)continue;
                    byte r=events16Folk[i].role;
                    if(r!=Events20RoleProtester&&r!=Events20RoleCounter)continue;
                    int slot=r==Events20RoleCounter?4:(i&3);
                    float bob=r==Events20RoleCounter?Mathf.Sin(Valley.Time*2.1f)*.03f:Mathf.Sin(Valley.Time*5.2f+i*1.1f)*.07f;
                    if(!events16Game.Events20CastHand(i,true,bob,out var hpos,out var hrot,out _,17))continue;
                    var pose=Matrix4x4.TRS(hpos,hrot*Quaternion.Euler(0,r==Events20RoleCounter?0:12f*Mathf.Sin(Valley.Time*2.5f+i),0),Vector3.one);
                    events20Props.Put(events20SignMesh,events20SignMat[slot],pose,events16Wood,cast:true);
                }
                if(events20PlayerSign&&events16Game.Events20PlayerSign(Mathf.Sin(Valley.Time*4.8f)*.06f,out var ph,out var pr)){
                    var pose=Matrix4x4.TRS(ph,pr,Vector3.one);
                    events20Props.Put(events20SignMesh,events20SignMat[0],pose,events16Wood,cast:true);
                }
            }else if(events16Kind==Events20Turkey){
                int thief=Events16FindFolk(1);
                if(thief>=0&&!events16Folk[thief].down&&events16Game.Events20CastHand(thief,false,0,out var hp,out var hr,out _)){
                    events20Props.Put(events20TurkeyMesh,events20TurkeyMat,Matrix4x4.TRS(hp+Vector3.up*.04f,hr,Vector3.one),cast:true);
                }else if(thief>=0&&events16Folk[thief].down&&events16Phase==2){
                    var ground=data.World(events16Folk[thief].at,.05f);
                    events20Props.Put(events20TurkeyMesh,events20TurkeyMat,Matrix4x4.TRS(ground,Quaternion.Euler(0,events16Folk[thief].face*Mathf.Rad2Deg,0),Vector3.one),cast:true);
                }
            }else if(events16Kind==Events20Influencer){
                if(events20RampGo!=null&&events20RampMesh!=null&&events20RampMat!=null){
                    var t=events20RampGo.transform;
                    if(Valley.Visible(t.position+Vector3.up*.5f,4f))
                        events20Props.Put(events20RampMesh,events20RampMat,Matrix4x4.TRS(t.position,t.rotation,Vector3.one),cast:true);
                }
                int inf=Events16FindFolk(0);
                if(inf>=0&&events16Game.Events20CastHand(inf,true,Mathf.Sin(Valley.Time*3f)*.02f,out var hp,out var hr,out _,18))
                    events20Props.Put(events20PhoneMesh,events20PhoneMat,Matrix4x4.TRS(hp,hr,Vector3.one),cast:true);
            }else if(events16Kind==Events20Proposal){
                int prop=Events16FindFolk(Events20RoleProposer);
                if(prop>=0&&events16Game.Events20CastHand(prop,events16Phase==2,0,out var hp,out var hr,out _)){
                    var pose=Matrix4x4.TRS(hp,hr,Vector3.one);
                    events20Props.Put(events20RingBoxMesh,events20VelvetMat,pose,events20GoldMat,cast:true);
                }
            }
        }
    }
}
