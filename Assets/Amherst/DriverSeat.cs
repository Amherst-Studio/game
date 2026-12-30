using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    // Carfeel: the living chase camera, look back, the driver's seat view and the gear readout.
    public sealed partial class Homecoming {
#if ENABLE_MONO
        delegate void Hitch131Slide(float dt,float range,bool onFoot,ref Vector2 pivot,ref Vector2 offset,out float tight);
        delegate void Move132Steady(float dt,ref Vector3 eye);
        delegate void Move132Out(Vector2 player,ref Vector3 eye);
        delegate void Perf132Weight(CastRig rig,Transform root,float speed,float clock,float dt,ref Folk9Foot left,ref Folk9Foot right,float carry);
        delegate void Perf132Foot(BodySide side,FootTarget target,Quaternion facing,ref Folk9Foot foot,float rise,float dt);
        delegate Vector3 Perf132Goal(bool left,Vector3 goal,in Folk9Foot foot,float floor);
        delegate Quaternion Perf132Turn(bool left,Quaternion target,in Folk9Foot foot);
        delegate void Perf132Aim(Vector3 feet,float range,ref Vector3 eye,ref Vector3 aim);
        delegate void Perf132Shoulder(float dt,float range,float tight,ref Vector3 eye);
        delegate void Perf132Porch(Vector2 at,float deck,float range,ref Vector3 eye,ref Vector3 aim);

        // Mono compiles callees separately. Keep the first foot solve off the exit frame.
        void Perf132Feet(){
            Move10Compile56((Action<Folk9Library.Set,Folk9Pose,float>)Move10OverStride);
            Move10Compile56((Perf132Weight)anim124Weight.Apply);
            Move10Compile56((Func<Folk9Body,int,float,float,byte,bool,byte>)anim128Player.Apply);
            Move10Compile56((Func<CastRig,Transform,Quaternion>)anim128Player.Step131Stance);
            Move10Compile56((Perf132Goal)anim128Player.Step131Goal);
            Move10Compile56((Perf132Turn)anim128Player.Step131Rotation);
            Move10Compile56((Perf132Foot)SetFoot);
            Move10Compile56((Action<CastRig>)FootHooks);
            Move10Compile56((Action<CastRig>)SkipGesture);
            Move10Compile56((Action<CastRig,float>)Hold14);
            typeof(FootTarget).GetConstructor(new[]{typeof(Homecoming),typeof(BodySide),typeof(CastRig),
                typeof(float),typeof(Anim128Motion)})?.MethodHandle.GetFunctionPointer();
        }
        void Perf132Board(){
            Move10Compile56((Action)activePerson.steps48.Clear48);
            motion52.Perf132Door();
        }
        void Perf132Prepare(Action prepare){
#if AMHERST_TESTS
            ulong before=Perf132State();
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            prepare();
#if AMHERST_TESTS
            double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
            perf132WarmMs+=ms;
            perf132PeakMs=Math.Max(perf132PeakMs,ms);
            if(before!=Perf132State())perf132Changed=true;
            perf132Groups++;
#endif
        }
        // Prepare the lens queries without seeding the slide or moving the camera.
        void Perf132View(){
            Move10Compile56((Action<Vector2,float,List<WorldData.Footprint>,List<Vector3>>)town.NearObstacles);
            Move10Compile56((Func<WorldData.Footprint,Vector2,Vector2,float,bool,float>)town.CameraHit);
            Move10Compile56((Func<Vector2,Vector2,float,float>)Room);
            Move10Compile56((Func<Vector2,Vector2,float,bool>)Screened);
            Move10Compile56((Func<float,Vector2,Vector2,float,float,float>)ShoulderWish32);
            Move10Compile56((Func<Vector2,Vector2,float,float,bool>)ShoulderOpen32);
            Move10Compile56((Func<Vector2,bool>)ShoulderFree);
            Move10Compile56((Perf132Shoulder)OverShoulder);
            Move10Compile56((Func<float,Vector3,Vector3>)Shelter28Eye);
            Move10Compile56((Func<Vector2,Vector2,float,float,float>)GalleryRange);
            Move10Compile56((Func<Vector2,Vector2,float,float,float>)Neighborhood.RidgeRange);
            Move10Compile56((Func<Vector2,Vector2,float,float,float>)Neighborhood.EastRange);
            Move10Compile56((Func<Vector2,Vector2,float,float>)Store30.CameraRange);
            Move10Compile56((Perf132Aim)GalleryAim);
            Move10Compile56((Perf132Aim)Neighborhood.RidgeAim);
            Move10Compile56((Perf132Aim)Neighborhood.EastAim);
            Move10Compile56((Perf132Porch)HawthornAim);
        }
#endif
        // Prepare both sides of the door without changing vehicles or generating input.
        internal System.Collections.IEnumerator Hitch131Door(){
            if(coop16ServerOn||Valley.Headless||activePerson==null||!folk9On||folk9Library==null)yield break;
#if ENABLE_MONO
            if(Rooms19Host.Live){
                var rooms=Rooms19Host.Live;
                rooms.Flight233Door(Move10Compile56);
                yield return null;
                Move10Compile56((Func<Rooms19Live,Rooms19Spot,int,Rooms19Guest>)Rooms19MakeGuest);
                Move10Compile56((Action<Rooms19Guest,float>)Rooms19PoseGuest);
                Move10Compile56((Action<Rooms19Guest,CastRig,float>)Counter125Look);
                Move10Compile56((Action<Rooms19Live>)Doors207Seat);
                yield return null;
            }
            if(Move10On){
                var prepare=Weight134Warm();
                while(prepare.MoveNext())yield return prepare.Current;
            }
#endif
            if(walking)yield break;
#if ENABLE_MONO
            Move10Compile56((System.Action<float,float,float>)Walk);
            Move10Compile56((System.Action<float,float,float>)Move10Walk);
            Move10Compile56((System.Action)Move10Begin);
            Move10Compile56((System.Action<float>)Move10Sim);
            yield return null;
            Move10Compile56((System.Func<CastRig,float,float>)Folk9Stroll);
            Move10Compile56((System.Action<CastRig,float,bool>)PlantFeet);
            Move10Compile56((System.Func<Vector3,float>)FootSurface);
            Move10Compile56((System.Action<float>)Anim124Look);
            Move10Compile56((System.Action<float>)Folk9Turn);
            yield return null;
            Perf132Prepare(Perf132Feet);
            yield return null;
            Move10Compile56((System.Action)Board18Start);
            Move10Compile56((System.Action<CastRig,float>)Board18Pose);
            Move10Compile56((System.Action<bool,Cars18Body,bool,Transform,Vector3,Quaternion,Vector3,int>)motion52.Begin);
            yield return null;
            Move10Compile56((System.Action<Homecoming,Vector3,Quaternion,float,float>)motion52.Pose);
            Move10Compile56((System.Action<float>)motion52.Limit);
            Move10Compile56((System.Action)Board18Camera);
            if(townAudio!=null)Move10Compile56((System.Action<Vector3,string,float,float>)townAudio.CarDoor23);
            yield return null;
            double perf132Start=Time.realtimeSinceStartupAsDouble;
            Perf132Prepare(Perf132Board);
            if(Time.realtimeSinceStartupAsDouble-perf132Start>=.003)yield return null;
            Perf132Prepare(Perf132View);
            yield return null;
            Move10Compile56((Hitch131Slide)SlideCamera);
            Move10Compile56((System.Func<float,float,float,float>)Passage);
            Move10Compile56((System.Func<Vector2,bool>)Cornered);
            yield return null;
            Move10Compile56((Move132Steady)SteadyCamera);
            Move10Compile56((Move132Out)Store30.CameraOut);
            yield return null;
            Move10Compile56((System.Action<float>)FinishWalkCamera);
            Move10Compile56((System.Action<float,bool>)Guns27Camera);
            yield return null;
#endif
            // Fill the shoulder lists without changing the driver's camera history.
            var back=-WorldData.Direction(heading);
            town.NearObstacles(player,Outlook+1,slideWalls,slidePosts);
            float range=town.CameraRange(player,back,3.12f,true);
            range=GalleryRange(player,back,3.12f,range);
            range=Neighborhood.RidgeRange(player,back,3.12f,range);
            range=Neighborhood.EastRange(player,back,3.12f,range);
            Store30.CameraRange(player,back,range);
            yield return null;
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
            if(walking||activePerson==null)yield break;
            motion52.Capture(activePerson,true);
            yield return null;
            if(walking||activePerson==null)yield break;
            var rig=activePerson;
            // Prepare the real graph. Restore the seated pose including bones adjusted by hand.
            var body=folk9Travelers[traveler]??=new Folk9Body(folk9Library,rig.person.female?1:0,rig.body,rig.named);
            var bones=rig.body.GetComponentsInChildren<Transform>(true);
            var saved=new Pose[bones.Length];
            var idle=new Folk9Pose();
            idle.Begin(true);
            idle.Add(folk9Library.sets[body.gender]["idle_neutral_01"],0,1);
            // The feet and the rag doll each need an upright rig for one slice.
            for(int phase=0;phase<(Move10On?2:1);phase++){
                if(walking||activePerson!=rig)yield break;
                for(int i=0;i<bones.Length;i++)saved[i]=new Pose(bones[i].localPosition,bones[i].localRotation);
                var last=rig.person.last;
                var soles=anim124Floor;
                byte contact=folk9Gait.contact;
                bool left=rig.left.planted,right=rig.right.planted;
                try{
                    idle.Apply(body);
                    if(phase==0){
                        anim124Floor=default;
                        anim128Player.Reset();
                        folk9Gait.contact=anim128Player.Apply(body,100,0,0,3);
                        PlantFeet(rig,0);
                    }else Move10Warm();
                }finally{
                    anim128Player.Reset();
                    anim124Floor=soles;folk9Gait.contact=contact;
                    rig.left.planted=left;rig.right.planted=right;
                    rig.person.last=last;
                    for(int i=0;i<bones.Length;i++)bones[i].SetLocalPositionAndRotation(saved[i].position,saved[i].rotation);
                }
                yield return null;
            }
        }
        bool nearDeckDoor;
        bool EastRearEyes(Vector2 p){
#if AMHERST_TESTS
            Load13.Hitch131Step(Load13.Hitch131Car,Load13.Hitch131Walker);
#endif
            if(p.x<704||p.x>717||p.y< -1014||p.y> -1005)return nearDeckDoor=false;
            var q=Neighborhood.EastLot(p);
            return nearDeckDoor=q.x> -6.67f&&q.x< -1.81f&&q.y< -5.35f&&q.y>(nearDeckDoor?-9.02f:-6.71f);
        }
        static void EastRearAim(Vector2 p,float feet,float range,float pitch,ref Vector3 eye,ref Vector3 aim){
#if AMHERST_TESTS
            Hitch36.Current?.Perf132Mark(3);
            Load13.Hitch131Step(Load13.Hitch131Walker,Load13.Hitch131View);
            Load13.Hitch131Step(Load13.Hitch131Soles,Load13.Hitch131View);
#endif
            if(p.x<704||p.x>717||p.y< -1014||p.y> -1005)return;
            var q=Neighborhood.EastLot(p);
            float w=Mathf.SmoothStep(0,1,(q.y+11.21f)/1.1f)*Mathf.SmoothStep(0,1,(-q.y-5.35f)/.91f)*
                Mathf.SmoothStep(0,1,q.x+7.64f)*Mathf.SmoothStep(0,1,-.82f-q.x);
            if(w==0)return;
            float h=Mathf.Max(eye.y,feet+1.97f+pitch);
            eye.y=Mathf.Lerp(eye.y,h,w);
            float center=feet+1.01f;
            aim.y=Mathf.Lerp(aim.y,center+2.34f*(center-h)/Mathf.Max(1.22f,range),w);
        }

        bool cockpit,lookingBack;
        float look32;
        bool ChaseLook32=>!walking&&!inspecting&&!aboard14&&!Coop16Riding&&View33<=ViewFar;
        float surge,surgeRate,lag,lagRate,camLean,seatFov,seatTurn,camHeading;
        bool camFresh=true,seatFresh=true;
        Vector3 headSeat,headScale;
        Transform hiddenHead;
        static readonly string[] gearNames={"R","N","1","2","3","4","5","6","7"};

        void ResetSeat(){
            look32=0;
            surge=surgeRate=lag=lagRate=camLean=seatTurn=0;
            camFresh=seatFresh=true;lookingBack=false;
        }
        void CutCamera(){CutHistory();}
        bool SeatView=>cockpit&&!walking&&!hood&&!inspecting;
        void ShowHead(){
            if(hiddenHead){hiddenHead.localScale=headScale;hiddenHead=null;}
        }
        void SeatLate(){
            if(!SeatView)ShowHead();
            else Valley.FirstPerson=true;
        }
        static Vector3 Turned(Vector3 v,float radians){
            float c=Mathf.Cos(radians),s=Mathf.Sin(radians);
            return new Vector3(v.x*c+v.z*s,v.y,v.z*c-v.x*s);
        }
        partial void CarFeelCamera(float dt,int view,ref Vector3 eye,ref Vector3 aim,ref float fov,ref bool handled){
#if AMHERST_TESTS
            Load13.Hitch131Step(Load13.Hitch131Car,Load13.Hitch131After);
            Load13.Hitch131Step(Load13.Hitch131Walker,Load13.Hitch131After);
            Load13.Hitch131Step(Load13.Hitch131Soles,Load13.Hitch131After);
            Load13.Hitch131Step(Load13.Hitch131View,Load13.Hitch131After);
#endif
            if(!feelReady||walking||view>1||!car||activePerson==null)return;
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
            bool back=Held(Key.Q);
            if(back!=lookingBack){lookingBack=back;CutCamera();}
            float v=Mathf.Abs(speed);
            float turning=0;
            if(camFresh){camHeading=heading;camFresh=false;}
            else if(dt>0)turning=Mathf.Clamp(Angle(camHeading,heading)/dt,-1.6f,1.6f);
            camHeading=heading;
            for(float left=dt;left>0;left-=.01f){
                float s=Mathf.Min(.01f,left);
                surgeRate+=(30*(Mathf.Clamp(swayAccel*.05f,-.24f,.24f)-surge)-9.5f*surgeRate)*s;
                surge+=surgeRate*s;
                lagRate+=(42*(Mathf.Clamp(turning*.11f,-.1f,.1f)-lag)-11*lagRate)*s;
                lag+=lagRate*s;
            }
            float ease=1-Mathf.Exp(-dt*5);
            camLean=Mathf.Lerp(camLean,Mathf.Clamp(swaySide,-8,8),ease);
            // The closed GT has no view aft from the seat: it looks back from behind its canopy.
            bool rearCamera=lookingBack&&cockpit&&!touring;
            if(view==0&&cockpit&&!rearCamera){
                SeatCamera(dt,v,turning,ref eye,ref aim,ref fov);
                handled=true;
            }else if(lookingBack){
                LookBehind(rearCamera?1:view,ref eye,ref aim);
                handled=true;
            }else if(view==0&&chase33==ViewCinema&&Cinema33(dt,ref eye,ref aim,ref fov)){
                handled=true;
            }else if(view==0){
                Vector3 pivot=car.position,forward=car.forward;forward.y=0;forward.Normalize();
                Vector3 side=new Vector3(forward.z,0,-forward.x);
                Vector3 moved=pivot+Turned(eye-pivot,-lag)-forward*surge-side*(camLean*.018f);
                Vector3 target=pivot+Turned(aim-pivot,-lag*.4f);
                if(!town.InBuilding(new Vector2(moved.x,-moved.z))){eye=moved;aim=target;}
                fov+=4.5f*Mathf.SmoothStep(0,1,(v-9)/32)+Mathf.Clamp(swayAccel,0,8)*.16f-(Drive10On?Mathf.Clamp(-swayAccel,0,11)*.22f:0);
                handled=true;
            }
            feelTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-began;
        }
        void LookBehind(int view,ref Vector3 eye,ref Vector3 aim){
            Vector3 pivot=car.position,forward=car.forward;forward.y=0;forward.Normalize();
            if(view==1){
                eye=car.TransformPoint(new Vector3(0,1.36f,-1.55f));
                aim=eye-forward*20+Vector3.down*1.2f;
                return;
            }
            Vector3 from=Turned(eye-pivot,Mathf.PI),at=Turned(aim-pivot,Mathf.PI);
            // Stay this side of any wall that is in front of the car.
            float reach=1;
            while(reach>.45f&&town.InBuilding(new Vector2(pivot.x+from.x*reach,-(pivot.z+from.z*reach))))reach-=.1f;
            eye=pivot+new Vector3(from.x*reach,from.y,from.z*reach);
            eye.y=Mathf.Max(eye.y,data.Height(new Vector2(eye.x,-eye.z))+ChaseFloor33);
            aim=pivot+at;
        }
        void SeatCamera(float dt,float v,float turning,ref Vector3 eye,ref Vector3 aim,ref float fov){
            var head=activePerson.head;
            if(hiddenHead!=head){ShowHead();hiddenHead=head;headScale=head.localScale;}
            Vector3 local=car.InverseTransformPoint(head.position);
            if(seatFresh){headSeat=local;seatTurn=0;seatFresh=false;}
            else headSeat=Vector3.Lerp(headSeat,local,1-Mathf.Exp(-dt*3));
            head.localScale=headScale*.001f;
            // Eyes sit a little above and ahead of the head joint, under the roof lining.
            // The GT's cowl is high and its canopy long, so its driver is seated taller.
            Vector3 eyes=headSeat+PlayerSize*(touring||Taken18?new Vector3(0,.085f,.075f):new Vector3(0,.19f,-.01f));
            if(Taken18)eyes.y+=seatDrop18;      // the view stays as high as it was
            eyes.y=Mathf.Min(eyes.y,Taken18?Eye18:touring?1.085f:1.065f);
            seatTurn=Mathf.Lerp(seatTurn,Mathf.Clamp(turning*.24f,-.16f,.16f),1-Mathf.Exp(-dt*4));
            eyes.x+=Mathf.Clamp(camLean*.004f,-.03f,.03f);
            float yawLook=gaze+seatTurn;
            // Looking back, the driver rises and leans inboard to see past the headrest.
            if(lookingBack){yawLook=Mathf.PI;eyes.x=touring?.02f:.22f;eyes.y+=touring?.12f:.07f;eyes.z-=.12f;}
            var lean=SwayRotation;
            eye=car.TransformPoint(Swayed(eyes,lean));
            float down=Mathf.Clamp((lookingBack?8f:touring?5.5f:9f)-pitch*9,-24,30)*Mathf.Deg2Rad;
            var ahead=new Vector3(Mathf.Sin(yawLook)*Mathf.Cos(down),-Mathf.Sin(down),Mathf.Cos(yawLook)*Mathf.Cos(down));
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
