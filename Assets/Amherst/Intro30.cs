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
    public sealed partial class Homecoming
    {
        public bool Intro30Playing => intro30Host!=null;
        GameObject intro30Host;
        VideoPlayer intro30Video;
        AudioSource intro30Sound;
        RenderTexture intro30Target;
        VisualElement intro30Screen,intro30Hint;
        Image intro30Picture;
        Label intro30Button,intro30Studio;
        double intro30LogoStart,intro30PauseTime;
        IDisposable intro30Input;
        ButtonControl intro30Last;
        bool intro30Started,intro30Town,intro30Paused,intro30Ending,intro30OwnVolume,intro30Blocked;
        double intro30HintUntil,intro30Deadline;
        long intro30Frame;
        float intro30Volume;

        enum Intro30Mode { Off,Logo,Movie }
        static Intro30Mode Intro30Select(string path,Gfx15Options options)=>
            options?.intro30Off==true?Intro30Mode.Off:File.Exists(path)?Intro30Mode.Movie:Intro30Mode.Logo;

        void Intro30Begin(){
#if !UNITY_SERVER
            if(coop16ServerOn||Valley.Headless||Valley.Has("-coop16Join")||
                (Valley.Has("-amherstTest")&&!Valley.Probe("-intro30Probe")))return;
            string path=Path.Combine(Application.streamingAssetsPath,"Private","intro.mp4");
#if AMHERST_TESTS
            if(Valley.Probe("-intro30Probe"))path=Intro30ProbeFile(path);
#endif
            var mode=Intro30Select(path,testing?null:Gfx15Read());
            if(mode!=Intro30Mode.Off)Intro30Open(mode==Intro30Mode.Movie?path:null);
#endif
        }

        void Intro30Open(string path){
            intro30Host=new GameObject("Intro30");
            intro30Host.transform.SetParent(transform,false);
            intro30Host.SetActive(false);
            intro30Frame=-1;intro30Started=intro30Ending=false;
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
                intro30Button=intro30Hint.Q<Label>("button");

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
                    Intro30Logo(0);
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

        void Intro30Logo(float seconds){
            if(seconds>=6){Intro30Close();return;}
            intro30Studio.style.opacity=Mathf.SmoothStep(0,1,seconds/.25f)*Mathf.SmoothStep(0,1,(1.5f-seconds)/.25f);
            intro30Picture.style.opacity=Mathf.SmoothStep(0,1,(seconds-1.5f)/.45f);
            float zoom=Mathf.Lerp(.53f,.62f,(seconds-1.5f)/4.5f);
            intro30Picture.style.scale=new Scale(new Vector3(zoom,zoom,1));
            intro30Screen.style.opacity=Mathf.SmoothStep(0,1,6-seconds);
#if AMHERST_TESTS
            if(intro30File!=null&&!intro30Replay)Intro30LogoSample(seconds);
#endif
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
            if(!Intro30Playing||intro30Paused!=active)return;
            intro30Paused=!active;
            if(intro30Studio!=null){
                double now=Time.realtimeSinceStartupAsDouble;
                if(active)intro30LogoStart+=now-intro30PauseTime;
                else intro30PauseTime=now;
                return;
            }
            if(!active){if(intro30Video.isPlaying)intro30Video.Pause();}
            else{
                intro30Deadline=Time.realtimeSinceStartupAsDouble+15;
                if(intro30Video.isPrepared)intro30Video.Play();
            }
        }

        void Intro30Press(InputControl input){
            if(!Intro30Playing||intro30Paused||intro30Ending||!(input is ButtonControl button))return;
            var pad=input.device as Gamepad;
            var mouse=input.device as Mouse;
            if(pad==null&&mouse==null&&!(input.device is Keyboard))return;
            intro30Last=button;
            double now=Time.realtimeSinceStartupAsDouble;
            if(now<intro30HintUntil){intro30Ending=true;return;}
            intro30HintUntil=now+2;
            intro30Hint.style.display=DisplayStyle.Flex;
            intro30Button.EnableInClassList("pad",pad!=null);
            bool mouseIcon=mouse!=null&&(input==mouse.leftButton||input==mouse.rightButton||input==mouse.middleButton);
            intro30Button.style.display=mouseIcon?DisplayStyle.None:DisplayStyle.Flex;
            var icon=intro30Hint.Q("mouse");
            icon.style.display=mouseIcon?DisplayStyle.Flex:DisplayStyle.None;
            if(mouseIcon){
                icon.Q("left").EnableInClassList("pressed",input==mouse.leftButton);
                icon.Q("right").EnableInClassList("pressed",input==mouse.rightButton);
                icon.Q("middle").EnableInClassList("pressed",input==mouse.middleButton);
                return;
            }
            intro30Button.text=pad!=null?Pad16Hints.Name(input==pad.buttonSouth?"A":input==pad.buttonEast?"B":
                input==pad.buttonWest?"X":input==pad.buttonNorth?"Y":input==pad.startButton?"Menu":
                input==pad.selectButton?"View":input==pad.leftShoulder?"LB":input==pad.rightShoulder?"RB":
                input==pad.leftTrigger?"LT":input==pad.rightTrigger?"RT":input.displayName):
                input.shortDisplayName??input.displayName;
        }

        void Intro30Tick(){
            if(intro30Ending){Intro30Close();return;}
            if(intro30Paused)return;
            double now=Time.realtimeSinceStartupAsDouble;
            if(now>=intro30HintUntil)intro30Hint.style.display=DisplayStyle.None;
            if(intro30Studio!=null){Intro30Logo((float)(now-intro30LogoStart));return;}
            var v=intro30Video;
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
            if(v.length>0)intro30Screen.style.opacity=Mathf.Clamp01((float)(v.length-v.clockTime));
#if AMHERST_TESTS
            if(intro30File!=null)Intro30Sample(v);
#endif
        }
        void Intro30End(VideoPlayer v){if(v==intro30Video)intro30Ending=true;}
        void Intro30Error(VideoPlayer v,string message){if(v==intro30Video)Intro30Fail(message);}
        void Intro30Fail(string message){
            if(!Intro30Playing)return;
            Debug.LogWarning("AMHERST intro unavailable: "+message);
            Intro30Close();
            Intro30Restore();
        }
        void Intro30Close(){
            intro30Input?.Dispose();intro30Input=null;
            if(intro30Video){
                intro30Video.errorReceived-=Intro30Error;
                intro30Video.prepareCompleted-=Intro30Prepared;
                intro30Video.loopPointReached-=Intro30End;
                intro30Video.Stop();
                intro30Video.targetTexture=null;
            }
            if(intro30Picture!=null)intro30Picture.image=null;
            if(intro30Target){intro30Target.Release();Destroy(intro30Target);}
            if(intro30Host){intro30Host.SetActive(false);Destroy(intro30Host);}
            intro30Host=null;intro30Target=null;intro30Video=null;intro30Sound=null;
            intro30Hint=intro30Screen=null;intro30Picture=null;intro30Button=intro30Studio=null;
        }
        IEnumerator Intro30Enable(){
            yield return null;
            while(intro30Last!=null&&intro30Last.device.added&&intro30Last.isPressed)yield return null;
            intro30Last=null;
            Actions.Intro30Gameplay(true);
        }
        void Intro30Handover(){
            if(intro30Blocked)StartCoroutine(Intro30Enable());
            if(intro30OwnVolume)StartCoroutine(Intro30Fade());
#if AMHERST_TESTS
            if(intro30File!=null)StartCoroutine(Intro30Result());
#endif
        }
        IEnumerator Intro30Fade(){
            for(float t=0;t<1;t+=Time.unscaledDeltaTime){
                AudioListener.volume=intro30Volume*t;
                yield return null;
            }
            Intro30Restore();
        }
        void Intro30Restore(){
            if(!intro30OwnVolume)return;
            AudioListener.volume=intro30Volume;intro30OwnVolume=false;
        }
        void Intro30Dispose(){
            if(Intro30Playing)Intro30Close();
            Intro30Restore();
        }
    }
}
