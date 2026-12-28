#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using UnityEngine.Video;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // -amherstTest -intro30Probe (or -openingProbe): the returning player here, the new one in OpeningProbe.cs.
        // The film is INTRO30_TEST_MOVIE, else intro30-test.mp4 in the test output directory, else the game's own.
        string intro30With,intro30Without;
        bool intro30TitleSeen,intro30LogoFade;
        float intro30FirstScale,intro30LastScale,intro30Peak;
        readonly float[] intro30Samples=new float[1024];

        void Intro30LogoSample(float seconds){
            if(seconds<1.5f&&intro30Studio.style.opacity.value>.8f&&intro30Picture.style.opacity.value==0)
                intro30TitleSeen=intro30Studio.text=="AMHERST STUDIO";
            if(seconds>=2&&intro30Picture.style.opacity.value>.99f){
                intro30LastScale=intro30Picture.style.scale.value.value.x;
                if(intro30FirstScale==0)intro30FirstScale=intro30LastScale;
            }
            if(seconds>5&&intro30Screen.style.opacity.value<1)intro30LogoFade=true;
        }
        void Intro30Sample(VideoPlayer v){
            intro30Sound.GetOutputData(intro30Samples,0);
            foreach(float sample in intro30Samples)intro30Peak=Mathf.Max(intro30Peak,Mathf.Abs(sample));
        }

        // Two test films folders, one with a film and one without.
        bool Intro30Folders(){
            intro30With=Path.Combine(TestFolder,"films");
            intro30Without=Path.Combine(TestFolder,"no-films");
            Directory.CreateDirectory(Path.Combine(intro30With,"Private"));
            Directory.CreateDirectory(intro30Without);
            string movie=Environment.GetEnvironmentVariable("INTRO30_TEST_MOVIE");
            if(!File.Exists(movie))movie=Path.Combine(TestFolder,"intro30-test.mp4");
            if(!File.Exists(movie))movie=Intro30Film(Application.streamingAssetsPath,true);
            if(movie==null)return false;
            File.Copy(movie,Path.Combine(intro30With,"Private","intro.mp4"),true);
            return true;
        }

        // Any button shows the hint, a second one within two seconds skips.
        IEnumerator Intro30Twice(InputDevice device,Action<bool,string> line){
            void Send(bool down){
                if(device is Gamepad pad)InputSystem.QueueStateEvent(pad,down?new GamepadState(GamepadButton.South):new GamepadState());
                else InputSystem.QueueStateEvent((Keyboard)device,down?new KeyboardState(Key.Escape):new KeyboardState());
            }
            Send(true);yield return null;
            line(Intro30Playing&&!intro30Skip&&intro30Hint.style.display.value==DisplayStyle.Flex,
                "first "+device.layout+" press only shows the hint");
            Send(false);yield return null;
            Send(true);yield return null;
            Send(false);yield return null;
        }

        bool Intro30Back=>!Intro30Playing&&intro30Input==null&&!intro30OwnVolume&&!Actions.Tap(Cmd.Pause)&&
            Actions.Buttons.Exists(a=>a.enabled&&a.name=="Pause");

        IEnumerator Intro30Returning(bool haveFilm,InputDevice keys,Action<bool,string> line){
            Func<string,bool> alone=_=>false;
            line(!OpeningDue(null,f=>f=="-coop16Join")&&!OpeningDue(null,f=>f=="-coop16Host"),"a guest or a host gets no bus opening");
            line(OpeningDue(null,alone)&&OpeningDue(new Progress(),alone)&&!OpeningDue(new Progress{opening=true},alone),
                "due for a new game and an old save only");
            string theirs=Path.Combine(intro30Without,"Amherst","Squad.mp4");
            Directory.CreateDirectory(Path.GetDirectoryName(theirs));
            File.WriteAllText(theirs,"");
            line(Intro30Film(intro30Without,true)==theirs&&Intro30Film(intro30Without,false)==null,
                "the friends' film is for a new game only");
            File.Delete(theirs);
            line(!Intro30Shown(false,true)&&Intro30Shown(true,true)&&Intro30Shown(false,false),
                "switched off: nothing for a returning player, the opening for a new one");

            // Without a film: the whole studio logo.
            intro30Root=intro30Without;
            intro30TitleSeen=intro30LogoFade=false;intro30FirstScale=intro30LastScale=0;
            Intro30Open(false);intro30Under=true;
            float began=Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(3);
            yield return new WaitForEndOfFrame();
            SaveView("intro30-logo.png");
            InputSystem.QueueStateEvent((Keyboard)keys,new KeyboardState(Key.W));
            while(Intro30Playing&&Time.realtimeSinceStartup-began<20)yield return null;
            float took=Time.realtimeSinceStartup-began;
            line(intro30TitleSeen&&intro30LastScale>intro30FirstScale&&intro30LogoFade&&took>=5.9f&&took<8,
                FormattableString.Invariant($"returning without film: studio title, logo, fade in {took:F1} s"));
            Intro30Handover();
            yield return new WaitForSecondsRealtime(1.3f);
            line(!openingOn&&Intro30Back,"holding the hint key leaves Pause available after the logo");
            InputSystem.QueueStateEvent((Keyboard)keys,new KeyboardState());
            yield return null;

            // With the film, skipped while it plays.
            if(!haveFilm)yield break;
            intro30Root=intro30With;intro30Peak=0;
            Intro30Open(false);intro30Under=true;
            began=Time.realtimeSinceStartup;
            while(Intro30Playing&&!intro30Started&&Time.realtimeSinceStartup-began<20)yield return null;
            yield return new WaitForSecondsRealtime(2);
            var video=intro30Video;var picture=intro30Target;
            line(video&&video.isPlaying&&intro30Peak>.00001f,"returning with film: it plays with sound");
            yield return new WaitForEndOfFrame();
            SaveView("private-film.png");
            yield return Intro30Twice(keys,line);
            yield return null;
            line(!video&&!picture&&!openingOn&&!Intro30Playing,"skip 1, during the film: gone at once, no bus");
            Intro30Handover();
            yield return new WaitForSecondsRealtime(1.3f);
            line(Intro30Back,"after the skip: controls and sound back, no pause from the press");
        }
    }
}
#endif
