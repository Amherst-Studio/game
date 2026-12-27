using UnityEngine;
using System;
namespace Amherst
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class Soundscape:MonoBehaviour {
        volatile MixBus bus;
        AudioClip carrier23;
        internal void Attach(MixBus next){
            bus=next;
            var speaker=GetComponent<AudioSource>();
            speaker.Stop();
            if(carrier23)Destroy(carrier23);
            if(next==null)return;
            carrier23=AudioClip.Create("Valley air stereo",next.sampleRate,2,next.sampleRate,false);
            speaker.clip=carrier23;
            speaker.loop=true;speaker.spatialBlend=0;speaker.Play();
        }
        void OnAudioFilterRead(float[] data,int channels){
            var mix=bus;
            if(mix!=null)mix.Render(data,channels);
            else Array.Clear(data,0,data.Length);
        }
    }
}
