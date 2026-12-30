using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.UIElements.UQueryExtensions;
using UIT=UnityEngine.UIElements;
using Object=UnityEngine.Object;

// The Echo: one rare encounter. At night or in fog, at a wooded or lonely spot, the player
// hears their own voice from between the trees and finds a figure that looks like them.
// Part of the street encounters (Events16): they pay and keep the reputation, and like them it
// runs for the player or the session host only. Probe: -echo17Probe.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        CastRig echo17Rig;
        int echo17RigPerson=-1,echo17Offer=-1;
        string echo17Said="Hello?";

        internal float Echo17Lift(Vector2 at)=>town!=null?town.WalkLift(at):0;
        internal float Echo17Ground0(Vector2 at)=>data.Height(at);

        // Everything round 'mid' that can stand between a camera and the figure. A few at a time.
        static readonly Solid8Shape[] echo17Solids=new Solid8Shape[6000];
        readonly HashSet<Solid8Shape> echo17Taken=new HashSet<Solid8Shape>();
        internal IEnumerable<bool> Echo17Gather(Vector2 mid,float radius,List<Echo17Block> into){
            into.Clear();
            if(town==null)yield break;
            if(solid8!=null){
                int patches=Mathf.Max(1,Mathf.CeilToInt(radius/8)),taken=0;
                float half=radius/patches;
                echo17Taken.Clear();
                for(int px=0;px<patches;px++)for(int py=0;py<patches;py++){
                    int n=solid8.Query(mid+new Vector2((2*px+1)*half-radius,(2*py+1)*half-radius),half,echo17Solids);
                    for(int i=0;i<n;i++){
                        var s=echo17Solids[i];
                        if(s.dead||!echo17Taken.Add(s))continue;
                        bool tree=s.source==Solid8Source.Tree;
                        into.Add(new Echo17Block{round=s.circle,c=s.c,axis=s.axis,hx=s.circle?s.r+(tree?.1f:.03f):s.hx,hz=s.hz,y0=s.y0,y1=s.y1,tree=tree&&s.y1-s.y0>3.4f});
                        // The shared buffer is read to the end before this gives up the frame.
                        taken++;
                    }
                    if(taken>=60){taken=0;yield return true;}
                }
            }else foreach(var tile in town.VisibleTiles()){
                foreach(var h in tile.houses){
                    if((h.center-mid).sqrMagnitude>radius*radius)continue;
                    float g=data.Height(h.center);
                    into.Add(new Echo17Block{c=h.center,axis=new Vector2(h.cos,h.sin),hx=h.half.x,hz=h.half.y,y0=g-.4f,y1=g+3});
                }
                break;
            }
            // The player's own car, left standing somewhere: it hides a figure as well as a wall does.
            if(car!=null&&car.gameObject.activeInHierarchy){
                var at=car.position;var ahead=car.forward;
                var c=new Vector2(at.x,-at.z);
                if((c-mid).sqrMagnitude<(radius+3)*(radius+3))
                    into.Add(new Echo17Block{c=c,axis=new Vector2(ahead.x,-ahead.z).normalized,hx=2.3f,hz=1.05f,y0=at.y-.5f,y1=at.y+1.4f});
            }
            yield return true;
            foreach(var step in town.Echo17Plants(mid,radius,into))yield return step;
        }
        internal bool Echo17Fighting=>street13Swing>=0;
        internal int Echo17Traveler=>traveler;
        internal int Echo17Travelers=>travelers!=null?travelers.Length:0;
        internal void Echo17Choose(int i)=>ChooseTraveler(i);
        internal float Echo17Body=>bodyAngle;
        internal float Echo17Pace=>pace;
        internal string Echo17LastSaid=>echo17Said;

        // The character has no recorded lines; the last thing they said is the last answer they gave.
        internal void Echo17Overhear(){
            if(missions13Offer>=0){echo17Offer=missions13Offer;return;}
            if(echo17Offer<0)return;
            if(missions13Book!=null&&missions13!=null){
                var a=missions13Book.Activities[echo17Offer];
                int line=missions13.State!=Activities.State.Idle?a.Yes:a.No;
                if(line>=0&&line<a.Texts.Length&&!string.IsNullOrEmpty(a.Texts[line]))echo17Said=a.Texts[line];
            }
            echo17Offer=-1;
        }

        // Room for the encounter: no mission, side job, race or wanted level, and not riding.
        internal bool Echo17Busy=>Events16MissionBusy||Side15Host.Events16SideBusy||StreetStars>0||aboard14||Lake27Mounted;

        // Somewhere quiet: the pond, the woods, the water's edge, or the rim of the campus.
        internal bool Echo17Lonely(Vector2 at){
            if(town==null||town.InBuilding(at))return false;
            if(data.stops.Length>1&&(at-data.stops[1].position).sqrMagnitude<170*170)return true;
            var district=DistrictOf(at);
            if(district==Valley.District.Woods||district==Valley.District.Waterside)return true;
            if(district==Valley.District.Downtown||district==Valley.District.Commercial||district==Valley.District.College)return false;
            float trees=Canopy(at,0);
            if(trees>=.45f)return true;
            float campus=(at-new Vector2(-1155,83)).magnitude;
            return campus>540&&campus<860&&trees>=.15f;
        }

        // Not on a carriageway, nor a metre beside one: traffic does not know about the figure.
        internal float Echo17Road(Vector2 at){
            var tile=town!=null?town.Tile(at):null;
            if(tile==null)return 1000;
            var road=data.Nearest(tile,at);
            return road.distance-road.width;
        }
        internal bool Echo17OffRoad(Vector2 at)=>Echo17Road(at)>1;
        // Another question on the screen, which takes the same number keys.
        internal bool Echo17OtherQuestion=>missions13Offer>=0||missions13!=null&&(missions13.State==Activities.State.Stopped||missions13.Question!=null)
            ||Events16Host.Live!=null&&Events16Host.Live.Events16Asking;
        // A window that fills the screen, or a page. A postcard's one clean frame is neither.
        internal bool Echo17Window=>window16||page!=0;
        internal bool Echo17Covered=>Echo17Window||cleanFrame||up14||typing||Pad16.OverMenu
            ||Side15Host.Skills16Live!=null&&Side15Host.Skills16Live.Skills16StatsOpen;
        internal bool Echo17Photo=>cleanFrame&&!window16;

        internal bool Echo17Ground(Vector2 at){
            if(!Events16Resident(at)||!Events16Clear(at)||!Echo17OffRoad(at))return false;
            return !data.lakes.Nearby(WorldData.Cell(at))||data.lakes.Distance(at)<-1;
        }
        internal bool Echo17Trees(Vector2 at){
            var tile=town!=null?town.Tile(at):null;
            if(tile==null)return false;
            Color32 c=tile.At(at);
            return c.a>=9&&c.a<=13;
        }

        // The figure is the character being played: the same model, meshes and materials.
        internal Transform Echo17Figure(Transform root){
            if(activePerson==null||travelers==null)return null;
            if(echo17Rig==null||echo17Rig.body==null||echo17RigPerson!=traveler){
                Echo17FigureDrop();
                echo17Rig=new CastRig(traveler,root);
                echo17RigPerson=traveler;
            }
            var mine=activePerson.body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var its=echo17Rig.body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for(int i=0;i<its.Length&&i<mine.Length;i++){
                its[i].sharedMesh=mine[i].sharedMesh;
                its[i].sharedMaterials=mine[i].sharedMaterials;
            }
            echo17Rig.body.localPosition=Vector3.zero;
            echo17Rig.body.gameObject.SetActive(true);
            return echo17Rig.body;
        }
        internal bool Echo17SameLook(){
            if(activePerson==null||echo17Rig==null||echo17Rig.body==null)return false;
            var mine=activePerson.body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var its=echo17Rig.body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if(mine.Length==0||its.Length!=mine.Length)return false;
            for(int i=0;i<its.Length;i++){
                if(its[i].sharedMesh!=mine[i].sharedMesh)return false;
                var a=its[i].sharedMaterials;var b=mine[i].sharedMaterials;
                if(a.Length!=b.Length)return false;
                for(int m=0;m<a.Length;m++)if(a[m]!=b[m])return false;
            }
            return true;
        }
        internal bool Echo17Stale=>echo17Rig!=null&&echo17RigPerson!=traveler;      // the player changed character
        internal void Echo17Pose(float idle,float stride,float walking,float running){
            if(echo17Rig==null||echo17Rig.body==null)return;
            echo17Rig.idle.Apply(idle/echo17Rig.idle.duration);
            if(walking>0)echo17Rig.walk.Apply(stride,walking);
            if(running>0)echo17Rig.run.Apply(stride,running);
        }
        internal void Echo17FigureDrop(){
            if(echo17Rig!=null&&echo17Rig.body!=null)Object.Destroy(echo17Rig.body.gameObject);
            echo17Rig=null;echo17RigPerson=-1;
        }

        internal bool Echo17Tap(Cmd command)=>I1Tap(command);
        internal bool Echo17Held(Cmd command)=>I1Held(command);

        void Echo17Pause(){
            var host=Echo17Host.Live;
            bool visible=host!=null&&!host.Faulted;
            string Caption()=>host.Echo17WillAsk?"ECHO MICROPHONE · ASK NEXT TIME":host.Echo17Listens?"ECHO MICROPHONE · ON":"ECHO MICROPHONE · OFF";
            UnityEngine.UIElements.Button button=null;
            button=I2Bind("echo-mic",()=>{
                if(host==null||host.Faulted)return;
                try{host.Echo17Switch();button.text=Caption();}
                catch(System.Exception e){host.Echo17Fail(e);button.SetEnabled(false);}
            },visible);
            if(visible)button.text=Caption();
        }
    }

    public sealed partial class Neighborhood
    {
        // Shrubs, thickets and low crowns of the loaded trees, about as large as they are drawn. Trunks are in the solid world.
        internal IEnumerable<bool> Echo17Plants(Vector2 mid,float radius,List<Echo17Block> into){
            Vector2Int a=WorldData.Cell(mid-Vector2.one*radius),b=WorldData.Cell(mid+Vector2.one*radius);
            int seen=0;
            for(int x=a.x;x<=b.x;x++)for(int y=a.y;y<=b.y;y++){
                if(!active.TryGetValue(new Vector2Int(x,y),out var block)||block.grove==null)continue;
                for(int i=0;i<block.grove.Count;i++){
                    if(++seen%96==0)yield return true;
                    if(i>=block.grove.Count)break;
                    var tree=block.grove[i];
                    var m=tree.pose;
                    var p=new Vector2(m.m03,-m.m23);
                    if((p-mid).sqrMagnitude>radius*radius)continue;
                    float wide,high,from=0;
                    if(tree.model13!=0&&plants13&&kinds18!=null){
                        bool crowned=tree.model13<=Trees13;
                        int k=crowned?Which18(tree.model13):tree.model13-Hedge13+Shrubs18;
                        var model=kinds18[k];
                        if(!crowned&&tree.species<18)m.m13+=.06f;
                        var pose=crowned?Pose18(k,tree.species,tree.treeWell,m,out high)
                            :ShrubPose18(tree.model13,tree.species>=18?3+tree.species-18:tree.species%3,m,out high);
                        float breadth=Mathf.Sqrt(pose.m00*pose.m00+pose.m20*pose.m20);
                        m.m13=pose.m13;
                        wide=(model.width>0?model.width:model.height*.6f)*breadth*.4f;
                        if(crowned){
                            // A tall broadleaf tree has its leaves over the line of sight.
                            if(tree.model13>=7){from=.5f;wide*=.7f;}
                            else if(high<7){from=high*.2f;wide*=.75f;}
                            else continue;
                        }
                    }else if(tree.brushRange>0){
                        var box=models[tree.species>=18?frondStart+tree.species-18:brushStart+tree.species%3].bounds;
                        wide=Mathf.Max(box.extents.x,box.extents.z)*new Vector2(m.m00,m.m20).magnitude*.8f;
                        high=box.max.y*m.m11;
                    }else continue;
                    if(high<.35f||wide<.05f)continue;
                    float g=m.m13;
                    into.Add(new Echo17Block{round=true,c=p,hx=wide,y0=g+from-(from>0?0:.4f),y1=g+high*.92f});
                }
            }
        }
    }

    // An upright cylinder or box with its height span, in map metres and world height.
    internal struct Echo17Block{
        internal Vector2 c,axis;
        internal float hx,hz,y0,y1;
        internal bool round,tree;                // tree: a trunk over three metres tall
        internal float Reach=>round?hx:Mathf.Sqrt(hx*hx+hz*hz);
    }

    // How much of a figure standing at a spot can be seen from a lens: twelve points of its body.
    internal static class Echo17View
    {
        internal const int Points=12;
        static readonly float[] High={.2f,.5f,.8f,1.1f,1.4f,1.66f};
        static readonly List<Echo17Block> between=new List<Echo17Block>(128);
        static readonly float[] ground=new float[48];

        // The walking camera of a player at 'player' who looks towards 'at': about 3 m behind, 2 m up.
        internal static Vector3 Eye(Homecoming game,Vector2 player,Vector2 at){
            var back=player+(player-at).normalized*3.1f;
            return new Vector3(back.x,Mathf.Max(game.Echo17Ground0(player)+1.85f*game.PlayerSize,game.Echo17Ground0(back)+1.53f*game.PlayerSize),back.y);
        }
        // eye: x and z are the map point, y the world height.
        internal static float Share(Homecoming game,Vector3 eye,Vector2 at,List<Echo17Block> blocks){
            var from=new Vector2(eye.x,eye.z);
            var line=at-from;
            float length=line.magnitude;
            if(length<.5f)return 1;
            between.Clear();
            for(int i=0;i<blocks.Count;i++){
                var b=blocks[i];
                var d=b.c-from;
                float t=Mathf.Clamp01(Vector2.Dot(d,line)/(length*length)),near=b.Reach+.25f;
                if((d-line*t).sqrMagnitude<near*near)between.Add(b);
            }
            int samples=Mathf.Clamp(Mathf.CeilToInt(length),4,ground.Length);
            for(int i=1;i<samples;i++)ground[i]=game.Echo17Ground0(from+line*((float)i/samples));
            float feet=game.Echo17Ground0(at)+game.Echo17Lift(at);
            var across=new Vector2(-line.y,line.x)/length*.14f;
            int clear=0;
            for(int h=0;h<High.Length;h++)for(int side=-1;side<=1;side+=2){
                var to=at+across*side;
                float height=feet+High[h]*game.PlayerSize;
                bool hidden=false;
                for(int i=1;i<samples&&!hidden;i++){
                    float t=(float)i/samples;
                    hidden=t<.96f&&ground[i]>Mathf.Lerp(eye.y,height,t);
                }
                for(int i=0;i<between.Count&&!hidden;i++)hidden=Hit(between[i],from,eye.y,to,height);
                if(!hidden)clear++;
            }
            return clear/(float)Points;
        }
        // How much of a figure is not behind the player's own body: thirty points over its width and height,
        // against the outline of a person (legs, shoulders with arms, head). eye: x and z are the map point.
        internal static float Beside(Homecoming game,Vector3 eye,Vector2 player,Vector2 at){
            var from=new Vector2(eye.x,eye.z);
            var ahead=player-from;
            float near=ahead.magnitude;
            var line=at-from;
            if(near<.5f||line.magnitude<near)return 1;
            ahead/=near;
            float stands=game.Echo17Ground0(player)+game.Echo17Lift(player),feet=game.Echo17Ground0(at)+game.Echo17Lift(at);
            var across=new Vector2(-line.y,line.x).normalized;
            int clear=0;
            for(int h=0;h<High.Length;h++)for(int side=-2;side<=2;side++){
                var d=at+across*(side*.11f)-from;
                float along=Vector2.Dot(d,ahead);
                if(along<=near){clear++;continue;}
                float t=near/along,off=Mathf.Abs(ahead.x*d.y-ahead.y*d.x)*t,up=Mathf.Lerp(eye.y,feet+High[h]*game.PlayerSize,t)-stands;
                up/=game.PlayerSize;
                float half=up<0?0:up<.9f?.24f:up<1.55f?.35f:up<1.85f?.14f:0;
                if(off>=half*game.PlayerSize)clear++;
            }
            return clear/30f;
        }
        static bool Hit(in Echo17Block b,Vector2 from,float y,Vector2 to,float height){
            float t0=0,t1=1;
            var d=to-from;var o=from-b.c;
            if(b.round){
                float a=d.sqrMagnitude,half=Vector2.Dot(o,d),c=o.sqrMagnitude-b.hx*b.hx,root=half*half-a*c;
                if(root<=0||a<1e-6f)return false;
                root=Mathf.Sqrt(root);
                t0=Mathf.Max(0,(-half-root)/a);t1=Mathf.Min(1,(-half+root)/a);
            }else{
                var v=new Vector2(-b.axis.y,b.axis.x);
                if(!Slab(Vector2.Dot(o,b.axis),Vector2.Dot(d,b.axis),b.hx,ref t0,ref t1))return false;
                if(!Slab(Vector2.Dot(o,v),Vector2.Dot(d,v),b.hz,ref t0,ref t1))return false;
            }
            if(t0>=t1)return false;
            float h0=Mathf.Lerp(y,height,t0),h1=Mathf.Lerp(y,height,t1);
            return Mathf.Max(h0,h1)>=b.y0&&Mathf.Min(h0,h1)<=b.y1;
        }
        static bool Slab(float o,float d,float half,ref float t0,ref float t1){
            if(Mathf.Abs(d)<1e-6f)return Mathf.Abs(o)<=half;
            float a=(-half-o)/d,b=(half-o)/d;
            t0=Mathf.Max(t0,Mathf.Min(a,b));t1=Mathf.Min(t1,Mathf.Max(a,b));
            return t0<t1;
        }
    }

    internal enum Echo17Stage{Off,Calling,Waiting,Facing,Gone,Keepsake}

    [DefaultExecutionOrder(95)]
    public sealed class Echo17Host:MonoBehaviour
    {
        const string SaveKey="amherst.echo.v1";
        const float Near=12,Turn=9,Far=120,Shot=30,StillNeed=5,Keep=1.6f;
        const float Lag=1,Cool=60;
        const float KeyCandela=2200,RimCandela=5000;

        static Echo17Host live;
        internal static Echo17Host Live=>live;
        internal static bool Running=>live!=null&&live.stage!=Echo17Stage.Off;
        // From the figure's arrival to the end: no label or card is drawn over the place where it stands.
        internal static bool Staged=>live!=null&&live.stage>=Echo17Stage.Waiting&&live.stage<=Echo17Stage.Gone;

        // micAsked, micYes: answered on the question card, and said yes there. New names: an answer saved by an
        // earlier build may have been a key meant for something else, so everybody is asked again.
        [Serializable] sealed class Saved{public bool micAsked,micYes,micOff,met;public int kept;public float spent=-1;}
        bool Listens=>saved.micAsked&&saved.micYes&&!saved.micOff;      // half a save says nothing
        Saved saved=new Saved();

        internal bool probe;
        internal IEcho17Mic mic;                  // null: there is none
        internal bool probeHold;                  // the probe holds the encounter back while it sets the stage
        internal bool probeDark;                  // the probe takes one picture without the lamps
        internal bool probePose;                  // the probe takes its pictures: that is not standing still
        internal bool probeBreakSave,probeBreakDraw;      // the probe makes saving or drawing throw
        internal bool probeNoShy;                 // the probe measures the mirroring: no step aside on top of it
        Homecoming game;
        Echo17Stage stage=Echo17Stage.Off;
        Echo17Ears ears;
        readonly float[] chunk=new float[320];
        readonly List<float> horns=new List<float>(8),steps=new List<float>(8);
        bool listening,micFailed,asking,atSpot,rolled,willCome,wasClean,keepTaken,fault,quitting;
        float spotClock,waitLeft=-1,micRetry,hornClock,phaseSeen=-1,sayClock,clock,lineLeft,cardLeft,still,goneClock,turnClock,keepClock;
        int hops,foot,utter,spoke,rewardCash;
        Vector2 spot,playerAnchor,figureAnchor,figureAt,stillAt,mirrorNormal,keepAt;
        float figureFace,backFace,stride,moveSpeed,idle;
        string line="",who="",card1="",card2="";
        Transform root,figureRoot;
        AudioSource voice;
        AudioClip clip;
        GameObject keepsake;
        readonly List<Material> inks=new List<Material>(3);
        struct Past{public float time,body;public Vector2 at;}
        readonly Past[] past=new Past[256];
        int pastHead,pastCount;
        float pastAt;
        // The question has to have been on the screen this long before a key or a click answers it.
        const float Read=.5f;
        float askSeen;
        int askFrame=-10,signFrame=-10,openFrame=-10;
        Font normal,bold;
        // The search for a place, a few microseconds a frame, and what stands round the figure.
        const float Slice=.13f,Enough=.75f;
        const float Woods=100;
        const int Deepest=40;
        enum Job{None,First,Next,Around}
        Job job;
        IEnumerator<bool> work,aside;
        bool jobDone,jobFound;
        Vector2 jobSpot;
        float jobShare,jobHalf;
        readonly List<Echo17Block> wide=new List<Echo17Block>(4096),around=new List<Echo17Block>(512),local=new List<Echo17Block>(512);
        readonly List<(float score,Vector2 at)> spots=new List<(float,Vector2)>(128);
        bool aroundReady;
        readonly List<Vector2> trunks=new List<Vector2>(1024);
        // The step it takes when the player looks straight at it.
        const float DriftPace=2.35f,DriftReach=2.5f;
        int shy;
        Vector2 shyLens;
        bool drifting,hasHome;
        Vector2 driftTo,driftHome;
        float hiddenFor,echo132Check;
        bool echo132Covered;
        internal int Drifts;
        internal float DriftFar;
        Light keyLight,rimLight;
        internal double WorstSlice,SliceTotal;
        internal int Slices,Refused,RefusedRoad,AsideSteps,Over,OverWithGc;
        internal string Chosen="",WorstAt="";
        string phase="";


        // For the probe.
        internal Echo17Stage Stage=>stage;
        internal bool Listening=>listening;
        internal bool Asking=>asking;
        internal Echo17Ears Ears=>ears;
        internal Vector2 VoiceAt=>spot;
        internal Vector2 FigureAt=>figureAt;
        internal float FigureFace=>figureFace;
        internal float BackFace=>backFace;
        internal Vector2 KeepAt=>keepAt;
        internal int Hops=>hops;
        internal int Spoke=>spoke;
#if AMHERST_TESTS
        internal int LineSamples { get; private set; }
        internal string StepWait {
            get {
                string reason=probeNoShy?"probe":game.Echo17Pace>0?"walking":drifting?"stepping":
                    aside!=null?"initial step":TurningAside?"turning":shy!=0?"searching":
                    hiddenFor<0?"no clear ground":!Seen(figureAt,1)?"outside view":
                    echo132Covered?"checking scenery":Echo17Beside(figureAt)>=.7f?"clear":"checking shoulder";
                return $"wait={reason} turn={turnClock:F2} hidden={hiddenFor:F2} candidate={shy} steps={Drifts} remaining={(drifting?Vector2.Distance(figureAt,driftTo):0):F2}";
            }
        }
#endif
        internal int Kept=>saved.kept;
        internal float Spent=>saved.spent;
        internal string Line=>lineLeft>0?line:"";
        internal string Hint=>stage==Echo17Stage.Facing?HintText():"";
        internal AudioSource Voice=>voice;
        internal float[] LastSound;
        internal float Step85=>stride;
        internal float Speed85=>moveSpeed;
        internal Transform FigureRoot=>figureRoot;
        internal float Lamps=>keyLight!=null&&keyLight.enabled?keyLight.intensity:0;
        internal bool FigureShown=>figureRoot!=null&&figureRoot.gameObject.activeSelf;
        internal bool Echo17Listens=>Listens;
        internal bool Echo17Answered=>saved.micAsked;
        internal bool Echo17WillAsk=>!saved.micAsked&&!Listens&&saved.met;
        internal bool SignShown=>signFrame>=Time.frameCount-2;
        internal static bool Echo17OldSave(string json){var old=new Saved();JsonUtility.FromJsonOverwrite(json,old);return old.micYes;}
        internal string Ended="";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(live!=null||Valley.Headless)return;
            if(!Wanted(Valley.Has,Valley.Testing,Valley.Failed("events"),out bool probe))return;
            var go=new GameObject("The Echo");
            DontDestroyOnLoad(go);
            live=go.AddComponent<Echo17Host>();
            live.probe=probe;
        }

        // The self-test only under -amherstTest: without it there is a real microphone and a real save.
        // Never on a dedicated server: nobody plays at that computer.
        internal static bool Wanted(Func<string,bool> has,bool testing,bool off,out bool probe){
            probe=testing&&has("-echo17Probe");
            if(has("-coop16Server")||has("-coop16ServerProbe"))return false;
            return probe||!testing&&!off;
        }

        void Awake(){
            normal=Resources.Load<Font>("barlow600");
            bold=Resources.Load<Font>("barlow800");
            if(!Valley.Testing){
                mic=new Echo17RealMic();      // a test never gets a real one
                // Never import a microphone decision from a legacy profile.
                string json=Homecoming.U4Save.Get(SaveKey);
                if(!string.IsNullOrEmpty(json))try{saved=JsonUtility.FromJson<Saved>(json)??new Saved();}
                catch(ArgumentException){saved=new Saved();}
            }
            ears=new Echo17Ears(Echo17Sound.Rate);
        }

        void Save(){
            if(probeBreakSave)throw new InvalidOperationException("probe: the save fails");
            if(Valley.Testing)return;
            Homecoming.U4Save.Set(SaveKey,JsonUtility.ToJson(saved));      // flags and numbers only
            Homecoming.U4Save.Flush();
        }

        // The answer on the question card. Nothing else ever says yes.
        internal void Echo17Listen(bool on){
            saved.micAsked=true;saved.micYes=on;saved.micOff=false;asking=false;
            if(stage!=Echo17Stage.Off)Meet();
            Mind(on);
        }
        // The row under the pause card: off and on again for somebody who has said yes. For somebody who
        // has not, it cannot say it for them; the Echo asks again.
        internal void Echo17Switch(){
            if(Listens){saved.micOff=true;Mind(false);}
            else if(saved.micAsked&&saved.micYes){saved.micOff=false;micTries=0;Mind(true);}
            else{saved.micAsked=false;micTries=0;Save();}
        }
        // The night is used up only once the two have really met: the card answered, or the figure come up to.
        void Meet(){
            if(saved.spent<0)saved.spent=Mathf.Repeat(Valley.Hour-5,24);
            saved.met=true;Save();
        }
        void Mind(bool on){
            micFailed=false;micRetry=0;
            if(!on){Release();ears.Clear();DropSound();}
            Save();
        }

        internal void Talk132ChangeDevice(){
            if(!Valley.Testing&&listening)Release();
        }
        void Release(){
            // Whatever the reason: the sentence it was in the middle of does not stay behind.
            if(listening){mic?.Stop();ears?.Drop();}
            listening=false;
        }

        void Update(){
            if(fault)return;
            try{Tick();}catch(Exception e){Fail(e);}
        }
        void LateUpdate(){
            if(fault||game==null){HideOverlay();return;}
            try{Late();Draw();}catch(Exception e){Fail(e);}
        }
        void OnDisable(){HideOverlay();Echo17Silence();}
        void OnApplicationFocus(bool focus){if(!focus&&!probe)Echo17Silence();}
        void OnApplicationPause(bool pause){if(pause)Echo17Silence();}
        void OnApplicationQuit(){quitting=true;Echo17Silence();}
        // Another window in front, or the end: nothing heard is kept.
        internal void Echo17Silence(){Release();ears?.Clear();DropSound();}
        void OnDestroy(){
            Release();ears?.Clear();End("unload");
            if(root!=null)Destroy(root.gameObject);
            foreach(var m in inks)if(m)Destroy(m);
            if(live==this)live=null;
        }
        internal bool Faulted=>fault;
        internal void Echo17Fail(Exception e)=>Fail(e);
        void Fail(Exception e){
            fault=true;
            HideOverlay();
            Valley.Disable("echo17",e.GetType().Name+": "+e.Message);
            Debug.LogException(e);
            try{End("fault");}catch(Exception){}
            try{Echo17Silence();}catch(Exception){}
            if(probe&&!probeBreakSave&&!probeBreakDraw){Debug.Log("PROBE FAIL echo17 boot "+e.Message);Application.Quit();}
        }

        static bool NightOrFog=>Valley.Hour>=22||Valley.Hour<5||Valley.Weather==3;

        void Tick(){
            if(voice!=null)voice.mute=Valley.Muted||Valley.Paused;
            // What has been played is not kept.
            if(clip!=null&&!Valley.Paused&&(voice==null||!voice.isPlaying))DropSound();
            var now=Homecoming.Game;
            if(now==null||!now.Events16Alive){
                if(game!=null){End("left");Release();ears.Clear();game=null;}
                return;
            }
            if(game!=now){End("left");game=now;Warm();}
            var events=Events16Host.Live;
            if(events==null||game.Events16Server){End("server");Release();ears.Clear();return;}
            WatchNight();
            game.Echo17Overhear();
            Record();
            float dt=Valley.Paused?0:Valley.Dt;
            if(lineLeft>0)lineLeft-=dt;
            if(cardLeft>0)cardLeft-=dt;
            if(micRetry>0)micRetry-=Time.unscaledDeltaTime;

            spotClock-=Time.unscaledDeltaTime;
            if(spotClock<=0){
                spotClock=.5f;
                atSpot=NightOrFog&&game.Events16Afoot&&game.Echo17Lonely(game.Events16Player);
            }
            Listen();
            bool open=Valley.Page==0&&!game.Events16Clean&&!Valley.Paused;
            if(stage==Echo17Stage.Off){Wait(events,dt);return;}
            // Another question takes the card away, unanswered; it comes again another time.
            if(asking&&game.Echo17OtherQuestion)asking=false;
            askSeen=asking&&askFrame>=Time.frameCount-1?askSeen+Time.unscaledDeltaTime:0;
            if(askSeen<=0){press=0;free1=free2=false;}
            if(!open)return;
            // Before the answer: a key that has just taken a job answers nothing here.
            if(stage!=Echo17Stage.Gone&&stage!=Echo17Stage.Keepsake&&game.Echo17Busy){End("busy");return;}
            Answer();
            Advance(events,dt);
        }

        // A new game night starts when the clock passes five in the morning.
        void WatchNight(){
            float phase=Mathf.Repeat(Valley.Hour-5,24);
            float from=phaseSeen>=0?phaseSeen:saved.spent;
            if(from>=0&&from-phase>5){rolled=false;if(saved.spent>=0){saved.spent=-1;Save();}}
            phaseSeen=phase;
        }

        void Wait(Events16Host events,float dt){
            if(dt<=0||probeHold)return;
            if(!atSpot||saved.spent>=0||game.Echo17Busy||events.Events16Active||Valley.Page!=0){waitLeft=-1;if(job==Job.First)Stop_();return;}
            if(job==Job.First){
                Work();
                if(jobDone){if(jobFound&&NightOrFog&&game.Events16Afoot)Call();else{Stop_();waitLeft=5;}}
                return;
            }
            if(!rolled){
                rolled=true;
                // The first meeting is certain; after that it is one night in three.
                willCome=!saved.met||UnityEngine.Random.value<.33f;
                waitLeft=-1;
            }
            if(!willCome)return;
            if(waitLeft<0)waitLeft=probe?.6f:saved.met?UnityEngine.Random.Range(40f,150f):UnityEngine.Random.Range(5f,12f);
            waitLeft-=dt;
            if(waitLeft<=0)Begin();
        }

        // A place 25 to 45 m off, among trees where there are any, and ahead rather than behind.
        // For the last hop, where somebody will stand, it also has to be open to the eye.
        IEnumerable<bool> Seek(Vector2 from,Vector2 lean,bool seen){
            float turn=UnityEngine.Random.value*Mathf.PI*2,best=-1e9f;
            jobFound=false;jobShare=jobHalf=0;
            bool bare=false,decent=false;
            int deep=0;
            var bareSpot=from;
            float bareShare=0,bareHalf=0;
            for(int pass=0;pass<2;pass++){
                spots.Clear();
                for(int ring=0;ring<4;ring++)for(int i=0;i<24;i++){
                    float a=turn+(i+pass*.5f)*Mathf.PI/12,far=27+ring*5+pass*2.5f;
                    var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    var p=from+dir*far;
                    yield return true;
                    phase="ground";
                    if(!game.Echo17Ground(p))continue;
                    yield return true;
                    phase="wooded";
                    float wooded=Wooded(p);
                    yield return true;
                    phase="open";
                    // The voice goes among trees: where it leads decides where the figure can stand.
                    float score=Vector2.Dot(dir,lean)*2+wooded*(seen?2:6)+(Open(from,p)?1:0)+UnityEngine.Random.value;
                    spots.Add((score,p));
                }
                if(seen){
                    if(pass==0){
                        foreach(var step in game.Echo17Gather(from,62,wide))yield return step;
                        trunks.Clear();
                        for(int i=0;i<wide.Count;i++)if(wide[i].tree)trunks.Add(wide[i].c);
                        yield return true;
                    }
                    // The woods first: places with trees round them and behind them are tried before open ones.
                    for(int i=0;i<spots.Count;i++){
                        var p=spots[i].at;
                        phase="trees";
                        int round=0,behind=0;
                        for(int t=0;t<trunks.Count;t++){
                            var d=trunks[t]-p;
                            float far=d.sqrMagnitude;
                            if(far<4*4||far>12*12)continue;
                            round++;
                            if(Vector2.Dot(d,p-from)>0)behind++;
                        }
                        spots[i]=(spots[i].score+(round>=3?Woods:0)+Mathf.Min(round,8)*.5f+Mathf.Min(behind,5)*.6f,p);
                        if(i%6==5)yield return true;
                    }
                }
                phase="sort";
                spots.Sort((a,b)=>b.score.CompareTo(a.score));
                yield return true;
                phase="after sort";
                if(!seen){
                    if(spots.Count==0)continue;
                    jobSpot=spots[0].at;jobFound=true;
                    yield break;
                }
                for(int c=0;c<spots.Count;c++){
                    var p=spots[c].at;
                    bool woods=spots[c].score>Woods/2;
                    // One open place that passes is enough to fall back on. And the woods are not tried for ever:
                    // after so many that do not pass, the open ones get their turn, or the voice keeps them waiting.
                    // But never stop looking while nothing found so far is open to the eye.
                    if(woods?++deep>Deepest&&(bare||decent):bare)continue;
                    phase="near";
                    // What stands within 17 m, a thousand things at a time.
                    local.Clear();
                    for(int i=0;i<wide.Count;i++){
                        if((wide[i].c-p).sqrMagnitude<17*17)local.Add(wide[i]);
                        if(i%1024==1023){yield return true;phase="near";}
                    }
                    yield return true;
                    var back=(from-p).normalized;
                    // From where the player comes first: that must be open. Not on one line only, nobody walks
                    // so straight: a few steps to either side too, where a trunk close to the lens would cover it.
                    float sum=0,least=1;
                    int tried=0;
                    for(int k=0;k<7&&least>=.5f;k++){
                        float share=View(p,back,k<3?0:(k%2==1?9:-9),k<3?6+k*3:k<5?12:9);
                        sum+=share;least=Mathf.Min(least,share);tried++;
                        yield return true;
                    }
                    float mean=sum/tried;
                    if(least<.5f){
                        float poor=least+mean*.1f-2;
                        if(poor>best){best=poor;jobSpot=p;jobFound=true;jobShare=mean;jobHalf=0;}
                        continue;
                    }
                    int open=0;
                    for(int k=0;k<10;k++){
                        float angle=(k<6?30*(k/2+1):45)*(k%2==0?1:-1);
                        if(View(p,back,angle,k<6?9:k<8?6:12)>=Enough)open++;
                        yield return true;
                    }
                    // Room to either side, where it goes when it mirrors a step.
                    int room=0;
                    var aside=new Vector2(-back.y,back.x);
                    for(int side=-1;side<=1;side+=2){
                        var q=p+aside*(side*3);
                        phase="room";
                        if(game.Events16Clear(q)&&game.Echo17OffRoad(q)&&Echo17View.Share(game,Echo17View.Eye(game,p+back*9,p),q,local)>=Enough)room++;
                        yield return true;
                    }
                    float half=open/10f,total=mean*3+half*2+room*.4f+(woods?.3f:0);
                    decent|=least>=Enough;
                    if(total>best){best=total;jobSpot=p;jobFound=true;jobShare=mean;jobHalf=half;}
                    if(mean>=.9f&&least>=Enough&&half>=.6f&&room>=1){
                        if(woods){jobSpot=p;jobShare=mean;jobHalf=half;yield break;}
                        bare=true;bareSpot=p;bareShare=mean;bareHalf=half;
                    }
                }
            }
            // Nothing among trees within reach passes: the open place it is.
            if(bare){jobSpot=bareSpot;jobShare=bareShare;jobHalf=bareHalf;}
        }
        float View(Vector2 at,Vector2 back,float degrees,float far){
            phase="view";
            float a=degrees*Mathf.Deg2Rad,c=Mathf.Cos(a),n=Mathf.Sin(a);
            var player=at+new Vector2(back.x*c-back.y*n,back.x*n+back.y*c)*far;
            return Echo17View.Share(game,Echo17View.Eye(game,player,at),at,local);
        }
        // How much of the ground round a point is forest, 0 to 1.
        float Wooded(Vector2 at){
            int n=game.Echo17Trees(at)?1:0;
            for(int k=0;k<8;k++){
                var d=WorldData.Direction(k*Mathf.PI/4);
                if(game.Echo17Trees(at+d*6))n++;
                if(game.Echo17Trees(at+d*11))n++;
            }
            return n/17f;
        }
        bool Open(Vector2 a,Vector2 b){
            for(int i=1;i<10;i++)if(game.Events16Indoors(Vector2.Lerp(a,b,i/10f)))return false;
            return true;
        }

        void Start_(Job kind,IEnumerable<bool> what){
            Stop_();
            job=kind;jobDone=false;work=what.GetEnumerator();
        }
        void Stop_(){
            work?.Dispose();work=null;job=Job.None;jobDone=false;aside=null;
            echo132Covered=false;echo132Check=0;
            shy=0;drifting=hasHome=false;hiddenFor=0;
        }
        // For the probe: what every step cost, by kind.
        internal readonly Dictionary<string,List<float>> Costs=new Dictionary<string,List<float>>();
        bool measuring;
        void Note(string kind,double ms){
            if(!probe||measuring)return;
            if(!Costs.TryGetValue(kind,out var all))Costs[kind]=all=new List<float>(4096);
            all.Add((float)ms);
        }
        void Cost(double ms,string at){
            Note("slice",ms);
            if(ms>WorstSlice){WorstSlice=ms;WorstAt=at;}
            // Every piece of work is a few hundredths of a millisecond to 0.2. A frame above 0.5 is the machine
            // holding up one of them (0.82 ms seen in a single ground check, no garbage collection), so the
            // self-test allows one such frame in a run, as long as the mean stays under 0.15 ms.
            if(ms>.5){Over++;if(probe)Debug.Log("AMHERST echo17: slow slice "+ms.ToString("0.000")+" ms, "+at);}
            SliceTotal+=ms;Slices++;
        }
        static double Since(long then)=>(System.Diagnostics.Stopwatch.GetTimestamp()-then)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        // Once, while the world is new: the code is compiled here and not in the middle of a search.
        void Warm(){
            var at=game.Events16Player;
            var two=new List<Echo17Block>{
                new Echo17Block{round=true,c=at+new Vector2(0,4),hx=.3f,y0=-1000,y1=1000},
                new Echo17Block{c=at+new Vector2(0,3),axis=Vector2.right,hx=.3f,hz=.3f,y0=-1000,y1=1000}};
            Echo17View.Share(game,Echo17View.Eye(game,at,at+new Vector2(0,8)),at+new Vector2(0,8),two);
            foreach(var step in game.Echo17Gather(at,8,local)){}
            foreach(var step in Seek(at,Vector2.up,false)){}
            jobFound=false;
            var kept=figureAt;
            figureAt=at+new Vector2(0,8);
            for(var step=Aside(at);step.MoveNext();){}
            Echo17Viewed(figureAt,at);
            figureAt=at+new Vector2(0,8);
            Echo17Beside(figureAt);
            shy=1;while(shy!=0)Away(at,at-new Vector2(0,3));
            figureAt=kept;AsideSteps=0;
            drifting=hasHome=false;hiddenFor=0;Drifts=0;DriftFar=0;
            spots.Clear();spots.Add((0,at));spots.Add((1,at));
            spots.Sort((a,b)=>b.score.CompareTo(a.score));
            spots.Clear();local.Clear();
        }
        // A slice of the work in hand.
        void Work(){
            if(work==null)return;
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
            var doing=job;int collected=GC.CollectionCount(0);string slowest="";double slow=0,then=0;
            do{
                phase="gather";
                bool more=work.MoveNext();
                double now=Since(began);
                Note(phase,now-then);
                if(now-then>slow){slow=now-then;slowest=phase;}
                then=now;
                if(more)continue;
                work.Dispose();work=null;jobDone=true;
                if(job==Job.Around){aroundReady=true;job=Job.None;}
                break;
            }while(Since(began)<Slice);
            double ms=Since(began);
            bool gc=GC.CollectionCount(0)!=collected;
            if(ms>.5&&gc)OverWithGc++;
            // The text only when it is read: the search itself leaves no garbage.
            Cost(ms,!measuring&&(ms>WorstSlice||probe&&ms>.5)?doing+" "+slowest+" "+slow.ToString("0.000")+(gc?" with a garbage collection":""):"search");
        }

        // The share of the figure a player standing at 'me' and looking at it would see.
        internal float Echo17Viewed(Vector2 at,Vector2 me)=>Echo17View.Share(game,Echo17View.Eye(game,me,at),at,around);

        // The share of the figure the real lens has in front of it, standing at 'at'.
        internal float Echo17Share(Vector2 at){
            var cam=Valley.Cam;
            if(cam==null)return 1;
            var eye=cam.transform.position;
            return Echo17View.Share(game,new Vector3(eye.x,eye.y,-eye.z),at,around);
        }

        internal bool Begin(){
            if(game==null||stage!=Echo17Stage.Off||!game.Events16Afoot||!NightOrFog||saved.spent>=0||game.Echo17Busy)return false;
            if(Events16Host.Live==null||Events16Host.Live.Events16Active)return false;
            if(job!=Job.First)Start_(Job.First,Seek(game.Events16Player,WorldData.Direction(game.Events16Heading),false));
            return true;
        }
        void Call(){
            spot=jobSpot;Stop_();aroundReady=false;
            askSeen=0;press=0;free1=free2=false;      // a new card: nothing from before counts
            stage=Echo17Stage.Calling;hops=0;utter=0;sayClock=.3f;clock=0;still=0;keepTaken=false;waitLeft=-1;Ended="";
            asking=!saved.micAsked&&!game.Echo17OtherQuestion;
            MakeRoot();
            Debug.Log("AMHERST echo17: began");
        }

        void MakeRoot(){
            if(root!=null)return;
            root=new GameObject("Echo17").transform;
            DontDestroyOnLoad(root.gameObject);
            figureRoot=new GameObject("Echo17 figure").transform;
            figureRoot.SetParent(root,false);
            figureRoot.gameObject.SetActive(false);
            keyLight=Lamp("Echo17 pale light",new Color(.62f,.76f,1),3.6f);
            rimLight=Lamp("Echo17 cold rim",new Color(.5f,.68f,1),3.6f);
            var go=new GameObject("Echo17 voice");
            go.transform.SetParent(root,false);
            voice=go.AddComponent<AudioSource>();
            voice.playOnAwake=false;voice.spatialBlend=1;voice.dopplerLevel=0;voice.priority=64;
            voice.rolloffMode=AudioRolloffMode.Linear;voice.minDistance=8;voice.maxDistance=75;voice.volume=.85f;
        }

        // Two small lamps without shadows that go where the figure goes. Their reach ends a few steps off.
        Light Lamp(string name,Color colour,float range){
            var go=new GameObject(name);
            go.transform.SetParent(figureRoot,false);
            var light=go.AddComponent<Light>();
            light.type=LightType.Point;light.shadows=LightShadows.None;light.color=colour;light.range=range;
            light.intensity=0;light.enabled=false;
            return light;
        }
        // Only in the dark: by day and in a day's fog it looks exactly like the player.
        void Glow(Vector3 feet){
            var cam=Valley.Cam;
            if(cam==null||keyLight==null)return;
            var to=cam.transform.position-feet;
            float far=to.magnitude;
            to.y=0;to.Normalize();
            var side=new Vector3(-to.z,0,to.x);
            float level=Mathf.SmoothStep(0,1,(Valley.Night-.35f)/.5f)*Mathf.Clamp01((40-far)/15);
            bool on=level>.01f;
            keyLight.enabled=on;rimLight.enabled=on;
            if(!on)return;
            keyLight.transform.position=feet+to*1.2f+side*1f+Vector3.up*(1.7f*game.PlayerSize);
            rimLight.transform.position=feet-to*.8f-side*.9f+Vector3.up*(1.9f*game.PlayerSize);
            if(probeDark){keyLight.enabled=false;rimLight.enabled=false;}
            keyLight.intensity=Homecoming.LampLight(KeyCandela)*level;
            rimLight.intensity=Homecoming.LampLight(RimCandela)*level;
        }

        void Advance(Events16Host events,float dt){
            if(dt<=0)return;
            clock+=dt;
            var me=game.Events16Player;
            bool driving=!game.Events16Walking;
            if(stage==Echo17Stage.Calling||stage==Echo17Stage.Waiting||stage==Echo17Stage.Facing){
                var there=stage==Echo17Stage.Calling?spot:figureAt;
                bool hit=hops>=2&&(game.Echo17Fighting&&(there-me).sqrMagnitude<3.5f*3.5f
                    &&Vector2.Dot(WorldData.Direction(game.Echo17Body),(there-me).normalized)>.4f);
                if(hit){Laugh("attacked");return;}
                if(driving&&Mathf.Abs(game.Events16Speed)>3.5f){Laugh("drove off");return;}
                if((there-me).sqrMagnitude>Far*Far){Laugh("ran away");return;}
                if(clock>300){End("faded");return;}
            }
            sayClock-=dt;
            if(sayClock<=0&&stage!=Echo17Stage.Gone&&stage!=Echo17Stage.Keepsake){
                sayClock=stage==Echo17Stage.Facing?6.5f:5.5f;
                Speak();
                // Always a quiet stretch after it, to hear and be heard in.
                if(clip!=null)sayClock=Mathf.Max(sayClock,clip.length+2.5f);
            }
            switch(stage){
                case Echo17Stage.Calling:
                    if(hops>=2)break;
                    float off=Vector2.Distance(me,spot);
                    // Look for the next place at once: the player is on the way the whole time it takes.
                    if(job!=Job.Next&&off<50){
                        var stand=spot+(me-spot).normalized*11;
                        Start_(Job.Next,Seek(stand,(spot-stand).normalized,hops+1>=2));
                    }
                    if(job!=Job.Next)break;
                    if(off<Near&&!jobDone)hopWait+=Time.unscaledDeltaTime;
                    hopFrames++;
                    Work();
                    if(!jobDone||off>=Near)break;
                    float to=Vector2.Distance(me,jobSpot);
                    if(!jobFound||to<24.5f||to>45||(jobSpot-spot).sqrMagnitude<13*13){
                        // The player came another way: look again from where they are.
                        if(probe)Debug.Log("AMHERST echo17 probe: looked again after "+hopFrames+" frames, found "+jobFound+", "+to.ToString("0.0")+" m off, "+(jobSpot-spot).magnitude.ToString("0.0")+" m on");
                        Start_(Job.Next,Seek(me,(spot-me).normalized,hops+1>=2));
                        break;
                    }
                    if(probe)Debug.Log("AMHERST echo17 probe: hop search "+hopFrames+" frames, "+hopWait.ToString("0.00")+" s of them with the player waiting");
                    hopFrames=0;hopWait=0;
                    spot=jobSpot;hops++;sayClock=1.2f;
                    Chosen=hops>=2?"straight "+jobShare.ToString("0.00")+", half circle "+jobHalf.ToString("0.0"):"";
                    Stop_();
                    if(voice!=null)voice.Stop();
                    if(hops>=2)Show(me);
                    break;
                case Echo17Stage.Waiting:
                    Work();
                    // The shoulder can hide the figure before it turns to face the player.
                    if(aroundReady&&(me-figureAt).sqrMagnitude>=Turn*Turn){
                        Shy(me,dt);
                        var before65=figureAt;
                        if(drifting)StepAside65(me,dt);
                        moveSpeed=Mathf.MoveTowards(moveSpeed,Vector2.Distance(before65,figureAt)/Mathf.Max(dt,.001f),dt*9);
                    }
                    if((me-figureAt).sqrMagnitude<Turn*Turn){
                        stage=Echo17Stage.Facing;turnClock=0;sayClock=2;still=0;stillAt=me;
                        Meet();
                        playerAnchor=me;figureAnchor=figureAt;
                        mirrorNormal=(figureAt-me).normalized;
                        aside=Aside(me);
                        shy=0;drifting=hasHome=false;hiddenFor=0;
                        pastCount=0;passing=0;passClock=passBan=0;hiddenClock=0;inSight=true;openAt=figureAt;
                    }
                    break;
                case Echo17Stage.Facing:
                    Work();
                    if(aside!=null){
                        long timed=System.Diagnostics.Stopwatch.GetTimestamp();
                        if(!aside.MoveNext())aside=null;
                        double took=Since(timed);Note("aside",took);Cost(took,"aside");
                    }
                    Shy(me,dt);
                    Follow(me,dt);
                    Stillness(me,dt);
                    break;
                case Echo17Stage.Gone:
                    goneClock+=dt;
                    // It goes between two looks: as soon as nobody sees it, and soon in any case.
                    if(!Seen(figureAt,2)||goneClock>2.2f)Drop_();
                    break;
                case Echo17Stage.Keepsake:
                    keepClock+=dt;
                    if(!keepTaken&&(me-keepAt).sqrMagnitude<Keep*Keep){
                        keepTaken=true;saved.kept++;Save();
                        card1="You keep the little cassette.";card2="The tape in it is blank.";cardLeft=5;keepClock=0;
                        if(keepsake!=null)keepsake.SetActive(false);
                    }
                    if(keepTaken&&keepClock>5||keepClock>120||(me-keepAt).sqrMagnitude>70*70)End("done");
                    break;
            }
        }

        void Show(Vector2 me){
            stage=Echo17Stage.Waiting;
            figureAt=spot;
            backFace=figureFace=WorldData.Heading(figureAt-me);
            game.Echo17Figure(figureRoot);
            figureRoot.gameObject.SetActive(true);
            moveSpeed=0;idle=stride=0;
            aroundReady=false;
            Start_(Job.Around,game.Echo17Gather(figureAt,24,around));
        }

        // A little to the side of the line from the lens through the player, so that both are in the picture.
        // One place to try a frame; it is done well before the figure starts to mirror.
        IEnumerator<bool> Aside(Vector2 me){
            var cam=Valley.Cam;
            if(cam==null)yield break;
            var lens=new Vector2(cam.transform.position.x,-cam.transform.position.z);
            var line=me-lens;
            if(line.magnitude<1)yield break;      // through its own eyes there is no back in the way
            line.Normalize();
            var from=figureAt;
            float far=Vector2.Distance(lens,from);
            var now=from-lens;
            float at=Mathf.Atan2(line.x*now.y-line.y*now.x,Vector2.Dot(line,now));
            var best=from;
            float score=Echo17Share(from)*3+(Mathf.Abs(at)>=.15f?2:0);
            foreach(float size in new[]{.165f,.21f,.26f})for(int side=-1;side<=1;side+=2){
                yield return true;
                float a=size*side,c=Mathf.Cos(a),n=Mathf.Sin(a);
                var q=lens+new Vector2(line.x*c-line.y*n,line.x*n+line.y*c)*far;
                if(!game.Echo17Ground(q)||Echo17Beside(q)<.7f)continue;
                float value=Echo17Share(q)*3+2-Vector2.Distance(q,from)*.15f;
                if(value>score){score=value;best=q;}
            }
            if(best==from)yield break;
            AsideSteps++;
            figureAnchor=best;mirrorNormal=(best-me).normalized;
        }

        // Turn round, then do what the player did a second ago, as a mirror would.
        void Follow(Vector2 me,float dt){
            // Not more than 120 a second, so that the buffer always reaches back past the lag.
            if(pastCount==0||clock-pastAt>=1f/120){
                pastAt=clock;
                past[pastHead]=new Past{time=clock,at=me,body=game.Echo17Body};
                pastHead=(pastHead+1)%past.Length;
                pastCount=Mathf.Min(past.Length,pastCount+1);
            }
            turnClock+=dt;
            var was=figureAt;
            float toPlayer=WorldData.Heading(me-figureAt);
            float want=turnClock<Lag+.2f?toPlayer:figureFace;
            // The step aside, while it turns round.
            if(!drifting&&TurningAside)figureAt=Vector2.MoveTowards(figureAt,figureAnchor,2.6f*dt);
            if(drifting){
                StepAside65(me,dt);
                want=toPlayer;
            }
            int found=-1,age=0;
            for(int i=0;i<pastCount&&!drifting;i++){
                int k=(pastHead-1-i+past.Length*2)%past.Length;
                if(past[k].time<=clock-Lag){found=k;age=i;break;}
            }
            if(found>=0){
                // Between the two records on either side of a second ago, so that it moves every frame.
                var then=past[found];
                if(age>0){
                    var next=past[(found+1)%past.Length];
                    float t=Mathf.Clamp01((clock-Lag-then.time)/Mathf.Max(1e-5f,next.time-then.time));
                    then.at=Vector2.Lerp(then.at,next.at,t);
                    then.body=Mathf.LerpAngle(then.body*Mathf.Rad2Deg,next.body*Mathf.Rad2Deg,t)*Mathf.Deg2Rad;
                }
                long timed=System.Diagnostics.Stopwatch.GetTimestamp();
                if(Walk(Mirrored(then.at),me,found,age,dt)){double took=Since(timed);Note("mirror step",took);Cost(took,"mirror step");}
                want=WorldData.Heading(Reflect(WorldData.Direction(then.body),mirrorNormal));
            }
            figureFace=Mathf.MoveTowardsAngle(figureFace*Mathf.Rad2Deg,want*Mathf.Rad2Deg,230*dt)*Mathf.Deg2Rad;
            float speed=(figureAt-was).magnitude/dt;
            moveSpeed=Mathf.MoveTowards(moveSpeed,speed,dt*9);
        }
        static Vector2 Reflect(Vector2 v,Vector2 n)=>v-2*Vector2.Dot(v,n)*n;
        Vector2 Mirrored(Vector2 player)=>figureAnchor+Reflect(player-playerAnchor,mirrorNormal);

        // One step of the mirroring. It does not walk behind a trunk to stay there. It may pass behind one,
        // for under a second, when the way it is about to go comes out again close by; if that turns out
        // otherwise it goes back to where it was last seen.
        const float PassTime=.8f,PassReach=1.5f;
        Vector2 openAt,exitAt,lookedFrom;
        bool inSight=true;
        float hiddenClock;
        int passing;      // 0 in the open, 1 going behind a trunk, 2 going back
        float passClock,passBan;
        bool Stand(Vector2 at,Vector2 me){
            if((at-me).sqrMagnitude<=2.6f*2.6f||!game.Events16Clear(at))return false;
            if(game.Echo17OffRoad(at))return true;
            RefusedRoad++;return false;
        }
        // True when it looked at anything, for the cost.
        bool Walk(Vector2 to,Vector2 me,int found,int age,float dt){
            passBan-=dt;
            bool wants=(to-figureAt).sqrMagnitude>1e-8f,looked=false;
            if(passing==0){
                if(wants||(me-lookedFrom).sqrMagnitude>.0025f){lookedFrom=me;inSight=Echo17Viewed(figureAt,me)>=Enough;looked=true;}
                // The player's own steps can put a trunk in front of it. It does not stay there, or walk on there:
                // back to where it could be seen, or a small step out to one side.
                if(inSight){openAt=figureAt;hiddenClock=0;}
                else if((hiddenClock+=dt)>=PassTime*.5f){
                    hiddenClock=0;
                    if(Echo17Viewed(openAt,me)>=Enough||OutToASide(me))passing=2;
                }
            }
            if(passing==1){
                passClock+=dt;
                if(Echo17Viewed(figureAt,me)>=Enough)passing=0;
                else if(passClock>=PassTime||!wants||Echo17Viewed(exitAt,me)<Enough)passing=2;
            }
            if(passing==2){
                // It never comes to rest behind a trunk.
                figureAt=Vector2.MoveTowards(figureAt,openAt,6*dt);
                if((figureAt-openAt).sqrMagnitude<1e-6f){passing=0;passBan=1;}
                return true;
            }
            if(!wants)return passing==1||looked;
            var step=Vector2.MoveTowards(figureAt,to,6*dt);
            if(!Stand(step,me)){Refused++;return true;}
            float then=Echo17Viewed(step,me);
            if(then>=Enough||passing==1){figureAt=step;return true;}
            float now=Echo17Viewed(figureAt,me);
            if(then>=now)figureAt=step;
            else if(passBan<=0&&now>=Enough&&Comes(me,found,age)){openAt=figureAt;passing=1;passClock=0;figureAt=step;}
            else{Refused++;if(passBan<=0)passBan=.2f;}
            return true;
        }
        bool OutToASide(Vector2 me){
            var across=new Vector2(me.y-figureAt.y,figureAt.x-me.x).normalized;
            for(int i=1;i<=4;i++)for(int side=-1;side<=1;side+=2){
                var q=figureAt+across*(.4f*i*side);
                if(Stand(q,me)&&Echo17Viewed(q,me)>=Enough){openAt=q;return true;}
            }
            return false;
        }
        // Whether the walk it is about to mirror is in the open again within reach; where, in exitAt.
        bool Comes(Vector2 me,int found,int age){
            for(int i=age;;i-=6){
                var q=Mirrored(i<0?me:past[(found+age-i)%past.Length].at);
                float far=(q-figureAt).sqrMagnitude;
                if(far<=PassReach*PassReach&&far>.04f&&Stand(q,me)&&Echo17Viewed(q,me)>=Enough){exitAt=q;return true;}
                if(i<0)return false;
            }
        }

        // The mirror stands anew between the two of them, wherever they are now.
        void Rebase(Vector2 me){
            playerAnchor=me;figureAnchor=figureAt;
            mirrorNormal=(figureAt-me).normalized;
            pastCount=0;passing=0;passClock=passBan=0;hiddenClock=0;inSight=true;openAt=figureAt;
        }
        void StepAside65(Vector2 me,float dt){
            figureAt=Vector2.MoveTowards(figureAt,driftTo,DriftPace*dt);
            DriftFar=Mathf.Max(DriftFar,Vector2.Distance(figureAt,driftHome));
            if((figureAt-driftTo).sqrMagnitude<.0001f){
                drifting=false;
                if(stage==Echo17Stage.Facing)Rebase(me);
            }
        }
        // Check shoulders right away. Trees need the slower scenery test.
        bool TurningAside=>stage==Echo17Stage.Facing&&turnClock<Lag+.2f&&(figureAt-figureAnchor).sqrMagnitude>.0001f;
        void Shy(Vector2 me,float dt){
            if(game.Echo17Pace>0||probeNoShy){
                echo132Covered=false;echo132Check=0;
                if(drifting){drifting=false;Rebase(me);}
                shy=0;hasHome=false;hiddenFor=0;
                return;
            }
            if(drifting)return;
            var cam=Valley.Cam;
            if(cam==null)return;
            var lens=new Vector2(cam.transform.position.x,-cam.transform.position.z);
            // A turn can uncover a place we just ruled out.
            if((lens-shyLens).sqrMagnitude>.25f){
                shy=0;hiddenFor=Mathf.Max(0,hiddenFor);shyLens=lens;
                echo132Covered=false;echo132Check=0;
            }
            if(!Seen(figureAt,1)){
                echo132Covered=false;echo132Check=0;
                shy=0;hiddenFor=0;return;
            }
            bool shoulder=(lens-me).sqrMagnitude>2.25f&&Echo17Beside(figureAt)<.7f;
            // Never spend a scenery sample on a candidate-search frame.
            echo132Check-=dt;
            if(!shoulder&&aroundReady&&aside==null&&!TurningAside&&shy==0&&echo132Check<=0){
                echo132Check=.4f;
                echo132Covered=Echo17Share(figureAt)<.7f;
                if(!echo132Covered)hiddenFor=0;
                return;
            }
            if(!shoulder&&!echo132Covered){
                shy=0;hiddenFor=0;return;
            }
            hiddenFor+=dt;
            if(aside!=null||TurningAside||hiddenFor<.05f)return;
            if(shy==0){shy=1;shyLens=lens;}
            long timed=System.Diagnostics.Stopwatch.GetTimestamp();
            Away(me,lens);
            double took=Since(timed);Note("drift",took);Cost(took,"drift");
        }
        // Skip covered spots before spending a frame on sight lines through trees.
        void Away(Vector2 me,Vector2 lens){
            var from=figureAt;
            if(!hasHome){driftHome=from;hasHome=true;}
            var line=(from-lens).normalized;
            var across=new Vector2(-line.y,line.x);
            var back=me-lens;
            float first=Vector2.Dot(across,back)>0?-1:1;
            const int pairs=15; // From 0.30 to 2.40 meters in 0.15 meter steps.
            int rays=0;
            for(int tries=0;tries<8&&rays<2&&shy<=4*pairs;tries++){
                int i=shy++-1;
                bool strict=i<2*pairs;
                float far=.3f+.15f*((i/2)%pairs);
                var q=from+across*((i&1)==0?first:-first)*far;
                if((q-driftHome).sqrMagnitude>DriftReach*DriftReach||(q-me).sqrMagnitude<2.6f*2.6f)continue;
                if(Echo17Beside(q)<(strict?.85f:.7f))continue;
                if(!game.Echo17Ground(q)||!game.Echo17OffRoad((from+q)*.5f))continue;
                rays++;
                if(Echo17Share(q)<(strict?Enough:.62f)||Echo17Share((from+q)*.5f)<.5f&&Echo17Beside((from+q)*.5f)>.3f)continue;
                driftTo=q;drifting=true;Drifts++;shy=0;hiddenFor=0;
                echo132Covered=false;echo132Check=.4f;
                return;
            }
            if(shy>4*pairs){shy=0;hiddenFor=-.35f;}
        }

        internal float Echo17Beside(Vector2 at){
            var cam=Valley.Cam;
            if(cam==null)return 1;
            var eye=cam.transform.position;
            return Echo17View.Beside(game,new Vector3(eye.x,eye.y,-eye.z),game.Events16Player,at);
        }

        void Stillness(Vector2 me,float dt){
            bool quiet=!(listening&&ears.Speaking);
            if(probePose||game.Echo17Pace>0||(me-stillAt).sqrMagnitude>.2f*.2f||!quiet||game.Echo17Fighting||(me-figureAt).sqrMagnitude>16*16){
                still=0;stillAt=me;return;
            }
            still+=dt;
            if(still>=StillNeed&&turnClock>1)Solve("stood still");
        }

        bool Seen(Vector2 at,float radius){
            var cam=Valley.Cam;
            if(cam==null)return false;
            var world=game.TownData.World(at,1.1f);
            var p=cam.WorldToViewportPoint(world);
            return p.z>0&&p.x>.03f&&p.x<.97f&&p.y>0&&p.y<1;
        }

        void Solve(string how){
            Debug.Log("AMHERST echo17: solved, "+how);
            var events=Events16Host.Live;
            rewardCash=events!=null?events.Events16Tip(30):30;
            if(events!=null){events.Events16Pay(game,rewardCash,"echo");events.Events16AddRep(8);}
            Ended=how;
            asking=false;
            Meet();
            stage=Echo17Stage.Gone;goneClock=how=="photographed"?2.1f:0;keepAt=figureAt;
            lineLeft=0;
            if(voice!=null)voice.Stop();
            DropSound();Release();ears.Clear();
        }

        void Drop_(){
            figureRoot.gameObject.SetActive(false);
            stage=Echo17Stage.Keepsake;keepClock=0;
            MakeKeepsake();
            card1="+ $"+rewardCash+"     Reputation + 8";card2="Something small lies where it stood.";cardLeft=6;
        }

        void Laugh(string why){
            var raw=Echo17Sound.Laugh(game.Echo17Traveler==1);
            Debug.Log("AMHERST echo17: "+why);
            var at=stage==Echo17Stage.Calling?spot:figureAt;
            Play(Echo17Sound.Voice(raw,Echo17Sound.Rate,.94f),at,false);
            End(why);
        }

        void Speak(){
            if(voice==null||game==null)return;
            var at=stage==Echo17Stage.Calling?spot:figureAt;
            float pitch=UnityEngine.Random.Range(.92f,.97f);
            float[] sound=null;
            bool theirs=Listens&&ears.Count>0;
            if(theirs){
                // The newest thing first once it faces you; before that they take turns.
                int i=stage==Echo17Stage.Facing?ears.Count-1:utter%ears.Count;
                sound=Echo17Sound.Voice(ears.Piece(i),ears.Rate,pitch);
                who="Your voice";line="from between the trees";
                if(stage==Echo17Stage.Facing)line="your own words";
            }else{
                int kinds=1+(horns.Count>=2?1:0)+(steps.Count>=4?1:0);
                int kind=utter%kinds;
                var raw=kind==0?Echo17Sound.Whistle():kind==1&&horns.Count>=2?Echo17Sound.Horn(horns):Echo17Sound.Steps(steps);
                sound=Echo17Sound.Voice(raw,Echo17Sound.Rate,pitch);
                who="Your voice";line="“"+game.Echo17LastSaid+"”";
            }
            utter++;lineLeft=3.6f;
            Play(sound,at,theirs);
#if AMHERST_TESTS
            // The caption outlasts the clip. Keep only the count for this line.
            LineSamples=voice.isPlaying?clip.samples:0;
#endif
        }

        bool copy;      // what is playing was made from the player's own sound
        internal bool CopyPlaying=>copy&&voice!=null&&voice.isPlaying;
        void Play(float[] sound,Vector2 at,bool theirs){
            MakeRoot();
            DropSound();
            LastSound=sound;copy=theirs;
            clip=AudioClip.Create("Echo17",sound.Length,1,Echo17Sound.Rate,false);
            clip.SetData(sound,0);
            voice.transform.position=game.TownData.World(at,1.6f*game.PlayerSize);
            voice.clip=clip;
            voice.mute=Valley.Muted;
            voice.Play();
            if(theirs&&FigureShown)game.Face127Echo(voice,sound);
            spoke++;
        }
        void DropSound(){
            copy=false;
            if(voice!=null){voice.Stop();voice.clip=null;}
            if(clip!=null){clip.SetData(new float[clip.samples],0);Destroy(clip);clip=null;}
            if(LastSound!=null){Array.Clear(LastSound,0,LastSound.Length);LastSound=null;}
        }

        // Let go of everything. The laugh that is playing is allowed to finish; nothing else stays.
        internal void End(string why){
            Stop_();
            if(stage==Echo17Stage.Off)return;
            stage=Echo17Stage.Off;asking=false;Ended=why;lineLeft=0;
            if(why!="done")cardLeft=0;
            Release();ears.Clear();
            bool laughing=why=="attacked"||why=="drove off"||why=="ran away";
            if(!laughing)DropSound();
            if(figureRoot!=null)figureRoot.gameObject.SetActive(false);
            if(keepsake!=null)keepsake.SetActive(false);
            if(game!=null)game.Echo17FigureDrop();
        }

        // Only with the player's yes, only while it is night or fog at a quiet spot or the Echo is about.
        void Listen(){
            bool about=stage==Echo17Stage.Calling||stage==Echo17Stage.Waiting||stage==Echo17Stage.Facing;
            // On a night it will not come there is nothing to listen for.
            bool near=stage==Echo17Stage.Off&&atSpot&&saved.spent<0&&rolled&&willCome;
            bool want=Listens&&mic!=null&&!quitting&&(about||near)&&!game.Echo17Window&&!game.Events16Clean&&(Application.isFocused||probe);
            if(stage==Echo17Stage.Off&&!near&&Valley.Page==0){
                if(ears.Count>0)ears.Clear();
                if(copy||clip!=null&&(voice==null||!voice.isPlaying))DropSound();
            }
            if(!want){Release();return;}
            if(!overlay)BuildOverlay();
            if(!OverlayReady){Release();return;}
            // No open microphone without its sign: if that has not been drawn, close it.
            if(listening&&!SignShown&&Time.frameCount>openFrame+2){Lost();return;}
            if(!listening){
                if(micRetry>0||micFailed||micTries>=Tries)return;
                bool opened=false;
                try{opened=mic.Start();}catch(Exception e){micFailed=true;Debug.LogWarning("AMHERST echo17: no microphone ("+e.GetType().Name+")");}
                if(!opened){Strike();return;}
                listening=true;openFrame=Time.frameCount;silentFor=0;
                if(ears.Rate!=mic.Rate)ears.Reset(mic.Rate);
            }
            try{
                bool heard=false;
                for(int i=0;i<60;i++){
                    int n=mic.Read(chunk);
                    if(n<0){Debug.LogWarning("AMHERST echo17: microphone lost");Lost();Strike();break;}
                    if(n==0)break;
                    heard=true;
                    // Not while its own voice is out, or it would learn from itself.
                    if(voice==null||!voice.isPlaying)ears.Feed(chunk,n);
                }
                // A device that records and delivers nothing is gone too. A long frame counts as a short one.
                silentFor=heard?0:silentFor+Mathf.Min(.25f,Time.unscaledDeltaTime);
                if(listening&&silentFor>=Stalled){Debug.LogWarning("AMHERST echo17: microphone stands still");Lost();Strike();}
            }catch(Exception e){
                micFailed=true;Lost();
                Debug.LogWarning("AMHERST echo17: microphone lost ("+e.GetType().Name+")");
            }
            Array.Clear(chunk,0,chunk.Length);
        }

        // Let it go, forget all it heard, and try again in a while.
        void Lost(){
            Release();ears.Clear();if(copy)DropSound();micRetry=10;
        }
        // Looking for a device and starting it can stall the game: three failures, then not again until the
        // next start of the game, or until the player switches it on under the pause card.
        const int Tries=3;
        int hopFrames;
        float hopWait;
        const float Stalled=3;
        int micTries;
        float silentFor;
        void Strike(){micTries++;micRetry=micTries>1?60:10;}

        // What there is to imitate without a microphone: the horn's rhythm and the footsteps.
        void Record(){
            if(Valley.Paused)return;
            if(!game.Events16Walking&&game.Echo17Tap(Cmd.Interact)){
                if(horns.Count>0&&Time.unscaledTime-hornClock>3)horns.Clear();
                hornClock=Time.unscaledTime;
                if(horns.Count>=8)horns.RemoveAt(0);
                horns.Add(hornClock);
            }
            if(Valley.FootfallCount!=foot){
                foot=Valley.FootfallCount;
                if(steps.Count>=6)steps.RemoveAt(0);
                steps.Add(Time.time);
            }
        }

        // A key or a wheel choice answers only if it was made anew while the card could be read: something
        // held since before, and let go now, says nothing. Both at once is "Not now".
        bool free1,free2;
        void Answer(){
            if(!asking||askSeen<Read||!OverlayReady||game.Echo17Covered||game.Echo17OtherQuestion)return;
            bool one=game.Echo17Tap(Cmd.Answer1),two=game.Echo17Tap(Cmd.Answer2);
            if(probe&&(one||two))Debug.Log("AMHERST echo17 probe: keys "+one+" "+two+", anew "+free1+" "+free2+", card seen "+askSeen.ToString("0.00")+" s, frame "+Time.frameCount);
            if(two&&(free2||one&&free1)){Echo17Listen(false);return;}
            if(one&&!two&&free1){Echo17Listen(true);return;}
            var aim=Pad16.Host!=null?Pad16.Host.Pad16WheelAim():Cmd.None;
            free1|=!one&&!game.Echo17Held(Cmd.Answer1)&&aim!=Cmd.Answer1;
            free2|=!two&&!game.Echo17Held(Cmd.Answer2)&&aim!=Cmd.Answer2;
        }

        void Late(){
            // Only a postcard is a picture of it; a window that hides the screen is not.
            bool clean=game.Echo17Photo;
            if(clean&&!wasClean&&(stage==Echo17Stage.Waiting||stage==Echo17Stage.Facing)
                &&(game.Events16Player-figureAt).sqrMagnitude<Shot*Shot&&Seen(figureAt,1)&&Open(game.Events16Player,figureAt)){
                wasClean=true;
                Solve("photographed");
                return;      // it is still standing there for this picture
            }
            wasClean=clean;
            if(!FigureShown)return;
            if(game.Echo17Stale)game.Echo17Figure(figureRoot);
            float dt=Valley.Paused?0:Valley.Dt;
            var data=game.TownData;
            var at=data.World(figureAt,game.Echo17Lift(figureAt)+.009f);
            figureRoot.SetPositionAndRotation(at,Quaternion.Euler(0,(stage==Echo17Stage.Waiting?backFace:figureFace)*Mathf.Rad2Deg,0));
            idle+=dt;
            stride=Mathf.Repeat(stride+moveSpeed*dt/(1.5f*game.PlayerSize),1);
            float walking=Mathf.Clamp01(moveSpeed/1.1f),running=Mathf.Clamp01((moveSpeed-2.2f)/1.2f);
            game.Echo17Pose(idle,stride,walking,running);
            Glow(at);
        }

        void MakeKeepsake(){
            if(keepsake==null){
                keepsake=new GameObject("Echo17 cassette");
                keepsake.transform.SetParent(root,false);
                Box(new Vector3(0,.018f,0),new Vector3(.2f,.036f,.128f),Paint(new Color(.07f,.065f,.06f),false));
                Box(new Vector3(0,.038f,.012f),new Vector3(.15f,.004f,.062f),Paint(new Color(1,.745f,.234f),true));
                var reel=Paint(new Color(1,.956f,.838f),false);
                Box(new Vector3(-.038f,.042f,.012f),new Vector3(.028f,.004f,.028f),reel);
                Box(new Vector3(.038f,.042f,.012f),new Vector3(.028f,.004f,.028f),reel);
            }
            keepsake.transform.SetPositionAndRotation(game.TownData.World(keepAt,game.Echo17Lift(keepAt)+.02f),Quaternion.Euler(0,27,0));
            keepsake.SetActive(true);
        }
        Material Paint(Color color,bool glows){
            var m=Valley.NewMaterial(glows?"LitEmissive":"Lit");
            if(m!=null){m.SetColor("_BaseColor",color);if(glows)LitGlow.Set(m,color*260);inks.Add(m);}
            return m;
        }
        void Box(Vector3 at,Vector3 size,Material material){
            var box=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(box.GetComponent<Collider>());
            box.transform.SetParent(keepsake.transform,false);
            box.transform.localPosition=at;box.transform.localScale=size;
            if(material!=null)box.GetComponent<MeshRenderer>().sharedMaterial=material;
        }

        string HintText()=>Pad16.Text(Pad16Hints.Either("Take its picture ({Postcard}), or stand still and say nothing.",
            "Take its picture ({Wheel} wheel: Postcard), or stand still and say nothing."));

        // Where the caption's top edge goes: under the mission card's line at the top, or at the bottom when
        // up there it would lie over the figure (uphill from the player, or close before their own eyes).
        bool captionDown;
        float Caption(float x,float high,float H,float scale){
            if(asking)return 260;
            float top=62,bottom=H-150;
            var cam=Valley.Cam;
            if(FigureShown&&cam!=null){
                var feet=cam.WorldToScreenPoint(figureRoot.position);
                var head=cam.WorldToScreenPoint(figureRoot.position+Vector3.up*(1.85f*game.PlayerSize));
                float side=feet.x/scale;
                bool Over(float y)=>feet.z>0&&side>x-20&&side<x+600&&H-head.y/scale<y+high+8&&H-feet.y/scale>y-8;
                if(Over(captionDown?bottom:top)&&!Over(captionDown?top:bottom))captionDown=!captionDown;
            }else captionDown=false;
            return captionDown?bottom:top;
        }

        // One retained overlay on the menu panel. Only the consent card receives pointer events.
        UIT.UIDocument overlay;
        UIT.VisualElement sign,caption,card,question;
        UIT.Label speaker,words,tip,first,second,padHelp,yes,no;
        static void Show(UIT.VisualElement item,bool show){
            item.style.display=show?UIT.DisplayStyle.Flex:UIT.DisplayStyle.None;
        }
        void BuildOverlay(){
            var panel=Resources.Load<UIT.PanelSettings>("AmherstPanel");
            var layout=Resources.Load<UIT.VisualTreeAsset>("Echo17Overlay");
            if(!panel||!panel.themeStyleSheet||!layout||!normal||!bold)throw new InvalidOperationException("Missing Echo overlay, panel or fonts");
            var go=new GameObject("Echo overlay");
            go.SetActive(false);
            go.transform.SetParent(transform,false);
            overlay=go.AddComponent<UIT.UIDocument>();
            overlay.panelSettings=panel;
            overlay.visualTreeAsset=layout;
            go.SetActive(true);
            var view=overlay.rootVisualElement;
            view.pickingMode=UIT.PickingMode.Ignore;
            sign=view.Q("echo-sign");
            caption=view.Q("echo-caption");
            speaker=view.Q<UIT.Label>("echo-speaker");
            words=view.Q<UIT.Label>("echo-words");
            tip=view.Q<UIT.Label>("echo-tip");
            card=view.Q("echo-card");
            first=view.Q<UIT.Label>("echo-first");
            second=view.Q<UIT.Label>("echo-second");
            question=view.Q("echo-question");
            padHelp=view.Q<UIT.Label>("echo-pad");
            yes=view.Q<UIT.Label>("echo-yes");
            no=view.Q<UIT.Label>("echo-no");
            question.RegisterCallback<UIT.PointerDownEvent>(e=>{
                if(!e.isPrimary||e.button!=0)return;
                Clicked(EventType.MouseDown,e.button,e.position);
                if(press!=0)UIT.PointerCaptureHelper.CapturePointer(question,e.pointerId);
            });
            question.RegisterCallback<UIT.PointerMoveEvent>(e=>{
                if(e.isPrimary&&press!=0)Clicked(EventType.MouseDrag,0,e.position);
            });
            question.RegisterCallback<UIT.PointerUpEvent>(e=>{
                if(!e.isPrimary||e.button!=0)return;
                try{Clicked(EventType.MouseUp,e.button,e.position);}
                catch(Exception error){Fail(error);}
                finally{UIT.PointerCaptureHelper.ReleasePointer(question,e.pointerId);}
            });
            question.RegisterCallback<UIT.PointerCaptureOutEvent>(e=>press=0);
            question.RegisterCallback<UIT.PointerCancelEvent>(e=>press=0);
            HideOverlay();
        }
        void HideOverlay(){
            press=0;askFrame=-10;
            if(question==null)return;
            Show(sign,false);Show(caption,false);Show(card,false);Show(question,false);
        }
        bool OverlayReady=>overlay&&overlay.isActiveAndEnabled&&overlay.rootVisualElement?.panel!=null
            &&sign?.panel!=null&&overlay.rootVisualElement.resolvedStyle.width>0&&overlay.rootVisualElement.resolvedStyle.height>0;
        void Draw(){
            if(probeBreakDraw)throw new InvalidOperationException("probe: the screen text fails");
            if(game.Events16Clean||game.Echo17Window){Release();HideOverlay();return;}
            if(!listening&&stage==Echo17Stage.Off&&cardLeft<=0){HideOverlay();return;}
            if(!overlay)BuildOverlay();
            if(!OverlayReady){Release();HideOverlay();return;}
            var bounds=overlay.rootVisualElement.resolvedStyle;
            float W=bounds.width,H=bounds.height,x=W*.5f-290,scale=Screen.width/W;
            Show(sign,listening);
            if(listening){
                // The centered notice extends up to 323 units on either side.
                sign.style.left=W*.5f+335;
                if(sign.resolvedStyle.display==UIT.DisplayStyle.Flex&&sign.visible&&sign.worldBound.width>0&&sign.worldBound.height>0)
                    signFrame=Time.frameCount;
            }
            bool said=lineLeft>0,hint=stage==Echo17Stage.Facing;
            Show(caption,said||hint);
            if(said||hint){
                float high=!said?30:hint?100:72;
                caption.style.left=x;caption.style.top=Caption(x,high,H,scale);
                caption.style.height=high;
                Show(speaker,said);Show(words,said);Show(tip,hint);
                if(said){speaker.text=who;words.text=line;}
                if(hint){tip.style.top=said?70:2;tip.text=HintText();}
            }
            Show(card,cardLeft>0);
            if(cardLeft>0){card.style.left=W*.5f-230;first.text=card1;second.text=card2;}
            bool show=asking&&!game.Echo17Covered&&!game.Echo17OtherQuestion;
            Show(question,show);
            if(!show){press=0;askFrame=-10;return;}
            question.style.left=x;
            Show(padHelp,Pad16.UsingPad);
            if(Pad16.UsingPad)padHelp.text=Pad16.Text("{Wheel} + {Look}: Answer 1 or 2");
            yes.text=Pad16.Text(Pad16Hints.Either("{Answer1}   Yes","1. Yes"));
            no.text=Pad16.Text(Pad16Hints.Either("{Answer2}   Not now","2. Not now"));
            YesBox=yes.worldBound;NoBox=no.worldBound;
            if(!(YesBox.width>0&&NoBox.width>0&&YesBox.height>0&&NoBox.height>0))return;
            boxScale=scale;askFrame=Time.frameCount;
        }

        // A click: the left button, down and up in the same box, hardly moved, on a card that has been up for
        // a while before the press. The other buttons and a drag turn the view; they answer nothing.
        int press;
        float boxScale=1;
        Vector2 pressAt;
        internal bool Clicked(EventType type,int button,Vector2 at){
            if(!asking||fault||game==null||!OverlayReady||game.Echo17Covered||game.Echo17OtherQuestion||askFrame<Time.frameCount-1){
                press=0;return false;
            }
            int box=YesBox.Contains(at)?1:NoBox.Contains(at)?2:0;
            bool moved=(at-pressAt).magnitude*boxScale>=14;
            if(type==EventType.MouseDown){if(button==0){press=askSeen>=Read?box:0;pressAt=at;}}
            else if(type==EventType.MouseDrag){if(moved)press=0;}
            else if(type==EventType.MouseUp&&button==0){
                int was=press;press=0;
                if(was>0&&was==box&&!moved){Echo17Listen(was==1);return true;}
            }
            return false;
        }

        // ---- probe only ----
        internal Rect YesBox,NoBox;
        internal float MoveSpeed=>moveSpeed;
        internal Vector2 Normal=>mirrorNormal;
        internal bool AroundReady=>aroundReady;
        internal float BoxScale=>boxScale;
        internal string Card=>"asking "+asking+", seen "+askSeen.ToString("0.00")+" s, covered "+game.Echo17Covered+", stage "+stage;
        // What stands round a place, gathered at once.
        internal void ProbeGather(Vector2 at,float radius){
            Stop_();
            foreach(var step in game.Echo17Gather(at,radius,around)){}
            aroundReady=true;
        }
        // The figure put down somewhere else.
        internal Vector2? probeTrunk;
        internal float probeRadius=.1f;
        internal void ProbeAt(Vector2 at){
            figureAt=figureAnchor=at;ProbeGather(at,24);
            if(probeTrunk!=null)ProbeTrunk(probeTrunk.Value,probeRadius);
            ProbeRebase();      // or it mirrors the jump that brought the player here
        }
        internal void ProbeRebase(){Rebase(game.Events16Player);turnClock=Mathf.Max(turnClock,Lag+1);}
        internal void ProbeTrunk(Vector2 at,float radius)=>around.Add(new Echo17Block{round=true,c=at,hx=radius,y0=-1000,y1=1000});
        internal void ProbeNoTrunk()=>around.RemoveAt(around.Count-1);
        // What calls of the search leave for the garbage collector, by the meter handed in.
        internal long ProbeGarbage(Func<long> meter,int calls,out int done){
            measuring=true;
            // Once through first, so that the lists have their size.
            Start_(Job.Next,Seek(game.Events16Player,WorldData.Direction(game.Events16Heading),true));
            for(int i=0;i<4000&&work!=null;i++)Work();
            Start_(Job.Next,Seek(game.Events16Player,WorldData.Direction(game.Events16Heading),true));
            Work();
            long before=meter();
            for(done=0;done<calls&&work!=null;done++)Work();
            long left=meter()-before;
            measuring=false;Stop_();
            return left;
        }

        // Probe only: a save as it might be found on disk, the wait between two tries skipped, and life after a fault.
        internal void Echo17Load(string json){Forget();JsonUtility.FromJsonOverwrite(json,saved);}
        internal void ProbeSoon()=>micRetry=0;
        internal void ProbeRevive(){probeBreakSave=probeBreakDraw=false;fault=false;}

        // Probe only: a fresh night and a player who has never met it.
        internal void Forget(){
            End("probe");
            saved=new Saved();rolled=false;phaseSeen=-1;waitLeft=-1;micRetry=0;micFailed=false;micTries=0;
            Release();ears.Clear();DropSound();
        }
        // Probe only: the same player, another night on which it comes.
        internal void Again(){
            End("probe");
            saved.spent=-1;rolled=willCome=true;waitLeft=-1;
        }
    }
}
