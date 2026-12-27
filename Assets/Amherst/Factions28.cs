using UnityEngine;

// Factions28: two groups with a yard each (DESIGN.md of the feature).
// This file: what every part shares, the byte in Folk, and the calls from the game into the feature.
// The other parts: Factions28Rules and Life; Fight and Net; Looks, Yard and Hud.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial class Folk { public byte faction28; }        // 1 + member index, 0: an ordinary person

        // ------------------------------------------------------------ shared data: whoever is named may write it
        enum Faction28State:byte{Unaware,Watching,First,Last,Hostile,Searching,Calming}
        enum Faction28Hit:byte{Fist,ThirdFist,Bat,Knife,Bullet,Head,Car,Bump,Miss}
        enum Faction28Role:byte{None,Attack,Wait,Pistol,Cover,Warn,Line,Search,Leave}
        enum Faction28Arm:byte{None,Bat,Pistol}

        sealed class Faction28Who {                 // one player. Fight and co-op fill it before each rules step
            public bool here,foot,armed,busy,held,down,outward,leavingCar,braking,chased,immune;
            //          busy: mission, race, passenger.  held: menu, window, phone.  immune: 15 s after a teleport
            public Vector2 map,vel;public float heading,health,speed;
        }
        sealed class Faction28Mood {                // one per yard and player. The rules write it
            public Faction28State state;public float clock,peace,welcome;
            public int grudge,warner=-1,visits;public bool blood,theyBegan;
            public Vector2 exit;public byte reason;          // reason: 0 yard, 1 bike, 2 provoked, 3 attacked
        }
        sealed class Faction28Member {              // twelve: 0-5 Overdues, 6-11 Loose Gravel
            public int index,yard,slot=-1;                   // slot: the body on this machine
            public bool present,outOfFight,down,dead,seated,onFoot;
            public Vector2 map,goal,face;public float heading,pace,phase,health,harm,downFor;
            public Life21Pose pose;public Faction28Role role;public Faction28Arm arm;
            public byte swing,blow,hurt;                     // counters: a change starts the animation
            public int target=-1;                            // which player
        }
        sealed class Faction28Bike { public Vector2 map;public float yaw,fall;public bool fallen; }

        // Factions28Start makes every element, before any tick. P2 and P3 change the fields and never replace an element.
        readonly Faction28Who[] factions28Who=new Faction28Who[4];            // 0 host, 1-3 guests
        readonly Faction28Mood[,] factions28Mood=new Faction28Mood[2,4];
        readonly Faction28Member[] factions28Members=new Faction28Member[12];
        readonly Faction28Bike[] factions28Bikes=new Faction28Bike[4];
        bool Factions28Host=>!coop16Client;                                    // rules run only here
        bool Factions28Member(Folk f)=>f.alive&&f.faction28!=0;
        int Factions28Me=>coop16Client?Coop16Me:0;                             // own number in factions28Who
        int Factions28Bodies{get{                                              // members with a slot here
            int n=0;
            foreach(var m in factions28Members)if(m!=null&&m.slot>=0)n++;
            return n;
        }}

        // ------------------------------------------------------------ calls from the game
        partial void Factions28ProbeBegin();
        // P1 adds its own work to these three and keeps what is here: the other parts have no other way in.
        void Factions28Start(){
            for(int i=0;i<factions28Who.Length;i++)factions28Who[i]=new Faction28Who();
            for(int y=0;y<factions28Mood.GetLength(0);y++)
                for(int p=0;p<factions28Mood.GetLength(1);p++)factions28Mood[y,p]=new Faction28Mood();
            for(int i=0;i<factions28Members.Length;i++)factions28Members[i]=new Faction28Member{index=i,yard=i/6};
            for(int i=0;i<factions28Bikes.Length;i++)factions28Bikes[i]=new Faction28Bike();
            Factions28NetStart();Factions28FightStart();Factions28LooksStart();Factions28YardStart();Factions28HudStart();
        }
        void Factions28Load(Valley.Store s){}
        void Factions28Save(Valley.Store s){}
        void Factions28Tick(float dt){}
        void Factions28Late(float dt){Factions28YardLate(dt);Factions28HudLate(dt);}   // every frame, also paused
        void Factions28Reset(){
            Factions28NetReset();Factions28FightReset();Factions28LooksReset();Factions28YardReset();Factions28HudReset();
        }
        void Factions28Dispose(){
            Factions28HudDispose();Factions28YardDispose();Factions28LooksDispose();Factions28FightDispose();Factions28NetDispose();
        }
        bool Factions28Step(Folk f)=>false;                  // true: a member, already placed this frame
        void Factions28Fell(int slot){}                      // Rag10Hit just put this member down
        bool Factions28MayRise(Folk f)=>false;               // their time on the ground is over
        void Factions28Up(Folk f){}                          // on their feet again: the roster takes this place
        bool Factions28Keeps(int slot,bool wanted)=>false;   // guest: this slot is a member's. wanted: the host's list needs it
        void Factions28Fault(System.Exception e){}
    }
}
