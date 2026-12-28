using UnityEngine;
using Damage31=Amherst.Wreck31Damage;

namespace Amherst
{
    internal sealed partial class Spray18
    {
        // Reuse the project's soft, animated smoke sheets. One pool for all vehicles.
        ParticleSystem wreck31Flame,wreck31Soot;
        void Wreck31Init(){
            wreck31Soot=Puffs("Exhaust soot","TyreSmoke",440,2,1,1.5f,3.4f,.4f,CrashFade);
            wreck31Flame=Puffs("Petrol fire","Steam",440,.55f,.45f,2.3f,1.35f,.65f,CrashFade);
            var colour=wreck31Flame.colorOverLifetime;
            var ramp=new Gradient();
            ramp.SetKeys(new[]{new GradientColorKey(new Color(1,.88f,.32f),0),new GradientColorKey(new Color(1,.34f,.025f),.45f),
                new GradientColorKey(new Color(.8f,.045f,.008f),1)},new[]{new GradientAlphaKey(.5f,0),new GradientAlphaKey(1,.2f),new GradientAlphaKey(0,1)});
            colour.color=new ParticleSystem.MinMaxGradient(ramp);
            var ink=wreck31Flame.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            if(ink.HasProperty("_BaseColor"))ink.SetColor("_BaseColor",new Color(5,3,1,1));
        }
        internal void Wreck31Puff(Vector3 at,Vector3 velocity,float size,float life,bool fire){
            var p=new ParticleSystem.EmitParams{position=at,velocity=velocity,startSize=size,startLifetime=life,
                startColor=fire?Color.white:new Color(.085f,.078f,.071f,.91f)};
            (fire?wreck31Flame:wreck31Soot).Emit(p,1);
        }
    }

    public sealed partial class Homecoming
    {
        sealed class Wreck31Voice {
            public AudioSource audio;
            public Light light;
        }
        readonly Wreck31Voice[] wreck31Voices=new Wreck31Voice[12];
        readonly AudioClip[] wreck31Loops=new AudioClip[3];
        static AudioClip Wreck31Loop(int kind){
            const int rate=22050;
            var samples=new float[rate*2];
            var rng=new System.Random(311+kind);float low=0;
            for(int i=0;i<samples.Length;i++){
                float t=i/(float)rate,n=(float)rng.NextDouble()*2-1;
                low+=(n-low)*.15f;
                float knock=Mathf.Repeat(t*9,1),pulse=Mathf.Exp(-knock*14);
                float clink=Mathf.Sin(t*2*Mathf.PI*1343)*.25f+n*.42f;
                float crackle=Mathf.Abs(n)>.997f?n*.56f:0;
                samples[i]=kind==0?clink*pulse:kind==1?low*.6f+clink*pulse+Mathf.Exp(-t*27)*n*.57f:
                    low*.94f+crackle+.18f*Mathf.Sin(t*2*Mathf.PI*870)*Mathf.Exp(-Mathf.Repeat(t*3,1)*6);
            }
            var clip=AudioClip.Create(kind==0?"Loose panel":kind==1?"Misfire":"Fire alarm",samples.Length,1,rate,false);
            clip.SetData(samples,0);return clip;
        }
        void Wreck31Pool(){
            if(Valley.Headless||wreck31Voices[0]!=null)return;
            for(int i=0;i<wreck31Loops.Length;i++)wreck31Loops[i]=Wreck31Loop(i);
            for(int i=0;i<wreck31Voices.Length;i++){
                var go=new GameObject("Car damage sound and fire");go.transform.SetParent(transform,false);
                var v=wreck31Voices[i]=new Wreck31Voice();
                v.audio=go.AddComponent<AudioSource>();v.audio.playOnAwake=false;v.audio.loop=true;v.audio.spatialBlend=1;
                v.audio.minDistance=3;v.audio.maxDistance=65;v.audio.dopplerLevel=.25f;
                v.light=go.AddComponent<Light>();v.light.enabled=false;v.light.type=LightType.Point;
                v.light.shadows=LightShadows.None;v.light.color=new Color(1,.29f,.045f);v.light.range=6;
            }
        }
        void Wreck31Quiet(int start=0){
            for(int i=start;i<wreck31Voices.Length;i++){
                var v=wreck31Voices[i];if(v==null)break;
                if(v.audio.isPlaying)v.audio.Stop();
                v.light.enabled=false;
            }
        }
        readonly System.Collections.Generic.List<MeshRenderer> wreck31Panels=new System.Collections.Generic.List<MeshRenderer>(200);
        MaterialPropertyBlock wreck31Black;
        bool wreck31Painted;
        void Wreck31PaintOwn(){
            bool burnt=Wreck31At(Wreck31Own(Coop16Me))?.exploded==true;
            if(wreck31Painted==burnt||!car||Valley.Headless)return;
            wreck31Painted=burnt;
            if(burnt)car.GetComponentsInChildren(true,wreck31Panels);
            Wreck31Char(wreck31Panels,burnt);
        }
        void Wreck31Char(System.Collections.Generic.List<MeshRenderer> panels,bool burnt){
            if(wreck31Black==null){
                wreck31Black=new MaterialPropertyBlock();
                wreck31Black.SetColor("_BaseColor",new Color(.026f,.023f,.021f));
                wreck31Black.SetFloat("_Smoothness",.08f);
                wreck31Black.SetColor("_EmissionColor",Color.black);
            }
            foreach(var part in panels)if(part)part.SetPropertyBlock(burnt?wreck31Black:null);
        }
        void Wreck31Dispose(){
            foreach(var v in wreck31Voices)if(v!=null&&v.audio)Destroy(v.audio.gameObject);
            foreach(var clip in wreck31Loops)if(clip)Destroy(clip);
            foreach(var r in wreck31Live)if(r.solid)Destroy(r.solid.gameObject);
            wreck31Live.Clear();wreck31.Clear();wreck31Look.Clear();
        }
        internal Damage31 Wreck31Finish(Vector3 p){
            if(wreck31Look.Count==0)return null;
            return wreck31Look.TryGetValue(Coop16CarKey(Move10Map(p)),out var r)?r.damage:null;
        }
        static bool Wreck31Flicker(Damage31 d)=>!d.exploded&&Mathf.Repeat(Valley.Time*3,1)<.38f&&Mathf.Sin(Valley.Time*41)>-.35f;
        void Wreck31Fx(Wreck31Record r,float dt,ref int used){
            var c=r.car;var d=r.damage;
            if(d.Stage==Damage31.Step.Sound||d.exploded&&d.ash<=0)return;
            bool fire=d.Burning||d.ash>9;
            float spread=d.exploded?Mathf.Clamp01((d.ash-9)/7):1-d.fire/Damage31.Fuse;
            var end=c.turn*Vector3.forward*(d.fuel>=.99f?-1:1);
            var at=c.at+Vector3.up*.83f+end*(c.length*.32f*(fire?1-spread:1));
            if(used<wreck31Voices.Length&&(fire||!d.Dead)){
                Wreck31Pool();var v=wreck31Voices[used++];
                v.audio.transform.position=at+Vector3.up*.36f;
                var clip=wreck31Loops[fire?2:d.Stage==Damage31.Step.Smoke?1:0];
                if(v.audio.clip!=clip){v.audio.Stop();v.audio.clip=clip;}
                v.audio.volume=Valley.Muted||mute||d.Stalled?0:MixBus.AmbienceVolume*(fire?1:.52f);
                v.audio.pitch=fire?1+spread*.25f:1;
                if(!v.audio.isPlaying)v.audio.Play();
                v.light.enabled=fire;
                if(fire)v.light.intensity=(1+spread*5)*(.8f+.4f*Crash8Random());
            }
            if(!OnSpray18||d.Stage<Damage31.Step.Steam||(r.emit-=dt)>0)return;
            r.emit=fire?.035f:.11f;
            if(d.Stage==Damage31.Step.Steam){
                Crash8Emit(Crash8Steamy,at+Crash8Scatter()*.16f,Vector3.up*1.25f,.22f,1.6f);return;
            }
            if(fire){
                for(int i=0;i<2+spread*3;i++){
                    var jitter=Crash8Scatter();
                    var p=at+end*jitter.z*(.23f+spread*1.5f)+c.turn*Vector3.right*jitter.x*(.18f+.6f*spread);
                    kitSpray18.Wreck31Puff(p,Vector3.up*(1+Crash8Random()*1.6f)+jitter*.35f,.31f+spread*.46f,.32f+spread*.36f,true);
                }
                if(Crash8Random()<.28f)Crash8Emit(Crash8Sparky,at,Vector3.up*3+Crash8Scatter()*1.5f,.065f,.55f);
            }
            kitSpray18.Wreck31Puff(at+Vector3.up*(fire?.68f:.06f)+Crash8Scatter()*.24f,Vector3.up*1.5f+Crash8Scatter()*.6f,
                fire?.56f:.29f,d.exploded?Mathf.Min(2,d.ash):2,false);
        }
        void Wreck31Burst(Vector3 at){
            Missions13BoomPlay(Vector3.Distance(at,Valley.CamPos));
            if(!OnSpray18)return;
            for(int i=0;i<64;i++){
                var v=Crash8Scatter()*5;v.y=Mathf.Abs(v.y)+1;
                kitSpray18.Wreck31Puff(at+v*.12f,v,.6f+Crash8Random(),i<40?.72f:2.8f,i<40);
                Crash8Emit(Crash8Sparky,at,v*2,.09f,1.1f);
            }
        }
    }
}
