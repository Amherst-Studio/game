using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst
{
    // Cabin radio. Starts itself, waits for the game, and never touches MixBus.
    public sealed class Radio15:MonoBehaviour
    {
        const string Radio15Save="amherst.radio.v1";
        const Key Radio15Hold=Key.LeftAlt;
        static Radio15 radio15Live;
        static bool radio15Probing;

        Homecoming radio15Game;
        AudioSource radio15Speaker;
        AudioClip radio15Clip;
        GUIStyle radio15Label;
        Font radio15Normal,radio15Bold;
        Texture2D radio15Dot;
        readonly float[] radio15Clock=new float[Radio15Talk.Radio15Stations];
        int radio15Station;
        int radio15Pick;
        bool radio15On=true,radio15Wheel,radio15Ready,radio15Failed,radio15Logged;
        bool radio15WasCabin,radio15WasHold,radio15WasLeft,radio15WasRight;
        float radio15Fade,radio15Show,radio15Gain,radio15Cut=16000,radio15SaveWait;
        float radio15Scale=1,radio15W=1280,radio15H=720;
        int radio15HeardTrack=-1,radio15HeardStation=-2;
        bool radio15HeardJingle;
        string radio15Title="",radio15Sub="";
        Vector3 radio15CarAt;
        Vector2 radio15LastMap;
        bool radio15HaveMap;
        float radio15WheelScroll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Radio15Boot(){
            if(radio15Live!=null)return;
            bool probe=Valley.Has("-radio15Probe");
            if(!probe&&Valley.Off("radio"))return;
            var go=new GameObject("radio");
            DontDestroyOnLoad(go);
            radio15Live=go.AddComponent<Radio15>();
            radio15Probing=probe;
        }

        void Awake(){
            radio15Normal=Resources.Load<Font>("barlow600");
            radio15Bold=Resources.Load<Font>("barlow800");
            radio15Label=new GUIStyle{clipping=TextClipping.Clip,padding=new RectOffset(),wordWrap=false};
            radio15Dot=Radio15MakeDot();
            Radio15Music.Radio15Ensure();
            Radio15Load();
            if(!radio15Probing){
                Radio15Music.Radio15StartWorker();
                Radio15MakeAudio();
            }
        }

        void Update(){
            if(radio15Failed)return;
            try{Radio15Tick();}
            catch(Exception e){Radio15Fail(e);}
        }

        void OnGUI(){
            if(radio15Failed||Event.current==null||Event.current.type!=EventType.Repaint)return;
            try{Radio15Draw();}
            catch(Exception e){Radio15Fail(e);}
        }

        void OnDestroy(){
            Radio15SaveNow();
            Radio15DropAudio();
            Radio15Music.Radio15StopWorker();
            if(radio15Dot!=null)Destroy(radio15Dot);
            if(radio15Live==this)radio15Live=null;
        }

        void Radio15Tick(){
            if(radio15Probing){Radio15Probe();return;}
            var game=Homecoming.Game;
            if(game==null||!game.Radio15Ready){
                if(radio15Game!=null)Radio15Reset();
                radio15Game=null;
                Radio15Silence();
                return;
            }
            if(radio15Game!=game){radio15Game=game;Radio15Reset();}
            if(!radio15Ready){
                radio15Ready=true;
                if(!radio15Logged){
                    radio15Logged=true;
                    Debug.Log("AMHERST radio ready: 6 stations, "+Radio15Talk.Radio15Tracks+" tracks each");
                }
            }
            float dt=Valley.Paused?0:Valley.Dt;
            if(dt>0){
                for(int i=0;i<radio15Clock.Length;i++){
                    radio15Clock[i]+=dt;
                    float cycle=Radio15Music.Radio15Cycle(i);
                    if(cycle>1&&radio15Clock[i]>=cycle)radio15Clock[i]-=cycle*(float)Math.Floor(radio15Clock[i]/cycle);
                }
            }
            Radio15WatchReset();
            bool cabin=game.Radio15InCabin;
            Vector3 car=game.Radio15CabinPos;
            if(cabin)radio15CarAt=car;
            else if(game.Radio15HasFriend){
                var friend=game.Radio15FriendPos;
                if((friend-Valley.PlayerPos).sqrMagnitude<(radio15CarAt-Valley.PlayerPos).sqrMagnitude)
                    radio15CarAt=friend;
            }else radio15CarAt=Valley.CarPos;
            Radio15Input(game,cabin);
            Radio15Mix(game,cabin,dt);
            Radio15Captions(dt);
            radio15WasCabin=cabin;
            radio15SaveWait-=Valley.RealDt;
            if(radio15SaveWait<=0){radio15SaveWait=12;Radio15SaveNow();}
        }

        void Radio15WatchReset(){
            var map=Valley.PlayerMap;
            if(radio15HaveMap&&(map-radio15LastMap).sqrMagnitude>80*80)Radio15Reset();
            radio15LastMap=map;radio15HaveMap=true;
        }

        void Radio15Reset(){
            radio15Wheel=false;radio15Show=0;radio15Fade=0;
            Radio15Music.Radio15ResetFilter();
            radio15HeardTrack=-1;radio15HeardStation=-2;
        }

        void Radio15Input(Homecoming game,bool cabin){
            radio15Wheel=false;
            if(Pad16.Lost)radio15WasHold=false;      // an unplugged pad did not let go of the wheel: tune nothing
            if(Valley.Testing||Valley.Paused||Valley.Page!=0||game.Radio15Clean)return;
            if(!cabin)return;
            if(game.Radio15PhoneUp||game.Radio15Mask(Radio15Hold))return;
            var keys=Keyboard.current;
            var mouse=Mouse.current;
            bool hold=keys!=null&&(keys[Radio15Hold].isPressed||keys[Key.RightAlt].isPressed)||Pad16.RadioHold;
            if(hold&&!radio15WasHold)radio15Pick=radio15On?radio15Station+1:0;
            radio15Wheel=hold;
            if(hold){
                bool left=keys!=null&&keys[Key.LeftArrow].wasPressedThisFrame||Pad16.RadioLeft;
                bool right=keys!=null&&keys[Key.RightArrow].wasPressedThisFrame||Pad16.RadioRight;
                if(left&&!radio15WasLeft)radio15Pick=(radio15Pick+6)%7;
                if(right&&!radio15WasRight)radio15Pick=(radio15Pick+1)%7;
                radio15WasLeft=left;radio15WasRight=right;
                if(mouse!=null&&!game.Radio15OverPhone){
                    float scroll=mouse.scroll.ReadValue().y;
                    radio15WheelScroll+=scroll;
                    if(radio15WheelScroll>40){radio15Pick=(radio15Pick+6)%7;radio15WheelScroll=0;}
                    if(radio15WheelScroll<-40){radio15Pick=(radio15Pick+1)%7;radio15WheelScroll=0;}
                    int hover=Radio15Hover(mouse);
                    if(hover>=0)radio15Pick=hover;
                    if(mouse.leftButton.wasPressedThisFrame&&hover>=0)Radio15Choose(hover);
                }
            }else{
                radio15WasLeft=radio15WasRight=false;
                radio15WheelScroll=0;
                if(radio15WasHold)Radio15Choose(radio15Pick);
            }
            radio15WasHold=hold;
        }

        int Radio15Hover(Mouse mouse){
            Radio15Canvas();
            var p=mouse.position.ReadValue();
            float x=p.x/radio15Scale,y=(Screen.height-p.y)/radio15Scale;
            float cx=radio15W*.5f,cy=radio15H*.5f;
            float dx=x-cx,dy=y-cy;
            float d=Mathf.Sqrt(dx*dx+dy*dy);
            if(d<28||d>168)return d<28?radio15Pick:-1;
            float ang=Mathf.Atan2(dx,-dy);
            if(ang<0)ang+=Mathf.PI*2;
            return Mathf.Clamp((int)(ang/(Mathf.PI*2)*7),0,6);
        }

        void Radio15Choose(int pick){
            pick=Mathf.Clamp(pick,0,6);
            bool on=pick>0;
            int station=on?pick-1:radio15Station;
            if(on==radio15On&&(!on||station==radio15Station))return;
            radio15On=on;radio15Station=station;
            radio15Show=4;radio15Fade=1;
            Radio15RefreshText(true);
            Radio15SaveNow();
        }

        void Radio15Mix(Homecoming game,bool cabin,float dt){
            int station=radio15On?radio15Station:-1;
            float time=station>=0?radio15Clock[station]:0;
            float dist=Vector3.Distance(Valley.PlayerPos,radio15CarAt);
            float near=cabin?1:1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(6,32,dist));
            bool hear=station>=0&&(cabin||near>.02f);
            bool holdNow=Valley.Paused||!hear;
            if(station!=Radio15Music.Radio15WantStation||(hear&&!Valley.Paused&&Radio15Music.Radio15Hold)){
                Radio15Music.Radio15WantStation=station;
                Radio15Music.Radio15WantTime=time;
                Radio15Music.Radio15WantSeek=1;
            }else Radio15Music.Radio15WantTime=time;
            Radio15Music.Radio15Hold=holdNow;
            float want=0,cut=16000;
            if(hear&&!Valley.Muted&&!Valley.Paused){
                if(cabin){want=.86f;cut=16000;}
                else{want=.42f*near;cut=Mathf.Lerp(420,1400,near);}
                if(game.Radio15PhoneUp||game.Radio15PhoneTalk||game.Radio15MissionSaid>0)want*=.18f;
            }
            float k=1-Mathf.Exp(-(dt>0?dt:Valley.RealDt)*8);
            radio15Gain+=(want-radio15Gain)*k;
            radio15Cut+=(cut-radio15Cut)*k;
            Radio15Music.Radio15Gain=radio15Gain;
            Radio15Music.Radio15Cut=radio15Cut;
            if(radio15Speaker!=null){
                radio15Speaker.mute=Valley.Muted||Valley.Paused;
                if(!radio15Speaker.isPlaying&&!Valley.Paused)radio15Speaker.Play();
                if(Valley.Paused&&radio15Speaker.isPlaying)radio15Speaker.Pause();
            }
        }

        void Radio15Captions(float dt){
            if(!radio15On){radio15Show=Mathf.Max(0,radio15Show-dt);return;}
            Radio15Music.Radio15Locate(radio15Station,radio15Clock[radio15Station],out int track,out _,out bool jingle);
            if(radio15Station!=radio15HeardStation||track!=radio15HeardTrack||jingle!=radio15HeardJingle){
                radio15HeardStation=radio15Station;radio15HeardTrack=track;radio15HeardJingle=jingle;
                radio15Show=4;Radio15RefreshText(jingle);
            }
            if(radio15Show>0)radio15Show=Mathf.Max(0,radio15Show-(Valley.Paused?0:Valley.RealDt));
            float want=radio15Show>0?1:0;
            radio15Fade=Mathf.MoveTowards(radio15Fade,want,Valley.RealDt*2.2f);
        }

        void Radio15RefreshText(bool host){
            if(!radio15On){radio15Title="Radio off";radio15Sub="";return;}
            radio15Title=Radio15Talk.Radio15StationName[radio15Station];
            radio15Sub=host?Radio15Talk.Radio15HostOf(radio15Station,Math.Max(0,radio15HeardTrack)):
                Radio15Talk.Radio15TitleOf(radio15Station,Math.Max(0,radio15HeardTrack));
        }

        void Radio15Silence(){
            Radio15Music.Radio15Gain=0;Radio15Music.Radio15Hold=true;
            if(radio15Speaker!=null)radio15Speaker.mute=true;
        }

        void Radio15Draw(){
            if(radio15Probing||radio15Game==null||!radio15Ready)return;
            if(Valley.Page!=0||radio15Game.Radio15Clean)return;
            Radio15Canvas();
            GUI.matrix=Matrix4x4.Scale(new Vector3(radio15Scale,radio15Scale,1));
            if(radio15Wheel)Radio15DrawWheel();
            if(radio15Fade>.02f&&radio15Game.Radio15InCabin)Radio15DrawCard();
        }

        void Radio15Canvas(){
            radio15Scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            radio15W=Screen.width/radio15Scale;radio15H=Screen.height/radio15Scale;
        }

        void Radio15DrawCard(){
            float a=radio15Fade;
            var shade=new Color(.018f,.03f,.044f,.88f*a);
            // Above the minimap, left of the subtitle band.
            float x=26,y=radio15H-292,w=300,h=radio15HeardJingle?58:50;
            Radio15Fill(x,y,w,h,shade);
            Color dial=radio15On?Radio15Talk.Radio15Dial[radio15Station]:new Color(.68f,.765f,.77f);
            dial.a=a;
            Radio15Fill(x,y,3,h,dial);
            Radio15Text(radio15Title,x+14,y+4,w-22,22,15,dial,radio15Bold);
            var milk=new Color(1,.956f,.838f,a);
            Radio15Text(radio15Sub,x+14,y+26,w-22,radio15HeardJingle?28:20,13,milk,radio15Normal);
        }

        void Radio15DrawWheel(){
            float cx=radio15W*.5f,cy=radio15H*.5f;
            Radio15Fill(cx-176,cy-176,352,352,new Color(.018f,.03f,.044f,.55f));
            for(int i=0;i<7;i++){
                float a0=i/7f*Mathf.PI*2-Mathf.PI/7f;
                float a1=(i+1)/7f*Mathf.PI*2-Mathf.PI/7f;
                bool hot=i==radio15Pick;
                Color c=i==0?new Color(.45f,.48f,.52f):Radio15Talk.Radio15Dial[i-1];
                if(!hot)c=Color.Lerp(c,new Color(.08f,.1f,.12f),.45f);
                float mid=(a0+a1)*.5f;
                float rx=cx+Mathf.Sin(mid)*108,ry=cy-Mathf.Cos(mid)*108;
                Radio15Fill(rx-46,ry-16,92,32,new Color(c.r,c.g,c.b,hot?.92f:.72f));
                string name=i==0?"Off":Radio15Talk.Radio15StationName[i-1];
                Radio15Text(name,rx-46,ry-16,92,32,12,hot?new Color(.045f,.092f,.136f):new Color(1,.956f,.838f),radio15Bold,TextAnchor.MiddleCenter);
            }
            string now=radio15Pick==0?"Off":Radio15Talk.Radio15StationName[radio15Pick-1];
            Radio15Text(now,cx-90,cy-14,180,28,18,new Color(1,.956f,.838f),radio15Bold,TextAnchor.MiddleCenter);
        }

        void Radio15Fill(float x,float y,float w,float h,Color c){
            GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void Radio15Text(string s,float x,float y,float w,float h,int size,Color color,Font font,TextAnchor align=TextAnchor.MiddleLeft){
            if(radio15Label==null)return;
            radio15Label.font=font??radio15Normal;radio15Label.fontSize=size;radio15Label.alignment=align;radio15Label.normal.textColor=color;
            GUI.Label(new Rect(x,y,w,h),s??"",radio15Label);
        }
        static Texture2D Radio15MakeDot(){
            var tex=new Texture2D(8,8,TextureFormat.RGBA32,false);
            for(int y=0;y<8;y++)for(int x=0;x<8;x++)tex.SetPixel(x,y,Color.white);
            tex.Apply(false,true);return tex;
        }

        void Radio15MakeAudio(){
            radio15Clip=AudioClip.Create("radio15",Radio15Music.Radio15Rate,2,Radio15Music.Radio15Rate,true,Radio15Pcm);
            radio15Speaker=gameObject.AddComponent<AudioSource>();
            radio15Speaker.playOnAwake=false;radio15Speaker.loop=true;radio15Speaker.spatialBlend=0;
            radio15Speaker.dopplerLevel=0;radio15Speaker.clip=radio15Clip;radio15Speaker.volume=1;
            radio15Speaker.Play();
        }
        void Radio15DropAudio(){
            if(radio15Speaker!=null){radio15Speaker.Stop();radio15Speaker.clip=null;}
            if(radio15Clip!=null)Destroy(radio15Clip);
            radio15Clip=null;radio15Speaker=null;
        }
        static void Radio15Pcm(float[] data){
            try{Radio15Music.Radio15Pull(data,2);}
            catch{if(data!=null)Array.Clear(data,0,data.Length);}
        }

        void Radio15Load(){
            radio15Station=0;radio15On=true;
            if(Valley.Testing)return;
            try{
                if(!PlayerPrefs.HasKey(Radio15Save))return;
                string s=PlayerPrefs.GetString(Radio15Save,"");
                int comma=s.IndexOf(',');
                if(comma<=0)return;
                if(int.TryParse(s.Substring(0,comma),out int on))radio15On=on!=0;
                if(int.TryParse(s.Substring(comma+1),out int st))radio15Station=Mathf.Clamp(st,0,5);
            }catch{}
        }
        void Radio15SaveNow(){
            if(Valley.Testing||radio15Probing)return;
            try{PlayerPrefs.SetString(Radio15Save,(radio15On?"1":"0")+","+radio15Station);}
            catch{}
        }

        void Radio15Fail(Exception e){
            if(radio15Failed)return;
            radio15Failed=true;
            Valley.Disable("radio",e.GetType().Name+": "+e.Message);
            Radio15Silence();
            Radio15Music.Radio15StopWorker();
        }

        void Radio15Probe(){
            radio15Probing=false;
            int fails=0;
            try{
                Radio15Music.Radio15Ensure();
                var hashes=new ulong[Radio15Talk.Radio15Stations*Radio15Talk.Radio15Tracks];
                for(int s=0;s<Radio15Talk.Radio15Stations;s++){
                    var buf=new float[Radio15Music.Radio15Rate*20*2];
                    Radio15Music.Radio15RenderOffline(s,0,20,buf);
                    Radio15Measure(buf,out float rms,out float peak,out int nan,out float silence);
                    float db=rms>1e-12f?20*(float)Math.Log10(rms):-120;
                    bool level=db>=-20&&db<=-9;
                    bool clip=peak<0.999f;
                    bool quiet=silence<=1.0f;
                    bool clean=nan==0;
                    if(level&&clip&&quiet&&clean)Debug.Log("PROBE PASS station "+s+" "+Radio15Talk.Radio15StationName[s]);
                    else{
                        fails++;
                        Debug.Log("PROBE FAIL station "+s+" rmsDb="+db.ToString("F2")+" peak="+peak.ToString("F3")+" nan="+nan+" silence="+silence.ToString("F2"));
                    }
                    for(int t=0;t<Radio15Talk.Radio15Tracks;t++)hashes[s*Radio15Talk.Radio15Tracks+t]=Radio15Music.Radio15HashTrack(s,t);
                }
                int same=0;
                for(int i=0;i<hashes.Length;i++)for(int j=i+1;j<hashes.Length;j++)if(hashes[i]==hashes[j])same++;
                if(same==0)Debug.Log("PROBE PASS tracks unique");
                else{fails++;Debug.Log("PROBE FAIL tracks unique same="+same);}
                if(fails==0)Debug.Log("PROBE PASS radio15");
                else Debug.Log("PROBE FAIL radio15 fails="+fails);
            }catch(Exception e){
                Debug.Log("PROBE FAIL radio15 exception "+e.GetType().Name);
            }
            Application.Quit();
        }

        static void Radio15Measure(float[] stereo,out float rms,out float peak,out int nan,out float silence){
            double sum=0;peak=0;nan=0;
            int n=stereo.Length/2,silent=0,worst=0;
            for(int i=0;i<n;i++){
                float l=stereo[i*2],r=stereo[i*2+1];
                if(float.IsNaN(l)||float.IsNaN(r)||float.IsInfinity(l)||float.IsInfinity(r)){nan++;l=r=0;}
                float a=Math.Max(Math.Abs(l),Math.Abs(r));
                if(a>peak)peak=a;
                sum+=l*l+r*r;
                if(a<1e-4f){silent++;if(silent>worst)worst=silent;}
                else silent=0;
            }
            rms=(float)Math.Sqrt(sum/Math.Max(1,n*2));
            silence=worst/(float)Radio15Music.Radio15Rate;
        }
    }

    public sealed partial class Homecoming
    {
        internal bool Radio15Ready=>ready;
        internal bool Radio15Clean=>cleanFrame;
        internal bool Radio15Walking=>walking;
        internal bool Radio15Aboard=>aboard14;
        internal bool Radio15InCabin=>!walking||aboard14;
        internal bool Radio15PhoneUp=>up14;
        internal bool Radio15PhoneTalk=>sayTime14<sayLong14;
        internal float Radio15MissionSaid=>missions13SaidLeft;
        internal bool Radio15HasFriend=>rideCar14!=null;
        internal bool Radio15Mask(Key key)=>Mask14(key);
        internal bool Radio15OverPhone=>Over14();
        internal Vector3 Radio15CabinPos{
            get{
                if(aboard14&&rideCar14!=null&&data!=null)return data.spans.Position(rideCar14.lane,rideCar14.deck,.8f);
                return car!=null?car.position:Valley.CarPos;
            }
        }
        internal Vector3 Radio15FriendPos{
            get{
                if(rideCar14==null||data==null)return new Vector3(1e9f,0,1e9f);
                return data.spans.Position(rideCar14.lane,rideCar14.deck,.8f);
            }
        }
    }
}
