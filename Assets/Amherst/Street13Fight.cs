using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using static Amherst.WorldData;

// Fists and the bat, the people who take exception, and what lies on the ground.
// Left click (without dragging the view) or gamepad X punches on foot. Scripted: Key.Z.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        struct Street13Person {
            public int slot,id,hits,foe;
            public byte mode;            // 0 free, 1 standing and hit, 2 down, 3 fighting
            public float clock,swing;
        }
        struct Street13Drop { public bool on;public Vector2 map;public Vector3 at;public int amount,number;public float age; }
        readonly Street13Person[] street13People=new Street13Person[10];
        readonly Street13Drop[] street13Drops=new Street13Drop[10];
        readonly int[] street13Counted=new int[FolkCapacity];
        float swingCarry38;
        float street13Swing=-1,street13SinceSwing=9,street13PressAt;
        int street13Combo;bool street13Landed,street13Pressed;
        Vector2 street13PressPoint;
        Mesh street13BoxMesh;
        Shown18 street13Held,street13Worn;
        Material street13Wood,street13Green;

        static Mesh Street13Box(){
            var cube=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name="Street13 box"};
            var v=new List<Vector3>(24);var t=new List<int>(36);
            for(int face=0;face<6;face++){
                Vector3 n=face<2?Vector3.right:face<4?Vector3.up:Vector3.forward;
                if(face%2==1)n=-n;
                var a=new Vector3(n.y,n.z,n.x);var b=Vector3.Cross(n,a);
                int at=v.Count;
                v.Add((n-a-b)*.5f);v.Add((n+a-b)*.5f);v.Add((n+a+b)*.5f);v.Add((n-a+b)*.5f);
                t.Add(at);t.Add(at+1);t.Add(at+2);t.Add(at);t.Add(at+2);t.Add(at+3);
            }
            cube.SetVertices(v);cube.SetTriangles(t,0);cube.RecalculateNormals();cube.RecalculateBounds();
            return cube;
        }
        static Material Street13Paint(Color color,float smooth){
            var m=Valley.NewMaterial("Lit");
            if(m!=null){m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",smooth);}
            return m;
        }
        void Street13FightStart(){
            street13BoxMesh=Street13Box();
            street13Wood=Street13Paint(new Color(.55f,.34f,.16f),.45f);
            street13Green=Street13Paint(new Color(.12f,.5f,.2f),.3f);
        }
        void Street13FightDispose(){
            Street13FightClear();
            if(street13Held)Destroy(street13Held.gameObject);
            if(street13BoxMesh)Destroy(street13BoxMesh);
            if(street13Wood)Destroy(street13Wood);
            if(street13Green)Destroy(street13Green);
        }
        void Street13FightClear(bool travelling=false){
            Bat132Cancel();
            for(int i=0;i<street13People.Length;i++){
                var p=street13People[i];
                if(p.mode!=0&&Street13Alive(p,out var f)){
                    if(travelling&&p.foe!=Coop16Me&&Coop29Keeps(f.map))continue;
                    f.pinned=false;
                }
                street13People[i]=default;
            }
            for(int i=0;i<street13Drops.Length;i++)if(!travelling||!Coop29Keeps(street13Drops[i].map))street13Drops[i].on=false;
            System.Array.Clear(street13Counted,0,street13Counted.Length);
            street13Swing=-1;swingCarry38=0;street13Pressed=false;
            Fight30Clear();
        }
        bool Street13Alive(in Street13Person p,out Folk f){
            f=folkReady&&p.slot<folks.Length?folks[p.slot]:null;
            return f!=null&&f.alive&&f.id==p.id;
        }
        int Street13Record(int slot,Folk f)=>Street13Record(slot,f,Coop29Actor);
        int Street13Record(int slot,Folk f,int foe){
            if(coop16ServerOn&&!Coop29PlayerSeat(foe))return -1;
            int free=-1;
            for(int i=0;i<street13People.Length;i++){
                if(street13People[i].mode!=0&&street13People[i].slot==slot&&street13People[i].id==f.id)return i;
                if(street13People[i].mode==0&&free<0)free=i;
            }
            if(free>=0)street13People[free]=new Street13Person{slot=slot,id=f.id,mode=1,foe=foe};
            return free;
        }
        void Street13Flee(Folk f,Vector2 away,Vector2 from){
            f.pinned=false;
            f.fleeWay=away.sqrMagnitude>.01f?away.normalized:Direction(f.heading);
            f.fleeWait=.35f;f.flee=4;f.gawkAt=from;
            Rag10Free(f);
        }
        // ------------------------------------------------------------ what a guest does to the world
        // A single message at contact. Only the authority starts the fall.
        bool Coop29Melee(Folk f,int how,Vector2 dir){
            if(!coop16Client)return false;
            if(Rage27ReportHit(f,how,dir))return true;
            if(!Coop29ReportFolk(f,how,dir,0))return !Coop29OwnCrowd;
            Street13Thump(f.map,how);
            if(how!=3)TalkDeed22(TalkWord22.punched);
            return true;
        }
        int Coop29Actor=>coop16PoliceFor>=0?coop16PoliceFor:coop16ServerOn?-1:coop16On?Coop16Me:0;
        void Street13Fighter(int slot,Folk f)=>Street13Fighter(slot,f,Coop29Actor);
        void Street13Fighter(int slot,Folk f,int foe){
            int i=Street13Record(slot,f,foe);
            if(i<0)return;
            street13People[i].foe=foe;street13People[i].mode=3;street13People[i].clock=1;
            f.pinned=true;f.flee=f.gawk=0;
            Rag10Free(f);
            React76(slot,Fight76);
        }

        // ------------------------------------------------------------ input and swing
        internal bool GameOwnsInput=>!wheelOpen70&&WheelAllowed70;
        bool WheelAllowed70=>page==0&&!typing&&i5aEditing==null&&!window16&&!coop16Menu&&!up14&&!cleanFrame
            &&!openingOn&&!Switch30Mask&&!Actions.Blocked&&!Pad16.OverMenu&&!(Pad16.On&&Pad16.Host.pad16Wheel);
        bool Street13PunchPressed(){
            if(!GameOwnsInput||Hoops21Host.Hoops21Owns){street13Pressed=false;return false;}
            if(testing)return castTaps.Contains(Key.Z);
            if(Pad16.Punch||Actions.Tap(Cmd.Punch)&&!Valley.Testing)return true;
            if(arms29Held==2){street13Pressed=false;return Actions.Tap(Cmd.Primary);}
            return Street13Clicked(ref street13Pressed,ref street13PressAt,ref street13PressPoint);
        }
        // A short press of the primary button that did not move: a drag turns the view, a click strikes.
        // Each user keeps its own press (the punch here, the axe and hammer in Shelter28.cs).
        static bool Street13Clicked(ref bool pressed,ref float at,ref Vector2 point){
            if(Mouse.current==null)return false;
            if(Actions.Tap(Cmd.Primary)){pressed=true;at=Time.unscaledTime;point=Actions.Vector(Cmd.Pointer);}
            if(!pressed||!Actions.Released(Cmd.Primary))return false;
            pressed=false;
            return Time.unscaledTime-at<.3f&&(Actions.Vector(Cmd.Pointer)-point).sqrMagnitude<14*14;
        }
        void Street13FightTick(float dt){
            street13SinceSwing+=dt;
            bool can=event81==null&&Feet13&&!Coop16Riding&&!inspecting&&!Move10Busy&&!Move10Limp&&!Guns27Out&&!Shelter28Hands;
            bool punch=Street13PunchPressed(),boot=Fight30StompKey();
            can=Bat132Allowed(can);
            if(bat132Active&&street13Landed&&punch)bat132Queued=true;
            if(can&&boot&&Kick81())return;
            // Keep swinging at a standing attacker over a fallen one. An explicit stomp still wins.
            bool free=(punch||boot)&&can&&street13Swing<0&&fight30Stomp<0;
            if(free&&(boot||Knife20Drawn||!Street13Threat34(Street13Target(Direction(bodyAngle))))&&Fight30Begin())punch=false;
            if(punch&&can&&street13Swing<0&&fight30Stomp<0){
                bat132Active=arms29Held==2;
                street13Combo=street13SinceSwing<Street13ComboWindow?street13Combo%3+1:1;
                // A chained swing starts at the last one's end, between render frames.
                street13Swing=swingCarry38;street13Landed=false;
                Street13FaceTarget();
            }
            swingCarry38=0;
            if(street13Swing>=0){
                if(!street13Landed)bat132Surface=false;
                street13Swing+=dt;
                float hitAt=Knife20Drawn?Knife20SlashAt:Arms29LandTime;
                float swingEnd=Knife20Drawn?Knife20SlashTime:Arms29SwingTime;
                if(!street13Landed&&street13Swing>=hitAt){street13Landed=true;if(Feet13)Street13Land();}
                if(street13Swing>=swingEnd){
                    swingCarry38=Mathf.Min(street13Swing-swingEnd,hitAt);
                    street13Swing=-1;street13SinceSwing=0;
                    if(bat132Active&&bat132Queued){
                        street13Swing=swingCarry38;swingCarry38=0;street13Landed=false;
                        street13Combo=street13Combo%3+1;
                        Street13FaceTarget();
                    }
                    bat132Active=street13Swing>=0&&arms29Held==2;
                    bat132Queued=false;
                }
            }
            Fight30Tick(dt);
            if(!coop16On)Street13PeopleTick(dt);
            Street13RunOvers();
            Street13GroundTick(dt);
        }
        bool Street13Threat34(int slot)=>Factions28Whose(slot) is {role:Faction28Role.Attack,down:false,outOfFight:false};
        // Compare feet in 3D so a target on another floor cannot turn the attacker.
        bool Fix126Reach(Vector3 from,Vector3 foot,float reach,bool down=false){
            if((foot-from).sqrMagnitude>reach*reach)return false;
            return Guns27Sight(from+Vector3.up*1.25f,foot+Vector3.up*(down?.35f:1.25f));
        }
        Vector3 Fix126GuestFeet(int seat){
            var map=coop16Guests[seat].map;
            return new Vector3(map.x,guestY73[seat],-map.y);
        }
        internal bool Fix126SceneReach(Vector2 at,float reach){
            var feet=coop29Helper.HasValue?data.World(Events16Player,town.WalkLift(Events16Player)):walker.position;
            return Fix126Reach(feet,data.World(at,town.WalkLift(at)),reach);
        }
        int Street13Target(Vector2 dir){
            if(!folkReady)return -1;
            float reach=Arms29Reach,best=reach*reach,standing=best;int found=-1,attacker=-1;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                // Standing, falling or lying; not the dead, and never a child.
                if(!f.alive||Guns27Dead(f)||(f.wear&Child22)!=0)continue;
                var rel=f.map-player;
                float d=rel.sqrMagnitude;
                if(d>=standing||Vector2.Dot(rel.normalized,dir)<=.2f||
                    !Fix126Reach(walker.position,data.World(f.map,f.lift),reach,f.rag!=null||f.coop29Down>0))continue;
                if(d<best){best=d;found=i;}
                if(Street13Threat34(i)){standing=d;attacker=i;}
            }
            if(attacker>=0&&Factions28Whose(found) is {outOfFight:true})return attacker;
            return found;
        }
        void Street13FaceTarget(){
            var evHost=Events16Host.Live;
            if(evHost!=null&&evHost.Mugger20AimAt(player,out var mugAt)&&Fix126SceneReach(mugAt,Knife20Drawn?Knife20Reach+.2f:2.1f)){
                bodyAngle=Heading(mugAt-player);return;
            }
            var dir=Direction(bodyAngle);
            int i=Knife20Drawn?Knife20Target(dir):Street13Target(dir);
            if(i<0)i=Knife20Drawn?Knife20Target(Direction(heading)):Street13Target(Direction(heading));
            if(i>=0)bodyAngle=Heading(folks[i].map-player);
        }
        void Street13Land(){
            var dir=Direction(bodyAngle);
            if(!Knife20Drawn&&!coop29Away&&walker)PlayerBody76("punch",walker.position+Vector3.up*1.5f);
            if(Switch30Hit(walker.position+Vector3.up,new Vector3(dir.x,0,-dir.y),0,1.65f))return;
            if(Punch81(dir))return;
            if(TownStrike84(dir,Knife20Drawn?1:Arms29Tool?arms29Held:street13Combo==3?14:0))return;
            if(Knife20Drawn){Knife20Land(dir);return;}
            int w=Arms29Tool?arms29Held:0;
            ref readonly var blowRow=ref Arms29.Rows[w];
            var evHost=Events16Host.Live;
            if(evHost!=null&&evHost.Mugger20OnPlayerHit(this,dir,false,w==0?1:Mathf.Max(1,Mathf.RoundToInt(blowRow.harm/Arms29.MuggerDivisor)),out var mugAt)){Street13Thump(mugAt,blowRow.how);return;}
            int kind=w==0&&street13Combo==3?Fight30Third:blowRow.how;
            if(Street13PunchOfficer(dir,w,kind))return;
            var hitKind=w==0?street13Combo==3?Faction28Hit.ThirdFist:Faction28Hit.Fist:w==5||w==6?Faction28Hit.Knife:Faction28Hit.Bat;
            int i=Street13Target(dir);
            if(Coop29Swing(dir,kind,Arms29Reach,i))return;
            if(i<0){
                if(Factions28Miss(dir))return;
                if(w==2)bat132Surface=Bat132Surface(walker.position,dir,Coop16Me);
                bool box=false;
                Arms29BoxStruck(player,dir,w,ref box);
                if(!box&&blowRow.tire)Knife20TryFlatTire(dir);
                return;
            }
            var f=folks[i];
            if(Factions28Blow(i,hitKind,dir,w>=3?(int)blowRow.gangHarm:0))return;
            if(Coop29Melee(f,kind,dir))return;
            Coop29Strike(i,w,kind,dir);
        }
        void Coop29Strike(int i,int w,int kind,Vector2 dir){
            // A refused hit must not clear an assignment via Rag10Free or pay out loot.
            if(Fight30Protected(i,folks[i],w==0))return;
            var f=folks[i];
            ref readonly var blowRow=ref Arms29.Rows[w];
            bool bat=w!=0,finisher=kind==Fight30Third||blowRow.falls==1;
            float harm=bat?blowRow.harm:Fight30Damage(kind);
            if(!coop29Away)TalkDeed22(TalkWord22.punched);
            if(f.rag!=null||f.coop29Down>0||kind==Fight30Kick){
                street13Counted[i]=f.id;
                Street13Thump(f.map,kind);
                int id=f.id;
                var push=kind==Fight30Kick?Vector3.down*4:new Vector3(dir.x,0,-dir.y)*3+Vector3.up*.8f;
                if(Fight30Blow(i,harm,push,f.rag!=null&&f.rag.rising,true))Street13Leaves(f.map,i,f);
                else Street13Crime(blowRow.weight,blowRow.stars,id);
                return;
            }
            int r=Street13Record(i,f);
            if(r<0)return;
            var p=street13People[r];
            p.hits++;p.foe=Coop29Actor;
            // The hammer: whoever is hit loses the blow they had begun.
            if(blowRow.interrupt>0){p.swing=0;p.clock=0;}
            bool down=finisher||p.hits>=(w==0?3:blowRow.falls);
            street13Counted[i]=f.id;
            Street13Thump(f.map,kind);
            var blow=new Vector3(dir.x,0,-dir.y)*3+Vector3.up*.8f;
            if(w==0?Fight30Harm(i,harm,true,blow):Guns27Harm(i,harm,true,blow)){Street13Leaves(f.map,i,f);return;}
            if(down){
                var push=new Vector3(dir.x,0,-dir.y)*(w==0?2.8f:blowRow.push)*(coop29Away?1:Skills16.PunchBoost)+Vector3.up*.8f;
                f.pinned=false;
                if((Rag10On||coop16ServerOn)&&Rag10Hit(i,push,3)){p.mode=2;p.clock=0;p.hits=0;Street13Leaves(f.map,i,f);}
                else{p.mode=0;Street13Flee(f,f.map-player,player);}
            }else{
                if(p.mode!=3)Rag10Free(f);
                p.swing=0;
                Hit132Begin(f,null,blow,bat?2.25f:1.24f+.26f*p.hits,bat?1.18f:p.hits%2==0?1.53f:1.31f,
                    p.hits%2==0?1:-1);
            }
            street13People[r]=p;
            Street13Crime(blowRow.weight,blowRow.stars,f.id);
        }
        // The contact message carries the attacker's tool even when watching a friend.
        void Street13Thump(Vector2 at,int how=0){
            if(Valley.Headless||!On(Valley.Sys.Audio))return;
            string key76=how switch{
                Fight30Kick=>"stomp",Fight30Third or Fight30Bat=>"face",3=>"stab",
                32 or 35=>"hammer",33=>"crowbar",34=>"ax",_=>"fist"
            };
            Fx76(key76,data.World(at,how==Fight30Kick?.25f:1.25f),how==0?.78f:1);
        }
        sealed partial class Folk { public int street13LootId=-1; }
        void Street13Leaves(Vector2 at,int slot,Folk source=null){
            // Faction drops use a member index and their own daily limit.
            if(source!=null&&source.street13LootId==source.id)return;
            for(int i=0;i<street13Drops.Length;i++){
                if(street13Drops[i].on)continue;
                if(source!=null)source.street13LootId=source.id;
                var spot=at+Direction(Valley.Hash01(++street13Serial,431)*Mathf.PI*2)*.6f;
                if(town.InBuilding(spot))spot=at;
                int amount=Street13DropLeast+Valley.HashInt(street13Serial*31+slot,Street13DropMost-Street13DropLeast+1);
                Fx76(amount<10?"coins":"notes",data.World(spot,town.WalkLift(spot)+.04f),.5f);
                if(coop16On)Coop29Drop(7,spot,town.WalkLift(spot)+.04f,0,amount);
                else street13Drops[i]=new Street13Drop{on=true,map=spot,at=data.World(spot,town.WalkLift(spot)+.04f),amount=amount};
                return;
            }
        }

        // ------------------------------------------------------------ afterwards
        void Street13PeopleTick(float dt){
            for(int i=0;i<street13People.Length;i++){
                var p=street13People[i];
                if(p.mode==0)continue;
                if(!Street13Alive(p,out var f)){street13People[i]=default;continue;}
                bool away=coop16On&&p.foe!=Coop16Me;
                var kept=away?Coop29As(p.foe):default;
                if(away&&!kept.active){street13People[i]=default;f.pinned=false;continue;}
                try{Coop29FighterStep(ref p,f,dt);}
                finally{if(away)Coop29Back(kept);}
                street13People[i]=p;
            }
        }
        void Coop29FighterStep(ref Street13Person p,Folk f,float dt){
            if(HeldFolk81(f)||f.hit132!=null&&f.hit132.Balancing){p.swing=0;return;}
            p.clock+=dt;p.swing=Mathf.Max(0,p.swing-dt);
            if(p.mode==1&&p.clock>6)p.mode=0;
            else if(p.mode==2&&f.rag==null&&f.coop29Down<=0){
                if(Valley.Hash01(f.id,881)<.3f&&Feet13&&(f.map-player).sqrMagnitude<100){
                    p.mode=3;p.clock=0;f.pinned=true;f.flee=f.gawk=0;
                }else{p.mode=0;Street13Flee(f,f.map-player,player);}
            }else if(p.mode==3){
                bool pursuer=Rage27Pursuer(f.id);
                var to=player-f.map;
                float d=to.magnitude;
                if(f.rag!=null){p.mode=2;f.pinned=false;}
                else if((!Feet13||!coop29Away&&Swim21Swimming)||d>(pursuer?Rage27Foot:18)||p.clock>25){p.mode=0;Street13Flee(f,-to,player);}
                else{
                    f.heading=FolkTurn(f.heading,Heading(to),8*dt);
                    Rag10Walk(f,d>1.15f&&!Swim21Holds(f.map+to/d*.5f)?to/d*(pursuer?Rage27Run:2.6f):default,dt,false);   // stops at the shore
                    if(d<1.4f&&p.clock>1.1f&&!Move10Limp){p.clock=0;p.swing=Street13PunchTime;}
                    // The blow lands partway through the swing.
                    if(p.swing>0&&p.swing<=Street13PunchTime-Street13PunchAt&&p.swing+dt>Street13PunchTime-Street13PunchAt&&d<1.5f){
                        if(!coop16On)Street13Blow32(Street13FighterPunch,Heading(to));
                        else Coop29HurtPlayer(p.foe,Street13FighterPunch*Street13Tough,0,255,Heading(to),false);
                        Street13Thump(player);
                    }
                }
            }
        }
        // A person who went down in front of a moving car the player is driving.
        void Street13RunOvers(){
            if(!folkReady||!Coop29OwnCrowd)return;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.rag==null||f.rag.rising||street13Counted[i]==f.id)continue;
                if(Feet13||Mathf.Abs(Pace13)<2.5f||(f.map-player).sqrMagnitude>36)continue;
                street13Counted[i]=f.id;
                TalkDeed22(TalkWord22.ranover);
                Street13Crime(Street13HeatRunOver,1,f.id);
            }
        }
        void Street13GroundTick(float dt){
            for(int i=0;i<street13Drops.Length;i++){
                if(!street13Drops[i].on||street13Drops[i].number!=0)continue;
                street13Drops[i].age+=dt;
                if(street13Drops[i].age>60){street13Drops[i].on=false;continue;}
                if(Feet13&&!Move10Limp&&(street13Drops[i].map-player).sqrMagnitude<1.3f*1.3f){
                    street13Drops[i].on=false;
                    StreetPay(street13Drops[i].amount,"picked up");
                }
            }
        }

        // ------------------------------------------------------------ posing and drawing
        static void Street13Bend(Transform bone,Transform child,Vector3 want,float weight){
            var now=(child.position-bone.position).normalized;
            bone.rotation=Quaternion.FromToRotation(now,Vector3.Slerp(now,want.normalized,weight))*bone.rotation;
        }
        // kind: 1 right jab, 2 left cross, 3 right hook. t: 0..1.
        static void Street13Arm(CastRig rig,int kind,float t){
            var body=rig.body;
            Vector3 f=body.forward,r=body.right,u=Vector3.up;
            float w=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t)),reach=Mathf.Clamp01((t-.2f)*2.2f);
            var side=kind==2?rig.left:rig.right;
            var out_=kind==2?-r:r;
            var upper=kind==3?Vector3.Slerp(out_+f*.2f,f-out_*.2f,reach):Vector3.Slerp(-u+f*.1f+out_*.2f,f-out_*.15f+u*.05f,reach);
            var fore=kind==3?Vector3.Slerp(f+u*.2f,-out_+f*.6f,reach):Vector3.Slerp(f*.6f+u,f-out_*.1f,reach);
            Street13Bend(side.upper,side.lower,upper,w);
            Street13Bend(side.lower,side.wrist,fore,w);
        }
        void Street13FightLate(float dt){
            if(!street13Held)street13Held=Shown18.New("Fight things",transform);
            if(street13Green!=null)for(int i=0;i<street13Drops.Length;i++){
                if(!street13Drops[i].on||!Valley.Visible(street13Drops[i].at,.4f))continue;
                street13Held.Put(street13BoxMesh,street13Green,
                    Matrix4x4.TRS(street13Drops[i].at,Quaternion.Euler(0,i*47,0),new Vector3(.17f,.04f,.085f)));
            }
            // Additive on a freshly posed skeleton: never while time stands still.
            bool mine=!Board18Busy&&Feet13&&walker.gameObject.activeSelf&&!Move10Limp;
            if(dt>0&&mine&&street13Swing>=0&&!Knife20Drawn&&!Arms29Tool)
                Street13Arm(activePerson,street13Combo,street13Swing/Arms29SwingTime);
            Fight30Late(dt);
            if(dt>0&&folkReady)Rage27KnockPose();
            if(dt>0&&folkReady)for(int i=0;i<street13People.Length;i++){
                var p=street13People[i];
                if(p.mode!=3||p.swing<=0||!Street13Alive(p,out var f)||f.near<0||f.rag!=null)continue;
                Street13Arm(folkPool[f.near],1,1-p.swing/Street13PunchTime);
            }
        }

        // ---- the driver who was in it
        int street13LastDriver=-1;
        void Street13Driver(Vector2 at,Vector2 carAt,bool fleeing=false){
            street13LastDriver=-1;
            if(!folkReady)return;
            if(town.InBuilding(at))at=carAt+(carAt-at);
            int slot=FolkSlot();
            if(slot<0){
                for(int i=0;i<folks.Length;i++)if(folks[i].alive&&folks[i].rag==null&&!Protected22(i,folks[i])&&(folks[i].map-player).sqrMagnitude>60*60){FolkRemove(i);slot=i;break;}
                if(slot<0)return;
            }
            var away=(at-carAt).normalized;
            var f=FolkMake(slot,at,Heading(away));
            f.jogger=false;
            street13LastDriver=f.id;
            if(!fleeing&&Valley.Hash01(++street13Serial,977)<.2f)Street13Fighter(slot,f,Coop29Actor);
            else Street13Flee(f,away,carAt);
            Guns27Robbed(slot);
        }
    }
}
