using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The rig is pooled. A line belongs to the person using it, never the next occupant.
        static readonly Dictionary<Transform,CastRig> Face315Rigs=new Dictionary<Transform,CastRig>(256);
        sealed partial class CastRig
        {
            internal Face315Reason Face315Activity;
            internal Folk Face315Folk;
            internal int Face315Event;
            internal Missions13Actor Face315Mission;
            System.WeakReference<Missions13Actor> mission428;
            internal System.WeakReference<Missions13Actor> Mission428(){
                if(Face315Mission==null)return null;
                if(mission428==null||!mission428.TryGetTarget(out var actor)||actor!=Face315Mission)
                    mission428=new System.WeakReference<Missions13Actor>(Face315Mission);
                return mission428;
            }
        }
        internal sealed partial class Face127Actor
        {
            internal float Face315Eyes;
            internal void Face315Forget()=>Face315Rigs.Remove(head);
        }

        internal enum Face315Reason
        {
            Address,Seated,Partner,Phone,Hands,Carrying,Music,Driving,Riding,Aiming,Fighting,
            Fleeing,Cuffed,Hurt,Posing,Performing,Pointing,Reading,Mirror,Traffic,Offstage
        }

        Face315Reason Face315Job(CastRig rig,int speaker,string group){
            if(rig==activePerson||speaker==1||speaker is >=3000 and <3100 or >=300000 and <300100)
                return Face315Reason.Offstage;
            if(rig==echo17Rig)return Face315Reason.Mirror;
            if(coop16On)for(int i=0;i<coop16Guests.Length;i++)
                if(coop16Guests[i]?.rig==rig)return Face315Reason.Offstage;
            if(rig.Face315Activity!=Face315Reason.Address)return rig.Face315Activity;
            if(speaker is >=2000 and <2100)return Face315Reason.Driving;
            if(speaker is >=1000 and <1000+Street13OfficerCount){
                var o=street13Officers[speaker-1000];
                if(!FootUp76(o)||o.rig!=rig||o.down>0||o.guns27Hurt>0)return Face315Reason.Hurt;
                if(o.guns27Drawn)return Face315Reason.Aiming;
                if(o.arrest>0)return Face315Reason.Cuffed;
            }
            if(rig.Face315Event>0){
                var host=Events16Host.Live;
                if(!host||!host.Face315Scene(rig.Face315Event-1,out var reason))return Face315Reason.Offstage;
                if(reason!=Face315Reason.Address)return reason;
            }
            if(rig.Face315Mission is Missions13Actor actor&&!(Cine132Active&&cine132Body.rig==rig)){
                if(actor.down||actor.fallen>2||actor.body?.doll!=null)return Face315Reason.Hurt;
                if(actor.aboard)return Face315Reason.Riding;
            }
            if(rig.Face315Folk is Folk f){
                if(!f.alive||f.near<0||folkPool[f.near]!=rig)return Face315Reason.Offstage;
                if(f.rag!=null||f.coop29Down>0||Guns27Dead(f)||f.flinch>0||f.life21Hurt>0||f.life21Pose==Life21Pose.Winded||
                    f.guns27HurtId==f.id&&f.guns27Hurt>0||group==Hurt76)
                    return Face315Reason.Hurt;
                if(f.flee>0||group is Fear76 or Run76)return Face315Reason.Fleeing;
                if(f.act is Doing.Phone or Doing.SitPhone||group is Call76 or "people.phone.calm" or "people.listen.calm")
                    return Face315Reason.Phone;
                if(group is "people.ask.calm" or "people.reply.calm")return Face315Reason.Partner;
                if(f.life21Pose==Life21Pose.HandsUp)return Face315Reason.Cuffed;
                if(f.life21Swing>0||f.life21Pose is Life21Pose.Guard or Life21Pose.Shove||group==Fight76&&!Rage27Pursuer(f.id)||Rage27Driver(f.id)&&rage27Stage==Rage27Stage.Fight)return Face315Reason.Fighting;
                if(f.life21Pose==Life21Pose.Point)return Face315Reason.Pointing;
                if(f.life21Pose==Life21Pose.Film)return Face315Reason.Posing;
                if(f.life21Pose==Life21Pose.Crouch)return Face315Reason.Hands;
                if(f.park100!=null)return f.park100.role switch{
                    3=>Face315Reason.Music,4 or 5 or 6=>Face315Reason.Reading,_=>Face315Reason.Hands
                };
                if(f.life21 is 1 or 2 or 3)
                    return Face315Reason.Partner;
                if(f.pinned&&!Rage27Pursuer(f.id))return Face315Reason.Aiming;
                if(f.state==FolkState.Crossing)return Face315Reason.Traffic;
                // At the curb only the head and chest turn. The feet stay ready to cross.
                if(f.state is FolkState.Sitting or FolkState.Waiting)return Face315Reason.Seated;
            }
            return rig.steps48.seat48>0?Face315Reason.Seated:Face315Reason.Address;
        }

        Transform Face315Dealer(int index)=>index==0?seller78?.head:lots124[index]?.clerk?.head;

        int Face315MissionSeat=-1;
        int Face315Listener(int speaker){
            if(speaker==Voice133Channel)return Face315MissionSeat;
            if(speaker<0){
                if(Rage27Driver(~speaker))return rage27Peer;
                for(int i=0;i<coop29Held.Length;i++)
                    if(coop29Held[i].until>0&&coop29Held[i].id==~speaker)return i;
                if(current22.scene!=null&&current22.Exchange&&(uint)current22.a<FolkCapacity&&folks[current22.a].id==~speaker)
                    return Coop16Me;
            }
            if(speaker is >=1000 and <1000+Street13OfficerCount){
                var officer=street13Officers[speaker-1000];
                if(officer!=null&&(uint)officer.cop<Street13CopCount)return street13Cops[officer.cop]?.who??-1;
            }
            return -1;
        }

        int Face315Audience(int id,Vector2 at,bool conversation){
            int none=coop16Guests.Length+1;
            if(conversation&&current22.scene!=null&&current22.Background)return none;
            int listener=Face315Listener(~id);
            if(listener>=0)return listener+1;
            listener=Face315Nearest(Guns27Chest(at,1));
            return listener<0?none:listener+1;
        }

        // Resolve once per utterance. Seat order breaks equal distances on every peer.
        int Face315Nearest(Vector3 head){
            int best=-1;
            float range=144;
            Vector2 from=Move10Map(head);
            for(int i=0;i<(coop16On?coop16Guests.Length:1);i++){
                if(!Coop29Position(i,out var at))continue;
                float d=(at-from).sqrMagnitude;
                if(d>range||d==range&&best>=0||d<.01f)continue;
                var eyes=i==Coop16Me?activePerson?.head:coop16Guests[i].rig?.head;
                if(!Guns27Sight(head,eyes&&eyes.gameObject.activeInHierarchy?eyes.position:Guns27Chest(at,1)))continue;
                range=d;best=i;
            }
            return best;
        }

        // Mission slots can be reused, and a body can disappear between snapshots.
        readonly struct Speaker428
        {
            internal readonly int? folk;
            internal readonly int place;
            readonly System.WeakReference<Missions13Actor> mission;
            readonly string name;

            internal Speaker428(CastRig rig){
                folk=rig.Face315Folk?.id;
                place=rig.Face315Event;
                mission=rig.Mission428();
                name=rig.Face315Mission?.name;
            }
            internal Missions13Actor Actor=>mission!=null&&mission.TryGetTarget(out var a)&&a.name==name?a:null;
            internal bool Matches(CastRig rig)=>folk==rig.Face315Folk?.id&&place==rig.Face315Event&&
                (mission==null?rig.Face315Mission==null:rig.Face315Mission!=null&&Actor==rig.Face315Mission);
        }

        struct Face315Turn
        {
            internal CastRig rig;
            internal int speaker,seat;
            internal Speaker428 owner;
            internal string group;
            internal float hold,aside;
            internal Transform partner;
            internal Face315Motion motion;
            internal Face315Pose pose;
        }
        readonly Face315Turn[] Face315Turns=new Face315Turn[32];
        int Face315Count;
        void Face315Restore(){
            for(int i=0;i<Face315Count;i++){
                ref var t=ref Face315Turns[i];
                if(t.rig.head)t.pose.Restore(t.rig);
            }
        }

        void Face315Address(CastRig rig,int seat,int speaker=0,string group=null,Transform partner=null,float aside=0){
            if(rig==null||rig==activePerson||!rig.body||!rig.body.gameObject.activeInHierarchy)return;
            int i=0;
            while(i<Face315Count&&Face315Turns[i].rig!=rig)i++;
            if(i==Face315Turns.Length)return;
            ref var t=ref Face315Turns[i];
            if(i==Face315Count||!t.owner.Matches(rig)){
                if(!partner&&seat<0)return;
                if(i==Face315Count)Face315Count++;
                t=new Face315Turn{rig=rig,owner=new Speaker428(rig),seat=seat};
            }
            if(seat>=0)t.seat=seat;
            t.partner=partner;t.speaker=speaker;t.group=group;t.aside=aside;
            t.hold=1.2f;
        }

        void Face315Pair(int who,int other){
            if((uint)who>=FolkCapacity||(uint)other>=FolkCapacity)return;
            int a=folks[who].near,b=folks[other].near;
            if(a>=0&&b>=0)Face315Address(folkPool[a],-1,~folks[who].id,partner:folkPool[b].head);
        }

        void Face315Line(ref Face127Line line){
            var rig=Resolve428(ref line);
            if(rig==null||rig==activePerson)return;
            int key=line.speaker;
            if(key==0||key==1||key is >=2000 and <3100 or >=300000 and <300100)return;
            int seat=line.Face315Seat;
            if(seat==-2){
                // A new exchange with someone else ends the old listener's hold.
                for(int i=0;i<Face315Count;i++)if(Face315Turns[i].rig==rig&&!Face315Turns[i].partner)
                    Face315Turns[i].hold=0;
                return;
            }
            if(rig.Face315Event>0&&seat<0&&Events16Host.Live)seat=line.Face315Seat=Events16Host.Live.Face315Leader(Coop16Me);
            if(Cine132Active&&cine132Body.rig==rig)seat=Coop16Me;
            else if(key==Voice133Channel&&rig.Face315Mission is Missions13Actor actor&&
                seat>=0&&Coop29Position(seat,out var listener)&&(actor.at-listener).sqrMagnitude>=40*40){
                line.Face315Seat=-2;return;
            }
            if(seat<0){
                seat=Face315Nearest(rig.head.position);
                line.Face315Seat=seat<0?-2:seat;
                if(seat<0)return;
            }
            float age=Valley.Time-line.began;
            float beat=Mathf.Repeat(age,4.2f);
            float aside=line.duration>4&&beat>2.35f&&beat<3.02f?
                (key%2==0?14:-14)*Mathf.Sin((beat-2.35f)*(Mathf.PI/.67f)):0;
            Face315Address(rig,seat,key,line.Face315Group,aside:aside);
        }

        void Face315Tick(){
            float dt=Valley.Dt;
            bool talk=current22.scene!=null&&!mutedView22&&TalkCast22(current22);
            if(talk&&current22.Exchange&&(uint)current22.a<FolkCapacity){
                var f=folks[current22.a];
                if(f.near>=0)Face315Address(folkPool[f.near],Coop16Me,~f.id);
            }
            for(int i=0;i<face127LineCount;i++)Face315Line(ref face127Lines[i]);
            if(talk&&current22.scene.kind==TalkKind22.pair){
                Face315Pair(current22.a,current22.b);
                Face315Pair(current22.b,current22.a);
            }
            for(int i=Face315Count-1;i>=0;i--){
                if(Face315Advance(ref Face315Turns[i],dt))continue;
                Face315Turns[i]=Face315Turns[--Face315Count];
                Face315Turns[Face315Count]=default;
            }
        }

        bool Face315Advance(ref Face315Turn t,float dt){
            var rig=t.rig;
            if(!rig.head||rig==activePerson||!rig.body.gameObject.activeInHierarchy||
                !t.owner.Matches(rig))return false;
            var reason=Face315Job(rig,t.speaker,t.group);
            if(reason!=Face315Reason.Address&&reason!=Face315Reason.Seated)return false;
            Vector3 target=default;
            if(t.partner)target=t.partner.position;
            else if(t.seat>=0&&t.seat<coop16Guests.Length&&Coop29Position(t.seat,out var at)){
                var head=t.seat==Coop16Me?activePerson?.head:coop16Guests[t.seat].rig?.head;
                target=head&&head.gameObject.activeInHierarchy?head.position:Guns27Chest(at,1);
            }else t.hold=0;
            t.hold-=dt;
            return Face315Move(rig,ref t.motion,ref t.pose,target,reason,t.hold>0,t.aside,dt);
        }
    }
}
