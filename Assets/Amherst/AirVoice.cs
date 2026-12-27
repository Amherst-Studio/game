using System;

namespace Amherst
{
    // Local bird calls. TownSound supplies the ambient beds.
    public sealed class AirVoice
    {
        public const int Species=9;
        struct Note{
            public float f0,f1,length,gap,vibrato,depth,second,grit,gain;
            public Note(float f0,float f1,float length,float gap,float gain=1,float vibrato=0,float depth=0,float second=.08f,float grit=0){
                this.f0=f0;this.f1=f1;this.length=length;this.gap=gap;this.gain=gain;this.vibrato=vibrato;this.depth=depth;this.second=second;this.grit=grit;
            }
        }
        static readonly Note[][] calls={
            new[]{new Note(3950,3900,.34f,.09f),new Note(3420,3380,.42f,0,.85f)},
            new[]{new Note(2300,4200,.11f,.02f),new Note(4300,2200,.19f,.07f),new Note(4300,2200,.18f,.07f),new Note(4200,2100,.17f,.06f),new Note(2600,3100,.07f,.03f),new Note(2600,3100,.07f,.03f),new Note(2600,3100,.07f,0)},
            new[]{new Note(2300,2900,.14f,.05f,1,34,120),new Note(3100,2400,.16f,.07f,.9f,28,160),new Note(2000,2700,.13f,.12f,.9f),new Note(2900,3200,.12f,.04f,.8f,40,200),new Note(2500,2100,.2f,.09f,1,24,90),new Note(2800,3000,.11f,0,.7f,46,180)},
            new[]{new Note(2950,2930,.5f,.08f),new Note(3700,3690,.45f,.1f),new Note(3560,3540,.11f,.05f),new Note(3560,3540,.11f,.05f),new Note(3560,3540,.15f,.11f),new Note(3560,3540,.11f,.05f),new Note(3560,3540,.11f,.05f),new Note(3560,3540,.16f,0,.8f)},
            new[]{new Note(430,560,.3f,.04f,.7f,0,0,.16f),new Note(560,470,.45f,.22f,1,5,8,.16f),new Note(465,455,.42f,.2f,.8f,0,0,.16f),new Note(460,445,.42f,.2f,.7f,0,0,.16f),new Note(455,430,.4f,0,.6f,0,0,.16f)},
            new[]{new Note(690,540,.27f,.17f,1,0,0,.7f,.5f),new Note(700,530,.28f,.19f,1,0,0,.7f,.5f),new Note(660,500,.32f,0,.85f,0,0,.7f,.5f)},
            new[]{new Note(1,1,1.1f,0)},
            new[]{new Note(1900,2100,.09f,.05f,.7f,0,0,.3f),new Note(1400,1300,.08f,.05f,.6f,0,0,.3f),new Note(2600,3100,.6f,0,1,62,520,.35f,.18f)},
            new[]{new Note(350,372,.22f,.16f,.8f),new Note(372,360,.13f,.08f,.6f),new Note(372,360,.13f,.2f,.6f),new Note(378,330,.55f,0,1,6,6)},
        };
        struct Bird{
            public bool live;public int kind,note;public float t,phase,vib,gl,gr,pitch,soft,low,low2,tap;
        }
        public struct Call{public int kind;public float gain,pan,pitch,distance;}
        // Single producer (main thread), single consumer (audio thread).
        readonly Call[] queue=new Call[32];
        volatile int head,tail;
        public int sung,dropped;
        readonly Bird[] birds=new Bird[8];
        readonly Svf[] wood=new Svf[8];

        readonly int rate;
        readonly AudioState s;
        Noise odd;
        float cutoff=16000,air=1,cabL,cabR;
        public AirVoice(int rate,AudioState state,int seed){
            this.rate=rate;s=state;odd=new Noise(seed*5+2);
        }
        // Main thread.
        public void Sing(int kind,float gain,float pan,float pitch,float distance){
            int next=(head+1)&31;
            if(next==tail){dropped++;return;}
            queue[head]=new Call{kind=kind,gain=gain,pan=pan,pitch=pitch,distance=distance};
            head=next;sung++;
        }
        void Take(){
            while(tail!=head){
                var c=queue[tail];tail=(tail+1)&31;
                for(int i=0;i<birds.Length;i++)if(!birds[i].live){
                    ref var b=ref birds[i];
                    b=default;b.live=true;b.kind=c.kind;b.pitch=c.pitch;
                    MixBus.Pan(c.pan,out b.gl,out b.gr);
                    b.gl*=c.gain;b.gr*=c.gain;
                    // Farther calls lose their top.
                    b.soft=Dsp.Coef(11000-7500*c.distance,rate);
                    wood[i].Set(950*c.pitch,9,rate);
                    break;
                }
            }
        }
        void Birds(float[] left,float[] right,int n){
            float dt=1f/rate;
            for(int j=0;j<birds.Length;j++){
                if(!birds[j].live)continue;
                ref var b=ref birds[j];
                var song=calls[b.kind];
                for(int i=0;i<n;i++){
                    var note=song[b.note];
                    b.t+=dt;
                    float v=0;
                    if(b.kind==6){
                        // A woodpecker's drum: knocks through a wooden resonance.
                        float hit=0;
                        b.tap-=dt;
                        if(b.tap<=0&&b.t<note.length){hit=7*(1-.5f*b.t/note.length);b.tap+=.052f;}
                        v=wood[j].Band(hit)*1.6f;
                    }else if(b.t<note.length){
                        float u=b.t/note.length;
                        b.vib+=note.vibrato*dt;
                        float hz=(note.f0+(note.f1-note.f0)*u+note.depth*Dsp.Sin(b.vib))*b.pitch;
                        b.phase+=hz*dt;if(b.phase>64)b.phase-=64;
                        float edge=Math.Min(1,Math.Min(b.t*70,(note.length-b.t)*45));
                        v=Dsp.Sin(b.phase)+note.second*Dsp.Sin(2*b.phase)+note.second*.5f*Dsp.Sin(3*b.phase);
                        if(note.grit>0)v*=1-note.grit+note.grit*(odd.White()+Dsp.Sin(b.phase*.13f));
                        v*=edge*note.gain;
                    }
                    b.low+=(v-b.low)*b.soft;
                    left[i]+=b.low*b.gl;right[i]+=b.low*b.gr;
                    if(b.t>=note.length+note.gap+(b.note==song.Length-1?.08f:0)){
                        b.t=0;b.note++;
                        if(b.note>=song.Length){b.live=false;break;}
                    }
                }
            }
        }
        static float Ease(float from,float to,float k)=>from+(to-from)*k;
        public void Render(float[] left,float[] right,int n){
            float kq=1-(float)Math.Exp(-(double)n/(rate*.12)),ai0=air,inv=1f/n;
            cutoff=Ease(cutoff,s.cutoff,kq);air=Ease(air,s.air,kq);
            float aCab=Dsp.Coef(cutoff,rate);
            Take();
            Birds(left,right,n);
            // What reaches the driver: quieter and duller with the roof on.
            for(int i=0;i<n;i++){
                float f=(i+1)*inv,g=ai0+(air-ai0)*f;
                cabL+=(left[i]-cabL)*aCab;cabR+=(right[i]-cabR)*aCab;
                left[i]=cabL*g;right[i]=cabR*g;
            }
        }
    }
}
