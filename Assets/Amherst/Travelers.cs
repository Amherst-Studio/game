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
            internal Vector3 elbow79;
            internal EdgeHand374 edge374;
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
            internal int frame79=-2;
            internal Vector3 last79;
            internal float plant79;
            public readonly Transform body,pelvis,head,spine;
            internal readonly Quaternion face61;          // from the head bone to where the face looks
            internal readonly Vector3 mouth61;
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
            public CastRig(GameObject prefab,Transform store,int id,bool crowd=false,bool playable=false){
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
                var moves=playable?people20.players[person.female?1:0]:set;
                idle=new MotionTrack(person,moves[playable?"own_idle":"idle_neutral_01"]);
                walk=new MotionTrack(person,moves[playable?"own_walk":"walk_easy"]);
                run=new MotionTrack(person,moves[playable?"own_run":"run_easy"]);
                seat=new MotionTrack(person,set["sit_chair_idle_neutral_01"]);
                var skins=body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if(!Valley.Headless)person.face127=new Face127Actor(person,head,face61,named,skins);
                Cull(skins,pelvis);
            }
            // Traveler 0 is the hero, the others are townspeople.
            public CastRig(int id,Transform store):this(People20Traveler(id),store,id,playable:true){if(id==3)person.Wear(0);}   // Candido: white shirt, jeans
            static void Cull(SkinnedMeshRenderer[] skins,Transform pelvis){
                foreach(var skin in skins){
                skin.updateWhenOffscreen=false;
                skin.skinnedMotionVectors=true;
                skin.motionVectorGenerationMode=MotionVectorGenerationMode.Object;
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
            bool seated165=!walking&&!paint165Hidden;
            if(driver.gameObject.activeSelf!=seated165)driver.gameObject.SetActive(seated165);
            if(walking&&Move10Limp)return;   // the rag doll has them (Move10Rag.cs)
            if(Board18Busy&&rig==board18Rig)rig.body.localScale=board18Size;
            rig.body.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            if(walking){
                idleTime=Mathf.Repeat(idleTime+dt,rig.idle.duration);
                if(!walker.gameObject.activeSelf){
                    rig.left.planted=rig.right.planted=false;
                    gaitBlend=pace;landingSide=0;
                    return;
                }
#if AMHERST_TESTS
                Play308Begin();
#endif
                if(Move10Active&&Move10PoseBody(rig,dt)){
#if AMHERST_TESTS
                    Play308End();
#endif
                    Attention(rig,dt,0);Hold14(rig,dt);return;
                }
                stair=Folk9Stroll(rig,dt);
                PlantFeet(rig,dt);Swim21Settle(rig,dt);
#if AMHERST_TESTS
                Play308End();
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
            if(walking&&!inspecting){
                float yaw=Angle(bodyAngle,heading+gaze)*Mathf.Rad2Deg;
                if(Mathf.Abs(yaw)<100)target.x+=Mathf.Clamp(yaw,-22,22)*(1-pace);
            }
            rig.eyes=Vector2.Lerp(rig.eyes,target,1-Mathf.Exp(-30*dt));
            rig.nod=Vector2.Lerp(rig.nod,target*.72f,1-Mathf.Exp(-5*dt));
            Quaternion frame=walking?walker.rotation:car.rotation;
            var inverse=Quaternion.Inverse(frame);
            var head=rig.nod;
            rig.head.rotation=frame*Quaternion.Euler(head.y,head.x,0)*inverse*rig.head.rotation;
            var eye=Vector2.ClampMagnitude(rig.eyes-head,9);
            if(stair<0)eye.y=Mathf.Min(9,eye.y-.18f*stair);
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
        const float HipShift443=.075f,SupportBend443=12;
        struct Step443 {
            internal float run,rise,phase,entry,stand478,leftBrace478,rightBrace478;
            internal bool stage,turn478,vault478,pivot496,fast496;
            internal bool air536,striding536;
            internal byte wallFeet489;
            internal float floor489;
        }
        float ShoeFloor443(Vector3 ankle,Vector3 point,Transform root,bool guest,out bool stairs){
            var tread=ankle;
            stairs=town!=null&&town.Move277Tread(ref tread,root.forward);
            if(!stairs)return guest?GuestFloor48(point,root.position.y):FootSurface(point);
            return tread.y;
        }
        // Both stair clips lift at sample 36 of 60 and land at the next stride.
        void Lift450(BodySide leg,ref Folk9Foot foot,Transform root,in Step443 step,float phase,bool guest){
            var forward=root.forward;
            var from=foot.Ankle364;
            var target=root.position+forward*(2*step.run*(1-phase));
            target+=root.right*Vector3.Dot(leg.thigh.position-root.position,root.right);
            if(!town.Move277Tread(ref target,forward)){
                // The landing beyond the last nose is pavement, outside the tread array.
                if(step.rise>=0)return;
                target.y=guest?GuestFloor48(target,root.position.y):FootSurface(target);
            }
            foot.down478=step.rise<0;
            foot.flight450=true;
            foot.lift450=from;
            foot.tread450=target;
            foot.takeoff450=foot.Facing450;
            foot.landing450=root.rotation*leg.restFoot;
            // Start at the last supported sample, even when the stride skips over toe-off.
            if(foot.liftPhase489<.5f||foot.liftPhase489>phase||phase-foot.liftPhase489>.15f)
                foot.liftPhase489=Mathf.Max(.6f,phase);
            foot.progress450=0;
        }
        const float Ball478=14;
        static Vector3 Swing450(BodySide leg,in Folk9Foot foot,Transform root,out Quaternion rotation){
            float t=foot.progress450;
            bool up=!foot.down478;
            // Lift before crossing the nose. On descent carry the heel out first.
            float across=Mathf.SmoothStep(0,1,up?t*t*(2-t):t+t*t*(1-t));
            float left=1-t;
            // Lift at toe-off so the knee doesn't have to catch up on the next sample.
            float rise=up?1-left*left*left*(1+2*t-.6f*t*left*left*left*left):Mathf.SmoothStep(0,1,t-.25f*t*left);
            float arc=Mathf.Sin(Mathf.PI*t);
            var land=up?foot.landing450:Quaternion.AngleAxis(Ball478,root.right)*foot.landing450;
            rotation=foot.StairRoll536(land);
            // Follow the ball over the nose and keep its contact point as the heel comes down.
            var toe=Quaternion.Inverse(leg.ankle.rotation)*(leg.toe.position-leg.ankle.position);
            var start=foot.lift450+foot.takeoff450*toe;
            var end=foot.tread450+Vector3.up*(leg.heelHeight*root.lossyScale.y)+land*toe;
            if(!up)end.y=foot.tread450.y+leg.toeHeight*root.lossyScale.y;
            var goal=Vector3.Lerp(start,end,across);
            goal.y=Mathf.Lerp(start.y,end.y,rise)+(up?.065f:.04f)*arc*arc;
            return goal-rotation*toe;
        }
        // A change of clip does not move a planted shoe onto another tread.
        Vector3 Plant308(BodySide leg,ref Folk9Foot foot,bool down,Transform root,bool guest,
            Vector3 hips,float dt,float? stage,in Step443 step,out Quaternion rotation){
            var a=leg.ankle.position;
            rotation=leg.ankle.rotation;
            leg.planted=false;
            float phase=Mathf.Repeat(step.phase-(leg.sign>0?.5f:0),1);
            const float lift=.6f;
            // The outgoing idle can still support one shoe when the other reaches the wall.
            if(guest&&step.wallFeet489!=0&&(step.wallFeet489&(leg.sign<0?1:2))==0)stage=step.floor489;
            var swingLine=a-leg.thigh.position;
            var facing=root.rotation;
            // A short climb can enter the wall contact without a sampled frame of free swing.
            if(guest&&stage.HasValue&&down&&foot.Planted&&foot.brace443!=float.IsNaN(stage.Value)){
                foot.Release308(a,ref rotation,hips,0,false,true,swingLine,facing);
                rotation=leg.ankle.rotation;
            }
            if(step.stage||step.air536)foot.flight450=false;
            else if(step.run>0&&!down&&foot.Planted&&phase>=lift-.0001f)Lift450(leg,ref foot,root,step,phase,guest);
            if(foot.flight450&&!down){
                // The last stair and the walk share a stride clock until the walker stops.
                if(step.run==0&&!step.striding536)foot.progress450=Mathf.MoveTowards(foot.progress450,1,dt/Folk9Foot.StairSwing536);
                else foot.progress450=phase<lift-.0001f?1:Mathf.Max(foot.progress450,Mathf.InverseLerp(foot.liftPhase489,1,phase));
            }
            if(!down||foot.Missed308)return foot.Release308(a,ref rotation,hips,dt,down,stage.HasValue,swingLine,facing);
            var b=leg.toe.position;
            if(!foot.Planted){
                if(!foot.flight450)foot.down478=false;
                foot.roll450=foot.flight450?1:0;
                foot.pitch450=foot.flight450&&foot.down478?Ball478:0;
            }
            if(foot.roll450>0){
                // Finish rolling off the last tread even after the hips reach pavement.
                bool trailing=foot.down478&&foot.Planted&&foot.roll450==1&&step.striding536;
                if(step.run>0||trailing){
                    float push=foot.down478?Move10Ease(.27f,.56f,phase):Move10Ease(.32f,.64f,phase);
                    float land=1-Move10Ease(0,.24f,phase);
                    foot.pitch450=foot.down478?Ball478*land+16*push:24*push;
                }else foot.roll450=Mathf.Max(0,foot.roll450-dt/.12f);
                var rolled=Quaternion.AngleAxis(foot.pitch450,root.right)*foot.landing450;
                rotation=Quaternion.Slerp(rotation,rolled,Mathf.SmoothStep(0,1,foot.roll450));
            }
            rotation=foot.Facing478(rotation,dt);
            if(rotation!=leg.ankle.rotation)b=a+rotation*Quaternion.Inverse(leg.ankle.rotation)*(b-a);
            float scale=root.lossyScale.y;
            float heel=a.y-leg.heelHeight*scale,toe=b.y-leg.toeHeight*scale;
            float sole=Mathf.Min(heel,toe);
            bool onToe=toe<heel+(foot.OnToe?.008f:-.008f);
            float floor=foot.Level308;
            Vector3 carry=default;
            if(!foot.Planted){
                carry=foot.Carry443(hips,step.stage,swingLine,facing);
                if(step.turn478&&foot.Swing308&&!foot.pivot536){
                    // A short turn can land before the release arc ends. Pin the reached shoe.
                    var line=swingLine+carry-hips;
                    carry+=line.normalized*(swingLine.magnitude-line.magnitude);
                }
                // NaN stage marks a wall brace: pin at the foot's own contact height.
                foot.brace443=stage.HasValue&&float.IsNaN(stage.Value);
                if(foot.brace443)floor=sole+carry.y;
                else if(foot.flight450)floor=foot.tread450.y;
                else{
                    bool stairs=false;
                    floor=stage??ShoeFloor443(a+carry,(onToe?b:a)+carry,root,guest,out stairs);
                    if(sole-floor>(stairs?.28f:.19f))return foot.Release308(a,ref rotation,hips,dt,false,stage.HasValue,swingLine,facing);
                }
            }
            var goal=foot.Hold(a,b,onToe,floor,sole,hips,carry,dt,stage.HasValue,leg.ankle.rotation,rotation);
            // A redirected stride can outrun its mark. Lift once and wait for toe-off.
            float room=HipRoom335(root,foot);
            var reach=goal;
            if(!stage.HasValue){
                var toward=leg.thigh.position-goal;
                toward.y=0;
                reach+=Vector3.ClampMagnitude(toward,HipShift443);
            }
            if(Folk9Drop(leg,reach,room+.02f)>room){
                rotation=leg.ankle.rotation;
                return foot.Release308(a,ref rotation,hips,dt,true,stage.HasValue,swingLine,facing);
            }
            leg.planted=true;
            foot.pivot536=step.pivot496;
            foot.liftPhase489=step.run>0?phase:0;
            return goal;
        }
        // Only a shoe on a lower tread may pull the hips further down. On level ground it would look like a squat.
        static float HipRoom335(Transform root,in Folk9Foot foot)=>
            foot.Planted&&root.position.y-foot.Level308>.08f?.28f:.21f;

        // Convert bend to reach before moving either hip. Both legs share one pelvis.
        struct Knee443 {
            internal Vector3 line;
            internal float square,product,least,most;
            internal float Length2(float bend)=>square+product*Mathf.Cos(bend*Mathf.Deg2Rad);
            internal float Bend(float distance2)=>Mathf.Acos(Mathf.Clamp((distance2-square)/product,-1,1))*Mathf.Rad2Deg;
            internal float Drop(Vector3 shift,float bend){
                var d=line+shift;
                return line.y-Mathf.Sqrt(Mathf.Max(0,Length2(bend)-d.x*d.x-d.z*d.z));
            }
            internal void ShelfRange(ref float low,ref float high){
                low=Mathf.Max(low,Drop(default,least));
                high=Mathf.Min(high,Drop(default,most));
            }
            // Don't carry a sideways shift so far that a new contact is out of reach.
            internal Vector3 LimitShift(Vector3 shift,float room){
                float y=Mathf.Max(0,line.y-room);
                float radius2=Length2(SupportBend443)-y*y;
                var flat=new Vector3(line.x,0,line.z);
                var end=flat+shift;
                if(end.sqrMagnitude<=radius2)return shift;
                return end.normalized*Mathf.Sqrt(Mathf.Max(0,radius2))-flat;
            }
        }
        static Knee443 Knee321(BodySide leg,ref Folk9Foot foot,Vector3 goal,float drop,float dt,bool stage,bool landing496){
            var thigh=leg.knee.position-leg.thigh.position;
            var shin=leg.ankle.position-leg.knee.position;
            float flex=Vector3.Angle(thigh,shin);
            var knee=new Knee443{line=leg.thigh.position-goal,square=thigh.sqrMagnitude+shin.sqrMagnitude,
                product=Mathf.Max(.000001f,2*thigh.magnitude*shin.magnitude)};
            float previous=foot.rawFlex321;
            foot.rawFlex321=flex;
            if(stage){
                // Wall braces and shelf contacts follow the climb's fixed hand positions.
                float change=Mathf.Abs(flex-previous)+dt*180;
                knee.least=Mathf.Max(5,foot.shelfFlex443-change);
                knee.most=Mathf.Min(160,foot.shelfFlex443+change);
                foot.change347=change;
            }else{
                // Damp only what the pin adds. A reversal in the clip must reverse the knee too.
                float target=foot.Planted?Mathf.Clamp(knee.Bend((knee.line-Vector3.up*drop).sqrMagnitude),SupportBend443,160)-flex:0;
                float error=foot.error443;
                if(!foot.sampled321)error=target;
                else if(dt>0){
                    // Take the first heel strike at the bend the swinging knee was approaching.
                    if(landing496&&foot.Planted&&!foot.OnToe){
                        float incoming=foot.flex321+foot.entryRate443*dt;
                        error+=Mathf.Clamp((incoming-flex-error)*.35f,-4,4);
                    }
                    error=Mathf.SmoothDamp(error,target,ref foot.rate443,.068f,180,dt);
                }
                knee.least=knee.most=foot.Planted?Mathf.Clamp(flex+error,SupportBend443,160):Mathf.Clamp(flex+error,0,180);
                if(foot.Planted&&knee.least==SupportBend443&&foot.rate443<0)foot.rate443=0;
                foot.change347=Mathf.Abs(knee.least-foot.flex321);
            }
            return knee;
        }
        // A single support can take up slack along the leg without tipping the thigh.
        // With both feet down, shift toward the one that would otherwise straighten first.
        static Vector3 Follow443(in Knee443 a,in Knee443 b,bool both,Vector3 shift,float travel,float room,float rightLoad){
            var d=a.line+shift;
            Vector3 move;
            if(both){
                float first=a.Drop(shift,a.least);
                var slope=d/Mathf.Max(.2f,a.line.y-first);
                float other=b.Drop(shift,b.least);
                slope-=(b.line+shift)/Mathf.Max(.2f,b.line.y-other);
                slope.y=0;
                // Nearly parallel legs have little leverage. Keep the weight centered.
                move=slope*((other-first)/(.05f+slope.sqrMagnitude));
            }else{
                move=d*(Mathf.Sqrt(a.Length2(a.least)/Mathf.Max(.000001f,d.sqrMagnitude))-1);
                move.y=0;
            }
            shift.y=0;
            shift=Vector3.ClampMagnitude(shift+Vector3.ClampMagnitude(move,travel),HipShift443);
            shift=a.LimitShift(shift,room);
            if(both)shift=b.LimitShift(shift,room);
            shift=Vector3.ClampMagnitude(shift,HipShift443);
            float drop=a.Drop(shift,a.least);
            if(both){
                float other=b.Drop(shift,b.least);
                drop=Mathf.Lerp(drop,other,rightLoad);
                drop=Mathf.Max(drop,Mathf.Max(a.Drop(shift,SupportBend443),b.Drop(shift,SupportBend443)));
            }else if(drop>room-HipShift443){
                // Spend the last bit of reach gradually without straightening the support knee.
                drop=Mathf.Max(a.Drop(shift,SupportBend443),room-MoveGap496(room-drop,HipShift443));
            }
            shift.y=-Mathf.Clamp(drop,-.085f,room);
            return shift;
        }
        // A free shoe can change its distance from the hip without moving the planted one.
        static Vector3 FreeKnee347(BodySide leg,in Knee443 knee,Vector3 goal){
            var hip=leg.thigh.position;
            var line=goal-hip;
            float far=line.sqrMagnitude;
            if(far<.00000001f)return goal;
            float bend=knee.least==knee.most?knee.least:Mathf.Clamp(knee.Bend(far),knee.least,knee.most);
            return hip+line*Mathf.Sqrt(Mathf.Max(0,knee.Length2(bend))/far);
        }
        static float SoleHeight536(BodySide leg,Transform root,Quaternion rotation,out Vector3 low){
            var toe=rotation*Quaternion.Inverse(leg.ankle.rotation)*(leg.toe.position-leg.ankle.position);
            float scale=root.lossyScale.y;
            float heel=leg.heelHeight*scale,tip=leg.toeHeight*scale-toe.y;
            low=tip>heel?toe:default;
            return Mathf.Max(heel,tip);
        }
        // Check the tread under the moving shoe, even after its release fade has ended.
        bool ClearSole443(BodySide leg,Transform root,bool guest,Quaternion rotation,ref Vector3 goal){
            float height=SoleHeight536(leg,root,rotation,out var low);
            float floor=ShoeFloor443(goal,goal+low,root,guest,out _)+height;
            // Ease into clearance before the ground forces a nearly straight knee to fold.
            const float band=.018f;
            if(goal.y>=floor+band)return false;
            floor=goal.y+MoveGap496(floor-goal.y,band);
            // Let the swing extend a little along the ground before bending the knee.
            var line=goal-leg.thigh.position;
            float y=floor-leg.thigh.position.y;
            var flat=new Vector3(line.x,0,line.z);
            float length=flat.magnitude;
            if(length>.001f){
                float reach=Mathf.Sqrt(Mathf.Max(0,line.sqrMagnitude-y*y));
                // Share clearance with the knee before the shoe runs out of room.
                float extend=.02f*(1-Mathf.Exp(-Mathf.Max(0,reach-length)/.02f));
                goal+=flat*(extend/Mathf.Max(.05f,length));
            }
            goal.y=floor;
            return true;
        }
        static Vector3 HeldKnee374(in Knee443 knee,Vector3 goal,float sink){
            // A shelf can be out of reach while the hands still hold the body up.
            if(knee.least>5){
                float drop=knee.Drop(default,Mathf.Min(160,knee.least));
                if(drop<knee.line.y)goal.y+=Mathf.Clamp(drop-sink,0,.03f);
            }
            return goal;
        }
        // Ease the takeoff after the hands and hips have their marks. Keep the wall toe at its depth.
        static Vector3 Entry443(BodySide leg,ref Folk9Foot foot,in Knee443 knee,Vector3 goal,float weight,float dt,float brace478,float time){
            var hip=leg.thigh.position;
            var line=goal-hip;
            // Keep the original reach for the next frame's shelf and hand constraints.
            float target=knee.Bend(line.sqrMagnitude);
            foot.shelfFlex443=target;
            float bend=Mathf.SmoothDamp(foot.flex321,target,ref foot.entryRate443,time,1080,dt);
            float length2=knee.Length2(Mathf.Lerp(target,bend,weight));
            var free=hip+line*Mathf.Sqrt(length2/Mathf.Max(.000001f,line.sqrMagnitude));
            if(!foot.Planted&&brace478<=0)return free;
            // Take up the bend vertically before the wall fixes the toe's depth.
            float y=Mathf.Sqrt(Mathf.Max(0,length2-line.x*line.x-line.z*line.z));
            goal.y=Mathf.Lerp(goal.y,hip.y-y,Mathf.SmoothStep(0,1,-line.y/.2f));
            return foot.Planted?goal:Vector3.Lerp(free,goal,brace478);
        }
        void Pin308(BodySide leg,ref Folk9Foot foot,in Knee443 knee,Vector3 goal,Quaternion rotation,
            Transform root,float dt,bool guest,in Step443 step,Vector3 hips,Vector3 previous){
            bool stage=step.stage;
            bool free=!foot.Planted&&foot.sampled321&&dt>0;
            bool late=free&&!foot.Swing308&&(stage?Mathf.Abs(foot.rawFlex321-foot.shelfFlex443)>foot.change347:
                Mathf.Abs(knee.least-foot.rawFlex321)>.08f);
            if(!foot.Planted&&!foot.Swing308){goal=leg.ankle.position;rotation=leg.ankle.rotation;}
            else if(!stage&&foot.Swing308)goal+=hips-previous;
            float floor=float.NegativeInfinity;
            if(free&&!foot.flight450&&(late||foot.Swing308)){
                var eased=FreeKnee347(leg,knee,goal);
                if(stage){
                    float height=SoleHeight536(leg,root,rotation,out _);
                    floor=Mathf.Min(goal.y-.015f,foot.Level308+height);
                    eased.y=Mathf.Max(eased.y,floor);
                }
                goal=eased;
            }
            if(foot.flight450){
                goal=Swing450(leg,foot,root,out rotation);
                late=true;
            }
            if(stage&&foot.Planted&&foot.sampled321&&dt>0)goal=HeldKnee374(knee,goal,-hips.y);
            float before=foot.flex321;
            // Carry the supporting knee's speed into the lift, then let the arc land on its mark.
            bool lifting=foot.flight450&&!foot.down478;
            float entry=lifting?1-Move10Ease(.1f,.72f,foot.progress450):step.entry;
            bool entering=entry>0&&foot.sampled321&&dt>0&&(free||foot.brace443);
            if(entering){
                float brace=leg.sign<0?step.leftBrace478:step.rightBrace478;
                goal=Entry443(leg,ref foot,knee,goal,entry,dt,brace,lifting?.027f:step.vault478?.065f:.057f);
                if(lifting)floor=foot.Level308+SoleHeight536(leg,root,rotation,out _);
                goal.y=Mathf.Max(goal.y,floor);
                late=true;
            }
            // Carry the takeoff direction through the first part of the swing. Keep the solved knee bend.
            if(foot.Swing308&&!foot.flight450&&entering&&!step.vault478&&!foot.brace443){
                float keep=1-Mathf.Clamp01(foot.liftTime496/.11f);
                if(keep>0&&foot.liftLine496!=default){
                    var hip=leg.thigh.position;
                    var line=goal-hip;
                    var travel=foot.liftLine496+foot.liftRate536*foot.liftTime496;
                    goal=hip+Vector3.Slerp(line.normalized,root.rotation*travel.normalized,keep*keep*keep)*line.magnitude;
                    goal.y=Mathf.Max(goal.y,floor);
                }
            }
            if(!step.air536&&!stage&&!foot.Planted&&!foot.flight450&&ClearSole443(leg,root,guest,rotation,ref goal))late=true;
#if AMHERST_TESTS
            foot.target489=goal;
#endif
            if(foot.Planted||foot.Swing308||late){
                var bend=Vector3.ProjectOnPlane(leg.knee.position-leg.thigh.position,leg.ankle.position-leg.thigh.position);
                // Only a nearly straight knee needs a hint. A bent knee turns with the clip.
                if(bend.sqrMagnitude<.0081f){
                    var pole=foot.pole321==default?root.forward:root.rotation*foot.pole321;
                    float confidence=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.03f,.09f,bend.magnitude));
                    bend=Vector3.Slerp(pole,bend.normalized,confidence);
                }
                foot.pole321=Quaternion.Inverse(root.rotation)*bend.normalized;
                Reach(leg.thigh,leg.knee,leg.ankle,goal,bend);
                leg.ankle.rotation=rotation;
                foot.Solved308(leg.ankle.position,leg.toe.position,rotation,dt);
                if(foot.Planted){
                    var line=Quaternion.Inverse(root.rotation)*(leg.ankle.position-leg.thigh.position).normalized;
                    foot.liftRate536=foot.liftLine496!=default&&dt>0?(line-foot.liftLine496)/dt:default;
                    foot.liftLine496=line;
                }
                foot.flex321=Vector3.Angle(leg.knee.position-leg.thigh.position,leg.ankle.position-leg.knee.position);
            }else{
                foot.pole321=default;
                foot.flex321=foot.rawFlex321;
            }
            if(!entering){
                foot.shelfFlex443=foot.flex321;
                foot.entryRate443=foot.sampled321&&dt>0?(foot.flex321-before)/dt:0;
            }
            // A tread can stop the spring. Carry the bend we actually reached into the next step.
            float error=foot.flex321-foot.rawFlex321;
            if(stage||!foot.sampled321||(!foot.Planted&&!foot.Swing308&&!late))foot.rate443=0;
            else if(dt>0&&Mathf.Abs(foot.flex321-knee.least)>.1f)
                foot.rate443=Mathf.Clamp((error-foot.error443)/dt,-180,180);
            foot.error443=error;
            foot.sampled321=true;
        }
        float GuestFloor48(Vector3 point,float height){
            var p=new Vector2(point.x,-point.z);
            if(folkWalks==null||!folkWalks.TryLift321(p,out float lift))return height;
            float y=data.Height(p)+lift;
            return Mathf.Abs(y-height)<.22f?y:height;
        }
        // Let go of the last plant without pulling either shoe back to the ground.
        void ReleaseAir536(CastRig rig,float dt,bool guest){
            ref var soles=ref (guest?ref rig.steps48.soles:ref anim124Floor);
            if(!soles.left.sampled321&&!soles.right.sampled321)return;
            Support308(rig,dt,guest,0,step:new Step443{air536=true});
            if(!soles.left.Swing308&&!soles.right.Swing308&&soles.shift443.sqrMagnitude<.000001f&&
                Mathf.Abs(soles.left.error443)<.1f&&Mathf.Abs(soles.right.error443)<.1f)soles.Clear();
        }
        void Support308(CastRig rig,float dt,bool guest,byte contact,float? stage=null,Step443 step=default){
            ref var soles=ref (guest?ref rig.steps48.soles:ref anim124Floor);
            var root=guest?rig.body:walker;
            var previous=soles.shift443;
            step.stage=stage.HasValue;
            soles.stageTime443=step.stage?soles.stageTime443+dt:0;
            // Keep damping through the vault's knee tuck and the start of extension.
            if(step.stage)step.entry=step.vault478?1-Move10Ease(.38f,.58f,soles.stageTime443):
                1-Move10Ease(.28f,.46f,soles.stageTime443);
            else if(!step.air536){
                ref var gait=ref (guest?ref rig.steps48.gait:ref folk9Gait);
                step.run=gait.stairRun450;
                step.rise=gait.stairRise450;
                step.phase=gait.phase;
                step.striding536=gait.move>.05f&&!gait.turn478;
                step.turn478=gait.turn478;
                step.pivot496=gait.pivot496;
                step.fast496=step.run==0&&!step.turn478&&gait.speed>M10JogSpeed;
            }
            bool heldLeft=soles.left.Planted,heldRight=soles.right.Planted;
            var left=Plant308(rig.left,ref soles.left,(contact&1)!=0,root,guest,previous,dt,stage,step,out var lt);
            var right=Plant308(rig.right,ref soles.right,(contact&2)!=0,root,guest,previous,dt,stage,step,out var rt);
            float room=Mathf.Max(HipRoom335(root,soles.left),HipRoom335(root,soles.right));
            bool l=soles.left.Planted,r=soles.right.Planted;
            float drop=Mathf.Max(l?Folk9Drop(rig.left,left,room):0,r?Folk9Drop(rig.right,right,room):0);
            // Bend the supporting knee as the other foot reaches for the lower tread.
            float support=drop-Mathf.Max(0,step.rise)*.32f;
            float lower478=0;
            if(step.rise<0){
                float stance=.1f+Mathf.Repeat(step.phase-.1f,.5f);
                lower478=-step.rise*.32f*Move10Ease(.1f,.44f,stance)*(1-Move10Ease(.44f,.56f,stance));
                support+=lower478;
            }
            var a=Knee321(rig.left,ref soles.left,left,support,dt,stage.HasValue,step.fast496&&!heldLeft);
            var b=Knee321(rig.right,ref soles.right,right,support,dt,stage.HasValue,step.fast496&&!heldRight);
            // Keep the shelf approach current between climbs.
            float ease=soles.Anim124Drop(drop,dt,0);
            Vector3 hips;
            if(stage.HasValue){
                float low=-.085f,high=room;
                if(l&&!soles.left.brace443&&soles.left.sampled321&&dt>0)a.ShelfRange(ref low,ref high);
                if(r&&!soles.right.brace443&&soles.right.sampled321&&dt>0)b.ShelfRange(ref low,ref high);
                // Take up the last bit of slack before ground support resumes.
                if(step.stand478>0){
                    float bend=Mathf.Lerp(5,SupportBend443,step.stand478);
                    if(l)low=Mathf.Max(low,a.Drop(default,bend));
                    if(r)low=Mathf.Max(low,b.Drop(default,bend));
                }
                // Keep the lower tread reachable during the handoff to the shelf.
                float sink=Mathf.Max(drop>0?drop:-.085f,Mathf.Min(room,Mathf.Max(low,Mathf.Min(ease,high))));
                if(dt>0&&sink>high)sink=Mathf.Min(sink,Mathf.Max(high,soles.sink347+dt*.36f));
                // Keep the lateral weight shift through takeoff. Wall toes can move vertically.
                hips=Vector3.down*sink;
                if(step.entry>0&&dt>0){
                    hips=Vector3.SmoothDamp(previous,hips,ref soles.shiftRate443,.049f,3,dt);
                    // Keep moving over the pinned toe while the hands take the weight.
                    if(step.vault478&&l!=r&&soles.stageTime443<.1f){
                        var stance=l?a:b;
                        ref var foot=ref (l?ref soles.left:ref soles.right);
                        float keep=1-Move10Ease(0,.1f,soles.stageTime443);
                        stance.least=Mathf.Clamp(foot.flex321+foot.entryRate443*dt*keep,SupportBend443,160);
                        var shift=previous;
                        if(foot.liftLine496!=default){
                            var line=root.rotation*(foot.liftLine496+foot.liftRate536*(dt*keep)).normalized;
                            var move=-line*Mathf.Sqrt(stance.Length2(stance.least))-stance.line-previous;
                            move.y=0;
                            shift+=Vector3.ClampMagnitude(move,4*dt);
                        }
                        var stride=Follow443(stance,default,false,shift,0,room,0);
                        hips=Vector3.Lerp(hips,stride,keep);
                    }
                    if(l&&!soles.left.brace443||r&&!soles.right.brace443)hips.y=Mathf.Min(hips.y,-drop);
                }else soles.shiftRate443=default;
            }else{
                float vertical=soles.shiftRate443.y;
                hips=dt>0?Vector3.SmoothDamp(previous,Vector3.zero,ref soles.shiftRate443,.065f,2,dt):previous;
                if(l||r){
                    float travel=step.run>0||step.pivot496?dt:3*dt;
                    float rightLoad=0;
                    if(l&&r){
                        // A new pin fixes the shoe immediately. The hips still ride over the old one.
                        float load=Mathf.SmoothStep(0,1,Mathf.Min(soles.left.load536,soles.right.load536));
                        travel=Mathf.Min(travel,dt*Mathf.Lerp(.45f,1.6f,load));
                        rightLoad=a.least/(a.least+b.least);
                        if(soles.left.load536!=soles.right.load536)
                            rightLoad=Mathf.Lerp(soles.left.load536<soles.right.load536?1:0,rightLoad,load);
                        // The stair clips overlap for a tenth of a stride, including the last step onto pavement.
                        if(step.striding536&&(step.rise<0||soles.left.down478||soles.right.down478)){
                            float phase=Mathf.Repeat(step.phase,1);
                            float front=Move10Ease(0,.1f,Mathf.Repeat(phase,.5f));
                            rightLoad=phase<.5f?1-front:front;
                        }
                    }
                    hips=Follow443(l?a:b,l?b:a,l&&r,hips,travel,room,rightLoad);
                    if(step.run>0&&dt>0){
                        // Let the pelvis ride through double support without stretching either leg.
                        float limit=l?a.Drop(hips,SupportBend443):b.Drop(hips,SupportBend443);
                        if(l&&r)limit=Mathf.Max(limit,b.Drop(hips,SupportBend443));
                        if(step.rise<0)hips.y=Mathf.Min(hips.y,-lower478);
                        hips.y=Mathf.SmoothDamp(previous.y,hips.y,ref vertical,.057f,3,dt);
                        float ceiling=-Mathf.Min(room,limit);
                        if(hips.y>ceiling){hips.y=ceiling;vertical=Mathf.Min(0,vertical);}
                        soles.shiftRate443.y=vertical;
                    }
                }
            }
            soles.shift443=hips;
            rig.pelvis.position+=hips;
            Pin308(rig.left,ref soles.left,a,left,lt,root,dt,guest,step,hips,previous);
            Pin308(rig.right,ref soles.right,b,right,rt,root,dt,guest,step,hips,previous);
        }
        void PlantFeet(CastRig rig,float dt,bool guest=false){
#if AMHERST_TESTS
            long began134=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            Support308(rig,dt,guest,guest?rig.steps48.gait.contact:folk9Gait.contact);
#if AMHERST_TESTS
            if(!guest){
                Move277FootCost+=System.Diagnostics.Stopwatch.GetTimestamp()-began134;
                Move277FootSamples++;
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
