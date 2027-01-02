#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        IEnumerator GroffWalk(){
            Vector2 c=Neighborhood.GroffCentre,u=Neighborhood.GroffAlong;
            Vector2 v=new Vector2(-u.y,u.x);
            var start=c-u*19;
            Place(start,Heading(u));Valley.RequestHour(13,true);
            yield return Settle(24);
            var car=parked;
            walking=move10Scripted=true;
            parked=start+v*10;Solid8Ensure(start,65);
            Move10Put(start,Heading(u));
            int resets=m10Resets;
            foreach(int sign in new[]{1,-1}){
                var target=c+sign*u*19;
                int steps=0;float error=0;
                while(Vector2.Distance(player,target)>.14f&&steps++<900){
                    m10InDir=(target-player).normalized;
                    Move10Walk(1f/30,1,0);Layer();
                    float t=Vector2.Dot(player-c,u);
                    if(Mathf.Abs(t)<9)
                        error=Mathf.Max(error,Mathf.Abs(m10Y-(-48.12f+.009f*t)));
                    Require(!Swim21Wading&&!Swim21Swimming&&m10Resets==resets,"Groff wet or reset at "+player);
                }
                Debug.Log($"Groff direction={sign} end={player} height={m10Y:F2} steps={steps} deck error={error:F3} resets={m10Resets-resets}");
                Require(steps<900&&error<.12f,"Groff crossing failed at "+player);
                Require(town.Blocked(c+sign*v*1.4f,.28f),"Groff rail missing");
            }
            m10InDir=default;move10Scripted=walking=false;parked=car;
            Debug.Log("PROBE PASS Groff Park 76 m round trip");
            if(!string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("AMHERST_SHOTS")))
                yield return ShotRows();
        }

        IEnumerator ConteProbe(){
            if(Valley.Has("-crossings")){yield return CrossingWalkProbe();yield break;}
            if(Valley.Has("-groff")){yield return GroffWalk();yield break;}
            Require(town.conteTrail!=null,"no Conte trail");
            int faults=0,checks=0;
            foreach(var path in new[]{town.conteRoad,town.conteDrive}){
                var focus=Vector2.positiveInfinity;
                foreach(var point in path){
                    if((focus-point).sqrMagnitude>100*100){
                        focus=point;town.Stream(focus,true);yield return null;
                    }
                    checks++;
                    if(town.Blocked(point,1.04f)&&faults++<14)Debug.LogWarning("Fort River drive obstruction "+point);
                }
                Debug.Log($"Fort River driving samples={checks} blocked={faults}");
            }
            for(int i=0;i<9;i++){
                var p=town.ConteDeck(i,0);town.Stream(p,true);yield return null;
                int blocked=0;
                for(int j=0;j<=20;j++){
                    var at=town.ConteDeck(i,j*.05f);
                    if(town.Blocked(at,.3f))blocked++;
                }
                Debug.Log($"Fort River lookout {i+1} approach obstructions={blocked}");
                faults+=blocked;
            }
            var q=town.conteTrail;
            Place(q[0],Heading(q[1]-q[0]));
            yield return Settle(5);
            var car=parked;walking=move10Scripted=true;
            parked=q[0]+new Vector2(2,7);
            Solid8Ensure(q[0],65);Move10Put(q[0],Heading(q[1]-q[0]));
            int resets=m10Resets,stuck=0,steps=0;
            var center=q[0];float distance=0;
            for(int k=1;k<q.Length+town.conteFork;k++){
                var next=q[k<q.Length?k:q.Length-1+town.conteFork-k];
                if((center-player).sqrMagnitude>45*45){
                    center=player;town.Stream(player,true);Solid8Ensure(player,65);yield return null;
                }
                for(int i=0;(player-next).sqrMagnitude>.15f*.15f;i++){
                    if(i>100){
                        if(stuck++<10)Debug.LogWarning($"Fort River stalled {k} at {player} toward {next}, blocked={town.Blocked(next,.3f)}");
                        Move10Put(next,Heading(next-player));break;
                    }
                    m10InDir=(next-player).normalized;
                    var before=player;
                    Move10Walk(1f/30,1,0);Layer();steps++;distance+=(player-before).magnitude;
                }
            }
            Debug.Log($"Fort River walk metres={distance:F1} steps={steps} stalls={stuck} resets={m10Resets-resets} closure={(player-q[0]).magnitude:F2}");
            m10InDir=default;move10Scripted=walking=false;parked=car;
            Require(stuck==0&&resets==m10Resets&&faults==0,"Fort River traverse");
        }
    }
}
#endif
