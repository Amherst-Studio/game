using UnityEngine;

namespace Amherst
{
    // A car horn voice for the traffic. It sits after Soundscape on the same
    // AudioSource, so it is added onto the finished stereo mix and follows the
    // same mute. Nothing here allocates.
    public sealed class TrafficHorn:MonoBehaviour
    {
        const int Voices=3;
        readonly float[] age=new float[Voices],level=new float[Voices],left=new float[Voices],right=new float[Voices],pitch=new float[Voices];
        readonly int[] taps=new int[Voices];
        readonly double[] low=new double[Voices],high=new double[Voices];
        // Main thread writes one request, the audio thread takes it.
        volatile int asked;
        float askLevel,askPan,askPitch;int askTaps;
        int taken,next,rate;
        public volatile float master;
        public volatile int sounded;
        void Awake(){
            rate=AudioSettings.outputSampleRate;
            for(int i=0;i<Voices;i++)age[i]=99;
        }
        public void Honk(float volume,float pan,int count,float tune){
            askLevel=volume;askPan=pan;askTaps=count;askPitch=tune;asked++;
        }
        void OnAudioFilterRead(float[] data,int channels){
            if(rate<=0||channels<1)return;
            if(taken!=asked){
                taken=asked;
                int v=next;next=(next+1)%Voices;
                age[v]=0;level[v]=askLevel;taps[v]=askTaps;pitch[v]=askPitch;
                MixBus.Pan(askPan,out left[v],out right[v]);
                low[v]=high[v]=0;sounded++;
            }
            float gain=master*MixBus.AmbienceVolume;
            float dt=1f/rate;
            int frames=data.Length/channels;
            for(int v=0;v<Voices;v++){
                float end=taps[v]>1?.52f:.36f;
                if(age[v]>end)continue;
                for(int i=0;i<frames;i++){
                    float t=age[v];age[v]+=dt;
                    if(t>end)break;
                    // One blast, or two short taps.
                    float local=taps[v]>1?(t<.2f?t:t<.3f?-1:t-.3f):t;
                    float span=taps[v]>1?.2f:.36f;
                    if(local<0)continue;
                    float env=Mathf.Clamp01(local/.03f)*Mathf.Clamp01((span-local)/.05f);
                    low[v]+=420*pitch[v]*dt;high[v]+=520*pitch[v]*dt;
                    float a=(float)(low[v]-(int)low[v])*6.2831853f,b=(float)(high[v]-(int)high[v])*6.2831853f;
                    float s=(Mathf.Sin(a)+.45f*Mathf.Sin(2*a)+.2f*Mathf.Sin(3*a)+Mathf.Sin(b)+.45f*Mathf.Sin(2*b)+.2f*Mathf.Sin(3*b))*.075f*env*level[v]*gain;
                    int o=i*channels;
                    if(channels==1)data[o]=Mathf.Clamp(data[o]+s,-.97f,.97f);
                    else{
                        data[o]=Mathf.Clamp(data[o]+s*left[v],-.97f,.97f);
                        data[o+1]=Mathf.Clamp(data[o+1]+s*right[v],-.97f,.97f);
                    }
                }
            }
        }
    }
}
