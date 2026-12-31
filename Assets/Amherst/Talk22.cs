using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using static Amherst.WorldData;
using Kind = Amherst.TalkKind22;
using Word = Amherst.TalkWord22;
using Scene22 = Amherst.TalkBook22.Scene;

namespace Amherst
{
    // One host, one bubble renderer. Until a usable pack arrives, Talk16 still
    // owns the screen. Nothing on the worker thread reaches into a live game.
    public sealed partial class Talk16Host
    {
        Task<TalkBook22> loading22;
        internal TalkBook22 Loaded22 { get; private set; }
        Homecoming owner22;
        bool disabled22;
        float settingsAt22;

        bool TalkUpdate22()
        {
            if (disabled22 || talk16ProbeMode || Valley.Headless && !Valley.Probe("-talk22Probe")) return false;
            var game=Homecoming.Game;
            if (game==null || !game.Talk16Alive || game.talkFault22) { owner22=null; return false; }
            try
            {
                if (Loaded22==null)
                {
                    if (loading22==null) loading22=TalkLoad22();
                    if (!loading22.IsCompleted) return false;
                    Loaded22=loading22.GetAwaiter().GetResult();
                    loading22=null;
                    if (Loaded22.errors.Count>0)
                        Debug.LogWarning("AMHERST talk22.json - " + Loaded22.errors.Count + " problems\n" +
                            string.Join("\n",Loaded22.errors));
                    if (!Loaded22.Playable && !Valley.Probe("-talk22Probe")) { disabled22=true; return false; }
                }
                if (owner22!=game)
                {
                    Talk16ClearBubble();
                    owner22=game;
                    game.TalkInit22(Loaded22);
                }
                if (Time.unscaledTime>=settingsAt22)
                {
                    settingsAt22=Time.unscaledTime+1;
                }
                game.TalkTick22();
                return true;
            }
            catch (Exception ex)
            {
                game.TalkFault22(ex);
                owner22=null; disabled22=true;
                return false;
            }
        }

        static Task<TalkBook22> TalkLoad22()
        {
            string path=Path.Combine(Application.streamingAssetsPath,"Activities","talk22.json");
            uint seed=Valley.Testing ? 22u : unchecked((uint)Environment.TickCount);
            return Task.Run(()=>TalkBook22.Load(path,seed));
        }

        bool TalkGui22()
        {
            if (owner22==null || owner22.talkFault22) return false;
            try { return DrawTalk22(); }
            catch (Exception ex)
            {
                owner22.TalkFault22(ex);
                owner22=null; disabled22=true;
                return false;
            }
        }
        bool DrawTalk22()
        {
            bool shown=false;
            if(owner22.Coop29Bubble(out var head,out string words,out float fade)
                ||owner22.Factions28Bubble(out head,out words,out fade)
                ||owner22.TalkBubble22(out head,out words,out fade))
                shown=Talk16DrawBubble(owner22,head,words,fade);
            for(int i=0;i<3;i++)
                if(owner22.ReactionBubble76(i,out head,out words,out fade))
                    shown|=Talk16DrawBubble(owner22,head,words,fade);
            return shown;
        }
    }

    public sealed partial class Homecoming
    {
        float scanIn22;
        int prompt22=-1;
        int downTarget22=-1, downIdentity22;
        float downSince22;
        Vector2 scanFrom22;
        internal void TalkInit22(TalkBook22 book)
        {
            book22=book;
            memory22=new Memory22 { weekday=(int)DateTime.Now.DayOfWeek, lastHour=Valley.Hour };
            current22=interrupted22=default;
            scanFrom22=player;
            ambientAt22=Valley.Time+2;
            scanIn22=reactionAt22=0;
            prompt22=-1;
        }

        internal bool talkFault22;
        internal void TalkFault22(Exception error)
        {
            talkFault22=true;
            TalkStop22();
            FeatureFault22("talk22",error);
        }
        internal void TalkStop22()
        {
            StopTalk76();
            memory22=null; book22=null; current22=interrupted22=default; prompt22=-1;
        }

        bool TalkHidden22 => Scene94 || Valley.Paused || page!=0 || cleanFrame || inspecting || typing || window16
            || Talk16PhoneUp || Talk16PhoneSpeaking || Talk16MissionBlocking || Talk16OutcomeActive
            || aboard14 || Coop16Riding || coop16ServerOn || Pad16.OverMenu || Pad16.Lost
            || (Pad16.On && Pad16.Host.pad16Wheel) || lens==null;

        bool TalkView22(int slot,Vector2 map,out Vector3 point)
        {
            float height=1.35f;
            if (slot<FolkCapacity)
            {
                var f=folks[slot];
                height=f.lift+f.scale*(f.state==FolkState.Sitting ? .96f : 1.36f);
            }
            var world=data.World(map,height);
            point=lens.WorldToViewportPoint(world);
            return point.z>.12f && point.x>=0 && point.x<=1 && point.y>=0 && point.y<=1
                && TalkClear22(player,map) && TalkClear22(new Vector2(lens.transform.position.x,-lens.transform.position.z),map);
        }

        int TalkTarget22(float now)
        {
            if ((Feet13 ? Move10Busy || Move10Limp || street13Swing>=0 : Mathf.Abs(Pace13)>1.5f)
                || heat21Prompt!=0 || heat21Give!=0   // the give-up bar (Heat21Hud.cs) sits where this panel would
                || current22.scene!=null && current22.Exchange) return -1;
            int target=-1;
            float best=float.MaxValue;
            var nearby=NearPeople22(player,3);
            for (int k=0;k<nearby.Length+Street13OfficerCount;k++)
            {
                int i=k<nearby.Length ? nearby[k] : FolkCapacity+k-nearby.Length;
                if (!TalkBody22(i,out var at,out _)) continue;
                float d=(at-player).sqrMagnitude;
                if (d>9 || TalkScared22(i,now) || !TalkView22(i,at,out var vp)) continue;
                float score=Mathf.Abs(vp.x-.5f)*7+d*.12f;
                if (score<best) { target=i; best=score; }
            }
            return target;
        }

        int promptRevision22=-1;
        string keyboardPrompt22, footPrompt22, drivePrompt22;
        internal bool TalkOffered22=>prompt22>=0 && !mutedView22 && !TalkHidden22 || Factions28Offers;
        void TalkPrompt22()
        {
            if (prompt22<0 || mutedView22 || TalkHidden22) return;
            bool pad=Pad16.UsingPad;
            float width=pad ? 342 : 200;
            Fill((W-width)*.5f,H-132,width,28,Glass);
            if (promptRevision22!=Pad16Hints.Stamp)
            {
                promptRevision22=Pad16Hints.Stamp;
                keyboardPrompt22=Pad16.Text("{Greet}")+"   GREET      /      "+Pad16.Text("{Insult}")+"   INSULT";
                footPrompt22=Pad16.Text("{PadGreet}")+"   GREET     /     "+Pad16.Text("{PadInsult}")+"   INSULT";
                drivePrompt22=Pad16.Text("{DriveTalk}")+"    TAP   GREET     /     HOLD   INSULT";
            }
            Center(!pad ? keyboardPrompt22 : walking ? footPrompt22 : drivePrompt22,
                0,H-132,W,28,15,Gold,bold);
        }

        Word TalkFacts22(int slot,Vector2 at,Word world,float now,out Word fresh)
        {
            return world | TalkPlace22(at,slot<FolkCapacity && folks[slot].act==Doing.Bus)
                | TalkSeen22(slot,now,out fresh);
        }

        void Coop29Address(int slot,Kind kind)
        {
            int id=folks[slot].id;
            Coop29Ask(Coop29Hold,1,id&65535,player,0,(ok,_)=>{
                if (!ok){Tell("They're already talking.",2);return;}
                if (street13Outcome==0 && folkReady && folks[slot].id==id && TalkAddress22(slot,kind,Valley.Time))
                    coop29Talking=id&65535;
                else Coop29Ask(Coop29Release,1,id&65535,player,0,null);
            });
        }
        bool TalkAddress22(int slot,Kind kind,float now)
        {
            if (slot<0 || !TalkBody22(slot,out var at,out _) || (at-player).sqrMagnitude>9 || TalkScared22(slot,now)) return false;
            ref var p=ref TalkKnow22(slot);
            var facts=TalkFacts22(slot,at,TalkWorld22(now),now,out _);
            var scene=book22.Pick(kind,facts,p.role,now);
            var deeds=facts & TalkBook22.Deeds;
            var answer=deeds!=0 && (scene==null || (scene.when & deeds)==0)
                ? book22.Pick(Kind.react,facts,p.role,now,deeds,true) : null;
            if (scene!=null)
            {
                TalkBegin22(scene,slot,-1,now);
                if (answer!=null)
                {
                    current22.response=answer;
                    TalkAnswered22(slot,answer.when);
                    answer.Start(now);
                }
            }
            else
            {
                // Even if every matching exchange is on cooldown, acknowledge
                // the player without repeating dialogue.
                if (slot<FolkCapacity) TalkGesture22(folks[slot],now);
                if (answer!=null) TalkBegin22(answer,slot,-1,now);
                if (kind==Kind.greet)
                {
                    p.opinion=Mathf.Min(3,p.opinion+1);
                    p.step=0; p.attention=0; p.pressure=0; p.leaveAlone=now+12;
                    if (current22.scene!=null && current22.a==slot) current22.confront=false;
                }
                else
                {
                    p.opinion=Mathf.Max(-4,p.opinion-2);
                    if (answer!=null) current22.confront=true;
                    else
                    {
                        TalkSuspend22(now);
                        TalkConfront22(slot,now);
                    }
                }
            }
            return true;
        }

        void TalkGesture22(Folk f,float now)
        {
            f.gestureId22=f.id;
            f.gestureUntil22=now+1.6f;
            Life21Look(f,Life21Focus.Player,player,1.6f);
        }

        // The person has to be in the traveler's path, or near the camera's
        // crosshair. Simply sharing a pavement doesn't build up aggravation.
        static Word TalkPressure22(Vector2 toPlayer,Vector2 forward,Vector2 velocity,Vector2 motion,
            bool visible,Vector3 view,bool moving)
        {
            float d2=toPlayer.sqrMagnitude;
            float along=Vector2.Dot(forward,toPlayer);
            float across=Mathf.Abs(forward.x*toPlayer.y-forward.y*toPlayer.x);
            if (moving && along>0 && along<1.65f && across<.64f && motion.sqrMagnitude<.08f)
                return Word.blocking;
            if (d2<49 && along<-.6f && across<1.75f && velocity.sqrMagnitude>.18f &&
                Vector2.Dot(motion,velocity.normalized)>.48f) return Word.following;
            if (visible && d2<36 && Mathf.Abs(view.x-.5f)<.085f && Mathf.Abs(view.y-.5f)<.24f
                && motion.sqrMagnitude<.36f) return Word.staring;
            return 0;
        }

        bool TalkNotice22(int slot,Word reason,float now,float dt,Word world)
        {
            ref var p=ref TalkKnow22(slot);
            if (now<p.leaveAlone || TalkScared22(slot,now)) return false;
            if (reason==0)
            {
                if (now-p.lastAttention>1.4f)
                {
                    p.attention=Mathf.Max(0,p.attention-dt*2);
                    if (p.attention==0) { p.step=0; p.pressure=0; }
                }
                return false;
            }
            if (now-p.lastAttention>3 || p.pressure!=reason)
            {
                p.step=0; p.attention=0; p.pressure=reason;
            }
            p.lastAttention=now;
            p.attention+=dt*(reason==Word.blocking ? 1.45f : reason==Word.following ? .8f : 1);
            if (p.attention<1.15f) return false;
            var f=folks[slot];
            Life21Look(f,Life21Focus.Player,player,.55f);
            if (p.step==0) p.step=1;
            float threshold=p.step==1 ? 3 : p.step==2 ? 7 : 12;
            if (p.attention<threshold+p.opinion*.4f) return false;
            if (current22.scene!=null && !current22.Background) return false;
            if (p.step==3)
            {
                TalkSuspend22(now);
                TalkConfront22(slot,now);
                return true;
            }
            p.step++;
            if (p.step==3) p.opinion=Mathf.Max(-4,p.opinion-1);
            TalkDeed22(reason,slot);
            var facts=TalkFacts22(slot,f.map,world,now,out _);
            var scene=book22.Pick(Kind.react,facts,p.role,now,reason);
            if (scene!=null) TalkBegin22(scene,slot,-1,now);
            else TalkGesture22(f,now);
            return true;
        }

        int TalkPartner22(int i,float now)
        {
            var f=folks[i];
            if (f.state==FolkState.Sitting || f.act==Doing.Phone) return -1;
            for (int j=0;j<Talk16FolkCount;j++)
            {
                if (j==i || !TalkBody22(j,out var at,out _) || (at-f.map).sqrMagnitude>6.25f) continue;
                var g=folks[j];
                bool grouped=f.group!=0 && f.group==g.group && f.act==Doing.Talk && g.act==Doing.Talk;
                bool together=f.partner==j || g.partner==i || f.lead==j && f.leadId==g.id || g.lead==i && g.leadId==f.id;
                if (TalkMirrored22) grouped=f.act==Doing.Talk && g.act==Doing.Talk ||
                    (at-f.map).sqrMagnitude<1.5f && Vector2.Dot(f.vel,g.vel)>.5f;
                if (!(grouped || together) || TalkScared22(j,now) || !TalkView22(j,at,out _)) continue;
                if (TalkKnow22(j).quiet<=now) return j;
            }
            return -1;
        }

        void TalkScan22(float now,float elapsed)
        {
            var motion=(player-scanFrom22)/Mathf.Max(elapsed,.05f);
            scanFrom22=player;
            Word world=TalkWorld22(now);
            bool ambient=current22.scene==null && now>=ambientAt22;
            bool urgent=now>=reactionAt22 && (current22.scene==null || current22.Background);
            int winner=-1, second=-1;
            float best=float.NegativeInfinity;
            Scene22 chosen=null;
            for (int i=0;i<TalkSlots22;i++)
            {
                if (!TalkBody22(i,out var at,out var facing) || TalkScared22(i,now)) continue;
                var toPlayer=player-at;
                float d2=toPlayer.sqrMagnitude;
                if (d2>14*14) continue;
                bool visible=TalkView22(i,at,out var view);
                if (i<FolkCapacity && Feet13 && !Move10Limp && d2<49 && TalkClear22(player,at)
                    && (current22.scene==null || !current22.Exchange))
                {
                    var f=folks[i];
                    Word pressure=TalkPressure22(toPlayer,Direction(facing),f.vel,motion,visible,view,f.state==FolkState.Walking);
                    if (TalkNotice22(i,pressure,now,elapsed,world)) return;
                }
                if (!visible || (!urgent && !ambient)) continue;
                ref var p=ref TalkKnow22(i);
                var facts=TalkFacts22(i,at,world,now,out Word fresh);
                fresh &= ~TalkBook22.Attention;
                Scene22 scene=urgent && fresh!=0 ? book22.Pick(Kind.react,facts,p.role,now,fresh) : null;
                int partner=-1;
                int priority=4;
                if (scene==null)
                {
                    if (!ambient || now<p.quiet || d2>121) continue;
                    priority=2;
                    if (i<FolkCapacity && folks[i].act==Doing.Phone && !Has(folks[i],StreetKit.Item.Umbrella))
                        scene=book22.Pick(Kind.phone,facts,p.role,now);
                    else if (i<FolkCapacity && (partner=TalkPartner22(i,now))>=0)
                        scene=book22.Pick(Kind.pair,facts,p.role,now);
                    if (scene==null)
                    {
                        partner=-1; priority=1;
                        scene=book22.Pick(Kind.react,facts & ~TalkBook22.Deeds,p.role,now);
                        var bark=book22.Pick(Kind.bark,facts,p.role,now);
                        if (bark!=null && (scene==null || bark.specificity>scene.specificity)) scene=bark;
                    }
                }
                if (scene==null) continue;
                float score=priority*1000+scene.specificity*100-Mathf.Sqrt(d2)-Mathf.Abs(view.x-.5f)*4;
                if (score<=best) continue;
                chosen=scene; best=score; winner=i; second=partner;
            }
            if (chosen!=null) TalkBegin22(chosen,winner,second,now);
            else if (ambient) ambientAt22=now+1;
        }

        internal void TalkTick22()
        {
            float dt=Valley.Dt, now=Valley.Time;
            prompt22=-1;
            mutedView22=TalkHidden22;
            if (mutedView22 || !Pad16.On) downTarget22=-1;
            if (dt<=0 || coop16ServerOn || World16Frozen) return;
            TalkTrack22(now);
            if (mutedView22) { if(current22.record76!=null)TalkSuspend22(now);scanFrom22=player; return; }
            TalkAdvance22(now,dt);
            prompt22=Events16Host.Events16Offers||Factions28Offers?-1:TalkTarget22(now);      // one prompt at a time; the talk around goes on
            if (walking || prompt22!=downTarget22) downTarget22=-1;
            if (prompt22>=0)
            {
                bool pad=!testing && Pad16.On;
                bool greet=I1Tap(Cmd.Greet) || walking&&!wheelOpen70&&pad&&Actions.Tap(Cmd.PadGreet);
                bool insult=I1Tap(Cmd.Insult);
                if (!walking && pad)
                {
                    int generation=TalkKnow22(prompt22).generation;
                    if (Actions.Tap(Cmd.DriveTalk))
                    {
                        downTarget22=prompt22; downIdentity22=generation; downSince22=now;
                    }
                    if (downTarget22==prompt22 && downIdentity22==generation)
                    {
                        if (now-downSince22>=.55f && (Actions.Held(Cmd.DriveTalk) || Actions.Released(Cmd.DriveTalk))) insult=true;
                        else if (Actions.Released(Cmd.DriveTalk)) greet=true;
                    }
                }
                if (greet || insult)
                {
                    downTarget22=-1;
                    var kind=greet ? Kind.greet : Kind.insult;
                    if (coop16On && prompt22<FolkCapacity) Coop29Address(prompt22,kind);
                    else TalkAddress22(prompt22,kind,now);
                    prompt22=-1;
                    return;
                }
            }
            if (TalkResume22(now)) return;
            scanIn22-=dt;
            if (scanIn22>0) return;
            float elapsed=Mathf.Min(.3f,.16f-scanIn22);
            scanIn22=.16f;
            if(Coop29OwnCrowd)TalkScan22(now,elapsed);
        }
    }
}
