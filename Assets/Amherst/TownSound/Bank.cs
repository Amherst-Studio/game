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
        internal float Rpm75,Gain75;
        internal int Rate75=Dsp.Rate;
        internal Sound[] Variants75;
        internal int Cylinders75,Fires75;
        internal bool Coast75;
        internal Set75 Set75;
        internal int last=-1,last2=-1;
    }

    // Only PCM reaches the mixer. The town and car banks share one set of voice slots.
    public sealed class Bank
    {
        public Sound[] Sounds;readonly Dictionary<string,int> ids=new Dictionary<string,int>();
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
            return new Director(bank,mix,Text23("map.json"),Text23("reverb.json"));
        }
        // bankJson, mixJson: the two texts. file: returns the bytes of bank/<name>.
        public Bank(string bankJson,string mixJson,Func<string,byte[]> file){
            var manifest=Json.Map(Json.Read(bankJson));
            if(Json.Num(manifest,"rate")!=Dsp.Rate)throw new Exception("Expected a 48000 Hz town bank");
            var all=Json.Map(manifest["sounds"]);
            var mix=Json.List(Json.Map(Json.Read(mixJson))["sounds"]);
            var list=new List<Sound>();
            if(all.Count!=Expected23)throw new Exception($"Expected {Expected23} town sounds, found {all.Count}");
            foreach(var pair in all){
                if(pair.Key.StartsWith("engine/",StringComparison.Ordinal)||pair.Key=="car/starter")continue;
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
        internal Cars75 Cars75;
        internal void Install75(Cars75 cars){
            Cars75=cars;
            var all=new List<Sound>(Sounds);
            foreach(var pair in cars.Sounds75){
                var s=pair.Value;
                ids["cars/"+pair.Key]=all.Count;all.Add(s);
            }
            Sounds=all.ToArray();
            void Replace75(string name,params string[] cuts){
                foreach(string cut in cuts)if(cars.Get75(cut)==null)return;
                int id=Id(name);
                var s=Sounds[id];
                if(cuts.Length==1){
                    var sample=cars.Get75(cuts[0]);
                    s.Pcm=sample.Pcm;s.Rate75=sample.Rate75;s.Lufs=sample.Lufs;s.Start=sample.Start;s.Length=sample.Length;
                    return;
                }
                if(name.StartsWith("cars/",StringComparison.Ordinal)){
                    s=Sounds[id]=new Sound{Name=name,Level=s.Level,Order=s.Order,Near=s.Near,Ref=s.Ref,Reach=s.Reach,Most=s.Most,Bus=s.Bus};
                }
                // Share each decoded take with its routing entry. Only the selected take is mixed.
                s.Variants75=new Sound[cuts.Length];s.Start=new int[cuts.Length];s.Length=new int[cuts.Length];
                s.Pcm=Array.Empty<short>();s.Lufs=-24;
                for(int i=0;i<cuts.Length;i++){
                    var v=s.Variants75[i]=cars.Get75(cuts[i]);
                    s.Length[i]=v.Pcm.Length;s.Rate75=v.Rate75;
                }
            }
            foreach(string key in new[]{"pop","clutch","blow","chirp","stones","puddle","thump","curb","creak","glass"})
                Replace75("cars/"+key,key,key+"1",key+"2");
            foreach(string key in new[]{"cough","rise","alarm","wreck","blades","relay","roll","settle","shards","drip","bag","belt","cargo","diff","horn","down"}){
                string k="d83"+key;
                Replace75("cars/"+k+"0",k+"0",k+"1");
            }
            foreach(string key in new[]{"body","crumple","plastic","glass","parts","tree","pole","hydrant","masonry","auto"}){
                string k="d83"+key;
                Replace75("cars/"+k+"00",k+"00",k+"01",k+"10",cars.Get75(k+"11")!=null?k+"11":"d83body01",k+"20");
            }
            Replace75("cars/d83hitA0","d83hitA0","d83hitA1","d83hitB0","d83hitB1","d83hitC0","d83hitC1","d83hitD0","d83hitD1");
            Replace75("car/bump_soft","soft","soft1","soft2","soft3","d83plastic01");
            Replace75("car/bump_mid","mid","mid1","mid2","mid3","d83body10");
            Replace75("car/bump_hard","hard","hard1","hard2","hard3","d83crumple20");
            Replace75("car/scrape_metal","scrape");
            Replace75("car/tick","tick","tick","tick","tick","tick","tick");
            Replace75("horn/small","hornSmall");Replace75("horn/car","hornSedan");
            Replace75("horn/big","hornOld");Replace75("horn/bus","hornTruck");
            Replace75("horn/air","air");Replace75("horn/scooter","hornScooter");
            Replace75("pass/asphalt","fast");Replace75("pass/gravel","gravel");Replace75("pass/wet","wet");
            Replace75("bus/door","open4","close4");Replace75("bus/air","kneel");
            Replace75("bike/freewheel","freewheel");
            Replace75("car/open_car","open1");Replace75("car/shut_car","close1");
            Replace75("car/open_truck","open2");Replace75("car/shut_truck","close2");
            Replace75("car/open_old","open0");Replace75("car/shut_old","close0");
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

namespace Amherst.TownSound
{
    internal sealed class Cars75
    {
        internal readonly Dictionary<string,Sound> Sounds75=new Dictionary<string,Sound>();
        readonly Dictionary<EngineKind,Set75> sets75=new Dictionary<EngineKind,Set75>();
        internal Set75 For75(EngineKind kind)=>sets75.TryGetValue(kind,out var set)?set:null;
        internal Sound Get75(string key)=>Sounds75.TryGetValue(key,out var s)?s:null;
        // Half-band low pass before storing one sample in two. The output clock stays at 48 kHz.
        static short[] Half75(short[] pcm){
            var data=new short[pcm.Length/2];
            for(int i=0;i<data.Length;i++){
                int j=i*2;
                float x=j<7||j+7>=pcm.Length?pcm[j]:.5f*pcm[j]+.3077f*(pcm[j-1]+pcm[j+1])
                    -.0773f*(pcm[j-3]+pcm[j+3])+.0228f*(pcm[j-5]+pcm[j+5])-.0032f*(pcm[j-7]+pcm[j+7]);
                data[i]=(short)Dsp.Clamp(x,-32767,32767);
            }
            return data;
        }
        internal void Add75(Dictionary<string,object> row,short[] pcm){
            string name=Json.Str(row,"name");
            if(pcm.Length<16)throw new FormatException(name);
            pcm=Half75(pcm);
            var s=new Sound{Name="cars/"+name,Pcm=pcm,Rate75=Dsp.Rate/2,Start=new[]{0},Length=new[]{pcm.Length},Loop=(bool)row["loop"],
                Lufs=Json.Num(row,"lufs"),Level=-26,Order=13,Near=1.5f,Ref=2,Reach=80,Most=3,
                Rpm75=Json.Num(row,"rpm"),Gain75=Json.Num(row,"gain"),Cylinders75=(int)Json.Num(row,"cylinders"),
                Fires75=(int)Json.Num(row,"fires"),Coast75=name.Contains("_coast")};
            if(pcm.Length==0||s.Gain75<=0)throw new FormatException(name);
            Sounds75.Add(name,s);
            if(name.StartsWith("d83",StringComparison.Ordinal)){
                s.Bus=1;
                // Close the decoded seam after resampling, including Vorbis edge error.
                if(s.Loop&&pcm.Length>96){
                    for(int i=0;i<48;i++){
                        float fade=Dsp.Smooth(i,0,47);
                        pcm[i]=(short)(pcm[i]*fade);
                        int tail83=pcm.Length-1-i;
                        pcm[tail83]=(short)(pcm[tail83]*fade);
                    }
                }
                string tag=name.Substring(3,name.Length-4);
                if(tag is "near" or "mid" or "far" or "turn" or "turbine" or "tail" or "wash" or "hitA" or "hitB" or "hitC" or "hitD"
                    or "pane" or "relay" or "radio" or "fall" or "gust" or "flame" or "wreck" or "rise" or "alarm" or "blades" or "cough" or "steam"){
                    s.Ref=32;s.Near=21;s.Reach=650;s.Order=27;s.Bus=0;
                }
            }
            if(name=="wail"||name=="yelp"||name.StartsWith("d83firetruck",StringComparison.Ordinal)||
                name.StartsWith("d83medic",StringComparison.Ordinal)||name.StartsWith("d83horn",StringComparison.Ordinal)||name.StartsWith("d83down",StringComparison.Ordinal)){
                s.Ref=17;s.Near=11;s.Reach=275;s.Order=32;s.Level=-23;
            }
            if(name=="near"||name=="far"){s.Reach=400;s.Ref=5;s.Order=30;}
            if(name=="chirp"||name=="puddle"||name=="stones"||name=="thump"||name=="curb")s.Bus=1;
            if(s.Cylinders75==0)return;
            foreach(var k in EngineKind.All){
                if(!name.StartsWith(k.Name+"_",StringComparison.Ordinal))continue;
                if(k.Fire.Length!=s.Cylinders75||s.Fires75<1)throw new FormatException(name);
                if(!sets75.TryGetValue(k,out var set)){
                    sets75.Add(k,set=new Set75());
                    Sounds75.Add(k.Name,new Sound{Name="cars/"+k.Name,Set75=set,Loop=true,Start=new[]{0},Length=new[]{1},
                        Pcm=new short[1],Lufs=0,Level=-22,Ref=3,Near=2.5f,Reach=210,Order=10});
                }
                set.Add75(s);
            }
        }
    }
}
