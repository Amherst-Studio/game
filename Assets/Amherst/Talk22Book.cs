using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Amherst.Activities;

namespace Amherst
{
    internal enum TalkKind22 { bark, phone, pair, react, greet, insult }

    // These names are the vocabulary in TALK22.md. Parse once, compare masks in play.
    [Flags]
    internal enum TalkWord22 : ulong
    {
        any=0,
        downtown=1UL<<0, campus=1UL<<1, dorms=1UL<<2, common=1UL<<3, farm=1UL<<4,
        suburb=1UL<<5, pond=1UL<<6, woods=1UL<<7, mall=1UL<<8, busstop=1UL<<9,
        morning=1UL<<10, day=1UL<<11, evening=1UL<<12, night=1UL<<13,
        rain=1UL<<14, fog=1UL<<15, cold=1UL<<16, clear=1UL<<17, weekend=1UL<<18, gameday=1UL<<19,
        onfoot=1UL<<20, incar=1UL<<21, fastcar=1UL<<22, wreckcar=1UL<<23, motorcycle=1UL<<24,
        barefoot=1UL<<25, wet=1UL<<26, muddy=1UL<<27, armed=1UL<<28,
        wanted1=1UL<<29, wanted2=1UL<<30, wanted3=1UL<<31, wanted4=1UL<<32, wanted5=1UL<<33,
        rich=1UL<<34, broke=1UL<<35, candido=1UL<<36,
        bumped=1UL<<37, nearmiss=1UL<<38, crash=1UL<<39, punched=1UL<<40, shot=1UL<<41,
        stolecar=1UL<<42, ranover=1UL<<43, racewin=1UL<<44, stunt=1UL<<45, fell=1UL<<46,
        swam=1UL<<47, staring=1UL<<48, following=1UL<<49, blocking=1UL<<50, honked=1UL<<51,
        student=1UL<<52, professor=1UL<<53, farmer=1UL<<54, elder=1UL<<55, worker=1UL<<56,
        jogger=1UL<<57, tourist=1UL<<58, driver=1UL<<59, cop=1UL<<60, shopkeeper=1UL<<61
    }

    internal sealed class TalkBook22
    {
        internal const TalkWord22 Deeds = (TalkWord22)((1UL<<52)-(1UL<<37));
        internal const TalkWord22 Attention = TalkWord22.staring | TalkWord22.following | TalkWord22.blocking;
        internal const int Kinds = 6;
        internal struct Line
        {
            public char by;
            public string text;
            public float seconds;
        }
        internal sealed class Scene
        {
            public string id;
            public TalkKind22 kind;
            public TalkWord22 when, who;
            public int specificity;
            public double weight;
            public bool once;
            public Line[] lines;
            public float available;

            public bool Matches(TalkWord22 facts, TalkWord22 role, float now) =>
                now >= available && (facts & when) == when && (who == 0 || (who & role) != 0);
            public void Start(float now) => available = once ? float.PositiveInfinity : now + 1200f;
        }

        internal readonly List<Scene>[] byKind = new List<Scene>[Kinds];
        internal readonly List<string> errors = new List<string>();
        internal int longest, lineCount, duplicateIds, duplicateScenes, duplicateLines, unknown;
        internal bool missing;
        internal bool Valid => !missing && errors.Count == 0;
        internal bool Playable
        {
            get
            {
                foreach (var group in byKind) if (group.Count>0) return true;
                return false;
            }
        }
        uint random;

        TalkBook22(uint seed)
        {
            random = seed == 0 ? 1u : seed;
            for (int i=0;i<Kinds;i++) byKind[i] = new List<Scene>();
        }

        // Weighted reservoir over just the most specific matching tier. Never relax
        // a condition or the repeat embargo to fill silence.
        internal Scene Pick(TalkKind22 kind, TalkWord22 facts, TalkWord22 role, float now,
            TalkWord22 trigger = 0, bool singleAnswer = false)
        {
            Scene choice = null;
            int best = -1;
            double total = 0;
            foreach (var s in byKind[(int)kind])
            {
                if (s.specificity < best) break;
                if (!s.Matches(facts,role,now)) continue;
                if (singleAnswer && (s.lines.Length!=1 || s.lines[0].by!='a')) continue;
                if (trigger != 0 && (s.when & trigger) == 0) continue;
                if (s.specificity > best) { total=0; best=s.specificity; }
                total += s.weight;
                random ^= random << 13;
                random ^= random >> 17;
                random ^= random << 5;
                if (random * (1.0/4294967296.0) * total < s.weight) choice = s;
            }
            return choice;
        }

        internal static TalkBook22 Load(string path, uint seed)
        {
            try { return Parse(File.ReadAllText(path,new UTF8Encoding(false,true)),seed); }
            catch (Exception e)
            {
                var book = new TalkBook22(seed) { missing=e is FileNotFoundException || e is DirectoryNotFoundException };
                book.errors.Add(path + " - " + e.Message);
                return book;
            }
        }

        internal static TalkBook22 Parse(string text, uint seed)
        {
            var book = new TalkBook22(seed);
            try { book.Read(Json.Read(text,"talk22.json")); }
            catch (Exception e) { book.errors.Add(e.Message); }
            return book;
        }

        static readonly Dictionary<string,TalkWord22> words = Vocabulary();
        static Dictionary<string,TalkWord22> Vocabulary()
        {
            var dict = new Dictionary<string,TalkWord22>(StringComparer.Ordinal);
            foreach (TalkWord22 w in Enum.GetValues(typeof(TalkWord22))) dict.Add(w.ToString(),w);
            return dict;
        }

        TalkWord22 Mask(Json value, bool who, string at, ref int specificity)
        {
            string key = who ? "who" : "when";
            if (value?.List == null) { errors.Add(at + key + " must be an array"); return 0; }
            TalkWord22 mask = 0;
            bool any = false;
            foreach (var item in value.List)
            {
                if (item.Text == null || !words.TryGetValue(item.Text,out var w)
                    || who != (w == 0 || w >= TalkWord22.student))
                {
                    unknown++;
                    errors.Add(at + "unknown " + key + " '" + (item.Text ?? "<non-string>") + "'");
                    continue;
                }
                if (w == 0) any=true;
                if (!who && (mask & w) == 0) specificity++;
                mask |= w;
            }
            if (any) return 0;
            if (who && mask != 0) specificity++;
            return mask;
        }

        void Read(Json root)
        {
            if (root["version"]?.Number != 1) { errors.Add("expected version 1"); return; }
            var scenes = root["scenes"]?.List;
            if (scenes == null || scenes.Count == 0) { errors.Add("missing or empty scenes array"); return; }
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var scripts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var sayings = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var names = Enum.GetNames(typeof(TalkKind22));
            foreach (var row in scenes)
            {
                int before = errors.Count;
                var s = new Scene { id=row["id"]?.Text };
                string at = "line " + row.Line + " [" + s.id + "] ";
                if (string.IsNullOrWhiteSpace(s.id)) errors.Add(at + "missing id");
                else if (!ids.Add(s.id.Trim())) { duplicateIds++; errors.Add(at + "duplicate id"); }
                s.when = Mask(row["when"],false,at,ref s.specificity);
                s.who = Mask(row["who"],true,at,ref s.specificity);
                int k = Array.IndexOf(names,row["kind"]?.Text);
                if (k<0) { errors.Add(at + "unknown kind '" + row["kind"]?.Text + "'"); continue; }
                s.kind = (TalkKind22)k;
                s.weight = row["weight"]?.Number ?? 1;
                if (s.weight <= 0 || s.weight > double.MaxValue/scenes.Count) errors.Add(at + "invalid weight");
                if (row["once"] != null && !row["once"].IsTruth) errors.Add(at + "once must be boolean");
                s.once = row["once"]?.Truth ?? false;
                var lines = row["lines"]?.List;
                if (lines == null) { errors.Add(at + "missing lines array"); continue; }
                int n = lines.Count;
                bool exchange = s.kind == TalkKind22.greet || s.kind == TalkKind22.insult;
                bool pair = s.kind == TalkKind22.pair;
                bool lengthOk = s.kind switch {
                    TalkKind22.bark => n==1, TalkKind22.phone => n>=2 && n<=5,
                    TalkKind22.pair => n>=3 && n<=6, TalkKind22.react => n>=1,
                    _ => n>=2 && n<=4
                };
                if (!lengthOk) errors.Add(at + s.kind + " has " + n + " lines");
                s.lines = new Line[n];
                bool a=false, b=false;
                var script = new StringBuilder();
                for (int i=0;i<n;i++)
                {
                    string by = lines[i]["by"]?.Text, say = lines[i]["say"]?.Text;
                    bool speaker = by=="a" || (pair && by=="b") || ((exchange || s.kind==TalkKind22.react) && by=="p");
                    if (!speaker || (exchange && i==0 && by!="p"))
                        errors.Add(at + "invalid speaker '" + by + "' at line " + (i+1));
                    a |= by=="a"; b |= by=="b";
                    int len = say?.Length ?? 0;
                    lineCount++; longest = Math.Max(longest,len);
                    if (string.IsNullOrWhiteSpace(say) || len>80)
                    {
                        errors.Add(at + "line " + (i+1) + " must contain 1..80 characters, got " + len);
                        continue;
                    }
                    say = say.Trim();
                    if (!sayings.Add(say)) duplicateLines++;
                    script.Append(say).Append('\u001f');
                    s.lines[i] = new Line { by=speaker ? by[0] : '?',
                        text=Talk16Host.Talk16Wrap(say,Talk16Host.Talk16MaxLineChars),
                        seconds=1.45f + .045f*len };
                }
                if (!a || (pair && !b)) errors.Add(at + "missing speaker");
                // A shared salutation is fine. A whole repeated script is not.
                if (!scripts.Add(script.ToString())) { duplicateScenes++; errors.Add(at + "duplicate scene text"); }
                if (errors.Count==before) byKind[k].Add(s);
            }
            foreach (var list in byKind) list.Sort((a,b)=>b.specificity.CompareTo(a.specificity));
        }
    }
}
