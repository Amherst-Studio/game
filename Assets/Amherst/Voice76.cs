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
            public string file;                         // beside pack.json
            public float gain=1,near=4;                 // meters of full loudness
            [NonSerialized] public AudioClip clip;
            [NonSerialized] public string path;
            [NonSerialized] public float last=-999;
        }
        [Serializable] sealed class Pack76 { public Line76[] lines; }
        sealed class Mouth76 { public AudioSource source;public Transform follow;public Line76 line;public int speaker,rank;public float until; }

        const int Mouths=28,Loads=6;
        static Voice76 live76;
        static readonly Dictionary<string,List<Line76>> groups76=new Dictionary<string,List<Line76>>();
        static readonly Dictionary<string,Line76> texts76=new Dictionary<string,Line76>();
        static uint draw76=77;
        readonly Mouth76[] mouths76=new Mouth76[Mouths];
        readonly Queue<Line76> waiting76=new Queue<Line76>();
        readonly List<(Line76 line,UnityWebRequest request)> loading76=new List<(Line76,UnityWebRequest)>();

        internal static int Lines76 {get;private set;}
        internal static int Loaded76 {get;private set;}
        internal static int Failed76 {get;private set;}
        internal static int Spoken76 {get;private set;}
        internal static string Last76 {get;private set;}="";
        internal static bool Ready76=>live76&&Loaded76+Failed76==Lines76;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot76(){
            groups76.Clear();texts76.Clear();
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
                mouths76[i]=new Mouth76{source=s};
            }
            string root=Path.Combine(Application.streamingAssetsPath,"Sound","voices");
            if(!Directory.Exists(root))return;
            var folders=Directory.GetDirectories(root);
            Array.Sort(folders,StringComparer.Ordinal);
            foreach(string folder in folders){
                string list=Path.Combine(folder,"pack.json");
                if(!File.Exists(list))continue;
                Pack76 pack;
                try{pack=JsonUtility.FromJson<Pack76>(File.ReadAllText(list));}
                catch(Exception e){Debug.LogError("AMHERST voices "+Path.GetFileName(folder)+": "+e.Message);continue;}
                if(pack?.lines==null)continue;
                foreach(var line in pack.lines){
                    if(string.IsNullOrEmpty(line.group)||string.IsNullOrEmpty(line.file))continue;
                    line.path=Path.Combine(folder,line.file);
                    if(!groups76.TryGetValue(line.group,out var all))groups76[line.group]=all=new List<Line76>();
                    all.Add(line);
                    if(!string.IsNullOrEmpty(line.text))texts76.TryAdd(line.text,line);
                    waiting76.Enqueue(line);Lines76++;
                }
            }
        }
        void OnDestroy(){
            foreach(var l in loading76)l.request.Dispose();
            loading76.Clear();
        }
        void Update(){
            Load76();
            for(int i=0;i<Mouths;i++){
                var m=mouths76[i];
                if(m.line==null)continue;
                if(Valley.Muted||!m.source.isPlaying&&!AudioListener.pause&&Time.unscaledTime>m.until){Shut76(m);continue;}
                if(m.follow)m.source.transform.position=m.follow.position;
                m.source.volume=m.line.gain*Mathf.Max(.25f,MixBus.AmbienceVolume);
            }
        }
        void Load76(){
            for(int i=loading76.Count-1;i>=0;i--){
                var (line,request)=loading76[i];
                if(!request.isDone)continue;
                if(request.result==UnityWebRequest.Result.Success)line.clip=DownloadHandlerAudioClip.GetContent(request);
                if(line.clip)Loaded76++;
                else{Failed76++;Debug.LogError("AMHERST voice missing: "+line.group+" "+line.file);}
                request.Dispose();loading76.RemoveAt(i);
            }
            while(loading76.Count<Loads&&waiting76.Count>0){
                var line=waiting76.Dequeue();
                var request=UnityWebRequestMultimedia.GetAudioClip(new Uri(line.path).AbsoluteUri,AudioType.OGGVORBIS);
                // Hundreds of short lines stay small in memory and are unpacked while they play.
                ((DownloadHandlerAudioClip)request.downloadHandler).compressed=true;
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
                draw76=draw76*1664525u+1013904223u;
                float age=line.last+(draw76>>16)/65536f*20;      // a little luck, so the order is never the same
                if(age<oldest){oldest=age;best=line;}
            }
            return best;
        }
        // The recording of a line that came as text, from a friend's machine or from the talk book.
        internal static Line76 Find76(string text)=>text!=null&&texts76.TryGetValue(text,out var line)?line:null;

        // speaker: any number of its own per person or car, 0 for effects. A person says one thing at a time;
        // a higher rank cuts in (0 chatter, 1 warning, 2 shout, 3 pain). False: nothing is heard.
        internal static bool Play76(Line76 line,int speaker,int rank,Vector3 at,float reach=45,Transform follow=null){
            if(!live76||line==null||!line.clip||Valley.Muted)return false;
            var ear=Valley.CamPos;
            float gap=(at-ear).sqrMagnitude;
            if(gap>reach*reach)return false;
            Mouth76 free=null;
            foreach(var m in live76.mouths76){
                if(speaker!=0&&m.line!=null&&m.speaker==speaker){
                    if(m.rank>=rank)return false;
                    free=m;break;
                }
                if(m.line==null){if(free==null||free.line!=null)free=m;}
                else if(m.rank<rank&&(free==null||free.line!=null&&m.rank<free.rank))free=m;
            }
            if(free==null)return false;
            Shut76(free);
            free.line=line;free.speaker=speaker;free.rank=rank;free.follow=follow;
            free.until=Time.unscaledTime+.25f;
            var s=free.source;
            s.transform.position=at;s.clip=line.clip;s.minDistance=line.near;s.maxDistance=reach;
            s.volume=line.gain*Mathf.Max(.25f,MixBus.AmbienceVolume);
            s.pitch=1;s.Play();
            line.last=Time.unscaledTime;
            Spoken76++;Last76=line.group;
            return true;
        }
        internal static bool Say76(string group,int voice,int speaker,int rank,Vector3 at,float reach=45,Transform follow=null)=>
            Play76(Pick76(group,voice),speaker,rank,at,reach,follow);
        internal static bool Speaking76(int speaker){
            if(live76)foreach(var m in live76.mouths76)if(m.line!=null&&m.speaker==speaker)return true;
            return false;
        }
        internal static void Hush76(int speaker){
            if(live76)foreach(var m in live76.mouths76)if(m.line!=null&&m.speaker==speaker)Shut76(m);
        }
    }
}
