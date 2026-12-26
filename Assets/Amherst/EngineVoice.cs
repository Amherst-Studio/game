using System;

namespace Amherst
{
    // An rpm-driven four-stroke: partials of the camshaft frequency (rpm/120), so the firing order
    // sits at partial = cylinders, with half orders for the lumpy idle, plus exhaust and intake noise.
    public sealed class EngineVoice
    {
        const int Partials=32;
        readonly int rate;
        readonly AudioState s;
        Noise noise;
        readonly float[] amp=new float[Partials+1],step=new float[Partials+1],colour=new float[Partials+1];
        float phase,rpm=850,load,throttle,on,time,exhaust,exhaust2,level,intakeGain,exhaustGain;
        Svf intake;
        int startsSeen;float starter=9,starterPhase;
        public EngineVoice(int rate,AudioState state,int seed){
            this.rate=rate;s=state;noise=new Noise(seed);
            for(int k=1;k<=Partials;k++)colour[k]=.35f+.65f*Valley.Hash01(k,seed);
        }
        public void Render(float[] left,float[] right,int n){
            float dt=(float)n/rate;
            if(s.starts!=startsSeen){startsSeen=s.starts;starter=0;}
            float fast=1-(float)Math.Exp(-dt/.045f),slow=1-(float)Math.Exp(-dt/.09f);
            float wantedOn=starter<.4f?0:s.engineOn;
            rpm+=(Math.Max(600,s.rpm)-rpm)*fast;
            load+=(s.load-load)*slow;throttle+=(s.throttle-throttle)*slow;
            on+=(wantedOn-on)*(1-(float)Math.Exp(-dt/(wantedOn>on?.08f:.14f)));
            time+=dt;
            bool audible=on>.001f||level>.0001f;
            if(starter<.5f){
                for(int i=0;i<n;i++){
                    starter+=1f/rate;starterPhase+=165f/rate;
                    float e=Math.Min(1,starter*40)*Math.Max(0,Math.Min(1,(.5f-starter)*12));
                    float churn=.6f+.4f*Dsp.Sin(starter*11);
                    float v=e*churn*(.035f*Dsp.Sin(starterPhase)+.018f*Dsp.Sin(starterPhase*3.02f)+.012f*noise.White());
                    left[i]+=v;right[i]+=v;
                }
            }
            if(!audible){level=0;return;}
            float idle=Math.Max(0,Math.Min(1,(1500-rpm)/600));
            float wobble=1+idle*(.017f*Dsp.Sin(time*1.35f)+.006f*noise.White());
            float turn=rpm*wobble/120f;
            int fire=(int)s.cylinders;
            int half=fire/2;
            float bright=.3f+.7f*load;
            float cut=380+1500*load+rpm*.14f;
            float f1=fire==8?170:135,f2=fire==8?620:470;
            float sum=0;
            for(int k=1;k<=Partials;k++){
                float hz=k*turn,a;
                if(k==fire)a=1;
                else if(k==fire*2)a=.6f*bright;
                else if(k==fire*3)a=.34f*bright*bright;
                else if(k==fire*4)a=.2f*bright*bright;
                else if(k==half)a=.30f+.12f*idle;
                else if(half>1&&k%half==0)a=.16f*bright;
                else if(k%2==0)a=(.09f+.07f*idle)*colour[k];
                else a=(.035f+.07f*idle)*colour[k];
                float d1=(hz-f1)/90,d2=(hz-f2)/230,x=hz/cut;
                a*=(1+1.1f/(1+d1*d1*d1*d1)+.8f/(1+d2*d2*d2*d2))/(1+x*x);
                // Keep the sub-bass from eating headroom that small speakers cannot use.
                a*=Math.Min(1,hz/45f);
                if(hz>rate*.4f)a=0;
                step[k]=(a-amp[k])/n;
                sum+=a*a;
            }
            // Loudness follows load and revs, not the number of audible partials.
            float target=on*(.064f+.075f*load+.030f*Math.Min(1,rpm/5000))/(float)Math.Sqrt(Math.Max(.6f,sum*.5f));
            float levelStep=(target-level)/n;
            float exhaustTo=on*(.05f+.13f*load),intakeTo=on*.16f*throttle*throttle*Math.Min(1,rpm/3500);
            float exhaustStep=(exhaustTo-exhaustGain)/n,intakeStep=(intakeTo-intakeGain)/n;
            float a1=Dsp.Coef(260+rpm*.22f+600*load,rate);
            intake.Set(320+rpm*.26f,1.4f,rate);
            float advance=turn/rate;
            for(int i=0;i<n;i++){
                phase+=advance;if(phase>=1)phase-=1;
                level+=levelStep;exhaustGain+=exhaustStep;intakeGain+=intakeStep;
                float v=0;
                for(int k=1;k<=Partials;k++){
                    amp[k]+=step[k];
                    if(amp[k]>.004f)v+=amp[k]*Dsp.Sin(k*phase);
                }
                float pulse=Math.Max(0,Dsp.Sin(fire*phase));pulse*=pulse;pulse*=pulse;
                float white=noise.White();
                exhaust+=(white-exhaust)*a1;exhaust2+=(exhaust-exhaust2)*a1;
                float rasp=exhaust2*(.3f+1.7f*pulse)*exhaustGain;
                float suck=intake.Band(noise.White())*intakeGain;
                float tone=v*level;
                left[i]+=tone+rasp+suck*1.12f;
                right[i]+=tone+rasp*.92f+suck*.82f;
            }
        }
    }
}
