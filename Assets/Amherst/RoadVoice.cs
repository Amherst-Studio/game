using System;

namespace Amherst
{
    // Tyres, wind past the car, rain on the roof and the thud of a bump. Wheels are split left/right.
    public sealed class RoadVoice
    {
        readonly int rate;
        readonly AudioState s;
        Noise nl,nr,rare;
        float speed,looseL,looseR,hardL,hardR,wood,water,skid,skidLoose,wet,roof,open=1,windy,rolling;
        float rollL,rollL2,rollR,rollR2,rumbleL,rumbleR,gritL,gritR,hissL,hissR,windL,windL2,windR,windR2,roofHiss,time,squealA,squealB;
        Svf gravelL,gravelR,squeal1,squeal2,drum,tin,hollow;
        int thudsSeen;float thud=9,thudPhase,thudStrength,thudLow;
        public RoadVoice(int rate,AudioState state,int seed){
            this.rate=rate;s=state;nl=new Noise(seed*3);nr=new Noise(seed*3+1);rare=new Noise(seed*3+2);
            gravelL.Set(2600,1.1f,rate);gravelR.Set(3300,1.1f,rate);
            drum.Set(330,5,rate);tin.Set(880,7,rate);hollow.Set(95,4,rate);
        }
        public void Render(float[] left,float[] right,int n){
            float dt=(float)n/rate,k=1-(float)Math.Exp(-dt/.08f),kq=1-(float)Math.Exp(-dt/.04f);
            float s0=speed,l0=looseL,r0=looseR,hl0=hardL,hr0=hardR,w0=wood,wa0=water,sk0=skid,sl0=skidLoose,we0=wet,rf0=roof,wi0=windy,ro0=rolling;
            speed+=(s.speed-speed)*k;looseL+=(s.looseLeft-looseL)*k;looseR+=(s.looseRight-looseR)*k;
            hardL+=(s.hardLeft-hardL)*k;hardR+=(s.hardRight-hardR)*k;wood+=(s.wood-wood)*k;water+=(s.water-water)*k;
            skid+=(s.skid-skid)*kq;skidLoose+=(s.skidLoose-skidLoose)*kq;wet+=(s.wet-wet)*k;roof+=(s.roofRain-roof)*k;
            open+=(s.openTop-open)*k;windy+=(s.windNoise-windy)*k;rolling+=(s.rolling-rolling)*k;
            if(s.thuds!=thudsSeen){thudsSeen=s.thuds;thud=0;thudPhase=0;thudStrength=s.thudStrength;}
            if(thud<.7f){
                for(int i=0;i<n;i++){
                    thud+=1f/rate;thudPhase+=(48+70*(float)Math.Exp(-thud*18))/rate;
                    float e=Math.Min(1,thud*300)*(float)Math.Exp(-thud*9)*thudStrength;
                    thudLow+=(rare.White()-thudLow)*.09f;
                    float v=e*(.3f*Dsp.Sin(thudPhase)+.45f*thudLow+.05f*tin.Band(rare.White())*(float)Math.Exp(-thud*7));
                    left[i]+=v;right[i]+=v;
                }
            }
            bool quiet=speed<.05f&&s0<.05f&&skid<.002f&&roof<.002f&&sk0<.002f&&rf0<.002f&&windy<.001f&&wi0<.001f;
            if(quiet)return;
            float v01=Math.Min(1.4f,speed/30f);
            float roll=(float)Math.Pow(v01,1.25)*rolling;
            float aRoll=Dsp.Coef(220+26*speed,rate),aWind=Dsp.Coef(260+1900*Math.Min(1,speed/45f),rate),aLow=Dsp.Coef(110,rate),aHiss=Dsp.Coef(2800,rate);
            float clicks=Math.Min(260,14*speed)/rate;
            float windGain=windy*(.45f+.55f*open),windGain0=wi0*(.45f+.55f*open);
            squeal1.Set(820+40*Dsp.Sin(time*6.3f)+4*speed,22,rate);squeal2.Set(1130+55*Dsp.Sin(time*4.1f),28,rate);
            float roofDrops=(160+1100*roof)*roof/rate;
            float inv=1f/n;
            for(int i=0;i<n;i++){
                float f=(i+1)*inv;
                float rl=ro0+(rolling-ro0)*f;
                float ll=l0+(looseL-l0)*f,lr=r0+(looseR-r0)*f,pl=hl0+(hardL-hl0)*f,pr=hr0+(hardR-hr0)*f;
                float wl=nl.White(),wr=nr.White();
                rollL+=(wl-rollL)*aRoll;rollL2+=(rollL-rollL2)*aRoll;
                rollR+=(wr-rollR)*aRoll;rollR2+=(rollR-rollR2)*aRoll;
                float l=rollL2*roll*(.20f*pl+.10f*ll),r=rollR2*roll*(.20f*pr+.10f*lr);
                if(ll>.001f||lr>.001f){
                    float near=Math.Min(1,speed/6)*rl;
                    if(rare.Unit()<clicks*ll)gritL=.5f+rare.Unit();
                    if(rare.Unit()<clicks*lr)gritR=.5f+rare.Unit();
                    rumbleL+=(wl-rumbleL)*aLow;rumbleR+=(wr-rumbleR)*aLow;
                    l+=ll*near*(gravelL.Band(wl*gritL)*.20f+rumbleL*.30f);
                    r+=lr*near*(gravelR.Band(wr*gritR)*.20f+rumbleR*.30f);
                    gritL*=.992f;gritR*=.992f;
                }
                float planks=w0+(wood-w0)*f;
                if(planks>.001f){
                    float knock=hollow.Band(rare.Unit()<speed*1.6f/rate?14f:0f)*planks*rl*.5f;
                    l+=knock;r+=knock;
                }
                float damp=we0+(wet-we0)*f,splash=wa0+(water-wa0)*f;
                if(damp>.001f||splash>.001f){
                    hissL+=(wl-hissL)*aHiss;hissR+=(wr-hissR)*aHiss;
                    float g=(damp*.085f+splash*.3f)*Math.Min(1.2f,speed/18f)*rl;
                    l+=(wl-hissL)*g;r+=(wr-hissR)*g;
                }
                windL+=(wl-windL)*aWind;windL2+=(windL-windL2)*aWind;
                windR+=(wr-windR)*aWind;windR2+=(windR-windR2)*aWind;
                float wg=windGain0+(windGain-windGain0)*f;
                // Cross the channels so wind and tyre noise do not rise and fall together.
                l+=windR2*wg*.34f;r+=windL2*wg*.34f;
                float sq=sk0+(skid-sk0)*f;
                if(sq>.001f){
                    float x=rare.White();
                    float a=squeal1.Band(x),b=squeal2.Band(x);
                    squealA+=(820+40*Dsp.Sin(time*6.3f))/rate;squealB+=1130f/rate;
                    float v=sq*(1.3f*a+.9f*b+.045f*Dsp.Sin(squealA)*(.7f+3*a)+.02f*Dsp.Sin(squealB));
                    l+=v*1.05f;r+=v*.95f;
                }
                float scrub=sl0+(skidLoose-sl0)*f;
                if(scrub>.001f){l+=scrub*.16f*gravelL.Band(wl);r+=scrub*.16f*gravelR.Band(wr);}
                float top=rf0+(roof-rf0)*f;
                if(top>.001f){
                    float ping=rare.Unit()<roofDrops?.4f+rare.Unit()*rare.Unit()*2.2f:0;
                    float dl=drum.Band(ping),dh=tin.Band(ping);
                    roofHiss+=(wl-roofHiss)*.22f;
                    float closed=1-.65f*open;
                    float body=(dl*.55f*closed+dh*.24f*(.4f+.6f*closed)+ping*.012f)*top;
                    float wash=roofHiss*.05f*top;
                    l+=body+wash;r+=body*.8f+roofHiss*.042f*top;
                }
                left[i]+=l;right[i]+=r;
            }
            time+=dt;
        }
    }
}
