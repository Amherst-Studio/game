using System;
using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

// The shelter in the woods (owner, Dec 27, 2026): a ruin that the player repairs with trees felled near it.
// Fell, cut into logs, carry, saw, build. Trees stay felled and the shelter stays built (ProgressFile).
// Shelter28Kit.cs: the parts and the place. Shelter28Trees.cs: the grove. Shelter28Show.cs: display and sounds.
// In co-op the host holds the state; a guest sends what they did and is told the result.
namespace Amherst {
    [Serializable] internal sealed class Shelter28Stump{public float x,z,dir;public bool cut;}       // world x and z of the stem
    [Serializable] internal sealed class Shelter28Log{public int id,by;public float x,z,yaw;}        // map space; by: who carries it, -1 none
    [Serializable] internal sealed class Shelter28Notching{public float x,z,dir;public int points;}
    [Serializable] internal sealed class Shelter28State{
        public List<Shelter28Notching> notches=new List<Shelter28Notching>();
        public List<string> placed=new List<string>(),crooked=new List<string>();                    // part names
        public List<Shelter28Stump> stumps=new List<Shelter28Stump>();
        public List<Shelter28Log> logs=new List<Shelter28Log>();
        public int boards,nextLog;
        public bool found,paid,axe;
    }

    public sealed partial class Homecoming {
        internal const string Shelter28Key="amherst.shelter28.v1";
        const float Shelter28Woods=80,Shelter28Far=120,Shelter28Rhythm0=.45f,Shelter28Rhythm1=1f,Shelter28Swing=.38f,Shelter28Sweep=1.25f;
        const int Shelter28Blows=6,Shelter28Strokes=8,Shelter28Pay=60,Shelter28Group=2;
        internal const float Shelter28Zone=.16f;                                // half width of the good part of the hammer mark
        enum Shelter28Job{None,Saw,Hammer,Sit}
        internal sealed class Shelter28Task{internal int stage,wood;internal string kind;internal readonly List<int> parts=new List<int>();}

        Shelter28Kit shelter28Kit;
        Shelter28Site shelter28Site;
        Shelter28View shelter28View;
        Shelter28State shelter28State=new Shelter28State(),shelter28Own;          // own: a guest's saved state, kept aside
        readonly List<Shelter28Task> shelter28Tasks=new List<Shelter28Task>();
        int shelter28PerLog=1,shelter28Version,shelter28Shown=-1;
        bool shelter28Sited,shelter28Near,shelter28Told;

        // What this player is doing.
        Shelter28Job shelter28Doing;
        float shelter28Pace=1,shelter28Clock,shelter28Since=9,shelter28Mark;
        int shelter28Hits,shelter28Struck,shelter28Stroke,shelter28Side,shelter28Task28=-1,shelter28Seat=-1,shelter28Carry=-1;
        bool shelter28Redo;
        Solid8Shape shelter28Aim;float shelter28Points;int shelter28Combo,shelter28Strike,shelter28BlowFrame=-1;
        string shelter28Prompt="",shelter28Goal="";
        bool shelter28Busy,shelter28Met,shelter28Pressed;             // busy: a tree, trunk, log or job is in reach
        float shelter28CarryAt,shelter28PressAt;Vector2 shelter28PressPoint;
        // Worked out once for each change of the state.
        int shelter28Counted=-1,shelter28NextJob=-1,shelter28Need;
        bool[] shelter28JobDone=new bool[0];
        readonly HashSet<string> shelter28Placed=new HashSet<string>();
        string shelter28Line="";

        // What the checks read.
        internal Shelter28State Shelter28Now=>shelter28State;
        internal Shelter28Site Shelter28Place=>shelter28Site;
        internal Shelter28View Shelter28Model=>shelter28View;
        internal bool Shelter28On=>shelter28View!=null;
        internal IReadOnlyList<Shelter28Task> Shelter28Work=>shelter28Tasks;
        internal int Shelter28Next=>Shelter28NextTask();
        internal bool Shelter28Built=>shelter28View!=null&&Shelter28NextTask()<0;
        internal string Shelter28Prompt=>shelter28Prompt;
        internal float Shelter28Swinging=>shelter28Mark;
        internal string Shelter28Doings=>shelter28Doing.ToString();
        internal int Shelter28Carrying=>shelter28Carry;
        internal float Shelter28Notched=>shelter28Points;
        // On their own feet: not at the wheel, on the Triumph or in somebody's car.
        bool Shelter28Afoot=>RacingPond84;
        // The building song (Score17.cs): from the axe to the last nail, for everyone who is there.
        internal bool Shelter28Building=>shelter28View!=null&&shelter28Near&&shelter28State.axe&&!shelter28State.paid&&!Shelter28Built&&!QuestOn84;
        // The hands are taken only while there is something here to use them on; otherwise they can punch as usual.
        internal bool Shelter28Hands=>arms29Held==0&&shelter28View!=null&&shelter28Near&&Shelter28Afoot&&
            (shelter28BlowFrame==Time.frameCount||shelter28Carry>=0||shelter28Doing!=Shelter28Job.None||shelter28State.axe&&shelter28Busy&&Shelter28NextTask()>=0);

        // ------------------------------------------------------------ start, load, save
        void Shelter28Start(){
            shelter28Sited=false;shelter28Doing=Shelter28Job.None;shelter28Carry=-1;shelter28Pace=1;
            shelter28State=new Shelter28State();shelter28Own=null;
            shelter28Met=shelter28Busy=shelter28WasGuest=shelter28Heard=false;
        }
        void Shelter28Load(){
            var text=coop16ServerOn?null:U4Save.Get(Shelter28Key);
            if(text!=null)try{
                var read=JsonUtility.FromJson<Shelter28State>(text);
                if(read?.placed!=null)shelter28State=read;
            }catch(ArgumentException e){Debug.LogWarning("AMHERST shelter28 save unreadable: "+e.Message);}
            foreach(var log in shelter28State.logs)log.by=-1;           // whoever carried it has put it down
            foreach(var stump in shelter28State.stumps.ToArray())if(!stump.cut)Shelter28Apply(4,0,stump.x,stump.z,0);   // left lying: it is logs now
            shelter28State.notches??=new List<Shelter28Notching>();
            Shelter28Setup();
        }
        void Shelter28Save(){
            if(coop16ServerOn||shelter28View==null||coop16Client)return;
            // A log being carried is saved where the player stands.
            var carried=Shelter28FindLog(shelter28Carry);
            if(carried!=null){carried.x=player.x;carried.z=player.y;}
            U4Save.Set(Shelter28Key,JsonUtility.ToJson(shelter28State));
        }
        // Builds the shelter as soon as there is a model for it (the probe brings its own, late).
        void Shelter28Setup(){
            if(shelter28View!=null)return;
            shelter28Kit=Shelter28Kit.Load();
            if(shelter28Kit==null){
                if(!shelter28Told){shelter28Told=true;Debug.Log("AMHERST shelter28: no model in Resources/Shelter28; the woods stay as they are");}
                return;
            }
            shelter28Site=Shelter28Site.Find(data);shelter28Sited=true;
            shelter28View=new Shelter28View(shelter28Kit,shelter28Site,p=>data.Height(p));
            Shelter28Plan();
            Shelter28Props();
            town.Fix126RestoreGrove();
            int gone=town.Shelter28ClearAll(Shelter28Gone);
            shelter28Version++;
            Debug.Log(FormattableString.Invariant($"AMHERST shelter28 ready: {shelter28Kit.parts.Length} parts, {shelter28Tasks.Count} jobs, {shelter28PerLog} boards a log, floor {shelter28Site.origin.y:F2} (front {shelter28Site.frontGround:F2}, back {shelter28Site.backGround:F2}), {gone} trees cleared"));
        }
        // Parts that are not good are placed in jobs of a few: stage by stage, one kind at a time.
        void Shelter28Plan(){
            shelter28Tasks.Clear();
            int wood=0;
            for(int stage=1;stage<=5;stage++){
                var kinds=new List<string>();
                foreach(var p in shelter28Kit.parts)if(p.stage==stage&&!p.Good&&!kinds.Contains(p.kind))kinds.Add(p.kind);
                foreach(var kind in kinds){
                    var all=new List<int>();
                    for(int i=0;i<shelter28Kit.parts.Length;i++){var p=shelter28Kit.parts[i];if(p.stage==stage&&!p.Good&&p.kind==kind){all.Add(i);wood+=p.wood;}}
                    int size=(all.Count+Shelter28Group-1)/Shelter28Group;
                    for(int at=0;at<all.Count;at+=size){
                        var task=new Shelter28Task{stage=stage,kind=kind};
                        for(int i=at;i<Mathf.Min(all.Count,at+size);i++){task.parts.Add(all[i]);task.wood+=shelter28Kit.parts[all[i]].wood;}
                        shelter28Tasks.Add(task);
                    }
                }
            }
            shelter28PerLog=Mathf.Max(1,Mathf.CeilToInt(wood/10f));      // five trees, two logs each
        }
        void Shelter28Count(){
            if(shelter28Counted==shelter28Version&&shelter28JobDone.Length==shelter28Tasks.Count)return;
            shelter28Counted=shelter28Version;
            var s=shelter28State;
            shelter28Placed.Clear();foreach(var name in s.placed)shelter28Placed.Add(name);
            if(shelter28JobDone.Length!=shelter28Tasks.Count)shelter28JobDone=new bool[shelter28Tasks.Count];
            shelter28NextJob=-1;shelter28Need=0;
            for(int t=0;t<shelter28Tasks.Count;t++){
                bool done=true;
                foreach(int i in shelter28Tasks[t].parts)if(!shelter28Placed.Contains(shelter28Kit.parts[i].name)){done=false;break;}
                shelter28JobDone[t]=done;
                if(done)continue;
                shelter28Need+=shelter28Tasks[t].wood;
                if(shelter28NextJob<0)shelter28NextJob=t;
            }
            shelter28Line=Shelter28Line(shelter28NextJob);
        }
        bool Shelter28Done(int task){Shelter28Count();return shelter28JobDone[task];}
        int Shelter28NextTask(){Shelter28Count();return shelter28NextJob;}
        // For cells attached later (NeighborhoodHooks.cs).
        internal bool Shelter28Felling(Vector2 p)=>Shelter28Gone(p);
        // Trees that are not there: 5 m in front of the open side and 2 m round the others (with a little for the
        // trunk itself), and every one that was felled.
        bool Shelter28Gone(Vector2 p){
            if(!shelter28Sited)return false;
            if(shelter28Site.Cleared(p))return true;
            foreach(var s in shelter28State.stumps)if(Mathf.Abs(s.x-p.x)<.05f&&Mathf.Abs(-s.z-p.y)<.05f)return true;
            return false;
        }
        // Whether a cell of the map reaches the grove, and whether a point is under the shelter (grass and ferns).
        internal bool Shelter28Touches(Vector2 lower,Vector2 upper){
            if(!shelter28Sited)return false;
            var c=shelter28Site.centre;
            return (new Vector2(Mathf.Clamp(c.x,lower.x,upper.x),Mathf.Clamp(c.y,lower.y,upper.y))-c).sqrMagnitude<82*82;
        }
        internal bool Shelter28Covers(Vector2 p,float margin)=>shelter28Sited&&
            (p-shelter28Site.centre).sqrMagnitude<100&&shelter28Site.Inside(p,margin);

        // ------------------------------------------------------------ where things stand
        Vector2 Shelter28AxeSpot=>shelter28Site.Map(-Shelter28Site.Half-1.3f,1.2f);
        Vector2 Shelter28Horse=>shelter28Site.Map(Shelter28Site.Half+1.4f,1.2f);
        static readonly float[] shelter28Seats={-2.3f,-.8f,.8f,2.3f};
        Vector2 Shelter28SeatMap(int i)=>shelter28Site.Map(shelter28Seats[i],-Shelter28Site.Deep+.42f);
        internal Vector2 Shelter28SpotOf(string what)=>what=="axe"?Shelter28AxeSpot:what=="horse"?Shelter28Horse:what=="seat"?Shelter28SeatMap(1):
            what=="front"?shelter28Site.Map(0,2.2f):shelter28Site.centre;

        // ------------------------------------------------------------ each frame
        void Shelter28Tick(float dt){
            if(shelter28View==null){if(shelter28Told)return;Shelter28Setup();return;}
            float away=(player-shelter28Site.centre).sqrMagnitude;
            bool near=away<Shelter28Far*Shelter28Far;
            if(!near){
                if(shelter28Near){shelter28Near=false;Shelter28Leave();}
                if(shelter28OwnAx){shelter28OwnAx=false;if(arms29Held==0)Arms29Choose(Shelter28Ax);}
                if(coop16On)Shelter28Net(dt);
                return;
            }
            shelter28Near=true;
            if(coop16On)Shelter28Net(dt);
            // A guest sees nothing of their own shelter while the host's has not arrived.
            if(coop16Client&&!shelter28Heard){shelter28Prompt=shelter28Goal="";return;}
            if(shelter28Shown!=shelter28Version)Shelter28Refresh();
            shelter28Since+=dt;shelter28Clock+=dt;shelter28Chopped+=dt;
            Shelter28Fall(dt);
            shelter28Prompt="";shelter28Busy=false;
            if(QuestOn84){
                if(away<22*22&&Shelter28Afoot&&Shelter28Use())RefuseOdd84(LaneOdd84.Shelter);
                return;
            }
            if(!shelter28State.found&&!shelter28Met&&Shelter28Afoot&&away<22*22){
                shelter28Met=true;Shelter28Do(9,0,0,0);
                Tell("A gazebo, more or less. Someone left an axe in a stump.",6);
            }
            if(!Shelter28Afoot&&away<36&&Shelter28Use())Hint132Notice(Hint132Walk);
            // Only stow a weapon on an actual use at a work station.
            if(arms29Held!=0&&Shelter28Afoot&&Shelter28Use()&&
               (!shelter28State.axe?Shelter28Close(Shelter28AxeSpot,1.7f):
                shelter28Site.Inside(player,2.6f)||Shelter28LogNear(1.4f)!=null))Arms29Choose(0);
            if(arms29Held!=0){
                shelter28OwnAx=false;
                if(Shelter28Afoot&&!Move10Limp&&!Move10Busy&&!Guns27HandsFull&&!Switch30Mask&&street13Swing<0&&fight30Stomp<0&&
                    Shelter28NextTask()>=0&&(Shelter28Lying(1.7f)!=null||Shelter28Trunk())){
                    if(arms29Held!=Shelter28Ax){
                        Shelter28Leave();shelter28Prompt=Pad16.Text("Empty your hands to chop   {Draw}");
                        return;
                    }
                    // An ax of one's own is as good as the one in the stump. It becomes the tool of this job.
                    if(shelter28State.axe){Arms29Choose(0);shelter28OwnAx=arms29Held==0;}
                    else if(Time.unscaledTime>=shelter28AxAsk){shelter28AxAsk=Time.unscaledTime+1;Shelter28Do(1,0,0,0);}
                }
            }
            if(!Shelter28Afoot||Move10Limp||Move10Busy||Guns27HandsFull||arms29Held!=0||Switch30Mask||street13Swing>=0||fight30Stomp>=0){
                Shelter28Leave();return;
            }
            // The blow lands at 40 percent of the half-second swing, including the last one.
            if(!shelter28Flat&&shelter28Chopped>=.2f&&shelter28Chopped-dt<.2f)Shelter28Sound(0);
            if(shelter28Strike!=0&&shelter28Chopped>=.2f){
                if(shelter28Aim!=null){
                    Shelter28Sound(0);
                    Shelter28Do(2,shelter28Strike,shelter28Aim.pose.m03,shelter28Aim.pose.m23);
                }
                shelter28Strike=0;
            }
            Shelter28Act(dt);
        }
        // Riding in a friend's car from the phone: the game's tick does not run, but the session does.
        void Shelter28Aboard(float dt){
            if(shelter28View==null)return;
            shelter28Busy=false;
            if(shelter28Carry>=0||shelter28Doing!=Shelter28Job.None)Shelter28Leave();
            if(coop16On)Shelter28Net(dt);
        }
        // Away from it, at the wheel or knocked down: nothing stays half done.
        void Shelter28Leave(){
            shelter28Strike=0;shelter28Chopped=9;shelter28Pressed=false;shelter28Doing=Shelter28Job.None;shelter28Pace=1;shelter28Prompt="";shelter28Aim=null;shelter28Seat=-1;shelter28Busy=false;
            if(shelter28AxeHeld)shelter28AxeHeld.SetActive(false);
            if(shelter28HammerHeld)shelter28HammerHeld.SetActive(false);
            if(shelter28SawHeld)shelter28SawHeld.SetActive(false);
            if(shelter28Carry>=0)Shelter28Put(player);
        }
        const int Shelter28Ax=5;     // its row in Arms29
        bool shelter28OwnAx;float shelter28AxAsk;
        bool Shelter28Use()=>I1Tap(Cmd.Interact);
        // A blow: the pad's punch button, the punch command or a mouse click (not a drag that turns the view).
        // Nothing behind a menu or the phone, and not with a gun or a knife in the hand.
        bool Shelter28Blow(){
            if(coop16Menu||Over14()||Hoops21Host.Hoops21Owns||arms29Held!=0){shelter28Pressed=false;return false;}
            bool blow=Pad16.Punch||!testing&&(Actions.Tap(Cmd.Punch)||Street13Clicked(ref shelter28Pressed,ref shelter28PressAt,ref shelter28PressPoint));
            if(!blow)return false;
            // The final nail ends the job before combat reads this same input frame.
            shelter28BlowFrame=Time.frameCount;
            return true;
        }
        bool Shelter28Close(Vector2 at,float reach)=>(player-at).sqrMagnitude<reach*reach;
        (string kind,bool bent,int wood,int boards) shelter28BuildKey;
        (string job,int count) shelter28WorkKey;
        string shelter28BuildText,shelter28WorkText;
        string Shelter28BuildHint(string kind,bool bent,int wood,int boards){
            var key=(kind,bent,wood,boards);
            if(key!=shelter28BuildKey||shelter28BuildText==null){
                shelter28BuildKey=key;
                string name=Shelter28Name(kind);
                shelter28BuildText=bent?"{Use}   Straighten the "+name:
                    boards<wood?$"Needed for the {name}: {wood} boards. You have {boards}.":
                    "{Use}   Place the "+name+(wood>0?$" ({wood} boards)":"");
            }
            return Pad16.Text(shelter28BuildText);
        }
        string Shelter28WorkHint(string job,int count){
            if((job,count)!=shelter28WorkKey){
                shelter28WorkKey=(job,count);
                string hit=Pad16Hints.Either("{Primary}","{Punch}");
                shelter28WorkText=job switch{
                    "saw"=>Pad16Hints.Either("{Left} , {Right}","{Move} left, right")+$"   Saw  ({count}/{Shelter28Strokes})      "+"{Use}   Stop",
                    "nail"=>hit+$"   Drive the nail  ({count}/3)      "+"{Use}   Stop",
                    "cut"=>hit+"   Cut into logs",
                    "smoke"=>"{Use}   Get up      "+hit+"   Smoke break",
                    "stub"=>"{Use}   Get up      "+hit+"   Put it out",
                    _=>hit+"   Chop"+(count<0?"":$"  ({count}/{Shelter28Blows})")
                };
            }
            return Pad16.Text(shelter28WorkText);
        }

        void Shelter28Act(float dt){
            var s=shelter28State;
            int next=Shelter28NextTask();
            shelter28Goal=shelter28Line;
            switch(shelter28Doing){
                case Shelter28Job.Saw:Shelter28Saw();return;
                case Shelter28Job.Hammer:Shelter28Hammer(dt);return;
                case Shelter28Job.Sit:
                    Break61Tick();
                    if(next>=0||Shelter28Use()||shelter28Stroke!=0)Shelter28Stand();
                    return;
            }
            // A carried log.
            if(shelter28Carry>=0){
                shelter28Pace=.62f;
                if(Shelter28FindLog(shelter28Carry)==null){shelter28Carry=-1;return;}
                if(Shelter28Close(Shelter28Horse,2)){
                    shelter28Prompt=Pad16.Text("{Use}   Saw the log");
                    if(Shelter28Use()){
                        shelter28Doing=Shelter28Job.Saw;shelter28Stroke=0;shelter28Side=0;shelter28SawAt=0;
                        // Beside the horse, facing across the log: that is where a saw is worked from.
                        player=lastPose=Shelter28SawSpot;Shelter28Face(Shelter28Horse);
                    }
                }else{
                    shelter28Prompt=Pad16.Text("Carry to the sawhorse   /   {Use} Drop");
                    if(Shelter28Use())Shelter28Put(player+Direction(bodyAngle)*.9f);
                }
                return;
            }
            shelter28Pace=1;
            // A missed nail can be on the last part.
            int bent=s.crooked.Count>0?Shelter28Bent():-1;
            if(next<0&&bent<0){
                for(int i=0;i<shelter28Seats.Length;i++)if(Shelter28Close(Shelter28SeatMap(i),1.3f)&&!Shelter28Taken(i)){
                    shelter28Prompt=Pad16.Text("{Use}   Sit a while");
                    if(Shelter28Use()){player=lastPose=Shelter28SeatMap(i);m10Vel=default;shelter28Doing=Shelter28Job.Sit;shelter28Seat=i;shelter28Clock=0;shelter28Stroke=0;Tell("You built this. Mostly straight.",5);}
                    return;
                }
                return;
            }
            // The axe in its stump.
            if(next>=0&&!s.axe){
                if(Shelter28Close(Shelter28AxeSpot,1.7f)){
                    shelter28Prompt=Pad16.Text("{Use}   Take the axe");
                    if(Shelter28Use()){Shelter28Do(1,0,0,0);Shelter28Play(3,walker.position);Tell("One axe. No instructions. Any big tree around here will do.",5);}
                }
                return;
            }
            // A log on the ground.
            var lying=next>=0?Shelter28LogNear(1.4f):null;
            if(lying!=null&&Shelter28Use()){shelter28Carry=lying.id;shelter28CarryAt=Time.unscaledTime;Shelter28Do(3,lying.id,0,0);Shelter28Sound(3);return;}
            shelter28Busy=lying!=null;
            // Building: a crooked part close by first, then the next one.
            if(lying==null&&bent>=0){
                shelter28Busy=true;
                shelter28Prompt=Shelter28BuildHint(shelter28Tasks[bent].kind,true,0,0);
                if(Shelter28Use())Shelter28Begin(bent,true);
                return;
            }
            if(lying==null&&shelter28Site.Inside(player,2.6f)){
                var task=shelter28Tasks[next];
                if(s.boards>=task.wood){
                    shelter28Prompt=Shelter28BuildHint(task.kind,false,task.wood,s.boards);
                    shelter28Busy=true;
                    if(Shelter28Use())Shelter28Begin(next,false);
                }else shelter28Prompt=Shelter28BuildHint(task.kind,false,task.wood,s.boards);
                if(shelter28Prompt.Length>0&&!Shelter28Trunk())return;
            }
            Shelter28Chop();
            if(lying!=null)shelter28Prompt=Pad16.Text("{Use}   Shoulder the log");
        }
        string Shelter28Line(int next){
            var s=shelter28State;
            if(next<0)return "";
            if(!s.axe)return "Find the axe in the stump beside the gazebo";
            int need=shelter28Need;
            string[] stage={"","floor and steps","posts and beams","roof","half walls","benches and sign"};
            string boards=s.boards>=need?$"{s.boards}, enough":$"{s.boards} of {need}";
            int lying=0;foreach(var log in s.logs)if(log.by<0)lying++;
            return $"Gazebo: {stage[Mathf.Clamp(shelter28Tasks[next].stage,0,5)]}.  Boards {boards}; logs lying {lying}.";
        }
        internal static string Shelter28Name(string kind)=>kind switch{
            "stone"=>"stones","joist"=>"joists","floor"=>"floor planks","postf"=>"front posts","postb"=>"back posts","beam"=>"beams",
            "brace"=>"braces","rafter"=>"rafters","roof"=>"roof boards","fascia"=>"fascia","siding"=>"wall boards","bench"=>"bench",
            "rail"=>"foot rail","step"=>"steps","sign"=>"sign",_=>kind};

        // ------------------------------------------------------------ felling
        bool Shelter28Trunk()=>town.Shelter28Nearest(player,1.3f,out var tree)&&(tree.c-shelter28Site.centre).sqrMagnitude<Shelter28Woods*Shelter28Woods;
        Vector2 shelter28Toward61;
        void Shelter28Chop(){
            var lying=Shelter28Lying(1.7f);
            town.Shelter28Nearest(player,1.3f,out var tree);
            bool far=tree!=null&&(tree.c-shelter28Site.centre).sqrMagnitude>Shelter28Woods*Shelter28Woods;
            if(lying!=null||tree!=null&&!far)shelter28Busy=true;
            if(lying!=null)shelter28Prompt=Shelter28WorkHint("cut",0);
            else if(tree!=null&&!far)shelter28Prompt=Shelter28WorkHint("chop",shelter28Aim!=null&&(shelter28Aim.c-tree.c).sqrMagnitude<.01f?Mathf.Min(Shelter28Blows,(int)shelter28Points):-1);
            if(lying==null&&(tree==null||far)){shelter28Pressed=false;return;}
            if(!Shelter28Blow()||shelter28Since<Shelter28Swing)return;
            float gap=shelter28Since;
            shelter28Since=0;
            if(lying!=null){
                Shelter28Face(new Vector2(lying.x,-lying.z));
                shelter28Flat=false;shelter28Chopped=0;
                if(++shelter28Combo>=2){shelter28Combo=0;Shelter28Do(4,0,lying.x,lying.z);}
                return;
            }
            if(tree==null)return;
            if(Shelter28Standing>=2){Tell("One falling tree at a time is plenty. Two is the limit.",3);return;}
            Vector2 toward=(player-tree.c).normalized;
            if(!Shelter28Bark(tree,toward,out shelter28Contact,out _,out _)){Hint132Notice("Try the other side of the trunk");return;}
            var target=new Vector2(shelter28Contact.x,-shelter28Contact.z);
            // An uneven trunk shifts the stance sideways. Keep the angle the blade used.
            shelter28Toward61=toward;
            player=lastPose=target+toward*.91f;
            m10Vel=default;
            Shelter28Face(target);
            shelter28Flat=true;shelter28Chopped=0;
            if(shelter28Aim==null||(shelter28Aim.c-tree.c).sqrMagnitude>.01f){shelter28Aim=tree;shelter28Points=0;gap=9;}
            bool rhythm=gap>=Shelter28Rhythm0&&gap<=Shelter28Rhythm1;
            shelter28Strike=rhythm?2:1;
        }
        void Shelter28Face(Vector2 at){
            var d=at-player;
            if(d.sqrMagnitude>.01f)bodyAngle=Heading(d);
        }

        // ------------------------------------------------------------ logs and boards
        Shelter28Log Shelter28FindLog(int id){
            if(id<0)return null;
            foreach(var log in shelter28State.logs)if(log.id==id)return log;
            return null;
        }
        Shelter28Log Shelter28LogNear(float reach){
            Shelter28Log best=null;float least=reach*reach;
            foreach(var log in shelter28State.logs){
                if(log.by>=0)continue;
                float d=(new Vector2(log.x,log.z)-player).sqrMagnitude;
                if(d<least){least=d;best=log;}
            }
            return best;
        }
        void Shelter28Put(Vector2 at){
            int id=shelter28Carry;shelter28Carry=-1;shelter28Pace=1;
            Shelter28Do(5,id,at.x,at.y);
            Shelter28Sound(3);
        }
        void Shelter28Saw(){
            var horse=Shelter28Horse;
            Shelter28Face(horse);
            shelter28Pace=0;
            shelter28Prompt=Shelter28WorkHint("saw",shelter28Stroke);
            if(Shelter28Use()||!Shelter28Close(horse,2.6f)){shelter28Doing=Shelter28Job.None;return;}
        }
        // Each pull the other way is a stroke.
        void Shelter28Pull(float turn){
            if(Mathf.Abs(turn)<.5f)return;
            int side=turn>0?1:-1;
            if(side==shelter28Side)return;
            shelter28Side=side;shelter28Stroke++;
            Shelter28Sound(1);
            if(shelter28Stroke<Shelter28Strokes)return;
            int id=shelter28Carry;
            shelter28Carry=-1;shelter28Pace=1;shelter28Doing=Shelter28Job.None;
            Shelter28Do(6,id,0,0);
            Tell($"{shelter28PerLog} boards. Roughly the same length.",3);
        }

        // ------------------------------------------------------------ building
        int Shelter28Bent(){
            for(int t=0;t<shelter28Tasks.Count;t++){
                if(!Shelter28Done(t))continue;
                foreach(int i in shelter28Tasks[t].parts){
                    if(!shelter28State.crooked.Contains(shelter28Kit.parts[i].name))continue;
                    var w=shelter28View.root.transform.TransformPoint(shelter28View.Box(i).center);
                    if(Shelter28Close(new Vector2(w.x,-w.z),1.6f))return t;
                }
            }
            return -1;
        }
        int hammerContact76;
        void Shelter28Begin(int task,bool redo){
            hammerContact76=0;
            shelter28Doing=Shelter28Job.Hammer;shelter28Task28=task;shelter28Redo=redo;
            shelter28Hits=shelter28Struck=0;shelter28Clock=0;shelter28Since=0;
            if(!redo)Shelter28Sound(3);
        }
        void Shelter28Hammer(float dt){
            shelter28Pace=0;
            if(!shelter28Redo&&Shelter28Done(shelter28Task28)){shelter28Doing=Shelter28Job.None;Tell("Someone was quicker.",3);return;}
            var task=shelter28Tasks[shelter28Task28];
            // The mark swings from end to end and back; the middle is the nail.
            shelter28Mark=Mathf.PingPong(shelter28Clock/Shelter28Sweep,1);
            var at=shelter28View.root.transform.TransformPoint(shelter28View.Box(task.parts[0]).center);
            Shelter28Face(new Vector2(at.x,-at.z));
            shelter28Prompt=Shelter28WorkHint("nail",shelter28Struck+1);
            if(hammerContact76!=0&&shelter28Since>=Shelter28Swing*.55f){
                Shelter28Sound(hammerContact76);hammerContact76=0;
            }
            if(Shelter28Use()||!shelter28Site.Inside(player,3.5f)){shelter28Doing=Shelter28Job.None;return;}
            if(!Shelter28Blow()||shelter28Since<Shelter28Swing)return;
            shelter28Since=0;shelter28Struck++;
            bool good=Mathf.Abs(shelter28Mark-.5f)<=Shelter28Zone;
            if(good)shelter28Hits++;
            hammerContact76=good?2:4;
            if(shelter28Struck<3)return;
            // The last blow ends the pose and places the board immediately.
            Shelter28Sound(hammerContact76);hammerContact76=0;
            shelter28Doing=Shelter28Job.None;
            bool bent=shelter28Hits<3;
            Shelter28Do(shelter28Redo?8:7,shelter28Task28,bent?1:0,0);
            Tell(bent?"It will hold. It is not straight.":"Straight. Nobody will know it was you.",3);
        }

        // ------------------------------------------------------------ what changes the state
        // 1 take the axe, 2 strike (a: points), 3 shoulder log a, 4 cut the lying trunk at x,z, 5 put log a down,
        // 6 saw log a, 7 place job a (b: crooked), 8 nail job a again, 9 found it.
        void Shelter28Do(int what,float a,float b,float c){
            if(coop16On&&coop16Client){Shelter28Ask(what,a,b,c);return;}
            Shelter28Apply(what,a,b,c,0);
        }
        void Shelter28Apply(int what,float a,float b,float c,int who){
            var s=shelter28State;
            int id=(int)a;
            switch(what){
                case 1:if(s.axe)return;s.axe=true;break;
                case 2:{
                    var stem=new Vector2(b,-c);
                    if(!s.axe||Shelter28Gone(stem)||(stem-shelter28Site.centre).sqrMagnitude>Shelter28Woods*Shelter28Woods)return;
                    var away=who==0?-shelter28Toward61:stem-coop16Guests[who].map;
                    var hit=s.notches.Find(q=>Mathf.Abs(q.x-b)<.05f&&Mathf.Abs(q.z-c)<.05f);
                    if(hit==null){
                        // Bound the number of unfinished trees in the save and in C16Shelter.
                        if(s.notches.Count>=16)s.notches.RemoveAt(0);
                        hit=new Shelter28Notching{x=b,z=c};s.notches.Add(hit);
                    }
                    hit.dir=Mathf.Atan2(away.x,away.y);
                    hit.points+=a==2?2:1;
                    if(shelter28Aim!=null&&stem==shelter28Aim.c)shelter28Points=hit.points;
                    if(hit.points>=Shelter28Blows){
                        s.notches.Remove(hit);
                        s.stumps.Add(new Shelter28Stump{x=b,z=c,dir=hit.dir});
                    }
                    break;
                }
                case 3:{var log=Shelter28FindLog(id);if(log==null||log.by>=0&&log.by!=who)return;log.by=who;break;}
                case 4:{
                    var stump=s.stumps.Find(q=>!q.cut&&Mathf.Abs(q.x-b)<.05f&&Mathf.Abs(q.z-c)<.05f);
                    if(stump==null)return;
                    stump.cut=true;
                    var dir=new Vector2(Mathf.Sin(stump.dir),Mathf.Cos(stump.dir));
                    var foot=new Vector2(stump.x,-stump.z);
                    for(int k=0;k<2;k++){
                        var p=foot+dir*(2.2f+2.6f*k);
                        s.logs.Add(new Shelter28Log{id=s.nextLog++,by=-1,x=p.x,z=p.y,yaw=stump.dir*Mathf.Rad2Deg});
                    }
                    break;
                }
                // Only whoever carries a log can put it down or saw it.
                case 5:{var log=Shelter28FindLog(id);if(log==null||log.by!=who)return;log.by=-1;log.x=b;log.z=c;break;}
                case 6:{var log=Shelter28FindLog(id);if(log==null||log.by!=who)return;s.logs.Remove(log);s.boards+=shelter28PerLog;break;}
                case 7:case 8:{
                    if(id<0||id>=shelter28Tasks.Count)return;
                    var task=shelter28Tasks[id];
                    bool placed=Shelter28Done(id);
                    if(what==7){
                        if(placed||s.boards<task.wood)return;
                        s.boards-=task.wood;
                        foreach(int i in task.parts)if(!s.placed.Contains(shelter28Kit.parts[i].name))s.placed.Add(shelter28Kit.parts[i].name);
                    }else if(!placed)return;
                    foreach(int i in task.parts){
                        s.crooked.Remove(shelter28Kit.parts[i].name);
                        if(b>0)s.crooked.Add(shelter28Kit.parts[i].name);
                    }
                    break;
                }
                case 9:if(s.found)return;s.found=true;break;
                default:return;
            }
            shelter28Version++;
            // The last job: everybody who is here is paid, once.
            if(what==7&&!s.paid&&Shelter28NextTask()<0){
                s.paid=true;
                if(!coop16ServerOn)Shelter28PayOut();
                if(coop16On){var w=Coop16Begin16(C16Shelter);w.Byte(11);Coop16Send(w);}
            }
        }
        void Shelter28PayOut(){
            StreetPay(Shelter28Pay,"Gazebo repaired");
            Tell("The gazebo is whole. The town found $"+Shelter28Pay+" in a drawer. Sit down, have a smoke.",7);
            Shelter28Play(5,walker.position);
            Save();
        }

        // Makes the scene match the state: parts, stumps, logs and boards.
        void Shelter28Refresh(){
            bool first=shelter28Shown<0;
            shelter28Shown=shelter28Version;
            var s=shelter28State;
            for(int i=0;i<shelter28Kit.parts.Length;i++){
                var p=shelter28Kit.parts[i];
                bool placed=s.placed.Contains(p.name);
                int shown=p.Good||placed?2:p.state=="missing"?0:1;
                shelter28View.Show(i,shown,s.crooked.Contains(p.name));
            }
            int next=Shelter28NextTask();
            shelter28View.Far(next<0);
            shelter28View.Outline(next,next<0?null:shelter28Tasks[next].parts);
            if(shelter28Aim!=null){
                shelter28Points=0;
                foreach(var hit in s.notches)if((new Vector2(hit.x,-hit.z)-shelter28Aim.c).sqrMagnitude<.003f)shelter28Points=hit.points;
                if(shelter28Points==0&&shelter28Strike==0)shelter28Aim=null;
            }
            Shelter28Stumps(first);
            Shelter28Things();
        }
        // A guest's wallet is their own: once per save, kept apart from their own shelter's mark.
        bool Shelter28PaidHere{
            get=>U4Save.Get(Shelter28Key+".paid")!=null;
            set{if(value)U4Save.Set(Shelter28Key+".paid","1");}
        }

        // ------------------------------------------------------------ on foot
        float Shelter28Lift(Vector2 p){
            if(shelter28View==null||(p-shelter28Site.centre).sqrMagnitude>36)return 0;
            var l=shelter28Site.Local(p);
            float top=shelter28Site.origin.y;
            bool onFloor=Mathf.Abs(l.x)<=Shelter28Site.Half&&l.z<=0&&l.z>=-Shelter28Site.Deep;
            if(!onFloor){
                float third=shelter28Site.third,far=Shelter28Site.StepOut+(third>0?.35f:0);
                if(Mathf.Abs(l.x)>Shelter28Site.StepHalf||l.z<=0||l.z>=far)return 0;
                top-=l.z<Shelter28Site.StepOut*.5f?.15f:l.z<Shelter28Site.StepOut?.3f:third;
            }
            return Mathf.Max(0,top-data.Height(p));
        }
        // Posts and half walls that are there stop a walker.
        bool Shelter28Blocked(Vector2 from,Vector2 to){
            if(shelter28View==null||(to-shelter28Site.centre).sqrMagnitude>36)return false;
            var a=shelter28Site.Local(from);var b=shelter28Site.Local(to);
            for(int i=0;i<shelter28Kit.parts.Length;i++){
                var kind=shelter28Kit.parts[i].kind;
                if(kind!="siding"&&kind!="postf"&&kind!="postb")continue;
                if(!shelter28View.Done(i).activeSelf&&!(shelter28View.Old(i)&&shelter28View.Old(i).activeSelf))continue;
                var box=shelter28View.Box(i);
                if(box.min.y>1.3f)continue;
                bool In(Vector3 q)=>Mathf.Abs(q.x-box.center.x)<box.extents.x+.2f&&Mathf.Abs(q.z-box.center.z)<box.extents.z+.2f;
                if(In(b)&&!In(a))return true;
            }
            return false;
        }
        void Shelter28Knock(){
            if(Move10Limp||m10State!=M10.Ground)return;
            m10State=M10.Stagger;m10Time=0;m10Length=1.7f;m10Impact=1;m10Vel*=.2f;
            Tell("Timber. That was the other side of you.",3);
        }

        // ------------------------------------------------------------ input
        void Shelter28Input(ref float gas,ref float turn,ref bool run){
            if(shelter28View==null||!shelter28Near||!Shelter28Afoot)return;
            switch(shelter28Doing){
                case Shelter28Job.Saw:Shelter28Pull(turn);gas=turn=0;run=false;break;
                case Shelter28Job.Hammer:gas=turn=0;run=false;break;
                case Shelter28Job.Sit:shelter28Stroke=Mathf.Abs(gas)+Mathf.Abs(turn)>.5f&&shelter28Clock>.5f?1:0;gas=turn=0;run=false;break;
                default:
                    if(shelter28Flat&&shelter28Chopped<.33f&&arms29Held==0){gas=turn=0;run=false;}
                    if(shelter28Carry>=0)run=false;break;
            }
        }
        void Shelter28Stand(){
            shelter28Doing=Shelter28Job.None;shelter28Seat=-1;
        }
        bool Shelter28Taken(int seat){
            // Another character of the player's who was left standing there.
            for(int i=0;i<travelers.Length;i++)if(i!=traveler&&Switch30Visible[i]&&(Switch30Lives[i].map-Shelter28SeatMap(seat)).sqrMagnitude<.3f)return true;
            if(folkReady){
                var at=Shelter28SeatMap(seat);
                foreach(var f in folks)if(f.alive&&(f.map-at).sqrMagnitude<.3f)return true;
            }
            if(coop16On){
                var spot=Shelter28SeatMap(seat);
                for(int id=0;id<coop16Guests.Length;id++)if(Coop16Player(id,out var p,out _)&&(p-spot).sqrMagnitude<.3f)return true;
            }
            return false;
        }
        // Townspeople sit in it once it is whole (StreetLife.cs, with the benches).
        void Shelter28Sitters(bool all){
            if(shelter28View==null||(player-shelter28Site.centre).sqrMagnitude>75*75||!Shelter28Built||Valley.Weather==2||Valley.Night>.5f)return;
            for(int i=0;i<shelter28Seats.Length;i+=2){
                var p=Shelter28SeatMap(i);
                if(Shelter28Taken(i)||(p-player).sqrMagnitude<2.5f*2.5f||!all&&Valley.Visible(data.World(p,1),1.5f))continue;
                var forward=shelter28Site.turn*Vector3.forward;
                var face=new Vector2(forward.x,-forward.z);
                int slot=StreetNewAt(p,Heading(face));
                if(slot<0)return;
                var f=folks[slot];
                f.sit215Bench=null;f.sit215Spot=p;f.sit215Shelter=true;
                f.state=FolkState.Sitting;f.act=Doing.Sit;f.sit215Lift=f.lift=shelter28Site.origin.y-data.Height(p);f.clock=1e6f;f.face=p+face;
                f.wear&=~((1<<(int)StreetKit.Item.Umbrella)|(1<<(int)StreetKit.Item.Hood));
            }
        }

        void Shelter28Reset(){
            if(shelter28View==null)return;
            shelter28Strike=0;shelter28Chopped=9;shelter28Doing=Shelter28Job.None;shelter28Prompt="";shelter28Aim=null;shelter28Seat=-1;
            shelter28Busy=false;
            if(shelter28Carry>=0){var log=Shelter28FindLog(shelter28Carry);shelter28Carry=-1;shelter28Pace=1;if(log!=null)Shelter28Do(5,log.id,log.x,log.z);}
        }
        void Shelter28Dispose(){
            Shelter28Unshow();
            shelter28View?.Release();shelter28View=null;shelter28Sited=false;shelter28Shown=-1;shelter28Told=false;
            shelter28Strike=0;shelter28Chopped=9;shelter28Aim=null;shelter28Points=0;
            shelter28Counted=-1;shelter28Walls.Clear();
        }
    }
}
