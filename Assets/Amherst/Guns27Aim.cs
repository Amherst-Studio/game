using UnityEngine;
using static Amherst.WorldData;

// The player's pistol: which weapon is in the hand, aiming over the shoulder, firing,
// reloading and what a bullet hits. On foot only.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Guns27Cadence=1f/3,Guns27ReloadTime=1.2f,Guns27Range=90,Guns27AimBlend=6,Guns27AimFov=45,Guns27AimEyeFov=48;
        const float Guns27CamUp=1.72f,Guns27CamSide=.55f,Guns27CamBack=1.75f,Guns27LevelDeg=-3,Guns27PitchDeg=9,Guns27PitchMost=35;
        const float Guns27RushTime=12,Guns27RunTime=8;

        bool guns27Owned,guns27Out,guns27Aiming,guns27Clicking;
        int guns27Rounds,guns27Mag,guns27Shots;
        float guns27Cool,guns27Reload,guns27AimW,guns27FiredAt=-99,guns27ClickAt,guns27ScareClock;
        Vector2 guns27ClickPoint;

        internal bool Guns27Owned=>guns27Owned&&Guns27Live;       // with a friend in the game there is none to see
        internal bool Guns27Out=>Coop29Guest!=null?Coop29Guest.pose.Gun:guns27Out&&Guns27Owned;
        bool Guns27HandsFull=>Hoops21Host.Hoops21Owns||PondAiming||PondThrowTime>=0
            ||Events16Host.Live!=null&&Events16Host.Live.Guns27HandsFull;
        bool Guns27CanHold=>Guns27Live&&Feet13&&!Move10Limp&&!Move10Busy&&!inspecting&&!aboard14&&!Coop16Riding
            &&!up14&&Valley.Page==0&&!cleanFrame&&street13Outcome==0&&!Pad16.OverMenu
            &&!Skills16InWater&&Valley.OnSurface!=Valley.Ground.Water&&!Guns27HandsFull;

        void Guns27Holster(){
            guns27Out=guns27Aiming=guns27Clicking=false;guns27Reload=0;
            TalkFirearm22=false;
        }
        void Guns27Give(int rounds){
            guns27Owned=true;
            guns27Rounds=Mathf.Min(Guns27Most,guns27Rounds+rounds);
            if(guns27Mag==0)guns27Mag=Mathf.Min(Guns27Magazine,guns27Rounds);
            Guns27Play(guns27ClickClip,data.World(player,1),.7f);
            Tell(Pad16.Text($"Pistol, {rounds} rounds   /   H to draw"),3);
            if(!Valley.Testing)Save();
        }
        // The knife's key goes round: hands, knife, pistol.
        void Guns27Cycle(){
            int now=Guns27Out?2:Knife20Drawn?1:0;
            bool knife=Knife20CanHold,gun=guns27Owned&&Guns27CanHold;
            int next=now==0?knife?1:gun?2:0:now==1&&gun?2:0;
            if(next==now)return;
            var at=walker?walker.position:data.World(player,1.1f);
            knife20Drawn=next==1;
            guns27Out=next==2;
            if(!guns27Out)Guns27Holster();
            if(next!=0)street13Bat=false;
            Guns27Play(next==2||now==2?guns27ClickClip:knife20ClickClip,at,next==0?.35f:.55f);
        }
        // Keys and buttons as bound. A test that does not ask for them gets none.
        bool Guns27Input(Cmd key,Cmd pad,bool tap){
            if(Switch30Mask||testing&&!guns27Raw||coop16Menu||Over14()||Pad16.On&&Pad16.Host.pad16Wheel)return false;
            return tap?Actions.Tap(key)||Actions.Tap(pad):Actions.Held(key)||Actions.Held(pad);
        }
        void Guns27Weapon(float dt){
            guns27Cool-=dt;
            if(Knife20Pressed()&&!Over14())Guns27Cycle();
            if(Knife20Drawn||!Guns27CanHold)Guns27Holster();
            if(!Guns27Out){guns27Aiming=false;TalkFirearm22=false;return;}
            TalkFirearm22=true;
            guns27Aiming=Guns27Input(Cmd.Aim,Cmd.PadAim,false);
            if(guns27Aiming)bodyAngle=yaw;
            if((guns27ScareClock-=dt)<=0){guns27ScareClock=.25f;Knife20ScareFolk();}
            if(guns27Reload>0){
                guns27Reload-=dt;
                if(guns27Reload<=0){guns27Mag=Mathf.Min(Guns27Magazine,guns27Rounds);Guns27Play(guns27ClickClip,walker.position,.6f);}
                return;
            }
            if(Guns27Input(Cmd.Reload,Cmd.PadReload,true)){Guns27Reloading();return;}
            if(!Guns27Trigger()||guns27Cool>0)return;
            if(guns27Mag<=0){
                guns27Cool=Guns27Cadence;
                if(guns27Rounds>0)Guns27Reloading();else{Guns27Play(guns27ClickClip,walker.position,.4f);Tell("Out of rounds",2);}
                return;
            }
            Guns27Shoot();
        }
        void Guns27Reloading(){
            if(guns27Mag>=Guns27Magazine||guns27Rounds<=guns27Mag)return;
            guns27Reload=Guns27ReloadTime;
            Guns27Play(guns27ClickClip,walker.position,.5f);
        }
        // Held while aiming. From the hip the mouse fires on a click, so that a drag still turns the view.
        bool Guns27Trigger(){
            if(guns27Aiming)return Guns27Input(Cmd.Fire,Cmd.PadFire,false);
            if(Switch30Mask||testing&&!guns27Raw||coop16Menu||Over14())return false;
            if(Actions.Held(Cmd.PadFire))return true;
            if(Actions.Tap(Cmd.Fire)){guns27Clicking=true;guns27ClickAt=Time.unscaledTime;guns27ClickPoint=Actions.Vector(Cmd.Pointer);}
            if(!guns27Clicking||!Actions.Released(Cmd.Fire))return false;
            guns27Clicking=false;
            return Time.unscaledTime-guns27ClickAt<.3f&&(Actions.Vector(Cmd.Pointer)-guns27ClickPoint).sqrMagnitude<14*14;
        }

        // ------------------------------------------------------------ the shot
        struct Guns27Hit {
            public int kind;                 // 0 nothing, 1 person, 2 officer, 3 car, 4 wall or ground
            public int index;public bool head,flatable;
            public float distance;public Vector3 point;
        }
        Vector3 Guns27Muzzle=>walker.position+(Vector3.up*1.38f+walker.forward*.62f)*PlayerSize;
        void Guns27Shoot(){
            guns27Mag--;guns27Rounds--;guns27Shots++;guns27Cool=Guns27Cadence;guns27Clicking=false;
            var muzzle=Guns27Muzzle;
            var from=muzzle;var dir=walker.forward;float least=0;
            if(guns27Aiming){
                from=lens.transform.position;dir=lens.transform.forward;
                least=Mathf.Max(0,Vector3.Dot(walker.position+Vector3.up*(1.4f*PlayerSize)-from,dir));     // nothing behind the shooter
            }
            var hit=Guns27Trace(from,dir,least,Guns27Range);
            // The camera looks past a corner that the gun is still behind.
            if(hit.kind!=0){
                var chest=walker.position+Vector3.up*(1.38f*PlayerSize);var line=hit.point-chest;
                // A person must be open to the gun itself; a wall stops every shot.
                var near=Guns27Block(chest,line.normalized,Mathf.Max(0,line.magnitude-.05f),hit.kind==1||hit.kind==2);
                if(near.kind!=0)hit=near;
            }
            Guns27Flash(muzzle);
            Guns27Play(guns27ShotClip,muzzle,1);
            Guns27ShotHeard();       // first: new stars drop phone calls, and a killing is phoned in
            Factions28Shot(from,dir,hit.kind==0?Guns27Range:hit.distance);
            if(!Switch30Hit(from,dir,least,hit.kind==0?Guns27Range:hit.distance))Guns27Land(hit,dir);
        }
        void Guns27Land(Guns27Hit hit,Vector3 dir){
            var push=new Vector3(dir.x,0,dir.z).normalized*2.5f;
            var map=new Vector2(hit.point.x,-hit.point.z);
            var along=new Vector2(dir.x,-dir.z).normalized;
            float harm=hit.head?Guns27Head:Guns27Body;
            if(hit.kind==1){
                var f=folks[hit.index];
                if(Factions28Bullet(hit.index,hit.head,dir))return;
                if(Guns27Spared(hit.index,f)||Guns27Dead(f))return;
                if(!Guns27Harm(hit.index,harm,true,push)&&f.alive&&f.rag==null&&guns27Shooter.slot!=hit.index){
                    Street13Flee(f,f.map-player,player);f.flee=Guns27RunTime;f.flinch=1;
                }
            }else if(hit.kind==2){
                var o=street13Officers[hit.index];
                TalkDeed22(TalkWord22.punched);
                Guns27HarmOfficer(o,harm,true,push);
            }else if(hit.kind==3){
                if(hit.flatable&&Knife20TryFlatTireAt(map-along*.65f,along,1f))return;
                Knife20EmitPuffs(hit.point,1,3);
                if(hit.flatable)Guns27Mark(hit.point);
            }else if(hit.kind==4)Knife20EmitPuffs(hit.point,2,4);
        }
        // The ground, felt for every 35 cm, and what is built, met exactly.
        Guns27Hit Guns27Walls(Vector3 from,Vector3 dir,float least,float range){
            var hit=new Guns27Hit();
            for(float t=Mathf.Max(.3f,least);t<range;t+=.35f){
                var p=from+dir*t;var map=new Vector2(p.x,-p.z);
                if(p.y<data.Height(map)+town.WalkLift(map)){hit=new Guns27Hit{kind=4,distance=t,point=from+dir*(t-.2f)};range=t;break;}
            }
            float built=town.Guns27Built(from,dir,least,range);
            if(built<range)hit=new Guns27Hit{kind=4,distance=built,point=from+dir*Mathf.Max(0,built-.05f)};
            return hit;
        }
        // The one sight test, for the player, the officers and the hidden guns alike.
        Guns27Hit Guns27Block(Vector3 from,Vector3 dir,float range,bool cars){
            var hit=Guns27Walls(from,dir,0,range);
            float best=hit.kind!=0?hit.distance:range;
            if(cars&&Guns27Cars(from,dir,0,range,ref best,ref hit)){hit.distance=best;hit.point=from+dir*best;}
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
        static bool Guns27Box(Vector3 from,Vector3 dir,Vector3 foot,Vector2 forward,float length,float width,float least,ref float best){
            var f=new Vector3(forward.x,0,-forward.y).normalized;var r=new Vector3(f.z,0,-f.x);
            var o=from-foot;
            float near=0,far=best;
            if(!Guns27Slab(Vector3.Dot(o,r),Vector3.Dot(dir,r),-width*.5f,width*.5f,ref near,ref far))return false;
            if(!Guns27Slab(o.y,dir.y,.1f,1.45f,ref near,ref far))return false;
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
                if(!f.alive||Guns27Dead(f)||(f.map-player).sqrMagnitude>range*range)continue;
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
            Guns27Cars(from,dir,least,range,ref best,ref hit);
            if(hit.kind==0)return hit;
            if(best<range)hit.distance=best;
            hit.point=from+dir*hit.distance;
            return hit;
        }

        // Every car a bullet can strike. True: one is nearer than 'best'.
        bool Guns27Cars(Vector3 from,Vector3 dir,float least,float range,ref float best,ref Guns27Hit hit){
            float reach=(range+6)*(range+6),nearest=best;
            var eye=new Vector2(from.x,-from.z);
            var found=hit;
            bool Car(Vector2 map,Vector2 forward,float length,float width,float y){
                if((map-eye).sqrMagnitude>reach)return false;
                return Guns27Box(from,dir,new Vector3(map.x,y,-map.y),forward,length,width,least,ref nearest);
            }
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                if(Car(c.lane,c.forward,BodyLength(c),BodyWidth(c),data.Height(c.lane)))found=new Guns27Hit{kind=3};
            }
            foreach(var c in street13Cops)if(c!=null&&c.on&&Car(c.map,c.forward,Street13CopLength,Street13CopWidth,c.at.y))found=new Guns27Hit{kind=3};
            for(int i=0;i<parkedNear.Count;i++){
                var s=parkedNear[i];
                if(Car(s.map,s.forward,s.length,s.width,s.pose.m13))found=new Guns27Hit{kind=3,flatable=true};
            }
            if(town.lots10!=null)for(int i=0;i<town.lots10Near.Count;i++){
                var lot=town.lots10Near[i];
                if(!lot.gone&&Car(lot.map,lot.forward,lot.length,lot.width,lot.pose.m13))found=new Guns27Hit{kind=3,flatable=true};
            }
            if(Car(parked,Direction(parkedHeading),4.2f,1.95f,data.Height(parked)))found=new Guns27Hit{kind=3,flatable=true};
            if(Factions28Stops(from,dir,least,ref nearest))found=new Guns27Hit{kind=3};          // the gangs' van, bikes and things
            if(nearest>=best)return false;
            best=nearest;hit=found;return true;
        }

        // ------------------------------------------------------------ what a shot does to the street
        void Guns27ShotHeard(){
            guns27FiredAt=Valley.Time;
            bool heard=Street13PoliceWithin(player,Guns27Heard);
            if(folkReady)for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.rag!=null||Guns27Dead(f)||(f.map-player).sqrMagnitude>Guns27Heard*Guns27Heard)continue;
                if(Factions28Member(f))continue;
                heard=true;
                if(Guns27Spared(i,f)||guns27Shooter.slot==i||f.state==FolkState.Sitting||Knife20IsFighter(i,f.id))continue;
                Street13Flee(f,f.map-player,player);f.flee=Guns27RunTime;
            }
            for(int i=0;i<traffic.Count;i++)
                if((traffic[i].lane-player).sqrMagnitude<Guns27Heard*Guns27Heard)traffic[i].guns27Rush=Guns27RushTime;
            // Nobody needs to phone this in.
            if(heard)Guns27Raise(Guns27ShotStars);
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
        void Guns27Camera(float dt,bool eyes){
            guns27AimW=Mathf.MoveTowards(guns27AimW,guns27Aiming?1:0,Mathf.Max(0,dt)*Guns27AimBlend);
            if(guns27AimW<=0||!walking)return;
            float elevation=Mathf.Clamp(pitch*Guns27PitchDeg+Guns27LevelDeg,-Guns27PitchMost,Guns27PitchMost);
            var turn=Quaternion.Euler(-elevation,yaw*Mathf.Rad2Deg,0);
            float w=Mathf.SmoothStep(0,1,guns27AimW);
            var view=lens.transform;
            var at=view.position;
            if(!eyes){
                var shoulder=walker.position+Vector3.up*(Guns27CamUp*PlayerSize)+Quaternion.Euler(0,yaw*Mathf.Rad2Deg,0)*Vector3.right*Guns27CamSide;
                var goal=shoulder;
                for(float back=Guns27CamBack;back>.2f;back-=.2f){
                    goal=shoulder-turn*Vector3.forward*back;
                    if(!town.InBuilding(new Vector2(goal.x,-goal.z)))break;
                }
                goal.y=Mathf.Max(goal.y,data.Height(new Vector2(goal.x,-goal.z))+.4f);
                at=Vector3.Lerp(at,goal,w);
                walker.gameObject.SetActive(true);
            }
            view.SetPositionAndRotation(at,Quaternion.Slerp(view.rotation,turn,w));
            lens.fieldOfView=Mathf.Lerp(lens.fieldOfView,eyes?Guns27AimEyeFov:Guns27AimFov,w);
        }
    }
}
