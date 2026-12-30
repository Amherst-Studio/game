using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;
using UnityEngine.Video;

namespace Amherst
{
    // The one film player and the one skip hint. A returning player gets the studio logo or our film, or with
    // "Intro movie" off neither, then the game. A new one gets the film (or the logo) over the loading, and the school bus of OpeningSchool.cs stands
    // ready under it: the picture drops, the sound carries on, and the same hint skips the bus.
    public sealed partial class Homecoming
    {
        public bool Intro30Playing => intro30Host!=null;
        GameObject intro30Host;
        VideoPlayer intro30Video;
        AudioSource intro30Sound;
        RenderTexture intro30Target;
        VisualElement intro30Screen,intro30Hint;
        Image intro30Picture;
        Label intro30Studio;
        double intro30LogoStart,intro30PauseTime;
        IDisposable intro30Input;
        ButtonControl intro30Last;
        bool intro30Started,intro30Paused,intro30Skip,intro30OwnVolume,intro30Blocked;
        bool intro30Fresh,intro30Clear;
        Coroutine intro30Fader,intro30Enabler;
        string intro30Root;
        // The faces in the film end here; its sound carries on over the first ten seconds of the bus.
        const double Intro30PictureEnd=68.82;
        internal bool Intro30Covers=>Intro30Playing&&!intro30Clear;
        bool Intro30Skipped=>Intro30Playing&&intro30Clear&&intro30Skip&&!soundFading72;
        double intro30HintUntil,intro30Deadline;
        long intro30Frame;
        float intro30Volume;

        // One film, never two: ours, and for a new game without it the friends' film. null shows the studio logo.
        static string Intro30Film(string root,bool fresh){
            string ours=Path.Combine(root,"Private","intro.mp4"),theirs=Path.Combine(root,"Amherst","Squad.mp4");
            if(File.Exists(ours))return ours;
            return fresh&&File.Exists(theirs)?theirs:null;
        }
        // A new game, and a game saved before there was an opening. Never with friends.
        static bool OpeningDue(Progress save,Func<string,bool> has)=>
            !has("-coop16Join")&&!has("-coop16Host")&&(save==null||!save.opening);
        // "Intro movie: Off" leaves a returning player with neither film nor logo. A new game keeps its opening.
        static bool Intro30Shown(bool fresh,bool off)=>fresh||!off;
        bool OpeningBusThere=>File.Exists(Path.Combine(Application.streamingAssetsPath,"Amherst","schoolbus.bin"));

        void Intro30Begin(){
#if !UNITY_SERVER
            if(coop16ServerOn||Valley.Headless||Valley.Probe("-start72Probe")||Valley.Has("-coop16Join")||
                (Valley.Has("-amherstTest")&&!Valley.Probe("-intro30Probe")))return;
            string json=U4Save.Get(SaveKey);
            bool fresh=!testing&&OpeningBusThere&&OpeningDue(json==null?null:JsonUtility.FromJson<Progress>(json),Valley.Has);
            // The intro runs before graphics setup. First launches and unreadable
            // profiles use the default until Gfx15Choose selects hardware settings.
            bool movieOff=!testing && Gfx15Read()?.intro30Off==true;
            if(Intro30Shown(fresh,movieOff))Intro30Open(fresh);
#endif
        }

        void Intro30Open(bool fresh){
            if(Intro30Playing)Intro30Close();
            if(intro30Fader!=null){StopCoroutine(intro30Fader);intro30Fader=null;}
            if(intro30Enabler!=null){StopCoroutine(intro30Enabler);intro30Enabler=null;}
            string path=Intro30Film(intro30Root??Application.streamingAssetsPath,fresh);
            intro30Last=null;
            intro30Fresh=fresh;
            intro30Host=new GameObject("Intro30");
            intro30Host.transform.SetParent(transform,false);
            intro30Host.SetActive(false);
            intro30Frame=-1;intro30Started=intro30Skip=intro30Clear=false;
            intro30Paused=!Application.isFocused&&!testing;
            intro30HintUntil=0;
            intro30Deadline=Time.realtimeSinceStartupAsDouble+15;
            try{
                var doc=intro30Host.AddComponent<UIDocument>();
                doc.panelSettings=Resources.Load<PanelSettings>("AmherstPanel");
                doc.visualTreeAsset=Resources.Load<VisualTreeAsset>("Intro30");
                doc.sortingOrder=100;
                intro30Host.SetActive(true);
                intro30Screen=doc.rootVisualElement;
                intro30Screen.styleSheets.Add(Resources.Load<StyleSheet>("Intro30Styles"));
                intro30Picture=intro30Screen.Q<Image>("picture");
                intro30Picture.scaleMode=ScaleMode.ScaleToFit;
                intro30Hint=intro30Screen.Q("skip");
                BindHint72(intro30Screen);

                // Leave the DSP running. Only the score source carrying the film bypasses the gate.
                if(!intro30OwnVolume){intro30Volume=AudioListener.volume;intro30OwnVolume=true;}
                AudioListener.volume=0;
                Actions.Intro30Gameplay(false);intro30Blocked=true;
                intro30Input=Actions.Intro30Listen(Intro30Press);
                if(path==null){
                    intro30Picture.image=Resources.Load<Texture2D>("Intro30Logo");
                    if(!intro30Picture.image){Intro30Fail("Missing studio logo");return;}
                    intro30Studio=intro30Screen.Q<Label>("studio");
                    intro30Studio.style.display=DisplayStyle.Flex;
                    intro30PauseTime=intro30LogoStart=Time.realtimeSinceStartupAsDouble;
                    Intro30Logo(intro30LogoStart);
                    intro30Started=true;
                    return;
                }
                intro30Sound=Score17.MusicSource(intro30Host,false,intro30Volume);
                intro30Sound.ignoreListenerVolume=true;
                string saved=U4Save.Get(SaveKey);
                intro30Sound.mute=saved!=null&&JsonUtility.FromJson<Progress>(saved).mute;
                var v=intro30Video=intro30Host.AddComponent<VideoPlayer>();
                v.playOnAwake=false;v.isLooping=false;
                v.source=VideoSource.Url;
                v.url=new Uri(path).AbsoluteUri;
                v.renderMode=VideoRenderMode.RenderTexture;
                v.audioOutputMode=VideoAudioOutputMode.AudioSource;
                v.controlledAudioTrackCount=1;
                v.SetTargetAudioSource(0,intro30Sound);
                v.timeUpdateMode=VideoTimeUpdateMode.DSPTime;
                v.skipOnDrop=true;
                v.waitForFirstFrame=true;
                v.errorReceived+=Intro30Error;
                v.prepareCompleted+=Intro30Prepared;
                v.loopPointReached+=Intro30End;
                v.Prepare();
            }catch(Exception e){Intro30Fail(e.Message);}
        }

        void Intro30Logo(double now){
            float seconds=(float)(now-intro30LogoStart);
            if(seconds>=6){if(intro30Fresh)Intro30Cut(false);else Intro30Close();return;}
            intro30Studio.style.opacity=Mathf.SmoothStep(0,1,seconds/.25f)*Mathf.SmoothStep(0,1,(1.5f-seconds)/.25f);
            intro30Picture.style.opacity=Mathf.SmoothStep(0,1,(seconds-1.5f)/.45f);
            float zoom=Mathf.Lerp(.53f,.62f,(seconds-1.5f)/4.5f);
            intro30Picture.style.scale=new Scale(new Vector3(zoom,zoom,1));
            intro30Screen.style.opacity=Mathf.SmoothStep(0,1,6-seconds);
#if AMHERST_TESTS
            Intro30LogoSample(seconds);
#endif
        }

        // The picture goes and the bus shows. The overlay stays for the skip hint; a film that was not skipped
        // plays its sound out.
        void Intro30Cut(bool sound){
            intro30Clear=true;intro30Skip=false;held72=null;intro30HintUntil=0;
            intro30Screen.Q("cinema").style.backgroundColor=Color.clear;
            intro30Screen.style.opacity=1;
            intro30Hint.style.display=DisplayStyle.None;
            intro30Picture.style.display=DisplayStyle.None;
            if(intro30Studio!=null)intro30Studio.style.display=DisplayStyle.None;
            if(!sound)Intro30Release();
            Intro30FadeIn();
        }

        void Intro30Prepared(VideoPlayer v){
            if(v!=intro30Video)return;
            try{
                if(v.width==0||v.height==0||v.audioTrackCount==0){Intro30Fail("Missing video or sound track");return;}
                intro30Target=new RenderTexture((int)v.width,(int)v.height,0,RenderTextureFormat.ARGB32);
                if(!intro30Target.Create()){Intro30Fail("Cannot allocate picture");return;}
                v.targetTexture=intro30Target;
                if(!intro30Paused)v.Play();
            }catch(Exception e){Intro30Fail(e.Message);}
        }

        void Intro30Focus(bool active){
            if(!active){held72=null;fill72=0;ring72?.MarkDirtyRepaint();}
            if(!Intro30Playing||intro30Paused!=active)return;
            intro30Paused=!active;
            if(intro30Studio!=null){
                double now=Time.realtimeSinceStartupAsDouble;
                if(active)intro30LogoStart+=now-intro30PauseTime;
                else intro30PauseTime=now;
                return;
            }
            if(!intro30Video)return;
            if(!active){if(intro30Video.isPlaying)intro30Video.Pause();}
            else{
                intro30Deadline=Time.realtimeSinceStartupAsDouble+15;
                if(intro30Video.isPrepared)intro30Video.Play();
            }
        }

        ButtonControl held72;
        double pressed72;
        float fill72;
        VisualElement hint72,ring72;
        Label key72;
        void BindHint72(VisualElement root){
            hint72=root.Q("skip");
            key72=hint72.Q<Label>("button");
            ring72=hint72.Q("hold72");
            ring72.generateVisualContent-=DrawHold72;
            ring72.generateVisualContent+=DrawHold72;
            held72=null;fill72=0;
        }
        void DrawHold72(MeshGenerationContext context)=>Arc72(context,0,fill72);
        void DrawWait72(MeshGenerationContext context)=>Arc72(context,Time.unscaledTime*180,.26f);
        static void Arc72(MeshGenerationContext context,float angle,float amount){
            var pen=context.painter2D;
            pen.lineWidth=2;
            pen.strokeColor=new Color(1,1,1,.25f);
            pen.BeginPath();pen.Arc(new Vector2(13,13),10,0,360);pen.Stroke();
            if(amount<=0)return;
            pen.strokeColor=new Color(1,.75f,.24f);
            pen.BeginPath();pen.Arc(new Vector2(13,13),10,angle-90,angle-90+360*amount);pen.Stroke();
        }
        void Intro30Press(InputControl input){
            if((!testing&&!Application.isFocused)||intro30Paused||intro30Skip||!(input is ButtonControl button)||hint72==null)return;
            if(!Intro30Covers&&(!openingOn&&!active72||black72>0))return;
            bool pad=input.device is Gamepad;
            if(!pad&&!(input.device is Keyboard)&&!(input.device is Mouse))return;
            double now=Time.realtimeSinceStartupAsDouble;
            intro30HintUntil=now+4;
            hint72.style.display=DisplayStyle.Flex;
            key72.EnableInClassList("pad",pad);
            bool valid=Actions.Skip72(button);
            key72.text=pad?Pad16Hints.Text("{Cancel}"):PadGlyph.Path(valid?"<Keyboard>/"+input.name:"<Keyboard>/enter");
            if(valid){held72=button;pressed72=now;}
        }
        bool soundFading72;
        IEnumerator SkipSound72(){
            soundFading72=true;
            var source=intro30Sound;
            float volume=source.volume;
            double start=Time.realtimeSinceStartupAsDouble;
            while(source&&source==intro30Sound){
                float t=(float)(Time.realtimeSinceStartupAsDouble-start)/.3f;
                source.volume=volume*Mathf.Clamp01(1-t);
                if(t>=1)break;
                yield return null;
            }
            soundFading72=false;
            if(source&&source==intro30Sound){
                if(intro30Fresh)Intro30Release();else Intro30Close();
            }
        }
        void Intro30Tick(){
            if(intro30Paused||hint72==null)return;
            double now=Time.realtimeSinceStartupAsDouble;
            if(now>=intro30HintUntil&&hint72.style.display.value==DisplayStyle.Flex)hint72.style.display=DisplayStyle.None;
            if(held72!=null&&(!held72.device.added||!held72.isPressed))held72=null;
            float fill=held72==null?0:Mathf.Clamp01((float)((now-pressed72)/.8));
            if(fill!=fill72){fill72=fill;ring72.MarkDirtyRepaint();}
            if(fill>=1){
                intro30Last=held72;held72=null;
                hint72.style.display=DisplayStyle.None;
                if(!Intro30Covers){
                    if(openingOn){
                        if(intro30Sound&&intro30Video)StartCoroutine(SkipSound72());
                        intro30Skip=true;
                    }
                    else skipZoom72=true;
                    return;
                }
                bool sound=intro30Sound&&intro30Started;
                Intro30Cut(sound);
                if(sound)StartCoroutine(SkipSound72());
                else if(!intro30Fresh)Intro30Close();
                return;
            }
            if(!Intro30Covers)return;
            if(intro30Skip){if(intro30Fresh)Intro30Cut(false);else Intro30Close();return;}
            if(intro30Studio!=null){Intro30Logo(now);return;}
            var v=intro30Video;
            if(!v)return;
            if(v.isPrepared&&v.frame>=0&&v.frame!=intro30Frame){
                intro30Frame=v.frame;
                intro30Deadline=now+12;
                if(!intro30Started){
                    intro30Started=true;
                    intro30Picture.image=intro30Target;
                }
            }
            if(now>intro30Deadline){Intro30Fail("Playback stalled");return;}
            if(!intro30Started)return;
            if(intro30Fresh){if(v.time>=Intro30PictureEnd)Intro30Cut(true);}
            else if(v.length>0)intro30Screen.style.opacity=Mathf.Clamp01((float)(v.length-v.clockTime));
#if AMHERST_TESTS
            Intro30Sample(v);
#endif
        }
        void Intro30End(VideoPlayer v){
            if(v!=intro30Video)return;
            if(intro30Clear)Intro30Release();else intro30Skip=true;
        }
        void Intro30Error(VideoPlayer v,string message){if(v==intro30Video)Intro30Fail(message);}
        void Intro30Fail(string message){
            if(!Intro30Playing)return;
            Debug.LogWarning("AMHERST intro unavailable: "+message);
            // Before a bus the overlay stays, so that the bus can still be skipped.
            if(intro30Fresh&&intro30Input!=null){Intro30Release();intro30Started=true;intro30Skip=!intro30Clear;return;}
            Intro30Close();
            Intro30Restore();
        }
        void Intro30Release(){
            if(intro30Video){
                intro30Video.errorReceived-=Intro30Error;
                intro30Video.prepareCompleted-=Intro30Prepared;
                intro30Video.loopPointReached-=Intro30End;
                intro30Video.Stop();
                intro30Video.targetTexture=null;
                Destroy(intro30Video);
            }
            if(intro30Sound)intro30Sound.Stop();
            if(intro30Picture!=null)intro30Picture.image=null;
            if(intro30Target){intro30Target.Release();Destroy(intro30Target);}
            intro30Target=null;intro30Video=null;
        }
        void Intro30Close(){
            intro30Input?.Dispose();intro30Input=null;hint72=null;intro30Paused=false;
            Intro30Release();
            if(intro30Host){intro30Host.SetActive(false);Destroy(intro30Host);}
            intro30Host=null;intro30Sound=null;
            intro30Hint=intro30Screen=null;intro30Picture=null;intro30Studio=null;
        }
        // The opening is over, or there was none to go on with: the overlay goes and the player takes over.
        void Intro30Done(){
            if(Intro30Playing)Intro30Close();
            intro30Fresh=false;
            Intro30Handover();
        }
        IEnumerator Intro30Enable(){
            yield return null;
            Actions.Intro30Gameplay(true);
            if(intro30Last!=null&&intro30Last.device.added&&intro30Last.isPressed){
                var held=Actions.Intro30SkipButton(intro30Last);
                while(intro30Last.device.added&&intro30Last.isPressed)yield return null;
                foreach(var action in held)action.Enable();
            }
            intro30Last=null;
            intro30Enabler=null;
        }
        void Intro30Handover(){
            if(intro30Blocked){intro30Blocked=false;intro30Enabler=StartCoroutine(Intro30Enable());}
            Intro30FadeIn();
        }
        void Intro30FadeIn(){if(intro30OwnVolume&&intro30Fader==null)intro30Fader=StartCoroutine(Intro30Fade());}
        IEnumerator Intro30Fade(){
            for(float t=0;t<1;t+=Time.unscaledDeltaTime){
                AudioListener.volume=intro30Volume*t;
                yield return null;
            }
            Intro30Restore();
            intro30Fader=null;
        }
        void Intro30Restore(){
            if(!intro30OwnVolume)return;
            AudioListener.volume=intro30Volume;intro30OwnVolume=false;
        }
        partial void Switch30ReadIntro(ref bool playing)=>playing=Intro30Playing||openingOn;
        void Intro30Dispose(){
            if(Intro30Playing)Intro30Close();
            Intro30Restore();
        }
    }
}
