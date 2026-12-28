using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal void SceneNoise45(Vector2 at)=>Life21Noise(at,Life21Sound.Scene);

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
