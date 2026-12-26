using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Object=UnityEngine.Object;

// The Echo: one rare encounter. At night or in fog, at a wooded or lonely spot, the player
// hears their own voice from between the trees and finds a figure that looks like them.
// Part of the street encounters (Events16): they pay and keep the reputation, and like them it
// runs for the player or the session host only. Off with -noecho17 (or -noevents). Probe: -echo17Probe.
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
                        into.Add(new Echo17Block{round=s.circle,c=s.c,axis=s.axis,hx=s.circle?s.r+(tree?.1f:.03f):s.hx,hz=s.hz,y0=s.y0,y1=s.y1});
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
        internal bool Echo17Busy=>Events16MissionBusy||Side15Host.Events16SideBusy||StreetStars>0||aboard14||TriumphRiding;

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

        internal bool Echo17Ground(Vector2 at){
            if(!Events16Resident(at)||!Events16Clear(at))return false;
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
                echo17Rig=new CastRig(traveler,root,travelers[traveler]);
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
        internal void Echo17Pose(float idle,float stride,float walking,float running){
            if(echo17Rig==null||echo17Rig.body==null)return;
            echo17Rig.idle.Apply(echo17Rig.joints,idle/echo17Rig.idle.duration);
            if(walking>0)echo17Rig.walk.Apply(echo17Rig.joints,stride,walking);
            if(running>0)echo17Rig.run.Apply(echo17Rig.joints,stride,running);
        }
        internal void Echo17FigureDrop(){
            if(echo17Rig!=null&&echo17Rig.body!=null)Object.Destroy(echo17Rig.body.gameObject);
            echo17Rig=null;echo17RigPerson=-1;
        }

        // The row above the pause card (under it is the pad's CONTROLS button).
        partial void ErrandsPause(Rect panel){
            var host=Echo17Host.Live;
            if(host==null)return;
            var row=new Rect(panel.x,panel.y-48,panel.width,40);
            Fill(row.x,row.y,row.width,row.height,Ink);
            Text("Echo listens",row.x+42,row.y,190,40,19,Milk,bold);
            Text("Your microphone, only for the Echo. Nothing is saved or sent.",row.x+222,row.y,400,40,14,Muted);
            if(Button(host.Echo17Listens?"ON":"OFF",new Rect(row.x+row.width-150,row.y+5,106,30),host.Echo17Listens))
                host.Echo17Listen(!host.Echo17Listens);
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
                    if(tree.model13!=0){
                        int k=Index13(tree.model13);
                        var model=flora[k];
                        bool crowned=IsTree13(k);
                        var pose=crowned?TreePose13(k,tree.species,m):ShrubPose13(k,tree.species>=18?3+tree.species-18:tree.species%3,m);
                        float breadth=Mathf.Sqrt(pose.m00*pose.m00+pose.m20*pose.m20),tall=Mathf.Sqrt(pose.m01*pose.m01+pose.m11*pose.m11+pose.m21*pose.m21);
                        high=model.height*tall;
                        wide=(model.width>0?model.width:model.height*.6f)*breadth*.4f;
                        if(crowned){
                            // A tall broadleaf tree has its leaves over the line of sight.
                            if(model.conifer){from=.5f;wide*=.7f;}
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
        internal bool round;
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
            return new Vector3(back.x,Mathf.Max(game.Echo17Ground0(player)+1.85f,game.Echo17Ground0(back)+1.53f),back.y);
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
                float height=feet+High[h];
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

        [Serializable] sealed class Saved{public bool asked,listens,met;public int kept;public float spent=-1;}
        Saved saved=new Saved();

        internal bool probe;
        internal IEcho17Mic mic;                  // null: there is none
        internal bool probeHold;                  // the probe holds the encounter back while it sets the stage
        internal bool probeDark;                  // the probe takes one picture without the lamps
        internal bool probePose;                  // the probe takes its pictures: that is not standing still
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
        GUIStyle style;
        Font normal,bold;
        // The search for a place, a few microseconds a frame, and what stands round the figure.
        const float Slice=.15f,Enough=.75f;
        enum Job{None,First,Next,Around}
        Job job;
        IEnumerator<bool> work,aside;
        bool jobDone,jobFound;
        Vector2 jobSpot;
        float jobShare,jobHalf;
        readonly List<Echo17Block> wide=new List<Echo17Block>(4096),around=new List<Echo17Block>(512),local=new List<Echo17Block>(512);
        readonly List<(float score,Vector2 at)> spots=new List<(float,Vector2)>(128);
        bool aroundReady;
        Light keyLight,rimLight;
        internal double WorstSlice,SliceTotal;
        internal int Slices,Refused,AsideSteps,Over,OverWithGc;
        internal string Chosen="",WorstAt="";
        string phase="";

        static readonly Color Ink=new Color(.045f,.092f,.136f,.95f),Milk=new Color(1,.956f,.838f),Gold=new Color(1,.745f,.234f),
            Mint=new Color(.34f,.906f,.814f),Muted=new Color(.68f,.765f,.77f),Glass=new Color(.025f,.055f,.082f,.82f);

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
        internal int Kept=>saved.kept;
        internal float Spent=>saved.spent;
        internal string Line=>lineLeft>0?line:"";
        internal string Hint=>stage==Echo17Stage.Facing?HintText():"";
        internal AudioSource Voice=>voice;
        internal float[] LastSound;
        internal Transform FigureRoot=>figureRoot;
        internal float Lamps=>keyLight!=null&&keyLight.enabled?keyLight.intensity:0;
        internal bool FigureShown=>figureRoot!=null&&figureRoot.gameObject.activeSelf;
        internal bool Echo17Listens=>saved.listens;
        internal string Ended="";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(live!=null||Valley.Headless)return;
            bool probe=Valley.Has("-echo17Probe");
            if(!probe&&(Valley.Testing||Valley.Off("echo17")||Valley.Off("events")))return;
            var go=new GameObject("The Echo");
            DontDestroyOnLoad(go);
            live=go.AddComponent<Echo17Host>();
            live.probe=probe;
        }

        void Awake(){
            normal=Resources.Load<Font>("barlow600");
            bold=Resources.Load<Font>("barlow800");
            if(!Valley.Testing){
                mic=new Echo17RealMic();      // a test never gets a real one
                if(PlayerPrefs.HasKey(SaveKey))try{JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(SaveKey),saved);}catch(Exception){}
            }
            ears=new Echo17Ears(Echo17Sound.Rate);
        }

        void Save(){
            if(Valley.Testing)return;
            PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(saved));      // flags and numbers only
            PlayerPrefs.Save();
        }

        // The setting and the answer to the question.
        internal void Echo17Listen(bool on){
            saved.asked=true;saved.listens=on;asking=false;micFailed=false;micRetry=0;
            if(!on){Release();ears.Clear();DropSound();}
            Save();
        }

        void Release(){
            if(listening&&mic!=null)mic.Stop();
            listening=false;
        }

        void Update(){
            if(fault)return;
            try{Tick();}catch(Exception e){Fail(e);}
        }
        void LateUpdate(){
            if(fault||game==null)return;
            try{Late();}catch(Exception e){Fail(e);}
        }
        void OnApplicationFocus(bool focus){if(!focus&&!probe)Release();}
        void OnApplicationPause(bool pause){if(pause)Release();}
        void OnApplicationQuit(){quitting=true;Release();ears?.Clear();}
        void OnDestroy(){
            Release();ears?.Clear();End("unload");
            if(root!=null)Destroy(root.gameObject);
            foreach(var m in inks)if(m)Destroy(m);
            if(live==this)live=null;
        }
        void Fail(Exception e){
            fault=true;
            Valley.Disable("echo17",e.GetType().Name+": "+e.Message);
            Debug.LogException(e);
            try{End("fault");Release();}catch(Exception){}
            if(probe){Debug.Log("PROBE FAIL echo17 boot "+e.Message);Application.Quit();}
        }

        static bool NightOrFog=>Valley.Hour>=22||Valley.Hour<5||Valley.Weather==3;

        void Tick(){
            var now=Homecoming.Game;
            if(now==null||!now.Events16Alive){
                if(game!=null){End("left");Release();ears.Clear();game=null;}
                return;
            }
            if(game!=now){End("left");game=now;Warm();}
            var events=Events16Host.Live;
            if(events==null||game.Events16Guest){End("guest");Release();ears.Clear();return;}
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
            if(!open)return;
            Answer();
            if(stage!=Echo17Stage.Gone&&stage!=Echo17Stage.Keepsake&&game.Echo17Busy){End("busy");return;}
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
            for(int pass=0;pass<2;pass++){
                spots.Clear();
                for(int ring=0;ring<4;ring++)for(int i=0;i<24;i++){
                    float a=turn+(i+pass*.5f)*Mathf.PI/12,far=27+ring*5+pass*2.5f;
                    var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    var p=from+dir*far;
                    yield return true;
                    phase="ground";
                    if(!game.Echo17Ground(p))continue;
                    float score=Vector2.Dot(dir,lean)*2+Wooded(p)*(seen?2:4)+(Open(from,p)?1:0)+UnityEngine.Random.value;
                    spots.Add((score,p));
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
                if(pass==0)foreach(var step in game.Echo17Gather(from,62,wide))yield return step;
                for(int c=0;c<spots.Count;c++){
                    var p=spots[c].at;
                    phase="near";
                    Near16(p,wide,local);
                    yield return true;
                    var back=(from-p).normalized;
                    // Straight from where the player comes first: that must be open.
                    float sum=0,least=1;
                    for(int d=6;d<=12&&least>=.5f;d+=3){
                        float share=View(p,back,0,d);
                        sum+=share;least=Mathf.Min(least,share);
                        yield return true;
                    }
                    float mean=sum/3;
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
                        if(game.Events16Clear(q)&&Echo17View.Share(game,Echo17View.Eye(game,p+back*9,p),q,local)>=Enough)room++;
                        yield return true;
                    }
                    float half=open/10f,total=mean*3+half*2+room*.4f;
                    if(total>best){best=total;jobSpot=p;jobFound=true;jobShare=mean;jobHalf=half;}
                    if(mean>=.9f&&least>=Enough&&half>=.6f&&room>=1){
                        jobSpot=p;jobShare=mean;jobHalf=half;
                        yield break;
                    }
                }
            }
        }
        float View(Vector2 at,Vector2 back,float degrees,float far){
            phase="view";
            float a=degrees*Mathf.Deg2Rad,c=Mathf.Cos(a),n=Mathf.Sin(a);
            var player=at+new Vector2(back.x*c-back.y*n,back.x*n+back.y*c)*far;
            return Echo17View.Share(game,Echo17View.Eye(game,player,at),at,local);
        }
        // What stands within 17 m of a point.
        static void Near16(Vector2 at,List<Echo17Block> from,List<Echo17Block> into){
            into.Clear();
            for(int i=0;i<from.Count;i++)if((from[i].c-at).sqrMagnitude<17*17)into.Add(from[i]);
        }
        // How much of the ground round a point is forest, 0 to 1.
        float Wooded(Vector2 at){
            int n=game.Echo17Trees(at)?1:0;
            for(int k=0;k<8;k++)if(game.Echo17Trees(at+WorldData.Direction(k*Mathf.PI/4)*6))n++;
            return n/9f;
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
        }
        void Cost(double ms,string at){
            if(ms>WorstSlice){WorstSlice=ms;WorstAt=at;}
            SliceTotal+=ms;Slices++;
        }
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
            figureAt=kept;AsideSteps=0;
            spots.Clear();spots.Add((0,at));spots.Add((1,at));
            spots.Sort((a,b)=>b.score.CompareTo(a.score));
            spots.Clear();local.Clear();
        }
        // A slice of the work in hand.
        void Work(){
            if(work==null)return;
            var watch=System.Diagnostics.Stopwatch.StartNew();
            var doing=job;int collected=GC.CollectionCount(0);string slowest="";double slow=0,then=0;
            do{
                phase="gather";
                bool more=work.MoveNext();
                double now=watch.Elapsed.TotalMilliseconds;
                if(now-then>slow){slow=now-then;slowest=phase;}
                then=now;
                if(more)continue;
                work.Dispose();work=null;jobDone=true;
                if(job==Job.Around){aroundReady=true;job=Job.None;}
                break;
            }while(watch.Elapsed.TotalMilliseconds<Slice);
            double ms=watch.Elapsed.TotalMilliseconds;
            bool gc=GC.CollectionCount(0)!=collected;
            if(ms>.5){Over++;if(gc)OverWithGc++;if(probe)Debug.Log("AMHERST echo17: slow slice "+ms.ToString("0.000")+" ms, "+doing+" "+slowest+(gc?", gc":""));}
            Cost(ms,doing+" "+slowest+" "+slow.ToString("0.000")+(gc?" with a garbage collection":""));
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
            saved.spent=Mathf.Repeat(Valley.Hour-5,24);
            saved.met=true;Save();
            stage=Echo17Stage.Calling;hops=0;utter=0;sayClock=.3f;clock=0;still=0;keepTaken=false;waitLeft=-1;Ended="";
            asking=!saved.asked;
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
            keyLight.transform.position=feet+to*1.2f+side*1f+Vector3.up*1.7f;
            rimLight.transform.position=feet-to*.8f-side*.9f+Vector3.up*1.9f;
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
                    // Look for the next place while the player is still on the way.
                    if(job!=Job.Next&&off<22){
                        var stand=spot+(me-spot).normalized*11;
                        Start_(Job.Next,Seek(stand,(spot-stand).normalized,hops+1>=2));
                    }
                    if(job!=Job.Next)break;
                    Work();
                    if(!jobDone||off>=Near)break;
                    float to=Vector2.Distance(me,jobSpot);
                    if(!jobFound||to<24.5f||to>45||(jobSpot-spot).sqrMagnitude<13*13){
                        // The player came another way: look again from where they are.
                        Start_(Job.Next,Seek(me,(spot-me).normalized,hops+1>=2));
                        break;
                    }
                    spot=jobSpot;hops++;sayClock=1.2f;
                    Chosen=hops>=2?"straight "+jobShare.ToString("0.00")+", half circle "+jobHalf.ToString("0.0"):"";
                    Stop_();
                    if(voice!=null)voice.Stop();
                    if(hops>=2)Show(me);
                    break;
                case Echo17Stage.Waiting:
                    Work();
                    if((me-figureAt).sqrMagnitude<Turn*Turn){
                        stage=Echo17Stage.Facing;turnClock=0;sayClock=2;still=0;stillAt=me;
                        playerAnchor=me;figureAnchor=figureAt;
                        mirrorNormal=(figureAt-me).normalized;
                        aside=Aside(me);
                        pastCount=0;
                    }
                    break;
                case Echo17Stage.Facing:
                    Work();
                    if(aside!=null){
                        var timed=System.Diagnostics.Stopwatch.StartNew();
                        if(!aside.MoveNext())aside=null;
                        Cost(timed.Elapsed.TotalMilliseconds,"aside");
                    }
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
                if(!game.Echo17Ground(q))continue;
                float value=Echo17Share(q)*3+2-Vector2.Distance(q,from)*.15f;
                if(value>score){score=value;best=q;}
            }
            if(best==from)yield break;
            AsideSteps++;
            figureAnchor=best;mirrorNormal=(best-me).normalized;
        }

        // Turn round, then do what the player did a second ago, as a mirror would.
        void Follow(Vector2 me,float dt){
            past[pastHead]=new Past{time=clock,at=me,body=game.Echo17Body};
            pastHead=(pastHead+1)%past.Length;
            pastCount=Mathf.Min(past.Length,pastCount+1);
            turnClock+=dt;
            var was=figureAt;
            float toPlayer=WorldData.Heading(me-figureAt);
            float want=turnClock<Lag+.2f?toPlayer:figureFace;
            // The step aside, while it turns round.
            if(turnClock<Lag+.2f&&(figureAt-figureAnchor).sqrMagnitude>.0001f)figureAt=Vector2.MoveTowards(figureAt,figureAnchor,2.6f*dt);
            int found=-1;
            for(int i=0;i<pastCount;i++){
                int k=(pastHead-1-i+past.Length*2)%past.Length;
                if(past[k].time<=clock-Lag){found=k;break;}
            }
            if(found>=0){
                var moved=past[found].at-playerAnchor;
                var to=figureAnchor+Reflect(moved,mirrorNormal);
                var step=Vector2.MoveTowards(figureAt,to,6*dt);
                if((step-figureAt).sqrMagnitude>1e-8f&&(step-me).sqrMagnitude>2.6f*2.6f&&game.Events16Clear(step)){
                    // Nor behind a trunk: a step that hides it is not taken.
                    var timed=System.Diagnostics.Stopwatch.StartNew();
                    float then=Echo17Viewed(step,me);
                    if(then>=Enough||then>=Echo17Viewed(figureAt,me))figureAt=step;
                    else Refused++;
                    Cost(timed.Elapsed.TotalMilliseconds,"mirror step");
                }
                want=WorldData.Heading(Reflect(WorldData.Direction(past[found].body),mirrorNormal));
            }
            figureFace=Mathf.MoveTowardsAngle(figureFace*Mathf.Rad2Deg,want*Mathf.Rad2Deg,230*dt)*Mathf.Deg2Rad;
            float speed=(figureAt-was).magnitude/dt;
            moveSpeed=Mathf.MoveTowards(moveSpeed,speed,dt*9);
        }
        static Vector2 Reflect(Vector2 v,Vector2 n)=>v-2*Vector2.Dot(v,n)*n;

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
            Debug.Log("AMHERST echo17: "+why);
            var at=stage==Echo17Stage.Calling?spot:figureAt;
            var piece=ears.Count>0?ears.Piece(ears.Count-1):null;
            var raw=Echo17Sound.Laugh(piece,ears.Rate,game.Echo17Traveler==1);
            Play(Echo17Sound.Voice(raw,piece!=null&&piece.Length>ears.Rate/4?ears.Rate:Echo17Sound.Rate,.94f),at);
            End(why);
        }

        void Speak(){
            if(voice==null||game==null)return;
            var at=stage==Echo17Stage.Calling?spot:figureAt;
            float pitch=UnityEngine.Random.Range(.92f,.97f);
            float[] sound=null;
            if(saved.listens&&ears.Count>0){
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
            Play(sound,at);
        }

        void Play(float[] sound,Vector2 at){
            MakeRoot();
            DropSound();
            LastSound=sound;
            clip=AudioClip.Create("Echo17",sound.Length,1,Echo17Sound.Rate,false);
            clip.SetData(sound,0);
            voice.transform.position=game.TownData.World(at,1.6f);
            voice.clip=clip;
            voice.mute=Valley.Muted;
            voice.Play();
            spoke++;
        }
        void DropSound(){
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
            bool want=saved.listens&&mic!=null&&!quitting&&(about||near)&&Valley.Page==0&&(Application.isFocused||probe);
            if(stage==Echo17Stage.Off&&!near&&Valley.Page==0){
                if(ears.Count>0)ears.Clear();
                if(clip!=null&&(voice==null||!voice.isPlaying))DropSound();
            }
            if(!want){Release();return;}
            if(!listening){
                if(micRetry>0||micFailed)return;
                bool opened=false;
                try{opened=mic.Start();}catch(Exception e){micFailed=true;Debug.LogWarning("AMHERST echo17: no microphone ("+e.GetType().Name+")");}
                if(!opened){micRetry=10;return;}
                listening=true;
                if(ears.Rate!=mic.Rate)ears.Reset(mic.Rate);
            }
            try{
                for(int i=0;i<60;i++){
                    int n=mic.Read(chunk);
                    if(n<=0)break;
                    // Not while its own voice is out, or it would learn from itself.
                    if(voice==null||!voice.isPlaying)ears.Feed(chunk,n);
                }
            }catch(Exception e){
                micFailed=true;Release();
                Debug.LogWarning("AMHERST echo17: microphone lost ("+e.GetType().Name+")");
            }
            Array.Clear(chunk,0,chunk.Length);
        }

        // What there is to imitate without a microphone: the horn's rhythm and the footsteps.
        void Record(){
            if(Valley.Paused)return;
            if(!game.Events16Walking&&game.Events16Tap(Key.E)){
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

        void Answer(){
            if(!asking)return;
            if(game.Events16Tap(Key.Digit1))Echo17Listen(true);
            else if(game.Events16Tap(Key.Digit2))Echo17Listen(false);
        }

        void Late(){
            bool clean=game.Events16Clean;
            if(clean&&!wasClean&&(stage==Echo17Stage.Waiting||stage==Echo17Stage.Facing)
                &&(game.Events16Player-figureAt).sqrMagnitude<Shot*Shot&&Seen(figureAt,1)&&Open(game.Events16Player,figureAt)){
                wasClean=true;
                Solve("photographed");
                return;      // it is still standing there for this picture
            }
            wasClean=clean;
            if(!FigureShown)return;
            float dt=Valley.Paused?0:Valley.Dt;
            var data=game.TownData;
            var at=data.World(figureAt,game.Echo17Lift(figureAt)+.009f);
            figureRoot.SetPositionAndRotation(at,Quaternion.Euler(0,(stage==Echo17Stage.Waiting?backFace:figureFace)*Mathf.Rad2Deg,0));
            idle+=dt;
            stride=Mathf.Repeat(stride+moveSpeed*dt/1.5f,1);
            float walking=Mathf.Clamp01(moveSpeed/1.1f),running=Mathf.Clamp01((moveSpeed-2.2f)/1.2f);
            game.Echo17Pose(idle,stride,walking,running);
            Glow(at);
        }

        void MakeKeepsake(){
            if(keepsake==null){
                keepsake=new GameObject("Echo17 cassette");
                keepsake.transform.SetParent(root,false);
                Box(new Vector3(0,.018f,0),new Vector3(.2f,.036f,.128f),Paint(new Color(.07f,.065f,.06f),false));
                Box(new Vector3(0,.038f,.012f),new Vector3(.15f,.004f,.062f),Paint(Gold,true));
                var reel=Paint(Milk,false);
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

        string HintText()=>Pad16.UsingPad?"Take its picture (LB wheel: Postcard), or stand still and say nothing."
            :"Take its picture (P), or stand still and say nothing.";

        void Fill(float x,float y,float w,float h,Color c){
            GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void Text(string s,float x,float y,float w,float h,int size,Color color,Font font,TextAnchor align=TextAnchor.MiddleLeft){
            style.font=font??normal;style.fontSize=size;style.alignment=align;style.normal.textColor=color;style.wordWrap=true;
            GUI.Label(new Rect(x,y,w,h),s,style);
        }

        // A small microphone: capsule, cradle, stem and foot.
        void MicSign(float x,float y){
            Fill(x-19,y-4,38,38,Glass);
            Fill(x-4,y+2,8,17,Gold);
            Fill(x-9,y+12,2,10,Gold);Fill(x+7,y+12,2,10,Gold);Fill(x-9,y+21,18,2,Gold);
            Fill(x-1,y+23,2,5,Gold);Fill(x-6,y+28,12,2,Gold);
        }

        void OnGUI(){
            if(fault||game==null||Event.current==null)return;
            bool click=Event.current.type==EventType.MouseDown;
            if(Event.current.type!=EventType.Repaint&&!click&&Event.current.type!=EventType.MouseUp)return;
            if(game.Events16Clean)return;
            if(!listening&&(stage==Echo17Stage.Off&&cardLeft<=0||Valley.Page!=0))return;
            style??=new GUIStyle{clipping=TextClipping.Clip,padding=new RectOffset()};
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            float W=Screen.width/scale,H=Screen.height/scale;
            GUI.depth=-50;      // over the map labels, under the pad's wheel
            var keep=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            if(listening)MicSign(W*.5f,16);
            if(Valley.Page==0){
                if(lineLeft>0||stage==Echo17Stage.Facing){
                    // At the top: lower down it lay over the figure, seen through the player's own eyes.
                    float low=asking?338:140,x=W*.5f-290;
                    bool hint=stage==Echo17Stage.Facing;
                    Fill(x,low-78,580,hint?100:72,Glass);
                    Fill(x,low-78,3,hint?100:72,Mint);
                    if(lineLeft>0){
                        Text(who,x+16,low-74,548,20,13,Mint,bold);
                        Text(line,x+16,low-52,548,40,16,Milk,normal);
                    }
                    if(hint)Text(Pad16.Text(HintText()),x+16,low-8,556,26,14,Gold,bold);
                }
                if(cardLeft>0){
                    float x=W*.5f-230,y=110;
                    Fill(x,y,460,100,Ink);
                    Fill(x,y,460,3,Gold);
                    Text("The Echo",x,y+8,460,32,24,Gold,bold,TextAnchor.MiddleCenter);
                    Text(card1,x,y+42,460,24,16,Milk,bold,TextAnchor.MiddleCenter);
                    Text(card2,x,y+68,460,22,14,Muted,normal,TextAnchor.MiddleCenter);
                }
                if(asking){
                    float x=W*.5f-290,y=92;
                    Fill(x,y,580,158,Ink);
                    Fill(x,y,580,3,Gold);
                    Text("The Echo",x+22,y+10,536,30,22,Gold,bold);
                    Text("Let the Echo use your microphone? It keeps a few seconds in memory while you play. Nothing is saved or sent.",x+22,y+42,536,48,15,Milk,normal);
                    var yes=new Rect(x+22,y+96,160,34);var no=new Rect(x+196,y+96,160,34);
                    Fill(yes.x,yes.y,yes.width,yes.height,Gold);
                    Text("1   Yes",yes.x,yes.y,yes.width,yes.height,16,Ink,bold,TextAnchor.MiddleCenter);
                    Fill(no.x,no.y,no.width,no.height,new Color(.16f,.232f,.26f));
                    Text("2   Not now",no.x,no.y,no.width,no.height,16,Milk,bold,TextAnchor.MiddleCenter);
                    if(Pad16.UsingPad)Text("LB + stick: Answer 1 or 2",x+372,y+96,190,34,13,Mint,bold);
                    Text("It can be changed under the pause card at any time.",x+22,y+134,536,18,12,Muted,normal);
                    if(click&&yes.Contains(Event.current.mousePosition)){Echo17Listen(true);Event.current.Use();}
                    else if(click&&no.Contains(Event.current.mousePosition)){Echo17Listen(false);Event.current.Use();}
                }
            }
            GUI.matrix=keep;
        }

        // Probe only: a fresh night and a player who has never met it.
        internal void Forget(){
            End("probe");
            saved=new Saved();rolled=false;phaseSeen=-1;waitLeft=-1;micRetry=0;micFailed=false;
            Release();ears.Clear();DropSound();
        }
    }
}
