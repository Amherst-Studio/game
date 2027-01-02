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
            System.IO.Directory.CreateDirectory(Folder);
            yield return Seconds(3);
            foreach(string name in names){
                int contacts=People20Rig.HingeSamples;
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
                        game.Rooms19Cast(Actions.Legacy(Cmd.Interact),false);
                    }
                }
                if(trace.entered)entries++;
                if(trace.exited)exits++;
                bool pass=trace.error==null&&trace.entered&&trace.exited;
                if(pass)success++;
                var p=i>=0?book.rooms[i].Local(game.Rooms19Player):default;
                var site=i>=0?live[i]:null;
                var leaf=site?.leaf;
                Debug.Log($"Doorway {name} hinge IK samples={People20Rig.HingeSamples-contacts} floor={site?.floorY}");
                if(!pass&&!Valley.Headless)yield return Shot(name+"-failed");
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
        IEnumerator DoorwayVisit(int i,DoorTrace t,bool settleView=false)
        {
            var r=book.rooms[i];
            float angle=r.heading*Mathf.Deg2Rad;
            Valley.RequestHour(12,true);
            // Walmart's side entrance faces along the facade. The usual
            // staging point on the right would park the test car inside.
            float parkingX=r.name=="walmart"?-9:9;
            if(Rooms19Room.InRing(r.outline,parkingX,-3)||
               Rooms19Room.ToRing(r.outline,parkingX,-3)<2.5f){
                t.error="test parking overlaps the room";yield break;
            }
            game.Teleport(r.Map(parkingX,-3),angle);
            yield return null;
            // Town Hall has a center handrail on the steps. Take the right
            // flight to the center of the right leaf on both legs.
            float lane=r.name=="townhall"?r.doorWidth*.25f:0;
            game.Rooms19AtDoor(r.Map(lane,0),r.heading);
            t.stage="load";
            double timeout=Time.realtimeSinceStartupAsDouble+180;
            bool dismiss=false;
            int settled=0;
            while(settled<4){
                yield return null;
                if(dismiss){game.Rooms19Cast(Key.Digit2,false);dismiss=false;}
                if(failed||live[i]?.failed==true){t.error="room load failed";yield break;}
                if(Time.realtimeSinceStartupAsDouble>timeout){t.error="stream, aperture or input readiness timeout";yield break;}
                // Dismiss an incoming call. Only the cart test ever uses Interact.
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
                float sign=inbound?1:-1;
                // The lighting tour just released a still camera or finished a side trip.
                // Face the first walk target before pressing a key. Sample the entire walk.
                if(settleView){
                    t.stage="face entrance";
                    prev=game.Rooms19Player;
                    game.Rooms19Heading=WorldData.Heading((r.Map(lane,r.Local(prev).y+sign*.85f)-prev)*sign);
                    yield return new WaitForSeconds(.5f);
                    prev=game.Rooms19Player;
                }
                t.stage=inbound?"enter":"exit";
                // Keep looking into the shop and back out with S. This also tests
                // pushing a hinge with one's back and a slider sensing both sides.
                Key key=inbound?Key.W:Key.S;
                float best=sign*r.Local(prev).y;
                double progress=Time.realtimeSinceStartupAsDouble;
                timeout=progress+90;
                int idle=0;
                bool crossed=false,stopped511=false;
                if(inbound)game.CrouchAtDoor511();
                game.Rooms19Hold(key,true);
                while(true){
                    var before=r.Local(prev);
                    var aim=r.Map(lane,before.y+sign*.85f);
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
                    if(inbound&&!stopped511&&game.AtThreshold511){
                        game.Rooms19Hold(key,false);
                        yield return null;
                        if(!game.Upright511){t.error="stayed crouched on threshold";yield break;}
                        game.Rooms19Hold(key,true);
                        stopped511=true;
                    }
                    if(arrived&&!crossed){
                        if(inbound&&(!stopped511||!game.Upright511)){t.error="crouched room entry";yield break;}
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
                            p.y< -1.2f?"exterior approach blocked":
                            site.leaf.Locked?"door locked":!site.leaf.IsOpen?"leaf obstructs path":
                            p.y>0?"indoor path blocked":"exterior approach blocked";
                        yield break;
                    }
                }
                game.Rooms19Hold(key,false);
                if(inbound&&!Valley.Headless){
                    yield return Shot(r.name+"-inside");
                    prev=game.Rooms19Player;
                }
                if(inbound&&r.name=="walmart"){
                    t.stage="vestibule";
                    var back=r.Local(prev);
                    foreach(var target in new[]{new Vector2(0,4),new Vector2(6,4),new Vector2(0,4),back}){
                        timeout=Time.realtimeSinceStartupAsDouble+45;
                        game.Rooms19Hold(Key.W,true);
                        while(Vector2.Distance(r.Local(prev),target)>.09f){
                            game.Rooms19Heading=WorldData.Heading(r.Map(target.x,target.y)-prev);
                            yield return null;
                            float step=Vector2.Distance(prev,game.Rooms19Player);
                            prev=game.Rooms19Player;
                            t.steps++;
                            t.maxStep=Mathf.Max(t.maxStep,step);
                            t.deepest=Mathf.Max(t.deepest,r.Local(prev).y);
                            if(!float.IsFinite(step)||step>.25f||!game.Rooms19Walking||inside!=site||Fading||
                                Time.realtimeSinceStartupAsDouble>timeout){
                                t.error=$"vestibule walk failed at {r.Local(prev)} toward {target}";yield break;
                            }
                        }
                        game.Rooms19Hold(Key.W,false);
                        if(target.x>5&&!Valley.Headless)yield return Shot("walmart-sales");
                        prev=game.Rooms19Player;
                    }
                    Debug.Log("PROBE PASS walmart vestibule to sales floor and back");
                }
                if(inbound&&r.name=="homedepot"){
                    var visit=CartTrip(site,t);
                    while(visit.MoveNext())yield return visit.Current;
                    if(t.error!=null){
                        Debug.Log($"PROBE FAIL cart phase={t.stage} reason={t.error} prompt={Prompt}");
                        yield break;
                    }
                    prev=game.Rooms19Player;
                }
            }
            t.stage="complete";
        }

        // Use the normal player controls throughout. Never set the cart's pose or ownership.
        IEnumerator CartTrip(Rooms19Live site,DoorTrace t)
        {
            t.stage="cart bay";
            if(!cart||cart.Busy||!cart.TryGetComponent<Rigidbody>(out var body)||body.isKinematic){
                t.error="missing, occupied or nonphysical cart";yield break;
            }
            var r=site.room;
            Vector2 Basket()=>r.Local(new Vector2(body.position.x,-body.position.z));
            Vector2 Feet()=>r.Local(game.Rooms19Player);
            var initial=Basket();
            var grip=initial-Vector2.up*.98f;
            var start=Feet();
            var tap=Actions.Legacy(Cmd.Interact);
            IEnumerator WalkTo(Vector2 target,bool pushing=false){
                double stop=Time.realtimeSinceStartupAsDouble+30;
                game.Rooms19Hold(Key.W,true);
                while(Vector2.Distance(target,Feet())>.09f){
                    if(pushing&&(Mathf.Abs(Feet().x-target.x)>.15f||Feet().y>target.y+.09f)){
                        t.error=$"cart left the push line, target={target} feet={Feet()} basket={Basket()}";yield break;
                    }
                    if(Time.realtimeSinceStartupAsDouble>stop){
                        t.error=$"blocked en route to {target}, feet={Feet()} basket={Basket()}";yield break;
                    }
                    var before=game.Rooms19Player;
                    game.Rooms19Heading=pushing?r.heading*Mathf.Deg2Rad:WorldData.Heading(r.Map(target.x,target.y)-before);
                    yield return null;
                    float step=Vector2.Distance(before,game.Rooms19Player);
                    t.steps++;
                    t.maxStep=Mathf.Max(t.maxStep,step);
                    t.deepest=Mathf.Max(t.deepest,Feet().y);
                    if(!float.IsFinite(step)||step>.25f||!game.Rooms19Walking||inside!=site||Fading||!cart||cart.Busy!=pushing){
                        t.error="movement discontinuity, lost room or unexpected cart ownership";yield break;
                    }
                }
                game.Rooms19Hold(Key.W,false);
                yield return null;
            }
            IEnumerator Toggle(bool take){
                var press=Press(tap);
                while(press.MoveNext())yield return press.Current;
                if(!cart||cart.Busy!=take||ShopCart.Pushing!=take)
                    t.error=$"Interact failed, expected held={take} feet={Feet()} basket={Basket()}";
            }
            var stepper=WalkTo(grip);
            while(stepper.MoveNext())yield return stepper.Current;
            if(t.error!=null)yield break;
            t.stage="cart pickup";
            game.Rooms19Heading=r.heading*Mathf.Deg2Rad;
            stepper=Toggle(true);
            while(stepper.MoveNext())yield return stepper.Current;
            if(t.error!=null)yield break;
            t.stage="cart push";
            stepper=WalkTo(Feet()+Vector2.up*2.2f,true);
            while(stepper.MoveNext())yield return stepper.Current;
            if(t.error!=null)yield break;
            t.stage="cart stop";
            double timeout=Time.realtimeSinceStartupAsDouble+15;
            float settle=Time.fixedTime+.4f;
            while(Time.fixedTime<settle||body.linearVelocity.magnitude>.1f){
                if(Time.realtimeSinceStartupAsDouble>timeout){t.error="cart did not stop";yield break;}
                yield return null;
            }
            var parked=Basket();
            float pushed=parked.y-initial.y;
            if(!cart.Busy||!float.IsFinite(pushed)||pushed<1.9f||pushed>2.5f||
               Vector2.Distance(parked-Vector2.up*.98f,Feet())>.2f){
                t.error=$"cart failed to follow, travel={pushed:F2} feet={Feet()} basket={parked}";yield break;
            }
            t.stage="cart release";
            if(!Valley.Headless)yield return Shot("homedepot-handle");
            stepper=Toggle(false);
            while(stepper.MoveNext())yield return stepper.Current;
            if(t.error!=null)yield break;
            stepper=WalkTo(parked-Vector2.up*1.85f);
            while(stepper.MoveNext())yield return stepper.Current;
            if(t.error!=null)yield break;
            float drift=Vector2.Distance(parked,Basket());
            if(drift>.12f){t.error=$"released cart moved {drift:F2} m";yield break;}
            t.stage="cart retrieve";
            stepper=WalkTo(Basket()-Vector2.up*.98f);
            while(stepper.MoveNext())yield return stepper.Current;
            if(t.error!=null)yield break;
            foreach(bool take in new[]{true,false}){
                stepper=Toggle(take);
                while(stepper.MoveNext())yield return stepper.Current;
                if(t.error!=null)yield break;
            }
            t.stage="cart return to entrance";
            stepper=WalkTo(start);
            while(stepper.MoveNext())yield return stepper.Current;
            if(t.error!=null)yield break;
            Debug.Log($"PROBE PASS cart pickup push_m={pushed:F2} stopped release drift_m={drift:F3} retrieved released returned");
        }
    }
}
#endif
