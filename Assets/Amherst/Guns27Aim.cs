using UnityEngine;
using static Amherst.WorldData;

// The player's pistol: which weapon is in the hand, aiming over the shoulder, firing,
// reloading and what a bullet hits. On foot only.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Guns27Cadence=1f/3,Guns27ReloadTime=1.2f,Guns27Range=90,Guns27AimBlend=6,Guns27AimFov=45,Guns27AimEyeFov=48;
        const float Guns27CamUp=1.68f,Guns27CamSide=.50f,Guns27CamBack=1.75f,Guns27LevelDeg=-3,Guns27PitchDeg=9,Guns27PitchMost=78;
        const float Guns27RushTime=12,Guns27RunTime=8;

        bool guns27Aiming,guns27Clicking;
        int guns27Shots;
        float guns27Reload,guns27AimW,guns27FiredAt=-99,guns27ScareClock;

        internal bool Guns27Owned=>guns27Owned&&Guns27Live;
        internal bool Guns27Out=>Coop29Guest!=null?Coop29Guest.pose.Gun:guns27Out&&Arms29Owns(arms29Held)&&Guns27Live;
        bool Guns27HandsFull=>Hoops21Host.Hoops21Owns||PondAiming||PondThrowTime>=0
            ||Events16Host.Live!=null&&Events16Host.Live.Guns27HandsFull;
        bool Guns27CanHold=>Guns27Live&&Feet13&&!Move10Limp&&(!Move10Busy||Arms29Brief)&&!inspecting&&!aboard14&&!Coop16Riding
            &&!up14&&Valley.Page==0&&!cleanFrame&&street13Outcome==0&&!Pad16.OverMenu
            &&!Skills16InWater&&Valley.OnSurface!=Valley.Ground.Water&&!Guns27HandsFull;

        void Guns27Holster(){
            Gun132Lower();guns27Out=false;guns27Reload=0;
            TalkFirearm22=false;
        }
        // Never draw a dropped weapon automatically.
        void Guns27Give(int rounds,int row81=7){
            int held=arms29Held;
            if(!Arms29Give(row81,rounds))return;
            if(held==0)arms29Held=0;
            Fx76("slide",data.World(player,1),.7f);
            Tell(Pad16.Text($"{Arms29.Rows[row81].name}, {rounds} rounds   /   {{Knife}} to draw"),3);
            if(!Valley.Testing)Save();
        }
        // Keys and buttons as bound. A test that does not ask for them gets none.
        bool Guns27Input(Cmd key,Cmd pad,bool tap){
#if AMHERST_TESTS
            if(Weight134Sight&&key==Cmd.Aim&&!tap)return true;
#endif
            if(!GameOwnsInput||testing&&!guns27Raw)return false;
            return tap?Actions.Tap(key)||Actions.Tap(pad):Actions.Held(key)||Actions.Held(pad);
        }
        // ------------------------------------------------------------ the shot
        struct Guns27Hit {
            public int kind;                 // 0 nothing, 1 person, 2 officer, 3 car, 4 wall or ground, 5 friend, 6 helicopter, 7 dog
            public int part73;
            public int index;public bool head,flatable,built76;
            public Wreck31Car wreck31Car;
            public float distance;public Vector3 point;
        }
        // Before the hands lift, check cover along the same bore as the sight.
        Matrix4x4 ShotPose70{
            get{
                int row=Arms29Gun;
                if(poseRow70==row&&guns27Aiming&&arms29Aimed>=.99f)return arms29Pose;
                var turn=lens.transform.rotation;
                var shoulder=walker.position+(Vector3.up*1.38f+walker.right*.12f)*PlayerSize;
                var grip=shoulder+turn*(row>8?-WeaponGrip81(row).butt77:Vector3.forward*.48f-WeaponGrip81(row).right77)*PlayerSize;
                return Matrix4x4.TRS(grip,turn,Vector3.one*PlayerSize);
            }
        }
        Vector3 Breech70=>ShotPose70.MultiplyPoint3x4(chamber70[Arms29Gun]);
        Vector3 Guns27Muzzle=>ShotPose70.MultiplyPoint3x4(muzzle70[Arms29Gun]);
        // The ground, felt for every 35 cm, and what is built, met exactly.
        // Event cover can pause between samples. A shot needs the first hit now.
        internal bool? TerrainHit50(Vector3 from,Vector3 dir,float range,ref float t,long until){
            while(t<range){
                var p=from+dir*t;var map=new Vector2(p.x,-p.z);
                if(p.y<data.Height(map)+town.WalkLift(map))return true;
                t+=t<Arms29WallStep?.35f:1;
                if(until!=long.MaxValue&&System.Diagnostics.Stopwatch.GetTimestamp()>=until)return null;
            }
            return false;
        }
        Guns27Hit Guns27Walls(Vector3 from,Vector3 dir,float least,float range){
            var hit=new Guns27Hit();
            float t=Mathf.Max(.3f,least);
            if(TerrainHit50(from,dir,range,ref t,long.MaxValue)==true){
                hit=new Guns27Hit{kind=4,distance=t,point=from+dir*(t-.2f)};range=t;
            }
            float built=town.Guns27Built(from,dir,least,range);
            if(built<range)hit=new Guns27Hit{kind=4,built76=true,distance=built,point=from+dir*Mathf.Max(0,built-.05f)};
            return hit;
        }
        // The one sight test, for the player, the officers and the hidden guns alike.
        Guns27Hit Guns27Block(Vector3 from,Vector3 dir,float range,bool cars,bool standing=false){
            var hit=Guns27Walls(from,dir,0,range);
            float best=hit.kind!=0?hit.distance:range;
            if(cars&&Guns27Cars(from,dir,0,range,ref best,ref hit,standing)){hit.distance=best;hit.point=from+dir*best;}
            return hit;
        }
        bool Guns27Sight(Vector3 a,Vector3 b){
            var line=b-a;float length=line.magnitude;
            return length<.1f||Guns27Block(a,line/length,length,true).kind==0;
        }
        Vector3 Guns27Chest(Vector2 map,float size)=>data.World(map,town.WalkLift(map)+1.38f*size);
        static bool Guns27Ball(Vector3 from,Vector3 dir,Vector3 centre,float radius,float least,ref float best){
            var to=centre-from;float along=Vector3.Dot(to,dir);
            float off=to.sqrMagnitude-along*along;
            if(off>radius*radius)return false;
            float t=along-Mathf.Sqrt(radius*radius-off);
            if(t<least||t>=best)return false;
            best=t;return true;
        }
        // An upright post of the given radius from 'foot' to 'top' above it.
        static bool Guns27Post(Vector3 from,Vector3 dir,Vector3 foot,float radius,float top,float least,ref float best){
            float dx=dir.x,dz=dir.z,ox=from.x-foot.x,oz=from.z-foot.z;
            float a=dx*dx+dz*dz;if(a<1e-6f)return false;
            float b=ox*dx+oz*dz,c=ox*ox+oz*oz-radius*radius,q=b*b-a*c;
            if(q<0)return false;
            float t=(-b-Mathf.Sqrt(q))/a;
            float y=from.y+dir.y*t-foot.y;
            if(t<least||t>=best||y<0||y>top)return false;
            best=t;return true;
        }
        static bool Guns27Box(Vector3 from,Vector3 dir,Vector3 foot,Vector2 forward,float length,float width,float least,ref float best,float top=1.45f){
            var f=new Vector3(forward.x,0,-forward.y).normalized;var r=new Vector3(f.z,0,-f.x);
            var o=from-foot;
            float near=0,far=best;
            if(!Guns27Slab(Vector3.Dot(o,r),Vector3.Dot(dir,r),-width*.5f,width*.5f,ref near,ref far))return false;
            if(!Guns27Slab(o.y,dir.y,.1f,top,ref near,ref far))return false;
            if(!Guns27Slab(Vector3.Dot(o,f),Vector3.Dot(dir,f),-length*.5f,length*.5f,ref near,ref far))return false;
            if(near<least||near>=best)return false;
            best=near;return true;
        }
        static bool Guns27Slab(float o,float d,float low,float high,ref float near,ref float far){
            if(Mathf.Abs(d)<1e-6f)return o>=low&&o<=high;
            float a=(low-o)/d,b=(high-o)/d;
            if(a>b){var s=a;a=b;b=s;}
            near=Mathf.Max(near,a);far=Mathf.Min(far,b);
            return near<=far;
        }
        Guns27Hit Guns27Trace(Vector3 from,Vector3 dir,float least,float range){
            var hit=Guns27Walls(from,dir,least,range);
            float best=hit.kind!=0?hit.distance:range;
            if(folkReady)for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||(f.wear&Child22)!=0||Guns27Dead(f)||(f.map-player).sqrMagnitude>range*range)continue;
                if(f.rag!=null){
                    if(Guns27Ball(from,dir,f.rag.doll.hips.position,.45f*f.scale,least,ref best))hit=new Guns27Hit{kind=1,index=i};
                    continue;
                }
                var foot=data.World(f.map,f.lift);float s=f.scale;
                bool head=Guns27Ball(from,dir,foot+Vector3.up*(1.62f*s),.17f*s,least,ref best);
                if(head||Guns27Post(from,dir,foot,.28f*f.wide,1.5f*s,least,ref best))hit=new Guns27Hit{kind=1,index=i,head=head};
            }
            for(int i=0;i<street13Officers.Length;i++){
                var o=street13Officers[i];
                if(o==null||!o.on||o.guns27Dead)continue;
                if(o.rag!=null){
                    if(Guns27Ball(from,dir,o.rag.doll.hips.position,.45f*o.rig.stature,least,ref best))hit=new Guns27Hit{kind=2,index=i};
                    continue;
                }
                var foot=data.World(o.map,town.WalkLift(o.map));
                float s=o.rig.stature;
                bool head=Guns27Ball(from,dir,foot+Vector3.up*(1.64f*s),.17f*s,least,ref best);
                if(head||Guns27Post(from,dir,foot,.28f*s,1.52f*s,least,ref best))hit=new Guns27Hit{kind=2,index=i,head=head};
            }
            TownTrace84(from,dir,least,ref best,ref hit);
            if(coop16On)Coop29TracePlayers(from,dir,least,ref best,ref hit);
            Guns27Cars(from,dir,least,range,ref best,ref hit);
            TraceHeli73(from,dir,least,ref best,ref hit);
            TraceDogs81(from,dir,least,ref best,ref hit);
            if(hit.kind==0)return hit;
            if(best<range)hit.distance=best;
            hit.point=from+dir*hit.distance;
            return hit;
        }

        // Every car a bullet can strike. True: one is nearer than 'best'.
        bool Guns27Cars(Vector3 from,Vector3 dir,float least,float range,ref float best,ref Guns27Hit hit,bool standing=false){
            float reach=(range+6)*(range+6),nearest=best;
            var eye=new Vector2(from.x,-from.z);
            var found=hit;
            bool Car(Vector2 map,Vector2 forward,float length,float width,float y){
                if((map-eye).sqrMagnitude>reach)return false;
                return Guns27Box(from,dir,new Vector3(map.x,y,-map.y),forward,length,width,least,ref nearest);
            }
            Guns27Hit Vehicle(Wreck31Car target,bool flat=false)=>new Guns27Hit{kind=3,flatable=flat,wreck31Car=target};
            if((eye-DealerLot78.Center78).sqrMagnitude<(range+15)*(range+15)&&town.DealerFound78)
                for(int i=0;i<(DealerOpen78?3:2);i++){
                    var display=DisplayTarget78(i);
                    if(Car(display.Map,display.Way,display.length,display.width,display.at.y))found=Vehicle(display);
                }
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                if((!standing||Mathf.Abs(c.speed)<.5f)&&Car(c.lane,c.forward,BodyLength(c),BodyWidth(c),data.Height(c.lane)))found=Vehicle(Wreck31Lane(c));
            }
            foreach(var c in street13Cops)if(c!=null&&c.on&&(!standing||Mathf.Abs(c.speed)<.5f)&&Car(c.map,c.forward,Street13CopLength,Street13CopWidth,c.at.y))found=Vehicle(new Wreck31Car(Wreck31Police(System.Array.IndexOf(street13Cops,c)),c.at,c.turn,Street13PoliceType));
            for(int i=0;i<parkedNear.Count;i++){
                var s=parkedNear[i];
                if(Car(s.map,s.forward,s.length,s.width,s.pose.m13))found=Vehicle(Wreck31Standing(s.pose,s.type),true);
            }
            if(town.lots10!=null)for(int i=0;i<town.lots10Near.Count;i++){
                var lot=town.lots10Near[i];
                if(!lot.gone&&Car(lot.map,lot.forward,lot.length,lot.width,lot.pose.m13))found=Vehicle(Wreck31Standing(lot.pose,lot.type),true);
            }
            wreck31Ray.Clear();
            town.Wreck31Map(wreck31Ray,eye,nearest+6);
            foreach(var target in wreck31Ray)if(Car(target.Map,target.Way,target.length,target.width,target.at.y))found=Vehicle(target,true);
            for(int k=0;missions13!=null&&k<missions13.CastCount;k++){
                var a=missions13Actors[k];
                if(a==null||!a.here||a.kind!=Activities.Stuff.Vehicle||a.model=="bicycle"||k==missions13LoanActor||Coop16Loaned(k))continue;
                var target=new Wreck31Car(Wreck31Job(k),data.World(a.at,a.lift),data.Orientation(a.at,a.facing),a.shape);
                if((!standing||a.speed<.5f)&&Car(a.at,target.Way,target.length,target.width,target.at.y))found=Vehicle(target);
            }
            foreach(var s in crash8Cars)if(s!=null&&s.active&&s.parked&&s.wreck31Key!=0){
                var target=new Wreck31Car(s.wreck31Key,s.body.position,s.body.rotation,s.type);
                if(Car(target.Map,target.Way,target.length,target.width,target.at.y))found=Vehicle(target);
            }
            if(coop16On)for(int i=0;Coop29CarAt(i,out var box);i++){
                if(standing&&Mathf.Abs(box.speed)>=.5f)continue;
                if(box.size.x<1){
                    // A bike stops a low round but owns no car damage record.
                    if(Guns27Box(from,dir,box.at,box.forward,box.size.z,box.size.x,least,ref nearest,box.size.y))
                        found=new Guns27Hit{kind=3};
                    continue;
                }
                if(Car(box.map,box.forward,box.size.z,box.size.x,box.at.y)){
                    long id=box.seat<=-2?Wreck31Phone(-2-box.seat):box.seat<0?Wreck31Park(box.map):box.size.y<1?Wreck31Own(box.seat):Wreck31Peer(box.seat);
                    found=Vehicle(new Wreck31Car(id,box.at,coop29Solids[i].turn){width=box.size.x,length=box.size.z});
                }
            }
            if(!coop16ServerOn&&Coop29Guest==null&&!Summon124Moving&&walking&&Car(parked,Direction(parkedHeading),4.2f,1.95f,data.Height(parked)))found=Vehicle(Wreck31Here(),true);
            // The shared boxes omit the local seat. A guest's ray is checked
            // before stepping into their shoes, while the host may be driving.
            if(coop16On&&!coop16ServerOn&&car&&(coop29Away||!walking&&(!standing||Mathf.Abs(speed)<.5f))&&
                Car(Move10Map(car.position),Move10Map(car.forward),4.2f,1.95f,car.position.y))found=Vehicle(Wreck31Here());
            if(Factions28Stops(from,dir,least,ref nearest,out bool vanHit))
                found=vanHit&&Wreck31Van(out var van)?Vehicle(van):new Guns27Hit{kind=3};          // the gangs' van, bikes and things
            if(nearest>=best)return false;
            best=nearest;hit=found;return true;
        }

        // ------------------------------------------------------------ what a shot does to the street
        void Guns27ShotHeard(){
            if(Coop29OwnCrowd&&Valley.Time>=nextShot76){
                nextShot76=Valley.Time+2;
                TalkDeed22(TalkWord22.shot);
            }
            bool heard=Street13PoliceWithin(player,arms29Heard);
            if(folkReady)for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.rag!=null||Guns27Dead(f)||(f.map-player).sqrMagnitude>arms29Heard*arms29Heard)continue;
                if(Factions28Member(f))continue;
                heard=true;
                if(Guns27Spared(i,f)||guns27Shooter.slot==i||f.state==FolkState.Sitting||Knife20IsFighter(i,f.id))continue;
                Street13Flee(f,f.map-player,player);f.flee=Guns27RunTime;
            }
            for(int i=0;i<traffic.Count;i++)
                if((traffic[i].lane-player).sqrMagnitude<arms29Heard*arms29Heard)traffic[i].guns27Rush=Guns27RushTime;
            // Nobody needs to phone this in.
            if(heard){
                // On the host, Coop29As already selected the shooter's record.
                if(coop16Client)Coop16Raise(player,0,Guns27ShotStars);
                else Guns27Raise(Guns27ShotStars);
            }
        }
        void Guns27Raise(float least){
            if(street13Outcome!=0)return;
            street13Heat=Mathf.Max(street13Heat,least);
            int stars=Mathf.Min(5,Mathf.FloorToInt(street13Heat));
            street13Hidden=0;street13Changed=false;
            if(stars<=street13Stars)return;
            if(street13Stars==0){street13LastSeen=player;street13Searching=false;}
            street13Stars=stars;
            Heat21Set(stars);
        }

        // Cars that heard it put their foot down (TrafficLife.cs).
        void Guns27Rush(Neighbor car,float dt,ref float free){
            if(car.guns27Rush<=0)return;
            car.guns27Rush-=dt;free*=1.6f;
        }
        partial class Neighbor { public float guns27Rush; }

        // ------------------------------------------------------------ the camera
        // After the walking camera has settled (Homecoming.Pose): over the right shoulder, level and still.
        Vector3 eyeShift119;bool eyeSeen119;
        void Guns27Camera(float dt,bool eyes){
            guns27AimW=Mathf.MoveTowards(guns27AimW,Gun132Sight?1:0,Mathf.Max(0,dt)*Guns27AimBlend);
            // Sight from the stock pocket so the butt stays clear of the chest.
            bool own=eyes&&onFootView&&walking;
            var shift=!own||arms29Held<=0?Vector3.zero:arms29Held>8?new Vector3(.15f,0,.095f):Vector3.forward*.16f;
            // Another weapon in the hand: the head moves over, it does not jump.
            eyeShift119=own&&eyeSeen119?Vector3.MoveTowards(eyeShift119,shift,Mathf.Max(0,dt)*.25f):shift;
            eyeSeen119=own;
            if(own)lens.transform.position=SafeEye278(lens.transform.position+Quaternion.Euler(0,yaw*Mathf.Rad2Deg,0)*eyeShift119*PlayerSize);
            if(!walking)return;
            if(guns27AimW<=0){
                if(gun132Climb>0)lens.transform.Rotate(-gun132Climb,0,0);
                return;
            }
            float elevation=Mathf.Clamp(pitch*Guns27PitchDeg+Guns27LevelDeg,-Guns27PitchMost,Guns27PitchMost);
            var turn=Quaternion.Euler(-elevation,yaw*Mathf.Rad2Deg,0);
            float w=Mathf.SmoothStep(0,1,guns27AimW);
            var view=lens.transform;
            var at=view.position;
            ref readonly var gun=ref Arms29.Rows[Arms29Gun];
            bool scoped=Arms29Scoped;
#if AMHERST_TESTS
            scoped&=!arms30NoScope;     // pictures of the body from outside
#endif
            if(scoped){
                // Through the scope: from the eye, and the body out of the way.
                at=anchor278+Vector3.up*(1.6f*PlayerSize)+turn*Vector3.forward*.12f;
                eyes=true;walker.gameObject.SetActive(false);
            }else if(!eyes){
                var shoulder=anchor278+Vector3.up*(Guns27CamUp*PlayerSize)+Quaternion.Euler(0,yaw*Mathf.Rad2Deg,0)*Vector3.right*Guns27CamSide;
                var goal=shoulder;
                for(float back=Guns27CamBack;back>.2f;back-=.2f){
                    goal=shoulder-turn*Vector3.forward*back;
                    if(!town.InBuilding(new Vector2(goal.x,-goal.z)))break;
                }
                goal.y=Mathf.Max(goal.y,data.Height(new Vector2(goal.x,-goal.z))+.4f);
                at=Vector3.Lerp(at,goal,w);
                walker.gameObject.SetActive(true);
            }
            view.SetPositionAndRotation(SafeEye278(at),Quaternion.Slerp(view.rotation,turn,w)*Quaternion.Euler(-gun132Climb,0,0));
            lens.fieldOfView=Mathf.Lerp(lens.fieldOfView,eyes&&(!gun.scope||scoped)?gun.eyeFov:gun.fov,w);
        }
    }
}
