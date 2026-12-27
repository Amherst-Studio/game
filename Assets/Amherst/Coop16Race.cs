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
        internal static bool Coop16LineUp(Homecoming game,int race,bool joining=true){
            var s=side15Live;
            if(s==null||!s.side15Ready||s.side15RaceOn||s.side15JobOn||game.Side15Walking||race<0||race>=Side15RaceCount)return false;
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
            var w=Coop16Begin16(C16Race);new Coop29Race{race=race,starter=Coop16Me}.Write(w);Coop16Send(w);
        }
        internal void Coop16RaceFinished(int race,float clock){
            if(!coop16On)return;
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
        void Coop16HearRace(int from,Net16Reader r){
            if(!coop29Race.Read(r))return;
            int sub=coop29Race.sub,race=coop29Race.race,who=coop29Race.starter;
            float clock=coop29Race.seconds;
            if(!coop16Client&&(sub==2||who!=from)){r.Ok=false;return;}
            if(sub==2){Coop29HearRunning(coop29Race);return;}
            if(!coop16Client&&Coop16MayPassOn(from,Coop29Channel.News)){
                var w=Coop16Begin16(C16Race);coop29Race.Write(w);coop16.SendAll(w.Data,w.Length,true,from);
            }
            if(sub==1){if(race==coop16Race){coop16Finished|=1<<who;coop16Time[who]=clock;}return;}
            string name=coop16Guests[who].name,title=Side15Host.Coop16RaceTitle(race);
            if(!Side15Host.Coop16LineUp(this,race))Coop16Say(name+" is starting the "+title);
        }
    }
}
