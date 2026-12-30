using System;
using UnityEngine;

namespace Amherst
{
    // Row indices are save bits. Only wire and how go over the network.
    internal static class Arms29
    {
        internal const int Count=14, Carbine81=12, FirstGun=7;
        internal const float ShotLimit=100, SpreadDelay=.15f, SpreadRecovery=3, HeardInterval=.5f;
        internal const int BoxMinutes=48, PlaceCount=25, BoxCount=14;
        internal const float BreakWeight=.3f, AlarmSeconds=8;
        internal const int BreakStars=1, WindowMemory=32, WindowDraw=8, GangHealth=90, MuggerDivisor=17;

        [Flags] internal enum Carrier { None=0, Police=1, Gravel=2, Overdues=4, Folk=8 }
        internal enum Grip { Empty, One, Two, Together, Apart }

        internal struct Row
        {
            public string name,hud,art; // art is the suffix after arms29_, null for existing shapes
            public int kind,wire,how,thirdHow;
            public Grip hands;
            // Metres, seconds, degrees. Flat body harm to near, then two linear segments.
            public float range,harm,thirdHarm,near,middle,midHarm,farHarm,head,headScale;
            public int pellets,magazine,most,hipBurst,wallPuffs;
            public float aimDelay,drawDelay,rate,reload,spread,spreadMore,spreadMax,hip,kick,kickCm,heard,fov,eyeFov;
            public bool scope;
            public float scopeSpeed;
            public int scopePixels;
            // Swings use range for reach and heard for metal/glass (including a box).
            public float swing,lands,interrupt,push,weight,officerWeight,scare,gangHarm;
            public int falls,stars,officerStars;
            // Rounds include the magazine. Own box replaces the ordinary allotment.
            public int pickup,box,ownBox,officerDrop,folkDrop,gangDrop;
            public int breaks,wood,boxBlows;
            public float breakRange;
            public bool tire,window;
            // Later permissions are separate and inactive.
            public Carrier carry,later;
            public int policeStars,policeCount,policeMinRange,gravelGrudge,gravelCount,overduesMember,folkPercent;
        }

        internal static readonly Row[] Rows={
            new Row {name="-",hud="-",kind=0,wire=0,how=0,thirdHow=1,
                harm=12,thirdHarm=25,swing=.34f,lands=.13f,range=1.7f,falls=3,push=2.8f,gangHarm=13,
                weight=.5f,stars=1,officerWeight=1,officerStars=2},
            new Row {name="Knife",hud="KNIFE",kind=1,wire=1,how=3,hands=Grip.One,
                harm=50,swing=.24f,lands=.09f,range=1.5f,falls=1,push=3.8f,gangHarm=13,
                weight=1.5f,stars=2,officerWeight=2,officerStars=3,scare=9.5f,breaks=40,tire=true},
            new Row {name="Bat",hud="BAT",art="bat",kind=1,wire=3,how=2,hands=Grip.Two,
                harm=34,swing=.70f,lands=.22f,range=2.1f,falls=1,push=4.5f,gangHarm=30,interrupt=.36f,
                weight=.5f,stars=1,officerWeight=1,officerStars=2,breaks=250,window=true,heard=20,
                carry=Carrier.Gravel|Carrier.Overdues},
            new Row {name="Hammer",hud="HAMMER",art="hammer",kind=1,wire=32,how=32,hands=Grip.One,
                harm=22,swing=.30f,lands=.10f,range=1.7f,falls=2,interrupt=.5f,push=2.8f,gangHarm=20,
                weight=1.5f,stars=2,officerWeight=2,officerStars=3,breaks=250,window=true,boxBlows=3,heard=20},
            new Row {name="Crowbar",hud="CROWBAR",art="crowbar",kind=1,wire=33,how=33,hands=Grip.Two,
                harm=30,swing=.48f,lands=.18f,range=1.9f,falls=2,push=3.6f,gangHarm=30,
                weight=1.5f,stars=2,officerWeight=2,officerStars=3,breaks=250,window=true,boxBlows=1,heard=6,
                later=Carrier.Overdues,overduesMember=2},
            new Row {name="Ax",hud="AX",art="axe",kind=1,wire=34,how=34,hands=Grip.Two,
                harm=60,swing=.80f,lands=.32f,range=1.9f,falls=1,push=3.8f,gangHarm=45,
                weight=1.5f,stars=2,officerWeight=2,officerStars=3,scare=6,
                breaks=250,wood=2500,tire=true,window=true,boxBlows=2,heard=25},
            new Row {name="Sledgehammer",hud="SLEDGEHAMMER",art="sledgehammer",kind=1,wire=35,how=35,hands=Grip.Two,
                harm=80,swing=1.15f,lands=.50f,range=2,falls=1,push=6.5f,gangHarm=60,
                weight=1.5f,stars=2,officerWeight=2,officerStars=3,breaks=2500,window=true,boxBlows=1,heard=30,
                later=Carrier.Gravel},
            new Row {name="Pistol",hud="PISTOL",kind=2,wire=2,how=5,hands=Grip.Together,
                harm=40,head=100,pellets=1,range=90,rate=3,magazine=12,most=60,reload=1.2f,
                kick=4,kickCm=1.5f,heard=120,fov=45,eyeFov=48,hipBurst=1,wallPuffs=1,
                pickup=12,box=6,officerDrop=12,folkDrop=6,gangDrop=6,breaks=100,tire=true,window=true,
                carry=Carrier.Police|Carrier.Gravel|Carrier.Overdues|Carrier.Folk,folkPercent=4},
            new Row {name="Revolver",hud="REVOLVER",art="revolver",kind=2,wire=36,how=36,hands=Grip.Together,
                harm=65,near=20,middle=60,midHarm=45,farHarm=30,head=100,pellets=1,range=110,
                drawDelay=.25f,rate=2,magazine=6,most=36,reload=2.4f,spread=.15f,spreadMore=.9f,spreadMax=1.8f,hip=1.5f,
                kick=11,kickCm=3,heard=140,fov=45,eyeFov=48,hipBurst=1,wallPuffs=1,
                pickup=12,box=6,ownBox=12,gangDrop=6,breaks=100,tire=true,window=true,later=Carrier.Overdues},
            new Row {name="Double-barreled shotgun",hud="SHOTGUN",art="shotgun",kind=3,wire=37,how=37,hands=Grip.Apart,
                harm=18,near=8,middle=20,midHarm=11,farHarm=4,headScale=1.3f,pellets=8,range=45,
                drawDelay=.25f,rate=2.5f,magazine=2,most=24,reload=2,spread=2.4f,hip=4,
                kick=8,kickCm=6,heard=160,fov=45,eyeFov=48,hipBurst=1,wallPuffs=4,
                pickup=8,box=4,ownBox=8,officerDrop=4,breaks=250,breakRange=10,tire=true,window=true,
                later=Carrier.Police|Carrier.Gravel,policeStars=5,policeCount=1,policeMinRange=6,gravelGrudge=3,gravelCount=1},
            new Row {name="Hunting rifle",hud="RIFLE",art="rifle",kind=3,wire=38,how=38,hands=Grip.Apart,
                harm=100,head=100,pellets=1,range=130,aimDelay=.6f,drawDelay=.25f,rate=.75f,magazine=5,most=25,
                reload=2.6f,spread=.03f,hip=4,kick=6,kickCm=5,heard=220,scope=true,fov=45,eyeFov=14,scopeSpeed=.3f,scopePixels=512,
                hipBurst=1,wallPuffs=1,pickup=10,box=5,ownBox=10,breaks=250,tire=true,window=true},
            new Row {name="Old submachine gun",hud="SUBMACHINE GUN",art="smg",kind=3,wire=39,how=39,hands=Grip.Apart,
                harm=22,near=20,middle=50,midHarm=13,farHarm=9,headScale=2,pellets=1,range=100,
                drawDelay=.25f,rate=9,magazine=30,most=120,reload=1.9f,spread=.35f,spreadMore=.28f,spreadMax=1.6f,hip=3,
                kick=1.2f,kickCm=1,heard=130,fov=48,eyeFov=50,hipBurst=3,wallPuffs=1,
                pickup=60,box=30,ownBox=60,breaks=100,tire=true,window=true},
            new Row {name="Police carbine",hud="CARBINE",art="carbine",kind=3,wire=40,how=40,hands=Grip.Apart,
                harm=32,near=30,middle=75,midHarm=24,farHarm=15,headScale=2,pellets=1,range=125,
                drawDelay=.25f,rate=10,magazine=30,most=120,reload=2,spread=.16f,spreadMore=.16f,spreadMax=1,hip=2.4f,
                kick=1.5f,kickCm=1.2f,heard=170,fov=45,eyeFov=42,hipBurst=3,wallPuffs=1,
                pickup=30,box=15,officerDrop=30,breaks=100,tire=true,window=true,carry=Carrier.Police,policeStars=5},
            new Row {name="Special order rifle",hud="SPECIAL",art="special84",kind=3,wire=41,how=41,hands=Grip.Apart,
                harm=54,near=40,middle=85,midHarm=42,farHarm=32,head=100,pellets=1,range=130,
                drawDelay=.32f,rate=5,magazine=30,most=150,reload=2.65f,spread=.12f,spreadMore=.4f,spreadMax=2,hip=4,
                kick=7,kickCm=5,heard=280,fov=44,eyeFov=46,hipBurst=1,wallPuffs=1,
                pickup=30,box=0,ownBox=0,breaks=250,tire=true,window=true}
        };

#if AMHERST_TESTS
        // D 1a simulation results for the Use probe, indexed by row - FirstGun.
        // These include misses. -1 means no figure published for this band.
        internal struct Benchmark
        {
            public (int m5,int m15,int m40,int m100) body;
            public (int m15,int m40,int m100) held;
            public (float m5,float m10,float m12,float m15,float m20,float m50,float m60to90,float m100to130,float threeAt10) seconds;
        }
        internal const int BodyTrials=6000, TimeTrials=3000;
        internal const float TargetHalfWidth=.28f, TargetHeight=1.5f, HeadRadius=.17f, TurnSeconds=.35f;
        internal static readonly Benchmark[] Benchmarks={
            new Benchmark {body=(40,40,40,0),held=(-1,-1,-1),seconds=(.67f,.67f,.67f,.67f,.67f,.67f,.67f,-1,2.7f)},
            new Benchmark {body=(65,65,55,33),held=(-1,-1,-1),seconds=(.50f,.50f,.50f,.50f,.50f,.50f,1,1.5f,2.5f)},
            new Benchmark {body=(144,58,5,0),held=(-1,-1,-1),seconds=(0,.10f,.39f,.99f,3.1f,-1,-1,-1,3)},
            new Benchmark {body=(100,100,100,100),held=(-1,-1,-1),seconds=(.60f,.60f,.60f,.60f,.60f,.60f,.60f,.60f,3.3f)},
            new Benchmark {body=(22,22,16,5),held=(18,4,0),seconds=(.44f,.44f,.45f,.48f,.58f,6,-1,-1,2.1f)}
        };
#endif

        internal static readonly int SpecialTown84=Array.FindIndex(Rows,r=>r.name=="Special order rifle");
        internal static int OfWire(int wire){
            for(int i=1;i<Count;i++)if(Rows[i].wire==wire)return i;
            return 0;
        }

        // One hit. Combo how=1 uses thirdHarm. Sum pellets per victim before applying ShotLimit.
        internal static float Harm(int row,float distance,bool head){
            if((uint)row>=Count)return 0;
            ref readonly var r=ref Rows[row];
            if(!(distance<=r.range))return 0;
            if(head&&r.head>0)return r.head;
            float amount=r.harm;
            if(r.middle>0&&distance>r.near)
                amount=distance<=r.middle
                    ? r.harm+(r.midHarm-r.harm)*((distance-r.near)/(r.middle-r.near))
                    : r.midHarm+(r.farHarm-r.midHarm)*((distance-r.middle)/(r.range-r.middle));
            return head&&r.headScale>0?amount*r.headScale:amount;
        }
    }

    public sealed partial class Homecoming
    {
        int arms29Held,arms29Own,arms29ReloadRow;
        readonly int[] arms29Mag=new int[Arms29.Count],arms29Rounds=new int[Arms29.Count];
        readonly float[] arms29Cool=new float[Arms29.Count];

        bool Arms29Owns(int row)=>row>0&&row<Arms29.Count&&(arms29Own&(1<<row))!=0;
        bool Arms29Any {
            get {
                for(int i=1;i<Arms29.Count;i++)if(Arms29Owns(i))return i<Arms29.FirstGun||Guns27Live;
                return false;
            }
        }
        // Common gate, with the gun-specific check made against the destination before drawing.
        // A stagger delays the next swing without putting away the tool in hand.
        bool Arms29CanHold=>rooms19Room==null&&Feet13&&!Move10Limp&&(!Move10Busy||Arms29Brief)
            &&!inspecting&&!aboard14&&!Coop16Riding
            &&!up14&&Valley.Page==0&&!cleanFrame&&street13Outcome==0&&!Pad16.OverMenu
            &&!Skills16InWater&&Valley.OnSurface!=Valley.Ground.Water&&!Guns27HandsFull
            &&(arms29Held<Arms29.FirstGun||Guns27Live);

        // A jump, a landing or a blow: the weapon stays in the hand, it only cannot be used. Climbing and swimming need both hands.
        bool Arms29Brief=>m10State==M10.Air||m10State==M10.Land||m10State==M10.Roll||m10State==M10.Stagger;
        void Arms29Draw(int row){
            if(arms29Held==2||bat132Active)Bat132Cancel();
            arms29Burst=0;arms29AimTime=0;
            guns27Reload=0;arms29ReloadRow=0;guns27Clicking=guns27Aiming=false;street13Swing=-1;
            arms29Held=0;
            if(!Arms29Owns(row)||!Arms29CanHold||row>=Arms29.FirstGun&&!Guns27Live)return;
            arms29Held=row;
            arms29Cool[row]=Math.Max(arms29Cool[row],Arms29.Rows[row].drawDelay);
        }
        bool Arms29Give(int row,int rounds){
            if(row<=0||row>=Arms29.Count)return false;
            bool fresh=!Arms29Owns(row);
            ref readonly var r=ref Arms29.Rows[row];
            int add=Math.Min(Math.Max(rounds,0),r.most-arms29Rounds[row]);
            if(!fresh&&add<=0)return false;
            arms29Own|=1<<row;
            if(!fresh&&arms29Mag[row]<=0)arms29Refill|=1<<row;
            arms29Rounds[row]+=add;
            if(fresh){
                arms29Mag[row]=Math.Min(r.magazine,arms29Rounds[row]);
                wheelRows70[WheelSlot70(row)]=row;     // the wheel shows the newest find first
                if(arms29Held==0)Arms29Draw(row);
            }
            return true;
        }
        bool Arms29Fill(int own){
            bool changed=false;
            for(int i=Arms29.FirstGun;i<Arms29.Count;i++){
                if(!Arms29Owns(i))continue;
                ref readonly var r=ref Arms29.Rows[i];
                changed|=Arms29Give(i,i==own&&r.ownBox>0?r.ownBox:r.box);
            }
            return changed;
        }

        void Arms29Tick(float dt){
            Arms29ChooseTick(dt);
            Arms29PlacesTick(dt);
            Arms29ProbeTick();
        }
        void Arms29Dispose(){
            WheelClose70();
            if(wheelAtlas70)Destroy(wheelAtlas70);
            Arms29PlacesDispose();
            Arms29ArtDispose();
            Arms29HandDispose();
        }
        partial void Arms29HandDispose();
        partial void Arms29ArtStart();
        partial void Arms29ArtDispose();
        partial void Arms29ArtPut(Street20Props into,int row,Matrix4x4 at,float work,bool far);
        partial void Arms29PlacesTick(float dt);
        partial void Arms29PlacesLate(float dt);
        partial void Arms29PlacesDispose();
        partial void Arms29BoxStruck(Vector2 from,Vector2 dir,int row,ref bool hit);
        partial void Arms29PlacesPack(bool load,int[] minutes);
        partial void Arms29ChooseTick(float dt);
        partial void Arms29SaveTo(Valley.Store s);
        partial void Arms29LoadFrom(Valley.Store s);
        partial void Arms29ProbeTick();
        partial void Arms29TestArt(ref bool done);
        partial void Arms29TestPlaces(ref bool done);
        partial void Arms29TestUse(ref bool done);
        partial void Arms29TestChoose(ref bool done);
    }

    public sealed partial class Neighborhood
    {
        partial void Arms29Walls(Solid8World w,Vector2Int key,Solid8World.CellShapes into);
    }
}
