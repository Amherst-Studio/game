#if AMHERST_TESTS
using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The common runner supplies the connections, delayed transport, stages,
        // bandwidth check, leave/rejoin and final teardown.
        static bool heat132Late;     // the crowd arrives before the first word of the police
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
        IEnumerator Coop29LawPhoto(string name){
            if(walker==null)yield break;
            yield return Coop29Photo(name,walker.position+Vector3.up,new Vector3(9,6,9));
        }
        // A guest far away: the streets round them are lived in, an arrest and the clinic work, and the
        // other player's stars stay through both.
        IEnumerator Coop29LawFar(int first,int second){
            yield return Coop16Stage(70,60);
            if(!coop16ServerOn&&Coop16Me==second){
                var was=new Vector2[folks.Length];var ids=new int[folks.Length];
                for(int i=0;i<folks.Length;i++){was[i]=folks[i].map;ids[i]=folks[i].alive?folks[i].id:-1;}
                yield return Coop16Wait(6);
                int near=0,moved=0;
                for(int i=0;i<folks.Length;i++){
                    var f=folks[i];
                    if(!f.alive||(f.map-player).sqrMagnitude>90*90)continue;
                    near++;if(f.id==ids[i]&&(f.map-was[i]).sqrMagnitude>1)moved++;
                }
                Coop16Check(near>0&&moved>0,"people near the far player go on living",$"near {near} moved {moved}");
                yield return Coop29LawPhoto("law-far-people");
            }
            yield return Coop16Stage(71,60);
            for(int outcome=2;outcome>0;outcome--){
                int arrests=street13Arrests,knocks=street13KnockOuts;
                if(Coop29Host){
                    Coop29LawSet(first,1);Coop29LawSet(second,1);
                }else if(Coop16Me==second){
                    yield return Coop16Until(()=>street13Stars==1,10);
                }
                yield return Coop16Stage(outcome==2?72:74,60);
                if(Coop29Host){
                    var k=Coop29As(second);
                    try{if(k.active){if(outcome==2)Street13Begin(2);else Street13Hurt(1000);}}
                    finally{Coop29Back(k);}
                    yield return Coop16Until(()=>Coop29Stars(second)==0,8);
                    Coop16Check(coop16Waited&&Coop29Stars(first)==1,
                        (outcome==2?"arrest":"knock-out")+" of one player leaves the other wanted");
                }else if(Coop16Me==second){
                    yield return Coop16Until(()=>outcome==2?street13Arrests>arrests:street13KnockOuts>knocks,8);
                    Coop16Check(coop16Waited,outcome==2?"guest is arrested":"guest goes to the clinic");
                    yield return Coop16Wait(2);
                    yield return Coop29LawPhoto(outcome==2?"law-arrest":"law-clinic");
                    yield return Coop16Until(()=>street13Outcome==0,8);
                    Coop16Check(coop16Waited&&street13Stars==0&&walking,"guest is back on foot and free");
                }
                yield return Coop16Stage(outcome==2?73:75,60);
                if(Coop29Host){Coop29LawSet(first,0);Coop29LawSet(second,0);}
            }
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
                    Coop16Check(Coop29Stars(first)==1&&Coop29Stars(second)==0,"a passenger is not wanted for the driver");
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
                yield return Coop16Until(()=>{
                    a|=Coop29LawCar(first,60)>=0;b|=Coop29LawCar(second,60)>=0;
                    return a&&b;
                },60);
                Coop16Check(a&&b,"police arrive within 60 m for both players in 60 s",$"first {a} second {b}");
                // All in one frame: the next packet would put the flags back.
                var lying=coop16Guests[second];int stood=lying.flags,had=0,has=0;
                foreach(var c in street13Cops)if(c.on&&c.who==second)had++;
                lying.flags|=F16Down;Coop29Allocate();lying.flags=stood;
                foreach(var c in street13Cops)if(c.on&&c.who==second)has++;
                Coop16Check(had>0&&has==had,"police stay with a guest who is knocked over",$"before {had} after {has}");
                int car=Coop29LawCar(second,350);
                Coop29LawSet(first,0);
                Coop16Check(car>=0&&street13Cops[car].on&&street13Cops[car].who==second&&Coop29Stars(second)==2,
                    "clearing first seat keeps second pursuit");
                Coop29LawSet(first,1);
                Coop29LawSet(first,1,true);Coop29LawSet(second,2,true);
            }else if(Coop16Me==first||Coop16Me==second){
                yield return Coop16Until(()=>street13Stars>0,15);
                Coop16Check(coop16Waited&&street13Stars==(Coop16Me==first?1:2),"own star count received",Heat21State());
                yield return Coop29LawPhoto("law-wanted");
            }
            yield return Coop16Stage(64);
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
            if(!coop16ServerOn&&first==0)yield return Coop29LawFar(first,second);
            yield return Coop16Stage(65);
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
