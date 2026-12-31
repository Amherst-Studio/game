using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        [System.Serializable] sealed class PoliceBook76 { [SerializeField] internal Voice76.Line76[] lines; }
        PoliceBook76 serverBook76,serverDogs81;
        readonly Transform[] roofs76=new Transform[Street13CopCount];
        string captionPolice76;
        int captionSpeaker76;

        void PoliceStart76(){
            // Dedicated hosts need the words, but never decode a clip.
            if(Valley.Headless){
                var path=Path.Combine(Application.streamingAssetsPath,"Sound","voices","police","pack.json");
                var dogs=Path.Combine(Application.streamingAssetsPath,"Sound","voices","dogs","pack.json");
                if(File.Exists(dogs))serverDogs81=JsonUtility.FromJson<PoliceBook76>(File.ReadAllText(dogs));
                if(File.Exists(path))serverBook76=JsonUtility.FromJson<PoliceBook76>(File.ReadAllText(path));
                return;
            }
            for(int i=0;i<roofs76.Length;i++){
                var t=roofs76[i]=new GameObject("Loudspeaker").transform;
                t.SetParent(street13Cops[i].go.transform,false);
                t.localPosition=Vector3.up*1.52f;
            }
        }
        Voice76.Line76 PolicePick76(string group,int voice){
            if(!Valley.Headless)return Voice76.Pick76(group,voice);
            var book=group.StartsWith("police.dog.",System.StringComparison.Ordinal)?serverDogs81:serverBook76;
            if(book?.lines==null)return null;
            Voice76.Line76 best=null;
            foreach(var l in book.lines)
                if(l.voice==voice&&l.group==group&&(best==null||l.last<best.last))best=l;
            if(best!=null)best.last=Time.unscaledTime;
            return best;
        }

        // The existing Say record carries an officer slot or a notice with a source index.
        // Index zero stays reserved for ordinary notices.
        void PoliceSend76(int speaker,int source,string words,int rank){
            bool foot=speaker<2000;
            var say=new Coop29Say{speaker=foot?2:0,index=foot?speaker-1000:source,text=words,tenths=rank,
                Face315Audience=foot&&rank>0?Face315Listener(speaker)+1:0};
            var w=Coop16Begin16(C29Say);
            say.Write(w);
            for(int seat=1;seat<coop16Guests.Length;seat++)
                if(Coop29Present(seat))coop16.Send(seat,w.Data,w.Length,true);
        }
        int airSource76,dispatchSource76;
        void PoliceCut76(int speaker,int source=0){
            if(speaker==2100&&source!=airSource76||speaker==2200&&source!=dispatchSource76)return;
            Voice76.Hush76(speaker);
            if(captionSpeaker76==speaker&&toast==captionPolice76)toastUntil=0;
            if(coop29Line.speaker==2&&speaker==1000+coop29Line.index)coop29LineUntil=0;
        }
        void PoliceHush76(int speaker,int source=0){
            if(coop16On&&!coop16Client)PoliceSend76(speaker,source==0?speaker:source,"",0);
            PoliceCut76(speaker,source);
        }
        // A reliable order can beat the first pose snapshot. Never play it at the old spawn.
        readonly Coop29Say[] waitingPolice76=new Coop29Say[Street13OfficerCount+Street13CopCount+2];
        readonly float[] waitUntil76=new float[Street13OfficerCount+Street13CopCount+2];
        int waitingMask76;
        void PolicePending76(){
            for(int i=0;waitingMask76!=0&&i<waitingPolice76.Length;i++){
                if((waitingMask76&(1<<i))==0)continue;
                waitingMask76&=~(1<<i);
                if(Time.unscaledTime<waitUntil76[i])PoliceHear76(waitingPolice76[i],true);
            }
        }
        bool PoliceHear76(in Coop29Say say,bool retry=false){
            bool foot=say.speaker==2;
            if(!foot&&(say.speaker!=0||say.index<2000))return false;
            int source=foot?1000+say.index:say.index;
            if(source>=2300){
                if(source-2300!=(Coop16Riding?coop16Seat:Coop16Me))return true;
                if(say.tenths==0)PoliceCut76(2201);
                else if(Voice76.Find76(say.text) is Voice76.Line76 cabin&&cabin.voice==106&&cabin.female)
                    PolicePlay76(cabin,2201,2201,Valley.CamPos,1);
                return true;
            }
            int speaker=source>=2200?2200:source>=2100?2100:source;
            int slot=foot?say.index:speaker>=2100?Street13OfficerCount+Street13CopCount+(speaker==2200?1:0):
                Street13OfficerCount+source-2000;
            if((uint)slot>=waitingPolice76.Length)return true;
            waitingMask76&=~(1<<slot);
            if(say.tenths==0){PoliceCut76(speaker,source);return true;}
            var l=Voice76.Find76(say.text);
            if(l==null||l.voice<100||l.voice>106||l.female!=(l.voice==103||l.voice==104||l.voice==106))return true;
            if(speaker==2100&&l.voice!=105||speaker==2200&&l.voice!=106)return true;
            int car=source-(speaker==2200?2200:2000);
            if(!foot&&speaker!=2100&&(uint)car>=roofs76.Length)return true;
            if(speaker==2100&&source-2100>=fleet73.Length)return true;
            bool present=foot?street13Officers[say.index]?.on==true:speaker==2100?
                fleet73[source-2100].active73:street13Cops[car]?.on==true;
            // The body or the driver may come a moment after the words.
            bool ready=foot?street13Officers[say.index]?.rig?.person:speaker>=2100||roofs76[car]&&DriverVoice76(car)!=0;
            if(!present||!ready||!l.clip){
                waitingPolice76[slot]=say;
                if(!retry)waitUntil76[slot]=Time.unscaledTime+.5f;
                waitingMask76|=1<<slot;
                return true;
            }
            Vector3 at;
            if(foot){
                var o=street13Officers[say.index];
                if(o?.rig==null||l.female!=o.rig.person.female||l.voice!=OfficerVoice76(say.index))return true;
                at=o.rig.head.position;
            }else if(speaker==2100){
                at=fleet73[source-2100].pos73;
            }else{
                if(!roofs76[car]||speaker!=2200&&l.voice!=DriverVoice76(car))return true;
                at=roofs76[car].position;
            }
            PolicePlay76(l,speaker,source,at,say.tenths,say.Face315Audience-1);
            return true;
        }
        bool PoliceSay76(string group,int voice,int speaker,Vector3 at,int rank){
            if(voice<100||voice>106||coop16Client)return false;
            var l=PolicePick76(group,voice);
            if(l==null||l.female!=(voice==103||voice==104||voice==106))return false;
            int source=speaker==2100?2100+Coop29Quarry:speaker==2200?2200+DispatchCar76():speaker;
            if(speaker==2200&&source<2200)return false;
            bool share=coop16On;
            if(share)PoliceSend76(speaker,source,l.text,rank);
            // A distant or muted host must still advance the pursuit for nearby guests.
            return !Valley.Headless&&PolicePlay76(l,speaker,source,at,rank)||share;
        }
        bool PolicePlay76(Voice76.Line76 l,int speaker,int source,Vector3 at,int rank,int Face315Seat=-1){
            bool foot=speaker<2000;
            Transform follow=null;
            float reach=45;
            if(foot){
                follow=street13Officers[speaker-1000].rig.head;
                if(rank>=2)PoliceCut76(speaker);
            }else if(speaker<2100){
                follow=roofs76[speaker-2000];reach=140;
            }else if(speaker==2100){reach=220;follow=fleet73[source-2100].view73?.Speaker76;}
            else if(speaker==2200)follow=roofs76[source-2200];
            else follow=lens.transform;
            if(speaker>=2000&&speaker<=2200&&(at-Valley.CamPos).sqrMagnitude<=reach*reach)
                Voice76.Hush76(2201);
            if(!Voice76.Play76(l,speaker,rank,at,reach,follow,Face315Seat:Face315Seat))return false;
            if(speaker==2100){
                airSource76=source;
                var d83=townAudio?.Director23;
                if(d83!=null){
                    float h83=at.y-Valley.CamPos.y+d83.world.Height;
                    d83.Once83("cars/d83radio0",at.x,-at.z,h83,-6,0);
                    d83.Once83("cars/d83radio1",at.x,-at.z,h83,-6,l.clip.length);
                }
            }
            if(speaker==2200)dispatchSource76=source;
            PatrolSpeaking76(speaker);
            float duration=Mathf.Clamp(l.clip.length+.3f,1.4f,3);
            if(foot){
                Coop29ShowLine(new Coop29Say{speaker=2,index=speaker-1000,text=l.text,tenths=Mathf.RoundToInt(duration*10)});
            }else if(speaker<=2100&&!mutedView22&&!HoldNotices36){
                // Tell routes to the quarry during guest simulation. This caption belongs to the listener.
                captionSpeaker76=speaker;
                notice46=false;toastLiteral=toastDisplay=null;
                toast=captionPolice76=l.text;toastUntil=Time.unscaledTime+duration;
            }
            return true;
        }
    }
}
