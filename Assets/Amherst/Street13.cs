using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

// The open-world crime loop: health and money, other people's cars, fists and a bat,
// a wanted level with police, and being knocked out or arrested. Impact detail follows the local Gore option.
// This file: tuning, state, hooks, damage, money, crimes and the two outcomes.
// Street13Cars / Fight / Police / Hud / Probe hold the rest.
// Test switch: -street13Probe (with -amherstTest -detail).
namespace Amherst
{
    public sealed partial class Homecoming
    {
        // ------------------------------------------------------------ tuning
        const float Street13MaxHealth=100,Street13RecoverTo=50,Street13RecoverRate=2,Street13RecoverAfter=6;
        const int Street13StartCash=0,Street13KoMost=500,Street13ArrestPerStar=100,Street13DropLeast=5,Street13DropMost=25;
        const float Street13KoShare=.1f;
        const float Street13CarHitPerSpeed=4,Street13FallFree=3.5f,Street13FallPerMetre=9,Street13FallKnockOut=40,
            Street13CrashFree=10,Street13CrashPerSpeed=2,Street13FighterPunch=6,Street13OfficerPunch=6,
            Street13Tough=.4f;       // every harm counts this much: a hit at 50 m/s costs a third of the health
        const float Street13TakeSpeed=3,Street13TakeReach=1.4f;
        const float Street13PunchReach=1.7f,Street13PunchTime=.34f,Street13PunchAt=.13f,Street13ComboWindow=.8f;
        const float Street13WitnessPerson=40,Street13WitnessPolice=80;
        const float Street13HeatPunch=.5f,Street13HeatRunOver=.7f,Street13HeatTake=.5f,Street13HeatRam=.34f,Street13HeatOfficer=1;
        // How many police, how fast, how far they see and how long they look: Police30.cs.
        const float Street13ExitReach=16,Street13ExitFar=45,Street13ArrestReach=1.5f,Street13ArrestTime=2,Street13OfficerFar=70;
        const float Street13MoveAt=2.8f,Street13OutcomeTime=5f;
        // Fixed public places (map metres): where people wake up, and where the bat lies.
        static readonly Vector2[] street13Clinics={new Vector2(-1100,-120),new Vector2(-330,1520)};
        static readonly Vector2[] street13Stations={new Vector2(-230,1610),new Vector2(-1000,260)};

        // ------------------------------------------------------------ state
        bool street13On,street13WasWalking,street13Aboard,street13Probing;
        float street13Health=Street13MaxHealth,street13Calm=99;
        const string Street13CashKey="street13.cash";
        internal readonly Wallet StreetWallet=new Wallet();
        int street13Stars;
        float street13Heat;
        int street13Outcome;float street13OutcomeClock;bool street13Moved;
        int street13Arrests,street13KnockOuts,street13Serial;
        int street13SeenImpacts,street13SeenKnocks,street13SeenStaggers;
        float street13SeenFall,street13LastSpeed;

        // ------------------------------------------------------------ for the missions agent
        internal int StreetCash=>StreetWallet.Cash;
        // Reload ends the test drive and releases the cash held at the desk.
        int SavedCash78=>loaned78?Mathf.Min(Wallet.CashLimit,StreetCash+Deposit78):StreetCash;
        internal void StreetPay(int dollars,string why)=>StreetWallet.Adjust(dollars,why);

        // Shop progress and the cash it cost must reach the same ProgressFile flush.
        internal bool Street13CanBank=>street13On&&!coop16ServerOn;
        internal void Street13StageCash(){
            if(!Street13CanBank)return;
            extras.SetInt(Street13CashKey,SavedCash78);
            U4Save.Set(ExtrasKey,extras.ToJson());
        }
        internal int StreetStars{get{return street13Stars;}}
        internal void StreetSetStars(int stars){
            int was=street13Stars;
            street13Stars=Mathf.Clamp(stars,0,5);street13Heat=street13Stars;
            street13Hidden=0;street13Changed=false;
            if(street13Stars==0){street13Searching=false;Street13PoliceClear();Coop16Cleared();}
            else if(was==0){street13LastSeen=player;street13Searching=false;}
            Heat21Set(street13Stars);
        }
        internal bool StreetInOtherCar{get{return street13Other;}}

        // ------------------------------------------------------------ hooks
        partial void PlayStart(){
            Gfx15PlayStart();              // a hook has one owner; Gfx15.cs needs this one too
            Shelter28Start();
            street13On=true;
            street13Probing=Valley.Probe("-street13Probe");
            Street13CarsStart();
            Street13FightStart();
            Knife20Start();
            Guns27Start();
            WheelAtlas70();
            Street13PoliceStart();
            Street13HudStart();
            Heat21Start();
            Factions28Start();
            street13WasWalking=walking;
            Street13Watch();
            Debug.Log($"AMHERST street ready: {street13Cops.Length} police cars, {street13Officers.Length} officers");
            if(street13Probing)Street13ProbeBegin();
            Rage27ProbeBegin();
            Factions28ProbeBegin();
        }
        partial void PlayLoad(Valley.Store store){
            Shelter28Load();
            Wreck31Pool();
            if(!street13On)return;
            Rage27Load(store);
            street13Health=Mathf.Clamp(store.GetFloat("street13.health",Street13MaxHealth),1,Street13MaxHealth);
            StreetWallet.RestoreCash(store.GetInt(Street13CashKey,Street13StartCash));
            Knife20Load(store);Wreck31Load(store);
            Guns27Load(store);
            if(store.GetBool("street13.away"))Street13LoadOwnCar(store);
            Factions28Load(store);
        }
        partial void PlaySave(Valley.Store store){
            Shelter28Save();
            if(!street13On)return;
            Rage27Save(store);
            store.SetFloat("street13.health",street13Health);
            store.SetInt(Street13CashKey,SavedCash78);
            Knife20Save(store);
            Guns27Save(store);
            Street13SaveOwnCar(store);Wreck31Save(store);
            Heat21Save();
            Factions28Save(store);
        }
        partial void PlayTick(float dt){
            Coop29Tick(dt);
            // The mission retry prompt must wait for the guest's full fade.
            if(heist29Taken&&missions13HotGuest>0){
                float left=(float)(coop29OutUntil[missions13HotGuest]-Coop16Now);
                heist29RetryAt=Mathf.Max(heist29RetryAt,Time.unscaledTime+left);
            }
            if(dt>0&&aboard14)Shelter28Aboard(dt);
            if(!street13On||dt<=0)return;
            CabinTick76();
            Wreck31Tick(dt);
            if(!coop16On&&(aboard14||street13Outcome!=0))TickHeli73(dt);
            Rage27Tick(dt);
            Factions28Tick(dt);
            // Riding in a friend's car (Door14): nothing here runs. Police and fights are let go; the stars wait.
            if(aboard14){
                if(!street13Aboard){
                    street13Aboard=true;
                    Street13PoliceClear();
                    Street13FightClear(coop16On);Guns27Clear();
                }
                street13WasWalking=false;return;
            }
            if(street13Aboard){street13Aboard=false;Street13Watch();}
            if(street13Outcome!=0){
                Street13OutcomeStep(dt);
                // The world holds still around the fade: keep what is ours on the road.
                if(!coop16On)Street13PoliceSubmit();
                street13WasWalking=walking;return;
            }
            Street13CarsTick(dt);
            Knife20Tick(dt);
            Guns27Tick(dt);
            Shelter28Tick(dt); // after Arms29 selects a weapon, before fight input
            Street13FightTick(dt);
            if(!coop16On){Street13PoliceTick(dt);Heat21Tick(dt);}
            Street13Damage(dt);
            street13WasWalking=walking;
        }
        partial void PlayLate(float dt){
            Gfx15PlayLate(dt);              // a hook has one owner; Gfx15.cs needs this one too
            Heat21Late();
            Shelter28Late(dt);
            if(!street13On||aboard14){Factions28Late(dt);knife20Props.Finish();guns27Props.Finish();arms29Props.Finish();return;}
            Street13HideOwnCar();
            Street13FightLate(dt);
            Knife20Late(dt);
            knife20Props.Finish();
            Street13PoliceLate(dt);
            Factions28Late(dt);
            Guns27Late(dt);
            if(live81>0)DogsLate81(dt);
            if(!Life21Dedicated){
                Street13Stagger36(dt);
                Pose94();
                Street13Scene32(dt);
                Exit125Late();
            }
            Street13HudClock(dt);
        }
        partial void PlayInput(float dt,ref float gas,ref float turn,ref bool handbrake,ref bool run){
            // Give the stick the step that crosses the deadline, even at low frame rates.
            if(Street13Hit36&&m10Time+dt>=m10Length-.00001f){
                // A residual shove would steer the next stride toward the blow.
                m10State=M10.Ground;m10Time=0;m10Vel=default;
            }
            Input81();
            if(event81!=null){gas=turn=0;run=false;return;}
            Heat21Input(ref gas,ref turn,ref run);
            Shelter28Input(ref gas,ref turn,ref run);
            if(exit94>0&&walking){gas=turn=0;run=false;}
            if(!street13On||aboard14||street13Outcome==0)return;
            gas=turn=0;handbrake=true;run=false;
        }
        partial void PlayReset(){
            Shelter28Reset();
            StopEvent81();
            exit94=escape94=0;forceSide94=0;
            if(!street13On)return;
            if(!coop16On||rage27Guest==null||!Coop29Keeps(Rage27Target))Rage27Reset();
            Street13PoliceClear();
            Street13FightClear(coop16On);
            Guns27Clear();
            Factions28Reset();
            street13LastSeen=player;
            Heat21Reset();          // after it: a report delivered now keeps the place of the crime
            Street13Watch();
            street13WasWalking=walking;
        }
        partial void PlayDispose(){
            Gfx15PlayDispose();              // a hook has one owner; Gfx15.cs needs this one too
            Shelter28Dispose();
            Wreck31Dispose();Street13CarsDispose();
            Street13FightDispose();
            Knife20Dispose();
            Guns27Dispose();
            Street13Release32();
            Street13PoliceDispose();
            Heat21Dispose();
            Street13HudDispose();
            Factions28Dispose();
            street13On=false;
        }

        // ------------------------------------------------------------ harm
        // Forget everything that happened before now.
        void Street13Watch(){
            street13SeenImpacts=crash8Impacts;street13SeenKnocks=m10Knocks;street13SeenStaggers=m10Staggers;
            street13SeenFall=m10LastLandFall;street13LastSpeed=speed;
        }
        static string BlowCause76(int how)=>how switch{
            3=>"stabbed",4=>"runover",5 or >=36 and <=41=>"shot",_=>null
        };
        void Street13Hurt(float amount,string cause76=null){
            if(amount<=0||Cine132Safe||Coop16Harm(amount)||street13Outcome!=0||Switch30Protected)return;
            float before76=street13Health;
            street13Health=Mathf.Max(0,street13Health-amount*Street13Tough);
            if(!Valley.Headless&&before76>street13Health){
                var at76=walker&&walking?walker.position+Vector3.up*1.4f:data.World(player,1.4f);
                PlayerBody76(street13Health<=0?"dying":cause76??(before76-street13Health>Guns27Fist?"hard":"light"),at76);
            }
            street13Calm=0;street13Flash=.5f;
        }
        void Street13Blow32(float amount,float bearing,int how76=0){
            // Forwarded harm is felt only by the recipient of C16Hurt.
            if(coop29Away){
                Coop29HurtPlayer(Coop29Quarry,amount*Street13Tough,6,255,bearing,false);
                return;
            }
            float before=street13Health;
            Street13Hurt(amount,BlowCause76(how76));
            if(street13Health<before&&!coop16ServerOn)
                Coop29Felt(new Coop29Hurt{amount=amount,yaw=bearing,by=255,seat=Coop16Me,how=how76});
        }
        Vector3 hitLeft36,hitRight36;
        bool hitPlanted36;
        bool Street13Hit36=>Move10Active&&m10State==M10.Stagger&&m10Length==.26f;

        Vector3 Street13Plant36(BodySide leg){
            // Catch a running foot under the hip instead of freezing it mid-stride.
            var stance=walker.position+walker.right*(leg.sign*.12f);
            var offset=Vector3.ProjectOnPlane(leg.ankle.position-stance,Vector3.up);
            var foot=stance+Vector3.ClampMagnitude(offset,.15f);
            foot.y=FootSurface(foot)+leg.heelHeight+.005f;
            return foot;
        }
        void Street13Stagger36(float dt){
            // Coop29Felt owns the impulse and recovery. Cars and falls have longer clips.
            if(street13Outcome!=0||!Street13Hit36||walker==null||!walker.gameObject.activeSelf||activePerson==null){
                hitPlanted36=false;return;
            }
            if(dt<=0)return;
            var rig=activePerson;
            if(!hitPlanted36||m10Time<dt){
                hitLeft36=Street13Plant36(rig.left);
                hitRight36=Street13Plant36(rig.right);
                hitPlanted36=true;
            }
            rig.pelvis.position-=Vector3.up*Mathf.Max(Folk9Drop(rig.left,hitLeft36),Folk9Drop(rig.right,hitRight36));
            Move10Foot(rig,rig.left,hitLeft36,0);
            Move10Foot(rig,rig.right,hitRight36,0);
            // Tilt with the shove and let the near shoulder turn away from contact.
            var away=new Vector3(m10Vel.x,0,-m10Vel.y).normalized;
            float weight=Mathf.SmoothStep(0,1,(m10Time+dt)/.065f)*Mathf.SmoothStep(1,0,(m10Time-.065f)/.195f);
            float twist=Vector3.Dot(away,walker.right)*18-Vector3.Dot(away,walker.forward)*8;
            rig.spine.rotation=Quaternion.AngleAxis(16*weight,Vector3.Cross(Vector3.up,away))*
                Quaternion.AngleAxis(twist*weight,Vector3.up)*rig.spine.rotation;
        }
        void Street13Damage(float dt){
            // Hard crashes, at the wheel.
            if(Crash8On){
                if(crash8Impacts!=street13SeenImpacts&&!walking&&crash8LastDv>Street13CrashFree)
                    Street13Hurt((crash8LastDv-Street13CrashFree)*Street13CrashPerSpeed);
            }else if(!walking&&Mathf.Abs(street13LastSpeed)-Mathf.Abs(speed)>9)
                Street13Hurt((Mathf.Abs(street13LastSpeed)-Mathf.Abs(speed)-Street13CrashFree)*Street13CrashPerSpeed);
            // On foot: cars and falls, read off the walker (Move10).
            if(walking){
                if(m10Knocks>street13SeenKnocks)
                    Street13Hurt(m10LastKnock=="car"?Mathf.Clamp(m10LastHit*Street13CarHitPerSpeed,8,60):
                        m10LastKnock=="fall"?Street13FallKnockOut:0,m10LastKnock=="car"?"runover":"landing");
                if(m10Staggers>street13SeenStaggers)Street13Hurt(Mathf.Clamp(m10LastHit*Street13CarHitPerSpeed,8,60),"runover");
                if(m10LastLandFall!=street13SeenFall&&m10LastLandFall>Street13FallFree)
                    Street13Hurt((m10LastLandFall-Street13FallFree)*Street13FallPerMetre,"landing");
            }
            Street13Watch();
            street13Calm+=dt;
            if(street13Calm>Street13RecoverAfter&&street13Health<Street13RecoverTo&&street13Health>0)
                street13Health=Mathf.Min(Street13RecoverTo,street13Health+Street13RecoverRate*dt);
            if(street13Health<=0)Street13Begin(1);
        }

        // ------------------------------------------------------------ crimes
        bool Street13Witnessed(Vector2 at,int victim){
            if(Heat21OfficerSees(at))return true;
            const float near=Street13WitnessPerson*Street13WitnessPerson;
            if(folkReady){
                for(int i=0;i<folks.Length;i++){
                    var f=folks[i];
                    if(f.alive&&(f.id&65535)!=victim&&f.rag==null&&f.coop29Down<=0&&!Guns27Dead(f)&&!Factions28Member(f)&&(f.map-at).sqrMagnitude<near&&Street13Line(f.map,at))return true;
                }
                return false;
            }
            for(int i=0;i<Valley.WalkerCount;i++)if((Valley.Walkers[i].map-at).sqrMagnitude<near)return true;
            return false;
        }
        // weight: how much it adds. least: the level it raises to at once. victim: a folk id that cannot be its own witness.
        void Street13Crime(float weight,float least,int victim=-1){
            if(coop29Quiet)return;
            if(Feet13&&victim>=0&&Rage27Pursuer(victim))return;
            if(victim>=0)victim&=65535;
            if(Coop16Crime(weight,least,victim)||street13Outcome!=0||!Street13Witnessed(player,victim)||Heat21Report(weight,least,victim))return;
            street13Heat=Mathf.Min(5.5f,Mathf.Max(street13Heat+weight,least));
            int stars=Mathf.Min(5,Mathf.FloorToInt(street13Heat));
            street13Hidden=0;street13Changed=false;
            if(stars>street13Stars){
                if(street13Stars==0){street13LastSeen=player;street13Searching=false;}
                street13Stars=stars;
            }
        }

        // ------------------------------------------------------------ knocked out, arrested
        Street13Officer arrestOfficer32;
        Vector3 arrestAt32;
        Quaternion arrestTurn32;
        bool arrestShot32;
        double outcomeStart36;
        bool outcomeSkip36;

        Vector3 vehicle97,half97;
        Quaternion rotation97;
        bool Clear97(Vector3 eye,Vector3 target){
            const float radius=.105f;
            var delta=target-eye;
            float length=delta.magnitude;
            var dir=delta.normalized;
            if(Physics.CheckSphere(eye,radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||
               Physics.SphereCast(eye,radius,dir,out _,length,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return false;
            // Fleet bodies and streamed trees can be visible without a collider.
            if(exit94>0){
                var inv=Quaternion.Inverse(rotation97);
                var box=new Bounds(Vector3.up*half97.y,2*(half97+Vector3.one*radius));
                var ray=new Ray(inv*(eye-vehicle97),inv*dir);
                if(box.Contains(ray.origin)||box.IntersectRay(ray,out float t)&&t<=length)return false;
            }
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(s.dead||s.y1<Mathf.Min(eye.y,target.y)-radius||s.y0>Mathf.Max(eye.y,target.y)+radius)continue;
                var x=s.circle?Vector2.right:s.axis;
                var z=new Vector2(-x.y,x.x);
                var p=Move10Map(eye)-s.c;var v=Move10Map(dir);
                var ray=new Ray(new Vector3(Vector2.Dot(p,x),eye.y,Vector2.Dot(p,z)),
                    new Vector3(Vector2.Dot(v,x),dir.y,Vector2.Dot(v,z)));
                var size=new Vector3(s.circle?s.r:s.hx,(s.y1-s.y0)*.5f,s.circle?s.r:s.hz);
                var box=new Bounds(Vector3.up*((s.y0+s.y1)*.5f),2*(size+Vector3.one*radius));
                if(box.Contains(ray.origin)||box.IntersectRay(ray,out float t)&&t<=length)return false;
            }
            return true;
        }
        void Street13Frame32(){
            if(!Feet13||walker==null||activePerson==null||shotCamera)return;
            Move10LimpDrop();
            onFootView=false;
            m10Vel=default;
            arrestTurn32=exit94>0?rotation97:Quaternion.Euler(0,bodyAngle*Mathf.Rad2Deg,0);
            arrestShot32=true;
        }
        void Frame97(CastRig driverRig,CastRig officerRig){
            var center=(walker.position+arrestAt32)*.5f+Vector3.up*1.1f;
            var side=arrestTurn32*Vector3.right;
            if(exit94>0){
                side=rotation97*Vector3.right;
                if(Vector3.Dot(center-vehicle97,side)<0)side=-side;
            }
            Move10Gather(player,6);
            var eye=center;
            float best=0;
            var head=driverRig.head.position;var cap=officerRig.head.position;
            var knee=driverRig.left.knee.position;var leg=officerRig.left.knee.position;
            // Prefer a broadside view. A blocked angle can still work closer in.
            for(int i=0;i<3;i++){
                float angle=i==0?0:i==1?38:-38;
                var ray=exit94<=0&&i==1?-side:Quaternion.AngleAxis(angle,Vector3.up)*side;
                for(float d=3.65f;d>best&&d>=1;d-=.25f){
                    var candidate=center+ray*d+Vector3.up*.24f;
                    if(!Clear97(candidate,head)||!Clear97(candidate,cap)||!Clear97(candidate,knee)||!Clear97(candidate,leg))continue;
                    eye=candidate;best=d;break;
                }
            }
            if(best==0)return;
            HoldCamera(eye,center,Mathf.Clamp(2*Mathf.Atan(1.12f/Mathf.Max(1,best-.25f))*Mathf.Rad2Deg,37,88));
            lens.transform.SetPositionAndRotation(shotEye,shotRotation);
            lens.fieldOfView=shotFov;
        }
        void Street13Scene32(float dt){
            if(street13Outcome==0||street13Moved)return;
            if(street13Outcome==1){
                // Keep the existing ragdoll tracking shot.
                if(!shotCamera)lens.fieldOfView=Mathf.SmoothStep(58,46,street13OutcomeClock/Street13FadeStart32);
                return;
            }
            if(!arrestShot32||dt<=0||activePerson==null)return;
            if(!walker.gameObject.activeSelf){
                walker.gameObject.SetActive(true);
                activePerson.idle.Apply(idleTime/activePerson.idle.duration);
            }
            var rig=activePerson;
            Life21Upper arms=default;
            arms.Capture(rig);
            Life21Gesture(rig,rig.left,Life21Pose.HandsUp,rig.stature,0);
            Life21Gesture(rig,rig.right,Life21Pose.HandsUp,rig.stature,0);
            arms.Blend(rig,Mathf.SmoothStep(0,1,street13OutcomeClock/.32f));
            // The host may already have dismissed the arresting officer on a guest.
            // Borrow only a visual. Never move the officer's chase position.
            Street13Officer spare=null,nearest=null;
            float best=9;
            foreach(var o in street13Officers){
                if(o==null||o.rag!=null||o.guns27Dead||o.coop29Down>0)continue;
                if(!o.on){spare??=o;continue;}
                float distance=(o.map-player).sqrMagnitude;
                if(distance<best){best=distance;nearest=o;}
            }
            var officer=nearest??spare;
            if(arrestOfficer32!=officer)Street13Return32();
            if(officer==null)return;
            arrestOfficer32=officer;
            var uniform=officer.rig;
            if(!uniform.body.gameObject.activeSelf)uniform.body.gameObject.SetActive(true);
            uniform.body.localScale=Vector3.one;
            if(!shotCamera)arrestAt32=walker.position-arrestTurn32*Vector3.forward*.82f;
            uniform.body.SetPositionAndRotation(arrestAt32,arrestTurn32);
            uniform.idle.Apply(street13OutcomeClock/uniform.idle.duration);
            Plant97(uniform,true,true,true);
            Plant97(rig,true,true,false);
            if(!shotCamera)Frame97(rig,uniform);
        }
        void Street13Return32(){
            var o=arrestOfficer32;
            arrestOfficer32=null;
            if(o==null||o.rig.body==null)return;
            if(!o.on)o.rig.body.gameObject.SetActive(false);
            else if(o.rag==null&&!o.guns27Dead)Street13Stand(o,0);
        }
        void Street13Release32(){
            if(!arrestShot32)return;
            Street13Return32();
            ReleaseCamera();
            arrestShot32=false;
        }
        bool checkpoint72;
        void Street13Begin(int outcome){
            if(Cine132Safe||Coop16Arrested(outcome)||street13Outcome!=0)return;
            if(active72&&!coop29Away)return;
            checkpoint72=Missions13OnJob;
            Window16Shut();
            street13Outcome=outcome;street13OutcomeClock=0;street13Moved=false;
            outcomeStart36=Coop16Now;outcomeSkip36=false;
            if(!Life21Dedicated&&outcome==2)Street13Frame32();
            if(outcome==1){street13KnockOuts++;Coop16KnockedOut();}else{street13Arrests++;if(coop16Client)Coop29SendOutcome(2);}
            if(!walking){speed=0;cruise=false;ParkPhysics();}
        }
        void Street13OutcomeStep(float dt){
            // Online, use the same real seconds as the host's coop29OutUntil.
            street13OutcomeClock=coop16On?(float)(Coop16Now-outcomeStart36):street13OutcomeClock+dt;
            if(!Life21Dedicated&&!outcomeSkip36&&street13OutcomeClock>=1&&page==0&&Switch30Any()){
                // Not in the first second: whoever goes down in a fight is still hammering the buttons.
                // A local skip can hide the shot, but can't advance the other players' clocks.
                outcomeSkip36=true;
                if(!coop16On)street13OutcomeClock=Mathf.Max(street13OutcomeClock,Street13OutcomeTime-1.2f);
            }
            // A resting doll must not start getting up before the clinic cut.
            if(street13Outcome==1&&Move10Limp)m10Down=0;
            if(!street13Moved&&street13OutcomeClock>=Street13MoveAt){
                street13Moved=true;
                Street13Release32();
                if(street13Outcome==1){
                    int lost=Mathf.Min(Street13KoMost,Mathf.RoundToInt(StreetCash*Street13KoShare));
                    StreetPay(-lost,"clinic");
                    if(m10Doll!=null)Restore80(m10Doll);
                    Street13Wake(Street13Nearest(street13Clinics));
                    street13Health=Street13MaxHealth;
                }else{
                    StreetPay(-Heat21Fine(Street13ArrestPerStar*Mathf.Max(1,street13Stars)),"fine");
                    Street13Wake(Street13Nearest(street13Stations));
                    bool gaveUp=heat21Gave;          // Heat21Woke clears it
                    Heat21Woke();
                    Guns27Arrested();
                    if(!gaveUp)Arms29Take(2,Arms29.FirstGun-1);
                    street13Health=Mathf.Max(street13Health,Street13RecoverTo);
                }
                StreetSetStars(0);
                if(use72&&!coop29Away&&!checkpoint72&&!Missions13OnJob&&missions13FadeLeft<=0&&Time.unscaledTime>=heist29RetryAt)Begin72(false,false);
            }
            if(street13OutcomeClock>=Street13OutcomeTime)street13Outcome=0;
        }
        Vector2 Street13Nearest(Vector2[] places){
            var best=places[0];
            foreach(var p in places)if((p-player).sqrMagnitude<(best-player).sqrMagnitude)best=p;
            return best;
        }
        // On foot outside a place. The player's own car stays where it was.
        void Street13Wake(Vector2 place){
            Move10LimpDrop();
            Vector2 own;float ownFacing;Overpasses.Deck ownDeck;
            if(street13Other){
                if(walking)Street13Leave(parked,parkedHeading,parkFloor);
                else Street13Leave(player,heading,floor);
                own=parked;ownFacing=parkedHeading;ownDeck=parkFloor;
            }else if(walking){own=parked;ownFacing=parkedHeading;ownDeck=parkFloor;}
            else{own=player;ownFacing=heading;ownDeck=floor;}
            street13Bat=false;
            Knife20Sheath();
            var road=data.Snap(place);
            Place(road,0);
            if(SidewalkNear(player,out var walk)&&!town.Blocked(walk,.3f))player=walk;
            else if(RoadNear(player,out var match)){
                var across=Direction(match.heading+Mathf.PI*.5f)*(match.width+.8f);
                if(!town.Blocked(player+across,.3f))player+=across;
            }
            walking=true;lastPose=player;speed=gaze=pitch=0;
            parked=own;parkedHeading=ownFacing;parkFloor=ownDeck;
            Pose(1);
            street13WasWalking=true;
            Street13Watch();
        }
    }
}
