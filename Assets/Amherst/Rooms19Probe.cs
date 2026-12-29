#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// -rooms19Probe   walks into every room as a player would and checks what must hold; pictures go to AMHERST_OUTPUT.
// -rooms19Only <name,name>   only those rooms.   -rooms19Pictures   only the pictures.   -rooms19NoPictures.
// -rooms19Break   entering is broken on purpose: the checks of going in must fail.
// The walk is the one players use (Move10); it is switched on for this probe in Move10.cs.
// -coop16Probe -rooms19Coop (host and guest): the police and joining while one of the two is indoors.
// With -norooms19 it checks instead that the switch leaves the game as it was.
namespace Amherst
{
    sealed partial class Rooms19Host
    {
        static string Word(string flag){
            var line=Environment.GetCommandLineArgs();int at=Array.IndexOf(line,flag);
            return at>=0&&at+1<line.Length?line[at+1]:null;
        }
        int probeFails;
        void Check(bool pass,string what,string numbers=""){
            if(!pass)probeFails++;
            Debug.Log("PROBE "+(pass?"PASS ":"FAIL ")+what+(numbers.Length>0?" "+numbers:""));
        }
        string Folder=>Environment.GetEnvironmentVariable("AMHERST_OUTPUT")??Path.Combine(Application.temporaryCachePath,"Rooms19");
        IEnumerator Shot(string name){
            yield return new WaitForEndOfFrame();
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Folder,name+".png"),image.EncodeToPNG());
            Destroy(image);
        }
        IEnumerator Seconds(float s){
            float end=Time.realtimeSinceStartup+s;
            while(Time.realtimeSinceStartup<end)yield return null;
        }
        // A real key press: down for one frame of the game.
        IEnumerator Press(Key key){
            game.Rooms19Cast(key,true);
            yield return null;
            game.Rooms19Cast(key,false);
            yield return null;
        }
        Vector2 Out(int i,int door,float far){
            float a=doorHeadings[i][door]*Mathf.Deg2Rad;
            return doors[i][door]-new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*far;
        }
        // Stand on foot before a door and wait for the room.
        IEnumerator Arrive(int i,int door){
            game.Teleport(Out(i,door,3),doorHeadings[i][door]*Mathf.Deg2Rad);
            yield return null;
            game.Rooms19AtDoor(doors[i][door],doorHeadings[i][door]);
            float end=Time.realtimeSinceStartup+20;
            while(Time.realtimeSinceStartup<end&&(live[i]==null||!live[i].ready&&!live[i].failed||live[i].seats.Count>0))yield return null;
        }
        IEnumerator StepIn(int i,int door){
            Enter(i,door);
            float end=Time.realtimeSinceStartup+20;
            while(Time.realtimeSinceStartup<end&&(inside==null||Fading))yield return null;
        }
        // A call may come at any time and takes E: answered "later", as a player would.
        internal Vector2 DinerDoor=>doors[Index("diner")][0];
        internal IEnumerator CoopEnter(){
            int i=Index("diner");
            yield return Arrive(i,0);
            yield return StepIn(i,0);
        }
        internal IEnumerator CoopLeave(){Leave();yield return Settle();}
        IEnumerator Calls(){
            if(!game.Rooms19Offer)yield break;
            Debug.Log("AMHERST rooms19 a call, put off");
            yield return Press(Key.Digit2);
            yield return Seconds(.4f);
        }
        IEnumerator Settle(){
            float end=Time.realtimeSinceStartup+10;
            while(Time.realtimeSinceStartup<end&&Fading)yield return null;
            yield return null;
        }

        IEnumerator Pictures(int i){
            var r=book.rooms[i];
            foreach(var hour in new[]{13f,22f}){
                string when=hour<18?"day":"night";
                Valley.RequestHour(r.Open(hour)?hour:hour<18?r.hours[0].open+.5f:Mathf.Max(19.2f,r.hours[0].close-.3f),true);
                yield return Arrive(i,0);
                // The street door, from the street.
                float a=doorHeadings[i][0]*Mathf.Deg2Rad;
                var into=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                var door=game.StandingPoint(doors[i][0],0);
                game.HoldCamera(door-into*8+Vector3.up*2.8f,door+Vector3.up*1.7f,62);
                yield return Seconds(2f);
                yield return Press(Key.Digit2);                     // a phone call may be up: later
                yield return Seconds(.4f);
                yield return Shot(r.name+"-"+when+"-0street");
                game.ReleaseCamera();
                yield return Seconds(.3f);
                yield return StepIn(i,0);
                if(inside==null){Check(false,"pictures enter "+r.name);yield break;}
                yield return Seconds(2.5f);
                var room=inside;
                var see=room.root.InverseTransformPoint(game.Rooms19Lens.transform.position);var me=r.Local(game.Rooms19Player);
                Debug.Log($"AMHERST rooms19 view {r.name} player {me.x:F2},{me.y:F2} camera {see.x:F2},{see.z:F2},{see.y:F2} heading {r.spawnYaw} floor {room.floorY:F2}");
                Debug.Log("AMHERST rooms19 cut "+r.name+" "+Cut?.Report());
                if(Valley.Has("-rooms19Block")){
                    // What stands where the room is: every other thing drawn whose bounds reach into it.
                    var about=new Bounds(room.World(r.spawnX,r.spawnY,1.2f),new Vector3(4,1.5f,4));
                    foreach(var mr in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
                        if(mr.transform.IsChildOf(room.root)||!mr.enabled||!mr.bounds.Intersects(about))continue;
                        var mf=mr.GetComponent<MeshFilter>();
                        string path=mr.name;for(var t=mr.transform.parent;t;t=t.parent)path=t.name+"/"+path;
                        Debug.Log($"AMHERST rooms19 block {r.name} {path} top {mr.bounds.max.y:F0} floor {room.floorY:F0} raw {(mf&&mf.sharedMesh?((mf.sharedMesh.indexBufferTarget&GraphicsBuffer.Target.Raw)!=0).ToString():"-")}");
                    }
                }
                yield return Shot(r.name+"-"+when+"-1door");
                // From the two far corners back and from deep inside out: what stands where, and the street through the glass.
                float x0=1e9f,x1=-1e9f,y1=-1e9f;
                for(int k=0;k<r.outline.Length;k+=2){x0=Mathf.Min(x0,r.outline[k]);x1=Mathf.Max(x1,r.outline[k]);y1=Mathf.Max(y1,r.outline[k+1]);}
                float up=r.height-.45f;
                var views=new List<(Vector3,Vector3,string,float)>{
                    (new Vector3(x0+.35f,.7f,up),new Vector3(x1*.6f,y1*.75f,.7f),"2left",80),
                    (new Vector3(x1-.35f,Mathf.Min(y1-.35f,6),up),new Vector3(x0*.5f,.8f,.8f),"3back",80),
                    (new Vector3(.3f,Mathf.Min(3.2f,y1-.5f),1.5f),new Vector3(0,0,1.35f),"4window",72)};
                if(r.lift)views[2]=(new Vector3(0,2.4f,1.55f),new Vector3(-1,-6,.6f),"4window",70);
                foreach(var (eye,aim,word,fov) in views){
                    // A room need not be a rectangle: bring the camera in toward the spawn until it is in the room's air.
                    var at=eye;
                    for(int k=1;k<=20&&!r.Airy(at.x,at.y,at.z);k++)at=Vector3.Lerp(eye,new Vector3(r.spawnX,r.spawnY,eye.z),k/20f);
                    game.HoldCamera(room.World(at.x,at.y,at.z),room.World(aim.x,aim.y,aim.z),fov);
                    yield return Seconds(.6f);
                    yield return Shot(r.name+"-"+when+"-"+word);
                }
                game.ReleaseCamera();
                if(hour==13&&Valley.Has("-rooms19Pictures"))yield return Counter125Probe(room);
                var walls=Cut?.Written();int folded=Cut?.Triangles??0;
                Leave();
                yield return Settle();
                yield return Seconds(.8f);
                yield return Shot(r.name+"-"+when+"-5out");
                walls?.Run();
                Check(walls!=null&&walls.parts>0&&walls.wrong==0,$"outer walls put back {r.name} folded {folded} parts {walls?.parts} wrong {walls?.wrong}");
            }
        }

        long counter125Bytes;

        // Exercise the same selection with two occupied peer slots, including an exact tie.
        void Counter125Friends(Rooms19Room room,Rooms19Guest clerk){
            var g=new Rooms19Guest{Counter125At=clerk.Counter125At,Counter125Forward=clerk.Counter125Forward,
                Counter125Desk=clerk.Counter125Desk};
            var at=new Vector2(1,4.4f);
            var visitors=new[]{at+Vector2.up*.9f,at};
            Counter125Choose(room,g,0,visitors);
            bool nearest=g.Counter125Target==1;
            g.clock=1;
            Counter125Choose(room,g,0,visitors);
            bool held=g.Counter125Target==1;
            g.clock=3;
            Counter125Choose(room,g,0,visitors);
            bool next=g.Counter125Target==0;
            g.clock=6;
            Counter125Choose(room,g,0,visitors);
            bool quiet=g.Counter125Target<0;
            g.Counter125Reset();
            visitors[0]=visitors[1];
            Counter125Choose(room,g,0,visitors);
            Check(nearest&&held&&next&&quiet&&g.Counter125Target==0,"counter125 two visitors, cooldown and tie",
                $"nearest {nearest} held {held} next {next} quiet {quiet} tie {g.Counter125Target}");
        }

        IEnumerator Counter125Probe(Rooms19Live live){
            var r=live.room;
            Rooms19Guest clerk=null,lead=null,reply=null;
            int employees=0;
            foreach(var g in live.guests){
                if(g.Counter125Desk!=null){employees++;clerk=g;}
                if(g.Counter125Lead==g)lead=g;
                else if(g.Counter125Lead!=null)reply=g;
            }
            bool slice=r.name=="antonios",barber=r.name=="barber";
            Check(employees<=1&&(!slice&&!barber||employees==1)&&(r.name!="tower"||employees==0),
                "counter125 staff "+r.name,$"{employees} of {live.guests.Count}");
            if(!slice&&!barber||clerk==null)yield break;
            bool photos=!Valley.Has("-rooms19NoPictures");
            string name=r.name+"-counter125-";
            var spawn=r.Map(r.spawnX,r.spawnY);
            if(slice)Counter125Friends(r,clerk);
            var from=barber?new Vector2(1.27f,4.36f):new Vector2(2.82f,5.07f);
            var behind=barber?new Vector2(1.4f,3.75f):new Vector2(2.82f,4.25f);
            standing=live.guests;
            game.Counter125Stand(r,from,behind);
            var path=Way(r,from,behind,.1f);
            if(path!=null)yield return WalkPath(live,path);
            yield return Seconds(.4f);
            float miss=(r.Local(game.Rooms19Player)-behind).magnitude;
            Check(miss<.25f&&clerk.Counter125Seen==0&&clerk.Counter125Head<.2f,
                "counter125 walk behind "+r.name,$"miss {miss:F2} m");
            if(photos){
                game.HoldCamera(barber?live.World(.26f,2.45f,1.7f):live.World(.66f,3.5f,1.72f),
                    clerk.floor+Vector3.up*1.34f,64);
                yield return null;
                yield return Shot(name+"behind");
                game.ReleaseCamera();
            }

            for(int side=0;side<(slice?2:1);side++){
                var at=barber?new Vector2(1.55f,2.7f):new Vector2(1,side==0?3.5f:5.15f);
                var eye=barber?live.World(.38f,1.63f,1.75f):live.World(.55f,side==0?4.92f:3.45f,1.76f);
                if(photos)game.HoldCamera(eye,clerk.floor+Vector3.up*1.43f,54);
                game.Counter125Stand(r,at,clerk.Counter125At);
                float start=clerk.clock;
                yield return null;
                if(photos)yield return Shot(name+side+"-before");
                float latency=-1,peak=0,shoulder=0;
                bool shot=false;
                while(inside==live&&clerk.clock-start<2.8f){
                    if(clerk.Counter125Head>3&&latency<0)latency=clerk.clock-start;
                    peak=Mathf.Max(peak,clerk.Counter125Head);
                    shoulder=Mathf.Max(shoulder,clerk.Counter125Shoulder);
                    if(!shot&&photos&&clerk.clock-start>.68f){
                        shot=true;
                        yield return Shot(name+side+"-after");
                    }
                    yield return null;
                }
                if(photos)game.ReleaseCamera();
                Check(r.Walkable(at.x,at.y)&&latency>=0&&latency<=1&&peak>15&&shoulder>2&&
                    clerk.Counter125Head<.2f&&clerk.Counter125Shoulder<.2f,"counter125 greeting "+r.name+" "+side,
                    $"first {latency:F3}s head {peak:F1} shoulder {shoulder:F1} rest {clerk.Counter125Head:F2}");
                if(slice&&side==0){
                    game.Rooms19Put(spawn);
                    yield return Seconds(.4f);
                }
            }
            if(slice){
                Check(lead!=null&&reply!=null,"counter125 facing seats");
                if(lead!=null&&reply!=null){
                    if(photos)game.HoldCamera(live.World(1.61f,7.75f,1.36f),live.World(-.04f,7.8f,.89f),69);
                    var a=game.Counter125Feet(lead);var b=game.Counter125Feet(reply);
                    float start=lead.clock,drift=0;
                    int turns=0;
                    bool together=false,repeat=false;
                    long bytes=counter125Bytes;
                    while(inside==live&&lead.clock-start<20){
                        var p=game.Counter125Feet(lead);var q=game.Counter125Feet(reply);
                        drift=Mathf.Max(drift,Mathf.Max(Vector3.Distance(a.left,p.left),Vector3.Distance(a.right,p.right)));
                        drift=Mathf.Max(drift,Mathf.Max(Vector3.Distance(b.left,q.left),Vector3.Distance(b.right,q.right)));
                        repeat|=clerk.Counter125Head>.2f;
                        together|=lead.Counter125Head>1&&reply.Counter125Head>1;
                        int turn=lead.Counter125Head>10?1:reply.Counter125Head>10?2:0;
                        if(turn!=0&&(turns&turn)==0){
                            turns|=turn;
                            if(photos)yield return Shot(name+"seat-"+turn);
                        }
                        yield return null;
                    }
                    bytes=counter125Bytes-bytes;
                    if(photos)game.ReleaseCamera();
                    Check(lead.clock-start>=20&&turns==3&&!together&&!repeat&&drift<.02f,"counter125 idle",
                        $"turns {turns} overlap {together} repeated {repeat} feet {drift*100:F2} cm");
                    Check(bytes==0,"counter125 warm room poses",$"{bytes} bytes");
                }
            }
            game.Rooms19Put(spawn);
            yield return Seconds(.4f);
            Check(clerk.Counter125Seen==0&&clerk.Counter125Target<0,"counter125 left counter "+r.name);
        }

        // ---------------------------------------------------------------- walking
        const float Cell=.06f;
        static List<Rooms19Guest> standing;
        static bool Someone(float x,float y,Vector2 from){
            if(standing!=null)foreach(var g in standing)
                {
                    var at=new Vector2(g.spot.x,g.spot.y);
                    float near=(at-new Vector2(x,y)).sqrMagnitude;
                    if(!g.spot.sit&&near<.31f*.31f&&near<(at-from).sqrMagnitude)return true;
                }
            return false;
        }
        // The way over the walk outline from one point to near another, as points to steer to.
        static List<Vector2> Way(Rooms19Room r,Vector2 from,Vector2 to,float near){
            var start=new Vector2Int(Mathf.RoundToInt(from.x/Cell),Mathf.RoundToInt(from.y/Cell));
            var came=new Dictionary<Vector2Int,Vector2Int>{[start]=start};
            var open=new Queue<Vector2Int>();open.Enqueue(start);
            Vector2Int best=start;float bestFar=(from-to).magnitude;
            while(open.Count>0&&came.Count<250000){
                var at=open.Dequeue();
                float far=((Vector2)at*Cell-to).magnitude;
                if(far<bestFar){bestFar=far;best=at;}
                if(far<.08f)break;
                for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++){
                    var next=at+new Vector2Int(dx,dy);
                    if(came.ContainsKey(next)||!r.Walkable(next.x*Cell,next.y*Cell)||Someone(next.x*Cell,next.y*Cell,from))continue;
                    came[next]=at;open.Enqueue(next);
                }
            }
            if(bestFar>near)return null;
            var path=new List<Vector2>();
            for(var at=best;at!=start;at=came[at])path.Add((Vector2)at*Cell);
            path.Reverse();
            return path;
        }
        int outside,inBox,frames;
        // The camera and the feet must be where a person could be.
        void Watch(Rooms19Live room){
            if(inside!=room)return;
            var r=room.room;
            var p=r.Local(game.Rooms19Player);
            frames++;
            if(!r.Walkable(p.x,p.y))outside++;
            var e=room.root.InverseTransformPoint(game.Rooms19Eye);    // (x, up, y)
            bool bad=!Rooms19Room.InRing(r.outline,e.x,e.z)||e.y<0||e.y>r.height;
            foreach(var b in r.boxes)if(e.y>b.z0+.01f&&e.y<b.z1-.01f&&Rooms19Room.InBox(b,e.x,e.z,0)){
                // In first person the eye is where the person is; boxes it may overlap are those the walk map allows.
                if(!game.Rooms19FirstPerson)bad=true;
                break;
            }
            if(bad)inBox++;
        }
        IEnumerator WalkPath(Rooms19Live room,List<Vector2> path){
            var r=room.room;
            int k=0;
            float end=Time.realtimeSinceStartup+path.Count*Cell/1.1f+6;
            while(k<path.Count&&Time.realtimeSinceStartup<end&&inside==room){
                var p=r.Local(game.Rooms19Player);
                // Far enough ahead that the step of one frame does not circle the point.
                while(k<path.Count-1&&(path[k]-p).magnitude<.22f)k++;
                var want=path[k]-p;
                if(k==path.Count-1&&want.magnitude<.14f)break;
                var map=r.Map(path[k].x,path[k].y)-game.Rooms19Player;
                game.Rooms19Heading=WorldData.Heading(map);
                game.Rooms19Hold(Key.W,true);
                yield return null;
                Watch(room);
            }
            game.Rooms19Hold(Key.W,false);
            yield return null;
        }

        // From the street to a door with the keys, on foot. The car is left well to one side.
        IEnumerator ToDoor(int i,int d){
            float turn=doorHeadings[i][d]*Mathf.Deg2Rad;
            game.Teleport(Out(i,d,3)+new Vector2(Mathf.Cos(turn),Mathf.Sin(turn))*9,turn);
            yield return null;
            game.Rooms19AtDoor(doors[i][d],doorHeadings[i][d]);
            float wait=Time.realtimeSinceStartup+20;
            while(Time.realtimeSinceStartup<wait&&(live[i]==null||!live[i].ready||live[i].seats.Count>0))yield return null;
            if(live[i]==null||!live[i].ready)yield break;
            // Beside its street, at the real widths: off the carriageway, and a street within reach. A road's width is half of it.
            bool near=game.RoadNear(doors[i][d],out var road);
            // The tower stands in the middle of the campus: its doors open on the quad, about 100 m from any street.
            Check(near&&road.distance>road.width+.3f&&road.distance<road.width+(book.rooms[i].lift?120:40),"door beside its street "+book.rooms[i].name+" "+d,
                near?$"{road.distance-road.width:F1} m off the kerb of '{road.name}', half width {road.width:F1}":"no street near");
            // A way up of some length: the check is nothing if the walk begins at the door.
            var start=game.Rooms19Player;
            foreach(float far in new[]{5.5f,4.5f,3.5f,2.5f}){
                if(!game.Rooms19Clear(Out(i,d,far)))continue;
                start=Out(i,d,far);game.Rooms19Put(start);
                break;
            }
            yield return Seconds(.3f);
            float began=(start-doors[i][d]).magnitude;
            float end=Time.realtimeSinceStartup+12;
            while(Time.realtimeSinceStartup<end&&(AtDoor(game.Rooms19Player,out int door,out _)!=i||door!=d||(game.Rooms19Player-doors[i][d]).magnitude>1.2f)){
                game.Rooms19Heading=WorldData.Heading(doors[i][d]-game.Rooms19Player);
                game.Rooms19Hold(Key.W,true);
                yield return null;
            }
            game.Rooms19Hold(Key.W,false);
            yield return Seconds(.4f);
            yield return Calls();                                  // a phone call takes the prompt's place
            float left=(game.Rooms19Player-doors[i][d]).magnitude;
            var r=book.rooms[i];
            Check(game.Rooms19RealWalk&&began>2&&AtDoor(game.Rooms19Player,out int at,out _)==i&&at==d&&Prompt.Contains(r.title),"walk to door "+r.name+" "+d,
                $"move10 {game.Rooms19RealWalk} from {began:F1} m to {left:F2} m prompt '{Prompt}' apron {ApronLength(i,d):F1}");
        }
        // Out: near the door, facing away from it, free to walk off.
        IEnumerator Outside(int i,int d){
            var r=book.rooms[i];
            float a=doorHeadings[i][d]*Mathf.Deg2Rad;
            var away=-new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
            float far=(game.Rooms19Player-doors[i][d]).magnitude;
            float turned=Mathf.Abs(Mathf.DeltaAngle(game.Rooms19Heading*Mathf.Rad2Deg,WorldData.Heading(away)*Mathf.Rad2Deg));
            yield return Seconds(.5f);
            float eye=Vector3.Distance(game.Rooms19Eye,game.Rooms19Feet+Vector3.up*1.6f);
            Check(game.Rooms19Walking&&game.Rooms19Clear(game.Rooms19Player)&&game.Rooms19Lens.nearClipPlane>.1f&&far<=(r.name==Store30.Room?4.7f:3.05f)&&turned<5,      // the store's front is built out
                "stands outside on free ground "+r.name+" "+d,$"{far:F2} m from the door, turned {turned:F0} deg, camera {eye:F1} m from the head");
            yield return Shot(r.name+"-out"+d);
            var from=game.Rooms19Player;
            game.Rooms19Heading=WorldData.Heading(away);
            game.Rooms19Hold(Key.W,true);
            yield return Seconds(1.5f);
            game.Rooms19Hold(Key.W,false);
            yield return Seconds(.3f);
            Check((game.Rooms19Player-from).magnitude>.5f,"walks off "+r.name+" "+d,$"{(game.Rooms19Player-from).magnitude:F2} m");
        }
        // A second door (the tower's): there, in and out again.
        IEnumerator OtherDoor(int i,int d){
            var r=book.rooms[i];
            yield return ToDoor(i,d);
            yield return Press(Key.E);
            yield return Settle();
            Check(inside==live[i]&&inside!=null,"go in "+r.name+" "+d);
            if(inside==null)yield break;
            yield return Press(Key.E);
            yield return Settle();
            Check(inside==null,"go out "+r.name+" "+d,"prompt '"+Prompt+"'");
            if(inside!=null){Leave();yield return Settle();}
            yield return Outside(i,d);
        }

        IEnumerator WalkRoom(int i){
            var r=book.rooms[i];
            Valley.RequestHour(r.Open(13)?13:r.hours[0].open+.5f,true);
            yield return ToDoor(i,0);
            Check(live[i]!=null&&live[i].ready,"loaded "+r.name);
            if(live[i]==null||!live[i].ready)yield break;
            Valley.RequestWeather(2,true);
            yield return Seconds(2);                               // the rain must be falling before it can be seen to stop
            int fell=game.Rooms19RainFrame;
            Check(Time.frameCount-fell<5&&game.Rooms19Rain>.5f,"rain falls outside "+r.name,$"rain {game.Rooms19Rain:F2}");
            yield return Calls();
            yield return Press(Key.E);
            yield return Settle();
            Check(inside==live[i],"go in "+r.name);
            if(inside!=live[i]){yield return StepIn(i,0);if(inside!=live[i])yield break;}
            var room=inside;
            var spawn=new Vector2(r.spawnX,r.spawnY);
            standing=room.guests;
            Check(Cut!=null&&Cut.Triangles>0&&Cut.Worst<2,"walls folded frame "+r.name,$"{Cut?.Worst:F2} ms ({Cut?.WorstStep}), {Cut?.Triangles} triangles");
            Check(r.Walkable(spawn.x,spawn.y),"spawn on walk "+r.name);
            yield return Seconds(1);
            Check(!Loud()&&Time.frameCount-game.Rooms19RainFrame>20&&game.Rooms19Rain>.5f,"dulled and dry "+r.name,
                $"ambience {MixBus.AmbienceVolume:F2}, rain {game.Rooms19Rain:F2} last drawn {Time.frameCount-game.Rooms19RainFrame} frames ago");
            Valley.RequestWeather(0,true);
            yield return Counter125Probe(room);
            outside=inBox=frames=0;
            int reached=0,asked=0,prompted=0;
            string missed="";
            for(int k=0;k<r.actions.Length;k++){
                var a=r.actions[k];
                var to=new Vector2(a.x,a.y);
                var path=Way(r,r.Local(game.Rooms19Player),to,.45f);
                asked++;
                if(path==null){missed+=" no-way:"+a.label;continue;}
                yield return WalkPath(room,path);
                float far=(r.Local(game.Rooms19Player)-to).magnitude;
                if(far<.6f)reached++;else missed+=$" {a.label}:{far:F2}m";
                yield return Calls();
                yield return null;
                if(a.verb=="talk"){
                    bool body=Somebody(a);
                    Check(body==string.Equals(Prompt,a.label,StringComparison.OrdinalIgnoreCase),"talk only to somebody "+r.name,$"somebody {body} prompt '{Prompt}' {game.Rooms19State()}");
                    if(!body){asked--;reached--;continue;}
                }
                if(Prompt.Length>0&&Prompt!="Go out")prompted++;
            }
            Check(reached==asked,"actions reached "+r.name,$"{reached}/{asked}{missed}");
            Check(prompted>=asked-1,"actions prompted "+r.name,$"{prompted}/{asked}");
            int seats=0,near=0;missed="";
            for(int k=0;k<r.spots.Length;k++){
                var s=r.spots[k];
                if(s.staff||s.sit&&s.z>.6f)continue;          // behind the counter, or a perch
                var to=new Vector2(s.x,s.y);
                var path=Way(r,r.Local(game.Rooms19Player),to,s.sit?1.25f:.55f);
                seats++;
                if(path!=null){near++;if(k%5==0)yield return WalkPath(room,path);}
                else missed+=$" spot{k}({s.x:F1},{s.y:F1})";
            }
            Check(near==seats,"spots reachable "+r.name,$"{near}/{seats}{missed}");
            // Straight at walls and counters from where one stands: nothing gives way.
            for(int k=0;k<8;k++){
                game.Rooms19Heading=k*Mathf.PI/4;
                game.Rooms19Hold(Key.W,true);
                float until=Time.realtimeSinceStartup+1.6f;
                while(Time.realtimeSinceStartup<until){yield return null;Watch(room);}
                game.Rooms19Hold(Key.W,false);
            }
            // And looking all round in both views.
            for(int view=0;view<2;view++){
                for(int k=0;k<24;k++){game.Rooms19Heading=k*Mathf.PI/12;yield return null;yield return null;Watch(room);}
                yield return Press(Key.C);
            }
            Check(outside==0,"stayed on the outline "+r.name,$"{outside} of {frames} frames");
            Check(inBox==0,"camera clear "+r.name,$"{inBox} of {frames} frames");
            Check(room.guests.Count>0&&room.guests.Count<=8,"people "+r.name,room.guests.Count.ToString());
            // One action: the counter's window where there is one, else the card.
            int use=0;
            for(int k=0;k<r.actions.Length;k++)if(Counter57(r,r.actions[k])){use=k;break;}
            if(!Counter57(r,r.actions[use]))for(int k=0;k<r.actions.Length;k++)if(r.actions[k].verb=="read"||r.actions[k].verb=="look"){use=k;break;}
            var way=Way(r,r.Local(game.Rooms19Player),new Vector2(r.actions[use].x,r.actions[use].y),.45f);
            if(way!=null)yield return WalkPath(room,way);
            yield return null;
            int shop=ShopOf(r,r.actions[use]);
            // E held at the counter does not also turn the view.
            yield return Press(Key.Digit2);                     // a phone call may be up: later
            yield return Seconds(.4f);
            float off=(r.Local(game.Rooms19Player)-new Vector2(r.actions[use].x,r.actions[use].y)).magnitude;
            var me=r.Local(game.Rooms19Player);
            string round="";
            foreach(var g in room.guests)if(!g.spot.sit&&(new Vector2(g.spot.x,g.spot.y)-me).magnitude<1.2f)round+=$" guest {g.spot.x:F2},{g.spot.y:F2}";
            string said=$"{(way==null?"no way":"walked")}, {off:F2} m from it, at {me.x:F2},{me.y:F2} walkable {r.Walkable(me.x,me.y)}{round} target {r.actions[use].x:F2},{r.actions[use].y:F2} prompt '{Prompt}'";
            float before=game.Rooms19Heading;
            game.Rooms19Hold(Key.E,true);
            yield return Press(Key.E);
            yield return Seconds(.6f);
            game.Rooms19Hold(Key.E,false);
            float turned=Mathf.Abs(Mathf.DeltaAngle(before*Mathf.Rad2Deg,game.Rooms19Heading*Mathf.Rad2Deg));
            Check(turned<1,"E does not turn the view "+r.name,$"{turned:F1} deg");
            if(shop>=0){
                string sold=Shops15Places.All[shop].kind==Shops15Places.Food?" sells "+Shops15Places.FoodName[Shops15Places.Shops15FoodSlot(shop,0)]+" ...":"";
                Check(Shops15Host.Pad16MenuUp&&Shops15Host.Rooms19Shown==r.title,"shop window "+r.name,$"'{Shops15Host.Rooms19Shown}' (the street's {Shops15Places.All[shop].name}){sold}: {said}");
                yield return Shot(r.name+"-action");
                Shops15Host.Rooms19Close();
                yield return Seconds(.3f);
                Check(!Shops15Host.Pad16MenuUp&&inside==room,"window shut, still inside "+r.name);
            }else if(r.actions[use].service=="guns"){
                Check(Shops15Host.Pad16MenuUp&&Shops15Host.Rooms19Shown==r.title,"gun counter screen "+r.name,said);
                yield return Shot(r.name+"-action");
                Shops15Host.Rooms19Close();
                yield return Seconds(.3f);
                Check(!Shops15Host.Pad16MenuUp&&inside==room,"window shut, still inside "+r.name);
            }else{
                Check(Card.Length>0,"card "+r.name,$"{Card.Length} letters");
                yield return Shot(r.name+"-action");
            }
            // Out, by the door or the lift.
            if(r.lift){
                int ride=Array.FindIndex(r.actions,a=>a.verb=="ride");
                way=Way(r,r.Local(game.Rooms19Player),new Vector2(r.actions[ride].x,r.actions[ride].y),.45f);
                if(way!=null)yield return WalkPath(room,way);
            }else{
                way=Way(r,r.Local(game.Rooms19Player),spawn,.2f);
                if(way!=null)yield return WalkPath(room,way);
            }
            CloseCard();
            yield return Press(Key.Digit2);                     // a phone call may be up: later
            yield return Seconds(.4f);
            bool offered=r.lift?Prompt.Length>0:Prompt=="Go out";
            string shown=Prompt;var stood=r.Local(game.Rooms19Player);
            yield return Press(Key.E);
            yield return Settle();
            Check(offered&&inside==null&&!room.root.gameObject.activeSelf,"go out "+r.name,$"prompt '{shown}' at {stood.x:F2},{stood.y:F2} way {(way!=null)}");
            if(inside!=null){Leave();yield return Settle();}
            if(r.name=="barber"){
                yield return StepIn(i,0);
                if(inside==room){
                    game.Counter125Stand(r,new Vector2(1.55f,2.7f),new Vector2(1.72f,3.42f));
                    yield return Seconds(.65f);
                }
                var clerk=room.guests.Find(g=>g.Counter125Desk!=null);
                Check(inside==room&&clerk!=null&&clerk.Counter125Head>10,"counter125 greeted on re-entry");
                if(inside!=null){Leave();yield return Settle();}
                Check(clerk!=null&&clerk.Counter125Target<0&&clerk.Counter125Seen==0,"counter125 exit during greeting");
            }
            yield return Outside(i,0);
            for(int d=1;d<doors[i].Length;d++)yield return OtherDoor(i,d);
        }
        bool Loud()=>MixBus.AmbienceVolume>ambienceFull*.5f;
        float ambienceFull=1;

        int Index(string name){for(int i=0;i<book.rooms.Length;i++)if(book.rooms[i].name==name)return i;return -1;}

        IEnumerator Rest(){
            int i=Index("diner"),lib=Index("library"),bar=Index("barber");
            var r=book.rooms[bar];
            // Closed.
            Valley.RequestHour(3,true);
            yield return Arrive(bar,0);
            yield return Calls();
            yield return Seconds(.3f);
            Check(Prompt.Contains("closed")&&Prompt.Contains("9:00"),"closed says when","'"+Prompt+"' "+game.Rooms19State());
            yield return Press(Key.E);
            yield return Settle();
            Check(inside==null&&!WantsE,"closed stays shut");
            Valley.RequestHour(13,true);
            // Rain.
            Valley.RequestWeather(2,true);
            yield return Arrive(i,0);
            yield return StepIn(i,0);
            yield return Seconds(1);
            yield return Shot("diner-rain-window");
            Check(inside!=null&&!Loud(),"rain dulled inside",$"ambience {MixBus.AmbienceVolume:F2}");
            // Teleported while inside, as a mission or a call would.
            var was=inside;
            var away=Out(lib,0,4);
            game.Teleport(away,0);
            yield return Seconds(.5f);
            Check(inside==null&&was!=null&&!was.root.gameObject.activeSelf&&(game.Rooms19Player-away).magnitude<1&&Mathf.Abs(MixBus.AmbienceVolume-ambienceFull)<.01f&&game.Rooms19Lens.nearClipPlane>.1f,
                "teleport while inside",$"moved {(game.Rooms19Player-away).magnitude:F2} m, ambience {MixBus.AmbienceVolume:F2}");
            Valley.RequestWeather(0,true);
            // A call: the phone comes up and goes away again inside.
            yield return Arrive(i,0);
            yield return StepIn(i,0);
            yield return Press(Key.O);
            yield return Seconds(1);
            bool up=game.Shops15PhoneUp;
            yield return Shot("diner-phone");
            yield return Press(Key.O);
            yield return Seconds(1);
            Check(up&&inside!=null&&!game.Shops15PhoneUp,"phone inside",$"up {up} {game.Rooms19State()}");
            // Tab does not start the orbit view in here.
            yield return Press(Key.Tab);
            yield return Seconds(.3f);
            Check(inside!=null&&!game.Pad16Inspect,"no orbit view inside");
            // F does not put the player into the car from in here.
            yield return Press(Key.F);
            yield return Seconds(.3f);
            Check(inside!=null&&game.Rooms19Walking,"no car from inside");
            // Save and load.
            string kept=Remembered;
            game.Teleport(Out(lib,0,4),0);
            yield return Seconds(.5f);
            Remembered=kept;
            Restore();
            yield return Seconds(.5f);
            float at=(game.Rooms19Player-doors[i][0]).magnitude;
            Check(kept.StartsWith("diner")&&at<=3.05f&&game.Rooms19Walking&&inside==null&&game.Rooms19Clear(game.Rooms19Player),"load stands at the door","'"+kept+"' "+at.ToString("F2")+" m");
            // Twenty times in and out.
            yield return Arrive(i,0);
            yield return StepIn(i,0);Leave();yield return Settle();
            GC.Collect();
            yield return Resources.UnloadUnusedAssets();
            var before57=new HashSet<EntityId>();
            int meshes=Meshes57(before57,true),mats=Resources.FindObjectsOfTypeAll<Material>().Length,objects=GetComponentsInChildren<Transform>(true).Length;
            int rounds=0;
            for(int k=0;k<20;k++){
                yield return StepIn(i,0);
                if(inside==null)break;
                rounds++;
                Leave();yield return Settle();
                // Every fifth time the room is also dropped and loaded anew.
                if(k%5==4){Drop(i);yield return Arrive(i,0);}
            }
            GC.Collect();
            yield return Resources.UnloadUnusedAssets();
            int meshes2=Meshes57(before57,false),mats2=Resources.FindObjectsOfTypeAll<Material>().Length,objects2=GetComponentsInChildren<Transform>(true).Length;
            Check(rounds==20&&meshes2<=meshes+3&&mats2<=mats+3&&objects2<=objects+10,"20 times in and out",$"rounds {rounds} room meshes {meshes}->{meshes2} materials {mats}->{mats2} objects {objects}->{objects2}");
            // Far away nothing is kept.
            game.Teleport(new Vector2(662,-1000),0);
            yield return Seconds(1.5f);
            int kept2=0;
            for(int k=0;k<live.Length;k++)if(live[k]!=null)kept2++;
            Check(kept2==0&&planned.Count==0,"dropped far away",$"{kept2} rooms, {planned.Count} plans");
        }

        static bool Counter57(Rooms19Room room,Rooms19Action action)=>action.service=="guns"||ShopOf(room,action)>=0;

        // Reloaded parts have new IDs. Count by room even if a leaked mesh lost its owner.
        int Meshes57(HashSet<EntityId> before,bool baseline){
            int count=0;
            var all=Resources.FindObjectsOfTypeAll<Mesh>();
            foreach(var mesh in all){
                var id=mesh.GetEntityId();
                string name=mesh.name;
                int split=name.LastIndexOf(' ');
                bool part=false;
                if(split>0&&int.TryParse(name.Substring(split+1),out _)){
                    string owner=name.Substring(0,split);
                    foreach(var room in book.rooms)if(room.name==owner){part=true;count++;break;}
                }
                if(baseline)before.Add(id);
                else if(!before.Contains(id))Debug.Log($"PROBE NOTE rooms19 new mesh '{name}' id={id} room={part}");
            }
            Debug.Log($"PROBE NOTE rooms19 baseline={baseline} all meshes={all.Length} room meshes={count}");
            return count;
        }

        // The faults of the review that a script can make happen.
        IEnumerator Faults(){
            int i=Index("diner"),lib=Index("library"),bar=Index("barber"),books=Index("books");
            // Data: nothing on offer that does nothing.
            string idle="";
            foreach(var r in book.rooms)foreach(var a in r.actions)
                if(a.verb!="read"&&a.verb!="look"&&a.verb!="talk"&&a.verb!="ride"&&a.verb!="sit"&&!Counter57(r,a)&&!a.label.Contains("time passes"))idle+=$" {r.name}:{a.verb}:{a.label}";
            Check(idle.Length==0,"nothing on offer that does nothing",idle);
            // Moved away while the screen goes black.
            Valley.RequestHour(13,true);
            yield return Arrive(i,0);
            Enter(i,0);
            yield return null;
            var away=Out(lib,0,4);
            game.Teleport(away,0);
            yield return Seconds(1.5f);
            Check(inside==null&&!Fading&&(game.Rooms19Player-away).magnitude<1,"moved while going in",$"inside {inside!=null} black {Fading} moved {(game.Rooms19Player-away).magnitude:F2} m");
            if(inside!=null){Leave();yield return Settle();}
            // The door sticks: the walls come back.
            yield return Arrive(i,0);
            if(live[i]!=null){
                Enter(i,0);
                yield return null;
                live[i].failed=true;
                yield return Seconds(1.5f);
                Check(inside==null&&!Fading&&Cut==null,"a door that sticks leaves the walls",$"inside {inside!=null} black {Fading} cut {Cut!=null}");
                if(live[i]!=null)live[i].failed=false;
                Drop(i);
            }
            // Walls break sight before the search clears the stars.
            yield return Arrive(i,0);
            game.StreetSetStars(2);game.Rooms19Sighted();
            In(i);          // at once: with no police about, the next tick would say nobody sees
            yield return Seconds(.5f);
            Check(inside!=null&&game.StreetStars==2&&!game.Shops15SeenByPolice(),"police lose sight indoors",$"stars {game.StreetStars}");
            if(inside!=null){Leave();yield return Settle();}
            game.StreetSetStars(0);
            // Closing time: said, ten seconds, out.
            Valley.RequestHour(13,true);
            yield return Arrive(bar,0);
            yield return StepIn(bar,0);
            Valley.RequestHour(18.5f,true);
            if(inside!=null)game.Rooms19Put(inside.room.Map(1.55f,2.7f));
            yield return Seconds(1);
            if(inside!=null)foreach(var g in inside.guests)if(g.Counter125Desk!=null)
                Check(g.Counter125Seen==0&&g.Counter125Head<.2f,"counter125 closed");
            string said=game.Pad16Toast;
            bool still=inside!=null;
            float began=Time.realtimeSinceStartup;
            while(Time.realtimeSinceStartup-began<15&&(inside!=null||Fading))yield return null;
            Check(still&&said=="Closing time"&&inside==null&&Time.realtimeSinceStartup-began>7,"closing time sees the player out",
                $"said '{said}', out after {Time.realtimeSinceStartup-began+1:F1} s");
            if(inside!=null){Leave();yield return Settle();}
            // The street keeps its window at a closed room's door.
            int shop=0;
            foreach(var (hour,open) in new[]{(3f,false),(13f,true)}){
                Valley.RequestHour(hour,true);
                yield return Arrive(books,0);
                game.Rooms19Put(doors[books][0]+(Out(books,0,1)-doors[books][0])*.8f);
                yield return Calls();
                yield return Seconds(.3f);
                int filtered=ShopFilter(shop);
                Check((filtered==shop)==!open&&NoLight(shop)==open,"street window "+(open?"gone while the room is open":"kept while the room is closed"),
                    $"shop {filtered}, no light {NoLight(shop)}, prompt '{Prompt}'");
            }
            Valley.RequestHour(13,true);
        }

        // The barber in first person: in, look round, the window shows the person, out.
        IEnumerator FirstPerson(){
            int i=Index("barber");var r=book.rooms[i];
            Valley.RequestHour(13,true);
            yield return ToDoor(i,0);
            bool was=game.Pad16OnFootView;
            for(int k=0;k<4&&!game.Pad16OnFootView;k++)yield return Press(Key.C);
            yield return Press(Key.E);
            yield return Settle();
            Check(inside!=null&&game.Rooms19FirstPerson,"first person: in");
            if(inside==null)yield break;
            var room=inside;
            standing=room.guests;outside=inBox=frames=0;
            for(int k=0;k<24;k++){game.Rooms19Heading=k*Mathf.PI/12;yield return null;yield return null;Watch(room);}
            Check(outside==0&&inBox==0&&game.Rooms19FirstPerson,"first person: looked round",$"off the outline {outside}, in a box {inBox}, of {frames}");
            int use=Array.FindIndex(r.actions,a=>Counter57(r,a));
            var way=Way(r,r.Local(game.Rooms19Player),new Vector2(r.actions[use].x,r.actions[use].y),.45f);
            if(way!=null)yield return WalkPath(room,way);
            yield return Press(Key.Digit2);
            yield return Seconds(.4f);
            yield return Press(Key.E);
            yield return Seconds(1);
            Check(Shops15Host.Pad16MenuUp&&game.Rooms19PersonShown,"first person: the barber's window shows the person",$"window {Shops15Host.Pad16MenuUp} person {game.Rooms19PersonShown}");
            yield return Shot("barber-first-person");
            Shops15Host.Rooms19Close();
            yield return Seconds(.4f);
            way=Way(r,r.Local(game.Rooms19Player),new Vector2(r.spawnX,r.spawnY),.2f);
            if(way!=null)yield return WalkPath(room,way);
            yield return Press(Key.E);
            yield return Settle();
            Check(inside==null&&game.Rooms19Walking,"first person: out");
            if(inside!=null){Leave();yield return Settle();}
            if(!was)yield return Press(Key.C);      // the next one after first person is the normal view
        }

        // In, use the counter and leave with a pad alone.
        Vector2 padAt;
        IEnumerator PadTo(Rooms19Live room,Vector2 to){
            var r=room.room;
            var path=Way(r,r.Local(game.Rooms19Player),to,.45f);
            if(path==null)yield break;
            int k=0;float end=Time.realtimeSinceStartup+path.Count*Cell/.8f+6;
            while(k<path.Count&&Time.realtimeSinceStartup<end&&inside==room){
                var p=r.Local(game.Rooms19Player);
                while(k<path.Count-1&&(path[k]-p).magnitude<.22f)k++;
                if(k==path.Count-1&&(path[k]-p).magnitude<.14f)break;
                Stick(r.Map(path[k].x,path[k].y)-game.Rooms19Player,.6f);
                yield return null;
            }
            Pad();
            yield return Seconds(.3f);
        }
        // The left stick toward a place, as seen by the camera.
        void Stick(Vector2 way,float push){
            var ahead=WorldData.Direction(game.Rooms19Heading);var right=WorldData.Direction(game.Rooms19Heading+Mathf.PI*.5f);
            way.Normalize();
            Pad(new Vector2(Vector2.Dot(way,right),Vector2.Dot(way,ahead))*push);
        }
        void Pad(Vector2 left=default,GamepadButton? button=null,float right=0,float down=0){
            var state=new GamepadState{leftStick=left};
            if(button!=null)state=state.WithButton(button.Value);
            if(right>0)state=state.WithButton(GamepadButton.DpadRight);
            if(down>0)state=state.WithButton(GamepadButton.DpadDown);
            InputSystem.QueueStateEvent(Pad16.Host.pad16Virtual,state);
        }
        IEnumerator PadPush(GamepadButton? button=null,float right=0,float down=0){
            Pad(default,button,right,down);
            yield return Seconds(.1f);
            Pad();
            yield return Seconds(.25f);
        }
        IEnumerator PadRound(){
            if(Pad16.Host==null){Check(false,"pad: no pad host");yield break;}
            int i=Index("barber");var r=book.rooms[i];
            Valley.RequestHour(13,true);
            yield return Arrive(i,0);
            game.Rooms19Put(Out(i,0,2.4f));
            game.Rooms19Heading=doorHeadings[i][0]*Mathf.Deg2Rad;
            Pad16.Host.Rooms19Pad(true);
            yield return Seconds(.6f);
            float end=Time.realtimeSinceStartup+10;
            while(Time.realtimeSinceStartup<end&&((game.Rooms19Player-doors[i][0]).magnitude>1||AtDoor(game.Rooms19Player,out _,out _)!=i)){
                Stick(doors[i][0]-game.Rooms19Player,.6f);
                yield return null;
            }
            Pad();
            yield return Seconds(.4f);
            yield return Calls();
            yield return PadPush(right:1);
            yield return Settle();
            Check(inside!=null,"pad: walk up and go in",$"prompt '{Prompt}' {(game.Rooms19Player-doors[i][0]).magnitude:F2} m");
            if(inside!=null){
                var room=inside;standing=room.guests;
                int use=Array.FindIndex(r.actions,a=>Counter57(r,a));
                yield return PadTo(room,new Vector2(r.actions[use].x,r.actions[use].y));
                yield return PadPush(right:1);
                yield return Seconds(.6f);
                Check(Shops15Host.Pad16MenuUp,"pad: the counter's window opens","prompt '"+Prompt+"'");
                yield return Shot("barber-pad");
                game.Rooms19Give(100);
                int cash=game.StreetCash;
                string first57=Shops15Host.Focus57;
                yield return PadPush(down:1);
                string down57=Shops15Host.Focus57;
                yield return PadPush(GamepadButton.South);
                string bought57=Shops15Host.Focus57;
                int cost57=Skills16.ShopPrice(Shops15Places.LookPrice[3]);
                Check(first57=="look-0"&&down57=="look-3"&&bought57==down57&&cash-game.StreetCash==cost57,"pad: bought at the counter",
                    $"focus '{first57}' to '{down57}' after '{bought57}' Band ${cost57} cash {cash} to {game.StreetCash}");
                yield return PadPush(GamepadButton.East);
                Check(!Shops15Host.Pad16MenuUp&&inside==room,"pad: window shut with B",game.Rooms19State());
                yield return PadTo(room,new Vector2(r.spawnX,r.spawnY));
                yield return PadPush(right:1);
                yield return Settle();
                Check(inside==null&&game.Rooms19Walking,"pad: out","prompt '"+Prompt+"' "+game.Rooms19State());
                yield return Shot("barber-pad-out");
            }
            Pad16.Host.Rooms19Pad(false);
            if(inside!=null){Leave();yield return Settle();}
        }

        // What the game costs while the player walks up to a door and the room is loaded: the longest frames of five seconds,
        // and the longest single piece of work of a room.
        IEnumerator Cost(int i){
            var r=book.rooms[i];
            Valley.RequestHour(r.Open(13)?13:r.hours[0].open+.5f,true);
            game.Teleport(Out(i,0,50),doorHeadings[i][0]*Mathf.Deg2Rad);   // past loading, short of dropping
            yield return Seconds(3);
            Drop(i);
            yield return Seconds(1);
            Rooms19Look.Worst=0;guestWorst=0;
            float began=Time.realtimeSinceStartup;
            Load(i);
            while(Time.realtimeSinceStartup-began<10&&live[i]!=null&&(!live[i].ready||live[i].seats.Count>0))yield return null;
            Check(live[i]!=null&&live[i].ready&&Rooms19Look.Worst<4&&guestWorst<4,"load cost "+r.name,
                $"worst piece {Rooms19Look.Worst:F2} ms ({Rooms19Look.WorstStep}), worst person {guestWorst:F2} ms, done in {(Time.realtimeSinceStartup-began)*1000:F0} ms");
        }
        double guestWorst;

        IEnumerator Probe(){
            Directory.CreateDirectory(Folder);
            yield return Seconds(3);
            var only=Word("-rooms19Only");
            bool Wanted(int i)=>only==null||Array.IndexOf(only.Split(','),book.rooms[i].name)>=0;
            ambienceFull=MixBus.AmbienceVolume;
            {
                if(!Valley.Has("-rooms19Pictures")){
                    for(int i=0;i<book.rooms.Length;i++)if(Wanted(i))yield return Cost(i);
                    for(int i=0;i<book.rooms.Length;i++)if(Wanted(i)){
                        probeRoom=i;
                        yield return WalkRoom(i);
                        game.Rooms19Hold(Key.W,false);
                        if(inside!=null){Leave();yield return Settle();}
                    }
                    if(only==null||Valley.Has("-rooms19Rest")){
                        yield return FirstPerson();
                        yield return PadRound();
                        yield return Faults();
                        yield return Rest();
                    }
                }
                if(!Valley.Has("-rooms19NoPictures"))
                    for(int i=0;i<book.rooms.Length;i++)if(Wanted(i))yield return Pictures(i);
            }
            Debug.Log("PROBE DONE rooms19 fails "+probeFails);
            Application.Quit();
        }
        int probeRoom;
    }

    public sealed partial class Homecoming
    {
        // Host indoors while the guest joins and is wanted; then the guest indoors, wanted, and the host outside.
        IEnumerator Rooms19CoopHost(){
            yield return new WaitForSecondsRealtime(3);
            var rooms=Rooms19Host.Live;
            Valley.RequestHour(13,true);
            yield return rooms.CoopEnter();
            Coop16Check(rooms19Room!=null,"rooms: host is inside before the guest joins");
            yield return Coop16Until(()=>coop16On&&coop16.Count==2&&coop16Guests[1].heard,1500);     // the guest may wait long for a free slot
            Coop16Check(coop16Waited,"rooms: connect");
            yield return Coop16Stage(1);
            // The guest is wanted; the host stays in the diner.
            yield return Coop16Until(()=>coop16Guests[1].stars>0&&Street13PoliceWithin(coop16Guests[1].map,60),90);
            Coop16Check(coop16Waited&&rooms19Room!=null,"rooms: police chase the guest while the host is inside",$"stars {coop16Guests[1].stars}");
            yield return Coop16Stage(2);
            yield return rooms.CoopLeave();
            Coop16OnRoad(rooms.DinerDoor,0);
            // The guest goes in, still wanted.
            yield return Coop16Stage(3);
            yield return new WaitForSecondsRealtime(4);
            var g=coop16Guests[1];
            Coop16Check((g.flags&F16Indoors)!=0&&g.stars>0&&coop16PoliceFor!=1&&!Street13PoliceWithin(g.map,40),"rooms: nobody chases a guest indoors",
                $"indoors {(g.flags&F16Indoors)!=0} stars {g.stars} police for {coop16PoliceFor} near {Street13PoliceWithin(g.map,40)}");
            yield return Coop16Stage(4);
            yield return new WaitForSecondsRealtime(2);
        }
        IEnumerator Rooms19CoopGuest(){
            yield return new WaitForSecondsRealtime(25);          // the host is in the diner by now
            for(int attempt=0;attempt<12&&!coop16On;attempt++){
                Coop16JoinTyped();
                yield return Coop16Until(()=>coop16On||coop16==null,20);
                if(!coop16On)yield return new WaitForSecondsRealtime(3);
            }
            yield return Coop16Until(()=>coop16On&&coop16Guests[0].heard,20);
            Coop16Check(coop16Waited,"rooms: connect",coop16Why);
            if(!coop16On)yield break;
            yield return new WaitForSecondsRealtime(3);
            var rooms=Rooms19Host.Live;
            Coop16Check(!town.InBuilding(player)&&!town.Blocked(player,.24f)&&rooms19Room==null,"rooms: joining a host indoors puts the guest outside",
                $"at {player.x:F1},{player.y:F1}, {(player-rooms.DinerDoor).magnitude:F1} m from the diner's door");
            Coop16OnRoad(rooms.DinerDoor,9);
            yield return Coop16Stage(1);
            yield return new WaitForSecondsRealtime(2);
            Street13Crime(1,2);
            yield return Coop16Until(()=>street13Stars>0&&Street13PoliceWithin(player,60),90);
            Coop16Check(coop16Waited,"rooms: wanted and chased while the host is inside","stars "+street13Stars);
            yield return Coop16Stage(2);
            Street13Crime(1,2);
            yield return new WaitForSecondsRealtime(1);
            yield return rooms.CoopEnter();
            Coop16Check(rooms19Room!=null&&street13Stars>0,"rooms: the guest is inside and still wanted","stars "+street13Stars);
            yield return Coop16Stage(3);
            yield return new WaitForSecondsRealtime(5);
            Coop16Check(!Street13PoliceWithin(player,40),"rooms: no police at the guest indoors");
            yield return Coop16Stage(4);
        }
    }

    public sealed partial class Shops15Host
    {
        internal static string Focus57=>(shops15Live?.i3Shop.Root?.focusController?.focusedElement as UnityEngine.UIElements.Button)?.name;
    }

    public sealed partial class Pad16Host
    {
        // A virtual pad for the rooms' own probe, without the pad's self-test running.
        internal void Rooms19Pad(bool on){
            pad16ProbeStarted=true;pad16Probe=on;pad16UsingPad=on;
            if(!on)return;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            if(pad16Virtual==null)pad16Virtual=InputSystem.AddDevice<Gamepad>();
        }
    }

    public sealed partial class Neighborhood
    {
        internal string Rooms19Who(Vector2 p){
            foreach(var b in active.Values)foreach(var h in b.tile.houses)if(h.Contains(p,.24f))
                return $"house at {h.center.x:F1},{h.center.y:F1} half {h.half.x:F1},{h.half.y:F1} corners {h.poly.Length} fabric {(fabric!=null&&fabric.Covers(h.center))}";
            return "no house";
        }
    }
    public sealed partial class Homecoming
    {
        internal (Vector3 left,Vector3 right) Counter125Feet(Rooms19Guest guest){
            var rig=(CastRig)guest.rig;
            return (rig.left.ankle.position,rig.right.ankle.position);
        }
        internal void Counter125Stand(Rooms19Room room,Vector2 at,Vector2 toward){
            Rooms19Put(room.Map(at.x,at.y));
            bodyAngle=Rooms19Heading=WorldData.Heading(room.Map(toward.x,toward.y)-player);
        }
        internal void Rooms19Put(Vector2 at){player=lastPose=at;}
        internal bool Rooms19RealWalk=>Move10On;
        internal float Rooms19Rain=>rain;
        internal bool Rooms19PersonShown=>walker.gameObject.activeSelf;
        internal void Rooms19Sighted()=>street13Seen=true;
        internal void Rooms19Give(int dollars)=>StreetPay(dollars,"rooms probe");
        internal bool Rooms19Offer=>missions13Offer>=0;
        internal string Rooms19State()=>$"[page {page} phone {up14} window {window16} walking {Rooms19Walking} free {Rooms19Free} offer {missions13Offer}]";
        internal string Rooms19Front(Vector2 p)=>town.Rooms19Who(p)+$" blocked {town.Blocked(p,.24f)} building {town.InBuilding(p)} car {InParkedCar(p)} barred {WalkBarred(p)} grove {GroveLedge(p)} bridge {BridgeBarrier(p,.24f)}";
    }
}
#endif
