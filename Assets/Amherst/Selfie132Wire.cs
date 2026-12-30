using System;
using Unity.Collections;
using Amherst.Net16;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const byte Selfie132Kind=56;
        const int Selfie132Seats=Net16Session.MaxPeers,Selfie132Header=10;
        const int Selfie132Part=Net16Session.Part-Selfie132Header;
        // Charge every piece for a full session header, even when Net16 packs two together.
        const int Selfie132Overhead=24+3+Selfie132Header;
        static int Selfie132Pieces(int bytes)=>(bytes+Selfie132Part-1)/Selfie132Part;

        sealed class Selfie132Budget
        {
            readonly double[] when=new double[96];
            readonly int[] size=new int[96];
            int head,count;
            internal int bytes,peak;
            internal bool Take(double now,int cost,int limit=40000){
                while(count>0&&now-when[head]>=1){
                    bytes-=size[head];
                    head=(head+1)%when.Length;
                    count--;
                }
                if(count==when.Length||bytes+cost>limit)return false;
                int at=(head+count++)%when.Length;
                when[at]=now;size[at]=cost;
                bytes+=cost;peak=Math.Max(peak,bytes);
                return true;
            }
        }

        sealed class Selfie132Stream
        {
            internal readonly Selfie132Budget input=new(),output=new();
            internal byte[] building=new byte[Selfie132Max],ready=new byte[Selfie132Max];
            internal Texture2D texture;
            internal int generation=-1,mask,length,parts,recipients,bytes;
            internal uint number,complete;
            internal double start,received,lastFrame;
            internal bool pending,visible,seen;
            internal void Reset(){
                mask=parts=recipients=0;
                seen=pending=visible=false;
                lastFrame=0;
            }
            internal bool Accept(double now,uint seq,int size,int piece,byte[] source,int offset,int take){
                if(!input.Take(now,take+Selfie132Overhead))return false;
                if(!seen||unchecked((int)(seq-number))>0){
                    seen=true;number=seq;parts=0;length=size;start=now;
                }
                if(seq!=number||length!=size||now-start>.32||(parts&(1<<piece))!=0)return false;
                Buffer.BlockCopy(source,offset,building,piece*Selfie132Part,take);
                parts|=1<<piece;
                if(parts!=(1<<Selfie132Pieces(size))-1||now-lastFrame<.065)return false;
                lastFrame=now;
                if(!Selfie132Jpeg(building,size))return false;
                (building,ready)=(ready,building);
                complete=seq;bytes=size;received=now;
                return true;
            }
        }

        Selfie132Stream[] selfie132Streams;
        Net16Writer selfie132Writer;
        uint selfie132Sequence;
        int selfie132Next, selfie132Turn;
        const int Selfie132All=(1<<Selfie132Seats)-1;

        int Selfie132Call{
            get{
#if AMHERST_TESTS
                if(selfie132Testing)return Selfie132TestMask();
#endif
                return talk132Call&Selfie132All;
            }
        }
        int Selfie132Video{
            get{
#if AMHERST_TESTS
                if(selfie132Testing)return Selfie132TestMask()&selfie138Video;
#endif
                return talk132Video&Selfie132Call;
            }
        }
        bool Selfie132Filming=>!coop16ServerOn&&(Selfie132Video&(1<<Coop16Me))!=0;

        // Only the call authority can authorize a relay when the host isn't a participant.
        partial void Selfie132RelayMask(int sender,ref int audience);
        int Selfie132Audience(int sender){
            int bit=1<<sender;
            int audience=(Selfie132Video&bit)!=0?Selfie132Call:0;
            if(!coop16Client&&sender!=Coop16Me&&audience==0)Selfie132RelayMask(sender,ref audience);
            return audience&Selfie132All&~bit;
        }

        Selfie132Stream Selfie132Get(int seat,int mask){
            selfie132Streams??=new Selfie132Stream[Selfie132Seats];
            var s=selfie132Streams[seat]??=new Selfie132Stream();
            int gen=coop16Client?coop16Guests[seat].gen:coop16Gen[seat];
            if(s.generation!=gen||s.mask!=mask){
                s.Reset();s.generation=gen;s.mask=mask;
            }
            return s;
        }

        void Selfie132Hear(int from,Net16Reader r){
            int seat=r.Byte(),generation=r.Byte();
            uint number=r.U32();
            int length=r.U16(),piece=r.Byte();
            if(!r.Ok||coop16.ReliableId>=0||seat>=Selfie132Seats||seat==Coop16Me||
               (coop16Client?from!=0:from!=seat)||length<128||length>Selfie132Max||
               piece>=Selfie132Pieces(length)||r.Left!=Math.Min(Selfie132Part,length-piece*Selfie132Part)){
                r.Ok=false;return;
            }
            int mask=Selfie132Audience(seat);
            if(mask==0||coop16Client&&(generation!=coop16Guests[seat].gen||
               (mask&(1<<Coop16Me))==0)||!coop16Client&&generation!=coop16Gen[seat])return;
            var s=Selfie132Get(seat,mask);
            if(!s.Accept(Coop16Now,number,length,piece,r.Data,r.At,r.Left))return;
            s.pending=!coop16ServerOn&&(mask&(1<<Coop16Me))!=0;
            if(!coop16Client)s.recipients=mask&~1;
        }

        void Selfie132Queue(NativeArray<byte> jpeg,int audience){
            if(!coop16On||audience==0||jpeg.Length<128||jpeg.Length>Selfie132Max)return;
            int me=Coop16Me;
            var s=Selfie132Get(me,audience);
            if(s.generation<0||s.recipients!=0&&Coop16Now-s.received<.22)return;
            NativeArray<byte>.Copy(jpeg,0,s.building,0,jpeg.Length);
            if(!Selfie132Jpeg(s.building,jpeg.Length))return;
            (s.ready,s.building)=(s.building,s.ready);
            s.complete=++selfie132Sequence;s.bytes=jpeg.Length;s.received=Coop16Now;
            s.recipients=coop16Client?1:audience;
        }

        // Ignore the newest eight slots while datagrams can still be out of order.
        static bool Selfie132Poor(Net16Session.Peer peer){
            if(peer.Waiting>=8||peer.Ping>190)return true;
            ulong bits=peer.seenMask>>8;
            if(bits<1UL<<47)return false;
            int gaps=0;
            for(int i=0;i<48;i++,bits>>=1)if((bits&1)==0&&++gaps>=3)return true;
            return false;
        }

        // Gameplay and voice have already flushed. Never enqueue video for a later retry.
        void Selfie132Send(){
            if(!coop16On||selfie132Streams==null)return;
            double now=Coop16Now;
            int used=0,me=Coop16Me;
            for(int k=0;k<Selfie132Seats;k++){
                int seat=(selfie132Turn+k)%Selfie132Seats;
                var s=selfie132Streams[seat];
                if(s==null||s.mask==0)continue;
                int mask=Selfie132Audience(seat);
                if(mask==0||mask!=s.mask||s.generation!=(coop16Client?coop16Guests[seat].gen:coop16Gen[seat])){
                    s.Reset();continue;
                }
                if(s.recipients==0)continue;
                if(now-s.received>.22){s.recipients=0;continue;}
                int cost=s.bytes+Selfie132Pieces(s.bytes)*Selfie132Overhead;
                for(int to=0;to<Selfie132Seats;to++){
                    int bit=1<<to;
                    if((s.recipients&bit)==0||(used&bit)!=0)continue;
                    s.recipients&=~bit;
                    var peer=coop16.Peers[to];
                    if(!peer.Live||peer.Waiting>=16||now-peer.Heard>.8||peer.Ping>500)continue;
                    bool poor=Selfie132Poor(peer);
                    if(poor&&seat!=me&&(s.complete&1)!=0)continue;
                    if(!Selfie132Link(to).Take(now,cost,poor?24000:62000))continue;
                    if(seat==me&&!s.output.Take(now,cost)){selfie132Slow=now+1;continue;}
                    used|=bit;
                    for(int i=0,offset=0;offset<s.bytes;i++,offset+=Selfie132Part){
                        var w=(selfie132Writer??=new Net16Writer(Net16Session.Part)).Reset();
                        w.Byte(Selfie132Kind);w.Byte(seat);w.Byte(s.generation);
                        w.U32(s.complete);w.U16(s.bytes);w.Byte(i);
                        w.Bytes(s.ready,offset,Math.Min(Selfie132Part,s.bytes-offset));
#if AMHERST_TESTS
                        if(selfie132Testing&&Selfie132Drop())continue;
#endif
                        if(!coop16.Send(to,w.Data,w.Length,false))break;
                    }
                }
            }
            selfie132Turn=(selfie132Turn+1)%Selfie132Seats;
            if(used!=0)coop16.Flush();
        }

        Selfie132Budget[] selfie132Links;
        Selfie132Budget Selfie132Link(int to){
            selfie132Links??=new Selfie132Budget[Selfie132Seats];
            return selfie132Links[to]??=new Selfie132Budget();
        }

        bool Selfie132Waiting(){
            if(selfie132Streams!=null)foreach(var stream in selfie132Streams)
                if(stream!=null&&stream.pending)return true;
            return false;
        }

        void Selfie132Decode(){
            if(selfie132Streams==null||coop16ServerOn)return;
            for(int k=0;k<Selfie132Seats;k++){
                int seat=selfie132Next;
                selfie132Next=(seat+1)%Selfie132Seats;
                var s=selfie132Streams[seat];
                if(s==null||!s.pending)continue;
                s.pending=false;
                if(!coop16On||s.mask!=Selfie132Audience(seat)||Coop16Now-s.received>.35||
                   s.generation!=(coop16Client?coop16Guests[seat].gen:coop16Gen[seat]))continue;
                if(!s.texture)s.texture=new Texture2D(Selfie132Width,Selfie132Height,TextureFormat.RGB24,false);
                // LoadImage takes the whole reusable buffer. Hide any previous tail after EOI.
                Array.Clear(s.ready,s.bytes,s.ready.Length-s.bytes);
                bool loaded;
                try{loaded=s.texture.LoadImage(s.ready,false);}
                catch(UnityException){return;}
                if(loaded){
                    s.visible=true;
#if AMHERST_TESTS
                    if(selfie132Testing)selfie132Decoded[seat]++;
#endif
                }
                return;
            }
        }
    }
}
