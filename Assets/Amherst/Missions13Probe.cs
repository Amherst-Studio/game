using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using A13=Amherst.Activities;

// -amherstTest -detail -missions13Probe: loads the activities, plays one on foot and one with
// driving to the end, then fails one and retries it. The player is moved with Teleport; every
// action is the game's scripted key. With -missions13All every offered activity is played to the end.
// Walking actors are hurried to keep the run short.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        int missions13ProbeFails,missions13ProbeStep;
        float missions13ProbeEnd,missions13ProbeSince;

        void Missions13ProbeStart(){
            if(testing&&Valley.Has("-missions13Probe"))StartCoroutine(Missions13ProbeTake());
        }
        // The stock drive check starts in the same frame as the hooks: stop it, then run.
        IEnumerator Missions13ProbeTake(){
            yield return null;
            StopAllCoroutines();
            StartCoroutine(Missions13Probe());
        }
        void Missions13Check(bool ok,string what,string numbers=""){
            if(ok)Debug.Log("PROBE PASS "+what);
            else{missions13ProbeFails++;Debug.Log("PROBE FAIL "+what+" "+numbers);}
        }
        IEnumerator Missions13Frames(int count){
            for(int i=0;i<count||town.Queued>0;i++)yield return null;
        }
        IEnumerator Missions13Press(Key key){
            castTaps.Add(key);yield return null;castTaps.Remove(key);yield return null;
        }
        IEnumerator Missions13Probe(){
            yield return Missions13Frames(30);
            var e=missions13;
            Missions13Check(e!=null&&missions13Book.Activities.Length==16,"load 16 activities",e==null?"no engine":missions13Book.Activities.Length.ToString());
            if(e==null){Application.Quit(3);yield break;}
            string offered="",hidden="";int count=0;
            for(int i=0;i<missions13Book.Activities.Length;i++){
                if(Missions13Offered(i)){offered+=" "+missions13Book.Activities[i].Id;count++;}
                else hidden+=" "+missions13Book.Activities[i].Id;
            }
            Debug.Log("AMHERST missions13 offered:"+offered);
            Debug.Log("AMHERST missions13 hidden:"+hidden);
            Missions13Check(count==14,"14 offered",count.ToString());
            missions13Haste=5;mute=true;
            // Whatever goes wrong, the run is over well within 240 s of game time.
            missions13ProbeEnd=Time.time+300;
            if(Valley.Has("-missions13All")){
                missions13ProbeEnd=Time.time+4000;
                for(int i=0;i<missions13Book.Activities.Length;i++)if(Missions13Offered(i))yield return Missions13Play(missions13Book.Activities[i].Id);
                Debug.Log($"AMHERST missions13 probe done: {missions13ProbeFails} failed");
                Application.Quit(missions13ProbeFails==0?0:3);yield break;
            }
            // On foot only, then one with the car.
            yield return Missions13Play("professor");
            yield return Missions13Play("overdue");
            yield return Missions13FailAndRetry("rides");
            Debug.Log($"AMHERST missions13 probe done: {missions13ProbeFails} failed");
            Application.Quit(missions13ProbeFails==0?0:3);
        }
        IEnumerator Missions13Play(string id){
            var e=missions13;
            int at=missions13Book.Find(id),cash=e.Cash;
            if(e.State!=A13.State.Idle){e.Quit();Missions13Drain();}
            bool started=Missions13Begin(at);
            Missions13Check(started,"start "+id);
            if(!started)yield break;
            float began=Time.time;missions13ProbeStep=-1;
            while(e.State!=A13.State.Idle&&Time.time-began<280&&Time.time<missions13ProbeEnd){
                if(e.State==A13.State.Stopped){Missions13Check(false,"play "+id,"failed: "+e.Why+" at step "+e.StepIndex);break;}
                Missions13Stall(id);
                yield return Missions13Act13();
            }
            if(e.State==A13.State.Running)Missions13State(id);
            if(e.State!=A13.State.Idle){
                Missions13Check(false,"done "+id,"state "+e.State+" step "+e.StepIndex+" "+e.GoalText);
                e.Quit();Missions13Drain();
                yield return Missions13Frames(10);
                yield break;
            }
            Missions13Check(missions13LastDone==at&&e.Times[at]==1,"done "+id);
            Missions13Check(e.Cash>cash,"cash "+id,cash+" to "+e.Cash);
            Missions13Check(e.Stars[at]>=1,"stars "+id,e.Stars[at].ToString());
            yield return Missions13Frames(10);
        }
        // One move towards whatever the current step still needs.
        IEnumerator Missions13Act13(){
            var e=missions13;
            if(e.State!=A13.State.Running){yield return null;yield break;}
            if(e.Question!=null){
                int right=Mathf.Max(0,e.Question.Right);
                yield return Missions13Press(missions13Digits[right]);
                yield break;
            }
            var step=e.Now.Steps[e.StepIndex];
            // -1 is the first drawn place. Only At supplies a place to resolve.
            bool foot=walking,talk=false;int actor=-1,who=-1,place=int.MinValue;float max=float.MaxValue,min=0;
            foreach(var c in step.Need){
                switch(c.Is){
                    case A13.Is.Foot:foot=true;break;
                    case A13.Is.Drive:foot=false;break;
                    case A13.Is.At:place=c.Place;break;
                    case A13.Is.Near:actor=c.Actor;max=c.Max;break;
                    case A13.Is.Talk:who=c.Actor;talk=true;foot=true;break;
                    case A13.Is.Aboard:foot=false;if(!missions13Actors[c.Actor].aboard){actor=c.Actor;max=30;}break;
                }
            }
            // A place drawn at the start is held as a negative number.
            if(place<0&&place!=int.MinValue)place=e.PlaceOf(-1-place);
            foreach(var c in step.Fail)if(c.Is==A13.Is.Near&&c.Max<10)min=c.Max;
            if(talk){actor=who;max=3;}
            if(foot&&!walking){yield return Missions13Press(Key.F);if(!walking)Missions13StepOut();}
            if(!foot&&walking){parked=player;parkedHeading=heading;yield return Missions13Press(Key.F);}
            if(place>=0){
                var p=missions13Book.Places[place];
                var spot=new Vector2(p.StandX,p.StandY);
                if(Vector2.Distance(player,spot)>2.5f)yield return Missions13Go(spot,p.Heading*Mathf.Deg2Rad,foot);
            }else if(actor>=0&&missions13Actors[actor].here&&!missions13Actors[actor].aboard){
                var a=missions13Actors[actor];
                float far=Vector2.Distance(player,a.at),keep=Mathf.Max(2.5f,min+1);
                if(max>10)keep=12;
                keep=Mathf.Min(keep,max*.8f);
                if(far>Mathf.Min(max,foot?20:30)||talk&&far>3.5f)
                    yield return Missions13Go(Missions13Stand(a,keep),a.facing,foot);
                if(talk&&Vector2.Distance(player,a.at)<=4)yield return Missions13Press(Key.E);
            }
            for(int i=0;i<10;i++)yield return null;
        }
        // A clear spot that far from the actor, behind them if there is room.
        Vector2 Missions13Stand(Missions13Actor a,float keep){
            for(int i=0;i<8;i++){
                var p=a.at-WorldData.Direction(a.facing+(i+1)/2*((i&1)==1?.8f:-.8f))*keep;
                if(Missions13Free(p)&&!InParkedCar(p))return p;
            }
            return a.at-WorldData.Direction(a.facing)*keep;
        }
        // A step that takes more than 20 s says where things stand, and again every 20 s.
        void Missions13Stall(string id){
            if(missions13.StepIndex!=missions13ProbeStep){missions13ProbeStep=missions13.StepIndex;missions13ProbeSince=Time.time;return;}
            if(Time.time-missions13ProbeSince<20)return;
            missions13ProbeSince=Time.time;
            Missions13State(id);
        }
        void Missions13State(string id){
            var e=missions13;var step=e.Now.Steps[e.StepIndex];
            var say=new System.Text.StringBuilder($"AMHERST missions13 state {id} step {e.StepIndex} {step.Id} walking {walking} player {player} car {parked} speed {speed:F1} vehicle {e.In.Vehicle} missing {e.Missing} holding {e.Holding:F2} question {e.Question!=null}");
            foreach(var c in step.Need){
                say.Append($" | {c.Is}");
                if(c.Is==A13.Is.At){
                    var p=missions13Book.Places[c.Place<0?e.PlaceOf(-1-c.Place):c.Place];
                    say.Append($" {p.Id} distance {Vector2.Distance(player,new Vector2(p.StandX,p.StandY)):F1} of {c.Radius:F1}");
                }else if(c.Is==A13.Is.Near||c.Is==A13.Is.Talk||c.Is==A13.Is.Aboard||c.Is==A13.Is.Arrived||c.Is==A13.Is.In){
                    var a=missions13Actors[c.Actor];
                    say.Append($" actor {c.Actor} distance {Vector2.Distance(player,a.at):F1} max {c.Max:F1} at {a.at} here {a.here} aboard {a.aboard} arrived {a.arrived} down {a.down} order {a.order} blocked {!Missions13Free(a.at)} resident {town.Tile(a.at)!=null}");
                }
            }
            Debug.Log(say.ToString());
        }
        IEnumerator Missions13Go(Vector2 to,float bearing,bool foot){
            if((player-to).sqrMagnitude<40*40){
                // A short hop needs no streaming.
                if(foot){player=lastPose=to;}
                else{Teleport(to,bearing);}
            }else{
                Teleport(to,bearing);
                // The car is left well behind: standing inside it, the walker is pushed out again.
                if(foot){Missions13StepOut();player=lastPose=to;parked=to-WorldData.Direction(bearing)*9;}
            }
            yield return Missions13Frames(3);
        }
        IEnumerator Missions13FailAndRetry(string id){
            var e=missions13;
            int at=missions13Book.Find(id);
            bool started=Missions13Begin(at);
            Missions13Check(started,"start "+id,"open "+e.CanStart(at));
            if(!started)yield break;
            float began=Time.time;missions13ProbeStep=-1;
            // Play until the first passenger is aboard and the ride is under way.
            while(e.State==A13.State.Running&&e.Now.Steps[e.StepIndex].Id!="one_go"&&Time.time-began<50&&Time.time<missions13ProbeEnd){
                Missions13Stall(id);
                yield return Missions13Act13();
            }
            Missions13Check(e.State==A13.State.Running&&e.Now.Steps[e.StepIndex].Id=="one_go","reach one_go",e.State+" step "+e.StepIndex);
            if(e.State!=A13.State.Running||e.Now.Steps[e.StepIndex].Id!="one_go"){
                e.Quit();Missions13Drain();
                yield break;
            }
            yield return Missions13Frames(10);
            // Drive off without the passenger.
            yield return Missions13Press(Key.F);
            if(!walking)Missions13StepOut();
            player=lastPose=parked+new Vector2(120,0);
            began=Time.time;
            while(e.State==A13.State.Running&&Time.time-began<20)yield return null;
            if(e.State==A13.State.Running)Missions13State(id);
            Missions13Check(e.State==A13.State.Stopped,"fail "+id,e.State.ToString());
            yield return Missions13Press(Key.Digit1);
            yield return Missions13Frames(20);
            Missions13Check(e.State==A13.State.Running,"retry "+id,e.State+" "+e.Why);
            e.Quit();Missions13Drain();
            yield return Missions13Frames(5);
        }
    }
}
