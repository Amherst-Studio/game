#if TALK132_WIRE
// Runs without Unity. From Assets/Amherst, with the .NET SDK that comes with the Editor or any other:
//   csc -langversion:9 -define:TALK132_WIRE,TALK132_ALONE -r:<.NET reference assemblies> -out:talk.dll
//       Net16.cs Net16Link.cs Net16Wire.cs Talk132Board.cs Talk132Codec.cs Talk132WireTest.cs
//   dotnet talk.dll     (needs a talk.runtimeconfig.json for the same .NET version)
using System;
using Amherst.Net16;

namespace Amherst
{
    internal static class Talk132WireTest
    {
        static void Check(bool ok,string what){
            if(!ok)throw new Exception("Talk132 "+what);
        }

#if TALK132_ALONE
        // Two ends in memory instead of a network.
        sealed class Pipe:INet16Link
        {
            static readonly Pipe[] ends=new Pipe[2];
            readonly Net16Address address;
            readonly System.Collections.Generic.Queue<(Net16Address from,byte[] data)> packets=
                new System.Collections.Generic.Queue<(Net16Address,byte[])>();
            internal Pipe(int i){address=new Net16Address((uint)i+1,47616);ends[i]=this;}
            public bool Open(int port,out string error){error=null;return true;}
            public void Close()=>packets.Clear();
            public void Send(Net16Address to,byte[] data,int count)=>
                ends[to.Ip-1].packets.Enqueue((address,data.AsSpan(0,count).ToArray()));
            public int Receive(byte[] into,out Net16Address from){
                if(!packets.TryDequeue(out var item)){from=default;return -1;}
                from=item.from;item.data.CopyTo(into,0);return item.data.Length;
            }
        }
        static void Main(){
            Run();
            var host=new Net16Session(new Pipe(0));
            var guest=new Net16Session(new Pipe(1));
            Check(host.Host(47616,"Host",29,"ABC234",out _),"host");
            Check(guest.Join(new Net16Address(1,47616),"ABC234","Guest",29,out _),"join");
            for(int i=0;i<40;i++){
                host.Update(i*.05);guest.Update(i*.05);
                host.Flush();guest.Flush();
            }
            Check(host.Peers[1].Live,"connected");
            int voices=0,game=0;
            host.Message=(seat,r)=>{
                Check(seat==1,"authenticated seat");
                if(r.Byte()==54){
                    Check(host.ReliableId<0&&r.Left==326,"unreliable voice");
                    voices++;
                }else game++;
            };
            var voice=new byte[327];voice[0]=54;
            host.Peers[1].packets=1;
            for(int i=0;i<30;i++)guest.Talk132Send(0,voice,voice.Length);
            guest.Send(0,new byte[]{5},1,false);guest.Flush();
            host.Update(39*.05);
            Check(voices==12&&game==1,"voice burst cap and separate gameplay budget");
            Console.WriteLine("TALK132 PASS   Net16 authenticated voice and separate budget");
        }
#else
        [System.Runtime.CompilerServices.ModuleInitializer]
#endif
        internal static void Run(){
            var pcm=new float[640];var decoded=new float[640];
            var bytes=new byte[Talk132Codec.Bytes];
            for(int i=0;i<pcm.Length;i++)pcm[i]=(float)(.35*Math.Sin(i*.13)+.15*Math.Sin(i*.3));
            Talk132Codec.Encode(pcm,bytes,0);
            Check(bytes.Length==323&&Talk132Codec.Valid(bytes,0,323),"length");
            for(int i=0;i<323;i++)Check(!Talk132Codec.Valid(bytes,0,i),"truncation");
            Check(!Talk132Codec.Valid(bytes,0,324),"trailing data");
            Talk132Codec.Decode(bytes,decoded);
            double sum=0,error=0;
            for(int i=0;i<640;i++){
                double delta=pcm[i]-decoded[i];
                sum+=pcm[i]*pcm[i];error+=delta*delta;
            }
            double quality=10*Math.Log10(sum/error);
            Check(quality>28,"signal to noise");
            var stream=new Talk132Stream();
            var output=new float[320];
            stream.Push(65534,bytes,0,1);stream.Push(0,bytes,0,1.08);
            for(int i=0;i<3;i++){stream.Read(output);Check(stream.Level==0,"startup delay");}
            stream.Read(output);Check(stream.Level>.1f,"first packet");
            stream.Read(output);stream.Read(output);stream.Read(output);
            Check(stream.Concealed==1,"conceal loss at wrap");
            stream.Read(output);Check(stream.Level>.1f,"independent recovery");
            for(int i=0;i<10;i++)stream.Read(output);
            Check(stream.Level==0,"fade to silence");
            stream.Phone=true;
            stream.Push(5,bytes,0,2);stream.Push(4,bytes,0,2.01);
            Check(stream.BufferMs>60&&stream.BufferMs<=120,"adaptive delay");
            for(int i=0;i<7;i++)stream.Read(output);
            Check(stream.Level>0,"filtered reordered voice");
            stream=new Talk132Stream();
            bytes[2]=89;
            Check(!Talk132Codec.Valid(bytes,0,323),"invalid step");
            Array.Clear(pcm);
            Talk132Codec.Encode(pcm,bytes,0);Talk132Codec.Decode(bytes,decoded);
            Check(Array.TrueForAll(decoded,v=>v==0),"silence");
            long alloc=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<1000;i++){
                Talk132Codec.Encode(pcm,bytes,0);
                stream.Push(i,bytes,0,2+.04*i);
                stream.Read(output);stream.Read(output);
            }
            long used=GC.GetAllocatedBytesForCurrentThread()-alloc;
            Check(used==0,"codec and stream allocation");
            var calls=new Talk132Calls();
            var lines=calls.lines;
            void Join(int a,int b){
                Check(calls.Apply(a,Talk132Op.Video,b,0,0),"dial");
                Check(!calls.Apply(b,Talk132Op.Accept,-1,lines[b].serial-1,1),"old ticket");
                Check(calls.Apply(b,Talk132Op.Accept,-1,lines[b].serial,1),"accept");
            }
            Join(1,2);Join(3,4);Join(2,4);
            for(int i=1;i<5;i++)Check(lines[i].group==30&&lines[i].circle!=0&&lines[i].circle==lines[1].circle,"merge four");
            byte four=lines[1].circle;
            calls.Leave(3);Check(lines[3].circle==0&&lines[1].circle!=four&&lines[1].circle==lines[4].circle,"a new circle when one leaves");
            Check(lines[4].group==22&&lines[3].group==0&&!lines[3].camera,"depart");
            calls.Apply(3,Talk132Op.Dial,2,0,2);
            calls.Apply(1,Talk132Op.Dial,3,0,2);
            Check(lines[1].result==Talk132Result.Busy,"busy");
            Check(!calls.Expire(26.99)&&calls.Expire(27)&&lines[3].result==Talk132Result.Timeout,"timeout");
            calls.Apply(3,Talk132Op.Dial,1,0,30);
            calls.Apply(1,Talk132Op.Decline,-1,lines[1].serial,31);
            Check(lines[3].result==Talk132Result.Declined&&lines[1].group==22,"decline preserves group");
            Console.WriteLine($"TALK132 PASS   {quality:F1} dB   323 bytes / 40 ms   heap {used}   loss, wrap, four seats, merge and timeout");
        }
    }
}
#endif
