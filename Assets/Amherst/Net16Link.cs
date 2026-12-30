// What carries datagrams. UDP here; a relay can implement the same four calls later. No game types.
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
namespace Amherst.Net16 {
    public readonly struct Net16Address:IEquatable<Net16Address> {
        public readonly uint Ip;public readonly int Port;   // Ip: a.b.c.d as 0xAABBCCDD
        public Net16Address(uint ip,int port){Ip=ip;Port=port;}
        public bool Equals(Net16Address o)=>Ip==o.Ip&&Port==o.Port;
        public override bool Equals(object o)=>o is Net16Address a&&Equals(a);
        public override int GetHashCode()=>unchecked((int)Ip*397^Port);
        public string Host=>(Ip>>24)+"."+(Ip>>16&255)+"."+(Ip>>8&255)+"."+(Ip&255);
        public override string ToString()=>Host+":"+Port;
        public static Net16Address Broadcast(int port)=>new Net16Address(0xffffffffu,port);
        public static Net16Address From(IPAddress ip,int port){
            Span<byte> b=stackalloc byte[4];
            if(!ip.TryWriteBytes(b,out int count)||count!=4)return default;
            return new Net16Address((uint)(b[0]<<24|b[1]<<16|b[2]<<8|b[3]),port);
        }
        /// <summary>"a.b.c.d", "a.b.c.d:port" or a host name. IPv4 only.</summary>
        public static Task<Net16Address> Resolve126(string text,int fallbackPort){
            if(string.IsNullOrWhiteSpace(text))return null;
            text=text.Trim();int port=fallbackPort,colon=text.LastIndexOf(':');
            if(colon>=0){if(!int.TryParse(text.Substring(colon+1),out port))return null;text=text.Substring(0,colon);}
            if(port<1||port>65535||text.Length==0)return null;
            if(IPAddress.TryParse(text,out var ip))
                return ip.AddressFamily==AddressFamily.InterNetwork?Task.FromResult(From(ip,port)):null;
            // The system resolver can block even before returning an async operation.
            return Task.Run(()=>{
                try{
                    foreach(var a in Dns.GetHostAddresses(text))
                        if(a.AddressFamily==AddressFamily.InterNetwork)return From(a,port);
                }catch(Exception){}
                return default(Net16Address);
            });
        }
    }
    public interface INet16Link {
        bool Open(int port,out string error);
        /// <summary>Bytes received, or -1 when nothing is waiting.</summary>
        int Receive(byte[] into,out Net16Address from);
        void Send(Net16Address to,byte[] data,int count);
        void Close();
    }
    public sealed class Net16Udp:INet16Link {
        Socket socket;EndPoint any;
        /// <summary>The one local address to listen on, as in Net16Address.Ip. 0: every address.</summary>
        public uint Bind;
        readonly Dictionary<Net16Address,IPEndPoint> ends=new Dictionary<Net16Address,IPEndPoint>();
        Net16Address lastFrom;EndPoint lastEnd;
        public bool Open(int port,out string error){
            error=null;Close();
            try{
                socket=new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp){Blocking=false,EnableBroadcast=true,ReceiveBufferSize=1<<18,SendBufferSize=1<<18};
                socket.Bind(new IPEndPoint(Bind==0?IPAddress.Any:new IPAddress(new[]{(byte)(Bind>>24),(byte)(Bind>>16),(byte)(Bind>>8),(byte)Bind}),port));
                // Windows reports a closed port on the far side as an error on the next receive.
                try{if(Environment.OSVersion.Platform==PlatformID.Win32NT)socket.IOControl(unchecked((int)0x9800000C),new byte[]{0,0,0,0},null);}catch(Exception){}
                any=new IPEndPoint(IPAddress.Any,0);return true;
            }catch(Exception e){error=e.Message;Close();return false;}
        }
        public int Receive(byte[] into,out Net16Address from){
            from=default;if(socket==null)return -1;
            try{
                // Not Available: on Linux that is the size of the next datagram, so an empty one would never be taken out.
                if(!socket.Poll(0,SelectMode.SelectRead))return -1;
                EndPoint end=any;int n=socket.ReceiveFrom(into,0,into.Length,SocketFlags.None,ref end);
                var ip=(IPEndPoint)end;
                if(lastEnd!=null&&lastEnd.Equals(ip))from=lastFrom;else{from=Net16Address.From(ip.Address,ip.Port);lastFrom=from;lastEnd=ip;}
                return n;
            }catch(SocketException){return 0;}catch(ObjectDisposedException){return -1;}
        }
        public void Send(Net16Address to,byte[] data,int count){
            if(socket==null)return;
            if(!ends.TryGetValue(to,out var end)){
                if(ends.Count>64)ends.Clear();
                ends[to]=end=new IPEndPoint(new IPAddress(new[]{(byte)(to.Ip>>24),(byte)(to.Ip>>16),(byte)(to.Ip>>8),(byte)to.Ip}),to.Port);
            }
            try{socket.SendTo(data,0,count,SocketFlags.None,end);}catch(SocketException){}catch(ObjectDisposedException){}
        }
        public void Close(){if(socket!=null){try{socket.Close();}catch(Exception){}socket=null;}ends.Clear();lastEnd=null;}
        /// <summary>This computer's address on the local network, for showing to the host.</summary>
        public static string LocalAddress(){
            try{
                // Connecting a datagram socket sends nothing; it only picks the outgoing interface.
                using(var s=new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp)){
                    s.Connect("192.168.255.255",9);return ((IPEndPoint)s.LocalEndPoint).Address.ToString();
                }
            }catch(Exception){}
            try{foreach(var a in Dns.GetHostAddresses(Dns.GetHostName()))if(a.AddressFamily==AddressFamily.InterNetwork&&!IPAddress.IsLoopback(a))return a.ToString();}catch(Exception){}
            return "127.0.0.1";
        }
    }
}
