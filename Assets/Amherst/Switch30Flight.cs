using UnityEngine;
using static Amherst.WorldData;

namespace Amherst {
    public sealed partial class Neighborhood {
        // The ring can lend its far blocks to the destination immediately. Keep
        // the departure cell until the close-up is over, even at high frame rates.
        internal bool Switch30Keep(Vector2Int key)=>host!=null&&host.Switch30Keep(key);
        internal bool Switch30Ground(Vector2 p)=>active.TryGetValue(Cell(p),out var block)&&block.contact!=null;
    }
    public sealed partial class Homecoming {
        internal bool Switch30Keep(Vector2Int key)=>Switch30Flying&&!Switch30Near&&Switch30Clock<1.4f&&
            key==Cell(new Vector2(Switch30From.x,-Switch30From.z));
        const float Switch30Up=1.72f,Switch30DownTime=1.78f;
        bool Switch30Flying,Switch30Near,Switch30Skipped;
        int Switch30Target;
        float Switch30Distance;
        static bool Switch30Glide(float metres,bool visible)=>metres<30&&visible;
        static float Switch30Travel(float metres)=>Mathf.Clamp(.5f+metres/2000,.5f,2.5f);
        float Switch30Clock,Switch30Wait,Switch30Cross,Switch30Wind,Switch30Fov;
        Vector3 Switch30Eye,Switch30From;
        Quaternion Switch30Facing;
        Vector2 Switch30Stream=>Switch30Flying&&!Switch30Near?Switch30Lives[Switch30Target].map:player;
        float Switch30End=>Switch30Near?.7f:Switch30Up+Switch30Cross+Switch30DownTime;
        bool Switch30Park(){
            if(Bike29Riding)Bike29Off(false);
            else if(TriumphRiding)return TriumphDismount();
            else if(lake27Riding)Lake27Out(Lake27Boat.Live,false);
            else if(!walking){
                ToggleCar();
                if(walking&&street13Other)Street13Leave(parked,parkedHeading,parkFloor);
            }
            return walking&&!Lake27Mounted;
        }
        void Switch30Start(int id){
            Switch30Eye=lens.transform.position;Switch30Facing=lens.transform.rotation;Switch30Fov=lens.fieldOfView;
            if(!Switch30Park())return;
            var old=Switch30Lives[traveler];
            Switch30Remember(old);
            if(Swim21Swimming){
                // An anchored boat can be offshore. Keep it there, return on land.
                Swim21Reset();old.map=waterside[1].lane;old.first=true;old.onFoot=true;old.layer=-1;
            }
            Switch30ChooseScene(traveler);
            Switch30ResumeLeft=0;
            Switch30From=data.spans.Position(player,floor,1.35f);
            var next=Switch30Lives[id];
            float range=Switch30Distance=Vector2.Distance(player,next.map);
            Switch30Near=town.Tile(next.map)!=null&&range<30&&Switch30Glide(range,
                Guns27Sight(Switch30From,data.spans.Position(next.map,next.layer>0?data.spans.At(next.map):null,
                    town.WalkLift(next.map)+1.38f*travelers[id].stature)));
            Switch30Clock=Switch30Wait=0;Switch30Skipped=false;
            Switch30Target=id;Switch30Flying=true;
            Switch30Cross=Switch30Travel(range);
            if(Switch30Near)Switch30Arrive();
            else Switch30Weight=1;
        }
        void Switch30Arrive(){
            var s=Switch30Lives[Switch30Target];
            Switch30Prepare(Switch30Target);
            Switch30Previous=traveler;
            Switch30PhoneProp(traveler,false);
            ParkPhysics();ResetSlide();ResetTiming();
            Switch30Stand(s);
            parked=s.car;parkedHeading=s.bearing;parkFloor=s.deck>0?data.spans.At(parked):null;
            boltwoodParked=s.deck==BoltwoodLayer;
            SelectVehicle(s.coupe);enamel=s.paint;Coat();
            Switch30Weight=Switch30Near?0:1;
            ChooseTraveler(Switch30Target);
            if(!Coop16Runs)ResetTraffic();
            Pose(1);
            // Coop16Nearest2 and the host's remote spawn rings keep serving
            // other streets. A full reset here would wipe out their populations.
            ResetHooks(Coop16Runs);Crash8Repair();
            if(Events16Host.Live!=null&&!coop16Client)Events16Host.Live.Events16Clear("left the place");
            if(target>=0)Navigate(target);
            lastActivity=Time.realtimeSinceStartupAsDouble;
        }
        static float Switch30Ease(float start,float end,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));
        static float Switch30Altitude(float t)=>25*Switch30Ease(0,.48f,t)+65*Switch30Ease(.56f,1.01f,t)+230*Switch30Ease(1.09f,1.61f,t);
        bool Switch30Any(){
            foreach(var button in Actions.Buttons)if(button.WasPressedThisFrame())return true;
            return testing&&castTaps.Count!=0;
        }
        void Switch30Advance(float dt){
            if(!Switch30Flying)return;
            if(!Switch30Near&&Switch30Clock>=1&&!Switch30Skipped&&Switch30Any())Switch30Skipped=true;
            float rate=Switch30Skipped?Mathf.Max(1,(Switch30End-1.45f)/.68f):1;
            float t=Switch30Clock+dt*(Switch30Clock<Switch30End-.5f?rate:1);
            if(!Switch30Near&&traveler!=Switch30Target&&t>=Switch30Up){
                if(!town.Switch30Ground(Switch30Stream)&&Switch30Wait<4){
                    Switch30Wait=Mathf.Min(4,Switch30Wait+dt);t=Switch30Up;
                }else Switch30Arrive();
            }
            Switch30Clock=Mathf.Min(t,Switch30End);
        }
        void Switch30Camera(){
            if(!Switch30Flying)return;
            float t=Switch30Clock;
            if(t>=Switch30End){
                Switch30Flying=false;Switch30Wind=0;ReleaseCamera();
                if(!Switch30Near)Switch30Resume(false);
                return;
            }
            // Pose has just produced this frame's actual shoulder (also while walking during a glide).
            Vector3 end=lens.transform.position,eye;
            Quaternion facing=lens.transform.rotation,look;
            float fov=lens.fieldOfView;
            if(Switch30Near){
                float u=Switch30Ease(0,.7f,t);
                eye=Vector3.Lerp(Switch30Eye,end,u);
                look=Quaternion.Slerp(Switch30Facing,facing,u);
                fov=Mathf.Lerp(Switch30Fov,fov,u);
            }else{
                float cross=Switch30Ease(Switch30Up,Switch30Up+Switch30Cross,t);
                bool rising=t<=Switch30Up;
                float left=Switch30End-t;
                float step=Mathf.Min(t,left*Switch30Up/Switch30DownTime);
                float h=Switch30Altitude(step);
                float blend=Switch30Ease(0,.54f,step);
                var to=traveler==Switch30Target?walker.position+Vector3.up*1.35f:Switch30From;
                var focus=Vector3.Lerp(Switch30From,to,cross);
                float yaw=Switch30Facing.eulerAngles.y+22*Switch30Ease(0,Switch30End,t);
                var overhead=Quaternion.Euler(Mathf.Lerp(89,83,Switch30Ease(12,90,h)),yaw,0);
                var high=focus-overhead*Vector3.forward*h;
                eye=Vector3.Lerp(rising?Switch30Eye:end,high,blend);
                look=Quaternion.Slerp(rising?Switch30Facing:facing,overhead,blend);
                fov=Mathf.Lerp(rising?Switch30Fov:fov,60,blend);
                Switch30Wind=Switch30Ease(8,225,h);
            }
            var map=new Vector2(eye.x,-eye.z);
            if(Switch30Near){
                // The shoulders can see each other while the offset eyes straddle a corner.
                var pivot=Vector2.Lerp(new Vector2(Switch30From.x,-Switch30From.z),player,Switch30Ease(0,.7f,t));
                Vector2 delta=map-pivot;
                float length=delta.magnitude;
                if(length>.05f){
                    float free=town.CameraRange(pivot,delta/length,length,true);
                    map=pivot+delta*(Mathf.Clamp(free,0,length)/length);
                    eye.x=map.x;eye.z=-map.y;
                }
            }
            eye.y=Mathf.Max(eye.y,data.Height(map)+.45f);
            // Keep a low glide outside corners even if the shoulder is offset from the sight line.
            if(eye.y<data.Height(map)+25&&town.InBuilding(map)){
                var safe=Switch30Near?Vector3.Lerp(Switch30From,walker.position+Vector3.up*1.5f,Switch30Ease(0,.7f,t)):
                    t<Switch30Up?Switch30From:walker.position+Vector3.up*1.5f;
                eye.x=safe.x;eye.z=safe.z;eye.y=Mathf.Max(safe.y,eye.y);
            }
            HoldCamera(eye,eye+look*Vector3.forward*10,fov);
        }
    }
}
