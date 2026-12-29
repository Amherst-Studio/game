using UnityEngine;
using static Amherst.WorldData;

// Using what is in the hand: choosing, aiming, firing, reloading, swinging and losing.
// One number, arms29Held, says what that is; the older names of the pistol, the knife
// and the bat are views of it. The pistol stays on its own path (Guns27*.cs) with the
// numbers of its row, which are the numbers it always had.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Arms29HoldFirst=.3f,Arms29WallStep=40;

        // ------------------------------------------------------------ the old names
        bool knife20Owned{get=>Arms29Owns(1);set=>Arms29Bit(1,value);}
        bool knife20Drawn{get=>arms29Held==1;set=>Arms29Hand(1,value);}
        bool street13Bat{get=>Coop29Guest!=null?Coop29Guest.pose.held==3:arms29Held==2;set{if(coop29Away)return;if(value)arms29Own|=1<<2;Arms29Hand(2,value);}}
        bool guns27Owned{get=>Arms29Owns(7);set=>Arms29Bit(7,value);}
        bool guns27Out{get=>arms29Held>=Arms29.FirstGun;set{if(value){if(arms29Held<Arms29.FirstGun)arms29Held=7;}else if(arms29Held>=Arms29.FirstGun)arms29Held=0;}}
        // The gun in the hand, else the pistol.
        int Arms29Gun=>arms29Held>=Arms29.FirstGun?arms29Held:7;
        int guns27Mag{get=>arms29Mag[Arms29Gun];set=>arms29Mag[Arms29Gun]=value;}
        int guns27Rounds{get=>arms29Rounds[Arms29Gun];set=>arms29Rounds[Arms29Gun]=value;}
        float guns27Cool{get=>arms29Cool[Arms29Gun];set=>arms29Cool[Arms29Gun]=value;}
        void Arms29Bit(int row,bool value){
            if(value)arms29Own|=1<<row;else{arms29Own&=~(1<<row);if(arms29Held==row)arms29Held=0;}
        }
        void Arms29Hand(int row,bool value){
            if(value)arms29Held=row;else if(arms29Held==row)arms29Held=0;
        }
        internal bool Arms29InHand=>arms29Held!=0&&Arms29Owns(arms29Held);
        internal bool Arms29Has=>Arms29Any;
        // A hammer, a bat, an ax: anything swung that is not the knife.
        bool Arms29Tool=>arms29Held>=2&&arms29Held<Arms29.FirstGun;
        float Arms29Reach=>Arms29Tool?Arms29.Rows[arms29Held].range:Street13PunchReach;
        float Arms29SwingTime=>Arms29Tool?Arms29.Rows[arms29Held].swing:Street13PunchTime;
        float Arms29LandTime=>Arms29Tool?Arms29.Rows[arms29Held].lands:Street13PunchAt;
        // Through the scope the hand moves slower (mouse and stick).
        internal float Arms29LookScale=>guns27Aiming&&Arms29.Rows[Arms29Gun].scope?Arms29.Rows[Arms29Gun].scopeSpeed:1;
        bool Arms29Scoped=>Guns27Out&&arms29Held>0&&Arms29.Rows[arms29Held].scope&&guns27AimW>.5f;
        // Arrested: the guns go. The tools go too unless the player gave up (Street13.cs).
        void Arms29Take(int first,int last){
            for(int i=first;i<=last;i++){
                if(i==Arms29.SpecialTown84)continue;
                arms29Own&=~(1<<i);arms29Rounds[i]=arms29Mag[i]=0;
                if(arms29Held==i)arms29Held=0;
            }
        }

        // ------------------------------------------------------------ choosing
        int arms29Recent;                              // for the HUD when the hands are empty

        bool Arms29Holdable(int row)=>Arms29Owns(row)&&(row<Arms29.FirstGun||Guns27Live)&&(row!=1||!Knife20Off);
        bool Arms29Holding()=>(!testing||guns27Raw)&&Actions.Held(Cmd.Knife)&&!Coop16Mask(Actions.Legacy(Cmd.Knife))
            ||Pad16.On&&Pad16.Host.PadHeld(Cmd.Knife);
        void Arms29Choose(int row){
            if(row==arms29Held||!Arms29CanHold)return;
            wheelLast70=arms29Held;
            Arms29Draw(row);
            if(coop16Client)Coop16SendPlayers();
            if(row!=0&&walker!=null)guns27TellScope=Arms29.Rows[row].scope;
            var at=walker?walker.position:data.World(player,1.1f);
            Held82(wheelLast70,row,at);
        }
        bool guns27TellScope;
        // The wheel: one back or on through all of them, the empty hands among them.
        void Arms29Step(int way){
            for(int n=1;n<=Arms29.Count;n++){
                int i=((arms29Held+way*n)%Arms29.Count+Arms29.Count)%Arms29.Count;
                if(i==0||Arms29Holdable(i)){Arms29Choose(i);return;}
            }
        }
        partial void Arms29ChooseTick(float dt){
            if(arms29Held!=0){
                if(!Arms29CanHold||!Arms29Owns(arms29Held)){
#if AMHERST_TESTS
                    if(testing)Debug.Log($"AMHERST weapon put away: row {arms29Held} owned {Arms29Owns(arms29Held)} body {m10State} limp {Move10Limp} outcome {street13Outcome} page {Valley.Page} ground {Valley.OnSurface}");
#endif
                    Arms29Draw(0);
                }
                else arms29Recent=arms29Held;
            }
            if(WheelInput70())return;
            if(walking&&Feet13&&!Arms29Scoped&&(!testing||guns27Raw)&&Arms29Any){
                float wheel=Actions.Vector(Cmd.Scroll).y;
                if(wheel!=0)Arms29Step(wheel>0?-1:1);
            }
            if(Arms29Tool&&Arms29.Rows[arms29Held].scare>0&&(arms29ScareClock-=dt)<=0){
                arms29ScareClock=.25f;Knife20ScareFolk(Arms29.Rows[arms29Held].scare);
            }
        }
        float arms29ScareClock;

        // ------------------------------------------------------------ the guns
        int arms29Refill;                              // bits: rounds came to an empty magazine
        int arms29Burst;
        bool fullBurst81;
        float arms29Bloom,arms29ShotAt=-99,arms29AimTime,arms29HeardAt=-99,arms29Heard=Guns27Heard,arms29Kick;

        void Guns27Weapon(float dt){
            if(event81!=null){Guns27Holster();return;}
            for(int i=1;i<Arms29.Count;i++)arms29Cool[i]-=dt;
            CrossMove70(dt);
            arms29Kick=Mathf.Max(0,arms29Kick-dt/.18f);
            if(Time.time-arms29ShotAt>Arms29.SpreadDelay)arms29Bloom=Mathf.Max(0,arms29Bloom-Arms29.SpreadRecovery*dt);
            if(!GameOwnsInput){guns27Clicking=false;arms29Burst=0;}
            if(guns27Out&&!Guns27CanHold){
#if AMHERST_TESTS
                if(testing)Debug.Log($"AMHERST gun put away: row {arms29Held} body {m10State} limp {Move10Limp} outcome {street13Outcome} page {Valley.Page} ground {Valley.OnSurface}");
#endif
                Guns27Holster();
            }
            if(!Guns27Out){guns27Aiming=false;TalkFirearm22=false;arms29AimTime=0;arms29Burst=0;return;}
            ref readonly var r=ref Arms29.Rows[arms29Held];
            TalkFirearm22=true;
            if(Move10Busy){guns27Aiming=guns27Clicking=false;arms29AimTime=0;arms29Burst=0;return;}
            if(wheelOpen70)return;
            guns27Aiming=Guns27Input(Cmd.Aim,Cmd.PadAim,false);
            arms29AimTime=guns27Aiming?arms29AimTime+dt:0;
            if(guns27Aiming)bodyAngle=yaw;
            if((guns27ScareClock-=dt)<=0){guns27ScareClock=.25f;Knife20ScareFolk();}
            // Rounds picked up for an empty gun go in by themselves.
            if((arms29Refill&(1<<arms29Held))!=0){
                arms29Refill&=~(1<<arms29Held);
                if(guns27Mag<=0&&guns27Reload<=0)Guns27Reloading();
            }
            if(guns27Reload>0){
                if(arms29ReloadRow!=arms29Held){guns27Reload=0;return;}
                guns27Reload-=dt;
                if(guns27Reload<=0){guns27Reload=0;guns27Mag=Mathf.Min(r.magazine,guns27Rounds);}
                return;
            }
            if(Guns27Input(Cmd.Reload,Cmd.PadReload,true)){Guns27Reloading();return;}
            bool pulled=Guns27Trigger();
            if(arms29Held==Arms29.Carbine81){
                if(pulled&&arms29Burst<=0&&guns27Cool<=0){
                    arms29Burst=Mathf.Min(r.hipBurst,guns27Mag);fullBurst81=arms29Burst==3;
                }
            }else if(pulled&&!guns27Aiming&&r.hipBurst>1&&!Actions.Held(Cmd.PadFire))arms29Burst=r.hipBurst;
            if(!pulled&&arms29Burst<=0||guns27Cool>0)return;
            if(guns27Aiming&&arms29AimTime<r.aimDelay)return;
            if(guns27Mag<=0){
                arms29Burst=0;
                guns27Cool=1/r.rate;
                if(guns27Rounds>0)Guns27Reloading();else{Fx76("dry",Guns27Muzzle,.65f);Tell("Out of rounds",2);}
                return;
            }
            Guns27Shoot(dt);
        }
        void Guns27Reloading(){
            if(!Guns27Out)return;
            ref readonly var r=ref Arms29.Rows[arms29Held];
            if(guns27Mag>=r.magazine||guns27Rounds<=guns27Mag)return;
            guns27Reload=r.reload;arms29ReloadRow=arms29Held;arms29Burst=0;
            reloadPhase76[opened70.Length-1]=0;
        }
        // Held while aiming. From the hip the mouse fires on a click, so that a drag still turns the view.
        bool Guns27Trigger(){
            if(guns27Aiming)return Guns27Input(Cmd.Fire,Cmd.PadFire,false);
            if(!GameOwnsInput||testing&&!guns27Raw)return false;
            if(Actions.Held(Cmd.PadFire))return true;
            if(Actions.Tap(Cmd.Fire)){guns27Clicking=true;guns27ClickAt=Time.unscaledTime;guns27ClickPoint=Actions.Vector(Cmd.Pointer);}
            if(!guns27Clicking||!Actions.Released(Cmd.Fire))return false;
            guns27Clicking=false;
            return Time.unscaledTime-guns27ClickAt<.3f&&(Actions.Vector(Cmd.Pointer)-guns27ClickPoint).sqrMagnitude<14*14;
        }

        // ------------------------------------------------------------ one shot
        const int Arms29Targets=8;
        readonly Guns27Hit[] arms29Struck=new Guns27Hit[Arms29Targets];
        readonly float[] arms29StruckHarm=new float[Arms29Targets];

        // Somewhere in the cone of the given half angle, the same for the same shot number.
        static Vector3 Arms29Cone(Vector3 dir,float degrees,int serial){
            if(degrees<=0)return dir;
            float off=Mathf.Sqrt(Valley.Hash01(serial,2939))*degrees,round=Valley.Hash01(serial,2953)*360;
            var turn=Quaternion.LookRotation(dir,Vector3.up);
            return turn*(Quaternion.Euler(0,0,round)*(Quaternion.Euler(off,0,0)*Vector3.forward));
        }
        void Guns27Shoot(float dt){
            int row=arms29Held;
            ref readonly var r=ref Arms29.Rows[row];
            guns27Mag--;guns27Rounds--;guns27Shots++;guns27Clicking=false;arms29Burst--;
            // The rest of a frame is not lost, so the automatic keeps its nine a second.
            guns27Cool=Mathf.Max(guns27Cool,-Mathf.Min(dt,.05f))+1/r.rate;
            if(row==Arms29.Carbine81&&arms29Burst<=0)guns27Cool+=.19f;
            var muzzle=Guns27Muzzle;
            CrossRay70(muzzle,out var from,out var dir,out float least);
            float spread=CrossSpread70();
            arms29Bloom=Mathf.Min(r.spreadMax,arms29Bloom+r.spreadMore);arms29ShotAt=Time.time;
            int struck=0,puffs=0,yards=0;
            Guns27Hit air73=default,net124Surface=default;
            var obstruction=CrossBarrel70(muzzle);
            float central=r.range;bool switched=false;
            for(int pellet=0;pellet<r.pellets;pellet++){
                var way=Arms29Cone(dir,spread,++guns27Serial*17+pellet);
                var hit=CrossPath70(muzzle,from,way,least,r.range,obstruction,out _);
                if(pellet==0){
                    central=hit.kind==0?r.range:hit.distance;
                    switched=Switch30Hit(from,dir,least,central);
                }
                if(!coop16Client&&!switched){
                    var path=hit.kind==0?way*r.range:hit.point-muzzle;
                    yards=Factions28Shot(muzzle,path.normalized,path.magnitude,hit.kind!=0,yards);
                }
                if(hit.kind==Net124QuestHit){
                    if(!switched)Events16Host.Live?.TownImpact84(this,hit.index,row,hit.head);
                    if(coop16Client)Coop29RayAt(row,muzzle,way,default);
                    continue;
                }
                if(coop16Client)Coop29RayAt(row,muzzle,way,switched?default:hit);
                else if(!switched&&hit.kind==3)Wreck31Shoot(hit,row,Coop16Me);
                else if(!switched&&hit.kind==6&&Hit73(hit,row))air73=hit;
                if(hit.kind==7){if(!switched&&!coop16Client)HurtDog81(dogs81[hit.index],Coop16Me);continue;}
                if(hit.kind==1||hit.kind==2||hit.kind==5){
                    float harm=Arms29.Harm(row,(hit.point-muzzle).magnitude,hit.head);
                    if(harm<=0)continue;
                    int k=0;
                    while(k<struck&&(arms29Struck[k].kind!=hit.kind||arms29Struck[k].index!=hit.index))k++;
                    if(k==struck){
                        if(struck==Arms29Targets)continue;
                        arms29Struck[struck]=hit;arms29StruckHarm[struck++]=0;
                    }
                    arms29Struck[k].head|=hit.head;
                    arms29StruckHarm[k]+=harm;
                }else if(hit.kind!=0&&puffs<r.wallPuffs){
                    // Keep one impact for a cluster of pellets.
                    if(puffs++==0&&!switched){BulletSound76(hit,way);net124Surface=hit;}
                    Guns27Land(hit,way,0);
                }
            }
            if(row==Arms29.SpecialTown84&&guns27Aiming)pitch=Mathf.Min(pitch+.17f,Guns27PitchMost/Guns27PitchDeg);
            if(dir.y>.65f)Events16Host.Live?.TownAir84(this);
            arms29Kick=1;
            Guns27Flash(muzzle,true);
            if(row!=Arms29.Carbine81||!fullBurst81||arms29Burst==2)
                Report76(row,muzzle,row==Arms29.Carbine81&&fullBurst81);
            // First: new stars drop phone calls, and a killing is phoned in. Not more than twice a second.
            guns27FiredAt=Valley.Time;
            if(!coop16Client&&Time.time-arms29HeardAt>=Arms29.HeardInterval){arms29HeardAt=Time.time;arms29Heard=r.heard;Guns27ShotHeard();}
            if(coop16Client)Coop29FlushShots();
            if(coop16On&&Coop29Host)coop29Sequence=(coop29Sequence+1)&255;
            var fired=new Coop29Fired{index=Coop16Me,weapon=r.wire,seq=coop29Sequence,x=muzzle.x,y=muzzle.y,z=muzzle.z,
                yaw=Coop29Azimuth(dir),pitch=Coop29Elevation(dir),distance=Mathf.RoundToInt(central*100)};
            if(air73.kind==6)Coop29Confirm(ref fired,air73);
            for(int k=0;!switched&&k<struck;k++){
                var hit=arms29Struck[k];
                float harm=Mathf.Min(Arms29.ShotLimit,arms29StruckHarm[k]);
                if(hit.kind==1&&Factions28Member(folks[hit.index])){Guns27Land(hit,dir,harm,row);continue;}
                if(coop16Client)continue;
                if(hit.kind==5){
                    if(!Coop29HurtPlayer(hit.index,harm,r.how,Coop16Me,Heading(Move10Map(dir)),hit.head))continue;
                }else{
                    if(hit.kind==1&&Guns27Spared(hit.index,folks[hit.index]))continue;
                    Guns27Land(hit,dir,harm,row);
                }
                Coop29Confirm(ref fired,hit);
            }
            if(!coop16On)CrossConfirm70(fired.verdict);
            else if(!coop16Client){
                if(fired.verdict==0&&net124Surface.kind is 3 or 4){
                    var path=net124Surface.point-muzzle;
                    fired.what=net124Surface.kind;fired.hit=Net124Material(net124Surface);
                    fired.distance=Mathf.RoundToInt(path.magnitude*100);
                    fired.yaw=Coop29Azimuth(path);fired.pitch=Coop29Elevation(path);
                }
                Coop29Broadcast(fired);
            }
        }
        // Surface hits have no actor ID. Keep the glass or wall bit for nearby listeners.
        static int Net124Material(in Guns27Hit hit){
            if(hit.kind!=3)return hit.built76?1:0;
            var car76=hit.wreck31Car;
            Vector3 local76=Quaternion.Inverse(car76.turn)*(hit.point-car76.at);
            return local76.y>.94f&&Mathf.Abs(local76.z)<car76.length*.32f?1:0;
        }
        void BulletSound76(Guns27Hit hit,Vector3 dir)=>Net124Impact(hit.kind,Net124Material(hit),hit.point,dir);
        void Net124Impact(int kind,int material,Vector3 point,Vector3 dir){
            if(Valley.Headless||(point-Valley.CamPos).sqrMagnitude>50*50)return;
            string key76;
            if(kind==3)key76=material==1?"glass":"metal";
            else if(kind==6)key76="metal";
            else{
                var map76=Move10Map(point);
                if(material==1||FrontDeck(map76)>.02f||Neighborhood.AtFootbridge(map76))key76="wood";
                else key76=GroundKind(map76) switch{
                    Valley.Ground.Water=>"water",Valley.Ground.Wood=>"wood",
                    Valley.Ground.Asphalt or Valley.Ground.Concrete when Mathf.Abs(dir.y)<.25f=>"ricochet",
                    _=>"dirt"
                };
            }
            Fx76(key76,point);
        }
        void Guns27Land(Guns27Hit hit,Vector3 dir,float harm,int row80=-1){
            bool close80=row80>=0&&Arms29.Rows[row80].pellets>1&&hit.distance<=3;
            var push=new Vector3(dir.x,0,dir.z).normalized*2.5f;
            var map=new Vector2(hit.point.x,-hit.point.z);
            var along=new Vector2(dir.x,-dir.z).normalized;
            if(hit.kind==1){
                var f=folks[hit.index];
                if((f.wear&Child22)==0&&harm>0)Wound80(hit.point,dir,true);
                bool member=Factions28Bullet(hit.index,hit.head,dir,Mathf.RoundToInt(harm));
                if(member)return;
                if(Guns27Spared(hit.index,f)||Guns27Dead(f))return;
                if(!Guns27Harm(hit.index,harm,true,push,"shot")&&f.alive&&f.rag==null&&guns27Shooter.slot!=hit.index){
                    Street13Flee(f,f.map-player,player);f.flee=Guns27RunTime;f.flinch=1;
                }
                if(Guns27Dead(f)&&close80&&(f.wear&Child22)==0){
                    f.impact80=96|(Code80(22,dir)&15);
                    Hit80(f.rag,f.id,f.impact80,false);
                }
            }else if(hit.kind==2){
                var o=street13Officers[hit.index];
                if(!coop29Away)TalkDeed22(TalkWord22.punched);
                if(harm>0)Wound80(hit.point,dir,true);
                if(Guns27HarmOfficer(o,harm,true,push)&&close80){
                    o.impact80=96|(Code80(22,dir)&15);Hit80(o.rag,o.cop,o.impact80,false);
                }
            }else if(hit.kind==3){
                if(hit.wreck31Car.key==0&&hit.flatable&&Knife20TryFlatTireAt(map-along*.65f,along,1f))return;
                Knife20EmitPuffs(hit.point,1,3);
                if(hit.flatable)Guns27Mark(hit.point);
            }else if(hit.kind==4)Knife20EmitPuffs(hit.point,2,4);
        }
    }
}
