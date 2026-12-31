using UnityEngine;
using Amherst.Net16;

// Street races with up to four people in them. Whoever starts one brings in every player who is
// driving near its gate; if anybody comes, the computer rivals stay away.
namespace Amherst
{
    public sealed partial class Side15Host
    {
        internal static int Coop16Race(out int gate){
            gate=0;
            var s=side15Live;
            if(s==null||!s.side15RaceOn||s.side15Race<0)return -1;
            gate=Mathf.Min(255,s.side15RaceGate);return s.side15Race;
        }
        // Line up for a race somebody else started. False when not at the gate in a car.
        internal static Vector2 Coop16Gate(int race)=>side15Live==null?default:side15Live.side15RaceStart[race];
        internal static bool Coop29AtGate(int race,Vector2 at){
            var s=side15Live;
            return s==null||!s.side15RaceBuilt||(at-s.side15RaceStart[race]).sqrMagnitude<=65*65;
        }
        internal static bool Coop16LineUp(Homecoming game,int race,bool joining=true){
            var s=side15Live;
            if(game.QuestOn84||s==null||!s.side15Ready||s.side15RaceOn||s.side15JobOn||game.Side15Walking||race<0||race>=Side15RaceCount)return false;
            if(s.side15RacePath[race]==null||(game.Side15Player-s.side15RaceStart[race]).sqrMagnitude>60*60)return false;
            game.Coop16RaceJoining=joining;
            try{s.Side15RaceBegin(game,race);}finally{game.Coop16RaceJoining=false;}
            return true;
        }
        internal static string Coop16RaceTitle(int race)=>race>=0&&race<Side15RaceCount?Side15RaceName[race]:"a race";
        // How far round the race a point is, between the last gate taken and the next gate.
        internal static float Coop16Along(int race,int gate,Vector2 map){
            var s=side15Live;
            return s==null||race<0||race>=Side15RaceCount||race!=s.side15Race?0
                :Side15GateAlong(s.side15RacePath[race],s.side15PathCum,s.side15GateAlong,s.side15GateCount,gate,map);
        }
    }

    public sealed partial class Homecoming
    {
        sealed class Coop29Run {
            public int starter=-1,active,finished,members;
            internal int server130Progress;
            public int shown=-1;
            public string line;
            public double start,last;
            public readonly float[] time=new float[Net16Session.MaxPeers];
            public void Clear(){starter=-1;active=finished=members=server130Progress=0;shown=-1;line=null;start=last=0;}
        }
        readonly Coop29Run[] coop29Runs={new Coop29Run(),new Coop29Run(),new Coop29Run(),new Coop29Run(),new Coop29Run(),new Coop29Run()};
        bool Coop29RaceBusy{
            get{foreach(var run in coop29Runs)if(run.starter>=0)return true;return false;}
        }
        void Coop29RaceReset(){
            foreach(var run in coop29Runs)run.Clear();
            coop16Finished=0;coop16Race=-1;coop16Humans=false;
        }
        internal bool Coop29TryRace(int race,bool night){
            if(!coop16On)return true;
            if(coop29Runs[race].starter>=0){Side15Tell("Race already in progress");return false;}
            if(!night)return true;
            if(!Coop29Ask(Coop29Night,0,race,player,0,(ok,_)=>{
                if(!ok||!Side15Host.Coop16LineUp(this,race,false))Side15Tell("Night race unavailable");
            }))Side15Tell(coop16Client?"Waiting for "+coop16.Peers[0].Name:"Waiting for race approval");
            return false;
        }
        void Coop29RaceStart(int race,int starter){
            var run=coop29Runs[race];run.Clear();run.starter=starter;run.members=1<<starter;run.start=run.last=Coop16Now;
        }
        void Coop29RaceFinish(int race,int seat,float clock){
            var run=coop29Runs[race];
            if(run.starter<0||(run.finished&(1<<seat))!=0)return;
            run.shown=-1;run.finished|=1<<seat;run.time[seat]=clock;run.last=Coop16Now;
            if(race==coop16Race&&seat!=Coop16Me){coop16Finished|=1<<seat;coop16Time[seat]=clock;}
            if(Coop29Host)Coop29RaceSync(-1,race);
        }
        void Coop29RaceSync(int seat,int only=-1){
            for(int race=0;race<coop29Runs.Length;race++){
                var run=coop29Runs[race];if(run.starter<0||only>=0&&only!=race)continue;
                var snap=new Coop29Race{sub=2,race=race,starter=run.starter,seconds=(float)System.Math.Max(0,Coop16Now-run.start-3.2),
                    finishers=coop29Race.finishers};
                for(int id=0;id<coop16Guests.Length;id++)if((run.finished&(1<<id))!=0&&snap.n<snap.finishers.Length)
                    snap.finishers[snap.n++]=new Coop29Finish{seat=id,time=run.time[id]};
                var w=Coop16Begin16(C16Race);snap.Write(w);
                if(seat<0)Coop16Send(w);else coop16.Send(seat,w.Data,w.Length,true);
            }
        }
        partial void Coop29HearRunning(in Coop29Race race){
            var run=coop29Runs[race.race];
            run.shown=-1;run.starter=race.starter;run.start=Coop16Now-race.seconds-3.2;run.last=Coop16Now;run.finished=0;
            if(coop16Race==race.race)coop16Finished=0;
            for(int i=0;i<race.n;i++)Coop29RaceFinish(race.race,race.finishers[i].seat,race.finishers[i].time);
        }
        internal string Coop29RunningLine(int race){
            if(!coop16On||race<0||race>=coop29Runs.Length)return null;
            var run=coop29Runs[race];if(run.starter<0)return null;
            int seconds=(int)System.Math.Max(0,Coop16Now-run.start-3.2);
            if(run.shown==seconds)return run.line;
            run.shown=seconds;
            var line=new System.Text.StringBuilder("Running");
            for(int i=0;i<coop16Guests.Length;i++){
                if(((run.active|run.finished)&(1<<i))==0)continue;
                line.Append("   ").Append(i==Coop16Me?"You":coop16Guests[i].name).Append(' ');
                line.Append(Side15Host.Side15Clock((run.finished&(1<<i))!=0?run.time[i]:seconds));
            }
            return run.line=line.ToString();
        }
        void Coop29RaceTick(){
            int mine=Side15Host.Coop16Race(out _);
            for(int race=0;race<coop29Runs.Length;race++){
                var run=coop29Runs[race];if(run.starter<0)continue;
                int active=mine==race&&!coop16ServerOn?1<<Coop16Me:0;
                for(int i=0;i<coop16Guests.Length;i++){
                    var g=coop16Guests[i];
                    if(i==Coop16Me||!g.here||!g.heard||g.race!=race)continue;
                    active|=1<<i;
                    if(g.gate>1&&(g.flags&(F16Walking|F16Riding|F16Down))==0)run.server130Progress|=1<<i;
                }
                if(active!=run.active){run.active=active;run.members|=active;run.shown=-1;if(Coop29Host)Coop29RaceSync(-1,race);}
                if(active!=0)run.last=Coop16Now;
                else if(Coop16Now-run.last>2)run.Clear();
            }
        }
        internal bool Coop16RaceJoining;
        int coop16Race=-1,coop16Finished;bool coop16Humans;
        readonly float[] coop16Time=new float[Net16Session.MaxPeers];

        int Coop16RaceNow(out int gate){
            int race=Side15Host.Coop16Race(out gate);
            if(race!=coop16Race){coop16Race=race;coop16Humans=false;if(race>=0)coop16Finished=0;}
            return race;
        }
        internal void Coop16RaceStarted(int race){
            coop16Race=race;coop16Finished=0;coop16Humans=false;
            if(!coop16On||Coop16RaceJoining)return;
            Coop29RaceStart(race,Coop16Me);
            var w=Coop16Begin16(C16Race);new Coop29Race{race=race,starter=Coop16Me}.Write(w);Coop16Send(w);
        }
        internal void Coop16RaceFinished(int race,float clock){
            if(!coop16On)return;
            Coop29RaceFinish(race,Coop16Me,clock);
            var w=Coop16Begin16(C16Race);new Coop29Race{sub=1,race=race,starter=Coop16Me,seconds=clock}.Write(w);Coop16Send(w);
        }
        // Both machines compare the same two times, so only one of them wins; a tie goes to the lower number.
        internal static bool Coop16Ahead(float theirs,int them,float mine,int me)=>theirs<mine||theirs==mine&&them<me;
        internal static bool Coop16NoRivals(bool racing,int others,int finished)=>racing&&others==0&&finished==0;
        internal bool Coop16Uncontested(int race)=>Coop16NoRivals(Coop16Racing(race),Coop16RaceOthers(race),coop16Finished);
        internal bool Coop16Racing(int race){
            if(!coop16On||race<0)return false;
            for(int id=0;id<coop16Guests.Length&&!coop16Humans;id++){
                var g=coop16Guests[id];
                if(id!=Coop16Me&&g.here&&g.heard&&g.race==race)coop16Humans=true;
            }
            return coop16Humans;
        }
        internal int Coop16RaceOthers(int race){
            if(!coop16On||race<0)return 0;
            int n=0;
            for(int id=0;id<coop16Guests.Length;id++){
                if(id==Coop16Me)continue;
                var g=coop16Guests[id];
                if(g.here&&g.heard&&g.race==race)n++;
            }
            return n;
        }
        internal void Coop16RacePlace(int race,int gate,float along,float clock,ref int place){
            if(!coop16On)return;
            for(int id=0;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(id==Coop16Me||!g.here||!g.heard)continue;
                if((coop16Finished>>id&1)!=0){if(Coop16Ahead(coop16Time[id],id,clock,Coop16Me))place++;}
                else if(g.race==race&&(g.gate>gate||g.gate==gate&&Side15Host.Coop16Along(race,g.gate,g.map)>along+2))place++;
            }
        }
        Coop29Race coop29Race=new Coop29Race{finishers=new Coop29Finish[Net16Session.MaxPlayers]};
        static bool Server130Finish(Coop29Run run,int who,float clock,double now){
            // A finish follows a countdown and observed progress. Allow delayed starts and reports.
            double elapsed=now-run.start-3.2;
            int bit=1<<who;
            return run.starter>=0&&(run.members&run.server130Progress&~run.finished&bit)!=0&&
                elapsed>0&&clock>0&&System.Math.Abs(clock-elapsed)<=System.Math.Max(12,elapsed*.25);
        }
        void Coop16HearRace(int from,Net16Reader r){
            if(!coop29Race.Read(r))return;
            int sub=coop29Race.sub,race=coop29Race.race,who=coop29Race.starter;
            float clock=coop29Race.seconds;
            if(!coop16Client&&(sub==2||who!=from)){r.Ok=false;return;}
            if(sub==2){Coop29HearRunning(coop29Race);return;}
            if(!coop16Client){
                if(!Coop16MayPassOn(from,Coop29Channel.News))return;
                if(sub==0&&(coop29Runs[race].starter>=0||!Coop29Position(from,out var here)||
                    !Side15Host.Coop29AtGate(race,here)))return;
                if(sub==1&&!Server130Finish(coop29Runs[race],who,clock,Coop16Now))return;
                var w=Coop16Begin16(C16Race);coop29Race.Write(w);coop16.SendAll(w.Data,w.Length,true,from);
            }
            if(sub==1){Coop29RaceFinish(race,who,clock);return;}
            Coop29RaceStart(race,who);
            if(coop16ServerOn||QuestOn84)return;
            string name=coop16Guests[who].name,title=Side15Host.Coop16RaceTitle(race);
            if(!Side15Host.Coop16LineUp(this,race))Coop16Say(name+" is starting the "+title);
        }
    }
}
