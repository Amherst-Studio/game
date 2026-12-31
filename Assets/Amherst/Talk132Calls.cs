using System;
using Amherst.Net16;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const byte Talk132Voice=54,Talk132State=55;
        internal int talk132Call,talk132Video;
        Talk132Calls talk132Board;
        int talk132Incoming=-1,talk132Outgoing=-1,talk132Ticket,talk132Circle;
        bool talk132RingingVideo,talk132Mute,talk132Speaker;
        double talk132Started,talk132RingAt,talk132LeaveAt;
        Talk132Result talk132Result;
        bool Talk132Busy=>talk132Call!=0||talk132Incoming>=0||talk132Outgoing>=0;
        bool Talk132Live(int id)=>coop16On&&(uint)id<Net16Session.MaxPeers&&
            (id==Coop16Me?!coop16ServerOn:coop16Client?coop16Guests[id].here:coop16.Peers[id].Live);
        string Talk132Name(int id)=>!Talk132Live(id)?"Player":id==Coop16Me?coop16MyName:
            coop16Client?coop16Guests[id].name:coop16.Peers[id].Name;
        int Talk132Gen(int id)=>coop16Client?coop16Guests[id].gen:coop16Gen[id];

        struct Talk132Rate {
            double at;
            float credit;
            internal bool Allow(double now,float hz,float burst){
                credit=at==0?burst:Math.Min(burst,credit+(float)(now-at)*hz);
                at=now;
                if(credit<1)return false;
                credit--;return true;
            }
        }
        readonly Talk132Rate[] talk132Control=new Talk132Rate[Net16Session.MaxPeers];
        readonly Talk132Rate[] talk132VoiceRate=new Talk132Rate[Net16Session.MaxPeers];

        void Talk132Command(Talk132Op op,int target=-1){
            if(!coop16On||coop16ServerOn)return;
            int gen=Talk132Live(target)?Talk132Gen(target):0;
            if(!coop16Client){Talk132Apply(Coop16Me,op,target,gen,talk132Ticket);return;}
            var w=Coop16Begin16(Talk132State);
            w.Byte((byte)op);w.Byte(target+1);w.Byte(gen);w.I32(talk132Ticket);
            Coop16Send(w);
        }

        void Talk132Apply(int id,Talk132Op op,int target,int generation,int ticket){
            double now=Coop16Now;
            if(!talk132Control[id].Allow(now,4,8))return;
            var board=talk132Board;
            if(op==Talk132Op.Dial||op==Talk132Op.Video){
                if(!Talk132Live(target)||generation!=Talk132Gen(target)||target==0&&(ride14.OnCall||up14&&GiverCall74))target=-1;
            }
            if(board.Apply(id,op,target,ticket,now))Talk132Publish();
        }

        void Talk132Publish(){
            var lines=talk132Board.lines;
            int cameras=0;
            for(int i=0;i<lines.Length;i++)if(lines[i].camera)cameras|=1<<i;
            for(int i=0;i<lines.Length&&coop16On;i++){
                if(!Talk132Live(i))continue;
                var line=lines[i];
                lines[i].result=Talk132Result.None;
                int video=line.group&cameras;
                if(i==Coop16Me){
                    Talk132Set(line.group,video,line.from-1,line.to-1,line.video,line.serial,line.result,line.circle);
                    continue;
                }
                var w=Coop16Begin16(Talk132State);
                w.Byte(line.group);w.Byte(video);w.Byte(line.from);w.Byte(line.to);
                w.Bool(line.video);w.I32(line.serial);w.Byte((byte)line.result);w.Byte(line.circle);
                coop16.Send(i,w.Data,w.Length,true);
            }
        }

        void Talk132HearState(int from,Net16Reader r){
            if(coop16.ReliableId<0||r.Left!=(coop16Client?11:7)){r.Ok=false;return;}
            if(!coop16Client){
                int op=r.Byte(),target=r.Byte()-1,generation=r.Byte(),ticket=r.I32();
                if(op>(int)Talk132Op.Cancel||target>=Net16Session.MaxPeers){r.Ok=false;return;}
                Talk132Apply(from,(Talk132Op)op,target,generation,ticket);
                return;
            }
            int group=r.Byte(),video=r.Byte(),caller=r.Byte()-1,to=r.Byte()-1;
            bool camera=r.Bool();int serial=r.I32(),result=r.Byte(),circle=r.Byte();
            if(!r.Ok||from!=0||group>31||(video&~group)!=0||(circle==0)!=(group==0)||
                group!=0&&((group&(1<<Coop16Me))==0||Count(group)<2||Count(group)>4)||
                caller>=5||to>=5||caller>=0&&to>=0||result>(int)Talk132Result.Left){r.Ok=false;return;}
            Talk132Set(group,video,caller,to,camera,serial,(Talk132Result)result,circle);
        }

        void Talk132Set(int group,int video,int caller,int to,bool camera,int ticket,Talk132Result result,int circle){
            if(circle!=talk132Circle){
                // Nothing recorded or received for the old circle may play in the new one.
                for(int i=0;i<talk132Ears.Length;i++)if(((talk132Call^group)&(1<<i))!=0)Talk132Silence(i);
                talk132Circle=circle;talk132Half=talk132Hold=0;talk132Skip=true;
            }
            bool joined=group!=0&&talk132Call==0,calling=to>=0&&talk132Outgoing<0;
            bool ended=group==0&&to<0&&(talk132Call!=0||talk132Outgoing>=0);
            if(joined)talk132Started=Coop16Now;
            if(caller>=0&&ticket!=talk132Ticket)talk132RingAt=0;
            if(caller<0&&talk132Incoming>=0)voice14?.Ringback(false);
            if(to!=talk132Outgoing)voice14?.Ringback(to>=0&&!silent14);
            if(talk132Video!=video||talk132Call!=group)Selfie138Changed(group,video);
            talk132Call=group;talk132Video=video;talk132Ticket=ticket;
            talk132Incoming=caller;talk132Outgoing=to;talk132RingingVideo=camera;
            if(ended){
                talk132Speaker=talk132Mute=false;
                if(Talk132OnPhone){Lower14(false);Go14(Screen14.Home);}
            }
            if(joined||calling){
                if((up14||walking&&!aboard14&&!Coop16Riding)&&CanHold14&&page==0&&!window16){
                    up14=true;Go14(Screen14.Talk132,true);
                }
            }
            if(result!=Talk132Result.None){
                talk132Result=result;
                Tell(result switch{
                    Talk132Result.Busy=>"Line busy.",Talk132Result.Timeout=>"No answer.",
                    Talk132Result.Declined=>"Call declined.",_=>"Player left the call."});
            }
        }

        // The host passes on pictures of calls it is not part of. Only its own list says who may see them.
        partial void Selfie132RelayMask(int sender,ref int audience){
            if(talk132Board!=null&&talk132Board.lines[sender].camera)audience=talk132Board.lines[sender].group;
        }

        void Talk132Forget(int id){
            talk132Control[id]=talk132VoiceRate[id]=default;
            talk132Muted&=~(1<<id);
            Talk132Silence(id);
            if(talk132Board!=null&&talk132Board.Leave(id)&&coop16On)Talk132Publish();
        }
    }
}
