using System;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // The Rocketbox source clips are sampled offline (TravelBake). One rig
        // per person, shared between the walker, driver and local street scenes.
        Transform walker,driver,castStore;
        int traveler;
        float stride,pace,runWeight,idleTime,seatTime;
        float gaitBlend,landingLift;
        int landingSide;
        CastRig[] travelers;
        CastRig activePerson;

        // One of the library's clips on one body, for the places that lay clips over each other.
        sealed class MotionTrack {
            public readonly float duration,stride;     // seconds in the clip, and metres in one stride of it
            readonly People20Rig rig;readonly Folk9Clip clip;
            readonly Folk9Pose pose=new Folk9Pose();
            public MotionTrack(People20Rig rig,Folk9Clip clip){this.rig=rig;this.clip=clip;duration=clip.length;stride=Mathf.Max(.5f,clip.cycle);}
            // weight: over the pose that is there. amplitude under 1: only a quiet stretch of the clip.
            public void Apply(float phase,float weight=1,float amplitude=1){
                if(weight<=0)return;
                float at=amplitude<1?.2f+.02f*Mathf.Sin(phase*2*Mathf.PI):clip.cycle>0?clip.Phase(phase):phase;
                if(weight>=1||rig.last==null){pose.Begin();pose.Add(clip,at,1);pose.Apply(rig);}
                else{var under=rig.last;under.Over(clip,at,weight);under.Apply(rig);}
            }
        }
        sealed class BodySide {
            internal int frame79=-2;
            internal Vector3 elbow79,wrist116;
            public readonly Transform upper,lower,wrist,thigh,knee,ankle,toe,eye;
            public readonly Transform[,] digits=new Transform[5,3];
            public readonly float heelHeight,toeHeight;
            // Distal joints have no child. Keep the last measured direction in bind space.
            internal readonly Vector3[] distal77=new Vector3[5];
            public readonly int sign;
            public readonly Quaternion restFoot;
            public bool planted;
            Vector3 contact;
            public Vector3 PinToe(Vector3 toePosition,float lift){
                // Keep the toe on the same piece of pavement from touchdown
                // until toe-off. Ease out before it swings through.
                float hold=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.012f,.042f,lift));
                var delta=contact-toePosition;
                delta.y=0;
                var correction=planted&&delta.sqrMagnitude<.24f*.24f?
                    Vector3.ClampMagnitude(delta,.092f)*hold:Vector3.zero;
                contact=toePosition+correction;
                planted=hold>0;
                return correction;
            }
            public BodySide(Dictionary<string,Transform> lookup,Transform body,int sign){
                this.sign=sign;
                string side=sign<0?"Bip01 L":"Bip01 R";
                Transform Find(string name)=>lookup[side+" "+name];
                upper=Find("UpperArm");lower=Find("Forearm");wrist=Find("Hand");
                thigh=Find("Thigh");knee=Find("Calf");ankle=Find("Foot");toe=Find("Toe0");
                for(int i=0;i<5;i++)for(int j=0;j<3;j++)
                    digits[i,j]=Find("Finger"+i+(j==0?"":j.ToString()));
                for(int i=0;i<5;i++)
                    distal77[i]=digits[i,2].InverseTransformDirection((digits[i,2].position-digits[i,1].position).normalized);
                lookup.TryGetValue(side+"Eye",out eye);
                // Different sole thicknesses. Sample the cooked neutral pose once.
                heelHeight=body.InverseTransformPoint(ankle.position).y;
                toeHeight=body.InverseTransformPoint(toe.position).y;
                restFoot=Quaternion.Inverse(body.rotation)*ankle.rotation;
            }
            public void Look(Quaternion look){
                if(eye)eye.rotation=look*eye.rotation;
            }
            public void RestArm(Vector3 right,float elbow,float rest){
                upper.rotation=Quaternion.AngleAxis(elbow*.4f*rest,right)*upper.rotation;
                lower.rotation=Quaternion.AngleAxis(-elbow*rest,right)*lower.rotation;
            }
        }
        sealed partial class CastRig {
            internal float move132Fall,move132Landing;
            internal Bat132State bat132;
            internal Idle133Motion idle133;
            internal bool door127Scaled;
            internal int frame79=-2;
            internal Vector3 last79;
            internal float plant79;
            internal int holdFrame116=-2;
            internal bool gun116,eyes116;
            internal Vector3 grip116;
            internal Quaternion turn116,hand116;
            internal float supportRoll119;
            internal int tool119;
            public readonly Transform body,pelvis,head,spine;
            internal readonly Quaternion face61;          // from the head bone to where the face looks
            internal readonly Vector3 mouth61;           // between the lips, from the head bone, as the face looks
            public int glance;
            public float lookTime,posture;
            public Vector2 eyes,nod;
            public readonly MotionTrack idle,walk,run,seat;
            public readonly Dictionary<string,Transform> named=new Dictionary<string,Transform>();
            public readonly BodySide left,right;
            public readonly People20Rig person;
            // Cameron's bones were resized at import. Crowd variation is already on the outer transform.
            public readonly float stature;
            public readonly Folk9State steps48=new Folk9State();
            public readonly float boneScale48,stepSize48;
            public float WorldSize=>stature*body.lossyScale.y;
            public CastRig(GameObject prefab,Transform store,int id,bool crowd=false){
                body=UnityEngine.Object.Instantiate(prefab,store,false).transform;
                body.gameObject.SetActive(false);
                person=body.GetComponent<People20Rig>();
                bool hero=prefab.name==people20.source.hero.name;
                if(hero)Stature27.FitHero(person,people20.source.hero.prefab.GetComponent<People20Rig>());
                else if(!crowd)Stature27.Fit(person,prefab.name);
                stature=hero?Stature27.HeroImport:Stature27.Worn(person);
                person.Name(named);
                pelvis=named["Bip01 Pelvis"];head=named["Bip01 Head"];spine=named["Bip01 Spine1"];
                face61=Quaternion.Inverse(head.rotation)*body.rotation;mouth61=Mouth61(prefab.name);
                glance=Mathf.Abs(id)*2%glances.Length;posture=id*2.1f;
                left=new BodySide(named,body,-1);right=new BodySide(named,body,1);
                // Centimeter rigs carry a scale of 100 below the body. Measure it once in bind pose.
                boneScale48=pelvis.lossyScale.y/body.lossyScale.y;
                stepSize48=Mathf.Clamp(person.animator.avatar.isHuman?person.animator.humanScale/people20.source.humanScale:1,.8f,1.2f)*
                    Mathf.Clamp(stature,.8f,1.2f);
                var set=people20.sets[person.female?1:0];
                steps48.gait.Prepare48(set);
                idle=new MotionTrack(person,set["idle_neutral_01"]);walk=new MotionTrack(person,set["walk_easy"]);
                run=new MotionTrack(person,set["run_easy"]);seat=new MotionTrack(person,set["sit_chair_idle_neutral_01"]);
                var skins=body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if(!Valley.Headless){
                    person.face127=new Face127Actor(person,head,face61,named,skins);
                    Face315Rigs[head]=this;
                }
                Cull(skins,pelvis);
                Blur129.Track(body,bones:named);
            }
            // Traveler 0 is the hero, the others are townspeople.
            public CastRig(int id,Transform store):this(People20Traveler(id),store,id){if(id==3)person.Wear(0);}   // Candido: white shirt, jeans
            static void Cull(SkinnedMeshRenderer[] skins,Transform pelvis){
                foreach(var skin in skins){
                skin.updateWhenOffscreen=false;
                // Blur129 owns the skinned history across rig changes.
                // Sampled motion has no Animator to maintain renderer bounds.
                // Size this in root-bone space, allowing a running stride.
                var boundRoot=skin.rootBone?skin.rootBone:skin.transform;
                var size=boundRoot.lossyScale;
                var extent=new Vector3(2.9f/Mathf.Abs(size.x),2.9f/Mathf.Abs(size.y),2.9f/Mathf.Abs(size.z));
                skin.localBounds=new Bounds(boundRoot.InverseTransformPoint(pelvis.position),extent);
                }
            }
        }
        void CreateTravelers(People20Library source){
            walker=new GameObject("On foot").transform;
            driver=new GameObject("At the wheel").transform;
            driver.SetParent(car,false);
            castStore=new GameObject("Travelers at rest").transform;
            castStore.gameObject.SetActive(false);
            Folk9Load(source);
            if(!Valley.Headless&&!coop16ServerOn)gameObject.AddComponent<Face127>().game=this;
            travelers=new CastRig[CandidoTravelers()];
            for(int i=0;i<travelers.Length;i++)travelers[i]=new CastRig(i,castStore);
            ChooseTraveler(0);
        }
        void ChooseTraveler(int index){
            if(index<0||index>=travelers.Length)throw new ArgumentOutOfRangeException(nameof(index));
            if(activePerson!=null){
                activePerson.body.gameObject.SetActive(false);
                activePerson.body.SetParent(castStore,false);
            }
            Switch30Visible[index]=false;
            travelers[index].body.localRotation=Quaternion.identity;
            traveler=index;
            CandidoChosen();
            activePerson=travelers[traveler];
            PosePerson(0);
            activePerson.body.gameObject.SetActive(true);
        }
        internal float PlayerSize=>activePerson?.stature??1;
        void AdvanceStride(float amount,bool running){
            // Per-cycle horizontal travel, measured from the original FBX
            // hips. A rejected movement never advances the gait.
            float walk=traveler==1?1.597f:1.496f,run=traveler==1?2.632f:2.357f;
            // Enter on the right support foot at a phase matching its idle
            // location. Resuming mid-step keeps the current phase.
            if(pace==0&&gaitBlend==0)stride=-(traveler==1?.05f:.068f)*(2*Mathf.PI);
            float cycle=Mathf.Lerp(walk,run,running?Mathf.Max(runWeight,.5f):Mathf.Min(runWeight,.5f));
            stride=Mathf.Repeat(stride+amount*(2*Mathf.PI)/(cycle*PlayerSize),2*Mathf.PI);
            folk9Metres+=amount;
        }
        void PosePerson(float dt){
            // A new traveler still needs a first pose before becoming visible.
            if(dt<=0&&activePerson.body.parent==(walking?walker:driver)&&activePerson.body.gameObject.activeInHierarchy)return;
            RestoreShoulders79();
            skipPoseWeight=0;
            CandidoGreet(dt);
            var rig=activePerson;
            float stair=0;
            var mount=walking?walker:driver;
            if(driver.parent!=car)driver.SetParent(car,false);
            if(rig.body.parent!=mount){
                rig.body.SetParent(mount,false);
                rig.left.planted=rig.right.planted=false;
                gaitBlend=pace;landingSide=0;
            }
            bool seated152=!walking&&!gloss152Hidden;
            if(driver.gameObject.activeSelf!=seated152)driver.gameObject.SetActive(seated152);
            if(walking&&Move10Limp)return;   // the rag doll has them (Move10Rag.cs)
            if(Coop16Riding&&!coop29OnBoat){Door127LocalPose(rig,dt);return;}
            if(door127Local.elapsed52>=0)rig.body.localScale=Vector3.one;
            else if(Board18Busy&&rig==board18Rig)rig.body.localScale=board18Size;
            rig.body.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            if(walking){
                idleTime=Mathf.Repeat(idleTime+dt,rig.idle.duration);
                if(!walker.gameObject.activeSelf){
                    rig.left.planted=rig.right.planted=false;
                    gaitBlend=pace;landingSide=0;
                    return;
                }
#if AMHERST_TESTS
                Anim277Begin();
#endif
                if(Move10Active&&Move10PoseBody(rig,dt)){
#if AMHERST_TESTS
                    Anim277End();
#endif
                    Attention(rig,dt,0);Hold14(rig,dt);return;
                }
                stair=Folk9Stroll(rig,dt);
                PlantFeet(rig,dt);Swim21Settle(rig,dt);
#if AMHERST_TESTS
                Anim277End();
#endif
            }else{
                seatTime=Mathf.Repeat(seatTime+dt,rig.seat.duration);
                SeatTraveler(rig,seatTime/rig.seat.duration);
            }
            Attention(rig,dt,stair);
            if(walking){SkipGesture(rig);Hold14(rig,dt);}
            Board18Pose(rig,dt);
            if(Switch30Lives!=null){
                if(walking)Switch30Act(traveler,Switch30Weight);
                else if(Switch30Weight>0)rig.head.rotation=Quaternion.AngleAxis(30*Switch30Weight,Vector3.up)*rig.head.rotation;
            }
        }

        // Yaw, pitch and seconds to hold. Eyes lead a change of attention,
        // then settle back as the head catches up.
        static readonly Vector3[] glances={
            new Vector3(6,2,1.9f),new Vector3(0,0,2.7f),new Vector3(-9,3,1.5f),
            new Vector3(-13,-2,1.2f),new Vector3(-2,1,3.1f),new Vector3(3,5,1.4f),
            new Vector3(14,-1,1.7f),new Vector3(0,2,2.4f),new Vector3(-5,3,1.1f)
        };
        void Attention(CastRig rig,float dt,float stair){
            rig.lookTime+=dt;
            if(rig.lookTime>=glances[rig.glance].z){
                rig.lookTime-=glances[rig.glance].z;
                rig.glance=(rig.glance+1)%glances.Length;
            }
            Vector2 target=glances[rig.glance];
            target*=walking?Mathf.Lerp(1,.25f,pace):.17f;
            if(walking&&!inspecting&&!guns27Aiming&&!anim125Talking){
                float yaw=Angle(bodyAngle,heading+gaze)*Mathf.Rad2Deg;
                // Ease back to center as the camera comes around to the face.
                float follow=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(90,155,Mathf.Abs(yaw)));
                target.x+=Mathf.Clamp(yaw,-22,22)*(1-pace)*follow;
            }
            if(walking&&anim124LookTime>0&&m10State==M10.Ground&&!guns27Aiming&&!inspecting){
                float glance=Mathf.Sin(Mathf.PI*Mathf.Clamp01(anim124LookTime/.85f));
                target.x=Mathf.Lerp(target.x,anim124LookYaw,glance*glance);
            }
            Idle133Attention(rig,dt,ref target);
            rig.eyes=Vector2.Lerp(rig.eyes,target,1-Mathf.Exp(-30*dt));
            rig.nod=Vector2.Lerp(rig.nod,target*.72f,1-Mathf.Exp(-5*dt));
            Quaternion frame=walking?walker.rotation:car.rotation;
            var inverse=Quaternion.Inverse(frame);
            var head=rig.nod;
            var lookHead=frame*Quaternion.Euler(head.y,head.x,0)*inverse*rig.head.rotation;
            if(walking&&!inspecting&&m10State==M10.Ground&&!Anim125Directed&&!anim125Talking)
                rig.spine.rotation=Quaternion.AngleAxis(head.x*.25f*(1-pace),Vector3.up)*rig.spine.rotation;
            rig.head.rotation=lookHead;
            var eye=Vector2.ClampMagnitude(rig.eyes-head,9);
            if(stair<0)eye.y=Mathf.Min(9,eye.y-10*stair);
            var look=frame*Quaternion.Euler(eye.y,eye.x,0)*inverse;
            rig.left.Look(look);rig.right.Look(look);
            Selfie132Look(rig);
        }

        // Rigid two-link solver. Preserve the sampled twist and skin bind
        // lengths, including when an ankle or wheel lies just out of reach.
        static void Reach(Transform root,Transform middle,Transform end,Vector3 goal,Vector3 bend,float flex=0){
            Vector3 a=root.position,b=middle.position,c=end.position;
            float u=(b-a).magnitude,v=(c-b).magnitude;
            Vector3 line=goal-a;
            float distance=line.magnitude;
            if(distance<.0001f||u<.001f||v<.001f)return;
            line/=distance;
            float d=Mathf.Clamp(distance,Mathf.Abs(u-v)+.0005f,flex>0?Mathf.Sqrt(u*u+v*v+2*u*v*Mathf.Cos(flex*Mathf.Deg2Rad)):u+v-.0005f);
            float along=(u*u-v*v+d*d)/(2*d);
            float height=Mathf.Sqrt(Mathf.Max(0,u*u-along*along));
            Vector3 side=Vector3.ProjectOnPlane(bend,line);
            if(side.sqrMagnitude<.0001f)side=Vector3.ProjectOnPlane(b-a,line);
            Vector3 pivot=line*along+side.normalized*height;
            root.rotation=Quaternion.FromToRotation(b-a,pivot)*root.rotation;
            middle.rotation=Quaternion.FromToRotation(end.position-middle.position,line*d-pivot)*middle.rotation;
        }
        float FootSurface(Vector3 world){
            var p=new Vector2(world.x,-world.z);
            if(Move10Active&&Move10Sole(p,out float sole))return sole;
            float lift=floor!=null?(Mathf.Abs(floor.Across(p))>floor.carriageway*.5f?.19f:0)
                :Mathf.Max(FrontDeck(p),town.WalkLift(p));
            return data.spans.Position(p,floor,lift).y;
        }
        readonly struct FootTarget {
            public readonly Vector3 goal;
            public readonly Quaternion rotation;
            public readonly float bodyRise,settle;
            internal readonly float Weight134Flex,bendStep300,sole300;
            public FootTarget(Homecoming game,BodySide side,CastRig guest,float dt,Anim128Motion motion){
                Vector3 a=side.ankle.position,b=side.toe.position;
                float baseY=guest==null?game.walker.position.y:guest.body.position.y;
                bool left=side.sign<0;
                var state=guest?.steps48;
                ref var soles=ref (guest==null?ref game.anim124Floor:ref state.soles);
                ref var foot=ref (left?ref soles.left:ref soles.right);
                ref var other=ref (left?ref soles.right:ref soles.left);
                var gait=guest==null?game.folk9Gait:state.gait;
                var mount=guest==null?game.walker:guest.body;
                Weight134Flex=6;
                bool down=(gait.contact&(left?1:2))!=0||motion.move132Load.pin==side.sign;
                float heel=a.y-side.heelHeight-baseY,toe=b.y-side.toeHeight-baseY;
                b=foot.Turn(a,b,side.ankle.rotation*Quaternion.Inverse(side.restFoot),Mathf.Min(heel,toe),down,dt);
                float stair277=float.NegativeInfinity;
                var clip277=guest==null?game.motion277.clip:state.motion277.clip;
                bool up277=clip277==Clip277.Up;
                float ankleRate=clip277 switch{
                    Clip277.Walk=>510,
                    Clip277.Stand90 or Clip277.Stand180 or Clip277.Squat or Clip277.Idle=>330,
                    _=>690
                };
                bendStep300=dt*(clip277 switch{
                    Clip277.Walk=>465,
                    Clip277.Stand90 or Clip277.Stand180 or Clip277.Squat or Clip277.Idle=>420,
                    Clip277.Up=>660,
                    _=>0
                });
                if(up277&&!down&&!foot.Planted&&game.town!=null){
                    // Sample the next cap during swing, before the heel crosses the riser.
                    float swing=Mathf.Repeat(gait.phase+(left?0:.5f),1);
                    if(swing>.58f){
                        var ahead=a+mount.forward*(.32f*(1-swing)*2);
                        if(game.town.Move277Tread(ref ahead,mount.forward))
                            stair277=ahead.y+side.heelHeight+.016f;
                    }
                }
                if(down&&!foot.Planted&&game.town!=null){
                    var tread=a;
                    if(game.town.Move277Tread(ref tread,mount.forward)){
                        var into=Vector3.ProjectOnPlane(tread-a,Vector3.up);
                        a+=into;b+=into;
                    }
                }
                var turn=Quaternion.AngleAxis(foot.turn,Vector3.up);
                var pin=foot.Solve(a,b,heel,toe,Vector3.Dot(a-side.thigh.position,mount.forward),
                    down,gait.move>.5f?.24f:.12f,!other.Stepping,dt);
                float lift=foot.lift,grip=foot.Grip;
                bool onToe=foot.OnToe;
                side.planted=foot.Planted;
                a+=pin;b+=pin;
                float floor=guest==null?game.FootSurface(a):game.GuestFloor48(a,baseY);
                float toeFloor=guest==null?game.FootSurface(b):game.GuestFloor48(b,baseY);
                var sole=Vector3.ProjectOnPlane(b-a,Vector3.up);
                // Tilt planted feet onto ramps. On discontinuous stair risers
                // lift the foot to the higher tread instead of tipping it 90°.
                float clearance=Mathf.Min(a.y-side.heelHeight,b.y-side.toeHeight)-baseY;
                float stance=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.018f,.13f,clearance));
                // A shoe the clip has down is put right down.
                settle=clearance>0?Folk9Foot.Settle(clearance,grip):0;
                a.y-=settle;b.y-=settle;clearance-=settle;
                foot.Anim124Surface(ref floor,ref toeFloor);
                float incline=toeFloor-floor;
                bool ramp=sole.sqrMagnitude>.0064f&&Mathf.Abs(incline)<.065f;
                incline=foot.Anim124Slope(ramp?incline:0,dt);
                Quaternion tilt=Quaternion.identity;
                // A shoe up on its toe has no sole on the ramp any more: the tilt fades as the heel rises.
                if(sole.sqrMagnitude>.0064f&&Mathf.Abs(incline)>.0001f)
                    tilt=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(sole,sole+Vector3.up*incline),
                        stance*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.14f,sole.magnitude)));
                var turned=turn*side.ankle.rotation;
                rotation=foot.Foot124Turn(motion.Step131Rotation(left,tilt*turned,foot),dt,
                    ankleRate);
                // Use the actual turn for both the planted pivot and ground clearance.
                tilt=rotation*Quaternion.Inverse(turned);
                var toeOffset=tilt*(b-a);
                if(onToe)a+=Vector3.ProjectOnPlane(b-a-toeOffset,Vector3.up);
                float low=Mathf.Min(a.y-side.heelHeight-floor,(a+toeOffset).y-side.toeHeight-toeFloor);
                // Preserve the sampled swing as it leaves the ground.
                float raise=Mathf.Clamp((Mathf.Max(.006f,clearance)-low)*stance,-.19f,.205f);
                if(low<.003f)raise=Mathf.Max(raise,Mathf.Min(.209f,.003f-low));
                // Lift a swinging toe before it reaches the next curb.
                float lip=guest==null&&!down&&lift>0&&game.m10Speed>.2f&&game.m10Speed<3?
                    game.FootSurface(b+mount.forward*.14f)-toeFloor:0;
                lift+=foot.Anim128Lip(lip,dt)*Mathf.SmoothStep(0,1,lift/.03f);
                bodyRise=lift>0?0:raise;
                lift+=motion.move132Load.Move132Lift(grip);
                // The hero's shoe extends 14.79 mm below the bind origin. Correct the foot, leaving the hips alone.
                bool step131Hero=(guest??game.activePerson).person.hero;
                float step131Sole=step131Hero?.01479f*Stature27.HeroImport:.003f;
                if(step131Hero)raise=Mathf.Max(raise,Mathf.Min(.209f,step131Sole-low));
                goal=a+Vector3.up*Mathf.Max(raise,lift>0?lift-low:raise);
                sole300=a.y-low+step131Sole;
                var smooth=motion.Step131Goal(left,goal,foot,sole300);
                smooth.y=foot.Anim124Height(Mathf.Max(smooth.y,stair277),dt,up277?1.55f:5.5f);
                goal=smooth;
            }
        }
        float GuestFloor48(Vector3 point,float height){
            var p=new Vector2(point.x,-point.z);
            if(folkWalks==null||folkWalks.Kind(p)==FolkWalks.None)return height;
            float y=data.Height(p)+folkWalks.Lift(p);
            return Mathf.Abs(y-height)<.22f?y:height;
        }
        static void SetFoot(BodySide side,FootTarget target,Quaternion facing,ref Folk9Foot foot,float rise,float dt){
            var pole=facing*new Vector3(side.sign*.084f,0,1);
            var goal=target.goal;
            goal.y=foot.Anim125Reach(rise,dt);
            if(!foot.Planted&&foot.move300Bend>0&&target.bendStep300>0){
                // Ease the swing target before solving so the leg and the shoe always agree.
                Move300Range(side,goal,foot.move300Bend,target.bendStep300,out float low,out float high);
                goal.y-=Mathf.Clamp(0,low,high);
                goal.y=Mathf.Max(goal.y,target.sole300);
            }
            Reach(side.thigh,side.knee,side.ankle,goal,pole,target.Weight134Flex);
            foot.move300Bend=Vector3.Angle(side.knee.position-side.thigh.position,side.ankle.position-side.knee.position);
            side.ankle.rotation=target.rotation;
            foot.Step131Rotation=target.rotation;
            foot.Anim124Solved(side.ankle.position,side.toe.position);
        }
        // Solve the hip height against the final shoe, including the sole and the world pin.
        static float Move277LegRise(BodySide leg,Vector3 goal,float bend){
            var hip=leg.thigh.position;
            var knee=leg.knee.position;
            float a=Vector3.Distance(hip,knee),b=Vector3.Distance(knee,leg.ankle.position);
            var d=hip-goal;
            float height2=a*a+b*b+2*a*b*Mathf.Cos(bend*Mathf.Deg2Rad)-d.x*d.x-d.z*d.z;
            return Mathf.Sqrt(Mathf.Max(0,height2))-d.y;
        }

        static void Move300Range(BodySide leg,Vector3 goal,float bend,float step,out float low,out float high){
            low=Move277LegRise(leg,goal,Mathf.Min(180,bend+step));
            high=Move277LegRise(leg,goal,Mathf.Max(6,bend-step));
        }

        void PlantFeet(CastRig rig,float dt,bool guest=false){
#if AMHERST_TESTS
            long began134=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            ref var soles=ref (guest?ref rig.steps48.soles:ref anim124Floor);
            var motion=guest?rig.steps48.anim128Guest:anim128Player;
            var root=guest?rig.body:walker;
            ref var load=ref motion.move132Load;
            load.Move132Step(root,soles,dt);
            Move132Clearance(root,guest,ref load,dt);
            var facing=motion.Step131Stance(rig,root);
            var left=new FootTarget(this,rig.left,guest?rig:null,dt,motion);
            var right=new FootTarget(this,rig.right,guest?rig:null,dt,motion);
            {
                float low=Mathf.Min(left.bodyRise,right.bodyRise);
                float high=Mathf.Max(left.bodyRise,right.bodyRise);
                float rise=soles.Anim124Height(root.position.y,Mathf.Clamp(.55f*low+.23f*high,-.155f,.155f),dt);
                soles.sink=Folk9Foot.Sink(soles.sink,ref soles.sinkSpeed,Mathf.Max(left.settle,right.settle),dt);
                rig.pelvis.position+=Vector3.up*(rise-soles.sink-.036f*Mathf.Abs(load.turn)-.085f*Mathf.Max(0,-load.grade));
                load.Move132Torso(rig,root);
                float drop=Mathf.Max(Folk9Drop(rig.left,left.goal,soles.left.Planted?.17f:.11f),
                    Folk9Drop(rig.right,right.goal,soles.right.Planted?.17f:.11f));
                rig.pelvis.position-=Vector3.up*soles.Anim124Drop(drop,dt,0);
            }
            float stanceRise300=0;
            var walk277=guest?rig.steps48.motion277:motion277;
            if(walk277.clip==Clip277.Walk&&Mathf.Abs(load.grade)<.06f){
                var gait=guest?rig.steps48.gait:folk9Gait;
                float phase=Mathf.Repeat(gait.phase+.06f,1);
                bool lead=phase<.5f;
                float stance=Mathf.Repeat(phase,.5f);
                float weight=Move10Ease(0,.06f,stance)*(1-Move10Ease(.33f,.47f,stance))*
                    Move10Ease(.04f,.2f,walk277.time);
                float rise=Move277LegRise(lead?rig.left:rig.right,lead?left.goal:right.goal,6.5f);
                var trail=lead?rig.right:rig.left;
                if(lead?soles.right.Planted:soles.left.Planted)
                    rise=Mathf.Min(rise,Move277LegRise(trail,lead?right.goal:left.goal,6));
                stanceRise300=Mathf.Clamp(rise,-.055f,.055f)*weight;
            }
            // With a pin, change the hip height instead. Both shoes must remain reachable.
            if(left.bendStep300>0){
                float min=-.055f,max=.055f;
                for(int i=0;i<2;i++){
                    ref var foot=ref (i==0?ref soles.left:ref soles.right);
                    if(!foot.Planted||foot.move300Bend<=0)continue;
                    var leg=i==0?rig.left:rig.right;
                    var target=i==0?left:right;
                    Move300Range(leg,target.goal,foot.move300Bend,target.bendStep300,out float lo,out float hi);
                    min=Mathf.Max(min,lo);
                    max=Mathf.Min(max,hi);
                }
                stanceRise300=Mathf.Min(max,Mathf.Max(min,stanceRise300));
            }
            rig.pelvis.position+=Vector3.up*Mathf.Max(-.055f,stanceRise300);
            // Carry the final stance height into the next clip, including the straight walking leg.
            var hip=motion.Move132Hip(rig.pelvis.position);
            rig.pelvis.position=hip;
            float hipRise=hip.y-soles.anim125HipY;
            soles.anim125HipY=hip.y;
            SetFoot(rig.left,left,facing,ref soles.left,hipRise,dt);
            SetFoot(rig.right,right,facing,ref soles.right,hipRise,dt);
#if AMHERST_TESTS
            if(!guest){
                Move277FootCost+=System.Diagnostics.Stopwatch.GetTimestamp()-began134;
                Move277FootSamples++;
                anim128Probe?.Anim128Layer(rig,2);
            }
#endif
            if(!guest&&walking)FootHooks(rig);
        }

        Vector3 leftGrip,rightGrip;
        void SeatTraveler(CastRig rig,float phase){
            TravelerCabin(out Vector3 seat,out Vector3 wheel,out float radius,out float size);
            // Seat rails and cushion compression for each skeleton. The
            // chair clips have 0.91 m and 0.80 m of height above the hip.
            bool compact=traveler==1,touring=this.touring||Taken18;
            seat.y+=touring?(compact?.005f:-.022f):(compact?.004f:-.013f);
            seat.z+=touring?(compact?.056f:.045f):(compact?.082f:.061f);
            size+=touring?(compact?.025f:-.065f):(compact?.05f:-.026f);
            // The shoulder follows through on deep turns. Keep the head
            // facing into the corner as the driver leans toward the rim.
            float turn=CabinSteer/66f;
            float pitch=(touring?(compact?-5:-7):-4)+8*turn*turn-(Taken18?Lean18:0);
            driver.localScale=Vector3.one*size;
            // The pedals stay; the driver moves up to them and to the wheel by what this body lost (Stature27).
            var pedals=seat;
            seat+=Stature27.SeatShift(rig.stature);
            // Arms too short for this wheel: half by the seat rails, half by sitting up. Eyes too low: a higher seat.
            float missing=ReachFor(wheel,radius);
            seat.z+=missing*.5f;seat.y+=sightMissing;pitch+=missing*64;
            driver.SetLocalPositionAndRotation(seat,Quaternion.Euler(pitch,0,0));
            // Retain the breathing and gaze, attenuate large sideways
            // gestures from the original freely seated chair performance.
            rig.seat.Apply(phase,1,.32f);
            // Keep the pelvis on its cushion even as the chair idle shifts.
            rig.body.position+=driver.position-rig.pelvis.position;
            seatDrop18=Taken18?Over18(rig,car.position,car.up,TravelerCrown,Body18.roofInside):0;
            if(seatDrop18>0){seat.y-=seatDrop18;driver.localPosition=seat;}
            rig.head.rotation=car.rotation*Quaternion.Euler(-pitch-2,steering*7,0)*
                Quaternion.Inverse(car.rotation)*rig.head.rotation;
            var rim=(Taken18?Quaternion.LookRotation(-Cars18.V(Body18.wheelAxis)):Quaternion.Euler(20,0,0))*Quaternion.AngleAxis(CabinSteer,Vector3.forward);
            Vector3 midpoint=car.TransformPoint(wheel);
            var frame=car.rotation*rim;
            var x=radius*(frame*Vector3.right);
            leftGrip=midpoint-x;rightGrip=midpoint+x;
            if(Valley.Time<reachUntil){
                reachMissing=Mathf.Min(.14f,reachMissing+Mathf.Max(0,Mathf.Max(ArmShort(rig.left,midpoint,radius,turn),ArmShort(rig.right,midpoint,radius,turn))));
                sightMissing=Mathf.Min(.06f,sightMissing+Mathf.Max(0,EyesLow(rig,wheel,radius,turn)));
            }
            PlaceArm(rig.left,leftGrip,frame,car.rotation);PlaceArm(rig.right,rightGrip,frame,car.rotation);
            Pedal(rig.left,pedals);Pedal(rig.right,pedals);
        }
        // What the arms of this body lack to the rim of this car, at any angle of the wheel. Measured on the posed body in
        // the first second and
        // kept until the car or the person changes, so that breathing and steering do not move the seat.
        float reachMissing,sightMissing,reachRadius,reachUntil;Vector3 reachWheel;int reachWho=-1;
        float ReachFor(Vector3 wheel,float radius){
            if(reachWho!=traveler||reachWheel!=wheel||reachRadius!=radius){reachWho=traveler;reachWheel=wheel;reachRadius=radius;reachMissing=sightMissing=0;reachUntil=Valley.Time+1;}
            return reachMissing;
        }
        // turn: how far the wheel is turned now, 1 at the stop. The driver leans in by up to 8 degrees there by himself.
        float ArmShort(BodySide side,Vector3 middle,float radius,float turn){
            float arm=((side.lower.position-side.upper.position).magnitude+(side.wrist.position-side.lower.position).magnitude)*.995f;
            float palm=(side.digits[2,0].position-side.wrist.position).magnitude-.01f,worst=-1;
            var axis=car.rotation*(Taken18?Quaternion.LookRotation(-Cars18.V(Body18.wheelAxis)):Quaternion.Euler(20,0,0));
            for(int a=-1;a<=1;a++){
                var frame=axis*Quaternion.AngleAxis(a*66,Vector3.forward);
                var outwards=frame*Vector3.right*side.sign;
                var goal=middle+(radius+.026f)*outwards-(frame*Vector3.forward-.11f*outwards).normalized*palm;
                var lean=Quaternion.AngleAxis(8*(a*a-turn*turn),car.right);
                var shoulder=driver.position+lean*(side.upper.position-driver.position);
                worst=Mathf.Max(worst,(goal-shoulder).magnitude-arm);
            }
            return worst;
        }
        // How much higher this driver has to sit to look over the wheel, and no more than the roof leaves. He leans back
        // most, and sees least, with the wheel straight; his head comes nearest to the roof with the wheel at the stop.
        float EyesLow(CastRig rig,Vector3 wheel,float radius,float turn){
            var eye=rig.left.eye?rig.left.eye.position:rig.head.position;
            eye=driver.position+Quaternion.AngleAxis(-8*turn*turn,car.right)*(eye-driver.position);
            var head=driver.position+Quaternion.AngleAxis(8*(1-turn*turn),car.right)*(rig.head.position-driver.position);
            float low=wheel.y+radius*Mathf.Cos(20*Mathf.Deg2Rad)+.02f-car.InverseTransformPoint(eye).y;
            // The coupe is open: only the hair has to stay under the edge of the windshield frame.
            float roof=Taken18?Body18.roofInside-.03f:touring?1.17f:1.008f;
            return Mathf.Min(low,roof-car.InverseTransformPoint(head).y-TravelerCrown);
        }
        static void PlaceArm(BodySide side,Vector3 grip,Quaternion frame,Quaternion vehicle52){
            var hand=side.wrist;
            var fingers=side.digits;
            Vector3 toMiddle=fingers[2,0].position-hand.position;
            Vector3 toIndex=fingers[1,0].position-fingers[4,0].position;
            Quaternion palm=Quaternion.LookRotation(toMiddle,toIndex);
            Vector3 outwards=frame*Vector3.right*side.sign,forward=frame*Vector3.forward,up=frame*Vector3.up;
            Vector3 direction=(forward-.11f*outwards).normalized;
            Quaternion hold=Quaternion.LookRotation(direction,up)*Quaternion.Inverse(palm)*hand.rotation;
            Vector3 goal=grip+.026f*outwards-direction*(toMiddle.magnitude-.01f);
            Reach(side.upper,side.lower,hand,goal,vehicle52*new Vector3(.64f*side.sign,-1,-.32f));
            hand.rotation=hold;
            // Pose fingers around the rim in hand space, irrespective of the
            // authored bone roll or which side of the wheel is being gripped.
            for(int i=1;i<=4;i++){
                Transform a=fingers[i,0],b=fingers[i,1],c=fingers[i,2];
                a.rotation=Quaternion.FromToRotation(b.position-a.position,.35f*forward-outwards)*a.rotation;
                b.rotation=Quaternion.FromToRotation(c.position-b.position,-forward-.79f*outwards)*b.rotation;
                c.rotation=Quaternion.AngleAxis(-side.sign*23,up)*c.rotation;
            }
        }
        void Pedal(BodySide side,Vector3 seat){
            bool touring=this.touring||Taken18;
            Vector3 foot=new Vector3(seat.x+side.sign*(touring?.123f:.104f),Taken18?Floor18+.11f:touring?.254f:.209f,
                seat.z+(touring?.633f:.596f)+(side.sign<0?-.037f:0));
            Reach(side.thigh,side.knee,side.ankle,car.TransformPoint(foot),car.up+.1f*side.sign*car.right);
            side.ankle.rotation=car.rotation*Quaternion.Euler(-32,side.sign*4,0)*side.restFoot;
        }

        // Native QA reads the same skeleton that drives the visible skin.
        Transform TravelerBone(string name)=>activePerson.named[name];
        Vector3 TravelerGrip(bool left)=>left?leftGrip:rightGrip;
        // From the head joint to the top of the hair.
        float TravelerCrown=>(traveler==1?.202f:traveler==2?.228f:.239f)*PlayerSize*driver.localScale.y;
        float TravelerHeadroom(){
            float crown=car.InverseTransformPoint(activePerson.head.position).y+TravelerCrown;
            return (Taken18?Body18.roofInside:touring?1.17f:1.023f)-crown;
        }
        float TravelerSole(bool left){
            var side=left?activePerson.left:activePerson.right;
            Vector3 heel=side.ankle.position,toe=side.toe.position;
            return Mathf.Min(heel.y-FootSurface(heel)-side.heelHeight,toe.y-FootSurface(toe)-side.toeHeight);
        }
    }
}
