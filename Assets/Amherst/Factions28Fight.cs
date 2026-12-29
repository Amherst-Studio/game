using UnityEngine;
using static Amherst.WorldData;

// Factions28: the fight.
// The host runs it: who joins, where they stand, when they swing, what a hit does, when it ends.
// The machine that owns a fist, a bat or a car finds the hit and the fault; a guest sends them
// (Factions28Net.cs). Moving goes through Factions28Walk; only the members with the role Attack,
// Wait, Pistol or Cover are ours. An exception here switches off Factions28 only.
// The fight has its own clock, advanced by the dt of Factions28FightTick and by nothing else.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        // factions28-brawl begin
        // Numbers and decisions of the fight, free of Unity objects: _builds/factions28/fight runs them.
        static class Factions28Brawl{
            // 90 points to knock out. All blows count toward lethal damage.
            public const float Full=90,Fist=13,ThirdFist=25,Bat=30,Knife=13,CarSoft=20,Bullet=40,Head=100,Deadly=100;
            public const float CarKnock=6;                               // m/s: faster knocks out
            public const float Block=.3f,BlockShare=.5f,SurrenderUnder=25,SurrenderShare=.4f;
            // on a player: Street13Hurt takes .4 of these. Pistol and car thump are what arrives.
            public const float PlayerFist=10,PlayerBat=16,PlayerPistol=7,PlayerThump=1;
            // They hit harder back: on somebody with a weapon in hand, or who has just struck one of them.
            public const float AgainstArmed=2.55f,AgainstFighter=2.1f,FighterFor=4;
            // Two or more attackers counter an armed player every second at 3.8x.
            // Alone they keep the 1.4-second rhythm and 2.55x damage.
            public const float ArmedEvery=1f,ArmedGroup=3.8f;
            public const float WindUp=.45f,Every=1.4f,HitGap=.45f,Stagger=.4f,StartReach=1.4f,Reach=1.5f,Close=1.15f,SeenFor=2;
            public const float JoinReach=30,Ring=3.75f,PlaceFor=.5f,Back=15;
            public const float HurtUnder=25;
            public const int Attackers=3,AttackersHurt=2,Join=5,Lying=3;
            public const float Down=12,Fall=4;
            public const float Run=3.3f,Walk=1.4f,Saddle=1.5f;          // m/s: a slower rider is hit like anybody on foot
            public const float PistolNear=9,PistolFar=16,PistolMost=90,Draw=1,ShotEvery=1.2f,Pause=6,ChanceNear=.3f,ChanceFar=.08f;
            public const int Shots=5;

            public static float Damage(Faction28Hit how)=>
                how==Faction28Hit.Fist?Fist:how==Faction28Hit.ThirdFist?ThirdFist:how==Faction28Hit.Bat?Bat:
                how==Faction28Hit.Knife?Knife:how==Faction28Hit.Bullet?Bullet:how==Faction28Hit.Head?Head:how==Faction28Hit.Car?CarSoft:0;
            // Only the first and second punch can be blocked, by someone who is guarding. roll: 0..1.
            public static bool Blocks(Faction28Hit how,bool guarding,float roll)=>guarding&&how==Faction28Hit.Fist&&roll<Block;
            public static bool Surrenders(float health,float roll)=>health>0&&health<SurrenderUnder&&roll<SurrenderShare;
            public static float Blow(bool bat,bool armed,bool fighting,bool support)=>
                (bat?PlayerBat:PlayerFist)*(armed?(support?ArmedGroup:AgainstArmed):fighting?AgainstFighter:1);
            public static int Breaks(int joined)=>(2*joined+2)/3;         // two thirds, rounded up
            public static int AttackersFor(float health)=>health<HurtUnder?AttackersHurt:Attackers;
            // A swing started now lands after WindUp. nextLand keeps two hits on one player HitGap apart.
            public static bool MaySwing(float now,float nextLand)=>now+WindUp>=nextLand;
            public static float Chance(float metres){
                float t=(metres-10)/80;t=t<0?0:t>1?1:t;
                return ChanceNear+(ChanceFar-ChanceNear)*t;
            }
        }
        // factions28-brawl end

        // ------------------------------------------------------------ the yards, as the fight needs them (DESIGN.md, section 2)
        static readonly Vector2[] factions28FightCentre={new Vector2(-2068,4548),new Vector2(-1960,-5312)};
        static readonly Vector2[] factions28FightU={new Vector2(.848f,-.530f),new Vector2(.604f,-.797f)};
        static readonly Vector2[] factions28FightV={new Vector2(.530f,.848f),new Vector2(-.797f,-.604f)};
        static readonly Vector2[][] factions28FightCover={                   // a along the road, b toward it
            new[]{new Vector2(-2,-7),new Vector2(-10,-8)},
            new[]{new Vector2(-4.5f,7),new Vector2(-1.5f,7),new Vector2(1.5f,7),new Vector2(4.5f,7),new Vector2(-10,-4),new Vector2(6.1f,-6)}};
        static readonly float[] factions28FightRing={.785f,-.785f,2.356f,-2.356f,3.142f};   // waiting places round a player
        static readonly float[] factions28FightFront={0,.95f,-.95f,.5f,-.5f,1.35f,-1.35f};     // attacking places, all in view
        static bool Factions28FightBat(int member)=>member==4||member==9;
        static bool Factions28FightGun(int member)=>member==2||member==8;

        Vector2 Factions28FightAt(int y,Vector2 ab)=>factions28FightCentre[y]+factions28FightU[y]*ab.x+factions28FightV[y]*ab.y;
        // Metres outside the trespass rectangle, 48 x 40 square to the map (as the rules have it); 0 inside.
        float Factions28FightOutside(Vector2 p,int y){
            var rel=p-factions28FightCentre[y];
            float a=Mathf.Max(0,Mathf.Abs(rel.x)-24),b=Mathf.Max(0,Mathf.Abs(rel.y)-20);
            return Mathf.Sqrt(a*a+b*b);
        }

        // ------------------------------------------------------------ state
        sealed class Factions28Fighter{
            public float cool,wind,stagger,floor,draw,shotIn,thump;
            public float hurtAt=-99,frontAt=-99,spokeAt=-99,touchAt=-99,carAt=-99,swingAt=-99,blowAt=-99,placeAt;
            public int place=-1,front=-1,shots,rank;
            public bool support;
            public byte seenSwing,seenBlow;public bool wasDown;
        }
        sealed class Factions28Brawling{                    // one per yard
            public bool on,dirty,gunfight,scatter;
            public float back,brokeAt,shotAt=-99,struckAt=-99,saidAt=-99,aim;
            public int joined,serial;                       // joined: bits of the six
            public Vector2 shotFrom;
        }
        readonly Factions28Fighter[] factions28Fighters=new Factions28Fighter[12];
        readonly Factions28Brawling[] factions28Brawls=new Factions28Brawling[2];
        // per player
        readonly float[] factions28FightNextLand=new float[Factions28Seats],factions28FightStand=new float[Factions28Seats],
            factions28FightPullIn=new float[Factions28Seats],factions28FightBumpAt=new float[Factions28Seats],
            factions28FightStruckAt=new float[Factions28Seats];
        readonly bool[] factions28FightKnocked=new bool[Factions28Seats];        // set by Factions28Players
        readonly bool[] factions28FightFelled=new bool[2*Factions28Seats],factions28FightDeadly=new bool[2*Factions28Seats];   // yard*seats+player
        readonly int[] factions28FightRanDown=new int[2*Factions28Seats];
        // read by others: the yard is closed while above zero (police); what was already dropped
        readonly float[] factions28FightClosed=new float[2];
        int factions28FightLoot,factions28FightLootDay=-1;
        // the own car, for the fault test, and the bikes
        readonly float[] factions28FightWhen=new float[32];
        readonly Vector2[] factions28FightWent=new Vector2[32],factions28FightWas=new Vector2[32];
        int factions28FightHead;
        float factions28FightNudgedAt=-99;
        readonly float[] factions28FightBikeHeld=new float[4];                   // guest: our own fall, until the host says
        readonly float[] factions28FightBikeSeen=new float[4];                   // host: when somebody was last near a fallen one
        readonly int[] factions28FightBikeDay=new int[4];                        // host: the game day it fell
        float factions28FightNow;                                                // the fight's clock, host
        bool factions28FightSweeping;                                            // the own car is making the fall itself (Rag10Sweep)

        bool Factions28FightOff=>Valley.Failed("factions28")||factions28Members[0]==null||factions28Fighters[0]==null;

        void Factions28FightStart(){                                           // during loading
            for(int i=0;i<factions28Fighters.Length;i++)factions28Fighters[i]=new Factions28Fighter();
            for(int y=0;y<2;y++)factions28Brawls[y]=new Factions28Brawling();
            Factions28FightForget();
        }
        void Factions28FightForget(){
            Factions28FightClearPlayers();
            System.Array.Clear(factions28FightClosed,0,2);
            System.Array.Clear(factions28FightBikeHeld,0,4);
        }
        void Factions28FightClearPlayers(){
            for(int p=0;p<Factions28Seats;p++){
                factions28FightNextLand[p]=factions28FightStand[p]=factions28FightPullIn[p]=0;
                factions28FightKnocked[p]=false;factions28FightBumpAt[p]=factions28FightStruckAt[p]=-999;
            }
            System.Array.Clear(factions28FightFelled,0,factions28FightFelled.Length);
            System.Array.Clear(factions28FightDeadly,0,factions28FightDeadly.Length);
            System.Array.Clear(factions28FightRanDown,0,factions28FightRanDown.Length);
            System.Array.Clear(factions28FightWhen,0,32);
        }
        // Any teleport of the own player. The others' fights go on; alone, nothing is left over.
        void Factions28FightReset(){
            if(factions28Fighters[0]==null)return;
            if(!coop16On){
                // They stand as before the fight (the dead stay dead): nothing would heal a forgotten one.
                for(int y=0;y<2;y++){
                    Factions28FightRelease(y);Factions28FightHeal(y);factions28Brawls[y]=new Factions28Brawling();
                }
                for(int i=0;i<12;i++)factions28Fighters[i]=new Factions28Fighter{
                    seenSwing=factions28Members[i].swing,seenBlow=factions28Members[i].blow};
                Factions28FightClearPlayers();
                return;
            }
            int me=Factions28Me;
            factions28FightNextLand[me]=0;factions28FightStand[me]=0;
            System.Array.Clear(factions28FightWhen,0,32);
            for(int i=0;i<12;i++)if(factions28Members[i]!=null&&factions28Members[i].target==me)factions28Fighters[i].wind=0;
        }
        void Factions28FightDispose(){
            Factions28FightForget();
            for(int i=0;i<12;i++)factions28Fighters[i]=null;
        }

        // The body of a member on this machine.
        Folk Factions28FightBody(Faction28Member m){
            if(!folkReady||m.slot<0||m.slot>=folks.Length)return null;
            var f=folks[m.slot];
            return f.alive&&f.faction28==m.index+1?f:null;
        }
        // The member index of a body slot, or -1.
        int Factions28FightWhose(int slot){
            if(Factions28FightOff||!folkReady||(uint)slot>=folks.Length)return -1;
            var f=folks[slot];
            return f.alive&&f.faction28>0&&f.faction28<=12?f.faction28-1:-1;
        }

        // ------------------------------------------------------------ the arms, every machine, after the bodies are posed
        void Factions28Arms(float dt){
            if(Factions28FightOff||dt<=0||!folkReady)return;
            try{
                for(int i=0;i<12;i++){
                    var m=factions28Members[i];var s=factions28Fighters[i];
                    if(m.swing!=s.seenSwing){s.seenSwing=m.swing;s.swingAt=Valley.Time;}
                    if(m.blow!=s.seenBlow){s.seenBlow=m.blow;s.blowAt=Valley.Time;}
                    var f=Factions28FightBody(m);
                    if(f==null||f.near<0||f.rag!=null||m.dead||m.down||!folkPool[f.near].steps48.visible48)continue;
                    // drawn back, and at its furthest when the hit lands (WindUp)
                    float t=(Valley.Time-s.swingAt)/(Factions28Brawl.WindUp/.65f);
                    if(t<1){
                        if(m.arm!=Faction28Arm.Bat)Street13Arm(folkPool[f.near],1+(m.swing&1),t);
                        continue;
                    }
                    t=(Valley.Time-s.blowAt)/.35f;
                    // The arm that took it. For a pistol, blow counts the shots: that arm is the looks' own.
                    if(t<1&&m.arm!=Faction28Arm.Pistol){
                        // A block used to end with the forearm still raised.
                        var rig=folkPool[f.near];
                        Life21ArmPose arm=default;arm.Capture(rig.right);
                        Street13Arm(rig,3,t*.4f);
                        arm.Blend(rig.right,Mathf.SmoothStep(0,1,(1-t)*3));
                    }
                }
            }catch(System.Exception e){Factions28Fault(e);}
        }

        // ------------------------------------------------------------ the own player's blows (hooks H8, H9)
        bool Factions28Blow(int slot,Faction28Hit how,Vector2 dir,int harm=0){
            int i=Factions28FightWhose(slot);
            if(i<0)return false;
            try{
                int strike76=how==Faction28Hit.ThirdFist?(harm==(int)Fight30StompHarm?Fight30Kick:Fight30Third)
                    :Arms29Tool?Arms29.Rows[arms29Held].how:how==Faction28Hit.Knife?3:0;
                Street13Thump(folks[slot].map,strike76);
                folks[slot].flinch=1;
                if(how==Faction28Hit.Knife)Knife20EmitPuffs(data.World(folks[slot].map,town.WalkLift(folks[slot].map)+1.15f),0,5);
                if(coop16Client)Factions28NetHit(factions28Members[i].yard,0,i,how,dir,0,true,harm);
                else Factions28Struck(i,how,Factions28Me,dir,0,true,harm);
            }catch(System.Exception e){Factions28Fault(e);}
            return true;
        }
        // Nobody in reach: a bike, or a swing just past somebody.
        bool Factions28Miss(Vector2 dir){
            if(Factions28FightOff)return false;
            try{
                float reach=Knife20Drawn?Knife20Reach:Arms29Reach;
                for(int b=0;b<factions28Bikes.Length;b++){
                    var bike=factions28Bikes[b];
                    if(bike.fallen||Factions28FightOutside(bike.map,1)>1)continue;
                    var rel=bike.map-player;
                    if(rel.sqrMagnitude>(reach+.5f)*(reach+.5f)||Vector2.Dot(rel.normalized,dir)<.2f)continue;
                    Street13Thump(bike.map);
                    Factions28FightTopple(b,Knife20Drawn?Faction28Hit.Knife:street13Bat?Faction28Hit.Bat:Faction28Hit.Fist,true);
                    return true;
                }
                int near=-1;float best=4;
                for(int i=0;i<12;i++){
                    var m=factions28Members[i];
                    if(!m.present||m.dead||m.down)continue;
                    var rel=m.map-player;float d=rel.sqrMagnitude;
                    if(d<best&&Vector2.Dot(rel.normalized,dir)>.2f){best=d;near=i;}
                }
                if(near>=0){
                    if(coop16Client)Factions28NetHit(factions28Members[near].yard,0,near,Faction28Hit.Miss,dir,0,true);
                    else Factions28Struck(near,Faction28Hit.Miss,Factions28Me,dir,0,true);
                }
            }catch(System.Exception e){Factions28Fault(e);}
            return false;          // a tyre or a pumpkin may still be there
        }
        // A bike goes over: on purpose it is an attack, otherwise a word.
        void Factions28FightTopple(int b,Faction28Hit how,bool fault){
            var bike=factions28Bikes[b];
            bike.fallen=true;
            if(coop16Client){
                factions28FightBikeHeld[b]=Valley.Time+1;
                Factions28NetHit(1,1,b,how,default,0,fault);
                return;
            }
            Factions28FightBikeFell(b,Factions28Me,fault);
        }
        // Host: the bike is down, whoever did it.
        void Factions28FightBikeFell(int b,int who,bool fault){
            var bike=factions28Bikes[b];
            bike.fallen=true;
            factions28FightBikeSeen[b]=factions28FightNow;factions28FightBikeDay[b]=missions13Day;
            var y=factions28Brawls[1];
            if(fault){y.dirty=true;y.struckAt=factions28FightNow;Factions28Provoke(1,who,true,1);}
            int speaker=Factions28FightSpeaker(1);
            if(speaker>=0)Factions28FightSay(speaker,fault?"bike":"accident");
        }

        // ------------------------------------------------------------ guns (hooks H12, H13)
        void Factions28Shot(Vector3 from,Vector3 dir,float distance){
            if(Factions28FightOff||coop16Client||!Guns27Live||Coop29Actor<0)return;
            try{
                var end=from+dir*distance;var landed=new Vector2(end.x,-end.z);
                for(int y=0;y<2;y++){
                    if((factions28FightCentre[y]-player).sqrMagnitude>160*160)continue;
                    bool near=distance<Guns27Range&&Factions28FightOutside(landed,y)<=0;
                    for(int i=y*6;i<y*6+6&&!near;i++){
                        var m=factions28Members[i];
                        if(!m.present||m.dead)continue;
                        var chest=data.World(m.map,1.2f);
                        float t=Mathf.Clamp(Vector3.Dot(chest-from,dir),0,distance);
                        near=(from+dir*t-chest).sqrMagnitude<3*3;
                    }
                    if(!near)continue;
                    var b=factions28Brawls[y];
                    b.shotAt=b.struckAt=factions28FightNow;b.shotFrom=player;b.gunfight=b.dirty=true;
                    factions28FightDeadly[y*Factions28Seats+Coop29Actor]=true;
                    Factions28Provoke(y,Coop29Actor,true,3);
                    int speaker=Factions28FightSpeaker(y);
                    if(speaker>=0)Factions28FightSay(speaker,"shot");
                }
            }catch(System.Exception e){Factions28Fault(e);}
        }
        bool Factions28Bullet(int slot,bool head,Vector3 dir,int harm=0){
            int i=Factions28FightWhose(slot);
            if(i<0)return false;
            if(Guns27Live){
                var how=head?Faction28Hit.Head:Faction28Hit.Bullet;
                var along=new Vector2(dir.x,-dir.z).normalized;
                if(coop16Client)Factions28NetHit(factions28Members[i].yard,0,i,how,along,0,true,
                    harm>0?harm:(int)Factions28Brawl.Damage(how));
                else Factions28Struck(i,how,Factions28Me,along,0,true,harm);
            }
            return true;
        }

        // ------------------------------------------------------------ the own car (hooks H11, H26)
        // Where the own car was and how it moved, a few times a tenth of a second.
        void Factions28FightDrive(){
            if(walking||chassis==null||chassis.isKinematic)return;
            float now=Valley.Time;
            if(now-factions28FightWhen[factions28FightHead]<.03f)return;
            factions28FightHead=(factions28FightHead+1)%32;
            factions28FightWhen[factions28FightHead]=now;
            var v=chassis.linearVelocity;var p=chassis.position;
            factions28FightWent[factions28FightHead]=new Vector2(v.x,-v.z);
            factions28FightWas[factions28FightHead]=new Vector2(p.x,-p.z);
        }
        // Section 3: moving at them a quarter second before, nobody shoved the car, and not braking to a stop.
        bool Factions28FightFault(Vector2 at){
            float now=Valley.Time;
            if(now-factions28FightNudgedAt<2)return false;
            if(braking&&Mathf.Abs(speed)<4)return false;
            for(int k=0;k<32;k++){
                int h=(factions28FightHead-k+32)%32;
                float when=factions28FightWhen[h];
                if(when<=0||when<now-.8f)return false;
                if(when>now-.25f)continue;
                return Vector2.Dot(factions28FightWent[h],(at-factions28FightWas[h]).normalized)>=2;
            }
            return false;
        }
        void Factions28Car(int slot,Rigidbody car,float speedIn){
            int i=Factions28FightWhose(slot);
            // Traffic and wrecks: the body falls, and that is all.
            if(i<0||car!=chassis)return;
            try{
                var s=factions28Fighters[i];float now=Valley.Time;
                if(now-s.carAt<1)return;
                s.carAt=now;
                var m=factions28Members[i];
                bool fault=Factions28FightFault(m.map);
                var v=car.linearVelocity;var dir=new Vector2(v.x,-v.z).normalized;
                if(coop16Client){
                    Factions28NetHit(m.yard,0,i,Faction28Hit.Car,dir,speedIn,fault);
                    Factions28NetPredict(i,speedIn);
                }else{
                    factions28FightSweeping=true;
                    Factions28Struck(i,Faction28Hit.Car,Factions28Me,dir,speedIn,fault);
                    factions28FightSweeping=false;
                }
            }catch(System.Exception e){factions28FightSweeping=false;Factions28Fault(e);}
        }
        bool Factions28Bump(int slot,Rigidbody car,Vector3 way,float speedIn){
            int i=Factions28FightWhose(slot);
            if(i<0||car!=chassis)return false;
            try{
                var s=factions28Fighters[i];var m=factions28Members[i];float now=Valley.Time;
                var out_=new Vector2(way.x,-way.z);
                if(out_.sqrMagnitude<.01f)return false;
                out_.Normalize();
                // One bump for one touch, however many steps it lasts.
                bool fresh=now-s.touchAt>1;s.touchAt=now;
                if(fresh){
                    bool fault=speedIn>.3f&&now-factions28FightNudgedAt>=2;
                    if(coop16Client)Factions28NetHit(m.yard,0,i,Faction28Hit.Bump,out_,speedIn,fault);
                    else Factions28Struck(i,Faction28Hit.Bump,Factions28Me,out_,speedIn,fault);
                }
                if(coop16Client)return false;                // the stagger is only seen here
                var next=m.map+out_*(Mathf.Max(.4f,speedIn)*Step);
                if(!Factions28Bars(next,m.yard)&&!Factions28Road(next,m.yard)){m.map=next;folks[slot].map=next;}
                return true;
            }catch(System.Exception e){Factions28Fault(e);return false;}
        }
        void Factions28Nudged(Rigidbody other){
            if(other!=null)factions28FightNudgedAt=Valley.Time;
        }
        // A car that drives or is pushed into a bike knocks it over.
        void Factions28FightCarBikes(){
            if(walking||chassis==null||chassis.isKinematic||(factions28FightCentre[1]-player).sqrMagnitude>60*60)return;
            SolidShell();
            var right=Life21Right(shellForward);
            for(int b=0;b<factions28Bikes.Length;b++){
                var bike=factions28Bikes[b];
                if(bike.fallen||Factions28FightOutside(bike.map,1)>1)continue;
                // The bike's own box along the car's two axes, and 8 cm: its collider stops the car at its side.
                var rel=bike.map-shellMap;var nose=Direction(bike.yaw);
                float along=Mathf.Abs(Vector2.Dot(nose,shellForward)),across=Mathf.Abs(Vector2.Dot(nose,right));
                if(Mathf.Abs(Vector2.Dot(rel,shellForward))>shellLength*.5f+1.1f*along+.3f*across+.08f||
                    Mathf.Abs(Vector2.Dot(rel,right))>shellWidth*.5f+1.1f*across+.3f*along+.08f)continue;
                int h=(factions28FightHead+32-8)%32;          // about a quarter second ago
                if(Mathf.Abs(speed)<1&&factions28FightWent[h].sqrMagnitude<1)continue;
                Factions28FightTopple(b,Faction28Hit.Car,Factions28FightFault(bike.map));
            }
        }

        // ------------------------------------------------------------ a hit on a member: the one place (host)
        void Factions28Struck(int member,Faction28Hit how,int who,Vector2 dir,float speed,bool fault,int bulletHarm=0){
            if(Factions28FightOff||!Factions28Host||(uint)member>=12||(uint)who>=Factions28Seats)return;
            try{Factions28FightStruck(member,how,who,dir,speed,fault,bulletHarm);}
            catch(System.Exception e){Factions28Fault(e);}
        }
        void Factions28FightStruck(int member,Faction28Hit how,int who,Vector2 dir,float speed,bool fault,int bulletHarm){
            var m=factions28Members[member];
            if(!m.present||m.dead)return;
            var s=factions28Fighters[member];var y=factions28Brawls[m.yard];var mood=factions28Mood[m.yard,who];
            float now=factions28FightNow;
            if(how==Faction28Hit.Miss){Factions28Provoke(m.yard,who,false,2);return;}
            if(how==Faction28Hit.Bump){
                if(fault){
                    bool again=now-factions28FightBumpAt[who]<60;
                    factions28FightBumpAt[who]=now;
                    if(again){Factions28Provoke(m.yard,who,false,2);return;}
                }
                Factions28FightSay(member,"accident");return;
            }
            if((how==Faction28Hit.Bullet||how==Faction28Hit.Head)&&!Guns27Live)return;
            if(how==Faction28Hit.Car&&!fault){
                // No harm, but they were off their feet: everybody sees the same fall.
                Factions28FightSay(member,"accident");
                if(!m.down&&speed>Rag10HitSpeed){y.dirty=true;y.struckAt=now;Factions28FightFloor(member,Factions28Brawl.Fall,how,who,dir);}
                return;
            }
            // Gang hits travel on 12. The host checks cover and derives single
            // bullet damage from the held gun. The shotgun reports a pellet sum.
            if(coop16On&&who!=Coop16Me&&(how==Faction28Hit.Bullet||how==Faction28Hit.Head)){
                var guest=coop16Guests[who];
                int row=Arms29.OfWire(guest.pose.held);
                if(row<Arms29.FirstGun||(guest.flags&(F16Walking|F16Riding|F16Indoors|F16Down))!=F16Walking)return;
                var chest=Guns27Chest(guest.map,1);
                var target=data.World(m.map,town.WalkLift(m.map)+(m.down?.35f:how==Faction28Hit.Head?1.62f:1.25f));
                var line=target-chest;
                float distance=Mathf.Max(0,line.magnitude-.7f);
                if(distance>Arms29.Rows[row].range||Guns27Block(chest,line.normalized,distance,true,true).kind!=0)return;
                float harmAtRange=Arms29.Harm(row,distance,how==Faction28Hit.Head);
                int pellets=Arms29.Rows[row].pellets;
                bulletHarm=pellets==1?Mathf.RoundToInt(harmAtRange):
                    Mathf.Min(bulletHarm,Mathf.CeilToInt(harmAtRange*pellets));
                if(bulletHarm<=0)return;
            }
            // The gang hit message uses its harm byte for tool variants too.
            // Derive melee strength from the guest's held row.
            if(coop16On&&who!=Coop16Me&&(how==Faction28Hit.Bat||how==Faction28Hit.Knife)){
                int row=Arms29.OfWire(coop16Guests[who].pose.held);
                if(row==0||row>=Arms29.FirstGun||(how==Faction28Hit.Knife)!=(row==1||row==5||row==6))return;
                bulletHarm=row>=3?(int)Arms29.Rows[row].gangHarm:0;
            }
            bool stomp=how==Faction28Hit.ThirdFist&&bulletHarm==(int)Fight30StompHarm;
            if(how==Faction28Hit.Car||how==Faction28Hit.Fist||how==Faction28Hit.ThirdFist&&!stomp)bulletHarm=0;
            if(stomp&&!m.down)return;
            if(coop16On&&who!=Coop16Me&&!coop16ServerOn&&how is Faction28Hit.Fist or Faction28Hit.ThirdFist or Faction28Hit.Bat or Faction28Hit.Knife){
                int row76=Arms29.OfWire(coop16Guests[who].pose.held);
                int strike76=stomp?Fight30Kick:how==Faction28Hit.ThirdFist?Fight30Third:
                    row76>0&&row76<Arms29.FirstGun?Arms29.Rows[row76].how:0;
                Factions28Thump(m.map,strike76);
            }
            // Only the bat and hammer interrupt a blow, and only in the first half of its swing.
            if(how==Faction28Hit.Bat){
                float interrupt=bulletHarm==0?Arms29.Rows[2].interrupt:
                    bulletHarm==(int)Arms29.Rows[3].gangHarm?Arms29.Rows[3].interrupt:0;
                if(interrupt>0){if(s.wind>Factions28Brawl.WindUp*.5f)s.wind=0;s.stagger=Mathf.Max(s.stagger,interrupt);}
            }
            if(m.down){
                if(how==Faction28Hit.Car||!Guns27Live)return;
                float damage=stomp?Fight30StompHarm:bulletHarm>0?Mathf.Min(bulletHarm,100):Factions28Brawl.Damage(how);
                m.harm+=damage;
                var body=Factions28FightBody(m);
                if(body!=null)Fight30Jolt(body.rag,2,Vector3.down*20);
                if(m.harm>=Factions28Brawl.Deadly){
                    Factions28FightDie(member,who,dir);
                    Factions28FightCrime(who,Guns27KillWeight,Guns27FolkStars);
                }
                Coop29GangSign(who,member,how);
                return;
            }
            if(m.health<=0&&!m.outOfFight)m.health=Factions28Brawl.Full;
            // Read before the provocation: they began it only if their warnings ran out.
            bool self=mood.theyBegan&&!m.outOfFight;
            bool first=!y.on&&!mood.theyBegan;
            Factions28Provoke(m.yard,who,true,3);
            factions28FightStruckAt[who]=now;
            y.dirty=true;y.struckAt=now;s.hurtAt=now;s.stagger=Mathf.Max(s.stagger,Factions28Brawl.Stagger);m.hurt++;
            if(how==Faction28Hit.Knife||how==Faction28Hit.Bullet||how==Faction28Hit.Head)factions28FightDeadly[m.yard*Factions28Seats+who]=true;
            if(how==Faction28Hit.Car&&++factions28FightRanDown[m.yard*Factions28Seats+who]>=2)factions28FightDeadly[m.yard*Factions28Seats+who]=true;
            bool gun=how==Faction28Hit.Bullet||how==Faction28Hit.Head;
            float harm=bulletHarm>0?Mathf.Min(bulletHarm,100):Factions28Brawl.Damage(how);
            if(Factions28Brawl.Blocks(how,!m.outOfFight&&m.pose==Life21Pose.Guard,Valley.Hash01(member*977+m.hurt,5521))){
                harm*=Factions28Brawl.BlockShare;m.blow++;
            }
            bool dies=false;
            if(Guns27Live){
                m.harm+=how==Faction28Hit.Car?Guns27CarHarm(speed):harm;
                dies=m.harm>=Factions28Brawl.Deadly;
            }
            if(dies)Factions28FightDie(member,who,dir);
            else{
                m.health=how==Faction28Hit.Car&&speed>Factions28Brawl.CarKnock?0:m.health-harm;
                if(m.health<=0)Factions28FightKnockOut(member,how,who,dir);
                else if(how==Faction28Hit.Car)Factions28FightFloor(member,Factions28Brawl.Fall,how,who,dir);
                else if(!m.outOfFight&&Factions28Brawl.Surrenders(m.health,Valley.Hash01(member*131+y.serial,977))){
                    m.outOfFight=true;m.role=Faction28Role.None;m.arm=Faction28Arm.None;m.pose=Life21Pose.HandsUp;s.wind=0;
                    Factions28FightSay(member,"beaten");
                }else Factions28FightSay(member,first?"struck":"hurt");
            }
            Coop29GangSign(who,member,how);
            if(self)return;
            if(dies)Factions28FightCrime(who,Guns27KillWeight,Guns27FolkStars);
            else if(gun)Factions28FightCrime(who,Guns27KillWeight,Guns27ShotStars);
            else if(how==Faction28Hit.Knife)Factions28FightCrime(who,Street13HeatPunch+1,2);
            else Factions28FightCrime(who,how==Faction28Hit.Car?Street13HeatRunOver:Street13HeatPunch,1);
        }
        void Coop29GangSign(int who,int member,Faction28Hit how){
            var m=factions28Members[member];
            int verdict=1|(how==Faction28Hit.Head?2:0)|(m.dead?12:0);
            if(coop16On)Coop29Broadcast(new Coop29Fired{index=who,what=1,hit=(Factions28FightBody(m)?.id??0)&65535,verdict=verdict});
            else if(how==Faction28Hit.Head||how==Faction28Hit.Bullet)CrossConfirm70(verdict);
        }
        void Factions28FightFloor(int member,float seconds,Faction28Hit how,int who,Vector2 dir){
            var m=factions28Members[member];var s=factions28Fighters[member];
            m.down=true;m.downFor=seconds;s.floor=seconds;s.wasDown=true;m.seated=false;s.wind=0;
            // The own car makes its own fall (Rag10Sweep).
            if(factions28FightSweeping)return;
            var f=Factions28FightBody(m);
            if(f==null||f.rag!=null||!Rag10On)return;
            f.pinned=false;
            Rag10Hit(m.slot,new Vector3(dir.x,0,-dir.y)*(how==Faction28Hit.Bat?4.5f:2.8f)+Vector3.up*.8f,3);
        }
        void Factions28FightKnockOut(int member,Faction28Hit how,int who,Vector2 dir){
            var m=factions28Members[member];
            m.health=0;m.outOfFight=true;m.role=Faction28Role.None;m.arm=Faction28Arm.None;m.pose=Life21Pose.None;
            factions28Fighters[member].wind=0;
            int lying=0;
            foreach(var other in factions28Members)if(other.down&&other.present)lying++;
            // Six rag dolls serve the whole town: a fourth crouches winded on the spot, as long as the others lie
            // (Factions28Retire waits for downFor). The own car throws them whatever we say.
            if(lying<Factions28Brawl.Lying||factions28FightSweeping)Factions28FightFloor(member,Factions28Brawl.Down,how,who,dir);
            else{m.downFor=Factions28Brawl.Down;m.seated=false;m.pose=Life21Pose.Crouch;}
            Factions28Knocked(member,who,false);
            Factions28FightDrop(member,who);
        }
        void Factions28FightDie(int member,int who,Vector2 dir){
            var m=factions28Members[member];
            m.health=0;m.dead=m.outOfFight=m.down=true;m.downFor=1e6f;m.role=Faction28Role.None;
            factions28Fighters[member].wind=0;factions28Fighters[member].floor=1e6f;
            factions28NetBlood[m.yard,who]=missions13Day;
            m.arm=Faction28Arm.None;
            // Not ours as a crime: self-defense costs nothing, and Factions28FightStruck counts the rest.
            if(Factions28FightBody(m)!=null)Guns27Die(m.slot,false,new Vector3(dir.x,0,-dir.y)*2.5f);
            Factions28Knocked(member,who,true);
            Factions28FightDrop(member,who);
        }
        // Once per member and game day. The rules save it (Factions28Days).
        bool Factions28FightFirstLoot(int member){
            if(factions28FightLootDay!=missions13Day){factions28FightLootDay=missions13Day;factions28FightLoot=0;}
            if((factions28FightLoot&1<<member)!=0)return false;
            factions28FightLoot|=1<<member;
            return true;
        }
        // The usual few dollars, on the machine of whoever did it.
        void Factions28FightDrop(int member,int who){
            if(!Factions28FightFirstLoot(member))return;
            var m=factions28Members[member];
            if(Factions28FightGun(member)&&Guns27Live&&factions28FightDeadly[m.yard*Factions28Seats+who])Guns27DropAt(m.map,6);
            Street13Leaves(factions28Members[member].map,member);
        }
        void Factions28FightCrime(int who,float weight,float least){
            if(who==Factions28Me&&!coop16ServerOn){Street13Crime(weight,least);return;}
            if(!coop16On||who<=0)return;
            var g=coop16Guests[who];
            if(g==null||!g.here||!g.heard)return;
            var kept=Coop29As(who);
            try{if(kept.active)Street13Crime(weight,least);}
            finally{Coop29Back(kept);}
        }
        // One line at a time from a yard.
        void Factions28FightSay(int member,string situation){
            var y=factions28Brawls[factions28Members[member].yard];
            if(factions28FightNow-y.saidAt<2.5f)return;
            y.saidAt=factions28FightNow;
            Factions28Say(member,situation);
        }
        // Somebody who can talk, the lead first; -1: nobody.
        int Factions28FightSpeaker(int y){
            for(int i=y*6;i<y*6+6;i++){
                var m=factions28Members[i];
                if(m.present&&!m.dead&&!m.down)return i;
            }
            return -1;
        }

        // ------------------------------------------------------------ each step, host
        bool Factions28FightHot(int y,int p){
            if(!factions28Who[p].here)return false;
            var state=factions28Mood[y,p].state;
            // Someone being shot at from far off keeps cover, though the rules already search.
            return state==Faction28State.Hostile||state==Faction28State.Searching&&factions28FightNow-factions28Brawls[y].shotAt<6;
        }
        // Too far to run at: shot at from here, they take cover.
        bool Factions28FightFar(int y,Vector2 p)=>(p-factions28FightCentre[y]).sqrMagnitude>45*45;
        bool Factions28FightAble(Faction28Member m)=>m.present&&!m.dead&&!m.down&&!m.outOfFight;
        // Every step on the host: the yards with a hostile player, then what is left over from a fight.
        void Factions28FightTick(float dt){
            if(Factions28FightOff||coop16Client||dt<=0)return;
            try{
                // A slow frame is cut into short steps, so swings land on time at every display rate.
                // Never less than a step per frame: fighters that wait for a fixed clock jerk on a fast display.
                int steps=Mathf.Max(1,Mathf.CeilToInt(Mathf.Min(dt,.1f)*60-.01f));
                for(int n=0;n<steps;n++)FightStep38(Mathf.Min(dt,.1f)/steps);
            }catch(System.Exception e){Factions28Fault(e);}
        }
        void FightStep38(float dt){
            factions28FightNow+=dt;
            bool busy=false;
            for(int y=0;y<2;y++){
                var b=factions28Brawls[y];
                busy|=b.on||b.dirty||b.scatter||b.back>0||factions28FightClosed[y]>0;
                for(int p=0;p<Factions28Seats;p++)busy|=factions28Who[p].here&&(factions28Who[p].map-factions28FightCentre[y]).sqrMagnitude<200*200;
            }
            foreach(var m in factions28Members)busy|=m.down&&!m.dead;
            if(!busy)return;                                        // nobody near, nothing left over
            for(int y=0;y<2;y++)Factions28FightYard(y,dt);
            Factions28FightSettle(dt);
        }
        int Factions28FightNearest(int y,Vector2 at){
            int found=-1;float best=float.MaxValue;
            for(int p=0;p<Factions28Seats;p++){
                if(!Factions28FightHot(y,p)||factions28FightKnocked[p])continue;
                float d=(factions28Who[p].map-at).sqrMagnitude;
                if(d<best){best=d;found=p;}
            }
            return found;
        }
        void Factions28FightYard(int yard,float dt){
            var y=factions28Brawls[yard];
            bool hot=false;
            for(int p=0;p<Factions28Seats;p++)hot|=Factions28FightHot(yard,p);
            if(!hot)return;                          // Factions28FightSettle ends it
            float now=factions28FightNow;
            if(y.back>0){
                // Hit again while they back off: a new fight with whoever is left.
                if(y.struckAt>y.brokeAt){y.back=0;y.on=false;y.joined=0;}
                else{Factions28FightBackOff(yard,dt);return;}
            }
            if(!y.on){
                y.on=true;y.serial++;
                if(Life21On)Life21Noise(factions28FightCentre[yard],Life21Sound.Shout);    // others nearby leave
            }
            y.dirty=true;
            for(int p=0;p<Factions28Seats;p++){
                if(!factions28FightKnocked[p]){factions28FightFelled[yard*Factions28Seats+p]=false;}
                else if(!factions28FightFelled[yard*Factions28Seats+p]&&Factions28FightHot(yard,p)){
                    factions28FightFelled[yard*Factions28Seats+p]=true;
                    int speaker=Factions28FightSpeaker(yard);
                    if(speaker>=0)Factions28Say(speaker,"won");
                    Factions28FightOver(yard,p,true);
                }
                if(Factions28FightHot(yard,p)){
                    bool stands=!factions28Who[p].foot&&factions28Who[p].vel.sqrMagnitude<.25f;
                    factions28FightStand[p]=stands?factions28FightStand[p]+dt:0;
                    factions28FightPullIn[p]=Mathf.Max(0,factions28FightPullIn[p]-dt);
                }
            }
            if(y.scatter)return;
            if(y.gunfight&&now-y.shotAt<30&&Street13PoliceWithin(factions28FightCentre[yard],60)){Factions28FightScatter(yard);return;}
            int first=yard*6,joined=0,outOf=0;
            for(int k=0;k<6;k++)if((y.joined>>k&1)!=0)joined++;
            for(int k=0;k<6;k++){
                var m=factions28Members[first+k];
                if(!Factions28FightAble(m))continue;
                int p=Factions28FightNearest(yard,m.map);
                if(p<0){m.target=-1;continue;}
                var map=factions28Who[p].map;
                if((y.joined>>k&1)==0&&joined<Factions28Brawl.Join&&(y.gunfight||
                    (map-m.map).sqrMagnitude<Factions28Brawl.JoinReach*Factions28Brawl.JoinReach&&
                    Guns27Sight(Guns27Chest(m.map,1),Guns27Chest(map,1)))){y.joined|=1<<k;joined++;}                   // shot at: from any distance
                if((y.joined>>k&1)!=0)m.target=p;
                else Factions28FightHang(first+k,p,dt);
            }
            for(int k=0;k<6;k++){
                var m=factions28Members[first+k];
                if((y.joined>>k&1)!=0&&(m.outOfFight||m.dead))outOf++;
            }
            if(joined>0&&outOf>=Factions28Brawl.Breaks(joined)){
                // They give it up: back first, then the rules hear that it is over (and leave them be meanwhile).
                y.back=5;y.brokeAt=now;
                int speaker=Factions28FightSpeaker(yard);
                if(speaker>=0)Factions28Say(speaker,"beaten");
                for(int k=0;k<6;k++)factions28Fighters[first+k].wind=0;
                return;
            }
            Factions28FightRoles(yard);
            for(int k=0;k<6;k++){
                var m=factions28Members[first+k];
                if(Factions28FightAble(m)&&m.target>=0)Factions28FightAct(first+k,dt);
            }
        }
        // The sixth: keeps to the far side and watches.
        void Factions28FightHang(int i,int p,float dt){
            var m=factions28Members[i];var w=factions28Who[p];
            m.target=-1;m.role=Faction28Role.Wait;m.pose=Life21Pose.None;m.seated=false;m.face=w.map;
            var away=factions28FightCentre[m.yard]-w.map;
            var far=factions28FightCentre[m.yard]+(away.sqrMagnitude>1?away.normalized:factions28FightV[m.yard])*14;
            Factions28FightStep(m,far,Factions28FightPace(m.map,far),dt);
        }
        void Factions28FightBackOff(int yard,float dt){
            var y=factions28Brawls[yard];
            for(int i=yard*6;i<yard*6+6;i++){
                var m=factions28Members[i];
                if((y.joined>>(i%6)&1)==0||!Factions28FightAble(m))continue;
                int p=Factions28FightNearest(yard,m.map);
                m.role=Faction28Role.Wait;m.pose=Life21Pose.Calm;m.arm=Faction28Arm.None;
                if(p<0)continue;
                var at=factions28Who[p].map;
                m.face=at;
                var back=at+(m.map-at).normalized*(Factions28Brawl.Back+1);
                Factions28FightStep(m,back,(m.map-at).sqrMagnitude<Factions28Brawl.Back*Factions28Brawl.Back?Factions28Brawl.Run:0,dt);
            }
            if((y.back-=dt)>0)return;
            for(int p=0;p<Factions28Seats;p++)if(Factions28FightHot(yard,p)){
                Factions28FightOver(yard,p,false);Factions28GaveUp(yard,p);
            }
            y.on=false;y.joined=0;y.gunfight=false;
            Factions28FightRelease(yard);
        }
        // Who comes at the player, who waits, who draws. The nearest attack; those attacking keep it.
        void Factions28FightRoles(int yard){
            var y=factions28Brawls[yard];int first=yard*6;
            int taken=0;
            for(int k=0;k<6;k++){
                var m=factions28Members[first+k];
                if(!Factions28FightAble(m)||m.target<0)continue;
                var s=factions28Fighters[first+k];
                bool gun=Factions28FightGun(first+k)&&Guns27Live&&factions28FightDeadly[yard*Factions28Seats+m.target]&&!Guns27NoDraw(m.map);
                if(gun){
                    if(m.role!=Faction28Role.Pistol){s.draw=Factions28Brawl.Draw;s.shots=Factions28Brawl.Shots;s.shotIn=0;s.placeAt=0;}
                    m.role=Faction28Role.Pistol;m.arm=Faction28Arm.Pistol;taken|=1<<k;
                }
            }
            // Rank the rest by distance to their player: the first few attack.
            for(int p=0;p<Factions28Seats;p++){
                if(!Factions28FightHot(yard,p))continue;
                var w=factions28Who[p];
                int most=Factions28Brawl.AttackersFor(w.health),lead=-1;
                for(int rank=0;;rank++){
                    // Ranking by the car's center swaps the two sides as they round the trunk.
                    var goal=!w.foot&&!w.saddle&&factions28FightStand[p]>1&&rank<2?Factions28Door34(w,rank):w.map;
                    int pick=-1;float best=float.MaxValue;
                    for(int k=0;k<6;k++){
                        var m=factions28Members[first+k];
                        if((taken>>k&1)!=0||!Factions28FightAble(m)||m.target!=p)continue;
                        float d=(goal-m.map).magnitude-(m.role==Faction28Role.Attack?1.5f:0);
                        if(d<best){best=d;pick=k;}
                    }
                    if(pick<0)break;
                    taken|=1<<pick;
                    var chosen=factions28Members[first+pick];
                    factions28Fighters[first+pick].rank=rank;
                    if(rank==0)lead=first+pick;
                    factions28Fighters[first+pick].support=rank>0&&rank<most;
                    if(rank==1)factions28Fighters[lead].support=true;
                    chosen.role=rank<most?Faction28Role.Attack:Faction28Role.Wait;
                    chosen.arm=Factions28FightBat(first+pick)?Faction28Arm.Bat:Faction28Arm.None;
                }
            }
        }
        // To a place, through the only mover. Looking at 'face' all the way.
        void Factions28FightStep(Faction28Member m,Vector2 goal,float speed,float dt){
            var before=m.map;float was=m.heading;
            m.goal=goal;m.onFoot=false;                              // whoever fights has arrived: the leash holds
            if(speed>0&&(goal-before).sqrMagnitude>(m.role==Faction28Role.Pistol?.0025f:.02f)){
                m.map=Factions28Walk(m,goal,speed,dt);
                // Somebody in the way of the last step (the mover does not go round that close to its goal): sidestep.
                if((m.map-before).sqrMagnitude<1e-8f&&(goal-before).sqrMagnitude>.12f)
                    m.map=Factions28Walk(m,before+Life21Right((goal-before).normalized)*((m.index&1)==0?1.5f:-1.5f),speed,dt);
            }
            m.pace=Mathf.Clamp01((m.map-before).magnitude/dt/Factions28Brawl.Walk);
            m.heading=was;                                           // the mover turns them the way they go
            var to=m.face-m.map;
            if(to.sqrMagnitude>.01f)m.heading=FolkTurn(m.heading,Heading(to),8*dt);
        }
        static float Factions28FightPace(Vector2 from,Vector2 to)=>
            (to-from).sqrMagnitude>1?Factions28Brawl.Run:(to-from).sqrMagnitude>.04f?Factions28Brawl.Walk:0;
        void Factions28FightAct(int i,float dt){
            var m=factions28Members[i];var s=factions28Fighters[i];
            if(live81>0&&Factions28Whose(m.slot)==m&&HeldFolk81(folks[m.slot])){m.pace=s.wind=0;m.pose=Life21Pose.Crouch;return;}
            int p=m.target;var w=factions28Who[p];float now=factions28FightNow;
            bool afoot=w.foot||w.saddle;                              // within reach of a fist
            var to=w.map-m.map;float d=to.magnitude;
            if(Vector2.Dot(-to,Direction(Factions28FightFacing(p)))>0)s.frontAt=now;
            s.cool-=dt;s.stagger-=dt;
            m.face=w.map;m.seated=false;m.pose=Life21Pose.Guard;
            // A swing that was begun is finished.
            if(s.wind>0){
                s.wind-=dt;
                if(s.wind<=0&&afoot&&!w.down&&!w.silent&&!factions28FightKnocked[p]&&d<Factions28Brawl.Reach){
                    Factions28FightHit(p,Heading(to),Factions28Brawl.Blow(Factions28FightBat(i),w.armed,now-factions28FightStruckAt[p]<Factions28Brawl.FighterFor,s.support));
                    Factions28Thump(w.map,Factions28FightBat(i)?Fight30Bat:Fight30Jab);
                }
            }
            // Out of a car's way first, never in front of it.
            float quick=w.vel.magnitude;
            if(!w.foot&&quick>2){
                var dir=w.vel/quick;var rel=m.map-w.map;
                float along=Vector2.Dot(rel,dir),across=Vector2.Dot(rel,Life21Right(dir));
                float past=along-Mathf.Clamp(along,0,quick*1.2f);
                if(past*past+across*across<7*7&&along>-2&&Mathf.Abs(across)<3.5f){
                    var side=Life21Right(dir)*(across<0?-1:1);
                    Factions28FightStep(m,m.map+side*(3.8f-Mathf.Abs(across)),Factions28Brawl.Run,dt);
                    return;
                }
            }
            // An officer close by: whoever was just hit still defends himself, the others leave.
            if(Street13PoliceWithin(m.map,40)&&now-s.hurtAt>=3){
                m.role=Faction28Role.Wait;m.pose=Life21Pose.None;m.arm=Faction28Arm.None;
                var away=m.map-factions28FightV[m.yard]*6;m.face=away;
                Factions28FightStep(m,away,Factions28Brawl.Walk,dt);
                return;
            }
            var y=factions28Brawls[m.yard];
            if(m.role==Faction28Role.Pistol){Factions28FightPistol(i,d,dt);return;}
            if(y.gunfight&&d>3&&Factions28FightFar(m.yard,w.map)){
                // Shot at from far off: two go toward it (the mover stops them at the leash), the rest behind something.
                if(s.rank<2&&m.role==Faction28Role.Attack){
                    Factions28FightStep(m,m.map+to/d*5,Factions28Brawl.Run,dt);return;
                }
                m.role=Faction28Role.Cover;
                var spot=Factions28FightHide(m.yard,m.map,y.shotFrom,i);
                Factions28FightStep(m,spot,Factions28FightPace(m.map,spot),dt);
                if((spot-m.map).sqrMagnitude<.5f)m.pose=Life21Pose.Crouch;
                return;
            }
            if(!afoot){Factions28FightAtCar(i,d,dt);return;}
            if(m.role==Faction28Role.Attack){
                // A rider who sits it out is pulled off, as a driver is pulled out.
                if(w.saddle&&s.rank==0&&d<Factions28Brawl.Reach&&factions28FightStand[p]>3&&factions28FightPullIn[p]<=0)
                    Factions28FightPull(p);
                var goal=Factions28FightPlace(i,p);
                Factions28FightStep(m,goal,d>Factions28Brawl.Close+.15f||(goal-m.map).sqrMagnitude>.09f?Factions28Brawl.Run:0,dt);
                if(s.wind<=0&&s.cool<=0&&s.stagger<=0&&d<Factions28Brawl.StartReach&&!w.down&&!w.silent&&!factions28FightKnocked[p]
                    &&(now-s.frontAt<Factions28Brawl.SeenFor||now-s.spokeAt<Factions28Brawl.SeenFor)
                    &&Factions28Brawl.MaySwing(now,factions28FightNextLand[p])){
                    s.wind=Factions28Brawl.WindUp;s.cool=w.armed&&s.support?Factions28Brawl.ArmedEvery:Factions28Brawl.Every;
                    factions28FightNextLand[p]=now+Factions28Brawl.WindUp+Factions28Brawl.HitGap;
                    m.swing++;
                }
                return;
            }
            var waits=Factions28FightWaits(i,p,now);
            Factions28FightStep(m,waits,Factions28FightPace(m.map,waits),dt);
        }
        // Where the player looks: the camera here, the body for a guest (the host does not know a guest's camera).
        float Factions28FightFacing(int p){
            if(p!=Factions28Me||coop16ServerOn||lens==null)return factions28Who[p].heading;
            var f=lens.transform.forward;
            return Heading(new Vector2(f.x,-f.z));
        }
        // Somebody lies or sits there: the mover will not let anyone stand on them.
        bool Factions28FightTaken(int i,Vector2 spot){
            int first=factions28Members[i].yard*6;
            for(int k=first;k<first+6;k++){
                var o=factions28Members[k];
                if(k!=i&&o.present&&(o.down||o.outOfFight)&&(o.map-spot).sqrMagnitude<.75f*.75f)return true;
            }
            return false;
        }
        // Where an attacker closes to: a free place in view, the one nearest to where they are, apart from the others.
        Vector2 Factions28FightPlace(int i,int p){
            var w=factions28Who[p];var m=factions28Members[i];var s=factions28Fighters[i];
            float ahead=Factions28FightFacing(p),mine=Heading(m.map-w.map);
            int found=0,first=m.yard*6;float best=float.MaxValue;
            for(int q=0;q<factions28FightFront.Length;q++){
                float at=factions28FightFront[q];
                // the three wide places first; the ones between only when those are no good
                float off=Mathf.Abs(Angle(ahead+at,mine))+(q<3?0:3)-(q==s.front?.4f:0);
                for(int k=first;k<i;k++){
                    var o=factions28Members[k];
                    if(o.target==p&&o.role==Faction28Role.Attack&&Factions28FightAble(o)&&factions28Fighters[k].front>=0
                        &&Mathf.Abs(at-factions28FightFront[factions28Fighters[k].front])<.7f)off+=10;
                }
                if(Factions28FightTaken(i,w.map+Direction(ahead+at)*Factions28Brawl.Close))off+=20;
                if(off<best){best=off;found=q;}
            }
            s.front=found;
            return w.map+w.vel*.2f+Direction(ahead+factions28FightFront[found])*Factions28Brawl.Close;
        }
        // The waiting places; a free one is taken within half a second. None toward the way out.
        Vector2 Factions28FightWaits(int i,int p,float now){
            var w=factions28Who[p];var m=factions28Members[i];var s=factions28Fighters[i];
            var exit=factions28Mood[m.yard,p].exit;
            var way=exit.sqrMagnitude<4?exit:exit-w.map;               // a point on the edge, or a direction
            if(now>=s.placeAt){
                s.placeAt=now+Factions28Brawl.PlaceFor;
                int used=0,first=m.yard*6;
                for(int k=first;k<first+6;k++){
                    var o=factions28Members[k];
                    if(k!=i&&o.target==p&&o.role==Faction28Role.Wait&&Factions28FightAble(o)&&factions28Fighters[k].place>=0)
                        used|=1<<factions28Fighters[k].place;
                }
                float best=float.MaxValue;s.place=-1;
                for(int q=0;q<factions28FightRing.Length;q++){
                    var at=Direction(w.heading+factions28FightRing[q]);
                    if((used>>q&1)!=0||way.sqrMagnitude>.01f&&Vector2.Dot(at,way.normalized)>.5f)continue;
                    float d=(w.map+at*Factions28Brawl.Ring-m.map).sqrMagnitude;
                    if(d<best){best=d;s.place=q;}
                }
            }
            return s.place<0?m.map:w.map+Direction(w.heading+factions28FightRing[s.place])*Factions28Brawl.Ring;
        }
        // Behind the nearest thing, on the far side from the shooter; three can share it.
        Vector2 Factions28FightHide(int yard,Vector2 from,Vector2 shooter,int member){
            var list=factions28FightCover[yard];
            Vector2 found=from;float best=float.MaxValue;
            foreach(var ab in list){
                var thing=Factions28FightAt(yard,ab);
                var away=(thing-shooter).normalized;
                var spot=thing+away*1.5f+Life21Right(away)*((member%3-1)*.75f);
                float d=(spot-from).sqrMagnitude;
                if(d<best&&!Factions28Bars(spot,yard)){best=d;found=spot;}
            }
            return found;
        }
        void Factions28FightPistol(int i,float d,float dt){
            var m=factions28Members[i];var s=factions28Fighters[i];var y=factions28Brawls[m.yard];
            var w=factions28Who[m.target];
            // A narrow opening can fall between the old 1.5 m steps. Recheck as the target moves.
            var spot=m.goal;
            if(factions28FightNow>=s.placeAt){
                s.placeAt=factions28FightNow+Factions28Brawl.PlaceFor;
                spot=Factions28FightHide(m.yard,m.map,w.map,i);
                float off=(spot-w.map).magnitude;
                if(!Factions28FightFar(m.yard,w.map)&&(off<Factions28Brawl.PistolNear||off>Factions28Brawl.PistolFar))
                    spot=w.map+((m.map-w.map).sqrMagnitude>.1f?(m.map-w.map).normalized:factions28FightU[m.yard])*12;
                if(Factions28Cover(spot,w.map)){
                    var side=Life21Right((w.map-spot).normalized);
                    for(int k=1;k<=18;k++){
                        float offset=((k+1)/2)*.5f;
                        var past=spot+side*((k&1)==1?offset:-offset);
                        if(!Factions28Cover(past,w.map)&&!Factions28Bars(past,m.yard)){spot=past;break;}
                    }
                }
            }
            Factions28FightStep(m,spot,(spot-m.map).sqrMagnitude>1?Factions28Brawl.Run:Factions28Brawl.Walk,dt);
            m.pose=Life21Pose.None;
            if(s.draw>0){s.draw-=dt;return;}
            if((s.shotIn-=dt)>0)return;
            if(s.shots<=0){s.shots=Factions28Brawl.Shots;}
            if(!Guns27Live||coop16On&&!Coop29Exposed(m.target)||d>Factions28Brawl.PistolMost||w.down||factions28FightKnocked[m.target]
                ||Guns27NoDraw(m.map)||!Guns27Sight(Guns27Chest(m.map,1),Guns27Chest(w.map,1)))return;
            s.shots--;
            s.shotIn=s.shots>0?Factions28Brawl.ShotEvery:Factions28Brawl.Pause;
            y.shotAt=Mathf.Max(y.shotAt,factions28FightNow-5);
            m.blow++;
            // Guns27Fired divides by Street13Tough, so what arrives is PlayerPistol.
            bool away=coop16On&&m.target!=Coop16Me;
            var kept=away?Coop29As(m.target):default;
            try{
                if(!away||kept.active)Guns27Fired(data.World(m.map,town.WalkLift(m.map)+1.38f),m.map,
                    Factions28Brawl.Chance(d),Factions28Brawl.PlayerPistol,2,(Factions28FightBody(m)?.id??0)&65535);
            }finally{if(away)Coop29Back(kept);}
        }
        // The player sits in a car: a standing car is hit from the sides, then the driver pulled out.
        static Vector2 Factions28Door34(Faction28Who w,int rank){
            var dir=Direction(w.heading);
            return w.map+Life21Right(dir)*(rank==0?-Rage27ExitSide:Rage27ExitSide)-dir*Rage27StandBack;
        }
        void Factions28FightAtCar(int i,float d,float dt){
            var m=factions28Members[i];var s=factions28Fighters[i];
            int p=m.target;var w=factions28Who[p];
            float stood=factions28FightStand[p];
            if(stood<=1||s.rank>1){
                var spot=Factions28FightHide(m.yard,m.map,w.map,i);
                m.role=Faction28Role.Cover;
                Factions28FightStep(m,spot,Factions28FightPace(m.map,spot),dt);
                if(stood<=0&&s.rank==0&&d<20)Factions28FightSay(i,"car");
                return;
            }
            var dir=Direction(w.heading);var right=Life21Right(dir);
            float side=s.rank==0?-1:1;                        // the first takes the driver's side
            var door=Factions28Door34(w,s.rank);
            var goal=door;
            var rel=m.map-w.map;
            // From the other side: round behind the car first.
            if(Vector2.Dot(rel,right)*side<1&&Vector2.Dot(rel,dir)>-3)goal=w.map-dir*3.8f+right*(side*Rage27ExitSide);
            m.role=Faction28Role.Attack;
            Factions28FightStep(m,goal,Factions28FightPace(m.map,goal),dt);
            if((door-m.map).sqrMagnitude>.6f*.6f)return;
            if(stood>3&&s.rank==0&&factions28FightPullIn[p]<=0){Factions28FightPull(p);return;}
            if(w.silent||(s.thump-=dt)>0)return;
            s.thump=1.4f;m.swing++;
            Factions28FightHit(p,Heading(w.map-m.map),Factions28Brawl.PlayerThump/Street13Tough);
            Factions28Thump(w.map);
        }
        // Out of the car, or off the motorcycle. A guest is told, and does it on their own machine.
        void Factions28FightPull(int p){
            if(factions28Who[p].silent)return;
            bool pulled=true;
            if(p==Factions28Me&&!coop16ServerOn)pulled=Factions28FightOutOfCar();
            else Factions28NetPulled(p);
            factions28FightPullIn[p]=pulled?10:1;
        }
        // As the road-rage driver does it (Rage27Outside).
        bool Factions28FightOutOfCar(){
            // A rider counts as walking to the rest of the game: the motorcycle comes first.
            if(TriumphRiding)return TriumphSpeed<Factions28Brawl.Saddle&&TriumphDismount();
            if(walking||Board18Busy||inspecting||aboard14||Mathf.Abs(speed)>Rage27Still)return false;
            var dir=Direction(heading);
            var door=player-Life21Right(dir)*Rage27ExitSide;
            if(!Rage27ClearDoor(door)||street13Other&&!Rage27ClearDoor(door+dir*Cars18.Body(street13Type).Stand.z))return false;
            Board18Ask();ToggleCar();
            return walking;
        }
        void Factions28FightHit(int p,float bearing,float raw){
            if(factions28Who[p].silent||coop16On&&Coop29Safe(p))return;
            if(p==Factions28Me&&!coop16ServerOn){Street13Blow32(raw,bearing);return;}
            if(!coop16On||p<=0)return;
            var w=Coop16Begin16(C16Hurt);
            new Coop29Hurt{seat=p,yaw=bearing,amount=Coop29Amount(raw),by=255,how=6}.Write(w);
            coop16.Send(p,w.Data,w.Length,true);
            Factions28NetStruck(p);                              // for the sound, which C16Hurt has none of
        }
        void Factions28Thump(Vector2 at,int how=0){
            if(!coop16ServerOn&&(at-player).sqrMagnitude<25*25)Street13Thump(at,how);
        }
        // Police come to a gunfight: everybody walks, and the yard is shut for ten minutes of play
        // (the rules ask factions28FightClosed through Factions28Broken).
        void Factions28FightScatter(int yard){
            var y=factions28Brawls[yard];
            factions28FightClosed[yard]=600;
            y.scatter=true;y.on=false;y.gunfight=false;
            int speaker=Factions28FightSpeaker(yard);
            if(speaker>=0)Factions28FightSay(speaker,"police");
            for(int p=0;p<Factions28Seats;p++)if(factions28Who[p].here&&factions28Mood[yard,p].state>Faction28State.Watching)Factions28FightOver(yard,p,false);
        }

        // ------------------------------------------------------------ host, every step, hostile or not
        void Factions28FightRelease(int yard){
            for(int i=yard*6;i<yard*6+6;i++){
                var m=factions28Members[i];
                factions28Fighters[i].wind=0;factions28Fighters[i].place=-1;
                if(m.role!=Faction28Role.Attack&&m.role!=Faction28Role.Wait&&m.role!=Faction28Role.Pistol&&m.role!=Faction28Role.Cover)continue;
                m.role=Faction28Role.None;m.target=-1;m.arm=Faction28Arm.None;m.pace=0;
                if(m.pose==Life21Pose.Guard||m.pose==Life21Pose.Calm||m.pose==Life21Pose.Crouch)m.pose=Life21Pose.None;
            }
        }
        void Factions28FightSettle(float dt){
            float now=factions28FightNow;
            // A bike stands again on the next game day, or after 5 minutes with nobody within 95 m.
            for(int b=0;b<factions28Bikes.Length;b++){
                var bike=factions28Bikes[b];
                if(!bike.fallen)continue;
                if(missions13Day!=factions28FightBikeDay[b]||now-factions28FightBikeSeen[b]>=300){bike.fallen=false;continue;}
                for(int p=0;p<Factions28Seats;p++)
                    if(factions28Who[p].here&&(factions28Who[p].map-bike.map).sqrMagnitude<95*95)factions28FightBikeSeen[b]=now;
            }
            for(int i=0;i<12;i++){
                var m=factions28Members[i];var s=factions28Fighters[i];
                // The roster counts the time on the ground. If nobody did, up after a few seconds more.
                if(!m.down)s.wasDown=false;
                else{
                    if(!s.wasDown){s.wasDown=true;s.floor=m.downFor>0?m.downFor:Factions28Brawl.Fall;}
                    s.floor-=dt;
                    var f=Factions28FightBody(m);
                    if(!m.dead&&s.floor<-5&&(f==null||f.rag==null)){m.down=false;m.downFor=0;s.wasDown=false;}
                }
                if(m.present&&m.health<=0&&!m.down&&!m.outOfFight&&!m.dead)m.health=Factions28Brawl.Full;
            }
            for(int yard=0;yard<2;yard++){
                var y=factions28Brawls[yard];
                factions28FightClosed[yard]=Mathf.Max(0,factions28FightClosed[yard]-dt);
                bool hot=false,calm=true;
                for(int p=0;p<Factions28Seats;p++){
                    hot|=Factions28FightHot(yard,p);
                    if(factions28Who[p].here&&factions28Mood[yard,p].state>Faction28State.Watching)calm=false;
                }
                if(y.on&&!hot){y.on=false;y.back=0;Factions28FightRelease(yard);}
                if(y.scatter)Factions28FightLeaves(yard,dt);
                if(calm&&y.dirty&&!y.on&&y.back<=0&&now-y.struckAt>3&&!Factions28FightWatched(yard))Factions28FightHeal(yard);
                if(Guns27Live&&!y.scatter)Factions28FightAim(yard,dt);
            }
        }
        // Away from the road until nobody can see them. Past the leash, so not through Factions28Walk.
        void Factions28FightLeaves(int yard,float dt){
            var y=factions28Brawls[yard];bool any=false;
            var way=-factions28FightV[yard];
            for(int i=yard*6;i<yard*6+6;i++){
                var m=factions28Members[i];
                if(!m.present||m.dead)continue;
                if(m.down){any=true;continue;}
                float nearest=float.MaxValue;
                for(int p=0;p<Factions28Seats;p++)if(factions28Who[p].here)nearest=Mathf.Min(nearest,(factions28Who[p].map-m.map).sqrMagnitude);
                if(nearest>95*95){m.present=false;m.role=Faction28Role.None;continue;}
                any=true;
                var next=m.map+way*(Factions28Brawl.Walk*1.3f*dt);
                if(Factions28Bars(next,yard)||Factions28Treads(m.map,next))
                    next=m.map+(way+factions28FightU[yard]).normalized*(Factions28Brawl.Walk*1.3f*dt);
                if(!Factions28Bars(next,yard)&&!Factions28Treads(m.map,next))m.map=next;
                m.role=Faction28Role.Wait;m.pose=Life21Pose.None;m.arm=Faction28Arm.None;m.seated=false;
                m.face=m.map+way;m.heading=FolkTurn(m.heading,Heading(way),6*dt);m.pace=1;
            }
            if(!any)y.scatter=false;
        }
        // Somebody in the yard is close enough to see them get up whole again.
        bool Factions28FightWatched(int yard){
            for(int p=0;p<Factions28Seats;p++){
                var w=factions28Who[p];
                if(!w.here||Factions28FightOutside(w.map,yard)>0)continue;
                for(int i=yard*6;i<yard*6+6;i++){
                    var m=factions28Members[i];
                    if(m.present&&!m.dead&&(m.map-w.map).sqrMagnitude<30*30)return true;
                }
            }
            return false;
        }
        // All over: they stand as before the fight. The dead stay dead.
        void Factions28FightHeal(int yard){
            var y=factions28Brawls[yard];
            for(int i=yard*6;i<yard*6+6;i++){
                var m=factions28Members[i];
                if(m.dead)continue;
                if(m.pose==Life21Pose.Winded)m.seated=false;
                if(m.pose==Life21Pose.HandsUp||m.pose==Life21Pose.Winded)m.pose=Life21Pose.None;
                m.outOfFight=false;m.health=Factions28Brawl.Full;m.harm=0;m.arm=Faction28Arm.None;
                if(!m.down)m.downFor=0;
            }
            y.joined=0;y.gunfight=y.dirty=false;
            for(int p=0;p<Factions28Seats;p++){
                factions28FightDeadly[yard*Factions28Seats+p]=factions28FightFelled[yard*Factions28Seats+p]=false;
                factions28FightRanDown[yard*Factions28Seats+p]=0;
            }
        }
        // A pistol held on one of them for a second and a half is a provocation.
        void Factions28FightAim(int yard,float dt){
            var y=factions28Brawls[yard];
            bool held=false;
            if(guns27Aiming&&lens!=null&&(factions28FightCentre[yard]-player).sqrMagnitude<80*80){
                var eye=lens.transform.position;var look=lens.transform.forward;
                for(int i=yard*6;i<yard*6+6&&!held;i++){
                    var m=factions28Members[i];
                    if(!m.present||m.dead||(m.map-player).sqrMagnitude>25*25)continue;
                    var to=data.World(m.map,1.2f)-eye;float along=Vector3.Dot(to,look);
                    held=along>0&&to.sqrMagnitude-along*along<.6f*.6f;
                }
            }
            if(!held){y.aim=Mathf.Min(0,y.aim+dt);return;}       // let go: from nothing again
            if((y.aim+=dt)<1.5f)return;
            y.aim=-3;y.dirty=true;y.struckAt=factions28FightNow;
            Factions28Provoke(yard,Factions28Me,false,2);
        }
    }
}
