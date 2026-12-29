using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Vector2 audience49;
        int remainingLooks49,remainingStops49;
        float nextLook49,until49;

        internal void SceneNoise45(Vector2 at){
            if(!Life21Local)return;
            audience49=at;
            remainingLooks49=3;
            remainingStops49=1;
            nextLook49=.12f;
            until49=1.6f;
        }

        bool Free49(int i,Folk f)=>f.alive&&(f.state==FolkState.Walking||f.state==FolkState.Standing)&&f.act==Doing.None&&
            f.life21==0&&f.rag==null&&!f.pinned&&f.flee<=0&&f.bump<=0&&f.flinch<=0&&
            f.life21Swing<=0&&f.life21Hurt<=0&&f.life21Pose==Life21Pose.None&&
            f.faction28==0&&!Guns27Dead(f)&&!Rage27Pursuer(f.id)&&!Assigned22(f)&&f.seasonJump22<=0&&
            !Life21Claimed(i,f.id)&&Talk16Host.Instance?.ActiveSpeakerId!=f.id&&
            !(memory22!=null&&current22.scene!=null&&(current22.a==i||current22.b==i));

        bool Sees49(int i,Folk f,Vector2 at){
            float d=(f.map-at).sqrMagnitude;
            if(d>625||d<=.04f||!Free49(i,f)||f.gawk>0)return false;
            var eye=data.World(f.map,f.lift+1.55f*f.scale);
            return Guns27Sight(eye,Guns27Chest(at,1))&&Guns27Sight(Valley.CamPos,eye);
        }

        // Pick again at each beat. Someone about to cross may have stepped off the curb.
        void Audience49(float dt){
            if(remainingLooks49==0||!Life21Local||(until49-=dt)<=0||(nextLook49-=dt)>0)return;
            int pick=-1;
            float best=float.MaxValue;
            bool stop=false;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.life21Attention.event49||(f.map-audience49).sqrMagnitude>625)continue;
                bool can=remainingStops49>0&&Rag10On&&Life21CanStop(f)&&life21Stop!=Life21Stop.EndNow&&folkWalks.Kind(f.map)==FolkWalks.Walk;
                var delta=audience49-f.map;
                float angle=Mathf.Abs(Angle(f.heading,WorldData.Heading(delta)))*Mathf.Rad2Deg;
                // Save the full turn for someone who stops. Baked poses cannot look back.
                if(!can&&angle>55||!InView48(data.World(f.map,f.lift)))continue;
                int used=0;
                foreach(var other in folks)
                    if(other.alive&&other.rig==f.rig&&other.life21Attention.event49)used++;
                if(used>=folkRigsPerPerson)continue;
                float score=delta.magnitude+(can?-500-angle*.25f:angle)+(f.near>=0?-20:0);
                if(score>=best||!Sees49(i,f,audience49))continue;
                best=score;pick=i;stop=can;
            }
            if(pick<0){nextLook49=.2f;return;}
            var person=folks[pick];
            ref var n=ref Life21Mind(person);
            n.event49=true;n.shake=n.delay=0;n.sound=audience49;
            n.focus=Life21Focus.None;
            n.noise=2.4f+Valley.Hash01(person.id,Valley.Frame);
            Life21Look(person,Life21Focus.Sound,audience49,n.noise);
            if(stop){
                remainingStops49--;
                n.watching=true;n.watchAt=person.gawkAt=audience49;
                person.gawkWait=0;person.gawk=n.noise;person.backing=false;
            }
            remainingLooks49--;
            nextLook49=.24f+.19f*Valley.Hash01(person.id,49);
        }

        float steam45;
        bool Breakdown45(Vector2 at,float face){
            if(Valley.Headless||coop16ServerOn)return false;
#if AMHERST_TESTS
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            if(!Valley.Paused&&OnSpray18&&(Valley.Rain>.01f||season22?.cold>.01f)
                &&(at-player).sqrMagnitude<80*80){
                steam45-=Valley.Dt;
                if(steam45<=0){
                    steam45=.32f;
                    var hood=data.World(at+WorldData.Direction(face)*1.45f,1.04f);
                    Crash8Emit(Crash8Steamy,hood,Vector3.up*.85f,.16f,1.35f);
                }
            }
            bool lit=Mathf.Repeat(Time.time,1.1f)<.55f;
#if AMHERST_TESTS
            Events16Host.Live?.VisualCost45(start);
#endif
            return lit;
        }

        void Greet45(Missions13Actor a,Vector2 v,float dt){
            var body=a.body;
            var rig=body.rig;
            if(rig==null||!rig.head)return;
            float d2=v.sqrMagnitude;
            if(d2>25*25&&body.wave==0&&body.yaw45==0)return;
#if AMHERST_TESTS
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            float yaw=d2<=25*25&&d2>.2f?Angle(a.facing,WorldData.Heading(v))*Mathf.Rad2Deg:0;
            body.yaw45=Mathf.MoveTowards(body.yaw45,Mathf.Clamp(yaw,-55,55),dt*210);
            if(body.yaw45!=0)rig.head.rotation=Quaternion.AngleAxis(body.yaw45,Vector3.up)*rig.head.rotation;
            // Finish the blend even if the player backs out mid-wave.
            if(body.wave>0&&body.wave<1.55f||body.wave==0&&d2<=18*18&&street13Stars==0){
                body.wave+=dt;
                Wave31(rig,body.wave);
            }else if(d2>25*25)body.wave=0;
            else if(street13Stars>0)body.wave=2;
#if AMHERST_TESTS
            Events16Host.Live?.VisualCost45(start);
#endif
        }
    }
}
