using System;

namespace Amherst
{
    internal struct Move277Packet
    {
        internal double time;
        internal float phase,speed,progress;
        internal int action;
        internal int flags;
    }

    // The same display time drives the feet and the interpolated shell. Never extrapolate a missing plant.
    internal class Move277Playback
    {
        readonly Move277Packet[] samples=new Move277Packet[16];
        int count,head,player=-1;
        protected bool Empty=>count==0;

        internal bool Store(int stamp,int person,float speed,int stride,int flags,bool onFoot,int action=0,float progress=0){
            double time=stamp*.001;
            bool reset=!onFoot||player!=person||count>0&&(time<=samples[head].time||time-samples[head].time>.48);
            if(reset)count=0;
            if(!onFoot)return true;
            player=person;
            head=(head+1)&15;
            samples[head]=new Move277Packet{time=time,phase=stride/256f,speed=Math.Abs(speed),flags=flags,action=action,progress=progress};
            count=Math.Min(16,count+1);
            return reset;
        }

        internal Move277Packet Sample(double time){
            if(Empty)return default;
            var next=samples[head];
            for(int i=1;i<count&&time<next.time;i++){
                var prev=samples[(head-i)&15];
                if(time<prev.time){next=prev;continue;}
                float a=Math.Clamp((float)((time-prev.time)/(next.time-prev.time)),0,1);
                if(prev.action==next.action)next.progress=prev.progress+(next.progress-prev.progress)*a;
                else if(a<.5f){next.action=prev.action;next.progress=prev.progress;}
                float d=next.phase-prev.phase;
                d-=MathF.Floor(d);
                // A new start can choose the opposite foot at rest, without having traveled half a cycle.
                bool wasRest=prev.flags!=8&&(prev.flags&7)==0;
                bool rest=next.flags!=8&&(next.flags&7)==0;
                if(rest&&!wasRest&&next.speed<.04f&&a<.5f){
                    // Rest resets phase to zero mid-plant. Do not unwind the last braking step.
                    float advance=(float)(time-prev.time)*(.5f/.335f);
                    next.phase=Math.Min(prev.phase<.5f?.49999f:.99999f,prev.phase+advance);
                }else if(wasRest&&prev.speed<.04f&&next.speed<.5f&&d>.26f)
                    next.phase=a<.5f?prev.phase:next.phase;
                else{
                    if(d>.56f&&next.time-prev.time<.15)d-=1;
                    float phase=prev.phase+d*a;
                    next.phase=phase-MathF.Floor(phase);
                }
                next.speed=prev.speed+(next.speed-prev.speed)*a;
                if(a<.5f)next.flags=prev.flags;
                break;
            }
            return next;
        }
    }
}
