using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst
{
    // The friends in the phone, read once at the start:
    //   StreamingAssets/Amherst/friends.json         what ships: one neutral entry
    //   StreamingAssets/Amherst/friends.local.json   the owner's own, kept out of git; an entry with
    //                                                the same id replaces the shipped one, others are added
    // A mistake in a file is reported with its line and only that file is left out; the phone goes on.
    // Test runs leave the local file alone, so no name from it reaches a log or a picture.
    // Names are never logged.
    public static class Friends14
    {
        [Serializable] public sealed class Awake14 {public float from=6,to=5;}
        [Serializable] public sealed class Drives14 {
            public string car="highlander";     // which entry of the car table (Phone14Body.cs)
            public string color="#5A1420";      // paint
            public string looks="maroon SUV";   // how it is called in a message, {car}
            public int driver=-1;               // figure at the wheel: 0, 1, 2, or -1 for any but the player's
        }
        [Serializable] public sealed class Writes14 {public bool lowercase;public string ending="";}
        // What a friend says, by occasion. {place}, {street} and {car} are filled in.
        // An occasion that is left out uses the neutral lines.
        [Serializable] public sealed class Lines14 {
            public string[] greeting,greetingLate,greetingRain,asleep,inCar,busy;
            public string[] whereTo,onTheWay,cruise,noRoad,meetAt,blocked,stuck,crash;
            public string[] outside,stillHere,gaveUp,cancelled;
            public string[] hopIn,passing,rain,night,morning,quiet,change,letOut,skip;
            public string[] arrived,goodbye,gas,chat;
        }
        [Serializable] public sealed class Friend14 {
            public string id="",nickname="",color="#7B2230",picture="";
            public bool rides=true;
            public Awake14 awake=new Awake14();
            public string[] found;
            public Drives14 drives=new Drives14();
            public Writes14 writes=new Writes14();
            public Lines14 lines=new Lines14();
            public string[] answers;
            [NonSerialized] public Color tint,paint;
            [NonSerialized] public string initials;
            public bool Awake(float hour){
                float from=Mathf.Repeat(awake.from,24),to=Mathf.Repeat(awake.to,24);
                hour=Mathf.Repeat(hour,24);
                if(Mathf.Abs(from-to)<.01f)return true;
                return from<to?hour>=from&&hour<to:hour>=from||hour<to;
            }
        }
        [Serializable] sealed class Book14 {public Friend14[] friends;}

        public const int Most=8;   // paints kept free in the fleet
        static List<Friend14> loaded;
        public static string trouble;
        public static bool Loaded=>loaded!=null;
        public static List<Friend14> All{get{
            loaded??=Read(Path.Combine(Application.streamingAssetsPath,"Amherst"),!Valley.Has("-amherstTest"),out trouble);
            return loaded;
        }}
        // The paint of friend number k, asked for while the fleet mixes its colours.
        public static Color32 Paint(int k){
            var all=All;
            return k<all.Count?(Color32)all[k].paint:new Color32(90,20,32,255);
        }

        public static List<Friend14> Read(string folder,bool local,out string trouble){
            trouble=null;
            var list=new List<Friend14>();
            for(int pass=0;pass<(local?2:1);pass++){
                string name=pass==0?"friends.json":"friends.local.json",path=Path.Combine(folder,name);
                try{
                    if(!File.Exists(path)){if(pass==0)trouble=name+" is missing";continue;}
                    var some=Parse(File.ReadAllText(path),out string fault);
                    if(some==null){trouble=trouble==null?name+", "+fault:trouble+"; "+name+", "+fault;continue;}
                    foreach(var f in some){
                        int at=list.FindIndex(o=>string.Equals(o.id,f.id,StringComparison.OrdinalIgnoreCase));
                        if(at>=0){Fill(f.lines,list[at].lines);list[at]=f;}
                        else if(list.Count<Most)list.Add(f);
                    }
                }catch(Exception e){trouble=name+", "+e.Message;}
            }
            if(list.Count==0)list.Add(Finish(new Friend14{id="highlander",nickname="Highlander"}));
            foreach(var f in list){Fill(f.lines,list[0].lines);Fill(f.lines,Plain);}
            return list;
        }
        public static List<Friend14> Parse(string text,out string fault){
            fault=Check(text);
            if(fault!=null)return null;
            Book14 book;
            try{book=JsonUtility.FromJson<Book14>(text);}
            catch(Exception e){fault=e.Message;return null;}
            if(book?.friends==null||book.friends.Length==0){fault="there is no \"friends\" list with a friend in it";return null;}
            var list=new List<Friend14>();
            for(int i=0;i<book.friends.Length;i++){
                var f=book.friends[i];string who="friend number "+(i+1);
                if(f==null||string.IsNullOrWhiteSpace(f.nickname)){fault=who+" has no \"nickname\"";return null;}
                if(string.IsNullOrWhiteSpace(f.id))f.id=f.nickname;
                if(!ColorUtility.TryParseHtmlString(f.color,out _)){fault=who+": \"color\" must look like \"#7B2230\"";return null;}
                f.drives??=new Drives14();
                if(!ColorUtility.TryParseHtmlString(f.drives.color,out _)){fault=who+": the color of the car must look like \"#5A1420\"";return null;}
                if(Body14.Named(f.drives.car)==null){fault=who+": the car \""+f.drives.car+"\" is not known; there are "+Body14.Names;return null;}
                list.Add(Finish(f));
            }
            return list;
        }
        static Friend14 Finish(Friend14 f){
            f.awake??=new Awake14();f.drives??=new Drives14();f.writes??=new Writes14();f.lines??=new Lines14();
            f.answers??=new string[0];f.found??=new string[0];
            ColorUtility.TryParseHtmlString(f.color,out f.tint);
            ColorUtility.TryParseHtmlString(f.drives.color,out f.paint);
            f.nickname=f.nickname.Trim();
            var words=f.nickname.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            f.initials=(words.Length>1?""+words[0][0]+words[words.Length-1][0]:words[0].Substring(0,1)).ToUpperInvariant();
            return f;
        }
        static void Fill(Lines14 to,Lines14 from){
            if(to==from)return;
            foreach(var field in typeof(Lines14).GetFields()){
                var have=(string[])field.GetValue(to);
                if(have==null||have.Length==0)field.SetValue(to,field.GetValue(from));
            }
        }
        // Only for a phone whose files are both broken.
        static readonly Lines14 Plain=new Lines14{
            greeting=new[]{"Hey."},greetingLate=new[]{"Hey."},greetingRain=new[]{"Hey."},asleep=new[]{"No answer."},
            inCar=new[]{"You already have a car. Park it and call again."},busy=new[]{"Already on it."},whereTo=new[]{"Sure. Where to?"},
            onTheWay=new[]{"On my way."},cruise=new[]{"Okay, just driving. On my way."},noRoad=new[]{"There is no road near you."},
            meetAt=new[]{"Meet me at {street}. It's on your map."},blocked=new[]{"Stuck at {street}. Can you walk over?"},
            stuck=new[]{"I can't get through to you. Call me again later."},crash=new[]{"Got hit. The ride is off, sorry."},outside=new[]{"I'm outside."},stillHere=new[]{"Still here."},
            gaveUp=new[]{"Heading off. Call me again."},cancelled=new[]{"No problem."},hopIn=new[]{"Hop in."},passing=new[]{"That's {place}."},
            rain=new[]{"Slow in this rain."},night=new[]{"Quiet night."},morning=new[]{"Early."},quiet=new[]{"Say if you want to go somewhere else."},
            change=new[]{"Okay, change of plan."},letOut=new[]{"Okay, next good spot."},skip=new[]{"Almost there."},arrived=new[]{"Here we are."},
            goodbye=new[]{"See you."},gas=new[]{"Gas money? I'm kidding."},chat=new[]{"All good here."}};

        // Unity's reader says that something is wrong but not where. This walks the text once and
        // names the line of the first mistake; null when the text is well formed.
        public static string Check(string text){
            if(string.IsNullOrWhiteSpace(text))return "the file is empty";
            int i=0,line=1;
            string At(string what)=>"line "+line+": "+what;
            void Space(){while(i<text.Length&&(char.IsWhiteSpace(text[i])||text[i]=='\uFEFF')){if(text[i]=='\n')line++;i++;}}
            string Quoted(){
                i++;
                while(i<text.Length&&text[i]!='"'){
                    if(text[i]=='\n')return At("a closing \" is missing");
                    if(text[i]=='\\')i++;
                    i++;
                }
                if(i>=text.Length)return At("a closing \" is missing");
                i++;return null;
            }
            string Value(int depth){
                Space();
                if(depth>24)return At("too many brackets inside each other");
                if(i>=text.Length)return At("the file ends too early");
                char c=text[i];
                if(c=='"')return Quoted();
                if(c=='{'||c=='['){
                    char close=c=='{'?'}':']';
                    int opened=line;i++;Space();
                    if(i<text.Length&&text[i]==close){i++;return null;}
                    while(true){
                        Space();
                        if(i>=text.Length)return "line "+opened+": the "+c+" here is never closed with "+close;
                        if(text[i]==close)return At("one comma too many before "+close);
                        if(c=='{'){
                            if(text[i]!='"')return At("a name in \" \" was expected");
                            var bad=Quoted();if(bad!=null)return bad;
                            Space();
                            if(i>=text.Length||text[i]!=':')return At("a : is missing after the name");
                            i++;
                        }
                        var inner=Value(depth+1);if(inner!=null)return inner;
                        int ended=line;Space();
                        if(i>=text.Length)return "line "+opened+": the "+c+" here is never closed with "+close;
                        if(text[i]==','){i++;continue;}
                        if(text[i]==close){i++;return null;}
                        line=ended;
                        return At("a comma or "+close+" is missing at the end");
                    }
                }
                int start=i;
                while(i<text.Length&&(char.IsLetterOrDigit(text[i])||"+-.".IndexOf(text[i])>=0))i++;
                var word=text.Substring(start,i-start);
                if(word=="true"||word=="false"||word=="null")return null;
                if(double.TryParse(word,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out _))return null;
                return At(word.Length==0?"\""+text[i]+"\" does not belong here":"\""+word+"\" needs \" \" around it");
            }
            var wrong=Value(0);
            if(wrong!=null)return wrong;
            Space();
            return i<text.Length?At("there is something after the end"):null;
        }
    }
}
