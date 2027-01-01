using System;
using UnityEngine;

namespace Amherst
{
    internal struct Ledge489
    {
        internal Vector3 edge,forward;
        internal Vector3? palm;
        internal float height,depth,landing;
        internal bool hands;
    }

    internal struct Move277Packet
    {
        internal double time;
        internal float phase,speed,progress,age489,entry489,blend489,first489;
        internal int action;
        internal int flags;
        internal byte reset536;
        internal Ledge489 ledge;
        internal float yaw;
        internal Vector3 spot;
        internal float? takeoffY489;
    }

    // Keep the body and feet on the same display clock.
    internal class Move277Playback
    {
        readonly Move277Packet[] samples=new Move277Packet[16];
        int count,head,player=-1;
        protected bool Empty=>count==0;

        internal bool Store(int stamp,int person,float speed,int stride,int flags,bool onFoot,int action=0,float progress=0,
            Ledge489 ledge=default,float yaw=0,Vector3 spot=default,float age=-1,float entry=0,float blend=-1,float first=0,byte reset536=0){
            double time=stamp*.001;
            if(onFoot&&person==player&&count>0&&time<=samples[head].time&&samples[head].time-time<5)return false;
            bool reset=!onFoot||player!=person||count>0&&(time<=samples[head].time||time-samples[head].time>.48);
            if(reset)count=0;
            if(!onFoot)return true;
            player=person;
            head=(head+1)&15;
            samples[head]=new Move277Packet{time=time,phase=stride/256f,speed=Math.Abs(speed),flags=flags,action=action,progress=progress,
                ledge=ledge,yaw=yaw,spot=spot,age489=age,entry489=entry,blend489=blend,first489=first,reset536=reset536};
            count=Math.Min(16,count+1);
            return reset;
        }

        static float Advance489(float from,float to,float seconds){
            float d=to-from;
            d-=MathF.Floor(d);
            return d>.56f&&seconds<.15f?d-1:d;
        }
        static float Wrap489(float phase)=>phase-MathF.Floor(phase);

        static bool Same489(in Move277Packet a,in Move277Packet b)=>
            a.action==b.action&&(b.action!=0||((a.flags^b.flags)&~16)==0);

        internal Move277Packet Sample(double time){
            if(Empty)return default;
            var next=samples[head];
            for(int i=1;i<count&&time<next.time;i++){
                var prev=samples[(head-i)&15];
                if(time<prev.time){next=prev;continue;}
                // Hold the old stance until the root changes places on the same timestamp.
                if(time==prev.time||prev.reset536!=next.reset536)return prev;
                float span=(float)(next.time-prev.time),elapsed=(float)(time-prev.time);
                float a=elapsed/span;
                float speed=prev.speed+(next.speed-prev.speed)*a;
                if(prev.blend489>=0&&next.blend489>=0)
                    next.blend489=prev.blend489+(next.blend489-prev.blend489)*a;
                if(Same489(prev,next)){
                    // A change of stance keeps the stride and weapon clocks running.
                    if(a<.5f&&next.action is 0 or 5 or 6 or 7)next.flags=prev.flags;
                    next.progress=prev.progress+(next.progress-prev.progress)*a;
                    next.phase=Wrap489(prev.phase+Advance489(prev.phase,next.phase,span)*a);
                }else{
                    // Keep each clock on its own side of the handoff. A lost packet can span several steps.
                    float start=next.age489<0?span*.5f:Math.Max(0,span-next.age489);
                    if(elapsed<start||next.action==9&&elapsed==start){
                        var old=prev;
                        if(next.blend489>=0&&prev.blend489>=0)old.blend489=next.blend489;
                        // The first airborne height can be meters above the last grounded one.
                        if(next.action==9)old.takeoffY489=prev.spot.y;
                        if(i+1<count){
                            var before=samples[(head-i-1)&15];
                            if(before.reset536==prev.reset536&&Same489(before,prev)){
                                float period=(float)(prev.time-before.time);
                                float steps=elapsed/period;
                                old.phase=Wrap489(prev.phase+Advance489(before.phase,prev.phase,period)*steps);
                                old.progress=Math.Clamp(prev.progress+(prev.progress-before.progress)*steps,0,1);
                            }
                        }
                        old.speed=speed;
                        return old;
                    }
                    if(next.age489>=0){
                        float age=Math.Max(0,next.age489-(span-elapsed));
                        float fraction=next.age489>0?age/next.age489:1;
                        if(next.action==0){
                            next.phase=Wrap489(next.entry489+Advance489(next.entry489,next.phase,next.age489)*fraction);
                        }else if(next.action==9){
                            float rise=next.spot.y-prev.spot.y;
                            next.takeoffY489=next.flags==0&&rise>0?next.spot.y:prev.spot.y+rise*fraction;
                        }
                        next.progress=next.first489+(next.progress-next.first489)*fraction;
                    }
                }
                next.speed=speed;
                break;
            }
            return next;
        }
    }
}
