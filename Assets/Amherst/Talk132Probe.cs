#if AMHERST_TESTS
using System;
using System.Collections;
using UnityEngine;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool talk132Probe,talk132Measure,talk132Generating;
        double talk132Next;
        readonly float[] talk132Tone=new float[320];
        long talk132Bytes,talk132Ticks,talk132Alloc,talk132AtTicks,talk132AtAlloc;
        int talk132Lost,talk132Frames;
        readonly int[] talk132Heard=new int[Net16.Net16Session.MaxPeers];
        bool talk132ByButton;

        void Talk132BeginSample(){
            talk132AtAlloc=GC.GetAllocatedBytesForCurrentThread();
            talk132AtTicks=Stopwatch.GetTimestamp();
        }
        void Talk132EndSample(bool frame){
            talk132Ticks+=Stopwatch.GetTimestamp()-talk132AtTicks;
            talk132Alloc+=GC.GetAllocatedBytesForCurrentThread()-talk132AtAlloc;
            if(frame)talk132Frames++;
        }
        void Talk132Tone(double now){
            if(!talk132Generating)return;
            if(now-talk132Next>.3)talk132Next=now;
            while(talk132Next<=now){
                Talk132Feed(talk132Tone,!talk132ByButton||Talk132Wants,now);
                talk132Next+=.02;
            }
        }

        IEnumerator Talk132Expect(Func<bool> done,string label,float seconds=8){
            yield return Coop16Until(done,seconds);
            Coop16Check(coop16Waited,label);
        }

        bool Talk132WallProbe(){
            Vector3 from=Guns27Chest(player,1);
            for(int i=0;i<48;i++){
                var direction=WorldData.Direction(i*Mathf.PI/24);
                bool entered=false;
                for(int radius=3;radius<40;radius++){
                    Vector2 point=player+direction*radius;
                    if(town.InBuilding(point)){entered=true;continue;}
                    if(!entered)continue;
                    bool wall=Talk132Wall(from,Guns27Chest(point,1));
                    if(wall&&Talk132Gain(radius,wall,false)<Talk132Gain(radius,false,false))return true;
                    break;
                }
            }
            return false;
        }

        // Counts what arrives, not what is loud enough: an uninvited friend must not even get the data.
        IEnumerator Talk132None(int seat,string label){
            yield return Coop16Wait(.4f);
            int before=talk132Heard[seat];
            yield return Coop16Wait(2);
            float meters=(player-coop16Guests[seat].map).magnitude;
            Coop16Check(talk132Heard[seat]==before&&meters<40,label,$"{talk132Heard[seat]-before} packets at {meters:F1} m");
        }

        IEnumerator Talk132Run(){
            int id=Coop16Me,other=id==2?1:2;
            bool dedicated=coop16ServerOn||coop16Duo>0;
            bool a=id==1,b=id==2,c=!dedicated&&id==0;
            bool playing=!coop16ServerOn;
            int pair=(1<<1)|(1<<2);
            if(playing){
                var silence=new float[320];
                for(int i=0;i<20;i++)Talk132Feed(silence,true,Coop16Now);
                Coop16Check(talk132Bytes==0&&talk132Seq==0,"silence sends no packets");
                for(int i=0;i<320;i++)talk132Tone[i]=.2f*Mathf.Sin(2*Mathf.PI*(6+id)*i/320);
                talk132Generating=true;
                mute=false;
            }
            yield return Coop16Stage(2,25);
            yield return Coop16Wait(2);
            if(playing){
                yield return Talk132Expect(()=>Talk132Speaking(other),"near voice is heard");
                var ear=talk132Ears[other];
                Coop16Check(Talk132WallProbe(),"a building in the loaded town reduces voice gain");
                Coop16Check(ear!=null&&ear.source&&ear.gain>0&&ear.source.spatialBlend==1,"3D proximity gain",ear?.gain.ToString("F3"));
                Coop16Check(Talk132Gain(4,false,false)==1&&Talk132Gain(40,false,false)==0&&
                    Talk132Gain(4,true,false)<.4f&&Talk132Gain(4,false,true)<.5f,"4 m / 40 m, wall and car gains");
            }
            yield return Coop16Stage(3,25);
            talk132Measure=true;
            double start=Coop16Now;
            long before=talk132Bytes;
            yield return Coop16Wait(5);
            talk132Measure=false;
            double rate=(talk132Bytes-before)/(Coop16Now-start);
            double cost=talk132Ticks*1000.0/Stopwatch.Frequency/Math.Max(1,talk132Frames);
            Coop16Check(cost<.25&&talk132Frames>0,   // three games share one PC here, .15 is the aim alone
                "voice receive + tick ms/frame",cost.ToString("F4"));
            Coop16Check(talk132Alloc==0,"steady main-thread voice allocation",talk132Alloc.ToString());
            if(playing){
                Coop16Check(rate>7300&&rate<8700,"voice payload bytes/s per speaker",rate.ToString("F0"));
                Coop16Check(talk132Lost>0&&talk132Ears[other]?.stream.Concealed>0,"10% packet loss concealed",talk132Lost.ToString());
                Talk132ToggleMute(other);
                yield return Coop16Wait(.4f);
                Coop16Check(!Talk132Speaking(other)&&talk132Ears[other]==null,"muted player stays silent");
                Talk132ToggleMute(other);
                yield return Talk132Expect(()=>Talk132Speaking(other),"unmuted player speaks");
            }else Coop16Check(Array.TrueForAll(talk132Ears,x=>x==null),"dedicated server has no speakers");
            yield return Coop16Stage(4,25);
            if(b)Coop16Place(player+Vector2.right*105,heading);
            yield return Coop16Wait(2);
            yield return Coop16Stage(5,25);
            if(playing){
                Coop16Check((player-coop16Guests[other].map).sqrMagnitude>1600&&!Talk132Speaking(other)&&
                    talk132Ears[other]?.gain==0,"far player inaudible");
                int lost=talk132Lost;
                yield return Coop16Wait(1);
                if(b)Coop16Check(lost==talk132Lost,"no distant voice datagrams relayed");
            }
            yield return Coop16Stage(6,25);
            if(a)Talk132Command(Talk132Op.Dial,2);
            if(b)yield return Talk132Expect(()=>talk132Incoming==1,"incoming ring");
            if(a)yield return Talk132Expect(()=>talk132Outgoing==2,"outgoing ring");
            yield return Coop16Stage(7,25);
            if(c||dedicated&&b){
                Talk132Command(Talk132Op.Dial,c?2:1);
                yield return Talk132Expect(()=>talk132Result==Talk132Result.Busy,"busy while ringing");
            }
            yield return Coop16Stage(8,25);
            if(b)Talk132Command(Talk132Op.Decline);
            if(a)yield return Talk132Expect(()=>talk132Result==Talk132Result.Declined&&!Talk132Busy,"decline");
            yield return Coop16Stage(9,25);
            if(a)Talk132Command(Talk132Op.Video,2);
            if(b){
                yield return Talk132Expect(()=>talk132Incoming==1&&talk132RingingVideo,"video invitation");
                Talk132Command(Talk132Op.Accept);
            }
            if(a||b)yield return Talk132Expect(()=>talk132Call==pair&&talk132Video==pair&&
                Talk132Speaking(other)&&talk132Ears[other].source.spatialBlend==0,"one phone source across town");
            yield return Coop16Stage(10,25);
            if(!dedicated){
                if(c){
                    yield return Talk132None(1,"a friend beside the caller hears nothing of the call");
                    Talk132Command(Talk132Op.Dial,2);
                }
                if(b){
                    yield return Talk132Expect(()=>talk132Incoming==0,"second caller",12);
                    Talk132Command(Talk132Op.Accept);
                }
                yield return Talk132Expect(()=>talk132Call==7&&talk132Video==pair,"merge third player",12);
                if(c){
                    int arrived=talk132Heard[1];
                    yield return Talk132Expect(()=>talk132Heard[1]>arrived+20&&Talk132Speaking(1)&&
                        talk132Ears[1].source.spatialBlend==0,"the added friend hears the call");
                }
                yield return Coop16Stage(11,25);
                if(c)Talk132Command(Talk132Op.Leave);
                yield return Talk132Expect(()=>talk132Call==(c?0:pair),"two stay when third hangs up");
                if(c)yield return Talk132None(1,"after leaving, the friend beside the caller hears nothing");
            }
            yield return Coop16Stage(12,25);
            if(b){
                yield return Coop16Wait(1);
                Coop16Stop();
                Coop16Check(!Talk132Busy&&talk132Video==0,"drop clears phone");
                yield return Coop16Wait(3);
                coop16PeerStage=-1;
                yield return Coop29Connect();
            }else yield return Talk132Expect(()=>!Coop29Connected(),"guest drops mid-call",20);
            yield return Talk132Expect(Coop29Connected,"guest returns",60);
            // Look before the others go on. The next step dials again.
            Coop16Check(!Talk132Busy&&talk132Video==0&&Coop16Me==id,"reconnect without stale call",$"call={talk132Call} in={talk132Incoming} out={talk132Outgoing} seat={Coop16Me}/{id}");
            yield return Coop16Stage(13,60);
            // The call is over: the talk button decides again who is heard nearby.
            if(a)talk132ByButton=true;
            yield return Coop16Stage(14,25);
            if(c)yield return Talk132None(1,"nothing is heard nearby without the talk button");
            yield return Coop16Stage(15,25);
            if(a){
                castHeld.Add(UnityEngine.InputSystem.Key.CapsLock);
                Coop16Check(Talk132Wants&&talk132Call==0&&talk132Circle==0,"talk button after a call");
            }
            if(c)yield return Talk132Expect(()=>Talk132Speaking(1)&&talk132Ears[1].source.spatialBlend==1,"the talk button reaches a friend nearby after a call");
            yield return Coop16Stage(16,25);
            if(a){castHeld.Remove(UnityEngine.InputSystem.Key.CapsLock);talk132ByButton=false;}
            start=Coop16Now;
            if(a)Talk132Command(Talk132Op.Dial,2);
            if(b)yield return Talk132Expect(()=>talk132Incoming==1,"new invitation after reconnect");
            if(a){
                yield return Talk132Expect(()=>talk132Result==Talk132Result.Timeout&&!Talk132Busy,"unanswered timeout",32);
                Coop16Check(Coop16Now-start>=24.95&&Coop16Now-start<30,"25 second ring",(Coop16Now-start).ToString("F2"));
            }
            yield return Coop16Stage(17,45);
            talk132Generating=false;
            Coop16Check(!talk132Opened&&Echo17RealMic.Opened==0,"only generated tones");
            yield return Coop16Wait(1);
            yield return Coop16Stage(18,25);
            // The report goes out twice a second. Stay until everybody has it.
            if(!coop16Client)yield return Coop16Wait(3);
            if(coop16ServerOn)Coop16ServerShutdown();
            else if(!coop16Client)Coop16Stop();
            else yield return Coop16Until(()=>!coop16On,12);
            Application.logMessageReceived-=Coop29Log;
        }
    }
}
#endif
