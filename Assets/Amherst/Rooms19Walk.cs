using UnityEngine;
using UnityEngine.InputSystem;

// The player inside a room: walking on its outline, a near camera that never goes through a wall, and coming and going.
// The one-line calls are in Homecoming.cs (Walk, Pose, ToggleCar), Weather.cs (rain) and Street13Police.cs.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        Rooms19Live rooms19Room;                 // null outside
        float rooms19Range=1.7f;
        internal int Rooms19RainFrame;           // the last frame rain could be drawn (Weather.cs)

        internal static bool Rooms19Inside=>Game!=null&&Game.rooms19Room!=null;
        internal bool Rooms19Ready=>ready&&town!=null&&data!=null;
        internal Vector2 Rooms19Player=>player;
        internal float Rooms19Heading{get=>heading;set=>heading=yaw=value;}
        internal bool Rooms19Walking=>walking&&!aboard14&&!Coop16Riding&&!Lake27Mounted&&!Move10Limp;
        // Free to use a door: on their own feet, playing, nothing else on the screen.
        internal bool Rooms19Free=>Rooms19Walking&&page==0&&!cleanFrame&&!up14&&!inspecting&&!Over14()&&!typing&&!window16&&!Events16MissionWantsE&&missions13Offer<0&&street13Outcome==0;
        // Somebody is speaking to the player, or waiting for an answer.
        internal bool Rooms19Talking=>missions13SaidLeft>0||missions13Offer>=0;
        internal bool Rooms19Clean=>cleanFrame||window16;
        // How far above the bottom edge (of 720) the room's prompt goes, so that it covers nothing else there.
        internal float Rooms19PromptHeight{get{
            var question=missions13!=null&&missions13.State==Activities.State.Running?missions13.Question:null;
            if(question!=null)return 204+question.Options.Length*34;          // above the answers
            if(missions13SaidLeft>0)return 200;                               // above the words
            if(ride14!=null&&!aboard14&&ride14.state==Ride14.Waiting&&Near14(out _))return 184;   // above "F  Get in"
            return 150;
        }}
        internal bool Rooms19Held=>I1Held(Cmd.Interact);
        internal void Rooms19Cast(Key key,bool down){if(down)castTaps.Add(key);else castTaps.Remove(key);}
        internal void Rooms19Hold(Key key,bool down){if(down)castHeld.Add(key);else castHeld.Remove(key);}
        internal void Rooms19Tell(string message)=>Tell(message);
        internal bool Rooms19Resident(Vector2 map)=>town.Tile(map)!=null;
        internal float Rooms19Ground(Vector2 map)=>data.Height(map)+town.WalkLift(map);
        // Where the street's walking would let a person stand.
        internal bool Rooms19Clear(Vector2 map)=>(!town.Blocked(map,.24f)||Rooms19Apron(map))&&!InParkedCar(map);
        // The way up to a room's door where the old map's footprint covers its porch or path (Rooms19.cs).
        bool Rooms19Apron(Vector2 map)=>Rooms19Host.Live!=null&&Rooms19Host.Live.Apron(map);
        internal bool Rooms19Solid(Vector2 map)=>town.Blocked(map,.24f);
        internal void Rooms19Stream(Vector2 map)=>town.Stream(map,true);
        // For a shop's preview in a room: the person is shown, whatever view they walk in.
        internal void Rooms19ShowPerson()=>walker.gameObject.SetActive(true);
        internal Vector3 Rooms19Eye=>lens.transform.position;
        internal Vector3 Rooms19Feet=>walker.position;
        internal Camera Rooms19Lens=>lens;
        internal bool Rooms19FirstPerson=>walking&&!walker.gameObject.activeSelf;

        // The floor in the world: the height of the outer building model's z = 0 (the record town's datum where one stands),
        // plus the floor the room was measured at.
        internal float Rooms19FloorY(Rooms19Room r){
            // The two legacy landmark meshes use world heights for their top treads
            // (jones.mjs and town-hall.mjs), unlike datum-relative survey buildings.
            if(r.doorType=="hinge"&&(r.record=="toa-9631"||r.record=="toa-9484"))return r.floor;
            var door=new Vector2(r.x,r.y);
            var into=r.Map(0,1.5f);
            float ground=data.Height(door)+town.WalkLift(r.Map(0,-.6f));
            float datum=town.Rooms19Datum(into);
            float floor=float.IsNaN(datum)?ground+Mathf.Min(r.floor,.2f):datum+r.floor;
            // Never under the ground the room covers: the terrain would come up through the boards.
            float highest=float.MinValue;
            for(float x=-15;x<=12;x+=1.5f)for(float y=.5f;y<=14;y+=1.5f){
                if(!Rooms19Room.InRing(r.outline,x,y))continue;
                highest=Mathf.Max(highest,data.Height(r.Map(x,y)));
            }
            if(r.lift)return float.IsNaN(datum)?data.Height(door)+r.floor:datum+r.floor;
            return highest>float.MinValue?Mathf.Max(floor,highest+.03f):floor;
        }

        internal void Rooms19In(Rooms19Live room){
            var r=room.room;
            thresholdGround=false;
            rooms19Room=room;
            if(r.lift)Fx76("lift",new Vector3(r.x,room.floorY+1,-r.y));
            else Fx76("shop",new Vector3(r.x,room.floorY+1,-r.y),.7f);
            player=lastPose=r.Map(r.spawnX,r.spawnY);
            floor=null;
            heading=bodyAngle=yaw=(r.heading+180-r.spawnYaw)*Mathf.Deg2Rad;
            gaze=pitch=speed=pace=runWeight=0;cruise=false;
            rooms19Range=1.7f;move10Live=false;
            Move277ClearOrder();
            lens.nearClipPlane=.05f;
            kitSpray18?.RainOff();
            // A host's police may be after a guest: they stay. Otherwise they are gone, and what they saw is remembered,
            // so that a respray in front of them does not lose them.
            if(!(coop16On&&!coop16Client&&Coop16GuestWanted())){
                bool watched=street13Stars>0&&street13Seen;
                Street13PoliceClear();
                street13Seen=watched;
            }
            CutHistory();
            Rooms19Pose(1);
        }
        void Rooms19Shut(){
            thresholdGround=false;
            rooms19Room=null;
            if(lens)lens.nearClipPlane=.11f;
            walker.gameObject.SetActive(walking);
            CutHistory();
        }
        // Out through the door: at most 3 m before it, facing the street.
        internal void Rooms19Out(Vector2 door,float doorHeading){
            if(rooms19Room!=null&&!rooms19Room.room.lift)Fx76("shop",new Vector3(door.x,rooms19Room.floorY+1,-door.y),.55f);
            Rooms19Shut();
            Rooms19AtDoor(door,doorHeading);
        }
        internal void Rooms19AtDoor(Vector2 door,float doorHeading){
            float a=doorHeading*Mathf.Deg2Rad;
            var outward=-new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
            var right=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            var at=door+outward*.8f;
            bool found=false;
            // Room for the camera first (some way from the wall, outside any footprint), then anywhere one can walk.
            // Dick's has a front built out before the wall: farther out, so that the camera is not in its doors.
            bool fronted=(door-Store30.Door).sqrMagnitude<1;
            for(int pass=0;pass<2&&!found;pass++)
                foreach(float d in fronted?new[]{4.6f,4.4f,4.2f,3.2f,2.4f,1.8f,1.5f}:new[]{2.4f,2.7f,2.1f,1.8f,1.5f,1.2f,.9f,.7f}){
                    if(found)break;
                    foreach(float side in new[]{0f,.4f,-.4f,.8f,-.8f,1.2f,-1.2f}){
                        if(d*d+side*side>(fronted?25:9))continue;
                        var p=door+outward*d+right*side;
                        if(!Rooms19Clear(p)||pass==0&&town.InBuilding(p))continue;
                        at=p;found=true;break;
                    }
                }
            if(!walking){ParkPhysics();parked=player;parkedHeading=heading;parkFloor=floor;walking=true;}
            player=lastPose=at;floor=null;
            heading=bodyAngle=yaw=doorHeading*Mathf.Deg2Rad+Mathf.PI;
            gaze=pitch=speed=pace=runWeight=0;footDistance=3.12f;move10Live=false;
            CutHistory();
        }
        // Something else moved the player: only the room's own settings are taken back.
        internal void Rooms19Gone()=>Rooms19Shut();
        internal bool Rooms19StillIn(Rooms19Live room){
            if(rooms19Room!=room||!walking)return false;
            var p=room.room.Local(player);
            if(OnThreshold&&!room.room.lift&&Mathf.Abs(p.x)<room.room.doorWidth*.5f&&Mathf.Abs(p.y)<1)return true;
            return Rooms19Room.InRing(room.room.outline,p.x,p.y)||Rooms19Room.ToRing(room.room.outline,p.x,p.y)<.6f;
        }

        // Instead of the street's walking.
        void Rooms19Walk(float dt,float forward,float strafe){
            var room=rooms19Room.room;
            var dir=WorldData.Direction(heading)*forward+WorldData.Direction(heading+Mathf.PI/2)*strafe;
            bool running=I1Held(Cmd.Run)||I1Held(Cmd.RunAlt)||runInput;
            bool moving=false;
            if(dir.sqrMagnitude>.01f&&!(Rooms19Host.Live!=null&&Rooms19Host.Live.Fading)){
                dir.Normalize();bodyAngle+=Angle(bodyAngle,WorldData.Heading(dir))*Mathf.Min(1,dt*17);
                float speed=ThresholdSpeed(running);
                float amount=dt*speed;
                running=speed>2.4f;
                // With hands on the cart, wait for the wheels to advance instead
                // of repeatedly sliding around the handle to the same side.
                int attempts=ShopCart.Pushing?1:7;
                for(int i=0;i<attempts;i++){
                    float turn=i==0?0:(i%2==1?1:-1)*.45f*((i+1)/2),c=Mathf.Cos(turn),s=Mathf.Sin(turn);
                    var next=player+new Vector2(dir.x*c-dir.y*s,dir.x*s+dir.y*c)*(amount*Mathf.Cos(turn));
                    var p=room.Local(next);
                    if(!room.Walkable(p.x,p.y))continue;
                    if(Rooms19Host.Live!=null&&Rooms19Host.Live.Stands(room,p.x,p.y,room.Local(player)))continue;
                    if(Rooms19Host.Live!=null&&!Rooms19Host.Live.AllowStep(player,next))continue;
                    AdvanceStride((next-player).magnitude,running);player=next;moving=true;
                    break;
                }
            }
            m10RunHeld=moving&&running?m10RunHeld+dt:0;
            pace=Mathf.MoveTowards(pace,moving?1:0,dt*9);
            runWeight=Mathf.MoveTowards(runWeight,moving&&running?1:0,dt*6);
        }

        // Instead of the street's camera. False: not inside after all.
        bool Rooms19Pose(float dt){
            var live=rooms19Room;
            if(!Rooms19StillIn(live))return false;       // the host notices and puts the room away
            var room=live.room;
            var at=room.Local(player);
            var feet=live.World(at.x,at.y);
            if(OnThreshold)feet.y=thresholdY;
            walker.SetPositionAndRotation(feet+Vector3.up*.009f,Quaternion.Euler(0,bodyAngle*Mathf.Rad2Deg,0));
            PosePerson(dt);
            yaw+=Angle(yaw,heading)*(1-Mathf.Exp(-dt*19));
            // In the room's frame: which way the camera looks.
            float rel=yaw-room.heading*Mathf.Deg2Rad;
            var ahead=new Vector2(Mathf.Sin(rel),Mathf.Cos(rel));
            const float head=1.52f;
            float range=0,want=onFootView?0:1.9f;
            for(float t=.1f;t<=want;t+=.05f){
                float h=Mathf.Clamp(head+.3f*t/1.9f+pitch*.28f,.5f,room.height-.2f);
                var sample=at-ahead*t;
                if(!room.Airy(sample.x,sample.y,h)){
                    if(h>room.doorHeight-.1f||room.lift||Rooms19Host.Live==null||
                        !Rooms19Host.Live.OpenSight(player,room.Map(sample.x,sample.y)))break;
                }
                range=t;
            }
            rooms19Range=range<rooms19Range?range:Mathf.MoveTowards(rooms19Range,range,dt*2.5f);
            bool eyes=onFootView||rooms19Range<.65f;
            walker.gameObject.SetActive(!eyes);
            if(eyes){
                lens.transform.SetPositionAndRotation(feet+Vector3.up*1.62f,
                    Quaternion.Euler(3-pitch*12,yaw*Mathf.Rad2Deg,0));
                lens.fieldOfView=70;
                return true;
            }
            float up=Mathf.Clamp(head+.3f*rooms19Range/1.9f+pitch*.28f,.5f,room.height-.2f);
            var eye=live.World(at.x-ahead.x*rooms19Range,at.y-ahead.y*rooms19Range,up);
            var aim=live.World(at.x+ahead.x*1.1f,at.y+ahead.y*1.1f,1.12f);
            if(OnThreshold){eye.y+=thresholdY-live.floorY;aim.y+=thresholdY-live.floorY;}
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
            lens.fieldOfView=66;
            return true;
        }
    }
    public sealed partial class Neighborhood
    {
        // The height the record town's building over this point stands on; NaN where none does.
        internal float Rooms19Datum(Vector2 p){
            if(fabric==null||!fabric.touch.TryGetValue(WorldData.Cell(p),out var list))return float.NaN;
            foreach(int i in list)if(fabric.buildings[i].Holds(p,0))return fabric.buildings[i].Datum(Data);
            return float.NaN;
        }
    }
}
