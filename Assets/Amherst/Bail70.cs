using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float BailSpeed70=8f/3.6f;
        bool bailOpen70,bailRoll70;
        float bailSwing70,bailTime70,bailRest70;
        Vector3 bailLaunch70;

        bool BailDriver70()=>!walking&&motoring&&!cruise&&!bus30Taken&&
            (!MissionBus56||street13Other)&&chassis.linearVelocity.sqrMagnitude>BailSpeed70*BailSpeed70;

        string BailHint70(){
            if(TriumphRiding&&triumphBike.Speed>BailSpeed70||Bike29Riding&&Bike29Core.Speed>BailSpeed70)
                return Pad16Hints.Either("{EnterExit} Jump out","{Dismount} Jump out");
            if(BailDriver70()||lake27Riding&&Mathf.Abs(Lake27Speed)>BailSpeed70||
                Coop16Riding&&Mathf.Abs(coop16Guests[coop16Seat].speed)>BailSpeed70)
                return Pad16Hints.Either("{EnterExit} Jump out","{Board} Jump out");
            return null;
        }

        static float BailDamage70(float kmh)=>kmh<=50?20*Mathf.InverseLerp(15,50,kmh):
            Mathf.Lerp(20,Street13MaxHealth,Mathf.InverseLerp(50,130,kmh));

        bool BailFleet70=>street13Other||missions13LoanActor>=0||FleetOwn78;
        Cars18Body BailBody70=>street13Other||missions13LoanActor<0?Body18:Cars18.Body(missions13LoanShape);
        static int BailPanel70(Cars18Body body){
            if(body!=null)for(int i=0;i<body.pieces.Length;i++)if(body.pieces[i].part=="door_fl")return i;
            return -1;
        }

        void BailOpen70(){
            board18Asked=false;
            if(bailOpen70)return;
            bailOpen70=true;bailTime70=bailRest70=0;
            board18Time=-1;board18Door=BailFleet70?BailPanel70(BailBody70):-1;
            doors18Side=BailFleet70?-1:0;
            townAudio?.CarDoor23(car.position,DriverVehicle23(),0,1.25f);
            Burnout20Reset();
            braking=false;throttle=footDrive21=0;pedals=default;
            p1Gas.Clear();p1Turn.Clear();p1Hand.Clear();
        }

        void BailSeat70(CastRig rig){
            // Clear the sill as the opening widens, before the ragdoll takes over.
            float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.055f,.18f,bailTime70));
            float width=BailFleet70?BailBody70?.width??1:1;
            var seat=rig.pelvis.position;
            var edge=car.TransformPoint(new Vector3(-width-.49f,.72f,BailFleet70?BailBody70.Stand.z:0));
            rig.body.RotateAround(seat,car.up,-59*t);
            rig.body.RotateAround(seat,car.forward,23*t);
            rig.body.position+=t*(edge-seat);
        }

        void BailTick70(float dt){
            if(!bailOpen70&&!bailRoll70)return;
            bailTime70+=dt;
            if(bailOpen70){
                bailSwing70=Mathf.SmoothStep(0,1,bailTime70/.18f);
                if(bailTime70<.18f)return;
                bailOpen70=false;
                if(walking||!motoring){bailSwing70=0;return;}
                parked=player;parkedHeading=heading;parkFloor=floor;boltwoodParked=BoltwoodBelow;
                float width=BailFleet70?BailBody70?.width??1:1;
                Vector2 side=Direction(heading+Mathf.PI*.5f)*(width+.55f);
                if(BoltwoodDoorBlocked(player-side)||BridgeBarrier(player-side,.3f)||town.Blocked(player-side,.3f)){
                    bailSwing70=0;Tell("No room at the door");return;
                }
                bailRoll70=true;
                player-=side;Beside18(side);lastPose=player;
                walking=true;hood=cockpit=inspecting=false;
                BailKnock70(chassis.linearVelocity,-1);
            }
            // A loose door rebounds against the check strap before settling.
            float age=bailTime70-.18f;
            bailSwing70=(1-Mathf.SmoothStep(0,1,age/1.1f))*(.84f+.16f*Mathf.Cos(age*12));
        }

        bool BailKnock70(Vector3 velocity,int side){
            onFootView=false;bodyAngle=yaw=heading;speed=pace=runWeight=pitch=gaze=0;
            Street13Hurt(BailDamage70(velocity.magnitude*3.6f)/Street13Tough);
            if(!Move10On||activePerson==null)return false;
            Move10Begin();
            // Leave the seat before sampling bones, even when the driver was hidden.
            walker.SetPositionAndRotation(data.spans.Position(player,floor,0),Quaternion.Euler(0,heading*Mathf.Rad2Deg,0));
            walker.gameObject.SetActive(true);
            var rig=activePerson;
            rig.body.SetParent(walker,false);
            rig.body.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            rig.seat.Apply(0);
            rig.body.rotation=walker.rotation*Quaternion.Euler(0,side*59,-side*23);
            rig.body.position+=walker.position+Vector3.up*.72f-rig.pelvis.position;
            bailLaunch70=velocity+walker.right*(side*2.45f)+Vector3.up*.9f;
            return Move10Knock(bailLaunch70,walker.right*(side*27),rig.head.position,"jump out");
        }

        // Post-physics updates the empty car only. The walker keeps the camera and map position.
        void BailCoast70(Vector2 at,float nose,float along){
            float saved=speed;
            int result=Crash8Judge(at,nose,along);
            speed=saved;
            if(!bailRoll70)return;
            if(result==0){
                parked=at;parkedHeading=nose;
                if(parkFloor==null||!parkFloor.Contains(at))parkFloor=data.spans.Enter(at,Direction(nose));
            }
            bailRest70=chassis.linearVelocity.sqrMagnitude<.16f&&chassis.angularVelocity.sqrMagnitude<.16f?bailRest70+Step:0;
            if(bailRest70>.25f||result==2||chassis.position.y<data.Height(at)-1.2f||town.Tile(at)==null)ParkPhysics();
        }

        void BailPassenger70(Coop16Guest d){
            bool water=coop29OnBoat;
            int side=Coop29SeatNumber(coop16Seat)==1?-1:1;
            Coop16GetOut(true);
            if(water)return;
            bool rolling70=d.bailKind70!=0;
            heading=rolling70?d.bailYaw70:d.yaw;
            var at=rolling70?d.bailMap70:d.map;
            var right=Direction(heading+Mathf.PI*.5f);
            Vector2 spot=at+right*(side*1.7f);
            if(town.Blocked(spot,.3f)){side=-side;spot=at+right*(side*1.7f);}
            player=lastPose=spot;
            floor=data.spans.Enter(player,Direction(heading));
            var turn=rolling70?Quaternion.Euler(0,heading*Mathf.Rad2Deg,0):Quaternion.Euler(d.pitch,heading*Mathf.Rad2Deg,d.roll);
            BailKnock70(turn*Vector3.forward*(rolling70?d.bailSpeed70:d.speed),side);
        }
    }
}
