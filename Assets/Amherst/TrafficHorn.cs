using UnityEngine;

namespace Amherst
{
    public sealed class TrafficHorn:MonoBehaviour
    {
        const int Voices=3;
        readonly AudioSource[] sources=new AudioSource[Voices];
        readonly float[] level=new float[Voices];
        AudioClip blast,pair;
        int next;
        public float master;
        public int sounded;

        static AudioClip MakeHorn(int rate,bool twice){
            var samples=new float[Mathf.RoundToInt(rate*(twice?.52f:.36f))];
            for(int i=0;i<samples.Length;i++){
                float t=(float)i/rate;
                float local=twice&&t>=.3f?t-.3f:t;
                float span=twice?.2f:.36f;
                float env=Mathf.Clamp01(local/.03f)*Mathf.Clamp01((span-local)/.05f);
                float a=local*420*2*Mathf.PI,b=local*520*2*Mathf.PI;
                samples[i]=(Mathf.Sin(a)+.45f*Mathf.Sin(2*a)+.2f*Mathf.Sin(3*a)+Mathf.Sin(b)+.45f*Mathf.Sin(2*b)+.2f*Mathf.Sin(3*b))*.075f*env;
            }
            var clip=AudioClip.Create(twice?"Horn taps":"Horn",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        void Awake(){
            int rate=AudioSettings.outputSampleRate;
            if(rate<=0)return;
            blast=MakeHorn(rate,false);
            pair=MakeHorn(rate,true);
            // Unity indexes custom rolloff by distance / maxDistance.
            const float range=220;
            var curve=new AnimationCurve();
            for(int i=0;i<=40;i++){
                float x=i/40f,gain=1/(1+x*range/22);
                float slope=-range/22*gain*gain;
                curve.AddKey(new Keyframe(x,gain,slope,slope));
            }
            for(int i=0;i<Voices;i++){
                var child=new GameObject("Traffic horn");
                child.transform.SetParent(transform,false);
                var source=sources[i]=child.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.spatialBlend=1;
                source.dopplerLevel=0;
                source.maxDistance=range;
                source.rolloffMode=AudioRolloffMode.Custom;
                source.SetCustomCurve(AudioSourceCurveType.CustomRolloff,curve);
            }
        }

        // The player horn caller supplies a centred pan. Track the car in 3D instead.
        AudioSource playerHorn;
        public void Honk(float volume,float pan,int count,float tune){
            if(!isActiveAndEnabled||blast==null)return;
            var source=sources[next];
            Honk(Valley.CarPos,volume,count,tune);
            playerHorn=source;
        }

        public void Honk(Vector3 position,float volume,int count,float tune){
            if(!isActiveAndEnabled||blast==null)return;
            int v=next;
            next=(next+1)%Voices;
            var source=sources[v];
            if(source==playerHorn)playerHorn=null;
            source.Stop();
            source.transform.position=position;
            source.clip=count>1?pair:blast;
            source.pitch=tune;
            level[v]=volume;
            source.volume=volume*master*MixBus.AmbienceVolume;
            source.Play();
            sounded++;
        }

        void LateUpdate(){
            if(playerHorn!=null&&playerHorn.isPlaying)playerHorn.transform.position=Valley.CarPos;
            for(int i=0;i<Voices;i++)
                if(sources[i]!=null)sources[i].volume=level[i]*master*MixBus.AmbienceVolume;
        }

        void OnDisable(){
            foreach(var source in sources)if(source!=null)source.Stop();
        }

        void OnDestroy(){
            foreach(var source in sources)if(source!=null)Destroy(source.gameObject);
            if(blast!=null)Destroy(blast);
            if(pair!=null)Destroy(pair);
        }
    }
}
