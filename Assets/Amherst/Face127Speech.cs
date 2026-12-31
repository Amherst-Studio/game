using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The voice bank stays compressed. The 50 Hz tracks use five bits for jaw and three for spread.
        static Task<byte[]> face127Speech;
        internal static void Face127LoadSpeech(){
            string file=Path.Combine(Application.streamingAssetsPath,"Face127.bytes");
            face127Speech=Task.Run(()=>File.ReadAllBytes(file));
        }

        static void Face127Track(Voice76.Line76 take,out int start,out int end){
            start=end=0;
            if(take?.file==null||face127Speech?.Status!=TaskStatus.RanToCompletion)return;
            byte[] bank=face127Speech.Result;
            if(bank.Length<16||BitConverter.ToUInt32(bank,0)!=0x37323146)return;
            // File plus cast ID distinguishes different performances of the same words.
            uint key=2166136261u^(uint)take.voice;
            foreach(char c in take.file)key=unchecked((key^c)*16777619u);
            int lo=0,hi=BitConverter.ToInt32(bank,4);
            if(hi>(bank.Length-16)/8)return;
            while(lo<hi){
                int mid=(lo+hi)/2, at=8+8*mid;
                uint found=BitConverter.ToUInt32(bank,at);
                if(found<key)lo=mid+1;
                else if(found>key)hi=mid;
                else{
                    int first=BitConverter.ToInt32(bank,at+4),last=BitConverter.ToInt32(bank,at+12);
                    if(first>0&&last>first&&last<=bank.Length){start=first;end=last;}
                    return;
                }
            }
        }

        struct Face127Line
        {
            internal int speaker,start,end;
            internal Speaker428? owner;
            internal Transform head,follow;
            internal Vector3 at,mood;
            internal string text;
            internal string Face315Group;
            internal int Face315Seat;
            internal AudioSource source;
            internal AudioClip clip;
            internal byte[] live;
            internal float began,duration,secondsPerSample;
            internal int face132Cursor;
            internal float face132Beats,face132Start;
        }
        // Allow for the whole Voice76 pool plus nearby text bubbles.
        readonly Face127Line[] face127Lines=new Face127Line[32];
        int face127LineCount,face127LineFrame=-1;

        static bool Face127Has(string s,string word)=>s!=null&&s.IndexOf(word,StringComparison.OrdinalIgnoreCase)>=0;
        static Vector3 Face127Tone(string group,string text){
            if(Face127Has(group,"angry"))return new Vector3(1,0,0);
            if(Face127Has(group,"annoyed")||Face127Has(group,"commanding"))return new Vector3(.60f,0,0);
            if(Face127Has(group,"afraid")||Face127Has(group,"hurt"))return new Vector3(0,1,0);
            if(Face127Has(group,"tense")||Face127Has(group,"urgent"))return new Vector3(0,.55f,0);
            if(Face127Has(group,"amused")||Face127Has(group,"joke")||Face127Has(group,"cheer")
                ||Face127Has(text,"ha!")||Face127Has(text,"haha"))return new Vector3(0,0,.85f);
            return default;
        }

        void Face127Talk(in Conversation22 c){
            var spoken=c.Spoken;
            int slot=spoken.by=='b'?c.b:c.a;
            if(spoken.by!='p'&&(uint)slot>=FolkCapacity+Street13OfficerCount)return;
            if(coop16On&&Coop29OwnCrowd&&spoken.by!='p'&&(uint)slot<FolkCapacity&&
                Coop29Speak(1,folks[slot].id,folks[slot].map,spoken.text,spoken.seconds,true))return;
            int speaker=spoken.by=='p'?1:slot>=FolkCapacity?1000+slot-FolkCapacity:~folks[slot].id;
            string mood=c.scene.kind==TalkKind22.insult?"angry":WordCue76(c.response?.when??c.scene.when);
            Face127Say(speaker,null,default,spoken.text,mood,duration:spoken.seconds);
        }

        void Face127Remove(int i){
            var live=face127Lines[i].live;
            if(live!=null)Array.Clear(live,0,live.Length);
            face127Lines[i]=face127Lines[--face127LineCount];
            face127Lines[face127LineCount]=default;
        }
        internal void Face127Stop(string text){
            for(int i=face127LineCount-1;i>=0;i--)
                if(face127Lines[i].secondsPerSample==0&&face127Lines[i].text==text)
                    face127Lines[i].duration=0;
        }

        void Face127Refresh(){
            int frame=Time.frameCount;
            if(face127LineFrame==frame)return;
            face127LineFrame=frame;
            for(int i=face127LineCount-1;i>=0;i--){
                ref var line=ref face127Lines[i];
                if(line.secondsPerSample>0
                    ? !line.source||line.source.clip!=line.clip||!line.source.isPlaying&&!AudioListener.pause
                    : Valley.Time-line.began>=line.duration)Face127Remove(i);
            }
        }

        // Resolve after the cast has its final pose, before both turns and mouth sampling.
        CastRig Resolve428(ref Face127Line line){
            int id=line.speaker;
            Transform head=line.head;
            if(line.owner is Speaker428 owner){
                if(owner.folk is int folk)head=Face127Head(~folk,null,default);
                else if(owner.place>0)head=Face127EventRig(owner.place-1)??head;
                else if(owner.Actor?.body?.rig is CastRig body)head=body.head;
                else if(id==1||id is >=1000 and <2100 or >=3000 and <3100 or >=300000 and <300100)
                    head=Face127Head(id,null,line.at);
            }else if(!head)head=Face127Head(id,line.follow,line.at);

            line.head=head;
            if(!head||!Face315Rigs.TryGetValue(head,out var rig)){
                if(line.owner.HasValue)line.head=null;
                return null;
            }
            bool wrong=line.owner is Speaker428 bound ? !bound.Matches(rig) : id<0&&rig.Face315Folk?.id!=~id;
            if(wrong){
                line.head=null;
                return null;
            }
            line.owner??=new Speaker428(rig);
            line.follow=null;
            return rig;
        }

        // The double's copied voice is already in memory. Only its short envelope survives this call.
        readonly byte[] face127EchoFrames=new byte[256];
        internal void Face127Echo(AudioSource voice,float[] sound){
            var head=echo17Rig?.head;
            if(head&&!voice.mute)Face127Say(1271700,head,head.position,null,null,voice,echo:sound);
        }
        void Face127EchoTrack(ref Face127Line line,float[] pcm){
            const int step=Echo17Sound.Rate/50;
            line.live=face127EchoFrames;
            line.start=1;
            line.end=Mathf.Min(line.live.Length,1+(pcm.Length+step-1)/step);
            for(int i=2;i<line.end-1;i++){
                int at=(i-1)*step;
                float power=0;
                for(int k=at;k<at+step;k+=4)power+=pcm[k]*pcm[k];
                float rms=Mathf.Sqrt(power*(4f/step));
                line.live[i]=(byte)Mathf.RoundToInt(31*Mathf.Clamp01((rms-.005f)/(Echo17Sound.Loudness*2)));
            }
        }
        internal void Face127Say(int speaker,Transform follow,Vector3 at,string text,string group,
            AudioSource source=null,float duration=0,Voice76.Line76 take=null,float[] echo=null,int Face315Seat=-1){
            if(Valley.Headless||echo==null&&string.IsNullOrEmpty(text)||!source&&duration<=0)return;
            Face127Refresh();
            var next=new Face127Line{
                speaker=speaker,follow=follow,at=at,text=text,mood=Face127Tone(group,text),
                Face315Group=group,Face315Seat=Face315Seat==-1?Face315Listener(speaker):Face315Seat,
                source=source,began=Valley.Time,duration=duration
            };
            var rig=Resolve428(ref next);
            var head=next.head;
            for(int i=face127LineCount-1;i>=0;i--){
                ref var prior=ref face127Lines[i];
                if(head&&head==prior.head)Resolve428(ref prior);
                if((!head||head!=prior.head)&&(speaker==0||speaker!=prior.speaker)&&(!source||prior.source!=source))continue;
                // A caption can arrive just after the recording it describes.
                if(!source&&prior.source&&prior.source.isPlaying&&prior.source.clip==prior.clip&&
                    (rig==null||!prior.owner.HasValue||prior.owner.Value.Matches(rig)))return;
                Face127Remove(i);
            }
            if(face127LineCount==face127Lines.Length)return;
            ref var line=ref face127Lines[face127LineCount++];
            line=next;
            if(!source){
                // A guest can receive the actor after the caption has started.
                if(speaker==Voice133Channel&&text==missions13Said1&&missions13SaidLeft>0)
                    line.began-=Mathf.Max(0,duration-missions13SaidLeft);
                if(speaker is 1271000 or 1271001 or Voice133Channel){
                    for(int i=0;i<text.Length;i++)line.face132Beats+=Face132Beat(text[i]);
                }
                line.duration=speaker==Voice133Channel?duration:Mathf.Min(duration,.22f+.082f*(line.face132Beats>0?line.face132Beats:text.Length));
                return;
            }
            line.clip=source.clip;
            line.duration=line.clip.length;
            line.secondsPerSample=1f/line.clip.frequency;
            if(echo!=null)Face127EchoTrack(ref line,echo);
            else Face127Track(take,out line.start,out line.end);
        }

        static float Face132Beat(char c)=>char.ToLowerInvariant(c) switch{
            '.' or '?' or '!'=>2.45f,
            ',' or ':' or ';'=>1.85f,
            ' '=>.58f,
            '\'' or '\u2019'=>.16f,
            'a' or 'e' or 'i' or 'o' or 'u' or 'y'=>1.33f,
            'm' or 'b' or 'p'=>1.12f,
            _=>.79f
        };
        static float Face132Position(ref Face127Line line,float fraction){
            if(line.face132Beats==0)return fraction*line.text.Length;
            float at=line.face132Beats*fraction;
            if(at<line.face132Start){line.face132Cursor=0;line.face132Start=0;}
            int i=line.face132Cursor;
            float width=Face132Beat(line.text[i]);
            while(at>=line.face132Start+width&&i+1<line.text.Length){
                line.face132Start+=width;
                width=Face132Beat(line.text[++i]);
            }
            line.face132Cursor=i;
            return i+(at-line.face132Start)/width;
        }

        static Vector2 Face127Letter(string text,int i){
            if((uint)i>=text.Length)return default;
            char c=char.ToLowerInvariant(text[i]);
            return c switch{
                'm' or 'b' or 'p'=>default,
                'e' or 'i' or 'y'=>new Vector2(.48f,.77f),
                'a'=>new Vector2(.81f,.27f),
                'o' or 'u'=>new Vector2(.57f,0),
                _=>char.IsLetterOrDigit(c)?new Vector2(.23f,.16f):default
            };
        }

        bool Face127Speaking(Transform head){
            for(int i=0;i<face127LineCount;i++)if(ReferenceEquals(face127Lines[i].head,head))return true;
            return false;
        }

        bool Face127Sample(Transform head,out float open,out float wide,out float angry,
            out float afraid,out float amused,out int sample){
            open=wide=angry=afraid=amused=0;
            sample=0;
            for(int i=0;i<face127LineCount;i++){
                ref var line=ref face127Lines[i];
                if(!ReferenceEquals(line.head,head))continue;
                float t=Valley.Time-line.began;
                if(line.secondsPerSample>0){
                    if(!line.source.isPlaying||line.source.clip!=line.clip)return false;
                    sample=line.source.timeSamples;
                    t=sample*line.secondsPerSample;
                }
                if(t>=line.duration)return false;
                float strength=Mathf.SmoothStep(0,1,Mathf.Min(t*8,(line.duration-t)*6));
                angry=line.mood.x*strength;
                afraid=line.mood.y*strength;
                amused=line.mood.z*strength;
                if(line.start!=0){
                    byte[] bank=line.live??face127Speech.Result;
                    float frame=Mathf.Clamp(t*50-.5f,0,line.end-line.start-1);
                    int j=line.start+(int)frame;
                    byte a=bank[j],b=bank[Math.Min(j+1,line.end-1)];
                    float f=frame-(int)frame;
                    open=Mathf.LerpUnclamped(a&31,b&31,f)*(1f/31);
                    wide=Mathf.LerpUnclamped(a>>5,b>>5,f)*(1f/7);
                }else{
                    // Hold the center of each consonant so the lips meet on m, b and p.
                    float pos=Face132Position(ref line,t/line.duration)-.5f;
                    int j=Mathf.FloorToInt(pos);
                    var mouth=Vector2.LerpUnclamped(Face127Letter(line.text,j),Face127Letter(line.text,j+1),
                        Mathf.SmoothStep(0,1,(pos-j-.18f)/.64f));
                    float fade=Mathf.Clamp01(Mathf.Min(t*24,(line.duration-t)*16));
                    open=mouth.x*fade;wide=mouth.y*fade;
                }
                return true;
            }
            return false;
        }
    }
}
