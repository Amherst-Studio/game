#if AMHERST_TESTS
using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The common runner supplies the connections, delayed transport, stages,
        // bandwidth check, leave/rejoin and final teardown.
        int Coop29LawCar(int seat,float reach){
            var at=seat==0?player:coop16Guests[seat].map;
            for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                if(c.on&&c.who==seat&&(c.map-at).sqrMagnitude<=reach*reach)return i;
            }
            return -1;
        }
        void Coop29LawSet(int seat,int stars,bool hide=false){
            var k=Coop29As(seat);
            try{
                if(!k.active)return;
                if(hide){
                    // Remove all eyes but let the real Police30 clock run to zero.
                    Street13PoliceClear();street13Alert=0;street13Spawn=1000;
                }else StreetSetStars(stars);
            }finally{Coop29Back(k);}
        }
        void Coop29LawWitness(int leader,int other){
            var k=Coop29As(leader);
            try{
                if(!k.active)return;
                Heat21ClearFolk();
                var victim=Heat21Person(player+Vector2.right);
                if(victim==null){Coop16Check(false,"victim slot");return;}
                Street13Crime(1,1,victim.id);
                Coop16Check(!Heat21Calling&&street13Stars==0,"victim cannot be sole witness");
                var caller=Heat21Person(player+Vector2.up);
                if(caller==null){Coop16Check(false,"witness slot");return;}
                caller.pinned=false;
                Street13Crime(1,1,victim.id);
                Coop16Check(Heat21Count()==1&&street13Stars==0,"one pending call before stars",Heat21State());
            }finally{Coop29Back(k);}
            Coop16Check(Coop29Stars(other)==0,"innocent bystander");
        }
        bool Coop29LawAsk(int seat,int sub,int id){
            var q=new Coop29Request{seat=seat,sub=sub,index=id};
            bool yes=false;int value=0;
            Coop29AskLaw(q,ref yes,ref value);
            return yes;
        }
        void Coop29LawHold(int first,int second){
            var g=coop16Guests[second];
            var saved=g.map;
            var at=first==0?player:coop16Guests[first].map;
            var f=Heat21Person(at+Vector2.right*2);
            if(f==null){Coop16Check(false,"talk slot");return;}
            int id=f.id&65535;f.pinned=false;f.state=FolkState.Standing;
            try{
                g.map=at;
                Coop16Check(Coop29LawAsk(first,Coop29Hold,id)&&!Coop29LawAsk(second,Coop29Hold,id),"exclusive conversation");
                Coop16Check(Coop29LawAsk(first,Coop29Release,id)&&Coop29LawAsk(second,Coop29Hold,id),"conversation released");
                Coop29ReleaseSeat(second);
                Coop16Check(!Coop29Held(System.Array.IndexOf(folks,f)),"departing talker frees person");
            }finally{g.map=saved;Coop29LawAsk(first,Coop29Release,id);Coop29LawAsk(second,Coop29Release,id);}
        }
        void Coop29LawTrack(){
            var track=new Coop16Track();
            track.Add(1000,1,Vector3.zero,0);track.Add(1100,1.1,Vector3.right*1.5f,0);
            float last=0,jump=0;
            for(int i=0;i<=6;i++){
                track.Sample(1.1+i/60.0,out var p,out _);
                jump=Mathf.Max(jump,Mathf.Abs(p.x-last));last=p.x;
            }
            Coop16Check(last>1.49f&&jump<.6f,"15 m/s police track at 60 fps",jump.ToString());
        }
        IEnumerator Coop29LawProbe(bool lead){
            Coop29LawTrack();
            int first=coop16ServerOn||coop16Duo>0?1:0,second=first+1;
            int leader=Missions13Value("-coop16Lead")=="guest"?second:first;
            if(!coop16ServerOn){
                Coop16OnRoad(coop16Town,Coop16Me*9);
                walking=true;speed=0;lastPose=player;Pose(1);
            }
            yield return Coop16Wait(3);
            yield return Coop16Stage(60);
            if(Coop29Host)Coop29LawWitness(leader,leader==first?second:first);
            if(lead){
                yield return Coop16Until(()=>Heat21Calling,5);
                Coop16Check(coop16Waited,"caller reached the correct screen");
                int id=heat21Calls[0].id&65535;
                bool answered=false;
                if(Heat21Calling)Coop29Ask(Coop29Call,1,id,player,0,(yes,_)=>answered=yes);
                yield return Coop16Until(()=>answered&&!Heat21Calling,5);
                Coop16Check(coop16Waited&&street13Stars==0,"caller talked out of it");
            }
            yield return Coop16Stage(61);
            if(Coop29Host){
                Coop16Check(Coop29Stars(first)==0&&Coop29Stars(second)==0,"neither charged after withdrawal");
                Coop29LawHold(first,second);
                var g=coop16Guests[second];
                int flags=g.flags,seat=g.seat;
                try{
                    if(first==0)walking=false;else coop16Guests[first].flags&=~F16Walking;
                    g.flags=F16Riding;g.seat=first;
                    Coop16Raise(first,1,1);
                    Coop16Check(Coop29Stars(first)==1&&Coop29Stars(second)==1,"driver and rider share crime");
                }finally{
                    g.flags=flags;g.seat=seat;
                    if(first==0)walking=true;else coop16Guests[first].flags|=F16Walking;
                }
                Coop29LawSet(first,0);Coop29LawSet(second,0);
                Coop16Raise(leader,1,1);
                Coop16Check(Coop29Stars(leader)==1&&Coop29Stars(leader==first?second:first)==0,"nearby friend has no stars");
                Coop29LawSet(leader,0);
            }
            yield return Coop16Stage(62);
            if(!coop16ServerOn){
                walking=false;
                Coop16OnRoad(Coop16Me==first?coop16Town:coop16Town+new Vector2(800,0),Coop16Me*8);
            }
            yield return Coop16Wait(4);
            yield return Coop16Stage(63);
            if(Coop29Host){
                Coop16Check(Coop29Keeper(second)!=255,"far crowd assigned");
                if(Coop29Expected==3&&!coop16ServerOn)
                    Coop16Check(Coop29Keeper(1)==Coop29Keeper(2)&&coop29Serials[1]==coop29Serials[2],"both far guests share one keeper");
                Coop29LawSet(first,1);Coop29LawSet(second,2);
                bool a=false,b=false;
                double end=Coop16Now+60;
                while(Coop16Now<end&&!(a&&b)){
                    a|=Coop29LawCar(first,60)>=0;b|=Coop29LawCar(second,60)>=0;
                    yield return null;
                }
                Coop16Check(a&&b,"police arrive within 60 m for both players in 60 s",$"first {a} second {b}");
                int car=Coop29LawCar(second,350);
                Coop29LawSet(first,0);
                Coop16Check(car>=0&&street13Cops[car].on&&street13Cops[car].who==second&&Coop29Stars(second)==2,
                    "clearing first seat keeps second pursuit");
                Coop29LawSet(first,1);
                Coop29LawSet(first,1,true);Coop29LawSet(second,2,true);
            }else if(Coop16Me==first||Coop16Me==second){
                yield return Coop16Until(()=>street13Stars>0,15);
                Coop16Check(coop16Waited&&street13Stars==(Coop16Me==first?1:2),"own star count received",Heat21State());
            }
            yield return Coop16Stage(64,90);
            if(Coop29Host){
                yield return Coop16Until(()=>Coop29Stars(first)==0,26);
                Coop16Check(coop16Waited&&Coop29Stars(second)==2,"one star clears before two");
                yield return Coop16Until(()=>Coop29Stars(second)==0,22);
                Coop16Check(coop16Waited,"second search ends independently");
                Coop29LawSet(first,0);Coop29LawSet(second,0);
            }else if(Coop16Me==first||Coop16Me==second){
                yield return Coop16Until(()=>street13Searching,10);
                Coop16Check(coop16Waited,"host search reaches radar");
                yield return Coop16Until(()=>street13Stars==0,40);
                Coop16Check(coop16Waited,"guest sees escape");
            }
            yield return Coop16Stage(65,60);
            if(coop16ServerOn||coop16Duo>0){
                if(!coop16ServerOn)Coop16OnRoad(coop16Town,Coop16Me*9);
                yield return Coop16Stage(66);
                if(coop16ServerOn){
                    yield return Coop16Until(()=>life21Busy[2]||life21Busy[3]||rage27Stage==Rage27Stage.Chase,300);
                    Coop16Check(coop16Waited,"server starts a quarrel or pursuit in five minutes",life21Why);
                }
                yield return Coop16Stage(67,330);
            }
        }
    }
}
#endif
