using System.IO;
using Newtonsoft.Json.Linq;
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
        // Seats: 0 the host, 1-3 its guests, 1-4 on a dedicated server.
        const int Factions28Seats=Net16.Net16Session.MaxPeers;

        sealed class Faction28Who {                 // one player. Fight and co-op fill it before each rules step
            public bool here,foot,armed,busy,held,down,outward,leavingCar,braking,chased,immune;
            //          busy: mission, race, passenger.  held: menu, window, phone.  immune: 15 s after a teleport
            public bool saddle;                     // on the motorcycle and all but stopped: in reach as on foot
            public bool silent;                     // a guest nothing is heard of: nobody swings at them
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
        readonly Faction28Who[] factions28Who=new Faction28Who[Factions28Seats];       // by seat
        readonly Faction28Mood[,] factions28Mood=new Faction28Mood[2,Factions28Seats];
        readonly Faction28Member[] factions28Members=new Faction28Member[12];
        readonly Faction28Bike[] factions28Bikes=new Faction28Bike[4];
        bool Factions28Host=>!coop16Client;                                    // rules run only here
        bool Factions28Member(Folk f)=>f.alive&&f.faction28!=0;
        int Factions28Me=>coop16Client&&(uint)Coop16Me<Factions28Seats?Coop16Me:0;   // own number in factions28Who
        int Factions28Bodies{get{                                              // members with a slot here
            int n=0;
            foreach(var m in factions28Members)if(m!=null&&m.slot>=0)n++;
            return n;
        }}

        // ------------------------------------------------------------ calls from the game
        partial void Factions28ProbeBegin();
        // Valley.Disable("factions28") switches all of it off, and nothing else.
        bool Factions28Off=>factions28Members[0]==null||Valley.Failed("factions28");
        float factions28RulesFor;
        // what each body was last shown doing
        readonly byte[] factions28Hurts=new byte[12];
        readonly float[] factions28Gait=new float[12],factions28Look2=new float[12];
        readonly int[] factions28Head={-1,-1,-1,-1};            // two heads a yard follow the own player
        partial void Factions28ArmsLate(float dt);              // the fight's swings, on top of the posed bodies

        // P1 adds its own work to these three and keeps what is here: the other parts have no other way in.
        void Factions28Start(){
            // Nothing here may reach PlayStart: that would switch off the street, not just the gangs.
            try{Factions28Build();}
            catch(System.Exception e){Factions28Fault(e);}
        }
        void Factions28Build(){
            for(int i=0;i<factions28Who.Length;i++)factions28Who[i]=new Faction28Who();
            for(int y=0;y<factions28Mood.GetLength(0);y++)
                for(int p=0;p<factions28Mood.GetLength(1);p++)factions28Mood[y,p]=new Faction28Mood();
            for(int i=0;i<factions28Members.Length;i++)factions28Members[i]=new Faction28Member{index=i,yard=i/6};
            for(int i=0;i<factions28Bikes.Length;i++)factions28Bikes[i]=new Faction28Bike();
            Factions28Muster();
            Factions28NetStart();Factions28FightStart();Factions28LooksStart();Factions28YardStart();Factions28HudStart();
            Factions28Roads();
            Factions28Verges();
            Factions28LoadLines();
        }
        // Copies, so that the rules need no loaded streets.
        void Factions28Roads(){
            foreach(var list in factions28Roads)list.Clear();
            foreach(var road in data.roads)
                for(int s=1;s<road.points.Length;s++)
                    Factions28AddRoad(road.points[s-1],road.points[s],
                        Mathf.Max(WorldData.HalfRoad(road,s,0),WorldData.HalfRoad(road,s,1)));
        }
        // The lines are text only: without them the members are silent, and everything else works.
        void Factions28LoadLines(){
            try{
                var path=Path.Combine(Application.streamingAssetsPath,"Activities","factions28.json");
                if(!File.Exists(path))return;
                var all=JObject.Parse(File.ReadAllText(path));
                for(int y=0;y<2;y++){
                    var yard=all[y==0?"overdues":"gravel"];
                    for(int s=0;s<factions28Situations.Length;s++)
                        if(yard?[factions28Situations[s]] is JArray list)Factions28SetLines(y,s,list.ToObject<string[]>());
                }
            }catch(System.Exception e){Debug.LogWarning("AMHERST factions28 lines: "+e.Message);}
        }
        void Factions28Load(Valley.Store s){
            if(Factions28Off)return;
            try{Factions28Read(s);}catch(System.Exception e){Factions28Fault(e);}
        }
        // A guest writes nothing: what is in the store stays as it was.
        void Factions28Save(Valley.Store s){
            if(Factions28Off||coop16Client)return;
            try{Factions28Write(s);}catch(System.Exception e){Factions28Fault(e);}
        }
        void Factions28Tick(float dt){
            if(Factions28Off||dt<=0)return;
            try{
                // A part that caught its own fault has already cleared up: nothing after it may bring anybody back.
                Factions28Players();
                if(Factions28Off)return;
                if(Factions28Host){
                    // At once after a start or a load: the members are there in the first picture.
                    factions28RulesFor=factions28Counted?Mathf.Min(factions28RulesFor+dt,.5f):.1f;
                    while(factions28RulesFor>=.1f){factions28RulesFor-=.1f;Factions28Rules(.1f);}
                    if(Factions28Off)return;
                    Factions28FightTick(dt);
                    if(Factions28Off)return;
                    Factions28Routine(dt);
                    Factions28NetPush(dt);
                }
                if(Factions28Off)return;
                Factions28Lying(dt);
                Factions28Flesh(dt);
                var me=factions28Who[Factions28Me];
                if(me.here)for(int y=0;y<2;y++)if((me.map-factions28Centre[y]).sqrMagnitude<60*60)factions28Seen[y]=true;
            }catch(System.Exception e){Factions28Fault(e);}
        }
        void Factions28Late(float dt){                          // every frame, also paused
            if(Factions28Off)return;
            try{
                Factions28ArmsLate(dt);
                if(Factions28Off)return;
                Factions28YardLate(dt);
                if(Factions28Off)return;
                Factions28HudLate(dt);
            }catch(System.Exception e){Factions28Fault(e);}
        }
        void Factions28Reset(){
            try{Factions28Teleported();}
            catch(System.Exception e){Factions28Fault(e);}
        }
        void Factions28Teleported(){
            Factions28NetReset();Factions28FightReset();Factions28LooksReset();Factions28YardReset();Factions28HudReset();
            if(Factions28Off)return;
            int me=Factions28Me;
            for(int y=0;y<2;y++){
                Factions28Quiet(y,me);factions28Case[y,me].Forget();
                // Put back to their places at the next step, unless somebody else is there to see it.
                if(!coop16On||!Factions28Others(y,me))factions28Stale[y]=true;
                factions28Mood[y,me].welcome=0;factions28Mood[y,me].visits=0;
            }
            foreach(var m in factions28Members)m.slot=-1;       // a teleport has cleared every body
        }
        bool Factions28Others(int yard,int me){
            for(int p=0;p<Factions28Seats;p++){
                var w=factions28Who[p];
                if(p!=me&&w.here&&(w.map-factions28Centre[yard]).sqrMagnitude<200*200)return true;
            }
            return false;
        }
        void Factions28Dispose(){
            try{
                Factions28HudDispose();Factions28YardDispose();Factions28LooksDispose();Factions28FightDispose();Factions28NetDispose();
            }catch(System.Exception e){Debug.LogException(e);}
        }

        // ------------------------------------------------------------ the world, as the rules and daily life ask it
        bool Factions28Sight(Faction28Member m,Vector2 p)=>Street13Line(m.map,p);
        bool Factions28Officer(Vector2 at,float metres)=>Street13PoliceWithin(at,metres);
        // Inside a player's car, or near enough to walk into it.
        static bool Factions28CarAt(Vector2 p,Vector2 car,float bearing){
            var d=p-car;
            if(d.sqrMagnitude>16)return false;
            var ahead=new Vector2(Mathf.Sin(bearing),-Mathf.Cos(bearing));
            return Mathf.Abs(Vector2.Dot(d,ahead))<2.7f&&Mathf.Abs(d.x*ahead.y-d.y*ahead.x)<1.35f;
        }
        bool Factions28Solid(Vector2 p,int yard){
            if(Factions28Bars(p,yard))return true;
            if(!coop16ServerOn&&Factions28CarAt(p,walking?parked:player,walking?parkedHeading:heading))return true;
            if(coop16On)for(int id=1;id<Factions28Seats;id++){
                var g=coop16Guests[id];
                if(g==null||!g.here||!g.heard)continue;
                if((g.flags&F16Parked)!=0&&Factions28CarAt(p,g.parkedMap,g.parkedHeading))return true;
                if((g.flags&F16Walking)==0&&Factions28CarAt(p,g.map,g.heading))return true;
            }
            return town.Tile(p)!=null&&town.Blocked(p,.3f);      // streets that are not loaded hold nothing against them
        }
        // Host: a line was picked. It is shown here if the own player is near, and sent to the guests who are.
        void Factions28Voice(int member,byte situation,byte line,string text){
            if(!coop16ServerOn&&(factions28Members[member].map-player).sqrMagnitude<40*40)Factions28Spoken(member,text);
            Factions28SendSay(member,situation,line);
        }

        // ------------------------------------------------------------ bodies (section 6), on every machine
        // The member a slot belongs to, or null.
        Faction28Member Factions28Whose(int slot){
            if(Factions28Off||!folkReady||(uint)slot>=(uint)folks.Length)return null;
            var f=folks[slot];
            return f.alive&&f.faction28>0&&f.faction28<=12?factions28Members[f.faction28-1]:null;
        }
        partial void Factions28Lies(Faction28Member m,ref bool lies)=>lies=Factions28Whose(m.slot)==m&&Guns27Dead(folks[m.slot]);
        // Time on the ground runs out. Without a body there is nobody to get up: the host clears it.
        void Factions28Lying(float dt){
            foreach(var m in factions28Members){
                if(m.downFor>0)m.downFor=Mathf.Max(0,m.downFor-dt);
                if(!Factions28Host||!m.down||m.dead||m.downFor>0)continue;
                if(Factions28Whose(m.slot)!=m||folks[m.slot].rag==null)m.down=false;
            }
        }
        void Factions28Flesh(float dt){
            if(coop16ServerOn||!folkReady)return;
            var eye=FolkEye;
            if((eye-factions28Centre[0]).sqrMagnitude>400*400&&(eye-factions28Centre[1]).sqrMagnitude>400*400&&
                Factions28Bodies==0)return;
            // A body whose member has another one by now.
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(f.alive&&f.faction28!=0&&(f.faction28>12||factions28Members[f.faction28-1].slot!=i))FolkRemove(i);
            }
            Factions28Heads();
            for(int i=0;i<12;i++){
                var m=factions28Members[i];
                var f=m.slot>=0&&Factions28Whose(m.slot)==m?folks[m.slot]:null;
                if(f==null)m.slot=-1;
                float far=(m.map-eye).sqrMagnitude;
                bool stands=(m.present||m.dead&&f!=null&&f.rag!=null)&&far<(f!=null?175*175:160*160);
                if(!stands){
                    if(f!=null){FolkRemove(m.slot);m.slot=-1;}
                    continue;
                }
                if(f==null){f=Factions28Body(m);if(f==null)continue;}
                Factions28Pose(m,f,dt);
            }
        }
        int Factions28Slot(){
            // From the top, and never one the host's crowd list wants.
            for(int i=folks.Length-1;i>=0;i--)if(!folks[i].alive&&!(coop16Client&&coop16Folk[i].on))return i;
            return -1;
        }
        int Factions28Rig(int member){
            if(folk9Prefabs!=null)
                for(int r=0;r<folk9Prefabs.Length&&r<FolkLooks.Rigs;r++)
                    if(folk9Prefabs[r]!=null&&folk9Prefabs[r].name==factions28Names[member])return r;
            return member%FolkLooks.Rigs;
        }
        Folk Factions28Body(Faction28Member m){
            int slot=Factions28Slot();
            if(slot<0||m.dead)return null;
            var f=FolkMake(slot,m.map,m.heading);
            int i=m.index;
            f.faction28=(byte)(i+1);f.id=0x10000+i;f.guns27DeadId=f.guns27HurtId=0;
            f.rig=Factions28Rig(i);f.look=0;f.scale=f.wide=factions28Scale[i];
            f.wear=i is 0 or 3 or 6 or 9?1<<(int)StreetKit.Item.Beanie:0;
            f.coat=i<6?5:4;
            f.jogger=false;f.pinned=true;f.life21=6;f.speed=1.1f;f.pace=0;f.act=Doing.None;
            f.state=FolkState.Standing;
            street13Counted[slot]=f.id;
            m.slot=slot;
            factions28Hurts[i]=m.hurt;factions28Gait[i]=0;factions28Look2[i]=-1;
            return f;
        }
        // At most two a yard, the nearest within 12 m.
        void Factions28Heads(){
            for(int y=0;y<2;y++){
                int one=-1,two=-1;float first=12*12,second=12*12;
                for(int i=y*6;i<y*6+6;i++){
                    var m=factions28Members[i];
                    if(!m.present||m.down||m.role!=Faction28Role.None)continue;
                    float d=(m.map-player).sqrMagnitude;
                    if(d<first){two=one;second=first;one=i;first=d;}
                    else if(d<second){two=i;second=d;}
                }
                factions28Head[y*2]=one;factions28Head[y*2+1]=two;
            }
        }
        // Everything, every frame: a teleport clears what the game keeps about a person.
        void Factions28Pose(Faction28Member m,Folk f,float dt){
            int i=m.index;
            f.life21=6;f.pinned=true;f.jogger=false;f.partner=-1;f.bump=f.flee=f.gawk=0;
            f.flinch=Mathf.MoveTowards(f.flinch,0,dt*1.6f);
            f.scale=f.wide=factions28Scale[i];
            // Nobody else moves a member's clock while the host's crowd list is mirrored.
            if(f.look2==factions28Look2[i])f.look2+=dt;
            factions28Look2[i]=f.look2;
            // Factions28Arms alone shows a swing: the crowd's quick jab would run ahead of the drawn-back arm.
            f.life21Swing=0;f.life21Hurt=Mathf.Max(0,f.life21Hurt-dt);
            if(m.hurt!=factions28Hurts[i]){factions28Hurts[i]=m.hurt;f.life21Hurt=.4f;}
            if(f.rag!=null||m.dead){
                if(f.near>=0)folkPool[f.near].steps48.Clear48();
                f.life21Motion=default;
            }
            if(f.rag!=null)return;                                 // the fall has the body
            var moved=m.map-f.map;
            float far=moved.magnitude;
            if(far>3){far=0;moved=default;}                        // set down somewhere else, not walked there
            float speedNow=dt>0?far/dt:0;
            factions28Gait[i]=Mathf.MoveTowards(factions28Gait[i],Mathf.Min(speedNow,4),8*dt);
            bool walks=!m.seated&&factions28Gait[i]>.15f;          // no steps while sliding onto a seat
            f.map=f.from=f.goal=m.map;
            f.vel=dt>0?moved/dt:default;
            f.heading=f.want=m.heading;
            f.pace=walks?1:0;f.speed=walks?Mathf.Max(.6f,factions28Gait[i]):1.1f;
            if(far>0&&!m.seated){f.phase=Mathf.Repeat(f.phase+far/Folk9Stride(f),1);m.phase=f.phase;}
            f.lift=Mathf.MoveTowards(f.lift,folkWalks.Kind(m.map)!=FolkWalks.None?folkWalks.Lift(m.map):0,2*dt);
            f.state=m.seated?FolkState.Sitting:walks?FolkState.Walking:FolkState.Standing;
            bool phone=m.pose==Life21Pose.Film;                    // Film means: on the phone
            f.act=m.seated?Doing.Sit:phone?Doing.Phone:Doing.None;
            var pose=m.down?Life21Pose.Winded:m.seated||phone?Life21Pose.None:m.pose;
            if(f.life21Pose!=pose){f.life21Pose=pose;f.life21PoseIn=0;}
            // The sixth member watches without a guard pose. Save the five rigs for fighters.
            bool fights=pose==Life21Pose.Guard||Factions28Fights(m)&&m.role!=Faction28Role.Wait;
            f.life21First=fights?28:pose==Life21Pose.None||pose==Life21Pose.Speak||pose==Life21Pose.Listen?0:12;
            if(factions28Head[m.yard*2]==i||factions28Head[m.yard*2+1]==i){f.life21LookAt=player;f.life21LookFor=1;}
            else f.life21LookFor=0;
        }

        // ------------------------------------------------------------ calls from the game about a member's body
        // FolkStep: a member is placed by Factions28Flesh, later in the same frame.
        bool Factions28Step(Folk f)=>!Factions28Off&&f.faction28!=0;
        void Factions28Fell(int slot){                          // Rag10Hit just put this member down
            var m=Factions28Whose(slot);
            if(m==null)return;
            if(!m.down){m.down=true;m.downFor=4;}               // the fight may have said how long already
            m.seated=false;m.pace=0;
        }
        bool Factions28MayRise(Folk f){                         // their time on the ground is over
            if(Factions28Off||f.faction28==0||f.faction28>12)return true;
            var m=factions28Members[f.faction28-1];
            return Factions28Host?m.downFor<=0&&!m.dead:!m.down;
        }
        void Factions28Up(Folk f){                              // on their feet again: the roster takes this place
            if(Factions28Off||f.faction28==0||f.faction28>12)return;
            var m=factions28Members[f.faction28-1];
            m.down=false;m.downFor=0;
            if(Factions28Host){m.map=f.map;m.heading=f.heading;}
        }
        // Guest: this slot is a member's. wanted: the host's list needs it, so the member moves to another.
        bool Factions28Keeps(int slot,bool wanted){
            var m=Factions28Whose(slot);
            if(m==null||m.slot!=slot)return false;
            if(!wanted)return true;
            try{FolkRemove(slot);}catch(System.Exception e){Factions28Fault(e);}
            m.slot=-1;
            return false;
        }
        // Section 11: the bodies go, the yards close, one line in the log. Never anything else of the game.
        void Factions28Fault(System.Exception e){
            if(Valley.Failed("factions28"))return;
            Valley.Disable("factions28",e.ToString());
            try{
                for(int i=0;folkReady&&i<folks.Length;i++)if(folks[i].alive&&folks[i].faction28!=0)FolkRemove(i);
                foreach(var m in factions28Members)if(m!=null){m.slot=-1;m.present=false;}
                for(int y=0;y<2;y++){
                    factions28Open[y]=false;
                    for(int p=0;p<Factions28Seats;p++)if(factions28Mood[y,p]!=null)factions28Mood[y,p].state=Faction28State.Unaware;
                }
                Factions28HudReset();
            }catch(System.Exception again){Debug.LogWarning("AMHERST factions28 cleanup: "+again.Message);}
        }
    }
}
