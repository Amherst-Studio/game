#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

// -echo17Probe (with -amherstTest -detail): the whole course with a virtual gamepad and a made-up
// microphone. A real microphone is never opened: under -amherstTest the game has none.
namespace Amherst
{
    public sealed partial class Pad16Host
    {
        // The virtual pad without the pad's own self-test.
        internal void Echo17Arm(){
            pad16ProbeStarted=true;pad16Probe=true;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            pad16Virtual=InputSystem.AddDevice<Gamepad>();
            pad16UsingPad=true;
        }
        internal void Echo17Send(Vector2 left,Vector2 right,float rt=0,bool south=false,bool west=false,bool menu=false,float dx=0,float dy=0,bool lb=false)
            =>Pad16Queue(left,right,0,rt,south,false,west,false,menu,false,dx,dy,false,lb);
        internal static Vector2 Echo17Aim(int i,int n,bool outer)=>Pad16Aim(i,n,outer);
    }

    internal sealed class Echo17FakeMic:IEcho17Mic
    {
        internal readonly Queue<float> waiting=new Queue<float>();
        internal bool works=true,open,lost,stalled;
        internal int starts,stops,asked;
        int silent;
        public int Rate=>16000;
        public bool Start(){asked++;if(!works||lost)return false;open=true;starts++;return true;}
        public void Stop(){if(open)stops++;open=false;waiting.Clear();}
        public int Read(float[] into){
            if(open&&lost)return -1;
            if(!open||stalled)return 0;
            // A real device never stops delivering: silence, once a frame, when nothing is being said.
            if(waiting.Count<into.Length){
                if(silent==Time.frameCount)return 0;
                silent=Time.frameCount;Array.Clear(into,0,into.Length);
                return into.Length;
            }
            for(int i=0;i<into.Length;i++)into[i]=waiting.Dequeue();
            return into.Length;
        }
        internal void Say(float[] s){foreach(var v in s)waiting.Enqueue(v);}

        // A tone with syllables, between two silences. It stands in for speech.
        internal static float[] Talk(float seconds,float loud=.2f,int seed=1,float silence=.6f){
            var random=new System.Random(seed);
            int pad=(int)(16000*silence),n=(int)(16000*seconds);
            var s=new float[n+pad*2];
            for(int i=0;i<s.Length;i++)s[i]=(float)(random.NextDouble()*2-1)*.002f;
            for(int i=0;i<n;i++){
                float t=i/16000f;
                float syllable=.15f+.85f*Mathf.Abs(Mathf.Sin(Mathf.PI*t*3.7f));
                float v=(Mathf.Sin(2*Mathf.PI*(180+seed*7)*t)+.5f*Mathf.Sin(2*Mathf.PI*(540+seed*13)*t))*.66f;
                s[pad+i]+=Mathf.Clamp(v*syllable*loud,-1,1);
            }
            return s;
        }
    }

    [DefaultExecutionOrder(150)]
    public sealed class Echo17Probe:MonoBehaviour
    {
        static Echo17Probe live;
        bool started;
        float waited;
        int fails,passes,walkJumps;
        // Of 255, over the figure's own pixels, against the same picture without it. Looked at: at 12.5, in the darkest
        // place met (deep woods, 12 m, back turned), head, jacket and legs still read as a person at first sight over the
        // pale ground. Beside the figure the two pictures differ by 0.2 to 2.3, so 10 is well clear of that.
        const float NightDifference=10,LampsAdd=4;
        Homecoming game;
        Echo17Host host;
        Events16Host events;
        Pad16Host pad;
        Vector2 home;
        readonly Echo17FakeMic fake=new Echo17FakeMic();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(live!=null||!Echo17Host.Wanted(Valley.Has,Valley.Testing,false,out bool probing)||!probing)return;
            var go=new GameObject("echo probe");
            DontDestroyOnLoad(go);
            live=go.AddComponent<Echo17Probe>();
        }

        // The game's own seconds: on a busy PC they are longer than real ones, and the Echo counts in them. Real ones while a page is open.
        static float clock,step;

        void Update(){
            step=Valley.Dt>0?Valley.Dt:Time.unscaledDeltaTime;clock+=step;
            if(started)return;
            waited+=Time.unscaledDeltaTime;
            var g=Homecoming.Game;
            bool ready=g!=null&&g.Events16Alive&&g.Events16FolkReady&&g.Pad16Ready&&Echo17Host.Live!=null&&Events16Host.Live!=null&&Pad16.Host!=null;
            if(!ready&&waited<60)return;
            started=true;
            if(!ready){Debug.Log("PROBE FAIL echo17 boot 0 1");Application.Quit();return;}
            game=g;host=Echo17Host.Live;events=Events16Host.Live;pad=Pad16.Host;
            StartCoroutine(Run());
        }

        void Line(bool pass,string what,string numbers=""){
            if(pass){passes++;Debug.Log("PROBE PASS "+what+"  "+numbers);}
            else{fails++;Debug.Log("PROBE FAIL "+what+"  "+numbers);}
        }

        static IEnumerator Wait(float seconds){
            float began=clock;
            while(clock-began<seconds)yield return null;
        }
        IEnumerator Until(Func<bool> done,float limit){
            float began=clock;
            while(!done()&&clock-began<limit)yield return null;
        }
        IEnumerator Picture(string name){
            yield return new WaitForEndOfFrame();
            string dir=Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(!string.IsNullOrEmpty(dir))ScreenCapture.CaptureScreenshot(Path.Combine(dir,name+".png"));
            yield return null;yield return null;
        }

        // ---- what the picture shows ----
        float seenShare,seenContrast,seenFigure,seenBehind,seenAround,seenLit;
        int seenPixels;
        static float Luma(Color32 c)=>.299f*c.r+.587f*c.g+.114f*c.b;
        static IEnumerator Frames(int n){for(int i=0;i<n;i++)yield return null;}
        static void Keep(Texture2D picture,string name){
            string dir=Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(!string.IsNullOrEmpty(dir))File.WriteAllBytes(Path.Combine(dir,name+".png"),picture.EncodeToPNG());
        }
        // The same view three times: as the player has it, with the figure not drawn, and with the figure
        // painted flat magenta (the depth of everything else still hides it). Its whole outline comes from a
        // second camera that draws nothing but the figure. Screen text over it counts as hiding it.
        IEnumerator Measure(string name){
            seenShare=seenContrast=seenFigure=seenBehind=seenAround=seenLit=0;seenPixels=0;
            var parts=host.FigureRoot.GetComponentsInChildren<Renderer>(false);
            if(parts.Length==0||Valley.Cam==null)yield break;
            yield return Frames(3);
            yield return new WaitForEndOfFrame();
            var with=ScreenCapture.CaptureScreenshotAsTexture();
            yield return null;
            // Once more without its lamps, to see what they add.
            host.probeDark=true;
            yield return Frames(4);
            yield return new WaitForEndOfFrame();
            var unlit=ScreenCapture.CaptureScreenshotAsTexture();
            host.probeDark=false;
            yield return null;
            foreach(var r in parts)r.forceRenderingOff=true;
            yield return Frames(4);
            yield return new WaitForEndOfFrame();
            var without=ScreenCapture.CaptureScreenshotAsTexture();
            yield return null;
            var paint=Valley.NewMaterial("LitEmissive");
            paint.SetColor("_BaseColor",Color.black);LitGlow.Shown(paint,new Color(1.6f,0,1.6f));
            var own=new Material[parts.Length][];
            for(int i=0;i<parts.Length;i++){
                parts[i].forceRenderingOff=false;
                own[i]=parts[i].sharedMaterials;
                var flat=new Material[own[i].Length];
                for(int m=0;m<flat.Length;m++)flat[m]=paint;
                parts[i].sharedMaterials=flat;
            }
            yield return Frames(4);
            yield return new WaitForEndOfFrame();
            var painted=ScreenCapture.CaptureScreenshotAsTexture();
            var eye132=Valley.Cam.transform.position;
            float beside132=host.Echo17Beside(host.FigureAt),share132=host.Echo17Share(host.FigureAt);
            // The outline: the figure alone, drawn by hand on black with nothing in front of it.
            var plain=new Material(Shader.Find("Hidden/Internal-Colored"));
            plain.SetColor("_Color",Color.white);plain.SetInt("_ZTest",(int)UnityEngine.Rendering.CompareFunction.Always);
            plain.SetInt("_ZWrite",0);plain.SetInt("_Cull",0);
            var sheet=new RenderTexture(painted.width,painted.height,24);
            var draw=new UnityEngine.Rendering.CommandBuffer();
            draw.SetRenderTarget(sheet);draw.ClearRenderTarget(true,true,Color.black);
            draw.SetViewProjectionMatrices(Valley.Cam.worldToCameraMatrix,Valley.Cam.projectionMatrix);
            foreach(var r in parts)for(int m=0;m<r.sharedMaterials.Length;m++)draw.DrawRenderer(r,plain,m,0);
            Graphics.ExecuteCommandBuffer(draw);draw.Release();
            var was=RenderTexture.active;RenderTexture.active=sheet;
            var outline=new Texture2D(sheet.width,sheet.height,TextureFormat.RGB24,false);
            outline.ReadPixels(new Rect(0,0,sheet.width,sheet.height),0,0);outline.Apply();
            RenderTexture.active=was;
            yield return null;
            for(int i=0;i<parts.Length;i++)parts[i].sharedMaterials=own[i];
            sheet.Release();Destroy(sheet);Destroy(paint);Destroy(plain);

            var a=with.GetPixels32();var b=without.GetPixels32();var c=painted.GetPixels32();var u=unlit.GetPixels32();var o=outline.GetPixels32();
            int wide=outline.width,all=0,seen=0,left=wide,right=0,low=outline.height,high=0;
            float contrast=0,figure=0,behind=0,lit=0;
            if(a.Length==o.Length){
                for(int i=0;i<o.Length;i++){
                    if(o[i].r+o[i].b<80)continue;
                    all++;
                    int x=i%wide,y=i/wide;
                    left=Mathf.Min(left,x);right=Mathf.Max(right,x);low=Mathf.Min(low,y);high=Mathf.Max(high,y);
                    var m=c[i];
                    if(!(m.r>90&&m.b>90&&m.g<Mathf.Min(m.r,m.b)*.7f))continue;
                    seen++;
                    float la=Luma(a[i]),lb=Luma(b[i]);
                    contrast+=Mathf.Abs(la-lb);figure+=la;behind+=lb;lit+=la-Luma(u[i]);
                }
                // What changes beside it between the same two pictures: the noise to compare with.
                int beside=0;float noise=0;
                for(int y=low;y<=high;y++)for(int x=Mathf.Max(0,left-40);x<=Mathf.Min(wide-1,right+40);x++){
                    if(x>=left-4&&x<=right+4)continue;
                    int i=y*wide+x;
                    beside++;noise+=Mathf.Abs(Luma(a[i])-Luma(b[i]));
                }
                seenAround=beside>0?noise/beside:0;
            }
            // The outline and the paint must be the same picture: a figure that shows has its paint inside it.
            int pink=0;
            foreach(var m in c)if(m.r>90&&m.b>90&&m.g<Mathf.Min(m.r,m.b)*.7f)pink++;
            if(pink>seen*1.15f+60)Debug.Log($"AMHERST echo17 probe: {name}: {pink} painted pixels, only {seen} inside the outline");
            seenPixels=all;
            seenShare=all>0?seen/(float)all:0;
            if(seen>0){seenContrast=contrast/seen;seenFigure=figure/seen;seenBehind=behind/seen;seenLit=lit/seen;}
            if(LabelDrawn(with))labelsOver++;
            Keep(with,name);Keep(without,name+"-without");Keep(painted,name+"-mask");
            Destroy(with);Destroy(without);Destroy(painted);Destroy(unlit);Destroy(outline);
            Debug.Log($"AMHERST echo17 probe: {name}: outline {all} px, shows {seenShare:F2}, Echo17Beside={beside132:F2} Echo17Share={share132:F2} camera={eye132:F3}, figure {seenFigure:F1} against {seenBehind:F1}, difference {seenContrast:F1}, beside it {seenAround:F1}, lamps add {seenLit:F1}, lamps {host.Lamps:F2}, {Vector2.Distance(game.Events16Player,host.FigureAt):F1} m");
        }
        // The journey's label (its gold dot) and the card for skipping stones (its gold edge), in the picture itself.
        int labelsSeen,labelsOver;
        bool Gold_(Color32 c)=>c.r>225&&c.g>160&&c.g<215&&c.b<110;
        bool LabelDrawn(Texture2D picture){
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            var dot=Valley.Cam.WorldToScreenPoint(game.TownData.World(new Vector2(-179,-2921),2));
            bool label=dot.z>0&&dot.x>2&&dot.y>2&&dot.x<picture.width-3&&dot.y<picture.height-3&&Gold_(picture.GetPixel((int)dot.x,(int)dot.y));
            float x=(Screen.width/scale-364)*.5f*scale+1.5f*scale,y=(135-30)*scale;
            return label||Gold_(picture.GetPixel((int)x,(int)y));
        }
        string Seen_()=>seenShare.ToString("0.00")+" of "+seenPixels+" px, by rays "+host.Echo17Share(host.FigureAt).ToString("0.00")+", beside the body "+host.Echo17Beside(host.FigureAt).ToString("0.00")+", "+Vector2.Distance(game.Events16Player,host.FigureAt).ToString("0.0")+" m";

        // ---- the gamepad ----
        IEnumerator Still(float seconds=.1f){
            pad.Echo17Send(Vector2.zero,Vector2.zero);
            yield return Wait(seconds);
        }
        IEnumerator Wheel(Vector2 aim){
            for(float t=0;t<.35f;t+=step){pad.Echo17Send(Vector2.zero,aim,lb:true);yield return null;}
            yield return Still(.15f);
        }
        IEnumerator West(){
            for(float t=0;t<.1f;t+=step){pad.Echo17Send(Vector2.zero,Vector2.zero,west:true);yield return null;}
            yield return Still();
        }
        Vector2 Stick(Vector2 to){
            var cam=Valley.CamForward;
            float camHead=Mathf.Atan2(cam.x,cam.z);
            float a=WorldData.Heading(to-game.Events16Player)-camHead;
            return new Vector2(Mathf.Sin(a),Mathf.Cos(a));
        }
        // Walk there with the left stick. If a fence or a bank is in the way, a short hop helps.
        IEnumerator Walk(Vector2 to,float stop,float limit=14){
            var from=to-game.Events16Player;
            if(from.magnitude>stop+7){
                var near=to-from.normalized*(stop+4);
                if(game.Echo17Ground(near)){game.Pad16JumpTo(near,WorldData.Heading(to-near));yield return Wait(.5f);}
            }
            float began=clock,lastFar=1e9f,check=clock;
            while((to-game.Events16Player).magnitude>stop&&clock-began<limit){
                pad.Echo17Send(Stick(to),Vector2.zero);
                if(clock-check>2){
                    float far=(to-game.Events16Player).magnitude;
                    if(far>lastFar-.6f){
                        var near=to+(game.Events16Player-to).normalized*(stop-.4f);
                        game.Pad16JumpTo(near,WorldData.Heading(to-near));walkJumps++;
                    }
                    lastFar=far;check=clock;
                }
                yield return null;
            }
            yield return Still();
            // The test walks a straight line, and a jump can be put down elsewhere behind a fence or among
            // trunks: a player would go round. Try the same distance from a few sides.
            for(int k=0;k<12&&(to-game.Events16Player).magnitude>stop+.4f;k++){
                var side=to+WorldData.Direction(WorldData.Heading(game.Events16Player-to)+((k+1)/2)*.45f*(k%2==0?1:-1))*(stop-.4f);
                if(!game.Echo17Ground(side))continue;
                Debug.Log("AMHERST echo17 probe: walk stopped "+Vector2.Distance(game.Events16Player,to).ToString("0.0")+" m off, put down nearer");
                game.Pad16JumpTo(side,WorldData.Heading(to-side));walkJumps++;
                yield return Wait(.4f);
            }
        }

        IEnumerator Night(float hour,int weather){
            Valley.RequestHour(hour,true);Valley.RequestWeather(weather,true);
            yield return Wait(1.2f);
        }
        IEnumerator Home(){
            game.Pad16JumpTo(home,game.Events16Heading);
            yield return Wait(.4f);
            game.Events16OnFoot();
            yield return Until(()=>game.Pad16Queued==0,20);
            yield return Wait(.5f);
        }

        // From nothing to the figure with its back turned.
        IEnumerator Find(string tag){
            yield return Until(()=>host.Stage==Echo17Stage.Calling,8);
            Line(host.Stage==Echo17Stage.Calling,tag+" begins by itself",host.Stage.ToString());
            if(host.Stage!=Echo17Stage.Calling)yield break;
            float first=Vector2.Distance(game.Events16Player,host.VoiceAt);
            Line(first>=25&&first<=45,tag+" first voice 25 to 45 m off",first.ToString("0.0")+" m");
            for(int hop=1;hop<=2;hop++){
                var was=host.VoiceAt;
                yield return Walk(was,11);
                float asked=clock;
                yield return Until(()=>host.Hops>=hop,5);
                Debug.Log("AMHERST echo17 probe: "+tag+" hop "+hop+" came after "+(clock-asked).ToString("0.0")+" s at the spot");
                float far=Vector2.Distance(game.Events16Player,host.VoiceAt);
                Line(host.Hops==hop&&(host.VoiceAt-was).magnitude>12&&far>=24&&far<=45.5f,tag+" voice moves on, "+hop,
                    "hops "+host.Hops+", moved "+(host.VoiceAt-was).magnitude.ToString("0.0")+" m, now "+far.ToString("0.0")+" m off");
            }
            Line(host.Stage==Echo17Stage.Waiting&&host.FigureShown,tag+" figure is there",host.Stage+", "+host.Chosen);
            if(host.Stage==Echo17Stage.Waiting){
                int trees=game.Echo17ProbeTrees(host.FigureAt);
                Debug.Log("AMHERST echo17 probe: "+tag+" trees within 12 m "+trees);
                Line(game.Echo17OffRoad(host.FigureAt),tag+" off the road",game.Echo17Road(host.FigureAt).ToString("0.0")+" m from the edge");
                if(tag.StartsWith("photo",StringComparison.Ordinal))Line(trees>=3,"it stands in the woods",trees+" trees within 12 m");
            }
        }
        IEnumerator Turn(string tag){
            yield return Walk(host.FigureAt,8.4f);
            yield return Until(()=>host.Stage==Echo17Stage.Facing,3);
            Line(host.Stage==Echo17Stage.Facing,tag+" turns round",Vector2.Distance(game.Events16Player,host.FigureAt).ToString("0.0")+" m");
        }
        static float Off(float a,float b)=>Mathf.Abs(Mathf.DeltaAngle(a*Mathf.Rad2Deg,b*Mathf.Rad2Deg));

        Dictionary<string,long> Files(){
            var found=new Dictionary<string,long>();
            foreach(var dir in new[]{Application.persistentDataPath,Application.temporaryCachePath,Environment.GetEnvironmentVariable("AMHERST_OUTPUT")}){
                if(string.IsNullOrEmpty(dir)||!Directory.Exists(dir))continue;
                foreach(var f in Directory.GetFiles(dir,"*",SearchOption.AllDirectories))
                    try{found[f]=new FileInfo(f).Length;}catch(Exception){}
            }
            return found;
        }
        static bool Holds(byte[] all,byte[] part){
            for(int i=0;i+part.Length<=all.Length;i++){
                int k=0;while(k<part.Length&&all[i+k]==part[k])k++;
                if(k==part.Length)return true;
            }
            return false;
        }

        void Ears(){
            var ears=new Echo17Ears(16000);
            ears.Feed(new float[16000*5],16000*5);
            Line(ears.Count==0,"ears: silence",ears.Count+" pieces");
            var random=new System.Random(3);
            var noise=new float[16000*8];
            for(int i=0;i<noise.Length;i++)noise[i]=(float)(random.NextDouble()*2-1)*.004f;
            ears.Feed(noise,noise.Length);
            for(int i=0;i<noise.Length;i++)noise[i]=(float)(random.NextDouble()*2-1)*.09f;
            ears.Feed(noise,noise.Length);
            Line(ears.Count==0,"ears: quiet noise then loud steady noise",ears.Count+" pieces");
            ears.Clear();ears.Reset(16000);
            for(int i=0;i<3;i++){var s=Echo17FakeMic.Talk(1.4f,.2f,i+1);ears.Feed(s,s.Length);}
            string lengths="";for(int i=0;i<ears.Count;i++)lengths+=ears.Seconds(i).ToString("0.00")+" ";
            Line(ears.Count==3&&ears.Seconds(0)>1.2f&&ears.Seconds(0)<1.9f,"ears: three bursts of speech",ears.Count+" pieces, s "+lengths);
            ears.Reset(16000);
            var brief=Echo17FakeMic.Talk(.25f);ears.Feed(brief,brief.Length);
            Line(ears.Count==0,"ears: a cough is too short",ears.Count+" pieces");
            ears.Reset(16000);
            var lengthy=Echo17FakeMic.Talk(9);ears.Feed(lengthy,lengthy.Length);
            Line(ears.Count==1&&ears.Seconds(0)<=3.5f,"ears: a very long one is cut",ears.Count+" pieces, "+(ears.Count>0?ears.Seconds(0).ToString("0.00"):"0")+" s");
            ears.Reset(16000);
            var clipped=Echo17FakeMic.Talk(1.5f,8);ears.Feed(clipped,clipped.Length);
            Line(ears.Count==0,"ears: a clipped one is dropped",ears.Count+" pieces");
            ears.Reset(16000);
            float[] oldest=null;
            // Ten sentences, short and long, and measured in the middle of them too.
            float most=0;
            for(int i=0;i<10;i++){
                var s=Echo17FakeMic.Talk(i%3==2?3.2f:1.2f,.2f,i%7+1);
                for(int at=0;at<s.Length;at+=1600){
                    var part=new float[Mathf.Min(1600,s.Length-at)];Array.Copy(s,at,part,0,part.Length);
                    ears.Feed(part,part.Length);
                    float held=ears.Held;most=Mathf.Max(most,held+Echo17RealMic.Loop);
                }
                if(i==0&&ears.Count>0)oldest=ears.Piece(0);
            }
            bool zeroed=oldest!=null;if(zeroed)foreach(var v in oldest)if(v!=0)zeroed=false;
            Line(ears.Count>=1&&most<=8&&zeroed,"ears: ten sentences, never more than eight seconds with the ring, the oldest wiped",
                "most "+most.ToString("0.00")+" s, "+ears.Count+" pieces at the end");
            var kept=ears.Piece(ears.Count-1);
            ears.Clear();
            bool gone=true;foreach(var v in kept)if(v!=0)gone=false;
            Line(ears.Count==0&&gone,"ears: cleared",ears.Count+" pieces");
        }

        static float Pitch(float[] s,int from,int to){
            int n=0,first=-1,last=-1;
            for(int i=from+1;i<to;i++)if(s[i-1]<0&&s[i]>=0){if(first<0)first=i;else n++;last=i;}
            return n>0?n*(float)Echo17Sound.Rate/(last-first):0;
        }
        void Sound(){
            var tone=new float[16000];
            for(int i=0;i<tone.Length;i++)tone[i]=Mathf.Sin(2*Mathf.PI*600*i/16000f)*.8f;
            foreach(float p in new[]{.92f,.97f}){
                var made=Echo17Sound.Voice(tone,16000,p);
                float hz=Pitch(made,8000,14000),top=0;
                foreach(var v in made)top=Mathf.Max(top,Mathf.Abs(v));
                Line(Mathf.Abs(hz-600*p)<4,"sound: pitch lowered",hz.ToString("0.0")+" Hz from 600, factor "+p);
                Line(top<=Echo17Sound.Peak+.001f&&Echo17Sound.Rms(made)<=Echo17Sound.Loudness+.002f,"sound: no louder than talk",
                    "peak "+top.ToString("0.000")+", rms "+Echo17Sound.Rms(made).ToString("0.000"));
            }
            var click=new float[1600];
            for(int i=0;i<click.Length;i++)click[i]=Mathf.Sin(2*Mathf.PI*700*i/16000f)*.5f;
            var echo=Echo17Sound.Voice(click,16000,.95f);
            float Energy(float a,float b){float e=0;for(int i=(int)(a*16000);i<(int)(b*16000)&&i<echo.Length;i++)e+=echo[i]*echo[i];return e;}
            float dry=Energy(0,.12f),one=Energy(.17f,.29f),two=Energy(.34f,.46f);
            Line(one>dry*.05f&&two>0&&two<one,"sound: a short echo, then a weaker one",(one/dry).ToString("0.000")+" and "+(two/dry).ToString("0.000")+" of the voice");
        }

        // ---- the mirroring ----
        const float WalkFar=2.4f,WalkPace=1.63f;
        float mirrorSpeed,mirrorHidden,mirrorRest,mirrorErr,mirrorLag,mirrorRestMoved;
        int mirrorBad,mirrorRefused,mirrorRoad;
        bool mirrorOff;
        struct Way{internal Vector2 player,figure,walk;}
        static Vector2 Image(Vector2 walk,Vector2 normal)=>walk-2*Vector2.Dot(walk,normal)*normal;
        // The pairs that really occur: the player now, the figure where the player was a second ago.
        // Gives the least share, the longest hidden stretch and the share at the end.
        bool Predict(Way w,out float least,out float hidden,out float end){
            var n=(w.figure-w.player).normalized;
            float run=0;least=1;hidden=0;end=0;
            for(float t=0;t<=WalkFar/WalkPace+1.05f;t+=.1f){
                var p=w.player+w.walk*Mathf.Min(1,t*WalkPace/WalkFar);
                var f=w.figure+Image(w.walk*Mathf.Clamp01((t-1)*WalkPace/WalkFar),n);
                if(!game.Echo17Ground(f)||!game.Events16Clear(f)||!game.Events16Clear(p)||(p-f).sqrMagnitude<2.8f*2.8f)return false;
                end=host.Echo17Viewed(f,p);
                least=Mathf.Min(least,end);
                run=end<.75f?run+.1f:0;hidden=Mathf.Max(hidden,run);
            }
            return true;
        }
        IEnumerable<Way> Ways(Vector2 player,Vector2 figure){
            var toward=(figure-player).normalized;
            var sideways=new Vector2(-toward.y,toward.x);
            foreach(float side in new[]{1f,-1f})foreach(float deep in new[]{0,-.4f,.4f})
                yield return new Way{player=player,figure=figure,walk=(sideways*side+toward*deep).normalized*WalkFar};
        }
        // Where it stands now if a clear route leads from there, else another pair of places.
        bool ClearRoute(out Way way){
            var here=host.FigureAt;
            host.ProbeGather(here,45);
            foreach(var w in Ways(game.Events16Player,here))if(Predict(w,out float least,out _,out _)&&least>=.75f){way=w;return true;}
            for(int r=1;r<=6;r++)for(int i=0;i<12;i++){
                var f=here+WorldData.Direction(i*Mathf.PI/6)*(r*3);
                for(int k=0;k<8;k++)foreach(var w in Ways(f-WorldData.Direction(k*Mathf.PI/4)*6,f))
                    if(Predict(w,out float least,out _,out _)&&least>=.75f){way=w;return true;}
            }
            way=default;return false;
        }
        // Put both down, walk, stop, and watch every frame.
        IEnumerator Mirror(Way w,float frame){
            var toward=(w.figure-w.player).normalized;
            game.Pad16JumpTo(w.player,WorldData.Heading(toward));
            yield return Wait(.3f);
            game.Pad16Face(WorldData.Heading(toward));
            host.ProbeAt(w.figure);
            yield return Wait(1.5f);
            host.ProbeRebase();
            var normal=host.Normal;
            var playerWas=game.Events16Player;var figureWas=host.FigureAt;
            int refused=host.Refused,road=host.RefusedRoad;
            mirrorSpeed=9;mirrorHidden=0;mirrorBad=0;mirrorOff=false;
            Time.captureDeltaTime=frame;
            float began=clock,playerMoved=-1,figureMoved=-1,run=0;
            var target=playerWas+w.walk*3;
            bool walking=true;
            float stopped=0;
            var last=figureWas;
            while(walking||clock-stopped<2.2f){
                pad.Echo17Send(walking?Stick(target):Vector2.zero,Vector2.zero);
                yield return null;
                var me=game.Events16Player;var at=host.FigureAt;
                if(walking&&((me-playerWas).magnitude>=WalkFar-.12f||clock-began>4)){walking=false;stopped=clock;}
                if(playerMoved<0&&(me-playerWas).magnitude>.3f)playerMoved=clock;
                if(figureMoved<0&&(at-figureWas).magnitude>.3f)figureMoved=clock;
                if(figureMoved>0&&clock-figureMoved>.3f&&clock-figureMoved<.8f)mirrorSpeed=Mathf.Min(mirrorSpeed,host.MoveSpeed);
                float share=host.Echo17Viewed(at,me);
                if((at-last).sqrMagnitude>1e-10f&&share<.75f&&share<host.Echo17Viewed(last,me))mirrorBad++;
                run=share<.75f?run+step:0;mirrorHidden=Mathf.Max(mirrorHidden,run);
                if(!game.Echo17OffRoad(at))mirrorOff=true;
                last=at;
            }
            Time.captureDeltaTime=0;
            var d=game.Events16Player-playerWas;
            mirrorErr=(host.FigureAt-figureWas-Image(d,normal)).magnitude;
            mirrorRest=host.Echo17Viewed(host.FigureAt,game.Events16Player);
            var rest=host.FigureAt;
            yield return Wait(.6f);
            mirrorRestMoved=(host.FigureAt-rest).magnitude;
            mirrorLag=figureMoved-playerMoved;
            mirrorRefused=host.Refused-refused;mirrorRoad=host.RefusedRoad-road;
        }
        string Mirrored_()=>"off the mirror "+mirrorErr.ToString("0.00")+" m, lag "+mirrorLag.ToString("0.00")+" s, least speed "+mirrorSpeed.ToString("0.00")+", longest hidden "+mirrorHidden.ToString("0.00")+" s, at rest "+mirrorRest.ToString("0.00")+", refused "+mirrorRefused+" (road "+mirrorRoad+"), moves to a worse place "+mirrorBad;

        IEnumerator Mirroring(){
            host.probeNoShy=true;
            bool clear=ClearRoute(out var way);
            Line(clear,"a clear route for the mirror walk",clear?way.figure+" "+way.walk:"none within 18 m");
            if(!clear){host.probeNoShy=false;yield break;}
            foreach(int rate in new[]{0,144,300}){
                yield return Mirror(way,rate==0?0:1f/rate);
                string at=rate==0?"":" at "+rate+" frames a second";
                Line(mirrorErr<.15f&&mirrorRefused==0&&mirrorBad==0,"walks mirrored"+at,Mirrored_());
                Line(mirrorLag>.7f&&mirrorLag<1.5f,"walks a second late"+at,mirrorLag.ToString("0.00")+" s");
                Line(mirrorSpeed>1.2f&&mirrorSpeed<9,"its legs move"+at,mirrorSpeed.ToString("0.00"));
                Line(mirrorRestMoved<.15f,"stops when the player stops"+at,mirrorRestMoved.ToString("0.00")+" m");
            }

            // A trunk put there on purpose: once one it can pass, once one over the end of the way.
            foreach(bool blocking in new[]{false,true}){
                Way with=default;Vector2 trunk=default;bool placed=false;float predicted=0;
                host.ProbeGather(way.figure,45);
                foreach(var w in Ways(way.player,way.figure)){
                    var image=Image(w.walk,(w.figure-w.player).normalized);
                    foreach(float x in new[]{.5f,.4f,.6f,.3f,.7f,.85f,1f})foreach(float u in new[]{.5f,.6f,.4f,.7f,.8f}){
                        if(placed)break;
                        var t=Vector2.Lerp(w.player+w.walk*x,w.figure+image*x,u);
                        host.probeRadius=blocking?.2f:.1f;
                        host.ProbeTrunk(t,host.probeRadius);
                        if(Predict(w,out _,out float hidden,out float end)&&host.Echo17Viewed(w.figure,w.player)>=.75f
                            &&(blocking?end<.5f:end>=.75f&&hidden>=.15f&&hidden<=.6f)){placed=true;with=w;trunk=t;predicted=hidden;}
                        host.ProbeNoTrunk();
                    }
                    if(placed)break;
                }
                Line(placed,blocking?"a trunk can be put over the end of the way":"a trunk can be put across the way",predicted.ToString("0.0")+" s hidden if walked through");
                if(!placed)continue;
                var toward=(with.figure-with.player).normalized;
                game.Pad16JumpTo(with.player,WorldData.Heading(toward));
                yield return Wait(.3f);
                // The place is gathered anew by Mirror, so the trunk goes in once that is done.
                host.probeTrunk=trunk;
                yield return Mirror(with,0);
                host.probeTrunk=null;
                if(blocking)Line(mirrorRefused>0&&mirrorRest>=.75f&&mirrorHidden<=1,"it does not come to rest behind a trunk",Mirrored_());
                else Line(mirrorErr<.15f&&mirrorHidden>0&&mirrorHidden<=1&&mirrorRest>=.75f,"it passes behind one trunk for under a second",Mirrored_());
            }
            host.probeNoShy=false;
        }
        // Beside a road, so that the mirror image of the walk leads onto it.
        IEnumerator OntoRoad(){
            host.probeNoShy=true;
            Way way=default;bool found=false;
            foreach(var near in new[]{game.Events16Player,home,game.TownData.stops[1].position}){
                if(found)break;
                var road=game.Echo17ProbeOnRoad(near);
                host.ProbeGather(road,45);
                for(int i=0;i<16&&!found;i++){
                    var out_=WorldData.Direction(i*Mathf.PI/8);
                    var f=road;
                    for(float d=1;d<14;d+=.1f){f=road+out_*d;if(game.Echo17Road(f)>=1.45f)break;}
                    if(game.Echo17Road(f)<1.45f||game.Echo17Road(f)>1.8f||!game.Echo17Ground(f))continue;
                    var sideways=new Vector2(-out_.y,out_.x);
                    foreach(float side in new[]{1f,-1f}){
                        var p=f+sideways*(6*side);
                        if(found||!game.Events16Clear(p)||!game.Events16Clear(p-out_*WalkFar)||!game.Events16Clear(f-out_*.6f))continue;
                        if(host.Echo17Viewed(f,p)<.75f||game.Echo17Road(f-out_*.8f)>1)continue;
                        way=new Way{player=p,figure=f,walk=-out_*WalkFar};found=true;
                    }
                }
            }
            Line(found,"a place beside a road for the mirror walk",found?game.Echo17Road(way.figure).ToString("0.00")+" m from the edge":"none");
            if(found){
                yield return Mirror(way,0);
                Debug.Log("AMHERST echo17 probe: road case, player put at "+way.player+", is at "+game.Events16Player+", figure "+way.figure+" now "+host.FigureAt+", walk "+way.walk);
                Line(mirrorRoad>0&&!mirrorOff,"it does not mirror onto the road",Mirrored_()+", now "+game.Echo17Road(host.FigureAt).ToString("0.00")+" m from the edge");
            }
            host.probeNoShy=false;
        }

        // ---- the mouse on the question card ----
        bool Click(int button,Vector2 from,Vector2 to){
            host.Clicked(EventType.MouseDown,button,from);
            if((to-from).sqrMagnitude>0)host.Clicked(EventType.MouseDrag,button,to);
            host.Clicked(EventType.MouseUp,button,to);
            return !host.Echo17Answered&&!host.Echo17Listens;
        }
        static bool Zero(float[] s){if(s==null)return false;foreach(var v in s)if(v!=0)return false;return true;}
        IEnumerator Keys_(int frames,params Key[] keys){
            foreach(var key in keys)game.Echo17CastTap(key);
            for(int i=0;i<frames;i++)yield return null;
            game.Echo17CastClear();
        }
        // A new night and nobody asked yet; 'ready' once the card could be read.
        IEnumerator Card(bool ready){
            host.Forget();host.probeHold=false;
            yield return Until(()=>host.Stage==Echo17Stage.Calling&&host.Asking,8);
            if(ready)yield return Wait(.9f);
        }

        // ---- the promises about the microphone, one by one ----
        IEnumerator Promises(){
            var answer=Pad16Host.Echo17Aim(8,Pad16.Skills?13:12,true);

            // 1. Held since before the card, let go after it could be read.
            host.Forget();host.probeHold=true;
            for(float t=0;t<.3f;t+=step){pad.Echo17Send(Vector2.zero,answer,lb:true);yield return null;}
            host.probeHold=false;
            for(float t=0;t<3&&!(host.Asking&&t>1.8f);t+=step){pad.Echo17Send(Vector2.zero,answer,lb:true);yield return null;}
            yield return Still(.3f);
            bool wheel=!host.Echo17Answered&&!host.Echo17Listens&&host.Asking;
            yield return Card(false);
            game.Echo17CastTap(Key.Digit1);
            yield return Wait(1.2f);
            game.Echo17CastClear();
            bool heldKey=!host.Echo17Answered&&host.Asking;
            Debug.Log("AMHERST echo17 probe: after the held key "+host.Card+", answered "+host.Echo17Answered+", listens "+host.Echo17Listens);
            yield return Keys_(1,Key.Digit1,Key.Digit2);
            yield return Frames(2);
            Line(wheel&&heldKey&&host.Echo17Answered&&!host.Echo17Listens,"only an answer given anew counts, and Not now wins over Yes",
                "held wheel "+wheel+", held key "+heldKey+", both keys: answered "+host.Echo17Answered+", listens "+host.Echo17Listens);
            yield return Card(true);
            yield return Wheel(answer);
            yield return Wait(.2f);
            Line(host.Echo17Listens,"a wheel opened on the card says yes",host.Card);

            // 2. The postcard's clean frame has no sign, so no open microphone.
            yield return Wait(.5f);
            bool was=fake.open;int clean=0,openClean=0;
            var shot=Pad16Host.Echo17Aim(5,8,false);
            for(float t=0;t<1.2f;t+=step){
                if(t<.35f)pad.Echo17Send(Vector2.zero,shot,lb:true);else pad.Echo17Send(Vector2.zero,Vector2.zero);
                yield return null;
                bool bare=game.Events16Clean;           // the postcard takes it back when the frame ends
                yield return new WaitForEndOfFrame();
                if(bare){clean++;if(fake.open)openClean++;}
            }
            yield return Wait(.3f);
            Line(was&&clean>0&&openClean==0&&fake.open&&host.SignShown,"no open microphone in a postcard's frame","open before "+was+", clean frames "+clean+", of them open "+openClean+", open after "+fake.open);

            // 3. Another window takes the focus; then the encounter ends by running away.
            yield return Until(()=>!host.Voice.isPlaying,12);
            fake.Say(Echo17FakeMic.Talk(1.2f,.2f,2));
            yield return Wait(.6f);
            var piece=host.Ears.Count>0?host.Ears.Piece(0):null;
            yield return Until(()=>host.CopyPlaying,14);
            bool playing=host.CopyPlaying;
            var sound=host.LastSound;
            host.Echo17Silence();      // what losing the focus calls
            Line(playing&&!host.Voice.isPlaying&&host.Ears.Count==0&&Zero(piece)&&Zero(sound),"losing the focus: the copy stops and everything is wiped",
                "was playing "+playing+", pieces "+host.Ears.Count);
            yield return Wait(.3f);
            yield return Until(()=>!host.Voice.isPlaying,12);
            fake.Say(Echo17FakeMic.Talk(1.4f,.2f,6));
            yield return Wait(.6f);
            piece=host.Ears.Count>0?host.Ears.Piece(0):null;
            game.Pad16JumpTo(host.VoiceAt+new Vector2(135,0),0);
            yield return Wait(.5f);
            Line(piece!=null&&host.Ended=="ran away"&&host.Ears.Count==0&&Zero(piece)&&!host.CopyPlaying&&host.LastSound!=null&&host.LastSound.Length>25000,
                "after the encounter nothing of the player's is kept or played: the laugh is made",
                "ended "+host.Ended+", pieces "+host.Ears.Count+", copy playing "+host.CopyPlaying+", laugh "+(host.LastSound!=null?host.LastSound.Length:0)+" samples");
            yield return Home();

            // 5. Half a save.
            host.probeHold=true;
            yield return Wait(.3f);
            int before=fake.asked;
            host.Echo17Load("{\"micYes\":true,\"spent\":-1}");host.Again();
            yield return Wait(1.5f);
            Line(!host.Echo17Listens&&!fake.open&&fake.asked==before,"a yes without an answered question does not open the microphone","listens "+host.Echo17Listens+", tried "+(fake.asked-before));

            // 6. A device that does not start, and one that stands still.
            host.Forget();host.Echo17Listen(true);fake.works=false;before=fake.asked;host.Again();
            for(float t=0;t<2;t+=step){host.ProbeSoon();yield return null;}
            int tried=fake.asked-before;
            fake.works=true;
            for(float t=0;t<.5f;t+=step){host.ProbeSoon();yield return null;}
            bool off=!fake.open&&fake.asked-before==tried;
            host.Echo17Switch();host.Echo17Switch();
            yield return Wait(.5f);
            bool back=fake.open;
            fake.stalled=true;
            yield return Wait(4.5f);
            bool noticed=!fake.open&&!host.Listening;
            fake.stalled=false;
            Line(tried==3&&off&&back&&noticed,"three tries, then off until switched on; a standing position counts as lost",
                "tried "+tried+", stayed off "+off+", on again by the row "+back+", standing still noticed "+noticed);

            // 8. Placed is not met.
            yield return Card(true);
            bool unused=host.Spent<0;
            int job=game.Echo17ProbeMission();
            yield return Wait(.5f);
            bool still_=job>=0&&host.Stage==Echo17Stage.Off&&host.Spent<0;
            game.Echo17ProbeQuit();
            yield return Card(true);
            host.Echo17Listen(false);
            Line(unused&&still_&&host.Spent>=0,"the night counts only once the two have met","at the call "+unused+", after a job took over "+still_+", after the answer "+host.Spent.ToString("0.0"));

            // 7. An error in the screen text.
            host.probeHold=true;host.Forget();host.Echo17Listen(true);host.probeHold=false;
            yield return Until(()=>host.Stage==Echo17Stage.Calling,8);
            yield return Wait(.5f);
            host.probeBreakDraw=true;
            yield return Frames(4);
            bool screen=host.Faulted&&!fake.open&&host.Stage==Echo17Stage.Off;
            host.ProbeRevive();
            // And one in the row under the pause card.
            host.Forget();host.Echo17Listen(true);host.probeHold=true;
            for(float t=0;t<.15f;t+=step){pad.Echo17Send(Vector2.zero,Vector2.zero,menu:true);yield return null;}
            yield return Still(.5f);
            yield return RowHot();
            bool hot=game.Echo17Hot=="ON";
            host.probeBreakSave=true;
            for(float t=0;t<.1f;t+=step){pad.Echo17Send(Vector2.zero,Vector2.zero,south:true);yield return null;}
            yield return Still(.3f);
            bool row=hot&&host.Faulted&&Valley.Page==3;
            host.ProbeRevive();
            game.Pad16Page=0;
            yield return Wait(.5f);
            Line(screen&&row,"an error in its texts or its pause row switches the Echo off and no more","texts "+screen+", row "+row+" (reached "+hot+")");
            host.probeHold=true;host.Forget();
        }
        IEnumerator RowHot(){
            // Journal lines up with the center column up through Graphics to the microphone.
            for(int i=0;i<16&&game.I2FocusedMenuButton!="echo-mic";i++){
                var from=game.I2FocusedMenuButton;
                float right=from=="resume"?1:from=="quit"||from=="leave"||from=="opening"?-1:0;
                for(float t=0;t<.1f;t+=step){pad.Echo17Send(Vector2.zero,Vector2.zero,dx:right,dy:right==0?1:0);yield return null;}
                yield return Still(.12f);
                if(from!=null&&game.I2FocusedMenuButton==from)break;
            }
        }

        IEnumerator Mouse_(){
            host.Forget();host.probeHold=false;
            yield return Until(()=>host.Stage==Echo17Stage.Calling&&host.Asking,8);
            yield return Frames(3);
            Line(host.Asking&&host.YesBox.width>0,"the card is up for the mouse",host.Card);
            var yes=host.YesBox.center;var no=host.NoBox.center;var far=new Vector2(40/host.BoxScale,0);
            Line(yes!=no&&Click(0,yes,yes),"a click in the card's first moment answers nothing");
            yield return Wait(.8f);
            Line(Click(1,yes,yes)&&Click(1,no,no)&&Click(2,yes,yes),"the right and middle buttons answer nothing");
            Line(Click(0,yes,yes+far)&&Click(1,yes,yes+far),"a drag that starts on Yes answers nothing");
            Line(Click(0,yes-far,yes),"a drag that ends on Yes answers nothing");
            host.Clicked(EventType.MouseDown,0,yes);host.Clicked(EventType.MouseDrag,0,yes+far);host.Clicked(EventType.MouseDrag,0,yes);host.Clicked(EventType.MouseUp,0,yes);
            Line(!host.Echo17Answered,"nor one that leaves Yes and comes back");
            Line(Click(0,no,no+far)&&Click(0,no-far,no)&&Click(0,yes,no),"and the same for Not now");
            Click(0,no,no);
            Line(host.Echo17Answered&&!host.Echo17Listens,"a left click on Not now answers no",host.Card);
            host.Forget();
            yield return Until(()=>host.Stage==Echo17Stage.Calling&&host.Asking,8);
            yield return Wait(.8f);
            Click(0,host.YesBox.center,host.YesBox.center+new Vector2(5/host.BoxScale,0));
            Line(host.Echo17Listens,"a left click on Yes answers yes",host.Card);
            host.Forget();
            yield return Wait(.3f);
        }

        // What the search leaves for the garbage collector.
        void Garbage(){
            Func<long> meter=GC.GetAllocatedBytesForCurrentThread;
            string by="thread";
            long a=meter();var probe_=new byte[10000];long saw=meter()-a;
            if(saw<10000){meter=()=>GC.GetTotalMemory(false);by="heap";a=meter();probe_=new byte[100000];saw=meter()-a;}
            long left=host.ProbeGarbage(meter,200,out int done);
            Line(saw>0&&probe_.Length>0&&done>=40&&left<=done*64L,"the search leaves next to no garbage",left+" B over "+done+" calls, measured by the "+by+" meter, which saw "+saw);
        }

        IEnumerator Run(){
            int seed=Environment.TickCount;
            var args=Environment.GetCommandLineArgs();
            for(int i=0;i+1<args.Length;i++)if(args[i]=="-echo17Seed"&&int.TryParse(args[i+1],out int given))seed=given;
            UnityEngine.Random.InitState(seed);
            Debug.Log("AMHERST echo17 probe: seed "+seed);
            pad.Echo17Arm();
            yield return Wait(.5f);
            yield return Until(()=>game.Pad16Queued==0,40);
            if(game.Pad16Page!=0){game.Pad16Page=0;yield return Wait(.3f);}
            host.probeHold=true;
            Line(host.mic==null&&Echo17RealMic.Opened==0,"a test has no real microphone",Echo17RealMic.Opened+" opened");
            bool Start(string flags,bool testing,out bool probing)=>Echo17Host.Wanted(f=>flags.Contains(f+" "),testing,false,out probing);
            Line(Start("-echo17Probe ",false,out bool p1)&&!p1&&Start("-echo17Probe ",true,out bool p2)&&p2,"the self-test runs only under -amherstTest");
            Line(!Start("-coop16Server ",false,out _)&&!Start("-coop16ServerProbe ",false,out _)&&!Start("-coop16Server -echo17Probe ",true,out _)&&Start("",false,out _),"a dedicated server never has the Echo");
            Ears();
            Sound();
            string prefsBefore=Homecoming.U4Save.Get("amherst.echo.v1");
            var before=Files();

            // A dry, quiet spot by Puffer's Pond.
            var pond=game.TownData.stops[1].position;
            game.Pad16JumpTo(pond,0);
            yield return Wait(1);
            yield return Until(()=>game.Pad16Queued==0,40);
            home=pond;bool found=false;int most=-1;
            for(int r=0;r<18;r++)for(int k=0;k<16;k++){
                var p=pond+WorldData.Direction(k*Mathf.PI/8)*r*9;
                if(!(game.Echo17Ground(p)&&game.Echo17Ground(p+new Vector2(3,0))&&game.Echo17Ground(p-new Vector2(3,0))&&game.Echo17Lonely(p)))continue;
                int trees=0;
                for(int i=0;i<24;i++){
                    var q=p+WorldData.Direction(i*Mathf.PI/12)*(i%2==0?22:36);
                    if(game.Echo17Ground(q)&&game.Echo17Trees(q))trees++;
                }
                if(trees>most){most=trees;home=p;found=true;}
            }
            yield return Home();
            Line(found&&game.Events16Afoot&&game.Echo17Lonely(game.Events16Player),"on foot at a lonely spot by the pond",home.ToString());
            Line(!game.Echo17Lonely(new Vector2(-380,1560)),"downtown is not a lonely spot");

            // Never by day, never during a mission.
            host.Forget();host.mic=fake;host.probeHold=false;
            yield return Night(13,0);
            yield return Wait(2.5f);
            Line(host.Stage==Echo17Stage.Off&&!host.Begin(),"never in daylight","hour "+Valley.Hour.ToString("0.0"));
            host.probeHold=true;
            yield return Night(23,0);
            int mission=game.Echo17ProbeMission();
            yield return Wait(.3f);
            host.probeHold=false;
            yield return Wait(2);
            Line(mission>=0&&host.Stage==Echo17Stage.Off&&!host.Begin(),"never during a mission","mission "+mission);
            host.probeHold=true;
            game.Echo17ProbeQuit();
            yield return Wait(.5f);

            // ---- the question and the other cards that take 1 and 2 ----
            Line(!Echo17Host.Echo17OldSave("{\"asked\":true,\"listens\":true,\"met\":true}"),"a yes saved by an earlier build does not count");
            host.Forget();host.probeHold=false;
            yield return Until(()=>host.Stage==Echo17Stage.Calling,8);
            game.Echo17CastTap(Key.Digit1);
            yield return Wait(.15f);
            game.Echo17CastClear();
            Line(host.Asking&&!host.Echo17Listens&&!host.Echo17Answered,"a key in the first moment of the question answers nothing","asking "+host.Asking+", listens "+host.Echo17Listens);
            for(int key=1;key<=2;key++){
                if(key==2){host.Again();yield return Until(()=>host.Stage==Echo17Stage.Calling,8);}
                yield return Wait(.8f);
                Line(host.Asking,"the question is up before offer "+key,host.Asking.ToString());
                int offer=game.Echo17ProbeOffer();
                yield return Wait(.8f);
                Line(offer>=0&&!host.Asking,"a job offer takes the question away","offer "+offer+", asking "+host.Asking);
                // 1 by the pad's wheel, 2 by its key.
                if(key==1)yield return Wheel(Pad16Host.Echo17Aim(8,Pad16.Skills?13:12,true));
                else{game.Echo17CastTap(Key.Digit2);yield return null;yield return null;game.Echo17CastClear();}
                yield return Wait(.3f);
                if(key==1)Line(game.Events16MissionBusy,"1 starts the job",game.Events16MissionBusy.ToString());
                else Line(!game.Echo17OtherQuestion&&!game.Events16MissionBusy,"2 declines the job",game.Echo17OtherQuestion.ToString());
                Line(!host.Echo17Listens&&!host.Echo17Answered&&!host.Listening&&fake.starts==0,"and says nothing about the microphone, "+key,
                    "listens "+host.Echo17Listens+", answered "+host.Echo17Answered);
                game.Echo17ProbeQuit();
                yield return Wait(.3f);
            }
            host.Again();
            yield return Until(()=>host.Stage==Echo17Stage.Calling,8);
            Line(host.Asking,"asked again at the next encounter",host.Asking.ToString());
            host.Echo17Listen(false);host.Echo17Switch();
            Line(!host.Echo17Listens&&!host.Echo17Answered,"the pause row cannot say yes for the player","listens "+host.Echo17Listens+", will ask "+!host.Echo17Answered);
            host.probeHold=true;host.Again();
            foreach(var road in new[]{home,game.TownData.stops[1].position}){
                var on=game.Echo17ProbeOnRoad(road);
                Line(!game.Echo17Ground(on),"the carriageway is no place to stand",on.ToString());
            }

            yield return Mouse_();
            host.probeHold=true;host.Again();
            Garbage();

            // ---- course 1: fog, a microphone, the camera ----
            yield return Night(14,3);
            // First that the label is there to be seen when nothing is going on, so that hiding it means something:
            // on foot a little way up from South Beach, looking at it.
            var beach=new Vector2(-179,-2921);
            for(int k=0;k<16&&labelsSeen==0;k++){
                var near=beach+WorldData.Direction(k*Mathf.PI/8)*30;
                if(!game.Echo17Ground(near))continue;
                game.Pad16JumpTo(near,WorldData.Heading(beach-near));
                yield return Wait(.4f);
                game.Events16OnFoot();
                yield return Until(()=>game.Pad16Queued==0,20);
                game.Pad16Face(WorldData.Heading(beach-game.Events16Player));
                yield return Wait(1);
                yield return new WaitForEndOfFrame();
                var early=ScreenCapture.CaptureScreenshotAsTexture();
                if(LabelDrawn(early)){labelsSeen++;Keep(early,"label-before");}
                Destroy(early);
            }
            yield return Home();
            host.Forget();host.probeHold=false;
            yield return Until(()=>host.Stage!=Echo17Stage.Off,8);
            Line(host.Asking,"the question at the first meeting",host.Asking.ToString());
            Line(!host.Listening&&fake.starts==0,"no listening before a yes",fake.starts+" starts");
            Line(!Valley.Paused,"the question does not stop the world",Valley.Paused.ToString());
            yield return Wait(.8f);
            yield return Picture("question");
            yield return Wheel(Pad16Host.Echo17Aim(8,Pad16.Skills?13:12,true));
            yield return Wait(.4f);
            Line(!host.Asking&&host.Echo17Listens&&host.Listening&&fake.open,"yes by the wheel starts listening",host.Echo17Listens+" "+host.Listening);
            yield return Picture("listening");
            yield return Until(()=>!host.Voice.isPlaying,12);
            var spoken=Echo17FakeMic.Talk(1.5f,.2f,4);
            fake.Say(spoken);
            yield return Wait(.6f);
            Line(host.Ears.Count==1,"a sentence is remembered",host.Ears.Count+" pieces");
            var marker=host.Ears.Count>0?(float[])host.Ears.Piece(0).Clone():new float[0];
            var held=host.Ears.Count>0?host.Ears.Piece(0):null;
            yield return Find("photo course:");
            var voice=host.Voice;
            Line(voice!=null&&voice.spatialBlend==1&&voice.volume<=.9f&&host.Spoke>0,"the voice comes from a place",
                "spatial "+voice.spatialBlend+", volume "+voice.volume+", said "+host.Spoke);
            var me=game.Events16Player;
            Line(Off(host.BackFace,WorldData.Heading(me-host.FigureAt))>140,"its back is turned",Off(host.BackFace,WorldData.Heading(me-host.FigureAt)).ToString("0")+" deg");
            var behind=host.FigureAt-WorldData.Direction(host.BackFace)*11.5f;
            if(game.Echo17Ground(behind)){game.Pad16JumpTo(behind,host.BackFace);yield return Wait(.3f);}
            game.Pad16Face(WorldData.Heading(host.FigureAt-game.Events16Player)+.16f);
            yield return Wait(1.8f);
            yield return Picture("behind");
            host.probePose=true;         // however long the pictures take on a busy PC
            yield return Turn("photo course:");
            yield return Wait(2.2f);
            float gap=Vector2.Distance(game.Events16Player,host.FigureAt);
            Line(Off(host.FigureFace,WorldData.Heading(game.Events16Player-host.FigureAt))<35,"face to face",
                Off(host.FigureFace,WorldData.Heading(game.Events16Player-host.FigureAt)).ToString("0")+" deg, "+gap.ToString("0.0")+" m");
            Line(host.Hint.Length>0&&host.Hint.Contains("Postcard"),"a hint in the pad's words",host.Hint);
            // As the player arrives, the camera untouched: it stands beside the player's back, not behind it.
            yield return Measure("seen-arrived");
            Line(seenShare>=.7f,"seen as the player arrives",Seen_());
            Line(host.Lamps==0,"by day and in fog no light of its own",host.Lamps.ToString("0.00"));
            game.Pad16Face(WorldData.Heading(host.FigureAt-game.Events16Player)+.2f);
            yield return Wait(1.2f);
            string wait=host.StepWait;
            yield return Picture("face-to-face");
            yield return Measure("seen-face");
            Line(seenShare>=.7f,"seen face to face",Seen_()+(seenShare<.7f?" "+wait:""));
            yield return Wheel(Pad16Host.Echo17Aim(2,8,false));      // first person, for a clear look
            game.Pad16Face(WorldData.Heading(host.FigureAt-game.Events16Player));
            yield return Wait(.6f);
            yield return Picture("face-to-face-near");
            // Looking straight at it in third person: it steps out from behind the player's back.
            yield return Wheel(Pad16Host.Echo17Aim(2,8,false));
            game.Pad16Face(WorldData.Heading(host.FigureAt-game.Events16Player));
            yield return Wait(.15f);
            var shyFrom=host.FigureAt;
            float behindBack=host.Echo17Beside(shyFrom);
            yield return Wait(1.85f);
            yield return Measure("seen-straight");
            Line(seenShare>=.6f,"looked at straight, it shows beside the player's back",Seen_()+", beside the body "+behindBack.ToString("0.00")+" then "+host.Echo17Beside(host.FigureAt).ToString("0.00")+", stepped "+Vector2.Distance(shyFrom,host.FigureAt).ToString("0.00")+" m, "+host.Drifts+" steps");
            var there=host.FigureAt;
            yield return Wait(1);
            Line(host.DriftFar<=2.5f&&(host.FigureAt-there).magnitude<.15f,"and then stays, within 2.5 m of where it stood","farthest "+host.DriftFar.ToString("0.00")+" m, moved since "+(host.FigureAt-there).magnitude.ToString("0.00")+" m");
            yield return Wheel(Pad16Host.Echo17Aim(2,8,false));
            yield return Measure("seen-eyes");
            Line(seenShare>=.7f,"seen through the player's own eyes",Seen_());
            yield return Wheel(Pad16Host.Echo17Aim(2,8,false));

            // A second late, and as in a mirror: a step to the side and back.
            yield return Mirroring();

            // A window over the screen: it is not a picture, and the microphone is let go.
            yield return Wait(.3f);
            Line(fake.open&&host.SignShown,"open, with its sign on the screen","open "+fake.open+", sign "+host.SignShown);
            game.Window16Open(null);
            yield return Wait(.6f);
            Line(host.Stage==Echo17Stage.Facing&&host.Ended=="","a window in front of it does not solve it",host.Stage+" "+host.Ended);
            Line(!fake.open&&!host.Listening,"a window releases the microphone","open "+fake.open);
            game.Window16Close();
            yield return Wait(.6f);
            Line(fake.open&&host.SignShown,"and it is open again afterwards","open "+fake.open);

            // The device goes away in the middle of a sentence.
            yield return Until(()=>!host.Voice.isPlaying,12);
            float before0=0;for(int i=0;i<host.Ears.Count;i++)before0+=host.Ears.Seconds(i);      // finished pieces may stay behind a window
            fake.Say(Echo17FakeMic.Talk(3,.2f,5,.3f));
            yield return Until(()=>host.Ears.Speaking,2);
            bool mid=host.Ears.Speaking;
            game.Window16Open(null);
            yield return Wait(.4f);
            float finished=0;for(int i=0;i<host.Ears.Count;i++)finished+=host.Ears.Seconds(i);
            Line(mid&&!host.Ears.Speaking&&Mathf.Abs(host.Ears.Held-finished)<.001f&&finished<=before0+.01f&&!fake.open,"released in mid-sentence, nothing unfinished stays","was speaking "+mid+", held "+before0.ToString("0.00")+" then "+host.Ears.Held.ToString("0.00")+" s");
            game.Window16Close();
            fake.waiting.Clear();
            yield return Wait(.6f);

            yield return Until(()=>!host.Voice.isPlaying,12);
            fake.Say(Echo17FakeMic.Talk(1.2f,.2f,3));
            yield return Wait(.6f);
            int held0=host.Ears.Count;
            var kept0=held0>0?host.Ears.Piece(0):null;
            fake.Say(Echo17FakeMic.Talk(3,.2f,5,.3f));
            yield return Until(()=>host.Ears.Speaking,2);
            bool spoke0=host.Ears.Speaking;
            fake.lost=true;
            yield return Wait(.3f);
            Line(spoke0&&!host.Ears.Speaking&&!host.Listening&&!fake.open&&!host.SignShown&&held0>0&&host.Ears.Count==0&&host.Ears.Held==0&&Zero(kept0)&&!host.CopyPlaying,"a lost microphone is noticed and nothing it heard is kept",
                "was speaking "+spoke0+", speaking "+host.Ears.Speaking+", listening "+host.Listening+", sign "+host.SignShown+", pieces "+held0+" then "+host.Ears.Count);
            fake.lost=false;
            yield return Until(()=>fake.open,14);
            Line(fake.open&&host.Listening,"and tried again","open "+fake.open);

            // Another character while it stands there.
            game.Echo17Choose(1);
            yield return Wait(.6f);
            Line(host.FigureShown&&game.Echo17SameLook(),"the double changes with the player",host.Stage.ToString());
            game.Echo17Choose(0);
            yield return Wait(.6f);

            yield return OntoRoad();

            yield return Until(()=>!host.Voice.isPlaying,12);
            int cash=game.StreetCash,rep=events.Events16RepNow;
            game.Pad16Face(WorldData.Heading(host.FigureAt-game.Events16Player));
            yield return Wait(.9f);
            yield return Wheel(Pad16Host.Echo17Aim(5,8,false));
            yield return Wait(.5f);
            host.probePose=false;
            Line(host.Ended=="photographed","the postcard camera solves it",host.Ended);
            Line(game.StreetCash-cash>=22&&events.Events16RepNow==rep+8,"money and reputation","$"+(game.StreetCash-cash)+", rep +"+(events.Events16RepNow-rep));
            Line(!host.FigureShown,"gone",host.Stage.ToString());
            Line(game.Echo17OffRoad(host.KeepAt),"the cassette is off the road",game.Echo17Road(host.KeepAt).ToString("0.0")+" m from the edge");
            yield return Until(()=>host.Stage==Echo17Stage.Keepsake,4);
            Line(!Echo17Host.Staged,"with the figure gone nothing is held back",host.Stage.ToString());
            bool wiped=true;if(held!=null)foreach(var v in held)if(v!=0)wiped=false;
            Line(host.Ears.Count==0&&wiped&&!fake.open&&!host.Listening,"afterwards nothing is kept and the microphone is free",
                host.Ears.Count+" pieces, open "+fake.open);
            game.Pad16Face(WorldData.Heading(host.KeepAt-game.Events16Player)+.15f);
            yield return Wait(1.2f);
            yield return Picture("reward");
            yield return Walk(host.KeepAt,2.6f);
            var foot=game.TownData.World(host.KeepAt,game.Echo17Lift(host.KeepAt));
            var side=game.TownData.World(game.Events16Player,game.Echo17Lift(game.Events16Player))-foot;side.y=0;
            game.HoldCamera(foot+side.normalized*.75f+Vector3.up*.6f,foot,45);
            yield return Wait(.6f);
            yield return Picture("cassette");
            game.ReleaseCamera();
            yield return Walk(host.KeepAt,1.2f);
            yield return Wait(.5f);
            Line(host.Kept==1,"something small to keep",host.Kept+" kept");
            yield return Picture("kept");
            yield return Wait(5.5f);
            Line(host.Stage==Echo17Stage.Off,"over",host.Stage.ToString());
            yield return Home();
            yield return Wait(2);
            Line(host.Stage==Echo17Stage.Off&&!host.Begin(),"not twice in one night","spent "+host.Spent.ToString("0.0"));

            // ---- course 2: night, no microphone, standing still ----
            host.probeHold=true;
            yield return Night(4,0);
            yield return Night(6,0);
            yield return Night(23,0);
            Line(host.Spent<0,"a new night after five",host.Spent.ToString("0.0"));
            host.Forget();fake.works=false;host.probeHold=false;
            yield return Find("standing course:");
            Line(host.Asking,"asked again when never answered");
            yield return Wheel(Pad16Host.Echo17Aim(8,Pad16.Skills?13:12,true));
            Line(host.Echo17Listens&&!host.Listening,"yes, but no microphone: quietly without",host.Listening.ToString());
            host.probePose=true;
            // Farther off first, its back still turned: a person at twelve metres.
            yield return Walk(host.FigureAt,11.6f);
            game.Pad16Face(WorldData.Heading(host.FigureAt-game.Events16Player)+.2f);
            yield return Wait(1.5f);
            yield return Measure("seen-night-far");
            Line(seenShare>=.7f&&seenContrast>=NightDifference,"seen at night from about twelve metres",Seen_()+", difference "+seenContrast.ToString("0.0"));
            yield return Turn("standing course:");
            yield return Wait(2);
            yield return Measure("seen-night");
            Line(seenShare>=.7f,"seen at night",Seen_());
            Line(host.Lamps>0&&seenLit>=LampsAdd,"in the dark it has a pale light of its own","lamps "+host.Lamps.ToString("0.00")+", they make the figure "+seenLit.ToString("0.0")+" of 255 brighter");
            Line(seenContrast>=NightDifference&&seenContrast>seenAround*2,"at night it stands out from what is behind it",
                "difference "+seenContrast.ToString("0.0")+" of 255, figure "+seenFigure.ToString("0.0")+" against "+seenBehind.ToString("0.0")+", beside it "+seenAround.ToString("0.0"));
            yield return Until(()=>host.Line.Length>0,8);
            Line(host.Line.StartsWith("“",StringComparison.Ordinal)&&host.LineSamples>1,"the last line in quotes, with a sound",host.Line+" samples="+host.LineSamples);
            yield return Picture("night");
            host.probePose=false;
            yield return Until(()=>host.Ended.Length>0,14);
            Line(host.Ended=="stood still","standing still and silent solves it",host.Ended);
            yield return Wait(3);

            // ---- course 3: switched off in the middle, then running away ----
            host.probeHold=true;fake.works=true;
            yield return Home();
            host.Forget();host.probeHold=false;
            yield return Until(()=>host.Stage!=Echo17Stage.Off,8);
            host.Echo17Listen(true);
            int soFar=host.Spoke;      // speak in the quiet after its next sound, not into the start of it
            yield return Until(()=>host.Spoke>soFar&&!host.Voice.isPlaying,14);
            fake.Say(Echo17FakeMic.Talk(1.2f,.2f,6));
            yield return Wait(.5f);
            held=host.Ears.Count>0?host.Ears.Piece(0):null;
            Line(host.Ears.Count==1&&fake.open,"listening again",host.Ears.Count+" pieces, open "+fake.open+", listening "+host.Listening+", own voice "+host.Voice.isPlaying+", waiting "+fake.waiting.Count+", speaking "+host.Ears.Speaking+", stage "+host.Stage+", page "+Valley.Page+", starts "+fake.starts);

            // The row under the pause card, by pad only; also with the phone's errands out of order.
            yield return Until(()=>host.Voice.isPlaying,14);
            bool playing=host.Voice.isPlaying,was0=host.Voice.mute;
            game.Echo17CastTap(Key.V);yield return null;game.Echo17CastClear();
            yield return Frames(2);
            bool muted=host.Voice.mute;
            game.Echo17CastTap(Key.V);yield return null;game.Echo17CastClear();
            yield return Frames(2);
            Line(playing&&!was0&&muted&&!host.Voice.mute,"mute acts at once on a line that plays","playing "+playing+", muted "+was0+" "+muted+" "+host.Voice.mute);
            yield return Until(()=>host.Voice.isPlaying,14);
            playing=host.Voice.isPlaying;
            Valley.Disable(Valley.Sys.Errands,"echo probe");
            for(float t=0;t<.15f;t+=step){pad.Echo17Send(Vector2.zero,Vector2.zero,menu:true);yield return null;}
            yield return Still(.5f);
            Line(Valley.Page==3&&!fake.open,"the pause card releases the microphone","page "+Valley.Page+", open "+fake.open);
            Line(playing&&host.Voice.mute,"and the pause card silences a line that plays","playing "+playing+", muted "+host.Voice.mute);
            yield return RowHot();
            yield return Picture("pause-row");
            bool onRow=game.Echo17Hot=="ON";
            Line(onRow,"the pad reaches the Echo listens row",game.I2FocusedMenuButton+" "+game.Echo17Hot);
            if(onRow){
                for(float t=0;t<.1f;t+=step){pad.Echo17Send(Vector2.zero,Vector2.zero,south:true);yield return null;}
                yield return Still(.3f);
            }else host.Echo17Listen(false);
            wiped=true;if(held!=null)foreach(var v in held)if(v!=0)wiped=false;
            Line(!host.Echo17Listens&&host.Ears.Count==0&&wiped&&!fake.open,"switched off: all pieces cleared, device released",
                host.Ears.Count+" pieces, open "+fake.open+", stops "+fake.stops);
            game.Pad16Page=0;
            yield return Wait(.5f);
            yield return Find("running course:");
            yield return Turn("running course:");
            cash=game.StreetCash;rep=events.Events16RepNow;int said=host.Spoke;
            game.Pad16JumpTo(host.FigureAt+new Vector2(135,0),0);
            yield return Wait(.4f);
            Line(host.Ended=="ran away"&&host.Stage==Echo17Stage.Off&&!host.FigureShown,"running away ends it",host.Ended);
            Line(game.StreetCash==cash&&events.Events16RepNow==rep,"with no reward",(game.StreetCash-cash)+" "+(events.Events16RepNow-rep));
            Line(host.LastSound!=null&&host.LastSound.Length>8000&&Echo17Sound.Rms(host.LastSound)<=Echo17Sound.Loudness+.002f,"and it laughs, quietly",
                host.LastSound!=null?(host.LastSound.Length/16000f).ToString("0.00")+" s, rms "+Echo17Sound.Rms(host.LastSound).ToString("0.000"):"none");

            // ---- course 4: attacking ----
            host.probeHold=true;
            yield return Home();
            host.Forget();host.probeHold=false;
            yield return Find("attack course:");
            yield return Turn("attack course:");
            cash=game.StreetCash;
            // Under -amherstTest the game takes a punch from its test key only (Street13Fight), so it is given both.
            for(int i=0;i<6&&host.Stage==Echo17Stage.Facing;i++){
                if(Vector2.Distance(game.Events16Player,host.FigureAt)>3.2f)yield return Walk(host.FigureAt,3,8);
                pad.Echo17Send(Stick(host.FigureAt)*.3f,Vector2.zero);
                yield return Wait(.15f);
                game.Echo17CastTap(UnityEngine.InputSystem.Key.Z);
                yield return West();
                game.Echo17CastClear();
                yield return Wait(.3f);
            }
            Line(host.Ended=="attacked"&&game.StreetCash<=cash,"hitting it ends it with no reward",host.Ended);

            // ---- course 5: driving off ----
            host.probeHold=true;
            yield return Wait(1);
            yield return Home();
            host.Forget();host.probeHold=false;
            yield return Find("driving course:");
            cash=game.StreetCash;
            game.Events16Board();
            yield return Wait(.3f);
            if(game.Events16Walking){game.Teleport(game.Events16Player,game.Events16Heading);yield return Wait(.3f);}
            // It stands between trees here. Against one, turn away as a driver would.
            for(int way=0;way<10&&host.Stage!=Echo17Stage.Off;way++){
                var stood=game.Events16Player;
                for(float t=0;t<3&&host.Stage!=Echo17Stage.Off;t+=step){pad.Echo17Send(Vector2.zero,Vector2.zero,rt:1);yield return null;}
                if(host.Stage==Echo17Stage.Off)break;
                Debug.Log($"AMHERST echo17 probe: car stuck at {stood}, moved {(game.Events16Player-stood).magnitude:F1} m, walking {game.Events16Walking}, heading {game.Events16Heading:F2}, speed {game.Events16Speed:F1}");
                yield return Still(.2f);
                game.Teleport(game.Events16Player,game.Events16Heading+1.75f);yield return Wait(.3f);
            }
            yield return Still(.3f);
            Line(host.Ended=="drove off"&&game.StreetCash==cash,"driving off ends it with no reward",host.Ended+", speed "+game.Events16Speed.ToString("0.0"));

            // ---- the figure looks like whoever is played ----
            host.probeHold=true;
            yield return Home();
            var stage=new GameObject("echo look").transform;
            var looks=new HashSet<Mesh>();int same=0,count=game.Echo17Travelers;
            for(int i=0;i<count;i++){
                game.Echo17Choose(i);
                yield return Wait(.3f);
                var body=game.Echo17Figure(stage);
                if(game.Echo17SameLook())same++;
                if(body!=null)looks.Add(body.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh);
                yield return null;
            }
            game.Echo17FigureDrop();Destroy(stage.gameObject);game.Echo17Choose(0);
            Line(count>=3&&same==count&&looks.Count>=3,"looks like the character played",same+" of "+count+" the same, "+looks.Count+" different bodies");

            // ---- nothing on disk ----
            var after=Files();
            int added=0,holding=0;long grown=0;
            var asFloat=new byte[64*4];var asShort=new byte[64*2];
            int from=marker.Length/2;
            for(int i=0;i<64&&marker.Length>200;i++){
                Buffer.BlockCopy(BitConverter.GetBytes(marker[from+i]),0,asFloat,i*4,4);
                Buffer.BlockCopy(BitConverter.GetBytes((short)(marker[from+i]*32767)),0,asShort,i*2,2);
            }
            foreach(var file in after){
                before.TryGetValue(file.Key,out long was);
                string ext=Path.GetExtension(file.Key).ToLowerInvariant();
                if(file.Value<=was)continue;
                if(ext!=".png"&&ext!=".log"){added++;grown+=file.Value-was;Debug.Log("AMHERST echo17 probe: file grew "+Path.GetFileName(file.Key)+" +"+(file.Value-was));}
                if(ext==".wav"||ext==".ogg"||ext==".raw"||ext==".pcm"){holding++;continue;}
                try{
                    using var stream=new FileStream(file.Key,FileMode.Open,FileAccess.Read,FileShare.ReadWrite);
                    var bytes=new byte[stream.Length];int read=0,n;
                    while((n=stream.Read(bytes,read,bytes.Length-read))>0)read+=n;
                    if(Holds(bytes,asFloat)||Holds(bytes,asShort))holding++;
                }catch(Exception e){Debug.Log("AMHERST echo17 probe: unread "+Path.GetFileName(file.Key)+" "+e.GetType().Name);}
            }
            Line(marker.Length>200&&holding==0,"no file grew by audio data",before.Count+" files before, "+after.Count+" after, "+added+" other than pictures and logs grew by "+grown+" B, "+holding+" with sound");
            Line(Homecoming.U4Save.Get("amherst.echo.v1")==prefsBefore,"no Echo progress written by a test");
            Line(labelsOver==0&&labelsSeen>0,"no label or card over the figure","in "+labelsOver+" measured pictures; before the encounter one was there: "+(labelsSeen>0));
            // Judged by the spread, not by one stall of the PC: a step that has become slow is slow every time.
            string slow="",table="";
            var slices=host.Costs.TryGetValue("slice",out var every)?every:new List<float>();
            slices.Sort();
            // The mean without the worst hundredth, which are the PC's stalls.
            int counted=slices.Count-slices.Count/100;float sum=0;for(int i=0;i<counted;i++)sum+=slices[i];
            float mean=sum/Mathf.Max(1,counted);
            foreach(var kind in host.Costs){
                if(kind.Key=="slice")continue;
                var all=kind.Value;all.Sort();
                int over=0,half=0;foreach(var ms in all){if(ms>.3f)over++;if(ms>.5f)half++;}
                table+=kind.Key+" "+all.Count+"x median "+all[all.Count/2].ToString("0.000")+" worst "+all[all.Count-1].ToString("0.000")+", over .3: "+over+", over .5: "+half+"; ";
                if(over>1&&over>all.Count*.2f)slow+=kind.Key+" ";
            }
            Debug.Log("AMHERST echo17 probe: cost by step, ms: "+table);
            Line(slow==""&&mean<.15f&&counted>0,"looking for a place takes no more than half a millisecond of a frame",
                (slow==""?"":"slow: "+slow+", ")+"mean "+mean.ToString("0.000")+" ms without the worst hundredth, "+(host.SliceTotal/Mathf.Max(1,host.Slices)).ToString("0.000")+" with, over "+host.Slices+" frames, worst "+host.WorstSlice.ToString("0.000")+" at "+host.WorstAt+", over 0.5 ms "+host.Over+", of those with a garbage collection "+host.OverWithGc);
            yield return Home();
            yield return Night(23,0);
            yield return Promises();

            Line(Echo17RealMic.Opened==0,"no real microphone was ever opened",Echo17RealMic.Opened+" opened");

            Debug.Log($"AMHERST echo17 probe: {clock:F0} s in the game, {Time.realtimeSinceStartup:F0} s in the world, {Time.frameCount} frames");
            Debug.Log("AMHERST echo17 probe: "+passes+" passed, "+fails+" failed, "+walkJumps+" hops over obstacles");
            Line(fails==0,"echo probe",fails+" failed");
            Application.Quit();
        }
    }

    public sealed partial class Homecoming
    {
        internal void Echo17CastTap(Key key)=>castTaps.Add(key);
        internal void Echo17CastClear()=>castTaps.Clear();
        internal string Echo17Hot {
            get {
                var button=i2Root?.panel?.focusController.focusedElement as UnityEngine.UIElements.Button;
                if(button?.name!="echo-mic")return "";
                return button.text=="ECHO MICROPHONE · ON"?"ON":button.text=="ECHO MICROPHONE · OFF"?"OFF":"";
            }
        }
        internal int Echo17ProbeTrees(Vector2 at){
            if(solid8==null)return 0;
            var found=new Solid8Shape[4096];
            int n=solid8.Query(at,12,found),trees=0;
            for(int i=0;i<n;i++)if(!found[i].dead&&found[i].source==Solid8Source.Tree&&found[i].y1-found[i].y0>3.4f&&(found[i].c-at).sqrMagnitude<=12*12)trees++;
            return trees;
        }
        internal Vector2 Echo17ProbeOnRoad(Vector2 near)=>data.Nearest(town.Tile(near),near).point;
        internal int Echo17ProbeOffer(){
            if(missions13==null||missions13Book==null)return -1;
            for(int i=0;i<missions13Book.Activities.Length;i++)if(missions13.CanStart(i)){Missions13Ask(i);return i;}
            return -1;
        }
        internal int Echo17ProbeMission(){
            if(missions13==null||missions13Book==null)return -1;
            for(int i=0;i<missions13Book.Activities.Length;i++)if(missions13.CanStart(i)&&Missions13Begin(i))return i;
            return -1;
        }
        internal void Echo17ProbeQuit(){
            if(missions13==null)return;
            missions13.Quit();Missions13Drain();Missions13ClearCard();
        }
    }
}
#endif
