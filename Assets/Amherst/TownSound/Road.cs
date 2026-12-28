using System;

namespace Amherst.TownSound
{
    public enum Ground{Asphalt,Concrete,Brick,Gravel,Grass,Leaves,Wood,Dirt}

    // Tyres of the player's vehicle on two sides, sliding rubber, and the wind around the head.
    public sealed class RoadVoice
    {
        // Targets. Speed m/s; surface of the left and right wheels; Slip 0 rolling .. 1 locked or spinning, front and rear.
        public float Speed,SlipFront,SlipRear,Wet,Inside,Heavy=1,Gain=1,Wind;     // Wind: 0 none, 1 closed car, 2 open window, 3 on two wheels
        public Ground Left,Right;public bool Grounded=true;
        internal float Load75=1,Boost75,Revs75,Burn75;
        struct Layer75 {internal Sound sound75;internal float at75,amp75;}
        readonly Layer75[] layers75=new Layer75[12];
        float low75,speed75,inside75,slip75;
        internal void Install75(Cars75 bank){
            string[] names={"slow","fast","gravel","dirt","grass","wet","light","heavy","burn","wind","whine","turbo"};
            for(int i=0;i<names.Length;i++)layers75[i].sound75=bank.Get75(names[i]);
        }
        public static bool Loose(Ground g)=>g==Ground.Gravel||g==Ground.Grass||g==Ground.Leaves||g==Ground.Dirt;
        static int Surface75(Ground g)=>g==Ground.Gravel?2:g==Ground.Dirt?3:Loose(g)?4:0;
        public void Render(float[] left,float[] right,int n){
            float dt=(float)n/Dsp.Rate,k=Dsp.Ease(.06f,dt);
            speed75+=(MathF.Abs(Speed)-speed75)*k;inside75+=(Inside-inside75)*k;
            float v=speed75,slip=MathF.Max(SlipFront,SlipRear);
            slip75+=((Grounded?slip:0)-slip75)*k;
            float roll=Grounded?MathF.Min(.066f,.022f*v/14)*Heavy:0;
            int a=Surface75(Left),b=Surface75(Right);
            float road=(a==0?.5f:0)+(b==0?.5f:0),fast=Dsp.Smooth(v,7,24);
            float skid=Dsp.Smooth(slip75,.06f,.65f)*Dsp.Clamp(Load75,.25f,1.25f)*(.25f+.75f*road)*(1-.65f*Wet);
            float lean=Dsp.Smooth(slip75,.28f,.8f),cut=Dsp.Coef(Dsp.Lerp(17500,950,inside75));
            Span<float> data=stackalloc float[Dsp.Block];data.Clear();
            for(int j=0;j<layers75.Length;j++){
                ref var layer=ref layers75[j];var s=layer.sound75;if(s==null)continue;
                float want=j switch{
                    0=>roll*road*(1-fast),1=>roll*road*fast,
                    2 or 3 or 4=>roll*((a==j?.65f:0)+(b==j?.65f:0)),
                    5=>roll*Wet,6=>.066f*skid*(1-lean),7=>.092f*skid*lean*(1-Burn75),
                    8=>.09f*Burn75,9=>.012f*Wind*Dsp.Smooth(v,16.67f,42),
                    10=>.009f*Revs75,11=>.024f*Boost75,_=>0};
                float amp=layer.amp75;
                if(want==0&&amp<1e-6f)continue;
                float delta=(want-amp)*k/n,step=j<6?.69f+MathF.Min(v,42)*.021f:j>=10?.58f+Revs75:1.1f-.25f*lean;
                step*=s.Rate75/(float)Dsp.Rate;
                var p=s.Pcm;float at=layer.at75;
                for(int i=0;i<n;i++){
                    int h=(int)at;float x=p[h]+(p[h+1==p.Length?0:h+1]-p[h])*(at-h);
                    amp+=delta;data[i]+=x*amp*(s.Gain75/32768);
                    at+=step;if(at>=p.Length)at-=p.Length;
                }
                layer.at75=at;layer.amp75=amp;
            }
            for(int i=0;i<n;i++){
                low75+=(data[i]-low75)*cut;
                float y=low75*Gain*(.707f-.22f*inside75);
                left[i]+=y;right[i]+=y;
            }
        }
    }
}
