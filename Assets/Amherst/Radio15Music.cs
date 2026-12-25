using System;
using System.Threading;

namespace Amherst
{
    // Procedural radio music. Scores are built once; a worker renders the live
    // station into a ring. The audio thread only copies samples out.
    static class Radio15Music
    {
        public const int Radio15Rate=48000;
        public const int Radio15RingFrames=Radio15Rate*2;
        public static readonly float[] Radio15Ring=new float[Radio15RingFrames*2];
        public static volatile int Radio15Write,Radio15Read;
        public static volatile int Radio15WantStation=-1;
        public static volatile int Radio15WantSeek;
        public static volatile float Radio15WantTime;
        public static volatile bool Radio15Run,Radio15Hold;
        public static volatile float Radio15Gain,Radio15Cut=18000;
        public static long Radio15WorkerTicks,Radio15WorkerCalls;
        static Thread radio15Thread;
        static readonly Radio15Engine radio15Live=new Radio15Engine();
        static readonly Radio15Score[] radio15Scores=new Radio15Score[Radio15Talk.Radio15Stations*Radio15Talk.Radio15Tracks];
        static readonly float[] radio15Length=new float[Radio15Talk.Radio15Stations];
        static bool radio15Ready;
        static readonly object radio15Gate=new object();

        public static void Radio15Ensure(){
            if(radio15Ready)return;
            lock(radio15Gate){
                if(radio15Ready)return;
                for(int s=0;s<Radio15Talk.Radio15Stations;s++){
                    float t=0;
                    for(int k=0;k<Radio15Talk.Radio15Tracks;k++){
                        var score=Radio15Score.Radio15Build(s,k);
                        radio15Scores[s*Radio15Talk.Radio15Tracks+k]=score;
                        t+=score.radio15Seconds+Radio15Talk.Radio15JingleSeconds;
                    }
                    radio15Length[s]=t;
                }
                radio15Ready=true;
            }
        }

        public static Radio15Score Radio15Track(int station,int track)=>
            radio15Scores[station*Radio15Talk.Radio15Tracks+track];

        public static float Radio15Cycle(int station)=>radio15Length[station];

        public static void Radio15Locate(int station,float time,out int track,out float local,out bool jingle){
            Radio15Ensure();
            float cycle=radio15Length[station];
            if(cycle<1)cycle=1;
            time=time-cycle*(float)Math.Floor(time/cycle);
            track=0;local=0;jingle=false;
            for(int k=0;k<Radio15Talk.Radio15Tracks;k++){
                var score=radio15Scores[station*Radio15Talk.Radio15Tracks+k];
                if(time<score.radio15Seconds){track=k;local=time;jingle=false;return;}
                time-=score.radio15Seconds;
                if(time<Radio15Talk.Radio15JingleSeconds){track=k;local=time;jingle=true;return;}
                time-=Radio15Talk.Radio15JingleSeconds;
            }
        }

        public static void Radio15StartWorker(){
            Radio15Ensure();
            if(radio15Thread!=null)return;
            Radio15Run=true;
            radio15Thread=new Thread(Radio15Worker){IsBackground=true,Name="radio15",Priority=ThreadPriority.BelowNormal};
            radio15Thread.Start();
        }

        public static void Radio15StopWorker(){
            Radio15Run=false;
            var t=radio15Thread;radio15Thread=null;
            if(t!=null)try{t.Join(400);}catch{}
            Radio15Write=Radio15Read=0;
        }

        public static int Radio15Filled(){
            int w=Radio15Write,r=Radio15Read,n=Radio15RingFrames;
            int d=w-r;if(d<0)d+=n;return d;
        }

        static void Radio15Worker(){
            var chunk=new float[512];
            int station=-2;float cursor=0;
            while(Radio15Run){
                try{
                    if(Radio15Hold||Radio15WantStation<0){
                        Thread.Sleep(8);
                        continue;
                    }
                    int want=Radio15WantStation;
                    float wantTime=Radio15WantTime;
                    if(Radio15WantSeek!=0||want!=station){
                        Radio15WantSeek=0;
                        station=want;
                        cursor=wantTime;
                        radio15Live.Radio15Seek(station,cursor);
                        Radio15Read=Radio15Write=0;
                    }
                    int filled=Radio15Filled();
                    if(filled>Radio15Rate){Thread.Sleep(4);continue;}
                    long began=System.Diagnostics.Stopwatch.GetTimestamp();
                    int frames=256;
                    radio15Live.Radio15Render(chunk,frames);
                    int w=Radio15Write;
                    for(int i=0;i<frames;i++){
                        int o=((w+i)%Radio15RingFrames)*2;
                        Radio15Ring[o]=chunk[i*2];
                        Radio15Ring[o+1]=chunk[i*2+1];
                    }
                    Radio15Write=(w+frames)%Radio15RingFrames;
                    cursor+=frames/(float)Radio15Rate;
                    float cycle=Radio15Cycle(station);
                    if(cycle>1&&cursor>=cycle)cursor-=cycle*(float)Math.Floor(cursor/cycle);
                    Radio15WorkerTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-began;
                    Radio15WorkerCalls++;
                    // Stay near 3 % of one core: 256 frames is 5.3 ms of audio.
                    if(Radio15Filled()>Radio15Rate/2)Thread.Sleep(2);
                }catch{
                    Thread.Sleep(20);
                }
            }
        }

        public static void Radio15Pull(float[] data,int channels){
            int frames=data.Length/Math.Max(1,channels);
            int r=Radio15Read,have=Radio15Filled();
            float gain=Radio15Gain,cut=Radio15Cut;
            float lp=radio15Lp,lpR=radio15LpR;
            float coef=Radio15Coef(cut);
            for(int i=0;i<frames;i++){
                float l=0,rr=0;
                if(i<have){
                    int o=((r+i)%Radio15RingFrames)*2;
                    l=Radio15Ring[o];rr=Radio15Ring[o+1];
                }
                lp+=(l-lp)*coef;lpR+=(rr-lpR)*coef;
                l=lp*gain;rr=lpR*gain;
                if(l!=l)l=0;if(rr!=rr)rr=0;
                if(l>1)l=1;else if(l<-1)l=-1;
                if(rr>1)rr=1;else if(rr<-1)rr=-1;
                int o2=i*channels;
                if(channels==1)data[o2]=(l+rr)*.5f;
                else{data[o2]=l;data[o2+1]=rr;for(int c=2;c<channels;c++)data[o2+c]=0;}
            }
            radio15Lp=lp;radio15LpR=lpR;
            if(have>0)Radio15Read=(r+Math.Min(frames,have))%Radio15RingFrames;
        }

        static float radio15Lp,radio15LpR;
        public static void Radio15ResetFilter(){radio15Lp=radio15LpR=0;}
        static float Radio15Coef(float hz){
            if(hz>=17000)return 1;
            if(hz<80)hz=80;
            return 1-(float)Math.Exp(-6.2831853*hz/Radio15Rate);
        }

        public static void Radio15RenderOffline(int station,float start,float seconds,float[] stereo){
            Radio15Ensure();
            var engine=new Radio15Engine();
            engine.Radio15Seek(station,start);
            int frames=stereo.Length/2;
            int done=0;
            var chunk=new float[512];
            while(done<frames){
                int n=Math.Min(256,frames-done);
                engine.Radio15Render(chunk,n);
                Array.Copy(chunk,0,stereo,done*2,n*2);
                done+=n;
            }
        }

        public static ulong Radio15HashTrack(int station,int track){
            Radio15Ensure();
            float start=0;
            for(int k=0;k<track;k++)start+=Radio15Track(station,k).radio15Seconds+Radio15Talk.Radio15JingleSeconds;
            var buf=new float[Radio15Rate*3*2];
            Radio15RenderOffline(station,start+.15f,3,buf);
            ulong h=1469598103934665603UL;
            for(int i=0;i<buf.Length;i+=17){
                int q=(int)(buf[i]*30000);
                h^=(uint)q;h*=1099511628211UL;
            }
            return h;
        }
    }

    sealed class Radio15Score
    {
        public int radio15Station,radio15Index,radio15Key,radio15Bpm100;
        public float radio15Seconds,radio15Swing,radio15Bpm;
        public int radio15Bars;
        public readonly int[] radio15Chord=new int[8];
        public readonly int[] radio15Qual=new int[8];
        public int radio15Prog;
        public readonly int[] radio15Bass=new int[16];
        public readonly int[] radio15Drum=new int[16];
        public readonly int[] radio15Lead=new int[16];
        public int radio15Kind; // 0 funk 1 boom 2 synth 3 indie 4 soul 5 ambient 6 jungle

        public static Radio15Score Radio15Build(int station,int track){
            var s=new Radio15Score();
            s.radio15Station=station;s.radio15Index=track;
            uint h=Valley.Hash(unchecked((uint)(station*97+track*13+41)));
            int kind=station;
            if(station==5)kind=(track&1)==0?5:6;
            s.radio15Kind=kind;
            float bpm=kind==0?94:kind==1?88:kind==2?108:kind==3?118:kind==4?72:kind==5?68:166;
            bpm+=(h%7)-3;
            s.radio15Bpm=bpm;s.radio15Bpm100=(int)(bpm*100);
            s.radio15Swing=kind==0?.14f:kind==1?.20f:kind==4?.10f:kind==3?.04f:.02f;
            s.radio15Key=(int)((h>>5)%12);
            if(kind==4)s.radio15Key=(s.radio15Key+5)%12;
            Radio15Prog(s,kind,(int)((h>>9)%4));
            Radio15Patterns(s,kind,h);
            float target=132+(h>>13)%28;
            if(target<120)target=120;if(target>178)target=178;
            float bar=240f/bpm;
            int bars=(int)Math.Round(target/bar);
            if(bars<36)bars=36;
            s.radio15Bars=bars;
            s.radio15Seconds=bars*bar;
            if(s.radio15Seconds<120){s.radio15Bars=(int)Math.Ceiling(120/bar);s.radio15Seconds=s.radio15Bars*bar;}
            if(s.radio15Seconds>180){s.radio15Bars=(int)Math.Floor(180/bar);s.radio15Seconds=s.radio15Bars*bar;}
            return s;
        }

        static void Radio15Prog(Radio15Score s,int kind,int which){
            // Degrees in the station key; quality 0 maj 1 min 2 dom7 3 min7 4 maj7.
            int[][] funk={new[]{0,5,0,7},new[]{0,3,5,7},new[]{0,10,5,7},new[]{0,5,10,7}};
            int[][] boom={new[]{0,8,3,10},new[]{0,5,8,7},new[]{0,10,8,5},new[]{0,3,8,10}};
            int[][] syn={new[]{0,8,3,10},new[]{0,10,8,3},new[]{0,5,8,10},new[]{0,8,10,5}};
            int[][] indie={new[]{0,7,9,5},new[]{0,5,7,4},new[]{0,9,5,7},new[]{0,4,5,7}};
            int[][] soul={new[]{0,9,5,7},new[]{0,5,9,7},new[]{2,7,0,5},new[]{0,4,5,7}};
            int[][] amb={new[]{0,5,8,3},new[]{0,3,8,10},new[]{0,7,5,3},new[]{0,8,5,10}};
            int[][] jun={new[]{0,8,5,10},new[]{0,3,10,8},new[]{0,10,5,7},new[]{0,5,3,10}};
            int[] src=kind==0?funk[which]:kind==1?boom[which]:kind==2?syn[which]:kind==3?indie[which]:
                kind==4?soul[which]:kind==5?amb[which]:jun[which];
            s.radio15Prog=4;
            for(int i=0;i<4;i++){
                s.radio15Chord[i]=src[i];
                bool minor=kind==1||kind==2||kind==5||kind==6||kind==0&&i==0;
                if(kind==3||kind==4)minor=src[i]==9||src[i]==4||src[i]==2;
                s.radio15Qual[i]=kind==4?4:kind==0||kind==1? (minor?3:2):minor?1:0;
            }
        }

        static void Radio15Patterns(Radio15Score s,int kind,uint h){
            for(int i=0;i<16;i++){s.radio15Bass[i]=-1;s.radio15Drum[i]=0;s.radio15Lead[i]=-1;}
            if(kind==0){
                Radio15DrumSet(s,new[]{1,0,8,0,2,0,8,4,1,0,8,1,2,4,8,4});
                Radio15BassSet(s,new[]{0,-1,0,7,-1,0,5,-1,0,-1,7,5,0,3,-1,7});
                Radio15LeadSet(s,new[]{-1,12,-1,15,12,-1,10,-1,12,15,-1,17,15,12,-1,10});
            }else if(kind==1){
                Radio15DrumSet(s,new[]{1,0,8,0,2,0,0,8,1,8,0,0,2,0,8,4});
                Radio15BassSet(s,new[]{0,-1,-1,0,-1,7,-1,-1,0,-1,5,-1,0,-1,7,-1});
                Radio15LeadSet(s,new[]{12,-1,-1,15,-1,10,-1,12,-1,-1,15,17,-1,12,-1,10});
            }else if(kind==2){
                Radio15DrumSet(s,new[]{1,8,8,8,2,8,8,8,1,8,8,8,2,8,8,12});
                Radio15BassSet(s,new[]{0,0,12,0,0,0,7,0,0,0,12,0,5,0,7,12});
                Radio15LeadSet(s,new[]{12,15,19,15,12,10,15,19,17,15,12,10,8,10,12,15});
            }else if(kind==3){
                Radio15DrumSet(s,new[]{1,0,8,0,2,0,8,0,1,0,8,1,2,0,8,4});
                Radio15BassSet(s,new[]{0,-1,0,-1,0,-1,7,-1,0,-1,0,-1,5,-1,7,-1});
                Radio15LeadSet(s,new[]{12,-1,16,12,19,-1,16,-1,12,14,16,-1,19,16,14,12});
            }else if(kind==4){
                Radio15DrumSet(s,new[]{1,0,0,8,2,0,8,0,1,0,8,0,2,0,8,4});
                Radio15BassSet(s,new[]{0,-1,-1,7,-1,-1,5,-1,0,-1,3,-1,5,-1,7,-1});
                Radio15LeadSet(s,new[]{12,-1,16,-1,19,-1,16,12,-1,14,-1,16,19,-1,16,-1});
            }else if(kind==5){
                Radio15DrumSet(s,new[]{1,0,0,0,0,0,8,0,0,0,0,0,2,0,0,8});
                Radio15BassSet(s,new[]{0,-1,-1,-1,-1,-1,-1,-1,0,-1,-1,-1,7,-1,-1,-1});
                Radio15LeadSet(s,new[]{12,-1,-1,-1,19,-1,-1,-1,15,-1,-1,-1,10,-1,-1,-1});
            }else{
                Radio15DrumSet(s,new[]{1,8,2,8,1,8,2,12,1,8,2,8,1,12,2,12});
                Radio15BassSet(s,new[]{0,-1,0,12,-1,0,-1,7,0,-1,12,0,-1,5,7,-1});
                Radio15LeadSet(s,new[]{12,15,-1,19,12,-1,17,15,12,10,15,-1,19,17,15,12});
            }
            int twist=(int)((h>>3)%3);
            if(twist==1){s.radio15Lead[3]=s.radio15Lead[3]<0?14:s.radio15Lead[3]+2;s.radio15Bass[5]=s.radio15Bass[5]<0?5:s.radio15Bass[5];}
            if(twist==2){s.radio15Drum[7]|=4;s.radio15Lead[11]=s.radio15Lead[11]<0?17:s.radio15Lead[11];}
        }
        static void Radio15DrumSet(Radio15Score s,int[] p){for(int i=0;i<16;i++)s.radio15Drum[i]=p[i];}
        static void Radio15BassSet(Radio15Score s,int[] p){for(int i=0;i<16;i++)s.radio15Bass[i]=p[i];}
        static void Radio15LeadSet(Radio15Score s,int[] p){for(int i=0;i<16;i++)s.radio15Lead[i]=p[i];}

        public int Radio15Section(int bar){
            int b=radio15Bars;
            int intro=Math.Max(2,b/14),outro=Math.Max(2,b/16),bridge=Math.Max(4,b/8);
            int body=b-intro-outro-bridge;
            int verse=body/3,hook=body-verse*2;
            if(bar<intro)return 0;
            bar-=intro;
            if(bar<verse)return 1;
            bar-=verse;
            if(bar<hook)return 2;
            bar-=hook;
            if(bar<verse)return 1;
            bar-=verse;
            if(bar<hook)return 2;
            bar-=hook;
            if(bar<bridge)return 3;
            bar-=bridge;
            if(bar<hook)return 2;
            return 4;
        }
    }

    sealed class Radio15Engine
    {
        const int Radio15Rate=Radio15Music.Radio15Rate;
        int radio15Station,radio15Track;
        float radio15Local;
        bool radio15Jingle;
        Radio15Score radio15Score;
        int radio15LastStep=-1,radio15LastBar=-1;
        float radio15Song;
        readonly Radio15Voice[] radio15Voice=Radio15MakeVoices();
        static Radio15Voice[] Radio15MakeVoices(){
            var v=new Radio15Voice[18];
            for(int i=0;i<v.Length;i++)v[i]=new Radio15Voice();
            return v;
        }
        readonly float[] radio15Ks=new float[2048];
        int radio15KsN,radio15KsI;
        float radio15KsDamp=.496f;
        readonly float[] radio15DelayL=new float[Radio15Rate],radio15DelayR=new float[Radio15Rate];
        int radio15DelayI,radio15DelayN=Radio15Rate/3;
        readonly float[] radio15Cho=new float[2048];
        int radio15ChoI;
        float radio15ChoP;
        readonly float[] radio15Comb0=new float[1559],radio15Comb1=new float[1613],radio15Comb2=new float[1747],radio15Comb3=new float[1861];
        readonly float[] radio15Ap0=new float[241],radio15Ap1=new float[337];
        int radio15C0,radio15C1,radio15C2,radio15C3,radio15A0,radio15A1;
        float radio15KickEnv,radio15Tape,radio15HatHp,radio15DcL,radio15DcR,radio15DcInL,radio15DcInR;
        uint radio15Noise=2463534242;
        readonly float[] radio15Sine=Radio15BuildSine();
        float radio15Peak=.2f;

        static float[] Radio15BuildSine(){
            var t=new float[4097];
            for(int i=0;i<t.Length;i++)t[i]=(float)Math.Sin(2*Math.PI*i/4096);
            return t;
        }
        float Radio15Sin(float cycles){
            float x=(cycles-(int)cycles)*4096;
            int i=(int)x;if(i<0){x+=4096;i+=4096;}
            i&=4095;float f=x-i;
            return radio15Sine[i]+(radio15Sine[i+1]-radio15Sine[i])*f;
        }
        float Radio15Noise(){radio15Noise^=radio15Noise<<13;radio15Noise^=radio15Noise>>17;radio15Noise^=radio15Noise<<5;return radio15Noise*(2f/uint.MaxValue)-1;}
        static float Radio15Hz(int midi)=>440* (float)Math.Pow(2,(midi-69)/12.0);
        static float Radio15Saw(float phase){phase-=(int)phase;if(phase<0)phase+=1;return phase*2-1;}

        public void Radio15Render(float[] stereo,int frames){
            float dt=1f/Radio15Rate;
            for(int i=0;i<frames;i++){
                Radio15Music.Radio15Locate(radio15Station,Radio15StationTime(),out int track,out float local,out bool jingle);
                if(track!=radio15Track||jingle!=radio15Jingle){
                    radio15Track=track;radio15Jingle=jingle;radio15Local=local;
                    radio15Score=Radio15Music.Radio15Track(radio15Station,radio15Track);
                    radio15LastStep=radio15LastBar=-1;
                    if(!jingle)radio15Song=local;
                }else radio15Local=local;
                float l,r;
                if(radio15Jingle)Radio15JingleSample(local,out l,out r);
                else Radio15SongSample(dt,out l,out r);
                Radio15Effects(ref l,ref r);
                // Station 5 (ambient and jungle) sat near -20.12 dBFS; lift toward -16 without clipping.
                if(radio15Station==5){l=Radio15Soft(l*1.61f);r=Radio15Soft(r*1.61f);}
                stereo[i*2]=l;stereo[i*2+1]=r;
                if(!radio15Jingle)radio15Song+=dt;
            }
        }

        float radio15Clock;
        float Radio15StationTime()=>radio15Clock;
        public void Radio15Seek(int station,float time){
            radio15Clock=time;
            Radio15SeekBody(station,time);
        }
        void Radio15SeekBody(int station,float time){
            radio15Station=station;
            Radio15Music.Radio15Locate(station,time,out radio15Track,out radio15Local,out radio15Jingle);
            radio15Score=Radio15Music.Radio15Track(station,radio15Track);
            radio15Song=radio15Jingle?0:radio15Local;
            radio15LastStep=radio15LastBar=-1;
            for(int i=0;i<radio15Voice.Length;i++)radio15Voice[i].radio15On=false;
            Array.Clear(radio15Ks,0,radio15Ks.Length);
            Array.Clear(radio15DelayL,0,radio15DelayL.Length);Array.Clear(radio15DelayR,0,radio15DelayR.Length);
            Array.Clear(radio15Cho,0,radio15Cho.Length);
            Array.Clear(radio15Comb0,0,radio15Comb0.Length);Array.Clear(radio15Comb1,0,radio15Comb1.Length);
            Array.Clear(radio15Comb2,0,radio15Comb2.Length);Array.Clear(radio15Comb3,0,radio15Comb3.Length);
            Array.Clear(radio15Ap0,0,radio15Ap0.Length);Array.Clear(radio15Ap1,0,radio15Ap1.Length);
            radio15KsN=radio15KsI=radio15DelayI=radio15ChoI=0;
            radio15C0=radio15C1=radio15C2=radio15C3=radio15A0=radio15A1=0;
            radio15KickEnv=radio15Tape=radio15HatHp=0;
            radio15DcL=radio15DcR=radio15DcInL=radio15DcInR=0;
            radio15Noise=Valley.Hash(unchecked((uint)(station*1009+radio15Track*17+3)))|1u;
            radio15Peak=.2f;
        }

        void Radio15SongSample(float dt,out float left,out float right){
            var sc=radio15Score;
            float beat=radio15Song*sc.radio15Bpm/60f;
            int bar=(int)(beat/4f);if(bar>=sc.radio15Bars)bar=sc.radio15Bars-1;if(bar<0)bar=0;
            int section=sc.Radio15Section(bar);
            float beatInBar=beat-bar*4;
            // Swing: delay the off eighths.
            float swung=beatInBar;
            float eighth=swung*2f;
            int e=(int)eighth;
            float ef=eighth-e;
            if((e&1)==1)ef=Math.Max(0,(ef-sc.radio15Swing)/(1-sc.radio15Swing+1e-4f));
            else ef=Math.Min(1,ef/(1-sc.radio15Swing+1e-4f));
            float stepF=(e+ef)*2f;
            int step=((int)stepF)&15;
            bool fill=section!=0&&((bar+1)%4==0)&&step>=12;
            if(bar!=radio15LastBar){radio15LastBar=bar;if(fill||step==0)Radio15FillMaybe(section,bar);}
            if(step!=radio15LastStep){radio15LastStep=step;Radio15Step(sc,section,step,fill,bar);}
            Radio15MixVoices(dt,section,out left,out right);
            radio15Clock+=dt;
        }

        void Radio15FillMaybe(int section,int bar){
            if(section==0||section==4)return;
            if((bar%4)!=3)return;
            Radio15Snare(1);
        }

        void Radio15Step(Radio15Score sc,int section,int step,bool fill,int bar){
            int drum=sc.radio15Drum[step];
            if(section==0&&step%4!=0)drum&=1;
            if(section==4&&step>8)drum&=1;
            if(fill){drum|=2;if(step>=12)drum|=8;}
            if((drum&1)!=0)Radio15Kick(sc.radio15Kind);
            if((drum&2)!=0)Radio15Snare(sc.radio15Kind);
            if((drum&8)!=0)Radio15Hat(sc.radio15Kind,step%4==2);
            if((drum&4)!=0)Radio15Hat(sc.radio15Kind,true);
            int chord=sc.radio15Chord[bar%sc.radio15Prog];
            int qual=sc.radio15Qual[bar%sc.radio15Prog];
            int root=48+sc.radio15Key+chord;
            if(root>60)root-=12;
            int bass=sc.radio15Bass[step];
            bool bassOn=bass>=0&&section!=4||bass>=0&&step%8==0;
            if(section==0)bassOn=bass>=0&&step%4==0;
            if(bassOn){
                int note=root-12+bass;
                Radio15Bass(note,sc.radio15Kind,section);
                Radio15Sub(note-12,sc.radio15Kind);
            }
            bool keys=section==1||section==2||section==3;
            if(sc.radio15Kind==2||sc.radio15Kind==5)keys=section!=4;
            if(keys&&(step==0||step==8||(sc.radio15Kind==0&&(step==6||step==14))||(sc.radio15Kind==2&&step%2==0))){
                Radio15Chord(root+12,qual,sc.radio15Kind,section);
            }
            if((sc.radio15Kind==3||sc.radio15Kind==0||sc.radio15Kind==4)&&(step==0||step==8||step==4||step==12))
                Radio15Pluck(root+12+(step==8?7:0),sc.radio15Kind);
            int lead=sc.radio15Lead[step];
            if(lead>=0&&(section==2||section==3||(section==1&&sc.radio15Kind==2))){
                int n=60+sc.radio15Key+lead%12+(lead>=12?12:0);
                Radio15Lead(n,sc.radio15Kind);
            }
        }

        void Radio15Kick(int kind){
            radio15KickEnv=1;
            float decay=kind==1?.22f:kind==4?.28f:kind==6?.12f:.18f;
            float start=kind==1?92:kind==6?140:118;
            Radio15Tone(0,start,decay,.48f,kind==1?.55f:.35f);
        }
        void Radio15Snare(int kind){
            Radio15Tone(1,kind==1?180:196,kind==4?.16f:.12f,.28f,.2f);
            Radio15NoiseHit(2,kind==1?.18f:.13f,kind==1?.42f:.34f,kind==4?.4f:.7f);
        }
        void Radio15Hat(int kind,bool open){
            Radio15NoiseHit(3,open?.16f:.045f,kind==5?.08f:.16f,1.4f);
        }
        void Radio15Bass(int midi,int kind,int section){
            float amp=section==2?.34f:.28f;
            if(kind==2)Radio15SawBass(midi,amp);
            else Radio15Tone(4,Radio15Hz(midi),kind==4?.42f:.28f,amp,kind==1?.15f:.4f);
        }
        void Radio15Sub(int midi,int kind){
            Radio15Tone(5,Radio15Hz(midi),.36f,kind==5?.22f:.26f,.05f);
        }
        void Radio15Chord(int root,int qual,int kind,int section){
            int third=qual==0||qual==2||qual==4?4:3;
            int fifth=7;
            int sev=qual==2?10:qual==3?10:qual==4?11:-1;
            float amp=section==2?.11f:.08f;
            if(kind==2||kind==5){
                Radio15Pad(6,root,amp);
                Radio15Pad(7,root+third,amp*.9f);
                Radio15Pad(8,root+fifth,amp*.85f);
            }else{
                Radio15Fm(6,root,amp,kind);
                Radio15Fm(7,root+third,amp*.9f,kind);
                Radio15Fm(8,root+fifth,amp*.85f,kind);
                if(sev>0)Radio15Fm(9,root+sev,amp*.7f,kind);
            }
        }
        void Radio15Lead(int midi,int kind){
            if(kind==3)Radio15Pluck(midi,kind);
            else if(kind==2)Radio15Pad(10,midi,.09f);
            else Radio15Fm(10,midi,.10f,kind);
        }
        void Radio15Pluck(int midi,int kind){
            float hz=Radio15Hz(midi);
            int n=(int)(Radio15Rate/Math.Max(40,hz));
            if(n<8)n=8;if(n>2040)n=2040;
            radio15KsN=n;radio15KsI=0;
            radio15KsDamp=kind==3?.492f:.488f;
            for(int i=0;i<n;i++)radio15Ks[i]=Radio15Noise()*(.55f-.4f*i/n);
            Radio15Alloc(11).Radio15StartKs(.22f,kind==3?.9f:.55f);
        }

        Radio15Voice Radio15Alloc(int slot){
            if(slot<0||slot>=radio15Voice.Length)slot=radio15Voice.Length-1;
            return radio15Voice[slot];
        }
        void Radio15Tone(int slot,float hz,float decay,float amp,float click){
            var v=Radio15Alloc(slot);v.Radio15StartTone(hz,decay,amp,click);
        }
        void Radio15NoiseHit(int slot,float decay,float amp,float bright){
            var v=Radio15Alloc(slot);v.Radio15StartNoise(decay,amp,bright);
        }
        void Radio15SawBass(int midi,float amp){
            var v=Radio15Alloc(4);v.Radio15StartSaw(Radio15Hz(midi),.30f,amp);
        }
        void Radio15Pad(int slot,int midi,float amp){
            var v=Radio15Alloc(slot);v.Radio15StartPad(Radio15Hz(midi),.55f,amp);
        }
        void Radio15Fm(int slot,int midi,float amp,int kind){
            var v=Radio15Alloc(slot);v.Radio15StartFm(Radio15Hz(midi),kind==4?.7f:.42f,amp,kind==4?1.6f:2.4f);
        }

        void Radio15MixVoices(float dt,int section,out float left,out float right){
            float l=0,r=0;
            for(int i=0;i<radio15Voice.Length;i++){
                var v=radio15Voice[i];
                if(!v.radio15On)continue;
                float s=v.Radio15Tick(dt,this);
                float pan=i==7?.18f:i==8?-.16f:i==3?.22f:i==11?.12f:0;
                l+=s*(1-pan);r+=s*(1+pan);
            }
            if(radio15KsN>0&&radio15Voice[11].radio15On){
                int n=radio15KsN,i0=radio15KsI,i1=i0+1;if(i1>=n)i1=0;
                float a=radio15Ks[i0];
                float b=(a+radio15Ks[i1])*radio15KsDamp;
                radio15Ks[i0]=b;radio15KsI=i1;
                var kv=radio15Voice[11];
                l+=b*kv.radio15Amp*kv.radio15Env;r+=b*kv.radio15Amp*kv.radio15Env;
            }else if(!radio15Voice[11].radio15On)radio15KsN=0;
            float duck=1-.58f*radio15KickEnv;
            if(section!=0){l*=.55f+.45f*duck;r*=.55f+.45f*duck;}
            radio15KickEnv*=.9992f;
            left=l;right=r;
        }

        internal float Radio15VoiceNoise()=>Radio15Noise();
        internal float Radio15VoiceSin(float c)=>Radio15Sin(c);
        internal float Radio15VoiceSaw(float p)=>Radio15Saw(p);

        void Radio15JingleSample(float t,out float left,out float right){
            var notes=Radio15Talk.Radio15JingleNotes[radio15Station];
            float step=Radio15Talk.Radio15JingleSeconds/notes.Length;
            int n=(int)(t/step);if(n>=notes.Length)n=notes.Length-1;
            float into=t-n*step;
            float hz=220*(float)Math.Pow(2,notes[n]/12.0);
            float env=Math.Min(1,into*80)*(float)Math.Exp(-into*3.2f);
            float s=env*.28f*(Radio15Sin(hz*t)+.35f*Radio15Sin(hz*2*t)+.12f*Radio15Saw(hz*t*.5f));
            float hat=Radio15Noise()*.04f*(float)Math.Exp(-into*18);
            left=s+hat;right=s*.96f+hat*.8f;
            radio15Clock+=1f/Radio15Rate;
        }

        void Radio15Effects(ref float l,ref float r){
            // Chorus
            radio15ChoP+=.7f/Radio15Rate;if(radio15ChoP>1)radio15ChoP-=1;
            float mod=Radio15Sin(radio15ChoP)*18+22;
            radio15Cho[radio15ChoI]= (l+r)*.5f;
            int delay=(int)mod;int ci=radio15ChoI-delay;if(ci<0)ci+=radio15Cho.Length;
            float ch=radio15Cho[ci];
            radio15ChoI++;if(radio15ChoI>=radio15Cho.Length)radio15ChoI=0;
            l+=ch*.18f;r+=ch*.16f;
            // Delay
            int di=radio15DelayI;
            float dl=radio15DelayL[di],dr=radio15DelayR[di];
            radio15DelayL[di]=l+dl*.38f;radio15DelayR[di]=r+dr*.36f;
            radio15DelayI++;if(radio15DelayI>=radio15DelayN)radio15DelayI=0;
            l+=dl*.22f;r+=dr*.22f;
            // Plate-like reverb: four combs and two allpass.
            float rev=Radio15Comb(radio15Comb0,ref radio15C0,l,.78f)+Radio15Comb(radio15Comb1,ref radio15C1,r,.76f)
                +Radio15Comb(radio15Comb2,ref radio15C2,l,.74f)+Radio15Comb(radio15Comb3,ref radio15C3,r,.73f);
            rev=Radio15Allpass(radio15Ap0,ref radio15A0,rev,.5f);
            rev=Radio15Allpass(radio15Ap1,ref radio15A1,rev,.5f);
            l+=rev*.18f;r+=rev*.17f;
            // Tape noise and slow wow already in voices; hiss keeps gaps alive.
            radio15Tape=radio15Tape*.995f+Radio15Noise()*.005f;
            l+=radio15Tape*.012f+Radio15Noise()*.0035f;
            r+=radio15Tape*.011f+Radio15Noise()*.0035f;
            // DC block, gentle compress, safety clip.
            float ol=l-radio15DcInL+.995f*radio15DcL,or=r-radio15DcInR+.995f*radio15DcR;
            radio15DcInL=l;radio15DcInR=r;radio15DcL=ol;radio15DcR=or;
            l=ol;r=or;
            float peak=Math.Max(Math.Abs(l),Math.Abs(r));
            radio15Peak+=(peak-radio15Peak)*(peak>radio15Peak?.2f:.002f);
            if(radio15Peak>.55f){float g=.55f/radio15Peak;l*=g;r*=g;}
            l=Radio15Soft(l*1.15f);r=Radio15Soft(r*1.15f);
        }
        static float Radio15Comb(float[] buf,ref int i,float x,float fb){
            float y=buf[i];buf[i]=x+y*fb;i++;if(i>=buf.Length)i=0;return y;
        }
        static float Radio15Allpass(float[] buf,ref int i,float x,float g){
            float y=buf[i];float v=x+y*g;buf[i]=v;i++;if(i>=buf.Length)i=0;return y-v*g;
        }
        static float Radio15Soft(float x){
            float a=Math.Abs(x);
            if(a<=.7f)return x;
            float over=(a-.7f)/.3f;a=.7f+.28f*(over/(1+over));
            return x<0?-a:a;
        }
    }

    sealed class Radio15Voice
    {
        public bool radio15On;
        public float radio15Env,radio15Amp;
        int radio15Type; // 0 tone 1 noise 2 saw 3 pad 4 fm 5 ks
        float radio15Phase,radio15Phase2,radio15Hz,radio15Decay,radio15Click,radio15Bright,radio15Mod,radio15Index;
        float radio15Filt,radio15Cut;

        public void Radio15StartTone(float hz,float decay,float amp,float click){
            radio15On=true;radio15Type=0;radio15Hz=hz;radio15Decay=decay;radio15Amp=amp;radio15Click=click;
            radio15Env=1;radio15Phase=0;radio15Filt=0;
        }
        public void Radio15StartNoise(float decay,float amp,float bright){
            radio15On=true;radio15Type=1;radio15Decay=decay;radio15Amp=amp;radio15Bright=bright;radio15Env=1;radio15Filt=0;
        }
        public void Radio15StartSaw(float hz,float decay,float amp){
            radio15On=true;radio15Type=2;radio15Hz=hz;radio15Decay=decay;radio15Amp=amp;radio15Env=1;radio15Phase=0;radio15Cut=.18f;radio15Filt=0;
        }
        public void Radio15StartPad(float hz,float decay,float amp){
            radio15On=true;radio15Type=3;radio15Hz=hz;radio15Decay=decay;radio15Amp=amp;radio15Env=1;radio15Phase=0;radio15Phase2=.013f;radio15Cut=.08f;radio15Filt=0;
        }
        public void Radio15StartFm(float hz,float decay,float amp,float index){
            radio15On=true;radio15Type=4;radio15Hz=hz;radio15Decay=decay;radio15Amp=amp;radio15Index=index;radio15Env=1;radio15Phase=0;radio15Mod=0;
        }
        public void Radio15StartKs(float decay,float amp){
            radio15On=true;radio15Type=5;radio15Decay=decay;radio15Amp=amp;radio15Env=1;
        }

        public float Radio15Tick(float dt,Radio15Engine e){
            if(!radio15On)return 0;
            radio15Env-=dt/Math.Max(.02f,radio15Decay);
            if(radio15Env<=0){radio15On=false;radio15Env=0;return 0;}
            float env=radio15Env*radio15Env;
            if(radio15Type==0){
                radio15Phase+=radio15Hz*(1+radio15Click*radio15Env*radio15Env)*dt;
                float s=e.Radio15VoiceSin(radio15Phase);
                radio15Click*=.96f;
                return s*env*radio15Amp;
            }
            if(radio15Type==1){
                float n=e.Radio15VoiceNoise();
                radio15Filt+=(n-radio15Filt)*Math.Min(1,radio15Bright*.25f);
                float hp=n-radio15Filt;
                return hp*env*radio15Amp;
            }
            if(radio15Type==2){
                radio15Phase+=radio15Hz*dt;
                float saw=e.Radio15VoiceSaw(radio15Phase)+.7f*e.Radio15VoiceSaw(radio15Phase*1.007f);
                radio15Cut=.05f+.22f*radio15Env;
                radio15Filt+=(saw-radio15Filt)*radio15Cut;
                return radio15Filt*env*radio15Amp;
            }
            if(radio15Type==3){
                radio15Phase+=radio15Hz*dt;radio15Phase2+=radio15Hz*1.009f*dt;
                float saw=e.Radio15VoiceSaw(radio15Phase)+e.Radio15VoiceSaw(radio15Phase2)+.6f*e.Radio15VoiceSaw(radio15Phase*.997f);
                radio15Cut=.03f+.12f*radio15Env;
                radio15Filt+=(saw-radio15Filt)*radio15Cut;
                return radio15Filt*env*radio15Amp*.55f;
            }
            if(radio15Type==4){
                radio15Mod+=radio15Hz*2*dt;
                radio15Phase+=radio15Hz*dt;
                float m=e.Radio15VoiceSin(radio15Mod)*radio15Index*radio15Env;
                return e.Radio15VoiceSin(radio15Phase+m)*env*radio15Amp;
            }
            return 0;
        }
    }
}
