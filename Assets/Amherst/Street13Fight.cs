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
        struct Street13Drop { public bool on;public Vector2 map;public Vector3 at;public int amount;public float age; }
        readonly Street13Person[] street13People=new Street13Person[10];
        readonly Street13Drop[] street13Drops=new Street13Drop[10];
        readonly int[] street13Counted=new int[FolkCapacity];
        float street13Swing=-1,street13SinceSwing=9,street13PressAt;
        int street13Combo;bool street13Landed,street13Bat,street13Pressed;
        Vector2 street13PressPoint;
        readonly Vector2[] street13BatAt=new Vector2[3];
        readonly bool[] street13BatSet=new bool[3];
        readonly float[] street13BatAway=new float[3];
        Mesh street13BatMesh,street13BoxMesh;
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
        // Along +Y from the knob (0) to the end of the barrel (.86 m).
        static Mesh Street13BatShape(){
            const int sides=10;
            float[] y={0,.03f,.06f,.35f,.62f,.83f,.86f},r={.026f,.028f,.015f,.018f,.033f,.033f,.012f};
            var v=new Vector3[y.Length*(sides+1)];var t=new int[(y.Length-1)*sides*6];
            for(int i=0;i<y.Length;i++)for(int s=0;s<=sides;s++){
                float a=s*Mathf.PI*2/sides;
                v[i*(sides+1)+s]=new Vector3(Mathf.Cos(a)*r[i],y[i],Mathf.Sin(a)*r[i]);
            }
            int n=0;
            for(int i=0;i<y.Length-1;i++)for(int s=0;s<sides;s++){
                int a=i*(sides+1)+s,b=a+sides+1;
                t[n++]=a;t[n++]=b;t[n++]=a+1;t[n++]=a+1;t[n++]=b;t[n++]=b+1;
            }
            var m=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name="Street13 bat",vertices=v,triangles=t};
            m.RecalculateNormals();m.RecalculateBounds();
            return m;
        }
        static Material Street13Paint(Color color,float smooth){
            var m=Valley.NewMaterial("Lit");
            if(m!=null){m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",smooth);}
            return m;
        }
        void Street13FightStart(){
            street13BoxMesh=Street13Box();street13BatMesh=Street13BatShape();
            street13Wood=Street13Paint(new Color(.55f,.34f,.16f),.45f);
            street13Green=Street13Paint(new Color(.12f,.5f,.2f),.3f);
        }
        void Street13FightDispose(){
            Street13FightClear();
            if(street13Held)Destroy(street13Held.gameObject);
            if(street13BoxMesh)Destroy(street13BoxMesh);
            if(street13BatMesh)Destroy(street13BatMesh);
            if(street13Wood)Destroy(street13Wood);
            if(street13Green)Destroy(street13Green);
        }
        void Street13FightClear(bool travelling=false){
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
            street13Swing=-1;street13Pressed=false;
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
        partial void Coop29HearBlow(int from,in Coop29Blow blow){
            var g=coop16Guests[blow.seat];
            if(coop16Client||!g.here||!g.heard)return;
            int slot=-1;
            if(blow.target==1&&folkReady){
                for(int i=0;i<folks.Length;i++){
                    var f=folks[i];
                    if(!f.alive||(f.id&65535)!=blow.index||Factions28Member(f))continue; // members: message 12 only
                    if((f.map-g.map).sqrMagnitude>10*10)return;
                    slot=i;break;
                }
                if(slot<0)return;
            }else if(blow.target!=2)return;
            bool fall=slot>=0&&folks[slot].rag==null;
            Coop29Contact(blow,slot,ref fall);
            if(!fall)return;
            var push=folks[slot].map-g.map;
            push=push.sqrMagnitude>.01f?push.normalized:Direction(g.heading);
            if(Rag10Hit(slot,new Vector3(push.x,0,-push.y)*3,3))street13Counted[slot]=folks[slot].id;
        }

        bool Coop29Melee(Folk f,int how,Vector2 dir){
            if(!coop16Client)return false;
            if(Rage27ReportHit(f,how,dir))return true;
            if(!Coop29ReportFolk(f,how,dir,0))return false;
            // Each player's own notes until loot is shared (Things kind 7); then this line goes.
            if(f.rag==null)Street13Leaves(f.map,System.Array.IndexOf(folks,f));
            // Until Shots judges crimes, keep the single existing report by 21.
            // Only message 6 starts the mirrored fall.
            Street13Thump(f.map,how==2);
            if(how!=3)TalkDeed22(TalkWord22.punched);
            Street13Crime(how==3?Street13HeatPunch+1:Street13HeatPunch,how==3?2:1,f.id);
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
        }

        // ------------------------------------------------------------ input and swing
        bool Street13PunchPressed(){
            if(coop16Menu||Hoops21Host.Hoops21Owns)return false;
            if(testing)return castTaps.Contains(Key.Z);
            if(Pad16.Punch||Actions.Tap(Cmd.Punch)&&!Valley.Testing)return true;
            var mouse=Mouse.current;
            if(mouse==null)return false;
            if(Actions.Tap(Cmd.Primary)){street13Pressed=true;street13PressAt=Time.unscaledTime;street13PressPoint=Actions.Vector(Cmd.Pointer);}
            if(!street13Pressed||!Actions.Released(Cmd.Primary))return false;
            street13Pressed=false;
            // A drag turns the view; a click punches.
            return Time.unscaledTime-street13PressAt<.3f&&(Actions.Vector(Cmd.Pointer)-street13PressPoint).sqrMagnitude<14*14;
        }
        void Street13FightTick(float dt){
            street13SinceSwing+=dt;
            bool can=!Switch30Mask&&Feet13&&!inspecting&&!Move10Busy&&!Move10Limp&&!Guns27Out;
            bool punch=Street13PunchPressed(),boot=Fight30StompKey();
            // Somebody lying at the feet: the same button stomps (Fight30.cs).
            bool free=(punch||boot)&&can&&street13Swing<0&&fight30Stomp<0;
            if(free&&Fight30Begin())punch=false;
            if(punch&&can&&street13Swing<0&&fight30Stomp<0){
                street13Combo=street13SinceSwing<Street13ComboWindow?street13Combo%3+1:1;
                street13Swing=0;street13Landed=false;
                Street13FaceTarget();
            }
            if(street13Swing>=0){
                street13Swing+=dt;
                float hitAt=Knife20Drawn?Knife20SlashAt:Street13PunchAt;
                float swingEnd=Knife20Drawn?Knife20SlashTime:Street13PunchTime+(street13Bat?.16f:0);
                if(!street13Landed&&street13Swing>=hitAt){street13Landed=true;if(Feet13)Street13Land();}
                if(street13Swing>=swingEnd){street13Swing=-1;street13SinceSwing=0;}
            }
            Fight30Tick(dt);
            Street13PeopleTick(dt);
            Street13RunOvers();
            Street13GroundTick(dt);
        }
        int Street13Target(Vector2 dir,bool bat){
            if(!folkReady)return -1;
            float reach=Street13PunchReach+(bat?.4f:0),best=reach*reach;int found=-1;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                // Standing, falling or lying; not the dead, and never a child.
                if(!f.alive||Guns27Dead(f)||(f.wear&Child22)!=0)continue;
                var rel=f.map-player;
                float d=rel.sqrMagnitude;
                if(d<best&&Vector2.Dot(rel.normalized,dir)>.2f){best=d;found=i;}
            }
            return found;
        }
        void Street13FaceTarget(){
            var evHost=Events16Host.Live;
            if(evHost!=null&&evHost.Mugger20AimAt(player,out var mugAt)){bodyAngle=Heading(mugAt-player);return;}
            var dir=Direction(bodyAngle);
            int i=Knife20Drawn?Knife20Target(dir):Street13Target(dir,street13Bat);
            if(i<0)i=Knife20Drawn?Knife20Target(Direction(heading)):Street13Target(Direction(heading),street13Bat);
            if(i>=0)bodyAngle=Heading(folks[i].map-player);
        }
        void Street13Land()=>Street13Land(Knife20Drawn,street13Bat,street13Combo,Direction(bodyAngle));
        void Street13Land(bool knife,bool bat,int combo,Vector2 dir){
            if(coop16PoliceFor<=0&&Switch30Hit(walker.position+Vector3.up,new Vector3(dir.x,0,-dir.y),0,1.65f))return;
            if(knife){Knife20Land(dir);return;}
            var evHost=Events16Host.Live;
            if(coop16PoliceFor<=0&&evHost!=null&&evHost.Mugger20OnPlayerHit(this,dir,false,bat?3:1,out var mugAt)){Street13Thump(mugAt,bat);return;}
            bool finisher=bat||combo==3;
            int kind=bat?Fight30Bat:combo==3?Fight30Third:Fight30Jab;
            if(Street13PunchOfficer(dir,bat,combo)||Fight30PunchFloored(dir,kind))return;
            int i=Street13Target(dir,bat);
            if(i<0){Factions28Miss(dir);return;}
            var f=folks[i];
            if(Factions28Blow(i,bat?Faction28Hit.Bat:combo==3?Faction28Hit.ThirdFist:Faction28Hit.Fist,dir))return;
            if(Coop29Melee(f,kind,dir))return;
            if(f.rag!=null){
                street13Counted[i]=f.id;
                Street13Thump(f.map,bat);
                TalkDeed22(TalkWord22.punched);
                int id=f.id;
                if(Fight30Blow(i,Fight30Damage(kind),new Vector3(dir.x,0,-dir.y)*3+Vector3.up*.8f,f.rag.rising,true))Street13Leaves(f.map,i);
                else Street13Crime(Street13HeatPunch,1,id);
                return;
            }
            int r=Street13Record(i,f);
            if(r<0)return;
            var p=street13People[r];
            p.hits++;
            // A passer-by goes down at once. Someone squaring up takes the whole combination.
            bool down=p.mode!=3||finisher||p.hits>=3;
            street13Counted[i]=f.id;
            Street13Thump(f.map,bat);
            TalkDeed22(TalkWord22.punched);
            var blow=new Vector3(dir.x,0,-dir.y)*3+Vector3.up*.8f;
            if(Fight30Harm(i,Fight30Damage(kind),true,blow)){Street13Leaves(f.map,i);return;}
            if(down){
                var push=new Vector3(dir.x,0,-dir.y)*(bat?4.5f:2.8f)*(coop16PoliceFor>0?1:Skills16.PunchBoost)+Vector3.up*.8f;
                f.pinned=false;
                if((Rag10On||coop16ServerOn)&&Rag10Hit(i,push,3)){p.mode=2;p.clock=0;p.hits=0;Street13Leaves(f.map,i);}
                else{p.mode=0;Street13Flee(f,f.map-player,player);}
            }else f.flinch=1;
            street13People[r]=p;
            Street13Crime(Street13HeatPunch,1,f.id);
        }
        // The stock thump, when the audio system is running.
        void Street13Thump(Vector2 at)=>Street13Thump(at,street13Bat);
        void Street13Thump(Vector2 at,bool bat){
            if(coop16PoliceFor>0)return;
            if(!On(Valley.Sys.Audio)||chassis==null)return;
            Rag10Thump(data.World(at,1.3f),bat?8:4.5f);
        }
        void Street13Leaves(Vector2 at,int slot){
            for(int i=0;i<street13Drops.Length;i++){
                if(street13Drops[i].on)continue;
                var spot=at+Direction(Valley.Hash01(++street13Serial,431)*Mathf.PI*2)*.6f;
                if(town.InBuilding(spot))spot=at;
                street13Drops[i]=new Street13Drop{on=true,map=spot,at=data.World(spot,town.WalkLift(spot)+.04f),
                    amount=Street13DropLeast+Valley.HashInt(street13Serial*31+slot,Street13DropMost-Street13DropLeast+1)};
                return;
            }
        }

        // ------------------------------------------------------------ afterwards
        void Street13PeopleTick(float dt){
            for(int i=0;i<street13People.Length;i++){
                var p=street13People[i];
                if(p.mode==0)continue;
                if(!Street13Alive(p,out var f)){street13People[i]=default;continue;}
                p.clock+=dt;p.swing=Mathf.Max(0,p.swing-dt);
                if(p.mode==1&&p.clock>6)p.mode=0;
                else if(p.mode==2&&f.rag==null){
                    if(Valley.Hash01(f.id,881)<.3f&&Feet13&&(f.map-player).sqrMagnitude<100){
                        p.mode=3;p.clock=0;f.pinned=true;f.flee=f.gawk=0;
                    }else{p.mode=0;Street13Flee(f,f.map-player,player);}
                }else if(p.mode==3){
                    bool pursuer=Rage27Pursuer(f.id),remote=pursuer&&rage27Guest!=null;
                    var to=(remote?Rage27Target:player)-f.map;
                    float d=to.magnitude;
                    if(f.rag!=null){p.mode=2;f.pinned=false;}
                    else if((remote?!Rage27Feet:!Feet13||Swim21Swimming)||d>(pursuer?Rage27Foot:18)||p.clock>25){p.mode=0;Street13Flee(f,-to,player);}
                    else{
                        f.heading=FolkTurn(f.heading,Heading(to),8*dt);
                        Rag10Walk(f,d>1.15f&&!Swim21Holds(f.map+to/d*.5f)?to/d*(pursuer?Rage27Run:2.6f):default,dt,false);   // stops at the shore
                        if(d<1.4f&&p.clock>1.1f&&(remote?!Rage27Down:!Move10Limp)){p.clock=0;p.swing=Street13PunchTime;}
                        // The blow lands partway through the swing.
                        if(p.swing>0&&p.swing<=Street13PunchTime-Street13PunchAt&&p.swing+dt>Street13PunchTime-Street13PunchAt&&d<1.5f){
                            if(remote)Rage27Blow();else Street13Hurt(Street13FighterPunch);
                            Street13Thump(remote?Rage27Target:player);
                        }
                    }
                }
                street13People[i]=p;
            }
        }
        // A person who went down in front of a moving car the player is driving.
        void Street13RunOvers(){
            if(!folkReady)return;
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
                if(!street13Drops[i].on)continue;
                street13Drops[i].age+=dt;
                if(street13Drops[i].age>60){street13Drops[i].on=false;continue;}
                if(Feet13&&!Move10Limp&&(street13Drops[i].map-player).sqrMagnitude<1.3f*1.3f){
                    street13Drops[i].on=false;
                    StreetPay(street13Drops[i].amount,"picked up");
                }
            }
            for(int i=0;i<street13BatSpots.Length;i++){
                if(street13BatAway[i]>0){street13BatAway[i]-=dt;continue;}
                var spot=street13BatSpots[i];
                if(!street13BatSet[i]){
                    if((spot-player).sqrMagnitude>130*130||!town.Resident(WorldData.Cell(spot)))continue;
                    street13BatSet[i]=true;
                    street13BatAt[i]=SidewalkNear(spot,out var walk)&&!town.Blocked(walk,.3f)?walk:spot;
                }
                if(Feet13&&!street13Bat&&!Move10Limp&&(street13BatAt[i]-player).sqrMagnitude<1.3f*1.3f){
                    street13Bat=true;Knife20Sheath();street13BatAway[i]=90;
                    Tell("You picked up a bat  /  Click to swing",3);
                }
            }
        }

        // ------------------------------------------------------------ posing and drawing
        static void Street13Bend(Transform bone,Transform child,Vector3 want,float weight){
            var now=(child.position-bone.position).normalized;
            bone.rotation=Quaternion.FromToRotation(now,Vector3.Slerp(now,want.normalized,weight))*bone.rotation;
        }
        // kind: 1 right jab, 2 left cross, 3 right hook, 4 two-handed bat swing. t: 0..1.
        static void Street13Arm(CastRig rig,int kind,float t){
            var body=rig.body;
            Vector3 f=body.forward,r=body.right,u=Vector3.up;
            float w=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t)),reach=Mathf.Clamp01((t-.2f)*2.2f);
            if(kind==4){
                var sweep=Vector3.Slerp(r*1.1f-f*.35f+u*.25f,-r*.8f+f*.7f,Mathf.SmoothStep(0,1,reach));
                Street13Bend(rig.right.upper,rig.right.lower,sweep-u*.35f,w);
                Street13Bend(rig.right.lower,rig.right.wrist,sweep+f*.3f,w);
                Street13Bend(rig.left.upper,rig.left.lower,f+r*.5f*(1-reach)-u*.4f,w);
                Street13Bend(rig.left.lower,rig.left.wrist,f+r*(.9f-reach),w);
                return;
            }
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
            bool mine=Feet13&&walker.gameObject.activeSelf&&!Move10Limp;
            if(dt>0&&mine&&street13Swing>=0&&!Knife20Drawn)
                Street13Arm(activePerson,street13Bat?4:street13Combo,street13Swing/(Street13PunchTime+(street13Bat?.16f:0)));
            Fight30Late(dt);
            if(dt>0&&folkReady)Rage27KnockPose();
            if(dt>0&&folkReady)for(int i=0;i<street13People.Length;i++){
                var p=street13People[i];
                if(p.mode!=3||p.swing<=0||!Street13Alive(p,out var f)||f.near<0||f.rag!=null)continue;
                Street13Arm(folkPool[f.near],1,1-p.swing/Street13PunchTime);
            }
            if(street13Wood==null)return;
            if(street13Bat&&mine){
                var hand=activePerson.right;
                var fore=(hand.wrist.position-hand.lower.position).normalized;
                var axis=street13Swing>=0?(fore+walker.forward*.25f).normalized:(walker.forward*.8f-Vector3.up*.45f).normalized;
                street13Held.Put(street13BatMesh,street13Wood,
                    Matrix4x4.TRS(hand.wrist.position+fore*.06f-axis*.08f,Quaternion.FromToRotation(Vector3.up,axis),Vector3.one));
            }
            // Waiting to be picked up: standing, turning slowly.
            for(int i=0;i<street13BatSpots.Length;i++){
                if(!street13BatSet[i]||street13BatAway[i]>0)continue;
                var at=data.World(street13BatAt[i],town.WalkLift(street13BatAt[i])+.2f);
                if(!Valley.Visible(at,1))continue;
                street13Held.Put(street13BatMesh,street13Wood,
                    Matrix4x4.TRS(at,Quaternion.Euler(12,Valley.Time*70,0),Vector3.one));
            }
        }

        // ---- the driver who was in it
        int street13LastDriver=-1;
        void Street13Driver(Vector2 at,Vector2 carAt){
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
            // A server does not run the fighters yet (Street13PeopleTick): one would stand there for good.
            if(Valley.Hash01(++street13Serial,977)<.2f&&!coop16ServerOn)Street13Fighter(slot,f,Coop29Actor);
            else Street13Flee(f,away,carAt);
            Guns27Robbed(slot);
        }
    }
}
