using UnityEngine;
using static Amherst.WorldData;

// The other people with guns: officers, and the few townspeople who carry one out of sight.
// Which townspeople carry is fixed by their number. Nothing about them shows it.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Guns27CopNear=5,Guns27CopFar=25,Guns27CopEvery=1.4f,Guns27CopWarn=1.6f,Guns27CopHarm=9,Guns27CopSees=40;
        const float Guns27CopChanceNear=.75f,Guns27CopChanceFar=.25f,Guns27CopSpeedMiss=.35f,Guns27Remembers=20;
        const float Guns27CarryShare=.04f,Guns27DrawShare=.6f,Guns27DrawTime=1,Guns27ShotGap=.8f,Guns27ArmedHarm=7,
            Guns27ArmedChance=.35f,Guns27ArmedFar=25,Guns27ArmedRest=10,Guns27WaitUp=25,Guns27ArmedWaits=5;
        const float Guns27SchoolZone=150;
        // Schools (map metres) and how far each building reaches from its middle.
        static readonly Vector3[] guns27Schools={new Vector3(189,1033,90),new Vector3(375,612,70),new Vector3(157,300,55),
            new Vector3(1343,1624,55),new Vector3(-207,4744,55),
            // Hadley: the charter school's two addresses, then the elementary school.
            new Vector3(-2553,2486,105),new Vector3(-3545,4131,60),new Vector3(-5840,4184,100),
            // Hatfield: Smith Academy, where the map has its building, and the elementary school.
            new Vector3(-7054,1600,60),new Vector3(-7031,2219,80)};

        // state: 0 none, 1 about to (waiting to get up), 2 drawing, 3 firing, 4 running off
        struct Guns27Armed { public int slot,id,state,shots,foe;public float clock; }
        Guns27Armed guns27Shooter=new Guns27Armed{slot=-1};
        readonly int[] guns27Disarmed=new int[32];
        int guns27DisarmedAt,guns27Provocations,guns27ArmedShots,guns27CopShots;
#if AMHERST_TESTS
        bool guns27Sure;                     // the test: whoever is armed and provoked draws
#endif

        // The pursuer calls this (Rage27.cs). True: this one has a gun and takes it from here.
        internal bool Guns27Draws(int slot){
            if(!Guns27Provoke(slot))return false;
            if(coop16On&&rage27Guest!=null)guns27Shooter.foe=rage27Peer;
            return true;
        }

        static bool Guns27Carries(int id)=>Valley.Hash01(id,9127)<Guns27CarryShare;
        bool Guns27Armed1(int slot,Folk f){
            if(!Guns27Carries(f.id)||Guns27Spared(slot,f)||Guns27Dead(f))return false;
            foreach(int id in guns27Disarmed)if(id==f.id)return false;
            return true;
        }
        bool Guns27NoDraw(Vector2 map){
            var district=DistrictOf(map);
            if(district==Valley.District.Campus||district==Valley.District.College)return true;
            foreach(var s in guns27Schools)
                if((map-new Vector2(s.x,s.y)).sqrMagnitude<(Guns27SchoolZone+s.z)*(Guns27SchoolZone+s.z))return true;
            return false;
        }
        // Struck, robbed of their car, or already after the player.
        bool Guns27Provoke(int slot){
            if(!Guns27Live||!folkReady||guns27Shooter.state!=0||(uint)slot>=folks.Length)return false;
            var f=folks[slot];
            if(!f.alive||!Guns27Armed1(slot,f))return false;
            float roll=Valley.Hash01(f.id*31+(++guns27Provocations),431);
#if AMHERST_TESTS
            if(guns27Sure)roll=0;
#endif
            if(roll>=Guns27DrawShare)return false;
            if(Guns27NoDraw(f.map)){
                if(f.rag==null){Street13Flee(f,f.map-player,player);f.flee=Guns27RunTime;}
                return false;
            }
            guns27Shooter=new Guns27Armed{slot=slot,id=f.id,foe=Coop29Actor,state=1,shots=3+Valley.HashInt(f.id+guns27Provocations,3)};
            return true;
        }
        void Guns27Robbed(int slot)=>Guns27Provoke(slot);
        // Down or dead: the gun is on the pavement.
        void Guns27ShooterDown(int slot,int id){
            if(guns27Shooter.state<2||guns27Shooter.slot!=slot||guns27Shooter.id!=id)return;
            Guns27DropAt(folks[slot].map,Guns27FolkRounds);
            guns27Disarmed[guns27DisarmedAt++%guns27Disarmed.Length]=id;
            Guns27Release();
        }
        // Whoever was held still for drawing or firing walks on.
        void Guns27Release(){
            var s=guns27Shooter;
            if((s.state==2||s.state==3)&&folkReady&&(uint)s.slot<folks.Length&&folks[s.slot].alive&&folks[s.slot].id==s.id)folks[s.slot].pinned=false;
            guns27Shooter=new Guns27Armed{slot=-1};
        }
        void Guns27ShooterTick(float dt){
            ref var s=ref guns27Shooter;
            if(s.state==0)return;
            var f=folkReady&&(uint)s.slot<folks.Length?folks[s.slot]:null;
            if(f==null||!f.alive||f.id!=s.id){Guns27Release();return;}
            if(HeldFolk81(f))return;
            s.clock+=dt;
            if(f.rag!=null||f.coop29Down>0){
                if(s.state>=2)Guns27ShooterDown(s.slot,s.id);
                else if(s.clock>Guns27WaitUp)s=new Guns27Armed{slot=-1};
                return;
            }
            var to=player-f.map;float d=to.magnitude;
            if(s.state==4){
                if(s.clock>Guns27ArmedRest)s=new Guns27Armed{slot=-1};
                return;
            }
            if(s.state==1){
                if(Guns27NoDraw(f.map)){Guns27RunsOff(f,to);return;}
                s.state=2;s.clock=0;
                for(int i=0;i<street13People.Length;i++)
                    if(street13People[i].mode!=0&&street13People[i].slot==s.slot&&street13People[i].id==s.id)street13People[i]=default;
                Rag10Free(f);
                Fx76("slide",data.World(f.map,f.lift+1.2f*f.scale),.8f);
            }
            if(d>Guns27ArmedFar||!Feet13||street13Outcome!=0||Guns27NoDraw(f.map)){Guns27RunsOff(f,to);return;}
            f.pinned=true;f.flee=f.gawk=0;f.pace=0;f.vel=default;f.act=Doing.None;f.state=FolkState.Standing;
            f.heading=f.want=FolkTurn(f.heading,Heading(to),8*dt);
            if(s.state==2){if(s.clock>=Guns27DrawTime){s.state=3;s.clock=Guns27ShotGap;}return;}
            if(s.clock<Guns27ShotGap)return;
            // No shot through a house or a car; kept from the player too long, they give it up.
            if(!Guns27Sight(data.World(f.map,f.lift+1.38f*f.scale),Guns27Chest(player,PlayerSize))){if(s.clock>Guns27ArmedWaits)Guns27RunsOff(f,to);return;}
            s.clock=0;s.shots--;guns27ArmedShots++;
            Guns27Fired(data.World(f.map,f.lift+1.38f*f.scale),f.map,Guns27ArmedChance*Mathf.Lerp(1.2f,.4f,d/Guns27ArmedFar),Guns27ArmedHarm,2,f.id&65535);
            if(s.shots<=0)Guns27RunsOff(f,to);
        }
        void Guns27RunsOff(Folk f,Vector2 toPlayer){
            Street13Flee(f,-toPlayer,player);f.flee=Guns27RunTime;
            guns27Shooter.state=4;guns27Shooter.clock=0;
        }
        // Somebody else's shot at the player.
        void Guns27Fired(Vector3 muzzle,Vector2 from,float chance,float harm,int shooter,int index,int row81=7){
            if(coop16On&&Coop29Safe(Coop29Actor))return;
            Coop29ReportGun(muzzle,player,shooter,index,row81);
            chance/=1+(Coop29Guest!=null?Mathf.Abs(Pace13):guns27Speed)*Guns27CopSpeedMiss;
            if(Valley.Hash01(++guns27Serial,2713)<chance){
                if(coop16On)Coop29HurtPlayer(Coop29Actor,harm,5,255,Heading(player-from),false);
                else Street13Blow32(harm/Street13Tough,Heading(player-from),5);
                return;
            }
            if(coop16ServerOn)return;
            // Past the ear and into the pavement.
            var miss=player+Direction(Valley.Hash01(guns27Serial,2719)*Mathf.PI*2)*.8f;
            var at76=data.World(miss,town.WalkLift(miss)+.05f);
            Fx76("pass",at76+Vector3.up*1.45f);
            BulletSound76(new Guns27Hit{point=at76,kind=4},(at76-muzzle).normalized);
            Knife20EmitPuffs(at76,2,3);
        }
        void Coop29ReportGun(Vector3 muzzle,Vector2 to,int shooter,int index,int row81=7){
            if(!coop16On||coop16Client){
                Guns27Flash(muzzle);
                if(row81==Arms29.Carbine81)OfficerReport81(index,muzzle);else Report76(row81,muzzle);
                if(!coop16Client||shooter!=2||coop29Keeper!=Coop16Me)return;
            }
            var line=Guns27Chest(to,1)-muzzle;
            Coop29Broadcast(new Coop29Fired{shooter=shooter,index=index,weapon=Arms29.Rows[row81].wire,seq=coop16Client?coop29Serial:0,x=muzzle.x,y=muzzle.y,z=muzzle.z,
                yaw=Coop29Azimuth(line),pitch=Coop29Elevation(line),distance=Mathf.RoundToInt(line.magnitude*100)});
        }
        bool Weapon86(float distance){
            bool swing=coop29Away?Coop29Guest.pose.pose is 3 or 4:
                street13Swing>=0&&(Knife20Drawn||Arms29Tool||street13Bat);
            return swing||Guns27Out&&distance<Guns27CopSees||Valley.Time-guns27FiredAt<Guns27Remembers;
        }
        // An officer on foot (Street13Walk). True: they stand and fire, nothing else this frame.
        bool Guns27Officer(Street13Officer o,float dt,Vector2 to,float d){
            o.guns27Cool-=dt;
            if(!Guns27Live||heat21Give==2){o.guns27Drawn=false;return false;}
            // Somebody else is shooting: that comes first.
            if(OfficerShooter81(o,out var f)){
                if(HeldFolk81(f))return false;
                var at=f.map-o.map;
                if(o.carbine81)return FireCarbine81(o,dt,f.map,f.scale,f);
                o.guns27Drawn=true;o.arrest=0;
                o.heading=FolkTurn(o.heading,Heading(at),8*dt);
                Street13Stand(o,0);
                if(o.guns27Cool<=0){
                    o.guns27Cool=Guns27CopEvery;guns27CopShots++;
                    var muzzle=data.World(o.map,town.WalkLift(o.map)+1.4f*o.rig.stature);
                    Coop29ReportGun(muzzle,f.map,1,System.Array.IndexOf(street13Officers,o));
                    if(Valley.Hash01(++guns27Serial,2729)<.55f)Guns27Harm(guns27Shooter.slot,Guns27Body,false,default,"shot");
                }
                return true;
            }
            if(Bitten81(Coop29Quarry))return false;
            bool armed=Weapon86(d);
            if(!Feet13&&street13Stars<4||street13Outcome!=0||!Police30.Draw(street13Stars,armed,Heat21Attacked||!Quiet65)){
                o.guns27Drawn=o.guns27Warned=false;return false;
            }
            o.guns27Drawn=!o.carbine81;
            // Running alone warrants a drawn pistol, never a shot.
            if(street13Stars<Guns27OfficerStars&&!armed){o.guns27Warned=false;return false;}
            if(d<Guns27CopNear||d>Guns27CopFar)return false;
            if(coop29Away&&Coop29Host&&Coop29Keeper(Coop29Actor)!=255){
                if(!Coop29Clear(Coop29Actor,2,System.Array.IndexOf(street13Officers,o)))return false;
            }else if(!Guns27Sight(Guns27Chest(o.map,o.rig.stature),Guns27Chest(player,PlayerSize)))return false;
            if(o.carbine81)return FireCarbine81(o,dt,player,PlayerSize,null);
            o.arrest=0;
            o.heading=FolkTurn(o.heading,Heading(to),8*dt);
            Street13Stand(o,0);
            if(!o.guns27Warned){
                o.guns27Warned=true;o.guns27Cool=Guns27CopWarn;
                FootWarn76(o);
            }else if(o.guns27Cool<=0){
                o.guns27Cool=Guns27CopEvery*(.85f+.3f*Valley.Hash01(++guns27Serial,2731));guns27CopShots++;
                if(!coop16On||!Coop29Safe(Coop29Actor))FootShot76(o);
                Guns27Fired(data.World(o.map,town.WalkLift(o.map)+1.4f*o.rig.stature),o.map,
                    Mathf.Lerp(Guns27CopChanceNear,Guns27CopChanceFar,Mathf.InverseLerp(Guns27CopNear,Guns27CopFar,d)),Guns27CopHarm,1,System.Array.IndexOf(street13Officers,o));
            }
            return true;
        }
    }
}
