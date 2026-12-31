using System;
using System.Collections.Generic;
using UnityEngine;

// The Echo's ears and voice. Everything heard stays in these arrays: nothing here
// writes a file, a preference, a log line with samples in it, or a network message.
namespace Amherst
{
    // The only way to a microphone. Tests hand in their own.
    internal interface IEcho17Mic
    {
        bool Start();                        // false: none, refused or broken
        void Stop();
        int Rate{get;}
        int Read(float[] into);              // fills the whole array, returns 0, or -1 when the device is gone
    }

    internal sealed class Echo17RealMic:IEcho17Mic
    {
        internal static int Opened;          // how often a real device was opened in this run
        internal const int Loop=1;           // seconds Unity's own ring holds
        // Echo and chat have separate cursors and never open a second device.
        static AudioClip clip;
        static string device;
        static int rate=16000,users;
        static bool asked;
        internal static string Preferred;
        int at;
        bool attached;
        float[] interleaved;

        internal bool Skip(){
            if(!attached||!clip)return false;
            try{at=Microphone.GetPosition(device);return at>=0;}
            catch(Exception){return false;}
        }

        public int Rate=>rate;

        public bool Start(){
            if(attached)return clip!=null;
            try{
                if(clip!=null){at=Math.Max(0,Microphone.GetPosition(device));attached=true;users++;return true;}
                if(!Application.HasUserAuthorization(UserAuthorization.Microphone)){
                    if(!asked){asked=true;Application.RequestUserAuthorization(UserAuthorization.Microphone);}
                    return false;
                }
                var all=Microphone.devices;
                if(all==null||all.Length==0)return false;
                device=string.IsNullOrEmpty(Preferred)?all[0]:Preferred;
                if(Array.IndexOf(all,device)<0)return false;
                Microphone.GetDeviceCaps(device,out int low,out int high);
                rate=high>0?Mathf.Clamp(16000,low,high):16000;
                clip=Microphone.Start(device,true,Loop,rate);
                if(clip==null)return false;
                rate=clip.frequency;at=0;Opened++;attached=true;users++;
                return true;
            }catch(Exception e){
                Debug.LogWarning("AMHERST echo17: no microphone ("+e.GetType().Name+")");
                Stop();
                return false;
            }
        }

        public int Read(float[] into){
            if(!attached||clip==null)return -1;
            try{
                // An unplugged device does not throw: its position just stays at nought.
                if(!Microphone.IsRecording(device)){Stop();return -1;}
                int head=Microphone.GetPosition(device);
                if(head<0){Stop();return -1;}
                int ready=head-at;if(ready<0)ready+=clip.samples;
                if(ready<into.Length)return 0;
                int channels=clip.channels;
                if(channels==1){if(!clip.GetData(into,at))return 0;}
                else{
                    int count=channels*into.Length;
                    if(interleaved==null||interleaved.Length!=count)interleaved=new float[count];
                    if(!clip.GetData(interleaved,at))return 0;
                    for(int i=0,k=0;i<into.Length;i++){
                        float sum=0;
                        for(int c=0;c<channels;c++)sum+=interleaved[k++];
                        into[i]=sum/channels;
                    }
                }
                at=(at+into.Length)%clip.samples;
                return into.Length;
            }catch(Exception){Stop();return -1;}
        }

        public void Stop(){
            if(!attached)return;
            attached=false;
            if(interleaved!=null)Array.Clear(interleaved,0,interleaved.Length);
            if(--users>0||clip==null)return;
            try{
                Microphone.End(device);
                clip.SetData(new float[clip.samples*clip.channels],0);      // nothing left behind
            }catch(Exception){}
            UnityEngine.Object.Destroy(clip);
            clip=null;
        }
    }

    // Loudness over the noise floor, with hysteresis. Keeps a few short pieces of speech: with the sentence it
    // is in and the microphone's own ring never more than eight seconds of what was said.
    internal sealed class Echo17Ears
    {
        internal const int Most=6;
        internal const float Shortest=.6f,Longest=3.5f,Total=8;
        // The speech held here, in seconds: the pieces and the sentence being built.
        internal float Held{get{int n=filled;for(int i=0;i<pieces.Count;i++)n+=pieces[i].Length;return n/(float)rate;}}
        // The oldest go first. .12 s are the lead-in and the frame in hand.
        void Trim(){
            while(pieces.Count>0&&Held>Total-Echo17RealMic.Loop-.12f){Array.Clear(pieces[0],0,pieces[0].Length);pieces.RemoveAt(0);}
        }
        // Forget the sentence in hand: the microphone is gone.
        internal void Drop(){
            Wipe(building);Wipe(before);Wipe(pending);
            filled=pendingN=beforeAt=loud=quiet=frames=clipped=0;
            speaking=waitQuiet=false;
        }
        readonly List<float[]> pieces=new List<float[]>(Most);
        float[] building,before,pending,level;
        int rate,frame,filled,pendingN,beforeAt,loud,quiet,frames,clipped;
        float floor=.004f;
        bool speaking,waitQuiet;

        internal int Rate=>rate;
        internal int Count=>pieces.Count;
        internal float[] Piece(int i)=>pieces[i];
        internal bool Speaking=>speaking||waitQuiet;
        internal float Seconds(int i)=>pieces[i].Length/(float)rate;

        internal Echo17Ears(int rate){Reset(rate);}

        internal void Reset(int newRate){
            Clear();
            rate=Mathf.Max(4000,newRate);
            frame=rate/50;      // 20 ms
            building=new float[(int)(rate*Longest)];
            before=new float[rate/10];
            pending=new float[frame];
            level=new float[(int)(Longest*50)+2];
            pendingN=0;floor=.004f;
        }

        internal void Clear(){
            for(int i=0;i<pieces.Count;i++)Array.Clear(pieces[i],0,pieces[i].Length);
            pieces.Clear();
            Wipe(building);Wipe(before);Wipe(pending);
            filled=pendingN=beforeAt=loud=quiet=frames=clipped=0;
            speaking=waitQuiet=false;
            floor=.004f;
        }
        static void Wipe(float[] a){if(a!=null)Array.Clear(a,0,a.Length);}

        internal void Feed(float[] samples,int count){
            for(int i=0;i<count;i++){
                pending[pendingN++]=samples[i];
                if(pendingN==frame){Frame();pendingN=0;}
            }
        }

        void Frame(){
            float sum=0;int hot=0;
            for(int i=0;i<frame;i++){
                float v=pending[i];sum+=v*v;
                if(v>.985f||v<-.985f)hot++;
            }
            float rms=Mathf.Sqrt(sum/frame);
            // The floor falls at once and rises slowly, so talk does not become the floor.
            if(rms<floor)floor=Mathf.Lerp(floor,rms,.3f);
            else floor=Mathf.Min(rms,floor*(speaking?1.001f:1.012f)+.00002f);
            floor=Mathf.Clamp(floor,.0008f,.2f);
            bool above=rms>Mathf.Max(floor*3f,.012f);
            bool below=rms<Mathf.Max(floor*1.8f,.008f);
            if(waitQuiet){      // the rest of something too long to keep
                quiet=below?quiet+1:0;
                if(quiet>=15){waitQuiet=false;quiet=0;}
                return;
            }
            if(!speaking){
                loud=above?loud+1:0;
                if(loud<3){
                    for(int i=0;i<frame;i++){before[beforeAt]=pending[i];beforeAt=(beforeAt+1)%before.Length;}
                    return;
                }
                speaking=true;quiet=0;filled=0;frames=0;clipped=0;
                for(int i=0;i<before.Length;i++)building[filled++]=before[(beforeAt+i)%before.Length];
            }
            int take=Mathf.Min(frame,building.Length-filled);
            Array.Copy(pending,0,building,filled,take);filled+=take;
            if(frames<level.Length)level[frames++]=rms;
            clipped+=hot;
            Trim();
            quiet=below?quiet+1:0;
            if(quiet>=15)Finish(filled-quiet*frame+frame*3);
            else if(filled>=building.Length){Finish(filled);waitQuiet=true;quiet=0;}
        }

        void Finish(int length){
            speaking=false;loud=0;
            length=Mathf.Clamp(length,0,filled);
            float seconds=length/(float)rate;
            // Speech swells and falls; a fan or a motor that starts up does not.
            int n=Mathf.Max(1,frames-quiet);
            float mean=0,spread=0;
            for(int i=0;i<n;i++)mean+=level[i];
            mean/=n;
            for(int i=0;i<n;i++)spread+=(level[i]-mean)*(level[i]-mean);
            spread=Mathf.Sqrt(spread/n)/Mathf.Max(1e-5f,mean);
            bool harsh=clipped>length/5;
            if(seconds>=Shortest&&spread>.25f&&!harsh){
                if(pieces.Count>=Most){Array.Clear(pieces[0],0,pieces[0].Length);pieces.RemoveAt(0);}
                var piece=new float[length];
                Array.Copy(building,piece,length);
                pieces.Add(piece);
            }
            Array.Clear(building,0,building.Length);
            filled=0;quiet=0;
            Trim();
        }
    }

    // What the figure sounds like: lower by a few percent, a little hollow, a short echo,
    // and never louder than somebody talking.
    internal static class Echo17Sound
    {
        internal const int Rate=16000;
        internal const float Loudness=.07f,Peak=.3f;

        internal static float[] Voice(float[] source,int sourceRate,float pitch){
            if(source==null||source.Length<2)return new float[1];
            pitch=Mathf.Clamp(pitch,.92f,.97f);
            float step=pitch*sourceRate/Rate;
            int dry=Mathf.Max(1,(int)((source.Length-1)/step));
            int d1=(int)(Rate*.17f),d2=(int)(Rate*.34f),comb=(int)(Rate*.004f);
            var mid=new float[dry];
            float low=0,high=0,last=0;
            float a=1-Mathf.Exp(-2*Mathf.PI*2900f/Rate),b=Mathf.Exp(-2*Mathf.PI*230f/Rate);
            for(int i=0;i<dry;i++){
                float at=i*step;int k=(int)at;
                float v=Mathf.Lerp(source[k],source[Mathf.Min(source.Length-1,k+1)],at-k);
                low+=a*(v-low);
                high=b*(high+low-last);last=low;
                mid[i]=high+(i>=comb?.38f*mid[i-comb]:0);      // the hollow ring
            }
            var made=new float[dry+d2];
            for(int i=0;i<made.Length;i++){
                float v=i<dry?mid[i]:0;
                if(i>=d1&&i-d1<dry)v+=.34f*mid[i-d1];
                if(i>=d2&&i-d2<dry)v+=.14f*mid[i-d2];
                made[i]=v;
            }
            Array.Clear(mid,0,mid.Length);      // a copy of what was said
            Level(made);
            return made;
        }

        internal static void Level(float[] s){
            double sum=0;int n=0;float top=0;
            for(int i=0;i<s.Length;i++){
                float m=Mathf.Abs(s[i]);top=Mathf.Max(top,m);
                if(m>.004f){sum+=s[i]*s[i];n++;}
            }
            if(top<1e-5f)return;
            float gain=n>0?Loudness/Mathf.Max(1e-5f,(float)Math.Sqrt(sum/n)):1;
            gain=Mathf.Min(gain,Peak/top);
            for(int i=0;i<s.Length;i++)s[i]*=gain;
        }

        internal static float Rms(float[] s){
            double sum=0;int n=0;
            for(int i=0;i<s.Length;i++)if(Mathf.Abs(s[i])>.004f){sum+=s[i]*s[i];n++;}
            return n>0?(float)Math.Sqrt(sum/n):0;
        }

        internal static float[] Whistle(){
            var s=new float[(int)(Rate*.95f)];
            float phase=0;
            for(int i=0;i<s.Length;i++){
                float t=i/(float)Rate;
                float u=t<.35f?t/.35f:t<.47f?-1:(t-.47f)/.48f;
                if(u<0)continue;
                float hz=t<.35f?Mathf.Lerp(1350,1980,u):Mathf.Lerp(1900,1500,u);
                phase+=2*Mathf.PI*hz/Rate;
                s[i]=Mathf.Sin(phase)*Mathf.Sin(Mathf.PI*Mathf.Clamp01(u))*.4f;
            }
            return s;
        }

        // The times of the last presses or footfalls, played back with the same gaps.
        static float[] Beats(IReadOnlyList<float> times,float length,out int[] starts){
            starts=new int[times.Count];
            float at=0;
            for(int i=0;i<times.Count;i++){
                if(i>0)at+=Mathf.Clamp(times[i]-times[i-1],.12f,.8f);
                starts[i]=(int)(at*Rate);
            }
            return new float[(int)((at+length)*Rate)+1];
        }
        internal static float[] Horn(IReadOnlyList<float> times){
            var s=Beats(times,.24f,out var starts);
            int n=(int)(Rate*.22f);
            foreach(int from in starts)for(int i=0;i<n&&from+i<s.Length;i++){
                float t=i/(float)Rate;
                float env=Mathf.Clamp01(t*60)*Mathf.Clamp01((.22f-t)*40);
                s[from+i]+=(Mathf.Sin(2*Mathf.PI*370*t)+.7f*Mathf.Sin(2*Mathf.PI*466*t)+.3f*Mathf.Sin(2*Mathf.PI*1110*t))*env*.2f;
            }
            return s;
        }
        internal static float[] Steps(IReadOnlyList<float> times){
            var s=Beats(times,.1f,out var starts);
            var random=new System.Random(17);
            int n=(int)(Rate*.09f);
            foreach(int from in starts){
                float low=0;
                for(int i=0;i<n&&from+i<s.Length;i++){
                    low+=.22f*((float)random.NextDouble()*2-1-low);
                    s[from+i]+=low*Mathf.Exp(-i/(Rate*.018f));
                }
            }
            return s;
        }

        // Laughter, at the character's pitch. Never out of a remembered piece: it outlasts the encounter,
        // and nothing of the player's does.
        internal static float[] Laugh(bool high){
            var made=new float[(int)(Rate*1.25f)];
            float phase=0;
            for(int k=0;k<5;k++){
                int from=(int)(k*.23f*Rate),n=(int)(.15f*Rate);
                float hz=(high?250f:140f)*(1.12f-.05f*k);
                for(int i=0;i<n&&from+i<made.Length;i++){
                    phase+=2*Mathf.PI*hz/Rate;
                    float v=0;
                    for(int h=1;h<=10;h++){
                        float f=h*hz;
                        float w=Mathf.Exp(-(f-750)*(f-750)/90000f)+.6f*Mathf.Exp(-(f-1180)*(f-1180)/110000f)+.08f;
                        v+=Mathf.Sin(phase*h)*w/h;
                    }
                    made[from+i]=v*Mathf.Sin(Mathf.PI*i/n)*.3f*(1-.12f*k);
                }
            }
            return made;
        }
    }
}
