using System;
using System.Diagnostics;

namespace Amherst
{
    // Stereo mixer that runs wholly on the audio thread. The main thread only writes plain floats
    // (targets) into AudioState; voices smooth them here. No Unity objects and no allocation in Render.
    public sealed class MixBus
    {
        // Per-bus volume, readable and writable from anywhere (menus, settings).
        public static float EngineVolume=1,TyreVolume=1,AmbienceVolume=1,UiVolume=1;
        public const int Block=64,BusCount=4;
        public readonly AudioState state=new AudioState();
        public readonly EngineVoice engine;
        public readonly RoadVoice road;
        public readonly AirVoice air;
        public volatile TownSound.Mixer town;
        readonly float[] el=new float[Block],er=new float[Block],tl=new float[Block],tr=new float[Block],
            al=new float[Block],ar=new float[Block],ul=new float[Block],ur=new float[Block];
        readonly float[][] all;
        float gEngine,gTyre,gAir,gUi,master;
        float dcInL,dcInR,dcL,dcR,envelope;
        readonly float dcPole,attack,release;
        // Probe tap: the final mix, interleaved stereo, preallocated by the probe.
        public float[] tap;
        public volatile int tapCount;
        public volatile bool tapping,silent;
        public long calls,ticks,worstTicks,frames,nans,late;
        public int sampleRate,lastChannels,lastLength;
        // UI bus: a soft two-note chime other systems may ask for.
        public volatile int chime;
        int chimeSeen;float chimeT=9,chimeA,chimeB;

        public MixBus(int rate,int seed){
            sampleRate=rate;
            engine=new EngineVoice(rate,state,seed);
            road=new RoadVoice(rate,state,seed+1);
            air=new AirVoice(rate,state,seed+2);
            all=new[]{el,er,tl,tr,al,ar,ul,ur};
            dcPole=1-(float)(2*Math.PI*12/rate);
            attack=1-(float)Math.Exp(-1.0/(.002*rate));
            release=1-(float)Math.Exp(-1.0/(.18*rate));
        }
        // Constant-power pan law, pan -1 (left) .. 1 (right).
        public static void Pan(float pan,out float left,out float right){
            float a=(Math.Max(-1,Math.Min(1,pan))+1)*.7853982f;
            left=(float)Math.Cos(a);right=(float)Math.Sin(a);
        }
        public void Render(float[] data,int channels){
            long began=Stopwatch.GetTimestamp();
            if(channels<1)return;
            int total=data.Length/channels;
            lastChannels=channels;lastLength=total;
            float k=1-(float)Math.Exp(-(double)Block/(.03*sampleRate));
            for(int at=0;at<total;at+=Block){
                int n=Math.Min(Block,total-at);
                Array.Clear(el,0,n);Array.Clear(er,0,n);Array.Clear(tl,0,n);Array.Clear(tr,0,n);
                Array.Clear(al,0,n);Array.Clear(ar,0,n);Array.Clear(ul,0,n);Array.Clear(ur,0,n);
                var townMix=town;
                if(townMix==null){engine.Render(el,er,n);road.Render(tl,tr,n);}
                air.Render(al,ar,n);
                if(townMix!=null)townMix.Render(all,n);
                Chime(ul,ur,n);
                float e=gEngine,t=gTyre,a=gAir,u=gUi,m=master;
                gEngine+=(EngineVolume-gEngine)*k;gTyre+=(TyreVolume-gTyre)*k;
                gAir+=(AmbienceVolume-gAir)*k;gUi+=(UiVolume-gUi)*k;
                master+=(state.master-master)*k;
                if(state.master<=0&&master<.0002f)master=0;
                float inv=1f/n;
                for(int i=0;i<n;i++){
                    float f=(i+1)*inv;
                    float ge=e+(gEngine-e)*f,gt=t+(gTyre-t)*f,ga=a+(gAir-a)*f,gu=u+(gUi-u)*f,gm=m+(master-m)*f;
                    float l=el[i]*ge+tl[i]*gt+al[i]*ga+ul[i]*gu,r=er[i]*ge+tr[i]*gt+ar[i]*ga+ur[i]*gu;
                    if(l!=l||r!=r){nans++;l=r=0;}
                    // DC blocker
                    float ol=l-dcInL+dcPole*dcL,or=r-dcInR+dcPole*dcR;
                    dcInL=l;dcInR=r;dcL=ol;dcR=or;
                    l=ol*gm;r=or*gm;
                    // Linked peak limiter, then a soft knee that can never pass .95.
                    float peak=Math.Max(Math.Abs(l),Math.Abs(r));
                    envelope+=(peak-envelope)*(peak>envelope?attack:release);
                    if(envelope>.62f){float cut=.62f/envelope;l*=cut;r*=cut;}
                    l=Soft(l);r=Soft(r);
                    int o=(at+i)*channels;
                    if(channels==1)data[o]=(l+r)*.5f;
                    else{
                        data[o]=l;data[o+1]=r;
                        for(int c=2;c<channels;c++)data[o+c]=0;
                    }
                }
            }
            frames+=total;
            if(tapping&&tap!=null){
                int w=tapCount;
                for(int i=0;i<total&&w+1<tap.Length;i++){
                    tap[w++]=data[i*channels];tap[w++]=data[i*channels+(channels>1?1:0)];
                }
                tapCount=w;
            }
            if(silent)Array.Clear(data,0,data.Length);
            long spent=Stopwatch.GetTimestamp()-began;
            calls++;ticks+=spent;if(spent>worstTicks)worstTicks=spent;
            if(spent>Stopwatch.Frequency/100)late++;
        }
        static float Soft(float x){
            float a=Math.Abs(x);
            if(a<=.7f)return x;
            float over=(a-.7f)/.25f;
            a=.7f+.25f*(over/(1+over));
            return x<0?-a:a;
        }
        void Chime(float[] l,float[] r,int n){
            if(chime!=chimeSeen){chimeSeen=chime;chimeT=0;chimeA=chimeB=0;}
            if(chimeT>1.2f)return;
            float dt=1f/sampleRate;
            for(int i=0;i<n;i++){
                chimeT+=dt;
                chimeA+=523.25f*dt;chimeB+=783.99f*dt;
                float first=Math.Min(1,chimeT*200)*(float)Math.Exp(-chimeT*6);
                float second=chimeT<.13f?0:Math.Min(1,(chimeT-.13f)*200)*(float)Math.Exp(-(chimeT-.13f)*4.5f);
                float s=.09f*(first*Dsp.Sin(chimeA)+second*Dsp.Sin(chimeB));
                l[i]+=s;r[i]+=s;
            }
        }
    }

    // Targets written by the main thread, read by the audio thread. Aligned floats only.
    public sealed class AudioState
    {
        public float master;
        // engine
        public float rpm=850,load,throttle,engineOn,cylinders=8;
        public int starts;
        // road
        public float speed,looseLeft,looseRight,hardLeft=1,hardRight=1,wood,water,skid,skidLoose,wet,roofRain,openTop=1,windNoise,rolling;
        public int thuds;
        public float thudStrength;
        // ambience (gains 0..1)
        public float wind,gust,leaves,traffic,murmur,lap,lapPan,falls,fallsPan,crickets,cricketCount=6,rain,rainNear,indoor,cutoff=16000,air=1;
    }

    static class Dsp
    {
        static readonly float[] table=Build();
        static float[] Build(){
            var t=new float[4097];
            for(int i=0;i<t.Length;i++)t[i]=(float)Math.Sin(2*Math.PI*i/4096);
            return t;
        }
        // Sine of a phase given in cycles (non-negative).
        public static float Sin(float cycles){
            float x=(cycles-(int)cycles)*4096;
            int i=(int)x;
            if(i<0){x+=4096;i+=4096;}
            i&=4095;
            float f=x-(int)x;
            return table[i]+(table[i+1]-table[i])*f;
        }
        public static float Coef(float hz,int rate)=>1-(float)Math.Exp(-6.2831853*hz/rate);
    }

    struct Noise
    {
        uint s;
        public Noise(int seed){s=Valley.Hash(unchecked((uint)seed*2654435761u+17u))|1u;}
        uint Next(){s^=s<<13;s^=s>>17;s^=s<<5;return s;}
        public float White()=>(int)Next()*(1f/2147483648f);
        public float Unit()=>(Next()>>8)*(1f/16777216f);
    }

    // Topology-preserving state variable filter.
    struct Svf
    {
        float a1,a2,a3,k,c1,c2;
        public void Set(float hz,float q,int rate){
            float g=(float)Math.Tan(Math.PI*Math.Min(hz,rate*.45f)/rate);
            k=1/q;a1=1/(1+g*(g+k));a2=g*a1;a3=g*a2;
        }
        // Unity-peak band pass.
        public float Band(float x){
            float v3=x-c2,v1=a1*c1+a2*v3,v2=c2+a2*c1+a3*v3;
            c1=2*v1-c1;c2=2*v2-c2;
            return k*v1;
        }
    }
}
