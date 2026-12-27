using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The portraits end before the audio. Drop the picture here, keeping
        // the original soundtrack over the first ten seconds of the bus.
        const double SquadPictureEnd=68.82;
        VideoPlayer squad;
        RenderTexture squadScreen;

        void SquadPicture(){
            var panel=Hud.Layer("loading");
            float w=Hud.W,h=Hud.H,s=Mathf.Min(w/16,h/9);
            panel.Block(0,0,w,h,0,Color.black);
            if(squad!=null&&squad.frame>=0)
                panel.Block((w-16*s)/2,(h-9*s)/2,16*s,9*s,0,Color.white,squadScreen);
            OpeningHint(panel);
        }

        void SquadStop(){
            Hud.Paint-=SquadPicture;
            if(squad!=null){
                squad.Stop();
                squad.targetTexture=null;
                Destroy(squad.gameObject);
                squad=null;
            }
            if(squadScreen!=null){
                squadScreen.Release();
                Destroy(squadScreen);
                squadScreen=null;
            }
        }

        IEnumerator SquadIntro(bool check){
            string movie=Path.Combine(Application.streamingAssetsPath,"Amherst","Squad.mp4");
            // The film shows friends, so it comes from the private repository. Without it the bus scene follows at once.
            if(!File.Exists(movie)){Debug.Log("AMHERST opening without the film");yield break;}
            var host=new GameObject("Amherst opening");
            host.transform.SetParent(transform,false);
            squad=host.AddComponent<VideoPlayer>();
            squad.playOnAwake=false;
            squad.source=VideoSource.Url;
            squad.url=new System.Uri(movie).AbsoluteUri;
            squad.waitForFirstFrame=true;
            squad.isLooping=false;
            squad.renderMode=VideoRenderMode.RenderTexture;
            squadScreen=new RenderTexture(1920,1080,0,RenderTextureFormat.ARGB32);
            squadScreen.Create();
            squad.targetTexture=squadScreen;
            var track=host.AddComponent<AudioSource>();
            track.playOnAwake=false;track.spatialBlend=0;track.ignoreListenerPause=true;track.mute=mute;
            squad.audioOutputMode=VideoAudioOutputMode.AudioSource;
            squad.controlledAudioTrackCount=1;
            squad.EnableAudioTrack(0,true);
            squad.SetTargetAudioSource(0,track);
            bool error=false,wasPaused=AudioListener.pause;
            squad.errorReceived+=(_,reason)=>{error=true;Debug.LogWarning("AMHERST movie: "+reason);};
            Hud.Paint+=SquadPicture;
            AudioListener.pause=true;
            try{
                squad.Prepare();
                double last=-1;
                float still=0;      // counted in frames, so switching to another app does not end the film
                bool playing=false;
                int sample=0;
                double[] points={2,11,18,66};
                while(!error&&squad.time<SquadPictureEnd){
                    if(!check&&Actions.Tap(Cmd.JumpBrake))break;
                    if(!playing&&squad.isPrepared){
                        squad.Play();playing=true;
                        Debug.Log($"AMHERST squad ready {squad.width}x{squad.height} audio={squad.audioTrackCount}");
                    }
                    still+=Mathf.Min(.1f,Time.unscaledDeltaTime);
                    if(squad.time>last){last=squad.time;still=0;}
                    if(still>10){Debug.LogWarning("AMHERST movie stalled");break;}
#if AMHERST_TESTS
                    if(check&&sample<points.Length&&squad.time>=points[sample]){
                        yield return new WaitForEndOfFrame();
                        SchoolFrame(9000+sample++);
                    }
#endif
                    yield return null;
                }
                Debug.Log($"AMHERST squad end {squad.time:F2} samples={sample}");
#if AMHERST_TESTS
                if(check)Require(!error&&sample==points.Length&&squad.time>=SquadPictureEnd,"movie playback incomplete");
#endif
            }finally{
                AudioListener.pause=wasPaused;
                Hud.Paint-=SquadPicture;
                if(error||squad.time<SquadPictureEnd)SquadStop();
            }
            // Consume the skip press before entering the next independent shot.
            yield return null;
        }
    }
}
