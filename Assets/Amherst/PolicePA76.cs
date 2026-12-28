using Amherst.Net16;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        struct PatrolState76
        {
            internal bool seen,searching,losing,arrest,foot,weapon,surrounded,person,car,wrong,reckless,crowd;
            internal float speed,elapsed;
            internal int orders;
        }
        // A pursuit belongs to the driver. Changing the lead car must not restart the warnings.
        struct PatrolClock76
        {
            internal int orders,stars,speaker,source;
            internal float first,next,air,radio,scan,until,personUntil,carUntil,crowdScan,clear;
            internal Vector2 last;
            internal string group;
            internal bool foot,crowd;
        }
        readonly PatrolClock76[] patrolClocks76=new PatrolClock76[Net16Session.MaxPeers];
        int patrolSerial76,patrolMouth76,cabinDriver76=-1;
        float patrolGain76=1;
        readonly float[] cabinNext76=new float[Net16Session.MaxPeers];
        readonly int[] cabinStars76=new int[Net16Session.MaxPeers];

        static string PatrolGroup76(in PatrolState76 s){
            if(s.arrest)return null;
            if(!s.seen)return s.searching?"police.pa.search.tense":s.losing?"police.pa.losing.tense":null;
            if(s.foot&&s.weapon)return "police.pa.weapon.angry";
            if(s.surrounded)return "police.pa.surrounded.commanding";
            if(s.foot)return s.speed>2?"police.pa.run.commanding":"police.pa.hands.commanding";
            if(s.person)return "police.pa.person.angry";
            if(s.car)return "police.pa.car.tense";
            if(s.speed<.8f)return "police.pa.stopped.commanding";
            if(s.crowd)return "police.pa.crowd.tense";
            if(s.wrong)return "police.pa.wrong.tense";
            if(s.reckless)return "police.pa.reckless.angry";
            if(s.orders==0)return "police.pa.first.commanding";
            if(s.elapsed<8)return null;
            return s.orders==1?"police.pa.ignored.annoyed":"police.pa.last.angry";
        }
        static string AirGroup76(bool seeing,bool searching,bool foot)=>
            seeing?(foot?"police.air.foot.commanding":"police.air.driver.commanding"):searching?"police.air.search.tense":null;
        static string RadioGroup76(int stars)=>stars switch{
            0=>"police.radio.cabin.calm",1=>"police.radio.one.calm",2=>"police.radio.two.annoyed",
            3=>"police.radio.three.tense",4=>"police.radio.four.tense",5=>"police.radio.five.afraid",_=>null
        };
        // Leave time for a missed sight check before the 14-second limit.
        static float PatrolDelay76(int serial)=>7.25f+5.5f*Valley.Hash01(serial,76);
        static bool PatrolDue76(float now,float next,bool speaking,bool arrest)=>now>=next&&!speaking&&!arrest;

        void PatrolImpact76(int seat,bool person){
            if(coop16Client||(uint)seat>=patrolClocks76.Length)return;
            ref var clock=ref patrolClocks76[seat];
            if(person)clock.personUntil=Valley.Time+2.5f;
            else clock.carUntil=Valley.Time+2.5f;
        }
        bool PatrolOccupied76(int i){
            var c=street13Cops[i];
            return c!=null&&c.on&&c.who==Coop29Quarry&&collide16Slot[i]==0&&!Police30Empty(i);
        }
        int DispatchCar76(){
            int best=-1;
            float distance=140*140;
            for(int i=0;i<street13Cops.Length;i++){
                if(!PatrolOccupied76(i))continue;
                float d=(street13Cops[i].map-player).sqrMagnitude;
                if(d>=distance)continue;
                best=i;distance=d;
            }
            return best;
        }
        Vector3 AirPosition76()=>fleet73[Coop29Quarry].pos73;
        bool Cuffing76(){
            // Both the surrender and ordinary arrest clocks last two seconds.
            if(heat21Give!=0||street13Outcome!=0)return true;
            if(!Feet13)return false;
            foreach(var o in street13Officers)
                if(o!=null&&o.on&&street13Cops[o.cop].who==Coop29Quarry&&!o.guns27Dead&&o.rag==null&&o.coop29Down<=0&&
                    (o.arrest>0||(o.map-player).sqrMagnitude<4))return true;
            return false;
        }
        bool Boxed76(int car){
            Vector2 side=street13Cops[car].map-player;
            if(side.sqrMagnitude>25*25)return false;
            for(int i=0;i<street13Cops.Length;i++){
                if(i==car||!PatrolOccupied76(i))continue;
                var other=street13Cops[i].map-player;
                float dot=Vector2.Dot(side,other);
                if(other.sqrMagnitude<25*25&&dot<0&&dot*dot>.25f*side.sqrMagnitude*other.sqrMagnitude&&
                    Coop29Clear(Coop29Quarry,3,i))return true;
            }
            return false;
        }
        bool CrowdAhead76(Vector2 ahead){
            if(!folkReady)return false;
            int count=0;
            foreach(var f in folks){
                if(!f.alive||f.rag!=null||f.coop29Down>0||Guns27Dead(f))continue;
                var gap=f.map-player;
                float along=Vector2.Dot(gap,ahead);
                if(along>0&&along<38&&gap.sqrMagnitude-along*along<16&&++count>=2)return true;
            }
            return false;
        }
        PatrolState76 PatrolRead76(int car,ref PatrolClock76 clock,float now){
            bool foot=Feet13;
            var s=new PatrolState76{
                seen=street13Seen,searching=street13Searching,losing=street13Alert<=0&&police30Unseen>=.5f,
                foot=foot,weapon=foot&&(Guns27Out||street13Bat||Knife20Drawn),
                speed=foot&&!coop29Away?m10Speed:Mathf.Abs(Pace13),orders=clock.orders,elapsed=now-clock.first
            };
            if(!s.seen)return s;
            s.surrounded=s.speed<5&&Boxed76(car);
            if(foot)return s;
            s.person=now<clock.personUntil;s.car=now<clock.carUntil;
            foreach(var c in street13Cops)
                if(c!=null&&c.on&&c.who==Coop29Quarry&&c.rammed>0)s.car=true;
            if(s.speed<4)return s;
            Vector2 ahead=Direction(heading)*Mathf.Sign(Pace13);
            // Only a crowd warning needs to keep checking the people ahead.
            if(clock.speaker==0||clock.group=="police.pa.crowd.tense"){
                if(now>=clock.crowdScan){
                    clock.crowd=CrowdAhead76(ahead);
                    clock.crowdScan=now+.5f;
                }
                s.crowd=clock.crowd;
            }
            if(RoadNear(player,out var road)&&road.distance<=road.width){
                var axis=Direction(road.heading);
                float along=Vector2.Dot(axis,ahead);
                int only=data.controls.direction[road.id];
                // A passing car across the centerline must be in the opposing lane, not just turning.
                s.wrong=only!=0?along*only<-.7f:road.width>=3&&Mathf.Abs(along)>.85f&&
                    Vector2.Dot(player-road.point,new Vector2(-axis.y,axis.x))*Mathf.Sign(along)<-1.2f;
                s.reckless=s.speed>(road.type<2?22:35);
            }else s.reckless=s.speed>30;
            return s;
        }
        string AirCall76(){
            var h=fleet73[Coop29Quarry];
            return h.active73&&!h.falling73&&!h.wreck73&&!h.leaving73?
                AirGroup76(h.seeing73,h.search73>0,Feet13):null;
        }
        void PatrolStop76(ref PatrolClock76 clock){
            if(clock.speaker!=0&&Valley.Time<clock.until)
                PoliceHush76(clock.speaker,clock.speaker==2100?2100+Coop29Quarry:clock.speaker==2200?2200+clock.source:clock.speaker);
            clock.speaker=0;
        }
        void PatrolTick76(){
            if(coop16Client)return;
            ref var clock=ref patrolClocks76[Coop29Quarry];
            float now=Valley.Time;
            if(street13Stars==0||street13Outcome!=0){
                if(clock.stars!=0){PatrolStop76(ref clock);clock=default;}
                return;
            }
            bool speaking=clock.speaker!=0&&now<clock.until;
            if(clock.scan>now&&!speaking)return;
            bool arrest=Cuffing76();
            if(speaking&&arrest){PatrolStop76(ref clock);return;}
            if(clock.scan>now)return;
            clock.scan=now+.1f;
            if(clock.stars!=street13Stars){clock.stars=street13Stars;clock.radio=now;}
            if(clock.foot!=Feet13){clock.foot=Feet13;clock.orders=0;}
            if(speaking){
                bool valid=clock.speaker==2100?clock.group==AirCall76():
                    PatrolOccupied76(clock.source)&&(clock.speaker==2200?clock.group==RadioGroup76(street13Stars):
                    PatrolStillFits76(ref clock,now));
                if(valid)return;
                PatrolStop76(ref clock);
            }
            clock.speaker=0;
            if(arrest||now<clock.next&&now<clock.radio&&now<clock.air)return;
            int car=DispatchCar76();
            // Nearby players can have different quarries but hear the same convoy.
            if(coop16On&&car>=0&&now>=clock.next){
                for(int i=0;i<patrolClocks76.Length;i++){
                    ref var other=ref patrolClocks76[i];
                    if(i!=Coop29Quarry&&other.clear>now&&(street13Cops[car].map-other.last).sqrMagnitude<280*280)return;
                }
            }
            if(car>=0&&now>=clock.next&&PatrolDue76(now,clock.next,Voice76.Speaking76(2000+car),arrest)){
                var s=PatrolRead76(car,ref clock,now);
                string group=PatrolGroup76(s);
                var c=street13Cops[car];
                if(group!=null&&PoliceSay76(group,DriverVoice76(car),2000+car,c.at+c.turn*(Vector3.up*1.52f),2)){
                    if(group=="police.pa.first.commanding"){clock.orders=1;clock.first=now;}
                    if(group=="police.pa.ignored.annoyed")clock.orders=2;
                    clock.clear=now+7;
                    clock.last=c.map;
                    clock.next=now+(clock.orders==1?8:PatrolDelay76(++patrolSerial76));
                    clock.speaker=2000+car;clock.source=car;clock.group=group;clock.until=now+3;
                    return;
                }
            }
            // Leave a clear window for the next command, including the click at the end.
            if(clock.next>now&&clock.next-now<3.25f||clock.next<=now&&car>=0&&street13Alert<=0&&!street13Seen&&!street13Searching)return;
            if(now>=clock.air){
                string group=AirCall76();
                if(group!=null&&PoliceSay76(group,105,2100,AirPosition76(),2)){
                    clock.air=now+16;clock.speaker=2100;clock.group=group;clock.until=now+3;
                    return;
                }
            }
            if(car>=0&&now>=clock.radio){
                string group=RadioGroup76(street13Stars);
                if(PoliceSay76(group,106,2200,street13Cops[car].at+Vector3.up,1)){
                    clock.radio=now+21;clock.speaker=2200;clock.source=car;clock.group=group;clock.until=now+3;
                }
            }
        }
        bool PatrolStillFits76(ref PatrolClock76 clock,float now){
            var s=PatrolRead76(clock.source,ref clock,now);
            // Count the warning only when choosing the next one.
            if(clock.group=="police.pa.first.commanding")s.orders=0;
            if(clock.group=="police.pa.ignored.annoyed")s.orders=1;
            return PatrolGroup76(s)==clock.group;
        }
        void PatrolSpeaking76(int speaker){
            if(speaker>=2000&&speaker<2000+Street13CopCount)patrolMouth76=speaker;
        }
        float PatrolDuck76(float dt){
            if(patrolMouth76!=0&&!Voice76.Speaking76(patrolMouth76))patrolMouth76=0;
            bool duck=patrolMouth76!=0;
            return patrolGain76=Mathf.MoveTowards(patrolGain76,duck?.22f:1,dt*(duck?14:3));
        }
        bool CabinCar76(int driver){
            if(driver==0)return !coop16ServerOn&&!walking&&!Coop16Riding&&street13Other&&street13Type==Street13PoliceType&&street13Outcome==0;
            var g=coop16Guests[driver];
            return Coop29Present(driver)&&(g.flags&(F16Walking|F16Riding|F16Other))==F16Other&&g.type==Street13PoliceType;
        }
        // One radio per driver. Passengers receive the same take, including in a stolen car.
        void CabinTick76(){
            if(coop29Away)return;
            int mine=coop16ServerOn?-1:Coop16Riding?coop16Seat:Coop16Me;
            if(street13Outcome!=0||walking&&!Coop16Riding)mine=-1;
            if(!coop16ServerOn&&mine!=cabinDriver76){
                if(cabinDriver76>=0)Voice76.Hush76(2201);
                cabinDriver76=mine;
            }
            if(coop16Client){PolicePending76();return;}
            float now=Valley.Time;
            for(int i=0;i<(coop16On?coop16Guests.Length:1);i++){
                int channel=CabinCar76(i)?1+(i==0?street13Stars:coop16Guests[i].stars):0;
                if(channel!=cabinStars76[i]){
                    if(cabinStars76[i]!=0)CabinLine76(i,mine,null);
                    cabinStars76[i]=channel;cabinNext76[i]=now+.45f;
                }
                if(channel==0||now<cabinNext76[i])continue;
                ref var p=ref patrolClocks76[i];
                if(p.speaker!=0&&now<p.until||p.next>now&&p.next-now<3)continue;
                var line=PolicePick76(RadioGroup76(channel-1),106);
                if(line==null)continue;
                CabinLine76(i,mine,line);
                cabinNext76[i]=now+15;
            }
        }
        void CabinLine76(int driver,int mine,Voice76.Line76 line){
            if(coop16On){
                var say=new Coop29Say{speaker=0,index=2300+driver,text=line?.text??"",tenths=line==null?0:1};
                var w=Coop16Begin16(C29Say);say.Write(w);
                for(int i=1;i<coop16Guests.Length;i++)
                    if(Coop29Present(i)&&Coop29Driver(i)==driver)coop16.Send(i,w.Data,w.Length,true);
            }
            if(driver!=mine)return;
            if(line==null)PoliceCut76(2201);
            else PolicePlay76(line,2201,2201,Valley.CamPos,1);
        }
    }
}
