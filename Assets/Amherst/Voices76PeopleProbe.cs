#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Word=Amherst.TalkWord22;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int attempts76,spoken76,badSex76,badMood76,repeats76,peak76,failed76;
        bool probing76,finished76;
        int reactionId76;
        Voice76.Line76 reactionLine76;
        readonly Dictionary<string,float> history76=new Dictionary<string,float>();
        int label124Speaker;
        string drawn76;
        int frame76;
        Vector3 head76;
        Rect box76;
        internal void Drawn76(string words,Vector3 head,Rect box){
            if(!probing76||words!=reactionLine76?.text)return;
            drawn76=words;head76=head;box76=box;frame76=Time.frameCount;
        }
        void Heard76(int slot,Voice76.Line76 line){
            if(!probing76)return;
            var f=folks[slot];
            if(line.female!=(folk9Female[f.rig]!=0)||line.voice!=Cast76(f))badSex76++;
            if(history76.TryGetValue(line.text,out float at)&&Time.unscaledTime-at<60)repeats76++;
            history76[line.text]=Time.unscaledTime;
            string group=line.group;
            bool fear=group.EndsWith(".afraid",System.StringComparison.Ordinal);
            if(f.flee>0&&!fear&&group!=Run76&&group!=Hurt76||
                f.pinned&&f.act==Doing.Phone&&group!=Call76||
                f.bump>0&&group!=Bump76&&!fear&&group!=Hurt76||
                group==Fight76&&!f.pinned&&f.life21==0||group==Run76&&f.flee<=0||
                group==Hurt76&&f.guns27HurtId!=f.id||
                group=="people.insult.angry"&&current22.scene?.kind!=TalkKind22.insult)badMood76++;
            spoken76++;
            peak76=Mathf.Max(peak76,Voice76.Count76(out _));
        }
        void CheckPeople76(bool good,string message){
            if(!good)failed76++;
            Debug.Log((good?"PROBE PASS ":"PROBE FAIL ")+message);
        }
        IEnumerator PeopleProbe76(){
            float deadline=Time.realtimeSinceStartup+120;
            while((!Voice76.Ready76||memory22==null||!folkReady)&&Time.realtimeSinceStartup<deadline)yield return null;
            CheckPeople76(Voice76.Ready76&&memory22!=null&&folkReady,"loaded="+Voice76.Loaded76+" missing="+Voice76.Failed76);
            if(failed76!=0)yield break;
            Talk16ProbeTakeControl();
            mute=false;
            var spot=new Vector2(-389.5f,1575);
            Valley.RequestHour(12.5f,true);Valley.RequestWeather(0,true);
            Talk16ProbeStand(spot,0);
            for(int i=0;i<360&&(i<40||Talk16ProbeQueued);i++)yield return null;
            if(!ProbePavement22(spot,out var pavement,out float bearing)){CheckPeople76(false,"pavements=0");yield break;}
            Talk16ProbeStand(pavement,bearing);
            for(int i=0;i<180&&(i<40||Talk16ProbeQueued);i++)yield return null;
            var ahead=Direction(bearing);
            var center=player+ahead*3;
            FolkClear();
            TalkSuspend22(Valley.Time);interrupted22=default;
            // Only the strip along the sidewalk was checked for walls.
            for(int i=0;i<6;i++){
                var f=FolkMake(i,center+ahead*i*1.4f,bearing+Mathf.PI);
                f.state=FolkState.Standing;f.clock=500;f.jogger=false;f.pace=0;f.face=player;
                f.act=Doing.Talk;f.wear=0;f.group=++groupSerial;
                TalkKnow22(i).leaveAlone=Valley.Time+125;
            }
            HoldCamera(data.World(player+ahead*.35f,1.52f),data.World(center,1.28f),62);
            string[] labels={"bump","honk","gun"};
            Word[] events={Word.bumped,Word.honked,Word.shot};
            string[] groups={Bump76,Horn76,Gun76};
            attempts76=0;probing76=true;
            Voice76.ticks76=0;Voice76.frames76=0;
            float start=Time.realtimeSinceStartup;
            int step=0;
            var end124Label=new WaitForEndOfFrame();
            while(Time.realtimeSinceStartup-start<120){
                yield return null;
                peak76=Mathf.Max(peak76,Voice76.Count76(out _));
                if(step>=6||Time.realtimeSinceStartup-start<3+step*20)continue;
                int k=step%3;int slot=step++;
                // Put each witness first in line and let the head pose settle before the cue.
                for(int i=0;i<6;i++){
                    var witness=folks[(slot+i)%6];
                    witness.map=center+ahead*i*1.4f;
                    witness.lift=folkWalks.Lift(witness.map);
                }
                TalkSuspend22(Valley.Time);
                ambientAt22=reactionAt22=Valley.Time+2;
                yield return null;
                yield return null;
                var f=folks[slot];
                label124Speaker=f.id;
                reactionLine76=null;drawn76=null;frame76=-1;
                if(k==0){f.bump=.45f;f.bumpWay=ahead;}
                Events20ProbeOfferDrop();                       // a mission call mutes the street
                int before=spoken76;
                TalkDeed22(events[k],slot);
                // Match the rendered frame to this speaker, even when audio starts late.
                float until124Label=Time.realtimeSinceStartup+1;
                do{
                    yield return end124Label;
                    if(frame76==Time.frameCount&&Voice76.Audible76(100000+label124Speaker,reactionLine76))break;
                }while(Time.realtimeSinceStartup<until124Label);
                Vector3 pt=lens.WorldToScreenPoint(head76);
                float x=pt.x/Hud.Scale,y=Hud.H-pt.y/Hud.Scale;
                bool visible=frame76==Time.frameCount&&pt.z>0&&x>0&&x<Hud.W&&y>0&&y<Hud.H&&
                    box76.yMax<=y+3&&Mathf.Abs(box76.center.x-x)<box76.width*.55f;
                string expected80=groups[k]==Gun76&&Cast76(f)%4==1&&activePerson!=null&&activePerson.person&&
                    activePerson.person.female?"people.gunWoman.afraid":groups[k];
                CheckPeople76(visible&&spoken76>before&&reactionId76==f.id&&reactionLine76?.group==expected80&&
                    drawn76==reactionLine76.text&&Voice76.Audible76(100000+f.id,reactionLine76),
                    $"{labels[k]} event={step} voice={reactionLine76?.voice} group={reactionLine76?.group} expected={expected80} head={x:F0},{y:F0} bottom={box76.yMax:F0} frame={frame76}");
                SaveView("people76-"+labels[k]+(step>3?"-2":"")+".png");
            }
            probing76=false;
            double ms=1000.0*Voice76.ticks76/System.Diagnostics.Stopwatch.Frequency/Mathf.Max(1,Voice76.frames76);
            long bytes=Voice76.Memory76();
            CheckPeople76(spoken76>=6&&attempts76>0,$"spoken={spoken76}/{attempts76} share={100f*spoken76/Mathf.Max(1,attempts76):F1}%");
            CheckPeople76(badSex76+badMood76+repeats76==0&&peak76<=3,$"wrong sex={badSex76} mood={badMood76} repeats={repeats76} peak={peak76}");
            CheckPeople76(Voice76.frames76>0&&ms<.1&&Voice76.Failed76==0,$"player mean={ms:F4}ms frames={Voice76.frames76} all clips={bytes} bytes");
            finished76=true;
        }
    }
}
#endif
