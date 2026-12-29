using Amherst.Net16;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed partial class Street13Officer
        {
            public bool seen76,lost76,down76;
            public int shots76;
            public float running76,check76,spoken76,downUntil76;
            public Vector2 from76;
            public string said76;

            public void ResetFoot76(bool escaping){
                seen76=lost76=down76=false;
                shots76=0;running76=downUntil76=0;
                check76=escaping?3:0;
                from76=map;spoken76=-20;said76=null;
            }
        }

        readonly float[] footNext76=new float[Net16Session.MaxPeers];
        readonly int[] footLead76=new int[Net16Session.MaxPeers];

        // A guest receives both the body slot and the car that sent it.
        int UniformVoice76(int slot,int car){
            var person=street13Officers[slot]?.rig?.person;
            if(!person)return 0;
            if(person.female)return slot<2?103:104;
            return car==5?102:slot<2?100:101;
        }
        int OfficerVoice76(int index)=>UniformVoice76(index,street13Officers[index].cop);
        int DriverVoice76(int car)=>UniformVoice76(Police28Seat(-100-car,Seat23.Driver)-folk9Bodies,car);

        void FootHush76(Street13Officer o){
            if(coop16Client||o.said76==null||o.said76=="police.foot.death.hurt"||o.said76=="police.foot.hit.hurt"||
                o.said76=="police.foot.down.afraid")return;
            if(o.clock-o.spoken76<3)PoliceHush76(1000+System.Array.IndexOf(street13Officers,o));
            o.said76=null;
        }

        bool FootCall76(Street13Officer o,string group,int rank){
            if(coop16Client||group==null)return false;
            int i=System.Array.IndexOf(street13Officers,o);
            if(i<0)return false;
            int voice=OfficerVoice76(i);
            if(voice==0)return false;
            int seat=street13Cops[o.cop].who;
            if((uint)seat>=footNext76.Length)return false;
            if(rank<3){
                if(o.said76==group&&o.clock-o.spoken76<12)return false;
                if(rank<2&&Valley.Time<footNext76[seat])return false;
                // A squad needs only one voice for a command, even when everyone draws at once.
                if(footLead76[seat]!=i&&Valley.Time<footNext76[seat]-2.1f&&group!="police.foot.down.afraid")return false;
                if(o.clock-o.spoken76<1.6f&&(o.said76=="police.foot.hit.hurt"||o.said76=="police.foot.tackle.angry"))return false;
            }
            if(!PoliceSay76(group,voice,1000+i,o.rig.head.position,rank))return false;
            o.said76=group;o.spoken76=o.clock;
            footNext76[seat]=Valley.Time+3.4f;footLead76[seat]=i;
            return true;
        }

        static bool FootUp76(Street13Officer o)=>o!=null&&o.on&&!o.guns27Dead&&o.rag==null&&o.coop29Down<=0;
        Street13Officer FootPartner76(Street13Officer o){
            foreach(var other in street13Officers)
                if(other!=o&&FootUp76(other)&&street13Cops[other.cop].who==street13Cops[o.cop].who&&
                    (other.map-o.map).sqrMagnitude<=25*25)return other;
            return null;
        }
        void FootHit76(Street13Officer o,bool fatal){
            if(coop16Client)return;
            if(fatal||o.said76!="police.foot.hit.hurt"||o.clock-o.spoken76>.65f)
                FootCall76(o,fatal?"police.foot.death.hurt":"police.foot.hit.hurt",3);
            if(!fatal)return;
            var partner=FootPartner76(o);
            if(partner==null)return;
            partner.down76=true;partner.downUntil76=partner.clock+3;
        }
        void FootTackle76(Street13Officer o)=>FootCall76(o,"police.foot.tackle.angry",2);
        void FootWarn76(Street13Officer o){
            if(Valley.Time-guns27FiredAt<1)return;
            FootCall76(o,Guns27Out?"police.foot.drop.commanding":"police.foot.ground.commanding",2);
        }
        // Only the officer's own firing branch may select a lethal threat.
        static string FootShotGroup76(int shots,bool partner){
            if(shots<=0)return null;
            if(shots%Guns27OfficerRounds==0)return "police.foot.reload.tense";
            if(partner&&shots%6==3)return "police.foot.cover.tense";
            return shots%6==1?"police.foot.lethal.angry":null;
        }
        void FootShot76(Street13Officer o){
            string group=FootShotGroup76(++o.shots76,FootPartner76(o)!=null);
            if(group!=null&&o.clock-o.spoken76>1.1f)FootCall76(o,group,2);
        }

        bool FootBehind76(Vector2 eye){
            Vector2 line=player-eye;
            float length2=line.sqrMagnitude;
            if(length2<4)return false;
            foreach(var c in street13Cops){
                if(c==null||!c.on||(c.map-player).sqrMagnitude>25)continue;
                float t=Vector2.Dot(c.map-eye,line)/length2;
                if(t>0&&t<1&&(c.map-eye-line*t).sqrMagnitude<1)return true;
            }
            return false;
        }
        bool FootMaleTarget76(){
            int id=Coop29Guest!=null?Coop29Guest.person:traveler;
            return travelers!=null&&(uint)id<travelers.Length&&travelers[id]?.person!=null&&!travelers[id].person.female;
        }
        string FootGroup76(Street13Officer o,int i,float d,bool seen,bool gun,bool running,bool underFire,bool partner,bool behind){
            if(o.down76)return "police.foot.down.afraid";
            if(underFire)return "police.foot.fire.afraid";
            int voice=OfficerVoice76(i);
            // Some takes use a pronoun for the suspect.
            if(!seen)return o.seen76&&(voice!=100||FootMaleTarget76())?"police.foot.lost.tense":null;
            if(o.arrest>0)return "police.foot.arrest.commanding";
            if(gun)return "police.foot.drop.commanding";
            if(behind&&partner&&(voice!=100||FootMaleTarget76()))return "police.foot.behind.tense";
            if(o.lost76&&(voice>101||FootMaleTarget76()))return "police.foot.found.commanding";
            if(running){
                if(o.running76>5)return "police.foot.run.breathless";
                if(o.clock>8)return "police.foot.escape.angry";
                return "police.foot.stop.angry";
            }
            if(street13Stars==1&&d<6&&o.guns27Hurt==0&&o.shots76==0)return "police.foot.joke.calm";
            return street13Stars>=3?"police.foot.ground.commanding":"police.foot.hands.commanding";
        }

        void FootTick76(){
            if(coop16Client||street13Stars<=0||street13Outcome!=0)return;
            bool engage=PoliceFoot86&&!Inside73()&&!Heat21Unknown&&heat21Give!=2;
            for(int i=0;i<street13Officers.Length;i++){
                var o=street13Officers[i];
                if(!FootUp76(o)||o.clock<o.check76||street13Cops[o.cop].who!=Coop29Quarry)continue;
                float elapsed=Mathf.Clamp(o.clock-o.check76+.2f,.2f,.45f);
                o.check76=o.clock+.2f;
                o.running76=(o.map-o.from76).sqrMagnitude>4*elapsed*elapsed?o.running76+elapsed:0;
                o.from76=o.map;
                float d=(player-o.map).magnitude;
                if(o.clock>o.downUntil76)o.down76=false;
                if(stops94[Coop29Quarry].officer==o)continue;
                if(d>40||!engage&&!o.down76){FootHush76(o);continue;}
                bool seen=street13Seen&&Police30.Looks(o.map,Direction(o.heading),player,Police30Range)&&Coop29PoliceLine(2,i,o.map);
                bool armed=seen&&(Guns27Out||Knife20Drawn||street13Bat);
                bool running=seen&&(Coop29Guest!=null?Mathf.Abs(Pace13):m10Speed)>2;
                bool fire=seen&&Valley.Time-guns27FiredAt<1;
                bool partner=seen&&FootPartner76(o)!=null;
                string group=FootGroup76(o,i,d,seen,armed,running,fire,partner,partner&&FootBehind76(o.map));
                // Stop obsolete commands even if this body lacks a recording for the new state.
                bool changed=group!=o.said76&&o.clock-o.spoken76<3&&o.said76 is
                    "police.foot.joke.calm" or "police.foot.stop.angry" or "police.foot.escape.angry" or
                    "police.foot.hands.commanding" or "police.foot.drop.commanding" or "police.foot.ground.commanding";
                bool urgent=fire||o.down76||o.arrest>0||changed||o.seen76!=seen&&o.said76!=null;
                if(FootCall76(o,group,urgent?2:1))o.down76=false;
                else if(changed)FootHush76(o);
                o.lost76=!seen&&(o.seen76||o.lost76);o.seen76=seen;
            }
        }
    }
}
