using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;

namespace Amherst
{
    // Cabin radio. Starts itself, waits for the game, and never touches MixBus.
    public sealed partial class Radio15:MonoBehaviour
    {
        internal const string Radio15Save="amherst.radio.v1";
        const Key Radio15Hold=Key.LeftAlt;
        const float Radio15Cross=0.4f;
        static Radio15 radio15Live;
        static bool radio15Probing;
        bool radio15Hearing;

        Homecoming radio15Game;
        AudioSource radio15Speaker,radio15CrossSrc;
        AudioLowPassFilter radio15Filter;
        Radio15Talk.Radio15Station[] radio15Book=Array.Empty<Radio15Talk.Radio15Station>();
        int[] radio15Dial=Array.Empty<int>();
        int radio15DialCount;
        readonly UnityWebRequest[] radio15Req=new UnityWebRequest[2];
        readonly AudioClip[] radio15Clip=new AudioClip[2];
        readonly int[] radio15SlotStation={-1,-1};
        readonly int[] radio15SlotTrack={-1,-1};
        readonly bool[] radio15SlotReady=new bool[2];
        readonly string[] radio15Uri=new string[2];
        int radio15Station;
        int radio15Pick;
        int radio15Day=-1;
        int radio15Cur;
        int radio15HeardTrack=-1,radio15HeardStation=-2,radio15HeardSlot=-1;
        int radio15PlayStation=-1,radio15PlayTrack=-1;
        bool radio15On=true,radio15Wheel,radio15Ready,radio15Failed,radio15Logged,radio15BookOk;
        bool radio15WasCabin,radio15WasHold,radio15WasLeft,radio15WasRight;
        bool radio15HostCap,radio15Crossing,radio15SilentBook;
        float radio15Fade,radio15Show,radio15Gain,radio15Cut=16000,radio15SaveWait;
        float radio15CrossT,radio15WheelScroll;
        string radio15Title="",radio15Sub="";
        string radio15Folder="";
        Vector3 radio15CarAt;
        Vector2 radio15LastMap;
        bool radio15HaveMap;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Radio15Boot(){
            if(radio15Live!=null)return;
            bool probe=Valley.Probe("-radio15Probe");
            var go=new GameObject("radio");
            DontDestroyOnLoad(go);
            radio15Live=go.AddComponent<Radio15>();
            radio15Probing=probe;
        }

        void Awake(){
            Hud.Paint+=Radio15Paint;
            Radio15OpenBook();
            Radio15Load();
            if(!radio15Probing)Radio15MakeAudio();
        }

        void Update(){
            if(radio15Failed)return;
            try{Radio15Tick();}
            catch(Exception e){Radio15Fail(e);}
        }

        void Radio15Paint(){
            if(radio15Failed)return;
            try{Radio15Draw();}
            catch(Exception e){Radio15Fail(e);}
        }

        void OnDestroy(){
            Hud.Paint-=Radio15Paint;
            Radio15SaveNow();
            Radio15DropAudio();
            if(radio15Live==this)radio15Live=null;
        }

        void Radio15OpenBook(){
            radio15BookOk=false;radio15SilentBook=true;radio15DialCount=0;
            radio15Book=Array.Empty<Radio15Talk.Radio15Station>();
            radio15Dial=Array.Empty<int>();
            try{
                radio15Folder=Path.Combine(Application.streamingAssetsPath,"Music");
                string path=Path.Combine(radio15Folder,"music.json");
                if(!File.Exists(path)){
                    Debug.Log("AMHERST radio off: music.json missing");
                    radio15On=false;return;
                }
                string text=File.ReadAllText(path);
                if(!Radio15Talk.Radio15Read(text,out radio15Book,out string fault)){
                    Debug.Log("AMHERST radio off: music.json "+fault);
                    radio15Book=Array.Empty<Radio15Talk.Radio15Station>();
                    radio15On=false;return;
                }
                radio15BookOk=true;
                Radio15Talk.Radio15FindFiles(radio15Book,radio15Folder);
                radio15Dial=new int[Math.Max(1,radio15Book.Length)];
                radio15DialCount=Radio15Talk.Radio15Dial(radio15Book,radio15Dial);
                radio15SilentBook=radio15DialCount==0;
                radio15Day=Radio15Talk.Radio15Day();
                Radio15ShuffleAll();
                if(radio15SilentBook)radio15On=false;
            }catch(Exception e){
                Debug.Log("AMHERST radio off: music.json "+e.GetType().Name);
                radio15Book=Array.Empty<Radio15Talk.Radio15Station>();
                radio15DialCount=0;radio15On=false;radio15BookOk=false;radio15SilentBook=true;
            }
        }

        void Radio15ShuffleAll(){
            for(int i=0;i<radio15Book.Length;i++)
                if(radio15Book[i].OnDial)Radio15Talk.Radio15Shuffle(radio15Book[i],radio15Day);
        }

        void Radio15Tick(){
            if(radio15Hearing)return;
#if AMHERST_TESTS
            if(radio15Probing){Radio15Probe();return;}
#endif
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
                    Debug.Log("AMHERST radio ready: "+radio15DialCount+" stations");
                }
            }
            int day=Radio15Talk.Radio15Day();
            if(day!=radio15Day){radio15Day=day;Radio15ShuffleAll();}
            float dt=Valley.Paused?0:Valley.Dt;
            if(dt>0){
                for(int i=0;i<radio15Book.Length;i++){
                    var st=radio15Book[i];
                    if(!st.OnDial)continue;
                    st.Clock+=dt;
                    double cycle=Radio15Talk.Radio15Cycle(st);
                    if(cycle>0.05&&st.Clock>=cycle)st.Clock-=cycle*Math.Floor(st.Clock/cycle);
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
            if(cabin&&!radio15WasCabin&&!Valley.Testing)Radio15Enter(UnityEngine.Random.value,UnityEngine.Random.value);
            Radio15Input(game,cabin);
            Radio15Mix(game,cabin,dt);
            Radio15Captions();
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
            radio15HeardTrack=-1;radio15HeardStation=-2;radio15HeardSlot=-1;
        }

        int Radio15Slots()=>radio15DialCount<=0?1:radio15DialCount+1;

        int Radio15LiveIndex(int station){
            for(int i=0;i<radio15DialCount;i++)if(radio15Dial[i]==station)return i;
            return -1;
        }

        void Radio15Input(Homecoming game,bool cabin){
            radio15Wheel=false;
            if(Pad16.Lost)radio15WasHold=false;      // an unplugged pad did not let go of the wheel: tune nothing
            if(Valley.Testing||Valley.Paused||Valley.Page!=0||game.Radio15Clean)return;
            if(!cabin)return;
            if(game.Radio15PhoneUp||game.Radio15Mask(Radio15Hold))return;
            int slots=Radio15Slots();
            var mouse=Mouse.current;
            bool hold=Actions.Held(Cmd.Radio)||Actions.Held(Cmd.RadioAlt)||Pad16.RadioHold;
            if(hold&&!radio15WasHold){
                int live=radio15On?Radio15LiveIndex(radio15Station):-1;
                radio15Pick=live>=0?live+1:0;
            }
            radio15Wheel=hold;
            if(hold){
                bool left=Actions.Tap(Cmd.Previous)||Pad16.RadioLeft;
                bool right=Actions.Tap(Cmd.Next)||Pad16.RadioRight;
                if(left&&!radio15WasLeft)radio15Pick=(radio15Pick+slots-1)%slots;
                if(right&&!radio15WasRight)radio15Pick=(radio15Pick+1)%slots;
                radio15WasLeft=left;radio15WasRight=right;
                if(mouse!=null&&!game.Radio15OverPhone){
                    float scroll=Actions.Vector(Cmd.Scroll).y;
                    radio15WheelScroll+=scroll;
                    if(radio15WheelScroll>40){radio15Pick=(radio15Pick+slots-1)%slots;radio15WheelScroll=0;}
                    if(radio15WheelScroll<-40){radio15Pick=(radio15Pick+1)%slots;radio15WheelScroll=0;}
                    bool click=Actions.Tap(Cmd.Primary);
                    if(click||!left&&!right&&scroll==0&&Actions.Vector(Cmd.Motion).sqrMagnitude>0){
                        int hover=Radio15Hover();
                        if(hover>=0){
                            radio15Pick=hover;
                            if(click)Radio15Choose(hover);
                        }
                    }
                }
            }else{
                radio15WasLeft=radio15WasRight=false;
                radio15WheelScroll=0;
                if(radio15WasHold)Radio15Choose(radio15Pick);
            }
            radio15WasHold=hold;
        }

        int Radio15Hover(){
            var p=Actions.Vector(Cmd.Pointer);
            float x=p.x/Hud.Scale,y=(Screen.height-p.y)/Hud.Scale;
            float cx=Hud.W*.5f,cy=Hud.H*.5f;
            float dx=x-cx,dy=y-cy;
            float d=Mathf.Sqrt(dx*dx+dy*dy);
            int slots=Radio15Slots();
            if(d<28||d>168)return d<28?radio15Pick:-1;
            float ang=Mathf.Atan2(dx,-dy);
            if(ang<0)ang+=Mathf.PI*2;
            return (int)(ang/(Mathf.PI*2)*slots+.5f)%slots;
        }

        const float Radio15Silent=.2f;
        // Whoever drove it last left the dial somewhere: a random station, or in one car of five the radio is off.
        void Radio15Enter(float quiet,float dial){
            if(radio15DialCount<=0)return;
            int pick=quiet<Radio15Silent?0:1+Mathf.Min(radio15DialCount-1,(int)(dial*radio15DialCount));
            radio15On=pick>0;
            if(radio15On)radio15Station=radio15Dial[pick-1];
            radio15Show=4;radio15Fade=1;radio15HostCap=false;
            Radio15RefreshText(false);
        }

        void Radio15Choose(int pick){
            int slots=Radio15Slots();
            pick=Mathf.Clamp(pick,0,slots-1);
            bool on=pick>0&&radio15DialCount>0;
            int station=on?radio15Dial[pick-1]:radio15Station;
            if(on==radio15On&&(!on||station==radio15Station))return;
            radio15On=on;radio15Station=station;
            Score17.Yield();
            radio15Show=4;radio15Fade=1;radio15HostCap=false;
            Radio15RefreshText(false);
            Radio15SaveNow();
        }

        void Radio15Mix(Homecoming game,bool cabin,float dt){
            Radio15PumpLoads();
            int station=radio15On&&radio15DialCount>0&&Radio15LiveIndex(radio15Station)>=0?radio15Station:-1;
            if(station<0&&radio15On&&radio15DialCount>0){
                radio15Station=radio15Dial[0];
                station=radio15Station;
            }
            float dist=Vector3.Distance(Valley.PlayerPos,radio15CarAt);
            float near=cabin?1:1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(6,32,dist));
            bool hear=station>=0&&(cabin||near>.02f);
            float want=0,cut=16000;
            if(hear&&!Valley.Muted&&!Valley.Paused){
                if(cabin){want=.86f;cut=16000;}
                else{want=.42f*near;cut=Mathf.Lerp(420,1400,near);}
                want*=game.Radio125SpeechGain;
            }
            if(Score17.Takes)want=0;
#if AMHERST_TESTS
            radio125Target=want;
#endif
            float step=dt>0?dt:Valley.RealDt;
            float k=1-Mathf.Exp(-step*8);
            radio15Gain+=(want-radio15Gain)*k;
            radio15Cut+=(cut-radio15Cut)*k;
            if(radio15Filter!=null)radio15Filter.cutoffFrequency=radio15Cut;
            // Out of earshot it plays on in silence. Finding its place in the file again holds up the game for 40 ms.
            bool pause=Valley.Paused||station<0;
            Radio15Follow(station,pause);
            Radio15ApplyGain(pause);
        }

        void Radio15Follow(int station,bool pause){
            if(radio15Speaker==null)return;
            if(station<0){
                Radio15HoldSources(true);
                return;
            }
            var st=radio15Book[station];
            Radio15Talk.Radio15Locate(st,st.Clock,out int slot,out int track,out float local);
            if(track<0){Radio15HoldSources(true);return;}
            int cur=radio15Cur;
            bool have=radio15SlotReady[cur]&&radio15SlotStation[cur]==station&&radio15SlotTrack[cur]==track;
            if(!have){
                int other=1-cur;
                if(radio15SlotReady[other]&&radio15SlotStation[other]==station&&radio15SlotTrack[other]==track){
                    Radio15SwapTo(other,local,pause);
                }else{
                    Radio15Need(other,station,track);
                    if(radio15SlotReady[other]&&radio15SlotStation[other]==station&&radio15SlotTrack[other]==track)
                        Radio15SwapTo(other,local,pause);
                }
            }else{
                var src=Radio15Src(cur);
                if(src!=null&&src.clip!=null&&!pause){
                    float at=src.time;
                    // The station keeps the song's time, not the other way round.
                    // A big gap is the end of the song, where the source has begun again, or a jump of the clock.
                    // Never quite back to its first moment: rounding could fall into the song before.
                    float gap=Mathf.Max(at,.001f)-local;
                    if(Mathf.Abs(gap)<10){if(src.isPlaying)st.Clock=Math.Max(0,st.Clock+gap);}
                    else if(local<src.clip.length-0.05f)src.time=local;
                }
                Radio15Correct(station,track,radio15Clip[cur]);
            }
            have=radio15SlotReady[radio15Cur]&&radio15SlotStation[radio15Cur]==station&&radio15SlotTrack[radio15Cur]==track;
            int nextSlot=(slot+1)%Math.Max(1,st.LiveCount);
            int nextTrack=st.LiveCount>0?st.Order[nextSlot]:-1;
            if(have&&!radio15Crossing&&nextTrack>=0&&nextTrack!=track){
                int idle=1-radio15Cur;
                if(!(radio15SlotStation[idle]==station&&radio15SlotTrack[idle]==nextTrack))
                    Radio15Need(idle,station,nextTrack);
            }
            Radio15HoldSources(pause);
            if(radio15Crossing){
                float fadeDt=Valley.Paused?0:Valley.RealDt;
                radio15CrossT+=fadeDt;
                if(radio15CrossT>=Radio15Cross){
                    radio15Crossing=false;radio15CrossT=Radio15Cross;
                    int old=1-radio15Cur;
                    Radio15DropSlot(old);
                }
            }
        }

        void Radio15SwapTo(int slot,float local,bool pause){
            int prev=radio15Cur;
            radio15Cur=slot;
            radio15PlayStation=radio15SlotStation[slot];
            radio15PlayTrack=radio15SlotTrack[slot];
            var src=Radio15Src(slot);
            if(src==null)return;
            src.clip=radio15Clip[slot];
            if(!pause){if(!src.isPlaying)src.Play();}
            // A song that follows another begins at its beginning.
            if(src.clip!=null&&local>.35f&&src.clip.length>0.05f)src.time=Mathf.Min(local,src.clip.length-0.02f);
            if(prev!=slot){
                radio15Crossing=true;radio15CrossT=0;
            }
        }

        void Radio15Need(int slot,int station,int track){
            if((uint)station>=(uint)radio15Book.Length)return;
            var st=radio15Book[station];
            if((uint)track>=(uint)st.Tracks.Length)return;
            var tr=st.Tracks[track];
            if(!tr.Have||tr.Failed)return;
            if(radio15SlotStation[slot]==station&&radio15SlotTrack[slot]==track&&(radio15Req[slot]!=null||radio15SlotReady[slot]))
                return;
            if(slot==radio15Cur&&radio15Crossing)return;
            // Retuning during a fade reuses the outgoing slot for a new request.
            radio15Crossing=false;
            Radio15DropSlot(slot);
            try{
                string uri=radio15Uri[slot];
                if(uri==null||radio15SlotStation[slot]!=station||radio15SlotTrack[slot]!=track){
                    uri=new Uri(tr.Path).AbsoluteUri;
                    radio15Uri[slot]=uri;
                }
                var type=tr.File.EndsWith(".mp3",StringComparison.OrdinalIgnoreCase)?AudioType.MPEG:AudioType.OGGVORBIS;
                var req=Radio15OpenClip(uri,type);
                radio15Req[slot]=req;
                req.SendWebRequest();
                radio15SlotStation[slot]=station;
                radio15SlotTrack[slot]=track;
                radio15SlotReady[slot]=false;
            }catch{
                Radio15DropSlot(slot);
                Radio126Skip(station,track);
            }
        }

        void Radio126Skip(int station,int track){
            var st=radio15Book[station];
            if(st.Tracks[track].Failed)return;
            st.Tracks[track].Failed=true;
            // A failed preload can be before the current song after wrapping.
            Radio15Talk.Radio15Locate(st,st.Clock,out int playing,out _,out _);
            int n=st.LiveCount;
            int live=Array.IndexOf(st.Live,track,0,n),slot=Array.IndexOf(st.Order,track,0,n);
            if(slot<playing)st.Clock-=st.Tracks[track].Seconds;
            if(slot==playing){
                st.Clock=0;
                for(int j=0;j<slot;j++)st.Clock+=st.Tracks[st.Order[j]].Seconds;
                if(radio15Station==station){
                    radio15Crossing=false;
                    Radio15DropSlot(radio15Cur);
                }
            }
            Array.Copy(st.Live,live+1,st.Live,live,n-live-1);
            Array.Copy(st.Order,slot+1,st.Order,slot,n-slot-1);
            if(--st.LiveCount>0)return;
            st.Clock=0;
            int pick=Radio15LiveIndex(station)+1;
            if(radio15Pick==pick)radio15Pick=0;
            else if(radio15Pick>pick)radio15Pick--;
            st.OnDial=false;
            radio15DialCount=Radio15Talk.Radio15Dial(radio15Book,radio15Dial);
            if(radio15Station==station){
                radio15On=false;
                Radio15RefreshText(false);
            }
        }

        void Radio15PumpLoads(){
            for(int i=0;i<2;i++){
                var req=radio15Req[i];
                if(req==null||!req.isDone)continue;
                var clip=radio15Clip[i];
                if(clip==null&&req.result==UnityWebRequest.Result.Success){
                    try{radio15Clip[i]=clip=Radio15ClipOf(req);}catch{clip=null;}
                }
                if(clip!=null&&clip.loadState==AudioDataLoadState.Loading)continue;
                if(clip==null||clip.loadState==AudioDataLoadState.Failed||clip.length<=0){
                    int station=radio15SlotStation[i],track=radio15SlotTrack[i];
                    Radio15DropSlot(i);
                    Radio126Skip(station,track);
                    continue;
                }
                if(radio15SlotReady[i])continue;
                radio15SlotReady[i]=true;
                Radio15Correct(radio15SlotStation[i],radio15SlotTrack[i],clip);
            }
        }

        void Radio15Correct(int station,int track,AudioClip clip){
            if(clip==null||(uint)station>=(uint)radio15Book.Length)return;
            var st=radio15Book[station];
            if((uint)track>=(uint)st.Tracks.Length)return;
            float len=clip.length;
            if(len>0.05f)st.Tracks[track].Seconds=len;
        }

        static UnityWebRequest Radio15OpenClip(string uri,AudioType type){
            var req=UnityWebRequestMultimedia.GetAudioClip(uri,type);
#if AMHERST_TESTS
            Hitch36.Current?.Sound(uri);
#endif
            ((DownloadHandlerAudioClip)req.downloadHandler).streamAudio=true;
            return req;
        }

        static AudioClip Radio15ClipOf(UnityWebRequest req)=>DownloadHandlerAudioClip.GetContent(req);

        AudioSource Radio15Src(int slot)=>slot==0?radio15Speaker:radio15CrossSrc;

        void Radio15HoldSources(bool pause){
            Radio15HoldOne(radio15Speaker,pause);
            Radio15HoldOne(radio15CrossSrc,pause);
        }

        static void Radio15HoldOne(AudioSource src,bool pause){
            if(src==null)return;
            src.mute=Valley.Muted||Valley.Paused;
            if(pause){if(src.isPlaying)src.Pause();}
            else if(src.clip!=null&&!src.isPlaying)src.Play();
        }

        void Radio15ApplyGain(bool pause){
            float a=radio15Gain;
            float wCur=1,wOld=0;
            if(radio15Crossing){
                float u=Mathf.Clamp01(radio15CrossT/Radio15Cross);
                wCur=u;wOld=1-u;
            }
            if(pause){wCur=radio15Crossing?wCur:1;wOld=radio15Crossing?wOld:0;}
            var cur=Radio15Src(radio15Cur);
            var old=Radio15Src(1-radio15Cur);
            if(cur!=null)cur.volume=a*wCur;
            if(old!=null)old.volume=radio15Crossing?a*wOld:0;
        }

        void Radio15DropSlot(int slot){
            var src=Radio15Src(slot);
            if(src!=null){src.Stop();src.clip=null;}
            if(radio15Clip[slot]!=null)Destroy(radio15Clip[slot]);
            radio15Clip[slot]=null;
            radio15SlotReady[slot]=false;
            radio15SlotStation[slot]=-1;
            radio15SlotTrack[slot]=-1;
            var req=radio15Req[slot];
            radio15Req[slot]=null;
            if(req!=null)try{req.Dispose();}catch{}
        }

        void Radio15Captions(){
            if(!radio15On||radio15DialCount<=0||Radio15LiveIndex(radio15Station)<0){
                radio15Show=Mathf.Max(0,radio15Show-Valley.RealDt);
                float offWant=radio15Show>0?1:0;
                radio15Fade=Mathf.MoveTowards(radio15Fade,offWant,Valley.RealDt*2.2f);
                return;
            }
            var st=radio15Book[radio15Station];
            Radio15Talk.Radio15Locate(st,st.Clock,out int slot,out int track,out float local);
            bool songChanged=radio15Station==radio15HeardStation&&slot!=radio15HeardSlot&&radio15HeardSlot>=0;
            if(radio15Station!=radio15HeardStation||track!=radio15HeardTrack||slot!=radio15HeardSlot){
                radio15HeardStation=radio15Station;radio15HeardTrack=track;radio15HeardSlot=slot;
                radio15HostCap=songChanged&&radio15Game.Calm31;
                radio15Show=radio15HostCap?Radio15Talk.Radio15HostSeconds:4;Radio15RefreshText(radio15HostCap);
            }else if(radio15HostCap&&(!radio15Game.Calm31||local>=Radio15Talk.Radio15HostSeconds)){
                radio15HostCap=false;radio15Show=4;Radio15RefreshText(false);
            }
            if(radio15Show>0)radio15Show=Mathf.Max(0,radio15Show-(Valley.Paused?0:Valley.RealDt));
            float want=radio15Show>0?1:0;
            radio15Fade=Mathf.MoveTowards(radio15Fade,want,Valley.RealDt*2.2f);
        }

        void Radio15RefreshText(bool host){
            if(!radio15On||radio15DialCount<=0||Radio15LiveIndex(radio15Station)<0){
                radio15Title="Radio off";radio15Sub="";return;
            }
            var st=radio15Book[radio15Station];
            radio15Title=st.Name;
            if(host){radio15Sub=Radio15Talk.Radio15HostLine(st,radio15HeardSlot);return;}
            int track=radio15HeardTrack;
            if((uint)track<(uint)st.Tracks.Length)radio15Sub=st.Tracks[track].Caption;
            else radio15Sub="";
        }

        void Radio15Silence(){
            radio15Gain=0;
            Radio15HoldSources(true);
            if(radio15Speaker!=null)radio15Speaker.mute=true;
            if(radio15CrossSrc!=null)radio15CrossSrc.mute=true;
        }

        void Radio15Draw(){
            if(radio15Probing||radio15Game==null||!radio15Ready)return;
            if(Valley.Page!=0||radio15Game.Radio15Clean)return;
            if(radio15Wheel)Radio15DrawWheel();
            if(radio15Fade>.02f&&radio15Game.Radio15InCabin)Radio15DrawCard();
        }

        void Radio15DrawCard(){
            float a=radio15Fade;
            var shade=new Color(.018f,.03f,.044f,.88f*a);
            float x=26,w=radio15HostCap?372:300,h=radio15HostCap?66:50,y=Hud.H-244-h;
            Radio15Fill(x,y,w,h,shade);
            Color dial=new Color(.68f,.765f,.77f);
            if(radio15On&&Radio15LiveIndex(radio15Station)>=0)dial=radio15Book[radio15Station].Dial;
            dial.a=a;
            Radio15Fill(x,y,3,h,dial);
            Radio15Text(radio15Title,x+14,y+4,w-22,22,15,dial,true);
            var milk=new Color(1,.956f,.838f,a);
            Radio15Text(radio15Sub,x+14,y+26,w-22,radio15HostCap?36:20,13,milk,false,radio15HostCap?TextAnchor.UpperLeft:TextAnchor.MiddleLeft);
        }

        void Radio15DrawWheel(){
            Color ink=new Color(.045f,.092f,.136f),glass=new Color(.025f,.055f,.082f,.82f),milk=new Color(1,.956f,.838f),
                gold=new Color(1,.745f,.234f),muted=new Color(.68f,.765f,.77f);
            float cx=Hud.W*.5f,cy=Hud.H*.5f;
            Radio15Fill(0,0,Hud.W,Hud.H,new Color(0,0,0,.35f));
            int slots=Radio15Slots();
            for(int i=0;i<slots&&radio15DialCount>0;i++){
                float turn=i/(float)slots*Mathf.PI*2;
                float x=cx+Mathf.Sin(turn)*205-76,y=cy-Mathf.Cos(turn)*140-21;
                bool hot=i==radio15Pick;
                Radio15Fill(x,y,152,42,hot?gold:glass);
                Radio15Fill(x,y,3,42,i==0?muted:radio15Book[radio15Dial[i-1]].Dial);
                Radio15Text(i==0?"Radio off":radio15Book[radio15Dial[i-1]].Name,x+3,y,149,42,15,hot?ink:milk,true,TextAnchor.MiddleCenter);
            }
            bool off=radio15Pick<=0||radio15Pick>radio15DialCount;
            int at=off?-1:radio15Dial[radio15Pick-1];
            Radio15Fill(cx-118,cy-29,236,58,glass);
            Radio15Text(off?"Radio off":radio15Book[at].Name,cx-112,cy-25,224,28,19,gold,true,TextAnchor.MiddleCenter);
            Radio15Text(off?"":radio15Book[at].Tag,cx-112,cy+2,224,20,13,milk,false,TextAnchor.MiddleCenter);
        }

        static void Radio15Fill(float x,float y,float w,float h,Color c)=>Hud.Layer("radio").Block(x,y,w,h,0,c);
        static void Radio15Text(string s,float x,float y,float w,float h,int size,Color color,bool heavy,TextAnchor align=TextAnchor.MiddleLeft)=>
            Hud.Layer("radio").Word(s,x,y,w,h,size,color,heavy?"heavy":null,align,align==TextAnchor.UpperLeft);

        void Radio15MakeAudio(){
            radio15Speaker=gameObject.AddComponent<AudioSource>();
            radio15CrossSrc=gameObject.AddComponent<AudioSource>();
            Radio15SetupSrc(radio15Speaker);
            Radio15SetupSrc(radio15CrossSrc);
            radio15Filter=gameObject.AddComponent<AudioLowPassFilter>();
            radio15Filter.cutoffFrequency=16000;
        }
        static void Radio15SetupSrc(AudioSource src){
            src.playOnAwake=false;src.loop=false;src.spatialBlend=0;
            src.dopplerLevel=0;src.volume=0;src.priority=32;
        }
        void Radio15DropAudio(){
            Radio15DropSlot(0);Radio15DropSlot(1);
            radio15Speaker=null;radio15CrossSrc=null;radio15Filter=null;
        }

        void Radio15Load(){
            radio15Station=0;radio15On=radio15DialCount>0;
            try{
                if(Homecoming.U4Save.Get(Radio15Save)==null)return;
                string s=Homecoming.U4Save.Get(Radio15Save);
                int comma=s.IndexOf(',');
                if(comma<=0)return;
                if(int.TryParse(s.Substring(0,comma),out int on))radio15On=on!=0&&radio15DialCount>0;
                if(int.TryParse(s.Substring(comma+1),out int st)){
                    int max=Math.Max(0,radio15Book.Length-1);
                    radio15Station=Mathf.Clamp(st,0,max);
                }
                if(radio15On&&Radio15LiveIndex(radio15Station)<0&&radio15DialCount>0)
                    radio15Station=radio15Dial[0];
            }catch{}
        }
        void Radio15SaveNow(){
            if(radio15Probing)return;
            try{Homecoming.U4Save.Set(Radio15Save,(radio15On?"1":"0")+","+radio15Station);Homecoming.U4Save.Flush();}
            catch{}
        }

        void Radio15Fail(Exception e){
            if(radio15Failed)return;
            radio15Failed=true;
            Valley.Disable("radio",e.GetType().Name+": "+e.Message);
            Radio15Silence();
            Radio15DropAudio();
        }

#if AMHERST_TESTS
        // Plays every song of every station the way the car does, first its start, then the change to the next one.
        System.Collections.IEnumerator Radio15Hear(int fails){
            if(radio15Speaker==null)Radio15MakeAudio();
            int songs=0;
            float ready=Time.realtimeSinceStartup+90;
            while((Homecoming.Game==null||!Homecoming.Game.Radio15Ready||Time.unscaledDeltaTime>.1f)&&Time.realtimeSinceStartup<ready)yield return null;
            for(int d=0;d<radio15DialCount;d++){
                int at=radio15Dial[d];var st=radio15Book[at];double start=0;
                for(int k=0;k<st.LiveCount;k++){
                    int track=st.Order[k];st.Clock=start+1;
                    float until=Time.realtimeSinceStartup+6;bool plays=false;
                    while(!plays&&Time.realtimeSinceStartup<until){
                        Radio15PumpLoads();Radio15Follow(at,false);radio15Gain=.3f;Radio15ApplyGain(false);
                        var src=Radio15Src(radio15Cur);
                        plays=radio15SlotTrack[radio15Cur]==track&&radio15SlotStation[radio15Cur]==at&&src.clip!=null&&src.isPlaying&&src.time>1.3f&&src.volume>.1f;
                        st.Clock+=Time.unscaledDeltaTime;yield return null;
                    }
                    if(!plays)fails++;else songs++;
                    Debug.Log((plays?"PROBE PASS plays ":"PROBE FAIL plays ")+st.Tracks[track].File);
                    start+=st.Tracks[track].Seconds;
                }
                // over the end of the first song into the second
                if(st.LiveCount<2)continue;
                st.Clock=st.Tracks[st.Order[0]].Seconds-1.5;float end=Time.realtimeSinceStartup+7;bool next=false;
                AudioClip outgoing126=null;
                while(!next&&Time.realtimeSinceStartup<end){
                    Radio15PumpLoads();Radio15Follow(at,false);Radio15ApplyGain(false);
                    if(radio15SlotTrack[radio15Cur]==st.Order[0])outgoing126=radio15Clip[radio15Cur];
                    next=st.Clock>st.Tracks[st.Order[0]].Seconds&&radio15SlotTrack[radio15Cur]==st.Order[1]&&Radio15Src(radio15Cur).time>.3f&&!radio15Crossing;
                    st.Clock+=Time.unscaledDeltaTime;yield return null;
                }
                if(!next)fails++;
                if(ReferenceEquals(outgoing126,null)||outgoing126!=null){fails++;Debug.Log("PROBE FAIL release previous clip on "+st.Name);}
                Debug.Log((next?"PROBE PASS next song on ":"PROBE FAIL next song on ")+st.Name);
            }
            if(radio15DialCount!=6||songs<18)fails++;
            Debug.Log((radio15DialCount==6&&songs>=18?"PROBE PASS ":"PROBE FAIL ")+radio15DialCount+" stations, "+songs+" songs");
            // Getting in: off in one of five, else every station can come up.
            int silent=0;var came=new int[radio15DialCount];
            for(int n=0;n<1000;n++){
                Radio15Enter(UnityEngine.Random.value,UnityEngine.Random.value);
                if(radio15On)came[Radio15LiveIndex(radio15Station)]++;else silent++;
            }
            bool mixed=silent>140&&silent<260&&Array.TrueForAll(came,n=>n>70);
            if(!mixed)fails++;
            Debug.Log((mixed?"PROBE PASS ":"PROBE FAIL ")+"getting in 1000 times: off "+silent+", stations "+string.Join(" ",came));
            // The wheel over the game, once on a station and once on "Radio off".
            string shots=Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            // The listening above ran without the game: let the radio find it again, or it draws nothing.
            radio15Hearing=false;for(int n=0;n<5;n++)yield return null;
            for(int n=0;n<2&&!string.IsNullOrEmpty(shots);n++){
                radio15Wheel=true;radio15Pick=n==0?2:0;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(shots,n==0?"wheel.png":"wheel-off.png"));
                yield return null;
            }
            Application.Quit(fails==0?0:3);
        }

        void Radio15Probe(){
            radio15Probing=false;
            int fails=0;
            void Check(bool ok,string what){
                if(!ok)fails++;
                Debug.Log(ok?"PROBE PASS "+what:"PROBE FAIL "+what);
            }
            try{
                string folder=Path.Combine(Application.streamingAssetsPath,"Music");
                string path=Path.Combine(folder,"music.json");
                bool haveFile=File.Exists(path);
                string text=haveFile?File.ReadAllText(path):"";
                Radio15Talk.Radio15Station[] book=null;
                bool read=haveFile&&Radio15Talk.Radio15Read(text,out book,out _);
                Check(read&&book!=null&&book.Length==6&&book[0].Name=="Golden Pier","file read");

                bool hidden=false;
                if(read){
                    Radio15Talk.Radio15FindFiles(book,folder);
                    var live=new int[Math.Max(1,book.Length)];
                    int n=Radio15Talk.Radio15Dial(book,live);
                    hidden=true;
                    for(int i=0;i<book.Length;i++){
                        bool any=false;
                        for(int t=0;t<book[i].Tracks.Length;t++)if(book[i].Tracks[t].Have)any=true;
                        if(book[i].OnDial!=any)hidden=false;
                        if(!any&&book[i].OnDial)hidden=false;
                    }
                    var fake=new Radio15Talk.Radio15Station{
                        Id="probe",Name="Probe",
                        Tracks=new[]{new Radio15Talk.Radio15Track{File="missing-probe.ogg",Have=false}},
                        Live=Array.Empty<int>(),Order=Array.Empty<int>()
                    };
                    fake.OnDial=false;
                    var one=new[]{fake};
                    var live2=new int[1];
                    if(Radio15Talk.Radio15Dial(one,live2)!=0)hidden=false;
                    if(n!=0&&!Directory.Exists(folder))hidden=false;
                    Check(hidden,"stations without files hidden");
                }else Check(false,"stations without files hidden");

                var orderSt=new Radio15Talk.Radio15Station{
                    Id="order",LiveCount=5,
                    Live=new[]{0,1,2,3,4},
                    Order=new int[5],
                    Tracks=new Radio15Talk.Radio15Track[5]
                };
                for(int i=0;i<5;i++)orderSt.Tracks[i]=new Radio15Talk.Radio15Track{Seconds=10+i,Have=true};
                Radio15Talk.Radio15Shuffle(orderSt,3);
                Check(Radio15Talk.Radio15NoRepeat(orderSt.Order,5,200),"order without repeats over 200 songs");

                float[] lens={10f,20f,30f};
                Radio15Talk.Radio15LocateLens(lens,3,25,out int song,out float local);
                bool clock=song==1&&Mathf.Abs(local-15f)<0.001f;
                Radio15Talk.Radio15LocateLens(lens,3,0,out song,out local);
                clock&=song==0&&local<0.001f;
                Radio15Talk.Radio15LocateLens(lens,3,10,out song,out local);
                clock&=song==1&&local<0.001f;
                Radio15Talk.Radio15LocateLens(lens,3,59.5,out song,out local);
                clock&=song==2&&Mathf.Abs(local-29.5f)<0.001f;
                Radio15Talk.Radio15LocateLens(lens,3,85,out song,out local);
                clock&=song==1&&Mathf.Abs(local-15f)<0.001f;
                Check(clock,"clock lands at the right song and second");

                bool broke=false;
                try{
                    broke=!Radio15Talk.Radio15Read("{",out _,out _);
                    broke&=!Radio15Talk.Radio15Read("{\"stations\":true}",out _,out _);
                    broke&=!Radio15Talk.Radio15Read("",out _,out _);
                }catch{broke=false;}
                Check(broke,"broken json handled");

                bool silent=radio15BookOk;
                if(read){
                    Radio15Talk.Radio15FindFiles(book,Path.Combine(folder,"__empty_probe__"));
                    var live=new int[Math.Max(1,book.Length)];
                    silent&=Radio15Talk.Radio15Dial(book,live)==0;
                    for(int i=0;i<book.Length;i++)if(book[i].OnDial)silent=false;
                }else silent=false;
                Check(silent,"empty music folder silent");

                if(fails==0)Debug.Log("PROBE PASS radio15");
                else Debug.Log("PROBE FAIL radio15 fails="+fails);
            }catch(Exception e){
                Debug.Log("PROBE FAIL radio15 exception "+e.GetType().Name);
            }
            radio15Hearing=true;StartCoroutine(Radio15Hear(fails));
        }
#endif
    }

    public sealed partial class Homecoming
    {
        internal bool Radio15Ready=>ready;
        internal bool Radio15Clean=>cleanFrame;
        internal bool Radio15InCabin=>!walking||aboard14||Coop16Riding&&!coop29OnBoat;
        internal bool Radio15PhoneUp=>up14;
        internal bool Radio15PhoneTalk=>sayTime14<sayLong14;
        // Police late update owns the ramp and skips phone rides.
        internal float Radio125PatrolGain=>street13On&&!aboard14?patrolGain76:1;
        // A call and a loudspeaker can overlap. Leave room for both with one dip.
        internal float Radio125SpeechGain=>Mathf.Min(Radio125PatrolGain,
            Radio15PhoneUp||Radio15PhoneTalk||Radio15MissionSaid>0?.18f:1);
        internal float Radio15MissionSaid=>Cine132Active?Mathf.Max(missions13SaidLeft,cine132LineLeft):missions13SaidLeft;
        internal bool Radio15HasFriend=>rideCar14!=null;
        internal bool Radio15Mask(Key key)=>Mask14(key);
        internal bool Radio15OverPhone=>Over14();
        internal Vector3 Radio15CabinPos{
            get{
                if(Coop16Riding&&!coop29OnBoat)return coop16Guests[coop16Seat].at+Vector3.up*.8f;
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
