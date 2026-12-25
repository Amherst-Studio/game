using UnityEngine;

namespace Amherst
{
    // The phone's voice and the few sounds of the ride, made from sines and noise like the horn of the
    // traffic (TrafficHorn.cs), added onto the finished mix. Nothing here allocates.
    public sealed class Phone14Sound:MonoBehaviour
    {
        public volatile float master;
        public volatile int sounded;
        volatile int askTone,askClick,askDoor;
        volatile bool ringback;
        int tone,toneKind,toneCount;volatile int nextKind,nextCount;volatile float nextLevel,clickLevel,doorLevel;
        int tookTone,tookClick,tookDoor;
        float toneAge=99,toneLevel,clickAge=99,doorAge=99,backAge;
        double a,b,c,hum,hum2;
        volatile float humLevel,humSpeed;float humNow,speedNow,low,rough;
        uint noise=2463534242;
        int rate;
        // Notes of the three tones: semitones above A4, one every step; 99 is a rest.
        static readonly int[][] tunes={new[]{-5,2,7,2,10,7},new[]{3,10},new[]{7,5,2,5,0,2,-2,0}};
        static readonly float[] steps={.17f,.24f,.115f};

        void Awake(){rate=AudioSettings.outputSampleRate;}
        public void Ring(int kind,float level,int times){nextKind=kind;nextLevel=level;nextCount=times;askTone++;}
        public void Chime(float level){nextKind=1;nextLevel=level;nextCount=1;askTone++;}
        public void Click(float level){clickLevel=level;askClick++;}
        public void Hang(){clickLevel=.9f;askClick++;}
        public void Door(float level){doorLevel=level;askDoor++;}
        public void Ringback(bool on)=>ringback=on;
        public void Hum(float level,float speed){humLevel=level;humSpeed=speed;}

        float Noise(){noise^=noise<<13;noise^=noise>>17;noise^=noise<<5;return noise*(2f/uint.MaxValue)-1;}
        static float Sine(ref double phase,float hertz,float dt){phase+=hertz*dt;phase-=(int)phase;return Mathf.Sin((float)phase*6.2831853f);}
        void OnAudioFilterRead(float[] data,int channels){
            if(rate<=0||channels<1)return;
            if(tookTone!=askTone){tookTone=askTone;toneKind=nextKind;toneLevel=nextLevel;toneCount=nextCount;toneAge=0;tone++;sounded++;}
            if(tookClick!=askClick){tookClick=askClick;clickAge=0;}
            if(tookDoor!=askDoor){tookDoor=askDoor;doorAge=0;sounded++;}
            float gain=master*MixBus.UiVolume,dt=1f/rate;
            int frames=data.Length/channels;
            var tune=tunes[toneKind];float step=steps[toneKind],whole=tune.Length*step+.5f;
            for(int i=0;i<frames;i++){
                float s=0;
                if(toneAge<whole*toneCount){
                    float t=toneAge%whole;int n=(int)(t/step);
                    float into=n<tune.Length?t-n*step:t-(tune.Length-1)*step;
                    int note=tune[Mathf.Min(n,tune.Length-1)];
                    float hertz=880*Mathf.Pow(2,(note-3)/12f);
                    float env=Mathf.Clamp01(into/.004f)*Mathf.Exp(-into*(toneKind==2?11:7));
                    s+=(Sine(ref a,hertz,dt)+.32f*Sine(ref b,hertz*2.004f,dt)*Mathf.Exp(-into*14))*env*.085f*toneLevel;
                    toneAge+=dt;
                }
                if(ringback){
                    // Two seconds on, some seconds off, as heard in the receiver.
                    float t=backAge%5.2f;backAge+=dt;
                    if(t<1.9f){float env=Mathf.Clamp01(t/.02f)*Mathf.Clamp01((1.9f-t)/.03f);s+=(Sine(ref a,440,dt)+Sine(ref c,480,dt))*.022f*env;}
                }else backAge=0;
                if(clickAge<.03f){s+=Mathf.Sin(clickAge*6.2831853f*1900)*Mathf.Exp(-clickAge*260)*.05f*clickLevel;clickAge+=dt;}
                if(doorAge<.4f){
                    // Latch and thump.
                    float t=doorAge;doorAge+=dt;
                    low+=(Noise()-low)*.05f;
                    s+=(Mathf.Sin(t*6.2831853f*(78-60*t))*Mathf.Exp(-t*17)*.34f+low*Mathf.Exp(-t*24)*.5f+(t<.012f?Noise()*.10f:0))*doorLevel;
                }
                // The engine through the floor and the wheels on the road, heard from the seat.
                humNow+=(humLevel-humNow)*dt*3;speedNow+=(humSpeed-speedNow)*dt*2;
                if(humNow>.002f){
                    float gear=speedNow<6?speedNow/6:speedNow<12?.45f+.55f*(speedNow-6)/6:.55f+.35f*Mathf.Clamp01((speedNow-12)/12);
                    float hertz=33+34*gear;
                    rough+=(Noise()-rough)*(.02f+.0016f*speedNow);
                    s+=((Sine(ref hum,hertz,dt)+.42f*Sine(ref hum2,hertz*2,dt))*.040f+rough*.012f*speedNow)*humNow;
                }
                s*=gain;
                if(s==0)continue;
                int o=i*channels;
                for(int k=0;k<channels&&k<2;k++)data[o+k]=Mathf.Clamp(data[o+k]+s,-.97f,.97f);
            }
        }
    }
}
