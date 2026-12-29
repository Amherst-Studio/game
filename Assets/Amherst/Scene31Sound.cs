using UnityEngine;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal TownAudio SceneAudio45=>coop16ServerOn||Valley.Headless?null:townAudio;
        internal Vector2 ScenePlayer45=>player;
    }

    public sealed partial class Events16Host
    {
        bool sceneActive45;
        Vector2 place45;
        TownAudio audio45;
        string cue45;
        float next45,tap45,noise45;
        enum Tap45 { Idle,First,Gap,Second }
        Tap45 stage45;
        int calls45;

        void SceneSignal45(int kind,Vector2 at,int phase){
#if AMHERST_TESTS
            long start=Stopwatch.GetTimestamp();
#endif
            StopSound45();
            sceneActive45=phase!=2;
            if(kind==Events16Crates&&phase==1)events16Game?.SceneAudio45?.At("cars/trunk",at,2);
            if(phase==0){
                place45=at;
                calls45=0;
                next45=0;
                noise45=15;
                events16Game?.SceneNoise45(at);
                cue45=kind switch{
                    Events16Stranded or Events16Taxi=>"horn/car",
                    Events20Dent=>"car/bump_hard",
                    _=>null
                };
            }
#if AMHERST_TESTS
            ticks45+=Stopwatch.GetTimestamp()-start;
#endif
        }

        void Silence45(){
            audio45?.Director23?.StopScene45();
            audio45=null;
            tap45=0;stage45=Tap45.Idle;
        }

        void StopSound45(){
            Silence45();
            cue45=null;
        }

        void SceneTick45(float dt){
            if(events16Game==null)return;
            if(dt<=0){
                if(stage45!=Tap45.Idle||Homecoming.Rooms19Inside)Silence45();
                return;
            }
#if AMHERST_TESTS
            long start=Stopwatch.GetTimestamp();
            frames45++;
#endif
            noise45-=dt;
            if(noise45<=0){
                noise45+=15;
                events16Game.SceneNoise45(place45);
#if AMHERST_TESTS
                pulses45++;
#endif
            }
            if(cue45!=null)SoundTick45(events16Game,events16Game.SceneAudio45,dt);
#if AMHERST_TESTS
            ticks45+=Stopwatch.GetTimestamp()-start;
#endif
        }

        void SoundTick45(Homecoming game,TownAudio audio,float dt){
            var delta=place45-game.ScenePlayer45;
            float d2=delta.sqrMagnitude;
            if(d2<=25*25||game.Events16Server||Valley.Headless){StopSound45();return;}
            bool horn=cue45=="horn/car";
            Vector2 forward=Valley.OnFoot&&Valley.Cam!=null
                ?new Vector2(Valley.CamForward.x,-Valley.CamForward.z):WorldData.Direction(game.Events16Heading);
            next45-=dt;
            if(Homecoming.Rooms19Inside||horn&&d2<=40*40&&Vector2.Dot(delta,forward)<0){
                Silence45();
                return;
            }
            if(stage45!=Tap45.Idle){
                tap45-=dt;
                if(tap45>0)return;
                if(stage45!=Tap45.Gap){
                    audio45?.Director23?.StopScene45();
                    if(stage45==Tap45.First){stage45=Tap45.Gap;tap45=.17f;}
                    else stage45=Tap45.Idle;
                    return;
                }
            }
            if(stage45==Tap45.Idle&&next45>0)return;
            if(stage45==Tap45.Idle&&calls45>=5){StopSound45();return;}
            audio45=audio;
            if(audio45==null||!audio45.Live)return;
            if(stage45==Tap45.Idle){
                calls45++;
                next45=6+3*Valley.Hash01(Valley.Frame,calls45);
            }
            // Leave room for the cabin loss at highway distances.
            audio45.At(cue45,place45,(horn?8:12)+(Valley.Rain>.01f?4:0),scene:true);
            if(horn){stage45=stage45==Tap45.Idle?Tap45.First:Tap45.Second;tap45=.16f;}
        }
    }
}
