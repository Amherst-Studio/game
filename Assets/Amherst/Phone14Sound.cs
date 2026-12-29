using UnityEngine;

namespace Amherst
{
    public sealed class Phone14Sound:MonoBehaviour
    {
        public float master;
        public int sounded;
        AudioSource effects,motor,wheels;
        AudioClip door;
        bool calling76;
        int repeats76;
        double nextRing76;
        float humLevel,humSpeed,humNow,speedNow;
        uint noise=2463534242;
        int rate;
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

        float Noise(){noise^=noise<<13;noise^=noise>>17;noise^=noise<<5;return noise*(2f/uint.MaxValue)-1;}

        void Awake(){
            rate=AudioSettings.outputSampleRate;
            if(rate<=0)return;
            effects=Source("Phone");
            float low=0,rough=0;
            door=Clip("Door",.4f,t=>{
                low+=(Noise()-low)*.05f;
                return Mathf.Sin(t*6.2831853f*(78-60*t))*Mathf.Exp(-t*17)*.34f+low*Mathf.Exp(-t*24)*.5f+(t<.012f?Noise()*.10f:0);
            });
            motor=Source("Ride",Clip("Ride hum",1,t=>(Mathf.Sin(t*6.2831853f*33)+.42f*Mathf.Sin(t*6.2831853f*66))*.040f));
            // Road noise follows speed independently of the gear changes.
            wheels=Source("Wheels",Clip("Ride noise",2,t=>{
                rough+=(Noise()-rough)*.04f;
                return rough*Mathf.Clamp01(Mathf.Min(t,2-t)*100);
            }));
        }

        // Menus pause the world mix. Keep interface sounds on the existing 2D phone channel.
        internal AudioSource Interface76=>effects;
        internal bool Cue76(Voice76.Line76 line,int take){
            if(!effects||!effects.isActiveAndEnabled||MixBus.UiVolume<=0)return false;
            effects.volume=.9f*MixBus.UiVolume;
            effects.pitch=(take&1)==0?1.012f:.988f;
            effects.PlayOneShot(line.clip,line.gain);
            line.last=Time.unscaledTime;
            return true;
        }
        public void Ring(int kind){
            repeats76=kind;
            Homecoming.Ui76("ring");
            nextRing76=AudioSettings.dspTime+.35;
            sounded++;
        }
        public void Chime(){Homecoming.Ui76("message");sounded++;}
        public void Door(float level){if(effects!=null){effects.PlayOneShot(door,level);sounded++;}}
        public void Ringback(bool on){
            calling76=on;
            repeats76=0;
            if(on)nextRing76=AudioSettings.dspTime;
        }
        public void Hum(float level,float speed){humLevel=level;humSpeed=speed;}

        void LateUpdate(){
            if(effects==null)return;
            float gain=master*MixBus.UiVolume;
            effects.volume=Homecoming.Game&&!Homecoming.Game.InterfaceMuted76?.9f*MixBus.UiVolume:0;
            if((calling76||repeats76>0)&&AudioSettings.dspTime>=nextRing76){
                Homecoming.Ui76("ring");
                if(repeats76>0)repeats76--;
                nextRing76=AudioSettings.dspTime+(calling76?5.2:.35);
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
            if(door!=null)Destroy(door);
            foreach(var source in new[]{effects,motor,wheels}){
                if(source==null)continue;
                if(source.clip!=null)Destroy(source.clip);
                Destroy(source.gameObject);
            }
        }
    }
}
