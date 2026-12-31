using UnityEngine;
using Word = Amherst.TalkWord22;
using Kind = Amherst.TalkKind22;
using Line = Amherst.Voice76.Line76;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool ClosedCar76=>Radio15InCabin&&!TriumphRiding&&!Bike29Riding;
        internal static float Named76(int voice,string words,float seconds,Vector3 at,bool radio=false,int person=0,Transform face127Head=null,int Face315Seat=-1){
            var line=Voice76.Find76(words,voice);
            int speaker=person!=0?100000+person:200000+voice;
            if(Voice76.Fresh76(line)){
                Voice76.StopCivilian76(speaker);
                if(Voice76.Play76(line,speaker,Rank76(line.group),at,40,face127Head,radio,face127Actor:person!=0?~person:0,Face315Seat:Face315Seat))return line.clip.length;
            }
            if(!radio||face127Head)Game?.Face127Say(person!=0?~person:speaker,face127Head,at,words,line?.group,duration:seconds,Face315Seat:Face315Seat);
            return seconds;
        }
        static int Racer76(string name)=>name=="Danny"?302:name=="Bah"?303:-1;
        static int Caller76(string name)=>name switch{
            "Wendell Ploof"=>1400,
            "The machine"=>1401,
            "The driver"=>1402,
            "Candido Vega"=>301,
            "Tomas Vega"=>1404,
            "Sterling Blaine"=>1405,
            "Hattie Crumhorn"=>300,
            "Marnie Quillfeather"=>1407,
            "Osgood Pell"=>1408,
            "Dob Pennywhistle"=>1409,
            "Someone in slippers"=>1410,
            "Someone with a cello"=>1411,
            "Someone in a cape"=>1412,
            "Wilhelmina Puddifoot"=>1413,
            "Ambrose Puddifoot"=>1414,
            "Rufus Thistledown"=>1415,
            "Pim Gallowglass"=>1416,
            "Posy Marrowfat"=>1417,
            "Basil Butterknuckle"=>1418,
            "Nell Snickerby"=>1419,
            "Gil Fiddlestick"=>1420,
            "Professor Ottoline Brack"=>1421,
            "Quillon Underbough"=>1422,
            "Fern Applequist"=>1423,
            "Mortimer Swoop"=>1424,
            "Tansy Kettlewhip"=>1425,
            "Jasper Wobbleton"=>1426,
            "Lindqvist Oats"=>1427,
            "Barnaby Sprocket"=>1428,
            "Clementine Rusk"=>1429,
            "The goose"=>1430,
            "Bram Thimblewick"=>1431,
            "Agnes Tumbledown"=>1432,
            "Judge Peverell Stoat"=>1433,
            "Cosmo Dandelion"=>1434,
            "Danny"=>302,
            "The car"=>1436,
            _=>-1
        };

        // One channel follows the caption, even when an offer continues into a close-up.
        internal const int Voice133Channel=1271100;
        float Voice133Line(string who,string words,float seconds,Transform head=null){
            if(Valley.Headless||coop16ServerOn)return seconds;
#if AMHERST_TESTS
            if(voices278!=null){
                voices278.TryGetValue(words,out int count278);
                voices278[words]=count278+1;
            }
#endif
            var take=Voice76.Find76(words,Caller76(who));
            var source=take==null?null:Voice76.Source76(Voice133Channel,take,out _);
            if(!source||!source.isPlaying){
                Voice76.Hush76(Voice133Channel);
                if(Voice76.Play76(take,Voice133Channel,3,Valley.CamPos,radio76:true))
                    source=Voice76.Source76(Voice133Channel,take,out _);
                else source=null;
            }
            if(source)seconds=Mathf.Max(seconds,source.clip.length-source.time);
            if(head)Face127Say(Voice133Channel,head,head.position,words,take?.group,source,seconds,take);
            return seconds;
        }
        const string Gun76="people.gun.afraid",Fear76="people.flee.afraid",Run76="people.run.breathless",
            Fight76="people.fight.angry",Call76="people.call.afraid",Hurt76="people.hurt.hurt",
            Bump76="people.bump.annoyed",Horn76="people.honk.annoyed",Miss76="people.near.afraid",
            Crash76="people.crash.afraid",Theft76="people.theft.afraid",Cheer76="people.cheer.calm";

        // Only the low 16 bits travel with a crowd member. Keep age stable across districts.
        int Cast76(Folk f){
            int id=f.id&65535;
            int age=Valley.HashInt(id*313+22,12) switch {3 or 4=>2, 0 or 1 or 2 or 7=>0,_=>1};
            return (folk9Female[f.rig]!=0?200:212)+age*4+Valley.HashInt(id*107+f.rig,4);
        }
        static int Rank76(string group)=>group.EndsWith(".calm",System.StringComparison.Ordinal)?0:
            group.EndsWith(".annoyed",System.StringComparison.Ordinal)?1:2;

        Line Witness80(string group,Folk f){
            int voice=Cast76(f);
            if(group==Gun76&&voice%4==1){
                bool female=activePerson!=null&&activePerson.person&&activePerson.person.female;
                bool fired=false;
                float best=guns27Out?(player-f.map).sqrMagnitude:45*45;
                if(coop16On)for(int i=0;i<coop16Guests.Length;i++){
                    var guest=coop16Guests[i];
                    if(i==Coop16Me||guest==null||!guest.here||!guest.heard||guest.rig==null||!guest.rig.person)continue;
                    int held=guest.pose.held;
                    if(held!=2&&(held<36||held>39))continue;
                    float d=(guest.map-f.map).sqrMagnitude;
                    bool shot=guest.firedAt77>=0&&Valley.Time-guest.firedAt77<.65f;
                    if(d<45*45&&(shot&&!fired||shot==fired&&d<best)){
                        best=d;fired=shot;female=guest.rig.person.female;
                    }
                }
                if(female)group="people.gunWoman.afraid";
            }
            return Voice76.Pick76(group,voice);
        }
        string State76(Folk f,string cue){
            if(f.pinned&&f.act==Doing.Phone)return Call76;
            if(f.guns27HurtId==f.id&&f.guns27Hurt>0&&(f.flinch>0||cue==Hurt76))return Hurt76;
            if(f.flee>0)return f.sprinted||f.pace>2?Run76:cue==Gun76?Gun76:Fear76;
            if(f.pinned&&f.act!=Doing.Phone)return Fight76;
            if(cue==Gun76||cue==Crash76||cue==Miss76||cue==Theft76||cue==Fear76)return cue;
            if(f.bump>0)return Bump76;
            return cue;
        }

        // Reuse the same head and gesture clock as the text conversation.
        float Speak76(int slot,Line line,int Face315Seat=-1){
            var f=folks[slot];
            if(line==null||(f.wear&Child22)!=0||!Talk16ReadHead(slot,f.id,out var head,out _)||Guns27Dead(f))return 0;
            int speaker=100000+f.id;
            Transform follow=f.near>=0?folkPool[f.near]?.head:null;
            if(!Voice76.Play76(line,speaker,Rank76(line.group),head-Vector3.up*.34f,35,follow,face127Actor:~f.id,Face315Seat:Face315Seat))return 0;
            float seconds=line.clip.length;
            f.gestureId22=f.id;f.gestureUntil22=Valley.Time+seconds;
#if AMHERST_TESTS
            Heard76(slot,line);
#endif
            return seconds;
        }
        static string WordCue76(Word w){
            if((w&(Word.shot|Word.armed))!=0)return Gun76;
            if((w&(Word.crash|Word.ranover))!=0)return Crash76;
            if((w&Word.punched)!=0)return Fear76;
            if((w&Word.stolecar)!=0)return Theft76;
            if((w&Word.nearmiss)!=0)return Miss76;
            if((w&Word.bumped)!=0)return Bump76;
            if((w&Word.honked)!=0)return Horn76;
            if((w&(Word.staring|Word.following|Word.blocking))!=0)return "people.stare.annoyed";
            if((w&(Word.wanted1|Word.wanted2|Word.wanted3|Word.wanted4|Word.wanted5))!=0)return "people.wanted.afraid";
            if((w&(Word.stunt|Word.racewin))!=0)return Cheer76;
            return null;
        }
        void StopTalk76(){
            if(current22.speaker76!=0)Voice76.StopCivilian76(current22.speaker76);
            else if(current22.scene!=null&&current22.pause<=0)Face127Stop(current22.Spoken.text);
            current22.speaker76=0;current22.record76=null;
        }
        void StartTalk76(ref Conversation22 c){
            var spoken=c.Spoken;
            int slot=spoken.by=='b'?c.b:c.a;
            if(spoken.by=='p'){TravelerTalk76(ref c);return;}
            if(slot<0||slot>=FolkCapacity)return;
            var f=folks[slot];
            if((f.wear&Child22)!=0)return;
            if(!Coop29OwnCrowd){
                // The keeper picks the reply after the guest finishes speaking.
                if(c.Exchange&&c.line==1)Coop29Ask(Coop29Hold,1,f.id&65535,player,c.scene.kind==Kind.greet?1:2,null);
                return;
            }
            string cue=c.scene.kind switch {
                Kind.phone=>c.line==0?"people.phone.calm":c.line==1?"people.listen.calm":null,
                Kind.pair=>c.line==0?"people.ask.calm":c.line==1?"people.reply.calm":null,
                Kind.bark=>(c.scene.when&Word.rain)!=0?"people.rain.calm":"people.bark.calm",
                Kind.insult=>c.line==1?"people.insult.angry":null,
                Kind.greet=>c.line==1?"people.greet.calm":null,
                _=>WordCue76(c.scene.when)
            };
            if(c.response!=null&&c.line>0)cue=WordCue76(c.response.when);
            if(cue==null||Valley.Probe("-talk22Probe"))return;
            cue=State76(f,cue);
            var line=c.Background&&c.line==1?c.reply76:Witness80(cue,f);
            if(c.Background){
                if(c.line==0){
                    c.reply76=c.b>=0?Voice76.Pick76("people.reply.calm",Cast76(folks[c.b])):line?.reply76;
                    if(!Voice76.Fresh76(c.reply76))return;
                }else if(!c.short76)return;
            }
#if AMHERST_TESTS
            attempts76++;
#endif
            if(line==null)return;
            if(coop16On){
                if(!Coop29Speak(1,f.id,f.map,line.text,line.clip.length,true))return;
            }else if(Speak76(slot,line)<=0)return;
            c.short76=c.Background||c.Exchange;c.record76=line;c.speaker76=100000+f.id;
        }

        static int TravelerVoice76(int person)=>person==3?301:311+person;
        const string Hello76="people.hello.calm",Jab76="people.jab.annoyed";
        void TravelerTalk76(ref Conversation22 c){
            if(!c.Exchange||c.line!=0||Valley.Probe("-talk22Probe"))return;
            var line=Voice76.Pick76(c.scene.kind==Kind.greet?Hello76:Jab76,TravelerVoice76(traveler));
            if(line==null||!Voice76.Play76(line,1,Rank76(line.group),Valley.CamPos,35,null,true))return;
            c.record76=line;c.speaker76=1;
            if(!coop16On)return;
            var say=new Coop29Say{speaker=3,index=Coop16Me,text=line.text,tenths=Mathf.RoundToInt(10*line.clip.length)};
            if(coop16Client){
                var w=Coop16Begin16(C29Say);say.Write(w);Coop16Send(w);
            }else Coop29ShareLine(say,player);
        }
        void HearTraveler76(in Coop29Say say,int from){
            if(!coop16Client&&(say.index!=from||!Coop16MayPassOn(from,Coop29Channel.News)))return;
            if(!Coop29Present(say.index)||say.index==Coop16Me)return;
            var g=coop16Guests[say.index];
            if(g==null||!g.heard)return;
            if(DealerVoice127Hear(say,g.map))return;
            if(!coop16Client)Coop29ShareLine(say,g.map);
            if(coop16ServerOn||(g.map-player).sqrMagnitude>35*35)return;
            var line=Voice76.Find76(say.text,TravelerVoice76(g.person));
            if(line==null||line.group!=Hello76&&line.group!=Jab76)return;
            Vector3 at=data.World(g.map,1.6f);
            if(!Voice76.Play76(line,300000+say.index,Rank76(line.group),at,35,g.rig?.head)){
                Face127Say(300000+say.index,g.rig?.head,at,line.text,line.group,duration:Mathf.Clamp(.1f*say.tenths,.3f,8));
                return;
            }
            coop29Line=say;coop29LineUntil=Coop16Now+line.clip.length;
        }

        float nextCrowd76,nextShot76;
        bool React76(int slot,string cue){
            if(cue==null||!Coop29OwnCrowd||mutedView22||Valley.Headless||Valley.Probe("-talk22Probe"))return false;
            var f=folks[slot];
            if(!f.alive||f.rag!=null||Guns27Dead(f)||f.faction28!=0||(f.wear&Child22)!=0)return false;
            string group=State76(f,cue);
            if(Valley.Time<nextCrowd76&&Rank76(group)<2)return false;
            if(current22.scene!=null&&(slot==current22.a||slot==current22.b))TalkSuspend22(Valley.Time);
            var line=Witness80(group,f);
            if(line==null&&group==Run76)line=Voice76.Pick76(Fear76,Cast76(f));
#if AMHERST_TESTS
            attempts76++;
#endif
            if(line==null)return false;
            Voice76.StopCivilian76(100000+f.id);
            if(coop16On){
                if(!Coop29Speak(1,f.id,f.map,line.text,line.clip.length))return false;
            }else{
                float duration=Speak76(slot,line);
                if(duration<=0)return false;
                RememberBubble76(slot,line,duration);
            }
            reactionAt22=nextCrowd76=Valley.Time+1.5f;
            return true;
        }
        struct Said76 { internal int slot76,id76;internal Line line76;internal float until76; }
        readonly Said76[] reactions76=new Said76[3];
        void RememberBubble76(int slot,Line line,float seconds){
            int id=folks[slot].id,index=0;
            for(int i=0;i<reactions76.Length;i++){
                ref var r=ref reactions76[i];
                if(r.id76==id){index=i;break;}
                if(r.until76<reactions76[index].until76)index=i;
            }
            reactions76[index]=new Said76{slot76=slot,id76=id,line76=line,until76=Valley.Time+seconds};
#if AMHERST_TESTS
            if(probing76&&id==label124Speaker){reactionId76=id;reactionLine76=line;}
#endif
        }
        internal bool ReactionBubble76(int i,out Vector3 head,out string text,out float alpha){
            ref var r=ref reactions76[i];
            head=default;text=r.line76?.text;alpha=Mathf.Clamp01((r.until76-Valley.Time)*5);
            return !mutedView22&&alpha>0&&text!=null&&Voice76.Playing76(100000+r.id76,r.line76)
                &&Talk16ReadHead(r.slot76,r.id76,out head,out _);
        }
    }
}
