using System;

namespace Amherst
{
    internal static class Talk132Codec
    {
        internal const int Rate=16000,Frame=320,Samples=Frame*2,Bytes=3+Samples/2;
        static readonly int[] step={
            7,8,9,10,11,12,13,14,16,17,19,21,23,25,28,31,34,37,41,45,50,55,60,
            66,73,80,88,97,107,118,130,143,157,173,190,209,230,253,279,307,337,371,
            408,449,494,544,598,658,724,796,876,963,1060,1166,1282,1411,1552,1707,
            1878,2066,2272,2499,2749,3024,3327,3660,4026,4428,4871,5358,5894,6484,
            7132,7845,8630,9493,10442,11487,12635,13899,15289,16818,18500,20350,
            22385,24623,27086,29794,32767};
        static readonly int[] adjust={-1,-1,-1,-1,2,4,6,8};

        static int Advance(int value,int code,ref int index){
            int s=step[index],d=(s>>3)+((code&4)!=0?s:0)+((code&2)!=0?s>>1:0)+((code&1)!=0?s>>2:0);
            index=Math.Clamp(index+adjust[code&7],0,88);
            return Math.Clamp(value+((code&8)!=0?-d:d),-32768,32767);
        }

        // Each datagram carries its own predictor and step index.
        internal static void Encode(float[] pcm,byte[] data,int at){
            int value=Math.Clamp((int)(pcm[0]*32767),-32768,32767),index=0;
            int first=Math.Abs((int)(pcm[1]*32767)-value);
            while(index<88&&step[index]<first)index++;
            data[at++]=(byte)value;data[at++]=(byte)(value>>8);data[at++]=(byte)index;
            int low=0;
            for(int i=0;i<Samples;i++){
                int delta=Math.Clamp((int)(pcm[i]*32767),-32768,32767)-value;
                int code=delta<0?8:0,s=step[index];
                delta=Math.Abs(delta);
                if(delta>=s){code|=4;delta-=s;}
                if(delta>=s>>1){code|=2;delta-=s>>1;}
                if(delta>=s>>2)code|=1;
                value=Advance(value,code,ref index);
                if((i&1)==0)low=code;else data[at++]=(byte)(low|code<<4);
            }
        }

        internal static bool Valid(byte[] data,int at,int length)=>length==Bytes&&at>=0&&
            at<=data.Length-Bytes&&data[at+2]<=88;
        internal static void Decode(byte[] data,float[] pcm){
            int value=(short)(data[0]|data[1]<<8),index=data[2];
            for(int i=0;i<Samples;i++){
                int packed=data[3+(i>>1)];
                value=Advance(value,(i&1)==0?packed&15:packed>>4,ref index);
                pcm[i]=value/32768f;
            }
        }
    }

    // Main thread deposits compressed frames. Only the audio thread owns the decoder.
    internal sealed class Talk132Stream
    {
        const int N=Talk132Codec.Samples,B=Talk132Codec.Bytes;
        readonly byte[] ring=new byte[B*8],packet=new byte[B];
        readonly int[] tags=new int[8];
        readonly float[] pcm=new float[N];
        int newest=-1,next=-1,delay,cursor=N,loss;
        internal int BufferMs{get;private set;}=60;
        double last,jitter;
        float previous,dc,low,blend;
        internal volatile float Level;
        internal volatile bool Phone;
        internal int Concealed;
        internal Talk132Stream(){Array.Fill(tags,-1);}

        internal void Push(int seq,byte[] bytes,int at,double now){
            lock(tags){
                int delta=(short)(seq-newest);
                if(newest<0||now-last>.32||delta>=8){
                    Array.Fill(tags,-1);
                    newest=next=seq;
                    // Choose the next talk spurt's delay from recent arrival variation.
                    BufferMs=Math.Clamp(60+(int)(2000*jitter),60,120);
                    delay=16*BufferMs;
                    last=now;
                }else{
                    if((short)(seq-next)<0){
                        // The first datagram of a spurt can arrive second.
                        if(delay<=0||(short)(seq-next)<-2||(short)(newest-seq)>=7)return;
                        next=seq;
                    }
                    if(delta>0){
                        double deviation=Math.Abs(now-last-.04*delta);
                        jitter+=.15*(Math.Min(.06,deviation)-jitter);
                        last=now;newest=seq;
                    }
                    // A stalled audio device must never accumulate a backlog.
                    if((short)(seq-next)>=7)next=(seq-2)&65535;
                }
                Buffer.BlockCopy(bytes,at,ring,(seq&7)*B,B);
                tags[seq&7]=seq;
            }
        }

        int Take(int available){
            lock(tags){
                if(next<0)return available;
                if(delay>0){int skip=Math.Min(delay,available);delay-=skip;return skip;}
                int slot=next&7;
                if(tags[slot]==next){
                    Buffer.BlockCopy(ring,slot*B,packet,0,B);
                    tags[slot]=-1;loss=0;
                }else{
                    if(loss>=1&&(short)(newest-next)<0){newest=next=-1;return available;}
                    if((short)(newest-next)>0)Concealed++;
                    else jitter=Math.Min(.03,jitter+.005);
                    loss++;
                }
                next=(next+1)&65535;
                return 0;
            }
        }

        internal void Read(float[] output){
            int written=0;
            while(written<output.Length){
                if(cursor==N){
                    int skip=Take(output.Length-written);
                    if(skip>0){
                        Array.Clear(output,written,skip);written+=skip;
                        Level=previous=dc=low=0;
                        continue;
                    }
                    if(loss==0)Talk132Codec.Decode(packet,pcm);
                    cursor=0;
                }
                int end=Math.Min(N,cursor+output.Length-written);
                float power=0,target=Phone?1:0;
                int count=end-cursor;
                for(;cursor<end;cursor++){
                    // Repeat one missing frame under a fade. Ease discontinuities over 2 ms.
                    float x=loss==0?pcm[cursor]:loss==1?pcm[cursor]*(1-(cursor+1f)/N):0;
                    if(cursor<32)x=previous+(x-previous)*((cursor+1)/32f);
                    previous=x;
                    dc+=.09f*(x-dc);low+=.72f*(x-dc-low);
                    blend+=.01f*(target-blend);
                    float sample=x+(low-x)*blend;
                    output[written++]=sample;power+=sample*sample;
                }
                Level=Math.Min(1,(float)Math.Sqrt(power/count)*8);
            }
        }
    }
}
