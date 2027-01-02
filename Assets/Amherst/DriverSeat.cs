using System;
using Unity.Cinemachine;
using UnityEngine;

namespace Amherst {
    // Carfeel: look back, the driver's seat view and the gear readout.
    public sealed partial class Homecoming {
#if ENABLE_MONO
        delegate void Hitch226Foot(People20Rig person,BodySide side,FootTarget target,Quaternion facing,ref Folk9Foot foot,float rise,float dt);
#endif
        // Prepare both sides of the door without changing vehicles or generating input.
        internal System.Collections.IEnumerator Hitch131Door(){
            if(coop16ServerOn||Valley.Headless||activePerson==null||!folk9On||folk9Library==null)yield break;
#if ENABLE_MONO
            if(Rooms19Host.Live){
                var rooms=Rooms19Host.Live;
                rooms.Flight259Door(Move10Compile56);
                yield return null;
                Move10Compile56((Func<Rooms19Live,Rooms19Spot,int,Rooms19Guest>)Rooms19MakeGuest);
                Move10Compile56((Action<Rooms19Guest,float>)Rooms19PoseGuest);
                yield return null;
            }
#endif
            if(walking)yield break;
#if ENABLE_MONO
            Move10Compile56((System.Action<float,float,float>)Walk);
            Move10Compile56((System.Action<float,float,float>)Move10Walk);
            Move10Compile56((System.Action)Move10Begin);
            Move10Compile56((System.Action<float>)Move10Sim);
            Move10Compile56((System.Func<CastRig,float,float>)Folk9Stroll);
            Move10Compile56((System.Action<CastRig,float,bool>)PlantFeet);
            Move10Compile56((System.Func<Vector3,float>)FootSurface);
            Move10Compile56((System.Action<float>)Folk9Turn);
            yield return null;
            // Mono compiles the foot solver's callees separately on the first exit.
            typeof(FootTarget).GetConstructor(new[]{typeof(Homecoming),typeof(BodySide),typeof(CastRig),
                typeof(float),typeof(Anim128Motion),typeof(Weight134View)})
                ?.MethodHandle.GetFunctionPointer();
            Move10Compile56((Hitch226Foot)SetFoot);
            Move10Compile56((Action<CastRig>)FootHooks);
            Move10Compile56((Action<CastRig>)SkipGesture);
            Move10Compile56((Action<CastRig,float>)Hold14);
            yield return null;
            Move10Compile56((System.Action)Board18Start);
            Move10Compile56((System.Action<CastRig,float>)Board18Pose);
            Move10Compile56((System.Action<bool,Cars18Body,bool,Transform,Vector3,Quaternion,Vector3>)motion52.Begin);
            Move10Compile56((System.Action<Homecoming,Vector3,Quaternion,float,float>)motion52.Pose);
            Move10Compile56((System.Action<float>)motion52.Limit);
            Move10Compile56((System.Action)Board18Camera);
            if(townAudio!=null)Move10Compile56((System.Action<Vector3,string,float,float>)townAudio.CarDoor23);
            yield return null;
            motion52.Hitch226Door();
            yield return null;
            Move10Compile56((Func<float,bool,bool>)BeginWalkCamera67);
            Move10Compile56((Action)FinishWalkCamera);
            Move10Compile56((Action<float>)EndWalkCamera67);
            yield return null;
#endif
            // Spread shell reads across loading frames. Move10Warm reuses these same profiles.
            if(Move10On&&walk12Hits&&Rag10On&&walk12Hulls){
                double end=Time.realtimeSinceStartupAsDouble+.004;
                for(int i=0;i<walk12Profile.Length;i++){
                    Walk12Hull(i);
                    if(Time.realtimeSinceStartupAsDouble<end)continue;
                    yield return null;
                    end=Time.realtimeSinceStartupAsDouble+.004;
                }
            }
            var rig=activePerson;
            motion52.Capture(rig,true);
            // Prepare the real graph. Restore the seated pose including bones adjusted by hand.
            var body=folk9Travelers[traveler]??=new Folk9Body(folk9Library,rig.person.female?1:0,rig.body,rig.named);
            var bones=rig.body.GetComponentsInChildren<Transform>(true);
            var saved=new Pose[bones.Length];
            for(int i=0;i<bones.Length;i++)saved[i]=new Pose(bones[i].localPosition,bones[i].localRotation);
            var last=rig.person.last;
            try{
                var idle=new Folk9Pose();
                idle.Begin(true);
                idle.Add(folk9Library.sets[body.gender]["idle_neutral_01"],0,1);
                idle.Apply(body);
                if(Move10On)Move10Warm();
            }finally{
                rig.person.last=last;
                for(int i=0;i<bones.Length;i++)bones[i].SetLocalPositionAndRotation(saved[i].position,saved[i].rotation);
            }
            yield return null;
        }
        bool cockpit,lookingBack;
        float look32;
        bool ChaseLook32=>!walking&&!inspecting&&!aboard14&&!Coop16Riding&&View33<=ViewFar;
        float camLean,seatTurn,camHeading;
        bool seatFresh=true;
        // Convert seat response rates to Cinemachine's time to 1% residual.
        static readonly float seatDecay67=-Mathf.Log(Damper.kNegligibleResidual);
        Vector3 headSeat,headScale;
        Transform hiddenHead;
        static readonly string[] gearNames={"R","N","1","2","3","4","5","6","7"};

        void ResetSeat(){
            look32=0;
            camLean=seatTurn=0;
            seatFresh=true;lookingBack=false;
        }
        void CutCamera(){SuspendCamera67();CutHistory();}
        bool SeatView=>cockpit&&!walking&&!hood&&!inspecting;
        void ShowHead(){
            if(hiddenHead){hiddenHead.localScale=headScale;hiddenHead=null;}
        }
        void SeatLate(){
            if(!SeatView)ShowHead();
            else Valley.FirstPerson=true;
        }
        void DriveCamera67(float dt){
            if(shotCamera||Time.inFixedTimeStep){SuspendCamera67();return;}
            bool feel=valleyOn&&On(Valley.Sys.CarFeel)&&feelReady&&activePerson!=null;
            bool back=feel&&I1Held(Cmd.LookBack);
            if(back!=lookingBack){lookingBack=back;CutCamera();}
            if(!hood&&(!cockpit||!feel)){
                if(feel&&!back&&chase33==ViewCinema&&Cinema33(dt))return;
                ChaseCamera67(dt,back,feel);
                return;
            }
            SuspendCamera67();
            Vector3 eye,aim;
            float fov=63;
            if(back&&(hood||!touring)){
                // The closed GT's canopy blocks the view aft.
                eye=car.TransformPoint(new Vector3(0,1.36f,-1.55f));
                aim=eye-Vector3.ProjectOnPlane(car.forward,Vector3.up).normalized*20+Vector3.down*1.2f;
            }else if(hood){
                var forward=Quaternion.Euler(0,yaw*Mathf.Rad2Deg,0)*Vector3.forward;
                eye=car.position+forward*1.25f+Vector3.up*(1.32f+pitch);
                aim=car.position+forward*20+Vector3.up*.95f;
            }else{
                float turning=seatFresh||dt<=0?0:Angle(camHeading,heading)/dt;
                camHeading=heading;
                camLean+=Damper.Damp(Mathf.Clamp(swaySide,-8,8)-camLean,seatDecay67/5,dt);
                eye=aim=default;
                SeatCamera(dt,Mathf.Abs(speed),turning,ref eye,ref aim,ref fov);
            }
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
            lens.fieldOfView=fov;
            if(hood&&!back)Cabin21(dt);
        }
        void SeatCamera(float dt,float v,float turning,ref Vector3 eye,ref Vector3 aim,ref float fov){
            var head=activePerson.head;
            if(hiddenHead!=head){ShowHead();hiddenHead=head;headScale=head.localScale;}
            Vector3 local=car.InverseTransformPoint(head.position);
            if(seatFresh){headSeat=local;seatTurn=0;seatFresh=false;}
            else headSeat+=Damper.Damp(local-headSeat,seatDecay67/3,dt);
            head.localScale=headScale*.001f;
            // Eyes sit a little above and ahead of the head joint, under the roof lining.
            // The GT's cowl is high and its canopy long, so its driver is seated taller.
            Vector3 eyes=headSeat+PlayerSize*(touring||Taken18?new Vector3(0,.085f,.075f):new Vector3(0,.19f,-.01f));
            if(Taken18)eyes.y+=seatDrop18;      // the view stays as high as it was
            eyes.y=Mathf.Min(eyes.y,Taken18?Eye18:touring?1.085f:1.065f);
            seatTurn+=Damper.Damp(Mathf.Clamp(turning*.24f,-.16f,.16f)-seatTurn,seatDecay67/4,dt);
            eyes.x+=Mathf.Clamp(camLean*.004f,-.03f,.03f);
            float yawLook=gaze+seatTurn;
            // Looking back, the driver rises and leans inboard to see past the headrest.
            if(lookingBack){yawLook=Mathf.PI;eyes.x=touring?.02f:.22f;eyes.y+=touring?.12f:.07f;eyes.z-=.12f;}
            var lean=SwayRotation;
            eye=car.TransformPoint(Swayed(eyes,lean));
            float down=Mathf.Clamp((lookingBack?8f:touring?5.5f:9f)-pitch*9,-24,30);
            var ahead=Quaternion.Euler(down,yawLook*Mathf.Rad2Deg,0)*Vector3.forward;
            // Follow the body a little; the camera itself never rolls, so the horizon stays level.
            aim=eye+(car.rotation*Quaternion.Slerp(Quaternion.identity,lean,.6f))*ahead*12;
            fov=(touring?62:66)-5+Mathf.Min(v,42)*.14f;
        }
        partial void CarFeelHud(){
#if AMHERST_TESTS
            Load13.Hitch131Step(Load13.Hitch131HudBefore,Load13.Hitch131HudAfter);
#endif
            if(!feelReady||walking)return;
            var set=Gears;
            string label=gearNames[Mathf.Clamp(gear+1,0,gearNames.Length-1)];
            float x=W-144,y=H-126;
            if(!Manual20Mode){Right(label,W-192,y-18,34,36,30,Ink,bold);Right(label,W-194,y-20,34,36,30,Milk,bold);}
            Manual20Hud();
            const int cells=23;
            float lit=Mathf.Clamp01(rpm/set.redline)*cells;
            for(int i=0;i<cells;i++){
                bool red=i>=cells-3;
                Color c=i<lit?(red?new Color(.93f,.27f,.19f):Gold):red?new Color(.36f,.09f,.08f,.95f):Ink;
                float h=4+i*.3f;
                Fill(x+i*5,y+9-h,3.6f,h,c);
            }
            Text("RPM",x,y-19,40,13,10,Milk,bold);
            if(cockpit)Right("DRIVER'S SEAT",x+15,y-19,100,13,10,Muted,bold);
        }
    }
}
