#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Video;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // -amherstTest -intro30Probe. For a synthetic clip set INTRO30_TEST_MOVIE
        // to an absolute path or put intro30-test.mp4 in the test output directory.
        string intro30File;
        bool intro30Nine,intro30Replay,intro30Faded;
        bool intro30FilmTest,intro30TitleSeen,intro30LogoFade;
        float intro30FirstScale,intro30LastScale;
        long intro30Previous=-1,intro30Drops;
        double intro30MaxLag,intro30Clock,intro30LastLag;
        float[] intro30Samples;
        float intro30Peak;
        VideoPlayer intro30OldPlayer;
        AudioSource intro30OldSound;
        RenderTexture intro30OldTexture;

        string Intro30ProbeFile(string path){
            Directory.CreateDirectory(TestFolder);
            intro30Samples=new float[1024];
            if(!File.Exists(path))path=Environment.GetEnvironmentVariable("INTRO30_TEST_MOVIE")??
                Path.Combine(TestFolder,"intro30-test.mp4");
            intro30File=Path.GetFullPath(path);
            intro30FilmTest=Intro30Select(intro30File,null)==Intro30Mode.Movie;
            Require(Intro30Select(intro30File,new Gfx15Options{intro30Off=true})==Intro30Mode.Off,"intro30 disabled");
            Require(Intro30Select(intro30File+".absent",new Gfx15Options())==Intro30Mode.Logo,"intro30 missing");
            return intro30File;
        }
        void Intro30LogoSample(float seconds){
            if(seconds<1.5f&&intro30Studio.style.opacity.value>.8f&&intro30Picture.style.opacity.value==0)
                intro30TitleSeen=intro30Studio.text=="AMHERST STUDIO";
            if(seconds>=2&&intro30Picture.image&&intro30Picture.style.opacity.value>.99f){
                intro30LastScale=intro30Picture.style.scale.value.value.x;
                if(intro30FirstScale==0){
                    intro30FirstScale=intro30LastScale;
                    StartCoroutine(Intro30Picture("intro30-logo.png"));
                }
            }
            if(seconds>5&&intro30Screen.style.opacity.value<1)intro30LogoFade=true;
        }
        void Intro30Sample(VideoPlayer v){
            if(intro30Replay)return;
            intro30OldPlayer=v;intro30OldSound=intro30Sound;intro30OldTexture=intro30Target;
            intro30Sound.GetOutputData(intro30Samples,0);
            foreach(float sample in intro30Samples)intro30Peak=Mathf.Max(intro30Peak,Mathf.Abs(sample));
            if(v.frame!=intro30Previous){
                if(intro30Previous>=0)intro30Drops+=Math.Max(0,v.frame-intro30Previous-1);
                intro30Previous=v.frame;
                intro30Clock=v.clockTime;
                intro30LastLag=Math.Abs(v.clockTime-v.time);
                intro30MaxLag=Math.Max(intro30MaxLag,intro30LastLag);
            }
            if(!intro30Nine&&v.time>=9){
                intro30Nine=true;
                StartCoroutine(Intro30Picture("intro30-9s.png"));
            }
            if(v.length>0&&v.clockTime>v.length-1&&intro30Screen.style.opacity.value<1)intro30Faded=true;
        }
        IEnumerator Intro30Picture(string file){
            yield return new WaitForEndOfFrame();
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            try{
                Require(shot!=null,"intro30 screen unavailable");
                File.WriteAllBytes(Path.Combine(TestFolder,file),shot.EncodeToPNG());
                float peak=0;
                for(int y=1;y<20;y++)for(int x=1;x<32;x++)
                    peak=Mathf.Max(peak,shot.GetPixel(x*shot.width/32,y*shot.height/20).maxColorComponent);
                Require(peak>.05f,"intro30 black picture");
            }finally{Destroy(shot);}
        }
        IEnumerator Intro30SkipTest(){
            intro30Town=true;
            town.Stream(player);town.Draw(lens);
            yield return new WaitForEndOfFrame();
            SaveView("intro30-handover.png");
            yield return null;
            if(intro30FilmTest){
                Require(intro30Nine&&intro30Clock>=9&&intro30Faded,"intro30 playback and dissolve");
                Require(intro30Peak>.00001f,"intro30 no audio samples");
                Require(intro30LastLag<.25,"intro30 picture did not catch up to DSP clock: "+intro30LastLag);
                Require(!intro30OldPlayer&&!intro30OldSound&&!intro30OldTexture,"intro30 natural release");
                Intro30Open(null);
                while(Intro30Playing){town.Stream(player);town.Draw(lens);yield return null;}
            }
            Require(intro30TitleSeen&&intro30FirstScale>0&&intro30LastScale>intro30FirstScale&&intro30LogoFade,
                "intro30 studio title, logo zoom and fade");
            Require(Time.realtimeSinceStartupAsDouble-intro30LogoStart>=5.99,"intro30 logo ended early");
            intro30Replay=true;
            if(intro30FilmTest)yield return Intro30PressTest(intro30File);
            yield return Intro30PressTest(null);
        }
        IEnumerator Intro30PressTest(string path){
            // Replay only long enough to exercise both real input edges.
            Intro30Open(path);
            while(Intro30Playing&&!intro30Started)yield return null;
            Require(Intro30Playing,"intro30 restart");
            var host=intro30Host;
            if(path!=null){intro30OldPlayer=intro30Video;intro30OldSound=intro30Sound;intro30OldTexture=intro30Target;}
            var keys=InputSystem.AddDevice<Keyboard>();
            try{
                InputSystem.QueueStateEvent(keys,new KeyboardState(Key.Escape));yield return null;
                Require(Intro30Playing&&intro30Hint.style.display.value==UnityEngine.UIElements.DisplayStyle.Flex,
                    "intro30 first press should only show Skip");
                InputSystem.QueueStateEvent(keys,new KeyboardState());yield return null;
                InputSystem.QueueStateEvent(keys,new KeyboardState(Key.Escape));yield return null;
                Require(!Intro30Playing&&!Actions.Tap(Cmd.Pause),"intro30 second press must skip and consume Escape");
                InputSystem.QueueStateEvent(keys,new KeyboardState());yield return null;
            }finally{InputSystem.RemoveDevice(keys);}
            Require(!host&&intro30Input==null&&intro30Picture==null,"intro30 overlay release");
        }
        IEnumerator Intro30Result(){
            yield return null;
            yield return null;
            Require(page==0&&!Actions.Tap(Cmd.Pause)&&Actions.Buttons.Exists(a=>a.enabled&&a.name=="Pause"),"intro30 leaked pause or input still disabled");
            Require(!intro30OldPlayer&&!intro30OldSound&&!intro30OldTexture&&intro30Input==null,"intro30 skip release");
            while(intro30OwnVolume)yield return null;
            Require(Mathf.Approximately(AudioListener.volume,intro30Volume),"intro30 listener level");
            Debug.Log(FormattableString.Invariant($"AMHERST intro30 PASS film={intro30FilmTest} logo=true audioPeak={intro30Peak:F5} dspPictureMaxMs={intro30MaxLag*1000:F1} skippedFrames={intro30Drops} twoPress=true released=true off=true missing=true"));
            Application.Quit();
        }
    }
}
#endif
