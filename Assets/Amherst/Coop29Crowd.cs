using System;
using UnityEngine;
using Amherst.Net16;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // At most four players. A bit per seat also represents transitive membership.
        readonly int[] coop29Groups=new int[Net16Session.MaxPeers],coop29Links=new int[Net16Session.MaxPeers];
        readonly int[] coop29Components=new int[Net16Session.MaxPeers];
        int coop29Group,coop29Epoch;
        double coop29GroupAt;
        int crowdStamp124;
        bool Coop29InGroup(int seat)=>Coop29Seat(seat)&&(coop29Group&(1<<seat))!=0;
        void Coop29Groups(){
            int far=0,n=coop16Guests.Length;
            for(int i=1;i<n;i++){
                float limit=Coop29Keeper(i)==255?400:330;
                if(Coop29Present(i)&&(coop16Guests[i].map-player).sqrMagnitude>limit*limit)far|=1<<i;
            }
            for(int i=1;i<n;i++){
                int links=0;
                if((far&1<<i)!=0)for(int j=1;j<n;j++){
                    if((far&1<<j)==0)continue;
                    float limit=(coop29Links[i]&1<<j)!=0?400:350;
                    if((coop16Guests[i].map-coop16Guests[j].map).sqrMagnitude<limit*limit)links|=1<<j;
                }
                coop29Components[i]=coop29Links[i]=links;
            }
            for(int k=1;k<n;k++)for(int i=1;i<n;i++)
                if((coop29Components[i]&1<<k)!=0)coop29Components[i]|=coop29Components[k];
            int done=0;
            for(int i=1;i<n;i++){
                if((done&1<<i)!=0||!Coop29Present(i))continue;
                int group=coop29Components[i],keeper=255;
                if(group!=0){
                    keeper=i;
                    for(int j=i;j<n;j++)if((group&1<<j)!=0&&Coop29Keeper(j)==j){keeper=j;break;}
                }
                int members=group==0?1<<i:group;
                done|=members;
                if(coop29Groups[i]==group&&Coop29Keeper(i)==keeper)continue;
                // A returning group must not reuse a member's current hit token after a wrap.
                int epoch;
                bool used;
                do{
                    epoch=++coop29Epoch&255;used=false;
                    for(int j=i;j<n;j++)if((members&1<<j)!=0&&coop29Serials[j]==epoch)used=true;
                }while(used);
                for(int j=i;j<n;j++)if((members&1<<j)!=0){
                    Coop29ReleaseSeat(j);
                    Coop29FreeFoes(j);
                    if(rage27Guest==coop16Guests[j])Rage27Reset();
                    coop29Groups[j]=group;
                    Coop29AssignKeeper(j,keeper,epoch);
                }
            }
        }
        bool Coop29AcceptCrowd(in Coop29Folk m){
            if(m.keeper!=255&&(m.group&1<<Coop16Me)==0)return false;
            // Only the host clock spans keepers. The keeper's stamp still dates hit tests.
            bool same=coop16FolkHeard&&m.serial==coop29Serial&&m.keeper==coop29Keeper&&m.group==coop29Group;
            if(coop16FolkHeard&&!Coop16Newer(m.hostStamp124,crowdStamp124))return same&&m.hostStamp124==crowdStamp124;
            crowdStamp124=m.hostStamp124;
            if(same)return true;
            coop29Serial=m.serial;coop29Keeper=m.keeper;coop29Group=m.group;
            coop16FolkStamp=-1;
            foreach(var t in coop16FolkTracks)t.Clear();
            for(int i=0;i<coop16Guests.Length;i++){
                Coop29AssignKeeper(i,Coop29InGroup(i)?m.keeper:255,Coop29InGroup(i)?m.serial:0);
                Coop29ReleaseSeat(i);
            }
            Coop29FreeFoes(-1);Rage27Reset();
            if(folkReady)foreach(var f in folks)if(f.alive&&f.life21!=0&&!Factions28Member(f))f.Life21Fresh();
            return true;
        }
        partial void Coop29HearKeeper(int from,in Coop29Folk folk){
            if(folk.local||folk.keeper!=from||folk.serial!=coop29Serials[from]||folk.group!=coop29Groups[from])return;
            var w=Coop16Begin16(C16Folk);folk.Write(w,Coop16Stamp);
            for(int i=1;i<coop16Guests.Length;i++)
                if(i!=from&&Coop29Keeper(i)==from&&Coop29Present(i))coop16.Send(i,w.Data,w.Length,false);
        }
        int Coop29FolkSlot(int id){
            if(folkReady)for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(f.alive&&(f.id&65535)==id&&!Factions28Member(f))return i;
            }
            return -1;
        }
        struct Coop29Conversation {public int slot,id;public double until;}
        readonly Coop29Conversation[] coop29Held=new Coop29Conversation[Net16Session.MaxPeers];
        int coop29Talking=-1;
        bool Coop29Held(int slot){
            foreach(var h in coop29Held)if(h.until>0&&h.slot==slot&&folks[slot].id==h.id)return true;
            return false;
        }
        bool Coop29HoldStep(int slot,Folk f,float dt){
            for(int i=0;i<coop29Held.Length;i++){
                var h=coop29Held[i];
                if(h.until<=0||h.slot!=slot||h.id!=f.id)continue;
                var at=i==Coop16Me?player:coop16Guests[i].map;
                f.vel=default;f.pace=0;f.clock+=dt;
                f.heading=FolkTurn(f.heading,Heading(at-f.map),4*dt);
                return true;
            }
            return false;
        }
        void Coop29ReleaseSeat(int seat){
            coop29Held[seat]=default;
            for(int j=seat*2;j<seat*2+2;j++){Coop29Unpin(coop29Phones[j]);coop29Phones[j]=default;}
            for(int sub=Coop29Call;sub<=Coop29Insult;sub++){
                if(!Coop29CrowdAsk(sub))continue;
                int slot=seat*Coop29AskCount+sub-1;
                coop29Answers[slot]=default;
                ref var waiting=ref coop29Forward[slot];
                if(waiting.sub==0)continue;
                var no=waiting;waiting=default;no.answer=true;no.yes=false;
                if(coop16On&&Coop29Host&&Coop29Present(seat))Coop29Reply(no);
            }
        }
        void Coop29CrowdTick(float dt){
            if(coop16Client)Coop29PhoneTick(dt);
            if(Coop29Host&&Coop16Now>=coop29GroupAt){coop29GroupAt=Coop16Now+.1;Coop29Groups();}
            for(int i=0;i<coop29Held.Length;i++){
                var h=coop29Held[i];
                if(h.until<=0)continue;
                var f=folks[h.slot];
                if(!Coop29Present(i)||!f.alive||f.id!=h.id||f.rag!=null||f.flee>0||Guns27Dead(f)||
                    Coop16Now>=h.until||(f.map-(i==Coop16Me?player:coop16Guests[i].map)).sqrMagnitude>36)
                    coop29Held[i]=default;
            }
            if(coop29Talking>=0&&(current22.scene==null||current22.a>=FolkCapacity||
                (folks[current22.a].id&65535)!=coop29Talking)){
                if(Coop29Ask(Coop29Release,1,coop29Talking,player,0,null))coop29Talking=-1;
            }
        }
        readonly Coop29Request[] coop29Forward=new Coop29Request[Net16Session.MaxPeers*Coop29AskCount];
        bool Coop29RouteAsk(Coop29Request q){
            if(!Coop29CrowdAsk(q.sub))return false;
            if(coop16Client){
                if(q.serial==coop29Serial&&Coop29OwnCrowd&&Coop29InGroup(q.seat))return false;
                q.answer=true;Coop29Reply(q);return true;
            }
            int keeper=Coop29Keeper(q.seat);
            if(q.serial!=coop29Serials[q.seat]){q.answer=true;Coop29Reply(q);return true;}
            if(keeper==255)return false;
            int slot=q.seat*Coop29AskCount+q.sub-1;
            var old=coop29Answers[slot];
            if(old.answer&&old.seq==q.seq&&old.serial==q.serial){Coop29Reply(old);return true;}
            coop29Forward[slot]=q;
            var w=Coop16Begin16(C29Ask);q.Write(w);coop16.Send(keeper,w.Data,w.Length,true);return true;
        }
        void Coop29KeeperReply(Coop29Request reply){
            if(reply.sub==Coop29Call&&reply.yes&&reply.value>0&&reply.value<=65536){
                Coop29StopCalling(reply.seat,reply.value-1);return;
            }
            int slot=reply.seat*Coop29AskCount+reply.sub-1;
            var q=coop29Forward[slot];
            if(q.sub==0||q.seq!=reply.seq||q.serial!=reply.serial)return;
            coop29Forward[slot]=default;
            if(reply.yes&&reply.sub==Coop29Call)Coop29StopCalling(q.seat,q.index);
            coop29Answers[slot]=reply;Coop29Reply(reply);
        }
        partial void Coop29AskLaw(in Coop29Request q,ref bool yes,ref int value){
            int seat=q.seat;
            if(!Coop29Present(seat))return;
            var k=Coop29As(seat);
            try{
                if(!k.active)return;
                ref var h=ref coop29Held[seat];
                if(q.sub==Coop29Release){
                    if(h.until>0&&(h.id&65535)==q.index)h=default;
                    yes=true;return;
                }
                if(street13Outcome!=0)return;
                if(q.sub==Coop29GiveUp){
                    if(Heat21MayGive&&Heat21OfficerNear()){heat21Give=2;heat21GiveClock=0;heat21Mash=0;yes=true;}
                    return;
                }
                if(q.sub==Coop29Escape){
                    if(q.kind==1){yes=Respray124Guest(q,out value);return;}
                    if(heat21Give==2){Heat21BreakFree();yes=true;}
                    return;
                }
                int slot=Coop29FolkSlot(q.index);
                if(slot<0||!Coop29OwnCrowd)return;
                var f=folks[slot];float d=(f.map-player).sqrMagnitude;
                if(f.rag!=null||f.coop29Down>0||Guns27Dead(f))return;
                if(q.sub==Coop29Call){
                    if(Feet13&&d<=Heat21TalkReach*Heat21TalkReach){
                        if(coop16Client)yes=Coop29RemoteCall(seat,q.index);
                        else for(int i=0;i<2;i++)if(heat21Calls[i].on&&heat21Calls[i].id==f.id){Heat21TalkOut(i);yes=true;break;}
                    }
                    return;
                }
                if(f.pinned||f.flee>0||d>36||!TalkBody22(slot,out _,out _))return;
                bool mine=h.until>0&&h.slot==slot&&h.id==f.id;
                if(!mine&&Coop29Held(slot))return;
                if(q.sub==Coop29Hold&&d<=9){
                    if(mine&&q.value is 1 or 2){
                        React76(slot,q.value==1?"people.greet.calm":"people.insult.angry");
                        yes=true;return;
                    }
                    h=new Coop29Conversation{slot=slot,id=f.id,until=Coop16Now+90};yes=true;
                }else if(q.sub==Coop29Insult){
                    h=default;Coop29Confront(slot,Mathf.Clamp(q.value,-4,3));yes=true;
                }
            }finally{Coop29Back(k);}
        }
        partial void Coop29LawBegin(bool client){
            coop29Group=coop29Epoch=coop29LifeSeat=0;coop29GroupAt=coop29SightAt=0;
            coop29CarsClear=coop29MenClear=0;
            Array.Fill(coop29Description,-1);
            Array.Clear(coop29OutUntil,0,coop29OutUntil.Length);
            for(int i=0;i<coop29CarsTrack.Length;i++)(coop29CarsTrack[i]??=new Coop16Track()).Clear();
            for(int i=0;i<coop29MenTrack.Length;i++)(coop29MenTrack[i]??=new Coop16Track()).Clear();
            if(client){Street13PoliceClear(-1);Heat21Set(0);street13Stars=0;street13Heat=0;}
        }
        partial void Coop29LawJoined(int seat){coop29Description[seat]=-1;}
        partial void Coop29LawGone(int seat){
            net124Routes[seat]=default;
            if(!coop16Client&&net124Keeper==seat)EndRound22(rounds22[2]);
            Coop29ClearGuest(seat);Coop29ReleaseSeat(seat);
            coop29Description[seat]=-1;coop29Groups[seat]=coop29Links[seat]=0;coop29OutUntil[seat]=0;
            if(rage27Guest==coop16Guests[seat])Rage27Reset();
            coop29GroupAt=0;
        }
        partial void Coop29LawEnd(bool guest){
            for(int i=1;i<coop29Records.Length;i++){
                var r=coop29Records[i];
                Coop29Unpin(r.call0);Coop29Unpin(r.call1);
            }
            Array.Clear(coop29Phones,0,coop29Phones.Length);
            Array.Clear(coop29Held,0,coop29Held.Length);Array.Clear(coop29Forward,0,coop29Forward.Length);
            Array.Clear(coop29Groups,0,coop29Groups.Length);Array.Clear(coop29Links,0,coop29Links.Length);
            coop29Talking=-1;coop29Group=0;coop29Line=default;coop29LineUntil=coop29LineAt=0;
            if(guest){Street13PoliceClear(-1);Heat21Set(0);}
        }
        void Coop29Unpin(in Heat21Call call){
            if(!call.on)return;
            var f=Heat21Caller(call);
            if(f!=null&&f.act==Doing.Phone)f.pinned=false;
        }
    }
}
