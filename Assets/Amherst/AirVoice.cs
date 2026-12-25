using System;

namespace Amherst
{
    // The air of the town: wind, leaves, a distant road, voices, water, crickets, rain and birds.
    public sealed class AirVoice
    {
        public const int Species=9;
        public static readonly string[] SpeciesNames={"chickadee","cardinal","robin","whitethroat","mourningdove","crow","woodpecker","redwing","owl"};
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

        struct Cricket{public float hz,period,clock,phase,gl,gr,level,pulse;public int pulses;}
        readonly Cricket[] crickets=new Cricket[7];
        struct Talker{public float env,target,clock,gl,gr;public Svf voice;}
        readonly Talker[] talkers=new Talker[6];
        struct Drop{public float env,phase,step,gl,gr,decay,attack;}
        readonly Drop[] drops=new Drop[10];
        int nextDrop;

        readonly int rate;
        readonly AudioState s;
        Noise nl,nr,odd;
        float wind,gust,leaves,traffic,murmur,lap,lapPan,falls,fallsPan,cricket,rain,rainNear,indoor,cutoff=16000,air=1,time;
        float windL,windL2,windR,windR2,humL,humL2,humR,humR2,brownL,brownR,leafL,leafR,leafTL,leafTR,leafClock,
            lapL,lapR,fallL,fallL2,fallR,fallR2,rainHi,rainLo,rainHiR,rainLoR,cabL,cabR;
        Svf rustleL,rustleR;

        public AirVoice(int rate,AudioState state,int seed){
            this.rate=rate;s=state;nl=new Noise(seed*5);nr=new Noise(seed*5+1);odd=new Noise(seed*5+2);
            rustleL.Set(3600,.8f,rate);rustleR.Set(4300,.8f,rate);
            for(int i=0;i<crickets.Length;i++){
                ref var c=ref crickets[i];
                c.hz=4150+900*Valley.Hash01(i,seed);c.period=.55f+.8f*Valley.Hash01(i,seed+1);c.clock=c.period*Valley.Hash01(i,seed+2);
                c.pulses=3+(int)(Valley.Hash01(i,seed+3)*2.99f);
                float pan=((i*2+1f)/crickets.Length-1)*.95f;MixBus.Pan(i%2==0?pan:-pan,out c.gl,out c.gr);
                c.level=.35f+.65f*Valley.Hash01(i,seed+4);
            }
            for(int i=0;i<talkers.Length;i++){
                ref var v=ref talkers[i];
                v.voice.Set(330+170*i+90*Valley.Hash01(i,seed+5),4.5f,rate);
                MixBus.Pan(-.85f+1.7f*((i*5+2)%6)/5f,out v.gl,out v.gr);
            }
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
            float dt=(float)n/rate,k=1-(float)Math.Exp(-dt/.6f),kq=1-(float)Math.Exp(-dt/.12f);
            float w0=wind,le0=leaves,tr0=traffic,mu0=murmur,la0=lap,fa0=falls,cr0=cricket,ra0=rain,rn0=rainNear,ai0=air;
            wind=Ease(wind,s.wind,k);gust=Ease(gust,s.gust,kq);leaves=Ease(leaves,s.leaves,k);traffic=Ease(traffic,s.traffic,k);
            murmur=Ease(murmur,s.murmur,k);lap=Ease(lap,s.lap,k);lapPan=Ease(lapPan,s.lapPan,kq);falls=Ease(falls,s.falls,k);fallsPan=Ease(fallsPan,s.fallsPan,kq);
            cricket=Ease(cricket,s.crickets,k);rain=Ease(rain,s.rain,k);rainNear=Ease(rainNear,s.rainNear,k);indoor=Ease(indoor,s.indoor,kq);
            cutoff=Ease(cutoff,s.cutoff,kq);air=Ease(air,s.air,kq);
            Take();
            time+=dt;
            float sway=.62f+.55f*gust+.12f*Dsp.Sin(time*.11f);
            float sway2=.62f+.55f*gust+.12f*Dsp.Sin(time*.083f+.4f);
            float aWind=Dsp.Coef(170+330*gust,rate),aHum=Dsp.Coef(210,rate),aBrown=Dsp.Coef(45,rate),aFall=Dsp.Coef(2600,rate),aFallLow=Dsp.Coef(320,rate);
            float aLap=Dsp.Coef(820,rate),aLeaf=Dsp.Coef(9,rate),aRainHi=Dsp.Coef(6500,rate),aRainLo=Dsp.Coef(650,rate),aCab=Dsp.Coef(cutoff,rate);
            // Slow swells as far traffic comes and goes, out of step between the ears.
            float swellL=.7f+.22f*Dsp.Sin(time*.071f)+.14f*Dsp.Sin(time*.163f+.3f),swellR=.7f+.22f*Dsp.Sin(time*.071f+.19f)+.14f*Dsp.Sin(time*.127f+.7f);
            float lapWaveL=.5f+.5f*Dsp.Sin(time*.47f),lapWaveR=.5f+.5f*Dsp.Sin(time*.39f+.4f);
            MixBus.Pan(fallsPan,out float fpl,out float fpr);
            MixBus.Pan(lapPan,out float lpl,out float lpr);
            leafClock-=dt;
            if(leafClock<=0){leafClock=.05f+.09f*odd.Unit();float a=odd.Unit(),b=odd.Unit();leafTL=a*a*1.6f;leafTR=b*b*1.6f;}
            for(int j=0;j<talkers.Length;j++){
                ref var v=ref talkers[j];
                v.clock-=dt;
                if(v.clock<=0){v.clock=.09f+.2f*odd.Unit();float a=odd.Unit();v.target=a<.3f?0:a*a;}
            }
            float dropRate=(14+110*rain)*rainNear/rate;
            float inv=1f/n;
            float aTalk=Dsp.Coef(7,rate);
            int chorus=Math.Min(crickets.Length,(int)s.cricketCount);
            for(int i=0;i<n;i++){
                float f=(i+1)*inv;
                float wl=nl.White(),wr=nr.White();
                windL+=(wl-windL)*aWind;windL2+=(windL-windL2)*aWind;
                windR+=(wr-windR)*aWind;windR2+=(windR-windR2)*aWind;
                float wg=(w0+(wind-w0)*f)*.62f;
                float l=windL2*wg*sway,r=windR2*wg*sway2;
                float lg=(le0+(leaves-le0)*f)*.17f;
                leafL+=(leafTL-leafL)*aLeaf*.12f;leafR+=(leafTR-leafR)*aLeaf*.12f;
                if(lg>.0001f){
                    l+=rustleL.Band(wl)*lg*(.25f+leafL)*sway;
                    r+=rustleR.Band(wr)*lg*(.25f+leafR)*sway2;
                }
                float tg=tr0+(traffic-tr0)*f;
                if(tg>.0001f){
                    humL+=(wr-humL)*aHum;humL2+=(humL-humL2)*aHum;brownL+=(wr-brownL)*aBrown;
                    humR+=(wl-humR)*aHum;humR2+=(humR-humR2)*aHum;brownR+=(wl-brownR)*aBrown;
                    l+=(humL2*.22f+brownL*.28f)*tg*swellL;r+=(humR2*.22f+brownR*.28f)*tg*swellR;
                }
                float mg=mu0+(murmur-mu0)*f;
                if(mg>.0001f){
                    for(int j=0;j<talkers.Length;j++){
                        ref var v=ref talkers[j];
                        v.env+=(v.target-v.env)*aTalk*.1f;
                        float x=v.voice.Band(j%2==0?wl:wr)*v.env*mg*.085f;
                        l+=x*v.gl;r+=x*v.gr;
                    }
                }
                float pg=la0+(lap-la0)*f;
                if(pg>.0001f){
                    lapL+=(wl-lapL)*aLap;lapR+=(wr-lapR)*aLap;
                    l+=lapL*pg*.20f*lpl*lapWaveL*lapWaveL*1.4f;r+=lapR*pg*.20f*lpr*lapWaveR*lapWaveR*1.4f;
                }
                float fg=fa0+(falls-fa0)*f;
                if(fg>.0001f){
                    fallL+=(wl-fallL)*aFall;fallL2+=(wl-fallL2)*aFallLow;fallR+=(wr-fallR)*aFall;fallR2+=(wr-fallR2)*aFallLow;
                    l+=(fallL*.22f+fallL2*.55f)*fg*fpl;r+=(fallR*.22f+fallR2*.55f)*fg*fpr;
                }
                float cg=cr0+(cricket-cr0)*f;
                if(cg>.0001f){
                    for(int j=0;j<chorus;j++){
                        ref var c=ref crickets[j];
                        c.clock+=1f/rate;
                        if(c.clock>=c.period)c.clock-=c.period;
                        float u=c.clock*28;
                        if(u<c.pulses){
                            float frac=u-(int)u;
                            if(frac<.55f){
                                c.phase+=c.hz/rate;if(c.phase>=1)c.phase-=1;
                                float e=Dsp.Sin(frac*(.5f/.55f));
                                float x=Dsp.Sin(c.phase)*e*cg*c.level*.042f;
                                l+=x*c.gl;r+=x*c.gr;
                            }
                        }
                    }
                }
                float rg=ra0+(rain-ra0)*f;
                if(rg>.0001f){
                    rainHi+=(wl-rainHi)*aRainHi;rainLo+=(wl-rainLo)*aRainLo;
                    rainHiR+=(wr-rainHiR)*aRainHi;rainLoR+=(wr-rainLoR)*aRainLo;
                    l+=(rainHi-rainLo)*rg*.115f;r+=(rainHiR-rainLoR)*rg*.115f;
                    if(odd.Unit()<dropRate){
                        ref var d=ref drops[nextDrop];nextDrop=(nextDrop+1)%drops.Length;
                        // Reuse only a drop that has died away, so nothing is cut off.
                        if(d.env<.01f){
                            d.env=.25f+.75f*odd.Unit();d.attack=0;d.phase=0;d.step=(1300+3800*odd.Unit())/rate;
                            d.decay=(float)Math.Exp(-1.0/((.004+.012*odd.Unit())*rate));
                            MixBus.Pan(odd.White(),out d.gl,out d.gr);
                        }
                    }
                }
                float ng=rn0+(rainNear-rn0)*f;
                for(int j=0;j<drops.Length;j++){
                    ref var d=ref drops[j];
                    if(d.env<.001f)continue;
                    d.phase+=d.step;d.env*=d.decay;d.attack=Math.Min(1,d.attack+1f/(.0008f*rate));
                    float x=Dsp.Sin(d.phase)*d.env*d.attack*.045f*ng;
                    l+=x*d.gl;r+=x*d.gr;
                }
                left[i]+=l;right[i]+=r;
            }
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
