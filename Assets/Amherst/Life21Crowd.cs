using UnityEngine;
using static Amherst.WorldData;
#if AMHERST_TESTS
using Unity.Profiling;
using Stopwatch = System.Diagnostics.Stopwatch;
#endif

namespace Amherst
{
    public sealed partial class Homecoming
    {
        struct Life21Audience {
            public Vector2 at;
            public float age,next,length;
            public int wanted,taken,attempts;
        }
        struct Life21Witness {
            public int actor,slot,id,role;
            public Vector2 at,spot;
            public float age,leave,watch;
            public bool arrived,said,leaving;
        }
        struct Life21QueueHorn {
            public Neighbor wreck;
            public int uid,first,second,taps;
            public float until;
        }
        readonly Life21Audience[] life21Audiences=new Life21Audience[3];
        readonly Life21Witness[] life21Witnesses=new Life21Witness[6];
        readonly Life21QueueHorn[] life21Horns=new Life21QueueHorn[Crash8Slots];
        float life21QueueCheck,life21HornRest,life21Departure;
        int life21ImpactCount;
        bool life21Listening;

        static bool Life21CanStop(Folk f)=>f.state==FolkState.Walking&&f.act==Doing.None&&
            f.lead<0&&f.partner<0&&f.rag==null&&!f.pinned&&f.flee<=0&&f.bump<=0&&f.life21==0;
        bool Life21Local=>Life21Authority&&folkReady&&StreetLife&&Life21RagReady&&
            (!Valley.Testing||life21ProbeMode);

        partial void Life21Noise(Vector2 at,Life21Sound kind){
            if(!Life21Local||folks==null)return;
            float range,min,max,watch=0,chance=0,run=0,fear=0;
            switch(kind){
                case Life21Sound.Horn:range=25;min=1;max=2;break;
                case Life21Sound.Skid:range=30;min=2;max=3;watch=15;chance=.25f;break;
                case Life21Sound.Crash:range=45;min=3;max=5;watch=25;chance=.6f;run=7;fear=.12f;break;
                case Life21Sound.Shout:range=14;min=1.5f;max=3;watch=8;chance=.2f;break;
                case Life21Sound.Blow:range=18;min=2;max=4;watch=14;chance=.5f;run=4;fear=.1f;break;
                default:range=35;min=2;max=4;watch=20;chance=.4f;break;
            }
            int salt=unchecked(2117+Valley.Frame*7+(int)kind);
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.life21!=0||f.rag!=null||f.pinned||f.flee>0||f.bump>0)continue;
                float d=(f.map-at).sqrMagnitude;
                if(d>range*range||Life21Claimed(i,f.id)||!Street13Line(f.map,at))continue;
                ref var n=ref Life21Mind(f);
                if(kind==Life21Sound.Horn){
                    if(n.firstHorn>life21Age)continue;
                    n.firstHorn=n.secondHorn;n.secondHorn=life21Age+10;
                }
                if(n.noise>max&&kind!=Life21Sound.Blow)continue;
                n.shake=0;n.sound=at;n.noise=Mathf.Lerp(min,max,Valley.Hash01(f.id,salt));
                n.delay=.15f+.45f*Valley.Hash01(f.id,salt+1);
                if(!Life21CanStop(f)||Assigned22(f)||f.seasonJump22>0||folkWalks.Kind(f.map)!=FolkWalks.Walk||life21Stop==Life21Stop.EndNow)continue;
                if(d<run*run&&Valley.Hash01(f.id,salt+2)<fear&&FolkRun(f.map,(f.map-at).normalized,8.4f)>=8){
                    int actor=Life21Take(i,4,0);
                    if(actor>=0){
                        f.gawkAt=at;
                        Life21Give(actor,Life21Exit.Flee,at);
                        if(f.flee>0)f.fleeWait=n.delay;
                        continue;
                    }
                }
                if(d>=watch*watch||Valley.Hash01(f.id,salt+3)>=chance||f.gawk>0&&!n.watching)continue;
                float span=kind==Life21Sound.Crash?5+6*Valley.Hash01(f.id,salt+4):
                    kind==Life21Sound.Blow?4+4*Valley.Hash01(f.id,salt+4):n.noise;
                n.watching=true;n.watchAt=f.gawkAt=at;f.gawkWait=n.delay;f.gawk=span;f.backing=false;
            }
            // A follower keeps walking with the leader. Share the glance, never a gawk timer.
            foreach(var f in folks){
                if(!f.alive||(uint)f.lead>=folks.Length||f.rag!=null||f.life21!=0)continue;
                var lead=folks[f.lead];
                if(!lead.alive||lead.id!=f.leadId||lead.life21!=0)continue;
                ref var n=ref Life21Mind(f);
                ref var other=ref Life21Mind(lead);
                if(n.sound==at&&other.sound==at&&n.noise>0&&other.noise>0){
                    n.noise=other.noise;n.delay=Mathf.Min(.6f,other.delay+.09f);
                }
            }
            // A requests its crash audience explicitly. A blow can also come without a B gather call.
            if(kind==Life21Sound.Blow)Life21Gather(at,4,24);
        }
        partial void Life21Gather(Vector2 at,int most,float seconds){
            if(!Life21Local||most<=0||seconds<=0||life21Stop==Life21Stop.EndNow||Life21Event(at))return;
            int free=-1;
            for(int i=0;i<life21Audiences.Length;i++){
                ref var g=ref life21Audiences[i];
                if(g.wanted==0){free=i;continue;}
                if((g.at-at).sqrMagnitude<36)return;
            }
            if(free<0)return;
            life21Audiences[free]=new Life21Audience{at=at,wanted=Mathf.Min(6,most),
                length=Mathf.Clamp(seconds,12,35),next=.95f};
        }
        bool Life21OwnWitness(in Life21Witness w,out Folk f){
            f=null;
            return w.role!=0&&Life21Has(w.actor,out f)&&f.life21==4&&f.id==w.id&&life21Cast[w.actor].slot==w.slot;
        }
        // An onlooker who saw the player's crime phones it in (Heat21.cs) and stops being an onlooker.
        bool Life21Onlooker(int slot){
            foreach(var w in life21Witnesses)if(w.slot==slot&&Life21OwnWitness(w,out _))return true;
            return false;
        }
        void Life21StopWatching(int slot){
            for(int i=0;i<life21Witnesses.Length;i++){
                ref var w=ref life21Witnesses[i];
                if(w.slot!=slot||!Life21OwnWitness(w,out var f))continue;
                Life21ClearBlow(f);Life21Release(w.actor,f,false);w=default;
            }
        }
        partial void Life21GatherDrop(){
            // Reset first clears the cast in A. A normal end still has actors to walk away.
            System.Array.Clear(life21Audiences,0,life21Audiences.Length);
            float stagger=0;
            for(int i=0;i<life21Witnesses.Length;i++){
                ref var w=ref life21Witnesses[i];
                if(!Life21OwnWitness(w,out _)){w=default;continue;}
                w.leave=Mathf.Min(w.leave,w.age+.45f+stagger);stagger+=.65f;
            }
            if(life21Stage==Life21Stage.Idle){
                System.Array.Clear(life21Horns,0,life21Horns.Length);
                life21Choose=life21HornRest=life21QueueCheck=life21Departure=0;life21Listening=false;
            }
        }
#if AMHERST_TESTS
        static readonly ProfilerMarker crowd126RecruitMarker=new ProfilerMarker("Life21.Recruit");
        static readonly ProfilerMarker crowd126SpotMarker=new ProfilerMarker("Life21.Spot");
        static readonly ProfilerMarker crowd126AssignMarker=new ProfilerMarker("Life21.AssignWitness");
        int crowd126Attempts,crowd126Hired,crowd126Found,crowd126Missed,crowd126Rooms,crowd126Samples;
        long crowd126Recruit,crowd126Peak,crowd126Hits,crowd126Misses,crowd126HitPeak,crowd126MissPeak,crowd126Bytes;
        void Crowd126Report(){
            double ms=1000.0/Stopwatch.Frequency;
            Debug.Log($"PROBE INFO Life21 recruitment attempts={crowd126Attempts} assigned={crowd126Hired} total={crowd126Recruit*ms:F3}ms max={crowd126Peak*ms:F3}ms bytes={crowd126Bytes} "+
                $"spot found={crowd126Found} total={crowd126Hits*ms:F3}ms max={crowd126HitPeak*ms:F3}ms failed={crowd126Missed} total={crowd126Misses*ms:F3}ms max={crowd126MissPeak*ms:F3}ms room={crowd126Rooms} pavement={crowd126Samples}");
        }
#endif
        bool Life21Pavement(Vector2 from,Vector2 to){
            var delta=to-from;
            int steps=Mathf.CeilToInt(delta.magnitude*4);
            for(int i=1;i<=steps;i++){
#if AMHERST_TESTS
                crowd126Samples++;
#endif
                var p=from+delta*((float)i/steps);
                if(folkWalks.Kind(p)!=FolkWalks.Walk||ParkedAt(p,.26f)||town.InBuilding(p))return false;
            }
            return true;
        }
        struct Crowd126Point {
            internal Vector2 point;
            internal float score;
        }
        readonly Crowd126Point[] crowd126Points=new Crowd126Point[17*4];
        bool Life21Spot(Folk f,Vector2 centre,out Vector2 spot){
#if AMHERST_TESTS
            using var sample126=crowd126SpotMarker.Auto();
#endif
            spot=default;
            var away=(centre-FolkEye).normalized;
            if(away.sqrMagnitude<.5f)away=Direction(f.heading);
            float bearing=Heading(away),distance=(f.map-centre).sqrMagnitude;
            int count=0;
            // Work from the listener's side inwards, keeping the near half of the view clear.
            for(int k=0;k<17;k++){
                float angle=bearing+(k-8)*.193f+.055f*(Valley.Hash01(f.id,k+215)-.5f);
                var dir=Direction(angle);
                float jitter=.16f*Valley.Hash01(f.id,238+k);
                for(int r=0;r<4;r++){
                    var p=centre+dir*(4.7f+r*.68f+jitter);
                    float score=(p-f.map).sqrMagnitude;
                    if(score>=144||score<.36f||(p-centre).sqrMagnitude>=distance||
                       folkWalks.Kind(p)!=FolkWalks.Walk)continue;
                    // Keep the earlier angle and radius first when distances tie.
                    int i=count++;
                    while(i>0&&crowd126Points[i-1].score>score){
                        crowd126Points[i]=crowd126Points[i-1];i--;
                    }
                    crowd126Points[i]=new Crowd126Point{point=p,score=score};
                }
            }
            for(int i=0;i<count;i++){
                var p=crowd126Points[i].point;
                bool free=true;
                foreach(var w in life21Witnesses)if(w.role!=0&&(w.spot-p).sqrMagnitude<1.4f){free=false;break;}
                if(!free||!Street13Line(p,centre))continue;
#if AMHERST_TESTS
                crowd126Rooms++;
#endif
                if(!StreetRoom(p)||!Life21Pavement(f.map,p))continue;
                spot=p;return true;
            }
            return false;
        }
        void Life21Recruit(ref Life21Audience g){
#if AMHERST_TESTS
            using var sample126=crowd126RecruitMarker.Auto();
#endif
            int index=-1;
            for(int i=0;i<life21Witnesses.Length;i++)if(life21Witnesses[i].role==0){index=i;break;}
            if(index<0)return;
            int choice=-1;float best=float.PositiveInfinity;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||!Life21CanStop(f)||Protected22(i,f)||f.jogger||Has(f,StreetKit.Item.Umbrella)||Life21Claimed(i,f.id))continue;
                ref var n=ref Life21Mind(f);
                if(n.delay>0||n.noise<=0||(n.sound-g.at).sqrMagnitude>36||n.next>life21Age)continue;
                float d=(f.map-g.at).sqrMagnitude;
                if(d<5*5||d>18*18||folkWalks.Kind(f.map)!=FolkWalks.Walk)continue;
                float score=d+(n.watching?0:50);
                if(score<best){choice=i;best=score;}
            }
            if(choice<0)return;
            var candidate=folks[choice];candidate.life21Attention.next=life21Age+4;
#if AMHERST_TESTS
            long start126=Stopwatch.GetTimestamp();
#endif
            bool found=Life21Spot(candidate,g.at,out var spot);
#if AMHERST_TESTS
            long elapsed126=Stopwatch.GetTimestamp()-start126;
            if(found){
                crowd126Found++;crowd126Hits+=elapsed126;crowd126HitPeak=System.Math.Max(crowd126HitPeak,elapsed126);
            }else{
                crowd126Missed++;crowd126Misses+=elapsed126;crowd126MissPeak=System.Math.Max(crowd126MissPeak,elapsed126);
            }
#endif
            if(!found)return;
#if AMHERST_TESTS
            using var assign126=crowd126AssignMarker.Auto();
#endif
            int actor=Life21Take(choice,4,3);
            if(actor<0)return;
            candidate.life21Attention.watching=false;
            int order=g.taken++;
            // First to arrive offers help, the next films. Later spectators take quieter turns.
            int role=order==0?1:order%3==1?2:3;
            float leave=Mathf.Lerp(12,g.length,Valley.Hash01(candidate.id,252+life21Serial));
            life21Witnesses[index]=new Life21Witness{slot=choice,id=candidate.id,actor=actor,
                role=role,spot=spot,at=g.at,leave=leave};
            Life21Go(actor,spot,1.4f+.32f*Valley.Hash01(candidate.id,299));
        }
        void Life21WitnessTick(ref Life21Witness w,float dt){
            if(!Life21OwnWitness(w,out var f)){w=default;return;}
            w.age+=dt;
            if(w.age>=w.leave&&w.age<35&&life21Departure>0)return;
            if(f.rag!=null||f.bump>0||f.flee>0||life21Stop==Life21Stop.EndNow||Life21Event(w.at)||
                folkWalks.Kind(f.map)!=FolkWalks.Walk||w.age>=w.leave||!w.arrived&&w.age>=9){
                if(w.age>=w.leave)life21Departure=.8f;
                Life21Give(w.actor,Life21Exit.Walk,w.at);w=default;return;
            }
            if(w.age>=w.leave-.45f){
                if(!w.leaving){
                    w.leaving=true;Life21Pose_(w.actor,Life21Pose.None);
                    Life21Face(w.actor,f.map+(f.map-w.at));
                }
                return;
            }
            if(!w.arrived){
                if(!Life21There(w.actor))return;
                if((f.map-w.spot).sqrMagnitude>.09f){Life21Give(w.actor,Life21Exit.Walk,w.at);w=default;return;}
                Life21Face(w.actor,w.at);w.arrived=true;
            }
            w.watch+=dt;
            float t=w.watch;
            var pose=Life21Pose.Listen;
            if(w.role==1){
                if(t<2.7f)pose=Life21Pose.Calm;
                else if(t<4.2f)pose=Life21Pose.Speak;
                else if(t<9&&life21Stage>=Life21Stage.Hit&&(life21At-w.at).sqrMagnitude<36){
                    Life21Phone(w.actor);return;
                }
            }else if(w.role==2&&t>.65f&&t<12)pose=Life21Pose.Film;
            else if(w.role==3&&t>1.25f&&t<3)pose=Life21Pose.Speak;
            else if(t>6&&t<8)pose=Life21Pose.Arms;
            Life21Pose_(w.actor,pose);
            if(pose==Life21Pose.Speak&&!w.said){
                Life21Say(w.actor,"crowd",ref w.said);
            }
        }
        void Life21TrafficHorns(){
            for(int i=0;i<crash8Cars.Length;i++){
                var s=crash8Cars[i];
                ref var q=ref life21Horns[i];
                if(s==null||!s.active||!s.wreck||s.car==null||s.uid!=s.car.uid||
                    !Life21Valid(s.car,s.uid)||Life21Paired(s.car)&&s.car==life21Pair[0].car){
                    q=default;continue;
                }
                if(q.wreck!=s.car||q.uid!=s.uid)q=new Life21QueueHorn{wreck=s.car,uid=s.uid};
                if(q.taps>=3||life21HornRest>0||q.until>life21Age)continue;
                var wreck=s.car;
                Neighbor best=null;
                foreach(var c in traffic){
                    if(c.crash8!=0||c.life21!=0||c.ride14||c.gone||c.hornIn>0||c.stuck<=4||
                        c.deck!=wreck.deck||Vector2.Dot(c.forward,wreck.forward)<.72f)continue;
                    var rel=wreck.lane-c.lane;
                    if(rel.sqrMagnitude>900||Vector2.Dot(rel,c.forward)<=0||Mathf.Abs(Vector2.Dot(rel,Life21Right(c.forward)))>2)continue;
                    int used=(q.first==c.uid?1:0)+(q.second==c.uid?1:0);
                    if(used>=(c.stuck>15?2:1))continue;
                    if(best==null||best.stuck<c.stuck)best=c;
                }
                if(best==null)continue;
                if(q.taps==0)q.first=best.uid;else q.second=best.uid;
                q.taps++;q.until=life21Age+4;
                life21HornRest=4;
                Life21Horn(best);
            }
        }
        void Life21Everyday(float dt){
            if(life21Listening&&crash8Impacts>life21ImpactCount&&crash8LastDv>4)
                Life21Noise(player,Life21Sound.PlayerCrash);
            life21Listening=true;life21ImpactCount=crash8Impacts;
            int weather=Valley.Rain>.15f?1:Valley.Rain<.08f?-1:0;
            bool fast=!walking&&!aboard14&&Mathf.Abs(speed)>6;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];if(!f.alive)continue;
                ref var n=ref Life21Mind(f);
                if(n.watching){
                    if(f.gawk<=0||f.gawkAt!=n.watchAt||Life21Claimed(i,f.id)||f.life21!=0)n.watching=false;
                    else if(!Life21CanStop(f)||life21Stop==Life21Stop.EndNow||folkWalks.Kind(f.map)!=FolkWalks.Walk){
                        f.gawk=f.gawkWait=0;n.watching=false;
                    }
                }
                if(f.life21!=0||f.rag!=null||f.pinned||Life21Claimed(i,f.id))continue;
                if(fast&&n.passRest<=0&&f.state!=FolkState.Sitting&&(f.map-player).sqrMagnitude<2.25f){
                    f.flinch=Mathf.Max(f.flinch,.6f);n.shake=.85f;n.passRest=5;
                    n.sound=player;n.delay=.15f;n.noise=1.25f;
                }
                if(weather!=0&&n.weather!=weather){
                    n.weather=weather;n.rainDue=3+37*Valley.Hash01(f.id,weather>0?254:255);
                }
                if(n.weather==0||n.rainDue<0)continue;
                if(n.rainDue>0){n.rainDue=Mathf.Max(0,n.rainDue-dt);continue;}
                bool open=n.weather>0&&Valley.Hash01(f.id,27)<.55f;
                if(Has(f,StreetKit.Item.Umbrella)==open){n.rainDue=-1;continue;}
                if(open&&(f.jogger||f.state==FolkState.Sitting||f.act==Doing.Phone||f.flee>0))continue;
                if((f.map-FolkEye).sqrMagnitude<=100&&!Life21Hidden(f.map))continue;
                int mask=1<<(int)StreetKit.Item.Umbrella;
                if(open)f.wear|=mask;else f.wear&=~mask;
                n.rainDue=-1;
            }
        }
        partial void Life21CrowdTick(float dt){
            if(!Life21Local)return;
            Life21Everyday(dt);
            life21Departure-=dt;
            for(int i=0;i<life21Witnesses.Length;i++)if(life21Witnesses[i].role!=0)
                Life21WitnessTick(ref life21Witnesses[i],dt);
            for(int i=0;i<life21Audiences.Length;i++){
                ref var g=ref life21Audiences[i];
                if(g.wanted==0)continue;
                g.age+=dt;
                if(g.age>g.length||life21Stop==Life21Stop.EndNow||Life21Event(g.at)){g=default;continue;}
                if(g.age<g.next||g.taken>=g.wanted||g.attempts>=12||g.age>5)continue;
                g.attempts++;g.next=g.age+.23f;
#if AMHERST_TESTS
                long bytes126=System.GC.GetAllocatedBytesForCurrentThread(),start126=Stopwatch.GetTimestamp();
                int taken126=g.taken;
#endif
                Life21Recruit(ref g);
#if AMHERST_TESTS
                long elapsed126=Stopwatch.GetTimestamp()-start126;
                crowd126Attempts++;crowd126Hired+=g.taken-taken126;
                crowd126Recruit+=elapsed126;crowd126Peak=System.Math.Max(crowd126Peak,elapsed126);
                crowd126Bytes+=System.GC.GetAllocatedBytesForCurrentThread()-bytes126;
#endif
            }
            life21HornRest-=dt;
            if((life21QueueCheck-=dt)<=0){
                life21QueueCheck=.25f;Life21TrafficHorns();
            }
        }
    }
}
