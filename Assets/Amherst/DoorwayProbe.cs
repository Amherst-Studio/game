#if AMHERST_TESTS
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst
{
    sealed partial class Rooms19Host
    {
        // -amherstTest -detail -rooms19Probe -doorwayProbe
        // The rooms flag enables Move10 and suppresses the default driving tests.
        // Rooms19.cs selects this coroutine in place of the original interaction probe.
        sealed class DoorTrace
        {
            public string error,stage="setup";
            public bool entered,exited;
            public int steps;
            public float maxStep,deepest;
        }

        IEnumerator DoorwayProbe()
        {
            string[] names={"antonios","cvs","homedepot","walmart","cinemark","townhall","library"};
            int success=0,entries=0,exits=0;
            Debug.Log("AMHERST doorway probe starting, sites "+names.Length);
            yield return null;
            foreach(string name in names){
                var trace=new DoorTrace();
                int i=Index(name);
                if(i<0)trace.error="absent from packed rooms";
                else if(!Continuous(book.rooms[i]))trace.error="no physical door in pack";
                else if(!game.Rooms19RealWalk)trace.error="Move10 unavailable, include -rooms19Probe";
                else{
                    var visit=DoorwayVisit(i,trace);
                    try{
                        while(true){
                            bool more;
                            try{more=visit.MoveNext();}
                            catch(Exception e){trace.error=e.ToString();break;}
                            if(!more)break;
                            yield return visit.Current;
                        }
                    }finally{
                        game.Rooms19Hold(Key.W,false);
                        game.Rooms19Hold(Key.S,false);
                        game.Rooms19Cast(Key.Digit2,false);
                    }
                }
                if(trace.entered)entries++;
                if(trace.exited)exits++;
                bool pass=trace.error==null&&trace.entered&&trace.exited;
                if(pass)success++;
                var p=i>=0?book.rooms[i].Local(game.Rooms19Player):default;
                var site=i>=0?live[i]:null;
                var leaf=site?.leaf;
                string state=leaf?$"locked={leaf.Locked} open={leaf.IsOpen}":"no leaf";
                Debug.Log($"PROBE {(pass?"PASS":"FAIL")} doorway {name} phase={trace.stage} "+
                    $"entered={trace.entered} exited={trace.exited} frames={trace.steps} maxStep={trace.maxStep:F3} "+
                    $"deepest={trace.deepest:F2} local=({p.x:F2},{p.y:F2}) hour={Valley.Hour:F2} "+
                    $"loaded={site?.ready} aperture={site?.aperture?.Ready} {state} "+
                    $"{game.Rooms19State()} reason={trace.error??"ok"}");
                yield return null;
            }
            Debug.Log($"PROBE DONE doorway sites={names.Length} entered={entries} exited={exits} passed={success} fails={names.Length-success}");
            Application.Quit(success==names.Length?0:1);
        }

        // The only relocations are setup. Leave the car off the approach line
        // and put the pedestrian on the pavement once. Everything after that
        // uses normal held movement input, including the return trip.
        IEnumerator DoorwayVisit(int i,DoorTrace t)
        {
            var r=book.rooms[i];
            float angle=r.heading*Mathf.Deg2Rad;
            Valley.RequestHour(12,true);
            game.Teleport(r.Map(9,-3),angle);
            yield return null;
            game.Rooms19AtDoor(doors[i][0],r.heading);
            t.stage="load";
            double timeout=Time.realtimeSinceStartupAsDouble+180;
            bool dismiss=false;
            int settled=0;
            while(settled<4){
                yield return null;
                if(dismiss){game.Rooms19Cast(Key.Digit2,false);dismiss=false;}
                if(failed||live[i]?.failed==true){t.error="room load failed";yield break;}
                if(Time.realtimeSinceStartupAsDouble>timeout){t.error="stream, aperture or input readiness timeout";yield break;}
                // Dismiss an incoming phone call during setup. Never press Interact.
                if(game.Rooms19Offer){game.Rooms19Cast(Key.Digit2,true);dismiss=true;}
                var loaded=live[i];
                bool ready=loaded!=null&&loaded.ready&&loaded.seats.Count==0&&loaded.aperture!=null&&loaded.aperture.Ready
                    &&loaded.leaf&&!loaded.leaf.Locked&&r.Open(Valley.Hour)&&game.Rooms19Free&&!Fading&&inside==null;
                settled=ready?settled+1:0;
            }
            var site=live[i];
            var prev=game.Rooms19Player;
            var start=r.Local(prev);
            if(start.y> -1.25f){t.error="approach did not start on street";yield break;}
            Debug.Log($"AMHERST doorway walking {r.name} {r.doorType} from ({start.x:F2},{start.y:F2})");
            for(int leg=0;leg<2;leg++){
                bool inbound=leg==0;
                t.stage=inbound?"enter":"exit";
                // Keep looking into the shop and back out with S. This also tests
                // pushing a hinge with one's back and a slider sensing both sides.
                Key key=inbound?Key.W:Key.S;
                float sign=inbound?1:-1;
                float best=sign*r.Local(prev).y;
                double progress=Time.realtimeSinceStartupAsDouble;
                timeout=progress+90;
                int idle=0;
                bool crossed=false;
                game.Rooms19Hold(key,true);
                while(true){
                    var before=r.Local(prev);
                    var aim=r.Map(0,before.y+sign*.85f);
                    game.Rooms19Heading=WorldData.Heading((aim-prev)*sign);
                    yield return null;
                    var now=game.Rooms19Player;
                    var p=r.Local(now);
                    float delta=(now-prev).magnitude;
                    prev=now;
                    t.steps++;
                    t.maxStep=Mathf.Max(t.maxStep,delta);
                    t.deepest=Mathf.Max(t.deepest,p.y);
                    double stamp=Time.realtimeSinceStartupAsDouble;
                    if(!game.Rooms19Walking||Fading){t.error="lost walking state or faded";yield break;}
                    if(live[i]!=site||!site.leaf||site.failed){t.error="door or room unloaded";yield break;}
                    // Player dt is capped at .066 s. A normal W step is ~.11 m at that cap.
                    if(!float.IsFinite(delta)||delta>.25f){t.error="position discontinuity";yield break;}
                    if(inside!=null&&inside!=site){t.error="entered wrong room";yield break;}
                    bool arrived=inbound?inside==site:inside==null;
                    if(arrived&&!crossed){
                        if(sign*before.y>.002f||sign*p.y<-.002f||Mathf.Abs(p.x)>r.doorWidth*.5f-BodyRadius+.01f){
                            t.error="membership changed away from clear opening";yield break;
                        }
                        if(!site.leaf.CanPass(site.World(p.x,p.y),BodyRadius)){
                            t.error="crossed through closed leaf";yield break;
                        }
                        crossed=true;
                    }
                    if(crossed&&!arrived){t.error="room membership reversed mid-leg";yield break;}
                    if(crossed&&inbound&&p.y>=1.5f&&r.Walkable(p.x,p.y)){t.entered=true;break;}
                    if(crossed&&!inbound&&p.y<=-1.5f&&game.Rooms19Clear(now)){t.exited=true;break;}
                    if(sign*p.y>best+.015f){best=sign*p.y;progress=stamp;idle=0;}
                    else idle++;
                    if(stamp>timeout||(stamp-progress>12&&idle>=45)){
                        t.error=!game.Rooms19Free?"input occupied":!site.aperture.Ready?"opening pending":
                            site.leaf.Locked?"door locked":!site.leaf.IsOpen?"leaf obstructs path":
                            p.y>0?"indoor path blocked":"exterior approach blocked";
                        yield break;
                    }
                }
                game.Rooms19Hold(key,false);
            }
            t.stage="complete";
        }
    }
}
#endif
