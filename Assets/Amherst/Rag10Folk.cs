using System.Diagnostics;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // Townspeople and cars: who is hit and who is only bumped, who sees it coming
    // and gets out of the way, who turns to look, and who gets up again.
    // B sounds the horn.
    public sealed partial class Homecoming
    {
        partial class Folk {
            public Rag10Body rag;
            public float coop29Down;
            public bool hurt,pinned,backing,sprinted,wasJogger;
            public float flinch,bump,fleeWait,flee,gawkWait,gawk,spared;
            public Vector2 bumpWay,fleeWay,gawkAt;
            public void Rag10Fresh(){
                gfx15Frame=-9;
                hit132?.Clear();hit132Fall=hit132Packet=0;hit132Until=0;
                impact80=0;coop29Down=0;rag=null;hurt=pinned=backing=sprinted=false;
                flinch=bump=fleeWait=flee=gawkWait=gawk=spared=0;
                faction28=0;
                guns27HurtId=guns27DeadId=0;guns27Hurt=0;
                street13LootId=-1;
                Life21Fresh();
            }
        }
        const float Rag10HitSpeed=Move10HitSpeed,Rag10Hard=12f;
        float rag10Notice,rag10HornWait,rag10Hurry=1;
        bool rag10Calm;                  // probe: nobody gets out of the way
        int rag10Fled,rag10Watched,rag10Thumps;
        float rag10LastHit;
        long rag10Ticks,rag10FrameTicks,rag10Worst;int rag10Frames;
        static readonly float Rag10Ms=1000f/Stopwatch.Frequency;

        // ---------------------------------------------------------- each step
        void Rag10PreStep(){
            if(!Rag10On)return;
            long began=Stopwatch.GetTimestamp();
            Rag10Detect();
            if(motoring&&live80&&Valley.Time<until80){
                glassFrom80=chassis.position;glassTurn80=chassis.rotation;
                Rag10Keep();
            }
            // Both player and pedestrian dolls have been activated by now.
            for(int k=0;k<Rag10Live;k++){
                var r=rag10[k];
                if(!r.used||!r.loose)continue;
                var d=r.doll;
                if(r.hit132Impulse!=default){
                    var part=d.body[r.hit132Bone];
                    part.AddForceAtPosition(r.hit132Impulse,r.hit132Point,ForceMode.Impulse);
                    r.hit132Impulse=default;
                }
                if(d.body[0].interpolation==RigidbodyInterpolation.Interpolate)continue;
                for(int i=0;i<d.count;i++)d.body[i].interpolation=RigidbodyInterpolation.Interpolate;
            }
            rag10FrameTicks+=Stopwatch.GetTimestamp()-began;
        }
        void Rag10PostStep(){
            if(!Rag10On)return;
            long began=Stopwatch.GetTimestamp();
            Rag10Settle(Step);
#if AMHERST_TESTS
            if(glassVictim98!=null)MeasureGlass98();
#endif
            if(live80&&motoring&&Valley.Time<until80)GlassContact80();
            rag10FrameTicks+=Stopwatch.GetTimestamp()-began;
            if(rag10Probing)Rag10Measure();
        }
        // True for contacts with a person: they thump, they do not crumple the car.
        bool Rag10Contact(Collision hit,bool enter){
            var other=hit.collider;
            if(other==null||other.gameObject.layer!=Rag10Layer)return false;
            if(!enter)return true;
            var holder=other.transform.parent;
            for(int i=0;i<Rag10Live;i++){
                var r=rag10[i];
                if(r==null||!r.used||r.thumped||r.doll==null||r.doll.holder.transform!=holder)continue;
                r.thumped=true;
                float v=hit.relativeVelocity.magnitude;
                if(v>1.5f)Rag10Thump(hit.GetContact(0).point,v);
            }
            return true;
        }
        void Rag10Thump(Vector3 point,float v){
            rag10Thumps++;
            if(!On(Valley.Sys.Audio))return;
            Fx76("fist",point,Mathf.Clamp(v*.1f,.35f,1));
        }
        void FallSound76(Vector3 at,float speed76){
            var map=Move10Map(at);
            var ground=FrontDeck(map)>.02f||Neighborhood.AtFootbridge(map)?Valley.Ground.Wood:GroundKind(map);
            string key=ground switch{
                Valley.Ground.Water=>"water",
                Valley.Ground.Wood=>"fall_wood",
                Valley.Ground.Grass or Valley.Ground.Forest or Valley.Ground.Dirt or Valley.Ground.Sand=>"fall_grass",
                _=>town!=null&&town.InBuilding(map)?"fall_wood":"fall_asphalt"
            };
            Fx76(key,at,Mathf.Clamp(speed76*.18f,.25f,1));
        }

        // ---------------------------------------------------------- who is struck
        void Rag10Detect(){
            if(chassis!=null&&chassis.gameObject.activeSelf&&!chassis.isKinematic)
                Rag10Sweep(chassis,new Vector3(0,0,.075f),1f,2.06f);
            for(int i=0;i<Crash8Slots;i++){
                var s=crash8Cars[i];
                if(s==null||!s.active||s.body.linearVelocity.sqrMagnitude<.6f)continue;
                Rag10Sweep(s.body,s.box.center,s.box.size.x*.5f,s.box.size.z*.5f);
            }
            if(!Coop29OwnCrowd)return;
            // A body flying through the crowd takes others with it.
            for(int k=0;k<Rag10Live;k++){
                var r=rag10[k];
                if(!r.used||!r.loose||r.age<.05f||r.folk==null)continue;
                var v=r.doll.body[1].linearVelocity;
                if(v.x*v.x+v.z*v.z<12)continue;
                var p=r.doll.now[1];
                for(int i=0;i<folks.Length;i++){
                    var f=folks[i];
                    if(!f.alive||f.rag!=null||f.spared>Valley.Time)continue;
                    float dx=p.x-f.map.x,dz=p.z+f.map.y;
                    if(dx*dx+dz*dz<.42f*.42f&&Mathf.Abs(p.y-data.Height(f.map)-f.lift-.9f)<1.1f)Rag10Hit(i,v*.3f,v.magnitude*.6f);
                }
            }
        }
        void Rag10Sweep(Rigidbody car,Vector3 middle,float halfWidth,float halfLength){
            var at=car.position;var turn=car.rotation;var back=Quaternion.Inverse(turn);
            var velocity=car.linearVelocity;
            float quick=velocity.magnitude;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||(f.wear&Child22)!=0||f.coop29Down>0)continue;
                float dx=f.map.x-at.x,dz=-f.map.y-at.z;
                if(dx*dx+dz*dz>36)continue;
                float ground=data.Height(f.map)+f.lift;
                if(Mathf.Abs(at.y-ground)>1.7f)continue;
                var rel=back*new Vector3(dx,ground+.8f-at.y,dz)-middle;
                var near=car.GetPointVelocity(new Vector3(f.map.x,ground+.6f,-f.map.y));
                var closing=back*(near-new Vector3(f.vel.x,0,-f.vel.y));
                // Three steps ahead, so the bodies are there before the panel is.
                var soon=rel-closing*(Step*3);
                float overX=Mathf.Abs(rel.x)-halfWidth-.27f,overZ=Mathf.Abs(rel.z)-halfLength-.27f;
                float soonX=Mathf.Abs(soon.x)-halfWidth-.27f,soonZ=Mathf.Abs(soon.z)-halfLength-.27f;
                bool inside=overX<0&&overZ<0;
                if(!inside&&!(soonX<0&&soonZ<0)){
                    if(f.rag!=null&&!f.rag.loose&&overX<.8f&&overZ<.8f&&quick>1)Rag10Wake(f.rag);
                    continue;
                }
                if(f.rag!=null&&!f.rag.rising){if(quick>.6f)Rag10Wake(f.rag);continue;}
                // The face they are nearest decides which way is out.
                var out_=overX>overZ?new Vector3(rel.x<0?-1:1,0,0):new Vector3(0,0,rel.z<0?-1:1);
                float speedIn=Vector3.Dot(closing,out_);
                var outward=turn*out_;
                if(!Coop29OwnCrowd&&!Factions28Member(f)){
                    if(car==chassis&&speedIn>.15f&&f.spared<=Valley.Time&&
                        Coop29ReportFolk(f,4,Move10Map(outward),speedIn))f.spared=Valley.Time+.24f;
                    continue;
                }
                if(f.rag!=null){
                    // Getting up, and struck again.
                    if(speedIn<=Rag10HitSpeed)continue;
                    Rag10End(f.rag);f.rag=null;
                }
                if(speedIn>Rag10HitSpeed&&f.spared<=Valley.Time){
                    // A member's harm is counted by Factions28, which may put them down itself.
                    if(f.faction28!=0){Factions28Car(i,car,speedIn);
                        if(!f.alive||f.rag!=null){if(f.alive)FolkHit80(f,speedIn,near,car==chassis,at.y+middle.y-ground>1.1f);continue;}}
                    if(Rag10Hit(i,outward*Mathf.Min(2.6f,speedIn*.38f),speedIn)){
                        FolkHit80(f,speedIn,near,car==chassis,at.y+middle.y-ground>1.1f);
                        if(f.faction28==0||speedIn>21&&car!=chassis)Guns27RunDown(i,car,speedIn);
                        continue;
                    }
                }
                // Too slow, or nobody left to fall: still out of the car's way.
                if(speedIn>.15f||inside&&quick>.15f){
                    if(Factions28Member(f)&&Factions28Bump(i,car,turn*out_,speedIn))continue;
                    Rag10Bump(f,outward,speedIn);
                }
            }
        }
        // Too slow to knock anyone down: they stagger out of the way.
        void Rag10Bump(Folk f,Vector3 out_,float speedIn){
            if((f.wear&Child22)!=0||f.rag!=null||f.coop29Down>0||Guns27Dead(f))return;
            if(f.hit132!=null&&f.hit132.Balancing)return;
            if(f.state!=FolkState.Sitting){
                if(Hit132Begin(f,null,out_,Mathf.Clamp(speedIn+.7f,1.2f,3.4f),.67f)!=null){
                    rag10Bumps++;Rag10Free(f);return;
                }
            }
            // Even with all six catches busy, clear the panel.
            var way=Move10Map(out_).normalized;
            var next=f.map+way*Mathf.Max(.4f,speedIn)*Step;
            if(!town.InBuilding(next))f.map=next;
        }
        static void Rag10Free(Folk f){
            f.state=FolkState.Walking;f.partner=-1;f.lead=-1;f.act=Doing.None;f.think=.5f;
        }
        // A full rig for someone who has none yet.
        bool Rag10GiveRig(int index){
            var f=folks[index];
            if(f.near>=0)return true;
            int pick=-1;
            for(int s=f.rig*folkRigsPerPerson;s<(f.rig+1)*folkRigsPerPerson;s++){
                if(coop16ServerOn&&folkPool[s]==null)continue;
                int user=folkPoolUser[s];
                if(user<0){pick=s;break;}
                if(folks[user].rag==null)pick=s;
            }
            if(pick<0)return false;
            if(folkPoolUser[pick]>=0)FolkRelease(pick);
            FolkGiveRig(pick,index);
            Folk9Near(f,data.World(f.map,f.lift+.004f),0);
            return true;
        }
        bool Rag10Hit(int index,Vector3 push,float speedIn){
            var f=folks[index];
            // Secondary impacts and server falls bypass the vehicle sweep.
            if((f.wear&Child22)!=0||f.coop29Down>0)return false;
            f.impact80=0;f.hit132Fall=Hit132FallCode(push);
            bool available=!coop16ServerOn||Rag10On;
#if AMHERST_TESTS
            if(coop16ServerOn&&coop29TestMissingRig)available=false;
#endif
            var r=available?Rag10Free():null;
            bool readyForHit=r!=null&&folkPool!=null&&Rag10GiveRig(index);
            var rig=readyForHit?folkPool[f.near]:null;
            var d=rig!=null?Rag10DollFor(rig):null;
            if(d==null){
                if(coop16ServerOn){
                    // No usable rig or free doll. Keep the same id and place in message 6.
                    if(f.near>=0)FolkRelease(f.near);
                    f.hit132?.Clear();f.coop29Down=6;f.vel=default;f.pace=0;f.hurt=false;Rag10Free(f);
                    f.bump=f.flee=f.gawk=f.flinch=0;
                    Rag10Alarm(index,f.map,speedIn);
                    return true;
                }
                if(!readyForHit){rag10Refused++;f.spared=Valley.Time+1;}
                return false;
            }
            r.folk=f;r.folkId=f.id;r.hitSpeed=speedIn;r.hard=speedIn>=Rag10Hard;
            r.skeleton=folk9States[f.near].body;
            Rag10Free(f);
            f.bump=f.flee=f.gawk=f.flinch=0;f.hurt=false;
            var walk=new Vector3(f.vel.x,0,-f.vel.y);
            Rag10Activate(r,d,folk9Female[f.rig],Vector3.ClampMagnitude(walk,5)+push,rig.WorldSize,f.hit132);
            Hit132Release(r,f.hit132,push);
            f.hit132?.Clear();
            f.rag=r;f.vel=default;f.pace=0;
            rag10Hits++;rag10LastHit=Valley.Time;
            Wilhelm20Hit(f.map,f.lift,push,speedIn);
            Rag10Alarm(index,f.map,speedIn);
            if(f.faction28!=0)Factions28Fell(index);
            return true;
        }
        // Those nearby turn to look, step back, or run.
        void Rag10Alarm(int victim,Vector2 at,float speedIn){
            if(life21Quiet)return;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(i==victim||f.life21!=0||!f.alive||(f.wear&Child22)!=0||f.rag!=null||f.state==FolkState.Sitting||f.flee>0||f.gawk>0)continue;
                float d=(f.map-at).magnitude;
                if(d>(speedIn>Rag10Hard?22:15))continue;
                float roll=Valley.Hash01(f.id,61);
                bool fear80=speedIn>=11&&gore80!=2&&(folks[victim].wear&Child22)==0;
                if(fear80&&d<12&&roll<.3f&&!Valley.Headless)React76(i,Fear76);
                if(fear80?roll<.82f:roll<.2f&&d<10){
                    var away=(f.map-at).sqrMagnitude>.01f?(f.map-at).normalized:Direction(f.heading);
                    f.fleeWay=away;f.fleeWait=.2f+Valley.Hash01(f.id,62)*.6f;f.flee=1.8f+2*roll*4;f.gawkAt=at;
                }else{
                    f.gawkAt=at;f.gawkWait=.25f+Valley.Hash01(f.id,63)*.9f;f.gawk=4+5*Valley.Hash01(f.id,64);
                    f.backing=d<4.5f;
                }
                Rag10Free(f);
                rag10Watched++;
            }
        }
        // ---------------------------------------------------------- seeing it coming
        void Rag10Threat(Vector2 from,Vector2 dir,float quick,float within,float wide){
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||(f.wear&Child22)!=0||f.rag!=null||f.pinned||f.state==FolkState.Sitting||f.flee>0)continue;
                var rel=f.map-from;
                float along=Vector2.Dot(rel,dir);
                if(along<.5f||along>within)continue;
                float across=rel.x*-dir.y+rel.y*dir.x;
                if(Mathf.Abs(across)>wide)continue;
                bool behind=Vector2.Dot(Direction(f.heading),dir)>.5f;
                var side=new Vector2(-dir.y,dir.x)*(across>=0?1:-1);
                // The nearer way out, unless a wall is there.
                if(town.InBuilding(f.map+side*2))side=-side;
                f.fleeWay=(side+dir*.25f).normalized;
                f.fleeWait=.22f+Valley.Hash01(f.id,66)*.35f+(behind?.3f:0);
                f.flee=.75f+Valley.Hash01(f.id,67)*.5f;
                f.gawkAt=from+dir*(along+8);
                Rag10Free(f);
                rag10Fled++;
            }
        }
        void Rag10Horn(){
            var dir=Direction(heading);
            if(speed<-.5f)dir=-dir;
            Rag10Threat(player,dir,Mathf.Abs(speed),26,3.6f);
            if(Life21On)Life21Noise(player,Life21Sound.Horn);
            townAudio?.OwnHorn();
        }
        // ---------------------------------------------------------- each frame
        partial void Rag10Tick(float dt){
            if(!Rag10On)return;
            long began=Stopwatch.GetTimestamp();
            rag10HornWait-=dt;
            if(!walking&&!inspecting&&rag10HornWait<=0&&Tap(UnityEngine.InputSystem.Key.E)){rag10HornWait=.35f;Rag10Horn();}
            rag10Notice-=dt;
            if(rag10Notice<=0&&!rag10Calm){
                rag10Notice=.1f;
                if(motoring){
                    var v=chassis.linearVelocity;
                    var way=new Vector2(v.x,-v.z);float quick=way.magnitude;
                    if(quick>4.5f)Rag10Threat(bailRoll70?parked:player,way/quick,quick,quick*1.6f+3,1.65f);
                }
                for(int i=0;i<Crash8Slots;i++){
                    var s=crash8Cars[i];
                    if(s==null||!s.active)continue;
                    var v=s.body.linearVelocity;
                    var way=new Vector2(v.x,-v.z);float quick=way.magnitude;
                    if(quick>4.5f)Rag10Threat(new Vector2(s.body.position.x,-s.body.position.z),way/quick,quick,quick*1.4f+3,1.6f);
                }
            }
            Rag10Life(dt);
            rag10FrameTicks+=Stopwatch.GetTimestamp()-began;
        }
        void Rag10Life(float dt){
            for(int i=0;i<Rag10Live;i++){
                var r=rag10[i];
                if(!r.used)continue;
                var f=r.folk;
                if(f==null){if(r.frozen)r.down+=dt;continue;}
                if(!f.alive||f.id!=r.folkId){Rag10End(r);continue;}
                if(!Coop29OwnCrowd&&f.faction28==0){
                    // A mirror waits for the authoritative recovery instead of
                    // its own ragdoll clock (including a server's timed fall).
                    int slot=System.Array.IndexOf(folks,f);
                    if(slot>=0&&coop16Folk[slot].on&&coop16Folk[slot].id==(f.id&65535)){
                        var snapshot=coop16Folk[slot];
                        if(snapshot.dead||(snapshot.flags&2)!=0)continue;
                        if(r.frozen&&!r.rising)Rag10Rise(r);
                        continue;
                    }
                }
                if(Guns27Dead(f)){if(Guns27BodyGone(f.guns27DiedAt,r.doll.hips.position))Rag10Drop(r);continue;}
                if(r.loose||r.rising)continue;
                if(!r.frozen)continue;
                if(f.faction28!=0){if(Factions28MayRise(f))Rag10Rise(r);continue;}   // the roster decides, and no removal by distance
                r.down+=dt;
                var spot=r.doll.now[0];
                var map=new Vector2(spot.x,-spot.z);
                float far=(map-Coop29Nearest(map)).magnitude;
                bool seen=far<200&&Valley.Visible(spot,1.2f);
                if(r.hard?far>60/rag10Hurry&&!seen||r.down>45/rag10Hurry&&!seen||r.down>90/rag10Hurry||far>110:far>110){
                    rag10Cleared++;Rag10Drop(r);continue;
                }
                if(!r.hard&&r.down>2.5f+3*Valley.Hash01(f.id,71)){
                    var car=chassis!=null&&chassis.gameObject.activeSelf?chassis.position:spot+Vector3.right*99;
                    if((car-spot).sqrMagnitude>3.2f*3.2f||Mathf.Abs(speed)<.3f)Rag10Rise(r);
                }
            }
        }
        void Rag10Drop(Rag10Body r){
            var f=r.folk;
            if(f==null){Rag10End(r);return;}
            for(int i=0;i<folks.Length;i++)if(folks[i]==f&&f.alive){FolkRemove(i);return;}
            Rag10End(r);
        }
        // Posing in place of the walk, for someone who is down or getting up.
        // Keep the settled pose for getting up. While loose, draw the
        // interpolated transforms without changing the joint solver's samples.
        void P1DrawDoll(Rag10Body r){
            if(!r.loose){Rag10Pose(r);return;}
            var d=r.doll;
            var hips=d.body[0].transform.position;
            d.root.position=new Vector3(hips.x,Mathf.Min(hips.y-.1f,Rag10Ground(hips)),hips.z);
            for(int k=0;k<d.count;k++){
                int i=d.order[k];
                d.bone[i].rotation=d.body[i].transform.rotation*d.rest[i];
                if(i==0)d.hips.position=hips;
            }
        }
        void Rag10Down(Folk f,float dt){
            var r=f.rag;
            if(!r.rising){P1DrawDoll(r);return;}
            Coop29Rise(f,r,dt);
        }
        void Coop29Rise(Folk f,Rag10Body r,float dt){
            if(!Rag10Rising(r,dt))return;
            var p=r.doll.hips.position;
            f.map=new Vector2(p.x,-p.z);
            f.heading=f.want=r.yaw*Mathf.Deg2Rad;
            f.lift=folkWalks.Kind(f.map)!=FolkWalks.None?folkWalks.Lift(f.map):0;
            float gait28=f.speed;
            if(f.faction28==0)Hit132LimpStart(f);
            f.rag=null;f.hurt=true;f.speed=.78f;f.jogger=false;f.pace=0;f.spared=Valley.Time+1.5f;
            f.gawkAt=player;f.gawk=1.2f;f.gawkWait=0;f.backing=false;
            var s=folk9States[f.near];s.Clear48();s.gait.Reset48(0,0);
            Rag10End(r);
            if(coop16ServerOn)FolkRelease(f.near);
            rag10Recovered++;
            if(f.faction28!=0){f.hurt=false;f.speed=gait28;f.gawk=0;Factions28Up(f);}
            else Hit132Recover(f);
        }
        // Cost and limb speeds, once a frame after posing.
        void Rag10Late(){
            if(!Rag10On)return;
            for(int i=0;i<Rag10Live;i++){
                var r=rag10[i];
                if(r.used&&r.folk==null){if(r.rising)Rag10Rising(r,Valley.Dt);else P1DrawDoll(r);}
            }
            rag10Ticks+=rag10FrameTicks;rag10Frames++;
            if(rag10FrameTicks>rag10Worst&&Rag10Count()>0)rag10Worst=rag10FrameTicks;
            rag10FrameTicks=0;
        }
        int Rag10Count(){int n=0;for(int i=0;i<Rag10Live;i++)if(rag10[i]!=null&&rag10[i].used)n++;return n;}
        // Takes over one person's step. False: the ordinary walk goes on.
        bool Rag10Step(Folk f,float dt,int slot76){
            if(f.rag!=null){
                var p=f.rag.doll.now[0];
                f.map=new Vector2(p.x,-p.z);f.vel=default;f.pace=0;
                if(coop16ServerOn&&f.rag.rising)Coop29Rise(f,f.rag,dt);
                return true;
            }
            if(f.hit132Until>0&&Valley.Time>=f.hit132Until){
                f.hurt=false;f.speed=f.hit132Speed;f.jogger=f.hit132Jog;f.hit132Until=0;
            }
            if(f.hit132!=null&&f.hit132.Balancing){f.flinch=0;return true;}
            f.flinch=Mathf.MoveTowards(f.flinch,0,dt*1.6f);
            if(f.life21!=0&&Life21Step(f,dt))return true;
            if(f.pinned&&f.bump<=0){f.vel=default;f.pace=0;return true;}
            if(f.bump>0)f.bump=Mathf.Max(0,f.bump-dt);
            if(f.flee>0){
                if(f.fleeWait>0){
                    // The moment of seeing it: head round first.
                    f.fleeWait-=dt;
                    if(f.fleeWait<=0&&Valley.Time>=nextCrowd76&&(f.map-player).sqrMagnitude<18*18){
                        React76(slot76,Fear76);
                    }
                    if(f.gawkAt!=default)f.heading=FolkTurn(f.heading,Heading(f.gawkAt-f.map),5*dt);
                    Rag10Walk(f,default,dt,false);
                    return true;
                }
                if(!f.sprinted){f.sprinted=true;f.wasJogger=f.jogger;f.jogger=true;}
                f.flee-=dt;
                f.heading=FolkTurn(f.heading,Heading(f.fleeWay),12*dt);
                float now=Mathf.MoveTowards(f.vel.magnitude,4.4f,14*dt);
                Rag10Walk(f,f.fleeWay*now,dt,false);
                if(f.flee>1&&now>3&&Valley.Time>=nextCrowd76&&(f.map-player).sqrMagnitude<12*12){
                    nextCrowd76=Valley.Time+2;
                    React76(slot76,Run76);
                }
                if(f.flee<=0){
                    f.sprinted=false;f.jogger=f.wasJogger;f.want=f.heading;
                    if(f.gawkAt!=default){f.gawk=2.5f+2*Valley.Hash01(f.id,68);f.gawkWait=0;f.backing=false;}
                }
                return true;
            }
            if(f.gawk>0){
                if(f.gawkWait>0){f.gawkWait-=dt;return false;}
                f.gawk-=dt;
                var to=f.gawkAt-f.map;
                f.heading=FolkTurn(f.heading,Heading(to),3.5f*dt);
                Rag10Walk(f,f.backing&&to.sqrMagnitude<4.5f*4.5f?-to.normalized*.8f:default,dt,true);
                if(f.gawk<=0){f.want=f.heading+Mathf.PI*.8f;f.think=.5f;}
                return true;
            }
            if(f.hurt&&folkWalks.Kind(f.map)==FolkWalks.None&&SidewalkNear(f.map,out var walk)){
                // Limping out of the road.
                var to=walk-f.map;
                if(to.sqrMagnitude>.3f){
                    f.heading=FolkTurn(f.heading,Heading(to),3*dt);
                    Rag10Walk(f,to.normalized*f.speed,dt,false);
                    return true;
                }
            }
            Weight134PeopleStart(f,dt);
            return false;
        }
        void Rag10Walk(Folk f,Vector2 move,float dt,bool backwards){
            if(!backwards&&f.flee>0)Weight134PeopleStart(f,dt,true);
            var before=f.map;
            var next=before+move*dt;
            if(move!=default&&!town.InBuilding(next))f.map=next;
            if(f.Weight134Walk.elapsed>0)Weight134WalkStep(f);
            f.vel=(f.map-before)/dt;
            float moved=(f.map-before).magnitude;
            f.pace=f.speed>.1f?f.vel.magnitude/f.speed:0;
            if(moved>0)f.phase=Mathf.Repeat(f.phase+(backwards?-moved:moved)/Folk9Stride(f),1);
            float lift=folkWalks.Kind(f.map)!=FolkWalks.None?folkWalks.Lift(f.map):0;
            f.lift=Mathf.MoveTowards(f.lift,lift,dt*.9f);
        }
    }
}
