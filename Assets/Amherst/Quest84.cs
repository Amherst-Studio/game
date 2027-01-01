using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Mini quests on the street (kinds 20 and up) and the rules for every street event:
// a completed one never comes back, an unfinished or failed one waits out a cooldown, and one runs at a time.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Poses of quest people. role and act travel to friends, so the same call runs on every computer.
        partial void PosePond84(CastRig rig,int kind,int folk,byte role,byte act,float dt);
        partial void PoseTown84(CastRig rig,int kind,int folk,byte role,byte act,float dt);
        partial void PoseRoad84(CastRig rig,int kind,int folk,byte role,byte act,float dt);
        partial void PoseOdd84(CastRig rig,int kind,int folk,byte role,byte act,float dt);
        partial void PoseCivic124(CastRig rig,int kind,int folk,byte role,byte act,float dt);
        partial void PoseRoutes124(CastRig rig,int kind,int folk,byte role,byte act,float dt);
        partial void PoseCampus124(CastRig rig,int kind,int folk,byte role,byte act,float dt);
        partial void PoseExhibits124(CastRig rig,int kind,int folk,byte role,byte act,float dt);
        partial void PoseSeason127(CastRig rig,int kind,int folk,byte role,byte act,float dt);
        partial void PoseValley127(CastRig rig,int kind,int folk,byte role,byte act,float dt);
        partial void PoseWild127(CastRig rig,int kind,int folk,byte role,byte act,float dt);
        partial void PoseVerse127(CastRig rig,int kind,int folk,byte role,byte act,float dt);
        void Pose84(CastRig rig,int folk,float dt){
            var host=Events16Host.Live;
            if(host==null||!host.Who84(folk,out int kind,out byte role,out byte act))return;
            if(PoseTownFight84(rig,act))return;
            switch(kind){
                case >=40 and <=42:PoseCivic124(rig,kind,folk,role,act,dt);return;
                case >=43 and <=45:PoseRoutes124(rig,kind,folk,role,act,dt);return;
                case >=46 and <=48:PoseCampus124(rig,kind,folk,role,act,dt);return;
                case >=49 and <=51:PoseExhibits124(rig,kind,folk,role,act,dt);return;
                case >=53 and <=55:PoseSeason127(rig,kind,folk,role,act,dt);return;
                case >=56 and <=58:PoseValley127(rig,kind,folk,role,act,dt);return;
                case >=59 and <=61:PoseWild127(rig,kind,folk,role,act,dt);return;
                case 62 or 63:PoseVerse127(rig,kind,folk,role,act,dt);return;
            }
            switch((kind-Events16Host.Quest84First)/5){
                case 0:PosePond84(rig,kind,folk,role,act,dt);break;
                case 1:PoseTown84(rig,kind,folk,role,act,dt);break;
                case 2:PoseRoad84(rig,kind,folk,role,act,dt);break;
                default:PoseOdd84(rig,kind,folk,role,act,dt);break;
            }
        }
        // While true the player is in a quest, and nothing else may begin (Busy84 says the same in words).
        internal bool QuestOn84=>Events16Host.Live!=null&&Events16Host.Live.Events16TakesPart;
        internal string Busy84=>QuestOn84?"Finish what you started first":null;
    }

    public sealed partial class Events16Host
    {
        internal const int Quest84First=20,Quest84Count=44;
        const string Quest84Key="amherst.quests84.v1";

        // One object per quest, made once. Its fields are the state of the quest that runs, and Begin resets them.
        // Only the leader's computer calls the methods marked "leader". Friends see the people, props and cars of
        // Events16Host, and get Draw, Prompt, Goal and the spoken lines; what they press arrives here as Use, Alt or Answer.
        internal abstract class Quest84
        {
            internal Events16Host host;
            internal int kind;
            internal abstract string Id{get;}               // in the save, never changed
            internal virtual string After=>null;            // Id of the quest that must be completed first
            internal virtual float Ignore=>70;              // seconds until somebody who is passed by gives up
            // 0: not now. Ordinary street events have about 8, a rare one 2, one at a fixed place 14.
            internal abstract int Weight(Homecoming g,int band,float hour,int weather,int rep);
            // True for a quest at a fixed place. Weight must be 0 beyond 240 m, and the people still appear unseen.
            internal virtual bool Place(Homecoming g,out Vector2 at,out float face){at=default;face=0;return false;}
            internal abstract void Begin(Homecoming g,Vector2 at,float face);     // leader: add people, props and cars
            internal virtual void Greet(Homecoming g){}                           // leader
            internal abstract string Prompt(Homecoming g);                        // near: "{Use} ...   hold {Use} ..."
            internal virtual bool Reach(Homecoming g)=>!host.events16Joined&&(g.Events16Player-host.events16At).sqrMagnitude<Events16Near*Events16Near;
            internal virtual bool HasAlt=>!host.events16Joined;
            internal virtual bool Scene128SameStation(Vector2 a,Vector2 b)=>true;
            internal abstract void Use(Homecoming g);                             // leader: sets events16Joined to take part, or asks first
            internal virtual void Alt(Homecoming g){}                             // leader
            internal virtual void Answer(Homecoming g,int pick){}                 // leader, after host.Ask84
            internal abstract void Tick(Homecoming g,float dt);                   // leader
            internal virtual void Hit(Homecoming g,int folk,float harm){}         // leader: the player hurt somebody
            internal virtual void Draw(Homecoming g,WorldData data){}             // everybody, from host state alone
            internal virtual int Body(Homecoming g,int folk,byte role)=>-1;       // everybody: same person everywhere
            internal virtual void Failed(Homecoming g,string why){}               // leader: the last line
            internal virtual void Ignored(Homecoming g){}                         // leader: the last line
            internal virtual void Cleared(){}                                     // everybody: free what Draw made
            // The wire check extracts this line for both the payout and its wallet label.
            // Dollars for one way of ending, 1 to 5000. The host computes it for friends.
            internal abstract int Reward(Prize prize,int number); internal abstract string Title{get;}
            // Everybody who took part, on their own computer: things that are not money.
            internal virtual void Won(Homecoming g,int dollars,bool leader){}
        }

        // A quest builds its inactive stage over several frames. The two levels can arrive in any order.
        readonly struct QuestLod84
        {
            readonly Transform root;
            readonly Dictionary<string,Transform> parts;
            readonly Renderer[] near,far;

            internal QuestLod84(Transform root,Dictionary<string,Transform> parts,int count){
                this.root=root;this.parts=parts;
                near=new Renderer[count/2];far=new Renderer[near.Length];
            }
            internal bool Build(Component[] sources,Material material,int budget,ref int high,ref int low){
                int end=Math.Min(sources.Length,high+low+budget);
                for(int i=high+low;i<end;i++){
                    var source=sources[i];
                    string label=source.name;
                    bool detail=label.EndsWith("Near",StringComparison.Ordinal);
                    string key=label.Substring(0,label.Length-(detail?4:3));
                    if(!parts.TryGetValue(key,out var pivot)){
                        pivot=new GameObject(key).transform;
                        pivot.SetParent(root,false);parts.Add(key,pivot);
                    }
                    MeshRenderer renderer;
                    if(source is MeshFilter filter){
                        var child=new GameObject(label);
                        child.transform.SetParent(pivot,false);
                        child.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
                        renderer=child.AddComponent<MeshRenderer>();
                    }else{
                        // Season's instantiated renderers retain their authored shadow and layer settings.
                        renderer=(MeshRenderer)source;
                        var tr=renderer.transform;
                        tr.SetParent(pivot,false);
                        tr.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                        tr.localScale=Vector3.one;
                    }
                    renderer.sharedMaterial=material;
                    if(detail)near[high++]=renderer;else far[low++]=renderer;
                }
                return end==sources.Length;
            }
            internal void Finish(float detail,float cull,float referenceY,float size){
                var group=root.gameObject.AddComponent<LODGroup>();
                group.SetLODs(new[]{new LOD(detail,near),new LOD(cull,far)});
                group.localReferencePoint=new Vector3(0,referenceY,0);group.size=size;
            }
        }

        static Material QuestFinish84(Texture paint,Texture mask){
            var surface=Valley.NewMaterial("Lit");
            surface.SetTexture("_BaseMap",paint);
            surface.SetTexture("_MetallicGlossMap",mask);
            surface.SetFloat("_Smoothness",1);surface.EnableKeyword("_METALLICSPECGLOSSMAP");
            return surface;
        }

        static void ResetQuestParts84(Transform root,Dictionary<string,Transform> parts){
            root.gameObject.SetActive(false);
            foreach(var part in parts.Values){
                part.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                part.localScale=Vector3.one;part.gameObject.SetActive(true);
            }
        }

        static Quest84[] quests84;
        static partial void Pond84(Quest84[] q);            // 20 to 24
        static partial void Town84(Quest84[] q);            // 25 to 29
        static partial void Road84(Quest84[] q);            // 30 to 34
        static partial void Odd84(Quest84[] q);             // 35 to 39
        static partial void Civic124(Quest84[] q);
        static partial void Routes124(Quest84[] q);
        static partial void Campus124(Quest84[] q);
        static partial void Exhibits124(Quest84[] q);
        static partial void Season127(Quest84[] q);         // 53 to 55
        static partial void Valley127(Quest84[] q);         // 56 to 58
        static partial void Wild127(Quest84[] q);           // 59 to 61
        static partial void Verse127(Quest84[] q);          // 62 and 63
        internal static Quest84 Quest84Of(int kind){
            if(quests84==null){
                quests84=new Quest84[Quest84Count];
                Pond84(quests84);Town84(quests84);Road84(quests84);Odd84(quests84);
                Civic124(quests84);Routes124(quests84);Campus124(quests84);Exhibits124(quests84);
                Season127(quests84);Valley127(quests84);Wild127(quests84);Verse127(quests84);
                for(int i=0;i<Quest84Count;i++)if(quests84[i]!=null)quests84[i].kind=Quest84First+i;
            }
            return (uint)(kind-Quest84First)<Quest84Count?quests84[kind-Quest84First]:null;
        }
        Quest84 Now84{
            get{var q=events16Kind>=Quest84First?Quest84Of(events16Kind):null;if(q!=null)q.host=this;return q;}
        }

        // ------------------------------------------------------------ once, or again after a while
        readonly HashSet<string> done84=new();
        bool forced84;
        static string Id84(int kind)=>kind<Quest84First?"e"+kind:Quest84Of(kind)?.Id;
        internal bool Done84(int kind)=>Id84(kind) is string id&&done84.Contains(id);
        internal bool Done84(string id)=>done84.Contains(id);
        // A robbery is no quest: Events20Mugger.cs keeps its own rules.
        void Mark84(int kind){
            if(kind==Lord124Kind&&Lord124Mask!=31)return;
            if(kind==Events20Mugger||forced84||Id84(kind) is not string id||!done84.Add(id))return;
            Events16Save();
        }
        static bool Settles84(int kind,Prize p)=>p!=Prize.None&&p!=Prize.Answer0&&!(p>=Prize.Crate1&&p<=Prize.Crate5);
        bool Closed84(int kind){
            if(Done84(kind))return true;
            if(kind<Quest84First)return false;
            var q=Quest84Of(kind);
            return q==null||q.After!=null&&!done84.Contains(q.After);
        }
        internal float Wait84(int kind){
            Events20EnsureHistory();
            return events20LastAt[kind]<=-5000?0:Mathf.Max(0,Events20RepeatSeconds-(Valley.Time-events20LastAt[kind]));
        }
        void Save84(){
            var s=new StringBuilder(string.Join(",",done84));
            s.Append('|');
            for(int k=0;k<Events20TotalKinds;k++)
                if(Wait84(k)>1&&Id84(k) is string id)s.Append(id).Append(':').Append(Mathf.RoundToInt(Wait84(k)).ToString(CultureInfo.InvariantCulture)).Append(',');
            Homecoming.U4Save.Set(Quest84Key,s.ToString());
        }
        void Load84(){
            var parts=(Homecoming.U4Save.Get(Quest84Key)??"").Split('|');
            foreach(var id in parts[0].Split(','))if(id.Length>0)done84.Add(id);
            if(parts.Length<2)return;
            Events20EnsureHistory();
            foreach(var entry in parts[1].Split(',')){
                int colon=entry.IndexOf(':');
                if(colon<1||!float.TryParse(entry.Substring(colon+1),NumberStyles.Float,CultureInfo.InvariantCulture,out float left)||!(left>0))continue;
                for(int k=0;k<Events20TotalKinds;k++)if(Id84(k)==entry.Substring(0,colon))
                    events20LastAt[k]=Valley.Time-Events20RepeatSeconds+Mathf.Min(left,Events20RepeatSeconds);
            }
        }
        // Dollars and things for one who took part. A friend completes the quest too.
        internal void Won84(Homecoming g,int kind,int dollars,bool leader,Prize result){
            // Both Mark84 and Lord's ending can flush the save immediately.
            if(dollars>0)g.Street13StageCash();
            bool helper=!leader&&Settles84(kind,result);
            // The car can turn into cash. Finish that payment before saving completion.
            bool carPrize=kind==39&&result==Prize.Keep;
            if(helper&&!carPrize)Mark84(kind);
            var q=Quest84Of(kind);
            if(q==null)return;
            q.host=this;q.Won(g,dollars,leader);
            if(helper&&carPrize)Mark84(kind);
        }

        // ------------------------------------------------------------ what quests use
        internal bool Who84(int folk,out int kind,out byte role,out byte act){
            kind=events16Kind;role=act=0;
            if(!events16LiveOn||kind<Quest84First||(uint)folk>=Events16FolkMax||!events16Folk[folk].on)return false;
            role=events16Folk[folk].role;act=events16Folk[folk].act84;return true;
        }
        // Two or three answers on 1 to 3. Answer() gets the choice.
        internal void Ask84(string question,string a,string b,string c=""){
            events20Asking=true;events16AskQ=question;events16Ask0=a;events16Ask1=b;events16Ask2=c;
        }
        internal readonly float[] health84=new float[Events16FolkMax];
        // Fights of quest people: against another of them, or the player with target -1. Town84Fight.cs runs them.
        internal readonly bool[] fights84=new bool[Events16FolkMax];
        partial void FightOn84(int folk,int target);
        partial void FightOff84(int folk);
        internal void Fight84(int folk,int target)=>FightOn84(folk,target);
        internal void Stop84(int folk)=>FightOff84(folk);
        internal bool Fights84(int folk)=>fights84[folk];
        void Tick84(Homecoming g,float dt){
            var q=Now84;
            if(q==null){Events16Clear("no quest");return;}
            TickTownFight84(g,dt);
            if(events16LiveOn&&Now84==q)q.Tick(g,dt);
        }
#if AMHERST_TESTS
        internal void Forget84(){done84.Clear();Events20ResetHistory();}
        internal void Finish84(Homecoming g,Prize p){forced84=false;Events16Finish(g,p,0,"probe");}
#endif
    }
}
