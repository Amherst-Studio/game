using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Amherst
{
    // Recorded voices and short effects at a place in the world. One player for police, townspeople and everything else.
    // A pack is StreamingAssets/Sound/voices/<pack>/pack.json with its .ogg files beside it.
    // Everybody has the same packs, so a line that travels as text finds its recording by that text.
    public sealed class Voice76 : MonoBehaviour
    {
        [Serializable] public sealed class Line76
        {
            public string group;                        // "police.foot.drop"
            public int voice;                           // who speaks: one number per recorded person, across all packs
            public bool female;
            public string text;                         // for the bubble and for friends, empty for a scream
            public bool loop80,world80;
            public string file;                         // beside pack.json
            public float gain=1,near=4;                 // meters of full loudness
            [NonSerialized] public AudioClip clip;
            [NonSerialized] public string path;
            [NonSerialized] public float last=-999;
            [NonSerialized] internal Line76 reply76;
            // Non-null until Unity has finished loading this later mission take.
            [NonSerialized] internal LinkedListNode<Line76> pending76;
        }
        [Serializable] internal sealed class Pack76 { public Line76[] lines; }
        sealed class Mouth76 {
            public AudioSource source;public AudioLowPassFilter filter76;public Transform follow;public Line76 line;public int speaker,rank;public float until;
            internal bool scene128Ambience;
            internal float Scene128Gain=>line.gain*(rank<0?MixBus.AmbienceVolume*(Duck80?.58f:1):
                scene128Ambience?MixBus.AmbienceVolume:Mathf.Max(.25f,MixBus.AmbienceVolume));
        }
        static readonly Dictionary<(string,int),Line76> cast76=new Dictionary<(string,int),Line76>();
        static readonly Dictionary<string,float> heard76=new Dictionary<string,float>();
        static bool People76(Line76 l)=>l!=null&&l.voice>=200&&l.voice<340;
        internal static bool Fresh76(Line76 l)=>l!=null&&l.clip&&(!heard76.TryGetValue(l.text,out float at)||Time.unscaledTime-at>=60);
        internal static int Count76(out bool loud76){
            loud76=false;int count=0;
            if(live76)foreach(var m in live76.mouths76)if(People76(m.line)){count++;loud76|=m.rank>=2;}
            return count;
        }

        const int Mouths=24,Loads=6;
        static Voice76 live76;
        static readonly Dictionary<string,List<Line76>> groups76=new Dictionary<string,List<Line76>>();
        static readonly Dictionary<string,Line76> texts76=new Dictionary<string,Line76>();
        static uint draw76=77;
        readonly Mouth76[] mouths76=new Mouth76[Mouths];
        readonly Queue<Line76> waiting76=new Queue<Line76>();
        readonly LinkedList<Line76> later76=new LinkedList<Line76>();
        readonly List<(Line76 line,UnityWebRequest request)> loading76=new List<(Line76,UnityWebRequest)>(Loads);
        int opening76;
        bool background76;
        Line76 requested76;
        float nextLoad76;

        internal static int Lines76 {get;private set;}
        internal static int Loaded76 {get;private set;}
        internal static int Failed76 {get;private set;}
        internal static int Spoken76 {get;private set;}
        internal static string Last76 {get;private set;}="";
        internal static bool OpeningLoading76=>live76&&live76.opening76>0;
        internal static void BeginBackground76(){if(live76)live76.background76=true;}

        // A node detached from the queue is already in flight. Never request it twice.
        internal static Line76 Request76(string words,int voice){
            var line=Find76(words,voice);
            var node=line?.pending76;
            if(node!=null)live76.requested76=line;
            if(node?.List is {} queue){
                queue.Remove(node);
                queue.AddFirst(node);
            }
            return line;
        }
        internal static bool Ready76=>live76&&Loaded76+Failed76==Lines76;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot76(){
            groups76.Clear();texts76.Clear();
            cast76.Clear();heard76.Clear();
            Lines76=Loaded76=Failed76=Spoken76=0;Last76="";live76=null;
            if(Valley.Headless)return;
            var go=new GameObject("Voices");DontDestroyOnLoad(go);
            live76=go.AddComponent<Voice76>();
        }
        void Awake(){
            for(int i=0;i<Mouths;i++){
                var child=new GameObject("Voice");child.transform.SetParent(transform,false);
                var s=child.AddComponent<AudioSource>();
                s.playOnAwake=false;s.spatialBlend=1;s.dopplerLevel=.4f;s.rolloffMode=AudioRolloffMode.Logarithmic;s.priority=40;
                var filter=child.AddComponent<AudioLowPassFilter>();
                filter.cutoffFrequency=1550;filter.enabled=false;
                mouths76[i]=new Mouth76{source=s,filter76=filter};
            }
            string root=Path.Combine(Application.streamingAssetsPath,"Sound","voices");
            if(!Directory.Exists(root))return;
            Homecoming.Face127LoadSpeech();
            var folders=Directory.GetDirectories(root);
            Array.Sort(folders,StringComparer.Ordinal);
            var immediate=new Queue<Line76>();
            foreach(string folder in folders){
                string list=Path.Combine(folder,"pack.json");
                if(!File.Exists(list))continue;
                Pack76 pack;
                try{pack=JsonUtility.FromJson<Pack76>(File.ReadAllText(list));}
                catch(Exception e){Debug.LogError("AMHERST voices "+Path.GetFileName(folder)+": "+e.Message);continue;}
                if(pack?.lines==null)continue;
                Line76 phone76=null;
                foreach(var line in pack.lines){
                    if(string.IsNullOrEmpty(line.group)||string.IsNullOrEmpty(line.file))continue;
                    line.path=Path.Combine(folder,line.file);
                    if(!groups76.TryGetValue(line.group,out var all))groups76[line.group]=all=new List<Line76>();
                    all.Add(line);
                    if(!string.IsNullOrEmpty(line.text))texts76.TryAdd(line.text,line);
                    if((People76(line)||line.voice is >=1400 and <1500)&&!string.IsNullOrEmpty(line.text)){
                        if(line.group=="people.phone.calm")phone76=line;
                        if(line.group=="people.listen.calm"&&phone76?.voice==line.voice)phone76.reply76=line;
                        cast76.TryAdd((line.text,line.voice),line);
                        heard76[line.text]=-999;
                    }
                    if(!line.loop80&&line.world80&&line.voice==500)Homecoming.Register80(line.group);
                    // First31 calls Hattie (overdue), then Dob (slice). Keep shared
                    // cast, street reactions, police and sample-timed effects immediate.
                    if(line.group=="mission.hattie"||line.group=="mission.dob")waiting76.Enqueue(line);
                    else if(line.group.StartsWith("mission.",StringComparison.Ordinal)&&line.voice>=1400)
                        line.pending76=later76.AddLast(line);
                    else immediate.Enqueue(line);
                    Lines76++;
                }
            }
            foreach(var line in immediate)waiting76.Enqueue(line);
            opening76=waiting76.Count;
        }
        void OnDestroy(){
            if(live76==this)live76=null;
            foreach(var l in loading76){
                if(!l.request.isDone)l.request.Abort();
                l.request.Dispose();
            }
            loading76.Clear();
        }
#if AMHERST_TESTS
        internal static long ticks76;
        internal static int frames76;
        internal static bool Audible76(int speaker,Line76 line){
            if(live76)foreach(var m in live76.mouths76)
                if(m.speaker==speaker&&m.line==line&&m.source.isPlaying&&m.source.timeSamples>0&&m.source.volume>0)return true;
            return false;
        }
        internal static long Memory76(){
            long bytes=0;
            foreach(var group in groups76.Values)foreach(var line in group)
                if(line.clip)bytes+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(line.clip);
            return bytes;
        }
#endif
        void Update(){
#if AMHERST_TESTS
            long start76=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            if(!Ready76)Load76();
            Count76(out bool loud);
            Duck80=false;
            foreach(var m in mouths76){
                if(m.line==null)continue;
                if(m.rank>=2||People76(m.line)||m.line.voice<200){Duck80=true;break;}
            }
            bool cabin=Homecoming.Game!=null&&Homecoming.Game.ClosedCar76;
            for(int i=0;i<Mouths;i++){
                var m=mouths76[i];
                if(m.line==null)continue;
                if(Valley.Muted||!m.source.isPlaying&&!AudioListener.pause&&Time.unscaledTime>m.until){Shut76(m);continue;}
                if(m.follow)m.source.transform.position=m.follow.position;
                bool street=People76(m.line)&&m.source.spatialBlend>0;
                bool outside=m.line.voice>=500&&m.source.spatialBlend>0;
                float range=outside?(m.source.transform.position-Valley.CamPos).sqrMagnitude:0;
                bool closed=street&&cabin||outside&&(cabin||Homecoming.Rooms19Inside)&&range>64;
                bool dull=closed||range>225;
                if(dull)m.filter76.cutoffFrequency=closed?1550:Mathf.Lerp(9500,2400,Mathf.InverseLerp(225,2500,range));
                if(m.filter76.enabled!=dull)m.filter76.enabled=dull;
                m.source.volume=m.Scene128Gain*(closed?.38f:1)*(street&&loud&&m.rank==0?.28f:1);
            }
#if AMHERST_TESTS
            ticks76+=System.Diagnostics.Stopwatch.GetTimestamp()-start76;frames76++;
#endif
        }
        void Load76(){
            // After a slow frame, leave room for the scene. Still make progress
            // at low frame rates. A caller waiting for a take never waits for slack.
            if(background76&&requested76==null&&Time.unscaledDeltaTime>1f/40&&Time.unscaledTime<nextLoad76)return;
            for(int i=0;i<loading76.Count;i++){
                var (line,request)=loading76[i];
                if(!request.isDone)continue;
                if(request.result==UnityWebRequest.Result.Success){
                    if(!line.clip)line.clip=DownloadHandlerAudioClip.GetContent(request);
                    if(line.clip&&line.clip.loadState==AudioDataLoadState.Unloaded&&!line.clip.LoadAudioData())line.clip=null;
                    if(line.clip&&line.clip.loadState==AudioDataLoadState.Loading)continue;
                    if(line.clip&&line.clip.loadState==AudioDataLoadState.Failed)line.clip=null;
                }
                if(line.clip){if(line.world80)line.clip.name=line.file;Loaded76++;}
                else{Failed76++;Debug.LogError("AMHERST voice missing: "+line.group+" "+line.file);}
                if(line.pending76==null)opening76--;
                else line.pending76=null;
                request.Dispose();loading76.RemoveAt(i--);
                if(background76){
                    if(requested76==line)requested76=null;
                    nextLoad76=Time.unscaledTime+.075f;
                    break;
                }
            }
            while(loading76.Count<(background76?1:Loads)){
                Line76 line;
                if(waiting76.Count>0)line=waiting76.Dequeue();
                else{
                    if(!background76||later76.Count==0)break;
                    line=later76.First.Value;
                    later76.RemoveFirst();
                }
                var request=UnityWebRequestMultimedia.GetAudioClip(new Uri(line.path).AbsoluteUri,AudioType.OGGVORBIS);
                // Decode the short impact takes up front. Long recordings stay compressed in memory.
                ((DownloadHandlerAudioClip)request.downloadHandler).compressed=line.voice!=820&&line.voice!=821;
                request.SendWebRequest();loading76.Add((line,request));
            }
        }
        static void Shut76(Mouth76 m){m.source.Stop();m.source.clip=null;m.follow=null;m.line=null;m.speaker=0;}

        // The next line of a group in this person's voice, the one heard longest ago first. Voice -1: anybody.
        internal static Line76 Pick76(string group,int voice){
            if(!groups76.TryGetValue(group,out var all))return null;
            Line76 best=null;float oldest=float.PositiveInfinity;
            foreach(var line in all){
                if(voice>=0&&line.voice!=voice)continue;
                if(People76(line)&&!Fresh76(line))continue;
                draw76=draw76*1664525u+1013904223u;
                float age=line.last+(draw76>>16)/65536f*20;      // a little luck, so the order is never the same
                if(age<oldest){oldest=age;best=line;}
            }
            return best;
        }
        // The recording of a line that came as text, from a friend's machine or from the talk book.
        internal static Line76 Loop80(string group,int index)=>groups76.TryGetValue(group,out var bank)&&bank.Count>0?bank[index%bank.Count]:null;
        internal static bool Duck80{get;private set;}
        internal static Line76 Find76(string text)=>text!=null&&texts76.TryGetValue(text,out var line)?line:null;
        internal static Line76 Find76(string text,int voice)=>text!=null&&cast76.TryGetValue((text,voice),out var line)?line:null;

        // speaker: any number of its own per person or car, 0 for effects. A person says one thing at a time;
        // a higher rank cuts in (0 chatter, 1 warning, 2 shout, 3 pain). False: nothing is heard.
        internal static bool Play76(Line76 line,int speaker,int rank,Vector3 at,float reach=45,Transform follow=null,bool radio76=false,bool breaking=false,int face127Actor=0){
            if(!live76||line==null||!line.clip||Valley.Muted||line.world80&&Homecoming.Game&&Homecoming.Game.InterfaceMuted76)return false;
            var ear=Valley.CamPos;
            float gap=(at-ear).sqrMagnitude;
            if(gap>reach*reach)return false;
            // Scripted dialogue can repeat on a retry, even during a chase.
            bool crowd=speaker!=Homecoming.Voice133Channel&&People76(line);
            if(crowd&&Valley.Time<Homecoming.fearUntil80&&line.group?.EndsWith(".afraid",System.StringComparison.Ordinal)!=true)return false;
            if(crowd&&!Fresh76(line))return false;
            bool full=crowd&&Count76(out _)>=3;
            Mouth76 free=null;
            foreach(var m in live76.mouths76){
                if(speaker!=0&&m.line!=null&&m.speaker==speaker){
                    if(m.rank>=rank)return false;
                    free=m;break;
                }
                if(full&&!People76(m.line))continue;
                if(m.line==null){if(free==null||free.line!=null)free=m;}
                // A break gets the lowest priority source even during a pileup.
                else if((breaking||m.rank<rank||rank<0&&m.rank==rank&&(m.source.transform.position-ear).sqrMagnitude>gap)
                        &&(free==null||free.line!=null&&(m.rank<free.rank||m.rank==free.rank&&
                            (m.source.transform.position-ear).sqrMagnitude>(free.source.transform.position-ear).sqrMagnitude)))free=m;
            }
            if(free==null)return false;
            Shut76(free);
            free.line=line;free.speaker=speaker;free.rank=rank;free.follow=follow;
            free.scene128Ambience=Events16Host.Live?.Scene128Ambience(speaker)==true;
            free.until=Time.unscaledTime+.25f;
            var s=free.source;
            s.spatialBlend=radio76?0:1;
            free.filter76.enabled=crowd&&!radio76&&Homecoming.Game!=null&&Homecoming.Game.ClosedCar76;
            if(crowd)heard76[line.text]=Time.unscaledTime;
            s.transform.position=at;s.clip=line.clip;s.minDistance=line.near;s.maxDistance=reach;
            s.volume=free.Scene128Gain*(free.filter76.enabled?.38f:1);
            s.pitch=1;s.Play();
            if(line.voice<400&&speaker!=0&&speaker is not (>=2100 and <3000)&&(!radio76||follow||speaker==1))
                Homecoming.Game?.Face127Say(face127Actor!=0?face127Actor:speaker,follow,at,line.text,line.group,s,take:line);
            line.last=Time.unscaledTime;
            Spoken76++;Last76=line.group;
            return true;
        }
        internal static bool Say76(string group,int voice,int speaker,int rank,Vector3 at,float reach=45,Transform follow=null)=>
            Play76(Pick76(group,voice),speaker,rank,at,reach,follow);
        internal static AudioSource Source76(int speaker,Line76 line,out AudioLowPassFilter filter){
            if(live76)foreach(var m in live76.mouths76)if(m.speaker==speaker&&m.line==line){
                filter=m.filter76;return m.source;
            }
            filter=null;return null;
        }
        internal static bool Playing76(int speaker,Line76 line){
            if(live76)foreach(var m in live76.mouths76)if(m.speaker==speaker&&m.line==line)return true;
            return false;
        }
        internal static bool Speaking76(int speaker){
            if(live76)foreach(var m in live76.mouths76)if(m.line!=null&&m.speaker==speaker)return true;
            return false;
        }
        internal static void StopCivilian76(int speaker){
            if(live76)foreach(var m in live76.mouths76)if(m.speaker==speaker&&People76(m.line))Shut76(m);
        }
        internal static void Hush76(int speaker){
            if(live76)foreach(var m in live76.mouths76)if(m.line!=null&&m.speaker==speaker)Shut76(m);
        }
    }
}
