using UnityEngine;
using static Amherst.WorldData;
using Kind = Amherst.TalkKind22;
using Word = Amherst.TalkWord22;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        struct Conversation22
        {
            public TalkBook22.Scene scene;
            // A witnessed deed may replace the generic answer, after the
            // traveler's opening. Both source scenes go on cooldown.
            public TalkBook22.Scene response;
            public int a,b,first,second,line;
            public float elapsed,pause,lookUntil,until;
            public bool close,confront;
            public Voice76.Line76 record76;
            public Voice76.Line76 reply76;
            public int speaker76;
            public bool short76;
            public float Duration76=>record76!=null?record76.clip.length:Spoken.seconds;
            public bool Exchange => scene.kind==Kind.greet || scene.kind==Kind.insult;
            public bool Background => scene.kind==Kind.phone || scene.kind==Kind.pair;
            public TalkBook22.Line Spoken => response!=null && line>0 ? response.lines[0] : scene.lines[line];
            public char Voice => pause>0 ? '-' : Spoken.by;
        }
        TalkBook22 book22;
        Conversation22 current22, interrupted22;
        float ambientAt22, reactionAt22;
        bool mutedView22;
        sealed partial class Folk
        {
            public float glanceUntil22, glanceYaw22, gestureUntil22;
            public int gestureId22;
        }

        bool TalkSame22(int slot,int generation)
        {
            return TalkBody22(slot,out _,out _) && memory22.people[slot].generation==generation
                && (slot>=FolkCapacity || memory22.people[slot].identity==folks[slot].id);
        }
        bool TalkCast22(in Conversation22 c)
        {
            return TalkSame22(c.a,c.first) && (c.b<0 || TalkSame22(c.b,c.second));
        }
        bool TalkScared22(int slot,float now)
        {
            if (memory22.people[slot].afraid>now) return true;
            if (slot>=FolkCapacity) return false;
            var f=folks[slot];
            return Heat21Dialling(f.id) || f.pinned || f.flee>0 || f.gawk>0 || f.bump>0 || f.flinch>.15f;
        }
        bool TalkDanger22(in Conversation22 c,float now) =>
            TalkScared22(c.a,now) || c.b>=0 && TalkScared22(c.b,now);

        void TalkSuspend22(float now)
        {
            if (current22.scene==null) return;
            StopTalk76();
            if (current22.Background&&!current22.short76)
            {
                interrupted22=current22;
                interrupted22.until=now+55;
            }
            current22=default;
        }
        bool TalkResume22(float now)
        {
            ref var c=ref interrupted22;
            if (c.scene==null || current22.scene!=null) return false;
            if (now>c.until || !TalkCast22(c)) { c=default; return false; }
            if (TalkDanger22(c,now)) return false;
            var a=folks[c.a];
            if ((a.map-player).sqrMagnitude>144 || !TalkClear22(player,a.map)) return false;
            if (c.b>=0 && ((a.map-folks[c.b].map).sqrMagnitude>16 || !TalkClear22(a.map,folks[c.b].map))) return false;
            if (c.scene.kind==Kind.phone && a.act!=Doing.Phone) return false;
            current22=c;
            current22.pause=Mathf.Max(.65f,c.pause);
            c=default;
            return true;
        }

        void TalkBegin22(TalkBook22.Scene scene,int slot,int partner,float now)
        {
            TalkSuspend22(now);
            ref var p=ref TalkKnow22(slot);
            current22=new Conversation22 {
                scene=scene, a=slot, first=p.generation, b=partner,
                second=partner<0 ? 0 : TalkKnow22(partner).generation,
                pause=scene.kind==Kind.pair ? .35f : .08f
            };
            scene.Start(now);
            p.quiet=now+22;
            TalkAnswered22(slot,scene.when);
            if (partner>=0) memory22.people[partner].quiet=p.quiet;
            reactionAt22=now+3;
            if (scene.kind==Kind.greet)
            {
                p.opinion=Mathf.Min(3,p.opinion+2);
                p.step=0; p.attention=0; p.pressure=0;
                p.leaveAlone=now+15;
            }
            if (scene.kind==Kind.insult)
            {
                p.opinion=Mathf.Max(-4,p.opinion-2);
                current22.confront=true;
            }
        }

        void TalkConfront22(int slot,float now)
        {
            ref var p=ref memory22.people[slot];
            p.step=0; p.attention=0; p.leaveAlone=now+25;
            if (interrupted22.scene!=null && (slot==interrupted22.a || slot==interrupted22.b)) interrupted22=default;
            if (slot>=FolkCapacity) return;
            if (coop16On) Coop29Ask(Coop29Insult,1,folks[slot].id&65535,player,p.opinion,null);
            else Coop29Confront(slot,p.opinion);
        }
        // Nobody squares up to a gun, a bat or a tool, whoever of the players holds it.
        bool TalkArmed22=>Coop29Guest!=null?Coop29Guest.pose.held is 2 or 3 or >=32 and <=40:Arms29Tool||TalkFirearm22;
        void Coop29Confront(int slot,int opinion)
        {
            if (!TalkBody22(slot,out var at,out _)) return;
            var f=folks[slot];
            if (f.pinned || f.flee>0 || (at-player).sqrMagnitude>36) return;
            var role=TalkRole22(slot);
            float chance=role==Word.elder || role==Word.tourist ? .12f : .46f;
            if (role==Word.driver) chance=.7f;
            if (opinion<=-3) chance+=.55f;
            if (opinion>=0) chance=0;
            if (Feet13 && street13On && !TalkArmed22 && f.state!=FolkState.Sitting
                && Valley.Hash01(f.id,221)<chance)
            {
                Street13Fighter(slot,f);
                if (f.pinned){if(!Voice76.Speaking76(100000+f.id))Coop29Speak(1,f.id,f.map,"Say that again!",2);return;}
            }
            // Break the group, then let the normal pavement steering take over.
            if (f.state==FolkState.Sitting) { f.glanceUntil22=0; return; }
            if (f.partner>=0 && f.partner<folks.Length && folks[f.partner].partner==slot) folks[f.partner].partner=-1;
            Rag10Free(f);
            f.group=0;
            f.want=Heading(at-player);
            f.think=1.6f;
            f.glanceUntil22=f.gestureUntil22=0;
        }

        void TalkAdvance22(float now,float dt)
        {
            ref var c=ref current22;
            if (c.scene==null) return;
            if (!TalkCast22(c)) { StopTalk76();c=default; return; }
            if(c.speaker76!=0&&!Voice76.Playing76(c.speaker76,c.record76)&&c.elapsed+.08f<c.Duration76){c=default;return;}
            TalkBody22(c.a,out var a,out _);
            float d2=(a-player).sqrMagnitude;
            if (d2>18*18 || c.Exchange && d2>49) { StopTalk76();c=default; return; }
            if (TalkDanger22(c,now) || c.b>=0 && (folks[c.b].map-a).sqrMagnitude>16)
            {
                TalkSuspend22(now);
                return;
            }
            if (c.Background && !c.close && (d2<5 || c.b>=0 && (player-folks[c.b].map).sqrMagnitude<5))
            {
                // Notice the eavesdropper once. Finish the thought, then hesitate.
                c.close=true;
                c.lookUntil=now+1.3f;
                if (c.pause>0) c.pause+=.75f;
            }
            if (c.pause>0) {
                c.pause=Mathf.Max(0,c.pause-dt);
                if(c.pause>0)return;
                StartTalk76(ref c);
                if(c.record76==null)Face127Talk(c);
            }
            c.elapsed+=dt;
            if (c.elapsed<c.Duration76) return;
            c.record76=null;c.speaker76=0;
            if (++c.line<(c.short76?Mathf.Min(2,c.scene.lines.Length):c.response==null ? c.scene.lines.Length : 2))
            {
                c.elapsed=0;
                c.pause=c.scene.kind==Kind.phone ? 1.25f+1.35f*Valley.Hash01(c.first,22+c.line) : .32f;
                if (c.lookUntil>now) c.pause+=.7f;
                return;
            }
            bool confront76=c.confront;
            int addressee76=c.a;
            memory22.people[c.a].quiet=now+16;
            ambientAt22=now+5+6*Valley.Hash01(c.first,memory22.serial+8);
            c=default;
            if(confront76)TalkConfront22(addressee76,now);
        }

        // This overrides a walking step, never the ragdoll, a crossing, or
        // host movement. No pinned flag to orphan if an exchange is interrupted.
        bool TalkStand22(int index,Folk f,float dt)
        {
            ref var c=ref current22;
            if (memory22==null || mutedView22 || f.state==FolkState.Crossing || f.state==FolkState.Waiting ||
                f.state==FolkState.Sitting || f.rag!=null || f.life21!=0) return false;
            bool cast=c.scene!=null && (index==c.a || index==c.b);
            if (!cast && (f.gestureUntil22<=Valley.Time || f.gestureId22!=f.id)) return false;
            if (Assigned22(f) || TalkMirrored22 || TalkScared22(index,Valley.Time) || FolkOnRoad(f.map)) return false;
            if (cast && (!TalkCast22(c) || TalkDanger22(c,Valley.Time) || c.scene.kind==Kind.bark)) return false;
            if ((!cast || c.scene.kind==Kind.react) && memory22.people[index].pressure==Word.following) return false;
            f.clock+=dt;
            f.vel=default; f.pace=Mathf.MoveTowards(f.pace,0,dt*4);
            if (!cast || c.scene.kind!=Kind.phone)
            {
                Vector2 target=!cast || c.b<0 ? player : folks[index==c.a ? c.b : c.a].map;
                var delta=target-f.map;
                if (delta.sqrMagnitude>.01f)
                {
                    // Let the eyes lead the last few degrees of the turn.
                    float turn=Angle(f.heading,Heading(delta));
                    f.heading+=Mathf.Clamp(turn-Mathf.Clamp(turn,-.21f,.21f),-4*dt,4*dt);
                }
            }
            return true;
        }

        int TalkPart22(Folk f)
        {
            ref var c=ref current22;
            if (c.scene==null || mutedView22 || !TalkCast22(c) || TalkDanger22(c,Valley.Time)) return -1;
            if (c.a<FolkCapacity && folks[c.a]==f) return c.a;
            return c.b>=0 && folks[c.b]==f ? c.b : -1;
        }

        Folk9Clip TalkClip22(Folk f,Folk9Library.Set set)
        {
            int slot=TalkPart22(f);
            if (slot<0) return f.gestureId22==f.id && f.gestureUntil22>Valley.Time && f.flee<=0 && !f.pinned
                ? set["gestic_talk_neutral_01"] : null;
            if (current22.scene.kind==Kind.phone) return set["cell_phone_talk_01"];
            bool speaking=current22.Voice==(slot==current22.a ? 'a' : 'b');
            bool odd=(f.id&1)==1;
            return speaking ? set[odd ? "gestic_talk_neutral_01" : "gestic_talk_relaxed_01"]
                            : set[odd ? "gestic_listen_neutral_01" : "gestic_listen_accept_02"];
        }

        void TalkLook22(Folk f,ref float yaw22,ref float weight,float dt)
        {
            if (memory22==null) return;
            int slot=TalkPart22(f);
            bool glance=f.glanceUntil22>Valley.Time && !mutedView22 && f.flee<=0 && !f.pinned;
            if (slot<0 && !glance && f.glanceYaw22==0) return;
            ref var c=ref current22;
            bool phone=slot>=0 && c.scene.kind==Kind.phone;
            bool aside=slot>=0 && c.lookUntil>Valley.Time;
            bool eye=glance || aside || slot>=0 && !phone;
            var target=slot>=0 && c.b>=0 && !aside && !glance ? folks[slot==c.a ? c.b : c.a].map : player;
            float desired=eye ? Mathf.Clamp(Angle(f.heading,Heading(target-f.map))*Mathf.Rad2Deg,-58,58) : 0;
            f.glanceYaw22=Mathf.MoveTowards(f.glanceYaw22,desired,dt*175);
            if (eye || f.glanceYaw22!=0) { yaw22=f.glanceYaw22; weight=1; }
        }

        internal bool TalkBubble22(out Vector3 head,out string line,out float alpha)
        {
            head=default; line=null; alpha=0;
            ref var c=ref current22;
            if (mutedView22 || c.scene==null || c.pause>0 || !TalkCast22(c)) return false;
            var spoken=c.Spoken;
            if (spoken.by=='p')
            {
                // In first person put the traveler's line in front of the lens.
                if (onFootView || !walking || activePerson?.head==null)
                    head=lens.ViewportToWorldPoint(new Vector3(.5f,.29f,2));
                else head=activePerson.head.position+Vector3.up*.34f;
            }
            else
            {
                int slot=spoken.by=='b' ? c.b : c.a;
                if (slot>=FolkCapacity) head=street13Officers[slot-FolkCapacity].rig.head.position+Vector3.up*.34f;
                else if (!Talk16ReadHead(slot,folks[slot].id,out head,out _)) return false;
            }
            line=c.record76?.text??spoken.text;
            alpha=Mathf.SmoothStep(0,1,Mathf.Min(c.elapsed/.16f,(c.Duration76-c.elapsed)/.26f));
            return alpha>.005f;
        }
    }
}
