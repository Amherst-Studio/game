using UnityEngine;

namespace Amherst
{
    public sealed class Phone14Sound:MonoBehaviour
    {
        public float master;
        public int sounded;
        AudioSource effects,receiver,motor,wheels;
        readonly AudioClip[] tones=new AudioClip[tunes.Length];
        AudioClip click,door;
        AudioClip ringing;
        int repeats;
        double repeatAt;
        float ringLevel;
        float humLevel,humSpeed,humNow,speedNow;
        uint noise=2463534242;
        int rate;
        static readonly int[][] tunes={new[]{-5,2,7,2,10,7},new[]{3,10},new[]{7,5,2,5,0,2,-2,0}};
        static readonly float[] steps={.17f,.24f,.115f};

        AudioSource Source(string label,AudioClip loop=null){
            var child=new GameObject(label);
            child.transform.SetParent(transform,false);
            var source=child.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
            source.volume=0;
            source.loop=loop!=null;
            source.clip=loop;
            return source;
        }

        AudioClip Clip(string label,float seconds,System.Func<float,float> sample){
            // The original phone mix wrote the same sample to both stereo channels.
            int frames=Mathf.RoundToInt(seconds*rate);
            var data=new float[frames*2];
            for(int i=0;i<frames;i++)data[2*i]=data[2*i+1]=sample((float)i/rate);
            var clip=AudioClip.Create(label,frames,2,rate,false);
            clip.SetData(data,0);
            return clip;
        }

        AudioClip Tone(int kind){
            var tune=tunes[kind];
            float step=steps[kind];
            double a=0,b=0;
            return Clip("Phone tone "+kind,tune.Length*step+.5f,t=>{
                int n=Mathf.Min((int)(t/step),tune.Length-1);
                float into=t-n*step;
                float hertz=880*Mathf.Pow(2,(tune[n]-3)/12f);
                float env=Mathf.Clamp01(into/.004f)*Mathf.Exp(-into*(kind==2?11:7));
                return (Sine(ref a,hertz)+.32f*Sine(ref b,hertz*2.004f)*Mathf.Exp(-into*14))*env*.085f;
            });
        }

        float Noise(){noise^=noise<<13;noise^=noise>>17;noise^=noise<<5;return noise*(2f/uint.MaxValue)-1;}
        float Sine(ref double phase,float hertz){phase+=hertz/rate;phase-=(int)phase;return Mathf.Sin((float)phase*6.2831853f);}

        void Awake(){
            rate=AudioSettings.outputSampleRate;
            if(rate<=0)return;
            effects=Source("Phone");
            for(int i=0;i<tones.Length;i++)tones[i]=Tone(i);
            click=Clip("Click",.03f,t=>Mathf.Sin(t*6.2831853f*1900)*Mathf.Exp(-t*260)*.05f);
            float low=0,rough=0;
            door=Clip("Door",.4f,t=>{
                low+=(Noise()-low)*.05f;
                return Mathf.Sin(t*6.2831853f*(78-60*t))*Mathf.Exp(-t*17)*.34f+low*Mathf.Exp(-t*24)*.5f+(t<.012f?Noise()*.10f:0);
            });
            receiver=Source("Receiver",Clip("Ringback",5.2f,t=>{
                if(t>=1.9f)return 0;
                float env=Mathf.Clamp01(t/.02f)*Mathf.Clamp01((1.9f-t)/.03f);
                return (Mathf.Sin(t*6.2831853f*440)+Mathf.Sin(t*6.2831853f*480))*.022f*env;
            }));
            motor=Source("Ride",Clip("Ride hum",1,t=>(Mathf.Sin(t*6.2831853f*33)+.42f*Mathf.Sin(t*6.2831853f*66))*.040f));
            // Road noise follows speed independently of the gear changes.
            wheels=Source("Wheels",Clip("Ride noise",2,t=>{
                rough+=(Noise()-rough)*.04f;
                return rough*Mathf.Clamp01(Mathf.Min(t,2-t)*100);
            }));
        }

        public void Ring(int kind,float level,int times){
            if(effects==null)return;
            if(times<=0)return;
            ringing=tones[kind];
            ringLevel=level;
            repeats=times-1;
            repeatAt=AudioSettings.dspTime+ringing.length;
            effects.PlayOneShot(ringing,level);
            sounded++;
        }
        public void Chime(float level)=>Ring(1,level,1);
        public void Click(float level){if(effects!=null)effects.PlayOneShot(click,level);}
        public void Hang()=>Click(.9f);
        public void Door(float level){if(effects!=null){effects.PlayOneShot(door,level);sounded++;}}
        public void Ringback(bool on){
            if(receiver==null)return;
            if(on){if(!receiver.isPlaying)receiver.Play();}
            else receiver.Stop();
        }
        public void Hum(float level,float speed){humLevel=level;humSpeed=speed;}

        void LateUpdate(){
            if(effects==null)return;
            float gain=master*MixBus.UiVolume;
            effects.volume=receiver.volume=gain;
            if(repeats>0&&AudioSettings.dspTime>=repeatAt){
                effects.PlayOneShot(ringing,ringLevel);
                repeats--;
                repeatAt+=ringing.length;
            }
            humNow+=(humLevel-humNow)*(1-Mathf.Exp(-3*Time.unscaledDeltaTime));
            speedNow+=(humSpeed-speedNow)*(1-Mathf.Exp(-2*Time.unscaledDeltaTime));
            if(humNow<=.002f){
                if(motor.isPlaying){motor.Stop();wheels.Stop();}
                return;
            }
            float gear=speedNow<6?speedNow/6:speedNow<12?.45f+.55f*(speedNow-6)/6:.55f+.35f*Mathf.Clamp01((speedNow-12)/12);
            motor.pitch=(33+34*gear)/33;
            motor.volume=gain*humNow;
            wheels.volume=gain*humNow*.012f*speedNow*Mathf.Sqrt((.02f+.0016f*speedNow)/.04f);
            if(!motor.isPlaying){motor.Play();wheels.Play();}
        }

        void OnDestroy(){
            foreach(var clip in tones)if(clip!=null)Destroy(clip);
            if(click!=null)Destroy(click);
            if(door!=null)Destroy(door);
            foreach(var source in new[]{effects,receiver,motor,wheels}){
                if(source==null)continue;
                if(source.clip!=null)Destroy(source.clip);
                Destroy(source.gameObject);
            }
        }
    }
}
