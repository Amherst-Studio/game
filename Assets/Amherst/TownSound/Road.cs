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
#if AMHERST_TESTS
        internal volatile float Level83;
#endif
        internal float Lock83,Spin83,Abs83,Heat83,Reverse83,Rattle83,Brake83;
        internal int Flat83;
        internal EngineKind Kind83;
        internal bool Water83;
        struct Layer83 { internal Sound sound83; internal float at83,amp83; }
        readonly Layer83[] layers83=new Layer83[82];
        Rng random83=new Rng(8371);
        float level83=1,low83,speed83,inside83,age83,phase83,pulse83;
        internal void Install75(Cars75 bank){
            var names="slow fast gravel dirt grass wet wind whine turbo light heavy burn sing limit slide howl scrub lock spin donut hiss dull aqua garage stones dig soil mud field turf leaves wood flap rim reverse brake hot chain pickup bus hitch".Split(' ');
            for(int j=0;j<names.Length;j++)for(int i=0;i<2;i++){
                ref var l=ref layers83[j*2+i];
                l.sound83=bank.Get75(j<12?names[j]:"d83"+names[j]+i);
                if(l.sound83!=null)l.at83=random83.Unit()*.27f*l.sound83.Pcm.Length;
            }
        }
        public static bool Loose(Ground g)=>g==Ground.Gravel||g==Ground.Grass||g==Ground.Leaves||g==Ground.Dirt;
        float Share83(Ground g)=>(Left==g?.5f:0)+(Right==g?.5f:0);
        public void Render(float[] left,float[] right,int n){
            float dt=(float)n/Dsp.Rate,k=Dsp.Ease(.042f,dt);
            speed83+=(MathF.Abs(Speed)-speed83)*k;inside83+=(Inside-inside83)*k;
            float v=speed83,slip=Grounded?MathF.Max(SlipFront,SlipRear):0;
            age83=slip>.35f?age83+dt:MathF.Max(0,age83-3*dt);
            phase83=(phase83+dt*(.177f+.002f*v))%1;
            pulse83=(pulse83+dt*13)%1;
            float load=Dsp.Clamp(Load75,.25f,1.3f),fast=Dsp.Smooth(v,6,29);
            float roll=Grounded?MathF.Min(.066f,.022f*v/14)*Heavy:0;
            float gravel=Share83(Ground.Gravel),dirt=Share83(Ground.Dirt),grass=Share83(Ground.Grass),wood=Share83(Ground.Wood),leaf=Share83(Ground.Leaves);
            float road=1-gravel-dirt-grass-wood-leaf,wet=Water83?1:Wet;
            float skid=.20f*Dsp.Smooth(slip,0,.86f)*MathF.Sqrt(load);
            float dry=skid*road*(1-.95f*wet),rear=SlipRear/(SlipFront+SlipRear+.001f);
            float lean=Dsp.Smooth(slip,.33f,.83f),long83=Dsp.Smooth(age83,.65f,3);
            float burn=Grounded?MathF.Max(Burn75,Spin83):0;
            float turn=dry*(1-burn)*(1-Lock83),sing=turn*(1-lean);
            Span<float> g=stackalloc float[41];g.Clear();
            g[0]=roll*road*(1-fast);g[1]=roll*road*fast;g[2]=roll*gravel;g[3]=roll*dirt;g[4]=roll*grass;
            g[5]=roll*wet*.6f;g[6]=.012f*Wind*Dsp.Smooth(v,16.67f,42);g[7]=.009f*Revs75;g[8]=.024f*Boost75;
            g[9]=sing*.048f;g[10]=turn*lean*.038f;g[11]=burn*road*(1-wet)*.026f;
            g[12]=sing*(1-.7f*fast);g[13]=sing*(.25f+.65f*fast);
            g[14]=turn*lean*(.4f+.6f*rear)*(1-.66f*long83);g[15]=turn*lean*(.23f+.65f*long83);
            g[16]=turn*(1-rear)*.74f;g[17]=dry*Lock83*(1-Abs83*(.3f+.3f*Dsp.Sin(pulse83)));
            g[18]=burn*road*(1-wet)*(.11f-.06f*long83);g[19]=burn*road*(1-wet)*(.035f+.07f*long83);
            g[20]=roll*road*wet;g[21]=skid*road*wet*(1-.35f*fast);g[22]=road*wet*fast*skid;
            g[23]=Share83(Ground.Concrete)*(1-fast)*(skid+roll);
            g[24]=gravel*skid;g[25]=gravel*(.55f*skid+.075f*burn);
            g[26]=dirt*(skid+.45f*roll);g[27]=dirt*(.085f*burn+skid*wet);
            g[28]=grass*skid;g[29]=grass*(skid*.6f+.08f*burn);
            g[30]=leaf*(roll+skid);g[31]=wood*(roll+skid);
            if(Flat83!=0){g[32]=roll*1.3f;g[33]=roll*fast+skid*.4f;}
            g[34]=Reverse83*roll;g[35]=Brake83*(1-fast)*roll*3;g[36]=Heat83*roll;
            if(Kind83==EngineKind.Twin)g[37]=roll;
            if(Kind83==EngineKind.Pickup75)g[38]=Rattle83;
            if(Kind83==EngineKind.Diesel)g[39]=Rattle83;
            if(Kind83==EngineKind.Tractor75)g[40]=roll;
            Span<float> data=stackalloc float[Dsp.Block];data.Clear();
            Span<float> rubber83=stackalloc float[Dsp.Block];rubber83.Clear();
            float power83=0;
            for(int j=0;j<g.Length;j++){
                int first=2*j;
                if(g[j]==0&&layers83[first].amp83==0&&layers83[first+1].amp83==0)continue;
                bool tire83=j>=9&&j<=29&&j!=20;
                Span<float> target83=tire83?rubber83:data;
                float pitch=j==7||j==8?.58f+Revs75:j<6||j>=30?.66f+MathF.Min(v,42)*.022f:.85f+.24f*fast+.1f*(load-1)+.06f*lean;
                float blend=j<12?0:.5f+.38f*Dsp.Sin(phase83+j*.193f);
                for(int b=0;b<(j<12?1:2);b++){
                    ref var l=ref layers83[first+b];var s=l.sound83;if(s==null)continue;
                    float amp=l.amp83,want=g[j]*MathF.Sqrt(b==0?1-blend:blend);
                    if(amp==0&&want==0)continue;
                    float next=amp+(want-amp)*k;
                    if(next<.00001f&&want==0)next=0;
                    if(tire83)power83+=next*next;
                    float delta=(next-amp)/n,at=l.at83,step=pitch*(b==0?.493f:.511f),scale=s.Gain75/32768;
                    var p=s.Pcm;
                    for(int i=0;i<n;i++){
                        int h=(int)at;float x=p[h]+(p[h+1==p.Length?0:h+1]-p[h])*(at-h);
                        amp+=delta;target83[i]+=x*amp*scale;
                        at+=step;if(at>=p.Length)at-=p.Length;
                    }
                    l.at83=at;l.amp83=next;
                }
            }
            // Match the combined rubber energy to the contact load as recordings drift in and out of phase.
#if AMHERST_TESTS
            float measured83=0;
#endif
            float delta83=0;
            if(power83>1e-10f){
                float sum83=0;
                for(int i=0;i<n;i++)sum83+=rubber83[i]*rubber83[i];
#if AMHERST_TESTS
                measured83=MathF.Sqrt(sum83/n)*level83;
#endif
                float trim83=Dsp.Clamp(.16f*MathF.Sqrt(power83*n/(sum83+1e-12f)),.32f,2.25f);
                delta83=(trim83-level83)*Dsp.Ease(.0016f,dt)/n;
            }else level83=1;
#if AMHERST_TESTS
            Level83=measured83;
#endif
            float cut=Dsp.Coef(Dsp.Lerp(17500,950,inside83));
            for(int i=0;i<n;i++){
                level83+=delta83;low83+=(data[i]+rubber83[i]*level83-low83)*cut;
                float y=low83*Gain*(.707f-.22f*inside83);
                left[i]+=y;right[i]+=y;
            }
        }
    }
}
