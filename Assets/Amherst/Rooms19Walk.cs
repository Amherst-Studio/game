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

        internal static bool Rooms19Inside=>Game!=null&&Game.rooms19Room!=null;
        internal bool Rooms19Ready=>ready&&town!=null&&data!=null;
        internal Vector2 Rooms19Player=>player;
        internal float Rooms19Heading{get=>heading;set=>heading=yaw=value;}
        internal bool Rooms19Walking=>walking&&!aboard14&&!Coop16Riding&&!TriumphRiding&&!Move10Limp;
        // Free to use a door: on their own feet, playing, nothing else on the screen.
        internal bool Rooms19Free=>Rooms19Walking&&page==0&&!cleanFrame&&!up14&&!inspecting&&!Over14()&&!typing&&!window16&&!Events16MissionWantsE;
        internal bool Rooms19Tap(Key key)=>Tap(key);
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
        internal Vector3 Rooms19Eye=>lens.transform.position;
        internal Vector3 Rooms19Feet=>walker.position;
        internal Camera Rooms19Lens=>lens;
        internal bool Rooms19FirstPerson=>walking&&!walker.gameObject.activeSelf;

        // The floor in the world: the height of the outer building model's z = 0 (the record town's datum where one stands),
        // plus the floor the room was measured at.
        internal float Rooms19FloorY(Rooms19Room r){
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
            rooms19Room=room;
            player=lastPose=r.Map(r.spawnX,r.spawnY);
            floor=null;
            heading=bodyAngle=yaw=(r.heading+180-r.spawnYaw)*Mathf.Deg2Rad;
            gaze=pitch=speed=pace=runWeight=0;cruise=false;
            rooms19Range=1.7f;move10Live=false;
            lens.nearClipPlane=.05f;
            kitSpray18?.RainOff();
            Street13PoliceClear();
            CutHistory();
            Rooms19Pose(1);
        }
        void Rooms19Shut(){
            rooms19Room=null;
            if(lens)lens.nearClipPlane=.11f;
            walker.gameObject.SetActive(walking);
            CutHistory();
        }
        // Out through the door: on free ground before it, facing the street. From a lift: facing its doors, because they
        // stand in a recess and a camera behind someone facing outward would be squeezed into it.
        internal void Rooms19Out(Vector2 door,float doorHeading,bool lift){
            Rooms19Shut();
            Rooms19AtDoor(door,doorHeading,lift,true);
        }
        internal void Rooms19AtDoor(Vector2 door,float doorHeading,bool lift=false,bool far=false){
            float a=doorHeading*Mathf.Deg2Rad;
            var outward=-new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
            var right=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            var at=door+outward*.8f;
            bool found=false;
            // Open ground first. Someone stepping out (far) may go further to find it: inside the old map's footprint the town
            // camera closes in over their head. Failing that, anywhere one can walk will do.
            for(int pass=0;pass<2&&!found;pass++)
                for(float d=.7f;d<(far&&pass==0?9:4)&&!found;d+=.3f)
                    foreach(float side in new[]{0f,.4f,-.4f,.8f,-.8f,1.2f,-1.2f}){
                        var p=door+outward*d+right*side;
                        if(!Rooms19Clear(p)||pass==0&&town.InBuilding(p))continue;
                        at=p;found=true;break;
                    }
            if(!walking){ParkPhysics();parked=player;parkedHeading=heading;parkFloor=floor;walking=true;}
            player=lastPose=at;floor=null;
            heading=bodyAngle=yaw=doorHeading*Mathf.Deg2Rad+(lift?0:Mathf.PI);
            gaze=pitch=speed=pace=runWeight=0;footDistance=3.12f;move10Live=false;
            CutHistory();
        }
        // Something else moved the player: only the room's own settings are taken back.
        internal void Rooms19Gone()=>Rooms19Shut();
        internal bool Rooms19StillIn(Rooms19Live room){
            if(rooms19Room!=room||!walking)return false;
            var p=room.room.Local(player);
            return Rooms19Room.InRing(room.room.outline,p.x,p.y)||Rooms19Room.ToRing(room.room.outline,p.x,p.y)<.6f;
        }

        // Instead of the street's walking.
        void Rooms19Walk(float dt,float forward,float strafe){
            var room=rooms19Room.room;
            var dir=WorldData.Direction(heading)*forward+WorldData.Direction(heading+Mathf.PI/2)*strafe;
            bool running=Held(Key.LeftShift)||Held(Key.RightShift)||runInput;
            bool moving=false;
            if(dir.sqrMagnitude>.01f&&!(Rooms19Host.Live!=null&&Rooms19Host.Live.Fading)){
                dir.Normalize();bodyAngle+=Angle(bodyAngle,WorldData.Heading(dir))*Mathf.Min(1,dt*17);
                float amount=dt*FootSpeed(running)*.85f;
                // Straight on, else along whatever is in the way.
                for(int i=0;i<7;i++){
                    float turn=i==0?0:(i%2==1?1:-1)*.45f*((i+1)/2),c=Mathf.Cos(turn),s=Mathf.Sin(turn);
                    var next=player+new Vector2(dir.x*c-dir.y*s,dir.x*s+dir.y*c)*(amount*Mathf.Cos(turn));
                    var p=room.Local(next);
                    if(!room.Walkable(p.x,p.y))continue;
                    if(Rooms19Host.Live!=null&&Rooms19Host.Live.Stands(room,p.x,p.y,room.Local(player)))continue;
                    player=next;AdvanceStride(amount,running);moving=true;
                    break;
                }
            }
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
                if(!room.Airy(at.x-ahead.x*t,at.y-ahead.y*t,h))break;
                range=t;
            }
            rooms19Range=range<rooms19Range?range:Mathf.MoveTowards(rooms19Range,range,dt*2.5f);
            bool eyes=onFootView||rooms19Range<.65f;
            walker.gameObject.SetActive(!eyes);
            if(eyes){
                lens.transform.SetPositionAndRotation(live.World(at.x,at.y,1.62f),
                    Quaternion.Euler(3-pitch*12,yaw*Mathf.Rad2Deg,0));
                lens.fieldOfView=70;
                return true;
            }
            float up=Mathf.Clamp(head+.3f*rooms19Range/1.9f+pitch*.28f,.5f,room.height-.2f);
            var eye=live.World(at.x-ahead.x*rooms19Range,at.y-ahead.y*rooms19Range,up);
            var aim=live.World(at.x+ahead.x*1.1f,at.y+ahead.y*1.1f,1.12f);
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
