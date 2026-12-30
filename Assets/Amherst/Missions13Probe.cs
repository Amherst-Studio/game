#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using A13=Amherst.Activities;
using static Amherst.WorldData;

// -amherstTest -detail -missions13Probe plus one of:
//   -missions13All        every offered activity, then failures, retries, quitting and replay
//   -missions13Only <ids> one activity or a comma list (what they wait for is marked as done);
//                         id:step loses on purpose at that step and retries
//   -missions13Swap58     with -missions13Only nightbus, park the bus and take a street car
//   -missions13Extra      only the failures, retries, quitting and replay
//   -missions13Places     every place any offered activity can ask for: can it be reached?
//   -missions13Reach      every activity in step order: can each place on foot be walked to from the
//                         one before or from the road, and each borrowed vehicle be got to?
//   -missions13Why x,y,x,y  what stands in the way on foot from the first point to the second
//   -missions13Drive      nothing is skipped: long ways are driven, and the police are shaken off by
//                         driving. Slow. Without it the robot jumps long ways and clears the stars.
//   -missions13Shot <folder>  a picture of each of Candido's missions at its silliest step
// A small robot plays. It walks, drives, gets in and out, talks, answers and takes pictures with
// the game's own keys, from the player's real position. Only long ways are skipped with Teleport,
// and the last metres are walked or driven. Actors move at their real speed.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        int missions13ProbeFails,missions13ProbeStep,missions13ProbeAt,missions13ProbeDrives,missions13ProbeBumps;
        float missions13ProbeSince,missions13ProbeClock;
        bool missions13ProbeTrace;
        int missions13ProbePaid,missions13ProbePays;
        string missions13ProbeId="";
        bool missions13ProbeReal,missions13ProbeShook;

        partial void Missions13ProbeStart(){
            if(testing&&(Valley.Has("-missions13Probe")||Valley.Has("-hint132Probe")))StartCoroutine(Missions13ProbeTake());
        }
        // Seconds as the game plays them: it moves at most .066 s a frame, however slow the frame.
        IEnumerator Missions13Clock(){
            int money=StreetCash,stars=StreetStars;
            while(true){
                missions13ProbeClock+=Mathf.Min(Time.deltaTime,.066f);
                if(stars!=StreetStars){
                    stars=StreetStars;
                    Missions13Note($"wanted {stars} at {player} last seen {street13LastSeen} reports {heat21Told} tracked {heat21Tracked} other car {street13Other}");
                }
                if(StreetCash!=money){
                    // The money label is the mission's name, not its id.
                    int job=missions13Book.Find(missions13ProbeId);
                    if(job>=0&&street13TickText.EndsWith("  "+missions13Book.Activities[job].Texts[missions13Book.Activities[job].Title],StringComparison.Ordinal)){missions13ProbePaid+=StreetCash-money;missions13ProbePays++;}
                    money=StreetCash;
                }
                yield return null;
            }
        }
        // The stock drive check stays out of the way (ownTests in PlayCheck.cs). Never StopAllCoroutines here:
        // the game is still starting, and it would never get ready.
        IEnumerator Missions13ProbeTake(){
            while(!ready)yield return null;
            StartCoroutine(Missions13Clock());
            StartCoroutine(Missions13Probe());
        }
        void Missions13Check(bool ok,string what,string numbers=""){
            if(ok)Debug.Log("PROBE PASS "+what);
            else{missions13ProbeFails++;Debug.Log("PROBE FAIL "+what+" "+numbers);}
        }
        void Missions13Note(string what)=>Debug.Log("PROBE NOTE "+missions13ProbeId+" "+what);
        IEnumerator Missions13Frames(int count){
            for(int i=0;i<count||town.Queued>0;i++)yield return null;
        }
        IEnumerator Missions13Wait(float seconds){
            float end=missions13ProbeClock+seconds;
            while(missions13ProbeClock<end)yield return null;
        }
        IEnumerator Missions13Press(Key key){
            castTaps.Add(key);yield return null;castTaps.Remove(key);yield return null;
        }
        void Missions13Hold(Key key,bool down){
            if(down)castHeld.Add(key);else castHeld.Remove(key);
        }
        void Missions13LetGo(){
            foreach(var k in new[]{Key.W,Key.A,Key.S,Key.D,Key.Space,Key.LeftShift})castHeld.Remove(k);
        }
        static string Missions13Value(string flag){
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,flag);
            return i>=0&&i+1<args.Length?args[i+1]:null;
        }
        IEnumerator Missions13Probe(){
            yield return Missions13Frames(30);
            var e=missions13;
            // Candido's story (vega_*) comes as a whole or not at all.
            int vega=0,change=0;
            if(e!=null)foreach(var a in missions13Book.Activities){
                if(a.Id.StartsWith("vega_"))vega++;
                if(a.Id.StartsWith("change_"))change++;
            }
            Missions13Check(e!=null&&missions13Book.Activities.Length-vega-change==16&&vega==14&&change==4,"load all activities",e==null?"no engine":missions13Book.Activities.Length+" with "+vega+" of Candido's");
            if(e==null){Application.Quit(3);yield break;}
            string offered="";int count=0;
            for(int i=0;i<missions13Book.Activities.Length;i++)
                if(Missions13Offered(i)){offered+=" "+missions13Book.Activities[i].Id;count++;}
            Debug.Log("AMHERST missions13 offered:"+offered);
            Missions13Check(count==16+vega+change,"all offered",count+" of "+(16+vega+change));
            mute=true;missions13ProbeTrace=Valley.Has("-missions13Trace");
            missions13ProbeReal|=Valley.Has("-missions13Drive");
            Missions13Timers();
            // Test mode keeps the old walk; players have the new one.
            move10Known=true;move10On=true;
            string only=Missions13Value("-missions13Only");
            if(Valley.Has("-hint132Probe"))yield return Hint132Probe();
            else if(Valley.Has("-missions13Places"))yield return Missions13Places();
            else if(Valley.Has("-missions13Reach"))yield return Missions13Reach(only);
            else if(Missions13Value("-missions13Why")!=null)yield return Missions13Why(Missions13Value("-missions13Why"));
            else if(only!=null){
                foreach(var entry in only.Split(',')){
                    // "shine:parade" loses on purpose at that step, then goes on.
                    var part=entry.Split(':');var id=part[0];
                    int at=missions13Book.Find(id);
                    Missions13Check(at>=0,"known "+id);
                    if(at<0)continue;
                    if(!Missions13Offered(at)){
                        foreach(var need in missions13Book.Activities[at].Needs)
                            if(!e.Can.Contains(need))Debug.Log($"PROBE SKIP {id} needs disabled {need}");
                        continue;
                    }
                    // An earlier test may have completed this job as a prerequisite.
                    Missions13Unlock(at);e.Times[at]=0;
                    if(id=="nightbus"&&Valley.Has("-missions13Swap58"))yield return Missions13Swap58(at);
                    else yield return Missions13Play(id,part.Length>1?part[1]:null);
                }
                if(Valley.Has("-missions13Extra"))yield return Missions13Extra();
            }else if(Valley.Has("-missions13All")){
                for(int i=0;i<missions13Book.Activities.Length;i++)if(Missions13Offered(i))yield return Missions13Play(missions13Book.Activities[i].Id);
                yield return Missions13Extra();
            }else if(Valley.Has("-missions13Extra"))yield return Missions13Extra();
            else{
                yield return Missions13Play("overdue");
                Missions13Unlock(missions13Book.Find("rides"));
                yield return Missions13Play("rides","one_go");
            }
            Missions13LetGo();
            Debug.Log($"AMHERST missions13 probe done: {missions13ProbeFails} failed");
            Application.Quit(missions13ProbeFails==0?0:3);
        }
        // -amherstTest -detail -hint132Probe uses the first delivery and the normal input robot.
        IEnumerator Hint132Probe(){
            var e=missions13;
            int job=missions13Book.Find("slice");
            missions13ProbeId="slice";
            Missions13Unlock(job);e.Times[job]=0;
            yield return Missions13Open(job);
            bool started=e.State==A13.State.Running&&e.Now.Index==job&&e.StepIndex==0;
            Missions13Check(started,"hint132 took the pies on foot");
            if(!started)yield break;
            Missions13Check(walking&&e.Missing==(int)A13.Is.Drive&&Hint132Travel()==Hint132Car&&
                !Pad16.Text(Hint132Car).Contains("{"),"hint132 bound car prompt");
            Missions13Check(Missions13Listener()<0,"hint132 no dead Talk beside the giver");
            yield return Missions13Enter();
            yield return Missions13Wait(1);
            bool doors=e.State==A13.State.Running&&e.StepIndex==1&&e.Missing<0;
            Missions13Check(doors,"hint132 car prompt cleared at the wheel");
            if(!doors)yield break;
            Collect31();
            int stops=0;
            foreach(var m in marks31)if(m.kind==Kind31.Goal&&m.description==ActiveMark74().description&&
                m.description.Contains("Stay parked"))stops++;
            Missions13Check(stops==3,"hint132 map and phone agree",stops+" stops");
            var target=e.Markers[0];
            bool held=false,cleared=false;
            var trip=StartCoroutine(Missions13Act13());
            float end=missions13ProbeClock+90;
            while(e.State==A13.State.Running&&missions13ProbeClock<end){
                if(e.Count>0){cleared=Hint132Step()==null;break;}
                if(e.Holding>0&&Hint132Step()=="Stay stopped until the bar fills"&&
                   (player-new Vector2(target.X,target.Y)).sqrMagnitude<=target.Radius*target.Radius)held=true;
                yield return null;
            }
            StopCoroutine(trip);
            Missions13LetGo();
            Missions13Check(held&&cleared,"hint132 hold shown then cleared after delivery","held="+held+" count="+e.Count);
        }

        // Mark what an activity waits for as done, for a run of one.
        void Missions13Unlock(int at){
            var e=missions13;var a=missions13Book.Activities[at];
            foreach(int before in a.After)e.Times[before]=Mathf.Max(1,e.Times[before]);
            for(int i=0,n=0;i<e.Times.Length&&n<a.AfterCount;i++)if(i!=at){e.Times[i]=Mathf.Max(1,e.Times[i]);n++;}
        }
        // Failures with retry, leaving one in the middle, and a second time round.
        IEnumerator Missions13Extra(){
            var e=missions13;
            foreach(var trial in new[]{("rides","one_go"),("gameday","walk"),("shine","parade"),("shortcut","race"),("overdue","carry")}){
                int at=missions13Book.Find(trial.Item1);
                Missions13Unlock(at);e.Times[at]=0;
                yield return Missions13Play(trial.Item1,trial.Item2);
            }
            yield return Missions13Leave("couch",false);
            yield return Missions13Leave("couch",true);
            // Again, a few days later.
            missions13Day+=3;
            yield return Missions13Frames(90);
            int again=missions13Book.Find("rides");
            Missions13Check(e.Times[again]==1&&e.CanStart(again),"replay open rides",e.Times[again]+" "+e.CanStart(again));
            yield return Missions13Play("rides");
            Missions13Check(e.Times[again]==2,"replayed rides",e.Times[again].ToString());
        }

        // Each drawn place too: one run only ever sees some of them.
        IEnumerator Missions13Places(){
            var reach=new SortedDictionary<int,(float radius,bool foot,string by)>();
            void Want(int place,float radius,bool foot,string by){
                if(place<0)return;
                if(!reach.TryGetValue(place,out var had))reach[place]=(radius,foot,by);
                else reach[place]=(Mathf.Min(had.radius,radius),had.foot||foot,had.by.Contains(by)?had.by:had.by+" "+by);
            }
            for(int i=0;i<missions13Book.Activities.Length;i++){
                if(!Missions13Offered(i))continue;
                var a=missions13Book.Activities[i];
                foreach(var step in a.Steps){
                    bool foot=false;foreach(var c in step.Need)foot|=c.Is==A13.Is.Foot||c.Is==A13.Is.Talk;
                    foreach(var c in step.Need){
                        var places=c.Places??new[]{c.Place};
                        foreach(int raw in places){
                            if(raw==int.MinValue)continue;
                            var all=new List<int>();
                            if(raw>=0)all.Add(raw);
                            else foreach(var pick in a.Picks)if(-1-raw>=pick.First&&-1-raw<pick.First+pick.Count)all.AddRange(pick.From);
                            foreach(int place in all){
                                var q=missions13Book.Places[place];
                                if(c.Is==A13.Is.At||c.Is==A13.Is.Collect||c.Is==A13.Is.Search){
                                    if(c.Photo||q.Kind=="sight")Want(place,q.Room,true,a.Id);
                                    else Want(place,c.Radius,foot||q.OnFoot,a.Id);
                                }else if(c.Is==A13.Is.Photo)Want(place,q.Room,true,a.Id);
                            }
                        }
                    }
                }
                foreach(var d in a.Actors)if(d.Place>=0&&d.Is!=A13.Stuff.Vehicle)Want(d.Place,4,true,a.Id);
                if(missions13HasStart[i]){
                    var at=a.OfferPlace;foreach(var d in a.Actors)if(at<0&&d.Who==a.Giver&&d.Place>=0)at=d.Place;
                    Want(at,4,true,a.Id);
                }
            }
            for(int i=0;i<missions13Book.Places.Count;i++){
                var q=missions13Book.Places[i];
                if(Heist29Place(q.Id))Want(i,3,q.OnFoot,"change_");
            }
            foreach(var pair in reach){
                var p=missions13Book.Places[pair.Key];var want=pair.Value;
                var spot=new Vector2(p.StandX,p.StandY);
                Teleport(spot,p.Heading*Mathf.Deg2Rad);
                yield return Missions13Frames(20);
                if(!LaneNear(spot,spot+Direction(p.Heading*Mathf.Deg2Rad)*10,out var lane,out float bearing)){Missions13Check(false,"place "+p.Id,"no road near, "+want.by);continue;}
                float off=Vector2.Distance(lane,spot);
                if(off>14){var back=lane-Direction(bearing)*20;Teleport(back,bearing);}
                else Teleport(lane-Direction(bearing)*14,bearing);
                yield return Missions13Frames(20);
                if(want.foot){
                    var target=Missions13Kerb(p);
                    if(p.Kind!="road")target=spot;
                    var from=Missions13Beside(lane,bearing,3);
                    float near=Mathf.Clamp(want.radius*.8f,1.5f,3);
                    var way=off<=150?Missions13Path(from,target,near):new List<Vector2>();
                    Missions13Check(way!=null,"place "+p.Id+" on foot",$"no way from the road {from} ({off:F0} m) to within {near:F1} of {target}, shut there {Missions13Shut(target)}, {want.by}");
                    if(off>150)Debug.Log($"PROBE NOTE places {p.Id} is {off:F0} m from the nearest road, {want.by}");
                }else{
                    // A way for the car from the road to inside the ring.
                    var way=off>150?null:off<=want.radius*.8f?new List<Vector2>():Missions13Path(lane,spot,want.radius*.9f,true);
                    Missions13Check(way!=null,"place "+p.Id+" by car",$"radius {want.radius:F0}, road {off:F1} m away at {lane}, blocked at it {town.Blocked(spot,.95f)}, {want.by}");
                }
            }
        }

        // ---------------------------------------------------------------- what stands in the way
        // Why a walker at q cannot step to p, or null when nothing stops him.
        string Missions13Stops(Vector2 q,Vector2 p){
            if(town.Blocked(p,.3f))return "town "+town.Missions13Block(p,.3f);
            if(InParkedCar(p))return "own car";
            if(BridgeBarrier(p,.3f))return "bridge";
            for(int k=0;k<missions13.CastCount;k++){
                var a=missions13Actors[k];
                if(!a.here||a.kind==A13.Stuff.Person||k==missions13LoanActor)continue;
                float r=a.kind==A13.Stuff.Vehicle?1.7f:a.model=="couch"||a.model=="giant_pumpkin"?1.05f:0;
                if((p-a.at).sqrMagnitude<r*r)return "actor "+a.kind+" "+a.model;
            }
            var keep=player;player=q;bool barred=WalkBarred(p);var turned=Solid8Step(q,p);
            string by=null;
            if(barred||(turned-p).sqrMagnitude>.01f){
                int n=Solid8Around(q,1.6f);
                for(int i=0;i<n&&by==null;i++){
                    var s=solid8Close[i];
                    if(s.Distance(p,out _)<s.walk)by=FormattableString.Invariant($"{s.source} at ({s.c.x:F1},{s.c.y:F1}) {(s.circle?s.r:s.hx):F2}x{(s.circle?s.r:s.hz):F2} height {s.y1-Solid8Feet(q):F2} element {s.element}");
                }
                by??=barred?"barred (folk or errands)":"turned";
            }
            player=keep;
            return by;
        }
        static char Missions13Mark(string why)=>why.StartsWith("town house")?'H':why.StartsWith("town")?'T':why=="own car"?'C':why.StartsWith("actor")?'A':
            why.StartsWith("Building")?'B':why.StartsWith("Tree")?'t':why.StartsWith("Rail")?'R':why.StartsWith("Mesh")?'M':why.StartsWith("Car")?'c':why.StartsWith("Porch")?'P':why.StartsWith("Prop")?'p':'x';
        // Loaded as for somebody walking there.
        IEnumerator Missions13Load(Vector2 from,Vector2 to){
            var middle=(from+to)*.5f;
            if(Vector2.Distance(player,middle)>60){
                Teleport(middle,WorldData.Heading(to-from));
                yield return Missions13Frames(40);
                // The car is left on a road a little way off, not on the place itself.
                if(LaneNear(middle,middle+Vector2.up*10,out var lane,out float bearing))Teleport(lane-Direction(bearing)*30,bearing);
                yield return Missions13Frames(20);
            }
            if(!walking)yield return Missions13Out();
            Solid8Ensure(middle,Vector2.Distance(from,to)*.5f+40);
            yield return Missions13Frames(5);
        }
        // Flood the ground on foot from 'from' until 'near' of 'to'. Reports what held it, and draws it.
        void Missions13Flood(Vector2 from,Vector2 to,float near,string what,bool draw){
            const float cell=.5f;
            var seen=new Dictionary<Vector2Int,bool>();var open=new Queue<Vector2Int>();
            var tally=new Dictionary<string,int>();var marks=new Dictionary<Vector2Int,char>();
            float reach=Vector2.Distance(from,to)+30,best=float.MaxValue;
            seen[Vector2Int.zero]=true;open.Enqueue(Vector2Int.zero);
            while(open.Count>0&&seen.Count<60000){
                var i=open.Dequeue();var q=from+(Vector2)i*cell;
                best=Mathf.Min(best,Vector2.Distance(q,to));
                foreach(var d in new[]{Vector2Int.right,Vector2Int.left,Vector2Int.up,Vector2Int.down}){
                    var j=i+d;var p=from+(Vector2)j*cell;
                    if(seen.ContainsKey(j)||Vector2.Distance(p,from)>reach)continue;
                    var why=Missions13Stops(q,(p+q)*.5f)??Missions13Stops(q,p);
                    if(why==null){seen[j]=true;open.Enqueue(j);marks[j]='.';}
                    else{tally.TryGetValue(why,out int c);tally[why]=c+1;if(!marks.ContainsKey(j))marks[j]=Missions13Mark(why);}
                }
            }
            var held=new List<KeyValuePair<string,int>>(tally);held.Sort((a,b)=>b.Value.CompareTo(a.Value));
            var say=new System.Text.StringBuilder(FormattableString.Invariant($"PROBE NOTE flood {what} from ({from.x:F1},{from.y:F1}) to ({to.x:F1},{to.y:F1}): {seen.Count} squares, nearest {best:F1} of {near:F1}"));
            for(int i=0;i<held.Count&&i<14;i++)say.Append("\nPROBE NOTE flood held by "+held[i].Value+" x "+held[i].Key);
            Debug.Log(say.ToString());
            if(!draw)return;
            var low=Vector2.Min(from,to)-Vector2.one*14;var high=Vector2.Max(from,to)+Vector2.one*14;
            for(float y=low.y;y<=high.y;y+=1){
                var line=new System.Text.StringBuilder(FormattableString.Invariant($"PROBE NOTE map {y,8:F0} "));
                for(float x=low.x;x<=high.x;x+=1){
                    var at=new Vector2(x,y);var j=Vector2Int.RoundToInt((at-from)/cell);
                    line.Append(Vector2.Distance(at,from)<.7f?'S':Vector2.Distance(at,to)<.7f?'G':marks.TryGetValue(j,out char m)?m:' ');
                }
                Debug.Log(line.ToString());
            }
        }
        IEnumerator Missions13Why(string points){
            var v=Array.ConvertAll(points.Split(','),t=>float.Parse(t,System.Globalization.CultureInfo.InvariantCulture));
            Vector2 from=new Vector2(v[0],v[1]),to=new Vector2(v[2],v[3]);
            yield return Missions13Load(from,to);
            Missions13Check(Missions13Path(from,to,2,false,200000)!=null,"way on foot "+points);
            Missions13Flood(from,to,2,points,true);
            // Put there with no way out? Try the keys a player has: W in eight directions.
            for(int k=0;k<8;k++){
                if(!walking)yield return Missions13Out();
                player=lastPose=from;heading=bodyAngle=k*Mathf.PI/4;
                yield return Missions13Frames(3);
                var stood=player;
                Missions13Hold(Key.W,true);
                yield return Missions13Wait(2);
                Missions13LetGo();
                Debug.Log(FormattableString.Invariant($"PROBE NOTE keys heading {k*45} from ({stood.x:F2},{stood.y:F2}) moved {Vector2.Distance(stood,player):F2} m to ({player.x:F2},{player.y:F2}), move10 {Move10On}"));
            }
        }
        static bool Heist29Place(string id)=>id.StartsWith("over_",StringComparison.Ordinal)
            ||id.StartsWith("change_",StringComparison.Ordinal)||id=="hattie_stop"||id=="hattie_kerb";
        IEnumerator Missions13Reach(string only){
            int checkedCount=0;
            var ids=only==null?null:new HashSet<string>(only.Split(','));
            for(int i=0;i<missions13Book.Activities.Length;i++){
                var a=missions13Book.Activities[i];
                if(!Missions13Offered(i)||ids!=null&&!ids.Contains(a.Id))continue;
                var where=new int[a.Actors.Length];
                for(int k=0;k<where.Length;k++)where[k]=a.Actors[k].Place;
                Vector2? last=missions13HasStart[i]?missions13Starts[i]:(Vector2?)null;
                // What has to be walked to: where the step, the place, how near is near enough.
                var wants=new List<(string what,Vector2 to,float near)>();
                if(last!=null)wants.Add(("start",last.Value,3));
                foreach(var step in a.Steps){
                    if(step.Commands!=null)foreach(var c in step.Commands)if(c.Place>=0)where[c.Actor]=c.Place;
                    bool foot=false;foreach(var c in step.Need)foot|=c.Is==A13.Is.Foot||c.Is==A13.Is.Talk;
                    foreach(var c in step.Need){
                        if(c.Is==A13.Is.Talk||c.Is==A13.Is.Near||c.Is==A13.Is.In||c.Is==A13.Is.Aboard){
                            if(c.Actor<0||where[c.Actor]<0)continue;
                            var q=missions13Book.Places[where[c.Actor]];
                            var def=a.Actors[c.Actor];
                            var at=new Vector2(q.StandX,q.StandY);
                            if(q.Kind=="road")at=Missions13Kerb(q);
                            if(def.Is==A13.Stuff.Vehicle){if(c.Is==A13.Is.In)wants.Add((step.Id+" vehicle "+def.Id+" "+q.Id,new Vector2(q.StandX,q.StandY),4.6f));}
                            else wants.Add((step.Id+" "+def.Id+" at "+q.Id,at,c.Is==A13.Is.Talk?3.2f:Mathf.Clamp(c.Max,2,8)));
                        }else if(c.Is==A13.Is.At||c.Is==A13.Is.Collect||c.Is==A13.Is.Search||c.Is==A13.Is.Photo){
                            foreach(int raw in c.Places??new[]{c.Place}){
                                if(raw==int.MinValue)continue;
                                var all=new List<int>();
                                if(raw>=0)all.Add(raw);
                                else foreach(var pick in a.Picks)if(-1-raw>=pick.First&&-1-raw<pick.First+pick.Count)all.AddRange(pick.From);
                                foreach(int place in all){
                                    var q=missions13Book.Places[place];
                                    if(!(foot||q.OnFoot||c.Photo||c.Is==A13.Is.Photo))continue;
                                    float near=c.Photo||c.Is==A13.Is.Photo||q.Kind=="sight"?q.Room:c.Radius*.95f;
                                    wants.Add((step.Id+" "+q.Id,new Vector2(q.StandX,q.StandY),Mathf.Max(1,near)));
                                }
                            }
                        }
                    }
                }
                if(a.Id=="change_job")foreach(var q in missions13Book.Places)
                    if(Heist29Place(q.Id))wants.Add((q.Id,new Vector2(q.X,q.Y),3));
                foreach(var want in wants){
                    var to=want.to;checkedCount++;
                    // From the road, and from the place before when that is a walk away.
                    var froms=new List<(string name,Vector2 at)>();
                    if(last!=null&&Vector2.Distance(last.Value,to)<=400&&Vector2.Distance(last.Value,to)>want.near)froms.Add(("before",last.Value));
                    yield return Missions13Load(to,to);
                    if(LaneNear(to,to+Direction(heading)*10,out var lane,out float bearing))froms.Add(("road",Missions13Beside(lane,bearing,3)));
                    else Missions13Check(false,$"reach {a.Id} {want.what}","no road near");
                    foreach(var from in froms){
                        float off=Vector2.Distance(from.at,to);
                        if(off>400){Debug.Log($"PROBE NOTE reach {a.Id} {want.what} is {off:F0} m from the road");continue;}
                        yield return Missions13Load(from.at,to);
                        bool ok=off<=want.near||Missions13Path(from.at,to,want.near,false,400000)!=null;
                        Missions13Check(ok,$"reach {a.Id} {want.what} from {from.name}",FormattableString.Invariant($"({from.at.x:F1},{from.at.y:F1}) to ({to.x:F1},{to.y:F1}) within {want.near:F1}, {off:F0} m"));
                        if(!ok)Missions13Flood(from.at,to,want.near,a.Id+" "+want.what,false);
                    }
                    last=to;
                }
            }
            Debug.Log($"PROBE NOTE reach: {checkedCount} places");
        }

        // ---------------------------------------------------------------- the start, as a player makes it
        IEnumerator Missions13Open(int at){
            var e=missions13;var a=missions13Book.Activities[at];
            if(e.State!=A13.State.Idle){e.Quit();Missions13Drain();}
            // A card still up from the one before is turned down.
            if(missions13Offer>=0)yield return Missions13Press(Key.Digit2);
            for(int i=0;i<4&&(a.OfferWeather>>weather&1)==0;i++){
                for(int w=0;w<4;w++)if((a.OfferWeather>>w&1)!=0){ChangeWeather(w);break;}
                yield return Missions13Frames(20);
            }
            if(!missions13HasStart[at]){Missions13Check(false,"start point "+a.Id,"none");yield break;}
            // Use the same priority as Show Way at a shared start.
            missions13Tracked=at;missions13Declined.Remove(at);
            var spot=missions13Starts[at];
            yield return Missions13Travel(spot,true,3);
            // A walk that stalled is taken up again, as a person would.
            for(int i=0;i<2&&Vector2.Distance(player,spot)>4;i++)yield return Missions13Travel(spot,true,3);
            yield return Missions13Wait(1.5f);
            if(missions13Offer>=0&&missions13Offer!=at)yield return Missions13Press(Key.Digit2);
            if(missions13Offer!=at){
                if(missions13Near!=at)Missions13Note($"at the start point: near {(missions13Near<0?"nothing":missions13Book.Activities[missions13Near].Id)} distance {Vector2.Distance(player,spot):F1} walking {walking} open {e.Open[at]} waiting {Missions13Waiting(at)}");
                yield return Missions13Press(Key.E);
            }
            for(int i=0;i<3&&missions13Offer>=0&&missions13Offer!=at;i++){
                // Up to three begin here: "no" to each of the others, and E again.
                Missions13Note("E offered "+missions13Book.Activities[missions13Offer].Id+" first");
                yield return Missions13Press(Key.Digit2);
                yield return Missions13Frames(3);
                yield return Missions13Press(Key.E);
            }
            if(missions13Offer==at)yield return Missions13Press(Key.Digit1);
            yield return Missions13Frames(3);
        }
        // Where the robot is, now and then, for a run that stops half way.
        IEnumerator Missions13Watch(){
            while(missions13.State!=A13.State.Idle){
                yield return new WaitForSecondsRealtime(20);
                if(missions13.State==A13.State.Idle)yield break;
                Missions13Note($"at {missions13ProbeClock:F0} s: step {missions13.StepIndex} {missions13.Now.Steps[missions13.StepIndex].Id} walking {walking} player {player} speed {speed:F1} stars {StreetStars}");
                if(StreetStars>0){
                    float nearest=float.PositiveInfinity;
                    foreach(var car13 in street13Cops)if(car13!=null&&car13.on)nearest=Mathf.Min(nearest,Vector2.Distance(car13.map,player));
                    Missions13Note($"nearest patrol {nearest:F1} m seen {street13Seen} hidden {street13Hidden:F1} pull {exit94:F1} boarding {Board18Busy} other car {street13Other} wreck {Wreck31Current?.Dead==true}");
                }
            }
        }
        IEnumerator Missions13Play(string id,string sabotage=null){
            if(id=="railtrail"){
                int failures=Bike29Failures;
                yield return Bike29MissionRun();
                missions13ProbeFails+=Bike29Failures-failures;
                yield break;
            }
            var e=missions13;
            int at=missions13Book.Find(id),before=e.Times[at];
            missions13ProbeId=id;missions13ProbeDrives=missions13ProbeBumps=0;
            float began=Time.realtimeSinceStartup;int frames=Time.frameCount;
            yield return Missions13Open(at);
            bool started=e.State!=A13.State.Idle&&e.Now.Index==at;
            Missions13Check(started,"start "+id,$"near {missions13Near} offer {missions13Offer} distance {Vector2.Distance(player,missions13Starts[at]):F1} open {e.Open[at]}");
            if(!started)yield break;
            int cash=e.Cash;
            missions13ProbePaid=missions13ProbePays=0;
            missions13ProbeStep=-1;
            float opened=missions13ProbeClock;
            StartCoroutine(Missions13Watch());
            if(id=="change_job")StartCoroutine(Heist29Watch());
            float scale54=Time.timeScale,progress54=opened,held54=0,nearest54=float.PositiveInfinity;
            int step54=-1,count54=0;
            var goalWas54=Vector2.zero;
            missions13ProbeWaits=false;
            var play54=StartCoroutine(Missions13Run54(id,sabotage));
            while(!missions13Finished54){
                // A nested drive can run for ten minutes. Only new progress buys more time.
                if(e.State==A13.State.Running){
                    if(step54!=e.StepIndex||e.Count>count54){
                        step54=e.StepIndex;count54=e.Count;held54=0;nearest54=float.PositiveInfinity;progress54=missions13ProbeClock;
                    }
                    if(missions13ProbeWaits)progress54=missions13ProbeClock;
                    if(e.Holding>held54){held54=e.Holding;progress54=missions13ProbeClock;}
                    if(e.MarkerCount>0){
                        var m=e.Markers[0];
                        // Somebody to follow keeps his distance for minutes: his own way is the progress.
                        var goal54=new Vector2(m.X,m.Y);
                        if((goal54-goalWas54).sqrMagnitude>9){goalWas54=goal54;nearest54=float.PositiveInfinity;progress54=missions13ProbeClock;}
                        float d=Vector2.Distance(player,goal54);
                        if(d<nearest54-1){nearest54=d;progress54=missions13ProbeClock;}
                    }
                    if(missions13ProbeClock-progress54>=180)break;
                }
                if(Time.frameCount-frames>=400000||Time.realtimeSinceStartup-began>=1800)break;
                yield return null;
            }
            if(!missions13Finished54){
                if(play54!=null)StopCoroutine(play54);
                missions13ProbeWeave=null;castTaps.Clear();Time.timeScale=scale54;
                if(e.State==A13.State.Running)Missions13Note($"no progress for {missions13ProbeClock-progress54:F1} s");
            }
            Missions13LetGo();
            Debug.Log($"AMHERST missions13 minutes {id} {(missions13ProbeClock-opened)/60:F1} {(e.State==A13.State.Idle?"ended":"not ended")} {(missions13ProbeReal?"driven":"skipping")}");
            if(e.State!=A13.State.Idle){
                if(e.State==A13.State.Running)Missions13State(id);
                Missions13Check(false,"done "+id,"state "+e.State+" step "+e.StepIndex+" "+e.GoalText);
                e.Quit();Missions13Drain();
                yield return Missions13Frames(10);
                yield break;
            }
            float took=Time.realtimeSinceStartup-began;
            Debug.Log($"AMHERST missions13 time {id} {took:F0} s, {(Time.frameCount-frames)/took:F0} frames a second, {missions13ProbeDrives} drives, {missions13ProbeBumps} recoveries, stars {e.Stars[at]}");
            Missions13Check(missions13LastDone==at&&e.Times[at]==before+1,"done "+id);
            yield return Missions13Frames(30);
            // A trained photographer is paid more for a job with pictures in it.
            int due=Skills16.MissionPay(e.Last.Cash,missions13Book.Activities[at]);
            Missions13Check(e.Cash>cash&&e.Cash-cash==due&&missions13ProbePays==1&&missions13ProbePaid==due,"paid once "+id,$"activity {e.Cash-cash} last {e.Last.Cash} due {due} wallet {missions13ProbePaid} in {missions13ProbePays}");
            var copy=new A13.Engine(missions13Book);
            string trouble=copy.Load(e.Save());
            Missions13Check(trouble==null&&e.Stars[at]>=1&&copy.Stars[at]==e.Stars[at]&&copy.Times[at]==e.Times[at],"stars saved "+id,e.Stars[at]+" "+trouble);
        }
        bool missions13Finished54;
        IEnumerator Missions13Run54(string id,string sabotage){
            missions13Finished54=false;
            var e=missions13;
            while(e.State!=A13.State.Idle){
                if(e.State==A13.State.Stopped){
                    Missions13Check(false,"play "+id,"failed: "+e.Why+" at step "+e.StepIndex+" "+e.Now.Steps[e.StepIndex].Id);
                    break;
                }
                if(sabotage!=null&&e.Now.Steps[e.StepIndex].Id==sabotage){
                    sabotage=null;
                    yield return Missions13Spoil(id);
                    if(e.State!=A13.State.Running)break;
                    continue;
                }
                Missions13Stall(id);
                Missions13Snap(id);
                if(id=="vega_arrival"&&!missions13ProbeShook&&e.Now.Steps[e.StepIndex].Id=="parade"&&Missions13Rider()>=0){yield return Missions13Shake();continue;}
                yield return Missions13Act13();
            }
            missions13Finished54=true;
        }
        // Lose on purpose, then "1  Again".
        IEnumerator Missions13Spoil(string id){
            var e=missions13;
            Missions13LetGo();
            yield return Missions13Stop();
            string how;
            if(id=="rides"||id=="overdue"){
                how=id=="rides"?"the passenger left behind":"walked off";
                if(!walking)yield return Missions13Press(Key.F);
                player=lastPose=parked+new Vector2(id=="rides"?120:200,0);
                yield return Missions13Until(30);
            }else if(id=="shine"){
                how="too fast";
                float end=missions13ProbeClock+40;
                if(walking)yield return Missions13Enter();
                if(LaneNear(player,player+Direction(heading)*10,out var lane,out float bearing))Teleport(lane,bearing);
                while(e.State==A13.State.Running&&missions13ProbeClock<end){
                    yield return Missions13DriveTo(Missions13Ahead(700),10,30,8);
                    if(e.State==A13.State.Running&&LaneNear(player,player+Direction(heading)*10,out lane,out bearing))Teleport(lane,bearing);
                }
                Missions13LetGo();
            }else if(id=="shortcut"){
                how="the rival first";
                float scale=Time.timeScale;
                Time.timeScale=8;
                yield return Missions13Until(900);
                Time.timeScale=scale;
            }else{
                // The parking timer outlasts the watchdog. Let the game run the final second.
                how="out of time";
                e.Skip(e.TimeLeft-1);
                yield return Missions13Until(5);
            }
            if(e.State==A13.State.Running)Missions13State(id);
            Missions13Check(e.State==A13.State.Stopped&&e.Why.Length>0,"fail "+id+", "+how,e.State+" "+e.Why);
            if(e.State!=A13.State.Stopped)yield break;
            Debug.Log($"AMHERST missions13 {id} failed with: {e.Why}");
            yield return Missions13Press(Key.Digit1);
            yield return Missions13Frames(30);
            Missions13Check(e.State==A13.State.Running,"retry "+id,e.State+" "+e.Why);
            missions13ProbeStep=-1;
        }
        // Waiting on purpose, with its own limit: the watchdog must not take it for a stall.
        bool missions13ProbeWaits;
        IEnumerator Missions13Until(float seconds){
            float end=missions13ProbeClock+seconds;
            missions13ProbeWaits=true;
            while(missions13.State==A13.State.Running&&missions13ProbeClock<end)yield return null;
            missions13ProbeWaits=false;
        }
        Vector2 Missions13Ahead(float metres){
            var from=player;var dir=Direction(heading);var best=player+dir*metres;
            for(float m=metres;m>60;m-=40)if(LaneNear(from+dir*m,from+dir*(m+10),out var lane,out _))return lane;
            return best;
        }
        IEnumerator Missions13Swap58(int at){
            missions13ProbeId="nightbus";
            var e=missions13;
            yield return Missions13Open(at);
            Missions13Check(e.State==A13.State.Running,"start nightbus");
            if(e.State!=A13.State.Running)yield break;
            var box=chassis.GetComponent<BoxCollider>();
            var size=box.size;var center=box.center;
            var own=car.GetComponentsInChildren<Renderer>(true);
            const int street=2;
            void Check58(string stage,int shape,bool foot,Vector2 expected,bool returned=false){
                bool loan=shape>=0,other=shape==street;
                var want=loan?new Vector3(Valley.CarWidth[shape],.76f,Valley.CarLength[shape]):size;
                var origin=loan?new Vector3(0,.64f,0):center;
                int bodies=0,bad=0,visible=0;
                foreach(var r in own){
                    if(!r||r.transform.IsChildOf(driver))continue;
                    bodies++;
                    if(r.forceRenderingOff!=loan)bad++;
                    if(!r.forceRenderingOff&&r.enabled&&r.gameObject.activeInHierarchy)visible++;
                }
                Vector2 drawn=default;
                int buses=vehicles22==null?0:vehicles22.MissionBuses58(out drawn);
                bool ok=walking==foot&&street13Other==other&&MissionBus56==loan&&missions13Lent==loan
                    &&box.size==want&&box.center==origin&&(!loan||DrivenShape56==shape)
                    &&(!loan||Vector2.Distance(new Vector2(e.In.Actors[0].X,e.In.Actors[0].Y),expected)<1)
                    &&bodies>0&&bad==0&&(loan||visible>0)&&buses==1&&Vector2.Distance(drawn,expected)<1
                    &&(returned?e.State==A13.State.Idle:e.State==A13.State.Running&&e.In.Car==(foot||other?-1:0));
                Missions13Check(ok,"swap "+stage,$"walking {walking} loan {missions13LoanActor} street {street13Other} actor {e.In.Car} box {box.size} center {box.center} expected {want} visible {visible}/{bodies} wrong flags {bad} buses {buses} at {drawn} expected {expected}");
            }
            // The bus is the first actor in nightbus.
            Check58("own",-1,true,missions13Actors[0].at);
            for(int i=0;i<3&&!MissionBus56&&e.State==A13.State.Running;i++)yield return Missions13Board(0);
            yield return Missions13Stop();
            Check58("bus",Cars18.BoxTruck,false,player);
            if(!MissionBus56||walking)yield break;
            yield return Missions13Out();
            var bus=parked;var forward=Direction(parkedHeading);
            Check58("bus parked",Cars18.BoxTruck,true,bus);
            // Use a regular parked slot so F has to find and take it.
            var spot=bus+forward*14;
            if(LaneNear(spot,forward,out var lane,out float bearing)){
                spot=lane;forward=Direction(bearing);
            }
            var slot=Slot21(spot,Heading(forward),street,3);
            street13Left.Add(slot);Coop29List(slot);
            var door=spot+new Vector2(-forward.y,forward.x)*(slot.width*.5f+.8f);
            yield return Missions13WalkTo(door,.45f);
            yield return Missions13Press(Key.F);
            yield return Missions13Frames(5);
            Check58("street",street,false,bus);
            if(!street13Other||walking)yield break;
            var start=player;
            var goal=start+forward*112;
            if(LaneNear(goal,forward,out var target58,out _)&&Vector2.Distance(start,target58)>=106)goal=target58;
            yield return Missions13DriveTo(goal,5,9,50,continuous58:true);
            float distance=Vector2.Distance(player,start);
            Missions13Check(distance>=100,"street car drove 100 m",$"{distance:F1} m");
            Check58("street stopped",street,false,bus);
            yield return Missions13Out();
            Check58("street parked",Cars18.BoxTruck,true,bus);
            yield return Missions13WalkTo(bus,3.6f);
            yield return Missions13Press(Key.F);
            yield return Missions13Frames(5);
            Check58("back aboard",Cars18.BoxTruck,false,bus);
            yield return Missions13DriveTo(bus+Direction(heading)*16,3,5,18,continuous58:true);
            Missions13Check(Vector2.Distance(bus,player)>5,"bus drove on");
            Check58("bus moved",Cars18.BoxTruck,false,player);
            var left=player;
            e.Quit();Missions13Drain();
            for(int i=0;i<120&&missions13Lent;i++)yield return null;
            yield return null;
            Check58("returned",-1,true,left,true);
        }
        // Borrow the pickup, then walk out of it: by the pause menu, or by "2  Leave it" after losing.
        IEnumerator Missions13Leave(string id,bool afterFailing){
            var e=missions13;
            int at=missions13Book.Find(id);
            missions13ProbeId=id;Missions13Unlock(at);e.Times[at]=0;
            yield return Missions13Open(at);
            Missions13Check(e.State==A13.State.Running,"start "+id+" to leave it");
            if(e.State!=A13.State.Running)yield break;
            float began=missions13ProbeClock;missions13ProbeStep=-1;
            while(e.State==A13.State.Running&&e.Now.Steps[e.StepIndex].Id!="first"&&missions13ProbeClock-began<400){
                Missions13Stall(id);
                Missions13Snap(id);
                yield return Missions13Act13();
            }
            Missions13Check(e.State==A13.State.Running&&missions13LoanActor>=0,"borrowed "+id,e.State+" step "+e.StepIndex+" loan "+missions13LoanActor);
            var own=missions13Own;
            yield return Missions13Stop();
            if(afterFailing){
                if(!walking)yield return Missions13Press(Key.F);
                player=lastPose=parked+new Vector2(250,0);
                yield return Missions13Until(30);
                Missions13Check(e.State==A13.State.Stopped,"lost the pickup",e.State.ToString());
                yield return Missions13Press(Key.Digit2);
            }else{e.Quit();Missions13Drain();}
            yield return Missions13Frames(60);
            Missions13Check(StreetStars==0&&missions13SignWords.Length==0&&missions13Fires.Count==0,"clean police, sign and fires",$"stars {StreetStars} sign \"{missions13SignWords}\" fires {missions13Fires.Count}");
            bool actors=false;foreach(var a in missions13Actors)actors|=a.here;
            bool hidden=false;foreach(var r in car.GetComponentsInChildren<Renderer>(true))hidden|=r.forceRenderingOff;
            string how=afterFailing?"leave after failing":"quit";
            Missions13Check(e.State==A13.State.Idle&&e.MarkerCount==0&&!actors,"clean actors and markers, "+how,e.State+" "+e.MarkerCount+" "+actors);
            Missions13Check(missions13LoanActor<0&&!missions13Lent&&!hidden,"clean borrowed car, "+how,$"loan {missions13LoanActor} hidden {hidden}");
            Missions13Check(Vector2.Distance(parked,own)<1||Vector2.Distance(player,parked)<200,"own car back, "+how,$"car {parked} own {own} player {player}");
            // Those walking off go once nobody looks.
            yield return Missions13Travel(player+new Vector2(400,0),false,30);
            yield return Missions13Wait(3);
            int ours=0;foreach(var c in town.passing)if(c.paint>=12000)ours++;
            Missions13Check(missions13Leaving.Count==0&&ours==0,"clean the street, "+how,missions13Leaving.Count+" "+ours);
        }

        // ---------------------------------------------------------------- one move towards what the step needs
        IEnumerator Missions13Act13(){
            var e=missions13;
            if(e.State!=A13.State.Running){yield return null;yield break;}
            var step=e.Now.Steps[e.StepIndex];
            bool foot=false,drive=false;int into=-1,talk=-1,near=-1,fetch=-1;float nearMax=0,keepMin=0;
            A13.Condition at=null,photo=null,list=null,air=null,away=null;
            int arrive=-1;bool lose=false;
            foreach(var c in step.Need){
                switch(c.Is){
                    case A13.Is.Posts:
                        if(!walking)yield return Missions13Out();
                        else yield return Heist29Post(c.Actor,coop16Client?1:0);
                        yield break;
                    case A13.Is.Foot:foot=true;break;
                    case A13.Is.Drive:drive=true;break;
                    case A13.Is.In:into=c.Actor;break;
                    case A13.Is.At:at=c;break;
                    case A13.Is.Near:near=c.Actor;nearMax=c.Max;break;
                    case A13.Is.Talk:talk=c.Actor;foot=true;break;
                    case A13.Is.Arrived:arrive=c.Actor;break;
                    case A13.Is.Wanted:lose=true;break;
                    case A13.Is.Air:air=c;break;
                    case A13.Is.Away:away=c;break;
                    case A13.Is.Time:break;
                    case A13.Is.Speed:break;              // the robot stands still where it arrives
                    case A13.Is.Aboard:if(!missions13Actors[c.Actor].aboard)fetch=c.Actor;break;
                    case A13.Is.Photo:photo=c;foot=true;break;
                    case A13.Is.Collect:case A13.Is.Search:list=c;if(c.Photo)foot=true;break;
                    case A13.Is.Heard:case A13.Is.Answer:break;
                    default:Missions13Check(false,missions13ProbeId+" step "+step.Id,"the robot has no way to "+c.Is);break;
                }
            }
            foreach(var c in step.Fail)if(c.Is==A13.Is.Near&&!c.Not&&c.Max<10)keepMin=c.Max;
            bool follow=false;
            for(int k=0;k<e.CastCount;k++)follow|=e.Cast[k].Order==A13.Order.Follow&&e.Now.Actors[k].Is==A13.Stuff.Vehicle;

            if(step.Pour>=0){
                // The game itself turns the player to the coins: only watch.
                yield return Missions13Wait(.2f);yield break;
            }
            // The right seat first.
            if(into>=0&&Bike29Loan==into&&e.Now.Id=="railtrail"){
                // The bicycle keeps walking true. Wait for the whistle before pedaling.
                if(list==null)yield return null;
                else{
                    var end=missions13Book.Places[missions13Book.FindPlace("trail_end")];
                    yield return Blur131RideTrail(new Vector2(end.X,end.Y));
                }
                yield break;
            }
            if(into>=0&&(walking||missions13LoanActor!=into)){yield return Missions13Board(into);yield break;}
            if(foot&&!walking){yield return Missions13Out();yield break;}
            if(drive&&walking){yield return Missions13Enter();yield break;}
            if(e.Now.Id=="change_job"&&step.Id=="bay"){
                // Stop short of the machine from whichever side, slower than what knocks it over (4 m/s).
                var target=missions13Actors[near].at;
                if(Vector2.Distance(player,target)>6.5f)yield return Missions13DriveTo(target,5.8f,3.4f,35);
                yield return Missions13Stop();yield return Missions13Wait(1.1f);yield break;
            }
            if(near>=0){
                var a=missions13Actors[near];
                float max=Mathf.Min(nearMax,40),d=Vector2.Distance(player,a.at);
                if(a.here&&!a.aboard&&d>max){
                    float keep=a.kind==A13.Stuff.Vehicle?3:a.kind==A13.Stuff.Thing?2:Mathf.Max(2.2f,keepMin+5);
                    keep=Mathf.Min(keep,max*.8f);
                    if(walking)yield return Missions13Travel(a.at,true,keep);
                    else if(at==null){yield return Missions13Stop();yield return Missions13Wait(1);}
                    if(at==null)yield break;
                }
            }
            if(e.Question!=null){
                yield return Missions13Press(missions13Digits[Mathf.Max(0,e.Question.Right)]);
                yield break;
            }
            if(lose&&fetch<0){
                if(step.Wanted>0&&missions13Chased.Add(missions13ProbeId+step.Id))Missions13Check(StreetStars>0||Valley.Failed("wanted"),"police come "+missions13ProbeId+" "+step.Id,StreetStars+" stars");
            }
            if(lose&&fetch<0&&StreetStars>0){
                if(missions13ProbeReal){yield return Missions13Escape();yield break;}
                // Quick runs only give them time to be seen.
                Missions13LetGo();
                yield return Missions13Wait(3);
                Missions13Note($"cleared {StreetStars} stars by hand");
                StreetSetStars(0);
                yield break;
            }
            if(air!=null&&fetch<0){yield return Missions13Jump(air);yield break;}
            if(arrive>=0){
                var a=missions13Actors[arrive];var order=e.Cast[arrive].Order;
                if(a.arrived){}
                else if(order==A13.Order.Push){yield return Missions13Shove(arrive);yield break;}
                else if(e.Now.Actors[arrive].Is==A13.Stuff.Thing){yield return Missions13Ram(arrive);yield break;}
                else if(walking&&e.Now.Actors[arrive].Is==A13.Stuff.Person){
                    // Behind somebody walking: not on their heels, not out of sight.
                    if(Vector2.Distance(player,a.at)>20)yield return Missions13Travel(a.at,true,15);
                    else yield return Missions13Wait(.5f);
                    yield break;
                }
            }
            if(away!=null&&e.Now.Id=="change_job"){
                var gate=missions13Book.Places[missions13Book.FindPlace("over_gate")];
                var target=new Vector2(gate.X,gate.Y)+new Vector2(-1,35);
                if(away.Radius>100){
                    var crossing=missions13Book.Places[missions13Book.FindPlace("hattie_stop")];
                    target=new Vector2(crossing.X,crossing.Y);
                }
                yield return Missions13DriveTo(target,5,14,120,true);yield break;
            }
            if(away!=null){
                var p=Missions13Place(away.Place);var spot=new Vector2(p.StandX,p.StandY);
                var off=player-spot;off=off.sqrMagnitude<1?Direction(heading):off.normalized;
                if(Vector2.Distance(player,spot)<=away.Radius+2)yield return Missions13Travel(spot+off*(away.Radius+18),walking,3);
                else yield return Missions13Wait(.5f);
                yield break;
            }
            if(talk>=0){
                var a=missions13Actors[talk];
                if(Vector2.Distance(player,a.at)>3.2f)yield return Missions13Travel(a.at,true,2.6f);
                yield return Missions13Press(Key.E);
                yield return Missions13Frames(5);
                yield break;
            }
            if(fetch>=0){
                var a=missions13Actors[fetch];
                if(Vector2.Distance(walking?parked:player,a.at)>45)yield return Missions13Travel(a.at,false,12);
                else if(!walking)yield return Missions13Stop();
                yield return Missions13Wait(1);
                yield break;
            }
            if(list!=null){
                int n=list.Places.Length;

                int i=list.Ordered?Mathf.Min(e.Count,n-1):missions13ProbeAt%n;
                var p=Missions13Place(list.Places[i]);
                var spot=new Vector2(p.StandX,p.StandY);
                if(list.Photo){
                    yield return Missions13Travel(spot,true,Mathf.Max(2,p.Room*.4f));
                    yield return Missions13Picture(new Vector2(p.X,p.Y));
                }else{
                    yield return Missions13Travel(spot,walking,walking?list.Radius*.8f:list.Radius*.6f);
                    if(!walking)yield return Missions13Stop();
                    int was=e.StepIndex;
                    float end=missions13ProbeClock+list.Hold+1.5f;
                    while(missions13ProbeClock<end&&e.StepIndex==was&&e.State==A13.State.Running)yield return null;
                }
                missions13ProbeAt++;
                yield break;
            }
            if(photo!=null){
                if(photo.Actor>=0){
                    var a=missions13Actors[photo.Actor];
                    float d=Vector2.Distance(player,a.at);
                    if(d>photo.Radius*.6f)yield return Missions13Travel(a.at,true,5);
                    if(Vector2.Distance(player,a.at)<2){
                        var away54=player-a.at;
                        if(away54.sqrMagnitude<.01f)away54=-Direction(heading);
                        yield return Missions13WalkTo(a.at+away54.normalized*4,.75f);
                    }
                    yield return Missions13Picture(a.at);
                }else{
                    var p=Missions13Place(photo.Place);
                    yield return Missions13Travel(new Vector2(p.StandX,p.StandY),true,Mathf.Max(2,p.Room*.4f));
                    yield return Missions13Picture(new Vector2(p.X,p.Y));
                }
                yield break;
            }
            if(at!=null){
                var p=Missions13Place(at.Place);
                var spot=new Vector2(p.StandX,p.StandY);
                bool afoot=foot;
                if(!afoot&&walking){yield return Missions13Enter();yield break;}
                if(Vector2.Distance(player,spot)>at.Radius*.85f)yield return Missions13Travel(spot,afoot,at.Radius*.75f,follow);
                else if(!walking&&at.Stop)yield return Missions13Stop();
                else if(follow){
                    // Wait for the one behind.
                    yield return Missions13Stop();
                }
                yield return Missions13Wait(.5f);
                yield break;
            }
            yield return Missions13Wait(.5f);
        }
        A13.Place Missions13Place(int place)=>missions13Book.Places[place<0?missions13.PlaceOf(-1-place):place];
        IEnumerator Missions13Picture(Vector2 subject){
            heading=bodyAngle=WorldData.Heading(subject-player);gaze=pitch=0;
            yield return Missions13Wait(1.2f);
            yield return Missions13Press(Key.P);
            yield return Missions13Frames(8);
        }

        // ---------------------------------------------------------------- getting about
        bool Missions13MustWalk(){
            var e=missions13;
            if(e.State!=A13.State.Running)return false;
            foreach(var c in e.Now.Steps[e.StepIndex].Fail)if(c.Is==A13.Is.Foot&&c.Not)return true;
            return false;
        }
        IEnumerator Missions13Stop(){
            Missions13LetGo();
            if(walking)yield break;
            float end=missions13ProbeClock+8;
            castHeld.Add(Key.Space);
            while(!walking&&Mathf.Abs(speed)>.3f&&missions13ProbeClock<end)yield return null;
            yield return Missions13Wait(.3f);
            castHeld.Remove(Key.Space);          // or the next drive starts on the brake
        }
        IEnumerator Missions13Out(){
            yield return Missions13Stop();
            if(walking)yield break;
            yield return Missions13Press(Key.F);
            yield return Missions13Frames(3);
            castHeld.Remove(Key.Space);
            if(!walking){
                Missions13Note("no room to get out at "+player+": "+toast);
                yield return Missions13Press(Key.R);
                yield return Missions13Frames(10);
                yield return Missions13Press(Key.F);
            }
        }
        // To the door of the car now in use, and F.
        IEnumerator Missions13Enter(){
            if(!walking)yield break;
            if(!missions13ProbeReal&&Vector2.Distance(player,parked)>25){
                // The long way back is skipped.
                player=lastPose=Missions13Beside(parked,parkedHeading,3);
                yield return Missions13Frames(5);
            }
            if(Vector2.Distance(player,parked)>4)yield return Missions13WalkTo(parked,3.6f);
            if(Vector2.Distance(player,parked)>5){
                Missions13Note($"cannot reach the car at {parked} from {player}");
                player=lastPose=Missions13Beside(parked,parkedHeading,3);
                yield return Missions13Frames(3);
            }
            yield return Missions13Press(Key.F);
            yield return Missions13Frames(3);
            if(walking){Missions13Note("F did not get into the car: "+toast);yield return Missions13Wait(1);}
        }
        Vector2 Missions13Beside(Vector2 at,float facing,float far){
            foreach(float turn in new[]{-Mathf.PI*.5f,Mathf.PI*.5f,Mathf.PI,0}){
                var p=at+Direction(facing+turn)*far;
                if(Missions13Free(p))return p;
            }
            return at-Direction(facing+Mathf.PI*.5f)*far;
        }
        // Into the borrowed vehicle of the activity.
        IEnumerator Missions13Board(int k){
            var a=missions13Actors[k];
            if(Bike29Loan==k)yield break;
            if(missions13LoanActor==k){yield return Missions13Enter();yield break;}
            if(!walking){
                if(Vector2.Distance(player,a.at)>40)yield return Missions13Travel(a.at,false,14);
                yield return Missions13Out();
                yield break;
            }
            // Up to its side, as somebody getting in does.
            float reach=a.model=="bicycle"?1.1f:2.1f;
            if(Vector2.Distance(player,a.at)>2)yield return Missions13Travel(a.at,true,reach);
            if(Bike29Loan==k)yield break;
            yield return Missions13Press(Key.F);
            yield return Missions13Frames(5);
            if(missions13LoanActor!=k&&Bike29Loan!=k){
                Missions13Note($"F did not borrow actor {k}: distance {Vector2.Distance(player,a.at):F1} walking {walking} {toast}");
                yield return Missions13Wait(2);
            }
        }
        // Long ways are skipped to shortly before the place; the rest is walked or driven.
        IEnumerator Missions13Travel(Vector2 to,bool afoot,float near,bool allTheWay=false,bool thenWalk=false){
            if(afoot){
                // Where the step loses for driving, a player walks the whole way, however far.
                if(walking&&(Vector2.Distance(player,to)<=150||Missions13MustWalk())){yield return Missions13WalkTo(to,near);yield break;}
                if(!walking&&Vector2.Distance(player,to)<=14){yield return Missions13Out();yield return Missions13WalkTo(to,near);yield break;}
                if(walking){yield return Missions13Enter();if(walking)yield break;}
                // The lanes there are only known once that part of town is in: get near first.
                if(missions13ProbeReal&&Vector2.Distance(player,to)>150)yield return Missions13DriveTo(to,120,19,600,true);
                var roadside=to;
                if(!missions13ProbeReal&&Vector2.Distance(player,to)>25){
                    Teleport(to,WorldData.Heading(to-player));
                    yield return Missions13Frames(20);
                }
                // A lane there, whichever way it runs.
                for(int k=0;k<8;k++)if(LaneNear(to,Direction((missions13ProbeReal?WorldData.Heading(to-player):heading)+k*.785f),out var kerb,out _)){roadside=kerb;break;}
                yield return Missions13Travel(roadside,false,7,allTheWay,true);
                yield return Missions13Out();
                if(!missions13ProbeReal&&Vector2.Distance(player,to)>150){
                    // Off the road: the last stretch is still walked.
                    player=lastPose=Missions13Beside(to,WorldData.Heading(to-player),10);
                    Missions13Note($"set down near {to}, road {Vector2.Distance(parked,to):F0} m away");
                    yield return Missions13Frames(20);
                }
                yield return Missions13WalkTo(to,near);
                yield break;
            }
            if(walking){yield return Missions13Enter();if(walking)yield break;}
            if(missions13ProbeReal){yield return Missions13DriveTo(to,near,19,600,thenWalk);yield break;}
            if(!allTheWay&&Vector2.Distance(player,to)>25){
                // Look up the road there, then put the car on it a little way back.
                var from=player;int before54=missions13.StepIndex;
                Teleport(to,WorldData.Heading(to-from));
                yield return Missions13Frames(20);
                // Reaching the lineup can already have started the jump.
                if(missions13.StepIndex!=before54)yield break;
                // LaneNear takes a direction. An absolute point picks a lane by the town origin.
                if(LaneNear(to,to-from,out var lane,out float bearing)){
                    var back=lane-Direction(bearing)*14;
                    if(LaneNear(back,Direction(bearing),out var start,out float facing))Teleport(start,facing);
                    else Teleport(lane,bearing);
                }
                yield return Missions13Frames(10);
            }
            yield return Missions13DriveTo(to,near,allTheWay?9:11,allTheWay?600:60,thenWalk);
        }
        bool Missions13Shut(Vector2 p){
            // A walker is not a point: keep a hand's breadth from the parked car, or a way round its corner is a way the walker cannot step.
            if(town.Blocked(p,.3f)||InParkedCar(p)||BridgeBarrier(p,.3f))return true;
            if(InParkedCar(p+Vector2.right*.25f)||InParkedCar(p-Vector2.right*.25f)||InParkedCar(p+Vector2.up*.25f)||InParkedCar(p-Vector2.up*.25f))return true;
            for(int k=0;k<missions13.CastCount;k++){
                var a=missions13Actors[k];
                if(!a.here||a.kind==A13.Stuff.Person||k==missions13LoanActor||a.model=="bicycle")continue;   // one steps right up to a bicycle
                float r=a.kind==A13.Stuff.Vehicle?1.7f:a.model=="couch"||a.model=="giant_pumpkin"?1.05f:0;
                if((p-a.at).sqrMagnitude<r*r)return true;
            }
            return false;
        }
        // Room for the car: no wall, fence or trunk within half its width and a little.
        bool Missions13CarShut(Vector2 p){
            if(town.Blocked(p,1.15f)||BridgeBarrier(p,1.15f))return true;
            int n=Solid8Around(p,1.6f);
            for(int i=0;i<n;i++)if(solid8Close[i].Distance(p,out _)<1.1f)return true;
            return false;
        }
        // The way round walls and cars that a person would see: half-metre squares, the likeliest first.
        List<Vector2> Missions13Path(Vector2 from,Vector2 to,float near,bool wheels=false,int budget=30000){
            var found=new List<Vector2>[1];var search=Missions13Find(from,to,near,wheels,budget,found,false);
            while(search.MoveNext()){}
            return found[0];
        }
        // The same search, but with room for the game: a long one gives the frame back every 4 ms (at a frame rate that
        // keeps a connection alive), where a search that finds no way would otherwise stop the game for seconds.
        IEnumerator Missions13Find(Vector2 from,Vector2 to,float near,bool wheels,int budget,List<Vector2>[] result,bool slice){
            var clock=System.Diagnostics.Stopwatch.StartNew();
            float Cell=wheels?1:.5f;
            var came=new Dictionary<Vector2Int,Vector2Int>();var cost=new Dictionary<Vector2Int,float>();
            var open=new SortedSet<(float rank,int x,int y)>();
            Vector2 At(Vector2Int c)=>from+(Vector2)c*Cell;
            var start=Vector2Int.zero;came[start]=start;cost[start]=0;open.Add((0,0,0));
            Vector2Int end=start;bool found=false;int looked=0;
            while(open.Count>0&&!found&&looked++<budget){
                if(slice&&clock.ElapsedMilliseconds>=4){yield return null;clock.Restart();}
                var head=open.Min;open.Remove(head);
                var i=new Vector2Int(head.x,head.y);
                for(int dy=-1;dy<=1&&!found;dy++)for(int dx=-1;dx<=1;dx++){
                    var j=i+new Vector2Int(dx,dy);
                    float g=cost[i]+(dx!=0&&dy!=0?1.414f:1)*Cell;
                    if(cost.TryGetValue(j,out float known)&&known<=g)continue;
                    Vector2 q=At(i),p=At(j);
                    if(wheels){
                        if(Missions13CarShut(p)||Missions13CarShut((p+q)*.5f))continue;
                    }else{
                        var middle54=(p+q)*.5f;
                        if(Missions13Shut(p)||Missions13Shut(middle54))continue;
                        // The side of the chapel stairs is clear on the map but too tall to step onto.
                        if(Move10On&&walking&&(q-player).sqrMagnitude<100){
                            float y54=i==start?m10Y:Move10Base(q);
                            float half54=Move10Base(middle54,y54);
                            if(half54>y54+M10Step||Move10Base(p,half54)>half54+M10Step)continue;
                        }
                        var keep=player;player=q;bool barred=WalkBarred(p);player=keep;
                        // Porches, fences, trees: whatever would stop this very step.
                        if(barred||(Solid8Step(q,p)-p).sqrMagnitude>.01f)continue;
                    }
                    came[j]=i;cost[j]=g;
                    float left=Vector2.Distance(p,to);
                    open.Add((g+left*1.2f,j.x,j.y));
                    if(left<=Mathf.Max(near-.2f,.4f)){end=j;found=true;break;}
                }
            }
            if(!found){result[0]=null;yield break;}
            var path=new List<Vector2>();
            for(var i=end;i!=start;i=came[i])path.Add(At(i));
            path.Reverse();result[0]=path;
        }
        string Missions13Owner63(Solid8Shape s){
            if(s==m10Block)return "probe";
            if(Array.IndexOf(m10Mobile,s,0,m10MobileCount)>=0){
                if((s.c-parked).sqrMagnitude<1)return "player";
                for(int i=0;i<Valley.CarCount;i++)
                    if(Valley.Cars[i].map==s.c)return $"traffic {Valley.Cars[i].id} type {Valley.Cars[i].type}";
                return "traffic";
            }
            if(Array.IndexOf(solid8Parked,s,0,solid8ParkedCount)>=0)return "parked pool";
            return $"cell {WorldData.Cell(s.c)} element {s.element}";
        }
        string Missions13Contact63(Vector2 p,Vector2 aim){
            // Solid8Step reports a correction. Move10 also tests live cars and the height at our feet.
            Solid8Shape nearest=null;
            float gap=float.PositiveInfinity;
            bool held=false;
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                float d=s.Distance(p,out _),now=s.Distance(player,out _);
                bool blocks=d<Solid8Keep(s,now)-.0005f&&Move10Blocks(s,p,m10Y,M10Step);
                if(held&&!blocks||held==blocks&&d-s.walk>=gap)continue;
                nearest=s;gap=d-s.walk;held=blocks;
            }
            if(nearest==null)return " none";
            var shape=nearest;
            string kind=shape.source==Solid8Source.Prop?((KerbsideKit.Kind)shape.element).ToString():shape.circle?"circle":"box";
            return $" source {shape.source} kind {kind} height {shape.y1-shape.y0:F2} top above feet {Move10Height(shape,p)-m10Y:F2} owner {Missions13Owner63(shape)} center {shape.c} gap {gap:F3} blocks {held} waypoint gap {shape.Distance(aim,out _)-shape.walk:F3}";
        }
        string Missions13Why(List<Vector2> path,int next){
            if(path==null||path.Count==0)return "";
            var aim=path[Mathf.Min(next,path.Count-1)];
            var p=player+(aim-player).normalized*.1f;
            return $", next {aim} ({next}/{path.Count}) town {town.Blocked(p,.24f)} car {InParkedCar(p)} bridge {BridgeBarrier(p,.24f)} ledge {GroveLedge(p)} barred {WalkBarred(p)} people {Move10People(p)} rise {Move10Base(p,m10Y)-m10Y:F2} legal {Move10Legal(p,m10Y)} correction {(Solid8Step(player,p)-p).magnitude:F3} solid{Missions13Contact63(p,aim)} move10 {Move10On} {(Move10On?m10State.ToString():"")} in {m10InDir} vel {m10Vel} live {move10Live} page {page} W {Held(Key.W)} dt {Time.deltaTime:F3} heading {heading:F2} parked {parked} {parkedHeading:F2}";
        }
        IEnumerator Missions13WalkTo(Vector2 to,float near){
            if(!walking||Vector2.Distance(player,to)<=near)yield break;
            float began=missions13ProbeClock,since=missions13ProbeClock;int next=0,tries=0,step=missions13.StepIndex;var was=player;
            var found=new List<Vector2>[1];
            yield return Missions13Find(player,to,near,false,120000,found,true);var path=found[0];
            if(path==null){yield return Missions13Squeeze(to,near);yield return Missions13Find(player,to,near,false,30000,found,true);path=found[0];}
            if(path==null)Missions13Note($"no way on foot from {player} to within {near:F1} of {to}, step {step}, goal shut {Missions13Shut(to)}");
            while(walking&&path!=null&&next<path.Count&&Vector2.Distance(player,to)>near&&missions13ProbeClock-began<240){
                // At a low frame rate a runner passes a point without ever coming close: those count too.
                while(next<path.Count-1&&(Vector2.Distance(player,path[next])<.35f||Vector2.Distance(player,path[next+1])<Vector2.Distance(player,path[next])))next++;
                heading=WorldData.Heading(path[next]-player);
                // Running only where the way goes straight on: it cannot be turned at a sprint.
                bool straight=next+12<path.Count&&Vector2.Angle(path[next]-player,path[next+12]-path[next])<20;
                Missions13Hold(Key.W,true);Missions13Hold(Key.LeftShift,Vector2.Distance(player,to)>8&&straight);
                yield return null;
                if(missions13ProbeTrace&&Time.frameCount%20==0)Missions13Note($"at {player}{Missions13Why(path,next)}");
                if(next==path.Count-1&&Vector2.Distance(player,path[next])<.25f)break;
                if(Vector2.Distance(player,was)>.5f){was=player;since=missions13ProbeClock;}
                else if(missions13ProbeClock-since>1.5f){
                    if(++tries>4)break;
                    Missions13LetGo();
                    yield return Missions13Round67(path[next]);
                    yield return Missions13Find(player,to,near,false,120000,found,true);path=found[0];next=0;
                    if(path==null){Missions13LetGo();yield return Missions13Squeeze(to,near);yield return Missions13Find(player,to,near,false,120000,found,true);path=found[0];}
                    since=missions13ProbeClock;
                }
            }
            Missions13LetGo();
            if(Vector2.Distance(player,to)>near+1)Missions13Note($"walking stopped {Vector2.Distance(player,to):F1} m short of {to} at {player}, step {step}{Missions13Why(path,next)}");
            yield return Missions13Frames(3);
        }
        // The route knows nothing of traffic. A car that stops for the walker stays in the way: go round its corners.
        IEnumerator Missions13Round67(Vector2 aim){
            Solid8Shape car=null;float gap=.8f;
            for(int i=0;i<m10MobileCount;i++){
                float d=m10Mobile[i].Distance(player,out _);
                if(d<gap){gap=d;car=m10Mobile[i];}
            }
            if(car==null)yield break;
            Vector2 c=car.c,right=car.axis*(car.hx+.9f),along=new Vector2(-car.axis.y,car.axis.x)*(car.hz+.9f);
            var corner=new[]{c+right+along,c+right-along,c-right-along,c-right+along};
            bool Open(Vector2 from){
                for(float t=0;t<=1;t+=.1f)if(car.Distance(Vector2.Lerp(from,aim,t),out _)<.3f)return false;
                return true;
            }
            int first=0,turn=1;float best=float.PositiveInfinity;
            for(int k=0;k<4;k++)for(int way=-1;way<=1;way+=2){
                float length=Vector2.Distance(player,corner[k]);
                if(Vector2.Distance(player,corner[k])>Vector2.Distance(player,corner[(k+2)%4]))continue;
                int at=k;
                for(int n=0;n<3&&!Open(corner[at]);n++){int to=(at+way+4)%4;length+=Vector2.Distance(corner[at],corner[to]);at=to;}
                length+=Vector2.Distance(corner[at],aim);
                if(length<best){best=length;first=k;turn=way;}
            }
            for(int n=0,at=first;n<4&&walking;n++,at=(at+turn+4)%4){
                float end=missions13ProbeClock+3;
                while(walking&&Vector2.Distance(player,corner[at])>.4f&&missions13ProbeClock<end){
                    heading=WorldData.Heading(corner[at]-player);Missions13Hold(Key.W,true);yield return null;
                }
                if(Open(player))break;
            }
            Missions13LetGo();
        }
        // The walker may stand closer to a parked car than the route finder dares to (between two of
        // them, say). As a person would: steer out with the keys to the nearest spot with a way on.
        IEnumerator Missions13Squeeze(Vector2 to,float near){
            var from=player;var found=new List<Vector2>[1];
            float give=missions13ProbeClock+20;          // where there is no way at all, trying every spot takes half an hour
            for(float r=.5f;r<=3;r+=.5f)for(int k=0;k<16&&missions13ProbeClock<give;k++){
                var q=from+Direction(k*Mathf.PI/8)*r;
                if(Missions13Shut(q))continue;
                yield return Missions13Find(q,to,near,false,30000,found,true);
                if(found[0]==null)continue;
                float end=missions13ProbeClock+3;
                while(walking&&Vector2.Distance(player,q)>.2f&&missions13ProbeClock<end){
                    heading=WorldData.Heading(q-player);Missions13Hold(Key.W,true);yield return null;
                }
                Missions13LetGo();
                yield return Missions13Find(player,to,near,false,30000,found,true);
                if(found[0]!=null)yield break;
            }
        }
        string Missions13Jam(Vector2 aim,float err){
            var nose=player+Direction(heading)*2.5f;
            float car=999;foreach(var a in missions13Actors)if(a.here&&a.kind==A13.Stuff.Vehicle&&a.id!=missions13LoanActor)car=Mathf.Min(car,Vector2.Distance(a.at,player));
            return $", aim {aim} err {err:F2} speed {speed:F1} heading {heading:F2} town {town.Blocked(nose,.82f)} solidDrive {town.Blocked(player,.91f)} actorCar {car:F1} weather {weather} said \"{(Time.unscaledTime<toastUntil?toast:"")}\"";
        }
        IEnumerator Missions13Around(List<Vector2> path,Vector2 to,float near){
            var from=path.Count>1?path[path.Count-2]:player;
            float d=Vector2.Distance(from,to);
            bool clear=true;
            for(float t=1;t<d&&clear;t+=1)clear=!Missions13CarShut(Vector2.Lerp(from,to,t/d));
            if(clear||d>120)yield break;
            var found=new List<Vector2>[1];
            yield return Missions13Find(from,to,Mathf.Max(2,near*.8f),true,30000,found,true);
            var way=found[0];
            if(way==null){Missions13Note($"no way for the car from {from} to {to}");yield break;}
            path.RemoveAt(path.Count-1);
            for(int i=2;i<way.Count;i+=3)path.Add(way[i]);
            path.Add(way.Count>0?way[way.Count-1]:to);
        }
        // Along the road route, steering with A and D.
        IEnumerator Missions13DriveTo(Vector2 to,float near,float top,float limit,bool thenWalk=false,bool continuous58=false){
            if(walking)yield break;
            missions13ProbeDrives++;
            var path=Vector2.Distance(player,to)>30?RouteBetween(player,to):new List<Vector2>();
            path.Add(to);
            yield return Missions13Around(path,to,near);
            int next=0,stuck=0,step=missions13.StepIndex;var state=missions13.State;var snag=player;
            float began=missions13ProbeClock,since=missions13ProbeClock;var was=player;
            float best=Vector2.Distance(player,to);
            int riders=Missions13Riders();
            while(Missions13Riders()>=riders&&!walking&&Vector2.Distance(player,to)>near&&missions13ProbeClock-began<limit&&missions13.StepIndex==step&&missions13.State==state){
                while(next<path.Count-1&&(Vector2.Distance(player,path[next])<4+Mathf.Abs(speed)*.45f
                    ||Vector2.Dot(path[next+1]-path[next],player-path[next])>0&&Vector2.Distance(player,path[next])<25))next++;
                var aim=path[next];
                float err=Angle(heading,WorldData.Heading(aim-player)),left=Vector2.Distance(player,to);
                // With something fragile aboard, gently.
                float want=Mathf.Min(missions13.Cargo>=0&&top<20?Mathf.Min(top,8):top,2.5f+Mathf.Sqrt(3*left));
                if(Mathf.Abs(err)>.25f)want=Mathf.Min(want,7);
                if(Mathf.Abs(err)>.7f)want=Mathf.Min(want,4);
                if(next<path.Count-1){
                    float bend=Mathf.Abs(Angle(WorldData.Heading(aim-player),WorldData.Heading(path[next+1]-aim)));
                    if(bend>.5f)want=Mathf.Min(want,4+Vector2.Distance(player,aim)*.35f);
                }

                // Somebody in front: a driver creeps past, not through.
                foreach(var a in missions13Actors){
                    if(!a.here||a.aboard||a.kind!=A13.Stuff.Person)continue;
                    var ahead=a.at-player;var f=Direction(heading);float along=Vector2.Dot(ahead,f),beside=Mathf.Abs(ahead.x*f.y-ahead.y*f.x);
                    // Allow for the nose sweeping sideways during the turn into a stop.
                    if((along>0&&along<12&&beside<3)||ahead.sqrMagnitude<36)
                        want=Mathf.Min(want,2.4f);
                }
                Missions13Hold(Key.W,speed<want);
                Missions13Hold(Key.Space,speed>want+(want<=2.4f?.5f:1.5f));
                if(missions13ProbeWeave!=null){
                    if(missions13ProbeWeave.fallen>0)break;
                    if(Mathf.Abs(speed)>9)err+=Mathf.Repeat(missions13ProbeClock,1.6f)<.8f?.45f:-.45f;
                }
                Missions13Steer(err);
                yield return null;
                if(Vector2.Distance(player,was)>2){was=player;since=missions13ProbeClock;}
                bool circling=left<30&&left>best+12;
                best=Mathf.Min(best,left);
                if(missions13ProbeClock-since>3||circling){
                    // On a long drive, snags far apart are not one snag.
                    if(Vector2.Distance(player,snag)>60){stuck=0;snag=player;}
                    stuck++;missions13ProbeBumps++;
                    if(thenWalk&&left<30)break;
                    if(missions13ProbeTrace||stuck>5)Missions13Note($"drive stuck {stuck} at {player}, {left:F0} m short of {to}{Missions13Jam(aim,err)}");
                    if(stuck>5)break;
                    Missions13LetGo();
                    // A reset would count as distance driven during the swap.
                    if(!continuous58&&stuck%3==0){
                        yield return Missions13Press(Key.R);
                        yield return Missions13Frames(10);
                    }else{
                        // Back off with the wheel the other way.
                        float end=missions13ProbeClock+1.8f;
                        Missions13Hold(Key.S,true);Missions13Hold(err>0?Key.A:Key.D,true);
                        while(missions13ProbeClock<end)yield return null;
                        Missions13LetGo();
                    }
                    path=RouteBetween(player,to);path.Add(to);yield return Missions13Around(path,to,near);next=0;
                    was=player;since=missions13ProbeClock;best=Vector2.Distance(player,to);
                }
            }
            yield return Missions13Stop();
            float short13=Vector2.Distance(player,to);
            if(!continuous58&&!missions13ProbeReal&&!thenWalk&&!walking&&short13>near+4&&Missions13Riders()>=riders&&missions13.StepIndex==step&&missions13.State==state&&limit>20&&limit<600){   // never where somebody is being led there
                // Placed on the road nearest the goal instead.
                if(LaneNear(to,to+Direction(heading)*10,out var lane,out float bearing)){
                    Missions13Note($"placed on the road {Vector2.Distance(lane,to):F1} m from {to} after stopping {short13:F0} m short");
                    Teleport(lane,bearing);
                    yield return Missions13Frames(10);
                }
            }
        }

        // Toward a heading, whichever way round the steering is today.
        void Missions13Steer(float err){
            bool flip=missions13MirrorOn&&!walking;
            Missions13Hold(Key.D,flip?err<-.05f:err>.05f);
            Missions13Hold(Key.A,flip?err>.05f:err<-.05f);
        }
        bool Missions13Traffic54(Vector2 foot,Vector2 run){
            foreach(var c in traffic){
                var offset=c.lane-player;
                float along=Vector2.Dot(offset,run);
                if(along>0&&along<Vector2.Dot(foot-player,run)+Side15Host.Side15RampLen+14&&
                    Mathf.Abs(offset.x*run.y-offset.y*run.x)<1.2f+BodyWidth(c)*.5f)return true;
            }
            return false;
        }
        // From the top of the street, flat out, over the ramp.
        IEnumerator Missions13Jump(A13.Condition c){
            if(walking){yield return Missions13Enter();yield break;}
            var land=Missions13Place(c.Place);
            int from=missions13Book.FindPlace(land.Id.Replace("_land","_start"));
            if(from<0){Missions13Note("no run-up for "+land.Id);yield return Missions13Wait(1);yield break;}
            var start=missions13Book.Places[from];
            var a=new Vector2(start.StandX,start.StandY);var b=new Vector2(land.StandX,land.StandY);
            // Aim down the actual deck, including when a road marker is off center.
            int ramp54=-1;float best54=float.PositiveInfinity;
            var run=(b-a).normalized;
            for(int i=0;Side15Host.Side15RampsUp&&i<Side15Host.Side15RampAt.Length;i++){
                var center=Side15Host.Side15RampAt[i];
                float d=(center-b).sqrMagnitude;
                if(d<best54&&d<c.Radius*c.Radius&&Vector2.Dot(run,Side15Host.Side15RampWay[i])>.95f){best54=d;ramp54=i;}
            }
            if(ramp54<0){Missions13Note($"no ramp near {land.Id}");yield return Missions13Wait(1);yield break;}
            run=Side15Host.Side15RampWay[ramp54];
            var foot=Side15Host.Side15RampAt[ramp54]-run*(Side15Host.Side15RampLen*.5f);
            // Allow the same acceleration distance as the stunt test.
            a=foot-run*Mathf.Max(80,Vector2.Dot(foot-a,run));
            if(!missions13ProbeReal){Teleport(a,WorldData.Heading(run));yield return Missions13Frames(30);}
            else{
                yield return Missions13DriveTo(a-run*30,6,14,600,true);
                yield return Missions13DriveTo(a,5,7,40,true);
            }
            // A teleport repopulates the road. Let the lane clear before committing.
            float clear54=missions13ProbeClock+15;
            while(missions13ProbeClock<clear54&&Missions13Traffic54(foot,run))yield return null;
            if(Missions13Traffic54(foot,run)){Missions13Note($"ramp {ramp54} approach occupied at {player}");yield break;}
            int step=missions13.StepIndex,impacts54=crash8Impacts;
            bool shot=false;
            float end=missions13ProbeClock+14,top=0,high=0,footSpeed54=-1,base54=car.position.y,gain54=0;
            string hit54="none";
            while(true){
                float along=Vector2.Dot(player-foot,run);
                if(along>=0&&footSpeed54<0){footSpeed54=speed;base54=car.position.y;}
                if(footSpeed54>=0)gain54=Mathf.Max(gain54,car.position.y-base54);
                if(impacts54!=crash8Impacts){
                    impacts54=crash8Impacts;
                    hit54=$"{Crash16Name(crash8Last)} at {new Vector2(crash8Point.x,-crash8Point.z)} dv {crash8LastDv:F1}";
                    Missions13Note($"ramp {ramp54} hit {hit54}, {along:F1} m from foot");
                }
                if(walking||missions13ProbeClock>=end||missions13.StepIndex!=step||
                    missions13.State!=A13.State.Running||Vector2.Dot(player-b,run)>25)break;
                Missions13Hold(Key.W,true);
                Missions13Steer(Angle(heading,WorldData.Heading(foot+run*(along+16)-player)));
                top=Mathf.Max(top,speed);high=Mathf.Max(high,missions13AirTime);
                if(!shot&&missions13AirTime>.25f){shot=true;Missions13Picture13(missions13ProbeId+"_air");}
                yield return null;
            }
            Missions13LetGo();
            string atFoot54=footSpeed54<0?"not reached":$"{footSpeed54:F1} m/s";
            Missions13Note($"jump at {top:F1} m/s, {high:F2} s in the air, ramp {ramp54} foot {foot} {atFoot54}, gained {gain54:F2} m, hit {hit54}, power {Wreck31Current?.Power??1:F2}");
            yield return Missions13Stop();
            yield return Missions13Wait(1);
        }
        // Up behind a dead vehicle, and on.
        IEnumerator Missions13Shove(int k){
            if(walking){yield return Missions13Enter();yield break;}
            var a=missions13Actors[k];int step=missions13.StepIndex;
            float end=missions13ProbeClock+150,since=missions13ProbeClock;var was=a.at;bool place=true;
            while(!walking&&!a.arrived&&missions13ProbeClock<end&&missions13.StepIndex==step&&missions13.State==A13.State.Running){
                if(place||Vector2.Distance(player,a.at)>18){
                    Missions13LetGo();
                    if(!missions13ProbeReal){Teleport(a.at-Direction(a.facing)*7,a.facing);yield return Missions13Frames(10);}
                    else{
                        if(Vector2.Distance(player,a.at)<10){
                            float back=missions13ProbeClock+2.5f;
                            while(missions13ProbeClock<back){Missions13Hold(Key.S,true);yield return null;}
                            Missions13LetGo();
                        }
                        yield return Missions13DriveTo(a.at-Direction(a.facing)*9,2.5f,7,90,true);
                        end=Mathf.Max(end,missions13ProbeClock+60);
                    }
                    place=false;since=missions13ProbeClock;was=a.at;
                }
                Missions13Hold(Key.W,speed<4.5f);
                Missions13Steer(Angle(heading,WorldData.Heading(a.at-player)));
                yield return null;
                if(Vector2.Distance(a.at,was)>1){was=a.at;since=missions13ProbeClock;}
                else if(missions13ProbeClock-since>5){place=true;Missions13Note($"push stalled at {a.at}");}
            }
            Missions13LetGo();
            yield return Missions13Stop();
        }
        // Drive into something that stands at the kerb.
        IEnumerator Missions13Ram(int k){
            if(walking){yield return Missions13Enter();yield break;}
            var a=missions13Actors[k];int step=missions13.StepIndex;
            if(Vector2.Distance(player,a.at)>60){yield return Missions13Travel(a.at,false,30);yield break;}
            for(int go=0;go<4&&!a.arrived&&missions13.StepIndex==step&&!walking;go++){
                if(!LaneNear(a.at,a.at+Direction(heading)*10,out _,out float bearing))bearing=heading;
                if(go%2==1)bearing+=Mathf.PI;
                if(!missions13ProbeReal){Teleport(a.at-Direction(bearing)*(go<2?20:11),bearing);yield return Missions13Frames(20);}
                else yield return Missions13DriveTo(a.at-Direction(bearing)*(go<2?22:13),3,8,90,true);
                float end=missions13ProbeClock+6,fastest=0;var from=player;
                while(!a.arrived&&!walking&&missions13ProbeClock<end){
                    fastest=Mathf.Max(fastest,speed);
                    Missions13Hold(Key.W,speed<9);
                    Missions13Steer(Angle(heading,WorldData.Heading(a.at-player)));
                    yield return null;
                }
                Missions13LetGo();
                if(!a.arrived)Missions13Note($"ram {go} missed: from {from} to {player}, board {a.at}, fastest {fastest:F1}, heading {heading:F2}, aboard14 {aboard14}, blocked at nose {town.Blocked(player+Direction(heading)*2.5f,.8f)}");
                yield return Missions13Stop();
            }
        }
        // ---------------------------------------------------------------- police, riders, timers
        readonly HashSet<string> missions13Chased=new HashSet<string>();
        // Away down one road after another, then still and out of sight, as a player would.
        IEnumerator Missions13Escape(){
            float began=missions13ProbeClock;int go=0,most=StreetStars,step=missions13.StepIndex;
            while(StreetStars>0&&missions13.State==A13.State.Running&&missions13ProbeClock-began<420){
                if(walking){yield return Missions13Enter();yield return Missions13Wait(.5f);continue;}
                var target=player;
                for(int k=0;k<8;k++){
                    var q=player+Direction(heading+(go%3==2?2.2f:0)+k*.8f)*800;
                    if(LaneNear(q,q+Vector2.up*10,out var lane,out _)){target=lane;break;}
                }
                go++;
                yield return Missions13DriveTo(target,25,24,60,true);
                // Lie low for as long as nobody has a view of the car.
                float rest=missions13ProbeClock+45,least=missions13ProbeClock+4;
                while(StreetStars>0&&missions13ProbeClock<rest&&(missions13ProbeClock<least||!street13Seen)&&missions13.State==A13.State.Running){Missions13Hold(Key.Space,true);yield return null;}
                Missions13LetGo();
            }
            bool away=StreetStars==0&&missions13.State==A13.State.Running&&missions13.StepIndex>=step;
            Missions13Check(away,"police shaken off by driving, "+missions13ProbeId,$"{StreetStars} stars of {most} after {missions13ProbeClock-began:F0} s, state {missions13.State}");
            Missions13Note($"police: {most} stars, {missions13ProbeClock-began:F0} s, {go} roads");
            if(!away&&StreetStars>0){Missions13Note("cleared by hand, to go on");StreetSetStars(0);}
        }
        int Missions13Riders(){
            int n=0;for(int k=0;k<missions13.CastCount;k++){var a=missions13Actors[k];if(a.here&&a.aboard&&A13.Engine.Perched(a.order))n++;}
            return n;
        }
        int Missions13Rider(){
            for(int k=0;k<missions13.CastCount;k++){var a=missions13Actors[k];if(a.here&&a.aboard&&A13.Engine.Perched(a.order))return k;}
            return -1;
        }
        Missions13Actor missions13ProbeWeave;
        // Weaving at speed until whoever rides outside falls off; then they have to get back up.
        IEnumerator Missions13Shake(){
            missions13ProbeShook=true;
            if(walking){yield return Missions13Enter();yield break;}
            int k=Missions13Rider();if(k<0)yield break;
            // Flat out along the roads, swinging the wheel.
            var a=missions13Actors[k];float began=missions13ProbeClock;
            missions13ProbeWeave=a;
            for(int go=0;go<6&&a.fallen<=0&&a.aboard&&missions13ProbeClock-began<90&&!walking;go++){
                var q=player+Direction(heading+go*2.2f)*400;
                if(!LaneNear(q,q+Vector2.up*10,out var lane,out _))lane=q;
                yield return Missions13DriveTo(lane,20,22,30,true);
            }
            missions13ProbeWeave=null;
            Missions13Check(a.fallen>0,"a rider falls off in hard turns",$"wobble {a.wobble:F2} speed {speed:F1} lean {missions13Lean:F2}");
            if(a.fallen<=0)yield break;
            yield return Missions13Stop();
            yield return Missions13Wait(2);
            Missions13Picture13("rider_fallen");
            float end=missions13ProbeClock+60;
            while(!a.aboard&&missions13ProbeClock<end)yield return null;
            Missions13Check(a.aboard,"a fallen rider gets back on",$"{Vector2.Distance(a.at,player):F1} m away, fallen {a.fallen:F1}");
        }
        // Every timed leg of Candido's can be driven: its road length at 13 m/s leaves a fifth over.
        void Missions13Timers(){
            foreach(var a in missions13Book.Activities){
                if(!a.Id.StartsWith("vega_",StringComparison.Ordinal))continue;
                Vector2? last=null;float left=0,far=0;string from="";
                void Judge(){
                    if(left>0)Missions13Check(far/13<=left*.8f,$"time enough {a.Id} {from}",$"{far:F0} m of road in {left:F0} s");
                    left=0;far=0;
                }
                foreach(var s in a.Steps){
                    if(s.Timer>=0){Judge();left=s.Timer;from=s.Id;}
                    foreach(var c in s.Need){
                        if(c.Is!=A13.Is.At&&c.Is!=A13.Is.Collect)continue;
                        foreach(int raw in c.Places??new[]{c.Place}){
                            if(raw<0)continue;
                            var p=missions13Book.Places[raw];var to=new Vector2(p.StandX,p.StandY);
                            if(last!=null&&left>0){
                                var way=RouteBetween(last.Value,to);way.Add(to);var at=last.Value;
                                foreach(var q in way){far+=Vector2.Distance(at,q);at=q;}
                            }
                            last=to;
                        }
                    }
                }
                Judge();
            }
        }

        // ---------------------------------------------------------------- pictures
        static readonly Dictionary<string,(string step,float after)> missions13Silly=new Dictionary<string,(string,float)>{
            {"vega_arrival",("chase",2)},{"vega_parts",("eat",4)},{"vega_stroll",("bribe",2)},{"vega_pitch",("billboard",1)},
            {"vega_tow",("smoke",3)},{"vega_shuttle",("ramp_up",1)},{"vega_survey",("tail",10)},{"vega_parts_dash",("out",2)},
            {"vega_calendar",("lose",3)},{"vega_pie_rescue",("confront",1)},{"vega_petition",("file",4)},{"vega_breakdown",("push",5)},
            {"vega_hearing_run",("sprint",5)},{"vega_grand_opening",("boom",1)}};
        readonly HashSet<string> missions13Snapped=new HashSet<string>();
        void Missions13Snap(string id){
            if(missions13.State!=A13.State.Running||!missions13Silly.TryGetValue(id,out var want))return;
            if(missions13.Now.Steps[missions13.StepIndex].Id==want.step&&missions13Snapped.Add(id))StartCoroutine(Missions13SnapAfter(id,want.after));
        }
        IEnumerator Missions13SnapAfter(string id,float after){
            yield return Missions13Wait(after);
            Missions13Picture13(id);
        }
        void Missions13Picture13(string name){
            var folder=Missions13Value("-missions13Shot");
            if(folder==null)return;
            System.IO.Directory.CreateDirectory(folder);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,name+".png"));
        }

        // A step that takes more than 30 s says where things stand, and again every 30 s.
        readonly bool[] missions13ProbeOn=new bool[64];
        void Missions13Stall(string id){
            for(int k=0;k<missions13.CastCount&&k<64;k++){
                var a=missions13Actors[k];if(!a.here||a.kind!=A13.Stuff.Person||a.aboard==missions13ProbeOn[k])continue;
                missions13ProbeOn[k]=a.aboard;
                Missions13Note($"{a.name} {(a.aboard?"on":"off")} at {missions13ProbeClock:F1} s, step {missions13.StepIndex}, order {a.order}, fallen {a.fallen:F1}, speed {speed:F1}, walking {walking}, {Vector2.Distance(player,a.at):F1} m, state {missions13.State}");
            }
            if(missions13.StepIndex!=missions13ProbeStep){missions13ProbeStep=missions13.StepIndex;missions13ProbeSince=missions13ProbeClock;missions13ProbeAt=0;return;}
            if(missions13ProbeClock-missions13ProbeSince<30)return;
            missions13ProbeSince=missions13ProbeClock;
            Missions13State(id);
        }
        void Missions13State(string id){
            var e=missions13;var step=e.Now.Steps[e.StepIndex];
            var say=new System.Text.StringBuilder($"AMHERST missions13 state {id} fps {1/Mathf.Max(.001f,Time.smoothDeltaTime):F0} step {e.StepIndex} {step.Id} walking {walking} player {player} car {parked} speed {speed:F1} vehicle {e.In.Vehicle} loan {missions13LoanActor} missing {e.Missing} count {e.Count} holding {e.Holding:F2} question {e.Question!=null}");
            foreach(var c in step.Need){
                say.Append($" | {c.Is}");
                if(c.Is==A13.Is.At){
                    var p=Missions13Place(c.Place);
                    say.Append($" {p.Id} distance {Vector2.Distance(player,new Vector2(p.StandX,p.StandY)):F1} of {c.Radius:F1}");
                }else if(c.Actor>=0){
                    var a=missions13Actors[c.Actor];
                    say.Append($" actor {c.Actor} distance {Vector2.Distance(player,a.at):F1} max {c.Max:F1} at {a.at} here {a.here} aboard {a.aboard} arrived {a.arrived} down {a.down} order {a.order} blocked {!Missions13Free(a.at)} resident {town.Tile(a.at)!=null}");
                }
            }
            Debug.Log(say.ToString());
        }
    }

    public sealed partial class Neighborhood
    {
        // Which part of Blocked says no (for the probe).
        internal string Missions13Block(Vector2 p,float margin){
            if(Campus10.Blocked(Data,p,margin))return "campus steps";
            if(YardBarrier(p,margin))return "yard rail";
            if(TransitBlocked(p,margin))return "transit";
            if(Winsor.Barrier(p,margin))return "winsor";
            if(RiverBlocked(p,margin))return "river";
            if(NorthBlocked(p,margin))return "north";
            if(FieldBlocked(p,margin))return "field";
            if(ShoreObstacle(p,margin))return "shore";
            if(Tile(p)==null)return "no tile";
            foreach(var b in active.Values)foreach(var house in b.tile.houses)if(house.Contains(p,margin))
                return FormattableString.Invariant($"house at ({house.center.x:F1},{house.center.y:F1}) half ({house.half.x:F2},{house.half.y:F2}) corners {house.poly?.Length??0}");
            return "other (water, post or footbridge)";
        }
    }
}
#endif
