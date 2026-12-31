using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Speaker numbers come from Voice76. A pooled head may belong to someone else next frame.
        Transform Face127Head(int speaker,Transform follow,Vector3 at){
            if(speaker==1)return activePerson?.head;
            int seat=speaker>=300000?speaker-300000:speaker-3000;
            if((uint)seat<coop16Guests.Length){
                var g=coop16Guests[seat];
                return g!=null&&g.here&&g.heard?g.rig?.head:null;
            }
            if((uint)(speaker-1000)<Street13OfficerCount){
                var o=street13Officers[speaker-1000];
                return o!=null&&o.on&&!o.guns27Dead&&o.rag==null?o.rig?.head:null;
            }
            if((uint)(speaker-2000)<Street13CopCount){
                // The sound follows the loudspeaker on the roof, the mouth belongs to the driver.
                foreach(var g in figures23)
                    if(g!=null&&g.seat==Seat23.Driver&&g.key==-100-(speaker-2000))return g.rig?.head;
                return null;
            }
            if(speaker==0||speaker is >=2100 and <3000)return null;
            if(Cine132Active&&follow&&follow==cine132Body.rig.head)return follow;
            // A scene change can replace the body in the middle of a line.
            if(speaker==Voice133Channel)return follow?follow:Face127MissionHead();
            if(speaker is 840370 or 200360 or
                >=200340 and <=200349 or >=84700 and <=84706){
                if(follow&&Face127Known(follow))return follow;
                if(speaker!=84702)return Events16Host.Live?.Face127EventHead();
            }
            if(speaker<0){
                if(!folkReady)return null;
                for(int k=0;k<folkNearCount;k++){
                    int slot=folkNearPick[k];
                    var f=folks[slot];
                    if(f.id==~speaker&&f.alive&&f.near>=0&&folkPoolUser[f.near]==slot&&
                       f.rag==null&&!Guns27Dead(f))return folkPool[f.near]?.head;
                }
                return null;
            }
            if(follow)return follow;
            // Named people at a counter, on a court or in the paddock have a world position.
            return at==default?null:Face127Nearest(at,.72f);
        }

        // A guest may have the body before the cast has assigned it to this actor.
        static Transform MissionHead428(Missions13Actor actor){
            var rig=actor.body?.rig;
            return rig?.Face315Mission==actor?rig.head:null;
        }

        Transform Face127MissionHead(){
            if(missions13==null||string.IsNullOrEmpty(missions13Speaker))return null;
            if(Cine132Active&&missions13Speaker==cine132Who)return cine132Body.rig.head;
            if(candidoMan!=null&&candidoMan.name==missions13Speaker&&candidoLineLeft>0)
                return MissionHead428(candidoMan);
            if(introShotIndex>=0&&missions13Givers!=null){
                var giver=missions13Givers[introShotIndex];
                if(giver!=null&&giver.name==missions13Speaker)return MissionHead428(giver);
            }
            for(int k=0;k<missions13.CastCount;k++){
                var a=missions13Actors[k];
                if(a!=null&&a.here&&!a.down&&a.name==missions13Speaker)return MissionHead428(a);
            }
            return null;
        }

        // An actor snapshot can arrive after the mission line.
        bool face127MissionPending;
        float voice133Duration;
        void Face127MissionLine(){
            if(missions13SaidLeft<=0){face127MissionPending=false;return;}
            var head=Face127MissionHead();
            if(!head)return;
            face127MissionPending=false;
            var take=Voice76.Find76(missions13Said1,Caller76(missions13Speaker));
            var source=take==null?null:Voice76.Source76(Voice133Channel,take,out _);
            Face127Say(Voice133Channel,head,head.position,missions13Said1,take?.group,source,voice133Duration,take);
        }

        internal Transform Face127EventRig(int folk)=>folk>=0?PerformerOdd84(folk,-1)?.head:null;
    }

    public sealed partial class Events16Host
    {
        string face127Text,face127Mood,face127Started;
        int face127Actor=-1;

        // Both the leader and observers bind this cast before drawing the scene.
        void Face127EventLine(){
            if(events16SayLeft<=0||string.IsNullOrEmpty(events16Say)){Face127EventEnd();return;}
            if(face127Started==events16Say)return;
            if(face127Started!=null){events16Game.Face127Stop(face127Started);face127Started=null;}
            var head=Face127EventHead();
            if(!head)return;
            face127Started=face127Text;
            // A guest gets five seconds for every caption. Use the original cue length for speech.
            float duration=events16SayLeft;
            if(events16Kind is >=53 and <=63)
                duration=Mathf.Min(duration,events16Kind is >=56 and <=58?3.65f:4);
            events16Game.Face127Say(1271000+face127Actor,head,head.position,face127Text,face127Mood,duration:duration);
        }
        void Face127EventEnd(){
            if(face127Text==null)return;
            if(face127Started!=null)events16Game?.Face127Stop(face127Started);
            face127Text=face127Mood=face127Started=null;
            face127Actor=-1;
        }
        internal Transform Face127EventHead(){
            if(!events16LiveOn||events16SayLeft<=0||events16Game==null)return null;
            if(face127Text!=events16Say){
                face127Text=events16Say;
                face127Actor=Face127Role(out string direction);
                face127Mood=direction switch{
                    "angry" or "indignant" or "outraged" or "furious" or "stern" or "cross" or
                    "offended" or "exasperated" or "commanding" or "imperious"=>"angry",
                    "defensive" or "suspicious" or "muttering" or "strained"=>"annoyed",
                    "frightened" or "alarmed" or "panicked" or "worried" or "anxious" or "tense" or
                    "urgent" or "shaken" or "uneasy" or "startled" or "flustered"=>"afraid",
                    "amused" or "delighted" or "pleased" or "cheerful" or "rapturous" or
                    "proud" or "relieved" or "fond" or "playful" or "satisfied" or "sly" or
                    "triumphant" or "teasing" or "impressed" or "encouraging"=>"amused",
                    "tentative" or "hurt" or "wary" or "puzzled" or "breathless" or "awed" or "amazed"=>"tense",
                    _=>null
                };
            }
            if((uint)face127Actor>=Events16FolkMax||!events16Folk[face127Actor].on||events16Folk[face127Actor].down)return null;
            return events16Game.Face127EventRig(face127Actor);
        }
        internal static int Face132Role(int kind,string text,out string mood){
            mood=null;
            if(Quest84Of(kind) is Civic124Story civic){
                foreach(var row in civic.Face127Lines)if(row.text==text){mood=row.mood;return row.folk;}
            }else if(kind is >=56 and <=58){
                foreach(var row in linesValley127[kind-56])
                    if(row.text==text){mood=row.mood;return row.who&1;}
            }else if(kind is 62 or 63){
                int first=(kind-62)*8;
                for(int i=first;i<first+8;i++){
                    var row=linesVerse127[i];
                    if(row.text==text){mood=row.mood;return row.folk;}
                }
            }
            return -1;
        }
        int Face127Role(out string mood){
            mood=null;
            if(events16Kind==Lord124Kind){
                foreach(var row in Lord124Lines)if(row.text==events16Say){mood=row.mood;return row.actor;}
                return -1;
            }
            if(events16Kind is >=40 and <=42 or >=53 and <=63)
                return Face132Role(events16Kind,events16Say,out mood);
            if(events16Kind is >=43 and <=45){
                foreach(var row in Routes124Lines)if(row.text==events16Say){mood=row.mood;return row.folk;}
                return -1;
            }
            if(events16Kind is >=46 and <=48){
                foreach(var row in linesCampus124[events16Kind-46])if(row.text==events16Say){mood=row.mood;return row.speaker&1;}
                return -1;
            }
            if(events16Kind is >=49 and <=51){
                foreach(var row in linesExhibits124)if(row.text==events16Say){mood=row.mood;return row.actor&1;}
                return -1;
            }
            if(events16Kind is >=35 and <=39){
                for(int i=0;i<namesOdd84.Length;i++)if(events16Who==namesOdd84[i])return i is 2 or 5 or 7?1:0;
                return -1;
            }
            if(events16Kind is >=30 and <=34){
                foreach(var row in LinesRoad84)if(row.text==events16Say)return row.voice==362?1:0;
                return -1;
            }
            if(events16Kind==Events20Protest)return Events16FindFolk(events16Who switch{
                "Suit"=>Events20RoleSuit,"Officer"=>Events20RoleOfficer,"Counter-protester"=>Events20RoleCounter,
                _=>Events20RoleProtester
            });
            return events16Who switch{
                "Note" or "PARTING GIFT" or "Swim race" or ""=>-1,
                "Thief" or "Driver B" or "Partner" or "Parking officer" or "Pedestrian"=>1,
                "Owner" when events16Kind==Events20Tow=>1,
                "Mugger"=>Events16FindFolk(Events20RoleMugger),
                _=>0
            };
        }
    }
}
