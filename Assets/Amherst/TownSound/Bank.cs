using System;
using System.Collections.Generic;

namespace Amherst.TownSound
{
    public sealed class Sound
    {
        public string Name;public short[] Pcm;public int[] Start,Length;public bool Loop;
        public float Lufs;          // loudness of the file itself, see src/build.py
        public float Level,Ref=1;   // wanted loudness at Ref metres
        public float Near=1,Reach=60,Order;public int Bus,Most=4;
        internal int last=-1,last2=-1;
    }

    // All sounds as 16-bit samples in memory (about 50 MB). The files are plain WAV, so no import setting can touch them.
    public sealed class Bank
    {
        public readonly Sound[] Sounds;readonly Dictionary<string,int> ids=new Dictionary<string,int>();
        public const int Expected23=166;
        // Waiting for the owner. No clip IDs have been confirmed.
        public static readonly string[] WaitingForOwner23=Array.Empty<string>();

        public static Director Load23(string folder){
            string Text23(string file)=>System.IO.File.ReadAllText(System.IO.Path.Combine(folder,file));
            string mix=Text23("mix.json");
            var files=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            byte[] Read23(string name){
                if(!files.Add(name))throw new Exception("Duplicate town WAV "+name);
                return System.IO.File.ReadAllBytes(System.IO.Path.Combine(folder,"bank",name));
            }
            var bank=new Bank(Text23("bank/bank.json"),mix,Read23);
            if(bank.Sounds.Length!=Expected23)throw new Exception($"Expected {Expected23} town sounds, found {bank.Sounds.Length}");
            return new Director(bank,mix,Text23("map.json"),Text23("reverb.json"));
        }
        // bankJson, mixJson: the two texts. file: returns the bytes of bank/<name>.
        public Bank(string bankJson,string mixJson,Func<string,byte[]> file){
            var manifest=Json.Map(Json.Read(bankJson));
            if(Json.Num(manifest,"rate")!=Dsp.Rate)throw new Exception("Expected a 48000 Hz town bank");
            var all=Json.Map(manifest["sounds"]);
            var mix=Json.List(Json.Map(Json.Read(mixJson))["sounds"]);
            var list=new List<Sound>();
            foreach(var pair in all){
                var m=Json.Map(pair.Value);var at=Json.Nums(m,"at");
                var s=new Sound{Name=pair.Key,Loop=(bool)m["loop"],Lufs=Json.Num(m,"lufs"),Start=new int[at.Length/2],Length=new int[at.Length/2]};
                for(int i=0;i<s.Start.Length;i++){s.Start[i]=(int)at[2*i];s.Length[i]=(int)at[2*i+1];}
                string name23=(string)m["file"];
                try{
                    s.Pcm=Wav(file(name23));
                    if(at.Length==0||at.Length%2!=0)throw new Exception("Invalid variant table");
                    for(int i=0;i<s.Start.Length;i++)
                        if(s.Start[i]<0||s.Length[i]<=0||s.Start[i]>s.Pcm.Length-s.Length[i])throw new Exception("Variant outside WAV");
                }catch(Exception e){throw new Exception(name23+": "+e.Message,e);}
                // The last rule that fits wins: "step/*" first, then "step/gravel/*".
                bool found=false;
                foreach(var o in mix){
                    var r=Json.Map(o);string name=Json.Str(r,"name");
                    if(name!=s.Name&&!(name.EndsWith("*",StringComparison.Ordinal)&&s.Name.StartsWith(name.Substring(0,name.Length-1),StringComparison.Ordinal)))continue;
                    found=true;
                    s.Level=Json.Num(r,"lufs",s.Level);s.Ref=Json.Num(r,"at",s.Ref);s.Near=Json.Num(r,"near",s.Near);s.Reach=Json.Num(r,"reach",s.Reach);
                    s.Order=Json.Num(r,"priority",s.Order);s.Most=(int)Json.Num(r,"most",s.Most);s.Bus=(int)Json.Num(r,"bus",s.Bus);
                }
                if(!found)throw new Exception("mix.json has no level for "+s.Name);
                ids[s.Name]=list.Count;list.Add(s);
            }
            Sounds=list.ToArray();
        }
        public int Id(string name)=>ids.TryGetValue(name,out int i)?i:throw new Exception("no sound "+name);
        public int Find(string name)=>ids.TryGetValue(name,out int i)?i:-1;
        // A variant that was not one of the last two.
        public int Draw(int id,ref Rng r){
            var s=Sounds[id];int n=s.Start.Length;
            if(n==1)return 0;
            int v;
            do v=(int)(r.Unit()*n)%n;while(v==s.last||n>3&&v==s.last2);
            s.last2=s.last;s.last=v;return v;
        }
        public static short[] Wav(byte[] b){
            int channels=b[22],bits=b[34],rate=BitConverter.ToInt32(b,24),at=12;
            if(channels!=1||bits!=16||rate!=Dsp.Rate)throw new Exception("not a 48 kHz 16 bit mono file");
            while(at<=b.Length-8){
                int size=BitConverter.ToInt32(b,at+4);
                if(size<0||size>b.Length-at-8)break;
                if(b[at]=='d'&&b[at+1]=='a'&&b[at+2]=='t'&&b[at+3]=='a'){
                    var x=new short[size/2];Buffer.BlockCopy(b,at+8,x,0,x.Length*2);return x;
                }
                at+=8+size+(size&1);
            }
            throw new Exception("Missing or truncated WAV data");
        }
    }
}
