using System;
using UnityEngine;

// A smoke break on the bench of the finished gazebo (owner, Dec 29, 2026): light up, take a few drags, put it out.
// Shelter28.cs starts and ends it; friends see it through held item 14 of the sitting pose.
namespace Amherst {
    public sealed partial class Homecoming {
        const int Break61Held=14;
        const float Break61Lit=2.1f,Break61First=4.2f,Break61Round=9,Break61Length=Break61First+7*Break61Round,Break61End=Break61Length+1.4f;
        const float Break61Filter=.024f,Break61Long=.084f,Break61Stub=.034f,Break61Thick=.0082f;
        sealed class Break61Set {
            internal Transform root,paper,filter,ember,lighter,flame;
            internal Material glow;
            internal float time,age,wisp,breath;internal int frame=-9;internal bool struck,quit;
            internal Vector3 mouthEnd,emberEnd;
        }
        readonly Break61Set[] break61Sets=new Break61Set[Net16.Net16Session.MaxPeers+1];     // the last one is the player's own
        bool break61On;
        internal bool Break61Smoking=>break61On&&shelter28Doing==Shelter28Job.Sit;

        // While sitting, before standing up is looked at.
        void Break61Tick(){
            var own=break61Sets[break61Sets.Length-1];
            if(break61On&&own!=null&&own.time>=Break61End){break61On=false;Tell("Break's over. The gazebo is still standing.",4);}
            shelter28Prompt=Shelter28WorkHint(break61On?"stub":"smoke",0);
            if(!Shelter28Blow())return;
            if(break61On){if(own!=null)own.quit=true;return;}
            break61On=true;
            if(own!=null){own.time=own.age=0;own.struck=own.quit=false;}
            Tell("Smoke break. You earned it.",4);
        }

        // ------------------------------------------------------------ the things
        Break61Set Break61Make(){
            var s=new Break61Set{root=new GameObject("Smoke break").transform};
            s.root.SetParent(shelter28Root.transform,false);
            Transform Piece(PrimitiveType kind,string name,Material look){
                var go=GameObject.CreatePrimitive(kind);go.name=name;
                Destroy(go.GetComponent<Collider>());
                go.GetComponent<Renderer>().sharedMaterial=look;
                go.transform.SetParent(s.root,false);
                return go.transform;
            }
            s.paper=Piece(PrimitiveType.Cylinder,"Paper",Shelter28Paint28(new Color(.86f,.85f,.81f),0,.1f));
            s.filter=Piece(PrimitiveType.Cylinder,"Filter",Shelter28Paint28(new Color(.72f,.42f,.17f),0,.15f));
            s.glow=Shelter28Paint28(new Color(.16f,.13f,.12f),0,.05f);
            s.ember=Piece(PrimitiveType.Cylinder,"Ember",s.glow);
            s.lighter=Piece(PrimitiveType.Cube,"Lighter",Shelter28Paint28(new Color(.62f,.6f,.56f),.9f,.65f));
            var fire=Shelter28Paint28(new Color(1,.6f,.2f),0,0);
            if(fire)LitGlow.Shown(fire,new Color(5,2.3f,.55f));
            s.flame=Piece(PrimitiveType.Sphere,"Flame",fire);
            s.flame.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return s;
        }
        static void Break61Show(Transform part,bool on){if(part.gameObject.activeSelf!=on)part.gameObject.SetActive(on);}
        static void Break61Rod(Transform rod,Vector3 a,Vector3 b,float thick){
            rod.SetPositionAndRotation((a+b)*.5f,Quaternion.FromToRotation(Vector3.up,b-a));
            rod.localScale=new Vector3(thick,(b-a).magnitude*.5f,thick);
        }

        // ------------------------------------------------------------ the hand
        // The cigarette lies between index and middle finger, across the second joints.
        static void Break61Fingers(BodySide hand,Vector3 along,Vector3 palm,float weight){
            var across=Vector3.Cross(palm,along)*hand.sign;
            for(int i=0;i<5;i++)for(int j=0;j<3;j++){
                var joint=hand.digits[i,j];
                var segment=j<2?hand.digits[i,j+1].position-joint.position:joint.TransformDirection(hand.distal77[i]);
                Vector3 to;
                if(i==0)to=j==0?along*.55f+palm*.55f+across*.6f:along*.8f+palm*.5f+across*.05f;
                else{
                    float bend=(i==1?12+j*13:i==2?13+j*14:i==3?34+j*32:40+j*34)*Mathf.Deg2Rad;
                    to=along*Mathf.Cos(bend)+palm*Mathf.Sin(bend)+across*(i==1?.07f:i==2?-.05f:0);
                }
                joint.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(segment,to),weight)*joint.rotation;
            }
        }
        static Vector3 Break61Gap(BodySide hand)=>
            (hand.digits[1,1].position+hand.digits[1,2].position+hand.digits[2,1].position+hand.digits[2,2].position)*.25f;
        // Which way the cigarette points: out of the back of the hand, square to the two fingers.
        static Vector3 Break61Axis(BodySide hand,Quaternion frame)=>Vector3.ProjectOnPlane(-(frame*Vector3.forward),
            hand.digits[1,2].position-hand.digits[1,1].position+hand.digits[2,2].position-hand.digits[2,1].position).normalized;
        static Vector3 Break61Mouth(CastRig rig,out Vector3 forward){
            var face=rig.head.rotation*rig.face61;
            forward=face*Vector3.forward;
            return rig.head.position+face*rig.mouth61*rig.WorldSize;
        }
        // Where the lips meet, in millimeters over and in front of the head bone, measured on each model.
        static Vector3 Mouth61(string who){
            var (up,ahead)=who switch{
                "Aoi"=>(-9f,118f),"Bo"=>(-5,116.5f),"Cameron"=>(-8,124.5f),"Danny"=>(-10,124.5f),"Grace"=>(-12,94.5f),"Jorge"=>(-19,114),
                "Omari"=>(-13,125),"Sunita"=>(-9,116),"Vivian"=>(-10,111.5f),"Walter"=>(-11,99.5f),"Zuri"=>(-12,117),_=>(-10,117)
            };
            return new Vector3(0,up,ahead)*.001f;
        }
        // 0 to 1 and back, as a hand moves.
        static float Break61Ease(float t,float from,float to)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,t));
        // How far the hand is on its way to the mouth, and how hard the player draws.
        static float Break61Lift(float t,out float draw,out float breath){
            draw=breath=0;
            if(t>=Break61Length)return 0;
            if(t<Break61First){
                draw=Break61Ease(t,Break61Lit,Break61Lit+.25f)*(1-Break61Ease(t,3,3.25f));
                breath=t>=3.55f&&t<Break61First+.5f?1:0;
                return Break61Ease(t,.75f,1.65f)*(1-Break61Ease(t,3.2f,4.2f));
            }
            float p=Mathf.Repeat(t-Break61First,Break61Round);
            draw=Break61Ease(p,5.35f,5.7f)*(1-Break61Ease(p,6.5f,6.75f));
            breath=t<Break61First+.5f||p>=7.1f&&p<8.5f?1:0;
            return Break61Ease(p,4.3f,5.3f)*(1-Break61Ease(p,6.75f,7.75f));
        }

        static Quaternion Axe146Hand(BodySide arm){
            var along=Along77(arm).normalized;var across=Across77(arm);
            return Quaternion.LookRotation(Vector3.Cross(along,across)*arm.sign,along);
        }
        static void Axe146Cigarette(Break61Set s,BodySide arm,float size){
            float burnt=Mathf.Clamp01((s.age-Break61Lit)/(Break61Length-Break61Lit));
            float rest=Mathf.Lerp(Break61Long,Break61Stub,burnt)*size;
            var axis=Break61Axis(arm,Axe146Hand(arm));
            s.mouthEnd=Break61Gap(arm)-axis*(.028f*size);
            var joint=s.mouthEnd+axis*(Break61Filter*size);
            s.emberEnd=s.mouthEnd+axis*rest;
            var ash=s.emberEnd-axis*(.005f*size);
            Break61Rod(s.filter,s.mouthEnd,joint,Break61Thick*1.02f*size);
            Break61Rod(s.paper,joint,ash,Break61Thick*size);
            Break61Rod(s.ember,ash,s.emberEnd,Break61Thick*.94f*size);
        }

        // After the sitting pose. The same for the player and for a friend.
        void Break61Pose(Break61Set s,CastRig rig,float dt){
            float t=s.time;
            float size=rig.WorldSize;
            var arm=rig.right;
            var f=rig.body.forward;var r=rig.body.right;var u=Vector3.up;
            float weight=Break61Ease(t,0,.55f)*(1-Break61Ease(t,Break61Length+.7f,Break61End));
            float lift=Break61Lift(t,out float draw,out float breath);
            var mouth=Break61Mouth(rig,out var face);
            var faceUp=Vector3.ProjectOnPlane(u,face).normalized;
            var faceRight=Vector3.Cross(faceUp,face);

            // Three places: the pocket, the knee and the mouth. Each has a point, a palm and a way for the fingers.
            var pocketAt=arm.thigh.position+(r*.09f+u*.1f+f*.1f)*size;
            var pocketWay=(f*.75f-u*.65f).normalized;var pocketPalm=Vector3.ProjectOnPlane(-r,pocketWay).normalized;
            var kneeAt=arm.knee.position+(u*.105f-f*.02f+r*.01f)*size;
            var kneeWay=(f*.93f-u*.3f-r*.12f).normalized;var kneePalm=Vector3.ProjectOnPlane(-r*.72f-u*.7f,kneeWay).normalized;
            var outward=(face*.95f-faceUp*.17f+faceRight*.2f).normalized;
            var lipAt=mouth+outward*(.024f*size);
            var lipPalm=-outward;var lipWay=Vector3.ProjectOnPlane(faceUp*.6f-faceRight*.8f,lipPalm).normalized;
            float out1=Break61Ease(t,.55f,1.3f)*(1-Break61Ease(t,Break61Length+.1f,Break61Length+.7f));
            Quaternion Frame(Vector3 way,Vector3 palm)=>Quaternion.LookRotation(palm,way);
            var low=Vector3.Lerp(pocketAt,kneeAt,out1);
            var lowTurn=Quaternion.Slerp(Frame(pocketWay,pocketPalm),Frame(kneeWay,kneePalm),out1);
            var at=Vector3.Lerp(low,lipAt,lift)+(f*.09f+r*.03f)*(Mathf.Sin(lift*Mathf.PI)*size);
            var turn=Quaternion.Slerp(lowTurn,Frame(lipWay,lipPalm),lift);
            // A hand at rest is never quite still, and it flicks the ash off halfway.
            float still=Mathf.Repeat(t,Break61Round)/Break61Round*Mathf.PI*2;
            at+=u*((1-lift)*Mathf.Sin(still*2)*.0035f*size);
            turn=Quaternion.AngleAxis((1-lift)*Mathf.Sin(still)*3,f)*turn;

            var a=arm.upper.localRotation;var b=arm.lower.localRotation;var c=arm.wrist.localRotation;
            Vector3 way=turn*Vector3.up,palm=turn*Vector3.forward;
            // Turn the hand first, set the fingers, then bring the gap between them to its mark.
            var rotation=turn*Quaternion.Inverse(Axe146Hand(arm))*arm.wrist.rotation;
            arm.wrist.rotation=rotation;
            Break61Fingers(arm,way,palm,weight);
            // At the lips it is the end of the filter that has to arrive, whatever the fingers' bend does to it.
            at+=(mouth-outward*(.004f*size)-lipAt+Break61Axis(arm,Axe146Hand(arm))*(.028f*size))*lift;
            var offset=Break61Gap(arm)-arm.wrist.position;
            var root=arm.upper.position;
            var goal=root+Vector3.ClampMagnitude(at-offset-root,ArmLength79(arm)*.985f);
            Reach(arm.upper,arm.lower,arm.wrist,goal,r*.55f-u-f*.1f);
            var fore=(arm.wrist.position-arm.lower.position).normalized;
            var twist=rotation*Quaternion.Inverse(arm.wrist.rotation);
            var v=Vector3.Project(new Vector3(twist.x,twist.y,twist.z),fore);
            arm.lower.rotation=Quaternion.Slerp(Quaternion.identity,new Quaternion(v.x,v.y,v.z,twist.w).normalized,.55f)*arm.lower.rotation;
            arm.wrist.rotation=rotation;
            if(weight<1){
                arm.upper.localRotation=Quaternion.Slerp(a,arm.upper.localRotation,weight);
                arm.lower.localRotation=Quaternion.Slerp(b,arm.lower.localRotation,weight);
                arm.wrist.localRotation=Quaternion.Slerp(c,arm.wrist.localRotation,weight);
            }

            // The cigarette, square to the two fingers that hold it.
            bool there=t>.6f&&t<Break61Length+.45f;
            Break61Show(s.paper,there);Break61Show(s.filter,there);Break61Show(s.ember,there);
            Axe146Cigarette(s,arm,size);
            bool lit=t>Break61Lit&&t<Break61Length+.2f;
            if(s.glow)LitGlow.Shown(s.glow,lit?new Color(1.3f,.24f,.03f)*(.55f+draw*.95f):Color.black);

            // The lighter in the left hand.
            float left=Break61Ease(t,1,1.7f)*(1-Break61Ease(t,2.75f,3.4f));
            bool lighter=left>.35f;
            Break61Show(s.lighter,lighter);
            bool burning=t>Break61Lit-.25f&&t<2.7f;
            Break61Show(s.flame,burning);
            if(left>0){
                var under=s.emberEnd-u*(.052f*size)+face*(.004f*size);
                Grip77(rig.left,Vector3.Lerp(rig.left.knee.position+(u*.16f+f*.05f)*size,under,left),-r*.5f-u,r,u,.0095f*size,left);
                var palm61=Center77(rig.left,.0095f*size);
                s.lighter.SetPositionAndRotation(palm61+u*(.008f*size),Quaternion.LookRotation(f,u));
                s.lighter.localScale=new Vector3(.019f,.056f,.012f)*size;
                float flicker=1+.16f*Mathf.Sin(t*41)+.1f*Mathf.Sin(t*67);
                s.flame.SetPositionAndRotation(palm61+u*((.036f+.011f*flicker)*size),Quaternion.identity);
                s.flame.localScale=new Vector3(.006f,.022f*flicker,.006f)*size;
            }
            Break61Smoke(s,dt,lit&&there,breath>0,mouth,face,size);
            if(!s.struck&&t>=Break61Lit-.3f){s.struck=true;Fx76("lighter",s.emberEnd,.8f);}
        }
        void Break61Smoke(Break61Set s,float dt,bool lit,bool breath,Vector3 mouth,Vector3 face,float size){
            var spray=kitSpray18;
            if(spray==null||dt<=0)return;
            Vector3 Any()=>UnityEngine.Random.insideUnitSphere;
            if(lit)for(s.wisp+=dt;s.wisp>.07f;s.wisp-=.07f)
                spray.Break61(s.emberEnd,Vector3.up*.13f+Any()*.012f,.011f*size,2.1f,.2f);
            else s.wisp=0;
            if(breath)for(s.breath+=dt;s.breath>.035f;s.breath-=.035f)
                spray.Break61(mouth+face*(.02f*size),face*(.75f+.25f*UnityEngine.Random.value)-Vector3.up*.12f+Any()*.09f,.036f*size,1.9f,.15f);
            else s.breath=0;
        }

        // The smoker's clock goes along in the pose's aim, which nobody needs while sitting: 0 to 180 for the whole break.
        int Break61Clock{get{var own=break61Sets[break61Sets.Length-1];return own==null?0:Mathf.Clamp(Mathf.RoundToInt(own.time/Break61End*180),0,180);}}
        // One smoker's frame: the clock, then the pose. 'slot' is a guest's number, or the last one for the player.
        void Break61Frame(int slot,CastRig rig,float dt,int told=-1){
            if((uint)slot>=(uint)break61Sets.Length||rig==null||!shelter28Root)return;
            var s=break61Sets[slot];
            if(s==null||!s.root)break61Sets[slot]=s=Break61Make();
            if(s.frame==Time.frameCount)return;
            bool fresh=s.frame<Time.frameCount-2;
            if(fresh){s.wisp=s.breath=0;s.root.gameObject.SetActive(true);}
            s.frame=Time.frameCount;
            s.time+=dt;s.age+=dt;
            // Put out early: first the hand comes down from the mouth.
            if(s.quit&&s.time>=Break61First&&s.time<Break61Length&&Break61Lift(s.time,out _,out _)<.01f)s.time=Break61Length;
            if(told>=0){
                // Someone who comes along later sees the break where it is.
                float theirs=told*Break61End/180;
                if(fresh||Mathf.Abs(theirs-s.time)>1){s.time=s.age=theirs;s.struck=theirs>Break61Lit;}
            }
            Break61Pose(s,rig,dt);
        }
        void Break61Hide(int slot){var s=break61Sets[slot];if(s!=null&&s.root&&s.root.gameObject.activeSelf)s.root.gameObject.SetActive(false);}
        // Whoever stopped smoking has nothing left in the hand.
        void Break61Clear(){
            if(shelter28Doing!=Shelter28Job.Sit)break61On=false;
            if(!break61On)Break61Hide(break61Sets.Length-1);
            foreach(var s in break61Sets)if(s!=null&&s.root&&s.frame<Time.frameCount-1&&s.root.gameObject.activeSelf)s.root.gameObject.SetActive(false);
        }
    }
    internal sealed partial class Spray18 {
        ParticleSystem break61Smoke;
        void Break61Init(){
            break61Smoke=Puffs("Cigarette smoke","TyreSmoke",420,2.1f,1.3f,.16f,6.5f,.12f,CrashFade);
            // Tire smoke fades out within three meters of the camera and next to anything solid. This is always there.
            var ink=break61Smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            softInks.Remove(ink);
            ink.SetVector(SoftFade,Vector4.zero);ink.SetVector(NearFade,new Vector4(.2f,1/.3f,0,0));
        }
        internal void Break61(Vector3 at,Vector3 velocity,float size,float life,float alpha){
            break61Smoke.Emit(new ParticleSystem.EmitParams{position=at,velocity=velocity,startSize=size,
                startLifetime=life*(.85f+.3f*UnityEngine.Random.value),startColor=new Color(.93f,.94f,.96f,alpha)},1);
        }
    }
}
