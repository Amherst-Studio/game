using UnityEngine;
using System;
namespace Amherst
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class Soundscape:MonoBehaviour {
        volatile float velocity,target,engine,shore,storm,flow;
        float speed,volume,rumble,ripple,shower,river;
        double current,deep;
        uint waterSeed=91415;
        double t,phase,wind,low;
        uint seed=8427;
        int rate;
        // The stereo mix that replaces the old mono synth while the audio system runs (null: the original sound).
        volatile MixBus bus;
        internal void Attach(MixBus next){
            if(next!=null){
                var speaker=GetComponent<AudioSource>();
                var old=speaker.clip;
                speaker.Stop();
                speaker.clip=AudioClip.Create("Valley air stereo",rate,2,rate,false);
                speaker.loop=true;speaker.panStereo=0;speaker.Play();
                if(old!=null)Destroy(old);
            }
            bus=next;
        }
        void Awake(){
            rate=AudioSettings.outputSampleRate;
            var speaker=GetComponent<AudioSource>();
            speaker.clip=AudioClip.Create("Valley air",rate,1,rate,false);
            speaker.loop=true;speaker.spatialBlend=0;speaker.Play();
        }
        public void Level(float mph,bool foot,bool muted,bool pond,float wet,float falls){
            storm=wet;flow=falls;
            velocity=Math.Abs(mph);target=muted?0:.32f;engine=foot?0:1;shore=pond?1:0;
        }
        void OnAudioFilterRead(float[] data,int channels){
            if(rate==0)return;
            var mix=bus;
            if(mix!=null){mix.Render(data,channels);return;}
            for(int i=0;i<data.Length;i+=channels){
                double dt=1.0/rate;t+=dt;
                speed+=(velocity-speed)*.00036f;
                volume+=(target-volume)*.00068f;
                rumble+=(engine-rumble)*.00036f;
                ripple+=(shore-ripple)*.00021f;
                seed=unchecked(seed*1664525+1013904223);
                double noise=seed/2147483648.0-1;
                wind+=(noise-wind)*.071;low+=(wind-low)*.016;
                phase=(phase+6.2831853*dt*(33+speed*2.8+.26*Math.Sin(8*t)))%6.2831853;
                double motor=rumble*(.085+.0022*speed)*(Math.Sin(phase)+.38*Math.Sin(2*phase)+.21*Math.Sin(5*phase));
                double breeze=(.24+.016*speed+.33*ripple*(1+Math.Sin(t*1.9)))*wind+low*.72;
                double u=t%11.9,chirp=0;
                if(u<.49||u>1.23&&u<1.72){
                    if(u>1)u-=1.23;
                    chirp=.042*Math.Sin(u*(14730-4250*u)+9*Math.Sin(38*u))*Math.Pow(Math.Sin(Math.PI*u/.49),2);
                }
                shower+=(storm-shower)*.00021f;
                double spray=shower*(.093*noise+.72*wind+.37*low)*(.85+.15*Math.Sin(t*1.61));
                river+=(flow-river)*.00017f;
                double wash=0;
                if(river>.0001f){
                    waterSeed=unchecked(waterSeed*22695477+1);
                    double hiss=waterSeed/2147483648.0-1;
                    current+=(hiss-current)*.184;deep+=(current-deep)*.037;
                    wash=river*(.073*hiss+.54*current+.95*deep)*(.91+.065*Math.Sin(t*.91)+.034*Math.Sin(t*2.3));
                }
                float sample=(float)((motor+breeze+spray+wash+chirp*(1-shower))*volume);
                for(int c=0;c<channels;c++)data[i+c]=sample;
            }
        }
    }
}
