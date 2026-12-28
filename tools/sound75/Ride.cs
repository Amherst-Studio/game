using System;
using System.IO;
using System.Linq;
using Amherst.TownSound;
class Ride75 {
#if AFTER75
    static Cars75 cars75=new Cars75();
    static void Load75(){
        var meta=Json.Map(Json.Read(File.ReadAllText("Assets/StreamingAssets/Sound/cars/cars.json")));
        foreach(var item in Json.List(meta["sounds"])){
            var row=Json.Map(item);
            byte[] b=File.ReadAllBytes("../_builds/sound75/decoded/"+Json.Str(row,"name")+".pcm");
            short[] pcm=new short[b.Length/2];Buffer.BlockCopy(b,0,pcm,0,b.Length);
            cars75.Add75(row,pcm);
        }
    }
#endif
    static void Main(string[] args){
#if AFTER75
        Load75();
        Cost75();
#endif
        foreach(string name in "coupe sedan van muscle rally box pickup bus tractor motorcycle scooter taxi".Split(' '))
            foreach(string view in new[]{"outside","cabin","pass"}) Write75(args[0],name,view);
        Write75(args[0],"coupe","crash");
    }
    static void Write75(string folder,string name,string view){
        var d=Bank.Load23("../_builds/windows-next58/Amherst_Data/StreamingAssets/Sound");
#if AFTER75
        d.Install75(cars75);
#endif
        var w=d.world;
        var master=new Master{Gain=.9f};
        var bus=Enumerable.Range(0,8).Select(i=>new float[64]).ToArray();
        float[] l=new float[64],r=new float[64];
        var kind=EngineKind.For(name);
        bool pass=view=="pass", crash=view=="crash";
        w.Kind=pass?null:kind;w.EngineOn=!pass;w.Ear=pass?Ear.Outside:view=="cabin"?Ear.Car:Ear.CarOpen;
        w.Redline=name switch{"bus" or "tractor"=>2300,"motorcycle"=>9700,"coupe"=>8400,_=>6500};
        int n=48000*(pass||crash?6:25);
        using var file=new BinaryWriter(File.Create($"../_builds/sound75/{folder}/{name}-{view}.wav"));
        file.Write("RIFF"u8);file.Write(n*4+36);file.Write("WAVEfmt "u8);file.Write(16);file.Write(0x20001);file.Write(48000);file.Write(192000);file.Write(0x100004);file.Write("data"u8);file.Write(n*4);
        for(int k=0;k<n;k+=64){
            float t=k/48000f;
            if(k%960==0){
                float u=Math.Clamp((t-4)/12,0,1);
                w.Speed=40*u*Math.Clamp((22-t)/5,0,1);
#if AFTER75
                w.Gear75=t<7?1:t<10?2:t<13?3:4;
                w.Boost75=name=="rally"?1:0;
#endif
                w.Load=t>=4&&t<16?1:0;
                w.Rpm=800+(w.Redline-800)*(t<7?u*4:t<13?.58f+.42f*((t-7)%3)/3:Math.Clamp((21-t)/5,0,1));
                w.SlipRear=t>=18&&t<20?.55f:0;
                if(pass)w.Movers[0]=new World.Mover{Live=true,Kind=kind,X=(t-3)*20,Y=5,Vx=20,Rpm=w.Redline*.55f,Load=.65f};
                if(crash&&k==144000)d.Bump(1);
                d.Update(.02f);
            }
            foreach(var b in bus)Array.Clear(b);
            d.mix.Render(bus,64);master.Render(bus,l,r,64);
            for(int i=0;i<64;i++){file.Write((short)(l[i]*32767));file.Write((short)(r[i]*32767));}
        }
    }

#if AFTER75
    static void Cost75(){
        var d=Bank.Load23("../_builds/windows-next58/Amherst_Data/StreamingAssets/Sound");
        d.Install75(cars75);
        var w=d.world;
        w.Kind=EngineKind.Flat75;w.EngineOn=true;w.Rpm=5100;w.Load=.85f;w.Speed=24;
        for(int j=0;j<8;j++)w.Movers[j]=new World.Mover{Live=true,Kind=EngineKind.All[j],X=j*3,Y=5,Rpm=2100,Load=.3f,Vx=12};
        var bus=Enumerable.Range(0,8).Select(i=>new float[64]).ToArray();
        long sum=0;
        for(int i=0;i<1200;i++){
            d.Update(1024f/48000);
            long t=System.Diagnostics.Stopwatch.GetTimestamp();
            for(int k=0;k<16;k++){
                foreach(var b in bus)Array.Clear(b);
                d.mix.Render(bus,64);
            }
            if(i>=400)sum+=System.Diagnostics.Stopwatch.GetTimestamp()-t;
        }
        Console.WriteLine($"1024 frames mean ms {1000.0*sum/System.Diagnostics.Stopwatch.Frequency/800:F4} slots {d.mix.Active} total PCM {d.bank.Sounds.Concat(cars75.Sounds75.Values).Select(s=>s.Pcm).Distinct().Sum(p=>p.Length*2)}");
    }
#endif
}
