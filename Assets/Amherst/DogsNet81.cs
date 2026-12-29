using UnityEngine;
using Amherst.Net16;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const byte C16Dogs81=47;
        bool dirty81;
        double next81;
        int tick81,received81;
        void ResetDogs81(){
            StopEvent81();
            foreach(var d in dogs81)Change81(d,DogMode81.Off);
            System.Array.Clear(sent81,0,sent81.Length);
            received81=tick81=0;dirty81=false;next81=0;
        }
        void SendDogs81(){
            if(!coop16On||coop16Client||!dirty81&&(live81==0||Coop16Now<next81))return;
            next81=Coop16Now+.066;
            var w=Coop16Begin16(C16Dogs81);
            WriteDogs81(w,++tick81);
            Coop16Send(w,dirty81);dirty81=false;
        }
        void WriteDogs81(Net16Writer w,int tick){
            w.I32(tick);
            foreach(var d in dogs81){
                w.Byte((int)d.mode81);
                if(d.mode81==DogMode81.Off)continue;
                w.Byte(d.car81);w.Byte(d.seat81);w.U16(d.token81);
                w.Byte(d.round81|(d.leg81?4:0)|(d.slot81>=0?8:0));
                if(d.slot81>=0){w.I32(d.id81);w.Byte(folkReady&&(uint)d.slot81<folks.Length?folks[d.slot81].faction28:0);}
                w.Fixed32(d.map81.x,100);w.Fixed32(d.map81.y,100);
                w.Fixed16(Coop29Yaw(d.yaw81),10000);w.Byte((int)(d.phase81*255));w.Byte((int)(d.speed81*10));
                w.U16(Mathf.Min(65535,(int)(d.time81*100)));w.Byte((int)(d.hop81*255));w.Byte((int)(d.height81*100));
            }
        }
        void Answer81(Dog81 d,int result){
            var w=Coop16Begin16(C16Dogs81);
            w.Byte(d==dogs81[0]?0:1);w.U16(d.token81);w.Byte(d.round81);w.Byte(result);
            Coop16Send(w);
        }
        void HearDogs81(int from,Net16Reader r){
            if(!coop16Client){
                int i=r.Byte(),key=r.U16(),round=r.Byte(),result=r.Byte();
                if(!Coop29Done(r,i<2&&result>=1&&result<=3)||!Coop29Present(from))return;
                var dog=dogs81[i];
                if(dog.token81!=key||dog.round81!=round)return;
                if(result==3){
                    var g=coop16Guests[from];
                    if((g.flags&(F16Walking|F16Down|F16Riding|F16Indoors))==F16Walking&&
                        (g.map-dog.map81).sqrMagnitude<5&&Coop16Now>=fight30Next[from]&&
                        Guns27Sight(Guns27Chest(g.map,1),Ground81(dog.map81)+Vector3.up*.45f)){
                        fight30Next[from]=Coop16Now+.5;HurtDog81(dog,from);
                    }
                }else if(dog.seat81==from&&dog.mode81==DogMode81.Bite&&dog.slot81<0&&dog.result81==0&&
                    dog.time81>=(result==1?.12f:Round81-.25f))dog.result81=result;
                return;
            }
            if(from!=0||!ReadDogs81(r,out int tick)||tick<=received81)return;
            received81=tick;
            for(int i=0;i<dogs81.Length;i++){
                var d=dogs81[i];ref var s=ref incoming81[i];
                if(s.mode81==DogMode81.Off){Change81(d,DogMode81.Off);continue;}
                if(d.mode81==DogMode81.Guard&&s.mode81!=d.mode81)Change81(d,DogMode81.Off);
                d.car81=s.car81;d.seat81=s.seat81;d.token81=s.token81;d.round81=s.flags81&3;d.leg81=(s.flags81&4)!=0;
                d.slot81=(s.flags81&8)==0?-1:s.gang81>0?factions28Members[s.gang81-1]?.slot??-1:Coop29Victim(s.id81&65535);
                if(s.gang81>0&&d.slot81>=0&&folkReady)s.id81=folks[d.slot81].id;
                if((s.flags81&8)!=0&&d.slot81<0)d.slot81=int.MaxValue;
                d.id81=s.id81;d.map81=s.map81;d.yaw81=s.yaw81;d.phase81=s.phase81;
                Change81(d,s.mode81);d.speed81=s.speed81;d.time81=s.age81;d.hop81=s.hop81;d.height81=s.height81;
                d.heard81=Coop16Now;
            }
        }
        struct Incoming81
        {
            internal DogMode81 mode81;
            internal int car81,seat81,token81,flags81,id81,gang81;
            internal Vector2 map81;
            internal float yaw81,phase81,speed81,age81,hop81,height81;
        }
        readonly Incoming81[] incoming81=new Incoming81[2];
        // Validate both slots before a short packet can cancel a live bite.
        bool ReadDogs81(Net16Reader r,out int tick){
            tick=r.I32();
            for(int i=0;i<incoming81.Length;i++){
                ref var s=ref incoming81[i];
                s.mode81=(DogMode81)r.Byte();
                if(!r.Ok||s.mode81>DogMode81.Guard)return false;
                if(s.mode81==DogMode81.Off)continue;
                s.car81=r.Byte();s.seat81=r.Byte();s.token81=r.U16();s.flags81=r.Byte();
                bool npc=(s.flags81&8)!=0;
                s.id81=npc?r.I32():0;s.gang81=npc?r.Byte():0;
                s.map81=new Vector2(Coop29Coord(r),Coop29Coord(r));
                s.yaw81=r.Fixed16(10000);s.phase81=r.Byte()/255f;s.speed81=r.Byte()*.1f;
                s.age81=r.U16()*.01f;s.hop81=r.Byte()/255f;s.height81=r.Byte()*.01f;
                if(!r.Ok||s.car81>=Street13CopCount||!Coop29Seat(s.seat81)||s.flags81>=16||
                    s.gang81>factions28Members.Length||s.speed81>13.1f||s.hop81>.41f||s.height81>1.71f)return false;
            }
            return Coop29Done(r,tick>0);
        }
        bool RearDoor81(int car){
            if(live81!=0)foreach(var d in dogs81)if(d.mode81==DogMode81.Exit&&d.car81==car)return true;
            return false;
        }
        bool Punch81(Vector2 dir){
            if(live81==0)return false;
            foreach(var d in dogs81){
                if(!CanHit81(d))continue;
                var delta=d.map81-player;
                if(delta.sqrMagnitude>3.24f||Vector2.Dot(delta.normalized,dir)<.15f||!ClearBite81(d,player))continue;
                if(coop16Client)Answer81(d,3);else HurtDog81(d,Coop16Me);
                return true;
            }
            return false;
        }
        static bool CanHit81(Dog81 d)=>d.mode81!=DogMode81.Off&&d.mode81!=DogMode81.Limp&&d.mode81!=DogMode81.Exit;
        Vector3 Chest81(Dog81 d)=>Ground81(d.map81)+Vector3.up*(.45f+Lift81(d));
        void TraceDogs81(Vector3 from,Vector3 dir,float least,ref float best,ref Guns27Hit hit){
            if(live81==0)return;
            for(int i=0;i<2;i++){
                var d=dogs81[i];
                if(CanHit81(d)&&Guns27Ball(from,dir,Chest81(d),.46f,least,ref best))hit=new Guns27Hit{kind=7,index=i};
            }
        }
        void RemoteHit81(int index,int seat,Vector3 muzzle,Vector3 dir,float range){
            if((uint)index>=2)return;
            var d=dogs81[index];var point=Chest81(d);
            if(CanHit81(d)&&Guns27Ball(muzzle,dir,point,1.7f,0,ref range)&&Guns27Sight(muzzle,point))HurtDog81(d,seat);
        }
        void HurtDog81(Dog81 d,int seat){
            if(!CanHit81(d))return;
            Change81(d,DogMode81.Limp);
            if(FootUp76(d.officer81))FootCall76(d.officer81,"police.dog.hurt",3);
            if(folkReady)for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.rag!=null||f.pinned||Guns27Dead(f)||Factions28Member(f)||(f.wear&Child22)!=0||
                    (f.map-d.map81).sqrMagnitude>225||!Street13Line(f.map,d.map81))continue;
                const string words="Hey! Leave that dog alone!";
                if(coop16On)Coop29Speak(1,f.id,f.map,words,3);
                else Talk16Host.Instance?.Life21Speak(i,f.id,words);
                break;
            }
            if(seat==Coop16Me){
                TalkDeed22(TalkWord22.punched);
                if(Street13Witnessed(player,-1))Street13Crime(.35f,1);
            }else Coop16Raise(seat,.35f,1);
        }
    }
}
