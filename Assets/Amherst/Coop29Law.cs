using System;
using UnityEngine;
using Amherst.Net16;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool Coop29Present(int seat)=>Coop29PlayerSeat(seat)&&(seat==Coop16Me||
            coop16Guests[seat].here&&coop16Guests[seat].heard);
        int Coop29Driver(int seat){
            int driver=seat==0?coop16Seat:(coop16Guests[seat].flags&F16Riding)!=0?coop16Guests[seat].seat:-1;
            if(driver<0||driver==seat||!Coop29Present(driver))return seat;
            if(driver==0?coop16Seat>=0:(coop16Guests[driver].flags&(F16Walking|F16Riding|F16Triumph))!=0)return seat;
            return driver;
        }
        int Coop29Stars(int seat)=>seat==0?(coop29Away?coop29Records[0].street13Stars:street13Stars):coop16Guests[seat].stars;
        void Coop29SetStars(int seat,int stars,float heat,Vector2 at){
            if(seat==Coop29Quarry){
                if(stars>0&&street13Stars==0){Police30Fresh();street13LastSeen=at;}
                street13Stars=stars;street13Heat=heat;street13Hidden=0;street13Changed=false;
                return;
            }
            ref var r=ref coop29Records[seat];
            if(stars>0&&r.street13Stars==0){
                r.street13LastSeen=at;r.street13Alert=Police30.Dispatch;r.street13Seen=r.street13Searching=false;
                r.police30Earned=r.police30Unseen=r.police30Glimpse=r.street13Spawn=0;
            }
            r.street13Stars=stars;r.street13Heat=heat;r.street13Hidden=0;r.street13Changed=false;
            if(seat>0){coop16Guests[seat].stars=stars;coop16Heat[seat]=heat;}
        }
        void Coop16Raise(int seat,float weight,float least){
            if(!Coop29Present(seat))return;
            float old=seat==Coop29Quarry?street13Heat:seat==0?coop29Records[0].street13Heat:coop16Heat[seat];
            float heat=Mathf.Min(5.5f,Mathf.Max(old+weight,least));
            int stars=Mathf.Min(5,Mathf.FloorToInt(heat));
            Vector2 at=seat==0?Coop29Home:coop16Guests[seat].map;
            Coop29SetStars(seat,stars,heat,at);
        }
        // Fight30 and Factions28 still pass the guest's exact map point.
        void Coop16Raise(Vector2 at,float weight,float least){
            int seat=coop16PoliceFor;
            if(seat<0&&coop16Client&&at.Equals(player))seat=Coop16Me;
            if(seat<0)for(int i=1;i<coop16Guests.Length;i++)
                if(Coop29Present(i)&&coop16Guests[i].map.Equals(at)){seat=i;break;}
            if(seat<0)return;
            if(coop16Client){Coop29SendCrime(seat,weight,least,-1,true);return;}
            Coop16Raise(seat,weight,least);
        }
        void Coop29SendCrime(int seat,float weight,float least,int victim,bool witnessed){
            var crime=new Coop29Crime{weight=weight,least=least,seat=seat,victim=victim&65535,bits=witnessed?1:0};
            if(witnessed&&weight>0&&Heat21Live&&!Heat21OfficerSees(player))Coop29FindCallers(ref crime);
            var w=Coop16Begin16(C16Crime);crime.Write(w);
            Coop16Send(w);
        }
        bool Coop16Crime(float weight,float least,int victim){
            if(!coop16On)return false;
            int seat=Coop29Actor;
            if(!Coop29Present(seat)||street13Outcome!=0)return true;
            if(coop16Client){
                bool keeper=Coop29OwnCrowd&&coop29Keeper==Coop16Me;
                if(!keeper||Street13Witnessed(player,victim))Coop29SendCrime(seat,weight,least,victim,keeper);
            }else if(seat>0&&Coop29Keeper(seat)!=255&&!Heat21OfficerSees(player)){
                Coop29AskWitness(new Coop29Crime{weight=weight,least=least,seat=seat,victim=victim&65535});
            }else if(Street13Witnessed(player,victim)&&!Heat21Report(weight,least,victim))Coop16Raise(seat,weight,least);
            return true;
        }
        void Coop29AskWitness(in Coop29Crime crime){
            int keeper=Coop29Keeper(crime.seat);
            if(!Coop29IsKeeper(keeper))return;
            var w=Coop16Begin16(C16Crime);crime.Write(w);coop16.Send(keeper,w.Data,w.Length,true);
        }
        partial void Coop29HearCrime(int from,in Coop29Crime crime){
            int seat=crime.seat;
            if(!Coop29Present(seat))return;
            bool keeper=Coop29IsKeeper(from)&&Coop29Keeper(seat)==from;
            bool scene=false;
            if(!coop16Client&&crime.bits==1&&seat==from)
                foreach(var c in coop29Scenes)if(c.LedBy(seat,Coop16Now)){scene=true;break;}
            if(crime.bits!=0&&!keeper&&!scene)return;
            if(coop16Client&&(!Coop29OwnCrowd||!Coop29InGroup(seat)))return;
            var kept=Coop29As(seat);
            try{
                if(!kept.active||street13Outcome!=0)return;
                int victim=crime.victim==65535?-1:crime.victim;
                if(crime.callers!=0){
                    if(!keeper||crime.serial!=coop29Serials[seat])return;
                    if(!Heat21OfficerSees(player)){Coop29PhoneReport(crime);return;}
                }
                // A distant crowd keeper may be the only witness to the shot.
                if(keeper&&crime.bits!=0&&crime.weight==0&&crime.least==Guns27ShotStars&&victim==-1)Guns27Raise(Guns27ShotStars);
                else if(crime.bits!=0)Coop16Raise(seat,crime.weight,crime.least);
                else Coop16Crime(crime.weight,crime.least,victim);
            }finally{Coop29Back(kept);}
        }
        void Coop16Cleared(){
            if(!coop16On||!coop16Client||coop29Away)return;
            Coop29SendOutcome(0);
        }
        // A guest says it when the knock-out begins: the stars are only cleared 1.6 s later.
        void Coop16KnockedOut(){
            if(!coop16On||!coop16Client)return;
            Coop29SendOutcome(coop29FriendDown?3:1);coop29FriendDown=false;
        }
        // The one the mission's stars were set on is being taken away: the engine hears it (Missions13Sense),
        // and no retry until the fade is surely over.
        void Coop16Taken(int id){
            // During the fade nobody works this chase (the host's own stands still the same way).
            coop29OutUntil[id]=Coop16Now+Street13OutcomeTime;
            if(id!=missions13HotGuest)return;
            heist29Taken=true;heist29RetryAt=Time.unscaledTime+Street13OutcomeTime+.7f;
        }
        readonly int[] coop29Quota=new int[Net16Session.MaxPeers],coop29Need=new int[Net16Session.MaxPeers];
        readonly double[] coop29OutUntil=new double[Net16Session.MaxPeers];
        // Not merely lying on the ground: a guest a car has knocked over keeps the police, as the host does.
        bool Coop29OutOfChase(int seat)=>seat==0?aboard14||rooms19Room!=null||street13Outcome!=0:
            (coop16Guests[seat].flags&F16Indoors)!=0||Coop16Now<coop29OutUntil[seat];
        void Coop29ClearGuest(int seat){
            var k=Coop29As(seat);
            try{if(k.active)StreetSetStars(0);}
            finally{Coop29Back(k);}
            Street13PoliceClear(seat);
        }
        void Coop16ChaseOver(){
            for(int i=1;i<coop16Guests.Length;i++)Street13PoliceClear(i);
            coop16Chasing=false;
        }
        // One car each before reinforcements. Patrols only use spare cars.
        void Coop29Allocate(){
            Array.Clear(coop29Quota,0,coop29Quota.Length);
            int left=Street13CopCount;
            for(int i=0;i<coop29Need.Length;i++){
                coop29Need[i]=0;
                if(!Coop29Present(i))continue;
                if(Coop29OutOfChase(i))continue;
                int stars=Coop29Stars(i);
                coop29Need[i]=stars>0?Police30.Cars[stars]:(i==0?heat21Circle:coop29Records[i].heat21Circle)?-1:0;
            }
            for(int pass=1;pass<=Street13CopCount&&left>0;pass++)
                for(int i=0;i<coop29Quota.Length&&left>0;i++)if(coop29Need[i]>=pass){coop29Quota[i]++;left--;}
            for(int i=0;i<coop29Quota.Length&&left>0;i++)if(coop29Need[i]<0){coop29Quota[i]=1;left--;}
            for(int i=0;i<coop29Quota.Length;i++){
                int count=0;
                foreach(var c in street13Cops)if(c.on&&c.who==i)count++;
                while(count>coop29Quota[i]){
                    int last=-1;float far=-1;
                    var at=i==0?player:coop16Guests[i].map;
                    for(int j=0;j<street13Cops.Length;j++){
                        var c=street13Cops[j];
                        if(!c.on||c.who!=i)continue;
                        float d=Collide16Wrecked(j)||Wreck31Dead(Wreck31Police(j))?float.MaxValue:(c.map-at).sqrMagnitude;
                        if(d>far){far=d;last=j;}
                    }
                    if(last<0)break;
                    Coop29Retire(last);count--;
                }
            }
        }
        void Coop16Police(float dt){
            Coop29Allocate();
            coop16Chasing=Coop16GuestWanted();
            for(int i=0;i<coop16Guests.Length;i++){
                if(!Coop29Present(i)){
                    RetireHeli73(i,dt);continue;
                }
                if(Coop29OutOfChase(i)&&!(i==0?rooms19Room!=null:(coop16Guests[i].flags&F16Indoors)!=0)){
                    RetireHeli73(i,dt);continue;
                }
                if(i==0){Street13PoliceTick(dt);if(street13Outcome==0)Heat21Tick(dt);continue;}
                var k=Coop29As(i);
                try{
                    if(!k.active)continue;
                    Street13PoliceTick(dt);
                    if(street13Outcome==0)Heat21Tick(dt);
                }finally{Coop29Back(k);}
            }
            SendDogs81();
        }
        int coop29LifeSeat;
        partial void Coop29LawTick(float dt){
            if(!street13On||dt<=0)return;
            Coop29CrowdTick(dt);
            if(coop16ServerOn){
                // Coop16ServerPolice runs the same chase loop once after traffic.
                for(int i=1;i<coop16Guests.Length;i++){
                    coop29LifeSeat=coop29LifeSeat%(coop16Guests.Length-1)+1;
                    if(!Coop29Present(coop29LifeSeat))continue;
                    var k=Coop29As(coop29LifeSeat);
                    try{if(k.active){if(Life21On)Life21Tick(dt);Rage27Tick(dt);}}
                    finally{Coop29Back(k);}
                    break;
                }
                return;
            }
            if(coop16Client){
                Coop29PoliceSample(dt);
                SampleAir73(dt);
                Coop29Sight();
                if(heat21On&&street13Outcome==0&&!aboard14)Heat21Keys(dt);
            }else Coop16Police(dt);
            Street13PoliceSubmit();
        }
        bool Coop16GuestWanted(){
            for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(g.here&&g.heard&&g.stars>0&&(g.flags&F16Indoors)==0)return true;
            }
            return false;
        }
        // Harm meant for the guest the police are after.
        bool Coop16Harm(float amount){
            if(!coop29Away)return false;
            var w=Coop16Begin16(C16Hurt);
            new Coop29Hurt{seat=coop16PoliceFor,amount=amount,by=255,how=6}.Write(w);
            coop16.Send(coop16Client?0:coop16PoliceFor,w.Data,w.Length,true);
            return true;
        }
        bool Coop16Arrested(int outcome){
            if(!coop29Away||outcome!=2)return false;
            var g=coop16Guests[coop16PoliceFor];
            var w=Coop16Begin16(C16Arrest);new Coop29Arrest{bits=heat21Gave?1:0}.Write(w);coop16.Send(coop16PoliceFor,w.Data,w.Length,true);
            Coop16Taken(coop16PoliceFor);
            Heat21Set(0);street13Stars=g.stars=0;street13Heat=coop16Heat[coop16PoliceFor]=0;Street13PoliceClear();
            return true;
        }
        Coop29Heat Coop29HeatOf(in Coop29Record r){
            var h=new Coop29Heat{
                bits=(r.heat21Tracked&&!r.heat21Sighted?1:0)|(r.heat21LookTrue?2:0)|(r.heat21CarTrue?4:0)|(r.heat21Circle?8:0),
                x=r.heat21CircleAt.x,y=r.heat21CircleAt.y,radius=(int)Heat21CircleRadius,
                status=16|(r.heat21Tracked?1:0)|(r.street13Seen?2:0)|(r.street13Searching?4:0)|(r.heat21Give==2?8:0),
                lastX=r.street13LastSeen.x,lastY=r.street13LastSeen.y
            };
            for(int i=0;i<2;i++){
                var call=i==0?r.call0:r.call1;
                if(!call.on)continue;
                int clock=Mathf.RoundToInt(call.clock*10);
                if(h.n++==0){h.id0=call.id&65535;h.clock0=clock;}else{h.id1=call.id&65535;h.clock1=clock;}
            }
            return h;
        }
        int heat132Caller=-1,heat132Other=-1;   // on the phone about me, says the host
        partial void Coop29HearHeat(in Coop29Heat h){
            heat132Caller=h.n>0?h.id0:-1;heat132Other=h.n>1?h.id1:-1;
            heat21Tracked=(h.status&1)!=0;heat21Sighted=(h.bits&1)==0;
            heat21LookTrue=heat21LookKnown=(h.bits&2)!=0;heat21CarTrue=heat21CarKnown=(h.bits&4)!=0;
            heat21Circle=(h.bits&8)!=0;heat21CircleAt=new Vector2(h.x,h.y);
            street13Seen=(h.status&2)!=0;street13Searching=(h.status&4)!=0;
            street13LastSeen=new Vector2(h.lastX,h.lastY);
            if((h.status&8)!=0){
                if(heat21Give!=2){heat21Give=2;heat21GiveClock=0;heat21Mash=0;}
            }else if(heat21Give==2)heat21Give=0;
            for(int i=0;i<2;i++){
                heat21Calls[i]=default;
                if(i>=h.n)continue;
                int slot=Coop29FolkSlot(i==0?h.id0:h.id1);
                if(slot<0)continue;
                var f=folks[slot];
                heat21Calls[i]=new Heat21Call{on=true,slot=slot,id=f.id,map=f.map,clock=(i==0?h.clock0:h.clock1)*.1f};
            }
        }
        Coop29Say coop29Line;
        double coop29LineUntil,coop29LineAt;
        bool Coop29Speak(int speaker,int index,Vector2 at,string text,float seconds,bool conversation76=false,bool Face315Partner=false){
            if(!coop16On||Coop16Now<coop29LineAt)return false;
            coop29LineAt=Coop16Now+.5;
            var say=new Coop29Say{speaker=speaker,index=index&65535,text=text,tenths=Mathf.RoundToInt(seconds*10)};
            if(speaker==1)say.Face315Audience=Face315Partner?coop16Guests.Length+1:Face315Audience(index,at,conversation76);
            if(coop16Client){
                if(coop29Keeper!=Coop16Me)return false;
                var w=Coop16Begin16(C29Say);say.Write(w);Coop16Send(w);
            }else Coop29ShareLine(say,at);
            if(!coop16ServerOn&&(at-Coop29Home).sqrMagnitude<=40*40)Coop29ShowLine(say,conversation76);
            return true;
        }
        void Coop29ShareLine(in Coop29Say say,Vector2 at){
            var w=Coop16Begin16(C29Say);say.Write(w);
            for(int i=1;i<coop16Guests.Length;i++)
                if(Coop29Present(i)&&(say.speaker!=1||Coop29Keeper(i)==255)&&(at-coop16Guests[i].map).sqrMagnitude<=40*40)
                    coop16.Send(i,w.Data,w.Length,true);
        }
        partial void Coop29HearSay(int from,in Coop29Say say){
            if(coop16Client){Coop29ShowLine(say);return;}
            if(say.speaker!=1||!Coop16MayPassOn(from,Coop29Channel.News))return;
            var w=Coop16Begin16(C29Say);say.Write(w);
            for(int i=1;i<coop16Guests.Length;i++)if(i!=from&&Coop29Keeper(i)==from)coop16.Send(i,w.Data,w.Length,true);
        }
        void Coop29ShowLine(in Coop29Say say,bool conversation76=false){
            if(coop29Line.speaker==1&&Coop16Now<coop29LineUntil)Face127Stop(coop29Line.text);
            coop29Line=say;coop29LineUntil=Coop16Now+say.tenths*.1;
            int slot=say.speaker==1?Coop29FolkSlot(say.index):-1;
            if(slot<0)return;
            var line=Voice76.Find76(say.text,Cast76(folks[slot]));
            int listener=say.Face315Audience==coop16Guests.Length+1?-2:say.Face315Audience-1;
            float duration=Speak76(slot,line,listener);
            if(duration>0){
                coop29LineUntil=0;
                if(!conversation76)RememberBubble76(slot,line,duration);
            }else Face127Say(~folks[slot].id,null,default,say.text,line?.group,duration:say.tenths*.1f,Face315Seat:listener);
        }
        internal bool Coop29Bubble(out Vector3 head,out string words,out float fade){
            head=default;words=coop29Line.text;fade=0;
            if((!coop16On&&coop29Line.speaker!=2)||words==null||mutedView22||Coop16Now>=coop29LineUntil)return false;
            Vector2 at;
            if(coop29Line.speaker==1){
                int slot=Coop29FolkSlot(coop29Line.index);
                if(slot<0||!Talk16ReadHead(slot,folks[slot].id,out head,out at))return false;
            }else if(coop29Line.speaker==3){
                var g=coop16Guests[coop29Line.index];
                if(g==null||!g.here||!g.heard)return false;
                at=g.map;head=g.rig?.head?g.rig.head.position+Vector3.up*.34f:data.World(at,1.95f);
            }else if(coop29Line.speaker==2){
                var o=street13Officers[coop29Line.index];
                if(o==null||!o.on||o.rag!=null||o.guns27Dead)return false;
                at=o.map;head=o.rig.head.position+Vector3.up*.34f;
            }else return false;
            fade=Mathf.Clamp01((float)(coop29LineUntil-Coop16Now)*4);
            return (at-player).sqrMagnitude<=40*40;
        }
    }
}
