#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Short free coasts lose speed even on level asphalt. Feed the normal
        // driving controls while TerrainCoast measures each fixed physics step.
        IEnumerator CrossingDriveProbe(){
            Require(!Valley.Headless,"Crossing drives need streamed solids");
            var rows=ReadShots(System.Environment.GetEnvironmentVariable("AMHERST_SHOTS"));
            trafficNone=true;mute=true;
            Time.captureDeltaTime=.05f;
            testPace=9;
            yield return Settle(10);
            foreach(var r in rows){
                Vector2 d=r.aim-r.eye;
                Require(r.mode=="coast"&&d.magnitude>=1&&d.magnitude<=24,"Crossing route "+r.name);
                Place(r.eye,Heading(d));
                yield return Settle(8);
                for(int k=0;k<180&&!TerrainReady(r);k++)yield return null;
                Require(TerrainReady(r)&&solid8!=null,"Crossing solids "+r.name);
                Solid8Ensure((r.eye+r.aim)*.5f,d.magnitude*.5f+6);
                testLine=new System.Collections.Generic.List<Vector2>{r.eye,r.aim+d.normalized*12};
                testVertex=0;testThrottle=true;
                yield return TerrainCoast(r);
                testThrottle=false;
            }
            Debug.Log($"AMHERST powered crossing survey recorded {rows.Count} segments");
        }

        IEnumerator CrossingWalkProbe(){
            if(Valley.Has("-crossingDrive")){yield return CrossingDriveProbe();yield break;}
            // Road centreline probes must not compete with live cars.
            bool previousTraffic=trafficNone;
            trafficNone=true;
            move10Known=move10On=swim21Known=swim21Live=true;
            int errors=0;
            foreach(var b in Neighborhood.waterSpans){
                float end=b.join+1;
                var start=b.Map(-end);
                Place(start,Heading(b.axis));
                yield return Settle(8);
                for(int i=0;i<180&&town.Tile(start)==null;i++)yield return null;
                Require(town.Tile(start)!=null,"Missing crossing tile "+b.name);
                var car=parked;
                walking=move10Scripted=true;
                parked=start+b.side*12;Solid8Ensure(start,65);
                Move10Put(start,Heading(b.axis));
                int resets=m10Resets;
                var focus=start;
                foreach(int sign in new[]{1,-1}){
                    var target=b.Map(sign*end);
                    int steps=0;float deviation=0;
                    bool wet=false,rails=b.kind==Neighborhood.SpanKind.Drain;
                    int limit=Mathf.CeilToInt(60*end+300);
                    while((player-target).sqrMagnitude>.0225f&&steps++<limit){
                        if((player-focus).sqrMagnitude>40*40){
                            focus=player;town.Stream(player,true);Solid8Ensure(player,65);yield return null;
                        }
                        m10InDir=(target-player).normalized;
                        Move10Walk(1f/30,1,0);Layer();
                        wet|=Swim21Wading||Swim21Swimming;
                        float t=Vector2.Dot(player-b.centre,b.axis);
                        if(!rails&&Mathf.Abs(t)<.12f&&town.Tile(b.centre)!=null)
                            rails=!town.Blocked(b.centre,.28f)&&town.Blocked(b.Map(0,sign*b.half),.28f);
                        if(!b.OnGrade&&Mathf.Abs(t)<b.end)
                            deviation=Mathf.Max(deviation,Mathf.Abs(m10Y-b.level-t*b.slope));
                        if(wet||m10Resets!=resets)break;
                    }
                    bool stalled=(player-target).sqrMagnitude>.0225f;
                    bool ok=!wet&&!stalled&&rails&&deviation<.15f&&m10Resets==resets;
                    if(!ok)errors++;
                    Debug.Log($"Crossing {b.name} dir={sign} pass={ok} steps={steps} at={player} wet={wet} stalled={stalled} rails={rails} heightError={deviation:F3} resets={m10Resets-resets}");
                    if(stalled)break;
                }
                m10InDir=default;move10Scripted=walking=false;parked=car;
            }
            trafficNone=previousTraffic;
            Debug.Log($"Crossing survey errors={errors}");
            yield return GroffWalk();
            Require(errors==0,"water crossings");
        }
    }
}
#endif
