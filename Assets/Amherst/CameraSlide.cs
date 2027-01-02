using System.Collections.Generic;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // One manual Brain. Ordinary views drive the URP lens. Held shots and the
        // passenger hook take the computed ride pose on the Brain's own transform.
        enum Rig67 { Drive, Walk, Limp, Eyes, Room, Aim, Ride, InspectCar, InspectFoot }
        CinemachineBrain brain67;
        CinemachineMixingCamera roomMix67;
        float roomEyeBlend67;
        const float RoomBack67=.05f;
        Transform subject67,aimTarget67;
        sealed class ViewRig67 {
            internal Rig67 kind;
            internal CinemachineCamera camera;
            internal CinemachineFollow follow;
            internal CinemachineThirdPersonFollow shoulder;
            internal CinemachineOrbitalFollow orbit;
            internal CinemachineRotationComposer composer;
            internal CinemachinePanTilt eyes;
        }
        readonly ViewRig67[] chase67=new ViewRig67[4],walk67=new ViewRig67[4];
        ViewRig67 current67,limp67,room67,roomEyes67,interior67,aim67,ride67,inspectCar67,inspectFoot67;
        int cameraStep67,override67=-1,aimOverride67=-1;
        bool hideNear67,doorSubmitted67;
        float view19Speed,weight67;
        const float ShoulderPivot536=1.28f;
        float stance536;
        ViewRig67 roadside536;
        CinemachineCamera shot536;
        int shotOverride536=-1;
#if AMHERST_TESTS
        int cut536;
#endif

        Transform CameraNode67(string label){
            var node=new GameObject(label).transform;
            node.SetParent(transform,false);
            return node;
        }
        void BuildCamera67(){
            var root=CameraNode67("Gameplay Brain");
            brain67=root.gameObject.AddComponent<CinemachineBrain>();
            brain67.ChannelMask=OutputChannels.Channel01;
            brain67.UpdateMethod=CinemachineBrain.UpdateMethods.ManualUpdate;
            brain67.DefaultBlend=new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut,.32f);
            subject67=CameraNode67("Gameplay target");
            aimTarget67=CameraNode67("Aim target");
            for(int i=0;i<chase67.Length;i++){
                chase67[i]=MakeView67("Drive "+driveViews[i],Rig67.Drive);
                walk67[i]=MakeView67("Walk "+footViews[i],i==3?Rig67.Eyes:Rig67.Walk);
            }
            shot536=CameraNode67("Directed shot").gameObject.AddComponent<CinemachineCamera>();
            shot536.OutputChannel=brain67.ChannelMask;
            shot536.StandbyUpdate=CinemachineVirtualCameraBase.StandbyUpdateMode.Never;
            shot536.Priority=-1;
            roadside536=MakeView67("Roadside",Rig67.Drive,roadside:true);
            limp67=MakeView67("Limp",Rig67.Limp);
            roomMix67=CameraNode67("Room views").gameObject.AddComponent<CinemachineMixingCamera>();
            roomMix67.OutputChannel=brain67.ChannelMask;
            roomMix67.StandbyUpdate=CinemachineVirtualCameraBase.StandbyUpdateMode.Never;
            room67=MakeView67("Room",Rig67.Room,roomMix67.transform);
            roomEyes67=MakeView67("Room eyes",Rig67.Eyes,roomMix67.transform);
            room67.camera.Follow=CameraNode67("Room shoulder pivot");
            room67.shoulder.CameraDistance-=RoomBack67;
            aim67=MakeView67("Aim",Rig67.Aim);
            // Only the Brain's override stack selects these views.
            roomMix67.Priority=-1;
            aim67.camera.Priority=-1;
        }

        // Layer 2 carries camera-only shapes. The streamed SolidWorld proxies
        // use layer 10. The chassis, nose and cabin share Default with terrain.
        const int Ground67=1<<0;
        const int Surfaces67=Ground67|Physics.IgnoreRaycastLayer;
        const int VehicleMask67=Physics.IgnoreRaycastLayer|(1<<Solid8Layer);
        const int Outside67=VehicleMask67|Ground67;

        ViewRig67 MakeView67(string label,Rig67 kind,Transform parent=null,bool roadside=false){
            var node=CameraNode67(label).gameObject;
            if(parent)node.transform.SetParent(parent,false);
            var cam=node.AddComponent<CinemachineCamera>();
            var v=new ViewRig67{kind=kind,camera=cam};
            cam.OutputChannel=brain67.ChannelMask;
            cam.StandbyUpdate=CinemachineVirtualCameraBase.StandbyUpdateMode.Never;
            bool limp=kind==Rig67.Limp;
            // The outgoing shot must keep its hips target while the walking camera takes over.
            cam.Follow=limp?CameraNode67("Limp target"):kind==Rig67.Aim?aimTarget67:subject67;
            if(roadside){
                node.AddComponent<CinemachineHardLookAt>().LookAtOffset=Vector3.up*.75f;
                cam.BlendHint=CinemachineCore.BlendHints.CylindricalPosition;
                Obstacles67(node,VehicleMask67,.75f,false);
                return v;
            }
            bool foot=limp||kind==Rig67.Walk||kind==Rig67.Room||kind==Rig67.InspectFoot;
            bool inspect=kind==Rig67.InspectCar||kind==Rig67.InspectFoot;
            bool fixedView=inspect||kind==Rig67.Eyes||kind==Rig67.Aim;
            var tracking=TrackerSettings.Default;
            tracking.BindingMode=BindingMode.LockToTargetWithWorldUp;
            tracking.PositionDamping=fixedView?Vector3.zero:foot?new Vector3(.06f,.23f,.08f):new Vector3(.09f,.28f,.05f);
            // The capsule crosses each stair nose in one step. Keep the stick response immediate.
            if(kind==Rig67.Eyes)tracking.PositionDamping.y=.46f;
            if(kind==Rig67.Walk)tracking.PositionDamping=new Vector3(0,.46f,0);
            tracking.RotationDamping=Vector3.up*(fixedView?0:foot?.19f:.54f);
            if(kind==Rig67.Drive){
                // Take out short suspension jolts without letting the car outrun the camera.
                tracking.PositionDamping=new Vector3(.16f,.55f,.075f);
                tracking.RotationDamping=Vector3.up*.76f;
            }
            if(kind is Rig67.Room or Rig67.Walk or Rig67.Aim){
                var body=v.shoulder=node.AddComponent<CinemachineThirdPersonFollow>();
                body.CameraSide=1;
                body.VerticalArmLength=0;
                body.CameraDistance=1.9f;
                body.Damping=tracking.PositionDamping;
                body.AvoidObstacles.Enabled=true;
                bool outside=kind==Rig67.Walk;
                body.AvoidObstacles.CollisionFilter=outside?Outside67:Surfaces67;
                // Cinemachine widens the shoulder sweep by 5%. Keep it inside the 20 cm wall gap.
                body.AvoidObstacles.CameraRadius=.16f;
                body.AvoidObstacles.DampingIntoCollision=0;
                body.AvoidObstacles.DampingFromCollision=outside?.64f:.3f;
            }else if(inspect){
                v.orbit=node.AddComponent<CinemachineOrbitalFollow>();
                v.orbit.TrackerSettings=tracking;
                v.orbit.VerticalAxis.Range=new Vector2(-65,75);
            }else{
                v.follow=node.AddComponent<CinemachineFollow>();
                v.follow.TrackerSettings=tracking;
            }
            if(kind==Rig67.Eyes){
                v.eyes=node.AddComponent<CinemachinePanTilt>();
                v.eyes.ReferenceFrame=CinemachinePanTilt.ReferenceFrames.TrackingTarget;
            }
            if(kind==Rig67.Eyes||kind==Rig67.Aim){
                cam.BlendHint=CinemachineCore.BlendHints.IgnoreTarget;
                return v;
            }
            var composer=v.composer=node.AddComponent<CinemachineRotationComposer>();
            composer.Composition.DeadZone.Enabled=!inspect;
            composer.Composition.DeadZone.Size=foot?new Vector2(.025f,.04f):new Vector2(.045f,.06f);
            composer.Damping=inspect?Vector2.zero:foot?new Vector2(.09f,.17f):new Vector2(.22f,.3f);
            if(kind==Rig67.Drive){
                composer.Damping=new Vector2(.34f,.48f);
                composer.Composition.DeadZone.Size=new Vector2(.055f,.085f);
            }
            if(limp)cam.BlendHint=CinemachineCore.BlendHints.CylindricalPosition|CinemachineCore.BlendHints.FreezeWhenBlendingOut;
            if(!v.shoulder)Obstacles67(node,foot?Outside67:VehicleMask67,inspect||limp?0:1.65f,limp);
            return v;
        }

        static void Obstacles67(GameObject node,int mask,float height,bool walk){
            var sight=node.AddComponent<CinemachineDeoccluder>();
            sight.CollideAgainst=mask;
            sight.MinimumDistanceFromTarget=walk?.18f:.4f;
            ref var avoid=ref sight.AvoidObstacles;
            avoid.Enabled=true;
            avoid.UseFollowTarget.Enabled=true;
            avoid.UseFollowTarget.YOffset=height;
            avoid.CameraRadius=.22f;
            avoid.Strategy=walk?CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PreserveCameraHeight:
                CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PullCameraForward;
            avoid.MaximumEffort=4;
            avoid.DampingWhenOccluded=0;
            avoid.Damping=.42f;
            var clearance=node.AddComponent<CinemachineDecollider>();
            clearance.CameraRadius=avoid.CameraRadius;
            clearance.Decollision.Enabled=true;
            clearance.Decollision.ObstacleLayers=mask;
            clearance.Decollision.UseFollowTarget.Enabled=true;
            clearance.Decollision.UseFollowTarget.YOffset=height;
            clearance.Decollision.Damping=.25f;
            // Roofs and soffits are obstacles. Terrain resolution would put the lens above them.
            clearance.TerrainResolution.Enabled=false;
        }

        void ReleaseOverride67(ref int id){
            if(id<0)return;
            brain67.ReleaseCameraOverride(id);
            id=-1;
        }
        void RoomStandby67(CinemachineVirtualCameraBase.StandbyUpdateMode mode){
            roomMix67.StandbyUpdate=room67.camera.StandbyUpdate=roomEyes67.camera.StandbyUpdate=mode;
        }
        void ReleaseInterior67(){
            ReleaseOverride67(ref override67);
            if(interior67!=null)RoomStandby67(CinemachineVirtualCameraBase.StandbyUpdateMode.Never);
            interior67=null;
            weight67=0;
        }
        void SuspendCamera67(){
            ReleaseInterior67();
            ReleaseOverride67(ref aimOverride67);
            current67=null;
            hideNear67=false;
        }
        // Existing placement, switch, passenger and probe entry points signal a hard cut.
        void ResetSlide(){
            floorLift=0;
            SuspendCamera67();
        }

        bool SelectCamera67(ViewRig67 next,Vector3 at,float dt,float bearing){
            var previous=current67?.camera.Follow;
            var delta=previous?at-previous.position:Vector3.zero;
            // A delayed render on a fast straight is not a teleport.
            float warpDistance=next.kind==Rig67.Drive?5f+Mathf.Abs(speed)*Mathf.Clamp(dt,0,.15f):5f;
            bool warp=delta.sqrMagnitude>warpDistance*warpDistance;
            bool recovery=current67==limp67&&(next.kind==Rig67.Walk||next.kind==Rig67.Eyes);
            bool cut=(!recovery&&current67?.kind!=next.kind)||dt>=.5f||warp;
            if(warp)current67.camera.OnTargetObjectWarped(previous,delta);
            next.camera.Follow.SetPositionAndRotation(at,Quaternion.Euler(0,bearing*Mathf.Rad2Deg,0));
            if(cut){
                SuspendCamera67();
                brain67.ResetState();
#if AMHERST_TESTS
                cut536++;
#endif
                CutHistory();
            }
            if(next!=current67){
                next.camera.PreviousStateIsValid=false;
                next.camera.Prioritize();
                current67=next;
            }
            next.camera.Lens=LensSettings.FromCamera(lens);
            doorSubmitted67=false;
            weight67=0; // a door request is valid for one Pose only
            return cut;
        }
        // A directed shot already has timing. Submit its pose without advancing the chase a second time.
        void DirectedShot536(Vector3 eye,Quaternion turn,float fov){
            if(Time.inFixedTimeStep)return;
            if(!brain67)BuildCamera67();
            shot536.transform.SetPositionAndRotation(eye,turn);
            shot536.Lens=LensSettings.FromCamera(lens);
            shot536.Lens.FieldOfView=fov;
            shot536.StandbyUpdate=CinemachineVirtualCameraBase.StandbyUpdateMode.Always;
            shotOverride536=brain67.SetCameraOverride(shotOverride536,2,null,shot536,1,0);
            brain67.ControlledObject=lens.gameObject;
            brain67.ManualUpdate(++cameraStep67,0);
        }
        void ApplyCamera67(float dt){
            // Keep the stack slot for boarding and dialogue blends that sample both views each frame.
            if(shotOverride536>=0&&shot536.StandbyUpdate==CinemachineVirtualCameraBase.StandbyUpdateMode.Always){
                brain67.SetCameraOverride(shotOverride536,2,null,null,0,dt);
                shot536.StandbyUpdate=CinemachineVirtualCameraBase.StandbyUpdateMode.Never;
            }
            if(weight67<=0)ReleaseInterior67();
            else{
                // Reverse in place if clearance changes again during the blend.
                var blend=brain67.DefaultBlend;
                float goal=interior67==roomEyes67?1:0;
                // Move in promptly to clear an obstacle. Ease back more slowly as
                // the opening clears and the lens crosses into exterior light.
                float duration=goal>0?blend.BlendTime:.85f;
                roomEyeBlend67=Mathf.MoveTowards(roomEyeBlend67,goal,Mathf.Max(0,dt)/duration);
                roomMix67.Weight1=blend.BlendCurve.Evaluate(roomEyeBlend67);
                roomMix67.Weight0=1-roomMix67.Weight1;
                override67=brain67.SetCameraOverride(override67,0,null,roomMix67,weight67,dt);
            }
            // The synchronous sweep and placement calls can run several poses per Unity frame.
            brain67.ControlledObject=current67==ride67?null:lens.gameObject;
            brain67.ManualUpdate(++cameraStep67,dt);
        }

        void Roadside536(float dt,float fov){
            if(!brain67)BuildCamera67();
            SelectCamera67(roadside536,car.position,dt,yaw);
            roadside536.camera.transform.position=cinemaAt;
            roadside536.camera.Lens.FieldOfView=fov;
            ApplyCamera67(dt);
        }

        void ChaseCamera67(float dt,bool back,bool feel){
            if(!brain67)BuildCamera67();
            var v=chase67[chase33==ViewCinema?ViewNormal:chase33];
            bool cut=SelectCamera67(v,car.position,dt,back?yaw+Mathf.PI:yaw);
            float speedNow=Mathf.Abs(speed);
            view19Speed=cut?speedNow:view19Speed+Damper.Damp(speedNow-view19Speed,1.8f,dt);
            float lift=ChaseLift33(2.18f+view19Speed*.018f);
            v.follow.FollowOffset=new Vector3(0,Mathf.Max(chase33==ViewLow?.5f:1.3f,lift+pitch),
                -(6.32f+view19Speed*.049f)*ChaseRange33);
            v.composer.TargetOffset=new Vector3(0,ChaseAim33+Mathf.Max(0,-pitch-.9f)*1.64f,4.8f+view19Speed*.095f);
            v.camera.Lens.FieldOfView=48.5f+view19Speed*.25f;
            if(feel)v.camera.Lens.FieldOfView+=4.5f*Mathf.SmoothStep(0,1,(view19Speed-9)/32);
            ApplyCamera67(dt);
        }

        // Mounted views retain their original HoldCamera / ErrandsCamera timing.
        (Vector3 eye,Vector3 aim) RideCamera67(Vector3 centre,float bearing,Vector3 offset,Vector3 focus,float fov,float dt){
            if(!brain67)BuildCamera67();
            ride67??=MakeView67("Ride",Rig67.Ride);
            SelectCamera67(ride67,centre,dt,bearing);
            ride67.follow.FollowOffset=offset;
            ride67.composer.TargetOffset=focus;
            ride67.camera.Lens.FieldOfView=fov;
            ApplyCamera67(dt);
            var pose=brain67.transform;
            return (pose.position,pose.position+pose.forward*8);
        }
        void HoldRide67(Vector3 centre,float bearing,Vector3 offset,Vector3 focus,float fov){
            var pose=RideCamera67(centre,bearing,offset,focus,fov,Time.unscaledDeltaTime);
            HoldCamera(pose.eye,pose.aim,fov);
        }

        void SetEyes67(ViewRig67 v,float height,float fov,float top=float.PositiveInfinity){
            if(shelter28Near&&shelter28Doing==Shelter28Job.Sit)height-=.45f;
            var offset=Vector3.up*Mathf.Min(top,height+stance536);
            if(arms29Held>0)
                offset+=(arms29Held>8?new Vector3(.15f,0,.095f):Vector3.forward*.16f)*PlayerSize;
            v.follow.FollowOffset=offset;
            v.eyes.TiltAxis.Value=3-pitch*12;
            v.camera.Lens.FieldOfView=fov;
        }

        // Rooms19Pose and ThresholdView supply a tracking target with independent yaw,
        // and the ceiling height above the floor. They never tick the Brain.
        private void SetInteriorCamera67(Transform target,float ceilingHeight,bool firstPerson,float weight){
            if(current67==null||current67==ride67||current67==limp67||!walking)return;
            doorSubmitted67=true;
            weight67=target?Mathf.Clamp01(weight):0;
            if(weight67<=0)return;
            if(interior67==null||roomEyes67.camera.Follow!=target){
                RoomStandby67(CinemachineVirtualCameraBase.StandbyUpdateMode.Always);
                roomMix67.PreviousStateIsValid=false;
                roomEyeBlend67=firstPerson?1:0;
            }
            interior67=firstPerson?roomEyes67:room67;
            roomEyes67.camera.Follow=room67.camera.LookAt=target;
            roomEyes67.camera.Lens=room67.camera.Lens=LensSettings.FromCamera(lens);
            float top=Mathf.Max(.2f,ceilingHeight-.2f);
            float head=Mathf.Min(top,1.62f+stance536);
            SetEyes67(roomEyes67,1.62f,70,top);

            // Start the collision sweep at the upper back, inside the body radius.
            // A sill or leaf touching the feet must not fold the arm to ground level.
            room67.camera.Follow.SetPositionAndRotation(target.position+Vector3.up*head-target.forward*RoomBack67,target.rotation);
            room67.camera.Lens.FieldOfView=66;
            room67.shoulder.ShoulderOffset=Vector3.up*(Mathf.Clamp(1.82f+pitch*.28f+stance536,.2f,top)-head);
            room67.composer.TargetOffset=new Vector3(0,Mathf.Min(top,1.12f+stance536),1.1f);

            // Tight requests eyes before the lens reaches the head. Let FinishWalkCamera
            // apply the actual clearance, and let scoped aim keep its own visibility.
            if(firstPerson&&!onFootView&&weight67>.9f&&roomEyeBlend67<1&&!hideNear67)
                walker.gameObject.SetActive(true);
        }
        bool BeginWalkCamera67(float dt,bool eyes){
            bool limp=Move10Limp;
            if(shotCamera||aboard14||Bike29Riding||inspecting||Time.inFixedTimeStep||
                limp&&(m10Doll==null||!Move10Active)){
                // The rider can submit the chase before or after Pose in this frame.
                if(current67!=ride67||onFootView||aboard14&&!chase14)SuspendCamera67();
                return false;
            }
            if(!brain67)BuildCamera67();
            if(limp){
                bool hit=Walk12Striking&&!m10Doll.rising;
                var hips=m10Doll.doll.hips.position;
                float range=3.6f;
                var look=hit?Walk12Frame(out range):hips+Vector3.up*.2f;
                look.y=Mathf.Max(look.y,Rag10Ground(hips)+.5f);
                SelectCamera67(limp67,look,dt,m10CamYaw);
                limp67.follow.FollowOffset=new Vector3(0,hit?.8f:1.15f,-range);
                limp67.camera.Lens.FieldOfView=58;
                return true;
            }
            var v=walk67[eyes?3:stroll33];
            bool cut=SelectCamera67(v,walker.position,dt,yaw);
            // Use the motor's stance, never a bone. A doorway can clear crouch in a single step.
            float level=1.648f*(PlayerSize-1)-(Move277OnFoot?.46f*PlayerSize*Move277Lower:0);
            stance536=cut?level:Mathf.MoveTowards(stance536,level,Mathf.Min(.025f,1.5f*dt));
            if(eyes)SetEyes67(v,1.648f-.009f,62);
            else{
                // Keep the arm independent of acceleration and let Cinemachine retract it at walls.
                v.shoulder.CameraDistance=3.12f*StrollRange33;
                float shoulder=stroll33==ViewClose?.34f:stroll33==ViewFar?.5f:.42f;
                float height=Mathf.Max(1.53f,StrollLift33+pitch);
                v.shoulder.ShoulderOffset=new Vector3(shoulder,height-ShoulderPivot536,0);
                v.composer.TargetOffset=new Vector3(shoulder,StrollAim33-ShoulderPivot536+Mathf.Max(0,-pitch-.9f)*1.64f,2.34f);
                v.camera.Lens.FieldOfView=53-(event81!=null?5*Mathf.Clamp01(elapsed81*4):0);
            }
            return true;
        }
        // Start the shoulder sweep above the floor, even when crouching.
        Vector3 WalkTarget536(bool eyes){
            var feet=walker.position;
            if(Swim21Swimming)feet.y=m10CamY;
            if(!eyes)feet.y+=ShoulderPivot536+stance536;
            return feet;
        }
        void EndWalkCamera67(float dt){
            if(current67==limp67){ApplyCamera67(dt);return;}
            // Room posing can move the walker after the normal view was selected.
            subject67.position=WalkTarget536(current67.eyes);
            AimCamera67(dt);
            ApplyCamera67(dt);
            if(!current67.eyes)FinishWalkCamera();
        }
        void AimCamera67(float dt){
            if(guns27AimW<=0){
                ReleaseOverride67(ref aimOverride67);
                return;
            }
            ref readonly var gun=ref Arms29.Rows[Arms29Gun];
            bool scoped=Arms29Scoped;
#if AMHERST_TESTS
            scoped&=!arms30NoScope;
#endif
            float elevation=Mathf.Clamp(pitch*Guns27PitchDeg+Guns27LevelDeg,-Guns27PitchMost,Guns27PitchMost);
            var view=weight67>0?interior67:current67;
            bool fromEyes=scoped||view.eyes;
            var target=view==room67?view.camera.LookAt:view.camera.Follow;
            var at=target.position+Vector3.up*(Guns27CamUp+(view==room67?stance536:-ShoulderPivot536));
            if(scoped){
                at=walker.position+Vector3.up*(1.6f+stance536)+target.forward*.12f;
                walker.gameObject.SetActive(false);
            }else if(fromEyes)at=target.position+target.rotation*view.follow.FollowOffset;
            aimTarget67.SetPositionAndRotation(at,target.rotation*Quaternion.Euler(-elevation,0,0));
            var body=aim67.shoulder;
            body.ShoulderOffset=fromEyes?Vector3.zero:Vector3.right*Guns27CamSide;
            body.CameraDistance=fromEyes?0:Guns27CamBack;
            body.AvoidObstacles.CollisionFilter=weight67>0?Surfaces67:Outside67;
            var cam=aim67.camera;
            if(aimOverride67<0)cam.PreviousStateIsValid=false;
            cam.Lens=LensSettings.FromCamera(lens);
            cam.Lens.FieldOfView=scoped||fromEyes&&!gun.scope?gun.eyeFov:gun.fov;
            aimOverride67=brain67.SetCameraOverride(aimOverride67,1,null,cam,Mathf.SmoothStep(0,1,guns27AimW),dt);
        }
        // Shared footprint queries remain for dialogue, cutscenes and probes only.
        const float Outlook=9;
        readonly List<WorldData.Footprint> slideWalls=new List<WorldData.Footprint>(64);
        readonly List<Vector3> slidePosts=new List<Vector3>(64);
        void LeafCutOff(){Shader.SetGlobalVector("_AmherstLeafCut",Vector4.zero);}
        bool Screened(Vector2 pivot,Vector2 back,float range){
            var to=back*range;
            float len=Mathf.Max(to.sqrMagnitude,.0001f);
            foreach(var p in slidePosts){
                var at=new Vector2(p.x,p.y)-pivot;
                float t=Mathf.Clamp01(Vector2.Dot(at,to)/len);
                if(t<.12f)continue;
                if((at-to*t).sqrMagnitude<(p.z+.22f)*(p.z+.22f))return true;
            }
            return false;
        }
        // For the sweep test: the lens stands inside a building footprint.
        internal bool LensInWall(){
            town.NearObstacles(player,Outlook+1,slideWalls,slidePosts);
            var at=new Vector2(lens.transform.position.x,-lens.transform.position.z);
            foreach(var h in slideWalls)if(!h.low&&h.Contains(at,0,true))return true;
            return false;
        }
        // Chairs, bins, pumpkins and the like are solid: whoever stands in one is eased out of it.
        readonly List<KerbsideProps.Hit> bumps=new List<KerbsideProps.Hit>(16);
        void PropPush(){
            bumps.Clear();KerbsideProps.Near(player,.3f,bumps);
            foreach(var hit in bumps){
                float reach=hit.radius+.28f;
                var away=player-hit.position;
                float gap=away.magnitude;
                if(gap>=reach)continue;
                var to=hit.position+(gap>.01f?away/gap:-WorldData.Direction(heading))*reach;
                if(!town.Blocked(to,.2f))player=to;
            }
        }
        void FinishWalkCamera(){
            var delta=lens.transform.position-walker.position;
            footDistance=new Vector2(delta.x,delta.z).magnitude;
            // Keep the close interior framing away from the door. At a threshold,
            // let the shoulder camera clear the head before restoring the body.
            bool indoors=rooms19Room!=null&&rooms19Room.room.Local(player).sqrMagnitude>1.9f*1.9f;
            float clearance=indoors?lens.nearClipPlane+.24f*PlayerSize:1.2f;
            float reveal=weight67>0&&!indoors?.4f:.15f;
            hideNear67=(delta-Vector3.up*((1.62f-(Move277OnFoot?.46f*Move277Lower:0))*PlayerSize)).magnitude<clearance+(hideNear67?reveal:0);
            if(hideNear67)walker.gameObject.SetActive(false);
            if(walker.gameObject.activeSelf){
                var chest=walker.position+Vector3.up*1.15f;
                Shader.SetGlobalVector("_AmherstLeafCut",new Vector4(chest.x,chest.y,chest.z,1));
            }
        }
        // For the shot log: what the walking camera settled on.
        internal string SlideReport(){
            var eye=lens.transform.position;
            float gap=walker?Vector3.Distance(eye,walker.position+Vector3.up*(1.62f*PlayerSize)):0;
            town.NearObstacles(player,Outlook+1,slideWalls,slidePosts);
            return System.FormattableString.Invariant(
                $"range {footDistance:F2} headGap {gap:F2} hidden {(hideNear67?1:0)} player {player.x:F1},{player.y:F1} posts {slidePosts.Count} walls {slideWalls.Count}");
        }
    }
    public sealed partial class Neighborhood {
        // Footprints, trunks and posts for special shots and probes.
        internal void NearObstacles(Vector2 p,float reach,List<WorldData.Footprint> walls,List<Vector3> posts){
            walls.Clear();posts.Clear();
            var lo=p-Vector2.one*reach;var hi=p+Vector2.one*reach;
            foreach(var b in active.Values){
                if(b.lower.x>hi.x||b.upper.x<lo.x||b.lower.y>hi.y||b.upper.y<lo.y)continue;
                foreach(var h in b.tile.houses){
                    float c=Mathf.Abs(h.cos),s=Mathf.Abs(h.sin);
                    if(Mathf.Abs(h.center.x-p.x)>c*h.half.x+s*h.half.y+reach||
                       Mathf.Abs(h.center.y-p.y)>s*h.half.x+c*h.half.y+reach)continue;
                    walls.Add(h);
                }
            }
            var cell=WorldData.Cell(p);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var key=cell+new Vector2Int(i,j);
                if(active.TryGetValue(key,out var block))foreach(var tree in block.grove){
                    if(tree.brushRange>0)continue;
                    var m=tree.pose;
                    float dx=m.m03-p.x,dz=-m.m23-p.y;
                    if(dx*dx+dz*dz>reach*reach||m.m11<.35f)continue;
                    posts.Add(new Vector3(m.m03,-m.m23,.24f*Mathf.Max(.4f,Mathf.Sqrt(m.m00*m.m00+m.m20*m.m20))));
                }
                if(clearances.TryGetValue(key,out var lines))foreach(var line in lines){
                    if(line.wire||line.d.sqrMagnitude>0||(line.a-p).sqrMagnitude>reach*reach)continue;
                    posts.Add(new Vector3(line.a.x,line.a.y,.16f));
                }
                // Porch posts and columns are kit pieces, not footprints.
                if(fabric==null||!fabricLive.TryGetValue(key,out var live)||!live.nearShown||live.groups==null)continue;
                foreach(var group in live.groups){
                    var name=fabric.kits[group.kit].name;
                    bool column=name.StartsWith("column_",System.StringComparison.Ordinal);
                    if(!column&&!name.StartsWith("post_",System.StringComparison.Ordinal))continue;
                    foreach(var m in group.poses){
                        float dx=m.m03-p.x,dz=-m.m23-p.y;
                        if(dx*dx+dz*dz<reach*reach)posts.Add(new Vector3(m.m03,-m.m23,column?.24f:.1f));
                    }
                }
            }
        }
    }
}
