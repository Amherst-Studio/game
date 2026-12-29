using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool Score17Ready=>ready&&data!=null;
        internal bool Score17Mute=>mute;
        internal bool Score17Page=>page!=0;
        internal bool Score17Cabin=>!walking||aboard14;
        internal bool Score17Talk=>missions13SaidLeft>0||up14||sayTime14<sayLong14;
        internal bool Score17Job=>missions13!=null&&missions13.State!=Activities.State.Idle&&missions13.Now!=null;
        internal bool Score17Story=>Score17Job&&missions13.Now.Id.StartsWith("vega_",StringComparison.Ordinal);
        internal bool Score17Clock=>Score17Job&&missions13.TimeLeft>=0;
        internal bool Score17Passed=>missions13DoneUp;
        internal int Score17Outcome=>street13Outcome;
    }
    public sealed partial class Side15Host{internal static bool Score17Racing=>side15Live!=null&&side15Live.side15RaceOn;}
    public sealed partial class Shops15Host{internal static bool Score17Open=>shops15Live!=null&&shops15Live.shops15Open;}
    public sealed partial class Homes16Host{internal static bool Score17Open=>homes16Live!=null&&homes16Live.homes16Open;}

    // The background music. It follows what is happening: calm pieces come and go on foot, chases, races and
    // story missions have their own and push the car radio aside, and two short ones mark a win and an arrest.
    // The files are loops in StreamingAssets/Music/score. -score17Probe tests it.
    public sealed class Score17:MonoBehaviour
    {
        internal enum Mood{None,Theme,Town,Night,Rain,Campus,Farm,Shop,Build,Plan,Action,Race,Scanner,Chase}
        static readonly string[] score17Files={null,"amherst","common-ground","after-last-call","mud-season","office-hours",
            "hayfield","waiting-room","gazebo","borrowed-keys","loose-ends","green-light","scanner","six-cruisers"};
        const float Loud=.5f,ThemeTime=70,RestShort=70,RestLong=150;

        internal struct Now{
            public bool page,shop,race,story,clock,cabin,build;public int stars;public float rain,hour;public Valley.District place;
        }
        static Score17 score17Live;
        // True while the music wants the radio to be quiet.
        internal static bool Takes{get;private set;}
        // The player reached for the radio, so the radio wins until something else happens.
        internal static void Yield(){if(score17Live!=null)score17Live.score17Yield=score17Live.score17Mood;}

        readonly AudioSource[] score17Src=new AudioSource[2];
        readonly AudioClip[] score126Clips=new AudioClip[2];
        readonly UnityWebRequest[] score17Req=new UnityWebRequest[2];
        AudioSource score17Hit;
        readonly AudioClip[] score17Hits=new AudioClip[2];
        readonly UnityWebRequest[] score17HitReq=new UnityWebRequest[2];
        Mood score17Mood,score17Yield,score17Want;
        int score17On,score17Seen;
        float score17Mix,score17Hold,score17Rest,score17Left=ThemeTime,score17Duck=1,score17Calm;
        // The song for the gazebo is the owner's own file, like the intro film: Private/ is not in Git and the game
        // plays its usual music without it. It goes on where it stopped when the player comes back.
        static bool score17Song;
        static float score17SongAt;
        bool score17Passed,score17Probe,score17Logged,score17Dead;
        string score17Folder;
        uint score17Dice=17;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Score17Boot(){
            bool probe=Valley.Probe("-score17Probe");
            if(score17Live!=null||!probe&&(Valley.Testing||Application.isBatchMode))return;
            var go=new GameObject("score");DontDestroyOnLoad(go);
            score17Live=go.AddComponent<Score17>();score17Live.score17Probe=probe;
        }
        void Awake(){
            score17Folder=Path.Combine(Application.streamingAssetsPath,"Music","score");
            score17Song=File.Exists(SongPath);score17SongAt=0;
            for(int i=0;i<2;i++)score17Src[i]=Source(true);
            score17Hit=Source(false);
            score17HitReq[0]=Open("paid-in-full",false);score17HitReq[1]=Open("town-lockup",false);
        }
        AudioSource Source(bool loop)=>MusicSource(gameObject,loop,0);
        internal static AudioSource MusicSource(GameObject host,bool loop,float gain){
            var s=host.AddComponent<AudioSource>();
            s.playOnAwake=false;s.loop=loop;s.spatialBlend=0;s.dopplerLevel=0;s.volume=Loud*gain;s.priority=16;s.ignoreListenerPause=true;
            return s;
        }
        static string SongPath=>Path.Combine(Application.streamingAssetsPath,"Private","gazebo.ogg");
        UnityWebRequest Open(string name,bool stream){
            string path=name=="gazebo"?SongPath:Path.Combine(score17Folder,name+".ogg");
            if(!File.Exists(path))return null;
            var r=UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri,AudioType.OGGVORBIS);
#if AMHERST_TESTS
            Hitch36.Current?.Sound(path);
#endif
            ((DownloadHandlerAudioClip)r.downloadHandler).streamAudio=stream;
            r.SendWebRequest();return r;
        }
        void OnDestroy(){
            if(score17Hit!=null){score17Hit.Stop();score17Hit.clip=null;}
            for(int i=0;i<2;i++){
                Drop(i);
                if(score17Hits[i]!=null)Destroy(score17Hits[i]);
                score17HitReq[i]?.Dispose();
            }
            Takes=false;if(score17Live==this)score17Live=null;
        }
        void Drop(int i){
            var s=score17Src[i];if(s!=null){s.Stop();s.clip=null;s.volume=0;}
            if(score126Clips[i]!=null){Destroy(score126Clips[i]);score126Clips[i]=null;}
            if(score17Req[i]!=null){score17Req[i].Dispose();score17Req[i]=null;}
        }

        internal static bool Hot(Mood m)=>m>=Mood.Build;
        internal static bool Wander(Mood m)=>m>=Mood.Town&&m<=Mood.Farm;
        internal static Mood Pick(in Now n){
            if(n.page)return Mood.Theme;
            if(n.stars>=3)return Mood.Chase;
            if(n.stars>0)return Mood.Scanner;
            if(n.shop)return Mood.Shop;
            if(n.race)return Mood.Race;
            if(n.story)return n.clock?Mood.Action:Mood.Plan;
            if(n.cabin)return Mood.None;
            if(n.build)return Mood.Build;
            if(n.rain>.3f)return Mood.Rain;
            if(n.hour>=20.5f||n.hour<5.5f)return Mood.Night;
            switch(n.place){
                case Valley.District.Campus:case Valley.District.College:return Mood.Campus;
                case Valley.District.Rural:case Valley.District.Woods:case Valley.District.Waterside:return Mood.Farm;
            }
            return Mood.Town;
        }
        static Now Look(Homecoming g)=>new Now{page=g.Score17Page,shop=Shops15Host.Score17Open||Homes16Host.Score17Open,race=Side15Host.Score17Racing,
            build=score17Song&&g.Shelter28Building,story=g.Score17Story,clock=g.Score17Clock,cabin=g.Score17Cabin,stars=g.StreetStars,rain=Valley.Rain,hour=Valley.Hour,place=Valley.Region};

        void Update(){
            if(score17Dead)return;
            try{Step();}
            catch(Exception e){score17Dead=true;Takes=false;for(int i=0;i<2;i++)Drop(i);Debug.Log("AMHERST score off: "+e.Message);}
        }
        void Step(){
            for(int i=0;i<2;i++)if(score17HitReq[i]!=null&&score17HitReq[i].isDone){
                if(score17HitReq[i].result==UnityWebRequest.Result.Success)score17Hits[i]=DownloadHandlerAudioClip.GetContent(score17HitReq[i]);
                score17HitReq[i].Dispose();score17HitReq[i]=null;
            }
            var g=Homecoming.Game;
            if(g==null||!g.Score17Ready)return;
            if(!score17Logged){score17Logged=true;Debug.Log("AMHERST score ready");}
#if AMHERST_TESTS
            if(score17Probe&&!score17Probed){score17Probed=true;StartCoroutine(Probe(g));}
#endif
            float dt=Mathf.Min(Valley.RealDt,.1f);
            if(!score17Probe){Follow(Pick(Look(g)),dt);Hits(g);}
            Play(g,dt);
        }
        // Decides which piece should run. A calm mood has to last a while before it changes the music.
        void Follow(Mood m,float dt){
            if(score17Yield!=Mood.None&&m!=score17Yield)score17Yield=Mood.None;
            if(m!=score17Want){score17Want=m;score17Calm=0;}
            score17Calm+=dt;
            if(score17Left>0&&!Hot(m)&&m!=Mood.Shop&&m!=Mood.None){score17Left-=dt;Go(Mood.Theme);return;}   // the theme opens every session
            if(score17Yield==m&&Hot(m)){Go(Mood.None);return;}
            if(Hot(m)||m==Mood.Shop||m==Mood.Theme||m==Mood.None){Go(m);score17Rest=0;return;}
            if(score17Rest>0){score17Rest-=dt;return;}
            if(score17Mood==Mood.None||score17Calm>8)Go(m);
            if(Wander(score17Mood)){
                // One and a half rounds, then the town speaks for itself for a while.
                score17Hold+=dt;var c=score17Src[score17On].clip;
                if(c!=null&&score17Hold>c.length*1.5f){
                    Go(Mood.None);score17Dice=Valley.Hash(score17Dice);
                    score17Rest=Mathf.Lerp(RestShort,RestLong,(score17Dice%1000)/1000f);
                }
            }
        }
        void Go(Mood m){
            if(m==score17Mood)return;
            score17Mood=m;score17Hold=0;score17On=1-score17On;score17Mix=0;
            Drop(score17On);
            if(m!=Mood.None)score17Req[score17On]=Open(score17Files[(int)m],true);
        }
        void Hits(Homecoming g){
            bool passed=g.Score17Passed;int outcome=g.Score17Outcome;
            if(passed&&!score17Passed)Hit(0);
            if(outcome!=0&&score17Seen==0)Hit(1);
            score17Passed=passed;score17Seen=outcome;
        }
        void Hit(int which){
            if(score17Hits[which]==null)return;
            score17Hit.clip=score17Hits[which];score17Hit.volume=Loud;score17Hit.Play();
        }
        void Play(Homecoming g,float dt){
            var req=score17Req[score17On];var src=score17Src[score17On];
            if(req!=null&&src.clip==null&&req.isDone){
                if(req.result==UnityWebRequest.Result.Success){
                    src.clip=score126Clips[score17On]=DownloadHandlerAudioClip.GetContent(req);
                    if(score17Mood==Mood.Build&&score17SongAt<src.clip.length-5)src.time=score17SongAt;
                    src.Play();
                }
                else{Debug.Log("AMHERST score file failed: "+score17Files[(int)score17Mood]);req.Dispose();score17Req[score17On]=null;}
            }
            if(score17Mood==Mood.Build&&src.isPlaying)score17SongAt=src.time;
            bool sting=score17Hit.isPlaying,waiting=req!=null&&src.clip==null;
            if(!waiting)score17Mix=Mathf.MoveTowards(score17Mix,1,dt/(Hot(score17Mood)?.5f:2f));
            score17Duck=Mathf.MoveTowards(score17Duck,sting?0:g.Score17Talk?.4f:1,dt*2.5f);
            float a=Loud*score17Duck;
            src.volume=a*Mathf.Sin(score17Mix*Mathf.PI*.5f);
            var old=score17Src[1-score17On];
            if(old.clip!=null){old.volume=a*Mathf.Cos(score17Mix*Mathf.PI*.5f);if(score17Mix>=1)Drop(1-score17On);}
            src.mute=old.mute=score17Hit.mute=g.Score17Mute;
            Takes=Hot(score17Mood)&&src.clip!=null||sting;
        }

#if AMHERST_TESTS
        bool score17Probed;
        IEnumerator Probe(Homecoming g){
            int fails=0;
            void Line(bool ok,string what,string got=""){if(!ok)fails++;Debug.Log((ok?"PROBE PASS ":"PROBE FAIL ")+what+(ok?"":" "+got));}
            var day=new Now{hour=14,place=Valley.District.Downtown};
            var n=day;Line(Pick(n)==Mood.Town,"walking in town",Pick(n).ToString());
            n=day;n.cabin=true;Line(Pick(n)==Mood.None,"the car belongs to the radio",Pick(n).ToString());
            n=day;n.hour=23;Line(Pick(n)==Mood.Night,"night",Pick(n).ToString());
            n=day;n.rain=.8f;Line(Pick(n)==Mood.Rain,"rain",Pick(n).ToString());
            n=day;n.place=Valley.District.Campus;Line(Pick(n)==Mood.Campus,"campus",Pick(n).ToString());
            n=day;n.place=Valley.District.Rural;Line(Pick(n)==Mood.Farm,"farmland",Pick(n).ToString());
            n=day;n.cabin=true;n.stars=1;Line(Pick(n)==Mood.Scanner,"one star",Pick(n).ToString());
            n.stars=4;n.race=true;Line(Pick(n)==Mood.Chase,"a chase beats a race",Pick(n).ToString());
            n=day;n.story=true;Line(Pick(n)==Mood.Plan,"story mission",Pick(n).ToString());
            n.clock=true;Line(Pick(n)==Mood.Action,"story mission against the clock",Pick(n).ToString());
            n=day;n.build=true;Line(Pick(n)==Mood.Build,"building the gazebo",Pick(n).ToString());
            n.stars=1;Line(Pick(n)==Mood.Scanner,"the police come before the building song",Pick(n).ToString());
            n=day;n.shop=true;Line(Pick(n)==Mood.Shop,"shop",Pick(n).ToString());
            for(int i=1;i<score17Files.Length;i++){
                if((Mood)i==Mood.Build&&!score17Song){Debug.Log("PROBE INFO score17 no building song here");continue;}
                Go((Mood)i);float until=Time.realtimeSinceStartup+6;var s=score17Src[score17On];
                while((s.clip==null||s.time<.4f)&&Time.realtimeSinceStartup<until)yield return null;
                Line(s.clip!=null&&s.isPlaying&&s.time>=.4f&&s.clip.length>30,"plays "+score17Files[i],s.clip==null?"no clip":s.time+" of "+s.clip.length);
            }
            float end=Time.realtimeSinceStartup+2;while(Time.realtimeSinceStartup<end)yield return null;
            int busy=0;for(int i=0;i<2;i++)if(score17Src[i].isPlaying)busy++;
            Line(busy==1,"only one piece after a change",busy.ToString());
            var loop=score17Src[score17On];loop.time=loop.clip.length-.5f;end=Time.realtimeSinceStartup+1.5f;
            while(Time.realtimeSinceStartup<end)yield return null;
            Line(loop.isPlaying&&loop.time<5,"loops",loop.time.ToString());
            Line(Takes,"a chase quiets the radio");
            for(int i=0;i<2;i++){Hit(i);yield return null;Line(score17Hit.isPlaying,i==0?"mission passed":"arrested");}
            var outgoing126=loop.clip;
            Go(Mood.None);end=Time.realtimeSinceStartup+3;score17Hit.Stop();while(Time.realtimeSinceStartup<end)yield return null;
            Line(!ReferenceEquals(outgoing126,null)&&outgoing126==null,"released the chase clip after fading out");
            Line(!score17Src[0].isPlaying&&!score17Src[1].isPlaying&&!Takes,"silence");
            Debug.Log("PROBE "+(fails==0?"PASS":"FAIL")+" score17 "+fails);Application.Quit(fails==0?0:3);
        }
#endif
    }
}
