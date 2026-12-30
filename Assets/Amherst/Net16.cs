// A small session layer over datagrams: one host, up to three guests, no game types.
//
//   Every datagram is under 1200 bytes and starts "A16", protocol version, kind.
//   Join: Hello -> Welcome(id, token) or Reject(reason). The first Data confirms the offer.
//   Data: token, sequence, reliable acks, ping stamps, then messages. Reliable messages arrive
//   once and in order; long ones are cut into parts. Unreliable ones may be lost or reordered,
//   never doubled. Every byte from outside is treated as hostile.
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Amherst.Net16 {
    public enum Net16State{Off,Hosting,Searching,Joining,Joined,Failed}
    public enum Net16Reason:byte{None,Left,TimedOut,Kicked,WrongCode,Full,Version,Content,BadPackets,HostClosed,TooManyTries,NoAnswer}
    public struct Net16Found{
        public Net16Address Address;public int Players,Capacity126;public string Name;public bool SameContent;public double Seen;
        public bool CanJoin126=>SameContent&&Players<(Capacity126>0?Capacity126:Net16Session.MaxPlayers);
        public string Listing126;
    }
    public sealed class Net16Session {
        public const int Version=7,MaxPlayers=4,MaxPeers=5,MaxDatagram=1180,DefaultPort=47616,CodeLength=6,NameLength=16;
        public const int MaxMessage=32*1024,Part=1100;
        const int Queue=512,Window=32,BadLimit=24;
        // Long enough for a game that stands still to load or compile; then the other side is told.
        const double Timeout=15,KeepAlive=.25,Resend=.14;
        const double Gone=8,Held=60;            // in a full game a seat this silent may be taken back; a lost player's seat is kept free
        const byte KFind=1,KHere=2,KHello=3,KWelcome=4,KReject=5,KData=6,KBye=7;
        const string CodeLetters="ABCDEFGHKLNPQRSTUVWXYZ23456789";

        internal sealed class Out{public readonly byte[] Data=new byte[Part];public int Length;public bool More,Acked;public double Sent;}
        internal sealed class In{public readonly byte[] Data=new byte[Part];public int Length;public bool More,Here;}
        public sealed class Peer {
            public bool Live;public int Id;public Net16Address Address;public string Name="";public uint Token,Nonce;
            internal uint who;internal double held;      // who sits or sat here, and until when it is kept for them
            public float Ping;public long BytesIn,BytesOut;
            public float Bad;internal double badAt;       // unreadable lately
            internal double Heard,Sent;
            // reliable out: base..next-1 wait for an ack
            internal Out[] send;internal ushort sendBase,sendNext;
            internal In[] receive;internal ushort expect;
            internal byte[] whole;internal int wholeLength;
            internal Net16Writer pack;internal ushort packSeq;internal ushort seenSeq;internal ulong seenMask;internal bool seenAny;
            internal float talk132Packets,packets,bytes,server130Messages;internal double refill;
            internal ushort echo;internal double echoAt;internal bool hasEcho,owesAck;
            internal void Clear(){
                if(send==null){
                    send=new Out[Queue];for(int i=0;i<Queue;i++)send[i]=new Out();
                    receive=new In[Window];for(int i=0;i<Window;i++)receive[i]=new In();
                    whole=new byte[MaxMessage];pack=new Net16Writer(MaxDatagram);
                }
                sendBase=sendNext=expect=packSeq=seenSeq=0;seenMask=0;seenAny=false;wholeLength=0;pack.Reset();
                foreach(var r in receive)r.Here=false;
                Ping=0;BytesIn=BytesOut=0;Bad=0;talk132Packets=12;server130Messages=512;packets=300;bytes=400000;hasEcho=owesAck=false;
            }
            public int Waiting=>(ushort)(sendNext-sendBase);
        }

        public Net16State State{get;private set;}
        public Net16Reason Reason{get;private set;}
        /// <summary>0 is the host. -1 while not in a session.</summary>
        public int MyId{get;private set;}=-1;
        public string Code{get;private set;}="";
        public int Port{get;private set;}
        public readonly Peer[] Peers=new Peer[MaxPeers];
        public bool Dedicated;
        /// <summary>Told to the host alone, so that a player who comes back gets their seat. Keep it across sessions.</summary>
        public uint Identity;
        /// <summary>How long Join calls before it gives up, in seconds.</summary>
        public double Patience=6;
        /// <summary>A dedicated host takes seat 0 and is not one of the players.</summary>
        public int Limit=MaxPlayers;
        int Seats=>Dedicated?Math.Min(MaxPeers,Limit+1):MaxPlayers;
        /// <summary>Everything received and sent over this session, in bytes.</summary>
        public long TotalIn{get;private set;}public long TotalOut{get;private set;}
        public readonly List<Net16Found> Found=new List<Net16Found>();
        // The last part identifies a reliable message even after a resend.
        public int ReliableId {get;private set;}=-1;
        public Action<int,Net16Reader> Message;
        public Action<int> Joined;
        public Action<int,Net16Reason> Left;
        public double Now{get;private set;}

        readonly INet16Link link;
        readonly byte[] inbox=new byte[2048],tokenBytes=new byte[4];
        readonly Net16Writer control=new Net16Writer(128);
        readonly Net16Reader reader=new Net16Reader(),inner=new Net16Reader();
        readonly RandomNumberGenerator random=RandomNumberGenerator.Create();
        uint content,nonce;string myName="Player";
        Net16Address server;double joinStart,joinSent,searchSent;
        struct Source{public uint Ip,Nonce;public ulong Said;public int Tries;public double Since;}
        readonly Source[] wrong=new Source[32];int wrongAll;double wrongSince;
        // What people without a token are answered: separate allowances, so that one kind cannot use up another's.
        struct Allowance{public float Left;public double At;}
        Allowance searches,joins,locked,strays;
        readonly List<uint> banned=new List<uint>(128);
        // A welcome is only an offer until the first token-bearing datagram comes back.
        struct Server130Offer {
            internal Net16Address address;
            internal uint nonce,identity,token;
            internal int seat;
            internal string name;
            internal double until;
        }
        readonly Server130Offer[] server130Offers=new Server130Offer[16];
        // The last joins that were let in: a late copy of one must not seat anybody again.
        readonly uint[] welcomed=new uint[32];int welcomedNext;

        public Net16Session(INet16Link link){this.link=link;for(int i=0;i<MaxPeers;i++)Peers[i]=new Peer{Id=i};Identity=Random32();}

        internal void Name132Host(string name){
            if(State==Net16State.Hosting&&!Dedicated)myName=Peers[0].Name=name;
        }
        public static string CleanName(string name){
            var c=new char[NameLength];int n=0;
            if(name!=null)foreach(char x in name){
                if(n==NameLength)break;
                if(x>='a'&&x<='z'||x>='A'&&x<='Z'||x>='0'&&x<='9'||x=='\''||x=='-'||x==' '&&n>0)c[n++]=x;
            }
            while(n>0&&c[n-1]==' ')n--;
            return n<2?"Player":new string(c,0,n);
        }
        public static bool GoodCode(string code){
            if(code==null||code.Length!=CodeLength)return false;
            foreach(char c in code)if(!(c>='A'&&c<='Z'||c>='0'&&c<='9'))return false;
            return true;
        }
        uint Random32(){random.GetBytes(tokenBytes);return BitConverter.ToUInt32(tokenBytes,0);}
        public string NewCode(){
            var c=new char[CodeLength];
            for(int i=0;i<CodeLength;i++)c[i]=CodeLetters[(int)(Random32()%(uint)CodeLetters.Length)];
            return new string(c);
        }

        public bool Host(int port,string name,uint contentHash,string code,out string error){
            Close();if(!link.Open(port,out error))return false;
            Port=port;content=contentHash;myName=CleanName(name);Code=GoodCode(code)?code:NewCode();
            State=Net16State.Hosting;Reason=Net16Reason.None;MyId=0;banned.Clear();Array.Clear(wrong,0,wrong.Length);wrongAll=0;
            foreach(var p in Peers){p.who=0;p.held=0;}
            Array.Clear(welcomed,0,welcomed.Length);welcomedNext=0;
            Array.Clear(server130Offers,0,server130Offers.Length);
            searches=joins=locked=strays=new Allowance{Left=60,At=Now};
            var me=Peers[0];me.Clear();me.Live=true;me.Name=myName;
            return true;
        }
        public bool Join(Net16Address address,string code,string name,uint contentHash,out string error){
            Close();error=null;
            code=code==null?"":code.Trim().ToUpperInvariant();
            if(!GoodCode(code)){error="The code is six letters or digits";return false;}
            if(!link.Open(0,out error))return false;
            server=address;Code=code;content=contentHash;myName=CleanName(name);do nonce=Random32();while(nonce==0);
            State=Net16State.Joining;Reason=Net16Reason.None;joinStart=-1;joinSent=-1;
            return true;
        }
        public bool Search(int port,uint contentHash,out string error){
            Close();if(!link.Open(0,out error))return false;
            Port=port;content=contentHash;State=Net16State.Searching;Found.Clear();searchSent=-10;
            return true;
        }
        public void Close(){
            if(State==Net16State.Hosting){
                for(int i=1;i<MaxPeers;i++)if(Peers[i].Live)Bye(Peers[i],Net16Reason.HostClosed);
            }else if(State==Net16State.Joined)Bye(Peers[0],Net16Reason.Left);
            foreach(var p in Peers)p.Live=false;
            link.Close();State=Net16State.Off;MyId=-1;
        }
        internal void Server130Expire(int id){
            if(Dedicated&&State==Net16State.Hosting&&id>0&&id<Seats)Lose(Peers[id]);
        }
        public void Kick(int id){
            if(State!=Net16State.Hosting||id<1||id>=Seats||!Peers[id].Live)return;
            uint ip=Peers[id].Address.Ip;
            if(!banned.Contains(ip)){
                if(banned.Count==128)banned.RemoveAt(0);
                banned.Add(ip);
            }
            Bye(Peers[id],Net16Reason.Kicked);Drop(Peers[id],Net16Reason.Kicked);
        }
        /// <summary>A message from this peer made no sense to the game. Too many drop them, but never ban.</summary>
        public void Unreadable(int id){if(id>=0&&id<MaxPeers&&id!=MyId)Blame(Peers[id]);}
        // Only what carried their token counts: anyone can put a player's address on a packet.
        // One is forgotten every two seconds: now and then over an evening is not a broken game.
        void Blame(Peer p){
            if(p==null||!p.Live)return;
            p.Bad=Math.Max(0,p.Bad-(float)(Now-p.badAt)*.5f)+1;p.badAt=Now;
            if(p.Bad>BadLimit){Bye(p,Net16Reason.BadPackets);Drop(p,Net16Reason.BadPackets);}
        }
        public int Count{get{int n=0;foreach(var p in Peers)if(p.Live)n++;return n;}}

        // ---------------------------------------------------------------- sending
        /// <summary>Queues a message for one peer. False when it cannot be taken.</summary>
        public bool Send(int to,byte[] data,int count,bool reliable){
            if(to<0||to>=MaxPeers||!Peers[to].Live||to==MyId||count<=0||count>data.Length)return false;
            var p=Peers[to];
            if(!reliable){
                if(count>Part)return false;
                Pack(p,count+3);p.pack.Byte(0);p.pack.U16(count);p.pack.Bytes(data,0,count);return true;
            }
            if(count>MaxMessage)return false;
            int parts=(count+Part-1)/Part;
            if(p.Waiting+parts>=Queue){Lose(p);return false;}
            for(int i=0;i<parts;i++){
                var o=p.send[p.sendNext%Queue];
                o.Length=Math.Min(Part,count-i*Part);o.More=i<parts-1;o.Acked=false;o.Sent=-10;
                Buffer.BlockCopy(data,i*Part,o.Data,0,o.Length);p.sendNext++;
            }
            return true;
        }
        // Keep voice in its own authenticated, unreliable datagram.
        internal bool Talk132Send(int to,byte[] data,int count){
            if(to<0||to>=MaxPeers||!Peers[to].Live||to==MyId)return false;
            var p=Peers[to];
            Ship(p);
            if(!Send(to,data,count,false))return false;
            Ship(p);
            return true;
        }
        /// <summary>To everybody else this side talks to.</summary>
        public void SendAll(byte[] data,int count,bool reliable,int except=-1){
            for(int i=0;i<MaxPeers;i++)if(i!=except&&i!=MyId&&Peers[i].Live)Send(i,data,count,reliable);
        }
        void Header(Net16Writer w,byte kind,int version=Version){w.Byte('A');w.Byte('1');w.Byte('6');w.Byte(version);w.Byte(kind);}
        void Begin(Peer p){
            var w=p.pack.Reset();Header(w,KData);w.U32(p.Token);w.U16(p.packSeq++);
            // what has arrived: everything before expect, plus a mask of later parts
            w.U16(p.expect);uint mask=0;for(int i=1;i<Window;i++)if(p.receive[(ushort)(p.expect+i)%Window].Here)mask|=1u<<i;w.U32(mask);
            int stamp=(int)((long)(Now*1000)&0xffff);w.U16(stamp);
            w.Bool(p.hasEcho);w.U16(p.echo);w.U16(p.hasEcho?(int)Math.Min(65535,(Now-p.echoAt)*1000):0);p.hasEcho=false;
        }
        void Pack(Peer p,int room){
            if(p.pack.Length>0&&p.pack.Length+room>MaxDatagram)Ship(p);
            if(p.pack.Length==0)Begin(p);
        }
        void Ship(Peer p){
            if(p.pack.Length==0)return;
            link.Send(p.Address,p.pack.Data,p.pack.Length);p.BytesOut+=p.pack.Length;TotalOut+=p.pack.Length;p.Sent=Now;p.pack.Reset();p.owesAck=false;
        }
        /// <summary>Sends what is queued. Call once a frame, after Send.</summary>
        public void Flush(){
            foreach(var p in Peers){
                if(!p.Live||p.Id==MyId)continue;
                int waiting=Math.Min(Window,p.Waiting);double again=Math.Max(Resend,p.Ping*.001*1.5);
                for(int i=0;i<waiting;i++){
                    ushort id=(ushort)(p.sendBase+i);var o=p.send[id%Queue];
                    if(o.Acked||Now-o.Sent<again)continue;
                    Pack(p,o.Length+5);p.pack.Byte(o.More?2:1);p.pack.U16(id);p.pack.U16(o.Length);p.pack.Bytes(o.Data,0,o.Length);o.Sent=Now;
                }
                if(p.pack.Length==0&&(p.owesAck||Now-p.Sent>=KeepAlive))Begin(p);
                Ship(p);
            }
        }
        void Bye(Peer p,Net16Reason why)=>Bye(p.Address,p.Token,why,3);
        void Bye(Net16Address to,uint token,Net16Reason why,int times){
            var w=control.Reset();Header(w,KBye);w.U32(token);w.Byte((int)why);
            for(int i=0;i<times;i++)link.Send(to,w.Data,w.Length);
        }
        // A side that only stood still learns it from this goodbye.
        void Lose(Peer p){if(p.Live){Bye(p,Net16Reason.TimedOut);Drop(p,Net16Reason.TimedOut);}}
        void Drop(Peer p,Net16Reason why){
            if(!p.Live)return;p.Live=false;
            p.held=why==Net16Reason.TimedOut?Now+Held:0;
            if(State==Net16State.Hosting){Left?.Invoke(p.Id,why);}
            else{Fail(why);}
        }
        void Fail(Net16Reason why){
            bool was=State==Net16State.Joined;
            foreach(var p in Peers)p.Live=false;
            link.Close();State=Net16State.Failed;Reason=why;MyId=-1;
            if(was)Left?.Invoke(0,why);
        }

#if AMHERST_TESTS
        // Delay whole datagrams before parsing, including handshakes, ACKs and resends.
        struct Coop29Packet { public double due;public int length;public Net16Address from; }
        Coop29Packet[] coop29Queue;
        byte[] coop29Bytes;
        int coop29Read,coop29Count;
        double Coop29Delay;
        public void Coop29DelayBy(int ms){
            Coop29Delay=Math.Max(0,ms)*.001;
            if(Coop29Delay<=0)return;
            Patience=Math.Max(Patience,6+Coop29Delay*2);
            int capacity=(int)(Math.Min(15,Coop29Delay)*150*MaxPlayers)+512;
            coop29Queue=new Coop29Packet[capacity];coop29Bytes=new byte[capacity*MaxDatagram];
        }
        void Coop29Collect(){
            for(int k=0;k<256&&coop29Count<coop29Queue.Length;k++){
                int n=link.Receive(inbox,out var from);
                if(n<0)break;
                if(n>MaxDatagram)continue;
                int i=(coop29Read+coop29Count++)%coop29Queue.Length;
                coop29Queue[i]=new Coop29Packet{due=Now+Coop29Delay,length=n,from=from};
                Buffer.BlockCopy(inbox,0,coop29Bytes,i*MaxDatagram,n);
            }
        }
        int Coop29Receive(out Net16Address from){
            var q=coop29Queue[coop29Read];from=q.from;
            if(coop29Count==0||q.due>Now)return -1;
            Buffer.BlockCopy(coop29Bytes,coop29Read*MaxDatagram,inbox,0,q.length);
            coop29Read=(coop29Read+1)%coop29Queue.Length;coop29Count--;
            return q.length;
        }
#endif
        // ---------------------------------------------------------------- receiving
        public void Update(double now){
            if(!double.IsFinite(now))return;
            Now=now=Math.Max(Now,now);
            if(State==Net16State.Off||State==Net16State.Failed)return;
#if AMHERST_TESTS
            if(coop29Queue!=null)Coop29Collect();
#endif
            for(int k=0;k<256;k++){
#if AMHERST_TESTS
                Net16Address from;
                int n=coop29Queue==null?link.Receive(inbox,out from):Coop29Receive(out from);
#else
                int n=link.Receive(inbox,out var from);
#endif
                if(n<0)break;
                if(from.Port<=0||from.Ip==0||from.Ip>=0xe0000000u||n>MaxDatagram||n<5||inbox[0]!='A'||inbox[1]!='1'||inbox[2]!='6')continue;
                Handle(from,n);
                if(State==Net16State.Off||State==Net16State.Failed)return;
            }
            if(State==Net16State.Joining){
                if(joinStart<0)joinStart=now;
                if(now-joinStart>Patience){Fail(Net16Reason.NoAnswer);return;}
                if(now-joinSent>.3){
                    joinSent=now;var w=control.Reset();Header(w,KHello);
                    for(int i=0;i<CodeLength;i++)w.Byte(Code[i]);
                    w.U32(content);w.U32(nonce);w.Text(myName,NameLength);w.U32(Identity);
                    link.Send(server,w.Data,w.Length);
                }
            }else if(State==Net16State.Searching){
                if(now-searchSent>1){
                    searchSent=now;var w=control.Reset();Header(w,KFind);w.U32(content);
                    // Leave room for the longest listing without amplifying discovery.
                    while(w.Length<9+NameLength)w.Byte(0);
                    link.Send(Net16Address.Broadcast(Port),w.Data,w.Length);
                    for(int i=Found.Count-1;i>=0;i--)if(now-Found[i].Seen>4)Found.RemoveAt(i);
                }
            }else{
                foreach(var p in Peers)if(p.Live&&p.Id!=MyId&&now-p.Heard>Timeout){
                    Lose(p);if(State==Net16State.Failed||State==Net16State.Off)return;
                }
            }
        }
        Peer From(Net16Address a){foreach(var p in Peers)if(p.Live&&p.Id!=MyId&&p.Address.Equals(a))return p;return null;}

        void Handle(Net16Address from,int n){
            var r=reader.Set(inbox,3,n-3);
            int version=r.Byte(),kind=r.Byte();
            if(kind==KHello){if(State==Net16State.Hosting)Hello(from,r,version);return;}
            if(kind==KFind){
                if(State==Net16State.Hosting&&n>=9+NameLength&&Take(ref searches)){
                    uint theirs=r.U32();if(!r.Ok)return;
                    // With their number on it, a game of another version reads it and lists us as different.
                    var w=control.Reset();Header(w,KHere,version);w.Byte(Dedicated?Math.Max(0,Count-1):Count);w.Bool(theirs==content&&version==Version);w.Text(myName,NameLength);
                    // Older readers stop after the name.
                    w.Byte(Dedicated?Seats-1:Seats);
                    link.Send(from,w.Data,w.Length);
                }
                return;
            }
            // Search answers and refusals keep the same prefix across versions.
            if(kind==KHere){
                if(State!=Net16State.Searching)return;
                int players=r.Byte();bool same=r.Bool()&&version==Version;string name=r.Text(NameLength);
                int capacity=r.Left>0?r.Byte():0;
                if(!r.Ok||r.Left!=0||players>MaxPlayers||capacity>MaxPlayers||capacity!=0&&players>capacity)return;
                var f=new Net16Found{Address=from,Players=players,Capacity126=capacity,Name=CleanName(name),SameContent=same,Seen=Now};
                string count=capacity>0?$"{players} / {capacity}":$"{players} playing";
                f.Listing126=$"{f.Name}   {from.Host}   {count}{(same?"":"   different version")}";
                for(int i=0;i<Found.Count;i++)if(Found[i].Address.Equals(from)){Found[i]=f;return;}
                if(Found.Count<8)Found.Add(f);
                return;
            }
            if(kind==KReject){
                if(State!=Net16State.Joining||!from.Equals(server))return;
                uint mine=r.U32();int why=r.Byte();
                if(r.Ok&&r.Left==0&&mine==nonce&&why<=(int)Net16Reason.NoAnswer)Fail((Net16Reason)why);
                return;
            }
            if(version!=Version)return;
            if(kind==KWelcome){
                if(State!=Net16State.Joining||!from.Equals(server))return;
                uint mine=r.U32();int id=r.Byte();uint token=r.U32();string name=r.Text(NameLength);
                if(!r.Ok||r.Left!=0||mine!=nonce||id<1||id>=MaxPeers)return;
                var host=Peers[0];host.Clear();host.Live=true;host.Address=from;host.Token=token;host.Name=CleanName(name);host.Heard=Now;host.Sent=-10;
                var me=Peers[id];me.Clear();me.Live=true;me.Name=myName;
                MyId=id;State=Net16State.Joined;Joined?.Invoke(0);
                return;
            }
            var p=From(from);
            if(kind==KBye){
                uint token=r.U32();int why=r.Byte();
                if(p!=null&&r.Ok&&r.Left==0&&token==p.Token&&why<=(int)Net16Reason.NoAnswer)
                    Drop(p,State==Net16State.Hosting?Net16Reason.Left:(Net16Reason)why);
                return;
            }
            if(kind!=KData||n<24)return;
            uint sent=r.U32();
            int messages=-1;
            if(p==null||sent!=p.Token){
                if(State!=Net16State.Hosting)return;
                if(!Server130Frames(r,out messages))return;
                p=Server130Confirm(from,sent);
                if(p==null){
                    if(Take(ref strays))Bye(from,sent,Net16Reason.TimedOut,1);
                    return;
                }
            }
            // Rate limit, after the token: forged packets use up nothing.
            float since=(float)Math.Max(0,Now-p.refill);p.refill=Now;
            p.server130Messages=Math.Min(512,p.server130Messages+since*256);
            p.packets=Math.Min(300,p.packets+since*150);p.bytes=Math.Min(400000,p.bytes+since*200000);
            // Only one exact voice frame may use this allowance. Never admit a second action.
            p.talk132Packets=Math.Min(12,p.talk132Packets+since*(State==Net16State.Hosting?26:80));
            int voiceSize=State==Net16State.Hosting?326:328;
            if(n==27+voiceSize&&inbox[24]==0&&(inbox[25]|inbox[26]<<8)==voiceSize&&inbox[27]==54&&inbox[19]<=1){
                if(p.talk132Packets<1)return;
                p.talk132Packets--;
                Data(p,r,n);return;
            }
            if(p.packets<1||p.bytes<n)return;
            p.packets--;p.bytes-=n;
            if(messages<0&&!Server130Frames(r,out messages)){Blame(p);return;}
            if(State==Net16State.Hosting){
                // Packing many tiny actions must not multiply a guest's dispatch budget.
                if(messages>p.server130Messages){Bye(p,Net16Reason.BadPackets);Drop(p,Net16Reason.BadPackets);return;}
                p.server130Messages-=messages;
            }
            Data(p,r,n);
        }
        // Check the entire envelope before accepting an ACK or applying the first action.
        static bool Server130Frames(Net16Reader r,out int count){
            count=0;
            int at=r.At+15;
            if(at>r.End||r.Data[at-5]>1)return false;
            while(at<r.End){
                int kind=r.Data[at++];
                if(kind>2)return false;
                if(kind!=0)at+=2;
                if(at+2>r.End)return false;
                int bytes=r.Data[at]|r.Data[at+1]<<8;
                if(bytes<1||bytes>Part||kind==2&&bytes!=Part)return false;
                at+=2+bytes;count++;
            }
            return at==r.End;
        }
        bool Take(ref Allowance a){
            a.Left=Math.Min(60,a.Left+(float)Math.Max(0,Now-a.At)*30);a.At=Now;
            if(a.Left<1)return false;a.Left--;return true;
        }
        // With their number on it: an older game throws away anything else before it reads why.
        void Refuse(Net16Address to,uint theirNonce,Net16Reason why,int version){
            var w=control.Reset();Header(w,KReject,version);w.U32(theirNonce);w.Byte((int)why);link.Send(to,w.Data,w.Length);
        }
        void Hello(Net16Address from,Net16Reader r,int version){
            int slot=-1,oldest=0;
            for(int i=0;i<wrong.Length;i++){
                if(wrong[i].Ip==from.Ip&&wrong[i].Tries>0){slot=i;break;}
                if(wrong[i].Tries==0||wrong[i].Since<wrong[oldest].Since)oldest=i;
            }
            if(slot>=0&&Now-wrong[slot].Since>60)wrong[slot].Tries=0;
            // An address that has guessed too often uses up nothing that others need.
            bool shut=slot>=0&&wrong[slot].Tries>=5;
            if(!Take(ref shut?ref locked:ref joins))return;
            // The code is compared before anything else is looked at.
            int differ=0;ulong said=0;
            for(int i=0;i<CodeLength;i++){int c=r.Byte();differ|=c^Code[i];said=said<<8|(byte)c;}
            uint theirContent=r.U32(),theirNonce=r.U32();
            if(!r.Ok)return;
            if(shut){Refuse(from,theirNonce,Net16Reason.TooManyTries,version);return;}
            if(differ!=0){
                if(Now-wrongSince>60){wrongSince=Now;wrongAll=0;}
                // A resent datagram (same nonce, same code) is one try.
                if(slot<0||wrong[slot].Nonce!=theirNonce||wrong[slot].Said!=said){
                    wrongAll++;
                    if(slot<0){slot=oldest;wrong[slot]=new Source{Ip=from.Ip,Since=Now};}
                    else if(wrong[slot].Tries==0)wrong[slot].Since=Now;
                    wrong[slot].Tries++;wrong[slot].Nonce=theirNonce;wrong[slot].Said=said;
                }
                // The count over all addresses only changes the answer to a wrong code: it never shuts out the right one.
                Refuse(from,theirNonce,wrongAll>40?Net16Reason.TooManyTries:Net16Reason.WrongCode,version);return;
            }
            if(banned.Contains(from.Ip)){Refuse(from,theirNonce,Net16Reason.Kicked,version);return;}
            if(version!=Version){Refuse(from,theirNonce,Net16Reason.Version,version);return;}
            if(theirContent!=content){Refuse(from,theirNonce,Net16Reason.Content,version);return;}
            string raw=r.Text(NameLength);uint who=r.U32();
            if(!r.Ok||r.Left!=0||raw.Length==0||theirNonce==0)return;
            var existing=From(from);
            if(existing!=null&&existing.Nonce==theirNonce){
                Server130Welcome(from,theirNonce,existing.Id,existing.Token,r.End);return;
            }
            if(Array.IndexOf(welcomed,theirNonce)>=0)return;
            int free=-1,pending=0;
            for(int i=0;i<server130Offers.Length;i++){
                ref var offer=ref server130Offers[i];
                if(offer.until<=Now){free=i;continue;}
                if(offer.address.Equals(from)&&offer.nonce==theirNonce){
                    Server130Welcome(from,theirNonce,offer.seat,offer.token,r.End);return;
                }
                pending|=1<<offer.seat;
            }
            string name=CleanName(raw);
            int seat=0,best=-1;
            for(int i=1;i<Seats;i++){
                var old=Peers[i];
                if(old.Live){
                    if(old.who!=who&&!old.Address.Equals(from))continue;
                    // A reconnect hint never expels an active player.
                    if(Now-old.Heard>Gone)seat=i;
                    else return;
                    break;
                }
                // Prefer different seats for simultaneous callers. A silent offer reserves none.
                int score=((pending>>i&1)==0?4:0)+(old.who==who?2:old.held<=Now?1:0);
                if(score>best){seat=i;best=score;}
            }
            if(seat==0||free<0){Refuse(from,theirNonce,Net16Reason.Full,version);return;}
            uint token=Random32();
            server130Offers[free]=new Server130Offer{address=from,nonce=theirNonce,identity=who,token=token,
                seat=seat,name=name,until=Now+10};
            Server130Welcome(from,theirNonce,seat,token,r.End);
        }
        Peer Server130Confirm(Net16Address from,uint token){
            for(int i=0;i<server130Offers.Length;i++){
                var offer=server130Offers[i];
                if(offer.until<=Now||offer.token!=token||!offer.address.Equals(from))continue;
                server130Offers[i]=default;
                if(banned.Contains(from.Ip)||Array.IndexOf(welcomed,offer.nonce)>=0)return null;
                var p=Peers[offer.seat];
                foreach(var other in Peers)
                    if(other!=p&&other.Live&&other.Id!=0&&(other.who==offer.identity||other.Address.Equals(from)))return null;
                if(p.Live){
                    if(Now-p.Heard<=Gone||p.who!=offer.identity&&!p.Address.Equals(from))return null;
                    Drop(p,Net16Reason.TimedOut);
                }
                foreach(var other in Peers)if(other.who==offer.identity)other.who=0;
                p.Clear();p.Live=true;p.Address=from;p.Name=offer.name;p.Nonce=offer.nonce;p.Token=token;
                p.Heard=p.refill=Now;p.Sent=-10;p.who=offer.identity;p.held=0;
                welcomed[welcomedNext]=p.Nonce;welcomedNext=(welcomedNext+1)%welcomed.Length;
                Joined?.Invoke(p.Id);
                return p.Live?p:null;
            }
            return null;
        }
        void Server130Welcome(Net16Address to,uint theirNonce,int seat,uint token,int size){
            var w=control.Reset();Header(w,KWelcome);w.U32(theirNonce);w.Byte(seat);w.U32(token);
            w.Text(myName,Math.Min(NameLength,size-15));
            link.Send(to,w.Data,w.Length);
        }
        void Data(Peer p,Net16Reader r,int size){
            ushort seq=(ushort)r.U16(),acked=(ushort)r.U16();uint mask=r.U32();
            int stamp=r.U16();bool hasEcho=r.Bool();int echo=r.U16(),held=r.U16();
            if(!r.Ok){Blame(p);return;}
            // Never the same datagram twice.
            if(p.seenAny){
                int ahead=(short)(seq-p.seenSeq);
                if(ahead>0){p.seenMask=ahead>=64?0:p.seenMask<<ahead;p.seenMask|=1;p.seenSeq=seq;}
                else{
                    int back=-ahead;if(back>=64)return;
                    if((p.seenMask>>back&1)!=0)return;
                    p.seenMask|=1ul<<back;
                }
            }else{p.seenAny=true;p.seenSeq=seq;p.seenMask=1;}
            p.Heard=Now;p.BytesIn+=size;TotalIn+=size;p.echo=(ushort)stamp;p.echoAt=Now;p.hasEcho=true;
            if(hasEcho){
                int ms=(((int)((long)(Now*1000)&0xffff)-echo)&0xffff)-held;
                if(ms>=0&&ms<8000)p.Ping=p.Ping<=0?ms:p.Ping+(ms-p.Ping)*.1f;
            }
            // Acks only for what was really sent.
            if((ushort)(acked-p.sendBase)<=(ushort)(p.sendNext-p.sendBase)){
                // A peer cannot retire a message that has not left our queue.
                bool sent=true;
                for(int i=0;i<(ushort)(acked-p.sendBase);i++)
                    if(p.send[(ushort)(p.sendBase+i)%Queue].Sent<0){sent=false;break;}
                if(!sent){Blame(p);return;}
                p.sendBase=acked;
                for(int i=1;i<Window&&i<p.Waiting;i++)if((mask>>i&1)!=0){
                    var entry=p.send[(ushort)(p.sendBase+i)%Queue];
                    if(entry.Sent>=0)entry.Acked=true;
                }
            }
            while(r.Ok&&r.Left>0){
                int kind=r.Byte();
                if(kind==0){
                    int n=r.U16();if(!r.Ok||n<=0||n>r.Left){r.Ok=false;break;}
                    int at=r.At;r.At+=n;
                    ReliableId=-1;
                    Message?.Invoke(p.Id,inner.Set(r.Data,at,n));
                    if(!p.Live||State==Net16State.Off)return;
                }else if(kind==1||kind==2){
                    ushort id=(ushort)r.U16();int n=r.U16();
                    if(!r.Ok||n<=0||n>Part||n>r.Left){r.Ok=false;break;}
                    int ahead=(short)(id-p.expect);
                    p.owesAck=true;
                    if(ahead>=0&&ahead<Window){
                        var slot=p.receive[id%Window];
                        if(!slot.Here){slot.Here=true;slot.Length=n;slot.More=kind==2;Buffer.BlockCopy(r.Data,r.At,slot.Data,0,n);}
                    }
                    r.At+=n;
                }else r.Ok=false;
            }
            if(!r.Ok){Blame(p);return;}
            while(p.Live&&p.receive[p.expect%Window].Here){
                var slot=p.receive[p.expect%Window];slot.Here=false;p.expect++;
                if(p.wholeLength+slot.Length>MaxMessage){Drop(p,Net16Reason.BadPackets);return;}
                Buffer.BlockCopy(slot.Data,0,p.whole,p.wholeLength,slot.Length);p.wholeLength+=slot.Length;
                if(slot.More)continue;
                int length=p.wholeLength;p.wholeLength=0;
                ReliableId=(ushort)(p.expect-1);
                Message?.Invoke(p.Id,inner.Set(p.whole,0,length));
                if(State==Net16State.Off||State==Net16State.Failed)return;
            }
        }
    }
}
