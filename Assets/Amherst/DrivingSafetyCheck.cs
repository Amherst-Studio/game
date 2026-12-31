#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool safetyInput, safetyHand;
        float safetyGas, safetySteer, safetyBrake;
        float? safetySplitX;

        void SafetySample(){
            p1MenuBrake=safetyBrake;
            p1Gas.Clear();
            p1Turn.Clear();
            p1Hand.Clear();
            p1Gas.Sample(safetyGas,false);
            p1Turn.Sample(safetySteer,false);
            p1Hand.Sample(safetyHand?1:0,false);
        }

        // Town dirt probes (#527), Unity map coordinates. Exercise both ends of each segment.
        static readonly (string name, Vector2 a, Vector2 b)[] safetyRoads={
            ("dirt1415_12_1",new(-3481.1f,-6999.8f),new(-3478.2f,-7016.3f)),
            ("dirt1402_97_1",new(-2587.2f,-8369.8f),new(-2571.3f,-8364.9f)),
            ("dirt144_0_6",new(-4978.933f,8851.783f),new(-4982.6f,8834.2f)),
            ("dirt3571_0_1",new(7448.2f,2751.8f),new(7456.4f,2757.1f)),
            ("dirt264_5_1",new(20744f,5948.1f),new(20726.414f,5942.086f)),
            ("dirt2364_18_2",new(5378.35f,-1654.05f),new(5369.3f,-1646.5f)),
            ("dirt407_77_1",new(568.9f,-7479.2f),new(568.9f,-7483.4f)),
            ("dirt4709_16_1",new(-2252.3f,-8242.5f),new(-2239f,-8246.2f)),
            ("dirt1324_16_1",new(7397.3f,2766.4f),new(7414.45f,2758.3f)),
            ("dirt625_2_1",new(1140.1f,8576.6f),new(1149.6f,8569.1f)),
            ("dirt1484_3_18",new(10561.115f,-7862.426f),new(10559.433f,-7882.033f)),
            ("dirt1435_4_1",new(-1842.4f,-5489.3f),new(-1825.7f,-5500.086f)),
        };

        public void MeasureDrivingSafety()=>StartCoroutine(DrivingSafety());

        IEnumerator DrivingSafety(){
            for(int i=0;i<900&&!ClubRaceAvailable;i++)yield return null;
            if(!ClubRaceAvailable)throw new InvalidOperationException("Missing town");
            var step=new WaitForFixedUpdate();
            var parts=ClubHatchParts.Create(ClubHatchParts.Preset.Daily);
            ClubHatchInstall(parts);
            trafficNone=safetyInput=FleetRacesValid=true;
            Debug.Log($"DRIVING UNITY {Application.unityVersion} step={Step}");
            foreach(var road in safetyRoads){
                foreach(bool back in new[]{false,true}){
                    Vector2 a=back?road.b:road.a,b=back?road.a:road.b,dir=(b-a).normalized;
                    float length=(b-a).magnitude;
                    string id=road.name+(back?"B":"A");
                    safetyGas=0;
                    Place(a,WorldData.Heading(dir));
                    for(int i=0;i<10;i++)yield return null;
                    int wait=0;
                    while(town.Tile(a)==null||town.Tile(b)==null||
                          !town.FabricFloorsReady(WorldData.Cell(a))||!town.FabricFloorsReady(WorldData.Cell(b))){
                        if(++wait>180)throw new TimeoutException(id+" did not load");
                        yield return null;
                    }
                    Solid8Ensure((a+b)*.5f,length*.5f+6);
                    ParkPhysics();
                    ClubFreshStart();
                    int hits=crash8Impacts,rules=crash8RuleHits;
                    speed=0;
                    Engage();
                    safetyGas=1;
                    float progress=0,side=0;
                    int brakes=0,powered=0,dirt=0;
                    bool valid=(player-a).magnitude<.5f;
                    for(int n=0;n<800&&progress<length&&motoring;n++){
                        yield return step;
                        valid&=UsingNativeWheels&&tune18Key==parts.Key&&HandlingProfile==VehicleHandling.Profile.Arcade;
                        progress=Vector2.Dot(player-a,dir);
                        side=Mathf.Max(side,(player-a-dir*progress).magnitude);
                        if(braking)brakes++;
                        for(int i=0;i<4;i++){
                            if(tires[i].motorTorque>0)powered++;
                            if(tires[i].isGrounded&&drive10Wheels[i].surface==Drive10Surface.Gravel)dirt++;
                        }
                        if(side>2||progress< -2)break;
                    }
                    valid&=progress>=length&&side<=2&&brakes==0&&powered>0&&dirt>0&&
                           hits==crash8Impacts&&rules==crash8RuleHits;
                    FleetRacesValid&=valid;
                    Debug.Log(FormattableString.Invariant($"DRIVING HILL {id},{valid},{progress:F2},{length:F2},{side:F2},{brakes},{powered},{dirt},{crash8Impacts-hits},{crash8RuleHits-rules}"));
                    ParkPhysics();
                }
            }
            safetyGas=0;
            yield return SafetyPad();
            safetyInput=trafficNone=false;
            Debug.Log($"DRIVING DONE {FleetRacesValid}");
            FleetRacesDone=true;
        }

        IEnumerator SafetyPad(){
            var pad=new GameObject("Driving safety pad");
            Place(Side15Host.ClubHost.ClubStart(2),0);
            var origin=chassis.position+Vector3.up*120;
            pad.transform.position=origin+Vector3.forward*350-Vector3.up*.5f;
            pad.AddComponent<BoxCollider>().size=new Vector3(580,1,850);
            var models=new[]{ClubHatchParts.Model.ClubHatch,ClubHatchParts.Model.Coupe,
                             ClubHatchParts.Model.Pickup,ClubHatchParts.Model.Van};
            foreach(var model in models){
                var parts=ClubHatchParts.Create(ClubHatchParts.Preset.Daily);
                parts.model=model;
                bool hatch=model==ClubHatchParts.Model.ClubHatch;
                ParkPhysics();
                ClubHatchInstall(parts);
                clubPad=drive10OnPad=true;
                foreach(var mode in new[]{VehicleHandling.Profile.Arcade,VehicleHandling.Profile.Simulation}){
                    if(!hatch&&mode!=VehicleHandling.Profile.Arcade)continue;
                    foreach(int surface in new[]{0,1,2}){
                        if(!hatch&&surface==2)continue;
                        yield return SafetyRun(parts,mode,surface,"brake",origin);
                        if(!hatch||surface==2)continue;
                        yield return SafetyRun(parts,mode,surface,"turn",origin);
                        yield return SafetyRun(parts,mode,surface,"hand",origin);
                    }
                }
                clubPad=drive10OnPad=false;
                drive10Forced=-1;
            }
            Destroy(pad);
        }

        IEnumerator SafetyRun(ClubHatchParts parts,VehicleHandling.Profile mode,int surface,string test,Vector3 origin){
            var step=new WaitForFixedUpdate();
            // Split test starts on asphalt. Put a fixed gravel/asphalt boundary under the car at 60 mph.
            drive10Forced=surface==1?(int)Drive10Surface.Gravel:(int)Drive10Surface.Asphalt;
            ParkPhysics();
            speed=steering=0;
            ClubFreshStart();
            ClubHatchTune(new VehicleHandling{profile=mode});
            safetyGas=safetySteer=0;
            safetyHand=false;
            Engage();
            chassis.position=origin+Vector3.up*.04f;
            chassis.rotation=Quaternion.identity;
            Physics.SyncTransforms();
            for(int i=0;i<90;i++)yield return step;
            int n=0,load=0;
            safetyGas=1;
            while(speed<26.8224f&&n<3000){
                yield return step;
                n++;
                if(drive10Wheels[0].grounded)load++;
            }
            float entry=speed*2.236936f;
            var from=chassis.position;
            float yaw=0,slip=0,peak=0,steer=0,distance=0,peakYaw=0;
            bool ok=entry>=59.99f&&load>=.97f*n;
            int split=0,brakingFrames=0,overlap=0;
            if(test=="brake"){
                if(surface==2)safetySplitX=from.x;
                safetyGas=-1;
                for(int i=0;i<950&&speed>.5f;i++){
                    yield return step;
                    if(braking&&tires[0].brakeTorque>0&&tires[0].motorTorque==0)brakingFrames++;
                    if(drive10Wheels[0].grounded&&drive10Wheels[1].grounded&&
                       drive10Wheels[0].surface!=drive10Wheels[1].surface&&
                       tires[0].forwardFriction.extremumSlip!=tires[1].forwardFriction.extremumSlip)split++;
                    peakYaw=Mathf.Max(peakYaw,Mathf.Abs(ClubYaw));
                    peak=Mathf.Max(peak,Mathf.Abs(Drive10Slide()));
                }
                safetySplitX=null;
                distance=Vector3.Distance(chassis.position,from);
                ok&=Mathf.Abs(speed)<.6f&&brakingFrames>10&&distance>5&&distance<120&&(surface!=2||split>5);
                if(surface==0&&parts.model==ClubHatchParts.Model.ClubHatch){
                    for(int i=0;i<400&&speed> -4;i++)yield return step;
                    ok&=speed<=-4;
                    safetyGas=1;
                    for(int i=0;i<500&&speed<4;i++)yield return step;
                    ok&=speed>=4;
                    // A menu brake at speed must exceed the maximum coast torque and stop without reversing.
                    safetyGas=0;
                    safetyBrake=1;
                    float strongest=0;
                    for(int i=0;i<150;i++){
                        yield return step;
                        if(speed>1&&braking&&tires[0].motorTorque==0)
                            strongest=Mathf.Max(strongest,tires[0].brakeTorque);
                    }
                    ok&=Mathf.Abs(speed)<.5f&&strongest>tune18.Coast[1]*tune18.BrakeShare[0];
                    Debug.Log(FormattableString.Invariant($"DRIVING SERVICE {mode},{strongest:F2},{speed:F2}"));
                    safetyBrake=p1MenuBrake=0;
                }
                safetyGas=0;
            }else{
                safetyGas=0;
                safetySteer=1;
                for(int i=0;i<165;i++){
                    safetyHand=test=="hand"&&i>=32&&i<57;
                    if(i==65)safetySteer=0;
                    yield return step;
                    if(i<30)foreach(var wheel in tires)
                        if(wheel.motorTorque>0&&wheel.brakeTorque>0)overlap++;
                    peak=Mathf.Max(peak,Mathf.Abs(Drive10Slide()));
                    peakYaw=Mathf.Max(peakYaw,Mathf.Abs(ClubYaw));
                    if(i==64){yaw=ClubYaw;slip=Drive10Slide();steer=steerDegrees;}
                }
                ok&=steer>0&&yaw>1&&peakYaw<180&&Mathf.Abs(ClubYaw)<15&&Mathf.Abs(Drive10Slide())<12&&overlap==0;
            }
            ok&=motoring&&UsingNativeWheels&&tune18Key==parts.Key&&HandlingProfile==mode;
            FleetRacesValid&=ok;
            Debug.Log(FormattableString.Invariant($"DRIVING PAD {parts.model},{mode},{surface},{test},{ok},{entry:F2},{n*Step:F2},{distance:F2},{steer:F2},{yaw:F2},{slip:F2},{peak:F2},{peakYaw:F2},{ClubYaw:F2},{Drive10Slide():F2},{split},{brakingFrames},{overlap}"));
            ParkPhysics();
        }
    }
}
#endif
