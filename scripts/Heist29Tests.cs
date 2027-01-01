// Standalone P1 checks. test-heist29.sh also compiles the driver below against the pre-change sources.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Amherst.Activities;
using Amherst.Net16;
using Newtonsoft.Json.Linq;

static class Heist29Tests {
    static Book book;
    static string places,ways,cast;
    static string[] files,raw;
    static int job,ticket,hattie,intro;
    static Activity Job=>book.Activities[job];
    static int At(string id)=>Array.FindIndex(Job.Steps,s=>s.Id==id);
    static int Actor(string id)=>Array.FindIndex(Job.Actors,a=>a.Id==id);
    static void Check(bool condition,string message){
        if(!condition)throw new Exception(message);
    }
    static void Near(float got,float want,string name,float tolerance=.001f)=>
        Check(Math.Abs(got-want)<=tolerance,$"{name}: {got} expected {want}");
    static void Main(string[] args){
        string folder=args[0];
        string Read(string name)=>File.ReadAllText(Path.Combine(folder,name+".json"));
        places=Read("places");ways=Read("ways");cast=Read("cast");
        files=Directory.GetFiles(Path.Combine(folder,"activities"),"*.json").OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        raw=files.Select(File.ReadAllText).ToArray();
        book=Book.Load(places,ways,cast,raw,files);
        job=book.Find("change_job");ticket=book.Find("change_ticket");hattie=book.Find("change_hattie");intro=book.Find("change_case");
        Check(files.Length==34&&Math.Min(Math.Min(job,intro),Math.Min(ticket,hattie))>=0,"T1 needs all 34 activities, including P4's four change files");
        Schema();
        Preparations();
        Lifecycle();
        Paths();
        Posts();
        Looks();
        Quiet();
        Packets();
        Legacy();
        Allocations();
        Console.WriteLine("Heist29 PASS");
    }

    static void Schema(){
        int failures=0;
        void Reject(string name,Action<JObject> change,string file="change_job"){
            int i=Array.FindIndex(files,f=>Path.GetFileNameWithoutExtension(f)==file);
            var j=JObject.Parse(raw[i]);change(j);
            var copy=(string[])raw.Clone();copy[i]=j.ToString();
            try{Book.Load(places,ways,cast,copy,files);}
            catch(BookError e){
                Check(e.Message.Contains(files[i])&&System.Text.RegularExpressions.Regex.IsMatch(e.Message,@" line [1-9]\d*"),name+" missing location: "+e.Message);
                failures++;return;
            }
            throw new Exception("accepted "+name);
        }
        void BadStep(string id,string field,JToken value)=>Reject(id+" "+field,j=>j["steps"][At(id)][field]=value);
        void BadLook(string field,JToken value)=>Reject("look "+field,j=>j["steps"][At("rock")]["looks"][field]=value);
        void BadPost(string field,JToken value)=>Reject("posts "+field,j=>j["steps"][At("rock")]["need"][0][field]=value);
        foreach(string id in new[]{"absent","change_ticket","change_hattie"})Reject("plan "+id,j=>j["plan"]=id,"change_ticket");
        Reject("again with plan",j=>j["again"]=1,"change_ticket");
        Reject("first",j=>j["first"]=-1);
        BadStep("paid","unless","change_ticket");BadStep("paid","only","missing");
        BadStep("unpaid","unless","missing");BadStep("meet","only","change_ticket");BadStep("coins","unless","change_ticket");
        BadStep("paid","checkpoint",true);BadStep("paid","timer",1);BadStep("paid","cargo","load");
        BadStep("paid","wanted",0);BadStep("paid","sign","x");
        BadStep("paid","set",new JObject{{"wendell","walk:over_tour"}});
        Reject("drive",j=>{
            j["actors"][Actor("truck")]["driver"]="tomas";
            j["steps"][At("paid")]["set"]=new JObject{{"truck","drive:cover"}};
        });
        BadStep("call","wanted",new JArray(1,2));BadStep("call","wanted",new JArray(3,"missing",2));
        BadStep("call","wanted",new JArray(3,"change_ticket",6));BadStep("call","wanted","3");BadStep("call","wanted",1.5);
        BadStep("held","ease",-1);BadStep("held","ease",6);
        BadLook("by","paybox");BadLook("at","wendell");BadLook("times",new JArray(12,11));BadLook("times",new JArray(12,24));
        BadLook("times",new JArray(Enumerable.Range(1,9).Select(x=>x*14)));BadStep("rock","timer",0);
        BadStep("call","shout",new JObject{{"every",14},{"warn","soon"}});
        foreach(string key in new[]{"shout","paid"})Reject("no "+key,j=>j["barks"][key]=new JArray());
        BadStep("paid","open","truck");BadStep("coins","pour","candido");
        BadPost("actor","wendell");BadPost("hold",0);BadPost("not",true);
        Reject("two posts",j=>{var need=(JArray)j["steps"][At("rock")]["need"];need.Add(need[0].DeepClone());});
        Reject("fail posts",j=>{var s=j["steps"][At("rock")];var c=s["need"][0].DeepClone();c["text"]="x";s["fail"]=new JArray(c);});
        Reject("unknown before",j=>j["ending"]=new JArray{new JArray("tomas","x",null,"!missing")});
        Console.WriteLine($"T1 34 loaded, {failures} invalid stories refused with file and line");
    }
    static Engine Begin(int mask=0,uint seed=1,bool repeat=false){
        var e=new Engine(book,seed);e.In.Clock=102;e.Times[intro]=1;
        if((mask&1)!=0)e.Times[ticket]=1;
        if((mask&2)!=0)e.Times[hattie]=1;
        if(repeat)e.Times[job]=1;
        Check(e.Start(job),"cannot start");
        e.In.X=e.Cast[Actor("truck")].X;e.In.Y=e.Cast[Actor("truck")].Y;
        return e;
    }
    static void Drain(Engine e){while(e.Take(out _)){}}
    static void End(Engine e){
        e.TestEnter(At("coins"));
        for(int i=0;i<500&&e.State==State.Running;i++)e.Step(.25f);
        Check(e.State==State.Idle,"finish "+e.Why);
    }
    static void Preparations(){
        var e=new Engine(book);var w=e.In;w.Clock=10;e.Times[book.Find("vega_arrival")]=1;
        foreach(int id in new[]{intro,ticket,hattie}){
            Check(e.Start(id),"preparation start "+id);
            int previous=-1;
            for(int frame=0;frame<1000&&e.State==State.Running;frame++){
                var step=e.Now.Steps[e.StepIndex];
                if(previous!=e.StepIndex&&step.Checkpoint)Checkpoint(e);
                previous=e.StepIndex;
                w.Vehicle=-1;w.Driving=false;
                for(int k=0;k<e.CastCount;k++){
                    var a=e.Cast[k];
                    w.Actors[k]=new Seen{Here=a.Order!=Order.Gone,X=a.X,Y=a.Y,Aboard=a.Order==Order.Ride,Arrived=a.Order==Order.Drive};
                }
                foreach(var c in step.Need)switch(c.Is){
                    case Is.Drive:w.Vehicle=0;w.Driving=true;break;
                    case Is.At:var p=book.Places[c.Place];w.X=p.StandX;w.Y=p.StandY;break;
                    case Is.Near:case Is.Talk:w.X=e.Cast[c.Actor].X;w.Y=e.Cast[c.Actor].Y;w.Talk=c.Actor;break;
                    case Is.Photo:w.X=e.Cast[c.Actor].X;w.Y=e.Cast[c.Actor].Y+3;w.Shot=true;w.ShotHeading=0;break;
                    case Is.Collect:w.X=e.Markers[0].X;w.Y=e.Markers[0].Y;break;
                    case Is.Answer:w.Answer=Math.Max(0,c.Right);break;
                }
                e.Step(.25f);
                while(e.Take(out var ev))if(ev.Kind==EventKind.Checkpoint&&ev.A==previous)Checkpoint(e);
            }
            Check(e.State==State.Idle&&e.Ready(id)&&!e.CanStart(id)&&e.Last.Cash==(id==intro?200:125),"preparation "+id+" step "+e.StepIndex);
        }
        Check(e.Start(job)&&!e.Skips(At("paid"))&&!e.Skips(At("held")),"preparations did not carry");
        End(e);
        Check(e.Cash==2850&&e.CanStart(ticket)&&e.CanStart(hattie),"preparation reset");
        Console.WriteLine("Introduction and both preparations completed with checkpoints and pay");
    }
    static void Lifecycle(){
        var e=new Engine(book);e.In.Clock=102;
        Check(!e.CanStart(job),"open before intro");e.Times[intro]=1;
        Check(e.CanStart(job)&&e.Start(job),"not offered");End(e);
        double finish=e.When[job];
        foreach(int hour in new[]{0,-5,47,48}){
            e.In.Clock=finish+hour;Check(e.CanStart(job)==(hour==48),"cooldown "+hour);
        }
        Check(e.Start(job)&&e.Skips(At("paid")),"skipped prep");
        e.Quit();Check(e.CanStart(ticket),"new prep");
        e.Times[ticket]=1;e.When[ticket]=e.In.Clock;e.In.Clock-=5;
        Check(e.Ready(ticket)&&!e.CanStart(ticket),"rewind prep");
        e.In.Clock+=5;Check(e.Start(job)&&!e.Skips(At("paid")),"prep on second run");
        e.TestEnter(At("call"));e.In.Busted=true;e.Step(.1f);
        Check(e.State==State.Stopped&&e.Ready(ticket),"failure spent prep");
        var loaded=new Engine(book);
        Check(loaded.Load(e.Save())==null&&loaded.Ready(ticket)&&loaded.Retry()&&loaded.Hush==35,"resume");
        Check(e.Quit()&&e.Ready(ticket)&&!e.CanStart(ticket),"quit spent prep");
        End(loaded);
        Check(loaded.When[ticket]==-1&&!loaded.Ready(ticket)&&loaded.CanStart(ticket)&&loaded.Start(ticket),"prep not reusable");
        Console.WriteLine("T2-T3 introduction, cooldown, rewind, abort, failure, resume and consumption");
    }

    static void Checkpoint(Engine e){
        string data=e.Save();var copy=new Engine(book);
        Check(copy.Load(data)==null&&copy.Resumed&&copy.Retry(),"resume "+e.StepIndex);
        Check(copy.Save()==data&&copy.StepIndex==e.StepIndex&&copy.GoalText==e.GoalText&&copy.TimeLeft==e.TimeLeft&&
              copy.Cargo==e.Cargo&&copy.Holding==0&&copy.Look==0&&copy.Hush==e.Hush&&copy.PlaceOf(0)==e.PlaceOf(0),"checkpoint "+e.StepIndex);
        for(int k=0;k<e.CastCount;k++)Check(copy.Cast[k].Order==e.Cast[k].Order,"actor order");
    }
    static void Paths(){
        // Add positive and negative ending gates even if the current dialogue has none.
        var ending=Job.Ending;
        Job.Ending=ending.Concat(new[]{
            new Line{Who=Job.Giver,Text=Job.Blurb,OnlyAfter=ticket},
            new Line{Who=Job.Giver,Text=Job.Title,OnlyBefore=ticket}}).ToArray();
        for(int mask=0;mask<4;mask++)foreach(bool repeat in new[]{false,true}){
            var e=Begin(mask,17,repeat);bool paid=(mask&1)!=0,help=(mask&2)!=0;
            var path=new List<string>();var said=new List<string>();int last=-1,ticks=0;
            for(int t=0;t<2000&&e.State==State.Running;t++){
                var s=Job.Steps[e.StepIndex];var w=e.In;
                if(last!=e.StepIndex){
                    path.Add(s.Id);last=e.StepIndex;ticks=0;
                    if(s.Checkpoint)Checkpoint(e);
                    if(s.Id=="call")Check(e.WantedNow(s)==(paid?2:3)&&(e.Cast[Actor("hattie")].Order!=Order.Gone)==help,"police/actor");
                    if(s.Id=="held")Check(s.Ease==1,"ease");
                }
                ticks++;
                int truck=Actor("truck"),box=Actor("paybox");
                for(int k=0;k<e.CastCount;k++)if(e.Cast[k].Order==Order.Stand)w.Actors[k]=default;
                w.Vehicle=-1;w.Car=-1;w.Wanted=0;w.Speed=0;
                foreach(var c in s.Need)switch(c.Is){
                    case Is.In:w.Vehicle=Book.Vehicle("pickup");w.Car=c.Actor;break;
                    case Is.Aboard:w.Actors[c.Actor]=new Seen{Here=true,Aboard=true};break;
                    case Is.At:var p=book.Places[c.Place];w.X=p.X;w.Y=p.Y;break;
                    case Is.Away:w.X=w.Y=0;break;
                    case Is.Near:if(c.Actor!=truck){w.X=e.Cast[c.Actor].X;w.Y=e.Cast[c.Actor].Y;}break;
                    case Is.Talk:w.Talk=c.Actor;w.X=e.Cast[c.Actor].X;w.Y=e.Cast[c.Actor].Y;break;
                    case Is.Answer:w.Answer=Math.Max(0,c.Right);break;
                    case Is.Posts:e.Side(box,0,out w.X,out w.Y);w.Mates[0]=new Mate{Here=true,Foot=e.Look==0,X=w.X,Y=w.Y};break;
                }
                if(s.Id=="drive"&&ticks<300)w.X+=100; // let the timed lines run
                w.Actors[truck]=new Seen{Here=true,X=w.X,Y=w.Y};
                e.Step(.25f);
                while(e.Take(out var ev))if(ev.Kind==EventKind.Say)said.Add(ev.Text);
            }
            Check(e.State==State.Idle,"path stopped "+e.Why+" "+e.StepIndex);
            for(int i=0;i<400;i++){e.Step(.25f);while(e.Take(out var ev))if(ev.Kind==EventKind.Say)said.Add(ev.Text);}
            string want="meet truck drive bay hello tour rock load "+(paid?"paid roll":"unpaid slip")+" call "+(help?"hattie held ":"")+"lose drop open "+(repeat?"question":"refund")+" coins";
            Check(string.Join(" ",path)==want&&e.LinesDropped==0&&e.EventsLost==0,"path "+string.Join(" ",path));
            foreach(var line in Job.Steps.Where(s=>path.Contains(s.Id)).SelectMany(s=>s.Lines).Concat(Job.Ending)){
                int id=Math.Max(line.OnlyAfter,line.OnlyBefore);
                if(id<0)continue;
                bool ready=id==ticket?paid:id==hattie?help:repeat;
                Check(said.Contains(Job.Texts[line.Text])==(ready==(line.OnlyAfter>=0)),"wrong line "+Job.Texts[line.Text]);
            }
            Check(!e.Ready(ticket)&&!e.Ready(hattie),"prep left");
        }
        Job.Ending=ending;
        foreach(bool repeat in new[]{false,true})foreach(bool half in new[]{false,true}){
            var e=Begin(0,1,repeat);e.TestEnter(At("load"));
            if(half){var c=Job.Cargo;e.In.Hit=c.BumpFrom+.5f/c.BumpCost;e.Step(.25f);}
            End(e);int cash=0,n=0;
            while(e.Take(out var ev))if(ev.Kind==EventKind.Cash){cash=ev.A;n++;}
            Check(n==1&&cash==e.Last.Cash&&cash==e.Cash&&cash==(repeat?0:1500)+(half?550:900),"cash "+cash);
        }
        Console.WriteLine("T4-T6 eight paths, lines, stars, all heist checkpoints and four payouts");
    }

    static Engine Rock(uint seed=1){
        var e=Begin(0,seed);e.TestEnter(At("rock"));
        var w=e.In;int box=Actor("paybox");
        e.Side(box,0,out w.X,out w.Y);
        w.Actors[Actor("truck")]=new Seen{Here=true,X=w.X,Y=w.Y};
        Drain(e);return e;
    }
    static void Stand(Engine e,int people,bool friend=false){
        for(int i=0;i<people;i++){
            e.Side(Actor("paybox"),i%2,out float x,out float y);
            e.In.Mates[i]=new Mate{Here=true,Foot=true,X=x,Y=y};
        }
        var by=e.Cast[Actor("wendell")];
        e.In.Mates[4]=new Mate{Here=friend,Foot=true,X=by.X,Y=by.Y};
    }
    static void Posts(){
        var e=Rock();var w=e.In;
        int Markers()=>e.Markers.Take(e.MarkerCount).Count(m=>m.Actor==Actor("paybox"));
        e.Step(.25f);Check(e.Holding==0&&Markers()==2,"empty posts");
        Stand(e,1);e.Step(.25f);Near(e.Holding,.25f/40,"solo");
        Check(e.Posted==1&&Markers()==1,"one side");
        w.Mates[0].Foot=false;e.Step(.25f);Near(e.Holding,.25f/40,"in car");
        var v=e.Cast[Actor("paybox")];w.Mates[0]=new Mate{Here=true,Foot=true,X=v.X,Y=v.Y};
        e.Step(.25f);Near(e.Holding,.5f/40,"middle");Check(Markers()==1,"two sides for one");
        Stand(e,2);e.Step(.25f);Near(e.Holding,.9f/40,"pair");
        Stand(e,4);e.Step(.25f);Near(e.Holding,1.3f/40,"four");Check(e.Posted==3&&Markers()==0,"occupied sides");
        w.Actors[Actor("truck")].X+=40;
        for(int t=0;t<300;t++){for(int i=0;i<4;i++)w.Mates[i].Foot=e.Look==0;e.Step(.25f);}
        Check(e.Holding==1&&e.StepIndex==At("rock"),"truck far");
        Array.Clear(w.Mates,0,w.Mates.Length);w.Actors[Actor("truck")].X-=40;e.Step(.25f);
        Check(e.StepIndex==At("load"),"truck returned");
        Console.WriteLine("T7 occupancy, overlap, rate, pause, markers and truck");
    }
    static void Looks(){
        int[,] expected={{100,100,100},{95,99,100},{67,92,100},{0,41,100}};
        var random=new Random(29);int misses=0;
        int rock=At("rock");
        foreach(int row in Enumerable.Range(0,4)){
            double chance=new[]{1,.75,.5,0}[row];
            for(int group=0;group<3;group++){
                int wins=0;double time=0;
                for(int run=0;run<2000;run++){
                    var e=Rock((uint)random.Next());int count=group==1?2:1;
                    Stand(e,count,group==2);
                    // Three seconds to reach the side. A careful crew leaves at the warning
                    // and walks back for half a second after the look. Others keep holding.
                    bool away=false;int back=0;byte previous=0;
                    const float dt=.125f;
                    for(int i=0;i<800&&e.State==State.Running&&e.StepIndex==rock;i++){
                        if(e.Look==1&&previous==0)away=random.NextDouble()<chance;
                        if(e.Look==0&&previous==2&&away){away=false;back=4;}
                        previous=e.Look;
                        for(int k=0;k<count;k++)e.In.Mates[k].Foot=i>=24&&!away&&back<=0;
                        if(back>0)back--;
                        e.Step(dt);
                    }
                    if(e.StepIndex!=rock){wins++;time+=e.Seconds;}
                }
                Console.WriteLine($"T8 back {chance:P0} group {group} {wins/20.0:F1}% expected {expected[row,group]}% mean {(wins==0?0:time/wins):F1}s");
                if(Math.Abs(wins/20.0-expected[row,group])>4)misses++;
            }
        }
        Check(misses==0,"look table outside four points");
        foreach(bool leave in new[]{false,true}){
            var e=Rock();Stand(e,0,true);var windows=new List<int>();
            for(int i=0;i<340;i++){
                byte previous=e.Look;e.Step(.25f);
                if(e.Look==1&&previous==0)windows.Add(i/4);
                if(e.Look!=0)Check(e.Warn>0&&e.WarnText.Length>0,"look warning");
                if(i==88&&leave)e.In.Mates[4].Here=false;
            }
            Check(windows.Count==(leave?4:2)&&windows[0]<16&&(leave?windows[1]<34:windows[1]>46),"distraction");
        }
        var fail=Rock();Stand(fail,1);
        for(int t=0;t<400&&fail.State==State.Running;t++)fail.Step(.25f);
        Check(fail.Catches==3&&fail.State==State.Stopped&&fail.Retry()&&fail.Holding==0&&fail.Look==0,"caught retry");
        Console.WriteLine("T9 alternating distraction, departure and three catches");
    }
    static void Quiet(){
        int lose=At("lose");
        foreach(var test in new[]{(3,0,0),(3,1,113),(3,2,98),(3,3,93),(2,0,58),(2,1,54),(1,0,23)}){
            var e=Begin();e.TestEnter(lose);int stars=test.Item1,dollars=test.Item2;
            float hidden=0,elapsed=0;
            while(stars>0&&elapsed<180){
                if(dollars>0&&e.Hush<=10){e.In.Paid=1;dollars--;}
                int old=e.Shouts;e.Step(.25f);elapsed+=.25f;
                hidden=e.Shouts==old?hidden+.25f:0;
                if(hidden>=15+8*stars){stars--;hidden=0;}
            }
            if(test.Item3==0)Check(stars==3,"escaped without dollars");
            else Near(elapsed,test.Item3,"police model "+test,2);
        }
        var pay=Begin();pay.TestEnter(At("call"));
        pay.In.Vehicle=Book.Vehicle("pickup");pay.In.Car=Actor("truck");pay.In.Wanted=3;
        for(int i=0;i<108;i++)pay.Step(.25f);
        Check(pay.StepIndex==lose&&pay.Hush==8&&pay.Warn>0,"continuity");Drain(pay);
        pay.In.Paid=2;pay.Step(0);Near(pay.Hush,48,"two dollars");int barks=0;
        while(pay.Take(out var ev))if(ev.Kind==EventKind.Say)barks++;
        Check(barks==1&&pay.In.Paid==0&&pay.Warn==0,"payment");
        pay.In.Busted=true;pay.Step(.25f);Check(pay.Retry()&&pay.Hush==35,"shout retry");
        var unique=new HashSet<string>();
        for(int i=0;i<Job.Barks[(int)Bark.Shout].Length;i++){
            Drain(pay);pay.Remark(Bark.Shout);
            Check(pay.Take(out var ev)&&ev.Kind==EventKind.Say&&unique.Add(ev.Text),"interrupt or rotation");
        }
        Console.WriteLine("T10 police clock, payment, carry, retry and bark rotation");
    }
    static void Packets(){
        var w=new Net16Writer(1100);var r=new Net16Reader();var guest=new Engine(book);int max=0;
        void Round(Engine e,bool damage=false){
            w.Reset();w.I32(123);e.Coop16Write(w);int end=w.Length;
            max=Math.Max(max,end+1+12*e.CastCount);
            Check(w.Ok&&max<700,"packet size");
            if(damage){
                var saved=guest.Now;int index=guest.StepIndex;bool open=guest.Open[32];
                for(int i=4;i<end;i++){
                    Check(!guest.Coop16Read(r.Set(w.Data,4,i-4)),"cut at "+i);
                    for(int bit=1;bit<256;bit*=2){
                        w.Data[i]^=(byte)bit;
                        Check(!guest.Coop16Read(r.Set(w.Data,4,end-4)),"damaged at "+i);
                        w.Data[i]^=(byte)bit;
                    }
                    Check(guest.Now==saved&&guest.StepIndex==index&&guest.Open[32]==open,"partially applied");
                }
            }
            w.Byte(77);
            Check(guest.Coop16Read(r.Set(w.Data,4,w.Length-4))&&r.Byte()==77&&r.Left==0,"packet boundary "+e.StepIndex);
            Check(guest.Open.SequenceEqual(e.Open)&&guest.Times.SequenceEqual(e.Times)&&guest.Stars.SequenceEqual(e.Stars)&&
                  guest.State==e.State&&guest.GoalText==e.GoalText&&guest.StepIndex==e.StepIndex&&guest.MarkerCount==e.MarkerCount&&
                  guest.Look==e.Look&&guest.Posted==e.Posted&&guest.WarnText==e.WarnText&&guest.Hush==Math.Ceiling(e.Hush)&&
                  guest.Holding==e.Holding&&guest.Ready(ticket)==e.Ready(ticket),"guest mismatch");
        }
        var host=Rock();host.Open[32]=host.Open[33]=true;host.Times[ticket]=1;host.When[ticket]=-1;
        Stand(host,2);while(host.Look==0)host.Step(.25f);
        Round(host,true);host.Open[32]=false;
        for(int i=0;i<Job.Steps.Length;i++){host.TestEnter(i);Round(host,i==At("call"));}
        host.Quit();Round(host,true);
        int heistMax=max;
        for(int i=0;i<book.Activities.Length;i++){
            var e=new Engine(book);Array.Fill(e.Times,1);e.Times[i]=0;
            Check(e.Start(i),"packet start "+i);
            for(int k=0;k<e.Now.Steps.Length;k++){e.TestEnter(k);Round(e);}
        }
        Console.WriteLine($"T11 all steps, open bits 33/34, cuts and single-bit errors, largest sampled heist packet {heistMax} bytes, all jobs {max} bytes");
    }
    static void Allocations(){
        var e=Rock();Stand(e,1);var w=e.In;
        long before=0;
        for(int i=-1000;i<10000;i++){
            if(i==0)before=GC.GetAllocatedBytesForCurrentThread();
            if(e.State==State.Stopped)e.Retry();
            e.Step(.125f);Drain(e);
        }
        long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
        Check(bytes==0&&e.Catches>3,"allocation bytes "+bytes);
        Console.WriteLine("10,000 rock steps and retries: 0 bytes");
    }

    // Frozen from bb5520c for the pre-heist engine only. Reading drives Heard and later events.
    internal static float ReadingBB5520C(string t){
        int words=0,pauses=0;
        bool space=true;
        foreach(char c in t){
            bool gap=char.IsWhiteSpace(c);
            if(space&&!gap)words++;
            space=gap;
            if(c is ',' or '.' or '?' or '!' or ';' or ':')pauses++;
        }
        return MathF.Min(11.5f,MathF.Max(1.65f,.85f+MathF.Max(words*.31f,t.Length/16f)+MathF.Min(5,pauses)*.12f));
    }

    static void Legacy(){
        Near(Engine.Reading("Hi."),1.65f,"short reply");
        Near(Engine.Reading("Go on, then. Before I am sensible."),3.38f,"words and pauses");
        Near(Engine.Reading("Yellow coat, that's me. Nobody has ever failed to see me. That was the job."),6.0175f,"overdue board");
        Near(Engine.Reading(new string('x',200)),11.5f,"long line");
        var oldFiles=files.Where(f=>!Path.GetFileName(f).StartsWith("change_")).ToArray();
        var oldData=oldFiles.Select(File.ReadAllText).ToArray();
        var old=Before.Activities.Book.Load(places,ways,cast,oldData,oldFiles);
        var current=Book.Load(places,ways,cast,oldData,oldFiles);
        Check(old.Activities.Length==30,"legacy count");
        var previous=new Before.Activities.Engine(old);previous.Times[0]=2;previous.Extra(123);
        var fresh=new Engine(book);
        Check(fresh.Load(previous.Save())==null&&fresh.Cash==123&&fresh.Times[book.Find(old.Activities[0].Id)]==2,"old save");
        var now=Begin(3);End(now);
        Check(previous.Load(now.Save())==null&&previous.Cash==2400,"old reader");
        long bytes=0;
        for(int i=0;i<30;i++)for(int run=1;run<=200;run++){
            int seed=i*200+run;
            var a=Before.Activities.Heist29Driver.Play(old,i,seed);
            var b=Heist29Driver.Play(current,i,seed);
            Check(a.AsSpan().SequenceEqual(b),"event difference "+current.Activities[i].Id+" "+run);
            bytes+=a.Length;
        }
        Console.WriteLine($"T5 old/new saves, T12 30 x 200 random runs, {bytes} event bytes identical");
    }
}

namespace Amherst.Activities {
    using System;
    using System.IO;
    // This block also runs against the old source. Compare every field, including timing and optional strings.
    static class Heist29Driver {
        public static byte[] Play(Book b,int activity,int seed){
            var e=new Engine(b,(uint)seed);var w=e.In;var random=new Random(seed);
            using var stream=new MemoryStream();using var output=new BinaryWriter(stream);
            void Record(){
                while(e.Take(out var ev)){
                    output.Write((byte)ev.Kind);output.Write(ev.A);output.Write(ev.B);output.Write(ev.C);
                    output.Write(ev.X);output.Write(ev.Y);output.Write(ev.Heading);output.Write(ev.Seconds);output.Write(ev.Clock);
                    output.Write(ev.Text!=null);output.Write(ev.Text??"");output.Write(ev.Who!=null);output.Write(ev.Who??"");
                }
            }
            Array.Fill(e.Times,1);e.Times[activity]=0;w.Clock=random.Next(24);
            if(!e.Start(activity))throw new Exception("legacy start "+activity);
            Record();
            for(int frame=0;frame<500&&e.State!=State.Idle;frame++){
                if(e.State==State.Stopped){if(random.Next(4)==0){e.Quit();break;}e.Retry();}
                var step=e.Now.Steps[e.StepIndex];
                w.Vehicle=w.Car=-1;w.Driving=false;w.Speed=0;w.Clock+=.002;
                for(int k=0;k<e.CastCount;k++){
                    var a=e.Cast[k];
                    w.Actors[k]=new Seen{Here=a.Order!=Order.Gone,Arrived=true,Aboard=a.Order==Order.Ride||Engine.Perched(a.Order),X=a.X,Y=a.Y,Heading=a.Heading};
                }
                if(e.MarkerCount>0){
                    var m=e.Markers[random.Next(e.MarkerCount)];
                    w.X=m.X;w.Y=m.Y;
                    if(m.Kind==Mark.Photo){w.Y+=2;w.Shot=true;w.ShotHeading=0;}
                }
                foreach(var c in step.Need)switch(c.Is){
                    case Is.In:w.Car=c.Actor;w.Vehicle=Book.Vehicle(e.Now.Actors[c.Actor].Model);w.Driving=true;break;
                    case Is.Drive:if(w.Vehicle<0){w.Vehicle=0;while((c.Types>>w.Vehicle&1)==0)w.Vehicle++;}w.Driving=true;break;
                    case Is.Aboard:if(w.Vehicle<0)w.Vehicle=0;break;
                    case Is.Talk:w.Talk=c.Actor;w.X=w.Actors[c.Actor].X;w.Y=w.Actors[c.Actor].Y;break;
                    case Is.Answer:w.Answer=random.Next(c.Options.Length);break;
                    case Is.Air:w.Air=1;break;
                    case Is.Speed:w.Speed=Math.Max(0,c.Min);break;
                    case Is.Wanted:w.Wanted=0;break;
                }
                if(random.Next(80)==0)w.Hit=random.Next(2,9);
                w.Lean=random.Next(20)==0?1:0;w.Busted=random.Next(400)==0;w.Fell=random.Next(200)==0;
                e.Step(random.Next(1,5)*.0625f);Record();
            }
            if(e.State!=State.Idle)e.Quit();
            Record();return stream.ToArray();
        }
    }
}
