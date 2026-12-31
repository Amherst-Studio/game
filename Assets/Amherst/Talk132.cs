using System;
using UnityEngine;
using Amherst.Net16;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed class Talk132Ear {
            internal readonly Talk132Stream stream=new();
            internal AudioSource source;
            internal double check;
            internal bool wall;
            internal float gain;
            internal int write;
        }
        // Friends speak from a two second ring. Unity asks a streamed clip for a quarter second
        // at a time, more than the network has delivered, so the voice is laid down in 20 ms steps.
        const int Talk132Ring=32000,Talk132Step=320;
        readonly float[] talk132Chunk=new float[Talk132Step],talk132Quiet=new float[Talk132Step];
        readonly Talk132Ear[] talk132Ears=new Talk132Ear[Net16Session.MaxPeers];
        readonly float[] talk132Levels=new float[Net16Session.MaxPeers];
        readonly Net16Writer talk132Relay=new(329);
        readonly byte[] talk132Encoded=new byte[327];
        readonly float[] talk132Pair=new float[Talk132Codec.Samples];
        readonly Echo17RealMic talk132Mic=new();
        float[] talk132Input;
        int talk132Seq,talk132Hold,talk132Half,talk132Muted;
        float talk132Meter,talk132Floor=.003f;
        double talk132Sent,talk132Read,talk132Retry;
        bool talk132Opened,talk132Warned,talk132WasHeld,talk132MicMuted,talk132Skip;
        internal bool Talk132Speaking(int seat)=>Talk132Level(seat)>.045f;
        internal float Talk132Level(int seat)=>(uint)seat<talk132Levels.Length?talk132Levels[seat]:0;
        internal bool Talk132Pad=>coop16On&&talk132Mode==1&&Actions.Held(Cmd.PadTalk132)&&Actions.Held(Cmd.PadTalk132Hold);

        void Talk132Begin(){
            if(!coop16Client)talk132Board=new Talk132Calls();
            if(!coop16ServerOn)Talk132Load();
#if AMHERST_TESTS
            talk132Probe=testing&&Valley.Has("-talk132Coop");
            if(talk132Probe)talk132Mode=1;
#endif
        }

        void Talk132Clear(){
            talk132Board=null;
            Selfie132Clear();
            if(!coop16ServerOn){
                Talk132CloseMic();
                if(talk132Outgoing>=0)voice14?.Ringback(false);
                if(Talk132OnPhone){Lower14(false);Go14(Screen14.Home);}
            }
            for(int i=0;i<talk132Ears.Length;i++)Talk132Forget(i);
            talk132Call=talk132Video=talk132Ticket=talk132Circle=talk132Seq=0;
            talk132Incoming=talk132Outgoing=-1;
            talk132Mute=talk132Speaker=false;talk132Retry=talk132Sent=talk132LeaveAt=0;
            talk132Result=Talk132Result.None;
            Array.Clear(talk132Encoded,0,talk132Encoded.Length);
            Array.Clear(talk132Relay.Data,0,talk132Relay.Data.Length);
        }

        void Talk132Tick(float dt){
#if AMHERST_TESTS
            if(talk132Measure)Talk132BeginSample();
#endif
            Talk132Frame(dt);
#if AMHERST_TESTS
            if(talk132Measure)Talk132EndSample(true);
#endif
        }
        void Talk132Frame(float dt){
            double now=Coop16Now;
            if(!coop16Client&&talk132Board.Expire(now))Talk132Publish();
            if(coop16ServerOn)return;
            if(street13Outcome==1&&Talk132Busy){
                if(now>=talk132LeaveAt){Talk132Command(Talk132Op.Leave);talk132LeaveAt=now+.5;}
            }
            Talk132Answer(now);
#if AMHERST_TESTS
            if(talk132Probe)Talk132Tone(now);
            else
#endif
            if(!testing)Talk132Capture(now);
            bool started=false;
            for(int i=0;i<talk132Ears.Length;i++){
                float level=0;
                var ear=talk132Ears[i];
                if(i==Coop16Me)level=now<talk132Sent?talk132Meter:0;
                else if(ear!=null){
                    if(!ear.source){
                        if(started)continue;
                        Talk132StartEar(ear);started=true;
                    }
                    Talk132Mix(i,ear,now);
                    Talk132Pump(ear,dt);
                    level=ear.gain>0?ear.stream.Level:0;
                }
                talk132Levels[i]=Mathf.Clamp01(Mathf.Max(level,talk132Levels[i]-dt*6));
            }
            if(slab14&&slab14.gameObject.activeSelf&&(!walking||aboard14||Coop16Riding)){
                slab14.gameObject.SetActive(false);hold14=0;
            }
            Selfie132Tick(dt);
        }

        void Talk132CloseMic(){
            talk132Mic.Stop();
            if(talk132Input!=null)Array.Clear(talk132Input,0,talk132Input.Length);
            Array.Clear(talk132Pair,0,talk132Pair.Length);
            talk132Opened=talk132WasHeld=false;talk132Hold=talk132Half=0;
            talk132Meter=0;talk132Sent=0;
        }

        void Talk132NoMic(double now){
            Talk132CloseMic();talk132Retry=now+10;
            if(talk132Warned)return;
            talk132Warned=true;
            Tell("Can't use your microphone. Check your device and microphone permissions.",8);
        }

        // A call stays open like on a real phone, but only for the people on it. Its mute button closes the line.
        bool Talk132Wants=>!talk132Mute&&!talk132MicMuted&&street13Outcome!=1&&
            (talk132Call!=0||!typing&&!Actions.Blocked&&page==0&&
            (talk132Mode==2||Actions.Held(Cmd.Talk132)||Talk132Pad
#if AMHERST_TESTS
            ||testing&&castHeld.Contains(UnityEngine.InputSystem.Key.CapsLock)
#endif
            ));

        void Talk132Capture(double now){
            if(talk132Mode==0){
                if(talk132Opened)Talk132CloseMic();
                return;
            }
            if(!talk132Opened){
                if(now<talk132Retry)return;
                if(!talk132Mic.Start()){Talk132NoMic(now);return;}
                talk132Opened=true;talk132Read=now;
                int n=talk132Mic.Rate/50;
                if(talk132Input==null||talk132Input.Length!=n)talk132Input=new float[n];
            }
            bool held=Application.isFocused&&(talk132Call!=0||!cleanFrame)&&Talk132Wants;
            if(held!=talk132WasHeld||talk132Skip||now-talk132Read>.25){
                talk132Skip=false;
                // Discard samples captured before the button press or during a stall.
                if(held&&!talk132Mic.Skip()){Talk132NoMic(now);return;}
                talk132Half=talk132Hold=0;talk132WasHeld=held;
                if(!held)talk132Sent=0;
            }
            for(int i=0;i<6;i++){
                int count=talk132Mic.Read(talk132Input);
                if(count<0||now-talk132Read>3){Talk132NoMic(now);return;}
                if(count==0)break;
                talk132Read=now;
                Talk132Feed(talk132Input,held,now);
            }
        }

        void Talk132Feed(float[] samples,bool enabled,double now){
            float power=0;
            int offset=talk132Half*320;
            for(int k=0;k<320;k++){
                int start=k*samples.Length/320,end=(k+1)*samples.Length/320;
                float v=samples[start];
                for(int j=start+1;j<end;j++)v+=samples[j];
                v/=Math.Max(1,end-start);
                power+=v*v;
                if(enabled)talk132Pair[offset+k]=v;
            }
            float rms=Mathf.Sqrt(power/320);
            talk132Meter=Mathf.Clamp01(Mathf.Max(rms*8,talk132Meter*.75f));
            if(!enabled){talk132Hold=talk132Half=0;return;}
            if(rms>Mathf.Max(.009f,talk132Floor*2.8f))talk132Hold=10;
            else{
                talk132Floor=Mathf.Clamp(Mathf.Lerp(talk132Floor,rms,.04f),.001f,.025f);
                if(talk132Hold>0)talk132Hold--;
            }
            talk132Half^=1;
            if(talk132Half!=0||talk132Hold==0)return;
            int seq=talk132Seq++&65535;
            var bytes=talk132Encoded;
            bytes[0]=Talk132Voice;bytes[1]=(byte)talk132Circle;bytes[2]=(byte)seq;bytes[3]=(byte)(seq>>8);
            Talk132Codec.Encode(talk132Pair,bytes,4);
            bool sent=coop16Client?coop16.Talk132Send(0,bytes,bytes.Length):Talk132Route(0,talk132Circle,seq,bytes,4);
            if(sent)talk132Sent=now+.09;
#if AMHERST_TESTS
            if(sent&&talk132Probe)talk132Bytes+=coop16Client?327:329;
#endif
        }

        void Talk132HearVoice(int from,Net16Reader r){
#if AMHERST_TESTS
            if(talk132Measure)Talk132BeginSample();
#endif
            Talk132Receive(from,r);
#if AMHERST_TESTS
            if(talk132Measure)Talk132EndSample(false);
#endif
        }
        void Talk132Receive(int from,Net16Reader r){
            if(coop16.ReliableId>=0||r.Left!=(coop16Client?328:326)){r.Ok=false;return;}
            int id=coop16Client?r.Byte():from;
            int gen=coop16Client?r.Byte():0,circle=r.Byte(),seq=r.U16();
            if(id>=Net16Session.MaxPeers||!Talk132Codec.Valid(r.Data,r.At,r.Left)){r.Ok=false;return;}
            int at=r.At;r.At=r.End;
            if(!Talk132Live(id)||id==Coop16Me||!talk132VoiceRate[id].Allow(Coop16Now,26,6))return;
            if(!coop16Client)Talk132Route(id,circle,seq,r.Data,at);
            else if(from==0&&gen==Talk132Gen(id)&&circle==((talk132Call&(1<<id))!=0?talk132Circle:0))Talk132Play(id,seq,r.Data,at);
        }

        // A voice goes either to the call it was recorded for or to people nearby, never to both.
        bool Talk132Route(int id,int circle,int seq,byte[] data,int at){
            ref var line=ref talk132Board.lines[id];
            if(circle!=line.circle)return false;
            int group=line.group;
            bool known=Coop29Position(id,out var from),sent=false;
            var w=talk132Relay.Reset();
            w.Byte(Talk132Voice);w.Byte(id);w.Byte(coop16Gen[id]);w.Byte(circle);w.U16(seq);
            w.Bytes(data,at,Talk132Codec.Bytes);
            for(int to=0;to<Net16Session.MaxPeers;to++){
                if(to==id||!Talk132Live(to))continue;
                if(group!=0?(group&(1<<to))==0:(!known||!Coop29Position(to,out var dest)||(dest-from).sqrMagnitude>=1600))continue;
                if(to==0)Talk132Play(id,seq,data,at);
                else sent|=coop16.Talk132Send(to,w.Data,w.Length);
            }
            return sent;
        }

        void Talk132Play(int id,int seq,byte[] data,int at){
            if(coop16ServerOn||talk132Mode==0||(talk132Muted&(1<<id))!=0)return;
#if AMHERST_TESTS
            talk132Heard[id]++;
            if(talk132Probe&&seq%10==7){talk132Lost++;return;}
#endif
            var ear=talk132Ears[id]??=new Talk132Ear();
            ear.stream.Push(seq,data,at,Coop16Now);
        }

        void Talk132StartEar(Talk132Ear ear){
            var go=new GameObject("Friend voice");
            go.transform.SetParent(coop16Root,false);
            var source=ear.source=go.AddComponent<AudioSource>();
            source.loop=true;source.playOnAwake=false;source.dopplerLevel=0;
            // The listener follows the camera. Distance belongs to the player's body.
            source.rolloffMode=AudioRolloffMode.Linear;source.maxDistance=1001;source.minDistance=1000;
            source.priority=48;source.volume=0;
            source.clip=AudioClip.Create("Friend voice",Talk132Ring,1,Talk132Codec.Rate,false);
            source.Play();
        }

        void Talk132Pump(Talk132Ear ear,float dt){
            var source=ear.source;
            // A changed output device stops every source.
            if(!source.isPlaying){
                if(AudioListener.pause)return;
                source.Play();
            }
            int at=source.timeSamples,ahead=(ear.write-at+Talk132Ring)%Talk132Ring;
            // Start again just past the playhead after a long frame.
            if(ahead>Talk132Ring/2){
                ear.write=(at/Talk132Step+2)*Talk132Step%Talk132Ring;
                ahead=(ear.write-at+Talk132Ring)%Talk132Ring;
            }
            int lead=Mathf.Clamp(960+(int)(dt*1.5f*Talk132Codec.Rate),1280,3200);
            for(;ahead<lead;ahead+=Talk132Step){
                ear.stream.Read(talk132Chunk);
                source.clip.SetData(talk132Chunk,ear.write);
                // Wipe old speech well ahead, so a stall plays silence and never an echo.
                source.clip.SetData(talk132Quiet,(ear.write+Talk132Ring/2)%Talk132Ring);
                ear.write=(ear.write+Talk132Step)%Talk132Ring;
            }
        }

        void Talk132Silence(int id){
            talk132Levels[id]=0;
            var ear=talk132Ears[id];talk132Ears[id]=null;
            if(ear==null||!ear.source)return;
            ear.source.Stop();Destroy(ear.source.clip);Destroy(ear.source.gameObject);
        }

        bool Talk132Wall(Vector3 origin,Vector3 target){
            var line=target-origin;
            float length=line.magnitude;
            return length>.1f&&length<50&&Guns27Walls(origin,line/length,0,length).kind!=0;
        }
        static float Talk132Gain(float meters,bool wall,bool car)=>Mathf.Clamp01((40-meters)/36)*
            (wall?.32f:1)*(car?.45f:1);
        void Talk132Mix(int id,Talk132Ear ear,double now){
            var g=coop16Guests[id];
            bool phone=(talk132Call&(1<<id))!=0;
            var head=g.rig?.head;
            Vector3 pos=head&&head.gameObject.activeInHierarchy?head.position:g.at+Vector3.up*1.55f;
            var source=ear.source;
            source.transform.position=pos;
            source.spatialBlend=phone?0:1;
            ear.stream.Phone=phone;
            if(phone)ear.gain=talk132Speaker||!walking||Coop16Riding||aboard14?1:.78f;
            else if(!g.heard)ear.gain=0;
            else{
                float distance=(player-g.map).magnitude;
                int mine=Coop16Riding?coop16Seat:Bike29Riding||TriumphRiding||Lake27Mounted?-1:
                    !walking||aboard14?Coop16Me:-1;
                int theirs=g.pose.pose==Lake27BoatPose||Bike29Peer(g)?-1:
                    (g.flags&F16Riding)!=0&&g.seat>=0?g.seat:
                    (g.flags&(F16Walking|F16Triumph))==0||Coop29Phone(g)?id:-1;
                bool same=mine>=0&&mine==theirs;
                if(now>=ear.check&&distance<40){
                    var listener=activePerson?.head;
                    ear.check=now+.3;
                    bool inside=(g.flags&F16Indoors)!=0;
                    var room=rooms19Room?.room;
                    var local=room!=null?room.Local(g.map):default;
                    bool together=inside&&room!=null&&room.Walkable(local.x,local.y);
                    ear.wall=!same&&!together&&(inside||room!=null||
                        Talk132Wall(listener&&listener.gameObject.activeInHierarchy?listener.position:Guns27Chest(player,1),pos));
                }
                ear.gain=Talk132Gain(distance,!same&&ear.wall,!same&&(mine>=0||theirs>=0));
            }
            source.volume=Valley.Muted?0:ear.gain*talk132Volume*.1f;
        }
    }
}
